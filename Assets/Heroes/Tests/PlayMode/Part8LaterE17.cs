using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Polish row E17 shots, for review (not pass/fail): a shell dent with its crack line, a spike defuse with the badge
    /// flying off, and an eye clear with the lids closing. PNGs go to _run/fx/ as p8_later_e17_*. Events go straight to the
    /// director, so the rules do not move.
    /// </summary>
    [Category("Part8")]
    public class Part8LaterE17
    {
        static HeroesFx Dir => FxCapture.Game.Director;

        static void Ev(string op, string k, int j) => Dir.Play(new GameEvent("piece").Add("op", op).Add("k", k).Add("j", j));

        [UnityTest]
        public IEnumerator DentDefuseEye()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            var g = Dir.G;
            g.piece[7] = new Piece { K = "shell", N = 3 };
            g.piece[12] = new Piece { K = "spike", N = 3 };
            g.piece[17] = new Piece { K = "eye", N = 1 };
            Ev("dent", "shell", 7); Ev("defuse", "spike", 12); Ev("clear", "eye", 17);
            yield return FxCapture.Frames(4);
            FxCapture.Shot("p8_later_e17_early");
            yield return FxCapture.Frames(6);
            FxCapture.Shot("p8_later_e17_mid");
        }
    }
}
