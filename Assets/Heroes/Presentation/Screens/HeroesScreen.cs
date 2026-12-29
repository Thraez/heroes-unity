using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Heroes.Logic;
using Heroes.VFX;

namespace Heroes.Presentation
{
    /// <summary>
    /// The Heroes page: every hero the game offers on one page, a row per colour and a column per rarity. A won hero stands in
    /// full with the name of their ability; one still to be won is greyed and says how they join, in the words of
    /// ChapterProgress.WhereJoins. A tap opens HeroScreen. Opened over the journey page or over Free play.
    /// </summary>
    public sealed class HeroesScreen : MenuScreen
    {
        RectTransform list; ScrollRect scroll;
        public HeroesScreen(HeroesApp app) : base(app) { }
        static MenuTuning K => Tuning<MenuTuning>.I;
        static ChapterTuning C => Tuning<ChapterTuning>.I;

        /// <summary>The heroes on the page as colour and pick, in reading order: by colour, then by rarity. HeroScreen turns through the same list.</summary>
        public static List<(int c, int i)> Order()
        {
            var l = new List<(int c, int i)>();
            for (int c = 0; c < Data.Heroes.Length; c++) l.AddRange(Enumerable.Range(0, Data.Offered(c)).OrderBy(i => Data.Heroes[c][i].R).Select(i => (c, i)));
            return l;
        }

        /// <summary>The name of a hero's card.</summary>
        public static string CardName(int c, int i) => "Card-" + HeroArtLibrary.Slug(Data.Heroes[c][i].Name);

        public override void Build(RectTransform frame)
        {
            MakePage(frame, "Heroes", "Heroes", " ");
            var head = UiParts.RowBox(Card, "Rarities", C.heroesGap);
            for (int r = 0; r < Data.Rar.Length; r++) { var t = UiParts.Text(head, Data.Rar[r].Name, K.smallFont, HeroWords.Rarity(r), true, TextAlignmentOptions.Center, true); UiKit.Le(t.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0); }
            list = ScrollList(out scroll, C.heroesGap);
            UiParts.Button(Card, "Back", UiStyle.Secondary, () => app.CloseHeroes(), null, true).rt.name = "HeroesBack";
        }

        protected override void OnShow() { Rebuild(); scroll.verticalNormalizedPosition = 1; }
        protected override void OnHide() { UiKit.Clear(list); }

        void Rebuild()
        {
            UiKit.Clear(list); var all = Order(); var next = app.AllOpen ? new string[0] : app.Progress.NextToJoin;
            string count = "You have " + all.Count(h => app.HasHero(h.c, h.i)) + " of " + all.Count + ".";
            Heading.SetSubtitle(next.Length == 0 ? count : count + " Next: " + UiKit.Tint(ChapterScreen.Names(next, "or"), K.gold) + ". " + app.Progress.WhereJoins(next[0]) + ".");
            foreach (var colour in all.GroupBy(h => h.c))
            {
                var row = UiParts.RowBox(list, "Row" + colour.Key, C.heroesGap, TextAnchor.UpperLeft);
                for (int r = 0; r < Data.Rar.Length; r++)
                {
                    var here = colour.Where(h => Data.Heroes[h.c][h.i].R == r).ToList();
                    if (here.Count == 0) UiKit.Le(UiKit.Rect(row, "Gap").gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);   // a hero still hidden leaves their place empty
                    foreach (var h in here) MakeCard(row, h.c, h.i, next);
                }
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(Card);
        }

        void MakeCard(RectTransform row, int c, int i, string[] next)
        {
            var k = K; var t = C; var h = Data.Heroes[c][i]; var e = UiParts.Element(c); bool won = app.HasHero(c, i); string slug = HeroArtLibrary.Slug(h.Name);
            var card = UiParts.Card(row, CardName(c, i), t.heroesCard, () => app.OpenHero(c, i)); UiKit.Le(card.rt.gameObject, minW: 0, minH: t.heroesCard, prefW: 0, prefH: t.heroesCard, flexW: 1, flexH: 0);
            var pic = UiKit.Rect(card.content, "Picture"); UiKit.Stretch(pic, 0, 0, 0, t.heroesWords); pic.gameObject.AddComponent<RectMask2D>();
            UiKit.Stretch(UiKit.Img(pic, "Light", won ? UiParts.ElementDark(c) : Color.Lerp(UiParts.ElementDark(c), Color.black, 0.45f)).rectTransform);
            var art = HeroArtLibrary.HeroArt(h.Name);
            if (art != null && art.bust != null) UiKit.CoverImage(pic, "Bust", art.bust, won ? Color.white : t.heroesNotWon).GetChild(0).GetComponent<Image>().rectTransform.pivot = new Vector2(0.5f, 1);   // a tall picture keeps its top, where the face is
            var line = UiKit.Img(pic, "Line", won ? e : Color.Lerp(e, Color.black, 0.45f)).rectTransform; line.anchorMin = Vector2.zero; line.anchorMax = new Vector2(1, 0); line.pivot = new Vector2(0.5f, 0); line.sizeDelta = new Vector2(0, 5); line.anchoredPosition = Vector2.zero;
            var gem = UiKit.Img(card.content, "Gem", Color.white, BoardLook.Gem(c, 0)); gem.preserveAspect = true; UiParts.Place(gem.rectTransform, new Vector2(0, 1), new Vector2(8, -8)); gem.rectTransform.sizeDelta = new Vector2(t.heroesGem, t.heroesGem);
            var words = UiKit.VBox(card.content, "Words", 0, 0, TextAnchor.UpperCenter); words.anchorMin = Vector2.zero; words.anchorMax = new Vector2(1, 0); words.pivot = new Vector2(0.5f, 0); words.offsetMin = new Vector2(6, 0); words.offsetMax = new Vector2(-6, t.heroesWords - 8);
            UiParts.Fitted(words, h.Name.Split(' ')[0], k.heroAbilityFont, won ? k.white : k.ink2, true, TextAlignmentOptions.Center);
            // what is said here is all a greyed card needs: how they join. The nearest ones say it in gold
            UiParts.Text(words, won ? UiKit.Tint(h.Sp.Name, e) : app.Progress.WhereJoins(slug).Replace(", ", ",\n"), k.smallFont, Array.IndexOf(next, slug) >= 0 ? k.gold : k.ink2, align: TextAlignmentOptions.Center).lineSpacing = -14;
        }
    }

    /// <summary>
    /// One hero in full: the painting, name, rarity, colour, health, attack and charge, the ability, what their gem does, and how
    /// they join while they are not won. The words and numbers are those of the team page and the page of a hero who joins.
    /// Arrows, or a swipe over the painting, turn to the next hero of the Heroes page.
    /// </summary>
    public sealed class HeroScreen : MenuScreen
    {
        RectTransform splash, words, pills, stats, gem, middle; TextMeshProUGUI name, ability, join; UiButton team, choices; MenuSheet sheet; UiTicker ticker;
        int at; float slide = 1; int way; CanvasGroup fade;
        public HeroScreen(HeroesApp app) : base(app) { }
        static MenuTuning K => Tuning<MenuTuning>.I;
        static ChapterTuning C => Tuning<ChapterTuning>.I;

        /// <summary>The slug of the hero on the page.</summary>
        public string Hero { get { var h = HeroesScreen.Order()[at]; return HeroArtLibrary.Slug(Data.Heroes[h.c][h.i].Name); } }

        public override void Build(RectTransform frame)
        {
            var k = K; var c = C;
            Root = UiKit.Img(frame, "Hero", k.pageBase, null, true).rectTransform; UiKit.Stretch(Root); Root.gameObject.AddComponent<RectMask2D>();
            splash = HeroSplash.Build(Root, c.joinSplash, c.joinFade, out _, out var box);
            var touch = UiKit.Img(Root, "Swipe", new Color(0, 0, 0, 0), null, true); UiKit.Stretch(touch.rectTransform); touch.gameObject.AddComponent<HeroSwipe>().turned = Turn;
            words = UiKit.VBox(Root, "Words", 16, 0, TextAnchor.LowerCenter); words.anchorMin = Vector2.zero; words.anchorMax = new Vector2(1, 0); words.pivot = new Vector2(0.5f, 1); words.offsetMin = new Vector2(c.joinSide, 0); words.offsetMax = new Vector2(-c.joinSide, 0); words.anchoredPosition = new Vector2(0, c.heroWordsY); UiKit.FitHeight(words); fade = words.gameObject.AddComponent<CanvasGroup>(); fade.blocksRaycasts = true;
            name = UiParts.Fitted(words, "", c.heroNameFont, k.white, true, TextAlignmentOptions.Center);
            pills = UiParts.RowBox(words, "Pills", 14, TextAnchor.MiddleCenter); stats = UiParts.RowBox(words, "Stats", 14);
            ability = UiParts.Text(words, "", c.heroTextFont, k.ink); gem = UiParts.RowBox(words, "PiecePower", 14, TextAnchor.UpperLeft);
            choices = UiParts.Button(words, "Other abilities to try", UiStyle.Quiet, OpenChoices); choices.rt.name = "HeroChoices";
            var foot = UiKit.VBox(Root, "Foot", k.pageGap); foot.anchorMin = Vector2.zero; foot.anchorMax = new Vector2(1, 0); foot.pivot = new Vector2(0.5f, 0); foot.offsetMin = new Vector2(k.pageSide, 0); foot.offsetMax = new Vector2(-k.pageSide, 0); foot.anchoredPosition = new Vector2(0, k.pageBottom); UiKit.FitHeight(foot);
            var row = UiParts.RowBox(foot, "Turn");
            var prev = UiParts.IconButton(row, UiIcon.Chevron, () => Turn(-1)); prev.rt.name = "HeroPrev"; prev.icon.rectTransform.localScale = new Vector3(-1, 1, 1);
            middle = UiKit.Rect(row, "Middle"); UiKit.Le(middle.gameObject, minW: 0, minH: k.iconButtonSize, prefW: 0, prefH: k.iconButtonSize, flexW: 1, flexH: 0); UiKit.Vert(middle, 0, 0, TextAnchor.MiddleCenter);
            team = UiParts.Button(middle, "", UiStyle.Secondary, PutInTeam, UiIcon.Team, true); team.rt.name = "HeroTeam";
            join = UiParts.Text(middle, "", c.heroTextFont, k.gold, true, TextAlignmentOptions.Center);
            UiParts.IconButton(row, UiIcon.Chevron, () => Turn(1)).rt.name = "HeroNext";
            UiParts.Button(foot, "Back", UiStyle.Secondary, () => app.CloseHero(), null, true).rt.name = "HeroBack";
            Card = words; sheet = MakeSheet("AbilitySheet", "Other abilities", "To try in Free play. The journey keeps the first of each list.");
            ticker = Root.gameObject.AddComponent<UiTicker>(); ticker.tick = Tick; Root.gameObject.SetActive(false);
        }

        /// <summary>Picks the hero before the page opens.</summary>
        public void Pick(int c, int i) { at = Mathf.Max(0, HeroesScreen.Order().IndexOf((c, i))); slide = 1; if (Visible) Rebuild(); }

        /// <summary>The next hero (1) or the one before (-1). After the last comes the first.</summary>
        public void Turn(int by)
        {
            int n = HeroesScreen.Order().Count; at = ((at + by) % n + n) % n; way = by; slide = MenuMotion.Plays && !MenuMotion.Reduced ? 0 : 1; Rebuild();
        }

        protected override void OnShow() { Rebuild(); }
        protected override void OnHide() { HeroSplash.Set(splash, null); UiKit.Clear(gem); sheet.Close(); }

        // On the journey and in today's fight a hero is as they are in the data; in Free play the Lab's level, rank and choices count, as on its team page.
        bool Plain => app.ChapterPage.Visible || app.DailyPage.Visible;

        void Rebuild()
        {
            var k = K; var (c, i) = HeroesScreen.Order()[at]; var h = TeamPickScreen.HeroesOf(Store, c, Plain)[i]; bool won = app.HasHero(c, i);
            HeroSplash.Set(splash, h.Name); name.text = h.Name;
            UiKit.Clear(pills); UiParts.Pill(pills, Data.Rar[h.R].Name, HeroWords.Rarity(h.R)); UiParts.ElementPill(pills, c, Data.Cols[c].Name); if (won) UiParts.Pill(pills, "Won", k.gold);
            UiKit.Clear(stats); UiParts.StatTile(stats, "Health", MenuText.Count(h.Hp)); UiParts.StatTile(stats, "Attack", MenuText.Count(h.Atk)); UiParts.StatTile(stats, "Charge", UiTheme.Fmt(h.Need));
            bool labPick = !Plain && AbilitySets.VariantOf(h.Name, Store.GetString(HeroesSettings.AbilityKey(h.Name))) != null; ability.text = HeroWords.Ability(h, c, labPick);
            UiKit.Clear(gem); var p = Plain ? Data.PiecePowerOf(h.Name) : Store.GetBool("heropieces") ? AbilityChoices.PieceOf(h.Name, Store) : null; gem.gameObject.SetActive(p != null); if (p != null) HeroWords.Gem(gem, h.Name, p, c, k.heroStar * 1.6f, k.bodyFont);
            bool given = app.DailyPage.Visible; choices.SetActive(!given && ChoiceKeys(h.Name).Count > 0);   // no choice and no team counts in the fight of the day
            bool any = app.FreePickOn, on = won && (any ? app.IsInFreeTeam(c, i) : app.PickTeam[c] == i);
            team.SetActive(won && !any && !given); team.Interactable = !on; team.SetLabel(on ? "On your Free play team" : "Put in Free play team");
            join.gameObject.SetActive(!won || any && !given); join.text = !won ? app.Progress.WhereJoins(HeroArtLibrary.Slug(h.Name)) : on ? "On your Free play team" : "Pick them on the team page";
            LayoutRebuilder.ForceRebuildLayoutImmediate(words); Apply();
        }

        void PutInTeam() { var (c, i) = HeroesScreen.Order()[at]; app.TapHero(c, i); Rebuild(); }

        // The settings that change this hero's ability or gem: the Lab's own rows, so there is one list of choices.
        static List<string> ChoiceKeys(string hero)
        {
            var l = new List<string>(); if (PlayerVersion.On) return l;   // no Lab, so every hero has the ability of the data
            if (AbilitySets.Variants(hero).Length > 0) l.Add(HeroesSettings.AbilityKey(hero)); if (Data.PieceOptions.ContainsKey(hero)) l.Add(HeroesSettings.PieceKey(hero)); return l;
        }

        void OpenChoices()
        {
            var (c, i) = HeroesScreen.Order()[at]; UiKit.Clear(sheet.Content); var lab = AbilityChoices.KitLab(Store);
            foreach (var key in ChoiceKeys(Data.Heroes[c][i].Name))
            {
                var info = Store.Defaults.Info(key); var rows = new List<UiToggleRow>(); if (info == null) continue; string set = key;
                UiParts.Section(sheet.Content, key == HeroesSettings.AbilityKey(Data.Heroes[c][i].Name) ? "Ability" : "Gem");
                for (int n = 0; n < info.choices.Length; n++)
                {
                    int me = n; string id = info.choices[n];
                    // one of the list is always on: a tap on it keeps it on
                    rows.Add(UiParts.ToggleRow(sheet.Content, key + "." + id, AbilityChoices.LabelOf(info, n, lab), AbilityChoices.DescribeOf(key, id, lab), Store.GetString(key) == id, _ => { Store.SetString(set, id); for (int r = 0; r < rows.Count; r++) rows[r].Set(r == me); Rebuild(); }));
                }
            }
            sheet.Open();
        }

        void Tick(float dt) { if (slide >= 1) return; slide = Mathf.Min(1, slide + dt / Mathf.Max(0.01f, C.heroTurn.x)); Apply(); }
        void Apply() { float s = Ease.OutCubic(slide); fade.alpha = s; splash.anchoredPosition = new Vector2(way * (1 - s) * C.heroTurn.y, 0); splash.GetChild(0).GetComponent<Image>().color = new Color(1, 1, 1, Mathf.Clamp01(0.25f + s)); }
    }

    /// <summary>A sideways swipe on the page of a hero. A short or an upright one does nothing.</summary>
    public sealed class HeroSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>1 for a swipe to the left (the next one), -1 for the other way.</summary>
        public Action<int> turned;
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e) { }
        public void OnEndDrag(PointerEventData e)
        {
            var d = e.position - e.pressPosition; float least = Screen.width * Tuning<ChapterTuning>.I.heroSwipe;
            if (Mathf.Abs(d.x) >= least && Mathf.Abs(d.x) > Mathf.Abs(d.y)) turned?.Invoke(d.x < 0 ? 1 : -1);
        }
    }

    /// <summary>The painting of a hero over the top of a page, fading into the page at its foot. The picture belongs to the art library, which the fight uses too, so a page only lets go of it.</summary>
    static class HeroSplash
    {
        public static RectTransform Build(RectTransform root, float height, float fade, out Image shade, out RectTransform box)
        {
            box = UiKit.Rect(root, "Splash"); box.anchorMin = new Vector2(0, 1); box.anchorMax = Vector2.one; box.pivot = new Vector2(0.5f, 1); box.sizeDelta = new Vector2(0, height); box.gameObject.AddComponent<RectMask2D>(); box.gameObject.AddComponent<CanvasGroup>();
            var splash = UiKit.CoverImage(box, "Cover", null, Color.white);
            shade = UiKit.Img(root, "Shade", Tuning<MenuTuning>.I.pageBase, UiKit.FadeDown()); shade.type = Image.Type.Simple; var sr = shade.rectTransform; sr.anchorMin = new Vector2(0, 1); sr.anchorMax = Vector2.one; sr.pivot = new Vector2(0.5f, 0.5f); sr.sizeDelta = new Vector2(0, fade); sr.anchoredPosition = new Vector2(0, -height + fade * 0.5f); sr.localScale = new Vector3(1, -1, 1);   // solid at the bottom
            return splash;
        }

        /// <summary>Shows a hero's painting. Null: none.</summary>
        public static void Set(RectTransform splash, string hero)
        {
            var art = hero == null ? null : HeroArtLibrary.HeroArt(hero); var im = splash.GetChild(0).GetComponent<Image>();
            im.sprite = art != null ? (art.splash != null ? art.splash : art.figure) : null; im.enabled = im.sprite != null;
            if (im.sprite != null) im.GetComponent<AspectRatioFitter>().aspectRatio = im.sprite.rect.width / im.sprite.rect.height;
            im.rectTransform.anchorMin = im.rectTransform.anchorMax = im.rectTransform.pivot = new Vector2(0.5f, 1);   // a tall picture keeps its top, where the face is
        }
    }

    /// <summary>What the pages of a hero say in the same words: the team page, the page of a hero who joins, and the Heroes page.</summary>
    static class HeroWords
    {
        public static Color Rarity(int r) { var l = Tuning<MenuTuning>.I.rarities; return l[Mathf.Clamp(r, 0, l.Length - 1)]; }

        /// <summary>"High Tide. Heals standing heroes 20%...". labPick: an ability chosen in the Lab, which the hero asset's own sentence does not describe.</summary>
        public static string Ability(HeroDef h, int c, bool labPick = false) => "<b>" + UiKit.Tint(h.Sp.Name + ".", UiParts.Element(c)) + "</b> " + (labPick ? MenuText.Ability(h, null, null) : MenuText.Ability(h));

        /// <summary>The mark of a hero's gem and what it does, into a row.</summary>
        public static void Gem(RectTransform row, string hero, PiecePowerDef p, int c, float mark, float font)
        {
            UiParts.PieceMark(row, hero, p.Key, mark, c);
            var line = UiParts.Text(row, UiKit.Tint("Gem, " + p.Name + ":", UiParts.Element(c)) + " " + p.Text, font, Tuning<MenuTuning>.I.ink2); UiKit.Le(line.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
        }
    }
}
