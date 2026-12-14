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

        static Vector2 Sky(CineShot s, BanTuning k) => s.Boss + new Vector2(0, k.skyAbove);

        public override void Begin(CineShot s)
        {
            guess = BanSig.Predict(s.G, s.hero);
            if (s.charImg == null) return;
            var k = Tuning<BanTuning>.I;
            var host = s.charImg; var dusk = k.dusk; var hand = k.hand; float len = k.threadLength, wid = k.threadWidth;
            // the thread: a thin dark-violet line pulled down from above the band to her hand
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Square), Vector2.zero, Vector2.one, Fx.Hdr(dusk, 0), FxMat.Add(2.2f), 9f, (it, p) =>
            {
                if (host == null) return;
                float g = Ease.OutCubic(s.Win(0.15f, 0.5f));
                float fade = 1 - s.Win(0.58f, 0.64f);
                it.rt.pivot = new Vector2(0.5f, 0);
                it.rt.anchoredPosition = s.ToPlay(host, hand);
                it.rt.localRotation = Quaternion.Euler(0, 0, 8 * Mathf.Sin(s.t * 9f));
                it.rt.sizeDelta = new Vector2(wid, len * g);
                it.img.color = Fx.Hdr(dusk, fade);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(dusk, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                if (host == null) return;
                float g = s.Win(0.2f, 0.5f) * (1 - s.Win(0.58f, 0.64f));
                it.rt.anchoredPosition = s.ToPlay(host, hand);
                it.rt.sizeDelta = Vector2.one * (100 + 160 * g);
                it.img.color = Fx.Hdr(dusk, g);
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
            var k = Tuning<BanTuning>.I;
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, k.dusk * 0.3f, s.Win(0.15f, 0.5f));

            // the warning: every gem of the colour about to be banned rings once in violet, in a quick ripple
            if (s.At(k.markAt, "mark"))
            {
                guess = BanSig.Predict(s.G, s.hero);
                var cells = CellsOf(s.G, guess);
                for (int i = 0; i < cells.Count; i++)
                {
                    var at = HeroesFx.Cell(cells[i]); float d = 0.015f * i;
                    s.Own(Fx.Ring(FxLayer.Impact, at, k.dusk, 50, 110, 0.22f, 2.6f, true, d));
                    s.Own(Fx.Glow(FxLayer.Impact, at, k.dusk, 190, 0.18f, 2.2f, d, 0.3f));
                }
            }

            if (s.At(0.62f, "eclipse")) Eclipse(s, k);
        }

        void Eclipse(CineShot s, BanTuning k)
        {
            var sky = Sky(s, k);
            var corona = k.corona; var dusk = k.dusk; var moon = k.moon;
            Fx.Glow(FxLayer.Impact, s.CardTop + new Vector2(0, 20), dusk, 240, 0.18f, 3f);

            // dusk over the boss panel: it darkens as the moon covers the light, then lifts part way after the hit
            float duskA = k.duskAlpha, duskB = k.duskAfter;
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.CineBack, null, k.panelCentre, k.panelSize, new Color(0.05f, 0.02f, 0.1f, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float a = duskA * Ease.InOutSine(s.Win(0.64f, 0.9f));
                if (s.impacted) a = Mathf.Lerp(duskA, duskB, Ease.Win(s.SinceImpact, 0.05f, 0.25f));
                it.img.color = new Color(0.05f, 0.02f, 0.1f, a);
            }, 0, true)));

            // the corona: a pale disc and a thin ring that open over the boss
            float cs = k.coronaSize, ct = k.coronaTotality, cr = k.coronaRing;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), sky, Vector2.one * 10, Fx.Hdr(corona, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                float g = Ease.OutCubic(s.Win(0.62f, 0.78f));
                float tot = s.impacted ? Ease.Bump(Ease.Win(s.SinceImpact, 0, 0.3f), 0.15f) : 0;
                float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.2f, 0.42f) : 1;
                it.rt.sizeDelta = Vector2.one * (cs * g + ct * tot);
                it.img.color = Fx.Hdr(corona, (0.75f * g + 0.3f * tot) * fade);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), sky, Vector2.one * 10, Fx.Hdr(corona, 0), FxMat.Add(3f), 9f, (it, p) =>
            {
                float g = Ease.OutCubic(s.Win(0.62f, 0.78f));
                float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.2f, 0.42f) : 1;
                it.rt.sizeDelta = Vector2.one * cr * g;
                it.img.color = Fx.Hdr(corona, g * fade);
            }, 0, true));
            // the moon: a black disc that slides across and covers the corona exactly at impact
            float ms = k.moonSize; var mf = k.moonFrom;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), sky, Vector2.one * ms, new Color(moon.r, moon.g, moon.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float u = Ease.OutCubic(s.Win(0.64f, 0.9f));
                it.rt.anchoredPosition = sky + Vector2.Lerp(mf, Vector2.zero, u);
                float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.25f, 0.42f) : 1;
                it.img.color = new Color(moon.r, moon.g, moon.b, Mathf.Min(1, s.Win(0.64f, 0.7f) * 1.5f) * fade);
            }, 0, true));
            s.S.Shake(1);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var k = Tuning<BanTuning>.I;
            var at = s.Boss; var sky = Sky(s, k);
            var corona = k.corona; var dusk = k.dusk; var moon = k.moon;
            Fx.ImpactFrame(s.shadow, at, dusk, s.BossTargets, 1, kit: true);
            s.S.Shake(4, Vector2.down);
            s.S.HitStop(2);
            s.S.Punch(at, 0.7f);
            s.S.PostPulse(0.8f);

            // the painted plate first, so everything below draws over it
            BanSig.Plate(s, k, sky);

            // the crescent cut: a dark curved slash across the boss with a pale lit edge, swept open in a few frames
            var cut = k.cutSize; float ang = k.cutAngle, open = Mathf.Max(0.01f, k.cutOpen); var cf = k.cutFade;
            var edgeOff = (Vector2)(Quaternion.Euler(0, 0, ang) * new Vector2(0, cut.y * 0.2f));
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at, cut, new Color(moon.r, moon.g, moon.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float w = Ease.OutExpo(Ease.Win(s.SinceImpact, 0, open));
                float fade = 1 - Ease.Win(s.SinceImpact, cf.x, cf.y);
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.sizeDelta = new Vector2(cut.x * (0.3f + 0.7f * w), cut.y);
                it.img.color = new Color(moon.r, moon.g, moon.b, 0.9f * fade);
            }, 0, true)));
            var lit = Color.Lerp(corona, dusk, 0.3f);
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at + edgeOff, cut, Fx.Hdr(lit, 0), FxMat.Add(4f), 9f, (it, p) =>
            {
                float w = Ease.OutExpo(Ease.Win(s.SinceImpact, 0, open));
                float fade = 1 - Ease.Win(s.SinceImpact, cf.x, cf.y);
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.sizeDelta = new Vector2(cut.x * (0.3f + 0.7f * w) * 0.96f, cut.y * 0.5f);
                it.img.color = Fx.Hdr(lit, fade);
            }, 0, true)));

            // totality: the diamond ring flare on the moon's edge, and a ring of shadow rolling out
            var diamond = sky + k.diamond; float ds = k.diamondSize;
            Fx.Glow(FxLayer.Impact, diamond, corona, 320, 0.3f, 4f, 0, 0.1f);
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), diamond, Vector2.one * 10, Fx.Hdr(corona, 0), FxMat.Add(4.5f), 0.36f, (it, p) =>
            {
                float g = Ease.Bump(p, 0.12f);
                it.rt.sizeDelta = Vector2.one * ds * g;
                it.rt.localRotation = Quaternion.Euler(0, 0, 15 + p * 40);
                it.img.color = Fx.Hdr(corona, g);
            }, 0, true)));
            Fx.Ring(FxLayer.Impact, sky, dusk, 150, 560, 0.4f, 2.6f);
            Fx.Ring(FxLayer.Impact, at, corona, 40, 320, 0.3f, 3f, true, 0.04f);
            var motes = Fx.Embers(dusk, corona); motes.count = 20; motes.radius = 160; motes.gravity = 120; motes.lifeMin = 0.4f; motes.lifeMax = 0.7f;
            Fx.Emit(FxLayer.Impact, at, motes);

            // stray moths scatter out of the moon whatever the result
            for (int i = 0; i < k.strays; i++)
            {
                float a = (i * 360f / Mathf.Max(1, k.strays) + 20 + Fx.Rand(-15, 15)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var from = sky + dir * k.moonSize * 0.4f;
                BanSig.Moth(s, k, from, sky + dir * k.strayReach * Fx.Rand(0.8f, 1.1f), (i % 2 == 0 ? 1 : -1) * 90, 0.01f * i, 0.3f, k.mothSize * 0.8f, false, null, 0.8f);
            }

            // the banned colour: the rules' pick, or in a Lab preview (no rules behind it) the same guess
            int c = sp.Has("ban") ? sp.Int("ban") : s.preview ? guess : -1;
            if (c < 0) return;
            c = Mathf.Clamp(c, 0, 4);
            var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);

            // the ribbon across the board's top edge, stopping where the ban tag starts, with the banned gem struck through
            Ribbon(s, k, core, glow);

            // a moth to every gem of the banned colour; each veils its gem as it lands and perches on it
            var game = s.G; var cells = CellsOf(game, c);
            float stagger = cells.Count > 0 ? Mathf.Min(k.mothStagger, 0.08f / cells.Count) : 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int j = cells[i]; var cell = HeroesFx.Cell(j);
                var to = cell + k.perch;
                var dir = (to - sky); dir = dir.sqrMagnitude > 1 ? dir.normalized : Vector2.down;
                float launch = k.mothFirst + stagger * i, land = launch + k.mothTravel;
                int sg = game.sg != null && j < game.sg.Length ? game.sg[j] : 0;
                BanSig.Veil(s, k, j, c, sg, land);
                BanSig.Moth(s, k, sky + dir * k.moonSize * 0.45f, to, (cell.x < sky.x ? -1 : 1) * k.mothBend * 0.5f, launch, k.mothTravel, k.mothSize, true, () =>
                {
                    Fx.Ring(FxLayer.Impact, cell, dusk, 40, 135, 0.24f, 2.8f, true);
                    var dust = Fx.Glints(k.moth, dusk).Count(3); dust.sizeMin = 20; dust.sizeMax = 36;
                    Fx.Emit(FxLayer.Impact, cell, dust);
                });
            }

            // the tag moth: a bigger moth with a long trail that hits the ban tag in the strip row
            var tag = k.tag; float bar = k.tagBar, tagLand = k.tagTravel;
            BanSig.Moth(s, k, sky + new Vector2(k.moonSize * 0.45f, -k.moonSize * 0.2f), tag, -k.mothBend, 0, k.tagTravel, k.tagMothSize, false, () =>
            {
                Fx.Glow(FxLayer.Impact, tag, dusk, 380, 0.3f, 3f, 0, 0.1f);
                Fx.Ring(FxLayer.Impact, tag, dusk, 60, 300, 0.32f, 3f, true, 0, 0.32f);
                var gl = Fx.Glints(k.moth, dusk).Count(6); gl.radius = 90;
                Fx.Emit(FxLayer.Impact, tag, gl);
            });
            // the light bar under the tag, drawn out from its middle on the hit and held to the end of the shot
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), tag + new Vector2(0, -24), new Vector2(10, 6), Fx.Hdr(dusk, 0), FxMat.Add(3f), 9f, (it, p) =>
            {
                float w = Ease.OutExpo(Ease.Win(s.SinceImpact, tagLand, tagLand + 0.06f));
                it.rt.sizeDelta = new Vector2(bar * w, 6);
                it.img.color = Fx.Hdr(dusk, w);
            }, 0, true)));
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), tag, new Vector2(bar * 1.4f, 120), Fx.Hdr(dusk, 0), FxMat.Add(1.6f), 9f, (it, p) =>
            {
                float w = Ease.Win(s.SinceImpact, tagLand, tagLand + 0.05f) * (1 - 0.5f * Ease.Win(s.SinceImpact, tagLand + 0.1f, tagLand + 0.25f));
                it.img.color = Fx.Hdr(dusk, 0.7f * w);
            }, 0, true)));
        }

        static void Ribbon(CineShot s, BanTuning k, Color core, Color glow)
        {
            var moon = k.moon; var dusk = k.dusk; var corona = k.corona;
            float x0 = k.ribbonX.x, x1 = k.ribbonX.y, len = Mathf.Max(10, x1 - x0);
            var mid = new Vector2((x0 + x1) / 2, k.edge);
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), mid, new Vector2(10, 22), new Color(moon.r, moon.g, moon.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float g = Ease.OutBack(Ease.Win(s.SinceImpact, 0.04f, 0.16f), 1.4f);
                float sag = 24 * (1 - Ease.OutCubic(Ease.Win(s.SinceImpact, 0.04f, 0.2f)));
                it.rt.anchoredPosition = mid + new Vector2(0, -sag);
                it.rt.sizeDelta = new Vector2(len * Mathf.Clamp01(g), 22);
                it.img.color = new Color(0.14f, 0.07f, 0.2f, 0.92f * Mathf.Clamp01(g * 2));
            }, 0, true)));
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), mid, new Vector2(10, 4), Fx.Hdr(dusk, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                float g = Ease.OutBack(Ease.Win(s.SinceImpact, 0.04f, 0.16f), 1.4f);
                float sag = 24 * (1 - Ease.OutCubic(Ease.Win(s.SinceImpact, 0.04f, 0.2f)));
                it.rt.anchoredPosition = mid + new Vector2(0, -sag + 11);
                it.rt.sizeDelta = new Vector2(len * Mathf.Clamp01(g), 4);
                it.img.color = Fx.Hdr(dusk, Mathf.Clamp01(g));
            }, 0, true)));
            // the banned gem hangs from the ribbon, then the strike draws across it
            var gemAt = new Vector2(k.ribbonGemX, k.edge - 6); float gs = k.ribbonGem;
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), gemAt, Vector2.one * 10, Fx.Hdr(glow, 0), FxMat.Add(2.2f), 9f, (it, p) =>
            {
                float g = Ease.OutBack(Ease.Win(s.SinceImpact, 0.08f, 0.2f), 2f);
                it.rt.sizeDelta = Vector2.one * gs * 2 * g;
                it.img.color = Fx.Hdr(core, 0.8f * Mathf.Clamp01(g));
            }, 0, true)));
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Gem), gemAt, Vector2.one * 10, Fx.Hdr(core, 0), FxMat.Alpha(1.2f), 9f, (it, p) =>
            {
                float g = Ease.OutBack(Ease.Win(s.SinceImpact, 0.08f, 0.2f), 2f);
                float dim = 1 - 0.35f * Ease.Win(s.SinceImpact, 0.2f, 0.3f);
                it.rt.sizeDelta = Vector2.one * gs * g;
                it.img.color = new Color(core.r * dim, core.g * dim, core.b * dim, Mathf.Clamp01(g));
            }, 0, true)));
            s.Own(BanSig.Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), gemAt, new Vector2(10, 12), Fx.Hdr(corona, 0), FxMat.Add(3.5f), 9f, (it, p) =>
            {
                float g = Ease.OutExpo(Ease.Win(s.SinceImpact, 0.18f, 0.26f));
                it.rt.localRotation = Quaternion.Euler(0, 0, -40);
                it.rt.sizeDelta = new Vector2(gs * 1.55f * g, 12);
                it.img.color = Fx.Hdr(Color.Lerp(corona, new Color(1f, 0.35f, 0.4f), 0.5f), g);
            }, 0, true)));
            s.S.After(0.18f, () => Fx.Emit(FxLayer.Impact, gemAt, Fx.Glints(corona, glow).Count(5)), true);
        }
    }
}
