using System;
using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// The painted poses in the hero row: each of the five and Pyra has them, and a cast, a hit, a fall, a win and a swap of places
    /// show the right one. A hero without poses keeps its library figure. Pictures go to _run/fx/poses_*.png.
    /// Run with -testPlatform PlayMode -testCategory Poses.
    /// </summary>
    [Category("Poses")]
    public class HeroPoseTests
    {
        static HeroesGame Hg => FxCapture.Game;
        static Game G => Hg.Game;

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static IEnumerator Load(int first = 1, string lab = "tapfire")
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: lab, team: new[] { first, 1, 1, 1, 1 });
            CutsceneDirector.FastOverride = false;   // full effects: the row follows the same setting as the cutscene
            yield return FxCapture.Frames(30);
        }

        /// <summary>The pick in slot 0 of a hero without poses, or -1 once all of them are painted.</summary>
        static int Unposed() { for (int i = 0; i < 3 && i < Data.Heroes[0].Length; i++) if (HeroPoseLook.Find(HeroArtLibrary.Slug(Data.Heroes[0][i].Name)) == null) return i; return -1; }

        static IEnumerator Until(Func<bool> done, string what, int frames = 600)
        {
            for (int i = 0; i < frames && !done(); i++) yield return null;
            Assert.IsTrue(done(), "never came: " + what);
        }

        [UnityTest]
        public IEnumerator AllFiveHavePosesAndOnlyTheTeamIsLoaded()
        {
            yield return Load();
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(HeroPose.Base, Hg.HeroPoseNow(i) == HeroPose.IdleB ? HeroPose.Base : Hg.HeroPoseNow(i), G.team[i].Name);
                Assert.IsTrue(Hg.HeroStrikeTip(i, out var tip) && tip.x > 0 && tip.x < HeroesFx.W && tip.y > HeroesFx.CardFeet(i).y - 60, G.team[i].Name + " " + tip);
            }
            FxCapture.Shot("poses_row");
            yield return Load(0);
            Assert.IsFalse(HeroPoseArt.Has("vessa-coalheart"), "the last team's poses are freed"); Assert.IsTrue(HeroPoseArt.Has("mirel-tidecall"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ACastCoilsStrikesOnTheReleaseAndSettles([Values(0, 1, 2, 3, 4)] int slot) { yield return Cast(slot, 1); }

        /// <summary>Pyra has the second strike pose: her arm comes through right after the hit.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator PyrasCastHasASecondStrike() { yield return Cast(0, 0); }

        /// <summary>Orrin and Ione, painted on 17 Dec: coil, both strikes, follow-through, flinch and kneel.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator OrrinAndIoneShowTheirPoses([Values(3, 4)] int slot)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 2 }); CutsceneDirector.FastOverride = false;
            var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, i == 3 ? 3 : i == 4 ? 2 : 1);   // the scene itself only knows the first three of a colour
            Hg.StartWith(new GameOptions { Seed = 11, Boss = 0, Mode = "moves", Lab = Lab.Parse("tapfire,freepick"), Team = t }); yield return FxCapture.Frames(30);
            string name = HeroArtLibrary.Slug(G.team[slot].Name); Assert.AreEqual(slot == 3 ? "orrin-stonevow" : "ione-duskward", name); FxCapture.Shot("poses_row_orrin_ione");
            yield return FxShowcase.Fire(slot);
            foreach (var p in new[] { HeroPose.Windup, HeroPose.Strike, HeroPose.Strike2, HeroPose.Follow })
            {
                yield return Until(() => Hg.HeroPoseNow(slot) == p, name + " " + p); yield return FxCapture.Frames(p == HeroPose.Windup ? 24 : 3); FxCapture.Shot("poses_" + name + "_" + p);
            }
            yield return Until(() => Hg.Director.Cine.Shot == null, "its end"); yield return FxCapture.Frames(40);
            Hg.Director.CardHitBlocked(slot, 2, Hg.Director.BossCentre, false); yield return FxCapture.Frames(4); Assert.AreEqual(HeroPose.Hurt, Hg.HeroPoseNow(slot)); FxCapture.Shot("poses_" + name + "_Hurt");
            G.team[slot].Hp = 0; yield return Until(() => Hg.HeroPoseNow(slot) == HeroPose.Down, "the landing", 90); yield return FxCapture.Frames(25); FxCapture.Shot("poses_" + name + "_Down");
        }

        /// <summary>
        /// Lio, Quill, Tamsin, Halda and Linnea, painted on 28 Dec, and Pell, Vey, Moss and Dawn, painted on 29 Dec: coil, both strikes, follow-through, flinch and kneel, on a tall narrow phone, the usual one and
        /// a wide one (_run/fx/poses_look_*.png). The narrow and wide pictures are for looking at: does the edge of a painting show?
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheEpicsShowTheirPoses([Values("lio-briarshot", "quill-marrow", "tamsin-slowfuse", "halda-fathombell", "linnea-firstbloom", "pell-shoreling", "vey-duskling", "moss-tender", "dawn-kestrel")] string name, [Values(2400, 2700, 1728)] int tall)
        {
            int slot = -1, pick = -1; for (int c = 0; c < 5; c++) for (int i = 0; i < Data.Heroes[c].Length; i++) if (HeroArtLibrary.Slug(Data.Heroes[c][i].Name) == name) { slot = c; pick = i; }
            Assert.GreaterOrEqual(slot, 0, name); var rt = new RenderTexture(1080, tall, 24, RenderTextureFormat.ARGB32);
            try
            {
                yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 }); CutsceneDirector.FastOverride = false; Camera.main.targetTexture = rt;
                var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, i == slot ? pick : 1);
                Hg.StartWith(new GameOptions { Seed = 11, Boss = 0, Mode = "moves", Lab = Lab.Parse("tapfire,freepick"), Team = t }); yield return FxCapture.Frames(30);
                Assert.AreEqual(name, HeroArtLibrary.Slug(G.team[slot].Name)); string shot = "poses_look_" + name + "_" + tall + "_"; Look(rt, shot + "Base");
                yield return FxShowcase.Fire(slot);
                foreach (var p in new[] { HeroPose.Windup, HeroPose.Strike, HeroPose.Strike2, HeroPose.Follow })
                {
                    yield return Until(() => Hg.HeroPoseNow(slot) == p, name + " " + p); yield return FxCapture.Frames(p == HeroPose.Windup ? 24 : 3); Look(rt, shot + p);
                }
                yield return Until(() => Hg.Director.Cine.Shot == null, "its end"); yield return FxCapture.Frames(40);
                Hg.Director.CardHitBlocked(slot, 2, Hg.Director.BossCentre, false); yield return FxCapture.Frames(4); Assert.AreEqual(HeroPose.Hurt, Hg.HeroPoseNow(slot)); Look(rt, shot + "Hurt");
                G.team[slot].Hp = 0; yield return Until(() => Hg.HeroPoseNow(slot) == HeroPose.Down, "the landing", 90); yield return FxCapture.Frames(25); Look(rt, shot + "Down");
            }
            finally { if (Camera.main != null) Camera.main.targetTexture = null; rt.Release(); }
        }

        /// <summary>From the coil to the second strike the tip of every hero's prop stays on the screen in a cast, in the hero's own slot.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator EveryCastKeepsItsPropInView()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 }); int most = 0, seen = 0; var k = Tuning<HeroPoseTuning>.I; foreach (var c in Data.Heroes) most = Mathf.Max(most, c.Length);
            for (int pick = 0; pick < most; pick++)
            {
                var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, pick % Data.Heroes[i].Length);
                Hg.StartWith(new GameOptions { Seed = 11, Boss = 0, Mode = "moves", Lab = Lab.Parse("tapfire,freepick"), Team = t }); yield return FxCapture.Frames(20);
                for (int i = 0; i < 5; i++)
                {
                    string name = HeroArtLibrary.Slug(G.team[i].Name); var look = HeroPoseLook.Find(name); if (look == null) continue; seen++;
                    // play pixels for one of the canvas, from two of its own points
                    float Off(HeroPose p) { var pt = look.At(p); return (pt.tip.x - k.hips.x) * pt.scale; }
                    Hg.HeroTip(i, HeroPose.Strike, out var hit); Hg.HeroTip(i, HeroPose.Windup, out var coil); float u = (hit.x - coil.x) / (Off(HeroPose.Strike) - Off(HeroPose.Windup));
                    foreach (var p in new[] { HeroPose.Windup, HeroPose.Strike, HeroPose.Strike2 })
                    {
                        if (look.At(p) == null) continue; Assert.IsTrue(Hg.HeroTip(i, p, out var at));
                        float x = at.x + (p == HeroPose.Windup ? -k.motion.coilBack : p == HeroPose.Strike2 ? PosePlayer.Strike2Push : 0) * u * look.At(p).scale;
                        float edge = k.castEdge.x + (p == HeroPose.Strike2 ? k.castShake : 0) - 1; Assert.That(x, Is.InRange(edge, 1080 - edge), name + " in slot " + (i + 1) + ", " + p);
                    }
                }
            }
            Assert.Greater(seen, 9);
        }

        static void Look(RenderTexture rt, string name)
        {
            Camera.main.Render(); var was = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = was;
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../_run/fx/" + name + ".png")), tex.EncodeToPNG()); UnityEngine.Object.Destroy(tex);
        }

        static IEnumerator Cast(int slot, int first)
        {
            yield return Load(first);
            foreach (var h in G.team) if (h.Slot != slot) h.Hp = h.Max * 0.5;   // a heal or a ward has someone to help
            string name = HeroArtLibrary.Slug(G.team[slot].Name); var cine = Hg.Director.Cine;
            yield return FxShowcase.Fire(slot);
            yield return Until(() => cine.Shot != null && cine.Shot.slot == slot && cine.Shot.t > 0.3f, "the windup");
            Assert.AreEqual(HeroPose.Windup, Hg.HeroPoseNow(slot));
            float release = HeroesGame.PoseRelease(cine.Shot.kind);   // Gate Slam holds its fists up longer than the others
            float coiled = 0; bool seen = false;
            while (cine.Shot != null && cine.Shot.t < release)
            {
                Assert.AreNotEqual(HeroPose.Strike, Hg.HeroPoseNow(slot), "before the release, at " + cine.Shot.t);
                if (cine.Shot.t >= cine.Shot.BandShut.y && Hg.HeroPoseNow(slot) == HeroPose.Windup) { coiled += Time.deltaTime; if (!seen && coiled > 0.08f) { seen = true; FxCapture.Shot("poses_coil_" + name); } }
                yield return null;
            }
            Assert.GreaterOrEqual(coiled, 0.1f, "the row shows the windup after the band has shut");
            Assert.IsNotNull(cine.Shot); Assert.AreEqual(HeroPose.Strike, Hg.HeroPoseNow(slot), "on the release frame");
            Assert.IsTrue(Hg.HeroStrikeTip(slot, out var tip)); var from = cine.Shot.Launch;
            // the tip moves with the stretch of the pose and with the camera, so it may be a few frames further on than where the attack left
            Assert.AreEqual(tip.x, from.x, 60f, "the attack starts at the tip"); Assert.AreEqual(Mathf.Max(tip.y, HeroesFx.CardFeet(slot).y + Tuning<HeroBandTuning>.I.rowAboveLedge), from.y, 60f);
            yield return FxCapture.Frames(2); FxCapture.Shot("poses_strike_" + name);
            // from the strike to the hit one figure stands lit, in the pose and at the size of the one in the row, whole and in front of the others
            var fig = Hg.Director.HeroFigure(slot); var copy = GameObject.Find("Caster").GetComponent<LivingFigure>(); Assert.IsTrue(copy.keepBorder);
            var painted = LivingFigure.Painted(fig.sprite); Assert.Less((painted.z - painted.x) * (painted.w - painted.y), 1, "the import trims the picture, so the copy has to keep its border");
            var hero = fig.transform.parent.parent.parent; var before = hero.GetSiblingIndex();
            for (int i = 0; i < 5; i++) if (i != slot) Assert.Greater(before, hero.parent.Find("Hero" + i).GetSiblingIndex(), "the caster is in front of slot " + i);
            Assert.IsTrue(Hg.HeroTip(slot, HeroPose.Strike, out var prop)); Assert.That(prop.x, Is.InRange(5f, HeroesFx.W - 5f), "its prop is in view");
            int next = slot == 4 ? 3 : slot + 1; var aside = Hg.Director.HeroFigure(next).transform.parent.position.x - hero.parent.Find("Hero" + next).position.x;
            Assert.Greater(aside * (next - slot), 0, "the hero beside it stands aside");
            while (cine.Shot != null && !cine.Shot.impacted)
            {
                Assert.AreEqual(HeroPose.Strike, Hg.HeroPoseNow(slot), "held to the hit"); Assert.AreSame(fig.sprite, copy.sprite); Assert.AreEqual(1, copy.color.a, 0.001f);
                Assert.Less(Vector3.Distance(fig.transform.position, copy.transform.position), 0.02f * Mathf.Abs(fig.transform.lossyScale.x) * 100, "on the same place");
                yield return null;
            }
            Assert.AreEqual(HeroPose.Strike, Hg.HeroPoseNow(slot), "on the hit frame");
            bool second = HeroPoseLook.Find(name).At(HeroPose.Strike2) != null; if (first == 0) Assert.IsTrue(second, name);
            if (second) { yield return Until(() => Hg.HeroPoseNow(slot) != HeroPose.Strike, "the end of the strike", 60); Assert.AreEqual(HeroPose.Strike2, Hg.HeroPoseNow(slot)); FxCapture.Shot("poses_strike2_" + name); }
            yield return Until(() => Hg.HeroPoseNow(slot) == HeroPose.Follow, "the follow-through", 90); FxCapture.Shot("poses_follow_" + name);
            yield return Until(() => Hg.HeroPoseNow(slot) != HeroPose.Follow, "the end of it", 90);
        }

        [UnityTest]
        public IEnumerator AHitFlinchesAFallKneelsAndAHealStandsUp()
        {
            yield return Load(); var fx = Hg.Director; var from = fx.BossCentre;
            fx.CardHitBlocked(0, 2, from, false); fx.CardHitBlocked(1, 1, from, true);
            yield return FxCapture.Frames(4);
            Assert.AreEqual(HeroPose.Hurt, Hg.HeroPoseNow(0)); Assert.AreEqual(HeroPose.Hurt, Hg.HeroPoseNow(1)); FxCapture.Shot("poses_hurt");
            yield return FxCapture.Frames(14);
            Assert.AreEqual(HeroPose.Hurt, Hg.HeroPoseNow(0)); Assert.AreNotEqual(HeroPose.Hurt, Hg.HeroPoseNow(1), "a shielded flinch is shorter");
            yield return FxCapture.Frames(40); Assert.AreNotEqual(HeroPose.Hurt, Hg.HeroPoseNow(0));
            double hp = G.team[2].Hp; G.team[2].Hp = 0;
            yield return Until(() => Hg.HeroPoseNow(2) == HeroPose.Hurt, "the fall", 30); yield return FxCapture.Frames(3); FxCapture.Shot("poses_fall");
            yield return Until(() => Hg.HeroPoseNow(2) == HeroPose.Down, "the landing", 20); yield return FxCapture.Frames(3); FxCapture.Shot("poses_thud");
            yield return FxCapture.Frames(30);
            fx.CardHitBlocked(2, 2, from, false); Hg.PulseCard(2, 5); yield return FxCapture.Frames(22);
            Assert.AreEqual(HeroPose.Down, Hg.HeroPoseNow(2)); FxCapture.Shot("poses_down");
            G.team[2].Hp = hp; yield return Until(() => Hg.HeroPoseNow(2) == HeroPose.Base, "the rise", 20); FxCapture.Shot("poses_rise");
        }

        [UnityTest]
        public IEnumerator AMatchStrikesAndAWinCheersOneAfterAnother()
        {
            yield return Load();
            Hg.PulseCard(1, 3);
            yield return Until(() => Hg.HeroPoseNow(1) == HeroPose.Strike, "the strike of a match", 40); FxCapture.Shot("poses_match");
            yield return Until(() => Hg.HeroPoseNow(1) == HeroPose.Base, "the base after it", 40);
            // the wide strike goes behind the heroes beside it, also while its hero is ready or aimed at
            G.team[2].Charge = G.team[2].Need; Hg.PulseCard(2, 3);
            yield return Until(() => Hg.HeroPoseNow(2) == HeroPose.Strike, "Thorne's strike", 40); FxCapture.Shot("poses_match_thorne");
            var row = Hg.Director.HeroFigure(2).transform.parent.parent.parent;
            for (int i = 0; i < 5; i++) if (i != 2) Assert.Less(row.GetSiblingIndex(), row.parent.Find("Hero" + i).GetSiblingIndex(), "behind slot " + i);
            G.team[4].Hp = 0; yield return FxCapture.Frames(30);
            G.over = G.won = true;
            yield return Until(() => Hg.HeroPoseNow(0) == HeroPose.Cheer, "the first cheer"); Assert.AreNotEqual(HeroPose.Cheer, Hg.HeroPoseNow(3), "not all at once");
            yield return Until(() => Hg.HeroPoseNow(3) == HeroPose.Cheer, "the last cheer", 120); yield return FxCapture.Frames(8); FxCapture.Shot("poses_cheer");
            for (int i = 0; i < 4; i++) Assert.AreEqual(HeroPose.Cheer, Hg.HeroPoseNow(i));
            Assert.AreEqual(HeroPose.Down, Hg.HeroPoseNow(4), "a fallen hero does not cheer");
        }

        [UnityTest]
        public IEnumerator SwappingPlacesTakesThePoseAlong()
        {
            int plain = Unposed(); if (plain < 0) Assert.Ignore("every hero in slot 0 has poses");
            yield return Load(plain, "tapfire,swapplaces");   // a hero without poses stands in slot 0
            Assert.IsNull(Hg.HeroPoseNow(0)); string old = Hg.Director.HeroFigure(0).sprite.name;
            G.team[1].Hp = 0; yield return FxCapture.Frames(40); Assert.AreEqual(HeroPose.Down, Hg.HeroPoseNow(1));
            yield return Until(() => Rules.CanSwapPlaces(G, 0, 1), "a free board");
            Assert.IsTrue(Rules.SwapPlaces(G, 0, 1)); yield return null; yield return null;
            Assert.AreEqual(HeroPose.Down, Hg.HeroPoseNow(0)); Assert.IsNull(Hg.HeroPoseNow(1)); Assert.AreEqual(old, Hg.Director.HeroFigure(1).sprite.name);
            yield return FxCapture.Frames(5); FxCapture.Shot("poses_swapped");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AHeroWithoutPosesKeepsItsFigure()
        {
            int plain = Unposed(); if (plain < 0) Assert.Ignore("every hero in slot 0 has poses");
            yield return Load(plain);
            var fig = Hg.Director.HeroFigure(0); var sprite = fig.sprite; var size = fig.rectTransform.sizeDelta; var at = fig.rectTransform.anchoredPosition;
            Assert.IsNull(Hg.HeroPoseNow(0)); Assert.IsFalse(Hg.HeroStrikeTip(0, out _));
            Hg.PulseCard(0, 5, 3); Hg.Director.CardHitBlocked(0, 2, Hg.Director.BossCentre, false);
            yield return FxShowcase.Fire(0);
            yield return Until(() => Hg.Director.Cine.Shot != null, "the cast"); yield return Until(() => Hg.Director.Cine.Shot == null, "its end");
            Assert.AreSame(sprite, fig.sprite); Assert.AreEqual(size, fig.rectTransform.sizeDelta); Assert.AreEqual(at, fig.rectTransform.anchoredPosition);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ReducedMotionChangesPosesAndMovesNothing()
        {
            yield return Load(); bool was = Hg.fxFeel.reducedMotion; Hg.fxFeel.reducedMotion = true;
            try
            {
                yield return FxCapture.Frames(40);
                var pose = (RectTransform)Hg.Director.HeroFigure(0).transform.parent; var at = pose.anchoredPosition;
                Hg.Director.CardHitBlocked(0, 2, Hg.Director.BossCentre, false); bool hurt = false;
                for (int i = 0; i < 40; i++)
                {
                    yield return null; hurt |= Hg.HeroPoseNow(0) == HeroPose.Hurt;
                    Assert.AreEqual(at, pose.anchoredPosition); Assert.AreEqual(Vector3.one, pose.localScale); Assert.AreEqual(0, pose.localEulerAngles.z, 0.001f);
                }
                Assert.IsTrue(hurt);
            }
            finally { Hg.fxFeel.reducedMotion = was; }
        }
    }
}
