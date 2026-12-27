using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace ArtOfDeduction.EditorTools
{
    /// <summary>Rebuilds project settings, materials, prefabs and scenes from code, and makes the Windows build.</summary>
    public static class ProjectBuilder
    {
        public const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
        public const string MansionScenePath = "Assets/Scenes/BlackwoodMansion.unity";

        [MenuItem("Deduction/1. Build Project Content")]
        public static void BuildAll()
        {
            try
            {
                CreateFolders();
                ConfigureProject();
                ConfigureTextures();
                var mats = MaterialFactory.BuildAll();
                ConfigureModels(mats);
                ConfigureAudio();
                var db = CaseContentBuilder.Build();
                var audio = CaseContentBuilder.BuildAudio();
                SceneFactory.Build(db, audio);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuScenePath, true), new EditorBuildSettingsScene(MansionScenePath, true) };
                foreach (var leftover in new[] { "Assets/TutorialInfo", "Assets/Readme.asset", "Assets/Scenes/SampleScene.unity" }) AssetDatabase.DeleteAsset(leftover);
                AssetDatabase.SaveAssets();
                Debug.Log("AOD content build finished");
            }
            catch (Exception e) { Debug.LogError("AOD content build failed: " + e); }
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void CreateFolders()
        {
            foreach (var f in new[] { "Art/Materials", "Art/Lighting", "Prefabs/Player", "Prefabs/Environment", "Prefabs/Evidence", "Prefabs/UI", "Scenes", "ScriptableObjects" }) EnsureFolder("Assets/" + f);
        }

        static void ConfigureProject()
        {
            PlayerSettings.companyName = "Deduction Workshop";
            PlayerSettings.productName = "The Art of Deduction";
            PlayerSettings.bundleVersion = "1.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            const string source = "Assets/Settings/PC_RPAsset.asset";
            var levels = new[] { ("Low", 0.75f, 2048, 1, 25f), ("Medium", 0.9f, 4096, 1, 40f), ("High", 1f, 4096, 4, 50f) };
            var assets = new List<UniversalRenderPipelineAsset>();
            foreach (var l in levels)
            {
                string path = "Assets/Settings/Quality_" + l.Item1 + ".asset";
                if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path) == null) AssetDatabase.CopyAsset(source, path);
                var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                var so = new SerializedObject(a);
                so.FindProperty("m_RenderScale").floatValue = l.Item2;
                so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = l.Item3;
                so.FindProperty("m_MSAA").intValue = l.Item4;
                so.FindProperty("m_ShadowDistance").floatValue = l.Item5;
                so.FindProperty("m_AdditionalLightsShadowResolutionTierLow").intValue = l.Item1 == "Low" ? 128 : 256;
                so.FindProperty("m_AdditionalLightsShadowResolutionTierMedium").intValue = l.Item1 == "Low" ? 256 : 512;
                so.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = l.Item1 == "Low" ? 512 : 1024;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(a);
                assets.Add(a);
            }
            GraphicsSettings.defaultRenderPipeline = assets[2];

            var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var arr = q.FindProperty("m_QualitySettings");
            int pc = 0;
            for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == "PC") pc = i;
            if (arr.GetArrayElementAtIndex(0).FindPropertyRelative("name").stringValue != "Low")
            {
                if (pc != 0) arr.MoveArrayElement(pc, 0);
                while (arr.arraySize > 1) arr.DeleteArrayElementAtIndex(1);
                arr.InsertArrayElementAtIndex(0);
                arr.InsertArrayElementAtIndex(0);
            }
            for (int i = 0; i < 3; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = levels[i].Item1;
                e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i];
                e.FindPropertyRelative("vSyncCount").intValue = 1;
                e.FindPropertyRelative("anisotropicTextures").intValue = 2;
                var ex = e.FindPropertyRelative("excludedTargetPlatforms");
                if (ex != null) ex.ClearArray();
            }
            q.FindProperty("m_CurrentQuality").intValue = 2;
            var per = q.FindProperty("m_PerPlatformDefaultQuality");
            if (per != null) for (int i = 0; i < per.arraySize; i++) { var v = per.GetArrayElementAtIndex(i).FindPropertyRelative("second"); if (v != null) v.intValue = 2; }
            q.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.SetQualityLevel(2, true);
        }

        static void ConfigureTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Textures", "Assets/UI/Thumbnails", "Assets/UI/Textures" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                string n = Path.GetFileNameWithoutExtension(path);
                bool normal = n.EndsWith("_n") || n == "Drops_n";
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool clamp = n.StartsWith("Dial") || n.StartsWith("Thumb") || n == "Letter" || n == "Photo" || n == "Register" || n == "Statement" || n == "InkMark" || n == "Soft" || n == "Flame" || n == "Streak" || n == "Menu_Shade" || n.StartsWith("Carpet");
                bool alpha = n == "Menu_Shade" || n == "Letter" || n == "Soft" || n == "Flame" || n == "Streak";
                if (ti.textureType == type && ti.anisoLevel == 8 && ti.alphaIsTransparency == alpha) continue;
                ti.textureType = type;
                ti.anisoLevel = 8;
                ti.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.alphaIsTransparency = alpha;
                ti.mipmapEnabled = true;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
        }

        static void ConfigureModels(Dictionary<string, Material> mats)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mi = (ModelImporter)AssetImporter.GetAtPath(path);
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                mi.isReadable = false;
                mi.importTangents = ModelImporterTangents.CalculateMikk;
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<MeshRenderer>().SelectMany(r => r.sharedMaterials).Where(x => x != null).Select(x => x.name).Distinct().ToList())
                    if (mats.TryGetValue(m, out var mat)) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m), mat);
                    else Debug.LogWarning("AOD no material for " + m + " in " + path);
                mi.SaveAndReimport();
            }
        }

        static void ConfigureAudio()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ai = (AudioImporter)AssetImporter.GetAtPath(path);
                var s = ai.defaultSampleSettings;
                bool loop = path.EndsWith(".ogg");
                s.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                ai.defaultSampleSettings = s;
                ai.SaveAndReimport();
            }
        }

        // ---- running and building

        [MenuItem("Deduction/2. Play From Main Menu")]
        public static void PlayFromMenu()
        {
            if (EditorApplication.isPlaying) return;
            EditorSceneManager.OpenScene(MenuScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Deduction/3. Run Automated Playtest")]
        public static void RunPlaytest()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool("aod.playtest", true);
            EditorSceneManager.OpenScene(MenuScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Deduction/3b. Run Automated Playtest (Arabic)")]
        public static void RunPlaytestArabic()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool("aod.playtest.arabic", true);
            RunPlaytest();
        }

        [MenuItem("Deduction/4. Build Windows")]
        public static void BuildWindows() => Build("Builds/Windows/The Art of Deduction.exe", BuildOptions.None);

        [MenuItem("Deduction/5. Build Windows And Run")]
        public static void BuildWindowsAndRun() => Build("Builds/Windows/The Art of Deduction.exe", BuildOptions.AutoRunPlayer);

        [MenuItem("Deduction/Dev/Build Test Player And Run Playtest")]
        public static void BuildTestPlayer()
        {
            if (!Build("Builds/PlaytestDev/Playtest.exe", BuildOptions.Development)) return;
            var info = new System.Diagnostics.ProcessStartInfo(Path.GetFullPath("Builds/PlaytestDev/Playtest.exe"), "-playtest -screen-width 1600 -screen-height 900 -screen-fullscreen 0") { WorkingDirectory = Path.GetFullPath("Builds/PlaytestDev") };
            System.Diagnostics.Process.Start(info);
        }

        static bool Build(string output, BuildOptions options)
        {
            AssetDatabase.SaveAssets();
            PlayerSettings.bundleVersion = "1.1.0";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MenuScenePath, MansionScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = options
            });
            var s = report.summary;
            const string credits = "Assets/Credits and Licences.txt";
            if (s.result == BuildResult.Succeeded && File.Exists(credits)) File.Copy(credits, Path.Combine(Path.GetDirectoryName(output), "Credits and Licences.txt"), true);
            string line = "AOD build " + s.result + ": " + output + ", " + s.totalErrors + " errors, " + s.totalWarnings + " warnings, " + (s.totalSize / 1048576) + " MB, " + s.totalTime;
            if (s.result == BuildResult.Succeeded) Debug.Log(line); else Debug.LogError(line);
            return s.result == BuildResult.Succeeded;
        }
    }

    public static class MaterialFactory
    {
        static readonly Dictionary<string, Material> Made = new Dictionary<string, Material>();

        static Texture2D Tex(string n)
        {
            foreach (var ext in new[] { ".jpg", ".png" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/" + n + ext);
                if (t != null) return t;
            }
            return null;
        }

        static Material Make(string name, string shader = "Universal Render Pipeline/Lit")
        {
            string path = "Assets/Art/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find(shader);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            Made[name] = m;
            return m;
        }

        static Material Lit(string name, string tex, float smooth, float metal = 0f, string normal = null, float bump = 1f, Color? tint = null)
        {
            var m = Make(name);
            m.SetTexture("_BaseMap", tex == null ? null : Tex(tex));
            m.SetColor("_BaseColor", tint ?? Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            var n = normal == null ? null : Tex(normal);
            m.SetTexture("_BumpMap", n);
            m.SetFloat("_BumpScale", bump);
            if (n != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Glow(Material m, Color c, Texture2D map = null)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", c);
            if (map != null) m.SetTexture("_EmissionMap", map);
        }

        static void Transparent(Material m, bool additive = false)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static Color C(int r, int g, int b, float a = 1f) => new Color(r / 255f, g / 255f, b / 255f, a);

        public static Material Get(string name) => Made[name];

        public static Dictionary<string, Material> BuildAll()
        {
            Made.Clear();
            Lit("Wood_Dark", "Wood_Dark", 0.46f, 0f, "Wood_Dark_n", 0.5f);
            Lit("Wood_Mid", "Wood_Mid", 0.36f, 0f, "Wood_Mid_n", 0.5f);
            Lit("Floor_Parquet", "Floor_Parquet", 0.52f, 0f, "Floor_Parquet_n", 0.7f);
            Lit("Plaster", "Plaster", 0.12f, 0f, "Plaster_n", 0.5f, C(214, 206, 192));
            Lit("Stone_Wall", "Stone_Wall", 0.2f, 0f, "Stone_Wall_n", 1.1f);
            Lit("Stone_Floor", "Stone_Floor", 0.42f, 0f, "Stone_Floor_n", 0.9f);
            Lit("Marble", "Marble", 0.72f);
            Lit("Wallpaper_Study", "Wallpaper_Study", 0.24f, 0f, "Wallpaper_Study_n", 0.7f, C(240, 250, 240));
            Lit("Wallpaper_Hall", "Wallpaper_Hall", 0.24f, 0f, "Wallpaper_Hall_n", 0.7f);
            Lit("Leather_Green", "Leather_Green", 0.42f, 0f, "Leather_n", 0.6f);
            Lit("Leather_Oxblood", "Leather_Oxblood", 0.5f, 0f, "Leather_n", 0.7f);
            var cu = Lit("Fabric_Curtain", "Fabric_Curtain", 0.12f, 0f, "Cloth_n", 0.6f);
            cu.SetFloat("_Cull", 0f);
            Lit("Carpet_Study", "Carpet_Study", 0.04f);
            Lit("Carpet_Runner", "Carpet_Runner", 0.04f);
            Lit("Metal_Green", "Metal_Green", 0.46f, 0.25f);
            Lit("Iron", "Iron", 0.36f, 0.7f, "Iron_n", 0.4f);
            Lit("Cardboard", "Cardboard", 0.1f);
            Lit("Brass", "Brass", 0.72f, 1f);
            Lit("Gold_Trim", "Brass", 0.58f, 1f, null, 1f, C(200, 178, 140));
            Lit("Steel", null, 0.7f, 1f, null, 1f, C(170, 172, 176));
            Lit("Black", null, 0.42f, 0f, null, 1f, C(22, 21, 23));
            Lit("Clock_Hand", null, 0.4f, 0.4f, null, 1f, C(20, 18, 18));
            Lit("Log", null, 0.08f, 0f, null, 1f, C(40, 28, 20));
            Lit("Paper", null, 0.1f, 0f, null, 1f, C(222, 208, 176));
            Lit("Ceramic", null, 0.82f, 0f, null, 1f, C(232, 228, 216));
            Lit("Coffee", null, 0.88f, 0f, null, 1f, C(42, 24, 15));
            Lit("Ink_Violet", null, 0.86f, 0f, null, 1f, C(60, 26, 104));
            Lit("Glass_Dark", null, 0.9f, 0.1f, null, 1f, C(24, 28, 30));
            Lit("Books", "Books", 0.36f);
            Lit("Label", "Label", 0.1f);
            Lit("Leaf", "Leaf", 0.4f);
            Lit("Globe_Map", "Globe_Map", 0.55f);
            Lit("Dial_Clock", "Dial_Clock", 0.4f);
            Lit("Dial_Watch", "Dial_Watch", 0.6f);
            Lit("Photo", "Photo", 0.45f);
            Lit("Register", "Register", 0.1f);
            Lit("InkMark", "InkMark", 0.12f);
            Lit("Statement", "Statement", 0.12f);
            Lit("Painting_A", "Painting_A", 0.4f);
            Lit("Painting_B", "Painting_B", 0.4f);
            Lit("Slate", "Slate", 0.55f, 0f, "Slate_n", 1f);
            Lit("Hedge", "Hedge", 0.25f, 0f, "Hedge_n", 1f);
            var le = Lit("Letter", "Letter", 0.1f);
            le.SetFloat("_AlphaClip", 1f); le.SetFloat("_Cutoff", 0.5f); le.EnableKeyword("_ALPHATEST_ON"); le.SetFloat("_Cull", 0f); le.renderQueue = (int)RenderQueue.AlphaTest;
            Glow(Lit("Ember", "Ember", 0.1f), new Color(3.2f, 1.3f, 0.4f), Tex("Ember"));
            Glow(Lit("Lamp_Green", null, 0.8f, 0f, null, 1f, C(22, 74, 48)), new Color(0.03f, 0.22f, 0.11f));
            Glow(Lit("Lamp_Warm", null, 0.5f, 0f, null, 1f, C(255, 226, 180)), new Color(2.6f, 1.75f, 0.95f));
            Glow(Lit("Window_Glow", null, 0.7f, 0f, null, 1f, C(60, 40, 20)), new Color(1.5f, 0.88f, 0.4f));
            Lit("Window_Dark", null, 0.92f, 0f, null, 1f, C(14, 18, 26));
            var gl = Lit("Glass", null, 0.94f, 0f, "Drops_n", 1.2f, C(120, 146, 170, 0.16f));
            Transparent(gl);

            foreach (var p in new[] { "arthur", "elena", "thomas" })
            {
                Lit(p + "_Skin", p + "_head", 0.34f);
                Lit(p + "_Eye", p + "_eye", 0.88f);
                Lit(p + "_Hair", p + "_hair", p == "arthur" ? 0.5f : 0.38f);
            }
            Lit("arthur_Hands", null, 0.32f, 0f, null, 1f, C(190, 146, 122));
            Lit("elena_Hands", null, 0.32f, 0f, null, 1f, C(206, 162, 140));
            Lit("thomas_Hands", null, 0.32f, 0f, null, 1f, C(192, 142, 118));
            void Cloth(string n, Color c, float s = 0.1f) => Lit(n, "Cloth", s, 0f, "Cloth_n", 0.5f, c);
            Cloth("arthur_Coat", C(54, 58, 70)); Cloth("arthur_Vest", C(104, 46, 48), 0.2f); Cloth("arthur_Trousers", C(48, 50, 58)); Cloth("arthur_Cravat", C(120, 38, 42), 0.35f);
            Cloth("thomas_Coat", C(104, 90, 66)); Cloth("thomas_Vest", C(76, 80, 66)); Cloth("thomas_Trousers", C(70, 62, 54)); Cloth("thomas_Cravat", C(78, 92, 80), 0.2f);
            Cloth("elena_Dress", C(48, 88, 80), 0.22f); Cloth("elena_Trim", C(28, 40, 40), 0.3f);
            Cloth("Cloth_Shirt", C(236, 228, 212));
            Lit("Leather_Shoe", null, 0.62f, 0f, null, 1f, C(26, 22, 20));
            Lit("Brass_Char", null, 0.68f, 1f, null, 1f, C(196, 156, 90));

            Material Particle(string n, string tex, Color c, bool add)
            {
                var m = Make(n, "Universal Render Pipeline/Particles/Unlit");
                m.SetTexture("_BaseMap", Tex(tex));
                m.SetColor("_BaseColor", c);
                Transparent(m, add);
                EditorUtility.SetDirty(m);
                return m;
            }
            Particle("FX_Rain", "Streak", new Color(0.62f, 0.72f, 0.86f, 0.28f), false);
            Particle("FX_Flame", "Flame", new Color(2.2f, 1.1f, 0.42f, 0.7f), true);
            Particle("FX_Dust", "Soft", new Color(1f, 0.92f, 0.78f, 0.10f), true);
            Particle("FX_Mist", "Soft", new Color(0.42f, 0.5f, 0.62f, 0.05f), false);
            AssetDatabase.SaveAssets();
            return Made;
        }
    }
}
