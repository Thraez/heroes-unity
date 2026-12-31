using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The menu root. Finds the HeroesGame, builds every screen from code on a canvas layer above the fight, shows the boss
    /// select first (like the HTML), and talks to the fight only through IFightHost. Add one to the scene with
    /// Heroes, Scene, Add app to Main scene.
    /// </summary>
    public sealed class HeroesApp : MonoBehaviour
    {
        [Tooltip("Found in the scene when empty.")] public HeroesGame game;
        [Tooltip("Optional. Resources/UiTheme is used when empty, then the code defaults.")] public UiTheme theme;
        [Tooltip("Sorting order of the menu layer. Higher draws on top of the fight and its effects.")] public int sortingOrder = 100;

        public UiTheme Theme { get; private set; }
        public SettingsStore Store { get; set; }
        /// <summary>The fight. Set it before Start to use something other than the HeroesGame adapter (tests).</summary>
        public IFightHost Host { get; set; }
        public RectTransform Frame { get; private set; }

        BossSelectScreen bossSel; TeamPickScreen teamPick; SettingsPanel settings; LabPanel labPanel; PauseScreen pause; BossInfoModal info; ResultsScreen results; DiscoveriesScreen discoveries; ChapterScreen chapterPage; JoinScreen joinPage; ChoiceScreen choicePage; HeroesScreen heroesPage; HeroScreen heroPage; DailyScreen dailyPage;
        MenuScreen[] all;
        DiscoveryRibbon ribbon;
        GameObject pauseBtn, bossZone;

        // team state (the HTML's team, fteam, fcur, fpend and fpNote)
        public int[] PickTeam = { 1, 1, 1, 1, 1 };
        public int[][] FreeTeam = { new[] { 0, 1 }, new[] { 1, 1 }, new[] { 2, 1 }, new[] { 3, 1 }, new[] { 4, 1 } };
        public int FreeCur, FreePend = -1; public string FreeNote = "";

        DayInfo daily; DailyOutcome dailyOutcome; bool saveResults = true, fightStarted, inited, dirty, savingTeam, infoWasPaused, resultsPending; float resultsAt;
        TutorialCoach coach;
        readonly FightDamage damage = new FightDamage();
        /// <summary>Damage to the boss by each hero over the running or last fight, for the results screen.</summary>
        public FightDamage Damage => damage;
        /// <summary>The first-fight tutorial and the hints (Screens/TutorialCoach.cs).</summary>
        public TutorialCoach Coach => coach;

        /// <summary>True while a fight that this app started is still running.</summary>
        public bool MidFight => fightStarted && Host != null && !Host.StandIn && Host.Game != null && !Host.Game.over;
        public bool AnyMenuOpen { get { foreach (var s in all) if (s.Visible) return true; return false; } }

        /// <summary>When false (PlayMode tests set it), the menus wait for an explicit Init() and the fight starts on its own as before.</summary>
        public static bool AutoOpen = true;
        void Start() { if (AutoOpen) Init(); }

        /// <summary>Build everything. Safe to call twice.</summary>
        public void Init()
        {
            if (inited) return; inited = true;
            Theme = theme != null ? theme : UiTheme.I;
            if (Store == null) Store = SettingsStore.I;
            if (game == null) game = FindFirstObjectByType<HeroesGame>();
            if (Host == null)
            {
                var ad = GetComponent<FightHostAdapter>(); if (ad == null) ad = gameObject.AddComponent<FightHostAdapter>();
                ad.Bind(game); Host = ad;
            }
            var cv = game != null && game.canvas != null ? game.canvas : FindFirstObjectByType<Canvas>();
            if (game != null && game.canvas == null) game.canvas = cv;   // so HeroesGame does not pick up the menu layer's canvas as its own
            UiKit.EnsureEventSystem();
            BuildFrame(cv);

            bossSel = new BossSelectScreen(this); teamPick = new TeamPickScreen(this); settings = new SettingsPanel(this); labPanel = new LabPanel(this);
            pause = new PauseScreen(this); info = new BossInfoModal(this); results = new ResultsScreen(this); discoveries = new DiscoveriesScreen(this);
            if (Progress == null) Progress = new ChapterProgress(); chapterPage = new ChapterScreen(this); joinPage = new JoinScreen(this); choicePage = new ChoiceScreen(this); heroesPage = new HeroesScreen(this); heroPage = new HeroScreen(this); dailyPage = new DailyScreen(this);
            if (JourneyStart.Runs) JourneyStart.Run(Store);   // before anything marks this device as played
            all = new MenuScreen[] { bossSel, teamPick, pause, results, settings, labPanel, info, discoveries, chapterPage, joinPage, choicePage, heroesPage, heroPage, dailyPage };
            BuildHud();
            foreach (var s in all) if (s != labPanel || !PlayerVersion.On) s.Build(Frame);   // the player version has no Lab: nothing below opens one
            ribbon = new DiscoveryRibbon(Frame); Discoveries.Found += ribbon.Enqueue;
            coach = TutorialCoach.Create(this);       // above the boss tap zone, under the pause button and every menu
            pauseBtn.transform.SetAsLastSibling();

            LoadTeam();
            Store.Changed += OnStoreChanged;
            Host.FightOver += OnFightOver;
            Host.FightEvent += OnFightEvent;
            var pending = TakePending();
            if (pending != null) { coach.QuietNextFight(); LaunchOptions(pending, FightKind.Launcher, false); }   // a launcher fight is a tool: no saved bests or feats
            else if (TutorialGate.ShouldRunFirstTime) FirstLaunch();   // the guided fight instead of boss select
            else OpenHome();
        }

        void OnApplicationQuit() { WriteDown(); PlayLog.End("quit"); }

        void OnDestroy()
        {
            PlayLog.End("quit");
            if (Store != null) Store.Changed -= OnStoreChanged;
            if (ribbon != null) Discoveries.Found -= ribbon.Enqueue;
            Discoveries.Stop();
            if (Host != null) { Host.FightOver -= OnFightOver; Host.FightEvent -= OnFightEvent; }
        }

        void BuildFrame(Canvas cv)
        {
            var root = UiKit.Rect(cv != null ? cv.transform : transform, "HeroesMenus"); UiKit.Stretch(root);
            var c = root.gameObject.AddComponent<Canvas>(); c.overrideSorting = true; c.sortingOrder = sortingOrder;
            root.gameObject.AddComponent<GraphicRaycaster>();
            Frame = UiKit.Rect(root, "Frame");
            Frame.anchorMin = Frame.anchorMax = Frame.pivot = new Vector2(0.5f, 0.5f); Frame.sizeDelta = new Vector2(1080, 2400); Frame.anchoredPosition = Vector2.zero;
            var fit = Frame.gameObject.AddComponent<UiFrameFit>(); fit.parent = root; fit.frame = Frame;
            ScreenBars.Create(cv != null ? cv.transform : transform, sortingOrder + 10, Tuning<HeroesGameTuning>.I.screenBack);
        }

        // The pause button, and a see-through tap area over the boss that opens the boss info.
        void BuildHud()
        {
            var z = UiKit.Img(Frame, "BossTapZone", new Color(0, 0, 0, 0), null, true);
            var zr = z.rectTransform; zr.anchorMin = zr.anchorMax = Vector2.zero; zr.pivot = Vector2.zero; zr.anchoredPosition = new Vector2(40, 1700); zr.sizeDelta = new Vector2(1000, 500);
            var zb = z.gameObject.AddComponent<Button>(); zb.transition = Selectable.Transition.None; zb.targetGraphic = z; zb.onClick.AddListener(OpenBossInfo);
            bossZone = z.gameObject;

            var b = UiKit.Button(Frame, "II", Theme, false, OpenPause, Theme.pauseSize.y, Theme.pauseGlyph, TMPro.TextAlignmentOptions.Center, 0);
            var br = b.rt; br.anchorMin = br.anchorMax = Vector2.zero; br.pivot = new Vector2(1, 1); br.anchoredPosition = Theme.pausePos; br.sizeDelta = Theme.pauseSize;
            b.fill.color = Theme.pauseFill; b.edge.color = Theme.pauseRim;
            UiKit.Stretch(b.fill.rectTransform, Theme.pauseRimWidth, Theme.pauseRimWidth, Theme.pauseRimWidth, Theme.pauseRimWidth);
            pauseBtn = br.gameObject;
        }

        void Update()
        {
            if (!inited) return;
            WriteDown();
            var keys = UnityEngine.InputSystem.Keyboard.current;   // Android sends its back button as Escape
            if (keys != null && keys.escapeKey.wasPressedThisFrame) Back();
            NewDay();
            if (dirty) { dirty = false; bossSel.Rebuild(); if (teamPick.Visible) teamPick.Rebuild(); settings.Refresh(); labPanel.Refresh(); pause.Refresh(); }
            if (resultsPending && ResultsDue(Time.unscaledTime - resultsAt, Host.CheerTime, Tapped(), Theme))
            {
                resultsPending = false;
                if (Host.Game != null && Host.Game.over && !AnyMenuOpen) { results.Present(Host.Game, daily != null ? dailyOutcome : null, saveResults, InChapterFight ? outcome : null); ShowOnly(results); }
            }
            bool live = MidFight && !AnyMenuOpen;
            // a Lab preview on the stand-in fight: the pause button gives the way back, and the Lab returns when the preview ends
            bool standing = Host.StandIn && !AnyMenuOpen;
            if (standing && !Host.PreviewRunning) EndPreviewView();
            // the Lab's stand-in fight is not a real fight: the menu music stays, even when a boss preview asks for the mega or fight loop
            if (Host.StandIn && Heroes.Presentation.Audio.HeroesAudio.WantedMusic != Heroes.Presentation.Audio.MusicId.Menu) Heroes.Presentation.Audio.HeroesAudio.PlayMusic(Heroes.Presentation.Audio.MusicId.Menu);
            // the tapped hero panel lies over the lower boss scene, inside the boss tap zone: while it shows, a tap there is
            // for the panel and its fire button, not the boss info
            var heroPanel = live ? Host.PartRect(FightPart.AbilityPanel, 0) : null;
            bool panelUp = heroPanel != null && heroPanel.gameObject.activeInHierarchy;
            int sleep = PhoneRules.Sleep(live); if (Screen.sleepTimeout != sleep) Screen.sleepTimeout = sleep;
            ribbon.Tick(Time.unscaledDeltaTime, live && !Host.Busy && !(coach != null && coach.Blocking), Store.GetBool(HeroesSettings.ReducedMotion));
            pauseBtn.SetActive(live || standing); bossZone.SetActive(live && !Host.Busy && !panelUp && (coach == null || !coach.Blocking));
        }

        // ---------------------------------------------------------------- leaving the app

        // The home button, a call or the notification shade: hold the fight behind the pause menu and save. Time does not
        // skip on the way back: the fight and its effects take at most 0.1 s from any one frame.
        void OnApplicationPause(bool away) { if (away) Leave(); }

        // A call banner or the shade takes the focus without stopping the app. Only on a phone: a desktop window that loses the focus plays on.
        void OnApplicationFocus(bool here)
        {
            if (!Application.isMobilePlatform) return;
            AudioListener.volume = here ? 1 : 0;
            if (!here) Leave();
        }

        void Leave()
        {
            if (!inited) return;
            PlayLog.Note("away");
            WriteDown();
            if (MidFight && !AnyMenuOpen) OpenPause();
            PlayerPrefs.Save();
        }

        // ---------------------------------------------------------------- store changes

        void OnStoreChanged(string key)
        {
            if (key == "team") { if (!savingTeam && chapterPick < 0) LoadTeam(); }
            if (key == HeroesSettings.AllOpen || key == HeroesSettings.Chapter) { if (chapterPick < 0) LoadTeam(); }   // what the player may use changed
            if (key == "reset") { Progress?.Load(); if (chapterPick < 0) LoadTeam(); }
            dirty = true;     // freepick, wants, bonds, elements, shapes, mode and the rest all redraw the boss and team screens (and the rows) next frame
        }

        // ---------------------------------------------------------------- team state

        void LoadTeam()
        {
            var t = Store.Team;
            if (t.Length == 5 && t[0].IsPair) { for (int i = 0; i < 5; i++) FreeTeam[i] = new[] { t[i].C, t[i].Pick }; }
            else if (t.Length == 5) { for (int i = 0; i < 5; i++) PickTeam[i] = t[i].Pick; }
            // shown as it will be played: a hero the player does not have never stands on the team page
            PickTeam = Ownership.Safe(PickTeam, OwnsFree); FreeTeam = Ownership.Safe(FreeTeam, OwnsFree);
            FreeCur = 0; FreePend = -1; FreeNote = "";
        }

        /// <summary>PlayMode tests set it, so a test that is not about ownership has every hero and boss.</summary>
        public static bool OpenForTests;
        /// <summary>Free play offers every hero and boss: the switch "Everything open", or no journey to win them in.</summary>
        public bool AllOpen => OpenForTests || !ChapterOn || Store.GetBool(HeroesSettings.AllOpen);
        bool OwnsFree(int c, int i) => AllOpen || Progress.Owned.Has(c, i);
        /// <summary>Whether the team screen lets this hero be picked: won ones only in the journey, and in Free play unless everything is open.</summary>
        public bool Owns(int c, int i) => chapterPick >= 0 ? Progress.Owned.Has(c, i) : OwnsFree(c, i);
        /// <summary>Whether the player has this hero, wherever they look: won in the journey, or everything is open.</summary>
        public bool HasHero(int c, int i) => OwnsFree(c, i);
        /// <summary>Whether Free play offers this boss: beaten in the journey, or everything is open. The Last Folio is met nowhere else, so its switch alone decides.</summary>
        /// <summary>The bosses the next free fight really has: the stored set without any that is not open now (a boss whose switch was turned off again).</summary>
        public int[] FreeBosses { get { var o = Store.BuildOptions(1); return FightGate.Check(o, FightKind.Free, (c, p) => true, BossOpen) ? FightGate.BossesOf(o) : Store.Bosses; } }
        public bool BossOpen(int boss) => boss >= Data.MainBosses ? Store.GetBool("names") : AllOpen || Progress.Beaten(boss);

        void SaveTeam() { if (chapterPick >= 0) { Progress.Team = PickTeam; return; } savingTeam = true; Store.Team = CurrentTeam(); savingTeam = false; }

        public bool FreePickOn => chapterPick < 0 && Store.GetBool("freepick");

        /// <summary>The team the next fight uses: pairs with Free picks, else one pick per colour.</summary>
        public TeamPick[] CurrentTeam()
        {
            if (!FreePickOn) return TeamPick.Picks(PickTeam);
            var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(FreeTeam[i][0], FreeTeam[i][1]); return t;
        }

        public bool IsInFreeTeam(int c, int i) { foreach (var t in FreeTeam) if (t[0] == c && t[1] == i) return true; return false; }

        /// <summary>Open a hero's element tab on the team screen with its card in view, without picking it.</summary>
        public void InspectHero(int c, int i) { teamPick.Inspect(c, i); teamPick.Rebuild(); }

        /// <summary>A hero card was tapped.</summary>
        public void TapHero(int c, int i)
        {
            if (!Owns(c, i)) return;
            if (FreePickOn)
            {
                if (IsInFreeTeam(c, i)) FreeNote = "Already on your team.";
                else { FreeTeam[FreeCur] = new[] { c, i }; FreeCur = (FreeCur + 1) % 5; FreePend = -1; FreeNote = ""; }
            }
            else PickTeam[c] = i;
            SaveTeam(); teamPick.Rebuild();
        }

        /// <summary>A lineup slot was tapped: first tap marks it, a second tap on another slot swaps them.</summary>
        public void TapSlot(int s)
        {
            if (FreePend < 0) { FreePend = s; FreeCur = s; }
            else if (FreePend == s) FreePend = -1;
            else { var tmp = FreeTeam[FreePend]; FreeTeam[FreePend] = FreeTeam[s]; FreeTeam[s] = tmp; FreePend = -1; }
            FreeNote = ""; SaveTeam(); teamPick.Rebuild();
        }

        public void RandomizeTeam()
        {
            if (FreePickOn) { FreeTeam = DailyFight.RandomFree(Owns); FreePend = -1; FreeNote = ""; }
            else PickTeam = DailyFight.RandomTeam(Owns);
            SaveTeam(); teamPick.Rebuild();
        }

        /// <summary>The two sheets of the team screen, for tests. Open the team screen first.</summary>
        public void OpenTeamRules() { teamPick.OpenRules(); }
        public void OpenContracts() { teamPick.OpenContracts(); }

        public string BossName()
        {
            return BossSet.Title(FreeBosses);
        }

        // ---------------------------------------------------------------- navigation

        void ShowOnly(MenuScreen s)
        {
            foreach (var x in all) if (x != s) x.Hide();
            s.Show();
            if (s != pause) Heroes.Presentation.Audio.HeroesAudio.PlayMusic(Heroes.Presentation.Audio.MusicId.Menu);   // any menu screen but pause (a fight is still on behind it)
        }

        void HideAll() { foreach (var x in all) x.Hide(); }

        void HoldFight(bool on) { if (Host != null) Host.Paused = on; }

        /// <summary>The first page: the journey, or the boss page while the journey is off.</summary>
        public void OpenHome() { if (ChapterOn) AfterNews(() => OpenChapter(), false); else OpenBossSelect(); }
        public void OpenBossSelect() { LeaveChapterPick(); PlayLog.Note("bossSelect"); HoldFight(true); bossSel.Rebuild(); ShowOnly(bossSel); }
        /// <summary>The team screen: the chapter's own while a chapter fight is on or just over, else the normal one.</summary>
        public void OpenTeamPick()
        {
            if (DailyOn != null) { OpenDaily(); return; }   // its team is given
            if (!InChapterFight) { OpenPlainTeamPick(); return; }
            if (!Progress.Open(chapterAt)) { OpenChapter(); return; }   // the journey was reset during the fight: it is closed now
            if (chapterFight.freeTeam) { Progress.PickSide(chapterAt, chapterSide); OpenChapterTeam(chapterAt, chapterEasy); } else OpenChapter();
        }
        void OpenPlainTeamPick() { LeaveChapterPick(); PlayLog.Note("team"); HoldFight(true); ShowOnly(teamPick); }
        /// <summary>Runs a Lab preview. With no fight running, a quiet stand-in fight is started behind the panel first (it closes with the Lab).</summary>
        public bool RunPreview(System.Func<IFightHost, bool> play)
        {
            if (PlayerVersion.On || Host == null || play == null) return false;
            if (!MidFight) { Host.HideTrait = false; Host.Place = null; Host.StartStandIn(); }
            Resume();
            return play(Host);
        }

        /// <summary>The preview is over (or the player pressed pause during it): back to the first page with the Lab open.</summary>
        void EndPreviewView() { OpenHome(); OpenLab(); }

        /// <summary>One step back: closes the top panel, pauses a running fight, or asks to quit on the first screen (BackButton has the list).</summary>
        public void Back()
        {
            MenuScreen top = null;
            foreach (var s in all) if (s.Visible && (top == null || s.Root.GetSiblingIndex() > top.Root.GetSiblingIndex())) top = s;
            var from = top == null ? BackFrom.Fight : top == bossSel ? BackFrom.BossSelect : top == teamPick ? BackFrom.TeamPick : top == pause ? BackFrom.Pause
                : top == results ? BackFrom.Results : top == settings ? BackFrom.Settings : top == labPanel ? BackFrom.Lab : top == discoveries ? BackFrom.Discoveries : top == chapterPage ? BackFrom.Chapter : top == joinPage ? BackFrom.Join : top == choicePage ? BackFrom.Choice : top == heroesPage ? BackFrom.Heroes : top == heroPage ? BackFrom.Hero : top == dailyPage ? BackFrom.Daily : BackFrom.BossInfo;
            if (top != null) Heroes.Presentation.Audio.HeroesAudio.UiBack();
            switch (BackButton.Next(from, top != null && top.SheetOpen, MidFight, ChapterOn))
            {
                case BackTo.CloseSheet: top.BackOutOfSheet(); break;
                case BackTo.CloseSettings: CloseSettings(); break;
                case BackTo.CloseLab: CloseLab(); break;
                case BackTo.CloseBossInfo: CloseBossInfo(); break;
                case BackTo.CloseDiscoveries: CloseDiscoveries(); break;
                case BackTo.CloseHeroes: CloseHeroes(); break;
                case BackTo.CloseHero: CloseHero(); break;
                case BackTo.CloseDaily: CloseDaily(); break;
                case BackTo.Fight: BackToFight(); break;
                case BackTo.Later: joinPage.Later(); break;
                case BackTo.Stay: break;
                case BackTo.TeamPick: if (from == BackFrom.BossSelect) OpenPlainTeamPick(); else if (InChapterFight) AfterNews(() => OpenChapter(), false); else OpenTeamPick(); break;
                case BackTo.BossSelect: if (chapterPick >= 0) OpenChapter(chapterPick); else OpenBossSelect(); break;
                case BackTo.Chapter: OpenChapter(); break;
                case BackTo.AskQuit: top.AskQuit(); break;
                default: OpenPause(); break;   // does nothing when no fight runs
            }
        }

        public void OpenPause() { if (Host != null && Host.StandIn && !AnyMenuOpen) { EndPreviewView(); return; } if (!MidFight) return; PlayLog.Note("pause"); HoldFight(true); ShowOnly(pause); }
        public void OpenSettings() { PlayLog.Note("settings"); settings.Show(); }
        public void CloseSettings() { settings.Hide(); }
        public void OpenLab() { if (PlayerVersion.On) return; PlayLog.Note("lab"); labPanel.Show(); }
        /// <summary>Opens the Lab at a section, by the name on its chip (LabPanel.Chips).</summary>
        public void OpenLabAt(string chip) { if (PlayerVersion.On) return; PlayLog.Note("lab", new System.Collections.Generic.Dictionary<string, object> { ["at"] = chip }); labPanel.Show(); labPanel.JumpTo(chip); }
        public void CloseLab() { labPanel.Hide(); DropStandIn(); }
        /// <summary>The Discoveries page, from the link on boss select (shown only while the setting is on).</summary>
        public void OpenDiscoveries() { if (Discoveries.On) discoveries.Show(); }
        public void CloseDiscoveries() { discoveries.Hide(); }
        /// <summary>The page of all heroes, over the journey page or Free play.</summary>
        public void OpenHeroes() { PlayLog.Note("heroes"); heroesPage.Show(); }
        public void CloseHeroes() { heroesPage.Hide(); }
        /// <summary>One hero of that page.</summary>
        public void OpenHero(int c, int i) { heroPage.Pick(c, i); heroPage.Show(); }
        public void CloseHero() { heroPage.Hide(); }
        /// <summary>The two pages, for tests.</summary>
        public HeroesScreen HeroesPage => heroesPage;
        public HeroScreen HeroPage => heroPage;
        /// <summary>The page and the ribbon, for tests.</summary>
        public DiscoveriesScreen DiscoveriesPage => discoveries;
        public DiscoveryRibbon Ribbon => ribbon;
        public BossSelectScreen BossSelect => bossSel;

        /// <summary>
        /// Close the Lab's stand-in fight. Its game is still there afterwards (not over), so without this the app would take it
        /// for a real fight: the pause button, Restart and Back to the fight would all appear for it.
        /// </summary>
        void DropStandIn() { if (Host != null && Host.StandIn) { Host.EndStandIn(); fightStarted = false; } }
        public void RefreshAll() { dirty = true; settings.Refresh(); labPanel.Refresh(); pause.Refresh(); }

        /// <summary>Pick the bosses (a BossSet value) and go on to the team.</summary>
        public void ChooseBoss(string value) { Store.SetString(HeroesSettings.Boss, value); OpenPlainTeamPick(); }

        public void Resume()
        {
            PlayLog.Note("resume"); LeaveChapterPick();
            HideAll(); HoldFight(false);
            // Change team and boss select play the menu loop. Going back to a real fight puts the fight's loop back (a stand-in keeps
            // the menu loop). Only then: a plain pause never changed the loop, so resuming must not swap the mega loop for the fight loop.
            if (MidFight && Heroes.Presentation.Audio.HeroesAudio.WantedMusic == Heroes.Presentation.Audio.MusicId.Menu)
            {
                var b = Host.Game.boss; bool megaOn = b != null && b.Kind == "mega" && !b.Broken;   // the mega warning is up (BossStage asks for its loop only once, as it starts)
                Heroes.Presentation.Audio.HeroesAudio.PlayMusic(megaOn ? Heroes.Presentation.Audio.MusicId.Mega : Heroes.Presentation.Audio.MusicId.Fight);
            }
        }
        public void BackToFight() { Resume(); }

        public void OpenBossInfo()
        {
            if (Host.Game == null || Host.Game.over || AnyMenuOpen || Host.Busy) return;
            infoWasPaused = Host.Paused; HoldFight(true);
            info.Present(Host.Game); info.Show();
        }
        /// <summary>The same screen before the fight, from a boss picture on the team screen: boss 0 to 3, with the switches and contracts that are on now.</summary>
        public void OpenBossPreview(int boss)
        {
            infoWasPaused = Host != null && Host.Paused;
            if (chapterPick >= 0)
            {
                var f = Progress.Fight(chapterPick); int at = Array.FindIndex(f.bosses, b => b.boss == boss); if (at < 0) return;
                var d = Data.Bosses[f.bosses[at].boss].Clone(); d.Pat = f.bosses[at].pattern;
                info.Present(d, Journey.Chapter(chapterPick).Options(f, TeamPick.Picks(PickTeam), chapterPickEasy, 1), f.bosses.Length == 1 ? 0 : at + 1, f.bosses.Length); info.Show(); return;
            }
            var o = Store.BuildOptions(1);
            info.Present(Data.Bosses[Mathf.Clamp(boss, 0, Data.Bosses.Length - 1)], o, Store.Bosses.Length == 1 ? 0 : System.Array.IndexOf(Store.Bosses, boss) + 1, Store.Bosses.Length); info.Show();
        }
        public void CloseBossInfo() { info.Hide(); HoldFight(infoWasPaused); }

        // ---------------------------------------------------------------- starting fights

        public void StartFightNow() { if (chapterPick >= 0) StartChapterFight(chapterPick, chapterPickEasy); else Launch(null); }
        /// <summary>Starts the fight of a day: the one the page shows, or today's.</summary>
        public void StartDaily(DayInfo day = null) { Launch(day ?? DailyFight.Today()); }

        // ---------------------------------------------------------------- today's fight (Screens/DailyScreen.cs)

        /// <summary>Whether today's fight is offered: from the first fight of the journey that lets the player pick a team, or with everything open.</summary>
        public bool DailyOpen => AllOpen || Progress.Open(Journey.Fights.FindIndex(f => f.freeTeam));
        /// <summary>The day whose fight is on, or just over. Null for any other fight.</summary>
        public DayInfo DailyOn => daily != null && Host != null && Host.Game != null && !Host.StandIn ? daily : null;
        /// <summary>The page of today's fight.</summary>
        public DailyScreen DailyPage => dailyPage;
        bool dailyFromFree;
        /// <summary>Today's fight was opened from Free play, not from the journey page.</summary>
        public bool DailyFromFree => dailyFromFree || !ChapterOn;
        /// <summary>Over the journey page or Free play; in place of the results or the pause menu.</summary>
        public void OpenDaily()
        {
            PlayLog.Note("dailyPage");
            if (chapterPage.Visible || bossSel.Visible) { dailyFromFree = bossSel.Visible; dailyPage.Show(); return; }
            LeaveChapterPick(); HoldFight(true); ShowOnly(dailyPage);
        }
        /// <summary>Back to where it was opened from: the page under it, the fight that is still on, or the page its fight was started from.</summary>
        public void CloseDaily() { dailyPage.Hide(); if (AnyMenuOpen) return; if (MidFight) BackToFight(); else if (dailyFromFree) OpenBossSelect(); else OpenHome(); }

        /// <summary>
        /// The way out of a running fight of the day, from the pause menu: to the page it was opened from. The try is over and nothing of
        /// it is written down; the same board waits for the next one.
        /// </summary>
        public void LeaveDaily()
        {
            if (DailyOn == null || !MidFight) return;
            fightStarted = false; daily = null; resultsPending = false; Discoveries.Stop(); PlayLog.End("left");
            if (dailyFromFree) OpenBossSelect(); else OpenHome();
        }

        DateTime dayShown;
        // Midnight, or a phone that comes back the next day: every page that speaks of today is drawn again. A fight that is on goes
        // on and counts for the day it was started on.
        void NewDay()
        {
            var now = DailyFight.Now.Date; if (now == dayShown) return; bool first = dayShown == default; dayShown = now; if (first) return;
            dirty = true; if (dailyPage.Visible) dailyPage.Rebuild(); if (chapterPage.Visible) chapterPage.Rebuild();
            if (results.Visible && DailyOn != null && dailyOutcome != null) results.Present(Host.Game, dailyOutcome, saveResults);
        }
        // A Fight Launcher fight plays the same launcher fight again, still saving nothing; any other fight is built anew from
        // the menus (or the day's recipe). After midnight the day's fight is another one, so its page comes first.
        public void RestartFight() { PlayLog.Note("restart"); PlayLog.NextEndReason = "restart"; if (InChapterFight) { Progress.PickSide(chapterAt, chapterSide); StartChapterFight(chapterAt, chapterEasy && MidFight); } else if (launcher != null) LaunchOptions(launcher, FightKind.Launcher, false); else if (daily != null && daily.Ds != DailyFight.Today().Ds) OpenDaily(); else Launch(daily); }
        public void FightAgain() { RestartFight(); }
        GameOptions launcher;
        /// <summary>False for a fight whose bests and feats are not saved (a Fight Launcher fight, or one a test button changed).</summary>
        public bool SavesResults => saveResults;

        /// <summary>
        /// Set by the Fight Launcher window (Heroes, Fight Launcher). The next HeroesApp that starts runs this fight instead of
        /// showing boss select, then clears it. The launcher also keeps a copy in the Editor session, because entering Play mode
        /// reloads scripts and a static does not survive that.
        /// </summary>
        public static GameOptions PendingOptions;

        /// <summary>The serialisable form of the options, for the Editor session copy (GameOptions itself is not Unity-serialisable).</summary>
        [Serializable]
        public sealed class PendingFight
        {
            public int seed, level = 1, rank, boss = -1;
            public string mode = "moves", lab = "";
            public int[] teamC, teamPick; public bool pairs;
            public string[] contracts = new string[0];

            public GameOptions ToOptions()
            {
                var t = new TeamPick[teamPick != null ? teamPick.Length : 0];
                for (int i = 0; i < t.Length; i++) t[i] = pairs ? TeamPick.Pair(teamC[i], teamPick[i]) : TeamPick.Of(teamPick[i]);
                return new GameOptions { Seed = seed, Team = t, Mode = mode, Lab = Lab.Parse(lab), Contracts = contracts ?? new string[0], Boss = boss >= 0 ? (int?)boss : null, Level = level, Rank = rank };
            }
        }

        public const string PendingKey = "Heroes.PendingFight";

        static GameOptions TakePending()
        {
            var o = PendingOptions; PendingOptions = null;
#if UNITY_EDITOR
            string json = UnityEditor.SessionState.GetString(PendingKey, "");
            if (json.Length > 0)
            {
                UnityEditor.SessionState.EraseString(PendingKey);
                if (o == null) { try { o = JsonUtility.FromJson<PendingFight>(json).ToOptions(); } catch (Exception e) { Debug.LogWarning("Fight Launcher options unreadable: " + e.Message); } }
            }
#endif
            return o;
        }

        /// <summary>Start a fight from ready-made options (the launcher). Settings, team and bests the player stored are left alone.</summary>
        void LaunchOptions(GameOptions o, FightKind kind, bool save = true)
        {
            LeaveChapterPick(); chapterMark = null; Host.HideTrait = false; Host.Place = kind == FightKind.Journey ? chapterFight.place : null;
            daily = null; resultsPending = false; saveResults = save; launcher = save ? null : o;
            if (!save) PlayLog.NextKind = "launcher"; else if (PlayLog.NextKind == null) PlayLog.NextKind = "launcher";
            Begin(o, kind); ListenTo(Host.Game, save);
        }

        /// <summary>
        /// Every fight starts here and nowhere else: the check of heroes and bosses, then the fight. False: this player has no
        /// boss to fight yet, and the first page is open instead.
        /// </summary>
        bool Begin(GameOptions o, FightKind kind)
        {
            if (!FightGate.Check(o, kind, kind == FightKind.Journey ? Progress.Owned.Has : (Func<int, int, bool>)OwnsFree, BossOpen)) { OpenHome(); return false; }
            HideAll();
            Host.EndStandIn();
            Host.StartFight(o);
            damage.Follow(Host.Game);
            HoldFight(false);
            fightStarted = true; return true;
        }

        /// <summary>Discoveries listens to real fights only: not the tutorial, not a launcher fight, not today's fight (it keeps its own best and nothing else), and a test button ends it (FightHostAdapter.Cheat).</summary>
        void ListenTo(Game g, bool real) { ribbon.Clear(); if (real) Discoveries.Begin(g); else Discoveries.Stop(); }

        void Launch(DayInfo day)
        {
            LeaveChapterPick(); chapterMark = null; Host.HideTrait = false; Host.Place = null;
            daily = day; dailyOutcome = null; resultsPending = false; saveResults = true; launcher = null;
            if (day != null) PlayLog.NextKind = "daily";
            var o = BuildOptions(day);
            if (day == null) SaveTeam();   // the day's team is given: the player's own stays as it is
            if (Begin(o, day != null ? FightKind.Daily : FightKind.Free)) ListenTo(Host.Game, day == null);
        }

        /// <summary>The options of a fight: the live settings with the Lab's ability choices, or the fixed recipe of a day (DailyRecipe), which nothing the player has set can change.</summary>
        public GameOptions BuildOptions(DayInfo day)
        {
            if (day != null) return DailyRecipe.Options(day, Tuning<DailyTuning>.I);
            var o = Store.BuildOptions(UnityEngine.Random.Range(1, 1000000000));
            o.Team = CurrentTeam(); o.Abilities = AbilityChoices.Picks(Store); o.Pieces = AbilityChoices.Pieces(Store); return o;   // the Lab's ability switch
        }

        // ---------------------------------------------------------------- the journey (setting "chapter", Data/JourneyData.cs)

        /// <summary>What the player has done in the chapter. A test may set its own before Init.</summary>
        public ChapterProgress Progress { get; set; }
        public JourneyData Journey => Progress.Journey;
        public bool ChapterOn => Store.GetBool(HeroesSettings.Chapter);
        public ChapterScreen ChapterPage => chapterPage;
        int chapterAt = -1, chapterSide = -1, chapterPick = -1; ChapterFight chapterFight; bool chapterEasy, chapterPickEasy; BossTweak[] chapterMark; ChapterOutcome outcome;

        /// <summary>The fight on now (or the last one, while its results show) is a chapter fight. Told by the fight itself: it carries the tweaks this app gave it.</summary>
        public bool InChapterFight => chapterMark != null && Host != null && Host.Game != null && ReferenceEquals(Host.Game.tweaks, chapterMark);
        /// <summary>The chapter fight on now, or null.</summary>
        public ChapterFight ChapterFightOn => InChapterFight ? chapterFight : null;
        /// <summary>The step of the journey the team screen is open for, or -1.</summary>
        public int ChapterPickAt => chapterPick;
        /// <summary>The chapter fight the team screen is open for, or null: then it is the normal team screen.</summary>
        public ChapterFight ChapterPickFor => chapterPick >= 0 ? Progress.Fight(chapterPick) : null;
        /// <summary>The team screen is open for the Easier version of its chapter fight.</summary>
        public bool ChapterPickEasier => chapterPick >= 0 && chapterPickEasy && Progress.OfferEasier(chapterPick);
        /// <summary>Whether a rules switch is on for the fight the team screen is open for.</summary>
        public bool SwitchOn(string key) => chapterPick >= 0 ? Progress.Fight(chapterPick).Has(key) : Store.GetBool(key);

        /// <summary>The path of fights. pick: the fight its card shows, below 0 the next one to win.</summary>
        public void OpenChapter(int pick = -1) { LeaveChapterPick(); PlayLog.Note("chapter"); HoldFight(true); chapterPage.Pick(pick < 0 && InChapterFight && MidFight ? chapterAt : pick); ShowOnly(chapterPage); }
        /// <summary>
        /// What the last win brought, before anything else: the choice of heroes that waits, then a page for each hero who joined,
        /// then <paramref name="then"/>. Asked at the start and on every way out of the results, so a game closed in between
        /// asks again.
        /// </summary>
        /// <param name="toTeam">Whether that is a team page, for the words on the last button. Null: as it was said before.</param>
        public void AfterNews(Action then, bool? toTeam = null)
        {
            if (toTeam.HasValue) OnToTeam = toTeam.Value;
            var o = Progress.Owned; var met = Progress.Unmet;
            if (o.PendingFight >= 0) { HoldFight(true); PlayLog.Note("choice"); choicePage.Present(o.Pending, then); choicePage.Hide(); ShowOnly(choicePage); }
            else if (met.Count > 0) { HoldFight(true); PlayLog.Note("join"); joinPage.Present(met[0], then); joinPage.Hide(); ShowOnly(joinPage); }
            else then?.Invoke();
        }
        /// <summary>After the pages of new heroes comes the team page of a fight.</summary>
        public bool OnToTeam { get; private set; }
        /// <summary>The hero takes the place of their colour in the journey's team.</summary>
        public void AddToJourneyTeam(string slug) { if (!Ownership.Find(slug, out int c, out int i)) return; var t = Progress.Team; if (t[c] == i) return;
            Seated = Data.Heroes[c][i].Name.Split(' ')[0] + " takes " + Data.Heroes[c][t[c]].Name.Split(' ')[0] + "'s place."; seatedColour = SeatedColour = c; t[c] = i; Progress.Team = t; }
        int seatedColour = -1;
        /// <summary>The two pages of a new hero, for tests.</summary>
        public JoinScreen JoinPage => joinPage;
        public ChoiceScreen ChoicePage => choicePage;

        // No journey fight starts while a choice waits: the player is asked, and the fight goes on from there.
        bool MayStart(int i, Action again)
        {
            if (Progress.CanStart(i)) return true;
            if (Progress.Owned.PendingFight < 0 && Progress.Open(i)) OpenChapter(i);   // a fork: the player says whom they face first
            else if (Progress.Open(i)) AfterNews(again, Journey.Step(i).freeTeam);
            else OpenChapter();   // Restart or Try again of a fight from before a reset: it is closed now
            return false;
        }

        /// <summary>A picture on the path was tapped.</summary>
        public void PickChapterFight(int i) { chapterPage.Pick(i); }

        /// <summary>Starts an open chapter fight, over the team screen first where the player picks the team.</summary>
        public void PlayChapter(int i, bool easier = false)
        {
            if (!MayStart(i, () => PlayChapter(i, easier))) return;
            if (Journey.Step(i).freeTeam) OpenChapterTeam(i, easier); else StartChapterFight(i, easier);
        }

        /// <summary>"Sola takes Dawn's place.", for the team page of the next fight. Null: nobody new was seated since the last fight.</summary>
        public string Seated { get; private set; }
        /// <summary>The colour that line is about.</summary>
        public int SeatedColour { get; private set; }

        void OpenChapterTeam(int i, bool easier)
        {
            if (seatedColour >= 0) { InspectHero(seatedColour, Progress.Team[seatedColour]); seatedColour = -1; }   // the newcomer's card is the one in view
            PlayLog.Note("chapterTeam"); if (chapterPick < 0) freePlayTeam = PickTeam; chapterPick = i; chapterPickEasy = easier; PickTeam = Progress.Team; HoldFight(true); ShowOnly(teamPick);
        }

        // The chapter keeps its own team, so picking one there leaves the player's normal team alone.
        // It is put back here, since a saved Free picks team says nothing about the one-hero-per-colour one.
        int[] freePlayTeam;
        void LeaveChapterPick() { if (chapterPick < 0) return; chapterPick = -1; PickTeam = freePlayTeam; LoadTeam(); }

        /// <summary>Starts a chapter fight now with the team saved for it.</summary>
        public void StartChapterFight(int i, bool easier)
        {
            if (!MayStart(i, () => StartChapterFight(i, easier))) return;   // before anything of the new fight is written down
            LeaveChapterPick();
            Seated = null; seatedColour = -1;
            var data = Journey.Chapter(i); var f = Progress.Fight(i); string line = "teach." + f.id;
            var o = data.Options(f, TeamPick.Picks(Progress.Team), easier && Progress.OfferEasier(i), ChapterData.SeedOf(f, Progress.Of(i).Tries == 0));
            chapterAt = i; chapterSide = Progress.Side(i); chapterFight = f; chapterEasy = easier && Progress.OfferEasier(i); outcome = null; TutorialGate.Done = true;
            forgotten = false; coach.BeginLesson(Progress.HasShown(line) ? null : f.teach, f.point, () => { if (!forgotten) Progress.MarkShown(line); });
            PlayLog.NextKind = "chapter";
            LaunchOptions(o, FightKind.Journey);
            chapterMark = o.Tweaks; Host.HideTrait = f.hideTrait;
        }

        /// <summary>The results' Easier button: the same fight at once, with less boss health.</summary>
        public void RetryEasier() { if (!InChapterFight) return; Progress.PickSide(chapterAt, chapterSide); StartChapterFight(chapterAt, true); }

        /// <summary>The other boss of the fork the last fight was at, or -1.</summary>
        public int OtherBoss => InChapterFight && chapterSide >= 0 ? Journey.Step(chapterAt).sides[1 - chapterSide].boss.boss : -1;
        /// <summary>The results after a loss at a fork: the team page for the other boss.</summary>
        public void FaceOther() { if (OtherBoss < 0) return; Progress.PickSide(chapterAt, 1 - chapterSide); PlayChapter(chapterAt); }
        /// <summary>One way of a fork was tapped on the path or on its card.</summary>
        public void PickChapterSide(int i, int side) { Progress.PickSide(i, side); chapterPage.Pick(i); }

        /// <summary>The results' main button after a win: the next fight, or the path when there is none.</summary>
        public void NextChapterFight() { if (Journey.IsSpecial(chapterAt)) OpenChapter(); else if (chapterAt + 1 < Journey.Fights.Count && Progress.Open(chapterAt + 1)) { if (Journey.Fights[chapterAt + 1].IsFork) OpenChapter(chapterAt + 1); else PlayChapter(chapterAt + 1); } else OpenChapter(chapterAt); }

        bool forgotten;   // the journey was reset while its fight was on: that fight may be played out, but it writes nothing into the new one
        /// <summary>Forget the journey's stars, lines, won heroes and team (Settings).</summary>
        public void ResetChapter() { Progress.Reset(); forgotten = true; Seated = null; seatedColour = -1; if (chapterPage.Visible) OpenChapter(); }

        // A new player starts with the chapter's first fight when the chapter is on, else with the tutorial.
        void FirstLaunch() { if (ChapterOn) StartChapterFight(0, false); else StartTutorial(); }

        // ---------------------------------------------------------------- the tutorial

        /// <summary>
        /// The guided first fight: the default team against the first boss, one fight, moves mode, a fixed seed (TutorialTuning),
        /// no contracts, level 1, rank 0, Free picks off. The player's own switches (elements, break meter and the rest) stay as
        /// they are, so the tutorial shows the game they will play. Nothing the player saved is changed.
        /// </summary>
        public void StartTutorial()
        {
            var k = Tuning<TutorialTuning>.I;
            var o = Store.BuildOptions(k.seed);
            var lab = (o.Lab ?? new Lab()).Clone(); lab.freepick = false; lab.friend = false; lab.vault = false; o.Rows = 5;   // the seed is made for this board, with all five heroes in the row
            var picks = new int[5]; for (int i = 0; i < 5; i++) picks[i] = k.team != null && i < k.team.Length ? Mathf.Clamp(k.team[i], 0, Data.Heroes[i].Length - 1) : 1;
            o.Lab = lab; o.Team = TeamPick.Picks(picks); o.Boss = Mathf.Clamp(k.boss, 0, Data.Bosses.Length - 1); o.Bosses = null;
            o.Mode = "moves"; o.Contracts = new string[0]; o.Level = 1; o.Rank = 0;
            coach.Begin();
            PlayLog.NextKind = "tutorial";
            LaunchOptions(o, FightKind.Tutorial);
            Discoveries.Stop();
        }

        /// <summary>Lab: play the tutorial again now.</summary>
        public void ReplayTutorial() { CloseLab(); StartTutorial(); }

        /// <summary>Lab: forget the tutorial and the hints, so the next launch is a first launch again.</summary>
        public void ResetFirstRun() { TutorialGate.ResetFirstRun(); }

        // ---------------------------------------------------------------- testing (Lab, Testing and the pause menu)

        /// <summary>
        /// A test button: changes the running fight through the host, then closes the menus so the change plays out (a held fight
        /// shows nothing, and the results only come up with no menu open). That fight saves no best and no feat from then on,
        /// so "Win now" cannot leave a record. False without a running fight.
        /// </summary>
        public bool RunCheat(FightCheat what)
        {
            if (PlayerVersion.On || !MidFight || !Host.Cheat(what)) return false;
            saveResults = false;
            Resume();
            return true;
        }

        /// <summary>Testing: forget the tutorial and the hints, then start the tutorial fight.</summary>
        public void RestartTutorial() { TutorialGate.ResetFirstRun(); ReplayTutorial(); }

        /// <summary>
        /// Testing: back to a fresh install. Settings, team, bests, feats, the tutorial and the hints are all erased, then the app
        /// does what a first launch does: the tutorial where it may run, else the first page.
        /// </summary>
        public void ResetEverything()
        {
            if (PlayerVersion.On) return;
            LeaveChapterPick();
            Store.ResetAll(); TutorialGate.ResetFirstRun(); forgotten = true;
            PickTeam = new[] { 1, 1, 1, 1, 1 }; FreeTeam = new[] { new[] { 0, 1 }, new[] { 1, 1 }, new[] { 2, 1 }, new[] { 3, 1 }, new[] { 4, 1 } };
            LoadTeam();
            CloseLab(); settings.Hide();
            if (JourneyStart.Runs) JourneyStart.Run(Store);
            if (TutorialGate.ShouldRunFirstTime) FirstLaunch(); else OpenHome();
        }

        // The host stays quiet for the Lab's stand-in fight, so only real fights are counted.
        void OnFightEvent(GameEvent e) { damage.Follow(Host.Game); damage.See(e); Discoveries.See(e); }

        void OnFightOver(Game g)
        {
            resultsPending = true; resultsAt = Time.unscaledTime;
            WriteDown();
        }

        Game written;   // the fight that was written down last
        // A fight is saved as soon as the rules end it, once, so a game closed during the killing cast or the boss's
        // fall keeps the win. Read from the fight and not from its "over" event, which a fusion's scene can hold back. The results
        // come later and tell what was new from the outcome kept here.
        void WriteDown()
        {
            if (!fightStarted || Host.StandIn) return; var g = Host.Game; if (g == null || !g.over || ReferenceEquals(written, g)) return;
            written = g; if (daily != null) { dailyOutcome = DailyStore.Record(daily, g, saveResults); return; }
            if (!InChapterFight) { results.Keep(g, saveResults); return; }
            outcome = Progress.Record(chapterAt, g.won, g.stars, g.made, chapterEasy, saveResults && !forgotten, chapterSide);
        }

        /// <summary>
        /// Whether the results open now, <paramref name="since"/> seconds after the fight ended: after a short wait, or after a
        /// win once the team has cheered for a while (<paramref name="cheer"/>, IFightHost.CheerTime) or the player taps.
        /// </summary>
        public static bool ResultsDue(float since, float cheer, bool tapped, UiTheme t)
        {
            if (cheer < 0) return since >= t.resultsDelay;
            // a player still tapping the board does not cut off the kill: a tap counts once the team has cheered a moment
            return (tapped && cheer >= t.resultsTap) || cheer >= t.resultsCheer.x || since >= t.resultsCheer.y;
        }

        static bool Tapped() { var p = UnityEngine.InputSystem.Pointer.current; return p != null && p.press.wasPressedThisFrame; }
    }
}
