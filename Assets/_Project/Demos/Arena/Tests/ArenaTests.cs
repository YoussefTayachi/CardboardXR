using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Demos.Arena.Tests
{
    public class ArenaTests
    {
        [Test]
        public void SitzplaetzeLiegenAufDenRaengenUndSchauenZurMitte()
        {
            var plaetze = ArenaBau.Sitzplaetze(24, 10.4f, 1.2f, 0.75f, 4);
            Assert.AreEqual(24, plaetze.Count);
            foreach (var (pos, blick) in plaetze)
            {
                var r = new Vector2(pos.x, pos.z).magnitude;
                Assert.That(r, Is.InRange(10.4f, 10.4f + 4 * 1.2f));
                Assert.That(pos.y, Is.InRange(1.2f, 1.2f + 3 * 0.75f + 0.01f));
                var zurMitte = new Vector3(-pos.x, 0f, -pos.z).normalized;
                Assert.That(Vector3.Angle(blick * Vector3.forward, zurMitte), Is.LessThan(0.5f));
            }
            Assert.AreEqual(0, ArenaBau.Sitzplaetze(0, 10f, 1f, 1f, 4).Count);
        }
    }
}
