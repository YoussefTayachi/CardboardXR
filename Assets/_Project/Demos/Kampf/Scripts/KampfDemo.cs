using System.Collections.Generic;
using CardboardXR.Hands;
using CardboardXR.UI;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Monsterkampf: Eine Feuer-Echse (du) und eine Wasser-Schildkröte (der Computer) kämpfen auf deinem
    // Boden. Schau auf den Boden und pinche: dort steht die Arena, 2,4 m breit, vorn bei dir die Echse.
    // Dann pinchst du auf eine Stelle in der Arena, und die Echse läuft dorthin. Angriffe kommen über
    // Gesten der Hand (KampfGesten): auf die Schildkröte zeigen ist Flammenwurf, schnell nach unten
    // kratzen ist Kratzer, schnell nach rechts oder links wischen ist Ausweichen. Das Panel links hat
    // dieselben Aktionen als Knöpfe. Während des Kampfs läuft eigene Kampfmusik in Schleife. Wasser ist stark gegen Feuer: Weich dem Wasserstrahl aus, wenn der
    // blaue Streifen am Boden erscheint. Der Kampf pausiert, solange das Einstellungspanel offen ist.
    // Ein verlorener Hand-Tracker bricht nichts ab: das Laufziel bleibt, bis die Echse ankommt.
    // Logs [Kampf].
    public class KampfDemo : Demo, IPinchHandler
    {
        [SerializeField] GameObject m_ArenaAnker;
        [SerializeField] GameObject m_Echse;
        [SerializeField] Material m_EchseMaterial;
        [SerializeField] GameObject m_Schildkroete;
        [SerializeField] Material m_SchildkroeteMaterial;
        [SerializeField] Material m_FlammeHell, m_Flamme, m_Rauch, m_Glut, m_Gischt, m_Punkt, m_Flaeche;
        [SerializeField] AudioClip m_Musik;

        const float k_GestenPause = 0.6f;   // s nach einer Geste, bis die nächste zählt
        readonly List<(float zeit, Vector3 pos)> m_Handweg = new();
        readonly Vector3[] m_Gelenke = new Vector3[21];
        float m_ZeigenSeit = -1f;
        float m_GesteGesperrtBis;
        float m_HandZuletzt = -10f;
        string m_LetzteGeste = "";
        TMP_Text m_HandAnzeige;
        AudioSource m_MusikQuelle;
        AudioListener m_EigenesOhr;

        // Messwerte für das Protokoll, jede Sekunde eine Zeile, damit sich die Gesten an echte
        // Bewegungen anpassen lassen.
        float m_MessungAb;
        int m_BilderGesamt, m_BilderMitHand, m_Zeigehaende;
        float m_MaxSeitlich, m_MaxRunter, m_MinSichtWinkel = 999f;

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void KampfAudioWiedergabe();
#endif

        CoreServices m_Core;
        KampfSpiel m_Spiel;
        RectTransform m_Hinweis;
        RectTransform m_Panel;
        TMP_Text m_Status;
        TMP_Text m_Meldung;

        public override void OnDemoEnter(CoreServices core)
        {
            m_Core = core;
            KampfFx.FlammeHell = m_FlammeHell; KampfFx.Flamme = m_Flamme; KampfFx.Rauch = m_Rauch;
            KampfFx.Glut = m_Glut; KampfFx.Gischt = m_Gischt; KampfFx.Punkt = m_Punkt; KampfFx.Flaeche = m_Flaeche;
            core.Placer.ObjectPrefab = m_ArenaAnker;
            core.Placer.Placed += OnPlatziert;
            if (core.Settings != null) core.Settings.OpenChanged += OnEinstellungen;
            PinchRouter.Handler = this;
            // Core hat kein AudioListener, ohne ihn ist jeder Ton stumm. Für die Demo an den Kopf hängen.
            if (FindAnyObjectByType<AudioListener>() == null)
                m_EigenesOhr = core.Head.gameObject.AddComponent<AudioListener>();
#if UNITY_IOS && !UNITY_EDITOR
            KampfAudioWiedergabe();
#endif
            if (m_Musik != null)
            {
                m_MusikQuelle = gameObject.AddComponent<AudioSource>();
                m_MusikQuelle.clip = m_Musik; m_MusikQuelle.loop = true; m_MusikQuelle.volume = 0.45f;
                m_MusikQuelle.playOnAwake = false; m_MusikQuelle.spatialBlend = 0f;
            }
            BaueHinweis();
            Debug.Log("[Kampf] Bereit: auf den Boden schauen und pinchen, um die Arena zu setzen");
        }

        public override void OnDemoExit(CoreServices core)
        {
            if (ReferenceEquals(PinchRouter.Handler, this)) PinchRouter.Clear();
            core.Placer.Placed -= OnPlatziert;
            if (core.Settings != null) core.Settings.OpenChanged -= OnEinstellungen;
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            if (m_EigenesOhr != null) Destroy(m_EigenesOhr);
            Debug.Log("[Kampf] Verlassen");
        }

        void OnEinstellungen(bool offen)
        {
            if (m_Spiel != null) m_Spiel.Pausiert = offen;
            if (m_MusikQuelle != null && m_Spiel != null) { if (offen) m_MusikQuelle.Pause(); else m_MusikQuelle.UnPause(); }
        }

        void OnPlatziert(GameObject platziert)
        {
            platziert.transform.localPosition = Vector3.zero;
            m_Core.Placer.ObjectPrefab = null;
            m_Spiel = KampfSpiel.Bauen(platziert.transform, m_Echse, m_EchseMaterial, m_Schildkroete, m_SchildkroeteMaterial, m_Core.Head);
            m_Spiel.Meldung += text => { if (m_Meldung != null) m_Meldung.text = text; };
            var abstand = Vector3.Distance(m_Core.Head.position, platziert.transform.position);
            Debug.Log($"[Kampf] Arena gesetzt, {abstand:F1} m entfernt");
            if (m_Hinweis != null) Destroy(m_Hinweis.gameObject);
            m_Hinweis = null;
            BauePanel();
            m_Spiel.Neustart();
            if (m_MusikQuelle != null) m_MusikQuelle.Play();
        }

        // Nach dem Setzen: ein Pinch auf den Boden der Arena lässt die Echse dorthin laufen. Vorher
        // geht der Pinch weiter an den Placer, der die Arena setzt.
        public bool TryBeginPinch(GameObject gazeTarget, PinchSource source)
        {
            if (m_Spiel == null || !m_Spiel.Laeuft || m_Spiel.Pausiert) return false;
            var kopf = m_Core.Head;
            if (!KampfRegeln.BodenPunkt(new Ray(kopf.position, kopf.forward), m_Spiel.transform.position.y, out var punkt)) return false;
            if (!m_Spiel.Trifft(punkt)) return false;
            m_Spiel.LaufeZu(punkt);
            return true;
        }

        public void EndPinch() { }

        void Update()
        {
            if (m_Spiel == null || m_Status == null) return;
            var s = m_Spiel.Spieler;
            var g = m_Spiel.Gegner;
            m_Status.text = $"Echse {s.Leben}   ·   Schildkröte {g.Leben}";
            Gesten();
        }

        // Liest die Hand und löst bei einer erkannten Geste den passenden Angriff aus. Geht die Hand
        // verloren, beginnt die Messung neu, es wird nichts ausgelöst.
        void Gesten()
        {
            var hand = m_Core.HandTracker;
            var t = Time.time;
            var erkannt = hand != null && hand.IsTracking && !hand.IsPaused;
            Messen(erkannt);
            if (m_HandAnzeige != null)
                m_HandAnzeige.text = (erkannt ? "Hand erkannt" : "Keine Hand") + (m_LetzteGeste.Length > 0 ? "   ·   zuletzt: " + m_LetzteGeste : "");
            if (!m_Spiel.Laeuft || m_Spiel.Pausiert) { m_Handweg.Clear(); m_ZeigenSeit = -1f; return; }
            if (!erkannt)
            {
                // Kurze Aussetzer (schnelle Bewegung verschwimmt) überbrücken, längere beenden den Verlauf.
                m_ZeigenSeit = -1f;
                if (t - m_HandZuletzt > KampfGesten.k_Aussetzer) m_Handweg.Clear();
                return;
            }
            m_HandZuletzt = t;
            System.Array.Copy(hand.Joints, m_Gelenke, m_Gelenke.Length);
            m_Handweg.Add((t, KampfGesten.Handmitte(m_Gelenke)));
            while (m_Handweg.Count > 0 && t - m_Handweg[0].zeit > 0.6f) m_Handweg.RemoveAt(0);
            if (t < m_GesteGesperrtBis) return;

            // Zeigen auf die Schildkröte: Fingerspitze aus Sicht der Augen über ihr, oder Finger zeigt in 3D auf sie
            var ziel = m_Spiel.Gegner.transform.position + Vector3.up * 0.15f;
            var trifft = KampfGesten.LiegtUeber(m_Core.Head.position, m_Gelenke[8], ziel) || KampfGesten.ZeigtAuf(m_Gelenke, ziel);
            if (KampfGesten.IstZeigehand(m_Gelenke) && trifft)
            {
                if (m_ZeigenSeit < 0f) m_ZeigenSeit = t;
                if (t - m_ZeigenSeit >= KampfGesten.k_ZeigenHalten) { Ausloesen(Geste.Zeigen); return; }
            }
            else m_ZeigenSeit = -1f;

            var geste = KampfGesten.Schwung(m_Handweg, m_Core.Head.right, Vector3.up);
            if (geste != Geste.Keine) Ausloesen(geste);
        }

        // Sammelt je Sekunde: wie oft die Hand erkannt ist, wie schnell sie sich höchstens bewegt hat,
        // wie oft eine Zeigehand erkannt wurde und wie nah die Fingerspitze dem Gegner kam.
        void Messen(bool erkannt)
        {
            var t = Time.time;
            m_BilderGesamt++;
            if (erkannt)
            {
                m_BilderMitHand++;
                var j = m_Core.HandTracker.Joints;
                if (KampfGesten.IstZeigehand(j)) m_Zeigehaende++;
                if (m_Spiel != null)
                {
                    var auge = m_Core.Head.position;
                    var ziel = m_Spiel.Gegner.transform.position + Vector3.up * 0.15f;
                    m_MinSichtWinkel = Mathf.Min(m_MinSichtWinkel, Vector3.Angle(j[8] - auge, ziel - auge));
                }
                if (m_Handweg.Count >= 2)
                {
                    var a = m_Handweg[0]; var b = m_Handweg[m_Handweg.Count - 1];
                    var dauer = Mathf.Max(b.zeit - a.zeit, 0.02f);
                    var weg = b.pos - a.pos;
                    m_MaxSeitlich = Mathf.Max(m_MaxSeitlich, Mathf.Abs(Vector3.Dot(weg, m_Core.Head.right)) / dauer);
                    m_MaxRunter = Mathf.Max(m_MaxRunter, -Vector3.Dot(weg, Vector3.up) / dauer);
                }
            }
            if (t - m_MessungAb < 1f) return;
            if (m_BilderMitHand > 0)
                Debug.Log($"[Kampf] Messung: Hand {100 * m_BilderMitHand / Mathf.Max(1, m_BilderGesamt)} % der Bilder, " +
                          $"Zeigehand {m_Zeigehaende}, kleinster Sichtwinkel {m_MinSichtWinkel:F0} Grad, " +
                          $"max seitlich {m_MaxSeitlich:F2} m/s, max runter {m_MaxRunter:F2} m/s, Verlauf {m_Handweg.Count}");
            m_MessungAb = t; m_BilderGesamt = 0; m_BilderMitHand = 0; m_Zeigehaende = 0;
            m_MaxSeitlich = 0f; m_MaxRunter = 0f; m_MinSichtWinkel = 999f;
        }

        void Ausloesen(Geste geste)
        {
            m_GesteGesperrtBis = Time.time + k_GestenPause;
            m_Handweg.Clear(); m_ZeigenSeit = -1f;
            var rechts = m_Core.Head.right;
            switch (geste)
            {
                case Geste.Zeigen: m_Spiel.Angreifen(KampfRegeln.Flammenwurf); break;
                case Geste.Kratzen: m_Spiel.Angreifen(KampfRegeln.Kratzer); break;
                case Geste.WischenRechts: m_Spiel.SpielerWeicht(rechts); break;
                case Geste.WischenLinks: m_Spiel.SpielerWeicht(-rechts); break;
            }
            m_LetzteGeste = geste switch
            {
                Geste.Zeigen => "Flammenwurf",
                Geste.Kratzen => "Kratzer",
                Geste.WischenRechts => "Ausweichen rechts",
                Geste.WischenLinks => "Ausweichen links",
                _ => "",
            };
            Debug.Log($"[Kampf] Geste {geste}");
        }

        void BaueHinweis()
        {
            const float abstand = 1.5f;
            m_Hinweis = WorldUi.Panel("Kampf Hinweis", transform, new Vector2(460f, 120f), abstand);
            M3.Text("Text", m_Hinweis, "Schau auf den Boden, etwa 2 m vor dir, und pinche.\nDort steht dann die Arena.",
                M3Theme.Type.BodyLarge, Vector2.zero, new Vector2(420f, 90f));
            WorldUi.PlaceInFront(m_Hinweis, m_Core.Head, abstand, -12f);
        }

        // Das Kampfpanel steht links neben der Arena, damit es die Figuren nicht verdeckt.
        void BauePanel()
        {
            const float abstand = 1.3f;
            m_Panel = WorldUi.Panel("Kampf Panel", transform, new Vector2(420f, 380f), abstand);
            m_Status = M3.Text("Status", m_Panel, "", M3Theme.Type.TitleMedium, new Vector2(0f, 130f), new Vector2(390f, 40f));
            m_Meldung = M3.Text("Meldung", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, 88f), new Vector2(390f, 44f));
            M3.Button("Flammenwurf", m_Panel, "Flammenwurf", M3Button.Variant.Filled, new Vector2(-100f, 32f),
                () => m_Spiel?.Angreifen(KampfRegeln.Flammenwurf), "bolt", 180f);
            M3.Button("Kratzer", m_Panel, "Kratzer", M3Button.Variant.Tonal, new Vector2(100f, 32f),
                () => m_Spiel?.Angreifen(KampfRegeln.Kratzer), "front_hand", 180f);
            M3.Button("Ausweichen", m_Panel, "Ausweichen", M3Button.Variant.Tonal, new Vector2(0f, -32f),
                () => m_Spiel?.SpielerWeicht(), "open_with", 380f);
            M3.Button("Neu", m_Panel, "Neue Runde", M3Button.Variant.Outlined, new Vector2(-100f, -100f),
                () => m_Spiel?.Neustart(), "replay", 180f);
            M3.Button("Versetzen", m_Panel, "Arena versetzen", M3Button.Variant.Outlined, new Vector2(100f, -100f),
                Versetzen, "my_location", 180f);
            m_HandAnzeige = M3.Text("Hand", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, -138f), new Vector2(400f, 24f));
            M3.Text("Tipp", m_Panel, "Zeigen: Flamme · Kratzen: Kratzer · Wischen: Ausweichen\nPinch auf die Arena: laufen",
                M3Theme.Type.BodyMedium, new Vector2(0f, -168f), new Vector2(400f, 40f));
            WorldUi.PlaceInFront(m_Panel, m_Core.Head, abstand, -18f, -38f);
        }

        void Versetzen()
        {
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            m_Spiel = null;
            m_Core.Placer.RemoveAll();
            m_Core.Placer.ObjectPrefab = m_ArenaAnker;
            if (m_Panel != null) Destroy(m_Panel.gameObject);
            m_Panel = null; m_Status = null; m_Meldung = null; m_HandAnzeige = null;
            if (m_MusikQuelle != null) m_MusikQuelle.Stop();
            BaueHinweis();
            Debug.Log("[Kampf] Arena wird versetzt");
        }
    }
}
