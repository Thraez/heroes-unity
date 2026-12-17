using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Heroes.Presentation.Audio
{
    /// <summary>
    /// The sound director. Every call is static and safe at any time: with no director, in edit mode, in batchmode (the
    /// tests) or with Sound off it does nothing and throws nothing. The first call in Play mode creates the director
    /// (one GameObject, DontDestroyOnLoad) with a pool of AudioSources and an AudioListener when the scene has none.
    /// Clips are rendered by <see cref="SoundBank"/> on a worker thread at start and turned into AudioClips a few per
    /// frame; a sound asked for before its clip is ready is rendered on the spot. The contract for the hooks is in
    /// docs/audio.md.
    /// </summary>
    public sealed class HeroesAudio : MonoBehaviour
    {
        // ---------------- static API (the hooks call these) ----------------

        /// <summary>The live director, or null.</summary>
        public static HeroesAudio Instance => instance;

        /// <summary>
        /// Set by the game: return true while the fight is paused. Fight sounds pause with it and new ones are dropped;
        /// UI and result sounds still play, and the music drops to AudioTuning.pausedMusicLevel.
        /// </summary>
        public static Func<bool> IsPaused;

        /// <summary>A second pause switch for callers that prefer to push the state instead of setting IsPaused.</summary>
        public static void SetPaused(bool paused) { pausedFlag = paused; }

        /// <summary>Plays one sound. pitch 1 is as built; volume 0 to 1 on top of the group volume; pan -1 left to 1 right; variant -1 picks one.</summary>
        public static void Play(SoundId id, float pitch = 1, float volume = 1, float pan = 0, int variant = -1)
        {
            if ((int)id >= 0 && (int)id < Requested.Length) Requested[(int)id]++;
            var d = Ensure(); if (d == null) return;
            try { d.PlayNow(id, pitch, volume, pan, variant); } catch (Exception e) { d.Fail(e); }
        }

        /// <summary>
        /// A match: size is the gem count of the group (3, 4, 5 or more), chain the cascade level of this move (1 for the
        /// first match). The chime climbs one scale step per chain level and tops out on the eighth step.
        /// </summary>
        public static void Match(int size, int chain, float pan = 0)
        {
            var tk = Tuning<AudioTuning>.I;
            int step = Mathf.Clamp(chain - tk.chainForFirstStep, 0, SoundBank.MatchSteps - 1);
            var ladder = LadderTuning.On;
            Play(SoundId.Match, 1, ladder != null ? ladder.Chime(size, chain) : 1, pan, SoundBank.MatchVariant(size, step));
        }

        /// <summary>An ability cast, one voice per element: element is the Data.Cols index (0 Ember, 1 Tide, 2 Grove, 3 Sun, 4 Dusk).</summary>
        public static void Cast(int element, float pan = 0)
        {
            SoundId id;
            switch (element)
            {
                case 0: id = SoundId.CastEmber; break;
                case 1: id = SoundId.CastTide; break;
                case 2: id = SoundId.CastGrove; break;
                case 3: id = SoundId.CastSun; break;
                case 4: id = SoundId.CastDusk; break;
                default: return;
            }
            Play(id, 1, 1, pan);
        }

        /// <summary>A boss strike landing on the team: weight 0 light, 1 normal, 2 heavy.</summary>
        public static void BossHit(int weight, float pan = 0)
        {
            Play(weight <= 0 ? SoundId.BossHitLight : weight == 1 ? SoundId.BossHitNormal : SoundId.BossHitHeavy, 1, 1, pan);
        }

        /// <summary>A telegraph lock tick. tension 0 (calm, far off) to 3 (about to strike).</summary>
        public static void Telegraph(int tension) { Play(SoundId.TelegraphTick, 1, 1, 0, Mathf.Clamp(tension, 0, SoundBank.TelegraphLevels - 1)); }

        /// <summary>A results star: index 0, 1, 2 for the first, second, third star (each a step higher).</summary>
        public static void Star(int index) { Play(SoundId.Star, 1, 1, 0, Mathf.Clamp(index, 0, SoundBank.StarCount - 1)); }

        /// <summary>True for a button label that closes or goes back (Close, Back, Resume, Cancel), which gets the back sound.</summary>
        public static bool IsBackLabel(string label)
        {
            if (string.IsNullOrEmpty(label)) return false;
            var t = label.TrimStart();
            return t.StartsWith("Close", StringComparison.OrdinalIgnoreCase) || t.StartsWith("Back", StringComparison.OrdinalIgnoreCase)
                || t.StartsWith("Resume", StringComparison.OrdinalIgnoreCase) || t.StartsWith("Cancel", StringComparison.OrdinalIgnoreCase);
        }

        public static void UiClick() { Play(SoundId.UiClick); }
        public static void UiBack() { Play(SoundId.UiBack); }
        public static void ScreenOpen() { Play(SoundId.ScreenOpen); }

        /// <summary>Crossfades to a music loop (None fades out). Remembered while Music is off, and starts when it is turned on.</summary>
        public static void PlayMusic(MusicId id)
        {
            var d = Ensure(); if (d == null) return;
            d.wantMusic = id;
        }

        /// <summary>The music loop last asked for, whether or not Music is on.</summary>
        public static MusicId WantedMusic => instance != null ? instance.wantMusic : MusicId.None;

        /// <summary>Pan for a board or screen x given as 0 (left edge) to 1 (right edge): a gentle spread, never hard left or right.</summary>
        public static float PanFor(float x01) => Mathf.Clamp(x01 * 2 - 1, -1, 1) * 0.5f;

        /// <summary>Stops every sound now (for example when leaving a fight). Music keeps going.</summary>
        public static void StopAll()
        {
            if (instance == null) return;
            foreach (var v in instance.voices) { v.src.Stop(); v.pausedByUs = false; }
        }

        /// <summary>True when the director may exist: Play mode, not batchmode (unless a test allows it), not quitting.</summary>
        public static bool Allowed => Application.isPlaying && (!Application.isBatchMode || AllowInBatchmode) && !quitting;

        // ---------------- counters (for tests and the soak) ----------------

        /// <summary>Seconds from the boss death sound to the win fanfare, so the two do not land on top of each other.</summary>
        public const float WinAfterDeath = 0.6f;

        /// <summary>A test sets this to run the director in batchmode too. Off in the game.</summary>
        public static bool AllowInBatchmode;

        /// <summary>Calls per SoundId since the last ResetCounters, counted before any limit, setting or pause drops them, and with no director too.</summary>
        public static readonly int[] Requested = new int[Enum.GetValues(typeof(SoundId)).Length];

        /// <summary>Most voices playing at once, and most copies of one sound playing at once, since the last ResetCounters.</summary>
        public static int PeakVoices, PeakSame;

        /// <summary>The pool size, the most voices that can ever play at once (0 with no director).</summary>
        public static int VoiceLimit => instance != null ? instance.voices.Count : 0;

        public static int RequestedCount(SoundId id) => Requested[(int)id];

        public static void ResetCounters() { Array.Clear(Requested, 0, Requested.Length); PeakVoices = 0; PeakSame = 0; }

        /// <summary>The director, created on first use. Null when not allowed.</summary>
        public static HeroesAudio Ensure()
        {
            if (instance != null) return instance;
            if (!Allowed || failed) return null;
            try
            {
                var go = new GameObject("HeroesAudio");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<HeroesAudio>();
            }
            catch (Exception e) { failed = true; Debug.LogWarning("[Heroes] Sound is off: " + e.Message); instance = null; }
            return instance;
        }

        // ---------------- director ----------------

        sealed class Voice
        {
            public AudioSource src; public SoundId id; public SoundGroup group; public float baseVol, start, length, stopAt = -1, fade;
            public bool pausedByUs, big;
        }

        static HeroesAudio instance; static bool quitting, failed, pausedFlag;

        readonly List<Voice> voices = new List<Voice>();
        AudioClip[][] clips;
        readonly Dictionary<SoundId, float> lastPlay = new Dictionary<SoundId, float>();
        readonly ConcurrentQueue<(SoundId id, int v, float[] data)> readySfx = new ConcurrentQueue<(SoundId, int, float[])>();
        readonly ConcurrentQueue<(MusicId id, float[] data)> readyMusic = new ConcurrentQueue<(MusicId, float[])>();
        readonly Dictionary<MusicId, AudioClip> music = new Dictionary<MusicId, AudioClip>();
        readonly HashSet<MusicId> musicRendering = new HashSet<MusicId>();
        AudioSource musicA, musicB; MusicId wantMusic = MusicId.None, playingMusic = MusicId.None; float musicMix = 1;   // 1 = all A
        AudioListener ownListener; float nextListenerCheck;
        float master = 1, duckUntil = -10, duckEnd = -10;
        float pausedAt;
        bool wasPaused, soundOn = true, musicOn; float soundGain = 0.8f, musicGain = 0.4f;
        SoundParams prm; volatile bool dead; bool warned;

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            var tk = Tuning<AudioTuning>.I;
            prm = new SoundParams
            {
                matchBaseHz = tk.matchBaseHz, matchScale = (int[])(tk.matchScale ?? new SoundParams().matchScale).Clone(),
                fightLoop = Math.Max(4, Math.Round(tk.fightLoopSeconds)), menuLoop = Math.Max(4, Math.Round(tk.menuLoopSeconds)), megaLoop = Math.Max(4, Math.Round(tk.megaLoopSeconds)),
            };
            clips = new AudioClip[SoundBank.All.Length][];
            foreach (var id in SoundBank.All) clips[(int)id] = new AudioClip[SoundBank.Variants(id)];
            for (int i = 0; i < Mathf.Max(4, tk.poolSize); i++) voices.Add(new Voice { src = NewSource("Voice " + i, false) });
            musicA = NewSource("Music A", true); musicB = NewSource("Music B", true);
            CheckListener();
            ReadSettings();
            var p = prm;
            Task.Run(() =>
            {
                foreach (var id in SoundBank.All)
                    for (int v = 0; v < SoundBank.Variants(id); v++)
                    {
                        if (dead) return;
                        try { readySfx.Enqueue((id, v, SoundBank.Render(id, v, p))); } catch (Exception) { }
                    }
            });
        }

        AudioSource NewSource(string name, bool loop)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0; s.volume = 0; s.dopplerLevel = 0;
            return s;
        }

        void OnDestroy()
        {
            dead = true;
            if (instance == this) instance = null;
            foreach (var row in clips ?? new AudioClip[0][]) if (row != null) foreach (var c in row) if (c != null) Destroy(c);
            foreach (var c in music.Values) if (c != null) Destroy(c);
        }

        void OnApplicationQuit() { quitting = true; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; quitting = false; failed = false; pausedFlag = false; IsPaused = null; ResetCounters(); }

        void Fail(Exception e)
        {
            if (warned) return; warned = true;
            Debug.LogWarning("[Heroes] Sound error (further ones hidden): " + e);
        }

        AudioClip MakeClip(string name, float[] data)
        {
            var c = AudioClip.Create(name, data.Length, 1, Synth.Rate, false);
            c.SetData(data, 0); c.hideFlags = HideFlags.DontSave;
            return c;
        }

        AudioClip ClipFor(SoundId id, int v)
        {
            var row = clips[(int)id];
            if (row[v] == null) row[v] = MakeClip(id + " " + v, SoundBank.Render(id, v, prm));   // asked before the worker got there
            return row[v];
        }

        void ReadSettings()
        {
            var s = SettingsStore.I;
            soundOn = s.GetBool(HeroesSettings.Sound); musicOn = s.GetBool(HeroesSettings.Music);
            soundGain = Mathf.Clamp01(s.GetInt(HeroesSettings.SoundVolume) / 10f);
            musicGain = Mathf.Clamp01(s.GetInt(HeroesSettings.MusicVolume) / 10f);
        }

        bool Paused()
        {
            if (pausedFlag) return true;
            try { return IsPaused != null && IsPaused(); } catch (Exception) { return false; }
        }

        static bool IsBig(SoundId id) => id == SoundId.MegaImpact || id == SoundId.BossBreak || id == SoundId.BossDeath || id == SoundId.Win
            || id == SoundId.Loss || id == SoundId.BoardClear || id == SoundId.MegaWarning;
        static bool IsBurst(SoundId id) => id == SoundId.Match || id == SoundId.GemLand || id == SoundId.OrbArrive;
        static bool Jitters(SoundId id) => id == SoundId.GemLand || id == SoundId.GemSwap || id == SoundId.OrbArrive || id == SoundId.Blast || id == SoundId.HeroHurt;

        float GroupVolume(SoundGroup g, AudioTuning tk)
        {
            switch (g)
            {
                case SoundGroup.Board: return tk.boardVolume;
                case SoundGroup.Match: return tk.matchVolume;
                case SoundGroup.Ability: return tk.abilityVolume;
                case SoundGroup.Boss: return tk.bossVolume;
                case SoundGroup.Hero: return tk.heroVolume;
                case SoundGroup.Ui: return tk.uiVolume;
                default: return tk.resultVolume;
            }
        }

        void PlayNow(SoundId id, float pitch, float volume, float pan, int variant)
        {
            if (!soundOn || soundGain <= 0 || volume <= 0) return;
            var group = SoundBank.GroupOf(id);
            bool paused = Paused();
            if (paused && group != SoundGroup.Ui && group != SoundGroup.Result) return;   // nothing new from a paused fight
            var tk = Tuning<AudioTuning>.I; float now = Time.unscaledTime;
            float gap = IsBurst(id) ? tk.minGapBurst : tk.minGap;
            if (lastPlay.TryGetValue(id, out var last) && now - last < gap) return;
            lastPlay[id] = now;

            int n = SoundBank.Variants(id);
            int v = variant >= 0 ? Mathf.Clamp(variant, 0, n - 1) : SoundBank.RandomVariants(id) ? UnityEngine.Random.Range(0, n) : 0;
            var clip = ClipFor(id, v);

            // too many of this sound: the oldest copy gives way to the new one
            int max = id == SoundId.Match ? tk.maxSameMatch : tk.maxSame, same = 0; Voice oldestSame = null;
            foreach (var x in voices) if (x.src.isPlaying && x.id == id) { same++; if (oldestSame == null || x.start < oldestSame.start) oldestSame = x; }
            Voice voice = same >= Mathf.Max(1, max) ? oldestSame : null;
            if (voice == null) foreach (var x in voices) if (!x.src.isPlaying && !x.pausedByUs) { voice = x; break; }
            if (voice == null) foreach (var x in voices) if (!x.big && (voice == null || x.start < voice.start)) voice = x;
            if (voice == null) return;

            if (Jitters(id)) pitch *= 1 + UnityEngine.Random.Range(-tk.pitchJitter, tk.pitchJitter);
            pitch = Mathf.Clamp(pitch, 0.25f, 3f);
            voice.src.Stop();
            voice.id = id; voice.group = group; voice.baseVol = Mathf.Clamp01(volume); voice.start = now; voice.big = IsBig(id);
            voice.length = clip.length / pitch; voice.stopAt = -1; voice.pausedByUs = false;
            if (group == SoundGroup.Ability && id != SoundId.AbilityReady && SettingsStore.I.GetBool(HeroesSettings.FastFx))
            { voice.stopAt = now + tk.fastCastSeconds; voice.fade = Mathf.Max(0.01f, tk.fastCastFade); }
            voice.src.clip = clip; voice.src.pitch = pitch; voice.src.panStereo = Mathf.Clamp(pan, -1, 1);
            voice.src.volume = VoiceVolume(voice, tk, now);
            voice.src.Play();
            int playing = 0, copies = 0; foreach (var x in voices) if (x.src.isPlaying) { playing++; if (x.id == id) copies++; }
            PeakVoices = Mathf.Max(PeakVoices, playing); PeakSame = Mathf.Max(PeakSame, copies);
            if (voice.big) { duckUntil = now + tk.duckHold; duckEnd = duckUntil + tk.duckRelease; }
        }

        float Duck(float now, AudioTuning tk)
        {
            if (now < duckUntil) return 1;
            if (now >= duckEnd) return 0;
            return 1 - (now - duckUntil) / Mathf.Max(0.01f, tk.duckRelease);
        }

        float VoiceVolume(Voice v, AudioTuning tk, float now)
        {
            float vol = v.baseVol * GroupVolume(v.group, tk) * soundGain * master;
            if (!v.big) vol *= Mathf.Lerp(1, tk.duckSoundsTo, Duck(now, tk));
            if (v.stopAt >= 0 && now > v.stopAt) vol *= Mathf.Clamp01(1 - (now - v.stopAt) / v.fade);
            return vol;
        }

        void Update()
        {
            try { Tick(); } catch (Exception e) { Fail(e); }
        }

        void Tick()
        {
            float now = Time.unscaledTime; var tk = Tuning<AudioTuning>.I;
            if (now >= nextListenerCheck) { nextListenerCheck = now + 1; CheckListener(); }
            ReadSettings();

            // finished clips from the worker, a few per frame
            for (int k = 0; k < 12 && readySfx.TryDequeue(out var r); k++)
                if (clips[(int)r.id][r.v] == null) clips[(int)r.id][r.v] = MakeClip(r.id + " " + r.v, r.data);
            while (readyMusic.TryDequeue(out var m)) { music[m.id] = MakeClip("Music " + m.id, m.data); musicRendering.Remove(m.id); }

            // pause: fight voices hold, UI and results carry on
            bool paused = Paused();
            if (paused != wasPaused)
            {
                wasPaused = paused;
                // a held voice's clock stands still: its start and its Fast effects cut-off move on by the time it was held
                float held = paused ? 0 : now - pausedAt; if (paused) pausedAt = now;
                foreach (var v in voices)
                {
                    if (v.group == SoundGroup.Ui || v.group == SoundGroup.Result) continue;
                    if (paused && v.src.isPlaying) { v.src.Pause(); v.pausedByUs = true; }
                    else if (!paused && v.pausedByUs) { v.src.UnPause(); v.pausedByUs = false; v.start += held; if (v.stopAt >= 0) v.stopAt += held; }
                }
            }

            // soft limiter: estimate the loudness still to come from each voice and turn all down to fit
            float sum = 0;
            foreach (var v in voices)
            {
                if (!v.src.isPlaying) continue;
                float left = v.length > 0 ? Mathf.Clamp01(1 - (now - v.start) / v.length) : 0;
                sum += v.baseVol * GroupVolume(v.group, tk) * left;
                if (v.stopAt >= 0 && now > v.stopAt + v.fade) v.src.Stop();
            }
            float target = sum > tk.limiterThreshold && sum > 0 ? tk.limiterThreshold / sum : 1;
            master = target < master ? target : Mathf.MoveTowards(master, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, tk.limiterRelease));
            foreach (var v in voices) if (v.src.isPlaying) v.src.volume = VoiceVolume(v, tk, now);
            // Sound off stops held voices too: a paused voice is not playing, and would start again on resume
            if (!soundOn) foreach (var v in voices) if (v.src.isPlaying || v.pausedByUs) { v.src.Stop(); v.pausedByUs = false; }

            TickMusic(now, tk, paused);
        }

        void TickMusic(float now, AudioTuning tk, bool paused)
        {
            var want = musicOn && musicGain > 0 ? wantMusic : MusicId.None;
            if (want != MusicId.None && !music.ContainsKey(want) && !musicRendering.Contains(want))
            {
                musicRendering.Add(want); var id = want; var p = prm;
                Task.Run(() => { if (dead) return; try { readyMusic.Enqueue((id, SoundBank.RenderMusic(id, p))); } catch (Exception) { } });
            }
            // start the crossfade once the wanted loop is ready (or right away when fading to silence)
            if (want != playingMusic && (want == MusicId.None || music.ContainsKey(want)))
            {
                // the quieter source takes the new loop
                bool toA = musicMix < 0.5f;
                var next = toA ? musicA : musicB;
                next.Stop();
                if (want != MusicId.None) { next.clip = music[want]; next.volume = 0; next.Play(); }
                playingMusic = want;
                musicTarget = toA ? 1 : 0;
                if (want == MusicId.None) musicFadeOut = true; else musicFadeOut = false;
            }
            musicMix = Mathf.MoveTowards(musicMix, musicTarget, Time.unscaledDeltaTime / Mathf.Max(0.05f, tk.musicFade));
            musicLevel = Mathf.MoveTowards(musicLevel, musicFadeOut ? 0 : 1, Time.unscaledDeltaTime / Mathf.Max(0.05f, tk.musicFade));
            float lvl = tk.musicVolume * musicGain * musicLevel * Mathf.Lerp(1, tk.duckMusicTo, Duck(now, tk)) * (paused ? tk.pausedMusicLevel : 1);
            musicA.volume = lvl * musicMix; musicB.volume = lvl * (1 - musicMix);
            if (musicA.isPlaying && musicMix <= 0.001f) musicA.Stop();
            if (musicB.isPlaying && musicMix >= 0.999f) musicB.Stop();
            if (musicFadeOut && musicLevel <= 0.001f) { musicA.Stop(); musicB.Stop(); }
        }

        float musicTarget = 1, musicLevel = 1; bool musicFadeOut;

        /// <summary>Keeps exactly one listener: ours only when the scene has no other enabled one.</summary>
        void CheckListener()
        {
            bool other = false;
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (l != ownListener && l.isActiveAndEnabled) { other = true; break; }
            if (other) { if (ownListener != null) ownListener.enabled = false; }
            else { if (ownListener == null) ownListener = gameObject.AddComponent<AudioListener>(); ownListener.enabled = true; }
        }
    }
}
