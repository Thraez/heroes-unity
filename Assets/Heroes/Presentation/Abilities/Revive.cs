using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// revive (Brann Ashward, Rekindle). Storyboard section 6, FAST column: over every downed card a half-formed ember
    /// figure smoulders up out of the ash (a flickering flame silhouette, embers streaming upward, twice the motes of a
    /// normal cast) under a low ember vignette. At the cut a phoenix spark arcs high from Brann's card to each fallen
    /// card, and a warm wash starts over the standing ones. Impact: cinders hit the boss (S3, H1); on each fallen card a
    /// flame pillar erupts, two wings of fire flare open, a ring bursts and a fountain of sparks rises; standing cards get
    /// a softer heal pulse with plus glyphs. With nobody down the phoenix rises on Brann's own card so the cast still reads.
    /// </summary>
    public sealed class Revive : AbilityFx
    {
        public override string Kind => "revive";
        static readonly Color Ember = new Color(1f, 0.42f, 0.16f);
        static readonly Color Flame = new Color(1f, 0.72f, 0.32f);
        static readonly Color WhiteGold = new Color(1f, 0.94f, 0.78f);
        static readonly Color Ash = new Color(0.2f, 0.12f, 0.1f);
        static readonly Color Mend = new Color(1f, 0.82f, 0.55f);
        readonly List<int> fallen = new List<int>();
        readonly List<int> standing = new List<int>();
        readonly List<FxItem> sparks = new List<FxItem>();

        public override void Begin(CineShot s)
        {
            // read who is down now: by the impact the rules have already raised them
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (KindsBKit.Downed(g, i)) fallen.Add(i);
                else if (KindsBKit.Standing(g, i)) standing.Add(i);
            }
            foreach (int i in fallen)
            {
                var c = HeroesFx.Card(i); float ph = i * 1.3f;
                // the half-formed figure: a tall flame silhouette that smoulders up and flickers
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c, Vector2.one * 10, Fx.Hdr(Ember, 0), FxMat.Add(2.2f), 9f, (it, p) =>
                {
                    float form = Ease.OutCubic(s.Win(0.12f, 0.6f));
                    float flick = 0.8f + 0.2f * Mathf.Sin(s.t * 31f + ph) * Mathf.Sin(s.t * 13f);
                    it.rt.sizeDelta = new Vector2(150, 160 + 300 * form) * (0.95f + 0.05f * flick);
                    it.rt.anchoredPosition = c + new Vector2(0, -120 + 150 * form);
                    float a = form * flick * (1 - s.Win(0.86f, 0.92f));
                    it.img.color = Fx.Hdr(Color.Lerp(Ember, Flame, form * 0.6f), 0.85f * a);
                }, 0, true));
                // a hot core where the heart would be
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c + new Vector2(0, 40), Vector2.one * 10, Fx.Hdr(WhiteGold, 0), FxMat.Add(3.5f), 9f, (it, p) =>
                {
                    float form = Ease.InQuad(s.Win(0.3f, 0.88f));
                    it.rt.sizeDelta = Vector2.one * (30 + 90 * form) * (1 + 0.15f * Mathf.Sin(s.t * 26f + ph));
                    it.img.color = Fx.Hdr(WhiteGold, form * (1 - s.Win(0.88f, 0.92f)));
                }, 0, true));
            }
        }

        public override void Tick(CineShot s)
        {
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Ember * 0.4f, s.Win(0.12f, 0.45f));
            if (s.At(0.14f, "ash"))
            {
                foreach (int i in fallen)
                {
                    var c = HeroesFx.Card(i);
                    // twice the motes: embers stream up out of the ash all through the wind-up
                    var e = Fx.Embers(Ember, Flame); e.rate = 60; e.duration = 0.5f; e.radius = 80; e.gravity = -500; e.lifeMin = 0.5f; e.lifeMax = 0.8f; e.sizeMin = 8; e.sizeMax = 16;
                    s.Own(Fx.Emit(FxLayer.Impact, c + new Vector2(0, -180), e));
                    var m = Fx.Motes(Flame, WhiteGold); m.count = 24; m.inward = 200; m.orbit = 160; m.lifeMin = 0.45f; m.lifeMax = 0.55f;
                    s.Own(Fx.Emit(FxLayer.Impact, c + new Vector2(0, 40), m));
                }
                // Brann's lantern-staff kindles on his card
                s.Own(Fx.Glow(FxLayer.Impact, s.CardTop, Flame, 260, 0.6f, 2.2f, 0, 0.5f));
            }
            if (s.At(0.5f, "wash"))
                foreach (int i in standing) s.Own(Fx.Glow(FxLayer.Impact, HeroesFx.Card(i), Mend, 300, 0.5f, 1.4f, 0, 0.6f));

            if (s.At(0.62f, "release"))
            {
                var from = s.CardTop + new Vector2(0, 30);
                Fx.Glow(FxLayer.Impact, from, WhiteGold, 340, 0.22f, 3.5f);
                Fx.Ring(FxLayer.Impact, from, Flame, 30, 220, 0.25f, 3f);
                foreach (int i in fallen)
                    sparks.Add(s.Own(Fx.Bolt(FxLayer.Impact, from, HeroesFx.Card(i) + new Vector2(0, 40), WhiteGold, 0.27f, 70, 380, null, FxShape.Star, 4f, 14, 0, true, true)));
                // a warm ripple over the living
                foreach (int i in standing) Fx.Ring(FxLayer.Impact, HeroesFx.Card(i), Mend, 40, 180, 0.4f, 1.8f, true);
            }
        }

        void Phoenix(CineShot s, int i, float scale, float d)
        {
            var c = HeroesFx.Card(i);
            KindsBKit.Pillar(c + new Vector2(0, -230), Flame, 170 * scale, 720 * scale, 0.5f, 2.8f, d, true);
            KindsBKit.Pillar(c + new Vector2(0, -230), WhiteGold, 70 * scale, 560 * scale, 0.4f, 3.6f, d, true);
            Fx.Ring(FxLayer.Impact, c, Flame, 50, 300 * scale, 0.4f, 3f, false, d);
            Fx.Ring(FxLayer.Impact, c + new Vector2(0, -225), Ember, 40, 260 * scale, 0.4f, 2.5f, false, d, 0.3f);
            // two wings of fire flaring open from the heart
            for (int side = -1; side <= 1; side += 2)
            {
                float sd = side;
                var root = c + new Vector2(0, 60);
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), root, new Vector2(10, 10), Fx.Hdr(Flame, 0), FxMat.Add(3f), 0.45f, (it, p) =>
                {
                    float open = Ease.OutBack(Ease.Win(p, 0, 0.45f), 1.4f);
                    it.rt.pivot = new Vector2(0, 0.3f);   // mirrored by the negative x scale on the left wing
                    it.rt.localScale = new Vector3(sd, 1, 1);
                    it.rt.localRotation = Quaternion.Euler(0, 0, sd * (-10 + 45 * (1 - open)));
                    it.rt.sizeDelta = new Vector2(260 * scale * open, 130 * scale * (0.6f + 0.4f * open));
                    it.rt.anchoredPosition = root;
                    it.img.color = Fx.Hdr(Color.Lerp(WhiteGold, Ember, p), 1 - Ease.InQuad(Ease.Win(p, 0.4f, 1)));
                }, d, true);
            }
            var up = Fx.Sparks(WhiteGold, Flame); up.count = Mathf.RoundToInt(22 * scale); up.angle = 90; up.arc = 50; up.gravity = 700; up.speedMin = 600; up.speedMax = 1200;
            Fx.Emit(FxLayer.Impact, c + new Vector2(0, -120), up);
            var em = Fx.Embers(Ember, Flame); em.count = Mathf.RoundToInt(30 * scale); em.radius = 100; em.gravity = -320; em.lifeMin = 0.5f; em.lifeMax = 0.9f;
            Fx.Emit(FxLayer.Impact, c, em);
            Fx.Glow(FxLayer.Impact, c, WhiteGold, 420 * scale, 0.3f, 3.2f, d, 0.1f);
            s.Own(KindsBKit.CardFrame(i, Flame, 0.45f, 3f, 10, d));
            s.fx.CardGlow(i, 0.5f);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            foreach (var b in sparks) if (b != null && b.Alive) Object.Destroy(b.go);
            // the boss: cinders, light
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, Flame, s.BossTargets, 1, false, 0.7f, kit: true);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.7f);
            Fx.Glow(FxLayer.Impact, at, Flame, 520, 0.3f, 3f);
            Fx.Ring(FxLayer.Impact, at, Ember, 40, 380, 0.35f, 3f);
            var cinders = Fx.Embers(Ember, Flame); cinders.count = 24; cinders.radius = 140; cinders.speedMax = 420; cinders.lifeMin = 0.5f; cinders.lifeMax = 0.9f;
            Fx.Emit(FxLayer.Impact, at, cinders);
            var ash = Fx.Smoke(new Color(Ash.r, Ash.g, Ash.b, 0.6f)); ash.count = 6; ash.lifeMin = 0.5f; ash.lifeMax = 0.7f;
            Fx.Emit(FxLayer.Impact, at, ash);

            // the star: the fallen rise
            if (fallen.Count > 0)
            {
                for (int q = 0; q < fallen.Count; q++) Phoenix(s, fallen[q], 1f, 0.04f * q);
                Fx.Flash(Ember, 0.25f);
            }
            else Phoenix(s, s.slot, 0.75f, 0);
            // a softer pulse on everyone still standing
            foreach (int i in standing)
            {
                if (fallen.Count == 0 && i == s.slot) continue;
                var c = HeroesFx.Card(i);
                Fx.Ring(FxLayer.Impact, c, Mend, 40, 200, 0.4f, 2f, true, 0.05f);
                Fx.Glow(FxLayer.Impact, c, Mend, 280, 0.35f, 1.8f, 0.05f, 0.2f);
                KindsBKit.Plus(c + KindsBKit.HpBar + new Vector2(0, 30), Mend, 36, 0.45f, 100, 0.06f);
                var m = Fx.Embers(Mend, WhiteGold); m.count = 8; m.radius = 70; m.gravity = -260; m.lifeMin = 0.4f; m.lifeMax = 0.7f;
                Fx.Emit(FxLayer.Impact, c, m);
                s.fx.CardGlow(i, 0.4f);
            }
        }

        public override float ResultShotDelay => 0.2f;
    }
}
