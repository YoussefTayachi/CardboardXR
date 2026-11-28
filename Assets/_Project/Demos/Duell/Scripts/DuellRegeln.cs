using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Jeder Kämpfer beherrscht genau ein Element und dessen vier Techniken.
    public enum Element { Feuer, Erde, Blitz, Luft, Arkan }

    // Die Zahlen gehen übers Netz: neue Techniken nur hinten anhängen.
    public enum Technik
    {
        // Feuer
        Funke, Drache, Feuerwelle, Flammenschild,
        // Erde
        Steinfaust, Stachelwelle, Felssaeule, Steinwand,
        // Blitz
        Blitzstrahl, Kugelblitz, Donnerschlag, Blitzschild,
        // Luft
        Windklinge, Wirbelsturm, Aufwind, Sturmwand,
        // Arkan
        Arkanpfeil, Sternenfall, Bannkreis, Spiegelschild,
    }

    // Wie eine Technik wirkt: fliegt (Geschoss), läuft am Boden (Welle), schlägt nach einer Ansage an
    // der gezielten Stelle ein (Einschlag) oder steht als Schild vor dem Wirkenden.
    public enum Art { Geschoss, Welle, Einschlag, Schild }

    // Wozu eine Technik da ist. Jedes Element hat genau eine von jeder.
    public enum Rolle { Schnell, Stark, Kontrolle, Schutz }

    // Was eine Kontroll-Technik mit dem Getroffenen macht: betäubt (steht starr), umgeworfen (liegt am
    // Boden) oder gefangen (die Füße sind fest). In der Zeit kann er nichts wirken.
    public enum Kontrolle { Keine, Betaeubt, Umgeworfen, Gefangen }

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
        public const float k_ZielhilfeWinkel = 3f;   // Grad: nur ein Hauch Magnetismus, zielen musst du selbst
        public const float k_SpielerRadius = 0.2f;   // m, Körper als Kapsel vom Kopf bis zum Boden
        public const float k_GegnerRadius = 0.32f;
        public const float k_KomboZeit = 3f;         // s, so lange hält eine Kombo
        public const float k_EinschlagWeite = 9f;    // m, so weit reicht ein gezielter Einschlag
        public const float k_KnappVorbei = 1.4f;     // m, so nah muss ein Angriff vorbeigehen, damit es Ausweichen war
        public const float k_AusweichKraft = 12f;    // Kraft als Belohnung fürs Ausweichen
        public const float k_KontrollSchutz = 2f;    // s nach einer Kontrolle, in denen keine neue wirkt

        public static readonly Element[] Alle = { Element.Feuer, Element.Erde, Element.Blitz, Element.Luft, Element.Arkan };

        public static Werte Von(Technik t) => t switch
        {
            Technik.Funke => new Werte(t, Element.Feuer, Art.Geschoss, 10f, 8, 9f, 0.13f),
            Technik.Drache => new Werte(t, Element.Feuer, Art.Geschoss, 30f, 22, 5.8f, 0.35f),
            Technik.Feuerwelle => new Werte(t, Element.Feuer, Art.Welle, 26f, 12, 4.6f, 0.3f),
            Technik.Flammenschild => new Werte(t, Element.Feuer, Art.Schild, 25f, 0, 0f, 0f),
            Technik.Steinfaust => new Werte(t, Element.Erde, Art.Geschoss, 16f, 12, 8.5f, 0.18f),
            Technik.Stachelwelle => new Werte(t, Element.Erde, Art.Welle, 26f, 12, 4.3f, 0.25f),
            Technik.Felssaeule => new Werte(t, Element.Erde, Art.Einschlag, 30f, 24, 1.1f, 0.6f),
            Technik.Steinwand => new Werte(t, Element.Erde, Art.Schild, 25f, 0, 0f, 0f),
            Technik.Blitzstrahl => new Werte(t, Element.Blitz, Art.Geschoss, 14f, 9, 18f, 0.12f),
            Technik.Kugelblitz => new Werte(t, Element.Blitz, Art.Geschoss, 24f, 10, 5f, 0.22f),
            Technik.Donnerschlag => new Werte(t, Element.Blitz, Art.Einschlag, 32f, 24, 1f, 0.65f),
            Technik.Blitzschild => new Werte(t, Element.Blitz, Art.Schild, 25f, 0, 0f, 0f),
            Technik.Windklinge => new Werte(t, Element.Luft, Art.Geschoss, 12f, 9, 12f, 0.16f),
            Technik.Wirbelsturm => new Werte(t, Element.Luft, Art.Welle, 32f, 22, 3.6f, 0.45f),
            Technik.Aufwind => new Werte(t, Element.Luft, Art.Einschlag, 26f, 10, 0.8f, 0.7f),
            Technik.Sturmwand => new Werte(t, Element.Luft, Art.Schild, 25f, 0, 0f, 0f),
            Technik.Arkanpfeil => new Werte(t, Element.Arkan, Art.Geschoss, 12f, 9, 13f, 0.14f),
            Technik.Sternenfall => new Werte(t, Element.Arkan, Art.Einschlag, 34f, 26, 1.3f, 0.75f),
            Technik.Bannkreis => new Werte(t, Element.Arkan, Art.Einschlag, 24f, 8, 0.7f, 0.8f),
            Technik.Spiegelschild => new Werte(t, Element.Arkan, Art.Schild, 28f, 0, 0f, 0f),
            _ => new Werte(t, Element.Feuer, Art.Geschoss, 0f, 0, 0f, 0f),
        };

        // Die vier Techniken eines Elements, immer in der Reihenfolge schnell, stark, Kontrolle, Schutz.
        public static Technik[] Techniken(Element e) => e switch
        {
            Element.Feuer => new[] { Technik.Funke, Technik.Drache, Technik.Feuerwelle, Technik.Flammenschild },
            Element.Erde => new[] { Technik.Steinfaust, Technik.Felssaeule, Technik.Stachelwelle, Technik.Steinwand },
            Element.Blitz => new[] { Technik.Blitzstrahl, Technik.Donnerschlag, Technik.Kugelblitz, Technik.Blitzschild },
            Element.Luft => new[] { Technik.Windklinge, Technik.Wirbelsturm, Technik.Aufwind, Technik.Sturmwand },
            _ => new[] { Technik.Arkanpfeil, Technik.Sternenfall, Technik.Bannkreis, Technik.Spiegelschild },
        };

        public static Technik Schild(Element e) => Techniken(e)[3];

        public static Rolle RolleVon(Technik t) => (Rolle)System.Array.IndexOf(Techniken(Von(t).Element), t);

        // Was eine Technik beim Treffer zusätzlich macht und wie lange (s).
        public static (Kontrolle art, float dauer) KontrolleVon(Technik t) => t switch
        {
            Technik.Feuerwelle => (Kontrolle.Umgeworfen, 1.2f),
            Technik.Stachelwelle => (Kontrolle.Gefangen, 1.6f),
            Technik.Kugelblitz => (Kontrolle.Betaeubt, 1.5f),
            Technik.Aufwind => (Kontrolle.Umgeworfen, 1.5f),
            Technik.Bannkreis => (Kontrolle.Gefangen, 1.8f),
            _ => (Kontrolle.Keine, 0f),
        };

        // Welche Bewegung welche Technik auslöst. null: diese Bewegung hat das Element nicht.
        // Offene Hand ist bei allen der Schild, die Fackel löst kurz, doppelt und lang die ersten drei aus.
        public static Technik? Zuordnung(Element e, Signal s)
        {
            if (s == Signal.OffeneHand) return Schild(e);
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
                    if (s == Signal.HandHoch) return Technik.Felssaeule;
                    if (s == Signal.Stampfen) return Technik.Stachelwelle;
                    return null;
                case Element.Blitz:
                    if (s == Signal.Zeigen) return Technik.Blitzstrahl;
                    if (s == Signal.Stampfen) return Technik.Donnerschlag;
                    if (s == Signal.Schnipsen) return Technik.Kugelblitz;
                    return null;
                case Element.Luft:
                    if (s == Signal.Schnipsen) return Technik.Windklinge;
                    if (s is Signal.Stoss or Signal.Doppelschnipsen) return Technik.Wirbelsturm;
                    if (s is Signal.HandHoch or Signal.Stampfen) return Technik.Aufwind;
                    return null;
                default:
                    if (s is Signal.Zeigen or Signal.Schnipsen) return Technik.Arkanpfeil;
                    if (s == Signal.HandHoch) return Technik.Sternenfall;
                    if (s == Signal.Stampfen) return Technik.Bannkreis;
                    return null;
            }
        }

        // Die Bewegung als kurzer Text für die Technikkarte.
        public static string Geste(Technik t) => t switch
        {
            Technik.Funke => "Schnipsen",
            Technik.Drache => "2x Schnipsen oder Stoß",
            Technik.Feuerwelle => "Stampfen",
            Technik.Steinfaust => "Faust nach vorn",
            Technik.Felssaeule => "Hand hochreißen",
            Technik.Stachelwelle => "Stampfen",
            Technik.Blitzstrahl => "Zeigen",
            Technik.Donnerschlag => "Stampfen",
            Technik.Kugelblitz => "Schnipsen",
            Technik.Windklinge => "Schnipsen",
            Technik.Wirbelsturm => "Stoß nach vorn",
            Technik.Aufwind => "Hand hoch oder Stampfen",
            Technik.Arkanpfeil => "Zeigen oder Schnipsen",
            Technik.Sternenfall => "Hand hochreißen",
            Technik.Bannkreis => "Stampfen",
            _ => "Hand offen halten",
        };

        public static string FackelDruck(Technik t) => RolleVon(t) switch
        {
            Rolle.Schnell => "kurz",
            Rolle.Stark => "doppelt",
            Rolle.Kontrolle => "lang",
            _ => "",
        };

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
            Technik.Windklinge => "Windklinge",
            Technik.Wirbelsturm => "Wirbelsturm",
            Technik.Aufwind => "Aufwind",
            Technik.Sturmwand => "Sturmwand",
            Technik.Arkanpfeil => "Arkanpfeil",
            Technik.Sternenfall => "Sternenfall",
            Technik.Bannkreis => "Bannkreis",
            Technik.Spiegelschild => "Spiegelschild",
            _ => t.ToString(),
        };

        public static string Name(Rolle r) => r switch
        {
            Rolle.Schnell => "SCHNELL",
            Rolle.Stark => "STARK",
            Rolle.Kontrolle => "KONTROLLE",
            _ => "SCHUTZ",
        };

        public static string Name(Kontrolle k) => k switch
        {
            Kontrolle.Betaeubt => "BETÄUBT",
            Kontrolle.Umgeworfen => "UMGEWORFEN",
            Kontrolle.Gefangen => "GEFANGEN",
            _ => "",
        };

        // Große Techniken bekommen einen Moment Zeitlupe und eine große Druckwelle beim Wirken.
        public static bool IstGross(Technik t) => RolleVon(t) is Rolle.Stark or Rolle.Kontrolle;

        public static string Name(Element e) => e switch
        {
            Element.Feuer => "Feuer",
            Element.Erde => "Erde",
            Element.Blitz => "Blitz",
            Element.Luft => "Luft",
            _ => "Arkan",
        };

        // Farbe des Elements für Anzug, Randlicht und Anzeigen.
        public static Color Farbe(Element e) => e switch
        {
            Element.Feuer => new Color(1f, 0.45f, 0.12f),
            Element.Erde => new Color(0.75f, 0.55f, 0.3f),
            Element.Blitz => new Color(0.45f, 0.75f, 1f),
            Element.Luft => new Color(0.62f, 1f, 0.85f),
            _ => new Color(0.78f, 0.45f, 1f),
        };

        // Ein zufälliges anderes Element für den Computer-Gegner.
        public static Element AnderesElement(Element ich, float zufall)
        {
            var i = Mathf.Clamp((int)(zufall * (Alle.Length - 1)), 0, Alle.Length - 2);
            var e = Alle[i];
            return e >= ich ? Alle[i + 1] : e;
        }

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
        public static int Staerke(Technik t) => t is Technik.Drache or Technik.Feuerwelle or Technik.Stachelwelle or Technik.Kugelblitz or Technik.Wirbelsturm ? 2 : 1;

        // Was passiert, wenn zwei Geschosse sich treffen. true: das erste fliegt weiter.
        // Das stärkere gewinnt, gleich starke löschen sich aus. Ein Blitzstrahl geht durch Feuer.
        public static bool UeberlebtBegegnung(Technik ich, Technik anderes)
        {
            if (ich == Technik.Blitzstrahl && Von(anderes).Element == Element.Feuer && Staerke(anderes) < 2) return true;
            return Staerke(ich) > Staerke(anderes);
        }

        public static int WandTreffer(Technik t) => Staerke(t);

        // Der Spiegelschild wirft Geschosse zurück, statt sie nur aufzuhalten.
        public static bool Spiegelt(Technik schild, Technik geschoss) => schild == Technik.Spiegelschild && Von(geschoss).Art == Art.Geschoss;

        // Wohin ein Angriff fliegt: genau in die Zielrichtung; nur wenn sie fast exakt auf dem Ziel liegt
        // (winkel), rastet er darauf ein. Treffen muss man selbst.
        public static Vector3 Zielrichtung(Vector3 start, Vector3 blick, Vector3 ziel, float winkel = k_ZielhilfeWinkel)
        {
            var zuZiel = ziel - start;
            if (zuZiel.sqrMagnitude < 1e-6f) return blick.normalized;
            return Vector3.Angle(blick, zuZiel) <= winkel ? zuZiel.normalized : blick.normalized;
        }

        // Wo ein Einschlag landet: da, wo der Zielstrahl den Boden trifft, höchstens weite Meter weit.
        // Zielt man über den Horizont, landet er in voller Weite in Blickrichtung.
        public static Vector3 Zielpunkt(Vector3 kopf, Vector3 blick, float boden, float weite = k_EinschlagWeite)
        {
            var fuss = new Vector3(kopf.x, boden, kopf.z);
            var flach = blick; flach.y = 0f;
            flach = flach.sqrMagnitude > 1e-6f ? flach.normalized : Vector3.forward;
            if (BodenPunkt(new Ray(kopf, blick), boden, out var p))
            {
                var d = p - fuss; d.y = 0f;
                if (d.magnitude <= weite) return p;
            }
            return fuss + flach * weite;
        }

        // Ist ein Angriff schon am Ziel vorbei? flugrichtung zeigt vom Werfer zum Ziel.
        public static bool IstVorbei(Vector3 pos, Vector3 zielFuss, Vector3 flugrichtung)
        {
            flugrichtung.y = 0f;
            var d = pos - zielFuss; d.y = 0f;
            return flugrichtung.sqrMagnitude > 1e-6f && Vector3.Dot(d, flugrichtung.normalized) > 0.4f;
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
