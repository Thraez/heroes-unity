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

        public event Action<Game> FightOver;
        public Game Game => game != null ? game.Game : null;

        public void Bind(HeroesGame g) { game = g; if (g != null) g.ShowOwnEndPanel = false; }

        public void StartFight(GameOptions o)
        {
            if (game == null) return;
            if (!game.Started) { pendingStart = o; return; }   // HeroesGame has not built its UI yet; start on the first Update after it has
            game.StartWith(o);
            raised = false; watched = game.Game;
            game.Paused = paused;
        }

        public bool PreviewCutscene(string kind)
        {
            if (game == null || game.Director == null || game.Director.Cine == null) return false;
            return game.Director.Cine.Preview(kind);
        }

        public bool PreviewAllCutscenes()
        {
            if (game == null || game.Director == null || game.Director.Cine == null) return false;
            return game.Director.Cine.PreviewAll();
        }

        public bool PreviewBossAttack(string kind) { return game != null && BossStage.PreviewAttack(kind); }

        bool CineOn { get { var d = game != null ? game.Director : null; return d != null && d.Cine != null && d.Cine.Active; } }

        public bool Busy => game != null && game.Busy;

        public bool Paused
        {
            get => paused;
            set { paused = value; if (game != null) game.Paused = value; }
        }

        void Update()
        {
            if (pendingStart != null && game != null && game.Started) { var o = pendingStart; pendingStart = null; StartFight(o); }
            var g = Game; if (g == null) return;
            if (!ReferenceEquals(g, watched)) { watched = g; raised = false; }
            // The results timer starts when the cutscene is over, so an ability kill is seen out before the results (heroes.html 859).
            if (g.over && !raised && !CineOn) { raised = true; FightOver?.Invoke(g); }
        }
    }
}
