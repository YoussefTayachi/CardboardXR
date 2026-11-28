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

        // Lebensleisten oben im Blickfeld wie in einem Kampfspiel: links du (Leben und Kraft), rechts
        // der Gegner, oben in der Mitte der Rundenstand. Folgt dem Kopf weich, ohne Neigen. Bei einem
        // Treffer wackelt die Leiste, der verlorene Teil leuchtet weiß nach und schmilzt dann ab.
        public class Leisten : MonoBehaviour
        {
            const int k_Teile = 20;
            const float k_Abstand = 1f, k_Breite = 0.3f;

            class Balken
            {
                public Transform Wurzel, Geist;
                public readonly List<Renderer> Teile = new(), Kraft = new();
                public Renderer GeistR;
                public TextMeshPro Name, Zahl;
                public Vector3 Basis;
                public float Vorher = 1f, GeistWert = 1f, GeistAb, Wackeln;
                public bool Rechts;
            }

            public float Leben = 1f, Kraft = 1f, GegnerLeben = 1f;
            public int Kombo, SiegeSpieler, SiegeGegner;
            public string GegnerName = "BÄNDIGER";
            Balken m_Ich, m_Er;
            TextMeshPro m_Stand, m_Kombo;
            Quaternion m_Dreh = Quaternion.identity;
            bool m_Erstes = true;

            public static Leisten Bauen()
            {
                var go = new GameObject("Hologramm Leisten");
                var l = go.AddComponent<Leisten>();
                l.Aufbauen();
                return l;
            }

            Balken NeuerBalken(string name, float gier, bool rechts, bool kraft)
            {
                var b = new Balken { Rechts = rechts };
                b.Wurzel = new GameObject("Leiste " + name).transform;
                b.Wurzel.SetParent(transform, false);
                var dreh = Quaternion.Euler(-12f, gier, 0f);
                b.Basis = dreh * Vector3.forward * k_Abstand;
                b.Wurzel.localPosition = b.Basis;
                b.Wurzel.localRotation = dreh;
                DuellFx.Flaechenteil(PrimitiveType.Quad, b.Wurzel, new Vector3(0f, kraft ? 0.004f : 0.012f, 0.004f), new Vector3(k_Breite + 0.03f, kraft ? 0.1f : 0.075f, 1f), new Color(0.02f, 0.06f, 0.1f, 0.55f), Holo);
                b.Geist = DuellFx.Flaechenteil(PrimitiveType.Quad, b.Wurzel, new Vector3(0f, 0f, 0.002f), new Vector3(k_Breite, 0.026f, 1f), new Color(1f, 1f, 1f, 0.7f), Holo).transform;
                b.GeistR = b.Geist.GetComponent<Renderer>();
                for (var i = 0; i < k_Teile; i++)
                {
                    var x = -k_Breite / 2f + (i + 0.5f) * k_Breite / k_Teile;
                    b.Teile.Add(DuellFx.Flaechenteil(PrimitiveType.Quad, b.Wurzel, new Vector3(rechts ? -x : x, 0f, 0f), new Vector3(k_Breite / k_Teile * 0.82f, 0.026f, 1f), Color.white, Holo).GetComponent<Renderer>());
                }
                if (kraft)
                    for (var i = 0; i < k_Teile / 2; i++)
                    {
                        var xk = -k_Breite / 2f + (i + 0.5f) * k_Breite / (k_Teile / 2);
                        b.Kraft.Add(DuellFx.Flaechenteil(PrimitiveType.Quad, b.Wurzel, new Vector3(xk, -0.027f, 0f), new Vector3(k_Breite / (k_Teile / 2) * 0.86f, 0.012f, 1f), Color.white, Holo).GetComponent<Renderer>());
                    }
                b.Name = NeuerText(name, Vector3.zero, 0.03f, new Color(1f, 1f, 1f, 0.95f));
                b.Name.transform.SetParent(b.Wurzel, false);
                b.Name.rectTransform.sizeDelta = new Vector2(k_Breite, 0.05f);
                b.Name.alignment = rechts ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
                b.Name.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                b.Name.transform.localRotation = Quaternion.identity;
                b.Zahl = NeuerText("100", Vector3.zero, 0.034f, Color.white);
                b.Zahl.transform.SetParent(b.Wurzel, false);
                b.Zahl.rectTransform.sizeDelta = new Vector2(k_Breite, 0.05f);
                b.Zahl.alignment = rechts ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
                b.Zahl.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                b.Zahl.transform.localRotation = Quaternion.identity;
                return b;
            }

            void Aufbauen()
            {
                m_Ich = NeuerBalken("DU", -19f, false, true);
                m_Er = NeuerBalken(GegnerName, 19f, true, false);
                var dreh = Quaternion.Euler(-14f, 0f, 0f);
                m_Stand = NeuerText("0 : 0", Vector3.zero, 0.04f, new Color(1f, 0.85f, 0.4f));
                m_Stand.transform.SetParent(transform, false);
                m_Stand.transform.localPosition = dreh * Vector3.forward * k_Abstand;
                m_Stand.transform.localRotation = dreh;
                m_Kombo = NeuerText("", Vector3.zero, 0.035f, new Color(1f, 0.85f, 0.3f));
                m_Kombo.transform.SetParent(m_Ich.Wurzel, false);
                m_Kombo.transform.localPosition = new Vector3(0f, -0.075f, 0f);
                m_Kombo.transform.localRotation = Quaternion.identity;
            }

            static Color Lebensfarbe(float wert, float puls)
            {
                if (wert > 0.5f) return new Color(0.3f, 1f, 0.62f, 0.92f);
                if (wert > 0.25f) return new Color(1f, 0.82f, 0.25f, 0.92f);
                return new Color(1f, 0.22f, 0.15f, 0.92f * puls);
            }

            void Zeichne(Balken b, float wert, float t, float dt, float puls)
            {
                if (wert < b.Vorher - 1e-4f) { b.Wackeln = 0.3f; b.GeistAb = t + 0.45f; b.GeistWert = Mathf.Max(b.GeistWert, b.Vorher); }
                if (wert > b.Vorher) b.GeistWert = wert;
                b.Vorher = wert;
                if (t >= b.GeistAb) b.GeistWert = Mathf.MoveTowards(b.GeistWert, wert, dt * 0.8f);
                b.Wackeln = Mathf.Max(0f, b.Wackeln - dt);
                var w = b.Wackeln / 0.3f;
                b.Wurzel.localPosition = b.Basis + (w > 0f ? Random.insideUnitSphere * 0.008f * w : Vector3.zero);
                // weißer Rest zeigt, was eben verloren ging
                var g = Mathf.Clamp01(b.GeistWert);
                b.Geist.localScale = new Vector3(k_Breite * g, 0.026f, 1f);
                b.Geist.localPosition = new Vector3((b.Rechts ? 1f : -1f) * k_Breite * (1f - g) * 0.5f, 0f, 0.002f);
                DuellFx.Faerben(b.GeistR, new Color(1f, 1f, 1f, g > wert + 0.005f ? 0.75f : 0f));
                var farbe = Lebensfarbe(wert, puls);
                for (var i = 0; i < k_Teile; i++)
                {
                    var an = (i + 0.5f) / k_Teile;
                    var c = wert >= an ? Color.Lerp(farbe, Color.white, w * 0.6f) : new Color(0.25f, 0.3f, 0.35f, 0.18f);
                    DuellFx.Faerben(b.Teile[i], c);
                }
                b.Zahl.text = Mathf.RoundToInt(wert * DuellRegeln.k_Leben).ToString();
                b.Zahl.color = Color.Lerp(Color.white, farbe, 0.4f);
            }

            void LateUpdate()
            {
                if (Kopf == null) return;
                var t = Time.unscaledTime; var dt = Time.unscaledDeltaTime;
                // folgt der Blickrichtung weich, ohne Kopfneigung
                var soll = Quaternion.LookRotation(Kopf.forward, Vector3.up);
                m_Dreh = m_Erstes ? soll : Quaternion.Slerp(m_Dreh, soll, 1f - Mathf.Exp(-6f * dt));
                m_Erstes = false;
                transform.SetPositionAndRotation(Kopf.position, m_Dreh);
                var puls = 0.65f + 0.35f * Mathf.Sin(t * 7f);
                Zeichne(m_Ich, Leben, t, dt, puls);
                Zeichne(m_Er, GegnerLeben, t, dt, puls);
                for (var i = 0; i < m_Ich.Kraft.Count; i++)
                {
                    var an = (i + 0.5f) / m_Ich.Kraft.Count;
                    DuellFx.Faerben(m_Ich.Kraft[i], Kraft >= an ? new Color(0.35f, 0.85f, 1f, 0.9f) : new Color(0.1f, 0.3f, 0.35f, 0.2f));
                }
                if (m_Er.Name.text != GegnerName) m_Er.Name.text = GegnerName;
                m_Stand.text = $"{SiegeSpieler} : {SiegeGegner}";
                m_Kombo.text = Kombo >= 2 ? $"x{Kombo} KOMBO" : "";
            }
        }

        // ---------- Kontrolle ----------

        // Vor den Augen: der Blick färbt sich, groß steht da, was los ist, und eine Leiste läuft ab.
        public static void Kontrollanzeige(Transform kopf, Kontrolle art, float dauer, Color farbe)
        {
            if (kopf == null || art == Kontrolle.Keine) return;
            var go = new GameObject("Kontrolle " + art);
            go.transform.SetParent(kopf, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.6f);
            var tint = art switch
            {
                Kontrolle.Betaeubt => new Color(1f, 0.95f, 0.5f, 0.2f),
                Kontrolle.Umgeworfen => new Color(1f, 0.55f, 0.2f, 0.22f),
                _ => new Color(farbe.r, farbe.g, farbe.b, 0.2f),
            };
            var flaeche = DuellFx.Flaechenteil(PrimitiveType.Quad, go.transform, new Vector3(0f, 0f, -0.2f), new Vector3(1.2f, 0.8f, 1f), tint, Holo);
            var text = NeuerText(DuellRegeln.Name(art) + "!", Vector3.zero, 0.07f, Color.Lerp(new Color(tint.r, tint.g, tint.b, 1f), Color.white, 0.5f));
            text.transform.SetParent(go.transform, false);
            text.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            text.transform.localRotation = Quaternion.identity;
            var leiste = DuellFx.Flaechenteil(PrimitiveType.Quad, go.transform, Vector3.zero, new Vector3(0.24f, 0.012f, 1f), new Color(1f, 1f, 1f, 0.85f), Holo).transform;
            var z = go.AddComponent<Zustandsanzeige>();
            z.Dauer = dauer; z.Flaeche = flaeche.GetComponent<Renderer>(); z.Farbe = tint; z.Leiste = leiste; z.Text = text;
        }

        // ---------- Technikkarte ----------

        // Die vier Techniken mit Rolle, Bewegung und Fackel-Druck. Erscheint, wenn man nach unten
        // schaut (oder ein paar Sekunden zu Beginn), und folgt dem Blick nur um die Hochachse.
        public class Technikkarte : MonoBehaviour
        {
            const float k_Abstand = 1.05f, k_Neigung = 30f;
            float m_Sichtbar = -1f, m_ZeigenBis, m_Gier;
            readonly List<TMP_Text> m_Texte = new();
            readonly List<Color> m_Farben = new();
            readonly List<(Renderer r, Color c)> m_Flaechen = new();
            Transform m_Inhalt;

            public static Technikkarte Bauen(Element e)
            {
                var go = new GameObject("Technikkarte");
                var k = go.AddComponent<Technikkarte>();
                k.Aufbauen(e);
                return k;
            }

            public void Zeigen(float dauer) => m_ZeigenBis = Time.unscaledTime + dauer;

            void Text(string s, Vector3 pos, float hoehe, Color c, TextAlignmentOptions ausrichtung, float breite)
            {
                var t = NeuerText(s, Vector3.zero, hoehe, c);
                t.transform.SetParent(m_Inhalt, false);
                t.transform.localPosition = pos;
                t.transform.localRotation = Quaternion.identity;
                t.alignment = ausrichtung;
                t.textWrappingMode = TextWrappingModes.Normal;
                t.rectTransform.sizeDelta = new Vector2(breite, hoehe * 2.6f);
                t.outlineWidth = 0.12f;
                m_Texte.Add(t); m_Farben.Add(c);
            }

            void Flaeche(Vector3 pos, Vector3 groesse, Color c)
            {
                var f = DuellFx.Flaechenteil(PrimitiveType.Quad, m_Inhalt, pos, groesse, c, Holo);
                m_Flaechen.Add((f.GetComponent<Renderer>(), c));
            }

            void Aufbauen(Element e)
            {
                m_Inhalt = new GameObject("Inhalt").transform;
                m_Inhalt.SetParent(transform, false);
                var farbe = DuellRegeln.Farbe(e);
                const float breite = 0.7f;
                Flaeche(new Vector3(0f, 0f, 0.01f), new Vector3(breite, 0.46f, 1f), new Color(0.02f, 0.05f, 0.09f, 0.78f));
                Flaeche(new Vector3(0f, 0.205f, 0.005f), new Vector3(breite, 0.006f, 1f), new Color(farbe.r, farbe.g, farbe.b, 0.9f));
                Text($"DEINE TECHNIKEN  ·  {DuellRegeln.Name(e).ToUpperInvariant()}", new Vector3(0f, 0.175f, 0f), 0.032f, farbe, TextAlignmentOptions.Center, breite);
                var techniken = DuellRegeln.Techniken(e);
                for (var i = 0; i < 4; i++)
                {
                    var t = techniken[i];
                    var y = 0.105f - i * 0.075f;
                    var rolle = DuellRegeln.RolleVon(t);
                    var rf = rolle switch
                    {
                        Rolle.Schnell => new Color(0.4f, 0.9f, 1f),
                        Rolle.Stark => new Color(1f, 0.55f, 0.25f),
                        Rolle.Kontrolle => new Color(1f, 0.85f, 0.3f),
                        _ => new Color(0.55f, 1f, 0.6f),
                    };
                    Flaeche(new Vector3(-0.27f, y, 0.005f), new Vector3(0.13f, 0.036f, 1f), new Color(rf.r, rf.g, rf.b, 0.25f));
                    Text(DuellRegeln.Name(rolle), new Vector3(-0.27f, y, 0f), 0.019f, rf, TextAlignmentOptions.Center, 0.13f);
                    Text(DuellRegeln.Name(t), new Vector3(-0.07f, y + 0.012f, 0f), 0.03f, Color.white, TextAlignmentOptions.Left, 0.24f);
                    var k = DuellRegeln.KontrolleVon(t);
                    var zusatz = k.art != Kontrolle.Keine ? $"{DuellRegeln.Name(k.art).ToLowerInvariant()}, {k.dauer:F1} s"
                        : rolle == Rolle.Schutz ? (t == Technik.Spiegelschild ? "wirft Geschosse zurück" : "hält 2 Treffer")
                        : $"{DuellRegeln.Von(t).Schaden} Schaden";
                    Text(zusatz, new Vector3(-0.07f, y - 0.019f, 0f), 0.02f, new Color(0.72f, 0.8f, 0.88f), TextAlignmentOptions.Left, 0.24f);
                    var fackel = DuellRegeln.FackelDruck(t);
                    Text(DuellRegeln.Geste(t) + (fackel.Length > 0 ? $"\nFackel: {fackel}" : ""), new Vector3(0.215f, y, 0f), 0.022f, new Color(0.9f, 0.95f, 1f), TextAlignmentOptions.Right, 0.25f);
                }
                Text("Zielen mit Blick oder Fackel   ·   Ausweichen: raus aus der Ziellinie", new Vector3(0f, -0.2f, 0f), 0.019f, new Color(0.6f, 0.95f, 0.85f), TextAlignmentOptions.Center, breite);
                if (Kopf != null) m_Gier = Kopf.eulerAngles.y;
            }

            void Faerben(float a)
            {
                for (var i = 0; i < m_Texte.Count; i++) { var c = m_Farben[i]; m_Texte[i].color = new Color(c.r, c.g, c.b, c.a * a); }
                foreach (var (r, c) in m_Flaechen) DuellFx.Faerben(r, new Color(c.r, c.g, c.b, c.a * a));
                m_Inhalt.gameObject.SetActive(a > 0.01f);
            }

            void LateUpdate()
            {
                if (Kopf == null) return;
                var dt = Time.unscaledDeltaTime;
                var neigung = Mathf.Asin(Mathf.Clamp(-Kopf.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                var soll = neigung > 22f || Time.unscaledTime < m_ZeigenBis ? 1f : 0f;
                var vorher = m_Sichtbar;
                m_Sichtbar = Mathf.MoveTowards(Mathf.Max(0f, m_Sichtbar), soll, dt * 5f);
                if (m_Sichtbar <= 0f && soll <= 0f)
                {
                    if (vorher != 0f) Faerben(0f);
                    m_Gier = Kopf.eulerAngles.y;
                    return;
                }
                m_Gier = Mathf.LerpAngle(m_Gier, Kopf.eulerAngles.y, 1f - Mathf.Exp(-3f * dt));
                var dreh = Quaternion.Euler(k_Neigung, m_Gier, 0f);
                transform.SetPositionAndRotation(Kopf.position + dreh * Vector3.forward * k_Abstand, dreh);
                var e = 1f - (1f - m_Sichtbar) * (1f - m_Sichtbar);
                m_Inhalt.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, e);
                Faerben(e);
            }
        }

        // ---------- Fadenkreuz ----------

        // Zeigt, wohin deine Technik fliegt: ein Ring in der Zielrichtung (Blick oder Fackel). Liegt er
        // auf dem Gegner, zieht er sich zusammen und leuchtet rot auf.
        public class Fadenkreuz : MonoBehaviour
        {
            public System.Func<Vector3> Richtung;
            public System.Func<Vector3, Vector3, bool> Trifft;
            public Color Farbe = Color.white;
            Renderer m_Ring, m_Punkt;
            float m_Auf;

            public static Fadenkreuz Bauen(System.Func<Vector3> richtung, System.Func<Vector3, Vector3, bool> trifft, Color farbe)
            {
                var go = new GameObject("Fadenkreuz");
                var f = go.AddComponent<Fadenkreuz>();
                f.Richtung = richtung; f.Trifft = trifft; f.Farbe = farbe;
                f.m_Ring = DuellFx.Flaechenteil(PrimitiveType.Quad, go.transform, Vector3.zero, Vector3.one * 0.12f, farbe, DuellFx.Ring).GetComponent<Renderer>();
                f.m_Punkt = DuellFx.Flaechenteil(PrimitiveType.Quad, go.transform, Vector3.zero, Vector3.one * 0.03f, Color.white, DuellFx.Glanz != null ? DuellFx.Glanz : DuellFx.Punkt).GetComponent<Renderer>();
                return f;
            }

            void LateUpdate()
            {
                if (Kopf == null || Richtung == null) return;
                var r = Richtung();
                if (r.sqrMagnitude < 1e-6f) r = Kopf.forward;
                r.Normalize();
                var auf = Trifft != null && Trifft(Kopf.position, r);
                m_Auf = Mathf.MoveTowards(m_Auf, auf ? 1f : 0f, Time.unscaledDeltaTime * 8f);
                transform.SetPositionAndRotation(Kopf.position + r * 2.5f, Quaternion.LookRotation(r));
                var puls = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 14f) * m_Auf;
                m_Ring.transform.localScale = Vector3.one * Mathf.Lerp(0.13f, 0.085f, m_Auf) * puls;
                var c = Color.Lerp(new Color(Farbe.r, Farbe.g, Farbe.b, 0.55f), new Color(1f, 0.35f, 0.3f, 1f), m_Auf);
                DuellFx.Faerben(m_Ring, c);
                DuellFx.Faerben(m_Punkt, new Color(1f, 1f, 1f, Mathf.Lerp(0.5f, 1f, m_Auf)));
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

    // Was den Spieler gerade festhält, vor den Augen: Farbe, großes Wort, ablaufende Leiste.
    public class Zustandsanzeige : MonoBehaviour
    {
        public float Dauer = 1f;
        public Renderer Flaeche;
        public Color Farbe;
        public Transform Leiste;
        public TMP_Text Text;
        float m_Ab;

        void Start() => m_Ab = Time.time;

        void Update()
        {
            var t = Time.time - m_Ab;
            var a = Mathf.Clamp01(t / Dauer);
            var pop = t < 0.15f ? 1f + 2.4f * Mathf.Pow(t / 0.15f - 1f, 3f) + 1.4f * Mathf.Pow(t / 0.15f - 1f, 2f) : 1f;
            Text.transform.localScale = Vector3.one * Mathf.Max(0.01f, pop);
            var aus = a > 0.85f ? 1f - (a - 0.85f) / 0.15f : 1f;
            var flimmern = 0.8f + 0.2f * Mathf.Sin(Time.time * 18f);
            DuellFx.Faerben(Flaeche, new Color(Farbe.r, Farbe.g, Farbe.b, Farbe.a * aus * flimmern));
            var c = Text.color; Text.color = new Color(c.r, c.g, c.b, aus);
            Leiste.localScale = new Vector3(0.24f * (1f - a), 0.012f, 1f);
            if (a >= 1f) Destroy(gameObject);
        }
    }
}
