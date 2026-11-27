using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    public enum Geste { Keine, Zeigen, Kratzen, WischenRechts, WischenLinks }

    // Erkennt die Kampfgesten aus den 21 Handgelenkpunkten (MediaPipe-Reihenfolge: 0 Handgelenk,
    // 5/9/13/17 Fingeransätze, 8/12/16/20 Fingerspitzen), als reine Funktionen ohne Unity-Zustand:
    // - Zeigen: Zeigefinger gestreckt, die anderen eingerollt, Finger zeigt auf den Gegner, kurz gehalten.
    // - Kratzen: Hand fährt schnell nach unten.
    // - Wischen: Hand fährt schnell nach rechts oder links (aus Sicht des Kopfes).
    // Bewegungen zählen nur, wenn sie deutlich schneller als ruhiges Halten sind, damit Zittern im
    // Tracking nichts auslöst.
    public static class KampfGesten
    {
        public const float k_Tempo = 1.0f;          // m/s, ab hier ist eine Bewegung ein Schwung
        public const float k_Weg = 0.14f;           // m, so weit muss die Hand dabei kommen
        public const float k_Fenster = 0.25f;       // s, über diese Zeit wird die Bewegung gemessen
        public const float k_ZielWinkel = 30f;      // Grad, so genau muss der Finger auf den Gegner zeigen
        public const float k_ZeigenHalten = 0.2f;   // s

        // Wie weit ein Finger gestreckt ist: Abstand Spitze zum Handgelenk geteilt durch Abstand
        // Fingeransatz zum Handgelenk. Gestreckt um 1,8 bis 2, eingerollt unter 1,3.
        public static float Streckung(Vector3[] j, int ansatz, int spitze)
        {
            var basis = Vector3.Distance(j[ansatz], j[0]);
            return basis < 1e-4f ? 0f : Vector3.Distance(j[spitze], j[0]) / basis;
        }

        public static bool IstZeigehand(Vector3[] j) =>
            Streckung(j, 5, 8) > 1.6f && Streckung(j, 9, 12) < 1.35f && Streckung(j, 13, 16) < 1.35f && Streckung(j, 17, 20) < 1.4f;

        // Ob der Zeigefinger (vom Ansatz zur Spitze) auf das Ziel zeigt.
        public static bool ZeigtAuf(Vector3[] j, Vector3 ziel, float winkel = k_ZielWinkel)
        {
            var richtung = j[8] - j[5];
            var zuZiel = ziel - j[8];
            if (richtung.sqrMagnitude < 1e-6f || zuZiel.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(richtung, zuZiel) <= winkel;
        }

        // Handmitte aus Handgelenk und den vier Fingeransätzen.
        public static Vector3 Handmitte(Vector3[] j) => (j[0] + j[5] + j[9] + j[13] + j[17]) / 5f;

        // Schwung aus dem Verlauf der Handmitte (Zeit, Position), neuester Eintrag zuletzt.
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
            if (dauer < 0.05f) return Geste.Keine;
            var weg = jetzt.pos - start.pos;
            var seitlich = Vector3.Dot(weg, rechts.normalized);
            var senkrecht = Vector3.Dot(weg, hoch.normalized);
            if (Mathf.Abs(seitlich) > Mathf.Abs(senkrecht) * 1.3f && Mathf.Abs(seitlich) >= k_Weg && Mathf.Abs(seitlich) / dauer >= k_Tempo)
                return seitlich > 0f ? Geste.WischenRechts : Geste.WischenLinks;
            if (-senkrecht > Mathf.Abs(seitlich) * 1.3f && -senkrecht >= k_Weg && -senkrecht / dauer >= k_Tempo)
                return Geste.Kratzen;
            return Geste.Keine;
        }
    }
}
