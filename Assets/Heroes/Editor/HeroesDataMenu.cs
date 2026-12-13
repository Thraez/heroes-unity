using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Heroes.Logic;
using Heroes.Presentation;

namespace Heroes.Editor
{
    /// <summary>
    /// Builds the tunable data assets from Logic.Data: one HeroAsset per hero, one BossAsset per boss, the HeroesCatalog and
    /// HeroesSettings. A refresh never overwrites a value you changed: each asset remembers the code defaults it was built
    /// from, and only fields still equal to those are updated. "Reset to code defaults" overwrites everything.
    /// Batchmode: -executeMethod Heroes.Editor.HeroesDataMenu.BuildAll
    /// </summary>
    public static class HeroesDataMenu
    {
        const string HeroDir = "Assets/Heroes/Data/Heroes", BossDir = "Assets/Heroes/Data/Bosses", ResDir = "Assets/Heroes/Resources";
        const string CatalogPath = ResDir + "/HeroesCatalog.asset", SettingsPath = ResDir + "/HeroesSettings.asset";

        [MenuItem("Heroes/Data/Build assets from code defaults")]
        public static void BuildAll() { Build(false); }

        [MenuItem("Heroes/Data/Reset to code defaults")]
        static void ResetMenu()
        {
            if (!EditorUtility.DisplayDialog("Reset to code defaults", "This overwrites every hero, boss and settings default you changed in the Inspector with the numbers from the code. Continue?", "Reset", "Cancel")) return;
            Build(true);
        }

        /// <summary>Batchmode entry for a full reset, no dialog.</summary>
        public static void ResetAll() { Build(true); }

        [MenuItem("Heroes/Settings/Open settings asset")]
        static void OpenSettings()
        {
            var s = AssetDatabase.LoadAssetAtPath<HeroesSettings>(SettingsPath);
            if (s == null) { Build(false); s = AssetDatabase.LoadAssetAtPath<HeroesSettings>(SettingsPath); }
            Selection.activeObject = s; EditorGUIUtility.PingObject(s);
        }

        /// <summary>
        /// Copies the favourite flag (the short Settings panel) and the default of each setting the code lists in
        /// <see cref="CodeOwnedDefaults"/> from the code into the settings asset. BuildAll only adds missing rows, so a
        /// changed favourites list needs this. Batchmode: -executeMethod Heroes.Editor.HeroesDataMenu.SyncFavourites
        /// </summary>
        [MenuItem("Heroes/Settings/Sync favourites from code")]
        public static void SyncFavourites()
        {
            var settings = AssetDatabase.LoadAssetAtPath<HeroesSettings>(SettingsPath);
            if (settings == null) { Build(false); settings = AssetDatabase.LoadAssetAtPath<HeroesSettings>(SettingsPath); }
            foreach (var info in HeroesSettings.BuildCodeInfos())
                foreach (var s in settings.settings)
                {
                    if (s == null || s.key != info.key) continue;
                    s.favourite = info.favourite;
                    if (Array.IndexOf(CodeOwnedDefaults, s.key) >= 0) { s.defaultOn = info.defaultOn; s.group = info.group; }
                }
            EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets(); HeroesSettings.ClearCache();
            Debug.Log("[Heroes] Favourites synced from code: " + string.Join(", ", HeroesSettings.Favourites));
        }

        /// <summary>Settings whose default the user decided in chat, so the code value wins over the asset.</summary>
        static readonly string[] CodeOwnedDefaults = { "preview" };

        [MenuItem("Heroes/Settings/Clear saved player settings")]
        static void ClearSaved()
        {
            SettingsStore.ClearSavedPlayerSettings();
            Debug.Log("[Heroes] Cleared saved player settings: " + string.Join(", ", SettingsStore.AllPrefKeys));
        }

        static void Build(bool reset)
        {
            EnsureFolder(HeroDir); EnsureFolder(BossDir); EnsureFolder(ResDir);
            var catalog = LoadOrCreate<HeroesCatalog>(CatalogPath);
            var heroes = new System.Collections.Generic.List<HeroAsset>(); var bosses = new System.Collections.Generic.List<BossAsset>();
            for (int c = 0; c < Data.Heroes.Length; c++)
                for (int p = 0; p < Data.Heroes[c].Length; p++)
                {
                    var def = HeroesCatalog.CodeHero(c, p);
                    var fresh = ScriptableObject.CreateInstance<HeroAsset>(); fresh.FillFromCode(def, c, p);
                    heroes.Add(Refresh(HeroDir + "/" + fresh.slug + ".asset", fresh, reset));
                    UnityEngine.Object.DestroyImmediate(fresh);
                }
            for (int i = 0; i < Data.Bosses.Length; i++)
            {
                var fresh = ScriptableObject.CreateInstance<BossAsset>(); fresh.FillFromCode(HeroesCatalog.CodeBoss(i));
                bosses.Add(Refresh(BossDir + "/" + fresh.slug + ".asset", fresh, reset));
                UnityEngine.Object.DestroyImmediate(fresh);
            }
            foreach (var h in catalog.heroes) if (h != null && !heroes.Contains(h)) heroes.Add(h);      // keep extras the user added
            foreach (var b in catalog.bosses) if (b != null && !bosses.Contains(b)) bosses.Add(b);
            catalog.heroes = heroes; catalog.bosses = bosses; EditorUtility.SetDirty(catalog);

            var settings = LoadOrCreate<HeroesSettings>(SettingsPath);
            if (reset || settings.settings == null || settings.settings.Count == 0) settings.ResetToCodeDefaults();
            else foreach (var info in HeroesSettings.BuildCodeInfos()) { bool has = false; foreach (var s in settings.settings) if (s != null && s.key == info.key) { has = true; break; } if (!has) settings.settings.Add(info); }
            EditorUtility.SetDirty(settings);

            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            HeroesSettings.ClearCache(); HeroesCatalog.ClearCache();
            Debug.Log("[Heroes] Data assets " + (reset ? "reset to code defaults" : "built") + ": " + heroes.Count + " heroes, " + bosses.Count + " bosses, catalog and settings.");
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        // Create, reset or merge one asset against its fresh code-default twin. Works for HeroAsset and BossAsset (both have codeBaseline).
        static T Refresh<T>(string path, T fresh, bool reset) where T : ScriptableObject
        {
            var baseField = typeof(T).GetField("codeBaseline");
            baseField.SetValue(fresh, "");
            string freshJson = JsonUtility.ToJson(fresh);
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>(); JsonUtility.FromJsonOverwrite(freshJson, asset); AssetDatabase.CreateAsset(asset, path);
            }
            else
            {
                string old = (string)baseField.GetValue(asset);
                if (reset) JsonUtility.FromJsonOverwrite(freshJson, asset);
                else if (!string.IsNullOrEmpty(old))
                {
                    var was = ScriptableObject.CreateInstance<T>(); JsonUtility.FromJsonOverwrite(old, was);
                    foreach (var f in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance))
                    {
                        if (f.Name == "codeBaseline") continue;
                        if (Same(f.GetValue(asset), f.GetValue(was))) f.SetValue(asset, DeepCopy(f.GetValue(fresh)));
                    }
                    UnityEngine.Object.DestroyImmediate(was);
                }
                // An asset with no baseline is kept as it is; only the baseline is recorded.
            }
            baseField.SetValue(asset, freshJson);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static bool Same(object a, object b)
        {
            if (a == null || b == null) return a == b;
            if (a is string || a.GetType().IsValueType) return a.Equals(b);
            if (a is IList la && b is IList lb)
            {
                if (la.Count != lb.Count) return false;
                for (int i = 0; i < la.Count; i++) if (!Same(la[i], lb[i])) return false;
                return true;
            }
            if (a.GetType() != b.GetType()) return false;
            foreach (var f in a.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance)) if (!Same(f.GetValue(a), f.GetValue(b))) return false;
            return true;
        }

        static object DeepCopy(object v)
        {
            if (v == null || v is string || v.GetType().IsValueType) return v;
            if (v is Array arr)
            {
                var n = Array.CreateInstance(arr.GetType().GetElementType(), arr.Length);
                for (int i = 0; i < arr.Length; i++) n.SetValue(DeepCopy(arr.GetValue(i)), i);
                return n;
            }
            var o = Activator.CreateInstance(v.GetType());
            foreach (var f in v.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance)) f.SetValue(o, DeepCopy(f.GetValue(v)));
            return o;
        }

        static void EnsureFolder(string path)
        {
            var parts = path.Split('/'); string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
