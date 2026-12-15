using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// siphon (Pell Shoreling, Siphon), part 10 payoff.
    /// Wind-up (in the cut-in band): a thread of water drops beads up at the reed pipe and wavers out toward the boss.
    /// Release (0.62): a reed pipe stands over Pell's card and jabs; a solid blue water jet (48 px across, a light core,
    /// foam flecks running along it every 60 px and a foam head) runs from the pipe and reaches the boss chest at 0.83,
    /// where it holds until the hit.
    /// Impact (0.9): IF 1 in navy with water strokes, S5, H2. The jet drains into the boss, which throws up a water crown:
    /// teardrop drops fanned up and out under gravity and one flat ring, all kept above the label band under the boss.
    /// Green life motes pull into the wound.
    /// Result: after the crown (0.2 s), one twisting ribbon per standing hero flows from the boss's feet to that card, water
    /// blue at the boss turning life green at the card, with bright motes running down it; each lands just above its card,
    /// the card gets a soft green inner glow, small life drops rise up its sides and the heal number pops on a dark backing
    /// (the shown bar is held until then). The ribbons run on real time and outlive the shot, so they play in full in the
    /// fast cutscene too. Everything is alpha blended in the element's colours; only the pipe glow is additive, near 1.
    /// </summary>
    public sealed class Siphon : AbilityFx
    {
        public override string Kind => "siphon";
        Vector2 headPos;
        bool headOn;

        static Vector2 Curve(Vector2 a, Vector2 b, float bend, float u)
        {
            var mid = (a + b) / 2 + Vector2.Perpendicular((b - a).normalized) * bend;
            return Vector2.Lerp(Vector2.Lerp(a, mid, u), Vector2.Lerp(mid, b, u), u);
        }

        /// <summary>Accelerating travel: slow off the pipe, fast into the boss.</summary>
        static float Travel(float w) => Ease.InQuad(w) * 0.5f + w * 0.5f;

        /// <summary>Where the wind-up thread starts: the painted pipe on the char plate, or the middle of the sigil.</summary>
        static Vector2 ThreadFrom(CineShot s, SiphonTuning u)
        {
            if (s.charImg == null) return s.CardTop;
            bool painted = s.art != null && s.art.@char != null;
            return s.ToPlay(s.charImg, painted ? u.pipe : Vector2.zero);
        }

        static Vector2 ReedDir(CineShot s, SiphonTuning u)
        {
            var foot = s.CardTop + u.reedBase;
            var d = s.Boss + u.jetHit - foot;
            return d.sqrMagnitude > 1 ? d.normalized : Vector2.up;
        }

        static Vector2 Mouth(CineShot s, SiphonTuning u, float jab)
        {
            var dir = ReedDir(s, u);
            return s.CardTop + u.reedBase + dir * (u.reedSize.y + jab);
        }

        static float Jab(CineShot s, SiphonTuning u) => u.reedJab * Ease.Bump(Ease.Win(s.t, 0.6f, 0.72f), 0.3f);

        public override void Begin(CineShot s)
        {
            var u = Tuning<SiphonTuning>.I;
            BuildThread(s, u);
            BuildReed(s, u);
            BuildJet(s, u);
        }

        /// <summary>The wind-up: a chain of water drops that grows out of the pipe toward the boss, wavering like a stream.</summary>
        void BuildThread(CineShot s, SiphonTuning u)
        {
            int count = Mathf.Max(2, u.beads);
            for (int i = 0; i < count; i++)
            {
                int n = i; float along = (float)i / (count - 1);
                s.Own(s.S.Sprite(FxLayer.CineFront, SiphonSig.Drop, Vector2.zero, Vector2.one * 30, Fx.Hdr(u.water, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    var a = ThreadFrom(s, u);
                    var b = s.Boss;
                    float reach = u.windupReach * Ease.OutCubic(s.Win(0.18f, 0.58f));
                    float show = reach > 0.01f ? 1 : 0;
                    float fade = 1 - Ease.Win(s.t, 0.62f, 0.68f);   // the jet takes over at the release
                    float wave = Mathf.Sin(s.t * 18f - n * 0.8f) * u.waveAmp * (1 - along * 0.5f);
                    float w = along * reach;
                    var pos = Curve(a, b, u.bend + wave, w);
                    var ahead = Curve(a, b, u.bend + wave, w + 0.02f);
                    it.rt.anchoredPosition = pos;
                    // the tip trails, pointing back at the pipe
                    it.rt.localRotation = Quaternion.Euler(0, 0, SiphonSig.Angle(pos - ahead) - 90);
                    float twinkle = 0.7f + 0.3f * Mathf.Sin(s.t * 25f + n);
                    float sz = u.beadSizeBase + u.beadSizeTwinkle * twinkle;
                    it.rt.sizeDelta = new Vector2(sz * 0.75f, sz);
                    it.img.color = Fx.Hdr(Color.Lerp(u.water, u.foam, twinkle * 0.35f), u.beadAlpha * show * fade);
                }, 0, true));
            }
        }

        /// <summary>Pell's reed pipe standing over his card, pointed at the boss; it pops in at the release and jabs.</summary>
        void BuildReed(CineShot s, SiphonTuning u)
        {
            float rIn = u.reedIn, rOut = u.reedOut; Color col = u.reedColour; Vector2 size = u.reedSize;
            // the painted reed pipe (mouthpiece at the top), white tint, its own width for the height
            var art = FxArt.Get("prop-reed");
            if (art != null) { col = Color.white; size = new Vector2(size.y * art.rect.width / Mathf.Max(1f, art.rect.height), size.y); }
            s.Own(s.S.Sprite(FxLayer.Impact, art != null ? art : SiphonSig.Reed, s.CardTop, size, Fx.Hdr(col, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                var dir = ReedDir(s, u);
                float jab = Jab(s, u);
                float pop = Ease.OutBack(Ease.Win(s.t, rIn, rIn + 0.06f), 2f);
                float a = Ease.Win(s.t, rIn, rIn + 0.03f) * (1 - Ease.Win(s.t, rOut - 0.06f, rOut));
                it.rt.anchoredPosition = s.CardTop + u.reedBase + dir * (size.y * 0.5f + jab);
                it.rt.localRotation = Quaternion.Euler(0, 0, SiphonSig.Angle(dir) - 90);
                it.rt.localScale = Vector3.one * Mathf.Max(0.01f, pop);
                it.img.color = Fx.Hdr(col, a);
            }, 0, true));
        }

        /// <summary>
        /// The water jet as one continuous strip from the pipe's mouth to the boss, driven by the timeline: the head leaves
        /// at jetAt, reaches the boss chest at jetArrive and holds there until the hit; after the hit the tail drains into the
        /// boss by jetDrained. A light core runs down its middle, foam flecks run along it toward the boss and a foam head
        /// leads it. After the hit it dims inside the label band so the labels read.
        /// </summary>
        void BuildJet(CineShot s, SiphonTuning u)
        {
            int n = Mathf.Max(4, u.jetSegments);
            var g = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            SiphonSig.Anchor(g.rt);
            var body = SiphonSig.NewStrip(g.rt, FxMat.Alpha(), n);
            var core = SiphonSig.NewStrip(g.rt, FxMat.Alpha(), n);
            float gap = Mathf.Max(10, u.fleckGap);
            int nf = Mathf.Clamp(Mathf.CeilToInt(1800 / gap) + 2, 1, 64);
            var flecks = new UnityEngine.UI.Image[nf];
            for (int k = 0; k < nf; k++) flecks[k] = SiphonSig.Part(g.rt, FxTex.Get(FxShape.Dot), Vector2.zero, u.fleckSize, Color.clear, FxMat.Alpha());
            var head = SiphonSig.Part(g.rt, SiphonSig.Foam, Vector2.zero, Vector2.one * u.foamHeadSize, Color.clear, FxMat.Alpha());
            var pts = new Vector2[n]; var cum = new float[n];
            float side = s.slot <= 2 ? 1 : -1;
            g.tick = (it, p) =>
            {
                float t = s.t;
                float hp = t < u.jetAt ? 0 : s.impacted ? 1 : Travel(Ease.Win(t, u.jetAt, Mathf.Min(u.jetArrive, 0.9f)));
                float tp = s.impacted ? Ease.InQuad(Ease.Win(t, s.impactAt + u.jetHold, u.jetDrained)) : 0;
                float fade = 1 - Ease.Win(t, u.jetDrained - 0.03f, u.jetDrained + 0.02f);
                if (hp <= 0.001f || fade <= 0 || tp >= 0.999f)
                {
                    body.count = core.count = 0; body.SetVerticesDirty(); core.SetVerticesDirty();
                    foreach (var f in flecks) f.color = Color.clear;
                    head.color = Color.clear; headOn = false;
                    return;
                }
                var a = Mouth(s, u, Jab(s, u));
                var c = s.Boss + u.jetHit;
                var mid = (a + c) * 0.5f + Vector2.Perpendicular((c - a).normalized) * u.jetBow * side;
                for (int i = 0; i < n; i++)
                {
                    float f = (float)i / (n - 1);
                    float w = Mathf.Lerp(tp, hp, f);
                    var pos = SiphonSig.Bez(a, mid, c, w);
                    pts[i] = pos; cum[i] = i == 0 ? 0 : cum[i - 1] + Vector2.Distance(pts[i - 1], pos);
                    float wob = 1 + u.jetWobble * Mathf.Sin(w * 26f - t * 60f);
                    float cap = Mathf.Sin(Mathf.Clamp01((n - 1 - i + 0.5f) / 3f) * Mathf.PI * 0.5f);   // round head under the foam
                    float band = s.impacted ? Band(pos.y, u.textBand, u.jetBandAlpha) : 1;
                    body.Set(i, pos, u.jetBodyWidth * wob * cap, Fx.Hdr(u.jetEdge, u.jetAlpha * fade * band));
                    core.Set(i, pos, u.jetCoreWidth * wob * cap, Fx.Hdr(u.jetCoreColour, u.jetCoreAlpha * fade * band * (0.5f + 0.5f * f)));
                }
                body.count = core.count = n; body.SetVerticesDirty(); core.SetVerticesDirty();

                // foam flecks every fleckGap px, running toward the boss; none under the foam head
                float total = cum[n - 1], end = total - (s.impacted ? 0 : u.foamHeadSize * 0.5f);
                float off = Mathf.Repeat(t * u.fleckFlow, gap);
                int seg = 0;
                for (int k = 0; k < nf; k++)
                {
                    float d = off + k * gap;
                    if (d > end) { flecks[k].color = Color.clear; continue; }
                    while (seg < n - 2 && cum[seg + 1] < d) seg++;
                    float sl = cum[seg + 1] - cum[seg];
                    var tan = pts[seg + 1] - pts[seg];
                    var fp = Vector2.Lerp(pts[seg], pts[seg + 1], sl > 1e-4f ? (d - cum[seg]) / sl : 0);
                    var nrm = tan.sqrMagnitude > 1e-6f ? Vector2.Perpendicular(tan.normalized) : Vector2.zero;
                    fp += nrm * (k % 2 == 0 ? 1 : -1) * u.jetBodyWidth * 0.15f;
                    flecks[k].rectTransform.anchoredPosition = fp;
                    flecks[k].rectTransform.localRotation = Quaternion.Euler(0, 0, SiphonSig.Angle(tan));
                    float band = s.impacted ? Band(fp.y, u.textBand, u.jetBandAlpha) : 1;
                    flecks[k].color = Fx.Hdr(u.jetFoam, u.fleckAlpha * fade * band);
                }

                // the foam head leads until the hit, then the crown takes over
                var hpos = SiphonSig.Bez(a, mid, c, hp);
                headPos = hpos; headOn = !s.impacted;
                head.rectTransform.anchoredPosition = hpos;
                head.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 240f);
                head.rectTransform.localScale = Vector3.one * (1 + 0.08f * Mathf.Sin(t * 40f));
                head.color = Fx.Hdr(u.jetFoam, s.impacted ? 0 : 0.95f * fade);
            };
        }

        /// <summary>Alpha share for a point at canvas <paramref name="y"/>: <paramref name="inside"/> in the label band, 1 from 15 px outside it.</summary>
        static float Band(float y, Vector2 band, float inside)
        {
            float d = y < band.x ? band.x - y : y > band.y ? y - band.y : 0;
            return Mathf.Lerp(inside, 1, Mathf.Clamp01(d / 15f));
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<SiphonTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.charImg != null && s.At(0.2f, "bead"))
            {
                var at = ThreadFrom(s, u);
                var m = Fx.Motes(u.water, u.foam); m.count = u.moteCount; m.inward = u.moteInward; m.orbit = u.moteOrbit; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax; m.sizeMin = u.moteSizeMin; m.sizeMax = u.moteSizeMax;
                m.additive = false; m.intensity = 1f;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
                s.Own(Fx.Glow(FxLayer.CineFront, at, u.water, u.pipeGlowSize, u.pipeGlowLife, u.pipeGlowIntensity, 0, u.pipeGlowPeak));
            }
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.water * u.vignetteDim, s.Win(0.15f, 0.5f));

            if (s.At(0.62f, "release"))
            {
                // the jab: water bursts from the pipe's mouth
                var mouth = Mouth(s, u, 0);
                Fx.Emit(FxLayer.Impact, mouth, Drops(u.water, u.foam, 10, SiphonSig.Angle(ReedDir(s, u)), 80, 250, 600, 1600, 12, 22, 0.25f, 0.4f));
                s.S.Shake(1, Vector2.up);
            }
            // the jet sheds drops off its head as it flies
            for (int k = 0; k < 7; k++)
                if (headOn && s.At(0.68f + 0.03f * k, "shed" + k))
                    Fx.Emit(FxLayer.Impact, headPos, Drops(u.water, u.foam, u.shedCount, k % 2 == 0 ? 180 : 0, 70, 120, 320, 1400, 10, 20, 0.3f, 0.45f));
        }

        /// <summary>Alpha blended water drops (no bloom), so they keep the water colour on any background.</summary>
        static FxBurst Drops(Color a, Color b, int count, float angle, float arc, float speedMin, float speedMax, float gravity, float sizeMin, float sizeMax, float lifeMin, float lifeMax)
        {
            return new FxBurst
            {
                count = count, angle = angle, arc = arc, speedMin = speedMin, speedMax = speedMax, gravity = gravity, sizeMin = sizeMin, sizeMax = sizeMax,
                lifeMin = lifeMin, lifeMax = lifeMax, shape = FxShape.Dot, stretch = true, stretchScale = 0.04f, additive = false, intensity = 1f,
            }.Cols(a, b);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<SiphonTuning>.I;
            var at = s.Boss + u.jetHit;
            Fx.ImpactFrame(s.shadow, at, u.water, s.BossTargets, 1, kit: true);
            s.S.Shake(5, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(at, 0.9f);
            s.S.PostPulse(0.7f);

            Crown(s, u, at);
            Plate(s, u, at);
            BossNumberBacking(s, u);

            // life is pulled into the wound before the ribbons carry it out; kept above the label band
            var m = Fx.Motes(u.life, u.lifeLight); m.count = u.gatherCount; m.sizeMin = u.gatherSize.x; m.sizeMax = u.gatherSize.y; m.inward = u.gatherReach; m.orbit = u.gatherOrbit;
            m.lifeMin = 0.25f; m.lifeMax = 0.35f; m.additive = false; m.intensity = 1f;
            Fx.Emit(FxLayer.Impact, at + new Vector2(0, u.gatherLift), m);

            // one ribbon of life per standing hero, staggered out from Pell's card
            var g = s.G;
            float k = s.full ? Mathf.Max(0.1f, u.fullStretch) : 1;
            for (int i = 0; i < g.team.Length && i < 5; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                int slot = i;
                float delay = (u.ribbonStart + u.ribbonStagger * Mathf.Abs(slot - s.slot)) * k;
                float travel = Mathf.Max(0.05f, u.ribbonTravel * k), hold = u.ribbonHold * k, retract = Mathf.Max(0.05f, u.ribbonRetract * k);
                var card = HeroesFx.CardTop(slot);
                var from = s.Boss + new Vector2((card.x - 540) * u.ribbonFan, u.ribbonFeetY);
                var to = HeroesFx.Card(slot) + new Vector2(0, u.ribbonLandY);
                // hold the bar (and its + number) until this card's ribbon lands
                if (s.fx != null) s.fx.HoldHero(slot, delay + travel + 0.02f);
                Ribbon(s, u, slot, from, to, delay, travel, hold, retract);
            }
        }

        /// <summary>
        /// The jet bursts on the boss as a water crown: teardrop drops (water body, foam highlight) fanned up and out
        /// over crownArc, slowing as they reach their throw while gravity pulls them down, and one flat ring (a crown seen
        /// from the side) growing and thinning. Nothing goes into the label band: the arc never points down, the ring is
        /// squashed to stay above it, and a drop fades out as it falls toward it. Real time.
        /// </summary>
        static void Crown(CineShot s, SiphonTuning u, Vector2 at)
        {
            int n = Mathf.Max(1, u.crownDrops);
            float life = Mathf.Max(u.crownLife.y, u.ringLife) + 0.05f;
            var g = s.S.Group(FxLayer.Impact, Vector2.zero, life, null, 0, true);
            SiphonSig.Anchor(g.rt);
            int segs = Mathf.Max(12, u.ringSegments);
            var ring = SiphonSig.NewStrip(g.rt, FxMat.Alpha(), segs + 1);
            var dir = new Vector2[n]; var dist = new float[n]; var size = new float[n]; var dl = new float[n];
            var body = new UnityEngine.UI.Image[n]; var lit = new UnityEngine.UI.Image[n];
            for (int q = 0; q < n; q++)
            {
                float ang = Mathf.Lerp(u.crownArc.x, u.crownArc.y, (q + 0.5f) / n) + Fx.Rand(-6, 6);
                dir[q] = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                dist[q] = Fx.Rand(u.crownThrow.x, u.crownThrow.y);
                size[q] = Fx.Rand(u.crownDropSize.x, u.crownDropSize.y);
                dl[q] = Fx.Rand(u.crownLife.x, u.crownLife.y);
                body[q] = SiphonSig.Part(g.rt, SiphonSig.Drop, at, new Vector2(size[q] * 0.75f, size[q]), Color.clear, FxMat.Alpha());
            }
            // highlights after every body, so each draws on top
            for (int q = 0; q < n; q++)
                lit[q] = SiphonSig.Part(g.rt, SiphonSig.Drop, at, new Vector2(size[q] * 0.3f * 0.75f, size[q] * 0.3f), Color.clear, FxMat.Alpha());
            Color bodyC = u.crownBody, litC = u.crownLight, ringC = u.ringColour;
            float outT = Mathf.Max(0.05f, u.crownOut), grav = u.crownGravity, bandTop = u.textBand.y, margin = Mathf.Max(1, u.bandMargin);
            Vector2 rR = u.ringRadius, rT = u.ringThick; float rA = u.ringAlpha, rGrow = Mathf.Max(0.02f, u.ringGrow), rLife = Mathf.Max(0.05f, u.ringLife), squash = u.ringSquash;
            var ringAt = at + new Vector2(0, u.ringLift);
            g.tick = (it, p) =>
            {
                float age = it.age;
                // the ring: grows fast, thins and fades over its life
                float rp = Mathf.Clamp01(age / rLife);
                if (rp >= 1) ring.count = 0;
                else
                {
                    float rr = Mathf.Lerp(rR.x, rR.y, Ease.OutCubic(age / rGrow));
                    float th = Mathf.Lerp(rT.x, rT.y, rp) / 0.75f;   // the strip's soft edge is at half alpha at 0.75 of its width
                    var col = Fx.Hdr(ringC, rA * (1 - rp) * Ease.Win(age, 0, 0.02f));
                    for (int i = 0; i <= segs; i++)
                    {
                        float a = (float)i / segs * Mathf.PI * 2;
                        ring.Set(i, ringAt + new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr * squash), th, col);
                    }
                    ring.count = segs + 1;
                }
                ring.SetVerticesDirty();
                // the drops: thrown out, slowing, falling, tip trailing
                for (int q = 0; q < n; q++)
                {
                    if (age >= dl[q]) { body[q].color = lit[q].color = Color.clear; continue; }
                    float k = Mathf.Clamp01(age / outT), e = 1 - (1 - k) * (1 - k) * (1 - k);
                    float de = k < 1 ? 3 * (1 - k) * (1 - k) / outT : 0;
                    var pos = at + dir[q] * (20 + dist[q] * e) + new Vector2(0, -0.5f * grav * age * age);
                    var vel = dir[q] * dist[q] * de + new Vector2(0, -grav * age);
                    var vd = vel.sqrMagnitude > 1e-4f ? vel.normalized : Vector2.down;
                    var rot = Quaternion.Euler(0, 0, SiphonSig.Angle(-vel) - 90);
                    float a = Ease.Win(age, 0, 0.03f) * (1 - Ease.InQuad(Ease.Win(age, dl[q] * 0.6f, dl[q]))) * Mathf.Clamp01((pos.y - bandTop) / margin);
                    body[q].rectTransform.anchoredPosition = pos; body[q].rectTransform.localRotation = rot;
                    body[q].color = Fx.Hdr(bodyC, 0.95f * a);
                    // the highlight sits on the round body, which leads (the tip trails), a little to one side
                    lit[q].rectTransform.anchoredPosition = pos + vd * size[q] * 0.2f + Vector2.Perpendicular(vd) * size[q] * 0.1f;
                    lit[q].rectTransform.localRotation = rot;
                    lit[q].color = Fx.Hdr(litC, 0.9f * a);
                }
            };
        }

        /// <summary>
        /// A soft navy disc where the big boss number pops (numbers draw on the layer above), following its hold and rise
        /// from DamageNumbersTuning, so the number reads over the crown. Real time.
        /// </summary>
        static void BossNumberBacking(CineShot s, SiphonTuning u)
        {
            var dn = Tuning<DamageNumbersTuning>.I; var bn = dn.bigNumber;
            var at = s.Boss + bn.offset;
            float life = bn.life, rise = bn.rise, hold = Mathf.Max(dn.minHold, life - dn.fadeTime);
            Color col = u.bossBacking; float aMax = u.bossBackingAlpha;
            s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, u.bossBackingSize, Fx.Hdr(col, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float out01 = Mathf.Clamp01((it.age - hold) / Mathf.Max(0.01f, life - hold));
                it.rt.anchoredPosition = at + new Vector2(0, rise * Ease.OutQuad(out01));
                it.img.color = Fx.Hdr(col, aMax * Ease.Win(it.age, 0, 0.04f) * (1 - out01));
            }, 0, true);
        }

        /// <summary>The hero's painted -fx plate, feathered round, swelling over the hit. Only when the hero has one. Real time.</summary>
        static void Plate(CineShot s, SiphonTuning u, Vector2 at)
        {
            var sp = s.art != null ? s.art.fx : null;
            if (sp == null || sp.texture == null) return;
            float life = Mathf.Max(0.1f, u.plateLife), from = u.plateFrom, aMax = u.plateAlpha;
            var g = s.S.Group(FxLayer.Impact, at, life, null, 0, true);
            var pl = SiphonSig.NewPlate(g.rt, sp, u.plateWidth, u.plateFull, FxMat.Alpha());
            // drawn first in the group's layer order is not guaranteed, so put it under the crown by sibling order
            g.rt.SetAsFirstSibling();
            g.tick = (it, p) =>
            {
                it.rt.localScale = Vector3.one * Mathf.Lerp(from, 1f, Ease.OutCubic(Ease.Win(p, 0, 0.3f)));
                pl.color = new Color(1, 1, 1, aMax * Ease.Win(p, 0, 0.08f) * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
            };
        }

        /// <summary>
        /// One ribbon of life from the boss to a card: a continuous strip whose head runs down a bowed curve, twisting as it
        /// flows, water blue at the boss shading to life green at the card, with a light core and bright motes running
        /// down it from the boss to the card. Inside the label band it drops to ribbonBandAlpha. After it lands it holds,
        /// then the tail pours down into the card. Real time, not owned by the shot.
        /// </summary>
        static void Ribbon(CineShot s, SiphonTuning u, int slot, Vector2 from, Vector2 to, float delay, float travel, float hold, float retract)
        {
            var S = s.S;
            int n = Mathf.Max(4, u.ribbonSegments);
            float side = to.x < from.x - 1 ? -1 : to.x > from.x + 1 ? 1 : (slot % 2 == 0 ? -1 : 1);
            var mid = (from + to) * 0.5f + new Vector2(side * u.ribbonBow, 0);
            float life = travel + hold + retract;
            float phase = slot * 1.7f;
            var g = S.Group(FxLayer.Impact, Vector2.zero, life, null, delay, true);
            SiphonSig.Anchor(g.rt);
            var body = SiphonSig.NewStrip(g.rt, FxMat.Alpha(), n);
            var core = SiphonSig.NewStrip(g.rt, FxMat.Alpha(), n);
            int nb = Mathf.Max(0, u.ribbonMotes);
            var halos = new UnityEngine.UI.Image[nb]; var motes = new UnityEngine.UI.Image[nb];
            for (int b = 0; b < nb; b++) halos[b] = SiphonSig.Part(g.rt, FxTex.Get(FxShape.Glow), from, Vector2.one * u.ribbonMoteHalo, Color.clear, FxMat.Alpha());
            for (int b = 0; b < nb; b++) motes[b] = SiphonSig.Part(g.rt, FxTex.Get(FxShape.Dot), from, Vector2.one * u.ribbonMoteSize, Color.clear, FxMat.Alpha());
            Color water = u.water, lifeC = u.life, foam = u.foam, lifeLight = u.lifeLight, moteC = u.ribbonMoteColour;
            float width = u.ribbonWidth, tailW = u.ribbonTail, twist = u.ribbonTwist, flow = u.ribbonFlow, wave = u.ribbonWave;
            float alpha = u.ribbonAlpha, coreK = u.ribbonCore, coreA = u.ribbonCoreAlpha, trip = Mathf.Max(0.05f, u.ribbonMoteTrip);
            float bandA = u.ribbonBandAlpha, haloA = u.ribbonMoteHaloAlpha; Vector2 band = u.textBand;

            Vector2 At(float w, float age)
            {
                var pos = SiphonSig.Bez(from, mid, to, w);
                var d = SiphonSig.BezD(from, mid, to, w);
                var nrm = d.sqrMagnitude > 1e-4f ? Vector2.Perpendicular(d.normalized) : Vector2.zero;
                // a side wave that dies out at both ends, so it leaves the boss and lands on the card exactly
                return pos + nrm * Mathf.Sin(w * 9f - age * flow + phase) * wave * Mathf.Sin(w * Mathf.PI);
            }

            g.tick = (it, p) =>
            {
                float age = it.age;
                float head = Ease.OutQuad(age / travel);
                float tail = Ease.InQuad((age - travel - hold) / retract);
                float fade = 1 - Ease.Win(age, life - 0.06f, life);
                for (int i = 0; i < n; i++)
                {
                    float f = (float)i / (n - 1);
                    float w = Mathf.Lerp(tail, head, f);
                    var pos = At(w, age);
                    float capHead = Mathf.Sin(Mathf.Clamp01((n - 1 - i + 0.5f) / 3f) * Mathf.PI * 0.5f);
                    float capTail = Mathf.Sin(Mathf.Clamp01((i + 0.5f) / 2f) * Mathf.PI * 0.5f);
                    float tw = 0.5f + 0.5f * Mathf.Abs(Mathf.Cos(w * twist - age * flow + phase));
                    float wd = width * Mathf.Lerp(tailW, 1, w) * tw * capHead * capTail;
                    float hue = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 0.8f, w));
                    float bk = Band(pos.y, band, bandA);
                    body.Set(i, pos, wd, Fx.Hdr(Color.Lerp(water, lifeC, hue), alpha * fade * bk));
                    core.Set(i, pos, wd * coreK, Fx.Hdr(Color.Lerp(foam, lifeLight, hue), coreA * fade * tw * bk));
                }
                body.count = core.count = n; body.SetVerticesDirty(); core.SetVerticesDirty();
                // the motes run boss to card in ribbonMoteTrip seconds, evenly spaced, fading in and out at the ends
                for (int b = 0; b < nb; b++)
                {
                    float q = Mathf.Repeat(age / trip + (float)b / nb, 1f);
                    var pos = At(Mathf.Lerp(tail, head, q), age);
                    float a = fade * Mathf.Clamp01(Mathf.Min(q, 1 - q) * 10f) * (head > 0.05f ? 1 : 0) * Band(pos.y, band, bandA);
                    halos[b].rectTransform.anchoredPosition = pos; motes[b].rectTransform.anchoredPosition = pos;
                    halos[b].color = Fx.Hdr(moteC, haloA * a);
                    motes[b].color = Fx.Hdr(moteC, a);
                }
            };
            S.After(delay + travel, () => Land(s, u, slot, to), true);
        }

        /// <summary>A ribbon reaches card <paramref name="slot"/>: a small green splash above the card, a soft green glow inside
        /// the card's edge, life drops rising up its sides and a dark backing under its heal number. Real time.</summary>
        static void Land(CineShot s, SiphonTuning u, int slot, Vector2 at)
        {
            var S = FxStage.I; if (S == null) return;
            Fx.Emit(FxLayer.Impact, at, Drops(u.life, u.lifeLight, u.landDrops, 90, 150, 200, 450, 1500, u.landDropSize.x, u.landDropSize.y, 0.25f, 0.4f));

            // a soft inner glow (no hard frame line), fading out over cardGlowLife
            Color gc = u.cardGlowColour; float gA = u.cardGlowAlpha, gLife = Mathf.Max(0.05f, u.cardGlowLife);
            // the hero's own figure glows life green instead of a card-box edge glow
            if (HeroesFx.I != null) HeroesFx.I.FigureGlow(slot, Fx.Hdr(gc, 0.45f), gLife + 0.1f, p => Ease.Win(p, 0, 0.1f) * (1 - p));
            if (gA > 0) S.Sprite(FxLayer.Impact, SiphonSig.CardGlow(KindsBKit.CardSize, u.cardGlowWidth), HeroesFx.Card(slot), KindsBKit.CardSize, Color.clear, FxMat.Alpha(), gLife, (it, p) =>
            {
                it.img.color = Fx.Hdr(gc, gA * Ease.Win(it.age, 0, 0.05f) * (1 - p));
            }, 0, true);

            var c = HeroesFx.Card(slot);
            int rise = Mathf.Max(0, u.riseDrops);
            float y0 = c.y + u.riseY.x, y1 = c.y + u.riseY.y, sz = u.riseDropSize, rl = Mathf.Max(0.1f, u.riseLife);
            Color lifeC = u.life;
            for (int q = 0; q < rise; q++)
            {
                float x = c.x + (q % 2 == 0 ? -1 : 1) * u.riseX + Fx.Rand(-6, 6), ph = Fx.Rand(0, 6.28f);
                // rising drops point their tip down, trailing
                S.Sprite(FxLayer.Impact, SiphonSig.Drop, new Vector2(x, y0), new Vector2(sz * 0.75f, sz), Fx.Hdr(lifeC, 0), FxMat.Alpha(), rl, (it, p) =>
                {
                    it.rt.anchoredPosition = new Vector2(x + Mathf.Sin(p * 8f + ph) * 5f, Mathf.Lerp(y0, y1, Ease.OutQuad(p)));
                    it.rt.localRotation = Quaternion.Euler(0, 0, 180);
                    it.img.color = Fx.Hdr(lifeC, 0.9f * Ease.Win(p, 0, 0.15f) * (1 - Ease.InQuad(Ease.Win(p, 0.6f, 1))));
                }, q * 0.06f, true);
            }

            // a soft dark disc under the heal number while it shows (numbers draw on the layer above this one)
            var dn = Tuning<DamageNumbersTuning>.I; var h = dn.heal;
            var nAt = c + h.offset;
            float nLife = h.life, nRise = h.rise, nHold = Mathf.Max(dn.minHold, nLife - dn.fadeTime);
            Color bk = u.backing; float bkA = u.backingAlpha;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), nAt, u.backingSize, Fx.Hdr(bk, 0), FxMat.Alpha(), nLife, (it, p) =>
            {
                float out01 = Mathf.Clamp01((it.age - nHold) / Mathf.Max(0.01f, nLife - nHold));
                it.rt.anchoredPosition = nAt + new Vector2(0, nRise * Ease.OutQuad(out01));
                it.img.color = Fx.Hdr(bk, bkA * Ease.Win(it.age, 0, 0.05f) * (1 - out01));
            }, 0.02f, true);
        }

        public override float ResultShotDelay => 0.35f;
    }
}
