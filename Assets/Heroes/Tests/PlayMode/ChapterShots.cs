using System;
using System.Collections;
using System.IO;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Pictures of the first chapter, _run/fx/chapter-*.png: the path in its states and on other screen shapes, the
    /// moment each fight shows its new thing, and every kind of result.</summary>
    [Category("ChapterShots")]
    public class ChapterShots
    {
        [TearDown] public void Clean() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        // won with these stars, the first hero of each choice taken, and every new hero met
        internal static void Win(HeroesApp app, int upTo) { var p = app.Progress; for (int i = 0; i < upTo; i++) { p.Record(i, true, new[] { 3, 2, 3, 1, 3, 2, 3, 2, 1, 2 }[i % 10], 17 + i, false); Settle(app); } }
        internal static void Settle(HeroesApp app) { var p = app.Progress; if (p.Owned.PendingFight >= 0) p.Choose(p.Owned.Pending[0]); foreach (var s in p.Unmet) p.Meet(s); }

        // The page on a screen of another shape: the canvas measures against a target of that size.
        internal static IEnumerator Shape(int w, int h, string name)
        {
            var cam = Camera.main; var old = cam.targetTexture; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; yield return FxCapture.Frames(4); cam.Render();
            var was = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = was;
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "../_run/fx/" + name + ".png")), tex.EncodeToPNG());
            cam.targetTexture = old; UnityEngine.Object.Destroy(tex); rt.Release(); yield return FxCapture.Frames(4);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ThePath()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); FxCapture.Shot("chapter-00-menu");
            app.OpenChapter(); yield return FxCapture.Frames(4); FxCapture.Shot("chapter-01-first-start");
            app.PickChapterFight(9); yield return FxCapture.Frames(4); FxCapture.Shot("chapter-02-hard-before-it-opens");
            Win(app, 3); app.Progress.Record(3, false, 0, 30, false); app.Progress.Record(3, false, 0, 30, false); app.Progress.Record(3, true, 2, 20, true);
            app.Progress.Record(4, true, 3, 16, false); Settle(app); app.OpenChapter(); yield return FxCapture.Frames(4); FxCapture.Shot("chapter-03-halfway");
            yield return Shape(1080, 2700, "chapter-03b-narrow"); yield return Shape(1500, 2400, "chapter-03c-wide");
            app.Progress.Record(5, false, 0, 30, false); app.Progress.Record(5, false, 0, 30, false); app.OpenChapter(); yield return FxCapture.Frames(4); FxCapture.Shot("chapter-04-easier-offered");
            app.PlayChapter(5); yield return FxCapture.Frames(4); FxCapture.Shot("chapter-05-team");
            Win(app, 9); app.OpenChapter(); yield return FxCapture.Frames(4); FxCapture.Shot("chapter-06-last-is-next");
            app.OpenChapter(); app.PlayChapter(9); yield return FxCapture.Frames(4); FxCapture.Shot("chapter-07-hard-team");
            Win(app, 10); app.OpenChapter(); yield return FxCapture.Frames(4); FxCapture.Shot("chapter-08-finished");
            app.OpenSettings(); yield return FxCapture.Frames(4); FxCapture.Shot("chapter-09-settings");
        }

        /// <summary>Plays each fight until its line shows, and takes the picture with the line and the ring up.</summary>
        [UnityTest, Timeout(1500000)] public IEnumerator FirstMoments() => Moments(0);
        [UnityTest, Timeout(1500000)] public IEnumerator SecondMoments() => Moments(1);

        static IEnumerator Moments(int chapter)
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var hg = FxCapture.Game; var fights = JourneyData.I.chapters[chapter].fights; int from = JourneyData.I.FirstOf(chapter); string late = "";
            for (int n = 0; n < fights.Count; n++)
            {
                Win(app, from + n); app.StartChapterFight(from + n, false); yield return FxCapture.Frames(40);
                var g = app.Host.Game; var rnd = new System.Random(3); string name = "chapter-" + (chapter + 1) + n + "-" + fights[n].id; int moves = -1, calm = 0;
                for (int f = 0; f < 15000 && !g.over && fights[n].point != ""; f++)
                {
                    if (app.Coach.LessonShowing) { moves = g.made; break; }
                    yield return null; calm = app.Host.Busy || !app.Host.Settled ? 0 : calm + 1;
                    if (app.Coach.LessonShowing || app.Coach.LessonLine != null && calm < 110) continue;   // a player who looks first: the line gets its time to come
                    if (hg.Busy || BossStage.InFlight != null || !Rules.BoardFree(g) || !Rules.CanSwap(g)) continue;
                    if (g.made > 45) break;
                    g.boss.Hp = Math.Max(g.boss.Hp, g.boss.Max * 0.5); foreach (var h in g.team) h.Hp = fights[n].point == "hurt" ? Math.Max(h.Hp, h.Max * 0.5) : h.Max;    // only the wait for the thing matters here
                    Soak.Move(hg, g, rnd);
                }
                yield return FxCapture.Frames(20); FxCapture.Shot(name);
                if (fights[n].point != "" && moves < 0) late += fights[n].id + " "; Debug.Log("[Chapter] " + fights[n].id + " showed its line after " + moves + " moves");
                app.OpenPause(); yield return FxCapture.Frames(3); if (n == 0 || n == 6) FxCapture.Shot(name + "-pause"); app.Resume();
                if (n == 6) { app.OpenBossInfo(); yield return FxCapture.Frames(3); FxCapture.Shot(name + "-boss"); app.CloseBossInfo(); }
            }
            Assert.AreEqual("", late, "these fights never showed their line");
        }

        [UnityTest, Timeout(1500000)]
        public IEnumerator Results()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a);
            app.StartChapterFight(0, false); yield return ChapterFlow.PlayOut(app, true); FxCapture.Shot("chapter-30-win-next");
            app.StartChapterFight(1, false); yield return ChapterFlow.PlayOut(app, false); FxCapture.Shot("chapter-31-first-loss");
            app.StartChapterFight(1, false); yield return ChapterFlow.PlayOut(app, false); FxCapture.Shot("chapter-32-easier-offered");
            app.RetryEasier(); yield return ChapterFlow.PlayOut(app, true); FxCapture.Shot("chapter-33-won-on-easier");
            Win(app, 8); app.StartChapterFight(8, false); yield return ChapterFlow.PlayOut(app, true); FxCapture.Shot("chapter-34-next-is-hard");
            app.StartChapterFight(9, false); yield return ChapterFlow.PlayOut(app, false); app.StartChapterFight(9, false); yield return ChapterFlow.PlayOut(app, false); FxCapture.Shot("chapter-35-hard-easier");
            app.StartChapterFight(9, false); yield return ChapterFlow.PlayOut(app, true); FxCapture.Shot("chapter-36-last-won");
            int end = app.Journey.Count - 1; Win(app, end); app.StartChapterFight(end, false); yield return ChapterFlow.PlayOut(app, true); FxCapture.Shot("chapter-37-journey-won");
        }
    }
}
