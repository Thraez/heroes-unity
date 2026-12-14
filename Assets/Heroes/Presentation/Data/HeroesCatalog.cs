using System.Collections.Generic;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// Lists every HeroAsset and BossAsset. ApplyToLogic writes the asset numbers into the matching Heroes.Logic.Data objects
    /// (matched by name), so tuning an asset changes the game. Assets built from code defaults change nothing.
    /// Loaded from Resources/HeroesCatalog.asset, and applied once before the first scene loads.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Catalog", fileName = "HeroesCatalog")]
    public sealed class HeroesCatalog : ScriptableObject
    {
        public List<HeroAsset> heroes = new List<HeroAsset>();
        public List<BossAsset> bosses = new List<BossAsset>();

        static HeroesCatalog cached; static bool tried;
        public static HeroesCatalog I
        {
            get
            {
                if (cached == null && !tried) { tried = true; cached = Resources.Load<HeroesCatalog>("HeroesCatalog"); }
                return cached;
            }
        }

        /// <summary>Forget the cached catalog (tests, and after the editor rebuilds it).</summary>
        public static void ClearCache() { cached = null; tried = false; }

        public HeroAsset Hero(string name) { foreach (var h in heroes) if (h != null && h.heroName == name) return h; return null; }
        public BossAsset Boss(string name) { foreach (var b in bosses) if (b != null && b.bossName == name) return b; return null; }

        // The code defaults, copied before the first write so the editor can still rebuild from them after a tuned play session.
        static HeroDef[][] heroSnap; static BossDef[] bossSnap;

        static void Snapshot()
        {
            if (heroSnap != null) return;
            heroSnap = new HeroDef[Data.Heroes.Length][];
            for (int c = 0; c < heroSnap.Length; c++)
            {
                heroSnap[c] = new HeroDef[Data.Heroes[c].Length];
                for (int p = 0; p < heroSnap[c].Length; p++) { var o = Data.Heroes[c][p]; heroSnap[c][p] = o.Clone(); }
            }
            bossSnap = new BossDef[Data.Bosses.Length];
            for (int i = 0; i < bossSnap.Length; i++) { var a = CreateInstance<BossAsset>(); a.FillFromCode(Data.Bosses[i]); bossSnap[i] = new BossDef(); CopyBossShell(Data.Bosses[i], bossSnap[i]); a.WriteTo(bossSnap[i]); DestroyImmediate(a); }
        }

        static void CopyBossShell(BossDef s, BossDef d)
        {
            d.Name = s.Name; d.Solo = s.Solo == null ? null : new SoloDef(); d.Mega = s.Mega == null ? null : new MegaDef();
        }

        /// <summary>The rules hero as the code defined it, before any catalog was applied.</summary>
        public static HeroDef CodeHero(int colour, int pick) { Snapshot(); return heroSnap[colour][pick]; }
        /// <summary>The rules boss as the code defined it, before any catalog was applied.</summary>
        public static BossDef CodeBoss(int index) { Snapshot(); return bossSnap[index]; }

        /// <summary>Write every listed asset into the rules data. An asset with no matching name is skipped. Returns how many were applied.</summary>
        public int ApplyToLogic()
        {
            Snapshot();
            int n = 0;
            foreach (var col in Data.Heroes) foreach (var def in col) { var a = Hero(def.Name); if (a != null) { a.WriteTo(def); n++; } }
            foreach (var def in Data.Bosses) { var a = Boss(def.Name); if (a != null) { a.WriteTo(def); n++; } }
            return n;
        }

        // The rules tuning (boosts, shapes, wants, rarities, team-up) is applied here too, so both land before the first scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplyAtStart()
        {
            var c = I; if (c != null) c.ApplyToLogic();
            var t = RulesTuning.I; if (t != null) t.ApplyToLogic();
        }
    }
}
