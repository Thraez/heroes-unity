using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Makes an Android APK in Builds/HeroesAndroid/ to copy onto a phone by hand. It is signed with Unity's debug key, so
    /// it is for testing and showing, not for a store.
    /// Batchmode: -buildTarget Android -executeMethod Heroes.Editor.HeroesAndroidBuild.Apk, the test build with the Lab, or
    /// .ApkPlayer, the version for players without it (PlayerVersion). Both are the same app to a phone, so one replaces the
    /// other and keeps its saves.
    /// </summary>
    public static class HeroesAndroidBuild
    {
        const string ScenePath = "Assets/Heroes/Scenes/Main.unity";
        const string OutPath = "Builds/HeroesAndroid/Heroes.apk", PlayerPath = "Builds/HeroesAndroid/Heroes-player.apk";
        const string IconPath = "Assets/Heroes/Editor/AppIcon/";

        [MenuItem("Heroes/Build/Android APK")]
        public static void Apk() { Build(OutPath); }

        [MenuItem("Heroes/Build/Android APK for players")]
        public static void ApkPlayer() { Build(PlayerPath, Heroes.Presentation.PlayerVersion.Define); }

        // defines: for the scripts of this build only. ProjectSettings stay as they are.
        static void Build(string outPath, params string[] defines)
        {
            System.IO.Directory.CreateDirectory("Builds/HeroesAndroid");
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outPath,
                extraScriptingDefines = defines,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.CompressWithLz4HC,
            };
            SetIcons(true); BuildReport report;
            try { report = BuildPipeline.BuildPlayer(opts); } finally { SetIcons(false); }   // the project's own settings stay as they were
            var s = report.summary;
            Debug.Log("[HeroesAndroidBuild] " + s.result + " " + s.totalErrors + " errors, " + (s.totalSize / (1024 * 1024)) + " MB, " + outPath);
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// The app's icon. Phones cut the two-layer kind to their own shape and show only its middle, so that one has a wide
        /// margin; the older kinds are shown whole. Off: none, as in the project's settings.
        /// </summary>
        static void SetIcons(bool on)
        {
            var whole = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath + "app-icon.png"); var wide = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath + "app-icon-wide.png");
            if (whole == null || wide == null) { Debug.LogWarning("[HeroesAndroidBuild] no icon in " + IconPath); return; }
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var icon in icons) icon.SetTextures(!on ? new Texture2D[icon.maxLayerCount] : icon.maxLayerCount > 1 ? new[] { wide, wide } : new[] { whole });
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
        }
    }
}
