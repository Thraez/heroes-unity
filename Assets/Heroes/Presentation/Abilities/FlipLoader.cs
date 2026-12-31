using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Keeps only the flipbooks a fight can show in memory: the board's and the five elements', the sheets of the five
    /// heroes' own hits, and the boss's. They load when a fight starts or the next boss comes, so no hit waits for a file. The
    /// rest is freed, and all of it a few seconds after the fight. A sheet somebody still shows is never freed: it waits until
    /// it is let go. A sheet outside the list still loads by itself the first time it is played.
    /// </summary>
    public static class FlipLoader
    {
        /// <summary>In every fight: a hit, a match shot and a prime of each colour, and the sweeps and bolts of the special gems.</summary>
        static readonly string[] always =
        {
            "flip-fire-burst", "flip-fire-stream", "flip-water-burst", "flip-leaf-swirl", "flip-light-flash", "flip-shadow-wisp",
            "flip-slash-arc", "flip-lightning-strike",
            "flip-portal-swirl",   // behind a boss that charges its big attack (Boss/BossSheets.cs)
            "flip-chain-1", "flip-chain-2", "flip-chain-3",   // a chain link landing on the board (BoardLook)
            "flip-tumble-shard", "flip-tumble-leaf",          // the prism's flying gem shards, and the leaves a grove hit throws
            "flip-gather",                                    // snaps in on a boss's big attack (BossStage.Attack)
            "flip-daze",                                      // the stars round a dazed boss's head (BossStage.Life)
            "flip-count-small", "flip-count-mid", "flip-count-big", "flip-count-loop",   // behind the chain counter (DamageNumbers.CountRing)
            "flip-shield-break",                              // a hero's shield running out: any team can make shields (HeroesFx.Hurt)
            "flip-counter-break",                             // the mega break over the boss (BossSheets.MegaBreak): every fight has megas
            "flip-heal-rise",                                 // ribbons over a healed hero (HeroesFx.HealRise): the heal boost and board heals reach any team
        };

        /// <summary>What a boss's own attacks play beside those (Presentation/Boss), by its element.</summary>
        static readonly Dictionary<int, string[]> bosses = new Dictionary<int, string[]>
        {
            { 2, new[] { "flip-dust-puff", "flip-root-burst", "flip-ring", "flip-tumble-rock" } },      // Colossus
            { 1, new[] { "flip-ice-shatter", "flip-frost-burst" } },   // Rime Warden
            { 3, new[] { "flip-finisher" } },       // Veil Tyrant
            { 0, new[] { "flip-finisher" } },       // Cinder Swarm
            { 4, new[] { "flip-ink-burst", "flip-folio-claw", "flip-folio-gust", "flip-folio-gather", "flip-folio-burst", "flip-folio-scrap", "flip-page-fold", "flip-page-tear" } },      // The Last Folio
        };

        /// <summary>A sheet still on screen is tried again once a second, this often. One a boss wears for good (the Veil Tyrant's void) stays until the next fight.</summary>
        const int MostTries = 10;
        static readonly HashSet<string> wanted = new HashSet<string>();
        static string key; static float overFor, next; static int tries;

        /// <summary>What a cast, or the thing it leaves standing, plays beside the hero's own hit (HeroHitTuning names those).</summary>
        static readonly Dictionary<string, string[]> cast = new Dictionary<string, string[]>
        {
            { "nuke", new[] { "flip-ring" } },                                        // the shock ring under Vessa's cast (Nuke.cs)
            { "countdown", new[] { "flip-bomb", "flip-powder", "flip-ring" } },       // Tamsin: BombProp.cs, Countdown.cs and ShortFuse.cs
            { "kiln", new[] { "flip-ring", "flip-kiln", "flip-kiln-jet" } },          // Vessa: KilnProp.cs and KilnPressure.cs
            { "hightide", new[] { "flip-tide-surge", "flip-tide-crown" } },           // Mirel's wave (BoardFx.Tide.cs) and her piece's splash (BuoyWater.cs)
            { "wall", new[] { "flip-bark-plate", "flip-bark-root" } },                // Thorne's plates and roots (LivingWall.cs)
            { "gate", new[] { "flip-gate-split", "flip-bark-plate" } },               // Thorne: GateRift.cs and the plates
            { "doublestep", new[] { "flip-sun-step", "flip-sun-orbit" } },            // Sola: SolaTwin.cs
            { "blossom", new[] { "flip-spring-bloom", "flip-spring-twig", "flip-tumble-petal", "flip-seedpod" } },   // Linnea: FullBloom.cs and SeedBed.cs
            { "longshot", new[] { "flip-briar-arrow" } },                             // Lio: Longshot.cs; the thorns are his hit (HeroHitTuning)
            { "reread", new[] { "flip-ink-burst", "flip-ink-rise" } },                // Quill: Reread.cs
            { "surge", new[] { "flip-oska-shark" } }, { "nukex", new[] { "flip-oska-shark" } }, { "castnet", new[] { "flip-pell-net", "flip-pell-bag" } },   // Oska: DiveShark.cs and Surge.cs; Pell: CastNet.cs and BoardFx.Net.cs
            { "banish", new[] { "flip-corona", "flip-dusk-shatter", "flip-shade" } }, // Wren: EclipseMoon.cs, ShatterSig.cs and ShadeCut.cs
            { "fathom", new[] { "flip-fathom-deep", "flip-fathom-crown", "flip-fang" } },   // Halda: FathomPit.cs and FangEel.cs
            { "riposte", new[] { "flip-shield-ram", "flip-shield-fall" } },           // Orrin: Riposte.cs and his piece's stone shield (OrrinShield.cs)
        };

        /// <summary>Lab 'fuselink': the three fusions (FusionFx).</summary>
        static readonly string[] fusions = { "flip-fuse-cross", "flip-fuse-rain", "flip-fuse-wave" };

        /// <summary>The sheets a fight of these ability kinds against this boss needs. <paramref name="standUp"/>: a fallen or wounded hero can stand up again, with wings of light (FeatureFx.Revive). <paramref name="fuse"/>: Lab 'fuselink' is on. <paramref name="wall"/>: Lab 'icewall' is on and this is its boss. <paramref name="lure"/>: the same for Lab 'lure', <paramref name="curtain"/> for Lab 'curtain'. <paramref name="friend"/>: Lab 'friend', the hero in the cage.</summary>
        public static HashSet<string> For(IEnumerable<string> kinds, int bossElement, bool standUp = false, bool fuse = false, bool wall = false, bool lure = false, bool curtain = false, bool friend = false, bool vault = false)
        {
            var need = new HashSet<string>(always); if (fuse) need.UnionWith(fusions); var u = HeroHits.Looks;
            foreach (var kind in kinds)
            {
                need.UnionWith(u.Sheets(kind));
                if (cast.TryGetValue(kind, out var parts)) need.UnionWith(parts);
            }
            if (standUp || friend) need.Add("flip-rise"); if (friend) { need.Add("flip-cage-hit"); need.Add("flip-cage-break"); }
            if (vault) { need.Add("flip-vault-lock"); need.Add("flip-vault-burst"); need.Add("flip-vault-glow"); }
            if (!vault && bosses.TryGetValue(bossElement, out var own)) need.UnionWith(own); if (wall) need.Add(IceWall.Sheet); if (lure) { need.Add(LureFx.Sheet); need.Add("flip-pool-splash"); } if (curtain) { need.Add(DarkCurtain.Sheet); need.Add("flip-shadow-burst"); need.Add("flip-rescue-light"); need.Add("flip-tumble-cloth"); }
            return need;
        }

        /// <summary>Loads these and lets every other sheet go.</summary>
        public static void Keep(ICollection<string> names)
        {
            wanted.Clear(); foreach (var n in names) { wanted.Add(n); FxArt.Tex(n); }
            tries = Sweep() ? 0 : MostTries; next = Time.unscaledTime + 1;
        }

        /// <summary>Forgets the fight, so the next <see cref="Tick"/> sets it up again.</summary>
        public static void Reset() { key = null; overFor = 0; lastTeam = lastBoss = null; }

        /// <summary>Every frame, in a pause too: sets up a new fight or boss, and empties the list <paramref name="after"/> seconds after the fight.</summary>
        public static void Tick(Game g, float after)
        {
            if (g == null || g.boss == null || g.team == null) return;
            overFor = g.over ? overFor + Time.unscaledDeltaTime : 0;
            string now = overFor >= after ? "" : Key(g);
            if (now != key)
            {
                key = now;
                if (now == "") Keep(new string[0]);
                else { var kinds = new List<string>(); foreach (var h in g.team) kinds.Add(h.Sp.Kind); Keep(For(kinds, g.boss.D.El, StandUp(g), FuseOn(g), Rules.WallOn(g.lab, g.boss.D), Rules.LureOn(g.lab, g.boss.D), Rules.CurtainOn(g.lab, g.boss.D), g.lab != null && g.lab.friend, g.vault != null)); }
            }
            else if (tries > 0 && Time.unscaledTime >= next) { tries = Sweep() ? 0 : tries - 1; next = Time.unscaledTime + 1; }
        }

        static bool StandUp(Game g) => g.lab != null && (g.lab.revive || g.lab.wounded);
        static bool FuseOn(Game g) => g.lab != null && g.lab.fuselink;
        static object lastTeam, lastBoss; static string lastKey;
        static string Key(Game g)
        {
            if (ReferenceEquals(g.team, lastTeam) && ReferenceEquals(g.boss.D, lastBoss)) return lastKey;
            lastTeam = g.team; lastBoss = g.boss.D; lastKey = g.boss.D.El + (FuseOn(g) ? "f" : "") + (StandUp(g) ? "r:" : ":"); foreach (var h in g.team) lastKey += h.Sp.Kind + ",";
            return lastKey;
        }

        /// <summary>Frees what is loaded, not wanted and not on screen. True when nothing is left to free.</summary>
        static bool Sweep()
        {
            List<string> drop = null;
            foreach (var n in FxArt.Flips) if (!wanted.Contains(n) && FxArt.Loaded(n)) (drop ??= new List<string>()).Add(n);
            if (drop == null) return true;
            var shown = new HashSet<Texture>(); bool all = true;
            foreach (var p in Object.FindObjectsByType<UnityEngine.UI.MaskableGraphic>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (p is FlipGraphic || p is UnityEngine.UI.Image) shown.Add(p.mainTexture);
            foreach (var r in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (r.sharedMaterial != null) shown.Add(r.sharedMaterial.mainTexture);
            foreach (var n in drop) if (shown.Contains(FxArt.Tex(n))) all = false; else { Fx.DropMaterials(FxArt.Tex(n)); FxArt.Free(n); }
            return all;
        }
    }
}
