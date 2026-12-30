using System;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The rules data in Logic/Data.cs that is not const: boost names and text, spell shape numbers and text, wants text,
    /// rarity names and costs, the team-up numbers and the boost offer thresholds. Applied at start beside the catalog
    /// (HeroesCatalog.ApplyAtStart), matched by key. The const values (revive need, piece fuse, mega every 4 and the rest)
    /// stay locked by the parity rule and are not here. Built from the code by Heroes/Data/Build assets from code defaults
    /// into Resources/RulesTuning.asset; an asset built that way changes nothing.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Rules Tuning", fileName = "RulesTuning")]
    public sealed class RulesTuning : ScriptableObject
    {
        [Serializable]
        public sealed class Boost
        {
            [Tooltip("Rules key. Do not change: it finds the boost.")] public string key;
            public string name;
            [TextArea(1, 3)] public string text;
        }

        [Serializable]
        public sealed class Shape
        {
            [Tooltip("Rules key (square, L, T). Do not change: it finds the shape.")] public string key;
            public string name;
            [Tooltip("Short line on the shape card.")] public string shortText;
            [TextArea(1, 3)] public string text;
            [Min(0), Tooltip("Heal, as a share of the hero's health (square).")] public double heal;
            [Min(0), Tooltip("Extra hit, in multiples of attack (L).")] public double hit;
            [Min(0), Tooltip("Shield on every hero (T).")] public double shield;
            [Min(0), Tooltip("Moves the boss waits longer (L).")] public int wait;
        }

        [Serializable]
        public sealed class Want
        {
            [Tooltip("Rules key. Do not change: heroes name it.")] public string key;
            [Tooltip("Short text on the pick cards.")] public string shortText;
            [Tooltip("Longer text.")] public string text;
        }

        [Serializable]
        public sealed class Rarity
        {
            public string name;
            [Min(0), Tooltip("Team cost. The team budget is 12 (locked).")] public int cost;
        }

        [Tooltip("Boost offers, matched by key. The order and the effects stay in the rules.")] public Boost[] boosts = new Boost[0];
        [Tooltip("Spell shapes (Spell shapes switch), matched by key. The cell layout stays in the rules.")] public Shape[] shapes = new Shape[0];
        [Tooltip("Wants text (Wants switch), matched by key.")] public Want[] wants = new Want[0];
        [Tooltip("Rarities in order: Common, Rare, Epic, Legendary.")] public Rarity[] rarities = new Rarity[0];

        [Header("Team-up (Team-up switch)")]
        [Min(0), Tooltip("Extra damage per extra hero firing on the same move, with abilities firing on their own.")] public double teamupAuto;
        [Min(0), Tooltip("Extra damage per extra hero firing on the same move, with Tap to fire.")] public double teamupTap;
        [Min(0), Tooltip("Joint finisher hit for three or more heroes, in multiples of attack.")] public double teamupFinisher;

        [Header("Boosts")]
        [Tooltip("Boss health shares (0 to 1) where a boost is offered. Only as many entries as the rules have are used.")] public double[] boostAt = new double[0];

        [Header("Board")]
        [Min(0.05f), Tooltip("Seconds between resolve steps while stacked specials wait to go off one at a time. An asset made before this field existed reads 0.33.")]
        public double specialStep = 0.33;

        [Header("Hero pieces (Hero pieces switch)")]
        [Min(0), Tooltip("Watering: charge for the hero over the column.")] public double waterCharge = 1;
        [Min(0), Tooltip("Glint: moves the boss waits longer, once per boss attack.")] public int glintWait = 1;
        [Min(0), Tooltip("Shade: matches touching the piece hit this many times as hard.")] public double shadeMul = 1.25;
        [Min(0), Tooltip("Side by side: charge for each hero in a group that goes off together, once per hero per move.")] public double pieceTeamCharge = 0.5;
        [Min(0), Tooltip("Spring: share of each standing hero's health healed when a match touches the piece.")] public double springHeal = 0.02;
        [Min(0), Tooltip("Buoy: share of each standing hero's health healed when the piece reaches the bottom row, once a move.")] public double buoyHeal = 0.1;
        [Min(0), Tooltip("Bark: share of a plain boss hit that still lands on the hero over the piece (0.5 is half damage).")] public double barkTake = 0.5;
        [Min(0), Tooltip("Bark: the same for a mega. 1 means megas land in full.")] public double barkMegaTake = 1;
        [Min(0), Tooltip("Hearth: hit on the boss for each Ember gem touching the piece after a move, in multiples of attack.")] public double hearthBurn = 3.5;
        [Min(0), Tooltip("Hook: how many gems of her colour are pulled next to the cleared piece. The text says two.")] public int hookPull = 2;
        [Min(0), Tooltip("Stonefall: hit on the boss for each row the piece falls, in multiples of attack.")] public double stoneHit = 2.5;
        [Min(0), Tooltip("Ditto: the biggest match of the move lands again, this many times as hard.")] public double dittoMul = 2;
        [Min(0), Tooltip("Fang: the eel's bite, in attacks. The text says two.")] public double fangBite = 2;
        [Min(0), Tooltip("Seedpod: the shield a match through the seed gives. The text says 40.")] public double seedShield = 40;

        [Header("Abilities")]
        [Min(0), Tooltip("Riptide (Oska): most gems of her colour it counts; 0 counts them all. An asset made before this field existed reads 8.")] public int riptideCap = 8;

        [Header("Chains, the run and charge. An asset made before these fields existed reads the code values.")]
        [Min(1), Tooltip("Chain damage grows 15% a link up to this link.")] public int chainGrowTo = 5;
        [Min(0), Tooltip("Chain damage each later link adds (0.05 is 5%).")] public double chainLateGain = 0.05;
        [Min(0), Tooltip("The most a chain link multiplies the charge it gives by. 1: a match fills a bar the same wherever it falls in a chain.")] public double chainChargeMax = 1;
        [Min(0), Tooltip("What every boss hit is multiplied by when several bosses are fought in a row. A single fight uses the boss's own number.")] public double runDmg = 6;
        [Min(0), Tooltip("Share of the Daze meter one ability fills.")] public double dazePerCast = 0.05;
        [Min(0), Tooltip("Charge a cracked shell gives the hero over its column.")] public double shellCharge = 1;
        [Min(0), Tooltip("Moves on one boss before it gets angry.")] public int rageAfter = 35;
        [Min(1), Tooltip("What an angry boss's hits are multiplied by for every further move (1.05 is 5% harder each move).")] public double rageGrow = 1.05;
        [Range(0, 1), Tooltip("Lab 'Wounded heroes': the share of its strength a hero at 0 health still hits for.")] public double woundHit = 0.5;
        [Min(1), Tooltip("Lab 'Wounded heroes': matches of its colour that bring a wounded hero back.")] public double woundNeed = 6;
        [Min(0), Tooltip("Lab 'Wounded heroes': what boss hits are multiplied by while it is on, in fights that set no hits of their own (Free play).")] public double woundPay = 1.2;
        [Min(1), Tooltip("Lab 'Revive meter': matches of its colour that bring a fallen hero back.")] public double reviveNeed = 6;
        [Min(0), Tooltip("Lab 'Boss counter': what a mega on one hero takes with no marked square cleared, as a share of its full health.")] public double counterHit = 2;
        [Min(0), Tooltip("Lab 'Boss counter': the same for a mega on the whole team, from every hero.")] public double counterSweep = 1;

        static RulesTuning cached; static bool tried;
        public static RulesTuning I
        {
            get
            {
                if (cached == null && !tried) { tried = true; cached = Resources.Load<RulesTuning>("RulesTuning"); }
                return cached;
            }
        }

        /// <summary>Forget the cached asset (tests, and after the editor builds it).</summary>
        public static void ClearCache() { cached = null; tried = false; }

        // The code values, copied before the first write so a rebuild after a tuned play session and the tests can restore them.
        static RulesTuning snap;

        static void Snapshot()
        {
            if (snap != null) return;
            snap = CreateInstance<RulesTuning>(); snap.hideFlags = HideFlags.HideAndDontSave;
            snap.ReadLive();
        }

        /// <summary>Set every field from the code values (the snapshot taken before any tuning was applied).</summary>
        public void FillFromCode() { Snapshot(); CopyFrom(snap); }

        /// <summary>Write the code values back into the rules data.</summary>
        public static void RestoreCodeDefaults() { Snapshot(); snap.WriteLive(); }

        /// <summary>Write this asset into the rules data. Entries whose key matches nothing are skipped. Returns how many entries were applied.</summary>
        public int ApplyToLogic() { Snapshot(); return WriteLive(); }

        void ReadLive()
        {
            boosts = new Boost[Data.Boosts.Length];
            for (int i = 0; i < boosts.Length; i++) { var b = Data.Boosts[i]; boosts[i] = new Boost { key = b.Key, name = b.Name, text = b.Text }; }
            shapes = new Shape[Data.Shapes.Count]; int n = 0;
            foreach (var kv in Data.Shapes)
            {
                var s = kv.Value;
                shapes[n++] = new Shape { key = kv.Key, name = s.Name, shortText = s.Short, text = s.Text, heal = s.Heal, hit = s.Hit, shield = s.Shield, wait = s.Wait };
            }
            wants = new Want[Data.Wants.Count]; n = 0;
            foreach (var kv in Data.Wants) wants[n++] = new Want { key = kv.Key, shortText = kv.Value.Short, text = kv.Value.Text };
            rarities = new Rarity[Data.Rar.Length];
            for (int i = 0; i < rarities.Length; i++) rarities[i] = new Rarity { name = Data.Rar[i].Name, cost = Data.Rar[i].Cost };
            teamupAuto = Data.TeamupAuto; teamupTap = Data.TeamupTap; teamupFinisher = Data.TeamupFinisher;
            boostAt = (double[])Data.BoostAt.Clone();
            specialStep = Data.SpecialStepT;
            waterCharge = Data.WaterCharge;
            glintWait = Data.GlintWait;
            shadeMul = Data.ShadeMul;
            pieceTeamCharge = Data.PieceTeamCharge; springHeal = Data.SpringHeal; buoyHeal = Data.BuoyHeal; barkTake = Data.BarkTake; barkMegaTake = Data.BarkMegaTake; hearthBurn = Data.HearthBurn; hookPull = Data.HookPull; stoneHit = Data.StoneHit; dittoMul = Data.DittoMul; fangBite = Data.FangBite; seedShield = Data.SeedShield;
            riptideCap = Data.RiptideCap;
            chainGrowTo = Data.ChainGrowTo; chainLateGain = Data.ChainLateGain; chainChargeMax = Data.ChainChargeMax; runDmg = Data.RunDmg; dazePerCast = Data.BrkAb; shellCharge = Data.ShellCharge; rageAfter = Data.RageAfter; rageGrow = Data.RageGrow; woundHit = Data.WoundHit; woundNeed = Data.WoundNeed; woundPay = Data.WoundPay; reviveNeed = Data.RevNeed; counterHit = Data.CounterHit; counterSweep = Data.CounterSweep;
        }

        int WriteLive()
        {
            int n = 0;
            if (boosts != null)
                foreach (var b in boosts)
                {
                    if (b == null) continue;
                    foreach (var d in Data.Boosts) if (d.Key == b.key) { d.Name = b.name; d.Text = b.text; n++; break; }
                }
            if (shapes != null)
                foreach (var s in shapes)
                {
                    if (s == null || s.key == null || !Data.Shapes.TryGetValue(s.key, out var d)) continue;
                    d.Name = s.name; d.Short = s.shortText; d.Text = s.text; d.Heal = s.heal; d.Hit = s.hit; d.Shield = s.shield; d.Wait = s.wait; n++;
                }
            if (wants != null)
                foreach (var w in wants)
                {
                    if (w == null || w.key == null || !Data.Wants.TryGetValue(w.key, out var d)) continue;
                    d.Short = w.shortText; d.Text = w.text; n++;
                }
            if (rarities != null)
                for (int i = 0; i < rarities.Length && i < Data.Rar.Length; i++)
                {
                    if (rarities[i] == null) continue;
                    Data.Rar[i].Name = rarities[i].name; Data.Rar[i].Cost = rarities[i].cost; n++;
                }
            Data.TeamupAuto = teamupAuto; Data.TeamupTap = teamupTap; Data.TeamupFinisher = teamupFinisher;
            if (boostAt != null) for (int i = 0; i < boostAt.Length && i < Data.BoostAt.Length; i++) Data.BoostAt[i] = boostAt[i];
            if (specialStep > 0) Data.SpecialStepT = specialStep;   // 0 would make stacked specials instant; keep the rules value
            Data.WaterCharge = waterCharge;
            Data.GlintWait = glintWait;
            Data.ShadeMul = shadeMul;
            Data.PieceTeamCharge = pieceTeamCharge; Data.SpringHeal = springHeal; Data.BuoyHeal = buoyHeal; Data.BarkTake = barkTake; Data.BarkMegaTake = barkMegaTake; Data.HearthBurn = hearthBurn; Data.HookPull = hookPull; Data.StoneHit = stoneHit; Data.DittoMul = dittoMul; Data.FangBite = fangBite; Data.SeedShield = seedShield;
            Data.RiptideCap = riptideCap;
            Data.ChainGrowTo = chainGrowTo; Data.ChainLateGain = chainLateGain; Data.ChainChargeMax = chainChargeMax; Data.RunDmg = runDmg; Data.BrkAb = dazePerCast; Data.ShellCharge = shellCharge; Data.RageAfter = rageAfter; Data.RageGrow = Math.Max(1, rageGrow); Data.WoundHit = woundHit; Data.WoundNeed = Math.Max(1, woundNeed); Data.WoundPay = woundPay; Data.RevNeed = Math.Max(1, reviveNeed); Data.CounterHit = counterHit; Data.CounterSweep = counterSweep;
            return n;
        }

        void CopyFrom(RulesTuning o)
        {
            boosts = new Boost[o.boosts.Length];
            for (int i = 0; i < boosts.Length; i++) { var b = o.boosts[i]; boosts[i] = new Boost { key = b.key, name = b.name, text = b.text }; }
            shapes = new Shape[o.shapes.Length];
            for (int i = 0; i < shapes.Length; i++)
            {
                var s = o.shapes[i];
                shapes[i] = new Shape { key = s.key, name = s.name, shortText = s.shortText, text = s.text, heal = s.heal, hit = s.hit, shield = s.shield, wait = s.wait };
            }
            wants = new Want[o.wants.Length];
            for (int i = 0; i < wants.Length; i++) { var w = o.wants[i]; wants[i] = new Want { key = w.key, shortText = w.shortText, text = w.text }; }
            rarities = new Rarity[o.rarities.Length];
            for (int i = 0; i < rarities.Length; i++) rarities[i] = new Rarity { name = o.rarities[i].name, cost = o.rarities[i].cost };
            teamupAuto = o.teamupAuto; teamupTap = o.teamupTap; teamupFinisher = o.teamupFinisher;
            boostAt = (double[])o.boostAt.Clone();
            specialStep = o.specialStep;
            waterCharge = o.waterCharge;
            glintWait = o.glintWait;
            shadeMul = o.shadeMul;
            pieceTeamCharge = o.pieceTeamCharge; springHeal = o.springHeal; buoyHeal = o.buoyHeal; barkTake = o.barkTake; barkMegaTake = o.barkMegaTake; hearthBurn = o.hearthBurn; hookPull = o.hookPull; stoneHit = o.stoneHit; dittoMul = o.dittoMul; fangBite = o.fangBite; seedShield = o.seedShield;
            riptideCap = o.riptideCap;
            chainGrowTo = o.chainGrowTo; chainLateGain = o.chainLateGain; chainChargeMax = o.chainChargeMax; runDmg = o.runDmg; dazePerCast = o.dazePerCast; shellCharge = o.shellCharge; rageAfter = o.rageAfter; rageGrow = o.rageGrow; woundHit = o.woundHit; woundNeed = o.woundNeed; woundPay = o.woundPay; reviveNeed = o.reviveNeed; counterHit = o.counterHit; counterSweep = o.counterSweep;
        }
    }
}
