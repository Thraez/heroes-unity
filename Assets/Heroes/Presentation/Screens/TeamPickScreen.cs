using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// "Pick your team": the boss bar, one tab per element with that element's heroes as cards, the rules and contracts
    /// sheets, the team strip and the buttons that start a fight. With Free picks on, the strip is the lineup: tap a slot to
    /// fill it, tap two to swap them.
    /// </summary>
    public sealed class TeamPickScreen : MenuScreen
    {
        sealed class Tab { public UiButton button; public UiGradient shade; public Image rim, pointer; public TextMeshProUGUI hero; }
        sealed class Slot { public UiPortrait face; public Image mark; public TextMeshProUGUI name; }

        readonly UiPortrait[] bosses = new UiPortrait[Data.Bosses.Length]; readonly int[] bossOf = new int[Data.Bosses.Length];
        readonly Tab[] tabs = new Tab[5]; readonly Slot[] slots = new Slot[5];
        TextMeshProUGUI vsName, vsLine, lead, hint, power;
        RectTransform list; ScrollRect scroll; UiChoice modes;
        UiButton contractsButton, fight, back, restart, daily, change;
        MenuSheet rulesSheet, contractsSheet; SettingRowSet contractRows;
        int open, reveal = -1;   // the open element; the hero whose card the next rebuild brings into view (-1: keep the scroll)

        public TeamPickScreen(HeroesApp app) : base(app) { }
        static MenuTuning K => Tuning<MenuTuning>.I;

        /// <summary>Open a hero's element with its card in view. The next Rebuild shows it.</summary>
        public void Inspect(int c, int i)
        {
            if (c < 0 || c >= Data.Heroes.Length) return;
            open = c; reveal = Mathf.Max(0, i);
        }

        void OpenTab(int c)
        {
            int first = 0;
            for (int i = Data.Heroes[c].Length - 1; i >= 0; i--) if (OnTeam(c, i)) first = i;
            Inspect(c, first); Rebuild();
        }

        bool OnTeam(int c, int i) => app.FreePickOn ? app.IsInFreeTeam(c, i) : app.PickTeam[c] == i;
        static string First(string name) => name.Split(' ')[0];
        static string Short(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

        // ---------------------------------------------------------------- build

        public override void Build(RectTransform frame)
        {
            var k = K; var art = HeroArtLibrary.BossArt(Data.Bosses[0].Name);
            MakePage(frame, "TeamPick", null, null, art != null ? art.bg : null); Card.GetComponent<VerticalLayoutGroup>().spacing = k.teamGap;

            var head = UiParts.RowBox(Card, "Header", 16); UiParts.Title(head, "Pick your team");
            UiParts.IconButton(head, UiIcon.Gear, () => app.OpenSettings());   // the Lab is a row in Settings

            BuildBossBar(); BuildTabs();
            lead = UiParts.Text(Card, "", k.smallFont, k.ink2); lead.margin = new Vector4(8, 0, 8, 0);
            list = ScrollList(out scroll, k.heroCardGap);
            int glow = Mathf.RoundToInt(k.glowSize); list.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, glow, glow);   // room for the light round the picked card

            var two = UiParts.RowBox(Card, "Sheets");
            UiParts.Button(two, "How the fight works", UiStyle.Secondary, OpenRules, UiIcon.Info, true);
            contractsButton = UiParts.Button(two, "", UiStyle.Secondary, OpenContracts, UiIcon.Chevron, true); contractsButton.icon.transform.SetAsLastSibling();
            modes = UiParts.Choice(Card, new[] { "moves", "timed" }, new[] { "Boss acts per move", "Boss acts every " + Short(Data.TickS) + " s" }, "moves", v => Store.SetString(HeroesSettings.Mode, v));
            BuildStrip();

            var foot = UiParts.RowBox(Card, "Teams");
            restart = UiParts.Button(foot, "Restart", UiStyle.Danger, () => app.StartFightNow(), null, true);
            UiParts.Button(foot, "Random team", UiStyle.Secondary, () => app.RandomizeTeam(), null, true);
            daily = UiParts.Button(foot, "Daily fight", UiStyle.Secondary, () => app.StartDaily(), null, true);
            fight = UiParts.Button(Card, "Fight", UiStyle.Primary, () => app.StartFightNow(), UiIcon.Play);
            back = UiParts.Button(Card, "Back to the fight", UiStyle.Primary, () => app.BackToFight(), UiIcon.Play);

            rulesSheet = MakeSheet("RulesSheet", "How the fight works");
            contractsSheet = MakeSheet("ContractsSheet", "Contracts", "Each one makes the fight harder and adds 25% to the score. Pick at most " + Data.ConMax + ".");
            contractRows = new SettingRowSet(app);
            foreach (var c in Data.Contracts) { var info = Store.Defaults.Info(c.Key); if (info != null) contractRows.Add(contractsSheet.Content, info); }
        }

        void BuildBossBar()
        {
            var k = K; var bar = UiParts.Box(Card, "BossBar"); UiKit.Le(bar.gameObject, minH: k.vsHeight, prefH: k.vsHeight, flexW: 1, flexH: 0);
            var h = UiKit.Horz(bar, 20, 0); h.childForceExpandHeight = false; h.padding = new RectOffset(14, 12, 0, 0);
            var faces = UiParts.RowBox(bar, "Bosses", 8); UiKit.Le(faces.gameObject, flexW: 0, flexH: 0);
            for (int i = 0; i < bosses.Length; i++)
            {
                int n = i; var p = bosses[i] = UiParts.Portrait(faces, k.vsFace, () => app.OpenBossPreview(bossOf[n]));
                // the small "i" says the picture opens something
                var badge = UiKit.Img(p.rt, "Info", k.infoBadgeFill, UiKit.Rounded(k.infoBadge * 0.5f)); UiParts.Place(badge.rectTransform, new Vector2(1, 0), new Vector2(4, -4)); badge.rectTransform.sizeDelta = new Vector2(k.infoBadge, k.infoBadge);
                var icon = UiParts.Icon(badge.transform, UiIcon.Info, k.infoBadgeIcon).rectTransform; icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 0.5f); icon.anchoredPosition = Vector2.zero;
            }
            var words = UiKit.VBox(bar, "Words", 2, 0, TextAnchor.MiddleLeft); UiKit.Le(words.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            vsName = UiParts.Fitted(words, "", k.vsNameFont, k.white, true, TextAlignmentOptions.Left);
            vsLine = UiParts.Text(words, "", k.smallFont, k.ink2, oneLine: true);
            change = UiParts.Button(bar, "Change", UiStyle.Secondary, () => { if (app.ChapterPickFor != null) app.OpenChapter(app.ChapterPickAt); else app.OpenBossSelect(); }, null, true, k.vsChangeWidth);
        }

        void BuildTabs()
        {
            var k = K; var row = UiParts.RowBox(Card, "Tabs", 12);
            for (int i = 0; i < tabs.Length; i++)
            {
                int c = i; var t = tabs[i] = new Tab(); var b = t.button = new UiButton();
                b.fill = UiKit.Img(row, "Tab" + Data.Cols[c].Name, Color.white, UiKit.Rounded(k.tabCorner), true); b.rt = b.fill.rectTransform; t.shade = b.rt.gameObject.AddComponent<UiGradient>();
                UiKit.Vert(b.rt, 4, 0, TextAnchor.MiddleCenter, false); UiKit.Le(b.rt.gameObject, minW: 0, minH: k.tabHeight, prefW: 0, prefH: k.tabHeight, flexW: 1, flexH: 0);
                t.rim = UiKit.Img(b.rt, "Rim", k.tabLine, UiParts.Ring(k.tabCorner, 2)); t.rim.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; UiKit.Stretch(t.rim.rectTransform);
                var gem = UiKit.Img(b.rt, "Gem", Color.white); gem.sprite = BoardLook.Gem(c, 0); gem.preserveAspect = true; UiKit.Le(gem.gameObject, minW: k.tabGem, minH: k.tabGem, prefW: k.tabGem, prefH: k.tabGem, flexW: 0, flexH: 0);
                UiParts.Text(b.rt, Data.Cols[c].Name, k.tabNameFont, UiParts.Element(c), true, TextAlignmentOptions.Center, true);
                t.hero = UiParts.Text(b.rt, "", k.smallFont, k.ink2, false, TextAlignmentOptions.Center, true);
                t.pointer = UiParts.Icon(b.rt, UiIcon.Play, k.tabPointer, UiParts.Element(c)); var p = t.pointer.rectTransform; UiParts.Place(p, new Vector2(0.5f, 0), Vector2.zero);
                p.pivot = new Vector2(0.5f, 0.5f); p.anchoredPosition = new Vector2(0, -5); p.localEulerAngles = new Vector3(0, 0, -90);   // the play triangle, turned to point down
                UiKit.MakeClickable(b, () => OpenTab(c), Color.white);
            }
        }

        void BuildStrip()
        {
            var k = K; var box = UiParts.Box(Card, "Team"); UiKit.Vert(box, 6, 0).padding = new RectOffset(20, 20, 14, 14);
            var top = UiParts.RowBox(box, "Top"); var title = UiParts.Text(top, "Your team", k.sectionFont, k.gold, true, TextAlignmentOptions.Left, true);
            title.fontStyle |= FontStyles.UpperCase; title.characterSpacing = k.sectionSpacing; UiKit.Le(title.gameObject, flexW: 1);
            power = UiParts.Text(top, "", k.bodyFont, k.ink, true, TextAlignmentOptions.Right, true);
            hint = UiParts.Text(box, "", k.smallFont, k.ink2);
            var row = UiParts.RowBox(box, "Slots", 0);
            for (int i = 0; i < slots.Length; i++)
            {
                int s = i; var z = slots[i] = new Slot(); var b = new UiButton { fill = UiKit.Img(row, "Slot" + i, new Color(0, 0, 0, 0), null, true) }; b.rt = b.fill.rectTransform;
                UiKit.Vert(b.rt, 8, 0, TextAnchor.UpperCenter, false).padding = new RectOffset(0, 0, 6, 0); UiKit.Le(b.rt.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
                z.face = UiParts.Portrait(b.rt, k.stripFace); z.face.ShowGem(true);
                float off = k.stripMarkGap; z.mark = UiKit.Img(z.face.rt, "Mark", k.gold, UiParts.Ring(k.stripFace * 0.5f + off, k.stripMark)); UiKit.Stretch(z.mark.rectTransform, -off, -off, -off, -off); z.mark.transform.SetAsFirstSibling();
                z.name = UiParts.Text(b.rt, "", k.smallFont, k.white, true, TextAlignmentOptions.Center, true);
                UiKit.MakeClickable(b, () => { if (app.FreePickOn) app.TapSlot(s); else OpenTab(s); }, Color.white);
            }
        }

        // ---------------------------------------------------------------- sheets

        public void OpenContracts() { contractRows.Refresh(); contractsSheet.Open(); }

        public void OpenRules()
        {
            UiKit.Clear(rulesSheet.Content);
            foreach (var p in HowItWorks(app.FreePickOn, app.SwitchOn("tapfire"), app.SwitchOn("shapes"), app.ChapterPickFor == null && Store.GetString(HeroesSettings.Mode) == "timed"))
            { UiParts.Section(rulesSheet.Content, p.Key); UiParts.Text(rulesSheet.Content, p.Value, K.bodyFont, K.ink); }
            rulesSheet.Open();
        }

        const string SharedColours = "Heroes of one colour share its matches. A colour nobody has makes a random hero attack, with no charge.";

        /// <summary>The rules in short, header and text, worded for the switches that are on.</summary>
        public static List<KeyValuePair<string, string>> HowItWorks(bool free, bool tapFire, bool shapes, bool timed)
        {
            var l = new List<KeyValuePair<string, string>>(); void Add(string a, string b) => l.Add(new KeyValuePair<string, string>(a, b));
            Add("Matches", "Beat the boss. " + (free ? "Bring any five heroes. " : "Bring one hero for each colour. ") + "A match makes that colour's hero hit the boss for its Attack: x2 for 4 gems, x3 for 5 or more, and +15% for each step of a chain." + (free ? " " + SharedColours : ""));
            Add("Special gems", "A line of 4 leaves a blast gem, which clears its row and column when matched. A line of 5 leaves a prism, which shatters every gem of its colour.");
            Add("Abilities", "Matches fill the hero's charge. " + (tapFire ? "A full charge waits until you tap the hero, then its ability fires." : "A full charge fires its ability."));
            int lo = int.MaxValue, hi = 0; foreach (var b in Data.Bosses) { lo = Mathf.Min(lo, b.Turns); hi = Mathf.Max(hi, b.Turns); }
            string Every(double f) => lo == hi ? Short(lo * f) : Short(lo * f) + " to " + Short(hi * f);
            Add("The boss", timed ? "The boss acts on a clock: it attacks every " + Every(Data.TickS) + " seconds, whether you move or not." : "The boss acts on your moves: it attacks every " + Every(1) + " moves, so take your time.");
            Add("Team power", "Rarer heroes are stronger but cost more team power.");
            if (shapes) Add("Spell shapes", "Line a colour up as a 2x2 square (heals), an L (hits) or a T (shields) and that colour's hero casts it on top of the match.");
            return l;
        }

        // ---------------------------------------------------------------- rebuild

        protected override void OnShow() { Rebuild(); }

        public void Rebuild()
        {
            if (list == null || !Visible) return;   // text has no size while the screen is off; OnShow calls this again
            var k = K; bool free = app.FreePickOn, mid = app.MidFight; float y = list.anchoredPosition.y;

            ShowBoss();
            for (int c = 0; c < tabs.Length; c++) ShowTab(c, free);
            lead.text = !free ? "<b>" + UiKit.Tint(Data.Cols[open].Name + " gems", UiParts.Element(open)) + "</b> power this hero. " + PickLine(open)
                : !string.IsNullOrEmpty(app.FreeNote) ? UiKit.Tint(app.FreeNote, k.gold) : "Tap a hero to put it in slot " + (app.FreeCur + 1) + ", the one with the outer ring.";
            if (app.ChapterPickFor != null && app.Seated != null && open == app.SeatedColour) lead.text = "<b>" + UiKit.Tint(app.Seated, k.gold) + "</b> " + lead.text;
            ShowStrip(free);

            var chosen = Store.Contracts(); contractRows.Refresh();
            contractsButton.SetLabel(chosen.Length == 0 ? "Contracts: none" : "Contracts: " + chosen.Length + ", score +" + 25 * chosen.Length + "%");
            // a chapter fight brings its own rules: no contracts, no clock and no daily on its team screen
            bool chapter = app.ChapterPickFor != null; contractsButton.SetActive(!chapter); daily.SetActive(!chapter); change.SetLabel(chapter ? "Journey" : "Change");
            modes.rt.gameObject.SetActive(!chapter && Store.GetBool(HeroesSettings.TimedButton)); modes.Set(Store.GetString(HeroesSettings.Mode) == "timed" ? "timed" : "moves");
            restart.SetActive(mid); back.SetActive(mid); fight.SetActive(!mid);

            UiKit.Clear(list);
            var heroes = HeroesOf(open); var cards = new List<UiCard>(); var bodies = new List<RectTransform>();
            for (int i = 0; i < heroes.Count; i++) { cards.Add(HeroCard(open, i, heroes[i], out var body)); bodies.Add(body); }
            LayoutRebuilder.ForceRebuildLayoutImmediate(Card); LayoutRebuilder.ForceRebuildLayoutImmediate(list);
            // Each card is now as wide as the list, so its words know where they wrap and the card can be as high as they need.
            // A layout pass stops at a card (its content is not a layout group), so the text column gets a pass of its own.
            for (int i = 0; i < cards.Count; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(bodies[i]);
                cards[i].SetHeight(Mathf.Max(app.Owns(open, i) ? k.heroCardHeight : Tuning<ChapterTuning>.I.notWonHeight, LayoutUtility.GetPreferredHeight(bodies[i]) + cards[i].content.offsetMin.y * 2));
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);

            float view = ((RectTransform)scroll.transform).rect.height;
            if (reveal >= 0)
            {
                var row = cards[Mathf.Min(reveal, cards.Count - 1)].rt; float bottom = -row.anchoredPosition.y + row.rect.height * row.pivot.y;
                y = bottom + k.glowSize - view; reveal = -1; scroll.velocity = Vector2.zero;
            }
            list.anchoredPosition = new Vector2(0, Mathf.Clamp(y, 0, Mathf.Max(0, list.rect.height - view)));
        }

        // Says how many there are to pick from: heroes still to be won stand greyed under them.
        string PickLine(int c)
        {
            int n = 0, all = Data.Offered(c); for (int i = 0; i < all; i++) if (app.Owns(c, i)) n++;
            return n <= 1 ? "Win more heroes to have a choice here." : "Pick one of " + (n == 2 ? "two" : n == 3 ? "three" : n == 4 ? "four" : n.ToString()) + ".";
        }

        void ShowBoss()
        {
            var cf = app.ChapterPickFor; bool elements = app.SwitchOn("elements"); var set = cf != null ? System.Array.ConvertAll(cf.bosses, b => b.boss) : Store.Bosses; bool single = set.Length == 1;
            for (int i = 0; i < bosses.Length; i++)
            {
                bosses[i].rt.gameObject.SetActive(i < set.Length); if (i >= set.Length) continue;
                bossOf[i] = set[i];
                bosses[i].SetBoss(Data.Bosses[bossOf[i]]);
            }
            if (cf != null) { vsName.text = cf.name; vsLine.text = cf.hard ? UiKit.Tint("Hard fight.", Tuning<ChapterTuning>.I.hard) + " " + BossSet.Names(set) : single ? "vs " + Data.Bosses[set[0]].Name : cf.wayOrder ? "All four, in your order" : BossSet.Names(set); if (app.ChapterPickEasier) vsLine.text = ChapterScreen.EasierLabel(app.Journey.Chapter(app.ChapterPickAt)); return; }
            vsName.text = single ? "vs " + app.BossName() : app.BossName();
            if (!single) { vsLine.text = set.Length == Data.Bosses.Length ? "Every boss" : BossSet.Names(set); return; }
            var d = Data.Bosses[set[0]]; string resists = MenuText.Resists(d);
            vsLine.text = Data.Cols[d.El].Name + " boss" + (!elements ? "" : ". " + MenuText.Weak(d) + " hits x1.5" + (resists.Length > 0 ? ", " + resists + " x0.75." : "."));
        }

        void ShowTab(int c, bool free)
        {
            var k = K; var t = tabs[c]; bool on = c == open; var e = UiParts.Element(c);
            t.shade.Set(on ? UiParts.ElementDark(c) : k.tabTop, k.tabBottom); t.rim.color = on ? e : k.tabLine; t.pointer.gameObject.SetActive(on);
            if (!free) { t.hero.text = First(Data.Heroes[c][app.PickTeam[c]].Name); return; }
            int n = 0; string who = "none"; foreach (var p in app.FreeTeam) if (p[0] == c) { n++; who = First(Data.Heroes[c][p[1]].Name); }
            t.hero.text = n > 1 ? n + " heroes" : who;
        }

        void ShowStrip(bool free)
        {
            var k = K; power.text = "Team power " + UiKit.Tint(Data.TeamCost(app.CurrentTeam()).ToString(CultureInfo.InvariantCulture), k.gold);
            var colours = new HashSet<int>();
            for (int s = 0; s < slots.Length; s++)
            {
                int c = free ? app.FreeTeam[s][0] : s, i = free ? app.FreeTeam[s][1] : app.PickTeam[s]; var z = slots[s]; colours.Add(c);
                z.face.SetHero(c, i); z.name.text = First(Data.Heroes[c][i].Name);
                bool swap = free && s == app.FreePend, mark = swap || (free ? s == app.FreeCur : s == open);
                z.mark.gameObject.SetActive(mark); z.mark.color = swap ? k.white : free ? k.gold : UiParts.Element(c);
            }
            hint.gameObject.SetActive(free);
            if (free) hint.text = (app.FreePend >= 0 ? "Tap another slot to swap the two, or a card to replace this hero." : "Left to right is the column order. Tap a slot to fill it, tap two to swap.")
                + (colours.Count < 5 ? "\n" + SharedColours : "");
        }

        // ---------------------------------------------------------------- hero cards

        // The heroes of a colour with the numbers the next fight gives them: level, rank and Swap credit change them. The
        // rules do the sum, in a game that is never played.
        List<HeroDef> HeroesOf(int c) => HeroesOf(Store, c, app.ChapterPickFor != null);
        /// <summary>The same for the Heroes page. plain: the heroes as they are in the data, which is how the journey plays them.</summary>
        internal static List<HeroDef> HeroesOf(SettingsStore Store, int c, bool plain)
        {
            var l = new List<HeroDef>(); int n = Data.Offered(c);
            for (int i = 0; i < n; i++) l.Add(Data.Heroes[c][i]);
            if (plain) return l;   // the chapter plays every hero as it is in the data
            var lab = AbilityChoices.KitLab(Store); for (int i = 0; i < n; i++) l[i] = KitTrials.Of(l[i], lab);
            int level = Store.GetInt(HeroesSettings.Level), rank = Store.GetInt(HeroesSettings.Rank); bool credit = Store.GetBool("swapcredit");
            var picks = AbilityChoices.Picks(Store);   // the Lab's ability switch, read the way the fight reads it
            if (level <= 1 && rank <= 0 && !credit && picks.Length == 0) return l;
            var team = new TeamPick[5]; for (int i = 0; i < team.Length; i++) team[i] = TeamPick.Pair(c, Mathf.Min(i, n - 1));
            lab.freepick = true; lab.swapcredit = credit;
            var g = Rules.NewGame(new GameOptions { Seed = 1, Team = team, Mode = "moves", Boss = 0, Contracts = new string[0], Lab = lab, Level = level, Rank = rank, Abilities = picks });
            for (int i = 0; i < n && i < g.team.Length; i++) { var h = l[i].Clone(); var t = g.team[i]; h.Hp = t.Max; h.Atk = t.Atk; h.Need = t.Need; h.Sp = t.Sp; l[i] = h; }
            return l;
        }

        /// <summary>The ability text with its numbers filled in. The filling is Data.Words, the same for every screen.</summary>
        public static string AbilityText(HeroDef h)
        {
            return Data.Words(h.Sp.Text, h.Sp);
        }

        UiCard HeroCard(int c, int i, HeroDef h, out RectTransform body)
        {
            var k = K; bool owned = app.Owns(c, i), on = owned && OnTeam(c, i); var e = UiParts.Element(c);
            var card = UiParts.Card(list, "Hero" + i, k.heroCardHeight, owned ? () => app.TapHero(c, i) : (System.Action)null); card.SetSelected(on, e);
            Bust(card, h.Name, c, on, owned);

            body = UiKit.VBox(card.content, "Body", 6); body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 16, 12);
            UiKit.Stretch(body, k.heroTextLeft, 0, k.heroTextRight, 0);
            UiParts.Text(body, h.Name, k.heroNameFont, owned ? k.white : k.ink2, true, oneLine: true);
            if (!owned)
            {
                // not won yet: where they join is the first thing said, then what they would bring
                UiParts.Text(body, app.Progress.WhereJoins(HeroArtLibrary.Slug(h.Name)), k.bodyFont, k.gold, true, oneLine: true);
                UiParts.Text(body, UiKit.Tint(Data.Rar[h.R].Name, k.rarities[Mathf.Clamp(h.R, 0, k.rarities.Length - 1)]) + "  " + h.Sp.Name, k.smallFont, k.ink2, true, oneLine: true);
                UiParts.Text(body, MenuText.Ability(h), k.smallFont, k.ink2);
                return card;
            }
            var rar = UiParts.Text(body, UiKit.Tint(Data.Rar[h.R].Name, k.rarities[Mathf.Clamp(h.R, 0, k.rarities.Length - 1)]) + " · cost " + Data.Rar[h.R].Cost, k.smallFont, k.ink3, true, oneLine: true);
            rar.fontStyle |= FontStyles.UpperCase; rar.characterSpacing = 8;
            var stats = UiParts.RowBox(body, "Stats", 26, TextAnchor.LowerLeft);
            UiParts.Stat(stats, "Health", MenuText.Count(h.Hp)); UiParts.Stat(stats, "Attack", MenuText.Count(h.Atk)); UiParts.Stat(stats, "Charge", Short(h.Need));
            string hits = h.Sp.Hit > 0 ? "  <size=" + UiTheme.Fmt(k.smallFont) + ">hits " + Short(h.Sp.Hit) + "x</size>" : "";
            // A Lab pick shares its name with the default, so the hero asset's own sentence would describe the wrong one.
            bool labPick = app.ChapterPickFor == null && AbilitySets.VariantOf(h.Name, Store.GetString(HeroesSettings.AbilityKey(h.Name))) != null;
            string tag = labPick ? "  <size=" + UiTheme.Fmt(k.smallFont) + ">" + UiKit.Tint("Lab choice", k.gold) + "</size>" : "";
            UiParts.Text(body, UiKit.Tint(h.Sp.Name, e) + hits + tag, k.heroAbilityFont, k.ink2, true, oneLine: true);
            UiParts.Text(body, labPick ? MenuText.Ability(h, null, null) : MenuText.Ability(h), k.bodyFont, k.ink);
            if (app.SwitchOn("heropieces")) { var p = app.ChapterPickFor != null ? Data.PiecePowerOf(h.Name) : AbilityChoices.PieceOf(h.Name, Store); if (p != null)
                {
                    HeroWords.Gem(UiParts.RowBox(body, "PiecePower", 10, TextAnchor.UpperLeft), h.Name, p, c, k.heroStar * 1.4f, k.smallFont);
                } }
            if (app.SwitchOn("wants") && !string.IsNullOrEmpty(h.Want) && Data.Wants.TryGetValue(h.Want, out var w)) UiParts.Text(body, "Wants: " + w.Short, k.smallFont, k.gold);
            if (app.SwitchOn("bonds")) UiParts.Text(body, "Bond: " + Data.PartnerOf(c, i).Name, k.smallFont, k.gold);
            bool done = Store.HasFeat(h.Name); var feat = UiParts.RowBox(body, "Feat", 10); UiParts.Star(feat, done, k.heroStar);
            UiParts.Text(feat, (done ? "Feat done: " : "Feat: ") + Data.FeatTxt[i % Data.FeatTxt.Length], k.smallFont, done ? k.gold : k.ink3, oneLine: true);

            if (on) UiParts.Place(UiParts.Ribbon(card.content, "On team", e).rt, Vector2.one, new Vector2(-16, -16));
            return card;
        }

        // The hero at the left, cut by the card and fading out at the bottom. It grows with the card.
        static void Bust(UiCard card, string name, int c, bool on, bool owned)
        {
            var k = K; var box = UiKit.Rect(card.content, "Bust"); box.gameObject.AddComponent<RectMask2D>();
            box.anchorMin = Vector2.zero; box.anchorMax = new Vector2(0, 1); box.pivot = new Vector2(0, 0.5f); box.offsetMin = Vector2.zero; box.offsetMax = new Vector2(k.heroBustWidth, 0);
            var light = UiKit.Img(box, "Light", UiParts.ElementDark(c)); light.sprite = UiParts.FadeRight(); UiKit.Stretch(light.rectTransform);
            var art = HeroArtLibrary.HeroArt(name);
            if (art != null && art.bust != null)
            {
                var im = UiKit.Img(box, "Picture", on ? Color.white : owned ? k.heroNotPicked : Tuning<ChapterTuning>.I.notWon); im.sprite = art.bust;
                var r = im.rectTransform; r.anchorMin = new Vector2(0.5f, 0); r.anchorMax = new Vector2(0.5f, 1); r.pivot = new Vector2(0.5f, 0); r.anchoredPosition = Vector2.zero; r.sizeDelta = Vector2.zero;
                var fit = im.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth; fit.aspectRatio = art.bust.rect.width / Mathf.Max(1, art.bust.rect.height);
            }
            else UiKit.Stretch(UiParts.Text(box, name.Substring(0, 1), k.heroBustWidth * 0.5f, UiParts.Element(c), true, TextAlignmentOptions.Center, true).rectTransform);
            var low = UiKit.Img(box, "Fade", UiParts.CardColour); low.sprite = UiKit.FadeDown(); UiKit.Stretch(low.rectTransform); low.rectTransform.anchorMax = new Vector2(1, 0.28f); low.rectTransform.localScale = new Vector3(1, -1, 1);   // solid at the bottom
        }
    }
}
