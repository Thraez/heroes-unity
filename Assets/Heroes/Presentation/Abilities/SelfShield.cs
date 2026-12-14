using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// selfshield (Orrin Stonevow, Bulwark). Storyboard section 6, FAST column: a dusty sun haze gathers on his own card
    /// while sandstone grit drifts in. Part 10 payoff (SelfShieldSig): at the release his tower shield appears high over
    /// his card and drops, landing on the hit; it slams down in front of his card (squash, trim flaring white-gold, the
    /// gold cracks and carved sun lighting up), dust rolls out along the floor both ways and four stepped sandstone
    /// slabs rise round it, inner pair first, their gold cracks lighting as they rise. A short gold arc, the guard link,
    /// grows over the card tops from his card to each standing neighbour he protects (only while his guard passive holds,
    /// above 30% health), with a clasp at its top and a bead of light running along it. As the letterbox leaves, the
    /// wall and shield settle down into the floor so the HUD shield label above them reads, then fade as the shot ends
    /// and the HUD shield outline carries the state on. The boss takes a gold-fill shield bash with sandstone chips.
    /// Everything is kept under his HP bar (canvas y 430) and off the names; nothing is additive above brightness 1.
    /// The painted -char shield and the -fx wall, when the hero has them, are extra layers on the code shapes.
    /// </summary>
    public sealed class SelfShield : AbilityFx
    {
        public override string Kind => "selfshield";

        public override void Begin(CineShot s)
        {
            // sun haze on his card, growing through the wind-up
            var u = Tuning<SelfShieldTuning>.I;
            var c = s.Card;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c, Vector2.one * 10, Fx.Hdr(u.sun, 0), FxMat.Add(u.hazeMat), 9f, (it, p) =>
            {
                float grow = Ease.OutCubic(s.Win(0.15f, 0.6f));
                float flick = 1 + u.hazeFlicker * Mathf.Sin(s.t * 30f);
                it.rt.sizeDelta = u.hazeSize * (u.hazeScaleBase + u.hazeScaleGain * grow) * flick;
                it.img.color = Fx.Hdr(u.sun, u.hazeAlpha * grow * (1 - s.Win(0.88f, 0.95f)));
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<SelfShieldTuning>.I;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.goldFill, s.Win(0.12f, 0.45f));
            if (s.At(0.2f, "grit"))
            {
                var m = Fx.Motes(u.sand, u.sun); m.count = u.gritCount; m.shape = FxShape.Square; m.inward = u.gritInward; m.orbit = u.gritOrbit; m.sizeMin = u.gritSizeMin; m.sizeMax = u.gritSizeMax; m.lifeMin = u.gritLifeMin; m.lifeMax = u.gritLifeMax; m.intensity = u.gritIntensity;
                s.Own(Fx.Emit(FxLayer.Impact, s.Card, m));
            }
            if (s.At(0.62f, "release"))
            {
                Fx.Glow(FxLayer.Impact, s.Card + u.releaseGlowOffset, u.sun, u.releaseGlowSize, u.releaseGlowLife, u.releaseGlowIntensity);
                Build(s);
            }
            for (int i = 0; i < 2; i++)
            {
                var w = i == 0 ? u.innerRise : u.outerRise;
                if (s.At(w.x, i == 0 ? "riseIn" : "riseOut"))
                    for (int side = -1; side <= 1; side += 2) Chips(s, s.Card.x + side * (i == 0 ? u.innerX : u.outerX), u.dustY, u.riseChips);
            }
            if (s.At(u.moteAt, "motes"))
            {
                var m = Fx.Sparks(u.goldHot, u.sun); m.count = u.moteCount; m.shape = FxShape.Dot; m.stretch = false; m.radius = u.moteSpread;
                m.angle = 90; m.arc = u.moteArc; m.speedMin = u.moteSpeedMin; m.speedMax = u.moteSpeedMax; m.gravity = u.moteGravity; m.drag = 0;
                m.sizeMin = u.moteSizeMin; m.sizeMax = u.moteSizeMax; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax; m.intensity = u.moteIntensity;
                Fx.Emit(FxLayer.Impact, new Vector2(s.Card.x, u.moteY), m);
            }
        }

        /// <summary>
        /// The payoff bodies: shield, four slabs and the guard links, built at the release and driven by the cutscene
        /// timeline (s.t) so they hold the same pose in the fast and the full cutscene. Owned by the shot.
        /// </summary>
        void Build(CineShot s)
        {
            var u = Tuning<SelfShieldTuning>.I;
            float cx = s.Card.x;
            // the painted plates are read here, not in Begin, so a test can take them away before the payoff is built
            var charPlate = s.art != null ? s.art.@char : null;
            var fxPlate = s.art != null ? s.art.fx : null;
            var grp = s.Own(s.S.Group(FxLayer.Impact, new Vector2(cx, 0), 9f, null, 0, true));

            // guard links first, so the slabs and shield draw over their ends if they ever meet
            var links = new List<SelfShieldSig.Link>();
            // the guard passive holds above 30% health (Rules.cs, guard)
            bool guard = s.hero != null && s.hero.Passive == "guard" && s.hero.Hp > 0 && s.hero.Hp > s.hero.Max * 0.3;
            if (guard)
                for (int d = -1; d <= 1; d += 2)
                {
                    int n = s.slot + d;
                    if (!KindsBKit.Standing(s.G, n)) continue;
                    float nx = HeroesFx.Card(n).x - cx;
                    var a = new Vector2(d * u.linkInset, u.linkY);
                    var b = new Vector2(nx - d * u.linkInset, u.linkY);
                    links.Add(SelfShieldSig.Link.Build(grp.rt, a, b, u.linkRise, u));
                }

            // slabs: inner pair, outer pair; each steps up on its outer side
            var slabs = new List<(SelfShieldSig.Slab sl, float x, Vector2 rise, float tilt, float h)>();
            for (int i = 0; i < 2; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    bool inner = i == 0;
                    var size = inner ? u.innerSize : u.outerSize;
                    var sl = SelfShieldSig.Slab.Build(grp.rt, size, side, u.crackSeed + 7 * i + side, fxPlate, u);
                    slabs.Add((sl, side * (inner ? u.innerX : u.outerX), inner ? u.innerRise : u.outerRise, side * (inner ? u.innerTilt : u.outerTilt), size.y));
                }
            var shield = SelfShieldSig.Shield.Build(grp.rt, charPlate, u);
            var shadow = KindsBKit.Child(grp.rt, FxShape.Glow, new Vector2(0, u.dustY), new Vector2(u.shieldSize.x * u.shadowWidth, u.shadowHeight), new Color(0, 0, 0, 0), FxMat.Alpha());
            shadow.transform.SetSiblingIndex(0);

            grp.tick = (it, p) =>
            {
                float t = s.t;
                // the floor: the bottom letterbox edge at 120 px, then down to the screen edge as the bars leave, so the
                // wall settles into the ground and the shield top drops below the HUD shield label
                float ground = u.floorY * (1 - Ease.InOutSine(Ease.Win(t, u.settle.x, u.settle.y)));
                float fade = 1 - Ease.InQuad(Ease.Win(t, u.fade.x, u.fade.y));

                // shield: falls from fallStart, accelerating into the card on the hit, then squashes and settles
                float k = Ease.InQuad(Ease.Win(t, u.fallStart, 0.9f));
                bool shown = t >= u.fallStart;
                float since = t - 0.9f;
                float squash = since >= 0 ? 1 - u.squash * (1 - Ease.OutCubic(Mathf.Clamp01(since / u.squashTime))) : 1;
                float y = ground + u.shieldLift + u.shieldFall * (1 - k);
                shield.root.anchoredPosition = new Vector2(0, y);
                shield.root.localScale = new Vector3(2 - squash, squash, 1);
                float flare = since >= 0 ? 1 - Ease.OutCubic(Mathf.Clamp01(since / u.flareTime)) : 0;
                float glow = since >= 0 ? Mathf.Lerp(u.crackGlowRest, 1, flare) * (1 + u.crackPulse * Mathf.Sin(t * 18f)) : u.crackGlowFalling * k;
                shield.Set(shown ? fade : 0, flare, glow);
                shadow.color = new Color(0, 0, 0, shown && since < 0 ? u.shadowAlpha * k : 0);
                shadow.rectTransform.sizeDelta = new Vector2(u.shieldSize.x * u.shadowWidth * (0.5f + 0.5f * k), u.shadowHeight);

                // slabs rise out of the floor with a small overshoot, lighting their cracks as they come up
                foreach (var (sl, x, rise, tilt, h) in slabs)
                {
                    float r = Ease.Win(t, rise.x, rise.y);
                    float up = Ease.OutBack(r, u.riseBack);
                    sl.root.anchoredPosition = new Vector2(x, ground - h * (1 - up) - u.slabSink);
                    sl.root.localRotation = Quaternion.Euler(0, 0, -tilt * r);
                    float slFlare = t >= rise.y ? 1 - Ease.OutCubic(Mathf.Clamp01((t - rise.y) / u.flareTime)) : r;
                    sl.Set(t >= rise.x ? fade : 0, slFlare * 0.7f, Mathf.Lerp(u.crackGlowRest, 1, slFlare) * r);
                }

                // the guard links: grow from his card, a bead runs along, fade with the rest
                foreach (var ln in links)
                {
                    float g = Ease.OutCubic(Ease.Win(t, u.linkGrow.x, u.linkGrow.y));
                    float bead = t >= u.linkBeadRun.x && t <= u.linkBeadRun.y ? Ease.Win(t, u.linkBeadRun.x, u.linkBeadRun.y) : -1;
                    ln.Set(g, fade, bead);
                }
            };
        }

        /// <summary>Sandstone chips kicked up where a slab breaks the floor.</summary>
        void Chips(CineShot s, float x, float y, int n)
        {
            var u = Tuning<SelfShieldTuning>.I;
            var grit = Fx.Shards(u.sandDark, u.sand).Count(n); grit.angle = 90; grit.arc = u.chipArc; grit.sizeMin = u.chipSizeMin; grit.sizeMax = u.chipSizeMax; grit.speedMin = u.chipSpeedMin; grit.speedMax = u.chipSpeedMax;
            Fx.Emit(FxLayer.Impact, new Vector2(x, y), grit);
        }

        /// <summary>Dust rolling out along the floor from the shield's foot, both ways, with a few chips.</summary>
        void Dust(CineShot s)
        {
            var u = Tuning<SelfShieldTuning>.I;
            for (int side = -1; side <= 1; side += 2)
            {
                var at = new Vector2(s.Card.x + side * u.dustSpread, u.dustY);
                var dust = Fx.Smoke(new Color(u.dustColour.r, u.dustColour.g, u.dustColour.b, u.dustAlpha));
                dust.count = u.dustCount; dust.radius = u.dustRadius; dust.sizeMin = u.dustSizeMin; dust.sizeMax = u.dustSizeMax;
                dust.lifeMin = u.dustLifeMin; dust.lifeMax = u.dustLifeMax; dust.gravity = u.dustGravity;
                dust.angle = side > 0 ? 0 : 180; dust.arc = u.dustArc; dust.speedMin = u.dustSpeedMin; dust.speedMax = u.dustSpeedMax;
                Fx.Emit(FxLayer.Impact, at, dust);
                var grit = Fx.Shards(u.sandDark, u.sand).Count(u.chipCount); grit.angle = side > 0 ? 35 : 145; grit.arc = u.chipArc; grit.sizeMin = u.chipSizeMin; grit.sizeMax = u.chipSizeMax; grit.speedMin = u.chipSpeedMin; grit.speedMax = u.chipSpeedMax;
                Fx.Emit(FxLayer.Impact, at, grit);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            // the boss: a gold-fill shield bash, light; sandstone chips and a few gold sparks, no rings
            var u = Tuning<SelfShieldTuning>.I;
            var at = s.Boss;
            Fx.ImpactFrame(u.goldFill, at, u.sunWhite, s.BossTargets, 1, kit: true);
            s.S.HitStop(1); s.S.PostPulse(0.6f);
            Fx.Glow(FxLayer.Impact, at, u.sun, u.bossGlowSize, u.bossGlowLife, u.bossGlowIntensity);
            var chips = Fx.Shards(u.sandDark, u.sand).Count(u.bossChips); chips.sizeMin = u.bossChipSizeMin; chips.sizeMax = u.bossChipSizeMax;
            Fx.Emit(FxLayer.Impact, at, chips);
            var sparks = Fx.Sparks(u.goldHot, u.sun); sparks.count = u.bossSparks; sparks.intensity = u.sparkIntensity; sparks.speedMax = u.bossSparkSpeed;
            Fx.Emit(FxLayer.Impact, at, sparks);

            // the star: the shield lands on his card (drawn by Build), dust along the floor, a heavy shake
            Dust(s);
            s.S.Shake(3, Vector2.down);
            s.S.Punch(s.Card, 0.5f);
            s.fx.CardGlow(s.slot, u.cardGlow);
        }

        public override float ResultShotDelay => 0.15f;
    }
}
