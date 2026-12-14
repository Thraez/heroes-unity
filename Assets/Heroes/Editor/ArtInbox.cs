using System.Collections.Generic;
using System.IO;
using Heroes.Logic;
using Heroes.Presentation;
using UnityEditor;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Art drop folder. Drop a PNG named after the hero or boss into Assets/Heroes/Art/Inbox/ and it is moved to its slot
    /// and the art library is rebuilt:
    ///   hero bust     vessa-coalheart.png          -> Art/Portraits/vessa-coalheart.png
    ///   hero slot     vessa-coalheart-splash.png   -> Art/Cutscenes/vessa-coalheart/  (slots: bg, char, fx, figure, cutin, splash)
    ///   boss bust     hollow-colossus.png          -> Art/Bosses/hollow-colossus/
    ///   boss slot     hollow-colossus-break.png    -> Art/Bosses/hollow-colossus/     (slots: bg, figure, break, cutin, fx, splash)
    /// The slug is the name lowercased with spaces as hyphens and a leading "The " dropped (HeroArtLibrary.Slug).
    /// A file that already sits in the slot is kept: it moves to Art/Inbox/Replaced/ with a time stamp, so nothing is lost.
    /// The library is merged, not rebuilt: sprites set by hand in other slots stay.
    /// Names that match no hero or boss stay in the inbox with a warning in the Console.
    /// Rerun by hand: menu Heroes/Setup/Process Art Inbox.
    /// </summary>
    public sealed class ArtInbox : AssetPostprocessor
    {
        public const string InboxDir = "Assets/Heroes/Art/Inbox";
        const string ReplacedDir = InboxDir + "/Replaced";
        const string CutDir = "Assets/Heroes/Art/Cutscenes";
        const string PortraitDir = "Assets/Heroes/Art/Portraits";
        const string BossDir = "Assets/Heroes/Art/Bosses";
        static readonly string[] HeroSlots = { "bg", "char", "fx", "figure", "cutin", "splash" };
        static readonly string[] BossSlots = { "bg", "figure", "break", "cutin", "fx", "splash" };
        static bool queued;

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
                if (InInbox(p)) { Queue(); return; }
            foreach (var p in moved)
                if (InInbox(p)) { Queue(); return; }
        }

        static bool InInbox(string p) =>
            p.StartsWith(InboxDir + "/") && !p.StartsWith(ReplacedDir + "/") && p.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase);

        // Moving assets inside the import callback is not allowed, so the work runs on the next editor tick.
        static void Queue()
        {
            if (queued) return;
            queued = true;
            EditorApplication.delayCall += () => { queued = false; Process(); };
        }

        [MenuItem("Heroes/Setup/Process Art Inbox")]
        public static void Process()
        {
            if (!AssetDatabase.IsValidFolder(InboxDir)) return;
            var heroes = new HashSet<string>(); var bosses = new HashSet<string>();
            foreach (var col in Data.Heroes) foreach (var h in col) heroes.Add(HeroArtLibrary.Slug(h.Name));
            foreach (var b in Data.Bosses) bosses.Add(HeroArtLibrary.Slug(b.Name));
            // Art for heroes or bosses renamed in the catalog still routes if its folder already exists.
            if (Directory.Exists(CutDir)) foreach (var d in Directory.GetDirectories(CutDir)) heroes.Add(Path.GetFileName(d));
            if (Directory.Exists(BossDir)) foreach (var d in Directory.GetDirectories(BossDir)) bosses.Add(Path.GetFileName(d));

            var routed = new List<string>();
            foreach (var file in Directory.GetFiles(InboxDir, "*.png"))
            {
                var src = file.Replace('\\', '/');
                var name = Path.GetFileNameWithoutExtension(src).ToLowerInvariant();
                var dest = Route(name, heroes, bosses);
                if (dest == null)
                {
                    Debug.LogWarning($"[HeroesArt] Inbox: '{name}.png' matches no hero or boss slot. Name it slug.png or slug-slot.png, e.g. vessa-coalheart-splash.png.");
                    continue;
                }
                EnsureFolder(Path.GetDirectoryName(dest).Replace('\\', '/'));
                if (File.Exists(dest))
                {
                    EnsureFolder(ReplacedDir);
                    var keep = $"{ReplacedDir}/{Path.GetFileNameWithoutExtension(dest)}-{System.DateTime.Now:yyyyMMdd-HHmmss}.png";
                    var e1 = AssetDatabase.MoveAsset(dest, keep);
                    if (!string.IsNullOrEmpty(e1)) { Debug.LogError("[HeroesArt] Inbox: could not set aside " + dest + ": " + e1); continue; }
                }
                var err = AssetDatabase.MoveAsset(src, dest);
                if (!string.IsNullOrEmpty(err)) { Debug.LogError("[HeroesArt] Inbox: could not move " + src + ": " + err); continue; }
                Debug.Log($"[HeroesArt] Inbox: {name}.png -> {dest}");
                routed.Add(dest);
            }
            // The files just routed always take their slot, even over a sprite set by hand (the drop says what you want).
            if (routed.Count > 0) ArtImport.Rebuild(routed.ToArray());
        }

        /// <summary>Slot path for an inbox file name (without extension), or null when it matches nothing.</summary>
        public static string Route(string name, ICollection<string> heroes, ICollection<string> bosses)
        {
            if (heroes.Contains(name)) return $"{PortraitDir}/{name}.png";
            if (bosses.Contains(name)) return $"{BossDir}/{name}/{name}.png";
            foreach (var slot in HeroSlots)
            {
                if (!name.EndsWith("-" + slot)) continue;
                var slug = name.Substring(0, name.Length - slot.Length - 1);
                if (heroes.Contains(slug)) return $"{CutDir}/{slug}/{name}.png";
            }
            foreach (var slot in BossSlots)
            {
                if (!name.EndsWith("-" + slot)) continue;
                var slug = name.Substring(0, name.Length - slot.Length - 1);
                if (bosses.Contains(slug)) return $"{BossDir}/{slug}/{name}.png";
            }
            return null;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
