using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Boards of four and six rows on the real screen (docs/board-sizes.md): every boss charges his big attack, and a few moves are played. Stills go to _run/fx/rows-*.png.</summary>
    [Category("Hunt")]
    public class RowsPlay
    {
        static Game G => FxCapture.Game.Game;
        const string Lab = "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,wounded,counter,roots,icewall,lure,curtain,fuselink,quickchain,";
        [TearDown] public void Cleanup() { SettingsStore.ClearSavedPlayerSettings(); Time.captureFramerate = 60; FightLayout.SetRows(5); }

        static bool Play()
        {
            for (int a = G.gems.Length - 1; a >= 0; a--) foreach (int b in new[] { a - 1, a - 5 }) if (b >= 0 && Rules.GemAdj(a, b) && Rules.SwapGems(G, a, b)) return true;
            return false;
        }
        static IEnumerator Settle() { for (int i = 0; i < 1500 && !G.over && !Rules.CanSwap(G); i++) yield return null; }

        [UnityTest]
        public IEnumerator EveryBossOnFourAndSixRows()
        {
            foreach (int rows in new[] { 6, 4 }) for (int boss = 0; boss < Data.Bosses.Length; boss++)
            {
                string shot = "rows-" + rows + "-" + boss; yield return FxCapture.Load(7, boss, Lab + (rows == 6 ? "sixrows" : "fourrows"), new[] { 1, 1, 1, 1, 1 });
                Assert.AreEqual(rows, G.GR); Assert.AreEqual(rows * 5, FightLayout.Cells); G.boss.Hp = G.boss.Max = 1e7; foreach (var h in G.team) h.Max = h.Hp = 1e5;
                float foot = HeroesFx.Cell(FightLayout.LowRow).y - FightLayout.RowStep / 2; Assert.Greater(foot, 10, "above the foot of the screen"); Assert.Less(FightLayout.BoardTop - HeroesFx.Cell(0).y, 101); Assert.AreEqual(rows * 5, Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Count(r => r.name.StartsWith("Cell") && r.parent != null && r.parent.name == "BoardClip"));
                yield return Settle();
                var b = G.boss; b.N = b.NN = 2; b.Kind = "strike"; b.Alt = null; b.Frost = null; b.Timer = 1; b.Target = 1; G.pendTick = 1; yield return FxCapture.Frames(130); yield return Settle();
                Assert.AreEqual("mega", G.boss.Kind); FxCapture.Shot(shot + "-mega"); yield return null;
                for (int m = 0; m < 2; m++) { Assert.IsTrue(Play()); yield return FxCapture.Frames(22); if (m == 0) FxCapture.Shot(shot + "-move"); yield return Settle(); }
                foreach (var h in G.team) if (!h.Queued && h.Hp > 0) { h.Queued = true; G.queue.Add(h.Slot); }   // every ability over this board
                for (int i = 0; i < 5; i++) { yield return FxCapture.Frames(60); if (boss == 0) FxCapture.Shot(shot + "-cast" + i); }
                yield return Settle(); G.boss.Timer = 1; G.pendTick = 1; yield return FxCapture.Frames(60); FxCapture.Shot(shot + "-hit"); yield return FxCapture.Frames(60);
            }
            yield return FxCapture.Load(7, 0, Lab, new[] { 1, 1, 1, 1, 1 }); Assert.AreEqual(5, FightLayout.Rows); FxCapture.Shot("rows-5-after");
        }

        [UnityTest]
        public IEnumerator TheSpecialLevelsStandBesideThePath()
        {
            HeroesApp.OpenForTests = false; HeroesApp app = null;
            try
            {
                yield return ChapterFlow.Open(a => app = a); app.OpenChapter(JourneyData.SpecialFrom); yield return FxCapture.Frames(4); Assert.IsFalse(app.ChapterPage.FightButton.Interactable); FxCapture.Shot("special-1-locked");
                ChapterShots.Win(app, 5); app.StartChapterFight(5, false); yield return FxCapture.Frames(5); yield return ChapterFlow.PlayOut(app, true); FxCapture.Shot("special-0-opened"); Assert.IsTrue(app.Frame.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text.Contains("The Narrow Pass is open too"))); app.OpenChapter(); yield return FxCapture.Frames(4); FxCapture.Shot("special-2-open"); ChapterFlow.Press(app, "Face" + JourneyData.SpecialFrom); yield return FxCapture.Frames(4); FxCapture.Shot("special-3-picked");
                yield return ChapterShots.Shape(1080, 2700, "special-3-picked-narrow"); yield return ChapterShots.Shape(1500, 2400, "special-3-picked-wide");
                app.StartChapterFight(JourneyData.SpecialFrom, false); yield return FxCapture.Frames(40); Assert.AreEqual(4, app.Host.Game.GR); FxCapture.Shot("special-4-fight"); yield return ChapterFlow.PlayOut(app, true); FxCapture.Shot("special-5-won");
                Assert.IsTrue(app.Progress.Of(JourneyData.SpecialFrom).Won); ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(6); Assert.IsTrue(app.ChapterPage.Visible); Assert.AreEqual(6, app.ChapterPage.Picked); FxCapture.Shot("special-6-back");
                ChapterShots.Win(app, 16); app.OpenChapter(JourneyData.SpecialFrom + 1); yield return FxCapture.Frames(4); FxCapture.Shot("special-7-flood"); app.StartChapterFight(JourneyData.SpecialFrom + 1, false); yield return FxCapture.Frames(40); Assert.AreEqual(6, app.Host.Game.GR);
                yield return ChapterFlow.PlayOut(app, false); FxCapture.Shot("special-8-lost");
            }
            finally { HeroesApp.OpenForTests = true; }
        }
    }
}
