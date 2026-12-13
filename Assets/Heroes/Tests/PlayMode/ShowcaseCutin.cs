using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// The eyes close-up that opens a painted-art cutscene. Review shots, not pass/fail checks: run alone with
    /// -testCategory Showcase; files go to _run/fx/ as cutin_slug_tMMM (ms into the cutscene). Capture runs at a fixed
    /// 60 fps, so each time is rounded to the nearest frame.
    /// </summary>
    [Category("Showcase")]
    public class ShowcaseCutin
    {
        static readonly float[] At = { 0.03f, 0.1f, 0.17f, 0.25f, 0.32f, 0.5f };

        static int[] Team(int slot, int pick) { var t = new[] { 1, 1, 1, 1, 1 }; t[slot] = pick; return t; }

        static IEnumerator Strip(string slug, int slot, int pick)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: Team(slot, pick));
            yield return FxCapture.Frames(30);
            yield return FxShowcase.Fire(slot);
            int frame = 0;
            foreach (float t in At)
            {
                int f = UnityEngine.Mathf.RoundToInt(t * 60f);
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot("cutin_" + slug + "_t" + UnityEngine.Mathf.RoundToInt(t * 1000f).ToString("000"));
            }
        }

        // Vessa Coalheart, Ember pick 1 (nuke)
        [UnityTest] public IEnumerator Vessa() { yield return Strip("vessa-coalheart", 0, 1); Assert.Pass(); }

        // Mirel Tidecall, Tide pick 1 (healx)
        [UnityTest] public IEnumerator Mirel() { yield return Strip("mirel-tidecall", 1, 1); Assert.Pass(); }

        // Sola Brightstep, Sun pick 1 (frenzy)
        [UnityTest] public IEnumerator Sola() { yield return Strip("sola-brightstep", 3, 1); Assert.Pass(); }

        // Thorne Mossback, Leaf pick 1 (shield)
        [UnityTest] public IEnumerator Thorne() { yield return Strip("thorne-mossback", 2, 1); Assert.Pass(); }

        // Wren Gloamweaver, Dusk pick 1 (ban)
        [UnityTest] public IEnumerator Wren() { yield return Strip("wren-gloamweaver", 4, 1); Assert.Pass(); }
    }
}
