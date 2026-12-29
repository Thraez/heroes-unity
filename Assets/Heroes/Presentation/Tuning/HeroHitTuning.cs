using System;
using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// How each hero's ability lands, as moving sheets (Abilities/HeroHits.cs): on the boss, and on the heroes it helps. One
    /// look a hero, so two heroes of one element never hit the same way: the sheet differs, or else its size, its turn and
    /// what flies off it. Sola has none: her hit is stopped time, and nothing in it may move. Widths are canvas pixels; the
    /// cells are 256 (finisher and portal 384, the cast sheets 288), so past about twice that a sheet goes soft.
    /// </summary>
    public sealed class HeroHitTuning : TuningAsset
    {
        /// <summary>One sheet and the bits that leave with it.</summary>
        [Serializable]
        public sealed class Look
        {
            [Tooltip("Sheet name (FxArt.Flips).")] public string sheet = "";
            [Tooltip("Colour of a grey sheet; white for the painted ones.")] public Color tint = Color.white;
            public float width = 400;
            [Tooltip("Degrees it is turned.")] public float turn;
            [Tooltip("The turn is added to the way the hit came in.")] public bool aim;
            public bool mirror;
            [Tooltip("Seconds; 0 plays it at its own speed. A looping sheet needs a number.")] public float life;
            public float bright = 1.1f;
            [Tooltip("Height of the point that is put on the target, as a share of the cell: 0.5 is its middle, less is a foot on the ground.")] [Range(0, 1)] public float foot = 0.5f;
            [Tooltip("Canvas pixels from the target.")] public Vector2 offset;
            public float delay;
            [Tooltip("Size at the start and at the end of its life, against the width.")] public Vector2 swell = Vector2.one;

            [Tooltip("Painted bits thrown with it (a square FxArt sheet); empty: none.")] public string bits = "";
            public int count;
            public Vector2 bitSize = new Vector2(20, 40), bitSpeed = new Vector2(200, 650), bitLife = new Vector2(0.45f, 0.8f);
            [Tooltip("Direction and spread, degrees; 90 is up.")] public Vector2 bitWay = new Vector2(90, 360);
            [Tooltip("Pull down; below 0 they rise.")] public float bitFall = 900;
            public Color bitTint = Color.white;
        }

        [Tooltip("Wren and Sola: their painted mark is only the first frames; the sheet takes over. Seconds it stays, seconds at full strength.")] public Vector2 markFlash = new Vector2(0.14f, 0.04f);

        static Color C(float r, float g, float b) => new Color(r, g, b);

        [Header("Ember")]
        [Tooltip("The largest fire hit there is: her own cast sheet. Match shots keep the smaller fire-burst.")]
        public Look[] vessa = { new Look { sheet = "flip-cast-fire", width = 640, bright = 1f, foot = 0.48f } };
        public Look[] pyra = { new Look { sheet = "flip-fire-burst", width = 420, turn = 12, bright = 1.15f, bits = "ember-coal", count = 16, bitSize = new Vector2(16, 34), bitSpeed = new Vector2(60, 300), bitLife = new Vector2(0.8f, 1.4f), bitWay = new Vector2(90, 110), bitFall = -220 } };
        [Tooltip("Tamsin: the charge goes off, a cloud of black powder with the fire inside it. Widths are for the middle of what it can hold; Countdown sizes it.")]
        public Look[] tamsin =
        {
            new Look { sheet = "flip-powder", width = 512, bright = 1f, life = 0.85f },
            new Look { sheet = "flip-fire-burst", width = 430, turn = -20, mirror = true, bright = 1f, life = 0.5f, bits = "ember-coal", count = 14, bitSize = new Vector2(14, 32), bitSpeed = new Vector2(200, 720), bitLife = new Vector2(0.5f, 1f), bitWay = new Vector2(90, 220), bitFall = 1100 },
        };
        [Tooltip("A tall flame that stands on the boss for a moment, with ash.")]
        public Look[] brann = { new Look { sheet = "flip-fire-stream", width = 320, life = 0.75f, bright = 1.1f, foot = 0.1f, offset = new Vector2(0, -130), swell = new Vector2(0.7f, 1.1f), bits = "fx-dust", count = 8, bitTint = C(0.34f, 0.28f, 0.28f), bitSize = new Vector2(30, 64), bitSpeed = new Vector2(60, 240), bitLife = new Vector2(0.7f, 1.1f), bitWay = new Vector2(90, 120), bitFall = -60 } };
        [Tooltip("Brann: embers that rise behind a hero he raises (no sheet, live particles), a soft gold light behind the ones he heals.")]
        public Look brannRaised = new Look { bits = "ember-coal", count = 14, bitSize = new Vector2(14, 34), bitSpeed = new Vector2(80, 260), bitLife = new Vector2(0.8f, 1.3f), bitWay = new Vector2(90, 50), bitFall = -120 };
        public Look brannHealed = new Look { sheet = "flip-heal-bloom", tint = C(1f, 0.66f, 0.28f), width = 250, life = 0.9f, bright = 1f, foot = 0.14f };

        [Header("Tide")]
        public Look[] mirel = { new Look { sheet = "flip-cast-water", width = 560, bright = 1f, foot = 0.375f } };
        public Look mirelHealed = new Look { sheet = "flip-heal-bloom", tint = C(0.3f, 0.95f, 0.78f), width = 270, life = 1f, bright = 1f, foot = 0.14f };
        [Tooltip("Smaller than Mirel's, thrown the way his stream came in, with bubbles.")]
        public Look[] pell = { new Look { sheet = "flip-water-burst", width = 350, turn = -90, aim = true, mirror = true, bright = 1f, bits = "tide-bubble", count = 14, bitSize = new Vector2(18, 46), bitSpeed = new Vector2(40, 220), bitLife = new Vector2(0.7f, 1.2f), bitFall = -200 } };
        public Look pellHealed = new Look { sheet = "flip-heal-bloom", tint = C(0.45f, 0.8f, 1f), width = 210, life = 0.8f, bright = 1f, foot = 0.14f };
        [Tooltip("Halda: the deep comes up under the boss, a dark column of water.")]
        public Look[] halda = { new Look { sheet = "flip-fathom-rise", width = 512, bright = 1f, foot = 0.05f, life = 0.78f, bits = "tide-bubble", count = 18, bitSize = new Vector2(16, 44), bitSpeed = new Vector2(80, 300), bitLife = new Vector2(0.8f, 1.4f), bitFall = -240 } };
        [Tooltip("The axe's cut in sea blue, with heavy drops.")]
        public Look[] oska = { new Look { sheet = "flip-slash-arc", tint = C(0.3f, 0.72f, 1f), width = 460, turn = -14, bright = 1.2f, life = 0.5f, bits = "tide-drop", count = 16, bitSize = new Vector2(24, 54), bitSpeed = new Vector2(260, 760), bitWay = new Vector2(60, 130), bitFall = 1900 } };
        [Tooltip("The wave he built breaks on the boss: this wide when it is full.")]
        public Look oskaWave = new Look { sheet = "flip-water-burst", width = 512, turn = 30, mirror = true, bright = 1f };

        [Header("Grove")]
        [Tooltip("The bark slab breaks: brown dust, and the bark his storyboard throws.")]
        public Look[] thorne = { new Look { sheet = "flip-smoke", tint = C(0.62f, 0.47f, 0.3f), width = 330, turn = 0, bright = 1f, life = 0.55f, foot = 0.3f, offset = new Vector2(0, -90) } };
        [Tooltip("Thorne: the roots that break out of the ledge at the front of each runner, behind the heroes.")]
        public Look thorneRoots = new Look { sheet = "flip-root-burst", width = 270, bright = 1f, foot = 0.11f, life = 0.9f };
        [Tooltip("Leaves and thorns burst round the boss and hold it: his own cast sheet, centred on the boss.")]
        public Look[] lio = { new Look { sheet = "flip-cast-leaf", width = 500, bright = 1f } };
        [Tooltip("Lio, Longshot: canes whip round the boss, shut and burst (the older kits keep his leaves).")]
        public Look[] lioThorns = { new Look { sheet = "flip-briar-snap", width = 512, bright = 1.05f, life = 0.6f } };
        [Tooltip("Linnea: petals are drawn into a knot with a flower in it, and burst (FullBloom.cs throws more of them, nearer to us).")]
        public Look[] linnea = { new Look { sheet = "flip-spring-burst", width = 512, bright = 1.05f, life = 0.8f } };
        public Look[] moss = { new Look { sheet = "flip-leaf-swirl", width = 350, mirror = true, bright = 1f, bits = "grove-bloom", count = 7, bitSize = new Vector2(34, 58), bitSpeed = new Vector2(120, 420), bitLife = new Vector2(0.7f, 1f), bitFall = 360 } };
        [Tooltip("Moss: leaves that turn round each hero he waters.")]
        public Look mossWatered = new Look { sheet = "flip-leaf-swirl", width = 220, bright = 1f, foot = 0.12f, life = 0.8f };

        [Header("Sun")]
        [Tooltip("A white-gold flash on the eyes.")]
        public Look[] dawn = { new Look { sheet = "flip-cast-light", width = 540, bright = 0.95f } };
        [Tooltip("A gold bolt comes down on the boss like a hammer.")]
        public Look[] garro = { new Look { sheet = "flip-lightning-strike", tint = C(1f, 0.72f, 0.26f), width = 400, bright = 1.2f, foot = 0.3f, life = 0.5f, bits = "sun-glint", count = 10, bitSize = new Vector2(20, 44), bitSpeed = new Vector2(260, 700), bitWay = new Vector2(90, 170), bitFall = 1300 } };
        [Tooltip("Garro: the small bolt on each gem he forges, its foot on the gem.")]
        public Look garroGem = new Look { sheet = "flip-lightning-strike", tint = C(1f, 0.78f, 0.36f), width = 230, bright = 1.15f, foot = 0.16f, life = 0.42f };
        [Tooltip("Sola: two ribbons of light sweep across each other, gold then coral, and the glints they shed hang in the stopped time.")]
        public Look[] sola =
        {
            new Look { sheet = "flip-slash-arc", tint = C(1f, 0.84f, 0.45f), width = 330, turn = -90, aim = true, bright = 1.15f, life = 0.6f, bits = "sun-glint", count = 9, bitSize = new Vector2(22, 46), bitSpeed = new Vector2(30, 170), bitLife = new Vector2(0.7f, 1.1f), bitFall = 0 },
            new Look { sheet = "flip-slash-arc", tint = C(1f, 0.55f, 0.42f), width = 290, turn = -50, aim = true, mirror = true, bright = 1.15f, life = 0.6f, delay = 0.07f },
        };
        [Tooltip("The edge of his shield swings across in gold, with stone chips.")]
        public Look[] orrin = { new Look { sheet = "flip-slash-arc", tint = C(1f, 0.74f, 0.3f), width = 440, turn = 16, mirror = true, bright = 1.2f, bits = "colossus-debris", count = 9, bitSize = new Vector2(26, 54), bitSpeed = new Vector2(220, 620), bitWay = new Vector2(90, 200), bitFall = 1900 } };

        [Header("Dusk")]
        [Tooltip("The cut opens along the thread and tears, and shadow rises out of it.")]
        public Look[] wren =
        {
            new Look { sheet = "flip-shadow-wisp", width = 360, life = 0.75f, bright = 1.1f, foot = 0.1f },
            new Look { sheet = "flip-slash-arc", tint = C(0.9f, 0.5f, 0.95f), width = 420, turn = -90, aim = true, life = 0.5f, bright = 1.25f },
        };
        [Tooltip("Wren: the cut where the thread parts.")]
        public Look wrenSnap = new Look { sheet = "flip-slash-arc", tint = C(0.72f, 0.45f, 1f), width = 250, life = 0.4f, bright = 1.2f };
        [Tooltip("Ione: one sweep a cut, laid on the cut's own line.")]
        public Look[] ione = { new Look { sheet = "flip-slash-arc", tint = C(0.78f, 0.6f, 1f), width = 500, life = 0.45f, bright = 1.2f, bits = "dusk-shard", count = 8, bitSize = new Vector2(24, 48), bitSpeed = new Vector2(200, 620) } };
        [Tooltip("Ione at three cuts: the dark behind them bursts.")]
        public Look ioneNight = new Look { sheet = "flip-cast-shadow", width = 500, bright = 1f };
        [Tooltip("Vey: shadow is pulled into the brand while his mark flies and bursts as it lands.")]
        public Look[] vey = { new Look { sheet = "flip-shadow-burst", width = 420, bright = 1.1f, turn = 20 } };
        [Tooltip("Quill: a bright ring of dusk closes on what he steals, and a pale cut across it.")]
        public Look[] quill =
        {
            new Look { sheet = "flip-portal-swirl", tint = C(0.72f, 0.4f, 1f), width = 500, life = 0.7f, bright = 1.25f, swell = new Vector2(1, 0.3f), bits = "dusk-shard", count = 8, bitSize = new Vector2(26, 50), bitSpeed = new Vector2(180, 560), bitFall = 800 },
            new Look { sheet = "flip-slash-arc", tint = C(0.94f, 0.86f, 1f), width = 340, turn = -35, mirror = true, life = 0.4f, bright = 1.2f, delay = 0.05f },
        };

        static readonly Look[] none = new Look[0];

        /// <summary>What lands on the boss when this ability kind hits (RuleWord kinds).</summary>
        public Look[] Boss(string kind)
        {
            switch (kind)
            {
                case "nuke": case "kiln": return vessa; case "countdown": return tamsin; case "stoke": case "burn": return pyra; case "rekindle": case "revive": return brann;
                case "swell": case "healx": case "hightide": return mirel; case "fathom": return halda; case "siphon": case "castnet": return pell; case "surge": case "nukex": return oska;
                case "shield": case "wall": case "gate": return thorne; case "bloom": case "convert": case "feed": return lio; case "longshot": return lioThorns; case "blossom": return linnea; case "rally": return moss;
                case "stun": case "sunspot": return dawn; case "temper": case "forge": return garro; case "selfshield": case "riposte": return orrin; case "frenzy": case "doublestep": return sola;
                case "banish": return wren; case "lastx": return ione; case "hex": return vey; case "stash": case "reread": return quill;
                default: return none;
            }
        }

        /// <summary>What opens on heroes, gems or the board beside the hit.</summary>
        public Look[] Others(string kind)
        {
            switch (kind)
            {
                case "rekindle": case "revive": return new[] { brannHealed };
                case "swell": case "healx": case "hightide": return new[] { mirelHealed };
                case "siphon": case "castnet": return new[] { pellHealed };
                case "surge": case "nukex": return new[] { oskaWave };
                case "shield": return new[] { thorneRoots };
                case "rally": return new[] { mossWatered };
                case "temper": return new[] { garroGem };
                case "banish": return new[] { wrenSnap };
                case "lastx": return new[] { ioneNight };
                default: return none;
            }
        }

        /// <summary>Every sheet the kind's own looks use.</summary>
        public IEnumerable<string> Sheets(string kind)
        {
            foreach (var k in Boss(kind)) if (!string.IsNullOrEmpty(k.sheet)) yield return k.sheet;
            foreach (var k in Others(kind)) if (!string.IsNullOrEmpty(k.sheet)) yield return k.sheet;
        }
    }
}
