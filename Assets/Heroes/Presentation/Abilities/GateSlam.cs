using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// gate (Thorne, Gate Slam). A short hush: he holds his fists over his head and light gathers in the column. Then they come
    /// down, and with them his painted forearm, big, onto the top of the column. The column splits like a gate, gem by gem from the top (<see cref="GateRift"/>), while
    /// the shock throws a slab of bark at the boss. A plate of bark flies up from each gem and they lock together in front of the
    /// hero above (<see cref="BarkPlates"/>, the "gate" shield). When the rules take the gems the gate falls shut under the new ones.
    /// Fast effects: the same, brisker. Reduced motion: no arm and nothing flies; the column lights up and fades, the plates fade in.
    /// </summary>
    public sealed class GateSlam : AbilityFx
    {
        public override string Kind => "gate";
        internal const string Split = "flip-gate-split", Arm = "thorne-arm";
        internal static readonly Color Sap = new Color(0.62f, 1f, 0.2f), Gold = new Color(1f, 0.82f, 0.4f);
        /// <summary>Story time his fists come down, his figure's and the big one: HeroesGame.PoseRelease holds his windup until then.</summary>
        internal const float Fall = 0.8f;
        const float Release = 0.62f, Hit = 0.9f;
        /// <summary>Width of the arm on screen, play pixels.</summary>
        const float ArmWide = 268;
        readonly Shield ward = new Shield();   // only its windup: the runes and the acorn
        static GateRift rift;

        static BandShotTuning.Shot Slab()
        {
            var t = Tuning<BandShotTuning>.I.moss;
            return new BandShotTuning.Shot { art = FxArt.Usable("bark-plate") ? "bark-plate" : "grove-ward-chip", width = 170, spin = 420, bow = 70, wake = 90, mark = t.mark, markTint = t.markTint, markWidth = t.markWidth };
        }

        public override void Begin(CineShot s) { rift?.End(); rift = null; ward.Begin(s); }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;
            if (s.At(Release, "release") && !s.Calm) Gather(s, Rules.GateColumn(s.G, s.slot));
            if (s.At(Fall, "fall")) { BandShot.Throw(s, Slab(), s.Launch, s.Boss, Fall, Hit); if (!s.Calm) Drop(s, Rules.GateColumn(s.G, s.slot)); }
            if (!s.Calm) s.S.vignetteHold = Mathf.Max(s.S.vignetteHold, 0.25f * Ease.OutCubic(s.Win(Release, Fall)));
        }

        /// <summary>Where the fist lands: the top edge of the board, over this column.</summary>
        static Vector2 Top(int col) => HeroesFx.Cell(col) + new Vector2(0, 96);

        /// <summary>The hush: light gathers in the column while his fists hang over his head.</summary>
        static void Gather(CineShot s, int col)
        {
            float time = s.Real(Release, Fall), gone = s.Real(Fall, Hit); var mid = new Vector2(FightLayout.Col(col), FightLayout.BoardMid.y);
            s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), mid, new Vector2(250, 1240), Color.clear, FxMat.Add(0.8f), time + gone, (it, p) =>
            {
                float q = Mathf.Clamp01(it.age / Mathf.Max(0.01f, time)); it.rt.localScale = new Vector3(Mathf.Lerp(1.25f, 0.5f, q), 1, 1); it.img.color = Fx.Hdr(Color.Lerp(Gold, Sap, 0.6f), 0.5f * q);
            }, 0, true).rt.SetAsFirstSibling();
        }

        /// <summary>The arm: out of the dark over the row and down with his own fists, a short rest in the gate, and gone.</summary>
        static void Drop(CineShot s, int col)
        {
            var art = FxArt.Pick(Arm); if (art == null) return;
            float drop = Mathf.Max(0.05f, s.Real(Fall, Hit)), rest = s.full ? 0.13f : 0.08f, away = s.full ? 0.2f : 0.14f, life = drop + rest + away;
            var top = Top(col); float tall = ArmWide * art.rect.height / art.rect.width, half = tall / 2; int lean = s.slot <= col ? -1 : 1;
            Vector2 up = top + new Vector2(60 * lean, 520 + half), down = top + new Vector2(0, half - 74);
            FxItem glow = null;
            var arm = s.S.Sprite(FxLayer.Impact, art, up, new Vector2(ArmWide, tall), Color.clear, FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age; Vector2 at; float turn, a = 1, sx = 1, sy = 1;
                if (t < drop) { float q = Ease.InQuad(t / drop); at = Vector2.Lerp(up, down, q); turn = 12 * lean * (1 - q); a = Mathf.Clamp01(t / drop * 2.5f); sy = 1 + 0.16f * q; sx = 1 - 0.06f * q; }
                else { float q = Mathf.Clamp01((t - drop) / rest), o = Mathf.Clamp01((t - drop - rest) / away); at = down + new Vector2(0, 14 * Mathf.Sin(q * 9) * (1 - q) + 120 * Ease.InQuad(o)); turn = 0; sy = Mathf.Lerp(0.9f, 1, q); sx = Mathf.Lerp(1.08f, 1, q); a = 1 - Ease.InQuad(o); }
                it.rt.anchoredPosition = at; it.rt.localRotation = Quaternion.Euler(0, 0, turn); it.rt.localScale = new Vector3(sx, sy, 1); it.img.color = new Color(1, 1, 1, a);
                if (glow != null && glow.Alive) glow.rt.anchoredPosition = at + new Vector2(0, 90);
            }, 0, true);
            glow = s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), up, new Vector2(ArmWide * 1.9f, tall * 1.6f), Color.clear, FxMat.Add(0.7f), life, (it, p) => it.img.color = Fx.Hdr(Sap, 0.5f * Ease.Win(it.age, 0, drop) * (1 - Ease.Win(it.age, drop, drop + rest))), 0, true);
            glow.rt.SetSiblingIndex(arm.rt.GetSiblingIndex());
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            BandShot.Mark(s, Slab(), HeroHits.Looks.thorne); AbilityNotes.Show(s, sp);
            bool real = sp != null && !s.preview && sp.Has("col"); int col = real ? sp.Int("col") : Rules.GateColumn(s.G, s.slot), to = real ? sp.Int("to") : col;
            IReadOnlyList<int> cells = real ? sp.Ints("cells") : null; if (cells == null) cells = new[] { col, col + 5, col + 10, col + 15, col + 20 };
            s.S.Shake(4, Vector2.down); s.S.HitStop(s.full ? 2 : 1); s.S.PostPulse(0.7f);
            rift = GateRift.Open(s, col, cells);
            if (!s.Calm)
            {
                var top = Top(col); var dust = new FxBurst { count = 12, lifeMin = 0.35f, lifeMax = 0.65f, speedMin = 160, speedMax = 560, sizeMin = 26, sizeMax = 64, angle = 90, arc = 170, radius = 60, gravity = 500, spin = 200, additive = false, real = true }.Cols(new Color(0.55f, 0.44f, 0.3f), new Color(0.3f, 0.24f, 0.17f)).Art("fx-dust", 1f);
                Fx.Emit(FxLayer.Impact, top, s.Ruled(dust)); Fx.Emit(FxLayer.Impact, top, BarkPlates.Chips(s.Fast ? 7 : 13, 620));
                Fx.Emit(FxLayer.Impact, s.Boss, BarkPlates.Chips(s.Fast ? 6 : 10, 560));
            }
            if (to >= 0 && cells.Count > 0) Plates(s, to, cells, rift.Step);
            if (s.preview) { var mine = rift; s.S.After(0.75f, () => mine.Shut(s.fx.Board), true); }
        }

        /// <summary>One plate from each gem as its boards part, up to the hero; the wall of plates stands from the third one on.</summary>
        static void Plates(CineShot s, int slot, IReadOnlyList<int> cells, float step)
        {
            float fly = s.full ? 0.32f : 0.24f, first = s.full ? 0.14f : 0.09f; var art = FxArt.Get("bark-plate", 0); var fx = s.fx;
            if (s.Calm || art == null) { BarkPlates.Expect(slot, 0.1f); fx.CardGlow(slot, 0.5f); return; }
            var goal = HeroesFx.CardFeet(slot) + new Vector2(0, 84); int n = cells.Count;
            BarkPlates.Expect(slot, first + step * Mathf.Min(2, n - 1) + fly);
            for (int i = 0; i < n; i++)
            {
                int me = i, side = i % 2 == 0 ? 1 : -1; var from = HeroesFx.Cell(cells[i]); float size = 124, wide = 96 + 16 * i, turn = Fx.Rand(-40, 40);
                var trail = s.S.Sprite(FxLayer.Numbers, FxTex.Get(FxShape.Glow), from, new Vector2(210, 210), Color.clear, FxMat.Add(0.9f), fly, null, first + step * i, true);
                s.S.Sprite(FxLayer.Numbers, art, from, new Vector2(size, size / FxArt.Aspect("bark-plate")), Color.clear, FxMat.Alpha(), fly, (it, p) =>
                {
                    float q = Mathf.Lerp(p, Ease.InQuad(p), 0.6f); it.rt.anchoredPosition = Vector2.Lerp(from, goal, q) + new Vector2(side * wide * Mathf.Sin(Mathf.PI * p), 0);
                    it.rt.localRotation = Quaternion.Euler(0, 0, turn * (1 - q) + side * 260 * (1 - p)); it.rt.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.15f, p); it.img.color = new Color(1, 1, 1, Mathf.Clamp01(p * 6));
                    if (trail != null && trail.Alive) { trail.rt.anchoredPosition = it.rt.anchoredPosition; trail.img.color = Fx.Hdr(Sap, 0.5f * Mathf.Sin(Mathf.PI * p)); }
                }, first + step * i, true).rt.SetAsFirstSibling();
                trail.rt.SetAsFirstSibling();
                s.S.After(first + step * i + fly, () => { fx.CardGlow(slot, 0.4f); fx.Nudge(slot, new Vector2(0, -4), 0.12f); Fx.Emit(FxLayer.Impact, goal, BarkPlates.Chips(2, 260)); }, true);
            }
        }

        /// <summary>The rules took the column (blast, kind 8): the gate falls shut. False when none is open.</summary>
        internal static bool Take(BoardFx b) { if (rift == null || !rift.Alive) return false; rift.Shut(b); return true; }

        public override float ResultShotDelay => 0.3f;
    }
}
