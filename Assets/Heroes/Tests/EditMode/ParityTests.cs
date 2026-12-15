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
    /// Recorded from Unity on 15 Dec after the polish round 2 merge (Riptide cap; ResetAllToCodeDefaults, then
    /// BalanceMenu.PrintFingerprints). RunOfThree and RimeWarden re-recorded on 15 Dec for polish round 5 (frost picks
    /// its cells when it is planned), by running HeroesBot.FingerprintHash on the Logic sources under .NET 8 outside
    /// Unity; that harness reproduced all five earlier hashes first. Re-check them from Unity on the next batch run.</summary>
    public static class FingerprintHashes
    {
        // Retired HTML recordings, 13 Dec: e4c62290f93e2e2d7dbee073e1d00593, a645088fe76670ff0a914e940fb5300e,
        // 74c923b7f8a3c2361ed54f6e09d669fb, 898b975b9074068e5c9a3675055683d7, 43c3e7c8c8f6d9d7ca5b00a0afd3f19a.
        // Retired before the frost plan, 15 Dec: RunOfThree c699dcb1e14b127dfb2f4dac21e6fb65, RimeWarden
        // bbccfa7d825dc2212c1995ffe616d34b.
        // Retired with the ramp round, 15 Dec (Oska surge, Pyra stoke, Mirel swell, Lio bloom became the defaults; all
        // five re-recorded with the same harness outside Unity): RunOfThree ceb4734f3b29360d0c2b4004e5c13adc,
        // HollowColossus 18f646310e36fee3110da61e1b6c53c3, RimeWarden 113ea10aa83e3086a02d8f07efe7abf7, VeilTyrant
        // 451d5f5c87f1329c1a107567ccc57dcc, CinderSwarm 502d1cfb8fc31d2136057843c1036a6d.
        public const string RunOfThree = "da4e5d021bc883e119434000dfcd7981";
        public const string HollowColossus = "c02a2ea8eb3b321479df605ba8d0ea2b";
        public const string RimeWarden = "90947953eefd4261c42339467cef2261";
        public const string VeilTyrant = "f2df6f8aba33a0e30ea176f12232f7d1";
        public const string CinderSwarm = "3e554931d0cc00f4459d49e040af187f";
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
