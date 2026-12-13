using System.IO;
using Heroes.Presentation;
using UnityEditor;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Copies painted hero art from the lane-game-vfx repo (read only, owned by another session) and boss art from
    /// Art/Bosses into the project, sets sprite import settings and rebuilds Resources/HeroArtLibrary.asset.
    /// Safe to rerun. Batchmode: -executeMethod Heroes.Editor.ArtImport.Run
    /// </summary>
    public static class ArtImport
    {
        const string Src = "C:/Users/pvpro/Documents/lane-game-vfx/art";
        const string CutDir = "Assets/Heroes/Art/Cutscenes";
        const string PortraitDir = "Assets/Heroes/Art/Portraits";
        const string BossDir = "Assets/Heroes/Art/Bosses";
        const string LibPath = "Assets/Heroes/Resources/HeroArtLibrary.asset";
        static readonly string[] HeroSlugs = { "vessa-coalheart", "thorne-mossback" };
        static readonly string[] Opaque = { "bg", "cutin", "splash" };

        [MenuItem("Heroes/Setup/Import Art")]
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
        /// Imports whatever art is already in Art/Cutscenes, Art/Portraits and Art/Bosses (sprite settings) and rebuilds the
        /// library, without copying from lane-game-vfx. An art inbox calls this after routing its files, so inbox hero
        /// files are never overwritten. Boss slots match docs/boss-chatgpt-messages.md: Art/Bosses/slug/slug.png (bust),
        /// slug-splash, -cutin, -figure, -fx, -bg, -break.
        /// </summary>
        public static void Rebuild()
        {
            Directory.CreateDirectory(BossDir); Directory.CreateDirectory(CutDir); Directory.CreateDirectory(PortraitDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. import settings
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CutDir, PortraitDir, BossDir }))
                Setup(AssetDatabase.GUIDToAssetPath(guid));

            // 3. library
            var lib = AssetDatabase.LoadAssetAtPath<HeroArtLibrary>(LibPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<HeroArtLibrary>(); AssetDatabase.CreateAsset(lib, LibPath); }
            lib.heroes.Clear(); lib.bosses.Clear();
            foreach (var dir in Directory.GetDirectories(CutDir))
            {
                var slug = Path.GetFileName(dir);
                var e = new HeroArtLibrary.Entry { slug = slug };
                e.bg = Load($"{dir}/{slug}-bg.png"); e.@char = Load($"{dir}/{slug}-char.png"); e.fx = Load($"{dir}/{slug}-fx.png");
                e.figure = Load($"{dir}/{slug}-figure.png"); e.cutin = Load($"{dir}/{slug}-cutin.png"); e.splash = Load($"{dir}/{slug}-splash.png");
                e.bust = Load($"{PortraitDir}/{slug}.png");
                lib.heroes.Add(e);
            }
            foreach (var dir in Directory.GetDirectories(BossDir))
            {
                var slug = Path.GetFileName(dir);
                var e = new HeroArtLibrary.Entry { slug = slug };
                e.bg = Load($"{dir}/{slug}-bg.png"); e.figure = Load($"{dir}/{slug}-figure.png"); e.broken = Load($"{dir}/{slug}-break.png");
                e.cutin = Load($"{dir}/{slug}-cutin.png"); e.fx = Load($"{dir}/{slug}-fx.png");
                e.splash = Load($"{dir}/{slug}-splash.png"); e.bust = Load($"{dir}/{slug}.png");
                lib.bosses.Add(e);
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[HeroesArt] library: {lib.heroes.Count} heroes, {lib.bosses.Count} bosses");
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
            if (ti == null) return;
            string name = Path.GetFileNameWithoutExtension(path);
            bool opaque = false; foreach (var o in Opaque) if (name.EndsWith("-" + o)) opaque = true;
            bool dirty = ti.textureType != TextureImporterType.Sprite || ti.alphaIsTransparency == opaque || ti.mipmapEnabled || ti.maxTextureSize != 2048;
            if (!dirty) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = !opaque;
            ti.alphaSource = opaque ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        static Sprite Load(string path) => File.Exists(path) ? AssetDatabase.LoadAssetAtPath<Sprite>(path) : null;
    }
}
