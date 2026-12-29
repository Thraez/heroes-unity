using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The Heroes page and the page of one hero through their real buttons. Pictures go to _run/fx/heroes-*.png; look at them.</summary>
    public class HeroesPageShots
    {
        [SetUp] public void Own() { HeroesApp.OpenForTests = false; }
        [TearDown] public void Clean() { HeroesApp.OpenForTests = true; MenuMotion.ForceInTests = false; SettingsStore.ClearSavedPlayerSettings(); }

        static IEnumerator Three(string name) { FxCapture.Shot(name); yield return ChapterShots.Shape(1080, 2700, name + "-narrow"); yield return ChapterShots.Shape(1500, 2400, name + "-wide"); }
        static string[] Words(MenuScreen page) => page.Root.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text).ToArray();
        static string Card(HeroesApp app, string slug) => string.Join("|", app.HeroesPage.Root.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == "Card-" + slug).GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text));
        static bool Usable(HeroesApp app, string name) => app.Frame.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b => b.name == name && b.IsInteractable());

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator EveryHeroWonOrToCome()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var p = app.Progress; int all = Enumerable.Range(0, 5).Sum(c => Data.Offered(c));
            app.OpenChapter(); yield return FxCapture.Frames(3); ChapterFlow.Press(app, "ChapterHeroes"); yield return FxCapture.Frames(4); Assert.IsTrue(app.HeroesPage.Visible); yield return Three("heroes-01-new");
            Assert.AreEqual(all, app.HeroesPage.Root.GetComponentsInChildren<UnityEngine.UI.Button>().Count(b => b.name.StartsWith("Card-"))); StringAssert.Contains("You have 5 of " + all + ".", string.Join("|", Words(app.HeroesPage)));
            StringAssert.Contains("Choice after fight 5 of chapter 1", Card(app, "vessa-coalheart")); StringAssert.Contains("Win fight 8 of chapter 1", Card(app, "sola-brightstep")); StringAssert.Contains("28 stars,\nyou have 0", Card(app, "brann-ashward")); StringAssert.Contains("Stoke", Card(app, "pyra-flint"));

            // Back closes this page only
            app.Back(); yield return FxCapture.Frames(2); Assert.IsFalse(app.HeroesPage.Visible); Assert.IsTrue(app.ChapterPage.Visible);

            ChapterShots.Win(app, 7); app.OpenChapter(); yield return FxCapture.Frames(3); FxCapture.Shot("heroes-02-journey-button"); app.OpenHeroes(); yield return FxCapture.Frames(4); yield return Three("heroes-03-halfway");
            var won = p.Owned.Won[0]; StringAssert.DoesNotContain("chapter", Card(app, won)); StringAssert.Contains("28 stars,\nyou have " + p.Stars, Card(app, "brann-ashward"));

            // one still to come: the painting and all the words, how they join, and no way to pick them
            ChapterFlow.Press(app, "Card-sola-brightstep"); yield return FxCapture.Frames(4); Assert.AreEqual("sola-brightstep", app.HeroPage.Hero); CollectionAssert.Contains(Words(app.HeroPage), "Win fight 8 of chapter 1"); Assert.IsFalse(ChapterFlow.Has(app, "HeroTeam")); yield return Three("heroes-04-to-come");
            // the longest words of all heroes must not reach the buttons or the name of the page
            foreach (var h in HeroesScreen.Order()) { app.OpenHero(h.c, h.i); yield return FxCapture.Frames(2); FxCapture.Shot("heroes-all-" + app.HeroPage.Hero);
                var words = new Vector3[4]; ((RectTransform)app.HeroPage.Root.Find("Words")).GetWorldCorners(words); var foot = new Vector3[4]; ((RectTransform)app.HeroPage.Root.Find("Foot")).GetWorldCorners(foot); Assert.GreaterOrEqual(words[0].y, foot[1].y, app.HeroPage.Hero); }
            app.Back(); yield return FxCapture.Frames(2); Assert.IsFalse(app.HeroPage.Visible); Assert.IsTrue(app.HeroesPage.Visible, "one step at a time");

            // a won one goes into the Free play team, and the journey's own team stays
            ChapterFlow.Press(app, "Card-" + won); yield return FxCapture.Frames(4); yield return Three("heroes-05-won"); Assert.IsTrue(Ownership.Find(won, out int col, out int pick)); var journey = p.Team; app.PickTeam[col] = 0; app.OpenHero(col, pick);
            ChapterFlow.Press(app, "HeroTeam"); yield return FxCapture.Frames(3); Assert.AreEqual(pick, app.PickTeam[col]); Assert.IsFalse(Usable(app, "HeroTeam"), "already there"); CollectionAssert.AreEqual(journey, p.Team); FxCapture.Shot("heroes-06-on-team");

            // arrows and a swipe turn to the neighbours, round the end
            var order = HeroesScreen.Order(); string Slug(int n) => HeroArtLibrary.Slug(Data.Heroes[order[n].c][order[n].i].Name);
            app.OpenHero(order[0].c, order[0].i); ChapterFlow.Press(app, "HeroNext"); Assert.AreEqual(Slug(1), app.HeroPage.Hero); ChapterFlow.Press(app, "HeroPrev"); ChapterFlow.Press(app, "HeroPrev"); Assert.AreEqual(Slug(order.Count - 1), app.HeroPage.Hero);
            var swipe = app.HeroPage.Root.GetComponentInChildren<HeroSwipe>(); swipe.OnEndDrag(new PointerEventData(EventSystem.current) { pressPosition = new Vector2(Screen.width * 0.8f, 100), position = new Vector2(Screen.width * 0.4f, 120) }); Assert.AreEqual(Slug(0), app.HeroPage.Hero);
            swipe.OnEndDrag(new PointerEventData(EventSystem.current) { pressPosition = new Vector2(100, 100), position = new Vector2(105, 900) }); Assert.AreEqual(Slug(0), app.HeroPage.Hero, "an upright swipe turns nothing");

            // both pages let go of their pictures as they close
            app.Back(); app.Back(); yield return FxCapture.Frames(2); Assert.IsFalse(app.HeroesPage.Visible); Assert.IsFalse(app.HeroesPage.Root.GetComponentsInChildren<UnityEngine.UI.Image>(true).Any(i => i.name == "Picture" && i.sprite == HeroArtLibrary.HeroArt("Pyra Flint").bust)); Assert.IsFalse(app.HeroPage.Root.GetComponentsInChildren<UnityEngine.UI.Image>(true).Any(i => i.name == "Picture" && i.sprite != null));
        }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator FromFreePlayWithEverythingOpen()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); app.Store.SetBool(HeroesSettings.AllOpen, true); app.OpenBossSelect(); yield return FxCapture.Frames(4); yield return Three("heroes-10-free-play-button");
            ChapterFlow.Press(app, "FreeHeroes"); yield return FxCapture.Frames(4); StringAssert.DoesNotContain("chapter", string.Join("|", Words(app.HeroesPage))); yield return Three("heroes-11-all-open");
            app.OpenHero(2, 1); yield return FxCapture.Frames(4); Assert.IsTrue(ChapterFlow.Has(app, "HeroTeam")); yield return Three("heroes-12-choices");

            // the choices of a hero are the Lab's own, and the page shows the one picked
            ChapterFlow.Press(app, "HeroChoices"); yield return FxCapture.Frames(4); yield return Three("heroes-13-choices-open"); var name = Data.Heroes[2][1].Name; string id = AbilitySets.Variants(name)[0].id;
            app.HeroPage.Root.GetComponentsInChildren<TMPro.TMP_Text>().First(t => t.text == AbilitySets.Variants(name)[0].label).GetComponentInParent<UnityEngine.UI.Button>().onClick.Invoke(); yield return FxCapture.Frames(3); Assert.AreEqual(id, app.Store.GetString(HeroesSettings.AbilityKey(name))); FxCapture.Shot("heroes-14-choice-picked");
            app.Back(); Assert.IsTrue(app.HeroPage.Visible, "the sheet closes first"); yield return FxCapture.Frames(2); StringAssert.Contains("Living Wall", string.Join("|", Words(app.HeroPage)));

            // Reduced motion: a turn is there at once
            MenuMotion.ForceInTests = true; app.Store.SetBool(HeroesSettings.ReducedMotion, true); app.HeroPage.Turn(1); Assert.AreEqual(1, app.HeroPage.Root.Find("Words").GetComponent<CanvasGroup>().alpha, 0.001f);
            app.Store.SetBool(HeroesSettings.ReducedMotion, false); app.HeroPage.Turn(1); Assert.Less(app.HeroPage.Root.Find("Words").GetComponent<CanvasGroup>().alpha, 0.5f); yield return new WaitForSecondsRealtime(0.6f); Assert.AreEqual(1, app.HeroPage.Root.Find("Words").GetComponent<CanvasGroup>().alpha, 0.001f);
            app.Back(); app.Back(); Assert.IsTrue(app.BossSelect.Visible);
        }
    }
}
