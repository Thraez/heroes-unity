using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Heroes.Presentation
{
    /// <summary>What a phone needs that the Editor and the Windows player do not: the frame rate and the screen kept awake.</summary>
    public static class PhoneRules
    {
        public const int FrameRate = 60;

        // A phone runs at 30 unless asked. The rules step in fixed 1/60 whatever the frame rate, so this is only about smoothness.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!Application.isMobilePlatform) return;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameRate;
        }

        /// <summary>The screen stays on while a fight runs (a player may think for a while), else the phone's own setting.</summary>
        public static int Sleep(bool fighting) => fighting ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
    }

    /// <summary>What is in front when the back button is pressed, and what the press then does.</summary>
    public enum BackFrom { Fight, BossSelect, TeamPick, Pause, Results, Settings, Lab, BossInfo, Discoveries, Chapter, Join, Choice, Heroes, Hero, Daily }
    public enum BackTo { Pause, Chapter, AskQuit, BossSelect, TeamPick, Fight, CloseSheet, CloseSettings, CloseLab, CloseBossInfo, CloseDiscoveries, Later, Stay, CloseHeroes, CloseHero, CloseDaily }

    /// <summary>The Android back button (Escape on a keyboard): one step back from wherever the player is. journey: the journey page is the first page, not the boss page. It never leaves the game without asking.</summary>
    public static class BackButton
    {
        public static BackTo Next(BackFrom from, bool sheetOpen, bool midFight, bool journey = false)
        {
            if (sheetOpen) return BackTo.CloseSheet;
            switch (from)
            {
                case BackFrom.Settings: return BackTo.CloseSettings;
                case BackFrom.Lab: return BackTo.CloseLab;
                case BackFrom.BossInfo: return BackTo.CloseBossInfo;
                case BackFrom.Discoveries: return BackTo.CloseDiscoveries;
                case BackFrom.Heroes: return BackTo.CloseHeroes;
                case BackFrom.Hero: return BackTo.CloseHero;
                case BackFrom.Daily: return BackTo.CloseDaily;
                case BackFrom.Pause: return BackTo.Fight;
                case BackFrom.Chapter: return midFight ? BackTo.Fight : BackTo.AskQuit;   // the journey is the first page
                case BackFrom.TeamPick: return midFight ? BackTo.Fight : BackTo.BossSelect;
                case BackFrom.BossSelect: return midFight ? BackTo.TeamPick : journey ? BackTo.Chapter : BackTo.AskQuit;   // mid-fight it was opened from the team screen
                case BackFrom.Results: return BackTo.TeamPick;
                case BackFrom.Join: return BackTo.Later;
                case BackFrom.Choice: return BackTo.Stay;   // a choice of heroes is made, never dismissed
                default: return BackTo.Pause;
            }
        }
    }

    /// <summary>
    /// Touch on the board and the hero cards: how far a finger may wobble before it counts as a drag, and one finger at a
    /// time. A second finger that lands while the first is down is ignored until it lifts, so a resting thumb never swaps.
    /// </summary>
    public sealed class TouchGuard
    {
        /// <summary>Screen pixels for a distance given at 160 dots per inch. Never less than the given number, so a desktop screen keeps it as it is.</summary>
        public static float Px(float at160, float dpi) => at160 * Mathf.Clamp(dpi / 160f, 1f, 4f);

        PointerEventData first; readonly List<PointerEventData> barred = new List<PointerEventData>();

        /// <summary>A finger went down. False: another one is still down, and this press does nothing. The event system clears pointerPress as a finger lifts.</summary>
        public bool Down(PointerEventData e)
        {
            barred.RemoveAll(x => x == e || x.pointerPress == null);
            if (first != null && first != e && first.pointerPress != null) { barred.Add(e); return false; }
            first = e; return true;
        }

        /// <summary>The finger lifted: the next one may press.</summary>
        public void Up(PointerEventData e) { if (first == e) first = null; }

        /// <summary>True when this finger's drag, lift or click counts.</summary>
        public bool Counts(PointerEventData e) => !barred.Contains(e);
    }

    /// <summary>
    /// The one place that fits the 1080 x 2400 design to the screen: as large as it goes inside the safe area (clear of the
    /// camera cutout and the gesture bar), centred there. The fight (HeroesGame.PlayFit) and the menus (UiFrameFit) both ask
    /// here, so they always line up, and effects follow because they are drawn inside the fight's play rect.
    /// </summary>
    public static class ScreenFit
    {
        public const float W = 1080, H = 2400;

        /// <summary>The safe area of this screen as shares of it, 0 to 1 from the bottom left.</summary>
        public static Rect Safe => Share(Screen.safeArea, Screen.width, Screen.height);

        /// <summary>A safe area in pixels as shares of the screen. One that makes no sense (empty, or under half the screen) counts as the whole screen.</summary>
        public static Rect Share(Rect px, float w, float h)
        {
            if (w <= 0 || h <= 0) return new Rect(0, 0, 1, 1);
            float x0 = Mathf.Clamp01(px.xMin / w), x1 = Mathf.Clamp01(px.xMax / w), y0 = Mathf.Clamp01(px.yMin / h), y1 = Mathf.Clamp01(px.yMax / h);
            if (x1 - x0 < 0.5f || y1 - y0 < 0.5f) return new Rect(0, 0, 1, 1);
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary>Scale of the design in a parent of this size, and how far its centre sits from the parent's centre.</summary>
        public static float Fit(Vector2 parent, Rect safe, out Vector2 centre)
        {
            centre = new Vector2((safe.center.x - 0.5f) * parent.x, (safe.center.y - 0.5f) * parent.y);
            return Mathf.Min(parent.x * safe.width / W, parent.y * safe.height / H);
        }

        /// <summary>What is left round the design, in parent units: left, bottom, right, top.</summary>
        public static Vector4 Margins(Vector2 parent, Rect safe)
        {
            float k = Fit(parent, safe, out var c), w = (parent.x - W * k) * 0.5f, h = (parent.y - H * k) * 0.5f;
            return new Vector4(w + c.x, h + c.y, w - c.x, h - c.y);
        }
    }

    /// <summary>
    /// Plain bars over whatever is left round the design on another screen shape or beside a cutout. Full-screen flashes and
    /// cut-ins reach past the design, so without the bars they would spill into the gap. No bars at 1080 x 2400.
    /// </summary>
    public sealed class ScreenBars : MonoBehaviour
    {
        RectTransform parent; readonly RectTransform[] bars = new RectTransform[4];

        public static ScreenBars Create(Transform canvas, int order, Color colour)
        {
            var root = UiKit.Rect(canvas, "ScreenBars"); UiKit.Stretch(root);
            var c = root.gameObject.AddComponent<Canvas>(); c.overrideSorting = true; c.sortingOrder = order;
            var b = root.gameObject.AddComponent<ScreenBars>(); b.parent = root;
            for (int i = 0; i < 4; i++)
            {
                var r = b.bars[i] = UiKit.Img(root, "Bar" + i, colour).rectTransform;
                // 0 left, 1 bottom, 2 right, 3 top: each lies along its own edge
                r.anchorMin = new Vector2(i == 2 ? 1 : 0, i == 3 ? 1 : 0); r.anchorMax = new Vector2(i == 0 ? 0 : 1, i == 1 ? 0 : 1);
                r.pivot = new Vector2(i == 2 ? 1 : 0, i == 3 ? 1 : 0); r.anchoredPosition = Vector2.zero; r.sizeDelta = Vector2.zero;
            }
            return b;
        }

        void LateUpdate()
        {
            var s = parent.rect.size; if (s.x <= 0 || s.y <= 0) return;
            var m = ScreenFit.Margins(s, ScreenFit.Safe);
            for (int i = 0; i < 4; i++)
            {
                bool on = m[i] > 0.5f; if (bars[i].gameObject.activeSelf != on) bars[i].gameObject.SetActive(on);
                var size = i % 2 == 0 ? new Vector2(m[i], 0) : new Vector2(0, m[i]);
                if (on && bars[i].sizeDelta != size) bars[i].sizeDelta = size;
            }
        }
    }
}
