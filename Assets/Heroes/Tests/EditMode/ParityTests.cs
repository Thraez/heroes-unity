// Regression net for the rules: the careful/careless bot's fingerprint (HeroesBot.Fingerprint, five teams, 8 seeds each,
// every Lab switch off) must hash to the recorded md5. The first hashes came from the HTML game (lane-game-vfx, branch
// heroes-vfx, 13 Dec 2026). Unity leads the rules since 15 Dec, so these are now Unity's own recordings: after a rules or
// code-default change on purpose, run Heroes.Editor.BalanceMenu.PrintFingerprints (menu Heroes > Balance > Print
// fingerprint hashes) and paste the five strings into FingerprintHashes below. FlowTests reads the same strings.
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>The recorded fingerprint hashes. The one place to paste new ones; ParityTests and FlowTests both read them.
    /// PLACEHOLDERS since the 15 Dec balance pass: the HTML hashes no longer apply. The land agent runs
    /// Heroes.Editor.BalanceMenu.PrintFingerprints after BuildAll and pastes the five "Code defaults" strings here.</summary>
    public static class FingerprintHashes
    {
        // Retired HTML recordings, 13 Dec: e4c62290f93e2e2d7dbee073e1d00593, a645088fe76670ff0a914e940fb5300e,
        // 74c923b7f8a3c2361ed54f6e09d669fb, 898b975b9074068e5c9a3675055683d7, 43c3e7c8c8f6d9d7ca5b00a0afd3f19a.
        public const string RunOfThree = "RE-RECORD from Unity: BalanceMenu.PrintFingerprints";
        public const string HollowColossus = "RE-RECORD from Unity: BalanceMenu.PrintFingerprints";
        public const string RimeWarden = "RE-RECORD from Unity: BalanceMenu.PrintFingerprints";
        public const string VeilTyrant = "RE-RECORD from Unity: BalanceMenu.PrintFingerprints";
        public const string CinderSwarm = "RE-RECORD from Unity: BalanceMenu.PrintFingerprints";
    }

    public class ParityTests
    {
        [Test] public void RunOfThree() => Assert.AreEqual(FingerprintHashes.RunOfThree, HeroesBot.FingerprintHash(null));
        [Test] public void HollowColossus() => Assert.AreEqual(FingerprintHashes.HollowColossus, HeroesBot.FingerprintHash(0));
        [Test] public void RimeWarden() => Assert.AreEqual(FingerprintHashes.RimeWarden, HeroesBot.FingerprintHash(1));
        [Test] public void VeilTyrant() => Assert.AreEqual(FingerprintHashes.VeilTyrant, HeroesBot.FingerprintHash(2));
        [Test] public void CinderSwarm() => Assert.AreEqual(FingerprintHashes.CinderSwarm, HeroesBot.FingerprintHash(3));

        // The generator is mulberry32 with Math.imul semantics: the first draws for seed 1, from the JS.
        [Test]
        public void RngMatchesJs()
        {
            var r = new Rng(1);
            Assert.AreEqual(0.6270739405881613, r.Next(), 0);
            Assert.AreEqual(0.002735721180215478, r.Next(), 0);
        }

        // Whole powers are exact-rounded; V8 agrees for the boss growth factors well past any real fight.
        [Test] public void PowIntMatchesJs() => Assert.AreEqual(1.6446318218438827, JsMath.PowInt(1.01, 50), 0);
    }
}
