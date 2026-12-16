using System;
using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Where the poses of one hero sit and how they look: Resources/Poses/&lt;slug&gt;/points.json, which
    /// Tools/pose-art/import_poses.py writes from the art. A folder with that file and all needed pictures is all a hero
    /// needs. Choices made by eye (a size correction, the smear) are in Tools/pose-art/heroes.json.
    /// </summary>
    public sealed class HeroPoseLook
    {
        /// <summary>What the strike leaves in the air.</summary>
        public enum Smear { Arc, Straight, Ground }

        [Serializable]
        public sealed class Point
        {
            /// <summary>The pose's file name.</summary>
            public string pose;
            /// <summary>The head's middle and the end of the prop, where an attack starts, canvas pixels from the top left.</summary>
            public Vector2 head, tip;
            /// <summary>Size correction about the hips, for a pose painted a little small.</summary>
            public float scale = 1;
            /// <summary>Sideways move, play pixels.</summary>
            public float shift;
        }

        [Serializable]
        sealed class File { public Vector2 canvas, hip; public float scale = 1; public bool idleB, wideStrike; public string smear; public Point[] poses; }

        public string slug;
        public Vector2 canvas;
        /// <summary>Where the canvas's hips lie on the hero's library figure, its pixels from the top left.</summary>
        public Vector2 hip;
        /// <summary>Canvas pixels for one pixel of the library figure.</summary>
        public float scale = 1;
        /// <summary>The second idle pose is close enough to the base to swap without a jump.</summary>
        public bool idleB;
        public Smear smear;
        /// <summary>The strike is wider than the hero's place in the row: in a match it goes behind its neighbours.</summary>
        public bool wideStrike;
        readonly Point[] points = new Point[Names.Length];

        /// <summary>The pictures' file names, in the order of <see cref="HeroPose"/>.</summary>
        public static readonly string[] Names = { "base", "idle-b", "windup", "strike", "follow", "hurt", "down", "cheer", "strike2" };

        public Point At(HeroPose p) => points[(int)p];

        /// <summary>True when this hero must have the picture of this pose: all but the second idle and the second strike, which are extras.</summary>
        public bool Needs(HeroPose p) => p == HeroPose.IdleB ? idleB : p == HeroPose.Strike2 ? At(p) != null : true;

        static readonly Dictionary<string, HeroPoseLook> read = new Dictionary<string, HeroPoseLook>();

        /// <summary>The look of a hero, or null for one without a points file.</summary>
        public static HeroPoseLook Find(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return null;
            if (!read.TryGetValue(slug, out var l)) { var t = Resources.Load<TextAsset>(HeroPoseArt.Folder + "/" + slug + "/points"); read[slug] = l = t == null ? null : Parse(slug, t.text); }
            return l;
        }

        /// <summary>Forgets what was read, so a file imported again counts from the next fight on.</summary>
        public static void Forget() => read.Clear();

        /// <summary>Null when the file is not a hero's (a boss's has no hip) or lacks a point the poses need.</summary>
        public static HeroPoseLook Parse(string slug, string json)
        {
            var f = JsonUtility.FromJson<File>(json); if (f == null || f.poses == null || f.hip == Vector2.zero || f.scale <= 0) return null;
            var l = new HeroPoseLook { slug = slug, canvas = f.canvas, hip = f.hip, scale = f.scale, idleB = f.idleB, wideStrike = f.wideStrike };
            if (!string.IsNullOrEmpty(f.smear) && Enum.TryParse(f.smear, true, out Smear s)) l.smear = s;
            foreach (var p in f.poses) { int i = Array.IndexOf(Names, p.pose); if (i >= 0) l.points[i] = p; }
            for (int i = 0; i < Names.Length; i++)
                if (l.points[i] == null && l.Needs((HeroPose)i)) { Debug.LogWarning("[Poses] " + slug + "/points.json has no " + Names[i] + ": the hero keeps the old figure"); return null; }
            return l;
        }
    }
}
