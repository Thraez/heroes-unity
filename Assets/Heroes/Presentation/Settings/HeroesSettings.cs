using System;
using System.Collections.Generic;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    public enum SettingKind { Toggle, Number, Choice }
    /// <summary>Where a setting is shown. Main: the boss and team screen. Settings: the short panel. Lab: behind the Lab row. Debug: hidden by default.</summary>
    public enum SettingGroup { Main, Settings, Lab, Debug }

    /// <summary>One user-facing setting: its key, text, kind, default and where it shows. Edit these in the Inspector on the HeroesSettings asset.</summary>
    [Serializable]
    public sealed class SettingInfo
    {
        [Tooltip("Stable key. Lab switch and contract keys match the rules (shapes, bench, ...). Do not rename.")]
        public string key;
        public string label;
        [TextArea(1, 4)] public string help;
        public SettingKind kind;
        public SettingGroup group;
        [Tooltip("Tick to show this setting in the short Settings panel whatever its group.")]
        public bool favourite;
        [Tooltip("Number kind only: smallest and largest value.")]
        public int min, max;
        [Tooltip("Toggle kind: the default.")] public bool defaultOn;
        [Tooltip("Number kind: the default.")] public int defaultNumber;
        [Tooltip("Choice kind: the default, one of the choice values.")] public string defaultChoice;
        [Tooltip("Choice kind: the stored values.")] public string[] choices;
        [Tooltip("Choice kind: the names players see, same order as the values.")] public string[] choiceLabels;

        public bool InShortPanel => favourite || group == SettingGroup.Settings;
        public SettingInfo Copy() => (SettingInfo)MemberwiseClone();
    }

    /// <summary>
    /// The default of every setting plus the text and grouping the settings panels draw. Made by Heroes/Data/Build assets
    /// from code defaults into Resources/HeroesSettings.asset. When the asset is missing, I builds the same defaults in code.
    /// Live (player) values are in SettingsStore.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Settings", fileName = "HeroesSettings")]
    public sealed class HeroesSettings : ScriptableObject
    {
        public List<SettingInfo> settings = new List<SettingInfo>();

        // Keys of the settings that are not Lab switches or contracts.
        public const string Gate = "gate", FastFx = "fastfx", ReducedMotion = "reducedmotion", Level = "level", Rank = "rank", Mode = "mode", Boss = "boss", TimedButton = "timedbutton";
        /// <summary>Sound keys, read by Audio/HeroesAudio. Volumes are 0 to 10 (the stepper steps by 1).</summary>
        public const string Sound = "sound", SoundVolume = "soundvolume", Music = "music", MusicVolume = "musicvolume";

        static HeroesSettings cached; static bool tried; static List<SettingInfo> codeInfos;

        public static HeroesSettings I
        {
            get
            {
                if (cached == null && !tried) { tried = true; cached = Resources.Load<HeroesSettings>("HeroesSettings"); }
                if (cached == null) { cached = CreateWithCodeDefaults(); }
                return cached;
            }
        }

        /// <summary>Forget the cached asset (tests, and after the editor rebuilds it).</summary>
        public static void ClearCache() { cached = null; tried = false; }

        public static HeroesSettings CreateWithCodeDefaults()
        {
            var s = CreateInstance<HeroesSettings>();
            s.hideFlags = HideFlags.DontSave;
            s.ResetToCodeDefaults();
            return s;
        }

        public void ResetToCodeDefaults() { settings = BuildCodeInfos(); }

        /// <summary>Every setting with its code default, fresh copies each call.</summary>
        public static List<SettingInfo> BuildCodeInfos()
        {
            var l = new List<SettingInfo>();
            l.Add(Toggle(Gate, "Wait for boss hits to land", "Input is held while a boss attack plays. In timed mode this stays off because the clock keeps running.", SettingGroup.Settings, true, true));
            foreach (var sw in Data.LabSwitches)
            {
                bool fav = System.Array.IndexOf(Favourites, sw.Key) >= 0;
                l.Add(Toggle(sw.Key, sw.Name, LabText(sw), SettingGroup.Lab, fav, fav));
            }
            l.Add(Toggle(FastFx, "Fast effects", "Short ability cutscenes: 1.2 seconds instead of 2.4 or 3.2.", SettingGroup.Lab, false, false));
            l.Add(Toggle(ReducedMotion, "Reduced motion", "No screen shake or tilt; impact frames become a local flash.", SettingGroup.Lab, false, false));
            // Sound sits in the Lab group: the short panel is pinned to the user's six picks and holds at most seven rows.
            l.Add(Toggle(Sound, "Sound", "Sound effects for gems, abilities, the boss and the menus.", SettingGroup.Lab, true, false));
            l.Add(Number(SoundVolume, "Sound volume", "Loudness of the sound effects, 0 to 10.", SettingGroup.Lab, 0, 10, 8));
            l.Add(Toggle(Music, "Music", "A quiet music loop under the fight and the menus. Off by default.", SettingGroup.Lab, false, false));
            l.Add(Number(MusicVolume, "Music volume", "Loudness of the music, 0 to 10. Starts below the sound volume so it stays in the background.", SettingGroup.Lab, 0, 10, 4));
            l.Add(Number(Level, "Hero level", "Hero level, 1 to 50: +2% health and attack a level.", SettingGroup.Debug, 1, 50, 1));
            l.Add(Number(Rank, "Rank", "Rank, 0 to 5: +10% health, attack and ability strength a rank.", SettingGroup.Debug, 0, 5, 0));
            foreach (var c in Data.Contracts)
                l.Add(Toggle(c.Key, c.Name, c.Text + ". Pick at most " + Data.ConMax + "; each adds 25% to the score.", SettingGroup.Main, false, false));
            l.Add(Choice(Boss, "Boss", "Fight all three bosses in a row, or one boss.", SettingGroup.Main, "run",
                new[] { "run", "0", "1", "2", "3" }, new[] { "All three in a row", "The Hollow Colossus", "The Rime Warden", "The Veil Tyrant", "The Cinder Swarm" }));
            l.Add(Choice(Mode, "Mode", "Moves: the boss acts after a number of your moves. Timed: the boss acts every " + Js.NumStr(Data.TickS) + " seconds.", SettingGroup.Debug, "moves",
                new[] { "moves", "timed" }, new[] { "Moves", "Timed" }));
            l.Add(Toggle(TimedButton, "Show the timed mode button", "The timed button is hidden by default.", SettingGroup.Debug, false, false));
            return l;
        }

        /// <summary>
        /// The user's picks (13 Dec, from their ticked HTML Lab panel): shown in the short Settings panel and on by default.
        /// Wait for boss hits (gate) is the sixth. Next-gem preview is off by default (the user did not like it); it stays a Lab switch. Every other switch starts off and lives in the Lab panel; hero level,
        /// rank and the cutscene previews are in the Dev section.
        /// </summary>
        public static readonly string[] Favourites = { "elements", "teamup", "break", "pieces", "fusion" };

        // The checklist names two stale texts: the Free picks line says 15 heroes, there are 17.
        static string FixText(string t) => t.Replace("any 5 of the 15 heroes", "any 5 of the 17 heroes");

        // Lab rows whose rules text (Data.LabSwitches, in Logic) reads badly under its label; the Lab shows these instead.
        static string LabText(SwitchDef sw)
        {
            if (sw.Key == "heropieces")
                return "Each hero is also a gem on the board, with their face on it. Match it like a gem of its colour: it pays as usual, its power goes off, "
                    + "and it drops back in at the top of its column once the board settles. Some powers work while the piece sits still (a glow shows what they reach). "
                    + "Hero pieces side by side team up: two gain charge, three or more hit together. Not balanced yet: fights get much shorter.";
            return FixText(sw.Text);
        }

        static SettingInfo Toggle(string key, string label, string help, SettingGroup g, bool on, bool fav) =>
            new SettingInfo { key = key, label = label, help = help, kind = SettingKind.Toggle, group = g, defaultOn = on, favourite = fav };
        static SettingInfo Number(string key, string label, string help, SettingGroup g, int min, int max, int def) =>
            new SettingInfo { key = key, label = label, help = help, kind = SettingKind.Number, group = g, min = min, max = max, defaultNumber = def };
        static SettingInfo Choice(string key, string label, string help, SettingGroup g, string def, string[] values, string[] labels) =>
            new SettingInfo { key = key, label = label, help = help, kind = SettingKind.Choice, group = g, defaultChoice = def, choices = values, choiceLabels = labels };

        /// <summary>The entry for a key. A key missing from the asset (added to the code later) falls back to the code default.</summary>
        public SettingInfo Info(string key)
        {
            foreach (var s in settings) if (s != null && s.key == key) return s;
            if (codeInfos == null) codeInfos = BuildCodeInfos();
            foreach (var s in codeInfos) if (s.key == key) return s;
            return null;
        }

        /// <summary>All settings: the asset's entries, then any code-default keys the asset lacks.</summary>
        public List<SettingInfo> All()
        {
            var l = new List<SettingInfo>(settings);
            if (codeInfos == null) codeInfos = BuildCodeInfos();
            foreach (var c in codeInfos) { bool has = false; foreach (var s in settings) if (s != null && s.key == c.key) { has = true; break; } if (!has) l.Add(c); }
            l.RemoveAll(s => s == null);
            return l;
        }

        public List<SettingInfo> InGroup(SettingGroup g) => All().FindAll(s => s.group == g);
        /// <summary>The short Settings panel: favourites plus the Settings group.</summary>
        public List<SettingInfo> ShortPanel() => All().FindAll(s => s.InShortPanel);
        /// <summary>The Lab panel: Lab group entries that are not already in the short panel.</summary>
        public List<SettingInfo> LabPanel() => All().FindAll(s => s.group == SettingGroup.Lab && !s.InShortPanel);

        public bool DefaultBool(string key) { var i = Info(key); return i != null && i.defaultOn; }
        public int DefaultInt(string key) { var i = Info(key); return i == null ? 0 : i.defaultNumber; }
        public string DefaultString(string key) { var i = Info(key); return i == null ? null : i.defaultChoice; }
    }
}
