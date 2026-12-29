using System.Collections.Generic;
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
        static Sprite cloakSp, helmSp, bladeSp, icicleSp, lanceSp;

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
        // part 9 wind-up: a gather glow and a flake star on the attack's landmark (crown, hands, blade or feet), lit while
        // the marker is locked and while an attack winds up; a frost veil over the whole figure during the wind-up
        enum Mark { Crown, Hands, Blade, Feet }
        Image gatherGlow, gatherCore, gatherStar;
        // part 9 lock: a cyan glow on the sword hilt (the clasped hands) and motes drifting up from it while the marker is locked
        Image hiltGlow, hiltCore;
        Image[] hiltMotes = new Image[0];
        Mark gatherAt = Mark.Crown;
        float lockK, lockWant, gatherK, rimK, rimPeakNow;
        // cells whose ice the HUD is still holding back; when one shows, crystals grow on it
        readonly bool[] icePending = new bool[25];

        /// <summary>Use the painted art from <see cref="HeroArtLibrary"/> when it is there. False forces the code-painted body
        /// (tests flip it for a fallback capture). Each slot is checked on its own, so a missing bg or cutin just drops that part.</summary>
        public static bool UseArt = true;

        // ------------------------------------------------------------------ painted art
        // The figure and break images are 1024x1536 cut-outs drawn at ArtW x ArtH body px, feet on the floor. Landmarks are
        // normalized image points (u from the left, v from the bottom) read off the art: the visor eyes, the crown tip, the
        // clasped hands and the sword blade that hangs point down in front. The break pose kneels, so it has its own feet
        // row and landmarks.
        HeroArtLibrary.Entry art; bool painted, showBroken; float brokenUntil = -1;
        RectTransform holder; Image figure, brokenImg, artFlash, handGlow; RawImage bgImg;
        /// <summary>The daze stars circle the crown.</summary>
        protected override Vector2 HeadLocal => crownAt;
        Vector2 eyeAt = HelmAt, crownAt = new Vector2(0, 240), handsAt, bladeAt;
        readonly Vector2[] crownTips = new Vector2[5];
        Vector2 eyeBaseL, eyeBaseR;

        protected override void Build()
        {
            var k = Tuning<RimeWardenTuning>.I;
            if (cloakSp == null) Paint();
            art = UseArt ? HeroArtLibrary.BossArt(BossName) : null;
            painted = art != null && art.figure != null;
            if (painted)
            {
                SetLandmarks(false, k);
                if (art.bg != null) BuildBg(k);
            }
            Part("Aura", FxTex.Get(FxShape.Glow), new Vector2(0, 10), new Vector2(780, 660), null, FxMat.Add(1.3f), null, Fx.Hdr(IceDeep, 0.6f));
            Part("Shadow", FxTex.Get(FxShape.Glow), new Vector2(0, -272), new Vector2(520, 90), null, FxMat.Alpha(), null, new Color(0, 0, 0, 0.7f));
            // ice spikes around the feet: hidden until the Whiteout charge grows them
            for (int i = 0; i < ground.Length; i++)
            {
                float gh = 150 + 30 * (2 - Mathf.Abs(i - 2.5f)); var gs = FxArt.Pick("rime-spike", i);
                if (gs != null) gh *= 1.25f;   // the painting has a little empty space over and under the ice
                ground[i] = Part("GroundSpike", gs != null ? gs : icicleSp, new Vector2(GroundX[i], -282), new Vector2(gs != null ? gh * FxArt.Aspect("rime-spike") : 48, gh), new Vector2(0.5f, 0f));
                ground[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -GroundX[i] * 0.09f);
                ground[i].rectTransform.localScale = new Vector3(1, 0, 1);
            }
            coldAura = Part("ColdAura", FxTex.Get(FxShape.Glow), new Vector2(0, 60), new Vector2(620, 620), null, FxMat.Add(k.gatherIntensity), null, Fx.Hdr(k.gatherColor, 0));
            if (painted)
            {
                // the painted parts lean about the feet with the (hidden) blade spring, so they live under one holder, made
                // after the aura, shadow and ground spikes so it draws over them
                var hg = new GameObject("Painted", typeof(RectTransform));
                holder = (RectTransform)hg.transform; holder.SetParent(body, false);
                holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0f); holder.pivot = new Vector2(0.5f, 0f);
                holder.sizeDelta = Vector2.zero; holder.anchoredPosition = Vector2.zero;
                figure = Part("Figure", art.figure, Vector2.zero, new Vector2(k.artW, k.artH), new Vector2(0.5f, k.figFeetV), null, holder);
                DazeVeil(figure);   // greys the figure while dazed (BossView)
                if (art.broken != null && BreakArt)   // the daze replaced the kneeling crack pose (fight screen B); the file stays
                {
                    brokenImg = Part("Broken", art.broken, Vector2.zero, new Vector2(k.artW, k.artH), new Vector2(0.5f, k.brkFeetV), null, holder);
                    brokenImg.enabled = false;
                }
                artFlash = Part("FigureFlash", art.figure, Vector2.zero, new Vector2(k.artW, k.artH), new Vector2(0.5f, k.figFeetV), FxMat.Silhouette(2f), holder, new Color(1, 1, 1, 0));
            }
            var cloak = Part("Cloak", cloakSp, new Vector2(0, -40), new Vector2(360, 480));
            cloakFlash = Part("CloakFlash", cloakSp, new Vector2(0, -40), new Vector2(360, 480), null, FxMat.Silhouette(2f), null, new Color(1, 1, 1, 0));
            seam = painted
                ? PartP("Seam", FxTex.Get(FxShape.Glow), bladeAt, k.seamSize, FxMat.Add(2.6f), Fx.Hdr(Glacier, 0.8f))
                : Part("Seam", FxTex.Get(FxShape.Glow), SeamAt, new Vector2(70, 360), null, FxMat.Add(2.6f), null, Fx.Hdr(Glacier, 0.8f));
            if (painted) handGlow = PartP("HandGlow", FxTex.Get(FxShape.Glow), handsAt, k.handGlowSize, FxMat.Add(k.gatherIntensity), Fx.Hdr(k.gatherColor, 0));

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
                eyeBaseL = eyeAt + new Vector2(-k.eyeSpread, 0) + new Vector2(0, Size / 2); eyeBaseR = eyeAt + new Vector2(k.eyeSpread, 0) + new Vector2(0, Size / 2);
                eyeL = Part("EyeL", FxTex.Get(FxShape.Glow), eyeBaseL, k.eyeSize, null, FxMat.Add(3.2f), holder, Fx.Hdr(Frost, 1));
                eyeR = Part("EyeR", FxTex.Get(FxShape.Glow), eyeBaseR, k.eyeSize, null, FxMat.Add(3.2f), holder, Fx.Hdr(Frost, 1));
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
            // the wind-up lights, last so they draw over the figure; TickParts moves them to the attack's landmark
            gatherGlow = PartP("GatherGlow", FxTex.Get(FxShape.Glow), MarkPos(Mark.Crown), Vector2.one * k.gatherGlow, FxMat.Add(k.gatherIntensity), Fx.Hdr(k.gatherColor, 0));
            gatherCore = PartP("GatherCore", FxTex.Get(FxShape.Glow), MarkPos(Mark.Crown), Vector2.one * k.gatherGlow * k.gatherCore, FxMat.Add(k.gatherIntensity), Fx.Hdr(Color.white, 0));
            gatherStar = PartP("GatherStar", FxTex.Get(FxShape.Flake), MarkPos(Mark.Crown), Vector2.one * k.gatherStar, FxMat.Add(3.4f), Fx.Hdr(Color.white, 0));
            // the lock glow on the hilt: a painted cyan disk (so it reads as cyan on the pale figure, not as white light), a small
            // white core of light in its middle, and motes. The Glow image fades as (1 - r)^3, so it is drawn 2.1 times the size
            // that should show
            var hilt = MarkPos(Mark.Hands);
            hiltGlow = PartP("HiltGlow", FxTex.Get(FxShape.Glow), hilt, Vector2.one * k.hiltGlow * 2.1f, FxMat.Alpha(), Fx.Hdr(k.gatherColor, 0));
            hiltCore = PartP("HiltCore", FxTex.Get(FxShape.Glow), hilt, Vector2.one * k.hiltGlow * 2.1f * k.gatherCore, FxMat.Add(k.gatherIntensity), Fx.Hdr(Color.white, 0));
            hiltMotes = new Image[Mathf.Max(0, k.hiltMotes)];
            for (int i = 0; i < hiltMotes.Length; i++)
                hiltMotes[i] = PartP("HiltMote", FxTex.Get(FxShape.Glow), hilt, Vector2.one * k.hiltMoteSize, FxMat.Add(2f), Fx.Hdr(Color.white, 0));

            // breath fogs from the visor; a few flakes always drift around it
            var br = Fx.Smoke(new Color(0.75f, 0.88f, 1f, 0.22f)); br.rate = 1.6f; br.speedMin = 10; br.speedMax = 40; br.gravity = -50; br.sizeMin = 28; br.sizeMax = 50;
            br.sizeGrow = 2.6f; br.lifeMin = 1.2f; br.lifeMax = 1.8f; br.radius = 10;
            breathPs = Fx.Attach(body, new Vector2(0, Size / 2 + (painted ? eyeAt.y - 40 : HelmAt.y - 10)), br, 3);
            var fl = new FxBurst { shape = FxShape.Flake, rate = 3f, lifeMin = 2.5f, lifeMax = 3.5f, speedMin = 10, speedMax = 40, sizeMin = 10, sizeMax = 20, gravity = 40, spin = 120, noise = 30, radius = 260, intensity = 1.6f }.Cols(Frost, Glacier);
            flakePs = Fx.Attach(body, new Vector2(0, Size / 2 + 60), fl, 2);
            UsePoses(holder, new Vector2(0, -Size / 2), k.artH / 1536f, figure, artFlash);
        }

        /// <summary>Body px (from the body centre) of a normalized point on a painted pose whose feet row is <paramref name="feetV"/>.</summary>
        Vector2 ArtAt(Vector2 uv, float feetV, RimeWardenTuning k) => new Vector2((uv.x - 0.5f) * k.artW, -Size / 2 + (uv.y - feetV) * k.artH);

        /// <summary>A part at body px <paramref name="pos"/>: under the painted holder (so it leans with the figure) when the art is
        /// on, else straight under the body. Both place it the same way, from the body's bottom centre.</summary>
        Image PartP(string name, Sprite sp, Vector2 pos, Vector2 size, Material mat, Color col)
            => painted ? Part(name, sp, pos + new Vector2(0, Size / 2), size, null, mat, holder, col) : Part(name, sp, pos, size, null, mat, null, col);

        /// <summary>Body px of a wind-up landmark: the tallest crown spike (the lances), the clasped hands (frost),
        /// the blade (slash) or the feet (sleet). The code body uses its own helm, blade arm and hem.</summary>
        Vector2 MarkPos(Mark m)
        {
            switch (m)
            {
                case Mark.Hands: return painted ? TipOr(handsAt) : Shoulder + new Vector2(0, -40);
                case Mark.Blade: return painted ? TipOr(bladeAt) : Shoulder + new Vector2(0, -200);
                case Mark.Feet: return new Vector2(0, -Size / 2 + 30);
                default: return painted ? crownTips[2] + Moved : HelmAt + new Vector2(0, 164);
            }
        }

        /// <summary>Shape of the gather glow per landmark: round on the crown and hands, long down the blade, flat at the feet.</summary>
        static Vector2 MarkShape(Mark m) => m == Mark.Blade ? new Vector2(0.8f, 2.4f) : m == Mark.Feet ? new Vector2(3.2f, 0.7f) : m == Mark.Hands ? new Vector2(1.2f, 1.2f) : Vector2.one;

        static Mark MarkFor(string kind) => kind == "frost" ? Mark.Hands : kind == "slash" ? Mark.Blade : kind == "sweep" ? Mark.Feet : Mark.Crown;

        /// <summary>Starts an attack wind-up: the gather glow climbs on <paramref name="m"/> and the frost veil on the figure rises
        /// to <paramref name="peak"/> over <paramref name="wind"/> seconds, then both let go (TickParts fades them).</summary>
        void WindUp(Mark m, float wind, float peak)
        {
            gatherAt = m; rimPeakNow = peak; lockWant = 0;
            S.Group(FxLayer.Screen, Vector2.zero, wind, (it, p) => { gatherK = Mathf.Max(gatherK, 0.35f + 0.65f * Ease.InQuad(p)); rimK = Mathf.Max(rimK, Ease.InQuad(p)); }, 0, true);
        }

        /// <summary>Reads the landmark set of the standing or the kneeling pose into the working positions.</summary>
        void SetLandmarks(bool broken, RimeWardenTuning k)
        {
            float f = broken ? k.brkFeetV : k.figFeetV;
            eyeAt = ArtAt(broken ? k.brkEye : k.figEye, f, k);
            crownAt = ArtAt(broken ? k.brkCrown : k.figCrown, f, k);
            handsAt = ArtAt(broken ? k.brkHands : k.figHands, f, k);
            bladeAt = ArtAt(broken ? k.brkBlade : k.figBlade, f, k);
            for (int i = 0; i < 5; i++)
            {
                // the kneeling crown is bent and lower: spread the five tips around its lifted spike
                crownTips[i] = broken ? crownAt + new Vector2((i - 2) * k.brkTipGap, -k.brkTipDrop - k.brkTipSag * Mathf.Abs(i - 2)) : ArtAt(k.figCrownTips[i], f, k);
            }
        }

        /// <summary>The -bg painting behind the boss, cropped to the boss panel (1000x700 play px centred 65 px above the boss
        /// centre) by uvRect, with the frozen lake at the boss's feet, and tinted darker.</summary>
        void BuildBg(RimeWardenTuning k)
        {
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(root, false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = k.bgSize; rt.anchoredPosition = new Vector2(0, k.bgRise);
            bgImg = go.GetComponent<RawImage>(); bgImg.raycastTarget = false;
            var tex = art.bg.texture; var tr = art.bg.textureRect;
            bgImg.texture = tex;
            // 1000 px wide shows the whole width; 700 px tall is 717 of 1536 rows. Rows 330..1047 from the top: the cliffs and
            // aurora up top (the horizon sits near row 400), the ice floor at the bottom where the feet stand.
            float h = k.bgSize.y / (k.bgSize.x * tr.height / tr.width);
            float y0 = 1f - k.bgBottomRow / k.bgRows;
            bgImg.uvRect = new Rect(tr.x / tex.width, tr.y / tex.height + y0 * tr.height / tex.height, tr.width / tex.width, h * tr.height / tex.height);
            bgImg.color = k.bgTint;
            AddBackdropShade(rt);
        }

        /// <summary>Shows the break pose (or the standing figure) at once, moving the landmarks. Instant, so an impact frame taken
        /// on the same frame silhouettes the right pose.</summary>
        void SetBroken(bool on)
        {
            if (!painted || brokenImg == null || showBroken == on) return;
            var k = Tuning<RimeWardenTuning>.I;
            showBroken = on;
            figure.enabled = !on; brokenImg.enabled = on;
            artFlash.sprite = on ? art.broken : art.figure;
            artFlash.rectTransform.pivot = new Vector2(0.5f, on ? k.brkFeetV : k.figFeetV);
            Targets = new[] { (on ? brokenImg : figure).rectTransform };
            SetLandmarks(on, k);
            eyeBaseL = eyeAt + new Vector2(-k.eyeSpread, 0) + new Vector2(0, Size / 2); eyeBaseR = eyeAt + new Vector2(k.eyeSpread, 0) + new Vector2(0, Size / 2);
            var off = new Vector2(0, Size / 2);
            seam.rectTransform.anchoredPosition = bladeAt + off;
            seam.rectTransform.sizeDelta = on ? k.seamSizeBroken : k.seamSize;
            handGlow.rectTransform.anchoredPosition = handsAt + off;
            flash = Mathf.Max(flash, 0.7f);   // a white pop hides the swap
        }

        /// <summary>The -cutin painting as a 0.6 s letterbox band over the boss panel when a mega starts charging: it snaps open,
        /// pans a little, and closes, cropped (not squashed) by uvRect around the eyes. The mega name stamp draws over it.</summary>
        void PlayCutin()
        {
            var k = Tuning<RimeWardenTuning>.I;
            float life = k.cutinLife, full = k.cutinHeight, w = k.cutinWidth;
            var sp = art.cutin; var tex = sp.texture; var tr = sp.textureRect;
            float imgH = w * tr.height / tr.width;                 // 720 px tall at full width
            float eyeV = k.cutinEyeV;                              // the bright eyes, from the bottom
            var grp = S.Group(FxLayer.CineFront, new Vector2(540, Centre.y + k.cutinRise), life, null, 0, true);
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
                float open = t < k.cutinOpen ? Ease.OutCubic(t / k.cutinOpen) : t > life - k.cutinClose ? 1 - Ease.InQuad((t - (life - k.cutinClose)) / k.cutinClose) : 1;
                float h = full * open;
                rt.sizeDelta = new Vector2(w, h);
                float uw = k.cutinCropW, uh = h / imgH * uw, ux = k.cutinPanStart - k.cutinPan * p;   // slow pan to the left
                float uy = Mathf.Clamp(eyeV - uh / 2, 0, 1 - uh);
                ri.uvRect = new Rect((tr.x + ux * tr.width) / tex.width, (tr.y + uy * tr.height) / tex.height, uw * tr.width / tex.width, uh * tr.height / tex.height);
                var edgeCol = Fx.Hdr(Color.Lerp(Frost, Color.white, 0.3f), open > 0.02f ? 0.9f : 0);
                top.rectTransform.sizeDelta = bot.rectTransform.sizeDelta = new Vector2(w, k.cutinEdge);
                top.rectTransform.anchoredPosition = new Vector2(0, h / 2 + 3); bot.rectTransform.anchoredPosition = new Vector2(0, -h / 2 - 3);
                top.color = bot.color = edgeCol;
                prt.sizeDelta = new Vector2(w, h);
                pim.color = Fx.Hdr(new Color(0.9f, 0.97f, 1f), k.cutinPopGlow * (1 - Mathf.Clamp01(t / k.cutinPopFade)));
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

            // the thrown lance: a fat ice lance that keeps nearly its full width for the first 70 percent of its length (from the
            // flat base at y -0.98 to the shoulder at y 0.40) and tapers to a point over the last 30 percent. Three facets (a
            // shaded left face, a bright middle face, a lit right face) run up to the tip; each face is shaded across its width and
            // streaked along its length, so it reads as cut ice and not as three flat stripes
            var lp = new BossPaint(96, 512);
            const float LanceShoulder = 0.40f;
            lp.Fill(p => BossPaint.Poly(p, new[] { new Vector2(-0.18f, -0.98f), new Vector2(0.18f, -0.98f), new Vector2(0.17f, LanceShoulder), new Vector2(0.012f, 0.99f), new Vector2(-0.012f, 0.99f), new Vector2(-0.17f, LanceShoulder) }),
                (p, d, n) =>
                {
                    float t = (p.y + 1) * 0.5f;
                    float hw = p.y < LanceShoulder ? Mathf.Lerp(0.18f, 0.17f, (p.y + 0.98f) / (LanceShoulder + 0.98f)) : Mathf.Lerp(0.17f, 0.012f, (p.y - LanceShoulder) / (0.99f - LanceShoulder));
                    float u = Mathf.Clamp(p.x / Mathf.Max(0.01f, hw), -1, 1);
                    float grain = BossPaint.Fbm(new Vector2(p.x * 24, p.y * 2.5f), 3, 97);
                    Color c;
                    if (u < -0.3f) c = Color.Lerp(IceDeep, Glacier, 0.35f + 0.35f * t + 0.3f * Mathf.InverseLerp(-1, -0.3f, u));      // shaded face, lighter toward the seam
                    else if (u < 0.3f) c = Color.Lerp(Frost, Color.white, 0.2f + 0.35f * t + 0.3f * (1 - Mathf.Abs(u) / 0.3f));   // bright face, brightest down its ridge
                    else c = Color.Lerp(Glacier, Frost, 0.4f + 0.35f * t + 0.25f * Mathf.InverseLerp(1, 0.3f, u));               // lit face
                    c = Color.Lerp(c, Color.Lerp(IceDeep, Color.white, grain), 0.15f);                                           // ice streaks along the length
                    if (Mathf.Abs(Mathf.Abs(u) - 0.3f) < 0.05f) c = Color.Lerp(c, Color.white, 0.55f);   // the facet seams
                    if (d > -0.012f) c = Color.Lerp(c, Color.white, 0.5f);                               // honed edge
                    c.a = 1; return c;
                }, 0.008f);
            lanceSp = lp.ToSprite("rime_lance", new Vector2(0.5f, 0.5f));
        }

        // ------------------------------------------------------------------ motion

        Vector2 PartToPlay(RectTransform rt, Vector2 local) => S.Layer(FxLayer.Impact).InverseTransformPoint(rt.TransformPoint(local));
        /// <summary>How far the head of the pose that shows is from the standing figure's, body px.</summary>
        Vector2 Moved => PoseMoved ? EyeLocal - eyeAt : Vector2.zero;
        Vector2 breathWas;

        Vector2 CrownTip(int i) => painted ? BodyToPlay(crownTips[i] + Moved) : PartToPlay(crown[i].rectTransform, new Vector2(0, CrownH[i]));

        protected override BossPose Idle(float t)
        {
            var p = base.Idle(t);
            p.rot += lean; p.dx -= lean * 3f;
            return p;
        }

        protected override void TickParts(float dt)
        {
            var tn = Tuning<RimeWardenTuning>.I;
            float idle = 2f * Mathf.Sin(time * 1.1f);
            bladeVel += ((bladeTarget + idle) - bladeRot) * 120f * dt - bladeVel * 16f * dt;
            bladeRot += bladeVel * dt;
            bladeRt.localRotation = Quaternion.Euler(0, 0, bladeRot);

            look = Vector2.Lerp(look, lookWant, 1 - Mathf.Exp(-dt * 8));
            lean = Mathf.Lerp(lean, leanWant, 1 - Mathf.Exp(-dt * 5));
            helmRt.anchoredPosition = HelmAt + new Vector2(0, Size / 2) + look;
            helmRt.localRotation = Quaternion.Euler(0, 0, -look.x * 0.5f);

            // a hit flash is white; a wind-up lays a frost veil over the same silhouettes, whichever is stronger shows
            float veil = rimK * rimPeakNow;
            var fc = flash * 0.8f >= veil ? new Color(1, 1, 1, flash * 0.8f) : new Color(Frost.r, Frost.g, Frost.b, veil);
            cloakFlash.color = fc; helmFlash.color = fc; bladeFlash.color = fc;
            if (painted)
            {
                // the painted blade hangs still, so the whole figure leans back about the feet as the blade spring rears (casts,
                // slashes, hit kicks); the visor lights glance a little with the head
                float tilt = Mathf.Clamp(bladeRot * 0.03f, -4f, 6f);
                holder.localRotation = Quaternion.Euler(0, 0, tilt);
                holder.localScale = new Vector3(1, 1 + Mathf.Clamp(bladeRot, 0, 180) * 0.00022f, 1);
                artFlash.color = fc;
                // the painted poses turn the head, so the two eye lights stand closer together there
                var eyes = Moved; var near = PoseMoved ? new Vector2(tn.eyeSpread * 0.4f, 0) : Vector2.zero;
                eyeL.rectTransform.anchoredPosition = eyeBaseL + eyes + near + look * 0.3f; eyeR.rectTransform.anchoredPosition = eyeBaseR + eyes - near + look * 0.3f;
                if (Posed)
                {
                    handGlow.rectTransform.anchoredPosition = TipOr(handsAt) + new Vector2(0, Size / 2);
                    if (breathPs != null) breathPs.transform.localPosition += (Vector3)(eyes - breathWas);
                    breathWas = eyes;
                }
                if (bgImg != null) bgImg.color = tn.bgTint * new Color(1 - tn.bgDimRG * megaGlow, 1 - tn.bgDimRG * megaGlow, 1 - tn.bgDimB * megaGlow, 1);
                handGlow.color = Fx.Hdr(tn.gatherColor, (1.0f * castGlow + 0.6f * megaGlow) * Lit);
                SetBroken(dead || time < brokenUntil);
            }
            float pulse = 0.85f + 0.15f * Mathf.Sin(time * 2.4f);
            seam.color = Fx.Hdr(Glacier, PoseMoved ? 0 : (0.65f + 0.8f * megaGlow + 0.6f * castGlow) * pulse);   // fitted to the hanging blade of the standing figure
            coldAura.color = Fx.Hdr(tn.gatherColor, 0.55f * castGlow + 0.35f * megaGlow);
            coldAura.rectTransform.localScale = Vector3.one * (1 + 0.35f * castGlow + 0.25f * megaGlow);
            var eyeCol = Fx.Hdr(Frost, (0.85f + 0.15f * Mathf.Sin(time * 3f) + 0.5f * megaGlow) * LifeGlow * Lit);   // LifeGlow: the slow pulse of fight screen B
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

            // the wind-up lights on the landmark: a slow pulse while locked, a steady climb while an attack winds up
            lockK = Mathf.MoveTowards(lockK, lockWant, dt * 4f);
            float lockShow = lockK * tn.lockGlow * (0.7f + 0.3f * Mathf.Sin(time * tn.lockPulse * 2 * Mathf.PI));
            float g = Mathf.Max(lockShow, gatherK);
            var mp = MarkPos(gatherAt) + new Vector2(0, Size / 2); var ms = MarkShape(gatherAt);
            gatherGlow.rectTransform.anchoredPosition = mp;
            gatherGlow.rectTransform.sizeDelta = Vector2.Scale(ms, Vector2.one * tn.gatherGlow * (0.6f + 0.6f * g));
            gatherGlow.color = Fx.Hdr(tn.gatherColor, 0.95f * g);
            gatherCore.rectTransform.anchoredPosition = mp;
            gatherCore.rectTransform.sizeDelta = gatherGlow.rectTransform.sizeDelta * tn.gatherCore;
            gatherCore.color = Fx.Hdr(Color.white, 0.9f * g);
            bool star = gatherAt == Mark.Crown || gatherAt == Mark.Hands;
            gatherStar.rectTransform.anchoredPosition = mp;
            gatherStar.rectTransform.sizeDelta = Vector2.one * tn.gatherStar * (0.45f + 0.7f * g);
            gatherStar.rectTransform.localRotation = Quaternion.Euler(0, 0, time * 120f);
            gatherStar.color = Fx.Hdr(Color.white, star ? g : 0);
            TickHilt(tn);
            gatherK = Mathf.MoveTowards(gatherK, 0, dt * 3f);
            rimK = Mathf.MoveTowards(rimK, 0, dt * 2.5f);

            WatchIce();
            WatchFrostPlan();

            megaGlow = Mathf.MoveTowards(megaGlow, 0, dt * 0.5f);
            castGlow = Mathf.MoveTowards(castGlow, 0, dt * 1.6f);
        }

        /// <summary>The lock glow on the sword hilt: it follows the hands landmark (standing or kneeling), pulses at the
        /// telegraph's own rate (the eye pulse runs at 12 radians a second) between 0.6 and 1 of its strength, and motes drift up
        /// and out from it, each on its own phase. All of it scales with lockK, so it fades when the attack fires.</summary>
        void TickHilt(RimeWardenTuning tn)
        {
            var hp = MarkPos(Mark.Hands) + new Vector2(0, Size / 2);
            float pulse = 0.8f + 0.2f * Mathf.Sin(time * tn.lockPulse * 2 * Mathf.PI);
            float a = lockK * tn.hiltGlowAlpha * pulse;
            hiltGlow.rectTransform.anchoredPosition = hp;
            hiltGlow.rectTransform.sizeDelta = Vector2.one * tn.hiltGlow * 2.1f * (0.92f + 0.08f * pulse);
            hiltGlow.color = Fx.Hdr(tn.gatherColor, a);
            hiltCore.rectTransform.anchoredPosition = hp;
            hiltCore.color = Fx.Hdr(Color.white, 0.6f * a);
            int n = hiltMotes.Length;
            for (int i = 0; i < n; i++)
            {
                // one drift takes 1.4 s; the motes start a sixth of a drift apart, so some are always on their way up
                float ph = Mathf.Repeat(time / 1.4f + (float)i / Mathf.Max(1, n), 1f);
                float sx = Mathf.Sin(i * 2.4f + 1f);
                var off = new Vector2(sx * tn.hiltMoteDrift.x * (0.35f + 0.65f * ph) + 8 * Mathf.Sin(time * 3f + i), tn.hiltMoteDrift.y * ph - 20);
                var m = hiltMotes[i];
                m.rectTransform.anchoredPosition = hp + off;
                m.rectTransform.sizeDelta = Vector2.one * tn.hiltMoteSize * (1.2f - 0.5f * ph);
                m.color = Fx.Hdr(Color.Lerp(Color.white, tn.gatherColor, ph), lockK * Ease.Bump(ph, 0.2f));
            }
        }

        /// <summary>
        /// Ice crystal by crystal: the HUD holds a new ice tile back until its beat (HeroesFx.IceShown). A cell that was held and
        /// now shows gets its crystals grown here, one after another, so frost, slash and Whiteout ice all form the same way.
        /// </summary>
        void WatchIce()
        {
            if (fx == null) return;
            var g = G;
            if (g == null || g.ice == null) return;
            int n = Mathf.Min(icePending.Length, g.ice.Length);
            for (int j = 0; j < n; j++)
            {
                bool held = g.ice[j] > 0 && !fx.IceShown(j);
                if (held) { icePending[j] = true; continue; }
                if (!icePending[j]) continue;
                icePending[j] = false;
                if (g.ice[j] > 0) GrowCrystals(HeroesFx.Cell(j), j);
            }
        }

        readonly FxItem[] frostMarks = new FxItem[25];
        readonly bool[] frostLatched = new bool[25];
        float frostPlanEnded = -1;

        /// <summary>
        /// The frost warning: the rules pick a frost's cells when they plan it (g.boss.Frost), and every one of them that is
        /// not iced yet wears a pulsing frost outline from then on. The rules forget the cells at the hit, before the cast is
        /// seen, so the view keeps its own copy and holds each outline until that cell's ice shows (WatchIce grows the
        /// crystals then); a cell the rules left free to keep enough plays open lets go frostMarkLinger after the hit.
        /// </summary>
        void WatchFrostPlan()
        {
            var g = G;
            if (g == null || g.ice == null || g.boss == null || S == null) return;
            var b = g.boss; var k = Tuning<RimeWardenTuning>.I;
            int n = Mathf.Min(frostMarks.Length, g.ice.Length);
            bool planned = !dead && b.Kind == "frost" && b.Frost != null;
            if (planned)
            {
                frostPlanEnded = -1;
                for (int j = 0; j < n; j++) frostLatched[j] = g.ice[j] == 0 && b.Frost.Contains(j);
            }
            else if (frostPlanEnded < 0) frostPlanEnded = HeroesFx.Now;
            for (int j = 0; j < n; j++)
            {
                bool show = frostLatched[j] && !dead;
                if (show && !planned)
                {
                    bool iced = g.ice[j] > 0;
                    if ((iced && fx.IceShown(j)) || (!iced && HeroesFx.Now - frostPlanEnded > k.frostMarkLinger)) { show = false; frostLatched[j] = false; }
                }
                var m = frostMarks[j];
                if (show && (m == null || !m.Alive)) frostMarks[j] = FrostMark(j);
                else if (!show && m != null)
                {
                    if (m.Alive && m.f1 <= 0) m.f1 = HeroesFx.Now;   // fade out (the mark's tick ends it)
                    frostMarks[j] = null;
                }
            }
        }

        /// <summary>One frost outline on cell <paramref name="j"/>: four pale ice lines over a dark edge, a faint cold glow inside,
        /// fading in and pulsing slowly. Setting f1 to the time fades it out and ends it.</summary>
        FxItem FrostMark(int j)
        {
            var k = Tuning<RimeWardenTuning>.I;
            var grp = S.Group(FxLayer.BoardFx, HeroesFx.Cell(j), 99999f, null, 0, true);
            Image Kid(Sprite sp, Vector2 pos, Vector2 size, Material mat)
            {
                var o = new GameObject("frost_mark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var r = (RectTransform)o.transform; r.SetParent(grp.rt, false); r.anchoredPosition = pos; r.sizeDelta = size;
                var im = o.GetComponent<Image>(); im.sprite = sp; im.material = mat; im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
                return im;
            }
            float s = k.frostMarkSize, h = s * 0.5f, w = k.frostMarkWidth, e = k.frostMarkWidth + k.frostMarkEdge * 2;
            var sq = FxTex.Get(FxShape.Square);
            var glow = Kid(FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * s * 1.1f, FxMat.Add(1.2f));
            var lines = new List<Image>(); var edges = new List<Image>();
            for (int layer = 0; layer < 2; layer++)
            {
                float lw = layer == 0 ? e : w; var list = layer == 0 ? edges : lines;
                list.Add(Kid(sq, new Vector2(0, h), new Vector2(s + lw, lw), FxMat.Alpha()));
                list.Add(Kid(sq, new Vector2(0, -h), new Vector2(s + lw, lw), FxMat.Alpha()));
                list.Add(Kid(sq, new Vector2(-h, 0), new Vector2(lw, s - lw), FxMat.Alpha()));
                list.Add(Kid(sq, new Vector2(h, 0), new Vector2(lw, s - lw), FxMat.Alpha()));
            }
            float born = HeroesFx.Now;
            grp.tick = (it, p) =>
            {
                if (fx.Boss == null || fx.Boss.View != this) { it.life = it.age; return; }   // a new fight or boss swapped the view out
                float t = HeroesFx.Now - born, a = Mathf.Clamp01(t / 0.2f);
                if (it.f1 > 0) { a *= 1 - Mathf.Clamp01((HeroesFx.Now - it.f1) / 0.15f); if (a <= 0) { it.life = it.age; return; } }
                float pulse = 1 - k.frostMarkPulse.y * (0.5f + 0.5f * Mathf.Sin(t * k.frostMarkPulse.x * 2 * Mathf.PI));
                var c = k.frostMarkColour; var ec = k.frostMarkEdgeColour;
                foreach (var l in lines) l.color = new Color(c.r, c.g, c.b, c.a * a * pulse);
                foreach (var l in edges) l.color = new Color(ec.r, ec.g, ec.b, ec.a * a);
                glow.color = Fx.Hdr(c, k.frostMarkGlow * a * pulse);
            };
            return grp;
        }

        /// <summary>Faceted ice crystals grow up out of a cell in a fan, one after another along its lower rim (all over in about 0.4 s), each
        /// with a cyan rim so it reads over the white ice tile, hold, then fade into the tile. They draw on the Travel layer,
        /// over the ring the board plays when the ice lands.</summary>
        void GrowCrystals(Vector2 at, int seed)
        {
            var k = Tuning<RimeWardenTuning>.I;
            int n = Mathf.Max(1, k.cellCrystals);
            float step = k.cellCrystalStep, grow = Mathf.Max(0.01f, k.cellCrystalGrow), hold = k.cellCrystalHold, fade = k.cellCrystalFade, a = k.cellCrystalAlpha, w = k.cellCrystalW;
            float rim = k.cellCrystalRim; var edge = k.cellCrystalEdge;
            var baseAt = at + new Vector2(0, -k.cellCrystalRoot);   // short crystals on the cell's lower rim: the gem over them stays clear
            for (int i = 0; i < n; i++)
            {
                // fan from left to right, the middle ones tallest; a fixed order per cell so the pattern does not flicker
                float u = n == 1 ? 0.5f : (float)i / (n - 1);
                float ang = Mathf.Lerp(-38f, 38f, u) + ((seed * 7 + i * 13) % 9 - 4);
                float len = Mathf.Lerp(k.cellCrystalLen.x, k.cellCrystalLen.y, 1 - Mathf.Abs(u - 0.5f) * 2);
                var root = baseAt + new Vector2(Mathf.Lerp(-55f, 55f, u), 0);
                float delay = i * step, life = grow + hold + fade;
                var spike = FxArt.Pick("rime-spike", seed + i); float artW0 = len * FxArt.Aspect("rime-spike") * 1.1f;
                // layer 0 is the cyan rim (the same crystal drawn wider and longer as a flat silhouette), layer 1 the crystal
                for (int layer = 0; layer < 2; layer++)
                {
                    bool back = layer == 0;
                    float bw = spike != null ? artW0 : w, ww = back ? bw + rim * 2.5f : bw, ll = back ? len + rim * 2 : len;
                    var col = back ? edge : Color.white;
                    S.Sprite(FxLayer.Travel, spike != null ? spike : icicleSp, root, new Vector2(ww, 0), new Color(col.r, col.g, col.b, 0), back ? FxMat.Silhouette(1.3f) : spike != null ? FxMat.Alpha() : null, life, (it, p) =>
                    {
                        float t = it.age, gk = Ease.OutBack(Mathf.Clamp01(t / grow));
                        it.rt.pivot = new Vector2(0.5f, 0f);
                        it.rt.localRotation = Quaternion.Euler(0, 0, -ang);
                        it.rt.sizeDelta = new Vector2(ww, ll * gk);
                        float out_ = Mathf.Clamp01((t - grow - hold) / Mathf.Max(0.01f, fade));
                        it.img.color = new Color(col.r, col.g, col.b, a * (1 - Ease.InQuad(out_)));
                    }, delay, true);
                }
            }
        }

        void Snap(int i, bool big)
        {
            if (crownGrow[i] < 0.5f) return;
            var at = CrownTip(i);
            crownGrow[i] = 0;
            var b = Fx.Shards(Frost, Glacier).Count(big ? 7 : 3); b.sizeMin = 8; b.sizeMax = big ? 20 : 14; b.speedMin = 150; b.speedMax = big ? 500 : 300; b.angle = 90; b.arc = 140;
            Fx.Emit(FxLayer.Impact, at, Ice(b));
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
            // the attack's landmark starts to gather the moment the marker locks; an attack already winding up keeps its own
            lockWant = locked && !dead && kind != "piece" ? 1 : 0;
            if (locked && gatherK < 0.05f) gatherAt = MarkFor(kind);
        }

        public override void MegaCharge(float charge, float cracks)
        {
            // BossStage calls this every frame while a mega is planned; a gap means a new mega just started (the same frame
            // BossStage stamps its name)
            if (time - megaSeen > 0.5f && painted && art.cutin != null) PlayCutin();
            megaSeen = time;
            megaGlow = Mathf.Max(megaGlow, 0.3f + 0.7f * charge);
        }

        /// <summary>He rings: quick small swings that die away. Chips of ice fly.</summary>
        protected override BossPose PlainPose(PlainHitTuning k, float t, float side)
        {
            float s = -side * Mathf.Sin(t * k.ringBeat.x * 2 * Mathf.PI) * Mathf.Exp(-t * k.ringBeat.y);
            return new BossPose { rot = s * k.ringSwing.x, dx = -s * k.ringSwing.y };
        }
        protected override void PlainChips(PlainHitTuning k, Vector2 at, float share)
        {
            var b = Fx.Shards(Frost, Glacier).Count(Mathf.Max(1, Mathf.RoundToInt(PlainHitTuning.Of(k.ice, PlainSize) * share))); b.sizeMin = 10; b.sizeMax = 22; b.speedMin *= 0.5f; b.speedMax *= 0.6f;
            Fx.Emit(FxLayer.Impact, at, Ice(b));
        }

        public override void Hit(double d, bool big, int c)
        {
            base.Hit(d, big, c);
            bladeVel += big ? -240 : -70;
            if (big)
            {
                Snap(Random.Range(0, 5), true);
                var b = Fx.Shards(Frost, Glacier).Count(8); b.sizeMin = 10; b.sizeMax = 26;
                Fx.Emit(FxLayer.Impact, Centre + new Vector2(Random.Range(-90f, 90f), 40), Ice(b));
            }
        }

        void ShatterGround()
        {
            if (megaGlow < 0.2f) return;
            for (int i = 0; i < ground.Length; i++)
            {
                var b = Fx.Shards(Frost, Glacier).Count(5); b.sizeMin = 12; b.sizeMax = 28; b.angle = 90; b.arc = 120;
                Fx.Emit(FxLayer.Impact, BodyToPlay(new Vector2(GroundX[i], -230)), Ice(b));
            }
            megaGlow = 0;
        }

        protected override void BrokenPose(float hold) { brokenUntil = time + hold; SetBroken(true); }
        public override void OnMegaBreak()
        {
            brokenUntil = time + Tuning<RimeWardenTuning>.I.breakHold; SetBroken(true);   // before the impact frame BossStage takes next
            base.OnMegaBreak();
            if (EndingsEnabled) { DropLanceSeam(); return; }
            RimeBurst(Centre, Tuning<RimeWardenTuning>.I.breakBurst, 0.55f, false); ShatterGround(); for (int i = 0; i < 5; i++) Snap(i, true);
        }

        void DropLanceSeam()
        {
            var k = Tuning<HitFeelTuning>.I;
            float life = k.Duration(k.cancelSeconds);
            Vector2 tip = Posed ? TipAt(BossPoseId.Windup) : CrownTip(2);
            Vector2 shaft = (tip - BodyToPlay(handsAt)).normalized;
            if (shaft == Vector2.zero) shaft = Vector2.up;
            if (Calm) { EndingRim("Cold lance broken", tip, Glacier, k.cancelRimSize, life); return; }

            var sp = FxTex.Get(FxShape.Streak);
            float angle = Mathf.Atan2(shaft.y, shaft.x) * Mathf.Rad2Deg;
            var points = new List<Vector2>();
            for (int i = 0; i < k.rimeSegments; i++)
            {
                float along = (i + 0.5f) / k.rimeSegments;
                float side = (i % 2 == 0 ? 1f : -1f) * along;
                Vector2 at = tip - shaft * (k.rimeLine * along);
                points.Add(at);
                var crack = S.Sprite(FxLayer.Impact, sp, at, new Vector2(k.rimeLine / k.rimeSegments, k.rimeLineWidth),
                    Glacier, FxMat.Add(k.endingRimBright), life, (it, u) =>
                    {
                        it.rt.anchoredPosition = at + new Vector2(side * k.rimeFragmentSide * u, -k.rimeFragmentDrop * Ease.InQuad(u));
                        it.rt.localRotation = Quaternion.Euler(0, 0, angle + side * k.rimeFragmentTurn * u);
                        it.img.color = Fx.Hdr(Glacier, 1 - Ease.InQuad(u));
                    }, real: true);
                crack.rt.localRotation = Quaternion.Euler(0, 0, angle);
            }
            var shards = CancelDebris(Glacier, Frost, k.rimeSegments, life);
            Fx.EmitAt(FxLayer.Impact, points, shards.Art("rime-shard", k.endingRimBright), k.rimeSegments);
            Fx.Flip(FxLayer.Impact, "flip-frost-burst", tip, k.rimeSheetSize,
                life * (1 - k.rimeSheetDelay), delay: life * k.rimeSheetDelay, real: true);
        }

        public override void OnBreak()
        {
            base.OnBreak();
            if (EndingsEnabled) return;
            ShatterGround();
            for (int i = 0; i < 5; i++) Snap(i, true);
            bladeVel -= 300;
        }

        public override float Die()
        {
            dead = true; SetBroken(true);   // before base.Die takes its impact frame
            if (breathPs != null) breathPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (flakePs != null) flakePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (EndingsEnabled) return base.Die();
            for (int i = 0; i < 5; i++) Snap(i, true);
            var fl = new FxBurst { shape = FxShape.Flake, count = 50, speedMin = 200, speedMax = 900, sizeMin = 14, sizeMax = 32, lifeMin = 0.8f, lifeMax = 1.4f, drag = 0.05f, gravity = 300, spin = 360, radius = 120, intensity = 2f }.Cols(Frost, Glacier);
            Fx.Emit(FxLayer.Impact, Centre, fl);
            if (!RimeBurst(Centre, Tuning<RimeWardenTuning>.I.dieBurst, 0.6f, false)) Fx.Ring(FxLayer.Impact, Centre, Frost, 80, 700, 0.6f, 2.5f);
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
        // Every attack plays four steps: a wind-up on the figure (the gather glow on its landmark and a frost veil over the
        // body), a body of ice that travels to the target, an impact sized by the attack's weight, and frost that lingers.
        // The return value is when the hit lands (locked by parity with heroes.html); nothing here moves it.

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

        /// <summary>
        /// A lance of ice that forms on the crown tip during the wind-up (grows from a stub, rises to <paramref name="from"/> and
        /// swings from pointing up to aim at the card), then flies straight to <paramref name="stop"/> with a halo behind it.
        /// <paramref name="heavy"/> eases in like the HTML's mega bolt. While it forms, no part of it rises above
        /// <paramref name="ceiling"/> (play y), so it never covers the boss name and hp bar.
        /// <paramref name="puffs"/> frost puffs trail the tail in flight, one every <c>lancePuffGap</c> px behind it; each shows
        /// once the tail has flown past its place (so none sits above where the lance hung), and they stop and fade at the hit.
        /// </summary>
        void ThrowLance(Vector2 tip, Vector2 from, Vector2 stop, float ang, Vector2 size, Vector2 haloSize, Color haloCol, float haloA, Material haloMat,
            float wind, float travel, bool heavy, float ceiling, int puffs = 0)
        {
            float Rot(float t) => Mathf.LerpAngle(0, ang, Ease.OutBack(Mathf.Clamp01((t - wind * 0.3f) / (wind * 0.55f))));
            float Grow(float t) => Ease.OutCubic(Mathf.Clamp01(t / (wind * 0.6f)));
            Vector2 Body(float g) => new Vector2(size.x * (0.5f + 0.5f * g), size.y * (0.2f + 0.8f * g));
            Vector2 Pos(float t)
            {
                if (t < wind)
                {
                    var w = Vector2.Lerp(tip, from, Ease.OutCubic(t / wind));
                    w.y = Mathf.Min(w.y, ceiling - Reach(Rot(t), Body(Grow(t))));
                    return w;
                }
                float q = Mathf.Clamp01((t - wind) / travel);
                return Vector2.Lerp(from, stop, heavy ? Ease.InQuad(q) * 0.6f + q * 0.4f : q);
            }
            float life = wind + travel;
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), tip, Vector2.zero, Fx.Hdr(haloCol, 0), haloMat, life, (it, p) =>
            {
                float t = it.age, g = Grow(t);
                it.rt.anchoredPosition = Pos(t);
                it.rt.localRotation = Quaternion.Euler(0, 0, Rot(t));
                it.rt.sizeDelta = haloSize * (0.3f + 0.7f * g);
                it.img.color = Fx.Hdr(haloCol, haloA * (t < wind ? 0.78f : 1f) * g);
            }, 0, true);
            // the trailing puffs, drawn before the lance so it flies over them
            var k = Tuning<RimeWardenTuning>.I;
            var dir = (stop - from).normalized; float path = (stop - from).magnitude;
            float gap = k.lancePuffGap, puffLife = Mathf.Max(0.05f, k.lancePuffLife);
            var pale = new Color(0.86f, 0.94f, 1f);
            for (int i = 0; i < puffs; i++)
            {
                int n = i; float behind = size.y * 0.5f + gap * (n + 1), spin = Fx.Rand(-90f, 90f);
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Smoke), from, Vector2.one * k.lancePuffSize, new Color(pale.r, pale.g, pale.b, 0), FxMat.Alpha(), travel + puffLife, (it, p) =>
                {
                    float t = Mathf.Min(it.age, travel), flown = path * (heavy ? Ease.InQuad(t / travel) * 0.6f + t / travel * 0.4f : t / travel);
                    it.rt.anchoredPosition = from + dir * (flown - behind);
                    it.rt.localRotation = Quaternion.Euler(0, 0, spin * it.age);
                    float show = Mathf.Clamp01((flown - gap * (n + 1)) / Mathf.Max(1, gap));   // the tail has passed this puff's place
                    float fade = 1 - Mathf.Clamp01((it.age - travel) / puffLife);
                    it.rt.sizeDelta = Vector2.one * k.lancePuffSize * (0.85f + 0.12f * n + 0.3f * (1 - fade));
                    it.img.color = new Color(pale.r, pale.g, pale.b, k.lancePuffAlpha * (1 - 0.15f * n) * show * fade);
                }, wind, true);
            }
            // the painted rime-lance is drawn tip down, the code lance tip up: turn the painting half round
            var lanceArt = FxArt.Get("rime-lance"); float flip = lanceArt != null ? 180f : 0f;
            S.Sprite(FxLayer.Travel, lanceArt != null ? lanceArt : lanceSp, tip, Vector2.zero, Color.white, lanceArt != null ? FxMat.Alpha() : null, life, (it, p) =>
            {
                float t = it.age;
                it.rt.pivot = new Vector2(0.5f, 0.5f);
                it.rt.anchoredPosition = Pos(t);
                it.rt.localRotation = Quaternion.Euler(0, 0, Rot(t) + flip);
                it.rt.sizeDelta = Body(Grow(t));
            }, 0, true);
        }

        /// <summary>How far above its centre a <paramref name="sz"/> rectangle turned by <paramref name="angDeg"/> reaches.</summary>
        static float Reach(float angDeg, Vector2 sz)
        {
            float r = angDeg * Mathf.Deg2Rad;
            return 0.5f * (Mathf.Abs(Mathf.Cos(r)) * sz.y + Mathf.Abs(Mathf.Sin(r)) * sz.x);
        }

        /// <summary>Lowers the place a lance hangs while it forms so the lance, aimed at <paramref name="at"/>, stays under
        /// <paramref name="ceiling"/>; gives back the aim angle from the new place.</summary>
        static Vector2 UnderCeiling(Vector2 from, Vector2 at, Vector2 size, float ceiling, out float ang)
        {
            ang = 0;
            for (int i = 0; i < 3; i++)
            {
                var d = (at - from).normalized; ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90;
                from.y = Mathf.Min(from.y, ceiling - Reach(ang, size));
            }
            var e = (at - from).normalized; ang = Mathf.Atan2(e.y, e.x) * Mathf.Rad2Deg - 90;
            return from;
        }

        /// <summary>Ice spikes burst out of a point in a fan from <paramref name="a0"/> to <paramref name="a1"/> degrees (0 right, 90
        /// up): each shoots out of its root in 70 ms, holds, then melts (shrinks and fades) over the last 40 percent of its life.</summary>
        /// <remarks>The spikes are the painted rime-spike (its own shape sets the width, so <paramref name="w"/> is only for the
        /// drawn one). <paramref name="spread"/> roots them along a line that many pixels to each side, so a row grows from the
        /// ledge, the middle ones tallest, where one shared root would fan them out of a single point.</remarks>
        void IceSpikes(FxLayer layer, Vector2 at, int n, Vector2 len, float w, float a0, float a1, float life, float delay = 0, float spread = 0)
        {
            var tn = Tuning<RimeWardenTuning>.I; int cell0 = Random.Range(0, 4);
            for (int i = 0; i < n; i++)
            {
                float u = n == 1 ? 0.5f : (float)i / (n - 1);
                float ang = Mathf.Lerp(a0, a1, u) + (n == 1 ? 0 : Fx.Rand(-9f, 9f));
                float l = Fx.Rand(len.x, len.y), ww = w * Fx.Rand(0.8f, 1.15f);
                if (spread > 0) { l = Mathf.Lerp(len.y, len.x, Mathf.Abs(u - 0.5f) * 2) * Fx.Rand(0.9f, 1.1f); if ((i & 1) == 1) l *= 0.8f; }
                var art = FxArt.Pick("rime-spike", cell0 + i);
                if (art != null) { l *= tn.spikeArtLen; ww = l * FxArt.Aspect("rime-spike") * Fx.Rand(0.95f, 1.15f); }
                var root = at + new Vector2(n == 1 ? 0 : Mathf.Lerp(spread, -spread, u), 0);   // a0 leans right, so the first spike stands right
                S.Sprite(layer, art != null ? art : icicleSp, root, new Vector2(ww, 0), Color.white, art != null ? FxMat.Alpha() : null, life, (it, p) =>
                {
                    float grow = Ease.OutBack(Mathf.Clamp01(it.age / 0.07f), 2.2f), melt = Mathf.Clamp01((p - 0.6f) / 0.4f);
                    it.rt.pivot = new Vector2(0.5f, 0f);
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang - 90);
                    it.rt.sizeDelta = new Vector2(ww * (1 - 0.4f * melt), l * grow * (1 - 0.5f * melt));
                    it.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(melt));
                }, delay + i * 0.012f, true);
            }
        }

        /// <summary>Ice pieces as the painted rime-shard; the drawn shards stay when the painting is missing. Call it last: it
        /// scales the sizes the recipe has by then.</summary>
        static FxBurst Ice(FxBurst b) => b.Art("rime-shard", 1.1f, Tuning<RimeWardenTuning>.I.shardArtScale);

        /// <summary>
        /// The painted rime-burst: it snaps open to <paramref name="size"/> canvas px and fades, in the place of the old thin
        /// rings. <paramref name="behind"/> puts it behind the hero figures, where it may be bright. False when the painting is
        /// missing, so the caller draws its ring.
        /// </summary>
        bool RimeBurst(Vector2 at, float size, float life, bool behind, float delay = 0)
        {
            var sp = FxArt.Pick("rime-burst"); if (sp == null) return false;
            var tn = Tuning<RimeWardenTuning>.I; float turn = Fx.Rand(-25f, 25f);
            var it0 = S.Sprite(FxLayer.Impact, sp, at, Vector2.zero, new Color(1, 1, 1, 0), FxMat.Add(tn.burstBright), life, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * size * Mathf.Lerp(0.45f, 1f, Ease.OutCubic(Mathf.Clamp01(p / 0.45f)));
                it.rt.localRotation = Quaternion.Euler(0, 0, turn);
                it.img.color = new Color(1, 1, 1, Mathf.Clamp01(p / 0.06f) * (1 - Ease.InQuad(p)));
            }, delay, true);
            if (behind) Behind(it0);
            // ice that really breaks, over the ring: shards fly out of its middle and fade. Never blown up past twice its cell
            var bits = Fx.Flip(FxLayer.Impact, "flip-ice-shatter", at, Mathf.Min(size * tn.shatterFlip.x, tn.shatterMost), Mathf.Max(life, tn.shatterFlip.y * (CutsceneDirector.FastMode ? tn.flipFast : 1)), null, Fx.Rand(-30, 30), tn.shatterFlip.z, delay, true);
            if (behind) Behind(bits);
            return true;
        }

        /// <summary>Frost left on a card: a pale glaze that settles and fades, flakes drifting off it and a wisp of cold mist.</summary>
        void FrostPatch(Vector2 at, Vector2 size, float delay = 0, float alpha = -1)
        {
            var k = Tuning<RimeWardenTuning>.I;
            // it lies on the struck face, so the round 5 rule caps it (HeroesFx.FigureCoverMax): at 0.5 it was a pale cover
            float life = k.patchLife, a = Mathf.Min(HeroesFx.FigureCoverMax, alpha >= 0 ? alpha : k.patchAlpha);
            var pale = new Color(0.86f, 0.94f, 1f);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, size, new Color(pale.r, pale.g, pale.b, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age, on = Mathf.Clamp01(t / 0.08f), off = Ease.InQuad(Mathf.Clamp01((t - 0.25f) / Mathf.Max(0.01f, life - 0.25f)));
                it.img.color = new Color(pale.r, pale.g, pale.b, a * Mathf.Min(on, 1 - off));
            }, delay, true);
            var fl = new FxBurst { shape = FxShape.Flake, count = k.patchFlakes, speedMin = 20, speedMax = 90, sizeMin = 10, sizeMax = 20, lifeMin = 0.7f, lifeMax = 1.1f, gravity = 70, drag = 0.04f, spin = 160, radius = size.x * 0.35f, angle = 90, arc = 160, intensity = 1.8f }.Cols(Color.white, Frost);
            S.After(delay, () =>
            {
                Fx.Emit(FxLayer.Impact, at, fl);
                Fx.Emit(FxLayer.Impact, at, Fx.Smoke(new Color(0.8f, 0.9f, 1f, 0.35f)).Count(2));
            }, true);
        }

        /// <summary>Flakes and a wisp shed where a travelling body passed: they hang in the air a moment and drift down.</summary>
        /// <remarks><paramref name="puff"/> above 0 sheds two frost puffs of that size and strength <paramref name="puffA"/> instead of one faint wisp.</remarks>
        void ShedFrost(Vector2 at, float delay, int flakes, float puff = 0, float puffA = 0.25f)
        {
            var f = new FxBurst { shape = FxShape.Flake, count = flakes, speedMin = 30, speedMax = 120, sizeMin = 10, sizeMax = 22, lifeMin = 0.6f, lifeMax = 1.0f, gravity = 80, drag = 0.05f, spin = 220, radius = 30, intensity = 2f }.Cols(Color.white, Frost);
            var sm = Fx.Smoke(new Color(0.8f, 0.9f, 1f, puffA)).Count(puff > 0 ? 2 : 1);
            if (puff > 0) { sm.sizeMin = puff * 0.85f; sm.sizeMax = puff * 1.15f; sm.radius = puff * 0.3f; }
            S.After(delay, () =>
            {
                Fx.Emit(FxLayer.Travel, at, f);
                Fx.Emit(FxLayer.Travel, at, sm);
            }, true);
        }

        /// <summary>Strike: the crown's middle spike snaps off, forms into a lance beside the helm and turns to aim, then flies
        /// flat and fast at the card; ice spikes burst out of the card and frost stays on it.</summary>
        float Lance(int target)
        {
            var k = Tuning<RimeWardenTuning>.I;
            var feet = HeroesFx.CardFeet(HitSlot(target)) + new Vector2(0, 10);
            // painted: the lance grows at the raised sword and flies only as the sword comes down, so the hit time stays
            float wind = Posed ? 0.28f : 0.18f, travel = Posed ? 0.06f : 0.16f, land = wind + travel;
            var at = HeroesFx.CardTop(HitSlot(target)); float lx = Lx(HeroesFx.CardTop(target));   // the lance lands on the guard, the head turns to the marked card
            look = lookWant = new Vector2(lx * 16, -9);
            Key(new BossPose { dy = 8, sy = -0.06f, dx = lx * 18, rot = -lx * 4 }, wind * 0.8f, wind * 0.2f + 0.05f, 0.35f);
            bladeTarget = 35; S.After(wind, () => bladeTarget = 0, true);
            WindUp(Posed ? Mark.Hands : Mark.Crown, wind, k.rimPeak);
            if (Posed) Streak(at, land); else S.After(wind * 0.4f, () => Snap(2, true), true);
            var tip = Posed ? TipAt(BossPoseId.Windup) : CrownTip(2);
            float side = lx >= 0 ? 1 : -1;
            var from = UnderCeiling(tip + new Vector2(k.lanceFrom.x * side, k.lanceFrom.y), at, k.strikeLance, k.lanceCeiling, out float ang);
            var dir = (at - from).normalized; float h = k.strikeLance.y;
            var stop = at - dir * h * 0.42f;   // the tip, not the centre, lands on the card
            // a cyan halo of added light behind the lance, so it glows cyan over the dark board. The Glow texture falls as
            // (1 - r)^3, down to 15 percent at 47 percent of its radius, so the quad is 2.1 times the size that shows: 220 px
            // wide shows about 0.7 x 1.5 x 0.15 = 0.16 at its edge and 0.46 at 110 px across. No bolt runs ahead of it any more
            // (its long thin streak read as the lance being a needle); frost puffs trail the tail instead
            ThrowLance(tip, from, stop, ang, k.strikeLance, new Vector2(k.lanceHaloW, h * k.lanceHalo.y) * 2.1f, k.lanceHaloColor, k.lanceHaloAlpha, FxMat.Add(k.lanceHaloIntensity),
                wind, travel, false, k.lanceCeiling, Mathf.Max(0, k.lanceWakePuffs));
            for (int i = 0; i < 3; i++) { float u = (i + 0.5f) / 3; ShedFrost(Vector2.Lerp(from, stop, u), wind + travel * u, 4); }
            S.After(land, () =>
            {
                Land(at, 1);
                // the painted burst opens behind the figure where the lance went in; the ice then grows from the ledge at its feet
                if (!RimeBurst(at, k.strikeBurst, 0.34f, true)) Fx.Ring(FxLayer.Impact, at, Frost, 30, 230, 0.3f, 2.5f, true);
                var sh = Fx.Shards(Frost, Glacier).Count(12); sh.angle = 90; sh.arc = 220; sh.sizeMin = 12; sh.sizeMax = 30;
                Fx.Emit(FxLayer.Impact, at, Ice(sh));
                Fx.Emit(FxLayer.Impact, at, Fx.Glints(Color.white, Frost).Count(5));
                IceSpikes(FxLayer.Impact, feet, k.strikeSpikes, k.strikeSpikeLen, k.strikeSpikeW, 62, 118, k.strikeSpikeLife, 0.03f, k.ledgeSpread);
                FrostPatch(at + new Vector2(0, -50), k.strikePatch, 0.04f);
            }, true);
            return land;
        }

        /// <summary>Frost: cold gathers at the hands and bursts, a front of frost falls from the boss onto the hero row and lands
        /// at the hit, ice spikes rise on each card and a rime glaze stays along the card tops. Ice on cells grows in WatchIce.</summary>
        float FrostCast(bool hitsRow)
        {
            var k = Tuning<RimeWardenTuning>.I;
            float wind = 0.3f, cast = Posed ? wind - 0.1f : Mathf.Clamp(k.frostCastAt, 0.05f, wind - 0.05f), fall = wind - cast;
            Key(new BossPose { dy = 26, sy = 0.06f }, cast * 0.9f, 0.08f + (wind - cast), 0.4f);
            bladeTarget = 150; S.After(wind + 0.15f, () => bladeTarget = 0, true);
            look = lookWant = new Vector2(0, 10);
            WindUp(Mark.Hands, cast, k.rimPeak);
            S.Group(FxLayer.Screen, Vector2.zero, cast, (it, p) => castGlow = Mathf.Max(castGlow, Ease.InQuad(p)), 0, true);
            var c = Posed ? StrikeFrom : BodyToPlay(MarkPos(Mark.Hands));
            var m = Fx.Motes(Frost, Glacier).Count(24); m.inward = 320; m.lifeMin = m.lifeMax = cast; m.intensity = 2.4f;
            Fx.Emit(FxLayer.Impact, c, m);
            S.After(cast, () =>
            {
                castGlow = 1.3f;
                if (!RimeBurst(c, k.castBurst, 0.45f, false))
                {
                    Fx.Ring(FxLayer.Impact, c, Frost, 60, 300, 0.45f, 2.5f, true);
                    Fx.Ring(FxLayer.Impact, c, Glacier, 40, 240, 0.4f, 2f, true, 0.05f);
                }
                // the burst: a cyan glow at light intensity gatherIntensity with a white core gatherCore of its size, so the chest
                // reads as cold light and not as a white blob
                Fx.Glow(FxLayer.Impact, c, k.gatherColor, k.frostBurst, 0.35f, k.gatherIntensity);
                Fx.Glow(FxLayer.Impact, c, Color.white, k.frostBurst * k.gatherCore, 0.35f, k.gatherIntensity);
                var fl = new FxBurst { shape = FxShape.Flake, count = 40, speedMin = 300, speedMax = 950, sizeMin = 14, sizeMax = 30, lifeMin = 0.6f, lifeMax = 1.1f, drag = 0.06f, gravity = 200, spin = 300, angle = 90, arc = 220, intensity = 2f }.Cols(Frost, Glacier);
                Fx.Emit(FxLayer.Impact, c, fl);
            }, true);
            if (hitsRow) FrostFront(c.y - 60, FightLayout.BoardTop, cast, fall, k);   // over the heroes and onto the board, whose cells it ices
            S.After(wind, () =>
            {
                S.Shake(3);
                if (!hitsRow) return;
                // the cold lands on every hero: a pale band over the row, a puff and spikes per card as the director staggers them
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(540, FightLayout.Body(0).y), new Vector2(1300, 320), Fx.Hdr(Frost, 0), FxMat.Add(1.6f), 0.45f,
                    (it, p) => it.img.color = Fx.Hdr(Frost, 0.5f * Ease.Bump(p, 0.2f)), 0, true);
                RimeGlaze(k);
                for (int s = 0; s < 5; s++)
                {
                    int slot = s;
                    S.After(0.045f * s, () =>
                    {
                        var at = HeroesFx.CardTop(slot);
                        HeroGlow(at, Frost, 200, 0.18f, 2f);
                        var f = new FxBurst { shape = FxShape.Flake, count = 6, speedMin = 120, speedMax = 380, sizeMin = 10, sizeMax = 20, lifeMin = 0.4f, lifeMax = 0.7f, spin = 300, angle = -60, arc = 90, intensity = 2f }.Cols(Frost, Glacier);
                        Fx.Emit(FxLayer.Impact, at, f);
                        IceSpikes(FxLayer.Impact, HeroesFx.CardFeet(slot) + new Vector2(0, 10), k.frostCardSpikes, k.frostSpikeLen, 24, 65, 115, 0.45f, 0, 50);   // from the feet, up: a fan from the head crossed the faces
                    }, true);
                }
            }, true);
            return wind;
        }

        /// <summary>The frost front: the painted rime-front wall (ice edge leading down, additive, white) with flakes and falling
        /// sleet lines, dropping from the boss (y0) to the board top (y1) over <paramref name="fall"/>, soft at its top and bottom.
        /// Without the painting it falls back to a flat pale band with a bright leading edge.</summary>
        void FrostFront(float y0, float y1, float delay, float fall, RimeWardenTuning k)
        {
            float a = k.frostFrontAlpha, life = fall + 0.06f; var size = k.frostFront;
            float Y(float t) => Mathf.Lerp(y0, y1, Ease.InQuad(Mathf.Clamp01(t / fall)) * 0.5f + Mathf.Clamp01(t / fall) * 0.5f);
            // the same strength all the way down (a painted band, so it never covers the figure or the board outright)
            float Strength(float y, float t) => a * (1 - Mathf.Clamp01((t - fall) / 0.06f));
            var art = FxArt.Get("rime-front");
            // the painting keeps its own shape (no squash), and its edges already fade to black, so no feather either
            if (art != null) size.y = size.x / Mathf.Max(0.1f, FxArt.Aspect("rime-front"));
            // the painting is white with its colour painted in: white image colour, only alpha changes
            var bc = art != null ? Color.white : Frost;
            var band = S.Sprite(FxLayer.Travel, art, new Vector2(540, y0), size, new Color(bc.r, bc.g, bc.b, 0), art != null ? FxMat.Add(1.2f) : FxMat.Alpha(), life, (it, p) =>
            {
                float y = Y(it.age); it.rt.anchoredPosition = new Vector2(540, y);
                it.img.color = new Color(bc.r, bc.g, bc.b, Strength(y, it.age));
            }, delay, true);
            if (art == null) band.go.AddComponent<Feather>().edge = new Vector2(0, k.frostFrontSoft);
            // the leading edge: a crisp bright line along the bottom of the band (null sprite: a solid quad). The painting
            // has its own ice edge, so the line is only drawn on the fallback band.
            var ec = k.frostEdgeColor; float edgeY = -size.y * 0.5f + k.frostEdge * 0.5f;
            if (art == null && k.frostEdge > 0) S.Sprite(FxLayer.Travel, null, new Vector2(540, y0 + edgeY), new Vector2(size.x, k.frostEdge), new Color(ec.r, ec.g, ec.b, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float y = Y(it.age); it.rt.anchoredPosition = new Vector2(540, y + edgeY);
                it.img.color = new Color(ec.r, ec.g, ec.b, Mathf.Min(1, Strength(y, it.age) * 1.5f));
            }, delay, true);
            // flakes and sleet lines stay inside the band's own width (x 30 to 1050 at the default 1020)
            float xl = 540 - size.x * 0.5f + 30, xr = 540 + size.x * 0.5f - 30;
            int streaks = Mathf.Max(0, k.frostFrontStreaks), flakes = Mathf.Max(0, k.frostFrontFlakes);
            for (int i = 0; i < streaks; i++)
            {
                float x = Mathf.Lerp(xl, xr, (i + Fx.Rand(0.1f, 0.9f)) / streaks), oy = Fx.Rand(-size.y * 0.35f, size.y * 0.35f), sz = Fx.Rand(26, 46);
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Streak), new Vector2(x, y0 + oy), new Vector2(sz * 4, 10), Fx.Hdr(Frost, 0), FxMat.Add(2.4f), life, (it, p) =>
                {
                    float y = Y(it.age) + oy; it.rt.anchoredPosition = new Vector2(x, y);
                    it.rt.localRotation = Quaternion.Euler(0, 0, 90);   // sleet lines point down with the fat root leading
                    it.img.color = Fx.Hdr(Frost, Mathf.Min(1, Strength(y, it.age) * 1.6f));
                }, delay, true);
            }
            // each flake is a crisp six-point star: three Spark diamonds (each sz long, about a third as wide) crossed at 60
            // degrees, spinning together
            for (int i = 0; i < flakes; i++)
            {
                float x = Mathf.Lerp(xl, xr, (i + Fx.Rand(0.1f, 0.9f)) / flakes), oy = Fx.Rand(-size.y * 0.35f, size.y * 0.35f), spin = Fx.Rand(-200f, 200f), a0 = Fx.Rand(0f, 60f);
                float sz = Fx.Rand(k.frostFlakeSize.x, k.frostFlakeSize.y);
                for (int arm = 0; arm < 3; arm++)
                {
                    float armAng = a0 + 60 * arm;
                    S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Spark), new Vector2(x, y0 + oy), Vector2.one * sz, Fx.Hdr(Color.white, 0), FxMat.Add(2f), life, (it, p) =>
                    {
                        float y = Y(it.age) + oy; it.rt.anchoredPosition = new Vector2(x, y);
                        it.rt.localRotation = Quaternion.Euler(0, 0, armAng + spin * it.age);
                        it.img.color = Fx.Hdr(Color.white, Mathf.Min(1, Strength(y, it.age) * 1.6f));
                    }, delay, true);
                }
            }
        }

        /// <summary>A rime glaze along the card tops that the frost leaves, with flakes settling over the row.</summary>
        void RimeGlaze(RimeWardenTuning k)
        {
            // the band crosses the heads, so it stays under the round 5 cap on anything over a figure (HeroesFx.FigureCoverMax)
            float life = k.rimeLife, a = Mathf.Min(HeroesFx.FigureCoverMax, k.rimeAlpha);
            var pale = new Color(0.86f, 0.94f, 1f);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), new Vector2(540, HeroesFx.CardTop(0).y - 10), k.rimeBand, new Color(pale.r, pale.g, pale.b, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age, on = Mathf.Clamp01(t / 0.1f), off = Ease.InQuad(Mathf.Clamp01((t - 0.3f) / Mathf.Max(0.01f, life - 0.3f)));
                it.img.color = new Color(pale.r, pale.g, pale.b, a * Mathf.Min(on, 1 - off));
            }, 0, true);
            var snow = new FxBurst { shape = FxShape.Flake, count = 22, speedMin = 20, speedMax = 90, sizeMin = 10, sizeMax = 22, lifeMin = 0.7f, lifeMax = 1.2f, gravity = 90, drag = 0.04f, spin = 200, radius = 470, angle = -90, arc = 60, intensity = 1.8f }.Cols(Color.white, Frost);
            Fx.Emit(FxLayer.Impact, new Vector2(540, HeroesFx.CardTop(0).y + 40), snow);
        }

        /// <summary>Slash: a blade arc forms above the boss, one vertical smear runs from the boss down the column to the card, a
        /// heavy diagonal ice cut crosses the card with spikes jutting from it, and a frozen streak and glaze stay a moment.</summary>
        float Slash(int target)
        {
            var k = Tuning<RimeWardenTuning>.I;
            float wind = 0.2f, land = 0.26f, cut = land - wind;
            var at = HeroesFx.Card(target) + new Vector2(0, 60); float lx = Lx(at);
            look = lookWant = new Vector2(lx * 16, -9);
            Key(new BossPose { dy = 22, sy = 0.04f, rot = 4 - lx * 3 }, wind, 0.01f, 0.08f);
            S.After(wind, () => Key(new BossPose { dy = -18, sy = -0.07f, dx = lx * 22, rot = -lx * 5 - 4 }, 0.05f, 0.08f, 0.35f), true);
            bladeTarget = 160;
            S.After(wind, () => { bladeTarget = -60; bladeVel -= 600; S.After(0.4f, () => bladeTarget = 0, true); }, true);
            WindUp(Mark.Blade, wind, k.rimPeak);
            S.Group(FxLayer.Screen, Vector2.zero, wind, (it, p) => castGlow = Mathf.Max(castGlow, Ease.InQuad(p)), 0, true);
            // the blade arc forms above the boss and tilts toward the slot, a cold glow behind it. The painted sword needs no second
            // blade: it comes down itself and its streak takes the place of the column smear
            if (Posed) Streak(at, land, 1.2f);
            var arcAt = Centre + new Vector2(0, k.slashArcRise); float tilt = -lx * 25 - 20; var arc = k.slashArc;
            if (!Posed) S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), arcAt, arc * 1.3f, Fx.Hdr(Glacier, 0), FxMat.Add(2f), wind + 0.1f, (it, p) =>
            {
                float e = Ease.OutCubic(Mathf.Clamp01(it.age / wind));
                it.img.color = Fx.Hdr(Glacier, 0.6f * (it.age <= wind ? e : 1 - Mathf.Clamp01((it.age - wind) / 0.1f)));
            }, 0, true);
            if (!Posed) S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Slash), arcAt, arc, Fx.Hdr(Frost, 0), FxMat.Add(2.4f), wind + 0.06f, (it, p) =>
            {
                float kk = Mathf.Clamp01(it.age / wind), e = Ease.OutCubic(kk);
                it.rt.localRotation = Quaternion.Euler(0, 0, tilt * e);
                it.rt.sizeDelta = new Vector2(arc.x * (0.6f + 0.4f * e), arc.y);
                it.img.color = Fx.Hdr(Frost, it.age <= wind ? e : 1 - Mathf.Clamp01((it.age - wind) / 0.06f));
            }, 0, true);
            // the release: one thin blade streak (smearWidth, 20 px) runs from the bottom of the boss panel down the column to the
            // card in the cut time (0.06 s), then fades over smearFade (0.06 s): 0.12 s in all. It is painted at smearBoardAlpha
            // (0.5), not added light, so it never turns into a white pillar and the gems read through it
            float top = k.smearTop, bottom = at.y - 40, sw = k.smearWidth, boardA = k.smearBoardAlpha, sFade = Mathf.Max(0.01f, k.smearFade);
            var blade = Color.Lerp(Frost, Color.white, 0.5f);
            var smear = FxArt.Or("fx-spark", 1, FxShape.Streak, out bool smearArt);
            if (!Posed) S.Sprite(FxLayer.Travel, smear, new Vector2(at.x, top), new Vector2(0, sw), new Color(blade.r, blade.g, blade.b, 0), smearArt ? FxMat.Add(1f) : FxMat.Alpha(), cut + sFade, (it, p) =>
            {
                float t = it.age, head = Mathf.Lerp(top, bottom, Mathf.Clamp01(t / cut)), len = top - head;
                float fade = Mathf.Clamp01((t - cut) / sFade);
                it.rt.anchoredPosition = new Vector2(at.x, (top + head) * 0.5f);
                it.rt.localRotation = Quaternion.Euler(0, 0, 90);   // the fat root leads down the column
                it.rt.sizeDelta = new Vector2(len, sw);
                it.img.color = new Color(blade.r, blade.g, blade.b, boardA * (1 - fade));
            }, wind, true);
            // the cut: one long streak of ice light over a dark line runs top right to bottom left across the hero, and stays after
            // the burst round it has gone (slashCutHold), so the last thing seen is the diagonal
            float angD = 235f; var dir = new Vector2(Mathf.Cos(angD * Mathf.Deg2Rad), Mathf.Sin(angD * Mathf.Deg2Rad));
            float len = k.slashCut.x;
            Gash(FxLayer.Impact, at - dir * len * 0.5f, at + dir * len * 0.5f, k.slashCut.y, Frost, new Color(0.02f, 0.1f, 0.26f, 0.8f), k.slashCut.z, wind, cut, k.slashCutHold, 0.22f);
            S.After(land, () =>
            {
                Behind(BossSheets.Slash(at));
                // the impact glow on the card: painted cyan, never above slashGlowAlpha, so the card stays readable
                float ga0 = k.slashGlowAlpha; var gc = k.gatherColor;
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * k.slashGlow, new Color(gc.r, gc.g, gc.b, 0), FxMat.Alpha(), 0.14f, (it, p) =>
                {
                    float b = Ease.Bump(p, 0.15f);
                    it.rt.sizeDelta = Vector2.one * k.slashGlow * (0.6f + 0.4f * b);
                    it.img.color = new Color(gc.r, gc.g, gc.b, ga0 * b);
                }, 0, true);
                HeroFrame(Ink, at, Glacier, HeroTargets(target), 2); fx.FlashHero(target);
                S.Shake(4, Vector2.down); S.HitStop(3);
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    var sh = Fx.Shards(Frost, Glacier).Count(8); sh.angle = sgn < 0 ? 235 : 55; sh.arc = 50; sh.sizeMin = 12; sh.sizeMax = 28;
                    Fx.Emit(FxLayer.Impact, at, Ice(sh));
                }
                // the frozen streak stays on the card a moment, ice spikes jutting out of it on both sides
                // with the painted ice the bar is left out (it read as a thin white rod): a row of ice grows from the ledge instead
                bool grown = FxArt.Usable("rime-spike");
                if (grown) IceSpikes(FxLayer.Impact, HeroesFx.CardFeet(target) + new Vector2(0, 10), k.slashSpikes, k.slashSpikeLen, 26, 62, 118, 0.7f, 0.02f, k.ledgeSpread);
                else S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), at, new Vector2(len * 0.8f, 10), Fx.Hdr(Frost, 0.9f), FxMat.Add(2f), 0.8f, (it, p) =>
                {
                    it.rt.localRotation = Quaternion.Euler(0, 0, angD);
                    it.img.color = Fx.Hdr(Color.Lerp(Frost, Glacier, p), 0.9f * (1 - Ease.InQuad(p)));
                }, 0, true);
                int n = grown ? 0 : Mathf.Max(0, k.slashSpikes);
                for (int i = 0; i < n; i++)
                {
                    float u = n == 1 ? 0.5f : (float)i / (n - 1);
                    var pos = at + dir * Mathf.Lerp(-150f, 150f, u);
                    float side = i % 2 == 0 ? 90 : -90;
                    IceSpikes(FxLayer.Impact, pos, 1, k.slashSpikeLen, 26, angD + side, angD + side, 0.6f, i * 0.02f);
                }
                FrostPatch(at, new Vector2(230, 300), 0.03f, k.slashPatchAlpha);
                // a faint frozen glaze down the column the streak ran through (off by default: at 170 px wide it read as a white pillar)
                float gl = k.columnGlazeLife, ga = k.columnGlazeAlpha; var pale = new Color(0.86f, 0.94f, 1f);
                if (ga > 0)
                    S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Square), new Vector2(at.x, (top + bottom) * 0.5f), new Vector2(k.columnGlazeW, top - bottom), new Color(pale.r, pale.g, pale.b, 0), FxMat.Alpha(), gl, (it, p) =>
                        it.img.color = new Color(pale.r, pale.g, pale.b, ga * (1 - Ease.InQuad(p))), 0, true);
            }, true);
            return land;
        }

        /// <summary>Sweep: mist gathers at the feet, then a wall of sleet with flat ice needles at its front crosses the hero row
        /// left to right; first contact on card 0 at the return time, each card gets spikes and frost as the wall passes.</summary>
        float Sleet()
        {
            var k = Tuning<RimeWardenTuning>.I;
            float rear = 0.22f, land = 0.38f, y = k.sleetY;
            // it leans back to the left, then throws its whole body right just before the front comes in at the left edge
            Key(new BossPose { dy = 26, sy = 0.05f, dx = -k.sleetLean.x, rot = k.sleetLean.y }, rear * 0.8f, rear * 0.2f, 0.12f);
            Key(new BossPose { dy = -14, sy = -0.04f, dx = k.sleetLean.x * 1.4f, rot = -k.sleetLean.y * 1.3f }, 0.1f, 0.16f, 0.45f, rear);
            look = lookWant = new Vector2(-14, -6);
            bladeTarget = 120;
            S.After(rear, () => { bladeTarget = -90; S.After(0.35f, () => bladeTarget = 0, true); }, true);
            WindUp(Mark.Feet, rear, k.rimPeak);
            var mist = Fx.Smoke(new Color(0.78f, 0.9f, 1f, 0.4f)).Count(6); mist.radius = 170; mist.gravity = -40; mist.speedMin = 20; mist.speedMax = 90; mist.sizeMin = 90; mist.sizeMax = 150;
            Fx.Emit(FxLayer.Impact, BodyToPlay(MarkPos(Mark.Feet)), mist);
            float step = RowStep;
            float X(float age) => RowX(age + rear, land, step);
            float life = land - rear + 4 * step + 0.22f; var wall = k.sleetWall;
            float Fade(float age) => 1 - Mathf.Clamp01((age - (life - 0.16f)) / 0.16f);
            bool storm = SleetStrip(X, Fade, life, rear, k);
            // the front itself: the painted frost wall stood on end, its ice edge leading, over the figures
            var edge = FxArt.Pick("rime-front"); float stand = HeroesFx.CardFeet(0).y + k.sleetFront.x * 0.48f;   // its foot is on the ledge, above the names and health bars
            RowFront(edge, k.sleetFront, 90 - k.sleetTilt, k.sleetFront.y * 0.42f, stand, new Color(1, 1, 1, k.sleetFrontAlpha), FxMat.Add(1f), land, step);
            SleetTeeth(k, land, step);
            if (!storm) S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(X(0), y), wall, Fx.Hdr(Glacier, 0.8f), FxMat.Add(2f), life, (it, p) =>
            {
                it.rt.anchoredPosition = new Vector2(X(it.age), y);
                it.img.color = Fx.Hdr(Glacier, 0.8f * Fade(it.age));
            }, rear, true);
            if (!storm) S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(X(0), y), new Vector2(wall.x * 0.4f, wall.y * 0.95f), Fx.Hdr(Frost, 0.9f), FxMat.Add(2.6f), life, (it, p) =>
            {
                it.rt.anchoredPosition = new Vector2(X(it.age) + 30, y);
                it.img.color = Fx.Hdr(Frost, 0.9f * Fade(it.age));
            }, rear, true);
            // a solid frost band the height of the card row rides the front, under the bright edge, the streaks and the needles
            var bandSz = k.sleetBand; float bandY = k.sleetBandY, bandLead = k.sleetBandLead, bandA = k.sleetBandAlpha; var bc = k.sleetBandColor;
            if (!storm) S.Sprite(FxLayer.Travel, null, new Vector2(X(0) + bandLead, bandY), bandSz, new Color(bc.r, bc.g, bc.b, 0), FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.anchoredPosition = new Vector2(X(it.age) + bandLead, bandY);
                it.img.color = new Color(bc.r, bc.g, bc.b, bandA * Fade(it.age));
            }, rear, true);
            // the bright leading edge
            if (!storm) S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), new Vector2(X(0), y), new Vector2(70, wall.y * 0.9f), Fx.Hdr(Color.white, 1f), FxMat.Add(3f), life, (it, p) =>
            {
                it.rt.anchoredPosition = new Vector2(X(it.age) + 110, y);
                it.img.color = Fx.Hdr(Color.white, Fade(it.age));
            }, rear, true);
            int streaks = storm ? 0 : Mathf.Max(0, k.sleetStreaks);
            for (int i = 0; i < streaks; i++)
            {
                float ox = Random.Range(-170f, 80f), oy = Random.Range(-wall.y * 0.45f, wall.y * 0.45f), jit = Random.Range(0f, 6.28f), len = Random.Range(70f, 140f);
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Streak), new Vector2(X(0) + ox, y + oy), new Vector2(len, 12), Fx.Hdr(Frost, 0.9f), FxMat.Add(2.4f), life, (it, p) =>
                {
                    it.rt.anchoredPosition = new Vector2(X(it.age) + ox, y + oy - 120 * it.age + 10 * Mathf.Sin(jit + it.age * 40));
                    it.rt.localRotation = Quaternion.Euler(0, 0, -20);
                    it.img.color = Fx.Hdr(Frost, 0.9f * Fade(it.age));
                }, rear, true);
            }
            // flat ice needles at the front of the wall, points leading
            int needles = storm ? 0 : Mathf.Max(0, k.sleetNeedles); var nd = k.sleetNeedle;
            for (int i = 0; i < needles; i++)
            {
                float ox = Random.Range(-40f, 110f), oy = Mathf.Lerp(-wall.y * 0.4f, wall.y * 0.4f, needles == 1 ? 0.5f : (float)i / (needles - 1)) + Random.Range(-15f, 15f);
                float sc = Random.Range(0.75f, 1.15f);
                S.Sprite(FxLayer.Travel, icicleSp, new Vector2(X(0) + ox, y + oy), nd * sc, Color.white, null, life, (it, p) =>
                {
                    it.rt.anchoredPosition = new Vector2(X(it.age) + ox, y + oy - 60 * it.age);
                    it.rt.localRotation = Quaternion.Euler(0, 0, -96);
                    it.img.color = new Color(1, 1, 1, Fade(it.age));
                }, rear, true);
            }
            for (int s = 0; s < 5; s++)
            {
                int slot = s;
                S.After(land + step * s, () =>
                {
                    RowPush(slot);
                    var at = HeroesFx.CardTop(slot);
                    HeroGlow(at, Frost, 250, 0.18f, 1.4f);
                    var f = new FxBurst { shape = FxShape.Flake, count = 8, speedMin = 200, speedMax = 600, sizeMin = 10, sizeMax = 22, lifeMin = 0.4f, lifeMax = 0.7f, spin = 300, angle = -10, arc = 100, intensity = 2f }.Cols(Frost, Glacier);
                    Fx.Emit(FxLayer.Impact, at, f);
                    if (storm && k.sleetShards > 0)
                    {
                        // ice pieces torn along with the wind, low on the figure
                        var sh = Fx.Shards(Frost, Glacier).Count(k.sleetShards); sh.angle = 12; sh.arc = 60; sh.speedMin = 350; sh.speedMax = 900; sh.sizeMin = 14; sh.sizeMax = 30; sh.radius = 60;
                        Fx.Emit(FxLayer.Impact, HeroesFx.CardFeet(slot) + new Vector2(0, 90), Ice(sh));
                    }
                    Fx.Emit(FxLayer.Impact, HeroesFx.Card(slot) + new Vector2(0, -210), Fx.Smoke(new Color(0.75f, 0.88f, 1f, 0.3f)).Count(3));
                    IceSpikes(FxLayer.Impact, HeroesFx.CardFeet(slot) + new Vector2(0, 10), k.sleetCardSpikes, k.frostSpikeLen, 24, 50, 80, 0.55f, 0, 50);   // from the feet, clear of the faces
                    FrostPatch(at + new Vector2(0, -70), new Vector2(200, 160));
                    if (slot == 0) { S.HitStop(1); S.Shake(3, Vector2.right); }
                }, true);
            }
            return land;
        }

        /// <summary>
        /// The jagged edge of the sweep: painted ice spikes (rime-spike, solid, no added light) driven forward along the leaning
        /// front, long and short by turns, the top ones furthest ahead. They are what reads as the wall, so the light
        /// behind them can stay low and the faces show through it.
        /// </summary>
        void SleetTeeth(RimeWardenTuning k, float land, float step)
        {
            int n = Mathf.Max(0, k.sleetTeeth); float foot = HeroesFx.CardFeet(0).y + 20, tall = k.sleetFront.x * 0.9f, lean = Mathf.Tan(k.sleetTilt * Mathf.Deg2Rad);
            for (int i = 0; i < n; i++)
            {
                var sp = FxArt.Pick("rime-spike", i); if (sp == null) return;
                float u = n == 1 ? 0.5f : i / (float)(n - 1), h = Mathf.Lerp(k.sleetTooth.y, k.sleetTooth.x, (i & 1) == 0 ? u * 0.5f : 0.55f + u * 0.45f), y = foot + tall * u;
                // a spike points up in the painting: turned to point ahead, the low ones a little up and the high ones nearly flat
                float turn = -90 + Mathf.Lerp(24, -4, u), lead = h * 0.35f - (tall * (u - 0.5f)) * lean;
                RowFront(sp, new Vector2(h * FxArt.Aspect("rime-spike") * 1.25f, h), turn, lead, y, new Color(1, 1, 1, k.sleetToothAlpha), FxMat.Alpha(), land, step);
            }
        }

        /// <summary>
        /// The sweep's body: the painted rime-sleet strip as tall as the figures, its streaks running ahead inside it while it
        /// crosses the row. The strong copy goes behind the figures; the one in front (stormFrontAlpha) is over the figure cover
        /// cap on purpose, for the 0.2 s it takes to pass a hero: under the cap the sweep could not be seen (judge 9).
        /// False when the painting is missing, so the drawn wall, band, streaks and needles carry the sweep as before.
        /// </summary>
        bool SleetStrip(System.Func<float, float> X, System.Func<float, float> Fade, float life, float delay, RimeWardenTuning k)
        {
            var sp = FxArt.Pick("rime-sleet"); if (sp == null) return false;
            sp.texture.wrapModeU = TextureWrapMode.Repeat;   // it scrolls; the file may still carry the old clamp setting
            var size = k.stormSize; float y = (HeroesFx.CardTop(2).y + HeroesFx.CardFeet(2).y) * 0.5f;
            float share = size.x / Mathf.Max(1, size.y * FxArt.Aspect("rime-sleet"));   // the part of the strip one copy shows, so it is never squashed
            for (int layer = 0; layer < 2; layer++)
            {
                bool front = layer == 1; float top = front ? k.stormFrontAlpha : 1, lead = front ? 60 : 0, u0 = front ? 0.4f : 0;
                var mesh = (Feather)null;
                var strip = S.Sprite(FxLayer.Travel, sp, new Vector2(X(0), y), size, new Color(1, 1, 1, 0), FxMat.Add(k.stormBright), life, (it, p) =>
                {
                    // its front edge, not its middle, is the sweep's front
                    it.rt.anchoredPosition = new Vector2(X(it.age) + lead - size.x * 0.32f, y);
                    it.img.color = new Color(1, 1, 1, top * Mathf.Clamp01(it.age / 0.05f) * Fade(it.age));
                    if (mesh != null) { mesh.scroll = u0 - it.age * k.stormScroll; it.img.SetVerticesDirty(); }
                }, delay, true);
                if (strip == null || strip.go == null) continue;
                mesh = strip.go.AddComponent<Feather>(); mesh.edge = new Vector2(size.x * 0.3f, size.y * 0.12f); mesh.share = share; mesh.scroll = u0;
                if (!front) Behind(strip);
            }
            return true;
        }

        /// <summary>
        /// Whiteout: the -fx blizzard blows in from the upper right while a giant lance forms on the crown and turns to aim, the
        /// lance flies with a frost wake and lands as the blizzard's bright core reaches the card, ice spikes burst out of the
        /// card and snow settles over the row. Without the painted art the white wash carries the blizzard as before.
        /// </summary>
        float Whiteout(int target)
        {
            var k = Tuning<RimeWardenTuning>.I;
            float wind = Posed ? 0.42f : 0.35f, travel = Posed ? 0.08f : 0.15f, land = wind + travel;
            // the lance, the blizzard's bright core and the burst land on the chest (the body middle), and the rings lie on
            // the ledge at the feet. Aimed at the body top, the white burst, two rings and the shards made an ice star on
            // the struck hero's face (p9_b2_whiteout_hit).
            var at = HeroesFx.Card(HitSlot(target)); float lx = Lx(HeroesFx.CardTop(target));
            var feet = HeroesFx.CardFeet(HitSlot(target)) + new Vector2(0, 10);
            look = lookWant = new Vector2(lx * 16, 4);
            Key(new BossPose { dy = 44, sy = 0.08f, rot = -lx * 3 }, wind * 0.9f, wind * 0.1f, 0.5f);
            S.After(wind, () => Key(new BossPose { dy = -22, sy = -0.08f, dx = lx * 22 }, 0.06f, 0.12f, 0.45f), true);
            bladeTarget = 175;
            S.After(wind, () => { bladeTarget = -30; bladeVel -= 500; S.After(0.5f, () => bladeTarget = 0, true); }, true);
            megaGlow = 1; castGlow = 1;
            WindUp(Posed ? Mark.Hands : Mark.Crown, wind, k.rimPeakMega);
            if (Posed) Streak(at, land, 1.7f);
            Fx.Dim(FxLayer.Back, Color.black, 0.6f, 1.3f, 0.3f, 0.3f, true);
            bool plate = painted && art != null && art.fx != null;
            // the whiteout wash: an alpha sheet (not a flash, so the impact frame keeps its flash budget); thinner under the -fx blizzard
            // it covers only the board and the cards: it runs from washSoft below the screen up to washTop (the bottom of the boss
            // panel, screen y 760), its top fading over washSoft, so the HUD, boss bar and boss keep their colours
            var white = Color.Lerp(Frost, Color.white, 0.45f); float washA = plate ? k.washAlpha : 0.6f;
            float wTop = k.washTop, wSoft = Mathf.Max(0, k.washSoft);
            var wash = S.Sprite(FxLayer.Travel, null, new Vector2(S.size.x / 2, (wTop - wSoft) / 2), new Vector2(S.size.x * 1.3f, wTop + wSoft), new Color(white.r, white.g, white.b, 0), FxMat.Alpha(), land + 0.45f, (it, p) =>
            {
                float t = it.age, a = t < wind ? washA * Ease.InQuad(t / wind) : washA * (1 - Ease.OutQuad((t - wind) / 0.6f));
                it.img.color = new Color(white.r, white.g, white.b, Mathf.Max(0, a));
            }, 0, true);
            if (wash != null && wash.go != null) wash.go.AddComponent<Feather>().edge = new Vector2(0, wSoft);
            if (plate) Blizzard(art.fx, at, wind, land, k);
            for (int i = 0; i < 2; i++)
            {
                var bz = new FxBurst { shape = FxShape.Flake, rate = 150, duration = 0.7f, radius = 800, angle = -25, arc = 20, speedMin = 700, speedMax = 1300, sizeMin = 10, sizeMax = 26, lifeMin = 0.6f, lifeMax = 1.0f, stretch = true, stretchScale = 0.04f, spin = 200, intensity = 1.8f }.Cols(Color.white, Frost);
                Fx.Emit(FxLayer.Impact, new Vector2(400, i == 0 ? 800 : 1700), bz);
            }
            var m = Fx.Motes(Frost, Glacier).Count(30); m.inward = 520; m.lifeMin = m.lifeMax = wind;
            Fx.Emit(FxLayer.Impact, Centre, m);
            // the giant lance forms on the crown, moves out beside the helm and turns to aim, then flies
            var tip = Posed ? TipAt(BossPoseId.Windup) : CrownTip(2);
            float side = lx >= 0 ? 1 : -1;
            var from = UnderCeiling(tip + new Vector2(k.megaLanceFrom.x * side, k.megaLanceFrom.y), at, k.megaLanceSize, k.lanceCeiling, out float ang);
            var dir = (at - from).normalized; float h = k.megaLanceSize.y;
            var stop = at - dir * h * 0.42f;
            FrostWake(from, stop, wind, travel, k);
            // the strike lance and its halo, scaled up: the same faceted sprite at megaLanceSize (1.6 times) and the strike halo
            // (colour, strength, light) at megaHaloScale
            ThrowLance(tip, from, stop, ang, k.megaLanceSize, new Vector2(k.lanceHaloW * k.megaHaloScale, h * k.lanceHalo.y) * 2.1f, k.lanceHaloColor, k.lanceHaloAlpha,
                FxMat.Add(k.lanceHaloIntensity), wind, travel, true, k.lanceCeiling);
            Fx.Bolt(FxLayer.Travel, from, at, Glacier, travel, 230, 0, null, FxShape.Glow, 2.2f, 10, wind, true, true);
            Fx.Bolt(FxLayer.Travel, from, at, Frost, travel, 90, 0, null, FxShape.Glow, 3.5f, 6, wind, true, true);
            S.After(land, () =>
            {
                Land(at, 2);
                HeroFrame(Ink, at, Frost, HeroTargets(HitSlot(target)), 3, true); fx.FlashHero(HitSlot(target));
                S.Shake(5, Vector2.down); S.HitStop(4); S.PostPulse(0.9f);
                // the painted burst opens behind the figure. Without it, rings spread flat on the ledge round the feet
                Behind(BossSheets.FrostMega(at));
                if (!RimeBurst(at, k.megaBurst, 0.5f, true))
                {
                    Fx.Ring(FxLayer.Impact, feet, Frost, 60, 260, 0.4f, 3f, false, 0, 0.3f);
                    Fx.Ring(FxLayer.Impact, feet, Glacier, 40, 320, 0.35f, 2.5f, true, 0.04f, 0.3f);
                }
                // shards kick up and out from the feet; the flakes burst from the chest and mostly fall
                var sh = Fx.Shards(Frost, Glacier).Count(26); sh.angle = 90; sh.arc = 150;
                Fx.Emit(FxLayer.Impact, feet, Ice(sh));
                var fl = new FxBurst { shape = FxShape.Flake, count = 40, speedMin = 300, speedMax = 1100, sizeMin = 14, sizeMax = 32, lifeMin = 0.6f, lifeMax = 1.2f, drag = 0.06f, gravity = 250, spin = 360, intensity = 2.2f, angle = -90, arc = 230 }.Cols(Color.white, Frost);
                Fx.Emit(FxLayer.Impact, at, fl);
                Fx.Emit(FxLayer.Impact, at, Fx.Smoke(new Color(0.8f, 0.9f, 1f, 0.5f)).Count(6));
                // from the feet, up, like the frost and sleet spikes: a -20 to 200 star from face height covered the face
                IceSpikes(FxLayer.Impact, feet, k.megaSpikes, k.megaSpikeLen, k.megaSpikeW, 58, 122, k.megaSpikeLife, 0.02f, k.ledgeSpread * 1.4f);
                FrostPatch(at + new Vector2(0, -40), new Vector2(380, 240), 0.05f);
                // the blizzard settles: snow over the hero row for a moment
                var snow = new FxBurst { shape = FxShape.Flake, rate = k.snowRate, duration = k.snowLife, radius = 520, angle = -100, arc = 40, speedMin = 60, speedMax = 180, sizeMin = 10, sizeMax = 24, lifeMin = 0.7f, lifeMax = 1.1f, gravity = 120, drag = 0.03f, spin = 200, intensity = 1.8f }.Cols(Color.white, Frost);
                Fx.Emit(FxLayer.Impact, new Vector2(540, HeroesFx.CardTop(HitSlot(target)).y + 220), snow);
            }, true);
            return land;
        }

        /// <summary>
        /// The -fx painting (a blizzard of ice shards, transparent on its left half, bright burst near u 0.68 v 0.54) blows in
        /// from the upper right over the wind-up and travel and lands with its bright core on the target card at the hit; it
        /// swells a little and fades out <c>fxFade</c> seconds later. Mirrored for targets left of centre, so the blizzard
        /// comes from that side. Reduced motion: no slide and a fainter plate.
        /// </summary>
        void Blizzard(Sprite sp, Vector2 at, float wind, float land, RimeWardenTuning k)
        {
            float flip = at.x < 540 ? -1 : 1;
            float W = 1080f * k.fxScale, H = W * sp.rect.height / Mathf.Max(1, sp.rect.width);
            var burst = new Vector2((k.fxBurstUV.x - 0.5f) * W * flip, (k.fxBurstUV.y - 0.5f) * H);
            var rest = at - burst;
            var slide = new Vector2(k.fxSlide.x * flip, k.fxSlide.y);
            bool calm = S.feel != null && S.feel.reducedMotion;
            float a0 = k.fxAlpha * (calm ? 0.6f : 1), a1 = k.fxPeak * (calm ? 0.6f : 1), fade = Mathf.Max(0.05f, k.fxFade), arrive = Mathf.Max(0.05f, wind * 0.6f);
            var plate = S.Sprite(FxLayer.Travel, sp, rest + (calm ? Vector2.zero : slide), new Vector2(W, H), new Color(1, 1, 1, 0), FxMat.Alpha(), land + fade, (it, p) =>
            {
                float t = it.age;
                float e = Ease.OutCubic(Mathf.Clamp01(t / land));
                it.rt.anchoredPosition = rest + (calm ? Vector2.zero : slide * (1 - e));
                float swell = t < land ? 1 : 1 + 0.06f * Ease.OutCubic(Mathf.Clamp01((t - land) / 0.15f));
                it.rt.localScale = new Vector3(flip * swell, swell, 1);
                float a = t < land ? a0 * Mathf.Clamp01(t / arrive) : a1 * (1 - Mathf.Clamp01((t - land) / fade));
                it.img.color = new Color(1, 1, 1, a);
                it.img.SetVerticesDirty();   // the card-row cap line moves in the plate's own space as it slides and swells
            }, 0, true);
            // the painting is opaque right up to its top, right and bottom borders: fade every border out, and hold the plate
            // down over the card row so the hero names and hp read through it
            var fe = plate.go.AddComponent<Feather>();
            fe.edge = Vector2.one * Mathf.Max(0, k.fxFeather); fe.capY = k.fxCardY; fe.cap = k.fxCardCap; fe.rampU = k.fxRampU;
        }

        /// <summary>The frost wake behind the giant lance: a strip of sleet that streams back off the lance, lingers
        /// after the hit and sheds flakes along its length.</summary>
        void FrostWake(Vector2 from, Vector2 stop, float wind, float travel, RimeWardenTuning k)
        {
            var d = stop - from; float total = d.magnitude; if (total < 1) return;
            float linger = Mathf.Max(0.05f, k.wakeLinger), began = -1;
            // a strip of driven sleet that runs back off the lance and burns out into the hit
            Fx.Trail(FxLayer.Travel, () =>
            {
                if (began < 0) began = FxClock.RealT;
                float q = Mathf.Clamp01((FxClock.RealT - began) / travel);
                return Vector2.Lerp(from, stop, Ease.InQuad(q) * 0.6f + q * 0.4f);
            }, new TrailLook { art = "rime-sleet", col = new Color(1, 1, 1, k.wakeTrail.z), intensity = 1.2f, width = k.wakeTrail.x, end = 0.35f, tail = linger, longest = k.wakeTrail.y, scroll = 900, soft = 18, samples = 24 }, travel, wind, true);
            for (int i = 0; i < 6; i++) { float u = (i + 0.5f) / 6f; ShedFrost(Vector2.Lerp(from, stop, u), wind + travel * u, 5); }
        }

        /// <summary>
        /// Rebuilds an Image's quad as a small grid whose border vertices are clear, so the picture fades out over
        /// <see cref="edge"/> canvas px on each side (x for left and right, y for top and bottom). Below play y
        /// <see cref="capY"/> its strength is held to <see cref="cap"/>, blending back to full over <see cref="capBlend"/> px.
        /// When <see cref="rampU"/> is set (x below y), strength also climbs from 0 at image fraction x to full at y across the
        /// width, which softens an edge drawn inside the painting itself.
        /// The Heroes/Fx shader multiplies the texture by the vertex alpha, so this works on every FxMat material.
        /// Assumes the Image sits on an effect layer at play px with a centre pivot, as S.Sprite makes it. Cinder's wall uses it too.
        /// </summary>
        internal sealed class Feather : BaseMeshEffect
        {
            public Vector2 edge;
            public float capY = float.NegativeInfinity, cap = 1, capBlend = 80;
            public Vector2 rampU;
            /// <summary>For a strip that repeats sideways: the part of its width shown (1 = all) and where that part starts.</summary>
            public float share = 1, scroll;
            /// <summary>The part of the picture's height shown, from its bottom (1 = all).</summary>
            public float tall = 1;
            static readonly List<float> xs = new List<float>(), ys = new List<float>();

            public override void ModifyMesh(VertexHelper vh)
            {
                if (!IsActive()) return;
                var g = graphic; var rt = g.rectTransform; var r = rt.rect;
                if (r.width <= 0 || r.height <= 0) return;
                var img = g as Image;
                var uv = img != null && img.sprite != null ? UnityEngine.Sprites.DataUtility.GetOuterUV(img.sprite) : new Vector4(0, 0, 1, 1);
                float ex = Mathf.Clamp(edge.x, 0, r.width * 0.5f), ey = Mathf.Clamp(edge.y, 0, r.height * 0.5f);
                float sy = Mathf.Abs(rt.localScale.y) < 1e-4f ? 1 : rt.localScale.y;
                float capL = (capY - rt.anchoredPosition.y) / sy;   // the cap line in the image's own units
                bool capped = cap < 1 && !float.IsInfinity(capL);
                bool ramp = rampU.y > rampU.x;
                float r0 = r.xMin + rampU.x * r.width, r1 = r.xMin + rampU.y * r.width;
                Line(xs, r.xMin, r.xMax, ex, ramp ? r0 : float.NaN, r1 - r0);
                Line(ys, r.yMin, r.yMax, ey, capped ? capL : float.NaN, capBlend);
                var c = g.color;
                vh.Clear();
                int nx = xs.Count, ny = ys.Count;
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        float x = xs[i], y = ys[j];
                        float fx = ex > 0 ? Mathf.Clamp01(Mathf.Min(x - r.xMin, r.xMax - x) / ex) : 1;
                        float fy = ey > 0 ? Mathf.Clamp01(Mathf.Min(y - r.yMin, r.yMax - y) / ey) : 1;
                        float a = capped ? Mathf.Lerp(Mathf.Min(c.a, cap), c.a, Mathf.Clamp01((y - capL) / Mathf.Max(1, capBlend))) : c.a;
                        if (ramp) a *= Mathf.Clamp01((x - r0) / Mathf.Max(1, r1 - r0));
                        var u = new Vector2(Mathf.LerpUnclamped(uv.x, uv.z, scroll + share * (x - r.xMin) / r.width), Mathf.Lerp(uv.y, uv.w, tall * (y - r.yMin) / r.height));
                        vh.AddVert(new Vector3(x, y), new Color(c.r, c.g, c.b, a * Mathf.Min(fx, fy)), u);
                    }
                for (int j = 0; j < ny - 1; j++)
                    for (int i = 0; i < nx - 1; i++)
                    {
                        int v = j * nx + i;
                        vh.AddTriangle(v, v + nx, v + nx + 1);
                        vh.AddTriangle(v, v + nx + 1, v + 1);
                    }
            }

            /// <summary>The grid lines along one axis: both borders, the feather insets, and the cap line and its blend end.</summary>
            static void Line(List<float> l, float lo, float hi, float e, float cut, float blend)
            {
                l.Clear(); l.Add(lo); l.Add(hi);
                if (e > 0) { l.Add(lo + e); l.Add(hi - e); }
                if (!float.IsNaN(cut)) { l.Add(cut); l.Add(cut + blend); }
                for (int i = 0; i < l.Count; i++) l[i] = Mathf.Clamp(l[i], lo, hi);
                l.Sort();
                for (int i = l.Count - 1; i > 0; i--) if (l[i] - l[i - 1] < 0.01f) l.RemoveAt(i);
            }
        }
    }
}
