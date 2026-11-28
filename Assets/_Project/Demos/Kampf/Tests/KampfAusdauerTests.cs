using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Demos.Kampf.Tests
{
    public class KampfAusdauerTests
    {
        [Test]
        public void Jedes_Monster_hat_vier_Angriffe_in_fester_Ordnung()
        {
            foreach (var m in KampfRegeln.Alle)
            {
                Assert.AreEqual(4, m.Angriffe.Length, m.Name);
                Assert.AreEqual(AngriffArt.Strahl, m.Angriffe[0].Art, m.Name + " Platz 0 ist der Fernangriff");
                Assert.AreEqual(AngriffArt.Nah, m.Angriffe[1].Art, m.Name + " Platz 1 ist der Nahkampf");
                Assert.That(m.Angriffe[2].Art == AngriffArt.Wurf || m.Angriffe[2].Art == AngriffArt.Schutz, m.Name);
                Assert.Greater(m.Angriffe[3].Kosten, m.Angriffe[0].Kosten, m.Name + " Spezial kostet mehr");
                Assert.Greater(m.Angriffe[1].Wucht, 0f, m.Name + " Nahkampf kann umwerfen");
            }
        }

        [Test]
        public void Gegner_ist_immer_ein_anderes_Monster()
        {
            Assert.AreEqual(KampfRegeln.Schildkroete, KampfRegeln.GegnerZu(KampfRegeln.Echse));
            foreach (var m in KampfRegeln.Alle) Assert.AreNotEqual(m, KampfRegeln.GegnerZu(m));
        }

        [Test]
        public void Elektro_ist_stark_gegen_Wasser()
        {
            Assert.AreEqual(2f, KampfRegeln.Wirkung(Element.Elektro, Element.Wasser));
            Assert.AreEqual(0.5f, KampfRegeln.Wirkung(Element.Elektro, Element.Elektro));
            Assert.AreEqual(1f, KampfRegeln.Wirkung(Element.Elektro, Element.Feuer));
            Assert.AreEqual(1f, KampfRegeln.Wirkung(Element.Wasser, Element.Elektro));
        }

        [Test]
        public void Ausdauer_reicht_ab_vierzig_Prozent_der_Kosten()
        {
            Assert.IsTrue(KampfRegeln.KannBezahlen(12f, 30));
            Assert.IsFalse(KampfRegeln.KannBezahlen(11f, 30));
            Assert.IsTrue(KampfRegeln.KannBezahlen(0f, 0));
        }

        [Test]
        public void Ausdauer_kommt_in_Ruhe_schneller_zurueck_als_beim_Laufen()
        {
            Assert.AreEqual(64f, KampfRegeln.Erholen(50f, 100, 14f, 1f, false, false), 1e-4f);
            Assert.AreEqual(57f, KampfRegeln.Erholen(50f, 100, 14f, 1f, true, false), 1e-4f);
            Assert.AreEqual(50f, KampfRegeln.Erholen(50f, 100, 14f, 1f, false, true), 1e-4f);
            Assert.AreEqual(100f, KampfRegeln.Erholen(95f, 100, 14f, 1f, false, false), 1e-4f);
        }

        [Test]
        public void Muede_Monster_werden_langsamer()
        {
            Assert.AreEqual(1f, KampfRegeln.TempoFaktor(0.8f));
            Assert.AreEqual(1f, KampfRegeln.TempoFaktor(0.3f), 1e-4f);
            Assert.AreEqual(0.55f, KampfRegeln.TempoFaktor(0f), 1e-4f);
            Assert.Less(KampfRegeln.TempoFaktor(0.1f), KampfRegeln.TempoFaktor(0.2f));
        }

        [Test]
        public void Umwerfen_haengt_an_Wucht_und_Muedigkeit()
        {
            Assert.IsFalse(KampfRegeln.Umwerfen(0f, 0f, 0f));
            Assert.IsTrue(KampfRegeln.Umwerfen(1f, 1f, 0.99f));         // Wurf wirft immer
            // Wucht 0,35: frisch 21 %, ganz müde 56 %
            Assert.IsFalse(KampfRegeln.Umwerfen(0.35f, 1f, 0.25f));
            Assert.IsTrue(KampfRegeln.Umwerfen(0.35f, 0f, 0.5f));
        }

        [Test]
        public void Geworfene_landen_in_der_Arena()
        {
            var p = KampfRegeln.Landepunkt(new Vector3(0f, 0f, 3f), Vector3.forward, 5.5f);
            Assert.LessOrEqual(new Vector2(p.x, p.z).magnitude, KampfRegeln.k_ArenaRadius - 0.4f + 1e-4f);
            Assert.Greater(p.z, 3f);
            var q = KampfRegeln.Landepunkt(Vector3.zero, Vector3.right, 3f);
            Assert.AreEqual(3f, q.x, 1e-4f);
        }

        [Test]
        public void Neue_Befehlswoerter()
        {
            Assert.AreEqual(Befehl.Wurf, KampfBefehle.Wort("wurf"));
            Assert.AreEqual(Befehl.Wurf, KampfBefehle.Wort("werfen"));
            Assert.AreEqual(Befehl.Wurf, KampfBefehle.Wort("pack"));
            Assert.AreEqual(Befehl.Wurf, KampfBefehle.Wort("schleuderwurf"));
            Assert.AreEqual(Befehl.Kratzer, KampfBefehle.Wort("faust"));
            Assert.AreEqual(Befehl.Kratzer, KampfBefehle.Wort("blitzsprung"));
            Assert.AreEqual(Befehl.Feuer, KampfBefehle.Wort("blitz"));
            Assert.AreEqual(Befehl.Feuer, KampfBefehle.Wort("funkenstrahl"));
            Assert.AreEqual(Befehl.Spezial, KampfBefehle.Wort("donnerkeil"));
            Assert.AreEqual(Befehl.Kratzer, KampfBefehle.Wort("panzerstoß"));
            Assert.AreEqual(Befehl.Wurf, KampfBefehle.Wort("panzerschutz"));
        }
    }
}
