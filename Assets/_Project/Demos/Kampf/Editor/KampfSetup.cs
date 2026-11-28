using CardboardXR.Demos;
using CardboardXR.Demos.Kampf;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectBootstrap
{
    // Monsterkampf: Eintrag in der App-Bibliothek und die Startszene. Legt die Materialien der Figuren
    // (Anime-Shader Kampf/Toon), der Effekte (URP Particles Unlit mit den Flipbooks aus Fx/), des
    // Trainers und des Stadions an, dazu den leeren Arena-Anker, den der Placer auf den Boden stellt.
    // Was das Spiel zur Laufzeit per Name lädt, liegt in Resources/KampfRes.
    class KampfSetup : DemoSetup
    {
        const string LitShaderName = "Universal Render Pipeline/Lit";
        const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";
        const string UnlitShaderName = "Universal Render Pipeline/Unlit";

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
            var toon = AssetDatabase.LoadAssetAtPath<Shader>($"{folder}/Shader/KampfToon.shader");
            // Monster im Anime-Look: Randlicht in ihrer Elementfarbe, dunkler Umriss
            var echseMat = Toon(toon, "Echse", $"{folder}/Modelle/Echse_Farbe.png", Color.white, new Color(0.62f, 0.45f, 0.5f), new Color(1f, 0.55f, 0.15f, 0.8f), 0.003f, $"{folder}/Echse.mat");
            var schildMat = Toon(toon, "Schildkroete", $"{folder}/Modelle/Schildkroete_Farbe.png", Color.white, new Color(0.5f, 0.55f, 0.68f), new Color(0.3f, 0.8f, 1f, 0.8f), 0.003f, $"{folder}/Schildkroete.mat");
            BaueLaufzeitMaterialien(folder, lit, toon);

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

        // Materialien, die das Spiel zur Laufzeit aus Resources/KampfRes lädt: Effekte, Trainer, Stadion
        static void BaueLaufzeitMaterialien(string folder, Shader lit, Shader toon)
        {
            var res = $"{folder}/Resources/KampfRes";
            var teilchen = Shader.Find(ParticleShaderName);
            var unlit = Shader.Find(UnlitShaderName);

            // Effekte: Lichthof und Funke (Kenney, CC0), Ring und Krallenspur aus dem Code
            Partikel(teilchen, "Lichthof", $"{folder}/Fx/Flare.png", true, res);
            Partikel(teilchen, "Funke", $"{folder}/Fx/Funke.png", true, res);
            Leuchtflaeche(unlit, "LichthofFlaeche", AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Fx/Flare.png"), Color.white, res);
            Leuchtflaeche(unlit, "Ring", StereoBuilder.SaveAsset(RingTextur(), $"{res}/RingTextur.asset"), Color.white, res);
            Leuchtflaeche(unlit, "Klaue", StereoBuilder.SaveAsset(KlauenTextur(), $"{res}/KlauenTextur.asset"), Color.white, res);

            // Trainer: blaue Jacke (Wasser-Trainer), dunkle Hose, silberner Gürtel
            Toon(toon, "Haut", $"{folder}/Modelle/Trainer_Haut.png", Color.white, new Color(0.62f, 0.45f, 0.45f), new Color(0.4f, 0.8f, 1f, 0.4f), 0.0045f, $"{res}/TrainerHaut.mat");
            Toon(toon, "Haare", $"{folder}/Modelle/Trainer_Haare.png", new Color(0.1f, 0.12f, 0.2f), new Color(0.45f, 0.45f, 0.6f), new Color(0.4f, 0.8f, 1f, 0.45f), 0.0045f, $"{res}/TrainerHaare.mat");
            Toon(toon, "Augen", $"{folder}/Modelle/Trainer_Augen.png", Color.white, new Color(0.8f, 0.8f, 0.8f), new Color(0f, 0f, 0f, 0f), 0f, $"{res}/TrainerAugen.mat");
            Toon(toon, "Jacke", null, new Color(0.1f, 0.38f, 0.85f), new Color(0.45f, 0.45f, 0.65f), new Color(0.5f, 0.85f, 1f, 0.6f), 0.0045f, $"{res}/TrainerJacke.mat");
            Toon(toon, "Hose", null, new Color(0.12f, 0.13f, 0.2f), new Color(0.55f, 0.55f, 0.7f), new Color(0.4f, 0.7f, 1f, 0.4f), 0.0045f, $"{res}/TrainerHose.mat");
            Toon(toon, "Guertel", null, new Color(0.85f, 0.88f, 0.95f), new Color(0.6f, 0.6f, 0.7f), new Color(0.6f, 0.9f, 1f, 0.5f), 0.0045f, $"{res}/TrainerGuertel.mat");

            // Stadion
            var himmel = new Material(unlit) { name = "Himmel" };
            himmel.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{res}/Arena/Himmel.png"));
            himmel.SetColor("_BaseColor", Color.white);
            himmel.SetFloat("_Cull", 0f);
            StereoBuilder.SaveAsset(himmel, $"{res}/Himmel.mat");
            Flach(lit, "Rasen", null, new Color(0.13f, 0.28f, 0.09f), 1f, res);
            Flach(lit, "Feld", AssetDatabase.LoadAssetAtPath<Texture2D>($"{res}/Arena/Feld.png"), Color.white, 1f, res);
            var beton = Flach(lit, "Beton", AssetDatabase.LoadAssetAtPath<Texture2D>($"{res}/Arena/Beton.png"), Color.white, 1f, res);
            // leicht selbstleuchtend, damit Tribünen im Gegenlicht nicht schwarz werden
            beton.EnableKeyword("_EMISSION");
            beton.SetColor("_EmissionColor", new Color(0.22f, 0.22f, 0.26f));
            beton.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{res}/Arena/Beton.png"));
            beton.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(beton);
            Flach(lit, "Mast", null, new Color(0.22f, 0.23f, 0.26f), 1f, res);
            var publikum = new Material(AssetDatabase.LoadAssetAtPath<Shader>($"{folder}/Shader/KampfPublikum.shader")) { name = "Publikum" };
            publikum.SetFloat("_Hoehe", 0.6f);
            StereoBuilder.SaveAsset(publikum, $"{res}/Publikum.mat");
            Leuchtfarbe(unlit, "BandeFeuer", new Color(1f, 0.45f, 0.08f), res);
            Leuchtfarbe(unlit, "BandeWasser", new Color(0.15f, 0.55f, 1f), res);
            Leuchtfarbe(unlit, "Scheinwerfer", new Color(1f, 0.97f, 0.85f), res);
            Leuchtflaeche(unlit, "Flutlicht", AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Fx/Flare.png"), new Color(1f, 0.9f, 0.7f, 0.9f), res);
        }

        static Material Toon(Shader shader, string name, string textur, Color toenung, Color schatten, Color rand, float umriss, string pfad)
        {
            var m = new Material(shader) { name = name };
            if (textur != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textur));
            m.SetColor("_BaseColor", toenung);
            m.SetColor("_ShadeColor", schatten);
            m.SetColor("_RimColor", rand);
            m.SetFloat("_OutlineWidth", umriss);
            return StereoBuilder.SaveAsset(m, pfad);
        }

        static Material Flach(Shader lit, string name, Texture2D textur, Color farbe, float glanz, string folder)
        {
            var m = new Material(lit) { name = name };
            if (textur != null) m.SetTexture("_BaseMap", textur);
            m.SetColor("_BaseColor", farbe);
            m.SetFloat("_Smoothness", 0.1f);
            m.SetFloat("_Metallic", 0f);
            return StereoBuilder.SaveAsset(m, $"{folder}/{name}.mat");
        }

        // Unbeleuchtet und deckend in kräftiger Farbe (Banden, Scheinwerfer)
        static Material Leuchtfarbe(Shader unlit, string name, Color farbe, string folder)
        {
            var m = new Material(unlit) { name = name };
            m.SetColor("_BaseColor", farbe);
            return StereoBuilder.SaveAsset(m, $"{folder}/{name}.mat");
        }

        // Unbeleuchtet, additiv, für Flächen ohne Vertexfarben (Lichthöfe, Ringe, Krallenspuren)
        static Material Leuchtflaeche(Shader unlit, string name, Texture2D textur, Color farbe, string folder)
        {
            var m = new Material(unlit) { name = name };
            m.SetTexture("_BaseMap", textur);
            m.SetColor("_BaseColor", farbe);
            Durchsichtig(m, true);
            return StereoBuilder.SaveAsset(m, $"{folder}/{name}.mat");
        }

        static Texture2D RingTextur()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Ring", wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    var a = Mathf.Exp(-Mathf.Pow((d - 0.82f) / 0.07f, 2f)) + 0.25f * Mathf.Exp(-Mathf.Pow((d - 0.7f) / 0.15f, 2f));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
                }
            t.Apply(true);
            return t;
        }

        // Krallenspur: schmaler, spitz zulaufender Lichtstreif mit hellem Kern
        static Texture2D KlauenTextur()
        {
            const int w = 256, h = 64;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Klaue", wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var u = x / (w - 1f); var v = (y + 0.5f) / h - 0.5f;
                    var breite = 0.32f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.7f));
                    var a = Mathf.Clamp01(1f - Mathf.Abs(v) / Mathf.Max(breite, 1e-3f));
                    a = Mathf.Pow(a, 1.5f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply(true);
            return t;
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
            if (assetPath.Contains("/Fx/") || assetPath.EndsWith("Feld.png"))
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
            }
            ti.maxTextureSize = 2048;
        }
    }
}

#if UNITY_IOS
// Die Sprachbefehle brauchen die Erlaubnis zur Spracherkennung. Ohne diesen Text in der Info.plist
// beendet iOS die App beim ersten Zugriff.
static class KampfSprachRecht
{
    [UnityEditor.Callbacks.PostProcessBuild(210)]
    static void Nachher(UnityEditor.BuildTarget ziel, string pfad)
    {
        if (ziel != UnityEditor.BuildTarget.iOS) return;
        var plistPfad = System.IO.Path.Combine(pfad, "Info.plist");
        var plist = new UnityEditor.iOS.Xcode.PlistDocument();
        plist.ReadFromFile(plistPfad);
        plist.root.SetString("NSSpeechRecognitionUsageDescription", "Im Monsterkampf gibst du deinem Monster Befehle mit der Stimme, etwa „Feuer“ oder „Ausweichen“. Die Erkennung läuft auf dem iPhone.");
        if (!plist.root.values.ContainsKey("NSMicrophoneUsageDescription"))
            plist.root.SetString("NSMicrophoneUsageDescription", "Im Monsterkampf hört CardboardXR auf deine Befehle.");
        plist.WriteToFile(plistPfad);
    }
}
#endif
