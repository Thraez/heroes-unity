using System.Collections;
using Heroes.Logic;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Row E18: the team-up stamp sits under the boss, off the board.</summary>
    [Category("Part8")]
    public class Part8LaterE18
    {
        [UnityTest]
        public IEnumerator TeamupStampUnderBoss()
        {
            yield return FxCapture.Load();
            FxCapture.Game.Director.Play(new GameEvent("teamup").Add("n", 3).Add("finisher", false));
            yield return FxCapture.Frames(20);
            FxCapture.Shot("p8_later_e18_teamup");
        }
    }
}
