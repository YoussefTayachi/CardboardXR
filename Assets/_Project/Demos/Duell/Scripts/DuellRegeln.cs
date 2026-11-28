using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Jeder Kämpfer beherrscht genau ein Element und dessen vier Techniken.
    public enum Element { Feuer, Erde, Blitz }

    public enum Technik
    {
        // Feuer
        Funke, Drache, Feuerwelle, Flammenschild,
        // Erde
        Steinfaust, Stachelwelle, Felssaeule, Steinwand,
        // Blitz
        Blitzstrahl, Kugelblitz, Donnerschlag, Blitzschild,
    }

    // Wie eine Technik wirkt: fliegt (Geschoss), läuft am Boden (Welle), schlägt nach einer Ansage an
    // der Stelle des Gegners ein (Einschlag) oder steht als Schild vor dem Wirkenden.
    public enum Art { Geschoss, Welle, Einschlag, Schild }

    // Was der Spieler mit dem Körper gemacht hat.
    public enum Signal { Schnipsen, Doppelschnipsen, Stoss, Faustschlag, Stampfen, OffeneHand, Zeigen, HandHoch, FackelKurz, FackelDoppelt, FackelLang }

    public readonly struct Werte
    {
        public readonly Technik Technik;
        public readonly Element Element;
        public readonly Art Art;
        public readonly float Kosten;     // Kraft
        public readonly int Schaden;
        public readonly float Tempo;      // m/s (Einschlag: Ansage in s)
        public readonly float Radius;     // m, Trefferkugel oder Einschlagkreis

        public Werte(Technik t, Element e, Art a, float kosten, int schaden, float tempo, float radius)
        {
            Technik = t; Element = e; Art = a; Kosten = kosten; Schaden = schaden; Tempo = tempo; Radius = radius;
        }

        public bool AmBoden => Art == Art.Welle;
    }

    // Die Regeln des Elementduells als reine Funktionen, alles in Metern und Sekunden.
    public static class DuellRegeln
    {
        public const int k_Leben = 100;
        public const float k_KraftMax = 100f;
        public const float k_KraftProSekunde = 16f;
        public const int k_SiegeZumGewinn = 2;
        public const int k_WandHaelt = 2;            // Treffer, bis ein Schild bricht
        public const float k_WandDauer = 2.6f;       // s
        public const float k_ZielhilfeWinkel = 28f;  // Grad, so weit darf der Blick neben dem Gegner liegen
        public const float k_SpielerRadius = 0.2f;   // m, Körper als Kapsel vom Kopf bis zum Boden
        public const float k_GegnerRadius = 0.32f;
        public const float k_KomboZeit = 3f;         // s, so lange hält eine Kombo

        public static Werte Von(Technik t) => t switch
        {
            Technik.Funke => new Werte(t, Element.Feuer, Art.Geschoss, 10f, 8, 9f, 0.13f),
            Technik.Drache => new Werte(t, Element.Feuer, Art.Geschoss, 30f, 22, 5.8f, 0.35f),
            Technik.Feuerwelle => new Werte(t, Element.Feuer, Art.Welle, 26f, 16, 4.6f, 0.3f),
            Technik.Flammenschild => new Werte(t, Element.Feuer, Art.Schild, 25f, 0, 0f, 0f),
            Technik.Steinfaust => new Werte(t, Element.Erde, Art.Geschoss, 18f, 14, 8.5f, 0.18f),
            Technik.Stachelwelle => new Werte(t, Element.Erde, Art.Welle, 28f, 18, 4.3f, 0.25f),
            Technik.Felssaeule => new Werte(t, Element.Erde, Art.Einschlag, 30f, 22, 1.1f, 0.6f),
            Technik.Steinwand => new Werte(t, Element.Erde, Art.Schild, 25f, 0, 0f, 0f),
            Technik.Blitzstrahl => new Werte(t, Element.Blitz, Art.Geschoss, 15f, 10, 22f, 0.12f),
            Technik.Kugelblitz => new Werte(t, Element.Blitz, Art.Geschoss, 22f, 16, 5f, 0.22f),
            Technik.Donnerschlag => new Werte(t, Element.Blitz, Art.Einschlag, 32f, 24, 1f, 0.65f),
            Technik.Blitzschild => new Werte(t, Element.Blitz, Art.Schild, 25f, 0, 0f, 0f),
            _ => new Werte(t, Element.Feuer, Art.Geschoss, 0f, 0, 0f, 0f),
        };

        // Die vier Techniken eines Elements.
        public static Technik[] Techniken(Element e) => e switch
        {
            Element.Feuer => new[] { Technik.Funke, Technik.Drache, Technik.Feuerwelle, Technik.Flammenschild },
            Element.Erde => new[] { Technik.Steinfaust, Technik.Stachelwelle, Technik.Felssaeule, Technik.Steinwand },
            _ => new[] { Technik.Blitzstrahl, Technik.Kugelblitz, Technik.Donnerschlag, Technik.Blitzschild },
        };

        public static Technik Schild(Element e) => e switch
        {
            Element.Feuer => Technik.Flammenschild,
            Element.Erde => Technik.Steinwand,
            _ => Technik.Blitzschild,
        };

        // Welche Bewegung welche Technik auslöst. null: diese Bewegung hat das Element nicht.
        // Feuer: Schnipsen Funke, zweimal schnell Schnipsen oder Schnipsen und Stoß Drache, Stampfen Feuerwelle.
        // Erde: Faust nach vorn Steinfaust, Stampfen Stachelwelle, Hand hochreißen Felssäule.
        // Blitz: Zeigen Blitzstrahl, Schnipsen Kugelblitz, Stampfen Donnerschlag.
        // Offene Hand ist bei allen der Schild.
        public static Technik? Zuordnung(Element e, Signal s)
        {
            if (s == Signal.OffeneHand) return Schild(e);
            // VR-Fackel: kurz die erste, doppelt die zweite, lang (wie Aufladen) die dritte Technik
            if (s == Signal.FackelKurz) return Techniken(e)[0];
            if (s == Signal.FackelDoppelt) return Techniken(e)[1];
            if (s == Signal.FackelLang) return Techniken(e)[2];
            switch (e)
            {
                case Element.Feuer:
                    if (s == Signal.Schnipsen) return Technik.Funke;
                    if (s is Signal.Doppelschnipsen or Signal.Stoss) return Technik.Drache;
                    if (s == Signal.Stampfen) return Technik.Feuerwelle;
                    return null;
                case Element.Erde:
                    if (s == Signal.Faustschlag) return Technik.Steinfaust;
                    if (s == Signal.Stampfen) return Technik.Stachelwelle;
                    if (s == Signal.HandHoch) return Technik.Felssaeule;
                    return null;
                default:
                    if (s == Signal.Zeigen) return Technik.Blitzstrahl;
                    if (s == Signal.Schnipsen) return Technik.Kugelblitz;
                    if (s == Signal.Stampfen) return Technik.Donnerschlag;
                    return null;
            }
        }

        public static string Name(Technik t) => t switch
        {
            Technik.Funke => "Funkenschlag",
            Technik.Drache => "Feuerdrache",
            Technik.Feuerwelle => "Feuerwelle",
            Technik.Flammenschild => "Flammenschild",
            Technik.Steinfaust => "Steinfaust",
            Technik.Stachelwelle => "Stachelwelle",
            Technik.Felssaeule => "Felssäule",
            Technik.Steinwand => "Steinwand",
            Technik.Blitzstrahl => "Blitzstrahl",
            Technik.Kugelblitz => "Kugelblitz",
            Technik.Donnerschlag => "Donnerschlag",
            Technik.Blitzschild => "Blitzschild",
            _ => t.ToString(),
        };

        // Große Techniken bekommen einen Moment Zeitlupe und eine große Druckwelle beim Wirken.
        public static bool IstGross(Technik t) => t is Technik.Drache or Technik.Feuerwelle or Technik.Stachelwelle
            or Technik.Felssaeule or Technik.Kugelblitz or Technik.Donnerschlag;

        public static string Name(Element e) => e switch { Element.Feuer => "Feuer", Element.Erde => "Erde", _ => "Blitz" };

        // Farbe des Elements für Anzug, Randlicht und Anzeigen.
        public static Color Farbe(Element e) => e switch
        {
            Element.Feuer => new Color(1f, 0.45f, 0.12f),
            Element.Erde => new Color(0.75f, 0.55f, 0.3f),
            _ => new Color(0.45f, 0.75f, 1f),
        };

        public static float Auffuellen(float kraft, float dt) => Mathf.Min(k_KraftMax, kraft + k_KraftProSekunde * dt);

        public static bool Bezahlbar(float kraft, Technik t) => kraft >= Von(t).Kosten;

        public static float AbstandZuStrecke(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            var l = ab.sqrMagnitude;
            if (l < 1e-8f) return Vector3.Distance(p, a);
            var t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / l);
            return Vector3.Distance(p, a + ab * t);
        }

        public static bool TrifftKapsel(Vector3 p, float r, Vector3 unten, Vector3 oben, float kr) =>
            AbstandZuStrecke(p, unten, oben) <= r + kr;

        // Ein Einschlag trifft, wenn der Fuß des Getroffenen im Kreis steht (nur waagrecht gemessen).
        public static bool ImKreis(Vector3 fuss, Vector3 mitte, float radius)
        {
            var d = fuss - mitte; d.y = 0f;
            return d.magnitude <= radius;
        }

        // 1 für kleine Geschosse, 2 für große.
        public static int Staerke(Technik t) => t is Technik.Drache or Technik.Feuerwelle or Technik.Stachelwelle or Technik.Kugelblitz ? 2 : 1;

        // Was passiert, wenn zwei Geschosse sich treffen. true: das erste fliegt weiter.
        // Das stärkere gewinnt, gleich starke löschen sich aus. Ein Blitzstrahl geht durch Feuer.
        public static bool UeberlebtBegegnung(Technik ich, Technik anderes)
        {
            if (ich == Technik.Blitzstrahl && Von(anderes).Element == Element.Feuer && Staerke(anderes) < 2) return true;
            return Staerke(ich) > Staerke(anderes);
        }

        public static int WandTreffer(Technik t) => Staerke(t);

        public static Vector3 Zielrichtung(Vector3 start, Vector3 blick, Vector3 ziel, float winkel = k_ZielhilfeWinkel)
        {
            var zuZiel = ziel - start;
            if (zuZiel.sqrMagnitude < 1e-6f) return blick.normalized;
            return Vector3.Angle(blick, zuZiel) <= winkel ? zuZiel.normalized : blick.normalized;
        }

        public static bool IstVolltreffer(float wurf) => wurf < 0.1f;

        // Kombo: jeder weitere Treffer in Folge macht 10 % mehr Schaden, höchstens 50 %.
        public static float KomboFaktor(int kombo) => 1f + Mathf.Clamp(kombo - 1, 0, 5) * 0.1f;

        // Schaden mit kleiner Streuung (0,9 bis 1,1) und Volltreffer (wurf unter 0,1 gibt 50 % mehr).
        public static int Schaden(Technik t, float streuung, float wurf)
        {
            var s = Von(t).Schaden * Mathf.Clamp(streuung, 0.9f, 1.1f) * (IstVolltreffer(wurf) ? 1.5f : 1f);
            return Mathf.Max(1, Mathf.RoundToInt(s));
        }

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

        // Netz: Punkte im Arena-Raum des anderen Spielers liegen gespiegelt (er steht auf der anderen
        // Seite). Drehung um 180 Grad um die Hochachse.
        public static Vector3 Gespiegelt(Vector3 p) => new(-p.x, p.y, -p.z);
    }
}
