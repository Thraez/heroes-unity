using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Heroes.Logic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// "Share play logs" in Settings. On a phone it makes a zip of cleaned copies of the last fights and opens Android's own share
    /// menu, where the player picks a target or backs out. The game itself sends nothing and has no code that could. On a PC it opens the folder.
    /// The files on the device are never changed. See docs/play-logs.md, "Sharing".
    /// </summary>
    public static class PlayLogShare
    {
        /// <summary>The newest fights that go in one zip. The tap waits while it is made: about 20 ms a log on a PC, several times that on a phone.</summary>
        public const int Most = 20;
        public const string ZipName = "heroes-playlogs.zip";

        /// <summary>The header fields that may leave the device. A field that is not here stays home, so a new one has to be let in on purpose.
        /// Left out: the local time (with the UTC time it gives the time zone), the exact time, and the exact screen and dpi (together they come close to naming a phone model).</summary>
        static readonly HashSet<string> Head = new HashSet<string>
        {
            "k", "format", "dt", "options", "defaults", "fights", "bosses", "single", "mode", "level", "rank", "labOn", "team", "kind", "fightCount",
            "version", "commit", "unity", "platform", "settings", "contracts",
        };
        static readonly string[] Lines = { "{\"k\":\"ev\"", "{\"k\":\"act\"", "{\"k\":\"move\"", "{\"k\":\"note\"", "{\"k\":\"end\"" };
        // a drive or a phone path, a network path, an e-mail address, a web address
        static readonly char[] Signs = { '/', '\\', '@' };   // each of those has one of these, and nearly no line does: the slow check is for the rest
        static readonly Regex Personal = new Regex(@"[A-Za-z]:(\\\\|/)|\\\\\\\\|/(data|storage|sdcard|home|Users|mnt|var|tmp|private)/|[\w.+-]+@[\w-]+\.\w|\w+://", RegexOptions.CultureInvariant);

        /// <summary>One line as it may be shared, or null when it must not be: not a line the log writes, or it holds a path, an address or one of <paramref name="names"/>.</summary>
        public static string Clean(string line, IReadOnlyList<string> names = null)
        {
            if (string.IsNullOrEmpty(line)) return null;
            if (line.StartsWith("{\"k\":\"head\"", StringComparison.Ordinal))
            {
                if (!(PlayJson.Parse(line) is Dictionary<string, object> h)) return null;
                var o = new Dictionary<string, object>(); foreach (var kv in h) if (Head.Contains(kv.Key)) o[kv.Key] = kv.Value;
                if (h.TryGetValue("utc", out var utc) && utc is string u && u.Length >= 10) o["day"] = u.Substring(0, 10);
                if (h.TryGetValue("screen", out var sc) && sc is List<object> wh && wh.Count == 2 && wh[0] is double w && wh[1] is double t && w > 0) o["aspect"] = Math.Round(t / w, 1);
                line = PlayJson.Line(o);
            }
            else if (!Lines.Any(p => line.StartsWith(p, StringComparison.Ordinal)) || !line.EndsWith("}", StringComparison.Ordinal)) return null;
            if (line.IndexOfAny(Signs) >= 0 && Personal.IsMatch(line)) return null;
            if (names != null) foreach (var n in names) if (!string.IsNullOrEmpty(n) && n.Length >= 3 && line.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0) return null;
            return line;
        }

        /// <summary>A whole log, cleaned, or null: it has no header, or a line that must not go. A last line cut off by a crash is dropped.</summary>
        public static string CleanLog(IReadOnlyList<string> lines, IReadOnlyList<string> names = null)
        {
            if (lines == null || lines.Count == 0 || !lines[0].StartsWith("{\"k\":\"head\"", StringComparison.Ordinal)) return null;
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Length == 0) continue;
                if (i > 0 && i == lines.Count - 1 && !lines[i].EndsWith("}", StringComparison.Ordinal)) break;
                var c = Clean(lines[i], names); if (c == null) return null; sb.Append(c).Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>Writes the zip of the newest fights. The files in it are only numbered, since a log's own name holds the time of the fight. Returns how many went in and how many were refused.</summary>
        public static (int shared, int refused) Zip(string folder, string zip, IReadOnlyList<string> names = null)
        {
            int n = 0, no = 0; Directory.CreateDirectory(Path.GetDirectoryName(zip)); if (File.Exists(zip)) File.Delete(zip);
            if (!Directory.Exists(folder)) return (0, 0);
            var files = Directory.GetFiles(folder, "*.jsonl").OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal).ToList(); if (files.Count > Most) files.RemoveRange(0, files.Count - Most);
            using (var z = new ZipArchive(File.Create(zip), ZipArchiveMode.Create))
                foreach (var f in files)
                {
                    string text; try { text = CleanLog(File.ReadAllLines(f), names); } catch (Exception) { text = null; }
                    if (text == null) { no++; continue; }
                    var e = z.CreateEntry("fight-" + (++n).ToString("000", CultureInfo.InvariantCulture) + ".jsonl", System.IO.Compression.CompressionLevel.Optimal);
                    e.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
                    using (var w = new StreamWriter(e.Open(), new UTF8Encoding(false))) w.Write(text);
                }
            if (n == 0) File.Delete(zip);
            return (n, no);
        }

        /// <summary>What must never show up in a shared file on this device, on top of the patterns.</summary>
        static List<string> Names()
        {
            var l = new List<string> { Application.persistentDataPath };
            if (Application.platform == RuntimePlatform.Android) l.Add(SystemInfo.deviceModel);
            else try { l.Add(Environment.UserName); l.Add(Environment.MachineName); } catch (Exception) { }
            return l;
        }

        /// <summary>True where the button shares; false where it opens the folder.</summary>
        public static bool Shares => Application.platform == RuntimePlatform.Android;

        /// <summary>The button. Returns what to tell the player, or null when a window opened.</summary>
        public static string Press()
        {
            try
            {
                if (Shares) return Share();
                Directory.CreateDirectory(PlayLog.Folder); Application.OpenURL(new Uri(PlayLog.Folder).AbsoluteUri); return null;
            }
            catch (Exception e) { Debug.LogWarning("Share play logs: " + e.GetType().Name + ": " + e.Message); return "That did not work. The logs are still on this device."; }
        }

        static string Share()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var cache = activity.Call<AndroidJavaObject>("getCacheDir"))
            {
                // the one folder Assets/Plugins/Android/HeroesShare.androidlib lets another app read, and only the file the player shares
                string zip = Path.Combine(cache.Call<string>("getAbsolutePath"), "share", ZipName);
                var (n, no) = Zip(PlayLog.Folder, zip, Names());
                if (n == 0) return no > 0 ? "Nothing was shared: the logs could not be read, or hold something personal." : "No play logs yet. Play a fight first.";
                using (var file = new AndroidJavaObject("java.io.File", zip))
                using (var provider = new AndroidJavaClass("androidx.core.content.FileProvider"))
                using (var uri = provider.CallStatic<AndroidJavaObject>("getUriForFile", activity, activity.Call<string>("getPackageName") + ".heroesshare", file))
                using (var clip = new AndroidJavaClass("android.content.ClipData"))
                using (var intents = new AndroidJavaClass("android.content.Intent"))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                {
                    intent.Call<AndroidJavaObject>("setType", "application/zip")?.Dispose();
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri)?.Dispose();
                    using (var data = clip.CallStatic<AndroidJavaObject>("newRawUri", "", uri)) intent.Call("setClipData", data);
                    intent.Call<AndroidJavaObject>("addFlags", 1)?.Dispose();   // FLAG_GRANT_READ_URI_PERMISSION
                    using (var chooser = intents.CallStatic<AndroidJavaObject>("createChooser", intent, "Share play logs")) activity.Call("startActivity", chooser);
                }
                return n + (n == 1 ? " fight" : " fights") + " in the zip" + (no > 0 ? ", " + no + " left out" : "") + ".";
            }
#else
            return null;
#endif
        }
    }
}
