using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Bosses
{
    /// <summary>
    /// The Rime Warden (Tide). Art direction section 3: a heavy armoured ice sentinel, tall and narrow, a frozen
    /// bell-shaped cloak of cracked plates, a long ice blade on the right arm and a crown of icicles on a visored helm.
    /// Deep navy body, glacier blue plates, frost white light in the visor and the chest seam.
    /// Strike: snaps an icicle off its crown and throws it flat as a lance. Frost: raises the blade and casts a cold
    /// burst (the crystals on the board come from BoardLook). Slash: a blade arc forms overhead, then one heavy diagonal
    /// ice cut across the target card that leaves a frozen streak. Sweep: a wall of sleet crosses the hero row.
    /// Mega (Whiteout): a blizzard washes the screen white while ice spikes ring its feet, then a giant lance.
    /// </summary>
    public sealed class RimeWarden : BossView
    {
        public override string BossName => "The Rime Warden";

        static readonly Color Glacier = new Color(0.353f, 0.655f, 0.839f);   // #5aa7d6
        static readonly Color Frost = new Color(0.749f, 0.902f, 1f);         // #bfe6ff
        static readonly Color Hull = new Color(0.122f, 0.188f, 0.251f);      // #1f3040
        static readonly Color Ink = new Color(0.063f, 0.149f, 0.290f);       // #10264a
        static readonly Color IceDeep = new Color(0.17f, 0.37f, 0.53f);
        static Sprite cloakSp, helmSp, bladeSp, icicleSp;

        static readonly Vector2 HelmAt = new Vector2(0, 178), Shoulder = new Vector2(150, 112), SeamAt = new Vector2(0, -20);
        static readonly float[] CrownH = { 62, 90, 118, 90, 62 };
        static readonly float[] GroundX = { -235, -160, -90, 90, 160, 235 };

        Image cloakFlash, helmFlash, bladeFlash, seam, eyeL, eyeR, coldAura;
        RectTransform helmRt, bladeRt;
        readonly Image[] crown = new Image[5];
        readonly float[] crownGrow = { 1, 1, 1, 1, 1 };
        readonly Image[] ground = new Image[6];
        float bladeRot, bladeTarget, bladeVel;
        Vector2 look, lookWant; float lean, leanWant, eyePulse = 1;
        float megaGlow, castGlow, snapTimer = 3f;
        ParticleSystem breathPs, flakePs; bool dead;

        /// <summary>Use the painted art from <see cref="HeroArtLibrary"/> when it is there. False forces the code-painted body
        /// (tests flip it for a fallback capture). Each slot is checked on its own, so a missing bg or cutin just drops that part.</summary>
        public static bool UseArt = true;

        // ------------------------------------------------------------------ painted art
        // The figure and break images are 1024x1536 cut-outs drawn at ArtW x ArtH body px, feet on the floor. Landmarks are
        // normalized image points (u from the left, v from the bottom) read off the art: the visor eyes, the crown tip, the
        // clasped hands and the sword blade that hangs point down in front. The break pose kneels, so it has its own feet
        // row and landmarks.
        const float ArtW = 400, ArtH = 600;
        const float FigFeetV = 0.0143f, BrkFeetV = 0.0677f;                  // lowest solid row: 1514 and 1432 of 1536
        static readonly Vector2 FigEyeUV = new Vector2(0.502f, 0.796f);      // between the eyes, px (514, 314)
        static readonly Vector2 FigCrownUV = new Vector2(0.502f, 0.984f);    // tallest crown spike, px (514, 24)
        static readonly Vector2 FigHandsUV = new Vector2(0.502f, 0.661f);    // clasped hands on the hilt, px (514, 520)
        static readonly Vector2 FigBladeUV = new Vector2(0.502f, 0.349f);    // middle of the hanging blade, px (514, 1000)
        static readonly Vector2 BrkEyeUV = new Vector2(0.547f, 0.618f);      // eyes in the kneeling pose, px (560, 586)
        static readonly Vector2 BrkCrownUV = new Vector2(0.479f, 0.941f);    // the lifted crown spike, px (490, 90)
        static readonly Vector2 BrkHandsUV = new Vector2(0.270f, 0.518f);    // fist on the short broken blade, px (276, 740)
        static readonly Vector2 BrkBladeUV = new Vector2(0.254f, 0.414f);    // the broken blade, px (260, 900)
        // five crown spike tips (u, v) read off the standing figure, left to right
        static readonly Vector2[] FigCrownTipsUV = { new Vector2(0.375f, 0.874f), new Vector2(0.434f, 0.902f), new Vector2(0.502f, 0.984f), new Vector2(0.572f, 0.902f), new Vector2(0.631f, 0.874f) };
        /// <summary>Multiply tint for the -bg backdrop: the painting is brighter than the fight wants.</summary>
        static readonly Color BgTint = new Color(0.50f, 0.56f, 0.72f, 1f);
        /// <summary>Seconds the -break pose stays after a mega break.</summary>
        const float BreakHold = 1.6f;

        HeroArtLibrary.Entry art; bool painted, showBroken; float brokenUntil = -1;
        RectTransform holder; Image figure, brokenImg, artFlash, handGlow; RawImage bgImg;
        Vector2 eyeAt = HelmAt, crownAt = new Vector2(0, 240), handsAt, bladeAt;
        readonly Vector2[] crownTips = new Vector2[5];
        Vector2 eyeBaseL, eyeBaseR;

        protected override void Build()
        {
            if (cloakSp == null) Paint();
            art = UseArt ? HeroArtLibrary.BossArt(BossName) : null;
            painted = art != null && art.figure != null;
            if (painted)
            {
                SetLandmarks(false);
                if (art.bg != null) BuildBg();
            }
            Part("Aura", FxTex.Get(FxShape.Glow), new Vector2(0, 10), new Vector2(780, 660), null, FxMat.Add(1.3f), null, Fx.Hdr(IceDeep, 0.6f));
            Part("Shadow", FxTex.Get(FxShape.Glow), new Vector2(0, -272), new Vector2(520, 90), null, FxMat.Alpha(), null, new Color(0, 0, 0, 0.7f));
            // ice spikes around the feet: hidden until the Whiteout charge grows them
            for (int i = 0; i < ground.Length; i++)
            {
                ground[i] = Part("GroundSpike", icicleSp, new Vector2(GroundX[i], -282), new Vector2(48, 150 + 30 * (2 - Mathf.Abs(i - 2.5f))), new Vector2(0.5f, 0f));
                ground[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -GroundX[i] * 0.09f);
                ground[i].rectTransform.localScale = new Vector3(1, 0, 1);
            }
            coldAura = Part("ColdAura", FxTex.Get(FxShape.Glow), new Vector2(0, 60), new Vector2(620, 620), null, FxMat.Add(2.2f), null, Fx.Hdr(Glacier, 0));
            if (painted)
            {
                // the painted parts lean about the feet with the (hidden) blade spring, so they live under one holder, made
                // after the aura, shadow and ground spikes so it draws over them
                var hg = new GameObject("Painted", typeof(RectTransform));
                holder = (RectTransform)hg.transform; holder.SetParent(body, false);
                holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0f); holder.pivot = new Vector2(0.5f, 0f);
                holder.sizeDelta = Vector2.zero; holder.anchoredPosition = Vector2.zero;
                figure = Part("Figure", art.figure, Vector2.zero, new Vector2(ArtW, ArtH), new Vector2(0.5f, FigFeetV), null, holder);
                if (art.broken != null)
                {
                    brokenImg = Part("Broken", art.broken, Vector2.zero, new Vector2(ArtW, ArtH), new Vector2(0.5f, BrkFeetV), null, holder);
                    brokenImg.enabled = false;
                }
                artFlash = Part("FigureFlash", art.figure, Vector2.zero, new Vector2(ArtW, ArtH), new Vector2(0.5f, FigFeetV), FxMat.Silhouette(2f), holder, new Color(1, 1, 1, 0));
            }
            var cloak = Part("Cloak", cloakSp, new Vector2(0, -40), new Vector2(360, 480));
            cloakFlash = Part("CloakFlash", cloakSp, new Vector2(0, -40), new Vector2(360, 480), null, FxMat.Silhouette(2f), null, new Color(1, 1, 1, 0));
            seam = painted
                ? PartP("Seam", FxTex.Get(FxShape.Glow), bladeAt, new Vector2(46, 360), FxMat.Add(2.6f), Fx.Hdr(Glacier, 0.8f))
                : Part("Seam", FxTex.Get(FxShape.Glow), SeamAt, new Vector2(70, 360), null, FxMat.Add(2.6f), null, Fx.Hdr(Glacier, 0.8f));
            if (painted) handGlow = PartP("HandGlow", FxTex.Get(FxShape.Glow), handsAt, new Vector2(120, 120), FxMat.Add(3f), Fx.Hdr(Frost, 0));

            var blade = Part("Blade", bladeSp, Shoulder, new Vector2(110, 440), new Vector2(0.5f, 0.92f));
            bladeRt = blade.rectTransform;
            bladeFlash = Part("BladeFlash", bladeSp, Vector2.zero, new Vector2(110, 440), null, FxMat.Silhouette(2f), bladeRt, new Color(1, 1, 1, 0));

            var helm = Part("Helm", helmSp, HelmAt, new Vector2(160, 160));
            helmRt = helm.rectTransform;
            helmFlash = Part("HelmFlash", helmSp, Vector2.zero, new Vector2(160, 160), null, FxMat.Silhouette(2f), helmRt, new Color(1, 1, 1, 0));
            for (int i = 0; i < 5; i++)
            {
                float x = -52 + 26 * i;
                crown[i] = Part("Icicle", icicleSp, new Vector2(x, 46), new Vector2(26, CrownH[i]), new Vector2(0.5f, 0f), null, helmRt);
                crown[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -x * 0.35f);
            }
            if (painted)
            {
                // the painted visor already glows, so the eye lights are small and sit on its two eyes
                eyeBaseL = eyeAt + new Vector2(-11, 0) + new Vector2(0, Size / 2); eyeBaseR = eyeAt + new Vector2(11, 0) + new Vector2(0, Size / 2);
                eyeL = Part("EyeL", FxTex.Get(FxShape.Glow), eyeBaseL, new Vector2(44, 26), null, FxMat.Add(3.2f), holder, Fx.Hdr(Frost, 1));
                eyeR = Part("EyeR", FxTex.Get(FxShape.Glow), eyeBaseR, new Vector2(44, 26), null, FxMat.Add(3.2f), holder, Fx.Hdr(Frost, 1));
                Targets = new[] { figure.rectTransform };
                cloak.enabled = cloakFlash.enabled = false; blade.enabled = bladeFlash.enabled = false; helm.enabled = helmFlash.enabled = false;
                foreach (var c in crown) c.enabled = false;
            }
            else
            {
                eyeL = Part("EyeL", FxTex.Get(FxShape.Glow), new Vector2(-24, 2), new Vector2(56, 30), null, FxMat.Add(3.2f), helmRt, Fx.Hdr(Frost, 1));
                eyeR = Part("EyeR", FxTex.Get(FxShape.Glow), new Vector2(24, 2), new Vector2(56, 30), null, FxMat.Add(3.2f), helmRt, Fx.Hdr(Frost, 1));
                Targets = new[] { cloak.rectTransform, bladeRt, helmRt };
            }

            // breath fogs from the visor; a few flakes always drift around it
            var br = Fx.Smoke(new Color(0.75f, 0.88f, 1f, 0.22f)); br.rate = 1.6f; br.speedMin = 10; br.speedMax = 40; br.gravity = -50; br.sizeMin = 28; br.sizeMax = 50;
            br.sizeGrow = 2.6f; br.lifeMin = 1.2f; br.lifeMax = 1.8f; br.radius = 10;
            breathPs = Fx.Attach(body, new Vector2(0, Size / 2 + (painted ? eyeAt.y - 40 : HelmAt.y - 10)), br, 3);
            var fl = new FxBurst { shape = FxShape.Flake, rate = 3f, lifeMin = 2.5f, lifeMax = 3.5f, speedMin = 10, speedMax = 40, sizeMin = 10, sizeMax = 20, gravity = 40, spin = 120, noise = 30, radius = 260, intensity = 1.6f }.Cols(Frost, Glacier);
            flakePs = Fx.Attach(body, new Vector2(0, Size / 2 + 60), fl, 2);
        }

        /// <summary>Body px (from the body centre) of a normalized point on a painted pose whose feet row is <paramref name="feetV"/>.</summary>
        Vector2 ArtAt(Vector2 uv, float feetV) => new Vector2((uv.x - 0.5f) * ArtW, -Size / 2 + (uv.y - feetV) * ArtH);

        /// <summary>A part at body px <paramref name="pos"/>: under the painted holder (so it leans with the figure) when the art is
        /// on, else straight under the body. Both place it the same way, from the body's bottom centre.</summary>
        Image PartP(string name, Sprite sp, Vector2 pos, Vector2 size, Material mat, Color col)
            => painted ? Part(name, sp, pos + new Vector2(0, Size / 2), size, null, mat, holder, col) : Part(name, sp, pos, size, null, mat, null, col);

        /// <summary>Reads the landmark set of the standing or the kneeling pose into the working positions.</summary>
        void SetLandmarks(bool broken)
        {
            float f = broken ? BrkFeetV : FigFeetV;
            eyeAt = ArtAt(broken ? BrkEyeUV : FigEyeUV, f);
            crownAt = ArtAt(broken ? BrkCrownUV : FigCrownUV, f);
            handsAt = ArtAt(broken ? BrkHandsUV : FigHandsUV, f);
            bladeAt = ArtAt(broken ? BrkBladeUV : FigBladeUV, f);
            for (int i = 0; i < 5; i++)
            {
                // the kneeling crown is bent and lower: spread the five tips around its lifted spike
                crownTips[i] = broken ? crownAt + new Vector2((i - 2) * 26, -10 - 8 * Mathf.Abs(i - 2)) : ArtAt(FigCrownTipsUV[i], f);
            }
        }

        /// <summary>The -bg painting behind the boss, cropped to the boss panel (1000x700 play px centred 65 px above the boss
        /// centre) by uvRect, with the frozen lake at the boss's feet, and tinted darker.</summary>
        void BuildBg()
        {
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(root, false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1000, 700); rt.anchoredPosition = new Vector2(0, 65);
            bgImg = go.GetComponent<RawImage>(); bgImg.raycastTarget = false;
            var tex = art.bg.texture; var tr = art.bg.textureRect;
            bgImg.texture = tex;
            // 1000 px wide shows the whole width; 700 px tall is 717 of 1536 rows. Rows 330..1047 from the top: the cliffs and
            // aurora up top (the horizon sits near row 400), the ice floor at the bottom where the feet stand.
            float h = 700f / (1000f * tr.height / tr.width);
            float y0 = 1f - 1047f / 1536f;
            bgImg.uvRect = new Rect(tr.x / tex.width, tr.y / tex.height + y0 * tr.height / tex.height, tr.width / tex.width, h * tr.height / tex.height);
            bgImg.color = BgTint;
        }

        /// <summary>Shows the break pose (or the standing figure) at once, moving the landmarks. Instant, so an impact frame taken
        /// on the same frame silhouettes the right pose.</summary>
        void SetBroken(bool on)
        {
            if (!painted || brokenImg == null || showBroken == on) return;
            showBroken = on;
            figure.enabled = !on; brokenImg.enabled = on;
            artFlash.sprite = on ? art.broken : art.figure;
            artFlash.rectTransform.pivot = new Vector2(0.5f, on ? BrkFeetV : FigFeetV);
            Targets = new[] { (on ? brokenImg : figure).rectTransform };
            SetLandmarks(on);
            eyeBaseL = eyeAt + new Vector2(-11, 0) + new Vector2(0, Size / 2); eyeBaseR = eyeAt + new Vector2(11, 0) + new Vector2(0, Size / 2);
            var off = new Vector2(0, Size / 2);
            seam.rectTransform.anchoredPosition = bladeAt + off;
            seam.rectTransform.sizeDelta = on ? new Vector2(40, 150) : new Vector2(46, 360);
            handGlow.rectTransform.anchoredPosition = handsAt + off;
            flash = Mathf.Max(flash, 0.7f);   // a white pop hides the swap
        }

        /// <summary>The -cutin painting as a 0.6 s letterbox band over the boss panel when a mega starts charging: it snaps open,
        /// pans a little, and closes, cropped (not squashed) by uvRect around the eyes. The mega name stamp draws over it.</summary>
        void PlayCutin()
        {
            const float life = 0.6f, full = 300f, w = 1080f;
            var sp = art.cutin; var tex = sp.texture; var tr = sp.textureRect;
            float imgH = w * tr.height / tr.width;                 // 720 px tall at full width
            const float eyeV = 1f - 410f / 1024f;                  // the bright eyes, from the bottom
            var grp = S.Group(FxLayer.CineFront, new Vector2(540, Centre.y + 20), life, null, 0, true);
            var go = new GameObject("RimeCutin", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(grp.rt, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            var ri = go.GetComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
            Image Edge()
            {
                var e = new GameObject("edge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var ert = (RectTransform)e.transform; ert.SetParent(grp.rt, false); ert.anchorMin = ert.anchorMax = new Vector2(0.5f, 0.5f);
                ert.sizeDelta = Vector2.zero;
                var im = e.GetComponent<Image>(); im.sprite = FxTex.Get(FxShape.Square); im.material = FxMat.Add(3f); im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
                return im;
            }
            var top = Edge(); var bot = Edge();
            var pop = new GameObject("pop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var prt = (RectTransform)pop.transform; prt.SetParent(grp.rt, false); prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f); prt.sizeDelta = Vector2.zero;
            var pim = pop.GetComponent<Image>(); pim.sprite = FxTex.Get(FxShape.Square); pim.material = FxMat.Add(2f); pim.raycastTarget = false;
            grp.tick = (it, p) =>
            {
                float t = p * life;
                float open = t < 0.08f ? Ease.OutCubic(t / 0.08f) : t > life - 0.12f ? 1 - Ease.InQuad((t - (life - 0.12f)) / 0.12f) : 1;
                float h = full * open;
                rt.sizeDelta = new Vector2(w, h);
                float uw = 0.92f, uh = h / imgH * uw, ux = 0.06f - 0.05f * p;   // slow pan to the left
                float uy = Mathf.Clamp(eyeV - uh / 2, 0, 1 - uh);
                ri.uvRect = new Rect((tr.x + ux * tr.width) / tex.width, (tr.y + uy * tr.height) / tex.height, uw * tr.width / tex.width, uh * tr.height / tex.height);
                var edgeCol = Fx.Hdr(Color.Lerp(Frost, Color.white, 0.3f), open > 0.02f ? 0.9f : 0);
                top.rectTransform.sizeDelta = bot.rectTransform.sizeDelta = new Vector2(w, 6);
                top.rectTransform.anchoredPosition = new Vector2(0, h / 2 + 3); bot.rectTransform.anchoredPosition = new Vector2(0, -h / 2 - 3);
                top.color = bot.color = edgeCol;
                prt.sizeDelta = new Vector2(w, h);
                pim.color = Fx.Hdr(new Color(0.9f, 0.97f, 1f), 0.7f * (1 - Mathf.Clamp01(t / 0.12f)));
            };
        }

        /// <summary>True when the painted figure replaces the code body (art found and <see cref="UseArt"/> on).</summary>
        public bool Painted => painted;

        float megaSeen = -9;

        // ------------------------------------------------------------------ painting (once per run)

        static void Paint()
        {
            // cloak: a bell of cracked ice plates with an icicle fringe at the hem, armoured pauldrons and a breastplate
            var cp = new BossPaint(300, 400);
            Vector2[] bell =
            {
                new Vector2(-0.26f, 0.94f), new Vector2(0.26f, 0.94f), new Vector2(0.40f, 0.74f), new Vector2(0.46f, 0.40f), new Vector2(0.52f, 0.0f),
                new Vector2(0.60f, -0.45f), new Vector2(0.70f, -0.86f),
                new Vector2(0.63f, -0.97f), new Vector2(0.55f, -0.88f), new Vector2(0.46f, -0.99f), new Vector2(0.35f, -0.89f), new Vector2(0.23f, -0.98f),
                new Vector2(0.11f, -0.90f), new Vector2(0.0f, -0.99f), new Vector2(-0.11f, -0.90f), new Vector2(-0.23f, -0.98f), new Vector2(-0.35f, -0.89f),
                new Vector2(-0.46f, -0.99f), new Vector2(-0.55f, -0.88f), new Vector2(-0.63f, -0.97f),
                new Vector2(-0.70f, -0.86f), new Vector2(-0.60f, -0.45f), new Vector2(-0.52f, 0.0f), new Vector2(-0.46f, 0.40f), new Vector2(-0.40f, 0.74f),
            };
            cp.Fill(p => BossPaint.Poly(p, bell), (p, d, n) =>
            {
                float plate = BossPaint.Fbm(p * 3, 3, 5);
                float sx = Mathf.Abs(Mathf.Sin(p.x * 11f + Mathf.Sin(p.y * 3f) * 0.6f)), sy = Mathf.Abs(Mathf.Sin(p.y * 7.5f));
                float joint = (sx < 0.07f || sy < 0.05f) ? 1 : 0;
                var c = BossPaint.Lit(Hull, plate * 0.7f - joint * 0.5f, d, n, 0.08f, Frost, 0.016f);
                float f = BossPaint.Fbm(p * 6, 4, 41) + Mathf.Max(0, n.y) * 0.4f * Mathf.Clamp01(1 + d / 0.08f) + (p.y < -0.78f ? 0.3f : 0);
                if (f > 0.7f) c = Color.Lerp(c, Color.Lerp(Glacier, Frost, BossPaint.Fbm(p * 18, 2, 3)), Mathf.Clamp01((f - 0.7f) * 6) * 0.8f);
                if (Mathf.Abs(BossPaint.Fbm(p * 9, 3, 13) - 0.5f) < 0.018f) c = Color.Lerp(c, Glacier, 0.6f);   // hairline cracks
                return c;
            });
            // breastplate
            cp.Fill(p => BossPaint.Box(p, new Vector2(0, 0.36f), new Vector2(0.3f, 0.3f), 0.1f), (p, d, n) =>
                BossPaint.Lit(Color.Lerp(Hull, IceDeep, 0.45f), BossPaint.Fbm(p * 7, 3, 61), d, n, 0.07f, Frost, 0.02f));
            // pauldrons with upturned ice spikes
            BossPaint.Sdf pauld = p =>
            {
                float d = BossPaint.Ellipse(p, new Vector2(-0.44f, 0.70f), new Vector2(0.25f, 0.17f));
                d = BossPaint.Union(d, BossPaint.Ellipse(p, new Vector2(0.44f, 0.70f), new Vector2(0.25f, 0.17f)));
                d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(-0.38f, 0.8f), new Vector2(-0.52f, 0.99f), new Vector2(-0.52f, 0.78f) }));
                d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(0.38f, 0.8f), new Vector2(0.52f, 0.78f), new Vector2(0.52f, 0.99f) }));
                d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(-0.56f, 0.72f), new Vector2(-0.72f, 0.9f), new Vector2(-0.66f, 0.66f) }));
                d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(0.56f, 0.72f), new Vector2(0.66f, 0.66f), new Vector2(0.72f, 0.9f) }));
                return d;
            };
            cp.Fill(pauld, (p, d, n) =>
            {
                var c = BossPaint.Lit(Color.Lerp(Hull, IceDeep, 0.6f), BossPaint.Fbm(p * 8, 3, 71), d, n, 0.07f, Frost, 0.02f);
                if (p.y > 0.8f) c = Color.Lerp(c, Frost, Mathf.Clamp01((p.y - 0.8f) * 4) * 0.7f);
                return c;
            });
            // the chest seam: a crack of glacier light down the front (the element shows through)
            cp.Fill(p => BossPaint.Box(p, new Vector2(0, -0.08f), new Vector2(0.035f, 0.6f), 0.03f) + (BossPaint.Fbm(p * 12, 2, 7) - 0.5f) * 0.05f,
                (p, d, n) => Color.Lerp(Glacier, Frost, Mathf.Clamp01(-d / 0.03f)), 0.01f);
            cloakSp = cp.ToSprite("rime_cloak", new Vector2(0.5f, 0.5f));

            // helm: a tall pointed great helm with flared cheek guards, a dark visor slit and a nose guard
            var hp = new BossPaint(160, 160);
            hp.Fill(p =>
            {
                float d = BossPaint.Box(p, new Vector2(0, -0.15f), new Vector2(0.6f, 0.62f), 0.32f);
                d = BossPaint.Smooth(d, BossPaint.Poly(p, new[] { new Vector2(-0.42f, 0.3f), new Vector2(0.42f, 0.3f), new Vector2(0f, 0.98f) }), 0.08f);
                d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(-0.6f, -0.2f), new Vector2(-0.4f, -0.7f), new Vector2(-0.8f, -0.78f) }));
                d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(0.6f, -0.2f), new Vector2(0.8f, -0.78f), new Vector2(0.4f, -0.7f) }));
                return d;
            }, (p, d, n) =>
            {
                var c = BossPaint.Lit(Color.Lerp(Hull, IceDeep, 0.35f), BossPaint.Fbm(p * 6, 3, 81), d, n, 0.1f, Frost, 0.03f);
                if (Mathf.Abs(p.x) < 0.05f && p.y > 0.1f) c = Color.Lerp(c, Glacier, 0.55f);   // crest ridge
                return c;
            }, 0.012f);
            hp.Fill(p => BossPaint.Box(p, new Vector2(0, 0f), new Vector2(0.5f, 0.09f), 0.04f), (p, d, n) => new Color(0.02f, 0.04f, 0.08f), 0.012f);
            hp.Fill(p => BossPaint.Box(p, new Vector2(0, -0.28f), new Vector2(0.05f, 0.3f), 0.03f), (p, d, n) => BossPaint.Lit(IceDeep, 0.5f, d, n, 0.04f, Frost, 0.02f), 0.012f);
            helmSp = hp.ToSprite("rime_helm", new Vector2(0.5f, 0.5f));

            // blade arm: pauldron cap at the pivot, armoured forearm, fist, crossguard, then a long faceted ice blade
            var bp = new BossPaint(120, 480);
            bp.Fill(p =>
            {
                float d = BossPaint.Capsule(p, new Vector2(0, 0.88f), new Vector2(0, 0.6f), 0.17f, 0.12f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(0, 0.6f), new Vector2(0, 0.4f), 0.11f, 0.13f), 0.03f);
                d = BossPaint.Union(d, BossPaint.Box(p, new Vector2(0, 0.35f), new Vector2(0.13f, 0.07f), 0.04f));
                return d;
            }, (p, d, n) => BossPaint.Lit(Color.Lerp(Hull, IceDeep, 0.4f), BossPaint.Fbm(p * 9, 3, 91), d, n, 0.06f, Frost, 0.02f));
            bp.Fill(p => BossPaint.Union(BossPaint.Box(p, new Vector2(0, 0.27f), new Vector2(0.22f, 0.03f), 0.015f),
                    BossPaint.Poly(p, new[] { new Vector2(-0.22f, 0.24f), new Vector2(-0.24f, 0.33f), new Vector2(-0.17f, 0.28f) })),
                (p, d, n) => BossPaint.Lit(Glacier * 0.85f, 0.5f, d, n, 0.03f, Frost, 0.015f));
            bp.Fill(p => BossPaint.Poly(p, new[] { new Vector2(-0.08f, 0.25f), new Vector2(0.08f, 0.25f), new Vector2(0.065f, -0.7f), new Vector2(0f, -0.99f), new Vector2(-0.065f, -0.7f) }),
                (p, d, n) =>
                {
                    float facet = p.x > 0 ? 0.85f : 0.25f;
                    var c = Color.Lerp(IceDeep, Frost, 0.25f + 0.5f * facet + 0.2f * BossPaint.Fbm(new Vector2(p.x * 20, p.y * 3), 3, 95));
                    if (d > -0.016f) c = Color.Lerp(c, Color.white, 0.55f);   // honed edge
                    if (Mathf.Abs(p.x) < 0.006f) c = Color.Lerp(c, Frost, 0.6f);
                    c.a = 1; return c;
                }, 0.006f);
            bladeSp = bp.ToSprite("rime_blade", new Vector2(0.5f, 0.92f));

            // icicle: crown spikes, the feet spikes and the thrown lance (point up, base at the bottom)
            var ip = new BossPaint(64, 256);
            ip.Fill(p => BossPaint.Poly(p, new[] { new Vector2(-0.2f, -0.98f), new Vector2(0.2f, -0.98f), new Vector2(0.14f, -0.3f), new Vector2(0.02f, 0.99f), new Vector2(-0.02f, 0.99f), new Vector2(-0.12f, -0.45f) }),
                (p, d, n) =>
                {
                    float t = (p.y + 1) * 0.5f;
                    var c = Color.Lerp(Glacier, Frost, t * 0.75f + (p.x > 0 ? 0.2f : 0));
                    if (d > -0.02f) c = Color.Lerp(c, Color.white, 0.5f);
                    c.a = 1; return c;
                }, 0.01f);
            icicleSp = ip.ToSprite("rime_icicle", new Vector2(0.5f, 0f));
        }

        // ------------------------------------------------------------------ motion

        Vector2 PartToPlay(RectTransform rt, Vector2 local) => S.Layer(FxLayer.Impact).InverseTransformPoint(rt.TransformPoint(local));
        Vector2 CrownTip(int i) => painted ? BodyToPlay(crownTips[i]) : PartToPlay(crown[i].rectTransform, new Vector2(0, CrownH[i]));

        protected override BossPose Idle(float t)
        {
            var p = base.Idle(t);
            p.rot += lean; p.dx -= lean * 3f;
            return p;
        }

        protected override void TickParts(float dt)
        {
            float idle = 2f * Mathf.Sin(time * 1.1f);
            bladeVel += ((bladeTarget + idle) - bladeRot) * 120f * dt - bladeVel * 16f * dt;
            bladeRot += bladeVel * dt;
            bladeRt.localRotation = Quaternion.Euler(0, 0, bladeRot);

            look = Vector2.Lerp(look, lookWant, 1 - Mathf.Exp(-dt * 8));
            lean = Mathf.Lerp(lean, leanWant, 1 - Mathf.Exp(-dt * 5));
            helmRt.anchoredPosition = HelmAt + new Vector2(0, Size / 2) + look;
            helmRt.localRotation = Quaternion.Euler(0, 0, -look.x * 0.5f);

            var fc = new Color(1, 1, 1, flash * 0.8f);
            cloakFlash.color = fc; helmFlash.color = fc; bladeFlash.color = fc;
            if (painted)
            {
                // the painted blade hangs still, so the whole figure leans back about the feet as the blade spring rears (casts,
                // slashes, hit kicks); the visor lights glance a little with the head
                float tilt = Mathf.Clamp(bladeRot * 0.03f, -4f, 6f);
                holder.localRotation = Quaternion.Euler(0, 0, tilt);
                holder.localScale = new Vector3(1, 1 + Mathf.Clamp(bladeRot, 0, 180) * 0.00022f, 1);
                artFlash.color = fc;
                eyeL.rectTransform.anchoredPosition = eyeBaseL + look * 0.3f; eyeR.rectTransform.anchoredPosition = eyeBaseR + look * 0.3f;
                if (bgImg != null) bgImg.color = BgTint * new Color(1 - 0.4f * megaGlow, 1 - 0.4f * megaGlow, 1 - 0.3f * megaGlow, 1);
                handGlow.color = Fx.Hdr(Frost, 1.0f * castGlow + 0.6f * megaGlow);
                SetBroken(dead || time < brokenUntil);
            }
            float pulse = 0.85f + 0.15f * Mathf.Sin(time * 2.4f);
            seam.color = Fx.Hdr(Glacier, (0.65f + 0.8f * megaGlow + 0.6f * castGlow) * pulse);
            coldAura.color = Fx.Hdr(Glacier, 0.55f * castGlow + 0.35f * megaGlow);
            coldAura.rectTransform.localScale = Vector3.one * (1 + 0.35f * castGlow + 0.25f * megaGlow);
            var eyeCol = Fx.Hdr(Frost, 0.85f + 0.15f * Mathf.Sin(time * 3f) + 0.5f * megaGlow);
            eyeL.color = eyeCol; eyeR.color = eyeCol;
            eyeL.rectTransform.localScale = eyeR.rectTransform.localScale = Vector3.one * eyePulse;

            // crown icicles regrow after a snap, and lengthen as the Whiteout charges
            for (int i = 0; i < 5; i++)
            {
                crownGrow[i] = Mathf.MoveTowards(crownGrow[i], 1, dt * 0.7f);
                if (painted) continue;
                crown[i].rectTransform.localScale = new Vector3(1, Ease.OutCubic(crownGrow[i]) * (1 + 0.55f * megaGlow), 1);
            }
            for (int i = 0; i < ground.Length; i++)
            {
                float k = Mathf.Clamp01(megaGlow * 1.5f - 0.18f * (i % 3));
                ground[i].rectTransform.localScale = new Vector3(1, Ease.OutBack(k) * (1 + 0.04f * Mathf.Sin(time * 9 + i)), 1);
            }
            // idle: now and then an icicle snaps and regrows
            snapTimer -= dt;
            if (snapTimer <= 0 && !dead && !fx.Cine.Active) { snapTimer = Random.Range(3.5f, 6.5f); Snap(Random.Range(0, 5), false); }

            megaGlow = Mathf.MoveTowards(megaGlow, 0, dt * 0.5f);
            castGlow = Mathf.MoveTowards(castGlow, 0, dt * 1.6f);
        }

        void Snap(int i, bool big)
        {
            if (crownGrow[i] < 0.5f) return;
            var at = CrownTip(i);
            crownGrow[i] = 0;
            var b = Fx.Shards(Frost, Glacier).Count(big ? 7 : 3); b.sizeMin = 8; b.sizeMax = big ? 20 : 14; b.speedMin = 150; b.speedMax = big ? 500 : 300; b.angle = 90; b.arc = 140;
            Fx.Emit(FxLayer.Impact, at, b);
            Fx.Glow(FxLayer.Impact, at, Frost, big ? 160 : 90, 0.18f, 2.2f);
        }

        public override void Telegraph(string kind, int target, bool locked)
        {
            bool aimed = kind != "sweep" && kind != "frost";
            if (locked && aimed && target >= 0 && target < 5)
            {
                float lx = Mathf.Clamp((HeroesFx.Card(target).x - 540) / 400f, -1, 1);
                lookWant = new Vector2(lx * 16, -9); leanWant = -lx * 3.5f;
            }
            else if (locked) { lookWant = new Vector2(0, -6); leanWant = 0; }
            else { lookWant = Vector2.zero; leanWant = 0; }
            eyePulse = locked ? 1 + 0.25f * Mathf.Sin(HeroesFx.Now * 12) : 1;
        }

        public override void MegaCharge(float charge, float cracks)
        {
            // BossStage calls this every frame while a mega is planned; a gap means a new mega just started (the same frame
            // BossStage stamps its name)
            if (time - megaSeen > 0.5f && painted && art.cutin != null) PlayCutin();
            megaSeen = time;
            megaGlow = Mathf.Max(megaGlow, 0.3f + 0.7f * charge);
        }

        public override void Hit(double d, bool big, int c)
        {
            base.Hit(d, big, c);
            bladeVel += big ? -240 : -70;
            if (big)
            {
                Snap(Random.Range(0, 5), true);
                var b = Fx.Shards(Frost, Glacier).Count(8); b.sizeMin = 10; b.sizeMax = 26;
                Fx.Emit(FxLayer.Impact, Centre + new Vector2(Random.Range(-90f, 90f), 40), b);
            }
        }

        void ShatterGround()
        {
            if (megaGlow < 0.2f) return;
            for (int i = 0; i < ground.Length; i++)
            {
                var b = Fx.Shards(Frost, Glacier).Count(5); b.sizeMin = 12; b.sizeMax = 28; b.angle = 90; b.arc = 120;
                Fx.Emit(FxLayer.Impact, BodyToPlay(new Vector2(GroundX[i], -230)), b);
            }
            megaGlow = 0;
        }

        public override void OnMegaBreak()
        {
            brokenUntil = time + BreakHold; SetBroken(true);   // before the impact frame BossStage takes next
            base.OnMegaBreak(); ShatterGround(); for (int i = 0; i < 5; i++) Snap(i, true);
        }

        public override void OnBreak()
        {
            base.OnBreak();
            ShatterGround();
            for (int i = 0; i < 5; i++) Snap(i, true);
            bladeVel -= 300;
        }

        public override float Die()
        {
            dead = true; SetBroken(true);   // before base.Die takes its impact frame
            if (breathPs != null) breathPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (flakePs != null) flakePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            for (int i = 0; i < 5; i++) Snap(i, true);
            var fl = new FxBurst { shape = FxShape.Flake, count = 50, speedMin = 200, speedMax = 900, sizeMin = 14, sizeMax = 32, lifeMin = 0.8f, lifeMax = 1.4f, drag = 0.05f, gravity = 300, spin = 360, radius = 120, intensity = 2f }.Cols(Frost, Glacier);
            Fx.Emit(FxLayer.Impact, Centre, fl);
            Fx.Ring(FxLayer.Impact, Centre, Frost, 80, 700, 0.6f, 2.5f);
            return base.Die();
        }

        public override void Enter()
        {
            base.Enter();
            dead = false;
            if (breathPs != null) breathPs.Play(true);
            if (flakePs != null) flakePs.Play(true);
            for (int i = 0; i < 5; i++) crownGrow[i] = 0;
            var fl = new FxBurst { shape = FxShape.Flake, count = 36, speedMin = 300, speedMax = 900, sizeMin = 12, sizeMax = 28, lifeMin = 0.6f, lifeMax = 1.1f, drag = 0.06f, gravity = 200, spin = 300, angle = 90, arc = 160, intensity = 2f }.Cols(Frost, Glacier);
            Fx.Emit(FxLayer.Impact, Centre + new Vector2(0, -Size * 0.4f), fl);
        }

        // ------------------------------------------------------------------ attacks

        public override float Attack(string kind, int target, bool sweep, bool mega)
        {
            if (target < 0 || target > 4) target = 2;
            // the rules send the Whiteout as kind "mega"; the mega flag alone can be stale (next plan), so dispatch on kind
            switch (kind)
            {
                case "mega": return Whiteout(target);
                case "frost": return FrostCast(sweep);
                case "slash": return Slash(target);
                case "sweep": return Sleet();
                default: return Lance(target);
            }
        }

        static float Lx(Vector2 at) => Mathf.Clamp((at.x - 540) / 400f, -1, 1);

        /// <summary>Thrown icicle: snaps the crown's middle spike, throws it flat and fast; shatters into shards.</summary>
        float Lance(int target)
        {
            float wind = 0.18f, travel = 0.16f, land = wind + travel;
            var at = HeroesFx.CardTop(target); float lx = Lx(at);
            look = lookWant = new Vector2(lx * 16, -9);
            Key(new BossPose { dy = 8, sy = -0.06f, dx = lx * 18, rot = -lx * 4 }, wind * 0.8f, wind * 0.2f + 0.05f, 0.35f);
            bladeTarget = 35; S.After(wind, () => bladeTarget = 0, true);
            S.After(wind * 0.4f, () => Snap(2, true), true);
            var from = CrownTip(2) + new Vector2(0, 30);
            var dir = (at - from).normalized; float h = 230;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90;
            var stop = at - dir * h * 0.42f;   // the tip, not the centre, lands on the card
            S.Sprite(FxLayer.Travel, icicleSp, from, new Vector2(36, h), Color.white, null, travel, (it, p) =>
            {
                it.rt.pivot = new Vector2(0.5f, 0.5f);
                it.rt.anchoredPosition = Vector2.Lerp(from, stop, p);
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }, wind, true);
            Fx.Bolt(FxLayer.Travel, from, at, Glacier, travel, 70, 0, null, FxShape.Glow, 2.2f, 6, wind, false, true);
            S.After(land, () =>
            {
                Land(at, 1);
                Fx.Ring(FxLayer.Impact, at, Frost, 30, 230, 0.3f, 2.5f, true);
                var sh = Fx.Shards(Frost, Glacier).Count(12); sh.angle = 90; sh.arc = 220; sh.sizeMin = 12; sh.sizeMax = 30;
                Fx.Emit(FxLayer.Impact, at, sh);
                Fx.Emit(FxLayer.Impact, at, Fx.Glints(Color.white, Frost).Count(5));
            }, true);
            return land;
        }

        /// <summary>Frost: the blade goes up, cold gathers and bursts outward. Crystals on cells are BoardLook's.</summary>
        float FrostCast(bool hitsRow)
        {
            float wind = 0.3f;
            Key(new BossPose { dy = 26, sy = 0.06f }, wind * 0.85f, 0.08f, 0.4f);
            bladeTarget = 150; S.After(wind + 0.15f, () => bladeTarget = 0, true);
            look = lookWant = new Vector2(0, 10);
            S.Group(FxLayer.Screen, Vector2.zero, wind, (it, p) => castGlow = Mathf.Max(castGlow, Ease.InQuad(p)), 0, true);
            var core = BodyToPlay((painted ? eyeAt : HelmAt) + new Vector2(0, 60));
            var m = Fx.Motes(Frost, Glacier).Count(24); m.inward = 320; m.lifeMin = m.lifeMax = wind; m.intensity = 2.4f;
            Fx.Emit(FxLayer.Impact, core, m);
            S.After(wind, () =>
            {
                castGlow = 1.3f;
                var c = BodyToPlay((painted ? handsAt : HelmAt + new Vector2(0, 40)));
                Fx.Ring(FxLayer.Impact, c, Frost, 60, 300, 0.45f, 2.5f, true);
                Fx.Ring(FxLayer.Impact, c, Glacier, 40, 240, 0.4f, 2f, true, 0.05f);
                Fx.Glow(FxLayer.Impact, c, Frost, 420, 0.35f, 2.3f);
                var fl = new FxBurst { shape = FxShape.Flake, count = 40, speedMin = 300, speedMax = 950, sizeMin = 14, sizeMax = 30, lifeMin = 0.6f, lifeMax = 1.1f, drag = 0.06f, gravity = 200, spin = 300, angle = 90, arc = 220, intensity = 2f }.Cols(Frost, Glacier);
                Fx.Emit(FxLayer.Impact, c, fl);
                S.Shake(3);
                if (!hitsRow) return;
                // the cold gust nicks every hero: a pale band over the row, a puff of flakes per card as the director staggers them
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(540, 520), new Vector2(1300, 320), Fx.Hdr(Frost, 0), FxMat.Add(1.6f), 0.45f,
                    (it, p) => it.img.color = Fx.Hdr(Frost, 0.5f * Ease.Bump(p, 0.2f)), 0, true);
                for (int s = 0; s < 5; s++)
                {
                    int k = s;
                    S.After(0.045f * s, () =>
                    {
                        var at = HeroesFx.CardTop(k);
                        Fx.Glow(FxLayer.Impact, at, Frost, 200, 0.18f, 2f);
                        var f = new FxBurst { shape = FxShape.Flake, count = 6, speedMin = 120, speedMax = 380, sizeMin = 10, sizeMax = 20, lifeMin = 0.4f, lifeMax = 0.7f, spin = 300, angle = -60, arc = 90, intensity = 2f }.Cols(Frost, Glacier);
                        Fx.Emit(FxLayer.Impact, at, f);
                    }, true);
                }
            }, true);
            return wind;
        }

        /// <summary>Slash: a blade arc forms above, then a heavy diagonal ice cut across the card that leaves a frozen streak.</summary>
        float Slash(int target)
        {
            float wind = 0.2f, land = 0.26f, cut = land - wind;
            var at = HeroesFx.Card(target) + new Vector2(0, 60); float lx = Lx(at);
            look = lookWant = new Vector2(lx * 16, -9);
            Key(new BossPose { dy = 22, sy = 0.04f, rot = 4 - lx * 3 }, wind, 0.01f, 0.08f);
            S.After(wind, () => Key(new BossPose { dy = -18, sy = -0.07f, dx = lx * 22, rot = -lx * 5 - 4 }, 0.05f, 0.08f, 0.35f), true);
            bladeTarget = 160;
            S.After(wind, () => { bladeTarget = -60; bladeVel -= 600; S.After(0.4f, () => bladeTarget = 0, true); }, true);
            // the blade arc forms above the boss and tilts toward the slot
            var arcAt = Centre + new Vector2(0, 330); float tilt = -lx * 25 - 20;
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Slash), arcAt, new Vector2(420, 170), Fx.Hdr(Frost, 0), FxMat.Add(2.4f), wind + 0.06f, (it, p) =>
            {
                float k = Mathf.Clamp01(it.age / wind), e = Ease.OutCubic(k);
                it.rt.localRotation = Quaternion.Euler(0, 0, tilt * e);
                it.rt.sizeDelta = new Vector2(420 * (0.6f + 0.4f * e), 170);
                it.img.color = Fx.Hdr(Frost, it.age <= wind ? e : 1 - Mathf.Clamp01((it.age - wind) / 0.06f));
            }, 0, true);
            // the cut: a streak runs top right to bottom left across the card in 60 ms, root trailing
            float angD = 235f; var dir = new Vector2(Mathf.Cos(angD * Mathf.Deg2Rad), Mathf.Sin(angD * Mathf.Deg2Rad));
            var start = at - dir * 300; float len = 600;
            for (int layer = 0; layer < 2; layer++)
            {
                bool glow = layer == 0; float w = glow ? 150 : 60;
                Color col = glow ? Glacier : Frost;
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), start, new Vector2(0, w), Fx.Hdr(col, 1), FxMat.Add(glow ? 2.2f : 3.8f), 0.4f, (it, p) =>
                {
                    float k = Ease.OutCubic(Mathf.Clamp01(it.age / cut)), l = len * k;
                    float fade = Mathf.Clamp01((it.age - 0.1f) / 0.3f);
                    it.rt.anchoredPosition = start + dir * l * 0.5f;
                    it.rt.localRotation = Quaternion.Euler(0, 0, angD + 180);   // root (fat end) at the leading edge, tail tapering back
                    it.rt.sizeDelta = new Vector2(l, w * (1 - fade * 0.7f));
                    it.img.color = Fx.Hdr(col, 1 - fade);
                }, wind, true);
            }
            S.After(land, () =>
            {
                Fx.Glow(FxLayer.Impact, at, Frost, 440, 0.2f, 3f);
                Fx.ImpactFrame(Ink, at, Glacier, new[] { fx.CardRect(target) }, 2);
                S.Shake(4, Vector2.down); S.HitStop(3);
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    var sh = Fx.Shards(Frost, Glacier).Count(8); sh.angle = sgn < 0 ? 235 : 55; sh.arc = 50; sh.sizeMin = 12; sh.sizeMax = 28;
                    Fx.Emit(FxLayer.Impact, at, sh);
                }
                // the frozen streak stays on the card a moment
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), at, new Vector2(len * 0.8f, 10), Fx.Hdr(Frost, 0.9f), FxMat.Add(2f), 0.8f, (it, p) =>
                {
                    it.rt.localRotation = Quaternion.Euler(0, 0, angD);
                    it.img.color = Fx.Hdr(Color.Lerp(Frost, Glacier, p), 0.9f * (1 - Ease.InQuad(p)));
                }, 0, true);
            }, true);
            return land;
        }

        /// <summary>Sweep: a wall of sleet crosses the hero row left to right; first contact on card 0 at the return time.</summary>
        float Sleet()
        {
            float rear = 0.22f, land = 0.38f, y = 470;
            Key(new BossPose { dy = 26, sy = 0.05f, rot = 5 }, rear, 0.04f, 0.4f);
            look = lookWant = new Vector2(-14, -6);
            bladeTarget = 120;
            S.After(rear, () => { bladeTarget = -90; S.After(0.35f, () => bladeTarget = 0, true); }, true);
            float speed = 800f / 0.18f;   // card 0 to card 4 in four 45 ms steps
            float X(float age) => 140 + speed * (age + rear - land);
            float life = 0.55f;
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(X(0), y), new Vector2(320, 580), Fx.Hdr(Glacier, 0.8f), FxMat.Add(2f), life, (it, p) =>
            {
                it.rt.anchoredPosition = new Vector2(X(it.age), y);
                it.img.color = Fx.Hdr(Glacier, 0.8f * (1 - Mathf.Clamp01((it.age - 0.36f) / 0.19f)));
            }, rear, true);
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(X(0), y), new Vector2(130, 500), Fx.Hdr(Frost, 0.9f), FxMat.Add(2.6f), life, (it, p) =>
            {
                it.rt.anchoredPosition = new Vector2(X(it.age) + 30, y);
                it.img.color = Fx.Hdr(Frost, 0.9f * (1 - Mathf.Clamp01((it.age - 0.36f) / 0.19f)));
            }, rear, true);
            for (int i = 0; i < 16; i++)
            {
                float ox = Random.Range(-150f, 70f), oy = Random.Range(-240f, 240f), jit = Random.Range(0f, 6.28f), len = Random.Range(70f, 130f);
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Streak), new Vector2(X(0) + ox, y + oy), new Vector2(len, 12), Fx.Hdr(Frost, 0.9f), FxMat.Add(2.4f), life, (it, p) =>
                {
                    it.rt.anchoredPosition = new Vector2(X(it.age) + ox, y + oy - 120 * it.age + 10 * Mathf.Sin(jit + it.age * 40));
                    it.rt.localRotation = Quaternion.Euler(0, 0, -20);
                    it.img.color = Fx.Hdr(Frost, 0.9f * (1 - Mathf.Clamp01((it.age - 0.36f) / 0.19f)));
                }, rear, true);
            }
            for (int s = 0; s < 5; s++)
            {
                int k = s;
                S.After(land + 0.045f * s, () =>
                {
                    var at = HeroesFx.CardTop(k);
                    Fx.Glow(FxLayer.Impact, at, Frost, 250, 0.18f, 2.4f);
                    var f = new FxBurst { shape = FxShape.Flake, count = 8, speedMin = 200, speedMax = 600, sizeMin = 10, sizeMax = 22, lifeMin = 0.4f, lifeMax = 0.7f, spin = 300, angle = -10, arc = 100, intensity = 2f }.Cols(Frost, Glacier);
                    Fx.Emit(FxLayer.Impact, at, f);
                    Fx.Emit(FxLayer.Impact, HeroesFx.Card(k) + new Vector2(0, -210), Fx.Smoke(new Color(0.75f, 0.88f, 1f, 0.3f)).Count(3));
                    if (k == 0) { S.HitStop(1); S.Shake(3, Vector2.right); }
                }, true);
            }
            return land;
        }

        /// <summary>Whiteout: a blizzard washes the screen white over the wind-up, then a giant lance with a frost wake.</summary>
        float Whiteout(int target)
        {
            float wind = 0.35f, travel = 0.15f, land = wind + travel;
            var at = HeroesFx.CardTop(target); float lx = Lx(at);
            look = lookWant = new Vector2(lx * 16, 4);
            Key(new BossPose { dy = 44, sy = 0.08f, rot = -lx * 3 }, wind * 0.9f, wind * 0.1f, 0.5f);
            S.After(wind, () => Key(new BossPose { dy = -22, sy = -0.08f, dx = lx * 22 }, 0.06f, 0.12f, 0.45f), true);
            bladeTarget = 175;
            S.After(wind, () => { bladeTarget = -30; bladeVel -= 500; S.After(0.5f, () => bladeTarget = 0, true); }, true);
            megaGlow = 1; castGlow = 1;
            Fx.Dim(FxLayer.Back, Color.black, 0.6f, 1.3f, 0.3f, 0.3f, true);
            // the whiteout wash: an alpha sheet (not a flash, so the impact frame keeps its flash budget)
            var white = Color.Lerp(Frost, Color.white, 0.45f);
            S.Sprite(FxLayer.Travel, null, S.size / 2, S.size * 1.3f, new Color(white.r, white.g, white.b, 0), FxMat.Alpha(), land + 0.45f, (it, p) =>
            {
                float t = it.age, a = t < wind ? 0.6f * Ease.InQuad(t / wind) : 0.6f * (1 - Ease.OutQuad((t - wind) / 0.6f));
                it.img.color = new Color(white.r, white.g, white.b, Mathf.Max(0, a));
            }, 0, true);
            for (int i = 0; i < 2; i++)
            {
                var bz = new FxBurst { shape = FxShape.Flake, rate = 150, duration = 0.7f, radius = 800, angle = -25, arc = 20, speedMin = 700, speedMax = 1300, sizeMin = 10, sizeMax = 26, lifeMin = 0.6f, lifeMax = 1.0f, stretch = true, stretchScale = 0.04f, spin = 200, intensity = 1.8f }.Cols(Color.white, Frost);
                Fx.Emit(FxLayer.Impact, new Vector2(400, i == 0 ? 800 : 1700), bz);
            }
            var m = Fx.Motes(Frost, Glacier).Count(30); m.inward = 520; m.lifeMin = m.lifeMax = wind;
            Fx.Emit(FxLayer.Impact, Centre, m);
            // the giant lance from above the helm
            var from = BodyToPlay((painted ? crownAt : HelmAt) + new Vector2(0, painted ? 60 : 220));
            var dir = (at - from).normalized; float h = 520;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90;
            var stop = at - dir * h * 0.42f;
            S.Sprite(FxLayer.Travel, icicleSp, from, new Vector2(96, h), Color.white, null, travel, (it, p) =>
            {
                it.rt.pivot = new Vector2(0.5f, 0.5f);
                it.rt.anchoredPosition = Vector2.Lerp(from, stop, Ease.InQuad(p) * 0.6f + p * 0.4f);
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }, wind, true);
            Fx.Bolt(FxLayer.Travel, from, at, Glacier, travel, 230, 0, null, FxShape.Glow, 2.2f, 10, wind, true, true);
            Fx.Bolt(FxLayer.Travel, from, at, Frost, travel, 90, 0, null, FxShape.Glow, 3.5f, 6, wind, true, true);
            S.After(land, () =>
            {
                Land(at, 2);
                Fx.ImpactFrame(Ink, at, Frost, new[] { fx.CardRect(target) }, 3, true);
                S.Shake(5, Vector2.down); S.HitStop(4); S.PostPulse(0.9f);
                Fx.Ring(FxLayer.Impact, at, Frost, 60, 480, 0.4f, 3f);
                Fx.Ring(FxLayer.Impact, at, Glacier, 40, 320, 0.35f, 2.5f, true, 0.04f);
                var sh = Fx.Shards(Frost, Glacier).Count(26); sh.angle = 90; sh.arc = 200;
                Fx.Emit(FxLayer.Impact, at, sh);
                var fl = new FxBurst { shape = FxShape.Flake, count = 40, speedMin = 300, speedMax = 1100, sizeMin = 14, sizeMax = 32, lifeMin = 0.6f, lifeMax = 1.2f, drag = 0.06f, gravity = 250, spin = 360, intensity = 2.2f }.Cols(Color.white, Frost);
                Fx.Emit(FxLayer.Impact, at, fl);
                Fx.Emit(FxLayer.Impact, at, Fx.Smoke(new Color(0.8f, 0.9f, 1f, 0.5f)).Count(6));
            }, true);
            return land;
        }
    }
}
