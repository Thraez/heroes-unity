using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 7 track pieces, for review (not pass/fail): a spike boom with its spear, a shell crack, a heavy blast with its
    /// name stamp, and the cutscene name card with the effect line. Run with -testCategory Part7; PNGs go to _run/fx/ as
    /// pieces_*. Events are fed straight to the director, so the rules do not move.
    /// </summary>
    [Category("Part7")]
    public class ShowcasePieces
    {
        static HeroesFx Dir => FxCapture.Game.Director;

        [UnityTest]
        public IEnumerator SpikeBoom()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            Dir.Play(new GameEvent("piece").Add("op", "boom").Add("k", "spike").Add("j", 12).Add("slot", 2));
            yield return FxCapture.Frames(8);
            FxCapture.Shot("pieces_boom_f08");
            yield return FxCapture.Frames(6);
            FxCapture.Shot("pieces_boom_f14");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator ShellCrack()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            Dir.Play(new GameEvent("piece").Add("op", "crack").Add("k", "shell").Add("j", 7).Add("slot", 2));
            yield return FxCapture.Frames(6);
            FxCapture.Shot("pieces_crack_f06");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator BlastStamp()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            var cells = new List<int>(); var ks = new List<int>();
            for (int j = 0; j < 25; j++) if (j % 5 >= 1 && j % 5 <= 3 || j / 5 >= 1 && j / 5 <= 3) { cells.Add(j); ks.Add(j % 5); }
            Dir.Play(new GameEvent("blast").Add("at", 12).Add("kind", 3).Add("k", 1).Add("cells", cells).Add("ks", ks));
            yield return FxCapture.Frames(10);
            FxCapture.Shot("pieces_blast_f10");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator NameCardCap()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            Assert.IsTrue(Dir.Cine.Preview("nuke"));
            yield return FxCapture.Frames(30);
            FxCapture.Shot("pieces_namecard_f30");
            Assert.Pass();
        }
    }
}
