using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Ein Ausschnitt des Mikrofons, auf das Wesentliche verdichtet.
    public struct Klang
    {
        public float Spitze;      // größter Ausschlag, 0 bis 1
        public float Pegel;       // RMS
        public float Helligkeit;  // mittlere Änderung von Probe zu Probe geteilt durch mittleren Betrag: hoch bei hellen Tönen
    }

    // Erkennt die Bewegungen des Elementduells als reine Funktionen ohne Unity-Zustand.
    // Hand: 21 Punkte in MediaPipe-Reihenfolge (0 Handgelenk, 5/9/13/17 Fingeransätze, 8/12/16/20 Spitzen).
    // - Schnipsen: kurzer, heller Knall im Mikrofon. Ein Schnipsen ist unter 10 ms lang und klingt hell,
    //   ein Stampfen oder Klopfen dumpf.
    // - Stampfen: Stoß im Beschleunigungssensor des Handys in der Brille, entlang der Schwerkraft,
    //   während der Kopf nicht läuft.
    // - Faust: alle Finger eingerollt. Offene Hand: alle Finger gestreckt.
    // - Stoß nach vorn: Handmitte bewegt sich schnell in Blickrichtung vom Kopf weg.
    public static class DuellGesten
    {
        // Mikrofon
        public const float k_KnallSpitze = 0.12f;     // Mindestausschlag (echte Schnipser: 0,14 bis 0,65)
        public const float k_KnallAbstand = 5f;       // so viel lauter als der Grundpegel
        public const float k_KnallHell = 0.6f;        // Mindesthelligkeit (Schnipser 0,67 bis 1,07, Spielklänge 0,3 bis 0,47)
        // Beschleunigung
        public const float k_StampfG = 0.18f;         // g, Stoß entlang der Schwerkraft (gemessen 0,2 bis 0,37)
        public const float k_StampfKopfTempo = 0.5f;  // m/s, schneller läuft man, dann zählt der Stoß nicht
        // Hand
        public const float k_Eingerollt = 1.4f;
        public const float k_Gestreckt = 1.6f;
        public const float k_StossWeg = 0.11f;        // m
        public const float k_StossTempo = 0.75f;      // m/s
        public const float k_StossFenster = 0.35f;    // s
        public const float k_StillWeg = 0.06f;        // m
        public const float k_StillDauer = 0.35f;      // s
        public const float k_Aussetzer = 0.5f;        // s, so lange darf die Hand fehlen

        public static Klang Messen(float[] proben, int start, int anzahl)
        {
            var k = new Klang();
            if (anzahl <= 1) return k;
            double summe = 0, quadrate = 0, aenderung = 0;
            var vorher = proben[start];
            for (var i = start; i < start + anzahl; i++)
            {
                var x = proben[i];
                var b = Mathf.Abs(x);
                if (b > k.Spitze) k.Spitze = b;
                summe += b;
                quadrate += x * x;
                if (i > start) aenderung += Mathf.Abs(x - vorher);
                vorher = x;
            }
            k.Pegel = (float)System.Math.Sqrt(quadrate / anzahl);
            k.Helligkeit = summe < 1e-6 ? 0f : (float)(aenderung / (anzahl - 1) / (summe / anzahl));
            return k;
        }

        public static bool IstKnall(Klang k, float grundpegel) =>
            k.Spitze >= k_KnallSpitze && k.Spitze >= grundpegel * k_KnallAbstand && k.Helligkeit >= k_KnallHell;

        // Stoß entlang der Schwerkraft: Abweichung der Beschleunigung vom geglätteten Wert, projiziert
        // auf die Richtung der Schwerkraft. Werte in g.
        public static float Stoss(Vector3 beschleunigung, Vector3 geglaettet)
        {
            var g = geglaettet.sqrMagnitude < 1e-6f ? Vector3.down : geglaettet.normalized;
            return Mathf.Abs(Vector3.Dot(beschleunigung - geglaettet, g));
        }

        public static bool IstStampfer(float stossG, float kopfTempoWaagrecht) =>
            stossG >= k_StampfG && kopfTempoWaagrecht <= k_StampfKopfTempo;

        // Abstand Spitze zum Handgelenk geteilt durch Abstand Ansatz zum Handgelenk.
        public static float Streckung(Vector3[] j, int ansatz, int spitze)
        {
            var basis = Vector3.Distance(j[ansatz], j[0]);
            return basis < 1e-4f ? 0f : Vector3.Distance(j[spitze], j[0]) / basis;
        }

        // Faust: mindestens drei der vier Finger eingerollt, und der Zeigefinger auf jeden Fall.
        public static bool IstFaust(Vector3[] j)
        {
            if (Streckung(j, 5, 8) >= k_Eingerollt) return false;
            var n = 0;
            if (Streckung(j, 9, 12) < k_Eingerollt) n++;
            if (Streckung(j, 13, 16) < k_Eingerollt) n++;
            if (Streckung(j, 17, 20) < k_Eingerollt + 0.05f) n++;
            return n >= 2;
        }

        // Offene Hand: alle vier Finger gestreckt.
        public static bool IstOffen(Vector3[] j) =>
            Streckung(j, 5, 8) >= k_Gestreckt && Streckung(j, 9, 12) >= k_Gestreckt &&
            Streckung(j, 13, 16) >= k_Gestreckt && Streckung(j, 17, 20) >= k_Gestreckt - 0.1f;

        public static Vector3 Handmitte(Vector3[] j) => (j[0] + j[5] + j[9] + j[13] + j[17]) / 5f;

        // Stoß nach vorn aus dem Verlauf der Handmitte (neuester Eintrag zuletzt). vorn ist die
        // Blickrichtung des Kopfes. Lücken durch Aussetzer zählen mit.
        public static bool IstStossNachVorn(IReadOnlyList<(float zeit, Vector3 pos)> verlauf, Vector3 vorn, out float weg, out float tempo)
        {
            weg = 0f; tempo = 0f;
            if (verlauf.Count < 2) return false;
            var jetzt = verlauf[verlauf.Count - 1];
            var start = jetzt;
            for (var i = verlauf.Count - 2; i >= 0; i--)
            {
                if (jetzt.zeit - verlauf[i].zeit > k_StossFenster) break;
                start = verlauf[i];
            }
            var dauer = jetzt.zeit - start.zeit;
            if (dauer < 0.04f) return false;
            var d = jetzt.pos - start.pos;
            var v = vorn.normalized;
            weg = Vector3.Dot(d, v);
            var quer = (d - v * weg).magnitude;
            tempo = weg / dauer;
            return weg >= k_StossWeg && tempo >= k_StossTempo && weg >= quer * 1.2f;
        }

        // Hand ruhig: alle Punkte der letzten dauer Sekunden liegen nah am neuesten, und der Verlauf
        // reicht so weit zurück.
        public static bool HaeltStill(IReadOnlyList<(float zeit, Vector3 pos)> verlauf, float dauer = k_StillDauer, float maxWeg = k_StillWeg)
        {
            if (verlauf.Count < 3) return false;
            var jetzt = verlauf[verlauf.Count - 1];
            var reicht = false;
            for (var i = verlauf.Count - 2; i >= 0; i--)
            {
                var alter = jetzt.zeit - verlauf[i].zeit;
                if (Vector3.Distance(verlauf[i].pos, jetzt.pos) > maxWeg) return false;
                if (alter >= dauer) { reicht = true; break; }
            }
            return reicht;
        }

        // Zeigehand: Zeigefinger gestreckt, mindestens zwei andere eingerollt.
        public static bool IstZeigehand(Vector3[] j)
        {
            var zeige = Streckung(j, 5, 8);
            if (zeige < 1.45f) return false;
            var n = 0;
            var mittel = Streckung(j, 9, 12);
            if (mittel < 1.45f) n++;
            if (Streckung(j, 13, 16) < 1.45f) n++;
            if (Streckung(j, 17, 20) < 1.5f) n++;
            return n >= 2 && zeige > mittel + 0.2f;
        }

        // Hand schnell nach oben gerissen (Felssäule): mindestens 15 cm in 0,35 s, ab 0,8 m/s, vor allem nach oben.
        public static bool IstHandHoch(IReadOnlyList<(float zeit, Vector3 pos)> verlauf, out float weg)
        {
            weg = 0f;
            if (verlauf.Count < 2) return false;
            var jetzt = verlauf[verlauf.Count - 1];
            var start = jetzt;
            for (var i = verlauf.Count - 2; i >= 0; i--)
            {
                if (jetzt.zeit - verlauf[i].zeit > k_StossFenster) break;
                start = verlauf[i];
            }
            var dauer = jetzt.zeit - start.zeit;
            if (dauer < 0.04f) return false;
            var d = jetzt.pos - start.pos;
            weg = d.y;
            var waagrecht = new Vector2(d.x, d.z).magnitude;
            return d.y >= 0.15f && d.y / dauer >= 0.8f && d.y >= waagrecht * 1.2f;
        }
    }
}
