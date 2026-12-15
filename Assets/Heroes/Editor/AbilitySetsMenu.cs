using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Heroes.Logic;
using Heroes.Presentation;

namespace Heroes.Editor
{
    /// <summary>
    /// Switches the heroes that changed on 15 Dec (Lio, Wren, Mirel, Garro, Brann, Oska, and Pyra in the ramp round) between the old and the new
    /// ability set in their hero assets (docs/abilities-new.md, "How to switch sets"). Only those heroes' ability block and
    /// bar size are written; everything else on the asset stays. The new set is the code default (Logic/Data.cs), the old
    /// set is Presentation/Data/AbilitySets.cs. Both overwrite what was tuned by hand on those two fields, on purpose:
    /// a refresh by BuildAll keeps a hand-tuned ability block, so this is the way to be sure which set is on.
    /// Batchmode: -executeMethod Heroes.Editor.AbilitySetsMenu.UseNew (or UseOld, or Report).
    /// </summary>
    public static class AbilitySetsMenu
    {
        const string HeroDir = "Assets/Heroes/Data/Heroes";

        [MenuItem("Heroes/Data/Abilities: use the new set")]
        public static void UseNew() => Apply(false);

        [MenuItem("Heroes/Data/Abilities: use the old set")]
        public static void UseOld() => Apply(true);

        /// <summary>Logs which set each switchable hero asset is on.</summary>
        [MenuItem("Heroes/Data/Abilities: show which set is on")]
        public static void Report()
        {
            foreach (var e in AbilitySets.Old)
            {
                var a = Load(e.hero);
                if (a == null) { Debug.LogWarning("[Heroes] Abilities: no hero asset for " + e.hero + ". Run Heroes/Data/Build assets from code defaults."); continue; }
                var code = CodeDef(e.hero);
                string kind = a.ability != null ? a.ability.kind : "?";
                string set = kind == e.sp.Kind && kind != code.Sp.Kind ? "old" : kind == code.Sp.Kind ? "new" : "other";
                Debug.Log("[Heroes] Abilities: " + e.hero + " is on the " + set + " set (" + kind + ")");
            }
        }

        static void Apply(bool old)
        {
            int n = 0;
            foreach (var e in AbilitySets.Old)
            {
                var a = Load(e.hero);
                if (a == null) { Debug.LogWarning("[Heroes] Abilities: no hero asset for " + e.hero + ". Run Heroes/Data/Build assets from code defaults first."); continue; }
                var code = CodeDef(e.hero);
                if (code == null) continue;
                var sp = old ? e.sp : code.Sp; double need = old ? e.need : code.Need;
                Undo.RecordObject(a, "Switch ability set");
                a.need = need;
                a.ability = new AbilityData { name = sp.Name, kind = sp.Kind, text = sp.Text, pow = sp.Pow, hit = sp.Hit, rest = sp.Rest, heal = sp.Heal, moves = sp.Moves, cap = sp.Cap };
                EditorUtility.SetDirty(a); n++;
            }
            AssetDatabase.SaveAssets(); HeroesCatalog.ClearCache();
            // in Play mode the rules already hold the old numbers: write the assets back in so the switch shows at once
            if (Application.isPlaying && HeroesCatalog.I != null) HeroesCatalog.I.ApplyToLogic();
            Debug.Log("[Heroes] Abilities: " + n + " heroes switched to the " + (old ? "old" : "new") + " set.");
        }

        static HeroAsset Load(string hero) => AssetDatabase.LoadAssetAtPath<HeroAsset>(HeroDir + "/" + HeroArtLibrary.Slug(hero) + ".asset");

        static HeroDef CodeDef(string hero)
        {
            for (int c = 0; c < Data.Heroes.Length; c++)
                for (int p = 0; p < Data.Heroes[c].Length; p++)
                {
                    var d = HeroesCatalog.CodeHero(c, p);
                    if (d.Name == hero) return d;
                }
            return null;
        }
    }
}
