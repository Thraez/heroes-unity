using Heroes.Logic;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// bloom (Lio Briarshot, Overgrowth, in bloom). Every gem of the most common colour turns into another living hero's
    /// colour, drawn at random by the rules. Feed's storyboard with two changes of knowledge.
    /// Wind-up: feed's bow, leaves and thorn arrow. The arrow dives into the gems of the most common colour (all five
    /// colours counted, hero pieces left out, ties to the lowest colour, as the rules count), which the view can know
    /// before the hit; the colour they turn into is drawn at random, so the thorns that close on them are a neutral bone
    /// colour (BloomTuning), not a guess.
    /// Impact (0.9) and result: feed's, coloured from the event's <c>to</c> and <c>ally</c>: the lash to the boss, the
    /// growth wave whose flowers open in that colour, and the vine to the first living hero of that colour with a flower on
    /// its card. When nothing turned (the event has no <c>to</c>), no gem grows and no vine runs. The cast note names the
    /// two colours. A Lab preview guesses the first living ally of another colour.
    /// </summary>
    public sealed class Bloom : Feed
    {
        public override string Kind => "bloom";

        static ConvertTuning neutral; static ConvertTuning neutralFrom; static BloomTuning neutralBy;

        /// <summary>Convert's look with its marks leaning to the neutral colour: a runtime copy, the asset is never written.</summary>
        protected override ConvertTuning MarkTuning()
        {
            var src = Tuning<ConvertTuning>.I; var b = Tuning<BloomTuning>.I;
            if (neutral != null && neutralFrom == src && neutralBy == b) return neutral;
            if (neutral != null) Object.Destroy(neutral);
            neutral = Object.Instantiate(src); neutral.hideFlags = HideFlags.DontSave;
            neutral.markColour = Color.Lerp(src.markColour, b.mark, b.markTint);
            neutralFrom = src; neutralBy = b;
            return neutral;
        }

        // the board is frozen during the cine: the source colour and its cells are the ones the rules will pick
        protected override void Scan(CineShot s)
        {
            targets.Clear(); from = -1; ally = -1; to = s.c;
            var g = s.G; if (g == null || g.gems == null) return;
            int n = 0;
            for (int c = 0; c < 5; c++)
            {
                int k = 0; for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == c && Rules.HeroAt(g, j) < 0) k++;
                if (k > n) { n = k; from = c; }
            }
            // the target is the rules' random draw; this guess only colours a Lab preview (the impact reads the event)
            for (int i = 0; i < g.team.Length; i++)
                if (i != s.slot && g.team[i].Hp > 0 && g.team[i].C != from) { to = g.team[i].C; ally = i; break; }
            int cap = s.sp != null && s.sp.Pow > 0 ? (int)s.sp.Pow : int.MaxValue;
            if (from >= 0) for (int j = 0; j < g.gems.Length && targets.Count < cap; j++) if (g.gems[j] == from && Rules.HeroAt(g, j) < 0) targets.Add(j);
            land = Centre(targets);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            base.Impact(s, sp);
            AbilityNotes.Show(s, sp);
        }
    }
}
