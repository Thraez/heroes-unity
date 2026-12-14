using System.Collections;
using System.Reflection;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 7 track 7 shots (not pass/fail beyond the asserts): the blocked-move message on its dark box and the cast note
    /// line under the boss. PNGs go to _run/fx/ as part7-hud-*.
    /// </summary>
    [Category("Part7")]
    public class ShowcaseHud
    {
        [UnityTest]
        public IEnumerator BlockedMoveBannerIsReadable()
        {
            yield return FxCapture.Load();
            var hg = FxCapture.Game;
            // the same call GemSwap makes for a swap that matches nothing: white tint in, dark box out
            var banner = typeof(HeroesGame).GetMethod("Banner", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(banner, "Banner method not found");
            banner.Invoke(hg, new object[] { "No match there", Color.white });
            yield return FxCapture.Frames(4);
            FxCapture.Shot("part7-hud-banner");
        }

        [UnityTest]
        public IEnumerator CastNoteShowsUnderTheBoss()
        {
            yield return FxCapture.Load();
            var hg = FxCapture.Game;
            var e = new GameEvent("special").Add("c", 3).Add("slot", 3).Add("kind", "frenzy");
            Assert.AreEqual("Rush! Swap fast", HeroesGame.CastNoteText(e));
            Assert.AreEqual("Healed 24% (3 gems)", HeroesGame.CastNoteText(new GameEvent("special").Add("c", 2).Add("kind", "healx").Add("n", 3)));
            hg.Note(HeroesGame.CastNoteText(e), new Color(1f, 0.8f, 0.3f), 5f);
            yield return FxCapture.Frames(4);
            FxCapture.Shot("part7-hud-castnote");
        }
    }
}
