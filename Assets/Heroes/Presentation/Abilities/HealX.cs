using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// healx (Mirel Tidecall, Undertow). Storyboard section 6, FAST column, part 9 payoff.
    /// Wind-up: every Tide gem on the board lifts a glassy teardrop that bobs and swells under a deep-sea vignette.
    /// Release (0.62): each droplet streams in an arc, with a tail of smaller drops, to a hero card, and all land together
    /// at 0.88; a water crescent leaves the caster's card at 0.66 and reaches the boss on the hit.
    /// Impact (0.9): a light Tide hit (IF 1, S2, H1): the crescent cuts across the boss with spray and falling drops.
    /// Result: a wave rolls across the card row left to right (the bottom of the hero's -fx plate over a code-drawn wave
    /// body, or the code wave alone for a hero with no plate); each card it reaches fills with blue water, throws spray
    /// and bubbles, and shows its heal number then (the shown bar is held until the wave gets there).
    /// With no Tide gems there are no droplets and no wave, only the crescent hit and a thin ring on each card.
    /// Everything before the hit runs on the cutscene timeline, so it fits the fast and the full cutscene alike.
    /// </summary>
    public sealed class HealX : AbilityFx
    {
        public override string Kind => "healx";
        readonly List<int> cells = new List<int>();
        readonly List<int> landSlots = new List<int>();
        readonly float[] washAt = new float[5];
        int n;
        float cutAngle;   // the crescent's angle as it reaches the boss, so the cut across the boss lines up with it

        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float u) { float v = 1 - u; return v * v * a + 2 * v * u * b + u * u * c; }
        static Vector2 BezD(Vector2 a, Vector2 b, Vector2 c, float u) => 2 * (1 - u) * (b - a) + 2 * u * (c - b);
        static float Angle(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        /// <summary>Accelerating travel along a path: slow off the mark, fast into the target.</summary>
        static float Travel(float w) => Ease.InQuad(w) * 0.5f + w * 0.5f;

        static float FrontX(HealXTuning k, float t) => Mathf.LerpUnclamped(k.waveFromX, k.waveToX, Ease.Win(t, k.waveAt, k.waveEnd));
        static float FrontTime(HealXTuning k, float x) => k.waveAt + (k.waveEnd - k.waveAt) * Mathf.Clamp01((x - k.waveFromX) / Mathf.Max(1f, k.waveToX - k.waveFromX));

        public override void Begin(CineShot s)
        {
            var k = Tuning<HealXTuning>.I;
            var g = s.G;
            for (int j = 0; j < g.gems.Length && j < 25; j++) if (g.gems[j] == s.c) cells.Add(j);
            n = cells.Count;
            for (int i = 0; i < washAt.Length; i++) washAt[i] = FrontTime(k, HeroesFx.Card(i).x);

            var targets = new List<int>();
            for (int i = 0; i < g.team.Length; i++) if (KindsBKit.Standing(g, i)) targets.Add(i);
            if (targets.Count == 0) targets.Add(s.slot);

            for (int i = 0; i < cells.Count; i++)
            {
                int tgt = targets[i % targets.Count];
                if (!landSlots.Contains(tgt)) landSlots.Add(tgt);
                BuildDroplet(s, k, i, cells[i], HeroesFx.CardTop(tgt) + new Vector2(Fx.Rand(-55, 55), Fx.Rand(-80, -30)));
            }
            BuildCrescent(s, k);
            if (n > 0) BuildWave(s, k);
        }

        /// <summary>One droplet: a halo, the teardrop head and a tail of smaller drops that only show in flight.</summary>
        void BuildDroplet(CineShot s, HealXTuning k, int i, int cell, Vector2 land)
        {
            var home = HeroesFx.Cell(cell);
            float ph = i * 0.73f, lag0 = 0.02f * (cell % 5);
            var p0 = home + new Vector2(0, k.liftHeight);
            float side = home.x < 540 ? -1 : home.x > 540 ? 1 : (i % 2 == 0 ? -1 : 1);
            var p1 = (p0 + land) * 0.5f + new Vector2(side * k.arcBow, k.arcLift);
            float start = k.releaseAt + 0.01f * (i % 5);
            float liftAt = k.liftAt + lag0, liftDone = k.liftDone, lift = k.liftHeight, d0 = k.dropStart, dg = k.dropGrow, sw = k.dropSwell;
            float release = k.releaseAt, landAt = k.landAt, streamSize = k.streamSize, haloScale = k.haloScale, haloAlpha = k.haloAlpha;
            float full = (d0 + dg) * (1 + sw);

            // where a droplet is at timeline t: position, size, rotation (tip trails the motion) and alpha
            bool State(float t, out Vector2 pos, out float size, out float rot, out float a)
            {
                if (t < release)
                {
                    float up = Ease.OutCubic(Ease.Win(t, liftAt, liftDone));
                    float bob = Mathf.Sin(t * 9f + ph) * 8f * up;
                    pos = home + new Vector2(0, lift * up + bob);
                    size = (d0 + dg * up) * (1 + sw * Ease.Win(t, 0.4f, release));
                    rot = 180; a = up;
                    return up > 0.001f;
                }
                float u = Travel(Ease.Win(t, start, landAt));
                pos = Bez(p0, p1, land, u);
                var vel = BezD(p0, p1, land, u);
                size = Mathf.Lerp(full, streamSize, Mathf.Clamp01(u * 3));
                rot = vel.sqrMagnitude > 1 ? Angle(-vel) - 90 : 180;
                a = 1;
                return t < landAt;
            }

            // all alpha blended, so a droplet keeps its colour over the bright cut-in band as well as the dark board:
            // a deep blue halo, the trail, then the drop's blue body with a pale rim on top
            Color bodyC = k.dropBody, rimC = k.dropRim, haloC = k.dropHalo; float rimA = k.rimAlpha;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), home, Vector2.one, Fx.Hdr(haloC, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var size, out _, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size * haloScale;
                it.img.color = Fx.Hdr(haloC, on ? haloAlpha * a : 0);
            }, 0, true));

            for (int q = k.trail; q >= 1; q--)
            {
                float lag = q * k.trailLag, scale = Mathf.Pow(k.trailShrink, q), fade = Mathf.Clamp01(k.trailAlpha - (q - 1) * k.trailFadeStep);
                s.Own(s.S.Sprite(FxLayer.Impact, HealXSig.DropBody, home, Vector2.one, Fx.Hdr(bodyC, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    float t = s.t - lag;
                    if (s.t < release || t < start || !State(t, out var pos, out var size, out var rot, out _)) { it.img.color = Fx.Hdr(bodyC, 0); return; }
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size * scale; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                    it.img.color = Fx.Hdr(bodyC, fade);
                }, 0, true));
            }

            s.Own(s.S.Sprite(FxLayer.Impact, HealXSig.DropBody, home, Vector2.one, Fx.Hdr(bodyC, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var size, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(bodyC, on ? a : 0);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, HealXSig.DropRim, home, Vector2.one, Fx.Hdr(rimC, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var size, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(rimC, on ? rimA * a * (0.85f + 0.15f * Mathf.Sin(s.t * 14f + ph)) : 0);
            }, 0, true));
        }

        /// <summary>The water crescent: leaves the caster's card at crescentAt and reaches the boss on the hit, with fading copies behind.</summary>
        void BuildCrescent(CineShot s, HealXTuning k)
        {
            var c0 = s.CardTop + new Vector2(0, 30);
            var c2 = s.Boss + new Vector2(0, -40);
            float side = s.slot <= 2 ? -1 : 1;
            var c1 = (c0 + c2) * 0.5f + new Vector2(side * k.crescentBow, 0);
            cutAngle = Angle(BezD(c0, c1, c2, 1)) - 90;
            float from = k.crescentAt, hit = 0.9f;
            Vector2 sFrom = k.crescentFrom, sTo = k.crescentTo;

            bool State(float t, out Vector2 pos, out Vector2 size, out float rot, out float a)
            {
                float w = Ease.Win(t, from, hit), u = Travel(w);
                pos = Bez(c0, c1, c2, u);
                size = Vector2.Lerp(sFrom, sTo, u);
                rot = Angle(BezD(c0, c1, c2, u)) - 90;   // the crescent's bulge (texture top) leads
                a = Ease.Win(t, from, from + 0.03f);
                return t >= from && t < hit;
            }

            // fading copies behind (blue body only), then the head: a solid blue body with foam only on its inner edge
            Color bodyC = k.crescentBody, foamC = k.crescentFoam; float bodyA = k.crescentBodyAlpha, foamB = k.crescentFoamBright;
            for (int e = k.crescentEchoes; e >= 1; e--)
            {
                float lag = e * 0.025f, fade = 0.5f / e, shrink = 1 - 0.08f * e;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), c0, Vector2.one, Fx.Hdr(bodyC, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    if (s.t < from || s.t >= hit || !State(s.t - lag, out var pos, out var size, out var rot, out var a)) { it.img.color = Fx.Hdr(bodyC, 0); return; }
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = size * shrink; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                    it.img.color = Fx.Hdr(bodyC, bodyA * fade * a);
                }, 0, true));
            }
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), c0, Vector2.one, Fx.Hdr(bodyC, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var size, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = size; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(bodyC, on ? bodyA * a : 0);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, HealXSig.CrescentFoam, c0, Vector2.one, Fx.Hdr(foamC, 0), FxMat.Add(foamB), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var size, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = size; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(foamC, on ? a : 0);
            }, 0, true));
        }

        /// <summary>The wave across the card row: code body, the painted wave from the -fx plate when there is one, foam and a lit front.</summary>
        void BuildWave(CineShot s, HealXTuning k)
        {
            float W = k.waveSize.x, H = k.waveSize.y;
            var grp = s.Own(s.S.Group(FxLayer.Impact, new Vector2(k.waveFromX, k.waveY), 9f, null, 0, true));
            var plate = s.art != null ? HealXSig.PlateWave(s.art.fx, k.plateCrop, k.featherTop, k.featherLead, k.featherTrail, k.featherBottom) : null;
            // with no painted wave the code wave is drawn taller (bottom kept), so its crest peaks where the painted one would
            float bh = plate != null ? H : Mathf.Max(H, k.noPlateHeight), by = (bh - H) / 2;
            Color bodyC = plate != null ? k.sea : k.noPlateBody;
            var body = KindsBKit.Child(grp.rt, null, new Vector2(-W / 2, by), new Vector2(W, bh), Fx.Hdr(bodyC, 0), FxMat.Alpha(1.2f));
            body.sprite = HealXSig.WaveBody;
            UnityEngine.UI.Image paint = null, crest = null;
            if (plate != null)
            {
                float pw = W * 1.05f, phgt = pw * plate.rect.height / Mathf.Max(1f, plate.rect.width);
                paint = KindsBKit.Child(grp.rt, null, new Vector2(-pw / 2 + 30, -H / 2 + phgt / 2), new Vector2(pw, phgt), new Color(1, 1, 1, 0), FxMat.Alpha());
                paint.sprite = plate;
            }
            else
            {
                crest = KindsBKit.Child(grp.rt, null, new Vector2(-W / 2, by), new Vector2(W, bh), Fx.Hdr(k.foam, 0), FxMat.Add(k.crestBright));
                crest.sprite = HealXSig.WaveFoam;
            }
            var front = KindsBKit.Child(grp.rt, FxShape.Glow, new Vector2(-60, H * 0.22f), new Vector2(300, 460), Fx.Hdr(k.foam, 0), FxMat.Add(2f));

            float at = k.waveAt, end = k.waveEnd, fadeLen = k.waveFade, y0 = k.waveY;
            float bodyA = plate != null ? k.bodyUnderPlate : k.bodyAlpha, plateA = k.plateAlpha, crestA = k.crestAlpha;
            Color foam = k.foam;
            grp.tick = (it, p) =>
            {
                float t = s.t;
                float a = t < at ? 0 : Ease.Win(t, at, at + 0.03f) * (1 - Ease.InQuad(Ease.Win(t, end - fadeLen, end)));
                it.rt.anchoredPosition = new Vector2(FrontX(k, t), y0 + Mathf.Sin(t * 20f) * 6f);
                body.color = Fx.Hdr(bodyC, bodyA * a);
                if (paint != null) paint.color = new Color(1, 1, 1, plateA * a);
                if (crest != null) crest.color = Fx.Hdr(foam, crestA * a);
                front.color = Fx.Hdr(foam, 0.55f * a);
            };
        }

        public override void Tick(CineShot s)
        {
            var k = Tuning<HealXTuning>.I;
            if (s.t >= k.liftAt && s.t < k.releaseAt) s.S.vignetteColor = Color.Lerp(Color.black, k.sea * 0.45f, s.Win(k.liftAt, k.liftDone));
            if (s.At(k.liftAt + 0.02f, "lift"))
            {
                // each gem gives a small splash as its droplet lifts
                foreach (int j in cells)
                {
                    var at = HeroesFx.Cell(j);
                    s.Own(Fx.Ring(FxLayer.Impact, at, k.foam, 20, 90, 0.35f, 2f, true));
                    var sp = Fx.Glints(k.foam, k.sea); sp.count = 3; sp.sizeMin = 18; sp.sizeMax = 30;
                    s.Own(Fx.Emit(FxLayer.Impact, at, sp));
                }
            }
            if (s.At(0.3f, "hum") && n > 0)
            {
                // the caster's card answers the board: a soft tide glow on it
                s.Own(Fx.Glow(FxLayer.Impact, s.Card, k.sea, 260, 0.6f, 1.8f, 0, 0.5f));
                s.fx.CardGlow(s.slot, 0.6f);
            }
            if (s.At(k.landAt, "land"))
            {
                // the droplets land on the card tops together: one splash per card they reach
                foreach (int slot in landSlots)
                {
                    var top = HeroesFx.CardTop(slot) + new Vector2(0, -55);
                    Fx.Ring(FxLayer.Impact, top, k.landRing, 20, 130, 0.3f, 1f, true);   // soft blue, not a white circle on the card
                    var sp = Fx.Sparks(k.foam, k.sea); sp.count = 10; sp.shape = FxShape.Dot; sp.angle = 90; sp.arc = 120; sp.speedMin = 250; sp.speedMax = 600; sp.gravity = 2000; sp.sizeMin = 8; sp.sizeMax = 14; sp.lifeMax = 0.5f;
                    Fx.Emit(FxLayer.Impact, top, sp);
                }
            }
            if (n > 0)
            {
                var g = s.G;
                float kk = Mathf.Clamp01(n / 10f);
                for (int i = 0; i < g.team.Length && i < washAt.Length; i++)
                    if (s.At(washAt[i], "wash" + i)) Wash(s, k, i, KindsBKit.Standing(g, i), kk);
            }
        }

        /// <summary>The wave reaches card i: spray off the crest, and on a standing card a blue fill, bubbles and plus glyphs.</summary>
        static void Wash(CineShot s, HealXTuning k, int i, bool standing, float kk)
        {
            var c = HeroesFx.Card(i);
            var spray = Fx.Sparks(k.foam, k.sea); spray.count = k.spray + Mathf.RoundToInt(8 * kk); spray.shape = FxShape.Dot; spray.angle = 70; spray.arc = 60;
            spray.speedMin = 400; spray.speedMax = 900; spray.gravity = 2200; spray.sizeMin = 8; spray.sizeMax = 16; spray.lifeMin = 0.4f; spray.lifeMax = 0.7f;
            Fx.Emit(FxLayer.Impact, new Vector2(c.x, k.waveY + k.waveSize.y * 0.36f), spray);
            if (!standing) return;

            Fill(k, i);
            var bub = new FxBurst
            {
                count = k.bubbles + Mathf.RoundToInt(k.bubblesPerTen * kk), lifeMin = 0.6f, lifeMax = 1.0f, speedMin = 60, speedMax = 200, sizeMin = 14, sizeMax = 32,
                radius = 70, angle = 90, arc = 40, gravity = -500, noise = 30, shape = FxShape.Ring, intensity = 2.5f, shrink = false, sizeGrow = 1.15f,
            }.Cols(k.foam, k.sea);
            Fx.Emit(FxLayer.Impact, c + new Vector2(0, -150), bub);
            var fine = new FxBurst
            {
                count = 12, lifeMin = 0.5f, lifeMax = 0.9f, speedMin = 80, speedMax = 240, sizeMin = 5, sizeMax = 11,
                radius = 80, angle = 90, arc = 30, gravity = -420, noise = 20, shape = FxShape.Dot, intensity = 2.5f,
            }.Cols(k.foam, k.sea);
            Fx.Emit(FxLayer.Impact, c + new Vector2(0, -120), fine);
            // a few small plus glyphs beside the heal number (left, right, left...), clear of the name at the top
            int plus = Mathf.Clamp(k.plusCount, 1, Mathf.Max(1, k.plusMax));
            for (int q = 0; q < plus; q++)
                KindsBKit.Plus(c + new Vector2((q % 2 == 0 ? -1 : 1) * k.plusSide, k.plusY + Fx.Rand(-10, 10)), k.mend, k.plusSize, 0.5f, k.plusRise, 0.05f + q * 0.07f, k.plusBright, true);
            NumberBacking(k, i);
            s.fx.CardGlow(i, 0.5f);
        }

        /// <summary>Blue water rising up a card with a bright, wobbling waterline, then draining away. Real time, outlives the shot.</summary>
        static void Fill(HealXTuning k, int i)
        {
            var S = FxStage.I; if (S == null) return;
            var sz = KindsBKit.CardSize;
            var g = S.Group(FxLayer.Impact, HeroesFx.Card(i), k.fillLife, null, 0, true);
            var water = KindsBKit.Child(g.rt, null, new Vector2(0, -sz.y / 2), new Vector2(sz.x, 0), Fx.Hdr(k.sea, 0), FxMat.Alpha(1.2f));
            water.rectTransform.pivot = new Vector2(0.5f, 0);
            var sheen = KindsBKit.Child(g.rt, FxShape.Glow, Vector2.zero, new Vector2(sz.x * 1.5f, k.sheenHeight), Fx.Hdr(k.waterline, 0), FxMat.Add(1f));
            var line = KindsBKit.Child(g.rt, null, Vector2.zero, new Vector2(sz.x, k.waterlineThick), Fx.Hdr(k.waterline, 0), FxMat.Alpha());
            Color sea = k.sea, lineC = k.waterline; float level = k.fillLevel, aMax = k.fillAlpha, lineA = k.waterlineAlpha, sheenA = k.sheenAlpha;
            g.tick = (it, p) =>
            {
                float rise = Ease.OutCubic(Ease.Win(p, 0, 0.25f));
                float fade = 1 - Ease.InQuad(Ease.Win(p, 0.55f, 1));
                float h = sz.y * level * rise;
                water.rectTransform.sizeDelta = new Vector2(sz.x, h);
                water.color = Fx.Hdr(sea, aMax * fade);
                float y = -sz.y / 2 + h + Mathf.Sin(it.age * 18f) * 4f;
                line.rectTransform.anchoredPosition = new Vector2(0, y);
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(it.age * 11f) * 2.5f);
                line.color = Fx.Hdr(lineC, rise > 0.02f ? lineA * fade : 0);
                sheen.rectTransform.anchoredPosition = new Vector2(0, y);
                sheen.color = Fx.Hdr(lineC, sheenA * fade * rise);
            };
        }

        /// <summary>
        /// A soft dark disc under card i's heal number while it shows (the number is on the Numbers layer above this one),
        /// so the green reads on the blue water. Follows the number's own hold, rise and fade from DamageNumbersTuning.
        /// The number pops when the shown bar's hold ends, about 0.03 s after the wave reaches the card. Real time.
        /// </summary>
        static void NumberBacking(HealXTuning k, int i)
        {
            var S = FxStage.I; if (S == null) return;
            var dn = Tuning<DamageNumbersTuning>.I; var h = dn.heal;
            var at = HeroesFx.Card(i) + h.offset;
            float life = h.life, rise = h.rise, hold = Mathf.Max(dn.minHold, life - dn.fadeTime);
            Color col = k.numberBacking; float aMax = k.numberBackingAlpha;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, k.numberBackingSize, Fx.Hdr(col, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float out01 = Mathf.Clamp01((it.age - hold) / Mathf.Max(0.01f, life - hold));
                it.rt.anchoredPosition = at + new Vector2(0, rise * Ease.OutQuad(out01));
                it.img.color = Fx.Hdr(col, aMax * (1 - out01));
            }, 0.03f, true);
        }

        /// <summary>A crescent of water cutting across a point: sweeps wider along its bulge and fades. Real time.</summary>
        static void Cut(HealXTuning k, Vector2 at, float rot, Vector2 size, float life, float delay)
        {
            var S = FxStage.I; if (S == null) return;
            var dir = (Vector2)(Quaternion.Euler(0, 0, rot) * Vector2.up);
            Color bodyC = k.crescentBody, foamC = k.crescentFoam; float bodyA = k.crescentBodyAlpha, foamB = k.crescentFoamBright;
            // a solid blue body with foam only on its inner edge, both on the same transform
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at, size, Fx.Hdr(bodyC, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float grow = Ease.OutCubic(Ease.Win(p, 0, 0.4f));
                it.rt.anchoredPosition = at + dir * 90 * grow;
                it.rt.sizeDelta = new Vector2(size.x * (0.55f + 0.6f * grow), size.y);
                it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(bodyC, bodyA * Ease.Bump(p, 0.12f));
            }, delay, true);
            S.Sprite(FxLayer.Impact, HealXSig.CrescentFoam, at, size, Fx.Hdr(foamC, 0), FxMat.Add(foamB), life, (it, p) =>
            {
                float grow = Ease.OutCubic(Ease.Win(p, 0, 0.4f));
                it.rt.anchoredPosition = at + dir * 90 * grow;
                it.rt.sizeDelta = new Vector2(size.x * (0.55f + 0.6f * grow), size.y);
                it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(foamC, Ease.Bump(p, 0.12f));
            }, delay, true);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var k = Tuning<HealXTuning>.I;
            int count = sp != null ? sp.Int("n") : n;
            if (count <= 0) count = n;

            // a light Tide hit on the boss: one beat of fill frame, then the crescent cuts across it
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, k.foam, s.BossTargets, 1, false, 0.6f, kit: true);
            s.S.Shake(2, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f);
            // two cuts, tilted like the crescent that arrived but flatter, the second a beat later and lower
            Cut(k, at, cutAngle * 0.6f - 8, k.slashSize, k.slashLife, 0);
            Cut(k, at + new Vector2(0, -70), cutAngle * 0.6f + 14, k.slashSize * 0.72f, k.slashLife * 0.9f, 0.06f);
            Fx.Glow(FxLayer.Impact, at, k.sea, 780, 0.45f, 1.6f, 0, 0.2f);    // the boss is drenched blue for a moment
            Fx.Glow(FxLayer.Impact, at, k.foam, 420, 0.22f, 3f);
            Fx.Ring(FxLayer.Impact, at, k.sea, 40, 360, 0.35f, 2.5f);
            var spray = Fx.Sparks(k.foam, k.sea); spray.count = 18; spray.gravity = 1400; spray.shape = FxShape.Dot; spray.stretch = true; spray.speedMax = 1000;
            Fx.Emit(FxLayer.Impact, at, spray);
            var drops = new FxBurst { count = k.bossDrops, lifeMin = 0.5f, lifeMax = 0.9f, speedMin = 150, speedMax = 450, sizeMin = 10, sizeMax = 20, radius = 160, angle = 90, arc = 140, gravity = 1800, shape = FxShape.Dot, stretch = true, stretchScale = 0.05f, intensity = 2.2f }.Cols(k.foam, k.sea);
            Fx.Emit(FxLayer.Impact, at + new Vector2(0, -40), drops);

            var g = s.G;
            if (n > 0 && count > 0)
            {
                // the heal shows on each card as the wave reaches it: hold the shown bar (and its + number) until then
                for (int i = 0; i < g.team.Length && i < washAt.Length; i++)
                    if (KindsBKit.Standing(g, i)) s.fx.HoldHero(i, s.Real(0.9f, Mathf.Max(0.9f, washAt[i])) + 0.03f);
                return;
            }
            // no Tide gems: nothing to carry, so only a thin ripple on each card shows the cast
            for (int i = 0; i < g.team.Length; i++)
                if (KindsBKit.Standing(g, i)) Fx.Ring(FxLayer.Impact, HeroesFx.Card(i) + new Vector2(0, 60), k.foam, 30, 150, 0.4f, 2.5f, true, 0.03f * Mathf.Abs(i - s.slot));
        }

        public override float ResultShotDelay => 0.1f;
    }
}
