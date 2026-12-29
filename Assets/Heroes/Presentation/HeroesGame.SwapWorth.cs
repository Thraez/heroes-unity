using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// "Show what a swap does": while the finger holds a swap, the gems wait in each other's places and a plate above them
    /// says what letting go is worth. Letting go swaps, pulling back does not. A quick flick swaps as before and shows nothing.
    /// </summary>
    public sealed partial class HeroesGame
    {
        int aimFrom = -1, aimAt = -1; bool aimRead; float aimSince;
        RectTransform worthPlate; CanvasGroup worthGroup; TextMeshProUGUI worthBig, worthSmall;

        bool WorthOn => SettingsStore.I.GetBool(HeroesSettings.SwapWorth);
        bool LandingOn => SettingsStore.I.GetBool(HeroesSettings.Landing);
        /// <summary>Either setting makes a drag hold the swap until the finger lifts; the plate with the damage needs its own.</summary>
        bool HoldOn => WorthOn || LandingOn;
        /// <summary>What the held swap would do, or null when none is held (read by tests).</summary>
        public SwapWorth Held { get; private set; }

        /// <summary>The swap the finger holds, when letting go would play it. Lab 'lure': the swarm leans that way.</summary>
        public bool HeldSwap(out int a, out int b) { a = aimFrom; b = aimAt; return aimFrom >= 0 && Held != null && Held.Ok; }

        /// <summary>The cell a drag from cell i points at, or -1 off the board.</summary>
        int DragCell(int i, Vector2 total)
        {
            int r = i / N, c = i % N;
            if (Mathf.Abs(total.x) > Mathf.Abs(total.y)) c += total.x > 0 ? 1 : -1; else r += total.y > 0 ? -1 : 1;
            return g == null || r < 0 || r >= g.GR || c < 0 || c >= N ? -1 : r * N + c;
        }

        void AimSwap(int from, int to)
        {
            if (from == aimFrom && to == aimAt) return;
            AimEnd(); if (to < 0) return;
            aimFrom = from; aimAt = to; aimRead = false; aimSince = FxClock.RealT; selected = -1;
        }

        void AimEnd()
        {
            if (aimFrom >= 0 && Director != null && Director.Board != null) Director.Board.AimEnd();
            aimFrom = aimAt = -1; aimRead = false; Held = null;
        }

        // Per frame: a held swap is read once the board is free, so a player may already hold the next one while gems still fall.
        void AimTick()
        {
            if (aimFrom >= 0 && (g == null || g.over || Paused)) AimEnd();
            if (aimFrom >= 0)
            {
                bool free = Rules.CanSwap(g) && !CineLocked && !GateHeld;
                if (!free && aimRead) { aimRead = false; Held = null; Director.Board.AimEnd(); }
                if (free && !aimRead)
                {
                    aimRead = true; Held = SwapWorth.Of(g, aimFrom, aimAt);
                    Director.Board.Aim(aimFrom, aimAt, Held.Ok, WorthOn ? Held.Cells : null);
                    if (LandingOn && Held.Ok) Director.Board.AimLandings(Held.Lands, PieceFace);
                    if (WorthOn) ShowWorth(Held);
                }
            }
            if (worthPlate == null) return;
            var tk = Tuning<HeroesGameHudTuning>.I;
            bool show = Held != null && WorthOn && FxClock.RealT - aimSince >= tk.worthDelay;
            worthGroup.alpha = Mathf.MoveTowards(worthGroup.alpha, show ? 1 : 0, Time.unscaledDeltaTime / Mathf.Max(0.01f, tk.worthFade));
            if (worthPlate.gameObject.activeSelf != worthGroup.alpha > 0) worthPlate.gameObject.SetActive(worthGroup.alpha > 0);
            if (show) worthPlate.SetAsLastSibling();
        }

        // The tile of the later of the two cells would cover the gem that slides into it. While a swap is held its tile is
        // clear (it still takes the touch), and a copy of it stands behind all the cells.
        Image aimTile;
        void AimTile(int j, CellView v)
        {
            int under = Director.Board.AimUnder;
            if (j == 0 && aimTile != null) aimTile.enabled = under >= 0;
            if (j != under) return;
            if (aimTile == null)
            {
                aimTile = Box(v.border.transform.parent, "AimTile", 0, 0, 192, 192, Color.white).GetComponent<Image>(); aimTile.raycastTarget = false;
                aimTile.transform.SetAsFirstSibling();
            }
            aimTile.enabled = true; aimTile.sprite = v.border.sprite; aimTile.type = v.border.type; aimTile.material = v.border.material;
            aimTile.rectTransform.anchoredPosition = v.border.rectTransform.anchoredPosition; aimTile.color = v.border.color;
            var c = v.border.color; c.a = 0; v.border.color = c;
        }

        void ShowWorth(SwapWorth w)
        {
            var tk = Tuning<HeroesGameHudTuning>.I;
            if (worthPlate == null)
            {
                worthPlate = Box(play, "SwapWorth", 0, 0, 100, 100, tk.worthBack);
                var im = worthPlate.GetComponent<Image>(); im.sprite = UiKit.Rounded(28); im.type = Image.Type.Sliced; im.raycastTarget = false;
                worthGroup = worthPlate.gameObject.AddComponent<CanvasGroup>(); worthGroup.alpha = 0; worthGroup.blocksRaycasts = false; worthGroup.interactable = false;
                worthBig = MakeText(worthPlate, "Big", 0, 0, 100, 60, tk.worthBigSize, TextAlignmentOptions.Center, tk.worthBigColour); worthBig.fontStyle = FontStyles.Bold;
                worthSmall = MakeText(worthPlate, "Small", 0, 0, 100, 40, tk.worthSmallSize, TextAlignmentOptions.Center, Color.white);
            }
            worthBig.text = WorthHead(w); worthSmall.text = w.Ok ? string.Join(" · ", WorthParts(w, g)) : "";
            bool two = worthSmall.text.Length > 0;
            float bh = tk.worthBigSize * 1.15f, sh = two ? tk.worthSmallSize * 1.3f : 0, pad = tk.worthPad;
            float wide = Mathf.Max(worthBig.GetPreferredValues(worthBig.text).x, two ? worthSmall.GetPreferredValues(worthSmall.text).x : 0) + 2 * pad * 1.6f, tall = bh + sh + 2 * pad;
            worthPlate.sizeDelta = new Vector2(wide, tall);
            worthBig.rectTransform.sizeDelta = new Vector2(wide, bh); worthBig.rectTransform.anchoredPosition = new Vector2(0, pad + sh);
            worthSmall.rectTransform.sizeDelta = new Vector2(wide, tk.worthSmallSize * 1.3f); worthSmall.rectTransform.anchoredPosition = new Vector2(0, pad);
            // above the finger: over the higher of the two cells, inside the screen
            Vector2 a = HeroesFx.Cell(aimFrom), b = HeroesFx.Cell(aimAt);
            float x = Mathf.Clamp((a.x + b.x) / 2 - wide / 2, 12, W - 12 - wide), y = Mathf.Max(a.y, b.y) + tk.worthLift;
            worthPlate.anchoredPosition = new Vector2(x, y);
        }

        static string WorthHead(SwapWorth w)
        {
            if (!w.Ok) return "No match";
            if (w.Wins) return "Beats the boss";
            return Mathf.RoundToInt((float)w.Damage).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " damage";
        }

        /// <summary>The short facts under the number, the ones that matter most first, four at most.</summary>
        public static List<string> WorthParts(SwapWorth w, Game g)
        {
            var l = new List<string>();
            if (w.Breaks) l.Add("Breaks the mega");
            if (w.Links > 1) l.Add("Chain " + w.Links);
            if (w.Fusion != null) l.Add(w.Fusion);
            else { if (w.Prisms > 0) l.Add(w.Prisms > 1 ? w.Prisms + " prisms" : "Prism"); if (w.Blasts > 0) l.Add(w.Blasts > 1 ? w.Blasts + " blasts" : "Blast"); }
            if (w.Marks > 0 && !w.Breaks) l.Add(w.Marks > 1 ? w.Marks + " marks" : "1 mark");
            foreach (int s in w.Pieces) { var p = Rules.PowerOf(g.team[s]); l.Add(p != null && !string.IsNullOrEmpty(p.Name) ? p.Name : FirstName(g.team[s].Name)); }
            foreach (int s in w.Ready) l.Add(FirstName(g.team[s].Name) + (g.lab.tapfire ? " ready" : " casts"));
            if (w.Size >= 4) l.Add("Match " + w.Size + ", x" + w.Mul);
            if (w.Makes > 0) l.Add(w.Makes == 2 ? "Makes a prism" : "Makes a blast");
            if (l.Count > 4) l.RemoveRange(4, l.Count - 4);
            return l;
        }
    }
}
