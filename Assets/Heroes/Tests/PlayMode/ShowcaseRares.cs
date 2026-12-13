using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Review shots for the Rare hero card kit (RareKit). All five columns use pick 1, which is the Rare in each (Vessa,
    /// Mirel, Thorne, Sola, Wren). Run alone with -testCategory Showcase; PNGs go to _run/fx/ as rares_*. FxCapture runs
    /// at a fixed 60 fps, so 60 frames is one second of effect time.
    /// </summary>
    [Category("Showcase")]
    public class ShowcaseRares
    {
        static readonly string[] Names = { "Vessa Coalheart", "Mirel Tidecall", "Thorne Mossback", "Sola Brightstep", "Wren Gloamweaver" };
        static readonly string[] Short = { "vessa", "mirel", "thorne", "sola", "wren" };

        static IEnumerator LoadRares(int boss = 0)
        {
            yield return FxCapture.Load(seed: 11, boss: boss, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 });
            var g = FxCapture.Game.Game;
            for (int s = 0; s < 5; s++) Assert.AreEqual(Names[s], g.team[s].Name);
        }

        [UnityTest]
        public IEnumerator IdleReadyCast()
        {
            yield return LoadRares();
            var g = FxCapture.Game.Game;
            yield return FxCapture.Frames(120);          // two seconds of idle
            FxCapture.Shot("rares_idle");
            yield return FxCapture.Frames(20);
            FxCapture.Shot("rares_idle_b");

            for (int s = 0; s < 5; s++) g.team[s].Charge = g.team[s].Need;   // all five ready
            yield return FxCapture.Frames(90);
            FxCapture.Shot("rares_ready");
            yield return FxCapture.Frames(15);
            FxCapture.Shot("rares_ready_b");

            for (int s = 0; s < 5; s++)
            {
                yield return FxShowcase.Fire(s);
                int frame = 0;
                foreach (int f in new[] { 3, 7, 12, 20 })
                {
                    while (frame < f) { yield return null; frame++; }
                    FxCapture.Shot("rares_cast_" + Short[s] + "_f" + f.ToString("00"));
                }
                yield return FxCapture.Frames(100);      // let the cutscene end before the next cast
            }
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator BossStrikes()
        {
            // the Rime Warden: the Colossus always strikes its top damage dealer, so its strikes cannot be aimed at each Rare
            yield return LoadRares(1);
            yield return FxCapture.Frames(40);
            var g = FxCapture.Game.Game;
            for (int s = 0; s < 5; s++)
            {
                // the rules re-pick the target while the board settles, so aim once swaps are open again
                float t = 0;
                while (!Rules.CanSwap(g) && t < 5) { t += UnityEngine.Time.deltaTime; yield return null; }
                g.boss.Target = s;
                yield return FxShowcase.BossAttack("rares_hit_" + Short[s], "strike");
                yield return FxCapture.Frames(90);
            }
            Assert.Pass();
        }
    }
}
