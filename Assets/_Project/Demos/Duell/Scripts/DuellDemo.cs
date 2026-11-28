using CardboardXR.UI;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Elementduell im Zimmer (Mixed Reality): du wählst dein Element (Feuer, Erde, Blitz, Luft, Arkan), schaust auf
    // den Boden in die Richtung, in der der Gegner stehen soll, und pinchst. Der Computer-Bändiger hat
    // ein anderes Element. Jedes Element hat vier Techniken, ausgelöst mit dem Körper (DuellEingabe,
    // Zuordnung in DuellRegeln). Ausweichen: wirklich zur Seite gehen oder ducken. Das Panel links hat
    // die vier Techniken auch als Knöpfe. Einstellungen öffnen pausiert. Logs [Duell].
    public class DuellDemo : Demo
    {
        [SerializeField] GameObject m_Anker;
        [SerializeField] DuellAssets m_Assets;

        CoreServices m_Core;
        DuellSpiel m_Spiel;
        DuellEingabe m_Eingabe;
        DuellHud.Leisten m_Leisten;
        RectTransform m_Hinweis, m_Panel;
        TMP_Text m_Status, m_Meldung, m_Sensoren;
        Element m_Element = Element.Feuer;
        bool m_Gewaehlt;
        string m_LetzteGeste = "";
        Renderer m_Rand;
        float m_RandBis;
        DuellHaende m_Haende;
        DuellRahmen m_Rahmen;
        AudioSource m_Musik;
        DuellHud.Technikkarte m_Karte;
        DuellHud.Fadenkreuz m_Kreuz;

        public override void OnDemoEnter(CoreServices core)
        {
            m_Core = core;
            m_Assets.Anwenden(core.Head);
            core.Placer.ObjectPrefab = null;
            core.Placer.Placed += OnPlatziert;
            if (core.Settings != null) core.Settings.OpenChanged += OnEinstellungen;
            m_Eingabe = gameObject.AddComponent<DuellEingabe>();
            m_Eingabe.Starten(core);
            m_Eingabe.Erkannt += OnSignal;
            m_Haende = DuellHaende.Starten(m_Eingabe.Quelle, m_Element);
            m_Rahmen = DuellRahmen.Bauen(core.Head, m_Eingabe.Quelle);
            m_Rand = DuellHudRand.Bauen(core.Head);
            BaueWahl();
            Debug.Log("[Duell] Bereit, Element wählen");
        }

        public override void OnDemoExit(CoreServices core)
        {
            core.Placer.Placed -= OnPlatziert;
            if (core.Settings != null) core.Settings.OpenChanged -= OnEinstellungen;
            if (m_Eingabe != null) m_Eingabe.Beenden();
            if (m_Rand != null) Destroy(m_Rand.gameObject);
            if (m_Haende != null) Destroy(m_Haende.gameObject);
            if (m_Rahmen != null) Destroy(m_Rahmen.gameObject);
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            if (m_Leisten != null) Destroy(m_Leisten.gameObject);
            KampfAnzeigenWeg();
            DuellHud.Zeit.Zuruecksetzen();
            Debug.Log("[Duell] Verlassen");
        }

        void OnEinstellungen(bool offen) { if (m_Spiel != null) m_Spiel.Pausiert = offen; }

        // ---------- Wahl und Setzen ----------

        void BaueWahl()
        {
            if (m_Hinweis != null) Destroy(m_Hinweis.gameObject);
            const float abstand = 1.5f;
            m_Hinweis = WorldUi.Panel("Duell Wahl", transform, new Vector2(540f, 290f), abstand);
            M3.Text("Titel", m_Hinweis, "Wähle dein Element", M3Theme.Type.TitleMedium, new Vector2(0f, 110f), new Vector2(480f, 40f));
            ElementKnoepfe(m_Hinweis, 50f, Waehle);
            M3.Text("Tipp", m_Hinweis, "Jedes Element: schnell, stark, Kontrolle, Schutz.", M3Theme.Type.BodyMedium, new Vector2(0f, -112f), new Vector2(500f, 30f));
            WorldUi.PlaceInFront(m_Hinweis, m_Core.Head, abstand, -10f);
        }

        void Waehle(Element e)
        {
            m_Element = e;
            m_Gewaehlt = true;
            if (m_Haende != null) m_Haende.SetzeElement(e);
            CardboardXR.Demos.Gemeinsam.Fackel.Farbe(DuellRegeln.Farbe(e));
            Debug.Log($"[Duell] Element gewählt: {e}");
            if (m_Hinweis != null) Destroy(m_Hinweis.gameObject);
            const float abstand = 1.5f;
            m_Hinweis = WorldUi.Panel("Duell Hinweis", transform, new Vector2(480f, 130f), abstand);
            M3.Text("Text", m_Hinweis, "Schau auf den Boden in die Richtung, in der dein Gegner\nstehen soll, und pinche. Er steht dann gut 5 m entfernt.",
                M3Theme.Type.BodyLarge, Vector2.zero, new Vector2(450f, 100f));
            WorldUi.PlaceInFront(m_Hinweis, m_Core.Head, abstand, -12f);
            m_Core.Placer.ObjectPrefab = m_Anker;
        }

        void OnPlatziert(GameObject platziert)
        {
            platziert.transform.localPosition = Vector3.zero;
            m_Core.Placer.ObjectPrefab = null;
            var kopf = m_Core.Head.position;
            var fuss = new Vector3(kopf.x, platziert.transform.position.y, kopf.z);
            var weg = platziert.transform.position - fuss; weg.y = 0f;
            if (weg.sqrMagnitude < 0.01f) { weg = m_Core.Head.forward; weg.y = 0f; }
            var gegnerFuss = fuss + weg.normalized * Mathf.Max(weg.magnitude, 5f);
            var gegnerElement = DuellRegeln.AnderesElement(m_Element, Random.value);
            m_Spiel = DuellSpiel.Bauen(platziert.transform, m_Core.Head, fuss, gegnerFuss, m_Element, gegnerElement);
            m_Spiel.Meldung += text => { if (m_Meldung != null) m_Meldung.text = text; };
            m_Spiel.SpielerGetroffen += _ => { m_RandBis = Time.time + 0.35f; CardboardXR.Demos.Gemeinsam.Fackel.Blitzen(Color.red); };
            if (m_Hinweis != null) Destroy(m_Hinweis.gameObject);
            m_Hinweis = null;
            BauePanel();
            if (m_Leisten == null) m_Leisten = DuellHud.Leisten.Bauen();
            KampfAnzeigen();
            m_Spiel.Neustart(true);
            m_Eingabe.Aktiv = true;
            if (m_Musik == null) m_Musik = DuellKlang.Musik(m_Assets.MusikDuell, transform, 0.28f);
        }

        // ---------- Signale ----------

        void OnSignal(Signal s, Vector3 wo)
        {
            if (m_Spiel == null || !m_Spiel.Laeuft || m_Spiel.Pausiert) return;
            var t = DuellRegeln.Zuordnung(m_Element, s);
            if (!t.HasValue) return;
            if (m_Spiel.Wirken(t.Value, wo, m_Eingabe.Zielrichtung))
            {
                if (m_Haende != null) m_Haende.Wirken();
                m_LetzteGeste = $"{DuellRegeln.Name(t.Value)} ({s})";
                if (s == Signal.Schnipsen && m_Element == Element.Feuer) DuellFx.Entzuenden(wo);
            }
        }

        void Knopf(Technik t)
        {
            if (m_Spiel == null || !m_Spiel.Laeuft) return;
            var kopf = m_Core.Head;
            if (m_Spiel.Wirken(t, kopf.position + kopf.forward * 0.4f - kopf.up * 0.15f, kopf.forward))
                m_LetzteGeste = $"{DuellRegeln.Name(t)} (Knopf)";
        }

        void Update()
        {
            if (m_Rand != null) DuellHudRand.Zeigen(m_Rand, m_RandBis);
            if (m_Spiel == null || m_Status == null) return;
            FuelleLeisten(m_Leisten, m_Spiel);
            m_Eingabe.Aktiv = m_Spiel.Laeuft && !m_Spiel.Pausiert;
            m_Status.text = $"Du {m_Spiel.SpielerLeben}   ·   {m_Spiel.GegnerName} ({DuellRegeln.Name(m_Spiel.GegnerElement)}) {m_Spiel.GegnerLeben}   ·   {m_Spiel.SiegeSpieler}:{m_Spiel.SiegeGegner}";
            m_Sensoren.text = $"Kraft {m_Spiel.SpielerKraft:F0}   ·   {(m_Eingabe.HandErkannt ? "Hand" : "keine Hand")}   ·   {m_Eingabe.MikroStatus} {m_Eingabe.MikroSpitze:F2}   ·   Stoß {m_Eingabe.StossSpitze:F2} g   ·   {CardboardXR.Demos.Gemeinsam.Fackel.Zustand}" +
                              (m_LetzteGeste.Length > 0 ? "\nzuletzt: " + m_LetzteGeste : "");
        }

        // Panel links unten: Stand, die vier Techniken als Knöpfe mit ihrer Bewegung.
        void BauePanel()
        {
            const float abstand = 1.7f;
            m_Panel = WorldUi.Panel("Duell Panel", transform, new Vector2(460f, 430f), abstand);
            m_Status = M3.Text("Status", m_Panel, "", M3Theme.Type.TitleMedium, new Vector2(0f, 170f), new Vector2(430f, 40f));
            m_Meldung = M3.Text("Meldung", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, 132f), new Vector2(430f, 36f));
            var techniken = DuellRegeln.Techniken(m_Element);
            for (var i = 0; i < 4; i++)
            {
                var t = techniken[i];
                var pos = new Vector2(i % 2 == 0 ? -110f : 110f, i < 2 ? 78f : 16f);
                M3.Button(t.ToString(), m_Panel, DuellRegeln.Name(t), i == 0 ? M3Button.Variant.Filled : M3Button.Variant.Tonal, pos, () => Knopf(t), Icon(t), 200f);
            }
            M3.Button("Neu", m_Panel, "Neues Duell", M3Button.Variant.Outlined, new Vector2(-110f, -46f), () => m_Spiel?.Neustart(true), "replay", 200f);
            M3.Button("Versetzen", m_Panel, "Neu aufstellen", M3Button.Variant.Outlined, new Vector2(110f, -46f), Versetzen, "my_location", 200f);
            m_Sensoren = M3.Text("Sensoren", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, -100f), new Vector2(440f, 44f));
            M3.Text("Tipp", m_Panel, "Blick nach unten: deine Techniken", M3Theme.Type.BodyMedium, new Vector2(0f, -160f), new Vector2(440f, 40f));
            WorldUi.PlaceInFront(m_Panel, m_Core.Head, abstand, -42f, -55f);
        }

        public static string Icon(Technik t) => DuellRegeln.Von(t).Art == Art.Schild ? "shield" : Icon(DuellRegeln.Von(t).Element);

        public static string Icon(Element e) => e switch
        {
            Element.Feuer => "local_fire_department",
            Element.Erde => "front_hand",
            Element.Blitz => "bolt",
            Element.Luft => "refresh",
            _ => "auto_awesome",
        };

        // Fünf Element-Knöpfe in zwei Reihen, oben drei, unten zwei.
        public static void ElementKnoepfe(RectTransform panel, float oben, System.Action<Element> wahl)
        {
            var alle = DuellRegeln.Alle;
            for (var i = 0; i < alle.Length; i++)
            {
                var e = alle[i];
                var pos = i < 3 ? new Vector2((i - 1) * 170f, oben) : new Vector2((i - 3.5f) * 170f, oben - 64f);
                M3.Button(e.ToString(), panel, DuellRegeln.Name(e), M3Button.Variant.Filled, pos, () => wahl(e), Icon(e), 155f);
            }
        }

        // Leisten mit dem Stand des Spiels füttern.
        public static void FuelleLeisten(DuellHud.Leisten l, DuellSpiel s)
        {
            if (l == null || s == null) return;
            l.Leben = s.SpielerLeben / (float)DuellRegeln.k_Leben;
            l.GegnerLeben = s.GegnerLeben / (float)DuellRegeln.k_Leben;
            l.Kraft = s.SpielerKraft / DuellRegeln.k_KraftMax;
            l.Kombo = s.Kombo;
            l.SiegeSpieler = s.SiegeSpieler; l.SiegeGegner = s.SiegeGegner;
            l.GegnerName = s.GegnerName.ToUpperInvariant();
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

        void Versetzen()
        {
            if (m_Spiel != null) Destroy(m_Spiel.gameObject);
            m_Spiel = null;
            m_Eingabe.Aktiv = false;
            Blende.Aus(m_Musik); m_Musik = null;
            m_Core.Placer.RemoveAll();
            if (m_Panel != null) Destroy(m_Panel.gameObject);
            if (m_Leisten != null) Destroy(m_Leisten.gameObject);
            KampfAnzeigenWeg();
            DuellHud.Zeit.Zuruecksetzen();
            m_Panel = null; m_Status = null; m_Meldung = null; m_Sensoren = null; m_Leisten = null;
            BaueWahl();
            Debug.Log("[Duell] Neu aufstellen");
        }
    }

    // Roter Rand vor den Augen bei einem eigenen Treffer.
    public static class DuellHudRand
    {
        public static Renderer Bauen(Transform kopf)
        {
            var go = DuellFx.Flaechenteil(PrimitiveType.Quad, kopf, new Vector3(0f, 0f, 0.25f), new Vector3(0.7f, 0.5f, 1f), new Color(1f, 0f, 0f, 0f));
            go.name = "Treffer Rand";
            var r = go.GetComponent<Renderer>();
            r.enabled = false;
            return r;
        }

        public static void Zeigen(Renderer r, float bis)
        {
            var a = Mathf.Clamp01((bis - Time.time) / 0.35f);
            r.enabled = a > 0f;
            if (a > 0f) DuellFx.Faerben(r, new Color(1f, 0.05f, 0f, 0.35f * a));
        }
    }
}
