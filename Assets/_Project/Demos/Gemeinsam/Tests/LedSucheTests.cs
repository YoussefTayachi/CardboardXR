using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Demos.Gemeinsam.Tests
{
    public class LedSucheTests
    {
        static byte[] Bild(int b, int h, Color32 grund)
        {
            var a = new byte[b * h * 4];
            for (var i = 0; i < b * h; i++) { a[i * 4] = grund.r; a[i * 4 + 1] = grund.g; a[i * 4 + 2] = grund.b; a[i * 4 + 3] = 255; }
            return a;
        }

        static void Fleck(byte[] a, int b, int cx, int cy, int r, Color32 c)
        {
            for (var y = cy - r; y <= cy + r; y++)
                for (var x = cx - r; x <= cx + r; x++)
                {
                    var i = (y * b + x) * 4;
                    a[i] = c.r; a[i + 1] = c.g; a[i + 2] = c.b;
                }
        }

        [Test]
        public void FindetMagentaPunkt()
        {
            var a = Bild(320, 240, new Color32(90, 80, 70, 255));
            Fleck(a, 320, 200, 60, 2, new Color32(250, 40, 230, 255));
            Assert.IsTrue(LedSuche.Finde(a, 320, 240, out var m, out var n));
            Assert.AreEqual(25, n);
            Assert.That(Vector2.Distance(m, new Vector2(200, 60)), Is.LessThan(0.01f));
        }

        [Test]
        public void IgnoriertFarbenUndFlaechen()
        {
            // rote, orange und weiße Lampe sind keine LED
            Assert.IsFalse(LedSuche.IstLed(255, 120, 30));
            Assert.IsFalse(LedSuche.IstLed(255, 255, 255));
            Assert.IsFalse(LedSuche.IstLed(220, 30, 40));
            Assert.IsTrue(LedSuche.IstLed(255, 30, 220));
            // eine große magentafarbene Fläche (Kissen) ist keine LED
            var a = Bild(320, 240, new Color32(90, 80, 70, 255));
            Fleck(a, 320, 160, 120, 20, new Color32(230, 40, 200, 255));
            Assert.IsFalse(LedSuche.Finde(a, 320, 240, out _, out _));
            // zwei Punkte weit auseinander: zu verstreut
            var c = Bild(320, 240, new Color32(90, 80, 70, 255));
            Fleck(c, 320, 20, 20, 1, new Color32(250, 40, 230, 255));
            Fleck(c, 320, 300, 220, 1, new Color32(250, 40, 230, 255));
            Assert.IsFalse(LedSuche.Finde(c, 320, 240, out _, out _));
        }

        [Test]
        public void StrahlAusDerBildmitteZeigtNachVorn()
        {
            var r = LedSuche.Strahl(new Vector2(160, 120), new Vector2(250, 250), new Vector2(160, 120), Vector2.right, Vector2.down);
            Assert.That(Vector3.Angle(r, Vector3.forward), Is.LessThan(0.01f));
            // rechts im Bild ist rechts, oben im Bild (kleines y, Bild-y zeigt nach unten) ist oben
            var rechts = LedSuche.Strahl(new Vector2(260, 120), new Vector2(250, 250), new Vector2(160, 120), Vector2.right, Vector2.down);
            Assert.That(rechts.x, Is.GreaterThan(0.3f));
            var oben = LedSuche.Strahl(new Vector2(160, 20), new Vector2(250, 250), new Vector2(160, 120), Vector2.right, Vector2.down);
            Assert.That(oben.y, Is.GreaterThan(0.3f));
        }

        static List<(float, Vector3)> Weg(float vonGrad, float bisGrad, float dauer, bool waagrecht = true)
        {
            var l = new List<(float, Vector3)>();
            for (var i = 0; i <= 6; i++)
            {
                var g = Mathf.Lerp(vonGrad, bisGrad, i / 6f);
                var q = waagrecht ? Quaternion.Euler(0f, g, 0f) : Quaternion.Euler(-g, 0f, 0f);
                l.Add((i * dauer / 6f, q * Vector3.forward));
            }
            return l;
        }

        [Test]
        public void ErkenntWischen()
        {
            Assert.AreEqual(Wisch.Rechts, LedSuche.Erkenne(Weg(-10f, 15f, 0.2f), Vector3.right, Vector3.up, out _));
            Assert.AreEqual(Wisch.Links, LedSuche.Erkenne(Weg(10f, -15f, 0.2f), Vector3.right, Vector3.up, out _));
            Assert.AreEqual(Wisch.Hoch, LedSuche.Erkenne(Weg(-5f, 20f, 0.2f, false), Vector3.right, Vector3.up, out _));
            // langsam ist kein Wischen
            Assert.AreEqual(Wisch.Keiner, LedSuche.Erkenne(Weg(-10f, 15f, 1.5f), Vector3.right, Vector3.up, out _));
            // kleine Bewegung ist kein Wischen
            Assert.AreEqual(Wisch.Keiner, LedSuche.Erkenne(Weg(0f, 5f, 0.1f), Vector3.right, Vector3.up, out _));
        }
    }
}
