using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The presentation director. HeroesGame forwards every rules event here (<see cref="Play"/>), then calls
    /// <see cref="LateTick"/> once a frame before it redraws. It owns the board tweens, the cutscenes, the boss stage, the
    /// damage numbers and the displayed state: hero and boss bars that hold their old value until an effect's impact
    /// lands, and ice that stays hidden until its crystal arrives. It reads the game and never writes to it.
    /// </summary>
    public sealed class HeroesFx : MonoBehaviour
    {
        public static HeroesFx I { get; private set; }
        public HeroesGame game;
        public FxStage S;
        public Game G => game.Game;

        public readonly Shown shown = new Shown();
        public DamageNumbers Numbers { get; private set; }
        public BoardFx Board { get; private set; }
        public CutsceneDirector Cine { get; private set; }
        public BossStage Boss { get; private set; }
        public RareKit Rares { get; private set; }

        // ------------------------------------------------------------------ layout (play px, origin bottom-left)

        public const float W = 1080, H = 2400;
        // Layout B (heroes on stage): these read FightLayout, so every effect follows the hero figures and the board.
        /// <summary>Centre of board cell j (row 0 is the top row).</summary>
        public static Vector2 Cell(int j) => FightLayout.Cell(j);
        /// <summary>Centre of hero <paramref name="slot"/>: the middle of its upper body above the ledge.</summary>
        public static Vector2 Card(int slot) => FightLayout.Body(slot);
        /// <summary>Top edge centre of the hero's body rect, where incoming hits land.</summary>
        public static Vector2 CardTop(int slot) => FightLayout.BodyTop(slot);
        /// <summary>Where the hero meets the ledge (its feet on this stage).</summary>
        public static Vector2 CardFeet(int slot) => FightLayout.Feet(slot);
        /// <summary>The hero's head.</summary>
        public static Vector2 CardHead(int slot) => FightLayout.Head(slot);
        public static readonly Vector2 BossHome = new Vector2(540, 1935);
        public Vector2 BossCentre => Boss != null && Boss.View != null ? Boss.View.Centre : BossHome;
        public RectTransform CardRect(int slot) => game.HeroRect(slot);
        public RectTransform CellRect(int j) => game.CellRect(j);
        public RectTransform PlayRect => game.PlayRect;

        // ------------------------------------------------------------------ card reactions (read by HeroesGame)

        // shoveAge and flashAge count up from the hit (-1 = none). The shove's way out runs on real time and its way back
        // on the effect clock, so a hit-stop holds the struck card at full shove (vfx-spec: hit-stop holds the struck card).
        sealed class CardFx
        {
            public Vector2 shove; public float shoveT, flashT, tintT, tintLen = 0.2f, tilt, glowT;
            public float shoveAge = -1, flashAge = -1, flashHold, pulseAge = -1, pulseAmp, flareT, downK, heroFlashT, heroFlashLen = 0.08f;
            public Color heroFlashCol = Color.white;
            public Vector2 nudge; public float nudgeAt = -99, nudgeLen;
        }
        readonly CardFx[] cards = { new CardFx(), new CardFx(), new CardFx(), new CardFx(), new CardFx() };

        bool Calm => S != null && S.feel != null && S.feel.reducedMotion;

        // heroes.html fxB_cardPose: 50 ms out, then a squared fall over the rest of the 300 ms
        static float ShoveEnv(float e, HeroesFxTuning tk)
        {
            if (e < 0 || e >= tk.shoveTime) return 0;
            if (e < tk.shoveIn) return e / Mathf.Max(0.001f, tk.shoveIn);
            float q = 1 - (e - tk.shoveIn) / Mathf.Max(0.001f, tk.shoveTime - tk.shoveIn);
            return q * q;
        }

        /// <summary>Shove offset for a card this frame (play px), plus the drop of a downed card.</summary>
        public Vector2 CardOffset(int s)
        {
            if (s < 0 || s >= 5 || Calm) return Vector2.zero;
            var c = cards[s]; var tk = Tuning<HeroesFxTuning>.I;
            return c.shove * ShoveEnv(c.shoveAge, tk) + new Vector2(0, -tk.downDrop * c.downK) + NudgeOffset(c);
        }

        /// <summary>A small move of a hero's figure out by <paramref name="off"/> play px and back over <paramref name="sec"/>
        /// real seconds: the lift as a wave passes, the dip as a ward locks. A new one replaces the last. Still with Reduced motion.</summary>
        public void Nudge(int s, Vector2 off, float sec)
        {
            if (s < 0 || s >= 5) return;
            cards[s].nudge = off; cards[s].nudgeAt = Now; cards[s].nudgeLen = Mathf.Max(0.05f, sec);
        }
        static Vector2 NudgeOffset(CardFx c)
        {
            float q = (Now - c.nudgeAt) / Mathf.Max(0.05f, c.nudgeLen);
            return q <= 0 || q >= 1 ? Vector2.zero : c.nudge * Mathf.Sin(q * Mathf.PI);
        }
        /// <summary>Tilt in degrees: a heavy hit's lean, plus the lean of a downed card.</summary>
        public float CardTilt(int s)
        {
            if (s < 0 || s >= 5 || Calm) return 0;
            var c = cards[s]; var tk = Tuning<HeroesFxTuning>.I;
            // heroes.html leans the three right cards clockwise and the two left ones the other way
            return c.tilt * ShoveEnv(c.shoveAge, tk) + (s >= 2 ? -tk.downTilt : tk.downTilt) * c.downK;
        }
        /// <summary>
        /// 0..1 white flash amount for the HUD's whole-card overlay: full for the hit's frames, then a short fade (only with
        /// cardFlashWhole on; by default a hit shows <see cref="HitMark"/> instead, so name and hp stay readable); also the
        /// flare of a big match.
        /// </summary>
        public float CardFlash(int s)
        {
            if (s < 0 || s >= 5) return 0;
            var c = cards[s]; var tk = Tuning<HeroesFxTuning>.I; float w = 0;
            if (tk.cardFlashWhole && c.flashAge >= 0 && c.flashHold > 0 && !Calm)
            {
                // half a frame of slack: the flash is set and aged in the same frame before the card redraws
                if (c.flashAge <= c.flashHold + 0.5f / 60f) w = 1;
                else if (c.flashAge < c.flashHold + 0.5f / 60f + tk.flashFade) w = tk.flashFadeFrom * (1 - (c.flashAge - c.flashHold - 0.5f / 60f) / Mathf.Max(0.001f, tk.flashFade));
            }
            if (c.flareT > 0) w = Mathf.Max(w, tk.pulseFlareFrom * c.flareT / Mathf.Max(0.001f, tk.pulseFlareLife));
            if (c.heroFlashT > 0 && !Calm) w = Mathf.Max(w, Mathf.Clamp01(c.heroFlashT / Mathf.Max(0.01f, tk.hitMarkLife)));   // FlashHero: the figure flashes white and fades over hitMarkLife (the HUD scales this by flashAlpha)
            return w;
        }
        // ---- the one rule for what a hit draws on a hero's figure (polish round 5) ----
        // A hit shows as a short rim glow behind the figure (FigureGlow with behind on) plus at most a FigureCoverMax colour
        // flash on the figure for under FigureFlashMaxLife. Nothing covers the whole figure: FigureGlow caps every glow drawn
        // over a figure at FigureCoverMax, the HUD's flash image reads FigureFlash, and the struck heroes in an impact frame
        // keep their own colours (HeroImpactFrame). Faces stay readable in every frame.
        /// <summary>Highest strength (alpha times brightness) of anything drawn over a hero's figure.</summary>
        public const float FigureCoverMax = 0.25f;
        /// <summary>Longest a hit's colour flash stays on a figure, seconds.</summary>
        public const float FigureFlashMaxLife = 0.095f;

        /// <summary>A hit's colour flash on the hero's figure: <paramref name="col"/> (hitFigureFlash by default; its alpha is
        /// the strength, capped at FigureCoverMax) for <paramref name="hold"/> seconds (hitFigureFlashLife by default, capped
        /// at FigureFlashMaxLife), fading as it runs out. The HUD draws it through <see cref="FigureFlash"/>.</summary>
        public void FlashHero(int s, float hold = -1, Color? col = null)
        {
            if (s < 0 || s >= 5 || cards == null) return;
            var tk = Tuning<HeroesFxTuning>.I; var c = cards[s];
            float len = Mathf.Clamp(hold > 0 ? hold : tk.hitFigureFlashLife, 1 / 60f, FigureFlashMaxLife);
            c.heroFlashLen = len; c.heroFlashT = Mathf.Max(c.heroFlashT, len); c.heroFlashCol = col ?? tk.hitFigureFlash;
        }
        /// <summary>The colour the HUD lays over hero <paramref name="s"/>'s figure this frame (additive, alpha at most
        /// FigureCoverMax): the hit flash, or the whole-card flash when cardFlashWhole is on.</summary>
        public Color FigureFlash(int s)
        {
            if (s < 0 || s >= 5 || Calm) return Color.clear;
            var c = cards[s]; float w = 0; Color col = c.heroFlashCol;
            if (c.heroFlashT > 0) w = Mathf.Clamp01(c.heroFlashT / Mathf.Max(0.01f, c.heroFlashLen));
            float whole = CardFlash(s);
            if (whole > w && c.heroFlashT <= 0) { w = whole; col = Tuning<HeroesFxTuning>.I.hitFigureFlash; }
            return new Color(col.r, col.g, col.b, Mathf.Min(FigureCoverMax, col.a) * Mathf.Clamp01(w));
        }
        /// <summary>True while any hero card still shows a hit (its hit time runs), with or without a boss beat (the Rush
        /// tick, a test's bare CardHit). The HUD keeps next-plan bubbles away meanwhile.</summary>
        public bool HitShowing { get { if (cards == null) return false; foreach (var c in cards) if (c.tintT > 0) return true; return false; } }
        /// <summary>0..1 red hurt tint.</summary>
        public float CardTint(int s) { var c = cards[s]; return c.tintT > 0 ? c.tintT / c.tintLen : 0; }
        /// <summary>
        /// Scale for a card this frame (1 = none): the bump when match orbs land (heroes.html fxC_pulse, 4, 6 or 8% over
        /// 0.22 s). HeroesGame does not read it yet; the card art would apply it as its local scale.
        /// </summary>
        public float CardScale(int s)
        {
            if (s < 0 || s >= 5 || Calm) return 1;
            var c = cards[s]; var tk = Tuning<HeroesFxTuning>.I;
            if (c.pulseAge < 0 || c.pulseAge > tk.pulseTime) return 1;
            return 1 + c.pulseAmp * Mathf.Sin(Mathf.PI * c.pulseAge / Mathf.Max(0.001f, tk.pulseTime));
        }

        /// <summary>
        /// A hit on a card: weight 0 light, 1 normal, 2 heavy (spec section 5). <paramref name="from"/> is where the hit
        /// came from (play px), so the card shoves away from it.
        /// </summary>
        public void CardHit(int s, int weight, Vector2 from) => CardHitBlocked(s, weight, from, false);

        /// <summary>
        /// <see cref="CardHit"/> with the shield known: when a shield took part of the hit the shove and tilt are halved
        /// (vfx-spec section 9, Absorb). Heavy hits also crack the card for 0.4 s.
        /// </summary>
        public void CardHitBlocked(int s, int weight, Vector2 from, bool shielded)
        {
            if (s < 0 || s >= 5) return;
            var tk = Tuning<HeroesFxTuning>.I;
            var c = cards[s]; var at = CardTop(s);
            var dir = (at - from); dir = dir.sqrMagnitude > 1 ? dir.normalized : Vector2.down;
            float px = weight == 0 ? tk.shovePx.x : weight == 1 ? tk.shovePx.y : tk.shovePx.z;
            float half = shielded ? tk.shieldShove : 1f;
            c.shove = dir * px * half; c.shoveT = tk.shoveTime; c.shoveAge = 0;
            c.tilt = weight >= 2 ? (dir.x >= 0 ? -tk.tiltDeg : tk.tiltDeg) * half : 0;
            c.flashT = c.flashHold = weight == 0 ? 0 : weight == 1 ? tk.flashTime.x : tk.flashTime.y; c.flashAge = 0;
            c.tintLen = c.tintT = weight == 0 ? tk.tintTime.x : weight == 1 ? tk.tintTime.y : tk.tintTime.z;
            // the zigzag cracks were made for the card box; on a bare figure they cross the art, so only with hitMarkBox
            if (weight >= 2 && tk.hitMarkBox) Crack(s);
            if (weight > 0 && !tk.cardFlashWhole)
            {
                if (tk.hitMarkBox) HitMark(s, tk);
                else
                {
                    // a faint colour flash on the figure (FlashHero, capped), then a red rim behind its silhouette fades over the
                    // hit's tint time (a cover over the figure turned the art solid salmon, a white flash turned it white)
                    FlashHero(s);
                    float tl = Mathf.Max(0.05f, c.tintLen + tk.hitMarkLife);
                    var red = tk.hitTintColour;
                    FigureGlow(s, red, tl, p => 1 - Ease.InQuad(p), 1.03f, true, true, 1.2f, 0, true);   // a thin rim: at 1.05 it read as a paper cut-out behind the hero
                }
            }
            if (weight > 0)
            {
                var acc = Boss != null && Boss.View != null ? Boss.View.pal.accent : Color.white;
                // small, slow and narrow, so the shards stay inside the struck card instead of spraying over its neighbours
                var b = Fx.Shards(acc, Color.Lerp(acc, Color.white, tk.shardWhite)).Count(weight == 1 ? tk.shards.x : tk.shards.y);
                b.angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg; b.arc = tk.shardArc;
                b.speedMin = tk.shardSpeed.x; b.speedMax = tk.shardSpeed.y; b.lifeMin = tk.shardLife.x; b.lifeMax = tk.shardLife.y;
                b.sizeMin = tk.shardSize.x; b.sizeMax = tk.shardSize.y; b.gravity = tk.shardGravity;
                Fx.Emit(FxLayer.Impact, at, b);
                // above the card, not on it: a heavy glow at f04 is 0.9 x 300 = 270 px wide, so from 110 px over CardTop
                // its edge stops short of the name line (play y 525, 125 px away), and name and hp stay readable
                // behind the hero figures (Back layer), by the round 5 rule, so it never washes the face
                Fx.Glow(FxLayer.Back, at + new Vector2(0, tk.hitGlowLift), Color.Lerp(acc, Color.white, tk.hitGlowWhite), weight == 1 ? tk.hitGlowSize.x : tk.hitGlowSize.y, tk.hitGlowLife, tk.hitGlowBright);
            }
        }

        /// <summary>Half the size of card <paramref name="s"/> in play px (from the HUD card when there is one).</summary>
        Vector2 CardHalf(int s)
        {
            var r = game != null ? CardRect(s) : null;
            return r != null && r.rect.width > 1 ? r.rect.size * 0.5f : FightLayout.BodySize * 0.5f;
        }

        /// <summary>The hero's figure image on the stage (HeroStage builds Hero&lt;i&gt;/Clip/Pose/Figure), or null when there is none.</summary>
        public Image HeroFigure(int slot)
        {
            if (game == null || slot < 0 || slot >= 5) return null;
            RectTransform r = null;
            try { r = CardRect(slot); } catch { return null; }
            var t = r != null ? r.Find("Clip/Pose/Figure") : null;
            var img = t != null ? t.GetComponent<Image>() : null;
            return img != null && img.sprite != null ? img : null;
        }

        /// <summary>
        /// Moves a stage effect (a sprite or a group, positions in play px) behind the hero figures: in front of the boss
        /// scene, behind every figure and the ledge. For the wide effects of a row attack (a wall of fire, the light a sweep
        /// drags), which wash the heroes out when laid over them at full strength; what stays in front of the figures is
        /// capped at <see cref="FigureCoverMax"/>, as FigureGlow is. FxLayer.Back does not do this: it lies under the whole
        /// play canvas, so the boss backdrop hides it. Without a hero stage the item stays where it is.
        /// </summary>
        public FxItem BehindFigures(FxItem it)
        {
            var layer = game != null ? game.HeroBackLayer : null;
            if (it != null && it.rt != null && layer != null) it.rt.SetParent(layer, false);
            return it;
        }

        /// <summary>
        /// A flat-colour copy of hero <paramref name="slot"/>'s figure (its silhouette) in <paramref name="col"/>, alpha
        /// col.a times <paramref name="alpha"/>(progress). It lives in the hero's pose, so it breathes, leans, shoves and
        /// kneels with the figure: <paramref name="behind"/> puts it behind the figure (a rim when
        /// <paramref name="scale"/> is above 1, pivot at the feet), otherwise over it (a tint). Without a figure it falls
        /// back to a soft glow on the hero's body. Owned by the stage, so a cutscene or new fight clears it.
        /// </summary>
        public FxItem FigureGlow(int slot, Color col, float life, System.Func<float, float> alpha, float scale = 1f, bool behind = false, bool additive = false, float intensity = 1f, float delay = 0, bool real = true)
        {
            if (S == null || slot < 0 || slot >= 5) return null;
            var fig = HeroFigure(slot);
            if (fig == null)
                return S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), Card(slot), FightLayout.BodySize * 1.3f, Fx.Hdr(col, 0), FxMat.Add(1.5f), life,
                    (it, p) => it.img.color = Fx.Hdr(col, col.a * Mathf.Clamp01(alpha(p))), delay, real);
            var item = S.Sprite(FxLayer.Impact, fig.sprite, Vector2.zero, Vector2.zero, Fx.Hdr(col, 0), FxMat.Silhouette(intensity, additive), life, null, delay, real);
            var rt = item.rt; var fr = fig.rectTransform;
            rt.SetParent(fr.parent, false);
            int idx = fr.GetSiblingIndex(); rt.SetSiblingIndex(behind ? idx : idx + 1);
            void Follow(FxItem it, float p)
            {
                if (fig == null) { it.img.color = Fx.Hdr(col, 0); return; }
                rt.anchorMin = fr.anchorMin; rt.anchorMax = fr.anchorMax; rt.pivot = fr.pivot; rt.sizeDelta = fr.sizeDelta;
                rt.anchoredPosition = fr.anchoredPosition; rt.localRotation = fr.localRotation;
                rt.localScale = new Vector3(fr.localScale.x * scale, fr.localScale.y * scale, 1);
                it.img.sprite = fig.sprite;
                float a = col.a * Mathf.Clamp01(alpha(p));
                // over the figure, never a cover: the round 5 rule caps alpha times brightness at FigureCoverMax
                if (!behind) a = Mathf.Min(a, FigureCoverMax / Mathf.Max(1f, intensity));
                it.img.color = Fx.Hdr(col, a);
            }
            item.tick = Follow;
            Follow(item, 0);
            return item;
        }

        /// <summary>
        /// A status word (SILENCED) on a small dark plate on hero <paramref name="s"/>'s name strip, edged in
        /// <paramref name="col"/>: it pops in, holds and fades over <paramref name="life"/>. It sat on the figure before, and
        /// across the face (polish judge 3); the padlock and the "Silenced, N moves" bubble say it on the figure.
        /// </summary>
        public void StatusPlate(int s, string word, Color col, float life = 1.2f, float delay = 0)
        {
            if (S == null || Numbers == null || s < 0 || s >= 5) return;
            var tk = Tuning<HeroesFxTuning>.I;
            var at = new Vector2(FightLayout.Col(s), Tuning<HeroStageTuning>.I.nameRow.x) + tk.statusPlateOffset;
            float e = Mathf.Max(0, tk.statusPlateEdge), fadeIn = 0.08f, fadeOut = Mathf.Min(0.25f, life * 0.3f);
            float Fade(float age) => Mathf.Clamp01(age / fadeIn) * (1 - Mathf.Clamp01((age - (life - fadeOut)) / fadeOut));
            var sq = FxTex.Get(FxShape.Square); var pc = tk.statusPlateColour;
            S.Sprite(FxLayer.Numbers, sq, at, tk.statusPlateSize + Vector2.one * e * 2, Fx.Hdr(col, 0), FxMat.Alpha(), life,
                (it, p) => it.img.color = Fx.Hdr(col, 0.85f * Fade(it.age)), delay, true);
            S.Sprite(FxLayer.Numbers, sq, at, tk.statusPlateSize, Fx.Hdr(pc, 0), FxMat.Alpha(), life,
                (it, p) => it.img.color = Fx.Hdr(pc, pc.a * Fade(it.age)), delay, true);
            Numbers.Pop(word, at, col, tk.statusPlateFont, life, 0, 1.25f, FxLayer.Numbers, delay, tk.statusPlateOutline, 0.2f);
        }

        /// <summary>
        /// An impact frame for a hit on heroes: Fx.ImpactFrame's ink fill and strokes, then each struck figure in
        /// <paramref name="figs"/> copied over the frame in its own colours for as long as the frame shows. Fx.ImpactFrame
        /// drew them as pure white cut-outs, so the struck face was lost for those frames. When the frame falls back to a
        /// glow (reduced motion, the flash cap) no copy is drawn.
        /// </summary>
        public void HeroImpactFrame(Color fill, Vector2 at, Color stroke, RectTransform[] figs, int frames = 2, bool inverse = false, float fillAlpha = 0.75f)
        {
            if (S == null) return;
            var layer = S.Layer(FxLayer.Screen);
            int before = layer != null ? layer.childCount : 0;
            Fx.ImpactFrame(fill, at, stroke, null, frames, inverse, fillAlpha);
            if (figs == null || layer == null || layer.childCount <= before) return;
            float life = (frames + 0.5f) / 60f + (inverse ? 1 / 60f : 0);
            var g = S.Group(FxLayer.Screen, Vector2.zero, life, null, 0, true);
            g.rt.anchoredPosition = Vector2.zero; g.rt.pivot = Vector2.zero; g.rt.anchorMin = Vector2.zero; g.rt.anchorMax = Vector2.one; g.rt.offsetMin = g.rt.offsetMax = Vector2.zero;
            foreach (var f in figs)
            {
                var src = f != null ? f.GetComponent<Image>() : null;
                if (src == null || src.sprite == null) continue;
                var go = new GameObject("if_hero", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false);
                rt.pivot = f.pivot; rt.sizeDelta = f.rect.size; rt.position = f.position; rt.rotation = f.rotation;
                var ls = f.lossyScale; var ps = g.rt.lossyScale; rt.localScale = new Vector3(ls.x / ps.x, ls.y / ps.y, 1);
                var img = go.GetComponent<Image>(); img.sprite = src.sprite; img.type = src.type; img.preserveAspect = src.preserveAspect;
                img.color = new Color(1, 1, 1, 1); img.raycastTarget = false;
            }
        }

        static Image NewImage(Transform parent, string name, Sprite sp, Material mat)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.material = mat; img.raycastTarget = false; img.color = new Color(1, 1, 1, 0);
            return img;
        }

        /// <summary>
        /// A normal or heavy hit on a card: a white flash over the portrait rect only (flareOffset, flareSize; alpha
        /// hitFlashColour.a, 0.3) and a red border hitBorderWidth (6 px) just inside the card edge (alpha 0.9), both full for
        /// hitMarkHold of hitMarkLife (0.09 of 0.15 s) and then faded. The name, hp and charge text above the portrait stay
        /// clear. Rides the card's shove and tilt. Reduced motion keeps the border and drops the flash.
        /// </summary>
        void HitMark(int s, HeroesFxTuning tk)
        {
            if (S == null) return;
            var half = CardHalf(s); var home = Card(s); float w = tk.hitBorderWidth, hold = Mathf.Clamp(tk.hitMarkHold, 0, 0.99f);
            var g = S.Group(FxLayer.Impact, home, tk.hitMarkLife, null, 0, true);
            Image flash = null;
            if (!Calm)
            {
                flash = NewImage(g.rt, "hit_flash", null, FxMat.Alpha());
                flash.rectTransform.anchoredPosition = tk.flareOffset; flash.rectTransform.sizeDelta = tk.flareSize;
            }
            var bars = new Image[4];
            for (int i = 0; i < 4; i++) bars[i] = NewImage(g.rt, "hit_edge", null, FxMat.Alpha());
            // inside the card: top and bottom span the full width, the sides fill between them
            bars[0].rectTransform.anchoredPosition = new Vector2(0, half.y - w * 0.5f); bars[0].rectTransform.sizeDelta = new Vector2(half.x * 2, w);
            bars[1].rectTransform.anchoredPosition = new Vector2(0, -half.y + w * 0.5f); bars[1].rectTransform.sizeDelta = new Vector2(half.x * 2, w);
            bars[2].rectTransform.anchoredPosition = new Vector2(-half.x + w * 0.5f, 0); bars[2].rectTransform.sizeDelta = new Vector2(w, half.y * 2 - w * 2);
            bars[3].rectTransform.anchoredPosition = new Vector2(half.x - w * 0.5f, 0); bars[3].rectTransform.sizeDelta = new Vector2(w, half.y * 2 - w * 2);
            g.tick = (it, p) =>
            {
                it.rt.anchoredPosition = home + CardOffset(s);
                it.rt.localRotation = Quaternion.Euler(0, 0, CardTilt(s));
                float k = p <= hold ? 1 : 1 - (p - hold) / (1 - hold);
                if (flash != null) flash.color = Fx.Hdr(tk.hitFlashColour, tk.hitFlashColour.a * k);
                foreach (var b in bars) b.color = Fx.Hdr(tk.hitBorderColour, tk.hitBorderColour.a * k);
            };
        }

        /// <summary>
        /// A ring with a line of fixed width (canvas px) whatever its radius, built from short straight pieces, since the kit
        /// ring's line grows with its size. Radius r0 to r1 (OutCubic), alpha 1 to 0 (InQuad), alpha blended in col.
        /// </summary>
        /// <summary>The ring where a match bolt lands on the boss: the painted fx-ring (grey, additive, tinted the element colour)
        /// growing from 2 x boltRingFrom to 2 x boltRingTo and fading, or the thin line ring without the painting.</summary>
        void BoltRing(Vector2 to, Color core, HeroesFxTuning tk)
        {
            var ring = FxArt.Get("fx-ring");
            if (ring == null) { LineRing(FxLayer.Impact, to, core, tk.boltRingFrom, tk.boltRingTo, tk.boltRingLife, tk.boltRingWidth, tk.boltRingBright); return; }
            float d0 = 2 * tk.boltRingFrom, d1 = 2 * tk.boltRingTo;
            S.Sprite(FxLayer.Impact, ring, to, Vector2.one * d0, Fx.Hdr(core, 0), FxMat.Add(tk.boltRingBright), tk.boltRingLife, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * Mathf.Lerp(d0, d1, Ease.OutCubic(p));
                it.img.color = Fx.Hdr(core, 1 - Ease.InQuad(p));
            }, 0, true);   // real time, as the line ring
        }

        FxItem LineRing(FxLayer layer, Vector2 at, Color col, float r0, float r1, float life, float width, float bright, int pieces = 48)
        {
            if (S == null) return null;
            var g = S.Group(layer, at, life, null, 0, true);
            var segs = new Image[Mathf.Max(8, pieces)];
            for (int i = 0; i < segs.Length; i++)
            {
                segs[i] = NewImage(g.rt, "line_ring", null, FxMat.Alpha(bright));
                segs[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i * 360f / segs.Length + 90f);
            }
            g.tick = (it, p) =>
            {
                float r = Mathf.Lerp(r0, r1, Ease.OutCubic(p)), len = 2 * Mathf.PI * r / segs.Length + 1.5f;
                var c = Fx.Hdr(col, 1 - Ease.InQuad(p));
                for (int i = 0; i < segs.Length; i++)
                {
                    float a = i * 2 * Mathf.PI / segs.Length;
                    segs[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    segs[i].rectTransform.sizeDelta = new Vector2(len, width);
                    segs[i].color = c;
                }
            };
            return g;
        }

        /// <summary>
        /// Heavy hit (heroes.html fxB_crack): two dark zigzag cracks with a thin light edge run down the card in 0.08 s
        /// and fade over 0.4 s. They start under the hp bar (crackTopInset below the card top), so the name and hp stay
        /// readable, and ride the card's shove, so they stay on it.
        /// </summary>
        void Crack(int s)
        {
            if (S == null) return;
            var tk = Tuning<HeroesFxTuning>.I;
            var half = CardHalf(s); var home = Card(s);
            // the crack box: the card from crackTopInset under its top edge down to its bottom edge (card-centre px)
            float yTop = half.y - Mathf.Clamp(tk.crackTopInset, 0, half.y * 2 - 20), yBot = -half.y;
            Vector2 lo = new Vector2(-half.x, yBot), hi = new Vector2(half.x, yTop);
            var g = S.Group(FxLayer.Impact, home, tk.crackLife, null, 0, true);
            var segs = new List<(RectTransform rt, Image img, Vector2 a, Vector2 b, bool edge)>();
            void Zig(int seed, Vector2 shift)
            {
                // seeded by slot, as the HTML, so a card always cracks the same way
                uint r = (uint)(seed * 9301 + 49297);
                float Rnd() { r = r * 1103515245u + 12345u; return (r & 0x7fffffff) / (float)0x7fffffff; }
                var pts = new List<Vector2>(); float px = 0.55f;
                pts.Add(new Vector2(px, 0));
                for (int i = 1; i <= 6; i++) { px = Mathf.Clamp(px + (Rnd() - 0.5f) * tk.crackWander, 0.1f, 0.9f); pts.Add(new Vector2(px, i / 6f)); }
                Vector2 P(Vector2 q) => new Vector2((q.x - 0.5f) * half.x * 2, Mathf.Lerp(yTop, yBot, q.y)) + shift;
                var lines = new List<(Vector2, Vector2)>();
                for (int i = 1; i < pts.Count; i++) lines.Add(Clip(P(pts[i - 1]), P(pts[i]), lo, hi));
                var bp = pts[3]; lines.Add(Clip(P(bp), P(bp + new Vector2(Rnd() < 0.5f ? -0.3f : 0.3f, 0.22f)), lo, hi));
                // the light edge first (wider, behind), then the dark core over it, so 1 px of edge shows each side
                foreach (bool edge in new[] { true, false })
                    foreach (var (a, b) in lines)
                    {
                        var go = new GameObject(edge ? "crack_edge" : "crack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                        var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0, 0.5f);
                        var img = go.GetComponent<Image>(); img.raycastTarget = false;
                        img.material = FxMat.Alpha();
                        segs.Add((rt, img, a, b, edge));
                    }
            }
            Zig(s + 5, Vector2.zero);
            Zig(s + 17, new Vector2(-half.x * 0.8f, -(yTop - yBot) * 0.25f));
            g.tick = (it, p) =>
            {
                it.rt.anchoredPosition = home + CardOffset(s);
                it.rt.localRotation = Quaternion.Euler(0, 0, CardTilt(s));
                float grow = Mathf.Clamp01(it.age / Mathf.Max(0.001f, tk.crackGrow)), fade = 1 - p;
                for (int i = 0; i < segs.Count; i++)
                {
                    var q = segs[i];
                    // each Zig adds 7 edge lines then the same 7 core lines: 6 legs from the top, then a branch off
                    // the third joint; leg k grows once the crack has run k sixths of the way down
                    int leg = i % 7; float show = Mathf.Clamp01(grow * 6 - (leg < 6 ? leg : 3));
                    var d = q.b - q.a; float len = d.magnitude * show;
                    float rim = (tk.crackWidth.y - tk.crackWidth.x) * 0.5f;
                    q.rt.anchoredPosition = q.a - (q.edge && d.sqrMagnitude > 0.01f ? d.normalized * rim : Vector2.zero);
                    q.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    q.rt.sizeDelta = len < 0.5f ? Vector2.zero : new Vector2(len + (q.edge ? rim * 2 : 0), q.edge ? tk.crackWidth.y : tk.crackWidth.x);
                    q.img.color = q.edge ? Fx.Hdr(tk.crackColour, tk.crackColour.a * fade) : Fx.Hdr(tk.crackDark, tk.crackDark.a * fade);
                }
            };
        }

        /// <summary>Clips the segment a to b to the box lo..hi, as the HTML clips its cracks; an outside segment becomes zero length.</summary>
        static (Vector2, Vector2) Clip(Vector2 a, Vector2 b, Vector2 lo, Vector2 hi)
        {
            float t0 = 0, t1 = 1; var d = b - a;
            bool Edge(float p, float q)
            {
                if (Mathf.Abs(p) < 1e-5f) return q >= 0;
                float r = q / p;
                if (p < 0) { if (r > t1) return false; if (r > t0) t0 = r; }
                else { if (r < t0) return false; if (r < t1) t1 = r; }
                return true;
            }
            if (Edge(-d.x, a.x - lo.x) && Edge(d.x, hi.x - a.x) && Edge(-d.y, a.y - lo.y) && Edge(d.y, hi.y - a.y))
                return (a + d * t0, a + d * t1);
            return (a, a);
        }

        /// <summary>
        /// Match orbs landed on a card (heroes.html fxC_pulse): a glow where they land, the border lit, a scale bump
        /// (<see cref="CardScale"/>), an outline ring in the hero colour that grows off the card for 4 and up, and a
        /// hero tinted flare over the portrait only for 5 and up (the name and bars stay readable).
        /// </summary>
        void CardPulse(int s, int n, Color col)
        {
            if (s < 0 || s >= 5 || S == null) return;
            var tk = Tuning<HeroesFxTuning>.I; var c = cards[s];
            c.pulseAmp = n >= 5 ? tk.pulseScale.z : n == 4 ? tk.pulseScale.y : tk.pulseScale.x; c.pulseAge = 0;
            CardGlow(s, tk.pulseBorder);
            Fx.Glow(FxLayer.Impact, Card(s) + tk.orbCardOffset, col, n >= 5 ? tk.pulseGlowSize.z : n == 4 ? tk.pulseGlowSize.y : tk.pulseGlowSize.x, tk.pulseGlowLife, tk.pulseGlowBright);
            if (tk.landSparks > 0)
            {
                // a few small sparks that stay on this card: 30 px start radius + 120 px/s x 0.35 s = 72 px at most from
                // the portrait centre, inside the card's 96 px half width
                var sp = Fx.Sparks(Color.Lerp(col, Color.white, 0.3f), col).Count(tk.landSparks);
                sp.radius = tk.landSparkRadius; sp.speedMin = tk.landSparkSpeed.x; sp.speedMax = tk.landSparkSpeed.y;
                sp.lifeMin = tk.landSparkLife.x; sp.lifeMax = tk.landSparkLife.y; sp.sizeMin = sp.sizeMax = tk.landSparkSize;
                sp.gravity = 0; sp.drag = 0;
                Fx.Emit(FxLayer.Impact, Card(s) + tk.flareOffset, sp);
            }
            if (n >= 5) PortraitFlare(s, col, tk);
            else
            {
                // the figure answers its match: a quick light pulse over its own silhouette (no card rectangle)
                var pc = Color.Lerp(col, Color.white, tk.figurePulseLook.y); float pa = n >= 4 ? tk.figurePulse.y : tk.figurePulse.x;
                FigureGlow(s, pc, Mathf.Max(0.05f, tk.figurePulseLook.x), p => pa * Ease.Bump(p, 0.25f), 1f, false, true, tk.figurePulseLook.z);
            }
            if (n < 4) return;
            // a rim round the hero's figure in its colour that grows from 1.06 to 1.14 and fades (was a card rectangle)
            bool hasFig = HeroFigure(s) != null;
            var rim = FigureGlow(s, col, tk.pulseRingLife, p => 1 - Ease.InQuad(p), 1.06f, true, true, tk.pulseRingBright);
            if (rim != null && hasFig)
            {
                var follow = rim.tick;
                rim.tick = (it, p) =>
                {
                    follow?.Invoke(it, p);
                    float k = Mathf.Lerp(1.06f, 1.14f, Ease.OutCubic(p)) / 1.06f;
                    it.rt.localScale = new Vector3(it.rt.localScale.x * k, it.rt.localScale.y * k, 1);
                };
            }
        }

        /// <summary>
        /// The flare of a 5 and up match: a hero tinted light over the hero's own figure (its silhouette, added), alpha
        /// pulseFlareFrom fading to 0 over pulseFlareLife. It rides the figure's pose. It was a rectangle over the
        /// portrait rect, which read as a card box round the bare figure (polish judge 2).
        /// </summary>
        void PortraitFlare(int s, Color col, HeroesFxTuning tk)
        {
            var c = Color.Lerp(col, Color.white, tk.flareWhite); float a0 = tk.pulseFlareFrom;
            FigureGlow(s, c, tk.pulseFlareLife, p => a0 * (1 - Ease.OutQuad(p)), 1f, false, true, 1.2f);
        }

        /// <summary>
        /// A hero coloured orb from a to b (play px) over <paramref name="time"/> real seconds: a solid body in the hero
        /// colour with a white core <c>orbCoreShare</c> of its width, a soft halo, a trail of shrinking dots and a streak,
        /// all in the hero colour, so the player can see whose match fed whom. The body and trail are alpha blended so
        /// they keep their colour over white pop ghosts. <paramref name="bend"/> bows the path sideways (px at the
        /// middle). <paramref name="fade"/> scales each part's alpha by where it is (the bolt to the boss is fainter over
        /// the board). <paramref name="streakW"/> is the streak width (-1: half the orb size).
        /// </summary>
        /// <remarks>
        /// With <paramref name="head"/> (BoardLook.OrbHead: a match that feeds a live ramp ability) the flat body and its
        /// white core give way to that painted picture, drawn white at <paramref name="headScale"/> times the orb's size on
        /// its own blend, turned so its top trails the flight when <paramref name="headTrails"/> is set; the trail dots
        /// turn into soft glows.
        /// </remarks>
        FxItem HeroOrb(Vector2 a, Vector2 b, Color col, float time, float size, float bend, float delay, System.Func<Vector2, float> fade, System.Action arrive, float streakW = -1, Sprite head = null, bool headAdditive = false, bool headTrails = false, float headScale = 1.9f)
        {
            if (S == null) return null;
            var tk = Tuning<HeroesFxTuning>.I;
            var g = S.Group(FxLayer.Travel, a, time, null, delay, true);
            Image Part(string name, FxShape shape, Material mat)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = Vector2.zero;
                var img = go.GetComponent<Image>(); img.sprite = FxTex.Get(shape); img.material = mat; img.raycastTarget = false; img.color = Fx.Hdr(col, 0);
                return img;
            }
            // draw order: streak, trail, halo, body, core (later draws on top)
            var streak = Part("orb_streak", FxShape.Streak, FxMat.Alpha(tk.orbBodyBright));
            var trail = new Image[Mathf.Max(0, tk.orbGemTrail)];
            for (int i = 0; i < trail.Length; i++) trail[i] = Part("orb_trail", head != null ? FxShape.Glow : FxShape.Dot, FxMat.Alpha(tk.orbBodyBright));
            var halo = Part("orb_halo", FxShape.Glow, FxMat.Add(tk.orbHaloBright));
            var body = Part("orb_body", FxShape.Dot, FxMat.Alpha(tk.orbBodyBright));
            var core = Part("orb_core", FxShape.Dot, FxMat.Add(tk.orbCoreBright));
            if (head != null) { body.sprite = head; body.material = headAdditive ? FxMat.Add(1.2f) : FxMat.Alpha(1f); }
            float sw = streakW > 0 ? streakW : size * 0.5f;
            var d = b - a; var side = d.sqrMagnitude > 1 ? new Vector2(-d.y, d.x).normalized : Vector2.zero;
            // same ease as the kit bolt: slow start, fast arrival
            Vector2 Pos(float t) { float e = Ease.InQuad(t) * 0.6f + t * 0.4f; return d * e + side * (bend * 4 * e * (1 - e)); }
            float A(Vector2 rel) => fade != null ? Mathf.Clamp01(fade(a + rel)) : 1f;
            void Put(Image img, Vector2 at, float sz, Color c, float al) { img.rectTransform.anchoredPosition = at; img.rectTransform.sizeDelta = Vector2.one * sz; img.color = Fx.Hdr(c, al); }
            var hist = new List<Vector2>();
            g.tick = (it, p) =>
            {
                var at = Pos(p); hist.Insert(0, at); if (hist.Count > trail.Length + 1) hist.RemoveAt(hist.Count - 1);
                float ha = A(at);
                Put(body, at, head != null ? size * headScale : size, head != null ? Color.white : col, ha);
                Put(halo, at, size * tk.orbHaloScale, col, tk.orbHaloAlpha * ha);
                Put(core, at, size * tk.orbCoreShare, Color.white, head != null ? 0 : ha);
                if (head != null && headTrails && hist.Count > 1 && (at - hist[1]).sqrMagnitude > 0.25f)
                {
                    var hd = at - hist[1];
                    body.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(hd.y, hd.x) * Mathf.Rad2Deg + 90f);   // the picture's top trails
                }
                for (int i = 0; i < trail.Length; i++)
                {
                    if (i + 1 >= hist.Count) { trail[i].color = Fx.Hdr(col, 0); continue; }
                    var q = hist[i + 1]; float k = 1 - (i + 1f) / (trail.Length + 1);
                    Put(trail[i], q, size * (0.3f + 0.5f * k), col, 0.7f * k * k * A(q));
                }
                var tail = hist[Mathf.Min(hist.Count - 1, 5)];
                var dir = at - tail; float len = dir.magnitude;
                if (len > 1f)
                {
                    var mid = (at + tail) * 0.5f; var srt = streak.rectTransform;
                    srt.anchoredPosition = mid;
                    srt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 180f);   // the streak root (fat end) leads
                    srt.sizeDelta = new Vector2(len + size * 0.4f, sw);
                    streak.color = Fx.Hdr(col, tk.orbStreakAlpha * A(mid));
                }
                else streak.color = Fx.Hdr(col, 0);
            };
            g.done = _ => arrive?.Invoke();
            return g;
        }

        /// <summary>
        /// How far a point is inside the board band (boardBottomY to boardTopY, play px): 0 outside, 1 more than
        /// boardFadeEdge px in, so the bolt's trail fades in and out of the board without a pop.
        /// </summary>
        static float BoardIn(Vector2 p)
        {
            var tk = Tuning<HeroesFxTuning>.I;
            float inside = Mathf.Min(p.y - tk.boardBottomY, tk.boardTopY - p.y);
            if (inside <= 0) return 0;
            return Mathf.Clamp01(inside / Mathf.Max(1, tk.boardFadeEdge));
        }

        /// <summary>
        /// The card-to-boss bolt of a match hit: a boltHead (60 px) orb in the hero's Core colour with a white core and a
        /// boltHalo (120 px) additive halo at alpha 0.5, dragging a ribbon of boltTrailSegs straight pieces through its
        /// last positions, boltWidth (28 px) at the head narrowing to 55% at the tail, alpha boltTrailAlpha (0.8) above
        /// and below the board and boltBoardAlpha (0.5) over it. The ribbon fades toward its tail. Real time.
        /// </summary>
        FxItem HeroBolt(Vector2 a, Vector2 b, Color col, float time, float bend, float delay, System.Action arrive)
        {
            if (S == null) return null;
            var tk = Tuning<HeroesFxTuning>.I;
            var g = S.Group(FxLayer.Travel, a, time, null, delay, true);
            // draw order: ribbon, halo, body, core (later draws on top)
            var segs = new Image[Mathf.Max(1, tk.boltTrailSegs)];
            for (int i = 0; i < segs.Length; i++) segs[i] = NewImage(g.rt, "bolt_trail", null, FxMat.Alpha(tk.orbBodyBright));
            var halo = NewImage(g.rt, "bolt_halo", FxTex.Get(FxShape.Glow), FxMat.Add(tk.orbHaloBright));
            var body = NewImage(g.rt, "bolt_body", FxTex.Get(FxShape.Dot), FxMat.Alpha(tk.orbBodyBright));
            var core = NewImage(g.rt, "bolt_core", FxTex.Get(FxShape.Dot), FxMat.Add(tk.orbCoreBright));
            var d = b - a; var side = d.sqrMagnitude > 1 ? new Vector2(-d.y, d.x).normalized : Vector2.zero;
            Vector2 Pos(float t) { float e = Ease.InQuad(t) * 0.6f + t * 0.4f; return d * e + side * (bend * 4 * e * (1 - e)); }
            void Put(Image img, Vector2 at, float sz, Color c, float al) { img.rectTransform.anchoredPosition = at; img.rectTransform.sizeDelta = Vector2.one * sz; img.color = Fx.Hdr(c, al); }
            var hist = new List<Vector2>();
            g.tick = (it, p) =>
            {
                var at = Pos(p); hist.Insert(0, at); if (hist.Count > segs.Length + 1) hist.RemoveAt(hist.Count - 1);
                Put(halo, at, tk.boltHalo, col, tk.boltHaloAlpha);
                Put(body, at, tk.boltHead, col, 1);
                Put(core, at, tk.boltHead * tk.orbCoreShare, Color.white, 1);
                for (int i = 0; i < segs.Length; i++)
                {
                    var img = segs[i];
                    if (i + 1 >= hist.Count) { img.color = Fx.Hdr(col, 0); continue; }
                    var p0 = hist[i]; var p1 = hist[i + 1]; var dd = p0 - p1; float len = dd.magnitude;
                    if (len < 0.5f) { img.color = Fx.Hdr(col, 0); continue; }
                    float k = 1 - (float)i / segs.Length;   // 1 at the head, toward 0 at the tail
                    var mid = (p0 + p1) * 0.5f; var rt = img.rectTransform;
                    rt.anchoredPosition = mid;
                    rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg);
                    rt.sizeDelta = new Vector2(len + 1.5f, tk.boltWidth * (0.55f + 0.45f * k));
                    float al = Mathf.Lerp(tk.boltTrailAlpha, tk.boltBoardAlpha, BoardIn(a + mid)) * Mathf.Sqrt(k);
                    img.color = Fx.Hdr(col, al);
                }
            };
            g.done = _ => arrive?.Invoke();
            return g;
        }

        /// <summary>
        /// The gem-to-card leg of a match hit (heroes.html fxC_orbs): one orb per gem flies to the hero card; five or
        /// more gather into one orb first. The orbs are the hero's colour; a downed hero's are grey. Returns the real
        /// time they land.
        /// </summary>
        float MatchOrbs(MatchInfo m)
        {
            var tk = Tuning<HeroesFxTuning>.I;
            if (S == null || !tk.orbViaCard || m.pts == null || m.pts.Length == 0 || m.slot < 0 || m.slot >= 5) return -1;
            var col = m.alive ? HeroesPalette.Core(m.c) : tk.orbDeadColour;
            var to = Card(m.slot) + tk.orbCardOffset;
            float d0 = tk.orbDelay, fly = tk.orbToCard;
            if (m.n >= 5)
            {
                float g1 = fly * tk.orbMergeAt;
                foreach (var p in m.pts) HeroOrb(p, m.at, col, g1, tk.orbGemSize.y, 0, d0, null, null);
                HeroOrb(m.at, to, col, fly - g1, tk.orbMergeSize, 0, d0 + g1, null, null);
            }
            else
            {
                float size = m.n >= 4 ? tk.orbGemSize.y : tk.orbGemSize.x;
                // a match that feeds a live ramp ability sends painted orbs (a water drop, a coal) in place of the flat dots
                float headScale = Tuning<BoardLookTuning>.I.dressOrbScale; int oi = 0;
                foreach (var p in m.pts)
                {
                    bool add = false, trails = false;
                    var head = m.alive ? BoardLook.OrbHead(G, m.c, oi++, out add, out trails) : null;
                    HeroOrb(p, to, col, fly, size, 0, d0, null, null, -1, head, add, trails, headScale);
                }
            }
            float land = d0 + fly; int slot = m.slot, n = m.n; bool alive = m.alive;
            S.After(land, () => { if (alive) CardPulse(slot, n, col); else Fx.Glow(FxLayer.Impact, to, col, tk.pulseGlowSize.x, tk.pulseGlowLife, tk.pulseGlowBright); }, true);
            S.After(land, () => HeroesAudio.Play(SoundId.OrbArrive, 1, alive ? 1 : 0.5f, HeroesAudio.PanFor(slot / 4f)), true);
            return Now + land;
        }

        /// <summary>Lights a card's border for a moment (ability ready, buffs landing).</summary>
        public void CardGlow(int s, float t = 0.5f) { if (s >= 0 && s < 5) cards[s].glowT = Mathf.Max(cards[s].glowT, t); }
        public float CardGlowAmt(int s) => Mathf.Clamp01(cards[s].glowT / Tuning<HeroesFxTuning>.I.borderGlowFull);

        // ------------------------------------------------------------------ setup

        public static HeroesFx Create(HeroesGame game, FxStage stage)
        {
            var go = new GameObject("HeroesFx");
            var d = go.AddComponent<HeroesFx>();
            d.game = game; d.S = stage; I = d;
            if (stage != null) stage.IsPaused = () => d.game != null && d.game.Paused;   // effects stop with the game
            HeroesAudio.IsPaused = () => d != null && d.game != null && d.game.Paused; HeroesAudio.PlayMusic(MusicId.Menu);   // fight sounds stop with the game; the app opens on the menus
            d.Numbers = new DamageNumbers(d);
            d.Board = new BoardFx(d);
            d.Cine = new CutsceneDirector(d);
            d.Boss = new BossStage(d);
            d.Rares = new RareKit(d);
            return d;
        }

        void OnDestroy() { if (I == this) I = null; }

        /// <summary>A new fight: drop every running effect and snap the displayed state to the game.</summary>
        public void ResetFight()
        {
            Cine.Abort();
            Cine.ResetHold();
            Board.Reset();
            Numbers.Reset();
            Boss.Reset();
            foreach (var c in cards) { c.shoveT = c.flashT = c.tintT = c.glowT = c.flareT = c.downK = c.heroFlashT = 0; c.shoveAge = c.flashAge = c.pulseAge = -1; }
            shown.Snap(G);
            matchesThisFrame.Clear();
            lossStarted = false; lossSeenAt = -1; attackKind = null;
            // an attack in flight when the fight restarts must not delay or stagger the new fight's first beat
            attackLand = -1; attackStagger = 0; attackSweep = false; attackTarget = -1; attackWeight = 1;
            if (S != null) S.ClearLoss();
            HeroesAudio.StopAll();   // the fight music starts with a real fight (FightHostAdapter.StartFight), not with the Lab's stand-in
        }

        // ------------------------------------------------------------------ holds

        public static float Now => FxClock.RealT;
        const float MaxHold = 3f;

        /// <summary>Keep the boss bar at its current shown value for <paramref name="sec"/> real seconds.</summary>
        public void HoldBoss(float sec) => shown.bossHold = Mathf.Max(shown.bossHold, Now + Mathf.Min(sec, MaxHold));
        public void HoldHero(int s, float sec) { if (s >= 0 && s < 5) shown.heroHold[s] = Mathf.Max(shown.heroHold[s], Now + Mathf.Min(sec, MaxHold)); }
        public void HoldTeam(float sec) { for (int s = 0; s < 5; s++) HoldHero(s, sec); }
        /// <summary>
        /// A very short display hold for a big moment (a 4 or 5 match): the effect clock freezes for <paramref name="sec"/>
        /// (at most 0.12 s) while the rules, the gems and the HUD run on. Never Time.timeScale. Off under Reduced motion
        /// and Fast effects, so play never waits on it.
        /// </summary>
        public void HoldFx(float sec)
        {
            if (S == null || sec <= 0 || Calm) return;
            bool fast = false; try { fast = HeroesGame.FastFx; } catch (System.Exception) { fast = false; }
            if (fast) return;
            FxClock.HitStop(Mathf.Min(sec, 0.12f));
        }
        /// <summary>Hide ice on cell j until <paramref name="sec"/> from now (its crystal lands then).</summary>
        public void HideIce(int j, float sec) { if (j >= 0 && j < 25) shown.iceReveal[j] = Now + Mathf.Min(sec, MaxHold); }
        public bool IceShown(int j) => G.ice[j] > 0 && Now >= shown.iceReveal[j];
        /// <summary>Hold a newly placed boss piece off the board until the placement beat lands.</summary>
        public void HidePiece(int j, float sec) { if (j >= 0 && j < 25) shown.pieceReveal[j] = Now + Mathf.Min(sec, MaxHold); }
        /// <summary>True when cell j has a piece and its placement beat has landed (the HUD draws pieces through this).</summary>
        public bool PieceShown(int j) => G.piece != null && j >= 0 && j < G.piece.Length && G.piece[j] != null && Now >= shown.pieceReveal[j];

        // ------------------------------------------------------------------ events

        /// <summary>A match played this frame, so the boss hit it causes can fly from it.</summary>
        public struct MatchInfo
        {
            public int c, n, slot; public Vector2 at;
            /// <summary>Gem centres (play px), whether the colour's hero stands, and when its orbs reach the card (real time, -1 none).</summary>
            public Vector2[] pts; public bool alive; public float cardAt;
        }
        readonly List<MatchInfo> matchesThisFrame = new List<MatchInfo>();
        /// <summary>When the current boss attack lands (real time) and the per-card stagger for sweeps.</summary>
        string attackKind; bool lossStarted; float lossSeenAt = -1;
        float attackLand = -1, attackStagger; bool attackSweep; int attackTarget = -1, attackWeight = 1;

        public void Play(GameEvent e)
        {
            try { PlayInner(e); }
            catch (System.Exception ex) { Debug.LogException(ex); }
        }

        void PlayInner(GameEvent e)
        {
            var tk = Tuning<HeroesFxTuning>.I;
            switch (e.T)
            {
                case "match":
                    {
                        var cells = e.Ints("cells"); int c = e.Int("c");
                        Vector2 at = Vector2.zero; if (cells != null && cells.Count > 0) { foreach (var j in cells) at += Cell(j); at /= cells.Count; }
                        var pts = new Vector2[cells != null ? cells.Count : 0]; for (int i = 0; i < pts.Length; i++) pts[i] = Cell(cells[i]);
                        var mi = new MatchInfo { c = c, n = Mathf.Max(e.Int("n"), pts.Length), slot = e.Int("slot"), at = at, pts = pts, alive = !e.Has("alive") || e.Bool("alive"), cardAt = -1 };
                        mi.cardAt = MatchOrbs(mi);   // the gem-to-card leg flies for every match, a downed hero's too (grey)
                        matchesThisFrame.Add(mi);
                        Board.Match(e);
                        HeroesAudio.Match(mi.n, Mathf.Max(1, e.Int("chain")), HeroesAudio.PanFor((at.x - 140) / 800f));
                        break;
                    }
                case "blast": Board.Blast(e); HeroesAudio.Play(e.Int("kind") == 4 ? SoundId.BoardClear : e.Int("kind") == 2 ? SoundId.Prism : SoundId.Blast, 1, 1, HeroesAudio.PanFor((Cell(Mathf.Clamp(e.Int("at"), 0, 24)).x - 140) / 800f)); break;
                case "spell": Board.Spell(e); break;
                case "fall": Board.Fall(e.Ints("fall")); break;
                case "born": Board.Born(e.Int("j"), e.Int("kind")); break;
                case "swap": Board.Swap(e.Int("a"), e.Int("b")); HeroesAudio.Play(SoundId.GemSwap); break;
                case "shuffle": Board.Shuffle(); HeroesAudio.Play(SoundId.BoardClear, 1, 0.7f); break;
                case "fusion": Board.Fusion(e.Int("a"), e.Int("b"), e.Str("what")); break;
                case "thaw": Board.Thaw(); break;
                case "chain":
                    {
                        // heroes.html fxC_chain: S1 for chain 2 and 3, S2 and H1 from 4; the counter bursts from 5 (DamageNumbers)
                        int n = e.Int("n");
                        Numbers.Chain(n);
                        if (n >= 2 && S != null) S.Shake(n >= tk.chainStopFrom ? tk.chainShake.y : tk.chainShake.x);
                        if (n >= tk.chainStopFrom && S != null) S.HitStop(1);
                        break;
                    }
                case "bosshit": BossHit(e); break;
                case "hurt": Hurt(e); break;
                case "guard": { int s = e.Int("slot"); CardGlow(s, tk.guardGlow); Fx.Ring(FxLayer.Impact, CardTop(s), HeroesPalette.Glow(3), tk.guardRingFrom, tk.guardRingTo, tk.guardRingLife, tk.guardRingBright); break; }
                case "cine": Rares.Cast(e.Int("slot")); Cine.Begin(e.Int("slot")); break;
                case "special": Cine.Special(e); break;
                case "ramp": Abilities.Ramps.Play(this, e); break;   // surge, stoke and swell after their cast
                case "teamup":
                    {
                        Cine.Teamup(e);
                        Fx.Flash(tk.teamupColour, tk.teamupFlash, tk.teamupFlashLife);
                        var slots = e.Ints("slots");
                        if (slots != null) foreach (var s in slots) if (s >= 0 && s < 5) Fx.Ring(FxLayer.Impact, Card(s), tk.teamupColour, tk.teamupRingFrom, tk.teamupRingTo, tk.teamupRingLife, tk.teamupRingBright);
                        break;
                    }
                case "bossatk":
                    {
                        string kind = e.Str("kind"); int target = e.Int("target"); bool sweep = e.Bool("sweep");
                        bool mega = kind == "mega";   // g.boss.Kind is already the next planned attack here
                        float land = Boss.Attack(kind, target, sweep, mega);
                        attackKind = kind; attackLand = Now + land; attackSweep = sweep || kind == "sweep" || kind == "drain"; attackStagger = kind == "sweep" ? tk.sweepStep : tk.sweepStagger; attackTarget = target;
                        attackWeight = mega || kind == "slash" ? 2 : 1;
                        HoldTeam(land + (attackSweep ? Mathf.Max(tk.holdAfter.x, 4 * attackStagger + 0.07f) : tk.holdAfter.y));   // the last bar waits for the last hero of the row
                        if (mega) S.After(land, () => HeroesAudio.Play(SoundId.MegaImpact), true);
                        break;
                    }
                case "frost":
                    {
                        var cells = e.Ints("cells"); if (cells == null) break;
                        if (e.Bool("chill"))
                        {
                            // Chill: a quiet move frosts one gem. No hit-stop (attackKind is still the last attack's), just the cell
                            foreach (var j in cells) { HideIce(j, tk.frostLead); Board.FrostCrystal(j, tk.frostLead, Boss.View != null ? Boss.View.pal : null); Board.Chill(j, 0); }
                            break;
                        }
                        float baseT = Mathf.Max(0, attackLand - Now) + tk.frostLead;
                        if (attackKind == "frost") S.After(Mathf.Max(0, attackLand - Now), () => S.HitStop(1), true);   // the cast lands as H1 (other kinds carry their own)
                        if (attackKind == "frost" && Boss != null) Boss.FrostCount(cells.Count, G != null && G.boss != null && G.boss.D != null ? G.boss.D.Thaw : 0);
                        for (int i = 0; i < cells.Count; i++) { float t = baseT + i * tk.frostStep; HideIce(cells[i], t); Board.FrostCrystal(cells[i], t, Boss.View != null ? Boss.View.pal : null); }
                        break;
                    }
                case "veil": VeilCast(e.Int("c"), e.Int("slot"), e.Int("swaps")); break;
                case "hush": Boss.Hush(e.Int("slot"), Mathf.Max(0, attackLand - Now)); break;
                case "drainall": Boss.DrainAll(Mathf.Max(0, attackLand - Now)); break;
                case "megabreak": Boss.MegaBreak(); break;
                case "megafizz": Boss.Fizz(); break;
                case "break": Boss.Break(e.Bool("mega")); break;
                case "ready": { int s = e.Int("slot"); HeroesAudio.Play(SoundId.AbilityReady, 1, 1, HeroesAudio.PanFor(s / 4f)); CardGlow(s, tk.readyGlow); Fx.Ring(FxLayer.BoardFx, Card(s), HeroesPalette.Glow(e.Int("c")), tk.readyRingFrom, tk.readyRingTo, tk.readyRingLife, tk.readyRingBright); Rares.Ready(s); ReadyBurst(s, e.Int("c")); break; }
                case "down":
                    {
                        int s = e.Int("slot"); float d = Mathf.Max(0, attackLand - Now) + tk.downDelay;
                        S.After(d, () =>
                        {
                            Fx.Emit(FxLayer.Impact, Card(s), Fx.Smoke(tk.downSmoke)); Fx.Ring(FxLayer.Impact, Card(s), tk.downRing, tk.downRingFrom, tk.downRingTo, tk.downRingLife, tk.downRingBright);
                            // heroes.html fxB_hit: a downed card is H4, S4 and a one-frame impact frame on that card
                            DownBeat(s);
                            HeroesAudio.Play(SoundId.HeroDown, 1, 1, HeroesAudio.PanFor(s / 4f));
                        }, true);
                        break;
                    }
                case "unhush":
                    {
                        int s = e.Int("slot"), c = e.Int("c");
                        Fx.Ring(FxLayer.Impact, Card(s), HeroesPalette.Glow(c), tk.unhushRingFrom, tk.unhushRingTo, tk.unhushRingLife, tk.unhushRingBright);
                        Fx.Emit(FxLayer.Impact, Card(s), Fx.Glints(HeroesPalette.Core(c), HeroesPalette.Glow(c)));
                        break;
                    }
                case "rushhit": RushHit(); break;
                case "unban":
                    {
                        var g = HeroesPalette.Glow(e.Int("c"));
                        Fx.Ring(FxLayer.BoardFx, tk.unbanAt, g, tk.unbanRingFrom, tk.unbanRingTo, tk.unbanRingLife, tk.unbanRingBright, true);
                        Fx.Glow(FxLayer.BoardFx, tk.unbanAt, g, tk.unbanGlowSize, tk.unbanGlowLife, tk.unbanGlowBright);
                        break;
                    }
                case "places":
                    {
                        foreach (var s in new[] { e.Int("a"), e.Int("b") }) if (s >= 0 && s < 5) Fx.Ring(FxLayer.Impact, Card(s), Color.white, tk.placesRingFrom, tk.placesRingTo, tk.placesRingLife, tk.placesRingBright);
                        break;
                    }
                case "revive":
                    {
                        int s = e.Int("slot"); var g = HeroesPalette.Glow(3);
                        HeroesAudio.Play(SoundId.Revive, 1, 1, HeroesAudio.PanFor(s / 4f));
                        Fx.Ring(FxLayer.Impact, Card(s), g, tk.reviveRingFrom, tk.reviveRingTo, tk.reviveRingLife, tk.reviveRingBright); Fx.Emit(FxLayer.Impact, Card(s), Fx.Embers(g, HeroesPalette.Core(3)).Count(tk.reviveEmbers));
                        break;
                    }
                case "piece":
                    {
                        // a placement arrives before its bossatk, whose beat lands 0.2 s later (BossStage.Attack "piece")
                        if (e.Str("op") == "place") { float beat = tk.placeBeat; HidePiece(e.Int("j"), beat); Board.PlaceFlight(e, beat); S.After(beat, () => Board.Piece(e), true); }
                        if (e.Str("op") == "place" && e.Str("by") == "root" && Numbers != null && Now - rootLineAt > 1f)
                        {
                            rootLineAt = Now; int col = e.Int("j") % 5;
                            string nm = G != null && col < G.team.Length ? FirstName(G.team[col].Name) : "a hero";
                            S.After(tk.placeBeat, () => Numbers.Stamp("Roots on " + nm + "'s column", tk.boardLineAt, tk.boardLineColour, tk.boardLineSize, tk.boardLineLife), true);
                        }
                        else Board.Piece(e);
                        break;
                    }
            }
        }

        float rootLineAt = -9;

        static string FirstName(string n) { if (string.IsNullOrEmpty(n)) return ""; int i = n.IndexOf(' '); return i > 0 ? n.Substring(0, i) : n; }

        /// <summary>
        /// The veil (Veil Tyrant): a painted veil ribbon falls from the Tyrant onto the hero with the fullest bar as the
        /// attack lands, a dusk glow in that hero's colour where it settles, and the line "No &lt;colour&gt; gems for N swaps".
        /// The board shows the veiled colour from g.ban (HUD).
        /// </summary>
        void VeilCast(int c, int slot, int swaps)
        {
            if (S == null) return;
            var tk = Tuning<HeroesFxTuning>.I;
            float land = Mathf.Max(0, attackLand - Now);
            var to = slot >= 0 && slot < 5 ? Card(slot) : new Vector2(540, FightLayout.BoardTop + 200);
            var from = BossCentre + new Vector2(0, -120);
            var col = HeroesPalette.Glow(c);
            var sp = FxArt.Get("veil-ribbon");
            float fall = Mathf.Max(0.25f, land), len = Mathf.Abs(from.y - to.y);
            var it = S.Sprite(FxLayer.Travel, sp != null ? sp : FxTex.Get(FxShape.Streak), from, new Vector2(sp != null ? 120 : 40, 10), sp != null ? new Color(1, 1, 1, 0) : Fx.Hdr(col, 0), sp != null ? FxMat.Alpha() : FxMat.Add(1.5f), fall + 0.5f, null, 0, true);
            it.rt.pivot = new Vector2(0.5f, 1f);
            if (sp == null) it.rt.localRotation = Quaternion.Euler(0, 0, 90);
            var c0 = it.img.color;
            it.tick = (q, p) =>
            {
                float t = q.age, down = Ease.OutCubic(Mathf.Clamp01(t / fall));
                float h = Mathf.Max(10, len * down);
                q.rt.anchoredPosition = new Vector2(Mathf.Lerp(from.x, to.x, down), from.y);
                if (sp != null) q.rt.sizeDelta = new Vector2(120, h); else q.rt.sizeDelta = new Vector2(h, 40);
                q.rt.localRotation = Quaternion.Euler(0, 0, (sp == null ? 90 : 0) + Mathf.Atan2(to.x - from.x, len) * Mathf.Rad2Deg * down);
                float a = Mathf.Clamp01(t / 0.1f) * (1 - Ease.InQuad(Mathf.Clamp01((t - fall) / 0.5f)));
                q.img.color = new Color(c0.r, c0.g, c0.b, sp != null ? a : a * 0.8f);
            };
            S.After(fall, () =>
            {
                Fx.Glow(FxLayer.Impact, to, col, 320, 0.5f, 1.4f);
                var smoke = FxArt.Has("dusk-smoke") ? Fx.Smoke(Color.white) : Fx.Smoke(new Color(0.4f, 0.25f, 0.55f, 0.6f));
                smoke.art = "dusk-smoke"; smoke.count = 5; smoke.sizeMin = 90; smoke.sizeMax = 150; smoke.radius = 50;
                Fx.Emit(FxLayer.Impact, to, smoke);
                if (Numbers != null)
                {
                    string name = c >= 0 && c < Data.Cols.Length ? Data.Cols[c].Name : "of that colour";
                    Numbers.Stamp("No " + name + " gems for " + swaps + (swaps == 1 ? " swap" : " swaps"), tk.boardLineAt, tk.boardLineColour, tk.boardLineSize, tk.boardLineLife);
                }
            }, true);
        }

        /// <summary>A hero card goes down (HTML fxB_hit): hit-stop H4, shake S4 and a one-frame impact frame on the card.</summary>
        void DownBeat(int s)
        {
            var v = Boss != null ? Boss.View : null;
            var tk = Tuning<HeroesFxTuning>.I;
            var fill = v != null ? v.pal.outline : tk.downFrame;
            var stroke = v != null ? v.pal.accent : Color.white;
            S.HitStop(tk.downStop); S.Shake(tk.downShake, Vector2.down);
            var fig = HeroFigure(s);
            HeroImpactFrame(fill, CardTop(s), stroke, fig != null ? new[] { fig.rectTransform } : null, 1, false, 0.95f);
            FlashHero(s);
        }

        /// <summary>The boss's Rush tick hit the whole team (HTML 'sweep' fx plus S3): a band sweeps across the cards.</summary>
        void RushHit()
        {
            var tk = Tuning<HeroesFxTuning>.I;
            var acc = Boss != null && Boss.View != null ? Boss.View.pal.accent : tk.rushColour;
            S.Shake(tk.rushShake, Vector2.right);
            HeroesAudio.BossHit(1);
            var y = Card(0).y + tk.rushLift;
            float fromX = tk.rushFromX, toX = tk.rushToX;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), new Vector2(fromX, y), tk.rushSize, acc, FxMat.Add(tk.rushBright), tk.rushLife, (it, p) =>
            {
                it.rt.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, Ease.OutQuad(p)), y);
                it.img.color = Fx.Hdr(acc, acc.a * (1 - Ease.InQuad(p)));
            }, 0, true);
        }

        void BossHit(GameEvent e)
        {
            double d = e.Num("d"); int c = e.Int("c"); bool big = e.Bool("big"); int slot = e.Int("slot");
            if (Cine.TakesHit(e)) return;    // the cutscene shows its own impact and number
            var tk = Tuning<HeroesFxTuning>.I;
            float el = ElementOf(c);   // read now: the boss may change before the bolt lands
            // a surge wave's own hit: its number and the boss reaction wait for the wave to reach the boss (Abilities/Surge)
            float wave = Abilities.Surge.TakeWave(e);
            if (wave > 0)
            {
                HoldBoss(wave);
                S.After(wave, () =>
                {
                    var at = BossCentre;
                    Numbers.BossHit(d, c, big, at, el);
                    if (Boss.View != null) Boss.View.Hit(d, big, c);
                }, true);
                Boss.OnHit(d);
                return;
            }
            // a match hit flies from its match to the boss as an orb, and the bar waits for it
            int mi = -1; for (int i = 0; i < matchesThisFrame.Count; i++) if (matchesThisFrame[i].c == c && matchesThisFrame[i].slot == slot) { mi = i; break; }
            if (mi >= 0)
            {
                var m = matchesThisFrame[mi]; matchesThisFrame.RemoveAt(mi);
                // heroes.html: the orbs reach the card first, then a bolt leaves the card for the boss
                bool viaCard = m.cardAt >= 0 && m.alive;
                float wait = viaCard ? Mathf.Max(0, m.cardAt - Now) : 0;
                float travel = viaCard ? tk.cardToBoss : tk.orbTravel;
                var from = viaCard ? Card(m.slot) + tk.orbCardOffset : m.at;
                HoldBoss(wait + travel);
                var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
                var to = BossCentre + new Vector2(Fx.Rand(tk.orbJitterX.x, tk.orbJitterX.y), Fx.Rand(tk.orbJitterY.x, tk.orbJitterY.y));
                // a bold bolt in the hero's colour, its trail fainter over the board so it does not hide the gems
                HeroBolt(from, to, core, travel, tk.orbArc * (from.x < 540 ? 1 : -1) * 0.5f, wait, () =>
                {
                    Numbers.BossHit(d, c, big, to, el);
                    if (Boss.View != null) Boss.View.Hit(d, big, c);
                    Fx.Glow(FxLayer.Impact, to, core, big ? tk.orbGlowBig : tk.orbGlowSmall, tk.orbGlowLife, tk.orbGlowBright);
                    BoltRing(to, core, tk);
                    Fx.Emit(FxLayer.Impact, to, Fx.Sparks(core, glow).Count(big ? tk.orbSparksBig : tk.orbSparksSmall));
                    if (big) { S.Shake(tk.bigShake, Vector2.up); S.HitStop(1); }
                });
            }
            else
            {
                var at = BossCentre + new Vector2(Fx.Rand(-tk.plainJitter, tk.plainJitter), 0);
                Numbers.BossHit(d, c, big, at, el);
                if (Boss.View != null) Boss.View.Hit(d, big, c);
            }
            Boss.OnHit(d);
        }

        /// <summary>
        /// The last charge segment fills (feel pass): once the charge sweep has run, a white glint runs along the hero's
        /// segment row, the row flares in the element colour with sparks, and the figure flashes in its colour. The ring,
        /// card glow and ready silhouette above are the rest of the ready beat.
        /// </summary>
        void ReadyBurst(int s, int c)
        {
            if (S == null || s < 0 || s >= 5) return;
            var tk = Tuning<HeroesFxTuning>.I; var hk = Tuning<HeroStageTuning>.I;
            var col = c >= 0 && c < 5 ? HeroesPalette.Glow(c) : Color.white;
            float wait = Calm ? 0 : Mathf.Max(0, hk.chargeSweep.x + hk.chargeSweep.y);
            float y = hk.segRow.x + hk.segRow.y * 0.5f, half = hk.hpBar.z * 0.5f, x0 = FightLayout.Col(s) - half, x1 = FightLayout.Col(s) + half;
            float run = Mathf.Max(0.05f, tk.readyGlintRun);
            S.After(wait, () =>
            {
                if (Cine.Active) return;   // a cast took the stage: the cutscene's own ready beat stands
                // the glint along the row, left to right
                var hot = Color.Lerp(col, Color.white, 0.6f);
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), new Vector2(x0, y), tk.readyGlintSize, Fx.Hdr(hot, 0), FxMat.Add(tk.readyGlintBright), run, (it, p) =>
                {
                    it.rt.anchoredPosition = new Vector2(Mathf.Lerp(x0, x1, Ease.InOutSine(p)), y);
                    it.img.color = Fx.Hdr(hot, Ease.Bump(p, 0.5f));
                }, 0, true);
                // the row flares and throws sparks as the glint reaches its end
                S.After(run * 0.8f, () =>
                {
                    if (Cine.Active) return;
                    Fx.Glow(FxLayer.Impact, new Vector2(FightLayout.Col(s), y), col, tk.readyRowGlow.x, tk.readyRowGlow.y, tk.readyRowGlow.z);
                    var b = Fx.Sparks(hot, col).Count(tk.readySparks); b.radius = half * 0.6f; b.gravity = 0; b.angle = 90; b.arc = 160;
                    b.speedMin = tk.readySparkSpeed.x; b.speedMax = tk.readySparkSpeed.y; b.lifeMin = 0.2f; b.lifeMax = 0.34f; b.sizeMin = 8; b.sizeMax = 16;
                    Fx.Emit(FxLayer.Impact, new Vector2(FightLayout.Col(s), y), b);
                    // a rim in the plain element colour behind the figure: a flash over it (even capped, and worse with a lerp
                    // toward white) turned pale Mirel white
                    FigureGlow(s, col, tk.readyFigureFlash.x, p => tk.readyFigureFlash.y * (1 - Ease.OutQuad(p)), 1.06f, true, true, 1.2f);
                }, true);
            }, true);
        }

        /// <summary>The element multiplier of colour c on the boss now (1.5 weak, 0.75 resisted), 1 with Elements off.</summary>
        float ElementOf(int c)
        {
            var g = G;
            if (g == null || g.lab == null || !g.lab.elements || g.boss == null || g.boss.D == null || c < 0 || c >= Data.ElBeats.Length) return 1f;
            return (float)Data.ElMul(c, g.boss.D.El);
        }

        void Hurt(GameEvent e)
        {
            int s = e.Int("slot"); double d = e.Num("d"), blocked = e.Num("blocked"); double lost = e.Num("lost");
            if (s < 0 || s >= 5) return;
            float delay = 0;
            if (attackLand > Now)
            {
                delay = attackLand - Now;
                if (attackSweep) delay += attackStagger * s;
                else if (s != attackTarget) delay += Tuning<HeroesFxTuning>.I.guardLag;   // guard: lands on the guard card a beat later
            }
            int w = attackWeight; var from = BossCentre;
            bool mega = attackKind == "mega" && attackLand > Now;
            HoldHero(s, delay);
            S.After(delay, () =>
            {
                // the rules already applied the hit, so a hero at 0 here was downed by it: DOWN replaces the number
                bool down = G != null && G.team != null && s < G.team.Length && G.team[s].Hp <= 0;
                CardHitBlocked(s, w, from, blocked > 0);
                Rares.Hurt(s, w);
                Numbers.HeroHitFull(s, d, blocked, lost, w, mega, down);
                if (!mega && delay > 0) HeroesAudio.BossHit(w, HeroesAudio.PanFor(s / 4f)); if (blocked > 0) HeroesAudio.Play(SoundId.ShieldBlock, 1, 1, HeroesAudio.PanFor(s / 4f)); if (d > 0) HeroesAudio.Play(SoundId.HeroHurt, 1, 1, HeroesAudio.PanFor(s / 4f));
            }, true);
        }

        // ------------------------------------------------------------------ frame

        /// <summary>
        /// Rules hold, as the HTML cutscene director's cdTick/cdHold (heroes.html, CUTSCENE DIRECTOR): HeroesGame calls
        /// HoldTick once per unpaused frame with real seconds, then asks HoldRules before every fixed 1/60 rules step.
        /// True skips the step (the frame's leftover time is dropped, like the HTML). Holding steps changes no rule and no
        /// random draw, so parity and seeds never see it. Full mode (fast effects off, the default): hold A 0.9 s before
        /// the cine runs and hold B 0.3 s after the hit; fast mode holds nothing.
        /// </summary>
        public void HoldTick(float dt) { try { Cine.HoldTick(dt); } catch (System.Exception ex) { Debug.LogException(ex); } }
        /// <summary>See HoldTick. True: do not step the rules this frame. The state machine is in CutsceneDirector.</summary>
        public bool HoldRules() { try { return Cine.HoldRules(); } catch (System.Exception ex) { Debug.LogException(ex); return false; } }

        /// <summary>
        /// A boss beat has not reached recovery (HTML fxBusy): its attack has not landed plus a short follow-through, or
        /// a boss swap is playing. A full-mode cutscene waits for this (at most 2.5 s) before its lead-in starts.
        /// </summary>
        public bool BeatBusy => Now < attackLand + Tuning<HeroesFxTuning>.I.beatFollow || (Boss != null && Boss.InTransition);

        /// <summary>Called by HeroesGame after the frame's events, before it redraws from state.</summary>
        public void LateTick(float dt)
        {
            float rdt = FxClock.RealDt;
            var tk = Tuning<HeroesFxTuning>.I;
            for (int s = 0; s < cards.Length; s++)
            {
                var c = cards[s];
                // out on real time, back on the effect clock (frozen in hit-stop and pause)
                if (c.shoveAge >= 0) { c.shoveAge += c.shoveAge < tk.shoveIn ? rdt : FxClock.Dt; if (c.shoveAge >= tk.shoveTime) c.shoveAge = -1; }
                if (c.flashAge >= 0) { c.flashAge += rdt; if (c.flashAge > c.flashHold + tk.flashFade + 0.05f) c.flashAge = -1; }
                if (c.pulseAge >= 0) { c.pulseAge += rdt; if (c.pulseAge > tk.pulseTime) c.pulseAge = -1; }
                if (c.flareT > 0) c.flareT = Mathf.Max(0, c.flareT - rdt);
                if (c.heroFlashT > 0) c.heroFlashT = Mathf.Max(0, c.heroFlashT - rdt);
                // a downed card leans and drops over 0.3 s and stands up the same way (heroes.html fxB_cardPose)
                bool downNow = shown.ready && game != null && G != null && G.team != null && s < G.team.Length && shown.hp[s] <= 0;
                c.downK = Mathf.MoveTowards(c.downK, downNow ? 1 : 0, rdt / Mathf.Max(0.01f, tk.downPoseTime));
                if (c.shoveT > 0) c.shoveT = Mathf.Max(0, c.shoveT - rdt);
                if (c.flashT > 0) c.flashT = Mathf.Max(0, c.flashT - rdt);
                if (c.tintT > 0) c.tintT = Mathf.Max(0, c.tintT - rdt);
                if (c.glowT > 0) c.glowT = Mathf.Max(0, c.glowT - rdt);
            }
            matchesThisFrame.Clear();
            Cine.Tick();
            Board.Tick(rdt);
            Boss.Tick(rdt);
            Rares.Tick(rdt);
            UpdateShown(rdt);
            Numbers.Tick(rdt);
        }

        /// <summary>HTML nextboss: a flash and a green ring on every card, held until the cutscene ended (it runs when the swap starts).</summary>
        void NextBossLook()
        {
            var tk = Tuning<HeroesFxTuning>.I;
            Fx.Flash(Color.white, tk.nextFlash, tk.nextFlashLife);
            for (int s = 0; s < 5; s++) Fx.Ring(FxLayer.Impact, Card(s), tk.nextRing, tk.nextRingFrom, tk.nextRingTo, tk.nextRingLife, tk.nextRingBright);
        }

        void UpdateShown(float rdt)
        {
            var g = G; float now = Now;
            var tk = Tuning<HeroesFxTuning>.I;
            // loss: after the killing beat reaches recovery the screen drains to grey (HTML fxDrawLoss); 2.5 s failsafe
            if (g.over && !g.won && !lossStarted)
            {
                if (lossSeenAt < 0) lossSeenAt = now;
                bool held = false; for (int s = 0; s < 5; s++) if (now < shown.heroHold[s]) held = true;
                if ((!BeatBusy && !Cine.Active && !held) || now - lossSeenAt > tk.lossFailsafe) { lossStarted = true; S.LossDrain(tk.lossDrain); HeroesAudio.Play(SoundId.Loss); HeroesAudio.PlayMusic(MusicId.Menu); }
            }
            // boss: hold, then follow; a new boss waits for the old one's death
            if (Boss.InTransition) { }
            else if (g.boss.D != shown.bossDef)
            {
                if (now >= shown.bossHold && !Cine.Active) { Boss.BeginTransition(); NextBossLook(); }
            }
            else if (now >= shown.bossHold)
            {
                shown.SetBoss(g.boss.Hp, g.boss.Max);
                if (g.over && g.won && !Boss.Dead && !Cine.Active) { Boss.Die(); S.After(HeroesAudio.WinAfterDeath, () => { HeroesAudio.Play(SoundId.Win); HeroesAudio.PlayMusic(MusicId.Menu); }, true); }
            }
            shown.DrainGhosts(rdt);
            for (int s = 0; s < 5 && s < g.team.Length; s++)
            {
                if (now < shown.heroHold[s]) continue;
                var h = g.team[s];
                double before = shown.hp[s];
                shown.SetHero(s, h.Hp, h.Max, h.Shield);
                if (h.Hp - before > 0.5 && before > 0 && shown.ready) { Numbers.Heal(s, h.Hp - before); HeroesAudio.Play(SoundId.Heal, 1, 1, HeroesAudio.PanFor(s / 4f)); }
            }
            shown.ready = true;
        }
    }

    /// <summary>
    /// What the bars show. Values follow the game except while held; drops leave a ghost segment that holds 0.3 s and
    /// drains over 0.25 s (spec section 5).
    /// </summary>
    public sealed class Shown
    {
        public BossDef bossDef; public int stage;
        public double bossHp, bossMax, bossGhost; float bossGhostHold;
        public readonly double[] hp = new double[5], max = new double[5], shield = new double[5], ghost = new double[5];
        readonly float[] ghostHold = new float[5];
        public float bossHold; public readonly float[] heroHold = new float[5];
        public readonly float[] iceReveal = new float[25], pieceReveal = new float[25];
        public bool ready;

        public void Snap(Game g)
        {
            bossDef = g.boss.D; stage = g.stage; bossHp = bossGhost = g.boss.Hp; bossMax = g.boss.Max; bossHold = 0;
            for (int s = 0; s < 5 && s < g.team.Length; s++) { hp[s] = ghost[s] = g.team[s].Hp; max[s] = g.team[s].Max; shield[s] = g.team[s].Shield; heroHold[s] = 0; }
            for (int j = 0; j < 25; j++) { iceReveal[j] = 0; pieceReveal[j] = 0; }
            bossGhostHold = 0; System.Array.Clear(ghostHold, 0, ghostHold.Length);
            ready = false;
        }

        /// <summary>The white lag bar closes the whole bar in this many seconds (heroes.html: the ghost drains over 250 ms).</summary>
        public const float GhostDrainTime = 0.25f;

        public void SetBoss(double v, double m)
        {
            if (v < bossHp) { bossGhost = System.Math.Max(bossGhost, bossHp); bossGhostHold = 0.3f; }
            bossHp = v; bossMax = m; if (bossGhost < v) bossGhost = v;
        }

        public void SetHero(int s, double v, double m, double sh)
        {
            if (v < hp[s]) { ghost[s] = System.Math.Max(ghost[s], hp[s]); ghostHold[s] = 0.3f; }
            hp[s] = v; max[s] = m; shield[s] = sh; if (ghost[s] < v) ghost[s] = v;
        }

        public void DrainGhosts(float dt)
        {
            if (bossGhostHold > 0) bossGhostHold -= dt; else bossGhost = System.Math.Max(bossHp, bossGhost - System.Math.Max(1, bossMax) * dt / GhostDrainTime);
            for (int s = 0; s < 5; s++)
            {
                if (ghostHold[s] > 0) ghostHold[s] -= dt;
                else ghost[s] = System.Math.Max(hp[s], ghost[s] - System.Math.Max(1, max[s]) * dt / GhostDrainTime);
            }
        }
    }
}
