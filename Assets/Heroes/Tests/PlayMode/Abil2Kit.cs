using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Shared steps of the Abilities2 capture tests (the second set of ability kinds, docs/abilities-new.md).
    /// Each test pins its kind on a copy of the hero's ability, so it passes whether or not the hero's data asset has
    /// been switched to the new kind yet. PNGs ab2_* go to _run/fx/. FxCapture runs at 60 fps.
    /// </summary>
    public static class Abil2Kit
    {
        public static CutsceneDirector Cine => FxCapture.Game.Director.Cine;

        /// <summary>Loads a fight, pins <paramref name="kind"/> (and, when given, pow) on the hero in <paramref name="slot"/> and sets the cutscene mode.</summary>
        public static IEnumerator Setup(string kind, int slot, int[] team, bool fast, int seed = 11, double pow = double.NaN, string lab = "tapfire")
        {
            yield return FxCapture.Load(seed: seed, boss: 0, lab: lab, team: team);
            CutsceneDirector.FastOverride = fast;
            Pin(slot, kind, pow);
            yield return FxCapture.Frames(30);
        }

        /// <summary>Gives the hero in a slot its own copy of its ability with this kind, leaving the shared data alone.</summary>
        public static void Pin(int slot, string kind, double pow = double.NaN)
        {
            var h = FxCapture.Game.Game.team[slot];
            h.Sp = h.Sp.Clone(); h.Sp.Kind = kind;
            if (!double.IsNaN(pow)) h.Sp.Pow = pow;
        }

        /// <summary>
        /// Call after a test put another hero's name on a slot of the team (NewGame clamps picks to 0..2): the row of figures
        /// follows the team only when a fight starts, so without this the shots show the old hero in the row.
        /// </summary>
        public static void RefreshRow()
        {
            var m = typeof(HeroesGame).GetMethod("RefreshPortraits", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            Assert.IsNotNull(m, "HeroesGame.RefreshPortraits has gone: the patched heroes would show the wrong figure in the row");
            m.Invoke(FxCapture.Game, null);
        }

        public static IEnumerator UntilT(float t)
        {
            int n = 0;
            while ((Cine.Shot == null || Cine.Shot.t < t) && n < 900) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the shot ended before t " + t);
        }

        public static IEnumerator UntilImpact()
        {
            int n = 0;
            while ((Cine.Shot == null || !Cine.Shot.impacted) && n < 900) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the shot never reached its impact");
        }

        /// <summary>The story times of the full-length hit shots: the wind-up, the swing, the leaving, the flight, the hit and the result.</summary>
        static readonly float[] HitStory = { 0.45f, 0.60f, 0.66f, 0.76f, 0.90f, 1.05f };

        /// <summary>
        /// Full-length shots of the running cutscene, cut8_&lt;slug&gt;_hit_045, _060, _066, _076, _090 and _105 (story time times 100).
        /// Call it right after FxShowcase.Fire with Fast effects off. 090 is the first frame of the hit.
        /// </summary>
        public static IEnumerator HitShots(string slug)
        {
            int next = 0;
            for (int guard = 0; next < HitStory.Length && guard < 900; guard++)
            {
                var s = Cine.Shot;
                if (s != null && s.t >= HitStory[next])
                {
                    if (next == 0) { Assert.IsTrue(s.full, slug + ": not the full-length cutscene"); Assert.IsNotNull(s.figure, slug + ": no figure in the band"); }
                    if (HitStory[next] >= 0.9f) Assert.IsTrue(s.impacted, slug + ": story 0.90 came without the hit");
                    FxCapture.Shot("cut8_" + slug + "_hit_" + UnityEngine.Mathf.RoundToInt(HitStory[next] * 100).ToString("000"));
                    next++;
                }
                yield return null;
            }
            Assert.AreEqual(HitStory.Length, next, slug + ": the cutscene ended before every shot was taken");
        }

        /// <summary>Frames counted from the frame this is called on (the impact frame, when called right after UntilImpact).</summary>
        public static IEnumerator Shots(params (int frame, string name)[] at)
        {
            int f = 0;
            foreach (var (frame, name) in at)
            {
                while (f < frame) { f++; yield return null; }
                FxCapture.Shot(name);
            }
        }
    }
}
