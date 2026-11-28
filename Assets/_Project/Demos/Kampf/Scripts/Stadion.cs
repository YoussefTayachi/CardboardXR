using System.Collections.Generic;
using CardboardXR.Stereo;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Das Stadion für den Arena-Modus (ohne Kamerabild): Abendhimmel, Rasen mit Kampffeld,
    // ansteigende Tribünen rundherum mit einigen hundert Zuschauern, Banden in Feuer- und
    // Wasserfarben und vier Flutlichtmasten. Alles in Arena-Einheiten unter der Arena, darum
    // wächst es mit ihrem Maßstab mit. Die Zuschauer sind wenige Netze mit Vertexfarben, der
    // Shader KampfPublikum lässt sie wippen und bei Jubeln() springen.
    public class Stadion : MonoBehaviour
    {
        const float k_TribueneInnen = 13.5f;
        const int k_Reihen = 6;
        const float k_Stufe = 1.6f;      // Tiefe und Höhe einer Reihe
        const float k_Platz = 1.5f;      // Abstand der Zuschauer in einer Reihe

        Material m_Publikum;
        float m_Jubel, m_JubelZiel;
        static readonly int k_JubelId = Shader.PropertyToID("_Jubel");

        // thema: Element des Heimmonsters. Feuer baut einen Vulkankessel (dunkler Fels, Lavaring,
        // aufsteigende Glut), Wasser einen Strand mit Wasser um das Feld, Elektro eine Gewitternacht mit
        // Strommasten und Blitzen am Himmel. Normal ist das Abendstadion.
        public static Stadion Bauen(Transform arena, Element thema = Element.Normal)
        {
            var go = new GameObject("Stadion");
            go.transform.SetParent(arena, false);
            go.AddComponent<VirtualEnvironment>();
            var s = go.AddComponent<Stadion>();
            s.Aufbauen();
            s.Thema(thema);
            return s;
        }

        Renderer m_Himmel, m_Rasen, m_Feld;
        Element m_Thema;
        float m_GewitterAb;
        Light m_Blitzlicht;

        static void Toenen(Renderer r, Color c)
        {
            if (r == null || r.sharedMaterial == null) return;
            var m = new Material(r.sharedMaterial);
            m.SetColor("_BaseColor", c);
            r.sharedMaterial = m;
        }

        GameObject Form(PrimitiveType typ, Vector3 pos, Vector3 groesse, Color farbe, Quaternion dreh = default)
        {
            var go = KampfFx.Flaechenteil(typ, transform, pos, groesse, farbe);
            if (dreh != default) go.transform.localRotation = dreh;
            return go;
        }

        void Thema(Element e)
        {
            m_Thema = e;
            if (e == Element.Normal) return;
            if (e == Element.Feuer)
            {
                Toenen(m_Himmel, new Color(1f, 0.42f, 0.28f));
                Toenen(m_Rasen, new Color(0.32f, 0.24f, 0.22f));
                Toenen(m_Feld, new Color(0.75f, 0.55f, 0.45f));
                // Lavaring zwischen Feld und Tribüne, glühende Risse, Vulkankegel hinter den Rängen
                Form(PrimitiveType.Cylinder, new Vector3(0f, 0.002f, 0f), new Vector3(25f, 0.001f, 25f), new Color(1f, 0.35f, 0.05f, 0.9f));
                Form(PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0f), new Vector3(20f, 0.001f, 20f), new Color(0.18f, 0.12f, 0.1f, 1f));
                for (var i = 0; i < 10; i++)
                {
                    var a = i * 36f + 10f;
                    var r = Quaternion.Euler(0f, a, 0f);
                    Form(PrimitiveType.Cube, r * new Vector3(0f, 0.008f, 10.6f), new Vector3(0.25f, 0.01f, Random.Range(1.5f, 3f)), new Color(1f, 0.55f, 0.1f, 0.85f), r);
                }
                for (var i = 0; i < 5; i++)
                {
                    var a = (i * 72f + 20f) * Mathf.Deg2Rad;
                    var pos = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(42f, 55f);
                    var h = Random.Range(16f, 28f);
                    // Kegel aus fünf immer schmaleren Scheiben, oben glühender Krater
                    for (var k = 0; k < 5; k++)
                    {
                        var breite = h * (1.6f - k * 0.27f);
                        Form(PrimitiveType.Cylinder, pos + Vector3.up * (h * (k + 0.5f) / 5f), new Vector3(breite, h * 0.1f, breite), new Color(0.13f - k * 0.01f, 0.08f, 0.07f, 1f));
                    }
                    Form(PrimitiveType.Sphere, pos + Vector3.up * h, new Vector3(h * 0.4f, h * 0.08f, h * 0.4f), new Color(1f, 0.4f, 0.05f, 0.9f));
                }
                KampfFx.Umgebung(transform, Element.Feuer, 11f, 0.2f, 2f);
                Licht(new Color(1f, 0.45f, 0.2f), 1.1f);
            }
            else if (e == Element.Wasser)
            {
                Toenen(m_Himmel, new Color(0.8f, 0.95f, 1.15f));
                Toenen(m_Rasen, new Color(1.05f, 0.92f, 0.7f));
                Toenen(m_Feld, new Color(1.05f, 0.97f, 0.85f));
                // Wasser rund ums Feld, heller Uferstreifen, Felsen im Wasser
                Form(PrimitiveType.Cylinder, new Vector3(0f, 0.002f, 0f), new Vector3(26f, 0.001f, 26f), new Color(0.15f, 0.55f, 0.85f, 0.85f));
                Form(PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0f), new Vector3(19.5f, 0.001f, 19.5f), new Color(0.95f, 0.88f, 0.68f, 1f));
                for (var i = 0; i < 7; i++)
                {
                    var a = (i * 51f + 15f) * Mathf.Deg2Rad;
                    var pos = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(10.8f, 12.2f);
                    var g = Random.Range(0.6f, 1.4f);
                    Form(PrimitiveType.Sphere, pos, new Vector3(g * 1.4f, g, g * 1.2f), new Color(0.45f, 0.5f, 0.55f, 1f));
                }
                KampfFx.Umgebung(transform, Element.Wasser, 11.5f, 0.2f, 2f);
                Licht(new Color(0.75f, 0.9f, 1f), 0.6f);
            }
            else if (e == Element.Elektro)
            {
                Toenen(m_Himmel, new Color(0.3f, 0.26f, 0.5f));
                Toenen(m_Rasen, new Color(0.35f, 0.38f, 0.48f));
                Toenen(m_Feld, new Color(0.7f, 0.75f, 0.9f));
                // Leuchtender Rand ums Feld, vier Strommasten mit glimmenden Köpfen
                Form(PrimitiveType.Cylinder, new Vector3(0f, 0.002f, 0f), new Vector3(21f, 0.001f, 21f), new Color(0.3f, 0.9f, 1f, 0.5f));
                Form(PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0f), new Vector3(20.2f, 0.001f, 20.2f), new Color(0.2f, 0.22f, 0.3f, 1f));
                for (var i = 0; i < 4; i++)
                {
                    var a = (i * 90f) * Mathf.Deg2Rad;
                    var pos = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 11.5f;
                    Form(PrimitiveType.Cylinder, pos + Vector3.up * 3f, new Vector3(0.35f, 3f, 0.35f), new Color(0.25f, 0.27f, 0.32f, 1f));
                    Form(PrimitiveType.Sphere, pos + Vector3.up * 6.2f, Vector3.one * 0.9f, new Color(0.5f, 1f, 1f, 1f));
                    var funken = new GameObject("Mastfunken").transform;
                    funken.SetParent(transform, false);
                    funken.localPosition = pos + Vector3.up * 6.2f;
                    KampfFx.Schwanzfunken(funken);
                }
                KampfFx.Umgebung(transform, Element.Elektro, 10.5f, 0.3f, 1.5f);
                m_Blitzlicht = Licht(new Color(0.75f, 0.8f, 1f), 0f);
                m_GewitterAb = Time.time + 2f;
            }
        }

        Light Licht(Color c, float staerke)
        {
            var l = new GameObject("Stimmungslicht").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localRotation = Quaternion.Euler(50f, 30f, 0f);
            l.type = LightType.Directional; l.color = c; l.intensity = staerke; l.shadows = LightShadows.None;
            return l;
        }

        // Gewitter: alle paar Sekunden ein Blitz am Himmel, das Licht flackert grell auf
        void Gewitter()
        {
            if (m_Blitzlicht == null) return;
            m_Blitzlicht.intensity = Mathf.MoveTowards(m_Blitzlicht.intensity, 0f, Time.deltaTime * 8f);
            if (Time.time < m_GewitterAb) return;
            m_GewitterAb = Time.time + Random.Range(3f, 7f);
            m_Blitzlicht.intensity = 2.2f;
            var a = Random.Range(0f, Mathf.PI * 2f);
            var p = transform.TransformPoint(new Vector3(Mathf.Cos(a) * 40f, 30f, Mathf.Sin(a) * 40f));
            Aufblitzen.Starten(p, KampfFx.LichthofFlaeche, new Color(0.8f, 0.85f, 1f), 10f * KampfFx.S, 40f * KampfFx.S, 0.35f, true);
        }

        static Material M(string name)
        {
            var m = Resources.Load<Material>("KampfRes/" + name);
            if (m == null) Debug.LogWarning("[Kampf] Material fehlt: " + name);
            return m;
        }

        void Aufbauen()
        {
            // Himmel als große Kuppel um alles, von innen gesehen
            var himmel = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(himmel.GetComponent<Collider>());
            himmel.name = "Himmel";
            himmel.transform.SetParent(transform, false);
            himmel.transform.localScale = new Vector3(-140f, 140f, 140f);
            Teil(himmel, M("Himmel"), false);
            m_Himmel = himmel.GetComponent<Renderer>();

            // Rasen weit hinaus, darauf das Kampffeld mit Kreidelinien
            var rasen = Flaeche("Rasen", 160f, 0f);
            Teil(rasen, M("Rasen"), true);
            var feld = Flaeche("Feld", 18f, 0.01f);
            Teil(feld, M("Feld"), true);
            m_Rasen = rasen.GetComponent<Renderer>();
            m_Feld = feld.GetComponent<Renderer>();

            BaueTribuenen();
            BauePublikum();
            BaueBanden();
            BaueFlutlicht();
            m_Publikum = M("Publikum");
            Debug.Log("[Kampf] Stadion gebaut");
        }

        GameObject Flaeche(string name, float groesse, float hoehe)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetParent(transform, false);
            q.transform.localPosition = new Vector3(0f, hoehe, 0f);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = new Vector3(groesse, groesse, 1f);
            return q;
        }

        static void Teil(GameObject go, Material m, bool schattenEmpfangen)
        {
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = schattenEmpfangen;
        }

        GameObject Netz(string name, Mesh mesh, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // Ansteigende Betonstufen als Ring, oben eine Rückwand
        void BaueTribuenen()
        {
            const int teile = 72;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (var reihe = 0; reihe < k_Reihen; reihe++)
            {
                var r0 = k_TribueneInnen + reihe * k_Stufe;
                var r1 = r0 + k_Stufe;
                var h = (reihe + 1) * k_Stufe * 0.7f;
                var hVorher = reihe * k_Stufe * 0.7f;
                for (var i = 0; i < teile; i++)
                {
                    var a0 = i * Mathf.PI * 2f / teile; var a1 = (i + 1) * Mathf.PI * 2f / teile;
                    Vector3 P(float r, float a, float y) => new(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                    var innen = -new Vector3(Mathf.Cos((a0 + a1) / 2f), 0f, Mathf.Sin((a0 + a1) / 2f));
                    // Trittfläche (nach oben)
                    Viereck(v, uv, t, P(r0, a0, h), P(r0, a1, h), P(r1, a1, h), P(r1, a0, h), r1 - r0, Vector3.up);
                    // Setzstufe (senkrecht, zur Mitte)
                    Viereck(v, uv, t, P(r0, a0, hVorher), P(r0, a1, hVorher), P(r0, a1, h), P(r0, a0, h), h - hVorher, innen);
                }
            }
            // Rückwand
            var rr = k_TribueneInnen + k_Reihen * k_Stufe;
            var hh = k_Reihen * k_Stufe * 0.7f;
            for (var i = 0; i < teile; i++)
            {
                var a0 = i * Mathf.PI * 2f / teile; var a1 = (i + 1) * Mathf.PI * 2f / teile;
                Viereck(v, uv, t, new Vector3(Mathf.Cos(a0) * rr, hh, Mathf.Sin(a0) * rr), new Vector3(Mathf.Cos(a1) * rr, hh, Mathf.Sin(a1) * rr),
                    new Vector3(Mathf.Cos(a1) * rr, hh + 4f, Mathf.Sin(a1) * rr), new Vector3(Mathf.Cos(a0) * rr, hh + 4f, Mathf.Sin(a0) * rr), 4f,
                    -new Vector3(Mathf.Cos((a0 + a1) / 2f), 0f, Mathf.Sin((a0 + a1) / 2f)));
            }
            var mesh = new Mesh { name = "Tribuenen", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Netz("Tribuenen", mesh, M("Beton"));
        }

        // Viereck, einseitig, zur gewünschten Seite (soll) gedreht; eigene Punkte je Fläche für saubere Normalen
        static void Viereck(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float hoehe, Vector3 soll)
        {
            var i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            var breite = Vector3.Distance(a, b) * 0.25f;
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(breite, 0)); uv.Add(new Vector2(breite, hoehe * 0.25f)); uv.Add(new Vector2(0, hoehe * 0.25f));
            // Unity zeichnet Dreiecke im Uhrzeigersinn als Vorderseite: Normale = Kreuz(b-a, c-a)
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), soll) >= 0f) t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            else t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
        }

        // Zuschauer: Körper, Kopf, zwei Arme als Quader, zur Mitte gedreht
        void BauePublikum()
        {
            var rng = new System.Random(5);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Color[] hemden = { new(0.95f, 0.45f, 0.1f), new(0.2f, 0.5f, 0.95f), new(0.95f, 0.95f, 0.95f), new(0.9f, 0.2f, 0.2f), new(0.2f, 0.75f, 0.9f), new(1f, 0.8f, 0.2f), new(0.3f, 0.3f, 0.35f), new(0.55f, 0.25f, 0.7f) };
            Color[] haut = { new(0.98f, 0.82f, 0.7f), new(0.85f, 0.65f, 0.5f), new(0.6f, 0.42f, 0.3f), new(0.4f, 0.28f, 0.2f) };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var u2 = new List<Vector2>(); var t = new List<int>();
            var zahl = 0;
            for (var reihe = 0; reihe < k_Reihen; reihe++)
            {
                var r = k_TribueneInnen + reihe * k_Stufe + k_Stufe * 0.5f;
                var boden = (reihe + 1) * k_Stufe * 0.7f;
                var plaetze = Mathf.FloorToInt(2f * Mathf.PI * r / k_Platz);
                for (var i = 0; i < plaetze; i++)
                {
                    if (rng.NextDouble() < 0.12) continue;
                    var a = (i + R(-0.2f, 0.2f)) * Mathf.PI * 2f / plaetze;
                    var pos = new Vector3(Mathf.Cos(a) * r, boden, Mathf.Sin(a) * r);
                    var dreh = Quaternion.LookRotation(-new Vector3(pos.x, 0f, pos.z).normalized, Vector3.up);
                    var groesse = R(0.85f, 1.1f);
                    var hemd = hemden[rng.Next(hemden.Length)];
                    // Fans vorn eher in Teamfarben: Seite des Spielers orange, Gegnerseite blau
                    if (rng.NextDouble() < 0.45) hemd = pos.z > 0 ? hemden[0] : hemden[1];
                    var h = haut[rng.Next(haut.Length)];
                    var phase = (float)rng.NextDouble();
                    Saeule(v, n, c, u2, t, pos, dreh, 0.5f * groesse, 1.75f * groesse, 0.42f * groesse, 0.3f * groesse, hemd, phase);
                    Saeule(v, n, c, u2, t, pos, dreh, 0f, 0.5f * groesse, 0.26f * groesse, 0.3f * groesse, hemd * 0.35f, phase);
                    Kugel(v, n, c, u2, t, pos + Vector3.up * 2.05f * groesse, 0.3f * groesse, h, phase);
                    Arm(v, n, c, u2, t, pos, dreh, -0.48f * groesse, groesse, h, phase);
                    Arm(v, n, c, u2, t, pos, dreh, 0.48f * groesse, groesse, h, phase);
                    zahl++;
                }
            }
            var mesh = new Mesh { name = "Publikum", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(1, u2); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.one * 2f);
            Netz("Publikum", mesh, M("Publikum"));
            Debug.Log($"[Kampf] Publikum: {zahl} Zuschauer, {v.Count} Punkte");
        }

        // Achteckige Säule von unten nach oben, Radius unten und oben (Körper, Beine)
        static void Saeule(List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector2> u2, List<int> t, Vector3 pos, Quaternion dreh, float y0, float y1, float rOben, float rUnten, Color farbe, float phase)
        {
            const int k = 8;
            var start = v.Count;
            for (var i = 0; i <= k; i++)
            {
                var a = i * Mathf.PI * 2f / k;
                var richtung = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.65f);
                v.Add(pos + dreh * (richtung * rUnten + Vector3.up * y0));
                v.Add(pos + dreh * (richtung * rOben + Vector3.up * y1));
                var nw = dreh * richtung.normalized;
                n.Add(nw); n.Add(nw);
                c.Add(farbe); c.Add(farbe);
                u2.Add(new Vector2(phase, 0f)); u2.Add(new Vector2(phase, 0f));
            }
            for (var i = 0; i < k; i++)
            {
                var b = start + i * 2;
                t.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 });
            }
            // Deckel oben (Schultern)
            var mitte = v.Count;
            v.Add(pos + dreh * (Vector3.up * y1)); n.Add(Vector3.up); c.Add(farbe); u2.Add(new Vector2(phase, 0f));
            for (var i = 0; i < k; i++) t.AddRange(new[] { mitte, start + i * 2 + 3, start + i * 2 + 1 });
        }

        // Kugel mit wenigen Flächen (Kopf)
        static void Kugel(List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector2> u2, List<int> t, Vector3 mitte, float r, Color farbe, float phase)
        {
            const int ringe = 5, teile = 8;
            var start = v.Count;
            for (var j = 0; j <= ringe; j++)
            {
                var th = j * Mathf.PI / ringe;
                for (var i = 0; i <= teile; i++)
                {
                    var ph = i * Mathf.PI * 2f / teile;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    v.Add(mitte + d * r); n.Add(d); c.Add(farbe); u2.Add(new Vector2(phase, 0.5f));
                }
            }
            for (var j = 0; j < ringe; j++)
                for (var i = 0; i < teile; i++)
                {
                    var a = start + j * (teile + 1) + i; var b = a + teile + 1;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
        }

        // Arm als Quader von der Schulter nach unten. Die unteren Ecken sind markiert (uv2.y = 1), der
        // Shader hebt sie beim Jubeln an.
        static void Arm(List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector2> u2, List<int> t, Vector3 pos, Quaternion dreh, float x, float g, Color farbe, float phase)
        {
            var start = v.Count;
            Quader(v, n, c, u2, t, pos, dreh, new Vector3(x, 1.25f * g, 0f), new Vector3(0.2f, 1.0f, 0.2f) * g, farbe, phase, 0f);
            var unten = pos.y + 0.75f * g + 0.01f;
            for (var i = start; i < v.Count; i++)
                if (v[i].y < unten) u2[i] = new Vector2(phase, 1f);
        }

        static void Quader(List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector2> u2, List<int> t, Vector3 pos, Quaternion dreh, Vector3 mitte, Vector3 groesse, Color farbe, float phase, float art)
        {
            var h = groesse * 0.5f;
            Vector3[] achsen = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var ax in achsen)
            {
                var a1 = ax.x != 0 ? Vector3.up : Vector3.right;
                var a2 = Vector3.Cross(ax, a1);
                var i = v.Count;
                Vector3 E(float s1, float s2) => pos + dreh * (mitte + Vector3.Scale(ax + a1 * s1 + a2 * s2, h));
                v.Add(E(-1, -1)); v.Add(E(1, -1)); v.Add(E(1, 1)); v.Add(E(-1, 1));
                var nw = dreh * ax;
                for (var k = 0; k < 4; k++) { n.Add(nw); c.Add(farbe); u2.Add(new Vector2(phase, art)); }
                t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
        }

        // Banden vor den Tribünen: leuchtende Felder in Feuer- und Wasserfarbe im Wechsel
        void BaueBanden()
        {
            const int teile = 24;
            var feuer = M("BandeFeuer"); var wasser = M("BandeWasser");
            var r = k_TribueneInnen - 0.4f;
            for (var i = 0; i < teile; i++)
            {
                var a = (i + 0.5f) * Mathf.PI * 2f / teile;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = "Bande";
                q.transform.SetParent(transform, false);
                q.transform.localPosition = new Vector3(Mathf.Cos(a) * r, 0.6f, Mathf.Sin(a) * r);
                q.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), Vector3.up);
                q.transform.localScale = new Vector3(2f * Mathf.PI * r / teile * 0.92f, 1.1f, 1f);
                Teil(q, i % 2 == 0 ? feuer : wasser, false);
            }
        }

        // Vier Masten mit leuchtenden Scheinwerferköpfen und einem großen Lichthof
        void BaueFlutlicht()
        {
            var mast = M("Mast"); var hof = M("Flutlicht");
            for (var i = 0; i < 4; i++)
            {
                var a = (i * 90f + 45f) * Mathf.Deg2Rad;
                var basis = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 23f;
                var stange = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(stange.GetComponent<Collider>());
                stange.transform.SetParent(transform, false);
                stange.transform.localPosition = basis + Vector3.up * 11f;
                stange.transform.localScale = new Vector3(0.6f, 11f, 0.6f);
                Teil(stange, mast, false);
                var kopf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(kopf.GetComponent<Collider>());
                kopf.transform.SetParent(transform, false);
                kopf.transform.localPosition = basis + Vector3.up * 22.5f;
                kopf.transform.localRotation = Quaternion.LookRotation(-basis.normalized, Vector3.up) * Quaternion.Euler(25f, 0f, 0f);
                kopf.transform.localScale = new Vector3(4f, 2.2f, 0.5f);
                Teil(kopf, M("Scheinwerfer"), false);
                var schein = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(schein.GetComponent<Collider>());
                schein.transform.SetParent(transform, false);
                schein.transform.localPosition = basis + Vector3.up * 22.5f - basis.normalized * 0.6f;
                schein.transform.localScale = Vector3.one * 14f;
                schein.AddComponent<ZurKamera>();
                Teil(schein, hof, false);
            }
        }

        public void Jubeln(float staerke) => m_JubelZiel = Mathf.Max(m_JubelZiel, Mathf.Clamp01(staerke));

        void Update()
        {
            m_JubelZiel = Mathf.MoveTowards(m_JubelZiel, 0.15f, Time.deltaTime * 0.35f);
            m_Jubel = Mathf.Lerp(m_Jubel, m_JubelZiel, Time.deltaTime * 6f);
            if (m_Publikum != null) m_Publikum.SetFloat(k_JubelId, m_Jubel);
            if (m_Thema == Element.Elektro) Gewitter();
        }

        void OnDestroy()
        {
            if (m_Publikum != null) m_Publikum.SetFloat(k_JubelId, 0f);
        }
    }

    // Dreht eine Fläche immer zur Kamera (Lichthöfe, Schadenszahlen).
    public class ZurKamera : MonoBehaviour
    {
        public static Transform Kopf;   // vom Spiel gesetzt (core.Head)

        void LateUpdate()
        {
            var k = Kopf != null ? Kopf : Camera.main != null ? Camera.main.transform : null;
            if (k != null) transform.rotation = k.rotation;
        }
    }
}
