using System;
using System.Linq;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The pieces of Wren's Eclipse payoff (Ban.cs): moths that fly on the cutscene timeline, the veil laid on each banned
    /// gem, the painted -fx plate masked to the boss panel, and the guess of the banned colour before the rules pick it.
    /// The moth art and the thin-lined rings are drawn once in code here (no asset).
    /// Everything is driven from the shot's timeline (<see cref="CineShot.SinceImpact"/>), so it stretches with full mode
    /// and keeps moving through hit-stop, and every item fades over <see cref="BanTuning.heldFade"/> before the shot is cut.
    /// </summary>
    internal static class BanSig
    {
        /// <summary>Fades a held item over the last frames of the shot instead of popping off when it is cut at t 1.35.</summary>
        public static FxItem Held(CineShot s, BanTuning k, FxItem it)
        {
            if (it == null) return null;
            var inner = it.tick; var w = k.heldFade;
            it.tick = (x, p) =>
            {
                inner?.Invoke(x, p);
                float f = 1 - s.Win(w.x, w.y);
                if (f < 1 && x.img != null) { var c = x.img.color; c.a *= f; x.img.color = c; }
            };
            return it;
        }

        /// <summary>
        /// The colour the rules will ban, worked out the same way Rules does it (a fallen hero's colour, else the lowest
        /// rarity living hero's, ties by attack), so the board can be marked before the hit. -1 when there is no pick.
        /// </summary>
        public static int Predict(Game g, Hero caster)
        {
            if (g == null || g.team == null || caster == null) return -1;
            var dead = g.team.Where(x => x.Hp <= 0 && x.C != caster.C).ToList();
            var pick = dead.Count > 0 ? dead[0] : Rules.Living(g).Where(x => x.C != caster.C).OrderBy(x => x.Atk).OrderBy(x => x.R).ThenBy(x => x.Atk).FirstOrDefault();
            return pick != null ? pick.C : -1;
        }

        static Vector2 Bez(Vector2 a, Vector2 c, Vector2 b, float u) { float v = 1 - u; return v * v * a + 2 * v * u * c + u * u * b; }
        static Vector2 BezD(Vector2 a, Vector2 c, Vector2 b, float u) => 2 * (1 - u) * (c - a) + 2 * u * (b - c);

        static void Place(FxItem it, Vector2 a, Vector2 c, Vector2 b, float u)
        {
            it.rt.anchoredPosition = Bez(a, c, b, u);
            var d = BezD(a, c, b, Mathf.Clamp(u, 0.02f, 0.98f));
            // the moth shape points up (+y), so turn it a quarter less than the flight direction
            if (d.sqrMagnitude > 1) it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90);
        }

        static Sprite mothSprite; static Vector4 mothKey;
        static Sprite plateMoth; static Sprite plateMothSrc; static Rect plateMothCut;

        /// <summary>
        /// The moth every flight uses: the butterfly cut from the hero's painted -fx plate (<see cref="BanTuning.mothCut"/>)
        /// tinted <see cref="BanTuning.mothTint"/>, or the code-drawn moth in its own colours (tint white) when the hero has
        /// no plate. The cut is a sprite over the plate's own texture, so nothing is read back from it.
        /// </summary>
        public static Sprite MothArt(CineShot s, BanTuning k, out Color tint)
        {
            var plate = s != null && s.art != null ? s.art.fx : null;
            var cut = k.mothCut;
            if (plate != null && plate.texture != null && cut.width > 0 && cut.height > 0)
            {
                if (plateMoth == null || plateMothSrc != plate || plateMothCut != cut)
                {
                    var tex = plate.texture;
                    var outer = UnityEngine.Sprites.DataUtility.GetOuterUV(plate);
                    float u0 = Mathf.Lerp(outer.x, outer.z, cut.xMin), u1 = Mathf.Lerp(outer.x, outer.z, cut.xMax);
                    float v0 = Mathf.Lerp(outer.y, outer.w, cut.yMin), v1 = Mathf.Lerp(outer.y, outer.w, cut.yMax);
                    float x0 = Mathf.Clamp(u0 * tex.width, 0, tex.width - 1), x1 = Mathf.Clamp(u1 * tex.width, x0 + 1, tex.width);
                    float y0 = Mathf.Clamp(v0 * tex.height, 0, tex.height - 1), y1 = Mathf.Clamp(v1 * tex.height, y0 + 1, tex.height);
                    plateMoth = Sprite.Create(tex, new Rect(x0, y0, x1 - x0, y1 - y0), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                    plateMoth.name = "ban_plate_moth"; plateMothSrc = plate; plateMothCut = cut;
                }
                tint = k.mothTint;
                return plateMoth;
            }
            tint = Color.white;
            return MothSprite(k);
        }

        /// <summary>
        /// The moth drawn once in code (no asset), for a hero with no painted plate. Points up (+y). Pointed teardrop upper
        /// wings (length 1.7 times their width, raised 35 degrees), lower wings <c>1 / upperWing</c> as long and swept down,
        /// both shading from <see cref="BanTuning.wingInner"/> by the body to <see cref="BanTuning.wingOuter"/> at the tips
        /// with a <see cref="BanTuning.wingRim"/> rim, a dark body and head, and two clubbed antennae. The texture is
        /// 132 x 100, the shape of <see cref="BanTuning.mothSize"/> (110 x 84 shows 0.83 canvas px a texel), so the rim is
        /// 3.6 texels (3 px), the antennae 24 texels long (20 px) and 2.4 wide (2 px). Built again only when the tuning
        /// colours change.
        /// </summary>
        public static Sprite MothSprite(BanTuning k)
        {
            var key = new Vector4(k.wingInner.r + k.wingInner.g * 3 + k.wingInner.b * 7, k.wingOuter.r + k.wingOuter.g * 3 + k.wingOuter.b * 7,
                k.mothBody.r + k.mothBody.g * 3 + k.mothBody.b * 7 + k.wingRim.r * 11 + k.wingRim.g * 13 + k.wingRim.b * 17, k.upperWing);
            if (mothSprite != null && key == mothKey) return mothSprite;
            const int W = 132, H = 100;
            const float rim = 3.6f, antLen = 24f, antHalf = 1.2f;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "ban_moth", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[W * H];
            // in texels from the sprite centre: upper wing root, length and angle; the lower wing hangs below it
            float upL = 68f, upA = 35 * Mathf.Deg2Rad;
            float loL = upL / Mathf.Max(1f, k.upperWing), loA = -40 * Mathf.Deg2Rad;
            var upRoot = new Vector2(3, 4); var loRoot = new Vector2(3, -3);
            // antennae: from the head, 12 degrees out from straight up, so they stand clear of the upper wings
            float antA = 12 * Mathf.Deg2Rad;
            var antFrom = new Vector2(1.5f, 21f); var antTo = antFrom + new Vector2(Mathf.Sin(antA), Mathf.Cos(antA)) * antLen;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float px0 = x + 0.5f - W * 0.5f, py = y + 0.5f - H * 0.5f, ax = Mathf.Abs(px0);
                    var p = new Vector2(ax, py);
                    float du = Tear(p, upRoot, upA, upL, out float su), dl = Tear(p, loRoot, loA, loL, out float sl);
                    // the upper wing lies over the lower one, so its rim runs across the lower wing and parts them
                    bool onUp = du < 0.5f;
                    float d = onUp ? du : dl, sAlong = onUp ? su : sl;
                    float wa = Mathf.Clamp01(0.5f - Mathf.Min(du, dl));
                    var col = Color.Lerp(k.wingInner, k.wingOuter, Mathf.Clamp01(sAlong));
                    col = Color.Lerp(col, k.wingRim, Mathf.Clamp01(d + rim + 0.5f));
                    // body: a slim ellipse and a round head, then the antennae with a small club at each tip
                    float bd = Mathf.Sqrt(px0 * px0 / (3.5f * 3.5f) + (py + 4) * (py + 4) / (20f * 20f));
                    float hd = Mathf.Sqrt(px0 * px0 + (py - 18) * (py - 18)) / 4.5f;
                    float ba = Mathf.Max(Mathf.Clamp01((1 - bd) / 0.2f), Mathf.Clamp01((1 - hd) / 0.25f));
                    float ad = Seg(p, antFrom, antTo) - antHalf;
                    float club = (p - antTo).magnitude - 2.4f;
                    float aa = Mathf.Clamp01(0.5f - Mathf.Min(ad, club));
                    // the body is dark; the antennae take the light rim colour so they read on the dark board
                    if (wa < 0.02f && ba < 0.02f) col = k.wingRim;
                    else col = Color.Lerp(Color.Lerp(col, k.mothBody, ba), k.wingRim, aa);
                    col.a = Mathf.Max(wa, ba, aa);
                    px[y * W + x] = col;
                }
            tex.SetPixels(px); tex.Apply(false, true);
            mothSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            mothSprite.name = "ban_moth"; mothKey = key;
            return mothSprite;
        }

        // Signed distance (texels, below 0 inside) of p from a pointed teardrop wing: round at its root, pointed at its tip,
        // len long and len / 1.7 wide at its widest (a third of the way out), laid from root at angle ang. along: 0 at the
        // root, 1 at the tip.
        static float Tear(Vector2 p, Vector2 root, float ang, float len, out float along)
        {
            var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)); var nrm = new Vector2(-dir.y, dir.x);
            var q = p - root; float a = Vector2.Dot(q, dir), b = Vector2.Dot(q, nrm);
            along = a / len;
            float sc = Mathf.Clamp01(along);
            // sqrt(s) * (1 - s) peaks at 0.385 when s is a third; dividing by that gives a half width of len / 1.7 / 2 there
            float half = len / 1.7f * 0.5f / 0.3849f * Mathf.Sqrt(sc) * (1 - sc);
            float d = Mathf.Abs(b) - half;
            if (a < 0) d = Mathf.Max(d, -a);
            if (a > len) d = Mathf.Max(d, a - len);
            return d;
        }

        // distance of p from the segment a..b
        static float Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }

        static readonly System.Collections.Generic.Dictionary<int, Sprite> rings = new System.Collections.Generic.Dictionary<int, Sprite>();

        /// <summary>Sprite size for a ring of <paramref name="diameter"/> (middle of the line) and line <paramref name="width"/>.</summary>
        public static float RingBox(float diameter, float width) => diameter + width + 8;

        /// <summary>
        /// A ring with a line exactly <paramref name="width"/> canvas pixels wide when the sprite is drawn at
        /// <see cref="RingBox"/>, which the shared ring textures cannot give at small sizes. Cached per size.
        /// </summary>
        public static Sprite RingSprite(float diameter, float width)
        {
            int key = Mathf.RoundToInt(diameter) * 1000 + Mathf.RoundToInt(width * 10);
            if (rings.TryGetValue(key, out var sp) && sp != null) return sp;
            const int N = 256;
            float box = RingBox(diameter, width), mid = diameter / box, half = width / box, soft = 1.2f / box;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "ban_ring", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2 - 1, v = (y + 0.5f) / N * 2 - 1, r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01((half - Mathf.Abs(r - mid)) / soft + 0.5f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            sp = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = "ban_ring"; rings[key] = sp;
            return sp;
        }

        /// <summary>
        /// One moth from <paramref name="from"/> to <paramref name="to"/> on a bent path, leaving at <paramref name="launch"/>
        /// timeline seconds after the hit and arriving <paramref name="travel"/> later, with a soft violet glow under it and
        /// a trail of fading ghosts. A perching moth stays at the end with slow wing beats; any other fades out on arrival.
        /// <paramref name="arrive"/> runs once on the frame it lands. The moth is alpha blended in its own colours (see
        /// <see cref="MothArt"/>), so it reads violet rather than as added white light. The path never rises above
        /// <see cref="BanTuning.mothTop"/>: start, bend point and end are held under it, and a quadratic curve stays inside
        /// the triangle of those three points.
        /// </summary>
        public static void Moth(CineShot s, BanTuning k, Vector2 from, Vector2 to, float bend, float launch, float travel, Vector2 size, bool perch, Action arrive, float alpha = 1f)
        {
            float top = k.mothTop - 0.5f * Mathf.Max(size.x, size.y);
            from.y = Mathf.Min(from.y, top); to.y = Mathf.Min(to.y, top);
            var mid = (from + to) / 2; var dir = to - from;
            var side = dir.sqrMagnitude > 1 ? new Vector2(-dir.y, dir.x).normalized : Vector2.up;
            var ctrl = mid + side * bend;
            ctrl.y = Mathf.Min(ctrl.y, top);
            var tex = MothArt(s, k, out var tint);
            Color Tint(float a) => new Color(tint.r, tint.g, tint.b, a);
            float flap = k.flap;
            // trail ghosts first, so the moth itself draws over them
            for (int g = Mathf.Max(0, k.trail); g >= 1; g--)
            {
                float lag = 0.016f * g, ga = k.trailAlpha * alpha * (1 - (g - 1f) / Mathf.Max(1, k.trail));
                var gs = size * (1 - 0.12f * g);
                s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, tex, from, gs, Tint(0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    float since = s.SinceImpact;
                    float u = Ease.Win(since, launch + lag, launch + lag + travel);
                    bool on = since >= launch + lag && u < 1;
                    Place(it, from, ctrl, to, Ease.OutCubic(u));
                    it.img.color = Tint(on ? ga : 0);
                }, 0, true)));
            }
            bool landed = false;
            var moth = s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, tex, from, size, Tint(0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                if (since < launch) { it.img.color = Tint(0); return; }
                float u = Ease.Win(since, launch, launch + travel);
                if (u < 1)
                {
                    Place(it, from, ctrl, to, Ease.OutCubic(u));
                    it.rt.sizeDelta = size;
                    it.rt.localScale = new Vector3(0.35f + 0.65f * Mathf.Abs(Mathf.Sin(since * flap * Mathf.PI)), 1, 1);
                    it.img.color = Tint(alpha * Mathf.Min(1, u * 6 + 0.3f));
                    return;
                }
                if (!landed) { landed = true; arrive?.Invoke(); }
                if (perch)
                {
                    it.rt.anchoredPosition = to;
                    it.rt.localRotation = Quaternion.Euler(0, 0, -18);
                    it.rt.sizeDelta = k.perchSize;
                    it.rt.localScale = new Vector3(0.6f + 0.4f * Mathf.Abs(Mathf.Sin(since * flap * 0.3f * Mathf.PI)), 1, 1);
                    it.img.color = Tint(alpha);
                }
                else
                {
                    float f = 1 - Ease.Win(since, launch + travel, launch + travel + 0.06f);
                    it.rt.localScale = Vector3.one * (1 + 0.5f * (1 - f));
                    it.img.color = Tint(alpha * f);
                }
            }, 0, true)));
            if (moth == null) return;
            // the glow follows the moth: made after it so it ticks after it (no lag), then moved under it in draw order
            float gsz = k.mothGlowSize * size.x / Mathf.Max(1, k.mothSize.x), glowA = k.mothGlowAlpha; var glowC = k.mothGlow;
            var glow = s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), from, Vector2.one * gsz, Fx.Hdr(glowC, 0), FxMat.Add(1f), 9f, (it, p) =>
            {
                if (moth.go == null) { it.img.color = Fx.Hdr(glowC, 0); return; }
                it.rt.anchoredPosition = moth.rt.anchoredPosition;
                float sc = moth.rt.sizeDelta.x / Mathf.Max(1, size.x);
                it.rt.sizeDelta = Vector2.one * gsz * sc;
                it.img.color = Fx.Hdr(glowC, glowA * moth.img.color.a);
            }, 0, true)));
            if (glow != null && glow.rt != null) glow.rt.SetSiblingIndex(moth.rt.GetSiblingIndex());
        }

        // the gem art for colour c and special sg, and the colour the board draws it in (white over gem art, the core colour
        // over the plain shape when there is no art)
        static Sprite GemArt(int c, int sg, out Color face)
        {
            var sp = BoardLook.Gem(c, sg); face = Color.white;
            if (sp == null) { sp = FxTex.Get(FxShape.Gem); face = HeroesPalette.Core(c); }
            return sp;
        }

        /// <summary>
        /// The halo under one veiled gem: the gem's shape <see cref="BanTuning.haloScale"/> times its size, added as violet
        /// light (#7A4FD0 at 0.7), so a band of about 35 px glows round the gem on the dark cell. Ban lays every halo before
        /// any veil, so a halo running into the next banned cell stays under that gem's veil. With the painted dusk-smoke
        /// there, a dark violet smoke puff takes the halo's place.
        /// </summary>
        public static void VeilHalo(CineShot s, BanTuning k, int j, int c, int sg, float at)
        {
            var cell = HeroesFx.Cell(j);
            float vin = Mathf.Max(0.01f, k.veilIn), gem = k.boardGemSize;
            // painted: a soft dark violet smoke puff (its colour painted in) instead of the gem-shaped violet light, so the
            // banned cell reads as sealed in shadow, not as a glowing octagon
            var smoke = FxArt.Get("dusk-smoke", j % 2 == 0 ? 0 : 3);
            if (smoke != null)
            {
                float sa = k.sealSmokeAlpha, ss = gem * k.sealSmokeScale, rot0 = (j * 47) % 360;
                s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, smoke, cell, Vector2.one * ss, new Color(1, 1, 1, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    float v = Ease.Win(s.SinceImpact, at, at + vin * 2);
                    it.rt.localScale = Vector3.one * (0.7f + 0.3f * Ease.OutCubic(v));
                    it.rt.localRotation = Quaternion.Euler(0, 0, rot0 + 12 * Mathf.Max(0, s.SinceImpact));
                    it.img.color = new Color(1, 1, 1, sa * v);
                }, 0, true)));
                return;
            }
            var sp = GemArt(c, sg, out _);
            var halo = k.haloColour; float haloA = k.haloAlpha;
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sp, cell, Vector2.one * gem * k.haloScale, Fx.Hdr(halo, 0), FxMat.Silhouette(1f, true), 9f, (it, p) =>
            {
                float v = Ease.Win(s.SinceImpact, at, at + vin);
                it.rt.localScale = Vector3.one * (1 + 0.12f * (1 - Ease.OutCubic(v)));
                it.img.color = Fx.Hdr(halo, haloA * v);
            }, 0, true)));
        }

        /// <summary>
        /// The veil on one banned gem, settling from <paramref name="at"/> timeline seconds after the hit. Back to front: a
        /// 6 px violet outline the shape of the gem, a copy of the gem with its own hue taken out (each channel scaled by
        /// the lowest channel of the colour over that channel, then by <see cref="BanTuning.veilCopyTint"/>), and the
        /// drained tint (#6E5A8A at <see cref="BanTuning.drainAlpha"/>) over that copy. On the green gem, a pixel of
        /// (130, 219, 128) becomes about (117, 75, 92) and ends about (111, 88, 126) under the tint, against (110, 92, 135)
        /// for the tint alone (estimates from the measured pixel); with the plain copy it ended (116, 130, 133), grey-teal. The halo is laid first by
        /// <see cref="VeilHalo"/>. With the painted dusk-sigil there, the outline is left out and the sigil is laid over the
        /// tint as the gem's seal.
        /// </summary>
        public static void Veil(CineShot s, BanTuning k, int j, int c, int sg, float at)
        {
            var cell = HeroesFx.Cell(j);
            var sp = GemArt(c, sg, out var face);
            var core = HeroesPalette.Core(c); var ct = k.veilCopyTint;
            float lo = Mathf.Min(core.r, Mathf.Min(core.g, core.b));
            face = new Color(face.r * lo / Mathf.Max(0.01f, core.r) * ct.r, face.g * lo / Mathf.Max(0.01f, core.g) * ct.g, face.b * lo / Mathf.Max(0.01f, core.b) * ct.b);
            var dr = k.drained; float vin = Mathf.Max(0.01f, k.veilIn), drain = k.drainAlpha, gem = k.boardGemSize;
            var line = k.veilOutline;
            var sigil = FxArt.Get("dusk-sigil");
            if (sigil == null)
                s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sp, cell, Vector2.one * gem * k.outlineScale, new Color(line.r, line.g, line.b, 0), FxMat.Silhouette(1f), 9f, (it, p) =>
                {
                    float v = Ease.Win(s.SinceImpact, at, at + vin);
                    it.img.color = new Color(line.r, line.g, line.b, v);
                }, 0, true)));
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sp, cell, Vector2.one * gem, new Color(face.r, face.g, face.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float v = Ease.Win(s.SinceImpact, at, at + vin);
                it.img.color = new Color(face.r, face.g, face.b, v);
            }, 0, true)));
            // the tint is made after the copy, so it draws over it
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sp, cell, Vector2.one * gem, new Color(dr.r, dr.g, dr.b, 0), FxMat.Silhouette(1f), 9f, (it, p) =>
            {
                float v = Ease.Win(s.SinceImpact, at, at + vin * 1.5f);
                it.img.color = new Color(dr.r, dr.g, dr.b, drain * Ease.OutQuad(v));
            }, 0, true)));
            if (sigil == null) return;
            // the seal: the painted moon sigil drops onto the drained gem and turns slowly, additive in its own violet
            float sz = gem * k.sealScale, sa = k.sealAlpha, from = k.sealFrom, spin = k.sealSpin;
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sigil, cell, Vector2.one * sz, new Color(1, 1, 1, 0), FxMat.Add(k.sealBright), 9f, (it, p) =>
            {
                float v = Ease.Win(s.SinceImpact, at, at + vin * 2);
                it.rt.localScale = Vector3.one * Mathf.Lerp(from, 1f, Ease.OutCubic(v));
                it.rt.localRotation = Quaternion.Euler(0, 0, -spin * Mathf.Max(0, s.SinceImpact - at));
                it.img.color = new Color(1, 1, 1, sa * v);
            }, 0, true)));
        }

        static Sprite ellSprite; static Vector3 ellKey;

        /// <summary>
        /// An ellipse ring <paramref name="size"/> across (middle of the line) with a line <paramref name="width"/> canvas
        /// pixels wide all the way round, drawn at <see cref="EllipseBox"/>. Built at two texels a canvas pixel; cached.
        /// </summary>
        public static Sprite EllipseSprite(Vector2 size, float width)
        {
            var key = new Vector3(size.x, size.y, width);
            if (ellSprite != null && key == ellKey) return ellSprite;
            var box = EllipseBox(size, width);
            int W = Mathf.Clamp(Mathf.CeilToInt(box.x * 2), 8, 2048), H = Mathf.Clamp(Mathf.CeilToInt(box.y * 2), 8, 2048);
            float a = Mathf.Max(1, size.x * 0.5f), b = Mathf.Max(1, size.y * 0.5f), half = width * 0.5f;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "ban_ellipse", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // canvas px from the centre
                    float u = (x + 0.5f) / W * box.x - box.x * 0.5f, v = (y + 0.5f) / H * box.y - box.y * 0.5f;
                    float f = Mathf.Sqrt(u * u / (a * a) + v * v / (b * b));
                    // distance to the curve: (f - 1) over the gradient of f
                    float gx = u / (a * a), gy = v / (b * b);
                    float g = Mathf.Sqrt(gx * gx + gy * gy) / Mathf.Max(1e-4f, f);
                    float d = Mathf.Abs(f - 1) / Mathf.Max(1e-4f, g);
                    float al = Mathf.Clamp01(half - d + 0.5f);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(al * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            ellSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            ellSprite.name = "ban_ellipse"; ellKey = key;
            return ellSprite;
        }

        /// <summary>Box an <see cref="EllipseSprite"/> is drawn at.</summary>
        public static Vector2 EllipseBox(Vector2 size, float width) => size + Vector2.one * (width + 8);

        /// <summary>
        /// The hero's painted -fx plate added over the visible boss panel at the hit, masked to the panel below
        /// <see cref="BanTuning.plateTop"/> so it never spills onto the board or the boss HP bar, its dark hole laid over the moon. Does nothing when the hero has no -fx plate.
        /// </summary>
        public static void Plate(CineShot s, BanTuning k, Vector2 sky)
        {
            var art = s.art; if (art == null || art.fx == null) return;
            var go = new GameObject("BanPlateMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            var rt = (RectTransform)go.transform; rt.SetParent(s.S.Layer(FxLayer.Impact), false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            // the mask is the boss panel cut off at plateTop, so the plate's art never sits on the boss HP bar
            float bottom = k.panelCentre.y - k.panelSize.y * 0.5f, top = Mathf.Max(bottom + 1, Mathf.Min(k.panelCentre.y + k.panelSize.y * 0.5f, k.plateTop));
            var maskAt = new Vector2(k.panelCentre.x, (bottom + top) * 0.5f);
            rt.anchoredPosition = maskAt; rt.sizeDelta = new Vector2(k.panelSize.x, top - bottom);
            var mi = go.GetComponent<Image>(); mi.raycastTarget = false;
            go.GetComponent<Mask>().showMaskGraphic = false;
            s.Own(go);

            var pg = new GameObject("BanPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var prt = (RectTransform)pg.transform; prt.SetParent(rt, false);
            var r = art.fx.rect;
            prt.sizeDelta = new Vector2(k.plateWidth, k.plateWidth * r.height / Mathf.Max(1, r.width));
            prt.pivot = k.plateHole;   // the slam scales around the hole, which sits on the moon
            var home = sky - maskAt;
            prt.anchoredPosition = home;
            var img = pg.GetComponent<Image>(); img.sprite = art.fx; img.material = FxMat.Add(1.3f); img.color = Fx.Hdr(Color.white, 0); img.raycastTarget = false;

            float peak = k.plateAlpha, from = k.plateFrom; var w = k.heldFade;
            s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, (it, p) =>
            {
                if (prt == null) return;
                float since = s.SinceImpact;
                float slam = Ease.OutCubic(Ease.Win(since, 0, 0.22f));
                prt.localScale = Vector3.one * Mathf.Lerp(from, 1f, slam);
                prt.anchoredPosition = home + new Vector2(0, 30 * Ease.OutQuad(Ease.Win(since, 0, 0.4f)));
                float a = peak * Ease.Win(since, 0, 0.03f) * (1 - 0.5f * Ease.Win(since, 0.12f, 0.3f)) * (1 - s.Win(w.x, w.y));
                img.color = Fx.Hdr(Color.white, a);
            }, 0, true));
        }
    }
}
