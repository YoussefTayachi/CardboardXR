using System.Collections.Generic;
using CardboardXR.UI;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Rückmeldung, die das Duell spürbar macht, alles in der Welt und nie an die Ansicht geheftet:
    // - Trefferstopp: die Zeit steht bei einem Treffer 50 ms fast still, beim K.O. läuft sie kurz in
    //   Zeitlupe. Der Kopf bewegt sich dabei normal weiter, nur die Welt hält an.
    // - Schwebende Zahlen über dem Getroffenen, Volltreffer und Kombos groß und gelb.
    // - Ansagen als großes Hologramm über dem Ring: Runde, Kampf, K.O., Sieg.
    // - Hologramm-Leisten für Leben und Kraft, die tief vor dem Spieler schweben und dem Blick träge folgen.
    public static class DuellHud
    {
        public static Material Holo;      // additiv, für Leuchtflächen
        public static Transform Kopf;
        static readonly Color k_Cyan = new(0.35f, 0.9f, 1f, 1f);

        static TMP_FontAsset Schrift => M3Assets.Instance != null ? (M3Assets.Instance.Medium != null ? M3Assets.Instance.Medium : M3Assets.Instance.Regular) : null;

        static TextMeshPro NeuerText(string text, Vector3 pos, float hoehe, Color farbe)
        {
            var go = new GameObject("Text " + text);
            go.transform.position = pos;
            var t = go.AddComponent<TextMeshPro>();
            var f = Schrift;
            if (f != null) t.font = f;
            t.text = text;
            t.fontSize = hoehe * 10f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = farbe;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.outlineWidth = 0.18f;
            t.outlineColor = new Color32(0, 0, 0, 200);
            t.rectTransform.sizeDelta = new Vector2(20f, 4f);
            var r = t.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        // Zahl oder kurzes Wort, das aufploppt, steigt und verblasst.
        public static void Schwebetext(string text, Vector3 pos, Color farbe, float hoehe = 0.13f)
        {
            var t = NeuerText(text, pos, hoehe, farbe);
            t.gameObject.AddComponent<Schweben>();
        }

        // Große Ansage über dem Ring, zum Spieler gedreht.
        public static void Ansage(string gross, string klein, Color farbe, Vector3 wo, float dauer = 1.3f)
        {
            var t = NeuerText(gross, wo, 0.55f, farbe);
            var a = t.gameObject.AddComponent<Ansage>();
            a.Dauer = dauer;
            if (!string.IsNullOrEmpty(klein))
            {
                var k = NeuerText(klein, wo - Vector3.up * 0.42f, 0.16f, new Color(1f, 1f, 1f, 0.95f));
                k.transform.SetParent(t.transform, true);
            }
            if (Holo != null)
            {
                // Lichtbalken hinter der Schrift
                var balken = DuellFx.Flaechenteil(PrimitiveType.Quad, t.transform, new Vector3(0f, 0f, 0.02f), new Vector3(3.2f, 0.9f, 1f), new Color(farbe.r, farbe.g, farbe.b, 0.18f), Holo);
                balken.name = "Lichtbalken";
            }
        }

        // Name der Technik als Ruf, wie in einem Anime: springt groß auf, steigt, verblasst.
        public static void Ruf(string text, Vector3 wo, Color farbe, bool gross)
        {
            var t = NeuerText(text.ToUpperInvariant() + "!", wo, gross ? 0.2f : 0.12f, farbe);
            t.outlineWidth = 0.25f;
            t.gameObject.AddComponent<Schweben>().Dauer = gross ? 1.2f : 0.9f;
        }

        // ---------- Leisten ----------

        public class Leisten : MonoBehaviour
        {
            const int k_Teile = 12;
            readonly List<Renderer> m_Leben = new(), m_Kraft = new();
            TextMeshPro m_Kombo;
            float m_Gier;
            public float Leben = 1f, Kraft = 1f;
            public int Kombo;

            public static Leisten Bauen()
            {
                var go = new GameObject("Hologramm Leisten");
                var l = go.AddComponent<Leisten>();
                l.Aufbauen();
                return l;
            }

            void Aufbauen()
            {
                var breite = 0.34f;
                for (var i = 0; i < k_Teile; i++)
                {
                    var x = -breite / 2f + (i + 0.5f) * breite / k_Teile;
                    m_Leben.Add(DuellFx.Flaechenteil(PrimitiveType.Quad, transform, new Vector3(x, 0.022f, 0f), new Vector3(breite / k_Teile * 0.8f, 0.016f, 1f), Color.white, Holo).GetComponent<Renderer>());
                    m_Kraft.Add(DuellFx.Flaechenteil(PrimitiveType.Quad, transform, new Vector3(x, -0.002f, 0f), new Vector3(breite / k_Teile * 0.8f, 0.009f, 1f), Color.white, Holo).GetComponent<Renderer>());
                }
                DuellFx.Flaechenteil(PrimitiveType.Quad, transform, new Vector3(0f, 0.01f, 0.003f), new Vector3(breite + 0.03f, 0.055f, 1f), new Color(0.05f, 0.25f, 0.35f, 0.25f), Holo);
                m_Kombo = NeuerText("", transform.position, 0.035f, new Color(1f, 0.85f, 0.3f));
                m_Kombo.transform.SetParent(transform, false);
                m_Kombo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                if (Kopf != null) m_Gier = Kopf.eulerAngles.y;
            }

            void LateUpdate()
            {
                if (Kopf == null) return;
                // folgt der Blickrichtung träge, nur um die Hochachse, tief vor der Brust
                var ziel = Kopf.eulerAngles.y;
                m_Gier = Mathf.LerpAngle(m_Gier, ziel, 1f - Mathf.Exp(-2.5f * Time.unscaledDeltaTime));
                var rot = Quaternion.Euler(0f, m_Gier, 0f);
                transform.position = Kopf.position + rot * new Vector3(0f, -0.42f, 0.62f);
                transform.rotation = Quaternion.LookRotation(transform.position - Kopf.position);
                var puls = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);
                for (var i = 0; i < k_Teile; i++)
                {
                    var an = (i + 0.5f) / k_Teile;
                    var l = Leben >= an ? Color.Lerp(new Color(1f, 0.2f, 0.1f), new Color(1f, 0.6f, 0.2f), Leben) : new Color(0.3f, 0.1f, 0.1f);
                    l.a = Leben >= an ? 0.9f * (Leben < 0.3f ? puls : 1f) : 0.15f;
                    DuellFx.Faerben(m_Leben[i], l);
                    var k = Kraft >= an ? k_Cyan : new Color(0.1f, 0.3f, 0.35f);
                    k.a = Kraft >= an ? 0.85f : 0.15f;
                    DuellFx.Faerben(m_Kraft[i], k);
                }
                m_Kombo.text = Kombo >= 2 ? $"x{Kombo} KOMBO" : "";
            }
        }

        // ---------- Zeit ----------

        public class Zeit : MonoBehaviour
        {
            static Zeit s_Ich;
            float m_Bis, m_Skala = 1f;

            static Zeit Ich
            {
                get
                {
                    if (s_Ich == null) s_Ich = new GameObject("Duell Zeit").AddComponent<Zeit>();
                    return s_Ich;
                }
            }

            // Fast stehende Zeit für kurze Dauer (Sekunden echter Zeit).
            public static void Stopp(float dauer = 0.05f, float skala = 0.05f)
            {
                var z = Ich;
                if (Time.unscaledTime + dauer > z.m_Bis || skala < z.m_Skala) { z.m_Bis = Time.unscaledTime + dauer; z.m_Skala = skala; }
                Time.timeScale = z.m_Skala;
            }

            public static void Zuruecksetzen()
            {
                Time.timeScale = 1f;
                if (s_Ich != null) { s_Ich.m_Bis = 0f; s_Ich.m_Skala = 1f; }
            }

            void Update()
            {
                if (Time.unscaledTime >= m_Bis && m_Skala < 1f)
                {
                    // weich zurück auf volle Zeit
                    m_Skala = Mathf.MoveTowards(m_Skala, 1f, Time.unscaledDeltaTime * 8f);
                    Time.timeScale = m_Skala;
                }
            }

            void OnDestroy() { Time.timeScale = 1f; }
        }
    }

    // Text, der aufploppt, steigt, sich zum Kopf dreht und verblasst.
    public class Schweben : MonoBehaviour
    {
        public float Dauer = 0.9f;
        float m_Ab;
        Vector3 m_Start;
        TextMeshPro m_T;
        Color m_Farbe;

        void Start() { m_Ab = Time.unscaledTime; m_Start = transform.position; m_T = GetComponent<TextMeshPro>(); m_Farbe = m_T.color; }

        void Update()
        {
            var t = Time.unscaledTime - m_Ab;
            var a = Mathf.Clamp01(t / Dauer);
            var pop = t < 0.12f ? 1f + 2.4f * Mathf.Pow(t / 0.12f - 1f, 3f) + 1.4f * Mathf.Pow(t / 0.12f - 1f, 2f) : 1f;
            transform.localScale = Vector3.one * Mathf.Max(0.01f, pop);
            transform.position = m_Start + Vector3.up * (0.45f * (1f - (1f - a) * (1f - a)));
            if (DuellHud.Kopf != null) transform.rotation = Quaternion.LookRotation(transform.position - DuellHud.Kopf.position);
            m_T.color = new Color(m_Farbe.r, m_Farbe.g, m_Farbe.b, a < 0.6f ? 1f : 1f - (a - 0.6f) / 0.4f);
            if (a >= 1f) Destroy(gameObject);
        }
    }

    // Große Ansage: springt auf, flimmert wie ein Hologramm, verblasst.
    public class Ansage : MonoBehaviour
    {
        public float Dauer = 1.3f;
        float m_Ab;
        TMP_Text[] m_Texte;
        Color[] m_Farben;
        Renderer m_Balken;

        void Start()
        {
            m_Ab = Time.unscaledTime;
            m_Texte = GetComponentsInChildren<TMP_Text>();
            m_Farben = new Color[m_Texte.Length];
            for (var i = 0; i < m_Texte.Length; i++) m_Farben[i] = m_Texte[i].color;
            var b = transform.Find("Lichtbalken");
            if (b != null) m_Balken = b.GetComponent<Renderer>();
            Update();
        }

        void Update()
        {
            var t = Time.unscaledTime - m_Ab;
            var pop = t < 0.18f ? 1f + 2.6f * Mathf.Pow(t / 0.18f - 1f, 3f) + 1.6f * Mathf.Pow(t / 0.18f - 1f, 2f) : 1f;
            transform.localScale = new Vector3(Mathf.Max(0.01f, pop), Mathf.Max(0.01f, t < 0.18f ? pop * 0.6f + 0.4f : 1f), 1f);
            if (DuellHud.Kopf != null)
            {
                var zu = transform.position - DuellHud.Kopf.position; zu.y = 0f;
                if (zu.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(zu);
            }
            var weg = t > Dauer ? Mathf.Clamp01((t - Dauer) / 0.3f) : 0f;
            var flimmern = 0.85f + 0.15f * Mathf.PerlinNoise(t * 25f, 0f);
            for (var i = 0; i < m_Texte.Length; i++)
            {
                var c = m_Farben[i];
                m_Texte[i].color = new Color(c.r, c.g, c.b, c.a * flimmern * (1f - weg));
            }
            if (m_Balken != null)
            {
                var c = m_Farben.Length > 0 ? m_Farben[0] : Color.white;
                DuellFx.Faerben(m_Balken, new Color(c.r, c.g, c.b, 0.18f * flimmern * (1f - weg)));
            }
            if (weg >= 1f) Destroy(gameObject);
        }
    }

    // Lässt die Teile des Kampfrings im Takt aufleuchten, eine Lichtwelle läuft um den Ring.
    public class RingPuls : MonoBehaviour
    {
        public readonly List<Renderer> Teile = new();
        public Color Farbe = new(1f, 0.5f, 0.15f, 0.45f);

        void Update()
        {
            var n = Teile.Count;
            if (n == 0) return;
            var t = Time.time;
            for (var i = 0; i < n; i++)
            {
                var w = (float)i / n;
                var welle = Mathf.Pow(0.5f + 0.5f * Mathf.Cos((w - t * 0.25f) * Mathf.PI * 2f), 6f);
                var a = Farbe.a * (0.55f + 0.45f * Mathf.Sin(t * 1.5f)) * 0.6f + welle * 0.6f;
                DuellFx.Faerben(Teile[i], new Color(Mathf.Lerp(Farbe.r, 1f, welle * 0.5f), Mathf.Lerp(Farbe.g, 0.9f, welle * 0.5f), Farbe.b, Mathf.Clamp01(a)));
            }
        }
    }
}
