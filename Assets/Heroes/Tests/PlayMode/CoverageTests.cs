using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Every hero ability kind has its own storyboard and every boss has its own view, so nothing falls back to the
    /// generic bolt or the placeholder boss. Proves the classes exist; the Showcase strips prove each attack kind looks right.
    /// </summary>
    [Category("Quick")]
    public class CoverageTests
    {
        [Test]
        public void EveryAbilityKindHasAStoryboard()
        {
            var missing = CutsceneDirector.MissingKinds();
            Assert.IsEmpty(missing, "kinds without a storyboard: " + string.Join(", ", missing));
        }

        [Test]
        public void EveryBossHasAView()
        {
            var missing = new List<string>();
            foreach (var b in Data.Bosses) if (!BossStage.Has(b.Name)) missing.Add(b.Name);
            Assert.IsEmpty(missing, "bosses without a view: " + string.Join(", ", missing));
            Assert.AreEqual(4, Data.Bosses.Length);
        }
    }
}
