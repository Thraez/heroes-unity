using System.Collections.Generic;
using System.Globalization;
using Heroes.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The boss plate of fight screen B (docs/mockups, b-heroes-on-stage): the stage line (element pill and run pill), the
    /// boss name and health as large outlined text over a framed crimson bar with 10% ticks and a pale ghost, the gold
    /// daze meter fed by the break value, a status row, the trait box on the left, the intent box on the right (which
    /// becomes the Rush box from layout D while a Rush runs) and the "Dazed" tag. Built from code under the play rect
    /// and drawn from state each frame; nothing here writes to the rules. Painted pieces from docs/ui-art-list.md are
    /// used through <see cref="UiArt"/> when present, with code-drawn stand-ins otherwise. Numbers: BossPlateTuning.
    /// </summary>
    public sealed partial class HeroesGame
    {
        RectTransform plRoot;
        // stage line
        RectTransform plElPill, plRunPill; Image plElFill, plElLine, plElGem, plRunFill, plRunLine; readonly Image[] plDia = new Image[Data.Bosses.Length], plDiaRim = new Image[Data.Bosses.Length];
        TextMeshProUGUI plElText, plElSmall, plRunText;
        // name and numbers
        TextMeshProUGUI plName, plHp, plHpMax; Said<(int, int)> saidLocks; bool plBarGold; static readonly string[] small = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" }; static string SmallNumber(int n) => n >= 0 && n < small.Length ? small[n] : n.ToString();
        // bar
        RectTransform plBar; Vector2 plBarRest; Bar plFill, plGhost; Image plFlash, plGhostImg;
        // daze meter
        RectTransform plDaze; RectTransform plDazeFill; RawImage plStripes; TextMeshProUGUI plDazeLabel; Image plDazeTrackLine;
        // status row, trait box, intent box, rush box, dazed tag
        RectTransform plStatus; readonly List<StatusPill> plPills = new List<StatusPill>(); readonly List<StatusTag> plTags = new List<StatusTag>(), plTagsShown = new List<StatusTag>(); bool plTagsBuilt;
        sealed class StatusPill { public RectTransform rt; public Image line, icon, barEdge, bar; public TextMeshProUGUI text; }
        struct StatusTag { public string text, icon; public int c; public bool ban; }
        RectTransform plTrait; Image plTraitIcon; TextMeshProUGUI plTraitTag, plTraitBody;
        RectTransform plIntent; Image plIntentFill, plIntentLine, plIntentIcon; TextMeshProUGUI plIntentTag; readonly Image[] plPips = new Image[8]; int plPipLast = -1, plPipAtk = -1, plPipNew; float plPipAt = -99f; float plIntentH = -1;
        RectTransform plRush, plRushPause; Image plRushFillRing; TextMeshProUGUI plRushSecs, plRushTitle, plRushText, plRushThen;
        RectTransform plDazedTag; Image plDazedIcon; TextMeshProUGUI plDazedText, plDazedSmall;
        readonly List<TMP_Text> plNeedOutline = new List<TMP_Text>();
        Game plGame; double plLastHp = -1, plRushFull, plRushLast; float plHitAge = 99f, plShakeAge = 99f, plShakeAmp, plFlashA, plRushStill;

        /// <summary>The daze meter track (the tutorial's break bar part).</summary>
        RectTransform PlateDazePart => plDaze;
        /// <summary>The intent box (the tutorial's next-attack part).</summary>
        /// <summary>Leaves the trait box out of this fight (a chapter fight that has not come to it).</summary>
        public bool HideTrait { get; set; }
        /// <summary>The place of a special level (ChapterFight.place): BossView hangs its painting behind the boss. Null or empty: the boss's own.</summary>
        public string Place { get; set; }
        /// <summary>A line lying over the fight, or null: a boss box it would cut across is hidden whole while it is there.</summary>
        public RectTransform BoxCover { get; set; }

        static readonly Vector3[] coverA = new Vector3[4], coverB = new Vector3[4];
        void PlateCover(RectTransform box)
        {
            bool under = false;
            if (BoxCover != null && BoxCover.gameObject.activeInHierarchy)
            {
                box.GetWorldCorners(coverA); BoxCover.GetWorldCorners(coverB);
                under = coverA[0].x < coverB[2].x && coverB[0].x < coverA[2].x && coverA[0].y < coverB[2].y && coverB[0].y < coverA[2].y;
            }
            if (!box.TryGetComponent<CanvasGroup>(out var g)) { if (!under) return; g = box.gameObject.AddComponent<CanvasGroup>(); g.blocksRaycasts = false; }
            g.alpha = under ? 0 : 1;   // only unseen, not switched off: the plate still measures itself by these boxes
        }

        /// <summary>The free space over the boss, play px: between the boxes that are showing, under the Daze row and over the cast note.</summary>
        public Rect BossGap()
        {
            var k = Tuning<BossPlateTuning>.I; var note = Tuning<HeroStageTuning>.I.noteRect; bool trait = plTrait != null && plTrait.gameObject.activeSelf; bool rush = plRush != null && plRush.gameObject.activeSelf;
            return Rect.MinMaxRect(trait ? k.traitPos.x + k.boxSize.x : k.traitPos.x, note.y + note.w, rush ? k.rushPos.x : k.intentPos.x, k.dazeRowY - k.dazeIconSize * 0.5f);
        }
        RectTransform PlateIntentPart => plIntent != null && plIntent.gameObject.activeSelf ? plIntent : plRush;

        // ------------------------------------------------------------------ build

        /// <summary>Builds the plate and hides the old in-bar boss bar (HeroesGame.cs builds it; it stays, unused).</summary>
        void PlateBuild()
        {
            var k = Tuning<BossPlateTuning>.I;
            plRoot = HNode(play, "BossPlate", 0, 0, W, H);
            if (bossBarRoot != null) bossBarRoot.gameObject.SetActive(false);
            if (bossHpText != null) bossHpText.enabled = false;

            // a dark shade down from the top so the white text reads over any painted backdrop (or the painted plate)
            var plateArt = UiArt.Get("ui-plate-boss");
            if (plateArt != null) PImg(plRoot, "PlateArt", 0, H - 220, W, 220, plateArt, Color.white);
            else PImg(plRoot, "Shade", 0, H - 290, W, 290, PlGrad("shade", new[] { new Color(0.03f, 0.04f, 0.08f, 0f), new Color(0.03f, 0.04f, 0.08f, 0.85f) }, true), Color.white);

            // stage line: element pill and run pill
            float sh = k.stageHeight;
            plElPill = HNode(plRoot, "ElementPill", k.stagePos.x, k.stagePos.y, 300, sh);
            plElFill = PPill(plElPill, "Fill", sh, Color.black, false);
            plElLine = PPill(plElPill, "Line", sh, Color.white, true);
            plElGem = PImg(plElPill, "Gem", 10, (sh - k.stageGemSize) / 2, k.stageGemSize, k.stageGemSize, null, Color.white);
            plElText = PText(plElPill, "Name", 0, 0, 300, sh, k.stageFont, TextAlignmentOptions.MidlineLeft, Color.white, true);
            plElText.characterSpacing = 6; plElText.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            plElSmall = PText(plElPill, "Weak", 0, 0, 300, sh, k.stageSmallFont, TextAlignmentOptions.MidlineLeft, Color.white, false);
            plRunPill = HNode(plRoot, "RunPill", 400, k.stagePos.y, 260, sh);
            plRunFill = PPill(plRunPill, "Fill", sh, k.runPillFill, false);
            plRunLine = PPill(plRunPill, "Line", sh, k.goldLine, true);
            plRunText = PText(plRunPill, "Run", 14, 0, 260, sh, k.stageFont, TextAlignmentOptions.MidlineLeft, k.gold, true);
            plRunText.characterSpacing = 6; plRunText.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            for (int i = 0; i < plDia.Length; i++)
            {
                plDia[i] = PImg(plRunPill, "Dia" + i, 0, sh / 2, k.diamondSize, k.diamondSize, PlRound(2, 0), k.gold);
                plDiaRim[i] = PImg(plRunPill, "DiaRim" + i, 0, sh / 2, k.diamondSize, k.diamondSize, PlRound(2, 2), k.gold);
                foreach (var d in new[] { plDia[i], plDiaRim[i] }) { var r = d.rectTransform; r.pivot = new Vector2(0.5f, 0.5f); r.localRotation = Quaternion.Euler(0, 0, 45); }
            }

            // name and health numbers
            plName = PText(plRoot, "BossName", k.namePos.x, k.namePos.y, 820, 60, k.nameFont, TextAlignmentOptions.BottomLeft, Color.white, true);
            plName.fontStyle = FontStyles.Bold;
            plHpMax = PText(plRoot, "BossHpMax", 0, k.namePos.y, 260, 60, k.hpSmallFont, TextAlignmentOptions.BottomRight, k.hpSmallColour, true);
            plHp = PText(plRoot, "BossHpNow", 0, k.namePos.y, 260, 60, k.hpFont, TextAlignmentOptions.BottomRight, Color.white, true);
            plHp.fontStyle = FontStyles.Bold;
            // fixed sizes: auto size shrank the numbers (hpFont 38, hpSmallFont 28 apply as written)
            foreach (var t in new[] { plName, plHp, plHpMax }) t.enableAutoSizing = false;

            // health bar: dark back, pale ghost, crimson fill with a shine, ticks every 10%, frame and gold rim
            Vector2 bp = k.barPos, bs = k.barSize; float ft = k.barFrameThick;
            plBar = HNode(plRoot, "BossBar", bp.x, bp.y, bs.x, bs.y); plBarRest = plBar.anchoredPosition;
            PImg(plBar, "Back", 0, 0, bs.x, bs.y, PlRound(8, 0), k.barBack);
            var inner = HNode(plBar, "Inner", ft, ft, bs.x - 2 * ft, bs.y - 2 * ft); inner.gameObject.AddComponent<RectMask2D>();
            float iw = bs.x - 2 * ft, ih = bs.y - 2 * ft;
            plGhost = MakeBar(inner, "Ghost", 0, 0, iw, ih, new Color(0, 0, 0, 0), k.barGhost);
            plGhostImg = plGhost.fill.GetComponent<Image>();
            plFill = MakeBar(inner, "Fill", 0, 0, iw, ih, new Color(0, 0, 0, 0), Color.white);
            plFill.fill.parent.GetComponent<Image>().enabled = false; plGhost.fill.parent.GetComponent<Image>().enabled = false;
            var fi = plFill.fill.GetComponent<Image>(); fi.sprite = PlGrad("bar", new[] { k.barBottom, k.barMid, k.barTop }, true);
            var shine = HBox(plFill.fill, "Shine", 0, 0, 0, 0, k.barShine); shine.anchorMin = new Vector2(0, 1); shine.anchorMax = new Vector2(1, 1); shine.pivot = new Vector2(0.5f, 1);
            shine.offsetMin = new Vector2(2, -ih * 0.32f); shine.offsetMax = new Vector2(-2, -3);
            plFlash = HBox(plFill.fill, "Flash", 0, 0, 0, 0, new Color(1, 1, 1, 0)).GetComponent<Image>();
            var flr = plFlash.rectTransform; flr.anchorMin = Vector2.zero; flr.anchorMax = Vector2.one; flr.offsetMin = flr.offsetMax = Vector2.zero;
            for (int i = 1; i < 10; i++) HBox(inner, "Tick" + i, iw * i / 10f - k.barTickWidth * 0.5f, 0, k.barTickWidth, ih, k.barTick);
            var frameArt = UiArt.Get("ui-bar-frame", 24);
            if (frameArt != null) PImg(plBar, "FrameArt", -8, -8, bs.x + 16, bs.y + 16, frameArt, Color.white);
            else
            {
                PImg(plBar, "Frame", 0, 0, bs.x, bs.y, PlRound(8, Mathf.RoundToInt(ft)), k.barFrame);
                PImg(plBar, "Rim", -k.barRimThick, -k.barRimThick, bs.x + 2 * k.barRimThick, bs.y + 2 * k.barRimThick, PlRound(10, Mathf.RoundToInt(k.barRimThick)), k.barRim);
            }

            // daze meter: spiral, gold track, label
            float dh = k.dazeTrackHeight;
            plDaze = HNode(plRoot, "DazeMeter", k.dazeTrackX, k.dazeRowY, k.dazeTrackWidth, dh);
            var spiral = UiArt.Get("ui-spiral");
            PImg(plRoot, "DazeIcon", k.stagePos.x, k.dazeRowY + dh / 2 - k.dazeIconSize / 2, k.dazeIconSize, k.dazeIconSize, spiral != null ? spiral : PlIcon("spiral"), Color.white);
            PImg(plDaze, "Back", 0, 0, k.dazeTrackWidth, dh, PlRound(9, 0), k.dazeTrackBack);
            var dIn = HNode(plDaze, "Inner", 2, 2, k.dazeTrackWidth - 4, dh - 4); dIn.gameObject.AddComponent<RectMask2D>();
            var df = PImg(dIn, "Fill", 0, 0, k.dazeTrackWidth - 4, dh - 4, PlGrad("daze", new[] { k.dazeLow, k.dazeHigh, k.dazeHigh, k.dazeHigh, k.dazeTip }, false), Color.white);
            plDazeFill = df.rectTransform; plDazeFill.anchorMin = Vector2.zero; plDazeFill.anchorMax = new Vector2(0, 1); plDazeFill.offsetMin = plDazeFill.offsetMax = Vector2.zero;
            var sgo = new GameObject("Stripes", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var srt = (RectTransform)sgo.transform; srt.SetParent(dIn, false); srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = srt.offsetMax = Vector2.zero;
            plStripes = sgo.GetComponent<RawImage>(); plStripes.texture = PlStripeTex(k.dazeStripeA, k.dazeStripeB); plStripes.raycastTarget = false;
            plDazeTrackLine = PImg(plDaze, "Line", 0, 0, k.dazeTrackWidth, dh, PlRound(9, 2), k.dazeTrackLine);
            plDazeLabel = PText(plRoot, "DazeLabel", k.dazeTrackX + k.dazeTrackWidth, k.dazeRowY - 10, W - 36 - k.dazeTrackX - k.dazeTrackWidth, dh + 20, k.dazeFont, TextAlignmentOptions.MidlineRight, k.sun, true);

            // status row
            plStatus = HNode(plRoot, "BossStatus", k.statusPos.x + k.statusSize.x * 0.5f, k.statusPos.y, 0, k.statusSize.y);
            plPills.Clear(); plTagsBuilt = false;

            // trait box (left)
            Vector2 bz = k.boxSize; float pad = 14, ic = k.boxIconSize;
            plTrait = HNode(plRoot, "TraitBox", k.traitPos.x, k.traitPos.y, bz.x, bz.y);
            PPanel(plTrait, bz, k.boxFill, k.boxLine, out _, out _);
            plTraitIcon = PImg(plTrait, "Icon", 12, bz.y - pad - ic, ic, ic, null, Color.white);
            plTraitTag = PText(plTrait, "Tag", 68, bz.y - 12 - 30, bz.x - 68 - pad, 30, k.boxTagFont, TextAlignmentOptions.MidlineLeft, k.traitTag, false);
            plTraitTag.fontStyle = FontStyles.Bold | FontStyles.UpperCase; plTraitTag.characterSpacing = 4;
            plTraitBody = PText(plTrait, "Body", 68, 10, bz.x - 68 - pad, bz.y - 12 - 30 - 12, k.boxBodyFont, TextAlignmentOptions.TopLeft, k.boxBody, false);
            plTraitBody.textWrappingMode = TextWrappingModes.Normal; plTraitBody.enableAutoSizing = true; plTraitBody.fontSizeMin = k.boxBodyFontMin; plTraitBody.fontSizeMax = k.boxBodyFont;
            plTraitBody.lineSpacing = -8;

            // intent box (right): icon, kind tag, the next-attack line, move pips
            plIntent = HNode(plRoot, "IntentBox", k.intentPos.x, k.intentPos.y, bz.x, bz.y);
            PPanel(plIntent, bz, k.intentFill, k.intentLine, out plIntentFill, out plIntentLine);
            plIntentIcon = PImg(plIntent, "Icon", 12, bz.y - pad - ic, ic, ic, null, Color.white);
            plIntentTag = PText(plIntent, "Tag", 68, bz.y - 12 - 30, bz.x - 68 - pad, 30, k.boxTagFont, TextAlignmentOptions.MidlineLeft, k.intentTag, false);
            plIntentTag.fontStyle = FontStyles.Bold | FontStyles.UpperCase; plIntentTag.characterSpacing = 4;
            plIntentTag.enableAutoSizing = true; plIntentTag.fontSizeMin = 28; plIntentTag.fontSizeMax = Mathf.Max(28, k.boxTagFont); plIntentTag.characterSpacing = 2;
            for (int i = 0; i < plPips.Length; i++)
            {
                plPips[i] = PImg(plIntent, "Pip" + i, 68 + i * (k.pipSize + 6), 12, k.pipSize, k.pipSize, FxTexDot(), k.pipOff);
                plPips[i].gameObject.SetActive(false);
            }
            // the existing next-attack text moves in (StunSig finds it by the name "BossLine")
            var lrt = bossLine.rectTransform; lrt.SetParent(plIntent, false);
            lrt.anchorMin = lrt.anchorMax = Vector2.zero; lrt.pivot = Vector2.zero;
            lrt.anchoredPosition = new Vector2(68, pad); lrt.sizeDelta = new Vector2(bz.x - 68 - pad, bz.y - 12 - 30 - 6 - pad);   // right of the icon, as the trait box
            bossLine.alignment = TextAlignmentOptions.TopLeft; bossLine.textWrappingMode = TextWrappingModes.Normal;
            // a fixed size, so the box can be measured to fit its text (PlateIntentLayout)
            bossLine.enableAutoSizing = false; bossLine.fontSize = Mathf.Max(k.boxBodyFontMin, k.boxBodyFont); bossLine.lineSpacing = -8;
            hLinePill = plIntent;

            // rush box: compact, in the intent box's place at the top right (above the heroes' raised props), a gold
            // countdown ring with the seconds, and three short rows: the title, "Free swaps", and the attack that comes after.
            // PlateToFront moves it in front of the heroes once they are built.
            Vector2 rz = k.rushSize;
            plRush = HNode(plRoot, "RushBox", k.rushPos.x, k.rushPos.y, rz.x, rz.y);
            PPanel(plRush, rz, k.rushFill, k.rushLine, out _, out _);
            float rr = Mathf.Min(k.rushRingSize, rz.y - 8), ry = (rz.y - rr) / 2;
            var ringFace = UiArt.Get("ui-rush-ring");
            if (ringFace != null) PImg(plRush, "RingFace", 14, ry, rr, rr, ringFace, Color.white);
            // the painted face has an opaque dark centre inside its gold frame (about 64% of its width): the track and the
            // sweep go on top of that centre, not on the frame
            float si = ringFace != null ? rr * 0.17f : 0f, sr = rr - 2 * si;
            PImg(plRush, "RingTrack", 14 + si, ry + si, sr, sr, PlRing(k.rushRingThick / sr), k.rushTrack);
            plRushFillRing = PImg(plRush, "RingFill", 14 + si, ry + si, sr, sr, PlRing(k.rushRingThick / sr), k.rushLine);
            plRushFillRing.type = Image.Type.Filled; plRushFillRing.fillMethod = Image.FillMethod.Radial360; plRushFillRing.fillOrigin = (int)Image.Origin360.Top; plRushFillRing.fillClockwise = false;
            plRushSecs = PText(plRush, "Secs", 14, ry, rr, rr, k.rushSecsFont, TextAlignmentOptions.Center, Color.white, true); plRushSecs.fontStyle = FontStyles.Bold;
            // the pause mark: two drawn bars low in the ring (a font glyph may be missing from the TMP font)
            plRushPause = HNode(plRush, "PauseMark", 14 + rr / 2 - 10, ry + rr * 0.16f, 20, 20);
            HBox(plRushPause, "BarL", 0, 0, 7, 20, Color.white); HBox(plRushPause, "BarR", 13, 0, 7, 20, Color.white);
            plRushPause.gameObject.SetActive(false);
            float tx = 14 + rr + 12, tw = rz.x - tx - 12, lh = Mathf.Max(k.rushTextFont, 1f) * 1.2f, th0 = k.rushTitleFont * 1.2f;
            float gap = Mathf.Max(0, (rz.y - th0 - 2 * lh) / 4f);
            plRushTitle = PText(plRush, "Title", tx, rz.y - gap - th0, tw, th0, k.rushTitleFont, TextAlignmentOptions.MidlineLeft, k.rushTitle, false);
            plRushTitle.fontStyle = FontStyles.Bold;
            plRushText = PText(plRush, "Text", tx, gap * 2 + lh, tw, lh, k.rushTextFont, TextAlignmentOptions.MidlineLeft, k.rushText, false);
            plRushThen = PText(plRush, "Then", tx, gap, tw, lh, k.rushTextFont, TextAlignmentOptions.MidlineLeft, k.sun, false);
            plRush.gameObject.SetActive(false);

            // dazed tag: spiral, DAZED, moves and multiplier
            float th = k.dazedTagHeight;
            plDazedTag = HNode(plRoot, "DazedTag", k.dazedTagCentre.x - 200, k.dazedTagCentre.y - th / 2, 400, th);
            PPill(plDazedTag, "Fill", th, k.dazedTagFill, false);
            PPill(plDazedTag, "Line", th, k.sun, true, 3);
            var eye = UiArt.Get("icon-dazed");   // the same eye the DAZED stamp wears
            plDazedIcon = PImg(plDazedTag, "Icon", 18, (th - 42) / 2, 42, 42, eye != null ? eye : PlIcon("dazed"), k.sun);
            plDazedText = PText(plDazedTag, "Dazed", 70, 0, 200, th, k.dazedTagFont, TextAlignmentOptions.MidlineLeft, k.dazedTagText, true);
            plDazedText.fontStyle = FontStyles.Bold | FontStyles.UpperCase; plDazedText.characterSpacing = 6; plDazedText.text = "Dazed";
            plDazedSmall = PText(plDazedTag, "Small", 200, 0, 220, th, k.dazedTagSmallFont, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.95f, 0.79f), false);
            plDazedTag.gameObject.SetActive(false);

            // the cast note moves up, off the hero figures
            if (hNoteBox != null) hNoteBox.anchoredPosition = k.notePos;
            plRoot.SetAsLastSibling();
        }

        /// <summary>
        /// Moves the Rush box and the cast note onto a layer in front of the hero figures (built after the plate), so a raised
        /// fist, shell or ribbon never covers their text. Called once the heroes are built; the banner and the end screens are
        /// built later, so they stay in front of it.
        /// </summary>
        void PlateToFront()
        {
            var front = HNode(play, "BossPlateFront", 0, 0, W, H);
            if (plRush != null) plRush.SetParent(front, false);
            if (hNoteBox != null) hNoteBox.SetParent(front, false);
        }

        // ------------------------------------------------------------------ per frame

        Said<int> saidEl, saidWeak, saidMax, saidHp; Said<(bool, int, int)> saidRun, saidDaze;
        static readonly WordBook iconNames = new WordBook(key => "icon-" + key);

        /// <summary>Stage line, name, numbers, bar and its hit feel, daze meter, status row, trait box and dazed tag.</summary>
        void PlateRefresh(bool same, Shown sh, BossDef D)
        {
            var k = Tuning<BossPlateTuning>.I; var b = g.boss; var lab = g.lab;
            if (!ReferenceEquals(g, plGame)) { plGame = g; plRushFull = 0; plRushLast = 0; plLastHp = -1; plPipLast = plPipAtk = -1; plPipNew = 0; }   // a new fight: no carry-over
            for (int i = plNeedOutline.Count - 1; i >= 0; i--) if (TextOutline(plNeedOutline[i], k.textOutline, Color.black)) plNeedOutline.RemoveAt(i);
            if (k.hideOldStatus && status != null && status.enabled) status.enabled = false;

            // stage line
            var cd = Data.Cols[Mathf.Clamp(D.El, 0, 4)]; var ec = HHex(cd.Col);
            float sh0 = k.stageHeight, x = 10;
            plElGem.sprite = HudShape(D.El); plElGem.color = ec;
            x += k.stageGemSize + 8;
            if (saidEl.New(D.El)) saidEl.text = cd.Name + " boss"; plElText.text = saidEl.text; plElText.color = Color.Lerp(ec, Color.white, 0.55f);
            float w1 = plElText.GetPreferredValues(plElText.text).x;
            plElText.rectTransform.anchoredPosition = new Vector2(x, 0); plElText.rectTransform.sizeDelta = new Vector2(w1 + 4, sh0);
            x += w1;
            int weak = -1; for (int c = 0; c < 5; c++) if (Data.ElBeats[c] == D.El && c != D.El) { weak = c; break; }
            bool showWeak = lab.elements && weak >= 0;
            plElSmall.gameObject.SetActive(showWeak);
            if (showWeak)
            {
                x += 10;
                if (saidWeak.New(weak)) saidWeak.text = "weak to " + Data.Cols[weak].Name; plElSmall.text = saidWeak.text; plElSmall.color = Color.Lerp(ec, Color.white, 0.4f);
                float w2 = plElSmall.GetPreferredValues(plElSmall.text).x;
                plElSmall.rectTransform.anchoredPosition = new Vector2(x, 0); plElSmall.rectTransform.sizeDelta = new Vector2(w2 + 4, sh0);
                x += w2;
            }
            x += 16;
            plElPill.sizeDelta = new Vector2(x, sh0);
            plElFill.color = PillArt ? ArtTint(ec) : new Color(Mathf.Lerp(ec.r, 0, k.stagePillDark), Mathf.Lerp(ec.g, 0, k.stagePillDark), Mathf.Lerp(ec.b, 0, k.stagePillDark), k.stagePillAlpha);
            plElLine.color = new Color(ec.r, ec.g, ec.b, k.stageBorderAlpha);
            plRunPill.anchoredPosition = new Vector2(k.stagePos.x + x + k.stageGap, k.stagePos.y);
            if (saidRun.New((g.single, sh.stage, g.fights.Length))) saidRun.text = g.single ? "Single fight" : "Boss " + (sh.stage + 1) + " of " + g.fights.Length;
            plRunText.text = saidRun.text;
            float rw = plRunText.GetPreferredValues(plRunText.text).x;
            plRunText.rectTransform.sizeDelta = new Vector2(rw + 4, sh0);
            float rx = 14 + rw;
            for (int i = 0; i < plDia.Length; i++)
            {
                bool on = !g.single && i < g.fights.Length;
                plDia[i].gameObject.SetActive(on && i <= sh.stage); plDiaRim[i].gameObject.SetActive(on);
                if (on) { var p = new Vector2(rx + 14 + i * (k.diamondSize + 10), sh0 / 2); plDia[i].rectTransform.anchoredPosition = p; plDiaRim[i].rectTransform.anchoredPosition = p; }
            }
            if (!g.single) rx += 14 + g.fights.Length * (k.diamondSize + 10) - 4;
            plRunPill.sizeDelta = new Vector2(rx + 14, sh0);

            // name and numbers: the big current health and a small max, right-aligned left of the pause button
            double max = sh.bossMax > 0 ? sh.bossMax : b.Max;
            plName.text = D.Name;
            int hpMax = Mathf.RoundToInt((float)max), hpNow = Mathf.CeilToInt((float)System.Math.Max(0, sh.bossHp));
            if (saidMax.New(hpMax)) saidMax.text = " / " + hpMax.ToString("N0", CultureInfo.InvariantCulture);
            if (saidHp.New(hpNow)) saidHp.text = hpNow.ToString("N0", CultureInfo.InvariantCulture);
            plHpMax.text = saidMax.text; plHp.text = saidHp.text; var door = g.vault;
            plElPill.gameObject.SetActive(door == null); plRunPill.gameObject.SetActive(door == null);   // a door has no element, and nobody stands behind it
            if (door != null) { if (saidLocks.New((door.Got, door.Keys))) saidLocks.text = " / " + door.Keys + " locks"; plHp.text = SmallNumber(door.Got); plHpMax.text = saidLocks.text; }
            float mw = plHpMax.GetPreferredValues(plHpMax.text).x;
            plHpMax.rectTransform.anchoredPosition = new Vector2(k.hpRight - 260, k.namePos.y);
            plHp.rectTransform.anchoredPosition = new Vector2(k.hpRight - mw - 260, k.namePos.y);

            // bar and its feel
            if (door != null) { float full = (door.Got + (door.Got >= door.Keys ? 0 : 1 - door.Area.Count / (float)(Data.VaultSide * Data.VaultSide))) / door.Keys; plFill.Set(full); plGhost.Set(0); }   // the bar fills towards the last lock
            else { plFill.Set(sh.bossHp / max); plGhost.Set(sh.bossGhost / max); }
            if (plBarGold != (door != null)) { plBarGold = door != null; plFill.fill.GetComponent<Image>().sprite = plBarGold ? PlGrad("bargold", new[] { new Color(0.62f, 0.36f, 0.08f), new Color(0.95f, 0.66f, 0.2f), new Color(1f, 0.88f, 0.5f) }, true) : PlGrad("bar", new[] { k.barBottom, k.barMid, k.barTop }, true); }
            PlateBarFeel(same, door != null ? max : sh.bossHp, max);

            // daze meter (the Break meter switch), full and striped while dazed
            bool brk = lab.@break && door == null, dazed = g.vuln > 0;   // Boss counter dazes too, with no meter
            plDaze.gameObject.SetActive(brk); plDazeLabel.gameObject.SetActive(brk);
            var icon = plRoot.Find("DazeIcon"); if (icon != null) icon.gameObject.SetActive(brk);
            if (brk)
            {
                float f = dazed ? 1f : (float)(b.BrkMax > 0 ? b.Brk / b.BrkMax : 0);
                plDazeFill.anchorMax = new Vector2(Mathf.Clamp01(f), 1);
                plStripes.gameObject.SetActive(dazed);
                if (dazed)
                {
                    float sx = ReducedMotion ? 0 : -hudClock * k.dazeStripeSpeed / 64f;
                    plStripes.uvRect = new Rect(sx, 0, k.dazeTrackWidth / 32f, 1);
                }
                plDazeTrackLine.color = dazed ? k.sun : k.dazeTrackLine;
                int dazeN = dazed ? DazedMoves() : Mathf.FloorToInt(f * 100);
                if (saidDaze.New((dazed, dazeN, 0))) saidDaze.text = dazed ? "DAZED <size=100%><color=#c9c2b3>" + dazeN + (dazeN == 1 ? " move" : " moves") + "</color></size>"
                                         : "DAZE <size=100%><color=#c9c2b3>" + dazeN + "%</color></size>";
                plDazeLabel.text = saidDaze.text;
            }

            // status row: marked, burning, gem ban, forge (the old tags; "open" is the dazed tag now)
            plTags.Clear();
            void Add(string text, int c, bool ban = false, string icon = null) => plTags.Add(new StatusTag { text = text, c = Mathf.Clamp(c, 0, 4), ban = ban, icon = icon });
            // how near a charging mega is to breaking (its name and wait are in the attack box)
            int marks = Rules.MarksLeft(g); bool roots = Rules.RootsOn(g.lab, b.D);
            if (door != null) { int n = door.Area.Count; if (n > 0) Add("Clear " + n + (n == 1 ? " gold square" : " gold squares"), 3, false, "lock"); if (door.Glass.Count > 0) Add("Blue: +" + door.Extra + " moves", 1); }
            else if (Rules.SpreadOn(g.lab, b.D)) { if (b.Kind == "mega" || Rules.EmberCount(g) > 0) Add((b.D.Mega.Name ?? "Mega") + ": " + (int)JsMath.Round(Rules.EmberShare(g) * 100) + "%", 0, false, "mega"); }   // Lab 'spread': the live share
            else if (marks > 0) Add("Clear " + marks + (roots ? marks == 1 ? " root" : " roots" : marks == 1 ? " marked square" : " marked squares"), 0, false, "mega");
            else if (Rules.SwarmOut(g)) { int away = Rules.Steps(b.Swarm, b.Well); Add("Swarm: " + away + (away == 1 ? " step" : " steps") + " from the water", 1, false, "mega"); }   // Lab 'lure'
            else if (Rules.CurtainsUp(g)) { int inside = Rules.HeroesBehind(g); Add(inside + (inside == 1 ? " hero" : " heroes") + " in the dark", 4, false, "mega"); }   // Lab 'curtain'
            else if (Rules.PagesOut(g)) { int n = b.Pages.Count; Add(n + (n == 1 ? " page" : " pages") + " left", 4, false, "mega"); }   // Lab 'names'
            else if (Rules.WallUp(g)) { int ice = b.MegaNeed - (int)b.Mdmg; Add("Ice wall: " + ice + (ice == 1 ? " layer left" : " layers left"), 1, false, "frost"); }   // Lab 'icewall'
            else if (b.Kind == "mega" && !b.Broken && b.MegaNeed > 0) Add("Break it: " + Mathf.Clamp(Mathf.FloorToInt((float)(b.Mdmg / b.MegaNeed * 100)), 0, 100) + "%", 0, false, "mega");
            // its anger: a warning for the last five calm moves, then how much harder it hits for it
            int calm = Data.RageAfter + 1 - Rules.BossMoves(g);
            if (door != null) { }
            else if (calm <= 0) Add("Angry: hits +" + Mathf.RoundToInt((Mathf.Pow((float)Data.RageGrow, 1 - calm) - 1) * 100) + "%", 0, false, "strike");
            else if (calm <= 5) Add("Angry in " + calm + (calm == 1 ? " move" : " moves"), 0, false, "strike");
            if (g.hex > 0) Add("Marked " + g.hex + (g.hex > 1 ? " moves" : " move"), 4);
            if (g.burns.Count > 0) Add(Abilities.Ramps.BurnTag(g), 0);
            if (g.ban != null) Add(g.ban.Left <= 0 ? "last swap" : g.ban.Left + (g.ban.Left == 1 ? " swap" : " swaps"), g.ban.C, true);   // the crossed-out gem says which one
            if (g.forge && g.rush > 0) Add("Forge +50%", 3);
            // surge and swell counts, and the Sunspot (its gem is lit on the board, so the pill leaves out where it is)
            Abilities.Ramps.Tags(g, (text, c) => Add(text.Replace(" on the middle gem", ""), c));
            PlateStatus(k);

            // trait box
            // while dazed in a Rush the dazed tag takes the trait box's place (the Rush box and the hero heads fill the usual spot)
            bool tagRush = dazed && same && !g.over && g.rush > 0;
            bool traitOn = same && !g.over && !tagRush && !HideTrait; PlateCover(plTrait); PlateCover(plIntent);
            plTrait.gameObject.SetActive(traitOn);
            if (traitOn)
            {
                var t = PlateTrait(D, out string key);
                plTraitTag.text = t.Key; plTraitBody.text = t.Value;
                var art = UiArt.Get(iconNames[key]);
                plTraitIcon.sprite = art != null ? art : PlIcon(key);
                plTraitIcon.color = art != null ? k.traitTag : Color.white;
            }

            // dazed tag over the boss
            bool tagOn = dazed && same && !g.over && !(Director != null && Director.Boss != null && Director.Boss.TagWaits);
            plDazedTag.gameObject.SetActive(tagOn);
            if (tagOn)
            {
                int n = DazedMoves();
                plDazedSmall.text = n + (n == 1 ? " move" : " moves") + ", hits x" + Num(Data.BrkVuln);
                float a = plDazedText.GetPreferredValues(plDazedText.text).x, s2 = plDazedSmall.GetPreferredValues(plDazedSmall.text).x;
                plDazedText.rectTransform.sizeDelta = new Vector2(a + 4, k.dazedTagHeight);
                plDazedSmall.rectTransform.anchoredPosition = new Vector2(70 + a + 12, 0); plDazedSmall.rectTransform.sizeDelta = new Vector2(s2 + 4, k.dazedTagHeight);
                float tw = 70 + a + 12 + s2 + 22;
                plDazedTag.sizeDelta = new Vector2(tw, k.dazedTagHeight);
                float pop = ReducedMotion ? 1f : 1f + 0.03f * Mathf.Sin(hudClock * 3f);
                plDazedTag.pivot = new Vector2(0.5f, 0.5f);
                plDazedTag.anchoredPosition = g.rush > 0 ? new Vector2(Mathf.Max(k.dazedTagCentreRush.x, 36 + tw * 0.5f), k.dazedTagCentreRush.y) : k.dazedTagCentre; plDazedTag.localScale = new Vector3(pop, pop, 1);
            }
        }

        /// <summary>
        /// Draws the status tags as dark pills in one centred row, each with its gem's picture, and the crossed-out gem for a
        /// ban (icon-ban-dusk for Wren's own, any other colour as that gem with a bar across). Rebuilt only when a tag changed.
        /// </summary>
        void PlateStatus(BossPlateTuning k)
        {
            bool same = plTagsShown.Count == plTags.Count && plTagsBuilt;
            for (int i = 0; same && i < plTags.Count; i++) { var a = plTags[i]; var o = plTagsShown[i]; same = a.c == o.c && a.ban == o.ban && a.text == o.text; }
            if (same) return;
            plTagsBuilt = true; plTagsShown.Clear(); plTagsShown.AddRange(plTags);
            float h = k.statusSize.y, ic = k.statusGeom.x, pad = k.statusGeom.y, gap = k.statusGeom.z;
            while (plPills.Count < plTags.Count)
            {
                var p = new StatusPill { rt = HNode(plStatus, "Pill" + plPills.Count, 0, 0, 100, h) };
                PPill(p.rt, "Fill", h, k.statusFill, false);
                // the painted pill is see-through in places: a solid dark one under it keeps the words off the boss's head
                if (PillArt) PPill(p.rt, "Under", h, k.statusFill, true, h).transform.SetAsFirstSibling();
                p.line = PPill(p.rt, "Line", h, Color.white, true);
                p.icon = PImg(p.rt, "Icon", pad - 4, (h - ic) / 2, ic, ic, null, Color.white);
                Image Bar(string name, float thick, Color c)
                {
                    var im = PImg(p.icon.transform, name, 0, 0, ic * 1.2f, thick, null, c); var r = im.rectTransform;
                    r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero; r.localRotation = Quaternion.Euler(0, 0, 45);
                    return im;
                }
                p.barEdge = Bar("BarEdge", 9, new Color(k.statusFill.r, k.statusFill.g, k.statusFill.b, 1f)); p.bar = Bar("Bar", 5, k.statusBar);
                p.text = PText(p.rt, "Text", 0, 0, 100, h, k.statusFont, TextAlignmentOptions.MidlineLeft, Color.white, true);
                p.text.fontStyle = FontStyles.Bold;
                plPills.Add(p);
            }
            float x = 0;
            for (int i = 0; i < plPills.Count; i++)
            {
                var p = plPills[i]; bool on = i < plTags.Count; p.rt.gameObject.SetActive(on); if (!on) continue;
                var t = plTags[i]; var col = HHex(Data.Cols[t.c].Col);
                var art = t.icon != null ? UiArt.Get("icon-" + t.icon) : t.ban && t.c == 4 ? UiArt.Get("icon-ban-dusk") : null; var gem = t.icon != null ? PlIcon(t.icon) : BoardLook.Gem(t.c, 0);
                p.icon.sprite = art != null ? art : gem != null ? gem : HudShape(t.c);
                p.icon.color = art != null || gem == null ? col : t.ban ? new Color(0.75f, 0.75f, 0.75f, 1f) : Color.white;
                p.bar.gameObject.SetActive(t.ban && art == null); p.barEdge.gameObject.SetActive(t.ban && art == null);
                p.line.color = new Color(col.r, col.g, col.b, 0.75f);
                p.text.text = t.text; p.text.color = Color.Lerp(col, Color.white, 0.45f);
                float tx = pad - 4 + ic + 8, tw = Mathf.Ceil(p.text.GetPreferredValues(t.text).x);
                p.text.rectTransform.anchoredPosition = new Vector2(tx, 0); p.text.rectTransform.sizeDelta = new Vector2(tw + 4, h);
                float w = tx + tw + pad;
                p.rt.anchoredPosition = new Vector2(x, 0); p.rt.sizeDelta = new Vector2(w, h);
                x += w + gap;
            }
            float total = Mathf.Max(0, x - gap), s = total > k.statusSize.x ? k.statusSize.x / total : 1f;
            for (int i = 0; i < plTags.Count; i++) plPills[i].rt.anchoredPosition -= new Vector2(total * 0.5f, 0);
            plStatus.localScale = new Vector3(s, s, 1);
        }

        /// <summary>Dazed moves left as the player reads them: the rules set BrkMoves + 1 on the break, and the move that
        /// broke it counts that down as it ends, so this is capped at BrkMoves.</summary>
        int DazedMoves() => Mathf.Clamp(g.vuln, 0, Data.BrkMoves);

        /// <summary>
        /// The intent box (next attack, or dazed) or, while a Rush runs, the Rush box. The full ring is the Rush's starting
        /// length, read as the highest value g.rush reached since it last rose (a new cast resets it), so it follows
        /// whatever length the rules give. The pause mark shows while the Rush clock stands still (the rules stop it while
        /// a swap resolves, and the cutscene hold stops it too).
        /// </summary>
        void PlateIntent(bool lineOn, bool soon, BossState b, BossDef D)
        {
            var k = Tuning<BossPlateTuning>.I;
            bool rush = g.rush > 0 && !g.over;
            // rush length and clock
            if (g.rush > plRushLast + 1e-6) plRushFull = g.rush;
            if (g.rush <= 0) plRushFull = 0;
            if (rush && System.Math.Abs(g.rush - plRushLast) < 1e-9) plRushStill += Time.deltaTime; else plRushStill = 0;
            plRushLast = g.rush;

            plRush.gameObject.SetActive(rush);
            plIntent.gameObject.SetActive(!rush && lineOn);
            if (rush)
            {
                double full = System.Math.Max(plRushFull, g.rush);
                float f = full > 0 ? (float)(g.rush / full) : 0;
                plRushFillRing.fillAmount = Mathf.Clamp01(f);
                bool low = g.rush < k.rushLowSeconds;
                var rc = k.rushLine; if (low && !ReducedMotion) rc = Color.Lerp(rc, Color.white, 0.5f + 0.5f * Mathf.Sin(hudClock * Mathf.PI * 2 * k.rushLowPulse));
                plRushFillRing.color = rc;
                plRushSecs.text = g.rush.ToString("0.0", CultureInfo.InvariantCulture);
                // three short rows that fit the compact box at 28 px and up; the pause mark in the ring says the clock waits
                // while gems fall, and the strike bubble over the target hero says who the next attack aims at
                plRushTitle.text = "RUSH";
                bool paused = plRushStill > 0.1f;
                plRushPause.gameObject.SetActive(paused);
                plRushText.text = "Free swaps";   // the boss is frozen for the whole Rush (Rules sets frozen with it)
                string next = b.Kind == "door" ? "" : b.Kind == "mega" ? (b.Broken ? "Fizzle" : D.Mega.Name ?? "Mega") : b.Kind == "piece" ? BossStage.KindTitle(b.Pk ?? "piece") : BossStage.KindTitle(b.Kind);
                plRushThen.text = string.IsNullOrEmpty(next) ? "" : "Then: " + next;
                return;
            }
            if (!lineOn) return;
            bool dazed = g.vuln > 0;
            bool mega = b.Kind == "mega" && !b.Broken;
            Color line = dazed ? k.sun : mega ? k.intentMegaLine : soon ? k.intentSoonLine : k.intentLine;
            if (soon && !dazed && !ReducedMotion) line.a *= 0.75f + 0.25f * Mathf.Sin(hudClock * Mathf.PI * 4);
            plIntentLine.color = line;
            var fillCol = dazed ? k.dazedFill : k.intentFill;
            plIntentFill.color = PanelArt ? ArtTint(fillCol) : fillCol;
            string key = dazed ? "spiral" : b.Kind == "mega" ? "mega" : b.Kind == "piece" ? (b.Pk ?? "spike") : b.Kind == "door" ? "lock" : b.Kind;
            var art = UiArt.Get(dazed ? "ui-spiral" : iconNames[key == "spiral" ? "strike" : key]);
            plIntentIcon.sprite = art != null ? art : PlIcon(dazed ? "spiral" : IntentIconKey(key));
            plIntentIcon.color = art != null && !dazed ? k.intentTag : Color.white;
            // during an attack's flight the title names the attack in flight (the line already says "Sweep!"), not the next plan
            string fly = dazed ? null : BossStage.InFlightKind;
            if (fly != null) { mega = fly == "mega"; key = fly == "piece" ? (b.Pk ?? "spike") : fly == "fizzle" ? "mega" : fly; art = UiArt.Get("icon-" + key); plIntentIcon.sprite = art != null ? art : PlIcon(IntentIconKey(key)); plIntentIcon.color = art != null ? k.intentTag : Color.white; }
            plIntentTag.text = dazed ? "Dazed" : fly != null ? BossStage.KindTitle(fly) : b.Kind == "mega" ? (D.Mega.Name ?? "Mega") : b.Kind == "piece" ? "Board piece" : b.Kind == "door" ? "Time left" : KindName(b.Kind);
            plIntentTag.color = dazed ? k.dazedTagText : mega ? k.intentMegaTag : k.intentTag;
            // pips: one per move of the wait, lit for the moves left (moves mode only, not while dazed or in a rush)
            bool pips = !dazed && g.mode != "timed" && b.Timer > 0;
            int n = Mathf.Clamp(Mathf.Max(D.Turns, b.Timer), 1, plPips.Length), on = Mathf.Clamp(b.Timer, 0, n);
            for (int i = 0; i < plPips.Length; i++)
            {
                bool show = pips && i < n; plPips[i].gameObject.SetActive(show);
                if (show) plPips[i].color = i < on ? (mega ? k.intentMegaLine : k.pipOn) : k.pipOff;
            }
            // the same attack moved further off (Dawn's stun, a delay gem, the daze): the dots it gained slide in one by one.
            // boss.N counts the attacks, so a fresh plan, whose wait also starts higher, does not slide
            int atk = g.stage * 100000 + b.N;
            if (pips && atk == plPipAtk && on > plPipLast && plPipLast >= 0) { plPipNew = on - plPipLast; plPipAt = hudClock; }
            else if (atk != plPipAtk || on < plPipLast) plPipNew = 0;
            plPipLast = pips ? on : atk == plPipAtk ? plPipLast : -1; plPipAtk = atk;
            PlateIntentLayout(pips ? n : 0);
            PlatePipSlide(k, on);
        }

        /// <summary>Slides the newest lit dots in from the right, the first gained one first. Reduced motion: they are just there.</summary>
        void PlatePipSlide(BossPlateTuning k, int on)
        {
            for (int i = 0; i < plPips.Length; i++)
            {
                int nth = i - (on - plPipNew);   // 0 for the first gained dot
                float p = ReducedMotion || plPipNew <= 0 || nth < 0 || i >= on ? 1f : Mathf.Clamp01((hudClock - plPipAt - nth * k.pipSlide.z) / Mathf.Max(0.01f, k.pipSlide.y));
                if (p >= 1f || !plPips[i].gameObject.activeSelf) continue;
                plPips[i].rectTransform.anchoredPosition += new Vector2(k.pipSlide.x * (1f - Heroes.VFX.Ease.OutBack(p)), 0);
                var c = plPips[i].color; c.a *= Mathf.Clamp01(p * 3f); plPips[i].color = c;
            }
        }

        /// <summary>
        /// Fits the intent box to its content: its top stays put and its height follows the next-attack text, so one line
        /// leaves no empty band. The text starts right of the icon, so the icon never covers its first letter. The move pips
        /// sit on the tag row, right-aligned beside the tag; a name too long for that (HOLLOW CRUSH) sends them to a row of
        /// their own under the text.
        /// </summary>
        void PlateIntentLayout(int pipCount)
        {
            var k = Tuning<BossPlateTuning>.I;
            Vector2 bz = k.boxSize; float pad = 14, ic = k.boxIconSize, top = k.intentPos.y + bz.y;
            float pipW = pipCount > 0 ? pipCount * (k.pipSize + 6) - 6 : 0;
            float textW = bz.x - 68 - pad;
            float textH = string.IsNullOrEmpty(bossLine.text) ? 0 : bossLine.GetPreferredValues(bossLine.text, textW, 0).y;
            bool ownRow = pipW > 0 && plIntentTag.GetPreferredValues(plIntentTag.text, 2000, 0).x > textW - pipW - k.pipTagGap;
            float row = ownRow ? k.pipSize + 8 : 0;
            float h = Mathf.Clamp(Mathf.Ceil(12 + 30 + 6 + textH + row + pad), ic + 2 * pad, Mathf.Max(bz.y, k.intentMaxHeight));
            float tagW = textW - (pipW > 0 && !ownRow ? pipW + k.pipTagGap : 0);
            plIntentTag.rectTransform.sizeDelta = new Vector2(tagW, 30);
            for (int i = 0; i < pipCount && i < plPips.Length; i++)
                plPips[i].rectTransform.anchoredPosition = ownRow ? new Vector2(68 + i * (k.pipSize + 6), pad) : new Vector2(bz.x - pad - pipW + i * (k.pipSize + 6), h - 12 - 15 - k.pipSize * 0.5f);
            float key = h + (ownRow ? 10000 : 0);
            if (Mathf.Approximately(key, plIntentH)) return;
            plIntentH = key;
            plIntent.anchoredPosition = new Vector2(k.intentPos.x, top - h); plIntent.sizeDelta = new Vector2(bz.x, h);
            plIntentFill.rectTransform.sizeDelta = new Vector2(bz.x, h); plIntentLine.rectTransform.sizeDelta = new Vector2(bz.x, h);
            plIntentIcon.rectTransform.anchoredPosition = new Vector2(12, h - pad - ic);
            plIntentTag.rectTransform.anchoredPosition = new Vector2(68, h - 12 - 30);
            var lrt = bossLine.rectTransform; lrt.anchoredPosition = new Vector2(68, pad + row); lrt.sizeDelta = new Vector2(textW, Mathf.Max(10, h - 12 - 30 - 6 - pad - row));
        }

        static string IntentIconKey(string kind)
        {
            switch (kind) { case "strike": case "sweep": case "frost": case "slash": case "silence": case "drain": case "mega": case "spike": case "shell": case "eye": case "lock": return kind; case "cage": return "lock"; default: return "strike"; }
        }

        /// <summary>The white flash on the fill when the shown health drops, a shake of the bar and numbers on a big drop.</summary>
        void PlateBarFeel(bool same, double hp, double max)
        {
            var gt = Tuning<HeroesGameTuning>.I;
            plHitAge += Time.deltaTime; plShakeAge += Time.deltaTime;
            if (same && plLastHp >= 0 && hp < plLastHp - 0.5 && max > 0)
            {
                float share = (float)((plLastHp - hp) / max);
                plHitAge = 0;
                if (share >= gt.bossShakeMinShare)
                {
                    plShakeAge = 0; plFlashA = gt.bossFlashAlpha.x;
                    plShakeAmp = Mathf.Lerp(gt.bossShakeAmp.x, gt.bossShakeAmp.y, Mathf.InverseLerp(gt.bossShakeMinShare, gt.bossShakeFullShare, share));
                }
                else plFlashA = plShakeAge < gt.bossFlashTime ? Mathf.Max(plFlashA, gt.bossFlashAlpha.y) : gt.bossFlashAlpha.y;
            }
            plLastHp = same ? hp : -1;
            float fq = plHitAge / Mathf.Max(0.01f, gt.bossFlashTime);
            plFlash.color = new Color(1, 1, 1, fq < 1 ? plFlashA * (1f - fq) : 0f);
            var k = Tuning<BossPlateTuning>.I;
            plGhostImg.color = Color.Lerp(Color.white, k.barGhost, Mathf.Clamp01(plHitAge / Mathf.Max(0.01f, gt.bossGhostTintTime)));
            float sq = plShakeAge / Mathf.Max(0.01f, gt.bossShakeTime);
            Vector2 off = Vector2.zero; float punch = 1f;
            if (sq < 1 && !ReducedMotion)
            {
                float d = (1f - sq) * (1f - sq), w = 2f * Mathf.PI * gt.bossShakeHz * plShakeAge;
                off = new Vector2(Mathf.Sin(w), 0.45f * Mathf.Cos(w * 1.37f)) * plShakeAmp * d;
                punch = 1f + gt.bossTextPunch * Mathf.Sin(Mathf.PI * Mathf.Clamp01(sq * 2.5f));
            }
            plBar.anchoredPosition = plBarRest + off;
            plHp.rectTransform.localScale = new Vector3(punch, punch, 1);
        }

        // ------------------------------------------------------------------ trait lines

        /// <summary>
        /// What the trait box shows: a piece on the board (the spike nearest to going off first), else the piece the boss
        /// is about to place, else the boss's own traits in turn. key names the icon.
        /// </summary>
        KeyValuePair<string, string> PlateTrait(BossDef D, out string key)
        {
            var b = g.boss; if (g.vault != null) { key = "lock"; return Pair("Vault", "All gold cleared: a lock opens. All blue cleared: " + g.vault.Extra + " more moves"); }
            if ((g.lab.pieces || g.friend >= 0) && g.piece != null)
            {
                int best = -1;
                for (int j = 0; j < g.piece.Length; j++)
                {
                    var p = g.piece[j]; if (p == null || Director == null || !Director.PieceShown(j)) continue;
                    if (best < 0) { best = j; continue; }
                    var q = g.piece[best];
                    bool pSpike = p.K == "spike", qSpike = q.K == "spike";
                    if (q.K == "cage" || (pSpike && !qSpike) || (pSpike && qSpike && p.N < q.N)) best = j;
                }
                if (best >= 0) { key = g.piece[best].K; return PieceTraitOnce(key, D); }
                if (b.Kind == "piece" && !string.IsNullOrEmpty(b.Pk)) { key = b.Pk; return PieceTraitOnce(key, D); }
            }
            var now = (D, g.lab.counter, Rules.RootsOn(g.lab, D), Rules.SpreadOn(g.lab, D), Rules.WallOn(g.lab, D), !g.lab.nomega, Rules.LureOn(g.lab, D), Rules.CurtainOn(g.lab, D), Rules.NamesOn(g.lab, D));
            if (plTraits == null || !plTraitsFor.Equals(now)) { plTraitsFor = now; plTraits = BossTraits(now.D, now.Item2, now.Item3, now.Item4, now.Item5, now.Item6, now.Item7, now.Item8, now.Item9); }
            var list = plTraits;
            int i = Mathf.FloorToInt(hudClock / Mathf.Max(1f, Tuning<BossPlateTuning>.I.traitCycle)) % list.Count;
            key = list[i].Key; return list[i].Value;
        }

        List<KeyValuePair<string, KeyValuePair<string, string>>> plTraits; (BossDef D, bool, bool, bool, bool, bool, bool, bool, bool) plTraitsFor;
        (string kind, BossDef D) plPieceFor; KeyValuePair<string, string> plPieceSaid;
        KeyValuePair<string, string> PieceTraitOnce(string kind, BossDef D)
        {
            if (plPieceFor.kind != kind || plPieceFor.D != D || plPieceSaid.Key == null) { plPieceFor = (kind, D); plPieceSaid = PieceTrait(kind, D); }
            return plPieceSaid;
        }

        /// <summary>One short line for a boss board piece, numbers from the rules data. Public for tests.</summary>
        public static KeyValuePair<string, string> PieceTrait(string kind, BossDef D)
        {
            switch (kind)
            {
                case "spike":
                {
                    double mul = D != null && D.Spike != 0 ? D.Spike : 1.5;
                    return Pair("Spike", "Clear it or match beside it within " + Data.PieceFuse + " moves, or the hero above it takes " + (System.Math.Abs(mul - 1) < 1e-6 ? "a full strike" : "a " + Num(mul) + "x strike"));
                }
                case "shell":
                    return Pair("Shell", "Holds its gem in place. " + Data.ShellHits + " matches beside it crack it and give the hero above " + Num(Data.ShellCharge) + " charge");
                case "eye":
                    return Pair("Eye", "While it stays, a charging mega counts down twice as fast. Clear it or match beside it");
                case "lock":
                    return Pair("Lock", "Its gem can't be swapped. Match that gem where it sits to break the lock");
                case "cage":
                    return Pair("Cage", "Holds one of your heroes. Match beside it, or blast it, to crack it");
                default:
                    return Pair(string.IsNullOrEmpty(kind) ? "Piece" : KindName(kind), "A boss piece. Clear it or match beside it");
            }
        }

        /// <summary>The boss's own traits, each a name and one short line built from its rules data. Public for tests.</summary>
        public static List<KeyValuePair<string, KeyValuePair<string, string>>> BossTraits(BossDef D, bool counter = false, bool roots = false, bool spread = false, bool wall = false, bool mega = true, bool lure = false, bool curtain = false, bool names = false)
        {
            var list = new List<KeyValuePair<string, KeyValuePair<string, string>>>();
            void Add(string key, string name, string text) => list.Add(new KeyValuePair<string, KeyValuePair<string, string>>(key, Pair(name, text)));
            if (D.Rule == "topdmg") Add("strike", "Grudge", "Every " + D.Turns + " moves it strikes the hero who dealt the most damage in the last " + Rules.HistLen + " moves");
            else if (D.Turns <= 2) Add("strike", D.Name.Contains("Swarm") ? "Swarm" : "Quick", "First hit after " + D.First + " moves, then every " + D.Turns + ": small strikes and sweeps");
            var seen = new HashSet<string>();
            if (D.Pat != null)
                foreach (var kind in D.Pat)
                {
                    if (!seen.Add(kind)) continue;
                    switch (kind)
                    {
                        case "frost": Add("frost", "Frost", "Hits the team and freezes up to " + D.Ice + " gems for " + D.Thaw + " moves"); break;
                        case "slash": Add("slash", "Slash", "Hits one hero and freezes their column for " + D.SlashThaw + " moves"); break;
                        case "silence": Add("silence", "Silence", "Empties one hero's bar and stops it filling for " + D.HushMoves + " moves"); break;
                        case "drain": Add("drain", "Drain", "Takes " + Pct(D.DrainAll > 0 ? D.DrainAll : D.Drain) + "% of each standing hero's charge"); break;
                        case "sweep": if (D.Turns > 2) Add("sweep", "Sweep", "Hits the whole team"); break;
                    }
                }
            if (D.Mega != null && mega)
            {
                if (names) { Add("mega", D.Mega.Name ?? "Mega", "Every " + Data.MegaEvery + "th attack. Swap the right gem onto each page to stop it"); return list; }
                if (curtain) { Add("mega", D.Mega.Name ?? "Mega", "Every " + Data.MegaEvery + "th attack. Swap each hidden hero out of the dark to stop it"); return list; }
                string what = lure ? "The swarm follows your swaps. Lead it into the water. Heroes over fire lose " + Pct(Data.FireHit) + "% health" : (spread ? "" : Num(D.Mega.Mul) + "x ") + (D.Mega.Kind == "sweep" ? "sweep on the whole team" : "strike");
                if (lure) { Add("mega", D.Mega.Name ?? "Mega", what); return list; }
                if (D.Mega.Ice > 0) what += " that ices " + D.Mega.Ice + " gems";
                if (D.Mega.Hush) what += " that silences";
                Add("mega", D.Mega.Name ?? "Mega", "Every " + Data.MegaEvery + "th attack: a " + what + ". " + (spread ? "Every ember left on the board adds " + Pct(Data.SpreadHit) + "% of every hero's health; put them all out and it fizzles" : wall ? "An ice wall rises with it. Swap across the ice: each link of that chain breaks one of its " + Data.WallLayers + " layers. Each layer left adds damage" : roots ? "Break every rooted gem to stop it. Each root left adds damage" : counter ? "Break the gem on every marked square to stop it. Each one left adds damage" : "Deal " + Pct(D.MegaBreak) + "% of its health while it charges to stop it"));
            }
            if (list.Count == 0) Add("strike", "Boss", D.Line ?? "");
            return list;
        }

        static KeyValuePair<string, string> Pair(string a, string b) => new KeyValuePair<string, string>(a, b);
        static string Num(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        static string Pct(double v) => JsMath.Round(v * 100).ToString(CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ small builders

        static Image PImg(Transform parent, string name, float x, float y, float w, float h, Sprite sp, Color c, float ppuMul = 1f)
        {
            var rt = HBox(parent, name, x, y, w, h, c); var im = rt.GetComponent<Image>(); im.sprite = sp;
            if (sp != null && sp.border != Vector4.zero) { im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = ppuMul; }
            return im;
        }

        TextMeshProUGUI PText(Transform parent, string name, float x, float y, float w, float h, float size, TextAlignmentOptions al, Color c, bool outline)
        {
            var t = MakeText(parent, name, x, y, w, h, size, al, c);
            if (outline) plNeedOutline.Add(t);
            return t;
        }

        /// <summary>True when the painted ui-pill is there: pill fills then stay light (the art carries its own dark) and
        /// the state colour rides on the code-drawn line over it.</summary>
        static bool PillArt => UiArt.Pill != null;
        /// <summary>True when the painted ui-panel is there (same rule as <see cref="PillArt"/>).</summary>
        static bool PanelArt => UiArt.Panel != null;
        /// <summary>The fill colour to give a painted piece for a code colour: white with a hint of the colour's hue.</summary>
        static Color ArtTint(Color c) => Color.Lerp(Color.white, new Color(c.r, c.g, c.b, 1f), 0.2f);

        /// <summary>A pill (fully round ends) filling its parent: the painted ui-pill when present, else code. The line is
        /// always code, so it can carry the state colour on either path.</summary>
        static Image PPill(RectTransform parent, string name, float h, Color c, bool line, float thick = 2)
        {
            var art = UiArt.Pill;
            Image im;
            if (art != null && !line) im = PImg(parent, name, 0, 0, 0, 0, art, ArtTint(c), 30f / (h * 0.5f));
            else im = PImg(parent, name, 0, 0, 0, 0, PlRound(Mathf.RoundToInt(h * 0.5f), line ? Mathf.RoundToInt(thick) : 0), c);
            var rt = im.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return im;
        }

        /// <summary>A box panel: the painted ui-panel when present, else a rounded fill; a thin code line either way.</summary>
        static void PPanel(RectTransform parent, Vector2 size, Color fill, Color line, out Image fillImg, out Image lineImg)
        {
            var k = Tuning<BossPlateTuning>.I;
            var art = UiArt.Panel;
            fillImg = PImg(parent, "Fill", 0, 0, size.x, size.y, art != null ? art : PlRound(14, 0), art != null ? ArtTint(fill) : fill, art != null ? 48f / 18f : 1f);
            lineImg = PImg(parent, "Line", 0, 0, size.x, size.y, PlRound(14, Mathf.RoundToInt(k.boxLineThick)), art != null ? new Color(line.r, line.g, line.b, line.a * 0.6f) : line);
        }

        static Sprite FxTexDot() => Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Dot);

        // ------------------------------------------------------------------ code-made sprites

        static readonly Dictionary<int, Sprite> plRound = new Dictionary<int, Sprite>();
        /// <summary>A white rounded rectangle, 9-sliced so its corners keep radius r at any size; thick 0 fills it, else a frame of that width.</summary>
        static Sprite PlRound(int r, int thick)
        {
            r = Mathf.Max(1, r); int key = r * 1000 + thick;
            if (plRound.TryGetValue(key, out var s) && s != null) return s;
            int S = 2 * r + 4;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PlRound", hideFlags = HideFlags.DontSave };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float cx = Mathf.Clamp(fx, 1 + r, S - 1 - r), cy = Mathf.Clamp(fy, 1 + r, S - 1 - r);
                    float d = r - Mathf.Sqrt((fx - cx) * (fx - cx) + (fy - cy) * (fy - cy));
                    float a = Mathf.Clamp01(d + 0.5f) * (thick > 0 ? Mathf.Clamp01(thick - d + 0.5f) : 1f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            float bd = r + 1;
            s = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(bd, bd, bd, bd));
            s.hideFlags = HideFlags.DontSave;
            return plRound[key] = s;
        }

        static readonly Dictionary<string, Sprite> plGrad = new Dictionary<string, Sprite>();
        /// <summary>A gradient strip through the given stops (bottom to top when vertical, else left to right).</summary>
        static Sprite PlGrad(string name, Color[] stops, bool vertical)
        {
            if (plGrad.TryGetValue(name, out var s) && s != null) return s;
            const int N = 64;
            int w = vertical ? 4 : N, h = vertical ? N : 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PlGrad_" + name, hideFlags = HideFlags.DontSave };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = ((vertical ? y : x) + 0.5f) / N * (stops.Length - 1);
                    int i = Mathf.Clamp(Mathf.FloorToInt(u), 0, stops.Length - 2);
                    px[y * w + x] = Color.Lerp(stops[i], stops[i + 1], u - i);
                }
            tex.SetPixels(px); tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            return plGrad[name] = s;
        }

        static Texture2D plStripeTex;
        /// <summary>Gold diagonal stripes that tile, for the full daze meter.</summary>
        static Texture2D PlStripeTex(Color a, Color b)
        {
            if (plStripeTex != null) return plStripeTex;
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat, name = "PlStripes", hideFlags = HideFlags.DontSave };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) px[y * S + x] = ((x + y) % S) < S / 2 ? a : b;
            tex.SetPixels(px); tex.Apply(false, true);
            return plStripeTex = tex;
        }

        static readonly Dictionary<float, Sprite> plRing = new Dictionary<float, Sprite>();
        /// <summary>A white ring whose width is the given share of its size.</summary>
        static Sprite PlRing(float share)
        {
            if (plRing.TryGetValue(share, out var s) && s != null) return s;
            var p = new BossPaint(128, 128); float w = share * 2f;
            p.Fill(q => Mathf.Abs(q.magnitude - (0.96f - w * 0.5f)) - w * 0.5f, (q, d, n) => Color.white, 0.015f);
            s = p.ToSprite("PlRing", new Vector2(0.5f, 0.5f)); s.hideFlags = HideFlags.DontSave; s.texture.hideFlags = HideFlags.DontSave;
            return plRing[share] = s;
        }

        static readonly Dictionary<string, Sprite> plIcons = new Dictionary<string, Sprite>();
        /// <summary>The code-drawn icon for a key: spiral, star, bolt, attack kinds and board pieces. Coloured, so draw it white.</summary>
        static Sprite PlIcon(string key)
        {
            if (plIcons.TryGetValue(key, out var s) && s != null) return s;
            var p = new BossPaint(96, 96);
            Color ink = new Color(0.1f, 0.06f, 0.08f, 1f);
            BossPaint.Shade Flat(Color c, Color rim, float rimW = 0.06f) => (q, d, n) => d > -rimW ? rim : c;
            switch (key)
            {
                case "spiral":
                    {
                        const float a = 0.08f, c = 0.066f, top = 3.4f * Mathf.PI;
                        float Sp(Vector2 q)
                        {
                            float r = q.magnitude, th = Mathf.Atan2(q.y, q.x); if (th < 0) th += Mathf.PI * 2;
                            float best = 9;
                            for (int t = 0; t < 3; t++) { float tt = Mathf.Min(top, th + t * Mathf.PI * 2); best = Mathf.Min(best, Mathf.Abs(r - (a + c * tt))); }
                            return best - 0.075f;
                        }
                        p.Fill(Sp, (q, d, n) => new Color(0.96f, 0.8f, 0.32f), 0.03f);
                        p.Fill(q => StarSdf(q - new Vector2(-0.62f, 0.66f), 0.26f, 0.11f), (q, d, n) => new Color(1f, 0.95f, 0.72f), 0.02f);
                        break;
                    }
                case "star":
                    p.Fill(q => StarSdf(q, 0.92f, 0.4f), Flat(new Color(1f, 0.89f, 0.48f), new Color(0.48f, 0.33f, 0.03f), 0.07f), 0.02f);
                    break;
                case "bolt":
                    p.Fill(q => BossPaint.Poly(q, M48(28, 3, 9, 27, 22, 27, 18, 45, 39, 19, 25, 19)), Flat(new Color(1f, 0.94f, 0.63f), new Color(0.48f, 0.35f, 0.03f)), 0.02f);
                    break;
                case "spike":
                    p.Fill(q => BossPaint.Poly(q, M48(24, 3, 29, 17, 42, 11, 35, 24, 45, 30, 31, 33, 33, 46, 24, 37, 15, 46, 17, 33, 3, 30, 13, 24, 6, 11, 19, 17)), Flat(new Color(0.48f, 0.35f, 0.56f), new Color(0.9f, 0.79f, 1f), 0.08f), 0.02f);
                    p.Fill(q => BossPaint.Circle(q, M(24, 26), 0.25f), (q, d, n) => new Color(0.76f, 0.36f, 1f), 0.02f);
                    break;
                case "shell":
                    p.Fill(q => BossPaint.Inter(BossPaint.Circle(q, new Vector2(0, -0.5f), 1.05f), -0.55f - q.y), (q, d, n) =>
                    {
                        float ang = Mathf.Atan2(q.y + 0.5f, q.x); float ridge = Mathf.Abs(Mathf.Sin(ang * 7f));
                        return d > -0.07f ? new Color(0.35f, 0.24f, 0.12f) : Color.Lerp(new Color(0.62f, 0.47f, 0.25f), new Color(0.9f, 0.76f, 0.48f), ridge);
                    }, 0.02f);
                    break;
                case "eye":
                    p.Fill(q => BossPaint.Inter(BossPaint.Circle(q, new Vector2(0, -0.62f), 1.0f), BossPaint.Circle(q, new Vector2(0, 0.62f), 1.0f)), Flat(new Color(0.92f, 0.86f, 1f), new Color(0.42f, 0.2f, 0.6f), 0.07f), 0.02f);
                    p.Fill(q => BossPaint.Circle(q, Vector2.zero, 0.3f), (q, d, n) => new Color(0.7f, 0.42f, 1f), 0.02f);
                    p.Fill(q => BossPaint.Circle(q, Vector2.zero, 0.13f), (q, d, n) => ink, 0.02f);
                    break;
                case "lock":
                    {
                        var gold = new Color(0.91f, 0.78f, 0.47f); var rim = new Color(0.4f, 0.28f, 0.08f);
                        p.Fill(q => BossPaint.Inter(BossPaint.Sub(BossPaint.Circle(q, new Vector2(0, 0.2f), 0.46f), BossPaint.Circle(q, new Vector2(0, 0.2f), 0.28f)), 0.05f - q.y), Flat(gold, rim), 0.02f);
                        p.Fill(q => BossPaint.Box(q, new Vector2(0, -0.32f), new Vector2(0.6f, 0.44f), 0.1f), Flat(gold, rim), 0.02f);
                        p.Fill(q => BossPaint.Union(BossPaint.Circle(q, new Vector2(0, -0.24f), 0.11f), BossPaint.Box(q, new Vector2(0, -0.42f), new Vector2(0.045f, 0.14f))), (q, d, n) => ink, 0.02f);
                        break;
                    }
                case "frost":
                    {
                        var ice = new Color(0.78f, 0.92f, 1f);
                        for (int i = 0; i < 3; i++) { float ang = i * 60; p.Fill(q => BossPaint.Box(q, Vector2.zero, new Vector2(0.86f, 0.07f), 0.05f, ang), (q, d, n) => ice, 0.02f); }
                        p.Fill(q => BossPaint.Circle(q, Vector2.zero, 0.18f), (q, d, n) => Color.white, 0.02f);
                        break;
                    }
                case "slash":
                    p.Fill(q => BossPaint.Sub(BossPaint.Circle(q, new Vector2(-0.35f, -0.35f), 1.05f), BossPaint.Circle(q, new Vector2(-0.55f, -0.55f), 1.0f)), (q, d, n) => new Color(0.8f, 0.94f, 1f), 0.02f);
                    break;
                case "silence":
                    p.Fill(q => Mathf.Abs(q.magnitude - 0.7f) - 0.1f, (q, d, n) => new Color(1f, 0.6f, 0.75f), 0.02f);
                    p.Fill(q => BossPaint.Box(q, Vector2.zero, new Vector2(0.72f, 0.09f), 0.05f, 45), (q, d, n) => new Color(1f, 0.6f, 0.75f), 0.02f);
                    break;
                case "drain":
                    p.Fill(q => BossPaint.Union(BossPaint.Circle(q, new Vector2(0, -0.25f), 0.5f), BossPaint.Poly(q, new[] { new Vector2(0, 0.95f), new Vector2(0.43f, -0.05f), new Vector2(-0.43f, -0.05f) })), Flat(new Color(1f, 0.82f, 0.4f), new Color(0.45f, 0.3f, 0.05f)), 0.02f);
                    break;
                case "sweep":
                    for (int i = 0; i < 3; i++) { float y = 0.5f - i * 0.5f; p.Fill(q => BossPaint.Capsule(q, new Vector2(-0.8f, y - 0.1f), new Vector2(0.8f, y + 0.1f), 0.08f, 0.08f), (q, d, n) => new Color(1f, 0.72f, 0.62f), 0.02f); }
                    break;
                case "mega":
                    p.Fill(q => StarSdf(q, 0.95f, 0.45f), Flat(new Color(1f, 0.7f, 0.3f), new Color(0.5f, 0.15f, 0.05f), 0.07f), 0.02f);
                    p.Fill(q => BossPaint.Circle(q, Vector2.zero, 0.22f), (q, d, n) => new Color(1f, 0.95f, 0.8f), 0.02f);
                    break;
                // the three boss states, white so the caller tints them: stand-ins for icon-dazed, icon-mega-broken, icon-boss-down
                case "dazed":   // an eye with a spiral for a pupil and a crack through the lid
                    {
                        float Lens(Vector2 q) => BossPaint.Inter(BossPaint.Circle(q, new Vector2(0, -0.62f), 1.1f), BossPaint.Circle(q, new Vector2(0, 0.62f), 1.1f));
                        float Spin(Vector2 q) { float th = Mathf.Atan2(q.y, q.x) / (Mathf.PI * 2); if (th < 0) th += 1; float r = q.magnitude, turn = 0.15f; float m = Mathf.Repeat(r - th * turn + turn * 0.5f, turn) - turn * 0.5f; return r > 0.38f ? 1 : Mathf.Abs(m) - 0.035f; }
                        float Crack(Vector2 q) => BossPaint.Union(BossPaint.Capsule(q, new Vector2(0.28f, 0.62f), new Vector2(0.5f, 0.2f), 0.05f, 0.05f), BossPaint.Capsule(q, new Vector2(0.5f, 0.2f), new Vector2(0.36f, 0.05f), 0.05f, 0.04f));
                        p.Fill(q => BossPaint.Sub(BossPaint.Union(Mathf.Abs(Lens(q)) - 0.06f, Spin(q)), Crack(q)), (q, d, n) => Color.white, 0.02f);
                        break;
                    }
                case "mega-broken":   // the mega's star split by a jagged crack, its halves apart
                    {
                        var cut = new[] { new Vector2(0.12f, 1.1f), new Vector2(-0.16f, 0.34f), new Vector2(0.14f, 0.1f), new Vector2(-0.14f, -0.3f), new Vector2(0.04f, -1.1f), new Vector2(0.2f, -1.1f), new Vector2(0.06f, -0.32f), new Vector2(0.34f, 0.14f), new Vector2(0.04f, 0.36f), new Vector2(0.32f, 1.1f) };
                        p.Fill(q => BossPaint.Sub(StarSdf(q, 0.95f, 0.5f), BossPaint.Poly(q, cut)), (q, d, n) => Color.white, 0.02f);
                        break;
                    }
                case "boss-down":   // a crown on its side, the middle point snapped off
                    {
                        var crown = M48(5, 40, 5, 12, 15, 25, 20, 17, 23, 21, 27, 15, 33, 25, 43, 12, 43, 40);
                        var tip = M48(22, 11, 25, 2, 29, 9);
                        Vector2 Turn(Vector2 q) { const float a = -68 * Mathf.Deg2Rad; q += new Vector2(0, 0.06f); return new Vector2(q.x * Mathf.Cos(a) - q.y * Mathf.Sin(a), q.x * Mathf.Sin(a) + q.y * Mathf.Cos(a)) * 1.08f; }
                        p.Fill(q => BossPaint.Union(BossPaint.Poly(Turn(q), crown), BossPaint.Poly(Turn(q), tip)), (q, d, n) => Color.white, 0.02f);
                        break;
                    }
                default:   // strike: a sword pointing up and right
                    {
                        var steel = new Color(1f, 0.85f, 0.82f); var dark = new Color(0.23f, 0.05f, 0.05f);
                        p.Fill(q => BossPaint.Box(q, new Vector2(0.18f, 0.18f), new Vector2(0.62f, 0.11f), 0.04f, 45), Flat(steel, dark, 0.05f), 0.02f);
                        p.Fill(q => BossPaint.Box(q, new Vector2(-0.36f, -0.36f), new Vector2(0.3f, 0.08f), 0.04f, -45), Flat(new Color(1f, 0.48f, 0.42f), dark, 0.05f), 0.02f);
                        p.Fill(q => BossPaint.Box(q, new Vector2(-0.62f, -0.62f), new Vector2(0.2f, 0.07f), 0.04f, 45), Flat(new Color(0.79f, 0.64f, 0.42f), dark, 0.05f), 0.02f);
                        break;
                    }
            }
            s = p.ToSprite("PlIcon_" + key, new Vector2(0.5f, 0.5f)); s.hideFlags = HideFlags.DontSave; s.texture.hideFlags = HideFlags.DontSave;
            return plIcons[key] = s;
        }

        /// <summary>Signed distance to a five-point star (outer radius ro, inner ri), one point up.</summary>
        static float StarSdf(Vector2 q, float ro, float ri)
        {
            var v = new Vector2[10];
            for (int i = 0; i < 10; i++) { float an = Mathf.PI / 2 + i * Mathf.PI / 5; float r = i % 2 == 0 ? ro : ri; v[i] = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * r; }
            return BossPaint.Poly(q, v);
        }

        /// <summary>A point from the mockup's 48 x 48 icon grid (y down) in paint units (y up, -1..1).</summary>
        static Vector2 M(float x, float y) => new Vector2((x - 24f) / 24f, (24f - y) / 24f);
        static Vector2[] M48(params float[] xy) { var r = new Vector2[xy.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = M(xy[i * 2], xy[i * 2 + 1]); return r; }

        /// <summary>The code-drawn icon sprites, for the capture test and the boss stage's daze stars.</summary>
        public static Sprite PlateIcon(string key) => PlIcon(key);
    }
}
