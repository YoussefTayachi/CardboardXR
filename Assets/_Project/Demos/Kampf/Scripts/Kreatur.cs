using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Eine kämpfende Figur in der Arena. Alle Positionen sind lokal zur Arena (Arena-Einheiten), so
    // bleibt die Logik dieselbe, egal wie groß die Arena auf dem Boden steht. Bewegung ist geglättet:
    // die Figur beschleunigt und bremst, neigt sich in Lauf- und Kurvenrichtung, wirbelt Staub auf.
    // Treffer lassen sie weiß aufblitzen und frieren sie kurz ein (Hit-Stop), das macht Treffer wuchtig.
    public class Kreatur : MonoBehaviour
    {
        public string Anzeigename;
        public Element Typ;
        public int MaxLeben = 100;
        public int Leben = 100;
        public float Tempo = 4.5f;
        public Transform Maul;
        public bool IstSpieler;
        public Kreatur Gegner;

        public float UnverwundbarBis, PanzerBis, BeschaeftigtBis;
        public readonly Dictionary<Angriff, float> BereitAb = new();

        // Ausdauer wie in einem Kampfsportspiel: Angriffe und Ausweichen kosten, Ruhe bringt sie zurück.
        // Auf null: erschöpft, steht keuchend still. Umgeworfen: liegt kurz und steht wieder auf.
        public MonsterArt Art;
        public float Ausdauer = 100f;
        public int MaxAusdauer = 100;
        public float Erholung = 14f;
        public float ErschoepftBis, LiegtBis;
        public bool Gehalten;   // wird gerade gepackt und getragen, der Werfer bewegt die Figur

        public bool Lebt => Leben > 0;
        public bool Weicht => Time.time < UnverwundbarBis;
        public bool Liegt => Time.time < LiegtBis;
        public bool Erschoepft => Time.time < ErschoepftBis;
        public float AusdauerAnteil => Mathf.Clamp01(Ausdauer / Mathf.Max(1, MaxAusdauer));
        public bool KannHandeln => Lebt && Time.time >= BeschaeftigtBis && !Liegt && !Erschoepft && !Gehalten;
        public Vector3 Pos => transform.localPosition;

        Renderer[] m_Renderer;
        Color[] m_Grundfarben;
        float m_RotBis, m_WeissBis, m_StaubAb;
        Vector3 m_Schwung, m_Geschw, m_Soll;
        float m_SollZeit;
        Transform m_Modell;
        Quaternion m_ModellRuhe;
        Vector3 m_ModellRuhePos;
        float m_Phase;
        // Zeitpunkte der Körpereinlagen: Sprung beim Ausweichen, Ausholen vor dem Angriff, Vorstoß, Treffer
        float m_SprungAb = -10f, m_AusholenAb = -10f, m_AusholenDauer = 0.5f, m_StossAb = -10f, m_TrefferAb = -10f;
        float m_UmfallAb = -10f, m_UmfallDauer = 1.3f, m_UmfallSeite = 1f;
        static readonly int k_Flash = Shader.PropertyToID("_FlashColor");

        // Beschleunigung in Arena-Einheiten pro Sekunde zum Quadrat: kurz anlaufen, kurz abbremsen
        const float k_Beschleunigung = 28f;

        void Awake()
        {
            var alle = GetComponentsInChildren<Renderer>();
            var liste = new List<Renderer>();
            foreach (var r in alle)
                if (r is SkinnedMeshRenderer || r is MeshRenderer) liste.Add(r);
            m_Renderer = liste.ToArray();
            m_Modell = transform.Find("Modell");
            if (m_Modell != null) { m_ModellRuhe = m_Modell.localRotation; m_ModellRuhePos = m_Modell.localPosition; }
            m_Phase = Random.value * 6.28f;
            m_Grundfarben = new Color[m_Renderer.Length];
            for (var i = 0; i < m_Renderer.Length; i++)
                m_Grundfarben[i] = m_Renderer[i].material.HasProperty("_BaseColor") ? m_Renderer[i].material.GetColor("_BaseColor") : Color.white;
        }

        public bool Bereit(Angriff a) => !BereitAb.TryGetValue(a, out var t) || Time.time >= t;
        public float Restzeit(Angriff a) => BereitAb.TryGetValue(a, out var t) ? Mathf.Max(0f, t - Time.time) : 0f;

        // Setzt die gewünschte Laufrichtung für dieses Bild; Update beschleunigt weich dorthin.
        public void Laufen(Vector3 richtung, float dt)
        {
            if (!Lebt) return;
            richtung.y = 0f;
            var tempo = Erschoepft ? Tempo * 0.25f : Tempo * KampfRegeln.TempoFaktor(AusdauerAnteil);
            m_Soll = richtung.sqrMagnitude > 0.01f ? richtung.normalized * tempo : Vector3.zero;
            m_SollZeit = Time.time;
        }

        public float Geschwindigkeit => m_Geschw.magnitude;

        public void ZumGegnerDrehen(float tempo, float dt)
        {
            if (Gegner == null) return;
            var d = Gegner.Pos - Pos; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(d), tempo * dt);
        }

        // Blickrichtung in Arena-Koordinaten
        public Vector3 Blick => transform.localRotation * Vector3.forward;

        // Zieht Ausdauer ab, wenn genug da ist. Fällt sie dabei auf null, ist die Figur erschöpft.
        public bool Bezahlen(int kosten)
        {
            if (!KampfRegeln.KannBezahlen(Ausdauer, kosten)) return false;
            Ausdauer = Mathf.Max(0f, Ausdauer - kosten);
            if (Ausdauer <= 0f) Erschoepfen();
            return true;
        }

        public void Erschoepfen()
        {
            ErschoepftBis = Time.time + KampfRegeln.k_ErschoepftDauer;
            SendMessage("Tired", SendMessageOptions.DontRequireReceiver);
            Debug.Log($"[Kampf] {Anzeigename} ist erschöpft");
        }

        // Umgeworfen: kippt zur Seite, liegt, steht wieder auf. Kann solange nichts tun und nicht ausweichen.
        public void Umfallen(float dauer)
        {
            m_UmfallAb = Time.time;
            m_UmfallDauer = Mathf.Max(0.8f, dauer);
            m_UmfallSeite = Random.value < 0.5f ? -1f : 1f;
            LiegtBis = Time.time + m_UmfallDauer;
            BeschaeftigtBis = Mathf.Max(BeschaeftigtBis, LiegtBis);
            m_AusholenAb = -10f;
            KampfFx.Staub(transform.position, 1.6f);
            Debug.Log($"[Kampf] {Anzeigename} liegt am Boden");
        }

        public bool Ausweichen(Vector3 seite)
        {
            if (!Lebt || Liegt || Gehalten || Erschoepft || !Bereit(KampfRegeln.Ausweichen)) return false;
            if (!Bezahlen(KampfRegeln.Ausweichen.Kosten)) return false;
            BereitAb[KampfRegeln.Ausweichen] = Time.time + KampfRegeln.Ausweichen.Abklingzeit;
            UnverwundbarBis = Time.time + 0.7f;
            seite.y = 0f;
            m_Schwung = seite.normalized * 14f;
            m_SprungAb = Time.time;
            SendMessage("Dodge", SendMessageOptions.DontRequireReceiver);
            KampfFx.Staub(transform.position, 1.4f);
            KampfKlang.Spiele("Ausweichen", transform.position, 0.7f);
            Debug.Log($"[Kampf] {Anzeigename} weicht aus");
            return true;
        }

        // Vor dem Angriff: duckt sich und zieht zurück, über die Dauer der Ansage
        public void Ausholen(float dauer) { m_AusholenAb = Time.time; m_AusholenDauer = Mathf.Max(0.15f, dauer); }

        // Im Moment des Angriffs: schnell nach vorn und wieder zurück
        public void Vorstossen() { m_StossAb = Time.time; m_AusholenAb = -10f; }

        public void Treffer(int schaden)
        {
            m_TrefferAb = Time.time;
            Leben = Mathf.Max(0, Leben - schaden);
            m_WeissBis = Time.time + 0.08f;
            m_RotBis = Time.time + 0.3f;
            var weg = Pos - Gegner.Pos; weg.y = 0f;
            m_Schwung = weg.normalized * 7f;
            SendMessage("Hit", SendMessageOptions.DontRequireReceiver);
        }

        public void Zuruecksetzen(Vector3 pos, float blickGrad)
        {
            Leben = MaxLeben; BereitAb.Clear(); BeschaeftigtBis = 0f; UnverwundbarBis = 0f; PanzerBis = 0f;
            Ausdauer = MaxAusdauer; ErschoepftBis = 0f; LiegtBis = 0f; Gehalten = false;
            m_Schwung = Vector3.zero; m_Geschw = Vector3.zero; m_Soll = Vector3.zero;
            m_SprungAb = m_AusholenAb = m_StossAb = m_TrefferAb = m_UmfallAb = -10f;
            transform.localPosition = pos;
            transform.localRotation = Quaternion.Euler(0f, blickGrad, 0f);
        }

        // Körpereinlagen, die die Figur lebendig machen, zusammengerechnet: Versatz in Arena-Einheiten
        // (z nach vorn), Nicken in Grad (positiv nach vorn), Atmen als Höhenfaktor.
        (Vector3 versatz, float nick, float atem, float roll) Einlagen()
        {
            var t = Time.time;
            var v = Vector3.zero;
            var nick = 0f;
            var lauf = Mathf.Clamp01(m_Geschw.magnitude / Mathf.Max(Tempo, 0.1f));
            // Sprung zur Seite beim Ausweichen
            var ps = (t - m_SprungAb) / 0.4f;
            if (ps >= 0f && ps < 1f) { v.y += Mathf.Sin(ps * Mathf.PI) * 0.9f; nick -= Mathf.Sin(ps * Mathf.PI) * 10f; }
            // Ausholen: Spannung baut sich auf, die Figur geht tief und zittert am Ende leicht
            var pa = (t - m_AusholenAb) / m_AusholenDauer;
            if (pa >= 0f && pa < 1.1f)
            {
                var e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(pa * 1.5f));
                v.z -= 0.35f * e; v.y -= 0.15f * e; nick -= 9f * e;
                v.x += Mathf.Sin(t * 60f) * 0.03f * e;
            }
            // Vorstoß: schnell nach vorn, langsam zurück
            var pv = (t - m_StossAb) / 0.45f;
            if (pv >= 0f && pv < 1f) { var e = pv < 0.15f ? pv / 0.15f : 1f - (pv - 0.15f) / 0.85f; v.z += 0.7f * e; nick += 14f * e; }
            // Treffer: nach hinten geworfen
            var pt = (t - m_TrefferAb) / 0.45f;
            if (pt >= 0f && pt < 1f) { var e = (1f - pt) * (1f - pt); nick -= 22f * e; v.y += 0.2f * e; v.z -= 0.3f * e; }
            // Umgeworfen: in 0,25 s zur Seite kippen, liegen, in den letzten 0,45 s wieder aufrichten
            var roll = 0f;
            var pu = t - m_UmfallAb;
            if (pu >= 0f && pu < m_UmfallDauer)
            {
                var kipp = pu < 0.25f ? Mathf.SmoothStep(0f, 1f, pu / 0.25f)
                    : pu > m_UmfallDauer - 0.45f ? Mathf.SmoothStep(1f, 0f, (pu - (m_UmfallDauer - 0.45f)) / 0.45f) : 1f;
                roll = 82f * kipp * m_UmfallSeite;
                v.y -= 0.25f * kipp;
                // beim Aufschlagen kurz nachfedern
                if (pu > 0.25f && pu < 0.45f) v.y += Mathf.Sin((pu - 0.25f) / 0.2f * Mathf.PI) * 0.15f;
            }
            // Erschöpft: Kopf hängt, schweres Atmen
            var muede = Erschoepft ? 1f : Mathf.Clamp01((0.25f - AusdauerAnteil) / 0.25f) * 0.5f;
            nick += 14f * muede;
            // Hüpfen im Lauftakt, Atmen im Stand (müde tiefer und schneller)
            v.y += Mathf.Abs(Mathf.Sin(t * 10f + m_Phase)) * 0.14f * lauf;
            var atem = 1f + Mathf.Sin(t * (2.2f + 3f * muede) + m_Phase) * (0.02f + 0.04f * muede) * (1f - lauf);
            return (v, nick, atem, roll);
        }

        void Update()
        {
            var dt = Time.deltaTime;
            Ausdauer = KampfRegeln.Erholen(Ausdauer, MaxAusdauer, Erholung * (Liegt ? 0.6f : 1f), dt,
                m_Geschw.magnitude > Tempo * 0.4f, Time.time < BeschaeftigtBis && !Liegt && !Erschoepft);
            // Getragen: der Werfer setzt Lage und Drehung, eigene Bewegung ruht
            if (Gehalten) { m_Geschw = Vector3.zero; m_Schwung = Vector3.zero; Faerben(); return; }
            // Laufen: weich beschleunigen und bremsen. Kam in diesem Bild kein Laufbefehl, Ziel null.
            if (Time.time - m_SollZeit > 0.05f || !Lebt || Liegt) m_Soll = Vector3.zero;
            m_Geschw = Vector3.MoveTowards(m_Geschw, m_Soll, k_Beschleunigung * dt);
            if (m_Geschw.sqrMagnitude > 1e-4f)
                transform.localPosition = KampfRegeln.InArena(transform.localPosition + m_Geschw * dt, KampfRegeln.k_ArenaRadius);

            // Neigen: nach vorn beim Laufen, zur Seite in Kurven und beim Ausweichen
            if (m_Modell != null)
            {
                var gesamt = m_Geschw + m_Schwung * 0.5f;
                var lokal = Quaternion.Inverse(transform.localRotation) * gesamt;
                var vor = Mathf.Clamp(lokal.z * 2.2f, -12f, 12f);
                var seit = Mathf.Clamp(-lokal.x * 2.5f, -20f, 20f);
                var (versatz, nick, atem, roll) = Einlagen();
                var ziel = m_ModellRuhe * Quaternion.Euler(vor + nick, 0f, seit + roll);
                m_Modell.localRotation = Quaternion.Slerp(m_Modell.localRotation, ziel, 14f * dt);
                m_Modell.localPosition = Vector3.Lerp(m_Modell.localPosition, m_ModellRuhePos + versatz, 20f * dt);
                m_Modell.localScale = new Vector3(m_Modell.localScale.x, m_Modell.localScale.x * atem, m_Modell.localScale.z);
            }

            // Staub unter den Füßen beim schnellen Laufen
            if (m_Geschw.magnitude > Tempo * 0.6f && Time.time >= m_StaubAb)
            {
                m_StaubAb = Time.time + 0.22f;
                KampfFx.Staub(transform.position, 0.6f);
            }

            if (m_Schwung.sqrMagnitude > 0.01f)
            {
                transform.localPosition += m_Schwung * dt;
                m_Schwung = Vector3.Lerp(m_Schwung, Vector3.zero, 9f * dt);
                transform.localPosition = KampfRegeln.InArena(transform.localPosition, KampfRegeln.k_ArenaRadius);
            }

            Faerben();

            // kampfunfähig: umkippen
            if (!Lebt)
                transform.localRotation = Quaternion.Slerp(transform.localRotation,
                    Quaternion.Euler(0f, transform.localEulerAngles.y, 80f), 3f * dt);
        }

        void Faerben()
        {
            // weißer Blitz im Moment des Treffers, dann rot, hell beim Ausweichen, bläulich im Panzer
            var weiss = Time.time < m_WeissBis;
            var rot = Time.time < m_RotBis;
            for (var i = 0; i < m_Renderer.Length; i++)
            {
                var c = m_Grundfarben[i];
                if (rot) c = Color.Lerp(c, new Color(1f, 0.25f, 0.2f), 0.6f * Mathf.Clamp01((m_RotBis - Time.time) / 0.3f));
                else if (Weicht) c = Color.Lerp(c, Color.white, 0.4f);
                else if (Time.time < PanzerBis) c = Color.Lerp(c, new Color(0.4f, 0.9f, 1f), 0.5f);
                var m = m_Renderer[i].material;
                m.SetColor("_BaseColor", c);
                if (m.HasProperty(k_Flash)) m.SetColor(k_Flash, weiss ? new Color(1f, 1f, 1f, 0.85f) : Color.clear);
            }
        }
    }

    // Hängt einen Punkt (Maul, Schwanzflamme) nur mit der Position an einen Knochen. Die Drehung kommt
    // von der Figur, sonst zeigen Flammen je nach Knochenachse in die falsche Richtung.
    public class Folgen : MonoBehaviour
    {
        public Transform Knochen;
        public Transform Koerper;
        public Vector3 Versatz;      // in Körperkoordinaten, in Weltmaß
        public bool Aufrecht;        // Schwanzflamme zeigt immer nach oben

        void LateUpdate()
        {
            if (Knochen == null || Koerper == null) return;
            transform.position = Knochen.position + Koerper.rotation * Versatz;
            transform.rotation = Aufrecht ? Quaternion.FromToRotation(Vector3.up, Koerper.up) : Koerper.rotation;
        }
    }

    // Spielt die Animationen aus Blender: Stehen und Laufen je nach Tempo, Angriff, Treffer und
    // Ausweichen als kurze Einlagen darüber. Die Clips heißen "Rig|Name".
    public class ModellAnim : MonoBehaviour
    {
        Animation m_Anim;
        Vector3 m_Letzte;
        string m_Idle, m_Laufen, m_Angriff, m_Treffer, m_Ausweichen;
        float m_FrierBis;

        // Hit-Stop: Animation kurz anhalten, die Figur steht im Moment des Treffers still
        public void Einfrieren(float dauer) { m_FrierBis = Time.time + dauer; if (m_Anim != null) m_Anim.enabled = false; }

        void Start()
        {
            m_Anim = GetComponentInChildren<Animation>();
            m_Letzte = transform.localPosition;
            if (m_Anim == null) { Debug.LogWarning("[Kampf] Keine Animation am Modell"); return; }
            foreach (AnimationState s in m_Anim)
            {
                var n = s.name.Contains("|") ? s.name.Substring(s.name.LastIndexOf('|') + 1) : s.name;
                switch (n)
                {
                    case "Idle": m_Idle = s.name; break;
                    case "Laufen": m_Laufen = s.name; break;
                    case "Angriff": m_Angriff = s.name; break;
                    case "Treffer": m_Treffer = s.name; break;
                    case "Ausweichen": m_Ausweichen = s.name; break;
                }
            }
            foreach (var n in new[] { m_Idle, m_Laufen })
                if (n != null) { m_Anim[n].wrapMode = WrapMode.Loop; m_Anim[n].layer = 0; }
            foreach (var n in new[] { m_Angriff, m_Treffer, m_Ausweichen })
                if (n != null) { m_Anim[n].wrapMode = WrapMode.Once; m_Anim[n].layer = 1; }
            if (m_Idle != null) m_Anim.Play(m_Idle);
            Debug.Log($"[Kampf] Animationen an {name}: {m_Anim.GetClipCount()}");
        }

        bool m_Laeuft;
        float m_Tempo;
        string m_Einlage;   // gerade laufende Einlage (Angriff, Treffer, Ausweichen)

        void Update()
        {
            if (m_Anim == null) return;
            if (!m_Anim.enabled) { if (Time.time < m_FrierBis) return; m_Anim.enabled = true; }
            var dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var v = (transform.localPosition - m_Letzte) / dt; v.y = 0f;
            m_Letzte = transform.localPosition;
            // Tempo geglättet, sonst flackert der Wechsel zwischen Stehen und Laufen
            m_Tempo = Mathf.Lerp(m_Tempo, v.magnitude, 1f - Mathf.Exp(-10f * dt));

            // Einlage vor dem Ende weich ausblenden statt hart abbrechen
            if (m_Einlage != null)
            {
                var s = m_Anim[m_Einlage];
                if (s.time >= s.length - 0.2f || !m_Anim.IsPlaying(m_Einlage)) { m_Anim.Blend(m_Einlage, 0f, 0.2f); m_Einlage = null; }
            }

            if (m_Laufen == null || m_Idle == null) return;
            // Umschalten mit Abstand zwischen den Schwellen (Hysterese)
            if (!m_Laeuft && m_Tempo > 0.9f) { m_Laeuft = true; m_Anim.CrossFade(m_Laufen, 0.25f); }
            else if (m_Laeuft && m_Tempo < 0.45f) { m_Laeuft = false; m_Anim.CrossFade(m_Idle, 0.35f); }
            if (m_Laeuft) m_Anim[m_Laufen].speed = Mathf.Clamp(m_Tempo / 3.5f, 0.6f, 1.7f);
        }

        void Spielen(string clip, float tempo = 1f)
        {
            if (m_Anim == null || clip == null) return;
            if (m_Einlage != null && m_Einlage != clip) m_Anim.Blend(m_Einlage, 0f, 0.1f);
            var s = m_Anim[clip];
            s.speed = tempo;
            s.time = 0f;
            s.wrapMode = WrapMode.ClampForever;
            m_Anim.Blend(clip, 1f, 0.1f);
            m_Einlage = clip;
        }

        // Aufrufe per SendMessage
        public void Attack(float ansage) => Spielen(m_Angriff, Mathf.Clamp(12f / 30f / Mathf.Max(ansage, 0.1f), 0.5f, 2f));
        public void Hit() => Spielen(m_Treffer);
        public void Dodge() => Spielen(m_Ausweichen, 1.3f);
        public void Tired() => Spielen(m_Treffer, 0.5f);
    }
}
