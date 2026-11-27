using CardboardXR.Demos;
using CardboardXR.Demos.Kampf;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectBootstrap
{
    // Monsterkampf: Eintrag in der App-Bibliothek und die Startszene. Legt die Materialien der Figuren
    // (URP Lit) und der Effekte (URP Particles Unlit mit den Flipbooks aus Fx/) im Demo-Ordner an,
    // dazu den leeren Arena-Anker, den der Placer auf den Boden stellt.
    class KampfSetup : DemoSetup
    {
        const string LitShaderName = "Universal Render Pipeline/Lit";
        const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";

        public override string Name => "Kampf";
        public override int Order => 60;

        public override DemoCatalog.Entry Entry => new()
        {
            Id = "kampf",
            Title = "Monsterkampf",
            Description = "Eine Feuer-Echse und eine Wasser-Schildkröte kämpfen auf deinem Boden. Zeig auf den Gegner für Flammenwurf, kratz nach unten, wisch zum Ausweichen.",
            Tagline = "Monster kämpfen in deinem Zimmer",
            Icon = "bolt",
            Tint = new Color(0.95f, 0.45f, 0.15f),
            Requirements = new DemoRequirements { SixDof = Need.On, Passthrough = Need.On, Hands = Need.On },
        };

        public override void BuildScene(string folder)
        {
            var lit = Shader.Find(LitShaderName);
            var echseMat = Figur(lit, "Echse", $"{folder}/Modelle/Echse_Farbe.png", null, 0.35f, folder);
            var schildMat = Figur(lit, "Schildkroete", $"{folder}/Modelle/Schildkroete_Farbe.png", $"{folder}/Modelle/Schildkroete_Normal.png", 0.45f, folder);

            var teilchen = Shader.Find(ParticleShaderName);
            var flammeHell = Partikel(teilchen, "Flamme hell", $"{folder}/Fx/Flamme.png", true, folder);
            var flamme = Partikel(teilchen, "Flamme", $"{folder}/Fx/Flamme.png", false, folder);
            var rauch = Partikel(teilchen, "Rauch", $"{folder}/Fx/Rauch.png", false, folder);
            var glut = Partikel(teilchen, "Glut", $"{folder}/Fx/Glut.png", true, folder);
            var gischt = Partikel(teilchen, "Gischt", $"{folder}/Fx/Gischt.png", false, folder);
            var punkt = Partikel(teilchen, "Punkt", null, true, folder);

            // Durchscheinende Flächen: Ansage-Ring, Arenarand, Lebensbalken. Die Farbe kommt per Block.
            var flaeche = new Material(DemoAssets.Unlit) { name = "Flaeche" };
            Durchsichtig(flaeche, false);
            StereoBuilder.SaveAsset(flaeche, $"{folder}/Flaeche.mat");

            var anker = new GameObject("Arena Anker");
            var ankerPrefab = PrefabUtility.SaveAsPrefabAsset(anker, $"{folder}/Arena Anker.prefab");
            Object.DestroyImmediate(anker);

            var demo = new GameObject("Kampf Demo").AddComponent<KampfDemo>();
            var so = new SerializedObject(demo);
            so.FindProperty("m_ArenaAnker").objectReferenceValue = ankerPrefab;
            so.FindProperty("m_Echse").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/Modelle/Echse.fbx");
            so.FindProperty("m_EchseMaterial").objectReferenceValue = echseMat;
            so.FindProperty("m_Schildkroete").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/Modelle/Schildkroete.fbx");
            so.FindProperty("m_SchildkroeteMaterial").objectReferenceValue = schildMat;
            so.FindProperty("m_FlammeHell").objectReferenceValue = flammeHell;
            so.FindProperty("m_Flamme").objectReferenceValue = flamme;
            so.FindProperty("m_Rauch").objectReferenceValue = rauch;
            so.FindProperty("m_Glut").objectReferenceValue = glut;
            so.FindProperty("m_Gischt").objectReferenceValue = gischt;
            so.FindProperty("m_Punkt").objectReferenceValue = punkt;
            so.FindProperty("m_Flaeche").objectReferenceValue = flaeche;
            so.FindProperty("m_Musik").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/Musik/Kampfmusik.wav");
            so.ApplyModifiedPropertiesWithoutUndo();

            // In VR (ohne Kamerabild) ein dunkler Boden mit Raster, damit man Raum und Maßstab sieht.
            var environment = DemoAssets.Environment();
            var grid = StereoBuilder.SaveAsset(DemoAssets.CreateGridTexture(), $"{folder}/Grid.asset");
            const float floorSize = 30f;
            DemoAssets.Floor(environment.transform,
                StereoBuilder.CreateMaterial("Kampf Boden", DemoAssets.Unlit, Color.white, grid, floorSize / 0.5f, folder), floorSize);
        }

        static Material Figur(Shader lit, string name, string farbe, string normalen, float glanz, string folder)
        {
            var m = new Material(lit) { name = name };
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(farbe));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", glanz);
            m.SetFloat("_Metallic", 0f);
            if (normalen != null)
            {
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalen));
                m.EnableKeyword("_NORMALMAP");
            }
            return StereoBuilder.SaveAsset(m, $"{folder}/{name}.mat");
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

    // Figuren aus Blender: Legacy-Animationen, die das Spiel per Name abspielt, keine Materialien aus
    // der Datei. Normalenkarten der Figuren und die Flipbooks werden passend importiert.
    class KampfImport : AssetPostprocessor
    {
        const string Ordner = "/Demos/Kampf/";

        // Musik als Vorbis, gestreamt statt ganz im Speicher
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains(Ordner)) return;
            var ai = (AudioImporter)assetImporter;
            var st = ai.defaultSampleSettings;
            st.loadType = AudioClipLoadType.Streaming;
            st.compressionFormat = AudioCompressionFormat.Vorbis;
            st.quality = 0.6f;
            ai.defaultSampleSettings = st;
        }

        void OnPreprocessModel()
        {
            if (!assetPath.Contains(Ordner)) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.importAnimation = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras = false;
            mi.importLights = false;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains(Ordner)) return;
            var ti = (TextureImporter)assetImporter;
            if (assetPath.EndsWith("_Normal.png")) ti.textureType = TextureImporterType.NormalMap;
            if (assetPath.Contains("/Fx/"))
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
            }
            ti.maxTextureSize = 2048;
        }
    }
}
