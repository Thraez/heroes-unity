using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Screenshots of the Rime Warden and Veil Tyrant views for review (not pass/fail). Run with -testCategory Showcase;
    /// files go to _run/fx/. Boss indices are Data.Bosses order: 1 Rime Warden, 2 Veil Tyrant. FxShowcase.BossAttack
    /// forces the kind by setting boss.Kind with Timer 1, so every Pat kind and the mega are shot in turn.
    /// </summary>
    [Category("Showcase")]
    public class ShowcaseRimeVeil
    {
        [UnityTest]
        public IEnumerator BossRimeWarden()
        {
            yield return FxCapture.Load(seed: 5, boss: 1);
            yield return FxCapture.Frames(40);
            FxCapture.Shot("rime_idle");
            foreach (var kind in new[] { "strike", "frost", "slash", "sweep", "mega" })
            {
                yield return FxShowcase.BossAttack("rime_" + kind, kind);
                yield return FxCapture.Frames(60);
            }
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator BossVeilTyrant()
        {
            yield return FxCapture.Load(seed: 5, boss: 2);
            yield return FxCapture.Frames(40);
            FxCapture.Shot("veil_idle");
            foreach (var kind in new[] { "strike", "silence", "drain", "mega" })
            {
                yield return FxShowcase.BossAttack("veil_" + kind, kind);
                yield return FxCapture.Frames(60);
            }
            Assert.Pass();
        }
    }
}
