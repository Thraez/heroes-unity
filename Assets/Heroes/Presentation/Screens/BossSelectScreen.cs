using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// "Choose your boss": one painted card per boss (element, name, what makes it hard, your best) and a card for the run of
    /// three. The card is the button; a tap opens the team screen. The last chosen one has the gold rim.
    /// </summary>
    public sealed class BossSelectScreen : MenuScreen
    {
        RectTransform list; MenuSheet quitSheet;
        public BossSelectScreen(HeroesApp app) : base(app) { }

        static MenuTuning K => Tuning<MenuTuning>.I;

        public override void Build(RectTransform frame)
        {
            var art = HeroArtLibrary.BossArt(Data.Bosses[0].Name);
            MakePage(frame, "BossSelect", "Choose your boss", "Fight one boss, or all three in a row.", art != null ? art.bg : null);
            list = ScrollList(out _, K.bossCardGap);
            int glow = Mathf.RoundToInt(K.glowSize); list.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, glow, glow);   // room for the light round the chosen card
            var row = UiParts.RowBox(Card, "SettingsRow");
            UiParts.Button(row, "Settings", UiStyle.Secondary, () => app.OpenSettings(), UiIcon.Gear);
            UiParts.Button(row, "Lab and advanced", UiStyle.Secondary, () => app.OpenLab(), UiIcon.Flask);
            quitSheet = MakeSheet("QuitSheet", "Quit the game?", "Your team, settings and best results are saved.", "Stay");
            UiParts.Button(quitSheet.Content, "Quit", UiStyle.Danger, Application.Quit);
            Rebuild();
        }

        /// <summary>The back button on this first screen asks before it leaves the game.</summary>
        public void AskQuit() { quitSheet.Open(); }

        protected override void OnShow() { LayoutRebuilder.ForceRebuildLayoutImmediate(Card); }

        public void Rebuild()
        {
            if (list == null) return;
            float y = list.anchoredPosition.y;
            UiKit.Clear(list);
            string chosen = Store.GetString(HeroesSettings.Boss);
            bool elements = Store.GetBool("elements");
            for (int i = 0; i < Data.Bosses.Length; i++) BossCard(i, chosen == i.ToString(), elements);
            RunCard(chosen == "run");
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
            list.anchoredPosition = new Vector2(0, y);
        }

        void BossCard(int i, bool chosen, bool elements)
        {
            var k = K; var d = Data.Bosses[i]; var art = HeroArtLibrary.BossArt(d.Name);
            var card = UiParts.Card(list, "Boss" + i, k.bossCardHeight, () => app.ChooseBoss(i.ToString()));
            var picture = art == null ? null : art.splash != null ? art.splash : art.bg;
            UiParts.CardPicture(card, picture, k.bossCardPicture, i < k.bossCardFocus.Length ? k.bossCardFocus[i] : 0.28f);
            card.SetEdge(UiParts.Element(d.El)); card.SetSelected(chosen, k.gold);
            var body = Body(card, k.bossCardTextWidth);
            UiParts.ElementPill(UiParts.RowBox(body, "Pills"), d.El, Data.Cols[d.El].Name + " boss", elements ? "weak to " + MenuText.Weak(d) : null);
            Words(body, d.Name, MenuText.BossHard(d));
            BestLine(card, Store.BestForBoss(i), false); Arrow(card);
        }

        void RunCard(bool chosen)
        {
            var k = K; var card = UiParts.Card(list, "BossRun", k.runCardHeight, () => app.ChooseBoss("run"));
            card.SetEdge(k.gold); card.SetSelected(chosen, k.gold);
            var busts = UiKit.Rect(card.content, "Busts"); UiParts.Place(busts, Vector2.one, new Vector2(-k.runSide, -24));
            float z = k.runBust, step = z * 0.8f; busts.sizeDelta = new Vector2(step * (Data.Run - 1) + z, z);
            for (int i = 0; i < Data.Run; i++)
            {
                var art = HeroArtLibrary.BossArt(Data.Bosses[i].Name); if (art == null || art.bust == null) continue;
                var im = UiKit.Img(busts, "Bust" + i, Color.white); im.sprite = art.bust; im.preserveAspect = true;
                var r = im.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 0.5f); r.anchoredPosition = new Vector2(i * step, 0); r.sizeDelta = new Vector2(z, z);
            }
            var body = Body(card, k.runCardTextWidth);
            UiParts.Pill(UiParts.RowBox(body, "Pills"), "Boss run");
            Words(body, "All three in a row", "The Colossus, then the Warden, then the Tyrant, with one team.");
            BestLine(card, Store.BestForRun(), true); Arrow(card);
        }

        // The text column: as high as the card, so nothing in it is squeezed.
        static RectTransform Body(UiCard card, float width)
        {
            var k = K; var b = UiKit.VBox(card.content, "Body", 12);
            b.anchorMin = Vector2.zero; b.anchorMax = new Vector2(0, 1); b.pivot = new Vector2(0, 1);
            b.offsetMin = new Vector2(k.bossCardPad, 0); b.offsetMax = new Vector2(k.bossCardPad + width, -k.bossCardPadTop); return b;
        }

        static void Words(RectTransform body, string name, string line)
        {
            UiParts.Text(body, name, K.bossCardNameFont, K.white, true, oneLine: true);
            UiParts.Text(body, line, K.bodyFont, K.ink);
        }

        static void BestLine(UiCard card, BossBest best, bool right)
        {
            var k = K; var row = UiParts.RowBox(card.content, "Best", 14, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            UiParts.Place(row, right ? new Vector2(1, 0) : Vector2.zero, new Vector2(right ? -k.runSide : k.bossCardPad, 20)); row.sizeDelta = new Vector2(620, k.miniStar + 4);
            if (best == null) { UiParts.Text(row, "Not beaten yet", k.bodyFont, k.ink3, oneLine: true); return; }
            UiParts.Stars(row, best.Stars);
            UiParts.Text(row, "Best: " + best.Stars + (best.Stars == 1 ? " star" : " stars"), k.bodyFont, k.gold, true, oneLine: true);
            UiParts.Text(row, "in " + MenuText.Count(best.Moves) + (best.Moves == 1 ? " move" : " moves"), k.smallFont, k.ink2, oneLine: true);
        }

        // The round arrow says the card opens something. It is only a picture: the whole card is the button.
        static void Arrow(UiCard card)
        {
            var k = K; float z = k.cardArrow; var disc = UiKit.Img(card.content, "Arrow", k.cardArrowFill, UiKit.Rounded(z * 0.5f));
            UiParts.Place(disc.rectTransform, new Vector2(1, 0), new Vector2(-20, 20)); disc.rectTransform.sizeDelta = new Vector2(z, z);
            UiKit.Stretch(UiKit.Img(disc.transform, "Rim", k.rim, UiParts.Ring(z * 0.5f, 2)).rectTransform);
            var icon = UiParts.Icon(disc.transform, UiIcon.Chevron, z * 0.5f).rectTransform; icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 0.5f); icon.anchoredPosition = Vector2.zero;
        }
    }
}
