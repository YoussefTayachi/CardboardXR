using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CardboardXR.Demos.Duell
{
    // Der Ablauf eines Duells zwischen dem Spieler (sein Kopf, eine Kapsel bis zum Boden) und einem
    // Gegner, entweder dem Computer (KI) oder einem echten Spieler über das WLAN (DuellNetz). Jeder hat
    // ein Element mit vier Techniken: schnell, stark, Kontrolle, Schutz. Nichts verfolgt sein Ziel:
    // Geschosse fliegen genau dahin, wohin gezielt wurde, Einschläge landen am gezielten Punkt. Wer
    // rechtzeitig zur Seite geht, weicht aus und bekommt dafür Kraft. Kontroll-Techniken betäuben,
    // werfen um oder halten fest. Runden: wer zuerst zwei gewinnt.
    //
    // Raum: Das Spiel-Objekt sitzt in der Mitte zwischen beiden, seine Vorwärtsrichtung zeigt vom Spieler
    // zum Gegner. Im Netz stehen bei jedem die Zahlen im eigenen Raum; der andere steht gespiegelt.
    // Treffer auf sich selbst entscheidet jeder selbst (sein Kopf ist bei ihm genau) und meldet sie.
    // Logs [Duell].
    public class DuellSpiel : MonoBehaviour
    {
        public const float k_Seitraum = 1.6f;

        class Geschoss
        {
            public string Id;
            public Technik T;
            public bool VomSpieler;
            public GameObject Go;
            public Vector3 Pos, Tempo;
            public float Radius;
            public float StartBis;
            public Func<Vector3> Halter;
            public Vector3 AufstiegVon, AufstiegNach;
            public float AufstiegAb;
            public float Strecke, Gelaufen, NaechsterStachel;
            public Vector3 Abflug;              // Steinfaust: in diese Richtung, sobald sie oben ist
            public float Nah = 99f;             // engster Abstand zum Spieler bisher
            public bool Vorbei, Weg;
        }

        class Einschlag
        {
            public string Id;
            public Technik T;
            public bool VomSpieler;
            public Vector3 Mitte;
            public float Bis;
            public bool Fertig, WarDrin;
        }

        class Wand
        {
            public Technik T;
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
        public int Ausweicher { get; private set; }
        public Element SpielerElement { get; private set; }
        public Element GegnerElement { get; private set; }
        public Kontrolle SpielerKontrolle => Time.time < m_SpielerKontrolleBis ? m_SpielerKontrolle : Kontrolle.Keine;
        public bool ImNetz => m_Netz != null;
        public string GegnerName => ImNetz ? "Mitspieler" : "Bändiger";
        public event Action<string> Meldung;
        public event Action<int> SpielerGetroffen;
        public event Action<bool> Treffer;      // true: der Spieler hat getroffen (für Publikum und Anzeige)
        public event Action<bool> RundeEnde;    // true: der Spieler hat die Runde gewonnen
        public event Action Ausgewichen;

        Transform m_Kopf;
        float m_Boden;
        Baendiger m_Gegner;
        DuellNetz m_Netz;
        Vector3 m_GegnerBasis, m_Seitlich, m_ZuSpieler;
        float m_Seitwaerts, m_NeuesSeitziel, m_KomboBis;
        readonly List<Geschoss> m_Geschosse = new();
        readonly List<Einschlag> m_Einschlaege = new();
        readonly List<Wand> m_Waende = new();
        float m_NaechsterAngriff, m_AngriffAb;
        Technik m_Geplant;
        bool m_Holt;
        Geschoss m_GehaltenerAngriff;
        Vector3 m_GesperrtBrust, m_GesperrtFuss;
        GameObject m_Ziellinie;
        float m_RundeWeiterAb = -1f;
        int m_Runde, m_Nummer;
        Kontrolle m_SpielerKontrolle;
        float m_SpielerKontrolleBis, m_SpielerSchutzBis, m_GegnerKontrolleBis, m_GegnerSchutzBis;

        Vector3 AnsageOrt => transform.position + Vector3.up * 2.3f + m_ZuSpieler * -0.6f;
        Vector3 SpielerFuss => new(m_Kopf.position.x, m_Boden, m_Kopf.position.z);
        Vector3 SpielerUnten => new(m_Kopf.position.x, m_Boden + 0.1f, m_Kopf.position.z);
        Vector3 SpielerOben => m_Kopf.position - Vector3.up * 0.05f;
        Vector3 SpielerBrust => m_Kopf.position - Vector3.up * 0.32f;
        Vector3 GegnerFuss => new(m_Gegner.transform.position.x, m_Boden, m_Gegner.transform.position.z);
        Vector3 GegnerUnten => m_Gegner.transform.position + Vector3.up * 0.25f;
        Vector3 GegnerOben => m_Gegner.transform.position + Vector3.up * 1.7f;
        public Vector3 GegnerZiel => m_Gegner != null ? m_Gegner.Kernpunkt : m_GegnerBasis + Vector3.up * 1.3f;
        bool GegnerKontrolliert => Time.time < m_GegnerKontrolleBis;

        // spielerFuss und gegnerFuss am Boden; die Arena sitzt dazwischen.
        public static DuellSpiel Bauen(Transform parent, Transform kopf, Vector3 spielerFuss, Vector3 gegnerFuss,
            Element spieler, Element gegner, DuellNetz netz = null, bool ring = true)
        {
            var go = new GameObject("Duell Spiel");
            go.transform.SetParent(parent, true);
            var s = go.AddComponent<DuellSpiel>();
            s.m_Kopf = kopf;
            s.m_Boden = spielerFuss.y;
            gegnerFuss.y = s.m_Boden;
            var weg = gegnerFuss - spielerFuss; weg.y = 0f;
            if (weg.sqrMagnitude < 0.01f) { weg = kopf.forward; weg.y = 0f; weg = weg.normalized * 5f; }
            s.Abstand = weg.magnitude;
            s.m_GegnerBasis = gegnerFuss;
            s.m_ZuSpieler = -weg.normalized;
            s.m_Seitlich = Vector3.Cross(Vector3.up, s.m_ZuSpieler);
            go.transform.SetPositionAndRotation(spielerFuss + weg * 0.5f, Quaternion.LookRotation(weg.normalized));
            s.SpielerElement = spieler;
            s.GegnerElement = gegner;
            s.m_Netz = netz;
            if (netz != null) netz.Ereignis += s.NetzEreignis;
            if (ring) s.BaueRing();
            var boden = new GameObject("Boden").AddComponent<BoxCollider>();
            boden.transform.SetParent(go.transform, false);
            boden.transform.position = go.transform.position - Vector3.up * 0.05f;
            boden.size = new Vector3(24f, 0.1f, 24f);
            Debug.Log($"[Duell] Spiel gebaut: {DuellRegeln.Name(spieler)} gegen {DuellRegeln.Name(gegner)}, Abstand {s.Abstand:F1} m, {(netz != null ? "Netz" : "Computer")}");
            return s;
        }

        void OnDestroy()
        {
            if (m_Netz != null) m_Netz.Ereignis -= NetzEreignis;
        }

        void BaueRing()
        {
            var radius = Abstand * 0.5f + 1.1f;
            var ring = new GameObject("Ring").transform;
            ring.SetParent(transform, false);
            ring.localPosition = Vector3.up * 0.006f;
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
        }

        // ---------- Runden ----------

        public void Neustart(bool ganzesDuell)
        {
            foreach (var g in m_Geschosse) if (g.Go != null) Destroy(g.Go);
            m_Geschosse.Clear();
            m_Einschlaege.Clear();
            foreach (var w in m_Waende) if (w.Go != null) Destroy(w.Go);
            m_Waende.Clear();
            if (m_Ziellinie != null) Destroy(m_Ziellinie);
            if (m_Gegner != null) Destroy(m_Gegner.gameObject);
            m_Gegner = Baendiger.Bauen(transform, m_GegnerBasis);
            m_Gegner.transform.rotation = Quaternion.LookRotation(m_ZuSpieler);
            m_Gegner.Ziel = m_Kopf;
            m_Gegner.SetzeElement(GegnerElement);
            if (ImNetz) { m_Gegner.MaxTempo = 6f; m_Gegner.Glaettung = 0.12f; }
            m_Seitwaerts = 0f;
            if (ganzesDuell) { SiegeSpieler = SiegeGegner = 0; m_Runde = 0; }
            m_Runde++;
            SpielerLeben = GegnerLeben = DuellRegeln.k_Leben;
            SpielerKraft = DuellRegeln.k_KraftMax;
            m_Holt = false; m_GehaltenerAngriff = null;
            m_NaechsterAngriff = Time.time + 3.5f;
            m_RundeWeiterAb = -1f;
            m_SpielerKontrolleBis = m_SpielerSchutzBis = m_GegnerKontrolleBis = m_GegnerSchutzBis = 0f;
            Kombo = 0;
            Laeuft = true;
            m_Gegner.ZeigeLeben(1f);
            Meldung?.Invoke($"Runde {m_Runde}");
            DuellHud.Ansage($"RUNDE {m_Runde}", $"Stand {SiegeSpieler} : {SiegeGegner}", new Color(0.4f, 0.9f, 1f), AnsageOrt, 1.1f);
            CancelInvoke(nameof(AnsageKampf));
            Invoke(nameof(AnsageKampf), 1.5f);
            Debug.Log($"[Duell] Runde {m_Runde} beginnt, Stand {SiegeSpieler}:{SiegeGegner}");
        }

        void AnsageKampf()
        {
            if (!Laeuft) return;
            DuellHud.Ansage("KAMPF!", m_Runde == 1 ? "Zielen, dann wirken. Ausweichen: Schritt zur Seite." : null, new Color(1f, 0.6f, 0.15f), AnsageOrt, m_Runde == 1 ? 1.8f : 0.8f);
            DuellKlang.Spielen(DuellKlang.Krachen, AnsageOrt, 0.5f);
        }

        public bool Bezahlbar(Technik t) => Laeuft && !Pausiert && DuellRegeln.Bezahlbar(SpielerKraft, t);

        // Liegt der Zielstrahl auf dem Gegner? Für das Fadenkreuz.
        public bool ZieltAufGegner(Vector3 von, Vector3 richtung)
        {
            if (m_Gegner == null || m_Gegner.Besiegt) return false;
            var r = richtung.normalized;
            var mitte = (GegnerUnten + GegnerOben) * 0.5f;
            var t = Mathf.Max(0f, Vector3.Dot(mitte - von, r));
            return DuellRegeln.AbstandZuStrecke(von + r * t, GegnerUnten, GegnerOben) <= DuellRegeln.k_GegnerRadius + 0.05f;
        }

        // ---------- Spieler wirkt ----------

        // Der Spieler wirkt eine Technik seines Elements. start: Hand, blick: Zielrichtung (Blick oder Fackel).
        public bool Wirken(Technik t, Vector3 start, Vector3 blick)
        {
            var w = DuellRegeln.Von(t);
            if (w.Element != SpielerElement || !Laeuft || Pausiert) return false;
            if (SpielerKontrolle != Kontrolle.Keine) { Meldung?.Invoke($"Du bist {DuellRegeln.Name(SpielerKontrolle).ToLowerInvariant()}!"); return false; }
            if (w.Art == Art.Schild && m_Waende.Exists(x => x.VomSpieler)) return false;
            if (!Bezahlbar(t)) { Meldung?.Invoke("Zu wenig Kraft"); return false; }
            SpielerKraft -= w.Kosten;
            var richtung = DuellRegeln.Zielrichtung(start, blick, GegnerZiel);
            var ziel = DuellRegeln.Zielpunkt(m_Kopf.position, blick, m_Boden);
            var id = "S" + (++m_Nummer);
            Erzeugen(id, t, true, start, richtung, ziel);
            if (ImNetz)
            {
                var s = transform.InverseTransformPoint(start);
                var r = transform.InverseTransformDirection(richtung);
                var z = transform.InverseTransformPoint(ziel);
                m_Netz.Melden("W", ((int)t).ToString(), id, DuellNetz.Z(s.x), DuellNetz.Z(s.y), DuellNetz.Z(s.z),
                    DuellNetz.Z(r.x), DuellNetz.Z(r.y), DuellNetz.Z(r.z), DuellNetz.Z(z.x), DuellNetz.Z(z.z));
            }
            Hervorheben(t, start + m_Kopf.forward * 0.5f + Vector3.up * 0.18f, true);
            Debug.Log($"[Duell] Spieler wirkt {t}, Kraft {SpielerKraft:F0}, Ziel {(ZieltAufGegner(start, richtung) ? "Gegner" : "daneben")}");
            if (!ImNetz) GegnerReagiert(t, ziel);
            return true;
        }

        // Macht das Wirken spürbar: Ruf mit dem Namen, bei großen Techniken kurz Zeitlupe, Wusch und
        // eine große Druckwelle in der Farbe des Elements.
        void Hervorheben(Technik t, Vector3 rufOrt, bool spieler)
        {
            var w = DuellRegeln.Von(t);
            var farbe = DuellRegeln.Farbe(w.Element);
            var gross = DuellRegeln.IstGross(t);
            DuellHud.Ruf(DuellRegeln.Name(t), rufOrt, farbe, gross);
            DuellKlang.Spielen(DuellKlang.Wusch, rufOrt, gross ? 1f : 0.6f);
            if (gross)
            {
                DuellHud.Zeit.Stopp(0.16f, 0.4f);
                var fuss = spieler ? SpielerFuss : GegnerFuss;
                DuellFx.Druckwelle(fuss + Vector3.up * 0.03f, Vector3.up, 2.2f, new Color(farbe.r, farbe.g, farbe.b, 0.8f), 0.5f);
            }
        }

        static Color Leuchtfarbe(Element e, float a = 0.9f)
        {
            var f = DuellRegeln.Farbe(e);
            var c = Color.Lerp(f, Color.white, 0.35f);
            c.a = a;
            return c;
        }

        // Legt den Effekt einer Technik an, für beide Seiten gleich.
        void Erzeugen(string id, Technik t, bool vomSpieler, Vector3 start, Vector3 richtung, Vector3 ziel)
        {
            var w = DuellRegeln.Von(t);
            var fuss = vomSpieler ? SpielerFuss : GegnerFuss;
            var flach = richtung; flach.y = 0f;
            flach = flach.sqrMagnitude > 1e-4f ? flach.normalized : (vomSpieler ? -m_ZuSpieler : m_ZuSpieler);
            switch (w.Art)
            {
                case Art.Geschoss when t == Technik.Steinfaust:
                {
                    var hoch = (vomSpieler ? SpielerBrust : m_Gegner.Kernpunkt) + flach * 0.75f;
                    var g = Fels(id, t, vomSpieler, fuss + flach * 0.9f, hoch, 0.28f);
                    g.Tempo = Vector3.zero;   // Richtung erst beim Abflug
                    g.Abflug = richtung.normalized;
                    DuellKlang.Spielen(DuellKlang.Grollen, fuss, 0.6f);
                    break;
                }
                case Art.Geschoss:
                {
                    var g = Flug(id, t, vomSpieler, start);
                    g.Tempo = richtung.normalized * w.Tempo;
                    DuellFx.Druckwelle(start, g.Tempo, DuellRegeln.Staerke(t) > 1 ? 0.6f : 0.3f, Leuchtfarbe(w.Element), 0.25f);
                    if (w.Element == Element.Feuer) DuellFx.Abwurf(start, g.Tempo, t == Technik.Drache ? 0.7f : 0.4f);
                    Abflugklang(t, start);
                    break;
                }
                case Art.Welle:
                    Welle(id, t, vomSpieler, fuss + flach * 0.6f, fuss + flach * (Abstand + 1.5f));
                    DuellFx.Druckwelle(fuss + Vector3.up * 0.02f, Vector3.up, 1.2f, Leuchtfarbe(w.Element, 0.7f), 0.45f);
                    break;
                case Art.Einschlag:
                {
                    ziel.y = m_Boden;
                    var farbe = DuellRegeln.Farbe(w.Element);
                    DuellFx.Zielkreis(transform, ziel, w.Radius, farbe, w.Tempo);
                    switch (t)
                    {
                        case Technik.Felssaeule: Bodenrisse(ziel, w.Radius * 1.4f, 6, w.Tempo + 1f); break;
                        case Technik.Sternenfall: DuellFx.Sternenfall(transform, ziel, w.Tempo); break;
                        case Technik.Bannkreis: DuellFx.Bannzeichen(transform, ziel, w.Radius, w.Tempo); break;
                        case Technik.Aufwind: DuellFx.Windsog(transform, ziel, w.Radius, w.Tempo); break;
                    }
                    var e = new Einschlag { Id = id, T = t, VomSpieler = vomSpieler, Mitte = ziel, Bis = Time.time + w.Tempo };
                    if (!vomSpieler) e.WarDrin = DuellRegeln.ImKreis(SpielerFuss, ziel, w.Radius + 0.25f);
                    m_Einschlaege.Add(e);
                    var klang = t switch
                    {
                        Technik.Donnerschlag => DuellKlang.Blitzknall,
                        Technik.Aufwind => DuellKlang.Sturm,
                        Technik.Sternenfall => DuellKlang.Aufladen,
                        Technik.Bannkreis => DuellKlang.Glocke,
                        _ => DuellKlang.Grollen,
                    };
                    DuellKlang.Spielen(klang, ziel, 0.6f);
                    break;
                }
                case Art.Schild:
                {
                    var zu = (vomSpieler ? GegnerFuss : SpielerFuss) - fuss; zu.y = 0f;
                    var n = zu.sqrMagnitude > 1e-4f ? zu.normalized : flach;
                    BaueWand(t, vomSpieler, fuss + n * (vomSpieler ? 0.8f : 1f), n);
                    break;
                }
            }
        }

        void Abflugklang(Technik t, Vector3 wo)
        {
            var klang = t switch
            {
                Technik.Drache => DuellKlang.Bruellen,
                Technik.Funke => DuellKlang.Fauchen,
                Technik.Windklinge => DuellKlang.Sturm,
                Technik.Arkanpfeil => DuellKlang.Glocke,
                _ => DuellKlang.Blitzknall,
            };
            DuellKlang.Spielen(klang, wo, t == Technik.Drache ? 1f : 0.7f);
        }

        // ---------- Netz ----------

        Vector3 VonGegenueber(Vector3 lokal) => transform.TransformPoint(DuellRegeln.Gespiegelt(lokal));
        Vector3 RichtungVonGegenueber(Vector3 lokal) => transform.TransformDirection(DuellRegeln.Gespiegelt(lokal));

        // Was der andere Spieler gemeldet hat.
        void NetzEreignis(string[] e)
        {
            if (e.Length == 0) return;
            switch (e[0])
            {
                case "W" when e.Length >= 11 && Laeuft:
                {
                    if (!int.TryParse(e[1], out var ti)) return;
                    var t = (Technik)ti;
                    var start = VonGegenueber(new Vector3(DuellNetz.F(e[3]), DuellNetz.F(e[4]), DuellNetz.F(e[5])));
                    var richtung = RichtungVonGegenueber(new Vector3(DuellNetz.F(e[6]), DuellNetz.F(e[7]), DuellNetz.F(e[8])));
                    var ziel = VonGegenueber(new Vector3(DuellNetz.F(e[9]), 0f, DuellNetz.F(e[10])));
                    m_Gegner.Ausholen(t, 0.15f);
                    m_Gegner.Schlagen();
                    Hervorheben(t, m_Gegner.transform.position + Vector3.up * 2.35f, false);
                    if (DuellRegeln.Von(t).Art == Art.Schild) m_Gegner.Wand();
                    Erzeugen("G" + e[2], t, false, start, richtung, ziel);
                    break;
                }
                case "T" when e.Length >= 4:
                {
                    // der andere meldet: dein Geschoss e[1] hat mich getroffen
                    var id = e[1];
                    if (!int.TryParse(e[2], out var schaden)) return;
                    var krit = e[3] == "1";
                    var g = m_Geschosse.Find(x => x.Id == id);
                    var wo = g != null && !g.Weg ? g.Pos : GegnerZiel;
                    var t = g != null ? g.T : e.Length >= 5 && int.TryParse(e[4], out var ti) ? (Technik)ti : DuellRegeln.Techniken(SpielerElement)[0];
                    if (g != null) Zerplatzen(g, g.Pos);
                    GegnerTreffer(t, schaden, krit, wo);
                    break;
                }
                case "K":
                    if (Laeuft) RundeVorbei(true);
                    break;
                case "N":
                    if (m_Netz.Meine == DuellNetz.Rolle.Beitretender) Neustart(e.Length > 1 && e[1] == "1");
                    break;
            }
        }

        // ---------- Geschosse anlegen ----------

        Geschoss Flug(string id, Technik t, bool vomSpieler, Vector3 start)
        {
            var w = DuellRegeln.Von(t);
            var go = new GameObject(t.ToString());
            go.transform.SetParent(transform, true);
            go.transform.position = start;
            switch (t)
            {
                case Technik.Drache: DuellFx.Drache(go.transform, w.Radius * 1.6f); break;
                case Technik.Blitzstrahl: DuellFx.Strahl(go.transform, start); break;
                case Technik.Kugelblitz: DuellFx.Kugelblitz(go.transform, w.Radius * 1.2f); break;
                case Technik.Windklinge: DuellFx.Windklinge(go.transform, w.Radius * 3.2f); break;
                case Technik.Arkanpfeil: DuellFx.Arkanpfeil(go.transform, w.Radius * 2f); break;
                default:
                    DuellFx.Feuerkugel(go.transform, w.Radius * 2.2f);
                    DuellFx.Leuchtspur(go.transform, w.Radius * 1.6f, new Color(1f, 0.75f, 0.35f, 0.9f), new Color(0.9f, 0.15f, 0.03f, 0f), 0.28f);
                    break;
            }
            go.AddComponent<Aufploppen>();
            var g = new Geschoss { Id = id, T = t, VomSpieler = vomSpieler, Go = go, Pos = start, Radius = w.Radius };
            m_Geschosse.Add(g);
            return g;
        }

        Geschoss Fels(string id, Technik t, bool vomSpieler, Vector3 vonBoden, Vector3 nach, float aufstieg)
        {
            var w = DuellRegeln.Von(t);
            var go = DuellFx.Felsbrocken(transform, Vector3.one * w.Radius * 2.3f, Random.Range(0, 6), t.ToString());
            go.transform.position = vonBoden;
            DuellFx.Leuchtspur(go.transform, w.Radius * 1.2f, new Color(0.75f, 0.65f, 0.5f, 0.45f), new Color(0.5f, 0.45f, 0.4f, 0f), 0.25f);
            DuellFx.FelsEinschlag(vonBoden, 0.25f);
            Bodenrisse(vonBoden, 0.6f, 5, 1.2f);
            var g = new Geschoss
            {
                Id = id, T = t, VomSpieler = vomSpieler, Go = go, Pos = vonBoden, Radius = w.Radius,
                AufstiegVon = vonBoden - Vector3.up * 0.25f, AufstiegNach = nach, AufstiegAb = Time.time, StartBis = Time.time + aufstieg,
            };
            m_Geschosse.Add(g);
            return g;
        }

        void Welle(string id, Technik t, bool vomSpieler, Vector3 von, Vector3 ziel)
        {
            var w = DuellRegeln.Von(t);
            var d = ziel - von; d.y = 0f;
            var go = new GameObject(t.ToString());
            go.transform.SetParent(transform, true);
            var pos = new Vector3(von.x, m_Boden + 0.15f, von.z);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(d.normalized));
            if (t == Technik.Feuerwelle) DuellFx.Feuerfront(go.transform, 1.2f);
            else if (t == Technik.Wirbelsturm) DuellFx.Wirbel(go.transform, 2.2f);
            var g = new Geschoss
            {
                Id = id, T = t, VomSpieler = vomSpieler, Go = go, Pos = pos, Radius = w.Radius,
                Tempo = d.normalized * w.Tempo, Strecke = d.magnitude,
            };
            m_Geschosse.Add(g);
            var klang = t switch { Technik.Feuerwelle => DuellKlang.Fauchen, Technik.Wirbelsturm => DuellKlang.Sturm, _ => DuellKlang.Grollen };
            DuellKlang.Spielen(klang, von, 1f);
        }

        void Bodenrisse(Vector3 mitte, float laenge, int anzahl, float dauer)
        {
            mitte.y = m_Boden;
            for (var i = 0; i < anzahl; i++)
            {
                var w = (i + Random.value * 0.6f) * Mathf.PI * 2f / anzahl;
                var r = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w));
                DuellFx.Riss(transform, mitte + r * 0.08f, mitte + r * laenge * Random.Range(0.6f, 1f), new Color(0.12f, 0.09f, 0.07f, 0.75f), dauer);
            }
        }

        // Schild des Elements: Steinwand aus Platten, Flammenvorhang, Energiewand, Sturmwand oder Spiegel.
        void BaueWand(Technik t, bool vomSpieler, Vector3 mitte, Vector3 normale)
        {
            foreach (var alt in m_Waende) if (alt.VomSpieler == vomSpieler) alt.Bis = 0f;
            var go = new GameObject(t.ToString());
            go.transform.SetParent(transform, true);
            go.transform.SetPositionAndRotation(mitte, Quaternion.LookRotation(normale));
            var wand = new Wand { T = t, Go = go, VomSpieler = vomSpieler, Mitte = mitte, Normale = normale, Ab = Time.time, Bis = Time.time + DuellRegeln.k_WandDauer };
            switch (t)
            {
                case Technik.Steinwand:
                {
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
                    DuellKlang.Spielen(DuellKlang.Krachen, mitte, 0.9f);
                    break;
                }
                case Technik.Flammenschild:
                    DuellFx.Flammenvorhang(go.transform, Wand.Breite, Wand.Hoehe);
                    DuellKlang.Spielen(DuellKlang.Fauchen, mitte, 1f);
                    break;
                case Technik.Sturmwand:
                    DuellFx.Windwand(go.transform, Wand.Breite, Wand.Hoehe);
                    DuellKlang.Spielen(DuellKlang.Sturm, mitte, 1f);
                    break;
                case Technik.Spiegelschild:
                    DuellFx.Spiegelwand(go.transform, Wand.Breite, Wand.Hoehe);
                    DuellKlang.Spielen(DuellKlang.Glocke, mitte, 0.9f);
                    break;
                default:
                    DuellFx.Energiewand(go.transform, Wand.Breite, Wand.Hoehe);
                    DuellKlang.Spielen(DuellKlang.Blitzknall, mitte, 0.8f);
                    break;
            }
            DuellFx.Druckwelle(mitte + Vector3.up * 0.02f, Vector3.up, 1.3f, Leuchtfarbe(DuellRegeln.Von(t).Element, 0.5f), 0.4f);
            m_Waende.Add(wand);
        }

        // ---------- Kontrolle ----------

        // Eine Kontroll-Technik hat den Spieler getroffen: er kann eine Weile nichts wirken.
        void KontrolleSpieler(Technik t)
        {
            var (art, dauer) = DuellRegeln.KontrolleVon(t);
            if (art == Kontrolle.Keine || Time.time < m_SpielerSchutzBis) return;
            m_SpielerKontrolle = art;
            m_SpielerKontrolleBis = Time.time + dauer;
            m_SpielerSchutzBis = m_SpielerKontrolleBis + DuellRegeln.k_KontrollSchutz;
            DuellHud.Kontrollanzeige(m_Kopf, art, dauer, DuellRegeln.Farbe(DuellRegeln.Von(t).Element));
            DuellFx.Fesseln(transform, SpielerFuss, m_Kopf, art, dauer, DuellRegeln.Farbe(DuellRegeln.Von(t).Element), true);
            Meldung?.Invoke($"{DuellRegeln.Name(art)}! {dauer:F1} s keine Technik");
            Debug.Log($"[Duell] Spieler {art} für {dauer:F1} s durch {t}");
        }

        // Eine Kontroll-Technik hat den Gegner getroffen. Gegen den Computer setzt sie auch seinen
        // Angriff aus; im Netz zeigt sie nur, was beim Mitspieler gerade passiert.
        void KontrolleGegner(Technik t)
        {
            var (art, dauer) = DuellRegeln.KontrolleVon(t);
            if (art == Kontrolle.Keine || Time.time < m_GegnerSchutzBis || m_Gegner.Besiegt) return;
            m_GegnerKontrolleBis = Time.time + dauer;
            m_GegnerSchutzBis = m_GegnerKontrolleBis + DuellRegeln.k_KontrollSchutz;
            m_Gegner.Kontrolle(art, dauer);
            DuellFx.Fesseln(transform, GegnerFuss, m_Gegner.KopfPunkt, art, dauer, DuellRegeln.Farbe(DuellRegeln.Von(t).Element), false);
            DuellHud.Ruf(DuellRegeln.Name(art), m_Gegner.transform.position + Vector3.up * 2.6f, new Color(1f, 0.9f, 0.3f), true);
            if (!ImNetz && m_Holt) AngriffAbbrechen();
            Debug.Log($"[Duell] {GegnerName} {art} für {dauer:F1} s durch {t}");
        }

        void AngriffAbbrechen()
        {
            m_Holt = false;
            if (m_GehaltenerAngriff != null && !m_GehaltenerAngriff.Weg) Zerplatzen(m_GehaltenerAngriff, m_GehaltenerAngriff.Pos);
            m_GehaltenerAngriff = null;
            if (m_Ziellinie != null) Destroy(m_Ziellinie);
            m_NaechsterAngriff = Time.time + Mathf.Max(m_GegnerKontrolleBis - Time.time, 0f) + 1.2f;
        }

        // Der Spieler ist einem Angriff knapp ausgewichen.
        void Ausweichen(Technik t)
        {
            Ausweicher++;
            SpielerKraft = Mathf.Min(DuellRegeln.k_KraftMax, SpielerKraft + DuellRegeln.k_AusweichKraft);
            var vorn = m_Kopf.forward; vorn.y = 0f;
            vorn = vorn.sqrMagnitude > 1e-4f ? vorn.normalized : -m_ZuSpieler;
            DuellHud.Ruf("Ausgewichen", m_Kopf.position + vorn * 1.3f + Vector3.up * 0.12f, new Color(0.4f, 1f, 0.85f), true);
            DuellHud.Schwebetext($"+{DuellRegeln.k_AusweichKraft:F0} KRAFT", m_Kopf.position + vorn * 1.3f - Vector3.up * 0.12f, new Color(0.35f, 0.9f, 1f), 0.07f);
            DuellKlang.Spielen(DuellKlang.Wusch, m_Kopf.position, 0.9f, false);
            DuellHud.Zeit.Stopp(0.12f, 0.35f);
            Ausgewichen?.Invoke();
            Meldung?.Invoke($"Ausgewichen: {DuellRegeln.Name(t)}   ·   +{DuellRegeln.k_AusweichKraft:F0} Kraft");
            Debug.Log($"[Duell] Spieler weicht {t} aus ({Ausweicher})");
        }

        // ---------- Computer-Gegner ----------

        // Der Computer sieht, wohin du zielst, und weicht manchmal aus oder hebt den Schild.
        void GegnerReagiert(Technik t, Vector3 zielpunkt)
        {
            var w = DuellRegeln.Von(t);
            if (w.Art == Art.Schild || !Laeuft || m_Holt || GegnerKontrolliert) return;
            var gezielt = w.Art == Art.Einschlag ? DuellRegeln.ImKreis(GegnerFuss, zielpunkt, w.Radius + 0.3f) : true;
            if (!gezielt) return;
            var x = Random.value;
            if (x < 0.15f && !m_Waende.Exists(v => !v.VomSpieler)) Invoke(nameof(GegnerWand), Random.Range(0.15f, 0.3f));
            else if (x < 0.42f) Invoke(nameof(GegnerRolle), Random.Range(0.15f, 0.35f));
        }

        void GegnerRolle()
        {
            if (!Laeuft || m_Gegner == null || m_Holt || GegnerKontrolliert) return;
            var richtung = m_Seitwaerts > 0.4f ? -1f : m_Seitwaerts < -0.4f ? 1f : (Random.value < 0.5f ? -1f : 1f);
            m_Seitwaerts = Mathf.Clamp(m_Seitwaerts + richtung * 1.3f, -k_Seitraum, k_Seitraum);
            m_Gegner.Rolle(m_GegnerBasis + m_Seitlich * m_Seitwaerts);
            m_NeuesSeitziel = Time.time + 2f;
            Debug.Log("[Duell] Bändiger rollt zur Seite");
        }

        void GegnerWand()
        {
            if (!Laeuft || m_Gegner == null || GegnerKontrolliert) return;
            m_Gegner.Wand();
            Erzeugen("K" + (++m_Nummer), DuellRegeln.Schild(GegnerElement), false, m_Gegner.Kernpunkt, m_ZuSpieler, SpielerFuss);
            Debug.Log("[Duell] Bändiger baut einen Schild");
        }

        void GegnerKi(float t)
        {
            if (GegnerKontrolliert) return;
            if (t >= m_NeuesSeitziel && !m_Holt)
            {
                m_Seitwaerts = Random.Range(-k_Seitraum, k_Seitraum);
                m_Gegner.Gehe(m_GegnerBasis + m_Seitlich * m_Seitwaerts);
                m_NeuesSeitziel = t + Random.Range(2.5f, 4.5f);
            }

            if (!m_Holt && t >= m_NaechsterAngriff)
            {
                var techniken = DuellRegeln.Techniken(GegnerElement);
                m_Geplant = techniken[Random.Range(0, 3)];   // die ersten drei greifen an, der vierte ist der Schild
                var w = DuellRegeln.Von(m_Geplant);
                var ansage = w.Art == Art.Einschlag ? 0.5f : 1f;
                m_Holt = true;
                m_AngriffAb = t + ansage;
                m_Gegner.Ausholen(m_Geplant, ansage);
                var farbe = DuellRegeln.Farbe(GegnerElement);
                var hand = m_Gegner.Hand(true);
                if (hand != null) DuellFx.Sammeln(hand, farbe, ansage);
                DuellKlang.Spielen(DuellKlang.Aufladen, m_Gegner.Kernpunkt, 0.8f, false);
                DuellHud.Ruf(DuellRegeln.Name(m_Geplant), m_Gegner.transform.position + Vector3.up * 2.35f, farbe, DuellRegeln.IstGross(m_Geplant));
                // Er zielt jetzt und hält das Ziel: wer während der Ansage zur Seite geht, weicht aus.
                m_GesperrtBrust = SpielerBrust;
                m_GesperrtFuss = SpielerFuss;
                m_GehaltenerAngriff = null;
                if (w.Art == Art.Geschoss)
                {
                    if (m_Geplant != Technik.Steinfaust)
                    {
                        m_GehaltenerAngriff = Flug("K" + (++m_Nummer), m_Geplant, false, m_Gegner.Faustpunkt(true));
                        m_GehaltenerAngriff.Halter = () => m_Gegner.Faustpunkt(true);
                    }
                    m_Ziellinie = DuellFx.Ziellinie(transform, () => m_Gegner != null ? m_Gegner.Faustpunkt(true) : m_GesperrtBrust, m_GesperrtBrust, farbe, ansage);
                }
                else if (w.Art == Art.Welle)
                {
                    var bis = GegnerFuss + (m_GesperrtFuss - GegnerFuss).normalized * (Abstand + 1.5f);
                    DuellFx.Riss(transform, GegnerFuss, bis, new Color(farbe.r, farbe.g, farbe.b, 0.55f), ansage + 0.4f);
                }
                Debug.Log($"[Duell] Bändiger holt aus: {m_Geplant}");
            }

            if (m_Holt && t >= m_AngriffAb)
            {
                m_Holt = false;
                m_Gegner.Schlagen();
                if (m_Ziellinie != null) Destroy(m_Ziellinie);
                var faust = m_Gegner.Faustpunkt(true);
                // kleine Streuung, damit er nicht immer perfekt trifft
                var streuung = m_Seitlich * Random.Range(-0.12f, 0.12f) + Vector3.up * Random.Range(-0.08f, 0.08f);
                var zuZiel = m_GesperrtBrust + streuung - faust;
                if (m_GehaltenerAngriff != null && !m_GehaltenerAngriff.Weg)
                {
                    var g = m_GehaltenerAngriff;
                    g.Halter = null;
                    g.Tempo = (m_GesperrtBrust + streuung - g.Pos).normalized * DuellRegeln.Von(g.T).Tempo;
                    if (g.T == Technik.Blitzstrahl)
                    {
                        var s = g.Go.GetComponent<Strahlzucken>();
                        if (s != null) s.Ursprung = g.Pos;
                    }
                    DuellFx.Druckwelle(g.Pos, g.Tempo, 0.4f, Leuchtfarbe(GegnerElement), 0.25f);
                    Abflugklang(g.T, g.Pos);
                }
                else if (m_GehaltenerAngriff == null)
                {
                    var flach = m_GesperrtFuss - GegnerFuss; flach.y = 0f;
                    Erzeugen("K" + (++m_Nummer), m_Geplant, false, faust, m_Geplant == Technik.Steinfaust ? zuZiel : flach, m_GesperrtFuss);
                }
                m_GehaltenerAngriff = null;
                var tempo = Mathf.Lerp(1f, 0.75f, (m_Runde - 1) / 2f);
                m_NaechsterAngriff = t + Random.Range(2.8f, 4.4f) * tempo;
                if (DuellRegeln.IstGross(m_Geplant)) DuellHud.Zeit.Stopp(0.14f, 0.45f);
            }
        }

        // Netz: der Avatar folgt dem echten Spieler.
        void NetzAvatar()
        {
            var kopf = VonGegenueber(m_Netz.GegnerKopf);
            m_Gegner.Gehe(new Vector3(kopf.x, m_Boden, kopf.z));
            m_Gegner.FesteGier = transform.eulerAngles.y + m_Netz.GegnerGier + 180f;
            if (GegnerLeben != m_Netz.GegnerLeben)
            {
                GegnerLeben = m_Netz.GegnerLeben;
                m_Gegner.ZeigeLeben(GegnerLeben / (float)DuellRegeln.k_Leben);
            }
        }

        // Für DuellNetz: Kopf, Blickrichtung und Leben im eigenen Raum.
        public (Vector3 kopf, float gier, int leben) NetzZustand()
        {
            var k = transform.InverseTransformPoint(m_Kopf.position);
            k.y = m_Kopf.position.y - m_Boden;
            var gier = Mathf.DeltaAngle(transform.eulerAngles.y, m_Kopf.eulerAngles.y);
            return (k, gier, SpielerLeben);
        }

        // ---------- Ablauf ----------

        void Update()
        {
            var t = Time.time;
            if (Kombo > 0 && t >= m_KomboBis) Kombo = 0;
            if (m_RundeWeiterAb > 0f && t >= m_RundeWeiterAb)
            {
                m_RundeWeiterAb = -1f;
                var ende = DuellRegeln.Duellsieger(SiegeSpieler, SiegeGegner) != 0;
                if (!ImNetz && !ende) Neustart(false);
                else if (ImNetz && m_Netz.Meine == DuellNetz.Rolle.Ersteller)
                {
                    Neustart(ende);
                    m_Netz.Melden("N", ende ? "1" : "0");
                }
                else if (!ImNetz) Meldung?.Invoke(SiegeSpieler > SiegeGegner ? "Du gewinnst das Duell! Neues Duell mit dem Knopf." : "Der Bändiger gewinnt. Neues Duell mit dem Knopf.");
            }
            if (Pausiert || m_Gegner == null) return;
            var dt = Time.deltaTime;
            Waende(t);
            if (ImNetz) NetzAvatar();
            if (!Laeuft) return;
            SpielerKraft = DuellRegeln.Auffuellen(SpielerKraft, dt);
            if (!ImNetz) GegnerKi(t);
            Bewegen(t, dt);
            Einschlaege(t);
            if (!Laeuft) { Aufraeumen(); return; }
            Begegnungen();
            Wandtreffer();
            Aufraeumen();
        }

        void Aufraeumen() => m_Geschosse.RemoveAll(g => g.Weg);

        void Bewegen(float t, float dt)
        {
            for (var i = 0; i < m_Geschosse.Count && Laeuft; i++)
            {
                var g = m_Geschosse[i];
                if (g.Weg) continue;
                var w = DuellRegeln.Von(g.T);
                if (g.Halter != null) { g.Pos = g.Halter(); g.Go.transform.position = g.Pos; continue; }
                if (t < g.StartBis)
                {
                    var a = Mathf.Clamp01((t - g.AufstiegAb) / Mathf.Max(0.01f, g.StartBis - g.AufstiegAb));
                    var e = 1f + 2.2f * Mathf.Pow(a - 1f, 3f) + 1.2f * Mathf.Pow(a - 1f, 2f);
                    g.Pos = Vector3.LerpUnclamped(g.AufstiegVon, g.AufstiegNach, e);
                    g.Go.transform.position = g.Pos;
                    g.Go.transform.Rotate(Vector3.up, 240f * dt, Space.World);
                    continue;
                }
                if (g.Tempo.sqrMagnitude < 1e-6f)
                {
                    // Steinfaust ist oben: fliegt in die beim Wirken gezielte Richtung
                    var ziel = g.VomSpieler ? GegnerZiel : m_GesperrtBrust;
                    var abflug = g.Abflug.sqrMagnitude > 1e-6f ? g.Abflug : ziel - g.Pos;
                    g.Tempo = (g.VomSpieler ? DuellRegeln.Zielrichtung(g.Pos, abflug, ziel) : abflug.normalized) * w.Tempo;
                    DuellFx.Druckwelle(g.Pos, g.Tempo, 0.35f, new Color(0.8f, 0.7f, 0.55f, 0.6f), 0.25f);
                    DuellKlang.Spielen(DuellKlang.Krachen, g.Pos, 0.5f);
                }
                var schritt = g.Tempo * dt;
                g.Pos += schritt;
                g.Go.transform.position = g.Pos;
                if (g.T == Technik.Steinfaust) g.Go.transform.Rotate(Vector3.Cross(Vector3.up, g.Tempo).normalized, 600f * dt, Space.World);
                if (g.T == Technik.Windklinge) g.Go.transform.rotation = Quaternion.LookRotation(g.Tempo) * Quaternion.Euler(0f, 0f, t * 900f);

                if (w.AmBoden)
                {
                    g.Gelaufen += schritt.magnitude;
                    while (g.NaechsterStachel <= g.Gelaufen)
                    {
                        var p = g.Pos - g.Tempo.normalized * (g.Gelaufen - g.NaechsterStachel);
                        p.y = m_Boden;
                        if (g.T == Technik.Stachelwelle) Stachel.Setzen(transform, p, (g.VomSpieler ? 0.6f : 0.5f) * Random.Range(0.8f, 1.15f));
                        else if (g.T == Technik.Wirbelsturm) DuellFx.Staub(p, 0.5f, new Color(0.7f, 0.75f, 0.72f), 3);
                        else DuellFx.Brandspur(p, 0.7f);
                        g.NaechsterStachel += g.T == Technik.Stachelwelle ? 0.22f : 0.45f;
                    }
                    if (g.Gelaufen >= g.Strecke) { g.Weg = true; Verschwinden(g); continue; }
                }
                else if ((g.Pos - transform.position).sqrMagnitude > 400f || g.Pos.y < m_Boden - 0.2f)
                {
                    Zerplatzen(g, g.Pos);
                    continue;
                }

                if (g.VomSpieler)
                {
                    if (!ImNetz && !m_Gegner.Besiegt && DuellRegeln.TrifftKapsel(g.Pos, g.Radius, GegnerUnten, GegnerOben, DuellRegeln.k_GegnerRadius))
                        TrifftGegner(g);
                }
                else
                {
                    var abstand = DuellRegeln.AbstandZuStrecke(g.Pos, SpielerUnten, SpielerOben) - g.Radius - DuellRegeln.k_SpielerRadius;
                    g.Nah = Mathf.Min(g.Nah, abstand);
                    if (abstand <= 0f) TrifftSpieler(g.Id, g.T, g.Pos, g);
                    else if (!g.Vorbei && DuellRegeln.IstVorbei(g.Pos, SpielerFuss, g.Tempo))
                    {
                        g.Vorbei = true;
                        if (g.Nah < DuellRegeln.k_KnappVorbei) Ausweichen(g.T);
                    }
                }
            }
        }

        // Einschläge nach ihrer Ansage, je nach Technik.
        void Einschlaege(float t)
        {
            for (var i = 0; i < m_Einschlaege.Count && Laeuft; i++)
            {
                var e = m_Einschlaege[i];
                if (e.Fertig || t < e.Bis) continue;
                e.Fertig = true;
                var r = DuellRegeln.Von(e.T).Radius;
                switch (e.T)
                {
                    case Technik.Felssaeule: DuellFx.Saeule(transform, e.Mitte); DuellKlang.Spielen(DuellKlang.Krachen, e.Mitte, 1f); break;
                    case Technik.Aufwind: DuellFx.Windhose(e.Mitte, r); DuellKlang.Spielen(DuellKlang.Sturm, e.Mitte, 1f); break;
                    case Technik.Sternenfall: DuellFx.ArkanEinschlag(e.Mitte, 1.1f); DuellKlang.Spielen(DuellKlang.Donner, e.Mitte, 0.9f); break;
                    case Technik.Bannkreis: DuellFx.Bannschlag(e.Mitte, r); DuellKlang.Spielen(DuellKlang.Glocke, e.Mitte, 1f); break;
                    default: DuellFx.Donnerkeil(e.Mitte); DuellKlang.Spielen(DuellKlang.Donner, e.Mitte, 1f); break;
                }
                if (e.VomSpieler)
                {
                    if (!ImNetz && !m_Gegner.Besiegt && DuellRegeln.ImKreis(GegnerFuss, e.Mitte, r)) TrifftGegner(null, e.T, m_Gegner.Kernpunkt);
                }
                else if (DuellRegeln.ImKreis(SpielerFuss, e.Mitte, r)) TrifftSpieler(e.Id, e.T, SpielerBrust, null);
                else if (e.WarDrin) Ausweichen(e.T);
            }
            m_Einschlaege.RemoveAll(e => e.Fertig);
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
                    if (!aBleibt) Zerplatzen(a, a.Pos);
                    if (!bBleibt) Zerplatzen(b, b.Pos);
                }
        }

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
                if (w.Platten.Count > 0)
                {
                    var zittern = t - w.Ab < 0.3f ? (0.3f - (t - w.Ab)) * 0.05f : 0f;
                    w.Go.transform.position = w.Mitte + Random.insideUnitSphere * zittern;
                }
                if (t >= w.Bis || w.Treffer >= DuellRegeln.k_WandHaelt)
                {
                    if (w.T == Technik.Steinwand) foreach (var (p, h, _) in w.Platten) DuellFx.FelsEinschlag(p.position, Mathf.Min(0.5f, h * 0.35f));
                    else if (w.T == Technik.Flammenschild) DuellFx.FeuerEinschlag(w.Mitte + Vector3.up * 0.7f, 0.5f);
                    else DuellFx.Druckwelle(w.Mitte + Vector3.up * 0.75f, w.Normale, 1f, Leuchtfarbe(DuellRegeln.Von(w.T).Element), 0.3f);
                    DuellKlang.Spielen(w.T == Technik.Blitzschild ? DuellKlang.Blitzknall : DuellKlang.Krachen, w.Mitte, 0.7f);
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
                        if (DuellRegeln.Spiegelt(w.T, g.T))
                        {
                            // zurück zum Werfer, jetzt gehört es dem Schildträger
                            g.VomSpieler = w.VomSpieler;
                            g.Tempo = Vector3.Reflect(g.Tempo, w.Normale);
                            g.Pos += w.Normale * (Wand.Dicke + g.Radius);
                            g.Nah = 99f; g.Vorbei = false;
                            DuellFx.Druckwelle(g.Pos, w.Normale, 0.9f, Leuchtfarbe(Element.Arkan), 0.3f);
                            DuellKlang.Spielen(DuellKlang.Glocke, g.Pos, 1f);
                            DuellHud.Ruf("Gespiegelt", g.Pos + Vector3.up * 0.4f, DuellRegeln.Farbe(Element.Arkan), false);
                            Debug.Log($"[Duell] Spiegelschild wirft {g.T} zurück");
                            continue;
                        }
                        Debug.Log($"[Duell] Schild ({(w.VomSpieler ? "Spieler" : GegnerName)}) hält {g.T} ab, {w.Treffer}/{DuellRegeln.k_WandHaelt}");
                        Zerplatzen(g, g.Pos);
                    }
                }
            }
        }

        // Geschoss explodiert mit dem Effekt seines Elements.
        void Zerplatzen(Geschoss g, Vector3 pos)
        {
            if (g.Weg) return;
            g.Weg = true;
            var w = DuellRegeln.Von(g.T);
            switch (w.Element)
            {
                case Element.Feuer:
                    DuellFx.FeuerEinschlag(pos, g.Radius * 2f);
                    DuellKlang.Spielen(g.T == Technik.Drache ? DuellKlang.Krachen : DuellKlang.Einschlag, pos, 0.8f);
                    if (pos.y - m_Boden < 0.6f) DuellFx.Brandspur(new Vector3(pos.x, m_Boden, pos.z), g.Radius * 5f);
                    break;
                case Element.Blitz:
                {
                    DuellFx.Druckwelle(pos, Vector3.up, 0.6f, new Color(0.6f, 0.85f, 1f, 0.9f), 0.25f);
                    var hof = DuellFx.Hof(new GameObject("Blitzhof").transform, 1.2f, new Color(0.6f, 0.85f, 1f, 0.6f));
                    hof.transform.parent.position = pos;
                    var hm = hof.main; hm.loop = false; hm.duration = 0.1f;
                    Destroy(hof.transform.parent.gameObject, 0.6f);
                    DuellKlang.Spielen(DuellKlang.Blitzknall, pos, 0.8f);
                    break;
                }
                case Element.Luft:
                    DuellFx.WindEinschlag(pos, g.Radius * 2.5f);
                    DuellKlang.Spielen(DuellKlang.Wusch, pos, 0.8f);
                    break;
                case Element.Arkan:
                    DuellFx.ArkanEinschlag(pos, g.Radius * 2.2f);
                    DuellKlang.Spielen(DuellKlang.Glocke, pos, 0.7f);
                    break;
                default:
                    DuellFx.FelsEinschlag(pos, g.Radius * 2f);
                    DuellKlang.Spielen(DuellKlang.Krachen, pos, 0.8f);
                    break;
            }
            Verschwinden(g);
        }

        // Spuren noch ausklingen lassen, den Rest sofort weg.
        void Verschwinden(Geschoss g)
        {
            if (g.Go == null) return;
            var spur = g.Go.GetComponentInChildren<TrailRenderer>();
            if (spur != null)
            {
                spur.emitting = false;
                foreach (var ps in g.Go.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                foreach (var r in g.Go.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
                foreach (var r in g.Go.GetComponentsInChildren<LineRenderer>()) r.enabled = false;
                foreach (var l in g.Go.GetComponentsInChildren<Light>()) l.enabled = false;
                Destroy(g.Go, spur.time + 0.1f);
                g.Go = null;
            }
            else { Destroy(g.Go); g.Go = null; }
        }

        // Ein Geschoss (oder Einschlag) des Gegners trifft den Spieler. Im Netz wird es gemeldet.
        void TrifftSpieler(string id, Technik t, Vector3 wo, Geschoss g)
        {
            var wurf = Random.value;
            var krit = DuellRegeln.IstVolltreffer(wurf);
            var schaden = DuellRegeln.Schaden(t, Random.Range(0.9f, 1.1f), wurf);
            if (g != null) Zerplatzen(g, g.Pos);
            Kombo = 0;
            SpielerLeben = Mathf.Max(0, SpielerLeben - schaden);
            DuellKlang.Spielen(DuellKlang.Treffer, m_Kopf.position, 1f);
            SpielerGetroffen?.Invoke(schaden);
            Treffer?.Invoke(false);
            Meldung?.Invoke($"Getroffen von {DuellRegeln.Name(t)}: {schaden}");
            DuellHud.Zeit.Stopp(krit ? 0.09f : 0.05f, 0.05f);
#if UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
            if (ImNetz && id != null && id.StartsWith("G")) m_Netz.Melden("T", "S" + id.Substring(1), schaden.ToString(), krit ? "1" : "0", ((int)t).ToString());
            Debug.Log($"[Duell] Treffer {t} auf Spieler, {schaden} Schaden{(krit ? " Volltreffer" : "")}, Leben {SpielerLeben}:{GegnerLeben}");
            if (SpielerLeben <= 0)
            {
                if (ImNetz) m_Netz.Melden("K");
                RundeVorbei(false);
                return;
            }
            KontrolleSpieler(t);
        }

        // Ein Geschoss des Spielers trifft den Computer-Gegner.
        void TrifftGegner(Geschoss g) => TrifftGegner(g, g.T, g.Pos);

        void TrifftGegner(Geschoss g, Technik t, Vector3 wo)
        {
            var wurf = Random.value;
            var krit = DuellRegeln.IstVolltreffer(wurf);
            var schaden = DuellRegeln.Schaden(t, Random.Range(0.9f, 1.1f), wurf);
            if (g != null) Zerplatzen(g, g.Pos);
            GegnerTreffer(t, schaden, krit, wo);
        }

        // Anzeige und Rechnung für einen Treffer auf den Gegner (Computer oder gemeldet aus dem Netz).
        void GegnerTreffer(Technik t, int schaden, bool krit, Vector3 wo)
        {
            Treffer?.Invoke(true);
            Kombo = Time.time < m_KomboBis ? Kombo + 1 : 1;
            m_KomboBis = Time.time + DuellRegeln.k_KomboZeit;
            if (!ImNetz)
            {
                schaden = Mathf.RoundToInt(schaden * DuellRegeln.KomboFaktor(Kombo));
                GegnerLeben = Mathf.Max(0, GegnerLeben - schaden);
            }
            m_Gegner.Getroffen(wo.y > m_Gegner.transform.position.y + 1.5f);
            m_Gegner.ZeigeLeben(Mathf.Max(0, GegnerLeben - (ImNetz ? schaden : 0)) / (float)DuellRegeln.k_Leben);
            var farbe = krit ? new Color(1f, 0.9f, 0.2f) : DuellRegeln.Farbe(DuellRegeln.Von(t).Element);
            DuellHud.Schwebetext(krit ? $"{schaden}!" : schaden.ToString(), wo + Vector3.up * 0.25f, farbe, krit ? 0.2f : 0.14f);
            if (krit) DuellHud.Schwebetext("VOLLTREFFER", wo + Vector3.up * 0.55f, new Color(1f, 0.9f, 0.2f), 0.09f);
            if (Kombo >= 2) DuellHud.Schwebetext($"x{Kombo} KOMBO", wo + Vector3.up * 0.8f, new Color(0.4f, 0.9f, 1f), 0.1f);
            Meldung?.Invoke($"{DuellRegeln.Name(t)} trifft: {schaden}" + (Kombo >= 2 ? $"   ·   x{Kombo} Kombo" : ""));
            DuellHud.Zeit.Stopp(krit ? 0.09f : 0.055f, 0.04f);
            Debug.Log($"[Duell] Treffer {t} auf {GegnerName}, {schaden} Schaden{(krit ? " Volltreffer" : "")}, Kombo {Kombo}, Leben {SpielerLeben}:{GegnerLeben}");
            if (!ImNetz && GegnerLeben <= 0) { RundeVorbei(true); return; }
            KontrolleGegner(t);
        }

        void RundeVorbei(bool spielerGewinnt)
        {
            if (!Laeuft) return;
            Laeuft = false;
            CancelInvoke(nameof(AnsageKampf));
            if (m_Ziellinie != null) Destroy(m_Ziellinie);
            if (spielerGewinnt) { SiegeSpieler++; GegnerLeben = 0; m_Gegner.Falle(); DuellKlang.Spielen(DuellKlang.Sieg, m_Kopf.position, 0.8f); }
            else { SiegeGegner++; m_Gegner.Jubeln(); }
            DuellHud.Zeit.Stopp(0.9f, 0.25f);
            RundeEnde?.Invoke(spielerGewinnt);
            // Geschosse nicht aus der Liste nehmen (es kann gerade über sie gelaufen werden), nur beenden
            foreach (var g in m_Geschosse) if (!g.Weg) { g.Weg = true; Verschwinden(g); }
            m_Einschlaege.Clear();
            var ende = DuellRegeln.Duellsieger(SiegeSpieler, SiegeGegner);
            DuellHud.Ansage("K.O.", spielerGewinnt ? "Runde an dich" : $"Runde an {(ImNetz ? "den Mitspieler" : "den Bändiger")}",
                spielerGewinnt ? new Color(1f, 0.75f, 0.2f) : new Color(1f, 0.25f, 0.2f), AnsageOrt, 1.6f);
            if (ende != 0) Invoke(ende > 0 ? nameof(AnsageSieg) : nameof(AnsageNiederlage), 2.2f);
            Meldung?.Invoke(spielerGewinnt ? $"Runde an dich! Stand {SiegeSpieler}:{SiegeGegner}" : $"Runde verloren. Stand {SiegeSpieler}:{SiegeGegner}");
            Debug.Log($"[Duell] Runde vorbei, {(spielerGewinnt ? "Spieler" : GegnerName)} gewinnt, Stand {SiegeSpieler}:{SiegeGegner}, ausgewichen {Ausweicher}");
            m_RundeWeiterAb = Time.time + 4f;
        }

        void AnsageSieg() => DuellHud.Ansage("SIEG", $"{SiegeSpieler} : {SiegeGegner}", new Color(1f, 0.85f, 0.3f), AnsageOrt, 2.5f);
        void AnsageNiederlage() => DuellHud.Ansage("NIEDERLAGE", $"{SiegeSpieler} : {SiegeGegner}", new Color(1f, 0.3f, 0.25f), AnsageOrt, 2.5f);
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
