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
        public const string HitBend = "hitbend", OneStar = "onestar", LightNext = "lightnext", Endings = "endings";
        public const string BriskCasts = "briskcasts", SwapWorth = "swapworth";
        public const string Landing = "landing", BossBreak = "bossbreak", Ladder = "ladder", Leftovers = "leftovers";
        public const string PiecesFromStart = "hpstart", Combo = "combo", ChainTaper = "chaintaper";
        /// <summary>Lab switches that start on without being favourites. Long chains charge less since 18 Dec (the owner: "yes we
        /// can try both"), after a 17-link chain took two thirds of a boss in one move. The others since 30 Dec (the owner: "make those
        /// recommendations on by default"): Wounded heroes, the four boss rules with Boss counter, and two for the feel of chains.</summary>
        public static readonly string[] LabOn = { PiecesFromStart, Combo, ChainTaper, "wounded", "counter", "roots", "icewall", "lure", "curtain", FuseLink, "quickchain" };
        public const string ReadableChains = "readablechains";
        /// <summary>Round 1 (docs/iteration-plan.md): special gems that touch reach for each other and a fusion is an event; the Discoveries page.</summary>
        public const string FuseLink = "fuselink", Discoveries = "discoveries";
        /// <summary>The journey (Data/JourneyData.cs): the path of fights is the first page and heroes are won on it. On since 28 Dec (the owner: "Build the journey").</summary>
        public const string Chapter = "chapter";
        /// <summary>Every hero and boss in Free play, won or not. The journey itself never looks at it.</summary>
        public const string AllOpen = "allopen";
        /// <summary>Vibration on a phone (Haptics.cs). On by default, a normal setting beside Sound.</summary>
        public const string Vibration = "vibration";
        /// <summary>Sound keys, read by Audio/HeroesAudio. Volumes are 0 to 10 (the stepper steps by 1).</summary>
        /// <summary>Shows the test buttons in the pause menu. Off by default, so the pause menu stays clean in normal play.</summary>
        public const string TestButtons = "testbuttons";
        /// <summary>Saves each fight as a play log file on this device (PlayLog.cs). On by default; nothing is sent anywhere.</summary>
        public const string PlayLogs = "playlogs";
        public const string Sound = "sound", SoundVolume = "soundvolume", Music = "music", MusicVolume = "musicvolume";

        static HeroesSettings cached; static bool tried; static List<SettingInfo> codeInfos;

        public static HeroesSettings I
        {
            get
            {
                if (cached == null && !tried) { tried = true; cached = WithNewWords(Resources.Load<HeroesSettings>("HeroesSettings")); }
                if (cached == null) { cached = CreateWithCodeDefaults(); }
                return cached;
            }
        }

        // The asset still holds the old labels until Heroes/Data/Build assets runs. The panels then show a copy with the new
        // words, so the asset on disk is never changed by the game. An asset that needs nothing is used as it is.
        static HeroesSettings WithNewWords(HeroesSettings asset)
        {
            if (asset == null) return null;
            var copy = Instantiate(asset); copy.name = asset.name; copy.hideFlags = HideFlags.DontSave;
            if (SettingText.Refresh(copy) > 0) return copy;
            if (Application.isPlaying) Destroy(copy); else DestroyImmediate(copy);
            return asset;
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
            l.Add(Toggle(Gate, SettingGroup.Settings, true, true));
            foreach (var sw in Data.LabSwitches)
            {
                bool fav = System.Array.IndexOf(Favourites, sw.Key) >= 0;
                l.Add(Toggle(sw.Key, SettingGroup.Lab, fav || System.Array.IndexOf(LabOn, sw.Key) >= 0, fav, sw.Name, LabText(sw)));
            }
            l.Add(Toggle(FastFx, SettingGroup.Lab, false, false));
            l.Add(Toggle(BriskCasts, SettingGroup.Lab, true, false));
            l.Add(Toggle(SwapWorth, SettingGroup.Lab, false, false));
            l.Add(Toggle(Landing, SettingGroup.Lab, false, false));
            l.Add(Toggle(BossBreak, SettingGroup.Lab, false, false));
            l.Add(Toggle(Ladder, SettingGroup.Lab, false, false));
            l.Add(Toggle(Leftovers, SettingGroup.Lab, false, false));
            l.Add(Toggle(Discoveries, SettingGroup.Lab, false, false));
            l.Add(Toggle(Chapter, SettingGroup.Lab, true, false));
            l.Add(Toggle(AllOpen, SettingGroup.Lab, false, false));
            l.Add(Toggle(HitBend, SettingGroup.Lab, false, false));
            l.Add(Toggle(OneStar, SettingGroup.Lab, false, false));
            l.Add(Toggle(LightNext, SettingGroup.Lab, false, false));
            l.Add(Toggle(ReadableChains, SettingGroup.Lab, false, false));
            l.Add(Toggle(Endings, SettingGroup.Lab, false, false));
            l.Add(Toggle(ReducedMotion, SettingGroup.Lab, false, false));
            // Sound sits in the Lab group: the short panel is pinned to the user's six picks and holds at most seven rows.
            l.Add(Toggle(Sound, SettingGroup.Lab, true, false));
            l.Add(Number(SoundVolume, SettingGroup.Lab, 0, 10, 8));
            l.Add(Toggle(Vibration, SettingGroup.Lab, true, false));
            l.Add(Toggle(Music, SettingGroup.Lab, false, false));
            l.Add(Number(MusicVolume, SettingGroup.Lab, 0, 10, 4));
            l.Add(Number(Level, SettingGroup.Debug, 1, 50, 1));
            l.Add(Number(Rank, SettingGroup.Debug, 0, 5, 0));
            foreach (var c in Data.Contracts) l.Add(Toggle(c.Key, SettingGroup.Main, false, false, c.Name, c.Text));
            l.Add(Choice(Boss, SettingGroup.Main, "run", new[] { "run", "0", "1", "2", "3" }, SettingText.BossNames()));
            l.Add(Choice(Mode, SettingGroup.Debug, "moves", new[] { "moves", "timed" }, SettingText.ModeNames()));
            l.Add(Toggle(TimedButton, SettingGroup.Debug, false, false));
            l.Add(Toggle(TestButtons, SettingGroup.Debug, false, false));
            l.Add(Toggle(PlayLogs, SettingGroup.Settings, true, false));
            foreach (var hero in AbilitySets.VariantHeroes()) l.Add(AbilityChoice(hero));
            foreach (var hero in PieceHeroes()) l.Add(PieceChoice(hero));
            return l;
        }

        /// <summary>Keys of the Lab's ability switch start with this; the value is "default" or a variant id of AbilitySets.</summary>
        public const string AbilityPrefix = "ability.", AbilityDefault = "default";
        /// <summary>The setting key of a hero's ability choice, such as ability.lio-briarshot.</summary>
        public static string AbilityKey(string hero) => AbilityPrefix + (hero ?? "").ToLowerInvariant().Replace(' ', '-');
        /// <summary>Every ability choice key, in roster order.</summary>
        public static IEnumerable<string> AbilityKeys() { foreach (var hero in AbilitySets.VariantHeroes()) yield return AbilityKey(hero); foreach (var hero in PieceHeroes()) yield return PieceKey(hero); }

        /// <summary>Keys of the Lab's piece power switch; the value is "default" or the key of one of Data.PieceOptions.</summary>
        public const string PiecePrefix = AbilityPrefix + "piece.";
        /// <summary>The setting key of a hero's piece power choice, such as ability.piece.wren-gloamweaver.</summary>
        public static string PieceKey(string hero) => PiecePrefix + (hero ?? "").ToLowerInvariant().Replace(' ', '-');
        /// <summary>The heroes whose piece has more than one power to choose from, in roster order.</summary>
        public static IEnumerable<string> PieceHeroes() { foreach (var col in Data.Heroes) foreach (var h in col) if (Data.PieceOptions.ContainsKey(h.Name)) yield return h.Name; }
        static SettingInfo PieceChoice(string hero)
        {
            var ps = Data.PieceOptions[hero]; var values = new string[ps.Length + 1]; var labels = new string[ps.Length + 1];
            values[0] = AbilityDefault; labels[0] = (Data.PiecePowerOf(hero)?.Name ?? "None") + " (default)";
            for (int i = 0; i < ps.Length; i++) { values[i + 1] = ps[i].Key; labels[i + 1] = ps[i].Name; }
            return new SettingInfo { key = PieceKey(hero), label = hero + ", piece", help = "What " + hero.Split(' ')[0] + "'s piece does on the board in your next fight.",
                kind = SettingKind.Choice, group = SettingGroup.Lab, defaultChoice = AbilityDefault, choices = values, choiceLabels = labels };
        }

        // One per hero with variants, in the Lab group and never a favourite, so it stays out of the short panel.
        static SettingInfo AbilityChoice(string hero)
        {
            var vs = AbilitySets.Variants(hero); var values = new string[vs.Length + 1]; var labels = new string[vs.Length + 1];
            values[0] = AbilityDefault; labels[0] = AbilityChoices.DefaultLabel(hero);
            for (int i = 0; i < vs.Length; i++) { values[i + 1] = vs[i].id; labels[i + 1] = vs[i].label; }
            string first = hero.Split(' ')[0];
            return new SettingInfo { key = AbilityKey(hero), label = hero, help = "Which ability " + first + " uses in your next fight. The first choice is the default.",
                kind = SettingKind.Choice, group = SettingGroup.Lab, defaultChoice = AbilityDefault, choices = values, choiceLabels = labels };
        }

        /// <summary>
        /// The user's picks (13 Dec, from their ticked HTML Lab panel): shown in the short Settings panel and on by default.
        /// Wait for boss hits (gate) is the sixth, Hero pieces the seventh (16 Dec: the one Lab mode that is now part of the base game). Next-gem preview is off by default (the user did not like it); it stays a Lab switch. Every other switch starts off and lives in the Lab panel; hero level,
        /// rank and the cutscene previews are in the Dev section.
        /// </summary>
        public static readonly string[] Favourites = { "elements", "teamup", "break", "pieces", "fusion", "heropieces" };

        // Lab rows whose rules text (Data.LabSwitches, in Logic) reads badly under its label; the Lab shows these instead.
        static string LabText(SwitchDef sw)
        {
            if (sw.Key == "heropieces")
                return "Each hero is also a gem with their face on the board, from their first cast."
                    + " Matched, it pays as usual, its power goes off, and another gem of that colour takes its place. "
                    + "Some powers work where the piece sits, and a glow shows what they reach. Clearing a hero piece next to another gives both extra charge.";
            return sw.Text;
        }

        // Labels and help come from SettingText. A switch that table does not know yet shows the words of the rules data.
        static SettingInfo Toggle(string key, SettingGroup g, bool on, bool fav, string label = "", string help = "") =>
            new SettingInfo { key = key, label = SettingText.Label(key, label), help = SettingText.Help(key, help), kind = SettingKind.Toggle, group = g, defaultOn = on, favourite = fav };
        static SettingInfo Number(string key, SettingGroup g, int min, int max, int def) =>
            new SettingInfo { key = key, label = SettingText.Label(key), help = SettingText.Help(key), kind = SettingKind.Number, group = g, min = min, max = max, defaultNumber = def };
        static SettingInfo Choice(string key, SettingGroup g, string def, string[] values, string[] labels) =>
            new SettingInfo { key = key, label = SettingText.Label(key), help = SettingText.Help(key), kind = SettingKind.Choice, group = g, defaultChoice = def, choices = values, choiceLabels = labels };

        // The ability switch is made from the tables in the code, so its rows come from there even when the asset holds older ones.
        static bool FromCode(string key) => key != null && key.StartsWith(AbilityPrefix, System.StringComparison.Ordinal);

        /// <summary>The entry for a key. A key missing from the asset (added to the code later) falls back to the code default.</summary>
        public SettingInfo Info(string key)
        {
            if (!FromCode(key)) foreach (var s in settings) if (s != null && s.key == key) return s;
            if (codeInfos == null) codeInfos = BuildCodeInfos();
            foreach (var s in codeInfos) if (s.key == key) return s;
            return null;
        }

        /// <summary>All settings: the asset's entries, then any code-default keys the asset lacks.</summary>
        public List<SettingInfo> All()
        {
            var l = settings.FindAll(s => s != null && !FromCode(s.key));
            if (codeInfos == null) codeInfos = BuildCodeInfos();
            foreach (var c in codeInfos) { bool has = false; foreach (var s in l) if (s.key == c.key) { has = true; break; } if (!has) l.Add(c); }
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
