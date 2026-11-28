using System.Collections.Generic;
using CardboardXR.Hands;
using CardboardXR.UI;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Monsterkampf: Zwei Monster kämpfen auf deinem Boden (oder im Stadion). Du wählst eins von drei
    // (Feuer-Echse, Wasser-Schildkröte, Blitz-Frettchen), der Gegner ist das nächste, die Kulisse im
    // Stadion gehört dem Gegner (Strand, Gewitter, Vulkan). Jedes Monster hat vier Angriffe: Fernangriff,
    // Nahkampf, Wurf oder Schutz, Spezial. Ausdauer (türkiser Balken) kostet jeder Angriff, auf null keucht
    // das Monster kurz. Nahkampf und Würfe werfen um. Befehle kommen über die Stimme, die VR-Fackel
    // (kurz Angriff, lang Wurf in der Nähe sonst Spezial, doppelt Ausweichen), den Kopf, die Hand und das
    // Panel. Über dem Monster steht bei jedem Befehl klein, woher er kam. Logs [Kampf].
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
        const float k_MusikLaut = 0.3f;     // leiser als zuvor (0,5): der Lautsprecher übertönt sonst das Mikrofon
        readonly List<(float zeit, Vector3 pos)> m_Handweg = new();
        readonly Vector3[] m_Gelenke = new Vector3[21];
        float m_ZeigenSeit = -1f;
        float m_GesteGesperrtBis;
        float m_HandZuletzt = -10f;
        string m_LetzteGeste = "";
        TMP_Text m_HandAnzeige;
        AudioSource m_MusikQuelle, m_SchleifeQuelle, m_PublikumQuelle;
        Transform m_Anker, m_StadionAnker;
        bool m_Arena;
        const float k_StadionMassstab = 0.75f;   // Monster rund 1,4 m groß
        const float k_StadionStand = 6.8f;       // du stehst knapp hinter dem Kampfkreis (Radius 6)
        AudioListener m_EigenesOhr;

        // Messwerte für das Protokoll, jede Sekunde eine Zeile, damit sich die Gesten an echte
        // Bewegungen anpassen lassen.
        float m_MessungAb;
        int m_BilderGesamt, m_BilderMitHand, m_Zeigehaende;
        float m_MaxSeitlich, m_MaxRunter, m_MinSichtWinkel = 999f;

        // Steuerung über Stimme und Kopf, beides stabiler als die Hand (siehe KampfSteuerung.cs)
        readonly KopfGesten m_Kopf = new();
        readonly List<Befehl> m_NeueBefehle = new();
        int m_SprachRunde = -1, m_SprachAb, m_SprachZustandAlt = -99, m_StilleLaeufe;
        string m_SprachText = "";
        float m_SprachLogAb;
        TMP_Text m_StimmeAnzeige;

        // VR-Fackel (Atom Lite per Bluetooth, Gemeinsam/Fackel.cs): kurz Angriff, lang Glutsturm,
        // doppelt Ausweichen. Die LED leuchtet orange wie die Echse, rot bei Treffer, weiß beim Ausweichen.
        bool m_Fackel;
        MonsterArt m_SpielerArt = KampfRegeln.Echse;
        int m_LebenVorher = -1;
        bool m_WichVorher;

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
            KampfFx.Lichthof = Resources.Load<Material>("KampfRes/Lichthof");
            KampfFx.LichthofFlaeche = Resources.Load<Material>("KampfRes/LichthofFlaeche");
            KampfFx.Funke = Resources.Load<Material>("KampfRes/Funke");
            KampfFx.Ring = Resources.Load<Material>("KampfRes/Ring");
            KampfFx.Klaue = Resources.Load<Material>("KampfRes/Klaue");
            Trainer.Vorlage = Resources.Load<GameObject>("KampfRes/Trainer");
            Trainer.Haut = Resources.Load<Material>("KampfRes/TrainerHaut");
            Trainer.Haare = Resources.Load<Material>("KampfRes/TrainerHaare");
            Trainer.Augen = Resources.Load<Material>("KampfRes/TrainerAugen");
            Trainer.Jacke = Resources.Load<Material>("KampfRes/TrainerJacke");
            Trainer.Hose = Resources.Load<Material>("KampfRes/TrainerHose");
            Trainer.Guertel = Resources.Load<Material>("KampfRes/TrainerGuertel");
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
            // Musik: kurzes Intro, dann nahtlose Schleife. Fehlt sie, die eigene Kampfmusik.
            var intro = Resources.Load<AudioClip>("KampfRes/KampfIntro");
            var schleife = Resources.Load<AudioClip>("KampfRes/KampfSchleife");
            m_MusikQuelle = Quelle(intro != null ? intro : m_Musik, intro == null, k_MusikLaut);
            if (intro != null && schleife != null) m_SchleifeQuelle = Quelle(schleife, true, k_MusikLaut);
            m_PublikumQuelle = Quelle(Resources.Load<AudioClip>("KampfRes/Klang/Publikum"), true, 0.2f);
            BaueHinweis();
            Debug.Log("[Kampf] Bereit: auf den Boden schauen und pinchen, um die Arena zu setzen");
        }

        public override void OnDemoExit(CoreServices core)
        {
            if (ReferenceEquals(PinchRouter.Handler, this)) PinchRouter.Clear();
            core.Placer.Placed -= OnPlatziert;
            if (core.Settings != null) core.Settings.OpenChanged -= OnEinstellungen;
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            if (m_StadionAnker != null) Destroy(m_StadionAnker.gameObject);
            if (m_Arena) { m_Arena = false; core.Apply(new CoreState(true, true, true)); Boden(true); }
            if (m_EigenesOhr != null) Destroy(m_EigenesOhr);
            KampfSprache.Stoppen();
            if (m_Fackel) { Gemeinsam.Fackel.Ereignis -= OnFackel; m_Fackel = false; }
            Gemeinsam.LedVerfolgung.Stoppen();
            Debug.Log("[Kampf] Verlassen");
        }

        void OnEinstellungen(bool offen)
        {
            if (m_Spiel != null) m_Spiel.Pausiert = offen;
            if (m_Spiel == null) return;
            foreach (var q in new[] { m_MusikQuelle, m_SchleifeQuelle, m_PublikumQuelle })
                if (q != null) { if (offen) q.Pause(); else q.UnPause(); }
        }

        void OnPlatziert(GameObject platziert)
        {
            platziert.transform.localPosition = Vector3.zero;
            m_Core.Placer.ObjectPrefab = null;
            m_Anker = platziert.transform;
            SpielBauen(m_Anker, KampfRegeln.k_Massstab, false);
            var abstand = Vector3.Distance(m_Core.Head.position, platziert.transform.position);
            Debug.Log($"[Kampf] Arena gesetzt, {abstand:F1} m entfernt");
            if (m_Hinweis != null) Destroy(m_Hinweis.gameObject);
            m_Hinweis = null;
            BauePanel();
            MusikStarten();
            KampfSprache.Starten();
            FackelAn();
        }

        void FackelAn()
        {
            if (m_Fackel) return;
            m_Fackel = true;
            Gemeinsam.Fackel.Starten();
            Gemeinsam.Fackel.Ereignis += OnFackel;
            Gemeinsam.Fackel.Farbe(m_SpielerArt.Farbe);
            // Die Kamera verfolgt die Fackel-LED (Magenta): nach links oder rechts wischen ist Ausweichen
            Gemeinsam.LedVerfolgung.Starten(m_Core.Head);
        }

        void OnFackel(Gemeinsam.FackelEreignis e)
        {
            if (m_Spiel == null || !m_Spiel.Laeuft || m_Spiel.Pausiert) return;
            Ausfuehren(e switch
            {
                Gemeinsam.FackelEreignis.Kurz => Befehl.Angriff,
                Gemeinsam.FackelEreignis.Lang => m_Spiel.LangerDruck(),
                Gemeinsam.FackelEreignis.Doppelt => Befehl.Ausweichen,
                _ => Befehl.Keiner,
            }, "Fackel");
        }

        // LED folgt dem Kampf: rot aufblitzen, wenn die Echse getroffen wird, weiß beim Ausweichen
        void FackelLicht()
        {
            if (!m_Fackel || m_Spiel == null || m_Spiel.Spieler == null) return;
            var s = m_Spiel.Spieler;
            if (m_LebenVorher >= 0 && s.Leben < m_LebenVorher) Gemeinsam.Fackel.Blitzen(Color.red, 0.35f);
            if (s.Weicht && !m_WichVorher) Gemeinsam.Fackel.Blitzen(Color.white, 0.3f);
            m_LebenVorher = s.Leben;
            m_WichVorher = s.Weicht;
        }

        AudioSource Quelle(AudioClip clip, bool schleife, float laut)
        {
            if (clip == null) return null;
            var q = gameObject.AddComponent<AudioSource>();
            q.clip = clip; q.loop = schleife; q.volume = laut; q.playOnAwake = false; q.spatialBlend = 0f;
            return q;
        }

        void MusikStarten()
        {
            if (m_MusikQuelle == null) return;
            m_MusikQuelle.Stop();
            if (m_SchleifeQuelle != null) m_SchleifeQuelle.Stop();
            var start = AudioSettings.dspTime + 0.1;
            m_MusikQuelle.PlayScheduled(start);
            if (m_SchleifeQuelle != null)
                m_SchleifeQuelle.PlayScheduled(start + (double)m_MusikQuelle.clip.samples / m_MusikQuelle.clip.frequency);
        }

        void MusikStoppen()
        {
            foreach (var q in new[] { m_MusikQuelle, m_SchleifeQuelle, m_PublikumQuelle })
                if (q != null) q.Stop();
        }

        void SpielBauen(Transform anker, float massstab, bool arena)
        {
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            if (Modell(m_SpielerArt).modell == null) m_SpielerArt = KampfRegeln.Echse;
            m_Spiel = KampfSpiel.Bauen(anker, Modell, m_SpielerArt, m_Core.Head, massstab, arena);
            if (m_Fackel) Gemeinsam.Fackel.Farbe(m_SpielerArt.Farbe);
            m_Spiel.Meldung += text => { if (m_Meldung != null) m_Meldung.text = text; };
            m_Spiel.Neustart();
        }

        // Figur und Material je Monsterart. Echse und Schildkröte hängen an der Szene, neuere Monster
        // liegen in Resources/KampfRes (Modell und Material mit dem Namen der Art).
        (GameObject modell, Material material) Modell(MonsterArt art)
        {
            if (art == KampfRegeln.Echse) return (m_Echse, m_EchseMaterial);
            if (art == KampfRegeln.Schildkroete) return (m_Schildkroete, m_SchildkroeteMaterial);
            return (Resources.Load<GameObject>("KampfRes/" + art.Modell), Resources.Load<Material>("KampfRes/" + art.Modell));
        }

        // Nächstes eigenes Monster wählen; der Gegner und die Kulisse wechseln mit.
        void MonsterWechseln()
        {
            if (m_Anker == null) return;
            var i = System.Array.IndexOf(KampfRegeln.Alle, m_SpielerArt);
            for (var n = 1; n <= KampfRegeln.Alle.Length; n++)
            {
                var art = KampfRegeln.Alle[(i + n) % KampfRegeln.Alle.Length];
                if (Modell(art).modell != null) { m_SpielerArt = art; break; }
            }
            SpielBauen(m_Arena ? m_StadionAnker : m_Anker, m_Arena ? k_StadionMassstab : KampfRegeln.k_Massstab, m_Arena);
            if (m_Panel != null) Destroy(m_Panel.gameObject);
            BauePanel();
            MusikStarten();
            Debug.Log($"[Kampf] Monster gewählt: {m_SpielerArt.Name}");
        }

        // Zwischen Zimmer (Kamerabild, kleine Arena am Boden) und Stadion (volle VR) umschalten.
        void Umschalten()
        {
            if (m_Anker == null) return;
            m_Arena = !m_Arena;
            if (m_Arena)
            {
                // Du stehst im eigenen Trainerfeld (Arena +7,6), die Arenamitte liegt vor dir am Boden.
                var kopf = m_Core.Head;
                var vor = Vector3.ProjectOnPlane(kopf.forward, Vector3.up);
                if (vor.sqrMagnitude < 1e-4f) vor = Vector3.forward;
                vor.Normalize();
                var fuss = new Vector3(kopf.position.x, m_Anker.position.y, kopf.position.z);
                if (m_StadionAnker == null) m_StadionAnker = new GameObject("Stadion Anker").transform;
                m_StadionAnker.SetPositionAndRotation(fuss + vor * (k_StadionStand * k_StadionMassstab), Quaternion.LookRotation(-vor, Vector3.up));
                m_Core.Apply(new CoreState(true, false, true));
                Boden(false);
                SpielBauen(m_StadionAnker, k_StadionMassstab, true);
                if (m_PublikumQuelle != null) m_PublikumQuelle.Play();
                Debug.Log("[Kampf] Stadion-Modus");
            }
            else
            {
                m_Core.Apply(new CoreState(true, true, true));
                Boden(true);
                SpielBauen(m_Anker, KampfRegeln.k_Massstab, false);
                if (m_PublikumQuelle != null) m_PublikumQuelle.Stop();
                Debug.Log("[Kampf] Zimmer-Modus");
            }
            if (m_Panel != null) Destroy(m_Panel.gameObject);
            BauePanel();
        }

        // Der dunkle Rasterboden der Demo-Szene (für VR ohne Kamerabild) liegt im Stadion im Weg.
        void Boden(bool sichtbar)
        {
            foreach (var go in gameObject.scene.GetRootGameObjects())
                if (go.name == "Environment")
                {
                    var boden = go.transform.Find("Floor");
                    if (boden != null) boden.gameObject.SetActive(sichtbar);
                }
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
            m_Status.text = $"{m_Spiel.SpielerArt.Kurz} {s.Leben} · Kraft {s.Ausdauer:F0}   |   {m_Spiel.GegnerArt.Kurz} {g.Leben}";
            Stimme();
            Kopf();
            Gesten();
            FackelLicht();
        }

        // Führt einen Befehl aus, egal woher er kommt, und zeigt ihn groß über der Echse.
        void Ausfuehren(Befehl b, string quelle)
        {
            if (m_Spiel == null) return;
            var kopf = m_Core.Head;
            Vector3? punkt = null;
            if (KampfRegeln.BodenPunkt(new Ray(kopf.position, kopf.forward), m_Spiel.transform.position.y, out var p)) punkt = p;
            var rechts = Vector3.ProjectOnPlane(kopf.right, Vector3.up).normalized;
            var text = m_Spiel.Befehlen(b, punkt, rechts);
            Debug.Log($"[Kampf] Befehl {b} von {quelle}: {(text ?? "geht gerade nicht")}");
            if (text == null) return;
            m_Spiel.Ruf(text, quelle);
            m_LetzteGeste = $"{text} ({quelle})";
        }

        // Liest neue Befehlswörter aus der Spracherkennung.
        void Stimme()
        {
            var zustand = KampfSprache.Zustand;
            if (zustand != m_SprachZustandAlt)
            {
                Debug.Log($"[Kampf] Stimme Zustand {m_SprachZustandAlt} -> {zustand}: {KampfSprache.Beschreibung(zustand)}");
                m_SprachZustandAlt = zustand;
            }
            if (m_StimmeAnzeige != null)
                m_StimmeAnzeige.text = KampfSprache.Beschreibung(zustand) + (m_LetzteGeste.Length > 0 ? "   ·   zuletzt: " + m_LetzteGeste : "");
            if (zustand != 2) return;
            var runde = KampfSprache.Runde;
            if (runde != m_SprachRunde)
            {
                if (m_SprachRunde >= 0 && m_SprachText.Length == 0) m_StilleLaeufe++;
                if (m_StilleLaeufe > 0 && m_StilleLaeufe % 5 == 0) Debug.Log($"[Kampf] Stimme: {m_StilleLaeufe} Läufe ohne ein Wort");
                m_SprachRunde = runde; m_SprachAb = 0; m_SprachText = "";
            }
            var text = KampfSprache.Text;
            if (text == m_SprachText) return;
            m_SprachText = text;
            m_NeueBefehle.Clear();
            m_SprachAb = KampfBefehle.Lesen(text, m_SprachAb, m_NeueBefehle);
            if (m_NeueBefehle.Count > 0 || Time.time >= m_SprachLogAb)
            {
                m_SprachLogAb = Time.time + 1f;
                Debug.Log($"[Kampf] Stimme hört: '{text}'");
            }
            if (!m_Spiel.Laeuft || m_Spiel.Pausiert) return;
            foreach (var b in m_NeueBefehle) Ausfuehren(b, "Stimme");
        }

        // Kopf zur Seite kippen: ausweichen in diese Richtung. Nicken: angreifen.
        void Kopf()
        {
            var g = m_Kopf.Schritt(Time.time, m_Core.Head.rotation);
            if (g == KopfGeste.Keine) return;
            Debug.Log($"[Kampf] Kopfgeste {g}, Neigung {m_Kopf.LetzteNeigung:F0}, Nick {m_Kopf.LetzterNick:F0}");
            if (!m_Spiel.Laeuft || m_Spiel.Pausiert) return;
            Ausfuehren(g == KopfGeste.NeigenLinks ? Befehl.Links : g == KopfGeste.NeigenRechts ? Befehl.Rechts : Befehl.Angriff, "Kopf");
        }

        // Liest die Hand und löst bei einer erkannten Geste den passenden Angriff aus. Geht die Hand
        // verloren, beginnt die Messung neu, es wird nichts ausgelöst.
        void Gesten()
        {
            var wisch = Gemeinsam.LedVerfolgung.NaechsterWisch();
            if (wisch is Gemeinsam.Wisch.Links or Gemeinsam.Wisch.Rechts && m_Spiel != null && m_Spiel.Laeuft && !m_Spiel.Pausiert)
            {
                Ausloesen(wisch == Gemeinsam.Wisch.Rechts ? Geste.WischenRechts : Geste.WischenLinks);
                return;
            }
            var hand = m_Core.HandTracker;
            var t = Time.time;
            var erkannt = hand != null && hand.IsTracking && !hand.IsPaused;
            Messen(erkannt);
            if (m_HandAnzeige != null)
                m_HandAnzeige.text = (erkannt ? "Hand: erkannt" : "Hand: nicht im Bild") + (m_Fackel ? "   ·   " + Gemeinsam.Fackel.Zustand : "");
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
            // Im Kopfraum messen: dreht oder geht der Spieler mit dem Handy, wandert die Hand in der
            // Welt mit, im Kopfraum aber nicht. So löst nur ein echter Schwung der Hand aus.
            m_Handweg.Add((t, m_Core.Head.InverseTransformPoint(KampfGesten.Handmitte(m_Gelenke))));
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

            // Mit verbundener Fackel steuert die Fackel. Die Hand, die sie hält, löste sonst beim
            // Drücken Wischer aus (im Spiel 7 ungewollte Ausweicher in 45 s).
            if (Gemeinsam.Fackel.Verbunden) return;
            var geste = KampfGesten.Schwung(m_Handweg, Vector3.right, Vector3.up);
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
                    m_MaxSeitlich = Mathf.Max(m_MaxSeitlich, Mathf.Abs(weg.x) / dauer);
                    m_MaxRunter = Mathf.Max(m_MaxRunter, -weg.y / dauer);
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
            m_Handweg.Clear();
            m_ZeigenSeit = -1f;
            Debug.Log($"[Kampf] Geste {geste}");
            Ausfuehren(geste switch
            {
                Geste.Zeigen => Befehl.Feuer,
                Geste.Kratzen => Befehl.Kratzer,
                Geste.WischenRechts => Befehl.Rechts,
                Geste.WischenLinks => Befehl.Links,
                _ => Befehl.Keiner,
            }, "Hand");
        }

        void BaueHinweis()
        {
            const float abstand = 1.5f;
            m_Hinweis = WorldUi.Panel("Kampf Hinweis", transform, new Vector2(460f, 120f), abstand);
            M3.Text("Text", m_Hinweis, "Schau auf den Boden, etwa 2 m vor dir, und pinche.\nDort steht dann die Arena.",
                M3Theme.Type.BodyLarge, Vector2.zero, new Vector2(420f, 90f));
            WorldUi.PlaceInFront(m_Hinweis, m_Core.Head, abstand, -12f);
        }

        // Das Kampfpanel steht links neben der Arena, damit es die Figuren nicht verdeckt. Oben die vier
        // Angriffe des eigenen Monsters, darunter Ausweichen und die Wahl des Monsters.
        void BauePanel()
        {
            const float abstand = 1.3f;
            m_Panel = WorldUi.Panel("Kampf Panel", transform, new Vector2(440f, 480f), abstand);
            m_Status = M3.Text("Status", m_Panel, "", M3Theme.Type.TitleMedium, new Vector2(0f, 205f), new Vector2(410f, 40f));
            m_Meldung = M3.Text("Meldung", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, 165f), new Vector2(410f, 44f));
            var a = m_SpielerArt.Angriffe;
            var befehle = new[] { Befehl.Feuer, Befehl.Kratzer, Befehl.Wurf, Befehl.Spezial };
            var symbole = new[] { "bolt", "front_hand", "sports_kabaddi", "auto_awesome" };
            for (var i = 0; i < 4; i++)
            {
                var b = befehle[i];
                M3.Button("Angriff" + i, m_Panel, a[i].Name, i == 0 ? M3Button.Variant.Filled : M3Button.Variant.Tonal,
                    new Vector2(i % 2 == 0 ? -105f : 105f, i < 2 ? 112f : 52f), () => Ausfuehren(b, "Knopf"), symbole[i], 200f);
            }
            M3.Button("Ausweichen", m_Panel, "Ausweichen", M3Button.Variant.Tonal, new Vector2(-105f, -8f),
                () => Ausfuehren(Befehl.Ausweichen, "Knopf"), "open_with", 200f);
            M3.Button("Monster", m_Panel, "Monster wechseln", M3Button.Variant.Outlined, new Vector2(105f, -8f),
                MonsterWechseln, "pets", 200f);
            M3.Button("Neu", m_Panel, "Neu", M3Button.Variant.Outlined, new Vector2(-138f, -68f),
                () => { m_Spiel?.Neustart(); MusikStarten(); }, "replay", 130f);
            M3.Button("Modus", m_Panel, m_Arena ? "Zimmer" : "Stadion", M3Button.Variant.Filled, new Vector2(0f, -68f),
                Umschalten, m_Arena ? "view_in_ar" : "emoji_events", 130f);
            M3.Button("Versetzen", m_Panel, "Versetzen", M3Button.Variant.Outlined, new Vector2(138f, -68f),
                Versetzen, "my_location", 130f);
            m_HandAnzeige = M3.Text("Hand", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, -110f), new Vector2(420f, 22f));
            m_StimmeAnzeige = M3.Text("Stimme", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, -134f), new Vector2(420f, 22f));
            M3.Text("Tipp", m_Panel, "Rufe: Feuer · Schlag · Wurf · Spezial · Weg · Links · Rechts\nFackel: kurz Angriff · lang Wurf (nah) oder Spezial · doppelt Ausweichen\nKraftbalken (türkis) leer: dein Monster keucht und kann kurz nichts",
                M3Theme.Type.BodyMedium, new Vector2(0f, -185f), new Vector2(420f, 64f));
            WorldUi.PlaceInFront(m_Panel, m_Core.Head, abstand, -18f, -38f);
        }

        void Versetzen()
        {
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            m_Spiel = null;
            if (m_Arena) { m_Arena = false; m_Core.Apply(new CoreState(true, true, true)); Boden(true); }
            if (m_StadionAnker != null) Destroy(m_StadionAnker.gameObject);
            m_Core.Placer.RemoveAll();
            m_Core.Placer.ObjectPrefab = m_ArenaAnker;
            if (m_Panel != null) Destroy(m_Panel.gameObject);
            m_Panel = null; m_Status = null; m_Meldung = null; m_HandAnzeige = null; m_StimmeAnzeige = null;
            MusikStoppen();
            BaueHinweis();
            Debug.Log("[Kampf] Arena wird versetzt");
        }
    }
}
