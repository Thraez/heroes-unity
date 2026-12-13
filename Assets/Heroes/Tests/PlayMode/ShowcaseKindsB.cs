using Heroes.Logic;
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Cutscene strips for the support kinds (healx, shield, selfshield, rally, revive, frenzy, forge). Review shots, not
    /// pass/fail checks: run alone with -testCategory Showcase; files go to _run/fx/. team[c] is the pick in colour column
    /// c, so the hero sits in slot c (picks checked against Data.Heroes).
    /// </summary>
    [Category("Showcase")]
    public class ShowcaseKindsB
    {
        static int[] Team(int slot, int pick) { var t = new[] { 1, 1, 1, 1, 1 }; t[slot] = pick; return t; }

        static IEnumerator Strip(string kind, int slot, int pick)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: Team(slot, pick));
            yield return FxCapture.Frames(30);
            // NewGame clamps picks to 0..2, so a pick-3 hero (Orrin) is patched onto the slot's hero before firing
            if (pick > 2)
            {
                var h = FxCapture.Game.Game.team[slot]; var d = Data.Heroes[slot][pick];
                Assert.AreEqual(kind, d.Sp.Kind);
                h.Name = d.Name; h.Pick = pick; h.R = d.R; h.Sp = d.Sp.Clone();
            }
            yield return FxShowcase.CineStrip(kind, slot);
        }

        // Mirel Tidecall, Tide pick 1
        [UnityTest] public IEnumerator HealX() { yield return Strip("healx", 1, 1); Assert.Pass(); }

        // Thorne Mossback, Grove pick 1
        [UnityTest] public IEnumerator Shield() { yield return Strip("shield", 2, 1); Assert.Pass(); }

        // Orrin Stonevow, Sun pick 3
        [UnityTest] public IEnumerator SelfShield() { yield return Strip("selfshield", 3, 3); Assert.Pass(); }

        // Moss Tender, Grove pick 0
        [UnityTest] public IEnumerator Rally() { yield return Strip("rally", 2, 0); Assert.Pass(); }

        // Brann Ashward, Ember pick 2; one other hero is downed first so the revive has a target
        [UnityTest]
        public IEnumerator Revive()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: Team(0, 2));
            yield return FxCapture.Frames(30);
            FxCapture.Game.Game.team[2].Hp = 0;
            yield return FxCapture.Frames(6);
            yield return FxShowcase.CineStrip("revive", 0);
            Assert.Pass();
        }

        // Sola Brightstep, Sun pick 1
        [UnityTest] public IEnumerator Frenzy() { yield return Strip("frenzy", 3, 1); Assert.Pass(); }

        // Garro Sunhammer, Sun pick 2
        [UnityTest] public IEnumerator Forge() { yield return Strip("forge", 3, 2); Assert.Pass(); }
    }
}
