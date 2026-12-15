using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// selfshield (Orrin Stonevow, Bulwark). Storyboard section 6, FAST column: a dusty sun haze gathers on his own card
    /// while sandstone grit drifts in. Part 10 payoff (SelfShieldSig): at the release his tower shield appears high over
    /// the board and drops, landing on the hit on the card tops (canvas y slamFloor, nothing covered); it squashes, the
    /// rim flares white-gold, the amber cracks pulse once, his card shakes, a dust ring spreads at the foot and four
    /// sandstone slabs rise round it, inner pair first. While his guard passive holds (above 30% health) a stone wing
    /// grows from the shield's shoulder to a gold dome on each standing neighbour's card top, and a boss shard falls on
    /// each dome, glances off and runs along the wing into the shield, which is knocked aside and cracks again. Then the
    /// slabs sink, the shield dims, shrinks and slides into the HUD shield label, and everything fades; the HUD outline
    /// carries the state on. The boss takes a gold-fill shield bash with sandstone chips. Nothing sits over the names
    /// before 1.14 (all at y 560 and above) and the settling shield stays under his HP bar. The painted -char shield, when
    /// the hero has one, is an extra layer on the code shield.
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
        /// The payoff bodies: shield, four slabs, the guard links, the dust ring and the card shake, built at the release
        /// and driven by the cutscene timeline (s.t) so they hold the same pose in the fast and the full cutscene. Owned
        /// by the shot. Sizes are canvas pixels; the cutscene camera is zoomed about 1.13 at the wall frame (t 1.03)
        /// and about 1.01 at the settled frame (t 1.17), so the 177 x 212 shield reads about 200 x 240 in the wall shot.
        /// </summary>
        void Build(CineShot s)
        {
            var u = Tuning<SelfShieldTuning>.I;
            var k = Tuning<CutsceneTuning>.I;
            float cx = s.Card.x;
            // the painted plate is read here, not in Begin, so a test can take it away before the payoff is built
            var charPlate = s.art != null ? s.art.@char : null;
            // the wings first (play px group), so the shield and slabs draw over their feet
            var wg = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            SiphonSig.Anchor(wg.rt);
            var grp = s.Own(s.S.Group(FxLayer.Impact, new Vector2(cx, 0), 9f, null, 0, true));
            // the shards draw over the shield (play px group)
            var sg = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            SiphonSig.Anchor(sg.rt);

            var wings = new List<SelfShieldSig.Wing>();
            var hits = new List<(SelfShieldSig.Redirect r, int side, bool done)>();
            var shieldCentre = new Vector2(cx, u.slamFloor + u.shardTarget);
            // the guard passive holds above 30% health (Rules.cs, guard)
            bool guard = s.hero != null && s.hero.Passive == "guard" && s.hero.Hp > 0 && s.hero.Hp > s.hero.Max * 0.3;
            if (guard)
                for (int d = -1; d <= 1; d += 2)
                {
                    int n = s.slot + d;
                    if (!KindsBKit.Standing(s.G, n)) continue;
                    float nx = HeroesFx.Card(n).x;
                    var a = new Vector2(cx + d * u.wingShoulder.x, u.slamFloor + u.wingShoulder.y);
                    var b = new Vector2(nx, u.slamFloor + u.wingEnd);
                    var wing = SelfShieldSig.Wing.Build(wg.rt, grp.rt, a, b, cx, u);
                    wings.Add(wing);
                    hits.Add((new SelfShieldSig.Redirect(sg.rt, new Vector2(nx, u.shardTop), wing.Mid, shieldCentre, u.redirectAt, u), d, false));
                }

            // slabs: the inner pair first (tucked behind the shield), the outer pair over them; each steps down outward
            var slabs = new List<(SelfShieldSig.Slab sl, float x, Vector2 rise, float tilt, float h)>();
            for (int i = 0; i < 2; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    bool inner = i == 0;
                    var size = inner ? u.innerSize : u.outerSize;
                    var sl = SelfShieldSig.Slab.Build(grp.rt, size, side, inner ? u.innerTop : u.outerTop, u.crackSeed + 7 * i + side, u);
                    slabs.Add((sl, side * (inner ? u.innerX : u.outerX), inner ? u.innerRise : u.outerRise, side * (inner ? u.innerTilt : u.outerTilt), size.y));
                }
            var shield = SelfShieldSig.Shield.Build(grp.rt, charPlate, u);
            var shadow = KindsBKit.Child(grp.rt, FxShape.Glow, new Vector2(0, u.slamFloor), new Vector2(u.shieldSize.x * u.shadowWidth, u.shadowHeight), new Color(0, 0, 0, 0), FxMat.Alpha());
            shadow.transform.SetSiblingIndex(0);
            // the dust ring at the shield's foot, over everything else in the group (dust kicked up in front of the foot)
            var ring = KindsBKit.Child(grp.rt, FxShape.Ring, new Vector2(0, u.floorY), u.ringFrom, new Color(0, 0, 0, 0), FxMat.Alpha());

            // his card shakes at the slam (not with Reduced motion)
            RectTransform card = null;
            try { card = s.fx.CardRect(s.slot); } catch (System.Exception) { card = null; }
            if (card != null)
            {
                var shake = grp.go.AddComponent<SelfShieldSig.CardShake>();
                shake.card = card;
                shake.offset = () =>
                {
                    float since = s.t - 0.9f;
                    if (since < 0 || since >= u.cardShakeTime || (s.S.feel != null && s.S.feel.reducedMotion)) return Vector2.zero;
                    float f = since / Mathf.Max(0.01f, u.cardShakeTime), amp = u.cardShake * (1 - f);
                    return new Vector2(amp * Mathf.Sin(f * Mathf.PI * 6), 0.5f * amp * Mathf.Sin(f * Mathf.PI * 5 + 1));
                };
            }

            grp.tick = (it, p) =>
            {
                float t = s.t;
                // the floor: the card tops (slamFloor) until 1.12, then down to settleFloor over the settle window
                float ground = Mathf.Lerp(u.slamFloor, u.settleFloor, Ease.InOutSine(Ease.Win(t, u.settle.x, u.settle.y)));
                float fade = 1 - Ease.InQuad(Ease.Win(t, u.fade.x, u.fade.y));

                // shield: falls from fallStart, accelerating into the card on the hit, then squashes and settles; after
                // the slam it dims to shieldDim so his portrait shows through
                float kf = Ease.InQuad(Ease.Win(t, u.fallStart, 0.9f));
                bool shown = t >= u.fallStart;
                float since = t - 0.9f;
                float squash = since >= 0 ? 1 - u.squash * (1 - Ease.OutCubic(Mathf.Clamp01(since / Mathf.Max(0.01f, u.squashTime)))) : 1;
                // after the slam it shrinks about its foot and slides so its middle reaches the HUD shield label
                float go = Ease.InOutSine(Ease.Win(t, u.shieldDimTime.x, u.shieldDimTime.y));
                float shrink = Mathf.Lerp(1, u.settleScale, go);
                float footSlam = u.slamFloor + u.shieldLift;
                float footEnd = u.settleFloor + u.settleSlide - u.settleScale * u.shieldSize.y * 0.5f;
                float y = Mathf.Lerp(footSlam, footEnd, go) + u.shieldFall * (1 - kf);
                // each redirected shard knocks it toward the far side, once, and cracks it again
                float knockX = 0, extra = 0;
                foreach (var (r, side, _) in hits)
                {
                    knockX -= side * u.knock * SelfShieldSig.Pulse(t, r.ArriveAt, u.knockTime);
                    extra += u.crackSlamPulse * SelfShieldSig.Pulse(t, r.ArriveAt, u.crackPulseTime);
                }
                shield.root.anchoredPosition = new Vector2(knockX, y);
                shield.root.localScale = new Vector3((2 - squash) * shrink, squash * shrink, 1);
                float flare = since >= 0 ? 1 - Ease.OutCubic(Mathf.Clamp01(since / Mathf.Max(0.01f, u.flareTime))) : 0;
                // the cracks: warming through the fall, then one pulse at the slam, then a steady glow
                float glow = since >= 0 ? u.crackGlowRest + u.crackSlamPulse * SelfShieldSig.Pulse(t, 0.9f, u.crackPulseTime) + extra : u.crackGlowFalling * kf;
                float dim = Mathf.Lerp(1, u.shieldDim, go);
                shield.Set(shown ? fade * dim : 0, flare, glow);
                shadow.color = new Color(0, 0, 0, shown && since < 0 ? u.shadowAlpha * kf : 0);
                shadow.rectTransform.sizeDelta = new Vector2(u.shieldSize.x * u.shadowWidth * (0.5f + 0.5f * kf), u.shadowHeight);
                shadow.rectTransform.anchoredPosition = new Vector2(0, ground + u.shadowHeight * 0.5f);

                // slabs grow up from their foot on the card tops with a small overshoot (so none dips below the floor and
                // over the text), their cracks pulse once with the shield's at the slam; from 1.12 they sink back the same way
                float sink = Ease.InQuad(Ease.Win(t, u.slabSinkTime.x, u.slabSinkTime.y));
                foreach (var (sl, x, rise, tilt, h) in slabs)
                {
                    float r = Ease.Win(t, rise.x, rise.y);
                    float up = Ease.OutBack(r, u.riseBack) * (1 - sink);
                    sl.root.anchoredPosition = new Vector2(x, u.slamFloor - u.slabSink);
                    sl.root.localScale = new Vector3(1, Mathf.Max(0.001f, up), 1);
                    sl.root.localRotation = Quaternion.Euler(0, 0, -tilt * r);
                    float slFlare = t >= rise.y ? 1 - Ease.OutCubic(Mathf.Clamp01((t - rise.y) / Mathf.Max(0.01f, u.flareTime))) : r;
                    float slGlow = r * (u.crackGlowRest + u.crackSlamPulse * SelfShieldSig.Pulse(t, 0.9f, u.crackPulseTime));
                    sl.Set(t >= rise.x && sink < 1 ? fade : 0, slFlare * 0.7f, slGlow);
                }

                // the dust ring: from the slam it spreads from ringFrom to ringTo and fades, its bottom edge on the visible
                // floor (the top of the bottom letterbox bar, which eases from letterH down to letterBottomCards over 0.9
                // to 1.0), so the whole ellipse shows above the bar
                float rf = Ease.Win(t, 0.9f, 0.9f + u.ringTime);
                if (since >= 0 && rf < 1)
                {
                    float bar = Mathf.Lerp(k.letterH, k.letterBottomCards, Ease.InOutSine(Ease.Win(t, 0.9f, 1.0f)));
                    var size = Vector2.Lerp(u.ringFrom, u.ringTo, Ease.OutCubic(rf));
                    ring.rectTransform.anchoredPosition = new Vector2(0, (t < 1.12f ? ground : Mathf.Max(ground, bar)) + u.ringLift + size.y * 0.5f);
                    ring.rectTransform.sizeDelta = size;
                    ring.color = new Color(u.ringColour.r, u.ringColour.g, u.ringColour.b, u.ringAlpha * (1 - Ease.InQuad(rf)));
                }
                else ring.color = new Color(0, 0, 0, 0);

                // the wings: grow from the shield to each neighbour, a dome lights on its card top as they arrive
                foreach (var w in wings)
                {
                    float g = Ease.OutCubic(Ease.Win(t, u.wingGrow.x, u.wingGrow.y));
                    w.Set(g, fade, Ease.Win(t, u.wingGrow.y - 0.04f, u.wingGrow.y));
                }
                // the boss shards: fall, glance off the dome, run along the wing; sparks where they reach the shield
                for (int i = 0; i < hits.Count; i++)
                {
                    var (r, side, done) = hits[i];
                    r.Set(t, fade);
                    if (!done && t >= r.ArriveAt)
                    {
                        hits[i] = (r, side, true);
                        var m = Fx.Sparks(u.goldHot, u.goldTrim); m.count = u.shardSparks; m.sizeMin = u.shardSparkSizeMin; m.sizeMax = u.shardSparkSizeMax; m.intensity = 1f; m.additive = false;
                        Fx.Emit(FxLayer.Impact, shieldCentre, m);
                    }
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
