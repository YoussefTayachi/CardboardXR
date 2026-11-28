using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Die Effekte der zwölf Techniken, die über Feuerkugel und Fels hinausgehen: der Feuerdrache mit
    // schlängelndem Leib, die Feuerwelle, Flammen- und Blitzschild, Blitzstrahl, Kugelblitz, der
    // Donnerschlag aus dem Himmel und die Felssäule. Alles in Metern in der Welt.
    public static partial class DuellFx
    {
        public static readonly Color BlitzFarbe = new(0.55f, 0.85f, 1f, 1f);

        // Aufladen: Funken strömen von außen in die Hand, ein Licht wird heller. Hängt an der Hand.
        public static void Sammeln(Transform hand, Color farbe, float dauer)
        {
            var go = new GameObject("Aufladen");
            go.transform.SetParent(hand, false);
            var ps = Neu(go.transform, "Sog", false, Funkenbild != null ? Funkenbild : Punkt);
            var tsf = ps.textureSheetAnimation; tsf.enabled = false;
            var m = ps.main;
            m.duration = dauer; m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = 0.35f; m.startSpeed = -1.6f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            m.startColor = farbe;
            var em = ps.emission; em.rateOverTime = 90f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.55f;
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1f;
            ps.Play();
            var hof = Hof(go.transform, 0.35f, new Color(farbe.r, farbe.g, farbe.b, 0.6f));
            var sz = hof.sizeOverLifetime; sz.enabled = false;
            go.AddComponent<Anschwellen>().Dauer = dauer;
            var licht = new GameObject("Licht").AddComponent<Light>();
            licht.transform.SetParent(go.transform, false);
            licht.type = LightType.Point; licht.color = farbe; licht.range = 2.5f; licht.intensity = 0.5f; licht.shadows = LightShadows.None;
            Object.Destroy(go, dauer + 0.1f);
        }

        // ---------- Feuer ----------

        // Feuerdrache: ein flammender Kopf mit glühenden Augen, der in Schlangenlinien fliegt, und ein
        // Leib aus neun Flammengliedern, die seinem Weg folgen und nach hinten kleiner werden.
        public static void Drache(Transform go, float groesse)
        {
            var kopf = new GameObject("Kopf").transform;
            kopf.SetParent(go, false);
            Feuerkugel(kopf, groesse);
            Hof(kopf, groesse * 4f, new Color(1f, 0.4f, 0.08f, 0.4f));
            // Kiefer: zwei gestreckte Flammenzungen nach vorn
            foreach (var seite in new[] { -1f, 1f })
            {
                var k = Neu(kopf, "Kiefer", true, Flamme, 30f);
                k.transform.localPosition = new Vector3(seite * groesse * 0.25f, seite * groesse * 0.1f, groesse * 0.2f);
                var m = k.main;
                m.simulationSpace = ParticleSystemSimulationSpace.Local;
                m.startLifetime = 0.18f; m.startSpeed = groesse * 4f;
                m.startSize = new ParticleSystem.MinMaxCurve(groesse * 0.35f, groesse * 0.55f);
                var em = k.emission; em.rateOverTime = 45f;
                var sh = k.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.01f;
                var col = k.colorOverLifetime; col.enabled = true;
                col.color = Verlauf(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.5f, 0.1f), new Color(0.8f, 0.1f, 0.02f));
                k.Play();
            }
            // glühende Augen
            foreach (var seite in new[] { -1f, 1f })
            {
                var auge = Hof(kopf, groesse * 0.45f, new Color(1f, 1f, 0.7f, 1f));
                auge.transform.localPosition = new Vector3(seite * groesse * 0.22f, groesse * 0.22f, groesse * 0.1f);
            }
            Leuchtspur(kopf, groesse * 0.9f, new Color(1f, 0.6f, 0.2f, 0.85f), new Color(0.8f, 0.1f, 0.02f, 0f), 0.45f);
            var leib = go.gameObject.AddComponent<Drachenleib>();
            leib.Kopf = kopf; leib.Groesse = groesse;
        }

        // Feuerwelle: eine Front aus Flammen, die über den Boden läuft und verbrannten Boden hinterlässt.
        public static void Feuerfront(Transform go, float breite)
        {
            var ps = Neu(go, "Feuerfront", true, Flamme, 28f);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.gravityModifier = -0.3f;
            var em = ps.emission; em.rateOverTime = 140f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(breite, 0.05f, 0.25f);
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Verlauf(new Color(1f, 0.9f, 0.5f), new Color(1f, 0.45f, 0.06f), new Color(0.5f, 0.08f, 0.02f));
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.3f));
            ps.Play();
            var licht = new GameObject("Licht").AddComponent<Light>();
            licht.transform.SetParent(go, false); licht.transform.localPosition = Vector3.up * 0.5f;
            licht.type = LightType.Point; licht.color = new Color(1f, 0.5f, 0.15f); licht.range = 3f; licht.intensity = 2.5f; licht.shadows = LightShadows.None;
            licht.gameObject.AddComponent<Flackern>().Licht = licht;
        }

        // Flammenschild: ein Vorhang aus hohen Flammen, durch den man den Gegner flackern sieht.
        public static void Flammenvorhang(Transform go, float breite, float hoehe)
        {
            var ps = Neu(go, "Vorhang", true, Flamme, 26f);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(hoehe * 1.3f, hoehe * 2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission; em.rateOverTime = 160f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(breite, 0.12f, 0.02f);
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.15f; lim.limit = hoehe;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Verlauf(new Color(1f, 0.85f, 0.45f), new Color(1f, 0.42f, 0.05f), new Color(0.6f, 0.08f, 0.02f));
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.3f));
            ps.Play();
            var glanz = Hof(go, breite * 1.6f, new Color(1f, 0.45f, 0.1f, 0.25f));
            glanz.transform.localPosition = new Vector3(0f, hoehe * 0.5f, 0f);
            var licht = new GameObject("Licht").AddComponent<Light>();
            licht.transform.SetParent(go, false); licht.transform.localPosition = new Vector3(0f, hoehe * 0.5f, -0.3f);
            licht.type = LightType.Point; licht.color = new Color(1f, 0.5f, 0.15f); licht.range = 4f; licht.intensity = 3f; licht.shadows = LightShadows.None;
            licht.gameObject.AddComponent<Flackern>().Licht = licht;
        }

        // ---------- Blitz ----------

        // Zackige Linie von a nach b: Mittelpunkte werden seitlich verschoben, mehrfach unterteilt.
        public static void Zickzack(List<Vector3> punkte, Vector3 a, Vector3 b, float zacken, int stufen = 4)
        {
            punkte.Clear();
            punkte.Add(a); punkte.Add(b);
            var quer1 = Vector3.Cross((b - a).normalized, Vector3.up);
            if (quer1.sqrMagnitude < 1e-4f) quer1 = Vector3.right;
            quer1.Normalize();
            var quer2 = Vector3.Cross((b - a).normalized, quer1).normalized;
            for (var s = 0; s < stufen; s++)
            {
                for (var i = punkte.Count - 1; i > 0; i--)
                {
                    var m = (punkte[i] + punkte[i - 1]) * 0.5f;
                    m += quer1 * Random.Range(-zacken, zacken) + quer2 * Random.Range(-zacken, zacken);
                    punkte.Insert(i, m);
                }
                zacken *= 0.5f;
            }
        }

        public static LineRenderer Blitzlinie(Transform parent, float breite, Color farbe)
        {
            var go = new GameObject("Blitzlinie");
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Spur;
            lr.useWorldSpace = true;
            lr.widthMultiplier = breite;
            lr.startColor = farbe; lr.endColor = farbe;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        // Blitzstrahl: zuckende Linie vom Ursprung bis zur Spitze des Geschosses.
        public static void Strahl(Transform go, Vector3 ursprung)
        {
            var s = go.gameObject.AddComponent<Strahlzucken>();
            s.Ursprung = ursprung;
            Hof(go, 0.35f, new Color(0.7f, 0.9f, 1f, 0.9f));
            var licht = new GameObject("Licht").AddComponent<Light>();
            licht.transform.SetParent(go, false);
            licht.type = LightType.Point; licht.color = BlitzFarbe; licht.range = 3f; licht.intensity = 3f; licht.shadows = LightShadows.None;
        }

        // Kugelblitz: knisternde blaue Kugel mit Bögen um sich herum.
        public static void Kugelblitz(Transform go, float groesse)
        {
            Hof(go, groesse * 4f, new Color(0.35f, 0.6f, 1f, 0.45f));
            Hof(go, groesse * 1.6f, new Color(0.85f, 0.95f, 1f, 0.95f));
            var funken = Neu(go, "Funken", true, Funkenbild != null ? Funkenbild : Punkt);
            var tsf = funken.textureSheetAnimation; tsf.enabled = false;
            var m = funken.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            m.startColor = BlitzFarbe;
            var em = funken.emission; em.rateOverTime = 60f;
            var sh = funken.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = groesse * 0.4f;
            var r = funken.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1f;
            funken.Play();
            var b = go.gameObject.AddComponent<Kugelboegen>();
            b.Radius = groesse * 1.3f;
            var licht = new GameObject("Licht").AddComponent<Light>();
            licht.transform.SetParent(go, false);
            licht.type = LightType.Point; licht.color = BlitzFarbe; licht.range = 3f; licht.intensity = 2.5f; licht.shadows = LightShadows.None;
            licht.gameObject.AddComponent<Flackern>().Licht = licht;
            Leuchtspur(go, groesse * 0.8f, new Color(0.7f, 0.9f, 1f, 0.8f), new Color(0.2f, 0.4f, 1f, 0f), 0.3f);
        }

        // Blitzschild: eine durchscheinende Energiefläche mit Bögen, die darüber laufen.
        public static void Energiewand(Transform go, float breite, float hoehe)
        {
            var flaeche = Flaechenteil(PrimitiveType.Quad, go, new Vector3(0f, hoehe * 0.5f, 0f), new Vector3(breite, hoehe, 1f), new Color(0.3f, 0.65f, 1f, 0.28f), Holo);
            flaeche.name = "Energie";
            var b = go.gameObject.AddComponent<Wandboegen>();
            b.Breite = breite; b.Hoehe = hoehe;
            var licht = new GameObject("Licht").AddComponent<Light>();
            licht.transform.SetParent(go, false); licht.transform.localPosition = new Vector3(0f, hoehe * 0.5f, -0.3f);
            licht.type = LightType.Point; licht.color = BlitzFarbe; licht.range = 3.5f; licht.intensity = 2f; licht.shadows = LightShadows.None;
            licht.gameObject.AddComponent<Flackern>().Licht = licht;
        }

        // Donnerschlag: ein Blitz fährt aus dem Himmel in den Boden.
        public static void Donnerkeil(Vector3 boden)
        {
            var go = new GameObject("Donnerkeil");
            go.transform.position = boden;
            var k = go.AddComponent<Himmelsblitz>();
            k.Oben = boden + Vector3.up * 12f + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
            Blitz(boden + Vector3.up * 1.5f, BlitzFarbe, 8f, 9f);
            Druckwelle(boden + Vector3.up * 0.03f, Vector3.up, 1.6f, new Color(0.6f, 0.85f, 1f, 0.9f), 0.4f);
            Brandspur(boden, 1.2f);
            var funken = Neu(go.transform, "Funken", false, Funkenbild != null ? Funkenbild : Punkt);
            var tsf = funken.textureSheetAnimation; tsf.enabled = false;
            var m = funken.main;
            m.duration = 0.1f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            m.startColor = BlitzFarbe; m.gravityModifier = 0.8f;
            var em = funken.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
            var sh = funken.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.2f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var r = funken.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1f;
            funken.Play();
            Staubwolke(go.transform, 1.2f, new Color(0.4f, 0.45f, 0.55f), 14);
            Object.Destroy(go, 2f);
        }

        // ---------- Erde ----------

        // Felssäule: ein mächtiger Fels schießt aus dem Boden, bleibt kurz stehen und sinkt zurück.
        public static void Saeule(Transform parent, Vector3 boden)
        {
            var go = Felsbrocken(parent, new Vector3(0.85f, 2.6f, 0.85f), Random.Range(0, 6), "Felssaeule");
            go.transform.position = boden;
            go.transform.rotation = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-6f, 6f));
            var s = go.AddComponent<Saeulenstoss>();
            s.Boden = boden.y; s.Hoehe = 2.6f;
            FelsEinschlag(boden + Vector3.up * 0.3f, 0.8f);
            Staubwolke(go.transform, 1.4f, new Color(0.55f, 0.48f, 0.4f), 22);
        }

        // Ansage eines Einschlags: ein Kreis am Boden, der sich füllt, bis es einschlägt.
        public static GameObject Zielkreis(Transform parent, Vector3 boden, float radius, Color farbe, float dauer)
        {
            var go = new GameObject("Zielkreis");
            go.transform.SetParent(parent, false);
            go.transform.position = boden + Vector3.up * 0.01f;
            var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(go.transform, false);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = Vector3.one * radius * 2.3f;
            var r = ring.GetComponent<Renderer>(); r.sharedMaterial = Ring; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var innen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(innen.GetComponent<Collider>());
            innen.transform.SetParent(go.transform, false);
            innen.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var ri = innen.GetComponent<Renderer>(); ri.sharedMaterial = Glanz != null ? Glanz : Punkt; ri.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var z = go.AddComponent<Zielfuellen>();
            z.Ring = r; z.Innen = innen.transform; z.InnenR = ri; z.Radius = radius; z.Farbe = farbe; z.Dauer = dauer;
            Object.Destroy(go, dauer + 0.15f);
            return go;
        }
    }

    // Der Leib des Feuerdrachen: neun Glieder folgen mit Verzug dem Weg des Kopfes, der in
    // Schlangenlinien fliegt. Verschwindet der Drache, verglühen die Glieder.
    public class Drachenleib : MonoBehaviour
    {
        public Transform Kopf;
        public float Groesse = 0.3f;
        const int k_Glieder = 9;
        const float k_Abstand = 0.05f;   // s zwischen zwei Gliedern
        readonly List<(float t, Vector3 p)> m_Weg = new();
        readonly List<Transform> m_Glieder = new();
        float m_Ab;
        Vector3 m_Vorher;

        void Start()
        {
            m_Ab = Time.time;
            m_Vorher = transform.position;
            for (var i = 0; i < k_Glieder; i++)
            {
                var g = new GameObject("Glied " + i).transform;
                g.position = transform.position;
                var groesse = Groesse * Mathf.Lerp(0.9f, 0.35f, i / (float)(k_Glieder - 1));
                var ps = g.gameObject.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = ps.main;
                m.loop = true; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
                m.startSize = new ParticleSystem.MinMaxCurve(groesse * 0.8f, groesse * 1.3f);
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var em = ps.emission; em.rateOverTime = 40f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = groesse * 0.2f;
                var col = ps.colorOverLifetime; col.enabled = true;
                var gr = new Gradient();
                gr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.45f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.05f), 0.5f), new GradientColorKey(new Color(0.6f, 0.08f, 0.02f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
                col.color = gr;
                var ta = ps.textureSheetAnimation; ta.enabled = true; ta.numTilesX = 4; ta.numTilesY = 4;
                ta.timeMode = ParticleSystemAnimationTimeMode.FPS; ta.fps = 28f; ta.startFrame = new ParticleSystem.MinMaxCurve(0f, 15f);
                var r = g.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = DuellFx.Flamme;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ps.Play();
                m_Glieder.Add(g);
            }
        }

        void LateUpdate()
        {
            if (Kopf == null) return;
            var t = Time.time - m_Ab;
            // Schlängeln: der Kopf weicht quer zur Flugrichtung aus, seitlich und etwas in der Höhe
            var richtung = transform.position - m_Vorher;
            m_Vorher = transform.position;
            if (richtung.sqrMagnitude > 1e-8f)
            {
                var quer = Vector3.Cross(Vector3.up, richtung.normalized).normalized;
                var welle = Mathf.Sin(t * 9f) * Groesse * 0.9f * Mathf.Clamp01(t * 3f);
                Kopf.position = transform.position + quer * welle + Vector3.up * Mathf.Sin(t * 5.5f) * Groesse * 0.35f;
                Kopf.rotation = Quaternion.LookRotation(richtung.normalized);
            }
            m_Weg.Add((Time.time, Kopf.position));
            while (m_Weg.Count > 0 && Time.time - m_Weg[0].t > k_Glieder * k_Abstand + 0.2f) m_Weg.RemoveAt(0);
            for (var i = 0; i < m_Glieder.Count; i++)
            {
                var ziel = Time.time - (i + 1) * k_Abstand;
                var p = m_Weg[0].p;
                for (var k = m_Weg.Count - 1; k >= 0; k--) if (m_Weg[k].t <= ziel) { p = m_Weg[k].p; break; }
                m_Glieder[i].position = p;
            }
        }

        void OnDestroy()
        {
            foreach (var g in m_Glieder)
            {
                if (g == null) continue;
                var ps = g.GetComponent<ParticleSystem>();
                if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(g.gameObject, 0.4f);
            }
        }
    }

    // Blitzstrahl: zuckt jedes Bild neu vom Ursprung zur Spitze.
    public class Strahlzucken : MonoBehaviour
    {
        public Vector3 Ursprung;
        LineRenderer m_Kern, m_Hof;
        readonly List<Vector3> m_Punkte = new();

        void Start()
        {
            m_Hof = DuellFx.Blitzlinie(null, 0.12f, new Color(0.35f, 0.6f, 1f, 0.5f));
            m_Kern = DuellFx.Blitzlinie(null, 0.035f, new Color(0.95f, 0.98f, 1f, 1f));
        }

        void LateUpdate()
        {
            DuellFx.Zickzack(m_Punkte, Ursprung, transform.position, 0.18f);
            m_Kern.positionCount = m_Punkte.Count; m_Kern.SetPositions(m_Punkte.ToArray());
            m_Hof.positionCount = m_Punkte.Count; m_Hof.SetPositions(m_Punkte.ToArray());
        }

        void OnDestroy()
        {
            if (m_Kern != null) Destroy(m_Kern.gameObject, 0.08f);
            if (m_Hof != null) Destroy(m_Hof.gameObject, 0.08f);
        }
    }

    // Kleine Bögen, die um einen Kugelblitz zucken.
    public class Kugelboegen : MonoBehaviour
    {
        public float Radius = 0.3f;
        readonly List<LineRenderer> m_Boegen = new();
        readonly List<Vector3> m_Punkte = new();
        float m_Neu;

        void Start()
        {
            for (var i = 0; i < 3; i++) m_Boegen.Add(DuellFx.Blitzlinie(transform, 0.02f, new Color(0.8f, 0.92f, 1f, 0.9f)));
        }

        void LateUpdate()
        {
            if (Time.time < m_Neu) return;
            m_Neu = Time.time + 0.04f;
            foreach (var b in m_Boegen)
            {
                var a = transform.position + Random.onUnitSphere * Radius * 0.3f;
                var z = transform.position + Random.onUnitSphere * Radius;
                DuellFx.Zickzack(m_Punkte, a, z, Radius * 0.35f, 3);
                b.positionCount = m_Punkte.Count; b.SetPositions(m_Punkte.ToArray());
            }
        }
    }

    // Bögen, die über einen Blitzschild laufen.
    public class Wandboegen : MonoBehaviour
    {
        public float Breite = 1.4f, Hoehe = 1.5f;
        readonly List<LineRenderer> m_Boegen = new();
        readonly List<Vector3> m_Punkte = new();
        float m_Neu;

        void Start()
        {
            for (var i = 0; i < 4; i++) m_Boegen.Add(DuellFx.Blitzlinie(transform, 0.03f, new Color(0.75f, 0.9f, 1f, 0.95f)));
        }

        void LateUpdate()
        {
            if (Time.time < m_Neu) return;
            m_Neu = Time.time + 0.05f;
            foreach (var b in m_Boegen)
            {
                var a = transform.TransformPoint(new Vector3(Random.Range(-0.5f, 0.5f) * Breite, Random.Range(0f, 1f) * Hoehe, 0f));
                var z = transform.TransformPoint(new Vector3(Random.Range(-0.5f, 0.5f) * Breite, Random.Range(0f, 1f) * Hoehe, 0f));
                DuellFx.Zickzack(m_Punkte, a, z, 0.12f, 3);
                b.positionCount = m_Punkte.Count; b.SetPositions(m_Punkte.ToArray());
            }
        }
    }

    // Blitz aus dem Himmel: drei kurze Zuckungen, dann verglüht er.
    public class Himmelsblitz : MonoBehaviour
    {
        public Vector3 Oben;
        LineRenderer m_Kern, m_Hof;
        readonly List<Vector3> m_Punkte = new();
        float m_Ab, m_Neu;

        void Start()
        {
            m_Ab = Time.time;
            m_Hof = DuellFx.Blitzlinie(transform, 0.35f, new Color(0.35f, 0.6f, 1f, 0.6f));
            m_Kern = DuellFx.Blitzlinie(transform, 0.08f, new Color(0.95f, 0.98f, 1f, 1f));
        }

        void LateUpdate()
        {
            var t = Time.time - m_Ab;
            var an = t < 0.35f && (t < 0.08f || (t > 0.13f && t < 0.2f) || t > 0.26f);
            m_Kern.enabled = m_Hof.enabled = an;
            if (an && Time.time >= m_Neu)
            {
                m_Neu = Time.time + 0.03f;
                DuellFx.Zickzack(m_Punkte, Oben, transform.position, 1.2f, 5);
                m_Kern.positionCount = m_Punkte.Count; m_Kern.SetPositions(m_Punkte.ToArray());
                m_Hof.positionCount = m_Punkte.Count; m_Hof.SetPositions(m_Punkte.ToArray());
            }
        }
    }

    // Felssäule: schießt mit Nachfedern hoch, steht 1 s und sinkt dann zurück in den Boden.
    public class Saeulenstoss : MonoBehaviour
    {
        public float Boden, Hoehe = 2.5f;
        float m_Ab;

        void Start() { m_Ab = Time.time; Update(); }

        void Update()
        {
            var t = Time.time - m_Ab;
            float a;
            if (t < 0.14f) { var x = t / 0.14f; a = 1f + 2.4f * Mathf.Pow(x - 1f, 3f) + 1.4f * Mathf.Pow(x - 1f, 2f); }
            else if (t < 1.2f) a = 1f;
            else a = Mathf.Max(0f, 1f - (t - 1.2f) / 0.6f);
            var p = transform.position;
            transform.position = new Vector3(p.x, Boden - Hoehe * 0.5f + Hoehe * 0.48f * a, p.z);
            if (t > 1.9f) Destroy(gameObject);
        }
    }

    // Zielkreis: der innere Schein wächst bis zum Rand, dann schlägt es ein.
    public class Zielfuellen : MonoBehaviour
    {
        public Renderer Ring, InnenR;
        public Transform Innen;
        public float Radius = 0.6f, Dauer = 0.8f;
        public Color Farbe = Color.white;
        float m_Ab;

        void Start() { m_Ab = Time.time; Update(); }

        void Update()
        {
            var a = Mathf.Clamp01((Time.time - m_Ab) / Dauer);
            var puls = 0.7f + 0.3f * Mathf.Sin(Time.time * 25f);
            DuellFx.Faerben(Ring, new Color(Farbe.r, Farbe.g, Farbe.b, 0.9f * puls));
            Innen.localScale = Vector3.one * Mathf.Max(0.01f, Radius * 2.2f * a);
            DuellFx.Faerben(InnenR, new Color(Farbe.r, Farbe.g, Farbe.b, 0.55f * a));
        }
    }

    // Wächst über die Dauer auf das Dreifache und macht sein Licht heller.
    public class Anschwellen : MonoBehaviour
    {
        public float Dauer = 1f;
        float m_Ab;
        Light m_L;

        void Start() { m_Ab = Time.time; m_L = GetComponentInChildren<Light>(); }

        void Update()
        {
            var a = Mathf.Clamp01((Time.time - m_Ab) / Dauer);
            transform.localScale = Vector3.one * (0.4f + 2.6f * a * a);
            if (m_L != null) m_L.intensity = 0.5f + 4f * a;
        }
    }
}
