using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Demos.Kampf.Tests
{
    public class KampfSteuerungTests
    {
        [Test]
        public void Befehlswoerter_werden_erkannt()
        {
            Assert.AreEqual(Befehl.Feuer, KampfBefehle.Wort("feuer"));
            Assert.AreEqual(Befehl.Feuer, KampfBefehle.Wort("flammenwurf"));
            Assert.AreEqual(Befehl.Kratzer, KampfBefehle.Wort("kratzen"));
            Assert.AreEqual(Befehl.Ausweichen, KampfBefehle.Wort("weg"));
            Assert.AreEqual(Befehl.Ausweichen, KampfBefehle.Wort("ausweichen"));
            Assert.AreEqual(Befehl.Links, KampfBefehle.Wort("links"));
            Assert.AreEqual(Befehl.Zurueck, KampfBefehle.Wort("zurück"));
            Assert.AreEqual(Befehl.Angriff, KampfBefehle.Wort("los"));
            // kurze Wörter nur ganz
            Assert.AreEqual(Befehl.Keiner, KampfBefehle.Wort("wegen"));
            Assert.AreEqual(Befehl.Keiner, KampfBefehle.Wort("rand"));
            Assert.AreEqual(Befehl.Keiner, KampfBefehle.Wort("hallo"));
        }

        [Test]
        public void Wachsender_Satz_liefert_jeden_Befehl_nur_einmal()
        {
            var neu = new List<Befehl>();
            var ab = KampfBefehle.Lesen("Feuer", 0, neu);
            CollectionAssert.AreEqual(new[] { Befehl.Feuer }, neu);
            neu.Clear();
            ab = KampfBefehle.Lesen("Feuer und", ab, neu);
            Assert.IsEmpty(neu);
            neu.Clear();
            ab = KampfBefehle.Lesen("Feuer und Weg!", ab, neu);
            CollectionAssert.AreEqual(new[] { Befehl.Ausweichen }, neu);
            neu.Clear();
            KampfBefehle.Lesen("Feuer und Weg! Links", ab, neu);
            CollectionAssert.AreEqual(new[] { Befehl.Links }, neu);
        }

        [Test]
        public void Letztes_Wort_darf_noch_wachsen()
        {
            var neu = new List<Befehl>();
            var ab = KampfBefehle.Lesen("Fla", 0, neu);
            Assert.IsEmpty(neu);
            Assert.AreEqual(0, ab);
            ab = KampfBefehle.Lesen("Flammenwurf", ab, neu);
            CollectionAssert.AreEqual(new[] { Befehl.Feuer }, neu);
        }

        [Test]
        public void Ausweichen_geht_zur_Seite_mit_Platz()
        {
            // Echse rechts am Rand (x = 5), Gegner gerade vor ihr: sie weicht nach links (zur Mitte) aus
            var seite = KampfRegeln.AusweichSeite(new Vector3(5f, 0f, 2f), new Vector3(5f, 0f, -3f));
            Assert.Less(seite.x, -0.9f);
            Assert.AreEqual(0f, seite.y, 1e-4f);
        }

        static Quaternion Kopf(float nickGrad, float neigungGrad) => Quaternion.Euler(nickGrad, 0f, neigungGrad);

        [Test]
        public void Kopfneigung_hat_das_richtige_Vorzeichen()
        {
            Assert.Greater(KopfGesten.Neigung(Kopf(0f, 20f)), 15f);   // z positiv kippt nach links
            Assert.Greater(KopfGesten.Nick(Kopf(20f, 0f)), 15f);      // x positiv schaut nach unten
        }

        [Test]
        public void Schnelles_Kippen_ist_Ausweichen()
        {
            var k = new KopfGesten();
            var ergebnis = KopfGeste.Keine;
            for (var i = 0; i <= 10 && ergebnis == KopfGeste.Keine; i++)
                ergebnis = k.Schritt(i * 0.02f, Kopf(0f, -i * 2.5f));   // 25 Grad in 0,2 s nach rechts
            Assert.AreEqual(KopfGeste.NeigenRechts, ergebnis);
        }

        [Test]
        public void Langsames_Kippen_und_Umschauen_loesen_nichts_aus()
        {
            var k = new KopfGesten();
            for (var i = 0; i <= 100; i++)
            {
                var t = i * 0.02f;
                var drehen = Quaternion.Euler(0f, Mathf.Sin(t * 3f) * 60f, 0f);   // umschauen
                var langsam = Kopf(0f, t * 10f);                                   // 20 Grad in 2 s
                Assert.AreEqual(KopfGeste.Keine, k.Schritt(t, drehen * langsam));
            }
        }

        [Test]
        public void Nicken_ist_Angriff_runterschauen_nicht()
        {
            var k = new KopfGesten();
            var ergebnis = KopfGeste.Keine;
            // runter 20 Grad in 0,15 s, wieder hoch in 0,15 s
            for (var i = 0; i <= 15 && ergebnis == KopfGeste.Keine; i++)
            {
                var t = i * 0.02f;
                var nick = t < 0.15f ? t / 0.15f * 20f : Mathf.Max(0f, 20f - (t - 0.15f) / 0.15f * 20f);
                ergebnis = k.Schritt(t, Kopf(nick, 0f));
            }
            Assert.AreEqual(KopfGeste.Nicken, ergebnis);

            // schnell auf den Boden schauen und dort bleiben ist kein Nicken
            var k2 = new KopfGesten();
            for (var i = 0; i <= 50; i++)
            {
                var t = i * 0.02f;
                Assert.AreEqual(KopfGeste.Keine, k2.Schritt(t, Kopf(Mathf.Min(1f, t / 0.15f) * 30f, 0f)));
            }
        }
    }
}
