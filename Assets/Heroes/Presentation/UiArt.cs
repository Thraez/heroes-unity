using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Painted UI pieces from docs/ui-art-list.md. Get returns Resources/UI/&lt;name&gt; as a sprite, 9-sliced in code with
    /// the listed border (so no import setting is needed), or null when the file is not there yet, in which case the
    /// caller draws its own code-made version. Results, misses included, are cached.
    /// </summary>
    public static class UiArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>The painted piece, or null. border is the 9-slice border in px (0 for a plain picture).</summary>
        public static Sprite Get(string name, float border = 0)
        {
            string key = name + "|" + border;
            if (cache.TryGetValue(key, out var hit)) return hit;
            Sprite sp = null;
            var src = Resources.Load<Sprite>("UI/" + name);
            Texture2D tex = src != null ? src.texture : Resources.Load<Texture2D>("UI/" + name);
            if (tex != null)
            {
                var rect = src != null ? src.rect : new Rect(0, 0, tex.width, tex.height);
                if (border <= 0 && src != null) sp = src;
                else
                {
                    float b = Mathf.Min(border, rect.width * 0.5f - 1, rect.height * 0.5f - 1);
                    sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b > 0 ? new Vector4(b, b, b, b) : Vector4.zero);
                    sp.name = name; sp.hideFlags = HideFlags.DontSave;
                }
            }
            cache[key] = sp;
            return sp;
        }

        /// <summary>Forgets every lookup, so pieces dropped in while the game runs are picked up.</summary>
        public static void Clear() { cache.Clear(); }
    }
}
