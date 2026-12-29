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
    /// column. Sweep: a huge fist on a short forearm punches flat across the row shedding splinters. Mega (Hollow Crush): the arm tears back like
    /// a drawn root with moss burning, then a fist 1.5 cards wide.
    /// </summary>
    public sealed class Colossus : BossView
    {
        public override string BossName => "The Hollow Colossus";
        // part 9 fix: the stage's card wash and mega charge glow go violet, and the charge glow keeps only a share so the
        // painted figure is not bleached white under it
        public override Color TelegraphWash => Tuning<ColossusTuning>.I.washColour;
        public override Color ChargeGlowColour => Tuning<ColossusTuning>.I.chargeGlowColour;
        public override float ChargeGlowShare => Tuning<ColossusTuning>.I.chargeGlowShare;

        static readonly Color Bark = new Color(0.30f, 0.24f, 0.18f), BarkDark = new Color(0.13f, 0.10f, 0.08f);
        static readonly Color Moss = new Color(0.36f, 0.56f, 0.22f), MossLit = new Color(0.56f, 0.83f, 0.37f);
        static readonly Color Rot = new Color(0.76f, 0.36f, 1f);   // #c25bff
        static Sprite trunkSp, armSp, fistSp, fistGlowSp;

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
        // The numbers (figure size, feet rows, landmarks, backdrop, cutin band, break hold) live in ColossusTuning.

        HeroArtLibrary.Entry art; bool painted, showBroken, dead; float brokenUntil = -1;
        RectTransform holder; Image figure, brokenImg, artFlash; RawImage bgImg;
        /// <summary>The daze stars circle the crown.</summary>
        protected override Vector2 HeadLocal => crownAt;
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
        // part 9 wind-up: a glow gathering at the big arm's shoulder while an attack is locked, peaking in the rear
        Image gather, gatherCore; float windup, windGoal, eyeFlare, rearUntil = -1; bool armedWas;
        static readonly Vector2 Shoulder = new Vector2(120, 120), EyeAt = new Vector2(10, 150), Hollow = new Vector2(-20, 10);

        protected override void Build()
        {
            if (trunkSp == null) Paint();
            art = UseArt ? HeroArtLibrary.BossArt(BossName) : null;
            painted = art != null && art.figure != null;
            var k = Tuning<ColossusTuning>.I;
            if (painted)
            {
                eyeAt = ArtAt(k.figEye, k.figFeetV); hollowAt = ArtAt(k.figHollow, k.figFeetV);
                shoulderAt = ArtAt(k.figShoulder, k.figFeetV); crownAt = ArtAt(k.figCrown, k.figFeetV);
                if (art.bg != null) BuildBg();
            }
            // a dim rot-violet rim behind the painted figure so it reads over the backdrop; the code body keeps its moss aura
            aura = painted
                ? Part("Aura", FxTex.Get(FxShape.Glow), k.auraPos, k.auraSize, null, FxMat.Add(1.3f), null, Fx.Hdr(k.auraColour, k.auraIntensity))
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
            rotLight = PartP("RotLight", FxTex.Get(FxShape.Glow), hollowAt, painted ? k.rotLightSize : new Vector2(260, 330), FxMat.Add(2.6f), Fx.Hdr(Rot, 0.9f));
            trunk = Part("Trunk", trunkSp, new Vector2(-20, -20), new Vector2(390, 520));
            trunkFlash = Part("TrunkFlash", trunkSp, new Vector2(-20, -20), new Vector2(390, 520), null, FxMat.Silhouette(k.flashIntensity), null, new Color(1, 1, 1, 0));
            if (painted)
            {
                figure = Part("Figure", art.figure, Vector2.zero, new Vector2(k.artW, k.artH), new Vector2(0.5f, k.figFeetV), null, holder);
                DazeVeil(figure);   // greys the figure while dazed (BossView)
                if (art.broken != null && BreakArt)   // the daze replaced the crack pose (fight screen B); the file stays
                {
                    brokenImg = Part("Broken", art.broken, Vector2.zero, new Vector2(k.artW, k.artH), new Vector2(0.5f, k.brkFeetV), null, holder);
                    brokenImg.enabled = false;
                }
                artFlash = Part("FigureFlash", art.figure, Vector2.zero, new Vector2(k.artW, k.artH), new Vector2(0.5f, k.figFeetV), FxMat.Silhouette(k.flashIntensity), holder, new Color(1, 1, 1, 0));
            }
            // the hollow's inner glow sits over the dark cavity (the painted hollow already glows, so it is softer there)
            var hollowGlow = PartP("HollowGlow", FxTex.Get(FxShape.Glow), hollowAt + new Vector2(0, -30), painted ? k.hollowGlowSize : new Vector2(150, 200), FxMat.Add(3f), Fx.Hdr(Rot, painted ? k.hollowGlowIntensity : 0.8f));
            hollowGlowRt = hollowGlow.rectTransform;
            eye = PartP("Knot", FxTex.Get(FxShape.Glow), eyeAt, painted ? k.eyeSize : new Vector2(120, 120), FxMat.Add(3f), Fx.Hdr(Rot, 1));
            eyeCore = PartP("KnotCore", FxTex.Get(FxShape.Dot), eyeAt, painted ? k.eyeCoreSize : new Vector2(30, 30), FxMat.Add(4f), Fx.Hdr(new Color(1f, 0.85f, 1f), 1));
            // intensity 1 keeps the gather violet; the old 3 and 4 clipped it to a white blob
            gather = PartP("Gather", FxTex.Get(FxShape.Glow), shoulderAt, Vector2.zero, FxMat.Add(k.gatherIntensity), new Color(1, 1, 1, 0));
            gatherCore = PartP("GatherCore", FxTex.Get(FxShape.Glow), shoulderAt, Vector2.zero, FxMat.Add(k.gatherIntensity), new Color(1, 1, 1, 0));
            arm = Part("Arm", armSp, Shoulder, new Vector2(240, 480), new Vector2(0.5f, 0.92f));
            armRt = arm.rectTransform;
            armFlash = Part("ArmFlash", armSp, Vector2.zero, new Vector2(240, 480), null, FxMat.Silhouette(k.flashIntensity), armRt, new Color(1, 1, 1, 0));
            armFlash.rectTransform.anchorMin = armFlash.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            Targets = painted ? new[] { figure.rectTransform } : new[] { trunk.rectTransform, armRt };

            var lf = Fx.Embers(MossLit, Moss); lf.shape = FxShape.Leaf; lf.rate = 2.5f; lf.gravity = 90; lf.speedMin = 10; lf.speedMax = 50; lf.sizeMin = 14; lf.sizeMax = 22;
            lf.lifeMin = 2.5f; lf.lifeMax = 3.5f; lf.spin = 200; lf.additive = false; lf.intensity = 1f; lf.radius = 120; lf.noise = 30;
            leaves = Fx.Attach(body, crownAt + new Vector2(0, Size / 2 + 5), lf, 2);

            // cracks over the trunk (hidden until a mega charges); part 9 fix: brightness 1.2 and 1.3, not 3 and 2.5, so the
            // charged figure keeps its violet and green instead of clipping to white
            var addRot = FxMat.Add(k.chargeCrackIntensity); var addMoss = FxMat.Add(k.splitCrackIntensity);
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
            dieSplit.enabled = !(painted && brokenImg != null);   // the painted break pose carries its own split
            BuildTele();
            ShowCodeBody(!painted);
            UsePoses(holder, new Vector2(0, -Size / 2), k.artH / 1536f, figure, artFlash);
        }
        RectTransform hollowGlowRt;

        /// <summary>Body px (from the body centre) of a normalized point on a painted pose whose feet row is <paramref name="feetV"/>.</summary>
        Vector2 ArtAt(Vector2 uv, float feetV)
        {
            var k = Tuning<ColossusTuning>.I;
            return new Vector2((uv.x - 0.5f) * k.artW, -Size / 2 + (uv.y - feetV) * k.artH);
        }

        /// <summary>Body px of figure image px pairs (x, y from the top), for crack lines drawn on the painting.</summary>
        Vector2[] Img(params float[] xy)
        {
            var r = new Vector2[xy.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = ArtAt(new Vector2(xy[i * 2] / 1024f, 1f - xy[i * 2 + 1] / 1536f), Tuning<ColossusTuning>.I.figFeetV);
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
            var k = Tuning<ColossusTuning>.I;
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(root, false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = k.bgSize; rt.anchoredPosition = k.bgOffset;
            bgImg = go.GetComponent<RawImage>(); bgImg.raycastTarget = false;
            var tex = art.bg.texture; var tr = art.bg.textureRect;
            bgImg.texture = tex;
            // 1000 px wide shows the whole width; 700 px tall is 717 of 1536 rows. Rows 380..1097 from the top: the canopy light
            // up top, the mossy clearing at the bottom where the feet stand.
            float h = k.bgSize.y / (k.bgSize.x * tr.height / tr.width);
            float y0 = 1f - k.bgBottomRow / 1536f;
            bgImg.uvRect = new Rect(tr.x / tex.width, tr.y / tex.height + y0 * tr.height / tex.height, tr.width / tex.width, h * tr.height / tex.height);
            bgImg.color = k.bgTint;
            AddBackdropShade(rt);
        }

        /// <summary>Shows the break pose (or the standing figure) at once, moving the knot and hollow to its landmarks. Instant,
        /// so an impact frame taken on the same frame silhouettes the right pose.</summary>
        void SetBroken(bool on)
        {
            if (!painted || brokenImg == null || showBroken == on) return;
            var k = Tuning<ColossusTuning>.I;
            showBroken = on;
            figure.enabled = !on; brokenImg.enabled = on;
            artFlash.sprite = on ? art.broken : art.figure;
            artFlash.rectTransform.pivot = new Vector2(0.5f, on ? k.brkFeetV : k.figFeetV);
            Targets = new[] { (on ? brokenImg : figure).rectTransform };
            eyeAt = on ? ArtAt(k.brkEye, k.brkFeetV) : ArtAt(k.figEye, k.figFeetV);
            hollowAt = on ? ArtAt(k.brkHollow, k.brkFeetV) : ArtAt(k.figHollow, k.figFeetV);
            rotLight.rectTransform.anchoredPosition = hollowAt + new Vector2(0, Size / 2);
            hollowGlowRt.anchoredPosition = hollowAt + new Vector2(0, Size / 2 - 30);
            flash = Mathf.Max(flash, 0.7f);   // a white pop hides the swap
        }

        /// <summary>The -cutin painting as a 0.6 s letterbox band over the boss panel when a mega starts charging: it snaps open,
        /// pans a little, and closes, cropped (not squashed) by uvRect around the knot eye. The mega name stamp draws over it.</summary>
        void PlayCutin()
        {
            var k = Tuning<ColossusTuning>.I;
            float life = k.cutinLife, full = k.cutinHeight, w = 1080f;
            float openT = k.cutinOpen, closeT = k.cutinClose;
            var sp = art.cutin; var tex = sp.texture; var tr = sp.textureRect;
            float imgH = w * tr.height / tr.width;                 // 720 px tall at full width
            float eyeV = 1f - k.cutinEyeRow / 1024f;                 // the bright eye, from the bottom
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
                float open = t < openT ? Ease.OutCubic(t / openT) : t > life - closeT ? 1 - Ease.InQuad((t - (life - closeT)) / closeT) : 1;
                float h = full * open;
                rt.sizeDelta = new Vector2(w, h);
                float uw = k.cutinWidthShare, uh = h / imgH * uw, ux = k.cutinPanStart + k.cutinPanSpan * p;   // slow pan to the right
                float uy = Mathf.Clamp(eyeV - uh / 2, 0, 1 - uh);
                ri.uvRect = new Rect((tr.x + ux * tr.width) / tex.width, (tr.y + uy * tr.height) / tex.height, uw * tr.width / tex.width, uh * tr.height / tex.height);
                var edgeCol = Fx.Hdr(Color.Lerp(Rot, Color.white, 0.3f), open > 0.02f ? k.cutinEdgeIntensity : 0);
                top.rectTransform.sizeDelta = bot.rectTransform.sizeDelta = new Vector2(w, 6);
                top.rectTransform.anchoredPosition = new Vector2(0, h / 2 + 3); bot.rectTransform.anchoredPosition = new Vector2(0, -h / 2 - 3);
                top.color = bot.color = edgeCol;
                prt.sizeDelta = new Vector2(w, h);
                pim.color = Fx.Hdr(new Color(1f, 0.9f, 1f), k.cutinPopIntensity * (1 - Mathf.Clamp01(t / k.cutinPopFade)));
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
            // zero size, so children anchored at its bottom left sit at the layer origin (the default 100 x 100 rect put every
            // telegraph part 50 px left of and below where it was meant to be, on the card names)
            tele.sizeDelta = Vector2.zero;
            root.gameObject.AddComponent<TeleOwner>().owned = go;   // dies with the boss view
            float ti = Tuning<ColossusTuning>.I.teleIntensity;
            crackSeg = new Image[16];
            for (int i = 0; i < crackSeg.Length; i++) crackSeg[i] = TeleImg("seg", FxShape.Square, ti);
            crackHead = TeleImg("head", FxShape.Glow, ti); crackPulse = TeleImg("pulse", FxShape.Glow, ti);
            sweepLine = TeleImg("sweepLine", FxShape.Square, ti); sweepGlow = TeleImg("sweepGlow", FxShape.Glow, ti);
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

            // the falling fist used for strikes: a forearm stump, the back of the hand and three knuckle bumps leading
            // (the sprite's bottom). Units: the 256 px canvas spans -1..1, so at the 270 px strike size one unit is 135 px.
            // Knuckles are 70 px circles (radius 35/135 = 0.26) with a 6 px (0.044) #4A3220 outline; moss grows only on the
            // top third; a separate rim sprite on the same canvas carries the 24 px (0.178) violet glow.
            var outline = Tuning<ColossusTuning>.I.fistOutline; outline.a = 1;   // painted once per run
            float mossRagged = Tuning<ColossusTuning>.I.fistMossRagged;
            float mossEdge = 1f - 1.8f * Mathf.Clamp01(Tuning<ColossusTuning>.I.fistMossTop);   // the drawn fist is 1.8 units tall
            const float KnR = 0.26f, Ol = 0.044f, Rim = 0.178f;
            var kn = new[] { new Vector2(-0.4f, -0.5f), new Vector2(0f, -0.5f), new Vector2(0.4f, -0.5f) };
            BossPaint.Sdf hand = p => BossPaint.Smooth(BossPaint.Box(p, new Vector2(0, -0.05f), new Vector2(0.6f, 0.4f), 0.18f),
                BossPaint.Capsule(p, new Vector2(0, 0.3f), new Vector2(0, 1f), 0.36f, 0.3f), 0.08f);
            BossPaint.Sdf fistSdf = p =>
            {
                float d = hand(p);
                for (int i = 0; i < kn.Length; i++) d = BossPaint.Union(d, BossPaint.Circle(p, kn[i], KnR));
                return d;
            };
            BossPaint.Shade fistShade = (p, d, n) =>
            {
                float grain = BossPaint.Fbm(new Vector2(p.x * 12, p.y * 3f), 4, 11);
                var c = BossPaint.Lit(Bark, grain, d, n, 0.1f, new Color(0.62f, 0.5f, 0.36f), 0.02f);
                // moss only on the top mossTop share of the drawn fist (it spans y -0.8 to the canvas top at 1), above a ragged
                // edge that wanders mossRagged up and down, with bark showing through in patches (part 9 fix: the moss was a
                // flat block over the top half)
                float edge = mossEdge + (BossPaint.Fbm(new Vector2(p.x * 7f, 1.3f), 3, 41) - 0.5f) * 2f * mossRagged;
                if (p.y > edge)
                {
                    float patch = BossPaint.Fbm(p * 9, 3, 31);
                    float m = Mathf.Clamp01((p.y - edge) * 14f) * Mathf.Clamp01((patch - 0.3f) * 5f);
                    var mc = Color.Lerp(Moss, MossLit, BossPaint.Fbm(p * 22, 2, 2)) * (0.8f + 0.35f * Mathf.Max(0, n.y));
                    c = Color.Lerp(c, new Color(mc.r, mc.g, mc.b, c.a), m);
                }
                return c;
            };
            var fp = new BossPaint(256, 256);
            fp.Fill(p => fistSdf(p) - Ol, (p, d, n) => outline);   // the outline round the whole fist
            fp.Fill(hand, fistShade);
            for (int i = 0; i < kn.Length; i++)
            {
                var kc = kn[i];
                fp.Fill(p => BossPaint.Circle(p, kc, KnR), (p, d, n) => outline);           // each knuckle's own 6 px ring
                fp.Fill(p => BossPaint.Circle(p, kc, KnR - Ol), (p, d, n) =>
                {
                    float grain = BossPaint.Fbm(new Vector2(p.x * 12, p.y * 3f), 4, 13 + i);
                    return BossPaint.Lit(new Color(0.36f, 0.28f, 0.2f), grain, d, n, 0.12f, new Color(0.66f, 0.54f, 0.4f), 0.02f);
                });
            }
            fistSp = fp.ToSprite("colossus_fist", new Vector2(0.5f, 0.5f));
            // the rim glow: white, fading from the fist edge to Rim units out; tinted and faded by the image colour
            var gp = new BossPaint(256, 256);
            gp.Fill(p => fistSdf(p) - Ol - Rim, (p, d, n) => new Color(1, 1, 1, Mathf.Clamp01(-d / Rim)), 0.01f);
            fistGlowSp = gp.ToSprite("colossus_fist_rim", new Vector2(0.5f, 0.5f));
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
            // the hit flash: a violet tint capped at flashCap (part 9 fix: it was white at brightness 2 and bleached the figure)
            var ck = Tuning<ColossusTuning>.I;
            var flashCol = new Color(ck.flashTint.r, ck.flashTint.g, ck.flashTint.b, Mathf.Min(ck.flashCap, flash * 0.8f));
            trunkFlash.color = flashCol; armFlash.color = flashCol;
            if (painted)
            {
                // the painted arm cannot swing, so the whole figure leans back about the feet as the arm spring rears (strikes,
                // locked telegraphs, hit kicks) and stretches a touch while it is up
                float lean = Mathf.Clamp(armRot * 0.035f, -4f, 7f);
                holder.localRotation = Quaternion.Euler(0, 0, lean);
                holder.localScale = new Vector3(1, 1 + Mathf.Clamp(armRot, 0, 180) * 0.00025f, 1);
                artFlash.color = flashCol;
                SetBroken(dead || time < brokenUntil);
            }
            float pulse = 0.85f + 0.15f * Mathf.Sin(time * 2.2f);
            // capped (part 9 fix): uncapped it ran past alpha 1 at brightness 2.6 behind the whole figure while a mega charged
            rotLight.color = Fx.Hdr(Rot, Mathf.Min(ck.rotLightMax, (0.7f + 0.6f * megaGlow + 0.5f * chargeLvl) * pulse));
            rotLight.rectTransform.localScale = Vector3.one * (1 + ck.rotLightGrow * megaGlow);
            // the painted eye socket is small, so the glance moves the glow less there
            var look = painted ? eyeOff * 0.5f : eyeOff;
            // in a pose the knot sits where that picture has it, and the hollow's light moves along with it
            var eyeNow = EyeOr(eyeAt) + new Vector2(0, Size / 2); var moved = PoseMoved ? EyeLocal - eyeAt : Vector2.zero;
            eye.rectTransform.anchoredPosition = eyeNow + look;
            eyeCore.rectTransform.anchoredPosition = eyeNow + look * 1.6f;
            if (Posed)
            {
                rotLight.rectTransform.anchoredPosition = hollowAt + moved + new Vector2(0, Size / 2); rotLight.enabled = hollowGlowRt.GetComponent<Image>().enabled = Lit > 0;
                hollowGlowRt.anchoredPosition = hollowAt + moved + new Vector2(0, Size / 2 - 30);
            }
            megaGlow = Mathf.MoveTowards(megaGlow, 0, dt * 0.5f);
            // the knot flickers after a break
            float fl = time < flickerUntil ? (Random.value > 0.45f ? 1f : 0.12f) : 1f;
            if (showBroken) fl *= 0.5f;   // the break pose's eye is half shut
            fl *= LifeGlow * Lit;   // fight screen B: the knot breathes with a slow glow pulse
            eye.color = Fx.Hdr(Rot, fl); eyeCore.color = Fx.Hdr(new Color(1f, 0.85f, 1f), fl);
            TickGather(dt);
            TickCracks(dt);
        }

        /// <summary>The shoulder glow: grows while an attack is locked, blazes through the rear, gone after the release.</summary>
        void TickGather(float dt)
        {
            var k = Tuning<ColossusTuning>.I;
            float goal = time < rearUntil ? 1.5f : windGoal;
            windup = Mathf.MoveTowards(windup, goal, dt * (goal > windup ? 3f : 5f));
            eyeFlare = Mathf.MoveTowards(eyeFlare, 0, dt * 2.5f);
            float beat = 0.5f + 0.5f * Mathf.Sin(time * Mathf.PI * 2 * (1.5f + 2.5f * Mathf.Min(1, windup)));
            float w = Mathf.Max(0, windup) * (Posed && Player.Pose != BossPoseId.Windup ? 0 : 1);
            if (Posed) gather.rectTransform.anchoredPosition = gatherCore.rectTransform.anchoredPosition = Hand + new Vector2(0, Size / 2);
            // violet glow peaking at gatherAlpha, with a white core gatherCoreShare of its size
            float gs = (k.gatherSize + k.gatherGrow * w) * (0.88f + 0.18f * beat);
            gather.rectTransform.sizeDelta = Vector2.one * gs;
            gather.color = Fx.Hdr(k.gatherColour, Mathf.Min(k.gatherAlpha, k.gatherAlpha * w * (0.7f + 0.3f * beat)));
            gatherCore.rectTransform.sizeDelta = Vector2.one * gs * k.gatherCoreShare;
            gatherCore.color = Fx.Hdr(Color.Lerp(k.gatherColour, Color.white, k.gatherCoreWhite), Mathf.Min(k.gatherAlpha, k.gatherAlpha * w));
        }

        /// <summary>Where the blow gathers, body px: the big arm's shoulder, or the raised hand of the painted wind-up.</summary>
        Vector2 Hand => TipOr(shoulderAt);

        /// <summary>The frame the marker locks on a strike or sweep: the shoulder bursts, motes rush in, the knot flares, the trunk rears.</summary>
        void LockBurst(bool sweep)
        {
            var k = Tuning<ColossusTuning>.I;
            var at = BodyToPlay(Hand);
            Fx.Glow(FxLayer.Impact, at, k.gatherColour, k.lockBurstSize, 0.45f, k.gatherIntensity * 1.2f);
            Fx.Ring(FxLayer.Impact, at, Color.Lerp(k.gatherColour, Color.white, 0.25f), k.lockBurstSize * 0.6f, 60, 0.35f, k.gatherIntensity * 1.3f, true);
            var m = Fx.Motes(Rot, MossLit).Count(k.lockMotes); m.inward = k.lockBurstSize * 0.55f;
            Fx.Emit(FxLayer.Impact, at, m);
            Fx.Glow(FxLayer.Impact, BodyToPlay(EyeOr(eyeAt)), Rot, 280, 0.35f, 1.6f);
            eyeFlare = 1;
            Key(new BossPose { dy = 10, sy = 0.035f, rot = sweep ? -3f : 2.5f }, 0.12f, 0.15f, 0.35f);
        }

        /// <summary>The arm lets go at the end of the rear: a green flash at the shoulder and bark flung toward the target.</summary>
        void Release(Vector2 toward, bool mega)
        {
            var k = Tuning<ColossusTuning>.I;
            if (body == null) return;
            var at = Posed ? StrikeFrom : BodyToPlay(shoulderAt);
            Fx.Glow(FxLayer.Impact, at, MossLit, k.releaseGlow * (mega ? 1.4f : 1f), 0.22f, 1.4f);   // 1.4 keeps it green, not white
            var d = toward - at;
            var sp = Fx.Shards(Bark, Moss).Count(mega ? 14 : 8); sp.angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; sp.arc = 70; sp.speedMin = 300; sp.speedMax = 800; sp.sizeMin = 14; sp.sizeMax = 30; Wood(sp);
            Fx.Emit(FxLayer.Impact, at, sp);
            eyeFlare = 1;
        }

        void TickCracks(float dt)
        {
            bool seen = time - megaSeen < 0.15f;
            float tc = seen ? chargeGoal : 0, ts = seen ? splitGoal : 0;
            if (dieT >= 0) { dieT += dt; tc = 1; ts = 1; }
            chargeLvl = Mathf.MoveTowards(chargeLvl, tc, dt * (tc > chargeLvl ? 2f : 1.2f));
            splitLvl = Mathf.MoveTowards(splitLvl, ts, dt * (ts > splitLvl ? 2f : 1.2f));
            float flick = 0.75f + 0.25f * Mathf.Sin(time * 9f);
            float vis = showBroken || PoseMoved ? 0 : 1;   // the cracks are fitted to the standing figure   // the break painting has its own glowing splits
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
                dieSplit.color = Fx.Hdr(Rot, Posed ? 0 : Mathf.Clamp01(e * 1.5f));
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
            var k = Tuning<ColossusTuning>.I;
            float pulse = locked ? 1 + 0.25f * Mathf.Sin(HeroesFx.Now * 12) : 1;
            eye.rectTransform.localScale = Vector3.one * pulse * (1 + k.eyeFlare * eyeFlare);

            // WIND-UP: the frame the marker locks, the shoulder bursts; while locked it keeps gathering
            // a broken mega fizzles on its turn, so it gets no wind-up
            bool brokenMega = kind == "mega" && G != null && G.boss != null && G.boss.Broken;
            bool armed = locked && (strike || sweep) && !brokenMega;
            if (armed && !armedWas) LockBurst(sweep);
            armedWas = armed; windGoal = armed ? 1 : 0;

            // the arm lifts for a locked strike (the painted figure leans back with it), draws back for a locked sweep
            float liftGoal = locked && !brokenMega ? (sweep ? k.lockLiftSweep : strike ? k.lockLiftStrike : 0) : 0;
            armLift = Mathf.MoveTowards(armLift, liftGoal, dt * 160);

            if (strike) { float tx = HeroesFx.Card(target).x; teleX = Mathf.Abs(teleX - tx) > 300 || crackP < 0.02f ? tx : Mathf.Lerp(teleX, tx, 0.3f); }
            crackP = Mathf.MoveTowards(crackP, locked && strike && !brokenMega ? 1 : 0, dt * (locked ? k.teleCrackSpeed : 6f));
            sweepP = Mathf.MoveTowards(sweepP, locked && sweep ? 1 : 0, dt * (locked ? 4f : 6f));
            // once an attack plays, its warning crack and sweep line are spent: gone at once, not left over the cards
            if (time < teleOffUntil) { crackP = 0; sweepP = 0; }
            DrawCrack(); DrawSweepLine();
        }

        float teleOffUntil = -1;

        // a rot-violet root crack crawls in from near the screen edge along the gap between the board and the cards to the
        // target card's centre x and pulses on its top edge; it stays in the gap so it never crosses a card name. Part 9 fix:
        // it starts on screen (teleCrackStartX, 1040 on the right, 40 on the left), is a steady 6 px #B060FF line at alpha
        // 0.8 and brightness 1 (it was a 2 px pink squiggle running off the right edge), and wobbles only 2 px.
        void DrawCrack()
        {
            var k = Tuning<ColossusTuning>.I;
            int n = crackSeg.Length;
            bool on = crackP > 0.001f;
            float pul = 0.65f + 0.35f * Mathf.Sin(HeroesFx.Now * 14);
            float y0 = k.teleCrackY0, yEnd = k.teleCrackYEnd;
            float sx = teleX < 540 ? 1080f - k.teleCrackStartX : k.teleCrackStartX;
            var cc = k.teleCrackColour;
            var prev = new Vector2(sx, y0);
            float front = crackP * n;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 1f) / n;
                var pt = new Vector2(Mathf.Lerp(sx, teleX, t), Mathf.Lerp(y0, yEnd, t * t) + (i == n - 1 ? 0 : Mathf.Sin(i * 2.7f + 1f) * k.teleCrackWobble));
                var d = pt - prev; var im = crackSeg[i];
                float vis = Mathf.Clamp01(front - i);
                im.rectTransform.anchoredPosition = (prev + pt) / 2;
                im.rectTransform.sizeDelta = new Vector2(d.magnitude + k.teleCrackWidth * 0.5f, k.teleCrackWidth);
                im.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                im.color = Fx.Hdr(cc, on ? cc.a * vis : 0);
                prev = pt;
            }
            // a small violet glow on the crawling tip, gone once it arrives
            float hx = Mathf.Lerp(sx, teleX, Mathf.Clamp01(crackP));
            crackHead.rectTransform.anchoredPosition = new Vector2(hx, y0 + (yEnd - y0) * crackP * crackP);
            crackHead.rectTransform.sizeDelta = Vector2.one * 36;
            crackHead.color = Fx.Hdr(cc, on && crackP < 0.98f ? cc.a * 0.8f : 0);
            // it pulses on the card's top edge once it arrives (a flat glow, 36 px tall, kept in the gap)
            float arrive = Mathf.Clamp01((crackP - 0.8f) / 0.2f);
            crackPulse.rectTransform.anchoredPosition = new Vector2(teleX, yEnd);
            crackPulse.rectTransform.sizeDelta = new Vector2(230, 36) * (1 + 0.15f * Mathf.Sin(HeroesFx.Now * 14));
            crackPulse.color = Fx.Hdr(cc, arrive * cc.a * (0.4f + 0.4f * pul));
        }

        // a thin violet line along the whole hero row, in the gap above the cards
        void DrawSweepLine()
        {
            float y = Tuning<ColossusTuning>.I.teleCrackYEnd;
            float pul = 0.65f + 0.35f * Mathf.Sin(HeroesFx.Now * 12);
            float w = 1000 * Ease.OutCubic(sweepP);
            sweepLine.rectTransform.anchoredPosition = new Vector2(540, y);
            sweepLine.rectTransform.sizeDelta = new Vector2(w, 4);
            sweepLine.color = Fx.Hdr(Rot, sweepP > 0.001f ? 0.9f * pul : 0);
            sweepGlow.rectTransform.anchoredPosition = new Vector2(540, y);
            sweepGlow.rectTransform.sizeDelta = new Vector2(w * 1.1f, 36);
            sweepGlow.color = Fx.Hdr(Rot, sweepP * 0.5f * pul);
        }

        public override void MegaCharge(float charge, float cracks)
        {
            // BossStage calls this every frame while a mega is planned; a gap means a new mega just started (the same frame
            // BossStage stamps its name)
            if (time - megaSeen > 0.5f && painted && art.cutin != null) PlayCutin();
            megaGlow = Mathf.Max(megaGlow, 0.3f + 0.7f * charge); megaSeen = time; chargeGoal = charge; splitGoal = cracks;
        }

        /// <summary>Heavy: down and back, a moment there, and slowly up again. Chips of bark drop.</summary>
        protected override BossPose PlainPose(PlainHitTuning k, float t, float side) =>
            new BossPose { dx = side * k.heavyPush.x, dy = -k.heavyPush.y, sx = k.heavyGive.x * 0.4f, sy = -k.heavyGive.x, rot = -side * k.heavyGive.y } * Push(t, k.heavyTime);
        protected override void PlainChips(PlainHitTuning k, Vector2 at, float share)
        {
            var b = Fx.Shards(Bark, Moss).Count(Mathf.Max(1, Mathf.RoundToInt(PlainHitTuning.Of(k.bark, PlainSize) * share))); b.speedMin *= 0.5f; b.speedMax *= 0.6f; b.radius = 70; b.sizeMax *= 0.75f;
            Fx.Emit(FxLayer.Impact, at, Wood(b));
        }

        public override void Hit(double d, bool big, int c)
        {
            base.Hit(d, big, c);
            armVel += big ? -260 : -80;
            if (big) Fx.Emit(FxLayer.Impact, Centre + new Vector2(0, 150), Wood(Fx.Shards(Bark, Moss).Count(10)));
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

        protected override Color CrackColour => Rot;
        protected override void BrokenPose(float hold) { brokenUntil = time + hold; SetBroken(true); }
        public override void OnMegaBreak()
        {
            brokenUntil = time + Tuning<ColossusTuning>.I.breakHold; SetBroken(true);   // before the impact frame BossStage takes next
            base.OnMegaBreak();
            if (EndingsEnabled) { DropRaisedArm(); return; }
            armTarget = 0; armVel -= 400; limpUntil = time + 1.5f; flickerUntil = time + 1.4f;
            CrackBurst(7, 1f);
            // dust bursts out of the broken body, behind the bark BossStage.BreakPieces throws
            Abilities.ElementFx.Dust(BodyToPlay(new Vector2(0, -60)), Tuning<ColossusTuning>.I.breakDust, new Color(Dust.r, Dust.g, Dust.b, 0.9f), 0.95f, false);
            Fx.Emit(FxLayer.Impact, BodyToPlay(new Vector2(0, 40)), Fx.Embers(Rot, new Color(1f, 0.85f, 1f)).Count(30));
        }

        void DropRaisedArm()
        {
            var k = Tuning<HitFeelTuning>.I;
            float life = k.Duration(k.cancelSeconds);
            Vector2 start = Posed ? TipAt(BossPoseId.Windup) : BodyToPlay(Hand);
            if (Calm) { EndingRim("Broken roots", start, MossLit, k.cancelRimSize, life); return; }

            float side = start.x < Centre.x ? -1f : 1f;
            Vector2 shoulder = BodyToPlay(shoulderAt);
            Vector2 end = start + new Vector2(side * k.barkStartWidth, -k.barkFall);
            var positions = new List<Vector2>();
            for (int i = 0; i < k.barkCount; i++)
                positions.Add(Vector2.Lerp(shoulder, start, (i + 1f) / k.barkCount));
            var bark = CancelDebris(Bark, Moss, k.barkCount, life);
            bark.angle = k.barkAngle; bark.arc = k.barkArc;
            bark.speedMax = k.barkTravel;
            Fx.EmitAt(FxLayer.Impact, positions, Wood(bark), k.barkCount);
            S.After(life * k.barkDustDelay, () =>
            {
                var dust = Fx.Smoke(Dust).Count(k.dustCount);
                dust.real = true; dust.lifeMax = life * (1 - k.barkDustDelay); dust.lifeMin = dust.lifeMax * k.cancelPoseFraction;
                Fx.Emit(FxLayer.Impact, end, dust);
                Fx.Flip(FxLayer.Impact, "flip-dust-puff", end, k.barkDustWidth, life * (1 - k.barkDustDelay), Dust, real: true);
            }, true);
        }

        public override void OnBreak()
        {
            base.OnBreak();
            if (EndingsEnabled) return;
            armTarget = 0; armVel -= 220; limpUntil = time + 0.8f; flickerUntil = time + 0.7f;
            CrackBurst(3, 0.6f);
        }

        public override float Die()
        {
            dead = true; SetBroken(true);   // before base.Die takes its impact frame
            float len = base.Die();
            if (EndingsEnabled) return len;
            dieT = 0; limpUntil = time + 2f; flickerUntil = time + 1f;
            var crown = BodyToPlay(crownAt); var mid = BodyToPlay(painted ? hollowAt : new Vector2(-20, 0));
            // crown splinters fly
            var sp = Fx.Shards(Bark, Moss).Count(22); sp.angle = 90; sp.arc = 160; sp.speedMin = 500; sp.speedMax = 1300; sp.sizeMin = 20; sp.sizeMax = 46;
            Fx.Emit(FxLayer.Impact, crown, Wood(sp));
            // violet light escapes upward through the split
            var up = Fx.Embers(Rot, new Color(1f, 0.85f, 1f)).Count(44); up.gravity = -520; up.speedMin = 120; up.speedMax = 420; up.radius = 110; up.lifeMin = 0.8f; up.lifeMax = 1.4f; up.sizeMin = 8; up.sizeMax = 20; up.intensity = 3.2f;
            Fx.Emit(FxLayer.Impact, mid, up);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), mid + new Vector2(0, 500), new Vector2(420, 1400), Color.white, FxMat.Add(1.3f), 1.1f, (it, p) => it.img.color = Fx.Hdr(Rot, 0.55f * Ease.Bump(p, 0.25f)), 0.1f, true);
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
            float land = sweep || kind == "sweep" ? Sweep(mega) : kind == "slash" && !mega ? Rake(target) : Strike(target, mega);
            // the lock telegraph is spent: kill it now and keep it off through the attack and its tail
            teleOffUntil = time + land + 0.6f; crackP = 0; sweepP = 0; DrawCrack(); DrawSweepLine();
            return land;
        }

        static readonly Color Dust = new Color(0.42f, 0.36f, 0.26f, 0.6f);

        /// <summary>
        /// Strike and Hollow Crush in four steps. Wind-up: the shoulder has been gathering since the marker locked; in the
        /// rear the knot swivels to the card, the trunk rears and the shoulder blazes. Travel: the fist reaches out of the
        /// shoulder to the top of the slot's column on a bark arm, then drops down the column (bent into the guard's card at
        /// 70% when Orrin takes it). Impact: rings, bark shards, a crater and ground cracks, sized by weight. Aftermath: the
        /// fist rests in the crater, the arm pulls back into the shoulder, dust settles and rot embers rise from the cracks.
        /// </summary>
        float Strike(int target, bool mega)
        {
            var k = Tuning<ColossusTuning>.I;
            if (target < 0 || target > 4) target = 2;
            float rear = mega ? 0.35f : 0.18f, travel = mega ? 0.15f : 0.16f, land = rear + travel;
            int guard = AtkGuard >= 0 && AtkGuard < 5 && AtkGuard != target ? AtkGuard : -1;
            int slot = guard >= 0 ? guard : target;
            var aim = HeroesFx.CardTop(target); var at = HeroesFx.CardTop(slot);
            // WIND-UP: knot swivels, trunk rears, arm comes up overhead, the shoulder blazes until the release
            eyeOff = (HeroesFx.Card(target) - Centre).normalized * 16; eyeFlare = 1;
            Key(new BossPose { dy = mega ? 30 : 18, sy = mega ? 0.06f : 0.03f, rot = target < 2 ? 4 : target > 2 ? -4 : 0 }, rear * 0.8f, rear * 0.2f, 0.4f);
            armTarget = mega ? 165 : 140;
            rearUntil = time + rear;
            var aimCard = HeroesFx.Card(target);
            S.After(Posed ? land - StrikeLead : rear, () => { armTarget = -10; Key(new BossPose { dy = -14, sy = -0.06f }, 0.06f, 0.05f, 0.3f); Release(aimCard, mega); }, true);
            if (mega)
            {
                Fx.Dim(FxLayer.Back, Color.black, 0.6f, 1.3f, 0.3f, 0.3f, true);   // background to 60 percent, like Rime and Veil
                megaGlow = 1;
                var burn = Fx.Embers(MossLit, new Color(0.9f, 1f, 0.5f)); burn.count = 40; burn.radius = 160;
                Fx.Emit(FxLayer.Impact, BodyToPlay(Hand), burn);
            }
            float w = mega ? k.fistMega : k.fistStrike;

            // where the fist lands: its centre on the card's top third, the knuckles on the card below the name
            var hitEnd = new Vector2(at.x, k.fistLandY); var aimEnd = new Vector2(aim.x, k.fistLandY);
            var knuckles = hitEnd + new Vector2(0, -w * 0.3f);
            // WARNING: a dark fist shadow grows on the card that will be hit from nothing to full size at land, over a faint glow
            var sat = knuckles;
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
                it.img.color = new Color(0.03f, 0.01f, 0.05f, 0.8f * g);
            }, 0, true);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), knuckles + new Vector2(0, 8), Vector2.zero, Rot, FxMat.Add(1.2f), land, (it, p) =>
            {
                float g = Ease.InQuad(p);
                it.rt.sizeDelta = new Vector2(w * 1.5f, w * 0.28f) * (0.4f + 0.6f * g);
                it.img.color = Fx.Hdr(Rot, 0.5f * g * (0.8f + 0.2f * Mathf.Sin(it.age * 40)));
            }, 0, true);

            // TRAVEL: the fist leaves the shoulder in the last reachTime of the rear, reaches the top of the column, then drops
            // down it with the knuckles leading; the bark arm runs from the shoulder to the fist the whole way
            var colTop = new Vector2(aim.x, k.fistStartY);
            float reach = Mathf.Min(k.reachTime, rear * 0.7f), start = rear - reach;
            float total = land + k.retractHold + k.retractTime;
            Vector2 Head(float t)
            {
                if (t < rear) return Vector2.Lerp(ShoulderNow(), colTop, Ease.OutCubic(Mathf.Clamp01((t - start) / reach)));
                if (t < land) return GuardPath(colTop, aimEnd, hitEnd, guard >= 0, Ease.InQuad((t - rear) / travel));
                float back = t - land - k.retractHold;
                return back <= 0 ? hitEnd : Vector2.Lerp(hitEnd, ShoulderNow(), Ease.InQuad(Mathf.Clamp01(back / k.retractTime)));
            }
            float Alpha(float t) => Mathf.Clamp01((t - start) / 0.05f) * (1 - Mathf.Clamp01((t - (total - 0.08f)) / 0.08f));
            float HeadScale(float t) => t < rear ? Mathf.Lerp(0.5f, 1f, Ease.OutCubic(Mathf.Clamp01((t - start) / reach))) : t < land + k.retractHold ? 1 : Mathf.Lerp(1f, 0.4f, Mathf.Clamp01((t - land - k.retractHold) / k.retractTime));
            // the painted arm slams down itself: the blow leaves its claws, and no second arm is drawn
            if (Posed) Streak(hitEnd, land, mega ? 1.7f : 1.1f);
            else BarkArm(start, total, mega ? k.rootWidthMega : k.rootWidthStrike, mega ? k.rootWristMega : k.rootWristStrike, w, Head, Alpha, HeadScale, t => t >= rear && t < land);
            for (int i = 0; i < (Posed ? 0 : 4); i++)
            {
                float t = rear + i * 0.035f; var pos = Head(t);
                S.After(t, () =>
                {
                    var lf = Fx.Embers(MossLit, Moss); lf.shape = FxShape.Leaf; lf.count = mega ? 3 : 2; lf.gravity = 180; lf.speedMin = 30; lf.speedMax = 140; lf.sizeMin = 16; lf.sizeMax = 26;
                    lf.lifeMin = 0.5f; lf.lifeMax = 0.9f; lf.spin = 320; lf.additive = false; lf.intensity = 1f; lf.radius = w * 0.35f; lf.noise = 15; lf.shrink = false;
                    Fx.Emit(FxLayer.Travel, pos, lf);
                }, true);
            }

            // the painted Hollow Crush effect layer (bark fist, shockwave, splinters) flashes over the screen at the mega's landing
            if (mega && painted && art.fx != null) MegaFxOverlay(land);

            // IMPACT: ring, shards, smoke, shake, a crater dent ring and ground cracks; AFTERMATH: dust settles, embers rise
            S.After(land, () =>
            {
                Land(at, mega ? 2 : 1);
                // rings and shards spread from the knuckles, the rings about one hero wide (they were three wide); the cracks stay in the card art
                // the painted dust and bark carry it; the drawn rings only stand in when they are missing
                bool dusty = DustPuff(knuckles, (mega ? 1.5f : 1f) * k.dustWidth, 0);
                var ring = Fx.Flip(FxLayer.Impact, "flip-ring", knuckles, mega ? k.slamRing.y : k.slamRing.x, 0, MossLit, 0, k.slamRing.z, 0, true);
                if (ring != null) Behind(ring);
                if (!dusty) Fx.Ring(FxLayer.Impact, knuckles, MossLit, 40, mega ? 220 : 130, 0.35f, 1.6f, false, 0, 0.35f);
                if (!dusty) Fx.Ring(FxLayer.Impact, knuckles + new Vector2(0, 6), Rot, 30, mega ? 280 : 170, 0.3f, 1.6f, true, 0, 0.3f);
                var sp = Fx.Shards(Bark, Moss).Count(mega ? 30 : 16); sp.angle = 90; sp.arc = 150;
                Fx.Emit(FxLayer.Impact, knuckles, Wood(sp));
                if (!dusty) Fx.Emit(FxLayer.Impact, knuckles, Fx.Smoke(new Color(0.25f, 0.22f, 0.16f, 0.6f)).Count(6));
                Crater(knuckles, w, mega ? 1.3f : 1f, dusty);
                CrackStar(new Vector2(at.x, (k.crackArtY.x + k.crackArtY.y) * 0.5f), mega ? k.cracksMega : k.cracksStrike, mega ? k.crackLenMega : k.crackLenStrike,
                    k.crackWidth * (mega ? 1.5f : 1f), 0, 360, k.crackArtHalfW * (mega ? 1.6f : 1f));
                Behind(BossSheets.Roots(HeroesFx.CardFeet(slot), mega));
                Aftermath(knuckles, w, mega ? k.aftermathEmbers * 2 : k.aftermathEmbers);
                if (mega) { HeroFrame(new Color(0.09f, 0.16f, 0.08f), at, Rot, HeroTargets(slot), 3, true); fx.FlashHero(slot); S.Shake(5, Vector2.down); S.HitStop(4); S.PostPulse(0.8f); }
            }, true);
            return land;
        }

        /// <summary>
        /// Slash: the arm comes over the top with three thorn claws out, rakes them down the hero, and the claw marks run on down
        /// the hero's gem column, the column the slash freezes. Same wind-up and landing time as a strike (0.34 s), but nothing
        /// lands and stays: the hand passes through, so it reads as a cut and not as the strike's punch.
        /// </summary>
        float Rake(int target)
        {
            var k = Tuning<ColossusTuning>.I;
            if (target < 0 || target > 4) target = 2;
            const float rear = 0.18f, land = 0.34f, through = 0.1f;   // through: seconds from the hit to the end of the stroke
            var at = HeroesFx.Card(target); float side = target < 2 ? 1 : -1;   // it rakes inward from the outer shoulder, so it stays on the screen
            float top = HeroesFx.CardHead(target).y + 60, foot = HeroesFx.CardFeet(target).y + 30;
            eyeOff = (at - Centre).normalized * 16; eyeFlare = 1;
            Key(new BossPose { dy = 18, sy = 0.03f, dx = side * 24, rot = -side * 5 }, rear * 0.8f, rear * 0.2f, 0.2f);
            armTarget = 150; rearUntil = time + rear;
            S.After(rear, () => { armTarget = -40; if (!Posed) Key(new BossPose { dy = -16, sy = -0.05f, dx = -side * 34, rot = side * 7 }, 0.08f, 0.1f, 0.35f); Release(at, false); S.After(0.35f, () => armTarget = 0, true); }, true);

            float w = k.clawHand, start = rear - Mathf.Min(k.reachTime, rear * 0.7f), total = land + through + k.retractTime;
            var from = new Vector2(at.x - side * k.clawSlant, top + 130); var to = new Vector2(at.x + side * k.clawSlant, foot + w * 0.4f);
            Vector2 Head(float t)
            {
                if (t < rear) return Vector2.Lerp(ShoulderNow(), from, Ease.OutCubic(Mathf.Clamp01((t - start) / (rear - start))));
                if (t < land + through) { float q = (t - rear) / (land + through - rear); return Vector2.Lerp(from, to, q * q * (3 - 2 * q)); }
                return Vector2.Lerp(to, ShoulderNow(), Ease.InQuad(Mathf.Clamp01((t - land - through) / k.retractTime)));
            }
            float Alpha(float t) => Mathf.Clamp01((t - start) / 0.05f) * (1 - Mathf.Clamp01((t - (total - 0.08f)) / 0.08f));
            float Scale(float t) => t < rear ? Mathf.Lerp(0.5f, 1f, Ease.OutCubic(Mathf.Clamp01((t - start) / (rear - start)))) : t < land + through ? 1 : Mathf.Lerp(1f, 0.4f, Mathf.Clamp01((t - land - through) / k.retractTime));
            // the claws: painted thorns, points down, their feet under the knuckles of the hand drawn after them
            for (int i = -1; i <= 1; i++)
            {
                var sp = Posed ? null : FxArt.Pick("grove-thorn", i + 1); if (sp == null) break;
                int n = i; float h = k.clawLength * (i == 0 ? 1.1f : 1f), cw = h * FxArt.Aspect("grove-thorn"); var tint = k.clawTint;
                S.Sprite(FxLayer.Travel, sp, from, new Vector2(cw, h), new Color(1, 1, 1, 0), FxMat.Alpha(), total - start, (it, p) =>
                {
                    float t = start + it.age, s = Scale(t);
                    it.rt.pivot = new Vector2(0.5f, 0.1f);
                    it.rt.anchoredPosition = Head(t) + new Vector2(n * w * 0.27f, -w * 0.22f) * s;
                    it.rt.localRotation = Quaternion.Euler(0, 0, 180 + n * 10);
                    it.rt.localScale = new Vector3(-side, 1, 1) * s;
                    it.img.color = new Color(tint.r, tint.g, tint.b, Alpha(t));
                }, start, true);
            }
            if (Posed) Streak(from, land, 0.9f);   // the claws of the painted hand do the raking
            else BarkArm(start, total, k.rootWidthStrike, k.rootWristStrike, w, Head, Alpha, Scale, t => t >= rear && t < land + through);

            // the marks: three on the hero as the claws pass, then straight on down the board. The names and health bars between stay clear
            var dark = new Color(0.07f, 0.02f, 0.09f, 0.75f); float boardTop = HeroesFx.Cell(0).y + 96, boardFoot = HeroesFx.Cell(20).y - 90;
            for (int i = -1; i <= 1; i++)
            {
                float x = i * k.clawGap, up = i == 0 ? 0 : -30;
                Gash(FxLayer.Impact, new Vector2(from.x + x, top + up), new Vector2(to.x + x, foot + up * 0.5f), k.clawMark, Rot, dark, k.clawBright, land - 0.07f + 0.015f * (i + 1), 0.13f, k.clawHold, 0.25f);
                Gash(FxLayer.BoardFx, new Vector2(at.x + x, boardTop), new Vector2(at.x + x + side * 14, boardFoot - up), k.clawMark * 0.8f, Rot, dark, k.clawBright, land + through + 0.015f * (i + 1), k.clawRun, k.clawHold, 0.25f);
            }
            for (int r = 0; r < 5; r++)
            {
                var cell = new Vector2(at.x, HeroesFx.Cell(r * 5).y);
                S.After(land + through + k.clawRun * (r + 0.5f) / 5f, () =>
                {
                    var c = Fx.Shards(Bark, BarkDark).Count(3); c.angle = 90; c.arc = 150; c.radius = 50; c.speedMin = 120; c.speedMax = 380; c.gravity = 1500; c.sizeMin = 10; c.sizeMax = 20;
                    Fx.Emit(FxLayer.BoardFx, cell, Wood(c));
                }, true);
            }
            S.After(land, () =>
            {
                Land(HeroesFx.CardTop(target), 1);
                HeroFrame(new Color(0.09f, 0.16f, 0.08f), at, Rot, HeroTargets(target), 2); if (fx != null) fx.FlashHero(target);
                var sp = Fx.Shards(Bark, Moss).Count(14); sp.angle = side > 0 ? -50 : 230; sp.arc = 80;
                Fx.Emit(FxLayer.Impact, at, Wood(sp));
            }, true);
            return land;
        }

        Vector2 shoulderLast;
        /// <summary>Play px of the big arm's shoulder this frame (follows the pose), or where it last was once the view is gone.</summary>
        Vector2 ShoulderNow() { if (body != null) shoulderLast = BodyToPlay(shoulderAt); return shoulderLast; }

        static void Seg(Image im, Vector2 p, Vector2 q, float w, Color c)
        {
            var d = q - p; float len = d.magnitude;
            im.rectTransform.anchoredPosition = (p + q) * 0.5f;
            im.rectTransform.sizeDelta = new Vector2(len + w * 0.5f, w);
            im.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            im.color = c;
        }

        /// <summary>
        /// The Colossus's travelling body: a bark arm tapered from <paramref name="width"/> at the shoulder to
        /// <paramref name="wrist"/> (dark outline, bark, broken bark streaks, a dark rot seam, moss tufts) from the shoulder to
        /// a knuckled bark fist with a violet rim at <paramref name="head"/>, redrawn every frame from <paramref name="t0"/> to
        /// <paramref name="t1"/> seconds after the attack began. The arm rises over the boss and comes down onto the head, the
        /// knuckles leading. Fading copies of the fist trail it while <paramref name="trailOn"/>. Strikes only: a sweep has its own short
        /// forearm (<see cref="SweepFist"/>), since this arm drawn out across the whole row went as thin as a rope.
        /// </summary>
        void BarkArm(float t0, float t1, float width, float wrist, float fist, System.Func<float, Vector2> head, System.Func<float, float> alpha, System.Func<float, float> scale,
            System.Func<float, bool> trailOn)
        {
            var k = Tuning<ColossusTuning>.I;
            const int N = 16; int nTrail = Mathf.Max(0, k.trailCopies);
            int nStreak = Mathf.Clamp(k.rootStreaks, 0, 3);
            var g = S.Group(FxLayer.Travel, Vector2.zero, t1 - t0, null, t0, true);
            Image Kid(string n, Sprite sp, Material mat)
            {
                var go = new GameObject(n, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var r = (RectTransform)go.transform; r.SetParent(g.rt, false); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.pivot = new Vector2(0.5f, 0.5f);
                var im = go.GetComponent<Image>(); im.sprite = sp; im.material = mat; im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
                return im;
            }
            // draw order, back to front: fist rim glow, side twigs and their leaves (their roots hide under the arm), arm
            // outline, bark, knots, the dark shadow edge, bark streak dashes, rot seam, moss tufts, trail, fist
            int nKnot = Mathf.Clamp(k.rootKnots, 0, 6), nTwig = Mathf.Clamp(k.rootTwigs, 0, 2);
            var rim = Kid("rim", fistGlowSp, FxMat.Add(1f));
            var sq = FxTex.Get(FxShape.Square); var dot = FxTex.Get(FxShape.Dot); var leaf = FxTex.Get(FxShape.Leaf);
            var twigDark = new Image[nTwig]; var twigBark = new Image[nTwig]; var twigLeaves = new Image[nTwig, 2];
            for (int i = 0; i < nTwig; i++) { twigDark[i] = Kid("twigDark", sq, FxMat.Alpha()); twigBark[i] = Kid("twig", sq, FxMat.Alpha()); }
            for (int i = 0; i < nTwig; i++) for (int j = 0; j < 2; j++) twigLeaves[i, j] = Kid("twigLeaf", leaf, FxMat.Alpha());
            // the painted root arm (shoulder at the top of colossus-arm), laid end to end along the curve in place of the
            // drawn bark, knots, twigs and moss; null keeps the drawn arm
            var armArt = FxArt.Get("colossus-arm");
            var armPieces = new Image[armArt != null ? 6 : 0];
            for (int i = 0; i < armPieces.Length; i++) armPieces[i] = Kid("armArt", armArt, FxMat.Alpha());
            var dark = new Image[N]; var bark = new Image[N]; var core = new Image[N]; var streak = new Image[nStreak, N]; var shadow = new Image[N];
            for (int i = 0; i < N; i++) dark[i] = Kid("dark", sq, FxMat.Alpha());
            for (int i = 0; i < N; i++) bark[i] = Kid("bark", sq, FxMat.Alpha());
            var knotDark = new Image[nKnot]; var knotBark = new Image[nKnot]; var knotEye = new Image[nKnot];
            for (int i = 0; i < nKnot; i++) { knotDark[i] = Kid("knotDark", dot, FxMat.Alpha()); knotBark[i] = Kid("knot", dot, FxMat.Alpha()); knotEye[i] = Kid("knotEye", dot, FxMat.Alpha()); }
            for (int i = 0; i < N; i++) shadow[i] = Kid("shadow", sq, FxMat.Alpha());
            for (int j = 0; j < nStreak; j++) for (int i = 0; i < N; i++) streak[j, i] = Kid("streak", sq, FxMat.Alpha());
            // the seam is a dark rot line, alpha blended: the old additive violet seam clipped to white and read as a road line
            for (int i = 0; i < N; i++) core[i] = Kid("seam", sq, FxMat.Alpha());
            var tufts = new Image[4];
            for (int i = 0; i < tufts.Length; i++) tufts[i] = Kid("moss", FxTex.Get(FxShape.Leaf), FxMat.Alpha());
            var trail = new Image[nTrail];
            // the painted root fist (knuckles down, wrist at the top), white tint; no violet rim behind it
            var fistArt = FxArt.Get("colossus-fist");
            var fistUse = fistArt != null ? fistArt : fistSp;
            for (int i = nTrail - 1; i >= 0; i--) trail[i] = Kid("trail", fistUse, FxMat.Alpha());
            // the painted fist is cut off flat at the wrist. A dark bark knot under the fist rounds the cut off and a soft
            // shade over it fades the cut line into the knot, so the arm seems to grow out of the fist (scrb_09_sweep_3
            // showed the bare cut as a straight edge on the struck hero)
            var cuff = fistArt != null ? Kid("cuff", dot, FxMat.Alpha()) : null;
            var fistIm = Kid("fist", fistUse, FxMat.Alpha());
            var cuffShade = fistArt != null ? Kid("cuffShade", FxTex.Get(FxShape.Glow), FxMat.Alpha()) : null;
            // with the painted arm, the drawn arm's parts (and the rim glow with the painted fist) are never placed: switch
            // them off, so none of them is left lying in the scene as an unplaced 100 px square
            if (armArt != null)
                for (int i = 0; i < g.rt.childCount; i++)
                {
                    var ch = g.rt.GetChild(i); string n = ch.name;
                    if (n != "armArt" && n != "fist" && n != "trail" && n != "cuff" && n != "cuffShade" && !(n == "rim" && fistArt == null)) ch.gameObject.SetActive(false);
                }
            foreach (var tr0 in trail) tr0.enabled = false;   // a trail copy is drawn only while it is on
            // streaks sit at these shares of the half width from the centre line, broken into one 20 to 50 px dash per arm
            // segment at a fixed random spot, so they read as bark grain, not rails (part 9 fix)
            float[] streakAt = { -0.55f, 0.42f, -0.18f };
            float Hash(int a, int b) { float v = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }
            float rot = 0;
            float FistRot(float t, Vector2 h)
            {
                var d = h - head(t - 0.02f);
                if (d.sqrMagnitude > 4f) rot = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f;   // the knuckles (the sprite's bottom) lead
                return rot;
            }
            g.tick = (it, p) =>
            {
                float t = t0 + it.age, al = alpha(t);
                var h = head(t); var a = ShoulderNow();
                float sc = scale(t), r = FistRot(t, h);
                // the arm ends at the wrist of the painted fist (the middle of its flat cut), not at the fist's centre
                var wristDir = new Vector2(-Mathf.Sin(r * Mathf.Deg2Rad), Mathf.Cos(r * Mathf.Deg2Rad));   // the sprite's up: from the knuckles to the wrist
                var e = fistArt != null ? h + wristDir * (fist * sc * k.fistWristAt) : h;
                var c = new Vector2(Mathf.Lerp(a.x, e.x, 0.85f), Mathf.Max(a.y, e.y) + k.rootArc);
                Vector2 Bez(float u) { float v = 1 - u; return v * v * a + 2 * v * u * c + u * u * e; }
                var span = e - a; var perp = span.sqrMagnitude > 1 ? new Vector2(-span.y, span.x).normalized : Vector2.up;
                Vector2 Pt(float u) => Bez(u) + perp * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(u * 9f + t * 7f) * k.rootWobble;
                var darkC = new Color(k.rootDark.r, k.rootDark.g, k.rootDark.b, al);
                var seamC = new Color(k.rootSeam.r, k.rootSeam.g, k.rootSeam.b, k.rootSeam.a * al);
                var strC = new Color(k.rootStreak.r, k.rootStreak.g, k.rootStreak.b, k.rootStreak.a * al);
                var shC = new Color(k.rootShadow.r, k.rootShadow.g, k.rootShadow.b, k.rootShadow.a * al);
                if (armArt != null)
                {
                    // arc length along the curve, then up to six copies of the painted arm, each a chord of an equal share
                    var pts = new Vector2[N + 1]; var cum = new float[N + 1];
                    for (int i = 0; i <= N; i++) { pts[i] = Pt((float)i / N); if (i > 0) cum[i] = cum[i - 1] + (pts[i] - pts[i - 1]).magnitude; }
                    float total = cum[N];
                    Vector2 At(float d)
                    {
                        for (int i = 1; i <= N; i++) if (cum[i] >= d) { float f = cum[i] > cum[i - 1] ? (d - cum[i - 1]) / (cum[i] - cum[i - 1]) : 0; return Vector2.Lerp(pts[i - 1], pts[i], f); }
                        return pts[N];
                    }
                    float aspect = armArt.rect.height / Mathf.Max(1f, armArt.rect.width);
                    int n = Mathf.Clamp(Mathf.CeilToInt(total / Mathf.Max(40f, width * aspect)), 1, armPieces.Length);
                    for (int i = 0; i < armPieces.Length; i++)
                    {
                        var im = armPieces[i];
                        if (i >= n || total < 1) { im.color = Color.clear; continue; }
                        float s0 = total * i / n, s1 = total * (i + 1) / n;
                        var q0 = At(s0); var q1 = At(s1); var d = q1 - q0;
                        float wd = Mathf.Lerp(width, wrist, (s0 + s1) * 0.5f / total) * 1.3f;
                        var rt = im.rectTransform; rt.anchoredPosition = (q0 + q1) * 0.5f; rt.sizeDelta = new Vector2(wd, d.magnitude * 1.1f);
                        rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg - 90f);   // the shoulder end of the art faces the shoulder
                        im.color = new Color(1, 1, 1, al);
                    }
                }
                else
                {
                for (int i = 0; i < N; i++)
                {
                    float u0 = (float)i / N, u1 = (float)(i + 1) / N, um = (u0 + u1) * 0.5f;
                    var p0 = Pt(u0); var p1 = Pt(u1);
                    // tapered from the shoulder width to the wrist width
                    float wd = Mathf.Lerp(width, wrist, um);
                    float shade = 0.85f + 0.3f * Mathf.PerlinNoise(um * 6f, 1.7f);
                    Seg(dark[i], p0, p1, wd + k.rootOutline, darkC);
                    Seg(bark[i], p0, p1, wd, new Color(k.rootBark.r * shade, k.rootBark.g * shade, k.rootBark.b * shade, al));
                    // the local side direction of this segment, so streaks follow the curve
                    var sd = p1 - p0; var sp = sd.sqrMagnitude > 0.01f ? new Vector2(-sd.y, sd.x).normalized : perp;
                    // the shadow edge: a 4 px #4A3220 line just inside the bark edge on one side
                    var so = -sp * (wd * 0.5f - k.rootShadowWidth * 0.5f);
                    Seg(shadow[i], p0 + so, p1 + so, k.rootShadowWidth, shC);
                    float segL = sd.magnitude;
                    for (int j = 0; j < nStreak; j++)
                    {
                        var off = sp * (wd * 0.5f * streakAt[j]);
                        // one dash per segment: 20 to 50 px, never more than half the segment, so a gap at least as long follows
                        float dl = Mathf.Min(Mathf.Lerp(k.streakDash.x, k.streakDash.y, Hash(i, j)), segL * 0.5f);
                        float f0 = segL > 0.01f ? Hash(j + 7, i + 3) * (1 - dl / segL) : 0, f1 = segL > 0.01f ? f0 + dl / segL : 0;
                        Seg(streak[j, i], Vector2.Lerp(p0, p1, f0) + off, Vector2.Lerp(p0, p1, f1) + off, k.rootStreakWidth, dl > 2 ? strC : Color.clear);
                    }
                    Seg(core[i], p0, p1, k.rootCore, seamC);
                }
                // knots: rounded bulges knotBulge px past the arm on each side, a darker bark with a dark eye, spread along the arm
                var knotC = new Color(k.rootBark.r * 0.78f, k.rootBark.g * 0.78f, k.rootBark.b * 0.78f, al);
                for (int i = 0; i < nKnot; i++)
                {
                    float u = 0.12f + 0.76f * (i + 0.5f) / nKnot;
                    var q = Pt(u); var dq = Pt(Mathf.Min(1, u + 0.01f)) - Pt(Mathf.Max(0, u - 0.01f));
                    float ang = Mathf.Atan2(dq.y, dq.x) * Mathf.Rad2Deg, wd = Mathf.Lerp(width, wrist, u);
                    // a Dot is solid to about 0.78 of its rect, so each rect is the wanted size over 0.78
                    float across = wd + 2 * k.knotBulge, along = wd * 0.6f + 10;
                    var kd = knotDark[i].rectTransform; kd.anchoredPosition = q; kd.localRotation = Quaternion.Euler(0, 0, ang);
                    kd.sizeDelta = new Vector2(along + k.rootOutline, across + k.rootOutline) / 0.78f;
                    knotDark[i].color = darkC;
                    var kb = knotBark[i].rectTransform; kb.anchoredPosition = q; kb.localRotation = Quaternion.Euler(0, 0, ang);
                    kb.sizeDelta = new Vector2(along, across) / 0.78f;
                    knotBark[i].color = knotC;
                    var ke = knotEye[i].rectTransform; ke.anchoredPosition = q; ke.localRotation = Quaternion.Euler(0, 0, ang);
                    ke.sizeDelta = new Vector2(along * 0.35f, across * 0.3f) / 0.78f;
                    knotEye[i].color = darkC;
                }
                // side twigs off alternate sides, angled toward the fist, each with two leaves
                for (int i = 0; i < nTwig; i++)
                {
                    float u = i == 0 ? 0.32f : 0.62f, side = i % 2 == 0 ? 1 : -1;
                    var q = Pt(u); var dq = Pt(Mathf.Min(1, u + 0.01f)) - Pt(Mathf.Max(0, u - 0.01f));
                    var fwd = dq.sqrMagnitude > 0.0001f ? dq.normalized : Vector2.down; var nrm = new Vector2(-fwd.y, fwd.x) * side;
                    float wd = Mathf.Lerp(width, wrist, u), len = Mathf.Lerp(k.twigLen.x, k.twigLen.y, i == 0 ? 1f : 0.4f);
                    var tdir = (fwd * 0.57f + nrm * 0.82f).normalized;   // 55 degrees off the arm
                    var b0 = q + nrm * wd * 0.3f; var b1 = b0 + tdir * (len + wd * 0.2f);
                    Seg(twigDark[i], b0, b1, k.twigWidth + 4, darkC);
                    Seg(twigBark[i], b0, b1, k.twigWidth, new Color(k.rootBark.r, k.rootBark.g, k.rootBark.b, al));
                    for (int j = 0; j < 2; j++)
                    {
                        var at = Vector2.Lerp(b0, b1, j == 0 ? 1f : 0.6f);
                        float la = Mathf.Atan2(tdir.y, tdir.x) * Mathf.Rad2Deg + (j == 0 ? 20f : -40f) * side;
                        var ld = new Vector2(Mathf.Cos(la * Mathf.Deg2Rad), Mathf.Sin(la * Mathf.Deg2Rad));
                        var lr = twigLeaves[i, j].rectTransform;
                        // the leaf sprite is long along its local y, so turn local y onto the leaf direction
                        lr.anchoredPosition = at + ld * k.twigLeaf.x * 0.45f; lr.sizeDelta = new Vector2(k.twigLeaf.y, k.twigLeaf.x);
                        lr.localRotation = Quaternion.Euler(0, 0, la - 90f);
                        var lc = j == 0 ? MossLit : Moss;
                        twigLeaves[i, j].color = new Color(lc.r, lc.g, lc.b, al);
                    }
                }
                for (int i = 0; i < tufts.Length; i++)
                {
                    float u = 0.18f + 0.2f * i; var q = Pt(u);
                    float wd = Mathf.Lerp(width, wrist, u);
                    var tr = tufts[i].rectTransform;
                    tr.anchoredPosition = q + perp * wd * (i % 2 == 0 ? 0.45f : -0.45f);
                    tr.sizeDelta = new Vector2(wd * 0.7f, wd * 0.45f);
                    tr.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(perp.y, perp.x) * Mathf.Rad2Deg + (i % 2 == 0 ? 0 : 180));
                    tufts[i].color = new Color(MossLit.r, MossLit.g, MossLit.b, al);
                }
                }
                var fr2 = fistIm.rectTransform;
                fr2.anchoredPosition = h; fr2.sizeDelta = Vector2.one * fist * sc; fr2.localRotation = Quaternion.Euler(0, 0, r);
                fistIm.color = new Color(1, 1, 1, al);
                if (cuff != null)
                {
                    float cut = fist * sc * k.fistWristWide, ang = Mathf.Atan2(wristDir.y, wristDir.x) * Mathf.Rad2Deg;
                    // a Dot is solid to about 0.78 of its rect; its local x runs along the wrist, away from the knuckles
                    var cr = cuff.rectTransform; cr.anchoredPosition = e + wristDir * cut * 0.12f; cr.localRotation = Quaternion.Euler(0, 0, ang);
                    cr.sizeDelta = new Vector2(cut * 0.75f, cut * 1.12f) / 0.78f;
                    cuff.color = new Color(k.cuffColour.r, k.cuffColour.g, k.cuffColour.b, k.cuffColour.a * al);
                    var cs = cuffShade.rectTransform; cs.anchoredPosition = e; cs.localRotation = Quaternion.Euler(0, 0, ang);
                    cs.sizeDelta = new Vector2(cut * 0.9f, cut * 1.5f);
                    cuffShade.color = new Color(0, 0, 0, k.cuffShade * al);
                }
                bool tr2 = trailOn(t);
                for (int i = 0; i < trail.Length; i++)
                {
                    float ti = t - (i + 1) * k.trailGap;
                    bool on = tr2 && ti >= t0;
                    trail[i].enabled = on;
                    trail[i].color = new Color(1, 1, 1, on ? 0.42f * al * (1 - (float)i / (trail.Length + 1)) : 0);
                    if (!on) continue;
                    var tt = trail[i].rectTransform;
                    tt.anchoredPosition = head(ti); tt.sizeDelta = Vector2.one * fist * scale(ti) * (1 - 0.06f * (i + 1)); tt.localRotation = Quaternion.Euler(0, 0, r);
                }
                // the rim sprite is painted on the same canvas as the fist, so it shares the fist's rect and rotation
                rim.rectTransform.anchoredPosition = h; rim.rectTransform.sizeDelta = Vector2.one * fist * sc; rim.rectTransform.localRotation = Quaternion.Euler(0, 0, r);
                rim.color = fistArt != null ? Color.clear : new Color(k.fistRim.r, k.fistRim.g, k.fistRim.b, k.fistRim.a * al);
            };
        }

        /// <summary>
        /// Ground cracks from an impact: <paramref name="n"/> jagged dark lines with a lilac seam, spread between the angles
        /// <paramref name="a0"/> and <paramref name="a1"/> (degrees), running out in 0.1 s, lingering, then fading. Every point
        /// is kept inside the card art (the crackArtY band, <paramref name="halfW"/> either side of the start), so no crack
        /// crosses a card name or health bar.
        /// </summary>
        void CrackStar(Vector2 at, int n, Vector2 lenRange, float width, float a0, float a1, float halfW)
        {
            var k = Tuning<ColossusTuning>.I;
            if (n <= 0) return;
            var g = S.Group(FxLayer.Impact, Vector2.zero, k.crackLife, null, 0, true);
            var sq = FxTex.Get(FxShape.Square);
            var pts = new Vector2[n, 4]; var dk = new Image[n, 3]; var sm = new Image[n, 3];
            float yLo = k.crackArtY.x + width, yHi = k.crackArtY.y - width, xLo = at.x - halfW + width, xHi = at.x + halfW - width;
            Vector2 Clip(Vector2 v) => new Vector2(Mathf.Clamp(v.x, xLo, xHi), Mathf.Clamp(v.y, yLo, yHi));
            at = Clip(at);
            for (int i = 0; i < n; i++)
            {
                float an = Mathf.Lerp(a0, a1, (i + 0.5f) / n) + Fx.Rand(-8, 8);
                var dir = new Vector2(Mathf.Cos(an * Mathf.Deg2Rad), Mathf.Sin(an * Mathf.Deg2Rad)); var pp = new Vector2(-dir.y, dir.x);
                float L = Fx.Rand(lenRange.x, lenRange.y);
                pts[i, 0] = at; pts[i, 1] = Clip(at + dir * L * 0.38f + pp * Fx.Rand(-16, 16));
                pts[i, 2] = Clip(at + dir * L * 0.7f + pp * Fx.Rand(-16, 16)); pts[i, 3] = Clip(at + dir * L);
            }
            Image Kid(Material mat)
            {
                var go = new GameObject("crack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var r = (RectTransform)go.transform; r.SetParent(g.rt, false); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                var im = go.GetComponent<Image>(); im.sprite = sq; im.material = mat; im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
                return im;
            }
            for (int i = 0; i < n; i++) for (int j = 0; j < 3; j++) dk[i, j] = Kid(FxMat.Alpha());
            // the seam is alpha blended in its own lilac (#C8A0FF), not additive, so it never blows out to white
            for (int i = 0; i < n; i++) for (int j = 0; j < 3; j++) sm[i, j] = Kid(FxMat.Alpha());
            var seam = k.crackSeam;
            g.tick = (it, p) =>
            {
                float grow = Ease.OutCubic(it.age / 0.1f) * 3f;
                float fade = 1 - Ease.InQuad((p - 0.6f) / 0.4f);
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        float f = Mathf.Clamp01(grow - j);
                        var a = pts[i, j]; var b = Vector2.Lerp(a, pts[i, j + 1], f);
                        float wj = width * (1 - 0.25f * j);
                        Seg(dk[i, j], a, b, wj, new Color(0.07f, 0.04f, 0.03f, f > 0 ? k.crackDarkAlpha * fade : 0));
                        Seg(sm[i, j], a, b, wj * 0.38f, new Color(seam.r, seam.g, seam.b, f > 0 ? seam.a * fade : 0));
                    }
            };
        }

        /// <summary>Bark and stone pieces that tumble as they fly (flip-tumble-rock, in the burst's own colour), or the painted colossus-debris without it; the drawn shards stay when both are missing. Call it last: it scales
        /// the sizes the recipe has by then.</summary>
        internal static FxBurst Wood(FxBurst b) => FxArt.Usable("flip-tumble-rock") ? b.Flip("flip-tumble-rock", 1f, Tuning<ColossusTuning>.I.debrisScale) : b.Art("colossus-debris", 1f, Tuning<ColossusTuning>.I.debrisScale);

        /// <summary>
        /// Rolling dust (flip-dust-puff, or the painted fx-dust without it, in the dust colour) thrown up where something heavy lands: one puff to each side and one up the
        /// middle, opening low and wide from <paramref name="at"/>. False when the painting is missing.
        /// </summary>
        bool DustPuff(Vector2 at, float width, float delay)
        {
            var k = Tuning<ColossusTuning>.I;
            if (FxArt.Usable("flip-dust-puff"))
            {
                // three puffs that roll up and come apart by themselves; the middle one is the biggest and a moment later
                var col = new Color(Dust.r, Dust.g, Dust.b, k.dustAlpha);
                for (int i = 0; i < 3; i++)
                {
                    float w = width * k.dustFlip.x * (i == 1 ? 1f : 0.8f) * Fx.Rand(0.92f, 1.08f);
                    Abilities.ElementFx.Dust(at + new Vector2((i - 1) * width * 0.12f, 0), w, col, k.dustFlip.y * (i == 1 ? 1 : 0.88f), i == 0 || (i == 1 && at.x > 540), i == 1 ? 0 : width * 0.34f, delay + (i == 1 ? 0.03f : 0));
                }
                return true;
            }
            if (!FxArt.Usable("fx-dust")) return false;
            float aspect = Mathf.Max(0.2f, FxArt.Aspect("fx-dust"));
            for (int i = 0; i < 3; i++)
            {
                float side = i - 1, w = width * (i == 1 ? 1f : 0.8f) * Fx.Rand(0.9f, 1.1f), flip = side < 0 ? -1 : 1;
                S.Sprite(FxLayer.Impact, FxArt.Pick("fx-dust", i + Random.Range(0, 4)), at, Vector2.zero, new Color(Dust.r, Dust.g, Dust.b, 0), FxMat.Alpha(), k.dustLife, (it, p) =>
                {
                    float e = Ease.OutCubic(p), s = w * Mathf.Lerp(0.45f, 1.15f, e);
                    it.rt.pivot = new Vector2(0.5f, 0.2f);
                    it.rt.localScale = new Vector3(flip, 1, 1);
                    it.rt.sizeDelta = new Vector2(s, s / aspect);
                    it.rt.anchoredPosition = at + new Vector2(side * width * 0.42f * e, 14 * e);
                    it.img.color = new Color(Dust.r, Dust.g, Dust.b, k.dustAlpha * Mathf.Clamp01(p / 0.06f) * (1 - Ease.InQuad(p)));
                }, delay + (i == 1 ? 0.03f : 0), true);
            }
            return true;
        }

        /// <summary>What lingers after a hit: rot embers rising slowly from the cracks and bark chips that tumble and settle.</summary>
        void Aftermath(Vector2 at, float w, int embers)
        {
            var up = Fx.Embers(Rot, new Color(1f, 0.85f, 1f)).Count(embers); up.radius = w * 0.4f; up.gravity = -110; up.speedMin = 30; up.speedMax = 110;
            up.lifeMin = 0.8f; up.lifeMax = 1.4f; up.sizeMin = 6; up.sizeMax = 14;
            Fx.Emit(FxLayer.Impact, at + new Vector2(0, -20), up);
            var chips = Fx.Shards(Bark, BarkDark).Count(Mathf.Max(4, embers / 2)); chips.angle = 90; chips.arc = 120; chips.speedMin = 150; chips.speedMax = 420; chips.gravity = 1500;
            chips.lifeMin = 0.7f; chips.lifeMax = 1.1f; chips.sizeMin = 10; chips.sizeMax = 22;
            Fx.Emit(FxLayer.Impact, at, Wood(chips));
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
        void Crater(Vector2 at, float w, float scale, bool dusty = false)
        {
            var p0 = at + new Vector2(0, 10);
            if (!dusty) S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), p0, Vector2.zero, Color.white, FxMat.Alpha(), 0.8f, (it, p) =>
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
            Fx.Glow(FxLayer.Impact, p0, Rot, w * 1.2f * scale, 0.45f, 1.4f);
            if (dusty) return;   // DustPuff has drawn it
            var d = Fx.Smoke(Dust).Count(Mathf.RoundToInt(8 * scale)); d.gravity = 70; d.speedMin = 90; d.speedMax = 280; d.drag = 0.2f; d.lifeMin = 0.9f; d.lifeMax = 1.4f;
            d.sizeMin = 60; d.sizeMax = 120; d.sizeGrow = 1.4f; d.angle = 90; d.arc = 200; d.radius = w * 0.3f;
            Fx.Emit(FxLayer.Impact, p0, d);
        }

        /// <summary>
        /// Sweep in four steps. Wind-up: the shoulder has gathered since the lock; in the rear the trunk twists back.
        /// Travel: a fist as tall as a hero's chest on a short forearm (<see cref="SweepFist"/>) punches in from the left edge and
        /// crosses the row at the hits' own pace, in front of the figures, in a tall gust of moss light. Impact: each hero in
        /// turn is pushed along as the knuckles reach it. Aftermath: small cracks at the feet, the fist leaves at the right edge.
        /// </summary>
        float Sweep(bool mega)
        {
            var k = Tuning<ColossusTuning>.I;
            float rear = 0.22f, land = 0.38f, stag = RowStep;
            // it leans back to the left with the big shoulder up, then throws the shoulder right just before the fist comes in
            Key(new BossPose { dy = 26, sy = 0.04f, dx = -k.sweepLean.x, rot = k.sweepLean.y }, rear * 0.8f, rear * 0.2f, 0.12f);
            Key(new BossPose { dy = -18, sy = -0.05f, dx = k.sweepLean.x * 1.5f, rot = -k.sweepLean.y * 1.4f }, 0.1f, 0.16f, 0.45f, rear);
            armTarget = 100;
            rearUntil = time + rear;
            S.After(rear, () => { armTarget = -70; S.After(0.35f, () => armTarget = 0, true); Release(HeroesFx.Card(0), mega); }, true);
            // the arc's front reaches card k exactly when the hit on card k lands (land + stag * k)
            float End = land + stag * 4 + 0.04f;
            float Front(float t) => RowX(t, land, stag);
            float y = k.clubY;   // the arc, wake and splinters ride the club over the heroes (560 was the old card row, board row 4 now)

            // WARNING: a faint lit crack along the row, and a shadow band sweeping just ahead of the arc
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), new Vector2(540, k.teleCrackYEnd), new Vector2(1100, 36), Rot, FxMat.Add(k.teleIntensity), land, (it, p) => it.img.color = Fx.Hdr(Rot, 0.6f * Ease.InQuad(p)), 0, true);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), new Vector2(-300, HeroesFx.Card(0).y), new Vector2(300, 600), Color.black, FxMat.Alpha(), End - rear, (it, p) =>
            {
                float t = rear + it.age;
                it.rt.anchoredPosition = new Vector2(Front(t) + 230, HeroesFx.Card(0).y);
                it.img.color = new Color(0, 0, 0, 0.6f * Mathf.Clamp01(it.age / 0.08f) * (1 - Ease.InQuad((t - land - stag * 3) / (stag * 2))));
            }, rear, true);

            // SHOT: a gust of moss light riding the front, in the sweepArc colour. The two slash arcs and the 700 x 50 streak
            // it used to be lay edge to edge over the chests and read as one flat green bar (scrb_09_sweep_3,
            // p9_b1_sweep_travel). Now it is three soft things:
            //  - behind the hero figures (HeroesFx.BehindFigures), a wake of soft puffs of different sizes and heights, strongest
            //    at the front and thinning to nothing behind it, each flickering on its own: a gradient with a ragged edge;
            //  - in front of the figures, only a few thin wisps of different lengths and a small glow at the front, all capped
            //    at HeroesFx.FigureCoverMax, so the heroes keep their own colours;
            //  - leaves and splinters shaken loose along the way.
            float life = End - rear; var arc = k.sweepArc; float big = mega ? 1.2f : 1f;
            float ArcFade(float age) => Mathf.Clamp01(age / 0.06f) * (1 - Ease.InQuad(Mathf.Clamp01((age - (life - 0.1f)) / 0.1f)));
            // The painted trail takes the place of the puffs, wisps and front glow: it rides behind the figures at its own shape,
            // its bright head on the front
            var trail = FxArt.Pick("colossus-sweep-trail");
            if (trail != null)
            {
                float tw = k.trailWidth * (mega ? 1.2f : 1f), th = tw / Mathf.Max(0.2f, FxArt.Aspect("colossus-sweep-trail"));
                float gy = Mathf.Max(y - th * 0.1f, HeroesFx.CardFeet(0).y + th * 0.45f);   // its lower edge stays on the ledge, off the health bars
                FxItem Gust(float strength) => S.Sprite(FxLayer.Travel, trail, new Vector2(-400, y), new Vector2(tw, th), new Color(1, 1, 1, 0), FxMat.Add(k.trailBright), life + 0.12f, (it, p) =>
                {
                    // past the last hero it stops and thins out, so the eye keeps the way the blow went
                    float t = rear + Mathf.Min(it.age, life), open = Mathf.Clamp01(it.age / 0.1f);
                    it.rt.anchoredPosition = new Vector2(Front(t) + 40 - tw * 0.45f, gy);
                    it.rt.localScale = new Vector3(1, Mathf.Lerp(0.6f, 1, open) * (1 - 0.4f * Mathf.Clamp01((it.age - life) / 0.12f)), 1);
                    it.img.color = new Color(1, 1, 1, strength * open * (1 - Mathf.Clamp01((it.age - life + 0.04f) / 0.16f)));
                }, rear, true);
                // full strength behind the figures, and a fainter copy over them, so the blow reads as one front across the row
                Behind(Gust(1)); Gust(k.trailFront);
            }
            int puffs = trail != null ? 0 : Mathf.Max(0, k.sweepPuffs); float puffGap = Mathf.Max(10f, k.sweepPuffGap), wakeLen = puffs * puffGap + 60;
            for (int i = 0; i < puffs; i++)
            {
                float back = 30 + i * puffGap + Fx.Rand(-22, 22), dy = Fx.Rand(-k.sweepPuffSpread, k.sweepPuffSpread), ph = Fx.Rand(0, 10);
                float thin = 1 - 0.55f * i / Mathf.Max(1, puffs - 1);
                var size = new Vector2(Fx.Rand(210, 320), Fx.Rand(110, 170) * thin);
                float near = Mathf.Clamp01(1 - back / wakeLen);
                var col = Color.Lerp(arc, MossLit, 0.35f * near);
                Behind(S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(-400, y), size, Fx.Hdr(col, 0), FxMat.Add(1f), life, (it, p) =>
                {
                    float t = rear + it.age;
                    float fl = 0.7f + 0.3f * Mathf.PerlinNoise(it.age * 7 + ph, 0.3f);
                    it.rt.anchoredPosition = new Vector2(Front(t) - back, y + dy + 12 * Mathf.Sin(it.age * 9 + ph));
                    it.rt.localScale = new Vector3(1, 0.85f + 0.3f * fl, 1);
                    it.img.color = Fx.Hdr(col, k.sweepPuffAlpha * near * near * fl * ArcFade(it.age));
                }, rear, true));
            }
            float capA = Mathf.Min(arc.a, HeroesFx.FigureCoverMax);
            // The wisps were Streak wedges with their blunt ends at the front: five of them piled up just behind the fist,
            // where their hard top and bottom edges and blunt ends read as one faint grey box on the struck hero
            // (scrb_09_sweep_3, p9_b1_sweep_travel). Now they are a few stretched soft glows, which fade to nothing on
            // every side, dimmer, and they trail well behind the fist so nothing stacks up at the wrist.
            int wisps = trail != null ? 0 : Mathf.Max(0, k.sweepStreaks);
            for (int i = 0; i < wisps; i++)
            {
                float back = Fx.Rand(k.sweepStreakBack.x, k.sweepStreakBack.y), dy = k.sweepPuffSpread * (wisps > 1 ? Mathf.Lerp(-0.8f, 0.8f, (float)i / (wisps - 1)) : 0) + Fx.Rand(-10, 10), ph = Fx.Rand(0, 10);
                var size = new Vector2(Fx.Rand(240, 420), Fx.Rand(20, 34));   // a Glow is bright only near its middle, so this reads about a third as big
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(-400, y), size, Fx.Hdr(arc, 0), FxMat.Add(1f), life, (it, p) =>
                {
                    float t = rear + it.age;
                    it.rt.anchoredPosition = new Vector2(Front(t) - back - size.x * 0.5f, y + dy + 8 * Mathf.Sin(it.age * 12 + ph));
                    it.img.color = Fx.Hdr(arc, capA * k.sweepStreakAlpha * (0.6f + 0.4f * Mathf.PerlinNoise(it.age * 9 + ph, 0.7f)) * ArcFade(it.age));
                }, rear, true);
            }
            if (trail == null) S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(-400, y), new Vector2(200, 200), Fx.Hdr(arc, 0), FxMat.Add(1f), life, (it, p) =>
            {
                float t = rear + it.age;
                it.rt.anchoredPosition = new Vector2(Front(t) + 140, y - 10);
                it.img.color = Fx.Hdr(arc, capA * ArcFade(it.age));
            }, rear, true);
            if (!Posed) SweepFist(rear, End + 0.24f, land, stag, k.clubSweep * big, k.sweepArmLength * big, k);
            for (int i = 0; i < 9; i++)
            {
                float t = rear + i * ((End - rear) / 9f);
                S.After(t, () =>
                {
                    var sp = Fx.Shards(Bark, Moss).Count(2); sp.angle = 200; sp.arc = 80; sp.speedMin = 120; sp.speedMax = 420; sp.gravity = 1300; sp.sizeMin = 10; sp.sizeMax = 22;
                    Fx.Emit(FxLayer.Travel, new Vector2(Front(t) - 160, y - 20), Wood(sp));
                    // motes: a few small leaves torn off along the wake, drifting back and down
                    var lf = Fx.Embers(MossLit, Moss); lf.shape = FxShape.Leaf; lf.count = 3; lf.radius = 70; lf.angle = 190; lf.arc = 70; lf.gravity = 220; lf.speedMin = 60; lf.speedMax = 240;
                    lf.sizeMin = 10; lf.sizeMax = 20; lf.lifeMin = 0.4f; lf.lifeMax = 0.8f; lf.spin = 300; lf.additive = false; lf.intensity = 1f; lf.shrink = false;
                    Fx.Emit(FxLayer.Travel, new Vector2(Front(t) - 90, y + Fx.Rand(-50, 50)), lf);
                }, true);
            }

            // IMPACT: each card in turn, each left with a few short cracks
            bool led = false;
            for (int s = 0; s < 5; s++)
            {
                int c = s; float t = land + stag * s;
                // a hero already down takes no hit. The shown bar is still the one from before this attack (the rules have
                // taken the damage already), so a hero this sweep fells still gets its impact
                if (fx != null && fx.shown.hp[c] <= 0) continue;
                bool lead = !led; led = true;   // the hit stop and shake go with the first card that is hit
                S.After(t, () =>
                {
                    var at = HeroesFx.Card(c); RowPush(c);
                    HeroGlow(at, MossLit, 260, 0.18f, 1.4f);
                    // no ring on the chest: the thin flat ellipse read as a code shape over the figure (p9_b1_sweep_travel)
                    var sp = Fx.Shards(Bark, Moss).Count(8); sp.angle = 0; sp.arc = 120; Fx.Emit(FxLayer.Impact, at, Wood(sp));
                    // the dust and the dent lie on the ledge at the feet, not on the chest
                    var foot = HeroesFx.CardFeet(c) + new Vector2(0, 6);
                    Crater(foot, 150, 0.5f, DustPuff(foot, k.dustWidth * 0.7f, 0));
                    CrackStar(new Vector2(at.x, (k.crackArtY.x + k.crackArtY.y) * 0.5f), k.cracksSweep, k.crackLenSweep * (mega ? 1.4f : 1f), k.crackWidth * 0.7f, 0, 360, k.crackArtHalfW);
                    if (lead) { S.HitStop(1); S.Shake(3, Vector2.right); }
                }, true);
            }
            // AFTERMATH: leaves shaken loose drift down over the row
            S.After(End, () =>
            {
                var lf = Fx.Embers(MossLit, Moss); lf.shape = FxShape.Leaf; lf.count = mega ? 18 : 10; lf.gravity = 140; lf.speedMin = 20; lf.speedMax = 90; lf.sizeMin = 16; lf.sizeMax = 26;
                lf.lifeMin = 0.9f; lf.lifeMax = 1.4f; lf.spin = 260; lf.additive = false; lf.intensity = 1f; lf.radius = 480; lf.noise = 25; lf.shrink = false;
                Fx.Emit(FxLayer.Impact, new Vector2(540, HeroesFx.Card(0).y), lf);
            }, true);
            return land;
        }

        /// <summary>
        /// The sweep's body, in front of the figures from <paramref name="t0"/> to <paramref name="t1"/>: the painted fist at
        /// <paramref name="size"/> px, knuckles first, its knuckles on hero s at land + step * s, and behind its wrist the end of the
        /// painted arm at its own proportions: <paramref name="armLen"/> px of it, as thick as the wrist, its far end faded out.
        /// </summary>
        void SweepFist(float t0, float t1, float land, float step, float size, float armLen, ColossusTuning k)
        {
            var fist = FxArt.Get("colossus-fist"); var arm = fist != null ? FxArt.Get("colossus-arm") : null;
            var g = S.Group(FxLayer.Travel, Vector2.zero, t1 - t0, null, t0, true);
            Image Kid(string n, Sprite sp)
            {
                var go = new GameObject(n, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var r = (RectTransform)go.transform; r.SetParent(g.rt, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
                var im = go.GetComponent<Image>(); im.sprite = sp; im.material = FxMat.Alpha(); im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
                return im;
            }
            float tuck = size * 0.3f, len = armLen + tuck, wide = size * k.sweepArmWide;   // the arm's near end fades out over the back of the hand
            var fistIm = Kid("fist", fist != null ? fist : fistSp);
            Image armIm = null;   // over the fist, so its soft end hides the straight cut of the painted wrist
            if (arm != null)
            {
                armIm = Kid("arm", arm);
                var f = armIm.gameObject.AddComponent<RimeWarden.Feather>();
                f.edge = new Vector2(0, tuck); f.tall = Mathf.Clamp01(len * FxArt.Aspect("colossus-arm") / wide);
            }
            g.tick = (it, p) =>
            {
                float t = t0 + it.age, al = 1 - Mathf.Clamp01((t - (t1 - 0.1f)) / 0.1f), q = Mathf.Clamp01((t - land) / (4 * step));
                float rot = 90 + Mathf.Lerp(-7, 7, q);   // 90 turns the knuckles to the right; the blow comes in falling and leaves rising
                var back = new Vector2(-Mathf.Sin(rot * Mathf.Deg2Rad), Mathf.Cos(rot * Mathf.Deg2Rad));   // from the knuckles to the wrist
                var at = new Vector2(RowX(t, land, step) - size * 0.47f, k.clubY - 22 * Mathf.Sin(q * Mathf.PI)); var turn = Quaternion.Euler(0, 0, rot);
                var wrist = at + back * (size * k.fistWristAt);
                var fr = fistIm.rectTransform; fr.anchoredPosition = at; fr.sizeDelta = Vector2.one * size; fr.localRotation = turn; fistIm.color = new Color(1, 1, 1, al);
                if (armIm == null) return;
                var ar = armIm.rectTransform; ar.anchoredPosition = wrist + back * (len * 0.5f - tuck); ar.sizeDelta = new Vector2(wide, len); ar.localRotation = turn; armIm.color = new Color(1, 1, 1, al);
            };
        }
    }
}
