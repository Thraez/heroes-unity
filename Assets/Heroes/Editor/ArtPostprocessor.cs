using System.IO;
using UnityEditor;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Gives every PNG under Assets/Heroes/Art/ the sprite import settings on its first import, so a file dragged straight
    /// into the Project window can go into an art library slot without running Import Art first. Files that already have
    /// import settings (a .meta) are left alone, so a setting changed by hand stays.
    /// Cut-out slots keep alpha; files ending in -bg, -cutin or -splash are opaque.
    /// The Android size and format are the exception: every file gets them on every import unless it has an Android override
    /// already, so art imported before Android was part of the project is covered too.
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
            if (!Ours(assetPath)) return;
            if (!(assetImporter is TextureImporter ti)) return;
            if (assetImporter.importSettingsMissing) Apply(ti, assetPath);
            if (!ti.GetPlatformTextureSettings("Android").overridden) ti.SetPlatformTextureSettings(Android(assetPath));
        }

        /// <summary>Raise it when what happens during an import changes: Unity then imports the textures again.</summary>
        public override uint GetVersion() => 3;

        /// <summary>
        /// Android only: empties the parts of a picture nobody can see, since they cost as much in the app as the rest.
        /// In a cut-out that is the see-through area: the import paints colour into it, which is noise to the packing and made up a tenth
        /// of the app. A block goes black only when it and all its neighbours are fully see-through, so the colour the edge of
        /// the figure blends with stays. In a close-up (-cutin) it is the rows above and below the band (<see cref="KeptRows"/>).
        /// </summary>
        void OnPostprocessTexture(Texture2D tex)
        {
            if (!Ours(assetPath) || context.selectedBuildTarget != BuildTarget.Android) return;
            var px = tex.GetPixels32(); int cleared = 0; string name = Path.GetFileNameWithoutExtension(assetPath);
            if (name.EndsWith("-cutin"))
            {
                var keep = KeptRows(name.Substring(0, name.Length - 6), tex.height / (float)tex.width);
                for (int y = 0; y < tex.height; y++)   // pixel rows run from the bottom, the shares from the top
                {
                    float at = 1 - (y + 0.5f) / tex.height; if (at >= keep.x && at <= keep.y) continue;
                    for (int x = 0; x < tex.width; x++) px[y * tex.width + x] = new Color32(0, 0, 0, 255);
                    cleared++;
                }
            }
            else if (!IsOpaque(assetPath)) cleared = EmptyUnseen(px, tex.width, tex.height, Block(Android(assetPath).format));
            if (cleared > 0) tex.SetPixels32(px);
        }

        // The bosses' close-ups: the middle of the band from the bottom of the plate, and half of what it shows, both as shares of
        // the height (PlayCutin in the four boss files, with their tuning).
        static readonly System.Collections.Generic.Dictionary<string, Vector2> bossBands = new System.Collections.Generic.Dictionary<string, Vector2>
        {
            ["cinder-swarm"] = new Vector2(0.546f, 0.27f), ["hollow-colossus"] = new Vector2(0.595f, 0.192f), ["rime-warden"] = new Vector2(0.6f, 0.192f), ["veil-tyrant"] = new Vector2(0.735f, 0.192f),
            ["last-folio"] = new Vector2(0.6f, 0.192f),
        };
        const float Spare = 0.03f;   // kept on both sides of what shows today

        /// <summary>
        /// The rows of a close-up that stay on a phone, as shares of its height from the top: what the band shows and a little
        /// more. AppSizeTests holds them against the tuning, so a band made taller or moved fails there first, and so do moved eyes
        /// (CutinBeat's tables): then raise GetVersion, or a phone keeps the old rows.
        /// </summary>
        public static Vector2 KeptRows(string slug, float tallPerWide)
        {
            Vector2 seen;
            if (bossBands.TryGetValue(slug, out var b)) seen = new Vector2(1 - b.x - b.y, 1 - b.x + b.y);
            else seen = Heroes.Presentation.CutinBeat.SeenRows(slug, tallPerWide, 1836, 670, 1.02f);   // least zoom: the most rows
            return new Vector2(Mathf.Max(0, seen.x - Spare), Mathf.Min(1, seen.y + Spare));
        }

        /// <summary>Clears the blocks of <paramref name="block"/> pixels that are see-through with all eight neighbours. Gives back how many.</summary>
        public static int EmptyUnseen(Color32[] px, int width, int height, int block)
        {
            int bw = (width + block - 1) / block, bh = (height + block - 1) / block, n = 0; var seen = new bool[bw * bh];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) if (px[y * width + x].a > 0) seen[y / block * bw + x / block] = true;
            for (int by = 0; by < bh; by++)
                for (int bx = 0; bx < bw; bx++)
                {
                    bool near = false;
                    for (int y = Mathf.Max(0, by - 1); y <= Mathf.Min(bh - 1, by + 1) && !near; y++) for (int x = Mathf.Max(0, bx - 1); x <= Mathf.Min(bw - 1, bx + 1); x++) if (seen[y * bw + x]) { near = true; break; }
                    if (near) continue;
                    n++; for (int y = by * block; y < Mathf.Min(height, (by + 1) * block); y++) for (int x = bx * block; x < Mathf.Min(width, (bx + 1) * block); x++) px[y * width + x] = default;
                }
            return n;
        }

        static int Block(TextureImporterFormat f) => f == TextureImporterFormat.ASTC_4x4 ? 4 : f == TextureImporterFormat.ASTC_5x5 ? 5 : f == TextureImporterFormat.ASTC_6x6 ? 6 : 8;

        static bool Ours(string path) => (path.StartsWith(ArtRoot) || path.StartsWith(UiRoot) || path.StartsWith(VfxRoot) || path.StartsWith(PoseRoot)) && path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// The Android import of a picture: its largest size and how hard it is packed. The side of the ASTC blocks says how hard:
        /// 4x4 is 1 byte a pixel, 5x5 0.64, 6x6 0.45 and 8x8 0.25. Every choice was made by eye, side by side at phone size and
        /// at twice that; the reasons and the sizes are in docs/app-size.md.
        /// </summary>
        public static TextureImporterPlatformSettings Android(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            var format = AndroidFormat(path, name);
            return new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = AndroidSize(path, name), format = format,
                // at 8x8 Normal leaves a few wrong dark pixels on bright edges; Best only takes longer to import
                compressionQuality = (int)(format == TextureImporterFormat.ASTC_8x8 ? UnityEditor.TextureCompressionQuality.Best : UnityEditor.TextureCompressionQuality.Normal),
            };
        }

        // A hero's portrait is at most 388 canvas pixels wide (the cards of the Heroes page), 517 on a phone 1440 wide. A boss's
        // portrait only shows in round frames of up to 132. Everything else keeps its size: it fills the screen or is small already.
        static int AndroidSize(string path, string name)
        {
            if (path.StartsWith(ArtRoot + "Portraits/")) return 768;
            if (path.StartsWith(ArtRoot + "Bosses/") && name == Path.GetFileName(Path.GetDirectoryName(path))) return 512;
            return 2048;
        }

        static TextureImporterFormat AndroidFormat(string path, string name)
        {
            if (path.StartsWith(ArtRoot) || path.StartsWith(PoseRoot))   // paintings: faces, cut edges and the fine threads of a hero's backdrop break up at 8x8, the bosses' dimmed backdrops do not
                return path.StartsWith(ArtRoot + "Bosses/") && name.EndsWith("-bg") ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6;
            if (path.StartsWith(VfxRoot)) return name.StartsWith("flip-") && Heroes.VFX.FxArt.PhoneBlock(name) == 4 ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_5x5;
            if (name.StartsWith("ui-map-") || name.StartsWith("ui-place-") || name == "ui-menu-bg") return TextureImporterFormat.ASTC_8x8;   // paintings that fill the screen
            return TextureImporterFormat.ASTC_4x4;   // frames, buttons and icons: hard edges, and small
        }

        /// <summary>
        /// Writes the Android settings above into the import files of all art that still has older ones. Run it after changing them.
        /// Batchmode: -executeMethod Heroes.Editor.ArtPostprocessor.Repack.
        /// </summary>
        [MenuItem("Heroes/Art/Repack art for Android")]
        public static void Repack()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot.TrimEnd('/'), UiRoot.TrimEnd('/'), VfxRoot.TrimEnd('/'), PoseRoot.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid); if (!Ours(path) || !(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                var want = Android(path); var has = ti.GetPlatformTextureSettings("Android");
                bool outline = HasPhysicsOutline(ti);
                if (!outline && has.overridden && has.format == want.format && has.maxTextureSize == want.maxTextureSize && has.compressionQuality == want.compressionQuality) continue;
                if (outline) NoPhysicsOutline(ti);
                ti.SetPlatformTextureSettings(want); EditorUtility.SetDirty(ti); AssetDatabase.WriteImportSettingsIfDirty(path); n++;
            }
            AssetDatabase.Refresh();
            Debug.Log("[HeroesArt] repacked " + n + " pictures for Android");
        }

        /// <summary>True when the import makes an outline of the picture for 2D physics. The game has no physics, and all outlines together were 1.3 MB.</summary>
        public static bool HasPhysicsOutline(TextureImporter ti) { var t = new TextureImporterSettings(); ti.ReadTextureSettings(t); return t.spriteGenerateFallbackPhysicsShape; }

        static void NoPhysicsOutline(TextureImporter ti) { var t = new TextureImporterSettings(); ti.ReadTextureSettings(t); t.spriteGenerateFallbackPhysicsShape = false; ti.SetTextureSettings(t); }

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
            NoPhysicsOutline(ti);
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
            string name = Path.GetFileNameWithoutExtension(path); if (name.StartsWith("ui-place-")) return true;
            foreach (var o in Opaque) if (name.EndsWith("-" + o)) return true;
            return false;
        }
    }
}
