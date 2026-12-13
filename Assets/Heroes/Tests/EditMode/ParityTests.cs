// Parity with the JS prototype: the careful/careless bot's fingerprint (the `node heroes-bot.cjs fp` output) must hash to
// the same md5 as the JS one. The hashes were taken from lane-game-vfx (branch heroes-vfx) on 13 Dec 2026. If the JS rules
// change on purpose, port the change and update the hash; Tools/parity/run-parity.sh compares full event traces too.
using System.Security.Cryptography;
using System.Text;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class ParityTests
    {
        static string Fp(int? boss)
        {
            var sb = new StringBuilder();
            var bot = new HeroesBot { Boss = boss, Log = s => sb.Append(s).Append('\n') };
            bot.Fingerprint();
            using (var md5 = MD5.Create())
            {
                var h = md5.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                var o = new StringBuilder(); foreach (var b in h) o.Append(b.ToString("x2")); return o.ToString();
            }
        }

        [Test] public void RunOfThree() => Assert.AreEqual("e4c62290f93e2e2d7dbee073e1d00593", Fp(null));
        [Test] public void HollowColossus() => Assert.AreEqual("a645088fe76670ff0a914e940fb5300e", Fp(0));
        [Test] public void RimeWarden() => Assert.AreEqual("74c923b7f8a3c2361ed54f6e09d669fb", Fp(1));
        [Test] public void VeilTyrant() => Assert.AreEqual("898b975b9074068e5c9a3675055683d7", Fp(2));
        [Test] public void CinderSwarm() => Assert.AreEqual("43c3e7c8c8f6d9d7ca5b00a0afd3f19a", Fp(3));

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
