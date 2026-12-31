using System;
using System.Collections.Generic;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// IFightHost over the existing HeroesGame. It starts fights with HeroesGame.StartWith (all eight options), holds the fight
    /// with HeroesGame.Paused, and raises FightOver when it sees Game.over in its own Update.
    /// </summary>
    public sealed class FightHostAdapter : MonoBehaviour, IFightHost
    {
        public HeroesGame game;
        bool paused; GameOptions pendingStart; Game watched; bool raised;
        // Lab previews from boss select (no fight running): a quiet stand-in fight behind the panel, with default boss and team.
        // Nothing the player saved is read or written; it is closed when the Lab closes (or a real fight starts).
        bool standIn, previewed; int standReadyFrame; System.Func<bool> pendingPreview; float pendingUntil, previewAt;

        public event Action<Game> FightOver;
        public Game Game => game != null ? game.Game : null;

        public void Bind(HeroesGame g)
        {
            if (game != null) { game.Seen -= OnSeen; game.SwapRefused -= OnRefused; }
            game = g;
            if (g != null) { g.ShowOwnEndPanel = false; g.Seen += OnSeen; g.SwapRefused += OnRefused; }
        }

        // ---- the tutorial and hints ----
        public event Action<GameEvent> FightEvent;
        public event Action<string> SwapRefused;
        void OnSeen(GameEvent e) { if (!standIn) FightEvent?.Invoke(e); }
        void OnRefused(string msg) { if (!standIn) SwapRefused?.Invoke(msg); }

        public RectTransform PartRect(FightPart part, int index)
        {
            if (game == null || !game.UiReady) return null;
            switch (part)
            {
                case FightPart.Cell: return game.CellPart(index);
                case FightPart.Hero: return index >= 0 && index < 5 ? game.HeroRect(index) : null;
                case FightPart.BossLine: return game.BossLinePart;
                case FightPart.BreakBar: return game.BreakBarPart;
                case FightPart.BossElement: return game.BossElementPart;
                case FightPart.AbilityPanel: return game.AbilityBarPart;
                default: return game.BoardPart;
            }
        }

        public string Place { get => game != null ? game.Place : null; set { if (game != null) game.Place = value; } }
        bool hideTrait;
        public bool HideTrait { get => hideTrait; set { hideTrait = value; if (game != null) game.HideTrait = value; } }
        public void CoverBoxes(RectTransform line) { if (game != null) game.BoxCover = line; }

        public void SetInputGate(Func<int, int, bool> swap, Func<int, bool> fire)
        {
            if (game == null) return;
            game.SwapGate = swap; game.FireGate = fire;
        }

        public bool MessagesWait
        {
            get => game != null && game.MessagesWait;
            set { if (game != null) game.MessagesWait = value; }
        }

        public bool MessageShowing => game != null && game.MessageShowing;

        // A test button (Lab, Testing and the pause menu). The Lab's stand-in fight is never changed.
        public bool Cheat(FightCheat what) { if (!standIn) Discoveries.Stop(); return !standIn && PlayLog.Act("cheat", (int)what, -1, () => FightCheats.Apply(Game, what), new System.Collections.Generic.Dictionary<string, object> { ["cheat"] = what.ToString() }); }

        public bool Settled
        {
            get
            {
                var g = Game;
                return g != null && !g.over && Rules.CanSwap(g) && !game.Busy && !game.InputHeld && BossStage.InFlight == null && !game.Paused;
            }
        }

        public void StartFight(GameOptions o)
        {
            if (game == null) return;
            if (!game.UiReady) { pendingStart = o; return; }   // HeroesGame has not built its UI yet; start on the first Update after it has
            standIn = false; Haptics.StandIn = false; pendingPreview = null; previewed = false;
            game.SwapGate = null; game.FireGate = null;   // a new fight starts with no tutorial limits; the tutorial sets its own
            game.NoLog = false;
            game.StartWith(o);
            Heroes.Presentation.Audio.HeroesAudio.PlayMusic(Heroes.Presentation.Audio.MusicId.Fight);
            raised = false; watched = game.Game;
            game.Paused = paused;
        }

        public bool PreviewCutscene(string kind) { return Preview(() => game.Director != null && game.Director.Cine != null && game.Director.Cine.Preview(kind)); }

        public bool PreviewAllCutscenes() { return Preview(() => game.Director != null && game.Director.Cine != null && game.Director.Cine.PreviewAll()); }

        public bool PreviewBossAttack(string kind) { return Preview(() => BossStage.PreviewAttack(kind)); }

        /// <summary>Runs a preview now, or (on a stand-in fight that has only just started) as soon as the fight and the boss view exist.</summary>
        bool Preview(System.Func<bool> play)
        {
            if (game == null) return false;
            if (standIn && (Time.frameCount < standReadyFrame || !game.UiReady || game.Game == null))
            {
                pendingPreview = play; pendingUntil = Time.unscaledTime + 3f; return true;
            }
            bool ok = play();
            if (ok) { previewed = true; previewAt = Time.unscaledTime; }
            else if (standIn) { pendingPreview = play; pendingUntil = Time.unscaledTime + 3f; return true; }
            return ok;
        }

        public bool StandIn => standIn;

        public void StartStandIn()
        {
            if (game == null) return;
            if (standIn && game.Game != null && !game.Game.over) return;   // keep the one already behind the Lab
            var team = new TeamPick[5]; for (int i = 0; i < 5; i++) team[i] = TeamPick.Of(1);
            var o = new GameOptions { Seed = 7, Team = team, Mode = "moves", Lab = new Lab(), Contracts = new string[0], Boss = 0, Level = 1, Rank = 0 };
            pendingStart = null;
            if (!game.UiReady) { pendingStart = o; standIn = true; Haptics.StandIn = true; raised = true; standReadyFrame = Time.frameCount + 3; return; }
            game.SwapGate = null; game.FireGate = null;
            game.NoLog = true;
            game.StartWith(o);
            standIn = true; Haptics.StandIn = true; raised = true; watched = game.Game; previewed = false; pendingPreview = null;
            standReadyFrame = Time.frameCount + 3;
            game.Paused = paused;
        }

        public void EndStandIn()
        {
            if (!standIn) return;
            standIn = false; Haptics.StandIn = false; pendingPreview = null; previewed = false;
            if (game != null) game.Paused = true;
        }

        /// <summary>True from the press of a preview button until its cutscene or boss beat is over.</summary>
        public bool PreviewRunning
        {
            get
            {
                if (pendingPreview != null) return true;
                if (!previewed) return false;
                if (Time.unscaledTime - previewAt < 0.5f) return true;
                return CineOn || (game != null && game.Busy) || BossStage.InFlight != null;
            }
        }

        bool CineOn { get { var d = game != null ? game.Director : null; return d != null && d.Cine != null && d.Cine.Active; } }

        public float CheerTime => game != null ? game.CheerTime : -1;

        public bool Busy => game != null && game.Busy;

        public bool Paused
        {
            get => paused;
            set { paused = value; if (game != null) game.Paused = value; }
        }

        void Update()
        {
            if (pendingStart != null && game != null && game.UiReady)
            {
                var o = pendingStart; pendingStart = null;
                if (standIn) { standIn = false; StartStandIn(); } else StartFight(o);
            }
            if (pendingPreview != null && game != null && game.UiReady && game.Game != null && Time.frameCount >= standReadyFrame && !paused)
            {
                if (pendingPreview()) { pendingPreview = null; previewed = true; previewAt = Time.unscaledTime; }
                else if (Time.unscaledTime > pendingUntil) pendingPreview = null;
            }
            var g = Game; if (g == null) return;
            if (!ReferenceEquals(g, watched)) { watched = g; raised = false; }
            // The results timer starts when the cutscene is over, so an ability kill is seen out before the results (heroes.html 859).
            bool defeatShowing = g.over && g.won && game.Director?.Boss?.ShowingDefeat == true;
            if (g.over && !raised && !CineOn && !defeatShowing) { raised = true; FightOver?.Invoke(g); }
        }
    }
}
