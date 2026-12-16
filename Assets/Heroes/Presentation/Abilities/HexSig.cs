using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Shapes and the lasting mark for Shade Mark (hex, Vey Duskling). The kit has no crescent moon, so the shapes are made
    /// here once and cached, white RGB with the shape in alpha like FxTex, so they take any tint: a bold crescent body with
    /// its lit back edge baked lighter, the same crescent drawn as a chalk doodle (a doubled hand line and hatching), and a
    /// sigil circle of runes. <see cref="Brand"/> is the violet mark stamped on the boss: it stays while the rules count
    /// <c>g.hex</c> is above 0, follows the body pose, shows the moves left as pips, breathes slowly, pulses with a rune
    /// flash on every boss hit, and crumbles to dust when the hex runs out. Colour stays violet: bodies are alpha blended,
    /// the lilac hand lines too (additive lilac over violet would add up to white); only the short
    /// violet glows are additive, at brightness 1.
    /// </summary>
    static class HexSig
    {
        static Sprite body, doodle, runes;
        static FxItem current;
        /// <summary>The painted moon in its thorned ring (dusk-sigil), or null: then the drawn crescent, its hand lines and the rune circle stand in.</summary>
        static Sprite Sigil => FxArt.Pick("dusk-sigil");
        /// <summary>The painting is light on black, so it is added; the drawn shapes are laid over.</summary>
        static Material Lit(Sprite sigil) => sigil != null ? FxMat.Add(1.25f) : FxMat.Alpha();
        static FxStage S => FxStage.I;

        /// <summary>The crescent filled solid: bulk on the right, horns to the left, its outer back baked a little lighter.</summary>
        public static Sprite Body => body != null ? body : body = Make("hex_crescent", 256, 256, BodyFn);
        /// <summary>The crescent drawn as a chalk doodle: a doubled, slightly offset hand line round it and diagonal hatching inside.</summary>
        public static Sprite Doodle => doodle != null ? doodle : doodle = Make("hex_doodle", 256, 256, DoodleFn);
        /// <summary>A sigil circle: two thin rings with eight rune glyphs between them and short ticks inside.</summary>
        public static Sprite Runes => runes != null ? runes : runes = Make("hex_runes", 512, 512, RunesFn);

        static int Scaled(int n) => n <= 0 ? 0 : S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;

        // ------------------------------------------------------------------ where the mark sits

        /// <summary>
        /// The brand's spot in play px: <paramref name="share"/> of the boss size from the body centre, through the body's
        /// pose (the same mapping BossView uses for its pinned marks). Falls back to the boss centre with no view.
        /// </summary>
        public static Vector2 Spot(HeroesFx fx, Vector2 share)
        {
            var v = fx != null && fx.Boss != null ? fx.Boss.View : null;
            if (v == null || v.body == null || S == null) return (fx != null ? fx.BossCentre : HeroesFx.BossHome) + share * 560f;
            return S.Layer(FxLayer.Impact).InverseTransformPoint(v.body.TransformPoint(share * v.Size + new Vector2(0, v.Size / 2)));
        }

        // ------------------------------------------------------------------ the wind-up doodle and the flight

        /// <summary>
        /// The crescent drawn in the air on the band: the hand line sweeps on from the top horn round the back to the lower
        /// horn (a radial fill), the violet body fills in just behind it, over a soft dark backing so it reads on the bright
        /// sigil. <paramref name="at"/> gives its spot each frame (it follows the band art); it is gone at the release.
        /// </summary>
        public static FxItem DrawDoodle(CineShot s, System.Func<Vector2> at, HexTuning u)
        {
            var g = S.Group(FxLayer.CineFront, Vector2.zero, 9f, null, 0, true);
            Anchor(g.rt);
            var art = Sigil;
            var back = Part(g.rt, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * u.sigilSize * u.doodleBackScale, Fx.Hdr(u.ink, 0), FxMat.Alpha());
            var fill = Part(g.rt, art != null ? art : Body, Vector2.zero, Vector2.one * u.sigilSize, Fx.Hdr(u.violet, 0), Lit(art));
            var line = Part(g.rt, art != null ? art : Doodle, Vector2.zero, Vector2.one * u.sigilSize, Fx.Hdr(u.lilac, 0), FxMat.Alpha());
            line.enabled = art == null;
            Radial(fill); Radial(line);
            g.tick = (it, p) =>
            {
                float draw = Ease.InOutSine(s.Win(u.drawFrom, u.drawTo));
                float filled = Ease.OutCubic(s.Win(u.fillFrom, u.fillTo));
                float gone = s.t >= 0.62f ? 0 : 1;
                var jit = !s.Calm && art == null && (Time.frameCount & 1) == 0 ? new Vector2(Fx.Rand(-u.doodleJitter, u.doodleJitter), Fx.Rand(-u.doodleJitter, u.doodleJitter)) : Vector2.zero;
                var pos = at() + jit;
                var rot = Quaternion.Euler(0, 0, u.doodleTilt);
                foreach (var im in new[] { back, fill, line }) { im.rectTransform.anchoredPosition = pos; im.rectTransform.localRotation = rot; }
                // the first fifth of the sweep (from 9 o'clock to the top horn) is empty, so start past it
                line.fillAmount = draw >= 1 ? 1 : 0.2f + 0.8f * draw; fill.fillAmount = filled >= 1 ? 1 : 0.2f + 0.8f * filled;
                line.color = Fx.Hdr(u.lilac, u.doodleLineAlpha * Mathf.Min(1, draw * 4) * gone);
                fill.color = Fx.Hdr(art != null ? Color.white : u.violet, u.doodleBodyAlpha * gone);
                back.color = Fx.Hdr(u.ink, u.doodleBackAlpha * Mathf.Min(1, draw * 2) * gone);
            };
            return g;
        }

        /// <summary>
        /// The doodle flung to the boss: it spins on a bowed path from <paramref name="from"/> to <paramref name="to"/>
        /// over timeline 0.62 to 0.9, shrinking from the doodle size to the stamp size, leaving a thin violet light trail
        /// (soft additive strokes from its last spot to this one that taper and fade on real time, so the wind-up slow
        /// motion does not pile them into a smear) and a few dusk motes. The caller owns it and kills it at the impact.
        /// </summary>
        public static FxItem Fling(CineShot s, Vector2 from, Vector2 to, HexTuning u)
        {
            var g = S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true);
            Anchor(g.rt);
            var art = Sigil;
            var fill = Part(g.rt, art != null ? art : Body, from, Vector2.one * u.sigilSize, Fx.Hdr(art != null ? Color.white : u.violet, 1), Lit(art));
            var line = Part(g.rt, art != null ? art : Doodle, from, Vector2.one * u.sigilSize, Fx.Hdr(u.lilac, u.doodleLineAlpha), FxMat.Alpha());
            line.enabled = art == null;
            var side = new Vector2(-(to - from).y, (to - from).x).normalized;
            Vector2 prev = from; bool started = false;
            Vector2 At(float w) { float tt = Ease.InQuad(w) * 0.6f + w * 0.4f; return Vector2.Lerp(from, to, tt) + side * (u.arc * 4 * tt * (1 - tt)); }
            // shadow streams off it as it flies, with one trail of bits that swirl after it; the drawn strokes only without the sheet
            var live = s.Own(ElementFx.Body(FxLayer.Impact, ElementFx.Shadow, () => At(s.Win(0.62f, 0.9f)), u.sigilSize, s.Real(0.62f, 0.9f)));
            if (live != null) s.Trail(FxLayer.Impact, () => At(s.Win(0.62f, 0.9f)), ElementFx.Alive(BandShot.Wake(s, 70, 1.2f)), 0.9f);
            g.tick = (it, p) =>
            {
                float q = s.Win(0.62f, 0.9f);
                var pos = At(q);
                float size = Mathf.Lerp(u.sigilSize, u.brandSize * (art != null ? 1 : u.stampFrom), Ease.OutCubic(q));
                var rot = Quaternion.Euler(0, 0, u.doodleTilt - (s.t - 0.62f) * u.spin);
                fill.rectTransform.anchoredPosition = line.rectTransform.anchoredPosition = pos;
                fill.rectTransform.localRotation = line.rectTransform.localRotation = rot;
                fill.rectTransform.sizeDelta = line.rectTransform.sizeDelta = Vector2.one * size;
                if (live != null) g.rt.SetAsLastSibling();
                else if (q > 0 && q < 1)
                {
                    if (started) TrailBit(prev, pos, u);
                    prev = pos; started = true;
                    g.rt.SetAsLastSibling();   // the live crescent stays over its trail
                    if (Fx.Rand(0, 1) < u.trailDustChance)
                    {
                        var d = new FxBurst { count = 2, lifeMin = 0.25f, lifeMax = 0.45f, speedMin = 20, speedMax = 90, sizeMin = u.trailDustSizeMin, sizeMax = u.trailDustSizeMax, radius = size * 0.3f, gravity = 200, shape = FxShape.Dot, additive = false, intensity = 1f }.Cols(u.lilac, u.violet);
                        Fx.Emit(FxLayer.Impact, pos, d);
                    }
                }
            };
            return g;
        }

        /// <summary>
        /// One stroke of the flight trail from <paramref name="a"/> to <paramref name="b"/>: a soft dot stretched along
        /// the path, additive violet at brightness 1, thinning from trailWidth to trailTail and fading to nothing over
        /// trailLife. Strokes from one frame to the next overlap, so the trail reads as one tapering ribbon.
        /// </summary>
        static void TrailBit(Vector2 a, Vector2 b, HexTuning u)
        {
            var d = b - a; float len = d.magnitude;
            if (len < 0.5f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var it = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), (a + b) * 0.5f, new Vector2(len + u.trailWidth, u.trailWidth), Fx.Hdr(u.trailColour, u.trailAlpha), FxMat.Add(1f), u.trailLife, (ti, tp) =>
            {
                float w = Mathf.Lerp(u.trailWidth, u.trailTail, tp);
                ti.rt.sizeDelta = new Vector2(len + w, w);
                ti.img.color = Fx.Hdr(u.trailColour, u.trailAlpha * (1 - tp));
            }, 0, true);
            it.rt.localRotation = Quaternion.Euler(0, 0, ang);
        }

        // ------------------------------------------------------------------ the stamp

        /// <summary>
        /// The burst at the stamp: a dark ink blot under the mark, a short violet glow, small crescents knocked off the
        /// mark that spin up and out and fall, and the sigil circle that snaps open round the mark (radius 140 at most)
        /// and turns while it fades.
        /// All on the effect clock, so the hit-stop holds them.
        /// </summary>
        public static void Stamp(Vector2 at, HexTuning u)
        {
            if (S == null) return;
            if (!HeroHits.Has(HeroHits.Looks.vey)) S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.inkSize, Fx.Hdr(u.ink, 0), FxMat.Alpha(), u.inkLife, (it, p) =>
            {
                float k = Ease.Bump(p, 0.12f);
                it.rt.sizeDelta = Vector2.one * u.inkSize * (0.7f + 0.3f * Ease.OutCubic(p * 4));
                it.img.color = Fx.Hdr(u.ink, u.inkAlpha * k);
            });
            Fx.Glow(FxLayer.Impact, at, Fx.Hdr(u.violet, u.stampGlowAlpha), u.stampGlowSize, u.stampGlowLife, u.stampGlowIntensity, 0, 0.1f);
            int n = Scaled(u.shardCount);
            for (int i = 0; i < n; i++)
            {
                // out over the top half and the sides only (-10 to 190 degrees), then falling: none fly down onto the HUD lines
                float ang = (i + 0.5f + Fx.Rand(-0.3f, 0.3f)) / n * 200f - 10f;
                var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                float dist = Fx.Rand(u.shardDistMin, u.shardDistMax), size = Fx.Rand(u.shardSizeMin, u.shardSizeMax);
                float spin0 = Fx.Rand(0, 360), spin = Fx.Rand(-u.shardSpin, u.shardSpin);
                var chip = FxArt.Pick("dusk-shard", i % 4);
                S.Sprite(FxLayer.Impact, chip != null ? chip : Body, at, Vector2.one * size, Fx.Hdr(u.violet, 1), FxMat.Alpha(), u.shardLife, (it, p) =>
                {
                    float e = Ease.OutCubic(p);
                    it.rt.anchoredPosition = at + dir * dist * e - new Vector2(0, u.shardFall * p * p);
                    it.rt.localRotation = Quaternion.Euler(0, 0, spin0 + spin * p);
                    it.img.color = Fx.Hdr(chip != null ? Color.white : Color.Lerp(u.lilac, u.violet, Mathf.Clamp01(p * 3)), 1 - Ease.InQuad(p));
                });
            }
            if (Sigil == null) RuneFlash(FxLayer.Impact, at, u.runeSize, u.runeAlpha, u.runeLife, u.runeTurn, u);
        }

        /// <summary>
        /// The sigil circle snapping open (0.7 to 1 of <paramref name="size"/>) and turning while it fades. Its overshoot
        /// never takes it past runeMaxSize across, so it stays off the HUD lines under the boss.
        /// </summary>
        static FxItem RuneFlash(FxLayer layer, Vector2 at, float size, float alpha, float life, float turn, HexTuning u)
        {
            float a0 = Fx.Rand(0, 360);
            return S.Sprite(layer, Runes, at, Vector2.one * size * 0.7f, Fx.Hdr(u.violet, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float open = Ease.OutBack(Mathf.Clamp01(p / 0.22f), 1.6f);
                it.rt.sizeDelta = Vector2.one * Mathf.Min(u.runeMaxSize, size * (0.7f + 0.3f * open));
                it.rt.localRotation = Quaternion.Euler(0, 0, a0 + turn * it.age);
                it.img.color = Fx.Hdr(Color.Lerp(u.lilac, u.violet, Mathf.Clamp01(p * 2)), alpha * Mathf.Clamp01(open) * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.5f) / 0.5f))));
            });
        }

        // ------------------------------------------------------------------ the lasting brand

        /// <summary>
        /// Stamps the lasting brand on the boss and returns it (a long-lived group on the Impact layer, not owned by the
        /// shot). It replaces an earlier brand. While <c>g.hex</c> is above 0 (or for <c>u.grace</c> seconds while the
        /// rules count lands, showing <c>u.fallbackMoves</c>) it follows the body at <c>u.brandSpot</c>; it goes when the
        /// count runs out, the boss view changes or a new game starts. While it lives it also takes over two pieces of
        /// the hex readout that sit on the same spot: it fades out the boss stage's cracked glass lines (BossStage
        /// "HexGlass", through a CanvasGroup so BossStage's own drawing is untouched; they come back for vulnerable or
        /// when the brand ends), and it restyles the x1.5 chips the damage numbers pop while the boss is hexed, in the
        /// hex's own lilac with a dark plum edge.
        /// </summary>
        public static FxItem Brand(HeroesFx fx, HexTuning u)
        {
            if (S == null || fx == null) return null;
            if (current != null && current.Alive) Object.Destroy(current.go);
            var game = fx.G;
            var view = fx.Boss != null ? fx.Boss.View : null;
            var g = S.Group(FxLayer.Impact, Spot(fx, u.brandSpot), 3600f, null, 0, false);
            var back = Kid(g.rt, FxTex.Get(FxShape.Glow), u.ink, FxMat.Alpha());
            var glow = Kid(g.rt, FxTex.Get(FxShape.Glow), u.violet, FxMat.Add(1f));
            var ring = Kid(g.rt, Runes, u.violet, FxMat.Alpha());
            var art = Sigil;
            var fill = Kid(g.rt, art != null ? art : Body, u.violet, Lit(art));
            var line = Kid(g.rt, Doodle, u.lilac, FxMat.Alpha());
            if (art != null) line.enabled = ring.enabled = false;   // the painting has its own ring
            int maxPips = Mathf.Max(1, u.maxPips);
            var pipBack = new Image[maxPips]; var pips = new Image[maxPips];
            for (int i = 0; i < maxPips; i++)
            {
                pipBack[i] = Kid(g.rt, FxTex.Get(FxShape.Dot), u.ink, FxMat.Alpha());
                pips[i] = Kid(g.rt, FxTex.Get(FxShape.Dot), u.violet, FxMat.Alpha());
            }
            float lastHit = view != null ? view.LastHitAt : -9;
            float pulseAt = -9, endAt = -1, ringTurn = Fx.Rand(0, 360);
            Vector2 last = g.rt.anchoredPosition;
            g.tick = (it, p) =>
            {
                float age = it.age;
                if (game != fx.G) { GlassAlpha(view, 1); Object.Destroy(it.go); return; }
                var v = fx.Boss != null ? fx.Boss.View : null;
                int n = v == view && view != null && view.root != null ? game.hex : 0;
                if (n <= 0 && age < u.grace && v == view) n = u.fallbackMoves;
                if (n <= 0 && endAt < 0)
                {
                    endAt = age;
                    var dust = new FxBurst { count = Scaled(u.endDust), lifeMin = 0.4f, lifeMax = 0.8f, speedMin = 40, speedMax = 160, sizeMin = 8, sizeMax = 18, radius = u.brandSize * 0.35f, gravity = 260, shape = FxShape.Dot, additive = false, intensity = 1f }.Cols(u.lilac, u.violet);
                    Fx.Emit(FxLayer.Impact, last, dust);
                }
                if (endAt < 0 && view != null && view.root != null && view.body != null) last = Spot(fx, u.brandSpot);
                it.rt.anchoredPosition = last;

                // the brand is the hex readout now: the glass lines fade out after the stamp, the x1.5 chips turn lilac
                bool vuln = game.vuln > 0;
                GlassAlpha(view, vuln || endAt >= 0 ? 1 : 1 - Mathf.Clamp01((age - u.glassFadeFrom) / Mathf.Max(0.01f, u.glassFadeTime)));
                if (n > 0 && !vuln) RestyleChips(u);

                // stamp in: big and lilac hot, snapping down to size and cooling to violet
                float stamp = Ease.OutBack(Mathf.Clamp01(age / Mathf.Max(0.01f, u.stampTime)), 2f);
                float scale = Mathf.LerpUnclamped(u.stampFrom, 1f, stamp);
                float cool = Ease.OutQuad(Mathf.Clamp01(age / Mathf.Max(0.01f, u.coolTime)));
                // a hit after the stamp: a pulse with a rune flash and a little dust
                if (view != null && view.LastHitAt > lastHit + 0.001f)
                {
                    lastHit = view.LastHitAt;
                    if (age > u.pulseIgnore && endAt < 0)
                    {
                        pulseAt = age;
                        var dust = new FxBurst { count = Scaled(u.pulseDust), lifeMin = 0.25f, lifeMax = 0.5f, speedMin = 120, speedMax = 320, sizeMin = 8, sizeMax = 16, radius = u.brandSize * 0.3f, gravity = 300, shape = FxShape.Dot, additive = false, intensity = 1f }.Cols(u.lilac, u.violet);
                        Fx.Emit(FxLayer.Impact, last, dust);
                    }
                }
                float pq = (age - pulseAt) / Mathf.Max(0.01f, u.pulseLife);
                float bump = pq >= 0 && pq < 1 ? Ease.Bump(pq, 0.2f) : 0;
                float breath = Mathf.Sin(age * u.breathSpeed);
                float end = endAt < 0 ? 0 : Mathf.Clamp01((age - endAt) / Mathf.Max(0.01f, u.endTime));
                if (end >= 1) { GlassAlpha(view, 1); Object.Destroy(it.go); return; }
                float a = 1 - Ease.InQuad(end);
                float sz = u.brandSize * scale * (1 + u.breathScale * breath + u.pulseScale * bump) * (1 + 0.25f * end);
                var rot = Quaternion.Euler(0, 0, u.brandTilt);

                back.rectTransform.sizeDelta = Vector2.one * sz * u.backScale;
                back.color = Fx.Hdr(u.ink, u.backAlpha * a);
                glow.rectTransform.sizeDelta = Vector2.one * u.pulseGlowSize * (0.8f + 0.4f * bump);
                glow.color = Fx.Hdr(u.violet, (u.pulseGlowAlpha * bump + u.stampGlowHold * (1 - cool)) * a);
                // the rune circle: shown by a pulse, turning while it opens and fades
                float rq = pq >= 0 && pq < 1 ? pq : 1;
                ring.rectTransform.sizeDelta = Vector2.one * u.pulseRuneSize * (0.85f + 0.3f * Ease.OutCubic(rq));
                ring.rectTransform.localRotation = Quaternion.Euler(0, 0, ringTurn + u.runeTurn * age);
                ring.color = Fx.Hdr(u.violet, u.pulseRuneAlpha * (1 - Ease.InQuad(rq)) * (rq < 1 ? 1 : 0) * a);
                fill.rectTransform.sizeDelta = line.rectTransform.sizeDelta = Vector2.one * sz;
                fill.rectTransform.localRotation = line.rectTransform.localRotation = rot;
                fill.color = Fx.Hdr(art != null ? Color.white : Color.Lerp(u.lilac, u.violet, cool), a * (art != null ? 0.8f + 0.2f * Mathf.Max(bump, 1 - cool) : 1));
                float lit = Mathf.Max(u.edgeSteady + u.edgeBreath * breath, bump, 1 - cool);
                line.color = Fx.Hdr(u.lilac, Mathf.Clamp01(lit) * a);

                // moves left: dots on an arc under the mark (a smile round its centre), each on a dark backing
                int shown = Mathf.Clamp(n, 0, maxPips);
                for (int i = 0; i < maxPips; i++)
                {
                    bool on = i < shown;
                    float pa = (-90f + (i - (shown - 1) * 0.5f) * u.pipStep) * Mathf.Deg2Rad;
                    float pk = Ease.OutBack(Mathf.Clamp01((age - u.stampTime - 0.04f * i) / 0.15f), 2f);
                    pipBack[i].rectTransform.anchoredPosition = pips[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(pa), Mathf.Sin(pa)) * u.pipRadius;
                    pipBack[i].rectTransform.sizeDelta = Vector2.one * (u.pipSize + 8) * pk;
                    pips[i].rectTransform.sizeDelta = Vector2.one * u.pipSize * pk;
                    pipBack[i].color = Fx.Hdr(u.ink, on ? 0.8f * a : 0);
                    pips[i].color = Fx.Hdr(Color.Lerp(u.violet, u.lilac, bump * 0.5f), on ? a : 0);
                }
            };
            current = g;
            return g;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Fades the boss stage's cracked glass (a child named HexGlass on the body) without touching BossStage.</summary>
        static void GlassAlpha(BossView view, float a)
        {
            if (view == null || view.body == null) return;
            var glass = view.body.Find("HexGlass");
            if (glass == null) return;
            var cg = glass.GetComponent<CanvasGroup>();
            if (cg == null) { if (a >= 1) return; cg = glass.gameObject.AddComponent<CanvasGroup>(); cg.interactable = false; cg.blocksRaycasts = false; }
            if (!Mathf.Approximately(cg.alpha, a)) cg.alpha = a;
        }

        /// <summary>
        /// The x1.5 chips on the Numbers layer (DamageNumbers.BossHit pops them while the boss is hexed) in hex lilac with a
        /// dark plum edge; the big hit's chip is raised to chipBigSize. Runs every frame, as the number's own first-frame
        /// outline can land after this.
        /// </summary>
        static void RestyleChips(HexTuning u)
        {
            var layer = S.Layer(FxLayer.Numbers);
            if (layer == null) return;
            Color32 edge = u.chipOutlineColour;
            foreach (var t in layer.GetComponentsInChildren<TMPro.TextMeshProUGUI>())
            {
                if (t.text != "x1.5" || t.name.StartsWith("text_")) continue;   // not the edge copies of a dark-edged text
                var c = u.chipColour; c.a = t.color.a;
                if (t.color != c) t.color = c;
                if (t.fontSize >= u.chipBigFrom && t.fontSize < u.chipBigSize) t.fontSize = u.chipBigSize;
                if (t.fontSharedMaterial == null || !t.gameObject.activeInHierarchy) continue;
                var oc = t.outlineColor;
                if (oc.r != edge.r || oc.g != edge.g || oc.b != edge.b || !Mathf.Approximately(t.outlineWidth, u.chipOutline)) { t.outlineWidth = u.chipOutline; t.outlineColor = edge; }
            }
        }

        static void Radial(Image im)
        {
            im.type = Image.Type.Filled; im.fillMethod = Image.FillMethod.Radial360;
            im.fillOrigin = (int)Image.Origin360.Left; im.fillClockwise = true; im.fillAmount = 0;
        }

        static void Anchor(RectTransform rt) { rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero; }

        /// <summary>A child image in play px under an anchored group.</summary>
        static Image Part(RectTransform parent, Sprite sp, Vector2 pos, Vector2 size, Color col, Material mat)
        {
            var go = new GameObject(sp != null ? sp.name : "part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }

        /// <summary>A child image centred on its group, hidden until the tick sizes and colours it.</summary>
        static Image Kid(RectTransform parent, Sprite sp, Color col, Material mat)
        {
            var go = new GameObject(sp != null ? sp.name : "part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = Vector2.zero;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = Fx.Hdr(col, 0); img.material = mat; img.raycastTarget = false;
            return img;
        }

        // ------------------------------------------------------------------ shapes (alpha only, RGB a shade for the tint)

        delegate Color PixelFn(float x, float y, float texel);

        static Sprite Make(string name, int w, int h, PixelFn fn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            float texel = 2f / w;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * 2 - 1, v = (y + 0.5f) / h * 2 - 1;
                    var c = fn(u, v, texel);
                    px[y * w + x] = new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.a) * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        // the crescent in -1..1: the outer disc (radius 0.9, a slight hand wobble) less a bite disc up and to the left
        static readonly Vector2 BiteC = new Vector2(-0.4f, 0.12f);
        const float OuterR = 0.9f, BiteR = 0.76f;

        static float OuterDist(float x, float y, float wob)
        {
            float a = Mathf.Atan2(y, x);
            float r = OuterR + wob * (0.016f * Mathf.Sin(a * 5 + 0.7f) + 0.01f * Mathf.Sin(a * 11 + 2.1f));
            return r - Mathf.Sqrt(x * x + y * y);
        }

        static float BiteDist(float x, float y, Vector2 c, float r) { float dx = x - c.x, dy = y - c.y; return Mathf.Sqrt(dx * dx + dy * dy) - r; }

        /// <summary>Inside distance of the crescent (positive inside, half-size units).</summary>
        static float Crescent(float x, float y, float wob, Vector2 bite, float biteR) => Mathf.Min(OuterDist(x, y, wob), BiteDist(x, y, bite, biteR));

        static Color BodyFn(float x, float y, float texel)
        {
            float d = Crescent(x, y, 1, BiteC, BiteR);
            float a = Mathf.Clamp01(d / (texel * 1.5f) + 0.5f);
            if (a <= 0) return new Color(1, 1, 1, 0);
            // lighter along the outer back, deeper inside, a faint chalk grain
            float back = 1 - Mathf.Clamp01(OuterDist(x, y, 1) / 0.22f);
            float grain = Mathf.PerlinNoise(x * 9 + 3.1f, y * 9 + 1.7f);
            float shade = Mathf.Clamp01(0.68f + 0.32f * back) * (0.9f + 0.1f * grain);
            return new Color(shade, shade, shade, a);
        }

        static Color DoodleFn(float x, float y, float texel)
        {
            const float w = 0.05f;
            // two hand lines round the crescent, the second a little off and with its own wobble, like a quick sketch
            float d1 = Crescent(x, y, 1, BiteC, BiteR);
            float d2 = Crescent(x * 1.02f + 0.015f, y * 1.02f - 0.02f, -1.4f, BiteC + new Vector2(0.03f, -0.02f), BiteR - 0.015f);
            float l1 = Mathf.Clamp01((w - Mathf.Abs(d1)) / (texel * 1.5f) + 0.5f);
            float l2 = Mathf.Clamp01((w * 0.6f - Mathf.Abs(d2)) / (texel * 1.5f) + 0.5f) * 0.75f;
            // hatching inside: diagonal strokes that stop short of the edge
            float hatch = 0;
            if (d1 > w * 1.4f)
            {
                // a stroke every 0.2 half-sizes (19 px on the 190 px brand), a quarter of that wide
                float s = (x + y * 0.55f) * 5f;
                float f = Mathf.Abs(s - Mathf.Round(s));
                hatch = Mathf.Clamp01((0.12f - f) / 0.05f + 0.5f) * 0.55f * Mathf.Clamp01((d1 - w * 1.4f) / 0.05f);
            }
            float a = Mathf.Max(l1, Mathf.Max(l2, hatch));
            return new Color(1, 1, 1, a);
        }

        // rune glyphs, segments in -1..1 glyph space (x0, y0, x1, y1 ...)
        static readonly float[][] Glyphs =
        {
            new[] { 0f, -1f, 0f, 1f, 0f, 0.2f, 0.7f, 0.8f, 0f, 0.2f, -0.7f, 0.8f },          // a fork
            new[] { -0.7f, -1f, 0f, 1f, 0f, 1f, 0.7f, -1f, -0.4f, -0.1f, 0.4f, -0.1f },      // an A
            new[] { -0.6f, 1f, 0.6f, 0.3f, 0.6f, 0.3f, -0.6f, -0.3f, -0.6f, -0.3f, 0.6f, -1f }, // a zigzag
            new[] { 0f, -1f, 0f, 1f, -0.6f, 0.5f, 0.6f, 0.5f, -0.6f, -0.3f, 0.6f, -0.3f },   // a double cross
            new[] { -0.6f, -1f, -0.6f, 1f, -0.6f, 1f, 0.6f, 0.4f, 0.6f, 0.4f, -0.6f, -0.1f }, // a flag
            new[] { -0.7f, 0.9f, 0.7f, -0.9f, 0.7f, 0.9f, -0.7f, -0.9f, -0.8f, 0f, 0.8f, 0f }, // a star cross
            new[] { 0f, -1f, 0f, 1f, -0.7f, -0.2f, 0f, 0.5f, 0.7f, -0.2f, 0f, 0.5f },        // an arrow
            new[] { -0.6f, 1f, -0.6f, -1f, -0.6f, -1f, 0.6f, -1f, 0.6f, -1f, 0.6f, 0.2f },   // a hook
        };

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        static Color RunesFn(float x, float y, float texel)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (r < 0.66f || r > 0.99f) return new Color(1, 1, 1, 0);
            float soft = texel * 1.5f;
            const float lw = 0.03f;
            float a = 0;
            // two thin rings
            a = Mathf.Max(a, Mathf.Clamp01((lw - Mathf.Abs(r - 0.955f)) / soft + 0.5f));
            a = Mathf.Max(a, Mathf.Clamp01((lw * 0.8f - Mathf.Abs(r - 0.79f)) / soft + 0.5f));
            float ang = Mathf.Atan2(y, x);
            const int n = 8;
            float step = Mathf.PI * 2 / n;
            // ticks inside the inner ring, between the glyphs
            float tk = ang / step + 0.5f; float tf = Mathf.Abs(tk - Mathf.Round(tk)) * step * r;
            if (r > 0.69f && r < 0.79f) a = Mathf.Max(a, Mathf.Clamp01((lw * 0.8f - tf) / soft + 0.5f));
            // the glyph nearest this angle, in its own upright frame (up = outward)
            int gi = Mathf.RoundToInt(ang / step); float ga = gi * step;
            var centre = new Vector2(Mathf.Cos(ga), Mathf.Sin(ga)) * 0.873f;
            var outward = centre.normalized; var tangent = new Vector2(-outward.y, outward.x);
            var dp = new Vector2(x, y) - centre;
            const float gs = 0.062f;
            var q = new Vector2(Vector2.Dot(dp, tangent), Vector2.Dot(dp, outward)) / gs;
            if (Mathf.Abs(q.x) < 1.6f && Mathf.Abs(q.y) < 1.6f)
            {
                var g = Glyphs[((gi % n) + n) % n];
                float best = 9;
                for (int i = 0; i + 3 < g.Length; i += 4) best = Mathf.Min(best, SegDist(q, new Vector2(g[i], g[i + 1]), new Vector2(g[i + 2], g[i + 3])));
                a = Mathf.Max(a, Mathf.Clamp01((lw - best * gs) / soft + 0.5f));
            }
            return new Color(1, 1, 1, a);
        }
    }
}
