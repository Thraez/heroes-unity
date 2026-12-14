using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// ban (Wren Gloamweaver, Eclipse). Storyboard section 5: a dark thread is drawn down out of the sky to her hand; as
    /// the band shuts the gems of the colour about to be banned get a violet warning ring, a pale corona opens over the
    /// boss, the boss panel falls to dusk and a black moon slides across the light, reaching totality on the impact with a
    /// diamond-ring flare, a crescent cut across the boss and the painted -fx plate added over the panel (IF 1 in plum,
    /// S4, H2). Then moths stream out of the moon: one to every gem of the banned colour, which it veils in violet and
    /// drains of colour before perching on it, and one with a long trail to the ban tag in the strip row, so the player
    /// sees where the rule lives. A dark thread ribbon snaps taut along the board's top edge carrying the banned gem,
    /// struck through. No ban (the extra is absent): the eclipse, the cut and the stray moths play alone. The painted
    /// plate is an extra layer; every other piece is drawn in code. Numbers in <see cref="BanTuning"/>.
    /// </summary>
    public sealed class Ban : AbilityFx
    {
        public override string Kind => "ban";
        int guess = -1;

        static Vector2 Sky(CineShot s, BanTuning u) => s.Boss + u.skyOffset;

        public override void Begin(CineShot s)
        {
            guess = BanSig.Predict(s.G, s.hero);
            if (s.charImg == null) return;
            var u = Tuning<BanTuning>.I; Color Dusk = u.dusk;
            var host = s.charImg;
            // the thread: a thin dark-violet line pulled down from above the band to her hand
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Square), Vector2.zero, Vector2.one, Fx.Hdr(Dusk, 0), FxMat.Add(2.2f), 9f, (it, p) =>
            {
                if (host == null) return;
                var hand = s.ToPlay(host, u.hand);
                float k = Ease.OutCubic(s.Win(0.15f, 0.5f));
                float fade = 1 - s.Win(0.58f, 0.64f);
                float len = u.threadLength * k;
                it.rt.pivot = new Vector2(0.5f, 0);
                it.rt.anchoredPosition = hand;
                it.rt.localRotation = Quaternion.Euler(0, 0, u.threadSwing * Mathf.Sin(s.t * 9f));
                it.rt.sizeDelta = new Vector2(u.threadWidth, len);
                it.img.color = Fx.Hdr(Dusk, fade);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(Dusk, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = s.Win(0.2f, 0.5f) * (1 - s.Win(0.58f, 0.64f));
                it.rt.anchoredPosition = s.ToPlay(host, u.hand);
                it.rt.sizeDelta = Vector2.one * (u.handGlowBase + u.handGlowGain * k);
                it.img.color = Fx.Hdr(Dusk, k);
            }, 0, true));
        }

        /// <summary>Board cells holding a gem of colour <paramref name="c"/>, top row first.</summary>
        static List<int> CellsOf(Game g, int c)
        {
            var list = new List<int>();
            if (g == null || g.gems == null || c < 0) return list;
            for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == c) list.Add(j);
            return list;
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            var u = Tuning<BanTuning>.I;
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.dusk * u.vignetteDim, s.Win(0.15f, 0.5f));
            if (s.At(0.62f, "eclipse")) Eclipse(s, u);

            // the warning: every gem of the colour about to be banned rings once in violet, in a quick ripple
            if (s.At(u.markAt, "mark"))
            {
                guess = BanSig.Predict(s.G, s.hero);
                var cells = CellsOf(s.G, guess);
                for (int i = 0; i < cells.Count; i++)
                {
                    var at = HeroesFx.Cell(cells[i]); float d = 0.015f * i;
                    s.Own(Fx.Ring(FxLayer.Impact, at, u.dusk, 50, 115, 0.24f, 2.8f, true, d));
                    s.Own(Fx.Glow(FxLayer.Impact, at, u.dusk, 200, 0.2f, 2.4f, d, 0.3f));
                }
            }
        }

        void Eclipse(CineShot s, BanTuning u)
        {
            Color Corona = u.corona, Dusk = u.dusk, Moon = u.moon, PanelDusk = u.panelDusk;
            var sky = Sky(s, u);
            Fx.Glow(FxLayer.Impact, s.CardTop + u.fromOffset, Dusk, u.fromGlowSize, 0.18f, 3f);

            // dusk over the boss panel: it darkens as the moon covers the light, then lifts part way after the hit
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.CineBack, null, u.panelCentre, u.panelSize, new Color(PanelDusk.r, PanelDusk.g, PanelDusk.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float a = u.duskAlpha * Ease.InOutSine(s.Win(0.64f, 0.9f));
                if (s.impacted) a = Mathf.Lerp(u.duskAlpha, u.duskAfter, Ease.Win(s.SinceImpact, 0.05f, 0.25f));
                it.img.color = new Color(PanelDusk.r, PanelDusk.g, PanelDusk.b, a);
            }, 0, true)));

            // the corona: a pale disc and a thin ring that open over the boss
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), sky, Vector2.one * 10, Fx.Hdr(Corona, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                float k = Ease.OutCubic(s.Win(0.62f, 0.78f));
                float tot = s.impacted ? Ease.Bump(Ease.Win(s.SinceImpact, 0, 0.3f), 0.15f) : 0;
                float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.2f, 0.42f) : 1;
                it.rt.sizeDelta = Vector2.one * (u.coronaSize * k + u.coronaTotalityGain * tot);
                it.img.color = Fx.Hdr(Corona, (u.coronaAlphaBase * k + u.coronaAlphaTotality * tot) * fade);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), sky, Vector2.one * 10, Fx.Hdr(Corona, 0), FxMat.Add(3f), 9f, (it, p) =>
            {
                float k = Ease.OutCubic(s.Win(0.62f, 0.78f));
                float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.2f, 0.42f) : 1;
                it.rt.sizeDelta = Vector2.one * u.coronaRingSize * k;
                it.img.color = Fx.Hdr(Corona, k * fade);
            }, 0, true));
            // the moon: a black disc that slides across and covers the corona exactly at impact
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), sky, Vector2.one * u.moonSize, new Color(Moon.r, Moon.g, Moon.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float mv = Ease.OutCubic(s.Win(0.64f, 0.9f));
                it.rt.anchoredPosition = sky + new Vector2(Mathf.Lerp(u.moonStart.x, 0, mv), Mathf.Lerp(u.moonStart.y, 0, mv));
                float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.25f, 0.42f) : 1;
                it.img.color = new Color(Moon.r, Moon.g, Moon.b, Mathf.Min(1, s.Win(0.64f, 0.7f) * 1.5f) * fade);
            }, 0, true));
            s.S.Shake(1);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<BanTuning>.I; Color Corona = u.corona, Dusk = u.dusk, Moon = u.moon;
            var at = s.Boss; var sky = Sky(s, u);
            Fx.ImpactFrame(s.shadow, at, Dusk, s.BossTargets, 1, kit: true);
            s.S.Shake(4, Vector2.down);
            s.S.HitStop(2);
            s.S.Punch(at, 0.7f);
            s.S.PostPulse(0.8f);

            // the painted plate first, so everything below draws over it
            BanSig.Plate(s, u, sky);

            // the crescent cut: a dark curved slash across the boss with a pale lit edge, swept open in a few frames
            var cut = u.cutSize; float ang = u.cutAngle, open = Mathf.Max(0.01f, u.cutOpen); var cf = u.cutFade;
            var edgeOff = (Vector2)(Quaternion.Euler(0, 0, ang) * new Vector2(0, cut.y * 0.2f));
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at, cut, new Color(Moon.r, Moon.g, Moon.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float w = Ease.OutExpo(Ease.Win(s.SinceImpact, 0, open));
                float fade = 1 - Ease.Win(s.SinceImpact, cf.x, cf.y);
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.sizeDelta = new Vector2(cut.x * (0.3f + 0.7f * w), cut.y);
                it.img.color = new Color(Moon.r, Moon.g, Moon.b, 0.9f * fade);
            }, 0, true)));
            var lit = Color.Lerp(Corona, Dusk, 0.3f);
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at + edgeOff, cut, Fx.Hdr(lit, 0), FxMat.Add(4f), 9f, (it, p) =>
            {
                float w = Ease.OutExpo(Ease.Win(s.SinceImpact, 0, open));
                float fade = 1 - Ease.Win(s.SinceImpact, cf.x, cf.y);
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.sizeDelta = new Vector2(cut.x * (0.3f + 0.7f * w) * 0.96f, cut.y * 0.5f);
                it.img.color = Fx.Hdr(lit, fade);
            }, 0, true)));

            // totality: the diamond ring flare on the moon's edge, and a ring of shadow rolling out
            var diamond = sky + u.diamondOffset;
            Fx.Glow(FxLayer.Impact, diamond, Corona, u.diamondGlowSize, 0.3f, 4f, 0, 0.1f);
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), diamond, Vector2.one * 10, Fx.Hdr(Corona, 0), FxMat.Add(4.5f), 0.36f, (it, p) =>
            {
                float k = Ease.Bump(p, 0.12f);
                it.rt.sizeDelta = Vector2.one * u.diamondStarSize * k;
                it.rt.localRotation = Quaternion.Euler(0, 0, 15 + p * u.diamondStarSpin);
                it.img.color = Fx.Hdr(Corona, k);
            }, 0, true)));
            Fx.Ring(FxLayer.Impact, sky, Dusk, u.shadowRingFrom, u.shadowRingTo, 0.4f, 2.6f);
            Fx.Ring(FxLayer.Impact, at, Corona, u.coronaRingFrom, u.coronaRingTo, 0.3f, 3f, true, 0.04f);
            var motes = Fx.Embers(Dusk, Corona); motes.count = u.moteCount; motes.radius = u.moteRadius; motes.gravity = u.moteGravity; motes.lifeMin = u.moteLifeMin; motes.lifeMax = u.moteLifeMax;
            Fx.Emit(FxLayer.Impact, at, motes);

            // stray moths scatter out of the moon whatever the result
            for (int i = 0; i < u.strays; i++)
            {
                float a = (i * 360f / Mathf.Max(1, u.strays) + 20 + Fx.Rand(-15, 15)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                BanSig.Moth(s, u, sky + dir * u.moonSize * 0.4f, sky + dir * u.strayReach * Fx.Rand(0.8f, 1.1f), (i % 2 == 0 ? 1 : -1) * 90, 0.01f * i, u.strayTravel, u.mothSize * 0.8f, false, null, 0.8f);
            }

            // the banned colour: the rules' pick, or in a Lab preview (no rules behind it) the same guess
            int c = sp.Has("ban") ? sp.Int("ban") : s.preview ? guess : -1;
            if (c < 0) return;
            c = Mathf.Clamp(c, 0, 4);
            Ribbon(s, u, c);

            // a moth to every gem of the banned colour; each veils its gem as it lands and perches on it
            var game = s.G; var cells = CellsOf(game, c);
            float stagger = cells.Count > 1 ? Mathf.Min(u.mothStagger, u.mothSpread / (cells.Count - 1)) : 0;
            var mothC = u.moth;
            for (int i = 0; i < cells.Count; i++)
            {
                int j = cells[i]; var cell = HeroesFx.Cell(j);
                var to = cell + u.perch;
                var dir = to - sky; dir = dir.sqrMagnitude > 1 ? dir.normalized : Vector2.down;
                float launch = stagger * i, land = launch + u.mothTravel;
                int sg = game.sg != null && j < game.sg.Length ? game.sg[j] : 0;
                BanSig.Veil(s, u, j, c, sg, land);
                BanSig.Moth(s, u, sky + dir * u.moonSize * 0.45f, to, (cell.x < sky.x ? -1 : 1) * u.mothBend * 0.5f, launch, u.mothTravel, u.mothSize, true, () =>
                {
                    Fx.Ring(FxLayer.Impact, cell, Dusk, 40, 135, 0.24f, 2.8f, true);
                    var dust = Fx.Glints(mothC, Dusk).Count(3); dust.sizeMin = 20; dust.sizeMax = 36;
                    Fx.Emit(FxLayer.Impact, cell, dust);
                });
            }

            // the tag moth: a bigger moth with a long trail that hits the ban tag in the strip row
            var tag = u.tag; float bar = u.tagBar, tagLand = u.tagTravel;
            BanSig.Moth(s, u, sky + new Vector2(u.moonSize * 0.45f, -u.moonSize * 0.2f), tag, -u.mothBend, 0, u.tagTravel, u.tagMothSize, false, () =>
            {
                Fx.Glow(FxLayer.Impact, tag, Dusk, 380, 0.3f, 3f, 0, 0.1f);
                Fx.Ring(FxLayer.Impact, tag, Dusk, 60, 300, 0.32f, 3f, true, 0, 0.32f);
                var gl = Fx.Glints(mothC, Dusk).Count(6); gl.radius = 90;
                Fx.Emit(FxLayer.Impact, tag, gl);
            });
            // the light bar under the tag, drawn out from its middle on the hit and held to the end of the shot
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), tag + new Vector2(0, -24), new Vector2(10, 6), Fx.Hdr(Dusk, 0), FxMat.Add(3f), 9f, (it, p) =>
            {
                float w = Ease.OutExpo(Ease.Win(s.SinceImpact, tagLand, tagLand + 0.06f));
                it.rt.sizeDelta = new Vector2(bar * w, 6);
                it.img.color = Fx.Hdr(Dusk, w);
            }, 0, true)));
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), tag, new Vector2(bar * 1.4f, 120), Fx.Hdr(Dusk, 0), FxMat.Add(1.6f), 9f, (it, p) =>
            {
                float w = Ease.Win(s.SinceImpact, tagLand, tagLand + 0.05f) * (1 - 0.5f * Ease.Win(s.SinceImpact, tagLand + 0.1f, tagLand + 0.25f));
                it.img.color = Fx.Hdr(Dusk, 0.7f * w);
            }, 0, true)));
        }

        /// <summary>The ribbon across the board's top edge, stopping where the ban tag starts, with the banned gem struck through.</summary>
        static void Ribbon(CineShot s, BanTuning u, int c)
        {
            Color Corona = u.corona, Dusk = u.dusk, Moon = u.moon;
            var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            var mid = new Vector2(u.ribbonX, u.edge);
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), mid, new Vector2(10, u.ribbonHeight), new Color(Moon.r, Moon.g, Moon.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.04f, 0.16f), 1.4f);
                float sag = u.ribbonSag * (1 - Ease.OutCubic(Ease.Win(s.SinceImpact, 0.04f, 0.2f)));
                it.rt.anchoredPosition = mid + new Vector2(0, -sag);
                it.rt.sizeDelta = new Vector2(u.ribbonWidth * Mathf.Clamp01(k), u.ribbonHeight);
                it.img.color = new Color(u.ribbonColour.r, u.ribbonColour.g, u.ribbonColour.b, u.ribbonAlpha * Mathf.Clamp01(k * 2));
            }, 0, true)));
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), mid, new Vector2(10, u.lineHeight), Fx.Hdr(Dusk, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.04f, 0.16f), 1.4f);
                float sag = u.ribbonSag * (1 - Ease.OutCubic(Ease.Win(s.SinceImpact, 0.04f, 0.2f)));
                it.rt.anchoredPosition = mid + new Vector2(0, -sag + u.lineLift);
                it.rt.sizeDelta = new Vector2(u.ribbonWidth * Mathf.Clamp01(k), u.lineHeight);
                it.img.color = Fx.Hdr(Dusk, Mathf.Clamp01(k));
            }, 0, true)));
            // the banned gem hangs from the ribbon's centre, then the strike draws across it
            var gemAt = mid + u.gemOffset;
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), gemAt, Vector2.one * 10, Fx.Hdr(glow, 0), FxMat.Add(2.2f), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.08f, 0.2f), 2f);
                it.rt.sizeDelta = Vector2.one * u.gemGlowSize * k;
                it.img.color = Fx.Hdr(core, u.gemGlowAlpha * Mathf.Clamp01(k));
            }, 0, true)));
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Gem), gemAt, Vector2.one * 10, Fx.Hdr(core, 0), FxMat.Alpha(1.2f), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.08f, 0.2f), 2f);
                float dim = 1 - u.gemDim * Ease.Win(s.SinceImpact, 0.2f, 0.3f);
                it.rt.sizeDelta = Vector2.one * u.gemSize * k;
                it.img.color = new Color(core.r * dim, core.g * dim, core.b * dim, Mathf.Clamp01(k));
            }, 0, true)));
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), gemAt, new Vector2(10, u.strikeHeight), Fx.Hdr(Corona, 0), FxMat.Add(3.5f), 9f, (it, p) =>
            {
                float k = Ease.OutExpo(Ease.Win(s.SinceImpact, 0.18f, 0.26f));
                it.rt.localRotation = Quaternion.Euler(0, 0, u.strikeAngle);
                it.rt.sizeDelta = new Vector2(u.strikeLength * k, u.strikeHeight);
                it.img.color = Fx.Hdr(Color.Lerp(Corona, u.strikeTint, 0.5f), k);
            }, 0, true)));
            s.S.After(0.18f, () => Fx.Emit(FxLayer.Impact, gemAt, Fx.Glints(Corona, glow).Count(u.glintCount)), true);
        }
    }
}
