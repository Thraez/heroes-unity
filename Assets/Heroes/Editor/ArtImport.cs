using System.Collections.Generic;
using System.IO;
using Heroes.Presentation;
using UnityEditor;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Copies painted hero art from the lane-game-vfx repo (read only, owned by another session, two hero slugs, the
    /// owner's PC only) into the project, sets sprite import settings and merges Resources/HeroArtLibrary.asset.
    /// Safe to rerun. Batchmode: -executeMethod Heroes.Editor.ArtImport.Run. On any other machine use the art inbox or
    /// Heroes/Setup/Rebuild Art Library.
    /// </summary>
    public static class ArtImport
    {
        const string Src = "C:/Users/pvpro/Documents/lane-game-vfx/art";
        const string CutDir = "Assets/Heroes/Art/Cutscenes";
        const string PortraitDir = "Assets/Heroes/Art/Portraits";
        const string BossDir = "Assets/Heroes/Art/Bosses";
        const string LibPath = "Assets/Heroes/Resources/HeroArtLibrary.asset";
        static readonly string[] HeroSlugs = { "vessa-coalheart", "thorne-mossback" };

        [MenuItem("Heroes/Setup/Rebuild Art Library (merge, keeps hand-set sprites)")]
        static void RebuildMenu() { Rebuild(); }

        [MenuItem("Heroes/Setup/Import Art (one-off copy from lane-game-vfx)")]
        public static void Run()
        {
            // 1. copy hero files (only when newer or missing, so reruns are cheap)
            foreach (var slug in HeroSlugs)
            {
                Directory.CreateDirectory(Path.Combine(CutDir, slug));
                foreach (var slot in HeroArtLibrary.HeroSlots) Copy($"{Src}/{slug}-{slot}.png", $"{CutDir}/{slug}/{slug}-{slot}.png");
                Directory.CreateDirectory(PortraitDir);
                Copy($"{Src}/{slug}.png", $"{PortraitDir}/{slug}.png");
            }
            Rebuild();
        }

        /// <summary>
        /// Imports whatever art is already in Art/Cutscenes, Art/Portraits and Art/Bosses (sprite settings) and merges it into
        /// the library, without copying from lane-game-vfx. Boss slots match docs/boss-chatgpt-messages.md:
        /// Art/Bosses/slug/slug.png (bust), slug-splash, -cutin, -figure, -fx, -bg, -break.
        /// Merge, never clear: entries and sprites set by hand in the Inspector stay. A folder file goes into its slot when
        /// the slot is empty, already holds that file, points into Art/Inbox/Replaced, or the file is in routed (files the
        /// art inbox just moved in, which always win). A hero with only a bust in Art/Portraits gets an entry too.
        /// </summary>
        public static void Rebuild() { Rebuild(new string[0]); }

        /// <summary>Rebuild, where the files in routed always take their slot.</summary>
        public static void Rebuild(string[] routed)
        {
            Directory.CreateDirectory(BossDir); Directory.CreateDirectory(CutDir); Directory.CreateDirectory(PortraitDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. import settings
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CutDir, PortraitDir, BossDir }))
                Setup(AssetDatabase.GUIDToAssetPath(guid));

            // 3. library
            var lib = AssetDatabase.LoadAssetAtPath<HeroArtLibrary>(LibPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<HeroArtLibrary>(); AssetDatabase.CreateAsset(lib, LibPath); }
            Undo.RecordObject(lib, "Rebuild art library");
            var fresh = new HashSet<string>();
            if (routed != null) foreach (var r in routed) if (!string.IsNullOrEmpty(r)) fresh.Add(r.Replace('\\', '/'));
            int kept = 0;
            foreach (var dir in Directory.GetDirectories(CutDir))
            {
                var slug = Path.GetFileName(dir); var d = dir.Replace('\\', '/');
                var e = EntryFor(lib.heroes, slug);
                foreach (var slot in HeroArtLibrary.HeroSlots) kept += Merge(e, slot, $"{d}/{slug}-{slot}.png", fresh);
            }
            foreach (var file in Directory.GetFiles(PortraitDir, "*.png"))
            {
                var slug = Path.GetFileNameWithoutExtension(file);
                kept += Merge(EntryFor(lib.heroes, slug), "bust", $"{PortraitDir}/{slug}.png", fresh);
            }
            foreach (var dir in Directory.GetDirectories(BossDir))
            {
                var slug = Path.GetFileName(dir); var d = dir.Replace('\\', '/');
                var e = EntryFor(lib.bosses, slug);
                foreach (var slot in HeroArtLibrary.BossSlots) kept += Merge(e, slot, $"{d}/{slug}-{(slot == "broken" ? "break" : slot)}.png", fresh);
                kept += Merge(e, "bust", $"{d}/{slug}.png", fresh);
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[HeroesArt] library: {lib.heroes.Count} heroes, {lib.bosses.Count} bosses" + (kept > 0 ? $", {kept} hand-set sprites kept over folder files" : ""));
        }

        static HeroArtLibrary.Entry EntryFor(List<HeroArtLibrary.Entry> list, string slug)
        {
            foreach (var x in list) if (x != null && x.slug == slug) return x;
            var e = new HeroArtLibrary.Entry { slug = slug };
            list.Add(e);
            return e;
        }

        // Returns 1 when a hand-set sprite was kept over the folder file, else 0.
        static int Merge(HeroArtLibrary.Entry e, string slot, string path, HashSet<string> fresh)
        {
            var s = Load(path);
            if (s == null) return 0;
            var cur = e.Get(slot);
            if (cur == null || cur == s || fresh.Contains(path)) { e.Set(slot, s); return 0; }
            var curPath = AssetDatabase.GetAssetPath(cur);
            if (string.IsNullOrEmpty(curPath) || curPath.StartsWith(ArtInbox.InboxDir + "/")) { e.Set(slot, s); return 0; }
            Debug.Log($"[HeroesArt] {e.slug} {slot}: kept the hand-set sprite {curPath}; the folder file {path} is not used. Clear the slot to use it.");
            return 1;
        }

        static void Copy(string from, string to)
        {
            if (!File.Exists(from)) { Debug.LogWarning("[HeroesArt] missing " + from); return; }
            if (File.Exists(to) && File.GetLastWriteTimeUtc(to) >= File.GetLastWriteTimeUtc(from)) return;
            File.Copy(from, to, true);
        }

        static void Setup(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null || !ArtPostprocessor.NeedsSetup(ti, path)) return;
            ArtPostprocessor.Apply(ti, path);
            ti.SaveAndReimport();
        }

        /// <summary>
        /// Put the import settings of ArtPostprocessor on the painted strips that scroll sideways and import them again.
        /// A strip that was imported before it was on the tiling list keeps its old clamp setting until this runs.
        /// Batchmode: -executeMethod Heroes.Editor.ArtImport.ReimportStrips.
        /// </summary>
        [MenuItem("Heroes/Setup/Reimport Tiling Strips")]
        public static void ReimportStrips()
        {
            int done = 0;
            foreach (var name in new[] { "dusk-thread", "veil-beam", "rime-sleet", "tide-wash" })
            {
                string path = ArtPostprocessor.VfxRoot + name + ".png";
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) { Debug.LogWarning("[HeroesArt] no strip at " + path); continue; }
                ArtPostprocessor.Apply(ti, path);
                ti.SaveAndReimport();
                if (ti.wrapModeU != TextureWrapMode.Repeat) Debug.LogWarning("[HeroesArt] " + name + " still does not repeat; is it on the list in ArtPostprocessor.Tiles?");
                done++;
            }
            Debug.Log($"[HeroesArt] reimported {done} tiling strips");
        }

        static Sprite Load(string path) => File.Exists(path) ? AssetDatabase.LoadAssetAtPath<Sprite>(path) : null;
    }
}
