using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// stash (Quill Marrow, Stash). Storyboard section 5, FAST column: ink curls gather on her hand with a sly glint; at
    /// the cut a quill flicks off the card in a quick, thin streak to the boss; a small hit (IF 1 in plum, S3, H1, a few
    /// ink flecks). The real beat is the pickpocket: the chosen gem's ghost pops up out of its cell, spins, and is
    /// flicked in a high arc into her card, which winks and stamps "STASHED"; the cell gets a refill glint. With no free
    /// gem (no <c>cell</c> extra) only the jab plays.
    /// </summary>
    public sealed class Stash : AbilityFx
    {
        public override string Kind => "stash";
        FxItem quill;

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var u = Tuning<StashTuning>.I;
            var host = s.charImg;
            // a sly glint that winks twice on her hand
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Star), Vector2.zero, Vector2.one * 10, Fx.Hdr(u.gleam, 0), FxMat.Add(u.glintIntensity), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.Bump(s.Win(0.3f, 0.4f), 0.3f) + Ease.Bump(s.Win(0.46f, 0.56f), 0.3f);
                it.rt.anchoredPosition = s.ToPlay(host, u.hand);
                it.rt.localRotation = Quaternion.Euler(0, 0, s.t * u.glintSpin);
                it.rt.sizeDelta = Vector2.one * u.glintSize * k;
                it.img.color = Fx.Hdr(u.gleam, Mathf.Clamp01(k));
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<StashTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.dusk * u.vignetteDim, s.Win(0.15f, 0.5f));
            if (s.charImg != null && s.At(0.16f, "ink"))
            {
                var at = s.ToPlay(s.charImg, u.hand);
                var curls = Fx.Smoke(new Color(u.ink.r, u.ink.g, u.ink.b, u.curlAlpha)); curls.count = u.curlCount; curls.inward = u.curlInward; curls.orbit = u.curlOrbit; curls.lifeMin = u.curlLifeMin; curls.lifeMax = u.curlLifeMax; curls.sizeMin = u.curlSizeMin; curls.sizeMax = u.curlSizeMax; curls.gravity = 0; curls.sizeGrow = u.curlSizeGrow;
                s.Own(Fx.Emit(FxLayer.CineFront, at, curls));
                var m = Fx.Motes(u.dusk, u.gleam); m.count = u.moteCount; m.inward = u.moteInward; m.orbit = u.moteOrbit; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax; m.sizeMin = u.moteSizeMin; m.sizeMax = u.moteSizeMax;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
            }

            if (s.At(0.62f, "release"))
            {
                // the quill: a thin fast streak, no flare to speak of, a flick rather than a shot
                var from = s.CardTop + u.fromOffset;
                Fx.Ring(FxLayer.Impact, from, u.dusk, u.ringR0, u.ringR1, u.ringLife, u.ringIntensity, true);
                quill = s.Own(Fx.Bolt(FxLayer.Impact, from, s.Boss + u.hitOffset, u.gleam, u.quillLife, u.quillWidth, -90, null, FxShape.Spark, u.quillIntensity, 10, 0, true, true));
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<StashTuning>.I;
            if (quill != null && quill.Alive) Object.Destroy(quill.go);
            var at = s.Boss + u.hitOffset;
            Fx.ImpactFrame(s.shadow, at, u.dusk, s.BossTargets, 1, kit: true);
            s.S.Shake(3, Vector2.up);
            s.S.HitStop(1);
            s.S.PostPulse(0.5f);
            Fx.Glow(FxLayer.Impact, at, u.gleam, u.hitGlowSize, u.hitGlowLife, u.hitGlowIntensity, 0, u.hitGlowPeak);
            Fx.Ring(FxLayer.Impact, at, u.dusk, u.hitRingR0, u.hitRingR1, u.hitRingLife, u.hitRingIntensity, true);
            var flecks = new FxBurst { count = u.fleckCount, lifeMin = u.fleckLifeMin, lifeMax = u.fleckLifeMax, speedMin = u.fleckSpeedMin, speedMax = u.fleckSpeedMax, sizeMin = u.fleckSizeMin, sizeMax = u.fleckSizeMax, gravity = u.fleckGravity, shape = FxShape.Dot, additive = false, intensity = u.fleckIntensity }.Cols(u.ink, u.fleckInk);
            Fx.Emit(FxLayer.Impact, at, flecks);

            if (!sp.Has("cell")) return;
            int j = sp.Int("cell");
            if (j < 0 || j >= 25) return;
            var cell = HeroesFx.Cell(j);
            var card = s.CardTop + u.cardOffset;
            var core = HeroesPalette.Core(s.c);
            // the lift: a ghost of the gem pops up out of its cell (the board already shows the refill underneath)
            Fx.Ring(FxLayer.Impact, cell, u.gleam, u.cellRingR0, u.cellRingR1, u.cellRingLife, u.cellRingIntensity, true);
            Fx.Emit(FxLayer.Impact, cell, Fx.Glints(u.gleam, u.dusk).Count(u.cellGlintCount));
            const float lift = 0.08f, fly = 0.24f;
            float peak = Mathf.Max(cell.y, card.y) + u.arcPeak;
            Vector2 Path(float since)
            {
                if (since < lift) return cell + new Vector2(0, u.liftHeight * Ease.OutCubic(since / lift));
                float arc = Mathf.Clamp01((since - lift) / fly);
                var a = cell + new Vector2(0, u.liftHeight);
                var mid = new Vector2((a.x + card.x) / 2, peak);
                return Vector2.Lerp(Vector2.Lerp(a, mid, arc), Vector2.Lerp(mid, card, arc), arc);
            }
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), cell, Vector2.one * 10, Fx.Hdr(u.dusk, 0), FxMat.Add(u.ghostIntensity), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                float gone = since > lift + fly ? 0 : 1;
                it.rt.anchoredPosition = Path(since);
                it.rt.sizeDelta = Vector2.one * u.ghostSize;
                it.img.color = Fx.Hdr(u.dusk, u.ghostAlpha * gone);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Gem), cell, Vector2.one * 10, core, FxMat.Alpha(u.gemMat), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                float gone = since > lift + fly ? 0 : 1;
                float arc = Mathf.Clamp01((since - lift) / fly);
                it.rt.anchoredPosition = Path(since);
                it.rt.localRotation = Quaternion.Euler(0, 0, -u.gemSpin * Ease.InQuad(arc));
                it.rt.sizeDelta = Vector2.one * Mathf.Lerp(u.gemSizeStart, u.gemSizeEnd, arc) * (since < lift ? 1 + u.gemPop * Ease.Bump(since / lift, 0.5f) : 1);
                it.img.color = new Color(core.r, core.g, core.b, gone);
            }, 0, true));
            // a sparkle trail behind the flicked gem
            for (int i = 0; i < u.trailSteps; i++)
            {
                float when = lift + fly * (i + 0.5f) / u.trailSteps;
                s.S.After(when, () => Fx.Emit(FxLayer.Impact, Path(when), Fx.Glints(u.gleam, u.dusk).Count(u.trailGlintCount)), true);
            }
            // the catch: the card winks, a ring snaps shut on it, and the word lands
            s.S.After(lift + fly, () =>
            {
                Fx.Glow(FxLayer.Impact, card, u.gleam, u.catchGlowSize, u.catchGlowLife, u.catchGlowIntensity);
                Fx.Ring(FxLayer.Impact, card, u.dusk, u.catchRingR0, u.catchRingR1, u.catchRingLife, u.catchRingIntensity, true);
                Fx.Emit(FxLayer.Impact, card, Fx.Glints(u.gleam, u.dusk).Count(u.catchGlintCount));
                if (s.fx != null) { s.fx.CardGlow(s.slot, u.cardGlow); if (s.fx.Numbers != null) s.fx.Numbers.Pop("STASHED", card + u.wordOffset, u.gleam, u.wordSize, u.wordLife, u.wordRise, u.wordPop); }
            }, true);
            // the refill under the old cell gets its own small glint so the swap reads
            s.S.After(0.1f, () => Fx.Glow(FxLayer.Impact, cell, u.gleam, u.refillGlowSize, u.refillGlowLife, u.refillGlowIntensity), true);
        }
    }
}
