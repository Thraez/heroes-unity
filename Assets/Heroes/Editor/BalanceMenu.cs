using System.IO;
using UnityEditor;
using UnityEngine;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;

namespace Heroes.Editor
{
    /// <summary>
    /// Balance and parity tools that run the bot. Both leave the rules data as they found it.
    /// Batchmode: -executeMethod Heroes.Editor.BalanceMenu.WriteReport (writes _run/balance.md)
    ///            -executeMethod Heroes.Editor.BalanceMenu.PrintFingerprints (writes _run/fingerprints.txt)
    /// </summary>
    public static class BalanceMenu
    {
        static string RunDir => Path.Combine(Path.GetDirectoryName(Application.dataPath), "_run");

        /// <summary>
        /// Applies the shipped catalog and rules tuning as the game does at start, then runs the bot over every boss and a
        /// spread of teams with the Lab switches that are on by default in HeroesSettings. Writes _run/balance.md.
        /// </summary>
        [MenuItem("Heroes/Balance/Write balance report (_run/balance.md)")]
        public static void WriteReport()
        {
            var lab = new Lab(); var on = new System.Collections.Generic.List<string>();
            HeroesSettings.ClearCache();
            var settings = HeroesSettings.I;
            var infos = settings != null && settings.settings != null && settings.settings.Count > 0 ? settings.settings : HeroesSettings.BuildCodeInfos();
            foreach (var f in typeof(Lab).GetFields())
            {
                if (f.FieldType != typeof(bool)) continue;
                foreach (var s in infos) if (s != null && s.key == f.Name && s.defaultOn) { f.SetValue(lab, true); on.Add(f.Name); break; }
            }
            HeroesCatalog.ClearCache(); RulesTuning.ClearCache();
            var cat = HeroesCatalog.I; var tun = RulesTuning.I;
            string md;
            try
            {
                if (cat != null) cat.ApplyToLogic();
                if (tun != null) tun.ApplyToLogic();
                md = BalanceReport.Run(new BalanceReport.Options { Lab = lab, LabName = on.Count > 0 ? string.Join(", ", on) : "all off" });
            }
            finally
            {
                HeroesCatalog.RestoreCodeDefaults(); RulesTuning.RestoreCodeDefaults();
                HeroesCatalog.ClearCache(); RulesTuning.ClearCache();
            }
            Directory.CreateDirectory(RunDir);
            var path = Path.Combine(RunDir, "balance.md");
            File.WriteAllText(path, md);
            Debug.Log("[Heroes] Balance report written to " + path);
        }

        /// <summary>
        /// Prints the five fingerprint hashes from Unity's own bot on the code defaults (as ParityTests runs them), and the
        /// same with the shipped catalog applied (as FlowTests.ParityHoldsAfterCatalogApply runs them). Paste the first set
        /// into ParityTests (FingerprintHashes); the second set must match it. Writes _run/fingerprints.txt.
        /// </summary>
        [MenuItem("Heroes/Balance/Print fingerprint hashes (_run/fingerprints.txt)")]
        public static void PrintFingerprints()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("Code defaults (ParityTests):\n").Append(Fingerprints());
            HeroesCatalog.ClearCache();
            var cat = HeroesCatalog.I;
            try
            {
                if (cat != null) { cat.ApplyToLogic(); sb.Append("Shipped catalog applied (FlowTests, must match the above):\n").Append(Fingerprints()); }
            }
            finally { HeroesCatalog.RestoreCodeDefaults(); HeroesCatalog.ClearCache(); }
            Directory.CreateDirectory(RunDir);
            var path = Path.Combine(RunDir, "fingerprints.txt");
            File.WriteAllText(path, sb.ToString());
            Debug.Log("[Heroes] Fingerprint hashes (also in " + path + "):\n" + sb);
        }

        static string Fingerprints()
        {
            var sb = new System.Text.StringBuilder();
            string[] names = { "RunOfThree", "HollowColossus", "RimeWarden", "VeilTyrant", "CinderSwarm" };
            int?[] bosses = { null, 0, 1, 2, 3 };
            for (int i = 0; i < names.Length; i++) sb.Append("  ").Append(names[i]).Append(" = \"").Append(HeroesBot.FingerprintHash(bosses[i])).Append("\"\n");
            return sb.ToString();
        }
    }
}
