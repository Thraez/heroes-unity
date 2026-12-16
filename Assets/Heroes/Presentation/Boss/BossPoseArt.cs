using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The pose pictures of the boss in the fight (Resources/Poses/&lt;slug&gt;/&lt;pose&gt;.png) and their points. Only one boss's are
    /// in memory: its view loads them in Build and frees them when it is destroyed. The base pose is the library figure, so
    /// it has no file here. A boss with any file missing has none.
    /// </summary>
    public sealed class BossPoseArt
    {
        static readonly string[] Files = { "base", "windup", "strike", "rage", "hurt", "fallen" };

        [Serializable] public sealed class Row { public string pose; public Vector2 anchor, eye, tip; }
        [Serializable] public sealed class Points { public Vector2 canvas; public Row[] poses; }

        /// <summary>Sets in memory now: one while a boss stands, so a swap that forgets to free shows here.</summary>
        public static int Live { get; private set; }

        readonly Sprite[] art = new Sprite[Files.Length]; readonly bool[] made = new bool[Files.Length];
        readonly Row[] rows = new Row[Files.Length];
        bool freed;
        public Vector2 Canvas { get; private set; }

        public static string PathOf(string slug, BossPoseId p) => HeroPoseArt.Folder + "/" + slug + "/" + Files[(int)p];
        public Sprite Get(BossPoseId p) => art[(int)p];
        public Row At(BossPoseId p) => rows[(int)p];

        /// <summary>The points file of a boss, or null.</summary>
        public static Points Read(string slug)
        {
            var t = Resources.Load<TextAsset>(HeroPoseArt.Folder + "/" + slug + "/points");
            return t == null ? null : JsonUtility.FromJson<Points>(t.text);
        }

        public static BossPoseArt Load(string slug)
        {
            var pts = Read(slug); if (pts == null || pts.poses == null || pts.canvas.x <= 0) return null;
            var a = new BossPoseArt { Canvas = pts.canvas }; Live++;
            foreach (var r in pts.poses) { int i = Array.IndexOf(Files, r.pose); if (i >= 0) a.rows[i] = r; }
            bool whole = a.rows[0] != null;
            for (int i = 1; i < Files.Length && whole; i++)
            {
                a.art[i] = HeroPoseArt.Load(PathOf(slug, (BossPoseId)i), out a.made[i]);
                if (a.art[i] != null && a.rows[i] != null) continue;
                whole = false; Debug.LogWarning("[Poses] no " + PathOf(slug, (BossPoseId)i) + ": the boss keeps its one figure");
            }
            if (whole) return a;
            a.Free(); return null;
        }

        /// <summary>Frees the pictures. No image may show them any more.</summary>
        public void Free()
        {
            if (freed) return;
            freed = true; Live--;
            for (int i = 1; i < art.Length; i++)
            {
                var sp = art[i]; if (sp == null) continue;
                var tex = sp.texture; art[i] = null;
                if (made[i]) UnityEngine.Object.Destroy(sp); else Resources.UnloadAsset(sp);
                if (tex != null) Resources.UnloadAsset(tex);
            }
        }
    }
}
