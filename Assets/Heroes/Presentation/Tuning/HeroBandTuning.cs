using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The hero in the cutscene band (HeroBand.cs): where each figure stands, its prop points, how it moves, and the
    /// particles each element gives a hero with no band of its own. Points on a picture are shares of its width and height,
    /// x from the left and y from the top, read off the painting by eye (the char picture when there is one, else figure).
    /// </summary>
    public sealed class HeroBandTuning : TuningAsset
    {
        [Serializable]
        public sealed class Prop
        {
            public string name = "prop";
            [Tooltip("Share of the picture, x from the left, y from the top.")] public Vector2 at = new Vector2(0.5f, 0.45f);
        }

        [Serializable]
        public sealed class Look
        {
            [Tooltip("Hero name in lower case with hyphens.")] public string slug = "";
            [Tooltip("Centre of the figure from the centre of the band, canvas pixels.")] public Vector2 pos;
            [Tooltip("Size of the figure; 1 is the charSize of CutsceneTuning.")] public float scale = 0.85f;
            [Tooltip("Middle of the face: it never sways.")] public Vector2 face = new Vector2(0.5f, 0.2f);
            [Tooltip("The points the hero's effects start from. The first one is where the attack starts. They never sway.")] public Prop[] props = { new Prop() };
            [Tooltip("The prop the wind-up trail comes off; empty: the first one.")] public string trailProp = "";
            [Tooltip("Where the attack starts when there is no break-out (Fast effects, Reduced motion), for a hero whose first prop is below the band. The default hand-off and the camera use it always, since they start before the break-out; empty: the first one.")] public string launchInBand = "";
            [Tooltip("Most the cloak and hair at the edges sway, picture pixels.")] public float sway = 14;
            [Tooltip("Speed of the sway, radians a second.")] public float swaySpeed = 3.2f;
            [Tooltip("Degrees the figure leans back while the power builds.")] public float leanBack = 4;
            [Tooltip("Degrees it throws its weight forward at the release.")] public float leanForward = 6;
            [Tooltip("Canvas pixels it sinks while the power builds.")] public float crouch = 18;
            [Tooltip("Canvas pixels it moves at the release.")] public Vector2 lunge = new Vector2(0, 70);
            [Tooltip("Share of the picture at the bottom that fades out in the break-out, for a figure cut off at the hips. 0 for a whole body.")] [Range(0, 1)] public float fadeBottom = 0.25f;
            [Tooltip("This hero's own break-out times (as breakout below); all 0: the shared ones.")] public Vector4 breakout;
            [Tooltip("Alpha of the painted fx layer in the band.")] [Range(0, 1)] public float fxAlpha = 1;
            [Tooltip("On: the fx layer is drawn behind the figure, so it cannot hide the face.")] public bool fxBehind;
        }

        /// <summary>One particle look: a painted sheet (FxArt) with its tint and motion.</summary>
        [Serializable]
        public sealed class Motes
        {
            [Tooltip("Painted sheet in Resources/VFX; a soft dot is drawn when it is missing.")] public string art = "fx-glow";
            public Color tint = Color.white;
            public float bright = 1.2f;
            public float perSecond = 12;
            [Tooltip("This many at once on the first frame.")] public int atStart = 6;
            public Vector2 size = new Vector2(24, 50);
            public Vector2 life = new Vector2(0.6f, 1.1f);
            public Vector2 speed = new Vector2(40, 120);
            [Tooltip("Direction in degrees: 0 right, 90 up.")] public float angle = 90;
            public float arc = 30;
            public float wobble = 12;
            public float spin = 60;
            [Tooltip("Keep the picture standing up (drops).")] public bool upright;
        }

        /// <summary>A painted piece that opens once.</summary>
        [Serializable]
        public sealed class Flare
        {
            [Tooltip("Painted piece in Resources/VFX.")] public string art = "fx-glow";
            [Tooltip("Cell of a sheet.")] public int cell;
            [Tooltip("Width as it is painted, canvas pixels.")] public float width = 240;
        }

        static Prop P(string name, float x, float y) => new Prop { name = name, at = new Vector2(x, y) };
        static Look L(string slug, float x, float y, float scale, float faceX, float faceY, params Prop[] props) =>
            new Look { slug = slug, pos = new Vector2(x, y), scale = scale, face = new Vector2(faceX, faceY), props = props };
        static Look With(Look l, Action<Look> set) { set(l); return l; }

        [Header("Heroes")]
        public Look[] heroes =
        {
            // the five with their own band art (points read off the char picture)
            With(L("vessa-coalheart", 120, -190, 0.8f, 0.53f, 0.18f, P("tongs", 0.53f, 0.965f), P("kiln", 0.25f, 0.235f), P("hands", 0.56f, 0.55f)),
                l => { l.fadeBottom = 0; l.leanForward = 7; l.lunge = new Vector2(0, 120); l.fxAlpha = 0.35f; l.fxBehind = true; l.trailProp = "kiln"; l.launchInBand = "hands"; }),
            With(L("mirel-tidecall", 90, -240, 0.95f, 0.38f, 0.17f, P("conch", 0.7f, 0.17f), P("lips", 0.465f, 0.2f)),
                l => { l.sway = 18; l.swaySpeed = 2.4f; l.leanForward = 5; l.crouch = -20; }),
            With(L("thorne-mossback", 80, -65, 0.8f, 0.58f, 0.26f, P("fist-left", 0.22f, 0.73f), P("fist-right", 0.84f, 0.73f), P("acorn", 0.577f, 0.443f), P("rune-left", 0.215f, 0.405f), P("rune-right", 0.912f, 0.4f)),
                l => { l.fadeBottom = 0; l.sway = 3; l.leanBack = 1.5f; l.leanForward = 2; l.crouch = 30; l.lunge = new Vector2(0, -60); l.trailProp = "acorn"; }),
            With(L("sola-brightstep", -60, -220, 0.85f, 0.55f, 0.17f, P("wrist-right", 0.885f, 0.17f), P("wrist-left", 0.315f, 0.34f), P("bells-raised", 0.21f, 0.615f), P("bells", 0.505f, 0.855f)),
                l => { l.fadeBottom = 0; l.sway = 18; l.swaySpeed = 5; l.leanBack = 6; l.leanForward = 8; l.lunge = new Vector2(0, 90); l.fxAlpha = 0.35f; l.fxBehind = true; }),
            With(L("wren-gloamweaver", -60, -260, 0.9f, 0.56f, 0.17f, P("shuttle", 0.86f, 0.125f), P("hand", 0.145f, 0.255f)),
                l => { l.fadeBottom = 0; l.swaySpeed = 2.2f; }),
            L("orrin-stonevow", -80, -240, 0.85f, 0.5f, 0.16f, P("shield", 0.83f, 0.425f)),
            // the rest show their hips-up figure
            L("brann-ashward", 60, -220, 0.85f, 0.6f, 0.21f, P("lantern", 0.87f, 0.16f), P("hand", 0.09f, 0.25f)),
            L("pyra-flint", 60, -130, 0.75f, 0.6f, 0.25f, P("gauntlet", 0.32f, 0.7f)),
            L("tamsin-slowfuse", 40, -200, 0.88f, 0.61f, 0.17f, P("charge", 0.165f, 0.33f), P("hand", 0.86f, 0.37f)),
            L("halda-fathombell", 40, -200, 0.88f, 0.53f, 0.2f, P("eel", 0.89f, 0.275f), P("hand", 0.875f, 0.39f)),
            L("linnea-firstbloom", 40, -200, 0.88f, 0.55f, 0.21f, P("staff", 0.825f, 0.1f), P("hand", 0.125f, 0.675f)),
            L("pell-shoreling", 80, -210, 0.9f, 0.6f, 0.26f, P("shell", 0.17f, 0.16f)),
            L("oska-deepfang", 50, -190, 0.9f, 0.56f, 0.31f, P("blade", 0.9f, 0.27f)),
            L("moss-tender", 40, -210, 0.88f, 0.53f, 0.31f, P("can", 0.87f, 0.345f)),
            L("lio-briarshot", 40, -200, 0.88f, 0.6f, 0.22f, P("bud", 0.89f, 0.13f), P("arrow", 0.29f, 0.21f), P("bow-foot", 0.07f, 0.95f)),
            L("dawn-kestrel", -60, -200, 0.9f, 0.46f, 0.28f, P("mirror", 0.75f, 0.44f)),
            L("garro-sunhammer", -30, -200, 0.9f, 0.6f, 0.23f, P("hammer", 0.21f, 0.2f)),
            L("vey-duskling", 20, -150, 0.82f, 0.47f, 0.25f, P("lamp", 0.23f, 0.68f)),
            L("ione-duskward", -40, -230, 0.85f, 0.565f, 0.25f, P("blade", 0.82f, 0.17f)),
            L("quill-marrow", -30, -180, 0.92f, 0.62f, 0.33f, P("nib", 0.35f, 0.6f), P("gem", 0.765f, 0.37f)),
        };
        [Tooltip("A hero with no entry above (its x comes from charX and charY of CutsceneTuning).")] public Look other = new Look { scale = 1 };

        [Header("A hero with no band picture: the splash behind the figure")]
        [Tooltip("Tint of the splash. Dark, because it shows the same hero.")] public Color splashColour = new Color(0.3f, 0.3f, 0.32f);
        [Tooltip("Big enough that the band cuts the splash at the chest, so there is no second face.")] public Vector2 splashSize = new Vector2(1500, 2250);
        public float splashY = 0;

        [Header("Break-out (full effects only)")]
        [Tooltip("Story seconds: the copy of the figure shows over the band, has faded in, starts to fade, is gone.")] public Vector4 breakout = new Vector4(0.48f, 0.51f, 0.615f, 0.665f);
        [Tooltip("The same for Wren and Sola, whose thread and ribbons start in the band: the figure stays while they leave, and does not drop into the row.")] public Vector4 breakoutOwn = new Vector4(0.5f, 0.53f, 0.63f, 0.7f);
        [Tooltip("Size it grows to, about the prop, before it drops into the row.")] public float breakoutGrow = 1.06f;
        [Tooltip("Story seconds it shrinks down onto the hero's own figure in the row.")] public Vector2 breakoutDrop = new Vector2(0.595f, 0.665f);
        [Tooltip("The row shows heroes from the hips up: how much bigger than the row figure a picture drawn to the feet ends (fadeBottom 0).")] public float breakoutWhole = 1.6f;

        [Header("Hand-over: the attack leaves the hero's own figure in the row")]
        [Tooltip("Story seconds the band wipes shut between. It has to be nearly gone at the release (0.62), since it covers the row.")] public Vector2 bandShut = new Vector2(0.57f, 0.63f);
        [Tooltip("The same for Wren and Sola, who let go from the band itself.")] public Vector2 bandShutOwn = new Vector2(0.6f, 0.7f);
        [Tooltip("Where each hero's attack starts on its figure in the row: share of the -figure picture, x from the left, y from the top. The name is the hero's slug. A hero not listed starts at its head.")] public Prop[] rowProps =
        {
            P("pyra-flint", 0.58f, 0.71f), P("vessa-coalheart", 0.195f, 0.385f), P("brann-ashward", 0.86f, 0.18f), P("tamsin-slowfuse", 0.165f, 0.33f), P("halda-fathombell", 0.89f, 0.275f), P("linnea-firstbloom", 0.825f, 0.1f),
            P("pell-shoreling", 0.16f, 0.15f), P("mirel-tidecall", 0.86f, 0.12f), P("oska-deepfang", 0.9f, 0.27f),
            P("moss-tender", 0.87f, 0.345f), P("thorne-mossback", 0.31f, 0.13f), P("lio-briarshot", 0.89f, 0.13f),
            P("dawn-kestrel", 0.75f, 0.44f), P("sola-brightstep", 0.742f, 0.142f), P("garro-sunhammer", 0.22f, 0.21f), P("orrin-stonevow", 0.89f, 0.52f),
            P("vey-duskling", 0.22f, 0.78f), P("wren-gloamweaver", 0.875f, 0.56f), P("ione-duskward", 0.83f, 0.17f), P("quill-marrow", 0.355f, 0.61f),
        };
        [Tooltip("The start point stays this far above the ledge, so nothing starts on the names.")] public float rowAboveLedge = 50;
        [Tooltip("And this far from the sides of the screen, since the camera has pushed in.")] public float rowFromSide = 110;
        [Tooltip("Story seconds the caster in the row stands lit over the dim: fades in from, is full, starts to fade, is gone.")] public Vector4 rowLit = new Vector4(0.585f, 0.62f, 0.8f, 0.89f);
        [Range(0, 1)] public float rowLitAlpha = 1f;
        [Tooltip("Soft light in the hero's colour behind it: size, canvas pixels.")] public float rowGlowSize = 520;
        [Range(0, 1)] public float rowGlowAlpha = 0.5f;
        [Tooltip("Canvas pixels the figure in the row throws itself toward its target.")] public float rowLean = 26;
        [Tooltip("Real seconds of that move, there and back.")] public float rowLeanTime = 0.36f;
        [Tooltip("Story seconds the painted flare opens on the start point between.")] public Vector2 rowFlareTime = new Vector2(0.6f, 0.75f);
        [Tooltip("The flare, by element: Ember, Tide, Grove, Sun, Dusk.")] public Flare[] rowFlare =
        {
            new Flare { art = "ember-burst", width = 260 }, new Flare { art = "tide-splash", cell = 3, width = 240 }, new Flare { art = "grove-bloom", cell = 3, width = 170 },
            new Flare { art = "sun-flare", width = 300 }, new Flare { art = "dusk-wisp", width = 130 },
        };

        [Header("Particles over both pictures, by element: Ember, Tide, Grove, Sun, Dusk")]
        public Motes[] drift =
        {
            new Motes { art = "ember-coal", perSecond = 14, atStart = 8, speed = new Vector2(60, 170), spin = 90 },
            new Motes { art = "tide-drop", perSecond = 10, atStart = 7, speed = new Vector2(30, 90), spin = 0, upright = true, size = new Vector2(22, 48) },
            new Motes { art = "grove-leaf", perSecond = 10, atStart = 7, speed = new Vector2(50, 130), angle = 25, arc = 50, wobble = 30, spin = 120, size = new Vector2(26, 54) },
            new Motes { art = "sun-glint", perSecond = 10, atStart = 7, speed = new Vector2(50, 140), angle = 8, arc = 24, spin = 30, size = new Vector2(22, 52) },
            new Motes { art = "fx-glow", tint = new Color(0.72f, 0.48f, 1f), bright = 1.5f, perSecond = 12, atStart = 8, speed = new Vector2(30, 90), angle = 80, arc = 70, wobble = 24, size = new Vector2(14, 36) },
        };
        [Tooltip("Box the drift fills, canvas pixels.")] public Vector2 driftBox = new Vector2(1120, 620);
        [Tooltip("Story time the drift stops being fed.")] public float driftEnd = 0.58f;

        [Header("Trail off the prop and the hand-off, by element")]
        public Motes[] trail =
        {
            new Motes { art = "ember-coal", perSecond = 24, atStart = 0, size = new Vector2(18, 36), life = new Vector2(0.3f, 0.6f), speed = new Vector2(20, 70), arc = 120, spin = 90 },
            new Motes { art = "tide-drop", perSecond = 22, atStart = 0, size = new Vector2(16, 34), life = new Vector2(0.3f, 0.6f), speed = new Vector2(20, 60), angle = -90, arc = 120, spin = 0, upright = true },
            new Motes { art = "grove-leaf", perSecond = 20, atStart = 0, size = new Vector2(20, 40), life = new Vector2(0.35f, 0.7f), speed = new Vector2(20, 70), angle = -60, arc = 160, spin = 200 },
            new Motes { art = "sun-glint", perSecond = 24, atStart = 0, size = new Vector2(18, 42), life = new Vector2(0.25f, 0.5f), speed = new Vector2(10, 50), arc = 360, spin = 60 },
            new Motes { art = "fx-glow", tint = new Color(0.74f, 0.45f, 1f), bright = 1.6f, perSecond = 26, atStart = 0, size = new Vector2(14, 34), life = new Vector2(0.3f, 0.6f), speed = new Vector2(10, 50), arc = 360 },
        };
        [Tooltip("Story times the prop trail runs between.")] public Vector2 trailTimes = new Vector2(0.28f, 0.56f);
        [Tooltip("Story times the default hand-off flies from the prop to the hero in the row, where the attack leaves.")] public Vector2 handTimes = new Vector2(0.54f, 0.62f);
        [Tooltip("Particles a second in the hand-off.")] public float handPerSecond = 130;
        [Tooltip("Particles that leave the prop at once.")] public int handAtStart = 8;
        [Tooltip("How far the hand-off path bows sideways, canvas pixels.")] public float handBow = 90;
        [Tooltip("Reduced motion: thickness of the line shown in place of the hand-off.")] public float handLine = 34;

        [Header("Settings")]
        [Tooltip("Share of the particles with Fast effects on.")] [Range(0, 1)] public float fastAmount = 0.6f;
        [Tooltip("Share of the particles with Reduced motion on.")] [Range(0, 1)] public float calmAmount = 0.4f;
        [Tooltip("Share of the particle speed with Reduced motion on.")] [Range(0, 1)] public float calmSpeed = 0.5f;

        /// <summary>The entry for a hero slug, or null.</summary>
        public Look Find(string slug)
        {
            foreach (var l in heroes) if (l != null && l.slug == slug) return l;
            return null;
        }
        /// <summary>Where a hero's attack starts on its -figure picture; false: not listed.</summary>
        public bool RowProp(string slug, out Vector2 at)
        {
            foreach (var p in rowProps) if (p != null && p.name == slug) { at = p.at; return true; }
            at = default; return false;
        }
        /// <summary>One look from an element list (colour index 0 to 4).</summary>
        public static Motes Of(Motes[] list, int c) => list[Mathf.Clamp(c, 0, list.Length - 1)];
    }
}
