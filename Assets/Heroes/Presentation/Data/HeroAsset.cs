using System;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>One hero ability (the SpDef of the rules), editable in the Inspector.</summary>
    [Serializable]
    public sealed class AbilityData
    {
        public string name;
        [RuleWord(RuleWords.Kind), Tooltip("Rules kind: burn, nuke, revive, rekindle, siphon, healx, wash, nukex, rally, shield, convert, feed, stun, frenzy, forge, temper, selfshield, hex, ban, shatter, lastx, stash. Heroes > Data > Abilities switches the changed heroes between the old and new set. Do not change unless you also change the rules.")]
        public string kind;
        [TextArea(1, 4), Tooltip("Text shown to the player. #hit and #pow are replaced by the numbers below.")]
        public string text;
        [Tooltip("The kind-specific power: a shield size, a multiplier, a number of moves or seconds, a fraction. Meaning depends on the kind.")]
        public double pow;
        [Tooltip("The ability's own hit, in multiples of the hero's attack (ATKs).")]
        public double hit;
        [Tooltip("Second number for revive: the share of health the rest of the team heals.")]
        public double rest;
        [Tooltip("Heal per matching gem, as a fraction of team health (Riptide).")]
        public double heal;
        [Tooltip("Ramp kinds (surge, swell, stoke): how many of your moves the effect lasts. 0 on other kinds.")]
        public double moves;
        [Tooltip("Ramp kinds: the most it can grow (gems counted; stoke: extra moves of burning). 0 means no cap.")]
        public double cap;
    }

    /// <summary>
    /// A hero's numbers and look, editable in the Inspector. The numbers mirror HeroDef and SpDef in Logic/Data.cs; the
    /// catalog writes them back into the rules at start (HeroesCatalog.ApplyToLogic). Build or refresh with
    /// Heroes/Data/Build assets from code defaults.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Hero", fileName = "hero")]
    public sealed class HeroAsset : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Matches the rules entry by name. Do not rename.")] public string heroName;
        [Tooltip("File and art key: name lowercased, spaces to hyphens.")] public string slug;
        [Range(0, 4), Tooltip("Colour row: 0 Ember, 1 Tide, 2 Grove, 3 Sun, 4 Dusk.")] public int colour;
        [Range(0, 3), Tooltip("Position in the colour row. 3 is only picked with Free picks.")] public int pick;
        [Range(0, 3), Tooltip("Rarity: 0 Common, 1 Rare, 2 Epic, 3 Legendary. Sets the team cost.")] public int rarity;

        [Header("Numbers (same as the rules)")]
        [Min(1), Tooltip("Health at level 1.")] public double hp;
        [Min(0), Tooltip("The hit of a plain 3-match.")] public double atk;
        [Min(1), Tooltip("Ability bar size. A plain 3-match adds 1.")] public double need;
        [RuleWord(RuleWords.Passive), Tooltip("Passive: empty, or guard.")] public string passive;
        [RuleWord(RuleWords.Want), Tooltip("Want (Wants switch): big, hurt, column, chain, special, ability, or empty for none.")] public string want;
        public AbilityData ability = new AbilityData();

        [Header("Menu text")]
        [TextArea(1, 3), Tooltip("One plain sentence on what the ability does, for the team screen. Empty: the game writes it (MenuText). Numbers: #hit, #pow, #pow%, #rest%, #heal%, and #colour for the hero's gem colour.")]
        public string abilityLine = "";
        [Tooltip("The ability name that sentence was written for. Filled in for you. If the hero gets another ability, the sentence stops showing until you rewrite it and set this to the new name.")]
        public string abilityLineFor = "";

        [Header("Look")]
        [Tooltip("Colour for this hero's UI and effects.")] public Color accent = Color.white;
        [Min(0), Tooltip("Idle bob height in pixels.")] public float bobAmplitude = 4f;
        [Min(0), Tooltip("Idle bob speed, cycles per second.")] public float bobSpeed = 1.1f;
        [Range(0f, 0.1f), Tooltip("Idle breathing: how much the portrait scales up and down.")] public float breatheScale = 0.015f;
        [TextArea(2, 6), Tooltip("Designer note. Not used by the game.")] public string note;

        /// <summary>Editor bookkeeping: the code defaults this asset was last built from, so a refresh can tell what you changed.</summary>
        [HideInInspector] public string codeBaseline;

        /// <summary>Set every field from a rules hero. Presentation fields get their defaults.</summary>
        public void FillFromCode(HeroDef d, int c, int p)
        {
            heroName = d.Name; slug = HeroArtLibrary.Slug(d.Name); colour = c; pick = p; rarity = d.R;
            hp = d.Hp; atk = d.Atk; need = d.Need; passive = d.Passive ?? ""; want = d.Want ?? "";
            ability = new AbilityData { name = d.Sp.Name, kind = d.Sp.Kind, text = d.Sp.Text, pow = d.Sp.Pow, hit = d.Sp.Hit, rest = d.Sp.Rest, heal = d.Sp.Heal, moves = d.Sp.Moves, cap = d.Sp.Cap };
            accent = HexColour(Data.Cols[c].Col, Color.white);
            bobAmplitude = 4f; bobSpeed = 1.1f; breatheScale = 0.015f; note = "";
            abilityLine = ""; abilityLineFor = "";
        }

        /// <summary>Write the numbers into the rules hero. Name, colour and pick are only used to find it.</summary>
        public void WriteTo(HeroDef d)
        {
            d.R = rarity; d.Hp = hp; d.Atk = atk; d.Need = need;
            d.Passive = string.IsNullOrEmpty(passive) ? null : passive;
            d.Want = string.IsNullOrEmpty(want) ? null : want;
            var s = d.Sp; var a = ability ?? new AbilityData();
            s.Name = a.name; s.Kind = a.kind; s.Text = a.text; s.Pow = a.pow; s.Hit = a.hit; s.Rest = a.rest; s.Heal = a.heal; s.Moves = a.moves; s.Cap = a.cap;
        }

        // Warn when the name no longer finds a rules hero: the catalog then skips this asset and its numbers do nothing.
        void OnValidate()
        {
            if (string.IsNullOrEmpty(abilityLine)) abilityLineFor = "";
            else if (string.IsNullOrEmpty(abilityLineFor) && ability != null) abilityLineFor = ability.name;
            if (!string.IsNullOrEmpty(heroName) && !RuleWords.IsHeroName(heroName))
                Debug.LogWarning($"[Heroes] Hero asset '{name}': heroName '{heroName}' matches no hero in the rules, so the game ignores it. Use the exact rules name.", this);
        }

        public static Color HexColour(string hex, Color fallback) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
    }
}
