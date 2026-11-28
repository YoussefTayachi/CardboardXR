using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    public enum Element { Normal, Feuer, Wasser, Elektro }

    // Wie ein Angriff wirkt: Strahl aus dem Maul, Nahkampf (Schlag, Hieb, Sprung), Packen und
    // Werfen, Schutz (Panzer) oder Blitz von oben auf die Stelle des Gegners.
    public enum AngriffArt { Strahl, Nah, Wurf, Schutz, Donner }

    // Ein Angriff mit Stärke, Reichweite und Ansage. Längen in Arena-Einheiten (KampfRegeln.k_Massstab
    // macht daraus Meter), Zeiten in Sekunden. Kosten: Ausdauer, die er verbraucht. Wucht: wie leicht
    // er den Gegner umwirft (0 nie, 1 immer).
    public class Angriff
    {
        public readonly string Name;
        public readonly Element Typ;
        public readonly int Staerke;
        public readonly float Reichweite;
        public readonly float KegelGrad;   // halber Öffnungswinkel, in dem der Angriff trifft
        public readonly float Ansage;      // Zeit bis zum Treffer, das Ausweichfenster
        public readonly float Abklingzeit;
        public readonly AngriffArt Art;
        public readonly int Kosten;
        public readonly float Wucht;

        public Angriff(string name, Element typ, int staerke, float reichweite, float kegelGrad, float ansage, float abklingzeit,
            AngriffArt art = AngriffArt.Strahl, int kosten = 15, float wucht = 0f)
        {
            Name = name; Typ = typ; Staerke = staerke; Reichweite = reichweite; KegelGrad = kegelGrad; Ansage = ansage; Abklingzeit = abklingzeit;
            Art = art; Kosten = kosten; Wucht = wucht;
        }
    }

    // Eine Monsterart: Aussehen, Tempo, Ausdauer und genau vier Angriffe. Platz 0 ist der Fernangriff,
    // 1 der Nahkampf, 2 Wurf oder Schutz, 3 der Spezialangriff. So passen dieselben Befehle
    // (Feuer, Schlag, Wurf, Spezial) zu jedem Monster.
    public class MonsterArt
    {
        public string Name;          // Anzeigename
        public string Kurz;          // für Status und Panel
        public string Modell;        // Echse, Schildkroete, Frettchen
        public Element Typ;
        public float Groesse = 1.8f; // Arena-Einheiten
        public float Tempo = 4.5f;
        public int MaxAusdauer = 100;
        public float Erholung = 14f; // Ausdauer pro Sekunde in Ruhe
        public Vector3 MaulVersatz;  // vom Kopfknochen aus, in Figurengröße
        public Color Farbe;          // LED der Fackel und Randlicht
        public Angriff[] Angriffe;   // genau vier
    }

    // Die Regeln des Kampfs als reine Funktionen, damit sie ohne Gerät testbar sind.
    public static class KampfRegeln
    {
        // Eine Arena-Einheit in Metern im Zimmer: Die Arena hat 6 Einheiten Radius, also 1,44 m auf dem Boden.
        public const float k_Massstab = 0.24f;
        public const float k_ArenaRadius = 6f;

        // Feuer-Echse
        public static readonly Angriff Flammenwurf = new("Flammenwurf", Element.Feuer, 22, 6.5f, 28f, 0.55f, 2.2f, AngriffArt.Strahl, 18);
        public static readonly Angriff Kratzer = new("Krallenhieb", Element.Normal, 12, 2.4f, 50f, 0.3f, 0.9f, AngriffArt.Nah, 12, 0.35f);
        public static readonly Angriff Schleuderwurf = new("Schleuderwurf", Element.Normal, 20, 2.8f, 60f, 0.35f, 5f, AngriffArt.Wurf, 30, 1f);
        public static readonly Angriff Glutsturm = new("Glutsturm", Element.Feuer, 34, 7.5f, 40f, 1.1f, 9f, AngriffArt.Strahl, 40);
        // Wasser-Schildkröte
        public static readonly Angriff Wasserstrahl = new("Wasserstrahl", Element.Wasser, 7, 7f, 22f, 1.3f, 3.6f, AngriffArt.Strahl, 16);
        public static readonly Angriff Panzerstoss = new("Panzerstoß", Element.Normal, 10, 2.6f, 50f, 0.8f, 2.2f, AngriffArt.Nah, 16, 0.6f);
        public static readonly Angriff Panzerschutz = new("Panzerschutz", Element.Normal, 0, 0f, 0f, 0f, 7f, AngriffArt.Schutz, 15);
        public static readonly Angriff Flutwelle = new("Flutwelle", Element.Wasser, 20, 7f, 55f, 1.3f, 10f, AngriffArt.Strahl, 40, 0.5f);
        // Blitz-Frettchen
        public static readonly Angriff Funkenstrahl = new("Funkenstrahl", Element.Elektro, 16, 6f, 24f, 0.4f, 1.8f, AngriffArt.Strahl, 16);
        public static readonly Angriff Blitzsprung = new("Blitzsprung", Element.Elektro, 13, 5f, 40f, 0.35f, 1.6f, AngriffArt.Nah, 18, 0.5f);
        public static readonly Angriff Fesselwurf = new("Fesselwurf", Element.Normal, 18, 2.8f, 60f, 0.3f, 5f, AngriffArt.Wurf, 30, 1f);
        public static readonly Angriff Donnerkeil = new("Donnerkeil", Element.Elektro, 30, 9f, 180f, 1.0f, 9f, AngriffArt.Donner, 40, 0.7f);

        public static readonly Angriff Ausweichen = new("Ausweichen", Element.Normal, 0, 0f, 0f, 0f, 1.1f, AngriffArt.Schutz, 15);

        public static readonly MonsterArt Echse = new()
        {
            Name = "Feuer-Echse", Kurz = "Echse", Modell = "Echse", Typ = Element.Feuer, Groesse = 1.9f, Tempo = 5f,
            MaxAusdauer = 100, Erholung = 14f, MaulVersatz = new Vector3(0f, 0.12f, 0.34f), Farbe = new Color(1f, 0.35f, 0.05f),
            Angriffe = new[] { Flammenwurf, Kratzer, Schleuderwurf, Glutsturm },
        };
        public static readonly MonsterArt Schildkroete = new()
        {
            Name = "Wasser-Schildkröte", Kurz = "Schildkröte", Modell = "Schildkroete", Typ = Element.Wasser, Groesse = 1.8f, Tempo = 3.6f,
            MaxAusdauer = 120, Erholung = 10f, MaulVersatz = new Vector3(0f, 0.04f, 0.26f), Farbe = new Color(0.1f, 0.5f, 1f),
            Angriffe = new[] { Wasserstrahl, Panzerstoss, Panzerschutz, Flutwelle },
        };
        public static readonly MonsterArt Frettchen = new()
        {
            Name = "Blitz-Frettchen", Kurz = "Frettchen", Modell = "Frettchen", Typ = Element.Elektro, Groesse = 1.6f, Tempo = 6.2f,
            MaxAusdauer = 90, Erholung = 18f, MaulVersatz = new Vector3(0f, 0.06f, 0.3f), Farbe = new Color(0.2f, 0.95f, 1f),
            Angriffe = new[] { Funkenstrahl, Blitzsprung, Fesselwurf, Donnerkeil },
        };
        // Reihenfolge = Wahl im Panel; der Gegner ist immer der nächste (Echse gegen Schildkröte usw.)
        public static readonly MonsterArt[] Alle = { Echse, Schildkroete, Frettchen };

        // Wasser schlägt Feuer, Elektro schlägt Wasser, gleiche Elemente wirken schwach.
        public static float Wirkung(Element angriff, Element ziel)
        {
            if (angriff == Element.Wasser && ziel == Element.Feuer) return 2f;
            if (angriff == Element.Elektro && ziel == Element.Wasser) return 2f;
            if (angriff == Element.Feuer && ziel == Element.Wasser) return 0.5f;
            if (angriff != Element.Normal && angriff == ziel) return 0.5f;
            return 1f;
        }

        // ---------- Ausdauer ----------
        // Jeder Angriff und jedes Ausweichen kostet Ausdauer. Wer weniger als 40 % der Kosten übrig hat,
        // kann es nicht. Fällt sie auf null, ist das Monster erschöpft: es steht kurz keuchend still.
        // Sie kommt in Ruhe zurück, beim Laufen nur halb so schnell, während eines Angriffs gar nicht.
        public const float k_ErschoepftDauer = 1.6f;

        public static bool KannBezahlen(float ausdauer, int kosten) => kosten <= 0 || ausdauer + 1e-3f >= kosten * 0.4f;

        public static float Erholen(float ausdauer, int max, float rate, float dt, bool laeuft, bool beschaeftigt)
        {
            if (beschaeftigt) return ausdauer;
            return Mathf.Min(max, ausdauer + rate * (laeuft ? 0.5f : 1f) * dt);
        }

        // Müde Monster werden langsamer: unter 30 % sinkt das Tempo bis auf 55 %.
        public static float TempoFaktor(float anteil) => anteil >= 0.3f ? 1f : Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(anteil / 0.3f));

        // Ob ein Treffer umwirft: Wucht mal (0,6 plus wie müde das Ziel ist). Würfe (Wucht 1) immer.
        public static bool Umwerfen(float wucht, float zielAnteil, float zufall)
        {
            if (wucht <= 0f) return false;
            if (wucht >= 1f) return true;
            var chance = Mathf.Clamp01(wucht * (0.6f + (1f - Mathf.Clamp01(zielAnteil))));
            return zufall < chance;
        }

        // Wo ein geworfenes Monster landet: in Wurfrichtung weite Einheiten weiter, aber in der Arena.
        public static Vector3 Landepunkt(Vector3 werfer, Vector3 richtung, float weite)
        {
            richtung.y = 0f;
            if (richtung.sqrMagnitude < 1e-6f) richtung = Vector3.forward;
            return InArena(werfer + richtung.normalized * weite, k_ArenaRadius - 0.4f);
        }

        // Ob das Ziel im Kegel vor dem Angreifer liegt, flach auf dem Boden gemessen.
        public static bool InReichweite(Vector3 angreifer, Vector3 blick, Vector3 ziel, float reichweite, float kegelGrad)
        {
            var zu = ziel - angreifer; zu.y = 0f;
            blick.y = 0f;
            if (zu.magnitude > reichweite) return false;
            if (zu.sqrMagnitude < 1e-6f) return true;
            return Vector3.Angle(blick, zu) <= kegelGrad;
        }

        // Schaden: Stärke mal Wirkung, 25 % mehr mit eigenem Element, Panzer fängt 65 % ab,
        // Volltreffer 50 % mehr, zufall streut zwischen 0,9 und 1,1. Mindestens 1.
        public static int Schaden(int staerke, float wirkung, bool eigenesElement, bool panzer, bool volltreffer, float zufall)
        {
            var wert = staerke * wirkung * (eigenesElement ? 1.25f : 1f) * (panzer ? 0.35f : 1f) * (volltreffer ? 1.5f : 1f) * zufall;
            return Mathf.Max(1, Mathf.RoundToInt(wert));
        }

        // Ausweichen quer zur Linie vom Angreifer, zu der Seite, die mehr Platz in der Arena lässt.
        public static Vector3 AusweichSeite(Vector3 ich, Vector3 angreifer)
        {
            var zu = ich - angreifer; zu.y = 0f;
            if (zu.sqrMagnitude < 1e-6f) zu = Vector3.forward;
            var quer = Vector3.Cross(Vector3.up, zu.normalized);
            var a = (ich + quer * 2.5f); a.y = 0f;
            var b = (ich - quer * 2.5f); b.y = 0f;
            return a.magnitude <= b.magnitude ? quer : -quer;
        }

        // Hält einen Punkt in der runden Arena, auf dem Boden.
        public static Vector3 InArena(Vector3 punkt, float radius)
        {
            var flach = new Vector2(punkt.x, punkt.z);
            if (flach.magnitude > radius) flach = flach.normalized * radius;
            return new Vector3(flach.x, 0f, flach.y);
        }

        // Wo ein Blickstrahl den Boden in Höhe hoehe trifft; false, wenn er nicht nach unten zeigt.
        public static bool BodenPunkt(Ray strahl, float hoehe, out Vector3 punkt)
        {
            punkt = default;
            if (strahl.direction.y > -1e-4f) return false;
            var t = (hoehe - strahl.origin.y) / strahl.direction.y;
            if (t < 0f) return false;
            punkt = strahl.origin + strahl.direction * t;
            return true;
        }

        // Der Gegner zu einem Spielermonster: das nächste in der Liste.
        public static MonsterArt GegnerZu(MonsterArt spieler)
        {
            var i = System.Array.IndexOf(Alle, spieler);
            return Alle[(i + 1 + Alle.Length) % Alle.Length];
        }
    }
}
