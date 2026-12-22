using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.Presentation.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Sound soak (category AudioSoak). A bot plays one whole fight through the app, the Soak way, with the sound
    /// director allowed in batchmode, then checks the counters on HeroesAudio: match, cast, boss hit and UI sounds were
    /// each asked for at least once, no sound error was logged, and no more voices played at once than the pool holds
    /// (and no more copies of one sound than the limit). It cannot tell how anything sounds; only listening does that.
    /// </summary>
    [Category("AudioSoak")]
    public class AudioSoak
    {
        const int MaxFrames = 40000;
        const float MaxSeconds = 240f;
        const int MaxMoves = 90;

        static readonly int[][] Team = { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 2, 0 }, new[] { 3, 0 }, new[] { 4, 0 } };

        readonly List<string> problems = new List<string>();

        void OnLog(string msg, string stack, LogType type)
        {
            bool soundFault = (type == LogType.Warning) && msg != null && (msg.StartsWith("[Heroes] Sound error") || msg.StartsWith("[Heroes] Sound is off"));
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert || soundFault) problems.Add(type + ": " + msg);
        }

        [SetUp]
        public void Begin()
        {
            problems.Clear();
            HeroesAudio.AllowInBatchmode = true;
            HeroesAudio.ResetCounters();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void Cleanup()
        {
            Application.logMessageReceived -= OnLog;
            Time.captureFramerate = 0;
            CutsceneDirector.FastOverride = null;
            if (HeroesAudio.Instance != null) Object.DestroyImmediate(HeroesAudio.Instance.gameObject);
            HeroesAudio.AllowInBatchmode = false;
            HeroesAudio.IsPaused = null;
            SettingsStore.ClearSavedPlayerSettings();
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator OneBotFightAsksForEverySoundKind()
        {
            SettingsStore.ClearSavedPlayerSettings();
            yield return FxCapture.Load();
            HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app, "HeroesApp missing from the Main scene");
            app.Init();
            yield return FxCapture.Frames(3);
            var hg = FxCapture.Game;
            CutsceneDirector.FastOverride = true;

            // UI: a button made the one place buttons are made, clicked, and a back button
            var click = MakeButton(app.Frame, "Sound test");
            var back = MakeButton(app.Frame, "Close");
            click.button.onClick.Invoke(); yield return FxCapture.Frames(2);
            back.button.onClick.Invoke(); yield return FxCapture.Frames(2);
            Object.Destroy(click.rt.gameObject); Object.Destroy(back.rt.gameObject);

            app.OpenBossSelect(); yield return FxCapture.Frames(3);
            app.Store.SetBool("freepick", true);
            app.ChooseBoss("0"); yield return FxCapture.Frames(3);
            app.FreeTeam = new int[Team.Length][]; for (int i = 0; i < Team.Length; i++) app.FreeTeam[i] = (int[])Team[i].Clone();
            app.FreeCur = 0; app.FreePend = -1;
            yield return FxCapture.Frames(3);
            UnityEngine.Random.InitState(11);
            app.StartFightNow();
            yield return FxCapture.Frames(3);
            var g = app.Host.Game;
            Assert.IsNotNull(g, "no fight after start");

            var rnd = new System.Random(11);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int frames = 0, stuck = 0, offerWait = 0;
            bool shrunk = false;
            while (!g.over)
            {
                yield return null;
                frames++;
                if (frames > MaxFrames || clock.Elapsed.TotalSeconds > MaxSeconds) Assert.Fail("the fight did not end (" + frames + " frames, move " + g.made + ")");
                if (g.over) break;
                if (app.AnyMenuOpen) continue;
                if (g.offer != null) { if (++offerWait > 40) { offerWait = 0; Rules.PickBoost(g, 0); } continue; }
                if (hg.Busy || BossStage.InFlight != null || !Rules.BoardFree(g)) continue;
                if (g.made > MaxMoves) Assert.Fail("the fight did not end after " + MaxMoves + " moves");
                if (g.made >= 2 && TopUp(g)) continue;
                // the boss has to strike before it dies, or the hurt sounds are never asked for: keep it above 60% until a hero was hurt or blocked
                if (!Struck() && g.boss.Hp < g.boss.Max * 0.6) g.boss.Hp = g.boss.Max * 0.6;
                if (!shrunk && g.made >= 8 && AllFired(g) && Struck()) { g.boss.Hp = System.Math.Min(g.boss.Hp, 40); shrunk = true; }
                if (g.stash != null && Rules.CanSwap(g)) { for (int k = 0; k < g.gems.Length; k++) if (Rules.PlaceStash(g, k)) break; continue; }
                if (!Rules.CanSwap(g)) continue;
                if (Move(hg, g, rnd)) stuck = 0;
                else if (++stuck > 90) Assert.Fail("the bot found no legal swap");
            }
            // let the last beats, the death and the win or loss sound play out
            yield return FxCapture.Frames(180);

            int casts = 0; foreach (var id in new[] { SoundId.CastEmber, SoundId.CastTide, SoundId.CastGrove, SoundId.CastSun, SoundId.CastDusk }) casts += HeroesAudio.RequestedCount(id);
            int hits = 0; foreach (var id in new[] { SoundId.BossHitLight, SoundId.BossHitNormal, SoundId.BossHitHeavy, SoundId.MegaImpact }) hits += HeroesAudio.RequestedCount(id);
            string counts = Counts();
            Assert.Greater(HeroesAudio.RequestedCount(SoundId.Match), 0, "no match sound was asked for. " + counts);
            Assert.Greater(casts, 0, "no cast sound was asked for. " + counts);
            Assert.Greater(hits, 0, "no boss hit sound was asked for. " + counts);
            Assert.Greater(HeroesAudio.RequestedCount(SoundId.HeroHurt) + HeroesAudio.RequestedCount(SoundId.ShieldBlock), 0, "no hero hurt or shield block sound was asked for. " + counts);
            Assert.Greater(HeroesAudio.RequestedCount(SoundId.UiClick), 0, "no UI click was asked for. " + counts);
            Assert.Greater(HeroesAudio.RequestedCount(SoundId.UiBack), 0, "no UI back was asked for. " + counts);
            Assert.IsEmpty(problems, "errors while the sound ran:\n" + string.Join("\n", problems));

            var tk = Tuning<AudioTuning>.I;
            if (HeroesAudio.Instance != null) Assert.LessOrEqual(HeroesAudio.PeakVoices, HeroesAudio.VoiceLimit, "more voices at once than the pool holds");
            Assert.LessOrEqual(HeroesAudio.PeakSame, Mathf.Max(1, Mathf.Max(tk.maxSame, tk.maxSameMatch)), "more copies of one sound at once than the limit");
            Debug.Log("[AudioSoak] ok: " + (g.won ? "won" : "lost") + " in " + g.made + " moves, " + frames + " frames, peak voices " + HeroesAudio.PeakVoices + " of " + HeroesAudio.VoiceLimit + ", peak copies " + HeroesAudio.PeakSame + ". " + counts);
        }

        static bool Struck() => HeroesAudio.RequestedCount(SoundId.HeroHurt) + HeroesAudio.RequestedCount(SoundId.ShieldBlock) > 0;

        /// <summary>UiKit.Button through reflection: its optional alignment parameter is a TextMeshPro type this test assembly does not reference.</summary>
        static UiButton MakeButton(Transform parent, string label)
        {
            var m = typeof(UiKit).GetMethod("Button");
            var ps = m.GetParameters(); var args = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++)
            {
                object v = ps[i].HasDefaultValue ? ps[i].DefaultValue : null;
                if (v != null && ps[i].ParameterType.IsEnum && v.GetType() != ps[i].ParameterType) v = System.Enum.ToObject(ps[i].ParameterType, v);
                args[i] = v;
            }
            args[0] = parent; args[1] = label; args[2] = UiTheme.I; args[3] = false; args[4] = null;
            return (UiButton)m.Invoke(null, args);
        }

        static string Counts()
        {
            var sb = new System.Text.StringBuilder("requested:");
            foreach (var id in SoundBank.All) { int n = HeroesAudio.RequestedCount(id); if (n > 0) sb.Append(' ').Append(id).Append('=').Append(n); }
            return sb.ToString();
        }

        /// <summary>Best scoring legal swap (group sizes squared, fusion bonus, a little noise), as Soak. True when one was made.</summary>
        static bool Move(HeroesGame hg, Game g, System.Random rnd)
        {
            const int C = 5;
            var cand = new List<KeyValuePair<double, int>>();
            var G = g.gems;
            for (int j = 0; j < G.Length; j++)
                for (int q = 0; q < 2; q++)
                {
                    int b = q == 0 ? j + 1 : j + C;
                    if (b >= G.Length || (q == 0 && b % C == 0) || Rules.FixedCell(g, j) || Rules.FixedCell(g, b)) continue;
                    bool fuse = g.lab.fusion && g.sg[j] != 0 && g.sg[b] != 0;
                    int t = G[j]; G[j] = G[b]; G[b] = t;
                    Piece pj = null, pb = null;
                    if (g.piece != null) { pj = g.piece[j]; pb = g.piece[b]; g.piece[j] = pb; g.piece[b] = pj; }
                    var groups = Rules.FindGroups(g);
                    t = G[j]; G[j] = G[b]; G[b] = t;
                    if (g.piece != null) { g.piece[j] = pj; g.piece[b] = pb; }
                    if (groups.Count == 0 && !fuse) continue;
                    double sc = fuse ? 30 : 0;
                    foreach (var x in groups) sc += x.Cells.Count * x.Cells.Count + (x.Shape != "line" ? 12 : 0);
                    cand.Add(new KeyValuePair<double, int>(sc + rnd.NextDouble() * 6, j * 100 + b));
                }
            cand.Sort((x, y) => y.Key.CompareTo(x.Key));
            foreach (var c in cand) if (hg.TrySwap(c.Value / 100, c.Value % 100)) return true;
            // no match on the board: a hero piece may step without one, and the rules shuffle only when that is gone too
            for (int j = 0; j < G.Length; j++) { if (j % C != C - 1 && hg.TrySwap(j, j + 1)) return true; if (j + C < G.Length && hg.TrySwap(j, j + C)) return true; }
            return false;
        }

        /// <summary>Fills the bar of one living hero that has not fired and queues it, so every element casts in a short fight.</summary>
        static bool TopUp(Game g)
        {
            foreach (var h in g.team)
                if (!h.Bench && h.Hp > 0 && h.Fires == 0 && !h.Queued) { h.Charge = 0; h.Queued = true; g.queue.Add(h.Slot); return true; }
            return false;
        }

        static bool AllFired(Game g)
        {
            foreach (var h in g.team) if (!h.Bench && h.Hp > 0 && h.Fires == 0) return false;
            return true;
        }
    }
}
