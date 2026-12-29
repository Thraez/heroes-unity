using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>How a Rare hero's card behaves. One value per Rare in <see cref="RareKit.Table"/>.</summary>
    public enum RareStyle { Ember, Tide, Grove, Sun, Dusk }

    /// <summary>
    /// One row of the Rare kit table. Retune a hero here: colours, how often idle bits spawn, and the style that picks the
    /// shapes. <see cref="mid"/> left clear (alpha 0) means "use the hero's accent from the Inspector asset".
    /// </summary>
    public sealed class RareSpec
    {
        public string slug;
        public RareStyle style;
        /// <summary>The bright colour (flare cores, sparks).</summary>
        public Color hot;
        /// <summary>The body colour. Clear means the HeroAsset accent, then the palette glow of the hero's colour.</summary>
        public Color mid;
        /// <summary>The second colour (shards, rims, dark smoke).</summary>
        public Color alt;
        /// <summary>Idle things spawned per second (ripples use their own timer, 1 per 2.5 s).</summary>
        public float idleRate = 1.5f;
    }

    /// <summary>
    /// Small effects on the hero cards of the five Rare heroes, so they read as different characters: a quiet idle that
    /// plays all fight long, a short flare when the hero casts, a short splash when the card is hit, and a stronger idle
    /// plus a soft glow behind the card when the bar is full. It draws only on Fx layers and never moves a card, a
    /// portrait or any HUD transform. Owned by <see cref="HeroesFx"/>, which calls <see cref="Tick"/>, <see cref="Cast"/>,
    /// <see cref="Hurt"/> and <see cref="Ready"/>. Heroes that are not in the table get nothing.
    /// </summary>
    public sealed class RareKit
    {
        // The table. Slug is the hero name in lower case with hyphens. It picks the style; the colours and idle rate
        // of each hero live in RareKitTuning.heroes.
        public static readonly RareSpec[] Table =
        {
            new RareSpec { slug = "vessa-coalheart", style = RareStyle.Ember },
            new RareSpec { slug = "mirel-tidecall", style = RareStyle.Tide },
            new RareSpec { slug = "thorne-mossback", style = RareStyle.Grove },
            new RareSpec { slug = "sola-brightstep", style = RareStyle.Sun },
            new RareSpec { slug = "wren-gloamweaver", style = RareStyle.Dusk },
        };

        sealed class Slot
        {
            public string name; public RareSpec spec; public Color accent;
            public float acc, ripple, glowK, pulse;
            public Image glow, bas;
        }

        readonly HeroesFx fx;
        readonly Slot[] slots = { new Slot(), new Slot(), new Slot(), new Slot(), new Slot() };
        FxStage S => fx.S;

        public RareKit(HeroesFx owner) { fx = owner; }

        public static string Slug(string name) => string.IsNullOrEmpty(name) ? "" : name.ToLowerInvariant().Replace(' ', '-');
        public static RareSpec Find(string name)
        {
            string s = Slug(name);
            foreach (var r in Table)
            {
                if (r.slug != s) continue;
                // the colours and idle rate come from the tuning asset; a hero with no row there gets no kit
                foreach (var look in Tuning<RareKitTuning>.I.heroes)
                    if (look != null && look.slug == s)
                        return new RareSpec { slug = r.slug, style = r.style, hot = look.hot, mid = look.mid, alt = look.alt, idleRate = look.idleRate };
                return null;
            }
            return null;
        }

        bool Reduced => S != null && S.feel != null && S.feel.reducedMotion;

        void Resolve(Slot sl, Hero h)
        {
            if (sl.name == h.Name) return;
            sl.name = h.Name; sl.spec = Find(h.Name);
            if (sl.spec == null) return;
            var ha = HeroesCatalog.I != null ? HeroesCatalog.I.Hero(h.Name) : null;
            sl.accent = ha != null ? ha.accent : HeroesPalette.Glow(h.C);
        }

        static Color Mid(Slot sl) => sl.spec.mid.a > 0 ? sl.spec.mid : sl.accent;

        // ------------------------------------------------------------------ frame

        /// <summary>Once a frame: idle motes, the ready glow. Uses real time, so it does not depend on hit-stop.</summary>
        public void Tick(float realDt)
        {
            var g = fx.G; if (g == null || S == null) return;
            var tk = Tuning<RareKitTuning>.I;
            float hh = tk.cardHalf.y;
            for (int s = 0; s < 5 && s < g.team.Length; s++)
            {
                var sl = slots[s]; var h = g.team[s];
                Resolve(sl, h);
                if (sl.spec == null) { SetGlow(sl, s, 0, tk); continue; }
                bool alive = h.Hp > 0 && !h.Bench;
                bool ready = alive && (h.Charge >= h.Need || h.Queued);
                bool still = !alive || Reduced;
                float now = HeroesFx.Now;

                // the soft glow behind the card: fades in when ready, still (no pulse) under reduced motion
                sl.glowK = Mathf.MoveTowards(sl.glowK, ready ? 1 : 0, realDt * tk.glowFade);
                sl.pulse = Mathf.Max(0, sl.pulse - realDt * tk.pulseFade);
                float wave = Reduced ? tk.glowStill : tk.glowBase + tk.glowSwing * Mathf.Sin(now * tk.glowSpeed + s);
                SetGlow(sl, s, sl.glowK * (tk.glowAlpha * wave + tk.glowPulseAlpha * sl.pulse), tk);

                // ember base glow, a slow warm pulse while idle
                BaseGlow(sl, s, !still, now, tk);
                if (still) { sl.acc = 0; continue; }

                float boost = ready ? tk.readyBoost : 1f;
                sl.acc += sl.spec.idleRate * boost * realDt;
                int n = 0;
                while (sl.acc >= 1 && n < 2) { sl.acc -= 1; n++; Idle(sl, s, tk); }
                if (sl.acc > 1) sl.acc = 1;

                if (sl.spec.style == RareStyle.Tide)
                {
                    sl.ripple -= realDt * boost;
                    if (sl.ripple <= 0)
                    {
                        sl.ripple = tk.rippleEvery;
                        Fx.Ring(FxLayer.BoardFx, new Vector2(HeroesFx.Card(s).x, HeroesFx.Card(s).y - hh + tk.rippleLift), Mid(sl), tk.rippleFrom, tk.rippleTo, tk.rippleLife, tk.rippleBright, true, 0, tk.rippleAlpha);
                    }
                }
            }
        }

        Image MakeImage(Slot sl, string name, FxLayer layer, float intensity)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(S.Layer(layer), false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>(); img.sprite = FxTex.Get(FxShape.Glow); img.material = FxMat.Add(intensity); img.raycastTarget = false;
            img.color = new Color(1, 1, 1, 0); go.SetActive(false);
            return img;
        }

        void SetGlow(Slot sl, int s, float alpha, RareKitTuning tk)
        {
            if (alpha <= 0.002f) { if (sl.glow != null && sl.glow.gameObject.activeSelf) sl.glow.gameObject.SetActive(false); return; }
            if (sl.glow == null) sl.glow = MakeImage(sl, "rare_glow_" + s, FxLayer.BoardFx, tk.glowBright);
            if (!sl.glow.gameObject.activeSelf) sl.glow.gameObject.SetActive(true);
            var c = HeroesFx.Card(s);
            sl.glow.rectTransform.anchoredPosition = c; sl.glow.rectTransform.sizeDelta = tk.glowSize;
            sl.glow.color = Fx.Hdr(Color.Lerp(Mid(sl), sl.spec.hot, tk.glowMix), alpha);
        }

        void BaseGlow(Slot sl, int s, bool on, float now, RareKitTuning tk)
        {
            bool want = on && sl.spec.style == RareStyle.Ember;
            if (!want) { if (sl.bas != null && sl.bas.gameObject.activeSelf) sl.bas.gameObject.SetActive(false); return; }
            if (sl.bas == null) sl.bas = MakeImage(sl, "rare_base_" + s, FxLayer.BoardFx, tk.baseBright);
            if (!sl.bas.gameObject.activeSelf) sl.bas.gameObject.SetActive(true);
            var c = HeroesFx.Card(s);
            sl.bas.rectTransform.anchoredPosition = new Vector2(c.x, c.y - tk.cardHalf.y + tk.baseLift);
            sl.bas.rectTransform.sizeDelta = tk.baseSize;
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * tk.baseSpeed + s * 1.7f);
            sl.bas.color = Fx.Hdr(sl.spec.alt, tk.baseAlphaLow + tk.baseAlphaSwing * pulse);
        }

        // ------------------------------------------------------------------ idle

        static Vector2 Rand(Vector2 c, float hw, float hh) => new Vector2(c.x + Fx.Rand(-hw, hw), c.y + Fx.Rand(-hh, hh));

        FxItem Mote(FxShape shape, Material mat, Vector2 pos, float size, float life, Action<FxItem, float> tick) =>
            S.Sprite(FxLayer.BoardFx, FxTex.Get(shape), pos, Vector2.one * size, new Color(1, 1, 1, 0), mat, life, tick);

        void Idle(Slot sl, int s, RareKitTuning tk)
        {
            float HalfW = tk.cardHalf.x, HalfH = tk.cardHalf.y;
            var sp = sl.spec; var c = HeroesFx.Card(s); var mid = Mid(sl);
            switch (sp.style)
            {
                case RareStyle.Ember:
                    {   // an ember lifting off the lower edge
                        var p0 = new Vector2(c.x + Fx.Rand(-HalfW + tk.emberInset, HalfW - tk.emberInset), c.y - HalfH + tk.emberLift);
                        float size = Fx.Rand(tk.emberSize.x, tk.emberSize.y), rise = Fx.Rand(tk.emberRise.x, tk.emberRise.y), life = Fx.Rand(tk.emberLife.x, tk.emberLife.y), sway = Fx.Rand(tk.emberSway.x, tk.emberSway.y), ph = Fx.Rand(0, 6.28f);
                        float shrink = tk.emberShrink, bump = tk.emberBump;
                        Mote(FxShape.Dot, FxMat.Add(tk.emberBright), p0, size, life, (it, p) =>
                        {
                            it.rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(p * 6 + ph) * sway, rise * Ease.OutQuad(p));
                            it.rt.sizeDelta = Vector2.one * size * (1 - shrink * p);
                            it.img.color = Fx.Hdr(Color.Lerp(sp.hot, mid, Mathf.Clamp01(p * 2)), Ease.Bump(p, bump));
                        });
                        break;
                    }
                case RareStyle.Tide:
                    {   // a small bubble rising with a wobble
                        var p0 = new Vector2(c.x + Fx.Rand(-HalfW + tk.tideInset, HalfW - tk.tideInset), c.y - HalfH + Fx.Rand(tk.tideLift.x, tk.tideLift.y));
                        float size = Fx.Rand(tk.tideSize.x, tk.tideSize.y), rise = Fx.Rand(tk.tideRise.x, tk.tideRise.y), life = Fx.Rand(tk.tideLife.x, tk.tideLife.y), wob = Fx.Rand(tk.tideWobble.x, tk.tideWobble.y), ph = Fx.Rand(0, 6.28f);
                        float tMix = tk.tideMix, tAlpha = tk.tideAlpha, tBump = tk.tideBump;
                        Mote(FxShape.Ring, FxMat.Add(tk.tideBright), p0, size, life, (it, p) =>
                        {
                            it.rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(p * 11 + ph) * wob, rise * p);
                            it.img.color = Fx.Hdr(Color.Lerp(mid, sp.hot, tMix), tAlpha * Ease.Bump(p, tBump));
                        });
                        break;
                    }
                case RareStyle.Grove:
                    {   // a leaf drifting down past the card
                        var p0 = new Vector2(c.x + Fx.Rand(-HalfW, HalfW), c.y + HalfH - tk.groveEdge);
                        float size = Fx.Rand(tk.groveSize.x, tk.groveSize.y), fall = HalfH * 2 - tk.groveEdge, life = Fx.Rand(tk.groveLife.x, tk.groveLife.y), sway = Fx.Rand(tk.groveSway.x, tk.groveSway.y), ph = Fx.Rand(0, 6.28f), spin = Fx.Rand(tk.groveSpin.x, tk.groveSpin.y);
                        var col = Color.Lerp(mid, sp.hot, Fx.Rand(tk.groveMix.x, tk.groveMix.y));
                        float tilt = tk.groveTilt, gAlpha = tk.groveAlpha, gBump = tk.groveBump;
                        Mote(FxShape.Leaf, FxMat.Alpha(1f), p0, size, life, (it, p) =>
                        {
                            it.rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(p * 7 + ph) * sway, -fall * p);
                            it.rt.localRotation = Quaternion.Euler(0, 0, spin * p * life + Mathf.Sin(p * 7 + ph) * tilt);
                            it.img.color = Fx.Hdr(col, gAlpha * Ease.Bump(p, gBump));
                        });
                        break;
                    }
                case RareStyle.Sun:
                    {   // a glint twinkling on the card
                        var p0 = Rand(c, HalfW - tk.sunInsetX, HalfH - tk.sunInsetY);
                        float size = Fx.Rand(tk.sunSize.x, tk.sunSize.y), life = Fx.Rand(tk.sunLife.x, tk.sunLife.y), rot = Fx.Rand(tk.sunRot.x, tk.sunRot.y);
                        float sBump = tk.sunBump, sFrom = tk.sunFrom, sGrow = tk.sunGrow, sSpin = tk.sunSpin, sMix = tk.sunMix;
                        Mote(FxShape.Star, FxMat.Add(tk.sunBright), p0, size, life, (it, p) =>
                        {
                            float k = Ease.Bump(p, sBump);
                            it.rt.sizeDelta = Vector2.one * size * (sFrom + sGrow * k);
                            it.rt.localRotation = Quaternion.Euler(0, 0, rot + p * sSpin);
                            it.img.color = Fx.Hdr(Color.Lerp(mid, sp.hot, sMix), k);
                        });
                        break;
                    }
                case RareStyle.Dusk:
                    {   // a violet mote drifting sideways
                        float dir = Fx.Rand(0, 1) < 0.5f ? -1 : 1;
                        var p0 = new Vector2(c.x - dir * (HalfW + tk.duskOut), c.y + Fx.Rand(-HalfH + tk.duskEdge, HalfH - tk.duskEdge));
                        float size = Fx.Rand(tk.duskSize.x, tk.duskSize.y), drift = Fx.Rand(tk.duskDrift.x, tk.duskDrift.y), life = Fx.Rand(tk.duskLife.x, tk.duskLife.y), bob = Fx.Rand(tk.duskBob.x, tk.duskBob.y), ph = Fx.Rand(0, 6.28f);
                        float dMix = tk.duskMix, dAlpha = tk.duskAlpha, dBump = tk.duskBump;
                        Mote(FxShape.Glow, FxMat.Add(tk.duskBright), p0, size * 2, life, (it, p) =>
                        {
                            it.rt.anchoredPosition = p0 + new Vector2(dir * drift * p, Mathf.Sin(p * 5 + ph) * bob);
                            it.img.color = Fx.Hdr(Color.Lerp(mid, sp.hot, dMix), dAlpha * Ease.Bump(p, dBump));
                        });
                        break;
                    }
            }
        }

        // ------------------------------------------------------------------ events

        /// <summary>The bar just filled: a few extra bits at once so the change is seen. The glow itself follows the state.</summary>
        public void Ready(int slot)
        {
            if (slot < 0 || slot >= 5) return;
            var tk = Tuning<RareKitTuning>.I;
            var sl = slots[slot]; var g = fx.G;
            if (g != null && slot < g.team.Length) Resolve(sl, g.team[slot]);
            if (sl.spec == null) return;
            sl.pulse = 1;
            if (Reduced) return;
            for (int i = 0; i < tk.readyBits; i++) Idle(sl, slot, tk);
        }

        float Scale(int weight, RareKitTuning tk) => (weight <= 0 ? tk.hitScale.x : weight == 1 ? tk.hitScale.y : tk.hitScale.z) * (Reduced ? tk.reducedScale : 1f);
        int N(int n, float k) => Mathf.Max(1, Mathf.RoundToInt(n * k));

        static FxBurst Drops(Color core, Color glow, int n, RareKitTuning tk)
        {
            var b = new FxBurst { count = n, lifeMin = tk.dropLife.x, lifeMax = tk.dropLife.y, speedMin = tk.dropSpeed.x, speedMax = tk.dropSpeed.y, sizeMin = tk.dropSize.x, sizeMax = tk.dropSize.y, gravity = tk.dropGravity, radius = tk.dropRadius, shape = FxShape.Dot, intensity = tk.dropBright, angle = tk.dropAngle, arc = tk.dropArc };
            return b.Cols(core, glow);
        }

        /// <summary>The hero casts: a short flare on its card, for the kinds whose cutscene has no portrait band. Where there is
        /// a band it lies right over the row, and this flare (on the Impact layer, over the cutscene) was a pale ring across
        /// the hero's eyes, so it is left out.</summary>
        public void Cast(int slot)
        {
            if (slot < 0 || slot >= 5 || S == null) return;
            var g = fx.G; if (g == null || slot >= g.team.Length) return;
            var sl = slots[slot]; Resolve(sl, g.team[slot]);
            if (sl.spec == null) return;
            if (g.team[slot].Sp != null && CutsceneDirector.Make(g.team[slot].Sp.Kind).ShowsBand) return;
            var tk = Tuning<RareKitTuning>.I;
            var sp = sl.spec; var c = HeroesFx.Card(slot); var mid = Mid(sl);
            float k = Reduced ? tk.reducedScale : 1f;
            const FxLayer L = FxLayer.Impact;
            switch (sp.style)
            {
                case RareStyle.Ember:
                    {
                        Fx.Glow(L, c, Color.Lerp(sp.hot, mid, tk.emberCastMix), tk.emberCastSize * k + tk.emberCastAdd, tk.emberCastLife, tk.emberCastBright);
                        var b = Fx.Embers(sp.hot, mid).Count(N(tk.emberCastCount, k));
                        b.angle = tk.emberCastAngle; b.arc = tk.emberCastArc; b.speedMin = tk.emberCastSpeed.x; b.speedMax = tk.emberCastSpeed.y; b.lifeMin = tk.emberCastLifeSpan.x; b.lifeMax = tk.emberCastLifeSpan.y; b.gravity = tk.emberCastGravity; b.radius = tk.emberCastRadius; b.noise = tk.emberCastNoise; b.sizeMin = tk.emberCastBit.x; b.sizeMax = tk.emberCastBit.y;
                        Fx.Emit(L, new Vector2(c.x, c.y - tk.emberCastDrop), b);
                        break;
                    }
                case RareStyle.Tide:
                    {
                        var b = Drops(sp.hot, mid, N(tk.tideCastCount, k), tk); b.arc = tk.tideCastArc; b.speedMin = tk.tideCastSpeed.x; b.speedMax = tk.tideCastSpeed.y;
                        Fx.Emit(L, new Vector2(c.x, c.y - tk.tideCastDrop), b);
                        Fx.Ring(L, new Vector2(c.x, c.y - tk.tideCastDrop), mid, tk.tideRingFrom, tk.tideRingSize * k + tk.tideRingAdd, tk.tideRingLife, tk.tideRingBright);
                        Fx.Glow(L, c, sp.alt, tk.tideGlowSize * k + tk.tideGlowAdd, tk.tideGlowLife, tk.tideGlowBright);
                        break;
                    }
                case RareStyle.Grove:
                    {
                        var b = Fx.Motes(sp.hot, mid).Count(N(tk.groveCastCount, k));
                        b.shape = FxShape.Leaf; b.additive = false; b.intensity = tk.groveCastBright; b.inward = tk.groveCastInward; b.orbit = tk.groveCastOrbit; b.lifeMin = tk.groveCastLife.x; b.lifeMax = tk.groveCastLife.y; b.sizeMin = tk.groveCastBit.x; b.sizeMax = tk.groveCastBit.y; b.shrink = false;
                        Fx.Emit(L, c, b);
                        Fx.Ring(L, c, Color.Lerp(mid, sp.alt, tk.groveRingMix), tk.groveRingFrom, tk.groveRingSize * k + tk.groveRingAdd, tk.groveRingLife, tk.groveRingBright);
                        break;
                    }
                case RareStyle.Sun:
                    {
                        // starburst: a four-point star, eight short rays and a gold ring
                        float starFrom = tk.sunStarFrom, starTo = tk.sunStarSize * k + tk.sunStarAdd, starTurn = tk.sunStarTurn;
                        S.Sprite(L, FxTex.Get(FxShape.Star), c, Vector2.one * tk.sunStarStart, new Color(1, 1, 1, 0), FxMat.Add(tk.sunStarBright), tk.sunStarLife, (it, p) =>
                        {
                            float e = Ease.OutCubic(p);
                            it.rt.sizeDelta = Vector2.one * Mathf.Lerp(starFrom, starTo, e);
                            it.rt.localRotation = Quaternion.Euler(0, 0, starTurn * e);
                            it.img.color = Fx.Hdr(Color.Lerp(sp.hot, mid, p), 1 - Ease.InQuad(p));
                        });
                        int rays = Reduced ? tk.sunRaysReduced : tk.sunRays;
                        float rayFrom = tk.sunRayFrom.x, rayTo = tk.sunRayFrom.y, rayW = tk.sunRayWidth, rayWMin = tk.sunRayWidthMin;
                        for (int i = 0; i < rays; i++)
                        {
                            float ang = i * 360f / rays + tk.sunRayOffset;
                            var it = S.Sprite(L, FxTex.Get(FxShape.Wedge), c, tk.sunRayBase, new Color(1, 1, 1, 0), FxMat.Add(tk.sunRayBright), tk.sunRayLife, null);
                            it.rt.pivot = new Vector2(0, 0.5f); it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                            float len = Fx.Rand(tk.sunRayLen.x, tk.sunRayLen.y) * (tk.sunRayKeep + (1 - tk.sunRayKeep) * k);
                            it.tick = (x, p) =>
                            {
                                float e = Ease.OutCubic(p);
                                x.rt.anchoredPosition = c + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * Mathf.Lerp(rayFrom, rayTo, e);
                                x.rt.sizeDelta = new Vector2(len * e, rayW * (1 - p) + rayWMin);
                                x.img.color = Fx.Hdr(Color.Lerp(sp.hot, mid, p), 1 - Ease.InQuad(p));
                            };
                        }
                        Fx.Ring(L, c, sp.alt, tk.sunRingFrom, tk.sunRingSize * k + tk.sunRingAdd, tk.sunRingLife, tk.sunRingBright);
                        break;
                    }
                case RareStyle.Dusk:
                    {
                        // eclipse: a dark disc growing with a violet rim glow around it
                        float r1 = tk.duskRadius * k + tk.duskRadiusAdd, discFrom = tk.duskDiscFrom, discAlpha = tk.duskDiscAlpha;
                        S.Sprite(L, FxTex.Get(FxShape.Dot), c, Vector2.one * tk.duskDiscSize, new Color(1, 1, 1, 0), FxMat.Alpha(1f), tk.duskDiscLife, (it, p) =>
                        {
                            float r = Mathf.Lerp(discFrom, r1, Ease.OutCubic(p));
                            it.rt.sizeDelta = Vector2.one * r * 2;
                            it.img.color = Fx.Hdr(sp.alt, discAlpha * (1 - Ease.InQuad(p)));
                        });
                        Fx.Ring(L, c, sp.hot, tk.duskRingFrom, r1 + tk.duskRingExtra, tk.duskRingLife, tk.duskRingBright);
                        Fx.Glow(L, c, mid, r1 * tk.duskGlowScale, tk.duskGlowLife, tk.duskGlowBright);
                        break;
                    }
            }
        }

        /// <summary>The hero's card was hit (weight 0 light, 1 normal, 2 heavy). Short splash at the hit point.</summary>
        public void Hurt(int slot, int weight)
        {
            if (slot < 0 || slot >= 5 || S == null) return;
            var g = fx.G; if (g == null || slot >= g.team.Length) return;
            var sl = slots[slot]; Resolve(sl, g.team[slot]);
            if (sl.spec == null) return;
            var tk = Tuning<RareKitTuning>.I;
            var sp = sl.spec; var at = HeroesFx.CardTop(slot) + tk.hitAt; var mid = Mid(sl);
            float k = Scale(weight, tk);
            const FxLayer L = FxLayer.Impact;
            switch (sp.style)
            {
                case RareStyle.Ember:
                    {
                        for (int side = 0; side < 2; side++)
                        {
                            var b = Fx.Sparks(sp.hot, mid).Count(N(tk.emberHitCount, k));
                            b.angle = side == 0 ? tk.emberHitAngleA : tk.emberHitAngleB; b.arc = tk.emberHitArc; b.speedMin = tk.emberHitSpeed.x; b.speedMax = tk.emberHitSpeed.y; b.lifeMin = tk.emberHitLife.x; b.lifeMax = tk.emberHitLife.y; b.gravity = tk.emberHitGravity; b.Settle(4);
                            Fx.Emit(L, at, b);
                        }
                        var e = Fx.Embers(sp.hot, mid).Count(N(tk.emberBitCount, k)); e.lifeMin = tk.emberBitLife.x; e.lifeMax = tk.emberBitLife.y; e.speedMin = tk.emberBitSpeed.x; e.speedMax = tk.emberBitSpeed.y; e.sizeMin = tk.emberBitSize.x; e.sizeMax = tk.emberBitSize.y;
                        Fx.Emit(L, at, e);
                        break;
                    }
                case RareStyle.Tide:
                    {
                        var b = Drops(sp.hot, mid, N(tk.tideHitCount, k), tk); b.angle = tk.tideHitAngle; b.arc = tk.tideHitArc; b.speedMin = tk.tideHitSpeed.x; b.speedMax = tk.tideHitSpeed.y;
                        Fx.Emit(L, at, b);
                        Fx.Ring(L, at, mid, tk.tideHitRingFrom, tk.tideHitRingSize * Mathf.Sqrt(k) + tk.tideHitRingAdd, tk.tideHitRingLife, tk.tideHitRingBright, true, 0, tk.tideHitRingAlpha);
                        break;
                    }
                case RareStyle.Grove:
                    {
                        var chips = Fx.Shards(sp.alt, sp.alt).Count(N(tk.groveChips, k));
                        chips.core = sp.alt; chips.glow = Color.Lerp(sp.alt, mid, tk.groveChipMix); chips.end = new Color(chips.glow.r, chips.glow.g, chips.glow.b, 0);
                        chips.sizeMin = tk.groveChipSize.x; chips.sizeMax = tk.groveChipSize.y; chips.speedMin = tk.groveChipSpeed.x; chips.speedMax = tk.groveChipSpeed.y; chips.lifeMin = tk.groveChipLife.x; chips.lifeMax = tk.groveChipLife.y; chips.angle = tk.groveChipAngle; chips.arc = tk.groveChipArc; chips.gravity = tk.groveChipGravity;
                        Fx.Emit(L, at, chips);
                        var leaves = Fx.Shards(mid, sp.hot).Count(N(tk.groveLeaves, k));
                        leaves.shape = FxShape.Leaf; leaves.sizeMin = tk.groveLeafSize.x; leaves.sizeMax = tk.groveLeafSize.y; leaves.speedMin = tk.groveLeafSpeed.x; leaves.speedMax = tk.groveLeafSpeed.y; leaves.lifeMin = tk.groveLeafLife.x; leaves.lifeMax = tk.groveLeafLife.y; leaves.gravity = tk.groveLeafGravity; leaves.arc = tk.groveLeafArc; leaves.angle = tk.groveLeafAngle; leaves.spin = tk.groveLeafSpin;
                        Fx.Emit(L, at, leaves);
                        break;
                    }
                case RareStyle.Sun:
                    {
                        var b = Fx.Sparks(sp.hot, mid).Count(N(tk.sunHitCount, k));
                        b.angle = tk.sunHitAngle; b.arc = tk.sunHitArc; b.speedMin = tk.sunHitSpeed.x; b.speedMax = tk.sunHitSpeed.y; b.lifeMin = tk.sunHitLife.x; b.lifeMax = tk.sunHitLife.y; b.gravity = tk.sunHitGravity; b.Settle(4);
                        Fx.Emit(L, at, b);
                        Fx.Glow(L, at, Color.Lerp(Color.white, sp.alt, tk.sunHitGlowMix), tk.sunHitGlowSize * Mathf.Sqrt(k) + tk.sunHitGlowAdd, tk.sunHitGlowLife, tk.sunHitGlowBright);
                        break;
                    }
                case RareStyle.Dusk:
                    {
                        var b = Fx.Smoke(new Color(sp.alt.r + tk.duskSmokeAdd.r, sp.alt.g + tk.duskSmokeAdd.g, sp.alt.b + tk.duskSmokeAdd.b, tk.duskSmokeAlpha)).Count(N(tk.duskHitCount, k));
                        b.lifeMin = tk.duskHitLife.x; b.lifeMax = tk.duskHitLife.y; b.sizeMin = tk.duskHitSize.x; b.sizeMax = tk.duskHitSize.y; b.speedMin = tk.duskHitSpeed.x; b.speedMax = tk.duskHitSpeed.y; b.gravity = tk.duskHitGravity; b.Settle(3); b.sizeGrow = tk.duskHitGrow; b.angle = tk.duskHitAngle; b.arc = tk.duskHitArc; b.radius = tk.duskHitRadius;
                        Fx.Emit(L, at, b);
                        Fx.Glow(L, at, mid, tk.duskHitGlowSize * Mathf.Sqrt(k) + tk.duskHitGlowAdd, tk.duskHitGlowLife, tk.duskHitGlowBright);
                        break;
                    }
            }
        }
    }
}
