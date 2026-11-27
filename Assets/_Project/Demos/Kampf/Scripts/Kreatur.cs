using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Eine kämpfende Figur in der Arena. Alle Positionen sind lokal zur Arena (Arena-Einheiten), so
    // bleibt die Logik dieselbe, egal wie groß die Arena auf dem Boden steht.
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

        public bool Lebt => Leben > 0;
        public bool Weicht => Time.time < UnverwundbarBis;
        public bool KannHandeln => Lebt && Time.time >= BeschaeftigtBis;
        public Vector3 Pos => transform.localPosition;

        Renderer[] m_Renderer;
        Color[] m_Grundfarben;
        float m_RotBis;
        Vector3 m_Schwung;

        void Awake()
        {
            var alle = GetComponentsInChildren<Renderer>();
            var liste = new List<Renderer>();
            foreach (var r in alle)
                if (r is SkinnedMeshRenderer || r is MeshRenderer) liste.Add(r);
            m_Renderer = liste.ToArray();
            m_Grundfarben = new Color[m_Renderer.Length];
            for (var i = 0; i < m_Renderer.Length; i++)
                m_Grundfarben[i] = m_Renderer[i].material.HasProperty("_BaseColor") ? m_Renderer[i].material.GetColor("_BaseColor") : Color.white;
        }

        public bool Bereit(Angriff a) => !BereitAb.TryGetValue(a, out var t) || Time.time >= t;
        public float Restzeit(Angriff a) => BereitAb.TryGetValue(a, out var t) ? Mathf.Max(0f, t - Time.time) : 0f;

        public void Laufen(Vector3 richtung, float dt)
        {
            if (!Lebt) return;
            richtung.y = 0f;
            if (richtung.sqrMagnitude > 0.01f)
                transform.localPosition += richtung.normalized * Tempo * dt;
            transform.localPosition = KampfRegeln.InArena(transform.localPosition, KampfRegeln.k_ArenaRadius);
        }

        public void ZumGegnerDrehen(float tempo, float dt)
        {
            if (Gegner == null) return;
            var d = Gegner.Pos - Pos; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(d), tempo * dt);
        }

        // Blickrichtung in Arena-Koordinaten
        public Vector3 Blick => transform.localRotation * Vector3.forward;

        public void Ausweichen(Vector3 seite)
        {
            if (!KannHandeln || !Bereit(KampfRegeln.Ausweichen)) return;
            BereitAb[KampfRegeln.Ausweichen] = Time.time + KampfRegeln.Ausweichen.Abklingzeit;
            UnverwundbarBis = Time.time + 0.45f;
            seite.y = 0f;
            m_Schwung = seite.normalized * 11f;
            SendMessage("Dodge", SendMessageOptions.DontRequireReceiver);
            Debug.Log($"[Kampf] {Anzeigename} weicht aus");
        }

        public void Treffer(int schaden)
        {
            Leben = Mathf.Max(0, Leben - schaden);
            m_RotBis = Time.time + 0.25f;
            var weg = Pos - Gegner.Pos; weg.y = 0f;
            m_Schwung = weg.normalized * 5f;
            SendMessage("Hit", SendMessageOptions.DontRequireReceiver);
        }

        public void Zuruecksetzen(Vector3 pos, float blickGrad)
        {
            Leben = MaxLeben; BereitAb.Clear(); BeschaeftigtBis = 0f; UnverwundbarBis = 0f; PanzerBis = 0f;
            m_Schwung = Vector3.zero;
            transform.localPosition = pos;
            transform.localRotation = Quaternion.Euler(0f, blickGrad, 0f);
        }

        void Update()
        {
            var dt = Time.deltaTime;
            if (m_Schwung.sqrMagnitude > 0.01f)
            {
                transform.localPosition += m_Schwung * dt;
                m_Schwung = Vector3.Lerp(m_Schwung, Vector3.zero, 9f * dt);
                transform.localPosition = KampfRegeln.InArena(transform.localPosition, KampfRegeln.k_ArenaRadius);
            }

            // rot bei Treffer, hell beim Ausweichen, bläulich im Panzer
            var rot = Time.time < m_RotBis;
            for (var i = 0; i < m_Renderer.Length; i++)
            {
                var c = m_Grundfarben[i];
                if (rot) c = Color.Lerp(c, Color.red, 0.7f);
                else if (Weicht) c = Color.Lerp(c, Color.white, 0.4f);
                else if (Time.time < PanzerBis) c = Color.Lerp(c, new Color(0.4f, 0.9f, 1f), 0.5f);
                m_Renderer[i].material.SetColor("_BaseColor", c);
            }

            // kampfunfähig: umkippen
            if (!Lebt)
                transform.localRotation = Quaternion.Slerp(transform.localRotation,
                    Quaternion.Euler(0f, transform.localEulerAngles.y, 80f), 3f * dt);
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

        void Update()
        {
            if (m_Anim == null) return;
            var dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var v = (transform.localPosition - m_Letzte) / dt; v.y = 0f;
            m_Letzte = transform.localPosition;
            var tempo = v.magnitude;
            if (m_Laufen == null || m_Idle == null) return;
            if (tempo > 0.6f)
            {
                m_Anim.CrossFade(m_Laufen, 0.15f);
                m_Anim[m_Laufen].speed = Mathf.Clamp(tempo / 3.5f, 0.7f, 1.6f);
            }
            else m_Anim.CrossFade(m_Idle, 0.25f);
        }

        void Spielen(string clip, float tempo = 1f)
        {
            if (m_Anim == null || clip == null) return;
            m_Anim[clip].speed = tempo;
            m_Anim.Stop(clip);
            m_Anim.CrossFade(clip, 0.06f);
        }

        // Aufrufe per SendMessage
        public void Attack(float ansage) => Spielen(m_Angriff, Mathf.Clamp(12f / 30f / Mathf.Max(ansage, 0.1f), 0.5f, 2f));
        public void Hit() => Spielen(m_Treffer);
        public void Dodge() => Spielen(m_Ausweichen, 1.3f);
    }
}
