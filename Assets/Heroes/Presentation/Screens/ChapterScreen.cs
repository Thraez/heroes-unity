using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;
using Heroes.VFX;

namespace Heroes.Presentation
{
    /// <summary>
    /// The journey, and the first page of the game: the ten boss pictures of a chapter on a path that winds down the page, with
    /// the stars of each, the next one big and lit, and the hard ones marked. A tap picks a fight; the card under the path says
    /// what is new in it, what its stars ask for and starts it. Fights are counted over the whole journey (JourneyData).
    /// </summary>
    public sealed class ChapterScreen : MenuScreen
    {
        sealed class Stop { public RectTransform rt; public UiPortrait face; public Image glow, ring; public float size; }

        RectTransform path, cardFaces, pills, sides, cardTop; UiPill total; TextMeshProUGUI name, news, rules, best, locked, easierNote;
        UiButton fight, easier; readonly List<Stop> stops = new List<Stop>(); int picked; float clock; UiChoice tabs; RectTransform starRow, starFace, joins, joinFaces; TextMeshProUGUI starLine, joinLine; UiBar starBar;

        public ChapterScreen(HeroesApp app) : base(app) { }
        static MenuTuning K => Tuning<MenuTuning>.I;
        static ChapterTuning C => Tuning<ChapterTuning>.I;
        ChapterProgress P => app.Progress;
        JourneyData J => app.Progress.Journey;
        int chapter; UiTitle head; DailyEntry daily;

        /// <summary>The fight the card shows (0 is the first).</summary>
        public int Picked => picked;
        /// <summary>The buttons of the two bosses on the card of a fork, for tests. Empty at a plain fight.</summary>
        public readonly List<Button> SideButtons = new List<Button>();
        /// <summary>The button that starts the picked fight.</summary>
        public UiButton FightButton => fight;
        public bool EasierShown => easier.rt.gameObject.activeSelf;

        public override void Build(RectTransform frame)
        {
            var k = K; var c = C; var art = HeroArtLibrary.BossArt(Data.Bosses[0].Name);
            MakePage(frame, "Chapter", null, null, art != null ? art.bg : null);
            var top0 = UiParts.RowBox(Card, "Header", 16); head = UiParts.Title(top0, " ", " ");
            total = UiParts.Pill(top0, ""); total.gem.sprite = UiKit.Star(false); total.gem.color = k.gold; total.gem.gameObject.SetActive(true);
            UiParts.IconButton(top0, UiIcon.Gear, () => app.OpenSettings()).rt.name = "ChapterSettings";
            tabs = UiParts.Choice(Card, Enumerable.Range(0, J.chapters.Count).Select(n => n.ToString()).ToArray(), null, "0", v => Turn(int.Parse(v))); for (int i = 0; i < tabs.options.Length; i++) tabs.options[i].rt.name = "ChapterTab" + (i + 1);
            // the star line and today's fight share a row, so the path keeps its room
            var news0 = UiParts.RowBox(Card, "News", 24); starRow = UiParts.RowBox(news0, "Stars", 18); UiKit.Le(starRow.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0); starFace = UiParts.RowBox(starRow, "Face", 0); UiKit.Le(starFace.gameObject, flexW: 0, flexH: 0);
            var starWords = UiKit.VBox(starRow, "Words", 8, 0, TextAnchor.MiddleLeft); UiKit.Le(starWords.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            starLine = UiParts.Fitted(starWords, "", k.bodyFont, k.ink, false, TextAlignmentOptions.Left); starBar = UiParts.Bar(starWords, k.gold, 0, c.starBar);
            daily = new DailyEntry(app, news0, true);
            path = UiKit.Rect(Card, "Path"); UiKit.Le(path.gameObject, minH: 900, flexW: 1, flexH: 1);

            var box = UiParts.Box(Card, "Fight"); int pad = Mathf.RoundToInt(c.cardPad); UiKit.Vert(box, 14, 0).padding = new RectOffset(pad, pad, pad, pad);
            var top = cardTop = UiParts.RowBox(box, "Top", 22);
            cardFaces = UiParts.RowBox(top, "Bosses", 0); UiKit.Le(cardFaces.gameObject, flexW: 0, flexH: 0);
            var words = UiKit.VBox(top, "Words", 8, 0, TextAnchor.MiddleLeft); UiKit.Le(words.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            name = UiParts.Fitted(words, "", c.cardNameFont, k.white, true, TextAlignmentOptions.Left);
            pills = UiParts.RowBox(words, "Pills", 10);
            news = UiParts.Text(box, "", c.cardLineFont, k.white); UiKit.Le(news.gameObject, minH: c.cardLineHeight, flexW: 1, flexH: 0);
            sides = UiParts.RowBox(box, "Sides", c.forkGap);
            rules = UiParts.Text(box, "", k.smallFont, k.ink2);
            joins = UiParts.RowBox(box, "Joins", 16); joinFaces = UiParts.RowBox(joins, "Faces", 8); UiKit.Le(joinFaces.gameObject, flexW: 0, flexH: 0); joinLine = UiParts.Text(joins, "", k.bodyFont, k.gold, true); UiKit.Le(joinLine.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            best = UiParts.Text(box, "", k.smallFont, k.gold);
            locked = UiParts.Text(box, "", k.smallFont, k.ink2);
            fight = UiParts.Button(box, "Fight", UiStyle.Primary, () => app.PlayChapter(picked), UiIcon.Play); fight.rt.name = "ChapterFight";
            easier = UiParts.Button(box, "", UiStyle.Secondary, () => app.PlayChapter(picked, true)); easier.rt.name = "ChapterEasier";
            easierNote = UiParts.Text(box, "", k.smallFont, k.ink2, align: TextAlignmentOptions.Center);

            var foot = UiParts.RowBox(Card, "Foot");
            UiParts.Button(foot, "Heroes", UiStyle.Secondary, () => app.OpenHeroes(), null, true).rt.name = "ChapterHeroes";
            UiParts.Button(foot, "Free play", UiStyle.Secondary, () => app.OpenBossSelect(), null, true).rt.name = "ChapterBack";
            UiParts.Button(foot, "Practice", UiStyle.Secondary, () => app.ReplayTutorial(), null, true).rt.name = "ChapterPractice";
            MakeQuitSheet();
            var t = Root.gameObject.AddComponent<UiTicker>(); t.tick = Tick;
        }

        /// <summary>Picks a fight before the page opens; below 0 the next one to win.</summary>
        public void Pick(int i) { picked = J.IsSpecial(i) ? i : Mathf.Clamp(i < 0 ? P.Next : i, 0, Mathf.Max(0, J.Count - 1)); chapter = J.ChapterOf(picked); if (Visible) Rebuild(); }

        /// <summary>The chapter on the page, 0 the first.</summary>
        public int Chapter => chapter;
        /// <summary>Turns to a chapter. A locked one can be looked at. Its next fight is picked, or its first.</summary>
        public void Turn(int to) { chapter = Mathf.Clamp(to, 0, J.chapters.Count - 1); int next = P.Next; picked = J.ChapterOf(next) == chapter ? next : J.FirstOf(chapter); Rebuild(); }

        protected override void OnShow() { Rebuild(); }

        /// <summary>"Sola", "Vessa or Thorne", "Vessa, Thorne or Wren": the first names of these heroes.</summary>
        public static string Names(IList<string> slugs, string last)
        {
            var n = slugs.Select(s => Ownership.Def(s).Name.Split(' ')[0]).ToArray();
            return n.Length == 0 ? "" : n.Length == 1 ? n[0] : string.Join(", ", n.Take(n.Length - 1)) + " " + last + " " + n[n.Length - 1];
        }
        /// <summary>What a win of a fight brings, or nothing.</summary>
        public static string WhoLine(Bringing b) => b.Heroes.Length == 0 ? "" : b.Choice ? "Win it and choose " + Names(b.Heroes, "or") + "." : "Win it and " + Names(b.Heroes, "and") + " joins you.";

        void ShowStarLine()
        {
            var step = P.NextStep; daily.Refresh(step == null); starRow.gameObject.SetActive(step != null); if (step == null) return;
            UiKit.Clear(starFace); Face(starFace, step.hero, C.joinCardFace, false);
            starLine.text = "<b>" + UiKit.Tint(Names(new[] { step.hero }, ""), K.gold) + "</b> joins at " + step.stars + " stars. You have " + P.Stars + "."; starBar.Set(P.Stars / (double)step.stars);
        }

        static UiPortrait Face(Transform parent, string slug, float size, bool won) { Ownership.Find(slug, out int c, out int i); var p = UiParts.Portrait(parent, size); p.SetHero(c, i); p.SetGreyed(!won); if (!won) p.ring.color = K.goldDim; p.disc.raycastTarget = false; return p; }

        public void Rebuild()
        {
            var data = J.chapters[chapter]; if (data.fights.Count == 0) return;
            UiParts.Repaint(Root, "ui-map-" + (chapter + 1)); head.Set(data.title, data.subtitle); total.SetText(P.StarsOf(chapter) + " of " + P.StarsIn(chapter));
            for (int i = 0; i < tabs.options.Length; i++) tabs.options[i].label.text = "Chapter " + (i + 1) + (P.ChapterOpen(i) ? "" : " (locked)");
            tabs.Set(chapter.ToString()); ShowStarLine();
            FillCard(data);                                                     // first: the card's height decides the path's
            LayoutRebuilder.ForceRebuildLayoutImmediate(Card);
            DrawPath(data);
        }

        // ---------------------------------------------------------------- the path

        /// <summary>Where a fight sits, from the middle of the path's top edge.</summary>
        Vector2 Spot(int i, int n)
        {
            var c = C; float h = path.rect.height, step = n > 1 ? (h - 2 * c.pathEnds) / (n - 1) : 0;
            if (forks) return new Vector2(c.forkX.y - (AfterPlain(i) ? c.forkAside.x : 0), -c.pathEnds - i * step);   // the forks open to both sides of one line down the middle
            return new Vector2(-c.swing * Mathf.Cos(i * c.turn * 2 * Mathf.PI * 0.5f + 0.3f), -c.pathEnds - i * step);
        }

        // The dots leave a fight under its words or arrive over them where the path turns to that side: the words make room.
        float WordsOff(int i, int n, bool right)
        {
            float x = Spot(i, n).x, near = C.face * 0.7f; bool Side(int j) => j >= 0 && j < n && (right ? Spot(j, n).x - x : x - Spot(j, n).x) > near;
            return Side(i + 1) == Side(i - 1) ? 0 : Side(i + 1) ? C.wordsOff.x : -C.wordsOff.y;
        }

        bool forks;
        bool AfterPlain(int i) { var f = J.chapters[chapter].fights; return i > 0 && !f[i].IsFork && !f[i - 1].IsFork; }
        static readonly int[] One = { -1 }, Two = { 0, 1 };
        static int[] Ways(ChapterFight f) => f.IsFork ? Two : One;
        /// <summary>Where one boss of a fork sits; side below 0 is a plain fight.</summary>
        Vector2 At(int i, int n, int side) => Spot(i, n) + new Vector2(side < 0 ? 0 : side == 0 ? -C.forkX.x : C.forkX.x, 0);

        void DrawPath(ChapterData data)
        {
            var c = C; forks = data.fights.Exists(f => f.IsFork); int n = data.fights.Count, from = J.FirstOf(chapter), next = P.Next; UiKit.Clear(path); stops.Clear();
            for (int i = 0; i + 1 < n; i++)
                foreach (int a in Ways(data.fights[i])) foreach (int b in Ways(data.fights[i + 1]))
                {
                    // gold where the player went: through the boss they beat first at a fork
                    bool done = P.Of(from + i).Won && (a < 0 || P.Way(from + i) == a) && (b < 0 || !P.Of(from + i + 1).Won || P.Way(from + i + 1) == b), passed = !done && P.Of(from + i).Won && (a >= 0 || P.Of(from + i + 1).Won);
                    Dots(At(i, n, a), At(i + 1, n, b), done, Size(from + i, next), Size(from + i + 1, next), passed ? c.forkPassed : 1);
                }
            for (int i = 0; i < n; i++) if (data.fights[i].IsFork) MakeFork(data.fights[i], from + i, Spot(i, n), next); else stops.Add(MakeStop(P.Fight(from + i), from + i, Spot(i, n), next));
            foreach (int at in J.SpecialsOf(chapter)) MakeSpecial(J.Step(at), at, n);
        }

        float Size(int i, int next) => i == next && !P.Finished ? C.faceNext : C.face;

        void Dots(Vector2 a, Vector2 b, bool done, float sizeA, float sizeB, float strength = 1)
        {
            var c = C; float len = (b - a).magnitude, from = sizeA * 0.5f + 16, to = len - sizeB * 0.5f - 16; int m = Mathf.Max(1, Mathf.FloorToInt((to - from) / c.dot.y));
            for (int j = 0; j <= m; j++)
            {
                float d = Mathf.Lerp(from, to, j / (float)m); var im = UiKit.Img(path, "Dot", done ? c.dotDone : c.dotAhead, UiKit.Rounded(c.dot.x * 0.5f));
                if (strength < 1) { var dim = im.color; dim.a *= strength; im.color = dim; }
                var r = im.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 1); r.pivot = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(c.dot.x, c.dot.x);
                // a bend between the two, so the row of dots reads as a trail and not as a ruler line
                var side = new Vector2(-(b - a).y, (b - a).x).normalized * Mathf.Sin(d / len * Mathf.PI) * 14f * Mathf.Sign(b.x - a.x);
                r.anchoredPosition = Vector2.Lerp(a, b, d / len) + side;
            }
        }

        Stop MakeStop(ChapterFight f, int i, Vector2 at, int next)
        {
            var c = C; var k = K; var rec = P.Of(i); bool open = P.Open(i), isNext = i == next && !P.Finished, on = i == picked; int n = i;
            var s = new Stop { size = Size(i, next), rt = UiKit.Rect(path, "Stop" + i) };
            Middle(s.rt, new Vector2(0.5f, 1), at, new Vector2(s.size, s.size));
            if (isNext)
            {
                s.glow = UiKit.Img(s.rt, "Glow", c.glow); s.glow.sprite = FxTex.Get(FxShape.Glow); s.glow.type = Image.Type.Simple;
                Middle(s.glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (s.size + 2 * c.glowReach));
            }
            s.face = UiParts.Portrait(s.rt, s.size, () => { app.PickChapterFight(n); }); s.face.rt.name = "Face" + i;
            Middle(s.face.rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s.size, s.size));
            s.face.SetBoss(Data.Bosses[f.bosses[f.bosses.Length - 1].boss]); s.face.SetGreyed(!open);
            if (f.hard) s.face.ring.color = open ? c.hard : Color.Lerp(c.hard, k.ink3, 0.4f);
            if (on)
            {
                float off = c.ring.y; s.ring = UiKit.Img(s.rt, "Picked", k.gold, UiParts.Ring(s.size * 0.5f + off, c.ring.x)); UiKit.Stretch(s.ring.rectTransform, -off, -off, -off, -off);
            }
            var badge = UiKit.Img(s.rt, "Number", c.badgeFill, UiKit.Rounded(c.badge * 0.5f)); Middle(badge.rectTransform, new Vector2(0.86f, 0.12f), Vector2.zero, new Vector2(c.badge, c.badge));
            UiKit.Stretch(UiKit.Img(badge.transform, "Rim", f.hard ? c.hard : open ? k.gold : k.goldDim, UiParts.Ring(c.badge * 0.5f, 2)).rectTransform);
            var num = UiParts.Text(badge.transform, J.Number(i).ToString(), k.smallFont, open ? k.white : k.ink3, true, TextAlignmentOptions.Center, true); UiKit.Stretch(num.rectTransform);

            // who joins here stands on the outer side: greyed until the fight is won
            bool here = P.Owned.Brought.TryGetValue(i, out var came); var who = here ? new[] { came } : P.Brings(i).Heroes; float z = who.Length > 1 ? c.joinFace.y : c.joinFace.x;
            for (int h = who.Length - 1; h >= 0; h--)
            {
                var p = Face(s.rt, who[h], z, here); p.rt.name = "Joins" + i + "-" + h; float off = (s.size + z) * 0.5f + c.joinGap.x + h * c.joinGap.y;
                Middle(p.rt, new Vector2(0.5f, 0.5f), new Vector2(at.x <= 0 ? -off : off, 0), new Vector2(z, z));
            }

            // the words stand on the side the path leaves free
            bool right = at.x <= 0; var w = UiKit.VBox(s.rt, "Words", 4, 0, right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            w.anchorMin = w.anchorMax = new Vector2(right ? 1 : 0, 0.5f); w.pivot = new Vector2(right ? 0 : 1, 0.5f); w.sizeDelta = new Vector2(c.words.x, s.size); float gap = c.words.y + (forks && !AfterPlain(i - J.FirstOf(chapter)) ? c.forkAside.y : 0); w.anchoredPosition = new Vector2(right ? gap : -gap, WordsOff(i - J.FirstOf(chapter), J.chapters[chapter].fights.Count, right));
            var group = w.gameObject.AddComponent<CanvasGroup>(); group.alpha = open ? 1 : c.lockedInk; group.blocksRaycasts = false;
            var line = UiParts.Text(w, f.name, c.nameFont, isNext ? k.gold : open ? k.white : k.ink2, true, right ? TextAlignmentOptions.Left : TextAlignmentOptions.Right, true); UiKit.Le(line.gameObject, flexW: 1);
            if (open || f.hard)
            {
                var row = UiParts.RowBox(w, "Row", 12, right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
                if (open) UiParts.Stars(row, rec.Stars, c.star);
                if (rec.Easier) UiParts.Text(row, "easier", k.smallFont, k.ink2, oneLine: true);
                if (f.hard) HardPill(row);
            }
            return s;
        }

        // The special level: off to the free side of the path beside the fight that opens it (on the forking path the words stand on the right), with its name and stars under it.
        void MakeSpecial(ChapterFight f, int i, int n)
        {
            var c = C; var k = K; bool open = P.Open(i), won = P.Of(i).Won; var near = Spot(J.Opener(i) - J.FirstOf(chapter), n); var at = forks ? new Vector2(-c.specialFork.x, near.y + c.specialFork.y) : new Vector2(near.x <= 0 ? c.special.x : -c.special.x, near.y + c.special.y); float z = c.specialFace;
            var s = new Stop { size = z, rt = UiKit.Rect(path, "Stop" + i) }; Middle(s.rt, new Vector2(0.5f, 1), at, new Vector2(z, z));
            if (open && !won) { s.glow = UiKit.Img(s.rt, "Glow", c.glow); s.glow.sprite = FxTex.Get(FxShape.Glow); s.glow.type = Image.Type.Simple; Middle(s.glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (z + 2 * c.glowReach)); }
            s.face = UiParts.Portrait(s.rt, z, () => app.PickChapterFight(i)); s.face.rt.name = "Face" + i; Middle(s.face.rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(z, z));
            var badge = string.IsNullOrEmpty(f.place) ? null : UiArt.Get("ui-badge-" + f.place); var def = Data.Bosses[f.bosses[0].boss]; if (badge != null) s.face.Set(badge, f.name, def.El); else s.face.SetBoss(def);
            s.face.SetGreyed(!open); if (badge != null) { s.face.ring.enabled = false; s.face.gem.gameObject.SetActive(false); } else if (open) s.face.ring.color = k.gold;
            if (i == picked) { float off = c.ring.y; s.ring = UiKit.Img(s.rt, "Picked", k.gold, UiParts.Ring(z * 0.5f + off, c.ring.x)); UiKit.Stretch(s.ring.rectTransform, -off, -off, -off, -off); }
            for (int d = 1; d <= c.specialDots && !forks; d++)   // a short side trail towards the path
            {
                var im = UiKit.Img(s.rt, "Dot", open ? c.dotDone : c.dotAhead, UiKit.Rounded(c.dot.x * 0.5f)); Middle(im.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((at.x > 0 ? -1 : 1) * (z * 0.5f + 4 + d * c.dot.y), 0), new Vector2(c.dot.x, c.dot.x));
            }
            var w = UiKit.VBox(s.rt, "Words", 2, 0, forks ? TextAnchor.MiddleLeft : TextAnchor.UpperCenter); w.anchorMin = w.anchorMax = new Vector2(0.5f, 0); w.pivot = new Vector2(0.5f, 1); w.sizeDelta = new Vector2(c.words.x * 0.8f, z); w.anchoredPosition = new Vector2(0, -8);
            if (forks) { w.anchorMin = w.anchorMax = new Vector2(1, 0.5f); w.pivot = new Vector2(0, 0.5f); w.anchoredPosition = new Vector2(22, 0); }
            var group = w.gameObject.AddComponent<CanvasGroup>(); group.alpha = open ? 1 : c.lockedInk; group.blocksRaycasts = false;
            UiKit.Le(UiParts.Text(w, f.name, k.bodyFont, open && !won ? k.gold : open ? k.white : k.ink2, true, forks ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, true).gameObject, flexW: 1);
            if (open) UiParts.Stars(UiParts.RowBox(w, "Row", 12, forks ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter), P.Of(i).Stars, c.star * 0.8f);
            stops.Add(s);
        }

        // A fork: its two bosses left and right, the trail through both, and between them the name, the number and the stars.
        void MakeFork(ChapterFight f, int i, Vector2 at, int next)
        {
            var c = C; var k = K; var rec = P.Of(i); bool open = P.Open(i), isNext = i == next && !P.Finished; int way = P.Way(i), picked2 = i == picked ? P.Side(i) : -1;
            for (int n = 0; n < f.sides.Count; n++)
            {
                int side = n; bool beaten = P.OfSide(i, n).Won; var s = new Stop { size = Size(i, next), rt = UiKit.Rect(path, "Stop" + i + "-" + n) };
                Middle(s.rt, new Vector2(0.5f, 1), at + new Vector2(n == 0 ? -c.forkX.x : c.forkX.x, 0), new Vector2(s.size, s.size));
                if (isNext && (picked2 < 0 || picked2 == n))
                {
                    s.glow = UiKit.Img(s.rt, "Glow", c.glow); s.glow.sprite = FxTex.Get(FxShape.Glow); s.glow.type = Image.Type.Simple;
                    Middle(s.glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (s.size + 2 * c.glowReach));
                }
                s.face = UiParts.Portrait(s.rt, s.size, () => app.PickChapterSide(i, side)); s.face.rt.name = "Face" + i + "-" + n;
                Middle(s.face.rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s.size, s.size));
                s.face.SetBoss(Data.Bosses[f.sides[n].boss.boss]); s.face.SetGreyed(!open);
                if (picked2 == n) { float off = c.ring.y; s.ring = UiKit.Img(s.rt, "Picked", k.gold, UiParts.Ring(s.size * 0.5f + off, c.ring.x)); UiKit.Stretch(s.ring.rectTransform, -off, -off, -off, -off); }
                if (beaten) Check(s.rt, new Vector2(0.86f, 0.12f), c.forkCheck);
                stops.Add(s);
            }
            var w = UiKit.VBox(path, "Words" + i, 2, 0, TextAnchor.MiddleCenter); Middle(w, new Vector2(0.5f, 1), at, new Vector2(2 * c.forkX.x - Size(i, next) - 24, c.faceNext));
            var group = w.gameObject.AddComponent<CanvasGroup>(); group.alpha = open ? 1 : c.lockedInk; group.blocksRaycasts = false;
            UiKit.Le(UiParts.Text(w, J.Number(i) + ". " + f.name, c.nameFont, isNext ? k.gold : open ? k.white : k.ink2, true, TextAlignmentOptions.Center, true).gameObject, flexW: 1);
            if (open)
            {
                var row = UiParts.RowBox(w, "Row", 12, TextAnchor.MiddleCenter); if (!rec.Won && isNext) UiParts.Text(row, "Choose one", k.smallFont, k.ink2, oneLine: true); else { UiParts.Stars(row, rec.Stars, c.star); if (rec.Easier) UiParts.Text(row, "easier", k.smallFont, k.ink2, oneLine: true); }
            }
        }

        static void Check(RectTransform on, Vector2 at, float size) { var im = UiKit.Img(on, "Check", Color.white, UiParts.IconSprite(UiIcon.Check)); im.type = Image.Type.Simple; Middle(im.rectTransform, at, Vector2.zero, new Vector2(size, size)); }

        // The two halves of a fork's card: who it is, the one question they ask, and what is different. A tap picks one.
        void FillSides(ChapterFight f, bool open)
        {
            var c = C; var k = K; UiKit.Clear(sides); SideButtons.Clear(); int on = P.Side(picked), at = picked;
            for (int n = 0; n < f.sides.Count; n++)
            {
                int side = n; var s = f.sides[n]; var rec = P.OfSide(picked, n); var d = Data.Bosses[s.boss.boss];
                var box = UiParts.Box(sides, "Side" + n); UiKit.Le(box.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 1); int pad = Mathf.RoundToInt(c.forkPad); UiKit.Vert(box, 10, 0).padding = new RectOffset(pad, pad, pad, pad);
                var b = box.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = box.GetComponent<Image>(); b.interactable = open; b.onClick.AddListener(() => app.PickChapterSide(at, side)); SideButtons.Add(b);
                if (on == n) { var rim = UiKit.Img(box, "Picked", k.gold, UiParts.Ring(k.boxCorner, c.ring.x)); rim.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; UiKit.Stretch(rim.rectTransform); }
                var row = UiParts.RowBox(box, "Who", 14); var face = UiParts.Portrait(row, c.forkFace); face.SetBoss(d); face.SetGreyed(!open); face.disc.raycastTarget = false; if (rec.Won) Check(face.rt, new Vector2(0.86f, 0.12f), c.forkCheck);
                var who = UiParts.Text(row, d.Name.Replace("The ", ""), k.bodyFont, on == n ? k.gold : k.white, true, TextAlignmentOptions.Left); UiKit.Le(who.gameObject, minW: 0, prefW: 0, flexW: 1);
                var ask = UiParts.Text(box, s.ask, c.forkFont, k.white); UiKit.Le(ask.gameObject, minH: c.forkAsk, flexW: 1, flexH: 0);
                var foot = UiParts.RowBox(box, "Twist", 10); UiParts.Pill(foot, s.twist, k.gold);
                if (P.Of(picked).Won) UiParts.Text(box, !rec.Won ? "Not beaten yet" : rec.Moves > 0 ? "Beaten in " + rec.Moves + " moves" : "Beaten on easier", k.smallFont, rec.Won ? k.gold : k.ink3, oneLine: true);
            }
        }

        static void HardPill(Transform row) { var c = C; var p = UiParts.Pill(row, "Hard", c.hard); p.rim.color = c.hard; }

        static void Middle(RectTransform r, Vector2 at, Vector2 offset, Vector2 size)
        {
            var le = r.GetComponent<LayoutElement>(); if (le != null) le.ignoreLayout = true;
            r.anchorMin = r.anchorMax = at; r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = offset; r.sizeDelta = size;
        }

        // ---------------------------------------------------------------- the card

        void FillCard(ChapterData data)
        {
            var c = C; var k = K; var f = J.Step(picked).IsFork ? J.Step(picked) : P.Fight(picked); bool special = J.IsSpecial(picked); var rec = P.Of(picked); bool open = P.Open(picked), fork = f.IsFork;
            cardFaces.gameObject.SetActive(!fork); news.gameObject.SetActive(!fork); sides.gameObject.SetActive(fork); if (fork) FillSides(f, open); else SideButtons.Clear();
            UiKit.Clear(cardFaces); if (f.IsVault) { var p = UiParts.Portrait(cardFaces, c.cardFace); p.Set(UiArt.Get("ui-badge-" + f.place), f.name, 3); p.ring.enabled = false; p.gem.gameObject.SetActive(false); p.SetGreyed(!open); }
            else foreach (var b in f.bosses) { var p = UiParts.Portrait(cardFaces, c.cardFace); p.SetBoss(Data.Bosses[b.boss]); p.SetGreyed(!open); }
            name.text = (special ? "" : J.Number(picked) + ". ") + f.name;
            UiKit.Clear(pills); if (f.hard) HardPill(pills); if (special) UiParts.Pill(pills, "Special", k.gold);
            // a long row of bosses is named by its pictures: their names would not fit beside them
            if (f.IsVault) UiParts.Pill(pills, f.vault.locks + " locks, no boss", k.ink2);
            else if (f.bosses.Length > 2) UiParts.Pill(pills, f.bosses.Length + " bosses", k.ink2);
            else if (!fork) foreach (var b in f.bosses) { string foe = Data.Bosses[b.boss].Name.Replace("The ", ""); UiParts.Pill(pills, f.bosses.Length > 1 ? foe.Split(' ')[foe.Split(' ').Length - 1] : foe, k.ink2); }
            pills.gameObject.SetActive(!fork); if (!fork && f.freeTeam && f.bosses.Length <= 2) UiParts.Pill(pills, "Your team", k.ink2);
            var con = System.Array.Find(Data.Contracts, x => x.Key == f.contract);
            news.text = f.news + (con != null ? " Contract: " + con.Name + "." : "");
            rules.text = (f.IsVault ? "Stars: win, turn " + f.vault.glasses + " hourglasses, " : fork ? "Stars for either: win, no hero falls, " : "Stars: win, no hero falls, ") + f.starMoves + " moves or fewer.";
            best.gameObject.SetActive(rec.Won && !fork); best.text = rec.Easier ? "Won on easier. Win it without for more stars." : "Best: " + rec.Moves + (rec.Moves == 1 ? " move." : " moves.");
            bool shut = !P.ChapterOpen(chapter); locked.gameObject.SetActive(!open); if (!open) locked.text = shut ? "Win chapter " + chapter + " to open chapter " + (chapter + 1) + "." : "Win " + J.Fights[special ? J.Opener(picked) : picked - 1].name + " to open this fight.";
            bool here = P.Owned.Brought.TryGetValue(picked, out var came); var b0 = P.Brings(picked); var who = here ? new[] { came } : b0.Heroes; joins.gameObject.SetActive(who.Length > 0); UiKit.Clear(joinFaces);
            foreach (var h in who) Face(joinFaces, h, c.joinCardFace, true);
            joinLine.text = here ? Names(who, "") + " joined you here." : WhoLine(b0);
            bool choose = open && P.NeedsSide(picked); fight.Interactable = open && !choose; fight.SetLabel(!open ? "Locked" : choose ? "Choose a boss" : f.freeTeam ? "Pick your team" : rec.Won ? "Fight again" : "Fight");
            bool offer = open && P.OfferEasier(picked); easier.SetActive(offer); easier.SetLabel(EasierLabel(data, f)); easierNote.gameObject.SetActive(offer); easierNote.text = EasierNote;
        }

        /// <summary>"Easier: boss health -15%".</summary>
        public static string EasierLabel(ChapterData d, ChapterFight f = null) => f != null && f.IsVault ? "Easier: " + f.vault.easier + " more moves" : "Easier: boss health -" + Mathf.RoundToInt(d.easierHealth * 100) + "%";
        public const string EasierNote = "A win on easier counts one star.";

        void Tick(float dt)
        {
            clock += dt; var c = C;
            foreach (var s in stops)
                if (s.glow != null) { var g = c.glow; if (!MenuMotion.Reduced) g.a *= 1 - c.glowBreathe.x * (0.5f - 0.5f * Mathf.Cos(clock * c.glowBreathe.y * 2 * Mathf.PI)); s.glow.color = g; }
        }
    }
}
