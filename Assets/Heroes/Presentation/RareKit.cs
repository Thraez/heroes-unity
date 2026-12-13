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
        // The table. Slug is the hero name in lower case with hyphens.
        public static readonly RareSpec[] Table =
        {
            new RareSpec { slug = "vessa-coalheart", style = RareStyle.Ember, hot = new Color(1f, 0.93f, 0.8f), mid = new Color(1f, 0.42f, 0.1f), alt = new Color(1f, 0.62f, 0.2f), idleRate = 1.5f },
            new RareSpec { slug = "mirel-tidecall", style = RareStyle.Tide, hot = new Color(0.85f, 0.97f, 1f), mid = new Color(0.25f, 0.65f, 1f), alt = new Color(0.5f, 0.85f, 1f), idleRate = 1.6f },
            new RareSpec { slug = "thorne-mossback", style = RareStyle.Grove, hot = new Color(0.75f, 1f, 0.55f), mid = new Color(0.35f, 0.75f, 0.28f), alt = new Color(0.45f, 0.3f, 0.16f), idleRate = 0.67f },
            new RareSpec { slug = "sola-brightstep", style = RareStyle.Sun, hot = new Color(1f, 0.98f, 0.85f), mid = new Color(1f, 0.8f, 0.25f), alt = new Color(1f, 0.9f, 0.5f), idleRate = 1.5f },
            new RareSpec { slug = "wren-gloamweaver", style = RareStyle.Dusk, hot = new Color(0.82f, 0.62f, 1f), mid = new Color(0.55f, 0.28f, 0.95f), alt = new Color(0.12f, 0.05f, 0.22f), idleRate = 1.2f },
        };

        /// <summary>Idle rate multiplier when the hero's bar is full.</summary>
        public const float ReadyBoost = 3f;
        /// <summary>The card, in play px, as the effects see it: half width and half height around Card(slot).</summary>
        const float HalfW = 90, HalfH = 205;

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
            foreach (var r in Table) if (r.slug == s) return r;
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
            for (int s = 0; s < 5 && s < g.team.Length; s++)
            {
                var sl = slots[s]; var h = g.team[s];
                Resolve(sl, h);
                if (sl.spec == null) { SetGlow(sl, s, 0); continue; }
                bool alive = h.Hp > 0 && !h.Bench;
                bool ready = alive && (h.Charge >= h.Need || h.Queued);
                bool still = !alive || Reduced;
                float now = HeroesFx.Now;

                // the soft glow behind the card: fades in when ready, still (no pulse) under reduced motion
                sl.glowK = Mathf.MoveTowards(sl.glowK, ready ? 1 : 0, realDt * 4f);
                sl.pulse = Mathf.Max(0, sl.pulse - realDt * 2f);
                float wave = Reduced ? 0.85f : 0.8f + 0.2f * Mathf.Sin(now * 3.2f + s);
                SetGlow(sl, s, sl.glowK * (0.34f * wave + 0.3f * sl.pulse));

                // ember base glow, a slow warm pulse while idle
                BaseGlow(sl, s, !still, now);
                if (still) { sl.acc = 0; continue; }

                float boost = ready ? ReadyBoost : 1f;
                sl.acc += sl.spec.idleRate * boost * realDt;
                int n = 0;
                while (sl.acc >= 1 && n < 2) { sl.acc -= 1; n++; Idle(sl, s); }
                if (sl.acc > 1) sl.acc = 1;

                if (sl.spec.style == RareStyle.Tide)
                {
                    sl.ripple -= realDt * boost;
                    if (sl.ripple <= 0)
                    {
                        sl.ripple = 2.5f;
                        Fx.Ring(FxLayer.BoardFx, new Vector2(HeroesFx.Card(s).x, HeroesFx.Card(s).y - HalfH + 14), Mid(sl), 24, 100, 0.9f, 1.6f, true, 0, 0.28f);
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

        void SetGlow(Slot sl, int s, float alpha)
        {
            if (alpha <= 0.002f) { if (sl.glow != null && sl.glow.gameObject.activeSelf) sl.glow.gameObject.SetActive(false); return; }
            if (sl.glow == null) sl.glow = MakeImage(sl, "rare_glow_" + s, FxLayer.BoardFx, 2f);
            if (!sl.glow.gameObject.activeSelf) sl.glow.gameObject.SetActive(true);
            var c = HeroesFx.Card(s);
            sl.glow.rectTransform.anchoredPosition = c; sl.glow.rectTransform.sizeDelta = new Vector2(400, 560);
            sl.glow.color = Fx.Hdr(Color.Lerp(Mid(sl), sl.spec.hot, 0.25f), alpha);
        }

        void BaseGlow(Slot sl, int s, bool on, float now)
        {
            bool want = on && sl.spec.style == RareStyle.Ember;
            if (!want) { if (sl.bas != null && sl.bas.gameObject.activeSelf) sl.bas.gameObject.SetActive(false); return; }
            if (sl.bas == null) sl.bas = MakeImage(sl, "rare_base_" + s, FxLayer.BoardFx, 2f);
            if (!sl.bas.gameObject.activeSelf) sl.bas.gameObject.SetActive(true);
            var c = HeroesFx.Card(s);
            sl.bas.rectTransform.anchoredPosition = new Vector2(c.x, c.y - HalfH + 10);
            sl.bas.rectTransform.sizeDelta = new Vector2(240, 110);
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 1.6f + s * 1.7f);
            sl.bas.color = Fx.Hdr(sl.spec.alt, 0.1f + 0.1f * pulse);
        }

        // ------------------------------------------------------------------ idle

        static Vector2 Rand(Vector2 c, float hw, float hh) => new Vector2(c.x + Fx.Rand(-hw, hw), c.y + Fx.Rand(-hh, hh));

        FxItem Mote(FxShape shape, Material mat, Vector2 pos, float size, float life, Action<FxItem, float> tick) =>
            S.Sprite(FxLayer.BoardFx, FxTex.Get(shape), pos, Vector2.one * size, new Color(1, 1, 1, 0), mat, life, tick);

        void Idle(Slot sl, int s)
        {
            var sp = sl.spec; var c = HeroesFx.Card(s); var mid = Mid(sl);
            switch (sp.style)
            {
                case RareStyle.Ember:
                    {   // an ember lifting off the lower edge
                        var p0 = new Vector2(c.x + Fx.Rand(-HalfW + 14, HalfW - 14), c.y - HalfH + 12);
                        float size = Fx.Rand(7, 13), rise = Fx.Rand(130, 210), life = Fx.Rand(1.1f, 1.7f), sway = Fx.Rand(8, 20), ph = Fx.Rand(0, 6.28f);
                        Mote(FxShape.Dot, FxMat.Add(2.5f), p0, size, life, (it, p) =>
                        {
                            it.rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(p * 6 + ph) * sway, rise * Ease.OutQuad(p));
                            it.rt.sizeDelta = Vector2.one * size * (1 - 0.6f * p);
                            it.img.color = Fx.Hdr(Color.Lerp(sp.hot, mid, Mathf.Clamp01(p * 2)), Ease.Bump(p, 0.12f));
                        });
                        break;
                    }
                case RareStyle.Tide:
                    {   // a small bubble rising with a wobble
                        var p0 = new Vector2(c.x + Fx.Rand(-HalfW + 20, HalfW - 20), c.y - HalfH + Fx.Rand(10, 60));
                        float size = Fx.Rand(10, 20), rise = Fx.Rand(110, 190), life = Fx.Rand(2f, 2.8f), wob = Fx.Rand(8, 16), ph = Fx.Rand(0, 6.28f);
                        Mote(FxShape.Ring, FxMat.Add(1.6f), p0, size, life, (it, p) =>
                        {
                            it.rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(p * 11 + ph) * wob, rise * p);
                            it.img.color = Fx.Hdr(Color.Lerp(mid, sp.hot, 0.5f), 0.7f * Ease.Bump(p, 0.15f));
                        });
                        break;
                    }
                case RareStyle.Grove:
                    {   // a leaf drifting down past the card
                        var p0 = new Vector2(c.x + Fx.Rand(-HalfW, HalfW), c.y + HalfH - 30);
                        float size = Fx.Rand(22, 32), fall = HalfH * 2 - 30, life = Fx.Rand(2.2f, 3f), sway = Fx.Rand(24, 42), ph = Fx.Rand(0, 6.28f), spin = Fx.Rand(-140, 140);
                        var col = Color.Lerp(mid, sp.hot, Fx.Rand(0, 0.5f));
                        Mote(FxShape.Leaf, FxMat.Alpha(1f), p0, size, life, (it, p) =>
                        {
                            it.rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(p * 7 + ph) * sway, -fall * p);
                            it.rt.localRotation = Quaternion.Euler(0, 0, spin * p * life + Mathf.Sin(p * 7 + ph) * 25);
                            it.img.color = Fx.Hdr(col, 0.85f * Ease.Bump(p, 0.1f));
                        });
                        break;
                    }
                case RareStyle.Sun:
                    {   // a glint twinkling on the card
                        var p0 = Rand(c, HalfW - 10, HalfH - 20);
                        float size = Fx.Rand(30, 54), life = Fx.Rand(0.35f, 0.55f), rot = Fx.Rand(0, 90);
                        Mote(FxShape.Star, FxMat.Add(3.5f), p0, size, life, (it, p) =>
                        {
                            float k = Ease.Bump(p, 0.35f);
                            it.rt.sizeDelta = Vector2.one * size * (0.3f + 0.7f * k);
                            it.rt.localRotation = Quaternion.Euler(0, 0, rot + p * 40);
                            it.img.color = Fx.Hdr(Color.Lerp(mid, sp.hot, 0.6f), k);
                        });
                        break;
                    }
                case RareStyle.Dusk:
                    {   // a violet mote drifting sideways
                        float dir = Fx.Rand(0, 1) < 0.5f ? -1 : 1;
                        var p0 = new Vector2(c.x - dir * (HalfW + 6), c.y + Fx.Rand(-HalfH + 30, HalfH - 30));
                        float size = Fx.Rand(10, 20), drift = Fx.Rand(130, 220), life = Fx.Rand(2.4f, 3.4f), bob = Fx.Rand(8, 18), ph = Fx.Rand(0, 6.28f);
                        Mote(FxShape.Glow, FxMat.Add(2.2f), p0, size * 2, life, (it, p) =>
                        {
                            it.rt.anchoredPosition = p0 + new Vector2(dir * drift * p, Mathf.Sin(p * 5 + ph) * bob);
                            it.img.color = Fx.Hdr(Color.Lerp(mid, sp.hot, 0.4f), 0.8f * Ease.Bump(p, 0.2f));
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
            var sl = slots[slot]; var g = fx.G;
            if (g != null && slot < g.team.Length) Resolve(sl, g.team[slot]);
            if (sl.spec == null) return;
            sl.pulse = 1;
            if (Reduced) return;
            for (int i = 0; i < 3; i++) Idle(sl, slot);
        }

        float Scale(int weight) => (weight <= 0 ? 0.6f : weight == 1 ? 1f : 1.5f) * (Reduced ? 0.5f : 1f);
        int N(int n, float k) => Mathf.Max(1, Mathf.RoundToInt(n * k));

        static FxBurst Drops(Color core, Color glow, int n)
        {
            var b = new FxBurst { count = n, lifeMin = 0.3f, lifeMax = 0.55f, speedMin = 350, speedMax = 800, sizeMin = 8, sizeMax = 16, gravity = 1900, radius = 14, shape = FxShape.Dot, intensity = 2.5f, angle = 90, arc = 140 };
            return b.Cols(core, glow);
        }

        /// <summary>The hero casts: a short flare on its card. Called at the cutscene start, before the band appears.</summary>
        public void Cast(int slot)
        {
            if (slot < 0 || slot >= 5 || S == null) return;
            var g = fx.G; if (g == null || slot >= g.team.Length) return;
            var sl = slots[slot]; Resolve(sl, g.team[slot]);
            if (sl.spec == null) return;
            var sp = sl.spec; var c = HeroesFx.Card(slot); var mid = Mid(sl);
            float k = Reduced ? 0.5f : 1f;
            const FxLayer L = FxLayer.Impact;
            switch (sp.style)
            {
                case RareStyle.Ember:
                    {
                        Fx.Glow(L, c, Color.Lerp(sp.hot, mid, 0.35f), 480 * k + 120, 0.36f, 3.6f);
                        var b = Fx.Embers(sp.hot, mid).Count(N(24, k));
                        b.angle = 90; b.arc = 80; b.speedMin = 260; b.speedMax = 640; b.lifeMin = 0.4f; b.lifeMax = 0.75f; b.gravity = 100; b.radius = 70; b.noise = 20; b.sizeMin = 8; b.sizeMax = 16;
                        Fx.Emit(L, new Vector2(c.x, c.y - 60), b);
                        break;
                    }
                case RareStyle.Tide:
                    {
                        var b = Drops(sp.hot, mid, N(22, k)); b.arc = 150; b.speedMin = 450; b.speedMax = 900;
                        Fx.Emit(L, new Vector2(c.x, c.y - 90), b);
                        Fx.Ring(L, new Vector2(c.x, c.y - 90), mid, 30, 210 * k + 40, 0.38f, 3f);
                        Fx.Glow(L, c, sp.alt, 300 * k + 100, 0.25f, 2.5f);
                        break;
                    }
                case RareStyle.Grove:
                    {
                        var b = Fx.Motes(sp.hot, mid).Count(N(14, k));
                        b.shape = FxShape.Leaf; b.additive = false; b.intensity = 1.2f; b.inward = 230; b.orbit = 320; b.lifeMin = 0.34f; b.lifeMax = 0.4f; b.sizeMin = 20; b.sizeMax = 32; b.shrink = false;
                        Fx.Emit(L, c, b);
                        Fx.Ring(L, c, Color.Lerp(mid, sp.alt, 0.35f), 40, 190 * k + 30, 0.38f, 2.2f);
                        break;
                    }
                case RareStyle.Sun:
                    {
                        // starburst: a four-point star, eight short rays and a gold ring
                        S.Sprite(L, FxTex.Get(FxShape.Star), c, Vector2.one * 60, new Color(1, 1, 1, 0), FxMat.Add(4f), 0.3f, (it, p) =>
                        {
                            float e = Ease.OutCubic(p);
                            it.rt.sizeDelta = Vector2.one * Mathf.Lerp(80, 520 * k + 100, e);
                            it.rt.localRotation = Quaternion.Euler(0, 0, 25 * e);
                            it.img.color = Fx.Hdr(Color.Lerp(sp.hot, mid, p), 1 - Ease.InQuad(p));
                        });
                        int rays = Reduced ? 6 : 10;
                        for (int i = 0; i < rays; i++)
                        {
                            float ang = i * 360f / rays + 9;
                            var it = S.Sprite(L, FxTex.Get(FxShape.Wedge), c, new Vector2(10, 14), new Color(1, 1, 1, 0), FxMat.Add(3f), 0.3f, null);
                            it.rt.pivot = new Vector2(0, 0.5f); it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                            float len = Fx.Rand(150, 240) * (0.5f + 0.5f * k);
                            it.tick = (x, p) =>
                            {
                                float e = Ease.OutCubic(p);
                                x.rt.anchoredPosition = c + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * Mathf.Lerp(30, 90, e);
                                x.rt.sizeDelta = new Vector2(len * e, 16 * (1 - p) + 4);
                                x.img.color = Fx.Hdr(Color.Lerp(sp.hot, mid, p), 1 - Ease.InQuad(p));
                            };
                        }
                        Fx.Ring(L, c, sp.alt, 40, 210 * k + 30, 0.36f, 3f);
                        break;
                    }
                case RareStyle.Dusk:
                    {
                        // eclipse: a dark disc growing with a violet rim glow around it
                        float r1 = 150 * k + 40;
                        S.Sprite(L, FxTex.Get(FxShape.Dot), c, Vector2.one * 40, new Color(1, 1, 1, 0), FxMat.Alpha(1f), 0.38f, (it, p) =>
                        {
                            float r = Mathf.Lerp(20, r1, Ease.OutCubic(p));
                            it.rt.sizeDelta = Vector2.one * r * 2;
                            it.img.color = Fx.Hdr(sp.alt, 0.9f * (1 - Ease.InQuad(p)));
                        });
                        Fx.Ring(L, c, sp.hot, 24, r1 + 14, 0.38f, 3.4f);
                        Fx.Glow(L, c, mid, r1 * 2.6f, 0.3f, 3f);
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
            var sp = sl.spec; var at = HeroesFx.CardTop(slot) + new Vector2(0, -20); var mid = Mid(sl);
            float k = Scale(weight);
            const FxLayer L = FxLayer.Impact;
            switch (sp.style)
            {
                case RareStyle.Ember:
                    {
                        for (int side = 0; side < 2; side++)
                        {
                            var b = Fx.Sparks(sp.hot, mid).Count(N(6, k));
                            b.angle = side == 0 ? 10 : 170; b.arc = 40; b.speedMin = 350; b.speedMax = 900; b.lifeMin = 0.2f; b.lifeMax = 0.4f; b.gravity = 1400;
                            Fx.Emit(L, at, b);
                        }
                        var e = Fx.Embers(sp.hot, mid).Count(N(6, k)); e.lifeMin = 0.35f; e.lifeMax = 0.6f; e.speedMin = 80; e.speedMax = 240; e.sizeMin = 8; e.sizeMax = 14;
                        Fx.Emit(L, at, e);
                        break;
                    }
                case RareStyle.Tide:
                    {
                        var b = Drops(sp.hot, mid, N(12, k)); b.angle = 90; b.arc = 220; b.speedMin = 250; b.speedMax = 600;
                        Fx.Emit(L, at, b);
                        Fx.Ring(L, at, mid, 16, 100 * Mathf.Sqrt(k) + 20, 0.34f, 2.6f, true, 0, 0.6f);
                        break;
                    }
                case RareStyle.Grove:
                    {
                        var chips = Fx.Shards(sp.alt, sp.alt).Count(N(7, k));
                        chips.core = sp.alt; chips.glow = Color.Lerp(sp.alt, mid, 0.6f); chips.end = new Color(chips.glow.r, chips.glow.g, chips.glow.b, 0);
                        chips.sizeMin = 9; chips.sizeMax = 20; chips.speedMin = 250; chips.speedMax = 640; chips.lifeMin = 0.3f; chips.lifeMax = 0.55f; chips.angle = 90; chips.arc = 220; chips.gravity = 1800;
                        Fx.Emit(L, at, chips);
                        var leaves = Fx.Shards(mid, sp.hot).Count(N(4, k));
                        leaves.shape = FxShape.Leaf; leaves.sizeMin = 16; leaves.sizeMax = 26; leaves.speedMin = 150; leaves.speedMax = 420; leaves.lifeMin = 0.4f; leaves.lifeMax = 0.6f; leaves.gravity = 500; leaves.arc = 250; leaves.angle = 90; leaves.spin = 360;
                        Fx.Emit(L, at, leaves);
                        break;
                    }
                case RareStyle.Sun:
                    {
                        var b = Fx.Sparks(sp.hot, mid).Count(N(12, k));
                        b.angle = 90; b.arc = 300; b.speedMin = 350; b.speedMax = 950; b.lifeMin = 0.2f; b.lifeMax = 0.4f; b.gravity = 700;
                        Fx.Emit(L, at, b);
                        Fx.Glow(L, at, Color.Lerp(Color.white, sp.alt, 0.35f), 300 * Mathf.Sqrt(k) + 60, 0.14f, 4f);
                        break;
                    }
                case RareStyle.Dusk:
                    {
                        var b = Fx.Smoke(new Color(sp.alt.r + 0.12f, sp.alt.g + 0.04f, sp.alt.b + 0.22f, 0.85f)).Count(N(4, k));
                        b.lifeMin = 0.35f; b.lifeMax = 0.6f; b.sizeMin = 60; b.sizeMax = 110; b.speedMin = 120; b.speedMax = 300; b.gravity = -40; b.sizeGrow = 1.4f; b.angle = 90; b.arc = 220; b.radius = 20;
                        Fx.Emit(L, at, b);
                        Fx.Glow(L, at, mid, 220 * Mathf.Sqrt(k) + 40, 0.2f, 2.5f);
                        break;
                    }
            }
        }
    }
}
