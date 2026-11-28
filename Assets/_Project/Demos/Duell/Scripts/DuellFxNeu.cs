using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CardboardXR.Demos.Duell
{
    // Effekte für Luft und Arkan, für die Kontrolle (Fesseln, Betäubung) und die Ziellinie, mit der
    // der Computer-Gegner zeigt, wohin er gleich wirft. Alles in Metern in der Welt.
    public static partial class DuellFx
    {
        public static readonly Color LuftFarbe = new(0.7f, 1f, 0.9f, 1f);
        public static readonly Color ArkanFarbe = new(0.8f, 0.5f, 1f, 1f);

        static Light Licht(Transform parent, Color farbe, float reichweite, float staerke, bool flackern = false)
        {
            var l = new GameObject("Licht").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.type = LightType.Point; l.color = farbe; l.range = reichweite; l.intensity = staerke; l.shadows = LightShadows.None;
            if (flackern) l.gameObject.AddComponent<Flackern>().Licht = l;
            return l;
        }

        static LineRenderer Linie(Transform parent, string name, bool welt, float breite, Color farbe)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Spur;
            lr.useWorldSpace = welt;
            lr.widthMultiplier = breite;
            lr.startColor = lr.endColor = farbe;
            lr.numCapVertices = 3;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        static GameObject Bodenring(Transform parent, Vector3 lokal, float durchmesser, Color farbe, float tempo)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(ring.GetComponent<Collider>());
            ring.name = "Ring";
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = lokal;
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = Vector3.one * durchmesser;
            var r = ring.GetComponent<Renderer>(); r.sharedMaterial = Ring; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Faerben(r, farbe);
            if (tempo != 0f) ring.AddComponent<Kreiseln>().Tempo = tempo;
            return ring;
        }

        // ---------- Luft ----------

        // Windklinge: eine sichelförmige Schneide aus Wind, die sich um die Flugachse dreht, mit
        // hellem Kern und einer langen, durchscheinenden Spur.
        public static void Windklinge(Transform go, float groesse)
        {
            var sichel = Linie(go, "Sichel", false, 1f, new Color(0.85f, 1f, 0.95f, 0.95f));
            const int n = 14;
            sichel.positionCount = n;
            for (var i = 0; i < n; i++)
            {
                var w = Mathf.Lerp(25f, 155f, i / (n - 1f)) * Mathf.Deg2Rad;
                sichel.SetPosition(i, new Vector3(Mathf.Cos(w) * groesse * 0.5f, Mathf.Sin(w) * groesse * 0.5f - groesse * 0.25f, -Mathf.Sin(w) * groesse * 0.15f));
            }
            sichel.widthCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, groesse * 0.16f), new Keyframe(1f, 0f));
            Hof(go, groesse * 1.6f, new Color(0.55f, 1f, 0.85f, 0.35f));
            Hof(go, groesse * 0.5f, new Color(0.95f, 1f, 1f, 0.8f));
            var wirbel = Neu(go, "Wirbel", true, Rauch);
            var m = wirbel.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(groesse * 0.5f, groesse * 0.9f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(0.8f, 1f, 0.95f, 0.35f);
            var em = wirbel.emission; em.rateOverTime = 45f;
            var sh = wirbel.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = groesse * 0.2f;
            var rot = wirbel.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var col = wirbel.colorOverLifetime; col.enabled = true; col.color = Blende(Color.white, 0.6f);
            wirbel.Play();
            Leuchtspur(go, groesse * 0.7f, new Color(0.8f, 1f, 0.95f, 0.7f), new Color(0.4f, 0.9f, 0.8f, 0f), 0.3f);
            Licht(go, LuftFarbe, 2.5f, 1.6f);
        }

        // Wirbelsturm: eine Windhose, die über den Boden zieht, mit Staub und Trümmern im Kreis.
        public static void Wirbel(Transform go, float hoehe)
        {
            var ps = Neu(go, "Windhose", true, Rauch);
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(0.78f, 0.88f, 0.86f, 0.42f);
            m.maxParticles = 160;
            var em = ps.emission; em.rateOverTime = 110f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.12f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalY = 8f;
            vel.radial = 0.45f;
            vel.x = 0f; vel.y = hoehe; vel.z = 0f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.2f));
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Blende(Color.white, 0.8f);
            ps.Play();

            var truemmer = Neu(go, "Truemmer", true, Punkt);
            var mt = truemmer.main;
            mt.simulationSpace = ParticleSystemSimulationSpace.Local;
            mt.startLifetime = 1f; mt.startSpeed = 0f;
            mt.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            mt.startColor = new Color(0.4f, 0.36f, 0.3f, 1f);
            var et = truemmer.emission; et.rateOverTime = 30f;
            var st = truemmer.shape; st.shapeType = ParticleSystemShapeType.Circle; st.radius = 0.4f; st.rotation = new Vector3(-90f, 0f, 0f);
            var vt = truemmer.velocityOverLifetime; vt.enabled = true; vt.space = ParticleSystemSimulationSpace.Local;
            vt.orbitalY = 10f; vt.x = 0f; vt.y = 1.4f; vt.z = 0f;
            truemmer.Play();

            var leuchten = Hof(go, 1.6f, new Color(0.5f, 1f, 0.8f, 0.18f));
            leuchten.transform.localPosition = Vector3.up * hoehe * 0.5f;
            Licht(go, LuftFarbe, 3.5f, 1.4f).transform.localPosition = Vector3.up;
        }

        // Ansage des Aufwinds: Luft und Staub ziehen in Spiralen zur Mitte des Kreises.
        public static void Windsog(Transform parent, Vector3 boden, float radius, float dauer)
        {
            var go = new GameObject("Windsog");
            go.transform.SetParent(parent, false);
            go.transform.position = boden + Vector3.up * 0.05f;
            var ps = Neu(go.transform, "Sog", true, Rauch);
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = 0.6f; m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            m.startColor = new Color(0.8f, 1f, 0.92f, 0.4f);
            var em = ps.emission; em.rateOverTime = 70f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radius * 1.2f; sh.radiusThickness = 0.1f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalY = 5f; vel.radial = -radius * 1.6f; vel.y = 0.4f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Blende(Color.white, 0.8f);
            ps.Play();
            Bodenring(go.transform, Vector3.zero, radius * 2.4f, new Color(0.6f, 1f, 0.85f, 0.5f), 220f);
            Object.Destroy(go, dauer + 0.1f);
        }

        // Aufwind schlägt zu: eine Säule aus Wind schießt nach oben und reißt alles mit.
        public static void Windhose(Vector3 boden, float radius)
        {
            var go = new GameObject("Windhose");
            go.transform.position = boden;
            var ps = Neu(go.transform, "Aufwind", false, Rauch);
            var m = ps.main;
            m.duration = 0.2f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(5f, 9f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(0.85f, 1f, 0.95f, 0.55f);
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = radius * 0.6f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.orbitalY = 6f;
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.15f; lim.limit = 2f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Blende(Color.white, 0.9f);
            ps.Play();
            var striche = Neu(go.transform, "Striche", false, Funkenbild != null ? Funkenbild : Punkt);
            var ts = striche.textureSheetAnimation; ts.enabled = false;
            var ms = striche.main;
            ms.duration = 0.15f; ms.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            ms.startSpeed = new ParticleSystem.MinMaxCurve(8f, 13f);
            ms.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            ms.startColor = new Color(0.9f, 1f, 1f, 1f);
            var es = striche.emission; es.rateOverTime = 0f; es.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
            var ss = striche.shape; ss.shapeType = ParticleSystemShapeType.Circle; ss.radius = radius; ss.rotation = new Vector3(-90f, 0f, 0f);
            var vs = striche.velocityOverLifetime; vs.enabled = true; vs.y = 6f;
            var rs = striche.GetComponent<ParticleSystemRenderer>(); rs.renderMode = ParticleSystemRenderMode.Stretch; rs.velocityScale = 0.06f; rs.lengthScale = 2f;
            striche.Play();
            Druckwelle(boden + Vector3.up * 0.03f, Vector3.up, radius * 2.2f, new Color(0.7f, 1f, 0.9f, 0.9f), 0.45f);
            Staubwolke(go.transform, radius * 1.4f, new Color(0.65f, 0.62f, 0.58f), 14);
            Blitz(boden + Vector3.up, LuftFarbe, 4f, 5f);
            Object.Destroy(go, 2f);
        }

        // Sturmwand: eine Mauer aus Wind, die nach oben braust, kaum sichtbar, aber spürbar.
        public static void Windwand(Transform go, float breite, float hoehe)
        {
            var flaeche = Flaechenteil(PrimitiveType.Quad, go, new Vector3(0f, hoehe * 0.5f, 0f), new Vector3(breite, hoehe, 1f), new Color(0.55f, 1f, 0.85f, 0.16f), Holo);
            flaeche.name = "Wind";
            var ps = Neu(go, "Brausen", true, Rauch);
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(hoehe * 1.6f, hoehe * 2.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(0.85f, 1f, 0.95f, 0.35f);
            var em = ps.emission; em.rateOverTime = 120f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(breite, 0.05f, 0.05f); sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local; vel.x = new ParticleSystem.MinMaxCurve(-1f, 1f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Blende(Color.white, 0.8f);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            ps.Play();
            Licht(go, LuftFarbe, 3f, 1.5f).transform.localPosition = new Vector3(0f, hoehe * 0.5f, -0.3f);
        }

        // Ein Windgeschoss zerstäubt: Druckring, ein Wölkchen und helle Striche nach außen.
        public static void WindEinschlag(Vector3 pos, float groesse)
        {
            var go = new GameObject("Windeinschlag");
            go.transform.position = pos;
            Staubwolke(go.transform, groesse * 1.5f, new Color(0.85f, 1f, 0.95f), 10);
            var striche = Neu(go.transform, "Striche", false, Funkenbild != null ? Funkenbild : Punkt);
            var ts = striche.textureSheetAnimation; ts.enabled = false;
            var m = striche.main;
            m.duration = 0.1f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.04f);
            m.startColor = new Color(0.9f, 1f, 1f, 1f);
            var em = striche.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
            var sh = striche.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.05f;
            var r = striche.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 2f;
            striche.Play();
            Druckwelle(pos, Vector3.up, groesse * 4f, new Color(0.75f, 1f, 0.9f, 0.85f), 0.3f);
            Druckwelle(pos, Camera.main != null ? Camera.main.transform.position - pos : Vector3.forward, groesse * 3f, new Color(0.9f, 1f, 1f, 0.6f), 0.25f);
            Blitz(pos, LuftFarbe, 3f, 3f);
            Object.Destroy(go, 2f);
        }

        // ---------- Arkan ----------

        // Arkanpfeil: ein violett glühender Pfeil mit weißem Kern, um den ein Runenring kreist.
        public static void Arkanpfeil(Transform go, float groesse)
        {
            Hof(go, groesse * 3.5f, new Color(0.6f, 0.3f, 1f, 0.4f));
            Hof(go, groesse * 1.1f, new Color(1f, 0.92f, 1f, 0.95f));
            var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(ring.GetComponent<Collider>());
            ring.name = "Rune";
            ring.transform.SetParent(go, false);
            ring.transform.localScale = Vector3.one * groesse * 2.6f;
            var rr = ring.GetComponent<Renderer>(); rr.sharedMaterial = Ring; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Faerben(rr, new Color(0.85f, 0.55f, 1f, 0.9f));
            ring.AddComponent<Blickring>();
            var funken = Neu(go, "Funkeln", true, Funkenbild != null ? Funkenbild : Punkt);
            var tsf = funken.textureSheetAnimation; tsf.enabled = false;
            var m = funken.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            m.startColor = new Color(0.9f, 0.7f, 1f, 1f);
            var em = funken.emission; em.rateOverTime = 50f;
            var sh = funken.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = groesse * 0.4f;
            funken.Play();
            Leuchtspur(go, groesse * 0.9f, new Color(0.95f, 0.75f, 1f, 0.85f), new Color(0.45f, 0.15f, 1f, 0f), 0.35f);
            Licht(go, ArkanFarbe, 3f, 2.2f);
        }

        // Sternenfall: ein Stern stürzt vom Himmel und trifft genau, wenn die Ansage abläuft.
        public static void Sternenfall(Transform parent, Vector3 boden, float dauer)
        {
            var go = new GameObject("Sternenfall");
            go.transform.SetParent(parent, false);
            var versatz = new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
            go.transform.position = boden + Vector3.up * 16f + versatz;
            Hof(go.transform, 2.2f, new Color(0.6f, 0.3f, 1f, 0.5f));
            Hof(go.transform, 0.7f, new Color(1f, 0.95f, 1f, 1f));
            Leuchtspur(go.transform, 0.5f, new Color(0.95f, 0.8f, 1f, 0.9f), new Color(0.4f, 0.1f, 1f, 0f), 0.6f);
            Licht(go.transform, ArkanFarbe, 6f, 3f);
            var f = go.AddComponent<Fallen>();
            f.Von = go.transform.position; f.Nach = boden + Vector3.up * 0.2f; f.Dauer = dauer;
        }

        // Arkaner Einschlag: violette Explosion mit Lichtsäule, Funkenregen und Druckring.
        public static void ArkanEinschlag(Vector3 pos, float groesse)
        {
            var go = new GameObject("Arkaneinschlag");
            go.transform.position = pos;
            var funken = Neu(go.transform, "Funken", false, Funkenbild != null ? Funkenbild : Punkt);
            var tsf = funken.textureSheetAnimation; tsf.enabled = false;
            var m = funken.main;
            m.duration = 0.1f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f + groesse * 3f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            m.startColor = new Color(0.9f, 0.7f, 1f, 1f); m.gravityModifier = 0.6f;
            var em = funken.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(30 + groesse * 40)) });
            var sh = funken.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.1f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var r = funken.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1.2f;
            funken.Play();
            var hof = Hof(go.transform, groesse * 4f, new Color(0.7f, 0.4f, 1f, 0.7f));
            var hm = hof.main; hm.loop = false; hm.duration = 0.15f;
            Druckwelle(pos + Vector3.up * 0.03f, Vector3.up, groesse * 3f, new Color(0.8f, 0.5f, 1f, 0.9f), 0.45f);
            Druckwelle(pos + Vector3.up * 0.05f, Vector3.up, groesse * 1.6f, new Color(1f, 0.9f, 1f, 0.9f), 0.25f);
            Staubwolke(go.transform, groesse, new Color(0.35f, 0.25f, 0.45f), 10);
            var saeule = Linie(go.transform, "Lichtsaeule", true, groesse * 0.6f, new Color(0.9f, 0.75f, 1f, 0.9f));
            saeule.positionCount = 2;
            saeule.SetPosition(0, pos); saeule.SetPosition(1, pos + Vector3.up * 6f);
            saeule.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f));
            saeule.gameObject.AddComponent<Linienschwund>().Dauer = 0.5f;
            Blitz(pos + Vector3.up * 0.8f, ArkanFarbe, 6f + groesse * 2f, 5f);
            Object.Destroy(go, 2f);
        }

        // Ansage des Bannkreises: zwei Runenringe drehen sich gegeneinander, Lichtfunken steigen auf.
        public static void Bannzeichen(Transform parent, Vector3 boden, float radius, float dauer)
        {
            var go = new GameObject("Bannzeichen");
            go.transform.SetParent(parent, false);
            go.transform.position = boden + Vector3.up * 0.015f;
            Bodenring(go.transform, Vector3.zero, radius * 2.3f, new Color(0.8f, 0.5f, 1f, 0.8f), 120f);
            Bodenring(go.transform, Vector3.up * 0.002f, radius * 1.5f, new Color(1f, 0.8f, 1f, 0.6f), -200f);
            var ps = Neu(go.transform, "Aufsteigen", true, Funkenbild != null ? Funkenbild : Punkt);
            var tsf = ps.textureSheetAnimation; tsf.enabled = false;
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            m.startColor = new Color(0.9f, 0.7f, 1f, 1f);
            var em = ps.emission; em.rateOverTime = 60f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radius; sh.radiusThickness = 0.05f; sh.rotation = new Vector3(-90f, 0f, 0f);
            ps.Play();
            Object.Destroy(go, dauer + 0.1f);
        }

        // Bannkreis schließt sich: Lichtketten steigen vom Rand auf und schließen sich über der Mitte.
        public static void Bannschlag(Vector3 boden, float radius)
        {
            var go = new GameObject("Bannschlag");
            go.transform.position = boden;
            const int n = 7;
            for (var i = 0; i < n; i++)
            {
                var w = i * Mathf.PI * 2f / n;
                var rand = boden + new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w)) * radius;
                var kette = Linie(go.transform, "Kette", true, 0.05f, new Color(0.9f, 0.65f, 1f, 0.95f));
                kette.positionCount = 3;
                kette.SetPosition(0, rand);
                kette.SetPosition(1, Vector3.Lerp(rand, boden, 0.35f) + Vector3.up * 1.3f);
                kette.SetPosition(2, boden + Vector3.up * 1.9f);
                kette.gameObject.AddComponent<Linienschwund>().Dauer = 1.2f;
            }
            Druckwelle(boden + Vector3.up * 0.03f, Vector3.up, radius * 1.6f, new Color(0.85f, 0.55f, 1f, 0.9f), 0.4f);
            Blitz(boden + Vector3.up, ArkanFarbe, 5f, 5f);
            Object.Destroy(go, 1.4f);
        }

        // Spiegelschild: eine violette Lichtscheibe mit hellem Rahmen, über die Funken laufen.
        public static void Spiegelwand(Transform go, float breite, float hoehe)
        {
            Flaechenteil(PrimitiveType.Quad, go, new Vector3(0f, hoehe * 0.5f, 0f), new Vector3(breite, hoehe, 1f), new Color(0.6f, 0.35f, 1f, 0.26f), Holo).name = "Spiegel";
            Flaechenteil(PrimitiveType.Quad, go, new Vector3(0f, hoehe * 0.5f, -0.01f), new Vector3(breite * 0.86f, hoehe * 0.86f, 1f), new Color(1f, 0.9f, 1f, 0.08f), Holo);
            var rahmen = Linie(go, "Rahmen", false, 0.035f, new Color(0.95f, 0.8f, 1f, 0.95f));
            rahmen.loop = true;
            rahmen.positionCount = 4;
            rahmen.SetPositions(new[] { new Vector3(-breite / 2f, 0f, 0f), new Vector3(-breite / 2f, hoehe, 0f), new Vector3(breite / 2f, hoehe, 0f), new Vector3(breite / 2f, 0f, 0f) });
            var ps = Neu(go, "Glitzern", true, Funkenbild != null ? Funkenbild : Punkt);
            var tsf = ps.textureSheetAnimation; tsf.enabled = false;
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            m.startSpeed = 0.2f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            m.startColor = new Color(1f, 0.85f, 1f, 1f);
            var em = ps.emission; em.rateOverTime = 70f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(breite, hoehe, 0.02f); sh.position = new Vector3(0f, hoehe * 0.5f, 0f);
            ps.Play();
            Licht(go, ArkanFarbe, 3.5f, 2f, true).transform.localPosition = new Vector3(0f, hoehe * 0.5f, -0.3f);
        }

        // ---------- Kontrolle ----------

        // Zeigt, was den Getroffenen festhält: Sterne über dem Kopf (betäubt), ein Ring aus leuchtenden
        // Stacheln um die Füße (gefangen) oder eine Staubwolke (umgeworfen). Über dem eigenen Kopf
        // zeichnet es nichts, das zeigt die Anzeige vor den Augen.
        public static void Fesseln(Transform parent, Vector3 fuss, Transform kopf, Kontrolle art, float dauer, Color farbe, bool spieler)
        {
            var go = new GameObject("Fesseln " + art);
            go.transform.SetParent(parent, false);
            go.transform.position = fuss;
            switch (art)
            {
                case Kontrolle.Betaeubt when !spieler && kopf != null:
                {
                    var kreis = new GameObject("Sterne").transform;
                    kreis.SetParent(go.transform, false);
                    for (var i = 0; i < 5; i++)
                    {
                        var stern = new GameObject("Stern").transform;
                        stern.SetParent(kreis, false);
                        var w = i * Mathf.PI * 2f / 5f;
                        stern.localPosition = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w)) * 0.28f;
                        Hof(stern, 0.12f, new Color(1f, 0.95f, 0.5f, 0.95f));
                    }
                    var u = kreis.gameObject.AddComponent<Umkreisen>();
                    u.Kopf = kopf;
                    break;
                }
                case Kontrolle.Gefangen:
                {
                    Bodenring(go.transform, Vector3.up * 0.01f, 1.1f, new Color(farbe.r, farbe.g, farbe.b, 0.8f), 90f);
                    for (var i = 0; i < 6; i++)
                    {
                        var w = i * Mathf.PI * 2f / 6f;
                        var p = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w)) * 0.42f;
                        var dorn = Flaechenteil(PrimitiveType.Cube, go.transform, p + Vector3.up * 0.25f, new Vector3(0.05f, 0.5f, 0.05f), new Color(farbe.r, farbe.g, farbe.b, 0.9f), Leuchten);
                        dorn.transform.localRotation = Quaternion.Euler(-Mathf.Sin(w) * 22f, 0f, Mathf.Cos(w) * 22f);
                        dorn.AddComponent<Aufploppen>();
                    }
                    Licht(go.transform, farbe, 2f, 1.5f).transform.localPosition = Vector3.up * 0.4f;
                    break;
                }
                case Kontrolle.Umgeworfen:
                    Staubwolke(go.transform, 1f, new Color(0.6f, 0.55f, 0.5f), 14);
                    break;
            }
            Object.Destroy(go, dauer);
        }

        // Der Computer zeigt mit einer Linie, wohin er gleich wirft. Sie wird kräftiger, je näher
        // der Wurf kommt; das Ziel steht fest, also rechtzeitig aus der Linie gehen.
        public static GameObject Ziellinie(Transform parent, Func<Vector3> von, Vector3 nach, Color farbe, float dauer)
        {
            var go = new GameObject("Ziellinie");
            go.transform.SetParent(parent, false);
            var lr = Linie(go.transform, "Linie", true, 0.02f, farbe);
            lr.positionCount = 2;
            var z = go.AddComponent<Zielstrahl>();
            z.Von = von; z.Nach = nach; z.Farbe = farbe; z.Dauer = dauer; z.Linie = lr;
            Object.Destroy(go, dauer + 0.1f);
            return go;
        }
    }

    // Dreht sich um die eigene Vorwärtsachse (Runenringe).
    public class Kreiseln : MonoBehaviour
    {
        public float Tempo = 90f;
        void Update() => transform.Rotate(Vector3.forward, Tempo * Time.deltaTime, Space.Self);
    }

    // Ein Ring, der sich zur Kamera dreht und dabei kreiselt (Rune am Arkanpfeil).
    public class Blickring : MonoBehaviour
    {
        float m_Winkel;
        void LateUpdate()
        {
            m_Winkel += 360f * Time.deltaTime;
            if (DuellHud.Kopf != null) transform.rotation = Quaternion.LookRotation(transform.position - DuellHud.Kopf.position) * Quaternion.Euler(0f, 0f, m_Winkel);
        }
    }

    // Fällt beschleunigt von Von nach Nach, in genau Dauer Sekunden, und verschwindet dann.
    public class Fallen : MonoBehaviour
    {
        public Vector3 Von, Nach;
        public float Dauer = 1f;
        float m_Ab;

        void Start() => m_Ab = Time.time;

        void Update()
        {
            var a = Mathf.Clamp01((Time.time - m_Ab) / Dauer);
            transform.position = Vector3.Lerp(Von, Nach, a * a);
            if (a >= 1f) Destroy(gameObject, 0.05f);
        }
    }

    // Eine Linie wird dünner und blasser, dann weg.
    public class Linienschwund : MonoBehaviour
    {
        public float Dauer = 0.5f;
        float m_Ab, m_Breite;
        LineRenderer m_L;
        Color m_Farbe;

        void Start() { m_Ab = Time.time; m_L = GetComponent<LineRenderer>(); m_Breite = m_L.widthMultiplier; m_Farbe = m_L.startColor; }

        void Update()
        {
            var a = Mathf.Clamp01((Time.time - m_Ab) / Dauer);
            m_L.widthMultiplier = m_Breite * (1f - a * 0.7f);
            var c = new Color(m_Farbe.r, m_Farbe.g, m_Farbe.b, m_Farbe.a * (1f - a));
            m_L.startColor = m_L.endColor = c;
            if (a >= 1f) Destroy(gameObject);
        }
    }

    // Sterne kreisen über einem Kopf.
    public class Umkreisen : MonoBehaviour
    {
        public Transform Kopf;
        void LateUpdate()
        {
            if (Kopf == null) return;
            transform.position = Kopf.position + Vector3.up * 0.32f;
            transform.Rotate(Vector3.up, 260f * Time.deltaTime, Space.World);
        }
    }

    // Die Ziellinie des Computers: von seiner Hand zum festen Ziel, pulsierend und immer kräftiger.
    public class Zielstrahl : MonoBehaviour
    {
        public Func<Vector3> Von;
        public Vector3 Nach;
        public Color Farbe;
        public float Dauer = 1f;
        public LineRenderer Linie;
        float m_Ab;

        void Start() { m_Ab = Time.time; LateUpdate(); }

        void LateUpdate()
        {
            var a = Mathf.Clamp01((Time.time - m_Ab) / Mathf.Max(0.05f, Dauer));
            var puls = 0.6f + 0.4f * Mathf.Sin(Time.time * Mathf.Lerp(8f, 30f, a));
            var von = Von != null ? Von() : Nach;
            Linie.SetPosition(0, von);
            Linie.SetPosition(1, Nach);
            Linie.widthMultiplier = Mathf.Lerp(0.008f, 0.03f, a);
            var c = Color.Lerp(Farbe, Color.white, a * 0.3f);
            c.a = Mathf.Lerp(0.25f, 0.85f, a) * puls;
            Linie.startColor = new Color(c.r, c.g, c.b, c.a * 0.5f);
            Linie.endColor = c;
        }
    }
}
