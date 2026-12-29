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

        RectTransform path, cardFaces, pills; UiPill total; TextMeshProUGUI name, news, rules, best, locked, easierNote;
        UiButton fight, easier; readonly List<Stop> stops = new List<Stop>(); int picked; float clock; UiChoice tabs; RectTransform starRow, starFace, joins, joinFaces; TextMeshProUGUI starLine, joinLine; UiBar starBar;

        public ChapterScreen(HeroesApp app) : base(app) { }
        static MenuTuning K => Tuning<MenuTuning>.I;
        static ChapterTuning C => Tuning<ChapterTuning>.I;
        ChapterProgress P => app.Progress;
        JourneyData J => app.Progress.Journey;
        int chapter; UiTitle head;

        /// <summary>The fight the card shows (0 is the first).</summary>
        public int Picked => picked;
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
            starRow = UiParts.RowBox(Card, "Stars", 18); starFace = UiParts.RowBox(starRow, "Face", 0); UiKit.Le(starFace.gameObject, flexW: 0, flexH: 0);
            var starWords = UiKit.VBox(starRow, "Words", 8, 0, TextAnchor.MiddleLeft); UiKit.Le(starWords.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            starLine = UiParts.Text(starWords, "", k.bodyFont, k.ink, oneLine: true); starBar = UiParts.Bar(starWords, k.gold, 0, c.starBar);
            path = UiKit.Rect(Card, "Path"); UiKit.Le(path.gameObject, minH: 900, flexW: 1, flexH: 1);

            var box = UiParts.Box(Card, "Fight"); int pad = Mathf.RoundToInt(c.cardPad); UiKit.Vert(box, 14, 0).padding = new RectOffset(pad, pad, pad, pad);
            var top = UiParts.RowBox(box, "Top", 22);
            cardFaces = UiParts.RowBox(top, "Bosses", 0); UiKit.Le(cardFaces.gameObject, flexW: 0, flexH: 0);
            var words = UiKit.VBox(top, "Words", 8, 0, TextAnchor.MiddleLeft); UiKit.Le(words.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            name = UiParts.Fitted(words, "", c.cardNameFont, k.white, true, TextAlignmentOptions.Left);
            pills = UiParts.RowBox(words, "Pills", 10);
            news = UiParts.Text(box, "", c.cardLineFont, k.white); UiKit.Le(news.gameObject, minH: c.cardLineHeight, flexW: 1, flexH: 0);
            rules = UiParts.Text(box, "", k.smallFont, k.ink2);
            joins = UiParts.RowBox(box, "Joins", 16); joinFaces = UiParts.RowBox(joins, "Faces", 8); UiKit.Le(joinFaces.gameObject, flexW: 0, flexH: 0); joinLine = UiParts.Text(joins, "", k.bodyFont, k.gold, true); UiKit.Le(joinLine.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            best = UiParts.Text(box, "", k.smallFont, k.gold);
            locked = UiParts.Text(box, "", k.smallFont, k.ink2);
            fight = UiParts.Button(box, "Fight", UiStyle.Primary, () => app.PlayChapter(picked), UiIcon.Play); fight.rt.name = "ChapterFight";
            easier = UiParts.Button(box, "", UiStyle.Secondary, () => app.PlayChapter(picked, true)); easier.rt.name = "ChapterEasier";
            easierNote = UiParts.Text(box, "", k.smallFont, k.ink2, align: TextAlignmentOptions.Center);

            var foot = UiParts.RowBox(Card, "Foot");
            UiParts.Button(foot, "Free play", UiStyle.Secondary, () => app.OpenBossSelect(), null, true).rt.name = "ChapterBack";
            UiParts.Button(foot, "Practice", UiStyle.Secondary, () => app.ReplayTutorial(), null, true).rt.name = "ChapterPractice";
            MakeQuitSheet();
            var t = Root.gameObject.AddComponent<UiTicker>(); t.tick = Tick;
        }

        /// <summary>Picks a fight before the page opens; below 0 the next one to win.</summary>
        public void Pick(int i) { picked = Mathf.Clamp(i < 0 ? P.Next : i, 0, Mathf.Max(0, J.Count - 1)); chapter = J.ChapterOf(picked); if (Visible) Rebuild(); }

        /// <summary>The chapter on the page, 0 the first.</summary>
        public int Chapter => chapter;
        /// <summary>Turns to a chapter. A locked one can be looked at. Its next fight is picked, or its first.</summary>
        public void Turn(int to) { chapter = Mathf.Clamp(to, 0, J.chapters.Count - 1); int next = P.Next; picked = J.ChapterOf(next) == chapter ? next : J.Start(chapter); Rebuild(); }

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
            var step = P.NextStep; starRow.gameObject.SetActive(step != null); if (step == null) return;
            UiKit.Clear(starFace); Face(starFace, step.hero, C.joinCardFace, false);
            starLine.text = "<b>" + UiKit.Tint(Names(new[] { step.hero }, ""), K.gold) + "</b> joins at " + step.stars + " stars. You have " + P.Stars + "."; starBar.Set(P.Stars / (double)step.stars);
        }

        static UiPortrait Face(Transform parent, string slug, float size, bool won) { Ownership.Find(slug, out int c, out int i); var p = UiParts.Portrait(parent, size); p.SetHero(c, i); p.SetGreyed(!won); if (!won) p.ring.color = K.goldDim; p.disc.raycastTarget = false; return p; }

        public void Rebuild()
        {
            var data = J.chapters[chapter]; if (data.fights.Count == 0) return;
            head.Set(data.title, data.subtitle); total.SetText(P.StarsOf(chapter) + " of " + 3 * data.fights.Count);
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
            return new Vector2(-c.swing * Mathf.Cos(i * c.turn * 2 * Mathf.PI * 0.5f + 0.3f), -c.pathEnds - i * step);
        }

        // The dots leave a fight under its words or arrive over them where the path turns to that side: the words make room.
        float WordsOff(int i, int n, bool right)
        {
            float x = Spot(i, n).x, near = C.face * 0.7f; bool Side(int j) => j >= 0 && j < n && (right ? Spot(j, n).x - x : x - Spot(j, n).x) > near;
            return Side(i + 1) == Side(i - 1) ? 0 : Side(i + 1) ? C.wordsOff.x : -C.wordsOff.y;
        }

        void DrawPath(ChapterData data)
        {
            var c = C; int n = data.fights.Count, from = J.Start(chapter), next = P.Next; UiKit.Clear(path); stops.Clear();
            for (int i = 0; i + 1 < n; i++) Dots(Spot(i, n), Spot(i + 1, n), P.Of(from + i).Won, Size(from + i, next), Size(from + i + 1, next));
            for (int i = 0; i < n; i++) stops.Add(MakeStop(data.fights[i], from + i, Spot(i, n), next));
        }

        float Size(int i, int next) => i == next && !P.Finished ? C.faceNext : C.face;

        void Dots(Vector2 a, Vector2 b, bool done, float sizeA, float sizeB)
        {
            var c = C; float len = (b - a).magnitude, from = sizeA * 0.5f + 16, to = len - sizeB * 0.5f - 16; int m = Mathf.Max(1, Mathf.FloorToInt((to - from) / c.dot.y));
            for (int j = 0; j <= m; j++)
            {
                float d = Mathf.Lerp(from, to, j / (float)m); var im = UiKit.Img(path, "Dot", done ? c.dotDone : c.dotAhead, UiKit.Rounded(c.dot.x * 0.5f));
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
            w.anchorMin = w.anchorMax = new Vector2(right ? 1 : 0, 0.5f); w.pivot = new Vector2(right ? 0 : 1, 0.5f); w.sizeDelta = new Vector2(c.words.x, s.size); w.anchoredPosition = new Vector2(right ? c.words.y : -c.words.y, WordsOff(i - J.Start(chapter), J.chapters[chapter].fights.Count, right));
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

        static void HardPill(Transform row) { var c = C; var p = UiParts.Pill(row, "Hard", c.hard); p.rim.color = c.hard; }

        static void Middle(RectTransform r, Vector2 at, Vector2 offset, Vector2 size)
        {
            var le = r.GetComponent<LayoutElement>(); if (le != null) le.ignoreLayout = true;
            r.anchorMin = r.anchorMax = at; r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = offset; r.sizeDelta = size;
        }

        // ---------------------------------------------------------------- the card

        void FillCard(ChapterData data)
        {
            var c = C; var k = K; var f = J.Fights[picked]; var rec = P.Of(picked); bool open = P.Open(picked);
            UiKit.Clear(cardFaces); foreach (var b in f.bosses) { var p = UiParts.Portrait(cardFaces, c.cardFace); p.SetBoss(Data.Bosses[b.boss]); p.SetGreyed(!open); }
            name.text = J.Number(picked) + ". " + f.name;
            UiKit.Clear(pills); if (f.hard) HardPill(pills);
            // a long row of bosses is named by its pictures: their names would not fit beside them
            if (f.bosses.Length > 2) UiParts.Pill(pills, f.bosses.Length + " bosses", k.ink2);
            else foreach (var b in f.bosses) { string foe = Data.Bosses[b.boss].Name.Replace("The ", ""); UiParts.Pill(pills, f.bosses.Length > 1 ? foe.Split(' ')[foe.Split(' ').Length - 1] : foe, k.ink2); }
            if (f.freeTeam && f.bosses.Length <= 2) UiParts.Pill(pills, "Your team", k.ink2);
            var con = System.Array.Find(Data.Contracts, x => x.Key == f.contract);
            news.text = f.news + (con != null ? " Contract: " + con.Name + "." : "");
            rules.text = "Stars: win, no hero down, " + f.starMoves + " moves or fewer.";
            best.gameObject.SetActive(rec.Won); best.text = rec.Easier ? "Won on easier. Win it without for more stars." : "Best: " + rec.Moves + (rec.Moves == 1 ? " move." : " moves.");
            bool shut = !P.ChapterOpen(chapter); locked.gameObject.SetActive(!open); if (!open) locked.text = shut ? "Win chapter " + chapter + " to open chapter " + (chapter + 1) + "." : "Win " + J.Fights[picked - 1].name + " to open this fight.";
            bool here = P.Owned.Brought.TryGetValue(picked, out var came); var b0 = P.Brings(picked); var who = here ? new[] { came } : b0.Heroes; joins.gameObject.SetActive(who.Length > 0); UiKit.Clear(joinFaces);
            foreach (var h in who) Face(joinFaces, h, c.joinCardFace, true);
            joinLine.text = here ? Names(who, "") + " joined you here." : WhoLine(b0);
            fight.Interactable = open; fight.SetLabel(!open ? "Locked" : f.freeTeam ? "Pick your team" : rec.Won ? "Fight again" : "Fight");
            bool offer = open && P.OfferEasier(picked); easier.SetActive(offer); easier.SetLabel(EasierLabel(data)); easierNote.gameObject.SetActive(offer); easierNote.text = EasierNote;
        }

        /// <summary>"Easier: boss health -15%".</summary>
        public static string EasierLabel(ChapterData d) => "Easier: boss health -" + Mathf.RoundToInt(d.easierHealth * 100) + "%";
        public const string EasierNote = "A win on easier counts one star.";

        void Tick(float dt)
        {
            clock += dt; var c = C;
            foreach (var s in stops)
                if (s.glow != null) { var g = c.glow; if (!MenuMotion.Reduced) g.a *= 1 - c.glowBreathe.x * (0.5f - 0.5f * Mathf.Cos(clock * c.glowBreathe.y * 2 * Mathf.PI)); s.glow.color = g; }
        }
    }
}
