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
    /// Builds the tunable data assets from Logic.Data: one HeroAsset per hero, one BossAsset per boss, the HeroesCatalog,
    /// HeroesSettings, RulesTuning, and the colour assets UiTheme and HeroesPalette (made once, never overwritten). A refresh never overwrites a value you changed: each asset remembers the code defaults it was built
    /// from, and only fields still equal to those are updated. "Reset to code defaults" overwrites everything.
    /// Batchmode: -executeMethod Heroes.Editor.HeroesDataMenu.BuildAll
    /// </summary>
    public static class HeroesDataMenu
    {
        const string HeroDir = "Assets/Heroes/Data/Heroes", BossDir = "Assets/Heroes/Data/Bosses", ResDir = "Assets/Heroes/Resources";
        const string CatalogPath = ResDir + "/HeroesCatalog.asset", SettingsPath = ResDir + "/HeroesSettings.asset";
        const string ThemePath = ResDir + "/UiTheme.asset", PalettePath = ResDir + "/HeroesPalette.asset", TuningPath = ResDir + "/RulesTuning.asset", JourneyPath = ResDir + "/Journey.asset";
        static string ChapterPath(int n) => ResDir + "/Chapter" + (n + 1) + ".asset";

        [MenuItem("Heroes/Data/Build assets from code defaults")]
        public static void BuildAll() { Build(false); TuningMenu.CreateMissing(); }

        [MenuItem("Heroes/Data/Reset to code defaults")]
        static void ResetMenu()
        {
            if (!EditorUtility.DisplayDialog("Reset to code defaults", "This overwrites every hero, boss and settings default you changed in the Inspector with the numbers from the code. Continue?", "Reset", "Cancel")) return;
            Build(true);
        }

        /// <summary>Batchmode entry for a full reset, no dialog.</summary>
        public static void ResetAll() { Build(true); }

        /// <summary>
        /// Writes the code values into Resources/RulesTuning.asset and nothing else. BuildAll keeps an existing one as it is, so
        /// this is the way to take new rules numbers without resetting heroes, bosses and settings. Batchmode:
        /// -executeMethod Heroes.Editor.HeroesDataMenu.ResetRulesTuning
        /// </summary>
        [MenuItem("Heroes/Data/Reset rules tuning to code values")]
        public static void ResetRulesTuning()
        {
            BuildTuning(true); AssetDatabase.SaveAssets(); RulesTuning.ClearCache();
            Debug.Log("[Heroes] " + TuningPath + " holds the code values.");
        }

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
        [MenuItem("Heroes/Settings/Sync favourites from code (overwrites Inspector ticks)")]
        public static void SyncFavourites()
        {
            var settings = AssetDatabase.LoadAssetAtPath<HeroesSettings>(SettingsPath);
            if (settings == null) { Build(false); settings = AssetDatabase.LoadAssetAtPath<HeroesSettings>(SettingsPath); }
            // Ask before a favourite tick set in the Inspector is lost. Batchmode has no one to ask and goes ahead.
            var changes = new System.Collections.Generic.List<string>();
            foreach (var info in HeroesSettings.BuildCodeInfos())
                foreach (var s in settings.settings)
                    if (s != null && s.key == info.key && s.favourite != info.favourite)
                        changes.Add((string.IsNullOrEmpty(s.label) ? s.key : s.label) + (info.favourite ? ": becomes a favourite" : ": stops being a favourite"));
            if (changes.Count > 0 && !Application.isBatchMode
                && !EditorUtility.DisplayDialog("Sync favourites from code",
                    "This overwrites favourite ticks you set in the Inspector:\n\n" + string.Join("\n", changes) + "\n\nContinue?", "Overwrite", "Cancel"))
                return;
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

        /// <summary>
        /// Puts the new setting labels and help into the settings asset, only where the old code words are still there. Nothing
        /// else is touched: defaults, groups, favourite ticks and words typed in the Inspector stay. BuildAll does this too;
        /// this entry does it alone. Batchmode: -executeMethod Heroes.Editor.HeroesDataMenu.RefreshSettingWords
        /// </summary>
        [MenuItem("Heroes/Settings/Update old labels and help")]
        public static void RefreshSettingWords()
        {
            var settings = AssetDatabase.LoadAssetAtPath<HeroesSettings>(SettingsPath);
            if (settings == null) { Build(false); return; }
            int n = SettingText.Refresh(settings);
            if (n > 0) { EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets(); }
            HeroesSettings.ClearCache();
            Debug.Log("[Heroes] Setting words updated on " + n + " settings.");
        }

        /// <summary>Settings whose default the user decided in chat, so the code value wins over the asset.</summary>
        static readonly string[] CodeOwnedDefaults = { "heropieces", "preview", "briskcasts", "hpstart", "combo", "swapworth", "chaintaper", "chapter", "allopen",
            "wounded", "revive", "counter", "roots", "icewall", "lure", "curtain", "fuselink", "quickchain" };

        [MenuItem("Heroes/Settings/Clear saved player settings")]
        static void ClearSaved()
        {
            SettingsStore.ClearSavedPlayerSettings();
            Debug.Log("[Heroes] Cleared saved player settings: " + string.Join(", ", SettingsStore.AllPrefKeys));
        }

        /// <summary>A boss that is new in the code gets its data file, its place in the catalog, its colours and its pictures. Everything that is there already stays as it is. Batchmode: -executeMethod Heroes.Editor.HeroesDataMenu.AddNewBosses</summary>
        public static void AddNewBosses()
        {
            var cat = AssetDatabase.LoadAssetAtPath<HeroesCatalog>(CatalogPath); int n = 0;
            for (int i = 0; i < Heroes.Logic.Data.Bosses.Length; i++)
            {
                var def = HeroesCatalog.CodeBoss(i); if (cat.Boss(def.Name) != null) continue;
                var a = ScriptableObject.CreateInstance<BossAsset>(); a.FillFromCode(def); AssetDatabase.CreateAsset(a, BossDir + "/" + a.slug + ".asset"); cat.bosses.Add(a); EditorUtility.SetDirty(cat); n++;
            }
            var pal = Resources.Load<HeroesPalette>("HeroesPalette"); var code = ScriptableObject.CreateInstance<HeroesPalette>();
            if (pal != null) foreach (var b in code.bosses)
                if (!System.Array.Exists(pal.bosses, x => x != null && x.slug == b.slug)) { ArrayUtility.Add(ref pal.bosses, b); EditorUtility.SetDirty(pal); }
            UnityEngine.Object.DestroyImmediate(code); AssetDatabase.SaveAssets(); ArtImport.Rebuild(); HeroesCatalog.ClearCache();
            Debug.Log("[Heroes] " + n + " new bosses added.");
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
            SettingText.Refresh(settings);   // labels and help that still have the old words get the new ones; typed-in words stay
            EditorUtility.SetDirty(settings);

            BuildTuning(reset); BuildChapter(reset);
            CreateColourAssets();

            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            HeroesSettings.ClearCache(); HeroesCatalog.ClearCache(); RulesTuning.ClearCache();
            Debug.Log("[Heroes] Data assets " + (reset ? "reset to code defaults" : "built") + ": " + heroes.Count + " heroes, " + bosses.Count + " bosses, catalog, settings, rules tuning and colour assets.");
        }

        /// <summary>
        /// Creates Resources/RulesTuning.asset from the code values when it is missing. A reset overwrites it with the code
        /// values; a normal build keeps what you changed. Batchmode: part of BuildAll.
        /// </summary>
        static void BuildTuning(bool reset)
        {
            var t = AssetDatabase.LoadAssetAtPath<RulesTuning>(TuningPath);
            if (t == null)
            {
                t = ScriptableObject.CreateInstance<RulesTuning>(); t.FillFromCode(); AssetDatabase.CreateAsset(t, TuningPath);
                Debug.Log("[Heroes] Created " + TuningPath + " from the code values.");
            }
            else if (reset) { t.FillFromCode(); EditorUtility.SetDirty(t); }
        }

        /// <summary>
        /// Creates the assets of the journey (Chapter1.asset and on, and Journey.asset, which puts them in order and names the
        /// starters and the star heroes) from the code values where they are missing. A reset writes the code values over them; a
        /// normal build keeps what you changed.
        /// </summary>
        static void BuildChapter(bool reset)
        {
            var list = new System.Collections.Generic.List<ChapterData>();
            for (int n = 0; n < ChapterData.CodeChapters; n++)
            {
                var c = AssetDatabase.LoadAssetAtPath<ChapterData>(ChapterPath(n));
                if (c == null) { c = ScriptableObject.CreateInstance<ChapterData>(); c.FillFromCode(n); AssetDatabase.CreateAsset(c, ChapterPath(n)); Debug.Log("[Heroes] Created " + ChapterPath(n) + " from the code values."); }
                else if (reset) { c.FillFromCode(n); EditorUtility.SetDirty(c); }
                list.Add(c);
            }
            var j = AssetDatabase.LoadAssetAtPath<JourneyData>(JourneyPath); bool made = j == null;
            if (made) { j = ScriptableObject.CreateInstance<JourneyData>(); AssetDatabase.CreateAsset(j, JourneyPath); Debug.Log("[Heroes] Created " + JourneyPath + " from the code values."); }
            if (made || reset) { j.starters = JourneyData.CodeStarters(); j.starSteps = JourneyData.CodeSteps(); j.chapters = list; }
            foreach (var c in list) if (!j.chapters.Contains(c)) j.chapters.Add(c);
            EditorUtility.SetDirty(j); JourneyData.ClearCache();
        }

        /// <summary>
        /// Writes the code values of the journey into its assets and nothing else. Batchmode:
        /// -executeMethod Heroes.Editor.HeroesDataMenu.ResetChapter
        /// </summary>
        [MenuItem("Heroes/Data/Reset journey to code values")]
        public static void ResetChapter() { EnsureFolder(ResDir); BuildChapter(true); AssetDatabase.SaveAssets(); Debug.Log("[Heroes] The journey's assets hold the code values."); }

        /// <summary>Both of the above for a change of the journey and its settings: words, defaults and fights. Batchmode entry.</summary>
        public static void SyncJourney() { SyncFavourites(); RefreshSettingWords(); ResetChapter(); }

        /// <summary>
        /// Creates Resources/UiTheme.asset and Resources/HeroesPalette.asset from the code defaults when they are missing.
        /// Never overwrites an existing one. Called by BuildAll; batchmode: -executeMethod Heroes.Editor.HeroesDataMenu.CreateColourAssets
        /// </summary>
        [MenuItem("Heroes/Data/Create colour assets (UiTheme, HeroesPalette)")]
        public static void CreateColourAssets()
        {
            EnsureFolder(ResDir);
            bool made = false;
            if (AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath) == null)
            { AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UiTheme>(), ThemePath); Debug.Log("[Heroes] Created " + ThemePath + " from the code defaults."); made = true; }
            if (AssetDatabase.LoadAssetAtPath<HeroesPalette>(PalettePath) == null)
            { AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<HeroesPalette>(), PalettePath); Debug.Log("[Heroes] Created " + PalettePath + " from the code defaults."); made = true; }
            if (made) AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Checks the catalog: every hero and boss name must match a rules entry, and every rules word (ability kind, passive,
        /// want, attack pattern, mega kind, pieces, rule) must be one the rules know. Logs each problem and shows a summary.
        /// Batchmode: -executeMethod Heroes.Editor.HeroesDataMenu.ValidateCatalog
        /// </summary>
        [MenuItem("Heroes/Data/Validate catalog")]
        public static void ValidateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<HeroesCatalog>(CatalogPath);
            var problems = new System.Collections.Generic.List<string>();
            if (catalog == null) problems.Add("No catalog at " + CatalogPath + ". Run Heroes/Data/Build assets from code defaults.");
            else
            {
                foreach (var h in catalog.heroes)
                {
                    if (h == null) { problems.Add("The catalog has an empty hero slot."); continue; }
                    string at = "Hero " + h.name;
                    if (!RuleWords.IsHeroName(h.heroName)) problems.Add($"{at}: heroName '{h.heroName}' matches no hero in the rules, so the game ignores this asset.");
                    RuleWords.Check(h, at, problems);
                }
                foreach (var b in catalog.bosses)
                {
                    if (b == null) { problems.Add("The catalog has an empty boss slot."); continue; }
                    string at = "Boss " + b.name;
                    if (!RuleWords.IsBossName(b.bossName)) problems.Add($"{at}: bossName '{b.bossName}' matches no boss in the rules, so the game ignores this asset.");
                    if (b.pattern == null || b.pattern.Length == 0) problems.Add($"{at}: the attack pattern is empty.");
                    if (b.pieces == null || b.pieces.Length == 0) problems.Add($"{at}: pieces is empty (Boss pieces needs at least one).");
                    RuleWords.Check(b, at, problems);
                }
            }
            foreach (var p in problems) Debug.LogWarning("[Heroes] Validate catalog: " + p, catalog);
            string summary = problems.Count == 0 ? "No problems: every name and rules word matches the rules." : problems.Count + " problem(s), listed in the Console.";
            Debug.Log("[Heroes] Validate catalog: " + summary);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Validate catalog", summary, "OK");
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
