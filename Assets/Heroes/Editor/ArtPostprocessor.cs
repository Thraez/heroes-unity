using System.IO;
using UnityEditor;

namespace Heroes.Editor
{
    /// <summary>
    /// Gives every PNG under Assets/Heroes/Art/ the sprite import settings on its first import, so a file dragged straight
    /// into the Project window can go into an art library slot without running Import Art first. Files that already have
    /// import settings (a .meta) are left alone, so a setting changed by hand stays.
    /// Cut-out slots keep alpha; files ending in -bg, -cutin or -splash are opaque.
    /// </summary>
    public sealed class ArtPostprocessor : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/Heroes/Art/";
        /// <summary>Painted UI pieces the game loads by name (docs/ui-art-list.md).</summary>
        public const string UiRoot = "Assets/Heroes/Resources/UI/";
        /// <summary>Painted effect textures the effects load by name (docs/vfx-art-list.md, VFX/FxArt.cs).</summary>
        public const string VfxRoot = "Assets/Heroes/Resources/VFX/";
        static readonly string[] Opaque = { "bg", "cutin", "splash" };

        void OnPreprocessTexture()
        {
            if (!(assetPath.StartsWith(ArtRoot) || assetPath.StartsWith(UiRoot) || assetPath.StartsWith(VfxRoot)) || !assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) return;
            if (!assetImporter.importSettingsMissing) return;
            if (assetImporter is TextureImporter ti) Apply(ti, assetPath);
        }

        /// <summary>True when the importer does not have the sprite settings for this file yet.</summary>
        public static bool NeedsSetup(TextureImporter ti, string path)
        {
            bool opaque = IsOpaque(path);
            return ti.textureType != TextureImporterType.Sprite || ti.alphaIsTransparency == opaque || ti.mipmapEnabled || ti.maxTextureSize != 2048;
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
            }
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
