using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// shield (Thorne Mossback, Bark Ward). Storyboard section 6, FAST column: on the band his acorn pendant and the two
    /// forearm runes kindle green while leaf motes spiral into the acorn; every standing card frame pulses once. At the
    /// cut a shove shockwave rolls along the card row and bark plates rise from below every standing card, closing in
    /// around its edges. Impact: the plates slam shut and lock (a green seam flares round each card, glints click on the
    /// corners, leaves burst), the boss takes a forest-fill forearm shove (one beat, S3, H1). The bark frames hold, then
    /// fade before the shot ends; the shield chip on the card carries the result.
    /// </summary>
    public sealed class Shield : AbilityFx
    {
        public override string Kind => "shield";
        static readonly Color Moss = new Color(0.56f, 0.86f, 0.25f);      // rune green from the art
        static readonly Color Sap = new Color(0.86f, 1f, 0.55f);
        static readonly Color Bark = new Color(0.36f, 0.24f, 0.13f);
        static readonly Color BarkLit = new Color(0.55f, 0.39f, 0.22f);
        static readonly Color Forest = new Color(0.09f, 0.23f, 0.12f);     // #173a20
        // landmarks on his char image, local px (1000 x 1500 rect, centre origin)
        static readonly Vector2 Acorn = new Vector2(76, 86);
        static readonly Vector2 RuneL = new Vector2(-280, 145), RuneR = new Vector2(423, 154);

        // one bark plate: where it locks on the card (offset from the card centre), its size and angle
        static readonly (Vector2 at, Vector2 size, float rot)[] Plates =
        {
            (new Vector2(-98, -158), new Vector2(46, 165), -4), (new Vector2(-102, 4), new Vector2(50, 165), 3), (new Vector2(-98, 164), new Vector2(46, 155), -2),
            (new Vector2(98, -158), new Vector2(46, 165), 4), (new Vector2(102, 4), new Vector2(50, 165), -3), (new Vector2(98, 164), new Vector2(46, 155), 2),
            (new Vector2(-48, 238), new Vector2(106, 40), 2), (new Vector2(48, 238), new Vector2(106, 40), -3),
            (new Vector2(-48, -238), new Vector2(106, 44), -2), (new Vector2(48, -238), new Vector2(106, 44), 3),
        };
        readonly List<int> warded = new List<int>();

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var host = s.charImg;
            void Kindle(Vector2 local, float size, float delay, float intensity)
            {
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(Moss, 0), FxMat.Add(intensity), 9f, (it, p) =>
                {
                    if (host == null) return;
                    it.rt.anchoredPosition = s.ToPlay(host, local);
                    float grow = Ease.OutCubic(s.Win(0.1f + delay, 0.5f));
                    float throb = 1 + 0.1f * Mathf.Sin(s.t * 22f + delay * 10) * grow;
                    float fade = 1 - s.Win(0.6f, 0.68f);
                    it.rt.sizeDelta = Vector2.one * (40 + size * grow) * throb;
                    it.img.color = Fx.Hdr(Color.Lerp(Moss, Sap, grow * 0.6f), fade * grow);
                }, 0, true));
            }
            Kindle(RuneL, 220, 0.04f, 2.2f);
            Kindle(RuneR, 220, 0.08f, 2.2f);
            Kindle(Acorn, 320, 0f, 3.2f);
        }

        public override void Tick(CineShot s)
        {
            var g = s.G;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Forest, s.Win(0.12f, 0.45f));
            if (s.charImg != null && s.At(0.16f, "motes"))
            {
                var m = Fx.Motes(Moss, Sap); m.count = 22; m.shape = FxShape.Leaf; m.inward = 300; m.orbit = 200; m.sizeMin = 14; m.sizeMax = 26; m.lifeMin = 0.4f; m.lifeMax = 0.5f;
                s.Own(Fx.Emit(FxLayer.CineFront, s.ToPlay(s.charImg, Acorn), m));
            }
            if (s.At(0.32f, "pulse"))
                for (int i = 0; i < g.team.Length; i++)
                    if (KindsBKit.Standing(g, i)) { s.Own(KindsBKit.CardFrame(i, Moss, 0.35f, 2.2f, 6, 0.03f * Mathf.Abs(i - s.slot))); s.fx.CardGlow(i, 0.4f); }

            if (s.At(0.62f, "release"))
            {
                // shove shockwave along the card row from the caster, then the plates start up
                var foot = s.Card + new Vector2(0, -200);
                Fx.Ring(FxLayer.Impact, foot, Moss, 40, 620, 0.4f, 2.5f, false, 0, 0.22f);
                Fx.Glow(FxLayer.Impact, s.CardTop, Sap, 320, 0.22f, 3f);
                var dust = Fx.Smoke(new Color(0.3f, 0.24f, 0.14f, 0.6f)); dust.count = 6; dust.radius = 80; dust.sizeMin = 60; dust.sizeMax = 110; dust.lifeMin = 0.4f; dust.lifeMax = 0.6f;
                Fx.Emit(FxLayer.Impact, foot, dust);
                s.S.Shake(1, Vector2.down);
                for (int i = 0; i < g.team.Length; i++) if (KindsBKit.Standing(g, i)) { warded.Add(i); BuildPlates(s, i); }
            }
        }

        void BuildPlates(CineShot s, int slot)
        {
            var c = HeroesFx.Card(slot);
            float lag = 0.025f * Mathf.Abs(slot - s.slot);
            for (int k = 0; k < Plates.Length; k++)
            {
                var pl = Plates[k];
                var lockAt = c + pl.at;
                var start = c + new Vector2(pl.at.x * 1.6f, -330 - 40 * (k % 3));
                float t0 = 0.62f + lag + 0.012f * k, t1 = 0.9f;
                var grp = s.Own(s.S.Group(FxLayer.Impact, start, 9f, null, 0, true));
                var body = KindsBKit.Child(grp.rt, FxShape.Square, Vector2.zero, pl.size, new Color(Bark.r, Bark.g, Bark.b, 0), FxMat.Alpha());
                var grain = KindsBKit.Child(grp.rt, FxShape.Square, Vector2.zero, new Vector2(pl.size.x * 0.4f, pl.size.y * 0.8f), new Color(BarkLit.r, BarkLit.g, BarkLit.b, 0), FxMat.Alpha(), 0);
                var seam = KindsBKit.Child(grp.rt, FxShape.Glow, Vector2.zero, pl.size * 1.5f, Fx.Hdr(Moss, 0), FxMat.Add(2.2f));
                seam.transform.SetAsFirstSibling();
                var leaf = KindsBKit.Child(grp.rt, FxShape.Leaf, Vector2.zero, Vector2.one * 26, Fx.Hdr(Sap, 0), FxMat.Add(2f), 30);
                float spin0 = (k % 2 == 0 ? 1 : -1) * 70;
                grp.tick = (it, p) =>
                {
                    float rise = Ease.OutCubic(s.Win(t0, t1));
                    float snap = s.impacted ? s.SinceImpact : -1;
                    var pos = Vector2.LerpUnclamped(start, lockAt, rise);
                    float scale = 0.6f + 0.4f * rise;
                    if (snap >= 0) scale = 1 + 0.18f * (1 - Ease.OutCubic(Mathf.Clamp01(snap / 0.12f)));   // lock punch
                    it.rt.anchoredPosition = pos;
                    it.rt.localRotation = Quaternion.Euler(0, 0, pl.rot + spin0 * (1 - rise));
                    it.rt.localScale = Vector3.one * scale;
                    float a = Mathf.Min(1, rise * 3) * (1 - s.Win(1.08f, 1.3f));
                    body.color = new Color(Bark.r, Bark.g, Bark.b, 0.95f * a);
                    grain.color = new Color(BarkLit.r, BarkLit.g, BarkLit.b, 0.7f * a);
                    float flare = snap >= 0 ? 1 - Ease.OutCubic(Mathf.Clamp01(snap / 0.3f)) : 0;
                    seam.color = Fx.Hdr(Color.Lerp(Moss, Sap, flare), a * (0.35f + 0.65f * flare));
                    leaf.color = Fx.Hdr(Sap, a * (0.4f + 0.6f * flare));
                };
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            // the boss: a forest-fill forearm shove, light
            var at = s.Boss;
            Fx.ImpactFrame(Forest, at, Sap, s.BossTargets, 1, kit: true);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.Punch(at, 0.6f); s.S.PostPulse(0.6f);
            Fx.Glow(FxLayer.Impact, at, Sap, 560, 0.3f, 3f);
            Fx.Ring(FxLayer.Impact, at, Moss, 50, 460, 0.38f, 3f);
            Fx.Ring(FxLayer.Impact, at + new Vector2(0, -160), Moss, 50, 560, 0.4f, 2.5f, false, 0, 0.3f);
            var chips = Fx.Shards(Bark, BarkLit).Count(10);
            Fx.Emit(FxLayer.Impact, at, chips);
            var leaves = Fx.Embers(Moss, Sap); leaves.shape = FxShape.Leaf; leaves.count = 14; leaves.radius = 120; leaves.spin = 360; leaves.sizeMin = 14; leaves.sizeMax = 24; leaves.lifeMin = 0.5f; leaves.lifeMax = 0.8f;
            Fx.Emit(FxLayer.Impact, at, leaves);

            // the star: every ward locks
            foreach (int i in warded)
            {
                var c = HeroesFx.Card(i);
                float d = 0.025f * Mathf.Abs(i - s.slot);
                s.Own(KindsBKit.CardFrame(i, Sap, 0.4f, 3f, 10, d));
                Fx.Glow(FxLayer.Impact, c, Moss, 360, 0.35f, 1.8f, d, 0.15f);
                var cl = Fx.Glints(Sap, Moss); cl.count = 4; cl.radius = 150; cl.speedMax = 40; cl.sizeMin = 34; cl.sizeMax = 54;
                Fx.Emit(FxLayer.Impact, c, cl);
                var lv = Fx.Sparks(Moss, Sap); lv.shape = FxShape.Leaf; lv.stretch = false; lv.count = 10; lv.speedMin = 200; lv.speedMax = 500; lv.gravity = 500; lv.spin = 540; lv.radius = 90; lv.intensity = 2f; lv.sizeMin = 14; lv.sizeMax = 22;
                Fx.Emit(FxLayer.Impact, c, lv);
                s.fx.CardGlow(i, 0.5f);
            }
            Fx.Flash(Moss, 0.15f);
        }

        public override float ResultShotDelay => 0.15f;
    }
}
