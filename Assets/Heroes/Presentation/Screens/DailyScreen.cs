using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// "Today's fight": the date, the one boss with its question and what was reached today, the five given heroes with what
    /// they do, and the button. A tap on a hero opens their page. Opened over the journey page or Free play, and after a fight
    /// of the day. When the day changes while it is open, it turns to the new fight.
    /// </summary>
    public sealed class DailyScreen : MenuScreen
    {
        RectTransform boss, heroes; UiButton fight; DayInfo day;
        public DailyScreen(HeroesApp app) : base(app) { }
        static MenuTuning K => Tuning<MenuTuning>.I;
        static DailyTuning C => Tuning<DailyTuning>.I;

        /// <summary>The fight on the page.</summary>
        public DayInfo Day => day;

        public override void Build(RectTransform frame)
        {
            var art = HeroArtLibrary.BossArt(Data.Bosses[0].Name); MakePage(frame, "Daily", "Today's fight", " ", art != null ? art.bg : null);
            boss = UiKit.VBox(Card, "Boss", 0);
            UiParts.Section(Card, "Your five for today");
            heroes = UiKit.VBox(Card, "Heroes", C.gap); UiKit.Le(UiKit.Rect(Card, "Space").gameObject, flexH: 1);
            fight = UiParts.Button(Card, "Fight", UiStyle.Primary, Press, UiIcon.Play); fight.rt.name = "DailyFight";
            UiParts.Button(Card, "Back", UiStyle.Secondary, () => app.CloseDaily(), null, true).rt.name = "DailyBack";
        }

        void Press()
        {
            if (day == null || day.Ds != DailyRecipe.DateOf(DailyFight.Now)) { Rebuild(); return; }   // midnight passed just now: the player sees the new fight first
            if (app.MidFight && app.DailyOn?.Ds == day.Ds) app.BackToFight(); else app.StartDaily(day);   // the one on the page: the clock is not asked again
        }

        protected override void OnShow() { Rebuild(); }
        protected override void OnHide() { UiKit.Clear(boss); UiKit.Clear(heroes); }

        /// <summary>Draws the fight of the day it is now.</summary>
        public void Rebuild()
        {
            var k = K; day = DailyFight.Today(); var best = DailyStore.Of(day); var d = Data.Bosses[day.Boss];
            Heading.SetSubtitle(DailyWords.Date(day) + ". The same fight for everyone.");
            UiKit.Clear(boss); FillBoss(d, best);
            UiKit.Clear(heroes); for (int c = 0; c < 5; c++) HeroCard(c, day.Team[c]);
            fight.SetLabel(app.MidFight && app.DailyOn?.Ds == day.Ds ? "Back to the fight" : best.Tries > 0 ? "Fight again" : "Fight");
            LayoutRebuilder.ForceRebuildLayoutImmediate(Card);
        }

        void FillBoss(BossDef d, DailyBest best)
        {
            var k = K; var t = C; var art = HeroArtLibrary.BossArt(d.Name); var card = UiParts.Card(boss, "BossCard", t.bossCard);
            UiParts.CardPicture(card, art == null ? null : art.splash != null ? art.splash : art.bg, t.bossPicture, day.Boss < k.bossCardFocus.Length ? k.bossCardFocus[day.Boss] : 0.28f); card.SetEdge(UiParts.Element(d.El));
            var body = UiKit.VBox(card.content, "Body", 12); body.anchorMin = Vector2.zero; body.anchorMax = new Vector2(0, 1); body.pivot = new Vector2(0, 1); body.offsetMin = new Vector2(k.bossCardPad, 0); body.offsetMax = new Vector2(k.bossCardPad + t.bossWords, -k.bossCardPadTop);
            UiParts.ElementPill(UiParts.RowBox(body, "Pills"), d.El, Data.Cols[d.El].Name + " boss", "weak to " + MenuText.Weak(d));
            UiParts.Text(body, d.Name, k.bossCardNameFont, k.white, true, oneLine: true);
            UiParts.Text(body, ChapterData.Asks[day.Boss].ask, Tuning<ChapterTuning>.I.cardLineFont, k.white);
            UiParts.Text(body, "Stars: win, no hero down, " + t.bosses[day.Boss].stars + " moves or fewer.", k.smallFont, k.ink2);
            var foot = UiParts.RowBox(card.content, "Best", 14); UiParts.Place(foot, Vector2.zero, new Vector2(k.bossCardPad, 22)); foot.sizeDelta = new Vector2(t.bossWords + 120, k.miniStar + 4);
            if (best.Won) UiParts.Stars(foot, best.Stars);
            UiParts.Text(foot, best.Tries > 0 ? DailyWords.Best(best) : "Not played yet.", k.bodyFont, best.Tries > 0 ? k.gold : k.ink2, best.Tries > 0, oneLine: true);
        }

        void HeroCard(int c, int i)
        {
            var k = K; var t = C; var h = Data.Heroes[c][i];
            var card = UiParts.Card(heroes, HeroesScreen.CardName(c, i), t.heroCard, () => app.OpenHero(c, i)); card.SetEdge(UiParts.Element(c));
            TeamPickScreen.Bust(card, h.Name, c, true, true, t.heroPicture);
            var body = UiKit.VBox(card.content, "Body", 6, 0, TextAnchor.MiddleLeft); UiKit.Stretch(body, t.heroPicture + 14, 0, k.heroTextRight, 0);
            var top = UiParts.RowBox(body, "Name", 14); UiKit.Le(UiParts.Text(top, h.Name, k.heroNameFont, k.white, true, oneLine: true).gameObject, flexW: 1);
            if (!app.HasHero(c, i)) UiParts.Pill(top, "Not yours yet").rt.name = "NotYours";
            UiParts.Text(body, HeroWords.Ability(h, c), k.smallFont, k.ink);
        }
    }

    /// <summary>
    /// The way in to today's fight: a slim card with the boss's face, on the journey page and in Free play. It says what was
    /// reached today. Not there until the journey lets the player pick a team (HeroesApp.DailyOpen).
    /// </summary>
    public sealed class DailyEntry
    {
        readonly HeroesApp app; readonly RectTransform box; readonly bool journey;

        /// <param name="journey">On the journey page, where it shares a row with the star line and is narrow.</param>
        public DailyEntry(HeroesApp app, Transform parent, bool journey) { this.app = app; this.journey = journey; box = UiKit.VBox(parent, "DailyEntryBox", 0); }

        /// <summary>Draws it again. wide: it has the whole row.</summary>
        public void Refresh(bool wide)
        {
            UiKit.Clear(box); box.gameObject.SetActive(app.DailyOpen); if (!app.DailyOpen) return;
            var k = Tuning<MenuTuning>.I; var t = Tuning<DailyTuning>.I; var day = DailyFight.Today(); var best = DailyStore.Of(day); var d = Data.Bosses[day.Boss];
            if (wide) UiKit.Le(box.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0); else UiKit.Le(box.gameObject, minW: t.entryWidth, prefW: t.entryWidth, flexW: 0, flexH: 0);
            var card = UiParts.Card(box, journey ? "ChapterDaily" : "FreeDaily", t.entry, () => app.OpenDaily());
            var row = UiKit.Rect(card.content, "Row"); UiKit.Stretch(row, 10, 0, 16, 0); var line = UiKit.Horz(row, 14, 0); line.childForceExpandHeight = false;
            var face = UiParts.Portrait(row, t.entryFace); face.SetBoss(d); face.disc.raycastTarget = false;
            var words = UiKit.VBox(row, "Words", 0, 0, TextAnchor.MiddleLeft); UiKit.Le(words.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            UiParts.Text(words, "Today's fight", k.bodyFont, k.gold, true, oneLine: true);
            string say = wide ? DailyWords.Best(best) : best.Won ? DailyWords.Reached(best) : best.Tries > 0 ? "Not won yet" : "";
            UiParts.Text(words, say.Length > 0 ? say : wide ? d.Name : d.Name.Replace("The ", ""), k.smallFont, k.ink2, oneLine: true);
            if (wide) for (int c = 0; c < 5; c++) { var p = UiParts.Portrait(row, t.entryHero); p.SetHero(c, day.Team[c]); p.disc.raycastTarget = false; }
        }
    }
}
