using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CardboardXR.Demos.Duell
{
    // Der Ablauf eines Duells: der Bändiger steht mindestens k_MinAbstand vom Spieler entfernt, ein Kampfring
    // am Boden, Geschosse beider Seiten mit Leuchtspuren, Bodenwellen aus Steinstacheln, Steinwände,
    // Treffer und Runden (wer zuerst zwei gewinnt). Der Spieler ist sein Kopf: eine Kapsel vom Kopf bis
    // zum Boden. Ausweichen heißt wirklich zur Seite gehen oder sich ducken. Alles in Metern. Logs [Duell].
    public class DuellSpiel : MonoBehaviour
    {
        public const float k_MinAbstand = 5f;     // m, so weit steht der Gegner mindestens weg
        public const float k_Seitraum = 1.6f;     // m, so weit bewegt er sich zur Seite

        class Geschoss
        {
            public Technik T;
            public bool VomSpieler;
            public GameObject Go;
            public Vector3 Pos, Tempo;
            public float Radius;
            public float StartBis;            // bis dahin wird gehalten oder steigt aus dem Boden
            public Func<Vector3> Halter;      // gehalten: folgt diesem Punkt
            public Vector3 AufstiegVon, AufstiegNach;
            public float AufstiegAb, Geboren;
            public float Strecke, Gelaufen, NaechsterStachel;
            public bool Weg;
        }

        class Wand
        {
            public GameObject Go;
            public bool VomSpieler;
            public int Treffer;
            public float Bis, Ab;
            public Vector3 Mitte, Normale;
            public readonly List<(Transform t, float hoehe, float verzug)> Platten = new();
            public const float Breite = 1.5f, Hoehe = 1.5f, Dicke = 0.35f;
        }

        public int SpielerLeben { get; private set; }
        public int GegnerLeben { get; private set; }
        public float SpielerKraft { get; private set; }
        public int SiegeSpieler { get; private set; }
        public int SiegeGegner { get; private set; }
        public bool Laeuft { get; private set; }
        public bool Pausiert { get; set; }
        public float Abstand { get; private set; }
        public int Kombo { get; private set; }
        float m_KomboBis;
        Vector3 Ringmitte => m_GegnerBasis + m_ZuSpieler * (Abstand * 0.5f);
        Vector3 AnsageOrt => Ringmitte + m_ZuSpieler * -0.6f + Vector3.up * 2.3f;
        public event Action<string> Meldung;
        public event Action<int> SpielerGetroffen;

        Transform m_Kopf;
        float m_Boden;
        Baendiger m_Gegner;
        Vector3 m_GegnerBasis, m_Seitlich, m_ZuSpieler;
        float m_Seitwaerts, m_NeuesSeitziel;
        readonly List<Geschoss> m_Geschosse = new();
        readonly List<Wand> m_Waende = new();
        float m_NaechsterAngriff, m_AngriffAb;
        Technik m_Geplant;
        bool m_Holt, m_RechteFaust;
        Geschoss m_GehaltenerAngriff;
        float m_RundeWeiterAb = -1f;
        int m_Runde;

        public Vector3 GegnerZiel => m_Gegner != null ? m_Gegner.Kernpunkt : m_GegnerBasis + Vector3.up * 1.3f;
        Vector3 SpielerUnten => new(m_Kopf.position.x, m_Boden + 0.1f, m_Kopf.position.z);
        Vector3 SpielerOben => m_Kopf.position - Vector3.up * 0.05f;
        Vector3 SpielerBrust => m_Kopf.position - Vector3.up * 0.32f;
        Vector3 GegnerUnten => m_Gegner.transform.position + Vector3.up * 0.25f;
        Vector3 GegnerOben => m_Gegner.transform.position + Vector3.up * 1.7f;

        public static DuellSpiel Bauen(Transform anker, Transform kopf)
        {
            var go = new GameObject("Duell Spiel");
            go.transform.SetParent(anker, false);
            var s = go.AddComponent<DuellSpiel>();
            s.m_Kopf = kopf;
            Zuschauen.Kopf = kopf;
            s.m_Boden = anker.position.y;

            // Gegner mindestens k_MinAbstand vom Spieler, in der Richtung, in die der Spieler gezeigt hat
            var fuss = new Vector3(kopf.position.x, s.m_Boden, kopf.position.z);
            var weg = anker.position - fuss; weg.y = 0f;
            if (weg.sqrMagnitude < 0.01f) { weg = kopf.forward; weg.y = 0f; }
            var gesetzt = weg.magnitude;
            weg = weg.normalized * Mathf.Max(gesetzt, k_MinAbstand);
            s.m_GegnerBasis = fuss + weg;
            s.Abstand = weg.magnitude;
            s.m_ZuSpieler = -weg.normalized;
            s.m_Seitlich = Vector3.Cross(Vector3.up, s.m_ZuSpieler);
            Debug.Log($"[Duell] Gegner gesetzt bei {gesetzt:F1} m, steht bei {s.Abstand:F1} m");
            s.BaueRing();

            // Unsichtbarer Boden, damit Brocken liegen bleiben
            var boden = new GameObject("Boden").AddComponent<BoxCollider>();
            boden.transform.SetParent(go.transform, false);
            boden.transform.position = new Vector3(fuss.x, s.m_Boden - 0.05f, fuss.z) + weg * 0.5f;
            boden.size = new Vector3(20f, 0.1f, 20f);
            return s;
        }

        void BaueRing()
        {
            var mitte = m_GegnerBasis + m_ZuSpieler * (Abstand * 0.5f);
            var radius = Abstand * 0.5f + 1.1f;
            var ring = new GameObject("Ring").transform;
            ring.SetParent(transform, false);
            ring.position = new Vector3(mitte.x, m_Boden + 0.006f, mitte.z);
            const int n = 72;
            var puls = ring.gameObject.AddComponent<RingPuls>();
            for (var i = 0; i < n; i++)
            {
                var w = i * Mathf.PI * 2f / n;
                var p = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w)) * radius;
                var teil = DuellFx.Flaechenteil(PrimitiveType.Cube, ring, p, new Vector3(0.03f, 0.003f, radius * Mathf.PI * 2f / n * 0.82f), new Color(1f, 0.5f, 0.15f, 0.45f));
                teil.transform.localRotation = Quaternion.Euler(0f, -w * Mathf.Rad2Deg, 0f);
                puls.Teile.Add(teil.GetComponent<Renderer>());
            }
            // Mittellinie aus glühenden Rissen
            for (var i = -3; i <= 3; i++)
            {
                var a = mitte + m_Seitlich * (i * 0.42f) + m_ZuSpieler * Random.Range(-0.08f, 0.08f);
                var b = a + m_Seitlich * 0.34f + m_ZuSpieler * Random.Range(-0.1f, 0.1f);
                a.y = b.y = m_Boden;
                DuellFx.Riss(ring, a, b, new Color(1f, 0.35f, 0.08f, 0.45f), float.PositiveInfinity).transform.SetParent(ring, true);
            }
            Debug.Log($"[Duell] Ring Radius {radius:F1} m");
        }

        public void Neustart(bool ganzesDuell)
        {
            foreach (var g in m_Geschosse) if (g.Go != null) Destroy(g.Go);
            m_Geschosse.Clear();
            foreach (var w in m_Waende) if (w.Go != null) Destroy(w.Go);
            m_Waende.Clear();
            if (m_Gegner != null) Destroy(m_Gegner.gameObject);
            m_Gegner = Baendiger.Bauen(transform, m_GegnerBasis);
            m_Gegner.transform.rotation = Quaternion.LookRotation(m_ZuSpieler);
            m_Gegner.Ziel = m_Kopf;
            m_Seitwaerts = 0f;
            if (ganzesDuell) { SiegeSpieler = SiegeGegner = 0; m_Runde = 0; }
            m_Runde++;
            SpielerLeben = GegnerLeben = DuellRegeln.k_Leben;
            SpielerKraft = DuellRegeln.k_KraftMax;
            m_Holt = false; m_GehaltenerAngriff = null;
            m_NaechsterAngriff = Time.time + 3f;
            m_RundeWeiterAb = -1f;
            Laeuft = true;
            m_Gegner.ZeigeLeben(1f);
            Kombo = 0;
            Meldung?.Invoke($"Runde {m_Runde}. Schnipsen: Feuer · Stampfen: Fels · Hand offen: Wand");
            DuellHud.Ansage($"RUNDE {m_Runde}", $"Stand {SiegeSpieler} : {SiegeGegner}", new Color(0.4f, 0.9f, 1f), AnsageOrt, 1.1f);
            CancelInvoke(nameof(AnsageKampf));
            Invoke(nameof(AnsageKampf), 1.5f);
            Debug.Log($"[Duell] Runde {m_Runde} beginnt, Stand {SiegeSpieler}:{SiegeGegner}");
        }

        void AnsageKampf()
        {
            if (!Laeuft) return;
            DuellHud.Ansage("KAMPF!", null, new Color(1f, 0.6f, 0.15f), AnsageOrt, 0.8f);
            DuellKlang.Spielen(DuellKlang.Krachen, AnsageOrt, 0.5f);
        }

        public bool Bezahlbar(Technik t) => Laeuft && !Pausiert && DuellRegeln.Bezahlbar(SpielerKraft, t);

        // Der Spieler wirkt eine Technik. start ist, wo sie entsteht (Hand), blick die Blickrichtung.
        public bool Wirken(Technik t, Vector3 start, Vector3 blick)
        {
            if (t == Technik.Steinwand && m_Waende.Exists(x => x.VomSpieler)) return false;
            if (!Bezahlbar(t)) { Meldung?.Invoke("Zu wenig Kraft"); return false; }
            SpielerKraft -= DuellRegeln.Von(t).Kosten;
            var flach = blick; flach.y = 0f;
            if (flach.sqrMagnitude < 1e-4f) flach = m_Kopf.forward;
            flach.Normalize();
            var fuss = new Vector3(m_Kopf.position.x, m_Boden, m_Kopf.position.z);
            switch (t)
            {
                case Technik.Funke:
                case Technik.Flammenwurf:
                {
                    var g = Feuer(t, true, start);
                    g.Tempo = DuellRegeln.Zielrichtung(start, blick, GegnerZiel) * DuellRegeln.Von(t).Tempo;
                    DuellFx.Druckwelle(start, g.Tempo, t == Technik.Flammenwurf ? 0.5f : 0.3f, new Color(1f, 0.7f, 0.3f, 0.9f), 0.25f);
                    DuellFx.Abwurf(start, g.Tempo, t == Technik.Flammenwurf ? 0.6f : 0.4f);
                    DuellKlang.Spielen(DuellKlang.Fauchen, start, t == Technik.Flammenwurf ? 1f : 0.6f);
                    break;
                }
                case Technik.Steinfaust:
                {
                    var g = Fels(t, true, fuss + flach * 0.9f, SpielerBrust + flach * 0.75f, 0.28f);
                    g.Tempo = Vector3.zero;   // Richtung erst beim Abflug
                    DuellKlang.Spielen(DuellKlang.Grollen, fuss, 0.6f);
                    break;
                }
                case Technik.Felsstoss:
                    Welle(t, true, fuss + flach * 0.6f, m_Gegner.transform.position);
                    DuellFx.Druckwelle(fuss + Vector3.up * 0.02f, Vector3.up, 1.2f, new Color(0.8f, 0.7f, 0.55f, 0.7f), 0.45f);
                    break;
                case Technik.Steinwand:
                {
                    var zu = m_Gegner.transform.position - fuss; zu.y = 0f;
                    var n = zu.sqrMagnitude > 1e-4f ? zu.normalized : flach;
                    BaueWand(true, fuss + n * 0.8f, n);
                    break;
                }
            }
            Debug.Log($"[Duell] Spieler wirkt {t}, Kraft {SpielerKraft:F0}");
            GegnerReagiert(t);
            return true;
        }

        // ---------- Geschosse anlegen ----------

        Geschoss Feuer(Technik t, bool vomSpieler, Vector3 start)
        {
            var w = DuellRegeln.Von(t);
            var go = new GameObject(t.ToString());
            go.transform.SetParent(transform, false);
            go.transform.position = start;
            DuellFx.Feuerkugel(go.transform, w.Radius * 2.2f);
            DuellFx.Leuchtspur(go.transform, w.Radius * 1.6f, new Color(1f, 0.75f, 0.35f, 0.9f), new Color(0.9f, 0.15f, 0.03f, 0f), 0.28f);
            go.AddComponent<Aufploppen>();
            var g = new Geschoss { T = t, VomSpieler = vomSpieler, Go = go, Pos = start, Radius = w.Radius, Geboren = Time.time };
            m_Geschosse.Add(g);
            return g;
        }

        Geschoss Fels(Technik t, bool vomSpieler, Vector3 vonBoden, Vector3 nach, float aufstieg)
        {
            var w = DuellRegeln.Von(t);
            var go = DuellFx.Felsbrocken(transform, Vector3.one * w.Radius * 2.3f, Random.Range(0, 6), t.ToString());
            go.transform.position = vonBoden;
            DuellFx.Leuchtspur(go.transform, w.Radius * 1.2f, new Color(0.75f, 0.65f, 0.5f, 0.45f), new Color(0.5f, 0.45f, 0.4f, 0f), 0.25f);
            DuellFx.FelsEinschlag(vonBoden, 0.25f);
            Bodenrisse(vonBoden, 0.6f, 5, 1.2f);
            var g = new Geschoss
            {
                T = t, VomSpieler = vomSpieler, Go = go, Pos = vonBoden, Radius = w.Radius, Geboren = Time.time,
                AufstiegVon = vonBoden - Vector3.up * 0.25f, AufstiegNach = nach, AufstiegAb = Time.time, StartBis = Time.time + aufstieg,
            };
            m_Geschosse.Add(g);
            return g;
        }

        void Welle(Technik t, bool vomSpieler, Vector3 von, Vector3 ziel)
        {
            var w = DuellRegeln.Von(t);
            var d = ziel - von; d.y = 0f;
            var go = new GameObject(t.ToString());
            go.transform.SetParent(transform, false);
            var pos = new Vector3(von.x, m_Boden + 0.15f, von.z);
            go.transform.position = pos;
            var g = new Geschoss
            {
                T = t, VomSpieler = vomSpieler, Go = go, Pos = pos, Radius = w.Radius, Geboren = Time.time,
                Tempo = d.normalized * w.Tempo, Strecke = d.magnitude + 1.2f,
            };
            m_Geschosse.Add(g);
            DuellKlang.Spielen(DuellKlang.Grollen, von, 1f);
        }

        // Risse, die vom Punkt aus strahlenförmig über den Boden laufen.
        void Bodenrisse(Vector3 mitte, float laenge, int anzahl, float dauer)
        {
            mitte.y = m_Boden;
            for (var i = 0; i < anzahl; i++)
            {
                var w = (i + Random.value * 0.6f) * Mathf.PI * 2f / anzahl;
                var r = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w));
                var a = mitte + r * 0.08f;
                var b = mitte + r * laenge * Random.Range(0.6f, 1f);
                DuellFx.Riss(transform, a, b, new Color(0.12f, 0.09f, 0.07f, 0.75f), dauer);
            }
        }

        // Eine Steinwand aus scharfkantigen Platten, die versetzt aus dem Boden brechen, mit Rissen und
        // Staub. Die eigene Wand des Spielers ist durchscheinend, damit er den Gegner weiter sieht.
        void BaueWand(bool vomSpieler, Vector3 mitte, Vector3 normale)
        {
            foreach (var alt in m_Waende) if (alt.VomSpieler == vomSpieler) alt.Bis = 0f;
            var go = new GameObject("Steinwand");
            go.transform.SetParent(transform, false);
            go.transform.position = mitte;
            go.transform.rotation = Quaternion.LookRotation(normale);
            var wand = new Wand { Go = go, VomSpieler = vomSpieler, Mitte = mitte, Normale = normale, Ab = Time.time, Bis = Time.time + DuellRegeln.k_WandDauer };
            const int platten = 6;
            for (var i = 0; i < platten; i++)
            {
                var x = (i - (platten - 1) * 0.5f) * (Wand.Breite / platten);
                var h = Wand.Hoehe * (i is 2 or 3 ? Random.Range(0.92f, 1.05f) : Random.Range(0.62f, 0.88f));
                var p = DuellFx.Felsbrocken(go.transform, new Vector3(Wand.Breite / platten * 1.35f, h, Wand.Dicke * Random.Range(0.8f, 1.15f)), i + 7);
                if (vomSpieler) p.GetComponent<Renderer>().sharedMaterial = DuellFx.FelsGlas;
                p.transform.localPosition = new Vector3(x, -h, Mathf.Abs(x) * -0.18f);
                p.transform.localRotation = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(-15f, 15f), Random.Range(-7f, 7f) - x * 6f);
                wand.Platten.Add((p.transform, h, i * 0.035f + Random.value * 0.03f));
            }
            Bodenrisse(mitte, 1.1f, 7, DuellRegeln.k_WandDauer + 0.4f);
            DuellFx.Staubwolke(go.transform, 0.9f, new Color(0.55f, 0.48f, 0.4f), 20);
            DuellFx.Druckwelle(mitte + Vector3.up * 0.02f, Vector3.up, 1.3f, new Color(0.75f, 0.65f, 0.5f, 0.6f), 0.4f);
            DuellKlang.Spielen(DuellKlang.Krachen, mitte, 0.9f);
            m_Waende.Add(wand);
        }

        // ---------- Gegner ----------

        // Antwort auf einen Angriff des Spielers: manchmal eine Wand, manchmal eine Rolle zur Seite.
        void GegnerReagiert(Technik t)
        {
            if (t == Technik.Steinwand || !Laeuft || m_Holt) return;
            var w = Random.value;
            var hatWand = m_Waende.Exists(x => !x.VomSpieler);
            if (w < 0.25f && !hatWand) Invoke(nameof(GegnerWand), Random.Range(0.15f, 0.3f));
            else if (w < 0.55f) Invoke(nameof(GegnerRolle), Random.Range(0.1f, 0.25f));
        }

        void GegnerRolle()
        {
            if (!Laeuft || m_Gegner == null || m_Holt) return;
            var richtung = m_Seitwaerts > 0.4f ? -1f : m_Seitwaerts < -0.4f ? 1f : (Random.value < 0.5f ? -1f : 1f);
            m_Seitwaerts = Mathf.Clamp(m_Seitwaerts + richtung * 1.3f, -k_Seitraum, k_Seitraum);
            m_Gegner.Rolle(m_GegnerBasis + m_Seitlich * m_Seitwaerts);
            m_NeuesSeitziel = Time.time + 2f;
            Debug.Log("[Duell] Bändiger rollt zur Seite");
        }

        void GegnerWand()
        {
            if (!Laeuft || m_Gegner == null) return;
            var zu = m_Kopf.position - m_Gegner.transform.position; zu.y = 0f;
            var n = zu.normalized;
            var basis = m_Gegner.transform.position; basis.y = m_Boden;
            m_Gegner.Wand();
            BaueWand(false, basis + n * 1f, -n);
            Debug.Log("[Duell] Bändiger baut eine Wand");
        }

        void GegnerKi(float t)
        {
            // gemächlich die Stellung wechseln
            if (t >= m_NeuesSeitziel && !m_Holt)
            {
                m_Seitwaerts = Random.Range(-k_Seitraum, k_Seitraum);
                m_Gegner.Gehe(m_GegnerBasis + m_Seitlich * m_Seitwaerts);
                m_NeuesSeitziel = t + Random.Range(2.5f, 4.5f);
            }

            if (!m_Holt && t >= m_NaechsterAngriff)
            {
                var w = Random.value;
                m_Geplant = w < 0.45f ? Technik.Feuerball : w < 0.75f ? Technik.Felswurf : Technik.Erdwelle;
                m_RechteFaust = true;
                var ansage = m_Geplant switch { Technik.Feuerball => 0.8f, Technik.Felswurf => 0.85f, _ => 0.9f };
                m_Holt = true;
                m_AngriffAb = t + ansage;
                m_Gegner.Ausholen(m_Geplant, ansage);
                switch (m_Geplant)
                {
                    case Technik.Feuerball:
                        m_GehaltenerAngriff = Feuer(Technik.Feuerball, false, m_Gegner.Faustpunkt(true));
                        m_GehaltenerAngriff.Halter = () => m_Gegner.Faustpunkt(true);
                        m_GehaltenerAngriff.StartBis = m_AngriffAb;
                        DuellKlang.Spielen(DuellKlang.Zuenden, m_Gegner.Kernpunkt, 0.6f);
                        break;
                    case Technik.Felswurf:
                    {
                        var b = m_Gegner.transform.position + m_Gegner.transform.right * 0.55f + m_Gegner.transform.forward * 0.5f;
                        b.y = m_Boden;
                        m_GehaltenerAngriff = Fels(Technik.Felswurf, false, b, m_Gegner.Kernpunkt + m_Gegner.transform.forward * 0.55f + Vector3.up * 0.1f, ansage);
                        DuellKlang.Spielen(DuellKlang.Grollen, b, 0.7f);
                        break;
                    }
                    case Technik.Erdwelle:
                    {
                        var von = m_Gegner.transform.position; von.y = m_Boden;
                        var nach = SpielerUnten; nach.y = m_Boden;
                        DuellFx.Riss(transform, von, nach, new Color(1f, 0.4f, 0.1f, 0.5f), ansage + 0.4f);
                        DuellKlang.Spielen(DuellKlang.Grollen, von, 0.5f);
                        m_GehaltenerAngriff = null;
                        break;
                    }
                }
                Debug.Log($"[Duell] Bändiger holt aus: {m_Geplant}");
            }

            if (m_Holt && t >= m_AngriffAb)
            {
                m_Holt = false;
                m_Gegner.Schlagen();
                if (m_Geplant == Technik.Erdwelle)
                {
                    var von = m_Gegner.transform.position; von.y = m_Boden;
                    Welle(Technik.Erdwelle, false, von + (SpielerUnten - von).normalized * 0.5f, SpielerUnten);
                    DuellFx.Druckwelle(von + Vector3.up * 0.02f, Vector3.up, 1.4f, new Color(0.8f, 0.7f, 0.55f, 0.7f), 0.45f);
                    Bodenrisse(von, 0.9f, 6, 1.5f);
                }
                else if (m_GehaltenerAngriff != null && !m_GehaltenerAngriff.Weg)
                {
                    var g = m_GehaltenerAngriff;
                    g.Halter = null;
                    g.Tempo = (SpielerBrust - g.Pos).normalized * DuellRegeln.Von(g.T).Tempo;
                    DuellFx.Druckwelle(g.Pos, g.Tempo, 0.4f, g.T == Technik.Feuerball ? new Color(1f, 0.7f, 0.3f, 0.9f) : new Color(0.8f, 0.7f, 0.55f, 0.6f), 0.25f);
                    if (g.T == Technik.Feuerball) DuellFx.Abwurf(g.Pos, g.Tempo, 0.5f);
                    DuellKlang.Spielen(g.T == Technik.Feuerball ? DuellKlang.Fauchen : DuellKlang.Krachen, g.Pos, 0.8f);
                }
                m_GehaltenerAngriff = null;
                var tempo = Mathf.Lerp(1f, 0.72f, (m_Runde - 1) / 2f);
                m_NaechsterAngriff = t + Random.Range(2f, 3.4f) * tempo;
            }
        }

        // ---------- Ablauf ----------

        void Update()
        {
            var t = Time.time;
            if (Kombo > 0 && t >= m_KomboBis) Kombo = 0;
            if (m_RundeWeiterAb > 0f && t >= m_RundeWeiterAb)
            {
                m_RundeWeiterAb = -1f;
                if (DuellRegeln.Duellsieger(SiegeSpieler, SiegeGegner) == 0) Neustart(false);
                else Meldung?.Invoke(SiegeSpieler > SiegeGegner ? "Du gewinnst das Duell! Neues Duell mit dem Knopf." : "Der Bändiger gewinnt. Neues Duell mit dem Knopf.");
            }
            if (Pausiert || m_Gegner == null) return;
            var dt = Time.deltaTime;
            Waende(t);
            if (!Laeuft) return;
            SpielerKraft = DuellRegeln.Auffuellen(SpielerKraft, dt);
            GegnerKi(t);
            Bewegen(t, dt);
            Begegnungen();
            Wandtreffer();
            m_Geschosse.RemoveAll(g => g.Weg);
        }

        void Bewegen(float t, float dt)
        {
            foreach (var g in m_Geschosse)
            {
                if (g.Weg) continue;
                var w = DuellRegeln.Von(g.T);
                if (g.Halter != null) { g.Pos = g.Halter(); g.Go.transform.position = g.Pos; continue; }
                if (t < g.StartBis)
                {
                    // aus dem Boden brechen: schnell hoch, kurz nachfedern
                    var a = Mathf.Clamp01((t - g.AufstiegAb) / Mathf.Max(0.01f, g.StartBis - g.AufstiegAb));
                    var e = 1f + 2.2f * Mathf.Pow(a - 1f, 3f) + 1.2f * Mathf.Pow(a - 1f, 2f);
                    g.Pos = Vector3.LerpUnclamped(g.AufstiegVon, g.AufstiegNach, e);
                    g.Go.transform.position = g.Pos;
                    g.Go.transform.Rotate(Vector3.up, 240f * dt, Space.World);
                    continue;
                }
                if (g.Tempo.sqrMagnitude < 1e-6f)
                {
                    // Steinfaust des Spielers: jetzt erst losfliegen, mit Zielhilfe
                    var ziel = g.VomSpieler ? GegnerZiel : SpielerBrust;
                    g.Tempo = DuellRegeln.Zielrichtung(g.Pos, g.VomSpieler ? m_Kopf.forward : ziel - g.Pos, ziel) * w.Tempo;
                    DuellFx.Druckwelle(g.Pos, g.Tempo, 0.35f, new Color(0.8f, 0.7f, 0.55f, 0.6f), 0.25f);
                    DuellKlang.Spielen(DuellKlang.Krachen, g.Pos, 0.5f);
                }
                var schritt = g.Tempo * dt;
                g.Pos += schritt;
                g.Go.transform.position = g.Pos;
                if (!w.AmBoden && w.Element == Element.Erde) g.Go.transform.Rotate(Vector3.Cross(Vector3.up, g.Tempo).normalized, 600f * dt, Space.World);

                if (w.AmBoden)
                {
                    g.Gelaufen += schritt.magnitude;
                    // Steinstacheln brechen hinter der Wellenfront aus dem Boden
                    while (g.NaechsterStachel <= g.Gelaufen)
                    {
                        var p = g.Pos - g.Tempo.normalized * (g.Gelaufen - g.NaechsterStachel);
                        p.y = m_Boden;
                        Stachel.Setzen(transform, p, (g.VomSpieler ? 0.6f : 0.5f) * Random.Range(0.8f, 1.15f));
                        g.NaechsterStachel += 0.22f;
                    }
                    if (g.Gelaufen >= g.Strecke) { g.Weg = true; Destroy(g.Go); continue; }
                }
                else if ((g.Pos - m_Kopf.position).sqrMagnitude > 144f || g.Pos.y < m_Boden - 0.2f)
                {
                    Einschlag(g, g.Pos);
                    continue;
                }

                if (g.VomSpieler)
                {
                    if (!m_Gegner.Besiegt && DuellRegeln.TrifftKapsel(g.Pos, g.Radius, GegnerUnten, GegnerOben, DuellRegeln.k_GegnerRadius)) Trifft(g, false);
                }
                else if (DuellRegeln.TrifftKapsel(g.Pos, g.Radius, SpielerUnten, SpielerOben, DuellRegeln.k_SpielerRadius)) Trifft(g, true);
            }
        }

        void Begegnungen()
        {
            for (var i = 0; i < m_Geschosse.Count; i++)
                for (var k = i + 1; k < m_Geschosse.Count; k++)
                {
                    var a = m_Geschosse[i]; var b = m_Geschosse[k];
                    if (a.Weg || b.Weg || a.VomSpieler == b.VomSpieler || a.Halter != null || b.Halter != null) continue;
                    if (Vector3.Distance(a.Pos, b.Pos) > a.Radius + b.Radius + 0.05f) continue;
                    var aBleibt = DuellRegeln.UeberlebtBegegnung(a.T, b.T);
                    var bBleibt = DuellRegeln.UeberlebtBegegnung(b.T, a.T);
                    Debug.Log($"[Duell] {a.T} trifft {b.T}");
                    if (!aBleibt) Einschlag(a, a.Pos);
                    if (!bBleibt) Einschlag(b, b.Pos);
                }
        }

        // Wände wachsen versetzt hoch, federn nach, und zerbrechen am Ende oder nach zu vielen Treffern.
        void Waende(float t)
        {
            foreach (var w in m_Waende)
            {
                if (w.Go == null) continue;
                foreach (var (p, h, verzug) in w.Platten)
                {
                    var a = Mathf.Clamp01((t - w.Ab - verzug) / 0.2f);
                    var e = a < 1f ? 1f + 2.4f * Mathf.Pow(a - 1f, 3f) + 1.4f * Mathf.Pow(a - 1f, 2f) : 1f;
                    var lp = p.localPosition;
                    p.localPosition = new Vector3(lp.x, Mathf.LerpUnclamped(-h * 0.5f, h * 0.5f, e), lp.z);
                }
                var zittern = t - w.Ab < 0.3f ? (0.3f - (t - w.Ab)) * 0.05f : 0f;
                w.Go.transform.position = w.Mitte + Random.insideUnitSphere * zittern;
                if (t >= w.Bis || w.Treffer >= DuellRegeln.k_WandHaelt)
                {
                    foreach (var (p, h, _) in w.Platten)
                        DuellFx.FelsEinschlag(p.position, Mathf.Min(0.5f, h * 0.35f));
                    DuellKlang.Spielen(DuellKlang.Krachen, w.Mitte, 0.8f);
                    Destroy(w.Go);
                    w.Go = null;
                }
            }
            m_Waende.RemoveAll(w => w.Go == null);
        }

        void Wandtreffer()
        {
            foreach (var w in m_Waende)
            {
                if (w.Go == null) continue;
                foreach (var g in m_Geschosse)
                {
                    if (g.Weg || g.Halter != null || g.VomSpieler == w.VomSpieler) continue;
                    var lokal = w.Go.transform.InverseTransformPoint(g.Pos);
                    if (Mathf.Abs(lokal.x) <= Wand.Breite * 0.5f + g.Radius && lokal.y >= -0.1f && lokal.y <= Wand.Hoehe + g.Radius
                        && Mathf.Abs(lokal.z) <= Wand.Dicke * 0.5f + g.Radius)
                    {
                        w.Treffer += DuellRegeln.WandTreffer(g.T);
                        Debug.Log($"[Duell] Wand ({(w.VomSpieler ? "Spieler" : "Bändiger")}) hält {g.T} ab, {w.Treffer}/{DuellRegeln.k_WandHaelt}");
                        Einschlag(g, g.Pos);
                    }
                }
            }
        }

        void Einschlag(Geschoss g, Vector3 pos)
        {
            if (g.Weg) return;
            g.Weg = true;
            var w = DuellRegeln.Von(g.T);
            if (w.Element == Element.Feuer)
            {
                DuellFx.FeuerEinschlag(pos, g.Radius * 2f);
                DuellKlang.Spielen(DuellKlang.Einschlag, pos, 0.8f);
                if (pos.y - m_Boden < 0.6f) DuellFx.Brandspur(new Vector3(pos.x, m_Boden, pos.z), g.Radius * 5f);
            }
            else { DuellFx.FelsEinschlag(pos, g.Radius * 2f); DuellKlang.Spielen(DuellKlang.Krachen, pos, 0.8f); }
            if (g.Go != null)
            {
                // Spur noch ausklingen lassen, den Rest sofort weg
                var spur = g.Go.GetComponent<TrailRenderer>();
                if (spur != null)
                {
                    foreach (Transform k in g.Go.transform) Destroy(k.gameObject);
                    var r = g.Go.GetComponent<Renderer>(); if (r != null && r != spur) r.enabled = false;
                    spur.emitting = false;
                    Destroy(g.Go, spur.time + 0.05f);
                }
                else Destroy(g.Go);
            }
        }

        void Trifft(Geschoss g, bool spieler)
        {
            var t = Time.time;
            var wurf = Random.value;
            var krit = DuellRegeln.IstVolltreffer(wurf);
            var schaden = DuellRegeln.Schaden(g.T, Random.Range(0.9f, 1.1f), wurf);
            var wo = g.Pos;
            Einschlag(g, g.Pos);
            if (spieler)
            {
                Kombo = 0;
                SpielerLeben = Mathf.Max(0, SpielerLeben - schaden);
                DuellKlang.Spielen(DuellKlang.Treffer, m_Kopf.position, 1f);
                SpielerGetroffen?.Invoke(schaden);
                Meldung?.Invoke($"Getroffen von {Name(g.T)}: {schaden}");
                DuellHud.Zeit.Stopp(krit ? 0.09f : 0.05f, 0.05f);
#if UNITY_IOS && !UNITY_EDITOR
                Handheld.Vibrate();
#endif
            }
            else
            {
                Kombo = t < m_KomboBis ? Kombo + 1 : 1;
                m_KomboBis = t + DuellRegeln.k_KomboZeit;
                schaden = Mathf.RoundToInt(schaden * DuellRegeln.KomboFaktor(Kombo));
                GegnerLeben = Mathf.Max(0, GegnerLeben - schaden);
                m_Gegner.Getroffen(g.Pos.y > m_Gegner.transform.position.y + 1.5f);
                m_Gegner.ZeigeLeben(GegnerLeben / (float)DuellRegeln.k_Leben);
                var farbe = krit ? new Color(1f, 0.9f, 0.2f) : DuellRegeln.Von(g.T).Element == Element.Feuer ? new Color(1f, 0.55f, 0.2f) : new Color(0.9f, 0.82f, 0.7f);
                DuellHud.Schwebetext(krit ? $"{schaden}!" : schaden.ToString(), wo + Vector3.up * 0.25f, farbe, krit ? 0.2f : 0.14f);
                if (krit) DuellHud.Schwebetext("VOLLTREFFER", wo + Vector3.up * 0.55f, new Color(1f, 0.9f, 0.2f), 0.09f);
                if (Kombo >= 2) DuellHud.Schwebetext($"x{Kombo} KOMBO", wo + Vector3.up * 0.8f, new Color(0.4f, 0.9f, 1f), 0.1f);
                Meldung?.Invoke($"{Name(g.T)} trifft: {schaden}" + (Kombo >= 2 ? $"   ·   x{Kombo} Kombo" : ""));
                DuellHud.Zeit.Stopp(krit ? 0.09f : 0.055f, 0.04f);
            }
            Debug.Log($"[Duell] Treffer {g.T} auf {(spieler ? "Spieler" : "Bändiger")}, {schaden} Schaden{(krit ? " Volltreffer" : "")}, Kombo {Kombo}, Leben {SpielerLeben}:{GegnerLeben}");
            if (SpielerLeben <= 0 || GegnerLeben <= 0) RundeVorbei(GegnerLeben <= 0);
        }

        void RundeVorbei(bool spielerGewinnt)
        {
            Laeuft = false;
            CancelInvoke(nameof(AnsageKampf));
            if (spielerGewinnt) { SiegeSpieler++; m_Gegner.Falle(); DuellKlang.Spielen(DuellKlang.Sieg, m_Kopf.position, 0.8f); }
            else { SiegeGegner++; m_Gegner.Jubeln(); }
            DuellHud.Zeit.Stopp(0.9f, 0.25f);
            var ende = DuellRegeln.Duellsieger(SiegeSpieler, SiegeGegner);
            DuellHud.Ansage("K.O.", spielerGewinnt ? "Runde an dich" : "Runde an den Bändiger", spielerGewinnt ? new Color(1f, 0.75f, 0.2f) : new Color(1f, 0.25f, 0.2f), AnsageOrt, 1.6f);
            if (ende != 0) Invoke(ende > 0 ? nameof(AnsageSieg) : nameof(AnsageNiederlage), 2.2f);
            foreach (var g in m_Geschosse) if (!g.Weg && g.Go != null) Destroy(g.Go);
            m_Geschosse.Clear();
            Meldung?.Invoke(spielerGewinnt ? $"Runde an dich! Stand {SiegeSpieler}:{SiegeGegner}" : $"Runde an den Bändiger. Stand {SiegeSpieler}:{SiegeGegner}");
            Debug.Log($"[Duell] Runde vorbei, {(spielerGewinnt ? "Spieler" : "Bändiger")} gewinnt, Stand {SiegeSpieler}:{SiegeGegner}");
            m_RundeWeiterAb = Time.time + 4f;
        }

        void AnsageSieg() => DuellHud.Ansage("SIEG", $"{SiegeSpieler} : {SiegeGegner}", new Color(1f, 0.85f, 0.3f), AnsageOrt, 2.5f);
        void AnsageNiederlage() => DuellHud.Ansage("NIEDERLAGE", $"{SiegeSpieler} : {SiegeGegner}", new Color(1f, 0.3f, 0.25f), AnsageOrt, 2.5f);

        public static string Name(Technik t) => t switch
        {
            Technik.Funke => "Funkenschlag",
            Technik.Flammenwurf => "Flammenwurf",
            Technik.Felsstoss => "Felsstoß",
            Technik.Steinfaust => "Steinfaust",
            Technik.Steinwand => "Steinwand",
            Technik.Feuerball => "Feuerball",
            Technik.Felswurf => "Felswurf",
            Technik.Erdwelle => "Erdwelle",
            _ => t.ToString(),
        };
    }

    // Ein Steinstachel einer Bodenwelle: bricht schräg aus dem Boden, bleibt kurz, sinkt zurück.
    public class Stachel : MonoBehaviour
    {
        float m_Ab, m_Hoehe, m_Boden;

        public static void Setzen(Transform parent, Vector3 boden, float hoehe)
        {
            var s = DuellFx.Felsbrocken(parent, new Vector3(0.2f, hoehe, 0.2f), Random.Range(0, 6), "Stachel");
            s.transform.position = boden;
            s.transform.rotation = Quaternion.Euler(Random.Range(-18f, 18f), Random.Range(0f, 360f), Random.Range(-18f, 18f));
            var c = s.AddComponent<Stachel>();
            c.m_Ab = Time.time; c.m_Hoehe = hoehe; c.m_Boden = boden.y;
            DuellFx.Staub(boden, 0.3f, new Color(0.55f, 0.48f, 0.4f), 3);
            Destroy(s, 1f);
            c.Update();
        }

        void Update()
        {
            var t = Time.time - m_Ab;
            float a;
            if (t < 0.09f) { var x = t / 0.09f; a = 1f + 2.2f * Mathf.Pow(x - 1f, 3f) + 1.2f * Mathf.Pow(x - 1f, 2f); }
            else if (t < 0.55f) a = 1f;
            else a = Mathf.Max(0f, 1f - (t - 0.55f) / 0.35f);
            var p = transform.position;
            transform.position = new Vector3(p.x, m_Boden - m_Hoehe * 0.5f + m_Hoehe * 0.47f * a, p.z);
        }
    }

    // Lässt ein neues Objekt in 0,12 s aus dem Nichts auf volle Größe wachsen, mit kleinem Überschwingen.
    public class Aufploppen : MonoBehaviour
    {
        float m_Ab;
        Vector3 m_Ziel;

        void Awake() { m_Ab = Time.time; m_Ziel = transform.localScale; transform.localScale = m_Ziel * 0.01f; }

        void Update()
        {
            var a = Mathf.Clamp01((Time.time - m_Ab) / 0.12f);
            var e = 1f + 2.4f * Mathf.Pow(a - 1f, 3f) + 1.4f * Mathf.Pow(a - 1f, 2f);
            transform.localScale = m_Ziel * Mathf.Max(0.01f, e);
            if (a >= 1f) { transform.localScale = m_Ziel; Destroy(this); }
        }
    }
}
