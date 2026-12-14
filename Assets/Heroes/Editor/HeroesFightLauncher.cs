using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Heroes, Fight Launcher: pick a boss, a team, a seed, the Lab switches, level, rank and mode, then press Play. The window
    /// hands the choice to HeroesApp (HeroesApp.PendingOptions, plus a copy in the Editor session that survives the script
    /// reload on entering Play mode) and HeroesApp starts that fight instead of the boss select screen. What the player stored
    /// (team, boss, contracts, settings) is not touched.
    /// </summary>
    public sealed class HeroesFightLauncher : EditorWindow
    {
        const string ScenePath = "Assets/Heroes/Scenes/Main.unity";

        [SerializeField] int boss = -1;                                  // -1 = the run of three, else 0..3
        [SerializeField] int[] pick = { 1, 1, 1, 1, 1 };                 // per colour column
        [SerializeField] int seed;                                       // 0 = random
        [SerializeField] int level = 1, rank;
        [SerializeField] bool timed;
        [SerializeField] List<string> labOn = new List<string>();
        Vector2 scroll;

        [MenuItem("Heroes/Fight Launcher")]
        public static void Open() { var w = GetWindow<HeroesFightLauncher>("Fight Launcher"); w.minSize = new Vector2(360, 520); w.Show(); }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("Starts a fight in Play mode with these choices. The boss select screen is skipped for this one run.", MessageType.None);
            scroll = EditorGUILayout.BeginScrollView(scroll);

            // boss: the run, then one entry per boss from the rules data
            var bossNames = new List<string> { "All three in a row" };
            foreach (var b in Data.Bosses) bossNames.Add(b.Name);
            boss = EditorGUILayout.Popup("Boss", boss + 1, bossNames.ToArray()) - 1;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Team (one hero per colour)", EditorStyles.boldLabel);
            if (pick == null || pick.Length != 5) pick = new[] { 1, 1, 1, 1, 1 };
            for (int c = 0; c < 5; c++)
            {
                var row = Data.Heroes[c];
                var names = new string[row.Length];
                for (int i = 0; i < row.Length; i++) names[i] = row[i].Name;
                pick[c] = Mathf.Clamp(pick[c], 0, row.Length - 1);
                pick[c] = EditorGUILayout.Popup(Data.Cols[c].Name, pick[c], names);
            }

            EditorGUILayout.Space();
            seed = Mathf.Max(0, EditorGUILayout.IntField(new GUIContent("Seed", "0 picks a random seed."), seed));
            level = EditorGUILayout.IntSlider("Hero level", level, 1, 50);
            rank = EditorGUILayout.IntSlider("Rank", rank, 0, 5);
            timed = EditorGUILayout.Popup("Mode", timed ? 1 : 0, new[] { "Moves", "Timed" }) == 1;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Lab switches", EditorStyles.boldLabel);
            if (labOn == null) labOn = new List<string>();
            foreach (var sw in Data.LabSwitches)
            {
                bool on = labOn.Contains(sw.Key);
                bool now = EditorGUILayout.ToggleLeft(new GUIContent(sw.Name, sw.Text), on);
                if (now && !on) labOn.Add(sw.Key); else if (!now && on) labOn.Remove(sw.Key);
            }
            EditorGUILayout.EndScrollView();

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Play", GUILayout.Height(32))) Play();
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorGUILayout.HelpBox("Stop Play mode first.", MessageType.Info);
        }

        HeroesApp.PendingFight Build()
        {
            var f = new HeroesApp.PendingFight
            {
                seed = seed, level = level, rank = rank, boss = boss, mode = timed ? "timed" : "moves",
                lab = string.Join(",", labOn), teamPick = (int[])pick.Clone(), teamC = new[] { 0, 1, 2, 3, 4 },
                pairs = labOn.Contains("freepick"),
            };
            return f;
        }

        void Play()
        {
            var fight = Build();
            if (!EditorSceneManager.GetActiveScene().path.Equals(ScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            HeroesApp.PendingOptions = fight.ToOptions();
            SessionState.SetString(HeroesApp.PendingKey, JsonUtility.ToJson(fight));
            EditorApplication.EnterPlaymode();
        }
    }
}
