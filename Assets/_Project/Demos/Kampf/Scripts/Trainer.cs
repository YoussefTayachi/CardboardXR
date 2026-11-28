using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Kampf
{
    // Der gegnerische Trainer: steht hinter der Wasser-Schildkröte am Feldrand, schaut aufs Feld und
    // spielt Bewegungen aus der Quaternius-Animationsbibliothek (CC0): in Kampfhaltung warten, mit
    // ausgestrecktem Arm einen Angriff befehlen, zusammenzucken wenn seine Schildkröte getroffen wird,
    // die Faust ballen wenn sie trifft, jubeln wenn sie gewinnt. Figur und Bewegungen stammen aus
    // Modelle/Trainer.fbx, die Kleidung färbt das Spiel blau (Wasser-Trainer).
    public class Trainer : MonoBehaviour
    {
        public static GameObject Vorlage;
        public static Material Haut, Haare, Augen, Jacke, Hose, Guertel;

        Animation m_Anim;
        readonly Dictionary<string, string> m_Clips = new();
        float m_AktionBis;
        string m_Ruhe = "Bereit";
        bool m_Ende;

        public static Trainer Bauen(Transform arena, Vector3 lokal, float groesse)
        {
            var go = new GameObject("Trainer");
            go.transform.SetParent(arena, false);
            go.transform.localPosition = lokal;
            go.transform.localRotation = Quaternion.LookRotation(-new Vector3(lokal.x, 0f, lokal.z).normalized, Vector3.up);
            var t = go.AddComponent<Trainer>();
            t.Aufbauen(groesse);
            return t;
        }

        void Aufbauen(float groesse)
        {
            if (Vorlage == null) { Debug.LogWarning("[Kampf] Trainer-Figur fehlt"); return; }
            var modell = Instantiate(Vorlage, transform, false).transform;
            modell.name = "Figur";
            modell.localPosition = Vector3.zero;
            modell.localScale = Vector3.one * groesse;
            m_Anim = modell.GetComponentInChildren<Animation>();
            foreach (var r in modell.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.updateWhenOffscreen = true;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var n = r.gameObject.name;
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                {
                    var alt = mats[i] != null ? mats[i].name : "";
                    mats[i] = n.Contains("Oberteil") ? Jacke : n.Contains("Hose") ? Hose : n.Contains("Guertel") ? Guertel
                        : n.Contains("Haare") ? Haare : n.StartsWith("SuperHero") ? Haut
                        : alt.Contains("Eye") || (n.Contains("Eyes") && i == 0) ? Augen : Haare;
                }
                r.sharedMaterials = mats;
            }
            // Quaternius-Figuren schauen nach -Z: die Augen müssen vor dem Kopf liegen, sonst umdrehen
            var augen = modell.Find("Eyes");
            var kopf = Suche(modell, "Head");
            if (augen != null && kopf != null)
            {
                var vorn = transform.InverseTransformPoint(augen.GetComponent<Renderer>().bounds.center).z - transform.InverseTransformPoint(kopf.position).z;
                if (vorn < 0f) modell.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            if (m_Anim != null)
            {
                foreach (AnimationState s in m_Anim)
                {
                    var kurz = s.name.Contains("|") ? s.name.Substring(s.name.LastIndexOf('|') + 1) : s.name;
                    m_Clips[kurz] = s.name;
                    s.wrapMode = kurz is "Bereit" or "Ruhe" or "Jubel" or "Gehen" or "Laufen" ? WrapMode.Loop : WrapMode.ClampForever;
                }
                Spiele(m_Ruhe, 0f);
            }
            Debug.Log($"[Kampf] Trainer gebaut, {m_Clips.Count} Bewegungen");
        }

        static Transform Suche(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = Suche(c, name); if (f != null) return f; }
            return null;
        }

        float Spiele(string clip, float blende, float tempo = 1f)
        {
            if (m_Anim == null || !m_Clips.TryGetValue(clip, out var name)) return 0f;
            var s = m_Anim[name];
            s.speed = tempo;
            s.time = 0f;
            if (blende <= 0f) m_Anim.Play(name); else m_Anim.CrossFade(name, blende);
            return s.length / Mathf.Max(tempo, 0.1f);
        }

        void Aktion(string clip, float tempo = 1f, float max = 1.6f)
        {
            if (m_Ende) return;
            var dauer = Spiele(clip, 0.12f, tempo);
            m_AktionBis = Time.time + Mathf.Min(dauer, max);
        }

        // Aufrufe aus dem Spiel
        public void Befehl() => Aktion(Random.value < 0.5f ? "Zauber" : "Stoss", 1.2f);
        public void Getroffen() => Aktion(Random.value < 0.5f ? "Treffer" : "TrefferKopf", 1.1f, 1f);
        public void Freuen() => Aktion("Schlag", 1.3f, 1f);
        public void Sieg() { m_Ende = false; Spiele("Jubel", 0.3f); m_Ende = true; }
        public void Niederlage() { m_Ende = false; Aktion("TrefferKopf", 0.8f); m_Ende = true; m_Ruhe = "Ruhe"; }
        public void Neustart() { m_Ende = false; m_Ruhe = "Bereit"; Spiele(m_Ruhe, 0.3f); }

        void Update()
        {
            if (m_Anim == null || m_Ende || Time.time < m_AktionBis) return;
            if (m_Clips.TryGetValue(m_Ruhe, out var name) && !m_Anim.IsPlaying(name)) Spiele(m_Ruhe, 0.3f);
        }
    }
}
