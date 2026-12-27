using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace ArtOfDeduction.EditorTools
{
    /// <summary>Builds prefabs, the main menu scene and the mansion scene.</summary>
    public static class SceneFactory
    {
        static readonly Vector3 Exterior = new Vector3(0f, 0.8f, -200f);
        static readonly Vector3 StagePosition = new Vector3(0f, -60f, 0f);
        static CaseDatabase db;
        static AudioLibrary audioLibrary;
        static VolumeProfile profile;
        static PanelSettings panelSettings;
        static StyleSheet styles;
        static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();

        enum Col { None, Box, Mesh }

        public static void Build(CaseDatabase database, AudioLibrary library)
        {
            db = database;
            audioLibrary = library;
            Prefabs.Clear();
            BuildSharedAssets();
            BuildPropPrefabs();
            BuildMansion();
            BuildMenu();
        }

        // ---- helpers

        /// <summary>Sets a serialized private field by name.</summary>
        static void Set(UnityEngine.Object target, params object[] pairs)
        {
            var so = new SerializedObject(target);
            for (int i = 0; i < pairs.Length; i += 2)
            {
                var p = so.FindProperty((string)pairs[i]);
                if (p == null) throw new Exception("No field " + pairs[i] + " on " + target.GetType().Name);
                switch (pairs[i + 1])
                {
                    case null: p.objectReferenceValue = null; break;
                    case UnityEngine.Object o: p.objectReferenceValue = o; break;
                    case string s: p.stringValue = s; break;
                    case bool b: p.boolValue = b; break;
                    case float f: p.floatValue = f; break;
                    case int n: if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = n; else p.intValue = n; break;
                    case Vector3 v: p.vector3Value = v; break;
                    case Vector2 v2: p.vector2Value = v2; break;
                    case string[] list:
                        p.arraySize = list.Length;
                        for (int k = 0; k < list.Length; k++) p.GetArrayElementAtIndex(k).stringValue = list[k];
                        break;
                    default: throw new Exception("Unsupported value for " + pairs[i]);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject SavePrefab(GameObject go, string path)
        {
            ProjectBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var p = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return p;
        }

        static GameObject Model(string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/" + name + ".fbx");
            if (asset == null) throw new Exception("Missing model " + name);
            return (GameObject)PrefabUtility.InstantiatePrefab(asset);
        }

        static GameObject Empty(string name, Transform parent = null, Vector3 position = default)
        {
            var g = new GameObject(name);
            if (parent != null) g.transform.SetParent(parent, false);
            g.transform.localPosition = position;
            return g;
        }

        static GameObject Place(string prefab, Transform parent, float x, float y, float z, float yaw = 0f, float scale = 1f)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Prefabs[prefab], parent);
            g.transform.localPosition = new Vector3(x, y, z);
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            g.transform.localScale = Vector3.one * scale;
            return g;
        }

        static Bounds LocalBounds(GameObject g)
        {
            var b = new Bounds();
            bool first = true;
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static void AddBox(GameObject g, float grow = 0f)
        {
            var b = LocalBounds(g);
            var c = g.AddComponent<BoxCollider>();
            c.center = g.transform.InverseTransformPoint(b.center);
            c.size = b.size + Vector3.one * grow;
        }

        static void AddMeshColliders(GameObject g)
        {
            foreach (var f in g.GetComponentsInChildren<MeshFilter>())
            {
                var c = f.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = f.sharedMesh;
            }
        }

        static void Static(GameObject g)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);
        }

        static void Shadows(GameObject g, ShadowCastingMode mode)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = mode;
        }

        // ---- shared assets

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        static void BuildSharedAssets()
        {
            const string profilePath = "Assets/Art/Lighting/HouseVolume.asset";
            AssetDatabase.DeleteAsset(profilePath);
            profile = LoadOrCreate<VolumeProfile>(profilePath);
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(0.32f); bloom.threshold.Override(1.05f); bloom.scatter.Override(0.62f); bloom.tint.Override(new Color(1f, 0.93f, 0.84f));
            var color = profile.Add<ColorAdjustments>(true); color.postExposure.Override(0.62f); color.contrast.Override(8f); color.saturation.Override(-6f);
            var smh = profile.Add<ShadowsMidtonesHighlights>(true); smh.shadows.Override(new Vector4(0.94f, 0.98f, 1.08f, 0.02f)); smh.highlights.Override(new Vector4(1.04f, 1f, 0.94f, 0f));
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.24f); vig.smoothness.Override(0.5f);
            var grain = profile.Add<FilmGrain>(true); grain.intensity.Override(0.12f);
            foreach (var c in profile.components) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; if (!AssetDatabase.Contains(c)) AssetDatabase.AddObjectToAsset(c, profile); }
            EditorUtility.SetDirty(profile);

            styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Detective.uss");
            panelSettings = LoadOrCreate<PanelSettings>("Assets/UI/GamePanel.asset");
            panelSettings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/Runtime.tss");
            panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution = new Vector2Int(1920, 1080);
            panelSettings.screenMatchMode = PanelScreenMatchMode.Expand;
            EditorUtility.SetDirty(panelSettings);
            if (styles == null || panelSettings.themeStyleSheet == null) throw new Exception("UI style sheets did not import");
            AssetDatabase.SaveAssets();
        }

        static void BuildPropPrefabs()
        {
            void Prop(string n, Col col, bool isStatic = true)
            {
                var root = Empty(n);
                var m = Model(n);
                m.transform.SetParent(root.transform, false);
                if (col == Col.Box) AddBox(root); else if (col == Col.Mesh) AddMeshColliders(root);
                if (isStatic) Static(root);
                Prefabs[n] = SavePrefab(root, "Assets/Prefabs/Environment/" + n + ".prefab");
            }
            foreach (var n in new[] { "Desk", "DeskChair", "Armchair", "Bookcase", "LongcaseClock", "FilingCabinet", "SideTable", "CoatStand", "UmbrellaStand", "Plant", "Globe", "Telephone", "Wireless", "BankerLamp", "LampPost" }) Prop(n, Col.Box);
            foreach (var n in new[] { "Fireplace", "Window", "ArchiveShelf", "ArchiveTable", "ConsoleTable", "FilingCabinetOpen", "Gate", "Arch_Mansion", "Arch_Exterior" }) Prop(n, Col.Mesh);
            foreach (var n in new[] { "WallClock", "WallSconce", "Pendant", "CurtainRod", "Curtain", "PictureFrame", "Books_Stack", "InkStand", "VioletInk", "CorkBoard" }) Prop(n, Col.None);
            foreach (var n in new[] { "ClockHandHour", "ClockHandMinute", "Door_Interior", "Door_Front", "CabinetDrawer" }) Prop(n, Col.None, false);
        }

        // ---- lights

        static Light Point(Transform parent, string name, Vector3 pos, Color color, float intensity, float range, bool shadows, int tier = 1)
        {
            var l = Empty(name, parent, pos).AddComponent<Light>();
            l.type = LightType.Point;
            Setup(l, color, intensity, range, shadows, tier);
            return l;
        }

        static Light Spot(Transform parent, string name, Vector3 pos, Vector3 target, Color color, float intensity, float range, float angle, float inner, bool shadows, int tier = 2)
        {
            var g = Empty(name, parent, pos);
            g.transform.rotation = Quaternion.LookRotation(target - g.transform.position);
            var l = g.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = angle;
            l.innerSpotAngle = inner;
            Setup(l, color, intensity, range, shadows, tier);
            return l;
        }

        static void Setup(Light l, Color color, float intensity, float range, bool shadows, int tier)
        {
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.92f;
            l.shadowNearPlane = 0.08f;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            var d = l.gameObject.GetComponent<UniversalAdditionalLightData>() ?? l.gameObject.AddComponent<UniversalAdditionalLightData>();
            d.usePipelineSettings = true;
            var so = new SerializedObject(d);
            var t = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if (t != null) { t.intValue = tier; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static readonly Color Warm = new Color(1f, 0.76f, 0.48f);
        static readonly Color FireColor = new Color(1f, 0.5f, 0.2f);
        static readonly Color Cool = new Color(0.52f, 0.68f, 1f);

        static void Environment()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.150f, 0.158f, 0.195f);
            RenderSettings.ambientEquatorColor = new Color(0.142f, 0.132f, 0.132f);
            RenderSettings.ambientGroundColor = new Color(0.100f, 0.078f, 0.062f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.030f, 0.038f, 0.055f);
            RenderSettings.fogDensity = 0.026f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 1f;
        }

        static void Volume()
        {
            var v = Empty("House Volume").AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = profile;
        }

        static void Probe(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var p = Empty(name, parent, center).AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Realtime;
            p.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            p.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            p.resolution = 128;
            p.boxProjection = true;
            p.size = size;
            p.nearClipPlane = 0.1f;
            p.farClipPlane = 20f;
            p.clearFlags = ReflectionProbeClearFlags.SolidColor;
            p.backgroundColor = new Color(0.02f, 0.025f, 0.04f);
            p.shadowDistance = 10f;
        }

        static Camera MakeCamera(string name, Transform parent, float fov, float far, bool post)
        {
            var c = Empty(name, parent).AddComponent<Camera>();
            c.fieldOfView = fov;
            c.nearClipPlane = 0.05f;
            c.farClipPlane = far;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.030f, 0.038f, 0.055f);
            c.allowHDR = true;
            var d = c.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = post;
            d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            d.dithering = true;
            return c;
        }

        // ---- particles

        static ParticleSystem Particles(string name, Transform parent, Vector3 pos, string material, Vector3 boxSize, float rate, float life, float size, Vector3 velocity, int max)
        {
            var g = Empty(name, parent, pos);
            var ps = g.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = size;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = boxSize;
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = velocity.x; v.y = velocity.y; v.z = velocity.z;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MaterialFactory.Get(material);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static void Rain(Transform parent, Vector3 pos, Vector3 box, float rate, float life)
        {
            var ps = Particles("Rain", parent, pos, "FX_Rain", box, rate, life, 0.018f, new Vector3(-0.8f, -9f, 0.2f), 6000);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.035f;
            r.lengthScale = 4f;
        }

        static void Fade(ParticleSystem ps, float peak)
        {
            var c = ps.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, 0.25f), new GradientAlphaKey(0f, 1f) });
            c.color = g;
        }

        // ---- the house, shared by both scenes

        static Transform clockPivot;
        static Light fireLight, lightning;

        static Transform BuildHouse(bool interactive)
        {
            var house = Empty("House").transform;
            var arch = Place("Arch_Mansion", house, 0f, 0f, 0f);
            var hall = Empty("Hall", house).transform;
            var study = Empty("Study", house).transform;
            var archive = Empty("Archive", house).transform;

            // study
            Place("Bookcase", study, 3.75f, 0f, 2.25f); Place("Bookcase", study, 5.55f, 0f, 2.25f); Place("Bookcase", study, 7.35f, 0f, 2.25f);
            Place("Desk", study, 7.6f, 0f, 5.5f, 90f);
            Place("DeskChair", study, 8.45f, 0f, 5.62f, -78f);
            var lamp = Place("BankerLamp", study, 7.45f, 0.782f, 6.12f, 78f);
            Place("Telephone", study, 7.78f, 0.782f, 4.78f, 110f);
            Place("InkStand", study, 7.32f, 0.782f, 5.55f, 90f);
            Place("Books_Stack", study, 7.72f, 0.782f, 6.0f, 60f);
            Place("Window", study, 9.6f, 1.9f, 5.5f, -90f);
            Place("CurtainRod", study, 9.44f, 3.24f, 5.5f, -90f);
            Place("Curtain", study, 9.43f, 2.0f, 4.32f, -90f); Place("Curtain", study, 9.43f, 2.0f, 6.68f, -90f);
            Place("Fireplace", study, 6.1f, 0f, 8.96f, 180f);
            Place("Armchair", study, 4.95f, 0f, 7.0f, 40f); Place("Armchair", study, 7.2f, 0f, 7.35f, -35f);
            Place("SideTable", study, 5.62f, 0f, 6.62f); Place("Books_Stack", study, 5.62f, 0.642f, 6.62f, 25f);
            Place("Globe", study, 3.15f, 0f, 8.45f, 30f, 1.7f);
            Place("Plant", study, 9.1f, 0f, 8.45f);
            Place("SideTable", study, 9.1f, 0f, 2.75f, 0f, 1.1f);
            var wireless = Place("Wireless", study, 9.1f, 0.705f, 2.75f, -30f);
            Picture(study, "Painting_A", new Vector3(6.1f, 2.35f, 8.95f), 180f, 1.15f);
            Picture(study, "Painting_B", new Vector3(2.65f, 2.0f, 7.3f), 90f, 0.8f);
            Rug(study, "Carpet_Study", new Vector3(6.0f, 0.008f, 5.75f), new Vector2(4.6f, 3.4f));
            var longcase = Place("LongcaseClock", study, 8.05f, 0f, 8.78f, 180f);
            clockPivot = Clock(longcase, new Vector3(0f, 1.86f, 0.138f), 1f, 1.15f);
            var tick = longcase.AddComponent<AudioSource>();
            tick.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/tick.wav");
            tick.playOnAwake = false; tick.spatialBlend = 1f; tick.minDistance = 0.8f; tick.maxDistance = 7f; tick.rolloffMode = AudioRolloffMode.Linear; tick.volume = 0.45f;
            longcase.AddComponent<ClockTick>();

            var fireFx = Particles("Flames", study, new Vector3(6.1f, 0.34f, 8.86f), "FX_Flame", new Vector3(0.46f, 0.02f, 0.06f), 34f, 0.65f, 0.20f, new Vector3(0f, 0.42f, 0f), 60);
            Fade(fireFx, 0.6f);
            var fireAudio = fireFx.gameObject.AddComponent<AudioSource>();
            fireAudio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/fire_loop.ogg");
            fireAudio.loop = true; fireAudio.playOnAwake = true; fireAudio.spatialBlend = 1f; fireAudio.minDistance = 1f; fireAudio.maxDistance = 9f; fireAudio.rolloffMode = AudioRolloffMode.Linear; fireAudio.volume = 0.5f;
            var dust = Particles("Dust", study, new Vector3(7.4f, 1.5f, 5.5f), "FX_Dust", new Vector3(3.5f, 2f, 3f), 9f, 9f, 0.012f, new Vector3(0.02f, -0.015f, 0.01f), 120);
            Fade(dust, 0.8f);

            fireLight = Point(study, "Fire Light", new Vector3(6.1f, 0.85f, 8.05f), FireColor, 4.6f, 8f, true, 1);
            Spot(study, "Desk Lamp", new Vector3(7.45f, 1.14f, 6.12f), new Vector3(7.40f, 0f, 5.75f), Warm, 4.2f, 3.4f, 142f, 50f, true, 1);
            Point(study, "Desk Lamp Glow", new Vector3(7.40f, 1.32f, 6.0f), Warm, 1.1f, 4.5f, false);
            Place("Pendant", study, 6.1f, 3.44f, 5.5f);
            Point(study, "Study Pendant", new Vector3(6.1f, 2.35f, 5.5f), Warm, 6.4f, 9f, true, 1);
            Spot(study, "Window Moonlight", new Vector3(12.4f, 4.3f, 5.1f), new Vector3(6.6f, 0f, 5.6f), Cool, 60f, 14f, 46f, 34f, true, 2);
            lightning = Spot(study, "Lightning", new Vector3(12.2f, 4.0f, 6.4f), new Vector3(6.4f, 0.4f, 5.2f), new Color(0.75f, 0.85f, 1f), 420f, 16f, 50f, 40f, false);
            Point(study, "Wireless Glow", new Vector3(8.85f, 0.98f, 2.98f), Warm, 0.7f, 2.4f, false);
            Point(study, "Bookcase Fill", new Vector3(5.6f, 2.2f, 3.7f), Warm, 2.4f, 5f, false);
            Point(study, "Clock Fill", new Vector3(7.7f, 2.1f, 7.3f), Warm, 1.6f, 4f, false);
            Point(study, "Corner Fill", new Vector3(3.9f, 2.2f, 6.9f), Warm, 2.4f, 5f, false);
            Rain(study, new Vector3(11.4f, 5.2f, 5.5f), new Vector3(2.4f, 0.2f, 4.5f), 420f, 0.62f);

            // hall
            Rug(hall, "Carpet_Runner", new Vector3(0f, 0.008f, 3.5f), new Vector2(1.5f, 5.8f));
            Place("ConsoleTable", hall, -2.12f, 0f, 2.5f, 90f);
            var wall = Place("WallClock", hall, -2.375f, 2.12f, 2.5f, 90f);
            Clock(wall, new Vector3(0f, 0f, 0.066f), 0f, 1f);
            Place("CoatStand", hall, 1.95f, 0f, 0.55f, 150f);
            Place("UmbrellaStand", hall, -1.95f, 0f, 0.5f);
            Place("Plant", hall, 1.95f, 0f, 6.3f);
            Place("Pendant", hall, 0f, 3.6f, 3.4f);
            Point(hall, "Hall Pendant", new Vector3(0f, 2.55f, 3.4f), Warm, 7f, 9.5f, true, 1);
            foreach (var s in new[] { (-2.38f, 4.3f, 90f), (2.38f, 3.3f, -90f), (2.38f, 6.75f, -90f), (-2.38f, 7.6f, 90f) })
            {
                Place("WallSconce", hall, s.Item1, 1.95f, s.Item2, s.Item3);
                Point(hall, "Sconce Light", new Vector3(s.Item1 * 0.9f, 2.05f, s.Item2), Warm, 1.5f, 4.2f, false);
            }
            Picture(hall, "Painting_B", new Vector3(2.375f, 1.95f, 1.75f), -90f, 1f);
            Picture(hall, "Painting_A", new Vector3(0f, 2.55f, 8.97f), 180f, 1.2f);
            Fixed("Door_Front", hall, new Vector3(-0.63f, 0f, -0.15f), 0f);

            // archive
            Place("ArchiveShelf", archive, -7.94f, 0f, 4.6f, 90f); Place("ArchiveShelf", archive, -7.94f, 0f, 7.92f, 90f);
            Place("ArchiveShelf", archive, -6.0f, 0f, 8.75f, 180f); Place("ArchiveShelf", archive, -4.25f, 0f, 8.75f, 180f);
            Place("FilingCabinet", archive, -6.75f, 0f, 3.85f); Place("FilingCabinet", archive, -6.25f, 0f, 3.85f); Place("FilingCabinetOpen", archive, -5.75f, 0f, 3.85f); Place("FilingCabinet", archive, -5.25f, 0f, 3.85f);
            Place("ArchiveTable", archive, -5.3f, 0f, 6.35f);
            Place("BankerLamp", archive, -5.28f, 0.776f, 6.60f, 180f);
            Place("InkStand", archive, -4.72f, 0.776f, 6.62f, 170f);
            Place("VioletInk", archive, -4.66f, 0.776f, 6.18f, 160f);
            Place("Books_Stack", archive, -5.98f, 0.776f, 6.60f, 15f);
            Place("CorkBoard", archive, -3.9f, 1.65f, 3.53f);
            Place("Pendant", archive, -5.3f, 3.4f, 6.35f);
            Point(archive, "Archive Pendant", new Vector3(-5.3f, 2.3f, 6.35f), Warm, 6.4f, 8.5f, true, 1);
            Spot(archive, "Archive Desk Lamp", new Vector3(-5.28f, 1.13f, 6.60f), new Vector3(-5.28f, 0f, 6.3f), Warm, 1.1f, 2.8f, 142f, 50f, false);
            Point(archive, "Archive Cool Fill", new Vector3(-7.3f, 2.6f, 5.0f), Cool, 0.8f, 5f, false);
            Fixed("Door_Interior", archive, new Vector3(-8.30f, 0f, 5.72f), -90f);

            Probe(house, "Hall Probe", new Vector3(0f, 1.8f, 4.5f), new Vector3(4.8f, 3.7f, 9.1f));
            Probe(house, "Study Probe", new Vector3(6.1f, 1.8f, 5.5f), new Vector3(7.1f, 3.7f, 7.1f));
            Probe(house, "Archive Probe", new Vector3(-5.4f, 1.8f, 6.25f), new Vector3(5.7f, 3.7f, 5.6f));

            if (!interactive)
            {
                Fixed("Door_Interior", hall, new Vector3(2.5f, 0f, 4.42f), -90f);
                Fixed("Door_Interior", hall, new Vector3(-2.5f, 0f, 5.62f), -90f);
            }
            var atmos = house.gameObject.AddComponent<AtmosphereLights>();
            Set(atmos, "fire", fireLight, "lightning", lightning);
            return house;
        }

        static void Picture(Transform parent, string painting, Vector3 pos, float yaw, float scale)
        {
            var f = Place("PictureFrame", parent, pos.x, pos.y, pos.z, yaw, scale);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Canvas";
            q.transform.SetParent(f.transform, false);
            q.transform.localPosition = new Vector3(0f, 0f, 0.012f);
            q.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            q.transform.localScale = new Vector3(0.98f, 0.70f, 1f);
            q.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Get(painting);
        }

        static void Rug(Transform parent, string material, Vector3 pos, Vector2 size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = material;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            q.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Get(material);
        }

        static Transform Clock(GameObject clock, Vector3 center, float offset, float scale)
        {
            var pivot = Empty("Hands", clock.transform, center).transform;
            var h = (GameObject)PrefabUtility.InstantiatePrefab(Prefabs["ClockHandHour"], pivot);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(Prefabs["ClockHandMinute"], pivot);
            h.transform.localScale = m.transform.localScale = new Vector3(scale, scale, 1f);
            m.transform.localPosition = new Vector3(0f, 0f, 0.004f);
            var c = clock.AddComponent<ClockHands>();
            Set(c, "hourHand", h.transform, "minuteHand", m.transform, "offsetHours", offset);
            return pivot;
        }

        static GameObject Fixed(string prefab, Transform parent, Vector3 pos, float yaw)
        {
            var d = Place(prefab, parent, pos.x, pos.y, pos.z, yaw);
            AddRotatedBox(d);
            return d;
        }

        /// <summary>Box collider measured in the object's own space, for things placed at an angle.</summary>
        static BoxCollider AddRotatedBox(GameObject g, float grow = 0f)
        {
            var r = g.transform.rotation;
            var p = g.transform.position;
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var b = LocalBounds(g);
            var c = g.AddComponent<BoxCollider>();
            var s = g.transform.lossyScale;
            c.center = new Vector3(b.center.x / s.x, b.center.y / s.y, b.center.z / s.z);
            c.size = new Vector3((b.size.x + grow) / s.x, (b.size.y + grow) / s.y, (b.size.z + grow) / s.z);
            g.transform.SetPositionAndRotation(p, r);
            return c;
        }

        // ---- mansion scene

        static void BuildMansion()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Environment();
            Volume();
            var house = BuildHouse(true);
            var world = Empty("Interactables").transform;

            var statement = PlaceEvidence(world, "statement", "Statement", new Vector3(-2.08f, 0.882f, 2.55f), Quaternion.Euler(0f, 90f, 0f), "Read the witness statement", false);
            PlaceEvidence(world, "watch", "Watch", new Vector3(6.35f, 0.014f, 4.62f), Quaternion.Euler(0f, -130f, 0f), "Pick up the pocket watch", false, 0.05f);
            PlaceEvidence(world, "letter", "Letter", new Vector3(5.38f, 0.053f, 8.47f), Quaternion.Euler(0f, 200f, 0f), "Examine the torn letter", false);
            PlaceEvidence(world, "cup", "Cup", new Vector3(7.28f, 0.782f, 5.10f), Quaternion.Euler(0f, -120f, 0f), "Examine the coffee cup", true);
            PlaceEvidence(world, "latch", "Latch", new Vector3(9.625f, 1.62f, 5.5f), Quaternion.Euler(0f, -90f, 0f), "Inspect the window latch", true, 0.03f);
            PlaceEvidence(world, "record", "Register", new Vector3(-5.62f, 0.776f, 6.18f), Quaternion.Euler(0f, 176f, 0f), "Read the archive register", false);
            PlaceEvidence(world, "ink", "Ink", new Vector3(-4.93f, 0.776f, 6.16f), Quaternion.Euler(0f, 186f, 0f), "Examine the ink mark", false);

            // drawer with the photograph
            var drawer = (GameObject)PrefabUtility.InstantiatePrefab(Prefabs["CabinetDrawer"], world);
            drawer.name = "Archive Drawer";
            drawer.transform.position = new Vector3(-5.75f, 0.87f, 3.85f);
            var front = drawer.AddComponent<BoxCollider>();
            front.center = new Vector3(0f, 0f, 0.32f); front.size = new Vector3(0.43f, 0.295f, 0.05f);
            var di = drawer.AddComponent<DrawerInteractable>();
            var photo = PlaceEvidence(drawer.transform, "photo", "Photo", new Vector3(0f, 0.105f, 0.17f), Quaternion.Euler(8f, 0f, 0f), "Examine the photograph", false, 0.02f, true);
            Set(photo.GetComponent<EvidenceInteractable>(), "insideDrawer", di);
            photo.transform.localScale = Vector3.one * 1.25f;

            // doors
            Door(world, "Study Door", new Vector3(2.5f, 0f, 4.42f), -90f, 95f, "study", "", "");
            Door(world, "Archive Door", new Vector3(-2.5f, 0f, 5.62f), -90f, -95f, "archive", GameState.FlagArchiveKey, "Locked. Two keys, the brass plate says: the master's and the secretary's. Reed may have the use of one.");

            // remarks
            Remark(world, "Front Door", new Vector3(0f, 1.25f, 0f), new Vector3(1.4f, 2.5f, 0.2f), "Examine the front door", "Bolted from inside this morning, Reed says. I am not leaving until this is settled.");
            Remark(world, "Hall Clock", new Vector3(-2.3f, 2.12f, 2.5f), new Vector3(0.16f, 0.46f, 0.46f), "Look at the hall clock", "Ten past eight, or a little after. It agrees with my own watch.");
            Remark(world, "Study Clock", new Vector3(8.05f, 1.2f, 8.66f), new Vector3(0.6f, 2.4f, 0.46f), "Inspect the antique clock", "Ten past nine? The hall clock said ten past eight.", "The study has been sealed since this morning. Nobody has touched these hands since last night.");
            Remark(world, "Fireplace", new Vector3(6.1f, 1.15f, 8.75f), new Vector3(1.9f, 0.3f, 0.5f), "Examine the fireplace", "The fire was laid again this evening. Something pale is lying on the hearth, to the left.");
            Remark(world, "Telephone", new Vector3(7.78f, 0.94f, 4.78f), new Vector3(0.22f, 0.32f, 0.22f), "Examine the telephone", "The line works. He could have called for help, if he had been awake to do it.");
            Remark(world, "Wireless", new Vector3(9.1f, 0.95f, 2.75f), new Vector3(0.55f, 0.55f, 0.45f), "Examine the wireless", "Valve set, still warm. It takes the time signal from the city at ten each night. A pity nobody was listening.");
            Remark(world, "Service Door", new Vector3(-8.2f, 1.15f, 6.25f), new Vector3(0.3f, 2.3f, 1.1f), "Examine the service door", "A second way out, down to the garden. Locked, and the lock has been oiled lately.");
            Remark(world, "Hall Portrait", new Vector3(2.32f, 1.95f, 1.75f), new Vector3(0.12f, 0.85f, 1.1f), "Look at the painting", "The low meadows, with the old pump-house among the trees.");

            // suspects
            Person(world, "thomas", new Vector3(1.45f, 0f, 3.1f), 222f, 1.55f);
            Person(world, "elena", new Vector3(3.75f, 0f, 7.75f), 145f, 1.55f);
            Person(world, "arthur", new Vector3(-6.75f, 0f, 7.0f), 118f, 1.66f);

            BuildExterior();

            // player
            var player = Empty("Player");
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.76f; cc.radius = 0.27f; cc.center = new Vector3(0f, 0.9f, 0f); cc.stepOffset = 0.28f; cc.skinWidth = 0.03f; cc.slopeLimit = 50f; cc.minMoveDistance = 0f;
            var cam = MakeCamera("Player Camera", player.transform, 66f, 60f, true);
            cam.transform.localPosition = new Vector3(0f, 1.64f, 0f);
            cam.gameObject.AddComponent<AudioListener>();
            cam.tag = "MainCamera";
            player.tag = "Player";
            var fpc = player.AddComponent<FirstPersonController>();
            Set(fpc, "viewCamera", cam);
            var pi = player.AddComponent<PlayerInteractor>();
            Set(pi, "viewCamera", cam);
            var talk = Point(player.transform, "Conversation Light", new Vector3(0.35f, 1.75f, 0.25f), new Color(1f, 0.90f, 0.78f), 0f, 4.5f, false);
            talk.enabled = false;
            talk.gameObject.AddComponent<ConversationLight>();
            PrefabUtility.SaveAsPrefabAssetAndConnect(player, "Assets/Prefabs/Player/Player.prefab", InteractionMode.AutomatedAction);

            // cinema
            var cine = MakeCamera("Cinema Camera", null, 40f, 130f, true);
            var director = Empty("Cinematics").AddComponent<CinematicDirector>();
            Set(director, "cinemaCamera", cine);
            FillShots(director);

            var stage = BuildStage();

            // ui and flow
            var ui = Empty("UI");
            var doc = ui.AddComponent<UIDocument>();
            doc.panelSettings = panelSettings;
            var um = ui.AddComponent<UIManager>();
            Set(um, "styles", styles);
            PrefabUtility.SaveAsPrefabAssetAndConnect(ui, "Assets/Prefabs/UI/GameUI.prefab", InteractionMode.AutomatedAction);

            var gm = Empty("Game Manager").AddComponent<GameManager>();
            Set(gm, "database", db, "player", fpc, "interactor", pi, "cinematics", director, "stage", stage, "spawnPosition", new Vector3(0f, 0.03f, 1.0f), "spawnYaw", 0f);
            Audio();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ProjectBuilder.MansionScenePath);
        }

        static void Audio()
        {
            var a = Empty("Audio").AddComponent<AudioManager>();
            Set(a, "library", audioLibrary);
        }

        static GameObject PlaceEvidence(Transform parent, string id, string model, Vector3 pos, Quaternion rot, string prompt, bool stays, float grow = 0.015f, bool local = false)
        {
            string path = "Assets/Prefabs/Evidence/Evidence_" + id + ".prefab";
            var root = Empty("Evidence_" + id);
            Model("Ev_" + model).transform.SetParent(root.transform, false);
            AddBox(root, grow);
            var e = root.AddComponent<EvidenceInteractable>();
            Set(e, "evidence", db.FindEvidence(id), "prompt", prompt, "staysInWorld", stays);
            var prefab = SavePrefab(root, path);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (local) { g.transform.localPosition = pos; g.transform.localRotation = rot; }
            else g.transform.SetPositionAndRotation(pos, rot);
            return g;
        }

        static void Door(Transform parent, string name, Vector3 pos, float yaw, float open, string room, string flag, string locked)
        {
            var d = Place("Door_Interior", parent, pos.x, pos.y, pos.z, yaw);
            d.name = name;
            AddRotatedBox(d);
            var i = d.AddComponent<DoorInteractable>();
            Set(i, "openAngle", open, "roomName", room, "requiredFlag", flag, "lockedText", locked);
        }

        static void Remark(Transform parent, string name, Vector3 pos, Vector3 size, string prompt, params string[] text)
        {
            var g = Empty("Look_" + name, parent, pos);
            var c = g.AddComponent<BoxCollider>();
            c.size = size;
            var e = g.AddComponent<ExamineInteractable>();
            Set(e, "prompt", prompt, "remarks", text);
        }

        static void Person(Transform parent, string id, Vector3 pos, float yaw, float head)
        {
            var root = Empty("Suspect_" + id);
            var m = Model(id);
            m.transform.SetParent(root.transform, false);
            var pivot = Empty("Body", root.transform).transform;
            m.transform.SetParent(pivot, false);
            var c = root.AddComponent<CapsuleCollider>();
            c.height = 1.75f; c.radius = 0.30f; c.center = new Vector3(0f, 0.875f, 0f);
            var s = root.AddComponent<SuspectInteractable>();
            Set(s, "suspect", db.FindSuspect(id), "model", pivot, "headHeight", head);
            var prefab = SavePrefab(root, "Assets/Prefabs/Environment/Suspect_" + id + ".prefab");
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        static void BuildExterior()
        {
            var ex = Empty("Exterior", null, Exterior).transform;
            Place("Arch_Exterior", ex, 0f, 0f, 0f);
            Place("Gate", ex, 0f, -0.75f, -15f);
            Place("LampPost", ex, -2.3f, -0.75f, -6.4f); Place("LampPost", ex, 2.3f, -0.75f, -10.5f);
            Point(ex, "Lamp A", new Vector3(-2.3f, 2.0f, -6.7f), Warm, 9f, 11f, true, 1);
            Point(ex, "Lamp B", new Vector3(2.3f, 2.0f, -10.8f), Warm, 9f, 11f, false);
            Point(ex, "Porch", new Vector3(0f, 2.6f, -0.9f), Warm, 5f, 6f, false);
            foreach (var x in new[] { -3.6f, 3.6f }) Point(ex, "Window Spill", new Vector3(x, 2f, -0.9f), Warm, x > 0 ? 3f : 0.6f, 5f, false);
            Spot(ex, "Moon", new Vector3(-16f, 18f, -20f), Exterior + new Vector3(1f, 3f, 0f), Cool, 900f, 60f, 60f, 45f, true, 2);
            Rain(ex, new Vector3(0f, 9f, -8f), new Vector3(22f, 0.2f, 18f), 3400f, 1.15f);
            var mist = Particles("Mist", ex, new Vector3(0f, 0.2f, -8f), "FX_Mist", new Vector3(20f, 1.0f, 14f), 5f, 10f, 6f, new Vector3(0.15f, 0.02f, 0f), 60);
            Fade(mist, 1f);
        }

        static InspectionStage BuildStage()
        {
            var root = Empty("Inspection Stage", null, StagePosition);
            var pivot = Empty("Pivot", root.transform).transform;
            var cam = MakeCamera("Stage Camera", root.transform, 30f, 8f, false);
            cam.transform.localPosition = new Vector3(0f, 0f, -2.15f);
            cam.backgroundColor = new Color(0.030f, 0.032f, 0.040f);
            cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.None;
            Point(root.transform, "Key", new Vector3(-0.9f, 1.0f, -1.5f), new Color(1f, 0.88f, 0.72f), 5.2f, 6f, false);
            Point(root.transform, "Fill", new Vector3(1.3f, 0.1f, -1.4f), new Color(0.66f, 0.78f, 1f), 1.8f, 6f, false);
            Point(root.transform, "Rim", new Vector3(0.4f, 1.1f, 1.1f), new Color(1f, 0.92f, 0.8f), 2.6f, 6f, false);
            var s = root.AddComponent<InspectionStage>();
            Set(s, "stageCamera", cam, "pivot", pivot);
            return s;
        }

        // ---- cinematics

        static CinematicDirector.Shot Shot(Vector3 a, Vector3 la, Vector3 b, Vector3 lb, float fov, float sec, string text, bool fin = false, bool fout = false) =>
            new CinematicDirector.Shot { fromPosition = a, fromLook = la, toPosition = b, toLook = lb, fieldOfView = fov, seconds = sec, caption = text, fadeIn = fin, fadeOut = fout };

        static CinematicDirector.Shot Card(string text, float sec) => new CinematicDirector.Shot { titleCard = true, caption = text, seconds = sec };
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void FillShots(CinematicDirector d)
        {
            var clock = V(8.05f, 1.86f, 8.64f);
            WriteShots(d, "opening", new[]
            {
                Card("Edward Blackwood made his fortune keeping other people's records.", 4.5f),
                Shot(V(5.2f, 1.35f, 4.2f), V(8f, 1.0f, 5.7f), V(5.9f, 1.25f, 4.7f), V(8f, 1.0f, 5.7f), 38f, 6f, "Last night he sat down at this desk to settle a private matter.", true),
                Shot(V(7.9f, 1.75f, 6.3f), V(9.6f, 1.7f, 5.4f), V(8.3f, 1.7f, 6.0f), V(9.6f, 1.65f, 5.45f), 40f, 5f, "By morning the window was broken open, and the room was empty."),
                Shot(V(7.2f, 1.5f, 6.9f), clock, V(7.6f, 1.75f, 7.5f), clock, 36f, 5.5f, "The police say he vanished after eleven. The house heard the clock strike.", false, true),
                Card("You have been asked to make sure.", 3.5f)
            });
            WriteShots(d, "arrival", new[]
            {
                Shot(Exterior + V(0.9f, 0.7f, -22f), Exterior + V(0f, 3.2f, 0f), Exterior + V(0.6f, 0.8f, -16f), Exterior + V(0f, 3.0f, 0f), 40f, 6.5f, "Blackwood House, the following evening.", true),
                Shot(Exterior + V(0.5f, 1.0f, -8.5f), Exterior + V(0f, 1.6f, 0f), Exterior + V(0.15f, 1.35f, -4.2f), Exterior + V(0f, 1.45f, 0f), 42f, 5f, "", false, true),
                Shot(V(0f, 2.3f, 0.55f), V(0.3f, 1.3f, 7f), V(0f, 1.67f, 1.0f), V(0f, 1.62f, 8f), 62f, 4f, "", true)
            });
            WriteShots(d, "watchDiscovery", new[]
            {
                Shot(V(7.3f, 1.45f, 6.6f), clock, V(7.65f, 1.7f, 7.4f), clock, 34f, 5f, "Two minutes past ten, and the spring still tight. Something stopped that watch.", true),
                Shot(V(7.95f, 1.86f, 7.75f), clock, V(8.03f, 1.86f, 7.95f), clock, 30f, 5f, "Last night, this clock had already struck eleven.", false, true)
            });
            var face = V(-6.75f, 1.60f, 7.0f);
            var dir = Quaternion.Euler(0f, 118f, 0f) * Vector3.forward;
            WriteShots(d, "finale", new[]
            {
                Shot(V(7.75f, 1.8f, 7.6f), clock, V(8.0f, 1.86f, 7.85f), clock, 32f, 5.5f, "At nine, the study clock and his watch agreed. By ten, one of them was lying.", true),
                Shot(V(6.3f, 1.4f, 4.2f), V(7.4f, 0.8f, 5.2f), V(6.6f, 1.25f, 4.5f), V(7.35f, 0.8f, 5.15f), 34f, 5f, "Someone he trusted had brought him his coffee."),
                Shot(face + dir * 1.5f + V(0.25f, 0.02f, 0f), face, face + dir * 1.05f, face + V(0f, 0.01f, 0f), 30f, 6f, "And then said good night to a man who could not answer."),
                Shot(Exterior + V(-3.5f, 1.2f, -14f), Exterior + V(0f, 2.6f, 0f), Exterior + V(-2.2f, 1.6f, -18f), Exterior + V(0f, 2.8f, 0f), 40f, 6.5f, "Before dawn, the constables went down through the garden with lanterns.", false, true)
            });
            WriteShots(d, "unresolved", new[]
            {
                Shot(Exterior + V(1.4f, 1.0f, -14f), Exterior + V(0f, 3f, 0f), Exterior + V(2.6f, 0.9f, -20f), Exterior + V(0f, 3f, 0f), 42f, 6.5f, "The rain goes on. Nobody is charged.", true, true)
            });
            EditorUtility.SetDirty(d);
        }

        static void WriteShots(CinematicDirector d, string field, CinematicDirector.Shot[] shots)
        {
            var f = typeof(CinematicDirector).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            f.SetValue(d, shots);
        }

        // ---- main menu scene

        static void BuildMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Environment();
            Volume();
            BuildHouse(false);
            var props = Empty("Dressing").transform;
            foreach (var p in new[] { ("Ev_Cup", V(7.28f, 0.782f, 5.10f), -120f), ("Ev_Watch", V(7.30f, 0.784f, 5.86f), -60f) })
            {
                var m = Model(p.Item1);
                m.transform.SetParent(props, false);
                m.transform.SetPositionAndRotation(p.Item2, Quaternion.Euler(0f, p.Item3, 0f));
            }
            var cam = MakeCamera("Menu Camera", null, 42f, 60f, true);
            cam.transform.position = V(4.7f, 1.45f, 4.3f);
            cam.transform.rotation = Quaternion.LookRotation(V(8.0f, 1.10f, 7.0f) - cam.transform.position);
            cam.gameObject.AddComponent<AudioListener>();
            cam.tag = "MainCamera";
            var ui = Empty("UI");
            ui.AddComponent<UIDocument>().panelSettings = panelSettings;
            var mc = ui.AddComponent<MainMenuController>();
            Set(mc, "styles", styles, "menuCamera", cam.transform);
            Audio();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ProjectBuilder.MenuScenePath);
        }
    }
}
