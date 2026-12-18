using Heroes.Presentation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Heroes.Editor
{
    /// <summary>
    /// Makes the game's font: TextMesh Pro SDF font assets from the Alegreya Sans files in Art/Fonts (SIL Open Font
    /// License, OFL.txt beside them), with the Bold and Regular faces in the Medium asset's weight table and the old
    /// default font as fallback for any missing character. Sets the result on UiTheme (font, fontBold) and as the
    /// TextMesh Pro default font, so every label in the game uses it. Safe to rerun.
    /// Batchmode: -executeMethod Heroes.Editor.FontSetup.Build
    /// </summary>
    public static class FontSetup
    {
        const string Dir = "Assets/Heroes/Art/Fonts/";
        const string ThemePath = "Assets/Heroes/Resources/UiTheme.asset";
        // Every character the game writes today, plus room: ASCII and the few symbols used in labels.
        const string Chars = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~ ·×é–—‘’“”…•";

        [MenuItem("Heroes/Setup/Font")]
        public static void Build()
        {
            var old = TMP_Settings.defaultFontAsset;
            if (old != null && old.name.StartsWith("AlegreyaSans")) old = old.fallbackFontAssetTable != null && old.fallbackFontAssetTable.Count > 0 ? old.fallbackFontAssetTable[0] : null;
            // both faces the theme needs are checked before any is rebuilt, so a missing one stops the build with the old fonts whole
            foreach (var need in new[] { "AlegreyaSans-Medium", "AlegreyaSans-Bold" })
                if (!System.IO.File.Exists(Dir + need + ".ttf")) { Debug.LogError("[FontSetup] font file missing: " + Dir + need + ".ttf"); return; }
            var medium = Make("AlegreyaSans-Medium", old);
            var regular = Make("AlegreyaSans-Regular", old);
            var bold = Make("AlegreyaSans-Bold", old);
            if (medium == null || bold == null) { Debug.LogError("[FontSetup] font files missing under " + Dir); return; }

            // bold text uses the real Bold face; weight 400 is the Regular face
            var table = medium.fontWeightTable;   // the asset makes this 10 long; entries are structs, set in place
            if (table != null && table.Length > 7)
            {
                table[7].regularTypeface = bold;
                if (regular != null) table[4].regularTypeface = regular;
            }
            else Debug.LogWarning("[FontSetup] no weight table on the font asset; bold text will be drawn as faux bold");
            EditorUtility.SetDirty(medium);

            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme != null)
            {
                var so = new SerializedObject(theme);
                so.FindProperty("font").objectReferenceValue = medium;
                so.FindProperty("fontBold").objectReferenceValue = bold;
                so.ApplyModifiedPropertiesWithoutUndo();
                UiTheme.ClearCache();
            }
            else Debug.LogWarning("[FontSetup] no UiTheme at " + ThemePath + "; the font is set as the TextMesh Pro default only");

            var settings = TMP_Settings.instance;
            if (settings != null)
            {
                var so = new SerializedObject(settings);
                var p = so.FindProperty("m_defaultFontAsset");
                if (p != null) { p.objectReferenceValue = medium; so.ApplyModifiedPropertiesWithoutUndo(); }
                else { TMP_Settings.defaultFontAsset = medium; EditorUtility.SetDirty(settings); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[FontSetup] Alegreya Sans ready: " + AssetDatabase.GetAssetPath(medium) + (old != null ? ", fallback " + old.name : ""));
        }

        static TMP_FontAsset Make(string file, TMP_FontAsset fallback)
        {
            string src = Dir + file + ".ttf", dst = Dir + file + " SDF.asset";
            var font = AssetDatabase.LoadAssetAtPath<Font>(src);
            if (font == null) { AssetDatabase.ImportAsset(src); font = AssetDatabase.LoadAssetAtPath<Font>(src); }
            if (font == null) return null;
            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            if (fa == null) { Debug.LogError("[FontSetup] could not read " + src); return null; }
            // rebuilt fresh on a rerun, but only once the new one exists, so a failed build leaves the old font in place
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dst) != null) AssetDatabase.DeleteAsset(dst);
            fa.name = file + " SDF";
            fa.TryAddCharacters(Chars, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.Log("[FontSetup] " + file + " has no glyph for: " + missing);
            AssetDatabase.CreateAsset(fa, dst);
            // the atlas and material live inside the font asset, or the references are lost on reload
            var tex = fa.atlasTextures != null && fa.atlasTextures.Length > 0 ? fa.atlasTextures[0] : null;
            if (tex != null) { tex.name = file + " Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); }
            if (fa.material != null) { fa.material.name = file + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
            // static, so Play mode in the editor never writes glyphs into the asset; a character outside the list comes from the old font
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            if (fallback != null && fallback != fa)
            {
                if (fa.fallbackFontAssetTable == null) fa.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                if (!fa.fallbackFontAssetTable.Contains(fallback)) fa.fallbackFontAssetTable.Add(fallback);
            }
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }
    }
}
