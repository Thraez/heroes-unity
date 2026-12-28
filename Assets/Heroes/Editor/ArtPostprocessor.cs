using System.IO;
using UnityEditor;

namespace Heroes.Editor
{
    /// <summary>
    /// Gives every PNG under Assets/Heroes/Art/ the sprite import settings on its first import, so a file dragged straight
    /// into the Project window can go into an art library slot without running Import Art first. Files that already have
    /// import settings (a .meta) are left alone, so a setting changed by hand stays.
    /// Cut-out slots keep alpha; files ending in -bg, -cutin or -splash are opaque.
    /// The Android size and format are the exception: every file gets them on every import unless an Android override was set
    /// by hand, so art imported before Android was part of the project is covered too.
    /// </summary>
    public sealed class ArtPostprocessor : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/Heroes/Art/";
        /// <summary>Painted UI pieces the game loads by name (docs/ui-art-list.md).</summary>
        public const string UiRoot = "Assets/Heroes/Resources/UI/";
        /// <summary>Painted effect textures the effects load by name (docs/vfx-art-list.md, VFX/FxArt.cs).</summary>
        public const string VfxRoot = "Assets/Heroes/Resources/VFX/";
        /// <summary>The animation poses of the heroes in the row, one folder a hero, loaded by name for the team that fights (Presentation/Poses).</summary>
        public const string PoseRoot = "Assets/Heroes/Resources/Poses/";
        static readonly string[] Opaque = { "bg", "cutin", "splash" };

        void OnPreprocessTexture()
        {
            if (!(assetPath.StartsWith(ArtRoot) || assetPath.StartsWith(UiRoot) || assetPath.StartsWith(VfxRoot) || assetPath.StartsWith(PoseRoot)) || !assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) return;
            if (!(assetImporter is TextureImporter ti)) return;
            if (assetImporter.importSettingsMissing) Apply(ti, assetPath);
            if (!ti.GetPlatformTextureSettings("Android").overridden) ti.SetPlatformTextureSettings(Android(assetPath));
        }

        /// <summary>Raise it when the Android settings below change: Unity then imports the textures again.</summary>
        public override uint GetVersion() => 1;

        /// <summary>
        /// The Android import of a picture. All of it is loaded at once (HeroArtLibrary holds every sprite), so the size in
        /// memory counts. Paintings: ASTC 6x6, 0.45 bytes a pixel against 1 for the 4x4 blocks CompressedHQ would pick.
        /// UI pieces and single effect pieces have hard edges and soft glows that show blocks, and are small: 4x4. The moving effect
        /// sheets (flip-*) are the bulk of what a fight loads and each frame shows for a thirtieth of a second: 5x5, 0.64 bytes a pixel, but for the few in FxArt.PhoneBlock.
        /// SheetPackingTests holds the three sizes side by side. Hero portraits
        /// are shown small, so 1024 is enough; the rest keeps its size (the figures are 1536 tall and fill the screen).
        /// </summary>
        public static TextureImporterPlatformSettings Android(string path)
        {
            bool painting = path.StartsWith(ArtRoot) || path.StartsWith(PoseRoot);
            return new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true,
                maxTextureSize = path.StartsWith(ArtRoot + "Portraits/") ? 1024 : 2048,
                format = painting ? TextureImporterFormat.ASTC_6x6 : path.StartsWith(VfxRoot + "flip-") && Heroes.VFX.FxArt.PhoneBlock(Path.GetFileNameWithoutExtension(path)) == 5 ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_4x4,
                compressionQuality = (int)UnityEditor.TextureCompressionQuality.Normal,
            };
        }

        /// <summary>Writes the Android settings above into the import files of the effect sheets that still have older ones.</summary>
        [UnityEditor.MenuItem("Heroes/Art/Repack effect sheets for Android")]
        public static void RepackSheets()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("flip- t:Texture2D", new[] { VfxRoot.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid); if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                var want = Android(path); if (ti.GetPlatformTextureSettings("Android").format == want.format) continue;
                ti.SetPlatformTextureSettings(want); ti.SaveAndReimport(); n++;
            }
            UnityEngine.Debug.Log("[HeroesArt] repacked " + n + " effect sheets");
        }

        /// <summary>True when the importer does not have the sprite settings for this file yet.</summary>
        public static bool NeedsSetup(TextureImporter ti, string path)
        {
            bool opaque = IsOpaque(path);
            return ti.textureType != TextureImporterType.Sprite || ti.alphaIsTransparency == opaque || ti.mipmapEnabled || ti.maxTextureSize != 2048
                || (Tiles(path) && ti.wrapModeU != UnityEngine.TextureWrapMode.Repeat);
        }

        /// <summary>Set the sprite import settings. Does not reimport; the caller does when outside an import.</summary>
        public static void Apply(TextureImporter ti, string path)
        {
            bool opaque = IsOpaque(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = !opaque;
            ti.alphaSource = opaque ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            if (path.StartsWith(VfxRoot))
            {
                // effect sheets: colour in sRGB, clamped so a cell edge never picks up the far side of the sheet
                ti.sRGBTexture = true;
                ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                if (Tiles(path)) ti.wrapModeU = UnityEngine.TextureWrapMode.Repeat;   // strips that scroll sideways
            }
        }

        /// <summary>The painted strips whose left and right ends match, so an effect can scroll or repeat them.</summary>
        static bool Tiles(string path)
        {
            if (!path.StartsWith(VfxRoot)) return false;
            string name = Path.GetFileNameWithoutExtension(path);
            return name == "dusk-thread" || name == "veil-beam" || name == "rime-sleet" || name == "tide-wash";
        }

        static bool IsOpaque(string path)
        {
            if (path.StartsWith(VfxRoot)) return false;   // every effect texture is cut out (tide-splash is not a splash screen)
            string name = Path.GetFileNameWithoutExtension(path);
            foreach (var o in Opaque) if (name.EndsWith("-" + o)) return true;
            return false;
        }
    }
}
