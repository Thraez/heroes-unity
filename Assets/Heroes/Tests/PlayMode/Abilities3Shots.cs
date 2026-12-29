using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Shots of the seven Lab abilities of 16 Dec (a3_* in _run/fx/): for each main ability the hit and a moment later, and
    /// for the ones that last, the first match after it. The two piece powers get the frame they go off and a later one.
    /// </summary>
    [Category("Abilities3")]
    public class Abilities3Shots
    {
        [TearDown] public void Done() { CutsceneDirector.FastOverride = null; }

        static readonly string[] Still = { "01234", "23401", "40123", "12040", "00312" }, Fall = { "01230", "14302", "34020", "10423", "02310" };

        static void Lay(Game g, string[] rows, int slot = -1, int cell = -1)
        {
            g.boss.Timer = 999;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            if (g.hpc == null) return;
            g.hpq.Clear(); if (slot >= 0) g.hpc[cell] = slot;
            foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
        }
        static IEnumerator Free(Game g) { for (int i = 0; i < 900 && !Rules.CanSwap(g); i++) yield return null; Assert.IsTrue(Rules.CanSwap(g)); }

        static IEnumerator Main(string kind, int slot, int[] team, bool match)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire,freepick", team: team); CutsceneDirector.FastOverride = true;
            var g = FxCapture.Game.Game; var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, team[i]);
            FxCapture.Game.StartWith(new GameOptions { Seed = 11, Boss = 0, Team = t, Mode = "moves", Lab = Lab.Parse("tapfire,freepick"),
                Abilities = kind == "wall" ? new[] { AbilitySets.VariantOf("Thorne Mossback", "livingwall").Pick("Thorne Mossback") } : new AbilityPick[0] });
            g = FxCapture.Game.Game; yield return Free(g); yield return FxCapture.Frames(20);
            Assert.AreEqual(kind, g.team[slot].Sp.Kind); Lay(g, Still); foreach (var h in g.team) h.Hp = h.Max * 0.5;
            if (kind == "reread") { yield return FxShowcase.Fire(1); yield return Free(g); Lay(g, Still); }
            yield return FxShowcase.Fire(slot); yield return Abil2Kit.UntilImpact();
            yield return Abil2Kit.Shots((4, "a3_" + kind + "_hit"), (40, "a3_" + kind + "_after"));
            if (!match) yield break;
            yield return Free(g); Lay(g, Still); if (kind == "kiln") g.sg[20] = 1; yield return FxCapture.Frames(5);
            Assert.IsTrue(Rules.SwapGems(g, 17, 22)); yield return FxCapture.Frames(12); FxCapture.Shot("a3_" + kind + "_match"); yield return FxCapture.Frames(16); FxCapture.Shot("a3_" + kind + "_match2");
            if (kind != "kiln") yield break;
            yield return Free(g); g.ramps[0].Left = 1; Lay(g, Still); bool end = false; System.Action<GameEvent> on = e => { if (e.T == "ramp" && e.Str("op") == "end") end = true; };
            FxCapture.Game.Seen += on; Rules.SwapGems(g, 17, 22); for (int i = 0; i < 900 && !end; i++) yield return null; FxCapture.Game.Seen -= on; Assert.IsTrue(end);
            yield return FxCapture.Frames(5); FxCapture.Shot("a3_kiln_release"); yield return FxCapture.Frames(14); FxCapture.Shot("a3_kiln_release2");
        }

        [UnityTest] public IEnumerator CastNet() { yield return Main("castnet", 1, new[] { 1, 0, 1, 1, 3 }, false); }
        [UnityTest] public IEnumerator LivingWall() { yield return Main("wall", 2, new[] { 1, 0, 1, 1, 3 }, true); }
        [UnityTest] public IEnumerator KilnPressure() { yield return Main("kiln", 0, new[] { 1, 0, 1, 1, 3 }, true); }
        [UnityTest] public IEnumerator Longshot() { yield return Main("longshot", 2, new[] { 1, 0, 2, 1, 3 }, true); }
        [UnityTest] public IEnumerator Reread() { yield return Main("reread", 4, new[] { 1, 0, 1, 1, 3 }, false); }

        static IEnumerator Piece(string key, string hero, int slot, int cell, int[] team)
        {
            yield return FxCapture.Load(7, 0, "heropieces,hpstart");
            var hg = FxCapture.Game; var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, team[i]);
            hg.StartWith(new GameOptions { Seed = 7, Boss = 0, Team = t, Mode = "moves", Lab = Lab.Parse("heropieces,hpstart,freepick"), Pieces = new[] { new PiecePick { Hero = hero, Key = key } } });
            var g = hg.Game; yield return Free(g); Lay(g, Fall, slot, cell); yield return FxCapture.Frames(20); FxCapture.Shot("a3_" + key + "_before");
            bool seen = false; System.Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("key") == key) seen = true; };
            hg.Seen += on; Assert.IsTrue(Rules.SwapGems(g, 16, 17)); for (int i = 0; i < 300 && !seen; i++) yield return null; hg.Seen -= on; Assert.IsTrue(seen);
            yield return FxCapture.Frames(8); FxCapture.Shot("a3_" + key); yield return FxCapture.Frames(14); FxCapture.Shot("a3_" + key + "_late");
        }
        [UnityTest] public IEnumerator Afterimage() { yield return Piece("afterimage", "Wren Gloamweaver", 4, 11, new[] { 1, 1, 1, 1, 1 }); }
        [UnityTest] public IEnumerator Dive() { yield return Piece("dive", "Oska Deepfang", 1, 1, new[] { 1, 2, 1, 1, 1 }); }
    }
}
