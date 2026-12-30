using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Setting "Leftover specials go off": the fight is won and the last boss falls, and the blasts and prisms the player left on
    /// the board go off one after another: prisms first, then blasts from the last row up. Only a picture: the rules are read, never
    /// written, and no event is made, so nothing reaches the numbers, the play log or a replay. A gem that is gone is only
    /// hidden (<see cref="Gone"/>). Nothing falls in after it. Hero pieces stay: the heroes are cheering.
    /// </summary>
    public sealed class Leftovers
    {
        /// <summary>One special going off: when (seconds after the first), where, what it is, and the gems it takes with it, itself first.</summary>
        public sealed class Shot
        {
            public float at, pitch; public int cell, kind, colour; public bool sound;
            public readonly List<int> cells = new List<int>(), colours = new List<int>();
        }

        readonly HeroesFx fx; readonly bool[] gone = new bool[FightLayout.MostCells]; List<Shot> plan; int next; float sinceWon, sinceFall, end; bool off, looked, calm;
        public Leftovers(HeroesFx fx) { this.fx = fx; }

        /// <summary>A new fight starts. <paramref name="never"/>: not in this one (the tutorial, the Lab's stand-in).</summary>
        public void Reset(bool never) { off = never; System.Array.Clear(gone, 0, 25); plan = null; next = 0; sinceWon = sinceFall = end = 0; looked = false; }

        /// <summary>The gem of this cell has gone off or was taken by one that did.</summary>
        public bool Gone(int j) => j >= 0 && j < FightLayout.Cells && gone[j];
        /// <summary>From the win until the last one has left the board. False when there are none, and after a skip.</summary>
        public bool Playing => plan != null;
        /// <summary>How many have gone off so far (tests).</summary>
        public int Fired => next;

        /// <summary>The player taps: the ones left stay as they are.</summary>
        public void Skip() { plan = null; }

        /// <summary>What goes off and when. Reads the fight only. Empty with no special on the board.</summary>
        public static List<Shot> Plan(Game g, LeftoverTuning k)
        {
            var o = new List<Shot>(); if (g == null || g.gems == null || g.sg == null) return o;
            // prisms first, while their colour is still there to take; then the blasts from the last row up, so they climb
            for (int kind = 2; kind >= 1; kind--)
                for (int r = 4; r >= 0; r--) for (int c = 0; c < 5; c++)
                    { int j = r * 5 + c; if (g.sg[j] == kind && Free(g, j)) o.Add(new Shot { cell = j, kind = kind, colour = g.gems[j] }); }
            if (o.Count == 0) return o;
            float step = Step(o.Count, k), up = o.Count < 2 ? 1 : Mathf.Min(k.pitchStep, Mathf.Pow(k.pitch.y / k.pitch.x, 1f / (o.Count - 1))), quiet = -9;
            var waits = new HashSet<int>(); foreach (var s in o) waits.Add(s.cell); var taken = new HashSet<int>();
            for (int i = 0; i < o.Count; i++)
            {
                var s = o[i]; s.at = i * step; s.pitch = k.pitch.x * Mathf.Pow(up, i);
                if (s.sound = s.at - quiet >= k.soundGap) quiet = s.at;
                waits.Remove(s.cell); Take(s, g, s.cell, taken);
                // one that another reaches keeps its own moment, as in play
                bool Can(int j) => !taken.Contains(j) && !waits.Contains(j) && Free(g, j);
                if (s.kind == 1) { for (int j = 0; j < FightLayout.Cells; j++) if ((j / 5 == s.cell / 5 || j % 5 == s.cell % 5) && Can(j)) Take(s, g, j, taken); continue; }
                // a prism whose colour is gone takes the one the board has most of (Rules)
                int best = s.colour, most = 0; var n = new int[5]; for (int j = 0; j < FightLayout.Cells; j++) if (Can(j)) n[g.gems[j]]++;
                if (n[best] == 0) for (int c = 0; c < 5; c++) if (n[c] > most) { most = n[c]; best = c; }
                s.colour = best; for (int j = 0; j < FightLayout.Cells; j++) if (Can(j) && g.gems[j] == best) Take(s, g, j, taken);
            }
            return o;
        }

        /// <summary>Seconds from one to the next with <paramref name="n"/> of them.</summary>
        static float Step(int n, LeftoverTuning k) => n < 2 ? 0 : Mathf.Max(0, Mathf.Min(k.gap, (k.most - k.each) / (n - 1)));
        /// <summary>Seconds the whole of it takes, the last one's light included.</summary>
        public static float Length(int n, LeftoverTuning k) => n <= 0 ? 0 : Mathf.Min(k.most, Step(n, k) * (n - 1) + k.each);

        // a gem with nothing of the boss on it, and no hero
        static bool Free(Game g, int j) => g.gems[j] >= 0 && g.gems[j] < 5 && (g.piece == null || g.piece[j] == null) && (g.hpc == null || g.hpc[j] < 0);
        static void Take(Shot s, Game g, int j, HashSet<int> taken) { taken.Add(j); s.cells.Add(j); s.colours.Add(g.gems[j]); }

        /// <summary>One frame, on real time so a freeze does not stretch it.</summary>
        public void Tick(float dt)
        {
            var g = fx.G; if (off || g == null || !g.over || !g.won) return;
            var k = Tuning<LeftoverTuning>.I;
            if (!looked)
            {
                looked = true; if (!SettingsStore.I.GetBool(HeroesSettings.Leftovers)) return;
                plan = Plan(g, k); if (plan.Count == 0) { plan = null; return; }
                calm = fx.S.feel != null && fx.S.feel.reducedMotion; end = k.startAfter + (calm ? k.calmFade : Length(plan.Count, k));
            }
            if (plan == null) return;
            sinceWon += dt; var p = UnityEngine.InputSystem.Pointer.current;
            if (p != null && p.press.wasPressedThisFrame && sinceWon >= k.tapAfter) { Skip(); return; }
            bool falls = fx.Boss != null && fx.Boss.Dead;
            if (!falls) { if (sinceWon > k.latest && !fx.Cine.Active) Skip(); return; }
            sinceFall += dt; float t = sinceFall - k.startAfter;
            while (plan != null && next < plan.Count && t >= (calm ? 0 : plan[next].at)) Fire(plan[next++], k);
            if (sinceFall >= end) plan = null;
        }

        void Fire(Shot s, LeftoverTuning k)
        {
            if (calm)
            {
                gone[s.cell] = true; var gem = BoardLook.Gem(s.colour, s.kind);
                if (gem != null) fx.S.Sprite(FxLayer.BoardFx, gem, HeroesFx.Cell(s.cell), Vector2.one * 176, Color.white, FxMat.Alpha(), k.calmFade, (it, p) => it.img.color = new Color(1, 1, 1, 1 - p), 0, true);
                if (next == 1) Sound(s, k); return;
            }
            foreach (int j in s.cells) gone[j] = true;
            BoardLook.Leftover(fx.Board, s, k); if (s.sound) Sound(s, k);
        }

        static void Sound(Shot s, LeftoverTuning k)
        {
            bool prism = s.kind == 2; HeroesAudio.Play(prism ? SoundId.Prism : SoundId.Blast, s.pitch, prism ? k.volume.y : k.volume.x, HeroesAudio.PanFor(s.cell % 5 / 4f), 0);
            Haptics.Hit(prism ? k.buzz.y : k.buzz.x);
        }
    }
}
