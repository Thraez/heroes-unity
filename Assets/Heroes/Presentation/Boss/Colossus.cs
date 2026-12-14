using Heroes.VFX;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Bosses
{
    /// <summary>
    /// The Hollow Colossus (Grove). Art direction section 3: a huge hollow trunk of a body with a splintered crown, one
    /// oversized bark arm, no head, a single glowing knot for an eye. Dead bark and moss outside; rot-violet light inside
    /// the hollow and the knot. Strike: the knot swivels to the card, the arm rears and a giant bark fist drops down that
    /// column. Sweep: the arm swings flat across the row shedding splinters. Mega (Hollow Crush): the arm tears back like
    /// a drawn root with moss burning, then a fist 1.5 cards wide.
    /// </summary>
    public sealed class Colossus : BossView
    {
        public override string BossName => "The Hollow Colossus";

        static readonly Color Bark = new Color(0.30f, 0.24f, 0.18f), BarkDark = new Color(0.13f, 0.10f, 0.08f);
        static readonly Color Moss = new Color(0.36f, 0.56f, 0.22f), MossLit = new Color(0.56f, 0.83f, 0.37f);
        static readonly Color Rot = new Color(0.76f, 0.36f, 1f);   // #c25bff
        static Sprite trunkSp, armSp, fistSp;

        Image trunk, trunkFlash, arm, armFlash, rotLight, eye, eyeCore, aura;
        RectTransform armRt; float armRot, armTarget, armVel; Vector2 eyeOff;
        ParticleSystem leaves;
        float megaGlow;
        /// <summary>Use the painted art from <see cref="HeroArtLibrary"/> when it is there. False forces the code-painted body
        /// (tests flip it for a fallback capture). Each slot is checked on its own, so a missing bg or cutin just drops that part.</summary>
        public static bool UseArt = true;

        // ------------------------------------------------------------------ painted art
        // The figure and break images are 1024x1536 cut-outs drawn at ArtW x ArtH body px, feet on the floor. Landmarks are
        // normalized image points (u from the left, v from the bottom) read off the art: the knot eye, the hollow, the
        // shoulder of the big arm and the crown tip. The break pose sags, so it has its own feet row and landmarks.
        const float ArtW = 400, ArtH = 600;
        const float FigFeetV = 0.0423f, BrkFeetV = 0.0840f;                 // lowest solid row: 1471 and 1407 of 1536
        static readonly Vector2 FigEyeUV = new Vector2(0.586f, 0.779f);      // knot eye centre, px (600, 339)
        static readonly Vector2 FigHollowUV = new Vector2(0.611f, 0.578f);   // hollow centre, px (626, 648)
        static readonly Vector2 FigShoulderUV = new Vector2(0.293f, 0.740f); // big arm shoulder, px (300, 400)
        static readonly Vector2 FigCrownUV = new Vector2(0.586f, 0.928f);    // crown splinters, px (600, 110)
        static readonly Vector2 BrkEyeUV = new Vector2(0.750f, 0.608f);      // knot eye in the break pose, px (768, 602)
        static readonly Vector2 BrkHollowUV = new Vector2(0.527f, 0.492f);   // split hollow in the break pose, px (540, 780)
        /// <summary>Multiply tint for the -bg backdrop: the painting is brighter and greener than the fight wants.</summary>
        static readonly Color BgTint = new Color(0.42f, 0.36f, 0.48f, 1f);
        /// <summary>Seconds the -break pose stays after a mega break.</summary>
        const float BreakHold = 1.6f;

        HeroArtLibrary.Entry art; bool painted, showBroken, dead; float brokenUntil = -1;
        RectTransform holder; Image figure, brokenImg, artFlash; RawImage bgImg;
        Vector2 eyeAt = EyeAt, hollowAt = Hollow, shoulderAt = Shoulder, crownAt = new Vector2(-20, 225);
        // telegraph (lives under the board fx layer, owned by this view)
        RectTransform tele; Image[] crackSeg; Image crackHead, crackPulse, sweepLine, sweepGlow;
        float crackP, sweepP, armLift, teleX = 540, lastDt = 0.016f;
        // mega cracks painted over the trunk: rot violet for charge, moss green for break progress
        readonly List<Image> chargeSegs = new List<Image>(), splitSegs = new List<Image>();
        readonly List<float> chargeW = new List<float>(), splitW = new List<float>();
        readonly List<Vector2> crackMids = new List<Vector2>();
        float chargeLvl, splitLvl, megaSeen = -9, limpUntil, flickerUntil, dieT = -1;
        Image dieSplit;
        static readonly Vector2 Shoulder = new Vector2(120, 120), EyeAt = new Vector2(10, 150), Hollow = new Vector2(-20, 10);

        protected override void Build()
        {
            if (trunkSp == null) Paint();
            art = UseArt ? HeroArtLibrary.BossArt(BossName) : null;
            painted = art != null && art.figure != null;
            if (painted)
            {
                eyeAt = ArtAt(FigEyeUV, FigFeetV); hollowAt = ArtAt(FigHollowUV, FigFeetV);
                shoulderAt = ArtAt(FigShoulderUV, FigFeetV); crownAt = ArtAt(FigCrownUV, FigFeetV);
                if (art.bg != null) BuildBg();
            }
            // a dim rot-violet rim behind the painted figure so it reads over the backdrop; the code body keeps its moss aura
            aura = painted
                ? Part("Aura", FxTex.Get(FxShape.Glow), new Vector2(0, 0), new Vector2(720, 760), null, FxMat.Add(1.3f), null, Fx.Hdr(new Color(0.32f, 0.16f, 0.42f), 0.5f))
                : Part("Aura", FxTex.Get(FxShape.Glow), new Vector2(0, 10), new Vector2(760, 640), null, FxMat.Add(1.3f), null, Fx.Hdr(new Color(0.25f, 0.4f, 0.15f), 0.55f));
            Part("Shadow", FxTex.Get(FxShape.Glow), new Vector2(10, -270), new Vector2(520, 90), null, FxMat.Alpha(), null, new Color(0, 0, 0, 0.7f));
            if (painted)
            {
                // the painted parts lean about the feet with the (hidden) arm spring, so they live under one holder, made after
                // the aura and shadow so it draws over them
                var hg = new GameObject("Painted", typeof(RectTransform));
                holder = (RectTransform)hg.transform; holder.SetParent(body, false);
                holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0f); holder.pivot = new Vector2(0.5f, 0f);
                holder.sizeDelta = Vector2.zero; holder.anchoredPosition = Vector2.zero;
            }
            rotLight = PartP("RotLight", FxTex.Get(FxShape.Glow), hollowAt, painted ? new Vector2(210, 300) : new Vector2(260, 330), FxMat.Add(2.6f), Fx.Hdr(Rot, 0.9f));
            trunk = Part("Trunk", trunkSp, new Vector2(-20, -20), new Vector2(390, 520));
            trunkFlash = Part("TrunkFlash", trunkSp, new Vector2(-20, -20), new Vector2(390, 520), null, FxMat.Silhouette(2f), null, new Color(1, 1, 1, 0));
            if (painted)
            {
                figure = Part("Figure", art.figure, Vector2.zero, new Vector2(ArtW, ArtH), new Vector2(0.5f, FigFeetV), null, holder);
                if (art.broken != null)
                {
                    brokenImg = Part("Broken", art.broken, Vector2.zero, new Vector2(ArtW, ArtH), new Vector2(0.5f, BrkFeetV), null, holder);
                    brokenImg.enabled = false;
                }
                artFlash = Part("FigureFlash", art.figure, Vector2.zero, new Vector2(ArtW, ArtH), new Vector2(0.5f, FigFeetV), FxMat.Silhouette(2f), holder, new Color(1, 1, 1, 0));
            }
            // the hollow's inner glow sits over the dark cavity (the painted hollow already glows, so it is softer there)
            var hollowGlow = PartP("HollowGlow", FxTex.Get(FxShape.Glow), hollowAt + new Vector2(0, -30), painted ? new Vector2(120, 180) : new Vector2(150, 200), FxMat.Add(3f), Fx.Hdr(Rot, painted ? 0.35f : 0.8f));
            hollowGlowRt = hollowGlow.rectTransform;
            eye = PartP("Knot", FxTex.Get(FxShape.Glow), eyeAt, painted ? new Vector2(96, 96) : new Vector2(120, 120), FxMat.Add(3f), Fx.Hdr(Rot, 1));
            eyeCore = PartP("KnotCore", FxTex.Get(FxShape.Dot), eyeAt, painted ? new Vector2(22, 22) : new Vector2(30, 30), FxMat.Add(4f), Fx.Hdr(new Color(1f, 0.85f, 1f), 1));
            arm = Part("Arm", armSp, Shoulder, new Vector2(240, 480), new Vector2(0.5f, 0.92f));
            armRt = arm.rectTransform;
            armFlash = Part("ArmFlash", armSp, Vector2.zero, new Vector2(240, 480), null, FxMat.Silhouette(2f), armRt, new Color(1, 1, 1, 0));
            armFlash.rectTransform.anchorMin = armFlash.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            Targets = painted ? new[] { figure.rectTransform } : new[] { trunk.rectTransform, armRt };

            var lf = Fx.Embers(MossLit, Moss); lf.shape = FxShape.Leaf; lf.rate = 2.5f; lf.gravity = 90; lf.speedMin = 10; lf.speedMax = 50; lf.sizeMin = 14; lf.sizeMax = 22;
            lf.lifeMin = 2.5f; lf.lifeMax = 3.5f; lf.spin = 200; lf.additive = false; lf.intensity = 1f; lf.radius = 120; lf.noise = 30;
            leaves = Fx.Attach(body, crownAt + new Vector2(0, Size / 2 + 5), lf, 2);

            // cracks over the trunk (hidden until a mega charges)
            var addRot = FxMat.Add(3f); var addMoss = FxMat.Add(2.5f);
            if (painted)
            {
                // drawn along bark in the figure (image px), clear of the painted hollow and the moss
                Poly(Img(660, 240, 640, 300, 668, 350, 650, 410), addRot, chargeSegs, chargeW, 8);
                Poly(Img(650, 940, 680, 1000, 655, 1060, 690, 1130), addRot, chargeSegs, chargeW, 8);
                Poly(Img(470, 560, 430, 620, 455, 690, 420, 760), addRot, chargeSegs, chargeW, 7);
                Poly(Img(780, 560, 800, 640, 775, 720, 805, 800), addRot, chargeSegs, chargeW, 7);
                Poly(Img(820, 860, 790, 920, 815, 990), addMoss, splitSegs, splitW, 6);
                Poly(Img(400, 820, 440, 880, 410, 950), addMoss, splitSegs, splitW, 6);
                Poly(Img(560, 430, 520, 470, 540, 520), addMoss, splitSegs, splitW, 6);
            }
            else
            {
                Poly(new[] { new Vector2(-20, 95), new Vector2(-45, 140), new Vector2(-30, 185), new Vector2(-62, 232) }, addRot, chargeSegs, chargeW, 9);
                Poly(new[] { new Vector2(0, -90), new Vector2(22, -140), new Vector2(4, -192), new Vector2(34, -255) }, addRot, chargeSegs, chargeW, 9);
                Poly(new[] { new Vector2(-62, 0), new Vector2(-112, 26), new Vector2(-138, -18), new Vector2(-178, -30) }, addRot, chargeSegs, chargeW, 8);
                Poly(new[] { new Vector2(30, 22), new Vector2(82, 46), new Vector2(112, 8), new Vector2(152, 30) }, addRot, chargeSegs, chargeW, 8);
                Poly(new[] { new Vector2(86, 170), new Vector2(98, 118), new Vector2(80, 66), new Vector2(104, 14) }, addMoss, splitSegs, splitW, 7);
                Poly(new[] { new Vector2(-124, 150), new Vector2(-104, 96), new Vector2(-130, 40) }, addMoss, splitSegs, splitW, 7);
                Poly(new[] { new Vector2(62, -110), new Vector2(92, -160), new Vector2(66, -214) }, addMoss, splitSegs, splitW, 7);
            }
            dieSplit = Part("DieSplit", FxTex.Get(FxShape.Square), new Vector2(-20, -20), new Vector2(0, 520), null, FxMat.Add(3f), null, new Color(Rot.r, Rot.g, Rot.b, 0));
            dieSplit.enabled = !(painted && art.broken != null);   // the painted break pose carries its own split
            BuildTele();
            ShowCodeBody(!painted);
        }
        RectTransform hollowGlowRt;

        /// <summary>Body px (from the body centre) of a normalized point on a painted pose whose feet row is <paramref name="feetV"/>.</summary>
        Vector2 ArtAt(Vector2 uv, float feetV) => new Vector2((uv.x - 0.5f) * ArtW, -Size / 2 + (uv.y - feetV) * ArtH);

        /// <summary>Body px of figure image px pairs (x, y from the top), for crack lines drawn on the painting.</summary>
        Vector2[] Img(params float[] xy)
        {
            var r = new Vector2[xy.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = ArtAt(new Vector2(xy[i * 2] / 1024f, 1f - xy[i * 2 + 1] / 1536f), FigFeetV);
            return r;
        }

        /// <summary>A part at body px <paramref name="pos"/>: under the painted holder (so it leans with the figure) when the art is
        /// on, else straight under the body. Both place it the same way, from the body's bottom centre.</summary>
        Image PartP(string name, Sprite sp, Vector2 pos, Vector2 size, Material mat, Color col)
            => painted ? Part(name, sp, pos + new Vector2(0, Size / 2), size, null, mat, holder, col) : Part(name, sp, pos, size, null, mat, null, col);

        /// <summary>The -bg painting behind the boss, cropped to the boss panel (1000x700 play px centred 65 px above the boss
        /// centre) by uvRect, with the forest floor at the boss's feet, and tinted darker and less green.</summary>
        void BuildBg()
        {
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(root, false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1000, 700); rt.anchoredPosition = new Vector2(0, 65);
            bgImg = go.GetComponent<RawImage>(); bgImg.raycastTarget = false;
            var tex = art.bg.texture; var tr = art.bg.textureRect;
            bgImg.texture = tex;
            // 1000 px wide shows the whole width; 700 px tall is 717 of 1536 rows. Rows 380..1097 from the top: the canopy light
            // up top, the mossy clearing at the bottom where the feet stand.
            float h = 700f / (1000f * tr.height / tr.width);
            float y0 = 1f - 1097f / 1536f;
            bgImg.uvRect = new Rect(tr.x / tex.width, tr.y / tex.height + y0 * tr.height / tex.height, tr.width / tex.width, h * tr.height / tex.height);
            bgImg.color = BgTint;
        }

        /// <summary>Shows the break pose (or the standing figure) at once, moving the knot and hollow to its landmarks. Instant,
        /// so an impact frame taken on the same frame silhouettes the right pose.</summary>
        void SetBroken(bool on)
        {
            if (!painted || brokenImg == null || showBroken == on) return;
            showBroken = on;
            figure.enabled = !on; brokenImg.enabled = on;
            artFlash.sprite = on ? art.broken : art.figure;
            artFlash.rectTransform.pivot = new Vector2(0.5f, on ? BrkFeetV : FigFeetV);
            Targets = new[] { (on ? brokenImg : figure).rectTransform };
            eyeAt = on ? ArtAt(BrkEyeUV, BrkFeetV) : ArtAt(FigEyeUV, FigFeetV);
            hollowAt = on ? ArtAt(BrkHollowUV, BrkFeetV) : ArtAt(FigHollowUV, FigFeetV);
            rotLight.rectTransform.anchoredPosition = hollowAt + new Vector2(0, Size / 2);
            hollowGlowRt.anchoredPosition = hollowAt + new Vector2(0, Size / 2 - 30);
            flash = Mathf.Max(flash, 0.7f);   // a white pop hides the swap
        }

        /// <summary>The -cutin painting as a 0.6 s letterbox band over the boss panel when a mega starts charging: it snaps open,
        /// pans a little, and closes, cropped (not squashed) by uvRect around the knot eye. The mega name stamp draws over it.</summary>
        void PlayCutin()
        {
            const float life = 0.6f, full = 300f, w = 1080f;
            var sp = art.cutin; var tex = sp.texture; var tr = sp.textureRect;
            float imgH = w * tr.height / tr.width;                 // 720 px tall at full width
            const float eyeV = 1f - 415f / 1024f;                  // the bright eye, from the bottom
            var grp = S.Group(FxLayer.CineFront, new Vector2(540, Centre.y + 20), life, null, 0, true);
            var go = new GameObject("ColossusCutin", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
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
                float uw = 0.92f, uh = h / imgH * uw, ux = 0.02f + 0.06f * p;   // slow pan to the right
                float uy = Mathf.Clamp(eyeV - uh / 2, 0, 1 - uh);
                ri.uvRect = new Rect((tr.x + ux * tr.width) / tex.width, (tr.y + uy * tr.height) / tex.height, uw * tr.width / tex.width, uh * tr.height / tex.height);
                var edgeCol = Fx.Hdr(Color.Lerp(Rot, Color.white, 0.3f), open > 0.02f ? 0.9f : 0);
                top.rectTransform.sizeDelta = bot.rectTransform.sizeDelta = new Vector2(w, 6);
                top.rectTransform.anchoredPosition = new Vector2(0, h / 2 + 3); bot.rectTransform.anchoredPosition = new Vector2(0, -h / 2 - 3);
                top.color = bot.color = edgeCol;
                prt.sizeDelta = new Vector2(w, h);
                pim.color = Fx.Hdr(new Color(1f, 0.9f, 1f), 0.7f * (1 - Mathf.Clamp01(t / 0.12f)));
            };
        }

        /// <summary>Shows or hides the code-painted trunk and arm (and their hit flashes). Painted art calls this with false and
        /// drives its own images; the arm spring, cracks and effects keep running.</summary>
        public void ShowCodeBody(bool on)
        {
            trunk.enabled = on; trunkFlash.enabled = on; arm.enabled = on; armFlash.enabled = on;
        }

        /// <summary>True when the painted figure replaces the code body (art found and <see cref="UseArt"/> on).</summary>
        public bool Painted => painted;

        /// <summary>A jagged line of thin additive squares in body px, hidden (alpha 0) until driven.</summary>
        void Poly(Vector2[] pts, Material mat, List<Image> into, List<float> widths, float thick)
        {
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1], d = b - a; float len = d.magnitude + 4;
                var im = PartP("Crack", FxTex.Get(FxShape.Square), (a + b) / 2, new Vector2(len, thick), mat, new Color(1, 1, 1, 0));
                im.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                into.Add(im); widths.Add(thick * (1f - 0.12f * i));
                crackMids.Add((a + b) / 2);
            }
        }

        sealed class TeleOwner : MonoBehaviour { public GameObject owned; void OnDestroy() { if (owned != null) Destroy(owned); } }

        void BuildTele()
        {
            var go = new GameObject("ColossusTele", typeof(RectTransform));
            tele = (RectTransform)go.transform; tele.SetParent(S.Layer(FxLayer.BoardFx), false);
            tele.anchorMin = tele.anchorMax = Vector2.zero; tele.pivot = new Vector2(0.5f, 0.5f); tele.anchoredPosition = Vector2.zero;
            root.gameObject.AddComponent<TeleOwner>().owned = go;   // dies with the boss view
            crackSeg = new Image[16];
            for (int i = 0; i < crackSeg.Length; i++) crackSeg[i] = TeleImg("seg", FxShape.Square, 2.6f);
            crackHead = TeleImg("head", FxShape.Glow, 3f); crackPulse = TeleImg("pulse", FxShape.Glow, 3f);
            sweepLine = TeleImg("sweepLine", FxShape.Square, 3f); sweepGlow = TeleImg("sweepGlow", FxShape.Glow, 2.5f);
        }

        Image TeleImg(string name, FxShape sh, float intensity)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(tele, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            var im = go.GetComponent<Image>(); im.sprite = FxTex.Get(sh); im.material = FxMat.Add(intensity); im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
            return im;
        }

        // ------------------------------------------------------------------ painting (once per run)

        static void Paint()
        {
            // trunk: tapered hollow cylinder with a splintered crown, roots, a broken branch stub, a dark hollow and a knot
            var tp = new BossPaint(300, 400);
            Vector2[] body =
            {
                new Vector2(-0.56f, -0.80f), new Vector2(-0.50f, -0.2f), new Vector2(-0.44f, 0.45f), new Vector2(-0.47f, 0.62f), new Vector2(-0.36f, 0.95f),
                new Vector2(-0.27f, 0.66f), new Vector2(-0.16f, 0.88f), new Vector2(-0.06f, 0.64f), new Vector2(0.05f, 0.99f), new Vector2(0.14f, 0.62f),
                new Vector2(0.26f, 0.82f), new Vector2(0.34f, 0.58f), new Vector2(0.45f, 0.70f), new Vector2(0.42f, 0.4f), new Vector2(0.50f, -0.2f), new Vector2(0.58f, -0.80f),
            };
            BossPaint.Sdf trunkSdf = p =>
            {
                float d = BossPaint.Poly(p, body);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(-0.42f, -0.72f), new Vector2(-0.72f, -0.98f), 0.12f, 0.03f), 0.06f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(0.42f, -0.72f), new Vector2(0.72f, -0.98f), 0.12f, 0.03f), 0.06f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(-0.1f, -0.8f), new Vector2(-0.2f, -0.99f), 0.12f, 0.03f), 0.05f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(-0.4f, 0.22f), new Vector2(-0.72f, 0.42f), 0.1f, 0.035f), 0.05f);
                return d;
            };
            tp.Fill(trunkSdf, (p, d, n) =>
            {
                float grain = BossPaint.Fbm(new Vector2(p.x * 16, p.y * 2.2f), 4, 3);
                float crack = Mathf.Abs(Mathf.Sin(p.x * 38 + BossPaint.Fbm(p * 5, 3, 9) * 7));
                float tex = grain * 0.8f - (crack < 0.12f ? 0.35f : 0);
                var c = BossPaint.Lit(Bark, tex, d, n, 0.09f, new Color(0.55f, 0.75f, 0.4f), 0.014f);
                // moss: on upward-facing edges, the crown and the roots, broken up by noise
                float m = BossPaint.Fbm(p * 7, 4, 21) + Mathf.Max(0, n.y) * 0.45f * Mathf.Clamp01(1 + d / 0.1f) + (p.y < -0.72f ? 0.25f : 0) + (p.y > 0.55f ? 0.2f : 0);
                if (m > 0.72f) c = Color.Lerp(c, Color.Lerp(Moss, MossLit, BossPaint.Fbm(p * 20, 2, 5)) * (0.8f + 0.4f * Mathf.Max(0, n.y)), Mathf.Clamp01((m - 0.72f) * 8));
                return c;
            });
            // the hollow: a dark cavity whose depths glow rot violet
            BossPaint.Sdf hollow = p => BossPaint.Ellipse(p, new Vector2(-0.02f, -0.02f), new Vector2(0.2f, 0.3f)) + BossPaint.Fbm(p * 9, 3, 4) * 0.05f;
            tp.Fill(hollow, (p, d, n) =>
            {
                float depth = Mathf.Clamp01(-d / 0.16f);
                var c = Color.Lerp(new Color(0.08f, 0.05f, 0.06f), new Color(0.42f, 0.17f, 0.55f), depth * Mathf.Clamp01(0.4f - p.y * 1.2f));
                if (d > -0.025f) c = Color.Lerp(c, new Color(0.45f, 0.36f, 0.25f), 0.6f);   // lit inner lip
                return c;
            }, 0.01f);
            // the knot: rings of bark around the eye
            tp.Fill(p => BossPaint.Ellipse(p, new Vector2(0.15f, 0.43f), new Vector2(0.13f, 0.11f)), (p, d, n) =>
            {
                float ring = Mathf.Abs(Mathf.Sin(((p - new Vector2(0.15f, 0.43f)).magnitude) * 90));
                var c = BossPaint.Lit(BarkDark, ring * 0.6f, d, n, 0.05f);
                return c;
            });
            trunkSp = tp.ToSprite("colossus_trunk", new Vector2(0.5f, 0.5f));

            // arm: shoulder, upper arm, forearm, a huge fist with moss on the knuckles, splinters along the bark
            var ap = new BossPaint(200, 400);
            BossPaint.Sdf armSdf = p =>
            {
                float d = BossPaint.Capsule(p, new Vector2(0, 0.84f), new Vector2(0.06f, 0.1f), 0.19f, 0.15f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(0.06f, 0.1f), new Vector2(0f, -0.5f), 0.16f, 0.22f), 0.05f);
                d = BossPaint.Smooth(d, BossPaint.Box(p, new Vector2(0, -0.74f), new Vector2(0.32f, 0.22f), 0.1f), 0.06f);
                for (int i = 0; i < 4; i++) d = BossPaint.Smooth(d, BossPaint.Circle(p, new Vector2(-0.24f + i * 0.16f, -0.94f), 0.09f), 0.03f);
                d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(0.17f, 0.5f), new Vector2(0.4f, 0.62f), new Vector2(0.2f, 0.38f) }));
                d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(-0.15f, -0.2f), new Vector2(-0.36f, -0.12f), new Vector2(-0.17f, -0.34f) }));
                return d;
            };
            BossPaint.Shade armShade = (p, d, n) =>
            {
                float grain = BossPaint.Fbm(new Vector2(p.x * 14, p.y * 2.6f), 4, 7);
                var c = BossPaint.Lit(Bark, grain, d, n, 0.08f, new Color(0.55f, 0.75f, 0.4f), 0.014f);
                float m = BossPaint.Fbm(p * 8, 4, 31) + (p.y < -0.62f ? 0.3f : 0) + (p.y > 0.7f ? 0.25f : 0) + Mathf.Max(0, n.y) * 0.3f;
                if (m > 0.74f) c = Color.Lerp(c, Color.Lerp(Moss, MossLit, BossPaint.Fbm(p * 22, 2, 2)), Mathf.Clamp01((m - 0.74f) * 8));
                return c;
            };
            ap.Fill(armSdf, armShade);
            armSp = ap.ToSprite("colossus_arm", new Vector2(0.5f, 0.92f));

            // the falling fist used for strikes: fist and forearm stump only
            var fp = new BossPaint(256, 256);
            fp.Fill(p =>
            {
                float d = BossPaint.Box(p, new Vector2(0, -0.2f), new Vector2(0.62f, 0.45f), 0.2f);
                for (int i = 0; i < 4; i++) d = BossPaint.Smooth(d, BossPaint.Circle(p, new Vector2(-0.45f + i * 0.3f, -0.62f), 0.18f), 0.05f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(0, 0.2f), new Vector2(0, 0.98f), 0.42f, 0.32f), 0.08f);
                return d;
            }, armShade);
            fistSp = fp.ToSprite("colossus_fist", new Vector2(0.5f, 0.5f));
        }

        // ------------------------------------------------------------------ motion

        protected override void TickParts(float dt)
        {
            lastDt = dt;
            // the arm springs toward its target angle (attacks set armTarget, the telegraph adds armLift), with a slow idle
            // sway. After a break it goes limp: a weak, loose spring so it swings down and hangs.
            bool limp = time < limpUntil;
            float idle = 2.5f * Mathf.Sin(time * 1.3f);
            float k = limp ? 22f : 120f, damp = limp ? 2.2f : 16f;
            float want = limp ? -18 : armTarget + armLift + idle;
            armVel += (want - armRot) * k * dt - armVel * damp * dt;
            armRot += armVel * dt;
            armRt.localRotation = Quaternion.Euler(0, 0, armRot);
            trunkFlash.color = new Color(1, 1, 1, flash * 0.8f); armFlash.color = new Color(1, 1, 1, flash * 0.8f);
            if (painted)
            {
                // the painted arm cannot swing, so the whole figure leans back about the feet as the arm spring rears (strikes,
                // locked telegraphs, hit kicks) and stretches a touch while it is up
                float lean = Mathf.Clamp(armRot * 0.035f, -4f, 7f);
                holder.localRotation = Quaternion.Euler(0, 0, lean);
                holder.localScale = new Vector3(1, 1 + Mathf.Clamp(armRot, 0, 180) * 0.00025f, 1);
                artFlash.color = new Color(1, 1, 1, flash * 0.8f);
                SetBroken(dead || time < brokenUntil);
            }
            float pulse = 0.85f + 0.15f * Mathf.Sin(time * 2.2f);
            rotLight.color = Fx.Hdr(Rot, (0.7f + 0.6f * megaGlow + 0.5f * chargeLvl) * pulse);
            rotLight.rectTransform.localScale = Vector3.one * (1 + 0.5f * megaGlow);
            // the painted eye socket is small, so the glance moves the glow less there
            var look = painted ? eyeOff * 0.5f : eyeOff;
            eye.rectTransform.anchoredPosition = eyeAt + new Vector2(0, Size / 2) + look;
            eyeCore.rectTransform.anchoredPosition = eyeAt + new Vector2(0, Size / 2) + look * 1.6f;
            megaGlow = Mathf.MoveTowards(megaGlow, 0, dt * 0.5f);
            // the knot flickers after a break
            float fl = time < flickerUntil ? (Random.value > 0.45f ? 1f : 0.12f) : 1f;
            if (showBroken) fl *= 0.5f;   // the break pose's eye is half shut
            eye.color = Fx.Hdr(Rot, fl); eyeCore.color = Fx.Hdr(new Color(1f, 0.85f, 1f), fl);
            TickCracks(dt);
        }

        void TickCracks(float dt)
        {
            bool seen = time - megaSeen < 0.15f;
            float tc = seen ? chargeGoal : 0, ts = seen ? splitGoal : 0;
            if (dieT >= 0) { dieT += dt; tc = 1; ts = 1; }
            chargeLvl = Mathf.MoveTowards(chargeLvl, tc, dt * (tc > chargeLvl ? 2f : 1.2f));
            splitLvl = Mathf.MoveTowards(splitLvl, ts, dt * (ts > splitLvl ? 2f : 1.2f));
            float flick = 0.75f + 0.25f * Mathf.Sin(time * 9f);
            float vis = showBroken ? 0 : 1;   // the break painting has its own glowing splits
            for (int i = 0; i < chargeSegs.Count; i++)
            {
                var im = chargeSegs[i]; float a = chargeLvl <= 0.01f ? 0 : (0.25f + 0.75f * chargeLvl) * flick * vis;
                im.color = Fx.Hdr(Color.Lerp(Rot, new Color(1f, 0.8f, 1f), chargeLvl * 0.5f), a);
                var sd = im.rectTransform.sizeDelta; sd.y = chargeW[i] * (0.5f + 1.1f * chargeLvl); im.rectTransform.sizeDelta = sd;
            }
            for (int i = 0; i < splitSegs.Count; i++)
            {
                var im = splitSegs[i]; float a = splitLvl <= 0.01f ? 0 : (0.35f + 0.65f * splitLvl) * vis;
                im.color = Fx.Hdr(MossLit, a);
                var sd = im.rectTransform.sizeDelta; sd.y = splitW[i] * (0.3f + 2.4f * splitLvl); im.rectTransform.sizeDelta = sd;
            }
            if (dieT >= 0)
            {
                float e = Ease.OutCubic(dieT / 0.7f);
                dieSplit.color = Fx.Hdr(Rot, Mathf.Clamp01(e * 1.5f));
                dieSplit.rectTransform.sizeDelta = new Vector2(4 + 46 * e, 520);
                armTarget = -30; limpUntil = Mathf.Max(limpUntil, time + 2f);
            }
        }
        float chargeGoal, splitGoal;

        // ------------------------------------------------------------------ telegraph: target, then (in Attack) warning

        public override void Telegraph(string kind, int target, bool locked)
        {
            float dt = lastDt;
            bool tgt = target >= 0 && target < 5;
            bool sweep = kind == "sweep", strike = (kind == "strike" || kind == "mega") && tgt;
            // the knot: a slow glance at the target when unlocked, fixed on it when locked
            Vector2 want = Vector2.zero;
            if (tgt && !sweep) want = (HeroesFx.Card(target) - Centre).normalized * (locked ? 12 : 5);
            eyeOff = Vector2.Lerp(eyeOff, want, locked ? 0.15f : 0.03f);
            float pulse = locked ? 1 + 0.25f * Mathf.Sin(HeroesFx.Now * 12) : 1;
            eye.rectTransform.localScale = Vector3.one * pulse;

            // the arm lifts a little for a locked strike, draws back for a locked sweep
            float liftGoal = locked ? (sweep ? 70 : strike ? 22 : 0) : 0;
            armLift = Mathf.MoveTowards(armLift, liftGoal, dt * 160);

            if (strike) { float tx = HeroesFx.Card(target).x; teleX = Mathf.Abs(teleX - tx) > 300 || crackP < 0.02f ? tx : Mathf.Lerp(teleX, tx, 0.3f); }
            crackP = Mathf.MoveTowards(crackP, locked && strike ? 1 : 0, dt * (locked ? 3.2f : 6f));
            sweepP = Mathf.MoveTowards(sweepP, locked && sweep ? 1 : 0, dt * (locked ? 4f : 6f));
            DrawCrack(); DrawSweepLine();
        }

        // a rot-violet root crack crawls in from the screen edge along the gap above the cards and pulses over the target
        void DrawCrack()
        {
            int n = crackSeg.Length;
            bool on = crackP > 0.001f;
            float pul = 0.65f + 0.35f * Mathf.Sin(HeroesFx.Now * 14);
            const float y0 = 574, yEnd = 548;
            float sx = teleX < 540 ? -30 : 1110;
            var prev = new Vector2(sx, y0);
            float front = crackP * n;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 1f) / n;
                var pt = new Vector2(Mathf.Lerp(sx, teleX, t), Mathf.Lerp(y0, yEnd, t * t) + (i == n - 1 ? 0 : Mathf.Sin(i * 2.7f + 1f) * 11));
                var d = pt - prev; var im = crackSeg[i];
                float vis = Mathf.Clamp01(front - i);
                im.rectTransform.anchoredPosition = (prev + pt) / 2;
                im.rectTransform.sizeDelta = new Vector2(d.magnitude + 3, Mathf.Lerp(4, 10, t) * (0.6f + 0.4f * pul));
                im.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                im.color = Fx.Hdr(Rot, on ? vis * (0.55f + 0.45f * pul) : 0);
                prev = pt;
            }
            float hx = Mathf.Lerp(sx, teleX, Mathf.Clamp01(crackP));
            crackHead.rectTransform.anchoredPosition = new Vector2(hx, y0 + (yEnd - y0) * crackP * crackP);
            crackHead.rectTransform.sizeDelta = Vector2.one * 90;
            crackHead.color = Fx.Hdr(Color.Lerp(Rot, Color.white, 0.4f), on && crackP < 0.98f ? 0.9f : 0);
            // it pulses on the card's top edge once it arrives
            float arrive = Mathf.Clamp01((crackP - 0.8f) / 0.2f);
            crackPulse.rectTransform.anchoredPosition = new Vector2(teleX, 552);
            crackPulse.rectTransform.sizeDelta = new Vector2(230, 80) * (1 + 0.2f * Mathf.Sin(HeroesFx.Now * 14));
            crackPulse.color = Fx.Hdr(Rot, arrive * (0.5f + 0.5f * pul));
        }

        // a thin violet line along the whole hero row
        void DrawSweepLine()
        {
            float pul = 0.65f + 0.35f * Mathf.Sin(HeroesFx.Now * 12);
            float w = 1000 * Ease.OutCubic(sweepP);
            sweepLine.rectTransform.anchoredPosition = new Vector2(540, 552);
            sweepLine.rectTransform.sizeDelta = new Vector2(w, 4);
            sweepLine.color = Fx.Hdr(Rot, sweepP > 0.001f ? 0.9f * pul : 0);
            sweepGlow.rectTransform.anchoredPosition = new Vector2(540, 552);
            sweepGlow.rectTransform.sizeDelta = new Vector2(w * 1.1f, 70);
            sweepGlow.color = Fx.Hdr(Rot, sweepP * 0.5f * pul);
        }

        public override void MegaCharge(float charge, float cracks)
        {
            // BossStage calls this every frame while a mega is planned; a gap means a new mega just started (the same frame
            // BossStage stamps its name)
            if (time - megaSeen > 0.5f && painted && art.cutin != null) PlayCutin();
            megaGlow = Mathf.Max(megaGlow, 0.3f + 0.7f * charge); megaSeen = time; chargeGoal = charge; splitGoal = cracks;
        }

        public override void Hit(double d, bool big, int c)
        {
            base.Hit(d, big, c);
            armVel += big ? -260 : -80;
            if (big) Fx.Emit(FxLayer.Impact, Centre + new Vector2(0, 150), Fx.Shards(Bark, Moss).Count(10));
        }

        // ------------------------------------------------------------------ breaks and death

        /// <summary>Violet light bursting out of the cracks (n of them), with a brief glow on the body.</summary>
        void CrackBurst(int n, float power)
        {
            for (int i = 0; i < n && i < crackMids.Count; i++)
            {
                var at = BodyToPlay(crackMids[(i * 3 + 1) % crackMids.Count]);
                var sp = Fx.Sparks(Rot, new Color(1f, 0.85f, 1f)).Count(Mathf.RoundToInt(8 * power)); sp.speedMin = 200; sp.speedMax = 700; sp.gravity = 200; sp.sizeMin = 8; sp.sizeMax = 18;
                Fx.Emit(FxLayer.Impact, at, sp);
                Fx.Glow(FxLayer.Impact, at, Rot, 160 * power, 0.35f, 3.5f, i * 0.02f);
            }
            Fx.Glow(FxLayer.Impact, BodyToPlay(hollowAt), Rot, 520 * power, 0.5f, 3f);
        }

        public override void OnMegaBreak()
        {
            brokenUntil = time + BreakHold; SetBroken(true);   // before the impact frame BossStage takes next
            base.OnMegaBreak();
            armTarget = 0; armVel -= 400; limpUntil = time + 1.5f; flickerUntil = time + 1.4f;
            CrackBurst(7, 1f);
            Fx.Emit(FxLayer.Impact, BodyToPlay(new Vector2(0, 40)), Fx.Embers(Rot, new Color(1f, 0.85f, 1f)).Count(30));
        }

        public override void OnBreak()
        {
            base.OnBreak();
            armTarget = 0; armVel -= 220; limpUntil = time + 0.8f; flickerUntil = time + 0.7f;
            CrackBurst(3, 0.6f);
        }

        public override float Die()
        {
            dead = true; SetBroken(true);   // before base.Die takes its impact frame
            float len = base.Die();
            dieT = 0; limpUntil = time + 2f; flickerUntil = time + 1f;
            var crown = BodyToPlay(crownAt); var mid = BodyToPlay(painted ? hollowAt : new Vector2(-20, 0));
            // crown splinters fly
            var sp = Fx.Shards(Bark, Moss).Count(22); sp.angle = 90; sp.arc = 160; sp.speedMin = 500; sp.speedMax = 1300; sp.sizeMin = 20; sp.sizeMax = 46;
            Fx.Emit(FxLayer.Impact, crown, sp);
            // violet light escapes upward through the split
            var up = Fx.Embers(Rot, new Color(1f, 0.85f, 1f)).Count(44); up.gravity = -520; up.speedMin = 120; up.speedMax = 420; up.radius = 110; up.lifeMin = 0.8f; up.lifeMax = 1.4f; up.sizeMin = 8; up.sizeMax = 20; up.intensity = 3.2f;
            Fx.Emit(FxLayer.Impact, mid, up);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), mid + new Vector2(0, 500), new Vector2(260, 1400), Color.white, FxMat.Add(3f), 1.1f, (it, p) => it.img.color = Fx.Hdr(Rot, 0.9f * Ease.Bump(p, 0.25f)), 0.1f, true);
            Fx.Glow(FxLayer.Impact, mid, Rot, 800, 0.7f, 3f, 0.05f);
            // leaves burst
            var lf = Fx.Embers(MossLit, Moss); lf.shape = FxShape.Leaf; lf.count = 30; lf.gravity = 320; lf.speedMin = 150; lf.speedMax = 600; lf.sizeMin = 16; lf.sizeMax = 30;
            lf.lifeMin = 1f; lf.lifeMax = 1.6f; lf.spin = 360; lf.additive = false; lf.intensity = 1f; lf.radius = 160; lf.noise = 20; lf.shrink = false;
            Fx.Emit(FxLayer.Impact, mid + new Vector2(0, 60), lf);
            return len;
        }

        // ------------------------------------------------------------------ attacks

        public override float Attack(string kind, int target, bool sweep, bool mega)
        {
            if (sweep || kind == "sweep") return Sweep(mega);
            return Strike(target, mega);
        }

        static readonly Color Dust = new Color(0.42f, 0.36f, 0.26f, 0.6f);

        float Strike(int target, bool mega)
        {
            if (target < 0 || target > 4) target = 2;
            float rear = mega ? 0.35f : 0.18f, travel = mega ? 0.15f : 0.16f, land = rear + travel;
            var at = HeroesFx.CardTop(target);
            // knot swivels, trunk rears, arm comes up overhead
            eyeOff = (HeroesFx.Card(target) - Centre).normalized * 16;
            Key(new BossPose { dy = mega ? 30 : 18, sy = mega ? 0.06f : 0.03f, rot = target < 2 ? 4 : target > 2 ? -4 : 0 }, rear * 0.8f, rear * 0.2f, 0.4f);
            armTarget = mega ? 165 : 140;
            S.After(rear, () => { armTarget = -10; Key(new BossPose { dy = -14, sy = -0.06f }, 0.06f, 0.05f, 0.3f); }, true);
            if (mega)
            {
                Fx.Dim(FxLayer.Back, Color.black, 0.6f, 1.3f, 0.3f, 0.3f, true);   // background to 60 percent, like Rime and Veil
                megaGlow = 1;
                var burn = Fx.Embers(MossLit, new Color(0.9f, 1f, 0.5f)); burn.count = 40; burn.radius = 160;
                Fx.Emit(FxLayer.Impact, BodyToPlay(shoulderAt), burn);
            }
            float w = mega ? 330 : 220;

            // WARNING: a dark fist shadow grows on the card from nothing to full size at land, over a faint glow in the ground crack
            var sat = at + new Vector2(0, -30);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), sat, Vector2.zero, Color.black, FxMat.Alpha(), land, (it, p) =>
            {
                float g = Ease.InQuad(p);
                it.rt.sizeDelta = new Vector2(w * 1.5f, w * 0.8f) * g;
                it.img.color = new Color(0, 0, 0, 0.55f * g);
            }, 0, true);
            S.Sprite(FxLayer.BoardFx, fistSp, sat, Vector2.zero, Color.black, FxMat.Silhouette(1f), land, (it, p) =>
            {
                float g = Ease.InQuad(p);
                it.rt.sizeDelta = new Vector2(w, w * 0.7f) * g;
                it.rt.localRotation = Quaternion.Euler(0, 0, 180);
                it.img.color = new Color(0.03f, 0.01f, 0.05f, 0.8f * g);
            }, 0, true);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), at + new Vector2(0, 8), Vector2.zero, Rot, FxMat.Add(2.5f), land, (it, p) =>
            {
                float g = Ease.InQuad(p);
                it.rt.sizeDelta = new Vector2(w * 1.5f, w * 0.28f) * (0.4f + 0.6f * g);
                it.img.color = Fx.Hdr(Rot, 0.5f * g * (0.8f + 0.2f * Mathf.Sin(it.age * 40)));
            }, 0, true);

            // SHOT: the giant fist drops down the slot's column, trailing motion streaks and leaves
            var from = new Vector2(at.x, 1520);
            Vector2 FistAt(float k) => Vector2.Lerp(from, at + new Vector2(0, w * 0.3f), Ease.InQuad(k));
            S.Sprite(FxLayer.Travel, fistSp, from, new Vector2(w, w), Color.white, null, travel, (it, p) =>
            {
                it.rt.anchoredPosition = FistAt(p);
                it.img.color = new Color(1, 1, 1, Mathf.Clamp01(p * 4));
                it.rt.localRotation = Quaternion.Euler(0, 0, 180);
            }, rear, true);
            for (int s = -1; s <= 1; s++)
            {
                int side = s; float len = side == 0 ? 520 : 340;
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Streak), from, new Vector2(len, side == 0 ? 46 : 30), Color.white, FxMat.Add(2.4f), travel + 0.05f, (it, p) =>
                {
                    float k = Mathf.Clamp01(it.age / travel);
                    var f = FistAt(k);
                    float l = len * Mathf.Clamp01(k * 3);
                    it.rt.sizeDelta = new Vector2(l, it.rt.sizeDelta.y);
                    it.rt.localRotation = Quaternion.Euler(0, 0, 90);
                    it.rt.anchoredPosition = f + new Vector2(side * w * 0.3f, w * 0.38f + l / 2);
                    it.img.color = Fx.Hdr(Color.Lerp(MossLit, Color.white, 0.35f), 0.75f * (1 - Ease.InQuad((it.age - travel) / 0.05f)));
                }, rear, true);
            }
            Fx.Bolt(FxLayer.Travel, from, at, Moss, travel, w * 0.7f, 0, null, FxShape.Glow, 2f, 6, rear, false, true);
            for (int i = 0; i < 4; i++)
            {
                float t = i * 0.035f; var pos = FistAt(Mathf.Clamp01(t / travel));
                S.After(rear + t, () =>
                {
                    var lf = Fx.Embers(MossLit, Moss); lf.shape = FxShape.Leaf; lf.count = mega ? 3 : 2; lf.gravity = 180; lf.speedMin = 30; lf.speedMax = 140; lf.sizeMin = 16; lf.sizeMax = 26;
                    lf.lifeMin = 0.5f; lf.lifeMax = 0.9f; lf.spin = 320; lf.additive = false; lf.intensity = 1f; lf.radius = w * 0.35f; lf.noise = 15; lf.shrink = false;
                    Fx.Emit(FxLayer.Travel, pos + new Vector2(0, w * 0.3f), lf);
                }, true);
            }

            // the painted Hollow Crush effect layer (bark fist, shockwave, splinters) flashes over the screen at the mega's landing
            if (mega && painted && art.fx != null) MegaFxOverlay(land);

            // IMPACT: ring, shards, smoke, shake, then a crater dent ring and dust settling
            S.After(land, () =>
            {
                Land(at, mega ? 2 : 1);
                Fx.Ring(FxLayer.Impact, at, MossLit, 40, mega ? 420 : 260, 0.35f, 3f, false, 0, 0.35f);
                Fx.Ring(FxLayer.Impact, at + new Vector2(0, 6), Rot, 30, mega ? 520 : 330, 0.3f, 3.5f, true, 0, 0.3f);
                var sp = Fx.Shards(Bark, Moss).Count(mega ? 30 : 16); sp.angle = 90; sp.arc = 150;
                Fx.Emit(FxLayer.Impact, at, sp);
                Fx.Emit(FxLayer.Impact, at, Fx.Smoke(new Color(0.25f, 0.22f, 0.16f, 0.6f)).Count(6));
                Crater(at, w, mega ? 1.3f : 1f);
                if (mega) { Fx.ImpactFrame(new Color(0.09f, 0.16f, 0.08f), at, Rot, new[] { fx.CardRect(target) }, 3, true); S.Shake(5, Vector2.down); S.HitStop(4); S.PostPulse(0.8f); }
            }, true);
            return land;
        }

        /// <summary>The -fx art (2:3, transparent) fitted to the screen width, fading in just before the landing and out after it.</summary>
        void MegaFxOverlay(float land)
        {
            float w = 1080, h = w * 1.5f;
            S.Sprite(FxLayer.Impact, art.fx, new Vector2(540, 1050), new Vector2(w * 1.08f, h * 1.08f), new Color(1, 1, 1, 0), FxMat.Alpha(), 0.6f, (i, p) =>
            {
                // peak 0.6, and gone by p 0.7 so the impact numbers are not hidden
                float k = p < 0.15f ? p / 0.15f : 1 - Ease.InQuad(Mathf.Clamp01((p - 0.15f) / 0.55f));
                i.img.color = new Color(1, 1, 1, 0.6f * Mathf.Clamp01(k));
                i.rt.sizeDelta = new Vector2(w, h) * Mathf.Lerp(1.08f, 1f, Ease.OutCubic(Mathf.Min(1, p * 2)));
            }, Mathf.Max(0, land - 0.05f), true);
        }

        /// <summary>A dent ring that spreads and darkens the card, a lit crack under it, and dust that drifts down and settles.</summary>
        void Crater(Vector2 at, float w, float scale)
        {
            var p0 = at + new Vector2(0, 10);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), p0, Vector2.zero, Color.white, FxMat.Alpha(), 0.8f, (it, p) =>
            {
                float r = Mathf.Lerp(w * 0.35f, w * 0.62f, Ease.OutCubic(p * 3));
                it.rt.sizeDelta = new Vector2(r * 2, r * 2 * 0.32f);
                it.img.color = new Color(0.07f, 0.05f, 0.03f, 0.9f * (1 - Ease.InQuad(p)));
            }, 0, true);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), p0, Vector2.zero, Color.black, FxMat.Alpha(), 0.7f, (it, p) =>
            {
                it.rt.sizeDelta = new Vector2(w * 1.1f, w * 0.4f);
                it.img.color = new Color(0, 0, 0, 0.5f * (1 - Ease.InQuad(p)));
            }, 0, true);
            Fx.Glow(FxLayer.Impact, p0, Rot, w * 1.2f * scale, 0.45f, 2.5f);
            var d = Fx.Smoke(Dust).Count(Mathf.RoundToInt(8 * scale)); d.gravity = 70; d.speedMin = 90; d.speedMax = 280; d.drag = 0.2f; d.lifeMin = 0.9f; d.lifeMax = 1.4f;
            d.sizeMin = 60; d.sizeMax = 120; d.sizeGrow = 1.4f; d.angle = 90; d.arc = 200; d.radius = w * 0.3f;
            Fx.Emit(FxLayer.Impact, p0, d);
        }

        float Sweep(bool mega)
        {
            float rear = 0.22f, travel = 0.16f, land = rear + travel, stag = 0.045f;
            Key(new BossPose { dy = 26, sy = 0.04f, rot = -6 }, rear, 0.05f, 0.4f);
            armTarget = 100;
            S.After(rear, () => { armTarget = -70; S.After(0.35f, () => armTarget = 0, true); }, true);
            // the arc's front reaches card k exactly when the hit on card k lands (land + stag * k)
            float speed = 200f / stag;
            float End = land + stag * 4 + 0.04f;
            float Front(float t) => HeroesFx.Card(0).x + (t - land) * speed;
            float y = 560;

            // WARNING: a faint lit crack along the row, and a shadow band sweeping just ahead of the arc
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), new Vector2(540, 552), new Vector2(1100, 60), Rot, FxMat.Add(2.5f), land, (it, p) => it.img.color = Fx.Hdr(Rot, 0.6f * Ease.InQuad(p)), 0, true);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), new Vector2(-300, 325), new Vector2(300, 600), Color.black, FxMat.Alpha(), End - rear, (it, p) =>
            {
                float t = rear + it.age;
                it.rt.anchoredPosition = new Vector2(Front(t) + 230, 325);
                it.img.color = new Color(0, 0, 0, 0.6f * Mathf.Clamp01(it.age / 0.08f) * (1 - Ease.InQuad((t - land - stag * 3) / (stag * 2))));
            }, rear, true);

            // SHOT: a bright double arc with a hot leading edge and splinters trailing behind it
            float life = End - rear;
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Slash), new Vector2(-300, y), new Vector2(560, 220), Fx.Hdr(MossLit, 1), FxMat.Add(2.8f), life, (it, p) =>
            {
                float t = rear + it.age;
                it.rt.anchoredPosition = new Vector2(Front(t) - 110, y - 20 * p);
                it.img.color = Fx.Hdr(MossLit, 1 - Ease.InQuad((it.age - (life - 0.1f)) / 0.1f));
            }, rear, true);
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Slash), new Vector2(-300, y), new Vector2(430, 170), Fx.Hdr(Color.white, 1), FxMat.Add(4.2f), life, (it, p) =>
            {
                float t = rear + it.age;
                it.rt.anchoredPosition = new Vector2(Front(t) - 30, y - 8 - 20 * p);
                it.img.color = Fx.Hdr(Color.Lerp(new Color(0.9f, 1f, 0.7f), Color.white, 0.5f), 1 - Ease.InQuad((it.age - (life - 0.1f)) / 0.1f));
            }, rear, true);
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(-300, y), new Vector2(240, 240), Fx.Hdr(Color.white, 1), FxMat.Add(3.5f), life, (it, p) =>
            {
                float t = rear + it.age;
                it.rt.anchoredPosition = new Vector2(Front(t) + 140, y - 10);
                it.img.color = Fx.Hdr(Color.Lerp(MossLit, Color.white, 0.6f), 1 - Ease.InQuad((it.age - (life - 0.1f)) / 0.1f));
            }, rear, true);
            // a tapered wake behind the front (the streak's fat end faces the front, so mirror it)
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Streak), new Vector2(-300, y), new Vector2(700, 50), Fx.Hdr(MossLit, 0.7f), FxMat.Add(2.4f), life, (it, p) =>
            {
                float t = rear + it.age;
                it.rt.localScale = new Vector3(-1, 1, 1);
                it.rt.anchoredPosition = new Vector2(Front(t) - 330, y - 20);
                it.img.color = Fx.Hdr(MossLit, 0.7f * (1 - Ease.InQuad((it.age - (life - 0.1f)) / 0.1f)));
            }, rear, true);
            for (int i = 0; i < 9; i++)
            {
                float t = rear + i * ((End - rear) / 9f);
                S.After(t, () =>
                {
                    var sp = Fx.Shards(Bark, Moss).Count(2); sp.angle = 200; sp.arc = 80; sp.speedMin = 120; sp.speedMax = 420; sp.gravity = 1300; sp.sizeMin = 10; sp.sizeMax = 22;
                    Fx.Emit(FxLayer.Travel, new Vector2(Front(t) - 160, y - 20), sp);
                }, true);
            }

            // IMPACT: each card in turn
            for (int s = 0; s < 5; s++)
            {
                int k = s; float t = land + stag * s;
                S.After(t, () =>
                {
                    var at = HeroesFx.CardTop(k);
                    Fx.Glow(FxLayer.Impact, at, MossLit, 260, 0.18f, 2.5f);
                    Fx.Ring(FxLayer.Impact, at, Rot, 20, 130, 0.25f, 3f, true, 0, 0.4f);
                    var sp = Fx.Shards(Bark, Moss).Count(8); sp.angle = 0; sp.arc = 120; Fx.Emit(FxLayer.Impact, at, sp);
                    Crater(at, 150, 0.5f);
                    if (k == 0) { S.HitStop(1); S.Shake(3, Vector2.right); }
                }, true);
            }
            return land;
        }
    }
}
