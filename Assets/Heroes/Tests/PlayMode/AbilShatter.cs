using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Abilities2 review shots: Wren Gloamweaver's Eclipse, shattered (kind shatter). Wren is Dusk pick 1 in slot 4.
    /// Shots: the shadow half way across the board with the gems behind it already dark, the hit with every shell
    /// cracked, the shells still held just before the rules take the gems, the break, and the board after the drop.
    /// The gems go on the blast event, a moment after the cutscene ends (later in the full cutscene, which holds the
    /// rules for a beat after the hit), so the break shots wait for that event. Run with -testCategory Abilities2.
    /// </summary>
    [Category("Abilities2")]
    public class AbilShatter
    {
        const int Slot = 4;
        static readonly int[] Team = { 1, 1, 2, 1, 1 };

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        /// <summary>Waits for the first blast event of this kind after event index <paramref name="from"/>.</summary>
        public static IEnumerator UntilBlast(int from, int kind)
        {
            // the game clears g.ev every frame, so listen on the HUD's event feed (from is kept for callers; unused)
            bool got = false;
            void See(Heroes.Logic.GameEvent e) { if (e.T == "blast" && e.Int("kind") == kind) got = true; }
            var hg = FxCapture.Game; hg.Seen += See;
            try { for (int n = 0; n < 900 && !got; n++) yield return null; }
            finally { hg.Seen -= See; }
            if (!got) Assert.Fail("no blast of kind " + kind + " came after the cast");
        }

        static IEnumerator Run(bool fast, string tag)
        {
            yield return Abil2Kit.Setup("shatter", Slot, Team, fast);
            int from = FxCapture.Game.Game.ev.Count;
            yield return FxShowcase.Fire(Slot);
            yield return Abil2Kit.UntilT(0.76f);
            FxCapture.Shot("ab2_shatter_" + tag + "shadow");
            yield return Abil2Kit.UntilImpact();
            yield return Abil2Kit.Shots((4, "ab2_shatter_" + tag + "cracked"));
            yield return UntilBlast(from, 5);
            yield return Abil2Kit.Shots((2, "ab2_shatter_" + tag + "break"), (9, "ab2_shatter_" + tag + "pieces"), (40, "ab2_shatter_" + tag + "after"));
            yield return FxCapture.Frames(60);
        }

        [UnityTest] public IEnumerator Full() { yield return Run(false, ""); Assert.Pass(); }
        [UnityTest] public IEnumerator Fast() { yield return Run(true, "fast_"); Assert.Pass(); }
    }
}
