using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Heroes.Presentation;

namespace Heroes.Editor
{
    /// <summary>
    /// One-time project setup. Safe to rerun: it never overwrites an existing Main scene. Batchmode:
    /// -executeMethod Heroes.Editor.ProjectSetup.RunAll
    /// </summary>
    public static class ProjectSetup
    {
        const string SettingsDir = "Assets/Settings";
        const string ScenePath = "Assets/Heroes/Scenes/Main.unity";

        [MenuItem("Heroes/Setup/Run All")]
        public static void RunAll()
        {
            ImportTmpEssentials();
            SetupUrp();
            SetupPlayerSettings();
            // Main.unity holds the app's hand-placed objects. Rerunning must not rebuild it; the menu item Create Main Scene does that on purpose.
            if (MainSceneExists()) Debug.Log("[HeroesSetup] " + ScenePath + " already exists, left as it is (Heroes, Setup, Create Main Scene rebuilds it)");
            else CreateMainScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[HeroesSetup] RunAll done");
        }

        [MenuItem("Heroes/Setup/Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (Directory.Exists("Assets/TextMesh Pro"))
            {
                Debug.Log("[HeroesSetup] TMP essentials already imported");
                return;
            }
            const string pkg = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
            if (!File.Exists(pkg))
            {
                Debug.LogWarning("[HeroesSetup] TMP essentials package not found at " + pkg);
                return;
            }
            AssetDatabase.ImportPackage(pkg, false);
            AssetDatabase.Refresh();
            Debug.Log("[HeroesSetup] TMP essentials import requested");
        }

        /// <summary>Batchmode only: imports TMP essentials and exits when the import finishes (run without -quit).</summary>
        public static void ImportTmpEssentialsAndExit()
        {
            if (Directory.Exists("Assets/TextMesh Pro")) { EditorApplication.Exit(0); return; }
            AssetDatabase.importPackageCompleted += _ => EditorApplication.Exit(0);
            AssetDatabase.importPackageFailed += (_, why) => { Debug.LogError("[HeroesSetup] TMP import failed: " + why); EditorApplication.Exit(1); };
            AssetDatabase.importPackageCancelled += _ => EditorApplication.Exit(1);
            ImportTmpEssentials();
        }

        [MenuItem("Heroes/Setup/URP")]
        public static void SetupUrp()
        {
            Directory.CreateDirectory(SettingsDir);

            var rendererPath = SettingsDir + "/Heroes_Renderer.asset";
            var assetPath = SettingsDir + "/Heroes_URP.asset";
            var volPath = SettingsDir + "/Heroes_GlobalVolume.asset";

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }

            // Post-processing resources: the package's default PostProcessData (stable guid).
            var ppPath = AssetDatabase.GUIDToAssetPath("41439944d30ece34e96484bdb6645b55");
            var pp = string.IsNullOrEmpty(ppPath) ? null : AssetDatabase.LoadMainAssetAtPath(ppPath);
            if (pp != null)
            {
                var rso = new SerializedObject(renderer);
                var ppProp = rso.FindProperty("postProcessData");
                if (ppProp != null) { ppProp.objectReferenceValue = pp; rso.ApplyModifiedProperties(); }
            }
            else Debug.LogWarning("[HeroesSetup] PostProcessData asset not found");

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, assetPath);
            }
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(urp);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(volPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, volPath);
            }
            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.active = true;
            bloom.intensity.Override(1f);
            bloom.threshold.Override(0.9f);
            if (!profile.TryGet(out Tonemapping tone))
            {
                tone = profile.Add<Tonemapping>(true);
                AssetDatabase.AddObjectToAsset(tone, profile);
            }
            tone.active = true;
            tone.mode.Override(TonemappingMode.Neutral);   // ACES turned HDR orange white; Neutral keeps hue (13 Dec screenshot A/B)
            EditorUtility.SetDirty(profile);

            GraphicsSettings.defaultRenderPipeline = urp;
            var names = QualitySettings.names;
            var current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[HeroesSetup] URP set, quality levels: " + names.Length);
        }

        [MenuItem("Heroes/Setup/Player Settings")]
        public static void SetupPlayerSettings()
        {
            PlayerSettings.companyName = "Thraez";
            PlayerSettings.productName = "Heroes";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Active Input Handling: 0 old, 1 new (Input System Package), 2 both.
            var ps = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
            var so = new SerializedObject(ps);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null)
            {
                prop.intValue = 1;
                so.ApplyModifiedProperties();
            }
            else Debug.LogWarning("[HeroesSetup] activeInputHandler property not found");

            Try("bundle id", () => PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.thraez.heroes"));
            Try("bundle id iOS", () => PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.thraez.heroes"));
            Try("bundle id standalone", () => PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.thraez.heroes"));
            Try("android min sdk", () => PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26);
            Try("android il2cpp", () => PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP));
            Try("android arm64", () => PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64);

            AssetDatabase.SaveAssets();
            Debug.Log("[HeroesSetup] player settings set");
        }

        /// <summary>True when the scene file is already on disk.</summary>
        public static bool MainSceneExists() { return File.Exists(ScenePath); }

        [MenuItem("Heroes/Setup/Create Main Scene")]
        public static void CreateMainScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.09f, 1f);
            cam.transform.position = new Vector3(0, 0, -10);
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.None;

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 0;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SettingsDir + "/Heroes_GlobalVolume.asset");

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2400);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            AddHeroesGame(canvas);

            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[HeroesSetup] Main scene saved and added to build settings");
        }

        const string FeelPath = "Assets/Heroes/Presentation/HeroesFeel.asset";

        /// <summary>Adds the HeroesGame component to Main.unity (and creates the HeroesFeel asset) without rebuilding the scene. Safe to rerun.</summary>
        [MenuItem("Heroes/Setup/Add Heroes Game To Main Scene")]
        public static void AddHeroesGameToMainScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            AddHeroesGame(canvas);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[HeroesSetup] HeroesGame added to Main scene");
        }

        static void AddHeroesGame(Canvas canvas)
        {
            var feel = AssetDatabase.LoadAssetAtPath<HeroesFeel>(FeelPath);
            if (feel == null)
            {
                feel = ScriptableObject.CreateInstance<HeroesFeel>();
                AssetDatabase.CreateAsset(feel, FeelPath);
                AssetDatabase.SaveAssets();
            }
            var game = UnityEngine.Object.FindFirstObjectByType<HeroesGame>();
            if (game == null) game = new GameObject("HeroesGame").AddComponent<HeroesGame>();
            game.canvas = canvas;
            game.feel = feel;
            EditorUtility.SetDirty(game);
        }

        static void Try(string what, Action a)
        {
            try { a(); }
            catch (Exception e) { Debug.LogWarning("[HeroesSetup] could not set " + what + ": " + e.Message); }
        }
    }
}
