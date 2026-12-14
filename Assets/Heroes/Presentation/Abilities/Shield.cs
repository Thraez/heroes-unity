using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// shield (Thorne Mossback, Bark Ward). Band: his acorn pendant and the two forearm runes kindle green while leaf motes
    /// spiral into the acorn; every standing card frame pulses once. Release (0.62): a shove shockwave rolls along the card
    /// row, two curved roots per card side grow up out of the bottom bar and bend over the top corners with a leaf on each
    /// tip, and Thorne throws a spinning bark slab (cut from the top arc of his painted ring) that arcs over the board to
    /// the boss with a trail of leaves. Each card's bark frame closes bottom, left, right, top, landing on that card's lock
    /// (0.9 for Thorne, then out from him). Impact (0.9): the slab breaks on the boss (forest impact frame, big bark chips
    /// thrown clear, leaves, S3 and H1), the painted bark ring slams shut over the card row with its top faded out under
    /// the board, and each frame swells and takes a pale sap tint that stays off the name and HP. Aftermath: the ring
    /// bursts outward and fades, the frames and roots fade, and a thin frame on each card fades from moss into the card's
    /// own shield outline. Times are timeline seconds, so Fast effects keeps every beat.
    /// </summary>
    public sealed class Shield : AbilityFx
    {
        public override string Kind => "shield";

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
                // build order is draw order: the ward ring at the back, then the bark frames, then the roots binding them, then the slab
                s.Own(ShieldSig.Ward(s, s.art != null ? s.art.fx : null, k));
                for (int i = 0; i < g.team.Length; i++) if (KindsBKit.Standing(g, i)) warded.Add(i);
                foreach (int i in warded) BuildFrame(s, i, k);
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
            float top = c.y + k.frameSize.y / 2;
            int d = Mathf.Abs(slot - s.slot), n = Mathf.Max(0, k.rootsPerCard);
            if (n == 0) return;
            var grp = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            var ctrl = new List<Vector2[]>();
            var starts = new float[n];
            for (int j = 0; j < n; j++)
            {
                float side = j < n / 2 ? -1 : 1;
                int inner = j % 2;
                float h = Hash(slot * 7 + j);
                var tipAt = inner == 0 ? k.rootTipOuter : k.rootTipInner;
                // foot under the row, bow outward up the card side, then over the top corner and in along the top edge:
                // the end tangent (tip minus the third point) turns well past 40 degrees from the climb
                var p0 = new Vector2(c.x + side * (k.rootSide - 8 + 10 * inner), k.rootFootY);
                var p1 = new Vector2(c.x + side * (k.rootSide + k.rootBend * (0.7f + 0.6f * h)), Mathf.Lerp(k.rootFootY, top, 0.55f));
                var p2 = new Vector2(c.x + side * (k.rootSide - 4 * inner), top + k.rootOver + 6 * inner);
                var p3 = new Vector2(c.x + side * tipAt.x, top + tipAt.y);
                ctrl.Add(new[] { p0, p1, p2, p3 });
                starts[j] = 0.62f + k.rootStagger * d + 0.025f * j;
            }
            var roots = ShieldSig.Roots.Build(grp.rt, ctrl, k);
            var grow = new float[n];
            roots.Set(grow, 0, k.tipLeaf);
            grp.tick = (it, p) =>
            {
                float fade = 1 - s.Win(k.fadeFrom, k.fadeTo);
                for (int j = 0; j < n; j++) grow[j] = Ease.OutCubic(s.Win(starts[j], starts[j] + k.rootGrow));
                roots.Set(grow, fade, k.tipLeaf);
            };
        }

        static float Hash(int i) { float x = Mathf.Sin(i * 12.9898f + 4.1f) * 43758.547f; return x - Mathf.Floor(x); }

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
        /// leaves his card on <c>slabFrom</c>, spins at <c>slabSpin</c> degrees a second with a trail of leaves, and lands
        /// on the impact.
        /// </summary>
        void BuildSlab(CineShot s, ShieldTuning k)
        {
            var p0 = s.CardTop + new Vector2(0, 30);
            float side = s.slot < 2 ? -1 : 1;
            float t0 = k.slabFrom, t1 = k.lockAt;
            // the leaf trail lives in canvas space behind the slab
            var trailGrp = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            int nl = Mathf.Max(0, k.slabLeaves);
            var leaves = new Image[nl];
            for (int j = 0; j < nl; j++)
                leaves[j] = KindsBKit.Child(trailGrp.rt, FxShape.Leaf, p0, k.slabLeafSize * (1 - 0.08f * j), new Color(1, 1, 1, 0), FxMat.Alpha());
            var grp = s.Own(s.S.Group(FxLayer.Impact, p0, 9f, null, 0, true));
            var halo = KindsBKit.Child(grp.rt, FxShape.Glow, Vector2.zero, k.slabSize * 1.5f, Fx.Hdr(k.moss, 0), FxMat.Add(1.2f));
            var spinner = new GameObject("spin", typeof(RectTransform));
            var srt = (RectTransform)spinner.transform; srt.SetParent(grp.rt, false); srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f); srt.sizeDelta = Vector2.zero;
            var slab = ShieldSig.Slab(srt, s.art != null ? s.art.fx : null, k);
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
                if (s.impacted || u >= 1 || s.t < t0)
                {
                    slab.color = new Color(1, 1, 1, 0); halo.color = Fx.Hdr(k.moss, 0);
                    foreach (var l in leaves) l.color = new Color(1, 1, 1, 0);
                    return;
                }
                float e = u * u * 0.55f + u * 0.45f;
                var pos = Path(e, out _);
                it.rt.anchoredPosition = pos;
                srt.localRotation = Quaternion.Euler(0, 0, side * -k.slabSpin * (s.t - t0));
                srt.localScale = Vector3.one * (0.85f + k.slabGrow * e);
                float a = Mathf.Min(1, u * 8);
                slab.color = new Color(1, 1, 1, a);
                halo.color = Fx.Hdr(k.moss, 0.35f * a);
                // six leaves at earlier points of the same path, smaller and fainter the further back
                for (int j = 0; j < nl; j++)
                {
                    float ej = e - (j + 1) * k.slabLeafGap;
                    var lt = leaves[j].rectTransform;
                    if (ej <= 0) { leaves[j].color = new Color(1, 1, 1, 0); continue; }
                    lt.anchoredPosition = Path(ej, out _);
                    lt.localRotation = Quaternion.Euler(0, 0, s.t * 720 * (j % 2 == 0 ? 1 : -1) + j * 55);
                    var lc = k.tipLeaf;
                    leaves[j].color = new Color(lc.r, lc.g, lc.b, a * (1 - (float)j / Mathf.Max(1, nl)));
                }
                if (s.t - lastCrumb >= k.slabCrumbEvery)
                {
                    lastCrumb = s.t;
                    var ch = Fx.Shards(k.bark, k.barkLit).Count(1); ch.sizeMin = 10; ch.sizeMax = 16; ch.speedMin = 60; ch.speedMax = 160; ch.gravity = 900; ch.lifeMin = 0.35f; ch.lifeMax = 0.5f;
                    s.Own(Fx.Emit(FxLayer.Impact, pos, ch));
                }
            };
        }

        /// <summary>One card's ward locks: a soft moss ring, leaves and bark chips burst, glints click on the corners.</summary>
        void LockBurst(CineShot s, int i, ShieldTuning k)
        {
            var c = HeroesFx.Card(i);
            bool me = i == s.slot;
            // the flash stays low on the card and at intensity 1 so names and HP never wash out
            s.Own(KindsBKit.CardFrame(i, k.coverTint, 0.35f, 1.2f, 4));
            Fx.Glow(FxLayer.Impact, c + new Vector2(0, -80), k.moss, 280, 0.3f, 1.2f, 0, 0.15f);
            Fx.Ring(FxLayer.Impact, c, k.lockRingColour, 60, k.lockRing * (me ? 1 : 0.75f), 0.38f, 1f, true);
            var half = k.frameSize * 0.5f;
            foreach (var corner in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                Fx.Glow(FxLayer.Impact, c + Vector2.Scale(half, corner), k.sap, 90, 0.22f, 1.6f);
            var lv = Fx.Sparks(k.leaf, k.leafDark); lv.shape = FxShape.Leaf; lv.stretch = false; lv.additive = false; lv.intensity = 1.15f; lv.shrink = false;
            lv.count = k.lockLeaves; lv.speedMin = 250; lv.speedMax = 650; lv.gravity = 700; lv.drag = 0.04f; lv.spin = 540; lv.radius = 110; lv.sizeMin = 16; lv.sizeMax = 28; lv.lifeMin = 0.5f; lv.lifeMax = 0.9f;
            Fx.Emit(FxLayer.Impact, c, lv);
            var gl = Fx.Embers(k.moss, k.sap); gl.shape = FxShape.Leaf; gl.count = k.lockGlowLeaves; gl.radius = 120; gl.spin = 360; gl.sizeMin = 14; gl.sizeMax = 22; gl.lifeMin = 0.6f; gl.lifeMax = 0.9f; gl.intensity = 1.4f;
            Fx.Emit(FxLayer.Impact, c + new Vector2(0, 120), gl);
            var ch = Fx.Shards(k.bark, k.barkLit).Count(k.lockChips); ch.sizeMin = 10; ch.sizeMax = 22; ch.speedMin = 300; ch.speedMax = 700; ch.radius = 100;
            Fx.Emit(FxLayer.Impact, c, ch);
            var cl = Fx.Glints(k.sap, k.moss); cl.count = 4; cl.radius = 150; cl.speedMax = 40; cl.sizeMin = 30; cl.sizeMax = 44; cl.intensity = 1.6f;
            Fx.Emit(FxLayer.Impact, c + new Vector2(0, -60), cl);
            s.fx.CardGlow(i, 0.5f);
        }

        /// <summary>
        /// Big bark chips thrown off the boss: each flies straight out <c>hitChipThrow</c> px in <c>hitChipFly</c> seconds,
        /// spinning, then drops and fades. Placed by hand (not particles) so every chip reaches its full throw.
        /// </summary>
        static void BarkChips(Vector2 at, ShieldTuning k)
        {
            var S = FxStage.I; if (S == null) return;
            int n = Mathf.Max(0, k.hitChips);
            float life = Mathf.Max(0.05f, k.hitChipLife), fly = Mathf.Clamp(k.hitChipFly / life, 0.01f, 1f);
            for (int j = 0; j < n; j++)
            {
                float h1 = Hash(j * 3 + 101), h2 = Hash(j * 3 + 102), h3 = Hash(j * 3 + 103);
                float ang = (j + 0.6f * h1) / n * Mathf.PI * 2;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float dist = Mathf.Lerp(k.hitChipThrow.x, k.hitChipThrow.y, h2);
                float sz = Mathf.Lerp(k.hitChipSize.x, k.hitChipSize.y, h3);
                float spin = (h1 - 0.5f) * 1400, rot0 = h2 * 360;
                var col = k.hitChipColour;
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Shard), at, new Vector2(sz, sz * 0.8f), new Color(col.r, col.g, col.b, 1), FxMat.Alpha(), life, (it, p) =>
                {
                    float out01 = Ease.OutCubic(p / fly);
                    float after = Mathf.Max(0, p - fly) * life;
                    it.rt.anchoredPosition = at + dir * dist * out01 + Vector2.down * 900 * after * after;
                    it.rt.localRotation = Quaternion.Euler(0, 0, rot0 + spin * p * life);
                    it.img.color = new Color(col.r, col.g, col.b, 1 - Ease.InQuad(Ease.Win(p, 0.6f, 1)));
                });
            }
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
            BarkChips(at, k);
        }

        public override float ResultShotDelay => 0.15f;
    }
}
