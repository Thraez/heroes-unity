using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Abilities2 review shots: Lio Briarshot's Overgrowth, fed (kind feed). Lio is Grove pick 2 in slot 2; the team is
    /// Vessa, Mirel, Lio, Sola, Wren, so the strongest ally is Vessa (attack 32, Ember, slot 0) and the most common
    /// colour that is not Ember turns Ember. Shots: the arrow in flight with the marks leaning red, the landing, the
    /// wave part way out with the vine on its way to Vessa's card, the flowers open with the big flower over her card,
    /// and the board after the last flower has gone. One more run with Fast effects on. Run with -testCategory Abilities2.
    /// </summary>
    [Category("Abilities2")]
    public class AbilFeed
    {
        const int Slot = 2;
        static readonly int[] Team = { 1, 1, 2, 1, 1 };

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        [UnityTest]
        public IEnumerator Full()
        {
            yield return Abil2Kit.Setup("feed", Slot, Team, false);
            yield return FxShowcase.Fire(Slot);
            yield return Abil2Kit.UntilT(0.75f);
            FxCapture.Shot("ab2_feed_flight");
            yield return Abil2Kit.UntilImpact();
            // convert's timings (Part10Convert): lash up by frame 3, wave half way at 12, flowers open at 28, gone by 45.
            // The vine to the card leaves 0.1 s after the hit and the card flower opens at 0.18 s, so it is open at 28.
            yield return Abil2Kit.Shots((3, "ab2_feed_land"), (12, "ab2_feed_wave"), (28, "ab2_feed_bloom"), (45, "ab2_feed_after"));
            var g = FxCapture.Game.Game;
            Assert.AreEqual(0, g.team[0].C, "the fed ally should be the Ember hero in slot 0");
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Fast()
        {
            yield return Abil2Kit.Setup("feed", Slot, Team, true);
            yield return FxShowcase.Fire(Slot);
            yield return Abil2Kit.UntilImpact();
            yield return Abil2Kit.Shots((12, "ab2_feed_fast_wave"), (28, "ab2_feed_fast_bloom"));
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }
    }
}
