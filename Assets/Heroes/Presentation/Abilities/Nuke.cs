using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// nuke (Vessa Coalheart, Kiln Burst), as laid out in Build plan A of docs/vfx-ideas-1.md. One line of fire from her
    /// tongs to her figure in the row to the boss: the kiln on her shoulder fills with coals (<see cref="VessaBand"/>), she swings and an arc of fire
    /// is flung up off the tongs (up to 0.62), the bolt leaves her own figure in the row, which flares as the band shuts, and flies with coals
    /// dropping behind it, and strikes the boss at 0.9 with one hooked contact mark. The boss is pushed the way the bolt
    /// flew, heavy coals drop and fine sparks hang, then smoke rolls up. One bolt, one number.
    /// Pictures at the hit (NukeSig): her painted fireburst plate, the fire explosion, flame tongues along the flight, one
    /// shockwave, the gold core and the hook. The contact mark stands in for the old full-screen impact frame, the two wide
    /// glows and the three thin rings.
    /// Fast effects: the same story with 60% of the particles. Reduced motion: the kiln brightens, a fire line fades in from
    /// her hands to the boss, then the hook and the number; nothing flies.
    /// </summary>
    public sealed class Nuke : AbilityFx
    {
        public override string Kind => "nuke";
        // colours (heat #ff5a1a, oxblood #5a1a14) and the lantern spot on her shoulder live in NukeTuning
        const float Release = 0.62f, Hit = 0.9f;
        FxItem bolt;
        Vector2 from, bend; bool released;

        public override void Begin(CineShot s)
        {
            var u = Tuning<NukeTuning>.I;
            // the kiln core: grows and throbs on the lantern, follows the band art
            if (s.charImg != null)
            {
                var host = s.charImg; bool calm = s.Calm;
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(u.whiteHot, 0), FxMat.Add(u.coreIntensity), 9f, (it, p) =>
                {
                    if (host == null) return;
                    it.rt.anchoredPosition = s.ToPlay(host, u.lantern);
                    float grow = Ease.OutCubic(s.Win(0.12f, 0.58f));
                    float throb = calm ? 1 : 1 + u.throbDepth * Mathf.Sin(s.t * u.throbSpeed) * grow;
                    float fade = 1 - (s.posed ? s.Win(s.BandShut.x, s.BandShut.y) : s.Win(0.58f, 0.63f));
                    it.rt.sizeDelta = Vector2.one * (u.coreSizeMin + u.coreSizeGain * (calm ? 1 : grow)) * throb;
                    it.img.color = Fx.Hdr(Color.Lerp(u.heat, u.whiteHot, grow), fade * Mathf.Min(1, grow * u.coreAlphaRamp));
                }, 0, true));
            }
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<NukeTuning>.I;
            if (s.t >= 0.15f && s.t < Release) s.S.vignetteColor = Color.Lerp(Color.black, u.heat * u.vignetteMul, s.Win(0.15f, 0.5f));
            if (s.impacted) return;

            // with painted poses her figure in the row swings (its windup, strike and smear), so the band does not swing first
            if (!s.posed && !s.Calm && s.figure != null && s.t < Release && s.At(u.swingTime.x, "swing"))
            {
                s.Own(NukeSig.Swing(s, u));
                // coals would be lost against the strip, so these are drawn sparks
                var sp = Fx.Sparks(u.whiteHot, u.heat);
                sp.rate = u.swingSparks; sp.start = u.swingSparksAtStart; sp.lifeMin = 0.25f; sp.lifeMax = 0.5f; sp.speedMin = 120; sp.speedMax = 460; sp.gravity = 700; sp.radius = 16;
                s.Trail(FxLayer.CineFront, () => NukeSig.SwingHead(s, u), sp, Release);
            }

            if (s.At(Release, "release"))
            {
                // the swing in the band is over; the bolt leaves her own figure in the row, which flares as the band shuts
                from = s.Launch; var to = s.Boss; bend = NukeSig.Bend(from, to, u); released = true;
                if (s.Calm) { s.Own(NukeSig.FireLine(s, from, bend, to, Release, Hit, u)); return; }
                bolt = s.Own(NukeSig.Bolt(s, from, bend, to, Release, Hit, u));
                var coal = new FxBurst
                {
                    rate = u.trailCoals, lifeMin = 0.35f, lifeMax = 0.75f, speedMin = 20, speedMax = 130, sizeMin = u.trailCoalSize.x, sizeMax = u.trailCoalSize.y,
                    radius = u.trailCoalJitter, gravity = u.trailCoalFall, spin = 140, shape = FxShape.Dot, intensity = 1.3f,
                }.Cols(u.whiteHot, u.heat).Art("ember-coal", 1.3f, 1.5f);
                Vector2 a = from, b = bend;
                s.Trail(FxLayer.Impact, () => NukeSig.Flight(a, b, to, s.Win(Release, Hit)), ElementFx.Alive(coal), Hit);
                s.S.Shake(2, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<NukeTuning>.I;
            if (bolt != null && bolt.Alive) Object.Destroy(bolt.go);
            var at = s.Boss;
            if (!released) { from = s.Launch; bend = NukeSig.Bend(from, at, u); }
            // the way the bolt was flying as it arrived, not the straight line from where it left
            var dir = at - bend; dir = dir.sqrMagnitude < 1 ? Vector2.up : dir.normalized;
            var targets = s.BossTargets;
            // the boss lit orange comes on once the plate has mostly faded (additive orange over the bright plate reads
            // white), and holds while the burst clears
            s.S.After(u.litDelay, () => NukeSig.BossLit(targets, u));

            if (s.Calm)
            {
                // Reduced motion: the mark fades in where it stands, with the number; nothing is thrown
                if (!HeroHits.Play(HeroHits.Looks.vessa, at, dir))
                {
                    Fx.Glow(FxLayer.Impact, at, Fx.Hdr(u.heat, 0.5f), 420, 0.5f, 1.2f, 0, 0.3f);
                    NukeSig.Hook(at, dir, u, true);
                }
                if (!s.preview) NukeSig.NumberBacking(at, u);
                if (!s.preview && s.sp != null) Caption(s, at, u);
                s.S.HitStop(3);
                return;
            }

            // the rolling blast takes the place of the plate, the fire sheet, the hot core, the hook and the smoke after it
            bool blast = HeroHits.Play(HeroHits.Looks.vessa, at, dir);
            if (!blast) NukeSig.PlateSlam(s.art != null ? s.art.fx : null, at, dir, u);
            else Fx.Flip(FxLayer.Impact, "flip-ring", at, u.slamRing.x, 0, u.heat, 0, u.slamRing.y, 0, true);   // the slam's shock ring runs out under the cast
            s.S.Shake(4, dir);
            s.S.HitStop(3);
            s.S.Punch(at, u.punch);
            s.S.PostPulse(1f);
            // pushed along the flight; the recoil that comes with the number (BossView.Hit) adds its lift and squash to this
            var view = s.fx.Boss != null ? s.fx.Boss.View : null;
            if (view != null) view.Key(new BossPose { dx = dir.x * u.bossPush, dy = dir.y * u.bossPush * 0.5f, rot = -Mathf.Sign(dir.x) * u.bossPushTurn }, 0.05f, 0.08f, 0.45f);

            if (!blast) NukeSig.Fireball(at, u);
            NukeSig.FlameTongues(at, dir, u);
            NukeSig.Shockwave(at, u);

            // weight: a few heavy coals thrown on along the flight that drop hard, and fine sparks that hang and rise. These
            // and everything below outlive the shot (the fast one is cut 0.45 s after the hit), so the shot does not own them
            float fwd = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Fx.Emit(FxLayer.Impact, at, s.Ruled(NukeSig.Coals(u.heavyCoals, u, 350, 1050, fwd + 20, 190, 2200)));
            var fine = Fx.Sparks(u.whiteHot, u.heat);
            fine.count = u.fineSparks; fine.speedMin = 60; fine.speedMax = 420; fine.sizeMin = 8; fine.sizeMax = 18; fine.gravity = -220; fine.noise = 60; fine.Settle(3);
            fine.lifeMin = 0.7f; fine.lifeMax = 1.2f; fine.radius = 110; fine.stretch = false; fine.shape = FxShape.Dot;
            fine.real = true;   // the few that keep moving while the hit-stop holds the rest
            Fx.Emit(FxLayer.Impact, at, s.Ruled(fine));
            var sparks = Fx.Sparks(u.whiteHot, u.heat); sparks.count = u.hitSparks; sparks.speedMax = u.sparkSpeedMax; sparks.angle = fwd; sparks.arc = 220; sparks.Settle(4);
            Fx.Emit(FxLayer.Impact, at, s.Ruled(sparks));
            var embers = Fx.Embers(u.heat, u.whiteHot); embers.count = u.hitEmbers; embers.radius = u.emberRadius; embers.speedMax = u.emberSpeedMax;
            Fx.Emit(FxLayer.Impact, at, s.Ruled(embers));

            // last, over every additive piece under it: the gold core, the contact mark, then the dark disc under the number
            if (!blast) { NukeSig.FireCore(at, u); NukeSig.Hook(at, dir, u, false); }
            if (!s.preview) NukeSig.NumberBacking(at, u);   // a Lab preview pops no number
            if (!s.preview && s.sp != null) Caption(s, at, u);
            // result: smoke rolls up off the boss while the last coals drop out of it
            var smoke = Fx.Smoke(u.smokeColour); smoke.count = u.afterSmoke; smoke.radius = u.smokeRadius; smoke.gravity = u.smokeGravity;
            // rolling smoke: fewer and bigger puffs that curl and come apart by themselves
            if (!blast) smoke.Flip(FxArt.Usable("flip-smoke") ? "flip-smoke" : "flip-dust-puff", 1f, u.smokeFlip.x); if (smoke.flip != null) { smoke.count = Mathf.Max(1, Mathf.RoundToInt(u.smokeFlip.y)); smoke.spin = 20; smoke.additive = false; }
            smoke = s.Ruled(smoke);
            var late = s.Ruled(NukeSig.Coals(u.afterCoals, u, 40, 260, 90, 200, 1300));
            s.S.After(0.1f, () =>
            {
                if (!blast) Fx.Emit(FxLayer.Impact, at + u.smokeOffset, smoke);
                Fx.Emit(FxLayer.Impact, at, late);
            });
            Fx.Flash(u.heat, u.flashAlpha);
        }

        /// <summary>
        /// The ability name under the burst, below the big number (which rises away from it), popped once the white flash has
        /// passed, with a dark outline and a soft dark pill under it so it reads on the fire. Real time.
        /// </summary>
        static void Caption(CineShot s, Vector2 at, NukeTuning u)
        {
            var nums = s.fx != null ? s.fx.Numbers : null; if (nums == null) return;
            string text = s.sp.Name.ToUpperInvariant();
            var pos = at + u.captionOffset;
            s.S.After(u.captionDelay, () =>
            {
                var S = FxStage.I; if (S == null) return;
                Color back = u.oxblood * 0.4f; float peak = u.captionBackingAlpha, life = u.captionLife;
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), pos, u.captionBackingSize, Fx.Hdr(back, 0), FxMat.Alpha(), life, (it, p) =>
                {
                    it.rt.SetAsLastSibling();
                    it.img.color = Fx.Hdr(back, peak * Ease.Win(p, 0, 0.1f) * (1 - Ease.InQuad(Ease.Win(p, 0.7f, 1))));
                }, 0, true);
                nums.Stamp(text, pos, u.captionColour, u.captionSize, life, u.captionOutline);
            }, true);
        }
    }

    /// <summary>
    /// Vessa in the cutscene band: the shared coal drift, dark smoke along the bottom of the band, and coals pulled into
    /// the kiln on her shoulder. Her swing starts at the tongs in <see cref="Nuke"/>, so the shared hand-off to her figure
    /// in the row is off for that kind. The lean and the swing are the shared motion with her numbers (HeroBandTuning).
    /// </summary>
    public sealed class VessaBand : HeroBand
    {
        public override string Slug => "vessa-coalheart";

        public override void Tick(CineShot s)
        {
            base.Tick(s);
            var u = Tuning<NukeTuning>.I;
            if (u.bandSmoke <= 0 || s.impacted || !s.At(CutinBeat.BandStart(s), "vessa.smoke")) return;
            var k = Tuning<CutsceneTuning>.I;
            var down = (Vector2)(Quaternion.Euler(0, 0, k.bandRot) * Vector2.down);
            var b = Fx.Smoke(u.bandSmokeColour);
            b.count = u.bandSmoke; b.box = new Vector2(1000, 60); b.boxAngle = k.bandRot; b.angle = 90; b.arc = 40; b.speedMin = 15; b.speedMax = 50; b.gravity = 0; b.drag = 0; b.spin = 12;
            b.sizeMin = u.bandSmokeSize.x; b.sizeMax = u.bandSmokeSize.y; b.sizeGrow = 1.15f; b.fadeIn = 0.25f; b.real = true;
            b.lifeMin = Mathf.Max(0.2f, s.Real(s.t, 0.55f)); b.lifeMax = Mathf.Max(0.25f, s.Real(s.t, 0.62f));
            s.Emit(FxLayer.CineMid, k.bandCentre + down * (k.bandH * 0.5f - 70), b.Art("fx-smoke", 1f));
        }

        /// <summary>The kiln breathes in: coals from all round are drawn into it. Reduced motion shows only the kiln getting brighter (Nuke).</summary>
        public override void PropTrail(CineShot s)
        {
            if (s.Calm) return;
            var u = Tuning<NukeTuning>.I;
            var m = Fx.Motes(u.whiteHot, u.heat);
            m.count = u.pullCoals; m.orbit = u.pullOrbit; m.lifeMin = 0.35f; m.lifeMax = 0.5f; m.sizeMin = u.pullCoalSize.x; m.sizeMax = u.pullCoalSize.y;
            s.Gather(s.PropLayer, "kiln", m.Art("ember-coal", 1.4f), u.pullRadius, 0.56f);
        }

        public override void HandOff(CineShot s) { if (s.kind != "nuke") base.HandOff(s); }
    }
}
