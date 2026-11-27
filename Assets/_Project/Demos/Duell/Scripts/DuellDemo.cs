using System.Collections;
using System.Collections.Generic;
using CardboardXR.Hands;
using CardboardXR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CardboardXR.Demos.Duell
{
    // Elementduell: du gegen einen anderen Bändiger, eins gegen eins in deinem Zimmer. Schau auf den Boden
    // in die Richtung, in der er stehen soll, und pinche: er steht dann mindestens 5 m entfernt. Dann
    // kämpfst du mit dem Körper:
    // - Schnipsen (Mikrofon): eine Flamme entsteht über deiner Hand. Stoß die Hand nach vorn und sie
    //   fliegt als Flammenwurf. Wirfst du nicht, fliegt sie nach kurzer Zeit als Funkenschlag los.
    // - Stampfen (Beschleunigungssensor): eine Welle aus Steinstacheln läuft zum Gegner.
    // - Faust ballen und nach vorn schlagen: ein Fels steigt vor dir auf und fliegt los.
    // - Offene Hand ruhig nach vorn halten: eine Steinwand wächst vor dir aus dem Boden.
    // - Ausweichen: wirklich zur Seite gehen oder ducken.
    // Das Panel links hat alles auch als Knöpfe. Eine verlorene Hand bricht nichts ab: die Flamme bleibt
    // stehen, wo sie war. Einstellungen öffnen pausiert. Logs [Duell].
    public class DuellDemo : Demo
    {
        [SerializeField] GameObject m_Anker;
        [SerializeField] Material m_Fels, m_FelsGlas, m_Leuchten, m_Flaeche, m_Flamme, m_FlammeHell, m_Rauch, m_Glut, m_Punkt, m_Spur, m_Ring;
        [SerializeField] Material m_Glanz, m_Funkenbild, m_Ausbruch, m_Brandfleck, m_Holo;
        [SerializeField] GameObject m_Figur;
        [SerializeField] Material m_Haut, m_Haare, m_Augen, m_Oberteil, m_Hose, m_Guertel;

        const float k_Sperre = 0.45f;          // s nach einer Technik
        const float k_FlammeHaelt = 1.6f;      // s, dann fliegt die Flamme von selbst
        const float k_FaustVorher = 0.5f;      // s, so lange vor dem Stoß muss eine Faust gesehen worden sein

        CoreServices m_Core;
        DuellSpiel m_Spiel;
        RectTransform m_Hinweis, m_Panel;
        TMP_Text m_Status, m_Meldung, m_Sensoren;

        // Hand
        readonly Vector3[] m_Gelenke = new Vector3[21];
        readonly List<(float zeit, Vector3 pos)> m_Handweg = new();
        float m_HandZuletzt = -10f, m_FaustZuletzt = -10f, m_Gesperrt;
        Vector3 m_HandPos;
        GameObject m_Handflamme;
        float m_FlammeSeit;
        string m_LetzteGeste = "";

        // Mikrofon
        AudioClip m_Mikro;
        int m_MikroRate, m_MikroBlock, m_MikroGelesen;
        float[] m_MikroPuffer;
        float m_Grund = 0.01f, m_MikroSpitze, m_LogAb;
        bool m_Knall;
        string m_MikroStatus = "Mikro startet";

        // Beschleunigung
        Accelerometer m_Acc;
        bool m_AccSelbstAn;
        Vector3 m_AccGlatt, m_KopfVorher;
        float m_KopfTempo, m_StossSpitze, m_StampfZuletzt = -10f;

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void DuellAudioAufnahme();
#endif

        DuellHud.Leisten m_Leisten;

        // Treffer-Rand
        Renderer m_Rand;
        float m_RandBis;

        public override void OnDemoEnter(CoreServices core)
        {
            m_Core = core;
            DuellFx.Fels = m_Fels; DuellFx.Leuchten = m_Leuchten; DuellFx.Flaeche = m_Flaeche; DuellFx.Flamme = m_Flamme;
            DuellFx.FlammeHell = m_FlammeHell; DuellFx.Rauch = m_Rauch; DuellFx.Glut = m_Glut; DuellFx.Punkt = m_Punkt;
            DuellFx.FelsGlas = m_FelsGlas; DuellFx.Spur = m_Spur; DuellFx.Ring = m_Ring;
            DuellFx.Glanz = m_Glanz; DuellFx.Funkenbild = m_Funkenbild; DuellFx.Ausbruch = m_Ausbruch; DuellFx.Brandfleck = m_Brandfleck; DuellFx.Holo = m_Holo;
            DuellHud.Holo = m_Holo; DuellHud.Kopf = core.Head;
            Baendiger.Vorlage = m_Figur; Baendiger.Haut = m_Haut; Baendiger.Haare = m_Haare; Baendiger.Augen = m_Augen;
            Baendiger.Oberteil = m_Oberteil; Baendiger.Hose = m_Hose; Baendiger.Guertel = m_Guertel;
            DuellKlang.Erzeugen();
            // Core hat keinen AudioListener: ohne ihn bleibt alles stumm.
            if (FindAnyObjectByType<AudioListener>() == null) core.Head.gameObject.AddComponent<AudioListener>();
            core.Placer.ObjectPrefab = m_Anker;
            core.Placer.Placed += OnPlatziert;
            if (core.Settings != null) core.Settings.OpenChanged += OnEinstellungen;
            StartCoroutine(MikroStarten());
            m_Acc = Accelerometer.current;
            if (m_Acc != null && !m_Acc.enabled) { InputSystem.EnableDevice(m_Acc); m_AccSelbstAn = true; }
            m_KopfVorher = core.Head.position;
            BaueRand();
            BaueHinweis();
            Debug.Log($"[Duell] Bereit, Beschleunigungssensor {(m_Acc != null ? "da" : "fehlt")}");
        }

        public override void OnDemoExit(CoreServices core)
        {
            core.Placer.Placed -= OnPlatziert;
            if (core.Settings != null) core.Settings.OpenChanged -= OnEinstellungen;
            if (m_Mikro != null) Microphone.End(null);
            if (m_AccSelbstAn && m_Acc != null) InputSystem.DisableDevice(m_Acc);
            if (m_Rand != null) Destroy(m_Rand.gameObject);
            if (m_Handflamme != null) Destroy(m_Handflamme);
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            if (m_Leisten != null) Destroy(m_Leisten.gameObject);
            DuellHud.Zeit.Zuruecksetzen();
            Debug.Log("[Duell] Verlassen");
        }

        void OnEinstellungen(bool offen) { if (m_Spiel != null) m_Spiel.Pausiert = offen; }

        void OnPlatziert(GameObject platziert)
        {
            platziert.transform.localPosition = Vector3.zero;
            m_Core.Placer.ObjectPrefab = null;
            m_Spiel = DuellSpiel.Bauen(platziert.transform, m_Core.Head);
            m_Spiel.Meldung += text => { if (m_Meldung != null) m_Meldung.text = text; };
            m_Spiel.SpielerGetroffen += _ => m_RandBis = Time.time + 0.35f;
            if (m_Hinweis != null) Destroy(m_Hinweis.gameObject);
            m_Hinweis = null;
            BauePanel();
            if (m_Leisten == null) m_Leisten = DuellHud.Leisten.Bauen();
            m_Spiel.Neustart(true);
        }

        // ---------- Mikrofon ----------

        IEnumerator MikroStarten()
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone) || Microphone.devices.Length == 0)
            {
                m_MikroStatus = "Kein Mikro: Feuer per Knopf";
                Debug.Log("[Duell] Mikrofon nicht erlaubt oder nicht da");
                yield break;
            }
#if UNITY_IOS && !UNITY_EDITOR
            DuellAudioAufnahme();
#endif
            Microphone.GetDeviceCaps(null, out var min, out var max);
            m_MikroRate = max == 0 ? 48000 : Mathf.Clamp(48000, Mathf.Max(min, 8000), max);
            m_MikroBlock = m_MikroRate / 100;   // 10 ms, teilt die Sekunde ohne Rest
            m_MikroPuffer = new float[m_MikroBlock];
            m_Mikro = Microphone.Start(null, true, 1, m_MikroRate);
            m_MikroGelesen = 0;
            m_MikroStatus = "Mikro an";
            Debug.Log($"[Duell] Mikrofon an, {m_MikroRate} Hz, Block {m_MikroBlock}");
        }

        // Liest alle neuen 10-ms-Blöcke und meldet einen Knall, wenn einer hell und laut genug war.
        void Mikro(float t)
        {
            m_Knall = false;
            m_MikroSpitze = Mathf.Max(0f, m_MikroSpitze - Time.deltaTime * 0.8f);
            if (m_Mikro == null) return;
            var pos = Microphone.GetPosition(null);
            var gesamt = m_Mikro.samples;
            var neu = (pos - m_MikroGelesen + gesamt) % gesamt;
            if (neu > gesamt / 2) { m_MikroGelesen = pos - pos % m_MikroBlock; return; }   // zu weit hinten: aufholen
            while (neu >= m_MikroBlock)
            {
                m_Mikro.GetData(m_MikroPuffer, m_MikroGelesen);
                m_MikroGelesen = (m_MikroGelesen + m_MikroBlock) % gesamt;
                neu -= m_MikroBlock;
                var k = DuellGesten.Messen(m_MikroPuffer, 0, m_MikroBlock);
                m_MikroSpitze = Mathf.Max(m_MikroSpitze, k.Spitze);
                var knall = DuellGesten.IstKnall(k, m_Grund);
                if (k.Spitze >= 0.08f && t >= m_LogAb)
                {
                    Debug.Log($"[Duell] Ton Spitze {k.Spitze:F2} Pegel {k.Pegel:F3} Hell {k.Helligkeit:F2} Grund {m_Grund:F3} Knall {knall}");
                    m_LogAb = t + 0.25f;
                }
                if (knall) m_Knall = true;
                else m_Grund = Mathf.Lerp(m_Grund, k.Pegel, 0.03f);
            }
            if (t < DuellKlang.StilleBis || t - m_StampfZuletzt < 0.25f) m_Knall = false;
        }

        // ---------- Beschleunigung ----------

        bool Stampfen(float t, float dt)
        {
            var kopf = m_Core.Head.position;
            var v = (kopf - m_KopfVorher) / Mathf.Max(dt, 1e-4f); v.y = 0f;
            m_KopfVorher = kopf;
            m_KopfTempo = Mathf.Lerp(m_KopfTempo, v.magnitude, 1f - Mathf.Exp(-dt / 0.15f));
            m_StossSpitze = Mathf.Max(0f, m_StossSpitze - dt * 0.8f);
            if (m_Acc == null) return false;
            if (!m_Acc.enabled) { InputSystem.EnableDevice(m_Acc); m_AccSelbstAn = true; }
            var a = m_Acc.acceleration.ReadValue();
            if (m_AccGlatt == Vector3.zero) m_AccGlatt = a;
            var stoss = DuellGesten.Stoss(a, m_AccGlatt);
            m_AccGlatt = Vector3.Lerp(m_AccGlatt, a, 1f - Mathf.Exp(-dt / 0.25f));
            m_StossSpitze = Mathf.Max(m_StossSpitze, stoss);
            if (stoss >= 0.2f && t >= m_LogAb)
            {
                Debug.Log($"[Duell] Stoß {stoss:F2} g, Kopftempo {m_KopfTempo:F2} m/s");
                m_LogAb = t + 0.25f;
            }
            if (!DuellGesten.IstStampfer(stoss, m_KopfTempo) || t - m_StampfZuletzt < 0.6f) return false;
            m_StampfZuletzt = t;
            return true;
        }

        // ---------- Ablauf ----------

        void Update()
        {
            var t = Time.time;
            var dt = Time.deltaTime;
            Mikro(t);
            var stampf = Stampfen(t, dt);
            Rand(t);
            if (m_Spiel == null || m_Status == null) return;
            if (m_Leisten != null)
            {
                m_Leisten.Leben = m_Spiel.SpielerLeben / (float)DuellRegeln.k_Leben;
                m_Leisten.Kraft = m_Spiel.SpielerKraft / DuellRegeln.k_KraftMax;
                m_Leisten.Kombo = m_Spiel.Kombo;
            }
            m_Status.text = $"Du {m_Spiel.SpielerLeben}   ·   Felsgeist {m_Spiel.GegnerLeben}   ·   Stand {m_Spiel.SiegeSpieler}:{m_Spiel.SiegeGegner}";

            var hand = m_Core.HandTracker;
            var erkannt = hand != null && hand.IsTracking && !hand.IsPaused;
            m_Sensoren.text = $"Kraft {m_Spiel.SpielerKraft:F0}   ·   {(erkannt ? "Hand" : "keine Hand")}   ·   {m_MikroStatus} {m_MikroSpitze:F2}   ·   Stoß {m_StossSpitze:F2} g" +
                              (m_LetzteGeste.Length > 0 ? "\nzuletzt: " + m_LetzteGeste : "");
            if (!m_Spiel.Laeuft || m_Spiel.Pausiert) { m_Handweg.Clear(); return; }

            if (erkannt)
            {
                System.Array.Copy(hand.Joints, m_Gelenke, m_Gelenke.Length);
                m_HandZuletzt = t;
                m_HandPos = DuellGesten.Handmitte(m_Gelenke);
                m_Handweg.Add((t, m_HandPos));
                if (DuellGesten.IstFaust(m_Gelenke)) m_FaustZuletzt = t;
            }
            else if (t - m_HandZuletzt > DuellGesten.k_Aussetzer) m_Handweg.Clear();
            while (m_Handweg.Count > 0 && t - m_Handweg[0].zeit > 0.6f) m_Handweg.RemoveAt(0);

            // Die Flamme schwebt über der Hand; ohne Hand bleibt sie, wo sie war.
            if (m_Handflamme != null && erkannt)
                m_Handflamme.transform.position = Vector3.Lerp(m_Handflamme.transform.position, m_HandPos + m_Core.Head.up * 0.07f, 1f - Mathf.Exp(-20f * dt));

            if (m_Knall)
            {
                if (m_Handflamme != null) Werfen(Technik.Funke, "Schnipsen");
                else if (t >= m_Gesperrt - 0.25f) Entzuenden();
            }
            if (stampf && t >= m_Gesperrt) Wirken(Technik.Felsstoss, m_Core.Head.position, "Stampfen");

            if (erkannt && DuellGesten.IstStossNachVorn(m_Handweg, m_Core.Head.forward, out var weg, out var tempo))
            {
                if (m_Handflamme != null)
                {
                    Werfen(m_Spiel.Bezahlbar(Technik.Flammenwurf) ? Technik.Flammenwurf : Technik.Funke, $"Stoß {weg:F2} m, {tempo:F1} m/s");
                    m_Handweg.Clear();
                }
                else if (t - m_FaustZuletzt <= k_FaustVorher && t >= m_Gesperrt)
                {
                    Wirken(Technik.Steinfaust, m_HandPos, $"Faust, Stoß {weg:F2} m, {tempo:F1} m/s");
                    m_Handweg.Clear();
                }
            }

            if (erkannt && m_Handflamme == null && t >= m_Gesperrt && DuellGesten.IstOffen(m_Gelenke) && DuellGesten.HaeltStill(m_Handweg))
            {
                Wirken(Technik.Steinwand, m_HandPos, "offene Hand");
                m_Handweg.Clear();
            }

            if (m_Handflamme != null && t - m_FlammeSeit >= k_FlammeHaelt) Werfen(Technik.Funke, "von selbst");
        }

        void Entzuenden()
        {
            if (!m_Spiel.Bezahlbar(Technik.Funke)) { m_Meldung.text = "Zu wenig Kraft für Feuer"; return; }
            var kopf = m_Core.Head;
            var anHand = Time.time - m_HandZuletzt < 0.7f;
            var pos = anHand ? m_HandPos + kopf.up * 0.07f : kopf.position + kopf.forward * 0.45f - kopf.up * 0.12f + kopf.right * 0.12f;
            m_Handflamme = new GameObject("Handflamme");
            m_Handflamme.transform.position = pos;
            DuellFx.Feuerkugel(m_Handflamme.transform, 0.17f);
            m_Handflamme.AddComponent<Aufploppen>();
            DuellFx.Entzuenden(pos);
            DuellKlang.Spielen(DuellKlang.Zuenden, pos, 0.9f);
            m_FlammeSeit = Time.time;
            m_Gesperrt = Time.time + 0.2f;
            m_LetzteGeste = "Schnipsen: Flamme";
            Debug.Log($"[Duell] Geste Schnipsen, Flamme entsteht {(anHand ? "an der Hand" : "vor dem Kopf")}");
        }

        void Werfen(Technik t, string wie)
        {
            var pos = m_Handflamme.transform.position;
            Destroy(m_Handflamme);
            m_Handflamme = null;
            Wirken(t, pos, wie);
        }

        void Wirken(Technik t, Vector3 start, string wie)
        {
            if (m_Spiel.Wirken(t, start, m_Core.Head.forward))
            {
                m_LetzteGeste = $"{DuellSpiel.Name(t)} ({wie})";
                Debug.Log($"[Duell] Geste {t}: {wie}");
            }
            m_Gesperrt = Time.time + k_Sperre;
        }

        // Knöpfe: dieselben Techniken ohne Geste, Feuer kommt direkt als Flammenwurf.
        void Knopf(Technik t)
        {
            if (m_Spiel == null || !m_Spiel.Laeuft) return;
            var kopf = m_Core.Head;
            Wirken(t, kopf.position + kopf.forward * 0.4f - kopf.up * 0.15f, "Knopf");
        }

        // ---------- Anzeige ----------

        // Roter Rand vor den Augen bei einem Treffer.
        void BaueRand()
        {
            var go = DuellFx.Flaechenteil(PrimitiveType.Quad, m_Core.Head, new Vector3(0f, 0f, 0.25f), new Vector3(0.7f, 0.5f, 1f), new Color(1f, 0f, 0f, 0f));
            go.name = "Treffer Rand";
            m_Rand = go.GetComponent<Renderer>();
            m_Rand.enabled = false;
        }

        void Rand(float t)
        {
            if (m_Rand == null) return;
            var a = Mathf.Clamp01((m_RandBis - t) / 0.35f);
            m_Rand.enabled = a > 0f;
            if (a > 0f) DuellFx.Faerben(m_Rand, new Color(1f, 0.05f, 0f, 0.35f * a));
        }

        void BaueHinweis()
        {
            const float abstand = 1.5f;
            m_Hinweis = WorldUi.Panel("Duell Hinweis", transform, new Vector2(480f, 130f), abstand);
            M3.Text("Text", m_Hinweis, "Schau auf den Boden in die Richtung, in der dein Gegner\nstehen soll, und pinche. Er steht dann gut 5 m entfernt.",
                M3Theme.Type.BodyLarge, Vector2.zero, new Vector2(450f, 100f));
            WorldUi.PlaceInFront(m_Hinweis, m_Core.Head, abstand, -12f);
        }

        // Panel links unten, damit es den Gegner nicht verdeckt.
        void BauePanel()
        {
            const float abstand = 1.7f;
            m_Panel = WorldUi.Panel("Duell Panel", transform, new Vector2(440f, 400f), abstand);
            m_Status = M3.Text("Status", m_Panel, "", M3Theme.Type.TitleMedium, new Vector2(0f, 150f), new Vector2(410f, 40f));
            m_Meldung = M3.Text("Meldung", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, 110f), new Vector2(410f, 40f));
            M3.Button("Feuer", m_Panel, "Flammenwurf", M3Button.Variant.Filled, new Vector2(-105f, 56f), () => Knopf(Technik.Flammenwurf), "local_fire_department", 190f);
            M3.Button("Fels", m_Panel, "Felsstoß", M3Button.Variant.Tonal, new Vector2(105f, 56f), () => Knopf(Technik.Felsstoss), "bolt", 190f);
            M3.Button("Faust", m_Panel, "Steinfaust", M3Button.Variant.Tonal, new Vector2(-105f, -6f), () => Knopf(Technik.Steinfaust), "front_hand", 190f);
            M3.Button("Wand", m_Panel, "Steinwand", M3Button.Variant.Tonal, new Vector2(105f, -6f), () => Knopf(Technik.Steinwand), "shield", 190f);
            M3.Button("Neu", m_Panel, "Neues Duell", M3Button.Variant.Outlined, new Vector2(-105f, -68f), () => m_Spiel?.Neustart(true), "replay", 190f);
            M3.Button("Versetzen", m_Panel, "Gegner versetzen", M3Button.Variant.Outlined, new Vector2(105f, -68f), Versetzen, "my_location", 190f);
            m_Sensoren = M3.Text("Sensoren", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, -122f), new Vector2(420f, 44f));
            M3.Text("Tipp", m_Panel, "Schnipsen, dann Hand nach vorn: Feuer · Stampfen: Fels\nFaust nach vorn: Steinfaust · Hand offen halten: Wand",
                M3Theme.Type.BodyMedium, new Vector2(0f, -170f), new Vector2(420f, 44f));
            WorldUi.PlaceInFront(m_Panel, m_Core.Head, abstand, -28f, -55f);
        }

        void Versetzen()
        {
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            m_Spiel = null;
            if (m_Handflamme != null) Destroy(m_Handflamme);
            m_Core.Placer.RemoveAll();
            m_Core.Placer.ObjectPrefab = m_Anker;
            if (m_Panel != null) Destroy(m_Panel.gameObject);
            if (m_Leisten != null) Destroy(m_Leisten.gameObject);
            DuellHud.Zeit.Zuruecksetzen();
            m_Panel = null; m_Status = null; m_Meldung = null; m_Sensoren = null; m_Leisten = null;
            BaueHinweis();
            Debug.Log("[Duell] Gegner wird versetzt");
        }
    }
}
