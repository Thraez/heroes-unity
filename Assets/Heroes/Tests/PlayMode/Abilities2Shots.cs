using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Abilities2 capture shots and checks for the five first-batch kinds (docs/abilities-new.md): three frames each,
    /// a2_&lt;kind&gt;_1 (the wind-up, story t 0.76), a2_&lt;kind&gt;_2 (just after the hit) and a2_&lt;kind&gt;_3 (the result:
    /// the clear for shatter and wash, which wait for the rules' blast event, a moment later for the others), in
    /// _run/fx/. Each test also asserts what the rule did to the board or the heroes, read from the rules events the HUD
    /// sees (HeroesGame.Seen, since the game clears g.ev every frame). Fast cutscenes. Each kind is pinned on its hero's
    /// own copy of the ability, so the tests pass before and after the data switch. Run with -testCategory Abilities2.
    /// Banish, Bash and Sunspot (15 Dec) follow the same three frames: a2_banish_1..3, a2_bash_1..3, a2_sunspot_1..3.
    /// Players get the full-length cutscene by default, so Mirel's, Garro's and Brann's kinds, which had fast shots only,
    /// each have one frame of it as well: a2_swell_full, a2_temper_full, a2_rekindle_full (Fast effects off).
    /// </summary>
    [Category("Abilities2")]
    public class Abilities2Shots
    {
        readonly List<GameEvent> seen = new List<GameEvent>();
        void See(GameEvent e) => seen.Add(e);

        [TearDown]
        public void Done()
        {
            CutsceneDirector.FastOverride = null;
            if (FxCapture.Game != null) FxCapture.Game.Seen -= See;
        }

        IEnumerator Start(string kind, int slot, int[] team, double pow = double.NaN, bool fast = true)
        {
            yield return Abil2Kit.Setup(kind, slot, team, fast, pow: pow);
            seen.Clear(); FxCapture.Game.Seen += See;
        }

        GameEvent Special() => seen.FirstOrDefault(e => e.T == "special");

        IEnumerator UntilSeen(System.Func<GameEvent, bool> ok, string what)
        {
            for (int n = 0; n < 900; n++) { if (seen.Any(ok)) yield break; yield return null; }
            Assert.Fail("never saw " + what);
        }

        // the wind-up, the hit, then the result once `result` is seen (or straight after when null)
        IEnumerator Shoot(string kind, int slot, System.Func<GameEvent, bool> result = null, int after = 12)
        {
            yield return FxShowcase.Fire(slot);
            yield return Abil2Kit.UntilT(0.76f);
            FxCapture.Shot("a2_" + kind + "_1");
            yield return Abil2Kit.UntilImpact();
            yield return Abil2Kit.Shots((4, "a2_" + kind + "_2"));
            if (result != null) yield return UntilSeen(result, "the " + kind + " result");
            yield return FxCapture.Frames(after);
            FxCapture.Shot("a2_" + kind + "_3");
        }

        [UnityTest]
        public IEnumerator Feed()
        {
            // Vessa (Ember, the highest attack) stands beside Lio, so Lio feeds Ember
            yield return Start("feed", 2, new[] { 1, 1, 2, 1, 1 }, 0);
            yield return Shoot("feed", 2, null, 28);
            var sp = Special();
            Assert.IsNotNull(sp, "no special event");
            Assert.AreEqual(0, sp.Int("to"), "Lio feeds the strongest ally's colour (Vessa, Ember)");
            Assert.AreEqual(0, sp.Int("ally"));
            Assert.Greater(sp.Ints("cells").Count, 0, "no gems turned");
            Assert.AreNotEqual(0, sp.Int("from"));
        }

        [UnityTest]
        public IEnumerator Shatter()
        {
            yield return Start("shatter", 4, new[] { 1, 1, 2, 1, 1 });
            yield return Shoot("shatter", 4, e => e.T == "blast" && e.Int("kind") == 5, 9);
            var sp = Special(); var bl = seen.First(e => e.T == "blast" && e.Int("kind") == 5);
            Assert.AreEqual(sp.Int("from"), bl.Int("k"), "the colour fixed at the cast is the one that breaks");
            Assert.AreEqual(sp.Ints("cells").Count, bl.Ints("cells").Count, "every gem of that colour breaks");
            Assert.IsTrue(bl.Ints("ks").All(k => k == bl.Int("k")));
        }

        [UnityTest]
        public IEnumerator Wash()
        {
            yield return Start("wash", 1, new[] { 1, 1, 2, 1, 1 }, 2);
            yield return Shoot("wash", 1, e => e.T == "blast" && e.Int("kind") == 6, 9);
            var bl = seen.First(e => e.T == "blast" && e.Int("kind") == 6);
            Assert.AreEqual(string.Join(",", Enumerable.Range(15, 10)), string.Join(",", bl.Ints("cells")), "the bottom two rows wash away");
            Assert.IsTrue(seen.Any(e => e.T == "fall"), "the rows above drop");
        }

        [UnityTest]
        public IEnumerator Temper()
        {
            yield return Start("temper", 3, new[] { 1, 1, 2, 2, 1 }, 3);
            var g = FxCapture.Game.Game; int sun = g.gems.Count(k => k == 3 );
            yield return FxShowcase.Fire(3);
            yield return Abil2Kit.UntilT(0.76f);
            FxCapture.Shot("a2_temper_1");
            yield return Abil2Kit.UntilImpact();
            var cells = Special().Ints("cells");
            Assert.AreEqual(System.Math.Min(3, sun), cells.Count, "up to three Sun gems are forged");
            foreach (int j in cells) { Assert.AreEqual(3, g.gems[j], "a forged gem stays Sun"); Assert.AreEqual(1, g.sg[j], "a forged gem is a blast"); }
            Assert.AreEqual(0, g.rush, "temper gives no Rush");
            yield return Abil2Kit.Shots((4, "a2_temper_2"), (24, "a2_temper_3"));
        }

        [UnityTest]
        public IEnumerator Rekindle()
        {
            yield return Start("rekindle", 0, new[] { 2, 1, 2, 1, 1 });
            var g = FxCapture.Game.Game; var sp = g.team[0].Sp; sp.Pow = 0.7; sp.Rest = 0.4; sp.Heal = 0.5;
            g.team[2].Hp = 0; g.team[3].Hp = System.Math.Round(g.team[3].Max * 0.5);
            yield return FxCapture.Frames(10);
            yield return Shoot("rekindle", 0, null, 16);
            Assert.Greater(g.team[2].Hp, 0, "the fallen hero is back up");
            Assert.AreEqual(0, g.team[3].Shield, 1e-9, "a hero at half health has no spare healing");
            Assert.Greater(g.team[4].Shield, 0, "a full hero banks a shield");
            var banked = Special().Ints("banked");
            Assert.IsTrue(banked.Contains(4) && !banked.Contains(3) && !banked.Contains(2));
        }

        // ---- the ramp round (15 Dec): surge, stoke, swell, bloom ----
        // For the ramp kinds the three frames are a2_<kind>_1 (just after the cast's hit), a2_<kind>_2 (the running count
        // on the boss plate's status row once the cutscene has gone, count above zero) and a2_<kind>_3 (the payoff: the
        // surge wave landing, the stoke flame jump, the swell heal pulse). Bloom keeps the wind-up, hit and result frames.

        /// <summary>The pinned ability's ramp numbers, set here so the test does not lean on the hero's data asset.</summary>
        static SpDef PinRamp(int slot, double hit, double pow, double rest, double moves, double cap, int trig)
        {
            var h = FxCapture.Game.Game.team[slot];
            var sp = h.Sp; sp.Hit = hit; sp.Pow = pow; sp.Rest = rest; sp.Moves = moves; sp.Cap = cap; sp.Heal = 0;
            h.Trig = trig;
            return sp;
        }

        // the cast's hit, then the count once the cutscene has ended
        IEnumerator CastAndCount(string kind, int slot)
        {
            yield return FxShowcase.Fire(slot);
            yield return Abil2Kit.UntilImpact();
            yield return Abil2Kit.Shots((6, "a2_" + kind + "_1"));
            for (int n = 0; n < 300 && Abil2Kit.Cine.Shot != null; n++) yield return null;
            yield return FxCapture.Frames(20);
            FxCapture.Shot("a2_" + kind + "_2");
        }

        // one player move that matches three gems of colour c in the top row (cells 0, 1 and 7, then swap 2 and 7)
        static IEnumerator MatchMove(int c)
        {
            var g = FxCapture.Game.Game;
            for (int n = 0; n < 600 && !Rules.BoardFree(g); n++) yield return null;
            Assert.IsTrue(Rules.BoardFree(g), "the board never came free");
            foreach (int j in new[] { 0, 1, 7 }) { g.gems[j] = c; g.sg[j] = 0; }
            if (g.gems[2] == c) { g.gems[2] = (c + 1) % 5; }
            Assert.IsTrue(Rules.SwapGems(g, 2, 7), "the forced swap was refused");
        }

        [UnityTest]
        public IEnumerator Surge()
        {
            // Oska Deepfang (Tide, slot 1); the trigger match counted 6 gems; the wave lands when the next move ends
            yield return Start("surge", 1, new[] { 1, 2, 1, 1, 1 });
            var g = FxCapture.Game.Game;
            PinRamp(1, 4, 4, 0, 1, 10, 6);
            yield return CastAndCount("surge", 1);
            var sp = Special();
            Assert.AreEqual(6, sp.Int("n"), "the trigger gems are the first counted"); Assert.AreEqual(10, sp.Int("cap"));
            Assert.AreEqual(1, g.ramps.Count); Assert.AreEqual(6, g.ramps[0].N);
            yield return MatchMove(1);
            yield return UntilSeen(e => e.T == "ramp" && e.Str("op") == "end", "the wave land");
            var end = seen.First(e => e.T == "ramp" && e.Str("op") == "end");
            Assert.GreaterOrEqual(end.Int("n"), 9, "the forced Tide match of three is counted");
            yield return FxCapture.Frames(Mathf.CeilToInt(Heroes.Presentation.Abilities.Surge.LastWaveDelay * 60) + 3);
            FxCapture.Shot("a2_surge_3");
            Assert.IsTrue(seen.Any(e => e.T == "bosshit" && e.Int("slot") == 1 && e.Bool("big") && seen.IndexOf(e) > seen.IndexOf(end)), "the wave hits the boss");
            Assert.AreEqual(0, g.ramps.Count);
        }

        [UnityTest]
        public IEnumerator Stoke()
        {
            // Pyra Flint (Ember, slot 0); the trigger match of 5 earns one tick at the cast, and 1 + 3 more feeds another
            yield return Start("stoke", 0, new[] { 0, 1, 1, 1, 1 });
            var g = FxCapture.Game.Game;
            PinRamp(0, 6, 24, 4, 4, 2, 5);
            yield return CastAndCount("stoke", 0);
            var sp = Special();
            Assert.AreEqual(1, sp.Int("n")); Assert.AreEqual(5, sp.Int("moves"));
            Assert.AreEqual(1, g.burns.Count); Assert.AreEqual(1, g.burns[0].Extra);
            int from = seen.Count;
            yield return MatchMove(0);
            yield return UntilSeen(e => e.T == "ramp" && e.Str("op") == "grow" && e.Str("kind") == "stoke", "the stoke grow");
            yield return FxCapture.Frames(8);
            FxCapture.Shot("a2_stoke_3");
            Assert.AreEqual(2, seen.Skip(from).First(e => e.T == "ramp" && e.Str("op") == "grow").Int("n"), "the second extra tick");
        }

        [UnityTest]
        public IEnumerator Swell()
        {
            // Mirel Tidecall (Tide, slot 1), the team at half health so the heal shows
            yield return Start("swell", 1, new[] { 1, 1, 1, 1, 1 });
            var g = FxCapture.Game.Game;
            PinRamp(1, 6, 0.03, 0.1, 3, 10, 4);
            foreach (var x in g.team) x.Hp = System.Math.Round(x.Max * 0.5);
            yield return FxCapture.Frames(10);
            yield return CastAndCount("swell", 1);
            var sp = Special();
            Assert.AreEqual(4, sp.Int("n")); Assert.AreEqual(1, g.ramps.Count); Assert.AreEqual("swell", g.ramps[0].Kind);
            int from = seen.Count;
            yield return MatchMove(1);
            yield return UntilSeen(e => e.T == "ramp" && e.Str("op") == "grow" && e.Str("kind") == "swell", "the swell grow");
            yield return FxCapture.Frames(8);
            FxCapture.Shot("a2_swell_3");
            Assert.GreaterOrEqual(seen.Skip(from).First(e => e.T == "ramp" && e.Str("op") == "grow").Int("n"), 7);
        }

        [UnityTest]
        public IEnumerator Bloom()
        {
            yield return Start("bloom", 2, new[] { 1, 1, 2, 1, 1 }, 0);
            var g = FxCapture.Game.Game;
            yield return Shoot("bloom", 2, null, 28);
            var sp = Special();
            Assert.IsNotNull(sp, "no special event");
            Assert.IsTrue(sp.Has("from") && sp.Has("to"), "a full team always has a colour to turn");
            Assert.AreNotEqual(sp.Int("from"), sp.Int("to"));
            Assert.AreNotEqual(2, sp.Int("to"), "the colour drawn is another hero's");
            Assert.Greater(sp.Ints("cells").Count, 0, "no gems turned");
            int ally = sp.Int("ally"); Assert.GreaterOrEqual(ally, 0); Assert.AreEqual(sp.Int("to"), g.team[ally].C);
        }

        // ---- banish (Wren's default since 15 Dec), and the two Lab variants bash and sunspot ----

        [UnityTest]
        public IEnumerator Banish()
        {
            // Wren Gloamweaver (Dusk, slot 4): every gem of her colour breaks and that colour stops falling for six swaps.
            // Frames: the shadow crossing the board with her gems shelled, the hit with the shells cracked and the ban
            // line, and the break once the rules take the gems (blast kind 5).
            yield return Start("banish", 4, new[] { 1, 1, 2, 1, 1 }, 6);
            var g = FxCapture.Game.Game; int c = g.team[4].C; int own = g.gems.Count(k => k == c);
            Assert.Greater(own, 0, "no gem of Wren's colour on the board to banish");
            yield return Shoot("banish", 4, e => e.T == "blast" && e.Int("kind") == 5, 9);
            var sp = Special(); var bl = seen.First(e => e.T == "blast" && e.Int("kind") == 5);
            Assert.AreEqual(c, sp.Int("from"), "banish takes her own colour"); Assert.AreEqual(c, bl.Int("k"));
            Assert.AreEqual(own, bl.Ints("cells").Count, "every gem of her colour breaks");
            Assert.IsNotNull(g.ban, "the colour is not banned"); Assert.AreEqual(c, g.ban.C);
            Assert.AreEqual(6, sp.Int("swaps"));
            Assert.IsFalse(g.gems.Any(k => k == c), "her colour still fell into the gaps");
        }

        [UnityTest]
        public IEnumerator BanishFull()
        {
            // the full-length cutscene: the thread between her hands, the throw, the thread in the gems, the snap, the loose end
            yield return Start("banish", 4, new[] { 1, 1, 2, 1, 1 }, 6, fast: false);
            var g = FxCapture.Game.Game; Assert.IsTrue(g.gems.Any(k => k == g.team[4].C), "no gem of Wren's colour on the board to banish");
            yield return FxShowcase.Fire(4);
            yield return Abil2Kit.HitShots("wren-gloamweaver");
            yield return UntilSeen(e => e.T == "blast" && e.Int("kind") == 5, "the banish result");
            yield return FxCapture.Frames(20);
            Assert.IsNull(GameObject.Find("thread"), "the thread is still there after the gems have gone");
        }

        [UnityTest]
        public IEnumerator BanishNoGems()
        {
            // none of her gems on the board: the thread parts in her hands and the loose piece goes for the boss
            yield return Start("banish", 4, new[] { 1, 1, 2, 1, 1 }, 6, fast: false);
            var g = FxCapture.Game.Game; int c = g.team[4].C;
            for (int j = 0; j < 25; j++) { g.gems[j] = (j % 5 + j / 5 * 2) % 5; if (g.gems[j] == c) g.gems[j] = (c + 1 + j / 5 % 2) % 5; }
            yield return FxShowcase.Fire(4);
            yield return Abil2Kit.HitShots("wren-gloamweaver_none");
        }

        [UnityTest]
        public IEnumerator Bash()
        {
            // Orrin Stonevow is Sun pick 3; NewGame clamps picks to 0..2, so he is patched onto slot 3 as Part10SelfShield
            // does. He kept 60 of his own Bulwark shield, so the slam on the boss shows (a first cast has none).
            // Frames: the tower shield falling, the slam on the boss with the shield back up, and the wall settled.
            yield return Start("bash", 3, new[] { 1, 1, 1, 1, 1 });
            var g = FxCapture.Game.Game; var h = g.team[3]; var d = Data.Heroes[3][3];
            Assert.AreEqual("Orrin Stonevow", d.Name, "Sun pick 3 should be Orrin");
            h.Name = d.Name; h.Pick = 3; h.R = d.R; h.Sp = d.Sp.Clone(); h.Passive = d.Passive; Abil2Kit.RefreshRow();
            h.Sp.Kind = "bash"; h.Sp.Hit = 6; h.Sp.Pow = 80; h.Sp.Rest = 3;
            h.ShSrc.Add(new ShieldSrc { Key = "sp3", Val = 60 }); h.Shield += 60;
            yield return FxCapture.Frames(10);
            yield return Shoot("bash", 3, null, 16);
            var sp = Special();
            Assert.IsNotNull(sp, "no special event");
            Assert.AreEqual(60, sp.Num("left"), 1e-6, "the shield he kept"); Assert.AreEqual(180, sp.Num("bash"), 1e-6, "three times what was left");
            Assert.GreaterOrEqual(h.Shield, 80 - 1e-6, "the shield is back up");
        }

        [UnityTest]
        public IEnumerator Sunspot()
        {
            // Dawn Kestrel (Sun pick 0, slot 3). Frames: Glare's wind-up, the sun bolt landing on the middle gem (it leaves
            // the boss at the hit and takes 0.3 s), and the painted sun mark that stays on the gem once the cutscene has gone.
            yield return Start("sunspot", 3, new[] { 1, 1, 1, 0, 1 });
            var g = FxCapture.Game.Game; var s0 = g.team[3].Sp; s0.Hit = 12; s0.Moves = 3; s0.Cap = 2;
            yield return FxShowcase.Fire(3);
            yield return Abil2Kit.UntilT(0.76f);
            FxCapture.Shot("a2_sunspot_1");
            yield return Abil2Kit.UntilImpact();
            yield return Abil2Kit.Shots((22, "a2_sunspot_2"));
            for (int n = 0; n < 300 && Abil2Kit.Cine.Shot != null; n++) yield return null;
            yield return FxCapture.Frames(20);
            FxCapture.Shot("a2_sunspot_3");
            var sp = Special();
            Assert.IsNotNull(sp, "no special event");
            Assert.AreEqual(12, sp.Int("cell"), "the middle gem of the 5 x 5 board");
            Assert.IsNotNull(g.sun, "nothing is lit"); Assert.AreEqual(12, g.sun.Cell);
            Assert.AreEqual(3, g.sun.Left, "lit for three moves"); Assert.AreEqual(2, g.sun.Uses, "two delays to earn");
        }

        // ---- the full-length cutscene (the default; the tests above run Fast effects) ----

        // one frame of the full-length cutscene, `frames` after its hit: a2_<kind>_full
        IEnumerator FullShot(string kind, int slot, int frames)
        {
            Assert.AreEqual(false, CutsceneDirector.FastOverride, "this shot is for the full-length cutscene");
            yield return FxShowcase.Fire(slot);
            yield return Abil2Kit.UntilImpact();
            yield return Abil2Kit.Shots((frames, "a2_" + kind + "_full"));
            yield return UntilSeen(e => e.T == "special", "the " + kind + " special event");
        }

        [UnityTest]
        public IEnumerator SwellFull()
        {
            // Mirel's Undertow as players see it: the heal wave on the cards, the team at half health
            yield return Start("swell", 1, new[] { 1, 1, 1, 1, 1 }, fast: false);
            var g = FxCapture.Game.Game;
            PinRamp(1, 6, 0.03, 0.1, 3, 10, 4);
            foreach (var x in g.team) x.Hp = System.Math.Round(x.Max * 0.5);
            yield return FxCapture.Frames(10);
            yield return FullShot("swell", 1, 14);
            Assert.AreEqual(4, Special().Int("n")); Assert.AreEqual(1, g.ramps.Count); Assert.AreEqual("swell", g.ramps[0].Kind);
            Assert.IsTrue(g.team.All(x => x.Hp > System.Math.Round(x.Max * 0.5)), "the cast heals the team");
        }

        [UnityTest]
        public IEnumerator SwellHitShots()
        {
            // build plan A: conch, blade, splash and the wave along the row, with the team at half health
            yield return Start("swell", 1, new[] { 1, 1, 1, 1, 1 }, fast: false);
            PinRamp(1, 6, 0.03, 0.1, 3, 10, 4);
            foreach (var x in FxCapture.Game.Game.team) x.Hp = System.Math.Round(x.Max * 0.5);
            yield return FxCapture.Frames(10);
            yield return FxShowcase.Fire(1);
            yield return Abil2Kit.HitShots("mirel-tidecall");
        }

        [UnityTest]
        public IEnumerator TemperFull()
        {
            // Garro's temper as players see it: the forged Sun gems just after the hammer lands
            yield return Start("temper", 3, new[] { 1, 1, 2, 2, 1 }, 3, fast: false);
            var g = FxCapture.Game.Game; int sun = g.gems.Count(k => k == 3);
            yield return FullShot("temper", 3, 10);
            var cells = Special().Ints("cells");
            Assert.AreEqual(System.Math.Min(3, sun), cells.Count, "up to three Sun gems are forged");
            Assert.AreEqual(0, g.rush, "temper gives no Rush");
        }

        [UnityTest]
        public IEnumerator RekindleFull()
        {
            // Brann's rekindle as players see it: the fallen hero back up and the spare healing banked as shields
            yield return Start("rekindle", 0, new[] { 2, 1, 2, 1, 1 }, fast: false);
            var g = FxCapture.Game.Game; var sp = g.team[0].Sp; sp.Pow = 0.7; sp.Rest = 0.4; sp.Heal = 0.5;
            g.team[2].Hp = 0; g.team[3].Hp = System.Math.Round(g.team[3].Max * 0.5);
            yield return FxCapture.Frames(10);
            yield return FullShot("rekindle", 0, 16);
            Assert.Greater(g.team[2].Hp, 0, "the fallen hero is back up");
            Assert.Greater(g.team[4].Shield, 0, "a full hero banks a shield");
        }
    }
}
