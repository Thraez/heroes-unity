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
    /// S4, H2). Then moths (the butterfly cut from her -fx plate, tinted violet, or a code-drawn
    /// moth when there is no plate) stream out of the moon: one to every gem of the banned colour, which it veils in violet and
    /// drains of colour before perching on it, and one with a long trail to the ban tag in the strip row, where a violet
    /// ellipse opens round the tag, so the player sees where the rule lives. A dark thread ribbon snaps taut along the board's top edge carrying the banned gem,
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

            // the warning: every gem of the colour about to be banned gets a violet ring over a soft glow, popping in as a
            // quick ripple, pulsing until the veils land after the hit
            if (s.At(u.markAt, "mark"))
            {
                guess = BanSig.Predict(s.G, s.hero);
                var cells = CellsOf(s.G, guess);
                for (int i = 0; i < cells.Count; i++) Mark(s, u, HeroesFx.Cell(cells[i]), u.markAt + 0.015f * i);
            }
        }

        /// <summary>One warning ring on a gem from timeline second <paramref name="from"/>: a 6 px violet line that pulses in alpha, and a glow behind it.</summary>
        static void Mark(CineShot s, BanTuning u, Vector2 at, float from)
        {
            Color ring = u.markRing, glowC = u.markGlow; float lo = u.markAlphaMin, hz = u.markPulseHz, ga = u.markGlowAlpha; var o = u.markOut;
            float In(float t) => Ease.Win(t, from, from + 0.05f);
            float Out() => s.impacted ? 1 - Ease.Win(s.SinceImpact, o.x, o.y) : 1;
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.markGlowSize, Fx.Hdr(glowC, 0), FxMat.Add(1f), 9f, (it, p) =>
            {
                it.img.color = Fx.Hdr(glowC, ga * In(s.t) * Out());
            }, 0, true)));
            float box = BanSig.RingBox(u.markRingSize, u.markRingWidth);
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, BanSig.RingSprite(u.markRingSize, u.markRingWidth), at, Vector2.one * box, new Color(ring.r, ring.g, ring.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float k = In(s.t);
                // pops from 0.8 to full size as it fades in; the pulse starts at its brightest
                it.rt.localScale = Vector3.one * (0.8f + 0.2f * Ease.OutBack(k, 2f));
                float pulse = Mathf.Lerp(lo, 1, 0.5f + 0.5f * Mathf.Cos(2 * Mathf.PI * hz * Mathf.Max(0, s.t - from)));
                it.img.color = new Color(ring.r, ring.g, ring.b, pulse * k * Out());
            }, 0, true)));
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
            var u = Tuning<BanTuning>.I; Color Corona = u.corona, Dusk = u.dusk;
            var at = s.Boss; var sky = Sky(s, u);
            Fx.ImpactFrame(s.shadow, at, Dusk, s.BossTargets, 1, kit: true);
            s.S.Shake(4, Vector2.down);
            s.S.HitStop(2);
            s.S.Punch(at, 0.7f);
            s.S.PostPulse(0.8f);

            // the painted plate first, so everything below draws over it
            BanSig.Plate(s, u, sky);

            // the crescent cut: a dark violet curved slash across the boss with a pale violet lit edge along its outer side,
            // swept open in a few frames. The lit copy sits under the body, moved out by the edge width, so only that much
            // of it shows. Both alpha blended in their own colours, so the cut stays dark instead of blooming white.
            var cut = u.cutSize; float ang = u.cutAngle, open = Mathf.Max(0.01f, u.cutOpen); var cf = u.cutFade;
            Color body = u.cutBody, edge = u.cutEdge;
            var edgeOff = (Vector2)(Quaternion.Euler(0, 0, ang) * new Vector2(0, u.cutEdgeWidth));
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at + edgeOff, cut, new Color(edge.r, edge.g, edge.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float w = Ease.OutExpo(Ease.Win(s.SinceImpact, 0, open));
                float fade = 1 - Ease.Win(s.SinceImpact, cf.x, cf.y);
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.sizeDelta = new Vector2(cut.x * (0.3f + 0.7f * w), cut.y);
                it.img.color = new Color(edge.r, edge.g, edge.b, fade);
            }, 0, true)));
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at, cut, new Color(body.r, body.g, body.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float w = Ease.OutExpo(Ease.Win(s.SinceImpact, 0, open));
                float fade = 1 - Ease.Win(s.SinceImpact, cf.x, cf.y);
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.sizeDelta = new Vector2(cut.x * (0.3f + 0.7f * w), cut.y);
                it.img.color = new Color(body.r, body.g, body.b, fade);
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
            // both rings violet at partial alpha with no bloom boost, so they read as dusk light, not white lines over the HUD
            var ringC = Fx.Hdr(u.ringViolet, u.ringAlpha);
            Fx.Ring(FxLayer.Impact, sky, ringC, u.shadowRingFrom, u.shadowRingTo, 0.4f, 1f);
            Fx.Ring(FxLayer.Impact, at, ringC, u.coronaRingFrom, u.coronaRingTo, 0.3f, 1f, true, 0.04f);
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
            // every halo first, so a halo reaching into the next banned cell stays under that gem's veil
            for (int i = 0; i < cells.Count; i++)
            {
                int j = cells[i];
                int sg = game.sg != null && j < game.sg.Length ? game.sg[j] : 0;
                BanSig.VeilHalo(s, u, j, c, sg, stagger * i + u.mothTravel);
            }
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
                    Fx.Ring(FxLayer.Impact, cell, ringC, 40, 135, 0.24f, 1f, true);
                    var dust = Fx.Glints(mothC, Dusk).Count(3); dust.sizeMin = 20; dust.sizeMax = 36;
                    Fx.Emit(FxLayer.Impact, cell, dust);
                });
            }

            // the tag moth: a bigger moth with a long trail that flies to the left end of the ellipse round the ban tag in the
            // strip row and bursts there, so neither it nor its glow sits on the tag text. The ellipse (tagRing, centre held
            // in so it never runs off the right edge) opens round the text as it lands and holds to the end of the shot.
            var tag = u.tag; float bar = u.tagBar, tagLand = u.tagTravel;
            var ell = u.tagRing; float rx = Mathf.Max(1, ell.x * 0.5f);
            var ringAt = new Vector2(Mathf.Min(tag.x, s.S.size.x - rx - 4), tag.y);
            var tagAt = ringAt + new Vector2(-rx, 0) + u.tagLandOffset;
            BanSig.Moth(s, u, sky + new Vector2(u.moonSize * 0.45f, -u.moonSize * 0.2f), tagAt, -u.mothBend, 0, u.tagTravel, u.tagMothSize, false, () =>
            {
                Fx.Glow(FxLayer.Impact, tagAt, Dusk, u.tagBurstGlow, 0.3f, 1.5f, 0, 0.1f);
                var gl = Fx.Glints(mothC, Dusk).Count(6); gl.radius = u.tagBurstReach;
                Fx.Emit(FxLayer.Impact, tagAt, gl);
            });
            var tagC = u.ringViolet; float ringA = u.tagRingAlpha, ringOpen = Mathf.Max(0.01f, u.tagRingOpen);
            var ellBox = BanSig.EllipseBox(ell, u.tagRingWidth);
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, BanSig.EllipseSprite(ell, u.tagRingWidth), ringAt, ellBox, new Color(tagC.r, tagC.g, tagC.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float k = Ease.Win(s.SinceImpact, tagLand, tagLand + ringOpen);
                it.rt.localScale = Vector3.one * (0.85f + 0.15f * Ease.OutCubic(k));
                it.img.color = new Color(tagC.r, tagC.g, tagC.b, ringA * Mathf.Min(1, k * 2));
            }, 0, true)));
            // the light bar under the tag, drawn out from its middle on the hit and held to the end of the shot
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), tag + new Vector2(0, -24), new Vector2(10, 6), Fx.Hdr(Dusk, 0), FxMat.Add(3f), 9f, (it, p) =>
            {
                float w = Ease.OutExpo(Ease.Win(s.SinceImpact, tagLand, tagLand + 0.06f));
                it.rt.sizeDelta = new Vector2(bar * w, 6);
                it.img.color = Fx.Hdr(Dusk, w);
            }, 0, true)));
            float glowA = u.tagGlowAlpha;
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), tag, new Vector2(bar * 1.4f, 120), Fx.Hdr(Dusk, 0), FxMat.Add(1.6f), 9f, (it, p) =>
            {
                float w = Ease.Win(s.SinceImpact, tagLand, tagLand + 0.05f) * (1 - 0.5f * Ease.Win(s.SinceImpact, tagLand + 0.1f, tagLand + 0.25f));
                it.img.color = Fx.Hdr(Dusk, glowA * w);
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
            // the plain painted gem the board shows (sg 0), shown in its own colours; the code gem shape only without art
            var painted = BoardLook.Gem(c, 0);
            var gemTint = painted != null ? Color.white : core;
            s.Own(BanSig.Held(s, u, s.S.Sprite(FxLayer.Impact, painted != null ? painted : FxTex.Get(FxShape.Gem), gemAt, Vector2.one * 10, new Color(gemTint.r, gemTint.g, gemTint.b, 0),
                painted != null ? FxMat.Alpha() : FxMat.Alpha(1.2f), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.08f, 0.2f), 2f);
                float dim = 1 - u.gemDim * Ease.Win(s.SinceImpact, 0.2f, 0.3f);
                it.rt.sizeDelta = Vector2.one * u.gemSize * k;
                it.img.color = new Color(gemTint.r * dim, gemTint.g * dim, gemTint.b * dim, Mathf.Clamp01(k));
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
