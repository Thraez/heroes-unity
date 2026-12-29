// Regression net for the rules: the careful/careless bot's fingerprint (HeroesBot.Fingerprint, five teams, 8 seeds each,
// every Lab switch off) must hash to the recorded md5. The first hashes came from the HTML game (lane-game-vfx, branch
// heroes-vfx, 13 Dec 2026). Unity leads the rules since 15 Dec, so these are now Unity's own recordings: after a rules or
// code-default change on purpose, run Heroes.Editor.BalanceMenu.PrintFingerprints (menu Heroes > Balance > Print
// fingerprint hashes) and paste the five strings into FingerprintHashes below.
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>The recorded fingerprint hashes. The one place to paste new ones.
    /// Recorded from Unity on 15 Dec after the polish round 2 merge (Riptide cap; ResetAllToCodeDefaults, then
    /// BalanceMenu.PrintFingerprints). RunOfThree and RimeWarden re-recorded on 15 Dec for polish round 5 (frost picks
    /// its cells when it is planned), by running HeroesBot.FingerprintHash on the Logic sources under .NET 8 outside
    /// Unity; that harness reproduced all five earlier hashes first. Re-check them from Unity on the next batch run.</summary>
    public static class FingerprintHashes
    {
        // Retired with the boss damage for pieces from move 1, 17 Dec (all five re-recorded from Unity): RunOfThree e2603afcd8b322cae92f474998de0daf,
        // HollowColossus 9d25251cb62bd7a450977142ce884fca, RimeWarden b151c1720983d889435884308be0fc83,
        // VeilTyrant a453edcb0049d15e8c4157e1b642c06a, CinderSwarm f96602db88367b305acfd00c9d8ce4c8.
        // Retired when matches of 6 and 7 came to pay more than 5, 17 Dec (all five re-recorded from Unity): RunOfThree 60984392da2cf7862d3f9eaf117c948a, HollowColossus
        // 1b6be990d5e60fa3c20f6ccffbc2e79d, RimeWarden 614ae568874dddac17438a81fa1c34c6, VeilTyrant
        // b1c7c1e30a0382ee7b0e361f5a46b7da, CinderSwarm 8be69c6d822bfbd056bfee46e494b8c9.
        // Retired with the harder bosses, 17 Dec (single fights hit 1.5 times as hard, several in a row 2.5 times; all five
        // re-recorded from Unity): RunOfThree e6571da6422785a0ee251c9b0fbb2b4f, HollowColossus fe2478f3bf7c5dd667d75b1744dcd411,
        // RimeWarden 6d5cbdf2be4257f7aa0ccc6839f49cb7, VeilTyrant 6f7b047bd4f2272906747cae5e3d6721, CinderSwarm
        // 3471a671e4d79f857efc86202a0fe3fa.
        // Retired HTML recordings, 13 Dec: e4c62290f93e2e2d7dbee073e1d00593, a645088fe76670ff0a914e940fb5300e,
        // 74c923b7f8a3c2361ed54f6e09d669fb, 898b975b9074068e5c9a3675055683d7, 43c3e7c8c8f6d9d7ca5b00a0afd3f19a.
        // Retired before the frost plan, 15 Dec: RunOfThree c699dcb1e14b127dfb2f4dac21e6fb65, RimeWarden
        // bbccfa7d825dc2212c1995ffe616d34b.
        // Retired with the ramp round, 15 Dec (Oska surge, Pyra stoke, Mirel swell, Lio bloom became the defaults; all
        // five re-recorded with the same harness outside Unity): RunOfThree ceb4734f3b29360d0c2b4004e5c13adc,
        // HollowColossus 18f646310e36fee3110da61e1b6c53c3, RimeWarden 113ea10aa83e3086a02d8f07efe7abf7, VeilTyrant
        // 451d5f5c87f1329c1a107567ccc57dcc, CinderSwarm 502d1cfb8fc31d2136057843c1036a6d.
        // Retired with Wren's banish, 15 Dec (Eclipse, kind banish, became her default in place of shatter; all five
        // re-recorded with the same harness outside Unity): RunOfThree da4e5d021bc883e119434000dfcd7981, HollowColossus
        // c02a2ea8eb3b321479df605ba8d0ea2b, RimeWarden 90947953eefd4261c42339467cef2261, VeilTyrant
        // f2df6f8aba33a0e30ea176f12232f7d1, CinderSwarm 3e554931d0cc00f4459d49e040af187f.
        // Retired with the rule that a line of waiting specials leaves no new special, 15 Dec (re-recorded with the
        // same harness outside Unity): RunOfThree 10f55ff5fb8081c01256406a4a3796f8, HollowColossus
        // 87feb849e2594e5055aa6dd20e823c58, RimeWarden 3e5d866b4b0f1f6d7e0a95082d179f88, VeilTyrant
        // 50a36b7d9af3e171927b8db261bb4678, CinderSwarm f60f95853b0a39160899bee117ba2a06.
        // Retired with Kiln Burst at 20x, 15 Dec (re-recorded with the same harness outside Unity): RunOfThree
        // d8832be330636ae12e2f67230248953b, HollowColossus beffde67173e982b7e496c28b1baafff, RimeWarden
        // da7d803c581da4386b8c1c37c0769994, VeilTyrant b9d58dca534fdbccb802ca91ae42c5b1, CinderSwarm
        // 30b6a04552962b5d52589da5d7d81a51.
        // Retired with Undertow at 6x, 15 Dec (re-recorded with the same harness outside Unity): RunOfThree
        // bc6d0133c5b203b5ba7107bb1cb1135b, HollowColossus c057af4219c68718af9c3a8fbc164e11, RimeWarden
        // 33fa541d10b318fcdadb414e35187f8c, VeilTyrant 95cc7f21a70f73e674c0234f9aded300, CinderSwarm
        // cceca496988dbe4b706265257c1ca40c.
        // Retired with Stoke's hit at 4x, 15 Dec (re-recorded with the same harness outside Unity): RunOfThree
        // 938b06f6c13798639ec8728d0ff8c60c, HollowColossus 4d0734a6ad22d0cf874e64e36a0dd2d8, RimeWarden
        // b5a4686c52a6476de6dc3bb7799d809f, VeilTyrant 39db67d3b23338239172e23e538a8e09, CinderSwarm
        // f4ff7f80b1fa11d4b6de0c0b852ede22.
        // Retired with Night Cut at 45x, 15 Dec (re-recorded with the same harness outside Unity): RunOfThree
        // 7252629b06e2a82a4afbc829e9e95857, HollowColossus 3059a2af932b2db7e2698dd5aba8cb77, RimeWarden
        // 36702b58da18af09d06707482ddc3024, VeilTyrant dfd9d11e5bd086ac3dc5fc9d3c3c2db7, CinderSwarm
        // 36a7ef519002cce1a891e295b3ed2242.
        // Retired with a 3 swap banish, 15 Dec (re-recorded with the same harness outside Unity): RunOfThree
        // 82469c63355348a862b0a3de11197000, HollowColossus 834f85a2d0466d46c875381e732fb5c3, RimeWarden
        // 4cedeaf5bf7a4c9d117d971cdc38d600, VeilTyrant 07a480ccee8380585a29450cf902113f, CinderSwarm
        // 394ccd4e243bc58112688696af86ae2f.
        // Retired with flat charge in chains, 15 Dec (re-recorded with the same harness outside Unity): RunOfThree
        // 12fb01f82a01a7f356667a935e883347, HollowColossus 0c3cb9ec7ca60247d46304829247c6d0, RimeWarden
        // 5623da20321c3f34580254d6fe52baf0, VeilTyrant 060dfad5c3b32d0687828ede012e079b, CinderSwarm
        // 44815781e73d69cd35cc6b4f9e24a6dd.
        // Retired with the slower chain growth after link 5, 15 Dec (re-recorded with the same harness outside Unity):
        // RunOfThree f0c8edf19b18c30d3abb0b6e870f74bd, HollowColossus a45aedd81ee1d4e3535e3b8e6e744be5, RimeWarden
        // b3b20953bdc2018da9f2e0fb68e06219, VeilTyrant 6190e23e5f06edc8e5f3bd39c0773400, CinderSwarm
        // 33bc9aabe6d587e8ecb12e012b96d719.
        // Retired with new boss health, 15 Dec (re-recorded with the same harness outside Unity): RunOfThree
        // a9e7968fa5a18e2d20f0181a50ebb311, HollowColossus 25679c9c7e9182f0bc407cd18c5fe428, RimeWarden
        // 76d881c8313e34605fd82bd0270f91f1, VeilTyrant 140bd2efc0397225847f47f2ef383d7e, CinderSwarm
        // 32e06deac900ae2a5da49ac326f62d71.
        // Retired with new boss damage, 15 Dec (re-recorded with the same harness outside Unity): RunOfThree
        // 5a586b243e61cf1023a004687f102815, HollowColossus ebf1baf5353f7b81b9a3b5a0241b85b6, RimeWarden
        // 81fb5a84be4a920b40ca39257397ac32, CinderSwarm 7972c1b6e7139b537ba45a787a15cf9c.
        // Retired with bars at 60% and halved abilities, 15 Dec (re-recorded with the same harness outside Unity):
        // RunOfThree b0d98c1ff51cfcecc354914057f8d69e, HollowColossus d3d6e34889ea3b6eb6368cb443e03681, RimeWarden
        // e15ed076876b91986ecff0cc08b42101, VeilTyrant 2b513fbecfe241cc032b038ece557f60, CinderSwarm
        // ad4a41eb0440650dd037f7890831f68d.
        // Retired with the new boss numbers, 15 Dec (re-recorded with the same harness outside Unity): RunOfThree
        // ee3b48aec384a8f7f2df5c95ef4d8544, HollowColossus d6c0e519c0f35dd9382e017f7e42ee8c, RimeWarden
        // b9a2f1f7c79279eba5986d931bd70056, VeilTyrant 0556e9459dd991c688efccbae48cf73c, CinderSwarm
        // 91310daacc4b054e9bf54daf35fcbe57.
        // Retired with the prism that takes the most common colour when its own is gone, 16 Dec (re-recorded with the same
        // harness outside Unity): RunOfThree 1cb826afa92a90220011bf5386d53123, HollowColossus
        // c3f871e12e7d4dd1ac0f78d5a23a526f, RimeWarden 1f08ba20808d5e8ffb958ba2241edb2d, VeilTyrant
        // 4164ca824fbd15b3ad89e80fd11a6bfc, CinderSwarm 6afdadc9fdc6edb4bf0a3bc5784e545f.
        // Retired with a 6 s Quickstep and a colour ban that covers its last swap in full, 16 Dec (re-recorded from Unity):
        // RunOfThree 344ce734f530a98a0ba982c839762be7, HollowColossus 7f0e0c17828acb835fa97ab683441032, RimeWarden
        // 534601e60f589bb3634bc0d8328d2ea2, VeilTyrant 0795c01adb30fc66d19dfad097410ed5, CinderSwarm
        // ea8fca37791e9ad75781da39ca202cdd.
        // Retired with the bosses' anger, their new health and hits, and no charge for the caster of a Rush, 17 Dec
        // (re-recorded outside Unity): RunOfThree a96dc287816d63206f084775aac5ae10, HollowColossus d56e5b1bc08539c5aad00b94fa811535,
        // RimeWarden 930ccaa119b4464977cebb8d49d51784, VeilTyrant ee5c2399dc754d99fc29c29f87d794c1,
        // CinderSwarm 1b2c7272110b8a2985814be110e08d49.
        // Retired with boss damage 6 in a run (RunDmg, was 5), 18 Dec (re-recorded with the harness outside Unity, which
        // reproduced all five hashes first; the four single fights do not change): RunOfThree bdb42c282fddb504a0620836843f78fe.
        // Retired with Kiln Pressure, Living Wall, Cast Net and Afterimage as defaults, 21 Dec (re-recorded with the harness outside Unity,
        // which reproduced all five first): RunOfThree 6f3302e82e27e5e672d4f4b3fc366240,
        // HollowColossus 64e26d15b16f4c955d7d229371088886,
        // RimeWarden c6cdebf1ed78026f40be2c5c403e11a9,
        // VeilTyrant 980d391ee94688ca52f94b039bdeda13,
        // CinderSwarm 5d00f304e0496da97a51dd5608f85de6.
        // Retired with High Tide as Mirel's default (docs/hero-roster.md), 21 Dec (re-recorded with the harness outside Unity,
        // which reproduced all five first): RunOfThree 21c02df8f0e4af9da23c6cc9cad9ec11,
        // HollowColossus d63a9551beca1818ca42f1ac5d482a6c,
        // RimeWarden a391c91d6e0869182183009ffe8b99e4,
        // VeilTyrant 69a92eb75476f14142c273e7784a501f,
        // CinderSwarm 83477bc8e514b902d27d0e0c12add07e.
        // Retired with Double Step is Sola's ability, 22 Dec (re-recorded with the harness outside Unity,
        // which reproduced all five first): RunOfThree 40667c36af5297abfe80450060600846,
        // HollowColossus 4cdf0b9e51323c6a14ff1063a531eca3,
        // RimeWarden b78d13771c0dba603a8001101adde1be,
        // VeilTyrant 5dd31562bf5edc70917d71b5bf086041,
        // CinderSwarm 5afb1c99af7e14a4a0591f8b2d4d8184.
        // Retired with Wren's bar at 9, 22 Dec (re-recorded with the harness outside Unity,
        // which reproduced all five first): RunOfThree 7c5db250f946c26c2f2a378973961187,
        // HollowColossus d6fa519ece39570f3ce015156e0f49ad,
        // RimeWarden 1727afc8528eec5c827ad58daf1de3c0,
        // VeilTyrant 793d9f7a401b2eda1d1871de8f5a6435,
        // CinderSwarm e3c4e3b5e0093287f8bfb90e16a2c316.
        // Retired with the Epics' defaults on 22 Dec (re-recorded with the harness outside Unity,
        // which reproduced all five first): RunOfThree 33de7ce82599a40720d133574270763f,
        // HollowColossus a72766b1631f5d969bd5cabbcc0164f5,
        // RimeWarden 5b54759acca7e15e3447e8ca07f22ef8,
        // VeilTyrant bb4366e3d856f9d16294056a36ab4032.
        // Retired with Gate Slam as Thorne's default, 29 Dec (re-recorded with the harness outside Unity,
        // which reproduced all five first): RunOfThree d612ea89e94187fe2bad51d6ace206bf,
        // HollowColossus 358bff308c7b8d5dded08ee2227c6c47,
        // RimeWarden 122a1c25aff99e6af4f30fb3bb24c877,
        // VeilTyrant 1835bee2c5413465660d67cfa2f35184,
        // CinderSwarm adbf44c8d5473b05fe9b01c5064903b7.
        public const string RunOfThree = "4e2dfadb560b27f306b72019c452db7d";
        public const string HollowColossus = "507a55ebc0dfd0ef1474a2f53045ad77";
        public const string RimeWarden = "50c44069789a0db25e5f5f9d9e42159a";
        public const string VeilTyrant = "34a7ab55a6a34dc0c2d79af3030c6148";
        public const string CinderSwarm = "f237f44cb7d7323e095fa3af1dd0e865";
    }

    public class ParityTests
    {
        [Test] public void RunOfThree() => Assert.AreEqual(FingerprintHashes.RunOfThree, HeroesBot.FingerprintHash(null));
        [Test] public void HollowColossus() => Assert.AreEqual(FingerprintHashes.HollowColossus, HeroesBot.FingerprintHash(0));
        [Test] public void RimeWarden() => Assert.AreEqual(FingerprintHashes.RimeWarden, HeroesBot.FingerprintHash(1));
        [Test] public void VeilTyrant() => Assert.AreEqual(FingerprintHashes.VeilTyrant, HeroesBot.FingerprintHash(2));
        [Test] public void CinderSwarm() => Assert.AreEqual(FingerprintHashes.CinderSwarm, HeroesBot.FingerprintHash(3));
    }
}
