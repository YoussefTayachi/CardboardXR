using System.Collections.Generic;
using CardboardXR.Hands;
using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Woher die Hände kommen. Heute liefert Core eine Hand (HandTracker); für zwei Hände braucht Core
    // einen zweiten Durchgang des Hand-Modells. Das Duell fragt nur diese Schnittstelle, darum reicht
    // dann eine zweite Quelle, ohne Gesten und Anzeige umzubauen.
    public interface IHandQuelle
    {
        int Anzahl { get; }
        bool Sichtbar(int hand);
        Vector3[] Gelenke(int hand);          // 21 Punkte, MediaPipe-Reihenfolge, Welt
        float Randabstand(int hand);          // 0 am Bildrand, 0,5 in der Mitte
    }

    public class CoreHandQuelle : IHandQuelle
    {
        readonly HandTracker m_Tracker;
        public CoreHandQuelle(HandTracker t) { m_Tracker = t; }
        public int Anzahl => 1;
        public bool Sichtbar(int hand) => m_Tracker != null && m_Tracker.IsTracking && !m_Tracker.IsPaused;
        public Vector3[] Gelenke(int hand) => m_Tracker.Joints;
        public float Randabstand(int hand) => m_Tracker != null ? m_Tracker.EdgeDistance : 0.5f;
    }

    // Zeigt jede erkannte Hand als echte Hand im Anime-Look: Finger aus Kapseln, die zur Spitze dünner
    // werden, eine Handfläche als Fläche zwischen Handgelenk und Knöcheln, Umrisslinie und ein Leuchten
    // in der Farbe des Elements an Fingerspitzen und Handfläche. Die Punkte werden zusätzlich geglättet;
    // fällt die Hand kurz aus, bleibt sie 0,35 s stehen und blendet dann aus, statt zu flackern.
    // Dazu ein Unterarm mit Ärmel in der Farbe des Elements und einem leuchtenden Armband, damit man
    // sich selbst als Bändiger sieht. Beim Wirken flammt die Hand in der Farbe des Elements auf.
    // Blendet die Gelenk-Anzeige von Core aus, solange sie läuft.
    public class DuellHaende : MonoBehaviour
    {
        const float k_Halten = 0.35f;     // s, so lange bleibt eine verlorene Hand stehen
        const float k_Ausblenden = 0.25f;
        static readonly (int a, int b, float r0, float r1)[] k_Glieder =
        {
            (1, 2, 0.013f, 0.012f), (2, 3, 0.012f, 0.011f), (3, 4, 0.011f, 0.009f),
            (5, 6, 0.0115f, 0.0105f), (6, 7, 0.0105f, 0.0095f), (7, 8, 0.0095f, 0.008f),
            (9, 10, 0.012f, 0.011f), (10, 11, 0.011f, 0.0095f), (11, 12, 0.0095f, 0.008f),
            (13, 14, 0.011f, 0.01f), (14, 15, 0.01f, 0.009f), (15, 16, 0.009f, 0.0075f),
            (17, 18, 0.0095f, 0.0085f), (18, 19, 0.0085f, 0.0075f), (19, 20, 0.0075f, 0.0065f),
        };
        static readonly int[] k_Spitzen = { 4, 8, 12, 16, 20 };

        class Hand
        {
            public Transform Wurzel;
            public readonly Transform[] Glieder = new Transform[k_Glieder.Length];
            public MeshFilter Flaeche;
            public Mesh Netz;
            public readonly Vector3[] Punkte = new Vector3[21];
            public bool Hat;
            public float Gesehen = -10f;
            public readonly List<Renderer> Renderer = new();
            public ParticleSystem[] Spitzen = new ParticleSystem[5];
            public ParticleSystem Hof;
            public Transform Unterarm, Aermel, Armband;
        }

        IHandQuelle m_Quelle;
        readonly List<Hand> m_Haende = new();
        Material m_Haut, m_Stoff;
        float m_Aufflammen;
        Color m_Glanz = Color.white;
        MaterialPropertyBlock m_Block;
        HandJointsView m_CoreAnsicht;
        bool m_CoreWarAn;

        public static DuellHaende Starten(IHandQuelle quelle, Element element)
        {
            var go = new GameObject("Duell Haende");
            var h = go.AddComponent<DuellHaende>();
            h.m_Quelle = quelle;
            h.m_Block = new MaterialPropertyBlock();
            h.m_Haut = new Material(Baendiger.Haut != null ? Baendiger.Haut : new Material(Shader.Find("Universal Render Pipeline/Lit"))) { name = "Hand" };
            h.m_Haut.SetTexture("_BaseMap", Texture2D.whiteTexture);
            h.m_Haut.SetColor("_BaseColor", new Color(0.96f, 0.76f, 0.64f));
            h.m_Haut.SetFloat("_OutlineWidth", 0.0012f);
            h.m_Stoff = new Material(Baendiger.Oberteil != null ? Baendiger.Oberteil : h.m_Haut) { name = "Aermel" };
            h.m_Stoff.SetTexture("_BaseMap", Texture2D.whiteTexture);
            h.m_Stoff.SetFloat("_OutlineWidth", 0.0015f);
            h.SetzeElement(element);
            // Die Gelenk-Anzeige von Core ausblenden, solange das Duell die Hand zeichnet
            h.m_CoreAnsicht = FindAnyObjectByType<HandJointsView>();
            if (h.m_CoreAnsicht != null) { h.m_CoreWarAn = h.m_CoreAnsicht.gameObject.activeSelf; h.m_CoreAnsicht.gameObject.SetActive(false); }
            return h;
        }

        public void SetzeElement(Element e)
        {
            m_Glanz = DuellRegeln.Farbe(e);
            if (m_Haut != null) m_Haut.SetColor("_RimColor", new Color(m_Glanz.r, m_Glanz.g, m_Glanz.b, 0.8f));
            if (m_Stoff != null)
            {
                m_Stoff.SetColor("_BaseColor", Color.Lerp(m_Glanz, new Color(0.08f, 0.08f, 0.12f), 0.45f));
                m_Stoff.SetColor("_RimColor", new Color(m_Glanz.r, m_Glanz.g, m_Glanz.b, 0.9f));
            }
            foreach (var h in m_Haende) if (h.Armband != null) DuellFx.Faerben(h.Armband.GetComponent<Renderer>(), Color.Lerp(m_Glanz, Color.white, 0.3f));
            foreach (var h in m_Haende)
            {
                foreach (var s in h.Spitzen) { var m = s.main; m.startColor = new Color(m_Glanz.r, m_Glanz.g, m_Glanz.b, 0.7f); }
                var hm = h.Hof.main; hm.startColor = new Color(m_Glanz.r, m_Glanz.g, m_Glanz.b, 0.35f);
            }
        }

        void OnDestroy()
        {
            if (m_CoreAnsicht != null) m_CoreAnsicht.gameObject.SetActive(m_CoreWarAn);
            if (m_Stoff != null) Destroy(m_Stoff);
            foreach (var h in m_Haende) if (h.Netz != null) Destroy(h.Netz);
        }

        Hand Neu()
        {
            var h = new Hand { Wurzel = new GameObject("Hand").transform };
            h.Wurzel.SetParent(transform, false);
            for (var i = 0; i < k_Glieder.Length; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(h.Wurzel, false);
                var r = c.GetComponent<Renderer>(); r.sharedMaterial = m_Haut;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                h.Glieder[i] = c.transform; h.Renderer.Add(r);
            }
            var f = new GameObject("Handflaeche");
            f.transform.SetParent(h.Wurzel, false);
            h.Flaeche = f.AddComponent<MeshFilter>();
            h.Netz = new Mesh { name = "Handflaeche" };
            h.Netz.MarkDynamic();
            h.Flaeche.sharedMesh = h.Netz;
            var fr = f.AddComponent<MeshRenderer>(); fr.sharedMaterial = m_Haut; fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            h.Renderer.Add(fr);
            for (var i = 0; i < 5; i++)
            {
                h.Spitzen[i] = DuellFx.Hof(h.Wurzel, 0.05f, new Color(m_Glanz.r, m_Glanz.g, m_Glanz.b, 0.7f));
                var sm = h.Spitzen[i].main; sm.simulationSpace = ParticleSystemSimulationSpace.World;
            }
            h.Hof = DuellFx.Hof(h.Wurzel, 0.16f, new Color(m_Glanz.r, m_Glanz.g, m_Glanz.b, 0.35f));
            h.Unterarm = Kapsel(h, "Unterarm", m_Haut);
            h.Aermel = Kapsel(h, "Aermel", m_Stoff);
            h.Armband = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            Destroy(h.Armband.GetComponent<Collider>());
            h.Armband.name = "Armband";
            h.Armband.SetParent(h.Wurzel, false);
            var ar = h.Armband.GetComponent<Renderer>();
            ar.sharedMaterial = DuellFx.Leuchten != null ? DuellFx.Leuchten : m_Haut;
            ar.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            DuellFx.Faerben(ar, Color.Lerp(m_Glanz, Color.white, 0.3f));
            return h;
        }

        Transform Kapsel(Hand h, string name, Material m)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(c.GetComponent<Collider>());
            c.name = name;
            c.transform.SetParent(h.Wurzel, false);
            var r = c.GetComponent<Renderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            h.Renderer.Add(r);
            return c.transform;
        }

        static void Strecke(Transform t, Vector3 von, Vector3 nach, float radius)
        {
            var d = nach - von;
            t.position = (von + nach) * 0.5f;
            t.rotation = d.sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(Vector3.up, d) : Quaternion.identity;
            t.localScale = new Vector3(radius * 2f, d.magnitude * 0.5f + radius, radius * 2f);
        }

        // Die Hand flammt beim Wirken auf: Lichtring an der Handfläche und kurzes Glühen.
        public void Wirken()
        {
            m_Aufflammen = 1f;
            foreach (var h in m_Haende)
            {
                if (!h.Wurzel.gameObject.activeSelf) continue;
                var mitte = h.Hof.transform.position;
                var vorn = DuellHud.Kopf != null ? DuellHud.Kopf.forward : Vector3.forward;
                DuellFx.Druckwelle(mitte, vorn, 0.25f, new Color(m_Glanz.r, m_Glanz.g, m_Glanz.b, 0.95f), 0.25f);
                DuellFx.Blitz(mitte, m_Glanz, 2.5f, 1.5f);
            }
        }

        void LateUpdate()
        {
            if (m_Quelle == null) return;
            m_Aufflammen = Mathf.Max(0f, m_Aufflammen - Time.unscaledDeltaTime * 2.5f);
            while (m_Haende.Count < m_Quelle.Anzahl) m_Haende.Add(Neu());
            var t = Time.unscaledTime;
            var dt = Time.unscaledDeltaTime;
            for (var i = 0; i < m_Haende.Count; i++)
            {
                var h = m_Haende[i];
                if (m_Quelle.Sichtbar(i))
                {
                    var g = m_Quelle.Gelenke(i);
                    // Glätten: neue Hand springt hin, sonst weich nachziehen (schnelle Bewegungen kaum verzögert)
                    var a = h.Hat && t - h.Gesehen < k_Halten ? 1f - Mathf.Exp(-dt * 28f) : 1f;
                    for (var k = 0; k < 21; k++) h.Punkte[k] = Vector3.Lerp(h.Punkte[k], g[k], a);
                    h.Hat = true;
                    h.Gesehen = t;
                }
                var alter = t - h.Gesehen;
                var sichtbar = h.Hat && alter < k_Halten + k_Ausblenden;
                h.Wurzel.gameObject.SetActive(sichtbar);
                if (!sichtbar) continue;
                var deckung = alter < k_Halten ? 1f : 1f - (alter - k_Halten) / k_Ausblenden;
                Formen(h, deckung);
            }
        }

        void Formen(Hand h, float deckung)
        {
            var p = h.Punkte;
            // Groesse der Hand aus dem Abstand Handgelenk zu Mittelfinger-Ansatz (Erwachsene etwa 9 cm)
            var mass = Mathf.Clamp(Vector3.Distance(p[0], p[9]) / 0.09f, 0.6f, 1.5f);
            for (var i = 0; i < k_Glieder.Length; i++)
            {
                var (a, b, r0, r1) = k_Glieder[i];
                var von = p[a]; var nach = p[b];
                var d = nach - von;
                var r = (r0 + r1) * 0.5f * mass * Mathf.Lerp(0.6f, 1f, deckung);
                var c = h.Glieder[i];
                c.position = (von + nach) * 0.5f;
                c.rotation = d.sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(Vector3.up, d) : Quaternion.identity;
                // Kapsel: 2 Einheiten hoch, 1 breit; die Rundung soll über die Gelenke reichen
                c.localScale = new Vector3(r * 2f, d.magnitude * 0.5f + r, r * 2f);
            }
            // Handfläche: Fächer vom Handgelenk über Daumenballen und Knöchel, beidseitig
            var v = new[] { p[0], p[1], p[2], p[5], p[9], p[13], p[17] };
            var mitte = (p[0] + p[5] + p[9] + p[13] + p[17]) / 5f;
            var welt = new Vector3[v.Length + 1];
            welt[0] = mitte;
            for (var k = 0; k < v.Length; k++) welt[k + 1] = Vector3.Lerp(mitte, v[k], 1.08f);
            var lokal = new Vector3[welt.Length];
            for (var k = 0; k < welt.Length; k++) lokal[k] = h.Flaeche.transform.InverseTransformPoint(welt[k]);
            var tri = new List<int>();
            for (var k = 1; k < welt.Length - 1; k++) { tri.Add(0); tri.Add(k); tri.Add(k + 1); tri.Add(0); tri.Add(k + 1); tri.Add(k); }
            tri.Add(0); tri.Add(welt.Length - 1); tri.Add(1); tri.Add(0); tri.Add(1); tri.Add(welt.Length - 1);
            h.Netz.Clear();
            h.Netz.vertices = lokal;
            h.Netz.SetTriangles(tri, 0);
            h.Netz.RecalculateNormals();
            h.Netz.RecalculateBounds();
            for (var k = 0; k < 5; k++) h.Spitzen[k].transform.position = p[k_Spitzen[k]];
            h.Hof.transform.position = mitte;
            h.Hof.transform.localScale = Vector3.one * (1f + m_Aufflammen * 2.5f);
            // Unterarm: vom Handgelenk Richtung Schulter (Schätzung aus der Kopfstellung)
            var kopf = DuellHud.Kopf;
            if (kopf != null)
            {
                var seite = Vector3.Dot(p[0] - kopf.position, kopf.right) >= 0f ? 1f : -1f;
                var schulter = kopf.position - Vector3.up * 0.3f + kopf.right * 0.19f * seite - Vector3.ProjectOnPlane(kopf.forward, Vector3.up).normalized * 0.05f;
                var zurSchulter = (schulter - p[0]).normalized;
                var ellbogen = p[0] + (zurSchulter * 0.95f - Vector3.up * 0.25f).normalized * 0.27f * mass;
                Strecke(h.Unterarm, p[0], ellbogen, 0.026f * mass * Mathf.Lerp(0.6f, 1f, deckung));
                var aermelAb = Vector3.Lerp(p[0], ellbogen, 0.42f);
                Strecke(h.Aermel, aermelAb, ellbogen + (ellbogen - p[0]).normalized * 0.12f, 0.043f * mass * Mathf.Lerp(0.6f, 1f, deckung));
                var band = Vector3.Lerp(p[0], ellbogen, 0.36f);
                h.Armband.position = band;
                h.Armband.rotation = Quaternion.FromToRotation(Vector3.up, ellbogen - p[0]);
                var br = 0.034f * mass * 2f * (1f + m_Aufflammen * 0.2f);
                h.Armband.localScale = new Vector3(br, 0.008f, br);
            }
            foreach (var r in h.Renderer)
            {
                r.GetPropertyBlock(m_Block);
                var flamme = new Color(m_Glanz.r, m_Glanz.g, m_Glanz.b, m_Aufflammen * 0.75f);
                m_Block.SetColor("_FlashColor", m_Aufflammen > (1f - deckung) ? flamme : new Color(0.6f, 0.8f, 1f, (1f - deckung) * 0.6f));
                r.SetPropertyBlock(m_Block);
            }
        }
    }

    // Ein schmaler Rahmen vor den Augen, so groß wie das Blickfeld der Kamera, die die Hand sieht
    // (68 mal 42 Grad). Kaum sichtbar, solange die Hand gut im Bild ist; leuchtet auf, wenn sie dem Rand
    // nahe kommt oder gerade verloren ging. So weiß man, wohin die Hand darf.
    public class DuellRahmen : MonoBehaviour
    {
        const float k_Abstand = 0.6f, k_Breite = 68f, k_Hoehe = 42f;
        LineRenderer m_Linie;
        IHandQuelle m_Quelle;
        float m_Verloren = -10f, m_Hell;
        bool m_War;

        public static DuellRahmen Bauen(Transform kopf, IHandQuelle quelle)
        {
            var go = new GameObject("Hand Rahmen");
            go.transform.SetParent(kopf, false);
            go.transform.localPosition = new Vector3(0f, 0f, k_Abstand);
            var r = go.AddComponent<DuellRahmen>();
            r.m_Quelle = quelle;
            r.m_Linie = go.AddComponent<LineRenderer>();
            r.m_Linie.sharedMaterial = DuellFx.Spur;
            r.m_Linie.useWorldSpace = false;
            r.m_Linie.loop = true;
            r.m_Linie.widthMultiplier = 0.004f;
            r.m_Linie.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var b = Mathf.Tan(k_Breite * 0.5f * Mathf.Deg2Rad) * k_Abstand;
            var h = Mathf.Tan(k_Hoehe * 0.5f * Mathf.Deg2Rad) * k_Abstand;
            // abgerundetes Rechteck
            var punkte = new List<Vector3>();
            const float ecke = 0.035f;
            void Bogen(Vector2 m, float von)
            {
                for (var i = 0; i <= 5; i++)
                {
                    var w = (von + i * 18f) * Mathf.Deg2Rad;
                    punkte.Add(new Vector3(m.x + Mathf.Cos(w) * ecke, m.y + Mathf.Sin(w) * ecke, 0f));
                }
            }
            Bogen(new Vector2(b - ecke, h - ecke), 0f);
            Bogen(new Vector2(-b + ecke, h - ecke), 90f);
            Bogen(new Vector2(-b + ecke, -h + ecke), 180f);
            Bogen(new Vector2(b - ecke, -h + ecke), 270f);
            r.m_Linie.positionCount = punkte.Count;
            r.m_Linie.SetPositions(punkte.ToArray());
            return r;
        }

        void LateUpdate()
        {
            if (m_Quelle == null || m_Quelle.Anzahl == 0) return;
            var t = Time.unscaledTime;
            var sieht = m_Quelle.Sichtbar(0);
            if (m_War && !sieht) m_Verloren = t;
            m_War = sieht;
            var rand = sieht ? m_Quelle.Randabstand(0) : 0.5f;
            var soll = 0.08f;                                         // ruhig sichtbar
            if (sieht && rand < 0.1f) soll = Mathf.Lerp(0.7f, 0.15f, rand / 0.1f);   // Hand am Rand
            if (!sieht && t - m_Verloren < 1.2f) soll = 0.55f;          // gerade verloren
            m_Hell = Mathf.Lerp(m_Hell, soll, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f));
            var c = !sieht && t - m_Verloren < 1.2f ? new Color(1f, 0.5f, 0.35f, m_Hell) : new Color(0.45f, 0.85f, 1f, m_Hell);
            m_Linie.startColor = m_Linie.endColor = c;
        }
    }
}
