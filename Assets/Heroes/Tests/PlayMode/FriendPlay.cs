using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The Missing Friend on the real screen: the cage, every crack, the hero stepping out, and the level on the third path. Stills go to _run/fx/friend-*.png.</summary>
    [Category("Hunt")]
    public class FriendPlay
    {
        static Game G => FxCapture.Game.Game;
        const string Lab = "friend,heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,wounded,counter,roots,icewall,lure,curtain,fuselink,quickchain";
        [TearDown] public void Cleanup() { SettingsStore.ClearSavedPlayerSettings(); Time.captureFramerate = 60; FightLayout.SetRows(5); }
        static IEnumerator Settle() { for (int i = 0; i < 1500 && !G.over && !Rules.CanSwap(G); i++) yield return null; }
        static bool Shown(string text) => Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Any(t => t.isActiveAndEnabled && t.text.Contains(text));

        [UnityTest]
        public IEnumerator TheCageBreaksBarByBarAndTheHeroStepsOut()
        {
            foreach (int seed in new[] { 7, 5 })
            {
                string shot = "friend-" + seed; yield return FxCapture.Load(seed, 2, Lab, new[] { 1, 1, 1, 1, 1 }); G.boss.Hp = G.boss.Max = 1e7; foreach (var h in G.team) if (!h.Bench) h.Max = h.Hp = 1e5;
                int slot = G.friend; var who = G.team[slot]; Assert.GreaterOrEqual(slot, 0); yield return Settle(); yield return FxCapture.Frames(40); FxCapture.Shot(shot + "-start"); Assert.IsTrue(Shown("In the cage")); Assert.IsNull(FxCapture.Game.PieceFace(slot));
                for (int hit = 1; hit <= Data.CageHits; hit++)
                {
                    int at = Rules.CageCell(G); Assert.GreaterOrEqual(at, 0); Assert.AreEqual(Data.CageHits - hit + 1, G.piece[at].N); if (hit == Data.CageHits) who.Max = who.Hp > 0 ? who.Max : 500;
                    G.res = new Res { T = 0, Chain = 0, Swap = false, Pops = new List<Pop> { new Pop { Kind = 1, At = at / 5 * 5 + (at + 1) % 5 } } };   // a row and a column go, the row through the cage
                    for (int i = 0; i < 60 && G.friend >= 0 && (Rules.CageCell(G) < 0 || G.piece[Rules.CageCell(G)].N > Data.CageHits - hit); i++) yield return null;
                    yield return FxCapture.Frames(5); FxCapture.Shot(shot + "-hit" + hit); if (hit == Data.CageHits) break; yield return Settle(); yield return FxCapture.Frames(30); if (Rules.CageCell(G) < 0) break; if (G.piece[Rules.CageCell(G)].N != Data.CageHits - hit) hit = Data.CageHits - G.piece[Rules.CageCell(G)].N; FxCapture.Shot(shot + "-after" + hit);
                }
                Assert.AreEqual(-1, G.friend); for (int f = 0; f < 4; f++) { yield return FxCapture.Frames(10); FxCapture.Shot(shot + "-out" + f); } yield return FxCapture.Frames(25); FxCapture.Shot(shot + "-free"); Assert.IsFalse(who.Bench); yield return FxCapture.Frames(40); FxCapture.Shot(shot + "-free2");
                for (int i = 0; i < 1200 && who.Fires == 0; i++) yield return null; Assert.GreaterOrEqual(who.Fires, 1, "they attack at once"); yield return Settle(); yield return FxCapture.Frames(90); Assert.IsFalse(Shown("In the cage")); FxCapture.Shot(shot + "-end");
            }
        }

        [UnityTest]
        public IEnumerator TheLevelStandsOnTheThirdPath()
        {
            HeroesApp.OpenForTests = false; HeroesApp app = null; const int At = JourneyData.SpecialFrom + 2;
            try
            {
                yield return ChapterFlow.Open(a => app = a); ChapterShots.Win(app, 25); app.OpenChapter(At); yield return FxCapture.Frames(6); FxCapture.Shot("friend-level-page"); yield return ChapterShots.Shape(1080, 2700, "friend-level-narrow"); yield return ChapterShots.Shape(1500, 2400, "friend-level-wide");
                app.StartChapterFight(At, false); yield return FxCapture.Frames(90); Assert.GreaterOrEqual(app.Host.Game.friend, 0); FxCapture.Shot("friend-level-fight"); yield return FxCapture.Frames(150); FxCapture.Shot("friend-level-coach");
                yield return ChapterFlow.PlayOut(app, false); FxCapture.Shot("friend-level-lost");
            }
            finally { HeroesApp.OpenForTests = true; }
        }
    }
}
