using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// selfshield (Orrin Stonevow, Bulwark). There is one shield: the one he holds. Sunlight gathers on it while the power
    /// builds (OrrinBand); at the cut (0.62) a painted glint leaves it and strikes the boss at the hit.
    /// Impact (0.9): one painted mark and sandstone chips on the boss. On his side a painted wall of lit stone rises
    /// in front of him, a fan of sunlight opens behind him and a gold edge lights round his figure, with a little dust at his feet. While his guard passive holds (above 30%
    /// health) the light runs on to each standing neighbour and opens behind them too: they are guarded. The shield on his
    /// health bar carries the state on. Reduced motion: the flight is a line that brightens, the fans fade in.
    /// </summary>
    public sealed class SelfShield : AbilityFx
    {
        public override string Kind => "selfshield";

        public override void Tick(CineShot s)
        {
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Tuning<SelfShieldTuning>.I.goldFill, s.Win(0.12f, 0.45f));
            if (!s.impacted && s.At(0.62f, "release")) BandShot.ToBoss(s, Tuning<BandShotTuning>.I.orrin);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<SelfShieldTuning>.I; var k = Tuning<BandShotTuning>.I;
            BandShot.Mark(s, k.orrin);
            s.S.HitStop(1); s.S.PostPulse(0.6f);
            var chips = Fx.Shards(u.sandDark, u.sand).Count(u.bossChips); chips.sizeMin = u.bossChipSizeMin; chips.sizeMax = u.bossChipSizeMax;
            if (!ElementFx.Live(ElementFx.Light)) Fx.Emit(FxLayer.Impact, s.Boss, chips);

            Guard(s, s.slot, 0);
            Wall(s);
            BandShot.Open(s.fx, s.slot, "sun-dome", 0, k.guardDome, 0, s.Calm);
            for (int side = -1; side <= 1; side += 2)
            {
                var grit = Fx.Shards(u.sandDark, u.sand).Count(u.chipCount); grit.angle = side > 0 ? 35 : 145; grit.arc = u.chipArc; grit.sizeMin = u.chipSizeMin; grit.sizeMax = u.chipSizeMax; grit.speedMin = u.chipSpeedMin; grit.speedMax = u.chipSpeedMax;
                Fx.Emit(FxLayer.Impact, HeroesFx.CardFeet(s.slot) + new Vector2(side * u.dustSpread, 0), grit);
            }
            s.S.Shake(3, Vector2.down);
            s.S.Punch(s.Card, 0.5f);

            // the guard passive holds above 30% health (Rules.cs, guard)
            if (s.hero == null || s.hero.Passive != "guard" || s.hero.Hp <= 0 || s.hero.Hp <= s.hero.Max * 0.3) return;
            for (int d = -1; d <= 1; d += 2)
            {
                int n = s.slot + d;
                if (!KindsBKit.Standing(s.G, n)) continue;
                BandShot.Carry(s, s.Card, n, 40, 0.05f, 0.2f, "sun-dome", 0, k.guardDome * 0.75f);
                Guard(s, n, 0.25f);
            }
        }

        static Sprite wall;
        /// <summary>The shield he gains: a painted wall of stone with light in its seams rises from the ledge in front of him, under
        /// his face, with one fan of sunlight over its foot. Real time, and it outlives the shot. Reduced motion: it fades in.</summary>
        static void Wall(CineShot s)
        {
            var k = Tuning<BandShotTuning>.I; var foot = HeroesFx.CardFeet(s.slot); bool calm = s.Calm;
            var plate = s.art != null ? s.art.fx : null;
            if (wall == null && plate != null && plate.texture != null && HeroArtLibrary.Slug(s.hero.Name) == "orrin-stonevow")
            {
                var r = plate.rect; float y0 = r.height * k.wallCut.x;
                wall = Sprite.Create(plate.texture, new Rect(r.x, r.y + y0, r.width, r.height * k.wallCut.y - y0), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                wall.name = plate.name + "_wall";
            }
            if (wall != null)
            {
                float high = Mathf.Min(k.wallWide * wall.rect.height / wall.rect.width, (HeroesFx.CardHead(s.slot).y - foot.y) * k.wallTop), rise = k.wallTime.x / Mathf.Max(0.05f, k.wallTime.y);
                var it0 = s.S.Sprite(FxLayer.Impact, wall, foot, new Vector2(k.wallWide, high), new Color(1, 1, 1, 0), FxMat.Alpha(k.wallBright), k.wallTime.y, (it, p) =>
                {
                    it.rt.localScale = new Vector3(1, calm ? 1 : Mathf.Max(0.01f, Ease.OutBack(p / rise, 1.6f)), 1);
                    it.img.color = new Color(1, 1, 1, Ease.Win(p, 0, calm ? rise : rise * 0.3f) * (1 - Ease.InQuad(Ease.Win(p, 0.6f, 1))));
                }, 0, true);
                it0.rt.pivot = new Vector2(0.5f, 0);
            }
            var flash = BandShot.Burst(FxLayer.Impact, foot, "sun-dome", 0, k.wallFlash, wall != null ? 0.5f : k.wallTime.y);
            if (flash != null) flash.rt.pivot = new Vector2(0.5f, 0);
        }

        /// <summary>A gold edge round a guarded hero, behind the figure.</summary>
        static void Guard(CineShot s, int slot, float delay)
        {
            var k = Tuning<BandShotTuning>.I;
            s.fx.FigureGlow(slot, k.orrin.markTint, k.guardLife, p => 0.7f * Mathf.Clamp01(p / 0.12f) * (1 - Ease.InQuad(Ease.Win(p, 0.45f, 1))), 1.03f, true, true, 1.1f, delay);
        }

        public override float ResultShotDelay => 0.15f;
    }
}
