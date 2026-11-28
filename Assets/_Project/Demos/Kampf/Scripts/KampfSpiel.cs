using System.Collections;
using System.Collections.Generic;
using CardboardXR.UI;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Der Kampf selbst, auf der verankerten Arena: baut die beiden Monster, steuert den Gegner,
    // rechnet Angriffe ab und zeigt Lebens- und Ausdauerbalken und Schadenszahlen über den Köpfen.
    // Jedes Monster hat vier Angriffe (siehe MonsterArt): Fernangriff, Nahkampf, Wurf oder Schutz und
    // einen Spezialangriff. Nahkampf und Würfe werfen um, Ausdauer entscheidet, wie lange man
    // durchhält. Die Arena ist um ihren Maßstab verkleinert, alles darunter rechnet in Arena-Einheiten.
    public class KampfSpiel : MonoBehaviour
    {
        public Kreatur Spieler, Gegner;
        public MonsterArt SpielerArt, GegnerArt;
        public bool Laeuft { get; private set; }
        public bool Pausiert;
        public string Sieger { get; private set; }
        public Transform Kopf;            // die Kamera, für Balken und Zahlen, die zum Betrachter zeigen
        public event System.Action<string> Meldung;
        public Trainer GegnerTrainer { get; private set; }
        public Stadion Stadion { get; private set; }
        public bool ArenaModus { get; private set; }

        Vector3? m_Ziel;
        Angriff m_NachLauf;        // Nahkampf oder Wurf, der nach dem Hinlaufen kommt
        float m_GegnerDenktAb;
        float m_FreiAb;            // bis dahin bleibt das Monster, wo es hingeschickt wurde
        readonly HashSet<Kreatur> m_Werfer = new();
        readonly Dictionary<Kreatur, float> m_TrifftUm = new();   // wann der laufende Angriff einschlägt
        float m_GegnerHatGeprueft;
        readonly List<(Transform t, TMP_Text text, float geboren, Color farbe)> m_Zahlen = new();
        readonly Dictionary<Kreatur, (Transform balken, Transform fuellung, Renderer fuellRenderer, Transform ausdauer, Renderer ausdauerRenderer)> m_Balken = new();

        public delegate (GameObject modell, Material material) ModellQuelle(MonsterArt art);

        // Baut den Kampf unter dem Anker. massstab: Meter pro Arena-Einheit (Zimmer 0,24, Stadion größer).
        // arenaModus: Stadion mit Publikum drumherum statt des eigenen Zimmers. Die Kulisse gehört dem
        // Gegner: gegen die Schildkröte am Strand, gegen die Echse im Vulkan, gegen das Frettchen im Gewitter.
        public static KampfSpiel Bauen(Transform anker, ModellQuelle modelle, MonsterArt spielerArt, Transform kopf, float massstab, bool arenaModus)
        {
            KampfFx.S = massstab;
            ZurKamera.Kopf = kopf;
            var go = new GameObject("Arena");
            go.transform.SetParent(anker, false);
            go.transform.localScale = Vector3.one * massstab;
            var spiel = go.AddComponent<KampfSpiel>();
            spiel.Kopf = kopf;
            spiel.ArenaModus = arenaModus;
            spiel.SpielerArt = spielerArt;
            spiel.GegnerArt = KampfRegeln.GegnerZu(spielerArt);
            if (modelle(spiel.GegnerArt).modell == null) spiel.GegnerArt = KampfRegeln.GegnerZu(spiel.GegnerArt);
            if (arenaModus) spiel.Stadion = Stadion.Bauen(go.transform, spiel.GegnerArt.Typ);
            else spiel.Randmarke(spiel.GegnerArt.Typ);
            // Gegnerischer Trainer am Feldrand hinter dem Gegner
            spiel.GegnerTrainer = Trainer.Bauen(go.transform, new Vector3(0f, 0f, -7.6f), 1.78f);
            var (sm, smat) = modelle(spielerArt);
            var (gm, gmat) = modelle(spiel.GegnerArt);
            spiel.Spieler = spiel.Figur(spielerArt, sm, smat, true);
            spiel.Gegner = spiel.Figur(spiel.GegnerArt, gm, gmat, false);
            spiel.Spieler.Gegner = spiel.Gegner;
            spiel.Gegner.Gegner = spiel.Spieler;
            spiel.Neustart();
            return spiel;
        }

        // Ein dünner Kreis am Boden zeigt, wie weit die Arena reicht, in der Farbe der Kulisse, dazu
        // ein paar Teilchen des Elements (Glut, Gischt oder Funken).
        void Randmarke(Element thema)
        {
            const int teile = 48;
            var farbe = thema == Element.Normal ? new Color(1f, 1f, 1f, 0.35f) : KampfFx.Farbe(thema);
            farbe.a = 0.5f;
            for (var i = 0; i < teile; i++)
            {
                var a = i * Mathf.PI * 2f / teile;
                var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (KampfRegeln.k_ArenaRadius + 0.6f);
                var s = KampfFx.Flaechenteil(PrimitiveType.Cube, transform, p + Vector3.up * 0.02f, new Vector3(0.5f, 0.03f, 0.12f), farbe);
                s.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
            }
            if (thema != Element.Normal) KampfFx.Umgebung(transform, thema, KampfRegeln.k_ArenaRadius + 0.8f, 0.1f, 0.5f);
        }

        Kreatur Figur(MonsterArt art, GameObject prefab, Material mat, bool spieler)
        {
            var root = new GameObject(art.Name);
            root.transform.SetParent(transform, false);
            var modell = Instantiate(prefab, root.transform);
            modell.name = "Modell";
            modell.transform.localPosition = Vector3.zero;
            modell.transform.localRotation = Quaternion.identity;
            modell.transform.localScale = Vector3.one * art.Groesse;
            foreach (var r in modell.GetComponentsInChildren<Renderer>())
            {
                if (mat != null) r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }
            var weltmass = art.Groesse * KampfFx.S;

            var kopf = Suchen(modell.transform, "Kopf");
            var maul = new GameObject("Maul").transform;
            maul.SetParent(root.transform, false);
            var fm = maul.gameObject.AddComponent<Folgen>();
            fm.Knochen = kopf != null ? kopf : modell.transform; fm.Koerper = root.transform;
            fm.Versatz = (kopf != null ? art.MaulVersatz : new Vector3(0f, 0.7f, 0.4f)) * weltmass;

            // Schwanzspitze: Flamme bei Feuer, Funken bei Elektro
            if (art.Typ == Element.Feuer || art.Typ == Element.Elektro)
            {
                var (letzter, davor) = Schwanzende(modell.transform);
                if (letzter != null && davor != null)
                {
                    var spitze = new GameObject("Schwanzspitze").transform;
                    spitze.SetParent(root.transform, false);
                    var fs = spitze.gameObject.AddComponent<Folgen>();
                    fs.Knochen = letzter; fs.Koerper = root.transform; fs.Aufrecht = true;
                    fs.Versatz = Quaternion.Inverse(root.transform.rotation) * (letzter.position - davor.position).normalized * 0.28f * weltmass;
                    if (art.Typ == Element.Feuer) KampfFx.Schwanzflamme(spitze); else KampfFx.Schwanzfunken(spitze);
                }
            }

            root.AddComponent<ModellAnim>();
            var k = root.AddComponent<Kreatur>();
            k.Anzeigename = art.Name; k.Typ = art.Typ; k.Maul = maul; k.IstSpieler = spieler; k.Tempo = art.Tempo;
            k.Art = art; k.MaxAusdauer = art.MaxAusdauer; k.Erholung = art.Erholung; k.Ausdauer = art.MaxAusdauer;
            Lebensbalken(k, art.Groesse * 1.45f);
            return k;
        }

        // Die letzten beiden Schwanzknochen (Schwanz1 bis SchwanzN, der höchste ist die Spitze)
        static (Transform letzter, Transform davor) Schwanzende(Transform modell)
        {
            Transform letzter = null, davor = null;
            for (var i = 1; i <= 12; i++)
            {
                var t = Suchen(modell, "Schwanz" + i);
                if (t == null) break;
                davor = letzter; letzter = t;
            }
            return (letzter, davor);
        }

        static Transform Suchen(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = Suchen(c, name); if (f != null) return f; }
            return null;
        }

        void Lebensbalken(Kreatur k, float hoehe)
        {
            var balken = new GameObject("Lebensbalken").transform;
            balken.SetParent(k.transform, false);
            balken.localPosition = Vector3.up * hoehe;
            KampfFx.Flaechenteil(PrimitiveType.Quad, balken, new Vector3(0f, -0.06f, 0f), new Vector3(1.7f, 0.36f, 1f), new Color(0.1f, 0.1f, 0.1f, 0.8f));
            var fuellung = new GameObject("Fuellung").transform;
            fuellung.SetParent(balken, false);
            fuellung.localPosition = new Vector3(-0.8f, 0f, -0.01f);
            var f = KampfFx.Flaechenteil(PrimitiveType.Quad, fuellung, new Vector3(0.8f, 0f, 0f), new Vector3(1.6f, 0.14f, 1f), Color.green);
            // Ausdauer darunter, schmaler, gelb bis türkis
            var ausdauer = new GameObject("Ausdauer").transform;
            ausdauer.SetParent(balken, false);
            ausdauer.localPosition = new Vector3(-0.8f, -0.15f, -0.01f);
            var a = KampfFx.Flaechenteil(PrimitiveType.Quad, ausdauer, new Vector3(0.8f, 0f, 0f), new Vector3(1.6f, 0.07f, 1f), Color.cyan);
            m_Balken[k] = (balken, fuellung, f.GetComponent<Renderer>(), ausdauer, a.GetComponent<Renderer>());
        }

        public void Neustart()
        {
            StopAllCoroutines();
            m_Werfer.Clear(); m_TrifftUm.Clear();
            Spieler.Zuruecksetzen(new Vector3(0f, 0f, 4f), 180f);   // nah beim Betrachter, Blick in die Arena
            Gegner.Zuruecksetzen(new Vector3(0f, 0f, -4f), 0f);
            m_Ziel = null; m_NachLauf = null;
            Sieger = null;
            Laeuft = true;
            m_GegnerDenktAb = Time.time + 1.5f;
            if (GegnerTrainer != null) GegnerTrainer.Neustart();
            if (Stadion != null) Stadion.Jubeln(0.8f);
            var w = KampfRegeln.Wirkung(GegnerArt.Typ, SpielerArt.Typ);
            Melden(w > 1f ? $"Achtung: {GegnerArt.Kurz} ist stark gegen dich. Weich aus und spar Ausdauer!"
                : $"{SpielerArt.Kurz} gegen {GegnerArt.Kurz}. Pack zu, wenn der Gegner müde ist!");
            Debug.Log($"[Kampf] Neue Runde: {SpielerArt.Name} gegen {GegnerArt.Name}");
        }

        void Melden(string text) => Meldung?.Invoke(text);

        // Der Spieler läuft zu einem Punkt (in Weltkoordinaten, etwa wo der Blick den Boden trifft).
        public void LaufeZu(Vector3 welt)
        {
            if (!Laeuft) return;
            var lokal = transform.InverseTransformPoint(welt);
            m_Ziel = KampfRegeln.InArena(lokal, KampfRegeln.k_ArenaRadius);
            m_NachLauf = null;
        }

        Angriff Platz(int i) => SpielerArt.Angriffe[i];

        // Ein Befehl des Spielers (Stimme, Kopf, Hand, Fackel). blickPunkt: wo der Blick den Boden trifft,
        // rechts: rechts aus Sicht des Spielers (Weltrichtung). Gibt den Text für die Anzeige zurück.
        public string Befehlen(Befehl b, Vector3? blickPunkt, Vector3 rechts)
        {
            if (!Laeuft || Pausiert || Spieler == null) return null;
            if (Spieler.Liegt) return "Liegt am Boden!";
            if (Spieler.Gehalten) return "Gepackt!";
            var abstand = Vector3.Distance(Spieler.Pos, Gegner.Pos);
            switch (b)
            {
                case Befehl.Feuer: return Angreifen(Platz(0));
                case Befehl.Kratzer: return Angreifen(Platz(1));
                case Befehl.Wurf: return Angreifen(Platz(2));
                case Befehl.Spezial: return Angreifen(Platz(3));
                case Befehl.Angriff: return Angreifen(abstand <= Platz(1).Reichweite + 0.3f ? Platz(1) : Platz(0));
                case Befehl.Ausweichen: return SpielerWeicht() ? "Ausweichen!" : Muede();
                case Befehl.Links: return SpielerWeicht(-rechts) ? "Links!" : Muede();
                case Befehl.Rechts: return SpielerWeicht(rechts) ? "Rechts!" : Muede();
                case Befehl.Dahin:
                    if (!blickPunkt.HasValue || !Trifft(blickPunkt.Value)) return null;
                    LaufeZu(blickPunkt.Value); m_FreiAb = Time.time + 2.5f; return "Dahin!";
                case Befehl.Ran:
                    m_NachLauf = null;
                    m_Ziel = Gegner.Pos + (Spieler.Pos - Gegner.Pos).normalized * 1.8f; m_FreiAb = Time.time + 2.5f; return "Ran!";
                case Befehl.Zurueck:
                    m_NachLauf = null;
                    m_Ziel = KampfRegeln.InArena(Spieler.Pos + (Spieler.Pos - Gegner.Pos).normalized * 3f, KampfRegeln.k_ArenaRadius - 0.5f); m_FreiAb = Time.time + 2.5f; return "Zurück!";
            }
            return null;
        }

        // Langer Druck auf der Fackel: nah am Gegner packen und werfen, sonst der Spezialangriff.
        public Befehl LangerDruck()
        {
            if (Spieler == null || Gegner == null) return Befehl.Spezial;
            var abstand = Vector3.Distance(Spieler.Pos, Gegner.Pos);
            return Platz(2).Art == AngriffArt.Wurf && abstand <= 3.4f ? Befehl.Wurf : Befehl.Spezial;
        }

        string Muede() => Spieler.Erschoepft ? "Erschöpft!" : !KampfRegeln.KannBezahlen(Spieler.Ausdauer, KampfRegeln.Ausweichen.Kosten) ? "Zu müde!" : null;

        // Greift mit einem der vier Angriffe an. Nahkampf und Wurf laufen erst zum Gegner, wenn er zu weit weg ist.
        public string Angreifen(Angriff m)
        {
            if (Spieler.Erschoepft) return "Erschöpft!";
            if (!KampfRegeln.KannBezahlen(Spieler.Ausdauer, m.Kosten)) return "Zu müde!";
            if (!Spieler.Bereit(m)) return null;
            var abstand = Vector3.Distance(Spieler.Pos, Gegner.Pos);
            var laufen = (m.Art == AngriffArt.Wurf || (m.Art == AngriffArt.Nah && m.Reichweite < 4f)) && abstand > m.Reichweite - 0.4f;
            if (laufen)
            {
                m_NachLauf = m;
                m_Ziel = Gegner.Pos + (Spieler.Pos - Gegner.Pos).normalized * Mathf.Min(1.6f, m.Reichweite - 0.8f);
                m_FreiAb = Time.time + 3f;
                return m.Name + "!";
            }
            return Versuche(Spieler, m) ? m.Name + "!" : null;
        }

        // Große Ansage über der eigenen Figur, wenn ein Befehl ankommt (wie ein Trainer-Ruf im Anime),
        // darunter klein, woher er kam (Stimme, Fackel, Kopf, Hand), damit man das unterscheiden kann.
        public void Ruf(string text, string quelle = null)
        {
            var schlecht = text == "Zu müde!" || text == "Erschöpft!" || text == "Liegt am Boden!" || text == "Gepackt!";
            Zahl(Spieler, text, schlecht ? new Color(0.75f, 0.75f, 0.8f) : new Color(1f, 0.75f, 0.3f), 0.8f, 3.2f);
            if (!string.IsNullOrEmpty(quelle)) Zahl(Spieler, quelle, new Color(0.85f, 0.9f, 1f), 0.45f, 2.6f);
        }

        public bool Trifft(Vector3 welt)
        {
            var lokal = transform.InverseTransformPoint(welt); lokal.y = 0f;
            return lokal.magnitude <= KampfRegeln.k_ArenaRadius + 1.5f;
        }

        // Ausweichen in eine Richtung aus Sicht des Betrachters (Weltrichtung, etwa Kopf rechts).
        public bool SpielerWeicht(Vector3 weltRichtung)
        {
            var lokal = transform.InverseTransformDirection(weltRichtung); lokal.y = 0f;
            if (lokal.sqrMagnitude < 1e-6f) return SpielerWeicht();
            return Spieler.Ausweichen(lokal);
        }

        // Ohne Richtung: quer zum Gegner, zur Seite mit mehr Platz
        public bool SpielerWeicht() => Spieler.Ausweichen(KampfRegeln.AusweichSeite(Spieler.Pos, Gegner.Pos));

        void Update()
        {
            if (Spieler == null || Gegner == null) return;
            BalkenUndZahlen();
            if (!Laeuft || Pausiert) return;
            var dt = Time.deltaTime;

            if (m_Ziel.HasValue && Spieler.KannHandeln)
            {
                // Nahkampf: dem Gegner hinterherlaufen, er bewegt sich ja
                if (m_NachLauf != null) m_Ziel = Gegner.Pos + (Spieler.Pos - Gegner.Pos).normalized * Mathf.Min(1.6f, m_NachLauf.Reichweite - 0.8f);
                var weg = m_Ziel.Value - Spieler.Pos; weg.y = 0f;
                if (weg.magnitude < 0.35f || (m_NachLauf != null && Vector3.Distance(Spieler.Pos, Gegner.Pos) <= m_NachLauf.Reichweite - 0.4f))
                {
                    m_Ziel = null;
                    if (m_NachLauf != null) { var m = m_NachLauf; m_NachLauf = null; Versuche(Spieler, m); }
                }
                else if (Time.time > m_FreiAb && m_NachLauf != null) { m_Ziel = null; m_NachLauf = null; }
                else Spieler.Laufen(weg, dt);
            }
            else if (!m_Ziel.HasValue && Spieler.KannHandeln && Time.time >= m_FreiAb) SelbstStellen(dt);
            if (!m_Werfer.Contains(Spieler) && !Spieler.Gehalten && !Spieler.Liegt) Spieler.ZumGegnerDrehen(8f, dt);
            Gegnerzug(dt);

            if (!Spieler.Lebt || !Gegner.Lebt)
            {
                Laeuft = false;
                StopAllCoroutines();
                Spieler.Gehalten = false; Gegner.Gehalten = false;
                Sieger = Spieler.Lebt ? "Du hast gewonnen!" : $"{GegnerArt.Name} hat gewonnen!";
                if (GegnerTrainer != null) { if (Spieler.Lebt) GegnerTrainer.Niederlage(); else GegnerTrainer.Sieg(); }
                if (Stadion != null) Stadion.Jubeln(1f);
                Melden(Sieger);
                Debug.Log($"[Kampf] Ende: {Sieger} Leben {SpielerArt.Kurz} {Spieler.Leben}, {GegnerArt.Kurz} {Gegner.Leben}");
            }
        }

        // Ohne Befehl steht das Monster ruhig und schaut zum Gegner. Es läuft nur, wenn der Abstand
        // stark falsch ist, damit klar bleibt, dass Bewegung von deinem Befehl kommt.
        void SelbstStellen(float dt)
        {
            var abstand = Vector3.Distance(Spieler.Pos, Gegner.Pos);
            var zuGegner = (Gegner.Pos - Spieler.Pos).normalized;
            if (abstand > 8f) Spieler.Laufen(zuGegner, dt);
            else if (abstand < 2f && !Gegner.Liegt) Spieler.Laufen(-zuGegner, dt);
        }

        // ---------- Gegner ----------

        void Gegnerzug(float dt)
        {
            // Während des eigenen Angriffs bleibt die Richtung fest, sonst lässt sich nicht ausweichen
            if (!Gegner.KannHandeln || m_Werfer.Contains(Gegner)) return;
            Gegner.ZumGegnerDrehen(5f, dt);
            var a = GegnerArt.Angriffe;
            var abstand = Vector3.Distance(Gegner.Pos, Spieler.Pos);
            var zuSpieler = (Spieler.Pos - Gegner.Pos).normalized;
            var seitlich = Vector3.Cross(Vector3.up, zuSpieler) * Mathf.Sin(Time.time * 0.7f);
            var muede = Gegner.AusdauerAnteil < 0.35f;
            var nahkampf = a[1].Reichweite < 4f ? a[1].Reichweite : 2.6f;
            // Müde: auf Abstand gehen und verschnaufen. Liegt der Spieler: hin und zuschlagen.
            if (Spieler.Liegt || Spieler.Erschoepft) Gegner.Laufen(abstand > nahkampf - 0.5f ? zuSpieler : seitlich, dt);
            else if (muede) Gegner.Laufen(abstand < 6f ? -zuSpieler + seitlich * 0.5f : seitlich * 0.4f, dt);
            else if (abstand > 5.5f) Gegner.Laufen(zuSpieler + seitlich * 0.5f, dt);
            else if (abstand < 3f && Gegner.Leben > 40 && a[2].Art != AngriffArt.Wurf) Gegner.Laufen(-zuSpieler + seitlich, dt);
            else Gegner.Laufen(seitlich * 0.6f, dt);

            // Ausweichen, kurz bevor der Angriff des Spielers einschlägt (nicht immer, und nur mit Ausdauer)
            if (m_TrifftUm.TryGetValue(Spieler, out var trifft) && trifft > Time.time && trifft - Time.time < 0.3f && m_GegnerHatGeprueft < trifft)
            {
                m_GegnerHatGeprueft = trifft;
                if (!muede && Random.value < 0.3f) { Gegner.Ausweichen(KampfRegeln.AusweichSeite(Gegner.Pos, Spieler.Pos)); return; }
            }

            if (Time.time < m_GegnerDenktAb) return;
            m_GegnerDenktAb = Time.time + Random.Range(0.9f, 1.8f);
            bool Kann(Angriff m, float reserve = 15f) => Gegner.Bereit(m) && Gegner.Ausdauer - m.Kosten >= reserve;

            // Liegt oder keucht der Spieler: bestrafen
            if (Spieler.Liegt || Spieler.Erschoepft)
            {
                if (a[2].Art == AngriffArt.Wurf && abstand < a[2].Reichweite && Kann(a[2], 0f) && Random.value < 0.6f) { Versuche(Gegner, a[2]); return; }
                if (abstand < a[1].Reichweite && Kann(a[1], 0f)) { Versuche(Gegner, a[1]); return; }
            }
            if (muede && Random.value < 0.7f) return;
            if (a[2].Art == AngriffArt.Schutz && Kann(a[2]) && Gegner.Leben < 60 && Random.value < 0.35f) { Versuche(Gegner, a[2]); return; }
            if (Kann(a[3], 25f) && abstand < a[3].Reichweite && Random.value < 0.25f) { Versuche(Gegner, a[3]); return; }
            if (a[2].Art == AngriffArt.Wurf && abstand < a[2].Reichweite && Kann(a[2]) && Random.value < (Spieler.AusdauerAnteil < 0.4f ? 0.6f : 0.3f)) { Versuche(Gegner, a[2]); return; }
            if (abstand < a[1].Reichweite && Kann(a[1]) && Random.value < 0.7f) { Versuche(Gegner, a[1]); return; }
            if (abstand < a[0].Reichweite && Kann(a[0])) Versuche(Gegner, a[0]);
        }

        // ---------- Angriffe ----------

        bool Versuche(Kreatur a, Angriff m)
        {
            if (!Laeuft || Pausiert || !a.KannHandeln || !a.Bereit(m)) return false;
            if (!a.Bezahlen(m.Kosten)) return false;
            a.BereitAb[m] = Time.time + m.Abklingzeit;
            if (!a.IstSpieler && GegnerTrainer != null) GegnerTrainer.Befehl();
            Melden($"{a.Anzeigename} setzt {m.Name} ein!");
            Debug.Log($"[Kampf] {a.Anzeigename}: {m.Name}, Ausdauer {a.Ausdauer:F0}");
            if (m.Art == AngriffArt.Schutz)
            {
                a.PanzerBis = Time.time + 2.5f;
                a.BeschaeftigtBis = Time.time + 0.6f;
                return true;
            }
            a.BeschaeftigtBis = Time.time + m.Ansage + 0.25f;
            m_TrifftUm[a] = Time.time + m.Ansage;
            a.SendMessage("Attack", m.Ansage, SendMessageOptions.DontRequireReceiver);
            StartCoroutine(m.Art == AngriffArt.Wurf ? Wurf(a, m) : m.Art == AngriffArt.Donner ? Donner(a, m) : Ablauf(a, m));
            return true;
        }

        IEnumerator Ablauf(Kreatur a, Angriff m)
        {
            a.Ausholen(m.Ansage);
            var ansage = KampfFx.Ansage(a.transform, m);
            var laden = m.Art == AngriffArt.Strahl ? KampfFx.Aufladen(a.Maul, m.Typ, m.Ansage) : null;
            yield return new WaitForSeconds(m.Ansage);
            if (ansage != null) Destroy(ansage);
            if (laden != null) Destroy(laden);
            if (!a.Lebt || !Laeuft || a.Liegt || a.Gehalten) yield break;

            a.Vorstossen();
            var t = a.Gegner;
            if (m.Art == AngriffArt.Strahl)
            {
                if (m.Typ == Element.Feuer) { KampfFx.Flammenwurf(a.Maul, m.Reichweite); if (m == KampfRegeln.Glutsturm) KampfFx.Flammenwurf(a.Maul, m.Reichweite * 0.8f); }
                else if (m.Typ == Element.Wasser) { KampfFx.Wasserstrahl(a.Maul, m.Reichweite); if (m == KampfRegeln.Flutwelle) KampfFx.Wasserstrahl(a.Maul, m.Reichweite * 0.85f); }
                else if (m.Typ == Element.Elektro) KampfFx.Funkenstrahl(a.Maul, m.Reichweite);
                if (m.Staerke >= 30 && Stadion != null) Stadion.Jubeln(1f);
                yield return new WaitForSeconds(0.25f);
            }
            else
            {
                // Nahkampf. Blitzsprung schießt erst blitzschnell an den Gegner heran.
                if (m.Reichweite >= 4f)
                {
                    var von = a.Pos;
                    var ziel = t.Pos + (a.Pos - t.Pos).normalized * 1.3f;
                    if (Vector3.Distance(von, t.Pos) > 1.5f && Vector3.Angle(a.Blick, t.Pos - von) < m.KegelGrad)
                    {
                        for (var z = 0f; z < 0.15f; z += Time.deltaTime)
                        {
                            a.transform.localPosition = Vector3.Lerp(von, ziel, z / 0.15f);
                            yield return null;
                        }
                        a.transform.localPosition = ziel;
                        KampfFx.Funkenspur(transform.TransformPoint(von + Vector3.up * 0.8f), transform.TransformPoint(ziel + Vector3.up * 0.8f));
                    }
                }
                if (m.Typ == Element.Normal) KampfFx.Krallen(a.transform);
                else KampfFx.Einschlag(a.Maul.position, a.transform.position, m.Typ, false);
                a.transform.localPosition += a.Blick * 0.6f;
                yield return new WaitForSeconds(0.05f);
            }
            var reichweite = m.Art == AngriffArt.Nah ? Mathf.Min(m.Reichweite, 2.8f) : m.Reichweite;
            if (!KampfRegeln.InReichweite(a.Pos, a.Blick, t.Pos, reichweite, m.KegelGrad)) { Zahl(t, "Daneben!", Color.white); KampfFx.Staub(t.transform.position, 1f); yield break; }
            Treffen(a, t, m);
        }

        // Donnerkeil: markiert die Stelle des Gegners, nach der Ansage fährt dort ein Blitz herab.
        // Wer rechtzeitig wegläuft oder ausweicht, bleibt heil.
        IEnumerator Donner(Kreatur a, Angriff m)
        {
            a.Ausholen(m.Ansage);
            var stelle = a.Gegner.Pos;
            var marke = KampfFx.DonnerMarke(transform, stelle);
            var laden = KampfFx.Aufladen(a.Maul, m.Typ, m.Ansage);
            yield return new WaitForSeconds(m.Ansage);
            if (marke != null) Destroy(marke);
            if (laden != null) Destroy(laden);
            if (!a.Lebt || !Laeuft || a.Liegt || a.Gehalten) yield break;
            a.Vorstossen();
            KampfFx.Donnerkeil(transform.TransformPoint(stelle));
            if (Stadion != null) Stadion.Jubeln(1f);
            var t = a.Gegner;
            var weg = t.Pos - stelle; weg.y = 0f;
            if (weg.magnitude > 1.5f) { Zahl(t, "Daneben!", Color.white); yield break; }
            Treffen(a, t, m);
        }

        // Packen und Werfen: kurz greifen (das Ziel kann noch ausweichen), hochheben, einmal herumdrehen
        // und in hohem Bogen wegschleudern. Das Ziel landet hart und bleibt kurz liegen.
        IEnumerator Wurf(Kreatur a, Angriff m)
        {
            a.Ausholen(m.Ansage);
            a.BeschaeftigtBis = Time.time + m.Ansage + 0.3f;
            yield return new WaitForSeconds(m.Ansage);
            if (!a.Lebt || !Laeuft || a.Liegt) yield break;
            var t = a.Gegner;
            a.Vorstossen();
            if (!KampfRegeln.InReichweite(a.Pos, a.Blick, t.Pos, m.Reichweite, m.KegelGrad) || t.Gehalten) { Zahl(t, "Daneben!", Color.white); yield break; }
            if (t.Weicht) { Zahl(t, "AUSGEWICHEN!", new Color(0.6f, 1f, 0.75f), 1.3f, 3.6f); yield break; }

            // Gepackt
            m_Werfer.Add(a);
            t.Gehalten = true;
            t.LiegtBis = 0f;
            a.BeschaeftigtBis = Time.time + 2f;
            t.BeschaeftigtBis = Time.time + 2f;
            t.SendMessage("Hit", SendMessageOptions.DontRequireReceiver);
            KampfFx.Packen(t.transform.position + Vector3.up * (0.8f * KampfFx.S));
            Zahl(t, "GEPACKT!", new Color(1f, 0.85f, 0.4f), 1.2f, 3.6f);
            if (Stadion != null) Stadion.Jubeln(0.8f);
            if (GegnerTrainer != null) { if (t == Gegner) GegnerTrainer.Getroffen(); else GegnerTrainer.Freuen(); }
            Debug.Log($"[Kampf] {a.Anzeigename} packt {t.Anzeigename}");

            var richtung = a.Blick; richtung.y = 0f; richtung.Normalize();
            var ruhe = a.transform.localRotation;
            var hoehe = a.Art.Groesse * 0.95f;
            var start = t.Pos;
            // hochheben, 0,3 s
            for (var z = 0f; z < 0.3f; z += Time.deltaTime)
            {
                var e = Mathf.SmoothStep(0f, 1f, z / 0.3f);
                t.transform.localPosition = Vector3.Lerp(start, a.Pos + richtung * 0.4f + Vector3.up * hoehe, e);
                t.transform.localRotation = Quaternion.LookRotation(-richtung) * Quaternion.Euler(0f, 0f, 90f * e);
                yield return null;
            }
            // einmal herumdrehen, 0,55 s, das Ziel über dem Kopf
            for (var z = 0f; z < 0.55f; z += Time.deltaTime)
            {
                var w = Mathf.SmoothStep(0f, 360f, z / 0.55f);
                var dreh = Quaternion.AngleAxis(w, Vector3.up);
                a.transform.localRotation = dreh * ruhe;
                t.transform.localPosition = a.Pos + dreh * richtung * 0.4f + Vector3.up * hoehe;
                t.transform.localRotation = dreh * Quaternion.LookRotation(-richtung) * Quaternion.Euler(0f, 0f, 90f);
                yield return null;
            }
            a.transform.localRotation = ruhe;
            a.Vorstossen();
            // werfen: hoher Bogen, 0,55 s
            var ab = a.Pos + richtung * 0.4f + Vector3.up * hoehe;
            var lande = KampfRegeln.Landepunkt(a.Pos, richtung, 5.5f);
            KampfKlang.Spiele("Ausweichen", t.transform.position, 0.9f);
            for (var z = 0f; z < 0.55f; z += Time.deltaTime)
            {
                var e = z / 0.55f;
                var p = Vector3.Lerp(ab, lande, e);
                p.y = Mathf.Lerp(ab.y, 0f, e) + Mathf.Sin(e * Mathf.PI) * 2.4f;
                t.transform.localPosition = p;
                t.transform.localRotation = Quaternion.LookRotation(-richtung) * Quaternion.Euler(-540f * e, 0f, 90f * (1f - e));
                yield return null;
            }
            t.transform.localPosition = lande;
            t.transform.localRotation = Quaternion.LookRotation(-richtung);
            t.Gehalten = false;
            m_Werfer.Remove(a);
            a.BeschaeftigtBis = Time.time + 0.3f;
            KampfFx.Landung(t.transform.position);
            Treffen(a, t, m);
        }

        // Rechnet einen Treffer ab: Schaden, Ausdauerverlust, Umwerfen, Effekte, Anzeige.
        void Treffen(Kreatur a, Kreatur t, Angriff m)
        {
            if (!t.Lebt) return;
            if (t.Weicht && m.Art != AngriffArt.Wurf) { Zahl(t, "AUSGEWICHEN!", new Color(0.6f, 1f, 0.75f), 1.3f, 3.6f); if (Stadion != null) Stadion.Jubeln(0.9f); Debug.Log($"[Kampf] {t.Anzeigename} ausgewichen"); return; }

            var wirkung = KampfRegeln.Wirkung(m.Typ, t.Typ);
            var voll = Random.value < 0.1f;
            var schaden = KampfRegeln.Schaden(m.Staerke, wirkung, m.Typ == a.Typ, Time.time < t.PanzerBis, voll, Random.Range(0.9f, 1.1f));
            if (t.Liegt) schaden = Mathf.RoundToInt(schaden * 1.2f);   // wer liegt, kann sich nicht schützen
            t.Treffer(schaden);
            // Treffer kosten auch Ausdauer, wie Körpertreffer im Kampfsport
            t.Ausdauer = Mathf.Max(0f, t.Ausdauer - schaden * 0.6f);
            var stark = voll || wirkung > 1f || m.Staerke >= 30 || m.Art == AngriffArt.Wurf;
            if (m.Art != AngriffArt.Wurf) KampfFx.Einschlag(t.transform.position + Vector3.up * (1.0f * KampfFx.S), t.transform.position, m.Typ, stark);
            foreach (var k in new[] { a, t })
            {
                var anim = k.GetComponent<ModellAnim>();
                if (anim != null) anim.Einfrieren(stark ? 0.14f : 0.08f);
            }
            if (Stadion != null) Stadion.Jubeln(stark ? 1f : 0.6f);
            if (GegnerTrainer != null) { if (t == Gegner) GegnerTrainer.Getroffen(); else GegnerTrainer.Freuen(); }
            var farbe = wirkung > 1f ? new Color(1f, 0.9f, 0.2f) : wirkung < 1f ? new Color(0.75f, 0.75f, 0.75f) : Color.white;
            Zahl(t, "-" + schaden, farbe, stark ? 1.4f : 1f);

            var um = t.Lebt && !t.Liegt && Time.time >= t.PanzerBis && KampfRegeln.Umwerfen(m.Wucht, t.AusdauerAnteil, Random.value);
            if (um)
            {
                t.Umfallen(m.Art == AngriffArt.Wurf ? 1.7f : 1.3f);
                Zahl(t, m.Art == AngriffArt.Wurf ? "WURF!" : "NIEDERGESCHLAGEN!", new Color(1f, 0.55f, 0.25f), 1.4f, 4.4f);
                Melden($"{t.Anzeigename} geht zu Boden!");
                if (Stadion != null) Stadion.Jubeln(1f);
            }
            else if (voll) Zahl(t, "VOLLTREFFER!", new Color(1f, 0.45f, 0.2f), 1.5f, 4.4f);
            else if (wirkung > 1f) Zahl(t, "SEHR EFFEKTIV!", new Color(1f, 0.9f, 0.2f), 1.4f, 4.4f);
            if (!um && wirkung > 1f) Melden("Das ist sehr effektiv!");
            else if (!um && wirkung < 1f) Melden("Das ist nicht sehr effektiv ...");
            Debug.Log($"[Kampf] {t.Anzeigename} trifft es mit {schaden}, Leben {t.Leben}, Ausdauer {t.Ausdauer:F0}{(um ? ", liegt" : "")}");
        }

        void Zahl(Kreatur k, string text, Color farbe, float groesse = 1f, float hoehe = 3f)
        {
            var go = new GameObject("Zahl");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = k.Pos + Vector3.up * hoehe;
            var tmp = go.AddComponent<TextMeshPro>();
            var assets = M3Assets.Instance;
            if (assets != null && assets.Medium != null) tmp.font = assets.Medium;
            tmp.text = text;
            tmp.fontSize = 7.5f * groesse;
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = new Color32(20, 10, 30, 255);
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.color = farbe;
            m_Zahlen.Add((go.transform, tmp, Time.time, farbe));
        }

        // Balken und Zahlen zeigen zum Betrachter; Zahlen steigen auf und verblassen.
        void BalkenUndZahlen()
        {
            var blick = Kopf != null ? Kopf.rotation : Quaternion.identity;
            foreach (var (k, (balken, fuellung, r, ausdauer, ar)) in m_Balken)
            {
                balken.rotation = blick;
                var anteil = Mathf.Clamp01((float)k.Leben / k.MaxLeben);
                fuellung.localScale = new Vector3(Mathf.Max(0.001f, anteil), 1f, 1f);
                KampfFx.Faerben(r, anteil > 0.5f ? new Color(0.3f, 0.85f, 0.35f) : anteil > 0.2f ? new Color(0.95f, 0.8f, 0.2f) : new Color(0.9f, 0.25f, 0.2f));
                var aus = k.AusdauerAnteil;
                ausdauer.localScale = new Vector3(Mathf.Max(0.001f, aus), 1f, 1f);
                // erschöpft blinkt der Ausdauerbalken grau
                var blinkt = k.Erschoepft && Mathf.Repeat(Time.time * 4f, 1f) < 0.5f;
                KampfFx.Faerben(ar, blinkt ? new Color(0.5f, 0.5f, 0.5f) : aus > 0.35f ? new Color(0.35f, 0.9f, 1f) : new Color(1f, 0.75f, 0.2f));
            }
            for (var i = m_Zahlen.Count - 1; i >= 0; i--)
            {
                var (t, text, geboren, farbe) = m_Zahlen[i];
                var alter = Time.time - geboren;
                if (alter > 1.2f || t == null) { if (t != null) Destroy(t.gameObject); m_Zahlen.RemoveAt(i); continue; }
                t.localPosition += Vector3.up * Time.deltaTime;
                t.rotation = blick;
                var pop = alter < 0.15f ? Mathf.Lerp(1.8f, 1f, alter / 0.15f) : 1f;
                t.localScale = Vector3.one * pop;
                farbe.a = 1f - alter / 1.2f;
                text.color = farbe;
            }
        }
    }

    // Räumt ein Objekt nach ein paar Sekunden weg (kurzlebige Umgebungseffekte)
    public class Selbstzerstoeren : MonoBehaviour
    {
        public float Dauer = 1.5f;
        void Start() => Destroy(gameObject, Dauer);
    }
}
