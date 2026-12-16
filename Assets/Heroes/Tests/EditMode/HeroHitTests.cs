using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using Look = Heroes.Presentation.HeroHitTuning.Look;

namespace Heroes.Tests.EditMode
{
    /// <summary>The table of the heroes' own hits (HeroHitTuning): every hero has one, the sheets are there, and no two heroes of one element hit the same way.</summary>
    public class HeroHitTests
    {
        static HeroHitTuning New() => ScriptableObject.CreateInstance<HeroHitTuning>();

        static void Check(Look k, string who)
        {
            if (k.sheet == "") { Assert.IsTrue(FxArt.Usable(k.bits) && k.count > 0, who + " shows nothing"); return; }
            var f = FxArt.Flip(k.sheet); Assert.IsNotNull(f, who + ": no such sheet " + k.sheet); Assert.IsTrue(FxArt.Usable(k.sheet), who + ": " + k.sheet + " is missing");
            Assert.AreEqual(FxArt.Tintable(k.sheet), k.tint != Color.white, who + ": a grey sheet needs a tint, a painted one takes none");
            if (f.loop) Assert.Greater(k.life, 0, who + ": a loop needs a length");
            Assert.LessOrEqual(k.width, k.sheet == "flip-finisher" || k.sheet == "flip-portal-swirl" ? 800 : 512, who + " is drawn past twice its cell");
            Assert.LessOrEqual(k.life, 1.2f, who);
            if (k.bits != "") Assert.IsTrue(FxArt.Usable(k.bits) && k.count > 0, who + ": " + k.bits);
        }

        [Test]
        public void EveryHeroHasALookOfTheirOwn()
        {
            var u = New(); int heroes = 0;
            for (int c = 0; c < Data.Heroes.Length; c++)
            {
                var seen = new List<(string who, Look k)>();
                foreach (var h in Data.Heroes[c])
                {
                    heroes++; var looks = u.Boss(h.Sp.Kind);
                    if (h.Sp.Kind == "frenzy") { Assert.AreEqual(0, looks.Length, "time stands still: nothing moves"); continue; }
                    Assert.That(looks.Length, Is.InRange(1, 2), h.Name + " (" + h.Sp.Kind + ")");
                    foreach (var k in looks) Check(k, h.Name);
                    foreach (var k in u.Others(h.Sp.Kind)) Check(k, h.Name + ", beside the hit");
                    foreach (var other in seen)
                        Assert.IsTrue(other.k.sheet != looks[0].sheet || (Mathf.Max(other.k.width, looks[0].width) / Mathf.Min(other.k.width, looks[0].width) > 1.25f && other.k.bits != looks[0].bits), h.Name + " hits like " + other.who);
                    seen.Add((h.Name, looks[0]));
                }
            }
            Assert.AreEqual(17, heroes); Check(u.brannRaised, "Brann, raised");
            Object.DestroyImmediate(u);
        }

        [Test]
        public void VessasIsTheLargestFireHit()
        {
            var u = New();
            foreach (var k in new[] { u.pyra[0], u.brann[0] }) Assert.Greater(u.vessa[0].width, k.width * 1.5f);
            Object.DestroyImmediate(u);
        }
    }
}
