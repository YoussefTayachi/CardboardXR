using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Demos.Kampf.Tests
{
    public class KampfRegelnTests
    {
        [Test]
        public void WasserIstStarkGegenFeuer()
        {
            Assert.AreEqual(2f, KampfRegeln.Wirkung(Element.Wasser, Element.Feuer));
            Assert.AreEqual(0.5f, KampfRegeln.Wirkung(Element.Feuer, Element.Wasser));
            Assert.AreEqual(0.5f, KampfRegeln.Wirkung(Element.Feuer, Element.Feuer));
            Assert.AreEqual(1f, KampfRegeln.Wirkung(Element.Normal, Element.Wasser));
        }

        [Test]
        public void ReichweiteZaehltNurImKegel()
        {
            var vorn = Vector3.forward;
            Assert.IsTrue(KampfRegeln.InReichweite(Vector3.zero, vorn, new Vector3(0, 0, 5), 6.5f, 28f));
            Assert.IsFalse(KampfRegeln.InReichweite(Vector3.zero, vorn, new Vector3(0, 0, 7), 6.5f, 28f));
            Assert.IsFalse(KampfRegeln.InReichweite(Vector3.zero, vorn, new Vector3(5, 0, 1), 6.5f, 28f));
            // Höhe zählt nicht
            Assert.IsTrue(KampfRegeln.InReichweite(Vector3.zero, vorn, new Vector3(0, 3, 5), 6.5f, 28f));
        }

        [Test]
        public void SchadenRechnetAllesEin()
        {
            Assert.AreEqual(22, KampfRegeln.Schaden(22, 1f, false, false, false, 1f));
            Assert.AreEqual(20, KampfRegeln.Schaden(8, 2f, true, false, false, 1f));
            Assert.AreEqual(4, KampfRegeln.Schaden(10, 1f, false, true, false, 1f));
            Assert.AreEqual(1, KampfRegeln.Schaden(1, 0.5f, false, true, false, 0.9f));
        }

        [Test]
        public void ArenaHaeltPunkteDrinnen()
        {
            var p = KampfRegeln.InArena(new Vector3(10, 2, 0), 6f);
            Assert.AreEqual(6f, p.x, 1e-4f);
            Assert.AreEqual(0f, p.y);
            var q = KampfRegeln.InArena(new Vector3(1, 0, 1), 6f);
            Assert.AreEqual(1f, q.x, 1e-4f);
        }

        [Test]
        public void BlickTrifftDenBoden()
        {
            Assert.IsTrue(KampfRegeln.BodenPunkt(new Ray(new Vector3(0, 1.6f, 0), new Vector3(0, -1, 1).normalized), 0f, out var p));
            Assert.AreEqual(1.6f, p.z, 1e-4f);
            Assert.IsFalse(KampfRegeln.BodenPunkt(new Ray(Vector3.zero, Vector3.up), 0f, out _));
        }
    }
}
