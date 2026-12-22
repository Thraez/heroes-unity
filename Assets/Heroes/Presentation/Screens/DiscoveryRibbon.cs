using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The small ribbon in the fight the first time a card of the Discoveries page is found: "Discovered" and the name, about
    /// two seconds, one at a time. It sits in the band between the boss's side notes and the heroes, where it covers no hero
    /// face, boss plate or board, and takes no taps. It waits while a menu is open or a cutscene plays. No sound of its own.
    /// With Reduced motion it only fades.
    /// </summary>
    public sealed class DiscoveryRibbon
    {
        readonly Queue<string> waiting = new Queue<string>();
        readonly RectTransform rt, frame; readonly CanvasGroup group; readonly TextMeshProUGUI word, name;
        float age = -1; Vector2 home;

        /// <summary>The name on show, or null.</summary>
        public string Showing { get; private set; }
        public int Waiting => waiting.Count;
        public bool Visible => Showing != null && rt.gameObject.activeSelf && group.alpha > 0.01f;
        /// <summary>Seconds it has been up, for tests.</summary>
        public float Age => age;
        public RectTransform Rect => rt;

        public DiscoveryRibbon(RectTransform frame)
        {
            this.frame = frame; var k = Tuning<DiscoveriesTuning>.I; var m = Tuning<MenuTuning>.I;
            var back = UiKit.Img(frame, "DiscoveryRibbon", new Color(0.05f, 0.06f, 0.1f, 0.92f), UiKit.Rounded(k.ribbonSize.y * 0.5f)); rt = back.rectTransform; back.raycastTarget = false;
            rt.anchorMin = rt.anchorMax = k.ribbonAt; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = k.ribbonSize; home = Vector2.zero; rt.anchoredPosition = home;
            var rim = UiKit.Img(rt, "Rim", m.goldDim, UiParts.Ring(k.ribbonSize.y * 0.5f, 3)); UiKit.Stretch(rim.rectTransform); rim.raycastTarget = false;
            var row = UiKit.Rect(rt, "Row"); UiKit.Stretch(row, 24, 0, 24, 0); var h = UiKit.Horz(row, 14, 0, TextAnchor.MiddleCenter);
            h.childForceExpandHeight = false; h.childForceExpandWidth = false;
            word = UiParts.Text(row, "Discovered", m.smallFont, m.gold, true, TextAlignmentOptions.Left, true); word.fontStyle |= FontStyles.UpperCase; word.characterSpacing = 6;
            name = UiParts.Fitted(row, "", m.smallFont + 6, m.white, true, TextAlignmentOptions.Left);
            foreach (var t in new[] { word, name }) t.raycastTarget = false;
            group = rt.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false; group.alpha = 0;
            rt.gameObject.SetActive(false);
        }

        public void Enqueue(DiscoveryEntry x) { if (x != null) waiting.Enqueue(x.Name); }

        /// <summary>Moves on by dt. ready: nothing is in the way (a real fight, no menu, no cutscene). The clock only runs while it is.</summary>
        public void Tick(float dt, bool ready, bool reduced = false)
        {
            var k = Tuning<DiscoveriesTuning>.I;
            if (Showing == null)
            {
                if (!ready || waiting.Count == 0) return;
                Showing = waiting.Dequeue(); name.text = Showing; age = 0; rt.gameObject.SetActive(true); rt.SetAsLastSibling();
            }
            if (!ready) { group.alpha = 0; return; }
            age += dt; float slide = Mathf.Max(0.01f, k.ribbonSlide), life = Mathf.Max(slide * 2 + 0.1f, k.ribbonSeconds);
            float a = Mathf.Clamp01(age / slide) * Mathf.Clamp01((life - age) / slide);
            group.alpha = a; rt.anchoredPosition = home + (reduced ? Vector2.zero : new Vector2(0, (1 - Mathf.Clamp01(age / slide)) * -24f));
            if (age >= life) { Showing = null; age = -1; group.alpha = 0; rt.gameObject.SetActive(false); }
        }

        /// <summary>Clears what waits and hides what shows (a new fight).</summary>
        public void Clear() { waiting.Clear(); Showing = null; age = -1; group.alpha = 0; rt.gameObject.SetActive(false); }
    }
}
