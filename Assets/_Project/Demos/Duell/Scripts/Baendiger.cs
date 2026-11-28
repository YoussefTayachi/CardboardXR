using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Der Gegner: ein menschlicher Feuer- und Erdbändiger (Figur und Bewegungen von Quaternius, CC0, mit
    // eigenem Kampfanzug und Anime-Shader). Er steht in Kampfhaltung, schaut immer zum Spieler, holt
    // mit Bewegungen aus der Animationsbibliothek aus (Zauber, Schlag, Stampfen, Wand), rollt beim
    // Ausweichen zur Seite und fällt, wenn er verliert. Seine Hände glühen, solange er Feuer hält.
    public class Baendiger : MonoBehaviour
    {
        public static GameObject Vorlage;            // die Figur aus Modelle/Baendiger.fbx
        public static Material Haut, Haare, Augen, Oberteil, Hose, Guertel;

        Animation m_Anim;
        Transform m_Modell, m_HandL, m_HandR, m_Kopf, m_Brust;
        readonly List<Renderer> m_Renderer = new();
        MaterialPropertyBlock m_Block;
        Light m_HandLicht;
        Transform m_Balken;
        Renderer m_BalkenRenderer;
        float m_Blitz, m_AktionBis, m_RolleBis, m_KontrolleBis, m_KontrolleAb;
        Kontrolle m_Kontrolle;
        Vector3 m_Geschw, m_Ziel, m_RolleRichtung;
        bool m_Haelt;

        public Transform Ziel { get; set; }          // wohin er schaut (Kopf des Spielers)
        public float? FesteGier { get; set; }        // im Netz: Blickrichtung des echten Spielers
        public Element Element { get; private set; }
        public float MaxTempo = 1.4f, Glaettung = 0.45f;   // im Netz schneller und direkter
        public bool Besiegt { get; private set; }
        public Vector3 Kernpunkt => m_Brust != null ? m_Brust.position : transform.position + Vector3.up * 1.3f;
        public Vector3 Faustpunkt(bool rechts)
        {
            var h = rechts ? m_HandR : m_HandL;
            return h != null ? h.position + (h.position - Kernpunkt).normalized * 0.06f : Kernpunkt + transform.right * (rechts ? 0.4f : -0.4f);
        }

        public Transform Hand(bool rechts) => rechts ? m_HandR : m_HandL;
        public Transform KopfPunkt => m_Kopf != null ? m_Kopf : transform;
        public bool Kontrolliert => Time.time < m_KontrolleBis;

        public static Baendiger Bauen(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Baendiger");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var b = go.AddComponent<Baendiger>();
            b.m_Ziel = pos;
            b.Aufbauen();
            return b;
        }

        void Aufbauen()
        {
            m_Block = new MaterialPropertyBlock();
            if (Vorlage == null) { Debug.LogWarning("[Duell] Bändiger-Figur fehlt"); return; }
            m_Modell = Instantiate(Vorlage, transform, false).transform;
            m_Modell.name = "Figur";
            m_Modell.localPosition = Vector3.zero;
            m_Anim = m_Modell.GetComponentInChildren<Animation>();
            m_HandL = Suche(m_Modell, "hand_l"); m_HandR = Suche(m_Modell, "hand_r");
            m_Kopf = Suche(m_Modell, "Head"); m_Brust = Suche(m_Modell, "spine_03");

            foreach (var r in m_Modell.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.updateWhenOffscreen = true;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var n = r.gameObject.name;
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                {
                    var alt = mats[i] != null ? mats[i].name : "";
                    mats[i] = n.Contains("Oberteil") ? Oberteil : n.Contains("Hose") ? Hose : n.Contains("Guertel") ? Guertel
                        : n.Contains("Haare") ? Haare : n.StartsWith("SuperHero") ? Haut
                        : alt.Contains("Eye") || (n.Contains("Eyes") && i == 0) ? Augen : Haare;
                }
                r.sharedMaterials = mats;
                m_Renderer.Add(r);
            }

            // Blickrichtung prüfen: die Augen müssen vor dem Kopf liegen, sonst um 180 Grad drehen.
            var augen = m_Modell.Find("Eyes");
            if (augen != null && m_Kopf != null)
            {
                var r = augen.GetComponent<Renderer>();
                var vorn = transform.InverseTransformPoint(r.bounds.center).z - transform.InverseTransformPoint(m_Kopf.position).z;
                if (vorn < 0f) m_Modell.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Debug.Log($"[Duell] Bändiger Blickrichtung {(vorn < 0f ? "gedreht" : "passt")} ({vorn:F3})");
            }

            if (m_Anim != null)
            {
                foreach (AnimationState s in m_Anim)
                {
                    var kurz = Kurz(s.name);
                    s.wrapMode = kurz is "Bereit" or "Ruhe" or "Laufen" or "Gehen" or "Jubel" ? WrapMode.Loop : WrapMode.ClampForever;
                }
                Spiele("Bereit", 0f);
            }

            // Glut in der rechten Hand, solange er Feuer hält
            m_HandLicht = new GameObject("Handlicht").AddComponent<Light>();
            m_HandLicht.transform.SetParent(m_HandR != null ? m_HandR : transform, false);
            m_HandLicht.type = LightType.Point; m_HandLicht.color = new Color(1f, 0.5f, 0.15f);
            m_HandLicht.range = 1.4f; m_HandLicht.intensity = 0f; m_HandLicht.shadows = LightShadows.None;

            // Lebensbalken über dem Kopf
            var balkenRoot = new GameObject("Balken").transform;
            balkenRoot.SetParent(transform, false);
            balkenRoot.localPosition = new Vector3(0f, 2.15f, 0f);
            balkenRoot.gameObject.AddComponent<Zuschauen>();
            DuellFx.Flaechenteil(PrimitiveType.Cube, balkenRoot, Vector3.zero, new Vector3(0.62f, 0.06f, 0.005f), new Color(0f, 0f, 0f, 0.6f));
            var b2 = DuellFx.Flaechenteil(PrimitiveType.Cube, balkenRoot, new Vector3(0f, 0f, -0.004f), new Vector3(0.6f, 0.04f, 0.005f), new Color(1f, 0.45f, 0.15f, 0.95f));
            m_Balken = b2.transform; m_BalkenRenderer = b2.GetComponent<Renderer>();
            Debug.Log($"[Duell] Bändiger gebaut, {m_Renderer.Count} Teile, {(m_Anim != null ? m_Anim.GetClipCount() : 0)} Bewegungen");
        }

        static Transform Suche(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform k in t) { var r = Suche(k, name); if (r != null) return r; }
            return null;
        }

        static string Kurz(string name) { var i = name.LastIndexOf('|'); return i >= 0 ? name.Substring(i + 1) : name; }

        // Spielt die Bewegung, deren Name auf kurz endet, mit weichem Übergang.
        float Spiele(string kurz, float blende = 0.15f, float tempo = 1f)
        {
            if (m_Anim == null) return 0f;
            foreach (AnimationState s in m_Anim)
            {
                if (Kurz(s.name) != kurz) continue;
                s.speed = tempo;
                if (blende <= 0f) m_Anim.Play(s.name); else m_Anim.CrossFade(s.name, blende);
                s.time = 0f;
                return s.length / Mathf.Max(0.01f, tempo);
            }
            return 0f;
        }

        public void ZeigeLeben(float anteil)
        {
            if (m_Balken == null) return;
            anteil = Mathf.Clamp01(anteil);
            m_Balken.localScale = new Vector3(0.6f * anteil, 0.04f, 0.005f);
            m_Balken.localPosition = new Vector3(-0.3f * (1f - anteil), 0f, -0.004f);
            DuellFx.Faerben(m_BalkenRenderer, Color.Lerp(new Color(0.9f, 0.15f, 0.1f, 0.95f), new Color(1f, 0.55f, 0.15f, 0.95f), anteil));
        }

        // Ausholen für eine Technik. Die Bewegung ist so schnell gestellt, dass der Moment des
        // Loslassens mit dem Ende der Ansage zusammenfällt.
        public void Ausholen(Technik t, float ansage)
        {
            if (Besiegt || Kontrolliert) return;
            var (clip, loslassen) = t switch
            {
                Technik.Funke or Technik.Kugelblitz or Technik.Blitzstrahl or Technik.Windklinge or Technik.Arkanpfeil => ("Zauber", 0.55f),
                Technik.Drache or Technik.Wirbelsturm => ("Stoss", 0.45f),
                Technik.Steinfaust => ("Schlag", 0.4f),
                Technik.Feuerwelle or Technik.Stachelwelle or Technik.Donnerschlag or Technik.Bannkreis => ("Stampfen", 0.3f),
                Technik.Felssaeule or Technik.Aufwind or Technik.Sternenfall => ("Wand", 0.6f),
                _ => ("Wand", 0.5f),
            };
            var laenge = Spiele(clip, 0.12f, 1f);
            if (laenge > 0f)
            {
                var tempo = laenge * loslassen / Mathf.Max(0.2f, ansage);
                foreach (AnimationState s in m_Anim) if (Kurz(s.name) == clip) s.speed = Mathf.Clamp(tempo, 0.4f, 2.5f);
            }
            m_AktionBis = Time.time + ansage + 0.5f;
            m_Haelt = DuellRegeln.Von(t).Element != Element.Erde && DuellRegeln.Von(t).Art == Art.Geschoss;
        }

        public void Schlagen() { m_Haelt = false; }

        // Färbt Anzug und Randlicht in der Farbe des Elements und die Hand passend zum Element.
        public void SetzeElement(Element e)
        {
            Element = e;
            var f = DuellRegeln.Farbe(e);
            var anzug = e switch
            {
                Element.Feuer => new Color(0.78f, 0.12f, 0.08f),
                Element.Erde => new Color(0.42f, 0.3f, 0.16f),
                Element.Blitz => new Color(0.12f, 0.22f, 0.6f),
                Element.Luft => new Color(0.55f, 0.75f, 0.68f),
                _ => new Color(0.32f, 0.14f, 0.52f),
            };
            foreach (var r in m_Renderer)
            {
                r.GetPropertyBlock(m_Block);
                m_Block.SetColor("_RimColor", new Color(f.r, f.g, f.b, 0.6f));
                if (r.name.Contains("Oberteil")) m_Block.SetColor("_BaseColor", anzug);
                r.SetPropertyBlock(m_Block);
            }
            if (m_HandLicht != null) m_HandLicht.color = f;
        }

        public void Wand() { if (Kontrolliert) return; Spiele("Wand", 0.1f, 1.3f); m_AktionBis = Time.time + 0.7f; }

        // Kontrolle: betäubt erstarrt er mitten im Taumeln, umgeworfen fällt er (beim Aufwind erst
        // in die Luft) und steht danach wieder auf, gefangen bleibt er stehen und zappelt.
        public void Kontrolle(Kontrolle art, float dauer)
        {
            if (Besiegt) return;
            m_Kontrolle = art;
            m_KontrolleAb = Time.time;
            m_KontrolleBis = Time.time + dauer;
            m_AktionBis = m_KontrolleBis;
            m_Haelt = false;
            m_RolleBis = 0f;
            m_Ziel = new Vector3(transform.position.x, m_Ziel.y, transform.position.z);
            switch (art)
            {
                case Duell.Kontrolle.Betaeubt: Spiele("TrefferKopf", 0.06f, 0.35f); break;
                case Duell.Kontrolle.Umgeworfen: Spiele("Tod", 0.08f, 1.5f); break;
                default: Spiele("Treffer", 0.06f, 0.5f); break;
            }
        }

        public void Getroffen(bool kopf)
        {
            m_Blitz = 0.15f;
            if (Besiegt || Kontrolliert) return;
            Spiele(kopf ? "TrefferKopf" : "Treffer", 0.08f, 1.2f);
            m_AktionBis = Time.time + 0.45f;
        }

        // Ausweichen: Rolle zur Seite, der Körper folgt dem Weg.
        public void Rolle(Vector3 nach)
        {
            if (Besiegt || Kontrolliert) return;
            m_RolleRichtung = nach - transform.position; m_RolleRichtung.y = 0f;
            var dauer = Spiele("Rolle", 0.08f, 1.6f);
            m_RolleBis = Time.time + Mathf.Max(0.5f, dauer);
            m_AktionBis = m_RolleBis;
            m_Ziel = nach;
        }

        // Neues Ziel am Boden, dorthin gleitet er weich.
        public void Gehe(Vector3 nach) { if (!Kontrolliert) m_Ziel = nach; }

        public void Falle()
        {
            if (Besiegt) return;
            Besiegt = true; m_Haelt = false;
            Spiele("Tod", 0.1f);
        }

        public void Jubeln() { if (!Besiegt) { Spiele("Jubel", 0.3f); m_AktionBis = float.MaxValue; } }

        void Update()
        {
            var dt = Time.deltaTime;
            var t = Time.time;

            // weich zum Ziel gleiten; in der Rolle schneller
            var rollt = t < m_RolleBis;
            transform.position = Vector3.SmoothDamp(transform.position, m_Ziel, ref m_Geschw, rollt ? 0.22f : Glaettung, rollt ? 6f : MaxTempo);
            // umgeworfen: kurz in die Luft geschleudert, dann am Boden; gefangen: zappeln
            if (m_Modell != null)
            {
                var seit = t - m_KontrolleAb;
                var hoch = Kontrolliert && m_Kontrolle == Duell.Kontrolle.Umgeworfen && seit < 0.55f ? Mathf.Sin(seit / 0.55f * Mathf.PI) * 0.55f : 0f;
                var zappeln = Kontrolliert && m_Kontrolle == Duell.Kontrolle.Gefangen ? Mathf.Sin(t * 26f) * 0.025f : 0f;
                m_Modell.localPosition = new Vector3(zappeln, hoch, 0f);
            }

            // zum Spieler drehen, in der Rolle in Rollrichtung
            Vector3 zu;
            if (rollt && m_RolleRichtung.sqrMagnitude > 1e-4f) zu = m_RolleRichtung;
            else if (FesteGier.HasValue) zu = Quaternion.Euler(0f, FesteGier.Value, 0f) * Vector3.forward;
            else { zu = Ziel != null ? Ziel.position - transform.position : transform.forward; zu.y = 0f; }
            if (zu.sqrMagnitude > 1e-4f && !Besiegt)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(zu), 1f - Mathf.Exp(-(rollt ? 14f : 7f) * dt));

            // zurück in die Kampfhaltung, wenn nichts läuft; beim Gleiten leicht gehen
            if (!Besiegt && t > m_AktionBis && m_Anim != null && !Kontrolliert)
            {
                var gleitet = m_Geschw.magnitude > 0.35f;
                var soll = gleitet ? "Gehen" : "Bereit";
                var laeuft = false;
                foreach (AnimationState s in m_Anim) if (Kurz(s.name) == soll && m_Anim.IsPlaying(s.name)) laeuft = true;
                if (!laeuft) Spiele(soll, m_Kontrolle == Duell.Kontrolle.Umgeworfen && t - m_KontrolleBis < 0.3f ? 0.6f : 0.3f);
                m_AktionBis = t + 0.2f;
            }

            // glühende Hand und Treffer-Blitz
            if (m_HandLicht != null) m_HandLicht.intensity = Mathf.Lerp(m_HandLicht.intensity, m_Haelt ? 3f + Mathf.Sin(t * 20f) * 0.4f : 0f, 1f - Mathf.Exp(-10f * dt));
            m_Blitz = Mathf.Max(0f, m_Blitz - dt);
            var a = m_Blitz / 0.15f;
            foreach (var r in m_Renderer)
            {
                r.GetPropertyBlock(m_Block);
                m_Block.SetColor("_FlashColor", new Color(1f, 0.95f, 0.85f, a * 0.8f));
                r.SetPropertyBlock(m_Block);
            }
        }
    }

    // Dreht ein Objekt (Lebensbalken) immer zur Kamera.
    public class Zuschauen : MonoBehaviour
    {
        public static Transform Kopf;

        void LateUpdate()
        {
            if (Kopf == null) return;
            var zu = transform.position - Kopf.position; zu.y = 0f;
            if (zu.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(zu);
        }
    }
}
