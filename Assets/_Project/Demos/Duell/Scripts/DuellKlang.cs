using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Klänge aus Code, nichts zum Herunterladen. Jeder eigene Ton sperrt kurz die Schnipsen-Erkennung,
    // damit das Mikrofon nicht auf den Lautsprecher hört.
    public static class DuellKlang
    {
        const int k_Rate = 44100;
        public static AudioClip Zuenden, Fauchen, Grollen, Krachen, Einschlag, Treffer, Sieg, Bruellen, Blitzknall, Donner, Menge, Jubel, Aufladen, Wusch, Sturm, Glocke;
        public static float StilleBis;   // bis dahin zählt kein Knall im Mikrofon

        public static void Erzeugen()
        {
            if (Zuenden != null) return;
            Zuenden = Rauschen("Zuenden", 0.28f, 0.004f, 6f, 0.15f, 0.55f, 11);
            Fauchen = Rauschen("Fauchen", 0.7f, 0.12f, 3f, 0.08f, 0.6f, 12);
            Grollen = Tief("Grollen", 0.9f, 55f, 0.45f);
            Krachen = Schichten("Krachen", 0.6f, 70f, 0.9f, 0.35f, 21);
            Einschlag = Schichten("Einschlag", 0.55f, 95f, 0.7f, 0.12f, 22);
            Treffer = Tief("Treffer", 0.25f, 110f, 0.9f);
            Sieg = Klingeln("Sieg");
            Bruellen = Gebruell("Bruellen");
            Blitzknall = Rauschen("Blitzknall", 0.35f, 0.001f, 9f, 0.9f, 0.7f, 31);
            Donner = Gewitter("Donner");
            Menge = Rauschen("Menge", 4f, 0.5f, 0.0001f, 0.03f, 0.35f, 41);
            Jubel = Rauschen("Jubel", 1.6f, 0.25f, 2f, 0.06f, 0.6f, 42);
            Aufladen = Steigen("Aufladen");
            Wusch = Rauschen("Wusch", 0.45f, 0.12f, 4f, 0.35f, 0.7f, 71);
            Sturm = Heulen("Sturm");
            Glocke = Glockenklang("Glocke");
        }

        // Tiefes Grollen mit wanderndem Ton, wie das Brüllen eines Drachen.
        static AudioClip Gebruell(string name)
        {
            const float sekunden = 1.1f;
            var n = (int)(k_Rate * sekunden);
            var a = new float[n];
            var r = new System.Random(51);
            float tief = 0f, phase = 0f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)n;
                var hz = Mathf.Lerp(70f, 120f, Mathf.Sin(t * Mathf.PI)) * (1f + 0.15f * Mathf.Sin(i / (float)k_Rate * 40f));
                phase += 2f * Mathf.PI * hz / k_Rate;
                tief += ((float)(r.NextDouble() * 2.0 - 1.0) - tief) * 0.06f;
                var saege = (phase / (2f * Mathf.PI)) % 1f * 2f - 1f;
                var huelle = Mathf.Sin(t * Mathf.PI) * Mathf.Min(1f, t * 8f);
                a[i] = (saege * 0.35f + tief * 2.5f) * huelle * 0.8f;
            }
            return Clip(name, a);
        }

        // Aufladen: ein Ton, der eine Sekunde lang steigt und anschwillt, mit Flimmern.
        static AudioClip Steigen(string name)
        {
            const float sekunden = 1f;
            var n = (int)(k_Rate * sekunden);
            var a = new float[n];
            var r = new System.Random(81);
            float phase = 0f, tief = 0f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)n;
                phase += 2f * Mathf.PI * Mathf.Lerp(110f, 520f, t * t) / k_Rate;
                tief += ((float)(r.NextDouble() * 2.0 - 1.0) - tief) * 0.1f;
                var flimmern = 1f + 0.3f * Mathf.Sin(i / (float)k_Rate * 2f * Mathf.PI * Mathf.Lerp(6f, 30f, t));
                a[i] = (Mathf.Sin(phase) * 0.5f + tief * 1.5f) * t * t * flimmern * 0.8f;
            }
            return Clip(name, a);
        }

        // Donner: ein heller Knall, dann langes rollendes Grollen.
        static AudioClip Gewitter(string name)
        {
            const float sekunden = 2.2f;
            var n = (int)(k_Rate * sekunden);
            var a = new float[n];
            var r = new System.Random(61);
            float tief = 0f, sehrTief = 0f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)k_Rate;
                var x = (float)(r.NextDouble() * 2.0 - 1.0);
                tief += (x - tief) * 0.05f;
                sehrTief += (tief - sehrTief) * 0.05f;
                var knall = x * Mathf.Exp(-t / 0.02f);
                var rollen = sehrTief * 14f * Mathf.Exp(-t / 0.8f) * (0.6f + 0.4f * Mathf.Sin(t * 7f));
                a[i] = (knall * 0.9f + rollen) * 0.9f;
            }
            return Clip(name, a);
        }

        // Kampfmusik: läuft in Schleife, blendet weich ein und aus. Leiser als die Effekte, damit Angriffe
        // herausstechen; das Mikrofon unterscheidet Schnipser an der Helligkeit (DuellGesten).
        public static AudioSource Musik(AudioClip clip, Transform an, float lautstaerke)
        {
            if (clip == null) return null;
            var q = an.gameObject.AddComponent<AudioSource>();
            q.clip = clip; q.loop = true; q.volume = 0f; q.spatialBlend = 0f; q.priority = 0;
            q.Play();
            var b = an.gameObject.AddComponent<Blende>();
            b.Quelle = q; b.Ziel = lautstaerke;
            return q;
        }

        // Läuft in Schleife (Zuschauermenge), sperrt das Mikrofon nicht: dumpf und leise genug.
        public static AudioSource Schleife(AudioClip clip, Transform an, float lautstaerke)
        {
            var q = an.gameObject.AddComponent<AudioSource>();
            q.clip = clip; q.loop = true; q.volume = lautstaerke; q.spatialBlend = 0f;
            q.Play();
            return q;
        }

        public static void Spielen(AudioClip clip, Vector3 pos, float lautstaerke = 1f, bool sperrt = true)
        {
            if (clip == null) return;
            var go = new GameObject("Klang " + clip.name);
            go.transform.position = pos;
            var q = go.AddComponent<AudioSource>();
            q.clip = clip; q.volume = lautstaerke; q.spatialBlend = 0.85f; q.minDistance = 1.5f; q.maxDistance = 12f;
            q.dopplerLevel = 0f;
            q.pitch = Random.Range(0.9f, 1.1f);
            q.Play();
            Object.Destroy(go, clip.length + 0.1f);
            if (sperrt) StilleBis = Mathf.Max(StilleBis, Time.time + Mathf.Min(clip.length + 0.1f, 0.7f));
        }

        // Gefiltertes Rauschen: anstieg in s, abfall als Exponent, glatt 0 bis 1 (1 ist hell, klein ist dumpf).
        static AudioClip Rauschen(string name, float sekunden, float anstieg, float abfall, float glatt, float staerke, int saat)
        {
            var n = (int)(k_Rate * sekunden);
            var a = new float[n];
            var r = new System.Random(saat);
            var tief = 0f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)k_Rate;
                var x = (float)(r.NextDouble() * 2.0 - 1.0);
                tief += (x - tief) * glatt;
                var huelle = Mathf.Min(1f, t / Mathf.Max(anstieg, 1e-4f)) * Mathf.Exp(-abfall * t / sekunden);
                a[i] = tief * huelle * staerke * 3f;
            }
            return Clip(name, a);
        }

        static AudioClip Tief(string name, float sekunden, float hz, float staerke)
        {
            var n = (int)(k_Rate * sekunden);
            var a = new float[n];
            var r = new System.Random(5);
            var tief = 0f;
            var phase = 0.0;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)n;
                phase += 2.0 * System.Math.PI * hz * (1f - 0.4f * t) / k_Rate;
                tief += ((float)(r.NextDouble() * 2.0 - 1.0) - tief) * 0.02f;
                var huelle = Mathf.Min(1f, i / 400f) * Mathf.Exp(-4f * t);
                a[i] = ((float)System.Math.Sin(phase) * 0.7f + tief * 4f) * huelle * staerke;
            }
            return Clip(name, a);
        }

        // Einschlag in drei Schichten: ein heller Knack (15 ms), ein tiefer Körper, der nach unten
        // fällt, und ein rauer Nachhall mit Geröll-Knistern.
        static AudioClip Schichten(string name, float sekunden, float hz, float staerke, float geroell, int saat)
        {
            var n = (int)(k_Rate * sekunden);
            var a = new float[n];
            var r = new System.Random(saat);
            float tief = 0f, phase = 0f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)k_Rate;
                var x = (float)(r.NextDouble() * 2.0 - 1.0);
                var knack = x * Mathf.Exp(-t / 0.006f) * 1.2f;
                phase += 2f * Mathf.PI * hz * Mathf.Lerp(1.6f, 0.6f, Mathf.Clamp01(t / 0.25f)) / k_Rate;
                var koerper = Mathf.Sin(phase) * Mathf.Exp(-t / 0.12f) * 0.9f;
                tief += (x - tief) * 0.08f;
                var hall = tief * 3f * Mathf.Exp(-t / 0.18f) * Mathf.Min(1f, t / 0.01f);
                var korn = r.NextDouble() < 0.002 * Mathf.Exp(-t / 0.2f) * 60.0 * geroell ? x * 0.8f : 0f;
                a[i] = (knack + koerper + hall * 0.7f + korn) * staerke;
            }
            return Clip(name, a);
        }

        static AudioClip Knacks(string name, float sekunden, float staerke)
        {
            var n = (int)(k_Rate * sekunden);
            var a = new float[n];
            var r = new System.Random(9);
            var tief = 0f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)n;
                var x = (float)(r.NextDouble() * 2.0 - 1.0);
                tief += (x - tief) * 0.25f;
                var ton = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 40f, t) * i / k_Rate);
                a[i] = (tief * Mathf.Exp(-14f * t) * 1.5f + ton * Mathf.Exp(-6f * t) * 0.8f) * staerke;
            }
            return Clip(name, a);
        }

        static AudioClip Klingeln(string name)
        {
            const float sekunden = 1.2f;
            var n = (int)(k_Rate * sekunden);
            var a = new float[n];
            float[] toene = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)k_Rate;
                var s = 0f;
                for (var k = 0; k < toene.Length; k++)
                {
                    var ab = t - k * 0.12f;
                    if (ab < 0f) continue;
                    s += Mathf.Sin(2f * Mathf.PI * toene[k] * ab) * Mathf.Exp(-3f * ab) * 0.25f;
                }
                a[i] = s;
            }
            return Clip(name, a);
        }

        // Wind: Rauschen, dessen Helligkeit und Stärke langsam auf und ab wogt, mit einem pfeifenden Ton.
        static AudioClip Heulen(string name)
        {
            const float sekunden = 1.1f;
            var n = (int)(k_Rate * sekunden);
            var a = new float[n];
            var r = new System.Random(91);
            float tief = 0f, phase = 0f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)n;
                var hell = 0.04f + 0.1f * (0.5f + 0.5f * Mathf.Sin(t * 9f));
                tief += ((float)(r.NextDouble() * 2.0 - 1.0) - tief) * hell;
                phase += 2f * Mathf.PI * Mathf.Lerp(380f, 620f, Mathf.Sin(t * Mathf.PI)) / k_Rate;
                var huelle = Mathf.Sin(t * Mathf.PI) * Mathf.Min(1f, t * 6f);
                a[i] = (tief * 2.4f + Mathf.Sin(phase) * 0.06f) * huelle;
            }
            return Clip(name, a);
        }

        // Arkan: ein glasiger Glockenschlag mit unharmonischen Obertönen und leichtem Schweben.
        static AudioClip Glockenklang(string name)
        {
            const float sekunden = 1.3f;
            var n = (int)(k_Rate * sekunden);
            var a = new float[n];
            float[] verh = { 1f, 2.76f, 5.4f, 8.93f };
            float[] staerke = { 0.4f, 0.25f, 0.15f, 0.08f };
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)k_Rate;
                var s = 0f;
                for (var k = 0; k < verh.Length; k++)
                {
                    var hz = 440f * verh[k] * (1f + 0.003f * Mathf.Sin(t * 30f));
                    s += Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-(2.5f + k * 2f) * t) * staerke[k];
                }
                a[i] = s * Mathf.Min(1f, t * 400f);
            }
            return Clip(name, a);
        }

        static AudioClip Clip(string name, float[] proben)
        {
            for (var i = 0; i < proben.Length; i++) proben[i] = Mathf.Clamp(proben[i], -1f, 1f);
            var clip = AudioClip.Create(name, proben.Length, 1, k_Rate, false);
            clip.SetData(proben, 0);
            return clip;
        }
    }

    // Blendet eine Tonquelle weich auf ihre Ziel-Lautstärke; Ziel 0 und Weg: danach entfernen.
    public class Blende : MonoBehaviour
    {
        public AudioSource Quelle;
        public float Ziel = 0.3f;
        public bool Weg;

        void Update()
        {
            if (Quelle == null) { Destroy(this); return; }
            Quelle.volume = Mathf.MoveTowards(Quelle.volume, Ziel, Time.unscaledDeltaTime * 0.4f);
            if (Weg && Quelle.volume <= 0.001f) { Destroy(Quelle); Destroy(this); }
        }

        public static void Aus(AudioSource q)
        {
            if (q == null) return;
            var b = q.GetComponent<Blende>();
            if (b == null) { b = q.gameObject.AddComponent<Blende>(); b.Quelle = q; }
            b.Ziel = 0f; b.Weg = true;
        }
    }
}
