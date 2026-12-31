using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;
using Heroes.VFX;

namespace Heroes.Presentation
{
    /// <summary>
    /// The end of a fight, top to bottom: the verdict, which fight it was, the boss (broken on a win, whole on a loss), the
    /// stars, the score and the three star rules (a win only), the header and summary, the boss's health left (a loss only),
    /// damage by hero, the fight's numbers with new bests, feats, the best with this team, and the buttons.
    /// The won stars stamp in one by one with a ray burst behind them and the score counts up. The motion plays once and then
    /// holds; with menu motion off (tests) the screen opens on its finished state.
    /// </summary>
    public sealed class ResultsScreen : MenuScreen
    {
        TextMeshProUGUI verdict, header, summary, score, contractNote, parRule, thirdRule, feats, best, launcher;
        UiPill dayPill, bossPill; UiButton copy, primary, easier, other, again, team, toChapter; TextMeshProUGUI nextLine, easierNote; RectTransform way, stripCheck; ChapterOutcome chapter; string copyText; DailyOutcome day; Image bossArt;
        RectTransform stage, scoreRow, ruleRow, damageList, featStrip; CanvasGroup scoreNotes; UiPill scoreBest;
        readonly Image[] ruleIcons = new Image[3];
        UiBar bossLeft; UiSection damageHead; UiStat moves, hit, chain;

        // the fight on screen, and what recording it gave; recorded once per fight
        Game shown, kept; bool saved; BestUpdate update; List<string> earned, newFeats;

        RectTransform starRow; bool paintedStar;
        readonly Image[] starFull = new Image[3], rayA = new Image[3], rayB = new Image[3], glow = new Image[3];
        readonly RectTransform[] starHollow = new RectTransform[3]; readonly MenuFlip[] chips = new MenuFlip[3];
        UiTicker ticker; float t; int starsWon; double scoreTarget;
        Image[] embers; Color emberA, emberB; int chainTarget; bool chainRecord; RectTransform laurel, scoreLaurel;

        public ResultsScreen(HeroesApp app) : base(app) { }

        static MenuTuning K => Tuning<MenuTuning>.I;

        public override void Build(RectTransform frame)
        {
            var k = K; MakePanel(frame, "Results", null, scrim: k.scrimResults);
            int side = Mathf.RoundToInt(k.panelPad), end = Mathf.RoundToInt(k.resPad);
            UiKit.Vert(Card, k.resGap, 0).padding = new RectOffset(side, side, end, end);

            verdict = UiParts.Text(Card, "", k.verdictFont, k.white, true, TextAlignmentOptions.Center, true); verdict.characterSpacing = k.verdictSpacing;
            verdict.enableVertexGradient = true;
            var pills = UiParts.RowBox(Card, "Context", 12, TextAnchor.MiddleCenter);
            dayPill = UiParts.Pill(pills, ""); bossPill = UiParts.Pill(pills, "", k.ink2);

            BuildStage();

            scoreRow = UiParts.RowBox(Card, "Score", 20, TextAnchor.MiddleCenter);
            score = UiParts.Text(scoreRow, "", Tuning<UiKitTuning>.I.scoreFont, k.white, true, TextAlignmentOptions.Center, true);
            var notes = Hugging(scoreRow, "Notes", 16); scoreNotes = notes.gameObject.AddComponent<CanvasGroup>();
            scoreBest = UiParts.GoldPill(notes);
            // a new best score wears the painted laurel beside its pill, stamped in as the count lands
            var crown = UiArt.Get("ui-record-laurel");
            if (crown != null)
            {
                // a place of its own in the row (a contract note may follow), lower than the picture so the row stays as tall as it was
                float cw = k.resScoreLaurel; scoreLaurel = UiKit.Rect(notes, "ScoreLaurel"); UiKit.Le(scoreLaurel.gameObject, minW: cw, minH: 40, prefW: cw, prefH: 40, flexW: 0, flexH: 0);
                var ci = UiKit.Img(scoreLaurel, "Laurel", Color.white, crown); ci.type = Image.Type.Simple; ci.preserveAspect = true; var cl = ci.rectTransform; cl.anchorMin = cl.anchorMax = cl.pivot = new Vector2(0.5f, 0.5f); cl.anchoredPosition = Vector2.zero; cl.sizeDelta = new Vector2(cw, cw);
                var cs = UiKit.Img(scoreLaurel, "Star", k.gold, UiKit.Star(false)); cs.type = Image.Type.Simple; var cr = cs.rectTransform;
                cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0.5f, 0.5f); cr.anchoredPosition = new Vector2(0, cw * 0.04f); cr.sizeDelta = new Vector2(cw * 0.42f, cw * 0.42f);
            }
            contractNote = UiParts.Text(notes, "", k.bodyFont, k.ink2, oneLine: true);

            ruleRow = UiParts.RowBox(Card, "StarRules", 30, TextAnchor.MiddleCenter);
            Rule(0, "Win"); parRule = Rule(1, ""); thirdRule = Rule(2, "No hero fell");

            header = UiParts.Fitted(Card, "", k.resHeadFont, k.white, true, TextAlignmentOptions.Center);
            summary = UiParts.Fitted(Card, "", k.bodyFont, k.ink2, false, TextAlignmentOptions.Center);
            bossLeft = UiParts.Bar(Card, k.bossLeftFill, 0, k.bossLeftHeight, true);

            damageHead = UiParts.Section(Card, "Damage by hero");
            damageList = UiKit.VBox(Card, "Damage", 0);

            UiParts.Section(Card, "This fight");
            var tiles = UiParts.RowBox(Card, "Tiles", 12);
            moves = UiParts.StatTile(tiles, "Moves", ""); hit = UiParts.StatTile(tiles, "Biggest hit", ""); chain = UiParts.StatTile(tiles, "Longest chain", "");
            // the record stamp in the tile's lower right corner: a star in a laurel, or in a gold ring until the laurel is painted
            float lz = k.resLaurelSize; laurel = UiKit.Rect(chain.rt, "Record"); laurel.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            laurel.anchorMin = laurel.anchorMax = new Vector2(1, 0); laurel.pivot = new Vector2(0.5f, 0.5f); laurel.sizeDelta = new Vector2(lz, lz); laurel.anchoredPosition = new Vector2(-lz * 0.5f - 8, lz * 0.5f + 6);
            var wreath = UiArt.Get("ui-record-laurel");
            var ring = UiKit.Img(laurel, "Laurel", wreath != null ? Color.white : k.gold, wreath != null ? wreath : UiParts.Ring(lz * 0.5f, 3)); ring.preserveAspect = wreath != null; UiKit.Stretch(ring.rectTransform);
            var dot = UiKit.Img(laurel, "Star", k.gold, UiKit.Star(false)); dot.type = Image.Type.Simple; var dr = dot.rectTransform;
            dr.anchorMin = dr.anchorMax = dr.pivot = new Vector2(0.5f, 0.5f); dr.anchoredPosition = Vector2.zero; dr.sizeDelta = new Vector2(lz * 0.5f, lz * 0.5f);
            laurel.gameObject.SetActive(false);

            var strip = UiKit.Img(Card, "Feats", k.featFill, UiKit.Rounded(16)); featStrip = strip.rectTransform;
            var h = UiKit.Horz(featStrip, 14, 0); h.childForceExpandHeight = false; h.padding = new RectOffset(20, 20, 12, 12); UiKit.Le(featStrip.gameObject, flexW: 1, flexH: 0);
            var rim = UiKit.Img(featStrip, "Rim", k.featRim, UiParts.Ring(16, 2)); rim.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; UiKit.Stretch(rim.rectTransform);
            UiParts.Star(featStrip, true, k.featStar);
            feats = UiParts.Text(featStrip, "", k.bodyFont, k.ink, align: TextAlignmentOptions.Left); UiKit.Le(feats.gameObject, minW: 0, prefW: 0, flexW: 1);

            best = UiParts.Fitted(Card, "", k.smallFont, k.ink3, false, TextAlignmentOptions.Center);
            launcher = UiParts.Fitted(Card, "Launcher fight: bests and feats are not saved", k.smallFont, k.ink3, false, TextAlignmentOptions.Center);

            way = UiParts.RowBox(Card, "Way", 14, TextAnchor.MiddleCenter);
            nextLine = UiParts.Text(Card, "", k.bodyFont, k.ink, align: TextAlignmentOptions.Center);
            primary = UiParts.Button(Card, "Fight again", UiStyle.Primary, () => { if (chapter != null && chapter.Won && (chapter.NextOpen || chapter.Last || chapter.Special)) Leave(app.NextChapterFight, chapter.NextOpen && !app.Journey.Fights[chapter.Index + 1].IsFork && app.Journey.Fights[chapter.Index + 1].freeTeam); else Leave(app.FightAgain); }, UiIcon.Play); primary.rt.name = "ResultsPrimary";
            easier = UiParts.Button(Card, "", UiStyle.Secondary, () => app.RetryEasier()); easier.rt.name = "ResultsEasier";
            easierNote = UiParts.Text(Card, ChapterScreen.EasierNote, k.smallFont, k.ink2, align: TextAlignmentOptions.Center);
            other = UiParts.Button(Card, "", UiStyle.Secondary, () => Leave(app.FaceOther, true)); other.rt.name = "ResultsOther";
            var foot = UiParts.RowBox(Card, "Foot");
            again = UiParts.Button(foot, "Fight again", UiStyle.Secondary, () => Leave(app.FightAgain), UiIcon.Restart, small: true); again.rt.name = "ResultsAgain";
            team = UiParts.Button(foot, "Change team", UiStyle.Secondary, () => Leave(app.OpenTeamPick, true), UiIcon.Team, small: true);
            toChapter = UiParts.Button(foot, "Journey", UiStyle.Secondary, () => Leave(() => app.OpenChapter()), null, small: true); toChapter.rt.name = "ResultsChapter";
            copy = UiParts.Button(foot, "Copy result", UiStyle.Secondary, () =>
            {
                GUIUtility.systemCopyBuffer = copyText;
                copy.SetLabel(GUIUtility.systemCopyBuffer == copyText ? "Copied" : "Copy failed");
            }, UiIcon.Copy, small: true);
            ticker = Root.gameObject.AddComponent<UiTicker>(); ticker.tick = Tick; ticker.enabled = false;
        }

        // The boss picture with the star row over its foot. Its height is set in Present, because either part can be missing.
        void BuildStage()
        {
            var k = K; var u = Tuning<UiKitTuning>.I;
            stage = UiKit.Rect(Card, "Stage");
            bossArt = UiKit.Img(stage, "BossArt", Color.white); bossArt.preserveAspect = true; bossArt.type = Image.Type.Simple;
            var ar = bossArt.rectTransform; ar.anchorMin = new Vector2(0, 1); ar.anchorMax = Vector2.one; ar.pivot = new Vector2(0.5f, 1); ar.sizeDelta = new Vector2(0, k.resArtHeight); ar.anchoredPosition = Vector2.zero;
            // embers in the boss's colour drift up behind the stars while they land: the last of the fight
            embers = new Image[Mathf.Max(0, k.resEmbers)];
            for (int i = 0; i < embers.Length; i++)
            {
                embers[i] = UiKit.Img(stage, "Ember" + i, Color.clear); embers[i].sprite = Heroes.VFX.FxTex.Get(FxShape.Glow); embers[i].type = Image.Type.Simple;
                var er = embers[i].rectTransform; er.anchorMin = er.anchorMax = new Vector2(0.5f, 0); er.pivot = new Vector2(0.5f, 0.5f);
                embers[i].gameObject.SetActive(false);
            }
            starRow = UiKit.Rect(stage, "Stars"); starRow.anchorMin = Vector2.zero; starRow.anchorMax = new Vector2(1, 0); starRow.pivot = new Vector2(0.5f, 0); starRow.sizeDelta = new Vector2(0, u.starSize); starRow.anchoredPosition = Vector2.zero;
            var art = UiArt.Get("ui-star-result"); paintedStar = art != null;
            for (int i = 0; i < 3; i++)
            {
                var slot = UiKit.Rect(starRow, "Star" + i); slot.anchorMin = slot.anchorMax = slot.pivot = new Vector2(0.5f, 0.5f); slot.sizeDelta = new Vector2(u.starSize, u.starSize);
                slot.anchoredPosition = new Vector2((i - 1) * (u.starSize + u.starGap), 0);
                if (i == 1) slot.localScale = new Vector3(k.resMiddleStar, k.resMiddleStar, 1);
                // behind the rays: a soft gold glow, starGlowSize across, that blooms as the star lands
                glow[i] = Centred(slot, "Glow", Heroes.VFX.FxTex.Get(FxShape.Glow), u.starGlow, 0);
                glow[i].rectTransform.sizeDelta = new Vector2(u.starGlowSize, u.starGlowSize);
                rayA[i] = Centred(slot, "RaysA", Heroes.VFX.FxTex.Get(FxShape.Star), u.starRays, 0);
                rayB[i] = Centred(slot, "RaysB", Heroes.VFX.FxTex.Get(FxShape.Star), u.starRays, 45);
                chips[i] = new MenuFlip(slot, "flip-star-land", Vector2.one * u.starSize * u.starChips);
                var hollow = UiParts.Star(slot, false, u.starSize); hollow.name = "Hollow"; UiKit.Stretch(hollow); starHollow[i] = hollow;
                starFull[i] = Centred(slot, "Full", art != null ? art : UiKit.Star(false), StarColour, 0); starFull[i].preserveAspect = true;
            }
        }

        // The painted star brings its own gold; the drawn one is white and takes the colour.
        Color StarColour => paintedStar ? Color.white : Tuning<UiKitTuning>.I.starWon;

        // A row inside a row that is only as wide as what is in it (a plain RowBox would take a share of the width).
        static RectTransform Hugging(Transform parent, string name, float spacing) { var r = UiParts.RowBox(parent, name, spacing); UiKit.Le(r.gameObject, flexW: 0, flexH: 0); return r; }

        TextMeshProUGUI Rule(int i, string words)
        {
            var box = Hugging(ruleRow, "Rule" + i, 8); ruleIcons[i] = UiParts.Icon(box, UiIcon.Check, K.resRuleIcon);
            return UiParts.Text(box, words, K.smallFont, K.ink2, oneLine: true);
        }

        static Image Centred(Transform parent, string name, Sprite sprite, Color c, float angle)
        {
            var im = UiKit.Img(parent, name, c); im.sprite = sprite; im.type = Image.Type.Simple;
            var r = im.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero;
            float s = Tuning<UiKitTuning>.I.starSize; r.sizeDelta = new Vector2(s, s); r.localRotation = Quaternion.Euler(0, 0, angle);
            return im;
        }

        /// <summary>
        /// The bests and feats of a finished fight. With save on it records them like a real result. With save off (Fight Launcher
        /// fights are tools, not play) it only reads: nothing is written, and nothing is called a new best or a new feat.
        /// </summary>
        public static BestUpdate Tally(SettingsStore store, Game g, bool save, out List<string> earned, out List<string> fresh)
        {
            string key = store.BestKeyFor(g);
            earned = Rules.FeatsEarned(g);
            if (save)
            {
                var u = store.RecordFight(key, g.won, g.score, g.stars, g.made, g.bestHit, g.maxChain);
                fresh = store.AddFeats(earned);
                return u;
            }
            fresh = new List<string>();
            return new BestUpdate { Best = store.GetBest(key) ?? new BestRecord() };
        }

        /// <summary>Records the bests and feats of a fight, once, before the results show; Present then tells what was new.</summary>
        public void Keep(Game g, bool save)
        {
            if (ReferenceEquals(kept, g)) return;
            kept = g; update = Tally(Store, g, save, out earned, out newFeats);
        }

        /// <summary>Fill the screen from a finished fight. Records the best and the feats once per fight, unless save is off.</summary>
        public void Present(Game g, DailyOutcome day, bool save = true, ChapterOutcome chapter = null)
        {
            this.chapter = chapter; this.day = day; bool saving = save; if (chapter != null || day != null) save = false;   // the chapter and today's fight keep their own results: their bosses have other numbers, so they are no bests
            bool fresh = false;
            if (!ReferenceEquals(shown, g)) { shown = g; fresh = true; saved = saving; } Keep(g, save);
            var k = K; var u = update;

            verdict.text = g.won ? "VICTORY" : "DEFEAT";
            Color top = g.won ? k.verdictWinTop : k.verdictLossTop, low = g.won ? k.verdictWinBottom : k.verdictLossBottom;
            verdict.colorGradient = new VertexGradient(top, top, low, low);
            dayPill.SetActive(day != null); if (day != null) dayPill.SetText(Over ? "The fight of " + FightText.ShortDate(day.Day) : "Today's fight, " + FightText.ShortDate(day.Day));
            bossPill.SetText(g.single ? "vs " + g.boss.D.Name : "Boss run");

            var art = HeroArtLibrary.BossArt(g.boss.D.Name);
            var place = g.vault == null ? null : UiArt.Get(g.won ? "vault-door-open" : "vault-door");
            bossArt.sprite = place != null ? place : art == null ? null : g.won ? art.broken : art.figure;
            bool pictured = bossArt.sprite != null; bossArt.gameObject.SetActive(pictured);
            // stars, score and the star rules belong to a win
            float stars = Tuning<UiKitTuning>.I.starSize, height = !g.won ? k.resArtHeight : pictured ? k.resArtHeight + stars - k.resStarOverlap : stars;
            starRow.gameObject.SetActive(g.won); scoreRow.gameObject.SetActive(g.won); ruleRow.gameObject.SetActive(g.won);
            UiKit.Le(stage.gameObject, minH: height, prefH: height, flexW: 1, flexH: 0); stage.gameObject.SetActive(g.won || pictured);
            string note = FightText.ContractNote(g);
            scoreBest.SetActive(u.NewScore); if (scoreLaurel != null) scoreLaurel.gameObject.SetActive(u.NewScore); contractNote.text = note; contractNote.gameObject.SetActive(note.Length > 0);
            scoreNotes.gameObject.SetActive(u.NewScore || note.Length > 0);
            Met(0, g.won); Met(1, g.made <= g.par); Met(2, g.vault != null ? g.vault.Turned >= g.vault.Glasses : !g.fell); thirdRule.text = g.vault != null ? g.vault.Glasses + " hourglasses" : "No hero fell"; parRule.text = g.par + " moves or fewer";

            header.text = FightText.Header(g); summary.text = FightText.Summary(g);
            bossLeft.rt.gameObject.SetActive(!g.won && g.vault == null); bossLeft.Set(g.boss.Hp / g.boss.Max);
            FillDamage(g); damageHead.rt.gameObject.SetActive(g.vault == null); damageList.gameObject.SetActive(g.vault == null);   // there is nobody to hurt in a vault
            moves.Set(MenuText.Count(g.made), u.NewMoves || day != null && day.Saved && day.Won && day.Before.Won && day.Moves < day.Before.Moves ? "new best" : null);
            if (g.vault != null) { hit.label.text = "Hourglasses"; hit.Set(MenuText.Count(g.vault.Turned)); } else { hit.label.text = "Biggest hit"; } if (g.vault == null) hit.Set(MenuText.Count(g.bestHit), u.NewHit ? "new best" : null);
            chainTarget = g.maxChain; chainRecord = u.NewChain;
            var bc = HeroesPalette.Boss(g.boss.D.Name); emberA = bc != null ? bc.accent : k.gold; emberB = bc != null ? bc.second : k.gold;
            FillFeats(g);
            best.text = FightText.BestLine(u.Best); launcher.gameObject.SetActive(!saved);

            copy.SetActive(day != null);
            copy.SetLabel("Copy result");
            if (day != null) copyText = FightText.DailyText(day.Day, g, null, DailyWords.CopyLine(day));   // no Lab switch counts in it
            ShowChapter(g); ShowDay();
            starsWon = Mathf.Clamp(chapter != null ? chapter.Stars : g.stars, 0, 3); scoreTarget = g.score;
            if (g.won && fresh && MenuMotion.Plays) { t = 0; ticker.enabled = true; Apply(); }
            else { ticker.enabled = false; t = 1e6f; Apply(); }
        }

        /// <summary>Midnight passed since this fight of the day began: a new one waits.</summary>
        bool Over => day != null && day.Day.Ds != DailyFight.Today().Ds;

        // Today's fight: how it compares with the best of the day, and the two ways on. Its moves say it all, so there is no score.
        void ShowDay()
        {
            team.SetLabel(day != null ? "Today's fight" : "Change team"); if (day == null) return; var k = K;
            scoreRow.gameObject.SetActive(false); featStrip.gameObject.SetActive(false); best.gameObject.SetActive(false); nextLine.gameObject.SetActive(true);
            nextLine.text = "<b>" + UiKit.Tint(DailyWords.Compare(day), k.gold) + "</b>" + (Over ? "\nA new day has begun, with a new fight." : "");
            primary.SetLabel(Over ? "Today's fight" : "Fight again"); team.SetActive(!Over); launcher.gameObject.SetActive(false);
        }

        // a hero the win brought, or a choice of heroes, comes before the way out that was pressed
        void Leave(System.Action to, bool toTeam = false) { if (chapter != null) app.AfterNews(to, toTeam); else to(); }

        /// <summary>What a chapter fight says and offers in place of the bests: its name, the next fight, and Easier after enough losses.</summary>
        void ShowChapter(Game g)
        {
            bool on = chapter != null; var o = chapter; var d = on ? app.Journey.Chapter(o.Index) : null; var fights = app.Journey.Fights; var k = K;
            bool next = on && o.Won && (o.NextOpen || o.Last || o.Special);
            again.SetActive(next); toChapter.SetActive(on); team.SetActive(!on || app.Journey.Step(o.Index).freeTeam && app.Progress.Open(o.Index)); easier.SetActive(on && o.OfferEasier); bool swap = on && !o.Won && app.OtherBoss >= 0; other.SetActive(swap); if (swap) other.SetLabel("Face the " + Data.Bosses[app.OtherBoss].Name.Replace("The ", "") + " instead"); easierNote.gameObject.SetActive(on && o.OfferEasier); nextLine.gameObject.SetActive(on);
            // the pages of new heroes come before the way on (HeroesApp.AfterNews), so the button names the first of them
            var unmet = on ? app.Progress.Unmet : null;
            primary.SetLabel(!on ? "Fight again" : !next ? "Try again" : app.Progress.Owned.PendingFight >= 0 ? "Choose a hero" : unmet.Count > 0 ? "Meet " + ChapterScreen.Names(new[] { unmet[0] }, "") : o.Last || o.Special ? "See the journey" : o.NextOpen && fights[o.Index + 1].IsFork ? "Choose a boss" : "Next fight");
            way.gameObject.SetActive(on && o.Won && o.NextOpen); best.gameObject.SetActive(!on); if (!on) return;
            var f = app.ChapterFightOn ?? app.Journey.Step(o.Index);
            bossPill.SetText(o.Special ? "Special level: " + f.name : "Fight " + app.Journey.Number(o.Index) + ": " + f.name);
            dayPill.SetActive(o.WithEasier); dayPill.SetText(o.Won ? "Won on easier" : "Easier");
            if (o.Won && o.WithEasier) { ruleRow.gameObject.SetActive(false); summary.text = "A win on easier counts one star. Win it without for up to three."; }
            else if (o.Won && g.lab.nocasts) summary.text = Rules.Living(g).Count + " of 5 heroes standing.";   // no word of abilities before they are there
            // the score is the normal game's: here the stars say it, so the row is gone and the page stays short
            scoreRow.gameObject.SetActive(false); featStrip.gameObject.SetActive(false);
            easier.SetLabel(ChapterScreen.EasierLabel(d, f));
            string came = o.Choice ? "You can choose a new hero." : o.Joined.Count > 0 ? ChapterScreen.Names(o.Joined, "and") + (o.Joined.Count > 1 ? " join you." : " joins you.") : "";
            bool news = came.Length > 0;    // a hero comes: the next fight's lesson is left to the path and the coach, so two lines are enough
            nextLine.text = !o.Won ? f.news
                : o.Last ? (app.Progress.Finished ? "That was the last fight. You have " + app.Progress.Stars + " of " + System.Linq.Enumerable.Sum(System.Linq.Enumerable.Range(0, app.Journey.chapters.Count), app.Progress.StarsIn) + " stars." : "That was the last fight.")
                : o.Special && o.Saved ? "The way on waits where you left it. You have " + app.Progress.Stars + " stars."
                : !o.NextOpen ? "This fight was not saved."
                : "Next: " + UiKit.Tint(fights[o.Index + 1].name, fights[o.Index + 1].hard ? Tuning<ChapterTuning>.I.hard : k.gold) + (fights[o.Index + 1].hard ? ", a hard fight. " : ". ") + (news ? "" : fights[o.Index + 1].news);
            if (o.Won && o.NextOpen)
            {
                string won = o.EndsChapter ? "Chapter " + (app.Journey.ChapterOf(o.Index) + 1) + " is won!" : "";
                if (won.Length > 0) { if (news) came += " " + won; else nextLine.text = UiKit.Tint(won, k.gold) + " " + nextLine.text; }
                FillStrip(o.Index); string who = ChapterScreen.WhoLine(app.Progress.Brings(o.Index + 1)); if (who.Length > 0) nextLine.text += (news ? "" : "\n") + UiKit.Tint(who, k.gold);
            }
            // the win that opens the special level beside the path says so, until that level is won
            foreach (int beside in app.Journey.SpecialsOf(app.Journey.ChapterOf(o.Index))) if (o.Won && o.Saved && !news && app.Journey.Opener(beside) == o.Index && !app.Progress.Of(beside).Won) nextLine.text += "\n" + UiKit.Tint(app.Journey.Step(beside).name + " is open too, a special level.", k.gold);
            if (news) nextLine.text = "<b>" + UiKit.Tint(came, k.gold) + "</b>\n" + nextLine.text;
        }

        // The way on, as the path shows it: the won fight with a check, the next one lit, and who can be won there.
        void FillStrip(int won)
        {
            var c = Tuning<ChapterTuning>.I; var fights = app.Journey.Fights; UiKit.Clear(way); var next = fights[won + 1].IsFork ? fights[won + 1] : app.Progress.Fight(won + 1);
            UiPortrait Boss(ChapterFight f, float size) { var p = UiParts.Portrait(way, size); p.SetBoss(Data.Bosses[f.bosses[f.bosses.Length - 1].boss]); return p; }
            var was = Boss(app.ChapterFightOn ?? fights[won], c.stripFace.x); was.SetGreyed(true); was.ring.color = c.dotDone;
            var check = UiKit.Img(was.rt, "Check", Color.white, UiParts.IconSprite(UiIcon.Check)); check.type = Image.Type.Simple; stripCheck = check.rectTransform; Place(stripCheck, new Vector2(0.86f, 0.14f), c.stripCheck);
            for (int i = 0; i < c.stripDots; i++) { var d = UiKit.Img(way, "Dot", c.dotDone, UiKit.Rounded(c.dot.x * 0.5f)); UiKit.Le(d.gameObject, minW: c.dot.x, minH: c.dot.x, prefW: c.dot.x, prefH: c.dot.x, flexW: 0, flexH: 0); }
            if (next.IsFork)
            {
                for (int i = 0; i < next.sides.Count; i++) { if (i > 0) UiParts.Text(way, "or", K.bodyFont, K.ink, true, oneLine: true); var p = UiParts.Portrait(way, c.stripFace.y); p.SetBoss(Data.Bosses[next.sides[i].boss.boss]); p.ring.color = K.gold; }
                return;
            }
            var to = Boss(next, c.stripFace.y); to.ring.color = next.hard ? c.hard : K.gold;
            var glow = UiKit.Img(to.rt, "Glow", c.glow, Heroes.VFX.FxTex.Get(FxShape.Glow)); glow.type = Image.Type.Simple; Place(glow.rectTransform, new Vector2(0.5f, 0.5f), c.stripFace.y + c.glowReach); glow.transform.SetAsFirstSibling();
            foreach (var slug in app.Progress.Brings(won + 1).Heroes) { Ownership.Find(slug, out int col, out int pick); UiParts.Portrait(way, c.stripFace.z).SetHero(col, pick); }
        }
        static void Place(RectTransform r, Vector2 at, float size) { r.anchorMin = r.anchorMax = at; r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(size, size); }

        void Met(int i, bool yes) { ruleIcons[i].sprite = UiParts.IconSprite(yes ? UiIcon.Check : UiIcon.Cross); }

        // One row per hero: face, name, bar against the top hitter, damage, and who led or fell.
        void FillDamage(Game g)
        {
            var k = K; var d = app.Damage; UiKit.Clear(damageList);
            damageHead.SetCount(d.Total > 0 ? MenuText.Count(d.Total) + " total" : null);
            foreach (var h in g.team)
            {
                var row = UiParts.RowBox(damageList, "Hero" + h.Slot, 14); UiKit.Le(row.gameObject, minH: k.dmgRowHeight, prefH: k.dmgRowHeight, flexW: 1, flexH: 0);
                bool down = h.Hp <= 0, led = d.IsTop(h);
                var face = UiParts.Portrait(row, k.dmgFace); face.SetHero(h.C, h.Pick); face.SetGreyed(down);
                Cell(UiParts.Fitted(row, FightText.FirstName(h.Name), k.dmgNameFont, k.white, true, TextAlignmentOptions.Left), k.dmgNameWidth);
                UiParts.Bar(row, UiParts.Element(h.C), d.Top > 0 ? d.Of(h) / d.Top : 0);
                Cell(UiParts.Fitted(row, MenuText.Count(d.Of(h)), k.dmgValueFont, k.white, true, TextAlignmentOptions.Right), k.dmgValueWidth);
                Cell(UiParts.Text(row, led ? "Top hitter" : g.friend == h.Slot ? "In the cage" : h.Bench ? "Benched" : down ? Rules.IsWounded(g, h) ? "Wounded" : "Fell" : "", k.smallFont, led ? k.gold : k.ink3, align: TextAlignmentOptions.Left, oneLine: true), k.dmgTagWidth);
            }
        }

        static void Cell(TextMeshProUGUI text, float width) { UiKit.Le(text.gameObject, minW: width, prefW: width, flexW: 0); }

        // New feats in gold first, then the ones this fight earned again. One new feat is told in full, more are only named.
        void FillFeats(Game g)
        {
            var k = K; featStrip.gameObject.SetActive(earned.Count > 0); if (earned.Count == 0) return;
            var lines = new List<string>(); var again = new List<string>(); var fresh = new List<string>(); string one = "";
            foreach (var h in g.team)
            {
                if (newFeats.Contains(h.Name)) { fresh.Add(FightText.FirstName(h.Name)); one = FightText.FeatLine(h); }
                else if (earned.Contains(h.Name)) again.Add(FightText.FirstName(h.Name));
            }
            string Gold(string s) => "<b>" + UiKit.Tint(s, k.gold) + "</b> ";
            if (fresh.Count > 0) lines.Add(Gold(fresh.Count == 1 ? "New feat:" : "New feats:") + (fresh.Count == 1 ? one : string.Join(", ", fresh)));
            if (again.Count > 0) lines.Add(Gold(fresh.Count > 0 ? "Earned again:" : again.Count == 1 ? "Feat earned:" : "Feats earned:") + string.Join(", ", again));
            feats.text = string.Join("\n", lines);
        }

        // Text has no size while its screen is off, so the widths are settled here, before the first frame is drawn.
        protected override void OnHide() { foreach (var c in chips) c?.Free(); }

        protected override void OnShow()
        {
            // A loss hides the score, and text that was never switched on has no font material to measure with.
            if (score != null && score.gameObject.activeInHierarchy)
            {
                float w = Mathf.Ceil(score.GetPreferredValues(MenuText.Count(scoreTarget)).x) + 2;
                UiKit.Le(score.gameObject, minW: w, prefW: w, flexW: 0);   // as wide as the final score, so the row stands still while it counts
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(Card);
        }

        static float StampFrom { get { var k = Tuning<UiKitTuning>.I; return k.starFirst + 2 * k.starStep + k.starPopTime; } }

        void Tick(float dt)
        {
            var k = Tuning<UiKitTuning>.I;
            float before = t;
            t += dt; Apply();
            // one star sound as each won star appears (only the animated count-up gets here, so a held screen stays quiet)
            for (int i = 0; i < starsWon; i++) { float at = k.starFirst + i * k.starStep; if (before < at && t >= at) Heroes.Presentation.Audio.HeroesAudio.Star(i); }
            float end = Mathf.Max(k.countDelay + k.countTime + k.scorePunchTime, k.starFirst + 2 * k.starStep + Mathf.Max(k.starPopTime, k.starRayTime));
            end = Mathf.Max(end, StampFrom + Tuning<ChapterTuning>.I.stripStamp.x);
            end = Mathf.Max(end, ChainFrom + K.resChainTime + K.resStampTime, K.resEmberTime.x + K.resEmberTime.y);
            if (t > end) { t = 1e6f; Apply(); ticker.enabled = false; }
        }

        /// <summary>Draws the stars and score at time t since the screen opened. A huge t is the finished, held state.</summary>
        void Apply()
        {
            var k = Tuning<UiKitTuning>.I; bool reduced = MenuMotion.Reduced;
            if (stripCheck != null)
            {
                var c = Tuning<ChapterTuning>.I; float s = Mathf.Clamp01((t - StampFrom) / Mathf.Max(0.01f, c.stripStamp.x)), z = s <= 0 ? 0 : reduced ? 1 : Mathf.Lerp(c.stripStamp.y, 1, Ease.OutCubic(s)); stripCheck.localScale = new Vector3(z, z, 1);
            }
            for (int i = 0; i < 3; i++)
            {
                bool won = i < starsWon;
                starFull[i].gameObject.SetActive(won);
                if (!won) { starHollow[i].gameObject.SetActive(true); rayA[i].gameObject.SetActive(false); rayB[i].gameObject.SetActive(false); glow[i].gameObject.SetActive(false); chips[i].Show(-1, Color.white); continue; }
                float start = k.starFirst + i * k.starStep;
                float q = (t - start) / Mathf.Max(0.01f, k.starPopTime);
                starHollow[i].gameObject.SetActive(q < 1);   // gone once the won star covers its place, so its corners never show past the painted one
                var fr = starFull[i].rectTransform;
                if (q <= 0) { fr.localScale = Vector3.zero; }
                else
                {
                    float sc = reduced ? 1f : Mathf.Lerp(k.starPopFrom, 1f, Ease.OutCubic(q));
                    fr.localScale = new Vector3(sc, sc, 1);
                    var c = StarColour; c.a *= Ease.OutCubic(q * 2f); starFull[i].color = c;
                }
                // the rays flash out from the star as it lands, turning a little, then fade
                float land = start + k.starPopTime * 0.55f;
                float r = (t - land) / Mathf.Max(0.01f, k.starRayTime);
                bool rays = r > 0 && r < 1; chips[i].Show(reduced ? -1 : t - land, Color.white);
                rayA[i].gameObject.SetActive(rays); rayB[i].gameObject.SetActive(rays); glow[i].gameObject.SetActive(rays);
                if (rays)
                {
                    var gc = k.starGlow; gc.a *= 1f - Ease.InQuad(r); glow[i].color = gc;
                    float gs = 0.7f + 0.3f * Ease.OutCubic(r); glow[i].rectTransform.localScale = new Vector3(gs, gs, 1);
                    float rs = 0.6f + (k.starRayScale - 0.6f) * Ease.OutCubic(r);
                    var rc = k.starRays; rc.a *= 1f - Ease.InQuad(r);
                    rayA[i].color = rc; rayB[i].color = rc;
                    rayA[i].rectTransform.localScale = new Vector3(rs, rs, 1); rayB[i].rectTransform.localScale = new Vector3(rs * k.starRayInner, rs * k.starRayInner, 1);
                    rayA[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 25f * r); rayB[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45f - 25f * r);
                }
            }
            // score: counts from 0 with an ease out, then a small punch when it lands; the contract note and the New best pill come with the landing
            float p = Mathf.Clamp01((t - k.countDelay) / Mathf.Max(0.01f, k.countTime));
            bool landed = p >= 1;
            score.text = MenuText.Count(landed ? scoreTarget : scoreTarget * Ease.OutCubic(p));
            scoreNotes.alpha = landed ? 1 : 0;   // they hold their room from the start, so nothing moves when they appear
            float pq = (t - k.countDelay - k.countTime) / Mathf.Max(0.01f, k.scorePunchTime);
            float punch = !reduced && pq > 0 && pq < 1 ? 1f + k.scorePunch * Mathf.Sin(Mathf.PI * pq) : 1f;
            score.rectTransform.localScale = new Vector3(punch, punch, 1);
            if (scoreLaurel != null)
            {
                float lq = reduced ? 1 : Mathf.Clamp01((t - k.countDelay - k.countTime) / Mathf.Max(0.01f, K.resStampTime)), ls = Mathf.Lerp(K.resStampFrom, 1f, Ease.OutBack(lq));
                scoreLaurel.localScale = new Vector3(ls, ls, 1);
            }
            ApplyChain(reduced); ApplyEmbers(reduced);
        }

        // The longest chain counts once the score has landed.
        static float ChainFrom { get { var k = Tuning<UiKitTuning>.I; return k.countDelay + k.countTime; } }

        /// <summary>The longest chain counts up fast, then a record gets its one stamp. Reduced motion: there from the start.</summary>
        void ApplyChain(bool reduced)
        {
            var k = K; float at = t - ChainFrom, p = reduced ? 1 : Mathf.Clamp01(at / Mathf.Max(0.01f, k.resChainTime));
            bool landed = p >= 1;
            chain.Set(MenuText.Count(landed ? chainTarget : Mathf.FloorToInt(chainTarget * p)), landed && chainRecord ? "new best" : null);
            bool stamp = landed && chainRecord;
            if (laurel.gameObject.activeSelf != stamp) laurel.gameObject.SetActive(stamp);
            if (!stamp) return;
            float q = reduced ? 1 : Mathf.Clamp01((at - k.resChainTime) / Mathf.Max(0.01f, k.resStampTime)), s = Mathf.Lerp(k.resStampFrom, 1f, Ease.OutBack(q));
            laurel.localScale = new Vector3(s, s, 1);
        }

        /// <summary>The embers at time t: each on its own path and clock, worked out from its number, so a held or sought screen
        /// is always the same picture. Gone when the screen settles, and not there at all with Reduced motion.</summary>
        void ApplyEmbers(bool reduced)
        {
            var k = K; float life = Mathf.Max(0.01f, k.resEmberTime.y);
            for (int i = 0; i < embers.Length; i++)
            {
                float u = Mathf.Repeat(i * 0.618f + 0.13f, 1f), v = Mathf.Repeat(i * 0.414f + 0.37f, 1f);
                float p = (t - v * k.resEmberTime.x) / life; bool on = !reduced && p > 0 && p < 1;
                if (embers[i].gameObject.activeSelf != on) embers[i].gameObject.SetActive(on);
                if (!on) continue;
                var er = embers[i].rectTransform; float size = Mathf.Lerp(k.resEmberSize.x, k.resEmberSize.y, v) * (1 - 0.5f * p);
                er.sizeDelta = new Vector2(size, size);
                er.anchoredPosition = new Vector2((u - 0.5f) * k.resEmberArea.x + 26f * Mathf.Sin(t * 2.2f + i * 1.7f), k.resEmberArea.y * Ease.OutQuad(p));
                var c = Color.Lerp(emberA, emberB, (i & 1) * 0.6f); c.a = 0.9f * Ease.Bump(p, 0.2f); embers[i].color = c;
            }
        }

        /// <summary>For capture tests: jump the stars and count-up to a time since the screen opened.</summary>
        public void SeekForTest(float seconds) { t = seconds; Apply(); }
    }
}
