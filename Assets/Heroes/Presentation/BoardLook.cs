using Heroes.Logic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The board's look: match pops by size and chain, blast kinds, spell, frost crystals and the gem sprites. BoardFx
    /// and HeroesGame call these hooks; the Basic versions in BoardFx are the plain fallback.
    /// </summary>
    public static class BoardLook
    {
        public static void Match(BoardFx b, GameEvent e) => b.MatchBasic(e);
        public static void Blast(BoardFx b, GameEvent e) => b.BlastBasic(e);
        public static void Spell(BoardFx b, GameEvent e) => b.SpellBasic(e);
        public static void Frost(BoardFx b, int j, float delay, HeroesPalette.BossCols pal) => b.FrostBasic(j, delay, pal);
        /// <summary>The gem sprite for colour c (0..4) and special sg (0 plain, 1 blast, 2 prism); null keeps the flat placeholder.</summary>
        public static Sprite Gem(int c, int sg) => null;
    }
}
