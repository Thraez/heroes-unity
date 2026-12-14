using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// shield (Thorne Mossback, Bark Ward). Band: his acorn pendant and the two forearm runes kindle green while leaf motes
    /// spiral into the acorn; every standing card frame pulses once. Release (0.62): a shove shockwave rolls along the card
    /// row, roots grow up out of the bottom bar and climb the sides of every standing card, bark plates rise from below and
    /// hover round each card, and Thorne throws a bark slab that arcs up over the board to the boss. Impact (0.9): the slab
    /// breaks on the boss (forest impact frame, bark shards, leaves, S3 and H1), the painted bark ring slams shut over the
    /// whole card row and the plates lock round each card in a stagger out from Thorne, each lock bursting leaves and bark
    /// chips. Aftermath: the ring bursts outward and fades, the plates and roots fade, and a thin frame on each card fades
    /// from moss into the card's own shield outline. Times are timeline seconds, so Fast effects keeps every beat.
    /// </summary>
    public sealed class Shield : AbilityFx
    {
        public override string Kind => "shield";

        // one bark plate: where it locks on the card (offset from the card centre), its size and angle
        static readonly (Vector2 at, Vector2 size, float rot)[] Plates =
        {
            (new Vector2(-98, -158), new Vector2(46, 165), -4), (new Vector2(-102, 4), new Vector2(50, 165), 3), (new Vector2(-98, 164), new Vector2(46, 155), -2),
            (new Vector2(98, -158), new Vector2(46, 165), 4), (new Vector2(102, 4), new Vector2(50, 165), -3), (new Vector2(98, 164), new Vector2(46, 155), 2),
            (new Vector2(-48, 238), new Vector2(106, 40), 2), (new Vector2(48, 238), new Vector2(106, 40), -3),
            (new Vector2(-48, -238), new Vector2(106, 44), -2), (new Vector2(48, -238), new Vector2(106, 44), 3),
        };
        readonly List<int> warded = new List<int>();
        float lastCrumb;

        float LockT(CineShot s, int slot, ShieldTuning k) => k.lockAt + k.lockStagger * Mathf.Abs(slot - s.slot);

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var k = Tuning<ShieldTuning>.I;
            var host = s.charImg;
            Color moss = k.moss, sap = k.sap;
            void Kindle(Vector2 local, float size, float delay, float intensity)
            {
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(moss, 0), FxMat.Add(intensity), 9f, (it, p) =>
                {
                    if (host == null) return;
                    it.rt.anchoredPosition = s.ToPlay(host, local);
                    float grow = Ease.OutCubic(s.Win(0.1f + delay, 0.5f));
                    float throb = 1 + 0.1f * Mathf.Sin(s.t * 22f + delay * 10) * grow;
                    float fade = 1 - s.Win(0.6f, 0.68f);
                    it.rt.sizeDelta = Vector2.one * (40 + size * grow) * throb;
                    it.img.color = Fx.Hdr(Color.Lerp(moss, sap, grow * 0.6f), fade * grow);
                }, 0, true));
            }
            Kindle(k.runeLeft, 220, 0.04f, 2.2f);
            Kindle(k.runeRight, 220, 0.08f, 2.2f);
            Kindle(k.acorn, 320, 0f, 3.2f);
        }

        public override void Tick(CineShot s)
        {
            var g = s.G;
            var k = Tuning<ShieldTuning>.I;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, k.forest, s.Win(0.12f, 0.45f));
            if (s.charImg != null && s.At(0.16f, "motes"))
            {
                var m = Fx.Motes(k.moss, k.sap); m.count = 22; m.shape = FxShape.Leaf; m.inward = 300; m.orbit = 200; m.sizeMin = 14; m.sizeMax = 26; m.lifeMin = 0.4f; m.lifeMax = 0.5f;
                s.Own(Fx.Emit(FxLayer.CineFront, s.ToPlay(s.charImg, k.acorn), m));
            }
            if (s.At(0.32f, "pulse"))
                for (int i = 0; i < g.team.Length; i++)
                    if (KindsBKit.Standing(g, i)) { s.Own(KindsBKit.CardFrame(i, k.moss, 0.35f, 2.2f, 6, 0.03f * Mathf.Abs(i - s.slot))); s.fx.CardGlow(i, 0.4f); }

            if (s.At(0.62f, "release"))
            {
                // shove shockwave along the card row from the caster
                var foot = s.Card + new Vector2(0, -200);
                Fx.Ring(FxLayer.Impact, foot, k.moss, 40, 620, 0.4f, 2.5f, false, 0, 0.22f);
                Fx.Glow(FxLayer.Impact, s.CardTop, k.sap, 320, 0.22f, 3f);
                var dust = Fx.Smoke(new Color(0.3f, 0.24f, 0.14f, 0.6f)); dust.count = 6; dust.radius = 80; dust.sizeMin = 60; dust.sizeMax = 110; dust.lifeMin = 0.4f; dust.lifeMax = 0.6f;
                Fx.Emit(FxLayer.Impact, foot, dust);
                s.S.Shake(1, Vector2.down);
                // build order is draw order: the ward ring at the back, then plates, then the roots binding them, then the slab
                s.Own(ShieldSig.Ward(s, s.art != null ? s.art.fx : null, k));
                for (int i = 0; i < g.team.Length; i++) if (KindsBKit.Standing(g, i)) warded.Add(i);
                foreach (int i in warded) BuildPlates(s, i, k);
                foreach (int i in warded) BuildRoots(s, i, k);
            }
            if (s.At(k.slabFrom, "slab")) BuildSlab(s, k);

            // each card locks on its own beat, out from Thorne
            foreach (int i in warded)
                if (s.t >= LockT(s, i, k) && s.Once("lock" + i)) LockBurst(s, i, k);

            if (s.At(k.afterAt, "after"))
                foreach (int i in warded) if (KindsBKit.Standing(g, i)) ShieldSig.AfterFrame(i, k);
        }

        void BuildRoots(CineShot s, int slot, ShieldTuning k)
        {
            var c = HeroesFx.Card(slot);
            float bottom = c.y - KindsBKit.CardSize.y / 2;
            int d = Mathf.Abs(slot - s.slot), n = Mathf.Max(0, k.rootsPerCard);
            if (n == 0) return;
            var grp = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            var roots = new ShieldSig.Root[n];
            var starts = new float[n];
            for (int j = 0; j < n; j++)
            {
                float side = j < n / 2 ? -1 : 1;
                int inner = j % 2;
                float h = Hash(slot * 7 + j);
                var foot = new Vector2(c.x + side * (40 + 35 * inner), k.rootFootY);
                var tip = new Vector2(c.x + side * (k.rootSide - 16 * inner), bottom + Mathf.Lerp(k.rootTipLow, k.rootTipHigh, inner == 0 ? 0.5f + 0.5f * h : 0.5f * h));
                var ctrl = (foot + tip) * 0.5f + new Vector2(side * k.rootBend * (0.6f + 0.6f * h), 0);
                roots[j] = ShieldSig.Root.Build(grp.rt, foot, ctrl, tip, k);
                starts[j] = 0.62f + k.rootStagger * d + 0.025f * j;
                roots[j].Set(0, 0);
            }
            grp.tick = (it, p) =>
            {
                float fade = 1 - s.Win(k.fadeFrom, k.fadeTo);
                for (int j = 0; j < n; j++) roots[j].Set(Ease.OutCubic(s.Win(starts[j], starts[j] + k.rootGrow)), fade);
            };
        }

        static float Hash(int i) { float x = Mathf.Sin(i * 12.9898f + 4.1f) * 43758.547f; return x - Mathf.Floor(x); }

        void BuildPlates(CineShot s, int slot, ShieldTuning k)
        {
            var c = HeroesFx.Card(slot);
            int d = Mathf.Abs(slot - s.slot);
            float lockT = LockT(s, slot, k);
            for (int idx = 0; idx < Plates.Length; idx++)
            {
                var pl = Plates[idx];
                var lockPos = c + pl.at;
                var hover = c + pl.at * k.plateSpread;
                var start = c + new Vector2(pl.at.x * 1.6f, -330 - 40 * (idx % 3));
                float t0 = k.plateFrom + k.plateStagger * d + 0.008f * idx;
                float t1 = Mathf.Max(t0 + 0.02f, Mathf.Min(t0 + k.plateRise, lockT - 0.02f));
                var grp = s.Own(s.S.Group(FxLayer.Impact, start, 9f, null, 0, true));
                var size = pl.size * k.plateScale;
                var seam = KindsBKit.Child(grp.rt, FxShape.Glow, Vector2.zero, size * 1.7f, Fx.Hdr(k.moss, 0), FxMat.Add(2.2f));
                var outward = Mathf.Abs(pl.at.x) > Mathf.Abs(pl.at.y) * 0.5f ? new Vector2(Mathf.Sign(pl.at.x), 0) : new Vector2(0, Mathf.Sign(pl.at.y));
                var slab = ShieldSig.Slab.Build(grp.rt, size, outward, k.plateMoss, k);
                slab.Set(0, 0);
                float spin0 = (idx % 2 == 0 ? 1 : -1) * 70;
                float wob = idx * 1.7f;
                grp.tick = (it, p) =>
                {
                    float rise = Ease.OutCubic(s.Win(t0, t1));
                    float since = s.t - lockT;
                    Vector2 pos; float scale;
                    if (since < 0)
                    {
                        pos = Vector2.LerpUnclamped(start, hover, rise) + new Vector2(0, 4 * Mathf.Sin(s.t * 30 + wob)) * rise;
                        scale = 0.7f + 0.3f * rise;
                    }
                    else
                    {
                        pos = Vector2.LerpUnclamped(hover, lockPos, Ease.OutBack(Ease.Win(since, 0, k.lockSnap), 1.6f));
                        scale = 1 + k.lockPunch * (1 - Ease.OutCubic(Ease.Win(since, 0, 0.12f)));
                    }
                    it.rt.anchoredPosition = pos;
                    it.rt.localRotation = Quaternion.Euler(0, 0, pl.rot + spin0 * (1 - rise));
                    it.rt.localScale = Vector3.one * scale;
                    float a = Mathf.Min(1, rise * 3) * (1 - s.Win(k.fadeFrom, k.fadeTo));
                    float heat = since >= 0 ? 1 - Ease.OutQuad(Ease.Win(since, 0, k.hotFade)) : 0;
                    slab.Set(a, heat);
                    seam.color = Fx.Hdr(Color.Lerp(k.moss, k.sap, heat), a * (0.3f + 0.7f * heat));
                };
            }
        }

        /// <summary>The bark slab Thorne throws at the boss: it leaves his card on <c>slabFrom</c> and lands on the impact.</summary>
        void BuildSlab(CineShot s, ShieldTuning k)
        {
            var p0 = s.CardTop + new Vector2(0, 30);
            float side = s.slot < 2 ? -1 : 1;
            float t0 = k.slabFrom, t1 = k.lockAt;
            var grp = s.Own(s.S.Group(FxLayer.Impact, p0, 9f, null, 0, true));
            var trail = KindsBKit.Child(grp.rt, FxShape.Streak, Vector2.zero, k.slabTrail, Fx.Hdr(k.moss, 0), FxMat.Add(2.4f));
            var halo = KindsBKit.Child(grp.rt, FxShape.Glow, Vector2.zero, k.slabSize * 1.9f, Fx.Hdr(k.moss, 0), FxMat.Add(1.8f));
            var spinner = new GameObject("spin", typeof(RectTransform));
            var srt = (RectTransform)spinner.transform; srt.SetParent(grp.rt, false); srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f); srt.sizeDelta = Vector2.zero;
            var slab = ShieldSig.Slab.Build(srt, k.slabSize, Vector2.up, k.plateMoss * 1.4f, k);
            slab.Set(0, 0);
            lastCrumb = t0;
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
                if (s.impacted || u >= 1 || s.t < t0) { slab.Set(0, 0); trail.color = halo.color = Fx.Hdr(k.moss, 0); return; }
                float e = u * u * 0.55f + u * 0.45f;
                var pos = Path(e, out var dir);
                it.rt.anchoredPosition = pos;
                srt.localRotation = Quaternion.Euler(0, 0, side * -k.slabSpin * e);
                srt.localScale = Vector3.one * (0.8f + k.slabGrow * e);
                float a = Mathf.Min(1, u * 8);
                slab.Set(a, 0.15f);
                halo.color = Fx.Hdr(k.moss, 0.6f * a);
                // the streak's fat end sits on the slab, its point trails back along the path
                var back = -dir.normalized;
                float len = k.slabTrail.x * Mathf.Min(1, u * 4);
                trail.rectTransform.anchoredPosition = back * len * 0.5f;
                trail.rectTransform.sizeDelta = new Vector2(len, k.slabTrail.y);
                trail.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg);
                trail.color = Fx.Hdr(k.moss, 0.85f * a);
                if (s.t - lastCrumb >= k.slabCrumbEvery)
                {
                    lastCrumb = s.t;
                    var lv = Fx.Embers(k.leaf, k.leafDark); lv.shape = FxShape.Leaf; lv.additive = false; lv.intensity = 1.1f; lv.count = 2; lv.radius = 30; lv.spin = 360;
                    lv.sizeMin = 14; lv.sizeMax = 22; lv.lifeMin = 0.4f; lv.lifeMax = 0.6f; lv.gravity = 300; lv.shrink = false;
                    s.Own(Fx.Emit(FxLayer.Impact, pos, lv));
                    var ch = Fx.Shards(k.bark, k.barkLit).Count(1); ch.sizeMin = 10; ch.sizeMax = 16; ch.speedMin = 60; ch.speedMax = 160; ch.gravity = 900; ch.lifeMin = 0.35f; ch.lifeMax = 0.5f;
                    s.Own(Fx.Emit(FxLayer.Impact, pos, ch));
                }
            };
        }

        /// <summary>One card's ward locks: hot seams, a ring, leaves and bark chips burst, glints click on the corners.</summary>
        void LockBurst(CineShot s, int i, ShieldTuning k)
        {
            var c = HeroesFx.Card(i);
            bool me = i == s.slot;
            s.Own(KindsBKit.CardFrame(i, k.sap, 0.4f, 3f, 10));
            Fx.Glow(FxLayer.Impact, c, k.moss, 380, 0.35f, 1.8f, 0, 0.15f);
            Fx.Ring(FxLayer.Impact, c, k.moss, 60, k.lockRing * (me ? 1 : 0.75f), 0.38f, me ? 3f : 2.2f, true);
            var half = KindsBKit.CardSize * 0.5f;
            foreach (var corner in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                Fx.Glow(FxLayer.Impact, c + Vector2.Scale(half, corner), k.sap, 120, 0.25f, 3f);
            var lv = Fx.Sparks(k.leaf, k.leafDark); lv.shape = FxShape.Leaf; lv.stretch = false; lv.additive = false; lv.intensity = 1.15f; lv.shrink = false;
            lv.count = k.lockLeaves; lv.speedMin = 250; lv.speedMax = 650; lv.gravity = 700; lv.drag = 0.04f; lv.spin = 540; lv.radius = 110; lv.sizeMin = 16; lv.sizeMax = 28; lv.lifeMin = 0.5f; lv.lifeMax = 0.9f;
            Fx.Emit(FxLayer.Impact, c, lv);
            var gl = Fx.Embers(k.moss, k.sap); gl.shape = FxShape.Leaf; gl.count = k.lockGlowLeaves; gl.radius = 120; gl.spin = 360; gl.sizeMin = 14; gl.sizeMax = 22; gl.lifeMin = 0.6f; gl.lifeMax = 0.9f;
            Fx.Emit(FxLayer.Impact, c + new Vector2(0, 120), gl);
            var ch = Fx.Shards(k.bark, k.barkLit).Count(k.lockChips); ch.sizeMin = 10; ch.sizeMax = 22; ch.speedMin = 300; ch.speedMax = 700; ch.radius = 100;
            Fx.Emit(FxLayer.Impact, c, ch);
            var cl = Fx.Glints(k.sap, k.moss); cl.count = 4; cl.radius = 150; cl.speedMax = 40; cl.sizeMin = 34; cl.sizeMax = 54;
            Fx.Emit(FxLayer.Impact, c, cl);
            s.fx.CardGlow(i, 0.5f);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var k = Tuning<ShieldTuning>.I;
            // the boss: the thrown bark slab breaks on it, a light hit
            var at = s.Boss;
            Fx.ImpactFrame(k.forest, at, k.sap, s.BossTargets, 1, kit: true);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.Punch(at, 0.6f); s.S.PostPulse(0.6f);
            Fx.Glow(FxLayer.Impact, at, k.sap, 520, 0.3f, 3f);
            Fx.Ring(FxLayer.Impact, at, k.moss, 50, 460, 0.38f, 3f);
            var chips = Fx.Shards(k.bark, k.barkLit).Count(k.bossChips); chips.sizeMin = 22; chips.sizeMax = 50; chips.radius = 40;
            Fx.Emit(FxLayer.Impact, at, chips);
            var dark = Fx.Shards(k.barkDark, k.bark).Count(k.bossChips / 2); dark.sizeMin = 14; dark.sizeMax = 30; dark.speedMin = 600; dark.speedMax = 1200;
            Fx.Emit(FxLayer.Impact, at, dark);
            var dust = Fx.Smoke(new Color(0.32f, 0.25f, 0.15f, 0.55f)); dust.count = 7; dust.radius = 70; dust.sizeMin = 90; dust.sizeMax = 160; dust.lifeMin = 0.5f; dust.lifeMax = 0.8f;
            Fx.Emit(FxLayer.Impact, at, dust);
            var leaves = Fx.Sparks(k.leaf, k.leafDark); leaves.shape = FxShape.Leaf; leaves.stretch = false; leaves.additive = false; leaves.intensity = 1.15f; leaves.shrink = false;
            leaves.count = k.bossLeaves; leaves.speedMin = 300; leaves.speedMax = 800; leaves.gravity = 600; leaves.drag = 0.05f; leaves.spin = 540; leaves.radius = 80; leaves.sizeMin = 16; leaves.sizeMax = 28; leaves.lifeMin = 0.6f; leaves.lifeMax = 1f;
            Fx.Emit(FxLayer.Impact, at, leaves);
        }

        public override float ResultShotDelay => 0.15f;
    }
}
