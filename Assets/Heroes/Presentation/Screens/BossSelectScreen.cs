using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// "Choose your bosses": one painted card per boss (element, name, what makes it hard, your best). A tap on a card picks
    /// the boss or takes it out; the picked ones have the gold rim and a check, and are fought in the order of the list. The
    /// gold button at the bottom goes on to the team.
    /// </summary>
    public sealed class BossSelectScreen : MenuScreen
    {
        RectTransform list; int[] picked = new int[0];
        TMPro.TextMeshProUGUI chosenName, chosenBest; UiButton next, every, discoveriesLink, chapterButton; DailyEntry daily;
        public BossSelectScreen(HeroesApp app) : base(app) { }

        static MenuTuning K => Tuning<MenuTuning>.I;

        public override void Build(RectTransform frame)
        {
            var art = HeroArtLibrary.BossArt(Data.Bosses[0].Name);
            MakePage(frame, "BossSelect", "Choose your bosses", "Pick one, or more to fight in a row with one team.", art != null ? art.bg : null);
            daily = new DailyEntry(app, Card, false);
            list = ScrollList(out _, K.bossCardGap);
            int glow = Mathf.RoundToInt(K.glowSize); list.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, glow, glow);   // room for the light round the chosen card
            var sum = UiParts.RowBox(Card, "Chosen", 20);
            var words = UiKit.VBox(sum, "Words", 2, 0, TextAnchor.MiddleLeft); UiKit.Le(words.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            chosenName = UiParts.Fitted(words, "", K.vsNameFont, K.white, true, TMPro.TextAlignmentOptions.Left);
            chosenBest = UiParts.Text(words, "", K.smallFont, K.ink2, oneLine: true);
            every = UiParts.Button(sum, "", UiStyle.Secondary, () => Pick(picked.Length == Open.Length ? new int[0] : Open), null, true, K.vsChangeWidth);
            next = UiParts.Button(Card, "Pick your team", UiStyle.Primary, () => app.ChooseBoss(BossSet.Value(picked)), UiIcon.Play); next.rt.name = "PickTeam";
            var row = UiParts.RowBox(Card, "SettingsRow");
            // back to the journey, there only while the setting "chapter" is on; the Lab is a row in Settings
            chapterButton = UiParts.Button(row, "Journey", UiStyle.Secondary, () => app.OpenChapter()); chapterButton.rt.name = "ChapterButton";
            UiParts.Button(row, "Heroes", UiStyle.Secondary, () => app.OpenHeroes()).rt.name = "FreeHeroes";
            UiParts.Button(row, "Settings", UiStyle.Secondary, () => app.OpenSettings(), UiIcon.Gear);
            // a quiet link under the two buttons, there only while the setting "Discoveries" is on (no count, no badge)
            discoveriesLink = UiParts.Button(Card, "Discoveries", UiStyle.Quiet, () => app.OpenDiscoveries()); discoveriesLink.rt.name = "DiscoveriesLink";
            MakeQuitSheet();
            Rebuild();
        }

        /// <summary>The bosses with a check now. Empty while the player has taken them all out.</summary>
        public int[] Picked => (int[])picked.Clone();

        // The bosses this player may pick: the ones beaten in the journey, or all of them.
        int[] Open => Enumerable.Range(0, Data.Bosses.Length).Where(app.BossOpen).ToArray();

        // Saved at once, so a closed game remembers it. An empty pick is not saved: the last real one stays.
        void Pick(int[] set)
        {
            picked = set; if (set.Length > 0) Store.SetString(HeroesSettings.Boss, BossSet.Value(set));
            Draw();
        }

        protected override void OnShow() { ShowChapter(); daily.Refresh(true); LayoutRebuilder.ForceRebuildLayoutImmediate(Card); }

        public void Rebuild() { if (list == null) return; picked = Store.Bosses.Where(app.BossOpen).ToArray(); Draw(); ShowLink(); ShowChapter(); daily.Refresh(true); }

        void ShowLink() { if (discoveriesLink != null) discoveriesLink.rt.gameObject.SetActive(Discoveries.On); }

        void ShowChapter()
        {
            chapterButton.SetActive(app.ChapterOn);
            Heading.Set(app.ChapterOn ? "Free play" : "Choose your bosses", "Pick one, or more to fight in a row with one team.");
        }
        /// <summary>Whether the way back to the journey is on this page now.</summary>
        public bool ChapterShown => chapterButton != null && chapterButton.rt.gameObject.activeSelf;

        /// <summary>Whether the Discoveries link is on this page now.</summary>
        public bool LinkShown => discoveriesLink != null && discoveriesLink.rt.gameObject.activeSelf;

        void Draw()
        {
            float y = list.anchoredPosition.y;
            UiKit.Clear(list);
            bool elements = Store.GetBool("elements");
            for (int i = 0; i < Data.Bosses.Length; i++) if (i < Data.MainBosses || app.BossOpen(i)) BossCard(i, System.Array.IndexOf(picked, i) >= 0, elements);
            Summary();
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
            list.anchoredPosition = new Vector2(0, y);
        }

        void Summary()
        {
            int n = picked.Length; next.Interactable = n > 0; int all = Open.Length; every.SetActive(all > 1); every.SetLabel(n == all ? "Clear" : all == Data.MainBosses ? "All four" : all == Data.Bosses.Length ? "All five" : "All " + all);
            chosenName.text = n == 0 ? "No boss picked" : n == 1 ? Data.Bosses[picked[0]].Name : BossSet.Names(picked);
            var best = n > 1 ? Store.BestForSet(picked) : null;
            chosenBest.text = n == 0 ? all == 0 ? "Win the first fight of the journey, " + app.Journey.Fights[0].name + ", to open its boss here." : "Tap a boss to pick it." : n == 1 ? "One boss" : n + " bosses in a row. " + (best == null ? JourneyLine(picked, false) + "." : "Best: " + best.Stars + (best.Stars == 1 ? " star" : " stars") + " in " + MenuText.Count(best.Moves) + " moves.");
        }

        void BossCard(int i, bool chosen, bool elements)
        {
            var k = K; var d = Data.Bosses[i]; var art = HeroArtLibrary.BossArt(d.Name);
            var card = UiParts.Card(list, "Boss" + i, k.bossCardHeight, app.BossOpen(i) ? () => Pick(BossSet.Toggle(picked, i)) : (System.Action)null);
            var picture = art == null ? null : art.splash != null ? art.splash : art.bg;
            var scene = UiParts.CardPicture(card, picture, k.bossCardPicture, i < k.bossCardFocus.Length ? k.bossCardFocus[i] : 0.28f);
            card.SetEdge(UiParts.Element(d.El)); card.SetSelected(chosen, k.gold);
            var body = Body(card, k.bossCardTextWidth);
            UiParts.ElementPill(UiParts.RowBox(body, "Pills"), d.El, Data.Cols[d.El].Name + " boss", elements ? "weak to " + MenuText.Weak(d) : null);
            Words(body, d.Name, MenuText.BossHard(d));
            if (app.BossOpen(i)) { BestLine(card, Store.BestForBoss(i), JourneyLine(new[] { i }, app.Progress.Beaten(i))); Mark(card, chosen); return; }
            // not beaten in the journey yet: the card stays, darkened, and says where the boss is met
            // (the picture is tinted, not made see-through: its fade to the card would show a hard edge)
            if (scene != null) scene.color = k.lockedPicture; body.gameObject.AddComponent<CanvasGroup>().alpha = k.lockedCard;
            var f = app.Progress.Journey.Fights.Find(x => System.Array.Exists(x.bosses, b => b.boss == i));
            var row = UiParts.RowBox(card.content, "Locked", 0, TextAnchor.MiddleLeft); UiParts.Place(row, Vector2.zero, new Vector2(k.bossCardPad, 20)); row.sizeDelta = new Vector2(620, k.miniStar + 4);
            UiParts.Text(row, f == null ? "Not in the journey yet" : "Win " + f.name + " in the journey", k.bodyFont, k.gold, true, oneLine: true);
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

        // No best in Free play yet: what the journey knows of these bosses. Its fights have their own health and rules, so the line says where it was.
        string JourneyLine(int[] set, bool beaten)
        {
            int m = app.ChapterOn ? app.Progress.JourneyMoves(set) : -1;
            return m > 0 ? "Won in the journey in " + MenuText.Count(m) + (m == 1 ? " move" : " moves") : m == 0 || beaten && app.ChapterOn ? "Won in the journey" : "Not beaten yet";
        }

        static void BestLine(UiCard card, BossBest best, string none)
        {
            var k = K; var row = UiParts.RowBox(card.content, "Best", 14, TextAnchor.MiddleLeft);
            UiParts.Place(row, Vector2.zero, new Vector2(k.bossCardPad, 20)); row.sizeDelta = new Vector2(620, k.miniStar + 4);
            if (best == null) { UiParts.Text(row, none, k.bodyFont, k.ink3, oneLine: true); return; }
            UiParts.Stars(row, best.Stars);
            UiParts.Text(row, "Best: " + best.Stars + (best.Stars == 1 ? " star" : " stars"), k.bodyFont, k.gold, true, oneLine: true);
            UiParts.Text(row, "in " + MenuText.Count(best.Moves) + (best.Moves == 1 ? " move" : " moves"), k.smallFont, k.ink2, oneLine: true);
        }

        // The round mark in the corner: a gold disc with a check when the boss is picked, an empty ring when not.
        static void Mark(UiCard card, bool on)
        {
            var k = K; float z = k.cardArrow; var disc = UiKit.Img(card.content, "Mark", on ? k.gold : k.cardArrowFill, UiKit.Rounded(z * 0.5f));
            UiParts.Place(disc.rectTransform, new Vector2(1, 0), new Vector2(-20, 20)); disc.rectTransform.sizeDelta = new Vector2(z, z);
            UiKit.Stretch(UiKit.Img(disc.transform, "Rim", on ? k.gold : k.rim, UiParts.Ring(z * 0.5f, 3)).rectTransform);
            if (!on) return;
            var icon = UiParts.Icon(disc.transform, UiIcon.Check, z * 0.56f, k.markInk).rectTransform; icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 0.5f); icon.anchoredPosition = Vector2.zero;
        }
    }
}
