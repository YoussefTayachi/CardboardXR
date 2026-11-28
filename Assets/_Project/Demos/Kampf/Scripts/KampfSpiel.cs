using System.Collections;
using System.Collections.Generic;
using CardboardXR.UI;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Der Kampf selbst, auf der verankerten Arena: baut die beiden Figuren, steuert die Schildkröte,
    // rechnet Angriffe ab und zeigt Lebensbalken und Schadenszahlen über den Köpfen. Die Arena ist
    // um KampfRegeln.k_Massstab verkleinert, alles darunter rechnet in Arena-Einheiten.
    public class KampfSpiel : MonoBehaviour
    {
        public Kreatur Spieler, Gegner;
        public bool Laeuft { get; private set; }
        public bool Pausiert;
        public string Sieger { get; private set; }
        public Transform Kopf;            // die Kamera, für Balken und Zahlen, die zum Betrachter zeigen
        public event System.Action<string> Meldung;
        public Trainer GegnerTrainer { get; private set; }
        public Stadion Stadion { get; private set; }
        public bool ArenaModus { get; private set; }

        Vector3? m_Ziel;
        float m_GegnerDenktAb;
        float m_FreiAb;            // bis dahin bleibt die Echse, wo sie hingeschickt wurde
        readonly List<(Transform t, TMP_Text text, float geboren, Color farbe)> m_Zahlen = new();
        readonly Dictionary<Kreatur, (Transform balken, Transform fuellung, Renderer fuellRenderer)> m_Balken = new();

        // Baut den Kampf unter dem Anker. massstab: Meter pro Arena-Einheit (Zimmer 0,2, Stadion größer).
        // arenaModus: Stadion mit Publikum drumherum statt des eigenen Zimmers.
        public static KampfSpiel Bauen(Transform anker, GameObject echse, Material echseMat, GameObject schildkroete, Material schildMat, Transform kopf,
            float massstab, bool arenaModus)
        {
            KampfFx.S = massstab;
            ZurKamera.Kopf = kopf;
            var go = new GameObject("Arena");
            go.transform.SetParent(anker, false);
            go.transform.localScale = Vector3.one * massstab;
            var spiel = go.AddComponent<KampfSpiel>();
            spiel.Kopf = kopf;
            spiel.ArenaModus = arenaModus;
            if (arenaModus) spiel.Stadion = Stadion.Bauen(go.transform);
            else spiel.Randmarke();
            // Gegnerischer Trainer am Feldrand hinter der Schildkröte, 1,75 m groß (3,2 Einheiten im Stadion-Maß)
            spiel.GegnerTrainer = Trainer.Bauen(go.transform, new Vector3(0f, 0f, -7.6f), 1.78f);
            spiel.Spieler = spiel.Figur("Feuer-Echse", echse, echseMat, 1.9f, Element.Feuer, true, new Vector3(0f, 0.12f, 0.34f), 5f);
            spiel.Gegner = spiel.Figur("Wasser-Schildkröte", schildkroete, schildMat, 1.8f, Element.Wasser, false, new Vector3(0f, 0.04f, 0.26f), 3.6f);
            spiel.Spieler.Gegner = spiel.Gegner;
            spiel.Gegner.Gegner = spiel.Spieler;
            spiel.Neustart();
            return spiel;
        }

        // Ein dünner Kreis am Boden zeigt, wie weit die Arena reicht.
        void Randmarke()
        {
            const int teile = 48;
            for (var i = 0; i < teile; i++)
            {
                var a = i * Mathf.PI * 2f / teile;
                var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (KampfRegeln.k_ArenaRadius + 0.6f);
                var s = KampfFx.Flaechenteil(PrimitiveType.Cube, transform, p + Vector3.up * 0.02f, new Vector3(0.5f, 0.03f, 0.12f), new Color(1f, 1f, 1f, 0.35f));
                s.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
            }
        }

        Kreatur Figur(string name, GameObject prefab, Material mat, float groesse, Element typ, bool spieler, Vector3 maulVersatz, float tempo)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            var modell = Instantiate(prefab, root.transform);
            modell.name = "Modell";
            modell.transform.localPosition = Vector3.zero;
            modell.transform.localRotation = Quaternion.identity;
            modell.transform.localScale = Vector3.one * groesse;
            foreach (var r in modell.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }
            var weltmass = groesse * KampfFx.S;

            var kopf = Suchen(modell.transform, "Kopf");
            var maul = new GameObject("Maul").transform;
            maul.SetParent(root.transform, false);
            var fm = maul.gameObject.AddComponent<Folgen>();
            fm.Knochen = kopf; fm.Koerper = root.transform; fm.Versatz = maulVersatz * weltmass;

            if (typ == Element.Feuer)
            {
                var t7 = Suchen(modell.transform, "Schwanz7");
                var t6 = Suchen(modell.transform, "Schwanz6");
                if (t7 != null && t6 != null)
                {
                    var spitze = new GameObject("Schwanzflamme").transform;
                    spitze.SetParent(root.transform, false);
                    var fs = spitze.gameObject.AddComponent<Folgen>();
                    fs.Knochen = t7; fs.Koerper = root.transform; fs.Aufrecht = true;
                    fs.Versatz = Quaternion.Inverse(root.transform.rotation) * (t7.position - t6.position).normalized * 0.28f * weltmass;
                    KampfFx.Schwanzflamme(spitze);
                }
            }

            root.AddComponent<ModellAnim>();
            var k = root.AddComponent<Kreatur>();
            k.Anzeigename = name; k.Typ = typ; k.Maul = maul; k.IstSpieler = spieler; k.Tempo = tempo;
            Lebensbalken(k, groesse * 1.45f);
            return k;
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
            KampfFx.Flaechenteil(PrimitiveType.Quad, balken, Vector3.zero, new Vector3(1.7f, 0.22f, 1f), new Color(0.1f, 0.1f, 0.1f, 0.8f));
            var fuellung = new GameObject("Fuellung").transform;
            fuellung.SetParent(balken, false);
            fuellung.localPosition = new Vector3(-0.8f, 0f, -0.01f);
            var f = KampfFx.Flaechenteil(PrimitiveType.Quad, fuellung, new Vector3(0.8f, 0f, 0f), new Vector3(1.6f, 0.14f, 1f), Color.green);
            m_Balken[k] = (balken, fuellung, f.GetComponent<Renderer>());
        }

        public void Neustart()
        {
            Spieler.Zuruecksetzen(new Vector3(0f, 0f, 4f), 180f);   // nah beim Betrachter, Blick in die Arena
            Gegner.Zuruecksetzen(new Vector3(0f, 0f, -4f), 0f);
            m_Ziel = null;
            Sieger = null;
            Laeuft = true;
            m_GegnerDenktAb = Time.time + 1.5f;
            if (GegnerTrainer != null) GegnerTrainer.Neustart();
            if (Stadion != null) Stadion.Jubeln(0.8f);
            Melden("Der Kampf beginnt. Wasser ist stark gegen Feuer, weich dem Strahl aus!");
            Debug.Log("[Kampf] Neue Runde");
        }

        void Melden(string text) => Meldung?.Invoke(text);

        // Der Spieler läuft zu einem Punkt (in Weltkoordinaten, etwa wo der Blick den Boden trifft).
        public void LaufeZu(Vector3 welt)
        {
            if (!Laeuft) return;
            var lokal = transform.InverseTransformPoint(welt);
            m_Ziel = KampfRegeln.InArena(lokal, KampfRegeln.k_ArenaRadius);
        }

        // Ein Befehl des Spielers (Stimme, Kopf oder Hand). blickPunkt: wo der Blick den Boden trifft,
        // rechts: rechts aus Sicht des Spielers (Weltrichtung). Gibt den Text für die Anzeige zurück.
        public string Befehlen(Befehl b, Vector3? blickPunkt, Vector3 rechts)
        {
            if (!Laeuft || Pausiert || Spieler == null) return null;
            var abstand = Vector3.Distance(Spieler.Pos, Gegner.Pos);
            switch (b)
            {
                case Befehl.Feuer: return Versuche(Spieler, KampfRegeln.Flammenwurf) ? "Flammenwurf!" : null;
                case Befehl.Spezial: return Versuche(Spieler, KampfRegeln.Glutsturm) ? "GLUTSTURM!" : null;
                case Befehl.Kratzer:
                    // Zu weit weg: erst hinlaufen, dann kratzen
                    if (abstand > KampfRegeln.Kratzer.Reichweite - 0.3f) { m_KratzenNachLauf = true; m_Ziel = Gegner.Pos + (Spieler.Pos - Gegner.Pos).normalized * 1.6f; m_FreiAb = Time.time + 3f; return "Kratzer!"; }
                    return Versuche(Spieler, KampfRegeln.Kratzer) ? "Kratzer!" : null;
                case Befehl.Angriff:
                    return Befehlen(abstand <= KampfRegeln.Kratzer.Reichweite ? Befehl.Kratzer : Befehl.Feuer, blickPunkt, rechts);
                case Befehl.Ausweichen: return SpielerWeicht() ? "Ausweichen!" : null;
                case Befehl.Links: return SpielerWeicht(-rechts) ? "Links!" : null;
                case Befehl.Rechts: return SpielerWeicht(rechts) ? "Rechts!" : null;
                case Befehl.Dahin:
                    if (!blickPunkt.HasValue || !Trifft(blickPunkt.Value)) return null;
                    LaufeZu(blickPunkt.Value); m_FreiAb = Time.time + 2.5f; return "Dahin!";
                case Befehl.Ran:
                    m_Ziel = Gegner.Pos + (Spieler.Pos - Gegner.Pos).normalized * 1.8f; m_FreiAb = Time.time + 2.5f; return "Ran!";
                case Befehl.Zurueck:
                    m_Ziel = KampfRegeln.InArena(Spieler.Pos + (Spieler.Pos - Gegner.Pos).normalized * 3f, KampfRegeln.k_ArenaRadius - 0.5f); m_FreiAb = Time.time + 2.5f; return "Zurück!";
            }
            return null;
        }

        bool m_KratzenNachLauf;

        // Große Ansage über der eigenen Figur, wenn ein Befehl ankommt (wie ein Trainer-Ruf im Anime)
        public void Ruf(string text) => Zahl(Spieler, text, new Color(1f, 0.75f, 0.3f), 0.8f, 3.2f);

        public bool Trifft(Vector3 welt)
        {
            var lokal = transform.InverseTransformPoint(welt); lokal.y = 0f;
            return lokal.magnitude <= KampfRegeln.k_ArenaRadius + 1.5f;
        }

        public void Angreifen(Angriff a) => Versuche(Spieler, a);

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
                var weg = m_Ziel.Value - Spieler.Pos; weg.y = 0f;
                if (weg.magnitude < 0.3f)
                {
                    m_Ziel = null;
                    if (m_KratzenNachLauf) { m_KratzenNachLauf = false; Versuche(Spieler, KampfRegeln.Kratzer); }
                }
                else Spieler.Laufen(weg, dt);
            }
            else if (!m_Ziel.HasValue && Spieler.KannHandeln && Time.time >= m_FreiAb) SelbstStellen(dt);
            Spieler.ZumGegnerDrehen(8f, dt);
            Gegnerzug(dt);

            if (!Spieler.Lebt || !Gegner.Lebt)
            {
                Laeuft = false;
                Sieger = Spieler.Lebt ? "Du hast gewonnen!" : "Die Wasser-Schildkröte hat gewonnen!";
                if (GegnerTrainer != null) { if (Spieler.Lebt) GegnerTrainer.Niederlage(); else GegnerTrainer.Sieg(); }
                if (Stadion != null) Stadion.Jubeln(1f);
                Melden(Sieger);
                Debug.Log($"[Kampf] Ende: {Sieger} Leben Echse {Spieler.Leben}, Schildkröte {Gegner.Leben}");
            }
        }

        // Ohne Befehl hält die Echse von selbst einen guten Abstand und tänzelt seitlich, wie ein
        // Kämpfer, der auf den nächsten Befehl wartet. Angreifen tut sie nie von selbst.
        void SelbstStellen(float dt)
        {
            var abstand = Vector3.Distance(Spieler.Pos, Gegner.Pos);
            var zuGegner = (Gegner.Pos - Spieler.Pos).normalized;
            var seitlich = Vector3.Cross(Vector3.up, zuGegner) * Mathf.Sin(Time.time * 0.9f + 1.3f);
            if (abstand > 6.5f) Spieler.Laufen(zuGegner + seitlich * 0.3f, dt);
            else if (abstand < 3.2f) Spieler.Laufen(-zuGegner + seitlich * 0.5f, dt);
            else if (Mathf.Abs(Mathf.Sin(Time.time * 0.45f)) > 0.55f) Spieler.Laufen(seitlich * 0.45f, dt);
        }

        void Gegnerzug(float dt)
        {
            // Während des eigenen Angriffs bleibt die Richtung fest, sonst lässt sich nicht ausweichen
            if (!Gegner.KannHandeln) return;
            Gegner.ZumGegnerDrehen(5f, dt);
            var abstand = Vector3.Distance(Gegner.Pos, Spieler.Pos);
            var zuSpieler = (Spieler.Pos - Gegner.Pos).normalized;
            var seitlich = Vector3.Cross(Vector3.up, zuSpieler) * Mathf.Sin(Time.time * 0.7f);
            if (abstand > 5.5f) Gegner.Laufen(zuSpieler + seitlich * 0.5f, dt);
            else if (abstand < 3f && Gegner.Leben > 40) Gegner.Laufen(-zuSpieler + seitlich, dt);
            else Gegner.Laufen(seitlich * 0.6f, dt);

            if (Time.time < m_GegnerDenktAb) return;
            m_GegnerDenktAb = Time.time + Random.Range(0.9f, 1.8f);
            if (Gegner.Bereit(KampfRegeln.Panzerschutz) && Gegner.Leben < 60 && Random.value < 0.35f)
            {
                Gegner.BereitAb[KampfRegeln.Panzerschutz] = Time.time + KampfRegeln.Panzerschutz.Abklingzeit;
                Gegner.PanzerBis = Time.time + 2.5f;
                Gegner.BeschaeftigtBis = Time.time + 0.6f;
                Melden("Die Schildkröte zieht sich in den Panzer zurück!");
                if (GegnerTrainer != null) GegnerTrainer.Befehl();
                return;
            }
            if (abstand < KampfRegeln.Panzerstoss.Reichweite && Gegner.Bereit(KampfRegeln.Panzerstoss) && Random.value < 0.7f) { Versuche(Gegner, KampfRegeln.Panzerstoss); return; }
            if (abstand < KampfRegeln.Wasserstrahl.Reichweite && Gegner.Bereit(KampfRegeln.Wasserstrahl)) Versuche(Gegner, KampfRegeln.Wasserstrahl);
        }

        bool Versuche(Kreatur a, Angriff m)
        {
            if (!Laeuft || Pausiert || !a.KannHandeln || !a.Bereit(m)) return false;
            a.BereitAb[m] = Time.time + m.Abklingzeit;
            a.BeschaeftigtBis = Time.time + m.Ansage + 0.25f;
            a.SendMessage("Attack", m.Ansage, SendMessageOptions.DontRequireReceiver);
            if (!a.IstSpieler && GegnerTrainer != null) GegnerTrainer.Befehl();
            Melden($"{a.Anzeigename} setzt {m.Name} ein!");
            Debug.Log($"[Kampf] {a.Anzeigename}: {m.Name}");
            StartCoroutine(Ablauf(a, m));
            return true;
        }

        IEnumerator Ablauf(Kreatur a, Angriff m)
        {
            a.Ausholen(m.Ansage);
            var ansage = KampfFx.Ansage(a.transform, m);
            var laden = KampfFx.Aufladen(a.Maul, m.Typ, m.Ansage);
            yield return new WaitForSeconds(m.Ansage);
            if (ansage != null) Destroy(ansage);
            if (laden != null) Destroy(laden);
            if (!a.Lebt || !Laeuft) yield break;

            a.Vorstossen();
            if (m == KampfRegeln.Glutsturm) { KampfFx.Flammenwurf(a.Maul, m.Reichweite); KampfFx.Flammenwurf(a.Maul, m.Reichweite * 0.8f); if (Stadion != null) Stadion.Jubeln(1f); }
            else if (m.Typ == Element.Feuer) KampfFx.Flammenwurf(a.Maul, m.Reichweite);
            else if (m.Typ == Element.Wasser) KampfFx.Wasserstrahl(a.Maul, m.Reichweite);
            else { KampfFx.Krallen(a.transform); a.transform.localPosition += a.Blick * 0.6f; }

            yield return new WaitForSeconds(m.Typ == Element.Normal ? 0.05f : 0.25f);
            var t = a.Gegner;
            if (!KampfRegeln.InReichweite(a.Pos, a.Blick, t.Pos, m.Reichweite, m.KegelGrad)) { Zahl(t, "Daneben!", Color.white); KampfFx.Staub(t.transform.position, 1f); yield break; }
            if (t.Weicht) { Zahl(t, "AUSGEWICHEN!", new Color(0.6f, 1f, 0.75f), 1.3f, 3.6f); if (Stadion != null) Stadion.Jubeln(0.9f); Debug.Log($"[Kampf] {t.Anzeigename} ausgewichen"); yield break; }

            var wirkung = KampfRegeln.Wirkung(m.Typ, t.Typ);
            var voll = Random.value < 0.1f;
            var schaden = KampfRegeln.Schaden(m.Staerke, wirkung, m.Typ == a.Typ, Time.time < t.PanzerBis, voll, Random.Range(0.9f, 1.1f));
            t.Treffer(schaden);
            // Einschlag mit Blitz, Funken und Ring; beide Figuren frieren kurz ein (Hit-Stop)
            var stark = voll || wirkung > 1f || m == KampfRegeln.Glutsturm;
            KampfFx.Einschlag(t.transform.position + Vector3.up * (1.0f * KampfFx.S), t.transform.position, m.Typ, stark);
            foreach (var k in new[] { a, t })
            {
                var anim = k.GetComponent<ModellAnim>();
                if (anim != null) anim.Einfrieren(stark ? 0.14f : 0.08f);
            }
            if (Stadion != null) Stadion.Jubeln(stark ? 1f : 0.6f);
            if (GegnerTrainer != null) { if (t == Gegner) GegnerTrainer.Getroffen(); else GegnerTrainer.Freuen(); }
            var farbe = wirkung > 1f ? new Color(1f, 0.9f, 0.2f) : wirkung < 1f ? new Color(0.75f, 0.75f, 0.75f) : Color.white;
            Zahl(t, "-" + schaden, farbe, stark ? 1.4f : 1f);
            if (voll) Zahl(t, "VOLLTREFFER!", new Color(1f, 0.45f, 0.2f), 1.5f, 4.4f);
            else if (wirkung > 1f) Zahl(t, "SEHR EFFEKTIV!", new Color(1f, 0.9f, 0.2f), 1.4f, 4.4f);
            if (wirkung > 1f) Melden("Das ist sehr effektiv!");
            else if (wirkung < 1f) Melden("Das ist nicht sehr effektiv ...");
            Debug.Log($"[Kampf] {t.Anzeigename} trifft es mit {schaden}, Leben {t.Leben}");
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
            foreach (var (k, (balken, fuellung, r)) in m_Balken)
            {
                balken.rotation = blick;
                var anteil = Mathf.Clamp01((float)k.Leben / k.MaxLeben);
                fuellung.localScale = new Vector3(Mathf.Max(0.001f, anteil), 1f, 1f);
                KampfFx.Faerben(r, anteil > 0.5f ? new Color(0.3f, 0.85f, 0.35f) : anteil > 0.2f ? new Color(0.95f, 0.8f, 0.2f) : new Color(0.9f, 0.25f, 0.2f));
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
}
