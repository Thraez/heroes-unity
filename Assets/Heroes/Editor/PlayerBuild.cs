using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Windows playtest build: Builds/Windows/Heroes.exe, windowed in portrait so the fight lays out like the phone game.
    /// Batchmode: -executeMethod Heroes.Editor.PlayerBuild.Windows (the log ends with "[HeroesBuild] ok" or "failed").
    /// </summary>
    public static class PlayerBuild
    {
        const string Out = "Builds/Windows/Heroes.exe";

        [MenuItem("Heroes/Build/Windows Playtest")]
        public static void Windows()
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 640;
            PlayerSettings.defaultScreenHeight = 1280;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            Directory.CreateDirectory(Path.GetDirectoryName(Out));

            var scenes = new[] { "Assets/Heroes/Scenes/Main.unity" };
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Out,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = System.Environment.GetEnvironmentVariable("HEROES_DEV") == "1" ? BuildOptions.Development : BuildOptions.None,
            });
            var s = report.summary;
            bool ok = s.result == BuildResult.Succeeded;
            Debug.Log($"[HeroesBuild] {(ok ? "ok" : "failed")}: {s.result}, {s.totalErrors} errors, {s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0}s -> {Out}");
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
