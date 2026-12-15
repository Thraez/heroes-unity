using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Makes an Android APK in Builds/HeroesAndroid/ to copy onto a phone by hand. It is signed with Unity's debug key, so
    /// it is for testing and showing, not for a store.
    /// Batchmode: -buildTarget Android -executeMethod Heroes.Editor.HeroesAndroidBuild.Apk.
    /// </summary>
    public static class HeroesAndroidBuild
    {
        const string ScenePath = "Assets/Heroes/Scenes/Main.unity";
        const string OutPath = "Builds/HeroesAndroid/Heroes.apk";

        [MenuItem("Heroes/Build/Android APK")]
        public static void Apk()
        {
            System.IO.Directory.CreateDirectory("Builds/HeroesAndroid");
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.CompressWithLz4HC,
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log("[HeroesAndroidBuild] " + s.result + " " + s.totalErrors + " errors, " + (s.totalSize / (1024 * 1024)) + " MB, " + OutPath);
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
