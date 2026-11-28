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
            Description = "Feuer, Erde oder Blitz, eins gegen eins in deinem Zimmer. Jedes Element hat vier Techniken, ausgelöst mit dem Körper. Weich echt aus.",
            Tagline = "Bändige Feuer und Erde",
            Icon = "local_fire_department",
            Tint = new Color(0.95f, 0.35f, 0.10f),
            Requirements = new DemoRequirements { SixDof = Need.On, Passthrough = Need.On, Hands = Need.On },
        };

        public override void BuildScene(string folder)
        {
            // Fels mit echter Felsfoto-Textur und Normalenkarte (Poly Haven, cliff_side, CC0)
            var steinTextur = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Modelle/Fels_Farbe.jpg");
            var felsNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Modelle/Fels_Normal.jpg");
            var fels = new Material(Shader.Find(LitShaderName)) { name = "Fels" };
            fels.SetTexture("_BaseMap", steinTextur);
            fels.SetTextureScale("_BaseMap", new Vector2(1.5f, 1.5f));
            fels.SetColor("_BaseColor", Color.white);
            fels.SetFloat("_Smoothness", 0.18f);
            fels.SetTexture("_BumpMap", felsNormal);
            fels.SetFloat("_BumpScale", 1.3f);
            fels.EnableKeyword("_NORMALMAP");
            fels.SetFloat("_Metallic", 0f);
            StereoBuilder.SaveAsset(fels, $"{folder}/Fels.mat");

            // Durchscheinender Fels für die eigene Wand des Spielers
            var felsGlas = new Material(Shader.Find(LitShaderName)) { name = "Fels Glas" };
            felsGlas.SetTexture("_BaseMap", steinTextur);
            felsGlas.SetTexture("_BumpMap", felsNormal);
            felsGlas.EnableKeyword("_NORMALMAP");
            felsGlas.SetColor("_BaseColor", new Color(0.75f, 0.68f, 0.6f, 0.42f));
            felsGlas.SetFloat("_Smoothness", 0.2f);
            felsGlas.SetFloat("_Surface", 1f);
            felsGlas.SetFloat("_Blend", 0f);
            felsGlas.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            felsGlas.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            felsGlas.SetFloat("_ZWrite", 0f);
            felsGlas.SetOverrideTag("RenderType", "Transparent");
            felsGlas.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            felsGlas.renderQueue = (int)RenderQueue.Transparent;
            StereoBuilder.SaveAsset(felsGlas, $"{folder}/Fels Glas.mat");

            // Figur des Bändigers mit Anime-Shader
            var toon = AssetDatabase.LoadAssetAtPath<Shader>($"{folder}/Shader/DuellToon.shader");
            var haut = Toon(toon, "Haut", $"{folder}/Modelle/Haut_Farbe.png", Color.white, new Color(0.62f, 0.42f, 0.42f), new Color(1f, 0.55f, 0.25f, 0.55f), folder);
            var haare = Toon(toon, "Haare", $"{folder}/Modelle/Haare_Farbe.png", new Color(0.12f, 0.09f, 0.1f), new Color(0.5f, 0.4f, 0.5f), new Color(1f, 0.45f, 0.15f, 0.5f), folder);
            var augen = Toon(toon, "Augen", $"{folder}/Modelle/Augen_Farbe.png", Color.white, new Color(0.8f, 0.8f, 0.8f), new Color(0f, 0f, 0f, 0f), folder);
            var oberteil = Toon(toon, "Oberteil", null, new Color(0.78f, 0.12f, 0.08f), new Color(0.5f, 0.3f, 0.45f), new Color(1f, 0.6f, 0.2f, 0.7f), folder);
            var hose = Toon(toon, "Hose", null, new Color(0.16f, 0.14f, 0.18f), new Color(0.55f, 0.5f, 0.65f), new Color(1f, 0.5f, 0.2f, 0.45f), folder);
            var guertel = Toon(toon, "Guertel", null, new Color(1f, 0.7f, 0.2f), new Color(0.6f, 0.45f, 0.4f), new Color(1f, 0.85f, 0.4f, 0.6f), folder);

            // Spur und Ring: weiche Formen aus Code, additiv
            var spur = Partikel(teilchenShader(), "Spur", null, true, folder, Streifen(), "Streifen");
            var ring = Partikel(teilchenShader(), "Ring", null, true, folder, RingTextur(), "RingTextur");
            var glanz = Partikel(teilchenShader(), "Glanz", $"{folder}/Fx/Licht.png", true, folder);
            var funkenbild = Partikel(teilchenShader(), "Funkenbild", $"{folder}/Fx/Funke.png", true, folder);
            var ausbruch = Partikel(teilchenShader(), "Ausbruch", $"{folder}/Fx/Ausbruch.png", true, folder);
            var brandfleck = Partikel(teilchenShader(), "Brandfleck", $"{folder}/Fx/Brandfleck.png", false, folder);
            var holo = Partikel(teilchenShader(), "Holo", null, true, folder, Weiss(), "Weiss");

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

            // Alle Materialien und die Figur in einem Asset, das auch die VR-Arena nutzt
            var assets = ScriptableObject.CreateInstance<DuellAssets>();
            assets.name = "Duell Assets";
            assets.Fels = fels; assets.FelsGlas = felsGlas; assets.Leuchten = leuchten; assets.Flaeche = flaeche;
            assets.Flamme = flamme; assets.FlammeHell = flammeHell; assets.Rauch = rauch; assets.Glut = glut; assets.Punkt = punkt;
            assets.Spur = spur; assets.Ring = ring; assets.Glanz = glanz; assets.Funkenbild = funkenbild; assets.Ausbruch = ausbruch;
            assets.Brandfleck = brandfleck; assets.Holo = holo;
            assets.Figur = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/Modelle/Baendiger.fbx");
            assets.MusikArena = AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/Musik/Kampf_Arena.mp3");
            assets.MusikDuell = AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/Musik/Kampf_Duell.mp3");
            assets.Haut = haut; assets.Haare = haare; assets.Augen = augen; assets.Oberteil = oberteil; assets.Hose = hose; assets.Guertel = guertel;
            var gespeichert = StereoBuilder.SaveAsset(assets, $"{folder}/Duell Assets.asset");

            var demo = new GameObject("Duell Demo").AddComponent<DuellDemo>();
            var so = new SerializedObject(demo);
            so.FindProperty("m_Anker").objectReferenceValue = ankerPrefab;
            so.FindProperty("m_Assets").objectReferenceValue = gespeichert;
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

        static Shader teilchenShader() => Shader.Find(ParticleShaderName);

        static Material Toon(Shader shader, string name, string textur, Color toenung, Color schatten, Color rand, string folder)
        {
            var m = new Material(shader) { name = name };
            if (textur != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textur));
            m.SetColor("_BaseColor", toenung);
            m.SetColor("_ShadeColor", schatten);
            m.SetColor("_RimColor", rand);
            m.SetFloat("_OutlineWidth", name == "Augen" ? 0f : 0.0045f);
            return StereoBuilder.SaveAsset(m, $"{folder}/Figur {name}.mat");
        }

        // Reines Weiß für Hologramm-Flächen.
        static Texture2D Weiss()
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "Weiss" };
            for (var y = 0; y < 4; y++) for (var x = 0; x < 4; x++) t.SetPixel(x, y, Color.white);
            t.Apply();
            return t;
        }

        // Weißer Streifen, der zu den Rändern weich ausläuft: für Leuchtspuren.
        static Texture2D Streifen()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Streifen", wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var d = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
                    var a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply(true);
            return t;
        }

        // Ring mit hellem Innenrand und weichem Auslauf: für Druckwellen.
        static Texture2D RingTextur()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "RingTextur", wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    var a = d > 1f ? 0f : Mathf.Exp(-Mathf.Pow((d - 0.86f) / 0.07f, 2f)) + 0.15f * Mathf.Clamp01((d - 0.5f) / 0.36f) * (d < 0.86f ? 1f : 0f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
                }
            t.Apply(true);
            return t;
        }

        static Material Partikel(Shader shader, string name, string textur, bool additiv, string folder, Texture2D eigene = null, string eigenerName = null)
        {
            var m = new Material(shader) { name = name };
            if (textur != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textur));
            else if (eigene != null) m.SetTexture("_BaseMap", StereoBuilder.SaveAsset(eigene, $"{folder}/{eigenerName}.asset"));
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

    // Figur des Bändigers: Legacy-Animationen, die das Spiel per Name abspielt, keine Materialien aus der
    // Datei. Flipbooks durchsichtig und ohne Wiederholung am Rand, Normalenkarte als solche.
    class DuellImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("/Demos/Duell/Modelle/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.importAnimation = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.globalScale = 1f;
        }

        // Musik gestreamt und als Vorbis, damit die App klein bleibt
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Demos/Duell/Musik/")) return;
            var ai = (AudioImporter)assetImporter;
            var st = ai.defaultSampleSettings;
            st.loadType = AudioClipLoadType.Streaming;
            st.compressionFormat = AudioCompressionFormat.Vorbis;
            st.quality = 0.5f;
            ai.defaultSampleSettings = st;
        }

        void OnPreprocessTexture()
        {
            if (assetPath.Contains("/Demos/Duell/Modelle/") && assetPath.Contains("_Normal."))
                ((TextureImporter)assetImporter).textureType = TextureImporterType.NormalMap;
            if (!assetPath.Contains("/Demos/Duell/Fx/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
        }
    }
}
