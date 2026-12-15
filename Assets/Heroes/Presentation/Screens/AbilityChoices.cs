using System;
using System.Collections.Generic;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The Lab's ability switch: which ability each hero with variants (AbilitySets) takes into the next fight. The choice is
    /// a Choice setting per hero (HeroesSettings.AbilityKey); "default" means the ability in the hero's data. The picks go into
    /// GameOptions.Abilities, so the rules use them on a copy of the hero and no hero asset or Data.Heroes entry is written.
    /// </summary>
    public static class AbilityChoices
    {
        /// <summary>The picks for a fight: one for every hero whose choice is a known variant. choiceOfHero gives the stored id by hero name.</summary>
        public static AbilityPick[] Picks(Func<string, string> choiceOfHero)
        {
            var l = new List<AbilityPick>();
            if (choiceOfHero == null) return l.ToArray();
            foreach (var hero in AbilitySets.VariantHeroes())
            {
                var v = AbilitySets.VariantOf(hero, choiceOfHero(hero));
                if (v != null) l.Add(v.Pick(hero));
            }
            return l.ToArray();
        }

        /// <summary>The picks from the live settings.</summary>
        public static AbilityPick[] Picks(SettingsStore s) => s == null ? new AbilityPick[0] : Picks(h => s.GetString(HeroesSettings.AbilityKey(h)));

        /// <summary>The hero's entry in the rules data, or null.</summary>
        public static HeroDef DefaultOf(string hero)
        {
            foreach (var col in Data.Heroes) foreach (var h in col) if (h.Name == hero) return h;
            return null;
        }

        /// <summary>The hero an ability setting key is for, or null when the key is not one.</summary>
        public static string HeroOfKey(string key)
        {
            foreach (var hero in AbilitySets.VariantHeroes()) if (HeroesSettings.AbilityKey(hero) == key) return hero;
            return null;
        }

        /// <summary>The name of the choice that keeps the hero's own ability: its ability name, marked as the new one.</summary>
        public static string DefaultLabel(string hero)
        {
            var d = DefaultOf(hero);
            return (d != null && d.Sp != null && !string.IsNullOrEmpty(d.Sp.Name) ? d.Sp.Name : "Default") + " (new)";
        }

        /// <summary>One sentence on the ability a choice gives the hero, with its name in front.</summary>
        public static string Describe(string hero, string id)
        {
            var d = DefaultOf(hero); if (d == null || d.Sp == null) return "";
            var v = AbilitySets.VariantOf(hero, id);
            if (v == null) return d.Sp.Name + ": " + MenuText.Ability(d);
            var h = d.Clone(); h.Sp = v.sp.Clone(); h.Need = v.need;
            // the hero asset's own sentence is matched by ability name, and the variants share names with the new
            // abilities, so it is skipped here: it would describe the new one
            return h.Sp.Name + ": " + MenuText.Ability(h, null, null);
        }
    }
}
