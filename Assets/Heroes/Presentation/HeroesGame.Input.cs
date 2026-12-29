using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// Fight input: swap by tap or drag, the boss-attack input gate and its held swap, blocked messages, stash drop,
    /// tap hero to fire, swap places drag. Ports heroes.html 2350-2390 and 963 (parity-checklist section 3).
    /// </summary>
    public sealed partial class HeroesGame
    {

        // Gate open time after the boss event starts (seconds), from FX_T in heroes.html 790-799 and vfx-spec section 4.
        // Piece placing and the mega fizzle never gate.
        static float GateOpen(string kind)
        {
            switch (kind)
            {
                case "strike": return 0.55f;
                case "sweep": return 0.75f;   // the last hero is hit at 0.70 (HeroesFxTuning.sweepStep)
                case "frost": return 0.80f;
                case "slash": return 0.65f;
                case "silence": return 0.50f;
                case "drain": return 0.75f;
                case "mega": return 1.10f;
                default: return 0f;
            }
        }

        const float SwapHoldLife = 1.5f;     // a held swap is dropped after this long
        static float PlacesDragPx => TouchGuard.Px(12f, Screen.dpi);   // swap places: screen px a press on a card must travel; less is a tap
        readonly TouchGuard touch = new TouchGuard();   // one finger at a time on the board and the cards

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
            var more = swapMore; swapMore = null;
            return PlayLog.Act("swap", a, b, () => Rules.SwapGems(g, a, b), more);
        }

        /// <summary>Play log extras for the next TrySwap: held by the boss-hit gate, the swap preview, finger time.</summary>
        System.Collections.Generic.Dictionary<string, object> swapMore;
        bool swapWasHeld; float pressAt = -1;
        /// <summary>True when the next stage of the fight should not be logged (the Lab's stand-in fight).</summary>
        public bool NoLog;

        /// <summary>The tutorial's limits on player input (null: no limit). A refused swap or tap is dropped quietly.</summary>
        public System.Func<int, int, bool> SwapGate;
        public System.Func<int, bool> FireGate;
        /// <summary>A player swap was refused; the message it showed. Only player swaps, never TrySwap.</summary>
        public event System.Action<string> SwapRefused;

        void Refuse(string msg) { Haptics.Refused(); Banner(msg, Color.white); SwapRefused?.Invoke(msg); }

        /// <summary>A player swap (tap or drag): holds under the gate, says why a swap is refused (heroes.html gemSwap).</summary>
        void GemSwap(int a, int b)
        {
            if (g == null) return;
            if (g.cine != null || CineLocked) { selected = -1; return; }   // a cutscene plays (or a Lab preview): dropped, never held
            if (SwapGate != null && !SwapGate(a, b)) { selected = -1; heldOn = false; return; }   // the tutorial wants another swap
            if (GateHeld) { selected = a; heldOn = true; heldA = a; heldB = b; heldT = FxClock.RealT; return; }
            heldOn = false;
            if (!Rules.BoardFree(g)) return;
            if (g.ice[a] != 0 || g.ice[b] != 0) { selected = -1; Refuse("Iced gems cannot move until they thaw or are matched"); return; }
            if (Rules.FixedCell(g, a) || Rules.FixedCell(g, b)) { selected = -1; Refuse("Shells and locked gems cannot move"); return; }
            swapMore = new System.Collections.Generic.Dictionary<string, object> { ["held"] = swapWasHeld, ["preview"] = HoldOn, ["press"] = pressAt >= 0 ? (object)System.Math.Round(Time.unscaledTime - pressAt, 3) : null };
            swapWasHeld = false;
            if (!TrySwap(a, b)) { if (Director != null && Director.Board != null) Director.Board.SwapFail(a, b); Refuse("No match there"); }
        }

        /// <summary>Per frame: run the swap the gate held once the gate opens, if its first gem is still selected.</summary>
        void InputTick()
        {
            AimTick();
            if (Director != null && Director.Board != null)
            {
                Director.Board.Picked = selected;
                if (g == null || g.over || Paused || CineLocked) Director.Board.Finger = -1;
            }
            if (!heldOn) return;
            if (g == null || g.over || g.offer != null || g.cine != null || CineLocked || selected != heldA || FxClock.RealT - heldT >= SwapHoldLife) { heldOn = false; return; }
            if (GateHeld) return;
            heldOn = false; selected = -1; swapWasHeld = true; GemSwap(heldA, heldB);
        }

        void CellTapped(int i)
        {
            if (g == null) return;
            EnsureInput();
            if (g.cine != null || CineLocked) return;
            if (g.stash != null)
            {
                if (GateHeld) return;                                   // held while the boss attack plays
                if (PlayLog.Act("stash", i, -1, () => Rules.PlaceStash(g, i))) { selected = -1; return; }
            }
            if (selected < 0) { selected = i; return; }
            if (selected == i) { selected = -1; heldOn = false; return; }
            if (Rules.GemAdj(selected, i)) { int a = selected; selected = -1; GemSwap(a, i); return; }
            selected = i;
        }

        /// <summary>Swipe length in screen px: 0.45 of a cell, measured on screen so it holds at any resolution.</summary>
        float DragPx => (feel != null ? feel.dragCells : 0.45f) * CellPitch   // swipe: share of a cell pitch (HTML 2362)
             * (play != null ? Mathf.Abs(play.lossyScale.x) : 1f);

        /// <summary>The finger is on gem i (-1: on none). The gem lifts at once when it can move now.</summary>
        void ShowFinger(int i)
        {
            if (Director == null || Director.Board == null) return;
            bool can = i >= 0 && g != null && !Paused && !CineLocked && Rules.CanSwap(g) && g.ice[i] == 0 && !Rules.FixedCell(g, i);
            Director.Board.Finger = can ? i : -1;
        }

        void CellDragged(int i, Vector2 total)
        {
            if (g == null) return;
            int to = DragCell(i, total);
            selected = -1;
            if (to >= 0) GemSwap(i, to);
        }

        sealed class CellInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IDragHandler
        {
            public HeroesGame owner; public int index; bool done, aiming;
            void Start() { if (owner != null) owner.EnsureInput(); }   // builds the hero and boss input the first frame after the UI exists
            public void OnPointerDown(PointerEventData e) { if (owner.touch.Down(e)) { done = aiming = false; owner.pressAt = Time.unscaledTime; owner.ShowFinger(index); } }
            // a short swipe can end inside its own gem; that is still a swipe, not a tap on top of it
            public void OnPointerClick(PointerEventData e) { if (!done && !owner.Paused && owner.touch.Counts(e)) owner.CellTapped(index); }
            public void OnDrag(PointerEventData e) { Swipe(e, false); }
            // on a slow frame a flick moves and lifts between two frames, and no drag event comes: the lift settles it
            public void OnPointerUp(PointerEventData e) { Swipe(e, true); if (owner.touch.Counts(e)) owner.ShowFinger(-1); owner.touch.Up(e); }
            // With "Show what a swap does" on, the swap waits for the finger to lift; without it, it goes as soon as the drag is
            // long enough. A held swap lets go only when the finger comes well back, so it does not flicker at the edge.
            void Swipe(PointerEventData e, bool lift)
            {
                if (done || !owner.touch.Counts(e)) return;
                if (owner.Paused) { if (aiming) { done = true; owner.AimEnd(); } return; }
                var total = e.position - e.pressPosition; bool far = total.magnitude >= owner.DragPx * (aiming ? 0.7f : 1f);
                if (!far && !aiming) return;
                if (!lift && owner.HoldOn) { aiming = true; owner.ShowFinger(-1); owner.AimSwap(index, far ? owner.DragCell(index, total) : -1); return; }
                done = true; if (far) owner.CellDragged(index, total); owner.ShowFinger(-1); owner.AimEnd();
            }
        }

        // ---------------------------------------------------------------- heroes and boss

        /// <summary>Adds the pointer handlers on the hero cards (the boss tap that opens boss info lives in HeroesApp), and the per-frame pump. Safe to call twice; CellInput.Start calls it, so the lead does not have to.</summary>
        public void EnsureInput()
        {
            if (inputBuilt || play == null || heroes[0] == null || heroes[0].bg == null) return;
            inputBuilt = true;
            for (int i = 0; i < N; i++)
            {
                var v = heroes[i]; if (v == null || v.bg == null) continue;
                v.bg.raycastTarget = true;
                var hi = v.bg.gameObject.AddComponent<HeroInput>(); hi.owner = this; hi.slot = i;
                if (v.stripHit != null) { v.stripHit.raycastTarget = true; var si = v.stripHit.gameObject.AddComponent<HeroInput>(); si.owner = this; si.slot = i; }
            }
            gameObject.AddComponent<InputPump>().owner = this;
        }

        /// <summary>A cutscene is on screen or holding the rules (casts, and Lab previews). heroes.html cdLock: input is dropped, never buffered.</summary>
        bool CineLocked
        {
            get
            {
                var c = Director != null ? Director.Cine : null;
                return c != null && (c.Active || c.Holding);
            }
        }

        /// <summary>True while a boost offer or a cutscene owns the screen: the menus should not open the boss info over it.</summary>
        public bool Busy => g != null && (g.offer != null || CineLocked);

        bool InputOpen => g != null && !g.over && g.offer == null && g.cine == null && !CineLocked;

        int CardAt(Vector2 screen)
        {
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(play, screen, cam, out var p)) return -1;
            int c = Mathf.FloorToInt((p.x - BoardX) / CellPitch);
            return c >= 0 && c < N ? c : -1;
        }

        void HeroReleased(int from, Vector2 pressPos, Vector2 upPos)
        {
            // a plain tap shows the hero's ability in the panel over the lower boss scene; that alone never fires anything
            if (g != null && Mathf.Abs(upPos.x - pressPos.x) <= PlacesDragPx) PickAbility(from);
            if (!InputOpen) return;
            if (GateHeld) return;                                       // no swap places or tap to fire during a boss attack
            if (FireGate != null && !FireGate(from)) return;            // the tutorial wants something else
            int to = CardAt(upPos);
            if (g.lab.swapplaces && Mathf.Abs(upPos.x - pressPos.x) > PlacesDragPx && to >= 0 && to != from)
            {
                if (!PlayLog.Act("places", from, to, () => Rules.SwapPlaces(g, from, to)))
                    Banner(g.spUsed ? "Swap places is used until the boss attacks" : "Cannot swap places now", Color.white);
            }
            else if (g.lab.tapfire && Mathf.Abs(upPos.x - pressPos.x) <= PlacesDragPx) PlayLog.Act("fire", from, -1, () => Rules.FireHero(g, from));
        }

        sealed class HeroInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public HeroesGame owner; public int slot; Vector2 down;
            public void OnPointerDown(PointerEventData e) { if (owner.touch.Down(e)) down = e.position; }
            public void OnPointerUp(PointerEventData e)
            {
                if (owner.touch.Counts(e) && !owner.Paused) owner.HeroReleased(slot, down, e.position);
                owner.touch.Up(e);
            }
        }

        sealed class InputPump : MonoBehaviour
        {
            public HeroesGame owner;
            void Update() { if (owner != null) owner.InputTick(); }
        }
    }
}
