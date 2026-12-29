using System.Collections;
using System.Collections.Generic;
using System.Text;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Whole bot fights (category Soak; filter with ^Soak$, since plain Soak also matches AudioSoak).
    /// A bot plays whole fights through the app the way a player does: boss select, team pick, fight, pause, boss info,
    /// results. Each fight is its own test case, so a failure names the boss and the team.
    ///
    /// A fight fails the test on any exception or error log (Unity's runner does that on its own), on a fight that has not
    /// ended after its move cap or its frame and real-time caps, on a bot that finds no legal move, and on a results
    /// screen that does not open. Win fights also assert that every living hero on the team fired its ability.
    ///
    /// What the bot does to the rules state, and why (the rules are never edited, only their public state is nudged):
    ///  - Win fights: once a hero has not fired by move 2 its bar is filled and queued (the same three writes AddCharge
    ///    makes), one hero at a time, so every ability fires in a short fight. Until then the boss is healed to full
    ///    whenever it falls under 60%, so four abilities cannot end it early. After all five have fired the boss hp is cut
    ///    to 40 so the fight ends within a move or two. The natural fight skips both nudges until move 30.
    ///  - Loss fights: from move 2 every hero is held at 1 hp with no shield, so the boss's own attacks end the fight.
    /// Everything else (swaps, cutscenes, boss beats, menus, results) is the real thing. Time runs at a fixed 60 fps like
    /// the other PlayMode tests; fights use Fast effects except the full effects case.
    /// </summary>
    [Category("Soak")]
    public class Soak
    {
        const int MaxFrames = 40000;          // about 11 minutes of game time
        const float MaxSeconds = 240f;        // real time for one fight

        sealed class Spec
        {
            public string Name;
            public int Boss = -1;             // 0..3 for a single fight
            public bool Daily;                // today's fight: its own boss and team
            public int[][] Free;              // (colour, pick) pairs, with Free picks on
            public int[] Picks;               // one pick per colour, Free picks off
            public bool Win = true, Full, Shrink = true, PauseInfo, OpenPanels, FastSetting;
            public string[] LabOn = new string[0];
            public int TopupFrom = 2, MaxMoves = 90, Seed = 11;
        }

        // The 20 heroes the menus offer over four teams, four of each colour: 0 Ember, 1 Tide, 2 Grove, 3 Sun, 4 Dusk. Each stands in one team.
        static readonly int[][] TeamA = { new[] { 0, 0 }, new[] { 0, 1 }, new[] { 0, 2 }, new[] { 1, 0 }, new[] { 1, 1 } };
        static readonly int[][] TeamB = { new[] { 1, 2 }, new[] { 2, 0 }, new[] { 2, 1 }, new[] { 2, 2 }, new[] { 3, 0 } };
        static readonly int[][] TeamC = { new[] { 3, 1 }, new[] { 3, 2 }, new[] { 3, 3 }, new[] { 4, 0 }, new[] { 4, 1 } };
        static readonly int[][] TeamD = { new[] { 4, 2 }, new[] { 4, 3 }, new[] { 0, 3 }, new[] { 1, 3 }, new[] { 2, 3 } };

        static readonly Spec ColossusA = new Spec { Name = "Colossus_TeamA_Win_Fast", Boss = 0, Free = TeamA, PauseInfo = true };
        static readonly Spec RimeB = new Spec { Name = "Rime_TeamB_Win_Fast", Boss = 1, Free = TeamB };
        static readonly Spec VeilCFull = new Spec { Name = "Veil_TeamC_Win_FullEffects", Boss = 2, Free = TeamC, Full = true };
        static readonly Spec CinderD = new Spec { Name = "Cinder_TeamD_Win_Fast", Boss = 3, Free = TeamD };
        static readonly Spec ColossusLoss = new Spec { Name = "Colossus_Loss_Fast", Boss = 0, Picks = new[] { 0, 0, 0, 0, 0 }, Win = false };
        static readonly Spec DailyRun = new Spec { Name = "Daily_Win_Fast", Daily = true, MaxMoves = 140 };
        static readonly Spec LabToggles = new Spec
        {
            Name = "Rime_LabToggles_Win", Boss = 1, Picks = new[] { 1, 0, 1, 2, 2 }, OpenPanels = true, FastSetting = true,
            LabOn = new[] { "boosts", "wants", "bonds", "icewall" },
        };
        static readonly Spec NaturalCinder = new Spec { Name = "Cinder_Natural_NoNudges_Fast", Boss = 3, Picks = new[] { 1, 1, 1, 1, 1 }, Shrink = false, TopupFrom = 30, MaxMoves = 160, Seed = 23 };

        // Pell, Mirel, Oska, Moss and Vessa with the four kit trials of 28 Dec on, in an uncut fight
        static readonly Spec KitTrialsOn = new Spec
        {
            Name = "Colossus_KitTrials_Win", Boss = 0, Free = new[] { new[] { 0, 1 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 1, 2 }, new[] { 2, 0 } }, Shrink = false, MaxMoves = 160, Seed = 5,
            LabOn = new[] { "twocolour", "tideheal", "rallyless" },
        };

        // The three heroes painted last, by the normal rules, uncut
        static readonly Spec TamsinUncut = new Spec
        {
            Name = "Rime_Tamsin_Uncut_Win", Boss = 1, Free = new[] { new[] { 0, 3 }, new[] { 1, 0 }, new[] { 2, 1 }, new[] { 3, 0 }, new[] { 4, 1 } }, Shrink = false, MaxMoves = 160, Seed = 7,
        };

        static readonly Spec HaldaUncut = new Spec
        {
            Name = "Colossus_Halda_Uncut_Win", Boss = 0, Free = new[] { new[] { 1, 3 }, new[] { 0, 1 }, new[] { 2, 0 }, new[] { 3, 1 }, new[] { 4, 1 } }, Shrink = false, MaxMoves = 160, Seed = 13,
        };
        static readonly Spec LinneaUncut = new Spec
        {
            Name = "Veil_Linnea_Uncut_Win", Boss = 2, Free = new[] { new[] { 2, 3 }, new[] { 0, 1 }, new[] { 1, 1 }, new[] { 3, 0 }, new[] { 4, 1 } }, Shrink = false, MaxMoves = 160, Seed = 17,
        };

        // Rows 4 to 6 of the roster: Tamsin and Linnea uncut, with their switches on
        static readonly Spec TamsinTrials = new Spec
        {
            Name = "Rime_Tamsin_KitTrials_Win", Boss = 1, Free = new[] { new[] { 0, 3 }, new[] { 1, 1 }, new[] { 2, 0 }, new[] { 3, 1 }, new[] { 4, 1 } }, Shrink = false, MaxMoves = 160, Seed = 7,
            LabOn = new[] { "bombonce", "countswap", "bloomown" },
        };
        static readonly Spec LinneaTrials = new Spec
        {
            Name = "Cinder_Linnea_KitTrials_Win", Boss = 3, Free = new[] { new[] { 0, 1 }, new[] { 1, 1 }, new[] { 2, 3 }, new[] { 3, 1 }, new[] { 4, 1 } }, Shrink = false, MaxMoves = 160, Seed = 9,
            LabOn = new[] { "bombonce", "countswap", "bloomown" },
        };

        [TearDown]
        public void Cleanup()
        {
            Time.captureFramerate = 0;
            CutsceneDirector.FastOverride = null;
            SettingsStore.ClearSavedPlayerSettings();
        }

        [Test, Category("Quick")]
        public void TeamsCoverEveryHeroTheMenusOffer()
        {
            var seen = new HashSet<string>(); var kinds = new HashSet<string>();
            foreach (var spec in new[] { ColossusA, RimeB, VeilCFull, CinderD })
                foreach (var p in spec.Free) { var h = Data.Heroes[p[0]][p[1]]; seen.Add(h.Name); kinds.Add(h.Sp.Kind); }
            int total = 0; for (int c = 0; c < Data.Heroes.Length; c++) total += Data.Offered(c);   // a hidden hero joins a team here when its figure is in
            Assert.AreEqual(20, total, "the menus do not offer 20 heroes any more: update the soak teams");
            Assert.AreEqual(total, seen.Count, "the soak teams miss some heroes");
            Assert.AreEqual(total, kinds.Count, "every hero should have its own ability kind");
        }

        [UnityTest, Timeout(400000), Category("Quick")] public IEnumerator Fight_Colossus_TeamA_Win_Fast_PauseAndInfo() { yield return Fight(ColossusA); }
        [UnityTest, Timeout(400000), Category("Quick")] public IEnumerator Fight_Rime_TeamB_Win_Fast() { yield return Fight(RimeB); }
        [UnityTest, Timeout(400000), Category("Quick")] public IEnumerator Fight_Veil_TeamC_Win_FullEffects() { yield return Fight(VeilCFull); }
        [UnityTest, Timeout(400000), Category("Quick")] public IEnumerator Fight_Cinder_TeamD_Win_Fast() { yield return Fight(CinderD); }
        [UnityTest, Timeout(400000), Category("Quick")] public IEnumerator Fight_Colossus_Loss_Fast() { yield return Fight(ColossusLoss); }
        [UnityTest, Timeout(400000)] public IEnumerator Fight_Daily_Win_Fast() { yield return Fight(DailyRun); }
        [UnityTest, Timeout(400000)] public IEnumerator Fight_Rime_LabTogglesAndBoosts_Win() { yield return Fight(LabToggles); }
        [UnityTest, Timeout(400000)] public IEnumerator Fight_Cinder_Natural_NoNudges_Fast() { yield return Fight(NaturalCinder); }

        /// <summary>Tamsin by the normal rules: she casts, her count ends in a blast and her piece leaves a fuse. Her switches have a fight of their own below.</summary>
        [UnityTest, Timeout(400000), Category("Quick")]
        public IEnumerator Fight_Rime_Tamsin_Uncut_Win()
        {
            int casts = 0, ends = 0, fuses = 0;
            yield return Watched(TamsinUncut, (g, e) =>
            {
                if (e.T == "special" && e.Str("kind") == "countdown") casts++;
                if (e.T == "ramp" && e.Str("kind") == "countdown" && e.Str("op") == "end") ends++;
                if (e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "shortfuse") fuses++;
            });
            Debug.Log("[Soak] Tamsin, normal rules: casts " + casts + ", counts ended " + ends + ", fuses laid " + fuses);
            Assert.Greater(casts, 0, "she never cast"); Assert.Greater(ends, 0, "no count ended"); Assert.Greater(fuses, 0, "her piece never went");
        }

        /// <summary>Halda by the normal rules: her drop lands and her eel bites.</summary>
        [UnityTest, Timeout(400000), Category("Quick")]
        public IEnumerator Fight_Colossus_Halda_Uncut_Win()
        {
            int casts = 0, bites = 0;
            yield return Watched(HaldaUncut, (g, e) => { if (e.T == "special" && e.Str("kind") == "fathom") casts++; if (e.T == "hpiece" && e.Str("key") == "fang") bites++; });
            Debug.Log("[Soak] Halda, normal rules: casts " + casts + ", eel events " + bites); Assert.Greater(casts, 0, "she never cast"); Assert.Greater(bites, 0, "her eel never bit");
        }

        /// <summary>Linnea by the normal rules: she casts, matches bloom and her piece leaves a seed.</summary>
        [UnityTest, Timeout(400000), Category("Quick")]
        public IEnumerator Fight_Veil_Linnea_Uncut_Win()
        {
            int casts = 0, blooms = 0, seeds = 0;
            yield return Watched(LinneaUncut, (g, e) => { if (e.T == "special" && e.Str("kind") == "blossom") casts++; if (e.T == "bloomed") blooms++; if (e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "seedpod") seeds++; });
            Debug.Log("[Soak] Linnea, normal rules: casts " + casts + ", blooms " + blooms + ", seeds " + seeds); Assert.Greater(casts, 0, "she never cast"); Assert.Greater(blooms, 0, "no match bloomed"); Assert.Greater(seeds, 0, "her piece never went");
        }

        [UnityTest, Timeout(400000), Category("Quick")]
        public IEnumerator Fight_Colossus_KitTrialsOn_Win()
        {
            int laid = 0, bites = 0, left = 0, water = 0, waves = 0, rallies = 0; HeroesGame hg = null;
            System.Action<GameEvent> see = e =>
            {
                if (e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "ambush") laid++;
                if (e.T == "hpiece" && e.Str("op") == "ambush") { if (e.Str("what") == "bite") bites++; else left++; }
                if (e.T == "special" && e.Str("kind") == "hightide") waves++; if (e.T == "special" && e.Str("kind") == "rally") rallies++;
            };
            var fight = Fight(KitTrialsOn); int frames = 0;
            try
            {
                while (fight.MoveNext())
                {
                    if (hg == null && FxCapture.Game != null && FxCapture.Game.Game != null && FxCapture.Game.Game.lab.twocolour && FxCapture.Game.Game.lab.tideheal) { hg = FxCapture.Game; hg.Seen += see; }
                    if (hg != null && frames++ % 10 == 0 && Rules.GlowCell(hg.Game, System.Array.Find(hg.Game.team, h => h.Name == "Pell Shoreling").Slot) >= 0) water++;
                    yield return fight.Current;
                }
            }
            finally { if (hg != null) hg.Seen -= see; }
            Debug.Log("[Soak] kit trials: " + hg.Game.made + " moves, ambushes " + laid + ", second bites " + bites + ", left " + left + ", waves " + waves + ", rallies " + rallies + ", water seen " + water);
            Assert.GreaterOrEqual(hg.Game.made, 5, "several moves"); Assert.Greater(laid, 0, "Oska never bit"); Assert.Greater(water, 0, "Pell's water never showed"); Assert.Greater(waves, 0); Assert.Greater(rallies, 0);
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Fight_Rime_TamsinWithHerSwitches_Win()
        {
            int bombs = 0, ends = 0;
            yield return Watched(TamsinTrials, (g, e) =>
            {
                if (e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "shortfuse") bombs++;
                if (e.T == "ramp" && e.Str("kind") == "countdown" && e.Str("op") == "end") { ends++; Assert.IsTrue(e.Int("n") >= 9 && e.Int("n") <= 20, "Countdown landed " + e.Int("n")); }
            });
            Debug.Log("[Soak] Tamsin: bombs " + bombs + ", counts landed " + ends); Assert.Greater(bombs, 0, "no bomb was left"); Assert.Greater(ends, 0, "Countdown never landed");
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Fight_Cinder_LinneaWithHerSwitch_Win()
        {
            int blooms = 0, casts = 0, since = 0;
            yield return Watched(LinneaTrials, (g, e) =>
            {
                if (e.T == "swap" || e.T == "cine") since = 0; if (e.T == "fall") since++;
                if (e.T == "bloomed") { blooms++; Assert.AreEqual(0, since, "a falling gem spent a bloom"); } if (e.T == "special" && e.Str("kind") == "blossom") casts++;
            });
            Debug.Log("[Soak] Linnea: casts " + casts + ", blooms " + blooms); Assert.Greater(casts, 0, "Full Bloom never fired"); Assert.Greater(blooms, 0, "no match bloomed");
        }

        /// <summary>One whole fight with its events told to <paramref name="see"/> as the game shows them.</summary>
        static IEnumerator Watched(Spec s, System.Action<Game, GameEvent> see)
        {
            HeroesGame hg = null; System.Action<GameEvent> on = e => see(hg.Game, e); var fight = Fight(s);
            try
            {
                while (fight.MoveNext())
                {
                    if (hg == null && FxCapture.Game != null && FxCapture.Game.Game != null && Ours(s, FxCapture.Game.Game)) { hg = FxCapture.Game; hg.Seen += on; }
                    yield return fight.Current;
                }
            }
            finally { if (hg != null) hg.Seen -= on; }
            Assert.IsNotNull(hg); Assert.GreaterOrEqual(hg.Game.made, 5, "several moves");
        }

        // the fight on screen is this one and not the last test's: its first switch is on, or without switches its first hero stands in it
        static bool Ours(Spec s, Game g) => s.LabOn.Length > 0 ? (bool)typeof(Lab).GetField(s.LabOn[0]).GetValue(g.lab) : System.Array.Exists(g.team, h => h.Name == Data.Heroes[s.Free[0][0]][s.Free[0][1]].Name);

        // ---------------------------------------------------------------- one whole fight

        static IEnumerator Fight(Spec s)
        {
            SettingsStore.ClearSavedPlayerSettings();
            yield return FxCapture.Load();
            HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app, s.Name + ": HeroesApp missing from the Main scene");
            app.Init();
            yield return FxCapture.Frames(3);
            var hg = FxCapture.Game;
            CutsceneDirector.FastOverride = !s.Full;

            // menus: boss select, optionally Settings and Lab with switches toggled, then the team screen
            app.OpenBossSelect(); yield return FxCapture.Frames(3);
            if (s.OpenPanels) { app.OpenSettings(); yield return FxCapture.Frames(2); app.OpenLab(); yield return FxCapture.Frames(2); }
            foreach (var key in s.LabOn) app.Store.SetBool(key, true);
            if (s.Free != null) app.Store.SetBool("freepick", true);
            if (s.FastSetting) { app.Store.SetBool(HeroesSettings.FastFx, true); CutsceneDirector.FastOverride = null; }
            yield return FxCapture.Frames(3);
            if (s.OpenPanels) { app.CloseLab(); app.CloseSettings(); yield return FxCapture.Frames(2); }
            if (!s.Daily) { app.ChooseBoss(s.Boss.ToString()); yield return FxCapture.Frames(3); }
            if (s.Free != null) { app.FreeTeam = CloneTeam(s.Free); app.FreeCur = 0; app.FreePend = -1; }
            else if (s.Picks != null) app.PickTeam = (int[])s.Picks.Clone();
            yield return FxCapture.Frames(3);

            var before = app.Host.Game;
            UnityEngine.Random.InitState(s.Seed);
            if (s.Daily) app.StartDaily(); else app.StartFightNow();
            yield return FxCapture.Frames(3);
            var g = app.Host.Game;
            Assert.IsNotNull(g, s.Name + ": no fight after start");
            Assert.AreNotSame(before, g, s.Name + ": the fight did not restart");
            Assert.IsTrue(app.MidFight, s.Name + ": the app does not see a running fight");
            Assert.IsFalse(app.AnyMenuOpen, s.Name + ": a menu is still open over the fight");
            CheckSetup(app, s, g);

            // the bot
            var rnd = new System.Random(s.Seed);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int frames = 0, stuck = 0, offerWait = 0, stageSeen = -1, stageMade0 = 0;
            bool pauseDone = !s.PauseInfo, shrunk = false;
            while (!g.over)
            {
                yield return null;
                frames++;
                if (frames > MaxFrames) Assert.Fail(s.Name + ": fight did not end in " + MaxFrames + " frames. " + Dump(g, app));
                if (clock.Elapsed.TotalSeconds > MaxSeconds) Assert.Fail(s.Name + ": fight did not end in " + MaxSeconds + " real seconds. " + Dump(g, app));
                if (g.over) break;
                if (app.AnyMenuOpen) continue;
                if (g.offer != null)
                {
                    if (++offerWait > 40) { offerWait = 0; Rules.PickBoost(g, 0); }
                    continue;
                }
                if (hg.Busy || BossStage.InFlight != null || !Rules.BoardFree(g)) continue;

                if (g.made > s.MaxMoves) Assert.Fail(s.Name + ": fight did not end after " + s.MaxMoves + " moves. " + Dump(g, app));
                if (!s.Win && g.made >= 2) KeepFragile(g);
                if (g.stage != stageSeen) { stageSeen = g.stage; stageMade0 = g.made; shrunk = false; }

                if (!pauseDone && g.made >= 3) { pauseDone = true; yield return PauseAndInfo(s, app, g); continue; }
                // since rules round 1 (15 Dec) four abilities can down a solo boss before the fifth hero fires, so the boss
                // is healed back to full while a hero has still not fired
                if (s.Win && s.Shrink && !AllFired(g) && g.boss.Hp < g.boss.Max * 0.6) g.boss.Hp = g.boss.Max;
                // the natural fight tests a long fight's flow, not the balance: this bot swaps at random, so it keeps the boss
                // damage from before bosses got harder on 17 Dec
                if (s.Win && !s.Shrink) g.dmgMul = 2;
                if (s.Win && g.made >= s.TopupFrom && TopUp(g)) continue;
                if (s.Win && s.Shrink && !shrunk && g.made - stageMade0 >= 6 && AllFired(g)) { g.boss.Hp = System.Math.Min(g.boss.Hp, 40); shrunk = true; }

                if (g.stash != null && Rules.CanSwap(g)) { PlaceStash(g, rnd); continue; }
                if (!Rules.CanSwap(g)) continue;
                if (Move(hg, g, rnd)) stuck = 0;
                else if (++stuck > 90) Assert.Fail(s.Name + ": the bot found no legal swap for " + stuck + " frames. " + Dump(g, app));
            }

            // the results screen must open by itself after the fight
            var results = app.Frame.Find("Results");
            Assert.IsNotNull(results, s.Name + ": no Results screen in the menu frame");
            var wait = System.Diagnostics.Stopwatch.StartNew();
            int rf = 0;
            while (!results.gameObject.activeSelf && (rf < 3000 || wait.Elapsed.TotalSeconds < 15)) { rf++; yield return null; }
            Assert.IsTrue(results.gameObject.activeSelf, s.Name + ": the results screen did not show after the fight. " + Dump(g, app));
            Assert.IsTrue(app.AnyMenuOpen, s.Name + ": results shown but the app reports no menu open");
            yield return FxCapture.Frames(5);

            // outcome
            Assert.AreEqual(s.Win, g.won, s.Name + ": expected a " + (s.Win ? "win" : "loss") + ". " + Dump(g, app));
            if (!s.Win) foreach (var h in g.team) Assert.LessOrEqual(h.Hp, 0, s.Name + ": a loss with " + h.Name + " standing");
            if (s.Win)
            {
                foreach (var h in g.team)
                    Assert.IsTrue(h.Fires > 0 || h.Hp <= 0, s.Name + ": " + h.Name + " (" + h.Sp.Kind + ") never fired its ability. " + Dump(g, app));
                Assert.GreaterOrEqual(g.specials, 5 - CountDown(g), s.Name + ": too few abilities fired");
            }
            Debug.Log("[Soak] " + s.Name + " ok: " + (g.won ? "won" : "lost") + " in " + g.made + " moves, " + frames + " frames, " + clock.Elapsed.TotalSeconds.ToString("0.0") + " s, abilities " + g.specials);
        }

        static int CountDown(Game g) { int n = 0; foreach (var h in g.team) if (h.Hp <= 0 && h.Fires == 0) n++; return n; }

        static int[][] CloneTeam(int[][] t) { var c = new int[t.Length][]; for (int i = 0; i < t.Length; i++) c[i] = (int[])t[i].Clone(); return c; }

        /// <summary>The fight the app started is the one the spec asked for.</summary>
        static void CheckSetup(HeroesApp app, Spec s, Game g)
        {
            if (s.Daily) { Assert.IsTrue(g.single, s.Name + ": today's fight is one boss"); Assert.AreEqual(Data.Bosses[app.DailyOn.Boss].Name, g.boss.D.Name, s.Name + ": wrong boss"); return; }
            Assert.IsTrue(g.single, s.Name + ": expected a single boss fight");
            Assert.AreEqual(Data.Bosses[s.Boss].Name, g.boss.D.Name, s.Name + ": wrong boss");
            if (s.Free != null)
            {
                var want = new List<string>(); foreach (var p in s.Free) want.Add(Data.Heroes[p[0]][p[1]].Name);
                var got = new List<string>(); foreach (var h in g.team) got.Add(h.Name);
                want.Sort(); got.Sort();
                Assert.AreEqual(string.Join(", ", want), string.Join(", ", got), s.Name + ": the team the fight started with is not the team that was picked");
            }
            foreach (var key in s.LabOn) Assert.IsTrue((bool)typeof(Lab).GetField(key).GetValue(g.lab), s.Name + ": Lab switch " + key + " did not reach the fight");
            if (s.FastSetting) Assert.IsTrue(CutsceneDirector.FastMode, s.Name + ": the Fast effects setting did not take");
            if (s.Full) Assert.IsFalse(CutsceneDirector.FastMode, s.Name + ": expected full effects");
        }

        // ---------------------------------------------------------------- menus while the fight runs

        /// <summary>Pause mid fight (the rules must stand still), resume, open the boss info and close it.</summary>
        static IEnumerator PauseAndInfo(Spec s, HeroesApp app, Game g)
        {
            app.OpenPause(); yield return FxCapture.Frames(3);
            Assert.IsTrue(app.AnyMenuOpen, s.Name + ": the pause menu did not open");
            Assert.IsTrue(app.Host.Paused, s.Name + ": the fight is not held while paused");
            double t0 = g.t, hp0 = g.boss.Hp; int made0 = g.made;
            yield return FxCapture.Frames(30);
            Assert.AreEqual(t0, g.t, 1e-9, s.Name + ": the clock moved while paused");
            Assert.AreEqual(hp0, g.boss.Hp, 1e-9, s.Name + ": the boss lost hp while paused");
            Assert.AreEqual(made0, g.made, s.Name + ": moves counted while paused");
            app.Resume();
            int n = 0; while (g.t <= t0 && n++ < 120) yield return null;
            Assert.Greater(g.t, t0, s.Name + ": the clock did not run again after Resume");
            Assert.IsFalse(app.AnyMenuOpen, s.Name + ": a menu is still open after Resume");
            Assert.IsFalse(app.Host.Paused, s.Name + ": still held after Resume");

            // boss info: opens only when nothing is busy, so wait for a quiet board first
            n = 0; while ((app.Host.Busy || !Rules.BoardFree(g) || BossStage.InFlight != null) && n++ < 1200) yield return null;
            Assert.IsFalse(g.over, s.Name + ": the fight ended before the boss info could open");
            app.OpenBossInfo(); yield return FxCapture.Frames(3);
            Assert.IsTrue(app.AnyMenuOpen, s.Name + ": the boss info did not open");
            Assert.IsTrue(app.Host.Paused, s.Name + ": the fight is not held while the boss info is open");
            double t1 = g.t; yield return FxCapture.Frames(20);
            Assert.AreEqual(t1, g.t, 1e-9, s.Name + ": the clock moved while the boss info was open");
            app.CloseBossInfo(); yield return FxCapture.Frames(3);
            Assert.IsFalse(app.AnyMenuOpen, s.Name + ": the boss info did not close");
            Assert.IsFalse(app.Host.Paused, s.Name + ": the fight stayed held after the boss info closed");
        }

        // ---------------------------------------------------------------- the bot

        /// <summary>Best scoring legal swap (group sizes squared, fusion bonus, a little noise). True when one was made.</summary>
        internal static bool Move(HeroesGame hg, Game g, System.Random rnd)
        {
            const int C = 5;
            var cand = new List<KeyValuePair<double, int>>();
            var G = g.gems;
            for (int j = 0; j < G.Length; j++)
                for (int q = 0; q < 2; q++)
                {
                    int b = q == 0 ? j + 1 : j + C;
                    if (b >= G.Length || (q == 0 && b % C == 0) || Rules.FixedCell(g, j) || Rules.FixedCell(g, b)) continue;
                    bool fuse = g.lab.fusion && g.sg[j] != 0 && g.sg[b] != 0;
                    int t = G[j]; G[j] = G[b]; G[b] = t;
                    Piece pj = null, pb = null;
                    if (g.piece != null) { pj = g.piece[j]; pb = g.piece[b]; g.piece[j] = pb; g.piece[b] = pj; }
                    // the faces move with their gems, as in Rules.CountPlays: a board's only play can be one that Pell's Tide Pool makes
                    int[] hp = null; if (g.hpc != null) { hp = (int[])g.hpc.Clone(); hp[j] = g.hpc[b]; hp[b] = g.hpc[j]; }
                    var groups = Rules.FindGroups(g, G, g.piece, hp);
                    t = G[j]; G[j] = G[b]; G[b] = t;
                    if (g.piece != null) { g.piece[j] = pj; g.piece[b] = pb; }
                    if (groups.Count == 0 && !fuse) continue;
                    double sc = fuse ? 30 : 0;
                    foreach (var x in groups) sc += x.Cells.Count * x.Cells.Count + (x.Shape != "line" ? 12 : 0);
                    cand.Add(new KeyValuePair<double, int>(sc + rnd.NextDouble() * 6, j * 100 + b));
                }
            cand.Sort((x, y) => y.Key.CompareTo(x.Key));
            foreach (var c in cand) if (hg.TrySwap(c.Value / 100, c.Value % 100)) return true;
            return false;
        }

        /// <summary>Quill Marrow's stash: drop the held gem on the first plain cell the rules accept.</summary>
        static void PlaceStash(Game g, System.Random rnd)
        {
            int start = rnd.Next(g.gems.Length);
            for (int k = 0; k < g.gems.Length; k++) if (Rules.PlaceStash(g, (start + k) % g.gems.Length)) return;
        }

        /// <summary>Fills the bar of one living hero that has not fired and queues it, the three writes AddCharge makes. True when it did.</summary>
        static bool TopUp(Game g)
        {
            foreach (var h in g.team)
                if (!h.Bench && h.Hp > 0 && h.Fires == 0 && !h.Queued)
                {
                    h.Charge = 0; h.Queued = true; g.queue.Add(h.Slot);
                    return true;
                }
            return false;
        }

        static bool AllFired(Game g)
        {
            foreach (var h in g.team) if (!h.Bench && h.Hp > 0 && h.Fires == 0) return false;
            return true;
        }

        static void KeepFragile(Game g)
        {
            foreach (var h in g.team) { if (h.Hp > 1) h.Hp = 1; h.Shield = 0; h.ShSrc.Clear(); }
        }

        static string Dump(Game g, HeroesApp app)
        {
            var sb = new StringBuilder("state: made=" + g.made + " stage=" + g.stage + " bossHp=" + g.boss.Hp + "/" + g.boss.Max + " t=" + g.t.ToString("0.0"));
            sb.Append(" cine=" + (g.cine != null) + " res=" + (g.res != null) + " queue=" + g.queue.Count + " offer=" + (g.offer != null) + " pendTick=" + g.pendTick);
            sb.Append(" hostPaused=" + app.Host.Paused + " menuOpen=" + app.AnyMenuOpen + " bossBeat=" + BossStage.InFlight + " over=" + g.over + " won=" + g.won + " heroes=");
            foreach (var h in g.team) sb.Append(h.Name + "(" + (int)h.Hp + ",fires " + h.Fires + ") ");
            return sb.ToString();
        }
    }
}
