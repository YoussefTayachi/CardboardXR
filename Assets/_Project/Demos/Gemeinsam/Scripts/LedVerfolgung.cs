using System;
using System.Collections.Generic;
using CardboardXR.Hands;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace CardboardXR.Demos.Gemeinsam
{
    // Verfolgt die LED der VR-Fackel im Kamerabild: wohin sie zeigt (Richtung vom Kopf in der Welt) und
    // ob sie gewischt wurde (links, rechts, hoch, runter). Ergänzt das Handtracking: ein farbiger
    // Leuchtpunkt ist auch bei schnellen Bewegungen und im Dunkeln leichter zu finden als eine Hand.
    // Grenze: nur solange die Fackel im Kamerabild ist (gut 68 mal 42 Grad vor dir).
    //
    //   LedVerfolgung.Starten(core.Head)   (setzt die Fackel-LED auf Magenta), LedVerfolgung.Stoppen()
    //   LedVerfolgung.Sichtbar, .Richtung, .ZuletztGesehen
    //   LedVerfolgung.Gewischt (Ereignis) oder LedVerfolgung.NaechsterWisch() zum Abfragen
    // Holt sich das Kamerabild selbst (30-mal pro Sekunde, 320 Pixel breit), unabhängig vom Handtracking.
    // Logs [LED].
    public class LedVerfolgung : MonoBehaviour
    {
        public static readonly Color k_Suchfarbe = new(1f, 0f, 1f);
        const int k_Breite = 320;
        const float k_Takt = 1f / 30f;
        const float k_Sperre = 0.45f;

        public static event Action<Wisch> Gewischt;
        public static bool Sichtbar { get; private set; }
        public static Vector3 Richtung { get; private set; } = Vector3.forward;
        public static float ZuletztGesehen { get; private set; } = -10f;
        public static int Pixel { get; private set; }

        static LedVerfolgung s_Instanz;
        static readonly Queue<Wisch> s_Warteschlange = new();

        Transform m_Kopf;
        ARCameraManager m_Kamera;
        Vector2 m_BildX = Vector2.right, m_BildY = Vector2.down;
        bool m_Achsen;
        NativeArray<byte> m_Bild;
        byte[] m_Puffer;
        float m_Naechstes, m_Gesperrt, m_LogAb;
        int m_Bilder, m_Funde;
        readonly List<(float zeit, Vector3 richtung)> m_Verlauf = new();

        public static void Starten(Transform kopf)
        {
            if (s_Instanz != null) { s_Instanz.m_Kopf = kopf; return; }
            var go = new GameObject("LED-Verfolgung");
            s_Instanz = go.AddComponent<LedVerfolgung>();
            s_Instanz.m_Kopf = kopf;
            Fackel.FesteFarbe = k_Suchfarbe;
            Fackel.Farbe(k_Suchfarbe);
            Debug.Log("[LED] Verfolgung gestartet");
        }

        public static void Stoppen()
        {
            if (s_Instanz != null) Destroy(s_Instanz.gameObject);
            s_Instanz = null;
            Fackel.FesteFarbe = null;
            Sichtbar = false;
            s_Warteschlange.Clear();
        }

        // Wohin gezielt wird: die LED, wenn sie eben noch zu sehen war, sonst der Blick.
        public static Vector3 Ziel(Transform kopf) => Time.unscaledTime - ZuletztGesehen < 0.3f ? Richtung : kopf.forward;

        public static Wisch NaechsterWisch() => s_Warteschlange.Count > 0 ? s_Warteschlange.Dequeue() : Wisch.Keiner;

        void OnEnable()
        {
            m_Kamera = FindAnyObjectByType<ARCameraManager>();
            if (m_Kamera != null) m_Kamera.frameReceived += BeimBild;
            else Debug.LogWarning("[LED] Keine AR-Kamera gefunden");
        }

        void OnDisable()
        {
            if (m_Kamera != null) m_Kamera.frameReceived -= BeimBild;
            if (m_Bild.IsCreated) m_Bild.Dispose();
        }

        void BeimBild(ARCameraFrameEventArgs args)
        {
            if (m_Achsen || !args.displayMatrix.HasValue) return;
            HandGeometry.ImageAxesOnScreen(args.displayMatrix.Value, out m_BildX, out m_BildY);
            m_Achsen = true;
            Debug.Log($"[LED] Bildachsen x {m_BildX}, y {m_BildY}");
        }

        void Update()
        {
            var t = Time.unscaledTime;
            if (m_Kamera == null || m_Kopf == null || !m_Achsen || t < m_Naechstes) return;
            m_Naechstes = t + k_Takt;
            if (!Bild(out var breite, out var hoehe, out var brennweite, out var hauptpunkt)) return;
            m_Bilder++;
            if (LedSuche.Finde(m_Puffer, breite, hoehe, out var mitte, out var anzahl))
            {
                m_Funde++;
                Pixel = anzahl;
                Sichtbar = true;
                ZuletztGesehen = t;
                Richtung = m_Kopf.rotation * LedSuche.Strahl(mitte, brennweite, hauptpunkt, m_BildX, m_BildY);
                m_Verlauf.Add((t, Richtung));
            }
            else if (t - ZuletztGesehen > 0.25f)
            {
                Sichtbar = false;
                m_Verlauf.Clear();
            }
            while (m_Verlauf.Count > 0 && t - m_Verlauf[0].zeit > 0.5f) m_Verlauf.RemoveAt(0);

            if (t >= m_Gesperrt)
            {
                var w = LedSuche.Erkenne(m_Verlauf, m_Kopf.right, Vector3.up, out var winkel);
                if (w != Wisch.Keiner)
                {
                    m_Gesperrt = t + k_Sperre;
                    m_Verlauf.Clear();
                    if (s_Warteschlange.Count < 16) s_Warteschlange.Enqueue(w);
                    Debug.Log($"[LED] Wisch {w} ({winkel * Mathf.Rad2Deg:F0} Grad)");
                    Gewischt?.Invoke(w);
                }
            }
            if (t >= m_LogAb)
            {
                m_LogAb = t + 3f;
                Debug.Log($"[LED] {m_Funde}/{m_Bilder} Bilder mit LED, zuletzt {Pixel} Pixel, Bild {breite}x{hoehe}");
                m_Bilder = m_Funde = 0;
            }
        }

        // Holt das neueste Kamerabild klein als RGBA in m_Puffer, mit passender Brennweite.
        bool Bild(out int breite, out int hoehe, out Vector2 brennweite, out Vector2 hauptpunkt)
        {
            breite = hoehe = 0; brennweite = hauptpunkt = default;
            if (!m_Kamera.TryAcquireLatestCpuImage(out var bild)) return false;
            using (bild)
            {
                if (!m_Kamera.TryGetIntrinsics(out var intrinsik)) return false;
                var teiler = Mathf.Max(1, Mathf.CeilToInt(bild.width / (float)k_Breite));
                breite = bild.width / teiler; hoehe = bild.height / teiler;
                var laenge = breite * hoehe * 4;
                if (!m_Bild.IsCreated || m_Bild.Length != laenge)
                {
                    if (m_Bild.IsCreated) m_Bild.Dispose();
                    m_Bild = new NativeArray<byte>(laenge, Allocator.Persistent);
                    m_Puffer = new byte[laenge];
                }
                bild.Convert(new XRCpuImage.ConversionParams
                {
                    inputRect = new RectInt(0, 0, bild.width, bild.height),
                    outputDimensions = new Vector2Int(breite, hoehe),
                    outputFormat = TextureFormat.RGBA32,
                    transformation = XRCpuImage.Transformation.None,
                }, m_Bild);
                m_Bild.CopyTo(m_Puffer);
                var skala = new Vector2((float)breite / intrinsik.resolution.x, (float)hoehe / intrinsik.resolution.y);
                brennweite = Vector2.Scale(intrinsik.focalLength, skala);
                hauptpunkt = Vector2.Scale(intrinsik.principalPoint, skala);
            }
            return true;
        }
    }
}
