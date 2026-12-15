using System.Collections;
using Heroes.Logic;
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
        // Two frames per hero: the eyes with the name settled, then the painted plate. The band's motion is the same for
        // everyone, so only Vessa gets the whole strip.
        static readonly float[] At = { 0.25f, 0.5f };
        static readonly float[] Whole = { 0.03f, 0.1f, 0.17f, 0.25f, 0.32f, 0.5f };

        static int[] Team(int slot, int pick) { var t = new[] { 1, 1, 1, 1, 1 }; t[slot] = pick; return t; }

        static IEnumerator Strip(string slug, int slot, int pick, float[] at = null)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: Team(slot, pick));
            yield return FxCapture.Frames(30);
            // NewGame clamps picks to 0..2, so a fourth pick (Quill, Orrin) is patched onto the slot's hero before firing
            if (pick > 2)
            {
                var h = FxCapture.Game.Game.team[slot]; var d = Data.Heroes[slot][pick];
                h.Name = d.Name; h.Pick = pick; h.R = d.R; h.Sp = d.Sp.Clone();
            }
            yield return FxShowcase.Fire(slot);
            int frame = 0;
            foreach (float t in at ?? At)
            {
                int f = UnityEngine.Mathf.RoundToInt(t * 60f);
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot("cutin_" + slug + "_t" + UnityEngine.Mathf.RoundToInt(t * 1000f).ToString("000"));
            }
        }

        // Vessa Coalheart, Ember pick 1 (nuke)
        [UnityTest] public IEnumerator Vessa() { yield return Strip("vessa-coalheart", 0, 1, Whole); Assert.Pass(); }

        // Mirel Tidecall, Tide pick 1 (healx)
        [UnityTest] public IEnumerator Mirel() { yield return Strip("mirel-tidecall", 1, 1); Assert.Pass(); }

        // Sola Brightstep, Sun pick 1 (frenzy)
        [UnityTest] public IEnumerator Sola() { yield return Strip("sola-brightstep", 3, 1); Assert.Pass(); }

        // Thorne Mossback, Leaf pick 1 (shield)
        [UnityTest] public IEnumerator Thorne() { yield return Strip("thorne-mossback", 2, 1); Assert.Pass(); }

        // Wren Gloamweaver, Dusk pick 1 (ban)
        [UnityTest] public IEnumerator Wren() { yield return Strip("wren-gloamweaver", 4, 1); Assert.Pass(); }

        // Heroes whose bands were painted on 15 Dec: slot, then pick within the colour.
        static readonly (string slug, int slot, int pick)[] Later =
        {
            ("pyra-flint", 0, 0), ("brann-ashward", 0, 2), ("pell-shoreling", 1, 0), ("oska-deepfang", 1, 2),
            ("moss-tender", 2, 0), ("lio-briarshot", 2, 2), ("dawn-kestrel", 3, 0), ("garro-sunhammer", 3, 2),
            ("vey-duskling", 4, 0), ("ione-duskward", 4, 2),
            ("orrin-stonevow", 3, 3), ("quill-marrow", 4, 3),
        };

        [UnityTest] public IEnumerator LaterHeroes()
        {
            foreach (var h in Later) yield return Strip(h.slug, h.slot, h.pick);
            Assert.Pass();
        }
    }
}
