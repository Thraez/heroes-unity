using System;
using S = Heroes.Presentation.Audio.Synth;

namespace Heroes.Presentation.Audio
{
    /// <summary>Every one-shot sound. The order is stable; add new ids at the end.</summary>
    public enum SoundId
    {
        GemSwap, SwapFail, GemLand, Match, SpecialBorn, Blast, Prism, BoardClear, OrbArrive,
        AbilityReady, CastEmber, CastTide, CastGrove, CastSun, CastDusk,
        TelegraphTick, BossHitLight, BossHitNormal, BossHitHeavy, MegaWarning, MegaImpact,
        HeroHurt, ShieldBlock, HeroDown, Revive, Heal, BossBreak, BossDeath,
        Win, Loss, UiClick, UiBack, ScreenOpen, Star,
        WallRise, WallCrack, WallShatter, WallBurst,   // the Rime Warden's ice wall
        SwarmFly, SwarmDrown,   // the Cinder Swarm over the board
        CurtainDrop, CurtainTear, HeroOut,   // the Veil Tyrant's dark curtains
        FathomBreak, FathomRise, FangBite,             // Halda: the floor slams into the deep, the deep comes up, her eel bites
        BloomBurst, BudOpen, PetalShield,              // Linnea: the knot of petals bursts on the boss, one flower opens, one stands as a shield
        IronClap, FuseTick, FuseBurn, PowderBlast,     // Tamsin: her bomb claps on, one more attack goes into it, a fuse runs down, the powder goes off
    }

    /// <summary>Music loops. None stops the music.</summary>
    public enum MusicId { None, Fight, Menu, Mega }

    /// <summary>Which volume slider of AudioTuning a sound sits under.</summary>
    public enum SoundGroup { Board, Match, Ability, Boss, Hero, Ui, Result }

    /// <summary>The plain numbers the bank renders from, copied out of AudioTuning on the main thread.</summary>
    public sealed class SoundParams
    {
        /// <summary>Pitch of chain step 0 of a match, Hz.</summary>
        public double matchBaseHz = 523.25;
        /// <summary>Semitones above the base for chain steps 0 to 7 (major pentatonic: C D E G A C D E).</summary>
        public int[] matchScale = { 0, 2, 4, 7, 9, 12, 14, 16 };
        /// <summary>Seconds of each music loop: fight, menu, mega.</summary>
        public double fightLoop = 32, menuLoop = 32, megaLoop = 16;
    }

    /// <summary>
    /// The sound set, rendered from <see cref="Synth"/>. Pure: same id and variant, same samples. No UnityEngine, so it can
    /// run on a worker thread and in a plain .NET check. HeroesAudio turns the arrays into AudioClips.
    /// </summary>
    public static class SoundBank
    {
        public static readonly SoundId[] All = (SoundId[])Enum.GetValues(typeof(SoundId));
        public const int MatchSteps = 8, MatchSizes = 3, TelegraphLevels = 4, StarCount = 3, Elements = 5, WallCracks = 3;

        /// <summary>How many clips an id has. Match: step x size (24). TelegraphTick: tension 0 to 3. Star: first to third.</summary>
        public static int Variants(SoundId id)
        {
            switch (id)
            {
                case SoundId.Match: return MatchSteps * MatchSizes;
                case SoundId.TelegraphTick: return TelegraphLevels;
                case SoundId.Star: return StarCount;
                case SoundId.WallCrack: return WallCracks;
                case SoundId.GemLand: case SoundId.OrbArrive: return 4;
                case SoundId.GemSwap: case SoundId.Blast: case SoundId.HeroHurt: return 3;
                case SoundId.SwapFail: case SoundId.SpecialBorn: case SoundId.Prism: case SoundId.ShieldBlock: case SoundId.Heal:
                case SoundId.UiClick: case SoundId.BossHitLight: case SoundId.BossHitNormal: return 2;
                default: return 1;
            }
        }

        /// <summary>True when variants are picked at random (timbre), false when the caller picks them (chain step, tension, star).</summary>
        public static bool RandomVariants(SoundId id) => id != SoundId.Match && id != SoundId.TelegraphTick && id != SoundId.Star && id != SoundId.WallCrack;

        public static int MatchVariant(int size, int step)
        {
            int si = size >= 5 ? 2 : size == 4 ? 1 : 0;
            step = Math.Max(0, Math.Min(MatchSteps - 1, step));
            return step * MatchSizes + si;
        }

        public static SoundGroup GroupOf(SoundId id)
        {
            switch (id)
            {
                case SoundId.Match: return SoundGroup.Match;
                case SoundId.GemSwap: case SoundId.SwapFail: case SoundId.GemLand: case SoundId.SpecialBorn: case SoundId.Blast:
                case SoundId.Prism: case SoundId.BoardClear: case SoundId.OrbArrive: return SoundGroup.Board;
                case SoundId.AbilityReady: case SoundId.CastEmber: case SoundId.CastTide: case SoundId.CastGrove: case SoundId.CastSun:
                case SoundId.CastDusk: case SoundId.FathomBreak: case SoundId.FathomRise: case SoundId.FangBite:
                case SoundId.BloomBurst: case SoundId.BudOpen: case SoundId.PetalShield:
                case SoundId.IronClap: case SoundId.FuseTick: case SoundId.FuseBurn: case SoundId.PowderBlast: return SoundGroup.Ability;
                case SoundId.TelegraphTick: case SoundId.BossHitLight: case SoundId.BossHitNormal: case SoundId.BossHitHeavy:
                case SoundId.MegaWarning: case SoundId.MegaImpact: case SoundId.BossBreak: case SoundId.BossDeath:
                case SoundId.WallRise: case SoundId.WallCrack: case SoundId.WallShatter: case SoundId.WallBurst: case SoundId.SwarmFly: case SoundId.SwarmDrown: return SoundGroup.Boss;
                case SoundId.CurtainDrop: case SoundId.CurtainTear: case SoundId.HeroOut: return SoundGroup.Boss;
                case SoundId.HeroHurt: case SoundId.ShieldBlock: case SoundId.HeroDown: case SoundId.Revive: case SoundId.Heal: return SoundGroup.Hero;
                case SoundId.UiClick: case SoundId.UiBack: case SoundId.ScreenOpen: return SoundGroup.Ui;
                default: return SoundGroup.Result;
            }
        }

        /// <summary>Renders one clip's samples (44.1 kHz mono, faded both ends, peak at most 0.9).</summary>
        public static float[] Render(SoundId id, int variant, SoundParams p = null)
        {
            p = p ?? new SoundParams();
            int v = Math.Max(0, Math.Min(Variants(id) - 1, variant));
            int seed = 1000 + (int)id * 37 + v * 7;
            switch (id)
            {
                case SoundId.GemSwap: return GemSwap(v, seed);
                case SoundId.SwapFail: return SwapFail(v);
                case SoundId.GemLand: return GemLand(v, seed);
                case SoundId.Match: return Match(v / MatchSizes, 3 + v % MatchSizes, p, seed);
                case SoundId.SpecialBorn: return SpecialBorn(v, seed);
                case SoundId.Blast: return Blast(v, seed);
                case SoundId.Prism: return Prism(v, seed);
                case SoundId.BoardClear: return BoardClear(seed);
                case SoundId.OrbArrive: return OrbArrive(v);
                case SoundId.AbilityReady: return AbilityReady();
                case SoundId.CastEmber: return CastEmber(seed);
                case SoundId.CastTide: return CastTide(seed);
                case SoundId.CastGrove: return CastGrove(seed);
                case SoundId.CastSun: return CastSun(seed);
                case SoundId.CastDusk: return CastDusk(seed);
                case SoundId.TelegraphTick: return Telegraph(v, seed);
                case SoundId.BossHitLight: return BossHit(0, v, seed);
                case SoundId.BossHitNormal: return BossHit(1, v, seed);
                case SoundId.BossHitHeavy: return BossHit(2, v, seed);
                case SoundId.MegaWarning: return MegaWarning(seed);
                case SoundId.MegaImpact: return MegaImpact(seed);
                case SoundId.HeroHurt: return HeroHurt(v, seed);
                case SoundId.ShieldBlock: return ShieldBlock(v, seed);
                case SoundId.HeroDown: return HeroDown(seed);
                case SoundId.Revive: return Revive(seed);
                case SoundId.Heal: return Heal(v, seed);
                case SoundId.BossBreak: return BossBreak(seed);
                case SoundId.BossDeath: return BossDeath(seed);
                case SoundId.Win: return Win();
                case SoundId.Loss: return Loss();
                case SoundId.UiClick: return UiClick(v, seed);
                case SoundId.UiBack: return UiBack(seed);
                case SoundId.ScreenOpen: return ScreenOpen(seed);
                case SoundId.Star: return Star(v, seed);
                case SoundId.SwarmFly: return SwarmFly(seed);
                case SoundId.SwarmDrown: return SwarmDrown(seed);
                case SoundId.WallRise: return WallRise(seed);
                case SoundId.WallCrack: return WallCrack(v, seed);
                case SoundId.WallShatter: return WallShatter(seed);
                case SoundId.WallBurst: return WallBurst(seed);
                case SoundId.CurtainDrop: return CurtainDrop(seed);
                case SoundId.CurtainTear: return CurtainTear(seed);
                case SoundId.HeroOut: return HeroOut(seed);
                case SoundId.FathomBreak: return FathomBreak(seed);
                case SoundId.FathomRise: return FathomRise(seed);
                case SoundId.FangBite: return FangBite(seed);
                case SoundId.BloomBurst: return BloomBurst(seed);
                case SoundId.BudOpen: return BudOpen(seed);
                case SoundId.PetalShield: return PetalShield(seed);
                case SoundId.IronClap: return IronClap(seed);
                case SoundId.FuseTick: return FuseTick(seed);
                case SoundId.FuseBurn: return FuseBurn(seed);
                case SoundId.PowderBlast: return PowderBlast(seed);
            }
            return S.Finish(S.Buffer(0.05), 0.1);
        }

        // Notes used below (Hz).
        const double C4 = 261.63, D4 = 293.66, E4 = 329.63, F4 = 349.23, G4 = 392.00, A4 = 440.00, B4 = 493.88,
            C5 = 523.25, E5 = 659.25, G5 = 783.99, A5 = 880.00, C6 = 1046.50, E6 = 1318.51, G6 = 1567.98;

        // ---------------- board ----------------

        static float[] GemSwap(int v, int seed)
        {
            var b = S.Buffer(0.16); double k = 1 + 0.06 * v;
            S.Noise(b, 0, 0.13, 0.5, S.Env.Swell(0.13), seed, 500 * k, 3200 * k, 300);
            S.Tri(b, 0.01, 0.08, 520 * k, 760 * k, 0.18, S.Env.Ad(0.006, 0.04));
            S.LowPass(b, 5000);
            return S.Finish(b, 0.42);
        }

        static float[] SwapFail(int v)
        {
            var b = S.Buffer(0.3); double k = v == 0 ? 1 : 0.94;
            S.Tri(b, 0, 0.11, 330 * k, 290 * k, 0.5, S.Env.Ad(0.005, 0.05));
            S.Tri(b, 0.11, 0.16, 280 * k, 225 * k, 0.5, S.Env.Ad(0.005, 0.06));
            S.LowPass(b, 2200); S.LowPass(b, 2200);
            return S.Finish(b, 0.4);
        }

        static float[] GemLand(int v, int seed)
        {
            var b = S.Buffer(0.1); double f = 190 + 22 * v;
            S.Sine(b, 0, 0.09, f * 1.6, f, 0.7, S.Env.Ad(0.002, 0.025));
            S.Noise(b, 0, 0.02, 0.25, S.Env.Ad(0.0005, 0.005), seed, 3000, 1500);
            return S.Finish(b, 0.3);
        }

        /// <summary>
        /// The heart of the game: a soft glassy chime on the chain's scale step. 3 gems: one note. 4: adds the fifth just
        /// after. 5: adds the octave as a quick sparkle and a warm low note. It plays on nearly every move and a cascade
        /// plays several, so every size stays under 0.25 s and well below the rare big sounds; size shows in the added
        /// notes, not in a longer ring.
        /// </summary>
        static float[] Match(int step, int size, SoundParams p, int seed)
        {
            int semis = p.matchScale != null && p.matchScale.Length > 0 ? p.matchScale[Math.Min(step, p.matchScale.Length - 1)] : step * 2;
            double f = S.Semi(p.matchBaseHz, semis);
            double len = size == 3 ? 0.16 : size == 4 ? 0.18 : 0.2, decay = size == 3 ? 0.045 : size == 4 ? 0.05 : 0.055;
            var b = S.Buffer(len);
            // gem pop: a short soft tick so it reads as something breaking, not only a note
            S.Noise(b, 0, 0.03, 0.16, S.Env.Ad(0.001, 0.008), seed, 4500, 2000, 400);
            Chime(b, 0, len, f, 0.55, decay);
            if (size >= 4) Chime(b, 0.03, len - 0.03, f * 1.5, 0.34, decay);
            if (size >= 5)
            {
                Chime(b, 0.055, len - 0.055, f * 2, 0.28, decay);
                S.Sine(b, 0, len, f * 0.5, f * 0.5, 0.18, S.Env.Ad(0.008, decay * 1.2));     // a warm floor under the big match
            }
            S.LowPass(b, 6000);
            var o = S.Echo(b, 0.07, 0.2, size >= 5 ? 0.16 : 0.1, 0.03);
            return S.Finish(o, size == 3 ? 0.31 : size == 4 ? 0.34 : 0.37, 0.002, 0.04);
        }

        /// <summary>Glass chime: sine with a soft octave and a gentle FM edge that fades fast. decay: seconds to about 37%.</summary>
        static void Chime(float[] b, double at, double dur, double f, double amp, double decay)
        {
            S.Sine(b, at, dur, f, f, amp, S.Env.Ad(0.004, decay));
            S.Sine(b, at, dur, f * 2, f * 2, amp * 0.22, S.Env.Ad(0.003, decay * 0.45));
            S.Fm(b, at, Math.Min(dur, 0.25), f, 3.0, 1.2, 0.04, amp * 0.25, S.Env.Ad(0.002, decay * 0.3));
        }

        static float[] SpecialBorn(int v, int seed)
        {
            var b = S.Buffer(0.6); double k = v == 0 ? 1 : 1.122;
            double[] notes = { G5, C6, E6 };
            for (int i = 0; i < 3; i++) S.Bell(b, i * 0.05, 0.5 - i * 0.05, notes[i] * k, 0.4, 0.18);
            S.Noise(b, 0, 0.45, 0.08, S.Env.Swell(0.45), seed, 7000, 11000, 3000);
            var o = S.Reverb(b, 0.5, 0.25);
            return S.Finish(o, 0.55, 0.002, 0.1);
        }

        static float[] Blast(int v, int seed)
        {
            var b = S.Buffer(0.6); double k = 1 - 0.07 * v;
            S.Sine(b, 0, 0.5, 130 * k, 45 * k, 0.55, S.Env.Ad(0.004, 0.14));
            S.Noise(b, 0, 0.45, 0.55, S.Env.Ad(0.003, 0.09), seed, 1800, 300);
            S.Noise(b, 0, 0.02, 0.3, S.Env.Ad(0.0005, 0.006), seed + 1, 4000, 3000);
            Body(b, 0.45, 200 * k, 0.55, seed + 2);
            S.Drive(b, 2.5);   // harmonics so the low boom reads on small speakers
            S.LowPass(b, 3500);
            return S.Finish(b, 0.68, 0.002, 0.08);
        }

        static float[] Prism(int v, int seed)
        {
            var b = S.Buffer(0.9); double k = v == 0 ? 1 : 1.06;
            double[] parts = { 600, 900, 1200, 1500 };
            for (int i = 0; i < parts.Length; i++)
                S.SineVib(b, i * 0.03, 0.75, parts[i] * k, 0.22, S.Env.Swell(0.75), 0.3, 7 + i);
            for (int i = 0; i < parts.Length; i++)
                S.Sine(b, 0.05 + i * 0.03, 0.6, parts[i] * k, parts[i] * k * 2.2, 0.12, S.Env.Ad(0.05, 0.2));
            S.Noise(b, 0, 0.7, 0.07, S.Env.Swell(0.7), seed, 6000, 12000, 2500);
            var o = S.Reverb(b, 0.6, 0.3);
            return S.Finish(o, 0.58, 0.004, 0.12);
        }

        static float[] BoardClear(int seed)
        {
            var b = S.Buffer(1.4);
            S.Noise(b, 0, 0.9, 0.5, S.Env.Swell(0.9), seed, 300, 5000, 150);
            double[] arp = { C5, E5, G5, C6, E6, G6 };
            for (int i = 0; i < arp.Length; i++) S.Bell(b, 0.18 + i * 0.07, 1.1 - i * 0.07, arp[i], 0.28, 0.35);
            S.Sine(b, 0, 1.2, 130.8, 130.8, 0.3, S.Env.Ad(0.02, 0.4));
            var o = S.Reverb(b, 1.0, 0.35);
            return S.Finish(o, 0.72, 0.004, 0.2);
        }

        static float[] OrbArrive(int v)
        {
            var b = S.Buffer(0.25); double f = 1400 + 130 * v;
            S.Sine(b, 0, 0.22, f, f, 0.5, S.Env.Ad(0.003, 0.06));
            S.Fm(b, 0, 0.12, f, 2.0, 0.8, 0.02, 0.2, S.Env.Ad(0.002, 0.03));
            return S.Finish(b, 0.26, 0.002, 0.04);
        }

        // ---------------- abilities ----------------

        static float[] AbilityReady()
        {
            var b = S.Buffer(0.7);
            S.Bell(b, 0, 0.6, E5, 0.45, 0.2);
            S.Bell(b, 0.09, 0.6, E5 * 1.5, 0.45, 0.25);
            var o = S.Echo(b, 0.14, 0.3, 0.25, 0.4);
            return S.Finish(o, 0.5, 0.002, 0.12);
        }

        /// <summary>Ember: fire crackle over a rising and falling whoosh, with a low warm rumble.</summary>
        static float[] CastEmber(int seed)
        {
            var b = S.Buffer(1.2);
            S.Noise(b, 0, 1.0, 0.6, S.Env.Ahd(0.25, 0.15, 0.25), seed, 300, 2600, 120);
            S.Crackle(b, 0.05, 1.0, 0.5, 55, seed + 3, 3500);
            S.Sine(b, 0, 1.0, 70, 95, 0.35, S.Env.Swell(1.0));
            S.LowPass(b, 6000);
            return S.Finish(b, 0.66, 0.01, 0.15);
        }

        /// <summary>Tide: a slow water swell (low-pass opening and closing) with a gliding tone and a few bubbles.</summary>
        static float[] CastTide(int seed)
        {
            var b = S.Buffer(1.3);
            S.Noise(b, 0, 0.6, 0.5, S.Env.Swell(0.6), seed, 250, 1800, 80);
            S.Noise(b, 0.5, 0.75, 0.45, S.Env.Swell(0.75), seed + 1, 1800, 300, 80);
            S.SineVib(b, 0.05, 1.1, 220, 0.25, S.Env.Swell(1.1), 0.6, 3);
            var r = new Random(seed);
            for (int i = 0; i < 6; i++)
            {
                double f = 500 + r.NextDouble() * 500;
                S.Sine(b, 0.3 + i * 0.1 + r.NextDouble() * 0.04, 0.06, f, f * 1.8, 0.18, S.Env.Ad(0.003, 0.02));
            }
            var o = S.Reverb(b, 0.5, 0.25, 2500);
            return S.Finish(o, 0.64, 0.01, 0.15);
        }

        /// <summary>Grove: three hollow wooden knocks and a leaf rustle under them.</summary>
        static float[] CastGrove(int seed)
        {
            var b = S.Buffer(1.0);
            double[] knocks = { 0, 0.11, 0.24 }; double[] pitch = { 520, 620, 780 };
            for (int i = 0; i < 3; i++)
            {
                S.Sine(b, knocks[i], 0.12, pitch[i] * 1.15, pitch[i], 0.55, S.Env.Ad(0.001, 0.035));
                S.Sine(b, knocks[i], 0.06, pitch[i] * 2.4, pitch[i] * 2.3, 0.15, S.Env.Ad(0.001, 0.012));
                S.Noise(b, knocks[i], 0.015, 0.2, S.Env.Ad(0.0005, 0.004), seed + i, 3000, 2000);
            }
            var r = new Random(seed + 9);
            for (int i = 0; i < 14; i++)
                S.Noise(b, 0.15 + r.NextDouble() * 0.65, 0.05 + r.NextDouble() * 0.05, 0.14, S.Env.Swell(0.08), seed + 20 + i, 5000, 7000, 2500);
            var o = S.Reverb(b, 0.35, 0.15);
            return S.Finish(o, 0.6, 0.002, 0.12);
        }

        /// <summary>Sun: a bright bell triad with a long shimmer.</summary>
        static float[] CastSun(int seed)
        {
            var b = S.Buffer(1.4);
            double[] notes = { C6, E6, G6 };
            for (int i = 0; i < 3; i++) S.Fm(b, i * 0.06, 1.2 - i * 0.06, notes[i], 1.4, 2.5, 0.15, 0.32, S.Env.Ad(0.002, 0.35));
            S.Bell(b, 0, 1.3, C5, 0.35, 0.45);
            S.Noise(b, 0.05, 1.0, 0.06, S.Env.Swell(1.0), seed, 8000, 12000, 5000);
            var o = S.Reverb(b, 1.0, 0.35, 6000);
            return S.Finish(o, 0.62, 0.002, 0.2);
        }

        /// <summary>Dusk: a low hollow tone (filtered triangle with slow vibrato) and a breath of air, sinking a little.</summary>
        static float[] CastDusk(int seed)
        {
            var b = S.Buffer(1.4);
            S.Tri(b, 0, 1.25, 116, 104, 0.6, S.Env.Swell(1.25));
            S.SineVib(b, 0, 1.25, 174, 0.25, S.Env.Swell(1.25), 0.25, 4);
            S.Noise(b, 0, 1.1, 0.25, S.Env.Swell(1.1), seed, 900, 400, 100);
            S.LowPass(b, 1200); S.LowPass(b, 1600);
            var o = S.Reverb(b, 0.9, 0.35, 1800);
            return S.Finish(o, 0.64, 0.02, 0.2);
        }

        // ---------------- boss ----------------

        /// <summary>Telegraph lock tick. Tension 0 is a calm woodblock; each level is higher, adds a second tick and a low pulse.</summary>
        static float[] Telegraph(int tension, int seed)
        {
            var b = S.Buffer(0.3);
            double f = 900 * Math.Pow(2, tension * 2.0 / 12);
            S.Sine(b, 0, 0.07, f * 1.05, f, 0.5, S.Env.Ad(0.001, 0.018));
            S.Tri(b, 0, 0.05, f * 2, f * 2, 0.08, S.Env.Ad(0.001, 0.01));
            if (tension >= 1) S.Sine(b, 0.09, 0.07, f * 1.12, f * 1.06, 0.45, S.Env.Ad(0.001, 0.018));
            if (tension >= 2) S.Sine(b, 0, 0.22, 110, 95, 0.35 + 0.1 * (tension - 2), S.Env.Ad(0.004, 0.07));
            if (tension >= 3) S.Noise(b, 0, 0.18, 0.08, S.Env.Swell(0.18), seed, 2500, 4000, 1000);
            return S.Finish(b, 0.36 + 0.05 * tension, 0.001, 0.03);
        }

        /// <summary>A boss strike landing: low thump and a crunch, deeper and longer with weight.</summary>
        static float[] BossHit(int weight, int v, int seed)
        {
            double len = 0.35 + 0.25 * weight, k = 1 - 0.05 * v;
            var b = S.Buffer(len);
            double f0 = (150 - 30 * weight) * k, f1 = (60 - 12 * weight) * k;
            S.Sine(b, 0, len, f0, f1, 0.55, S.Env.Ad(0.003, 0.08 + 0.06 * weight));
            S.Noise(b, 0, len * 0.7, 0.4 + 0.1 * weight, S.Env.Ad(0.002, 0.05 + 0.03 * weight), seed, 2200 - 300 * weight, 250);
            S.Noise(b, 0, 0.015, 0.25, S.Env.Ad(0.0005, 0.004), seed + 5, 5000, 3000);
            Body(b, len * 0.8, (240 - 30 * weight) * k, 0.45 + 0.1 * weight, seed + 6);
            S.Drive(b, 2.5 + 0.5 * weight);
            S.LowPass(b, 4000);
            var o = weight == 2 ? S.Reverb(b, 0.6, 0.25, 1500) : b;
            return S.Finish(o, 0.52 + 0.14 * weight, 0.001, 0.06);
        }

        /// <summary>
        /// The mid-range body of a hit: a falling triangle and a crunch of noise between about 250 and 1500 Hz. The sub thump
        /// under it is felt on headphones; this part is what a laptop or phone speaker actually plays.
        /// </summary>
        static void Body(float[] b, double dur, double f, double amp, int seed)
        {
            S.Tri(b, 0, dur, f, f * 0.55, amp, S.Env.Ad(0.003, dur * 0.25));
            S.Noise(b, 0, dur, amp * 0.9, S.Env.Ad(0.002, dur * 0.2), seed, 1600, 450, 250);
        }

        static float[] MegaWarning(int seed)
        {
            var b = S.Buffer(1.3);
            S.Tri(b, 0, 1.2, 300, 600, 0.35, S.Env.Swell(1.2));
            S.Tri(b, 0, 1.2, 303, 606, 0.35, S.Env.Swell(1.2));
            S.Sine(b, 0, 1.2, 73.4, 73.4, 0.45, S.Env.Swell(1.2));
            // 8 Hz tremolo, the pulse of a warning
            for (int i = 0; i < b.Length; i++) b[i] *= (float)(0.65 + 0.35 * Math.Sin(2 * Math.PI * 8 * i / S.Rate));
            S.Noise(b, 0.2, 1.0, 0.07, S.Env.Swell(1.0), seed, 2000, 6000, 800);
            S.LowPass(b, 3000);
            return S.Finish(b, 0.6, 0.02, 0.1);
        }

        static float[] MegaImpact(int seed)
        {
            var b = S.Buffer(2.0);
            S.Sine(b, 0, 1.8, 85, 30, 0.6, S.Env.Ad(0.004, 0.35));
            S.Noise(b, 0, 1.6, 0.7, S.Env.Ad(0.003, 0.25), seed, 3000, 150);
            S.Noise(b, 0, 0.02, 0.4, S.Env.Ad(0.0005, 0.006), seed + 1, 6000, 3000);
            S.Sine(b, 0, 0.4, 220, 110, 0.25, S.Env.Ad(0.003, 0.1));
            Body(b, 1.2, 200, 0.8, seed + 2);
            S.Drive(b, 3);
            S.LowPass(b, 3500);
            var o = S.Reverb(b, 1.2, 0.3, 1200);
            return S.Finish(o, 0.86, 0.001, 0.3);
        }

        static float[] BossBreak(int seed)
        {
            var b = S.Buffer(1.2);
            S.Noise(b, 0, 0.25, 0.6, S.Env.Ad(0.001, 0.05), seed, 6000, 1200, 400);
            S.Sine(b, 0, 0.6, 110, 50, 0.7, S.Env.Ad(0.003, 0.15));
            var r = new Random(seed);
            for (int i = 0; i < 9; i++)
            {
                double f = 1800 + r.NextDouble() * 2400;
                S.Fm(b, 0.03 + r.NextDouble() * 0.35, 0.3, f, 1.41, 1.5, 0.05, 0.12, S.Env.Ad(0.001, 0.07));
            }
            var o = S.Reverb(b, 0.8, 0.3, 4000);
            return S.Finish(o, 0.78, 0.001, 0.2);
        }

        static float[] BossDeath(int seed)
        {
            var b = S.Buffer(2.6);
            S.Sine(b, 0, 2.4, 90, 28, 0.55, S.Env.Ad(0.01, 0.7));
            S.Noise(b, 0, 2.2, 0.6, S.Env.Ahd(0.02, 0.2, 0.5), seed, 2000, 120);
            S.Tri(b, 0.1, 1.8, 220, 110, 0.2, S.Env.Ad(0.05, 0.6));
            Body(b, 1.8, 180, 0.9, seed + 2);
            S.Drive(b, 3);
            S.LowPass(b, 2500);
            var o = S.Reverb(b, 1.5, 0.35, 1200);
            return S.Finish(o, 0.86, 0.002, 0.4);
        }

        // ---------------- the swarm over the board ----------------

        /// <summary>The swarm flies a square: many dry wings, a rush of air that passes, and a little fire catching behind it.</summary>
        static float[] SwarmFly(int seed)
        {
            var b = S.Buffer(0.6); var r = new Random(seed);
            S.Noise(b, 0, 0.42, 0.4, S.Env.Swell(0.42), seed, 700, 2600, 200);
            for (int i = 0; i < 26; i++) { double t = i * 0.016 + r.NextDouble() * 0.01; S.Noise(b, t, 0.014, 0.5 * Math.Sin(Math.PI * Math.Min(1, t / 0.44)), S.Env.Ad(0.001, 0.005), seed + i, 3800, 1800, 600); }
            S.Crackle(b, 0.2, 0.35, 0.35, 50, seed + 40, 4500);
            S.LowPass(b, 6500); return S.Finish(b, 0.42, 0.004, 0.1);
        }

        /// <summary>The swarm goes under: a heavy splash, a long hiss as the fires go out, and bubbles.</summary>
        static float[] SwarmDrown(int seed)
        {
            var b = S.Buffer(1.5); var r = new Random(seed);
            S.Noise(b, 0, 0.5, 0.7, S.Env.Ad(0.002, 0.12), seed, 3200, 500, 120); S.Sine(b, 0, 0.5, 130, 45, 0.6, S.Env.Ad(0.003, 0.14));
            S.Noise(b, 0.12, 1.1, 0.34, S.Env.Ad(0.06, 0.32), seed + 1, 8500, 3500, 2200);
            for (int i = 0; i < 9; i++) { double f = 320 + r.NextDouble() * 500; S.Sine(b, 0.35 + i * 0.09 + r.NextDouble() * 0.05, 0.07, f, f * 1.9, 0.2, S.Env.Ad(0.003, 0.025)); }
            Body(b, 0.5, 150, 0.45, seed + 2); var o = S.Reverb(b, 0.7, 0.25, 4000); return S.Finish(o, 0.72, 0.001, 0.25);
        }

        // ---------------- the ice wall ----------------

        /// <summary>Ice pushing up: a low groan that climbs, with creaks and a rush of crystals, and a small knock as it stands.</summary>
        /// <summary>Heavy cloth drops: a rush of air, then the hem thumps down.</summary>
        static float[] CurtainDrop(int seed)
        {
            var b = S.Buffer(0.8);
            S.Noise(b, 0, 0.36, 0.5, S.Env.Swell(0.36), seed, 500, 1900, 140);
            S.Sine(b, 0.30, 0.3, 105, 52, 0.7, S.Env.Ad(0.004, 0.08)); S.Noise(b, 0.30, 0.2, 0.3, S.Env.Ad(0.003, 0.05), seed + 1, 1100, 300, 90);
            var o = S.Reverb(b, 0.6, 0.22, 2600); return S.Finish(o, 0.5, 0.01, 0.15);
        }

        /// <summary>The curtains tear: two long rips, one after the other, and the cloth falling.</summary>
        static float[] CurtainTear(int seed)
        {
            var b = S.Buffer(1.2);
            for (int i = 0; i < 2; i++) { S.Noise(b, 0.12 * i, 0.38, 0.5, S.Env.Swell(0.38), seed + i, 1400, 6800, 900); S.Crackle(b, 0.12 * i, 0.4, 0.6, 130, seed + 5 + i, 5200); }
            S.Sine(b, 0.42, 0.4, 130, 46, 0.6, S.Env.Ad(0.003, 0.1)); S.Noise(b, 0.42, 0.4, 0.3, S.Env.Ad(0.004, 0.1), seed + 9, 1500, 300, 90);
            var o = S.Reverb(b, 0.7, 0.24, 5000); return S.Finish(o, 0.65, 0.002, 0.2);
        }

        /// <summary>A hero comes out into the light: a flick of cloth and two rising notes.</summary>
        static float[] HeroOut(int seed)
        {
            var b = S.Buffer(0.7); S.Noise(b, 0, 0.14, 0.35, S.Env.Swell(0.14), seed, 900, 4200, 300);
            S.Tri(b, 0.05, 0.25, G5, G5, 0.35, S.Env.Ad(0.004, 0.10)); S.Tri(b, 0.13, 0.4, C6, C6, 0.4, S.Env.Ad(0.004, 0.16)); S.Sine(b, 0.13, 0.4, E6, E6, 0.14, S.Env.Ad(0.004, 0.18));
            var o = S.Reverb(b, 0.6, 0.2, 6500); return S.Finish(o, 0.5, 0.002, 0.15);
        }

        static float[] WallRise(int seed)
        {
            var b = S.Buffer(0.9);
            S.Tri(b, 0, 0.6, 90, 210, 0.4, S.Env.Swell(0.6));
            S.Noise(b, 0, 0.55, 0.35, S.Env.Swell(0.55), seed, 900, 5200, 300);
            S.Crackle(b, 0.05, 0.5, 0.7, 45, seed + 2, 6500);
            for (int i = 0; i < 5; i++) Splinter(b, 0.1 + i * 0.09, 1500 + 330 * i, 0.14, 0.05);
            S.Sine(b, 0.52, 0.2, 150, 90, 0.5, S.Env.Ad(0.002, 0.05));
            var o = S.Reverb(b, 0.5, 0.2, 5000);
            return S.Finish(o, 0.5, 0.01, 0.12);
        }

        /// <summary>A layer goes: a snap, a crunch and splinters. Each one is deeper, longer and louder than the one before.</summary>
        static float[] WallCrack(int layer, int seed)
        {
            var b = S.Buffer(0.4 + 0.12 * layer); double deep = 1 - 0.16 * layer; var r = new Random(seed);
            S.Noise(b, 0, 0.03, 0.6, S.Env.Ad(0.0004, 0.006), seed, 9000, 5000, 900);
            S.Noise(b, 0.004, 0.22 + 0.08 * layer, 0.45, S.Env.Ad(0.001, 0.035 + 0.02 * layer), seed + 1, 5200 * deep, 900, 350);
            S.Sine(b, 0, 0.25 + 0.08 * layer, 210 * deep, 90 * deep, 0.35 + 0.15 * layer, S.Env.Ad(0.002, 0.05 + 0.02 * layer));
            S.Crackle(b, 0.02, 0.25 + 0.1 * layer, 0.5, 60 + 25 * layer, seed + 3, 8000);
            for (int i = 0; i < 4 + 3 * layer; i++) Splinter(b, 0.01 + r.NextDouble() * (0.14 + 0.06 * layer), 2200 + r.NextDouble() * 2600, 0.16, 0.035 + 0.01 * layer);
            S.Drive(b, 1.4 + 0.3 * layer);
            return S.Finish(b, 0.42 + 0.1 * layer, 0.0005, 0.06);
        }

        /// <summary>The whole wall comes down: glass falling along its length over a low boom.</summary>
        static float[] WallShatter(int seed)
        {
            var b = S.Buffer(1.3); var r = new Random(seed);
            S.Noise(b, 0, 0.5, 0.55, S.Env.Ad(0.001, 0.09), seed, 7000, 1200, 500);
            S.Sine(b, 0, 0.5, 120, 48, 0.6, S.Env.Ad(0.003, 0.13));
            for (int i = 0; i < 26; i++) { double t = r.NextDouble(); Splinter(b, 0.02 + t * t * 0.75, 1900 + r.NextDouble() * 3600, 0.2 * (1 - 0.6 * t), 0.06); }
            S.Crackle(b, 0.05, 0.8, 0.45, 70, seed + 4, 8000);
            Body(b, 0.4, 190, 0.35, seed + 5);
            var o = S.Reverb(b, 0.8, 0.28, 6000);
            return S.Finish(o, 0.7, 0.0005, 0.2);
        }

        /// <summary>The ice that still stood lands on a hero: a duller, heavier crash with no ring to it, so it never sounds like a win.</summary>
        static float[] WallBurst(int seed)
        {
            var b = S.Buffer(0.8);
            S.Noise(b, 0, 0.45, 0.6, S.Env.Ad(0.001, 0.08), seed, 3600, 400, 200);
            S.Sine(b, 0, 0.5, 105, 42, 0.6, S.Env.Ad(0.003, 0.14));
            S.Crackle(b, 0.02, 0.5, 0.6, 50, seed + 1, 4500);
            Body(b, 0.5, 170, 0.5, seed + 2); S.Drive(b, 2); S.LowPass(b, 4500);
            return S.Finish(b, 0.66, 0.0008, 0.12);
        }

        // One splinter of ice: a short glassy ping.
        // ---------------- single heroes: a step under BossBreak and MegaImpact ----------------

        /// <summary>Halda: stone cracks, a held breath, then the floor drops into deep water, with a gurgle as it goes under.</summary>
        static float[] FathomBreak(int seed)
        {
            var b = S.Buffer(1.1); var r = new Random(seed);
            for (int i = 0; i < 3; i++) S.Noise(b, i * 0.018, 0.05, 0.4, S.Env.Ad(0.0008, 0.012), seed + i, 3600 - 700 * i, 900, 300);
            S.Sine(b, 0.08, 0.7, 115, 38, 0.8, S.Env.Ad(0.004, 0.17));
            S.Noise(b, 0.08, 0.6, 0.6, S.Env.Ad(0.004, 0.12), seed + 5, 2600, 260);
            Body(b, 0.5, 170, 0.3, seed + 6);
            for (int i = 0; i < 8; i++) { double f = 170 + r.NextDouble() * 210; S.Sine(b, 0.26 + i * 0.075 + r.NextDouble() * 0.03, 0.09, f, f * 1.7, 0.2 * (1 - i * 0.09), S.Env.Ad(0.006, 0.03)); }
            S.Drive(b, 2); S.LowPass(b, 3800);
            var o = S.Reverb(b, 0.7, 0.25, 1400);
            return S.Finish(o, 0.66, 0.001, 0.2);
        }

        /// <summary>Halda: a heavy body of water hits the boss from below and rains back down.</summary>
        static float[] FathomRise(int seed)
        {
            var b = S.Buffer(1.4);
            S.Sine(b, 0, 0.8, 130, 42, 0.75, S.Env.Ad(0.004, 0.2));
            S.Noise(b, 0, 0.5, 0.7, S.Env.Ad(0.003, 0.1), seed, 4200, 500, 120);
            S.Noise(b, 0.1, 1.1, 0.34, S.Env.Ahd(0.12, 0.1, 0.28), seed + 1, 3200, 900, 300);
            S.Crackle(b, 0.3, 0.9, 0.2, 60, seed + 2, 3000);
            S.Tri(b, 0, 0.7, 196, 98, 0.16, S.Env.Ad(0.01, 0.2));
            S.Drive(b, 2.2); S.LowPass(b, 4500);
            var o = S.Reverb(b, 0.9, 0.3, 1800);
            return S.Finish(o, 0.74, 0.001, 0.25);
        }

        /// <summary>Halda's eel: two rows of teeth shut, wet. Short and low on the ladder, since her piece goes off often.</summary>
        static float[] FangBite(int seed)
        {
            var b = S.Buffer(0.32);
            S.Noise(b, 0, 0.03, 0.5, S.Env.Ad(0.0008, 0.008), seed, 5200, 2400, 600);
            S.Noise(b, 0.022, 0.03, 0.4, S.Env.Ad(0.0008, 0.007), seed + 1, 4200, 1900, 500);
            S.Sine(b, 0.01, 0.22, 210, 80, 0.55, S.Env.Ad(0.003, 0.05));
            S.Noise(b, 0.04, 0.24, 0.22, S.Env.Ad(0.01, 0.06), seed + 2, 1800, 500, 150);
            S.LowPass(b, 5000);
            return S.Finish(b, 0.5, 0.001, 0.05);
        }

        /// <summary>Linnea: a soft heavy push of air, a warm chord opening over it, and petals raining down.</summary>
        static float[] BloomBurst(int seed)
        {
            var b = S.Buffer(1.3); var r = new Random(seed);
            S.Sine(b, 0, 0.5, 140, 58, 0.7, S.Env.Ad(0.004, 0.14));
            S.Noise(b, 0, 0.5, 0.5, S.Env.Ad(0.006, 0.11), seed, 3000, 700, 200);
            double[] chord = { G4, B4, 587.33, G5 };
            for (int i = 0; i < chord.Length; i++) { S.Tri(b, 0.01 + i * 0.03, 0.9, chord[i], chord[i], 0.16, S.Env.Ad(0.012, 0.26)); S.Bell(b, 0.01 + i * 0.03, 0.9, chord[i] * 2, 0.09, 0.25); }
            for (int i = 0; i < 22; i++) S.Noise(b, 0.12 + r.NextDouble() * 0.9, 0.05 + r.NextDouble() * 0.05, 0.09, S.Env.Swell(0.07), seed + 20 + i, 4500, 7000, 2200);
            S.LowPass(b, 6000);
            var o = S.Reverb(b, 0.9, 0.3, 4000);
            return S.Finish(o, 0.72, 0.002, 0.25);
        }

        /// <summary>One flower opens: a small wooden pop and two soft notes going up.</summary>
        static float[] BudOpen(int seed)
        {
            var b = S.Buffer(0.45);
            S.Sine(b, 0, 0.06, 420, 760, 0.35, S.Env.Ad(0.002, 0.02));
            S.Tri(b, 0.02, 0.35, B4, B4, 0.3, S.Env.Ad(0.006, 0.08)); S.Bell(b, 0.07, 0.36, G5, 0.3, 0.12);
            S.Noise(b, 0.02, 0.2, 0.1, S.Env.Swell(0.2), seed, 5000, 7000, 2000);
            S.LowPass(b, 5500);
            return S.Finish(b, 0.42, 0.002, 0.08);
        }

        /// <summary>A flower stands in front of a hero: petals close with a soft thump and a low, safe fifth.</summary>
        static float[] PetalShield(int seed)
        {
            var b = S.Buffer(0.7);
            S.Sine(b, 0, 0.3, 190, 110, 0.55, S.Env.Ad(0.004, 0.07));
            S.Tri(b, 0.01, 0.6, G4, G4, 0.26, S.Env.Ad(0.01, 0.17)); S.Tri(b, 0.04, 0.6, 587.33, 587.33, 0.2, S.Env.Ad(0.01, 0.17));
            S.Noise(b, 0, 0.35, 0.22, S.Env.Swell(0.35), seed, 3500, 5500, 1200);
            var o = S.Reverb(b, 0.5, 0.22, 3500);
            return S.Finish(o, 0.52, 0.002, 0.12);
        }

        /// <summary>Tamsin: a heavy iron ball claps onto something solid and rings, dull.</summary>
        static float[] IronClap(int seed)
        {
            var b = S.Buffer(0.6);
            S.Sine(b, 0, 0.25, 170, 75, 0.7, S.Env.Ad(0.002, 0.06));
            S.Fm(b, 0, 0.5, 310, 1.47, 2.2, 0.05, 0.3, S.Env.Ad(0.001, 0.1)); S.Fm(b, 0.004, 0.4, 735, 2.09, 1.4, 0.04, 0.14, S.Env.Ad(0.001, 0.07));
            S.Noise(b, 0, 0.04, 0.4, S.Env.Ad(0.0006, 0.01), seed, 4500, 1800, 300);
            S.LowPass(b, 5000);
            var o = S.Reverb(b, 0.35, 0.15, 2500);
            return S.Finish(o, 0.6, 0.001, 0.1);
        }

        /// <summary>One more attack is counted into the bomb: a small clockwork click.</summary>
        static float[] FuseTick(int seed)
        {
            var b = S.Buffer(0.09);
            S.Sine(b, 0, 0.07, 1050, 900, 0.5, S.Env.Ad(0.001, 0.014)); S.Noise(b, 0, 0.012, 0.3, S.Env.Ad(0.0005, 0.003), seed, 5000, 3000, 800);
            return S.Finish(b, 0.3, 0.001, 0.02);
        }

        /// <summary>The cord burns down in a blink: a hiss that climbs and spits.</summary>
        static float[] FuseBurn(int seed)
        {
            var b = S.Buffer(0.36);
            S.Noise(b, 0, 0.34, 0.5, S.Env.Ahd(0.03, 0.2, 0.03), seed, 3500, 9000, 1500); S.Crackle(b, 0, 0.33, 0.45, 90, seed + 1, 6000);
            return S.Finish(b, 0.4, 0.004, 0.03);
        }

        /// <summary>Black powder goes off: one hard crack, a thick low body, and dirt coming down. Under BossBreak on the ladder.</summary>
        static float[] PowderBlast(int seed)
        {
            var b = S.Buffer(1.4);
            S.Noise(b, 0, 0.05, 0.7, S.Env.Ad(0.0005, 0.012), seed, 7000, 2500, 200);
            S.Sine(b, 0, 0.9, 125, 34, 0.8, S.Env.Ad(0.003, 0.2)); S.Noise(b, 0, 0.8, 0.7, S.Env.Ad(0.003, 0.15), seed + 1, 2400, 220);
            Body(b, 0.7, 180, 0.6, seed + 2); S.Crackle(b, 0.25, 0.9, 0.25, 40, seed + 3, 2600);
            S.Drive(b, 3); S.LowPass(b, 3800);
            var o = S.Reverb(b, 0.9, 0.28, 1400);
            return S.Finish(o, 0.76, 0.001, 0.25);
        }

        static void Splinter(float[] b, double at, double f, double amp, double decay) { S.Fm(b, at, decay * 5, f, 2.76, 1.6, decay * 0.5, amp, S.Env.Ad(0.0008, decay)); }

        // ---------------- heroes ----------------

        static float[] HeroHurt(int v, int seed)
        {
            var b = S.Buffer(0.32); double k = 1 - 0.06 * v;
            S.Sine(b, 0, 0.2, 160 * k, 80 * k, 0.6, S.Env.Ad(0.002, 0.05));
            S.Tri(b, 0.01, 0.25, 420 * k, 250 * k, 0.3, S.Env.Ad(0.006, 0.08));
            S.Noise(b, 0, 0.08, 0.25, S.Env.Ad(0.001, 0.02), seed, 2500, 800);
            S.Drive(b, 2);
            S.LowPass(b, 3000);
            return S.Finish(b, 0.5, 0.001, 0.05);
        }

        static float[] ShieldBlock(int v, int seed)
        {
            var b = S.Buffer(0.6); double f = v == 0 ? 620 : 700;
            S.Bell(b, 0, 0.55, f, 0.5, 0.16);
            S.Noise(b, 0, 0.02, 0.3, S.Env.Ad(0.0005, 0.005), seed, 5000, 3000);
            S.Sine(b, 0, 0.12, 180, 120, 0.3, S.Env.Ad(0.002, 0.03));
            return S.Finish(b, 0.5, 0.001, 0.08);
        }

        static float[] HeroDown(int seed)
        {
            var b = S.Buffer(1.1);
            double[] notes = { G4, E4, C4 };
            for (int i = 0; i < 3; i++) S.Tri(b, i * 0.16, 0.4, notes[i], notes[i] * 0.98, 0.35, S.Env.Ad(0.01, 0.15));
            S.Sine(b, 0.32, 0.5, 110, 60, 0.6, S.Env.Ad(0.003, 0.12));
            S.Noise(b, 0.32, 0.2, 0.2, S.Env.Ad(0.002, 0.05), seed, 1500, 400);
            S.LowPass(b, 2500);
            var o = S.Reverb(b, 0.7, 0.3, 2000);
            return S.Finish(o, 0.6, 0.004, 0.2);
        }

        static float[] Revive(int seed)
        {
            var b = S.Buffer(1.2);
            double[] notes = { C5, E5, G5, C6 };
            for (int i = 0; i < 4; i++) S.Bell(b, i * 0.08, 1.0 - i * 0.08, notes[i], 0.32, 0.3);
            S.Noise(b, 0, 0.9, 0.08, S.Env.Swell(0.9), seed, 4000, 10000, 2000);
            S.Sine(b, 0, 1.0, 261.6, 523.2, 0.15, S.Env.Swell(1.0));
            var o = S.Reverb(b, 0.9, 0.3, 5000);
            return S.Finish(o, 0.62, 0.003, 0.2);
        }

        static float[] Heal(int v, int seed)
        {
            var b = S.Buffer(0.6); double k = v == 0 ? 1 : 1.122;
            S.Sine(b, 0, 0.5, G5 * k, C6 * k, 0.4, S.Env.Swell(0.5));
            S.Sine(b, 0.08, 0.42, C6 * k, E6 * k, 0.25, S.Env.Swell(0.42));
            S.Noise(b, 0, 0.5, 0.05, S.Env.Swell(0.5), seed, 7000, 11000, 4000);
            var o = S.Reverb(b, 0.4, 0.2, 6000);
            return S.Finish(o, 0.42, 0.01, 0.1);
        }

        // ---------------- results and UI ----------------

        /// <summary>Win: a rising major arpeggio in soft brass-like tones, landing on a held chord.</summary>
        static float[] Win()
        {
            var b = S.Buffer(2.2);
            double[] arp = { C5, E5, G5 };
            for (int i = 0; i < 3; i++) Brass(b, i * 0.13, 0.3, arp[i], 0.35);
            foreach (var f in new[] { C5, E5, G5, C6 }) Brass(b, 0.42, 1.5, f, 0.22);
            S.Sine(b, 0.42, 1.5, 130.8, 130.8, 0.3, S.Env.Ahd(0.02, 0.6, 0.5));
            S.Bell(b, 0.42, 1.4, C6 * 2, 0.15, 0.4);
            var o = S.Reverb(b, 1.0, 0.3, 5000);
            return S.Finish(o, 0.78, 0.002, 0.3);
        }

        static void Brass(float[] b, double at, double dur, double f, double amp)
        {
            S.Sine(b, at, dur, f, f, amp, S.Env.Ahd(0.03, dur * 0.4, dur * 0.3));
            S.Sine(b, at, dur, f * 2, f * 2, amp * 0.4, S.Env.Ahd(0.05, dur * 0.3, dur * 0.25));
            S.Sine(b, at, dur, f * 3, f * 3, amp * 0.15, S.Env.Ahd(0.06, dur * 0.2, dur * 0.2));
        }

        static float[] Loss()
        {
            var b = S.Buffer(1.9);
            double[] notes = { G4, 311.13, C4 };     // G, E flat, C: a falling minor line
            for (int i = 0; i < 3; i++) S.Tri(b, i * 0.3, i == 2 ? 1.3 : 0.45, notes[i], notes[i] * 0.99, 0.4, S.Env.Ahd(0.02, 0.1, i == 2 ? 0.45 : 0.18));
            S.Sine(b, 0.6, 1.2, 65.4, 65.4, 0.35, S.Env.Ahd(0.05, 0.3, 0.35));
            S.LowPass(b, 1800); S.LowPass(b, 2200);
            var o = S.Reverb(b, 1.0, 0.3, 1800);
            return S.Finish(o, 0.6, 0.005, 0.3);
        }

        static float[] UiClick(int v, int seed)
        {
            var b = S.Buffer(0.06); double f = v == 0 ? 950 : 1050;
            S.Sine(b, 0, 0.05, f * 1.1, f, 0.6, S.Env.Ad(0.001, 0.012));
            S.Noise(b, 0, 0.006, 0.15, S.Env.Ad(0.0003, 0.002), seed, 5000, 4000);
            return S.Finish(b, 0.28, 0.001, 0.015);
        }

        static float[] UiBack(int seed)
        {
            var b = S.Buffer(0.14);
            S.Sine(b, 0, 0.05, 700, 640, 0.5, S.Env.Ad(0.001, 0.012));
            S.Sine(b, 0.055, 0.07, 520, 470, 0.5, S.Env.Ad(0.001, 0.015));
            return S.Finish(b, 0.28, 0.001, 0.02);
        }

        static float[] ScreenOpen(int seed)
        {
            var b = S.Buffer(0.4);
            S.Noise(b, 0, 0.3, 0.35, S.Env.Swell(0.3), seed, 400, 3000, 200);
            S.Sine(b, 0.12, 0.26, A5, A5, 0.18, S.Env.Ad(0.004, 0.08));
            S.Sine(b, 0.12, 0.26, A5 * 1.5, A5 * 1.5, 0.08, S.Env.Ad(0.004, 0.05));
            return S.Finish(b, 0.32, 0.01, 0.06);
        }

        static float[] Star(int v, int seed)
        {
            var b = S.Buffer(0.8); double[] notes = { C6, E6, G6 };
            double f = notes[Math.Max(0, Math.Min(2, v))];
            S.Bell(b, 0, 0.7, f, 0.45, 0.22);
            S.Fm(b, 0, 0.3, f * 2, 1.5, 1.0, 0.05, 0.1, S.Env.Ad(0.002, 0.05));
            S.Noise(b, 0, 0.4, 0.05, S.Env.Swell(0.4), seed, 9000, 12000, 5000);
            var o = S.Reverb(b, 0.5, 0.25, 6000);
            return S.Finish(o, 0.55, 0.002, 0.1);
        }

        // ---------------- music ----------------

        /// <summary>
        /// One seamless music loop. Pads hold each chord with slow swells that overlap the next; a soft bass and sparse
        /// bells sit under and over. Notes, the low-pass and the echo all wrap round the end, so sample N-1 flows into 0.
        /// </summary>
        public static float[] RenderMusic(MusicId id, SoundParams p = null)
        {
            p = p ?? new SoundParams();
            if (id == MusicId.None) return new float[1];
            double len = id == MusicId.Fight ? p.fightLoop : id == MusicId.Menu ? p.menuLoop : p.megaLoop;
            var b = S.Buffer(len);
            // chords as semitones from A3 (220 Hz)
            int[][] chords; double bpmBell;
            double[] pad = { 1, 0.3, 0.12, 0.05 };
            if (id == MusicId.Fight)
            {   // Am  F  C  G  Am  F  Dm  E
                chords = new[] { new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { 3, 7, 10 }, new[] { -2, 2, 5 }, new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { -7, -4, 0 }, new[] { -5, -1, 2 } };
                bpmBell = 2;
            }
            else if (id == MusicId.Menu)
            {   // Cmaj7  Am7  Fmaj7  G6, slow
                chords = new[] { new[] { 3, 7, 10, 14 }, new[] { 0, 3, 7, 10 }, new[] { -4, 0, 3, 7 }, new[] { -2, 2, 5, 7 } };
                bpmBell = 0.5;
            }
            else
            {   // Dm  Bb  Dm  A, low and pulsing
                chords = new[] { new[] { -7, -4, 0 }, new[] { -11, -7, -4 }, new[] { -7, -4, 0 }, new[] { -12, -8, -5 } };
                bpmBell = 0;
            }
            int count = chords.Length; double seg = len / count, over = seg * 0.35;
            for (int c = 0; c < count; c++)
            {
                double at = c * seg - over * 0.5;
                foreach (var st in chords[c]) S.LoopNote(b, at, seg + over, S.Semi(220, st), 0.16, over, over, pad, 6);
                double root = S.Semi(110, chords[c][0]);
                while (root > 130) root *= 0.5;
                S.LoopNote(b, at, seg + over, root, 0.22, over, over, new double[] { 1, 0.15 }, 0);
            }
            if (bpmBell > 0)
            {
                var r = new Random(7 + (int)id);
                int bells = (int)(len * bpmBell);
                for (int k = 0; k < bells; k++)
                {
                    if (r.NextDouble() < 0.35) continue;   // leave space
                    double t = k / bpmBell; int c = Math.Min(count - 1, (int)(t / seg));
                    var ch = chords[c]; int st = ch[r.Next(ch.Length)] + 12;
                    S.LoopBell(b, t, S.Semi(220, st), 0.05 + 0.03 * r.NextDouble(), 0.5);
                }
            }
            // slow breathing: the tremolo period divides the loop, so it is seamless too
            int N = b.Length; double cycles = id == MusicId.Mega ? Math.Round(len * 2) : Math.Max(1, Math.Round(len / 8));
            double depth = id == MusicId.Mega ? 0.35 : 0.12;
            for (int i = 0; i < N; i++) b[i] *= (float)(1 - depth + depth * Math.Cos(2 * Math.PI * cycles * i / N));
            S.LoopLowPass(b, id == MusicId.Mega ? 1400 : 2400);
            S.LoopEcho(b, id == MusicId.Menu ? 0.6 : 0.45, 0.45, 0.3, 5);
            S.Normalize(b, id == MusicId.Mega ? 0.4 : 0.42);   // the mega pulse reads louder than its peak, so it sits a little lower
            return b;
        }
    }
}
