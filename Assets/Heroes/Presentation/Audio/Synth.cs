using System;

namespace Heroes.Presentation.Audio
{
    /// <summary>
    /// A tiny synth: pure functions that write mono float samples at 44.1 kHz. No UnityEngine here, so the sound set can
    /// be rendered off the main thread and checked by a plain .NET harness. Oscillators add into a buffer; filters and
    /// effects change it in place or return a longer one. <see cref="Finish"/> is the last step of every one-shot.
    /// </summary>
    public static class Synth
    {
        public const int Rate = 44100;
        const double TwoPi = Math.PI * 2;

        public static int Len(double sec) => Math.Max(1, (int)Math.Round(sec * Rate));
        public static float[] Buffer(double sec) => new float[Len(sec)];
        public static double Semi(double hz, double semitones) => hz * Math.Pow(2, semitones / 12.0);

        // ---------------- envelopes ----------------

        /// <summary>
        /// Attack, hold, then an exponential fall with time constant <c>decay</c> (seconds to drop to about 37%). The last
        /// 6 ms of every note always fade to zero, so a note cut at its length never clicks.
        /// </summary>
        public struct Env
        {
            public double attack, hold, decay;
            public static Env Ad(double attack, double decay) => new Env { attack = attack, decay = decay };
            public static Env Ahd(double attack, double hold, double decay) => new Env { attack = attack, hold = hold, decay = decay };
            /// <summary>Swell in and out: half the time up (smooth), half down.</summary>
            public static Env Swell(double total) => new Env { attack = total * 0.5, hold = 0, decay = -total * 0.5 };

            public double At(double t, double dur)
            {
                double v;
                if (t < attack) { double x = t / Math.Max(1e-6, attack); v = x * x * (3 - 2 * x); }
                else if (t < attack + hold) v = 1;
                else
                {
                    double r = t - attack - hold;
                    if (decay < 0) { double x = Math.Min(1, r / -decay); v = 1 - x * x * (3 - 2 * x); }   // smooth linear-ish release
                    else v = decay <= 0 ? 1 : Math.Exp(-r / decay);
                }
                double tail = dur - t, edge = 0.006;
                if (tail < edge) v *= Math.Max(0, tail / edge);
                return v;
            }
        }

        // ---------------- oscillators (all add into b, starting at sample start) ----------------

        /// <summary>Sine with an exponential pitch sweep from f0 to f1 over the note.</summary>
        public static void Sine(float[] b, double at, double dur, double f0, double f1, double amp, Env e) => Osc(b, at, dur, f0, f1, amp, e, 0, 0, 0);

        /// <summary>Triangle (soft, hollow, odd harmonics) with a pitch sweep.</summary>
        public static void Tri(float[] b, double at, double dur, double f0, double f1, double amp, Env e) => Osc(b, at, dur, f0, f1, amp, e, 1, 0, 0);

        /// <summary>Sine with gentle vibrato: depth in semitones, rate in Hz.</summary>
        public static void SineVib(float[] b, double at, double dur, double f, double amp, Env e, double depth, double rate) => Osc(b, at, dur, f, f, amp, e, 0, depth, rate);

        static void Osc(float[] b, double at, double dur, double f0, double f1, double amp, Env e, int shape, double vibDepth, double vibRate)
        {
            int s = Len(at), n = Len(dur); double ph = 0, ratio = f1 / f0;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                double t = (double)i / Rate, k = (double)i / n;
                double f = f0 * Math.Pow(ratio, k);
                if (vibDepth != 0) f *= Math.Pow(2, vibDepth / 12.0 * Math.Sin(TwoPi * vibRate * t));
                ph += f / Rate; ph -= Math.Floor(ph);
                double w = shape == 0 ? Math.Sin(TwoPi * ph) : (ph < 0.5 ? 4 * ph - 1 : 3 - 4 * ph);
                if (s + i >= 0) b[s + i] += (float)(w * amp * e.At(t, dur));
            }
        }

        /// <summary>
        /// Two-operator FM: a carrier at f with a modulator at f*ratio. The index (brightness) falls from index to 0 with
        /// time constant indexDecay, so a bell starts bright and mellows.
        /// </summary>
        public static void Fm(float[] b, double at, double dur, double f, double ratio, double index, double indexDecay, double amp, Env e)
        {
            int s = Len(at), n = Len(dur); double pc = 0, pm = 0;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                double t = (double)i / Rate;
                pm += f * ratio / Rate; pm -= Math.Floor(pm);
                double idx = index * (indexDecay > 0 ? Math.Exp(-t / indexDecay) : 1);
                pc += f / Rate; pc -= Math.Floor(pc);
                double w = Math.Sin(TwoPi * pc + idx * Math.Sin(TwoPi * pm));
                if (s + i >= 0) b[s + i] += (float)(w * amp * e.At(t, dur));
            }
        }

        /// <summary>A bell: inharmonic sine partials (1, 2.76, 5.4) that die faster the higher they are.</summary>
        public static void Bell(float[] b, double at, double dur, double f, double amp, double decay)
        {
            Sine(b, at, dur, f, f, amp, Env.Ad(0.003, decay));
            Sine(b, at, dur, f * 2.76, f * 2.76, amp * 0.35, Env.Ad(0.002, decay * 0.45));
            Sine(b, at, dur, f * 5.4, f * 5.4, amp * 0.12, Env.Ad(0.001, decay * 0.22));
        }

        /// <summary>
        /// Noise through a one-pole low-pass that sweeps from lp0 to lp1 Hz (exponential). Seeded, so every render matches.
        /// hp is an optional high-pass corner (0 for none) to thin it into a hiss or rustle.
        /// </summary>
        public static void Noise(float[] b, double at, double dur, double amp, Env e, int seed, double lp0, double lp1, double hp = 0)
        {
            var r = new Random(seed); int s = Len(at), n = Len(dur);
            double y = 0, hy = 0, hx = 0, ratio = lp1 / lp0;
            double hpA = hp > 0 ? Math.Exp(-TwoPi * hp / Rate) : 0;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                double t = (double)i / Rate, lp = lp0 * Math.Pow(ratio, (double)i / n);
                double a = 1 - Math.Exp(-TwoPi * lp / Rate);
                double x = r.NextDouble() * 2 - 1;
                y += a * (x - y);
                double o = y;
                if (hp > 0) { hy = hpA * (hy + o - hx); hx = o; o = hy; }
                if (s + i >= 0) b[s + i] += (float)(o * amp * e.At(t, dur));
            }
        }

        /// <summary>Sparse crackle: short filtered pops at random times, density pops per second.</summary>
        public static void Crackle(float[] b, double at, double dur, double amp, double density, int seed, double lp)
        {
            var r = new Random(seed); int count = (int)(density * dur);
            for (int k = 0; k < count; k++)
            {
                double t = r.NextDouble() * dur, g = amp * (0.4 + 0.6 * r.NextDouble()) * (1 - 0.6 * t / dur);
                Noise(b, at + t, 0.012 + 0.01 * r.NextDouble(), g, Env.Ad(0.0005, 0.003), seed * 31 + k, lp, lp * 0.6);
            }
        }

        // ---------------- filters and effects ----------------

        /// <summary>One-pole low-pass, in place. Run twice for a softer 12 dB slope.</summary>
        public static void LowPass(float[] b, double hz)
        {
            double a = 1 - Math.Exp(-TwoPi * hz / Rate), y = 0;
            for (int i = 0; i < b.Length; i++) { y += a * (b[i] - y); b[i] = (float)y; }
        }

        /// <summary>One-pole high-pass, in place (also removes any DC offset).</summary>
        public static void HighPass(float[] b, double hz)
        {
            double a = Math.Exp(-TwoPi * hz / Rate), y = 0, px = 0;
            for (int i = 0; i < b.Length; i++) { y = a * (y + b[i] - px); px = b[i]; b[i] = (float)y; }
        }

        /// <summary>
        /// Soft saturation, in place: scales the buffer to a peak of 1 and bends it through tanh. On a low thump this adds
        /// harmonics two to five times the pitch, so a 40 to 90 Hz hit still reads on laptop and phone speakers that play
        /// nothing that low. drive 1 is barely bent, 3 is a firm growl.
        /// </summary>
        public static void Drive(float[] b, double drive)
        {
            float pk = Peak(b); if (pk < 1e-6 || drive <= 0) return;
            double n = Math.Tanh(drive);
            for (int i = 0; i < b.Length; i++) b[i] = (float)(Math.Tanh(drive * b[i] / pk) / n);
        }

        /// <summary>Feedback echo. Returns a buffer longer by tail seconds so the repeats ring out.</summary>
        public static float[] Echo(float[] b, double delay, double feedback, double mix, double tail)
        {
            var o = new float[b.Length + Len(tail)]; int d = Len(delay);
            var wet = new float[o.Length];
            for (int i = 0; i < o.Length; i++)
            {
                double dry = i < b.Length ? b[i] : 0;
                double w = i >= d ? (i - d < b.Length ? b[i - d] : 0) + wet[i - d] * feedback : 0;
                wet[i] = (float)w;
                o[i] = (float)(dry + w * mix);
            }
            return o;
        }

        /// <summary>
        /// A short room: four damped feedback combs in parallel (Schroeder style). tail is the time to fall about 60 dB;
        /// mix is how much room is added. Returns a buffer longer by tail seconds.
        /// </summary>
        public static float[] Reverb(float[] b, double tail, double mix, double damp = 3500)
        {
            var o = new float[b.Length + Len(tail)];
            Array.Copy(b, o, b.Length);
            double[] delays = { 0.0297, 0.0371, 0.0411, 0.0437 };
            double la = 1 - Math.Exp(-TwoPi * damp / Rate);
            var wetSum = new double[o.Length];
            foreach (var ds in delays)
            {
                int d = Len(ds); double g = Math.Pow(10, -3 * ds / Math.Max(0.05, tail));
                var line = new double[d]; int p = 0; double lp = 0;
                for (int i = 0; i < o.Length; i++)
                {
                    double x = i < b.Length ? b[i] : 0;
                    double y = line[p];
                    lp += la * (y - lp);
                    line[p] = x + lp * g;
                    p = (p + 1) % d;
                    wetSum[i] += y;
                }
            }
            for (int i = 0; i < o.Length; i++) o[i] += (float)(wetSum[i] * 0.25 * mix);
            return o;
        }

        // ---------------- finishing ----------------

        public static float Peak(float[] b) { float p = 0; foreach (var v in b) { float a = Math.Abs(v); if (a > p) p = a; } return p; }

        /// <summary>
        /// Last step of every one-shot: removes DC, fades both ends (fadeIn and fadeOut seconds, the first and last sample
        /// are exactly 0), drops a silent tail, and scales so the peak equals peak (never above 0.9).
        /// </summary>
        public static float[] Finish(float[] b, double peak, double fadeIn = 0.003, double fadeOut = 0.02)
        {
            HighPass(b, 25);
            // trim trailing near-silence so clips are no longer than they sound
            float pk = Peak(b); int end = b.Length;
            if (pk > 0) { float floor = pk * 0.0015f; while (end > Rate / 20 && Math.Abs(b[end - 1]) < floor) end--; }
            end = Math.Min(b.Length, end + Len(0.01));
            var o = new float[end]; Array.Copy(b, o, end);
            int fi = Math.Min(o.Length / 2, Len(fadeIn)), fo = Math.Min(o.Length / 2, Len(fadeOut));
            for (int i = 0; i < fi; i++) o[i] *= (float)((double)i / fi);
            for (int i = 0; i < fo; i++) { double x = (double)i / fo; o[o.Length - 1 - i] *= (float)(x * x); }
            o[0] = 0; o[o.Length - 1] = 0;
            pk = Peak(o); peak = Math.Min(0.9, peak);
            if (pk > 1e-6) { float g = (float)(peak / pk); for (int i = 0; i < o.Length; i++) o[i] *= g; }
            return o;
        }

        /// <summary>Copies src into dst (added), starting at at seconds.</summary>
        public static void MixIn(float[] dst, float[] src, double at, double gain)
        {
            int s = Len(at);
            for (int i = 0; i < src.Length && s + i < dst.Length; i++) dst[s + i] += (float)(src[i] * gain);
        }

        // ---------------- loops (music) ----------------
        // Everything below treats the buffer as a circle: what runs past the end lands at the start, so the last sample
        // flows straight into the first and the loop has no seam.

        /// <summary>
        /// A sustained note written round the circle. Frequencies are snapped to a whole number of cycles over its own
        /// length, and the envelope is a smooth swell, so the note itself starts and ends at silence wherever it sits.
        /// harmonics: amplitude of partials 1, 2, 3, ... detune: cents for a second, slightly sharp copy (chorus).
        /// </summary>
        public static void LoopNote(float[] b, double at, double dur, double f, double amp, double attack, double release, double[] harmonics, double detune)
        {
            int n = Len(dur), s = Len(at), N = b.Length;
            for (int h = 0; h < harmonics.Length; h++)
            {
                if (harmonics[h] == 0) continue;
                for (int copy = 0; copy < (detune > 0 ? 2 : 1); copy++)
                {
                    double fh = f * (h + 1) * (copy == 1 ? Math.Pow(2, detune / 1200.0) : 1);
                    double cyc = Math.Max(1, Math.Round(fh * n / Rate));   // whole cycles over the note: no phase jump at its ends
                    double g = harmonics[h] * amp * (detune > 0 ? 0.5 : 1);
                    for (int i = 0; i < n; i++)
                    {
                        double t = (double)i / Rate, e;
                        if (t < attack) { double x = t / attack; e = x * x * (3 - 2 * x); }
                        else if (t > dur - release) { double x = Math.Max(0, (dur - t) / release); e = x * x * (3 - 2 * x); }
                        else e = 1;
                        int j = ((s + i) % N + N) % N;
                        b[j] += (float)(Math.Sin(TwoPi * cyc * i / n) * g * e);
                    }
                }
            }
        }

        /// <summary>A plucked or bell note written round the circle (decaying, so it ends near silence).</summary>
        public static void LoopBell(float[] b, double at, double f, double amp, double decay)
        {
            var tmp = new float[Len(decay * 5)];
            Bell(tmp, 0, decay * 5, f, amp, decay);
            int s = Len(at), N = b.Length;
            for (int i = 0; i < tmp.Length; i++) b[((s + i) % N + N) % N] += tmp[i];
        }

        /// <summary>Low-pass round the circle: one warm-up lap, so the filter's state at the start matches the end.</summary>
        public static void LoopLowPass(float[] b, double hz)
        {
            double a = 1 - Math.Exp(-TwoPi * hz / Rate), y = 0;
            for (int i = 0; i < b.Length; i++) y += a * (b[i] - y);
            for (int i = 0; i < b.Length; i++) { y += a * (b[i] - y); b[i] = (float)y; }
        }

        /// <summary>Echo round the circle: repeats of the dry signal, each feedback times quieter, wrapping at the end.</summary>
        public static void LoopEcho(float[] b, double delay, double feedback, double mix, int repeats)
        {
            var dry = (float[])b.Clone(); int N = b.Length, d = Len(delay);
            double g = mix;
            for (int k = 1; k <= repeats; k++, g *= feedback)
            {
                int off = (int)((long)d * k % N);
                for (int i = 0; i < N; i++) { int j = i - off; if (j < 0) j += N; b[i] += (float)(dry[j] * g); }
            }
        }

        /// <summary>Scales a loop to the given peak, no fades (the loop has no ends).</summary>
        public static void Normalize(float[] b, double peak)
        {
            float pk = Peak(b); peak = Math.Min(0.9, peak);
            if (pk > 1e-6) { float g = (float)(peak / pk); for (int i = 0; i < b.Length; i++) b[i] *= g; }
        }
    }
}
