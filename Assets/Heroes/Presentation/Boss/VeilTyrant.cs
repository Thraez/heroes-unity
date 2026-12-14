using Heroes.VFX;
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
        // The figure and break images are cut-outs drawn at ArtW x ArtH body px, feet on the floor. Landmarks are normalized
        // image points (u from the left, v from the bottom) measured on the PNGs: the mask's eye line, the bitten halo's
        // centre, the crown tip and the hands (where the chains and padlocks gather). The break pose kneels, so it has its
        // own feet row and landmarks.
        const float ArtW = 440, ArtH = 660;
        const float FigW = 1168, FigH = 1752, BrkW = 1210, BrkH = 1815;
        const float FigFeetV = 1f - 1613f / FigH, BrkFeetV = 1f - 1606f / BrkH;        // lowest solid rows
        static readonly Vector2 FigEyeUV = Px(577, 385, FigW, FigH);      // between the mask's eye slits
        static readonly Vector2 FigHaloUV = Px(582, 348, FigW, FigH);     // centre of the bitten halo
        static readonly Vector2 FigCrownUV = Px(585, 144, FigW, FigH);    // tip of the tall crown spike
        static readonly Vector2 FigHandsUV = Px(585, 640, FigW, FigH);    // the chain bar and big padlock
        static readonly Vector2 BrkEyeUV = Px(664, 686, BrkW, BrkH);      // the one lit eye in the cracked mask
        static readonly Vector2 BrkHaloUV = Px(620, 460, BrkW, BrkH);
        static readonly Vector2 BrkCrownUV = Px(708, 240, BrkW, BrkH);
        static readonly Vector2 BrkHandsUV = Px(590, 1000, BrkW, BrkH);
        static Vector2 Px(float x, float y, float w, float h) => new Vector2(x / w, 1f - y / h);
        /// <summary>Multiply tint for the -bg backdrop: the hall is brighter than the fight wants.</summary>
        static readonly Color BgTint = new Color(0.5f, 0.42f, 0.5f, 1f);
        /// <summary>Seconds the -break pose stays after a mega break.</summary>
        const float BreakHold = 1.6f;

        HeroArtLibrary.Entry art; bool painted, showBroken; float brokenUntil = -1, megaSeen = -9;
        RectTransform holder; Image figure, brokenImg, artFlash; RawImage bgImg;
        Vector2 maskAt = MaskAt, coronaAt = CoronaAt, crownAt = new Vector2(0, 260), handsAt = new Vector2(0, -40);
        float eyeDx = 19;
        float megaGlow, coronaBoost, inhale, inhaleWant, voidOpen, voidWant, thirdOpen, thirdWant, flicker, coronaScale = 1, chimeTimer = 2f;

        protected override void Build()
        {
            if (robeSp == null) Paint();
            art = UseArt ? HeroArtLibrary.BossArt(BossName) : null;
            painted = art != null && art.figure != null;
            if (painted)
            {
                SetLandmarks(false);
                eyeDx = 10;
                if (art.bg != null) BuildBg();
            }
            Part("Aura", FxTex.Get(FxShape.Glow), new Vector2(0, 20), new Vector2(760, 660), null, FxMat.Add(1.3f), null, Fx.Hdr(Color.Lerp(Plum, Rose, 0.35f), painted ? 0.45f : 0.55f));
            Part("Shadow", FxTex.Get(FxShape.Glow), new Vector2(0, -272), new Vector2(500, 90), null, FxMat.Alpha(), null, new Color(0, 0, 0, 0.7f));
            coronaGlow = Part("Corona", FxTex.Get(FxShape.Glow), coronaAt, painted ? new Vector2(520, 520) : new Vector2(620, 620), null, FxMat.Add(2.4f), null, Fx.Hdr(Rose, 0.8f));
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
                holder.sizeDelta = Vector2.zero; holder.anchoredPosition = Vector2.zero;
                robe.enabled = false; robeFlash.enabled = false;
                figure = Part("Figure", art.figure, Vector2.zero, new Vector2(ArtW, ArtH), new Vector2(0.5f, FigFeetV), null, holder);
                if (art.broken != null)
                {
                    brokenImg = Part("Broken", art.broken, Vector2.zero, new Vector2(ArtW, ArtH), new Vector2(0.5f, BrkFeetV), null, holder);
                    brokenImg.enabled = false;
                }
                artFlash = Part("FigureFlash", art.figure, Vector2.zero, new Vector2(ArtW, ArtH), new Vector2(0.5f, FigFeetV), FxMat.Silhouette(2f), holder, new Color(1, 1, 1, 0));
                BuildHalo();
                BuildVoid();
            }

            var mask = Part("Mask", maskSp, maskAt, new Vector2(150, 188));
            maskRt = mask.rectTransform;
            maskFlash = Part("MaskFlash", maskSp, Vector2.zero, new Vector2(150, 188), null, FxMat.Silhouette(2f), maskRt, new Color(1, 1, 1, 0));
            // the code mask is replaced by the painting, but the glowing eyes stay as children of its transform
            if (painted) { mask.enabled = false; maskFlash.enabled = false; }
            var eyeSize = painted ? new Vector2(30, 14) : new Vector2(46, 22);
            eyeL = Part("EyeL", FxTex.Get(FxShape.Glow), new Vector2(-eyeDx, painted ? 0 : -5), eyeSize, null, FxMat.Add(3.2f), maskRt, Fx.Hdr(EyePink, 1));
            eyeR = Part("EyeR", FxTex.Get(FxShape.Glow), new Vector2(eyeDx, painted ? 0 : -5), eyeSize, null, FxMat.Add(3.2f), maskRt, Fx.Hdr(EyePink, 1));
            third = Part("ThirdEye", FxTex.Get(FxShape.Glow), new Vector2(0, painted ? 15 : 17), painted ? new Vector2(30, 20) : new Vector2(40, 26), null, FxMat.Add(4f), maskRt, Fx.Hdr(GoldLit, 1));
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
            var dust = Fx.Embers(GoldLit, Gold); dust.rate = 3f; dust.radius = painted ? 110 : 160; dust.speedMin = 10; dust.speedMax = 40; dust.gravity = -40; dust.sizeMin = 5; dust.sizeMax = 10;
            dust.lifeMin = 2f; dust.lifeMax = 3f; dust.intensity = 2f;
            dustPs = Fx.Attach(body, new Vector2(0, Size / 2 + coronaAt.y), dust, 2);
        }

        void BuildVoid()
        {
            float d = painted ? 190 : 340;
            voidDisc = Part("Void", FxTex.Get(FxShape.Dot), coronaAt, new Vector2(d, d), null, FxMat.Alpha(), null, new Color(0.02f, 0.01f, 0.02f, 0));
            voidRim = Part("VoidRim", FxTex.Get(FxShape.RingThin), coronaAt, new Vector2(d + 20, d + 20), null, FxMat.Add(3f), null, Fx.Hdr(Gold, 0));
        }

        void BuildHalo()
        {
            // painted: the bitten halo is in the figure, so this sprite is hidden and only its additive rim (it spins and pulses)
            // is kept, sized to the painted halo
            var halo = Part("Halo", haloSp, coronaAt, painted ? new Vector2(150, 150) : new Vector2(330, 330));
            haloRt = halo.rectTransform; halo.enabled = !painted;
            float r = painted ? 146 : 370;
            haloRim = Part("HaloRim", FxTex.Get(FxShape.Ring), Vector2.zero, new Vector2(r, r), null, FxMat.Add(2f), haloRt, Fx.Hdr(Rose, painted ? 0.35f : 0.6f));
        }

        /// <summary>True when the painted figure replaces the code body (art found and <see cref="UseArt"/> on).</summary>
        public bool Painted => painted;

        /// <summary>Body px (from the body centre) of a normalized point on a painted pose whose feet row is <paramref name="feetV"/>.</summary>
        static Vector2 ArtAtV(Vector2 uv, float feetV, float size) => new Vector2((uv.x - 0.5f) * ArtW, -size / 2 + (uv.y - feetV) * ArtH);

        void SetLandmarks(bool broken)
        {
            maskAt = ArtAtV(broken ? BrkEyeUV : FigEyeUV, broken ? BrkFeetV : FigFeetV, Size);
            coronaAt = ArtAtV(broken ? BrkHaloUV : FigHaloUV, broken ? BrkFeetV : FigFeetV, Size);
            crownAt = ArtAtV(broken ? BrkCrownUV : FigCrownUV, broken ? BrkFeetV : FigFeetV, Size);
            handsAt = ArtAtV(broken ? BrkHandsUV : FigHandsUV, broken ? BrkFeetV : FigFeetV, Size);
        }

        /// <summary>The -bg hall behind the boss, cropped to the boss panel (1000x700 play px centred 65 px above the boss
        /// centre) by uvRect so the floor meets the boss's feet, and tinted darker.</summary>
        void BuildBg()
        {
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(root, false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1000, 700); rt.anchoredPosition = new Vector2(0, 65);
            bgImg = go.GetComponent<RawImage>(); bgImg.raycastTarget = false;
            var tex = art.bg.texture; var tr = art.bg.textureRect;
            bgImg.texture = tex;
            // 1000 px wide shows the whole width (1024); 700 px tall is 717 of 1536 rows. Rows 383..1100 from the top: the arches
            // and the sun disc's lower edge up top, the dark floor at the bottom where the feet stand.
            float h = 700f / (1000f * tr.height / tr.width);
            float y0 = 1f - 1100f / 1536f;
            bgImg.uvRect = new Rect(tr.x / tex.width, tr.y / tex.height + y0 * tr.height / tex.height, tr.width / tex.width, h * tr.height / tex.height);
            bgImg.color = BgTint;
        }

        /// <summary>Shows the break pose (or the standing figure) at once, moving the eyes, corona and crown to its landmarks.
        /// Instant, so an impact frame taken on the same frame silhouettes the right pose.</summary>
        void SetBroken(bool on)
        {
            if (!painted || brokenImg == null || showBroken == on) return;
            showBroken = on;
            figure.enabled = !on; brokenImg.enabled = on;
            artFlash.sprite = on ? art.broken : art.figure;
            artFlash.rectTransform.pivot = new Vector2(0.5f, on ? BrkFeetV : FigFeetV);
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
            const float life = 0.6f, full = 300f, w = 1080f;
            var sp = art.cutin; var tex = sp.texture; var tr = sp.textureRect;
            float imgH = w * tr.height / tr.width;                 // 720 px tall at full width
            const float eyeV = 1f - 271f / 1024f;                  // the bright eye, from the bottom
            var grp = S.Group(FxLayer.CineFront, new Vector2(540, Centre.y + 20), life, null, 0, true);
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
                float open = t < 0.08f ? Ease.OutCubic(t / 0.08f) : t > life - 0.12f ? 1 - Ease.InQuad((t - (life - 0.12f)) / 0.12f) : 1;
                float h = full * open;
                rt.sizeDelta = new Vector2(w, h);
                float uw = 0.92f, uh = h / imgH * uw, ux = 0.08f - 0.06f * p;   // slow pan to the left, keeping the eye in frame
                float uy = Mathf.Clamp(eyeV - uh / 2, 0, 1 - uh);
                ri.uvRect = new Rect((tr.x + ux * tr.width) / tex.width, (tr.y + uy * tr.height) / tex.height, uw * tr.width / tex.width, uh * tr.height / tex.height);
                var edgeCol = Fx.Hdr(Color.Lerp(Rose, Color.white, 0.3f), open > 0.02f ? 0.9f : 0);
                top.rectTransform.sizeDelta = bot.rectTransform.sizeDelta = new Vector2(w, 6);
                top.rectTransform.anchoredPosition = new Vector2(0, h / 2 + 3); bot.rectTransform.anchoredPosition = new Vector2(0, -h / 2 - 3);
                top.color = bot.color = edgeCol;
                prt.sizeDelta = new Vector2(w, h);
                pim.color = Fx.Hdr(new Color(1f, 0.9f, 1f), 0.7f * (1 - Mathf.Clamp01(t / 0.12f)));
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
        Vector2 Orb => painted ? BodyToPlay(crownAt + new Vector2(0, 8)) : PartToPlay(sceptreRt, new Vector2(0, 184));
        Vector2 CoronaPlay => BodyToPlay(coronaAt);

        protected override BossPose Idle(float t)
        {
            var p = base.Idle(t);
            p.rot += lean; p.dx -= lean * 3f;
            return p;
        }

        protected override void TickParts(float dt)
        {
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
            maskRt.anchoredPosition = maskAt + new Vector2(0, Size / 2) + (painted ? look * 0.25f : look);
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
            coronaGlow.color = Fx.Hdr(Rose, (0.7f + 0.6f * megaGlow + 0.8f * coronaBoost) * pulse * fl);
            float cs = coronaScale * (1 + 0.45f * megaGlow + 0.25f * coronaBoost - 0.22f * inhale);
            coronaGlow.rectTransform.localScale = Vector3.one * cs;
            haloRt.localScale = Vector3.one * coronaScale * (1 + 0.2f * megaGlow - 0.1f * inhale);
            haloRt.anchoredPosition = coronaAt + new Vector2(0, Size / 2) + look * 0.5f;
            haloRt.localRotation = Quaternion.Euler(0, 0, time * 6f + 30f * megaGlow * Mathf.Sin(time * 3f));
            // painted: the art has its own halo, so the code rim only rises with the mega glow and corona beats
            haloRim.color = Fx.Hdr(Rose, ((painted ? 0.12f : 0.5f) + 0.7f * megaGlow + 0.6f * coronaBoost) * fl);
            voidDisc.color = new Color(0.02f, 0.01f, 0.02f, (painted ? 0.6f : 0.92f) * voidOpen);   // painted: it sits over the face, so it stays see-through
            voidDisc.rectTransform.localScale = Vector3.one * (0.2f + 0.9f * voidOpen);
            voidRim.color = Fx.Hdr(Gold, 1.2f * voidOpen);
            voidRim.rectTransform.localScale = Vector3.one * (0.25f + 0.95f * voidOpen) * (1 + 0.03f * Mathf.Sin(time * 20));

            var eyeCol = Fx.Hdr(EyePink, 0.85f + 0.15f * Mathf.Sin(time * 2.6f) + 0.5f * megaGlow);
            eyeL.color = eyeCol; eyeR.color = eyeCol;
            var es = new Vector3(eyePulse * (1 + 0.2f * (1 - eyeNarrow)), eyePulse * eyeNarrow, 1);
            eyeL.rectTransform.localScale = es; eyeR.rectTransform.localScale = es;
            third.rectTransform.localScale = new Vector3(1 + 0.3f * thirdOpen, thirdOpen * 1.3f, 1);
            third.color = Fx.Hdr(GoldLit, 0.6f + 0.6f * thirdOpen);

            // idle chime: a glint runs down one chain now and then
            chimeTimer -= dt;
            if (chimeTimer <= 0 && !dead && !fx.Cine.Active)
            {
                chimeTimer = Random.Range(1.6f, 3.2f);
                int i = Random.Range(0, chains.Length);
                var g = Fx.Glints(Color.white, GoldLit).Count(1); g.sizeMin = 26; g.sizeMax = 40; g.speedMax = 20;
                // painted: a glint somewhere on the hanging chains of the figure
                var at = painted ? BodyToPlay(handsAt + new Vector2(Random.Range(-60f, 60f), -Random.Range(0f, 200f)))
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

        public override void OnMegaBreak()
        {
            brokenUntil = time + BreakHold; SetBroken(true);   // before the impact frame BossStage takes next
            base.OnMegaBreak();
            voidWant = 0; thirdWant = 0; veilWant = 0; megaGlow = 0; flicker = 0.6f;
            var b = Fx.Shards(Gold, Rose).Count(12); b.radius = 140;
            Fx.Emit(FxLayer.Impact, CoronaPlay, b);
        }

        public override void OnBreak()
        {
            base.OnBreak();
            flicker = 0.8f; chainVel += 90; sceptreVel -= 300;
        }

        public override float Die()
        {
            dead = true; SetBroken(true);   // before base.Die takes its impact frame
            if (dustPs != null) dustPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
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

        public override float Attack(string kind, int target, bool sweep, bool mega)
        {
            if (target < 0 || target > 4) target = 2;
            // the rules send Void Verdict as kind "mega"; the mega flag alone can be stale (next plan), so dispatch on kind
            switch (kind)
            {
                case "mega": return Verdict(target);
                case "silence": return Silence(target);
                case "drain": return Drain();
                default: return Judgment(target);
            }
        }

        static float Lx(Vector2 at) => Mathf.Clamp((at.x - 540) / 400f, -1, 1);

        /// <summary>A straight beam from a to b that grows over <paramref name="grow"/>, holds and thins out.</summary>
        void Beam(Vector2 a, Vector2 b, Color col, float width, float intensity, float grow, float hold, float fade, float delay, Sprite tex = null)
        {
            var dir = (b - a); float len = dir.magnitude; dir /= Mathf.Max(1, len);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            S.Sprite(FxLayer.Travel, tex != null ? tex : FxTex.Get(FxShape.Glow), a, new Vector2(0, width), Fx.Hdr(col, 1), FxMat.Add(intensity), grow + hold + fade, (it, p) =>
            {
                float t = it.age, k = Mathf.Clamp01(t / grow), e = Ease.InQuad(k) * 0.6f + k * 0.4f;
                float f = Mathf.Clamp01((t - grow - hold) / fade);
                float l = len * e;
                it.rt.anchoredPosition = a + dir * l * 0.5f;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.sizeDelta = new Vector2(Mathf.Max(1, l + width * 0.3f), width * (1 - 0.8f * f));
                it.img.color = Fx.Hdr(col, 1 - f);
            }, delay, true);
        }

        /// <summary>Strike: the sceptre rises, its rose orb flares and a gold judgment ray lands on the card.</summary>
        float Judgment(int target)
        {
            float wind = 0.18f, travel = 0.16f, land = wind + travel;
            var at = HeroesFx.CardTop(target); float lx = Lx(at);
            look = lookWant = new Vector2(lx * 16, -9);
            Key(new BossPose { dy = 10, sy = -0.06f, dx = lx * 16, rot = -lx * 4 }, wind * 0.8f, wind * 0.2f + 0.05f, 0.35f);
            sceptreTarget = 18;
            S.After(wind, () => { sceptreTarget = -lx * 22; S.After(0.3f, () => sceptreTarget = 0, true); }, true);
            S.After(wind * 0.6f, () => Fx.Glow(FxLayer.Impact, Orb, Rose, 200, wind * 0.6f, 3f), true);
            S.After(wind, () =>
            {
                var from = Orb;
                Beam(from, at, Gold, 110, 2f, travel, 0.08f, 0.15f, 0);
                Beam(from, at, GoldLit, 26, 3.6f, travel, 0.08f, 0.12f, 0, FxTex.Get(FxShape.Square));
                Fx.Bolt(FxLayer.Travel, from, at, Rose, travel, 80, 0, null, FxShape.Star, 3f, 6, 0, true, true);
            }, true);
            S.After(land, () =>
            {
                Land(at, 1);
                Fx.Ring(FxLayer.Impact, at, Rose, 30, 240, 0.3f, 2.5f, true);
                var sh = Fx.Shards(Gold, Rose).Count(12); sh.angle = 90; sh.arc = 200;
                Fx.Emit(FxLayer.Impact, at, sh);
                Fx.Emit(FxLayer.Impact, at, Fx.Glints(Color.white, GoldLit).Count(6));
            }, true);
            return land;
        }

        /// <summary>Silence: the eyes narrow, the veil reaches down in a curved tendril and wraps the card.</summary>
        float Silence(int target)
        {
            float wind = 0.16f, travel = 0.16f, land = wind + travel;
            var card = HeroesFx.Card(target); float lx = Lx(card);
            float sgn = lx < -0.05f ? -1 : lx > 0.05f ? 1 : (target < 2 ? -1 : 1);
            look = lookWant = new Vector2(lx * 16, -10);
            Key(new BossPose { dy = 6, sy = -0.03f, dx = lx * 20, rot = -lx * 5 }, wind, travel, 0.4f);
            eyeNarrowWant = 0.25f; chainReach = sgn;
            S.After(land + 0.25f, () => { eyeNarrowWant = 1; chainReach = 0; }, true);
            // the tendril: a dark veil ribbon with a rose core along a bezier with one bend, drawn out from the veil's edge
            var from = BodyToPlay(painted ? handsAt + new Vector2(sgn * 60, -40) : new Vector2(sgn * 110, -60));
            var to = card + new Vector2(0, 80);
            var mid = (from + to) * 0.5f; var perp = new Vector2(-(to - from).y, (to - from).x).normalized;
            var ctl = mid + perp * 220 * -sgn + new Vector2(0, 120);
            const int N = 22;
            for (int i = 0; i < N; i++)
            {
                float u = (i + 1f) / N, appear = wind + travel * u;
                var pt = (1 - u) * (1 - u) * from + 2 * (1 - u) * u * ctl + u * u * to;
                float w = Mathf.Lerp(80, 40, u);
                float gone = land + 0.15f + 0.3f * (1 - u);   // retracts from the boss end
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Dot), pt, new Vector2(w, w), new Color(Plum.r, Plum.g, Plum.b, 0), FxMat.Alpha(), gone - appear + 0.15f, (it, p) =>
                {
                    float a = Mathf.Clamp01(it.age / 0.04f) * (1 - Mathf.Clamp01((it.age - (gone - appear)) / 0.15f));
                    it.img.color = new Color(Plum.r * 0.8f, Plum.g * 0.8f, Plum.b * 0.8f, 0.85f * a);
                    it.rt.anchoredPosition = pt + perp * 8 * Mathf.Sin(it.age * 18 + u * 9);
                }, appear, true);
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), pt, new Vector2(w * 0.55f, w * 0.55f), Fx.Hdr(Rose, 0), FxMat.Add(2.4f), gone - appear + 0.15f, (it, p) =>
                {
                    float a = Mathf.Clamp01(it.age / 0.04f) * (1 - Mathf.Clamp01((it.age - (gone - appear)) / 0.15f));
                    it.img.color = Fx.Hdr(Rose, a);
                    it.rt.anchoredPosition = pt + perp * 8 * Mathf.Sin(it.age * 18 + u * 9);
                }, appear, true);
            }
            S.After(land, () =>
            {
                Land(to, 1);
                // the veil wraps the card twice: two tilted ellipses that spin in and tighten
                for (int k = 0; k < 2; k++)
                {
                    float tiltDeg = k == 0 ? 18 : -18, ph = k * 3.1f, spinDir = k == 0 ? 1 : -1;
                    S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), card + new Vector2(0, 40), new Vector2(300, 110), Fx.Hdr(Rose, 1), FxMat.Add(2.4f), 0.5f, (it, p) =>
                    {
                        float e = Ease.OutCubic(p);
                        it.rt.sizeDelta = new Vector2(Mathf.Lerp(320, 230, e), Mathf.Lerp(130, 70, e) * (0.7f + 0.3f * Mathf.Sin(it.age * 30 + ph)));
                        it.rt.localRotation = Quaternion.Euler(0, 0, tiltDeg + 40 * (1 - e) * spinDir);
                        it.img.color = Fx.Hdr(Color.Lerp(Rose, Gold, p), 1 - Ease.InQuad(p));
                    }, k * 0.05f, true);
                }
                var m = Fx.Motes(Rose, Plum).Count(10); m.inward = 160; m.intensity = 2f;
                Fx.Emit(FxLayer.Impact, card + new Vector2(0, 40), m);
            }, true);
            return land;
        }

        /// <summary>Drain: the corona inhales, gold threads reach every card and a pulse runs across the row.</summary>
        float Drain()
        {
            float reach = 0.2f;
            look = lookWant = new Vector2(0, 8);
            Key(new BossPose { dy = 22, sy = 0.05f }, reach, 0.4f, 0.4f);
            veilWant = 0.35f; inhaleWant = 1; sceptreTarget = 25;
            S.After(0.6f, () => { veilWant = 0; inhaleWant = 0; sceptreTarget = 0; coronaBoost = 1; Fx.Glow(FxLayer.Impact, CoronaPlay, Rose, 520, 0.35f, 2.5f); }, true);
            var corona = CoronaPlay;
            for (int s = 0; s < 5; s++)
            {
                int k = s;
                var bar = HeroesFx.CardTop(k) + new Vector2(0, -40);
                Beam(corona, bar, Gold, 8, 2.4f, reach, 0.35f, 0.15f, 0.02f * k, FxTex.Get(FxShape.Square));
                Beam(corona, bar, Gold, 40, 1.4f, reach, 0.35f, 0.15f, 0.02f * k);
                S.After(reach + 0.045f * k, () =>
                {
                    var at = HeroesFx.Card(k) + new Vector2(0, 60);
                    Fx.Ring(FxLayer.Impact, at, Rose, 60, 200, 0.3f, 2.2f, true);
                    Fx.Glow(FxLayer.Impact, at, Gold, 240, 0.25f, 2f);
                    var mo = Fx.Embers(GoldLit, Gold).Count(6); mo.gravity = -500; mo.radius = 50; mo.lifeMin = 0.4f; mo.lifeMax = 0.6f;
                    Fx.Emit(FxLayer.Impact, at, mo);
                }, true);
            }
            // a slow rumble, not a jolt
            S.After(reach, () => S.Shake(1), true);
            S.After(reach + 0.33f, () => S.Shake(1), true);
            return reach;
        }

        /// <summary>Void Verdict: the veil parts, the brow eye opens, the corona opens into a void and fires a verdict beam.</summary>
        float Verdict(int target)
        {
            float wind = 0.35f, travel = 0.15f, land = wind + travel;
            var at = HeroesFx.CardTop(target); float lx = Lx(at);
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
            S.After(wind, () =>
            {
                var from = CoronaPlay;
                float hold = 0.3f;
                Beam(from, at, Rose, 300, 1.6f, travel, hold, 0.2f, 0);
                Beam(from, at, Gold, 170, 2.4f, travel, hold, 0.2f, 0);
                Beam(from, at, Color.Lerp(GoldLit, Color.white, 0.5f), 44, 4f, travel, hold, 0.18f, 0, FxTex.Get(FxShape.Square));
                Fx.Glow(FxLayer.Impact, from, Gold, 420, 0.3f, 3f);
                Fx.SpeedLines(FxLayer.Impact, from, Gold, 16, 0.3f, 200, 900, 2f);
            }, true);
            S.After(land, () =>
            {
                Land(at, 2);
                Fx.ImpactFrame(Umber, at, Gold, new[] { fx.CardRect(target) }, 3, true);
                S.Shake(5, Vector2.down); S.HitStop(4); S.PostPulse(1f);
                Fx.Ring(FxLayer.Impact, at, Gold, 60, 480, 0.4f, 3f);
                Fx.Ring(FxLayer.Impact, at, Rose, 40, 340, 0.35f, 2.5f, true, 0.04f);
                var sh = Fx.Shards(Gold, Rose).Count(26); sh.angle = 90; sh.arc = 200;
                Fx.Emit(FxLayer.Impact, at, sh);
                Fx.Emit(FxLayer.Impact, at, Fx.Glints(Color.white, GoldLit).Count(10));
            }, true);
            return land;
        }
    }
}
