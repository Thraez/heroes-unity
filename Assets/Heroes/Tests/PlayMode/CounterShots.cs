using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Pictures of the boss counter (Lab 'counter') into _run/fx/counter_*.png: the marks, some cleared, the last move, the stop.</summary>
    [Category("Counter")]
    public class CounterShots
    {
        [TearDown]
        public void Cleanup() { CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        [UnityTest]
        public IEnumerator MarksFromStartToStop()
        {
            for (int boss = 0; boss < 4; boss += 3)
            {
                yield return FxCapture.Load(7, boss, "counter,elements,teamup,break,pieces,fusion,heropieces");
                var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
                for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
                b.Kind = "mega"; b.Alt = null; b.Frost = null; b.Broken = false; b.Timer = 4; b.Target = b.D.Mega.Kind == "strike" ? 2 : -1; Rules.MarkCounter(g);
                yield return FxCapture.Frames(60); FxCapture.Shot("counter_b" + boss + "_1_marks");
                var gone = new List<int> { b.Marks[0], b.Marks[1] }; b.Marks.RemoveRange(0, 2); b.Mdmg = 2;
                hg.Director.Play(new GameEvent("unmark").Add("cells", gone).Add("left", 4));
                yield return FxCapture.Frames(12); FxCapture.Shot("counter_b" + boss + "_2_some_cleared");
                b.Timer = 1; yield return FxCapture.Frames(40); FxCapture.Shot("counter_b" + boss + "_3_last_move");
                b.Marks.Clear(); b.Mdmg = 6; b.Broken = true; g.vuln = Data.BrkMoves + 1;
                hg.Director.Play(new GameEvent("megabreak").Add("counter", true));
                yield return FxCapture.Frames(20); FxCapture.Shot("counter_b" + boss + "_4_stopped");
                Assert.AreEqual(0, Rules.MarksLeft(g));
            }
        }
    }
}
