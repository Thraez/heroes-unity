using System.Collections.Generic;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// How much each hero hurt the boss over a whole fight, counted from the rules events. The rules only keep the last five
    /// moves. Heroes are told apart by colour and pick, so a hero keeps its number when two heroes swap places.
    ///
    /// The rules swap the team at once, but the event comes a frame later, after hits made from the old slots. So this keeps
    /// its own list of who stands where and changes it when the "places" event arrives, and never asks the live team.
    /// </summary>
    public sealed class FightDamage
    {
        Game game;
        readonly int[] slots = new int[Data.Gemc];
        readonly Dictionary<int, double> byHero = new Dictionary<int, double>();

        /// <summary>Damage with no hero behind it (the rules give those hits slot -1).</summary>
        public double NoHero { get; private set; }
        /// <summary>All damage seen, heroes and no hero.</summary>
        public double Total { get; private set; }
        /// <summary>The most any one hero did. 0 when nobody did damage yet: check it before dividing by it or naming a top hitter.</summary>
        public double Top { get; private set; }

        static int Key(int colour, int pick) => colour * 100 + pick;

        /// <summary>Start again when this is another fight than the one being counted. Call it with the fight just started, before its events.</summary>
        public void Follow(Game g)
        {
            if (g == null || ReferenceEquals(g, game)) return;
            game = g; byHero.Clear(); NoHero = Total = Top = 0;
            for (int i = 0; i < slots.Length; i++) slots[i] = i < g.team.Length ? Key(g.team[i].C, g.team[i].Pick) : -1;
        }

        /// <summary>Count one rules event. Events must come in the order the rules made them.</summary>
        public void See(GameEvent e)
        {
            if (e == null || game == null) return;
            if (e.T == "places")
            {
                int a = e.Int("a"), b = e.Int("b");
                if (a < 0 || b < 0 || a >= slots.Length || b >= slots.Length) return;
                int was = slots[a]; slots[a] = slots[b]; slots[b] = was;
            }
            else if (e.T == "bosshit")
            {
                double d = e.Num("d"); int s = e.Int("slot");
                Total += d;
                if (s < 0 || s >= slots.Length) { NoHero += d; return; }
                byHero.TryGetValue(slots[s], out var sum); sum += d; byHero[slots[s]] = sum;
                if (sum > Top) Top = sum;
            }
        }

        /// <summary>Damage done by the hero of this colour and pick.</summary>
        public double Of(int colour, int pick) => byHero.TryGetValue(Key(colour, pick), out var d) ? d : 0;
        /// <summary>Damage done by a hero of the fight.</summary>
        public double Of(Hero h) => h == null ? 0 : Of(h.C, h.Pick);
        /// <summary>True when this hero did the most damage, and did any.</summary>
        public bool IsTop(Hero h) => Top > 0 && Of(h) >= Top;
    }
}
