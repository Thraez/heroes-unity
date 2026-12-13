using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// Fight input: swap by tap or drag, the boss-attack input gate and its held swap, blocked messages, stash drop,
    /// tap hero to fire, swap places drag and boss tap. Ports heroes.html 2350-2390 and 963 (parity-checklist section 3).
    /// </summary>
    public sealed partial class HeroesGame
    {
        /// <summary>Raised when the boss area is tapped. HeroesApp opens boss info from it.</summary>
        public event System.Action BossTapped;

        // Gate open time after the boss event starts (seconds), from FX_T in heroes.html 790-799 and vfx-spec section 4.
        // Piece placing and the mega fizzle never gate.
        static float GateOpen(string kind)
        {
            switch (kind)
            {
                case "strike": return 0.55f;
                case "sweep": return 0.65f;
                case "frost": return 0.80f;
                case "slash": return 0.65f;
                case "silence": return 0.50f;
                case "drain": return 0.75f;
                case "mega": return 1.10f;
                default: return 0f;
            }
        }

        const float SwapHoldLife = 1.5f;     // a held swap is dropped after this long
        const float PlacesDragPx = 12f;      // swap places: screen px a press on a card must travel
        const float DragCells = 0.45f;       // swipe: fraction of a cell pitch (HTML 2362)

        float gateUntil;                     // real time (FxClock.RealT) when the boss beat opens input
        bool heldOn; int heldA, heldB; float heldT;
        bool inputBuilt;

        /// <summary>True while a boss attack plays and the Wait for boss hits setting is on. The lead wires InputHeld = GateHeld.</summary>
        bool GateHeld
        {
            get
            {
                if (g == null || g.mode == "timed") return false;
                if (FxClock.RealT >= gateUntil) return false;
                return SettingsStore.I.GetBool(HeroesSettings.Gate);
            }
        }

        /// <summary>Called first in Play(e): listens for the boss events that start the gate and the places toast.</summary>
        void InputSee(GameEvent e)
        {
            switch (e.T)
            {
                case "bossatk": gateUntil = Mathf.Max(gateUntil, FxClock.RealT + GateOpen(e.Str("kind"))); break;
                case "piece": if (e.Str("op") == "boom") gateUntil = Mathf.Max(gateUntil, FxClock.RealT + 0.40f); break;
                case "places":
                    {
                        int a = e.Int("a"), b = e.Int("b");
                        if (g != null && a >= 0 && b >= 0 && a < g.team.Length && b < g.team.Length)
                            Banner(FirstName(g.team[a].Name) + " and " + FirstName(g.team[b].Name) + " swap places", Color.white);
                        break;
                    }
                case "over": heldOn = false; break;
            }
        }

        static string FirstName(string n) { if (string.IsNullOrEmpty(n)) return ""; int i = n.IndexOf(' '); return i < 0 ? n : n.Substring(0, i); }

        // ---------------------------------------------------------------- swaps

        /// <summary>The one place a swap is asked for; tests come through here. Not gated and no messages: it is the rules call.</summary>
        public bool TrySwap(int a, int b)
        {
            selected = -1;
            if (g == null) return false;
            return Rules.SwapGems(g, a, b);
        }

        /// <summary>A player swap (tap or drag): holds under the gate, says why a swap is refused (heroes.html gemSwap).</summary>
        void GemSwap(int a, int b)
        {
            if (g == null) return;
            if (g.cine != null) { selected = -1; return; }                // a cutscene plays: dropped, never held
            if (GateHeld) { selected = a; heldOn = true; heldA = a; heldB = b; heldT = FxClock.RealT; return; }
            heldOn = false;
            if (!Rules.BoardFree(g)) return;
            if (g.ice[a] != 0 || g.ice[b] != 0) { selected = -1; Banner("Iced gems cannot move until they thaw or are matched", Color.white); return; }
            if (Rules.FixedCell(g, a) || Rules.FixedCell(g, b)) { selected = -1; Banner("Shells and locked gems cannot move", Color.white); return; }
            if (!TrySwap(a, b)) Banner("No match there", Color.white);
        }

        /// <summary>Per frame: run the swap the gate held once the gate opens, if its first gem is still selected.</summary>
        void InputTick()
        {
            if (!heldOn) return;
            if (g == null || g.over || g.offer != null || g.cine != null || selected != heldA || FxClock.RealT - heldT >= SwapHoldLife) { heldOn = false; return; }
            if (GateHeld) return;
            heldOn = false; selected = -1; GemSwap(heldA, heldB);
        }

        void CellTapped(int i)
        {
            if (g == null) return;
            EnsureInput();
            if (g.cine != null) return;
            if (g.stash != null)
            {
                if (GateHeld) return;                                   // held while the boss attack plays
                if (Rules.PlaceStash(g, i)) { selected = -1; return; }
            }
            if (selected < 0) { selected = i; return; }
            if (selected == i) { selected = -1; heldOn = false; return; }
            if (Rules.GemAdj(selected, i)) { int a = selected; selected = -1; GemSwap(a, i); return; }
            selected = i;
        }

        /// <summary>Swipe length in screen px: 0.45 of a cell, measured on screen so it holds at any resolution.</summary>
        float DragPx => DragCells * CellPitch * (play != null ? Mathf.Abs(play.lossyScale.x) : 1f);

        void CellDragged(int i, Vector2 total)
        {
            if (g == null || total.magnitude < DragPx) return;
            int r = i / N, c = i % N;
            if (Mathf.Abs(total.x) > Mathf.Abs(total.y)) c += total.x > 0 ? 1 : -1; else r += total.y > 0 ? -1 : 1;
            selected = -1;
            if (r < 0 || r >= g.GR || c < 0 || c >= N) return;
            GemSwap(i, r * N + c);
        }

        sealed class CellInput : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public HeroesGame owner; public int index; bool done;
            void Start() { if (owner != null) owner.EnsureInput(); }   // builds the hero and boss input the first frame after the UI exists
            public void OnPointerClick(PointerEventData e) { owner.CellTapped(index); }
            public void OnBeginDrag(PointerEventData e) { done = false; }
            public void OnDrag(PointerEventData e)
            {
                if (done) return;
                var total = e.position - e.pressPosition;
                if (total.magnitude >= owner.DragPx) { done = true; owner.CellDragged(index, total); }
            }
            public void OnEndDrag(PointerEventData e) { }
        }

        // ---------------------------------------------------------------- heroes and boss

        /// <summary>Adds the pointer handlers on the hero cards and a boss tap area, and the per-frame pump. Safe to call twice; CellInput.Start calls it, so the lead does not have to.</summary>
        public void EnsureInput()
        {
            if (inputBuilt || play == null || heroes[0] == null || heroes[0].bg == null) return;
            inputBuilt = true;
            for (int i = 0; i < N; i++)
            {
                var v = heroes[i]; if (v == null || v.bg == null) continue;
                v.bg.raycastTarget = true;
                var hi = v.bg.gameObject.AddComponent<HeroInput>(); hi.owner = this; hi.slot = i;
            }
            var go = new GameObject("BossTap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(play, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(40, 1650); rt.sizeDelta = new Vector2(1000, 700);
            var im = go.GetComponent<Image>(); im.color = new Color(0, 0, 0, 0); im.raycastTarget = true;
            go.AddComponent<BossInput>().owner = this;
            gameObject.AddComponent<InputPump>().owner = this;
        }

        bool InputOpen => g != null && !g.over && g.offer == null && g.cine == null;

        int CardAt(Vector2 screen)
        {
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(play, screen, cam, out var p)) return -1;
            int c = Mathf.FloorToInt((p.x - BoardX) / CellPitch);
            return c >= 0 && c < N ? c : -1;
        }

        void HeroReleased(int from, Vector2 pressPos, Vector2 upPos)
        {
            if (!InputOpen) return;
            if (GateHeld) return;                                       // no swap places or tap to fire during a boss attack
            int to = CardAt(upPos);
            if (g.lab.swapplaces && Mathf.Abs(upPos.x - pressPos.x) > PlacesDragPx && to >= 0 && to != from)
            {
                if (!Rules.SwapPlaces(g, from, to))
                    Banner(g.spUsed ? "Swap places is used until the boss attacks" : "Cannot swap places now", Color.white);
            }
            else if (g.lab.tapfire && Mathf.Abs(upPos.x - pressPos.x) <= PlacesDragPx) Rules.FireHero(g, from);
        }

        void BossReleased()
        {
            if (g == null || g.over || g.offer != null || g.cine != null) return;
            BossTapped?.Invoke();
        }

        sealed class HeroInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public HeroesGame owner; public int slot; Vector2 down;
            public void OnPointerDown(PointerEventData e) { down = e.position; }
            public void OnPointerUp(PointerEventData e) { owner.HeroReleased(slot, down, e.position); }
        }

        sealed class BossInput : MonoBehaviour, IPointerClickHandler
        {
            public HeroesGame owner;
            public void OnPointerClick(PointerEventData e) { owner.BossReleased(); }
        }

        sealed class InputPump : MonoBehaviour
        {
            public HeroesGame owner;
            void Update() { if (owner != null) owner.InputTick(); }
        }
    }
}
