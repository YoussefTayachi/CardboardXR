using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Zwei Spieler im selben WLAN, ohne Server. Einer erstellt das Spiel (wartet auf Port k_Port), der
    // andere tritt bei: er schickt ein "HALLO" an alle 254 Adressen seines Netzes (einzeln, weil iOS
    // Rundrufe ohne Sonderrecht nicht erlaubt), der Ersteller antwortet. Danach schicken beide
    // 20-mal pro Sekunde ihren Zustand und bei Bedarf Ereignisse (Technik gewirkt, getroffen, K.O.).
    // Ereignisse gehen dreimal raus, der Empfänger verwirft Doppelte über ihre Nummer.
    // Nachrichten sind Text mit | getrennt, Zahlen mit Punkt (InvariantCulture).
    public class DuellNetz : MonoBehaviour
    {
        public const int k_Port = 47810;
        const float k_Takt = 0.05f;
        const float k_Zeitlimit = 6f;

        public enum Rolle { Ersteller, Beitretender }
        public Rolle Meine { get; private set; }
        public bool Verbunden { get; private set; }
        public string Status { get; private set; } = "";
        public string EigeneAdresse { get; private set; } = "";
        public Element GegnerElement { get; private set; }

        // Zustand des anderen (in seinem Arena-Raum, noch nicht gespiegelt)
        public Vector3 GegnerKopf { get; private set; }
        public float GegnerGier { get; private set; }
        public int GegnerLeben { get; private set; } = DuellRegeln.k_Leben;

        public event Action<string[]> Ereignis;   // W, T, K, N
        public event Action Verbindung;

        UdpClient m_Udp;
        Thread m_Empfang;
        volatile bool m_Laeuft;
        readonly ConcurrentQueue<(string text, IPEndPoint von)> m_Eingang = new();
        IPEndPoint m_Gegenueber;
        Element m_Element;
        float m_LetzterEmpfang, m_NaechsterTakt, m_NaechsteSuche;
        int m_Nummer;
        readonly HashSet<string> m_Gesehen = new();
        readonly List<(string text, int rest, float wann)> m_Wiederholen = new();
        Func<(Vector3 kopf, float gier, int leben)> m_Zustand;

        static readonly CultureInfo k_C = CultureInfo.InvariantCulture;

        public void Starten(Rolle rolle, Element element, Func<(Vector3 kopf, float gier, int leben)> zustand)
        {
            Meine = rolle; m_Element = element; m_Zustand = zustand;
            EigeneAdresse = LokaleAdresse()?.ToString() ?? "?";
            try
            {
                m_Udp = rolle == Rolle.Ersteller ? new UdpClient(k_Port) : new UdpClient(0);
                m_Udp.Client.ReceiveTimeout = 500;
            }
            catch (Exception e)
            {
                Status = "Netz geht nicht: " + e.Message;
                Debug.LogWarning("[Duell] Netz: " + e.Message);
                return;
            }
            m_Laeuft = true;
            m_Empfang = new Thread(Empfangen) { IsBackground = true, Name = "Duell Netz" };
            m_Empfang.Start();
            Status = rolle == Rolle.Ersteller ? $"Warte auf Mitspieler ({EigeneAdresse})" : "Suche Spiel im WLAN";
            Debug.Log($"[Duell] Netz gestartet als {rolle}, Adresse {EigeneAdresse}");
        }

        public void Beenden()
        {
            m_Laeuft = false;
            try { m_Udp?.Close(); } catch { }
            m_Udp = null;
            Verbunden = false;
        }

        void OnDestroy() => Beenden();

        void Empfangen()
        {
            var von = new IPEndPoint(IPAddress.Any, 0);
            while (m_Laeuft)
            {
                try
                {
                    var daten = m_Udp.Receive(ref von);
                    m_Eingang.Enqueue((Encoding.UTF8.GetString(daten), new IPEndPoint(von.Address, von.Port)));
                }
                catch (SocketException) { }
                catch (ObjectDisposedException) { return; }
                catch (Exception e) { Debug.LogWarning("[Duell] Netz Empfang: " + e.Message); }
            }
        }

        void Senden(string text, IPEndPoint an)
        {
            if (m_Udp == null || an == null) return;
            try { var b = Encoding.UTF8.GetBytes(text); m_Udp.Send(b, b.Length, an); }
            catch (Exception e) { Debug.LogWarning("[Duell] Netz Senden: " + e.Message); }
        }

        // Ereignis an den anderen, dreimal mit Abstand, damit ein verlorenes Paket nicht schadet.
        public void Melden(params string[] teile)
        {
            var text = $"E|{++m_Nummer}|{string.Join("|", teile)}";
            Senden(text, m_Gegenueber);
            m_Wiederholen.Add((text, 2, Time.unscaledTime + 0.04f));
        }

        void Update()
        {
            var t = Time.unscaledTime;
            while (m_Eingang.TryDequeue(out var n)) Verarbeiten(n.text, n.von, t);

            if (!Verbunden && Meine == Rolle.Beitretender && t >= m_NaechsteSuche && m_Udp != null)
            {
                m_NaechsteSuche = t + 1.5f;
                Suchen();
            }
            if (Verbunden && t - m_LetzterEmpfang > k_Zeitlimit)
            {
                Verbunden = false;
                Status = "Verbindung verloren";
                Debug.Log("[Duell] Netz: Verbindung verloren");
            }
            if (Verbunden && t >= m_NaechsterTakt && m_Zustand != null)
            {
                m_NaechsterTakt = t + k_Takt;
                var z = m_Zustand();
                Senden($"S|{Z(z.kopf.x)}|{Z(z.kopf.y)}|{Z(z.kopf.z)}|{Z(z.gier)}|{z.leben}", m_Gegenueber);
            }
            for (var i = m_Wiederholen.Count - 1; i >= 0; i--)
            {
                var w = m_Wiederholen[i];
                if (t < w.wann) continue;
                Senden(w.text, m_Gegenueber);
                if (w.rest <= 1) m_Wiederholen.RemoveAt(i);
                else m_Wiederholen[i] = (w.text, w.rest - 1, t + 0.05f);
            }
        }

        void Verarbeiten(string text, IPEndPoint von, float t)
        {
            var teile = text.Split('|');
            if (teile.Length == 0) return;
            switch (teile[0])
            {
                case "HALLO" when Meine == Rolle.Ersteller:
                    if (Verbunden && !von.Equals(m_Gegenueber)) return;   // schon jemand da
                    m_Gegenueber = von;
                    if (teile.Length > 1 && int.TryParse(teile[1], out var e1)) GegnerElement = (Element)e1;
                    Senden($"WILLKOMMEN|{(int)m_Element}", von);
                    Verbinden(t);
                    return;
                case "WILLKOMMEN" when Meine == Rolle.Beitretender:
                    m_Gegenueber = von;
                    if (teile.Length > 1 && int.TryParse(teile[1], out var e2)) GegnerElement = (Element)e2;
                    Verbinden(t);
                    return;
            }
            if (m_Gegenueber == null || !von.Address.Equals(m_Gegenueber.Address)) return;
            m_LetzterEmpfang = t;
            if (teile[0] == "S" && teile.Length >= 6)
            {
                GegnerKopf = new Vector3(F(teile[1]), F(teile[2]), F(teile[3]));
                GegnerGier = F(teile[4]);
                if (int.TryParse(teile[5], out var l)) GegnerLeben = l;
            }
            else if (teile[0] == "E" && teile.Length >= 3)
            {
                if (!m_Gesehen.Add(teile[1])) return;
                var inhalt = new string[teile.Length - 2];
                Array.Copy(teile, 2, inhalt, 0, inhalt.Length);
                Ereignis?.Invoke(inhalt);
            }
        }

        void Verbinden(float t)
        {
            var neu = !Verbunden;
            Verbunden = true;
            m_LetzterEmpfang = t;
            Status = $"Verbunden mit {m_Gegenueber.Address}";
            if (neu)
            {
                Debug.Log($"[Duell] Netz verbunden mit {m_Gegenueber}, Gegner-Element {GegnerElement}");
                Verbindung?.Invoke();
            }
        }

        // Fragt alle Adressen des eigenen /24-Netzes an.
        void Suchen()
        {
            var ich = LokaleAdresse();
            if (ich == null) { Status = "Kein WLAN gefunden"; return; }
            var b = ich.GetAddressBytes();
            var gruss = Encoding.UTF8.GetBytes($"HALLO|{(int)m_Element}");
            for (var i = 1; i < 255; i++)
            {
                if (i == b[3]) continue;
                try { m_Udp.Send(gruss, gruss.Length, new IPEndPoint(new IPAddress(new[] { b[0], b[1], b[2], (byte)i }), k_Port)); }
                catch { }
            }
        }

        // Die IPv4-Adresse im WLAN (en0 auf dem iPhone), sonst die erste private Adresse.
        public static IPAddress LokaleAdresse()
        {
            IPAddress beste = null;
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var a in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (a.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        var b = a.Address.GetAddressBytes();
                        var privat = b[0] == 10 || (b[0] == 192 && b[1] == 168) || (b[0] == 172 && b[1] >= 16 && b[1] <= 31);
                        if (!privat) continue;
                        if (ni.Name == "en0") return a.Address;
                        beste ??= a.Address;
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("[Duell] Netz Adresse: " + e.Message); }
            return beste;
        }

        public static string Z(float f) => f.ToString("0.###", k_C);
        public static float F(string s) => float.TryParse(s, NumberStyles.Float, k_C, out var f) ? f : 0f;
    }
}
