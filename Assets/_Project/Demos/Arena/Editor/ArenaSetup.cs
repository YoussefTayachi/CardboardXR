using CardboardXR.Demos;
using CardboardXR.Demos.Arena;
using CardboardXR.Demos.Duell;
using UnityEditor;
using UnityEngine;

namespace ProjectBootstrap
{
    // Arena: Eintrag in der App-Bibliothek und die Startszene. Volle VR ohne Kamerabild, mit 6DoF und
    // Händen. Nutzt die Effekte und die Figur des Duells (Duell Assets.asset) und legt eigene Materialien
    // für Boden, Stein, Himmel und Banner an.
    class ArenaSetup : DemoSetup
    {
        const string LitShaderName = "Universal Render Pipeline/Lit";
        const string UnlitShaderName = "Universal Render Pipeline/Unlit";

        public override string Name => "Arena";
        public override int Order => 80;

        public override DemoCatalog.Entry Entry => new()
        {
            Id = "arena",
            Title = "Elementarena",
            Description = "Volle VR: eine Arena mit Publikum. Feuer, Erde oder Blitz gegen den Computer oder einen Freund im selben WLAN. Weich mit dem Körper aus.",
            Tagline = "Kämpfe vor Publikum",
            Icon = "view_in_ar",
            Tint = new Color(0.35f, 0.55f, 1f),
            Requirements = new DemoRequirements { SixDof = Need.On, Passthrough = Need.Off, Hands = Need.On },
        };

        public override void BuildScene(string folder)
        {
            var boden = Lit("Arena Boden", $"{folder}/Texturen/Boden_Farbe.jpg", $"{folder}/Texturen/Boden_Normal.jpg", new Vector2(9f, 9f), 0.25f, folder);
            var stein = Lit("Arena Stein", $"{folder}/Texturen/Stein_Farbe.jpg", $"{folder}/Texturen/Stein_Normal.jpg", new Vector2(1f, 1f), 0.12f, folder);
            var banner = Lit("Arena Banner", null, null, Vector2.one, 0.3f, folder);
            banner.SetFloat("_Cull", 0f);

            var himmel = new Material(Shader.Find(UnlitShaderName)) { name = "Arena Himmel" };
            himmel.SetTexture("_BaseMap", StereoBuilder.SaveAsset(Himmelsverlauf(), $"{folder}/Himmel.asset"));
            himmel.SetColor("_BaseColor", Color.white);
            himmel.SetFloat("_Cull", 0f);
            himmel.renderQueue = 1000;
            StereoBuilder.SaveAsset(himmel, $"{folder}/Arena Himmel.mat");

            var demo = new GameObject("Arena Demo").AddComponent<ArenaDemo>();
            var so = new SerializedObject(demo);
            so.FindProperty("m_Assets").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DuellAssets>("Assets/_Project/Demos/Duell/Duell Assets.asset");
            so.FindProperty("m_Boden").objectReferenceValue = boden;
            so.FindProperty("m_Stein").objectReferenceValue = stein;
            so.FindProperty("m_Himmel").objectReferenceValue = himmel;
            so.FindProperty("m_Banner").objectReferenceValue = banner;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Material Lit(string name, string farbe, string normal, Vector2 kachel, float glanz, string folder)
        {
            var m = new Material(Shader.Find(LitShaderName)) { name = name };
            if (farbe != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(farbe));
            m.SetTextureScale("_BaseMap", kachel);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", glanz);
            if (normal != null)
            {
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
                m.EnableKeyword("_NORMALMAP");
            }
            return StereoBuilder.SaveAsset(m, $"{folder}/{name}.mat");
        }

        // Nachthimmel als Verlauf: oben tiefes Blau, am Horizont ein violetter Schein, dazu Sterne.
        // Auf eine Kugel gelegt läuft v von unten (0) nach oben (1).
        static Texture2D Himmelsverlauf()
        {
            const int b = 256, h = 256;
            var t = new Texture2D(b, h, TextureFormat.RGBA32, true) { name = "Himmel", wrapMode = TextureWrapMode.Repeat };
            var zufall = new System.Random(3);
            for (var y = 0; y < h; y++)
            {
                var v = y / (float)(h - 1);
                var oben = new Color(0.02f, 0.03f, 0.09f);
                var horizont = new Color(0.22f, 0.12f, 0.3f);
                var glut = new Color(0.55f, 0.25f, 0.2f);
                var c = v < 0.5f ? Color.Lerp(new Color(0.03f, 0.03f, 0.05f), glut, Mathf.Pow(v / 0.5f, 6f))
                    : Color.Lerp(Color.Lerp(glut, horizont, Mathf.Clamp01((v - 0.5f) / 0.06f)), oben, Mathf.Pow(Mathf.Clamp01((v - 0.5f) / 0.5f), 0.6f));
                for (var x = 0; x < b; x++)
                {
                    var p = c;
                    if (v > 0.56f && zufall.NextDouble() < 0.004) p = Color.Lerp(c, Color.white, 0.6f + (float)zufall.NextDouble() * 0.4f);
                    t.SetPixel(x, y, p);
                }
            }
            t.Apply(true);
            return t;
        }
    }

    class ArenaImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Demos/Arena/Texturen/")) return;
            var ti = (TextureImporter)assetImporter;
            if (assetPath.Contains("_Normal.")) ti.textureType = TextureImporterType.NormalMap;
            ti.maxTextureSize = 1024;
        }
    }

#if UNITY_IOS
    // Für das Spiel im WLAN fragt iOS nach dem lokalen Netzwerk; ohne diesen Text gibt es keine Erklärung.
    static class ArenaNetzRecht
    {
        [UnityEditor.Callbacks.PostProcessBuild(200)]
        static void Nachher(BuildTarget ziel, string pfad)
        {
            if (ziel != BuildTarget.iOS) return;
            var plistPfad = System.IO.Path.Combine(pfad, "Info.plist");
            var plist = new UnityEditor.iOS.Xcode.PlistDocument();
            plist.ReadFromFile(plistPfad);
            plist.root.SetString("NSLocalNetworkUsageDescription", "Für das Elementduell mit einem Freund im selben WLAN.");
            plist.WriteToFile(plistPfad);
        }
    }
#endif
}
