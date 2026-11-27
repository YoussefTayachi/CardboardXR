using System.Collections.Generic;
using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Der Gegner: ein schwebender Geist aus Felsbrocken um einen glühenden Kern, mit Kopf, Schultern und
    // zwei frei schwebenden Fäusten. Er schaut immer zum Spieler, wippt, holt mit einer Faust aus und
    // schlägt zu. Bei einem Treffer blitzt er auf und ruckt, besiegt zerfällt er in Brocken.
    public class Felsgeist : MonoBehaviour
    {
        public const float k_Hoehe = 1.25f;   // m, Kern über dem Boden

        Transform m_Koerper, m_FaustL, m_FaustR, m_Kopf;
        readonly List<(Transform t, Vector3 ruhe, float phase)> m_Brocken = new();
        readonly List<Renderer> m_Renderer = new();
        Vector3 m_FaustLRuhe, m_FaustRRuhe;
        Light m_Kernlicht;
        Renderer m_Kern;
        Transform m_Balken;
        Renderer m_BalkenRenderer;
        float m_Ruck, m_Blitz, m_Ausholen, m_Schlag;
        bool m_RechteFaust;
        public Transform Ziel { get; set; }           // wohin er schaut (Kopf des Spielers)
        public bool Zerfallen { get; private set; }

        public Vector3 Kernpunkt => m_Koerper.position;
        public Vector3 Faustpunkt(bool rechts) => (rechts ? m_FaustR : m_FaustL).position;

        public static Felsgeist Bauen(Transform parent)
        {
            var go = new GameObject("Felsgeist");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<Felsgeist>();
            g.Aufbauen();
            return g;
        }

        void Aufbauen()
        {
            m_Koerper = new GameObject("Koerper").transform;
            m_Koerper.SetParent(transform, false);
            m_Koerper.localPosition = new Vector3(0f, k_Hoehe, 0f);

            // Kern: leuchtende Kugel mit Flammen, sichtbar zwischen den Brustbrocken
            var kern = DuellFx.Flaechenteil(PrimitiveType.Sphere, m_Koerper, Vector3.zero, Vector3.one * 0.2f, new Color(1f, 0.6f, 0.2f), DuellFx.Leuchten);
            m_Kern = kern.GetComponent<Renderer>();
            DuellFx.Feuerkugel(kern.transform, 0.9f);
            m_Kernlicht = kern.GetComponentInChildren<Light>();

            var saat = 1;
            void Brocken(Transform p, Vector3 pos, Vector3 groesse)
            {
                var b = DuellFx.Felsbrocken(p, groesse, saat++).transform;
                b.localPosition = pos;
                m_Brocken.Add((b, pos, saat * 0.7f));
                m_Renderer.Add(b.GetComponent<Renderer>());
            }
            // Brust: vier Brocken im Kreis, vorn eine Lücke für den Kern
            Brocken(m_Koerper, new Vector3(-0.17f, 0.08f, 0.02f), new Vector3(0.24f, 0.3f, 0.26f));
            Brocken(m_Koerper, new Vector3(0.17f, 0.08f, 0.02f), new Vector3(0.24f, 0.3f, 0.26f));
            Brocken(m_Koerper, new Vector3(0f, 0.02f, -0.16f), new Vector3(0.36f, 0.4f, 0.22f));
            Brocken(m_Koerper, new Vector3(0f, -0.2f, 0.02f), new Vector3(0.3f, 0.2f, 0.28f));
            // Schultern
            Brocken(m_Koerper, new Vector3(-0.34f, 0.2f, -0.02f), new Vector3(0.22f, 0.18f, 0.22f));
            Brocken(m_Koerper, new Vector3(0.34f, 0.2f, -0.02f), new Vector3(0.22f, 0.18f, 0.22f));
            // Schweif nach unten, immer kleiner
            Brocken(m_Koerper, new Vector3(0.02f, -0.42f, -0.02f), new Vector3(0.18f, 0.16f, 0.18f));
            Brocken(m_Koerper, new Vector3(-0.03f, -0.6f, 0f), new Vector3(0.12f, 0.11f, 0.12f));
            Brocken(m_Koerper, new Vector3(0.02f, -0.75f, 0.01f), new Vector3(0.07f, 0.07f, 0.07f));

            // Kopf mit zwei glühenden Augen
            m_Kopf = new GameObject("Kopf").transform;
            m_Kopf.SetParent(m_Koerper, false);
            m_Kopf.localPosition = new Vector3(0f, 0.42f, 0.02f);
            var kopf = DuellFx.Felsbrocken(m_Kopf, new Vector3(0.24f, 0.22f, 0.24f), 5);
            m_Renderer.Add(kopf.GetComponent<Renderer>());
            m_Brocken.Add((m_Kopf, m_Kopf.localPosition, 2.1f));
            foreach (var x in new[] { -0.05f, 0.05f })
            {
                var auge = DuellFx.Flaechenteil(PrimitiveType.Cube, m_Kopf, new Vector3(x, 0.01f, 0.1f), new Vector3(0.045f, 0.014f, 0.02f), new Color(1f, 0.75f, 0.3f), DuellFx.Leuchten);
                auge.transform.localRotation = Quaternion.Euler(0f, 0f, x < 0 ? -12f : 12f);
            }

            // Fäuste
            m_FaustLRuhe = new Vector3(-0.46f, -0.08f, 0.14f);
            m_FaustRRuhe = new Vector3(0.46f, -0.08f, 0.14f);
            m_FaustL = DuellFx.Felsbrocken(m_Koerper, new Vector3(0.16f, 0.15f, 0.17f), 3, "Faust L").transform;
            m_FaustR = DuellFx.Felsbrocken(m_Koerper, new Vector3(0.16f, 0.15f, 0.17f), 4, "Faust R").transform;
            m_FaustL.localPosition = m_FaustLRuhe; m_FaustR.localPosition = m_FaustRRuhe;
            m_Renderer.Add(m_FaustL.GetComponent<Renderer>());
            m_Renderer.Add(m_FaustR.GetComponent<Renderer>());

            // Lebensbalken über dem Kopf
            var balkenRoot = new GameObject("Balken").transform;
            balkenRoot.SetParent(transform, false);
            balkenRoot.localPosition = new Vector3(0f, k_Hoehe + 0.75f, 0f);
            DuellFx.Flaechenteil(PrimitiveType.Cube, balkenRoot, Vector3.zero, new Vector3(0.6f, 0.05f, 0.01f), new Color(0f, 0f, 0f, 0.55f));
            var b2 = DuellFx.Flaechenteil(PrimitiveType.Cube, balkenRoot, new Vector3(0f, 0f, -0.006f), new Vector3(0.58f, 0.035f, 0.01f), new Color(1f, 0.45f, 0.15f, 0.95f));
            m_Balken = b2.transform; m_BalkenRenderer = b2.GetComponent<Renderer>();
        }

        // Anteil der Leben 0 bis 1.
        public void ZeigeLeben(float anteil)
        {
            anteil = Mathf.Clamp01(anteil);
            m_Balken.localScale = new Vector3(0.58f * anteil, 0.035f, 0.01f);
            m_Balken.localPosition = new Vector3(-0.29f * (1f - anteil), 0f, -0.006f);
            DuellFx.Faerben(m_BalkenRenderer, Color.Lerp(new Color(0.9f, 0.15f, 0.1f, 0.95f), new Color(1f, 0.55f, 0.15f, 0.95f), anteil));
        }

        public void Ausholen(bool rechts, float dauer) { m_RechteFaust = rechts; m_Ausholen = dauer; m_Schlag = 0f; }
        public void Schlagen() { m_Ausholen = 0f; m_Schlag = 0.3f; }
        public void Getroffen() { m_Ruck = 0.25f; m_Blitz = 0.12f; }

        void Update()
        {
            if (Zerfallen) return;
            var dt = Time.deltaTime;
            var t = Time.time;

            // zum Spieler drehen (nur um die Hochachse)
            if (Ziel != null)
            {
                var zu = Ziel.position - transform.position; zu.y = 0f;
                if (zu.sqrMagnitude > 1e-4f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(zu), 1f - Mathf.Exp(-6f * dt));
            }

            m_Ruck = Mathf.Max(0f, m_Ruck - dt);
            var ruck = m_Ruck > 0f ? Random.insideUnitSphere * 0.04f * (m_Ruck / 0.25f) + Vector3.back * 0.08f * (m_Ruck / 0.25f) : Vector3.zero;
            m_Koerper.localPosition = new Vector3(0f, k_Hoehe + Mathf.Sin(t * 1.8f) * 0.03f, 0f) + ruck;

            foreach (var (b, ruhe, phase) in m_Brocken)
                b.localPosition = ruhe + new Vector3(Mathf.Sin(t * 1.3f + phase), Mathf.Sin(t * 1.7f + phase * 2f), Mathf.Cos(t * 1.1f + phase)) * 0.008f;

            // Fäuste: Ruhe, Ausholen (nach hinten oben), Schlag (nach vorn)
            var faust = m_RechteFaust ? m_FaustR : m_FaustL;
            var andere = m_RechteFaust ? m_FaustL : m_FaustR;
            var ruheF = m_RechteFaust ? m_FaustRRuhe : m_FaustLRuhe;
            var ruheA = m_RechteFaust ? m_FaustLRuhe : m_FaustRRuhe;
            Vector3 ziel;
            if (m_Ausholen > 0f) { m_Ausholen -= dt; ziel = ruheF + new Vector3(0f, 0.22f, -0.2f); }
            else if (m_Schlag > 0f) { m_Schlag -= dt; ziel = ruheF + new Vector3(-Mathf.Sign(ruheF.x) * 0.2f, 0.12f, 0.45f); }
            else ziel = ruheF;
            faust.localPosition = Vector3.Lerp(faust.localPosition, ziel + Vector3.up * Mathf.Sin(t * 2.3f) * 0.02f, 1f - Mathf.Exp(-14f * dt));
            andere.localPosition = Vector3.Lerp(andere.localPosition, ruheA + Vector3.up * Mathf.Sin(t * 2.1f + 1f) * 0.02f, 1f - Mathf.Exp(-10f * dt));

            // Kern glüht beim Ausholen auf, Blitz bei Treffer
            m_Blitz = Mathf.Max(0f, m_Blitz - dt);
            if (m_Kernlicht != null) m_Kernlicht.intensity = (m_Ausholen > 0f ? 3f : 1.6f) + Mathf.Sin(t * 9f) * 0.2f;
            var farbe = m_Blitz > 0f ? Color.white : new Color(0.62f, 0.56f, 0.5f);
            foreach (var r in m_Renderer) DuellFx.Faerben(r, farbe);
        }

        // Besiegt: alle Brocken fallen mit Physik auseinander, der Kern erlischt.
        public void Zerfalle()
        {
            if (Zerfallen) return;
            Zerfallen = true;
            var alle = new List<Transform> { m_FaustL, m_FaustR, m_Kopf };
            foreach (var (b, _, _) in m_Brocken) if (b != m_Kopf) alle.Add(b);
            foreach (var b in alle)
            {
                b.SetParent(transform, true);
                var rb = b.gameObject.AddComponent<Rigidbody>();
                rb.mass = 2f;
                rb.linearVelocity = (b.position - m_Koerper.position).normalized * 1.5f + Vector3.up;
                rb.angularVelocity = Random.insideUnitSphere * 4f;
            }
            if (m_Kern != null) Destroy(m_Kern.gameObject);
            DuellFx.FeuerEinschlag(m_Koerper.position, 0.4f);
        }
    }
}
