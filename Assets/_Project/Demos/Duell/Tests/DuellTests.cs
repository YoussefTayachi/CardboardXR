using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Demos.Duell.Tests
{
    public class DuellRegelnTests
    {
        [Test]
        public void FelsSchlaegtKleinesFeuer()
        {
            Assert.IsTrue(DuellRegeln.UeberlebtBegegnung(Technik.Steinfaust, Technik.Feuerball));
            Assert.IsFalse(DuellRegeln.UeberlebtBegegnung(Technik.Feuerball, Technik.Steinfaust));
        }

        [Test]
        public void GrossesFeuerUndFelsZerstoerenSich()
        {
            Assert.IsFalse(DuellRegeln.UeberlebtBegegnung(Technik.Flammenwurf, Technik.Felswurf));
            Assert.IsFalse(DuellRegeln.UeberlebtBegegnung(Technik.Felswurf, Technik.Flammenwurf));
            Assert.IsTrue(DuellRegeln.UeberlebtBegegnung(Technik.Flammenwurf, Technik.Feuerball));
            Assert.IsFalse(DuellRegeln.UeberlebtBegegnung(Technik.Funke, Technik.Feuerball));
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
            var schraeg = new Vector3(0.3f, 0f, 1f);
            Assert.That(Vector3.Angle(DuellRegeln.Zielrichtung(Vector3.zero, schraeg, ziel), ziel), Is.LessThan(0.01f));
            var daneben = new Vector3(1f, 0f, 0.3f);
            Assert.That(Vector3.Angle(DuellRegeln.Zielrichtung(Vector3.zero, daneben, ziel), daneben), Is.LessThan(0.01f));
        }

        [Test]
        public void KraftUndSchaden()
        {
            Assert.AreEqual(DuellRegeln.k_KraftMax, DuellRegeln.Auffuellen(95f, 1f));
            Assert.IsFalse(DuellRegeln.Bezahlbar(10f, Technik.Funke));
            Assert.IsTrue(DuellRegeln.Bezahlbar(30f, Technik.Flammenwurf));
            Assert.AreEqual(20, DuellRegeln.Schaden(Technik.Flammenwurf, 1f, 0.5f));
            Assert.AreEqual(30, DuellRegeln.Schaden(Technik.Flammenwurf, 1f, 0.05f));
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
