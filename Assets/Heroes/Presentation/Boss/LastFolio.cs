using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Bosses
{
    /// <summary>
    /// The Last Folio: a huge bird of torn paper with a lit quill in its chest (docs/dusk-boss.md). The painted poses do the
    /// acting. Three attacks: it rakes one hero with its talons, beats its wings over the whole team, and lands Final
    /// Page on every hero whose page still lies open. The pages on the board are BoardFx.Pages.cs. Numbers are in LastFolioTuning.
    /// </summary>
    public sealed class LastFolio : BossView
    {
        static readonly Color Paper = HeroesPalette.Hex("#f3e6c8"), Ink = HeroesPalette.Hex("#140a22"), Violet = HeroesPalette.Hex("#a77be8");

        public override string BossName => "The Last Folio";
        static LastFolioTuning K => Tuning<LastFolioTuning>.I;

        HeroArtLibrary.Entry art; Image figure, artFlash, eyeGlow, chestGlow; Vector2 eyeAt, chestAt, headAt;
        float megaGlow, megaSeen = -9;

        protected override Vector2 HeadLocal => headAt;

        /// <summary>Body px from the body centre of a pixel of the standing figure.</summary>
        Vector2 At(Vector2 px) => new Vector2((px.x - K.image.x / 2) * K.artH / K.image.y, -Size / 2 + (K.feetRow - px.y) * K.artH / K.image.y);
        Vector2 Chest => BodyToPlay(TipOr(chestAt));

        protected override void Build()
        {
            var k = K; art = HeroArtLibrary.BossArt(BossName);
            eyeAt = At(k.eye); chestAt = At(k.chest); headAt = At(k.head);
            if (art != null && art.bg != null) BuildBg();
            Part("Aura", FxTex.Get(FxShape.Glow), new Vector2(0, 20), new Vector2(760, 660), null, FxMat.Add(1.3f), null, Fx.Hdr(pal.rim, k.auraAlpha));
            Part("Shadow", FxTex.Get(FxShape.Glow), new Vector2(0, -272), new Vector2(520, 90), null, FxMat.Alpha(), null, new Color(0, 0, 0, 0.7f));
            var hg = new GameObject("Painted", typeof(RectTransform));
            var holder = (RectTransform)hg.transform; holder.SetParent(body, false);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0f); holder.pivot = new Vector2(0.5f, 0f); holder.sizeDelta = Vector2.zero; holder.anchoredPosition = Vector2.zero;
            if (art != null && art.figure != null)
            {
                var size = new Vector2(k.artH * k.image.x / k.image.y, k.artH); var feet = new Vector2(0.5f, 1 - k.feetRow / k.image.y);
                figure = Part("Figure", art.figure, Vector2.zero, size, feet, null, holder);
                DazeVeil(figure);
                artFlash = Part("FigureFlash", art.figure, Vector2.zero, size, feet, FxMat.Silhouette(2f), holder, new Color(1, 1, 1, 0));
                Targets = new[] { figure.rectTransform };
            }
            chestGlow = Part("Quill", FxTex.Get(FxShape.Glow), chestAt, Vector2.one * k.chestGlow, null, FxMat.Add(1.8f), null, Fx.Hdr(Paper, 0));
            eyeGlow = Part("Eye", FxTex.Get(FxShape.Glow), eyeAt, k.eyeGlow, null, FxMat.Add(2.6f), null, Fx.Hdr(Paper, 0));
            if (figure != null) UsePoses(holder, new Vector2(0, -Size / 2), k.artH / k.image.y, figure, artFlash);
        }

        void BuildBg()
        {
            var k = K; var go = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(root, false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = k.bgSize; rt.anchoredPosition = k.bgOffset;
            var im = go.GetComponent<RawImage>(); im.raycastTarget = false; var tex = art.bg.texture; var tr = art.bg.textureRect; im.texture = tex; im.color = k.bgTint;
            float h = Mathf.Min(1, k.bgSize.y / (k.bgSize.x * tr.height / tr.width)), y0 = Mathf.Min(1 - k.bgBottomRow / k.image.y, 1 - h);
            im.uvRect = new Rect(tr.x / tex.width, (tr.y + y0 * tr.height) / tex.height, tr.width / tex.width, h * tr.height / tex.height);
            AddBackdropShade(rt);
        }

        /// <summary>The close-up as a band over the stage when Final Page starts to charge: it snaps open, pans a little and closes.</summary>
        void PlayCutin()
        {
            var k = K; var sp = art.cutin; var tex = sp.texture; var tr = sp.textureRect; float life = k.cutinTime.x, w = k.cutinBand.x, imgH = w * tr.height / tr.width;
            var grp = S.Group(FxLayer.CineFront, new Vector2(540, Centre.y + k.cutinBand.z), life, null, 0, true);
            var go = new GameObject("FolioCutin", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(grp.rt, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = Vector2.zero;
            var ri = go.GetComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
            Image Line(string name)
            {
                var e = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var ert = (RectTransform)e.transform;
                ert.SetParent(grp.rt, false); ert.anchorMin = ert.anchorMax = new Vector2(0.5f, 0.5f); ert.sizeDelta = Vector2.zero;
                var im = e.GetComponent<Image>(); im.sprite = FxTex.Get(FxShape.Square); im.material = FxMat.Add(2.4f); im.raycastTarget = false; im.color = new Color(1, 1, 1, 0); return im;
            }
            Image top = Line("top"), low = Line("bottom"), pop = Line("flash");
            grp.tick = (it, p) =>
            {
                float t = p * life, open = t < k.cutinTime.y ? Ease.OutCubic(t / k.cutinTime.y) : t > life - k.cutinTime.z ? 1 - Ease.InQuad((t - life + k.cutinTime.z) / k.cutinTime.z) : 1;
                float h = k.cutinBand.y * open, uw = k.cutinCrop.x, uh = h / imgH * uw, ux = k.cutinCrop.y - k.cutinCrop.z * p, uy = Mathf.Clamp(k.cutinEyeV - uh / 2, 0, 1 - uh);
                rt.sizeDelta = pop.rectTransform.sizeDelta = new Vector2(w, h);
                ri.uvRect = new Rect((tr.x + ux * tr.width) / tex.width, (tr.y + uy * tr.height) / tex.height, uw * tr.width / tex.width, uh * tr.height / tex.height);
                top.rectTransform.sizeDelta = low.rectTransform.sizeDelta = new Vector2(w, 6);
                top.rectTransform.anchoredPosition = new Vector2(0, h / 2 + 3); low.rectTransform.anchoredPosition = new Vector2(0, -h / 2 - 3);
                top.color = low.color = Fx.Hdr(Paper, open > 0.02f ? 0.9f : 0); pop.color = Fx.Hdr(Paper, 0.6f * (1 - Mathf.Clamp01(t / 0.12f)));
            };
        }

        protected override void TickParts(float dt)
        {
            if (figure == null) return;
            var up = new Vector2(0, Size / 2); float beat = Calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(time * (2.2f + 5 * megaGlow));
            artFlash.color = new Color(1, 1, 1, flash * 0.8f);
            chestGlow.enabled = !PoseMoved;   // raised for a blow it has the light of the poses (BossView.Poses), and in the others the quill is turned away
            chestGlow.color = Fx.Hdr(Paper, (K.chestLight.x + K.chestLight.y * megaGlow) * (0.7f + 0.3f * beat) * (1 - 0.8f * Daze));
            chestGlow.rectTransform.localScale = Vector3.one * (1 + 0.6f * megaGlow + 0.08f * beat);
            eyeGlow.rectTransform.anchoredPosition = EyeOr(eyeAt) + up; eyeGlow.color = Fx.Hdr(Paper, (0.7f + 0.3f * megaGlow) * LifeGlow * Lit * (1 - 0.8f * Daze));
            megaGlow = Mathf.MoveTowards(megaGlow, 0, dt * 0.6f);
        }

        public override void MegaCharge(float charge, float cracks)
        {
            if (time - megaSeen > 0.5f && art != null && art.cutin != null) PlayCutin();   // called every frame while it charges: a gap means a new one
            megaSeen = time; megaGlow = Mathf.Max(megaGlow, 0.3f + 0.7f * charge);
        }

        public override void OnMegaBreak() { megaGlow = 0; base.OnMegaBreak(); if (Fx.Flip(FxLayer.Impact, "flip-folio-burst", Chest, K.burstSize) == null) Scraps(FxLayer.Impact, Chest, 18, 160); else Scraps(FxLayer.Impact, Chest, 8, 160); }
        public override void Hit(double d, bool big, int c) { base.Hit(d, big, c); if (big) Scraps(FxLayer.Impact, BodyToPlay(chestAt), 6, 90); }
        protected override void PlainChips(PlainHitTuning k, Vector2 at, float share) => Scraps(FxLayer.Impact, at, Mathf.RoundToInt(PlainHitTuning.Of(k.ice, PlainSize) * share), 30);

        /// <summary>Torn paper thrown from a point: light, so it flutters instead of falling like stone.</summary>
        void Scraps(FxLayer layer, Vector2 at, int n, float radius)
        {
            if (n <= 0 || Calm) return;
            var b = Fx.Shards(Paper, Violet).Count(n); b.radius = radius; b.gravity = 700; b.speedMin = 180; b.speedMax = 620; b.lifeMin = 0.6f; b.lifeMax = 1.1f; b.noise = 60; b.sizeMin = 14; b.sizeMax = 34;
            if (FxArt.Usable("flip-folio-scrap")) { b.Flip("flip-folio-scrap", 1f); b.sizeMin = K.scrapSize.x; b.sizeMax = K.scrapSize.y; }
            Fx.Emit(layer, at, b);
        }

        // ------------------------------------------------------------------ attacks

        public override float Attack(string kind, int target, bool sweep, bool mega)
        {
            if (target < 0 || target > 4) target = 2;
            return kind == "mega" ? FinalPage() : kind == "sweep" ? WingBeat() : Rake(target);
        }

        /// <summary>It rears up and comes down on one hero: three cuts side by side, ivory over ink.</summary>
        float Rake(int target)
        {
            var k = K; float land = k.rakeTime.x + k.rakeTime.y; var at = HeroesFx.CardTop(HitSlot(target)); float side = at.x < 540 ? -1 : 1;
            Key(new BossPose { dy = 22, sy = 0.05f, rot = side * 2 }, k.rakeTime.x * 0.8f, k.rakeTime.x * 0.2f, 0.3f);
            Fx.Glow(FxLayer.Impact, Chest, Paper, 200, k.rakeTime.x, 1.6f, 0, 0.8f);
            if (Posed) Streak(at, land);
            // the painted cuts run from the top right to the bottom left, so they are turned over for a hero on the right
            var claw = Fx.Flip(FxLayer.Impact, "flip-folio-claw", at, k.clawSize, 0, null, 0, 1f, land - 0.04f, true, (it, g, p) => it.rt.localScale = new Vector3(-side, 1, 1));
            if (claw == null)
            {
                var dir = new Vector2(side * 0.45f, -1).normalized; var across = new Vector2(-dir.y, dir.x);
                for (int i = -1; i <= 1; i++)
                {
                    var mid = at + across * i * k.rake.z; float len = k.rake.x * (i == 0 ? 1 : 0.8f);
                    Gash(FxLayer.Impact, mid - dir * len / 2, mid + dir * len / 2, k.rake.y, Paper, new Color(Ink.r, Ink.g, Ink.b, 0.85f), 1.3f, land - 0.03f + 0.02f * (i + 1), 0.06f, 0.06f, 0.2f);
                }
            }
            S.After(land, () => { Land(at, 1); Scraps(FxLayer.Impact, at, k.rakeScraps, 60); }, true);
            return land;
        }

        /// <summary>It opens its wings and beats once: an arc of wind and a flight of torn feathers cross the row, hero by hero.</summary>
        float WingBeat()
        {
            var k = K; float land = k.gustLand, step = RowStep, foot = HeroesFx.CardFeet(0).y, y = foot + k.gustSpread.y * 0.5f, speed = (HeroesFx.Card(1).x - HeroesFx.Card(0).x) / Mathf.Max(0.01f, step);
            Key(new BossPose { dy = 26, sy = 0.06f, sx = -0.03f }, land * 0.6f, 0.04f, 0.1f);
            Key(new BossPose { dy = -14, sy = -0.05f, sx = 0.07f }, 0.06f, 0.12f, 0.35f, land * 0.75f);
            float from = Mathf.Max(0, land - (HeroesFx.Card(0).x + 60) / speed), life = 5 * step + 0.25f;
            bool painted = FxArt.Usable("flip-folio-gust");
            if (painted)
                Fx.Flip(FxLayer.Travel, "flip-folio-gust", new Vector2(-600, y), k.gustSize, life, null, 0, 1f, from, true, (it, g, p) => it.rt.anchoredPosition = new Vector2(RowX(from + it.age, land, step), y));
            else if (FxArt.Usable("flip-slash-arc"))
                Fx.Flip(FxLayer.Travel, "flip-slash-arc", new Vector2(-600, y), k.gustArc.x, life, new Color(Violet.r, Violet.g, Violet.b, k.gustArc.y), -90, 1.3f, from, true,
                    (it, g, p) => it.rt.anchoredPosition = new Vector2(RowX(from + it.age, land, step) - k.gustArc.x * 0.2f, y));
            for (int i = 0; i < (painted ? 0 : Calm ? 5 : (int)k.gust.x); i++)
            {
                float back = Random.value * k.gustSpread.x, up = (Random.value - 0.5f) * k.gustSpread.y, size = Mathf.Lerp(k.gust.y, k.gust.z, Random.value * Random.value), spin = Random.Range(-420f, 420f), ph = Random.value * 6.28f, turn = Random.value * 360; bool pale = i % 3 != 0;
                var col = pale ? Paper : Violet; bool behind = i % 2 == 0;
                var it0 = S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Shard), new Vector2(-600, y), new Vector2(size, size * 0.55f), new Color(col.r, col.g, col.b, 0), FxMat.Alpha(), life + back / speed, (it, p) =>
                {
                    it.rt.anchoredPosition = new Vector2(RowX(from + it.age, land, step) - back, y + up + (Calm ? 0 : 26 * Mathf.Sin(it.age * 9 + ph)));
                    it.rt.localRotation = Quaternion.Euler(0, 0, turn + (Calm ? 0 : spin * it.age)); it.rt.localScale = new Vector3(1, Calm ? 1 : Mathf.Lerp(0.35f, 1, Mathf.Abs(Mathf.Sin(it.age * 8 + ph))), 1);   // it flips over as it flies
                    it.img.color = new Color(col.r, col.g, col.b, Mathf.Clamp01(it.age / 0.05f) * Mathf.Clamp01((1 - p) / 0.15f));
                }, from, true);
                if (behind) Behind(it0);
            }
            bool led = false;
            for (int s = 0; s < 5; s++)
            {
                int slot = s; if (fx != null && fx.shown.hp[slot] <= 0) continue;   // the shown bar, so a hero this sweep fells still gets its hit
                bool lead = !led; led = true;
                S.After(land + step * s, () => { RowPush(slot); HeroGlow(HeroesFx.Card(slot), Violet, 260, 0.2f, 1.8f); if (lead) { S.HitStop(1); S.Shake(3, Vector2.right); } }, true);
            }
            return land;
        }

        /// <summary>The quill flares, and a line of ink runs from it to every hero whose page is open. All of them are struck at once.</summary>
        float FinalPage()
        {
            var k = K; float wind = k.pageTime.x, land = wind + k.pageTime.y; var from = Chest; megaGlow = 1;
            Key(new BossPose { dy = 34, sy = 0.08f }, wind * 0.9f, wind * 0.1f, 0.4f); Key(new BossPose { dy = -18, sy = -0.07f, sx = 0.05f }, 0.05f, 0.16f, 0.45f, wind);
            Fx.Dim(FxLayer.Back, Color.black, 0.6f, 1.2f, 0.25f, 0.3f, true);
            Fx.Glow(FxLayer.Impact, from, Paper, 460, wind + 0.1f, 2.6f, 0, 0.85f);
            if (Fx.Flip(FxLayer.Impact, "flip-folio-gather", from, k.gatherSize, wind * 24 / 20f, null, 0, 1f, 0, true) == null && !Calm) { var m = Fx.Motes(Paper, Violet).Count(28); m.inward = 460; m.lifeMin = m.lifeMax = wind; Fx.Emit(FxLayer.Impact, from, m); }
            bool led = false;
            for (int s = 0; s < 5; s++)
            {
                if ((AtkCols & 1 << s) == 0) continue;
                int slot = s; bool lead = !led; led = true; var at = HeroesFx.CardTop(slot);
                Gash(FxLayer.Travel, from, at, 96, Violet, new Color(Ink.r, Ink.g, Ink.b, 0.9f), 1.5f, wind, k.pageTime.y, 0.1f, 0.25f);
                Behind(Fx.Flip(FxLayer.Travel, "flip-ink-burst", at, k.pageInk, 0.6f, Violet, slot * 70, 1f, land, true));
                S.After(land, () => { if (lead) Land(at, 2); else HeroGlow(at, Violet, 420, 0.25f, 2.4f); Scraps(FxLayer.Impact, at, k.pageScraps, 70); }, true);
            }
            return land;
        }
    }
}
