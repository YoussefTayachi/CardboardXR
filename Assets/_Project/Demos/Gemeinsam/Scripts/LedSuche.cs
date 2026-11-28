using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Gemeinsam
{
    public enum Wisch { Keiner = 0, Links = 1, Rechts = 2, Hoch = 3, Runter = 4 }

    // Findet die LED der VR-Fackel im Kamerabild und erkennt Wischbewegungen, als reine Funktionen.
    // Die LED leuchtet Magenta (viel Rot und Blau, kaum Grün): diese Farbe kommt in Zimmern selten vor.
    // Der Kern einer hellen LED ist im Bild oft fast weiß, der Rand aber satt Magenta; gezählt werden
    // die satten Randpixel.
    public static class LedSuche
    {
        public const int k_MinPixel = 2;           // so viele Treffer braucht ein Fund
        public const float k_MaxAnteil = 0.02f;    // mehr als 2 % des Bilds ist keine LED, sondern eine Fläche
        public const float k_MaxStreuung = 0.06f;  // Treffer müssen beieinander liegen (Anteil der Bildbreite)
        public const float k_WischWinkel = 0.2f;   // rad (gut 11 Grad), so weit muss die LED wandern
        public const float k_WischTempo = 1.2f;    // rad/s
        public const float k_WischFenster = 0.3f;  // s

        public static bool IstLed(byte r, byte g, byte b)
        {
            int min = Mathf.Min(r, b);
            return r >= 130 && b >= 110 && g < min * 0.55f;
        }

        // Sucht im RGBA-Bild (Zeile für Zeile, oben beginnend) nach LED-Pixeln. Jeder schritt-te Pixel
        // wird geprüft. mitte ist der Schwerpunkt in Pixeln.
        public static bool Finde(byte[] rgba, int breite, int hoehe, out Vector2 mitte, out int anzahl, int schritt = 1)
        {
            mitte = default; anzahl = 0;
            double sx = 0, sy = 0, sxx = 0, syy = 0;
            for (var y = 0; y < hoehe; y += schritt)
            {
                var zeile = y * breite * 4;
                for (var x = 0; x < breite; x += schritt)
                {
                    var i = zeile + x * 4;
                    if (!IstLed(rgba[i], rgba[i + 1], rgba[i + 2])) continue;
                    anzahl++;
                    sx += x; sy += y; sxx += (double)x * x; syy += (double)y * y;
                }
            }
            if (anzahl < k_MinPixel) return false;
            var geprueft = (breite / schritt) * (hoehe / schritt);
            if (anzahl > geprueft * k_MaxAnteil) return false;
            var mx = sx / anzahl; var my = sy / anzahl;
            var streuung = System.Math.Sqrt(System.Math.Max(0, sxx / anzahl - mx * mx) + System.Math.Max(0, syy / anzahl - my * my));
            if (streuung > breite * k_MaxStreuung) return false;
            mitte = new Vector2((float)mx, (float)my);
            return true;
        }

        // Richtung in der Kamera aus einem Bildpunkt: x rechts, y oben, z nach vorn, für die Welt mit
        // der Kopfdrehung zu multiplizieren. bildX und bildY: wohin die Bildachsen auf dem Bildschirm
        // zeigen (aus HandGeometry.ImageAxesOnScreen).
        public static Vector3 Strahl(Vector2 punkt, Vector2 brennweite, Vector2 hauptpunkt, Vector2 bildX, Vector2 bildY)
        {
            var x = (punkt.x - hauptpunkt.x) / brennweite.x;
            var y = (punkt.y - hauptpunkt.y) / brennweite.y;
            var quer = bildX * x + bildY * y;
            return new Vector3(quer.x, quer.y, 1f).normalized;
        }

        // Wischen aus dem Verlauf der LED-Richtung in der Welt (neuester zuletzt). rechts und hoch sind
        // die Achsen des Kopfes jetzt; weil die Richtungen in der Welt stehen, zählt Kopfdrehen nicht.
        public static Wisch Erkenne(IReadOnlyList<(float zeit, Vector3 richtung)> verlauf, Vector3 rechts, Vector3 hoch, out float winkel)
        {
            winkel = 0f;
            if (verlauf.Count < 2) return Wisch.Keiner;
            var jetzt = verlauf[verlauf.Count - 1];
            var start = jetzt;
            for (var i = verlauf.Count - 2; i >= 0; i--)
            {
                if (jetzt.zeit - verlauf[i].zeit > k_WischFenster) break;
                start = verlauf[i];
            }
            var dauer = jetzt.zeit - start.zeit;
            if (dauer < 0.04f) return Wisch.Keiner;
            var d = jetzt.richtung - start.richtung;
            var seitlich = Vector3.Dot(d, rechts.normalized);
            var senkrecht = Vector3.Dot(d, hoch.normalized);
            if (Mathf.Abs(seitlich) >= Mathf.Abs(senkrecht) * 1.3f)
            {
                winkel = seitlich;
                if (Mathf.Abs(seitlich) >= k_WischWinkel && Mathf.Abs(seitlich) / dauer >= k_WischTempo)
                    return seitlich > 0f ? Wisch.Rechts : Wisch.Links;
            }
            else if (Mathf.Abs(senkrecht) >= Mathf.Abs(seitlich) * 1.3f)
            {
                winkel = senkrecht;
                if (Mathf.Abs(senkrecht) >= k_WischWinkel && Mathf.Abs(senkrecht) / dauer >= k_WischTempo)
                    return senkrecht > 0f ? Wisch.Hoch : Wisch.Runter;
            }
            return Wisch.Keiner;
        }
    }
}
