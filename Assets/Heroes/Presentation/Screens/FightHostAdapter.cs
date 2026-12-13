using System;
using System.Collections.Generic;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// IFightHost over the existing HeroesGame. It sets the game's seed, team, boss and lab fields and calls StartGame(), holds
    /// the fight by switching the HeroesGame component off (its Update runs the rules and the effects), and raises FightOver
    /// when it sees Game.over in its own Update.
    ///
    /// Not carried by HeroesGame today: Level, Rank, Contracts, Mode and a free-pick (colour, pick) team. They need a
    /// HeroesGame.StartWith(GameOptions) hook, to be added by the lead in a partial class. That is a one-line change here:
    /// replace the body of Begin() with game.StartWith(o). Until then those four options are ignored and a free-pick team
    /// falls back to the pick index of each slot.
    /// </summary>
    public sealed class FightHostAdapter : MonoBehaviour, IFightHost
    {
        public HeroesGame game;
        bool paused, pendingPause; GameOptions pendingStart; Game watched; bool raised;

        public event Action<Game> FightOver;
        public Game Game => game != null ? game.Game : null;

        public void Bind(HeroesGame g) { game = g; }

        public void StartFight(GameOptions o)
        {
            if (game == null) return;
            if (!game.Started) { pendingStart = o; return; }   // HeroesGame has not built its UI yet; start on the first Update after it has
            bool wasOff = !game.enabled;
            if (wasOff) game.enabled = true;       // StartGame needs the component running; the pause is put back below
            Begin(o);
            raised = false; watched = game.Game;
            if (paused) ApplyPause(true);
        }

        /// <summary>The single call that hands the options to the fight. Replace its body with game.StartWith(o) once that hook exists.</summary>
        void Begin(GameOptions o)
        {
            game.seed = o.Seed;
            game.team = PickIndexes(o.Team);
            game.boss = o.Boss.HasValue ? o.Boss.Value : -1;
            game.lab = LabKeys(o.Lab);
            game.StartGame();
        }

        static int[] PickIndexes(TeamPick[] t)
        {
            if (t == null || t.Length == 0) return new[] { 1, 1, 1, 1, 1 };
            var r = new int[t.Length]; for (int i = 0; i < r.Length; i++) r[i] = t[i].Pick; return r;
        }

        static string LabKeys(Lab lab)
        {
            if (lab == null) return "";
            var l = new List<string>();
            foreach (var f in typeof(Lab).GetFields()) if (f.FieldType == typeof(bool) && (bool)f.GetValue(lab)) l.Add(f.Name);
            return string.Join(",", l);
        }

        public bool Paused
        {
            get => paused;
            set { paused = value; ApplyPause(value); }
        }

        void ApplyPause(bool on)
        {
            if (game == null) return;
            // HeroesGame builds its UI in Start(); switching it off before that would stop Start from ever running.
            if (on && !game.Started) { pendingPause = true; return; }
            pendingPause = false;
            game.enabled = !on;
        }

        void Update()
        {
            if (pendingStart != null && game != null && game.Started) { var o = pendingStart; pendingStart = null; StartFight(o); }
            if (pendingPause && game != null && game.Started) ApplyPause(true);
            var g = Game; if (g == null) return;
            if (!ReferenceEquals(g, watched)) { watched = g; raised = false; }
            if (g.over && !raised) { raised = true; FightOver?.Invoke(g); }
        }
    }
}
