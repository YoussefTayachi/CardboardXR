using CardboardXR.Demos;
using CardboardXR.Demos.Duell;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectBootstrap
{
    // Elementduell: Eintrag in der App-Bibliothek und die Startszene. Legt die Materialien im Demo-Ordner
    // an (Fels als URP Lit mit Steintextur aus Rauschen, Leuchten und Flächen als Unlit, Feuer, Rauch und
    // Glut als URP Particles Unlit mit den Flipbooks aus Fx/), dazu den leeren Anker, den der Placer setzt.
    class DuellSetup : DemoSetup
    {
        const string LitShaderName = "Universal Render Pipeline/Lit";
        const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";

        public override string Name => "Duell";
        public override int Order => 70;

        public override DemoCatalog.Entry Entry => new()
        {
            Id = "duell",
            Title = "Elementduell",
            Description = "Feuer und Erde, eins gegen eins in deinem Zimmer. Schnipsen entzündet Feuer, Stampfen hebt Felsen, offene Hand baut eine Wand. Weich mit dem Körper aus.",
            Tagline = "Bändige Feuer und Erde",
            Icon = "local_fire_department",
            Tint = new Color(0.95f, 0.35f, 0.10f),
            Requirements = new DemoRequirements { SixDof = Need.On, Passthrough = Need.On, Hands = Need.On },
        };

        public override void BuildScene(string folder)
        {
            var steinTextur = StereoBuilder.SaveAsset(Steintextur(), $"{folder}/Stein.asset");
            var fels = new Material(Shader.Find(LitShaderName)) { name = "Fels" };
            fels.SetTexture("_BaseMap", steinTextur);
            fels.SetColor("_BaseColor", Color.white);
            fels.SetFloat("_Smoothness", 0.12f);
            fels.SetFloat("_Metallic", 0f);
            StereoBuilder.SaveAsset(fels, $"{folder}/Fels.mat");

            var leuchten = new Material(DemoAssets.Unlit) { name = "Leuchten" };
            leuchten.SetColor("_BaseColor", new Color(1f, 0.6f, 0.2f));
            StereoBuilder.SaveAsset(leuchten, $"{folder}/Leuchten.mat");

            var flaeche = new Material(DemoAssets.Unlit) { name = "Flaeche" };
            Durchsichtig(flaeche, false);
            StereoBuilder.SaveAsset(flaeche, $"{folder}/Flaeche.mat");

            var teilchen = Shader.Find(ParticleShaderName);
            var flammeHell = Partikel(teilchen, "Flamme hell", $"{folder}/Fx/Flamme.png", true, folder);
            var flamme = Partikel(teilchen, "Flamme", $"{folder}/Fx/Flamme.png", false, folder);
            var rauch = Partikel(teilchen, "Rauch", $"{folder}/Fx/Rauch.png", false, folder);
            var glut = Partikel(teilchen, "Glut", $"{folder}/Fx/Glut.png", true, folder);
            var punkt = Partikel(teilchen, "Punkt", null, true, folder);

            var anker = new GameObject("Duell Anker");
            var ankerPrefab = PrefabUtility.SaveAsPrefabAsset(anker, $"{folder}/Duell Anker.prefab");
            Object.DestroyImmediate(anker);

            var demo = new GameObject("Duell Demo").AddComponent<DuellDemo>();
            var so = new SerializedObject(demo);
            so.FindProperty("m_Anker").objectReferenceValue = ankerPrefab;
            so.FindProperty("m_Fels").objectReferenceValue = fels;
            so.FindProperty("m_Leuchten").objectReferenceValue = leuchten;
            so.FindProperty("m_Flaeche").objectReferenceValue = flaeche;
            so.FindProperty("m_Flamme").objectReferenceValue = flamme;
            so.FindProperty("m_FlammeHell").objectReferenceValue = flammeHell;
            so.FindProperty("m_Rauch").objectReferenceValue = rauch;
            so.FindProperty("m_Glut").objectReferenceValue = glut;
            so.FindProperty("m_Punkt").objectReferenceValue = punkt;
            so.ApplyModifiedPropertiesWithoutUndo();

            // In VR (ohne Kamerabild) ein dunkler Boden mit Raster für Raum und Maßstab.
            var environment = DemoAssets.Environment();
            var grid = StereoBuilder.SaveAsset(DemoAssets.CreateGridTexture(), $"{folder}/Grid.asset");
            const float floorSize = 30f;
            DemoAssets.Floor(environment.transform,
                StereoBuilder.CreateMaterial("Duell Boden", DemoAssets.Unlit, Color.white, grid, floorSize / 0.5f, folder), floorSize);
        }

        // Grauer Stein mit hellen und dunklen Flecken und feinen dunklen Adern.
        static Texture2D Steintextur()
        {
            const int n = 256;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Stein", wrapMode = TextureWrapMode.Repeat };
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    var grob = Kachel(u, v, 4f, 0f);
                    var fein = Kachel(u, v, 16f, 3.3f);
                    var ader = Mathf.Abs(Kachel(u, v, 6f, 7.7f) - 0.5f);
                    var hell = 0.42f + 0.28f * grob + 0.14f * fein - (ader < 0.025f ? 0.2f : 0f);
                    t.SetPixel(x, y, new Color(hell * 1.02f, hell * 0.95f, hell * 0.88f, 1f));
                }
            t.Apply(true);
            return t;
        }

        // Kachelbares Rauschen: vier Perlin-Abfragen über die Ränder gemischt.
        static float Kachel(float u, float v, float f, float s)
        {
            float P(float a, float b) => Mathf.PerlinNoise(a * f + s, b * f + s);
            return P(u, v) * (1 - u) * (1 - v) + P(u + 1, v) * u * (1 - v) + P(u, v + 1) * (1 - u) * v + P(u + 1, v + 1) * u * v;
        }

        static Material Partikel(Shader shader, string name, string textur, bool additiv, string folder)
        {
            var m = new Material(shader) { name = name };
            if (textur != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textur));
            else m.SetTexture("_BaseMap", StereoBuilder.SaveAsset(WeicherPunkt(), $"{folder}/Punkt.asset"));
            m.SetColor("_BaseColor", Color.white);
            Durchsichtig(m, additiv);
            return StereoBuilder.SaveAsset(m, $"{folder}/{name}.mat");
        }

        // Durchsichtig, wie es URPs Materialinspektor setzt: Alpha-Mischung oder additiv.
        static void Durchsichtig(Material m, bool additiv)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additiv ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additiv ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additiv ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
        }

        static Texture2D WeicherPunkt()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Punkt", wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    var a = Mathf.Clamp01(1f - d); a *= a;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply(true);
            return t;
        }
    }

    // Flipbooks im Duell-Ordner: durchsichtig und ohne Wiederholung am Rand.
    class DuellImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Demos/Duell/Fx/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
        }
    }
}
