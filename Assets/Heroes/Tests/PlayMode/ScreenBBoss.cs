using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Review shots of the boss side of fight screen B: each boss idle at two moments of its breath and dazed, the plate at
    /// 100% and 35% health, the daze meter half full, the trait box for each board piece and for the boss's own trait,
    /// and the Rush box full and nearly empty. Run alone with -testCategory ScreenB; PNGs scrb_boss_* go to _run/fx/.
    /// The states are set straight on the game (health, break value, vuln, pieces, rush), so no moves are needed.
    /// </summary>
    [Category("ScreenB")]
    public class ScreenBBoss
    {
        const string Lab = "break,elements,pieces";

        static Game G => FxCapture.Game.Game;
        static IEnumerator Seconds(float s) => FxCapture.Frames(Mathf.Max(1, Mathf.RoundToInt(s * 60f)));

        /// <summary>The text of a TextMeshPro label found by path (this assembly does not reference TMP, so by reflection).</summary>
        static string Text(string path)
        {
            var go = GameObject.Find(path);
            var t = go != null ? go.GetComponent("TextMeshProUGUI") : null;
            return t != null ? t.GetType().GetProperty("text").GetValue(t) as string : null;
        }

        [UnityTest]
        public IEnumerator BossesIdleAndDazed()
        {
            float breath = Tuning<BossPlateTuning>.I.breathePeriod;
            for (int i = 0; i < Data.Bosses.Length; i++)
            {
                yield return FxCapture.Load(seed: 7, boss: i, lab: Lab);
                string slug = HeroArtLibrary.Slug(Data.Bosses[i].Name);
                yield return Seconds(1f);
                FxCapture.Shot("scrb_boss_" + slug + "_idle_a");
                yield return Seconds(breath * 0.5f);   // the other end of the breath
                FxCapture.Shot("scrb_boss_" + slug + "_idle_b");
                G.vuln = Data.BrkMoves;
                yield return Seconds(0.8f);
                FxCapture.Shot("scrb_boss_" + slug + "_dazed");
                Assert.IsNotNull(GameObject.Find("BossPlate/DazedTag"), slug + ": no dazed tag while dazed");
                G.vuln = 0;
            }
        }

        [UnityTest]
        public IEnumerator PlateAndDazeMeter()
        {
            yield return FxCapture.Load(seed: 7, boss: 0, lab: Lab);
            yield return Seconds(0.6f);
            FxCapture.Shot("scrb_boss_plate_100");
            StringAssert.Contains("The Hollow Colossus", Text("BossPlate/BossName"));
            // a big hit down to 35%: the pale ghost chunk shows first, then drains
            double max = G.boss.Max; G.boss.Hp = max * 0.35;
            FxCapture.Game.Director.shown.SetBoss(G.boss.Hp, max);
            yield return FxCapture.Frames(6);
            FxCapture.Shot("scrb_boss_plate_35_hit");
            yield return Seconds(1.5f);
            FxCapture.Shot("scrb_boss_plate_35");
            G.boss.Brk = G.boss.BrkMax * 0.5;
            yield return FxCapture.Frames(4);
            FxCapture.Shot("scrb_boss_daze_half");
            StringAssert.Contains("50%", Text("BossPlate/DazeLabel"));
            G.vuln = Data.BrkMoves;
            yield return Seconds(0.8f);
            FxCapture.Shot("scrb_boss_dazed");
            StringAssert.Contains("Dazed", Text("BossLine"));
        }

        [UnityTest]
        public IEnumerator TraitBoxes()
        {
            yield return FxCapture.Load(seed: 7, boss: 0, lab: Lab);
            yield return Seconds(0.5f);
            FxCapture.Shot("scrb_boss_trait_boss");
            const int cell = 15;   // row 3, column 0, as the mockup's spike
            foreach (var kind in new[] { "spike", "shell", "eye", "lock" })
            {
                for (int j = 0; j < G.piece.Length; j++) G.piece[j] = null;
                G.piece[cell] = new Piece { K = kind, N = kind == "spike" ? Data.PieceFuse - 1 : kind == "shell" ? Data.ShellHits : 1 };
                yield return FxCapture.Frames(4);
                FxCapture.Shot("scrb_boss_trait_" + kind);
                Assert.AreEqual(HeroesGame.PieceTrait(kind, G.boss.D).Key, Text("BossPlate/TraitBox/Tag"), "trait box for " + kind);
            }
            for (int j = 0; j < G.piece.Length; j++) G.piece[j] = null;
        }

        [UnityTest]
        public IEnumerator RushBox()
        {
            yield return FxCapture.Load(seed: 7, boss: 0, lab: Lab);
            yield return Seconds(0.5f);
            G.rush = 6; G.rushMax = 6; G.frozen = true;
            yield return FxCapture.Frames(3);
            FxCapture.Shot("scrb_boss_rush_full");
            Assert.IsNotNull(GameObject.Find("BossPlateFront/RushBox"), "no Rush box while a Rush runs");
            G.rush = 0.5;
            yield return FxCapture.Frames(3);
            FxCapture.Shot("scrb_boss_rush_low");
            G.rush = 0; G.frozen = false;
            yield return FxCapture.Frames(3);
        }
    }
}
