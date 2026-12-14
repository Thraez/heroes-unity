using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 8 W5 review shots (cutscene rows E1, E10, E11, E15, E16): the nuke with the hit bar and its label, the shield
    /// with the camera and bottom bar kept off the card row, and the stun chip. Run with -testCategory Part8; PNGs
    /// p8_w5_* go to _run/fx/.
    /// </summary>
    [Category("Part8")]
    public class Part8W5
    {
        static int[] Team(int slot, int pick) { var t = new[] { 1, 1, 1, 1, 1 }; t[slot] = pick; return t; }

        static IEnumerator Strip(string kind, int slot, int pick)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: Team(slot, pick));
            yield return FxCapture.Frames(30);
            yield return FxShowcase.CineStrip("p8_w5_" + kind, slot);
        }

        [UnityTest] public IEnumerator Nuke() { yield return Strip("nuke", 0, 0); Assert.Pass(); }
        [UnityTest] public IEnumerator Shield() { yield return Strip("shield", 2, 1); Assert.Pass(); }
        [UnityTest] public IEnumerator Stun() { yield return Strip("stun", 3, 0); Assert.Pass(); }
    }
}
