using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Die Effekte aus Partikeln: Schwanzflamme, Flammenwurf, Wasserstrahl, Kratzer und die Ansage vor
    // einem Angriff. Flamme, Rauch, Glut und Gischt sind Flipbooks mit 4x4 Bildern (Fx/). Alle Werte
    // stehen in Arena-Einheiten und werden mit S in Meter umgerechnet, weil die Partikel in der Welt
    // fliegen, nicht in der verkleinerten Arena.
    public static class KampfFx
    {
        public static Material FlammeHell, Flamme, Rauch, Glut, Gischt, Punkt, Flaeche;
        static float S => KampfRegeln.k_Massstab;
        static MaterialPropertyBlock s_Block;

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
            main.scalingMode = ParticleSystemScalingMode.Local;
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

        static ParticleSystem.MinMaxCurve M(float a, float b) => new(a * S, b * S);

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

        public static void Schwanzflamme(Transform spitze)
        {
            var ps = Neu(spitze, "Flamme", true, Flamme, 24f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            main.startSpeed = M(0.4f, 0.9f);
            main.startSize = M(0.5f, 0.75f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            var em = ps.emission; em.rateOverTime = 28f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 10f; sh.radius = 0.04f * S; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Verlauf(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.08f), new Color(0.8f, 0.15f, 0.03f));
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 0.3f));
            ps.Play();

            var funken = Neu(spitze, "Glut", true, Glut, 30f);
            var m2 = funken.main;
            m2.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            m2.startSpeed = M(0.6f, 1.6f);
            m2.startSize = M(0.04f, 0.09f);
            m2.gravityModifier = -0.15f * S;
            var e2 = funken.emission; e2.rateOverTime = 7f;
            var s2 = funken.shape; s2.shapeType = ParticleSystemShapeType.Cone; s2.angle = 30f; s2.radius = 0.06f * S; s2.rotation = new Vector3(-90f, 0f, 0f);
            var n2 = funken.noise; n2.enabled = true; n2.strength = 0.6f * S; n2.frequency = 1.5f;
            var c2 = funken.colorOverLifetime; c2.enabled = true; c2.color = Blende(new Color(1f, 0.7f, 0.3f));
            funken.Play();

            var licht = new GameObject("Glimmen").AddComponent<Light>();
            licht.transform.SetParent(spitze, false);
            licht.type = LightType.Point; licht.color = new Color(1f, 0.6f, 0.2f); licht.range = 3f * S; licht.intensity = 1.2f;
            licht.shadows = LightShadows.None;
        }

        public static void Flammenwurf(Transform maul, float reichweite)
        {
            var ps = Neu(maul, "Flammenwurf", false, Flamme, 28f);
            var main = ps.main;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.65f);
            main.startSpeed = M(reichweite * 1.3f, reichweite * 1.7f);
            main.startSize = M(0.35f, 0.6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission; em.rateOverTime = 120f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.08f * S;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Verlauf(new Color(1f, 0.9f, 0.45f), new Color(1f, 0.42f, 0.05f), new Color(0.55f, 0.08f, 0.02f));
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 3.2f));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.15f; lim.limit = reichweite * S;
            ps.Play();

            // heißer Kern nahe am Maul
            var kern = Neu(maul, "Kern", false, FlammeHell, 28f);
            var mk = kern.main;
            mk.duration = 0.6f; mk.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.3f);
            mk.startSpeed = M(reichweite * 1.2f, reichweite * 1.5f);
            mk.startSize = M(0.3f, 0.5f);
            var ek = kern.emission; ek.rateOverTime = 80f;
            var sk = kern.shape; sk.shapeType = ParticleSystemShapeType.Cone; sk.angle = 6f; sk.radius = 0.05f * S;
            var ck = kern.colorOverLifetime; ck.enabled = true; ck.color = Blende(new Color(1f, 0.8f, 0.4f));
            kern.Play();

            var rauch = Neu(maul, "Rauch", false, Rauch);
            var m2 = rauch.main;
            m2.duration = 0.6f; m2.startDelay = 0.1f;
            m2.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            m2.startSpeed = M(reichweite * 0.8f, reichweite * 1.1f);
            m2.startSize = M(0.6f, 1f);
            m2.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m2.gravityModifier = -0.1f * S;
            var e2 = rauch.emission; e2.rateOverTime = 40f;
            var s2 = rauch.shape; s2.shapeType = ParticleSystemShapeType.Cone; s2.angle = 16f; s2.radius = 0.1f * S;
            var c2 = rauch.colorOverLifetime; c2.enabled = true; c2.color = Blende(new Color(0.2f, 0.18f, 0.17f), 0.5f);
            var z2 = rauch.sizeOverLifetime; z2.enabled = true; z2.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.5f));
            var l2 = rauch.limitVelocityOverLifetime; l2.enabled = true; l2.dampen = 0.2f; l2.limit = reichweite * 0.6f * S;
            rauch.Play();

            var funken = Neu(maul, "Glut", false, Glut, 30f);
            var m3 = funken.main;
            m3.duration = 0.6f; m3.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
            m3.startSpeed = M(reichweite, reichweite * 1.8f);
            m3.startSize = M(0.06f, 0.12f);
            m3.gravityModifier = 0.3f * S;
            var e3 = funken.emission; e3.rateOverTime = 60f;
            var s3 = funken.shape; s3.shapeType = ParticleSystemShapeType.Cone; s3.angle = 20f; s3.radius = 0.08f * S;
            var c3 = funken.colorOverLifetime; c3.enabled = true; c3.color = Blende(new Color(1f, 0.75f, 0.35f));
            var r3 = funken.GetComponent<ParticleSystemRenderer>(); r3.renderMode = ParticleSystemRenderMode.Stretch; r3.velocityScale = 0.04f; r3.lengthScale = 1.5f;
            funken.Play();

            Blitz(maul.position, new Color(1f, 0.5f, 0.1f), 2.5f);
            foreach (var p in new[] { ps, kern, rauch, funken }) Object.Destroy(p.gameObject, 2.5f);
        }

        public static void Wasserstrahl(Transform maul, float reichweite)
        {
            var ps = Neu(maul, "Wasserstrahl", false, Gischt);
            var main = ps.main;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.6f);
            main.startSpeed = M(reichweite * 1.8f, reichweite * 2.1f);
            main.startSize = M(0.25f, 0.5f);
            main.gravityModifier = 0.6f * S;
            var em = ps.emission; em.rateOverTime = 220f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.08f * S;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Verlauf(new Color(0.9f, 1f, 1f), new Color(0.45f, 0.8f, 1f), new Color(0.2f, 0.45f, 0.95f));
            var ta = ps.textureSheetAnimation; ta.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.5f));
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 1.2f;
            ps.Play();

            var gischt = Neu(maul, "Gischt", false, Gischt);
            gischt.transform.localPosition = new Vector3(0f, 0f, reichweite * 0.85f * S) / Mathf.Max(maul.lossyScale.z, 1e-4f);
            var m2 = gischt.main;
            m2.duration = 0.6f; m2.startDelay = 0.15f;
            m2.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            m2.startSpeed = M(1.5f, 3.5f);
            m2.startSize = M(0.5f, 1f);
            m2.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m2.gravityModifier = 0.8f * S;
            var e2 = gischt.emission; e2.rateOverTime = 50f;
            var s2 = gischt.shape; s2.shapeType = ParticleSystemShapeType.Hemisphere; s2.radius = 0.3f * S; s2.rotation = new Vector3(-90f, 0f, 0f);
            var c2 = gischt.colorOverLifetime; c2.enabled = true; c2.color = Blende(new Color(0.85f, 0.95f, 1f), 0.9f);
            gischt.Play();

            Blitz(maul.position, new Color(0.3f, 0.7f, 1f), 3f);
            Object.Destroy(ps.gameObject, 2.5f);
            Object.Destroy(gischt.gameObject, 2.5f);
        }

        public static void Kratzer(Transform koerper)
        {
            var ps = Neu(koerper, "Kratzer", false, Punkt);
            ps.transform.localPosition = new Vector3(0f, 1.2f, 1.3f);
            var main = ps.main;
            main.duration = 0.15f; main.startLifetime = 0.25f; main.startSpeed = 6f * S; main.startSize = 0.25f * S;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.3f * S; sh.arc = 120f; sh.rotation = new Vector3(0f, 0f, 30f);
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Verlauf(Color.white, new Color(1f, 1f, 0.8f), new Color(1f, 1f, 1f, 0f));
            ps.Play();
            Object.Destroy(ps.gameObject, 1f);
        }

        // Leuchtender Ring am Boden und ein Streifen in Angriffsrichtung, damit der Gegner ausweichen kann.
        public static GameObject Ansage(Transform koerper, Angriff a)
        {
            var c = a.Typ == Element.Feuer ? new Color(1f, 0.5f, 0.1f, 0.6f) : a.Typ == Element.Wasser ? new Color(0.3f, 0.7f, 1f, 0.6f) : new Color(1f, 1f, 1f, 0.5f);
            var root = new GameObject("Ansage");
            root.transform.SetParent(koerper, false);
            Flaechenteil(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(2.2f, 0.01f, 2.2f), c);
            if (a.Reichweite > 3f)
                Flaechenteil(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.03f, a.Reichweite / 2f), new Vector3(0.15f, 0.02f, a.Reichweite), c);
            return root;
        }

        // Ein Grundkörper mit der durchscheinenden Flächenfarbe, ohne Collider und Schatten.
        public static GameObject Flaechenteil(PrimitiveType typ, Transform parent, Vector3 pos, Vector3 groesse, Color farbe)
        {
            var go = GameObject.CreatePrimitive(typ);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = groesse;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Flaeche;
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

        static void Blitz(Vector3 pos, Color c, float staerke)
        {
            var go = new GameObject("Blitz");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = 6f * S; l.intensity = staerke; l.shadows = LightShadows.None;
            Object.Destroy(go, 0.4f);
        }
    }
}
