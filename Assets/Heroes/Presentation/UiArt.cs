using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Painted UI pieces from docs/ui-art-list.md. Each returns the sprite at Resources/UI/&lt;name&gt; made 9-slice in
    /// code with the listed border, or null when the file is not there yet; the caller then draws its own code-made
    /// version. A PNG that imported as a plain texture (Resources/UI is outside the art importer) is turned into a
    /// sprite here, so no import setting is needed.
    /// </summary>
    public static class UiArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>The painted piece with a 9-slice border of <paramref name="border"/> px on every side (0 = none), or null.</summary>
        public static Sprite Get(string name, float border = 0)
        {
            if (cache.TryGetValue(name, out var hit)) return hit;
            Sprite s = Resources.Load<Sprite>("UI/" + name);
            Texture2D tex = s != null ? s.texture : Resources.Load<Texture2D>("UI/" + name);
            if (tex != null && (s == null || (border > 0 && s.border == Vector4.zero)))
            {
                var r = s != null ? s.rect : new Rect(0, 0, tex.width, tex.height);
                float b = Mathf.Min(border, r.width * 0.5f - 1, r.height * 0.5f - 1);
                s = Sprite.Create(tex, r, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b > 0 ? new Vector4(b, b, b, b) : Vector4.zero);
                s.name = name; s.hideFlags = HideFlags.DontSave;
            }
            cache[name] = s;
            return s;
        }

        // the painted rows of power marks, left to right, by the power's key (docs/art-requests-1.md, 26 and 27; the last two
        // rows are asked for at the end of docs/hero-piece-mode-built.md and show by themselves once the files are there)
        static readonly string[][] pieceIcons = { new[] { "anvil", "spring", "bark", "lightfeet", "thread" }, new[] { "flare", "tidepool", "watering", "glint", "shade" }, new[] { "hearth", "hook", "graft", "temper", "stonefall" }, new[] { "scythe", "ditto" } };

        /// <summary>The mark of a hero piece's power (PiecePowerDef.Key), white, to be tinted; null without the painting or for an unknown key.</summary>
        public static Sprite PieceIcon(string key)
        {
            if (key == "buoy") key = "spring";   // both heal and are Mirel's; she has one painted mark
            if (key == "cover") key = "bark"; if (key == "ambush") key = "hook"; if (key == "shortfuse") key = "anvil"; if (key == "fang") key = "hook"; if (key == "seedpod") key = "watering";
            if (key == "afterimage") key = "thread";   // Wren's two, the same way
            for (int s = 0; s < pieceIcons.Length; s++)
            {
                int i = System.Array.IndexOf(pieceIcons[s], key);
                if (i >= 0) return Part("piece-icons-" + (s + 1), key, new Rect(i / (float)pieceIcons[s].Length, 0, 1f / pieceIcons[s].Length, 1));
            }
            return null;
        }

        /// <summary>
        /// Part of a painted piece as its own sprite: <paramref name="share"/> is x, y, width, height as shares of the image
        /// (y from the bottom), with a 9-slice border in px. Null when the piece is not there.
        /// </summary>
        public static Sprite Part(string name, string part, Rect share, float border = 0)
        {
            string key = name + "#" + part;
            if (cache.TryGetValue(key, out var hit)) return hit;
            var whole = Get(name); Sprite s = null;
            if (whole != null)
            {
                var r = whole.rect;
                var sub = new Rect(Mathf.Round(r.x + share.x * r.width), Mathf.Round(r.y + share.y * r.height), Mathf.Round(share.width * r.width), Mathf.Round(share.height * r.height));
                float b = Mathf.Min(border, sub.width * 0.5f - 1, sub.height * 0.5f - 1);
                s = Sprite.Create(whole.texture, sub, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b > 0 ? new Vector4(b, b, b, b) : Vector4.zero);
                s.name = key; s.hideFlags = HideFlags.DontSave;
            }
            cache[key] = s;
            return s;
        }

        /// <summary>Forget what was loaded, so files added while the game runs are picked up.</summary>
        public static void ClearCache() { cache.Clear(); }

        // Layout B, hero side (heroes worker).
        public static Sprite Ledge => Get("ui-ledge");
        public static Sprite Panel => Get("ui-panel", 48);
        public static Sprite PanelReady => Get("ui-panel-ready", 48);
        public static Sprite BarFrame => Get("ui-bar-frame", 24);
        public static Sprite Bubble => Get("ui-bubble", 40);
        // ui-bubble is 256 x 112: the body is the top 92 rows, the tail hangs under its middle (x 108..148, bottom 26 rows).
        // Sliced whole, the tail stretches with the width, so the body and the tail are drawn apart.
        /// <summary>The painted bubble body without its tail, 9-sliced.</summary>
        public static Sprite BubbleBody => Part("ui-bubble", "body", new Rect(0f, 20f / 112f, 1f, 92f / 112f), 30);
        /// <summary>The painted bubble tail alone (its top rows overlap the body's bottom rim), drawn unsliced.</summary>
        public static Sprite BubbleTail => Part("ui-bubble", "tail", new Rect(108f / 256f, 0f, 40f / 256f, 26f / 112f));
        public static Sprite BoardFrame => Get("ui-board-frame", 56);
        public static Sprite Cell => Get("ui-cell");
        public static Sprite Segment => Get("ui-segment");
        public static Sprite RingTarget => Get("ui-ring-target");
        public static Sprite RingReady => Get("ui-ring-ready");
        public static Sprite RushRing => Get("ui-rush-ring");
        public static Sprite Button => Get("ui-button", 36);

        // Layout B, boss side (boss worker).
        public static Sprite Pill => Get("ui-pill", 30);
        public static Sprite PlateBoss => Get("ui-plate-boss");
        public static Sprite StarDaze => Get("ui-star-daze");
        public static Sprite Spiral => Get("ui-spiral");
        /// <summary>A boss attack or board piece icon (icon-strike, icon-spike, ...), white on transparent, or null.</summary>
        public static Sprite Icon(string kind) => Get("icon-" + kind);
    }
}
