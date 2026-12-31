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
    /// <summary>The Sealed Vault on the real screen: the marked squares, an hourglass, every lock, the door that opens and the one that shuts, and its place on the second path. Stills go to _run/fx/vault-*.png.</summary>
    [Category("Hunt")]
    public class VaultPlay
    {
        static Game G => FxCapture.Game.Game;
        const string Lab = "vault,heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,wounded,counter,roots,icewall,lure,curtain,fuselink,quickchain";
        [TearDown] public void Cleanup() { SettingsStore.ClearSavedPlayerSettings(); Time.captureFramerate = 60; FightLayout.SetRows(5); }
        static IEnumerator Settle() { for (int i = 0; i < 1500 && !G.over && !Rules.CanSwap(G); i++) yield return null; }
        static bool Shown(string text) => Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Any(t => t.isActiveAndEnabled && t.text.Contains(text));
        static void Rows(params int[] rows) { G.res = new Res { T = 0, Chain = 0, Swap = false, Pops = rows.Select(r => new Pop { Kind = 1, At = r * 5 + 2 }).ToList() }; }

        [UnityTest]
        public IEnumerator FiveLocksOpenAndThenTheDoor()
        {
            yield return FxCapture.Load(5, 0, Lab, new[] { 1, 1, 1, 1, 1 }); yield return Settle(); yield return FxCapture.Frames(60); FxCapture.Shot("vault-start");
            Assert.IsInstanceOf<Heroes.Presentation.Bosses.SealedVault>(FxCapture.Game.Director.Boss.View); Assert.IsTrue(Shown("/ 5 locks")); Assert.IsFalse(Shown("weak to")); Assert.IsTrue(Shown("The door shuts"));
            var v = G.vault; v.Area = new List<int> { 0, 1, 2, 5, 6, 7, 10, 11, 12 }; v.Glass = new List<int> { 20, 21, 22 }; yield return FxCapture.Frames(30); int t = G.boss.Timer;
            Rows(4); yield return FxCapture.Frames(8); FxCapture.Shot("vault-glass"); yield return FxCapture.Frames(14); FxCapture.Shot("vault-more"); yield return Settle(); Assert.GreaterOrEqual(v.Turned, 1); Assert.GreaterOrEqual(G.boss.Timer, t + 3);
            for (int lockN = 1; lockN <= 5 && !G.over; lockN++)
            {
                v.Got = lockN - 1; yield return FxCapture.Frames(40); FxCapture.Shot("vault-lock" + lockN + "-a"); G.res = new Res { T = 0, Chain = 0, Swap = false, Pops = new List<Pop> { new Pop { Kind = 6, N = 5 } } };
                yield return FxCapture.Frames(14); FxCapture.Shot("vault-lock" + lockN + "-b"); yield return FxCapture.Frames(16); FxCapture.Shot("vault-lock" + lockN + "-c"); if (lockN < 5) yield return Settle();
            }
            Assert.IsTrue(G.over && G.won); for (int f = 0; f < 9; f++) { yield return FxCapture.Frames(12); FxCapture.Shot("vault-open" + f); }
        }

        [UnityTest]
        public IEnumerator TheDoorShutsForGood()
        {
            yield return FxCapture.Load(5, 0, Lab, new[] { 1, 1, 1, 1, 1 }); yield return Settle(); G.vault.Got = 2; G.boss.Timer = 1; yield return FxCapture.Frames(50); FxCapture.Shot("vault-last"); G.pendTick = 1;
            for (int i = 0; i < 60 && !G.over; i++) yield return null; Assert.IsTrue(G.over && !G.won); for (int f = 0; f < 3; f++) { yield return FxCapture.Frames(14); FxCapture.Shot("vault-shut" + f); }
        }

        [UnityTest]
        public IEnumerator TheLevelStandsOnTheSecondPath()
        {
            HeroesApp.OpenForTests = false; HeroesApp app = null; const int At = JourneyData.SpecialFrom + JourneyData.SpecialStep + 1;
            try
            {
                yield return ChapterFlow.Open(a => app = a); ChapterShots.Win(app, 13); app.OpenChapter(At); yield return FxCapture.Frames(6); FxCapture.Shot("vault-level-page"); yield return ChapterShots.Shape(1080, 2700, "vault-level-narrow"); yield return ChapterShots.Shape(1500, 2400, "vault-level-wide");
                app.StartChapterFight(At, false); yield return FxCapture.Frames(90); Assert.IsNotNull(app.Host.Game.vault); FxCapture.Shot("vault-level-fight"); yield return FxCapture.Frames(150); FxCapture.Shot("vault-level-coach");
                yield return ChapterFlow.PlayOut(app, false); FxCapture.Shot("vault-level-lost"); app.StartChapterFight(At, false); yield return FxCapture.Frames(60); yield return ChapterFlow.PlayOut(app, true); FxCapture.Shot("vault-level-won"); Assert.IsTrue(app.Progress.Of(At).Won);
            }
            finally { HeroesApp.OpenForTests = true; }
        }
    }
}
