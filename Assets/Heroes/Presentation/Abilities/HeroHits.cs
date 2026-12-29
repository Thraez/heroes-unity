using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using Look = Heroes.Presentation.HeroHitTuning.Look;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Plays a hero's own hit: one or two sheets and one system of painted bits (HeroHitTuning). Each call gives null or
    /// false when its sheet is missing, so the ability keeps the picture it had. Real time. Fast effects: shorter, fewer
    /// bits. Reduced motion: the peak frame fades in place and nothing is thrown.
    /// </summary>
    static class HeroHits
    {
        static HeroHitTuning K => Tuning<HeroHitTuning>.I;
        public static HeroHitTuning Looks => K;

        /// <summary>True when the first sheet of the list is there.</summary>
        public static bool Has(Look[] looks) => looks != null && looks.Length > 0 && FxArt.Usable(looks[0].sheet);

        /// <summary>All of a hero's looks on one point, and the bits. False: the sheet is missing and nothing was drawn.</summary>
        public static bool Play(Look[] looks, Vector2 at, Vector2 dir, float scale = 1)
        {
            if (FxStage.I == null || !Has(looks)) return false;
            foreach (var k in looks) { Sheet(k, at, dir, null, 0, scale); Bits(k, at, scale); }
            return true;
        }

        /// <summary>
        /// The same with the hero's painted mark under it: with the sheets the painting is only the first frames, and they open
        /// and tear it. Without them, or with no sheet, it stays for <paramref name="look"/> as before (size, seconds, seconds at full, light).
        /// </summary>
        public static void Struck(CineShot s, Look[] looks, Vector2 at, Vector2 dir, string art, int stand, float back, Color col, Vector4 look)
        {
            bool live = Play(looks, at, dir); if (live && s.Calm) return;
            KindsBKit.Contact(s, art, 0, stand, at - dir * back, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, look.x, col, live ? K.markFlash.x : look.y, look.w, live ? K.markFlash.y : look.z);
        }

        /// <summary>One sheet. <paramref name="behind"/>: it goes behind the hero figures. Null when it is missing.</summary>
        /// <param name="mirror">Flip it the other way, for the second of two.</param>
        public static FxItem Sheet(Look k, Vector2 at, Vector2 dir = default, HeroesFx behind = null, float delay = 0, float scale = 1, bool mirror = false, FxLayer layer = FxLayer.Impact)
        {
            var sheet = k != null ? FxArt.Flip(k.sheet) : null; if (sheet == null || FxStage.I == null) return null;
            float turn = k.turn + (k.aim && dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 0);
            float life = ElementFx.Life(k.life > 0 ? k.life : sheet.Length); int side = k.mirror != mirror ? -1 : 1; var swell = k.swell;
            void Size(FxItem it, float p, bool still) { float w = still ? 1 : Mathf.Lerp(swell.x, swell.y, Ease.InOutSine(p)); it.rt.localScale = new Vector3(side * w, w, 1); }
            var it0 = Fx.Flip(layer, k.sheet, at + k.offset, k.width * scale, life, k.tint, turn, k.bright, delay + k.delay, true, (it, g, p) => Size(it, p, g.Still));
            if (it0 == null) return null;
            it0.rt.pivot = new Vector2(0.5f, k.foot);
            if (behind != null) behind.BehindFigures(it0);
            return it0;
        }

        /// <summary>The same sheet behind each of these heroes, its foot at theirs.</summary>
        public static bool Behind(Look k, HeroesFx fx, int slot, float delay = 0, bool mirror = false)
        {
            bool shown = Sheet(k, HeroesFx.CardFeet(slot), default, fx, delay, 1, mirror) != null;
            if (shown && fx != null && k.sheet == "flip-heal-bloom") fx.HealLook(slot, delay);   // so the plain heal ribbons stay off this card
            return shown;
        }

        /// <summary>The bits of a look at one point. Nothing under Reduced motion.</summary>
        public static void Bits(Look k, Vector2 at, float scale = 1) => Bits(k, new[] { at }, scale);

        /// <summary>The bits at several places, in one system.</summary>
        public static void Bits(Look k, IList<Vector2> at, float scale = 1)
        {
            int n = k != null ? ElementFx.Bits(k.count) : 0;
            if (n <= 0 || at.Count == 0 || ElementFx.Calm || FxStage.I == null || !FxArt.Usable(k.bits)) return;
            var b = new FxBurst
            {
                count = n, lifeMin = k.bitLife.x, lifeMax = k.bitLife.y, speedMin = k.bitSpeed.x * scale, speedMax = k.bitSpeed.y * scale, sizeMin = k.bitSize.x, sizeMax = k.bitSize.y,
                angle = k.bitWay.x, arc = k.bitWay.y, gravity = k.bitFall, radius = Mathf.Min(70, k.width * 0.14f), settle = 2.5f, spin = 220, shrink = k.bitFall > 0, additive = false, real = true,
            }.Cols(k.bitTint, k.bitTint).Art(k.bits, 1.15f);
            if (k.bits == "tide-drop" || k.bits == "tide-bubble") { b.upright = true; b.spin = 0; }
            Fx.EmitAt(FxLayer.Impact, at, b, Tuning<ElementFxTuning>.I.mostBits);
        }

        /// <summary>
        /// Vey: the burst runs on the story clock up to its eleventh frame, so the pull-in is over exactly when his mark
        /// lands, and at its own speed after that. Call at the release; under Reduced motion call <see cref="Play"/> at the hit.
        /// </summary>
        public static FxItem DrawnIn(CineShot s, Look k, System.Func<Vector2> at, float from, float hit, int landFrame = 10)
        {
            var sheet = FxArt.Flip(k.sheet); if (sheet == null) return null;
            float before = s.Real(from, hit), after = (sheet.End - landFrame) / sheet.fps * (CutsceneDirector.FastMode ? 0.75f : 1), landed = -1;
            // the item outlives the frames by a little, in case the flight is held; it is clear by then
            var it0 = Fx.Flip(FxLayer.Impact, k.sheet, at(), k.width, before + after + 0.5f, k.tint, k.turn, k.bright, 0, true, (it, g, p) =>
            {
                if (landed < 0 && s.impacted) landed = it.age;
                float f = landed < 0 ? landFrame * s.Win(from, hit) : landFrame + (it.age - landed) / after * (sheet.End - landFrame);
                if (landed < 0) it.rt.anchoredPosition = at();
                g.Show(f / Mathf.Max(0.01f, g.Rate));
                g.color = Fx.Hdr(k.tint, (landed < 0 ? Mathf.Clamp01(f / 2) : 1) * (f >= sheet.End - 0.05f ? 0 : 1));
            });
            return it0;
        }
    }
}
