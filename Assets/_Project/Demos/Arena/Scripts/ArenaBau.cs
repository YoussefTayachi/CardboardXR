using System.Collections.Generic;
using CardboardXR.Demos.Duell;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Arena
{
    // Baut die Arena zur Laufzeit um einen Mittelpunkt: Steinboden, Begrenzungsmauer mit Fackeln und
    // Bannern, vier Ränge Tribüne mit Zuschauern, Nachthimmel und eine Hologramm-Anzeigetafel.
    // Zuschauer sind die Bändiger-Figur in festen Posen (einmal gebacken, dann geteilt), damit das
    // iPhone nicht Dutzende animierte Figuren rechnen muss; sie wippen und springen beim Jubeln.
    public class ArenaBau : MonoBehaviour
    {
        public const float k_Kampfradius = 8f;    // m, freie Fläche
        public const int k_Raenge = 4;

        public static Material Boden, Stein, Himmel, Banner;
        readonly List<Zuschauer> m_Menge = new();
        TextMeshPro m_Tafel;

        public static ArenaBau Bauen(Transform parent, Vector3 mitte, Quaternion drehung, int zuschauer)
        {
            var go = new GameObject("Arena");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(mitte, drehung);
            var a = go.AddComponent<ArenaBau>();
            a.Aufbauen(zuschauer);
            return a;
        }

        void Aufbauen(int zuschauer)
        {
            // Boden: flache Scheibe mit Steinplatten
            var boden = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(boden.GetComponent<Collider>());
            boden.name = "Boden";
            boden.transform.SetParent(transform, false);
            boden.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            boden.transform.localScale = new Vector3(k_Kampfradius * 2.3f, 0.02f, k_Kampfradius * 2.3f);
            var br = boden.GetComponent<Renderer>(); br.sharedMaterial = Boden; br.receiveShadows = true;

            // Mauer, dahinter die Ränge
            Ring("Mauer", k_Kampfradius + 1.1f, 0.5f, 1.1f, 48, Stein);
            for (var r = 0; r < k_Raenge; r++)
                Ring($"Rang {r + 1}", k_Kampfradius + 2.2f + r * 1.2f, 1.2f, 1.2f + r * 0.75f, 40 + r * 4, Stein);

            // Fackeln und Banner auf der Mauer
            for (var i = 0; i < 8; i++)
            {
                var w = (i + 0.5f) * Mathf.PI * 2f / 8f;
                var p = new Vector3(Mathf.Sin(w), 0f, Mathf.Cos(w)) * (k_Kampfradius + 0.75f);
                Fackel(p);
                var wb = (i) * Mathf.PI * 2f / 8f;
                var pb = new Vector3(Mathf.Sin(wb), 0f, Mathf.Cos(wb)) * (k_Kampfradius + 1.15f);
                BannerAn(pb, i);
            }

            // Zuschauer auf den Rängen
            var posen = Posen();
            foreach (var (pos, blick) in Sitzplaetze(zuschauer, k_Kampfradius + 2.4f, 1.2f, 0.75f, k_Raenge))
            {
                if (posen.Count == 0) break;
                var z = Zuschauer.Erstellen(transform, posen[Random.Range(0, posen.Count)], pos, blick);
                m_Menge.Add(z);
            }

            // Nachthimmel: eine große Kugel, von innen sichtbar
            var himmel = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(himmel.GetComponent<Collider>());
            himmel.name = "Himmel";
            himmel.transform.SetParent(transform, false);
            himmel.transform.localScale = Vector3.one * 160f;
            var hr = himmel.GetComponent<Renderer>(); hr.sharedMaterial = Himmel;
            hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; hr.receiveShadows = false;

            // Hologramm-Anzeigetafel über den Rängen gegenüber
            m_Tafel = new GameObject("Tafel").AddComponent<TextMeshPro>();
            m_Tafel.transform.SetParent(transform, false);
            m_Tafel.transform.localPosition = new Vector3(0f, 6.5f, k_Kampfradius + 3.5f);
            m_Tafel.transform.localRotation = Quaternion.identity;
            var f = CardboardXR.UI.M3Assets.Instance != null ? CardboardXR.UI.M3Assets.Instance.Medium : null;
            if (f != null) m_Tafel.font = f;
            m_Tafel.fontSize = 9f;
            m_Tafel.alignment = TextAlignmentOptions.Center;
            m_Tafel.color = new Color(0.45f, 0.9f, 1f);
            m_Tafel.rectTransform.sizeDelta = new Vector2(14f, 3f);
            m_Tafel.textWrappingMode = TextWrappingModes.NoWrap;
            var hint = DuellFx.Flaechenteil(PrimitiveType.Quad, m_Tafel.transform, new Vector3(0f, 0f, 0.05f), new Vector3(10f, 2.6f, 1f), new Color(0.1f, 0.4f, 0.6f, 0.25f), DuellFx.Holo);
            hint.name = "Tafelgrund";
            Debug.Log($"[Arena] Arena gebaut, {m_Menge.Count} Zuschauer, {posen.Count} Posen");
        }

        // Ein Ring aus Steinblöcken, innen bei radius, so tief und so hoch.
        void Ring(string name, float radius, float tiefe, float hoehe, int teile, Material m)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            for (var i = 0; i < teile; i++)
            {
                var w = (i + 0.5f) * Mathf.PI * 2f / teile;
                var mitte = radius + tiefe * 0.5f;
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(root, false);
                b.transform.localPosition = new Vector3(Mathf.Sin(w) * mitte, hoehe * 0.5f, Mathf.Cos(w) * mitte);
                b.transform.localRotation = Quaternion.Euler(0f, w * Mathf.Rad2Deg, 0f);
                b.transform.localScale = new Vector3(2f * Mathf.PI * mitte / teile * 1.02f, hoehe, tiefe);
                var r = b.GetComponent<Renderer>(); r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void Fackel(Vector3 p)
        {
            var stab = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(stab.GetComponent<Collider>());
            stab.transform.SetParent(transform, false);
            stab.transform.localPosition = p + Vector3.up * 1.45f;
            stab.transform.localScale = new Vector3(0.07f, 0.35f, 0.07f);
            var r = stab.GetComponent<Renderer>(); r.sharedMaterial = Stein; DuellFx.Faerben(r, new Color(0.25f, 0.22f, 0.2f));
            var feuer = new GameObject("Fackelfeuer").transform;
            feuer.SetParent(transform, false);
            feuer.localPosition = p + Vector3.up * 1.9f;
            DuellFx.Feuerkugel(feuer, 0.22f);
        }

        void BannerAn(Vector3 p, int i)
        {
            var farben = new[] { DuellRegeln.Farbe(Element.Feuer), DuellRegeln.Farbe(Element.Erde), DuellRegeln.Farbe(Element.Blitz) };
            var b = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(transform, false);
            b.transform.localPosition = p + Vector3.up * 2.3f;
            b.transform.localRotation = Quaternion.LookRotation(-p.normalized);
            b.transform.localScale = new Vector3(0.9f, 2.2f, 1f);
            var r = b.GetComponent<Renderer>(); r.sharedMaterial = Banner;
            var c = farben[i % 3];
            DuellFx.Faerben(r, new Color(c.r * 0.8f, c.g * 0.8f, c.b * 0.8f, 1f));
            b.AddComponent<Wehen>();
        }

        // Sitzplätze gleichmäßig über die Ränge verteilt, jeder schaut zur Mitte. Reine Rechnung.
        public static List<(Vector3 pos, Quaternion blick)> Sitzplaetze(int anzahl, float innen, float rangTiefe, float rangHoehe, int raenge)
        {
            var liste = new List<(Vector3, Quaternion)>();
            if (anzahl <= 0) return liste;
            var proRang = Mathf.CeilToInt(anzahl / (float)raenge);
            for (var r = 0; r < raenge && liste.Count < anzahl; r++)
            {
                var radius = innen + r * rangTiefe + rangTiefe * 0.4f;
                var hoehe = 1.2f + r * rangHoehe;
                for (var i = 0; i < proRang && liste.Count < anzahl; i++)
                {
                    var w = (i + (r % 2) * 0.5f) * Mathf.PI * 2f / proRang;
                    var pos = new Vector3(Mathf.Sin(w) * radius, hoehe, Mathf.Cos(w) * radius);
                    liste.Add((pos, Quaternion.LookRotation(new Vector3(-pos.x, 0f, -pos.z))));
                }
            }
            return liste;
        }

        // Backt die Figur in einige feste Posen (je ein Netz mit Teilnetzen pro Material).
        static List<(Mesh netz, Material[] mats)> Posen()
        {
            var liste = new List<(Mesh, Material[])>();
            if (Baendiger.Vorlage == null) return liste;
            var probe = Instantiate(Baendiger.Vorlage);
            var anim = probe.GetComponentInChildren<Animation>();
            var posen = new[] { ("Jubel", 0.1f), ("Jubel", 0.45f), ("Jubel", 0.75f), ("Bereit", 0.3f), ("Ruhe", 0.5f) };
            foreach (var (clip, anteil) in posen)
            {
                if (anim != null)
                {
                    foreach (AnimationState s in anim)
                    {
                        var kurz = s.name.Substring(s.name.LastIndexOf('|') + 1);
                        if (kurz != clip) continue;
                        anim.Play(s.name); s.time = s.length * anteil; s.enabled = true; anim.Sample(); break;
                    }
                }
                var teile = new List<CombineInstance>();
                var mats = new List<Material>();
                foreach (var smr in probe.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var m = new Mesh();
                    smr.BakeMesh(m, true);
                    teile.Add(new CombineInstance { mesh = m, transform = probe.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix });
                    var n = smr.gameObject.name;
                    mats.Add(n.Contains("Oberteil") ? Baendiger.Oberteil : n.Contains("Hose") ? Baendiger.Hose : n.Contains("Guertel") ? Baendiger.Guertel
                        : n.StartsWith("SuperHero") ? Baendiger.Haut : n.Contains("Eyes") ? Baendiger.Augen : Baendiger.Haare);
                }
                var netz = new Mesh { name = "Zuschauer " + clip, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                netz.CombineMeshes(teile.ToArray(), false, true);
                foreach (var c in teile) Destroy(c.mesh);
                liste.Add((netz, mats.ToArray()));
            }
            Destroy(probe);
            return liste;
        }

        public void Jubeln(float staerke = 1f)
        {
            foreach (var z in m_Menge) z.Jubeln(staerke);
        }

        public void Tafel(string text) { if (m_Tafel != null) m_Tafel.text = text; }
    }

    // Ein Zuschauer: gebackene Figur, Anzugfarbe zufällig, wippt leicht; beim Jubeln springt er.
    public class Zuschauer : MonoBehaviour
    {
        float m_Phase, m_Sprung, m_Staerke;
        Vector3 m_Basis;
        Transform m_Koerper;

        public static Zuschauer Erstellen(Transform parent, (Mesh netz, Material[] mats) pose, Vector3 pos, Quaternion blick)
        {
            var go = new GameObject("Zuschauer");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = blick;
            var koerper = new GameObject("Koerper");
            koerper.transform.SetParent(go.transform, false);
            // Quaternius-Figuren schauen nach -Z: umdrehen, damit sie zur Mitte schauen
            koerper.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            koerper.AddComponent<MeshFilter>().sharedMesh = pose.netz;
            var r = koerper.AddComponent<MeshRenderer>();
            r.sharedMaterials = pose.mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            var farbe = Color.HSVToRGB(Random.value, Random.Range(0.4f, 0.8f), Random.Range(0.35f, 0.85f));
            for (var i = 0; i < pose.mats.Length; i++)
            {
                if (pose.mats[i] != Baendiger.Oberteil && pose.mats[i] != Baendiger.Hose) continue;
                r.GetPropertyBlock(block, i);
                block.SetColor("_BaseColor", pose.mats[i] == Baendiger.Oberteil ? farbe : farbe * 0.35f);
                block.SetColor("_RimColor", new Color(0f, 0f, 0f, 0f));
                r.SetPropertyBlock(block, i);
            }
            var z = go.AddComponent<Zuschauer>();
            z.m_Basis = pos; z.m_Koerper = koerper.transform; z.m_Phase = Random.value * 10f;
            return z;
        }

        public void Jubeln(float staerke) { m_Sprung = Random.Range(0f, 0.25f) + 1.2f; m_Staerke = staerke; }

        void Update()
        {
            var t = Time.time + m_Phase;
            var hoch = Mathf.Sin(t * 1.7f) * 0.015f;
            if (m_Sprung > 0f)
            {
                m_Sprung -= Time.deltaTime;
                hoch += Mathf.Abs(Mathf.Sin(m_Sprung * 9f)) * 0.18f * m_Staerke * Mathf.Clamp01(m_Sprung);
            }
            transform.localPosition = m_Basis + Vector3.up * hoch;
            m_Koerper.localRotation = Quaternion.Euler(0f, 180f + Mathf.Sin(t * 0.6f) * 8f, 0f);
        }
    }

    // Lässt ein Banner leicht im Wind wehen.
    public class Wehen : MonoBehaviour
    {
        Quaternion m_Basis;
        float m_Phase;

        void Start() { m_Basis = transform.localRotation; m_Phase = Random.value * 10f; }

        void Update()
        {
            var t = Time.time + m_Phase;
            transform.localRotation = m_Basis * Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4f, Mathf.Sin(t * 0.9f) * 6f, 0f);
        }
    }
}
