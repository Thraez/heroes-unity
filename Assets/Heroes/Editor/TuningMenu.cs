using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Heroes.Presentation;

namespace Heroes.Editor
{
    /// <summary>
    /// Writes one asset per tuning class into Assets/Heroes/Resources/Tuning, named after the class, and never
    /// overwrites one that exists. HeroesDataMenu.BuildAll calls <see cref="CreateMissing"/>, so the batchmode build makes
    /// them too. The Reset to code defaults item on a tuning asset's context menu puts its code defaults back.
    /// Batchmode: -executeMethod Heroes.Editor.TuningMenu.CreateMissing
    /// </summary>
    public static class TuningMenu
    {
        const string Dir = "Assets/Heroes/Resources/" + TuningAsset.Folder;

        [MenuItem("Heroes/Data/Create tuning assets")]
        static void CreateMenu()
        {
            var made = CreateMissing();
            Debug.Log(made.Count == 0 ? "Tuning: every tuning asset already exists." : "Tuning: made " + string.Join(", ", made));
        }

        /// <summary>Makes the asset of every tuning class that has none yet. Returns the paths it made.</summary>
        public static List<string> CreateMissing()
        {
            var made = new List<string>();
            foreach (var t in TuningAsset.ConcreteTypes())
            {
                string path = Dir + "/" + t.Name + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Object>(path) != null || System.IO.File.Exists(path)) continue;
                EnsureFolder();
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance(t), path);
                made.Add(path);
            }
            if (made.Count > 0)
            {
                AssetDatabase.SaveAssets();
                TuningAsset.ClearAllCaches();   // the in-memory defaults handed out so far give way to the new assets
            }
            return made;
        }

        /// <summary>
        /// Puts every asset in Resources/Tuning back to the code defaults of its class (the values of a fresh instance), keeping
        /// the asset file and its GUID. Logs one line per asset. Batchmode: -executeMethod Heroes.Editor.TuningMenu.ResetAllToCodeDefaults
        /// </summary>
        public static void ResetAllToCodeDefaults() { ResetToCodeDefaults(); }

        /// <summary>Same reset for the named tuning classes only (for example "NukeTuning"). With no names it resets every asset.</summary>
        public static void ResetToCodeDefaults(params string[] classNames)
        {
            if (!AssetDatabase.IsValidFolder(Dir)) { Debug.Log("Tuning reset: no " + Dir + " folder, nothing to reset"); return; }
            var wanted = classNames != null && classNames.Length > 0 ? new HashSet<string>(classNames) : null;
            var seen = new HashSet<string>();
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:TuningAsset", new[] { Dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<TuningAsset>(path);
                if (asset == null) continue;
                var type = asset.GetType();
                if (wanted != null && !wanted.Contains(type.Name)) continue;
                seen.Add(type.Name);
                var fresh = ScriptableObject.CreateInstance(type);
                try
                {
                    string name = asset.name;
                    EditorUtility.CopySerialized(fresh, asset);
                    asset.name = name;   // CopySerialized copies the name too, and the asset file must keep its own
                    EditorUtility.SetDirty(asset);
                }
                finally { Object.DestroyImmediate(fresh); }
                n++;
                Debug.Log("Tuning reset: " + path + " (" + type.Name + ") back to code defaults");
            }
            if (wanted != null) foreach (var w in wanted) if (!seen.Contains(w)) Debug.LogWarning("Tuning reset: no asset for class " + w);
            AssetDatabase.SaveAssets();
            TuningAsset.ClearAllCaches();
            Debug.Log("Tuning reset: " + n + " asset(s) reset");
        }

        [MenuItem("Heroes/Data/Reset all tuning assets to code defaults")]
        static void ResetAllMenu()
        {
            if (!EditorUtility.DisplayDialog("Reset all tuning assets", "This puts every number in every tuning asset back to the default written in the code. Continue?", "Reset all", "Cancel")) return;
            ResetAllToCodeDefaults();
        }

        static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(Dir)) return;
            string parent = System.IO.Path.GetDirectoryName(Dir).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) AssetDatabase.CreateFolder("Assets/Heroes", "Resources");
            AssetDatabase.CreateFolder(parent, TuningAsset.Folder);
        }

        [MenuItem("CONTEXT/TuningAsset/Reset to code defaults")]
        static void ResetToCode(MenuCommand cmd)
        {
            var target = cmd.context as TuningAsset;
            if (target == null) return;
            if (!EditorUtility.DisplayDialog("Reset to code defaults",
                    "This puts every number in " + target.name + " back to the default written in the code. Changes made in the Inspector are lost (Undo brings them back). Continue?",
                    "Reset", "Cancel"))
                return;
            Undo.RecordObject(target, "Reset to code defaults");
            ResetToCodeDefaults(target);
            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssetIfDirty(target);
        }

        /// <summary>Puts every field of the tuning back to its code default and keeps the object's own name. No dialog, no save; TuningTests calls it.</summary>
        public static void ResetToCodeDefaults(TuningAsset target)
        {
            var fresh = ScriptableObject.CreateInstance(target.GetType());
            try
            {
                string name = target.name;
                EditorUtility.CopySerialized(fresh, target);
                target.name = name;   // CopySerialized copies the name too, and the asset file must keep its own
            }
            finally { Object.DestroyImmediate(fresh); }
        }
    }
}
