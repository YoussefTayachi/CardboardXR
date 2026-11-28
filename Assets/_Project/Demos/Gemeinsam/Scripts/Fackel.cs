using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Gemeinsam
{
    public enum FackelEreignis { Kurz = 1, Lang = 2, Doppelt = 3 }

    // Die VR-Fackel: ein M5Stack Atom Lite in der Hand, per Bluetooth LE (Firmware in
    // Hardware/Fackel/fackel/fackel.ino). Ein Knopf, der zuverlässig auslöst, und eine LED, die die
    // Farbe zeigt. Keine Bewegungsmessung: die Richtung kommt weiter aus dem Blick oder der Hand.
    //
    // Für alle Spiele gemeinsam, ganz statisch:
    //   Fackel.Starten() / Fackel.Stoppen()
    //   Fackel.Verbunden, Fackel.Gedrueckt, Fackel.Zustand (Text fürs Panel), Fackel.Status
    //   Fackel.NaechstesEreignis(): 0 keins, 1 kurz, 2 lang, 3 doppelt (Warteschlange, zum Abfragen im Update)
    //   oder die Ereignisse Fackel.Ereignis und Fackel.Knopf
    //   Fackel.Farbe(Color), Fackel.Blitzen(Color)
    // Im Editor gibt es keine Verbindung (leere Attrappe); Testen nur auf dem iPhone. Logs [Fackel].
    public class Fackel : MonoBehaviour
    {
        public enum Zustaende { Aus = 0, Sucht = 1, Verbindet = 2, Verbunden = 3, KeinBluetooth = 4 }

        public static event Action<FackelEreignis> Ereignis;
        public static event Action<bool> Knopf;   // true gedrückt, false losgelassen

        public static Zustaende Status { get; private set; }
        public static bool Verbunden => Status == Zustaende.Verbunden;
        public static bool Gedrueckt { get; private set; }
        public static string Zustand => Status switch
        {
            Zustaende.Verbunden => "Fackel verbunden",
            Zustaende.Sucht => "Fackel wird gesucht",
            Zustaende.Verbindet => "Fackel verbindet",
            Zustaende.KeinBluetooth => "Bluetooth aus",
            _ => "keine Fackel",
        };

        static Fackel s_Instanz;
        static Color32 s_Farbe = new(255, 255, 255, 255);
        static readonly Queue<int> s_Warteschlange = new();
        Zustaende m_Vorher = Zustaende.Aus;

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void FackelStarten();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int FackelStatus();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int FackelNaechstes();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void FackelFarbe(int r, int g, int b);
#else
        static void FackelStarten() { }
        static int FackelStatus() => 0;
        static int FackelNaechstes() => 0;
        static void FackelFarbe(int r, int g, int b) { }
#endif

        // Startet die Suche (einmal reicht, mehrfach schadet nicht). Bleibt über Szenenwechsel bestehen.
        public static void Starten()
        {
            if (s_Instanz != null) return;
            var go = new GameObject("VR-Fackel");
            DontDestroyOnLoad(go);
            s_Instanz = go.AddComponent<Fackel>();
            FackelStarten();
            Debug.Log("[Fackel] Suche gestartet");
        }

        // Hört auf zu lesen und leert die Warteschlange. Die Bluetooth-Verbindung selbst bleibt, damit ein
        // anderes Spiel sie sofort wieder hat.
        public static void Stoppen()
        {
            if (s_Instanz != null) Destroy(s_Instanz.gameObject);
            s_Instanz = null;
            s_Warteschlange.Clear();
        }

        public static int NaechstesEreignis() => s_Warteschlange.Count > 0 ? s_Warteschlange.Dequeue() : 0;

        // Solange die LED-Verfolgung läuft, bleibt die LED in der Suchfarbe (Magenta): andere Farben und
        // Blitzen würden die Kamera die LED verlieren lassen. Die Spielfarbe wird gemerkt.
        public static Color? FesteFarbe { get; set; }

        // LED-Farbe; wird nachgereicht, wenn die Fackel erst später verbunden ist.
        public static void Farbe(Color c)
        {
            s_Farbe = FesteFarbe ?? c;
            FackelFarbe(s_Farbe.r, s_Farbe.g, s_Farbe.b);
        }

        // Kurz in einer anderen Farbe aufleuchten, dann zurück zur gesetzten Farbe.
        public static void Blitzen(Color c, float dauer = 0.25f)
        {
            if (FesteFarbe.HasValue) return;
            FackelFarbe((int)(c.r * 255), (int)(c.g * 255), (int)(c.b * 255));
            if (s_Instanz == null) return;
            s_Instanz.CancelInvoke(nameof(Zurueck));
            s_Instanz.Invoke(nameof(Zurueck), dauer);
        }

        void Zurueck() => FackelFarbe(s_Farbe.r, s_Farbe.g, s_Farbe.b);

        void Update()
        {
            Status = (Zustaende)FackelStatus();
            if (Status != m_Vorher)
            {
                Debug.Log($"[Fackel] {Status}");
                if (Status == Zustaende.Verbunden) FackelFarbe(s_Farbe.r, s_Farbe.g, s_Farbe.b);
                m_Vorher = Status;
            }
            for (var i = 0; i < 16; i++)
            {
                var e = FackelNaechstes();
                if (e == 0) break;
                if (e == 10 || e == 11)
                {
                    Gedrueckt = e == 10;
                    Knopf?.Invoke(Gedrueckt);
                }
                else if (e >= 1 && e <= 3)
                {
                    Debug.Log($"[Fackel] Ereignis {(FackelEreignis)e}");
                    if (s_Warteschlange.Count < 32) s_Warteschlange.Enqueue(e);
                    Ereignis?.Invoke((FackelEreignis)e);
                }
            }
        }
    }
}
