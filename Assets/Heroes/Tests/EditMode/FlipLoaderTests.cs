using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Abilities;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>A fight loads only the flipbooks its team, its boss and the board play, and lets the others go (FlipLoader).</summary>
    public class FlipLoaderTests
    {
        static readonly string[] Default = { "kiln", "hightide", "gate", "doublestep", "banish" };

        [TearDown] public void Empty() { FlipLoader.Keep(new string[0]); }

        static float MB(ICollection<string> names)
        {
            FlipLoader.Keep(names); int n = FxArt.LoadedFlips(out long bytes);
            Assert.AreEqual(names.Count, n, "loaded and wanted differ"); return bytes / 1048576f;
        }

        [Test]
        public void OnlyTheTeamsAndTheBosssSheetsAreLoaded()
        {
            var need = FlipLoader.For(Default, 2);
            Assert.That(need, Has.Member("flip-cast-fire")); Assert.That(need, Has.Member("flip-smoke")); Assert.That(need, Has.Member("flip-gather")); Assert.That(need, Has.Member("flip-cast-water")); Assert.That(need, Has.Member("flip-dust-puff")); Assert.That(need, Has.Member("flip-root-burst"));
            Assert.That(need, Has.Member("flip-chain-1")); Assert.That(need, Has.Member("flip-chain-3")); Assert.That(need, Has.Member("flip-ring")); Assert.That(need, Has.Member("flip-tumble-rock"));
            foreach (var n in new[] { "flip-shadow-burst", "flip-ice-shatter", "flip-water-wave", "flip-frost-burst", "flip-finisher", "flip-cast-shadow" }) Assert.That(need, Has.No.Member(n));
            FlipLoader.Keep(need); Assert.IsFalse(FxArt.Loaded("flip-frost-burst"));
            FlipLoader.Keep(FlipLoader.For(new[] { "stash" }, 1));
            Assert.IsTrue(FxArt.Loaded("flip-frost-burst")); Assert.IsTrue(FxArt.Loaded("flip-ice-shatter")); Assert.IsFalse(FxArt.Loaded("flip-root-burst"), "the last team's sheet is still there");
        }

        [Test]
        public void TheFusionSheetsComeOnlyWithTheirSwitch()
        {
            var off = FlipLoader.For(Default, 2); var on = FlipLoader.For(Default, 2, fuse: true); on.ExceptWith(off);
            CollectionAssert.AreEquivalent(new[] { "flip-fuse-cross", "flip-fuse-rain", "flip-fuse-wave" }, on);
            float mb = 0; foreach (var n in on) { var t = FxArt.Tex(n); mb += FxArt.PhoneBytes(n, t.width, t.height) / 1048576f; }
            Assert.Less(mb, 4, "the three together");
        }

        [Test]
        public void AFreedSheetLoadsAgain()
        {
            Assert.IsNotNull(FxArt.Get("flip-slash-arc", 3)); FlipLoader.Keep(new string[0]);
            Assert.IsFalse(FxArt.Loaded("flip-slash-arc")); Assert.AreEqual(0, FxArt.LoadedFlips(out _));
            Assert.IsTrue(FxArt.Usable("flip-slash-arc")); var cut = FxArt.Get("flip-slash-arc", 3); Assert.IsTrue(cut != null && cut.texture != null);
        }

        /// <summary>One hero of each colour against every boss. The numbers go to the log for docs/flipbook-plan.md. The limit was
        /// 28 MB until the owner raised it on 18 Dec, so the Blender sheets all fit: "raise the limit to 32 MB". Round 3 (the mega
        /// break and the heal ribbons, in every fight) passed that, and the owner said the same day: "i dont mind the 32mb limit, i
        /// dont know the reason for the limit but i dont mind it being higher either i think". So it was 36 MB. Round 1 of
        /// docs/iteration-plan.md raised it for the three fusion sheets, which load only with Lab 'fuselink' on, and the Rares filled it up to 40: that is the ceiling, so a new sheet has to shrink an old one.</summary>
        [Test]
        public void EverySheetIsPackedForThePhoneAsItIsCounted()
        {
            foreach (var n in FxArt.Flips)
            {
                var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath("Assets/Heroes/Resources/VFX/" + n + ".png");
                Assert.AreEqual(FxArt.PhoneBlock(n) == 5 ? UnityEditor.TextureImporterFormat.ASTC_5x5 : UnityEditor.TextureImporterFormat.ASTC_4x4, ti.GetPlatformTextureSettings("Android").format, n + ": run Heroes > Art > Repack effect sheets for Android");
            }
        }

        [Test]
        public void NoTeamNeedsMoreThanFortyMegabytes()
        {
            var size = new Dictionary<string, float>(); foreach (var n in FxArt.Flips) { var t = FxArt.Tex(n); size[n] = FxArt.PhoneBytes(n, t.width, t.height) / 1048576f; }
            float worst = 0; string who = "";
            foreach (var a in Data.Heroes[0]) foreach (var b in Data.Heroes[1]) foreach (var c in Data.Heroes[2]) foreach (var d in Data.Heroes[3]) foreach (var e in Data.Heroes[4]) foreach (var boss in Data.Bosses)
            {
                float sum = 0; foreach (var n in FlipLoader.For(new[] { a.Sp.Kind, b.Sp.Kind, c.Sp.Kind, d.Sp.Kind, e.Sp.Kind }, boss.El, true, true, boss.ChillThaw > 0, boss.Embers > 0, boss == Data.Bosses[2])) sum += size[n];
                if (sum > worst) { worst = sum; who = a.Name + ", " + b.Name + ", " + c.Name + ", " + d.Name + ", " + e.Name + " against " + boss.Name; }
            }
            float usual = MB(FlipLoader.For(Default, 2, true, true));
            Debug.Log("[Load] default team " + usual.ToString("0.0") + " MB, worst " + worst.ToString("0.00") + " MB: " + who);
            Assert.Less(worst, 40); Assert.Less(usual, worst);
        }
    }
}
