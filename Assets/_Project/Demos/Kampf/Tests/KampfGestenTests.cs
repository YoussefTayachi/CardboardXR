using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Demos.Kampf.Tests
{
    public class KampfGestenTests
    {
        // Eine Hand vor dem Körper, Finger nach vorn (+z). gestreckt: welche Finger ausgestreckt sind.
        static Vector3[] Hand(bool zeige, bool mittel, bool ring, bool klein, Vector3 versatz = default)
        {
            var j = new Vector3[21];
            j[0] = Vector3.zero;
            float[] xs = { 0f, -0.02f, -0.01f, 0.01f, 0.03f };
            // Daumen grob
            for (var k = 1; k <= 4; k++) j[k] = new Vector3(-0.03f - k * 0.01f, 0f, 0.02f * k);
            bool[] offen = { zeige, mittel, ring, klein };
            for (var f = 0; f < 4; f++)
            {
                var ansatz = 5 + f * 4;
                var x = xs[f + 1];
                j[ansatz] = new Vector3(x, 0f, 0.09f);
                for (var g = 1; g <= 3; g++)
                    j[ansatz + g] = offen[f]
                        ? new Vector3(x, 0f, 0.09f + 0.03f * g)            // gerade nach vorn
                        : new Vector3(x, -0.015f * g, 0.09f - 0.01f * g);  // nach unten eingerollt
            }
            for (var i = 0; i < 21; i++) j[i] += versatz;
            return j;
        }

        [Test]
        public void ZeigehandWirdErkannt()
        {
            Assert.IsTrue(KampfGesten.IstZeigehand(Hand(true, false, false, false)));
            Assert.IsFalse(KampfGesten.IstZeigehand(Hand(true, true, true, true)));
            Assert.IsFalse(KampfGesten.IstZeigehand(Hand(false, false, false, false)));
        }

        [Test]
        public void ZeigtAufZielVorDemFinger()
        {
            var h = Hand(true, false, false, false);
            Assert.IsTrue(KampfGesten.ZeigtAuf(h, new Vector3(0f, -0.2f, 2f)));
            Assert.IsFalse(KampfGesten.ZeigtAuf(h, new Vector3(2f, 0f, 0.5f)));
        }

        static List<(float, Vector3)> Weg(Vector3 von, Vector3 nach, float dauer)
        {
            var l = new List<(float, Vector3)>();
            for (var i = 0; i <= 6; i++) l.Add((i * dauer / 6f, Vector3.Lerp(von, nach, i / 6f)));
            return l;
        }

        [Test]
        public void SchwungErkenntWischenUndKratzen()
        {
            var r = Vector3.right; var h = Vector3.up;
            Assert.AreEqual(Geste.WischenRechts, KampfGesten.Schwung(Weg(Vector3.zero, new Vector3(0.25f, 0f, 0f), 0.15f), r, h));
            Assert.AreEqual(Geste.WischenLinks, KampfGesten.Schwung(Weg(Vector3.zero, new Vector3(-0.25f, 0.02f, 0f), 0.15f), r, h));
            Assert.AreEqual(Geste.Kratzen, KampfGesten.Schwung(Weg(Vector3.zero, new Vector3(0.03f, -0.25f, 0f), 0.15f), r, h));
        }

        [Test]
        public void FingerspitzeUeberDemZielAusSichtDerAugen()
        {
            var auge = new Vector3(0f, 1.6f, 0f);
            var spitze = new Vector3(0.02f, 1.3f, 0.4f);
            var ziel = auge + (spitze - auge).normalized * 2f + new Vector3(0.05f, 0f, 0f);
            Assert.IsTrue(KampfGesten.LiegtUeber(auge, spitze, ziel));
            Assert.IsFalse(KampfGesten.LiegtUeber(auge, spitze, new Vector3(1.5f, 0f, 2f)));
        }

        [Test]
        public void SchwungUeberEinenTrackingAussetzer()
        {
            // Hand bei 0, Aussetzer, taucht 0,3 s später 25 cm weiter rechts wieder auf
            var l = new List<(float, Vector3)> { (0f, Vector3.zero), (0.03f, new Vector3(0.01f, 0f, 0f)), (0.33f, new Vector3(0.25f, 0f, 0f)) };
            Assert.AreEqual(Geste.WischenRechts, KampfGesten.Schwung(l, Vector3.right, Vector3.up));
        }

        [Test]
        public void LangsameBewegungIstKeineGeste()
        {
            var r = Vector3.right; var h = Vector3.up;
            Assert.AreEqual(Geste.Keine, KampfGesten.Schwung(Weg(Vector3.zero, new Vector3(0.25f, 0f, 0f), 2f), r, h));
            Assert.AreEqual(Geste.Keine, KampfGesten.Schwung(Weg(Vector3.zero, new Vector3(0.03f, 0f, 0f), 0.1f), r, h));
        }
    }
}
