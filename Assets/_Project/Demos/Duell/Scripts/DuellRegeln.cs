using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    public enum Element { Feuer, Erde }

    // Alle Techniken beider Seiten. Spieler: Funke, Flammenwurf, Felsstoss, Steinfaust, Steinwand.
    // Felsgeist (Computer): Feuerball, Felswurf, Erdwelle, Steinwand.
    public enum Technik { Funke, Flammenwurf, Felsstoss, Steinfaust, Steinwand, Feuerball, Felswurf, Erdwelle }

    public readonly struct Werte
    {
        public readonly Technik Technik;
        public readonly Element Element;
        public readonly float Kosten;     // Kraft
        public readonly int Schaden;
        public readonly float Tempo;      // m/s
        public readonly float Radius;     // m, Trefferkugel
        public readonly bool AmBoden;     // läuft über den Boden statt durch die Luft

        public Werte(Technik t, Element e, float kosten, int schaden, float tempo, float radius, bool amBoden)
        {
            Technik = t; Element = e; Kosten = kosten; Schaden = schaden; Tempo = tempo; Radius = radius; AmBoden = amBoden;
        }
    }

    // Die Regeln des Elementduells als reine Funktionen, alles in Metern und Sekunden in der Welt.
    public static class DuellRegeln
    {
        public const int k_Leben = 100;
        public const float k_KraftMax = 100f;
        public const float k_KraftProSekunde = 16f;
        public const int k_SiegeZumGewinn = 2;
        public const int k_WandHaelt = 2;            // Treffer, bis eine Wand bricht
        public const float k_WandDauer = 2.6f;       // s
        public const float k_ZielhilfeWinkel = 28f;  // Grad, so weit darf der Blick neben dem Gegner liegen
        public const float k_SpielerRadius = 0.2f;   // m, Körper als Kapsel vom Kopf bis zum Boden
        public const float k_GegnerRadius = 0.32f;

        public static Werte Von(Technik t) => t switch
        {
            Technik.Funke => new Werte(t, Element.Feuer, 12f, 8, 11f, 0.12f, false),
            Technik.Flammenwurf => new Werte(t, Element.Feuer, 30f, 20, 9.5f, 0.22f, false),
            Technik.Felsstoss => new Werte(t, Element.Erde, 30f, 18, 5.5f, 0.25f, true),
            Technik.Steinfaust => new Werte(t, Element.Erde, 20f, 14, 11f, 0.18f, false),
            Technik.Steinwand => new Werte(t, Element.Erde, 25f, 0, 0f, 0f, true),
            Technik.Feuerball => new Werte(t, Element.Feuer, 0f, 10, 6.5f, 0.16f, false),
            Technik.Felswurf => new Werte(t, Element.Erde, 0f, 14, 7.5f, 0.2f, false),
            Technik.Erdwelle => new Werte(t, Element.Erde, 0f, 16, 4.8f, 0.22f, true),
            _ => new Werte(t, Element.Feuer, 0f, 0, 0f, 0f, false),
        };

        public static float Auffuellen(float kraft, float dt) => Mathf.Min(k_KraftMax, kraft + k_KraftProSekunde * dt);

        public static bool Bezahlbar(float kraft, Technik t) => kraft >= Von(t).Kosten;

        // Abstand eines Punkts zur Strecke a bis b.
        public static float AbstandZuStrecke(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            var l = ab.sqrMagnitude;
            if (l < 1e-8f) return Vector3.Distance(p, a);
            var t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / l);
            return Vector3.Distance(p, a + ab * t);
        }

        // Trifft eine Kugel (Mitte p, Radius r) die Kapsel von unten bis oben mit Radius kr?
        public static bool TrifftKapsel(Vector3 p, float r, Vector3 unten, Vector3 oben, float kr) =>
            AbstandZuStrecke(p, unten, oben) <= r + kr;

        // Was passiert, wenn zwei Geschosse sich treffen. true: das erste fliegt weiter.
        // Fels schlägt kleines Feuer, großes Feuer und Fels zerstören sich gegenseitig,
        // großes Feuer frisst kleines, Gleiches gegen Gleiches löscht sich.
        public static bool UeberlebtBegegnung(Technik ich, Technik anderes)
        {
            var a = Von(ich).Element; var b = Von(anderes).Element;
            if (a == b) return Staerke(ich) > Staerke(anderes);
            if (a == Element.Erde) return Staerke(anderes) < 2;  // Fels gegen kleines Feuer
            return false;                                         // Feuer gegen Fels verliert immer
        }

        // 1 für kleine Geschosse, 2 für große.
        public static int Staerke(Technik t) => t is Technik.Flammenwurf or Technik.Felsstoss or Technik.Erdwelle or Technik.Felswurf ? 2 : 1;

        // Wie viele Treffer ein Geschoss an einer Wand zählt.
        public static int WandTreffer(Technik t) => Staerke(t);

        // Zielhilfe: liegt der Gegner nah genug am Blick, fliegt das Geschoss genau auf ihn, sonst geradeaus.
        public static Vector3 Zielrichtung(Vector3 start, Vector3 blick, Vector3 ziel, float winkel = k_ZielhilfeWinkel)
        {
            var zuZiel = ziel - start;
            if (zuZiel.sqrMagnitude < 1e-6f) return blick.normalized;
            return Vector3.Angle(blick, zuZiel) <= winkel ? zuZiel.normalized : blick.normalized;
        }

        // Schaden mit kleiner Streuung (0,9 bis 1,1) und Volltreffer (wurf unter 0,1 gibt 50 % mehr).
        public static int Schaden(Technik t, float streuung, float wurf)
        {
            var s = Von(t).Schaden * Mathf.Clamp(streuung, 0.9f, 1.1f) * (wurf < 0.1f ? 1.5f : 1f);
            return Mathf.Max(1, Mathf.RoundToInt(s));
        }

        public static bool IstVolltreffer(float wurf) => wurf < 0.1f;

        // Kombo: jeder weitere Treffer in Folge macht 10 % mehr Schaden, höchstens 50 %.
        public static float KomboFaktor(int kombo) => 1f + Mathf.Clamp(kombo - 1, 0, 5) * 0.1f;
        public const float k_KomboZeit = 3f;   // s, so lange hält eine Kombo

        // Schnittpunkt eines Strahls mit dem Boden in der Höhe hoehe.
        public static bool BodenPunkt(Ray strahl, float hoehe, out Vector3 punkt)
        {
            punkt = default;
            if (strahl.direction.y > -0.05f) return false;
            var t = (hoehe - strahl.origin.y) / strahl.direction.y;
            if (t <= 0f) return false;
            punkt = strahl.origin + strahl.direction * t;
            return true;
        }

        // Wer hat das Duell gewonnen? 1 Spieler, -1 Gegner, 0 noch offen.
        public static int Duellsieger(int siegeSpieler, int siegeGegner) =>
            siegeSpieler >= k_SiegeZumGewinn ? 1 : siegeGegner >= k_SiegeZumGewinn ? -1 : 0;
    }
}
