using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Bosses
{
    /// <summary>
    /// The Veil Tyrant (Sun). Art direction section 3: a robed sovereign behind a hanging veil of gold chains, only a
    /// crowned mask visible, a bitten gold halo and a rose eclipse corona behind it: Sun gone sour. Plum robe, tarnished
    /// gold, rose light. Strike: raises its sceptre and a gold judgment ray hits the card. Silence: the eyes narrow and a
    /// veil tendril reaches down and wraps the card (BossStage.Hush adds the ring and SILENCED). Drain: the corona inhales,
    /// gold threads reach every card and a pulse runs across the row (BossStage.DrainAll flies the bolts back). Mega (Void
    /// Verdict): the veil parts, a third eye opens, the corona opens into a black-gold void and fires a verdict beam.
    /// </summary>
    public sealed class VeilTyrant : BossView
    {
        public override string BossName => "The Veil Tyrant";

        static readonly Color Gold = new Color(0.851f, 0.663f, 0.243f);     // #d9a93e
        static readonly Color Rose = new Color(0.816f, 0.341f, 0.498f);     // #d0577f
        static readonly Color Plum = new Color(0.200f, 0.114f, 0.165f);     // #331d2a
        static readonly Color Umber = new Color(0.290f, 0.204f, 0.063f);    // #4a3410
        static readonly Color EyePink = new Color(1f, 0.604f, 0.753f);      // #ff9ac0
        static readonly Color GoldLit = new Color(1f, 0.86f, 0.55f);
        static Sprite robeSp, maskSp, haloSp, chainSp, sceptreSp;

        static readonly Vector2 MaskAt = new Vector2(0, 150), CoronaAt = new Vector2(0, 165), Grip = new Vector2(140, -40);
        static readonly float[] ChainX = { -120, -80, -40, 0, 40, 80, 120 };
        static readonly float[] ChainLen = { 280, 320, 345, 360, 345, 320, 280 };
        const float BarY = 105;

        Image robeFlash, maskFlash, sceptreFlash, coronaGlow, haloRim, voidDisc, voidRim, eyeL, eyeR, third;
        FlipGraphic[] voidWisps = System.Array.Empty<FlipGraphic>();
        RectTransform maskRt, haloRt, sceptreRt;
        readonly RectTransform[] chains = new RectTransform[7];
        float sceptreRot, sceptreTarget, sceptreVel;
        float chainSwing, chainVel, chainReach, veilOpen, veilWant;
        Vector2 look, lookWant; float lean, leanWant, eyePulse = 1, eyeNarrow = 1, eyeNarrowWant = 1;
        ParticleSystem dustPs; bool dead;
        /// <summary>Use the painted art from <see cref="HeroArtLibrary"/> when it is there. False forces the code-painted body
        /// (tests flip it for a fallback capture). Each slot is checked on its own, so a missing bg or cutin just drops that part.</summary>
        public static bool UseArt = true;

        // ------------------------------------------------------------------ painted art
        // The figure and break images are cut-outs drawn at artW x artH body px (VeilTyrantTuning), feet on the floor. Landmarks are normalized
        // image points (u from the left, v from the bottom) measured on the PNGs: the mask's eye line, the bitten halo's
        // centre, the crown tip and the hands (where the chains and padlocks gather). The break pose kneels, so it has its
        // own feet row and landmarks.
        // All the numbers (art size, image sizes, landmark pixels, feet rows, tint, break hold) live in VeilTyrantTuning.
        static Vector2 Px(Vector2 px, Vector2 img) => new Vector2(px.x / img.x, 1f - px.y / img.y);

        HeroArtLibrary.Entry art; bool painted, showBroken; float brokenUntil = -1, megaSeen = -9;
        RectTransform holder; Image figure, brokenImg, artFlash; RawImage bgImg;
        /// <summary>The daze stars circle the crown.</summary>
        protected override Vector2 HeadLocal => crownAt;
        Vector2 maskAt = MaskAt, coronaAt = CoronaAt, crownAt = new Vector2(0, 260), handsAt = new Vector2(0, -40);
        float eyeDx = 19;
        float megaGlow, coronaBoost, inhale, inhaleWant, voidOpen, voidWant, thirdOpen, thirdWant, flicker, coronaScale = 1, chimeTimer = 2f;

        protected override void Build()
        {
            if (robeSp == null) Paint();
            var k = Tuning<VeilTyrantTuning>.I;
            float figFeetV = 1f - k.figFeetRow / k.figImage.y, brkFeetV = 1f - k.brkFeetRow / k.brkImage.y;
            art = UseArt ? HeroArtLibrary.BossArt(BossName) : null;
            painted = art != null && art.figure != null;
            if (painted)
            {
                SetLandmarks(false);
                eyeDx = k.eyeDx;
                if (art.bg != null) BuildBg();
            }
            Part("Aura", FxTex.Get(FxShape.Glow), new Vector2(0, 20), new Vector2(760, 660), null, FxMat.Add(1.3f), null, Fx.Hdr(Color.Lerp(Plum, Rose, 0.35f), painted ? k.auraAlpha : 0.55f));
            Part("Shadow", FxTex.Get(FxShape.Glow), new Vector2(0, -272), new Vector2(500, 90), null, FxMat.Alpha(), null, new Color(0, 0, 0, 0.7f));
            coronaGlow = Part("Corona", FxTex.Get(FxShape.Glow), coronaAt, painted ? new Vector2(k.coronaSize, k.coronaSize) : new Vector2(620, 620), null, FxMat.Add(2.4f), null, Fx.Hdr(Rose, 0.8f));
            if (!painted) BuildVoid();
            if (!painted) BuildHalo();
            var robe = Part("Robe", robeSp, new Vector2(0, -52), new Vector2(380, 456));
            robeFlash = Part("RobeFlash", robeSp, new Vector2(0, -52), new Vector2(380, 456), null, FxMat.Silhouette(2f), null, new Color(1, 1, 1, 0));
            if (painted)
            {
                // the painted parts share one holder so they pose together; it is made after the aura and shadow so it draws over them
                var hg = new GameObject("Painted", typeof(RectTransform));
                holder = (RectTransform)hg.transform; holder.SetParent(body, false);
                holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0f); holder.pivot = new Vector2(0.5f, 0f);
                holder.sizeDelta = Vector2.zero; holder.anchoredPosition = k.figureOffset;
                robe.enabled = false; robeFlash.enabled = false;
                figure = Part("Figure", art.figure, Vector2.zero, new Vector2(k.artW, k.artH), new Vector2(0.5f, figFeetV), null, holder);
                DazeVeil(figure);   // greys the figure while dazed (BossView)
                if (art.broken != null && BreakArt)   // the daze replaced the crack pose (fight screen B); the file stays
                {
                    brokenImg = Part("Broken", art.broken, Vector2.zero, new Vector2(k.artW, k.artH), new Vector2(0.5f, brkFeetV), null, holder);
                    brokenImg.enabled = false;
                }
                artFlash = Part("FigureFlash", art.figure, Vector2.zero, new Vector2(k.artW, k.artH), new Vector2(0.5f, figFeetV), FxMat.Silhouette(2f), holder, new Color(1, 1, 1, 0));
                BuildHalo();
                BuildVoid();
            }

            var mask = Part("Mask", maskSp, maskAt, new Vector2(150, 188));
            maskRt = mask.rectTransform;
            maskFlash = Part("MaskFlash", maskSp, Vector2.zero, new Vector2(150, 188), null, FxMat.Silhouette(2f), maskRt, new Color(1, 1, 1, 0));
            // the code mask is replaced by the painting, but the glowing eyes stay as children of its transform
            if (painted) { mask.enabled = false; maskFlash.enabled = false; }
            var eyeSize = painted ? k.eyeSize : new Vector2(46, 22);
            eyeL = Part("EyeL", FxTex.Get(FxShape.Glow), new Vector2(-eyeDx, painted ? 0 : -5), eyeSize, null, FxMat.Add(3.2f), maskRt, Fx.Hdr(EyePink, 1));
            eyeR = Part("EyeR", FxTex.Get(FxShape.Glow), new Vector2(eyeDx, painted ? 0 : -5), eyeSize, null, FxMat.Add(3.2f), maskRt, Fx.Hdr(EyePink, 1));
            third = Part("ThirdEye", FxTex.Get(FxShape.Glow), painted ? k.thirdEyeAt : new Vector2(0, 17), painted ? k.thirdEyeSize : new Vector2(40, 26), null, FxMat.Add(4f), maskRt, Fx.Hdr(GoldLit, 1));
            third.rectTransform.localScale = new Vector3(1, 0, 1);

            // the veil: chains hang from a bar across the lower mask, so only the crowned brow and eyes show
            // (painted: the figure already wears its chains, so the code chains and sceptre only keep their transforms)
            for (int i = 0; i < chains.Length; i++)
            {
                var c = Part("Chain", chainSp, new Vector2(ChainX[i], BarY), new Vector2(28, ChainLen[i]), new Vector2(0.5f, 1f));
                chains[i] = c.rectTransform;
                if (painted) c.enabled = false;
            }
            var sc = Part("Sceptre", sceptreSp, Grip, new Vector2(72, 360), new Vector2(0.5f, 0.4f));
            sceptreRt = sc.rectTransform;
            sceptreFlash = Part("SceptreFlash", sceptreSp, Vector2.zero, new Vector2(72, 360), null, FxMat.Silhouette(2f), sceptreRt, new Color(1, 1, 1, 0));
            if (painted) { sc.enabled = false; sceptreFlash.enabled = false; }
            if (painted) Targets = new[] { figure.rectTransform };
            else
            {
                var tg = new System.Collections.Generic.List<RectTransform> { robe.rectTransform, maskRt, sceptreRt, haloRt }; tg.AddRange(chains);
                Targets = tg.ToArray();
            }

            // gold dust drifts up through the corona
            var dust = Fx.Embers(GoldLit, Gold); dust.rate = 3f; dust.radius = painted ? k.dustRadius : 160; dust.speedMin = 10; dust.speedMax = 40; dust.gravity = -40; dust.sizeMin = 5; dust.sizeMax = 10;
            dust.lifeMin = 2f; dust.lifeMax = 3f; dust.intensity = 2f;
            dustPs = Fx.Attach(body, new Vector2(0, Size / 2 + coronaAt.y), dust, 2);
            UsePoses(holder, new Vector2(0, -Size / 2), k.artH / k.figImage.y, figure, artFlash);
        }

        void BuildVoid()
        {
            float d = painted ? Tuning<VeilTyrantTuning>.I.voidSize : 340;
            voidDisc = Part("Void", FxTex.Get(FxShape.Dot), coronaAt, new Vector2(d, d), null, FxMat.Alpha(), null, new Color(0.02f, 0.01f, 0.02f, 0));
            // shadow licks out round it while it is open: wisps with their feet on its edge and their tips outward. They are parts
            // of the disc, so they open and move with it
            var tk = Tuning<VeilTyrantTuning>.I; int n = Mathf.Max(0, tk.voidWisps); voidWisps = new FlipGraphic[n];
            for (int i = 0; i < n; i++)
            {
                float a = 360f * i / n + 12 * (i % 2); var w = Abilities.ElementFx.Part(voidDisc.rectTransform, "flip-shadow-wisp", d * tk.voidWisp.x * (i % 2 == 0 ? 1 : 0.8f), tk.voidWisp.z);
                voidWisps[i] = w; if (w == null) continue;
                var rt = w.rectTransform; rt.pivot = new Vector2(0.5f, 0.1f); rt.localRotation = Quaternion.Euler(0, 0, a - 90);
                rt.anchoredPosition = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * d * tk.voidWisp.y;
                rt.localScale = new Vector3(i % 2 == 0 ? 1 : -1, 1, 1); w.gameObject.SetActive(false);
            }
            voidRim = Part("VoidRim", FxTex.Get(FxShape.RingThin), coronaAt, new Vector2(d + 20, d + 20), null, FxMat.Add(3f), null, Fx.Hdr(Gold, 0));
        }

        void BuildHalo()
        {
            // painted: the bitten halo is in the figure, so this sprite is hidden and only its additive rim (it spins and pulses)
            // is kept, sized to the painted halo
            var k = Tuning<VeilTyrantTuning>.I;
            var halo = Part("Halo", haloSp, coronaAt, painted ? new Vector2(k.haloSize, k.haloSize) : new Vector2(330, 330));
            haloRt = halo.rectTransform; halo.enabled = !painted;
            float r = painted ? k.haloRimSize : 370;
            haloRim = Part("HaloRim", FxTex.Get(FxShape.Ring), Vector2.zero, new Vector2(r, r), null, FxMat.Add(2f), haloRt, Fx.Hdr(Rose, painted ? k.haloRimCalm : 0.6f));
        }

        /// <summary>How far the mask of the painted pose that shows is from the standing figure's, body px. The corona, the void and the halo go with it.</summary>
        Vector2 Moved => PoseMoved ? EyeLocal - maskAt : Vector2.zero;

        /// <summary>True when the painted figure replaces the code body (art found and <see cref="UseArt"/> on).</summary>
        public bool Painted => painted;

        /// <summary>Body px (from the body centre) of a normalized point on a painted pose whose feet row is <paramref name="feetV"/>.</summary>
        static Vector2 ArtAtV(VeilTyrantTuning k, Vector2 uv, float feetV, float size) => new Vector2((uv.x - 0.5f) * k.artW, -size / 2 + (uv.y - feetV) * k.artH) + k.figureOffset;

        void SetLandmarks(bool broken)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            float feetV = broken ? 1f - k.brkFeetRow / k.brkImage.y : 1f - k.figFeetRow / k.figImage.y;
            maskAt = ArtAtV(k, broken ? Px(k.brkEye, k.brkImage) : Px(k.figEye, k.figImage), feetV, Size);
            coronaAt = ArtAtV(k, broken ? Px(k.brkHalo, k.brkImage) : Px(k.figHalo, k.figImage), feetV, Size);
            crownAt = ArtAtV(k, broken ? Px(k.brkCrown, k.brkImage) : Px(k.figCrown, k.figImage), feetV, Size);
            handsAt = ArtAtV(k, broken ? Px(k.brkHands, k.brkImage) : Px(k.figHands, k.figImage), feetV, Size);
        }

        /// <summary>The -bg hall behind the boss, cropped to the boss panel (1000x700 play px centred 65 px above the boss
        /// centre) by uvRect so the floor meets the boss's feet, and tinted darker.</summary>
        void BuildBg()
        {
            var k = Tuning<VeilTyrantTuning>.I;
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(root, false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = k.bgSize; rt.anchoredPosition = k.bgOffset;
            bgImg = go.GetComponent<RawImage>(); bgImg.raycastTarget = false;
            var tex = art.bg.texture; var tr = art.bg.textureRect;
            bgImg.texture = tex;
            // 1000 px wide shows the whole width (1024); 700 px tall is 717 of 1536 rows. Rows 383..1100 from the top: the arches
            // and the sun disc's lower edge up top, the dark floor at the bottom where the feet stand.
            float h = k.bgSize.y / (k.bgSize.x * tr.height / tr.width);
            float y0 = 1f - k.bgBottomRow / k.bgImageRows;
            bgImg.uvRect = new Rect(tr.x / tex.width, tr.y / tex.height + y0 * tr.height / tex.height, tr.width / tex.width, h * tr.height / tex.height);
            bgImg.color = k.bgTint;
            AddBackdropShade(rt);
        }

        /// <summary>Shows the break pose (or the standing figure) at once, moving the eyes, corona and crown to its landmarks.
        /// Instant, so an impact frame taken on the same frame silhouettes the right pose.</summary>
        void SetBroken(bool on)
        {
            if (!painted || brokenImg == null || showBroken == on) return;
            var k = Tuning<VeilTyrantTuning>.I;
            showBroken = on;
            figure.enabled = !on; brokenImg.enabled = on;
            artFlash.sprite = on ? art.broken : art.figure;
            artFlash.rectTransform.pivot = new Vector2(0.5f, on ? 1f - k.brkFeetRow / k.brkImage.y : 1f - k.figFeetRow / k.figImage.y);
            Targets = new[] { (on ? brokenImg : figure).rectTransform };
            SetLandmarks(on);
            var up = new Vector2(0, Size / 2);
            coronaGlow.rectTransform.anchoredPosition = coronaAt + up;
            voidDisc.rectTransform.anchoredPosition = coronaAt + up; voidRim.rectTransform.anchoredPosition = coronaAt + up;
            // the cracked mask keeps one lit eye
            eyeL.enabled = !on; eyeR.rectTransform.anchoredPosition = new Vector2(on ? 0 : eyeDx, 0);
            flash = Mathf.Max(flash, 0.7f);   // a white pop hides the swap
        }

        /// <summary>The -cutin painting as a 0.6 s letterbox band over the boss panel when a mega starts charging: it snaps open,
        /// pans a little, and closes, cropped (not squashed) by uvRect around the glowing eye. The mega name stamp draws over it.</summary>
        void PlayCutin()
        {
            var k = Tuning<VeilTyrantTuning>.I;
            float life = k.cutinLife, full = k.cutinHeight, w = k.cutinWidth;
            var sp = art.cutin; var tex = sp.texture; var tr = sp.textureRect;
            float imgH = w * tr.height / tr.width;                 // 720 px tall at full width
            float eyeV = 1f - k.cutinEyeRow / k.cutinImageRows;                  // the bright eye, from the bottom
            var grp = S.Group(FxLayer.CineFront, new Vector2(540, Centre.y + k.cutinRise), life, null, 0, true);
            var go = new GameObject("VeilCutin", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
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
                float open = t < k.cutinOpen ? Ease.OutCubic(t / k.cutinOpen) : t > life - k.cutinClose ? 1 - Ease.InQuad((t - (life - k.cutinClose)) / k.cutinClose) : 1;
                float h = full * open;
                rt.sizeDelta = new Vector2(w, h);
                float uw = k.cutinCropW, uh = h / imgH * uw, ux = k.cutinPanFrom - k.cutinPanBy * p;   // slow pan to the left, keeping the eye in frame
                float uy = Mathf.Clamp(eyeV - uh / 2, 0, 1 - uh);
                ri.uvRect = new Rect((tr.x + ux * tr.width) / tex.width, (tr.y + uy * tr.height) / tex.height, uw * tr.width / tex.width, uh * tr.height / tex.height);
                var edgeCol = Fx.Hdr(Color.Lerp(Rose, Color.white, k.cutinEdgeWhite), open > 0.02f ? k.cutinEdgeAlpha : 0);
                top.rectTransform.sizeDelta = bot.rectTransform.sizeDelta = new Vector2(w, k.cutinEdge);
                top.rectTransform.anchoredPosition = new Vector2(0, h / 2 + k.cutinEdge / 2); bot.rectTransform.anchoredPosition = new Vector2(0, -h / 2 - k.cutinEdge / 2);
                top.color = bot.color = edgeCol;
                prt.sizeDelta = new Vector2(w, h);
                pim.color = Fx.Hdr(k.cutinFlash, k.cutinFlashAlpha * (1 - Mathf.Clamp01(t / k.cutinFlashFade)));
            };
        }

        // ------------------------------------------------------------------ painting (once per run)

        static void Paint()
        {
            // robe: tall plum robe with sleeves, gold hem, a gold seam down the front and a gold gorget
            var rp = new BossPaint(300, 360);
            Vector2[] robe =
            {
                new Vector2(-0.2f, 0.86f), new Vector2(0.2f, 0.86f), new Vector2(0.42f, 0.72f), new Vector2(0.5f, 0.3f), new Vector2(0.6f, -0.4f),
                new Vector2(0.78f, -0.98f), new Vector2(-0.78f, -0.98f), new Vector2(-0.6f, -0.4f), new Vector2(-0.5f, 0.3f), new Vector2(-0.42f, 0.72f),
            };
            rp.Fill(p =>
            {
                float d = BossPaint.Poly(p, robe);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(0.4f, 0.62f), new Vector2(0.62f, -0.02f), 0.13f, 0.17f), 0.05f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(-0.4f, 0.62f), new Vector2(-0.58f, 0.0f), 0.13f, 0.17f), 0.05f);
                return d;
            }, (p, d, n) =>
            {
                float fold = Mathf.Sin(p.x * 10f + BossPaint.Fbm(p * 3, 3, 3) * 3f) * 0.5f + 0.5f;
                var c = BossPaint.Lit(Plum, fold * 0.7f, d, n, 0.08f, Rose * 0.85f, 0.014f);
                bool hem = p.y < -0.86f + 0.02f * Mathf.Sin(p.x * 30);
                bool seam = Mathf.Abs(p.x) < 0.03f && p.y < 0.7f;
                bool cuff = ((p - new Vector2(0.62f, -0.02f)).magnitude < 0.2f || (p - new Vector2(-0.58f, 0f)).magnitude < 0.2f) && p.y < 0.08f;
                if (hem || seam || cuff)
                {
                    c = BossPaint.Lit(Gold, BossPaint.Fbm(p * 14, 3, 11), d, n, 0.04f, GoldLit, 0.012f);
                    if (BossPaint.Fbm(p * 10, 3, 17) > 0.62f) c = Color.Lerp(c, Umber, 0.5f);   // tarnish
                }
                return c;
            });
            rp.Fill(p => BossPaint.Ellipse(p, new Vector2(0, 0.8f), new Vector2(0.34f, 0.12f)), (p, d, n) =>
            {
                var c = BossPaint.Lit(Gold, BossPaint.Fbm(p * 12, 3, 21), d, n, 0.05f, GoldLit, 0.014f);
                if (Mathf.Abs(Mathf.Sin(p.x * 40)) < 0.15f) c *= 0.7f;   // engraved ribs
                c.a = 1; return c;
            });
            robeSp = rp.ToSprite("veil_robe", new Vector2(0.5f, 0.5f));

            // mask: an oval tarnished-gold face with a five-point crown, slit eyes and a lidded eye on the brow
            var mp = new BossPaint(160, 200);
            mp.Fill(p =>
            {
                float d = BossPaint.Ellipse(p, new Vector2(0, -0.2f), new Vector2(0.5f, 0.62f));
                d = BossPaint.Union(d, BossPaint.Box(p, new Vector2(0, 0.38f), new Vector2(0.52f, 0.09f), 0.03f));
                for (int i = -2; i <= 2; i++)
                {
                    float x = i * 0.21f, h = 0.5f - Mathf.Abs(i) * 0.1f;
                    d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(x - 0.09f, 0.42f), new Vector2(x + 0.09f, 0.42f), new Vector2(x, 0.42f + h) }));
                }
                return d;
            }, (p, d, n) =>
            {
                var c = BossPaint.Lit(Gold, BossPaint.Fbm(p * 8, 3, 31), d, n, 0.09f, GoldLit, 0.02f);
                float t = BossPaint.Fbm(p * 7, 4, 37);
                if (t > 0.6f) c = Color.Lerp(c, Umber, Mathf.Clamp01((t - 0.6f) * 5) * 0.6f);
                if (p.y > 0.3f && p.y < 0.46f) c = Color.Lerp(c, Rose, 0.25f);   // the crown band carries the corona's rose
                return c;
            }, 0.012f);
            Color hole = new Color(0.06f, 0.02f, 0.04f);
            mp.Fill(p => BossPaint.Union(BossPaint.Ellipse(p, new Vector2(-0.2f, -0.05f), new Vector2(0.14f, 0.045f)), BossPaint.Ellipse(p, new Vector2(0.2f, -0.05f), new Vector2(0.14f, 0.045f))),
                (p, d, n) => hole, 0.012f);
            mp.Fill(p => BossPaint.Ellipse(p, new Vector2(0, 0.18f), new Vector2(0.11f, 0.06f)), (p, d, n) =>
                d > -0.02f ? BossPaint.Lit(Umber, 0.5f, d, n, 0.03f, GoldLit, 0.012f) : hole, 0.01f);
            maskSp = mp.ToSprite("veil_mask", new Vector2(0.5f, 0.5f));

            // halo: a gold ring of short rays with a bite taken out of it
            var hp = new BossPaint(256, 256);
            var rays = new Vector2[12][];
            for (int i = 0; i < 12; i++)
            {
                var dir = BossPaint.Rot(Vector2.up, i * 30f); var side = BossPaint.Rot(Vector2.right, i * 30f);
                rays[i] = new[] { dir * 0.82f - side * 0.06f, dir * 0.82f + side * 0.06f, dir * 0.98f };
            }
            hp.Fill(p =>
            {
                float d = Mathf.Abs(BossPaint.Circle(p, Vector2.zero, 0.78f)) - 0.07f;
                for (int i = 0; i < 12; i++) d = BossPaint.Union(d, BossPaint.Poly(p, rays[i]));
                return BossPaint.Sub(d, BossPaint.Circle(p, new Vector2(0.6f, 0.55f), 0.36f));
            }, (p, d, n) =>
            {
                var c = BossPaint.Lit(Gold, BossPaint.Fbm(p * 10, 3, 41), d, n, 0.04f, Color.Lerp(GoldLit, Color.white, 0.4f), 0.015f);
                if (BossPaint.Fbm(p * 9, 3, 43) > 0.63f) c = Color.Lerp(c, Umber, 0.5f);
                return c;
            }, 0.01f);
            haloSp = hp.ToSprite("veil_halo", new Vector2(0.5f, 0.5f));

            // chain: alternating face-on and edge-on links ending in a rose-tipped spike
            var cp = new BossPaint(40, 320);
            cp.Fill(p =>
            {
                float d = BossPaint.Poly(p, new[] { new Vector2(-0.07f, -0.82f), new Vector2(0.07f, -0.82f), new Vector2(0f, -0.99f) });
                for (int i = 0; i < 15; i++)
                {
                    float y = 0.93f - i * 0.12f;
                    float l = (i & 1) == 0 ? Mathf.Abs(BossPaint.Ellipse(p, new Vector2(0, y), new Vector2(0.085f, 0.075f))) - 0.02f
                                           : BossPaint.Box(p, new Vector2(0, y), new Vector2(0.022f, 0.08f), 0.02f);
                    d = BossPaint.Union(d, l);
                }
                return d;
            }, (p, d, n) => p.y < -0.8f ? BossPaint.Lit(Rose, 0.6f, d, n, 0.03f, EyePink, 0.012f) : BossPaint.Lit(Gold, BossPaint.Fbm(p * 20, 2, 51), d, n, 0.03f, GoldLit, 0.01f), 0.01f);
            chainSp = cp.ToSprite("veil_chain", new Vector2(0.5f, 1f));

            // sceptre: a gold shaft topped by a bitten sun with a rose gem
            var sp = new BossPaint(80, 400);
            sp.Fill(p =>
            {
                float d = BossPaint.Box(p, new Vector2(0, -0.1f), new Vector2(0.028f, 0.78f), 0.02f);
                d = BossPaint.Union(d, BossPaint.Box(p, new Vector2(0, 0.6f), new Vector2(0.06f, 0.025f), 0.02f));
                d = BossPaint.Union(d, BossPaint.Box(p, new Vector2(0, -0.2f), new Vector2(0.05f, 0.02f), 0.015f));
                d = BossPaint.Union(d, BossPaint.Circle(p, new Vector2(0, -0.9f), 0.045f));
                d = BossPaint.Union(d, BossPaint.Sub(BossPaint.Circle(p, new Vector2(0, 0.83f), 0.16f), BossPaint.Circle(p, new Vector2(0.09f, 0.9f), 0.1f)));
                return d;
            }, (p, d, n) => BossPaint.Lit(Gold, BossPaint.Fbm(p * 16, 3, 61), d, n, 0.03f, GoldLit, 0.012f), 0.008f);
            sp.Fill(p => BossPaint.Circle(p, new Vector2(-0.03f, 0.8f), 0.055f), (p, d, n) =>
            {
                var c = Color.Lerp(Rose, EyePink, Mathf.Clamp01(Vector2.Dot(n, new Vector2(-0.55f, 0.83f)) * Mathf.Clamp01(1 + d / 0.03f)));
                c.a = 1; return c;
            }, 0.008f);
            sceptreSp = sp.ToSprite("veil_sceptre", new Vector2(0.5f, 0.4f));
        }

        // ------------------------------------------------------------------ motion

        Vector2 PartToPlay(RectTransform rt, Vector2 local) => S.Layer(FxLayer.Impact).InverseTransformPoint(rt.TransformPoint(local));
        Vector2 Orb => painted ? BodyToPlay(crownAt + new Vector2(0, Tuning<VeilTyrantTuning>.I.orbRise)) : PartToPlay(sceptreRt, new Vector2(0, 184));
        Vector2 CoronaPlay => BodyToPlay(coronaAt + Moved);

        protected override BossPose Idle(float t)
        {
            var p = base.Idle(t);
            p.rot += lean; p.dx -= lean * 3f;
            return p;
        }

        protected override void TickParts(float dt)
        {
            var tk = Tuning<VeilTyrantTuning>.I;
            float idle = 3f * Mathf.Sin(time * 0.9f);
            sceptreVel += ((sceptreTarget + idle) - sceptreRot) * 200f * dt - sceptreVel * 20f * dt;
            sceptreRot += sceptreVel * dt;
            sceptreRt.localRotation = Quaternion.Euler(0, 0, sceptreRot);

            float ex = 1 - Mathf.Exp(-dt * 8);
            look = Vector2.Lerp(look, lookWant, ex);
            lean = Mathf.Lerp(lean, leanWant, 1 - Mathf.Exp(-dt * 5));
            veilOpen = Mathf.Lerp(veilOpen, veilWant, 1 - Mathf.Exp(-dt * 10));
            eyeNarrow = Mathf.Lerp(eyeNarrow, eyeNarrowWant, 1 - Mathf.Exp(-dt * 18));
            inhale = Mathf.Lerp(inhale, inhaleWant, 1 - Mathf.Exp(-dt * 9));
            voidOpen = Mathf.Lerp(voidOpen, voidWant, 1 - Mathf.Exp(-dt * 7));
            thirdOpen = Mathf.Lerp(thirdOpen, showBroken ? 0 : Mathf.Max(thirdWant, megaGlow * 0.35f), 1 - Mathf.Exp(-dt * 10));
            // the painted eyes are small slits, so the glance moves the glow less there
            maskRt.anchoredPosition = maskAt + Moved + new Vector2(0, Size / 2) + (painted ? look * tk.lookScale : look);
            maskRt.localRotation = painted ? Quaternion.identity : Quaternion.Euler(0, 0, -look.x * 0.5f);

            // chains sway and jangle; the veil parts outward and the side facing a silenced card reaches toward it
            chainVel += -chainSwing * 90f * dt - chainVel * 6f * dt; chainSwing += chainVel * dt;
            for (int i = 0; i < chains.Length; i++)
            {
                float side = Mathf.Sign(ChainX[i] + 0.01f) * (i == 3 ? 0 : 1);
                float reach = chainReach * (Mathf.Sign(chainReach) == side ? 1 : 0.3f);
                float rot = 2.5f * Mathf.Sin(time * 1.3f + i * 0.7f) + chainSwing * (1 + 0.3f * (i % 3)) + side * veilOpen * 12f + reach * 14f;
                chains[i].localRotation = Quaternion.Euler(0, 0, rot);
                chains[i].anchoredPosition = new Vector2(ChainX[i] + side * veilOpen * 70f + look.x * 0.6f, BarY + Size / 2 + look.y * 0.6f);
            }

            var fc = new Color(1, 1, 1, flash * 0.8f);
            robeFlash.color = fc; maskFlash.color = fc; sceptreFlash.color = fc;
            if (painted) { artFlash.color = fc; SetBroken(dead || time < brokenUntil); }
            float pulse = 0.85f + 0.15f * Mathf.Sin(time * 2f);
            float fl = flicker > 0 ? (Mathf.Sin(time * 70f) > 0 ? 0.3f : 1f) : 1f;
            coronaGlow.color = Fx.Hdr(Rose, (0.7f + 0.6f * megaGlow + 0.8f * coronaBoost) * pulse * fl * (0.25f + 0.75f * Lit));
            float cs = coronaScale * (1 + 0.45f * megaGlow + 0.25f * coronaBoost - 0.22f * inhale);
            coronaGlow.rectTransform.localScale = Vector3.one * cs;
            haloRt.localScale = Vector3.one * coronaScale * (1 + 0.2f * megaGlow - 0.1f * inhale);
            haloRt.anchoredPosition = coronaAt + Moved + new Vector2(0, Size / 2) + look * 0.5f;
            if (Posed) coronaGlow.rectTransform.anchoredPosition = voidDisc.rectTransform.anchoredPosition = voidRim.rectTransform.anchoredPosition = coronaAt + Moved + new Vector2(0, Size / 2);
            haloRt.localRotation = Quaternion.Euler(0, 0, time * 6f + 30f * megaGlow * Mathf.Sin(time * 3f));
            // painted: the art has its own halo, so the code rim only rises with the mega glow and corona beats
            haloRim.color = Fx.Hdr(Rose, ((painted ? tk.haloRimIdle : 0.5f) + 0.7f * megaGlow + 0.6f * coronaBoost) * fl * Lit);
            voidDisc.color = new Color(0.02f, 0.01f, 0.02f, (painted ? tk.voidAlpha : 0.92f) * voidOpen);   // painted: it sits over the face, so it stays see-through
            voidDisc.rectTransform.localScale = Vector3.one * (0.2f + 0.9f * voidOpen);
            for (int i = 0; i < voidWisps.Length; i++)
            {
                var w = voidWisps[i]; if (w == null) continue;
                bool on = voidOpen > 0.03f; if (w.gameObject.activeSelf != on) w.gameObject.SetActive(on);
                if (!on) continue;
                w.Show(time * (1 + 0.07f * (i % 3)) + i * 0.37f);   // each starts elsewhere in the loop and runs at its own speed
                w.color = new Color(tk.voidWispTint.r, tk.voidWispTint.g, tk.voidWispTint.b, tk.voidWispTint.a * voidOpen * (w.Still ? 1 : 0.85f + 0.15f * Mathf.Sin(time * 5 + i)));
            }
            voidRim.color = Fx.Hdr(Gold, 1.2f * voidOpen);
            voidRim.rectTransform.localScale = Vector3.one * (0.25f + 0.95f * voidOpen) * (1 + 0.03f * Mathf.Sin(time * 20));

            var eyeCol = Fx.Hdr(EyePink, (0.85f + 0.15f * Mathf.Sin(time * 2.6f) + 0.5f * megaGlow) * LifeGlow * Lit);   // LifeGlow: the slow pulse of fight screen B
            eyeL.color = eyeCol; eyeR.color = eyeCol;
            var es = new Vector3(eyePulse * (1 + 0.2f * (1 - eyeNarrow)), eyePulse * eyeNarrow, 1);
            eyeL.rectTransform.localScale = es; eyeR.rectTransform.localScale = es;
            third.rectTransform.localScale = new Vector3(1 + 0.3f * thirdOpen, thirdOpen * 1.3f, 1);
            third.color = Fx.Hdr(GoldLit, (0.6f + 0.6f * thirdOpen) * Lit);

            // idle chime: a glint runs down one chain now and then
            chimeTimer -= dt;
            if (chimeTimer <= 0 && !dead && !fx.Cine.Active)
            {
                chimeTimer = Random.Range(1.6f, 3.2f);
                int i = Random.Range(0, chains.Length);
                var g = Fx.Glints(Color.white, GoldLit).Count(1); g.sizeMin = 26; g.sizeMax = 40; g.speedMax = 20;
                // painted: a glint somewhere on the hanging chains of the figure
                var at = painted ? BodyToPlay(TipOr(handsAt) + new Vector2(Random.Range(-60f, 60f), -Random.Range(0f, 200f)))
                                 : PartToPlay(chains[i], new Vector2(0, -Random.Range(60f, ChainLen[i] - 40)));
                Fx.Emit(FxLayer.Impact, at, g);
            }

            megaGlow = Mathf.MoveTowards(megaGlow, 0, dt * 0.5f);
            coronaBoost = Mathf.MoveTowards(coronaBoost, 0, dt * 2.5f);
            flicker = Mathf.MoveTowards(flicker, 0, dt);
            coronaScale = Mathf.MoveTowards(coronaScale, 1, dt * 1.5f);
        }

        public override void Telegraph(string kind, int target, bool locked)
        {
            bool aimed = kind != "drain";
            if (locked && aimed && target >= 0 && target < 5)
            {
                float lx = Mathf.Clamp((HeroesFx.Card(target).x - 540) / 400f, -1, 1);
                lookWant = new Vector2(lx * 16, -9); leanWant = -lx * 3f;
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

        /// <summary>The robe swings under a crown that stays nearly still: a turn about the feet, with the feet carried the other way.</summary>
        protected override BossPose PlainPose(PlainHitTuning k, float t, float side)
        {
            float s = side * Mathf.Sin(t * k.swayBeat.x * 2 * Mathf.PI) * Mathf.Exp(-t * k.swayBeat.y), a = s * k.swayDegrees;
            return new BossPose { rot = a, sx = Mathf.Abs(s) * k.swayFlare, dx = a * Mathf.Deg2Rad * (Size / 2 + HeadLocal.y) * k.swayCrown };
        }

        public override void Hit(double d, bool big, int c)
        {
            base.Hit(d, big, c);
            chainVel += (Random.value < 0.5f ? -1 : 1) * (big ? 60 : 20);
            sceptreVel += big ? -200 : -60;
            if (big)
            {
                var g = Fx.Glints(Color.white, GoldLit).Count(4);
                Fx.Emit(FxLayer.Impact, BodyToPlay(new Vector2(Random.Range(-100f, 100f), -20)), g);
            }
        }

        protected override void BrokenPose(float hold) { brokenUntil = time + hold; SetBroken(true); }
        public override void OnMegaBreak()
        {
            brokenUntil = time + Tuning<VeilTyrantTuning>.I.breakHold; SetBroken(true);   // before the impact frame BossStage takes next
            base.OnMegaBreak();
            if (EndingsEnabled)
            {
                voidWant = thirdWant = veilWant = megaGlow = 0;
                UndoLatch();
                return;
            }
            voidWant = 0; thirdWant = 0; veilWant = 0; megaGlow = 0; flicker = 0.6f;
            var b = Fx.Shards(Gold, Rose).Count(12); b.radius = 140;
            Fx.Emit(FxLayer.Impact, CoronaPlay, b);
        }

        void UndoLatch()
        {
            var k = Tuning<HitFeelTuning>.I;
            float life = k.Duration(k.cancelSeconds);
            Vector2 at = Hands;
            if (lockShackleSp == null) PaintAttack();
            Vector2 top = at + Vector2.up * k.latchOpening;
            var mat = FxMat.Alpha(1f);
            var shackle = S.Sprite(FxLayer.Impact, lockShackleSp, top, Vector2.one * k.latchShackleSize, Color.white, mat, life,
                (it, u) =>
                {
                    if (Calm) return;
                    float open = Ease.OutCubic(u);
                    it.rt.anchoredPosition = top + Vector2.up * k.latchOpening * open;
                    it.rt.localRotation = Quaternion.Euler(0, 0, k.latchTurn * open);
                    it.img.color = Fx.Hdr(Color.white, 1 - Ease.InQuad(u));
                }, real: true);
            shackle.go.name = "Open shackle";
            if (Calm) shackle.rt.localRotation = Quaternion.Euler(0, 0, k.latchTurn);
            S.Sprite(FxLayer.Impact, lockBodySp, at, k.latchBodySize, Color.white, mat, life, (it, u) =>
            {
                if (Calm) return;
                it.rt.anchoredPosition = at + Vector2.down * k.latchDrop * Ease.InQuad(u);
                it.img.color = Fx.Hdr(Color.white, 1 - Ease.InQuad(u));
            }, real: true);
        }

        public override void OnBreak()
        {
            base.OnBreak();
            if (EndingsEnabled) return;
            flicker = 0.8f; chainVel += 90; sceptreVel -= 300;
        }

        public override float Die()
        {
            dead = true; SetBroken(true);   // before base.Die takes its impact frame
            if (dustPs != null) dustPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (EndingsEnabled) return base.Die();
            flicker = 1.2f; chainVel += 120; voidWant = 0; thirdWant = 0;
            S.Group(FxLayer.Screen, Vector2.zero, 0.9f, (it, p) => coronaScale = 1 - Ease.InQuad(p), 0, true);
            var b = Fx.Shards(Gold, Rose).Count(24); b.radius = 160;
            Fx.Emit(FxLayer.Impact, CoronaPlay, b);
            Fx.Ring(FxLayer.Impact, CoronaPlay, Rose, 300, 40, 0.6f, 2.5f);   // the corona collapses inward
            return base.Die();
        }

        public override void Enter()
        {
            base.Enter();
            dead = false; if (dustPs != null) dustPs.Play(true);
            coronaScale = 0.1f; coronaBoost = 1;
            Fx.Ring(FxLayer.Impact, CoronaPlay, Gold, 40, 420, 0.6f, 2.5f, true, 0.15f);
        }

        // ------------------------------------------------------------------ attacks
        // Part 9: every attack has four readable steps. Wind-up on the figure (hands, eyes, corona), a travelling body in the
        // boss's own material (a gold chain with a rose hook), an impact sized by weight, and an aftermath (falling links,
        // coins, the hero's stolen gem carried back). Hit times are unchanged: each method returns the same seconds as before.

        public override float Attack(string kind, int target, bool sweep, bool mega)
        {
            if (target < 0 || target > 4) target = 2;
            if (linkFaceSp == null) PaintAttack();
            // the rules send Void Verdict as kind "mega"; the mega flag alone can be stale (next plan), so dispatch on kind
            switch (kind)
            {
                case "mega": return Verdict(target);
                case "silence": return Silence(target);
                case "drain": return Drain();
                case "veil": return VeilWind(target);
                case "sweep": return SilkSweep();
                default: return Judgment(target);
            }
        }

        static float Lx(Vector2 at) => Mathf.Clamp((at.x - 540) / 400f, -1, 1);

        /// <summary>Play px of the hands, where the chains gather (painted: the chain bar and padlock; code: the bottom of the veil).</summary>
        Vector2 Hands => BodyToPlay(painted ? TipOr(handsAt) : new Vector2(0, BarY - 230));

        /// <summary>A straight beam from a to b that grows over <paramref name="grow"/>, holds and thins out.</summary>
        void Beam(Vector2 a, Vector2 b, Color col, float width, float intensity, float grow, float hold, float fade, float delay, Sprite tex = null, float alpha = 1, bool additive = true)
        {
            var dir = (b - a); float len = dir.magnitude; dir /= Mathf.Max(1, len);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            S.Sprite(FxLayer.Travel, tex != null ? tex : FxTex.Get(FxShape.Glow), a, new Vector2(0, width), Fx.Hdr(col, 0), additive ? FxMat.Add(intensity) : FxMat.Alpha(intensity), grow + hold + fade, (it, p) =>
            {
                float t = it.age, k = Mathf.Clamp01(t / grow), e = Ease.InQuad(k) * 0.6f + k * 0.4f;
                float f = Mathf.Clamp01((t - grow - hold) / fade);
                float l = len * e;
                it.rt.anchoredPosition = a + dir * l * 0.5f;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.sizeDelta = new Vector2(Mathf.Max(1, l + width * 0.3f), width * (1 - 0.8f * f));
                it.img.color = Fx.Hdr(col, alpha * (1 - f));
            }, delay, true);
        }

        /// <summary>
        /// The painted veil-beam from a to b: it grows like <see cref="Beam"/> but shows more of the strip instead of stretching
        /// it, and its light runs toward b. It goes behind the hero figures, so it may be bright. False when the painting is missing.
        /// </summary>
        bool PaintedBeam(Vector2 a, Vector2 b, float width, float grow, float hold, float fade)
        {
            var sp = FxArt.Pick("veil-beam"); if (sp == null) return false;
            var k = Tuning<VeilTyrantTuning>.I;
            var dir = b - a; float len = dir.magnitude; dir /= Mathf.Max(1, len);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, tile = width * FxArt.Aspect("veil-beam");
            RimeWarden.Feather mesh = null;
            var beam = S.Sprite(FxLayer.Travel, sp, a, new Vector2(1, width), new Color(1, 1, 1, 0), FxMat.Add(k.paintedBeamBright), grow + hold + fade, (it, p) =>
            {
                float t = it.age, q = Mathf.Clamp01(t / grow), e = Ease.InQuad(q) * 0.6f + q * 0.4f, f = Mathf.Clamp01((t - grow - hold) / fade);
                float l = Mathf.Max(1, len * e);
                it.rt.anchoredPosition = a + dir * l * 0.5f;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.sizeDelta = new Vector2(l, width * (1 - 0.7f * f));
                it.img.color = new Color(1, 1, 1, 1 - f);
                if (mesh != null) { mesh.share = l / tile; mesh.scroll = -t * k.paintedBeamScroll; it.img.SetVerticesDirty(); }
            }, 0, true);
            if (beam != null && beam.go != null) { mesh = beam.go.AddComponent<RimeWarden.Feather>(); mesh.edge = new Vector2(70, 0); mesh.share = 0; }
            Behind(beam);
            return true;
        }

        /// <summary>
        /// The painted veil-ribbon, let down from a to b behind the hero figures, cut to a long leaf (<see cref="Taper"/>): narrow
        /// at the corona so the boss stays in view, widest below it, and a point at the hero. It shows only ribbonShare of the
        /// painting's length, so it has a fold or two and not a row of candy stripes, in the dark ribbonTint. It is drawn back
        /// up to a at the end. False when the painting is missing.
        /// </summary>
        bool PaintedRibbon(Vector2 a, Vector2 b, float width, float grow, float hold, float back, float delay, float alpha)
        {
            var sp = FxArt.Pick("veil-ribbon"); if (sp == null) return false;
            var dir = b - a; float len = dir.magnitude; dir /= Mathf.Max(1, len);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90;   // the painting hangs down
            var rk = Tuning<VeilTyrantTuning>.I; var rc = rk.ribbonTint;
            Taper cut = null; float side = b.x < a.x ? -1 : 1;
            var it0 = S.Sprite(FxLayer.Travel, sp, a, new Vector2(width, 1), new Color(1, 1, 1, 0), FxMat.Alpha(), grow + hold + back, (it, p) =>
            {
                float t = it.age, l = len * (t < grow ? Ease.OutCubic(t / grow) : 1 - Ease.InQuad(Mathf.Clamp01((t - grow - hold) / back)));
                it.rt.pivot = new Vector2(0.5f, 1f);
                it.rt.anchoredPosition = a;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.sizeDelta = new Vector2(width, Mathf.Max(1, l));
                it.img.color = new Color(rc.r, rc.g, rc.b, rc.a * alpha * Mathf.Clamp01(t / 0.05f));
                if (cut != null) { cut.bow = side * RibbonBow(t - grow); cut.wave = Calm ? 0 : RibbonWave(t - grow); cut.at = t; it.img.SetVerticesDirty(); }
            }, delay, true);
            cut = it0.go.AddComponent<Taper>(); cut.share = rk.ribbonShare; cut.top = rk.ribbonTop; cut.bow = side * rk.ribbonBow;
            Behind(it0);
            return true;
        }

        /// <summary>How far a ribbon bows sideways, canvas px, <paramref name="t"/> seconds after it reached its hero: loose on the
        /// way down, then it snaps taut as the drain begins.</summary>
        static float RibbonBow(float t) => Tuning<VeilTyrantTuning>.I.ribbonBow * Mathf.LerpUnclamped(1, 0.1f, Ease.OutBack(Mathf.Clamp01(t / 0.14f), 2.5f));
        /// <summary>Height of the ripple that runs up a ribbon, canvas px: wide while it falls, a hum once it is taut.</summary>
        static float RibbonWave(float t) { float w = Tuning<VeilTyrantTuning>.I.ribbonWave; return t < 0 ? w : w * (0.25f + 0.75f * Mathf.Exp(-7 * t)); }

        /// <summary>
        /// Cuts an Image hanging from its top into a long leaf: <see cref="top"/> of its width at the top, full width at a
        /// quarter of the way down, a point at the bottom, bowed sideways by <see cref="bow"/> canvas px at the middle. Only the
        /// top <see cref="share"/> of the picture is spread over it.
        /// </summary>
        sealed class Taper : BaseMeshEffect
        {
            public float share = 0.5f, top = 0.3f, bow, wave, at;
            const int Rows = 14;
            public override void ModifyMesh(VertexHelper vh)
            {
                if (!IsActive()) return;
                var r = graphic.rectTransform.rect; if (r.width <= 0 || r.height <= 0) return;
                var img = graphic as Image;
                var uv = img != null && img.sprite != null ? UnityEngine.Sprites.DataUtility.GetOuterUV(img.sprite) : new Vector4(0, 0, 1, 1);
                Color c = graphic.color; float mid = r.center.x;
                vh.Clear();
                for (int i = 0; i <= Rows; i++)
                {
                    float q = i / (float)Rows, half = r.width * 0.5f * (q < 0.25f ? Mathf.Lerp(top, 1, Ease.OutQuad(q * 4)) : Mathf.Pow(1 - (q - 0.25f) / 0.75f, 0.8f));
                    float x = mid + (bow + wave * Mathf.Sin(q * 11 + at * 16)) * Mathf.Sin(q * Mathf.PI), y = r.yMax - q * r.height, v = Mathf.Lerp(uv.w, uv.y, q * share);
                    vh.AddVert(new Vector3(x - half, y), c, new Vector2(uv.x, v)); vh.AddVert(new Vector3(x + half, y), c, new Vector2(uv.z, v));
                    if (i == 0) continue;
                    int n = i * 2; vh.AddTriangle(n - 2, n - 1, n + 1); vh.AddTriangle(n - 2, n + 1, n);
                }
            }
        }

        /// <summary>
        /// The painted veil-seal: the ring of chain comes in wide, pulls tight round the hero at <paramref name="size"/> canvas
        /// px and locks with a jolt and glints. Its middle is open, so the face stays clear. It stays as long as the padlock
        /// did, then fades to the HUD's lock. False when the painting is missing.
        /// </summary>
        bool Seal(Vector2 at, float size, float delay)
        {
            var sp = FxArt.Pick("veil-seal"); if (sp == null) return false;
            var k = Tuning<VeilTyrantTuning>.I;
            float close = Mathf.Max(0.02f, k.sealClose), hold = k.padlockHold, fade = Mathf.Max(0.01f, k.padlockFade); bool shut = false;
            var halo = S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), at, Vector2.one * size * 1.7f, Fx.Hdr(Rose, 0), FxMat.Add(1.6f), hold + fade, (it, p) =>
                it.img.color = Fx.Hdr(Rose, 0.5f * Mathf.Clamp01(it.age / close) * (1 - Mathf.Clamp01((it.age - hold) / fade))), delay, true);
            Behind(halo);
            S.Sprite(FxLayer.Impact, sp, at, Vector2.one * size * k.sealFrom, new Color(1, 1, 1, 0), FxMat.Alpha(), hold + fade, (it, p) =>
            {
                float t = it.age, q = Mathf.Clamp01(t / close), jolt = t < close ? 0 : 0.06f * Mathf.Sin(Mathf.Clamp01((t - close) / 0.12f) * Mathf.PI);
                it.rt.sizeDelta = Vector2.one * size * (Mathf.Lerp(k.sealFrom, 1, Ease.InQuad(q)) - jolt);
                it.rt.localRotation = Quaternion.Euler(0, 0, 70 * (1 - Ease.OutQuad(q)));
                it.img.color = new Color(1, 1, 1, Mathf.Clamp01(t / 0.04f) * (1 - Mathf.Clamp01((t - hold) / fade)));
                if (shut || t < close) return;
                shut = true;
                var g = Fx.Glints(Color.white, GoldLit).Count(5); g.sizeMin = 30; g.sizeMax = 52;
                Fx.Emit(FxLayer.Impact, at + new Vector2(0, -0.32f * size), g);   // at the lock
            }, delay, true);
            return true;
        }

        // ------------------------------------------------------------------ attack parts: chain, padlock, stolen gem

        static Sprite linkFaceSp, linkEdgeSp, hookSp, lockBodySp, lockShackleSp;

        /// <summary>Paints the attack parts once per run: a face-on and an edge-on gold link, the rose hook, and a padlock
        /// in two pieces (body and shackle) so the shackle can snap shut.</summary>
        static void PaintAttack()
        {
            BossPaint.Shade gold = (p, d, n) =>
            {
                var c = BossPaint.Lit(Gold, BossPaint.Fbm(p * 9, 3, 71), d, n, 0.12f, GoldLit, 0.05f);
                if (BossPaint.Fbm(p * 6, 3, 73) > 0.64f) c = Color.Lerp(c, Umber, 0.45f);   // tarnish
                return c;
            };
            var lf = new BossPaint(48, 64);
            lf.Fill(p => Mathf.Abs(BossPaint.Ellipse(p, Vector2.zero, new Vector2(0.5f, 0.86f))) - 0.16f, gold, 0.03f);
            linkFaceSp = lf.ToSprite("veil_link_face", new Vector2(0.5f, 0.5f));
            var le = new BossPaint(24, 64);
            le.Fill(p => BossPaint.Box(p, Vector2.zero, new Vector2(0.17f, 0.88f), 0.15f), gold, 0.03f);
            linkEdgeSp = le.ToSprite("veil_link_edge", new Vector2(0.5f, 0.5f));

            // the hook points down the chain (the chain runs up from its eye): one solid gold J with a barb, a rose edge line
            // round it. Canvas units: x -0.8..0.8, y -1..1; the J spans x -0.62..0.64 and y -0.87..1, so at the drawn
            // hookSize (176 x 220) it shows about 142 x 206 px.
            var tk = Tuning<VeilTyrantTuning>.I;
            Color hookGold = tk.hookColour, hookRim = tk.hookEdge, hookLit = Color.Lerp(tk.hookColour, Color.white, 0.45f);
            var hk = new BossPaint(128, 160);
            hk.Fill(p =>
            {
                float eye = Mathf.Abs(BossPaint.Circle(p, new Vector2(-0.48f, 0.86f), 0.1f)) - 0.04f;
                float shank = BossPaint.Box(p, new Vector2(-0.48f, 0.3f), new Vector2(0.14f, 0.45f), 0.05f);
                float bend = BossPaint.Inter(Mathf.Abs(BossPaint.Circle(p, new Vector2(0f, -0.25f), 0.48f)) - 0.14f, p.y + 0.15f);
                float barb = BossPaint.Poly(p, new[] { new Vector2(0.33f, -0.17f), new Vector2(0.64f, -0.17f), new Vector2(0.42f, 0.24f) });
                return BossPaint.Union(BossPaint.Union(eye, shank), BossPaint.Union(bend, barb));
            }, (p, d, n) =>
            {
                if (d > -0.045f) return BossPaint.Lit(hookRim, 0.7f, d, n, 0.03f, EyePink, 0.02f);   // the rose edge line
                var c = BossPaint.Lit(hookGold, 0.55f + 0.45f * BossPaint.Fbm(p * 8, 2, 79), d, n, 0.12f, hookLit, 0.04f);
                if (BossPaint.Fbm(p * 6, 3, 81) > 0.66f) c = Color.Lerp(c, Umber, 0.35f);   // a little tarnish
                return c;
            }, 0.015f);
            hookSp = hk.ToSprite("veil_hook", new Vector2(0.5f, 0.5f));

            var lb = new BossPaint(128, 112);
            lb.Fill(p => BossPaint.Box(p, Vector2.zero, new Vector2(0.95f, 0.8f), 0.14f), (p, d, n) =>
            {
                var c = gold(p, d, n);
                if (Mathf.Abs(Mathf.Abs(p.x) - 0.62f) < 0.04f || Mathf.Abs(Mathf.Abs(p.y) - 0.52f) < 0.04f) c *= 0.72f;   // engraved frame
                c.a = 1; return c;
            }, 0.02f);
            lb.Fill(p => BossPaint.Union(BossPaint.Circle(p, new Vector2(0, 0.12f), 0.17f), BossPaint.Box(p, new Vector2(0, -0.22f), new Vector2(0.07f, 0.28f), 0.02f)),
                (p, d, n) => new Color(0.09f, 0.03f, 0.06f, 1), 0.02f);
            lockBodySp = lb.ToSprite("veil_lock_body", new Vector2(0.5f, 0.5f));
            var ls = new BossPaint(128, 128);
            ls.Fill(p => BossPaint.Union(BossPaint.Inter(Mathf.Abs(BossPaint.Circle(p, new Vector2(0, 0.1f), 0.55f)) - 0.13f, 0.1f - p.y),
                                         BossPaint.Union(BossPaint.Box(p, new Vector2(-0.55f, -0.35f), new Vector2(0.13f, 0.46f)), BossPaint.Box(p, new Vector2(0.55f, -0.35f), new Vector2(0.13f, 0.46f)))), gold, 0.02f);
            lockShackleSp = ls.ToSprite("veil_lock_shackle", new Vector2(0.5f, 0.5f));
        }

        /// <summary>A child image of an effect group, placed in play px (the group sits at the play origin), clear until its first tick.</summary>
        static Image Kid(RectTransform parent, string name, Sprite sp, Material mat)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = Vector2.zero;
            var im = go.GetComponent<Image>(); im.sprite = sp; im.material = mat; im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
            return im;
        }

        static void Place(Image im, Vector2 at, Vector2 size, float rotDeg, Color col)
        {
            var rt = im.rectTransform; rt.anchoredPosition = at; rt.sizeDelta = size; rt.localRotation = Quaternion.Euler(0, 0, rotDeg); im.color = col;
        }

        static Vector2 Bez(Vector2 a, Vector2 c, Vector2 b, float u) => (1 - u) * (1 - u) * a + 2 * (1 - u) * u * c + u * u * b;

        /// <summary>Where a thrown chain is this frame. The driver sets the boss end <c>a</c>, the target <c>b</c>, the bend
        /// control <c>ctl</c>, how much of the path is out (<c>reach</c> 0..1), opacity, sideways whip (0..1), extra hook turn and the
        /// hook flare. The layout writes back <c>head</c>, the hook's play px, so a stolen gem can ride it.</summary>
        sealed class ChainState
        {
            public Vector2 a, b, ctl, head; public float reach, alpha = 1, whip, hookSpin, flare;
        }

        const int PathSteps = 24;
        readonly Vector2[] pathPts = new Vector2[PathSteps + 1];
        readonly float[] pathLen = new float[PathSteps + 1];

        /// <summary>
        /// A gold chain with a rose hook thrown along a curve. Links are laid from the head back to the boss end, so the whole
        /// chain travels with the hook and is pulled back the same way. A rose glow (and for silence a dark veil) runs under
        /// it so it reads on the board. <paramref name="drive"/> sets the state from the seconds since the chain started.
        /// </summary>
        ChainState ChainBody(float scale, float maxLen, float life, float delay, float shroud, System.Action<ChainState, float> drive, Color? glowTint = null, Color? linkTint = null)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            var hud = Tuning<HeroesGameHudTuning>.I;
            var glowCol = glowTint ?? Rose;
            var bandCol = k.shroudColour; float bandW = k.shroudWidth;
            // the boss warning label box (play px, y up): links inside it fade so they never cover its text
            float lblHalf = k.labelHalfWidth, lblY0 = hud.linePos.y, lblY1 = hud.linePos.y + hud.lineSize.y;
            float lblPad = k.labelFeather.x, lblRamp = Mathf.Max(1, k.labelFeather.y), lblFade = k.labelFade;
            float LabelK(Vector2 q)
            {
                float d = Mathf.Max(Mathf.Abs(q.x - 540) - lblHalf, Mathf.Max(lblY0 - q.y, q.y - lblY1));   // below 0 inside the box
                return Mathf.Lerp(1, lblFade, Mathf.Clamp01((lblPad - d) / lblRamp));
            }
            var st = new ChainState();
            float step = Mathf.Max(8, k.linkStep * scale);
            int n = Mathf.Clamp(Mathf.CeilToInt(maxLen / step) + 2, 4, 90), every = Mathf.Max(1, k.glowEvery);
            var faceSz = k.linkSize * scale; var edgeSz = new Vector2(faceSz.x * k.linkEdgeWidth, faceSz.y);
            var hookSz = k.hookSize * scale; float glowSz = k.glowSize * scale, glowA = k.glowAlpha, flareSz = k.hookFlare * scale, whipPx = k.whip * scale;
            var grp = S.Group(FxLayer.Travel, Vector2.zero, life, null, delay, true);
            var shrouds = new Image[shroud > 0 ? n : 0];   // one soft plum segment per link, so they merge into a band
            for (int i = 0; i < shrouds.Length; i++) shrouds[i] = Kid(grp.rt, "veil", FxTex.Get(FxShape.Glow), FxMat.Alpha());
            var glows = new Image[(n + every - 1) / every];
            for (int i = 0; i < glows.Length; i++) glows[i] = Kid(grp.rt, "glow", FxTex.Get(FxShape.Glow), FxMat.Add(2.2f));
            var links = new Image[n];
            for (int i = 0; i < n; i++) links[i] = Kid(grp.rt, "link", (i & 1) == 0 ? linkFaceSp : linkEdgeSp, null);
            // silence: a flat plum copy of each link over the gold one, so the chain reads plum on the board
            var tintCol = linkTint ?? Color.clear;
            var tints = new Image[tintCol.a > 0 ? n : 0];
            for (int i = 0; i < tints.Length; i++) tints[i] = Kid(grp.rt, "linkTint", (i & 1) == 0 ? linkFaceSp : linkEdgeSp, FxMat.Silhouette(1f));
            var flare = Kid(grp.rt, "flare", FxTex.Get(FxShape.Glow), FxMat.Add(3f));
            var hook = Kid(grp.rt, "hook", hookSp, null);
            var clear = new Color(1, 1, 1, 0);
            grp.tick = (it, p) =>
            {
                drive(st, it.age);
                float L = 0; var prev = st.a; pathPts[0] = prev; pathLen[0] = 0;
                for (int i = 1; i <= PathSteps; i++) { var q = Bez(st.a, st.ctl, st.b, i / (float)PathSteps); L += (q - prev).magnitude; pathPts[i] = q; pathLen[i] = L; prev = q; }
                float vis = L * Mathf.Clamp01(st.reach), al = Mathf.Clamp01(st.alpha);
                bool on = vis > 1 && al > 0.001f;
                Vector2 At(float s, out Vector2 tan)
                {
                    int j = 0; while (j < PathSteps - 1 && pathLen[j + 1] < s) j++;
                    float seg = Mathf.Max(0.001f, pathLen[j + 1] - pathLen[j]);
                    tan = (pathPts[j + 1] - pathPts[j]) / seg;
                    var pt = Vector2.Lerp(pathPts[j], pathPts[j + 1], Mathf.Clamp01((s - pathLen[j]) / seg));
                    float w = whipPx * st.whip * Mathf.Sin(s * 0.011f - it.age * 26f) * Mathf.Clamp01(s / Mathf.Max(1, vis));
                    return pt + new Vector2(-tan.y, tan.x) * w;
                }
                for (int i = 0; i < n; i++)
                {
                    float s = vis - hookSz.y * 0.3f - i * step;
                    bool show = on && s >= 0;
                    if (!show)
                    {
                        links[i].color = clear;
                        if (i % every == 0) glows[i / every].color = clear;
                        if (shrouds.Length > 0) shrouds[i].color = clear;
                        if (tints.Length > 0) tints[i].color = clear;
                        continue;
                    }
                    var pt = At(s, out var tan); float rot = Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg + 90;
                    float lk = LabelK(pt);
                    Place(links[i], pt, (i & 1) == 0 ? faceSz : edgeSz, rot, new Color(1, 1, 1, al * lk));
                    if (tints.Length > 0) Place(tints[i], pt, (i & 1) == 0 ? faceSz : edgeSz, rot, new Color(tintCol.r, tintCol.g, tintCol.b, tintCol.a * al * lk));
                    if (i % every == 0) Place(glows[i / every], pt, Vector2.one * glowSz, 0, Fx.Hdr(glowCol, glowA * al * lk));
                    if (shrouds.Length > 0) Place(shrouds[i], pt, new Vector2(bandW, step * 2.4f), rot, new Color(bandCol.r, bandCol.g, bandCol.b, shroud * al * lk));
                }
                if (!on) { hook.color = clear; flare.color = clear; return; }
                var hp = At(vis, out var ht); st.head = hp;
                float hr = Mathf.Atan2(ht.y, ht.x) * Mathf.Rad2Deg + 90;
                float hk = LabelK(hp);
                // the J's eye sits up and left of the sprite centre (-0.3 W, +0.43 H), so the sprite is moved right along its own
                // x axis to put the eye on the chain end; the bend then hangs about half the hook's height past the head
                var hRight = new Vector2(-ht.y, ht.x);
                Place(hook, hp + ht * hookSz.y * 0.05f + hRight * hookSz.x * 0.3f, hookSz, hr + st.hookSpin, new Color(1, 1, 1, al * hk));
                Place(flare, hp, Vector2.one * flareSz * (0.8f + 0.2f * Mathf.Sin(it.age * 40f)), 0, Fx.Hdr(Color.Lerp(glowCol, Color.white, 0.35f), Mathf.Clamp01(st.flare) * al * hk));
            };
            return st;
        }

        /// <summary>
        /// The padlock seal on a card: it slams in large, the shackle snaps shut with a glint at <c>padlockClick</c>, it holds,
        /// then fades so the HUD's small lock takes over. A rose glow and the keyhole light sit behind and in it.
        /// </summary>
        void Padlock(Vector2 at, float scale, float delay)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            var bodySz = k.padlockSize * scale; float shSz = k.padlockSize.x * 0.72f * scale;
            float yRest = 0.8f * bodySz.y * 0.5f - 10 * scale + 0.8f * shSz * 0.5f, yUp = yRest + 30 * scale;
            float pop = k.padlockPop, click = k.padlockClick, hold = k.padlockHold, fade = Mathf.Max(0.01f, k.padlockFade);
            var grp = S.Group(FxLayer.Impact, at, hold + fade, null, delay, true);
            var glow = Kid(grp.rt, "lockGlow", FxTex.Get(FxShape.Glow), FxMat.Add(2.4f));
            var shackle = Kid(grp.rt, "shackle", lockShackleSp, null);
            var body = Kid(grp.rt, "lock", lockBodySp, null);
            var hole = Kid(grp.rt, "keyhole", FxTex.Get(FxShape.Glow), FxMat.Add(3f));
            bool clicked = false;
            var art = FxArt.Get("veil-lock");
            if (art != null)
            {
                // the painted padlock in one piece: a 1.2x scale punch instead of the shackle snap, the rose glow behind
                body.sprite = art; body.preserveAspect = true;
                float size = k.paintedLock.x * scale, punch = Mathf.Max(1f, k.paintedLock.y);
                grp.tick = (it, p) =>
                {
                    float t = it.age;
                    float s = 1 + (punch - 1) * (1 - Ease.OutBack(Mathf.Clamp01(t / 0.16f), 2f));
                    float a = Mathf.Clamp01(t / 0.05f) * (1 - Mathf.Clamp01((t - hold) / fade));
                    if (t >= click && !clicked)
                    {
                        clicked = true;
                        var g = Fx.Glints(Color.white, GoldLit).Count(5); g.sizeMin = 30; g.sizeMax = 52;
                        Fx.Emit(FxLayer.Impact, at, g);
                    }
                    Place(glow, Vector2.zero, Vector2.one * 260 * scale, 0, Fx.Hdr(Rose, 0.6f * a));
                    Place(shackle, Vector2.zero, Vector2.zero, 0, Color.clear);
                    Place(body, Vector2.zero, Vector2.one * size * s, 0, new Color(1, 1, 1, a));
                    Place(hole, Vector2.zero, Vector2.zero, 0, Color.clear);
                };
                return;
            }
            grp.tick = (it, p) =>
            {
                float t = it.age;
                float s = 1 + (pop - 1) * (1 - Ease.OutCubic(Mathf.Clamp01(t / 0.1f)));
                float a = 1 - Mathf.Clamp01((t - hold) / fade);
                s *= Mathf.Lerp(0.85f, 1f, a);
                // a little squash as the shackle lands
                float sq = t > click ? 0.08f * (1 - Mathf.Clamp01((t - click) / 0.12f)) : 0;
                if (t >= click && !clicked)
                {
                    clicked = true;
                    var g = Fx.Glints(Color.white, GoldLit).Count(6); g.sizeMin = 34; g.sizeMax = 60;
                    Fx.Emit(FxLayer.Impact, at + new Vector2(0, yRest), g);   // glints only: a white glow here read as a ring over the card
                }
                float sy = Mathf.Lerp(yUp, yRest, Ease.InQuad(Mathf.Clamp01((t - click + 0.04f) / 0.04f)));
                Place(glow, Vector2.zero, Vector2.one * 300 * scale * s, 0, Fx.Hdr(Rose, (0.7f + (clicked ? 0.5f * sq / 0.08f : 0)) * a));
                Place(shackle, new Vector2(0, sy * s), Vector2.one * shSz * s, 0, new Color(1, 1, 1, a));
                Place(body, Vector2.zero, new Vector2(bodySz.x * s * (1 + sq), bodySz.y * s * (1 - sq)), 0, new Color(1, 1, 1, a));
                Place(hole, new Vector2(0, 0.06f * bodySz.y * s), Vector2.one * 46 * scale * s, 0, Fx.Hdr(EyePink, (clicked ? 1f : 0.4f) * a));
            };
        }

        /// <summary>
        /// What the boss took: the hero's own gem (its element colour) pops out of the card's ability bar and is carried to the
        /// boss along <paramref name="where"/> (play px for the seconds since it started), then darkens and sinks there with a
        /// small rose ring.
        /// </summary>
        void StolenGem(int c, float size, float delay, float life, System.Func<float, Vector2> where)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            float popT = Mathf.Max(0.01f, k.tokenPop), sink = Mathf.Clamp(k.tokenSink, 0.01f, life * 0.5f), glowK = k.tokenGlow;
            var gem = BoardLook.Gem(c, 0);
            var col = HeroesPalette.Glow(c); var core = HeroesPalette.Core(c);
            var grp = S.Group(FxLayer.Impact, Vector2.zero, life, null, delay, true);
            var glow = Kid(grp.rt, "gemGlow", FxTex.Get(FxShape.Glow), FxMat.Add(2.6f));
            var img = Kid(grp.rt, "gem", gem != null ? gem : FxTex.Get(FxShape.Gem), null);
            var tint = gem != null ? Color.white : core;
            grp.tick = (it, p) =>
            {
                float t = it.age;
                float s = t < popT ? Ease.OutBack(t / popT, 2.2f) : 1;
                float d = Mathf.Clamp01((t - (life - sink)) / sink);          // 0 until it sinks into the boss
                s *= 1 - 0.75f * Ease.InQuad(d);
                var pos = where(t);
                var gc = Color.Lerp(tint, new Color(0.35f, 0.25f, 0.32f), d); gc.a = 1 - Ease.InQuad(d) * 0.8f;
                Place(img, pos, Vector2.one * size * s, 8 * Mathf.Sin(t * 9f), gc);
                Place(glow, pos, Vector2.one * size * glowK * s, 0, Fx.Hdr(Color.Lerp(col, Rose, d), 0.9f * (1 - d)));
            };
            S.After(delay + life - sink, () => Fx.Ring(FxLayer.Impact, where(life - sink), Rose, 20, 130, 0.3f, 2.5f, true), true);
        }

        /// <summary>A loop of links that closes around a card and pulls tight, tilted and spinning in.</summary>
        void WrapLoop(Vector2 at, float tiltDeg, float spinDir, float life, float delay)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            int n = Mathf.Max(6, k.wrapLinks); var from = k.wrapFrom; var to = k.wrapTo; float peak = k.wrapAlpha;
            var faceSz = k.linkSize * 0.72f; var edgeSz = new Vector2(faceSz.x * k.linkEdgeWidth, faceSz.y);
            var grp = S.Group(FxLayer.Impact, at, life, null, delay, true);
            var links = new Image[n];
            for (int i = 0; i < n; i++) links[i] = Kid(grp.rt, "wrap", (i & 1) == 0 ? linkFaceSp : linkEdgeSp, null);
            var rotQ = Quaternion.Euler(0, 0, tiltDeg);
            grp.tick = (it, p) =>
            {
                float e = Ease.OutCubic(Mathf.Clamp01(p * 2.2f));
                var r = Vector2.Lerp(from, to, e);
                float spin = spinDir * (1 - e) * 1.2f + it.age * 0.6f * spinDir;
                float a = peak * Mathf.Clamp01(it.age / 0.04f) * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.7f) / 0.3f)));
                for (int i = 0; i < n; i++)
                {
                    float th = Mathf.PI * 2 * i / n + spin;
                    Vector2 pt = rotQ * new Vector2(r.x * Mathf.Cos(th), r.y * Mathf.Sin(th));
                    Vector2 tan = rotQ * new Vector2(-r.x * Mathf.Sin(th), r.y * Mathf.Cos(th));
                    Place(links[i], pt, (i & 1) == 0 ? faceSz : edgeSz, Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg + 90, new Color(1, 1, 1, a));
                }
            };
        }

        /// <summary>Broken gold links that burst off a hit and fall.</summary>
        static void LinkDebris(Vector2 at, int count, float speed)
        {
            var b = Fx.Shards(GoldLit, Gold).Count(count); b.shape = FxShape.RingThin; b.sizeMin = 18; b.sizeMax = 32; b.angle = 90; b.arc = 160;
            b.speedMin = 300 * speed; b.speedMax = 800 * speed; b.gravity = 2000; b.spin = 600;
            Fx.Emit(FxLayer.Impact, at, b);
        }

        Heroes.Logic.Hero TeamHero(int slot) { var g = G; return g != null && g.team != null && slot >= 0 && slot < g.team.Length ? g.team[slot] : null; }

        /// <summary>Share of the bar a plain strike took from the hero (the rules drain D.Drain of it unless the ability is
        /// queued, a shield took the whole hit, or a guard stepped in), as a share of the full bar; -1 when nothing was taken.</summary>
        float StrikeTook(int slot)
        {
            var h = TeamHero(slot); var g = G;
            if (h == null || D.Drain <= 0 || D.Drain >= 1 || h.Hp <= 0 || h.Queued || h.Charge <= 0 || h.Shield > 0) return -1;
            foreach (int dd in new[] { -1, 1 })
            {
                int s = slot + dd; if (s < 0 || s >= g.team.Length) continue; var x = g.team[s];
                if (x.Passive == "guard" && x.Hp > 0 && x.Hp > x.Max * 0.3) return -1;
            }
            return Mathf.Clamp01((float)(h.Charge * D.Drain / (1 - D.Drain) / System.Math.Max(1, h.Need)));
        }

        // ------------------------------------------------------------------ strike

        /// <summary>
        /// Strike, the judgment chain. Wind-up: the sceptre rises, the crown flares and rose light gathers at the hands with a
        /// rattle of the veil. Travel: a gold chain with a rose hook is thrown on a bent path to the card. Impact: the hook
        /// bites (weight 1, the plain strike frame), links burst off. Aftermath: the chain goes slack and is pulled back,
        /// carrying the bit of the hero's bar a strike drains.
        /// </summary>
        /// <summary>
        /// The veil: no chain and no hit. The Tyrant draws itself up, rose light gathers at the hands and the corona, and
        /// its silk comes down over the fullest-bar hero by the time this returns (<see cref="Shroud"/>, from the veil event).
        /// </summary>
        float VeilWind(int target)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            float wind = 0.32f; float lx = Lx(HeroesFx.Card(target));
            look = lookWant = new Vector2(lx * 12, -6);
            Key(new BossPose { dy = -8, sy = 0.05f, dx = lx * 8 }, wind * 0.7f, wind * 0.3f + 0.05f, 0.35f);
            Fx.Glow(FxLayer.Impact, Hands, Rose, k.gatherGlow, wind + 0.1f, 2f, 0, 0.8f);
            Fx.Glow(FxLayer.Impact, Orb, Rose, 220, wind, 2f, 0, 0.6f);
            var gm = Fx.Motes(GoldLit, Gold).Count(12); gm.inward = 150; gm.lifeMin = gm.lifeMax = wind; gm.sizeMin = 10; gm.sizeMax = 18;
            Fx.Emit(FxLayer.Impact, Hands, gm);
            return wind;
        }

        /// <summary>
        /// The veil itself: one wide dark cloth of the sweep's silk leaves the Tyrant, opens on its way and drops over hero
        /// <paramref name="slot"/> in <paramref name="fall"/> seconds, sags on the head and shoulders, hangs there half see-through and
        /// melts into a dusk tint the hero wears a while longer. It covers the figure on purpose, past HeroesFx.FigureCoverMax:
        /// for about shroudHold it is the whole point that this hero is veiled. A thin rim in <paramref name="gem"/>, the
        /// colour that stops falling, stands behind the figure. With Reduced motion the cloth fades in where it hangs.
        /// </summary>
        internal static void Shroud(HeroesFx fx, int slot, Color gem, float fall)
        {
            var S = fx.S; if (S == null) return;
            var k = Tuning<VeilTyrantTuning>.I; var tint = k.shroudTint; var size = k.shroudSize;
            float hold = k.shroudHold, melt = Mathf.Max(0.05f, k.shroudMelt); bool calm = S.feel != null && S.feel.reducedMotion;
            var top = HeroesFx.CardHead(slot) + new Vector2(0, k.shroudTop); var from = fx.BossCentre + new Vector2(0, -260);
            var silk = FxArt.Get("veil-ribbon");
            if (silk != null)
            {
                Drape mesh = null;
                var cloth = S.Sprite(FxLayer.Travel, silk, top, size, new Color(tint.r, tint.g, tint.b, 0), FxMat.Alpha(), fall + hold + melt, (it, p) =>
                {
                    float t = it.age, d = calm ? 1 : Mathf.Clamp01(t / fall), e = Ease.OutQuad(d), rest = Mathf.Max(0, t - fall);
                    // down and open: a bundle at the Tyrant, the full cloth as it lands; then it sags once and sways to rest
                    float sag = calm ? 0 : Mathf.Exp(-9 * rest) * Mathf.Cos(rest * 22) * (t < fall ? 0 : 1);
                    it.rt.pivot = new Vector2(0.5f, 1);
                    it.rt.anchoredPosition = Vector2.Lerp(from, top, e) + new Vector2(0, (calm ? 0 : 90 * Mathf.Sin(d * Mathf.PI)) - 14 * sag) + fx.CardOffset(slot) * d;
                    it.rt.sizeDelta = new Vector2(size.x * Mathf.Lerp(0.45f, 1, e), size.y * (Mathf.Lerp(0.5f, 1, e) + 0.05f * sag));
                    float thin = Mathf.Lerp(1, k.shroudSheer, Ease.InOutSine(Mathf.Clamp01(rest / 0.25f)));   // solid as it falls, see-through once it hangs
                    it.img.color = new Color(tint.r, tint.g, tint.b, tint.a * thin * Mathf.Clamp01(t / (calm ? fall : 0.05f)) * (1 - Ease.InQuad(Mathf.Clamp01((rest - hold) / melt))));
                    if (mesh != null) { mesh.settle = e; mesh.wave = calm ? 0 : t; it.img.SetVerticesDirty(); }
                }, 0, true);
                mesh = cloth.go.AddComponent<Drape>(); mesh.share = k.shroudShare;
            }
            float wear = hold + melt + k.shroudWear;
            fx.FigureGlow(slot, k.shroudDusk, wear, p => Ease.Win(p, 0, 0.08f) * (1 - Ease.InQuad(Ease.Win(p, 0.7f, 1))), 1f, false, false, 1f, fall * 0.8f);
            fx.FigureGlow(slot, gem, wear, p => 0.55f * Ease.Win(p, 0, 0.08f) * (1 - Ease.InQuad(Ease.Win(p, 0.6f, 1))), 1.04f, true, true, 1f, fall * 0.8f);
        }

        /// <summary>
        /// Cuts an Image hanging from its top into a cloth over a head: a round crown, out to the shoulders, then folds that flare to
        /// a wavy hem. <see cref="settle"/> 0 is a loose sheet, 1 the draped shape. The silk's gold edges run down both sides;
        /// only the top <see cref="share"/> of the painting is used, so its folds stay large.
        /// </summary>
        sealed class Drape : BaseMeshEffect
        {
            public float share = 0.3f, settle, wave;
            const int Rows = 16, Cols = 10;
            public override void ModifyMesh(VertexHelper vh)
            {
                if (!IsActive()) return;
                var r = graphic.rectTransform.rect; if (r.width <= 0 || r.height <= 0) return;
                var img = graphic as Image;
                var uv = img != null && img.sprite != null ? UnityEngine.Sprites.DataUtility.GetOuterUV(img.sprite) : new Vector4(0, 0, 1, 1);
                Color c = graphic.color; float mid = r.center.x;
                vh.Clear();
                for (int i = 0; i <= Rows; i++)
                {
                    float q = i / (float)Rows;
                    // the width down the cloth: the crown of the head, the shoulders at a third, the flared hem
                    float worn = q < 0.16f ? 0.5f * Mathf.Sqrt(Mathf.Clamp01(1 - (1 - q / 0.16f) * (1 - q / 0.16f))) : q < 0.36f ? Mathf.Lerp(0.5f, 0.86f, Ease.InOutSine((q - 0.16f) / 0.2f)) : Mathf.Lerp(0.86f, 1f, (q - 0.36f) / 0.64f);
                    float half = r.width * 0.5f * Mathf.Lerp(0.8f, worn, settle);
                    for (int j = 0; j <= Cols; j++)
                    {
                        float u = j / (float)Cols, s = u * 2 - 1;
                        float x = mid + s * half + 7 * q * Mathf.Sin(wave * 7 + q * 5);
                        float y = r.yMax - q * r.height + q * (12 * Mathf.Sin(u * 15 + wave * 4) - 26 * s * s * settle);   // the hem waves, its corners hang lower
                        float shade = 0.82f + 0.18f * Mathf.Cos(u * 19);   // soft folds
                        vh.AddVert(new Vector3(x, y), new Color(c.r * shade, c.g * shade, c.b * shade, c.a), new Vector2(Mathf.Lerp(uv.x, uv.z, u), Mathf.Lerp(uv.w, uv.y, 0.04f + q * share)));
                        if (i == 0 || j == 0) continue;
                        int n = i * (Cols + 1) + j, w = Cols + 1;
                        vh.AddTriangle(n - w - 1, n - w, n); vh.AddTriangle(n - w - 1, n, n - 1);
                    }
                }
            }
        }

        /// <summary>
        /// Sweep: not in the Tyrant's own pattern today, but the Lab can fire it. The sceptre swings and a tall blade of gold and
        /// rose light (veil-beam stood on end) crosses the row with torn silk behind it, at the hits' own pace.
        /// </summary>
        float SilkSweep()
        {
            var k = Tuning<VeilTyrantTuning>.I;
            float rear = 0.2f, land = 0.38f, step = RowStep, feet = HeroesFx.CardFeet(0).y;   // everything stands on the ledge, above the names and health bars
            look = lookWant = new Vector2(-14, -6); sceptreTarget = 25; coronaBoost = 1;
            Key(new BossPose { dy = 24, sy = 0.05f, rot = 4 }, rear, 0.04f, 0.4f);
            Fx.Glow(FxLayer.Impact, Hands, Rose, k.gatherGlow, rear + 0.1f, 2f, 0, 0.8f);
            S.After(rear, () => { sceptreTarget = -25; look = lookWant = new Vector2(14, -6); S.After(0.4f, () => { sceptreTarget = 0; lookWant = Vector2.zero; }, true); }, true);
            var silk = FxArt.Pick("veil-ribbon"); var tint = k.ribbonTint;
            for (int i = k.sweepRibbons - 1; i >= 0; i--)
            {
                var size = k.sweepRibbon * (1 - 0.1f * i);
                var r = RowFront(silk, size, 8 + 5 * i, 80 + k.sweepRibbonGap * i, feet + size.y * 0.46f, tint, FxMat.Alpha(), land, step, false, 10);
                if (r != null) r.go.AddComponent<RimeWarden.Feather>().edge = new Vector2(0, 110);   // no straight cut at the top of the silk
            }
            var beam = FxArt.Pick("veil-beam");
            var front = RowFront(beam != null ? beam : FxTex.Get(FxShape.Glow), k.sweepBeam, 90, k.sweepBeam.y * 0.1f, feet + k.sweepBeam.x * 0.46f, beam != null ? new Color(1, 1, 1, k.sweepBeamAlpha) : Fx.Hdr(Rose, k.sweepBeamAlpha), FxMat.Add(1f), land, step);
            if (beam != null && front != null)
            {
                var f = front.go.AddComponent<RimeWarden.Feather>(); f.edge = new Vector2(110, 0);
                f.share = Mathf.Clamp01(k.sweepBeam.x / Mathf.Max(1, k.sweepBeam.y * FxArt.Aspect("veil-beam")));   // not squashed
            }
            bool led = false;
            for (int s = 0; s < 5; s++)
            {
                int slot = s;
                if (fx != null && fx.shown.hp[slot] <= 0) continue;   // the shown bar, so a hero this sweep fells still gets its hit
                bool lead = !led; led = true;
                S.After(land + step * s, () =>
                {
                    var at = HeroesFx.Card(slot); RowPush(slot);
                    HeroGlow(at, Rose, 250, 0.18f, 1.6f);
                    var gl = Fx.Glints(GoldLit, Rose).Count(8); gl.angle = 10; gl.arc = 110;
                    Fx.Emit(FxLayer.Impact, at, gl);
                    if (lead) { S.HitStop(1); S.Shake(3, Vector2.right); }
                }, true);
            }
            return land;
        }

        float Judgment(int target)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            // painted: the figure throws the hook itself, so the drawn chain stays unseen and only its streak crosses to the hero
            float wind = Posed ? 0.28f : 0.18f, travel = Posed ? 0.06f : 0.16f, land = wind + travel;
            var at = HeroesFx.CardTop(HitSlot(target)); float lx = Lx(HeroesFx.CardTop(target));   // the hook bites the guard's card
            look = lookWant = new Vector2(lx * 16, -9);
            Key(new BossPose { dy = 10, sy = -0.06f, dx = lx * 16, rot = -lx * 4 }, wind * 0.8f, wind * 0.2f + 0.05f, 0.35f);
            sceptreTarget = 18; chainVel += 45;
            S.After(wind, () => { sceptreTarget = -lx * 22; S.After(0.3f, () => sceptreTarget = 0, true); }, true);
            S.After(wind * 0.6f, () => Fx.Glow(FxLayer.Impact, Orb, Rose, 200, wind * 0.6f, 3f), true);
            // WIND-UP: rose light and gold motes gather where the chains hang
            Fx.Glow(FxLayer.Impact, Hands, Rose, k.gatherGlow, wind + 0.04f, 2.6f, 0, 0.8f);
            var gm = Fx.Motes(GoldLit, Gold).Count(14); gm.inward = 150; gm.lifeMin = gm.lifeMax = wind; gm.sizeMin = 10; gm.sizeMax = 18;
            Fx.Emit(FxLayer.Impact, Hands, gm);

            // TRAVEL: the chain, bent outward, whipping as it flies; it bites, then sags and is pulled back
            float side = target < 2 ? -1 : 1, scale = k.strikeScale, bite = k.strikeBite, retract = Mathf.Max(0.05f, k.strikeRetract);
            float maxLen = (Hands - at).magnitude * 1.4f + 200;
            float bend = k.bend, slack = k.slack;
            var st = ChainBody(scale, maxLen, travel + bite + retract, wind, 0, (c, t) =>
            {
                c.a = Posed ? StrikeFrom : Hands; c.b = at;
                var d = c.b - c.a; var perp = new Vector2(-d.y, d.x).normalized;
                float sl = 0;
                if (t < travel) { float q = t / travel; c.reach = Mathf.Pow(q, 1.4f); c.whip = 1 - 0.6f * q; c.flare = 1; c.hookSpin = 0; }
                else if (t < travel + bite) { c.reach = 1; c.whip = 0; c.flare = 1 - (t - travel) / bite; c.hookSpin = -side * 18 * Ease.OutCubic((t - travel) / bite); }
                else
                {
                    float r = Mathf.Clamp01((t - travel - bite) / retract);
                    c.reach = 1 - Ease.InQuad(r); c.flare = 0; c.hookSpin = -side * 18 * (1 - r);
                    sl = Ease.OutCubic(Mathf.Min(1, r * 2));
                    c.alpha = 1 - Ease.InQuad(Mathf.Clamp01((r - 0.7f) / 0.3f));
                }
                c.ctl = (c.a + c.b) * 0.5f + perp * bend * side + Vector2.down * slack * sl;
                if (Posed) c.alpha = 0;
            });
            if (Posed) Streak(at, land);

            // IMPACT and AFTERMATH
            S.After(land, () =>
            {
                Land(at, 1);
                // a painted star of light behind the figure where the hook bites, not a thin ring over it
                var bite = Abilities.ElementFx.Flash(FxLayer.Impact, at, k.biteFlash.x, 0.4f, Fx.Rand(0, 360), k.biteTint) ?? Fx.ArtImpact(FxLayer.Impact, at, Rose, 380, 0.3f, 1.4f);
                if (bite != null) Behind(bite); else Fx.Ring(FxLayer.Impact, at, Rose, 30, 240, 0.3f, 2.5f, true);
                HeroGlow(at, Rose, 300, 0.25f, 3f);
                var sh = Fx.Shards(Gold, Rose).Count(12); sh.angle = 90; sh.arc = 200;
                Fx.Emit(FxLayer.Impact, at, sh);
                Fx.Emit(FxLayer.Impact, at, Fx.Glints(Color.white, GoldLit).Count(6));
                LinkDebris(at, k.strikeDebris, 1f);
                var em = Fx.Embers(Rose, Plum).Count(8); em.gravity = -60; em.lifeMin = 0.5f; em.lifeMax = 0.8f;
                Fx.Emit(FxLayer.Impact, at, em);
            }, true);
            // what the strike drained rides back on the hook
            float took = StrikeTook(target); var h = TeamHero(target);
            if (took >= 0 && h != null)
            {
                var bar = HeroesFx.Card(target) + k.grabOffset;
                float start = land + 0.02f, carry = wind + travel + bite - start;   // seconds from the gem's start to the pull back
                StolenGem(h.C, k.strikeToken * (0.8f + 0.4f * took), start, wind + travel + bite + retract - start + k.tokenSink, t =>
                {
                    var hold = bar + new Vector2(0, 26);
                    if (t < carry) return Vector2.Lerp(bar, hold, Ease.OutCubic(t / 0.08f));
                    return Vector2.Lerp(hold, st.head, Ease.OutCubic(Mathf.Clamp01((t - carry) / 0.07f)));
                });
            }
            return land;
        }

        // ------------------------------------------------------------------ silence

        /// <summary>
        /// Silence. Wind-up: the eyes narrow and flare, the veil leans toward the card. Travel: a thinner chain under a dark
        /// plum veil curls down to the card's ability bar. Impact: the hook bites, two loops of chain wrap the card and a
        /// padlock slams on and clicks shut. Aftermath: the chain is pulled back carrying the hero's own gem (its element
        /// colour) out of the card to the boss, where it darkens and sinks. That gem is what was taken and from whom.
        /// </summary>
        float Silence(int target)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            float wind = Posed ? 0.26f : 0.16f, travel = Posed ? 0.06f : 0.16f, land = wind + travel;
            var card = HeroesFx.Card(target); float lx = Lx(card);
            float sgn = lx < -0.05f ? -1 : lx > 0.05f ? 1 : (target < 2 ? -1 : 1);
            look = lookWant = new Vector2(lx * 16, -10);
            Key(new BossPose { dy = 6, sy = -0.03f, dx = lx * 20, rot = -lx * 5 }, wind, travel, 0.4f);
            eyeNarrowWant = 0.25f; chainReach = sgn;
            S.After(land + 0.25f, () => { eyeNarrowWant = 1; chainReach = 0; }, true);
            // WIND-UP: the narrowed eyes flare rose, a hush ring closes on the mask
            var eyes = PartToPlay(maskRt, Vector2.zero);
            Fx.Glow(FxLayer.Impact, eyes, EyePink, 190, wind + 0.06f, 3f, 0, 0.7f);
            Fx.Ring(FxLayer.Impact, eyes, Rose, 150, 40, wind, 2.5f, true);

            // TRAVEL: the chain from the veil's edge, curled, with the dark veil trailing under it
            // the hook bites at the chest, above the name strip: on the bar it lay over the hero's health number
            var to = card + k.grabOffset;
            float scale = k.silenceScale, holdT = k.silenceHold, retract = Mathf.Max(0.05f, k.silenceRetract), bend = k.bend * 1.3f, slack = k.slack;
            System.Func<Vector2> from = () => Posed ? StrikeFrom : BodyToPlay(painted ? handsAt + new Vector2(sgn * 60, -40) : new Vector2(sgn * 110, -160));
            float maxLen = (from() - to).magnitude * 1.5f + 200;
            var st = ChainBody(scale, maxLen, travel + holdT + retract, wind, k.shroudAlpha, (c, t) =>
            {
                c.a = from(); c.b = to;
                var d = c.b - c.a; var perp = new Vector2(-d.y, d.x).normalized;
                float sl = 0;
                if (t < travel) { float q = t / travel; c.reach = Mathf.Pow(q, 1.3f); c.whip = 1 - 0.5f * q; c.flare = 1; }
                else if (t < travel + holdT) { c.reach = 1; c.whip = 0; c.flare = 0.6f * (1 - (t - travel) / holdT); }
                else
                {
                    float r = Mathf.Clamp01((t - travel - holdT) / retract);
                    c.reach = 1 - Ease.InQuad(r); c.flare = 0; sl = Ease.OutCubic(Mathf.Min(1, r * 2));
                    c.alpha = 1 - Ease.InQuad(Mathf.Clamp01((r - 0.75f) / 0.25f));
                }
                c.ctl = (c.a + c.b) * 0.5f + perp * bend * -sgn + new Vector2(0, 120) + Vector2.down * slack * sl;
                if (Posed) c.alpha = 0;
            }, k.silenceGlow, k.silenceLinkTint);
            if (Posed) Streak(to, land, 0.9f);

            // IMPACT: the bite, the wrap and the padlock
            S.After(land, () =>
            {
                Land(to, 1);
                float wl = Mathf.Max(0.1f, k.wrapLife);
                bool sealed_ = Seal(card + k.sealAt, k.sealSize, 0);
                if (!sealed_)
                {
                    WrapLoop(card + new Vector2(0, 30), 18, 1, wl, 0);
                    WrapLoop(card + new Vector2(0, 30), -18, -1, wl - 0.05f, 0.05f);
                }
                var m = Fx.Motes(Rose, Plum).Count(12); m.inward = 170; m.intensity = 2f;
                Fx.Emit(FxLayer.Impact, card + new Vector2(0, 40), m);
                if (!sealed_) Padlock(card + k.padlockOffset, 1f, 0.02f);   // made after the loops so it draws over them
            }, true);
            // the stage's own ring is hidden (its SILENCED plate, white for the Veil, says it on the name strip), and the bar
            // line waits for the lock
            Tame(target, land - 0.02f, land + 0.7f, true, false, land + 0.02f + k.padlockHold + k.padlockFade + k.barLostWait);

            // AFTERMATH: the hero's gem rides the hook back to the boss
            var h = TeamHero(target);
            if (h != null)
            {
                var bar = card + k.barOffset; var grab = card + k.grabOffset;
                float start = land + 0.04f, carry = wind + travel + holdT - start;
                StolenGem(h.C, k.silenceToken, start, wind + travel + holdT + retract - start + k.tokenSink, t =>
                {
                    var hold = bar + new Vector2(k.tokenSide, k.tokenLift + 6 * Mathf.Sin(t * 14f));
                    if (t < carry) return Vector2.Lerp(grab, hold, Ease.OutCubic(t / 0.1f));
                    return Vector2.Lerp(hold, st.head, Ease.OutCubic(Mathf.Clamp01((t - carry) / 0.08f)));
                });
            }
            return land;
        }

        // ------------------------------------------------------------------ drain

        /// <summary>
        /// Drain. Wind-up: the corona inhales and the figure rises. Travel: gold threads reach every living card's ability bar.
        /// Impact (light, S1): each bar flashes in its hero's colour and shows the share taken. Aftermath (the siphon): beads in
        /// the hero's colour, led by that hero's gem, flow up each thread into the corona, which flares in each colour as it
        /// drinks. A queued ability is safe: its thread only glints white.
        /// </summary>
        float Drain()
        {
            var k = Tuning<VeilTyrantTuning>.I;
            float reach = 0.2f;
            look = lookWant = new Vector2(0, 8);
            Key(new BossPose { dy = 22, sy = 0.05f }, reach, 0.4f, 0.4f);
            veilWant = 0.35f; inhaleWant = 1; sceptreTarget = 25;
            S.After(0.6f, () => { veilWant = 0; inhaleWant = 0; sceptreTarget = 0; coronaBoost = 1; Fx.Glow(FxLayer.Impact, CoronaPlay, Rose, 520, 0.35f, 2.5f); }, true);
            var corona = Posed ? StrikeFrom : CoronaPlay;   // painted: the raised hand drinks
            var pull = Fx.Motes(Rose, GoldLit).Count(16); pull.inward = 260; pull.lifeMin = pull.lifeMax = reach + 0.05f;
            Fx.Emit(FxLayer.Impact, corona, pull);
            string share = "-" + Mathf.RoundToInt((float)D.DrainAll * 100) + "%";
            for (int s = 0; s < 5; s++)
            {
                int slot = s; var h = TeamHero(slot);
                if (h != null && h.Hp <= 0) continue;   // a downed hero has no bar to drain
                // only the flash lies on the bar; everything that flies starts at the chest, clear of the health numbers
                var bar = HeroesFx.Card(slot) + k.barOffset; var grab = HeroesFx.Card(slot) + k.grabOffset;
                // the thread in the hero's colour (a queued, safe bar keeps a pale gold thread)
                var tc = h != null && !h.Queued ? HeroesPalette.Glow(h.C) : GoldLit;
                // the Tyrant's own ribbon comes down to the hero, loose, and pulls taut as it starts to drink. Without the painting:
                // a soft glow, then a solid line over it (alpha blended, so it keeps the hero's colour instead of blooming white)
                var tip = HeroesFx.CardTop(slot) + new Vector2(0, k.ribbonDip); bool ribbon = PaintedRibbon(corona, tip, k.ribbonWidth, reach, k.ribbonHold, 0.3f, 0.02f * slot, h != null && !h.Queued ? 1 : 0.5f);
                if (!ribbon) Beam(corona, grab, tc, k.threadGlowWidth, 1.1f, reach, 0.35f, 0.15f, 0.02f * slot, null, k.threadGlowAlpha);
                if (!ribbon) Beam(corona, grab, tc, k.threadWidth, 1f, reach, 0.35f, 0.15f, 0.02f * slot, FxTex.Get(FxShape.Square), k.threadAlpha, false);
                float tHit = reach + 0.045f * slot;
                if (h == null || h.Queued)
                {
                    // a queued ability keeps its bar: the thread touches and glints off
                    S.After(tHit, () =>
                    {
                        BarFlash(bar, Color.white, 0.5f);
                        Fx.Emit(FxLayer.Impact, grab, Fx.Glints(Color.white, GoldLit).Count(5));
                    }, true);
                    continue;
                }
                int c = h.C; var col = HeroesPalette.Glow(c);
                S.After(tHit, () =>
                {
                    BarFlash(bar, col, 1);
                    var mo = Fx.Embers(GoldLit, Gold).Count(6); mo.gravity = -500; mo.radius = 50; mo.lifeMin = 0.4f; mo.lifeMax = 0.6f;
                    Fx.Emit(FxLayer.Impact, grab, mo);
                }, true);
                fx.Numbers.Pop(share, bar + new Vector2(0, k.drainLabelUp), k.drainLabelColour, k.drainLabel, 0.8f, k.drainLabelRise, 1.4f, FxLayer.Numbers, tHit, k.drainLabelOutline, 0.3f);
                // the siphon: small gems of the hero's colour, as many as the bar held, up the ribbon; then the hero's big gem last
                float left = (float)(h.Charge / System.Math.Max(1, h.Need));
                float took = Mathf.Clamp01(left * (float)(D.DrainAll / System.Math.Max(0.01, 1 - D.DrainAll)));
                int nb = Mathf.RoundToInt(Mathf.Lerp(k.beads.x, k.beads.y, took));
                float bt = Mathf.Max(0.05f, k.beadTravel);
                var dir = corona - grab; var perp = new Vector2(-dir.y, dir.x).normalized;
                float bs = k.beadSize, bg = k.beadGlow, bga = k.beadGlowAlpha;
                var gemSp = BoardLook.Gem(c, 0); float ribbonSide = tip.x < corona.x ? -1 : 1; var rd = (tip - corona).normalized; var across = new Vector2(-rd.y, rd.x);
                for (int i = 0; i < nb; i++)
                {
                    float born = tHit + 0.03f + i * k.beadGap - (reach + 0.02f * slot), turn = Fx.Rand(-40f, 40f);   // seconds after the ribbon reached the hero
                    float wave = (i & 1) == 0 ? 22 : -22;
                    // the gem itself, small, in a faint glow of its colour (a plain dot without the picture)
                    var bead = S.Group(FxLayer.Travel, Vector2.zero, bt, null, tHit + 0.03f + i * k.beadGap, true);
                    var halo = Kid(bead.rt, "beadGlow", FxTex.Get(FxShape.Glow), FxMat.Add(1.4f));
                    var dot = Kid(bead.rt, "bead", gemSp != null ? gemSp : FxTex.Get(FxShape.Dot), null);
                    bead.tick = (it, p) =>
                    {
                        float e = Ease.InQuad(p), a = Mathf.Clamp01(it.age / 0.03f), sz = 1 - k.beadShrink * p;
                        // from the chest to the ribbon's end, then up the ribbon along its bend
                        var pos = !ribbon ? Vector2.Lerp(grab, corona, e) + perp * wave * Mathf.Sin(p * Mathf.PI)
                            : e < 0.2f ? Vector2.Lerp(grab, tip, e / 0.2f)
                            : Vector2.Lerp(tip, corona, (e - 0.2f) / 0.8f) + across * (ribbonSide * RibbonBow(born + it.age) * Mathf.Sin((e - 0.2f) / 0.8f * Mathf.PI));
                        Place(halo, pos, Vector2.one * bg * sz, 0, Fx.Hdr(col, bga * a));
                        Place(dot, pos, Vector2.one * bs * sz, turn + 240 * it.age * Mathf.Sign(turn), gemSp != null ? new Color(1, 1, 1, a) : new Color(col.r, col.g, col.b, a));
                    };
                }
                float gemStart = tHit + 0.02f, gemFly = tHit + 0.03f + nb * k.beadGap - gemStart;
                StolenGem(c, k.drainToken, gemStart, gemFly + bt + k.tokenSink, t =>
                {
                    if (t < gemFly) return grab + new Vector2(0, 30 * Ease.OutCubic(t / 0.08f));
                    float q = Ease.InQuad(Mathf.Clamp01((t - gemFly) / bt));
                    return Vector2.Lerp(grab + new Vector2(0, 30), corona, q);
                });
                Fx.Glow(FxLayer.Impact, corona, col, k.coronaSip, 0.3f, 2.5f, tHit + 0.03f + bt);
            }
            // the stage's pale gold bolts fly at the hit too: dim them so the hero-coloured siphon is what reads
            Tame(-1, reach - 0.02f, reach + 0.4f, false, true, 0);
            // a slow rumble, not a jolt
            S.After(reach, () => S.Shake(1), true);
            S.After(reach + 0.33f, () => S.Shake(1), true);
            // gold dust settles from the sated corona
            S.After(0.62f, () =>
            {
                var dust = Fx.Embers(GoldLit, Rose).Count(14); dust.gravity = 120; dust.radius = 120; dust.lifeMin = 0.6f; dust.lifeMax = 1f;
                Fx.Emit(FxLayer.Impact, CoronaPlay, dust);
            }, true);
            return reach;
        }

        /// <summary>A fill flash inside one ability bar only: a bar-sized block in <paramref name="col"/> that fades over
        /// <c>barFlashLife</c>, holding full for the first third.</summary>
        void BarFlash(Vector2 bar, Color col, float strength)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            float life = Mathf.Max(0.05f, k.barFlashLife), peak = k.barFlashAlpha * strength;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), bar, k.barFlashSize, new Color(col.r, col.g, col.b, peak), FxMat.Alpha(), life, (it, p) =>
                it.img.color = new Color(col.r, col.g, col.b, peak * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.33f) / 0.67f)))), 0, true);
        }

        /// <summary>
        /// Clears the shared marks that pile on a card the Veil already marks. With <paramref name="seal"/>: the rose ring of
        /// BossStage.Hush on <paramref name="slot"/> is hidden (the padlock says it here; the stage's SILENCED plate on the name
        /// strip stays, white for the Veil), and the card's "bar -N" line is held and shown again at <paramref name="barAt"/> seconds from now.
        /// With <paramref name="drain"/>: the pale gold DrainAll bolts are dimmed to <c>drainBoltAlpha</c> under the
        /// hero-coloured siphon. BossStage and DamageNumbers own those marks and this file does not, so it finds them by
        /// place and look in the effect layers during a short window (real seconds <paramref name="from"/> to
        /// <paramref name="until"/> from now) and touches only them.
        /// </summary>
        void Tame(int slot, float from, float until, bool seal, bool drain, float barAt)
        {
            var k = Tuning<VeilTyrantTuning>.I; var dn = Tuning<DamageNumbersTuning>.I;
            var ringSp = FxTex.Get(FxShape.Ring);
            var impact = S.Layer(FxLayer.Impact); var numbers = S.Layer(FxLayer.Numbers); var travel = S.Layer(FxLayer.Travel);
            var card = slot >= 0 && slot < 5 ? HeroesFx.Card(slot) : Vector2.zero;
            var barLine = card + dn.barLost.offset;
            bool barHeld = false; float boltA = Mathf.Clamp01(k.drainBoltAlpha);
            S.Group(FxLayer.Screen, Vector2.zero, Mathf.Max(0.05f, until - from), (it, p) =>
            {
                if (seal)
                {
                    for (int i = 0; i < impact.childCount; i++)
                    {
                        var c = impact.GetChild(i) as RectTransform;
                        if (c == null || !c.gameObject.activeSelf) continue;
                        var img = c.GetComponent<Image>();
                        if (img != null && img.sprite == ringSp && (c.anchoredPosition - card).sqrMagnitude < 16) c.gameObject.SetActive(false);
                    }
                    for (int i = 0; i < numbers.childCount; i++)
                    {
                        var c = numbers.GetChild(i) as RectTransform;
                        if (c == null || !c.gameObject.activeSelf) continue;
                        var t = c.GetComponent<TextMeshProUGUI>(); if (t == null || t.text == null) continue;
                        if (!barHeld && barAt > 0 && t.text.StartsWith("bar -") && (c.anchoredPosition - barLine).sqrMagnitude < 3600)
                        {
                            barHeld = true; c.gameObject.SetActive(false);
                            string text = t.text; var bl = dn.barLost; var col = dn.barLostColour;
                            S.After(Mathf.Max(0, barAt - (from + it.age)), () => fx.Numbers.Pop(text, barLine, col, bl.size, bl.life, bl.rise, bl.popFrom), true);
                        }
                    }
                }
                if (drain)
                {
                    for (int i = 0; i < travel.childCount; i++)
                    {
                        var c = travel.GetChild(i) as RectTransform;
                        if (c == null || c.Find("streak") == null || c.GetComponent<CanvasGroup>() != null) continue;
                        for (int s = 0; s < 5; s++)
                            if ((c.anchoredPosition - (HeroesFx.Card(s) + new Vector2(0, -150))).sqrMagnitude < 16)
                            {
                                var cg = c.gameObject.AddComponent<CanvasGroup>(); cg.alpha = boltA; cg.blocksRaycasts = false; cg.interactable = false;
                                break;
                            }
                    }
                }
            }, Mathf.Max(0, from), true);
        }

        /// <summary>The Veil's SILENCED plate (BossStage.Hush, on the name strip) is white and lasts silencedLife.</summary>
        public override Color HushColour => Tuning<VeilTyrantTuning>.I.silencedColour;
        public override float HushLife => Tuning<VeilTyrantTuning>.I.silencedLife;

        // ------------------------------------------------------------------ mega

        /// <summary>
        /// Void Verdict. Wind-up: the veil parts, the brow eye opens, the corona opens into a void that swallows a ring of
        /// gold links while the scene darkens. Travel: the painted -fx chain (hook, padlock, bitten halo) is thrown down the
        /// verdict beam so its hook lands on the card (code fallback: a heavy code chain). Impact (weight 2): impact frames,
        /// a padlock seals the card, coins and links burst, a flat shockwave crosses the row. Aftermath: the hero's gem is
        /// torn out and pulled into the void while coins rain down.
        /// </summary>
        float Verdict(int target)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            float wind = 0.35f, travel = 0.15f, land = wind + travel;
            // a guard next to the marked hero takes a mega strike too (Rules.StrikeHero): the chain lands on the guard's card,
            // the head still turns to the marked one, and the silence below stays on the marked hero as in the rules
            int hit = HitSlot(target);
            var at = HeroesFx.CardTop(hit); float lx = Lx(HeroesFx.CardTop(target));
            look = lookWant = new Vector2(lx * 12, 6);
            Key(new BossPose { dy = 44, sy = 0.08f, rot = -lx * 3 }, wind * 0.9f, wind * 0.1f, 0.5f);
            S.After(wind, () => Key(new BossPose { dy = -16, sy = -0.07f, dx = -lx * 10 }, 0.05f, 0.15f, 0.45f), true);
            veilWant = 1; voidWant = 1; thirdWant = 1; megaGlow = 1; sceptreTarget = 30;
            S.After(land + 0.5f, () => { veilWant = 0; voidWant = 0; thirdWant = 0; sceptreTarget = 0; }, true);
            Fx.Dim(FxLayer.Back, Color.black, 0.6f, 1.3f, 0.3f, 0.3f, true);
            var corona = CoronaPlay;
            var m = Fx.Motes(GoldLit, Gold).Count(30); m.inward = 480; m.lifeMin = m.lifeMax = wind;
            Fx.Emit(FxLayer.Impact, corona, m);
            Fx.Ring(FxLayer.Impact, corona, Rose, 380, 120, wind, 2.5f, true);
            OrbitLinks(wind);
            bool plate = painted && art != null && art.fx != null;
            S.After(wind, () =>
            {
                var from = Posed ? StrikeFrom : CoronaPlay;
                float hold = 0.3f;
                if (!PaintedBeam(from, at, k.paintedBeamWidth, travel, hold, 0.2f))
                {
                    Beam(from, at, Rose, plate ? 240 : 300, 1.6f, travel, hold, 0.2f, 0);
                    Beam(from, at, Gold, 170, 2.4f, travel, hold, 0.2f, 0);
                    Beam(from, at, k.beamCoreColour, k.beamCoreWidth, k.beamCoreBright, travel, hold, 0.18f, 0, FxTex.Get(FxShape.Square), k.beamCoreAlpha);
                }
                Fx.Glow(FxLayer.Impact, from, Gold, 420, 0.3f, 3f);
            }, true);
            if (Posed) Streak(at, land, 1.7f);   // no painted chain plate over it: the figure throws the hook itself
            else if (plate) PlateThrow(at, wind, travel);
            else
            {
                float scale = k.megaScale, retract = 0.35f, holdT = 0.3f;
                float maxLen = (CoronaPlay - at).magnitude * 1.2f + 200;
                ChainBody(scale, maxLen, travel + holdT + retract, wind, 0, (c, t) =>
                {
                    c.a = CoronaPlay; c.b = at;
                    if (t < travel) { c.reach = Mathf.Pow(t / travel, 1.2f); c.whip = 0.4f; c.flare = 1; }
                    else if (t < travel + holdT) { c.reach = 1; c.whip = 0; c.flare = 1 - (t - travel) / holdT; }
                    else { float r = Mathf.Clamp01((t - travel - holdT) / retract); c.reach = 1 - Ease.InQuad(r); c.flare = 0; c.alpha = 1 - Ease.InQuad(Mathf.Clamp01((r - 0.6f) / 0.4f)); }
                    c.ctl = (c.a + c.b) * 0.5f + Vector2.down * k.slack * 0.6f * Mathf.Clamp01((t - travel - holdT) / retract);
                });
            }
            S.After(land, () =>
            {
                Land(at, 2);
                HeroFrame(Umber, at, Gold, HeroTargets(hit), 3, true); fx.FlashHero(hit);
                S.Shake(5, Vector2.down); S.HitStop(4); S.PostPulse(1f);
                // the two rings spread flat on the ledge at the feet and the shards and glints burst from the chest. Centred on
                // the body top they drew thin circles over the marked hero's face, under the padlock and the damage number
                // (p9_b3_mega_plate).
                var feet = HeroesFx.CardFeet(hit) + new Vector2(0, 10); var chest = HeroesFx.Card(hit);
                Behind(BossSheets.Bolt(HeroesFx.CardFeet(hit)));
                Behind(Abilities.ElementFx.Flash(FxLayer.Impact, at, k.biteFlash.y, 0.5f, Fx.Rand(0, 360), k.biteTint));   // gold light behind the figure where it bites
                Fx.Ring(FxLayer.Impact, feet, Gold, 60, 480, 0.4f, 3f, false, 0, 0.25f);
                // the row shockwave runs along the ledge too (it was 120 px over the body middle, at face height)
                Fx.Ring(FxLayer.Impact, feet, Rose, 80, k.rowWave, 0.45f, 2.5f, true, 0.06f, 0.22f);
                var sh = Fx.Shards(Gold, Rose).Count(26); sh.angle = 90; sh.arc = 200;
                Fx.Emit(FxLayer.Impact, chest, sh);
                Fx.Emit(FxLayer.Impact, chest, Fx.Glints(Color.white, GoldLit).Count(10));
                LinkDebris(at, k.strikeDebris + 6, 1.3f);
                var coins = Fx.Shards(GoldLit, Gold).Count(k.megaCoins); coins.shape = FxShape.Ring; coins.sizeMin = 22; coins.sizeMax = 38;
                coins.angle = 90; coins.arc = 140; coins.speedMin = 500; coins.speedMax = 1150; coins.gravity = 2100; coins.spin = 0; coins.lifeMin = 0.7f; coins.lifeMax = 1.1f;
                Fx.Emit(FxLayer.Impact, at, coins);
            }, true);
            // Void Verdict silences the hero it hits (MegaDef.Hush): the seal and the stolen gem, pulled into the void
            var h = TeamHero(target);
            if (D.Mega != null && D.Mega.Hush && h != null && h.Hp > 0)
            {
                var card = HeroesFx.Card(target);
                if (!Seal(card + k.sealAt, k.sealSize * 1.1f, land + 0.06f)) Padlock(card + k.padlockOffset, k.megaPadlock, land + 0.06f);
                Tame(target, land - 0.02f, land + 0.7f, true, false, land + 0.06f + k.padlockHold + k.padlockFade + k.barLostWait);
                var bar = card + k.barOffset; var grab = card + k.grabOffset;
                float start = land + 0.1f, hold = 0.2f, fly = 0.32f;
                StolenGem(h.C, k.silenceToken * 1.1f, start, hold + fly + k.tokenSink, t =>
                {
                    var up = bar + new Vector2(k.tokenSide, k.tokenLift);
                    if (t < hold) return Vector2.Lerp(grab, up, Ease.OutCubic(t / 0.1f));
                    float q = Ease.InQuad(Mathf.Clamp01((t - hold) / fly));
                    var dst = CoronaPlay; var ctl = new Vector2((up.x + dst.x) * 0.5f + (up.x < 540 ? -180 : 180), (up.y + dst.y) * 0.5f);
                    return Bez(up, ctl, dst, q);
                });
            }
            return land;
        }

        /// <summary>Wind-up of the mega: a ring of gold links circles the corona and spirals into the opening void.</summary>
        void OrbitLinks(float wind)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            int n = Mathf.Max(4, k.orbitLinks); float r0 = k.orbitFrom;
            var faceSz = k.linkSize * 0.9f; var edgeSz = new Vector2(faceSz.x * k.linkEdgeWidth, faceSz.y);
            var grp = S.Group(FxLayer.Impact, Vector2.zero, wind, null, 0, true);
            var links = new Image[n];
            for (int i = 0; i < n; i++) links[i] = Kid(grp.rt, "orbit", (i & 1) == 0 ? linkFaceSp : linkEdgeSp, null);
            grp.tick = (it, p) =>
            {
                var c = CoronaPlay;
                float r = Mathf.Lerp(r0, 24, Ease.InQuad(p)), spin = p * 4.5f;
                float a = Mathf.Clamp01(p / 0.15f) * (1 - Mathf.Clamp01((p - 0.85f) / 0.15f));
                for (int i = 0; i < n; i++)
                {
                    float th = Mathf.PI * 2 * i / n + spin;
                    var pt = c + new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * r;
                    Place(links[i], pt, ((i & 1) == 0 ? faceSz : edgeSz) * (1 - 0.6f * p), th * Mathf.Rad2Deg, new Color(1, 1, 1, a));
                }
            };
        }

        /// <summary>
        /// The painted Void Verdict plate (the -fx image: a gold chain from the top right ending in a rose hook, a padlock and
        /// the bitten halo on it). Pivoted on the hook tip and turned so its chain points back up the beam to the boss
        /// (mirrored for cards right of the boss), it slides down its own chain during travel so the hook lands on the card at
        /// the hit, holds, and fades. Sized so the chain reaches back to the boss.
        /// </summary>
        void PlateThrow(Vector2 at, float wind, float travel)
        {
            var k = Tuning<VeilTyrantTuning>.I;
            var sp = art.fx; var tr = sp.textureRect; float aspect = tr.width / tr.height;
            var tip = k.plateTipUV; var top = k.plateTopUV;
            // the chain axis in image units of height (x scaled by the aspect), and its lean from straight up, clockwise
            var axis = new Vector2((top.x - tip.x) * aspect, top.y - tip.y);
            float axisPerH = Mathf.Max(0.1f, axis.magnitude), lean = Mathf.Atan2(axis.x, axis.y) * Mathf.Rad2Deg;
            var boss = CoronaPlay; var toBoss = boss - at;
            float want = Mathf.Atan2(toBoss.x, toBoss.y) * Mathf.Rad2Deg;        // clockwise from straight up
            bool mirror = want < 0;
            float rot = mirror ? -lean - want : lean - want;                     // counter-clockwise turn so the chain points at the boss
            float h = Mathf.Clamp(toBoss.magnitude / axisPerH, k.plateHeight.x, k.plateHeight.y), w = h * aspect;
            var dir = toBoss.normalized; float slide = k.plateSlide, peak = k.plateAlpha, hold = k.plateHold, fade = Mathf.Max(0.05f, k.plateFade);
            float life = travel + hold + fade, start = wind - 0.02f;
            var it0 = S.Sprite(FxLayer.Impact, sp, at, new Vector2(w, h), new Color(1, 1, 1, 0), FxMat.Alpha(), life + 0.02f, (it, p) =>
            {
                float t = it.age - 0.02f;
                float e = Ease.OutCubic(Mathf.Clamp01(t / travel));
                float a = Mathf.Clamp01((t + 0.02f) / 0.06f) * (1 - Ease.InQuad(Mathf.Clamp01((t - travel - hold) / fade)));
                float punch = t > travel ? 1 + 0.05f * (1 - Mathf.Clamp01((t - travel) / 0.12f)) : 1;
                it.rt.anchoredPosition = at + dir * slide * (1 - e);
                it.rt.sizeDelta = new Vector2(w, h) * punch;
                it.img.color = new Color(1, 1, 1, peak * a);
            }, start, true);
            it0.rt.pivot = tip;
            it0.rt.localRotation = Quaternion.Euler(0, 0, rot);
            it0.rt.localScale = new Vector3(mirror ? -1 : 1, 1, 1);
            it0.rt.anchoredPosition = at + dir * slide;
        }
    }
}
