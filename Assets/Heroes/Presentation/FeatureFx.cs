using System.Collections.Generic;
using Heroes.Presentation.Abilities;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The payoffs of the newer features: a hero back on its feet, abilities that go off together, a marked square or a root
    /// cleared off the board, and hero pieces that hit side by side. They play only sheets that every fight has loaded, so they
    /// cost no memory. Real time. Fast effects shorten them; Reduced motion drops what flies and keeps the lights where
    /// something happened. A missing sheet falls back to the rings and glows from before.
    /// </summary>
    static class FeatureFx
    {
        static FxStage S => FxStage.I;
        static bool Calm => ElementFx.Calm;
        static float Len(float t) => CutsceneDirector.FastMode ? t * 0.7f : t;

        static readonly Color Dawn = new Color(1f, 0.84f, 0.5f), Mark = new Color(1f, 0.6f, 0.2f), Violet = new Color(0.72f, 0.4f, 1f), Bark = new Color(1f, 0.62f, 0.86f);

        // ------------------------------------------------------------------ a hero is back up

        /// <summary>Light draws in round the fallen hero, snaps open behind it in its colour as it stands up, and ribbons rise past it.
        /// It used to be one ring and some sparks.</summary>
        public static void Revive(HeroesFx fx, int slot, int c)
        {
            if (S == null || slot < 0 || slot >= 5) return;
            var tk = Tuning<HeroesFxTuning>.I; var col = HeroesPalette.Glow(Mathf.Clamp(c, 0, 4)); var body = HeroesFx.Card(slot); var feet = HeroesFx.CardFeet(slot);
            float snap = Calm ? 0 : Len(0.3f);
            if (!Calm) fx.BehindFigures(Fx.Flip(FxLayer.Impact, "flip-gather", body, 330, snap * 24f / 19f, col, 0, 1.1f, 0, true));
            // wings of light open behind it (flip-rise), over a flash and its own element at its feet
            var wings = fx.BehindFigures(Fx.Flip(FxLayer.Impact, "flip-rise", body + new Vector2(0, 205), 760, Len(1.2f), Color.Lerp(col, Dawn, 0.4f), 0, 1.25f, snap * 0.6f, true));
            fx.BehindFigures(Fx.Flip(FxLayer.Impact, "flip-light-flash", body + new Vector2(0, 90), 640, Len(0.5f), Dawn, 0, 1.1f, snap, true));
            if (wings == null) Fx.Ring(FxLayer.Impact, body, Dawn, tk.reviveRingFrom, tk.reviveRingTo, tk.reviveRingLife, tk.reviveRingBright);
            ElementFx.Hit(c, feet + new Vector2(0, 40), 300, fx, snap);
            Column(fx, feet, col, snap);
            fx.FigureGlow(slot, Color.Lerp(col, Color.white, 0.6f), Len(0.7f), p => 0.75f * (1 - Ease.OutQuad(p)), 1f, false, true, 1.2f, snap);
            Fx.Flip(FxLayer.Impact, "flip-heal-rise", body + new Vector2(0, 30), 270, Len(0.95f), Dawn, 0, 1.2f, snap + 0.05f, true);
            S.After(snap, () =>
            {
                fx.CardGlow(slot, 0.8f);
                if (Calm) return;
                fx.Nudge(slot, Vector2.up * 16, 0.3f);
                Fx.Emit(FxLayer.Impact, feet, Fx.Embers(col, Dawn).Count(CutsceneDirector.FastMode ? 10 : 18));
            }, true);
        }

        // a soft shaft of light that opens behind the hero from its feet up, and thins out
        static void Column(HeroesFx fx, Vector2 feet, Color col, float delay)
        {
            const float High = 900, Wide = 380;
            var it0 = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), feet, new Vector2(Wide, High), Fx.Hdr(col, 0), FxMat.Add(1.1f), Len(0.75f), (it, p) =>
            {
                it.rt.sizeDelta = new Vector2(Wide * (Calm ? 0.8f : Mathf.Lerp(1.15f, 0.35f, Ease.OutQuad(p))), High * (Calm ? 1 : 0.35f + 0.65f * Ease.OutCubic(Mathf.Clamp01(p * 3))));
                it.img.color = Fx.Hdr(Color.Lerp(col, Dawn, 0.35f), 0.7f * Ease.Bump(p, 0.12f));
            }, delay, true);
            it0.rt.pivot = new Vector2(0.5f, 0.28f); fx.BehindFigures(it0);
        }

        // ------------------------------------------------------------------ team-up

        /// <summary>Where the number of the finisher's shared hit goes: under the caster's own.</summary>
        public static readonly Vector3 FinisherNumber = new Vector3(0, -150, 1.1f);
        static float bonusAt = -9; static int bonusN;
        /// <summary>Where the number of a team-up's extra hit goes: small, down the left of the boss, one under the other. z is its size.</summary>
        public static Vector3 BonusNumber()
        {
            bonusN = Mathf.Abs(HeroesFx.Now - bonusAt) < 0.1f ? bonusN + 1 : 0; bonusAt = HeroesFx.Now;
            return new Vector3(-280, -25 - 125 * bonusN, 0.55f);
        }
        /// <summary>Seconds from a team-up to the moment its lights meet in the boss. The stamp and the shared hit wait for it.</summary>
        public static float TeamFlight => Calm ? 0.05f : CutsceneDirector.FastMode ? 0.2f : 0.3f;
        static float teamLand = -1;
        /// <summary>Seconds until the lights of a team-up that is in the air meet, or 0.</summary>
        public static float TeamWait { get { float w = teamLand - HeroesFx.Now; return w > 0 && w < 0.5f ? w : 0; } }

        /// <summary>Every hero of the team-up throws its own element; they come in from both sides and meet in the boss, and each breaks
        /// there in its colour. A finisher ends in one big burst on top.</summary>
        public static void TeamUp(HeroesFx fx, IReadOnlyList<int> slots, bool finisher)
        {
            if (S == null || fx.G == null || slots == null) return;
            var team = new List<int>(); foreach (int s in slots) if (s >= 0 && s < 5 && s < fx.G.team.Length && !team.Contains(s)) team.Add(s);
            int n = team.Count; if (n == 0) return;
            float fly = TeamFlight; teamLand = HeroesFx.Now + fly; var boss = fx.BossCentre;
            for (int i = 0; i < n; i++)
            {
                int s = team[i], c = fx.G.team[s].C; var col = HeroesPalette.Glow(c); float a = (90 + 360f * i / n) * Mathf.Deg2Rad;
                var spot = boss + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * (n > 1 ? 105 : 0);
                fx.CardGlow(s, 0.6f); fx.FigureGlow(s, col, Len(0.45f), p => 0.7f * (1 - Ease.OutQuad(p)), 1f, false, true, 1.2f);
                if (!Calm)
                {
                    fx.Nudge(s, Vector2.up * 18, 0.25f);
                    fx.HeroShot(HeroesFx.Card(s), spot, c, col, true, fly, 190, 2, (s < 2 ? 1 : s > 2 ? -1 : i % 2 == 0 ? 0.5f : -0.5f) * 170, 0, null);
                }
                ElementFx.Hit(c, spot, 400, null, fly, i == n - 1, finisher ? 0.8f : 1);
            }
            S.After(fly, () =>
            {
                if (finisher)
                {
                    Fx.Flip(FxLayer.Impact, "flip-counter-break", boss, 900, Len(0.8f), new Color(1f, 0.8f, 0.4f, 0.6f), 0, 0.9f, 0, true);
                    S.HitStop(3); S.PostPulse(0.8f);
                }
                S.Shake(finisher ? 4 : 2, Vector2.up);
            }, true);
        }

        // ------------------------------------------------------------------ marked squares and roots

        /// <summary>Marked squares cleared: the frame, or the root round it, breaks off its square, and a light from each runs up to the
        /// boss, whose attack it was holding up. With the last one the boss breaks at once, so nothing flies then.</summary>
        public static void Unmark(HeroesFx fx, IReadOnlyList<int> cells, bool roots, bool last)
        {
            if (S == null || cells == null) return;
            var col = roots ? Violet : Mark; var boss = fx.BossCentre; float d = 0;
            foreach (int j in cells)
            {
                if (j < 0 || j >= FightLayout.Cells) continue; var at = HeroesFx.Cell(j);
                if (Fx.Flip(FxLayer.BoardFx, "flip-counter-break", at, 300, Len(0.55f), col, 0, 1.1f, d, true) == null) Fx.Glow(FxLayer.BoardFx, at, col, 200, 0.35f, 1.4f, d);
                if (!Calm)
                {
                    Pieces(at, roots, d);
                    if (!last) fx.HeroShot(at, boss + new Vector2(Fx.Rand(-50, 50), Fx.Rand(-60, 40)), roots ? 4 : 0, col, true, Len(0.38f), 90, 1, Fx.Rand(-140, 140), d + 0.08f, null);
                }
                if (!last) Fx.Glow(FxLayer.Impact, boss, col, 330, 0.3f, 1.2f, d + (Calm ? 0 : 0.08f + Len(0.38f)));
                d += 0.05f;
            }
            S.Shake(roots ? 2 : 1);
        }

        // the four sides of the frame fly off, turn and fall
        static void Pieces(Vector2 at, bool roots, float delay)
        {
            const float Half = 86; var vine = roots ? FxArt.Get("grove-vine", 0) : null;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90 * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); float turn0 = -i * 90, spin = Fx.Rand(90, 240) * (Fx.Rand(0, 1) < 0.5f ? -1 : 1), push = Fx.Rand(90, 170), up = Fx.Rand(60, 150);
                var tint = vine != null ? Bark : Mark; var size = vine != null ? new Vector2(180, 52) : new Vector2(150, 16);
                S.Sprite(FxLayer.BoardFx, vine != null ? vine : FxTex.Get(FxShape.Square), at + dir * Half, size, tint, FxMat.Alpha(vine != null ? 1f : 1.1f), Len(vine != null ? 0.6f : 0.45f), (it, p) =>
                {
                    float o = Ease.OutQuad(p);
                    it.rt.anchoredPosition = at + dir * (Half + push * o) + new Vector2(0, up * p - 380 * p * p);
                    it.rt.localRotation = Quaternion.Euler(0, 0, turn0 + spin * o);
                    it.rt.localScale = new Vector3(1 - 0.45f * p, 1, 1);
                    it.img.color = new Color(tint.r, tint.g, tint.b, 1 - Ease.InQuad(Mathf.Clamp01((p - 0.4f) / 0.6f)));
                }, delay, true);
            }
            if (!roots) return;
            var b = Fx.Shards(new Color(0.45f, 0.3f, 0.36f), new Color(0.3f, 0.2f, 0.28f)).Count(6); b.additive = false; b.intensity = 1; b.gravity = 1500; b.spin = 320; b.sizeMin = 22; b.sizeMax = 44; b.speedMin = 200; b.speedMax = 460; b.lifeMin = 0.35f; b.lifeMax = 0.6f;
            b.Art("colossus-debris", 1f); S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, b), true);
        }

        // ------------------------------------------------------------------ hero pieces side by side

        /// <summary>The charge a group gives: a painted bit in the hero's colour runs from its piece up to the hero, whose card lights as it lands.</summary>
        public static void Charge(HeroesFx fx, int cell, int slot, int c)
        {
            if (S == null || cell < 0 || cell >= FightLayout.Cells || slot < 0 || slot >= 5) return;
            var col = HeroesPalette.Glow(Mathf.Clamp(c, 0, 4)); float fly = Calm ? 0 : Len(0.42f);
            if (!Calm) for (int i = 0; i < 3; i++) BoardLook.Mote(S, FxLayer.Travel, HeroesFx.Cell(cell), HeroesFx.Card(slot) + new Vector2((i - 1) * 26, -70), c, col, fly, 62 - 10 * i, 0.1f + 0.07f * i);
            fx.FigureGlow(slot, col, Len(0.5f), p => 0.65f * Ease.Bump(p, 0.2f), 1f, false, true, 1.2f, fly + (Calm ? 0 : 0.1f));
            S.After(fly + 0.1f, () => { fx.CardGlow(slot, 0.5f); if (!Calm) fx.Nudge(slot, Vector2.up * 12, 0.22f); }, true);
        }

        /// <summary>The joint hit: once the lights of the pieces have met at <paramref name="mid"/>, each hero's colour flies from there to
        /// the boss, woven together, and lands as the link's own hit does.</summary>
        public static void Joint(HeroesFx fx, Vector2 mid, IReadOnlyList<int> slots, float met)
        {
            if (S == null || fx.G == null || slots == null || Calm) return;
            var tk = Tuning<HeroesFxTuning>.I; var to = fx.BossCentre; float fly = Mathf.Max(0.16f, tk.orbDelay + tk.orbToCard + tk.cardToBoss - met); int n = Mathf.Min(5, slots.Count);
            for (int i = 0; i < n; i++)
            {
                int s = slots[i]; if (s < 0 || s >= fx.G.team.Length) continue; int c = fx.G.team[s].C;
                fx.HeroShot(mid, to, c, HeroesPalette.Glow(c), true, fly, 120, 1, n < 2 ? 0 : Mathf.Lerp(-150, 150, i / (n - 1f)), met, null);
            }
            Fx.Flip(FxLayer.Impact, "flip-light-flash", to, 520, Len(0.5f), Dawn, 0, 1.1f, met + fly, true);
        }
    }
}
