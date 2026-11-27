using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Effekte des Elementduells: Felsbrocken als Netz aus Code, Feuer aus den Flipbooks (Fx/, 4x4 Bilder),
    // Staub, Funken, Licht. Alles in Metern in der Welt.
    public static class DuellFx
    {
        public static Material Fels, Leuchten, Flaeche, Flamme, FlammeHell, Rauch, Glut, Punkt;
        static MaterialPropertyBlock s_Block;
        static Mesh[] s_Felsen;

        // ---------- Felsen ----------

        // Ein kantiger Felsbrocken: Ikosaeder zweimal unterteilt, mit Rauschen verbeult und flach
        // schattiert (jedes Dreieck eigene Punkte), damit er nach gebrochenem Stein aussieht.
        public static Mesh FelsNetz(int saat)
        {
            s_Felsen ??= new Mesh[6];
            var i = Mathf.Abs(saat) % s_Felsen.Length;
            if (s_Felsen[i] != null) return s_Felsen[i];

            var t = (1f + Mathf.Sqrt(5f)) / 2f;
            var punkte = new System.Collections.Generic.List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
                new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
                new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
            };
            var dreiecke = new System.Collections.Generic.List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            for (var stufe = 0; stufe < 2; stufe++)
            {
                var mitten = new System.Collections.Generic.Dictionary<long, int>();
                var neu = new System.Collections.Generic.List<int>();
                int Mitte(int a, int b)
                {
                    var schluessel = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mitten.TryGetValue(schluessel, out var m)) return m;
                    punkte.Add((punkte[a] + punkte[b]) * 0.5f);
                    mitten[schluessel] = punkte.Count - 1;
                    return punkte.Count - 1;
                }
                for (var k = 0; k < dreiecke.Count; k += 3)
                {
                    int a = dreiecke[k], b = dreiecke[k + 1], c = dreiecke[k + 2];
                    int ab = Mitte(a, b), bc = Mitte(b, c), ca = Mitte(c, a);
                    neu.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                dreiecke = neu;
            }
            var versatz = new Vector3(saat * 3.7f, saat * 1.3f, saat * 5.1f);
            for (var k = 0; k < punkte.Count; k++)
            {
                var p = punkte[k].normalized;
                var r = 1f + 0.28f * (Rauschen(p * 1.4f + versatz) - 0.5f) * 2f + 0.1f * (Rauschen(p * 3.6f + versatz) - 0.5f) * 2f;
                punkte[k] = p * 0.5f * r;
            }
            var v = new Vector3[dreiecke.Count];
            var uv = new Vector2[dreiecke.Count];
            var idx = new int[dreiecke.Count];
            for (var k = 0; k < dreiecke.Count; k++)
            {
                v[k] = punkte[dreiecke[k]];
                uv[k] = new Vector2(v[k].x + v[k].z, v[k].y + v[k].x * 0.5f);
                idx[k] = k;
            }
            var netz = new Mesh { name = "Fels " + i, vertices = v, uv = uv, triangles = idx };
            netz.RecalculateNormals();
            netz.RecalculateBounds();
            s_Felsen[i] = netz;
            return netz;
        }

        static float Rauschen(Vector3 p) =>
            (Mathf.PerlinNoise(p.x, p.y) + Mathf.PerlinNoise(p.y + 7.1f, p.z) + Mathf.PerlinNoise(p.z + 3.3f, p.x + 1.7f)) / 3f;

        public static GameObject Felsbrocken(Transform parent, Vector3 groesse, int saat, string name = "Fels")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = groesse;
            go.transform.localRotation = Quaternion.Euler(saat * 37f % 360f, saat * 71f % 360f, saat * 13f % 360f);
            go.AddComponent<MeshFilter>().sharedMesh = FelsNetz(saat);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Fels;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
            return go;
        }

        // ---------- Partikel ----------

        static ParticleSystem Neu(Transform parent, string name, bool loop, Material material, float fps = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = loop;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (material != Punkt)
            {
                var ta = ps.textureSheetAnimation;
                ta.enabled = true;
                ta.numTilesX = 4; ta.numTilesY = 4;
                if (fps > 0f)
                {
                    ta.timeMode = ParticleSystemAnimationTimeMode.FPS; ta.fps = fps;
                    ta.startFrame = new ParticleSystem.MinMaxCurve(0f, 15f);
                }
            }
            return ps;
        }

        static Gradient Verlauf(Color a, Color b, Color c)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.4f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static Gradient Blende(Color c, float spitze = 1f)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(spitze, 0.15f), new GradientAlphaKey(spitze * 0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // Eine brennende Kugel, die an parent hängt: Flammenzungen, heißer Kern, Glutfunken, Licht.
        // groesse ist der Durchmesser in m.
        public static void Feuerkugel(Transform parent, float groesse)
        {
            var ps = Neu(parent, "Flammen", true, Flamme, 26f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(groesse * 0.9f, groesse * 1.4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.15f;
            var em = ps.emission; em.rateOverTime = 55f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = groesse * 0.25f;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Verlauf(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.42f, 0.06f), new Color(0.6f, 0.1f, 0.02f));
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.8f, 1f, 0.3f));
            ps.Play();

            var kern = Neu(parent, "Kern", true, FlammeHell, 26f);
            var mk = kern.main;
            mk.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.25f);
            mk.startSpeed = 0f;
            mk.startSize = new ParticleSystem.MinMaxCurve(groesse * 0.6f, groesse * 0.9f);
            mk.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            mk.simulationSpace = ParticleSystemSimulationSpace.Local;
            var ek = kern.emission; ek.rateOverTime = 40f;
            var sk = kern.shape; sk.enabled = false;
            var ck = kern.colorOverLifetime; ck.enabled = true; ck.color = Blende(new Color(1f, 0.8f, 0.45f));
            kern.Play();

            var funken = Neu(parent, "Glut", true, Glut, 30f);
            var m2 = funken.main;
            m2.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            m2.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            m2.startSize = new ParticleSystem.MinMaxCurve(groesse * 0.08f, groesse * 0.16f);
            m2.gravityModifier = -0.1f;
            var e2 = funken.emission; e2.rateOverTime = 25f;
            var s2 = funken.shape; s2.shapeType = ParticleSystemShapeType.Sphere; s2.radius = groesse * 0.3f;
            var n2 = funken.noise; n2.enabled = true; n2.strength = 0.4f; n2.frequency = 2f;
            var c2 = funken.colorOverLifetime; c2.enabled = true; c2.color = Blende(new Color(1f, 0.7f, 0.3f));
            funken.Play();

            var licht = new GameObject("Licht").AddComponent<Light>();
            licht.transform.SetParent(parent, false);
            licht.type = LightType.Point; licht.color = new Color(1f, 0.55f, 0.2f);
            licht.range = 1.2f + groesse * 4f; licht.intensity = 1.6f; licht.shadows = LightShadows.None;
        }

        // Kurzer Funkenregen, wenn die Flamme entsteht (Schnipsen).
        public static void Entzuenden(Vector3 pos)
        {
            var go = new GameObject("Entzuenden");
            go.transform.position = pos;
            var ps = Neu(go.transform, "Funken", false, Punkt);
            var main = ps.main;
            main.duration = 0.1f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f);
            main.gravityModifier = 0.6f;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.01f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Verlauf(Color.white, new Color(1f, 0.8f, 0.4f), new Color(1f, 0.4f, 0.1f));
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.5f;
            ps.Play();
            Blitz(pos, new Color(1f, 0.7f, 0.3f), 2.5f, 1.5f);
            Object.Destroy(go, 1f);
        }

        // Einschlag von Feuer: Feuerblüte, Rauch, Glut.
        public static void FeuerEinschlag(Vector3 pos, float groesse)
        {
            var go = new GameObject("Feuereinschlag");
            go.transform.position = pos;
            var ps = Neu(go.transform, "Flammen", false, Flamme, 28f);
            var main = ps.main;
            main.duration = 0.1f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(groesse * 1.2f, groesse * 2.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.3f;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 26) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = groesse * 0.3f;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Verlauf(new Color(1f, 0.9f, 0.5f), new Color(1f, 0.4f, 0.05f), new Color(0.4f, 0.08f, 0.02f));
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.25f; lim.limit = 0.6f;
            ps.Play();
            Staubwolke(go.transform, groesse * 1.5f, new Color(0.18f, 0.16f, 0.15f), 10);
            Splitter(go.transform, groesse, Glut, new Color(1f, 0.7f, 0.3f), 30);
            Blitz(pos, new Color(1f, 0.5f, 0.15f), 4f, 2.5f);
            Object.Destroy(go, 2.5f);
        }

        // Einschlag von Fels: Staub, Steinsplitter, die zu Boden fallen.
        public static void FelsEinschlag(Vector3 pos, float groesse)
        {
            var go = new GameObject("Felseinschlag");
            go.transform.position = pos;
            Staubwolke(go.transform, groesse * 2f, new Color(0.55f, 0.48f, 0.4f), 14);
            Splitter(go.transform, groesse, Punkt, new Color(0.35f, 0.3f, 0.26f), 24);
            for (var i = 0; i < 5; i++)
            {
                var b = Felsbrocken(null, Vector3.one * groesse * Random.Range(0.25f, 0.45f), Random.Range(0, 6), "Splitter");
                b.transform.position = pos + Random.insideUnitSphere * groesse * 0.4f;
                var rb = b.AddComponent<Rigidbody>();
                rb.mass = 0.2f;
                rb.linearVelocity = Random.insideUnitSphere * 2f + Vector3.up;
                rb.angularVelocity = Random.insideUnitSphere * 8f;
                Object.Destroy(b, 2.2f);
            }
            Object.Destroy(go, 2.5f);
        }

        // Staub an einer Stelle, räumt sich selbst weg.
        public static void Staub(Vector3 pos, float groesse, Color farbe, int anzahl)
        {
            var go = new GameObject("Staub");
            go.transform.position = pos;
            Staubwolke(go.transform, groesse, farbe, anzahl);
            Object.Destroy(go, 2f);
        }

        public static void Staubwolke(Transform parent, float groesse, Color farbe, int anzahl)
        {
            var ps = Neu(parent, "Staub", false, Rauch);
            var main = ps.main;
            main.duration = 0.1f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(groesse * 0.6f, groesse * 1.1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.02f;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, anzahl) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = groesse * 0.3f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Blende(farbe, 0.55f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.3f; lim.limit = 0.3f;
            ps.Play();
        }

        static void Splitter(Transform parent, float groesse, Material m, Color farbe, int anzahl)
        {
            var ps = Neu(parent, "Splitter", false, m, 30f);
            var main = ps.main;
            main.duration = 0.1f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
            main.gravityModifier = 1f;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, anzahl) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = groesse * 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Blende(farbe);
            ps.Play();
        }

        // Ein leuchtender Riss am Boden von a nach b, als Ansage einer Erdwelle oder als Spur.
        public static GameObject Riss(Transform parent, Vector3 a, Vector3 b, Color farbe, float dauer)
        {
            var go = Flaechenteil(PrimitiveType.Cube, parent, Vector3.zero, Vector3.one, farbe);
            var d = b - a; d.y = 0f;
            go.transform.position = (a + b) * 0.5f + Vector3.up * 0.01f;
            go.transform.rotation = Quaternion.LookRotation(d.sqrMagnitude > 1e-6f ? d : Vector3.forward);
            go.transform.localScale = new Vector3(0.06f, 0.005f, d.magnitude);
            Object.Destroy(go, dauer);
            return go;
        }

        // ---------- Flächen, Licht ----------

        public static GameObject Flaechenteil(PrimitiveType typ, Transform parent, Vector3 pos, Vector3 groesse, Color farbe, Material material = null)
        {
            var go = GameObject.CreatePrimitive(typ);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = groesse;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material != null ? material : Flaeche;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Faerben(r, farbe);
            return go;
        }

        public static void Faerben(Renderer r, Color farbe)
        {
            s_Block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(s_Block);
            s_Block.SetColor("_BaseColor", farbe);
            r.SetPropertyBlock(s_Block);
        }

        public static void Blitz(Vector3 pos, Color c, float staerke, float reichweite)
        {
            var go = new GameObject("Blitz");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = reichweite; l.intensity = staerke; l.shadows = LightShadows.None;
            Object.Destroy(go, 0.25f);
        }
    }
}
