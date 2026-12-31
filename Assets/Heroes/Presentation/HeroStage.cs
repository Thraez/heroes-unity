using System.Globalization;
using Heroes.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// Where things are on the fight screen (layout B, heroes on stage), in play pixels from the bottom left. Every
    /// system finds a hero or a cell here (HeroesFx.Card, CardTop, Cell read it), so moving the stage moves the aim of
    /// every effect, boss attack, damage number and tutorial ring with it.
    /// </summary>
    public static class FightLayout
    {
        /// <summary>Centre x of board column (and hero slot) <paramref name="c"/>.</summary>
        public static float Col(int c) => 140 + c * 200;
        /// <summary>Top edge of the board.</summary>
        public static float BoardTop => Tuning<HeroStageTuning>.I.boardTop;
        /// <summary>Centre of board cell j (row 0 is the top row).</summary>
        public static Vector2 Cell(int j) => new Vector2(Col(j % 5), BoardTop - RowStep * 0.5f - (j / 5) * RowStep);
        /// <summary>Rows of the board of the fight that is on (Game.GR; HeroesGame.StartWith sets it). Always five columns, one under each hero (docs/board-sizes.md).</summary>
        public static int Rows { get; private set; } = 5;
        public static void SetRows(int rows) => Rows = Mathf.Clamp(rows, 1, Data.RowsMost);
        /// <summary>Squares on the board now, and the most a board can have (for arrays made once).</summary>
        public static int Cells => Rows * Data.Gemc;
        public const int MostCells = Data.RowsMost * Data.Gemc;
        /// <summary>Px from one row to the next. More than five rows sit closer, so the board still ends above the foot of the screen; the columns keep their 200.</summary>
        public static float RowStep => Rows <= 5 ? 200 : Mathf.Floor(1018f / Rows);   // 1018: the clock and the short notes keep their bar under the board
        /// <summary>Size of a gem and its square beside that of the usual board.</summary>
        public static float CellScale => RowStep / 200;
        public static float BoardHeight => Rows * RowStep;
        public static Vector2 BoardMid => new Vector2(Col(2), BoardTop - BoardHeight * 0.5f);
        /// <summary>The first square of the bottom row.</summary>
        public static int LowRow => Cells - Data.Gemc;
        /// <summary>Centre of the hero's body rect: the visible upper body above the ledge.</summary>
        public static Vector2 Body(int s) { var k = Tuning<HeroStageTuning>.I; return new Vector2(Col(s), k.headLine - 10 - k.bodySize.y * 0.5f); }
        /// <summary>Top edge centre of the body rect, where incoming hits land.</summary>
        public static Vector2 BodyTop(int s) => new Vector2(Col(s), Tuning<HeroStageTuning>.I.headLine - 10);
        /// <summary>The hero's head.</summary>
        public static Vector2 Head(int s) { var k = Tuning<HeroStageTuning>.I; return new Vector2(Col(s), k.headLine - k.headDrop); }
        /// <summary>Where the hero meets the ledge top (the hidden hip cut): its "feet" on this stage.</summary>
        public static Vector2 Feet(int s) => new Vector2(Col(s), Tuning<HeroStageTuning>.I.ledgeY.y);
        /// <summary>Size of the body rect.</summary>
        public static Vector2 BodySize => Tuning<HeroStageTuning>.I.bodySize;
    }

    /// <summary>
    /// The hero side of the fight screen, layout B: each hero is an upper body rising from behind a stone ledge along the
    /// board's top edge, straight above its own column, with a slim strip on the ledge (gem and name, hp bar, charge
    /// segments, ability name), states shown on the figure, the slim notes bar under the board and the tapped hero panel
    /// over the lower boss scene. Drawn from
    /// state each frame; nothing here writes to the rules except the player's own tap to fire.
    /// </summary>
    public sealed partial class HeroesGame
    {
        static int BoardTop => Mathf.RoundToInt(Tuning<HeroStageTuning>.I.boardTop);

        sealed class HeroView
        {
            // body rect (what HeroRect returns) and the figure inside it
            public RectTransform root, clip, pose, front; public Image bg, figure, flash, glow, shieldGlow, silhouette, prop, propStar, chains; public bool hasProp; public float propK;
            public Sprite art; public bool artFigure; public float figWidth, figHeight;
            // the painted poses (Poses/HeroesGame.Poses.cs); player and look are null for a hero without them
            public PosePlayer player; public HeroPoseLook look; public HeroPose? shown; public Vector2 hipAt; public float poseU; public bool behind, shownCast;
            // a cast: how far the caster stands in from the side of the screen, and how far this hero steps out of a caster's way
            public float castTo, castK, castX, aside, figShift; public bool casting;
            // rings: on the ledge at the figure's base, behind the figure (children of the root)
            public bool raise;
            public Image ring, targetRing, ringFront, targetRingFront;
            // in front of the ledge: bubbles
            public Bubble tap, strike, hush, bench, down;
            // strip
            public Image gem, hpFill, hpGhost, hpFlash, hpShield; public TextMeshProUGUI name, hp, ability, shieldT;
            public Bar hpBar, ghostBar; public TextEdge hpEdge; public CanvasGroup stripGroup;
            public RectTransform segRoot; public Image stripHit; public Image[] segBack = new Image[16], segFill = new Image[16], segRim = new Image[16]; public int segCount = -1; public float segNeed = -1;
            // feel
            public float hurtT; public double lastHp = -1; public bool bigHit; public Said<(bool, int, int, float)> saidHp; public Said<int> saidShield;
            public float hitAge = 99f, leanAt = -1, leanAmp, downK, woundK, readyAt; public bool wasReady, isDown;
            // charge sweep (feel pass): the shown charge eases from sweepFrom to sweepTo; each segment it completes flashes
            public float chShown = -1, sweepFrom, sweepTo, sweepAge = 99f; public float[] segFlash = new float[16];
        }

        sealed class Bubble
        {
            public RectTransform rt; public Image back, tail, rim; public TextMeshProUGUI t; public float h, tailY;
            public void Show(bool on) { if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on); }
        }

        // ability bar and rush bar
        RectTransform abBar, abFire, rushBar, abPortrait; Image abRim, abBust, abPlate, abPlateRim, rushRing, rushRingBack, rushRim;
        TextMeshProUGUI abTitle, abText, abFireT, abPlateT, rushNum, rushTitle, rushSub, rushNote;
        string abBustFor;
        int abPick = -1; float abPickAt = -99f;
        double rushMax;

        /// <summary>The hero's feet point (the ledge top under it), for effects that want the ground.</summary>
        public Vector2 HeroFeet(int i) => FightLayout.Feet(i);
        /// <summary>The hero's head point.</summary>
        public Vector2 HeroHead(int i) => FightLayout.Head(i);
        /// <summary>The layer in front of the ledge that holds a hero's bubbles (Tap, Strike, Silenced, Benched, Down). The rings
        /// (TapRing, TargetRing) are children of the body rect, HeroRect, so they draw behind the figure.</summary>
        public RectTransform HeroFront(int i) => heroes[i] != null ? heroes[i].front : null;
        /// <summary>The tapped hero panel (the tutorial and tests can point at it; the menus turn the boss tap off while it shows).</summary>
        public RectTransform AbilityBarPart => abBar;
        /// <summary>A full-screen layer in play pixels just behind the five hero figures and in front of the boss scene.</summary>
        public RectTransform HeroBackLayer => heroBack;
        RectTransform heroBack;
        /// <summary>The hero the ability bar shows now.</summary>
        public int AbilityBarSlot => g != null ? AbilitySlot() : -1;

        // ------------------------------------------------------------------ code-made sprites

        static readonly System.Collections.Generic.Dictionary<string, Sprite> stageSprites = new System.Collections.Generic.Dictionary<string, Sprite>();

        static Sprite MakeSprite(string key, int w, int h, System.Func<float, float, float> alpha, Vector4 border)
        {
            if (stageSprites.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Stage" + key, hideFlags = HideFlags.DontSave };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f)) * 255));
            tex.SetPixels32(px); tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            s.hideFlags = HideFlags.DontSave; stageSprites[key] = s;
            return s;
        }

        /// <summary>A filled rounded rectangle, 9-sliced with corner radius r.</summary>
        static Sprite RoundSprite(int r)
        {
            int S = Mathf.Max(8, r * 2 + 4);
            return MakeSprite("Round" + r, S, S, (x, y) =>
            {
                float cx = Mathf.Clamp(x, r, S - r), cy = Mathf.Clamp(y, r, S - r);
                return r - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) + 0.5f;
            }, new Vector4(r + 1, r + 1, r + 1, r + 1));
        }

        /// <summary>A rounded hollow frame of line width t, 9-sliced with corner radius r.</summary>
        static Sprite FrameSprite(int r, int t)
        {
            int S = Mathf.Max(8, r * 2 + 4);
            return MakeSprite("Frame" + r + "_" + t, S, S, (x, y) =>
            {
                float cx = Mathf.Clamp(x, r, S - r), cy = Mathf.Clamp(y, r, S - r);
                float d = r - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                return Mathf.Clamp01(d + 0.5f) * Mathf.Clamp01(t - d + 0.5f);
            }, new Vector4(r + 1, r + 1, r + 1, r + 1));
        }

        static Sprite CircleSprite() => MakeSprite("Circle", 128, 128, (x, y) => 62f - Mathf.Sqrt((x - 64) * (x - 64) + (y - 64) * (y - 64)) + 0.5f, Vector4.zero);

        static Sprite CircleRingSprite() => MakeSprite("CircleRing", 128, 128, (x, y) =>
        {
            float d = Mathf.Sqrt((x - 64) * (x - 64) + (y - 64) * (y - 64));
            return Mathf.Clamp01(62f - d + 0.5f) * Mathf.Clamp01(d - 50f + 0.5f);
        }, Vector4.zero);

        /// <summary>A ground ring seen in perspective: a soft ellipse line, brightest at the front.</summary>
        static Sprite EllipseSprite() => MakeSprite("Ellipse", 256, 96, (x, y) =>
        {
            float u = (x - 128) / 124f, v = (y - 48) / 44f, d = Mathf.Sqrt(u * u + v * v);
            float line = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.14f);
            float fill = Mathf.Clamp01(1f - d) * 0.35f;
            float front = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(y / 96f));
            return Mathf.Max(line, fill) * front;
        }, Vector4.zero);

        /// <summary>The target ring: a wide band of light that fades to nothing on both sides, with a faint pool inside it, so no
        /// hard line lies under the hero. The front is a little stronger than the back.</summary>
        static Sprite SoftRingSprite() => MakeSprite("SoftRing", 256, 96, (x, y) =>
        {
            float u = (x - 128) / 126f, v = (y - 48) / 46f, d = Mathf.Sqrt(u * u + v * v);
            float band = Mathf.Exp(-(d - 0.68f) * (d - 0.68f) / 0.022f), pool = Mathf.Clamp01(1f - d) * 0.3f, rim = Mathf.Clamp01((1f - d) / 0.12f);
            return Mathf.Max(band, pool) * rim * Mathf.Lerp(1f, 0.7f, Mathf.Clamp01(y / 96f));
        }, Vector4.zero);

        /// <summary>A rounded frame that glows outward: alpha 1 on the line, fading to 0 over g px outside and a third of that inside. 9-sliced.</summary>
        static Sprite SoftFrameSprite(int r, int g)
        {
            int S = 2 * (g + r) + 8, edge = g + r + 4;
            return MakeSprite("SoftFrame" + r + "_" + g, S, S, (x, y) =>
            {
                // distance outside the rounded square inset by g
                float lo = g + r, hi = S - g - r;
                float cx = Mathf.Clamp(x, lo, hi), cy = Mathf.Clamp(y, lo, hi);
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
                return d >= 0 ? 1f - d / g : 1f + d / (g * 0.33f);
            }, new Vector4(edge, edge, edge, edge));
        }

        /// <summary>A vertical ramp: alpha 1 at the bottom to 0 at the top, eased.</summary>
        static Sprite RampSprite() => MakeSprite("Ramp", 4, 128, (x, y) => { float q = 1f - y / 128f; return q * q * (3f - 2f * q); }, Vector4.zero);

        static Image Img(Transform parent, string name, float x, float y, float w, float h, Color c, Sprite sp = null, bool sliced = false)
        {
            var im = HBox(parent, name, x, y, w, h, c).GetComponent<Image>();
            im.sprite = sp; if (sp != null && sliced) im.type = Image.Type.Sliced;
            return im;
        }

        /// <summary>A panel from the painted piece when it exists, else a code-drawn rounded fill with a rim.</summary>
        static Image Panel(Transform parent, string name, float x, float y, float w, float h, Sprite painted, Color fill, Color rim, int corner, int rimW, out Image rimImg)
        {
            if (painted != null)
            {
                rimImg = null; var im = Img(parent, name, x, y, w, h, Color.white, painted, true);
                // a panel shorter than its two borders shrinks the borders to fit
                float need = (painted.border.y + painted.border.w) + 8f;
                if (h < need) im.pixelsPerUnitMultiplier = need / Mathf.Max(1f, h);
                return im;
            }
            var p = Img(parent, name, x, y, w, h, fill, RoundSprite(corner), true);
            rimImg = Img(p.transform, "Rim", 0, 0, w, h, rim, FrameSprite(corner, rimW), true);
            return p;
        }

        // ------------------------------------------------------------------ build

        void BuildHeroes()
        {
            var k = Tuning<HeroStageTuning>.I;
            // the boss scene fills the screen from the ledge up (its art and the boss itself belong to the boss side)
            foreach (var n in new[] { "BossPanel" })
            {
                var bp = play.Find(n) as RectTransform;
                if (bp != null) { bp.anchoredPosition = new Vector2(0, k.sceneBottom); bp.sizeDelta = new Vector2(W, H - k.sceneBottom); }
            }
            var bg2 = play.Find("BossBackGlow") as RectTransform;
            if (bg2 != null) { bg2.anchoredPosition = new Vector2(90, k.sceneBottom + 120); bg2.sizeDelta = new Vector2(900, H - k.sceneBottom - 300); }

            // a soft dark gradient behind the hero row, so the figures read against the scene
            Img(play, "RowShade", 0, k.ledgeY.y - 20, W, k.rowShade.y, new Color(k.rowShadeColour.r, k.rowShadeColour.g, k.rowShadeColour.b, k.rowShade.x), RampSprite());
            // effects that belong behind the row (a wall of fire, the light of a sweep) are parented here: in front of the boss
            // scene, behind every hero figure and the ledge (HeroesFx.BehindFigures)
            heroBack = HNode(play, "HeroBack", 0, 0, W, H);

            for (int i = 0; i < N; i++) heroes[i] = BuildFigure(i, k);
            BuildLedge(k); BuildSides(k);
            for (int i = 0; i < N; i++) BuildRingFronts(i, heroes[i], k);
            for (int i = 0; i < N; i++) { BuildStrip(i, heroes[i], k); BuildFront(i, heroes[i], k); }
            BuildRushBar(k);
            BuildAbilityBar(k);
        }

        HeroView BuildFigure(int i, HeroStageTuning k)
        {
            var v = new HeroView();
            var body = FightLayout.Body(i); var bs = k.bodySize;
            var root = Box(play, "Hero" + i, body.x - bs.x * 0.5f, body.y - bs.y * 0.5f, bs.x, bs.y, new Color(0, 0, 0, 0));
            root.pivot = new Vector2(0.5f, 0.5f); root.anchoredPosition = body;
            v.root = root; v.bg = root.GetComponent<Image>(); v.bg.raycastTarget = false;
            // local coordinates from the root's bottom-left corner
            float hip = k.hipLine - (body.y - bs.y * 0.5f), head = k.headLine - (body.y - bs.y * 0.5f);
            v.glow = Img(root, "Glow", bs.x * 0.5f - 190, hip - 40, 380, head - hip + 160, new Color(0, 0, 0, 0), Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Glow));
            v.glow.material = Heroes.VFX.FxMat.Add(2f);
            v.shieldGlow = Img(root, "ShieldGlow", bs.x * 0.5f - 170, hip - 20, 340, head - hip + 110, new Color(0, 0, 0, 0), Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Glow));
            v.shieldGlow.material = Heroes.VFX.FxMat.Add(1.5f);
            // rings on the ledge at the figure's base, behind the figure: the ledge hides their front half, the back arc shows round the hips
            float feet = k.ledgeY.y - (body.y - bs.y * 0.5f);
            var rr = UiArt.RingReady;
            v.targetRing = Img(root, "TargetRing", 0, 0, k.targetRingSize.x, k.targetRingSize.y, k.targetColour, SoftRingSprite());
            v.targetRing.material = Heroes.VFX.FxMat.Add(k.targetRingBright);   // light on the ground, not a red line
            v.ring = Img(root, "TapRing", 0, 0, k.ringSize.x, k.ringSize.y, k.readyColour, rr != null ? rr : EllipseSprite());
            foreach (var ri in new[] { v.ring, v.targetRing })
            {
                ri.rectTransform.pivot = new Vector2(0.5f, 0.5f); ri.rectTransform.anchoredPosition = new Vector2(bs.x * 0.5f, feet + k.ringLift); ri.raycastTarget = false;
                ri.type = Image.Type.Filled; ri.fillMethod = Image.FillMethod.Vertical; ri.fillOrigin = (int)Image.OriginVertical.Top; ri.fillAmount = 0.5f;   // the back half
            }
            v.ring.gameObject.SetActive(false); v.targetRing.gameObject.SetActive(false);
            // the figure box: from the hip line up to the head line. Each figure is sized from its measured head top
            // (HeroStageTuning.figures) so every head starts on the head line and the image bottom hides behind the ledge.
            var clip = HNode(root, "Clip", bs.x * 0.5f - k.clipWidth * 0.5f, hip, k.clipWidth, head - hip + k.clipAbove); v.clip = clip;
            var pose = HNode(clip, "Pose", 0, 0, k.clipWidth, head - hip);
            pose.pivot = new Vector2(0.5f, 0f); pose.anchoredPosition = new Vector2(k.clipWidth * 0.5f, 0); v.pose = pose;
            v.silhouette = Img(pose, "ReadySilhouette", 0, 0, 10, 10, new Color(1, 1, 1, 0)); v.silhouette.material = Heroes.VFX.FxMat.Silhouette(1f, false); v.silhouette.enabled = false; v.silhouette.raycastTarget = false;
            v.figure = Img(pose, "Figure", 0, 0, 10, 10, Color.white); v.figure.preserveAspect = false;
            v.flash = Img(pose, "Flash", 0, 0, 10, 10, new Color(1, 1, 1, 0)); v.flash.material = Heroes.VFX.FxMat.Silhouette(1f, true);
            v.chains = Img(clip, "Chains", (k.clipWidth - k.chains.x) * 0.5f, k.chains.z, k.chains.x, k.chains.y, Color.white, UiArt.Get("ui-chains")); v.chains.raycastTarget = false; v.chains.gameObject.SetActive(false);   // Lab 'friend': over the hero in the cage
            // the prop glow (kiln, conch, acorn, sun bangle, shuttle): one soft light on the point marked on the figure
            v.prop = Img(pose, "PropGlow", 0, 0, k.propGlowSize, k.propGlowSize, new Color(1, 1, 1, 0), Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Glow)); v.prop.material = Heroes.VFX.FxMat.Add(1.2f);
            v.propStar = Img(v.prop.transform, "Star", 0, 0, k.propGlowSize, k.propGlowSize, new Color(1, 1, 1, 0), Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Star)); v.propStar.material = Heroes.VFX.FxMat.Add(1.2f);
            foreach (var im in new[] { v.prop, v.propStar }) { im.raycastTarget = false; im.enabled = false; im.rectTransform.pivot = new Vector2(0.5f, 0.5f); }
            v.propStar.rectTransform.anchorMin = v.propStar.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); v.propStar.rectTransform.anchoredPosition = Vector2.zero;
            return v;
        }

        /// <summary>
        /// The hero's prop lights up as its charge fills and flares once when the ability is ready, then glows on slowly until
        /// it fires. Only heroes with a marked point have one (HeroStageTuning.props). Reduced motion: a steady light.
        /// </summary>
        void RefreshProp(HeroView v, Hero h, bool ready, bool off, Color col, HeroStageTuning k)
        {
            float want = off || !v.hasProp ? 0f : ready ? 1f : h.Need > 0 ? Mathf.Clamp01((float)(h.Charge / h.Need)) : 0f;
            v.propK = ReducedMotion ? want : Mathf.MoveTowards(v.propK, want, Heroes.VFX.FxClock.RealDt * 2.5f);
            float a = ready ? k.propAlpha.y : k.propAlpha.x * v.propK * v.propK;   // squared: the last third of the bar is what shows
            if (off) a = k.propAlpha.x * v.propK;
            bool on = v.hasProp && v.propK > 0.02f;
            v.prop.enabled = on; v.propStar.enabled = on && ready;
            if (!on) return;
            float flare = 0f;
            if (ready && !ReducedMotion)
            {
                flare = 1f - Heroes.VFX.Ease.OutQuad(Mathf.Clamp01((hudClock - v.readyAt) / 0.45f));
                a *= 0.85f + 0.15f * Mathf.Sin((hudClock - v.readyAt) * 4f);
            }
            var c = Color.Lerp(col, Color.white, 0.35f);
            v.prop.color = Heroes.VFX.Fx.Hdr(c, Mathf.Clamp01(a + 0.4f * flare));
            float s = Mathf.Lerp(0.6f, 1f, v.propK) * (1f + 0.8f * flare); v.prop.rectTransform.localScale = new Vector3(s, s, 1);
            v.propStar.color = Heroes.VFX.Fx.Hdr(Color.white, 0.25f + 0.6f * flare);
        }

        /// <summary>
        /// Height of a hero's figure image on the stage, from its head top share t: at scale 1 the head top is on the head
        /// line and the image bottom on figureFoot (just under the ledge top). Never smaller (the cut would show), and never
        /// so big that the bottom drops below the ledge onto the board.
        /// </summary>
        static float FigureHeight(HeroStageTuning k, float t, float scale)
        {
            t = Mathf.Clamp(t, 0f, 0.6f);
            float lo = (k.headLine - k.figureFoot) / (1f - t), hi = (k.headLine - k.ledgeY.x - 4f) / (1f - t);
            return Mathf.Min(hi, lo * Mathf.Max(1f, scale));
        }

        /// <summary>Sizes the figure image inside the pose box for the hero's art: a figure with its head top on the head line, or a bust.</summary>
        void FitFigure(HeroView v, string heroName, HeroStageTuning k)
        {
            float boxH = k.headLine - k.hipLine;
            var fr = v.figure.rectTransform; fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0f);
            float w, h; v.figWidth = 0;
            if (v.art == null) { w = 150; h = 150; fr.pivot = new Vector2(0.5f, 1f); fr.anchoredPosition = new Vector2(0, 160); }
            else if (v.artFigure)
            {
                // measured head top (as a share of the shown, maybe cropped, image), height from it, then a small sideways
                // slide so the head sits over the column
                var row = k.FigureFor(heroName);
                float share = Mathf.Clamp(k.CropFor(heroName), 0.2f, 1f), t = Mathf.Clamp(row.headTop / share, 0f, 0.6f);
                float aspect = v.art.rect.width / Mathf.Max(1f, v.art.rect.height);
                h = FigureHeight(k, t, row.scale); w = h * aspect;
                float bottom = k.headLine - (1f - t) * h;
                float shift = Mathf.Clamp((0.5f - row.headX) * w, -k.headCentreMax, k.headCentreMax) + row.nudge;
                fr.pivot = new Vector2(0.5f, 0f); fr.anchoredPosition = new Vector2(shift, bottom - k.hipLine);
                v.figWidth = w;
            }
            else { h = k.bustSize; w = h * v.art.rect.width / Mathf.Max(1f, v.art.rect.height); fr.pivot = new Vector2(0.5f, 1f); fr.anchoredPosition = new Vector2(0, boxH - k.bustDrop); v.figWidth = w; }
            fr.sizeDelta = new Vector2(w, h); v.figHeight = h;
            // the prop's point, as a share of the shown (maybe cropped) image
            Vector2 pp = Vector2.zero; v.hasProp = v.artFigure && k.PropFor(heroName, out pp); v.propK = 0;
            if (v.hasProp)
            {
                var pr = v.prop.rectTransform; pr.anchorMin = pr.anchorMax = fr.anchorMin;
                pr.anchoredPosition = fr.anchoredPosition + new Vector2((pp.x - fr.pivot.x) * w, (1f - pp.y / Mathf.Clamp(k.CropFor(heroName), 0.2f, 1f) - fr.pivot.y) * h);
            }
            foreach (var other in new[] { v.flash, v.silhouette })
            {
                var fl = other.rectTransform; fl.pivot = fr.pivot; fl.anchorMin = fr.anchorMin; fl.anchorMax = fr.anchorMax; fl.sizeDelta = fr.sizeDelta; fl.anchoredPosition = fr.anchoredPosition;
            }
        }

        /// <summary>The dark back and gold frame round the board (painted ui-board-frame when it exists).</summary>
        void BuildBoardFrame(HeroesGameTuning gt)
        {
            var k = Tuning<HeroStageTuning>.I;
            float gr = gt.boardBackGrow, x = BoardX - gr, y = BoardTop - 1000 - gr, s = 1000 + 2 * gr;   // LayBoard sets the height
            var painted = UiArt.BoardFrame;
            if (painted != null) { boardBack = Img(play, "BoardBack", x - 8, y - 8, s + 16, s + 16, Color.white, painted, true).rectTransform; return; }
            var back = Img(play, "BoardBack", x, y, s, s, gt.boardBackColour, RoundSprite(20), true);
            boardBack = back.rectTransform; boardRim = Img(back.transform, "Rim", -k.boardRimThick, -k.boardRimThick, s + 2 * k.boardRimThick, s + 2 * k.boardRimThick, k.boardRim, FrameSprite(24, Mathf.RoundToInt(k.boardRimThick)), true).rectTransform;
        }

        RectTransform boardBack, boardRim, boardClip; int laidRows = 5;
        /// <summary>Puts the squares, the frame and the Rush rim where this fight's number of rows wants them. The top edge stays.</summary>
        void LayBoard(int rows)
        {
            FightLayout.SetRows(rows); if (rows == laidRows || boardClip == null) return;
            float step = FightLayout.RowStep, scale = FightLayout.CellScale, more = FightLayout.BoardHeight - boardClip.sizeDelta.y; laidRows = rows;
            foreach (var r in new[] { boardClip, boardBack, hRushGlow != null ? hRushGlow.rectTransform : null, hRushF != null ? hRushF.root : null }) Taller(r, more);
            Grow(boardRim, more); if (hRushF != null) hRushF.Taller(more);
            for (int j = 0; j < cells.Length; j++)
            {
                bool on = j < FightLayout.Cells; cells[j].root.gameObject.SetActive(on); if (!on) continue;
                float side = 192 * scale; cells[j].root.localScale = new Vector3(scale, scale, 1);
                cells[j].root.anchoredPosition = new Vector2((j % N) * CellPitch + (CellPitch - side) / 2, FightLayout.BoardHeight - (j / N + 1) * step + (step - side) / 2);
                float gap = (CellPitch / scale - 192) / 2; cells[j].border.raycastPadding = new Vector4(-gap, 0, -gap, 0);   // a finger between two columns still finds a gem
            }
        }
        // from its foot down by more: the top edge stays
        static void Taller(RectTransform r, float more) { if (r == null) return; r.anchoredPosition -= new Vector2(0, more); Grow(r, more); }
        static void Grow(RectTransform r, float more) { if (r != null) r.sizeDelta += new Vector2(0, more); }

        /// <summary>A board cell's square: the painted ui-cell, else a rounded square.</summary>
        static void StyleCell(Image cell)
        {
            var painted = UiArt.Cell;
            if (painted != null) { cell.sprite = painted; cell.type = Image.Type.Simple; return; }
            cell.sprite = RoundSprite(Mathf.RoundToInt(Tuning<HeroStageTuning>.I.cellCorner)); cell.type = Image.Type.Sliced;
        }

        /// <summary>On a screen wider than the play column the row ends at its sides, as it does at a phone's edge: a robe or an arm that reaches past them goes behind these, which have the colour of the empty screen.</summary>
        void BuildSides(HeroStageTuning k)
        {
            var c = Tuning<HeroesGameTuning>.I.screenBack; const float wide = 1200;
            Img(play, "SideLeft", -wide, k.ledgeY.x, wide, H - k.ledgeY.x, c); Img(play, "SideRight", W, k.ledgeY.x, wide, H - k.ledgeY.x, c);
        }

        void BuildLedge(HeroStageTuning k)
        {
            float y0 = k.ledgeY.x, y1 = k.ledgeY.y, h = y1 - y0;
            var painted = UiArt.Ledge;
            if (painted != null)
            {
                // the painted ledge keeps its own shape along the top; any height left below is the plain dark face
                float ph = Mathf.Min(h, W * painted.rect.height / Mathf.Max(1f, painted.rect.width));
                if (ph < h) Img(play, "LedgeFace", 0, y0, W, h - ph + 2, k.ledgeFaceLow);
                Img(play, "Ledge", 0, y1 - ph, W, ph, Color.white, painted); return;
            }
            var root = HNode(play, "Ledge", 0, y0, W, h);
            Img(root, "Face", 0, 0, W, h, k.ledgeFaceLow);
            var face = Img(root, "FaceLight", 0, 0, W, h - k.ledgeTopHeight, k.ledgeFace, RampSprite());
            face.rectTransform.localScale = new Vector3(1, -1, 1); face.rectTransform.pivot = new Vector2(0, 0.5f); face.rectTransform.anchoredPosition = new Vector2(0, (h - k.ledgeTopHeight) * 0.5f);
            // stone joints, a little irregular so it does not read as a grid
            for (int x = 70, n = 0; x < W; x += 150 + (n % 3) * 40, n++) Img(root, "Joint", x, 6, 3, h - k.ledgeTopHeight - 10, new Color(0, 0, 0, 0.35f));
            Img(root, "Top", 0, h - k.ledgeTopHeight, W, k.ledgeTopHeight, k.ledgeTop);
            Img(root, "TopEdge", 0, h - 2, W, 2, new Color(1, 1, 1, 0.18f));
            Img(root, "Trim", 0, h - k.ledgeTopHeight - k.ledgeTrimThick, W, k.ledgeTrimThick, k.ledgeTrim);
            Img(root, "TrimLow", 0, 0, W, 2, new Color(k.ledgeTrim.r, k.ledgeTrim.g, k.ledgeTrim.b, 0.5f));
        }

        /// <summary>The front halves of the hero's rings: on the ledge, in front of the figure's base and under the strip.</summary>
        void BuildRingFronts(int i, HeroView v, HeroStageTuning k)
        {
            v.targetRingFront = Img(play, "TargetRingFront" + i, 0, 0, k.targetRingSize.x, k.targetRingSize.y, k.targetColour, v.targetRing.sprite); v.targetRingFront.material = v.targetRing.material;
            v.ringFront = Img(play, "TapRingFront" + i, 0, 0, k.ringSize.x, k.ringSize.y, k.readyColour, v.ring.sprite);
            foreach (var ri in new[] { v.ringFront, v.targetRingFront })
            {
                ri.rectTransform.pivot = new Vector2(0.5f, 0.5f); ri.rectTransform.anchoredPosition = new Vector2(FightLayout.Col(i), k.ledgeY.y + k.ringLift); ri.raycastTarget = false;
                ri.type = Image.Type.Filled; ri.fillMethod = Image.FillMethod.Vertical; ri.fillOrigin = (int)Image.OriginVertical.Bottom; ri.fillAmount = 0.5f;
                ri.gameObject.SetActive(false);
            }
        }

        void BuildStrip(int i, HeroView v, HeroStageTuning k)
        {
            float cx = FightLayout.Col(i), sw = k.hpBar.z, x0 = cx - sw * 0.5f;
            var strip = HNode(play, "Strip" + i, x0, k.abilityRow.x, sw, k.nameRow.x + k.nameRow.y * 0.5f - k.abilityRow.x);
            // a clear hit area: a tap on the strip counts as a tap on the hero (Input adds the handler)
            var hit = strip.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = false; v.stripHit = hit;
            v.stripGroup = strip.gameObject.AddComponent<CanvasGroup>();
            float oy = k.abilityRow.x;   // strip local y = canvas y - oy
            // gem and first name, centred together
            v.gem = Img(strip, "Gem", 0, k.nameRow.x - oy - k.gemSize * 0.5f, k.gemSize, k.gemSize, Color.white);
            v.gem.preserveAspect = true;
            v.name = MakeText(strip, "Name", 0, k.nameRow.x - oy - k.nameRow.y * 0.5f, sw, k.nameRow.y, k.nameFont, TextAlignmentOptions.Left, Color.white);
            v.name.fontStyle = FontStyles.Bold; v.name.enableAutoSizing = true; v.name.fontSizeMin = k.stripFontMin; v.name.fontSizeMax = k.nameFont;
            // the shield amount: its own small gold label at the right end of the name row, so the hp number keeps its width
            v.shieldT = MakeText(strip, "ShieldT", 0, k.nameRow.x - oy - k.nameRow.y * 0.5f, sw, k.nameRow.y, k.shieldLabelFont, TextAlignmentOptions.Right, k.shieldLabelColour);
            v.shieldT.fontStyle = FontStyles.Bold; v.shieldT.textWrappingMode = TextWrappingModes.NoWrap; v.shieldT.overflowMode = TextOverflowModes.Overflow;
            v.shieldT.enabled = false;
            // hp bar: back, lagging bar, fill, white flash, shield sliver, frame, then the number
            float hy = k.hpBar.x - oy, hh = k.hpBar.y;
            var gt = Tuning<HeroesGameTuning>.I;
            Img(strip, "HpShadow", -2, hy - 3, sw + 4, hh + 6, new Color(0, 0, 0, 0.55f), RoundSprite(8), true);
            v.ghostBar = MakeBar(strip, "HpGhost", 0, hy, sw, hh, k.hpBack, gt.hpGhostFill);
            v.hpGhost = v.ghostBar.fill.GetComponent<Image>();
            v.hpBar = MakeBar(strip, "Hp", 0, hy, sw, hh, new Color(0, 0, 0, 0), k.hpGood);
            v.hpFill = v.hpBar.fill.GetComponent<Image>();
            // a darker band along the bottom of the fill gives it some depth
            var shade = Img(v.hpBar.fill, "Shade", 0, 0, 0, 0, new Color(0, 0, 0, 0.22f)); var sr = shade.rectTransform; sr.anchorMin = Vector2.zero; sr.anchorMax = new Vector2(1, 0.4f); sr.offsetMin = sr.offsetMax = Vector2.zero;
            var hl = Img(v.hpBar.fill, "Light", 0, 0, 0, 0, new Color(1, 1, 1, 0.22f)); var hr = hl.rectTransform; hr.anchorMin = new Vector2(0, 0.72f); hr.anchorMax = new Vector2(1, 0.9f); hr.offsetMin = hr.offsetMax = Vector2.zero;
            v.hpFlash = Img(v.hpBar.fill, "Flash", 0, 0, 0, 0, new Color(1, 1, 1, 0)); var fr = v.hpFlash.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
            v.hpShield = Img(strip, "Shield", 0, hy + hh - 7, 0, 7, k.shieldColour);
            // a thin code-drawn rim: the painted bar frame is thick enough to crowd the numbers (the boss bar keeps it)
            int rimW = Mathf.Max(1, Mathf.RoundToInt(k.hpRimWidth));
            Img(strip, "HpFrame", -rimW, hy - rimW, sw + 2 * rimW, hh + 2 * rimW, k.hpRim, FrameSprite(6, rimW), true);
            v.hp = MakeText(strip, "HpT", 0, hy, sw, hh, k.hpFontBig, TextAlignmentOptions.Center, Color.white);
            v.hp.fontStyle = FontStyles.Bold; v.hp.textWrappingMode = TextWrappingModes.NoWrap; v.hp.overflowMode = TextOverflowModes.Overflow;
            v.hpEdge = new TextEdge(v.hp, gt.hpEdge, gt.hpEdgeColour);
            v.hpEdge.root.SetAsLastSibling(); v.hp.rectTransform.SetAsLastSibling();
            // charge segments, laid out once the hero's need is known
            v.segRoot = HNode(strip, "Charge", 0, k.segRow.x - oy, sw, k.segRow.y);
            // each segment: a dark grey fill, the charge in the element colour, and a lighter 1 px rim on top, so an empty
            // segment still reads on the dark stone (code drawn: the painted ui-segment tinted dark disappears)
            for (int s = 0; s < v.segBack.Length; s++)
            {
                v.segBack[s] = Img(v.segRoot, "Seg" + s, 0, 0, 10, k.segRow.y, k.segOff, RoundSprite(4), true);
                v.segFill[s] = Img(v.segBack[s].transform, "Fill", 0, 0, 10, k.segRow.y, Color.white, RoundSprite(4), true);
                v.segFill[s].rectTransform.anchorMin = Vector2.zero; v.segFill[s].rectTransform.anchorMax = new Vector2(1, 1); v.segFill[s].rectTransform.offsetMin = v.segFill[s].rectTransform.offsetMax = Vector2.zero;
                v.segRim[s] = Img(v.segBack[s].transform, "Rim", 0, 0, 10, k.segRow.y, k.segRim, FrameSprite(4, 1), true);
                var rr = v.segRim[s].rectTransform; rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = rr.offsetMax = Vector2.zero;
                v.segBack[s].gameObject.SetActive(false);
            }
            v.ability = MakeText(strip, "Ability", -8, k.abilityRow.x - oy, sw + 16, k.abilityRow.y, k.abilityRow.z, TextAlignmentOptions.Center, Color.white);
            v.ability.fontStyle = FontStyles.Bold; v.ability.enableAutoSizing = true; v.ability.fontSizeMin = k.stripFontMin; v.ability.fontSizeMax = k.abilityRow.z;
        }

        /// <summary>
        /// A bubble over a hero: the painted body (ui-bubble without its tail, 9-sliced) and its tail drawn apart, so the tail
        /// keeps its shape at any width. <paramref name="painted"/> false draws a code-made body in the given colour instead
        /// (the ready bubble: the painted body is dark, and the ready bubble is the element colour with dark text).
        /// </summary>
        Bubble MakeBubble(Transform parent, string name, Color back, HeroStageTuning k, Color? rimColour = null, int rimW = 2, bool painted = true)
        {
            var b = new Bubble();
            b.rt = HNode(parent, name, 0, 0, 200, k.bubble.x); b.rt.pivot = new Vector2(0.5f, 0f);
            var body = painted ? UiArt.BubbleBody : null; var tail = painted ? UiArt.BubbleTail : null;
            bool art = body != null && tail != null;
            if (art)
            {
                // the painted body has its own dark fill; the state colour only tints it
                var tint = Color.Lerp(back, Color.white, 0.55f);
                b.tail = Img(b.rt, "Tail", 0, 0, 30, 20, tint, tail); b.tail.rectTransform.pivot = new Vector2(0.5f, 1f); b.tailY = 5f;
                b.back = Img(b.rt, "Back", 0, 0, 200, k.bubble.x, tint, body, true);
                b.back.pixelsPerUnitMultiplier = Mathf.Max(1f, (body.border.y + body.border.w + 8f) / Mathf.Max(1f, k.bubble.x));
                b.tail.rectTransform.SetAsLastSibling();   // over the body's bottom rim, so the two read as one shape
            }
            else
            {
                b.tail = Img(b.rt, "Tail", 100 - 9, -9, 18, 18, back); b.tail.rectTransform.pivot = new Vector2(0.5f, 0.5f); b.tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); b.tailY = 2f;
                b.back = Img(b.rt, "Back", 0, 0, 200, k.bubble.x, back, RoundSprite(14), true);
            }
            b.tail.raycastTarget = false; b.back.raycastTarget = false;
            // a rim over the bubble: faint white by default, a state colour when asked for (the strike bubble)
            b.rim = Img(b.back.transform, "Rim", 0, 0, 200, k.bubble.x, rimColour ?? new Color(1, 1, 1, art ? 0f : 0.35f), FrameSprite(14, rimW), true);
            var rim = b.rim.rectTransform; rim.anchorMin = Vector2.zero; rim.anchorMax = Vector2.one; rim.offsetMin = rim.offsetMax = Vector2.zero;
            b.rim.raycastTarget = false;
            b.t = MakeText(b.rt, "T", 0, 0, 200, k.bubble.x, k.bubble.y, TextAlignmentOptions.Center, Color.white); b.t.fontStyle = FontStyles.Bold;
            b.t.enableAutoSizing = true; b.t.fontSizeMin = k.bubbleFontMin; b.t.fontSizeMax = Mathf.Max(k.bubbleFontMin, k.bubble.y);
            b.t.textWrappingMode = TextWrappingModes.Normal; b.t.overflowMode = TextOverflowModes.Overflow; b.t.margin = new Vector4(10, 0, 10, 0);
            b.rt.gameObject.SetActive(false);
            return b;
        }

        void BuildFront(int i, HeroView v, HeroStageTuning k)
        {
            var body = FightLayout.Body(i);
            var front = HNode(play, "HeroFront" + i, body.x, body.y, 0, 0); front.pivot = new Vector2(0.5f, 0.5f); front.anchoredPosition = body; v.front = front;
            v.strike = MakeBubble(front, "Strike", k.bubbleTarget, k, k.bubbleTargetRimColour, Mathf.RoundToInt(k.bubbleTargetRim));
            v.tap = MakeBubble(front, "Tap", k.bubbleReady, k, new Color(1, 1, 1, 0.45f), 2, false);
            v.hush = MakeBubble(front, "Silenced", k.bubbleHush, k);
            v.bench = MakeBubble(front, "Benched", k.bubbleBench, k);
            v.down = MakeBubble(front, "Down", k.bubbleBench, k);
        }

        void BuildRushBar(HeroStageTuning k)
        {
            var r = k.rushRect;
            rushBar = HNode(play, "RushBar", r.x, r.y, r.z, r.w);
            Panel(rushBar, "Back", 0, 0, r.z, r.w, UiArt.Panel, k.rushBack, k.rushRim, 16, 3, out rushRim);
            float d = r.w - 12;
            var face = UiArt.RushRing;
            rushRingBack = Img(rushBar, "RingBack", 10, 6, d, d, new Color(1, 1, 1, face != null ? 1f : 0.15f), face != null ? face : CircleRingSprite());
            // the painted face is opaque in the middle: the sweep goes on top of that dark centre, inside the gold frame
            float si = face != null ? d * 0.17f : 0f;
            rushRing = Img(rushBar, "Ring", 10 + si, 6 + si, d - 2 * si, d - 2 * si, k.rushFill, CircleRingSprite());
            rushRing.type = Image.Type.Filled; rushRing.fillMethod = Image.FillMethod.Radial360; rushRing.fillOrigin = (int)Image.Origin360.Top; rushRing.fillClockwise = false;
            rushNum = MakeText(rushBar, "Num", 10, 6, d, d, 26, TextAlignmentOptions.Center, Color.white); rushNum.fontStyle = FontStyles.Bold;
            rushTitle = MakeText(rushBar, "Title", d + 26, r.w * 0.5f - 2, r.z - d - 40, r.w * 0.5f, k.rushTitleFont, TextAlignmentOptions.Left, k.rushFill); rushTitle.fontStyle = FontStyles.Bold;
            rushTitle.enableAutoSizing = true; rushTitle.fontSizeMin = 20; rushTitle.fontSizeMax = k.rushTitleFont;
            rushSub = MakeText(rushBar, "Sub", d + 26, 4, r.z - d - 40, r.w * 0.5f - 4, k.rushSubFont, TextAlignmentOptions.Left, new Color(0.92f, 0.88f, 0.75f));
            rushSub.enableAutoSizing = true; rushSub.fontSizeMin = 16; rushSub.fontSizeMax = k.rushSubFont;
            rushNote = MakeText(rushBar, "Note", 20, 0, r.z - 40, r.w, 28, TextAlignmentOptions.Center, Color.white); rushNote.fontStyle = FontStyles.Bold;
            rushNote.enableAutoSizing = true; rushNote.fontSizeMin = 16; rushNote.fontSizeMax = 28;
            rushBar.gameObject.SetActive(false);
        }

        void BuildAbilityBar(HeroStageTuning k)
        {
            var r = k.abilityRect;
            abBar = HNode(play, "AbilityBar", r.x, r.y, r.z, r.w);
            var back = Panel(abBar, "Back", 0, 0, r.z, r.w, UiArt.Panel, k.panelBack, k.panelRim, 22, 3, out abRim);
            back.raycastTarget = true;   // taps on the bar do not fall through to the board
            // talk-style portrait: the hero's figure cut to head and shoulders, standing at the left and rising out of the
            // top of the frame (a window with a rect mask, taller than the bar)
            var pr = k.portrait; float clipH = r.w - pr.w + pr.z;
            abPortrait = HNode(abBar, "Portrait", pr.x, pr.w, pr.y, clipH); abPortrait.gameObject.AddComponent<RectMask2D>();
            abBust = Img(abPortrait, "Bust", 0, 0, 10, 10, Color.white); abBust.raycastTarget = false;
            float tx = pr.x + pr.y + 16, tw = r.z - tx - k.fireButton.x - 30, ph = k.namePlate.x;
            // top row: the name plate (the hero and its state, rim in the element colour) and, to its right, the ability name
            float rowY = r.w - 14 - ph;
            abPlate = Img(abBar, "NamePlate", tx, rowY, 220, ph, k.namePlateFill, RoundSprite(12), true);
            abPlateRim = Img(abPlate.transform, "Rim", 0, 0, 220, ph, Color.white, FrameSprite(12, 2), true);
            var prr = abPlateRim.rectTransform; prr.anchorMin = Vector2.zero; prr.anchorMax = Vector2.one; prr.offsetMin = prr.offsetMax = Vector2.zero;
            abPlateT = MakeText(abPlate.transform, "T", 14, 0, 200, ph, k.namePlate.y, TextAlignmentOptions.MidlineLeft, Color.white);
            abPlateT.fontStyle = FontStyles.Bold; abPlateT.textWrappingMode = TextWrappingModes.NoWrap;
            // the ability name in the element colour (RefreshAbilityBar places it right of the plate), then one sentence of what
            // it does under the row. One row for both keeps the panel 160 tall, so it fits between the hero bubbles and the dazed tag.
            abTitle = MakeText(abBar, "Title", tx + 234, rowY, tw - 234, ph, k.abilityNameFont, TextAlignmentOptions.MidlineLeft, Color.white);
            abTitle.fontStyle = FontStyles.Bold; abTitle.enableAutoSizing = true; abTitle.fontSizeMin = 28; abTitle.fontSizeMax = k.abilityNameFont;
            abTitle.textWrappingMode = TextWrappingModes.NoWrap; abTitle.overflowMode = TextOverflowModes.Ellipsis;
            float textTop = rowY - 6;
            abText = MakeText(abBar, "Text", tx, 12, tw, textTop - 12, k.abilityTextFont, TextAlignmentOptions.TopLeft, new Color(0.9f, 0.92f, 0.97f));
            abText.textWrappingMode = TextWrappingModes.Normal; abText.enableAutoSizing = true; abText.fontSizeMin = k.abilityTextFontMin; abText.fontSizeMax = k.abilityTextFont;
            abText.lineSpacing = -10;   // three lines of 28 px fit; the longest ability text is about 145 characters
            // tap to fire button on the right
            var fb = UiArt.Button;
            var btnImg = Img(abBar, "Fire", r.z - k.fireButton.x - 16, (r.w - k.fireButton.y) * 0.5f, k.fireButton.x, k.fireButton.y, k.fireButtonColour, fb != null ? fb : RoundSprite(18), true);
            btnImg.raycastTarget = true; abFire = btnImg.rectTransform;
            abFire.gameObject.AddComponent<FireButton>().owner = this;
            abFireT = MakeText(abFire, "T", 0, 0, k.fireButton.x, k.fireButton.y, 30, TextAlignmentOptions.Center, k.fireButtonText);
            abFireT.fontStyle = FontStyles.Bold; abFireT.text = "TAP\nTO FIRE"; abFireT.lineSpacing = -18;
            abFire.gameObject.SetActive(false);
        }

        sealed class FireButton : MonoBehaviour, IPointerClickHandler
        {
            public HeroesGame owner;
            public void OnPointerClick(PointerEventData e) { if (owner != null) owner.FireFromBar(); }
        }

        /// <summary>The ability bar's tap to fire: fires the hero the bar shows, through the same gates as a tap on the hero.</summary>
        void FireFromBar()
        {
            if (!InputOpen || GateHeld) return;
            int s = AbilitySlot(); if (s < 0) return;
            if (FireGate != null && !FireGate(s)) return;
            PlayLog.Act("fire", s, -1, () => Rules.FireHero(g, s));
        }

        /// <summary>A tap on a hero shows its ability in the bar (it never fires by itself; Input decides that).</summary>
        void PickAbility(int slot) { abPick = slot; abPickAt = hudClock; }

        /// <summary>Card busts and figures follow the fight's team (the team can change between fights).</summary>
        void RefreshPortraits()
        {
            var k = Tuning<HeroStageTuning>.I;
            for (int i = 0; i < heroes.Length && i < g.team.Length; i++)
            {
                var v = heroes[i]; if (v == null) continue;
                DressHero(i, v, k);
                v.segCount = -1; v.leanAt = -1; v.downK = 0; v.woundK = 0; v.wasReady = false;
            }
            LoadPoses();   // after the figures let go of the last team's
            for (int i = 0; i < heroes.Length && i < g.team.Length; i++) if (heroes[i] != null) SeatPoses(i, heroes[i], k, true);
            abPick = -1; abPickAt = -99f; rushMax = 0; abBustFor = null;
            OrderHeroes();
        }

        /// <summary>Puts the library picture of the hero in slot <paramref name="i"/> on its figure and fits it.</summary>
        void DressHero(int i, HeroView v, HeroStageTuning k)
        {
            var art = HeroArtLibrary.HeroArt(g.team[i].Name);
            v.artFigure = art != null && art.figure != null;
            v.art = v.artFigure ? CropTop(art.figure, k.CropFor(g.team[i].Name)) : art != null ? art.bust : null;
            v.figure.sprite = v.art; v.flash.sprite = v.art; v.silhouette.sprite = v.art;
            v.figure.enabled = true;
            if (v.art == null) { v.figure.sprite = CircleSprite(); v.flash.sprite = CircleSprite(); v.silhouette.sprite = CircleSprite(); }
            FitFigure(v, g.team[i].Name, k);
        }

        static readonly System.Collections.Generic.Dictionary<(Sprite, int), Sprite> cropped = new System.Collections.Generic.Dictionary<(Sprite, int), Sprite>();

        /// <summary>The top <paramref name="share"/> of a sprite as its own sprite (a full-body figure cut at the hips).</summary>
        static Sprite CropTop(Sprite s, float share)
        {
            share = Mathf.Clamp(share, 0.2f, 1f);
            if (s == null || share >= 0.999f) return s;
            var key = (s, Mathf.RoundToInt(share * 1000));
            if (cropped.TryGetValue(key, out var c) && c != null) return c;
            var r = s.rect; float h = Mathf.Round(r.height * share);
            c = Sprite.Create(s.texture, new Rect(r.x, r.y + r.height - h, r.width, h), new Vector2(0.5f, 0f), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            c.name = s.name + "-upper"; c.hideFlags = HideFlags.DontSave;
            return cropped[key] = c;
        }

        // ------------------------------------------------------------------ per frame


        /// <summary>A match of n gems in the hero's colour, as link <paramref name="chain"/> of a chain: a hero with poses strikes, the others lean toward the boss.</summary>
        public void PulseCard(int slot, int n, int chain = 1)
        {
            if (slot < 0 || slot >= N || heroes[slot] == null) return;
            var k = Tuning<HeroStageTuning>.I; var v = heroes[slot]; chainLink = chain;
            if (v.player != null) { v.player.Match(Tuning<HeroPoseTuning>.I.Power(n, chain), MatchDelay(k), chain); return; }
            float amp = n >= 5 ? 1.4f : n == 4 ? 1.2f : 1f;
            if (v.leanAt >= 0 && hudClock - v.leanAt < k.lean.z && v.leanAmp > amp) return;
            v.leanAt = hudClock + k.leanDelay; v.leanAmp = amp;
        }

        void RefreshHero(int i)
        {
            var gt = Tuning<HeroesGameTuning>.I; var k = Tuning<HeroStageTuning>.I;
            var h = g.team[i]; var v = heroes[i]; var sh = Director.shown;
            double hpShown = sh.hp[i];
            bool down = hpShown <= 0, hush = h.Hush > 0 && !down;
            // Lab 'wounded': it stays on its feet, bent and dim, instead of sliding behind the ledge
            bool stays = down && g.lab.wounded && !h.Bench, gone = down && !stays;
            Color col = cols[h.C];
            bool still = ReducedMotion;

            // body rect: the director's shove and drop move the whole hero (rings and bubbles too)
            var body = FightLayout.Body(i); var off = Director.CardOffset(i);
            v.root.anchoredPosition = body + off; v.front.anchoredPosition = body + off;

            // the figure: breathe, lean toward the boss on a match, kneel when down
            v.downK = Mathf.MoveTowards(v.downK, gone ? 1f : 0f, Heroes.VFX.FxClock.RealDt / (v.player == null ? 0.35f : gone ? v.player.m.drop : v.player.m.rise));
            float br = 1f, leanY = 0f, leanR = 0f;
            if (!still && !gone)
            {
                // each hero breathes at its own pace and phase, so the row never bobs together (feel pass)
                float per = Mathf.Max(0.5f, k.breathe.y * (1f + k.breatheSpread * (Mathf.Repeat(i * 0.618f, 1f) - 0.5f)));
                br = 1f + k.breathe.x * Mathf.Sin(2f * Mathf.PI * (hudClock / per + i * 0.37f));   // the HUD clock stops with pause, so the breath picks up where it stopped
            }
            if (v.leanAt >= 0)
            {
                float a = (hudClock - v.leanAt) / Mathf.Max(0.05f, k.lean.z);
                if (a >= 1f) v.leanAt = -1;
                else if (a > 0 && !gone && !still) { float e = Mathf.Sin(Mathf.PI * a); leanY = k.lean.x * v.leanAmp * e; leanR = (i < 2 ? -1f : i > 2 ? 1f : 0f) * k.lean.y * v.leanAmp * e; }
            }
            // a hero under a quarter of its health sags: a small tilt, a few px down and a little dimmer, until healed or down.
            // A fallen one slides down behind the ledge, and rises the same way back.
            bool wounded = stays || !down && h.Max > 0 && hpShown / h.Max < k.woundBelow;
            v.woundK = Mathf.MoveTowards(v.woundK, wounded ? 1f : 0f, Heroes.VFX.FxClock.RealDt / 0.35f);
            float dk = Mathf.SmoothStep(0f, 1f, v.downK), wk = Mathf.SmoothStep(0f, 1f, v.woundK);
            float sink = k.downPose.x * dk + k.woundPose.x * wk, tilt = (i >= 2 ? -1f : 1f) * (k.downPose.y * dk + k.woundPose.y * wk);
            if (still) tilt = 0;
            v.pose.anchoredPosition = new Vector2(k.clipWidth * 0.5f, leanY - sink);
            v.pose.localRotation = Quaternion.Euler(0, 0, leanR + tilt + Director.CardTilt(i));
            // a downed hero shrinks toward its hips: it is drawn in front of its neighbours (OrderHeroes), so it stays in view
            // without covering their faces
            float ds = Mathf.Lerp(1f, k.downScale, dk);
            v.pose.localScale = new Vector3(ds, br * ds, 1f);
            float aside = StepAside(i, v); v.pose.anchoredPosition += new Vector2(aside, 0);
            if (v.player != null) PoseHero(i, v, gone, dk, wk, k);

            Color fc = Color.white;
            if (h.Bench) fc = k.benchTint;
            if (hush) fc = Color.Lerp(fc, k.hushTint, 0.8f);
            fc = Color.Lerp(fc, fc * k.woundTint, wk); if (stays) fc = Color.Lerp(fc, k.woundedStayTint, wk);
            fc = Color.Lerp(fc, k.downTint, dk);
            // a hit no longer tints the figure (a 0.4 multiply toward red for 0.2 to 0.3 s read as a salmon cut-out): the
            // director's capped colour flash and the rim behind the figure say hit (HeroesFx.FigureFlash, polish round 5)
            v.figure.color = fc;
            bool locked = g.friend == i && v.chains.sprite != null; if (v.chains.gameObject.activeSelf != locked) v.chains.gameObject.SetActive(locked);
            v.flash.color = Director.FigureFlash(i);

            // health: number big, max small; a drop flashes the fill and reddens the number's edge
            v.hpBar.Set(hpShown / h.Max); v.ghostBar.Set(sh.ghost[i] / h.Max);
            if (v.lastHp >= 0 && hpShown < v.lastHp - 0.5) { v.hurtT = feel.hurtFlashTime; v.bigHit = v.lastHp - hpShown >= 0.2 * h.Max; v.hitAge = 0; }
            v.lastHp = hpShown;
            v.hitAge += Heroes.VFX.FxClock.RealDt;
            float hf = feel.hurtFlashTime > 0 ? Mathf.Clamp01(v.hurtT / feel.hurtFlashTime) : 0f;
            float share = h.Max > 0 ? (float)(hpShown / h.Max) : 0f;
            Color hpc = share <= k.hpBreaks.y ? k.hpLow : share <= k.hpBreaks.x ? Color.Lerp(k.hpLow, k.hpMid, Mathf.InverseLerp(k.hpBreaks.y, k.hpBreaks.x, share) * 0.6f + 0.4f) : k.hpGood;
            int cur = Mathf.CeilToInt((float)System.Math.Max(0, hpShown)), max = Mathf.RoundToInt((float)h.Max);
            float big = k.hpFontBig * (v.bigHit ? 1f + (feel.bigHitScale - 1f) * hf * 0.5f : 1f);
            double shieldNow = sh.shield[i];
            bool rising = down && !h.Bench && Rules.CanRise(g);   // a benched hero never rises (the rules skip it), so it shows no meter
            bool shieldLabel = shieldNow > 0 && !rising;
            v.shieldT.enabled = shieldLabel;
            if (shieldLabel) { int sn = Mathf.CeilToInt((float)shieldNow); if (v.saidShield.New(sn)) v.saidShield.text = "+" + sn; v.shieldT.text = v.saidShield.text; }
            if (rising)
            {
                v.hpBar.Set(h.Rev / Rules.RiseNeed(g.lab)); v.ghostBar.Set(0);
                hpc = new Color(col.r, col.g, col.b, 0.75f);
                int rev = Mathf.FloorToInt((float)h.Rev), revNeed = (int)Rules.RiseNeed(g.lab);
                if (v.saidHp.New((true, rev, revNeed, k.hpFontBig))) v.saidHp.text = "<size=" + (k.hpFontBig * 0.7f).ToString("0", CultureInfo.InvariantCulture) + ">Rising " + rev + "/" + revNeed + "</size>";
                v.hp.text = v.saidHp.text;
            }
            else
            {
                if (v.saidHp.New((false, cur, max, big * k.hpFontSmallShare))) v.saidHp.text = cur + "<size=" + (big * k.hpFontSmallShare).ToString("0", CultureInfo.InvariantCulture) + ">/" + max + "</size>";
                v.hp.text = v.saidHp.text;
            }
            v.hpFill.color = hpc; v.hp.fontSize = big;
            float ff = 1f - Mathf.Clamp01(v.hitAge / Mathf.Max(0.01f, Tuning<HeroesGameHudTuning>.I.hpFlashTime * 1.5f));
            v.hpFlash.color = new Color(1, 1, 1, ff * 0.9f);
            v.hpGhost.color = Color.Lerp(gt.hpGhostFill, Tuning<HeroesGameHudTuning>.I.hpGhostDrain, Mathf.Clamp01(v.hitAge / 0.45f));
            v.hpEdge.colour = Color.Lerp(gt.hpEdgeColour, gt.hpEdgeHurt, hf);
            double shield = sh.shield[i];
            float shW = shield > 0 && h.Max > 0 ? Mathf.Clamp01((float)(shield / h.Max)) * k.hpBar.z : 0f;
            v.hpShield.rectTransform.sizeDelta = new Vector2(shW, 7); v.hpShield.enabled = shW > 0;

            // charge: one segment per segCharge, an odd need leaves a last half segment; lit in the element colour, white and glowing when full
            bool held = g.lab.tapfire && !down && !hush && h.Charge >= h.Need;
            bool full = h.Queued || held;
            bool ready = !down && !hush && (full || h.Charge >= h.Need);
            Segments(v, h, full || h.Charge >= h.Need, col, k);
            // a chapter fight before abilities come in shows no bar and no ability name: they would never do anything
            if (v.segRoot.gameObject.activeSelf == g.lab.nocasts) { v.segRoot.gameObject.SetActive(!g.lab.nocasts); v.ability.enabled = !g.lab.nocasts; }

            // strip text
            v.name.text = First(h.Name);
            var gemArt = BoardLook.Gem(h.C, 0);
            v.gem.sprite = gemArt != null ? gemArt : HudShape(h.C); v.gem.color = gemArt != null ? Color.white : col;
            // gem and name centred together over the strip, in the room the shield label leaves
            float room = k.hpBar.z - (shieldLabel ? v.shieldT.GetPreferredValues(v.shieldT.text, 200, k.nameRow.y).x + 4 : 0);
            float nw = Mathf.Max(0, Mathf.Min(v.name.GetPreferredValues(v.name.text, 400, k.nameRow.y).x + 2, room - k.gemSize - 6));
            float gx = Mathf.Max(0, (room - nw - k.gemSize - 6) * 0.5f);
            v.gem.rectTransform.anchoredPosition = new Vector2(gx, v.gem.rectTransform.anchoredPosition.y);
            var nr = v.name.rectTransform; nr.anchoredPosition = new Vector2(gx + k.gemSize + 6, nr.anchoredPosition.y); nr.sizeDelta = new Vector2(nw, nr.sizeDelta.y);
            // Lab 'boardcast': what the board adds to this hero's ability right now stands under its name
            double add = h.Hp > 0 && !h.Bench ? Rules.CastBonus(g, h).Add : 0;
            int kept = h.Hp > 0 && h.Sp != null && h.Sp.Kind == "riposte" ? h.Blocks : 0;   // Shield Bash (Orrin): what the attacks he blocked add to his next cast
            v.ability.text = h.Sp == null ? "" : add > 0 ? BonusText(h, add) : kept > 0 ? "Bash +" + (h.Sp.Rest * kept).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "x" : h.Sp.Name;
            v.ability.color = Color.Lerp(col, Color.white, add > 0 || kept > 0 ? 0.8f : k.abilityWhiten);
            v.stripGroup.alpha = gone || h.Bench ? k.stripDownAlpha : 1f;

            // glow behind the figure: the director's glow, a pulse while queued or held, the ready breathe
            if (ready && !v.wasReady) v.readyAt = hudClock;
            v.wasReady = ready;
            float glowA = Director.CardGlowAmt(i) * gt.cardGlowAlpha;
            v.glow.color = Heroes.VFX.Fx.Hdr(Color.Lerp(col, Color.white, 0.25f), glowA);
            RefreshProp(v, h, ready, down || hush || h.Bench, col, k);
            // the light's point is the prop in the base pose: while another pose shows it is off
            if (v.player != null && v.player.Pose != HeroPose.Base && v.player.Pose != HeroPose.IdleB) { v.prop.enabled = false; v.propStar.enabled = false; }
            // a ready hero gets a copy of its own figure behind it, in the element colour, a little bigger and pulsing
            v.silhouette.enabled = ready;
            if (ready)
            {
                float sa = k.readyGlow.x + k.readyGlow.y * (still ? 0f : Mathf.Sin((hudClock - v.readyAt) * k.readyGlow.z));
                v.silhouette.color = new Color(col.r, col.g, col.b, Mathf.Clamp01(sa));
                v.silhouette.rectTransform.localScale = new Vector3(k.readySilhouetteScale, k.readySilhouetteScale, 1f);
            }
            v.shieldGlow.color = Heroes.VFX.Fx.Hdr(k.shieldColour, shield > 0 ? k.shieldGlow * (0.85f + 0.15f * Mathf.Sin(hudClock * 3f)) : 0f);

            // rings at the feet and bubbles over the head
            // no next-attack bubble while an attack still shows, nor for planBubbleGrace after: "Strike in 2" during the strike
            // read as a second one
            bool canAim = !g.over && sh.bossDef == g.boss.D && (Director.Cine == null || !Director.Cine.Active) && BossStage.InFlightKind == null
                && !BossStage.AttackShowing(k.planBubbleGrace) && !Director.HitShowing;
            string strike = canAim ? StrikeText(i) : null;
            v.targetRing.gameObject.SetActive(strike != null);
            if (strike != null) { var tc = k.targetColour; tc.a = Mathf.Lerp(k.targetRingAlpha.x, k.targetRingAlpha.y, 0.5f + 0.5f * Mathf.Sin(hudClock * 4f)); v.targetRing.color = tc; }
            v.ring.gameObject.SetActive(ready);
            if (ready)
            {
                var rc = Color.Lerp(col, k.readyColour, 0.5f); rc.a = 0.7f + 0.3f * Mathf.Sin((hudClock - v.readyAt) * 5f); v.ring.color = rc;
                float pop = still ? 1f : Heroes.VFX.Ease.OutBack(Mathf.Clamp01((hudClock - v.readyAt) / 0.35f));
                v.ring.rectTransform.localScale = new Vector3(pop, pop, 1);
            }
            // the front halves on the ledge follow the hero (shove and drop included)
            var ringAt = new Vector2(FightLayout.Col(i) + off.x, k.ledgeY.y + k.ringLift + off.y);
            v.targetRingFront.gameObject.SetActive(strike != null); v.ringFront.gameObject.SetActive(ready);
            v.targetRingFront.color = v.targetRing.color; v.ringFront.color = v.ring.color;
            v.targetRingFront.rectTransform.anchoredPosition = ringAt; v.ringFront.rectTransform.anchoredPosition = ringAt;
            v.ringFront.rectTransform.localScale = v.ring.rectTransform.localScale;
            // the ready bubble wears the hero's element colour, with dark text
            if (ready)
            {
                var rb = col; rb.a = k.bubbleReady.a;
                v.tap.back.color = rb;   // the ready bubble is always code drawn, so the element colour shows as it is
                if (v.tap.tail != null) v.tap.tail.color = rb;
                v.tap.t.color = k.bubbleReadyText;
            }
            float by = k.headLine - body.y + k.bubbleLift;
            by = BubbleAt(v.down, down && !(stays && v.hitAge < 1.2f), stays ? "Wounded" : g.friend == i ? "In the cage" : "Down", by, k, v.front.anchoredPosition.x);
            by = BubbleAt(v.bench, h.Bench && !down, "Benched", by, k, v.front.anchoredPosition.x);
            // no "Silenced" bubble while an attack is in flight or a hit shows: the SILENCED tag on the strip says it, and the
            // bubbles stacked over the heads during Void Verdict
            bool hushBubble = hush && BossStage.InFlightKind == null && !Director.HitShowing;
            by = BubbleAt(v.hush, hushBubble, "Silenced, " + h.Hush + (h.Hush > 1 ? " moves" : " move"), by, k, v.front.anchoredPosition.x);
            by = BubbleAt(v.tap, ready, g.lab.tapfire ? "READY, TAP" : g.freeT > 0 ? "Attacks now" : "Fires on your next match", by, k, v.front.anchoredPosition.x);
            BubbleAt(v.strike, strike != null, strike, by, k, v.front.anchoredPosition.x);
            v.raise = strike != null || ready || Abilities.OrrinShield.InFront(i); v.isDown = gone;
            if (i == N - 1 || i == g.team.Length - 1) OrderHeroes();
            if (ready && !still)
            {
                float pq = Mathf.Clamp01((hudClock - v.readyAt) / 0.3f), s = Mathf.LerpUnclamped(1.4f, 1f, Heroes.VFX.Ease.OutBack(pq));
                v.tap.rt.localScale = new Vector3(s, s, 1);
            }
            else v.tap.rt.localScale = Vector3.one;
            v.hpEdge.Sync();
        }

        /// <summary>
        /// Sizes and places one bubble over its hero: one line when the text fits in the width cap, else two lines, and always
        /// inside the screen. Returns the y for the next bubble up.
        /// </summary>
        float BubbleAt(Bubble b, bool on, string text, float y, HeroStageTuning k, float heroX)
        {
            b.Show(on);
            if (!on) return y;
            if (b.t.text != text) b.t.text = text;
            float cap = k.bubbleWrap.x, one = b.t.GetPreferredValues(text, 600, 60).x + 24;
            bool wrap = one > cap;
            float w = wrap ? cap : Mathf.Max(90f, one), h = wrap ? k.bubbleWrap.y : k.bubble.x;
            // keep the whole bubble on screen: slide it sideways, and the tail stays on the hero
            float dx = Mathf.Clamp(heroX, k.bubbleScreenX.x + w * 0.5f, k.bubbleScreenX.y - w * 0.5f) - heroX;
            b.rt.sizeDelta = new Vector2(w, h);
            b.back.rectTransform.sizeDelta = new Vector2(w, h);
            b.t.rectTransform.sizeDelta = new Vector2(w, h);
            if (b.tail != null) b.tail.rectTransform.anchoredPosition = new Vector2(w * 0.5f - dx, b.tailY);
            b.rt.anchoredPosition = new Vector2(dx, y);
            b.h = h;
            return y + h + 12f;
        }

        /// <summary>
        /// Draw order of the five figures (all under the ledge): a downed hero in front of all (it is lowered and shrunk, so
        /// behind its neighbours it vanished), then a targeted or ready hero, so a fist or an arm never hides the strike
        /// target; the rest with the widest figures at the back, so a big figure never covers a neighbour's face. Only moves when the order is wrong, so it does not shuffle every frame.
        /// </summary>
        readonly System.Collections.Generic.List<int> orderSlots = new System.Collections.Generic.List<int>(), orderIdx = new System.Collections.Generic.List<int>();

        System.Comparison<int> backToFront; static readonly System.Comparison<int> upward = (a, b) => a - b;

        void OrderHeroes()
        {
            var slots = orderSlots; var idx = orderIdx; slots.Clear(); idx.Clear();
            for (int j = 0; j < heroes.Length; j++) if (heroes[j] != null) { slots.Add(j); idx.Add(heroes[j].root.GetSiblingIndex()); }
            idx.Sort(upward);   // the plain Sort() makes a comparer each time
            slots.Sort(backToFront ??= (a, b) =>
            {
                int ra = Rank(heroes[a]), rb = Rank(heroes[b]);
                if (ra != rb) return ra - rb;
                int wc = heroes[b].figWidth.CompareTo(heroes[a].figWidth);
                return wc != 0 ? wc : a - b;
            });
            bool same = true;
            for (int n = 0; n < slots.Count; n++) if (heroes[slots[n]].root.GetSiblingIndex() != idx[n]) { same = false; break; }
            if (same) return;
            for (int n = 0; n < slots.Count; n++) heroes[slots[n]].root.SetSiblingIndex(idx[n]);
        }

        /// <summary>A caster stands in front of everyone from the windup to the end of its follow-through. A match strike that had
        /// to move in from the side of the screen, or is too wide for its place, goes to the back, so it hides no neighbour's face.</summary>
        static int Rank(HeroView v) => v.casting ? 3 : v.isDown ? 2 : v.behind ? -1 : v.raise ? 1 : 0;

        /// <summary>"Strike in 2" over the hero the boss aims at next, or null when this hero is not its single target.</summary>
        string StrikeText(int i)
        {
            var b = g.boss; if (b == null || b.D == null) return null;
            if (Rules.CurtainsUp(g)) { int m = System.Math.Max(0, b.Timer); return (b.Behind >> i & 1) == 0 ? null : m <= 1 ? "Mega next move" : "Mega in " + m; }   // Lab 'curtain': everyone behind it is hit
            if (Rules.PagesOut(g)) { int m = System.Math.Max(0, b.Timer); return !b.PageOf.Contains(i) ? null : m <= 1 ? "Mega next move" : "Mega in " + m; }   // Lab 'names': everyone whose page is open is hit
            bool aimed = b.Kind == "strike" || b.Kind == "silence" || b.Kind == "slash" || (b.Kind == "mega" && b.D.Mega != null && b.D.Mega.Kind != "sweep" && !b.Broken);
            if (!aimed || Rules.BossTarget(g) != i) return null;
            string what = b.Kind == "mega" ? "Mega" : KindName(b.Kind);
            int n = System.Math.Max(0, b.Timer);
            if (g.rush > 0 && b.Kind != "mega") return what + " waits";
            if (g.mode == "timed" && b.Kind != "mega") return what + " in " + System.Math.Max(0, (n - 1) * Data.TickS + Data.TickS - g.tickT).ToString("0.0", CultureInfo.InvariantCulture) + "s";
            return n <= 0 ? what + " now" : n == 1 ? what + " next move" : what + " in " + n;
        }

        void Segments(HeroView v, Hero h, bool full, Color col, HeroStageTuning k)
        {
            float per = Mathf.Max(0.5f, k.segCharge), need = Mathf.Max(per, (float)h.Need);
            int count = Mathf.Clamp(Mathf.CeilToInt(need / per - 0.001f), 1, v.segBack.Length);
            if (count != v.segCount || !Mathf.Approximately(need, v.segNeed))
            {
                v.segCount = count; v.segNeed = need;
                float gap = k.segRow.z, sw = k.hpBar.z;
                // the last segment is narrower when it is worth less than a full one
                float lastShare = Mathf.Clamp01((need - per * (count - 1)) / per);
                float unit = (sw - gap * (count - 1)) / (count - 1 + lastShare);
                float x = 0;
                for (int s = 0; s < v.segBack.Length; s++)
                {
                    bool on = s < count; v.segBack[s].gameObject.SetActive(on);
                    if (!on) continue;
                    float w = s == count - 1 ? unit * lastShare : unit;
                    var r = v.segBack[s].rectTransform; r.anchoredPosition = new Vector2(x, 0); r.sizeDelta = new Vector2(Mathf.Max(3, w), k.segRow.y);
                    x += w + gap;
                }
            }
            float target = full ? need : Mathf.Clamp((float)h.Charge, 0, need);
            // the fill sweeps up once the match orbs have landed; a drop (cast, drain) shows at once
            float dt = Heroes.VFX.FxClock.RealDt, lag = Mathf.Max(0, k.chargeSweep.x), dur = Mathf.Max(0.01f, k.chargeSweep.y);
            if (v.chShown < 0 || ReducedMotion || target < v.chShown - 0.001f) { v.chShown = v.sweepFrom = v.sweepTo = target; v.sweepAge = 99f; }
            else if (target > v.sweepTo + 0.001f)
            {
                if (v.sweepAge >= lag + dur) { v.sweepFrom = v.chShown; v.sweepAge = 0; }   // a fresh sweep; one already waiting just aims higher
                v.sweepTo = target;
            }
            float before = v.chShown;
            if (v.sweepAge < 99f)
            {
                v.sweepAge += dt;
                float u = Mathf.Clamp01((v.sweepAge - lag) / dur);
                v.chShown = Mathf.Lerp(v.sweepFrom, v.sweepTo, Heroes.VFX.Ease.OutCubic(u));
                if (u >= 1) { v.chShown = v.sweepTo; v.sweepAge = 99f; }
            }
            float ch = v.chShown;
            Color lit = Color.Lerp(col, Color.white, 0.12f);
            // a full bar pulses toward white
            float pulse = full ? k.segPulse.x * (ReducedMotion ? 0.5f : 0.5f + 0.5f * Mathf.Sin(hudClock * k.segPulse.y)) : 0f;
            for (int s = 0; s < count; s++)
            {
                float a = s * per, b = Mathf.Min(need, a + per);
                float q = Mathf.Clamp01((ch - a) / Mathf.Max(0.01f, b - a));
                var fr = v.segFill[s].rectTransform; fr.anchorMax = new Vector2(q, 1);
                v.segFill[s].enabled = q > 0;
                // the tick: a segment the sweep just completed flashes white and pops a little taller
                if (before < b - 0.001f && ch >= b - 0.001f && !ReducedMotion) v.segFlash[s] = k.segTick.x;
                float fl = v.segFlash[s] > 0 ? Mathf.Clamp01(v.segFlash[s] / Mathf.Max(0.01f, k.segTick.x)) : 0f;
                if (v.segFlash[s] > 0) v.segFlash[s] -= dt;
                v.segFill[s].color = Color.Lerp(full ? Color.Lerp(col, Color.white, pulse) : lit, Color.white, fl * 0.85f);
                v.segRim[s].color = Color.Lerp(full ? Color.Lerp(k.segRim, Color.white, pulse) : k.segRim, Color.white, fl);
                v.segBack[s].rectTransform.localScale = new Vector3(1f, 1f + k.segTick.y * fl, 1f);
            }
        }

        // ------------------------------------------------------------------ ability bar and rush bar

        /// <summary>The hero the ability bar shows: one the player just tapped, else a ready one, else the closest to ready.</summary>
        int AbilitySlot()
        {
            if (abPick >= 0 && abPick < N && hudClock - abPickAt < 6f) return abPick;
            for (int i = 0; i < N && i < g.team.Length; i++)
            {
                var h = g.team[i];
                if (Director.shown.hp[i] > 0 && h.Hush <= 0 && !h.Bench && (h.Queued || h.Charge >= h.Need)) return i;
            }
            int best = -1; double bq = -1;
            for (int i = 0; i < N && i < g.team.Length; i++)
            {
                var h = g.team[i]; if (Director.shown.hp[i] <= 0 || h.Bench) continue;
                double q = h.Need > 0 ? h.Charge / h.Need : 0; if (q > bq) { bq = q; best = i; }
            }
            return best >= 0 ? best : (abPick >= 0 && abPick < N ? abPick : 0);
        }

        /// <summary>The ability's own text from the rules, with its numbers filled in.</summary>
        /// <summary>Lab 'boardcast': the bonus the board gives this hero's ability now, as it shows on the hero's card.</summary>
        public static string BonusText(Hero h, double add) => "+" + JsMath.Round(100 * add).ToString(System.Globalization.CultureInfo.InvariantCulture) + (h.Sp.Kind == "shield" ? "% shield" : "% hit");
        static string AbilityText(Hero h) => h.Sp == null ? "" : Data.Words(h.Sp.Text, h.Sp);

        void RefreshAbilityBar()
        {
            var k = Tuning<HeroStageTuning>.I;
            int s = AbilitySlot();
            // the owner found the always-on bar unnecessary (15 Dec): it shows only for a few seconds after a tap on a hero.
            // It is an overlay on the lower boss scene now, so it also steps aside for a cutscene and a boost offer.
            bool picked = abPick >= 0 && abPick < N && hudClock - abPickAt < 6f;
            bool on = picked && !g.lab.nocasts && s >= 0 && s < g.team.Length && !g.over && g.offer == null && !CineLocked;
            abBar.gameObject.SetActive(on);
            if (!on) return;
            var h = g.team[s]; Color col = cols[h.C];
            bool down = Director.shown.hp[s] <= 0, hush = h.Hush > 0 && !down;
            bool held = g.lab.tapfire && !down && !hush && h.Charge >= h.Need;
            bool ready = !down && !hush && (h.Queued || h.Charge >= h.Need);
            string first = First(h.Name), who;
            if (g.friend == s) who = first + " is in the cage";
            else if (down) who = first + (g.lab.wounded ? " is wounded" : " is down");
            else if (h.Bench) who = first + ", benched";
            else if (hush) who = first + ", silenced " + h.Hush + (h.Hush > 1 ? " moves" : " move");
            else if (held) who = first + ", ready";
            else if (ready) who = first + ", fires on your next match";
            else { int left = Mathf.CeilToInt((float)(h.Need - h.Charge)); who = first + ", " + left + " charge to go"; }
            // name plate (who and state), the ability name in the element colour, one sentence of what it does
            abPlateT.fontSize = k.namePlate.y;
            if (abPlateT.text != who) abPlateT.text = who;
            // the row's width: the text uses the fire button's room while the button is hidden
            float tw = abBar.sizeDelta.x - abText.rectTransform.anchoredPosition.x - (held ? k.fireButton.x + 30 : 24);
            // the plate takes what its text needs, but always leaves the ability name 180 px to its right
            float pw = Mathf.Min(abPlateT.GetPreferredValues(who, 900, k.namePlate.x).x + 30, Mathf.Max(120f, tw - 194f));
            abPlate.rectTransform.sizeDelta = new Vector2(pw, k.namePlate.x); abPlateT.rectTransform.sizeDelta = new Vector2(pw - 20, k.namePlate.x);
            abPlateRim.color = Color.Lerp(col, Color.white, ready ? 0.35f : 0.1f);
            abTitle.text = h.Sp != null ? h.Sp.Name : "";
            abTitle.color = Color.Lerp(col, Color.white, 0.3f);
            abText.text = AbilityText(h);
            FitPortrait(h.Name, k);
            abBust.color = down ? new Color(0.45f, 0.45f, 0.5f) : Color.white;
            if (abRim != null) abRim.color = ready ? k.panelRimReady : k.panelRim;
            else
            {
                var back = abBar.Find("Back").GetComponent<Image>();
                var want = ready && UiArt.PanelReady != null ? UiArt.PanelReady : UiArt.Panel;
                if (want != null && back.sprite != want) back.sprite = want;
            }
            abFire.gameObject.SetActive(held);
            abText.rectTransform.sizeDelta = new Vector2(tw, abText.rectTransform.sizeDelta.y);
            var tr = abTitle.rectTransform;
            tr.anchoredPosition = new Vector2(abPlate.rectTransform.anchoredPosition.x + pw + 14, tr.anchoredPosition.y);
            tr.sizeDelta = new Vector2(Mathf.Max(60f, tw - pw - 14), tr.sizeDelta.y);
            if (held)
            {
                float p = ReducedMotion ? 1f : 1f + 0.04f * Mathf.Sin(hudClock * 6f);
                abFire.localScale = new Vector3(p, p, 1);
            }
        }

        /// <summary>
        /// The ability bar portrait: the hero's figure at its stage size, head top just under the top of the window and the
        /// head centred, so the window shows head and shoulders. A hero without a figure shows its bust, fitted.
        /// </summary>
        void FitPortrait(string heroName, HeroStageTuning k)
        {
            if (abBustFor == heroName) return;
            abBustFor = heroName;
            var art = HeroArtLibrary.HeroArt(heroName);
            var rt = abBust.rectTransform; rt.anchorMin = rt.anchorMax = Vector2.zero;
            float cw = abPortrait.sizeDelta.x, ch = abPortrait.sizeDelta.y;
            if (art != null && art.figure != null)
            {
                var row = k.FigureFor(heroName); var sp = art.figure;
                float hgt = FigureHeight(k, row.headTop, row.scale) * k.portraitScale, wid = hgt * sp.rect.width / Mathf.Max(1f, sp.rect.height);
                abBust.sprite = sp; abBust.preserveAspect = false;
                rt.pivot = new Vector2(0.5f, 1f); rt.sizeDelta = new Vector2(wid, hgt);
                rt.anchoredPosition = new Vector2(cw * 0.5f + (0.5f - row.headX) * wid, ch - k.portraitHeadGap + row.headTop * hgt);
            }
            else
            {
                abBust.sprite = art != null ? art.bust : null; abBust.preserveAspect = true;
                rt.pivot = new Vector2(0.5f, 0f); rt.sizeDelta = new Vector2(cw, ch); rt.anchoredPosition = new Vector2(cw * 0.5f, 0);
            }
            abBust.enabled = abBust.sprite != null;
        }

        /// <summary>The slim bar under the board: the boss clock in a timed fight, else the short notes (stash, gem ban, swap places).</summary>
        void RefreshRushBar()
        {
            var k = Tuning<HeroStageTuning>.I;
            bool rush = g.rush > 0, timed = g.mode == "timed" && !g.over;
            if (rush) rushMax = System.Math.Max(rushMax, g.rush); else rushMax = 0;
            string note = "";
            if (!rush && !timed)
            {
                if (g.stash.HasValue) note = "<color=" + Data.Cols[g.stash.Value].Col + ">Stash held: tap a gem to place it</color>";
                else if (g.ban != null) note = "<color=" + Data.Cols[g.ban.C].Col + ">No " + Data.Cols[g.ban.C].Name + " gems: " + (g.ban.Left <= 0 ? "last swap" : g.ban.Left + (g.ban.Left == 1 ? " swap" : " swaps")) + "</color>";
                else if (g.lab.swapplaces && !g.over) note = g.spUsed ? "<color=#7b8499>Swap places used</color>" : "<color=#8ee6a4>Swap places ready: drag a hero onto another</color>";
            }
            // layout B: the boss plate owns the Rush box, so this bar only carries the boss clock and the short notes
            bool on = !rush && (timed || note.Length > 0) && !g.over;
            rushBar.gameObject.SetActive(on);
            if (!on) return;
            bool ring = rush || timed;
            rushRing.gameObject.SetActive(ring); rushRingBack.gameObject.SetActive(ring); rushNum.gameObject.SetActive(ring);
            rushTitle.gameObject.SetActive(ring); rushSub.gameObject.SetActive(ring); rushNote.gameObject.SetActive(!ring);
            if (rushRim != null) rushRim.color = ring ? k.rushRim : new Color(k.rushRim.r, k.rushRim.g, k.rushRim.b, 0.4f);
            if (!ring) { rushNote.text = note; return; }
            if (rush)
            {
                var c = k.rushFill;
                rushRing.fillAmount = rushMax > 0 ? (float)(g.rush / rushMax) : 1f; rushRing.color = c;
                rushNum.text = g.rush.ToString("0.0", CultureInfo.InvariantCulture);
                rushTitle.color = c;
                rushTitle.text = g.frozen ? "RUSH: boss frozen" : "RUSH: swap fast";
                rushSub.text = "Free swaps until the ring runs out" + (g.forge ? ", hits +50%" : "") + ". Pauses while gems fall";
            }
            else
            {
                var c = Tuning<HeroesGameHudTuning>.I.clockFill;
                rushRing.fillAmount = Mathf.Clamp01((float)(g.tickT / Data.TickS)); rushRing.color = c;
                rushNum.text = System.Math.Max(0, Data.TickS - g.tickT).ToString("0.0", CultureInfo.InvariantCulture);
                rushTitle.color = Tuning<HeroesGameHudTuning>.I.clockText; rushTitle.text = "Boss clock";
                rushSub.text = "The boss acts when the ring fills";
            }
        }
    }
}
