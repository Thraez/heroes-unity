using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Presentation;

namespace Heroes.Tests.EditMode
{
    /// <summary>The shared menu parts: what they do on a tap, and the sizes every screen relies on.</summary>
    public class MenuPartsTests
    {
        GameObject host;
        [SetUp] public void SetUp() { host = new GameObject("PartsHost", typeof(RectTransform)); }
        [TearDown] public void TearDown() { Object.DestroyImmediate(host); }

        [Test]
        public void AToggleRowCanBeRefusedAndShowsItsState()
        {
            UiToggleRow row = null; bool allow = false; var seen = new List<bool>();
            row = UiParts.ToggleRow(host.transform, "k", "Label", "Help", false, v => { seen.Add(v); if (v && !allow) row.Set(false); });
            row.button.onClick.Invoke();
            Assert.IsFalse(row.Value, "the third contract must stay off"); Assert.IsFalse(row.row.bar.gameObject.activeSelf);
            allow = true; row.button.onClick.Invoke();
            Assert.IsTrue(row.Value); Assert.IsTrue(row.row.bar.gameObject.activeSelf);
            CollectionAssert.AreEqual(new[] { true, true }, seen);
        }

        [Test]
        public void AChoiceReportsOnlyRealChanges()
        {
            var seen = new List<string>();
            var row = UiParts.ChoiceRow(host.transform, "k", "Label", "", new[] { "a", "b" }, new[] { "One", "Two" }, "a", v => seen.Add(v));
            row.choice.options[0].button.onClick.Invoke(); Assert.IsEmpty(seen);
            row.choice.options[1].button.onClick.Invoke(); row.choice.options[1].button.onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "b" }, seen); Assert.AreEqual("b", row.Current);
            row.Set("a"); Assert.AreEqual("a", row.Current); Assert.AreEqual(1, seen.Count, "a refresh is not a tap");
        }

        // A part that asks for spare height stretches when its neighbours are short; a button under 96 px is hard to hit.
        [Test]
        public void PartsKeepTheirHeightAndButtonsAreBigEnough()
        {
            var t = host.transform; var taps = new List<RectTransform>(); var all = new List<RectTransform>();
            foreach (UiStyle s in System.Enum.GetValues(typeof(UiStyle))) taps.Add(UiParts.Button(t, "Go", s, null, UiIcon.Play, true).rt);
            taps.Add(UiParts.IconButton(t, UiIcon.Info, null).rt);
            taps.Add(UiParts.LinkRow(t, "Label", null, UiIcon.Gear, null).rt);
            taps.Add(UiParts.ToggleRow(t, "k", "Label", null, true, null).rt);
            var step = UiParts.StepperRow(t, "k", "Label", null, 0, 10, 5, null); taps.Add(step.minus.rt); taps.Add(step.plus.rt);
            taps.Add(UiParts.Choice(t, new[] { "a", "b" }, null, "a", null).options[0].rt);
            foreach (var rt in taps) Assert.GreaterOrEqual(LayoutUtility.GetMinHeight(rt), 96, rt.name);
            all.AddRange(taps); all.Add(step.rt); all.Add(UiParts.Title(t, "Title", "Sub").rt); all.Add(UiParts.Section(t, "Section", "3").rt); all.Add(UiParts.Pill(t, "Pill").rt);
            all.Add(UiParts.Card(t, "Card", 300).rt); all.Add(UiParts.Stat(t, "Health", "115").rt); all.Add(UiParts.StatTile(t, "Health", "115").rt); all.Add(UiParts.Stars(t, 2).rt);
            all.Add(UiParts.Portrait(t, 96).rt); all.Add(UiParts.Bar(t, Color.white, 0.5).rt); all.Add(UiParts.RowBox(t, "Row"));
            foreach (var rt in all) Assert.AreEqual(0, LayoutUtility.GetFlexibleHeight(rt), rt.name);
        }
    }
}
