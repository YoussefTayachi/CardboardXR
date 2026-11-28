using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CardboardXR.Demos.Duell
{
    // Liest Mikrofon, Beschleunigungssensor und Hand und meldet erkannte Bewegungen als Signal, mit der
    // Stelle, an der die Technik entstehen soll (Hand, sonst vor dem Kopf). Gemeinsam für das Duell im
    // Zimmer und die VR-Arena. Welche Technik daraus wird, entscheidet DuellRegeln.Zuordnung.
    // Schwellen und Messwerte: DuellGesten. Logs [Duell].
    public class DuellEingabe : MonoBehaviour
    {
        const float k_Sperre = 0.35f;        // s zwischen zwei Signalen
        const float k_Doppel = 0.7f;         // s, so schnell muss der zweite Schnipser kommen
        const float k_FaustVorher = 0.5f;    // s, so lange vor dem Stoß muss eine Faust gesehen worden sein
        const float k_ZeigenHalten = 0.22f;  // s

        public event Action<Signal, Vector3> Erkannt;
        public bool Aktiv { get; set; }
        public bool HandErkannt { get; private set; }
        public string MikroStatus { get; private set; } = "Mikro startet";
        public float MikroSpitze { get; private set; }
        public float StossSpitze { get; private set; }

        CoreServices m_Core;
        readonly Vector3[] m_Gelenke = new Vector3[21];
        readonly List<(float zeit, Vector3 pos)> m_Handweg = new();
        float m_HandZuletzt = -10f, m_FaustZuletzt = -10f, m_Gesperrt, m_SchnipserZuletzt = -10f, m_ZeigenSeit = -1f;
        bool m_OffenGesperrt;
        Vector3 m_HandPos;

        AudioClip m_Mikro;
        int m_MikroBlock, m_MikroGelesen;
        float[] m_MikroPuffer;
        float m_Grund = 0.01f, m_LogAb;

        Accelerometer m_Acc;
        bool m_AccSelbstAn;
        Vector3 m_AccGlatt, m_KopfVorher;
        float m_KopfTempo, m_StampfZuletzt = -10f;

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void DuellAudioAufnahme();
#endif

        public void Starten(CoreServices core)
        {
            m_Core = core;
            m_KopfVorher = core.Head.position;
            m_Acc = Accelerometer.current;
            if (m_Acc != null && !m_Acc.enabled) { InputSystem.EnableDevice(m_Acc); m_AccSelbstAn = true; }
            StartCoroutine(MikroStarten());
            Debug.Log($"[Duell] Eingabe bereit, Beschleunigungssensor {(m_Acc != null ? "da" : "fehlt")}");
        }

        public void Beenden()
        {
            if (m_Mikro != null) Microphone.End(null);
            m_Mikro = null;
            if (m_AccSelbstAn && m_Acc != null) InputSystem.DisableDevice(m_Acc);
        }

        void OnDestroy() => Beenden();

        // Wo eine Technik entsteht: an der Hand, wenn sie eben noch zu sehen war, sonst vor dem Kopf.
        public Vector3 Entstehung()
        {
            var kopf = m_Core.Head;
            return Time.time - m_HandZuletzt < 0.7f ? m_HandPos + kopf.up * 0.05f
                : kopf.position + kopf.forward * 0.45f - kopf.up * 0.12f + kopf.right * 0.12f;
        }

        IEnumerator MikroStarten()
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone) || Microphone.devices.Length == 0)
            {
                MikroStatus = "Kein Mikro";
                Debug.Log("[Duell] Mikrofon nicht erlaubt oder nicht da");
                yield break;
            }
#if UNITY_IOS && !UNITY_EDITOR
            DuellAudioAufnahme();
#endif
            Microphone.GetDeviceCaps(null, out var min, out var max);
            var rate = max == 0 ? 48000 : Mathf.Clamp(48000, Mathf.Max(min, 8000), max);
            m_MikroBlock = rate / 100;   // 10 ms, teilt die Sekunde ohne Rest
            m_MikroPuffer = new float[m_MikroBlock];
            m_Mikro = Microphone.Start(null, true, 1, rate);
            m_MikroGelesen = 0;
            MikroStatus = "Mikro an";
            Debug.Log($"[Duell] Mikrofon an, {rate} Hz");
        }

        void Update()
        {
            if (m_Core == null) return;
            var t = Time.time;
            var dt = Time.unscaledDeltaTime;
            var knall = Mikro(t);
            var stampf = Stampfen(t, dt);

            var hand = m_Core.HandTracker;
            HandErkannt = hand != null && hand.IsTracking && !hand.IsPaused;
            if (HandErkannt)
            {
                Array.Copy(hand.Joints, m_Gelenke, m_Gelenke.Length);
                m_HandZuletzt = t;
                m_HandPos = DuellGesten.Handmitte(m_Gelenke);
                m_Handweg.Add((t, m_HandPos));
                if (DuellGesten.IstFaust(m_Gelenke)) m_FaustZuletzt = t;
            }
            else if (t - m_HandZuletzt > DuellGesten.k_Aussetzer) m_Handweg.Clear();
            while (m_Handweg.Count > 0 && t - m_Handweg[0].zeit > 0.6f) m_Handweg.RemoveAt(0);
            if (!Aktiv) { m_ZeigenSeit = -1f; return; }

            if (knall)
            {
                var doppelt = t - m_SchnipserZuletzt < k_Doppel;
                m_SchnipserZuletzt = doppelt ? -10f : t;
                Melden(doppelt ? Signal.Doppelschnipsen : Signal.Schnipsen, Entstehung(), "Mikrofon", true);
            }
            if (stampf && t >= m_Gesperrt) Melden(Signal.Stampfen, Entstehung(), "Beschleunigung", false);
            if (!HandErkannt) { m_ZeigenSeit = -1f; return; }

            if (t >= m_Gesperrt && DuellGesten.IstStossNachVorn(m_Handweg, m_Core.Head.forward, out var weg, out var tempo))
            {
                var faust = t - m_FaustZuletzt <= k_FaustVorher;
                Melden(faust ? Signal.Faustschlag : Signal.Stoss, m_HandPos, $"{weg:F2} m, {tempo:F1} m/s", false);
                m_Handweg.Clear();
                return;
            }
            if (t >= m_Gesperrt && DuellGesten.IstHandHoch(m_Handweg, out var hoch))
            {
                Melden(Signal.HandHoch, m_HandPos, $"{hoch:F2} m hoch", false);
                m_Handweg.Clear();
                return;
            }

            // Offene Hand ruhig: einmal, dann erst wieder, wenn die Hand zwischendurch nicht offen war
            var offen = DuellGesten.IstOffen(m_Gelenke);
            if (!offen) m_OffenGesperrt = false;
            if (offen && !m_OffenGesperrt && t >= m_Gesperrt && DuellGesten.HaeltStill(m_Handweg))
            {
                m_OffenGesperrt = true;
                Melden(Signal.OffeneHand, m_HandPos, "ruhig", false);
                return;
            }

            if (DuellGesten.IstZeigehand(m_Gelenke))
            {
                if (m_ZeigenSeit < 0f) m_ZeigenSeit = t;
                if (t - m_ZeigenSeit >= k_ZeigenHalten && t >= m_Gesperrt)
                {
                    Melden(Signal.Zeigen, m_Gelenke[8], "Zeigefinger", false);
                    m_ZeigenSeit = t + 0.6f;   // nicht gleich wieder
                }
            }
            else m_ZeigenSeit = -1f;
        }

        void Melden(Signal s, Vector3 wo, string wie, bool schnipser)
        {
            m_Gesperrt = Time.time + (schnipser ? 0.12f : k_Sperre);
            Debug.Log($"[Duell] Signal {s} ({wie})");
            Erkannt?.Invoke(s, wo);
        }

        // Liest alle neuen 10-ms-Blöcke; true, wenn einer ein Schnipser war.
        bool Mikro(float t)
        {
            MikroSpitze = Mathf.Max(0f, MikroSpitze - Time.unscaledDeltaTime * 0.8f);
            if (m_Mikro == null) return false;
            var pos = Microphone.GetPosition(null);
            var gesamt = m_Mikro.samples;
            var neu = (pos - m_MikroGelesen + gesamt) % gesamt;
            if (neu > gesamt / 2) { m_MikroGelesen = pos - pos % m_MikroBlock; return false; }
            var knall = false;
            while (neu >= m_MikroBlock)
            {
                m_Mikro.GetData(m_MikroPuffer, m_MikroGelesen);
                m_MikroGelesen = (m_MikroGelesen + m_MikroBlock) % gesamt;
                neu -= m_MikroBlock;
                var k = DuellGesten.Messen(m_MikroPuffer, 0, m_MikroBlock);
                MikroSpitze = Mathf.Max(MikroSpitze, k.Spitze);
                var ist = DuellGesten.IstKnall(k, m_Grund);
                if (k.Spitze >= 0.1f && Time.unscaledTime >= m_LogAb)
                {
                    Debug.Log($"[Duell] Ton Spitze {k.Spitze:F2} Pegel {k.Pegel:F3} Hell {k.Helligkeit:F2} Grund {m_Grund:F3} Knall {ist}");
                    m_LogAb = Time.unscaledTime + 0.25f;
                }
                if (ist) knall = true;
                else m_Grund = Mathf.Lerp(m_Grund, k.Pegel, 0.03f);
            }
            if (t < DuellKlang.StilleBis || t - m_StampfZuletzt < 0.25f) return false;
            return knall;
        }

        bool Stampfen(float t, float dt)
        {
            var kopf = m_Core.Head.position;
            var v = (kopf - m_KopfVorher) / Mathf.Max(dt, 1e-4f); v.y = 0f;
            m_KopfVorher = kopf;
            m_KopfTempo = Mathf.Lerp(m_KopfTempo, v.magnitude, 1f - Mathf.Exp(-dt / 0.15f));
            StossSpitze = Mathf.Max(0f, StossSpitze - dt * 0.8f);
            if (m_Acc == null) return false;
            if (!m_Acc.enabled) { InputSystem.EnableDevice(m_Acc); m_AccSelbstAn = true; }
            var a = m_Acc.acceleration.ReadValue();
            if (m_AccGlatt == Vector3.zero) m_AccGlatt = a;
            var stoss = DuellGesten.Stoss(a, m_AccGlatt);
            m_AccGlatt = Vector3.Lerp(m_AccGlatt, a, 1f - Mathf.Exp(-dt / 0.25f));
            StossSpitze = Mathf.Max(StossSpitze, stoss);
            if (!DuellGesten.IstStampfer(stoss, m_KopfTempo) || t - m_StampfZuletzt < 0.6f) return false;
            Debug.Log($"[Duell] Stoß {stoss:F2} g, Kopftempo {m_KopfTempo:F2} m/s");
            m_StampfZuletzt = t;
            return true;
        }
    }
}
