using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The painted poses of the heroes in the row (Presentation/Poses): the canvas all of them share and the timing. What
    /// differs from hero to hero, such as the points of the head and the prop, is in its folder (<see cref="HeroPoseLook"/>).
    /// Points are pixels of the painted canvas, 1536 x 1792, from its top left; the files are half that.
    /// </summary>
    public sealed class HeroPoseTuning : TuningAsset
    {
        [Header("The canvas")]
        public Vector2 canvas = new Vector2(1536, 1792);
        [Tooltip("The hips on the canvas: the same point in every pose, so poses swap without a step.")] public Vector2 hips = new Vector2(768, 1456);
        [Tooltip("The library figure's height in its own pixels.")] public float figureHeight = 1536;

        [Header("Motion")]
        public PoseMotion motion = new PoseMotion();
        [Tooltip("Strike size of a match of 3; each more link of a chain, the most the links add, and what a match of 4 and of 5 adds.")] public float power = 0.75f;
        public float powerLink = 0.12f, powerLinkMost = 0.75f, powerFour = 0.06f, powerFive = 0.11f;
        [Tooltip("Seconds between the light of a match landing on the prop and the strike that sends it on.")] public float strikeAfter = 0.05f;
        [Tooltip("Size of that light against the one a hero without poses gets on its body.")] public float matchGlow = 0.7f;
        [Tooltip("Strength of a light, a normal and a heavy boss hit.")] public Vector3 hurtForce = new Vector3(0.7f, 1f, 1.3f);
        [Tooltip("Seconds after the boss falls before the first cheer, and between one hero and the next.")] public Vector2 cheer = new Vector2(0.05f, 0.08f);
        [Tooltip("Breath: the share it grows, and play pixels it rises.")] public Vector2 breath = new Vector2(0.009f, 1.5f);
        [Tooltip("The most the motion may lift a figure, play pixels: its painted bottom must stay behind the ledge.")] public float liftMost = 20;
        [Tooltip("A hero at zero health: size, and play pixels it sinks. The pose does the rest.")] public Vector2 down = new Vector2(0.92f, 10);
        [Tooltip("The dust where a fallen hero lands: its colour, puffs to each side, and the tier of the screen's knock (1 to 5).")] public Color dust = new Color(0.62f, 0.56f, 0.48f, 0.55f); public int dustCount = 5, thudShake = 1;

        [Header("The cast: from the band to the figure in the row")]
        [Tooltip("Story seconds the band wipes shut between, for a caster with painted poses. It has to be shut by 0.605: from there time slows until the release at 0.62, and the row shows the windup (CutsceneDirector.PosedT).")] public Vector2 bandShut = new Vector2(0.545f, 0.605f);
        [Tooltip("The same with Fast effects, where time does not slow: the windup shows from here to 0.62.")] public Vector2 bandShutFast = new Vector2(0.47f, 0.53f);
        [Tooltip("Story seconds the big figure shows over the band, has faded in, starts to fade, is gone.")] public Vector4 breakout = new Vector4(0.48f, 0.51f, 0.555f, 0.585f);
        [Tooltip("Story seconds the caster in the row stands lit over the dim: fades in from, is full, starts to fade, is gone. It stays lit through the hit (0.9), so one figure carries the blow.")] public Vector4 rowLit = new Vector4(0.585f, 0.605f, 0.94f, 1.03f);
        [Tooltip("The same with Fast effects.")] public Vector4 rowLitFast = new Vector4(0.5f, 0.53f, 0.96f, 1.04f);
        [Tooltip("Particles that run into the prop while the figure is coiled, and from how far, play pixels.")] public int gather = 18; public float gatherFrom = 130;

        [Header("The strike near the side of the screen")]
        [Tooltip("The prop's tip stays this far from the side, play pixels, as far as the next number allows.")] public float edge = 34;
        [Tooltip("The most a match strike moves in from the side. It goes behind its neighbour then, so it hides no face.")] public float edgeMost = 70;
        [Tooltip("A cast: the prop stays this far from the sides from the windup to the end (the camera has pushed in, so about 65 pixels of each side are out of view), and the most the caster moves in for it. The caster stands in front.")] public Vector2 castEdge = new Vector2(88, 240);
        [Tooltip("The second strike comes right after the hit, while the screen shakes: it stays this much further from the sides.")] public float castShake = 30;
        [Tooltip("Real seconds the caster takes to move in (the band covers it) and, after the cast, back.")] public float castMove = 0.22f;
        [Tooltip("The heroes beside a caster step out of its way: play pixels each side, the share of the caster's own move added on the side it moves to, the most, and the share of it the next hero does.")] public Vector4 stepAside = new Vector4(24, 0.3f, 90, 0.4f);
        [Tooltip("An attack never starts closer to the side than this, play pixels: the camera has pushed in by then.")] public float launchEdge = 60;

        [Header("Smear")]
        [Tooltip("Real seconds the smear lives for a match, and for a cast.")] public Vector2 smearLife = new Vector2(0.11f, 0.16f);
        [Tooltip("Its width at the thickest, play pixels, for a match of power 1 and for a cast.")] public Vector2 smearWidth = new Vector2(34, 62);
        [Range(0, 1)] public float smearAlpha = 0.7f;
        [Tooltip("How far the arc bows away from the hips, share of its length.")] public float smearBow = 0.45f;
        [Tooltip("Sparks at the tip for a match of power 1, and for a cast. Fewer with Fast effects, none with Reduced motion.")] public Vector2Int sparks = new Vector2Int(6, 16);

        /// <summary>Strike size of a match of <paramref name="n"/> gems as link <paramref name="chain"/> of a chain (1 is the first). It only grows along a chain, so the last link is the biggest.</summary>
        public float Power(int n, int chain) => power + Mathf.Min(powerLinkMost, powerLink * Mathf.Max(0, chain - 1)) + (n >= 5 ? powerFive : n == 4 ? powerFour : 0);
    }
}
