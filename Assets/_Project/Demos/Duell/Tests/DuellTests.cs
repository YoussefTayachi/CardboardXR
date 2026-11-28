using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Demos.Duell.Tests
{
    public class DuellRegelnTests
    {
        [Test]
        public void JedesElementHatVierEigeneTechniken()
        {
            foreach (Element e in System.Enum.GetValues(typeof(Element)))
            {
                var t = DuellRegeln.Techniken(e);
                Assert.AreEqual(4, t.Length);
                foreach (var x in t) Assert.AreEqual(e, DuellRegeln.Von(x).Element, x.ToString());
                Assert.AreEqual(Art.Schild, DuellRegeln.Von(DuellRegeln.Schild(e)).Art);
            }
        }

        [Test]
        public void BewegungWirdZurTechnikDesElements()
        {
            Assert.AreEqual(Technik.Funke, DuellRegeln.Zuordnung(Element.Feuer, Signal.Schnipsen));
            Assert.AreEqual(Technik.Drache, DuellRegeln.Zuordnung(Element.Feuer, Signal.Doppelschnipsen));
            Assert.AreEqual(Technik.Drache, DuellRegeln.Zuordnung(Element.Feuer, Signal.Stoss));
            Assert.AreEqual(Technik.Steinfaust, DuellRegeln.Zuordnung(Element.Erde, Signal.Faustschlag));
            Assert.AreEqual(Technik.Felssaeule, DuellRegeln.Zuordnung(Element.Erde, Signal.HandHoch));
            Assert.AreEqual(Technik.Blitzstrahl, DuellRegeln.Zuordnung(Element.Blitz, Signal.Zeigen));
            Assert.AreEqual(Technik.Donnerschlag, DuellRegeln.Zuordnung(Element.Blitz, Signal.Stampfen));
            Assert.AreEqual(Technik.Blitzschild, DuellRegeln.Zuordnung(Element.Blitz, Signal.OffeneHand));
            // fremde Bewegungen lösen nichts aus: Erde kann nicht schnipsen, Feuer nicht zeigen
            Assert.IsNull(DuellRegeln.Zuordnung(Element.Erde, Signal.Schnipsen));
            Assert.IsNull(DuellRegeln.Zuordnung(Element.Feuer, Signal.Zeigen));
            // VR-Fackel: kurz, doppelt, lang sind die ersten drei Techniken jedes Elements
            Assert.AreEqual(Technik.Funke, DuellRegeln.Zuordnung(Element.Feuer, Signal.FackelKurz));
            Assert.AreEqual(Technik.Felssaeule, DuellRegeln.Zuordnung(Element.Erde, Signal.FackelDoppelt));
            Assert.AreEqual(Technik.Kugelblitz, DuellRegeln.Zuordnung(Element.Blitz, Signal.FackelLang));
            // Luft und Arkan
            Assert.AreEqual(Technik.Windklinge, DuellRegeln.Zuordnung(Element.Luft, Signal.Schnipsen));
            Assert.AreEqual(Technik.Wirbelsturm, DuellRegeln.Zuordnung(Element.Luft, Signal.Stoss));
            Assert.AreEqual(Technik.Aufwind, DuellRegeln.Zuordnung(Element.Luft, Signal.HandHoch));
            Assert.AreEqual(Technik.Sturmwand, DuellRegeln.Zuordnung(Element.Luft, Signal.OffeneHand));
            Assert.AreEqual(Technik.Arkanpfeil, DuellRegeln.Zuordnung(Element.Arkan, Signal.Zeigen));
            Assert.AreEqual(Technik.Sternenfall, DuellRegeln.Zuordnung(Element.Arkan, Signal.HandHoch));
            Assert.AreEqual(Technik.Bannkreis, DuellRegeln.Zuordnung(Element.Arkan, Signal.Stampfen));
            Assert.AreEqual(Technik.Spiegelschild, DuellRegeln.Zuordnung(Element.Arkan, Signal.OffeneHand));
        }

        [Test]
        public void JedesElementHatSchnellStarkKontrolleSchutz()
        {
            foreach (var e in DuellRegeln.Alle)
            {
                var t = DuellRegeln.Techniken(e);
                for (var i = 0; i < 4; i++) Assert.AreEqual((Rolle)i, DuellRegeln.RolleVon(t[i]), t[i].ToString());
                // genau die Kontroll-Technik hält fest, die anderen nicht
                for (var i = 0; i < 4; i++)
                    Assert.AreEqual(i == 2, DuellRegeln.KontrolleVon(t[i]).art != Kontrolle.Keine, t[i].ToString());
                // die schnelle Technik ist billiger als die starke, die starke macht mehr Schaden
                Assert.Less(DuellRegeln.Von(t[0]).Kosten, DuellRegeln.Von(t[1]).Kosten, e.ToString());
                Assert.Greater(DuellRegeln.Von(t[1]).Schaden, DuellRegeln.Von(t[0]).Schaden, e.ToString());
            }
        }

        [Test]
        public void ComputerNimmtNieDasEigeneElement()
        {
            foreach (var e in DuellRegeln.Alle)
                for (var z = 0f; z < 1f; z += 0.05f)
                    Assert.AreNotEqual(e, DuellRegeln.AnderesElement(e, z));
            Assert.AreEqual(Element.Arkan, DuellRegeln.AnderesElement(Element.Feuer, 0.999f));
            Assert.AreEqual(Element.Erde, DuellRegeln.AnderesElement(Element.Feuer, 0f));
        }

        [Test]
        public void EinschlagLandetWoGezieltWird()
        {
            var kopf = new Vector3(0f, 1.6f, 0f);
            // 45 Grad nach unten: 1,6 m vor den Füßen
            var p = DuellRegeln.Zielpunkt(kopf, new Vector3(0f, -1f, 1f), 0f);
            Assert.That(p.z, Is.EqualTo(1.6f).Within(0.01f));
            // flach nach vorn: volle Weite
            var weit = DuellRegeln.Zielpunkt(kopf, Vector3.forward, 0f);
            Assert.That(weit.z, Is.EqualTo(DuellRegeln.k_EinschlagWeite).Within(0.01f));
            // knapp unter dem Horizont, Treffer weiter als die Weite: gekappt
            var gekappt = DuellRegeln.Zielpunkt(kopf, new Vector3(0f, -0.1f, 1f), 0f);
            Assert.That(gekappt.z, Is.EqualTo(DuellRegeln.k_EinschlagWeite).Within(0.01f));
        }

        [Test]
        public void AusweichenErstWennVorbei()
        {
            var fuss = Vector3.zero;
            var flug = new Vector3(0f, 0f, -1f);   // kommt von vorn (z positiv) auf mich zu
            Assert.IsFalse(DuellRegeln.IstVorbei(new Vector3(0.5f, 1.4f, 2f), fuss, flug));
            Assert.IsFalse(DuellRegeln.IstVorbei(new Vector3(0.5f, 1.4f, 0f), fuss, flug));
            Assert.IsTrue(DuellRegeln.IstVorbei(new Vector3(0.5f, 1.4f, -0.6f), fuss, flug));
        }

        [Test]
        public void SpiegelschildWirftNurGeschosseZurueck()
        {
            Assert.IsTrue(DuellRegeln.Spiegelt(Technik.Spiegelschild, Technik.Funke));
            Assert.IsFalse(DuellRegeln.Spiegelt(Technik.Spiegelschild, Technik.Feuerwelle));
            Assert.IsFalse(DuellRegeln.Spiegelt(Technik.Steinwand, Technik.Funke));
        }

        [Test]
        public void StarkesGeschossGewinntDieBegegnung()
        {
            Assert.IsTrue(DuellRegeln.UeberlebtBegegnung(Technik.Drache, Technik.Funke));
            Assert.IsFalse(DuellRegeln.UeberlebtBegegnung(Technik.Funke, Technik.Drache));
            Assert.IsFalse(DuellRegeln.UeberlebtBegegnung(Technik.Funke, Technik.Steinfaust));
            Assert.IsTrue(DuellRegeln.UeberlebtBegegnung(Technik.Blitzstrahl, Technik.Funke));
        }

        [Test]
        public void EinschlagTrifftNurImKreis()
        {
            var mitte = new Vector3(2f, 0f, 3f);
            Assert.IsTrue(DuellRegeln.ImKreis(new Vector3(2.3f, 0f, 3.2f), mitte, 0.6f));
            Assert.IsFalse(DuellRegeln.ImKreis(new Vector3(3f, 0f, 3f), mitte, 0.6f));
        }

        [Test]
        public void GegenueberStehtGespiegelt()
        {
            var p = new Vector3(1f, 1.6f, -2.5f);
            Assert.AreEqual(new Vector3(-1f, 1.6f, 2.5f), DuellRegeln.Gespiegelt(p));
            Assert.AreEqual(p, DuellRegeln.Gespiegelt(DuellRegeln.Gespiegelt(p)));
        }

        [Test]
        public void KapselTrifftNurInDerNaehe()
        {
            var unten = Vector3.zero; var oben = new Vector3(0f, 1.7f, 0f);
            Assert.IsTrue(DuellRegeln.TrifftKapsel(new Vector3(0.25f, 1.5f, 0f), 0.12f, unten, oben, 0.2f));
            Assert.IsFalse(DuellRegeln.TrifftKapsel(new Vector3(0.45f, 1.5f, 0f), 0.12f, unten, oben, 0.2f));
            // über dem Kopf vorbei
            Assert.IsFalse(DuellRegeln.TrifftKapsel(new Vector3(0f, 2.2f, 0f), 0.12f, unten, oben, 0.2f));
        }

        [Test]
        public void ZielhilfeNurNahAmBlick()
        {
            var ziel = new Vector3(0f, 0f, 4f);
            // fast genau drauf (gut 1 Grad): rastet ein
            var fast = new Vector3(0.02f, 0f, 1f);
            Assert.That(Vector3.Angle(DuellRegeln.Zielrichtung(Vector3.zero, fast, ziel), ziel), Is.LessThan(0.01f));
            // 17 Grad daneben: fliegt daneben, keine Zielsuche mehr
            var schraeg = new Vector3(0.3f, 0f, 1f);
            Assert.That(Vector3.Angle(DuellRegeln.Zielrichtung(Vector3.zero, schraeg, ziel), schraeg), Is.LessThan(0.01f));
        }

        [Test]
        public void KraftUndSchaden()
        {
            Assert.AreEqual(DuellRegeln.k_KraftMax, DuellRegeln.Auffuellen(95f, 1f));
            Assert.IsFalse(DuellRegeln.Bezahlbar(9f, Technik.Funke));
            Assert.IsTrue(DuellRegeln.Bezahlbar(30f, Technik.Drache));
            Assert.AreEqual(22, DuellRegeln.Schaden(Technik.Drache, 1f, 0.5f));
            Assert.AreEqual(33, DuellRegeln.Schaden(Technik.Drache, 1f, 0.05f));
            Assert.AreEqual(1, DuellRegeln.Duellsieger(2, 1));
            Assert.AreEqual(0, DuellRegeln.Duellsieger(1, 1));
        }

        [Test]
        public void KomboSteigtBisFuenfzigProzent()
        {
            Assert.AreEqual(1f, DuellRegeln.KomboFaktor(1));
            Assert.AreEqual(1.2f, DuellRegeln.KomboFaktor(3), 1e-5f);
            Assert.AreEqual(1.5f, DuellRegeln.KomboFaktor(12), 1e-5f);
            Assert.IsTrue(DuellRegeln.IstVolltreffer(0.05f));
            Assert.IsFalse(DuellRegeln.IstVolltreffer(0.5f));
        }
    }

    public class DuellGestenTests
    {
        static float[] Rauschen(int n, float staerke, int saat)
        {
            var r = new System.Random(saat);
            var a = new float[n];
            for (var i = 0; i < n; i++) a[i] = (float)(r.NextDouble() * 2.0 - 1.0) * staerke;
            return a;
        }

        static float[] Ton(int n, float hz, float staerke, int rate = 48000)
        {
            var a = new float[n];
            for (var i = 0; i < n; i++) a[i] = Mathf.Sin(2f * Mathf.PI * hz * i / rate) * staerke;
            return a;
        }

        [Test]
        public void SchnipsenIstHellUndLaut()
        {
            var knall = DuellGesten.Messen(Rauschen(480, 0.5f, 1), 0, 480);
            Assert.IsTrue(DuellGesten.IstKnall(knall, 0.01f));
            // dumpfes Stampfen: tiefer Ton, gleich laut
            var dumpf = DuellGesten.Messen(Ton(480, 90f, 0.5f), 0, 480);
            Assert.IsFalse(DuellGesten.IstKnall(dumpf, 0.01f));
            // leise
            var leise = DuellGesten.Messen(Rauschen(480, 0.05f, 2), 0, 480);
            Assert.IsFalse(DuellGesten.IstKnall(leise, 0.005f));
            // laute Umgebung
            Assert.IsFalse(DuellGesten.IstKnall(knall, 0.2f));
            // eigener Spielklang: laut, aber mittelhell (gemessen 0,3 bis 0,47)
            Assert.IsFalse(DuellGesten.IstKnall(new Klang { Spitze = 0.9f, Pegel = 0.2f, Helligkeit = 0.45f }, 0.01f));
            // echter Schnipser aus dem Test: Spitze 0,23, Helligkeit 1,07
            Assert.IsTrue(DuellGesten.IstKnall(new Klang { Spitze = 0.23f, Pegel = 0.02f, Helligkeit = 1.07f }, 0.003f));
        }

        [Test]
        public void StampfenNurImStand()
        {
            var ruhe = new Vector3(0f, -1f, 0f);
            var stoss = DuellGesten.Stoss(new Vector3(0.05f, -1.45f, 0f), ruhe);
            Assert.That(stoss, Is.EqualTo(0.45f).Within(0.001f));
            Assert.IsTrue(DuellGesten.IstStampfer(stoss, 0.2f));
            Assert.IsFalse(DuellGesten.IstStampfer(stoss, 1.2f));
            // seitlicher Ruck (Ausweichen) zählt nicht
            Assert.IsFalse(DuellGesten.IstStampfer(DuellGesten.Stoss(new Vector3(0.6f, -1f, 0f), ruhe), 0.2f));
        }

        static Vector3[] Hand(float streckung)
        {
            var j = new Vector3[21];
            j[0] = Vector3.zero;
            var ansaetze = new[] { 5, 9, 13, 17 };
            for (var f = 0; f < 4; f++)
            {
                var x = (f - 1.5f) * 0.02f;
                j[ansaetze[f]] = new Vector3(x, 0.08f, 0f);
                for (var k = 1; k <= 3; k++) j[ansaetze[f] + k] = new Vector3(x, 0.08f * (1f + (streckung - 1f) * k / 3f), 0f);
            }
            return j;
        }

        [Test]
        public void FaustUndOffeneHand()
        {
            Assert.IsTrue(DuellGesten.IstFaust(Hand(1.1f)));
            Assert.IsFalse(DuellGesten.IstOffen(Hand(1.1f)));
            Assert.IsTrue(DuellGesten.IstOffen(Hand(1.9f)));
            Assert.IsFalse(DuellGesten.IstFaust(Hand(1.9f)));
        }

        [Test]
        public void StossNachVorn()
        {
            var weg = new List<(float, Vector3)>();
            for (var i = 0; i <= 10; i++) weg.Add((i * 0.025f, new Vector3(0.01f * i * 0.1f, 0f, i * 0.02f)));
            Assert.IsTrue(DuellGesten.IstStossNachVorn(weg, Vector3.forward, out var w, out var t));
            Assert.That(w, Is.EqualTo(0.2f).Within(0.001f));
            Assert.That(t, Is.GreaterThan(0.75f));
            // seitlich ist kein Stoß
            Assert.IsFalse(DuellGesten.IstStossNachVorn(weg, Vector3.right, out _, out _));
            // langsam ist kein Stoß
            var langsam = new List<(float, Vector3)> { (0f, Vector3.zero), (0.3f, new Vector3(0f, 0f, 0.12f)) };
            Assert.IsFalse(DuellGesten.IstStossNachVorn(langsam, Vector3.forward, out _, out _));
        }

        [Test]
        public void HandHochReissen()
        {
            var weg = new List<(float, Vector3)>();
            for (var i = 0; i <= 8; i++) weg.Add((i * 0.03f, new Vector3(0f, i * 0.025f, 0f)));
            Assert.IsTrue(DuellGesten.IstHandHoch(weg, out var hoch));
            Assert.That(hoch, Is.EqualTo(0.2f).Within(0.001f));
            var vorn = new List<(float, Vector3)>();
            for (var i = 0; i <= 8; i++) vorn.Add((i * 0.03f, new Vector3(0f, 0f, i * 0.025f)));
            Assert.IsFalse(DuellGesten.IstHandHoch(vorn, out _));
        }

        [Test]
        public void StillHalten()
        {
            var still = new List<(float, Vector3)>();
            for (var i = 0; i <= 10; i++) still.Add((i * 0.05f, new Vector3(0.002f * i, 0f, 0f)));
            Assert.IsTrue(DuellGesten.HaeltStill(still));
            var kurz = still.GetRange(6, 5);
            Assert.IsFalse(DuellGesten.HaeltStill(kurz));
            still.Add((0.55f, new Vector3(0.2f, 0f, 0f)));
            Assert.IsFalse(DuellGesten.HaeltStill(still));
        }
    }
}
