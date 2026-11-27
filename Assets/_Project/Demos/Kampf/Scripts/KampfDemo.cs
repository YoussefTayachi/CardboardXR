using CardboardXR.Hands;
using CardboardXR.UI;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Monsterkampf: Eine Feuer-Echse (du) und eine Wasser-Schildkröte (der Computer) kämpfen auf deinem
    // Boden. Schau auf den Boden und pinche: dort steht die Arena, 2,4 m breit, vorn bei dir die Echse.
    // Dann pinchst du auf eine Stelle in der Arena, und die Echse läuft dorthin. Angriffe und Ausweichen
    // kommen über das Panel links. Wasser ist stark gegen Feuer: Weich dem Wasserstrahl aus, wenn der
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
            BaueHinweis();
            Debug.Log("[Kampf] Bereit: auf den Boden schauen und pinchen, um die Arena zu setzen");
        }

        public override void OnDemoExit(CoreServices core)
        {
            if (ReferenceEquals(PinchRouter.Handler, this)) PinchRouter.Clear();
            core.Placer.Placed -= OnPlatziert;
            if (core.Settings != null) core.Settings.OpenChanged -= OnEinstellungen;
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            Debug.Log("[Kampf] Verlassen");
        }

        void OnEinstellungen(bool offen)
        {
            if (m_Spiel != null) m_Spiel.Pausiert = offen;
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
            m_Panel = WorldUi.Panel("Kampf Panel", transform, new Vector2(420f, 330f), abstand);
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
            M3.Text("Tipp", m_Panel, "Pinche auf den Boden der Arena, um zu laufen.", M3Theme.Type.BodyMedium,
                new Vector2(0f, -145f), new Vector2(390f, 30f));
            WorldUi.PlaceInFront(m_Panel, m_Core.Head, abstand, -18f, -38f);
        }

        void Versetzen()
        {
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            m_Spiel = null;
            m_Core.Placer.RemoveAll();
            m_Core.Placer.ObjectPrefab = m_ArenaAnker;
            if (m_Panel != null) Destroy(m_Panel.gameObject);
            m_Panel = null; m_Status = null; m_Meldung = null;
            BaueHinweis();
            Debug.Log("[Kampf] Arena wird versetzt");
        }
    }
}
