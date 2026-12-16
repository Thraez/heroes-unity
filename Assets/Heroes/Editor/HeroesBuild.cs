using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Makes a Windows player in Builds/HeroesWin/ so the game can be tried without the Editor.
    /// Batchmode: -executeMethod Heroes.Editor.HeroesBuild.Windows. Project settings are not changed.
    /// </summary>
    public static class HeroesBuild
    {
        const string ScenePath = "Assets/Heroes/Scenes/Main.unity";
        const string OutPath = "Builds/HeroesWin/Heroes.exe";

        [MenuItem("Heroes/Build/Windows player")]
        public static void Windows()
        {
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log("[HeroesBuild] " + s.result + " " + s.totalErrors + " errors, " + (s.totalSize / (1024 * 1024)) + " MB, " + OutPath);
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
