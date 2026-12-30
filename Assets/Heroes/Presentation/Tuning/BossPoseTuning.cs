using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The painted poses of the bosses (Presentation/Boss/BossPosePlayer.cs): where each canvas sits on the old figure, small
    /// corrections per pose, and the motion. The points of every pose (feet or core, eye, striking hand) come from
    /// Resources/Poses/&lt;slug&gt;/points.json, which Tools/pose-art/import_poses.py copies from the art. A boss without an
    /// entry here or without the files keeps its one figure and its drawn arms.
    /// </summary>
    public sealed class BossPoseTuning : TuningAsset
    {
        [Serializable]
        public sealed class Fix
        {
            public BossPoseId pose;
            [Tooltip("Size about the feet.")] public float scale = 1;
            [Tooltip("Move, play pixels.")] public Vector2 move;
            [Tooltip("Where the light on the striking hand sits, canvas pixels; 0 is the tip.")] public Vector2 glow;
        }

        [Serializable]
        public sealed class Look
        {
            [Tooltip("The boss's name.")] public string boss = "";
            [Tooltip("Its folder in Resources/Poses.")] public string slug = "";
            [Tooltip("Canvas pixels for one pixel of the library figure.")] public float scale = 1;
            [Tooltip("Colour of the light on the hand, the smear and the streak to the hero.")] public Color light = Color.white;
            public Color cool = Color.white;
            public Fix[] fixes = new Fix[0];
            public Fix At(BossPoseId p) { foreach (var f in fixes) if (f != null && f.pose == p) return f; return null; }
        }

        public BossPoseMotion motion = new BossPoseMotion();

        [Header("Light on the striking hand while it winds up")]
        [Tooltip("Size while it waits, and just before the hit, play pixels.")] public Vector2 handGlow = new Vector2(90, 170);
        [Range(0, 1)] public float handAlpha = 0.6f;

        [Header("The blow")]
        [Tooltip("Smear from the raised hand to where it lands: width, alpha, seconds.")] public Vector3 smear = new Vector3(90, 0.75f, 0.16f);
        [Tooltip("Streak from the hand to the hero: width and brightness.")] public Vector2 streak = new Vector2(78, 1.5f);
        [Tooltip("The part of a strike below this height, play pixels, is drawn in front of the heroes. It stays under the intent box (lowest edge 1918), and the names are far below.")] public float frontBelow = 1760;

        [Header("The fall")]
        [Tooltip("Width of the dust, play pixels, and its colour.")] public float dust = 620;
        public Color dustColour = new Color(0.42f, 0.38f, 0.34f, 0.8f);

        [Header("Bosses: the health bar covers everything above 2220, so a raised arm or sword crouches to stay in view")]
        public Look[] bosses =
        {
            L("The Hollow Colossus", "hollow-colossus", 0.8f, new Color(0.80f, 0.50f, 1f), new Color(0.35f, 0.55f, 0.2f),
                F(BossPoseId.Windup, 0.88f, 0, -40), F(BossPoseId.Rage, 0.95f, 0, -70)),
            L("The Cinder Swarm", "cinder-swarm", 0.95f, new Color(1f, 0.75f, 0.35f), new Color(1f, 0.3f, 0.08f),
                F(BossPoseId.Rage, 1, -20, -90)),
            L("The Rime Warden", "rime-warden", 0.76f, new Color(0.8f, 0.95f, 1f), new Color(0.25f, 0.6f, 1f),
                F(BossPoseId.Windup, 0.82f, 0, -60, 921, 420)),
            L("The Veil Tyrant", "veil-tyrant", 0.76f, new Color(1f, 0.85f, 0.5f), new Color(0.85f, 0.2f, 0.35f),
                F(BossPoseId.Windup, 0.88f, 0, -40), F(BossPoseId.Rage, 0.9f, 0, -60)),
            L("The Last Folio", "last-folio", 1f, new Color(1f, 0.93f, 0.78f), new Color(0.55f, 0.3f, 0.95f),
                F(BossPoseId.Windup, 0.92f, 0, 0)),
        };

        static Look L(string boss, string slug, float scale, Color light, Color cool, params Fix[] fixes) => new Look { boss = boss, slug = slug, scale = scale, light = light, cool = cool, fixes = fixes };
        static Fix F(BossPoseId p, float scale, float x, float y, float gx = 0, float gy = 0) => new Fix { pose = p, scale = scale, move = new Vector2(x, y), glow = new Vector2(gx, gy) };

        public Look Find(string boss) { foreach (var l in bosses) if (l != null && l.boss == boss) return l; return null; }
    }
}
