using System.Collections;
using System.Linq;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Labels share their outline material, and an edged number reuses the text objects of one that has ended.</summary>
    public class LabelReuse
    {
        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static int Outlines() => Resources.FindObjectsOfTypeAll<Material>().Count(m => m.name.Contains("(outline)") || m.name.Contains("(Instance)"));

        [UnityTest]
        public IEnumerator LabelsShareOneOutlineMaterial()
        {
            yield return FxCapture.Load(11, 0); yield return FxCapture.Frames(30); var n = FxCapture.Game.Director.Numbers; Color edge = new Color(0.1f, 0.2f, 0.3f);
            var a = n.Pop("one", new Vector2(500, 900), Color.white, 60, outline: edge).data as TextMeshProUGUI; yield return null; int before = Outlines();
            for (int i = 0; i < 20; i++) Assert.AreSame(a.fontSharedMaterial, (n.Pop("more", new Vector2(500, 900), Color.white, 60, outline: edge).data as TextMeshProUGUI).fontSharedMaterial);
            yield return null; Assert.AreEqual(before, Outlines(), "no material for each label");
            Assert.AreEqual(0.22f, a.outlineWidth, 0.001f); Assert.AreEqual((Color32)edge, a.outlineColor);
            var big = n.Pop("big", new Vector2(500, 900), Color.white, 90, outline: edge, finisher: true).data as TextMeshProUGUI; yield return FxCapture.Frames(3);
            Assert.AreNotSame(a.fontSharedMaterial, big.fontSharedMaterial, "a finisher's own look stays its own");
        }

        [UnityTest]
        public IEnumerator AnEdgedNumberReusesTheLastOnesText()
        {
            yield return FxCapture.Load(11, 0); yield return FxCapture.Frames(30); var n = FxCapture.Game.Director.Numbers;
            TextMeshProUGUI[] Copies(FxItem it) => it.go.GetComponentsInChildren<TextMeshProUGUI>(true).Where(t => t.name.StartsWith("text_")).ToArray();
            int made = Resources.FindObjectsOfTypeAll<TextMeshProUGUI>().Length; Assert.Greater(made, 54);
            for (int i = 0; i < 4; i++)
            {
                var it = n.Stamp("HIT " + i, new Vector2(500, 900), Color.red, 80, 0.3f); var c = Copies(it); Assert.AreEqual(9, c.Length); yield return FxCapture.Frames(3);
                Assert.IsTrue(c.All(t => t.isActiveAndEnabled && t.text == "HIT " + i), "they say the new words"); Assert.AreEqual("text_face", c[8].name, "the face lies on top");
                Assert.AreEqual((Color32)Color.red, (Color32)new Color(c[8].color.r, c[8].color.g, c[8].color.b)); Assert.AreEqual(9, c.Select(t => t.rectTransform.offsetMin).Distinct().Count(), "eight ways round and the middle");
                yield return FxCapture.Frames(30); Assert.IsFalse(it.Alive); Assert.IsTrue(c.All(t => t != null && !t.gameObject.activeInHierarchy), "put by, not thrown away");
            }
            Assert.LessOrEqual(Resources.FindObjectsOfTypeAll<TextMeshProUGUI>().Length, made + 1, "no new copies");
        }
    }
}
