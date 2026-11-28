using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Feuer ist der Fernangriff des Monsters (Platz 0), Kratzer der Nahkampf (1), Wurf Packen oder
    // Schutz (2), Spezial der stärkste Angriff (3). So gelten dieselben Wörter für jedes Monster.
    public enum Befehl { Keiner, Spezial, Feuer, Kratzer, Angriff, Ausweichen, Links, Rechts, Dahin, Ran, Zurueck, Wurf }

    // Liest Befehlswörter aus dem Text der Spracherkennung. Die Erkennung liefert den ganzen Satz
    // eines Laufs immer wieder neu, während er wächst. Darum merkt sich der Aufrufer, bis zu welchem
    // Wort er schon gelesen hat (ab), und bekommt nur neue Befehle. Das letzte Wort wird erst
    // verbraucht, wenn es ein Befehl ist: es kann noch wachsen ("Flam" wird zu "Flammenwurf").
    public static class KampfBefehle
    {
        // Wortanfänge, die einen Befehl auslösen. Ähnlich klingende Verhörer stehen mit drin.
        static readonly (string stamm, Befehl befehl)[] k_Staemme =
        {
            ("blitzsp", Befehl.Kratzer), ("sprungangriff", Befehl.Kratzer),
            ("feuer", Befehl.Feuer), ("feier", Befehl.Feuer), ("flamm", Befehl.Feuer),
            ("brenn", Befehl.Feuer), ("feuerball", Befehl.Feuer),
            ("blitz", Befehl.Feuer), ("funk", Befehl.Feuer), ("strahl", Befehl.Feuer), ("wasser", Befehl.Feuer),
            ("spezial", Befehl.Spezial), ("sturm", Befehl.Spezial), ("glut", Befehl.Spezial),
            ("donner", Befehl.Spezial), ("flut", Befehl.Spezial), ("welle", Befehl.Spezial),
            ("kratz", Befehl.Kratzer), ("krall", Befehl.Kratzer), ("klaue", Befehl.Kratzer), ("schlag", Befehl.Kratzer),
            ("faust", Befehl.Kratzer), ("hieb", Befehl.Kratzer), ("tritt", Befehl.Kratzer), ("panzerst", Befehl.Kratzer), ("rammen", Befehl.Kratzer),
            ("wurf", Befehl.Wurf), ("werf", Befehl.Wurf), ("wirf", Befehl.Wurf), ("pack", Befehl.Wurf), ("schnapp", Befehl.Wurf),
            ("greif", Befehl.Wurf), ("fessel", Befehl.Wurf), ("schleuder", Befehl.Wurf), ("panzersch", Befehl.Wurf), ("schutz", Befehl.Wurf),
            ("angriff", Befehl.Angriff), ("attacke", Befehl.Angriff), ("attack", Befehl.Angriff),
            ("ausweich", Befehl.Ausweichen), ("weich", Befehl.Ausweichen), ("spring", Befehl.Ausweichen),
            ("hüpf", Befehl.Ausweichen), ("duck", Befehl.Ausweichen), ("vorsicht", Befehl.Ausweichen), ("achtung", Befehl.Ausweichen),
            ("links", Befehl.Links), ("rechts", Befehl.Rechts),
            ("dahin", Befehl.Dahin), ("dorthin", Befehl.Dahin), ("hierhin", Befehl.Dahin), ("lauf", Befehl.Dahin),
            ("zurück", Befehl.Zurueck), ("zurueck", Befehl.Zurueck),
        };

        // Kurze Wörter nur ganz, sonst löst "wegen" oder "rand" aus.
        static readonly (string wort, Befehl befehl)[] k_Ganz =
        {
            ("weg", Befehl.Ausweichen), ("ran", Befehl.Ran), ("hin", Befehl.Dahin), ("geh", Befehl.Dahin), ("hier", Befehl.Dahin), ("los", Befehl.Angriff),
        };

        public static Befehl Wort(string wort)
        {
            if (string.IsNullOrEmpty(wort)) return Befehl.Keiner;
            foreach (var (w, b) in k_Ganz) if (wort == w) return b;
            if (wort.Length < 4) return Befehl.Keiner;
            foreach (var (s, b) in k_Staemme) if (wort.StartsWith(s)) return b;
            return Befehl.Keiner;
        }

        public static List<string> Woerter(string text)
        {
            var liste = new List<string>();
            if (string.IsNullOrEmpty(text)) return liste;
            var sb = new System.Text.StringBuilder();
            foreach (var c in text.ToLowerInvariant())
            {
                if (char.IsLetter(c)) sb.Append(c);
                else if (sb.Length > 0) { liste.Add(sb.ToString()); sb.Clear(); }
            }
            if (sb.Length > 0) liste.Add(sb.ToString());
            return liste;
        }

        // Neue Befehle ab Wort "ab"; gibt zurück, ab welchem Wort beim nächsten Mal gelesen wird.
        public static int Lesen(string text, int ab, List<Befehl> neu)
        {
            var woerter = Woerter(text);
            var weiter = Mathf.Min(ab, woerter.Count);
            for (var i = weiter; i < woerter.Count; i++)
            {
                var b = Wort(woerter[i]);
                if (b != Befehl.Keiner) { neu.Add(b); weiter = i + 1; }
                else if (i < woerter.Count - 1) weiter = i + 1;
            }
            return weiter;
        }
    }

    public enum KopfGeste { Keine, NeigenLinks, NeigenRechts, Nicken }

    // Kopfgesten aus der Kopfhaltung, die das iPhone immer genau kennt (Lagesensor), anders als die
    // Hand, die die Kamera nur in rund der Hälfte der Bilder sieht:
    // - Neigen: Kopf schnell zur Seite kippen (Ohr zur Schulter), mindestens k_NeigeWinkel weit.
    //   Beim normalen Umschauen dreht der Kopf, er kippt kaum. Danach erst wieder, wenn er gerade war.
    // - Nicken: schnell runter und gleich wieder hoch, innerhalb von k_NickFenster.
    public class KopfGesten
    {
        public const float k_NeigeWinkel = 22f;      // Grad Seitenneigung (14 löste im Spiel 4 mal in 45 s ungewollt aus)
        public const float k_NeigeTempo = 110f;      // Grad pro Sekunde
        public const float k_Gerade = 7f;            // darunter ist der Kopf wieder gerade
        public const float k_NickTempo = 90f;        // Grad pro Sekunde nach unten
        public const float k_NickTiefe = 9f;         // Grad, so weit mindestens runter
        public const float k_NickFenster = 0.55f;    // s für runter und wieder hoch
        public const float k_Sperre = 0.5f;          // s nach einer Geste

        readonly List<(float t, float neigung, float nick)> m_Verlauf = new();
        bool m_NeigenScharf = true;
        float m_GesperrtBis;

        public float LetzteNeigung { get; private set; }
        public float LetzterNick { get; private set; }

        // Seitenneigung in Grad, positiv nach links gekippt (rechtes Ohr oben). Nick positiv nach unten.
        public static float Neigung(Quaternion kopf) => Mathf.Asin(Mathf.Clamp(Vector3.Dot(kopf * Vector3.right, Vector3.up), -1f, 1f)) * Mathf.Rad2Deg;
        public static float Nick(Quaternion kopf) => Mathf.Asin(Mathf.Clamp(-Vector3.Dot(kopf * Vector3.forward, Vector3.up), -1f, 1f)) * Mathf.Rad2Deg;

        public KopfGeste Schritt(float t, Quaternion kopf)
        {
            var n = Neigung(kopf);
            var k = Nick(kopf);
            LetzteNeigung = n; LetzterNick = k;
            m_Verlauf.Add((t, n, k));
            while (m_Verlauf.Count > 0 && t - m_Verlauf[0].t > k_NickFenster) m_Verlauf.RemoveAt(0);
            if (Mathf.Abs(n) < k_Gerade) m_NeigenScharf = true;
            if (t < m_GesperrtBis) return KopfGeste.Keine;

            // Neigen: über die letzten 0,3 s schnell genug gekippt und weit genug
            if (m_NeigenScharf && Mathf.Abs(n) >= k_NeigeWinkel)
            {
                for (var i = m_Verlauf.Count - 1; i >= 0; i--)
                {
                    var dt = t - m_Verlauf[i].t;
                    if (dt > 0.3f) break;
                    if (dt < 0.04f) continue;
                    var tempo = (n - m_Verlauf[i].neigung) / dt;
                    if (Mathf.Abs(tempo) >= k_NeigeTempo && Mathf.Sign(tempo) == Mathf.Sign(n))
                    {
                        m_NeigenScharf = false;
                        m_GesperrtBis = t + k_Sperre;
                        m_Verlauf.Clear();
                        return n > 0f ? KopfGeste.NeigenLinks : KopfGeste.NeigenRechts;
                    }
                }
            }

            // Nicken: der tiefste Punkt liegt im Fenster, davor ging es schnell runter, danach wieder hoch
            if (m_Verlauf.Count >= 4)
            {
                var tief = 0;
                for (var i = 1; i < m_Verlauf.Count; i++) if (m_Verlauf[i].nick > m_Verlauf[tief].nick) tief = i;
                if (tief > 0 && tief < m_Verlauf.Count - 1)
                {
                    var start = m_Verlauf[0];
                    var unten = m_Verlauf[tief];
                    var runter = unten.nick - start.nick;
                    var hoch = unten.nick - k;
                    var dauer = Mathf.Max(0.02f, unten.t - start.t);
                    if (runter >= k_NickTiefe && hoch >= k_NickTiefe * 0.6f && runter / dauer >= k_NickTempo)
                    {
                        m_GesperrtBis = t + k_Sperre;
                        m_Verlauf.Clear();
                        return KopfGeste.Nicken;
                    }
                }
            }
            return KopfGeste.Keine;
        }
    }

    // Brücke zur Spracherkennung auf dem iPhone (Plugins/iOS/KampfSprache.mm). Im Editor gibt es
    // keine, dort bleibt die Stimme aus.
    public static class KampfSprache
    {
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void KampfSpracheStarten();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void KampfSpracheStoppen();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int KampfSpracheZustand();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int KampfSpracheRunde();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern string KampfSpracheText();
        public static void Starten() => KampfSpracheStarten();
        public static void Stoppen() => KampfSpracheStoppen();
        public static int Zustand => KampfSpracheZustand();
        public static int Runde => KampfSpracheRunde();
        public static string Text => KampfSpracheText();
#else
        public static void Starten() { }
        public static void Stoppen() { }
        public static int Zustand => 0;
        public static int Runde => 0;
        public static string Text => "";
#endif

        public static string Beschreibung(int zustand) => zustand switch
        {
            2 => "Stimme: hört zu",
            1 => "Stimme: wartet auf Erlaubnis",
            -1 => "Stimme: nicht erlaubt (Einstellungen > CardboardXR)",
            -2 => "Stimme: Fehler, versucht es neu",
            _ => "Stimme: aus",
        };
    }
}
