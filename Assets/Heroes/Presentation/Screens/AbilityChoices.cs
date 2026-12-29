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

        /// <summary>The Lab switches that change a hero's kit (KitTrials), as they stand now: what the menus describe a hero with.</summary>
        public static Lab KitLab(SettingsStore s) => s == null ? new Lab() : new Lab { rallyless = s.GetBool("rallyless"), tideheal = s.GetBool("tideheal"), twocolour = s.GetBool("twocolour"), bombonce = s.GetBool("bombonce"), bloomown = s.GetBool("bloomown"), countswap = s.GetBool("countswap"), mirelbuoy = s.GetBool("mirelbuoy"), oskabite = s.GetBool("oskabite") };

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
            foreach (var hero in HeroesSettings.PieceHeroes()) if (HeroesSettings.PieceKey(hero) == key) return hero;
            return null;
        }

        // ---- the same switch for the hero's piece on the board (Data.PieceOptions) ----

        /// <summary>The piece powers picked for a fight, from the live settings.</summary>
        public static PiecePick[] Pieces(SettingsStore s)
        {
            var l = new List<PiecePick>(); if (s == null) return l.ToArray();
            foreach (var hero in HeroesSettings.PieceHeroes()) { var p = Data.PieceOption(hero, s.GetString(HeroesSettings.PieceKey(hero))); if (p != null) l.Add(new PiecePick { Hero = hero, Key = p.Key }); }
            return l.ToArray();
        }
        /// <summary>The power a hero's piece has in the next fight: the one picked in the Lab, else the one in the data. Null for none.</summary>
        public static PiecePowerDef PieceOf(string hero, SettingsStore s) =>
            KitTrials.Piece(hero, s != null && Data.PieceOptions.ContainsKey(hero ?? "") ? Data.PieceOption(hero, s.GetString(HeroesSettings.PieceKey(hero))) : null, KitLab(s)) ?? Data.PiecePowerOf(hero);

        static bool IsPiece(string key) => key != null && key.StartsWith(HeroesSettings.PiecePrefix, StringComparison.Ordinal);
        /// <summary>DefaultLabel by setting key, for either switch.</summary>
        public static string DefaultLabelOf(string key)
        {
            string hero = HeroOfKey(key); return IsPiece(key) ? (Data.PiecePowerOf(hero)?.Name ?? "None") + " (default)" : DefaultLabel(hero);
        }
        /// <summary>The name a choice goes by in the ability switch. For a piece it is the power the choice gives under the Lab
        /// switches: 'twocolour' gives Pell's Tide Pool other words.</summary>
        public static string LabelOf(SettingInfo info, int i, Lab lab)
        {
            string id = info.choices[i], hero = HeroOfKey(info.key); bool first = id == HeroesSettings.AbilityDefault;
            var pick = IsPiece(info.key) ? Data.PieceOption(hero, id) : null; var p = IsPiece(info.key) ? KitTrials.Piece(hero, pick, lab) : null;
            if (p != null && !ReferenceEquals(p, pick)) return first ? p.Name + " (default)" : pick.Name + ": now " + p.Name;
            return first ? DefaultLabelOf(info.key) : info.choiceLabels != null && i < info.choiceLabels.Length ? info.choiceLabels[i] : id;
        }
        /// <summary>Describe by setting key, for either switch.</summary>
        public static string DescribeOf(string key, string id, Lab lab = null)
        {
            string hero = HeroOfKey(key); if (!IsPiece(key)) return Describe(hero, id, lab);
            var p = KitTrials.Piece(hero, Data.PieceOption(hero, id), lab) ?? Data.PiecePowerOf(hero); return p == null ? "" : p.Name + ": " + p.Text;
        }

        /// <summary>The name of the choice that keeps the hero's own ability: its ability name, marked as the default.</summary>
        public static string DefaultLabel(string hero)
        {
            var d = DefaultOf(hero);
            return (d != null && d.Sp != null && !string.IsNullOrEmpty(d.Sp.Name) ? d.Sp.Name : "Default") + " (default)";
        }

        /// <summary>One sentence on the ability a choice gives the hero, with its name in front.</summary>
        public static string Describe(string hero, string id, Lab lab = null)
        {
            var d = DefaultOf(hero); if (d == null || d.Sp == null) return "";
            var v = AbilitySets.VariantOf(hero, id);
            if (v == null) { d = KitTrials.Of(d, lab); return d.Sp.Name + ": " + MenuText.Ability(d); }
            var h = d.Clone(); h.Sp = v.sp.Clone(); h.Need = v.need; h = KitTrials.Of(h, lab);
            // the hero asset's own sentence is matched by ability name, and the variants share names with the new
            // abilities, so it is skipped here: it would describe the new one
            return h.Sp.Name + ": " + MenuText.Ability(h, null, null);
        }
    }
}
