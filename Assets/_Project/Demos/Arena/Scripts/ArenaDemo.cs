using CardboardXR.Demos.Duell;
using CardboardXR.UI;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Arena
{
    // Elementduell in voller VR: eine Arena mit Publikum um dich herum, du stehst an deinem Startpunkt,
    // der Gegner 6 m vor dir. Du wählst dein Element und ob du gegen den Computer kämpfst, ein Spiel im
    // WLAN erstellst oder einem beitrittst (DuellNetz). Ausweichen: im Zimmer wirklich zur Seite gehen
    // oder ducken, die Arena bewegt sich nicht mit (kein Schwindel). Achtung: ohne Kamerabild siehst du
    // dein Zimmer nicht, also Platz schaffen. Logs [Arena] und [Duell].
    public class ArenaDemo : Demo
    {
        public const float k_Abstand = 6f;

        [SerializeField] DuellAssets m_Assets;
        [SerializeField] Material m_Boden, m_Stein, m_Himmel, m_Banner;

        CoreServices m_Core;
        ArenaBau m_Arena;
        DuellSpiel m_Spiel;
        DuellEingabe m_Eingabe;
        DuellNetz m_Netz;
        DuellHud.Leisten m_Leisten;
        RectTransform m_Menue, m_Panel;
        TMP_Text m_Status, m_Meldung, m_NetzText;
        Element m_Element = Element.Feuer;
        Vector3 m_SpielerFuss, m_GegnerFuss;
        Renderer m_Rand;
        float m_RandBis;
        AudioSource m_Menge, m_Musik;
        DuellHaende m_Haende;
        DuellRahmen m_Rahmen;
        DuellHud.Technikkarte m_Karte;
        DuellHud.Fadenkreuz m_Kreuz;
        Color m_Umgebung;
        UnityEngine.Rendering.AmbientMode m_UmgebungArt;

        public override void OnDemoEnter(CoreServices core)
        {
            m_Core = core;
            m_Assets.Anwenden(core.Head);
            ArenaBau.Boden = m_Boden; ArenaBau.Stein = m_Stein; ArenaBau.Himmel = m_Himmel; ArenaBau.Banner = m_Banner;
            if (core.Settings != null) core.Settings.OpenChanged += OnEinstellungen;

            // Boden: aus der Raumerkennung, sonst 1,6 m unter dem Kopf
            var kopf = core.Head.position;
            var boden = Shader.GetGlobalFloat("_BoundaryFloor");
            if (boden > kopf.y - 0.8f || boden < kopf.y - 2.4f) boden = kopf.y - 1.6f;
            var vorn = core.Head.forward; vorn.y = 0f;
            if (vorn.sqrMagnitude < 1e-4f) vorn = Vector3.forward;
            vorn.Normalize();
            m_SpielerFuss = new Vector3(kopf.x, boden, kopf.z);
            m_GegnerFuss = m_SpielerFuss + vorn * k_Abstand;
            var mitte = m_SpielerFuss + vorn * (k_Abstand * 0.5f);
            m_Arena = ArenaBau.Bauen(transform, mitte, Quaternion.LookRotation(vorn), 18);

            m_UmgebungArt = RenderSettings.ambientMode; m_Umgebung = RenderSettings.ambientLight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.33f, 0.45f);

            m_Eingabe = gameObject.AddComponent<DuellEingabe>();
            m_Eingabe.Starten(core);
            m_Eingabe.Erkannt += OnSignal;
            m_Haende = DuellHaende.Starten(m_Eingabe.Quelle, m_Element);
            m_Rahmen = DuellRahmen.Bauen(core.Head, m_Eingabe.Quelle);
            m_Rand = DuellHudRand.Bauen(core.Head);
            m_Menge = DuellKlang.Schleife(DuellKlang.Menge, transform, 0.22f);
            m_Arena.Tafel("ELEMENTDUELL");
            BaueElementwahl();
            Debug.Log($"[Arena] Bereit, Boden {boden:F2}, Kopf {kopf.y:F2}");
        }

        public override void OnDemoExit(CoreServices core)
        {
            if (core.Settings != null) core.Settings.OpenChanged -= OnEinstellungen;
            if (m_Eingabe != null) m_Eingabe.Beenden();
            if (m_Netz != null) m_Netz.Beenden();
            if (m_Rand != null) Destroy(m_Rand.gameObject);
            if (m_Leisten != null) Destroy(m_Leisten.gameObject);
            if (m_Haende != null) Destroy(m_Haende.gameObject);
            if (m_Rahmen != null) Destroy(m_Rahmen.gameObject);
            KampfAnzeigenWeg();
            RenderSettings.ambientMode = m_UmgebungArt; RenderSettings.ambientLight = m_Umgebung;
            DuellHud.Zeit.Zuruecksetzen();
            Debug.Log("[Arena] Verlassen");
        }

        void OnEinstellungen(bool offen) { if (m_Spiel != null && !m_Spiel.ImNetz) m_Spiel.Pausiert = offen; }

        // ---------- Menü ----------

        RectTransform NeuesMenue(string titel, float hoehe)
        {
            if (m_Menue != null) Destroy(m_Menue.gameObject);
            const float abstand = 1.6f;
            m_Menue = WorldUi.Panel("Arena Menue", transform, new Vector2(560f, hoehe), abstand);
            M3.Text("Titel", m_Menue, titel, M3Theme.Type.TitleMedium, new Vector2(0f, hoehe * 0.5f - 40f), new Vector2(520f, 40f));
            WorldUi.PlaceInFront(m_Menue, m_Core.Head, abstand, -8f);
            return m_Menue;
        }

        void BaueElementwahl()
        {
            var m = NeuesMenue("Wähle dein Element", 330f);
            DuellDemo.ElementKnoepfe(m, 70f, WaehleElement);
            M3.Text("Tipp", m, "Ohne Kamerabild siehst du dein Zimmer nicht: Platz schaffen!", M3Theme.Type.BodyMedium, new Vector2(0f, -86f), new Vector2(520f, 30f));
            M3.Text("Musik", m, "Musik: Matthew Pablo, Blackmoor Ninjas (CC-BY 3.0)", M3Theme.Type.BodyMedium, new Vector2(0f, -120f), new Vector2(520f, 26f));
        }

        void WaehleElement(Element e)
        {
            m_Element = e;
            if (m_Haende != null) m_Haende.SetzeElement(e);
            CardboardXR.Demos.Gemeinsam.Fackel.Farbe(DuellRegeln.Farbe(e));
            var m = NeuesMenue($"{DuellRegeln.Name(e)}: gegen wen?", 300f);
            M3.Button("KI", m, "Gegen Computer", M3Button.Variant.Filled, new Vector2(0f, 60f), StarteKi, "smartphone", 360f);
            M3.Button("Erstellen", m, "Spiel im WLAN erstellen", M3Button.Variant.Tonal, new Vector2(0f, 0f), () => StarteNetz(DuellNetz.Rolle.Ersteller), "radar", 360f);
            M3.Button("Beitreten", m, "Spiel im WLAN beitreten", M3Button.Variant.Tonal, new Vector2(0f, -60f), () => StarteNetz(DuellNetz.Rolle.Beitretender), "pinch", 360f);
            M3.Button("Zurueck", m, "Anderes Element", M3Button.Variant.Outlined, new Vector2(0f, -118f), BaueElementwahl, "chevron_left", 360f);
            Debug.Log($"[Arena] Element gewählt: {e}");
        }

        void StarteKi()
        {
            var gegner = DuellRegeln.AnderesElement(m_Element, Random.value);
            StarteSpiel(gegner, null);
        }

        void StarteNetz(DuellNetz.Rolle rolle)
        {
            if (m_Netz != null) { m_Netz.Beenden(); Destroy(m_Netz); }
            m_Netz = gameObject.AddComponent<DuellNetz>();
            m_Netz.Starten(rolle, m_Element, () => m_Spiel != null ? m_Spiel.NetzZustand() : (Vector3.zero, 0f, DuellRegeln.k_Leben));
            m_Netz.Verbindung += () => StarteSpiel(m_Netz.GegnerElement, m_Netz);
            var m = NeuesMenue(rolle == DuellNetz.Rolle.Ersteller ? "Warte auf Mitspieler" : "Suche Spiel", 230f);
            m_NetzText = M3.Text("Netz", m, "", M3Theme.Type.BodyLarge, new Vector2(0f, 20f), new Vector2(520f, 60f));
            M3.Button("Abbrechen", m, "Abbrechen", M3Button.Variant.Outlined, new Vector2(0f, -70f), ZumMenue, "close", 300f);
        }

        void StarteSpiel(Duell.Element gegner, DuellNetz netz)
        {
            if (m_Menue != null) Destroy(m_Menue.gameObject);
            m_Menue = null; m_NetzText = null;
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            m_Spiel = DuellSpiel.Bauen(m_Arena.transform, m_Core.Head, m_SpielerFuss, m_GegnerFuss, m_Element, gegner, netz, ring: true);
            m_Spiel.Meldung += text => { if (m_Meldung != null) m_Meldung.text = text; };
            m_Spiel.SpielerGetroffen += _ => { m_RandBis = Time.time + 0.35f; CardboardXR.Demos.Gemeinsam.Fackel.Blitzen(Color.red); };
            m_Spiel.Treffer += ich => m_Arena.Jubeln(ich ? 1f : 0.6f);
            m_Spiel.RundeEnde += gewonnen =>
            {
                m_Arena.Jubeln(1.6f);
                m_Arena.Feuerwerk(gewonnen ? DuellRegeln.Farbe(m_Element) : DuellRegeln.Farbe(m_Spiel.GegnerElement));
                DuellKlang.Spielen(DuellKlang.Jubel, m_Arena.transform.position + Vector3.up * 3f, 0.7f, false);
            };
            if (m_Musik == null) m_Musik = DuellKlang.Musik(m_Assets.MusikArena, transform, 0.3f);
            BauePanel();
            if (m_Leisten == null) m_Leisten = DuellHud.Leisten.Bauen();
            KampfAnzeigen();
            m_Spiel.Neustart(true);
            m_Eingabe.Aktiv = true;
            m_Arena.Jubeln(1.3f);
            DuellKlang.Spielen(DuellKlang.Jubel, m_Arena.transform.position + Vector3.up * 3f, 0.5f, false);
            Debug.Log($"[Arena] Kampf beginnt: {m_Element} gegen {gegner}, {(netz != null ? "WLAN" : "Computer")}");
        }

        void ZumMenue()
        {
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            m_Spiel = null;
            if (m_Netz != null) { m_Netz.Beenden(); Destroy(m_Netz); m_Netz = null; }
            if (m_Panel != null) Destroy(m_Panel.gameObject);
            if (m_Leisten != null) Destroy(m_Leisten.gameObject);
            m_Panel = null; m_Status = null; m_Meldung = null; m_Leisten = null;
            KampfAnzeigenWeg();
            m_Eingabe.Aktiv = false;
            Blende.Aus(m_Musik); m_Musik = null;
            DuellHud.Zeit.Zuruecksetzen();
            m_Arena.Tafel("ELEMENTDUELL");
            BaueElementwahl();
        }

        // ---------- Kampf ----------

        void OnSignal(Signal s, Vector3 wo)
        {
            if (m_Spiel == null || !m_Spiel.Laeuft || m_Spiel.Pausiert) return;
            var t = DuellRegeln.Zuordnung(m_Element, s);
            if (!t.HasValue) return;
            if (!m_Spiel.Wirken(t.Value, wo, m_Eingabe.Zielrichtung)) return;
            if (m_Haende != null) m_Haende.Wirken();
            if (s == Signal.Schnipsen && m_Element == Duell.Element.Feuer) DuellFx.Entzuenden(wo);
        }

        void Knopf(Technik t)
        {
            if (m_Spiel == null) return;
            var kopf = m_Core.Head;
            m_Spiel.Wirken(t, kopf.position + kopf.forward * 0.4f - kopf.up * 0.15f, kopf.forward);
        }

        void BauePanel()
        {
            if (m_Panel != null) Destroy(m_Panel.gameObject);
            const float abstand = 1.7f;
            m_Panel = WorldUi.Panel("Arena Panel", transform, new Vector2(460f, 330f), abstand);
            m_Status = M3.Text("Status", m_Panel, "", M3Theme.Type.TitleMedium, new Vector2(0f, 128f), new Vector2(430f, 36f));
            m_Meldung = M3.Text("Meldung", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, 92f), new Vector2(430f, 32f));
            var techniken = DuellRegeln.Techniken(m_Element);
            for (var i = 0; i < 4; i++)
            {
                var t = techniken[i];
                var pos = new Vector2(i % 2 == 0 ? -110f : 110f, i < 2 ? 42f : -18f);
                M3.Button(t.ToString(), m_Panel, DuellRegeln.Name(t), i == 0 ? M3Button.Variant.Filled : M3Button.Variant.Tonal, pos, () => Knopf(t), DuellDemo.Icon(t), 200f);
            }
            M3.Button("Menue", m_Panel, "Menü", M3Button.Variant.Outlined, new Vector2(0f, -78f), ZumMenue, "home", 200f);
            M3.Text("Tipp", m_Panel, "Blick nach unten: deine Techniken", M3Theme.Type.BodyMedium, new Vector2(0f, -132f), new Vector2(440f, 40f));
            WorldUi.PlaceInFront(m_Panel, m_Core.Head, abstand, -44f, -55f);
        }

        void KampfAnzeigen()
        {
            KampfAnzeigenWeg();
            m_Karte = DuellHud.Technikkarte.Bauen(m_Element);
            m_Karte.Zeigen(7f);
            m_Kreuz = DuellHud.Fadenkreuz.Bauen(() => m_Eingabe.Zielrichtung, (von, r) => m_Spiel != null && m_Spiel.ZieltAufGegner(von, r), DuellRegeln.Farbe(m_Element));
        }

        void KampfAnzeigenWeg()
        {
            if (m_Karte != null) Destroy(m_Karte.gameObject);
            if (m_Kreuz != null) Destroy(m_Kreuz.gameObject);
            m_Karte = null; m_Kreuz = null;
        }

        void Update()
        {
            if (m_Rand != null) DuellHudRand.Zeigen(m_Rand, m_RandBis);
            if (m_NetzText != null && m_Netz != null) m_NetzText.text = m_Netz.Status + (m_Netz.Meine == DuellNetz.Rolle.Ersteller ? $"\nDeine Adresse: {m_Netz.EigeneAdresse}" : "");
            if (m_Spiel == null) return;
            m_Eingabe.Aktiv = m_Spiel.Laeuft && !m_Spiel.Pausiert;
            DuellDemo.FuelleLeisten(m_Leisten, m_Spiel);
            m_Arena.Tafel($"DU {m_Spiel.SpielerLeben}   {m_Spiel.SiegeSpieler} : {m_Spiel.SiegeGegner}   {m_Spiel.GegnerName.ToUpperInvariant()} {m_Spiel.GegnerLeben}");
            if (m_Status != null)
                m_Status.text = $"{DuellRegeln.Name(m_Element)} gegen {DuellRegeln.Name(m_Spiel.GegnerElement)}   ·   Kraft {m_Spiel.SpielerKraft:F0}"
                                + (m_Netz != null && !m_Netz.Verbunden ? "   ·   Verbindung weg" : "")
                                + $"\n{CardboardXR.Demos.Gemeinsam.Fackel.Zustand}";
        }
    }
}
