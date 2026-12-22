using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Heroes.Logic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The game's side of the play logs (Logic/PlayRecord.cs writes them). HeroesGame begins one per real fight, feeds it
    /// steps, actions and events, and HeroesApp adds notes and the fight kind. Editor: &lt;project&gt;/_run/playlogs/. Builds:
    /// persistentDataPath/playlogs/. Off when the "Save play logs" setting is off, and off in batchmode (the tests) unless a
    /// test sets <see cref="Force"/>. Nothing here throws into the game. See docs/play-logs.md.
    /// </summary>
    public static class PlayLog
    {
        /// <summary>Null: follow the setting (and stay off in batchmode). True or false: a test decides.</summary>
        public static bool? Force;
        /// <summary>A test's own folder, so the 500-file limit never touches real logs. Null: the normal folder.</summary>
        public static string FolderOverride;
        /// <summary>The fight kind for the next fight that starts (daily, tutorial, launcher); null: single or run, from the options.</summary>
        public static string NextKind;
        /// <summary>The end reason for the fight in play if another one starts over it (restart); null: "left".</summary>
        public static string NextEndReason;

        public static PlayRecorder Current { get; private set; }

        public static string Folder
        {
            get
            {
                if (!string.IsNullOrEmpty(FolderOverride)) return FolderOverride;
#if UNITY_EDITOR
                return Path.Combine(Path.GetDirectoryName(Application.dataPath), "_run", "playlogs");
#else
                return Path.Combine(Application.persistentDataPath, "playlogs");
#endif
            }
        }

        public static bool On
        {
            get
            {
                if (Force.HasValue) return Force.Value;
                if (Application.isBatchMode) return false;
                try { return SettingsStore.I.GetBool(HeroesSettings.PlayLogs); } catch (Exception) { return false; }
            }
        }

        static double clock0;
        static double Now() => Time.realtimeSinceStartupAsDouble - clock0;

        /// <summary>Starts the log of a new fight (closing one still open, with NextEndReason or "left").</summary>
        public static void Begin(Game g, GameOptions o, double dt)
        {
            Safe(() => { if (Current != null) Current.End(NextEndReason ?? "left"); });
            Current = null; NextEndReason = null;
            string kind = NextKind; NextKind = null;
            if (g == null || !On) return;
            Safe(() =>
            {
                var now = DateTime.Now;
                var file = new PlayLogFile(Folder, now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + "-" + g.seed.ToString(CultureInfo.InvariantCulture) + ".jsonl");
                if (file.Broken) return;
                clock0 = Time.realtimeSinceStartupAsDouble;
                var rec = new PlayRecorder(g, file) { Clock = Now };
                rec.Header(o, dt, Extras(g, kind, now));
                Current = rec;
            });
        }

        static Dictionary<string, object> Extras(Game g, string kind, DateTime now)
        {
            var x = new Dictionary<string, object>
            {
                ["time"] = now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                ["utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                ["kind"] = kind ?? (g.fights.Length == 1 ? "single" : "run"),
                ["fightCount"] = g.fights.Length,
                ["version"] = Application.version, ["commit"] = Commit(), ["unity"] = Application.unityVersion,
                ["platform"] = Application.isEditor ? "Editor" : Application.platform == RuntimePlatform.Android ? "Android" : Application.platform == RuntimePlatform.WindowsPlayer ? "Windows" : Application.platform.ToString(),
                ["screen"] = new[] { Screen.width, Screen.height }, ["dpi"] = Screen.dpi,
            };
            try
            {
                var s = SettingsStore.I; var set = new Dictionary<string, object>();
                foreach (var info in s.Defaults.All())
                {
                    if (info == null || string.IsNullOrEmpty(info.key)) continue;
                    set[info.key] = info.kind == SettingKind.Toggle ? (object)s.GetBool(info.key) : info.kind == SettingKind.Number ? (object)s.GetInt(info.key) : s.GetString(info.key);
                }
                x["settings"] = set;
                x["contracts"] = s.Contracts();
            }
            catch (Exception) { }
            return x;
        }

        static string commit;
        /// <summary>The commit the Editor runs on, read from .git once (a worktree's .git is a file that points elsewhere). Builds: "".</summary>
        static string Commit()
        {
            if (commit != null) return commit;
            commit = "";
#if UNITY_EDITOR
            try
            {
                string root = Path.GetDirectoryName(Application.dataPath), git = Path.Combine(root, ".git");
                if (File.Exists(git)) { var l = File.ReadAllText(git).Trim(); if (l.StartsWith("gitdir:")) git = Path.GetFullPath(Path.Combine(root, l.Substring(7).Trim())); }
                var head = File.ReadAllText(Path.Combine(git, "HEAD")).Trim();
                if (head.StartsWith("ref: "))
                {
                    string rf = head.Substring(5), common = git, cd = Path.Combine(git, "commondir");
                    if (File.Exists(cd)) common = Path.GetFullPath(Path.Combine(git, File.ReadAllText(cd).Trim()));
                    foreach (var dir in new[] { git, common })
                    {
                        var p = Path.Combine(dir, rf);
                        if (File.Exists(p)) { commit = File.ReadAllText(p).Trim(); break; }
                        var packed = Path.Combine(dir, "packed-refs");
                        if (File.Exists(packed)) foreach (var line in File.ReadAllLines(packed)) if (line.EndsWith(" " + rf)) { commit = line.Substring(0, line.IndexOf(' ')); break; }
                        if (commit.Length > 0) break;
                    }
                }
                else commit = head;
            }
            catch (Exception) { commit = ""; }
#endif
            return commit;
        }

        public static void Stepped() { if (Current != null) Current.Stepped(); }
        public static void Event(GameEvent e) { var c = Current; if (c != null) Safe(() => c.Event(e)); }
        public static void Tick() { var c = Current; if (c != null) Safe(() => c.Tick()); }

        /// <summary>Wraps one player action: records it with the step count, runs it, records whether the rules took it.</summary>
        public static bool Act(string kind, int a, int b, Func<bool> run, IDictionary<string, object> more = null)
        {
            var c = Current; Dictionary<string, object> line = null;
            if (c != null) Safe(() => line = c.Action(kind, a, b, more));
            bool ok = run();
            if (c != null && line != null) Safe(() => c.Done(line, ok));
            return ok;
        }

        public static void Note(string what, IDictionary<string, object> more = null) { var c = Current; if (c != null) Safe(() => c.Note(what, more)); }

        /// <summary>Closes the log in play: reason null means won or lost from the fight, or quit if it is not over.</summary>
        public static void End(string reason = null) { var c = Current; Current = null; if (c != null) Safe(() => c.End(reason)); }

        /// <summary>The fight is over: write the end line now (the results screen and a restart come later).</summary>
        public static void Over(Game g) { if (Current != null && ReferenceEquals(Current.G, g)) End(); }

        /// <summary>Scripts are about to reload (Editor). A reload wipes every static, so the fight in play would lose the rest of
        /// its log with no end line. Close it now with a note and the reason "reload". `PlayReloadLock` (Editor) holds reloads
        /// back while playing, so this is the fallback for a reload that happens anyway.</summary>
        public static void Reloading() { Note("reload"); End("reload"); }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        static void HookReload() { UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Reloading; }
#endif

        /// <summary>Nothing here throws into the game, but a log that stops must say so: one warning in the console, once per fight.</summary>
        static void Safe(Action a)
        {
            try { a(); }
            catch (Exception e)
            {
                if (Current != null) Debug.LogWarning("Play log stopped for this fight: " + e.GetType().Name + ": " + e.Message);
                Current = null;
            }
        }
    }
}
