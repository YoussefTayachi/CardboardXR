using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    public enum Element { Normal, Feuer, Wasser }

    // Ein Angriff mit Stärke, Reichweite und Ansage. Längen in Arena-Einheiten (KampfRegeln.k_Massstab
    // macht daraus Meter), Zeiten in Sekunden.
    public class Angriff
    {
        public readonly string Name;
        public readonly Element Typ;
        public readonly int Staerke;
        public readonly float Reichweite;
        public readonly float KegelGrad;   // halber Öffnungswinkel, in dem der Angriff trifft
        public readonly float Ansage;      // Zeit bis zum Treffer, das Ausweichfenster
        public readonly float Abklingzeit;

        public Angriff(string name, Element typ, int staerke, float reichweite, float kegelGrad, float ansage, float abklingzeit)
        {
            Name = name; Typ = typ; Staerke = staerke; Reichweite = reichweite; KegelGrad = kegelGrad; Ansage = ansage; Abklingzeit = abklingzeit;
        }
    }

    // Die Regeln des Kampfs als reine Funktionen, damit sie ohne Gerät testbar sind.
    public static class KampfRegeln
    {
        // Eine Arena-Einheit in Metern im Zimmer: Die Arena hat 6 Einheiten Radius, also 1,44 m auf dem Boden.
        public const float k_Massstab = 0.24f;
        public const float k_ArenaRadius = 6f;

        public static readonly Angriff Flammenwurf = new("Flammenwurf", Element.Feuer, 22, 6.5f, 28f, 0.55f, 2.2f);
        // Spezialangriff der Echse: stärker und breiter, lange Ansage, lange Pause
        public static readonly Angriff Glutsturm = new("Glutsturm", Element.Feuer, 34, 7.5f, 40f, 1.1f, 9f);
        public static readonly Angriff Kratzer = new("Kratzer", Element.Normal, 12, 2.4f, 50f, 0.3f, 0.9f);
        public static readonly Angriff Wasserstrahl = new("Wasserstrahl", Element.Wasser, 7, 7f, 22f, 1.3f, 3.6f);
        public static readonly Angriff Panzerstoss = new("Panzerstoß", Element.Normal, 10, 2.6f, 50f, 0.8f, 2.2f);
        public static readonly Angriff Panzerschutz = new("Panzerschutz", Element.Normal, 0, 0f, 0f, 0f, 7f);
        public static readonly Angriff Ausweichen = new("Ausweichen", Element.Normal, 0, 0f, 0f, 0f, 1.1f);

        // Wasser schlägt Feuer, gleiche Elemente wirken schwach.
        public static float Wirkung(Element angriff, Element ziel)
        {
            if (angriff == Element.Wasser && ziel == Element.Feuer) return 2f;
            if (angriff == Element.Feuer && ziel == Element.Wasser) return 0.5f;
            if (angriff != Element.Normal && angriff == ziel) return 0.5f;
            return 1f;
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

        // Hält einen Punkt in der runden Arena, auf dem Boden.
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
    }
}
