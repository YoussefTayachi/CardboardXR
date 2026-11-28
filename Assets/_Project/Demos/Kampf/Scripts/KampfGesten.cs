using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    public enum Geste { Keine, Zeigen, Kratzen, WischenRechts, WischenLinks }

    // Erkennt die Kampfgesten aus den 21 Handgelenkpunkten (MediaPipe-Reihenfolge: 0 Handgelenk,
    // 5/9/13/17 Fingeransätze, 8/12/16/20 Fingerspitzen), als reine Funktionen ohne Unity-Zustand:
    // - Zeigen: Zeigefinger gestreckt und die Fingerspitze liegt aus Sicht der Augen über dem Gegner
    //   (oder der Finger zeigt in 3D auf ihn), kurz gehalten. Die Sichtlinie ist robuster, weil die
    //   Kamera die Tiefe der Hand nur schätzt und ein Finger, der von ihr weg zeigt, am schlechtesten
    //   zu messen ist.
    // - Kratzen: Hand fährt zügig nach unten.
    // - Wischen: Hand fährt zügig nach rechts oder links (aus Sicht des Kopfes).
    // Schnelle Bewegungen verschwimmen im Kamerabild und das Tracking setzt kurz aus. Der Verlauf
    // wird darum über kurze Aussetzer hinweg weitergeführt: taucht die Hand woanders wieder auf, ist
    // das ein Schwung.
    public static class KampfGesten
    {
        public const float k_Tempo = 0.6f;          // m/s, ab hier ist eine Bewegung ein Schwung
        public const float k_Weg = 0.10f;           // m, so weit muss die Hand dabei kommen
        public const float k_Fenster = 0.45f;       // s, über diese Zeit wird die Bewegung gemessen
        public const float k_ZielWinkel = 35f;      // Grad, Fingerrichtung in 3D
        public const float k_SichtWinkel = 14f;     // Grad, Fingerspitze über dem Gegner aus Sicht der Augen
        public const float k_ZeigenHalten = 0.15f;  // s
        public const float k_Aussetzer = 0.5f;      // s, so lange darf die Hand fehlen, ohne dass der Verlauf verfällt

        // Wie weit ein Finger gestreckt ist: Abstand Spitze zum Handgelenk geteilt durch Abstand
        // Fingeransatz zum Handgelenk. Gestreckt um 1,8 bis 2, eingerollt unter 1,3.
        public static float Streckung(Vector3[] j, int ansatz, int spitze)
        {
            var basis = Vector3.Distance(j[ansatz], j[0]);
            return basis < 1e-4f ? 0f : Vector3.Distance(j[spitze], j[0]) / basis;
        }

        // Zeigefinger klar gestreckt und klar weiter gestreckt als die anderen; mindestens zwei der
        // anderen drei eingerollt. Lockerer als streng, weil eingerollte Finger oft verdeckt sind.
        public static bool IstZeigehand(Vector3[] j)
        {
            var zeige = Streckung(j, 5, 8);
            if (zeige < 1.45f) return false;
            var eingerollt = 0;
            var mittel = Streckung(j, 9, 12);
            if (mittel < 1.45f) eingerollt++;
            if (Streckung(j, 13, 16) < 1.45f) eingerollt++;
            if (Streckung(j, 17, 20) < 1.5f) eingerollt++;
            return eingerollt >= 2 && zeige > mittel + 0.2f;
        }

        // Ob der Zeigefinger (vom Ansatz zur Spitze) in 3D auf das Ziel zeigt.
        public static bool ZeigtAuf(Vector3[] j, Vector3 ziel, float winkel = k_ZielWinkel)
        {
            var richtung = j[8] - j[5];
            var zuZiel = ziel - j[8];
            if (richtung.sqrMagnitude < 1e-6f || zuZiel.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(richtung, zuZiel) <= winkel;
        }

        // Ob die Fingerspitze aus Sicht der Augen über dem Ziel liegt.
        public static bool LiegtUeber(Vector3 auge, Vector3 spitze, Vector3 ziel, float winkel = k_SichtWinkel)
        {
            var zuSpitze = spitze - auge;
            var zuZiel = ziel - auge;
            if (zuSpitze.sqrMagnitude < 1e-6f || zuZiel.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(zuSpitze, zuZiel) <= winkel;
        }

        // Handmitte aus Handgelenk und den vier Fingeransätzen.
        public static Vector3 Handmitte(Vector3[] j) => (j[0] + j[5] + j[9] + j[13] + j[17]) / 5f;

        // Schwung aus dem Verlauf der Handmitte (Zeit, Position), neuester Eintrag zuletzt. Lücken im
        // Verlauf (Tracking-Aussetzer) zählen mit, solange die Hand im Fenster wieder auftaucht.
        // rechts und hoch sind die Achsen des Kopfes in der Welt.
        public static Geste Schwung(IReadOnlyList<(float zeit, Vector3 pos)> verlauf, Vector3 rechts, Vector3 hoch)
        {
            if (verlauf.Count < 2) return Geste.Keine;
            var jetzt = verlauf[verlauf.Count - 1];
            var start = jetzt;
            for (var i = verlauf.Count - 2; i >= 0; i--)
            {
                if (jetzt.zeit - verlauf[i].zeit > k_Fenster) break;
                start = verlauf[i];
            }
            var dauer = jetzt.zeit - start.zeit;
            if (dauer < 0.04f) return Geste.Keine;
            var weg = jetzt.pos - start.pos;
            var seitlich = Vector3.Dot(weg, rechts.normalized);
            var senkrecht = Vector3.Dot(weg, hoch.normalized);
            if (Mathf.Abs(seitlich) > Mathf.Abs(senkrecht) * 1.2f && Mathf.Abs(seitlich) >= k_Weg && Mathf.Abs(seitlich) / dauer >= k_Tempo)
                return seitlich > 0f ? Geste.WischenRechts : Geste.WischenLinks;
            if (-senkrecht > Mathf.Abs(seitlich) * 1.2f && -senkrecht >= k_Weg && -senkrecht / dauer >= k_Tempo)
                return Geste.Kratzen;
            return Geste.Keine;
        }
    }
}
