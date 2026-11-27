using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CardboardXR.Demos.Duell
{
    // Der Ablauf eines Duells: Felsgeist am gesetzten Punkt, Kampfring am Boden, Geschosse beider Seiten,
    // Steinwände, Treffer, Runden (wer zuerst zwei gewinnt). Der Spieler ist sein Kopf: eine Kapsel vom
    // Kopf bis zum Boden. Ausweichen heißt wirklich zur Seite gehen oder sich ducken. Alles in Metern.
    // Logs [Duell].
    public class DuellSpiel : MonoBehaviour
    {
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
            public float AufstiegAb;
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
            public const float Breite = 1.2f, Hoehe = 1.45f, Dicke = 0.35f;
        }

        public int SpielerLeben { get; private set; }
        public int GegnerLeben { get; private set; }
        public float SpielerKraft { get; private set; }
        public int SiegeSpieler { get; private set; }
        public int SiegeGegner { get; private set; }
        public bool Laeuft { get; private set; }
        public bool Pausiert { get; set; }
        public event Action<string> Meldung;
        public event Action<int> SpielerGetroffen;

        Transform m_Kopf;
        float m_Boden;
        Felsgeist m_Gegner;
        Vector3 m_GegnerBasis, m_Seitlich;
        float m_Seitwaerts, m_SeitwaertsZiel, m_SeitTempo = 1f, m_NeuesSeitziel;
        readonly List<Geschoss> m_Geschosse = new();
        readonly List<Wand> m_Waende = new();
        float m_NaechsterAngriff, m_AngriffAb;
        Technik m_Geplant;
        bool m_Holt, m_RechteFaust;
        Geschoss m_GehaltenerAngriff;
        float m_RundeWeiterAb = -1f;
        int m_Runde;

        public Vector3 GegnerZiel => m_Gegner != null ? m_Gegner.Kernpunkt : transform.position + Vector3.up * Felsgeist.k_Hoehe;
        Vector3 SpielerUnten => new(m_Kopf.position.x, m_Boden + 0.1f, m_Kopf.position.z);
        Vector3 SpielerOben => m_Kopf.position - Vector3.up * 0.05f;
        Vector3 SpielerBrust => m_Kopf.position - Vector3.up * 0.3f;
        Vector3 GegnerUnten => m_Gegner.transform.position + Vector3.up * 0.45f;
        Vector3 GegnerOben => m_Gegner.transform.position + Vector3.up * 1.75f;

        public static DuellSpiel Bauen(Transform anker, Transform kopf)
        {
            var go = new GameObject("Duell Spiel");
            go.transform.SetParent(anker, false);
            var s = go.AddComponent<DuellSpiel>();
            s.m_Kopf = kopf;
            s.m_Boden = anker.position.y;
            s.m_GegnerBasis = anker.position;
            var zuSpieler = kopf.position - anker.position; zuSpieler.y = 0f;
            if (zuSpieler.sqrMagnitude < 1e-4f) zuSpieler = Vector3.back;
            s.m_Seitlich = Vector3.Cross(Vector3.up, zuSpieler.normalized);
            s.BaueRing(zuSpieler);

            // Unsichtbarer Boden, damit zerfallende Brocken liegen bleiben
            var boden = new GameObject("Boden").AddComponent<BoxCollider>();
            boden.transform.SetParent(go.transform, false);
            boden.transform.position = new Vector3(anker.position.x, s.m_Boden - 0.05f, anker.position.z);
            boden.size = new Vector3(14f, 0.1f, 14f);
            return s;
        }

        void BaueRing(Vector3 zuSpieler)
        {
            var abstand = zuSpieler.magnitude;
            var mitte = m_GegnerBasis + zuSpieler * 0.5f;
            var radius = abstand * 0.5f + 0.7f;
            var ring = new GameObject("Ring").transform;
            ring.SetParent(transform, false);
            ring.position = new Vector3(mitte.x, m_Boden + 0.008f, mitte.z);
            const int n = 56;
            for (var i = 0; i < n; i++)
            {
                var w = i * Mathf.PI * 2f / n;
                var p = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w)) * radius;
                var teil = DuellFx.Flaechenteil(PrimitiveType.Cube, ring, p, new Vector3(0.035f, 0.004f, radius * Mathf.PI * 2f / n * 0.8f), new Color(1f, 0.45f, 0.12f, 0.55f));
                teil.transform.localRotation = Quaternion.Euler(0f, -w * Mathf.Rad2Deg, 0f);
            }
            // Mittellinie: glühende Risse quer über den Ring
            for (var i = -2; i <= 2; i++)
            {
                var a = mitte + m_Seitlich * (i * 0.35f) + zuSpieler.normalized * Random.Range(-0.1f, 0.1f);
                var b = a + m_Seitlich * 0.3f + zuSpieler.normalized * Random.Range(-0.12f, 0.12f);
                a.y = b.y = m_Boden;
                var riss = DuellFx.Riss(ring, a, b, new Color(1f, 0.35f, 0.08f, 0.5f), float.PositiveInfinity);
                riss.transform.SetParent(ring, true);
            }
            Debug.Log($"[Duell] Ring gesetzt, Abstand zum Gegner {abstand:F1} m, Ringradius {radius:F1} m");
        }

        public void Neustart(bool ganzesDuell)
        {
            foreach (var g in m_Geschosse) if (g.Go != null) Destroy(g.Go);
            m_Geschosse.Clear();
            foreach (var w in m_Waende) if (w.Go != null) Destroy(w.Go);
            m_Waende.Clear();
            if (m_Gegner != null) Destroy(m_Gegner.gameObject);
            m_Gegner = Felsgeist.Bauen(transform);
            m_Gegner.transform.position = m_GegnerBasis;
            m_Gegner.Ziel = m_Kopf;
            m_Seitwaerts = m_SeitwaertsZiel = 0f;
            if (ganzesDuell) { SiegeSpieler = SiegeGegner = 0; m_Runde = 0; }
            m_Runde++;
            SpielerLeben = GegnerLeben = DuellRegeln.k_Leben;
            SpielerKraft = DuellRegeln.k_KraftMax;
            m_Holt = false; m_GehaltenerAngriff = null;
            m_NaechsterAngriff = Time.time + 3f;
            m_RundeWeiterAb = -1f;
            Laeuft = true;
            m_Gegner.ZeigeLeben(1f);
            Meldung?.Invoke($"Runde {m_Runde}. Schnipsen: Feuer · Stampfen: Fels · Hand offen: Wand");
            Debug.Log($"[Duell] Runde {m_Runde} beginnt, Stand {SiegeSpieler}:{SiegeGegner}");
        }

        public bool Bezahlbar(Technik t) => Laeuft && !Pausiert && DuellRegeln.Bezahlbar(SpielerKraft, t);

        // Der Spieler wirkt eine Technik. start ist, wo sie entsteht (Hand), blick die Blickrichtung.
        public bool Wirken(Technik t, Vector3 start, Vector3 blick)
        {
            if (!Bezahlbar(t)) { Meldung?.Invoke("Zu wenig Kraft"); return false; }
            SpielerKraft -= DuellRegeln.Von(t).Kosten;
            var flach = blick; flach.y = 0f;
            if (flach.sqrMagnitude < 1e-4f) flach = m_Kopf.forward;
            flach.Normalize();
            switch (t)
            {
                case Technik.Funke:
                case Technik.Flammenwurf:
                {
                    var g = Feuer(t, true, start);
                    g.Tempo = DuellRegeln.Zielrichtung(start, blick, GegnerZiel) * DuellRegeln.Von(t).Tempo;
                    DuellKlang.Spielen(DuellKlang.Fauchen, start, t == Technik.Flammenwurf ? 1f : 0.6f);
                    break;
                }
                case Technik.Steinfaust:
                {
                    var boden = new Vector3(m_Kopf.position.x, m_Boden, m_Kopf.position.z) + flach * 0.8f;
                    var oben = SpielerBrust + flach * 0.7f;
                    var g = Fels(t, true, boden, oben, 0.25f);
                    g.Tempo = Vector3.zero;   // Richtung erst beim Abflug
                    DuellKlang.Spielen(DuellKlang.Grollen, boden, 0.6f);
                    break;
                }
                case Technik.Felsstoss:
                {
                    var von = new Vector3(m_Kopf.position.x, m_Boden, m_Kopf.position.z) + flach * 0.5f;
                    Welle(t, true, von, m_Gegner.transform.position);
                    break;
                }
                case Technik.Steinwand:
                {
                    var mitte = new Vector3(m_Kopf.position.x, m_Boden, m_Kopf.position.z);
                    var zu = m_Gegner.transform.position - mitte; zu.y = 0f;
                    var n = zu.sqrMagnitude > 1e-4f ? zu.normalized : flach;
                    BaueWand(true, mitte + n * 0.75f, n);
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
            var g = new Geschoss { T = t, VomSpieler = vomSpieler, Go = go, Pos = start, Radius = w.Radius };
            m_Geschosse.Add(g);
            return g;
        }

        Geschoss Fels(Technik t, bool vomSpieler, Vector3 vonBoden, Vector3 nach, float aufstieg)
        {
            var w = DuellRegeln.Von(t);
            var go = DuellFx.Felsbrocken(transform, Vector3.one * w.Radius * 2.2f, Random.Range(0, 6), t.ToString());
            go.transform.position = vonBoden;
            DuellFx.Staub(vonBoden, 0.4f, new Color(0.55f, 0.48f, 0.4f), 8);
            DuellFx.FelsEinschlag(vonBoden, 0.25f);
            var g = new Geschoss
            {
                T = t, VomSpieler = vomSpieler, Go = go, Pos = vonBoden, Radius = w.Radius,
                AufstiegVon = vonBoden - Vector3.up * 0.2f, AufstiegNach = nach, AufstiegAb = Time.time, StartBis = Time.time + aufstieg,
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
                T = t, VomSpieler = vomSpieler, Go = go, Pos = pos, Radius = w.Radius,
                Tempo = d.normalized * w.Tempo, Strecke = d.magnitude + 1.2f,
            };
            m_Geschosse.Add(g);
            DuellKlang.Spielen(DuellKlang.Grollen, von, 1f);
        }

        void BaueWand(bool vomSpieler, Vector3 mitte, Vector3 normale)
        {
            foreach (var alt in m_Waende) if (alt.VomSpieler == vomSpieler) alt.Bis = 0f;
            var go = new GameObject("Steinwand");
            go.transform.SetParent(transform, false);
            go.transform.position = mitte;
            go.transform.rotation = Quaternion.LookRotation(normale);
            var inner = new GameObject("Steine").transform;
            inner.SetParent(go.transform, false);
            for (var i = 0; i < 3; i++)
            {
                var x = (i - 1) * 0.4f;
                var h = Wand.Hoehe * (i == 1 ? 1f : 0.88f);
                var b = DuellFx.Felsbrocken(inner, new Vector3(0.5f, h, Wand.Dicke), i + 1);
                b.transform.localPosition = new Vector3(x, h * 0.5f, 0f);
                b.transform.localRotation = Quaternion.Euler(0f, Random.Range(-8f, 8f), Random.Range(-4f, 4f));
            }
            inner.localPosition = Vector3.down * Wand.Hoehe;
            DuellFx.Staubwolke(go.transform, 0.8f, new Color(0.55f, 0.48f, 0.4f), 16);
            DuellKlang.Spielen(DuellKlang.Krachen, mitte, 0.8f);
            m_Waende.Add(new Wand { Go = go, VomSpieler = vomSpieler, Mitte = mitte, Normale = normale, Ab = Time.time, Bis = Time.time + DuellRegeln.k_WandDauer });
        }

        // ---------- Gegner ----------

        // Antwort auf einen Angriff des Spielers: manchmal eine Wand, manchmal ein schneller Schritt zur Seite.
        void GegnerReagiert(Technik t)
        {
            if (t == Technik.Steinwand || !Laeuft) return;
            var w = Random.value;
            var hatWand = m_Waende.Exists(x => !x.VomSpieler);
            if (w < 0.28f && !hatWand)
            {
                Invoke(nameof(GegnerWand), Random.Range(0.15f, 0.35f));
            }
            else if (w < 0.55f)
            {
                m_SeitwaertsZiel = Mathf.Clamp(m_Seitwaerts + (Random.value < 0.5f ? -0.75f : 0.75f), -1f, 1f);
                m_SeitTempo = 3f;
            }
        }

        void GegnerWand()
        {
            if (!Laeuft || m_Gegner == null) return;
            var zu = m_Kopf.position - m_Gegner.transform.position; zu.y = 0f;
            var n = zu.normalized;
            var basis = m_Gegner.transform.position; basis.y = m_Boden;
            BaueWand(false, basis + n * 0.9f, -n);
            Debug.Log("[Duell] Felsgeist baut eine Wand");
        }

        void GegnerKi(float t, float dt)
        {
            // Seitwärts schweben
            if (t >= m_NeuesSeitziel)
            {
                m_SeitwaertsZiel = Random.Range(-0.9f, 0.9f);
                m_SeitTempo = 0.8f;
                m_NeuesSeitziel = t + Random.Range(1.5f, 3f);
            }
            m_Seitwaerts = Mathf.MoveTowards(m_Seitwaerts, m_SeitwaertsZiel, m_SeitTempo * dt);
            m_Gegner.transform.position = m_GegnerBasis + m_Seitlich * m_Seitwaerts;

            if (!m_Holt && t >= m_NaechsterAngriff)
            {
                var w = Random.value;
                m_Geplant = w < 0.45f ? Technik.Feuerball : w < 0.75f ? Technik.Felswurf : Technik.Erdwelle;
                m_RechteFaust = Random.value < 0.5f;
                var ansage = m_Geplant switch { Technik.Feuerball => 0.75f, Technik.Felswurf => 0.85f, _ => 0.9f };
                m_Holt = true;
                m_AngriffAb = t + ansage;
                m_Gegner.Ausholen(m_RechteFaust, ansage);
                var rechts = m_RechteFaust;
                switch (m_Geplant)
                {
                    case Technik.Feuerball:
                        m_GehaltenerAngriff = Feuer(Technik.Feuerball, false, m_Gegner.Faustpunkt(rechts));
                        m_GehaltenerAngriff.Halter = () => m_Gegner.Faustpunkt(rechts);
                        m_GehaltenerAngriff.StartBis = m_AngriffAb;
                        DuellKlang.Spielen(DuellKlang.Zuenden, m_Gegner.Kernpunkt, 0.6f);
                        break;
                    case Technik.Felswurf:
                    {
                        var b = m_Gegner.transform.position + m_Gegner.transform.right * (rechts ? 0.6f : -0.6f) + m_Gegner.transform.forward * 0.3f;
                        b.y = m_Boden;
                        m_GehaltenerAngriff = Fels(Technik.Felswurf, false, b, m_Gegner.Faustpunkt(rechts) + Vector3.up * 0.25f, ansage);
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
                Debug.Log($"[Duell] Felsgeist holt aus: {m_Geplant}");
            }

            if (m_Holt && t >= m_AngriffAb)
            {
                m_Holt = false;
                m_Gegner.Schlagen();
                if (m_Geplant == Technik.Erdwelle)
                {
                    var von = m_Gegner.transform.position; von.y = m_Boden;
                    Welle(Technik.Erdwelle, false, von + (SpielerUnten - von).normalized * 0.4f, SpielerUnten);
                }
                else if (m_GehaltenerAngriff != null && !m_GehaltenerAngriff.Weg)
                {
                    var g = m_GehaltenerAngriff;
                    g.Halter = null;
                    g.Tempo = (SpielerBrust - g.Pos).normalized * DuellRegeln.Von(g.T).Tempo;
                    DuellKlang.Spielen(g.T == Technik.Feuerball ? DuellKlang.Fauchen : DuellKlang.Krachen, g.Pos, 0.8f);
                }
                m_GehaltenerAngriff = null;
                var tempo = Mathf.Lerp(1f, 0.7f, (m_Runde - 1) / 2f);
                m_NaechsterAngriff = t + Random.Range(1.8f, 3.2f) * tempo;
            }
        }

        // ---------- Ablauf ----------

        void Update()
        {
            var t = Time.time;
            if (m_RundeWeiterAb > 0f && t >= m_RundeWeiterAb)
            {
                m_RundeWeiterAb = -1f;
                if (DuellRegeln.Duellsieger(SiegeSpieler, SiegeGegner) == 0) Neustart(false);
                else Meldung?.Invoke(SiegeSpieler > SiegeGegner ? "Du gewinnst das Duell! Neue Runde mit dem Knopf." : "Der Felsgeist gewinnt. Neue Runde mit dem Knopf.");
            }
            if (!Laeuft || Pausiert || m_Gegner == null) return;
            var dt = Time.deltaTime;
            SpielerKraft = DuellRegeln.Auffuellen(SpielerKraft, dt);
            GegnerKi(t, dt);
            Bewegen(t, dt);
            Begegnungen();
            Waende(t);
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
                    // aus dem Boden steigen
                    var a = Mathf.Clamp01((t - g.AufstiegAb) / Mathf.Max(0.01f, g.StartBis - g.AufstiegAb));
                    a = 1f - (1f - a) * (1f - a);
                    g.Pos = Vector3.Lerp(g.AufstiegVon, g.AufstiegNach, a);
                    g.Go.transform.position = g.Pos;
                    g.Go.transform.Rotate(Vector3.up, 200f * dt, Space.World);
                    continue;
                }
                if (g.Tempo.sqrMagnitude < 1e-6f)
                {
                    // Steinfaust des Spielers: jetzt erst losfliegen, mit Zielhilfe
                    var ziel = g.VomSpieler ? GegnerZiel : SpielerBrust;
                    g.Tempo = DuellRegeln.Zielrichtung(g.Pos, g.VomSpieler ? m_Kopf.forward : ziel - g.Pos, ziel) * w.Tempo;
                    DuellKlang.Spielen(DuellKlang.Krachen, g.Pos, 0.5f);
                }
                var schritt = g.Tempo * dt;
                g.Pos += schritt;
                g.Go.transform.position = g.Pos;
                if (!w.AmBoden && w.Element == Element.Erde) g.Go.transform.Rotate(Vector3.Cross(Vector3.up, g.Tempo).normalized, 540f * dt, Space.World);

                if (w.AmBoden)
                {
                    g.Gelaufen += schritt.magnitude;
                    // Steinstacheln brechen hinter der Wellenfront aus dem Boden
                    while (g.NaechsterStachel <= g.Gelaufen)
                    {
                        var p = g.Pos - g.Tempo.normalized * (g.Gelaufen - g.NaechsterStachel);
                        p.y = m_Boden;
                        Stachel.Setzen(transform, p, g.VomSpieler ? 0.55f : 0.45f);
                        g.NaechsterStachel += 0.24f;
                    }
                    if (g.Gelaufen >= g.Strecke) { g.Weg = true; Destroy(g.Go); continue; }
                }
                else if ((g.Pos - m_Kopf.position).sqrMagnitude > 100f || g.Pos.y < m_Boden - 0.2f)
                {
                    Einschlag(g, g.Pos);
                    continue;
                }

                // Treffer
                if (g.VomSpieler)
                {
                    if (DuellRegeln.TrifftKapsel(g.Pos, g.Radius, GegnerUnten, GegnerOben, DuellRegeln.k_GegnerRadius)) Trifft(g, false);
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

        void Waende(float t)
        {
            foreach (var w in m_Waende)
            {
                if (w.Go == null) continue;
                // hochwachsen
                var steine = w.Go.transform.GetChild(0);
                var a = Mathf.Clamp01((t - w.Ab) / 0.22f);
                steine.localPosition = Vector3.down * Wand.Hoehe * (1f - a) * (1f - a);
                if (t >= w.Bis || w.Treffer >= DuellRegeln.k_WandHaelt)
                {
                    DuellFx.FelsEinschlag(w.Mitte + Vector3.up * 0.7f, 0.6f);
                    DuellKlang.Spielen(DuellKlang.Krachen, w.Mitte, 0.7f);
                    Destroy(w.Go);
                    w.Go = null;
                    continue;
                }
                foreach (var g in m_Geschosse)
                {
                    if (g.Weg || g.Halter != null || g.VomSpieler == w.VomSpieler) continue;
                    var lokal = w.Go.transform.InverseTransformPoint(g.Pos);
                    if (Mathf.Abs(lokal.x) <= Wand.Breite * 0.5f + g.Radius && lokal.y >= -0.1f && lokal.y <= Wand.Hoehe + g.Radius
                        && Mathf.Abs(lokal.z) <= Wand.Dicke * 0.5f + g.Radius)
                    {
                        w.Treffer += DuellRegeln.WandTreffer(g.T);
                        Debug.Log($"[Duell] Wand ({(w.VomSpieler ? "Spieler" : "Felsgeist")}) hält {g.T} ab, {w.Treffer}/{DuellRegeln.k_WandHaelt}");
                        Einschlag(g, g.Pos);
                    }
                }
            }
            m_Waende.RemoveAll(w => w.Go == null);
        }

        void Einschlag(Geschoss g, Vector3 pos)
        {
            if (g.Weg) return;
            g.Weg = true;
            var w = DuellRegeln.Von(g.T);
            if (w.Element == Element.Feuer) { DuellFx.FeuerEinschlag(pos, g.Radius * 2f); DuellKlang.Spielen(DuellKlang.Einschlag, pos, 0.8f); }
            else { DuellFx.FelsEinschlag(pos, g.Radius * 2f); DuellKlang.Spielen(DuellKlang.Krachen, pos, 0.8f); }
            if (g.Go != null) Destroy(g.Go);
        }

        void Trifft(Geschoss g, bool spieler)
        {
            var schaden = DuellRegeln.Schaden(g.T, Random.Range(0.9f, 1.1f), Random.value);
            Einschlag(g, g.Pos);
            if (spieler)
            {
                SpielerLeben = Mathf.Max(0, SpielerLeben - schaden);
                DuellKlang.Spielen(DuellKlang.Treffer, m_Kopf.position, 1f);
                SpielerGetroffen?.Invoke(schaden);
                Meldung?.Invoke($"Getroffen von {Name(g.T)}: {schaden}");
            }
            else
            {
                GegnerLeben = Mathf.Max(0, GegnerLeben - schaden);
                m_Gegner.Getroffen();
                m_Gegner.ZeigeLeben(GegnerLeben / (float)DuellRegeln.k_Leben);
                Meldung?.Invoke($"{Name(g.T)} trifft: {schaden}");
            }
            Debug.Log($"[Duell] Treffer {g.T} auf {(spieler ? "Spieler" : "Felsgeist")}, {schaden} Schaden, Leben {SpielerLeben}:{GegnerLeben}");
            if (SpielerLeben <= 0 || GegnerLeben <= 0) RundeVorbei(GegnerLeben <= 0);
        }

        void RundeVorbei(bool spielerGewinnt)
        {
            Laeuft = false;
            if (spielerGewinnt) { SiegeSpieler++; m_Gegner.Zerfalle(); DuellKlang.Spielen(DuellKlang.Sieg, m_Kopf.position, 0.8f); }
            else SiegeGegner++;
            foreach (var g in m_Geschosse) if (!g.Weg && g.Go != null) Destroy(g.Go);
            m_Geschosse.Clear();
            Meldung?.Invoke(spielerGewinnt ? $"Runde an dich! Stand {SiegeSpieler}:{SiegeGegner}" : $"Runde an den Felsgeist. Stand {SiegeSpieler}:{SiegeGegner}");
            Debug.Log($"[Duell] Runde vorbei, {(spielerGewinnt ? "Spieler" : "Felsgeist")} gewinnt, Stand {SiegeSpieler}:{SiegeGegner}");
            m_RundeWeiterAb = Time.time + 3.5f;
        }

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

    // Ein Steinstachel einer Bodenwelle: schießt hoch, bleibt kurz, sinkt zurück.
    public class Stachel : MonoBehaviour
    {
        float m_Ab, m_Hoehe;

        public static void Setzen(Transform parent, Vector3 boden, float hoehe)
        {
            var s = DuellFx.Felsbrocken(parent, new Vector3(0.2f, hoehe, 0.2f), Random.Range(0, 6), "Stachel");
            s.transform.position = boden;
            s.transform.rotation = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f));
            var c = s.AddComponent<Stachel>();
            c.m_Ab = Time.time; c.m_Hoehe = hoehe;
            DuellFx.Staub(boden, 0.25f, new Color(0.55f, 0.48f, 0.4f), 3);
            Destroy(s, 0.9f);
        }

        void Update()
        {
            var t = Time.time - m_Ab;
            var a = t < 0.1f ? t / 0.1f : t < 0.55f ? 1f : Mathf.Max(0f, 1f - (t - 0.55f) / 0.3f);
            var p = transform.position;
            p.y = transform.parent != null ? transform.parent.position.y : p.y;
            transform.position = new Vector3(p.x, p.y - m_Hoehe * 0.5f + m_Hoehe * 0.45f * a, p.z);
        }
    }
}
