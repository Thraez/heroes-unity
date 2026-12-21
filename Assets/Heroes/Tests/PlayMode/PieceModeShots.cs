using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Screenshots of the hero-piece mode (Lab switch heropieces), category PieceMode, into _run/fx/pm_*.png: the board at
    /// rest with the five faces in their start row, a spread board with the passive auras, one power going off (Vessa's
    /// Anvil), a team-up with its joint hit, a piece waiting over its column and its drop back in. Default team Vessa,
    /// Mirel, Thorne, Sola, Wren, one per colour column. The boards are laid out by hand the way HeroPieceTests does it,
    /// so the events are sure. Look at the PNGs; the asserts only check that the medallion objects exist.
    /// </summary>
    [Category("PieceMode")]
    public class PieceModeShots
    {
        [TearDown]
        public void Cleanup()
        {
            Time.captureFramerate = 0;
            CutsceneDirector.FastOverride = null;
        }

        static IEnumerator Quiet(Game g)
        {
            for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
        }

        static IEnumerator Begin()
        {
            yield return FxCapture.Load(7, 0, "heropieces,hpstart");
            var g = FxCapture.Game.Game;
            Assert.IsNotNull(g.hpc, "the heropieces switch did not reach the rules");
            for (int s = 0; s < 5; s++) Assert.AreEqual(s, g.team[s].C, "the default team should be one hero per colour, in colour order");
            yield return Quiet(g);
        }

        // Lay the board out by hand: gems by row (colour digits), hero pieces as (slot, cell); heroes not placed are queued.
        // The boss is pushed far off so no attack lands during the shots.
        static void Set(Game g, string[] rows, params (int slot, int cell)[] at)
        {
            g.hpq.Clear(); System.Array.Clear(g.hpIn, 0, 5); g.boss.Timer = 999; g.boss.Hp = g.boss.Max = 1e7; g.boss.BrkMax = 1e9;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; g.hpc[j] = -1; }
            foreach (var (slot, cell) in at) { Assert.AreEqual(g.team[slot].C, g.gems[cell], "test board: cell " + cell + " has the wrong colour"); g.hpc[cell] = slot; }
            foreach (var h in g.team) if (!h.Bench && Rules.HeroCell(g, h.Slot) < 0) g.hpq.Add(h.Slot);
            Assert.AreEqual(0, Rules.FindGroups(g).Count, "test board: it starts with a match");
        }

        // The five faces on the top row, as the fight starts. Swapping cells 10 and 11 lines up colour 0 in cells 0, 5, 10:
        // Vessa is cleared (Anvil), the match touches Mirel (Spring), and Wren's Thread joins the whole row (a joint hit).
        static readonly string[] TopRow = { "01234", "02341", "10412", "23123", "34034" };
        static readonly (int, int)[] TopAt = { (0, 0), (1, 1), (2, 2), (3, 3), (4, 4) };

        // No match, and none from swapping cells 3 and 8 (the board HeroPieceTests uses).
        static readonly string[] Still = { "01234", "23401", "40123", "12040", "00312" };

        // The default team with one hero swapped for another, so only that hero's power is new on the board.
        static IEnumerator BeginWith(int colour, int pick)
        {
            yield return Begin();
            var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, i == colour ? pick : 1);
            var hg = FxCapture.Game;
            hg.StartWith(new GameOptions { Seed = 7, Boss = 0, Team = t, Mode = "moves", Lab = Lab.Parse("heropieces,hpstart,freepick") });
            yield return Quiet(hg.Game); yield return FxCapture.Frames(5);
            Assert.AreEqual(Data.Heroes[colour][pick].Name, hg.Game.team[colour].Name);
        }

        // One power on its own: lay the board, take the staged swap, wait for the power and shoot it. The same boards are
        // played in HeroPieceTests, so the event is sure.
        static IEnumerator One(string key, int colour, int pick, string[] rows, (int, int)[] at, int a, int b, int frames, System.Action<Game> more = null, string name = null)
        {
            name ??= key;
            yield return BeginWith(colour, pick);
            var hg = FxCapture.Game; var g = hg.Game;
            g.team[colour].Power = Data.PieceOption(g.team[colour].Name, key);   // null when the piece is the hero's own
            Set(g, rows, at); more?.Invoke(g);
            yield return FxCapture.Frames(20);
            FxCapture.Shot("pm_" + name + "_before");
            FacesOnBoard(hg, g, key);
            if (Data.PiecePowerOf(g.team[colour].Name).Passive && key != "stonefall") Assert.Greater(hg.PieceAurasShown, 0, key + " should mark its cells");
            bool seen = false; System.Action<GameEvent> on = e => { if (Op(e, "power") && e.Str("key") == key) seen = true; };
            hg.Seen += on;
            Assert.IsTrue(Rules.SwapGems(g, a, b), "the staged swap was refused");
            for (int i = 0; i < 240 && !seen; i++) yield return null;
            hg.Seen -= on; Assert.IsTrue(seen, key + " never went off");
            yield return FxCapture.Frames(frames);
            FxCapture.Shot("pm_" + name);
            // a second look later, where a mote or a falling stone has landed
            yield return FxCapture.Frames(14);
            FxCapture.Shot("pm_" + name + "_late");
        }

        static IEnumerator Until(HeroesGame hg, System.Func<GameEvent, bool> want, int frames = 240)
        {
            bool seen = false;
            System.Action<GameEvent> on = e => { if (want(e)) seen = true; };
            hg.Seen += on;
            for (int i = 0; i < frames && !seen; i++) yield return null;
            hg.Seen -= on;
            Assert.IsTrue(seen, "the expected hero-piece event never came");
        }

        static bool Op(GameEvent e, string op) => e.T == "hpiece" && e.Str("op") == op;
        static Vector3 Mid(RectTransform r) => r.TransformPoint(r.rect.center);

        static void FacesOnBoard(HeroesGame hg, Game g, string what)
        {
            for (int s = 0; s < 5; s++)
                if (Rules.HeroCell(g, s) >= 0) Assert.IsNotNull(hg.PieceFace(s), what + ": no medallion for slot " + s + " on cell " + Rules.HeroCell(g, s));
        }

        [UnityTest]
        public IEnumerator Rest()
        {
            yield return Begin();
            var hg = FxCapture.Game; var g = hg.Game;
            yield return FxCapture.Frames(60);
            FxCapture.Shot("pm_rest");
            int on = 0; for (int s = 0; s < 5; s++) if (hg.PieceFace(s) != null) on++;
            Assert.AreEqual(5, on, "five medallions at the start");
            FacesOnBoard(hg, g, "rest");
            // the first link sits between the gems of cells 0 and 1, and the medallion on its gem
            var link = hg.PieceLink(0); Assert.IsNotNull(link);
            Vector3 c0 = Mid(hg.CellRect(0)), c1 = Mid(hg.CellRect(1)), lm = Mid(link);
            Assert.AreEqual((c0.x + c1.x) * 0.5f, lm.x, 3f, "link 0 is not between cells 0 and 1");
            Assert.AreEqual(c0.y, lm.y, 3f, "link 0 is not on the top row");
            var face = (RectTransform)hg.PieceFace(0).transform;
            Assert.AreEqual(c0.x, Mid(face).x, 3f, "Vessa's medallion is not on her gem");

            // spread out: Vessa and Mirel side by side, Thorne under Mirel (Bark marks the cells above him), Sola alone, Wren low
            Set(g, new[] { "24130", "30412", "10143", "43201", "04324" }, (0, 11), (1, 12), (2, 17), (3, 3), (4, 21));
            yield return FxCapture.Frames(40);
            FxCapture.Shot("pm_rest_spread");
            FacesOnBoard(hg, g, "spread");
            Assert.Greater(hg.PieceAurasShown, 0, "Spring and Bark should mark cells");
            Assert.Greater(hg.PieceLinksShown, 0, "Vessa, Mirel and Thorne touch");
        }

        [UnityTest]
        public IEnumerator PowerGoesOff()
        {
            yield return Begin();
            var hg = FxCapture.Game; var g = hg.Game;
            // Vessa alone at the top of column 0; the others low on the right, away from the match, so no team-up joins in
            Set(g, TopRow, (0, 0), (1, 13), (2, 18), (3, 23), (4, 24));
            yield return FxCapture.Frames(10);
            bool team = false;
            System.Action<GameEvent> on = e => { if (Op(e, "team")) team = true; };
            hg.Seen += on;
            Assert.IsTrue(Rules.SwapGems(g, 10, 11), "the staged swap was refused");
            yield return Until(hg, e => Op(e, "power") && e.Str("key") == "anvil");
            hg.Seen -= on;
            Assert.IsFalse(team, "this shot is Anvil on its own");
            // the ghost medallion, the ring and the cast note a few frames in
            yield return FxCapture.Frames(6);
            FxCapture.Shot("pm_power");
            FacesOnBoard(hg, g, "power");
            Assert.IsNotNull(hg.PieceWaiting(0), "Vessa was cleared, so her waiting face should show");
        }

        // Mirel on her own next to the match, in a hurt team: the match heals everyone.
        [UnityTest]
        public IEnumerator Spring()
        {
            yield return Begin();
            var hg = FxCapture.Game; var g = hg.Game;
            Set(g, TopRow, (0, 22), (1, 1), (2, 18), (3, 23), (4, 24)); g.team[1].Power = Data.PieceOption("Mirel Tidecall", "spring");
            foreach (var h in g.team) h.Hp = h.Max * 0.5;
            yield return FxCapture.Frames(10);
            Assert.IsTrue(Rules.SwapGems(g, 10, 11), "the staged swap was refused");
            yield return Until(hg, e => Op(e, "power") && e.Str("key") == "spring");
            yield return FxCapture.Frames(6);
            FxCapture.Shot("pm_spring");
            Assert.Greater(g.team[4].Hp, g.team[4].Max * 0.5, "Spring should have healed the team");
        }

        // Thorne low in column 0, under Vessa, and a strike on her.
        [UnityTest]
        public IEnumerator Bark()
        {
            yield return Begin();
            var hg = FxCapture.Game; var g = hg.Game;
            Set(g, Still, (0, 0), (1, 1), (2, 5), (3, 3), (4, 4));
            yield return FxCapture.Frames(10);
            g.boss.Kind = "strike"; g.boss.Target = 0; g.boss.Timer = 1; g.hist.Clear(); g.mv = new double[5]; g.pendTick = 1;
            yield return Until(hg, e => Op(e, "bark"));
            g.boss.Timer = 999;
            yield return FxCapture.Frames(6);
            FxCapture.Shot("pm_bark");
        }

        // Sola steps down one cell without a match: no move spent, and the ring that says the step is ready goes out.
        [UnityTest]
        public IEnumerator LightFeet()
        {
            yield return Begin();
            var hg = FxCapture.Game; var g = hg.Game;
            Set(g, Still, (0, 0), (1, 1), (2, 2), (3, 3), (4, 4));
            yield return FxCapture.Frames(10);
            Assert.IsTrue(Rules.FreeStepReady(g));
            FxCapture.Shot("pm_step_ready");
            int made = g.made;
            Assert.IsTrue(Rules.SwapGems(g, 3, 8), "Sola's step was refused");
            yield return Until(hg, e => Op(e, "step") && e.Bool("free"));
            yield return FxCapture.Frames(6);
            FxCapture.Shot("pm_step");
            Assert.AreEqual(made, g.made, "the step should cost no move");
            Assert.AreEqual(8, Rules.HeroCell(g, 3)); FacesOnBoard(hg, g, "step");
        }

        // The boss info panel in a fight lists what each piece does; the section is at the bottom, so scroll there.
        [UnityTest]
        public IEnumerator InfoPanel()
        {
            SettingsStore.ClearSavedPlayerSettings();
            yield return FxCapture.Load();
            var app = Object.FindFirstObjectByType<HeroesApp>(); Assert.IsNotNull(app, "HeroesApp missing from Main scene");
            app.Init(); yield return FxCapture.Frames(3);
            app.OpenBossSelect(); app.ChooseBoss("0"); app.Store.SetBool("heropieces", true);
            Random.InitState(11);
            app.StartFightNow(); yield return FxCapture.Frames(90);
            app.OpenBossInfo(); yield return FxCapture.Frames(3);
            string anvil = Data.PiecePowerOf("Vessa Coalheart").Text; bool found = false;
            foreach (var t in Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsSortMode.None)) if (t.text != null && t.text.Contains(anvil)) found = true;
            foreach (var s in Object.FindObjectsByType<UnityEngine.UI.ScrollRect>(FindObjectsSortMode.None)) s.verticalNormalizedPosition = 0;
            yield return FxCapture.Frames(3);
            FxCapture.Shot("pm_info");
            SettingsStore.ClearSavedPlayerSettings();
            Assert.IsTrue(found, "the panel should say what Vessa's piece does");
        }

        // ---- the seven powers of 16 Dec, one shot set each ----

        // Brann in the middle, Ember above him and on his right, ice on his left; Wren steps without a match to end a move.
        [UnityTest] public IEnumerator Hearth() => One("hearth", 0, 2, new[] { "01234", "20401", "40023", "12340", "00312" }, new[] { (0, 11), (1, 1), (2, 2), (3, 3), (4, 4) }, 4, 9, 8, g => g.ice[10] = 3);

        // Pell low in column 2: the gem on her right wears the Tide glow. Swapping 18 and 19 lines up Tide through it.
        [UnityTest]
        public IEnumerator TidePool()
        {
            yield return BeginWith(1, 0);
            var hg = FxCapture.Game; var g = hg.Game;
            Set(g, new[] { "02340", "23412", "40123", "34031", "02404" }, (1, 12));
            yield return FxCapture.Frames(30);
            Assert.AreEqual(13, Rules.GlowCell(g, 1));
            FxCapture.Shot("pm_tidepool_glow");
            Assert.IsTrue(Rules.SwapGems(g, 18, 19));
            yield return FxCapture.Frames(14);
            FxCapture.Shot("pm_tidepool_match");
        }

        // Oska is cleared in a column, so a Tide gem lands on each side of her.
        [UnityTest] public IEnumerator Hook() => One("hook", 1, 2, new[] { "02341", "41203", "31420", "20134", "12301" }, new[] { (1, 11) }, 16, 17, 8);

        // Lio in Mirel's column: the gems beside him turn Tide.
        [UnityTest] public IEnumerator Graft() => One("graft", 2, 2, new[] { "01342", "42103", "32410", "10234", "21302" }, new[] { (2, 11) }, 16, 17, 10);

        // A blast in Garro's column goes off three wide.
        [UnityTest] public IEnumerator Temper() => One("temper", 3, 2, Still, new[] { (3, 6) }, 17, 22, 8, g => g.sg[21] = 1);

        // Orrin drops three rows as the line under him is cleared.
        [UnityTest] public IEnumerator Stonefall() => One("stonefall", 3, 3, new[] { "03241", "41203", "31420", "20134", "12301" }, new[] { (3, 1) }, 16, 17, 18);

        // Ione's X, five cells long one way and four cut gems more.
        [UnityTest] public IEnumerator Scythe() => One("scythe", 4, 2, new[] { "02314", "14203", "34120", "20431", "42304" }, new[] { (4, 11) }, 16, 17, 10);

        // Wren is cleared and her moth lights the blast two cells to the right.
        [UnityTest] public IEnumerator Moth() => One("moth", 4, 1, new[] { "02314", "14203", "34120", "20431", "42304" }, new[] { (4, 11) }, 16, 17, 9, g => g.sg[13] = 1);

        // With no blast on the board her moth flutters up and fades.
        [UnityTest] public IEnumerator MothMiss() => One("moth", 4, 1, new[] { "02314", "14203", "34120", "20431", "42304" }, new[] { (4, 11) }, 16, 17, 9, null, "moth_miss");

        // Quill's own match lands on the boss a second time.
        [UnityTest] public IEnumerator Ditto() => One("ditto", 4, 3, new[] { "02314", "14203", "34120", "20431", "42304" }, new[] { (4, 11) }, 16, 17, 24);

        // The hero list and the boss info panel with heroes whose power has no painted mark yet: the face stands in for it.
        [UnityTest]
        public IEnumerator InfoWithFaces()
        {
            SettingsStore.ClearSavedPlayerSettings();
            yield return FxCapture.Load();
            var app = Object.FindFirstObjectByType<HeroesApp>(); Assert.IsNotNull(app, "HeroesApp missing from Main scene");
            app.Init(); yield return FxCapture.Frames(3);
            app.Store.SetBool("heropieces", true); app.OpenBossSelect(); app.ChooseBoss("0"); app.PickTeam = new[] { 2, 2, 2, 2, 2 }; app.OpenTeamPick();
            yield return FxCapture.Frames(5);
            FxCapture.Shot("pm_pick_faces");
            Random.InitState(11);
            app.StartFightNow(); yield return FxCapture.Frames(90);
            app.OpenBossInfo(); yield return FxCapture.Frames(3);
            var left = new HashSet<string>(); foreach (var h in new[] { "Brann Ashward", "Oska Deepfang", "Lio Briarshot", "Garro Sunhammer", "Ione Duskward" }) left.Add(Data.PiecePowerOf(h).Text);
            foreach (var t in Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsSortMode.None)) if (t.text != null) left.RemoveWhere(x => t.text.Contains(x));
            foreach (var s in Object.FindObjectsByType<UnityEngine.UI.ScrollRect>(FindObjectsSortMode.None)) s.verticalNormalizedPosition = 0;
            yield return FxCapture.Frames(3);
            FxCapture.Shot("pm_info_faces");
            SettingsStore.ClearSavedPlayerSettings();
            Assert.AreEqual(0, left.Count, "the panel should say what each of the five pieces does: " + string.Join(" | ", left));
        }

        [UnityTest]
        public IEnumerator TeamUp()
        {
            // Thread, off the roster since Moth, joins the whole row: one Vessa match is enough for a joint hit
            var was = Data.PiecePowers["Wren Gloamweaver"]; Data.PiecePowers["Wren Gloamweaver"] = Data.ThreadPower;
            try {
            yield return Begin();
            var hg = FxCapture.Game; var g = hg.Game;
            Set(g, TopRow, TopAt);
            yield return FxCapture.Frames(10);
            Assert.Greater(hg.PieceLinksShown, 0, "links between the pieces in the top row");
            FxCapture.Shot("pm_team_before");
            bool joint = false;
            System.Action<GameEvent> on = e => { if (Op(e, "team") && e.Bool("joint")) joint = true; };
            hg.Seen += on;
            Assert.IsTrue(Rules.SwapGems(g, 10, 11), "the staged swap was refused");
            yield return Until(hg, e => Op(e, "team"));
            hg.Seen -= on;
            Assert.IsTrue(joint, "Thread should join the whole row into one joint hit");
            // the motes meet in the middle (0.25 s) and the joint ring goes out
            yield return FxCapture.Frames(18);
            FxCapture.Shot("pm_teamup");
            FacesOnBoard(hg, g, "team-up");
            } finally { Data.PiecePowers["Wren Gloamweaver"] = was; }
        }

        [UnityTest]
        public IEnumerator Waiting()
        {
            yield return Begin();
            var hg = FxCapture.Game; var g = hg.Game;
            // Vessa is off the board and queued; cell 0 keeps a plain gem of her colour
            Set(g, TopRow, (1, 1), (2, 2), (3, 3), (4, 4));
            Assert.IsTrue(g.hpq.Contains(0));
            yield return FxCapture.Frames(30);
            FxCapture.Shot("pm_waiting");
            Assert.IsNotNull(hg.PieceWaiting(0), "no waiting medallion for Vessa");
            Assert.IsNull(hg.PieceFace(0), "Vessa is not on the board");
            // over her column, above the top cell's middle (the board top edge is half a cell higher)
            Vector3 wm = Mid((RectTransform)hg.PieceWaiting(0).transform), top = Mid(hg.CellRect(0));
            Assert.AreEqual(top.x, wm.x, 3f, "the waiting face is not over column 0");
            Assert.Greater(wm.y, top.y, "the waiting face should sit above the top row");
            FacesOnBoard(hg, g, "waiting");
            // a match: once the board settles she takes over a gem of her colour. The refill is random, so stage it again if none is left.
            bool back = false;
            System.Action<GameEvent> on = e => { if (Op(e, "back") && e.Int("slot") == 0) back = true; };
            hg.Seen += on;
            for (int attempt = 0; attempt < 6 && !back; attempt++)
            {
                if (attempt > 0) { Set(g, TopRow, (1, 1), (2, 2), (3, 3), (4, 4)); yield return FxCapture.Frames(5); }
                Assert.IsTrue(Rules.SwapGems(g, 10, 11), "the staged swap was refused");
                yield return FxCapture.Frames(5);
                for (int i = 0; i < 600 && !back && !Rules.CanSwap(g); i++) yield return null;
            }
            hg.Seen -= on;
            Assert.IsTrue(back, "Vessa never came back");
            yield return FxCapture.Frames(12);
            FxCapture.Shot("pm_back");
            Assert.IsNotNull(hg.PieceFace(0), "Vessa's medallion after she came back");
            yield return FxCapture.Frames(20);
            Assert.IsNull(hg.PieceWaiting(0), "the waiting face should be gone once she is back");
        }

        [UnityTest]
        public IEnumerator FallsIn()
        {
            yield return Begin();
            var hg = FxCapture.Game; var g = hg.Game;
            Set(g, TopRow, (1, 1), (2, 2), (3, 3), (4, 4)); g.hpIn[0] = 2;   // no gem to take over last time: the second new gem is hers
            yield return FxCapture.Frames(5);
            int at = -1; System.Action<GameEvent> on = e => { if (Op(e, "back") && e.Int("slot") == 0) { at = e.Int("j"); Assert.IsTrue(e.Bool("fall")); } };
            hg.Seen += on; Assert.IsTrue(Rules.SwapGems(g, 10, 11), "the staged swap was refused");
            for (int i = 0; i < 600 && at < 0; i++) yield return null;
            for (int i = 0; i < 4; i++) { FxCapture.Shot("pm_fall_" + i); yield return FxCapture.Frames(5); }
            hg.Seen -= on; Assert.GreaterOrEqual(at, 0, "Vessa never fell in");
        }
    }
}
