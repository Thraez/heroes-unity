using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Thorne's band (build plan A): slow sap and a few leaves, leaves spiral into the acorn, he sinks, lifts his fists and
    /// slams them down in two frames. The slab starts at his fist, so there is no hand-off.
    /// </summary>
    public sealed class ThorneBand : HeroBand
    {
        public override string Slug => "thorne-mossback";

        public override void Drift(CineShot s)
        {
            if (s.Fast) return;
            var k = Tuning<ShieldTuning>.I; float until = Tuning<HeroBandTuning>.I.driftEnd;
            s.Drift(Recipe(k.sapDrift), until);
            if (!s.Calm) s.Drift(Recipe(k.leafDrift), until);
        }

        // with Reduced motion the runes and the acorn brighten (Shield.Begin) and nothing is pulled in
        public override void PropTrail(CineShot s)
        {
            if (s.Calm) return;
            var k = Tuning<ShieldTuning>.I;
            var b = KindsBKit.Burst(k.acornPull); b.orbit = k.acornSwirl;
            s.Gather(s.PropLayer, "acorn", b, k.acornRadius, 0.5f);
        }

        public override void HandOff(CineShot s) { }

        public override BandPose Pose(CineShot s)
        {
            var l = s.look; if (l == null) return BandPose.Rest;
            float sink = Ease.InOutSine(s.Win(0.2f, 0.46f)), raise = Ease.InOutSine(s.Win(0.5f, 0.57f)), drop = s.posed ? 0 : s.Win(Shield.FistsFrom, Shield.FistsDown);   // with painted poses the figure in the row brings them down
            float side = s.figureRight ? 1 : -1;
            return new BandPose
            {
                move = new Vector2(0, 2 * Mathf.Sin(s.clock * 2f) * (1 - drop) - l.crouch * sink * (1 - raise)) + l.lunge * drop,
                lean = side * (l.leanForward * drop - l.leanBack * sink * (1 - drop)),
                scale = 1,
            };
        }
    }

    /// <summary>
    /// shield (Thorne Mossback, Bark Ward). Build plan A, 15 Dec.
    /// Wind-up: his acorn and the two forearm runes kindle green while leaves spiral into the acorn (<see cref="ThorneBand"/>).
    /// Release: his fists come down (0.58 to 0.60) and the band jolts; dust and bark jump at his feet on the ledge (0.68). One
    /// root runs each way along the ledge from him with dirt at its front, over the painted ward ground, and a bark slab (cut from the top arc of his painted ring)
    /// leaves his fist at 0.64 and spins to the boss with a trail of leaves.
    /// Impact (0.9): the slab breaks on the boss: one wedge of force turned the way it flew, heavy bark pieces, slow leaves,
    /// and the boss gives way and comes back slowly. The painted bark ring slams shut behind the row and the wards lock, out
    /// from Thorne: a sap rim, a leaf on the hp bar, chips and leaves from one system for the whole row, and a small dip of
    /// each figure, with a ridge of bark up in front of each. After: a few leaves settle on the ledge, and a thin frame fades into each card's own shield outline.
    /// Fast effects: fists, slab, hit and locks, with no pollen and no settling leaves. Reduced motion: the runes brighten,
    /// the path to the boss is a line that brightens, and the wards fade in from Thorne outward.
    /// </summary>
    public sealed class Shield : AbilityFx
    {
        public override string Kind => "shield";

        readonly List<int> warded = new List<int>();
        Vector2 slabAt, slabDir = Vector2.up;

        /// <summary>Story times his fists start down and land: two frames at full length.</summary>
        public const float FistsFrom = 0.58f, FistsDown = 0.60f;

        float LockT(CineShot s, int slot, ShieldTuning k) => k.lockAt + (s.Calm ? k.calmStagger : k.lockStagger) * Mathf.Abs(slot - s.slot);

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var k = Tuning<ShieldTuning>.I;
            var host = s.charImg;
            Color moss = k.moss, sap = k.sap;
            void Kindle(string prop, float size, float delay, float intensity)
            {
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(moss, 0), FxMat.Add(intensity), 9f, (it, p) =>
                {
                    if (host == null) return;
                    it.rt.anchoredPosition = s.Prop(prop);
                    float grow = Ease.OutCubic(s.Win(0.1f + delay, 0.5f));
                    float throb = s.Calm ? 1 : 1 + 0.1f * Mathf.Sin(s.t * 22f + delay * 10) * grow;
                    float fade = 1 - (s.posed ? s.Win(s.BandShut.x, s.BandShut.y) : s.Win(0.58f, 0.63f));
                    it.rt.sizeDelta = Vector2.one * (s.Calm ? 40 + size : 40 + size * grow) * throb;
                    it.img.color = Fx.Hdr(Color.Lerp(moss, sap, grow * 0.6f), fade * grow);
                }, 0, true));
            }
            Kindle("rune-left", 220, 0.04f, 2.2f);
            Kindle("rune-right", 220, 0.08f, 2.2f);
            Kindle("acorn", 320, 0f, 3.2f);
        }

        public override void Tick(CineShot s)
        {
            var g = s.G;
            var k = Tuning<ShieldTuning>.I;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, k.forest, s.Win(0.12f, 0.45f));
            if (s.At(0.32f, "pulse"))
                for (int i = 0; i < g.team.Length; i++)
                    if (KindsBKit.Standing(g, i)) { s.Own(KindsBKit.CardFrame(i, k.moss, 0.35f, 2.2f, 6, 0.03f * Mathf.Abs(i - s.slot))); s.fx.CardGlow(i, 0.4f); }

            if (s.At(s.posed ? Tuning<ShieldTuning>.I.slabFrom : FistsDown, "fists") && !s.Calm) s.S.Shake(1, Vector2.down);
            if (s.At(k.dustAt, "dust") && !s.Calm) Dust(s, k);
            if (s.bandContent != null && !s.Calm)
            {
                // the band jolts once as the fists land
                float q = Ease.Win(s.t, FistsDown, FistsDown + 0.07f);
                s.bandContent.anchoredPosition = new Vector2(0, q <= 0 || q >= 1 ? 0 : -k.bandJolt * Mathf.Cos(q * Mathf.PI * 2.5f) * (1 - q));
            }
            if (s.At(0.62f, "release"))
            {
                // build order is draw order: the ward ring at the back, the roots along the ledge, then the slab
                for (int i = 0; i < g.team.Length; i++) if (KindsBKit.Standing(g, i)) warded.Add(i);
                float lastLock = k.lockAt;
                foreach (int i in warded) lastLock = Mathf.Max(lastLock, LockT(s, i, k));
                s.Own(ShieldSig.Ward(s, s.art != null ? s.art.fx : null, k, lastLock));
                if (k.barkFrame) foreach (int i in warded) BuildFrame(s, i, k);
                Ground(s, k);
                if (!s.Calm) LedgeRoots(s, k);
                foreach (int i in warded) Ridge(s, i, k);
            }
            if (s.At(k.slabFrom, "slab"))
            {
                if (s.Calm) KindsBKit.PathLine(s, s.Launch, s.Boss, k.moss, k.slabFrom, k.lockAt, k.calmLine); else BuildSlab(s, k);
            }

            // each card locks on its own beat, out from Thorne
            foreach (int i in warded)
                if (s.t >= LockT(s, i, k) && s.Once("lock" + i)) LockBurst(s, i, k);

            if (!s.Calm && warded.Count > 0 && s.At(k.lockAt, "locks")) LockBits(s, k);
            // roots break out of the ledge where the two runners end, behind the heroes
            if (!s.Calm && s.At(k.rootsDone, "roots up"))
                foreach (float end in new[] { k.rootMargin, s.S.size.x - k.rootMargin })
                {
                    var foot = HeroesFx.CardFeet(s.slot); if (Mathf.Abs(end - foot.x) < 120) continue;
                    HeroHits.Sheet(HeroHits.Looks.thorneRoots, new Vector2(Mathf.Lerp(foot.x, end, 0.8f), foot.y), default, s.fx, end < foot.x ? 0 : 0.06f, 1, end < foot.x);
                }
            if (s.full && !s.Calm && s.At(k.settleAt, "settle"))
            {
                var b = KindsBKit.Burst(k.settleLeaves); b.box = new Vector2(s.S.size.x - 140, 60); b.fadeIn = 0.15f; b.shrink = false; b.noise = k.settleLeaves.wobble;
                Fx.Emit(FxLayer.Impact, new Vector2(s.S.size.x / 2, HeroesFx.CardFeet(0).y + k.settleHeight), s.Ruled(b));   // it outlives the shot
            }
            if (s.At(k.afterAt, "after"))
                foreach (int i in warded) if (KindsBKit.Standing(g, i)) ShieldSig.AfterFrame(i, k);
        }

        /// <summary>The blow reaches the ledge: two puffs of dust at his feet in the row and bark that jumps from both.</summary>
        static void Dust(CineShot s, ShieldTuning k)
        {
            var foot = HeroesFx.CardFeet(s.slot); var side = new Vector2(k.dustSide, k.fistDust.y * 0.15f);
            var at = new List<Vector2> { foot + new Vector2(-side.x, side.y), foot + side };
            for (int i = 0; i < at.Count; i++)
            {
                if (s.Own(ElementFx.Dust(at[i] - Vector2.up * side.y, k.dustFlip.x * (i == 0 ? 1 : 0.9f), k.dust, k.dustFlip.y * (i == 0 ? 1 : 0.9f), i == 0, k.dustFlip.x * 0.12f)) != null) continue;
                var sp = FxArt.Or("fx-dust", i, FxShape.Smoke, out _); var p0 = at[i]; var size = k.fistDust; float flip = i == 0 ? 1 : -1;
                s.Own(s.S.Sprite(FxLayer.Impact, sp, p0, size * 0.5f, Fx.Hdr(k.dust, 0), FxMat.Alpha(), k.fistDustLife, (it, p) =>
                {
                    it.rt.sizeDelta = size * (0.5f + 0.5f * Ease.OutCubic(p));
                    it.rt.localScale = new Vector3(flip, 1, 1);
                    it.rt.anchoredPosition = p0 + new Vector2(0, size.y * 0.18f * Ease.OutCubic(p));
                    it.img.color = Fx.Hdr(k.dust, k.dust.a * (1 - Ease.InQuad(Ease.Win(p, 0.2f, 1))));
                }, 0, true));
            }
            s.EmitAt(FxLayer.Impact, at, Bark(k.fistBark, k, 2000));
        }

        /// <summary>The painted ring of roots and runes on the ledge, behind every figure: it spreads out from his feet with the
        /// roots and fades with them. Nothing without the file (the ward's own soft glow stands in).</summary>
        static void Ground(CineShot s, ShieldTuning k)
        {
            var sp = FxArt.Pick("grove-ward-ground"); if (sp == null) return;
            float thin = 1 / FxArt.Aspect("grove-ward-ground"); var foot = HeroesFx.CardFeet(s.slot); var mid = new Vector2(s.S.size.x / 2, foot.y);
            var it0 = s.Own(s.S.Sprite(FxLayer.Impact, sp, foot, Vector2.one, new Color(1, 1, 1, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float g = s.Win(0.62f, k.rootsDone), open = s.Calm ? 1 : Ease.OutCubic(g), wide = k.groundWide * (0.3f + 0.7f * open);
                float tall = wide * thin * k.groundFlat;
                it.rt.anchoredPosition = Vector2.Lerp(foot, mid, open) + new Vector2(0, tall * 0.45f); it.rt.sizeDelta = new Vector2(wide, tall);   // its front edge on the ledge, nothing over the names or the board
                it.img.color = new Color(1, 1, 1, k.groundAlpha * Mathf.Min(1, g * 4) * (1 - s.Win(k.fadeFrom, k.fadeTo)));
            }, 0, true));
            ShieldSig.UnderFigures(it0);
        }

        /// <summary>A ridge of bark comes up out of the ledge in front of hero i as its ward locks. It stands on the ledge, so it
        /// covers the hips and never the name strip under it, and its top is held under the hero's face.</summary>
        void Ridge(CineShot s, int i, ShieldTuning k)
        {
            var sp = FxArt.Pick("grove-bark-ridge"); if (sp == null) return;
            var foot = HeroesFx.CardFeet(i); float thin = 1 / FxArt.Aspect("grove-bark-ridge"), lockT = LockT(s, i, k);
            var size = new Vector2(k.ridgeWide, Mathf.Min(k.ridgeWide * thin, (HeroesFx.CardHead(i).y - foot.y) * 0.6f)); float flip = i % 2 == 0 ? 1 : -1;
            var it0 = s.Own(s.S.Sprite(FxLayer.Impact, sp, foot, size, new Color(1, 1, 1, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float g = s.Win(lockT - k.ridgeRise, lockT), up = s.Calm ? 1 : Mathf.Max(0.01f, Ease.OutBack(g, 1.6f));
                it.rt.localScale = new Vector3(flip, up, 1);
                it.img.color = new Color(1, 1, 1, (s.Calm ? g : Mathf.Min(1, g * 5)) * (1 - s.Win(k.fadeFrom, k.fadeTo)));
            }, 0, true));
            it0.rt.pivot = new Vector2(0.5f, 0);
        }

        /// <summary>Bark pieces: the painted ward chips, else the colossus's bark, else drawn shards.</summary>
        static FxBurst Bark(HeroBandTuning.Motes m, ShieldTuning k, float gravity)
        {
            var b = KindsBKit.Burst(m, gravity);
            b.shape = FxShape.Shard; b.additive = false; b.shrink = false; b.Cols(k.bark, k.barkLit);
            return b.Art(FxArt.Usable("grove-ward-chip") ? "grove-ward-chip" : "colossus-debris", 1f, 1.4f);
        }

        /// <summary>Two roots run out from Thorne along the ledge, one each way, with dirt thrown up at both fronts by one emitter.</summary>
        void LedgeRoots(CineShot s, ShieldTuning k)
        {
            var foot = HeroesFx.CardFeet(s.slot); float w = s.S.size.x, y = foot.y + k.rootLift;
            var ctrl = new List<Vector2[]>();
            foreach (float end in new[] { k.rootMargin, w - k.rootMargin })
            {
                float d = end - foot.x; if (Mathf.Abs(d) < 120) continue;   // he stands at that end
                ctrl.Add(new[] { new Vector2(foot.x, y), new Vector2(foot.x + d * 0.3f, y + k.rootWave), new Vector2(foot.x + d * 0.7f, y - k.rootWave * 0.5f), new Vector2(end, y + k.rootWave * 0.6f) });
            }
            if (ctrl.Count == 0) return;
            var grp = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            ShieldSig.UnderFigures(grp);
            var roots = ShieldSig.Roots.Build(grp.rt, ctrl, k);
            var grow = new float[ctrl.Count]; float t0 = 0.62f, t1 = k.rootsDone;
            roots.Set(grow, 0, k.tipLeaf);
            grp.tick = (it, p) =>
            {
                for (int j = 0; j < grow.Length; j++) grow[j] = s.Win(t0, t1);
                roots.Set(grow, 1 - s.Win(k.fadeFrom, k.fadeTo), k.tipLeaf);
            };
            int turn = 0;
            var dirt = HeroBand.Recipe(k.rootDirt); dirt.shape = FxShape.Dot; dirt.additive = false; dirt.gravity = 1100; dirt.shrink = false; dirt.fadeIn = 0; dirt.Cols(k.bark, k.barkLit);
            s.Trail(FxLayer.Impact, () =>
            {
                var q = ctrl[turn++ % ctrl.Count]; float u = s.Win(t0, t1), v = 1 - u;
                return v * v * v * q[0] + 3 * v * v * u * q[1] + 3 * v * u * u * q[2] + u * u * u * q[3];
            }, dirt, t1);
        }

        /// <summary>
        /// The bark frame round one card: bottom, left, right and top close one after another, <c>frameSide</c> seconds
        /// each, the last side landing on the card's lock. At the lock the strips swell and take the sap tint, which fades.
        /// </summary>
        void BuildFrame(CineShot s, int slot, ShieldTuning k)
        {
            var c = HeroesFx.Card(slot);
            float lockT = LockT(s, slot, k), side = Mathf.Max(0.001f, k.frameSide);
            var grp = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            var frame = ShieldSig.Frame.Build(grp.rt, c, k, slot);
            frame.Set(0, 0, 0, 0, 1, 0, Fx.Hdr(k.coverTint, 0));
            float t0 = lockT - 4 * side;
            grp.tick = (it, p) =>
            {
                float G(int i) => Ease.OutQuad(s.Win(t0 + i * side, t0 + (i + 1) * side));
                float since = s.t - lockT;
                float swell = since >= 0 ? 1 + k.lockPunch * (1 - Ease.OutCubic(Ease.Win(since, 0, k.lockSnap))) : 1;
                float heat = since >= 0 ? 1 - Ease.OutQuad(Ease.Win(since, 0, k.hotFade)) : 0;
                float a = 1 - s.Win(k.fadeFrom, k.fadeTo);
                frame.Set(G(0), G(1), G(2), G(3), swell, a, Fx.Hdr(k.coverTint, k.coverAlpha * heat * a));
            };
        }

        /// <summary>
        /// The bark slab Thorne throws at the boss: cut from the top arc of his painted ring (or a jagged bark chunk), it
        /// leaves the fist his figure in the row holds up (CineShot.Launch) on <c>slabFrom</c>, spins at <c>slabSpin</c> degrees a second with one trail of
        /// leaves behind it, and lands on the impact.
        /// </summary>
        void BuildSlab(CineShot s, ShieldTuning k)
        {
            var p0 = s.Launch; p0.y = Mathf.Max(p0.y, HeroesFx.CardFeet(s.slot).y + k.slabAboveLedge);
            float side = p0.x < s.Boss.x ? -1 : 1;
            float t0 = k.slabFrom, t1 = k.lockAt;
            slabAt = p0;
            s.Trail(FxLayer.Impact, () => slabAt, HeroBand.Recipe(k.slabTrailLeaves), t1);
            var grp = s.Own(s.S.Group(FxLayer.Impact, p0, 9f, null, 0, true));
            var halo = KindsBKit.Child(grp.rt, FxShape.Glow, Vector2.zero, k.slabSize * 1.5f, Fx.Hdr(k.moss, 0), FxMat.Add(1.2f));
            var spinner = new GameObject("spin", typeof(RectTransform));
            var srt = (RectTransform)spinner.transform; srt.SetParent(grp.rt, false); srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f); srt.sizeDelta = Vector2.zero;
            var slab = ShieldSig.Slab(srt, s.art != null ? s.art.fx : null, k);
            Vector2 Path(float e, out Vector2 dir)
            {
                var p2 = s.Boss + new Vector2(0, -40);
                var p1 = (p0 + p2) * 0.5f + new Vector2(side * k.slabArc, 120);
                float v = 1 - e;
                dir = 2 * v * (p1 - p0) + 2 * e * (p2 - p1);
                return v * v * p0 + 2 * v * e * p1 + e * e * p2;
            }
            grp.tick = (it, p) =>
            {
                float u = s.Win(t0, t1);
                if (s.impacted || u >= 1 || s.t < t0)
                {
                    slab.color = new Color(1, 1, 1, 0); halo.color = Fx.Hdr(k.moss, 0);
                    return;
                }
                float e = u * u * 0.55f + u * 0.45f;
                var pos = Path(e, out slabDir);
                it.rt.anchoredPosition = slabAt = pos;
                srt.localRotation = Quaternion.Euler(0, 0, side * -k.slabSpin * (s.t - t0));
                srt.localScale = Vector3.one * (0.85f + k.slabGrow * e);
                float a = Mathf.Min(1, u * 8);
                slab.color = new Color(1, 1, 1, a);
                halo.color = Fx.Hdr(k.moss, 0.35f * a);
            };
        }

        /// <summary>One card's ward locks: a sap rim round the figure, a leaf on its hp bar and a small dip of the figure.</summary>
        void LockBurst(CineShot s, int i, ShieldTuning k)
        {
            // one rim of light a hero: with the bark frame the short silhouette flash, without it the sap rim below
            if (k.barkFrame) s.Own(KindsBKit.CardFrame(i, k.coverTint, 0.6f, 1.2f, 4));
            if (!k.barkFrame && s.fx != null)
            {
                // the ward locks as a soft sap rim round the hero's own figure, and a leaf badge with the amount on the hp bar
                s.fx.FigureGlow(i, k.rimColour, k.rimLife, p => Ease.Win(p, 0, 0.12f) * (1 - Ease.InQuad(Ease.Win(p, 0.6f, 1))), k.rimScale, true, true, 1.1f);   // added light: painted flat it was a green cut-out behind everyone
                var hero = s.G != null && i < s.G.team.Length ? s.G.team[i] : null;
                ShieldSig.Badge(i, hero != null ? hero.Shield : 0, hero != null ? hero.Max : 0, k);
            }
            s.fx.Nudge(i, new Vector2(0, -k.lockDip.x), k.lockDip.y);
            s.fx.CardGlow(i, 0.5f);
        }

        /// <summary>Chips and leaves off every ward as it locks: two systems for the whole row. They leave from the hips and
        /// fall, so nothing crosses a face or a name.</summary>
        void LockBits(CineShot s, ShieldTuning k)
        {
            var at = new List<Vector2>(); foreach (int i in warded) at.Add(Vector2.Lerp(HeroesFx.CardFeet(i), HeroesFx.Card(i), 0.4f));
            var chips = Bark(k.lockBark, k, 1500); chips.radius = 50;
            var leaves = KindsBKit.Burst(k.lockLeaf, 500); leaves.radius = 50; leaves.shrink = false;
            // one swirl of leaves round every warded hero, low so it stays off the faces; the single leaves are half as many then
            bool swirls = false; int n = 0;
            foreach (int i in warded)
            {
                var it0 = Fx.Flip(FxLayer.Impact, "flip-leaf-swirl", HeroesFx.CardFeet(i), k.lockSwirl.x * (n % 2 == 0 ? 1 : 0.9f), k.lockSwirl.y * (s.Fast ? 0.7f : 1), new Color(1, 1, 1, k.lockSwirl.z), 0, 1f, 0.03f * n, true);
                if (it0 == null) break;
                it0.rt.pivot = new Vector2(0.5f, 0.12f); it0.rt.localScale = new Vector3(n % 2 == 0 ? 1 : -1, 1, 1); swirls = true; n++;
            }
            if (swirls) leaves.count = Mathf.Max(1, leaves.count / 2);
            s.EmitAt(FxLayer.Impact, at, chips); s.EmitAt(FxLayer.Impact, at, leaves);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var k = Tuning<ShieldTuning>.I;
            // the boss: the thrown bark slab breaks on it, a light hit
            var at = s.Boss;
            // one frame that only darkens a little and leaves the boss itself drawn: the heroes are who this is for
            Fx.ImpactFrame(k.forest, at, k.sap, s.BossTargets, 1, false, k.frameFill, kit: true, silhouette: false);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); if (!s.Calm) s.S.Punch(at, 0.6f); s.S.PostPulse(0.6f);
            var dir = s.Calm ? at - s.Launch : slabDir;
            // one shape says where it hit and from which side; the pieces carry the weight
            if (!HeroHits.Play(HeroHits.Looks.thorne, at, dir)) KindsBKit.Contact(s, "fx-contact-wedge", 0, 1, at - dir.normalized * k.contactBack, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, k.contactSize, k.sap, k.contactLife, k.contactBright, k.contactHold);
            KindsBKit.PushBoss(s, dir, k.bossPush, k.bossPushBack);
            var bark = Bark(k.hitBark, k, 2200); bark.radius = 70;
            Fx.Emit(FxLayer.Impact, at, s.Ruled(bark));
            var leaves = KindsBKit.Burst(k.hitLeaves, 260); leaves.radius = 90; leaves.drag = 0.05f; leaves.shrink = false;
            Fx.Emit(FxLayer.Impact, at, s.Ruled(leaves));
        }

        public override float ResultShotDelay => 0.15f;
    }
}
