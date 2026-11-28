using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Die Effekte im Anime-Stil: Kräfte laden sich sichtbar auf, haben einen weiß glühenden Kern mit
    // farbigem Lichthof, lassen Druckwellen-Ringe los, und Treffer explodieren mit Blitz, Funken,
    // Ring am Boden und Rauch. Dazu Krallenspuren, Staub beim Laufen und Klänge. Flamme, Rauch, Glut und
    // Gischt sind Flipbooks (Fx/, eigenes Skript), Lichthof, Funke und Licht sind aus dem Kenney Particle
    // Pack (CC0). Alle Werte stehen in Arena-Einheiten und werden mit S in Meter umgerechnet, weil die
    // Partikel in der Welt fliegen. S setzt das Spiel je nach Modus (Zimmer klein, Stadion groß).
    public static class KampfFx
    {
        public static Material FlammeHell, Flamme, Rauch, Glut, Gischt, Punkt, Flaeche;
        public static Material Lichthof, LichthofFlaeche, Funke, Ring, Klaue;
        public static float S = KampfRegeln.k_Massstab;
        static MaterialPropertyBlock s_Block;

        public static readonly Color FeuerFarbe = new(1f, 0.45f, 0.08f);
        public static readonly Color WasserFarbe = new(0.2f, 0.65f, 1f);
        public static readonly Color ElektroFarbe = new(0.45f, 0.95f, 1f);

        public static Color Farbe(Element e) => e switch
        {
            Element.Feuer => FeuerFarbe,
            Element.Wasser => WasserFarbe,
            Element.Elektro => ElektroFarbe,
            _ => new Color(1f, 0.95f, 0.8f),
        };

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
            var flipbook = material == Flamme || material == FlammeHell || material == Rauch || material == Glut || material == Gischt;
            if (flipbook)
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
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(spitze, 0.12f), new GradientAlphaKey(spitze * 0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // ---------- Schwanzflamme ----------

        public static void Schwanzflamme(Transform spitze)
        {
            var ps = Neu(spitze, "Flamme", true, Flamme, 24f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            main.startSpeed = M(0.4f, 0.9f);
            main.startSize = M(0.55f, 0.85f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            var em = ps.emission; em.rateOverTime = 32f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 10f; sh.radius = 0.04f * S; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Verlauf(new Color(1f, 0.9f, 0.5f), new Color(1f, 0.5f, 0.1f), new Color(0.85f, 0.15f, 0.03f));
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 0.3f));
            ps.Play();

            // leuchtender Lichthof um die Flamme
            var hof = Neu(spitze, "Lichthof", true, Lichthof);
            var mh = hof.main; mh.startLifetime = 0.3f; mh.startSpeed = 0f; mh.startSize = M(1.0f, 1.3f);
            mh.simulationSpace = ParticleSystemSimulationSpace.Local;
            var eh = hof.emission; eh.rateOverTime = 14f;
            var ch = hof.colorOverLifetime; ch.enabled = true; ch.color = Blende(new Color(1f, 0.5f, 0.12f), 0.6f);
            hof.Play();

            var funken = Neu(spitze, "Glut", true, Funke);
            var m2 = funken.main;
            m2.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            m2.startSpeed = M(0.6f, 1.8f);
            m2.startSize = M(0.06f, 0.12f);
            m2.gravityModifier = -0.15f * S;
            var e2 = funken.emission; e2.rateOverTime = 10f;
            var s2 = funken.shape; s2.shapeType = ParticleSystemShapeType.Cone; s2.angle = 30f; s2.radius = 0.06f * S; s2.rotation = new Vector3(-90f, 0f, 0f);
            var n2 = funken.noise; n2.enabled = true; n2.strength = 0.6f * S; n2.frequency = 1.5f;
            var c2 = funken.colorOverLifetime; c2.enabled = true; c2.color = Blende(new Color(1f, 0.75f, 0.3f));
            funken.Play();

            var licht = new GameObject("Glimmen").AddComponent<Light>();
            licht.transform.SetParent(spitze, false);
            licht.type = LightType.Point; licht.color = new Color(1f, 0.6f, 0.2f); licht.range = 3f * S; licht.intensity = 1.5f;
            licht.shadows = LightShadows.None;
        }

        // ---------- Aufladen vor dem Angriff ----------

        // Energie sammelt sich am Maul: eine wachsende, pulsierende Kugel, Funken strömen hinein, ein
        // Licht wird heller. Dauer = Ansagezeit des Angriffs. Der Aufrufer zerstört das Objekt.
        public static GameObject Aufladen(Transform maul, Element typ, float dauer)
        {
            var farbe = Farbe(typ);
            var root = new GameObject("Aufladen");
            root.transform.SetParent(maul, false);

            var kugel = Neu(root.transform, "Kugel", true, Lichthof);
            var mk = kugel.main; mk.startLifetime = 0.15f; mk.startSpeed = 0f;
            mk.simulationSpace = ParticleSystemSimulationSpace.Local;
            mk.startSize = M(0.5f, 0.7f);
            var ek = kugel.emission; ek.rateOverTime = 40f;
            var ck = kugel.colorOverLifetime; ck.enabled = true; ck.color = Blende(Color.Lerp(farbe, Color.white, 0.45f), 0.9f);
            kugel.Play();

            var sog = Neu(root.transform, "Sog", true, Funke);
            var ms = sog.main; ms.startLifetime = 0.3f; ms.startSpeed = M(-3.5f, -2.5f); ms.startSize = M(0.05f, 0.1f);
            ms.simulationSpace = ParticleSystemSimulationSpace.Local;
            var es = sog.emission; es.rateOverTime = 70f;
            var ss = sog.shape; ss.shapeType = ParticleSystemShapeType.Sphere; ss.radius = 1.0f * S;
            var cs = sog.colorOverLifetime; cs.enabled = true; cs.color = Blende(farbe);
            var rs = sog.GetComponent<ParticleSystemRenderer>(); rs.renderMode = ParticleSystemRenderMode.Stretch; rs.velocityScale = 0.05f; rs.lengthScale = 1f;
            sog.Play();

            var licht = new GameObject("Licht").AddComponent<Light>();
            licht.transform.SetParent(root.transform, false);
            licht.type = LightType.Point; licht.color = farbe; licht.range = 4f * S; licht.intensity = 0f; licht.shadows = LightShadows.None;
            root.AddComponent<Anschwellen>().Starten(licht, kugel.transform, 3f, dauer);
            KampfKlang.Spiele("Aufladen", maul.position, 0.6f);
            return root;
        }

        // ---------- Flammenwurf ----------

        public static void Flammenwurf(Transform maul, float reichweite)
        {
            var ps = Neu(maul, "Flammenwurf", false, Flamme, 28f);
            var main = ps.main;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.65f);
            main.startSpeed = M(reichweite * 1.4f, reichweite * 1.8f);
            main.startSize = M(0.45f, 0.75f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission; em.rateOverTime = 140f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.08f * S;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Verlauf(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.45f, 0.05f), new Color(0.6f, 0.08f, 0.02f));
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 3.4f));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.15f; lim.limit = reichweite * S;
            ps.Play();

            // weiß glühender Kern
            var kern = Neu(maul, "Kern", false, FlammeHell, 28f);
            var mk = kern.main;
            mk.duration = 0.6f; mk.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.35f);
            mk.startSpeed = M(reichweite * 1.3f, reichweite * 1.6f);
            mk.startSize = M(0.35f, 0.6f);
            var ek = kern.emission; ek.rateOverTime = 110f;
            var sk = kern.shape; sk.shapeType = ParticleSystemShapeType.Cone; sk.angle = 5f; sk.radius = 0.04f * S;
            var ck = kern.colorOverLifetime; ck.enabled = true; ck.color = Blende(new Color(1f, 0.9f, 0.6f));
            kern.Play();

            // farbiger Lichthof entlang des Strahls
            var hof = Neu(maul, "Lichthof", false, Lichthof);
            var mh = hof.main; mh.duration = 0.6f; mh.startLifetime = 0.35f; mh.startSpeed = M(reichweite * 1.2f, reichweite * 1.5f); mh.startSize = M(1.4f, 2.2f);
            var eh = hof.emission; eh.rateOverTime = 30f;
            var shh = hof.shape; shh.shapeType = ParticleSystemShapeType.Cone; shh.angle = 8f; shh.radius = 0.05f * S;
            var chh = hof.colorOverLifetime; chh.enabled = true; chh.color = Blende(FeuerFarbe, 0.55f);
            hof.Play();

            var rauch = Neu(maul, "Rauch", false, Rauch);
            var m2 = rauch.main;
            m2.duration = 0.6f; m2.startDelay = 0.1f;
            m2.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            m2.startSpeed = M(reichweite * 0.8f, reichweite * 1.1f);
            m2.startSize = M(0.6f, 1f);
            m2.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m2.gravityModifier = -0.1f * S;
            var e2 = rauch.emission; e2.rateOverTime = 30f;
            var s2 = rauch.shape; s2.shapeType = ParticleSystemShapeType.Cone; s2.angle = 16f; s2.radius = 0.1f * S;
            var c2 = rauch.colorOverLifetime; c2.enabled = true; c2.color = Blende(new Color(0.2f, 0.18f, 0.17f), 0.45f);
            var z2 = rauch.sizeOverLifetime; z2.enabled = true; z2.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.5f));
            var l2 = rauch.limitVelocityOverLifetime; l2.enabled = true; l2.dampen = 0.2f; l2.limit = reichweite * 0.6f * S;
            rauch.Play();

            var funken = Neu(maul, "Glut", false, Funke);
            var m3 = funken.main;
            m3.duration = 0.6f; m3.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
            m3.startSpeed = M(reichweite, reichweite * 2f);
            m3.startSize = M(0.07f, 0.14f);
            m3.gravityModifier = 0.3f * S;
            var e3 = funken.emission; e3.rateOverTime = 80f;
            var s3 = funken.shape; s3.shapeType = ParticleSystemShapeType.Cone; s3.angle = 22f; s3.radius = 0.08f * S;
            var c3 = funken.colorOverLifetime; c3.enabled = true; c3.color = Blende(new Color(1f, 0.8f, 0.35f));
            var r3 = funken.GetComponent<ParticleSystemRenderer>(); r3.renderMode = ParticleSystemRenderMode.Stretch; r3.velocityScale = 0.04f; r3.lengthScale = 1.5f;
            funken.Play();

            Druckwelle(maul.position, maul.forward, FeuerFarbe, 1.6f);
            Blitz(maul.position, FeuerFarbe, 4f, 6f);
            KampfKlang.Spiele("Feuer", maul.position, 0.9f);
            foreach (var p in new[] { ps, kern, hof, rauch, funken }) Object.Destroy(p.gameObject, 2.5f);
        }

        // ---------- Wasserstrahl ----------

        public static void Wasserstrahl(Transform maul, float reichweite)
        {
            var ps = Neu(maul, "Wasserstrahl", false, Gischt);
            var main = ps.main;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.6f);
            main.startSpeed = M(reichweite * 1.8f, reichweite * 2.1f);
            main.startSize = M(0.3f, 0.55f);
            main.gravityModifier = 0.5f * S;
            var em = ps.emission; em.rateOverTime = 220f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.08f * S;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Verlauf(new Color(0.9f, 1f, 1f), new Color(0.45f, 0.8f, 1f), new Color(0.2f, 0.45f, 0.95f));
            var ta = ps.textureSheetAnimation; ta.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.5f));
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 1.2f;
            ps.Play();

            // leuchtender Kern des Strahls
            var kern = Neu(maul, "Kern", false, Lichthof);
            var mk = kern.main; mk.duration = 0.6f; mk.startLifetime = 0.35f; mk.startSpeed = M(reichweite * 1.9f, reichweite * 2.1f); mk.startSize = M(0.5f, 0.8f);
            var ek = kern.emission; ek.rateOverTime = 90f;
            var skk = kern.shape; skk.shapeType = ParticleSystemShapeType.Cone; skk.angle = 2f; skk.radius = 0.03f * S;
            var ck = kern.colorOverLifetime; ck.enabled = true; ck.color = Blende(new Color(0.55f, 0.9f, 1f), 0.8f);
            var rk = kern.GetComponent<ParticleSystemRenderer>(); rk.renderMode = ParticleSystemRenderMode.Stretch; rk.velocityScale = 0.04f; rk.lengthScale = 1f;
            kern.Play();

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

            Druckwelle(maul.position, maul.forward, WasserFarbe, 1.3f);
            Blitz(maul.position, WasserFarbe, 4f, 6f);
            KampfKlang.Spiele("Wasser", maul.position, 0.9f);
            foreach (var p in new[] { ps, kern, gischt }) Object.Destroy(p.gameObject, 2.5f);
        }

        // ---------- Treffer und Nahkampf ----------

        // Einschlag am Ziel: heller Blitz, Funken in alle Richtungen, Ring am Boden, Rauch oder Dampf.
        public static void Einschlag(Vector3 pos, Vector3 boden, Element typ, bool stark)
        {
            var farbe = Farbe(typ);
            var groesse = stark ? 1.5f : 1f;
            Aufblitzen.Starten(pos, LichthofFlaeche, Color.Lerp(farbe, Color.white, 0.5f), 1.2f * S * groesse, 3.2f * S * groesse, 0.22f, true);
            Aufblitzen.Starten(boden + Vector3.up * 0.01f, Ring, farbe, 0.5f * S, 4.5f * S * groesse, 0.4f, false);

            var go = new GameObject("Einschlag");
            go.transform.position = pos;
            var funken = Neu(go.transform, "Funken", false, Funke);
            var mf = funken.main; mf.duration = 0.1f; mf.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            mf.startSpeed = M(3f, 8f * groesse); mf.startSize = M(0.06f, 0.14f); mf.gravityModifier = 0.6f * S;
            var ef = funken.emission; ef.rateOverTime = 0f; ef.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(stark ? 60 : 35)) });
            var sf = funken.shape; sf.shapeType = ParticleSystemShapeType.Sphere; sf.radius = 0.2f * S;
            var cf = funken.colorOverLifetime; cf.enabled = true; cf.color = Blende(Color.Lerp(farbe, Color.white, 0.3f));
            var rf = funken.GetComponent<ParticleSystemRenderer>(); rf.renderMode = ParticleSystemRenderMode.Stretch; rf.velocityScale = 0.05f; rf.lengthScale = 1.2f;
            funken.Play();

            var dampf = Neu(go.transform, "Dampf", false, typ == Element.Wasser ? Gischt : Rauch);
            var md = dampf.main; md.duration = 0.1f; md.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            md.startSpeed = M(0.8f, 2f); md.startSize = M(0.8f, 1.4f); md.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var ed = dampf.emission; ed.rateOverTime = 0f; ed.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });
            var sd = dampf.shape; sd.shapeType = ParticleSystemShapeType.Sphere; sd.radius = 0.3f * S;
            var cd = dampf.colorOverLifetime; cd.enabled = true;
            cd.color = Blende(typ == Element.Wasser ? new Color(0.8f, 0.92f, 1f) : new Color(0.3f, 0.26f, 0.24f), 0.55f);
            var zd = dampf.sizeOverLifetime; zd.enabled = true; zd.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
            dampf.Play();

            Blitz(pos, farbe, stark ? 7f : 4.5f, 7f);
            KampfKlang.Spiele("Treffer", pos, stark ? 1f : 0.8f);
            Object.Destroy(go, 2f);
        }

        // Drei leuchtende Krallenspuren vor dem Angreifer, schräg von oben nach unten
        public static void Krallen(Transform koerper)
        {
            var mitte = koerper.TransformPoint(new Vector3(0f, 1.1f, 1.4f));
            for (var i = 0; i < 3; i++)
            {
                var pos = mitte + koerper.right * ((i - 1) * 0.35f * S);
                var spur = Aufblitzen.Starten(pos, Klaue, new Color(1f, 0.95f, 0.75f), 0.4f * S, 1.6f * S, 0.25f, false, 2.8f);
                spur.transform.rotation = Quaternion.LookRotation(-koerper.forward, Quaternion.AngleAxis(25f, koerper.forward) * Vector3.up);
            }
            KampfKlang.Spiele("Kratzer", mitte, 0.9f);
        }

        // Kleine Staubwolke am Boden (Laufen, Ausweichen, Landung)
        public static void Staub(Vector3 pos, float menge = 1f)
        {
            var go = new GameObject("Staub");
            go.transform.position = pos;
            var ps = Neu(go.transform, "Staub", false, Rauch);
            var m = ps.main; m.duration = 0.1f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            m.startSpeed = M(0.4f, 1.2f); m.startSize = M(0.4f * menge, 0.8f * menge); m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var e = ps.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(2, 6 * menge)) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.3f * S; sh.rotation = new Vector3(-90f, 0f, 0f);
            var c = ps.colorOverLifetime; c.enabled = true; c.color = Blende(new Color(0.6f, 0.5f, 0.38f), 0.45f);
            ps.Play();
            Object.Destroy(go, 1.2f);
        }

        // Flacher Ring, der sich vom Maul aus nach vorn ausbreitet
        static void Druckwelle(Vector3 pos, Vector3 richtung, Color farbe, float groesse)
        {
            var ring = Aufblitzen.Starten(pos + richtung * 0.3f * S, Ring, Color.Lerp(farbe, Color.white, 0.3f), 0.3f * S, groesse * S, 0.3f, false);
            ring.transform.rotation = Quaternion.LookRotation(-richtung);
        }


        // ---------- Elektro ----------

        // Funkenstrahl: ein zuckender, weiß-türkiser Strahl aus schnellen, gestreckten Funken, dazu
        // ein Lichthof und kleine Entladungen am Rand.
        public static void Funkenstrahl(Transform maul, float reichweite)
        {
            var ps = Neu(maul, "Funkenstrahl", false, Funke);
            var m = ps.main; m.duration = 0.45f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
            m.startSpeed = M(reichweite * 3f, reichweite * 3.8f); m.startSize = M(0.12f, 0.24f);
            var e = ps.emission; e.rateOverTime = 260f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 3f; sh.radius = 0.05f * S;
            var c = ps.colorOverLifetime; c.enabled = true; c.color = Verlauf(Color.white, ElektroFarbe, new Color(0.3f, 0.4f, 1f));
            var no = ps.noise; no.enabled = true; no.strength = 1.6f * S; no.frequency = 3f; no.scrollSpeed = 4f;
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 2f;
            ps.Play();

            var hof = Neu(maul, "Lichthof", false, Lichthof);
            var mh = hof.main; mh.duration = 0.45f; mh.startLifetime = 0.25f; mh.startSpeed = M(reichweite * 2.4f, reichweite * 3f); mh.startSize = M(1.2f, 1.8f);
            var eh = hof.emission; eh.rateOverTime = 40f;
            var shh = hof.shape; shh.shapeType = ParticleSystemShapeType.Cone; shh.angle = 3f; shh.radius = 0.04f * S;
            var ch = hof.colorOverLifetime; ch.enabled = true; ch.color = Blende(ElektroFarbe, 0.6f);
            hof.Play();

            var rand = Neu(maul, "Entladung", false, Funke);
            var mr = rand.main; mr.duration = 0.45f; mr.startLifetime = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            mr.startSpeed = M(reichweite, reichweite * 2f); mr.startSize = M(0.05f, 0.1f);
            var er = rand.emission; er.rateOverTime = 120f;
            var sr = rand.shape; sr.shapeType = ParticleSystemShapeType.Cone; sr.angle = 25f; sr.radius = 0.1f * S;
            var cr = rand.colorOverLifetime; cr.enabled = true; cr.color = Blende(Color.white);
            var rr = rand.GetComponent<ParticleSystemRenderer>(); rr.renderMode = ParticleSystemRenderMode.Stretch; rr.velocityScale = 0.08f; rr.lengthScale = 1f;
            rand.Play();

            Druckwelle(maul.position, maul.forward, ElektroFarbe, 1.4f);
            Blitz(maul.position, ElektroFarbe, 6f, 7f);
            KampfKlang.Spiele("Feuer", maul.position, 0.5f);
            foreach (var p in new[] { ps, hof, rand }) Object.Destroy(p.gameObject, 1.5f);
        }

        // Leuchtende Spur zwischen zwei Punkten (Blitzsprung): Funken entlang der Strecke.
        public static void Funkenspur(Vector3 von, Vector3 bis)
        {
            var go = new GameObject("Funkenspur");
            go.transform.position = (von + bis) / 2f;
            var weg = bis - von;
            if (weg.sqrMagnitude > 1e-6f) go.transform.rotation = Quaternion.LookRotation(weg);
            var ps = Neu(go.transform, "Spur", false, Funke);
            var m = ps.main; m.duration = 0.1f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            m.startSpeed = M(0.5f, 2.5f); m.startSize = M(0.06f, 0.16f);
            var e = ps.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 50) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.3f * S, 0.4f * S, Mathf.Max(weg.magnitude, 0.01f));
            var c = ps.colorOverLifetime; c.enabled = true; c.color = Blende(ElektroFarbe);
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.5f;
            ps.Play();
            Blitz(go.transform.position, ElektroFarbe, 5f, 6f);
            Object.Destroy(go, 1f);
        }

        // Pulsierender Ring am Boden, wo gleich der Donnerkeil einschlägt. Der Aufrufer zerstört ihn.
        public static GameObject DonnerMarke(Transform arena, Vector3 lokal)
        {
            var root = new GameObject("Donnermarke");
            root.transform.SetParent(arena, false);
            root.transform.localPosition = lokal;
            var c = ElektroFarbe; c.a = 0.55f;
            Flaechenteil(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.03f, 0f), new Vector3(2.8f, 0.01f, 2.8f), c);
            root.AddComponent<Pulsieren>();
            return root;
        }

        // Donnerkeil: ein Blitz fährt von oben in den Boden. Gestreckte Funken stürzen senkrecht herab,
        // greller Lichthof, Ring und Funkenregen am Einschlag.
        public static void Donnerkeil(Vector3 boden)
        {
            var go = new GameObject("Donnerkeil");
            go.transform.position = boden + Vector3.up * (9f * S);
            go.transform.rotation = Quaternion.LookRotation(Vector3.down);
            var ps = Neu(go.transform, "Blitz", false, Funke);
            var m = ps.main; m.duration = 0.25f; m.startLifetime = 0.12f;
            m.startSpeed = M(70f, 80f); m.startSize = M(0.35f, 0.6f);
            var e = ps.emission; e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, 30), new ParticleSystem.Burst(0.08f, 30), new ParticleSystem.Burst(0.16f, 20) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 2f; sh.radius = 0.15f * S;
            var c = ps.colorOverLifetime; c.enabled = true; c.color = Verlauf(Color.white, ElektroFarbe, new Color(0.5f, 0.5f, 1f));
            var no = ps.noise; no.enabled = true; no.strength = 3f * S; no.frequency = 5f;
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.02f; r.lengthScale = 6f;
            ps.Play();
            Aufblitzen.Starten(boden + Vector3.up * (4f * S), LichthofFlaeche, Color.Lerp(ElektroFarbe, Color.white, 0.6f), 3f * S, 9f * S, 0.3f, true);
            Einschlag(boden + Vector3.up * (0.5f * S), boden, Element.Elektro, true);
            Blitz(boden + Vector3.up * (3f * S), Color.white, 12f, 14f);
            Object.Destroy(go, 1f);
        }

        // Knisternde Funken an der Schwanzspitze des Frettchens, immer an
        public static void Schwanzfunken(Transform spitze)
        {
            var ps = Neu(spitze, "Schwanzfunken", true, Funke);
            var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            m.startSpeed = M(0.5f, 2f); m.startSize = M(0.04f, 0.09f);
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission; e.rateOverTime = 35f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.12f * S;
            var c = ps.colorOverLifetime; c.enabled = true; c.color = Blende(ElektroFarbe);
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.08f; r.lengthScale = 1f;
            ps.Play();
            var hof = Neu(spitze, "Glimmen", true, Lichthof);
            var mh = hof.main; mh.startLifetime = 0.2f; mh.startSpeed = 0f; mh.startSize = M(0.45f, 0.65f);
            mh.simulationSpace = ParticleSystemSimulationSpace.Local;
            var eh = hof.emission; eh.rateOverTime = 20f;
            var chh = hof.colorOverLifetime; chh.enabled = true; chh.color = Blende(ElektroFarbe, 0.7f);
            hof.Play();
        }

        // Packen: Ring und Staub, wo der Griff sitzt
        public static void Packen(Vector3 pos)
        {
            Aufblitzen.Starten(pos, LichthofFlaeche, new Color(1f, 0.95f, 0.8f), 0.8f * S, 2.5f * S, 0.2f, true);
            Staub(pos, 1.2f);
            KampfKlang.Spiele("Kratzer", pos, 0.7f);
        }

        // Harte Landung nach dem Wurf: Staubwolke, Ring, Bodenblitz
        public static void Landung(Vector3 boden)
        {
            Staub(boden, 2.6f);
            Aufblitzen.Starten(boden + Vector3.up * 0.01f, Ring, new Color(1f, 0.9f, 0.7f), 0.6f * S, 6f * S, 0.45f, false);
            Einschlag(boden + Vector3.up * (0.4f * S), boden, Element.Normal, true);
        }

        // ---------- Umgebung je Element ----------

        // Dauerhafte Teilchen rund um die Arena, die das Element der Kulisse zeigen: aufsteigende Glut
        // (Feuer), treibende Gischt (Wasser), knisternde Funken (Elektro). radius in Arena-Einheiten.
        public static GameObject Umgebung(Transform arena, Element e, float radius, float hoehe, float menge = 1f)
        {
            var go = new GameObject("Umgebung " + e);
            go.transform.SetParent(arena, false);
            var mat = e == Element.Feuer ? Glut : e == Element.Wasser ? Gischt : Funke;
            var ps = Neu(go.transform, "Teilchen", true, mat);
            var m = ps.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 400;
            var em = ps.emission;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Donut; sh.radius = radius * S; sh.donutRadius = radius * 0.25f * S;
            sh.rotation = new Vector3(90f, 0f, 0f);
            var c = ps.colorOverLifetime; c.enabled = true;
            if (e == Element.Feuer)
            {
                m.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f); m.startSpeed = M(0.2f, 0.6f); m.startSize = M(0.08f, 0.2f);
                m.gravityModifier = -0.05f * S; em.rateOverTime = 40f * menge;
                c.color = Blende(new Color(1f, 0.55f, 0.15f));
                var no = ps.noise; no.enabled = true; no.strength = 0.6f * S; no.frequency = 0.5f;
            }
            else if (e == Element.Wasser)
            {
                m.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f); m.startSpeed = M(0.1f, 0.4f); m.startSize = M(0.8f, 1.6f);
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f); em.rateOverTime = 14f * menge;
                c.color = Blende(new Color(0.8f, 0.92f, 1f), 0.35f);
            }
            else
            {
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f); m.startSpeed = M(1f, 3f); m.startSize = M(0.04f, 0.1f);
                em.rateOverTime = 50f * menge;
                c.color = Blende(ElektroFarbe);
                var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1f;
            }
            go.transform.localPosition = Vector3.up * hoehe;
            ps.Play();
            return go;
        }

        // ---------- Ansage am Boden ----------

        public static GameObject Ansage(Transform koerper, Angriff a)
        {
            var c = Farbe(a.Typ); c.a = a.Typ == Element.Normal ? 0.5f : 0.6f;
            var root = new GameObject("Ansage");
            root.transform.SetParent(koerper, false);
            Flaechenteil(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(2.2f, 0.01f, 2.2f), c);
            if (a.Reichweite > 3f)
                Flaechenteil(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.03f, a.Reichweite / 2f), new Vector3(0.15f, 0.02f, a.Reichweite), c);
            root.AddComponent<Pulsieren>();
            return root;
        }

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

        static void Blitz(Vector3 pos, Color c, float staerke, float reichweite)
        {
            var go = new GameObject("Blitz");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = reichweite * S; l.intensity = staerke; l.shadows = LightShadows.None;
            go.AddComponent<Abklingen>();
        }
    }

    // Ein kurzes Aufleuchten: Fläche wächst von einer Größe zur anderen und blendet aus. Zur Kamera
    // gedreht (Lichthöfe) oder flach in fester Lage (Ringe, Krallenspuren).
    public class Aufblitzen : MonoBehaviour
    {
        Renderer m_R; Color m_Farbe; float m_Von, m_Bis, m_Dauer, m_Start, m_Streck = 1f;
        static MaterialPropertyBlock s_Block;

        public static GameObject Starten(Vector3 pos, Material mat, Color farbe, float von, float bis, float dauer, bool zurKamera, float streckung = 1f)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Aufblitzen";
            q.transform.position = pos;
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (zurKamera) q.AddComponent<ZurKamera>();
            var a = q.AddComponent<Aufblitzen>();
            a.m_R = r; a.m_Farbe = farbe; a.m_Von = von; a.m_Bis = bis; a.m_Dauer = dauer; a.m_Start = Time.time; a.m_Streck = streckung;
            a.Update();
            return q;
        }

        void Update()
        {
            var t = Mathf.Clamp01((Time.time - m_Start) / m_Dauer);
            var g = Mathf.Lerp(m_Von, m_Bis, 1f - (1f - t) * (1f - t));
            transform.localScale = new Vector3(g * m_Streck, g, g);
            s_Block ??= new MaterialPropertyBlock();
            var c = m_Farbe; c.a = 1f - t * t;
            s_Block.SetColor("_BaseColor", c);
            m_R.SetPropertyBlock(s_Block);
            if (t >= 1f) Destroy(gameObject);
        }
    }

    // Licht, das kurz brennt und weich ausklingt
    public class Abklingen : MonoBehaviour
    {
        Light m_L; float m_Start, m_Anfang;
        void Awake() { m_L = GetComponent<Light>(); m_Start = Time.time; }
        void Update()
        {
            if (m_Anfang <= 0f) m_Anfang = m_L.intensity;
            var t = (Time.time - m_Start) / 0.35f;
            m_L.intensity = m_Anfang * Mathf.Clamp01(1f - t) * Mathf.Clamp01(1f - t);
            if (t >= 1f) Destroy(gameObject);
        }
    }

    // Aufladen: Licht wird über die Dauer heller und flackert, die Kugel wächst
    public class Anschwellen : MonoBehaviour
    {
        Light m_L; Transform m_Kugel; float m_Ziel, m_Dauer, m_Start;
        public void Starten(Light l, Transform kugel, float ziel, float dauer) { m_L = l; m_Kugel = kugel; m_Ziel = ziel; m_Dauer = Mathf.Max(dauer, 0.05f); m_Start = Time.time; }
        void Update()
        {
            var t = Mathf.Clamp01((Time.time - m_Start) / m_Dauer);
            if (m_L != null) m_L.intensity = m_Ziel * t * t * (0.85f + 0.15f * Mathf.Sin(Time.time * 40f));
            if (m_Kugel != null) m_Kugel.localScale = Vector3.one * (0.4f + 2.2f * t) * (1f + 0.12f * Mathf.Sin(Time.time * 30f));
        }
    }

    // Ansage-Ring pulsiert, damit er auffällt
    public class Pulsieren : MonoBehaviour
    {
        Vector3 m_Basis;
        void Awake() => m_Basis = transform.localScale;
        void Update() => transform.localScale = m_Basis * (1f + 0.08f * Mathf.Sin(Time.time * 14f));
    }

    // Klänge der Effekte, geladen aus Resources/KampfRes/Klang
    public static class KampfKlang
    {
        static readonly System.Collections.Generic.Dictionary<string, AudioClip> s_Clips = new();

        public static void Spiele(string name, Vector3 pos, float laut)
        {
            if (!s_Clips.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("KampfRes/Klang/" + name);
                s_Clips[name] = clip;
            }
            if (clip == null) return;
            var go = new GameObject("Klang " + name);
            go.transform.position = pos;
            var a = go.AddComponent<AudioSource>();
            a.clip = clip; a.volume = laut; a.spatialBlend = 0.5f; a.pitch = Random.Range(0.94f, 1.06f);
            a.Play();
            Object.Destroy(go, clip.length + 0.1f);
        }
    }
}
