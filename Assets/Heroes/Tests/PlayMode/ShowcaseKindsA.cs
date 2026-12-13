using System.Collections;
using Heroes.Logic;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Cutscene strips for nine ability kinds (worker A): burn, siphon, nukex, lastx, hex, stun, ban, convert, stash.
    /// Each loads a team with the hero in its colour slot (team[c] = pick, slot = c) and captures the cine through
    /// FxShowcase.CineStrip. Review shots, not checks; files go to _run/fx/.
    /// </summary>
    [Category("Showcase")]
    public class ShowcaseKindsA
    {
        static IEnumerator Strip(string kind, int slot, int[] team)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            yield return FxCapture.Frames(30);
            yield return FxShowcase.CineStrip(kind, slot);
        }

        // Pyra Flint, Ember pick 0
        [UnityTest] public IEnumerator Burn() { yield return Strip("burn", 0, new[] { 0, 1, 1, 1, 1 }); Assert.Pass(); }

        // Pell Shoreling, Tide pick 0
        [UnityTest] public IEnumerator Siphon() { yield return Strip("siphon", 1, new[] { 1, 0, 1, 1, 1 }); Assert.Pass(); }

        // Oska Deepfang, Tide pick 2
        [UnityTest] public IEnumerator Nukex() { yield return Strip("nukex", 1, new[] { 1, 2, 1, 1, 1 }); Assert.Pass(); }

        // Lio Briarshot, Grove pick 2
        [UnityTest] public IEnumerator Convert() { yield return Strip("convert", 2, new[] { 1, 1, 2, 1, 1 }); Assert.Pass(); }

        // Dawn Kestrel, Sun pick 0
        [UnityTest] public IEnumerator Stun() { yield return Strip("stun", 3, new[] { 1, 1, 1, 0, 1 }); Assert.Pass(); }

        // Vey Duskling, Dusk pick 0
        [UnityTest] public IEnumerator Hex() { yield return Strip("hex", 4, new[] { 1, 1, 1, 1, 0 }); Assert.Pass(); }

        // Wren Gloamweaver, Dusk pick 1
        [UnityTest] public IEnumerator Ban() { yield return Strip("ban", 4, new[] { 1, 1, 1, 1, 1 }); Assert.Pass(); }

        /// <summary>
        /// Ione Duskward, Dusk pick 2. At full health miss is 0 and the cut is its thinnest, so the team is set to about
        /// 35% health first (nobody downed) to show the cut at a typical late-fight size.
        /// </summary>
        [UnityTest]
        public IEnumerator Lastx()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 2 });
            yield return FxCapture.Frames(30);
            foreach (var h in FxCapture.Game.Game.team) h.Hp = System.Math.Max(1, h.Max * 0.35);
            yield return FxCapture.Frames(2);
            yield return FxShowcase.CineStrip("lastx", 4);
            Assert.Pass();
        }

        /// <summary>
        /// Quill Marrow, Dusk pick 3. Rules.NewGame clamps a plain pick to 0..2, so the team loads Ione in the Dusk slot
        /// and the test swaps Quill's name and ability onto that hero before firing (the director reads both from it).
        /// </summary>
        [UnityTest]
        public IEnumerator Stash()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 2 });
            yield return FxCapture.Frames(30);
            var h = FxCapture.Game.Game.team[4]; var q = Data.Heroes[4][3];
            Assert.AreEqual("stash", q.Sp.Kind);
            h.Name = q.Name; h.Pick = 3; h.R = q.R; h.Sp = q.Sp.Clone();
            yield return FxShowcase.CineStrip("stash", 4);
            Assert.Pass();
        }
    }
}
