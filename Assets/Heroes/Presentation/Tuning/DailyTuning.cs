using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>One boss as today's fight meets it. The boss's own data is not touched.</summary>
    [Serializable]
    public sealed class DailyBoss
    {
        [Min(1), Tooltip("Its health.")] public double hp = 12000;
        [Min(0), Tooltip("How hard it hits: the damage multiplier of a single fight. The one dial for how hard a day with this boss is.")] public double dmg = 7;
        [Min(1), Tooltip("The moves the third star allows.")] public int stars = 40;
        public DailyBoss() { }
        public DailyBoss(double hp, double dmg, int stars) { this.hp = hp; this.dmg = dmg; this.stars = stars; }
    }

    /// <summary>
    /// Today's fight (Data/DailyRecipe.cs, Screens/DailyScreen.cs). A change to the first part changes the fights of every day,
    /// so phones with two versions of the game get two fights.
    /// </summary>
    public sealed class DailyTuning : TuningAsset
    {
        [Header("The fight of a day")]
        [Tooltip("The least team power of the five heroes (Common 1, Rare 2, Epic 3, Legendary 4).")] public int powerLeast = 10;
        [Tooltip("The most team power of the five heroes.")] public int powerMost = 14;
        [Tooltip("Rules switches that are on, whatever a player has set: the defaults of the game. The boss's own rule comes on top (ChapterData.Asks).")]
        public string on = "elements,teamup,break,pieces,fusion,heropieces,hpstart,chaintaper,combo,wounded,counter,roots,icewall,lure,curtain,fuselink,quickchain";
        [Tooltip("The bosses in the order of the boss list: Colossus, Warden, Tyrant, Swarm.")]
        public DailyBoss[] bosses = { new DailyBoss(15500, 7.9, 40), new DailyBoss(15500, 7.9, 40), new DailyBoss(17000, 10.8, 40), new DailyBoss(15500, 5.2, 40) };

        [Header("The page")]
        public float gap = 14;
        [Tooltip("Height of the boss card, and the share of its width the painting takes.")] public float bossCard = 470;
        public float bossPicture = 0.66f;
        [Tooltip("Width of the words on the boss card.")] public float bossWords = 520;
        [Tooltip("Height of a hero's card, and the width of the painting on it.")] public float heroCard = 240;
        public float heroPicture = 240;

        [Header("The way in, on the journey page and in Free play")]
        [Tooltip("Height of the slim card, and the size of the boss's face on it.")] public float entry = 112;
        public float entryFace = 84;
        [Tooltip("Size of the faces of the five heroes, where the card has the whole row.")] public float entryHero = 68;
        [Tooltip("Width it takes beside the star line of the journey page.")] public float entryWidth = 440;
    }
}
