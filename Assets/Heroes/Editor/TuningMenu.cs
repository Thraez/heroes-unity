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
