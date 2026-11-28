using System;
using UnityEngine;

namespace CardboardXR.Demos.Gemeinsam
{
    public enum FackelEreignis { Kurz = 1, Lang = 2, Doppelt = 3 }

    // Die VR-Fackel: ein M5Stack Atom Lite in der Hand, per Bluetooth LE (Firmware in
    // Hardware/Fackel/fackel/fackel.ino). Ein Knopf, der zuverlässig auslöst, und eine LED, die die
    // Farbe zeigt. Keine Bewegungsmessung: die Richtung kommt weiter aus dem Blick oder der Hand.
    // Für alle Spiele gemeinsam: Fackel.Instanz sucht von selbst nach der Fackel, sobald sie das erste
    // Mal gebraucht wird, und bleibt über Szenenwechsel bestehen. Ereignisse kommen im Update auf dem
    // Hauptfaden. Ohne iPhone (Editor) gibt es keine Verbindung; Testen nur auf dem Gerät.
    // Logs [Fackel].
    public class Fackel : MonoBehaviour
    {
        public enum Zustand { Aus = 0, Sucht = 1, Verbindet = 2, Verbunden = 3, KeinBluetooth = 4 }

        public event Action<FackelEreignis> Ereignis;
        public event Action<bool> Knopf;   // true gedrückt, false losgelassen

        public Zustand Status { get; private set; }
        public bool Verbunden => Status == Zustand.Verbunden;
        public bool Gedrueckt { get; private set; }

        static Fackel s_Instanz;
        Color32 m_Farbe = new(255, 255, 255, 255);
        Zustand m_Vorher = Zustand.Aus;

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

        public static Fackel Instanz
        {
            get
            {
                if (s_Instanz != null) return s_Instanz;
                var go = new GameObject("VR-Fackel");
                DontDestroyOnLoad(go);
                s_Instanz = go.AddComponent<Fackel>();
                FackelStarten();
                Debug.Log("[Fackel] Suche gestartet");
                return s_Instanz;
            }
        }

        // LED-Farbe der Fackel; wird nachgereicht, wenn die Fackel erst später verbunden ist.
        public void Farbe(Color c)
        {
            m_Farbe = c;
            FackelFarbe(m_Farbe.r, m_Farbe.g, m_Farbe.b);
        }

        // Kurz in einer anderen Farbe aufleuchten, dann zurück zur gesetzten Farbe.
        public void Blitzen(Color c, float dauer = 0.25f)
        {
            var alt = m_Farbe;
            FackelFarbe((int)(c.r * 255), (int)(c.g * 255), (int)(c.b * 255));
            CancelInvoke(nameof(Zurueck));
            Invoke(nameof(Zurueck), dauer);
            m_Farbe = alt;
        }

        void Zurueck() => FackelFarbe(m_Farbe.r, m_Farbe.g, m_Farbe.b);

        void Update()
        {
            Status = (Zustand)FackelStatus();
            if (Status != m_Vorher)
            {
                Debug.Log($"[Fackel] {Status}");
                if (Status == Zustand.Verbunden) FackelFarbe(m_Farbe.r, m_Farbe.g, m_Farbe.b);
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
                    Ereignis?.Invoke((FackelEreignis)e);
                }
            }
        }

        public static string Text(Zustand z) => z switch
        {
            Zustand.Verbunden => "Fackel verbunden",
            Zustand.Sucht => "Fackel wird gesucht",
            Zustand.Verbindet => "Fackel verbindet",
            Zustand.KeinBluetooth => "Bluetooth aus",
            _ => "keine Fackel",
        };
    }
}
