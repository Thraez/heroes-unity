using System;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>The solo (single boss fight) numbers of a boss, SoloDef in the rules.</summary>
    [Serializable]
    public sealed class SoloData
    {
        [Min(1), Tooltip("Boss health in a single fight.")] public double hp;
        [Min(0), Tooltip("Damage multiplier in a single fight.")] public double dmg;
        [Min(0), Tooltip("Par moves for a single fight (three stars at or under it).")] public int par;
    }

    /// <summary>The mega attack of a boss, MegaDef in the rules.</summary>
    [Serializable]
    public sealed class MegaData
    {
        public string name;
        [RuleWord(RuleWords.MegaKind), Tooltip("strike (one hero) or sweep (the whole team).")] public string kind;
        [Min(0), Tooltip("Damage multiplier on the normal hit.")] public double mul;
        [Min(1), Tooltip("Moves of charging before it lands.")] public int turns;
        [Min(0), Tooltip("Gems it ices when it lands.")] public int ice;
        [Tooltip("It also silences its target.")] public bool hush;
    }

    /// <summary>
    /// A boss's numbers and look, editable in the Inspector. The numbers mirror BossDef, MegaDef and SoloDef in Logic/Data.cs
    /// and are written back into the rules by HeroesCatalog.ApplyToLogic. The presentation colours use the element-true accents
    /// of the art direction, not the off-element logic colours.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Boss", fileName = "boss")]
    public sealed class BossAsset : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Matches the rules entry by name. Do not rename.")] public string bossName;
        [Tooltip("File and art key: name lowercased, hyphens, no leading the-.")] public string slug;
        [Range(0, 4), Tooltip("Element colour: 0 Ember, 1 Tide, 2 Grove, 3 Sun, 4 Dusk.")] public int element;
        [TextArea(1, 3), Tooltip("One short line on the boss select screen.")] public string line;
        [TextArea(1, 3), Tooltip("What makes this boss hard, one sentence for its card. Empty: the game writes it (MenuText). Numbers: #turns, #ice, #thaw, #hush, #drain%, #drainall%.")] public string hard = "";
        [RuleWord(RuleWords.Rule), Tooltip("Rule tag from the rules, such as topdmg. Do not change unless the rules do.")] public string rule;
        [TextArea(1, 4), Tooltip("Trait lines shown on the boss card.")] public string[] traits;

        [Header("Health and pace")]
        [Min(1), Tooltip("Health in the run of three.")] public double hp;
        public SoloData solo = new SoloData();
        [Min(1), Tooltip("Moves before its first attack.")] public int first;
        [Min(1), Tooltip("Moves between attacks (the wait).")] public int turns;
        [Min(0), Tooltip("Par moves in the run of three.")] public int par;
        [Min(1), Tooltip("Damage growth per attack. 1.01 is 1% more each time.")] public double grow;
        [RuleWord(RuleWords.Pattern), Tooltip("Attack pattern, cycled: strike, sweep, frost, slash, silence, drain, veil.")] public string[] pattern;

        [Header("Damage and effects")]
        [Min(0), Tooltip("Damage of a strike on one hero.")] public double strike;
        [Min(0), Tooltip("Damage of a sweep to each hero.")] public double sweep;
        [Min(0), Tooltip("Damage of the frost attack to each hero.")] public double frost;
        [Min(0), Tooltip("Damage of the slash to the hero in the frozen column.")] public double slash;
        [Min(0), Tooltip("Share of the struck hero's bar a strike or drain takes.")] public double drain;
        [Min(0), Tooltip("Share every hero's bar loses to the drain (Veil Tyrant).")] public double drainAll;
        [Min(0), Tooltip("Gems iced by frost.")] public int ice;
        [Min(0), Tooltip("Moves until iced gems thaw.")] public int thaw;
        [Min(0), Tooltip("Moves a slashed column stays frozen.")] public int slashThaw;
        [Min(0), Tooltip("Moves a silence lasts.")] public int hushMoves;

        [Header("Mega attack")]
        public MegaData mega = new MegaData();
        [Range(0f, 1f), Tooltip("Share of boss health to deal while it charges to break the mega.")] public double megaBreak;

        [Header("Board pieces")]
        [RuleWord(RuleWords.Piece), Tooltip("Piece kinds this boss places: spike, shell, eye, lock.")] public string[] pieces;
        [Min(0), Tooltip("Place in the attack pattern where the boss puts a piece (with Boss pieces on).")] public int pieceAt;
        [Min(0), Tooltip("Spike damage as a multiple of strike. 0 means 1.5.")] public double spike;

        [Header("Board actions (0 is off)")]
        [Min(0), Tooltip("Roots: with Boss pieces on, each strike and slash puts this many shells on gems in the struck hero's column (Hollow Colossus).")] public int rootShells;
        [Min(0), Tooltip("Chill: on every move the boss does not attack, one random gem ices for this many moves (Rime Warden).")] public int chillThaw;
        [Min(0), Tooltip("Torn pages its mega lays on the board (The Last Folio). 0: none.")] public int pages;
        [Min(0), Tooltip("Veil: the veil attack in the pattern stops one colour falling for this many swaps (Veil Tyrant).")] public int veilSwaps;
        [Min(0), Tooltip("Embers: with Boss pieces on, each sweep lights this many gems (Cinder Swarm). An ember left for 2 moves burns its column's hero.")] public int embers;
        [Min(0), Tooltip("Ember burn damage as a multiple of strike.")] public double emberBurn;

        [Header("Logic colours (as in the rules, off-element for two bosses)")]
        [Tooltip("Not read by the game. Kept so the rules data round-trips; edit the Look colours below instead.")] public string logicBody;
        [Tooltip("Not read by the game. Kept so the rules data round-trips; edit the Look colours below instead.")] public string logicRim;
        [Tooltip("Boss eye tint on the menu screens.")] public string logicEye;

        [Header("Look: element-true colours (these win over the HeroesPalette boss colours)")]
        [Tooltip("Main body tone. Feeds HeroesPalette body.")] public Color body = Color.gray;
        [Tooltip("Rim light colour. Feeds HeroesPalette rim, but no boss view reads that yet, so changing it shows nothing today.")] public Color rim = Color.white;
        [Tooltip("VFX accent: markers, shards, rays, impact strokes. Feeds HeroesPalette accent.")] public Color accent = Color.white;
        [Tooltip("Core, eye or corona colour. Feeds HeroesPalette second.")] public Color core = Color.white;
        [TextArea(2, 6), Tooltip("Designer note. Not used by the game.")] public string note;

        /// <summary>Editor bookkeeping: the code defaults this asset was last built from, so a refresh can tell what you changed.</summary>
        [HideInInspector] public string codeBaseline;

        // Element-true presentation colours, keyed by boss name. Accent and core follow lane-game-vfx docs/art-direction.md
        // section 3; body matches the HeroesPalette code defaults the boss views were tuned against, so feeding these into
        // the palette does not change the look.
        static void Look(string name, out Color body, out Color rim, out Color accent, out Color core)
        {
            Color C(string h) => HeroAsset.HexColour(h, Color.white);
            switch (name)
            {
                case "The Hollow Colossus": body = C("#3a3226"); rim = C("#8fd45e"); accent = C("#8fd45e"); core = C("#c25bff"); break;      // moss, violet core
                case "The Rime Warden": body = C("#1f3040"); rim = C("#5aa7d6"); accent = C("#5aa7d6"); core = C("#bfe6ff"); break;            // glacier
                case "The Veil Tyrant": body = C("#331d2a"); rim = C("#d9a93e"); accent = C("#d9a93e"); core = C("#d0577f"); break;           // tarnished gold, rose corona
                case "The Cinder Swarm": body = C("#2a1a14"); rim = C("#e0703a"); accent = C("#e0703a"); core = C("#ffc46b"); break;          // ember
                case "The Last Folio": body = C("#20152e"); rim = C("#8a5cd0"); accent = C("#a77be8"); core = C("#f3e6c8"); break;            // violet ink, ivory paper
                default: body = Color.gray; rim = Color.white; accent = Color.white; core = Color.white; break;
            }
        }

        public void FillFromCode(BossDef d)
        {
            bossName = d.Name; slug = HeroArtLibrary.Slug(d.Name); element = d.El; line = d.Line; rule = d.Rule ?? ""; traits = Copy(d.Traits);
            hp = d.Hp; solo = d.Solo == null ? new SoloData() : new SoloData { hp = d.Solo.Hp, dmg = d.Solo.Dmg, par = d.Solo.Par };
            first = d.First; turns = d.Turns; par = d.Par; grow = d.Grow; pattern = Copy(d.Pat);
            strike = d.Strike; sweep = d.Sweep; frost = d.Frost; slash = d.Slash; drain = d.Drain; drainAll = d.DrainAll;
            ice = d.Ice; thaw = d.Thaw; slashThaw = d.SlashThaw; hushMoves = d.HushMoves;
            mega = d.Mega == null ? new MegaData() : new MegaData { name = d.Mega.Name, kind = d.Mega.Kind, mul = d.Mega.Mul, turns = d.Mega.T, ice = d.Mega.Ice, hush = d.Mega.Hush };
            megaBreak = d.MegaBreak; pieces = Copy(d.Pieces); pieceAt = d.PieceAt; spike = d.Spike;
            rootShells = d.RootShells; chillThaw = d.ChillThaw; veilSwaps = d.VeilSwaps; pages = d.Pages; embers = d.Embers; emberBurn = d.EmberBurn;
            logicBody = d.Body; logicRim = d.Rim; logicEye = d.Eye;
            Look(d.Name, out body, out rim, out accent, out core); note = ""; hard = "";
        }

        public void WriteTo(BossDef d)
        {
            d.El = element; d.Line = line; d.Rule = string.IsNullOrEmpty(rule) ? null : rule; d.Traits = Copy(traits);
            d.Hp = hp; d.First = first; d.Turns = turns; d.Par = par; d.Grow = grow; d.Pat = Copy(pattern);
            if (d.Solo != null && solo != null) { d.Solo.Hp = solo.hp; d.Solo.Dmg = solo.dmg; d.Solo.Par = solo.par; }
            d.Strike = strike; d.Sweep = sweep; d.Frost = frost; d.Slash = slash; d.Drain = drain; d.DrainAll = drainAll;
            d.Ice = ice; d.Thaw = thaw; d.SlashThaw = slashThaw; d.HushMoves = hushMoves;
            if (d.Mega != null && mega != null) { d.Mega.Name = mega.name; d.Mega.Kind = mega.kind; d.Mega.Mul = mega.mul; d.Mega.T = mega.turns; d.Mega.Ice = mega.ice; d.Mega.Hush = mega.hush; }
            d.MegaBreak = megaBreak; d.Pieces = Copy(pieces); d.PieceAt = pieceAt; d.Spike = spike;
            d.RootShells = rootShells; d.ChillThaw = chillThaw; d.VeilSwaps = veilSwaps; d.Pages = pages; d.Embers = embers; d.EmberBurn = emberBurn;
            d.Body = logicBody; d.Rim = logicRim; d.Eye = logicEye;
        }

        // Warn when the name no longer finds a rules boss: the catalog then skips this asset and its numbers do nothing.
        void OnValidate()
        {
            if (!string.IsNullOrEmpty(bossName) && !RuleWords.IsBossName(bossName))
                Debug.LogWarning($"[Heroes] Boss asset '{name}': bossName '{bossName}' matches no boss in the rules, so the game ignores it. Use the exact rules name.", this);
        }

        static string[] Copy(string[] a) => a == null ? null : (string[])a.Clone();
    }
}
