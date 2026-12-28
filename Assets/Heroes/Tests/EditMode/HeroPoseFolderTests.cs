using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>The folders in Resources/Poses: a hero's has every needed picture and point, so a new hero that was imported by halves shows here.</summary>
    public class HeroPoseFolderTests
    {
        static string Root => Application.dataPath + "/Heroes/Resources/Poses";

        static string[] HeroFolders()
        {
            var b = ScriptableObject.CreateInstance<BossPoseTuning>(); var bosses = new HashSet<string>(b.bosses.Select(l => l.slug)); UnityEngine.Object.DestroyImmediate(b);
            return Directory.GetDirectories(Root).Select(Path.GetFileName).Where(n => !bosses.Contains(n)).ToArray();
        }

        [Test]
        public void EveryHeroWithAFolderHasAllNeededPosesAndPoints()
        {
            HeroPoseLook.Forget();
            var k = ScriptableObject.CreateInstance<HeroPoseTuning>(); var names = new HashSet<string>(Heroes.Logic.Data.Heroes.SelectMany(c => c).Select(h => HeroArtLibrary.Slug(h.Name)));
            var folders = HeroFolders(); CollectionAssert.IsSupersetOf(folders, new[] { "vessa-coalheart", "mirel-tidecall", "thorne-mossback", "sola-brightstep", "wren-gloamweaver", "pyra-flint" });
            foreach (var slug in folders)
            {
                CollectionAssert.Contains(names, slug, "the folder names no hero");
                var l = HeroPoseLook.Find(slug); Assert.IsNotNull(l, slug + ": no points.json, or a point is missing");
                Assert.AreEqual(k.canvas, l.canvas, slug); Assert.That(l.scale, Is.InRange(0.5f, 1.5f), slug);
                Assert.That(l.hip.x, Is.InRange(0, 1024), slug); Assert.That(l.hip.y, Is.InRange(768, k.figureHeight), slug);
                float foot = l.hip.y + (k.canvas.y - k.hips.y) / l.scale; Assert.GreaterOrEqual(foot, k.figureHeight - 60, slug + ": the painted bottom would show above the ledge (set hip and scale in Tools/pose-art/heroes.json)");
                foreach (HeroPose p in Enum.GetValues(typeof(HeroPose)))
                {
                    string at = HeroPoseArt.PathOf(slug, p); bool file = File.Exists(Root + "/" + slug + "/" + HeroPoseLook.Names[(int)p] + ".png");
                    Assert.AreEqual(l.Needs(p), file, at + ": needed and there do not agree"); if (!file) continue;
                    var tex = Resources.Load<Texture2D>(at); Assert.IsNotNull(tex, at); Assert.AreEqual(768, tex.width, at); Assert.AreEqual(896, tex.height, at);
                    var pt = l.At(p); Assert.That(pt.scale, Is.InRange(0.5f, 1.5f), at);
                    foreach (var v in new[] { pt.head, pt.tip }) Assert.IsTrue(v.x > 0 && v.x < k.canvas.x && v.y > 0 && v.y < k.canvas.y, at + " " + v);
                }
            }
            UnityEngine.Object.DestroyImmediate(k);
        }

        [Test]
        public void TheSecondStrikeIsOptionalAndTheRestIsNot()
        {
            string Json(params string[] poses) => "{\"canvas\":{\"x\":1536,\"y\":1792},\"hip\":{\"x\":500,\"y\":1200},\"scale\":0.9,\"smear\":\"ground\",\"poses\":["
                + string.Join(",", poses.Select(p => "{\"pose\":\"" + p + "\",\"head\":{\"x\":700,\"y\":700},\"tip\":{\"x\":900,\"y\":300},\"scale\":1.1,\"shift\":-5}")) + "]}";
            var all = new[] { "base", "windup", "strike", "follow", "hurt", "down", "cheer" };
            var l = HeroPoseLook.Parse("x", Json(all)); Assert.IsNotNull(l); Assert.IsNull(l.At(HeroPose.Strike2)); Assert.IsFalse(l.Needs(HeroPose.Strike2)); Assert.IsFalse(l.Needs(HeroPose.IdleB));
            Assert.AreEqual(HeroPoseLook.Smear.Ground, l.smear); Assert.AreEqual(-5f, l.At(HeroPose.Strike).shift); Assert.AreEqual(1.1f, l.At(HeroPose.Down).scale, 0.001f);
            Assert.IsTrue(HeroPoseLook.Parse("x", Json(all.Append("strike2").ToArray())).Needs(HeroPose.Strike2));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no cheer")); Assert.IsNull(HeroPoseLook.Parse("x", Json(all.Take(6).ToArray())));
            Assert.AreEqual(Enum.GetValues(typeof(HeroPose)).Length, HeroPoseLook.Names.Length, "one file name a pose");
            CollectionAssert.DoesNotContain(Enum.GetNames(typeof(HeroPoseLook.Smear)), "Rings", "thin rings over the row read as stray lines");
        }
    }
}
