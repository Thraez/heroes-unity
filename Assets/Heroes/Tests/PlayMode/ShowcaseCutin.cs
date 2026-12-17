using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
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
                h.Name = d.Name; h.Pick = pick; h.R = d.R; h.Sp = d.Sp.Clone(); Abil2Kit.RefreshRow();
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

        // ---- cut8: every hero's whole band, full effects, at fixed story times (cut8_slug_010 is story 0.10). 0.16 is the peak of the eye glint
        static readonly float[] Story = { 0.10f, 0.16f, 0.25f, 0.45f, 0.60f, 0.66f, 0.75f };
        static readonly (string slug, int slot, int pick)[] Five =
        {
            ("vessa-coalheart", 0, 1), ("mirel-tidecall", 1, 1), ("thorne-mossback", 2, 1), ("sola-brightstep", 3, 1), ("wren-gloamweaver", 4, 1),
        };

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        [UnityTest, Category("BriskCasts")]
        public IEnumerator BriskCastsKeepEachHerosFirstQueuedCastFull()
        {
            var store = SettingsStore.I;
            bool old = store.GetBool(HeroesSettings.BriskCasts);
            try
            {
                Assert.IsTrue(store.SetBool(HeroesSettings.BriskCasts, true));
                yield return FxCapture.Load(seed: 11, boss: 0, team: Team(0, 1));
                CutsceneDirector.FastOverride = false;
                var g = FxCapture.Game.Game;

                // Fill the queue with two different heroes. Step owns their cast starts and their actual hits.
                g.queue.Add(0);
                g.queue.Add(2);
                yield return ObserveCast(0, true);
                yield return ObserveCast(2, true);

                g.queue.Add(0);
                yield return ObserveCast(0, false);
                Assert.AreEqual(2, g.team[0].Fires);
                Assert.AreEqual(1, g.team[2].Fires);

                // A restart creates new heroes and their first cast gets the full reveal again.
                yield return FxCapture.Load(seed: 11, boss: 0, team: Team(0, 1));
                CutsceneDirector.FastOverride = false;
                FxCapture.Game.Game.queue.Add(0);
                yield return ObserveCast(0, true);
            }
            finally { store.SetBool(HeroesSettings.BriskCasts, old); }
        }

        [UnityTest, Category("BriskCasts")]
        public IEnumerator ShortCutscenesStillUsesFastForTheFirstCast()
        {
            var store = SettingsStore.I;
            bool old = store.GetBool(HeroesSettings.BriskCasts);
            bool oldShort = store.GetBool(HeroesSettings.FastFx);
            try
            {
                Assert.IsTrue(store.SetBool(HeroesSettings.BriskCasts, true));
                Assert.IsTrue(store.SetBool(HeroesSettings.FastFx, true));
                yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: Team(0, 1));
                CutsceneDirector.FastOverride = null;
                yield return FxShowcase.Fire(0);
                yield return ObserveCast(0, false);
            }
            finally
            {
                store.SetBool(HeroesSettings.BriskCasts, old);
                store.SetBool(HeroesSettings.FastFx, oldShort);
            }
        }

        static IEnumerator ObserveCast(int slot, bool full)
        {
            var hg = FxCapture.Game;
            var g = hg.Game;
            for (int i = 0; g.cine == null && i < 10; i++) yield return null;
            Assert.IsNotNull(g.cine, "the cast never started");
            Assert.AreEqual(slot, g.cine.Slot, "the queued casts fired out of order");
            var cast = g.cine;
            bool sawShot = false;
            int frames = 0, hitAt = -1;
            while (g.cine == cast && frames < 190)
            {
                var shot = hg.Director.Cine.Shot;
                if (!sawShot && shot != null && shot.id == cast.Id)
                {
                    Assert.AreEqual(full, shot.full, "incorrect cutscene pacing for hero in slot " + slot);
                    sawShot = true;
                }
                if (hitAt < 0 && cast.Hit) hitAt = frames;
                frames++;
                yield return null;
            }
            Assert.IsTrue(sawShot);
            Assert.That(hitAt / 60f, Is.EqualTo(full ? 1.8f : 0.9f).Within(0.1f), "hit timing");
            Assert.That(frames / 60f, Is.EqualTo(full ? 2.4f : 1.2f).Within(0.1f), "cast duration");
        }

        // calm is set on the stage's runtime copy of the feel, which the next Load makes again
        // what went wrong is kept and reported at the end, so one bad hero does not cost the others their shots
        static readonly System.Collections.Generic.List<string> wrong = new System.Collections.Generic.List<string>();
        static void Check(bool ok, string what) { if (!ok) wrong.Add(what); }
        static void Report() { var all = string.Join("\n", wrong); wrong.Clear(); Assert.IsEmpty(all); }

        static IEnumerator Cut8(string slug, int slot, int pick, string prefix = "cut8_", bool fast = false, bool calm = false)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: Team(slot, pick));
            CutsceneDirector.FastOverride = fast; FxStage.I.feel.reducedMotion = calm;
            yield return FxCapture.Frames(30);
            if (pick > 2)
            {
                var h = FxCapture.Game.Game.team[slot]; var d = Data.Heroes[slot][pick];
                h.Name = d.Name; h.Pick = pick; h.R = d.R; h.Sp = d.Sp.Clone(); Abil2Kit.RefreshRow();
            }
            Check(slug == HeroArtLibrary.Slug(FxCapture.Game.Game.team[slot].Name), slug + ": wrong hero in slot " + slot);
            yield return FxShowcase.Fire(slot);
            var cine = FxCapture.Game.Director.Cine; int next = 0, guard = 0;
            while (next < Story.Length && guard++ < 600)
            {
                var s = cine.Shot;
                if (s != null && s.t >= Story[next])
                {
                    if (next == 0)
                    {
                        Check(s.full == !fast, slug + ": wrong cutscene mode");
                        Check(s.figure != null, slug + ": no hero in the band, only a letter");
                    }
                    FxCapture.Shot(prefix + slug + "_" + UnityEngine.Mathf.RoundToInt(Story[next] * 100f).ToString("000"));
                    next++;
                }
                yield return null;
            }
            Check(next == Story.Length, slug + ": the cutscene ended before every shot was taken");
        }

        [UnityTest, Timeout(600000)] public IEnumerator Cut8EveryHero()
        {
            wrong.Clear();
            foreach (var h in Five) yield return Cut8(h.slug, h.slot, h.pick);
            foreach (var h in Later) yield return Cut8(h.slug, h.slot, h.pick);
            Report();
        }

        // The hit of the twelve later heroes: cut8_slug_hit_045, _060, _076, _090, _105. The team is hurt and one hero is down,
        // so Brann has someone to raise, Pell and Moss someone to help, and Ione more than one cut.
        [UnityTest, Timeout(900000)] public IEnumerator Cut8HitEveryLater()
        {
            foreach (var h in Later)
            {
                yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: Team(h.slot, h.pick));
                CutsceneDirector.FastOverride = false;
                yield return FxCapture.Frames(30);
                var team = FxCapture.Game.Game.team;
                if (h.pick > 2)
                {
                    var t = team[h.slot]; var d = Data.Heroes[h.slot][h.pick];
                    t.Name = d.Name; t.Pick = h.pick; t.R = d.R; t.Sp = d.Sp.Clone(); t.Passive = d.Passive;
                    Abil2Kit.RefreshRow();
                }
                for (int i = 0; i < team.Length; i++) if (i != h.slot) team[i].Hp = System.Math.Round(team[i].Max * 0.5);
                if (h.slug == "brann-ashward") team[2].Hp = 0;
                yield return FxCapture.Frames(5);
                yield return FxShowcase.Fire(h.slot);
                yield return Abil2Kit.HitShots(h.slug);
            }
            Assert.Pass();
        }

        // The two settings, on the five heroes with their own band art: cut8fast_ and cut8calm_.
        [UnityTest, Timeout(600000)] public IEnumerator Cut8FastAndReduced()
        {
            wrong.Clear();
            foreach (var h in Five) yield return Cut8(h.slug, h.slot, h.pick, "cut8fast_", fast: true);
            foreach (var h in Five) yield return Cut8(h.slug, h.slot, h.pick, "cut8calm_", calm: true);
            Report();
        }

        [UnityTest] public IEnumerator LaterHeroes()
        {
            foreach (var h in Later) yield return Strip(h.slug, h.slot, h.pick);
            Assert.Pass();
        }
    }
}
