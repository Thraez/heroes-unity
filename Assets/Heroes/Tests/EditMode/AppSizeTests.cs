using System.Collections.Generic;
using System.IO;
using Heroes.Editor;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>What keeps the phone app small without a visible loss (docs/app-size.md): the packing of every picture, and that only parts nobody sees are emptied.</summary>
    public class AppSizeTests
    {
        static IEnumerable<string> Art()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Heroes/Art", "Assets/Heroes/Resources" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (var root in new[] { ArtPostprocessor.ArtRoot, ArtPostprocessor.UiRoot, ArtPostprocessor.VfxRoot, ArtPostprocessor.PoseRoot }) if (path.StartsWith(root) && path.EndsWith(".png")) { yield return path; break; }
            }
        }

        [Test]
        public void EveryPictureHasTheAndroidSettingsOfItsKind()
        {
            int n = 0;
            foreach (var path in Art())
            {
                var want = ArtPostprocessor.Android(path); var has = ((TextureImporter)AssetImporter.GetAtPath(path)).GetPlatformTextureSettings("Android"); n++;
                Assert.IsFalse(ArtPostprocessor.HasPhysicsOutline((TextureImporter)AssetImporter.GetAtPath(path)), path);
                Assert.IsTrue(has.overridden && has.format == want.format && has.maxTextureSize == want.maxTextureSize && has.compressionQuality == want.compressionQuality, path + ": run Heroes > Art > Repack art for Android");
            }
            Assert.Greater(n, 400);
        }

        [Test]
        public void ACloseUpKeepsEveryRowItsBandShows()
        {
            var u = Tuning<CutinBeatTuning>.I; float wide = 1080 * u.widthScale, tall = Mathf.Min(2400 * u.heightOfScreen, 1080 * u.heightOfWidth); int n = 0;
            foreach (var e in HeroArtLibrary.I.heroes)
            {
                if (e.cutin == null) continue; float shape = e.cutin.rect.height / e.cutin.rect.width; var keep = ArtPostprocessor.KeptRows(e.slug, shape); n++;
                foreach (float zoom in new[] { u.zoomStart, u.zoomStart + u.zoomGain }) Within(e.slug, CutinBeat.SeenRows(e.slug, shape, wide, tall, zoom), keep);
            }
            Assert.AreEqual(20, n);
            var c = Tuning<CinderSwarmTuning>.I; Boss("cinder-swarm", 1080, c.cutinHeight, c.cutinCropW, c.cutinHeadV);
            var h = Tuning<ColossusTuning>.I; Boss("hollow-colossus", 1080, h.cutinHeight, h.cutinWidthShare, 1 - h.cutinEyeRow / 1024f);
            var r = Tuning<RimeWardenTuning>.I; Boss("rime-warden", r.cutinWidth, r.cutinHeight, r.cutinCropW, r.cutinEyeV);
            var f = Tuning<LastFolioTuning>.I; Boss("last-folio", f.cutinBand.x, f.cutinBand.y, f.cutinCrop.x, f.cutinEyeV);
            var v = Tuning<VeilTyrantTuning>.I; Boss("veil-tyrant", v.cutinWidth, v.cutinHeight, v.cutinCropW, 1 - v.cutinEyeRow / v.cutinImageRows);
        }

        [Test]
        public void MovedEyesRaiseTheImportVersion()
        {
            // The phone pictures were made with these rows. Unity does not import them again when a table in CutinBeat changes.
            int sum = 0; foreach (var e in HeroArtLibrary.I.heroes)
            {
                if (e.cutin == null) continue; var keep = ArtPostprocessor.KeptRows(e.slug, e.cutin.rect.height / e.cutin.rect.width);
                int n = 0; foreach (char c in e.slug) n = n * 31 + c; sum += n % 9973 * Mathf.RoundToInt(keep.x * 100) + n % 9949 * Mathf.RoundToInt(keep.y * 100);
            }
            Assert.AreEqual(-1231885, sum, "The rows a phone keeps of a close-up changed: raise ArtPostprocessor.GetVersion, then put this number here.");
        }

        // The same sums as PlayCutin in the boss files.
        static void Boss(string slug, float wide, float tall, float crop, float eye)
        {
            var sp = HeroArtLibrary.I.bosses.Find(b => b.slug == slug).cutin; float shape = sp.rect.height / sp.rect.width, part = tall / (wide * shape) * crop, low = Mathf.Clamp(eye - part / 2, 0, 1 - part);
            Within(slug, new Vector2(1 - low - part, 1 - low), ArtPostprocessor.KeptRows(slug, shape));
        }

        static void Within(string who, Vector2 seen, Vector2 keep)
        {
            Assert.Greater(seen.y - seen.x, 0.2f, who); Assert.Less(keep.y - keep.x, 0.75f, who);
            Assert.IsTrue(seen.x >= keep.x && seen.y <= keep.y, who + ": the band shows rows " + seen + " of the close-up and a phone keeps " + keep + ". Change ArtPostprocessor.KeptRows and raise its GetVersion.");
        }

        [Test]
        public void OnlySeeThroughBlocksFarFromTheFigureAreEmptied()
        {
            const int w = 50, h = 34, k = 6; var px = new Color32[w * h]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(200, 100, 50, 0);
            px[13 * w + 20].a = 1;   // the faintest pixel there is, in block 3, 2
            int n = ArtPostprocessor.EmptyUnseen(px, w, h, k); Assert.AreEqual(9 * 6 - 9, n);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool near = Mathf.Abs(x / k - 3) <= 1 && Mathf.Abs(y / k - 2) <= 1;
                    Assert.AreEqual(near ? 200 : 0, px[y * w + x].r, x + ", " + y);
                }
            Assert.AreEqual(1, px[13 * w + 20].a);
        }

        [Test]
        public void TheStrippingKeepsOurOwnCode()
        {
            string link = File.ReadAllText("Assets/Heroes/link.xml");
            foreach (var name in new[] { "Heroes.Logic", "Heroes.VFX", "Heroes.Presentation" }) StringAssert.Contains("<assembly fullname=\"" + name + "\" preserve=\"all\"/>", link);
        }
    }
}
