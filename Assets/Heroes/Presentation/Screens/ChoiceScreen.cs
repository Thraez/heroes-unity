using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// "Choose a hero": the heroes of a waiting choice side by side, each with their ability. A tap picks one and shows
    /// their numbers beside the hero they would replace, and what their gem does; only the button under it decides. Nothing else leaves this page, and
    /// a game closed here opens on it again (HeroesApp.AfterNews).
    /// </summary>
    public sealed class ChoiceScreen : MenuScreen
    {
        RectTransform row, stats; TextMeshProUGUI about, gem; UiButton choose; readonly List<UiCard> cards = new List<UiCard>(); string[] heroes = new string[0]; int picked = -1; Action then;

        public ChoiceScreen(HeroesApp app) : base(app) { }
        static MenuTuning K => Tuning<MenuTuning>.I;
        static ChapterTuning C => Tuning<ChapterTuning>.I;
        /// <summary>The slug of the hero tapped, or null.</summary>
        public string Picked => picked >= 0 ? heroes[picked] : null;

        public override void Build(RectTransform frame)
        {
            var art = HeroArtLibrary.BossArt(Data.Bosses[0].Name); MakePage(frame, "Choice", "Choose a hero", " ", art != null ? art.bg : null);
            row = UiKit.Rect(Card, "Heroes"); UiKit.Horz(row, C.choiceGap, 0).childForceExpandHeight = true; UiKit.Le(row.gameObject, minH: 900, flexW: 1, flexH: 1);
            var box = UiParts.Box(Card, "About"); int pad = Mathf.RoundToInt(C.cardPad); UiKit.Vert(box, 16, 0).padding = new RectOffset(pad, pad, pad, pad); UiKit.Le(box.gameObject, minH: C.choiceAbout, flexW: 1, flexH: 0);
            about = UiParts.Text(box, "", K.bodyFont, K.ink); stats = UiParts.RowBox(box, "Stats", 14); gem = UiParts.Text(box, "", K.bodyFont, K.ink2);
            choose = UiParts.Button(Card, "Tap a hero", UiStyle.Primary, Choose); choose.rt.name = "ChoiceConfirm";
        }

        /// <summary>Fills the page. Show it next; then runs once the choice is made and the hero was met.</summary>
        public void Present(string[] slugs, Action then) { heroes = slugs; this.then = then; picked = -1; }
        protected override void OnShow() { Rebuild(); }

        void Pick(int i) { picked = i; Rebuild(); }
        void Choose() { if (picked < 0 || !app.Progress.Choose(heroes[picked])) return; app.AddToJourneyTeam(heroes[picked]); var go = then; then = null; app.AfterNews(go); }   // who chose a hero wants them: seated at once

        void Rebuild()
        {
            var k = K; var c = C; UiKit.Clear(row); cards.Clear();
            Heading.SetSubtitle(heroes.Length > 2 ? "One joins you now. You win the others later." : "One joins you now. You win the other one later.");
            for (int i = 0; i < heroes.Length; i++) cards.Add(HeroColumn(i));
            UiKit.Clear(stats); choose.Interactable = picked >= 0; stats.gameObject.SetActive(picked >= 0); gem.gameObject.SetActive(false);
            if (picked < 0) { about.text = "Tap a hero to see more. Nothing is decided until you press the button."; choose.SetLabel("Tap a hero"); }
            else
            {
                Ownership.Find(heroes[picked], out int col, out int p); var h = Data.Heroes[col][p]; var now = Data.Heroes[col][app.Progress.Team[col]]; string first = First(h), old = First(now);
                about.text = "<b>" + UiKit.Tint(first, UiParts.Element(col)) + "</b> fights with " + UiKit.Tint(Data.Cols[col].Name, UiParts.Element(col)) + " gems, like " + old + ".";
                UiParts.StatTile(stats, "Health", MenuText.Count(h.Hp)).Set(MenuText.Count(h.Hp), old + " " + MenuText.Count(now.Hp));
                UiParts.StatTile(stats, "Attack", MenuText.Count(h.Atk)).Set(MenuText.Count(h.Atk), old + " " + MenuText.Count(now.Atk));
                UiParts.StatTile(stats, "Charge", UiTheme.Fmt(h.Need)).Set(UiTheme.Fmt(h.Need), old + " " + UiTheme.Fmt(now.Need));
                var power = Data.PiecePowerOf(h.Name); gem.gameObject.SetActive(power != null); if (power != null) gem.text = "<b>" + UiKit.Tint("Gem, " + power.Name + ":", UiParts.Element(col)) + "</b> " + power.Text;
                choose.SetLabel("Choose " + first);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(Card);
        }

        static string First(HeroDef h) => h.Name.Split(' ')[0];

        UiCard HeroColumn(int i)
        {
            var k = K; var c = C; Ownership.Find(heroes[i], out int col, out int p); var h = Data.Heroes[col][p]; var e = UiParts.Element(col); bool on = i == picked;
            var card = UiParts.Card(row, "Choice" + i, 900, () => Pick(i)); UiKit.Le(card.rt.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 1); card.SetSelected(on, e);
            var art = HeroArtLibrary.HeroArt(h.Name); var pic = UiKit.Rect(card.content, "Picture"); pic.anchorMin = new Vector2(0, 1); pic.anchorMax = Vector2.one; pic.pivot = new Vector2(0.5f, 1); pic.sizeDelta = new Vector2(0, c.choicePicture);
            if (art != null && art.splash != null) UiKit.CoverImage(pic, "Splash", art.splash, picked >= 0 && !on ? c.choiceDim : Color.white);
            var low = UiKit.Img(pic, "Fade", UiParts.CardColour, UiKit.FadeDown()); low.type = Image.Type.Simple; UiKit.Stretch(low.rectTransform); low.rectTransform.anchorMax = new Vector2(1, 0.3f); low.rectTransform.localScale = new Vector3(1, -1, 1);   // solid at the bottom
            var body = UiKit.VBox(card.content, "Body", 12); UiKit.Stretch(body, c.choicePad, 0, c.choicePad, 0); body.offsetMax = new Vector2(-c.choicePad, -c.choicePicture + 70);
            UiParts.Fitted(body, First(h), c.cardNameFont, k.white, true, TextAlignmentOptions.Left);
            var pill = UiParts.RowBox(body, "Pills", 8); UiParts.ElementPill(pill, col, Data.Cols[col].Name);
            UiParts.Fitted(body, UiKit.Tint(h.Sp.Name, e), k.heroAbilityFont, k.white, true, TextAlignmentOptions.Left);
            UiParts.Text(body, MenuText.Ability(h), c.choiceFont, k.ink);
            return card;
        }
    }
}
