using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>
    /// Ten synthesized lo-fi hip hop tracks for the background music. Each one has its own key,
    /// tempo, jazzy chord progression, drum groove and lead instrument, and goes through the usual
    /// lo-fi treatment: a dusty low-pass, tape wobble, vinyl crackle and a little room reverb.
    /// Every track is exactly <see cref="Seconds"/> seconds long (mono, <see cref="Synth.Rate"/> Hz) and is
    /// rendered on demand; generating one takes a moment, so platforms do it off the main thread.
    /// </summary>
    public static class Lofi
    {
        public const int TrackCount = 10;
        /// <summary>Length of every track.</summary>
        public const int Seconds = 120;
        /// <summary>The final chord rings out for this long (seconds) after the last bar.</summary>
        const double MinTail = 3.0, MaxTail = 8.0;
        const int Rate = Synth.Rate;

        enum Lead { Keys, Guitar, Flute }

        sealed class Spec
        {
            public string Title;
            public int Key;          // MIDI note of the tonic (major keys) or the minor tonic
            public bool Minor;
            public double Bpm, Swing;
            public int Prog, Groove;
            public Lead Lead;
            public bool Rain, Pad, Rim;
            public double Cutoff;    // master low-pass, Hz
            public float Crackle;
        }

        static readonly Spec[] Specs =
        {
            new Spec { Title = "Rainy Ledger", Key = 53, Bpm = 74, Swing = 0.6, Prog = 0, Groove = 0, Lead = Lead.Keys, Rain = true, Cutoff = 3200, Crackle = 0.6f },
            new Spec { Title = "Coffee at the Daily Grind", Key = 50, Bpm = 82, Swing = 0.58, Prog = 1, Groove = 1, Lead = Lead.Guitar, Cutoff = 3800, Crackle = 0.8f },
            new Spec { Title = "Bull Market Daydream", Key = 51, Bpm = 86, Swing = 0.56, Prog = 2, Groove = 2, Lead = Lead.Flute, Cutoff = 4200, Crackle = 0.5f },
            new Spec { Title = "After Hours at the Bull & Bear", Key = 45, Minor = true, Bpm = 72, Swing = 0.62, Prog = 3, Groove = 0, Lead = Lead.Keys, Cutoff = 2900, Crackle = 0.9f },
            new Spec { Title = "Dividend Naps", Key = 48, Bpm = 70, Swing = 0.6, Prog = 4, Groove = 3, Lead = Lead.Flute, Pad = true, Rim = true, Cutoff = 3000, Crackle = 0.7f },
            new Spec { Title = "Late Night Charts", Key = 55, Minor = true, Bpm = 78, Swing = 0.59, Prog = 5, Groove = 1, Lead = Lead.Guitar, Cutoff = 3400, Crackle = 0.6f },
            new Spec { Title = "Riverside Walk", Key = 46, Bpm = 84, Swing = 0.57, Prog = 1, Groove = 2, Lead = Lead.Guitar, Cutoff = 4000, Crackle = 0.4f },
            new Spec { Title = "Paper Hands, Warm Tea", Key = 52, Bpm = 76, Swing = 0.61, Prog = 0, Groove = 3, Lead = Lead.Keys, Pad = true, Cutoff = 3300, Crackle = 0.8f },
            new Spec { Title = "Quiet Close", Key = 44, Bpm = 68, Swing = 0.6, Prog = 2, Groove = 0, Lead = Lead.Flute, Rain = true, Pad = true, Rim = true, Cutoff = 2800, Crackle = 0.7f },
            new Spec { Title = "Penthouse Sunrise", Key = 49, Bpm = 80, Swing = 0.58, Prog = 4, Groove = 1, Lead = Lead.Keys, Cutoff = 4400, Crackle = 0.5f },
        };

        public static string Title(int i) => Specs[((i % TrackCount) + TrackCount) % TrackCount].Title;

        // ------------------------------------------------------------------ harmony

        // chord voicings as intervals above the chord root (rootless 9ths sound the most "lo-fi")
        static readonly int[] Maj7 = { 0, 4, 7, 11 }, Maj9 = { 4, 7, 11, 14 }, Min7 = { 0, 3, 7, 10 }, Min9 = { 3, 7, 10, 14 },
            Dom9 = { 4, 10, 14, 21 }, Dom7b9 = { 4, 10, 13, 19 }, HalfDim = { 0, 3, 6, 10 };

        /// <summary>Four-bar progressions: (degree in semitones above the key, voicing) per bar.</summary>
        static readonly object[][] Progs =
        {
            new object[] { 2, Min9, 7, Dom9, 0, Maj9, 9, Min9 },        // ii - V - I - vi
            new object[] { 0, Maj7, 9, Min7, 2, Min9, 7, Dom9 },        // I - vi - ii - V
            new object[] { 5, Maj9, 4, Min7, 9, Min9, 0, Maj7 },        // IV - iii - vi - I
            new object[] { 0, Min9, 5, Min9, 8, Maj7, 7, Dom7b9 },      // i - iv - VI - V (minor)
            new object[] { 0, Maj9, 0, Maj9, 5, Maj9, 5, Maj9 },        // I - IV vamp
            new object[] { 0, Min7, 8, Maj7, 2, HalfDim, 7, Dom7b9 },   // i - VI - ii - V (minor)
        };

        static double Hz(double midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);

        /// <summary>Close voicing of a chord kept in one register, so the chords voice-lead smoothly.</summary>
        static int[] Voicing(int root, int[] intervals, int low)
        {
            var notes = new int[intervals.Length];
            for (int i = 0; i < notes.Length; i++)
            {
                int n = root + intervals[i];
                while (n < low) n += 12;
                while (n >= low + 14) n -= 12;
                notes[i] = n;
            }
            Array.Sort(notes);
            return notes;
        }

        // ------------------------------------------------------------------ oscillators

        static readonly float[] SinTab = MakeSin();
        static float[] MakeSin() { var t = new float[4096]; for (int i = 0; i < t.Length; i++) t[i] = (float)Math.Sin(i * Math.PI * 2 / t.Length); return t; }
        static float Sin(double cycles) => SinTab[(int)((cycles - Math.Floor(cycles)) * 4096) & 4095];

        /// <summary>A Rhodes-style electric piano note (FM bell that mellows, slight tremolo).</summary>
        static void EPiano(float[] dst, float[] send, double start, double dur, double hz, float vel, float sendAmt, float[] duck)
        {
            int s0 = (int)(start * Rate), n = (int)((dur + 0.6) * Rate), off = (int)(dur * Rate);
            double det = 1 + (Math.Sin(hz) * 0.0015), f = hz * det / Rate;
            double body = 1, bodyK = Math.Exp(-0.85 / Rate), bell = 1, bellK = Math.Exp(-7.0 / Rate), tine = 1, tineK = Math.Exp(-9.0 / Rate), rel = 1, relK = Math.Exp(-9.0 / Rate);
            double ph = 0, trem = 0, tremF = 29 / (Math.PI * 2) / Rate;
            int attack = (int)(0.004 * Rate);
            for (int i = 0; i < n; i++, ph += f, trem += tremF, body *= bodyK, bell *= bellK, tine *= tineK)
            {
                if (i > off) rel *= relK;
                int k = s0 + i;
                if (k < 0) continue;
                if (k >= dst.Length) break;
                double env = (i < attack ? i / (double)attack : 1) * body * rel;
                double index = 1.25 * bell + 0.22;
                double v = Sin(ph + index * Sin(ph) / (Math.PI * 2)) + 0.12 * tine * Sin(ph * 3.98);
                v *= 1 + 0.1 * Sin(trem);
                float smp = (float)(v * env * vel) * (duck != null ? duck[k >> 6] : 1f);
                dst[k] += smp; send[k] += smp * sendAmt;
            }
        }

        /// <summary>Round sine bass with a little grit.</summary>
        static void Bass(float[] dst, double start, double dur, double hz, float vel)
        {
            int s0 = (int)(start * Rate), n = (int)((dur + 0.12) * Rate), off = (int)(dur * Rate), attack = (int)(0.008 * Rate);
            double f = hz / Rate, ph = 0, env = 1, k1 = Math.Exp(-1.6 / Rate), rel = 1, relK = Math.Exp(-30.0 / Rate);
            for (int i = 0; i < n; i++, ph += f, env *= k1)
            {
                if (i > off) rel *= relK;
                int k = s0 + i;
                if (k < 0) continue;
                if (k >= dst.Length) break;
                double v = Sin(ph) + 0.22 * Sin(ph * 2) + 0.05 * Sin(ph * 3);
                dst[k] += (float)(Math.Tanh(v * 1.4) * env * rel * (i < attack ? i / (double)attack : 1) * vel);
            }
        }

        /// <summary>A plucked nylon-ish guitar note (Karplus-Strong).</summary>
        static void Pluck(float[] dst, float[] send, double start, double hz, float vel, Rng r)
        {
            int s0 = (int)(start * Rate), period = Math.Max(2, (int)(Rate / hz)), n = (int)(2.2 * Rate);
            var buf = new float[period];
            for (int i = 0; i < period; i++) buf[i] = (float)(r.Next() * 2 - 1);
            float prev = 0;
            for (int i = 0; i < n; i++)
            {
                int k = s0 + i;
                if (k >= dst.Length) break;
                int j = i % period;
                float cur = buf[j];
                float next = 0.5f * (cur + buf[(j + 1) % period]) * 0.996f;
                buf[j] = next;
                float lp = prev + 0.5f * (cur - prev); prev = lp;           // soften the attack
                if (k < 0) continue;
                float s = lp * vel * (float)Math.Min(1, i / (Rate * 0.002));
                dst[k] += s; send[k] += s * 0.35f;
            }
        }

        /// <summary>A breathy flute-like lead with delayed vibrato.</summary>
        static void Flute(float[] dst, float[] send, double start, double dur, double hz, float vel, Rng r)
        {
            int s0 = (int)(start * Rate), n = (int)((dur + 0.25) * Rate);
            float noise = 0;
            double ph = 0, vibPh = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                // vibrato fades in after the attack; phase is accumulated so the pitch never drifts
                double vib = 1 + 0.006 * Math.Min(1, Math.Max(0, (t - 0.18) / 0.3)) * Sin(vibPh);
                ph += hz * vib / Rate; vibPh += 5.2 / Rate;
                int k = s0 + i;
                if (k < 0) continue;
                if (k >= dst.Length) break;
                double env = Math.Min(1, t / 0.06);
                if (t > dur) env *= Math.Exp(-(t - dur) * 14);
                noise = noise * 0.7f + (float)(r.Next() * 2 - 1) * 0.3f;
                double v = Sin(ph) + 0.15 * Sin(ph * 2) + noise * 0.08;
                float smp = (float)(v * env * vel);
                dst[k] += smp; send[k] += smp * 0.45f;
            }
        }

        /// <summary>A soft pad: detuned triangles with a slow swell.</summary>
        static void Pad(float[] dst, double start, double dur, double hz, float vel)
        {
            int s0 = (int)(start * Rate), n = (int)((dur + 0.8) * Rate);
            for (int i = 0; i < n; i++)
            {
                int k = s0 + i;
                if (k < 0) continue;
                if (k >= dst.Length) break;
                double t = i / (double)Rate;
                double env = Math.Min(1, t / 0.9);
                if (t > dur) env *= Math.Exp(-(t - dur) * 4);
                double v = 0;
                for (int d = -1; d <= 1; d++) { double p = hz * (1 + d * 0.003) * t; p -= Math.Floor(p); v += 1 - 4 * Math.Abs(p - 0.5); }
                dst[k] += (float)(v / 3 * env * vel);
            }
        }

        // ------------------------------------------------------------------ drums (one-shots)

        static float[] Kick()
        {
            var b = new float[(int)(0.42 * Rate)];
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = i / (double)Rate;
                ph += (46 + 74 * Math.Exp(-t * 32)) / Rate;
                b[i] = (float)(Math.Tanh(Math.Sin(ph * Math.PI * 2) * 1.6) * Math.Exp(-t * 7.5));
            }
            return b;
        }

        static float[] Snare(Rng r)
        {
            var b = new float[(int)(0.3 * Rate)];
            float lp = 0, hp = 0, prev = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = i / (double)Rate;
                float w = (float)(r.Next() * 2 - 1);
                lp += 0.45f * (w - lp); hp = lp - prev; prev = lp;          // band-limited noise
                double body = Math.Sin(t * 190 * Math.PI * 2) * Math.Exp(-t * 28);
                b[i] = (float)((hp * 1.6 * Math.Exp(-t * 15)) + body * 0.5);
            }
            return b;
        }

        static float[] Rim()
        {
            var b = new float[(int)(0.08 * Rate)];
            for (int i = 0; i < b.Length; i++) { double t = i / (double)Rate; b[i] = (float)(Math.Sin(t * 1650 * Math.PI * 2) * Math.Exp(-t * 70) * 0.8); }
            return b;
        }

        static float[] Hat(Rng r, double decay)
        {
            var b = new float[(int)(Math.Min(0.4, 5 / decay) * Rate)];
            float prev = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = i / (double)Rate;
                float w = (float)(r.Next() * 2 - 1);
                float hp = w - prev; prev = w;
                b[i] = (float)(hp * 0.5 * Math.Exp(-t * decay));
            }
            return b;
        }

        static void Hit(float[] dst, float[] send, float[] sample, double time, float vel, float sendAmt)
        {
            int s0 = (int)(time * Rate);
            for (int i = 0; i < sample.Length; i++)
            {
                int k = s0 + i;
                if (k < 0) continue;
                if (k >= dst.Length) break;
                dst[k] += sample[i] * vel;
                if (sendAmt > 0) send[k] += sample[i] * vel * sendAmt;
            }
        }

        // grooves on a 16-step grid: kick steps, snare steps
        static readonly int[][] KickSteps = { new[] { 0, 7, 10 }, new[] { 0, 6, 8 }, new[] { 0, 3, 10 }, new[] { 0, 10 } };
        static readonly int[][] KickFill = { new[] { 0, 7, 10, 14 }, new[] { 0, 6, 8, 15 }, new[] { 0, 3, 10, 13 }, new[] { 0, 9, 10 } };

        // ------------------------------------------------------------------ the track

        /// <summary>Renders track `index` (0..9). Deterministic: the same index always gives the same music.</summary>
        public static float[] Make(int index)
        {
            var sp = Specs[((index % TrackCount) + TrackCount) % TrackCount];
            var r = new Rng((ulong)(index * 7919 + 17));
            // arrangement in bars: intro, groove, melody, break, reprise, outro. To land exactly on two
            // minutes, pick the reprise length (in 4-bar phrases) and how long the last chord rings
            // out (3-8 s) that need the smallest nudge to the track's tempo (under 3% for all ten).
            const int Intro = 4, A = 8, B = 8, Break = 4, Outro = 4;
            int bars = 0;
            double tail = MinTail, bestChange = double.MaxValue;
            for (int n = Intro + A + B + Break + Outro + 4; n <= 56; n += 4)
            {
                double t = Math.Max(MinTail, Math.Min(MaxTail, Seconds - n * 240.0 / sp.Bpm));
                double change = Math.Abs(240.0 * n / (Seconds - t) / sp.Bpm - 1);
                if (change < bestChange) { bestChange = change; bars = n; tail = t; }
            }
            int B2 = bars - (Intro + A + B + Break + Outro);
            double bar = (Seconds - tail) / bars, beat = bar / 4;
            int total = Seconds * Rate;
            var dry = new float[total];
            var send = new float[total];
            var prog = Progs[sp.Prog];

            double Swung(int barIdx, double beats)
            {
                // 8th-note swing: the off-beat 8ths land late
                double whole = Math.Floor(beats), frac = beats - whole;
                if (Math.Abs(frac - 0.5) < 1e-6) frac = sp.Swing;
                else if (Math.Abs(frac - 0.25) < 1e-6) frac = sp.Swing * 0.5;
                else if (Math.Abs(frac - 0.75) < 1e-6) frac = sp.Swing + (1 - sp.Swing) * 0.5;
                return barIdx * bar + (whole + frac) * beat;
            }

            // ---- drums: decide every hit first, so the keys can duck under the kick
            bool DrumsOn(int b) => b >= Intro && b < bars - Outro && !(b >= Intro + A + B && b < Intro + A + B + Break);
            bool HatsOn(int b) => b >= Intro - 2 && b < bars - Outro + 1;
            var kick = Kick(); var snare = Snare(r); var rim = Rim(); var hat = Hat(r, 60); var openHat = Hat(r, 9);
            var kicks = new List<double>();
            for (int b = 0; b < bars; b++)
            {
                double jitter() => (r.Next() - 0.5) * 0.012;
                if (DrumsOn(b))
                {
                    var steps = (b % 4 == 3 ? KickFill : KickSteps)[sp.Groove];
                    foreach (int st in steps) { double tm = Swung(b, st / 4.0) + jitter(); kicks.Add(tm); Hit(dry, send, kick, tm, 0.85f - (st > 0 ? 0.1f : 0), 0); }
                    foreach (int st in new[] { 4, 12 }) Hit(dry, send, sp.Rim ? rim : snare, Swung(b, st / 4.0) + jitter() + 0.008, sp.Rim ? 0.42f : 0.55f, 0.4f);
                    if (r.Chance(0.35)) Hit(dry, send, sp.Rim ? rim : snare, Swung(b, 15 / 4.0) + jitter(), 0.14f, 0.3f);   // ghost note
                }
                if (HatsOn(b))
                    for (int e = 0; e < 8; e++)
                    {
                        bool soft = !DrumsOn(b);
                        float vel = (e % 2 == 0 ? 0.32f : 0.2f) * (float)(0.8 + r.Next() * 0.4) * (soft ? 0.6f : 1);
                        bool open = DrumsOn(b) && e == 7 && b % 2 == 1 && r.Chance(0.5);
                        Hit(dry, send, open ? openHat : hat, Swung(b, e * 0.5) + (r.Next() - 0.5) * 0.008, open ? vel * 0.7f : vel, 0.1f);
                    }
            }
            // the keys duck a little under every kick (one gain value per 64 samples)
            kicks.Sort();
            var duck = new float[total / 64 + 1];
            for (int j = 0, kp = -1; j < duck.Length; j++)
            {
                double t = j * 64.0 / Rate;
                while (kp + 1 < kicks.Count && kicks[kp + 1] <= t) kp++;
                duck[j] = kp < 0 ? 1f : (float)(1 - 0.3 * Math.Exp(-(t - kicks[kp]) / 0.12));
            }

            // ---- chords (electric piano comping) and pad
            int[] patterns = { 0, 1, 2, 1 };
            for (int b = 0; b < bars; b++)
            {
                int ci = b % 4;
                int root = sp.Key + (int)prog[ci * 2];
                var voicing = Voicing(root, (int[])prog[ci * 2 + 1], sp.Key + 3);
                int ni = (b + 1) % 4;
                var nextVoicing = Voicing(sp.Key + (int)prog[ni * 2], (int[])prog[ni * 2 + 1], sp.Key + 3);
                bool inOutro = b >= bars - Outro;
                float vel = 0.11f * (b < Intro ? 0.85f : 1) * (inOutro ? (float)(1 - (b - (bars - Outro)) * 0.18) : 1);
                int pat = patterns[(b + sp.Groove) % patterns.Length];
                if (sp.Prog == 4) pat = b % 2 == 0 ? 0 : 1;
                void Strum(int[] v, double at, double dur, float vv)
                {
                    for (int i = 0; i < v.Length; i++)
                        EPiano(dry, send, at + i * 0.013 + r.Next() * 0.004, dur, Hz(v[i]), vv * (float)(0.85 + r.Next() * 0.3), 0.35f, duck);
                }
                if (b == bars - 1)
                {
                    // the last chord rings out over the tail, held up by a soft pad that swells and fades with the track
                    Strum(voicing, Swung(b, 0), bar + tail - 1.5, vel);
                    foreach (int nt in voicing) Pad(dry, b * bar, bar + tail - 2.2, Hz(nt), 0.03f);
                    continue;
                }
                switch (pat)
                {
                    case 0: Strum(voicing, Swung(b, 0), bar * 0.95, vel); break;
                    case 1: Strum(voicing, Swung(b, 0), beat * 1.4, vel); Strum(voicing, Swung(b, 1.5), beat * 2.3, vel * 0.8f); break;
                    default: Strum(voicing, Swung(b, 0), beat * 2.9, vel); if (!inOutro) Strum(nextVoicing, Swung(b, 3.5), beat * 0.45, vel * 0.7f); break;
                }
                if (sp.Pad && b >= Intro / 2) foreach (int nt in voicing) Pad(dry, b * bar, bar, Hz(nt - 12), 0.025f);
            }

            // ---- bass
            for (int b = Intro; b < bars - 1; b++)
            {
                if (b >= Intro + A + B && b < Intro + A + B + Break && b % 2 == 1) continue;   // the break thins out
                int ci = b % 4;
                int root = sp.Key + (int)prog[ci * 2];
                int bassNote = root; while (bassNote > 45) bassNote -= 12; while (bassNote < 33) bassNote += 12;
                int nextRoot = sp.Key + (int)prog[((b + 1) % 4) * 2];
                int nb = nextRoot; while (nb > 45) nb -= 12; while (nb < 33) nb += 12;
                Bass(dry, Swung(b, 0), beat * 1.6, Hz(bassNote), 0.3f);
                Bass(dry, Swung(b, 2.5), beat * 0.8, Hz(r.Chance(0.6) ? bassNote : bassNote + 7), 0.24f);
                if (r.Chance(0.45)) Bass(dry, Swung(b, 3.5), beat * 0.45, Hz(nb + (nb > bassNote ? -1 : 1)), 0.2f);   // walk into the next chord
            }

            // ---- melody: pentatonic call and response over the melody sections
            int[] scale = sp.Minor ? new[] { 0, 3, 5, 7, 10 } : new[] { 0, 2, 4, 7, 9 };
            double[][] motifs =
            {
                new[] { 0, 0.5, 1, 1.5, 0.5, 1.5 },             // onset, length pairs (beats)
                new[] { 0.5, 0.5, 1.5, 0.5, 2, 1.5 },
                new[] { 0, 1, 1.5, 0.5, 2.5, 1 },
                new[] { 1, 0.5, 1.5, 0.5, 2, 0.5, 3, 0.75 },
            };
            int lead = sp.Key + 24 - (sp.Key > 50 ? 12 : 0);
            int deg = 2;
            for (int b = 0; b < bars; b++)
            {
                bool melodic = (b >= Intro + A && b < Intro + A + B) || (b >= Intro + A + B + Break && b < bars - Outro) || (b >= Intro + A + B && b < Intro + A + B + Break && b % 2 == 0);
                if (!melodic || b % 2 == 1 && r.Chance(0.35)) continue;
                var m = motifs[(b / 2 + index) % motifs.Length];
                for (int i = 0; i + 1 < m.Length; i += 2)
                {
                    deg = Math.Max(0, Math.Min(9, deg + r.Range(-2, 3)));
                    if (b % 4 == 3 && i + 2 >= m.Length) deg = r.Chance(0.5) ? 0 : 5;    // land home at the end of a phrase
                    int note = lead + scale[deg % 5] + 12 * (deg / 5);
                    double at = Swung(b, m[i]), len = m[i + 1] * beat;
                    float v = 0.12f * (float)(0.85 + r.Next() * 0.3);
                    switch (sp.Lead)
                    {
                        case Lead.Guitar: Pluck(dry, send, at, Hz(note - 12), v * 1.9f, r); break;
                        case Lead.Flute: Flute(dry, send, at, len * 0.92, Hz(note), v * 0.8f, r); break;
                        default: EPiano(dry, send, at, len, Hz(note), v * 0.9f, 0.5f, null); break;
                    }
                }
            }

            // ---- reverb (Schroeder: four damped combs into two all-passes) mixed back in
            Reverb(send, dry, 0.32f);

            // ---- tape: wow and flutter, then the dusty low-pass that opens up after the intro and closes at the end
            var tape = new float[total];
            double introEnd = Intro * bar, outroStart = (bars - Outro) * bar;
            for (int i = 0; i < total; i++)
            {
                double t = i / (double)Rate;
                double d = 30 + 17 * Sin(t * 0.45) + 0.25 * Sin(t * 6.5);
                double pos = i - d;
                int a0 = (int)Math.Floor(pos);
                if (a0 < 0 || a0 + 1 >= total) continue;
                double f = pos - a0;
                tape[i] = (float)(dry[a0] * (1 - f) + dry[a0 + 1] * f);
            }
            float lp1 = 0, lp2 = 0, a = 0;
            for (int i = 0; i < total; i++)
            {
                if ((i & 63) == 0)
                {
                    double t = i / (double)Rate;
                    double open = t < introEnd ? 0.35 + 0.65 * t / introEnd : t > outroStart ? Math.Max(0.25, 1 - 0.75 * (t - outroStart) / (total / (double)Rate - outroStart)) : 1;
                    double fc = 700 + (sp.Cutoff - 700) * open;
                    a = (float)(1 - Math.Exp(-2 * Math.PI * fc / Rate));
                }
                lp1 += a * (tape[i] - lp1); lp2 += a * (lp1 - lp2);
                tape[i] = lp2;
            }

            // ---- vinyl crackle, hiss and (sometimes) rain on the window
            float hiss = 0, rainLp = 0, rainHp = 0;
            for (int i = 0; i < total; i++)
            {
                float w = (float)(r.Next() * 2 - 1);
                hiss = hiss * 0.92f + w * 0.08f;
                float s = hiss * 0.012f * sp.Crackle;
                if (r.Next() < 7.0 * sp.Crackle / Rate) { int len = 6 + r.Range(0, 30); float amp = (float)(r.Next() * 0.09 * sp.Crackle) * (r.Chance(0.5) ? 1 : -1); for (int k = 0; k < len && i + k < total; k++) tape[i + k] += amp * (float)Math.Exp(-k / 4.0) * (k % 2 == 0 ? 1 : -0.6f); }
                if (sp.Rain)
                {
                    // soft rain: band-limited noise well under the music, plus the odd droplet
                    rainLp += 0.18f * (w - rainLp);
                    rainHp = rainHp * 0.97f + rainLp * 0.03f;
                    s += (rainLp - rainHp) * 0.012f;
                    if (r.Next() < 14.0 / Rate) { double f0 = 2000 + r.Next() * 2200; float amp = (float)(r.Next() * 0.016); for (int k = 0; k < 220 && i + k < total; k++) tape[i + k] += amp * (float)(Math.Sin(k * f0 * Math.PI * 2 / Rate) * Math.Exp(-k / 40.0)); }
                }
                tape[i] += s;
            }

            // ---- level: normalise loudness, soft-clip peaks, fade in and out
            double sum = 0;
            for (int i = 0; i < total; i++) sum += tape[i] * tape[i];
            double rms = Math.Sqrt(sum / Math.Max(1, total));
            float gain = rms > 1e-6 ? (float)(0.15 / rms) : 1;
            int fadeIn = (int)(1.5 * Rate), fadeOut = (int)(4.0 * Rate);
            for (int i = 0; i < total; i++)
            {
                float v = (float)Math.Tanh(tape[i] * gain * 1.1) * 0.92f;
                if (i < fadeIn) v *= i / (float)fadeIn;
                if (i > total - fadeOut) v *= Math.Max(0, (total - i) / (float)fadeOut);
                tape[i] = v;
            }
            return tape;
        }

        static void Reverb(float[] input, float[] output, float wet)
        {
            int[] combs = { 557, 593, 641, 677 };
            int[] alls = { 277, 211 };
            var cb = new float[combs.Length][];
            var cs = new float[combs.Length];
            var ci = new int[combs.Length];
            for (int i = 0; i < combs.Length; i++) cb[i] = new float[combs[i]];
            var ab = new float[alls.Length][];
            var ai = new int[alls.Length];
            for (int i = 0; i < alls.Length; i++) ab[i] = new float[alls[i]];
            const float fb = 0.8f, damp = 0.35f, g = 0.5f;
            for (int n = 0; n < input.Length; n++)
            {
                float x = input[n] * 0.25f, y = 0;
                for (int c = 0; c < combs.Length; c++)
                {
                    float o = cb[c][ci[c]];
                    cs[c] = o * (1 - damp) + cs[c] * damp;
                    cb[c][ci[c]] = x + cs[c] * fb;
                    ci[c] = (ci[c] + 1) % combs[c];
                    y += o;
                }
                for (int a = 0; a < alls.Length; a++)
                {
                    float bo = ab[a][ai[a]];
                    float v = -g * y + bo;
                    ab[a][ai[a]] = y + g * bo;
                    ai[a] = (ai[a] + 1) % alls[a];
                    y = v;
                }
                output[n] += y * wet;
            }
        }
    }

    /// <summary>
    /// Shuffles the lo-fi tracks: every track plays once before any repeats, and a new round never
    /// starts with the track that just played.
    /// </summary>
    public sealed class Jukebox
    {
        readonly Rng rng;
        readonly List<int> bag = new List<int>();
        int next = -1;

        public int Current { get; private set; } = -1;
        public string NowPlaying => Current >= 0 ? Lofi.Title(Current) : null;

        public Jukebox(ulong seed) { rng = new Rng(seed); }

        void Refill()
        {
            for (int i = 0; i < Lofi.TrackCount; i++) if (!bag.Contains(i)) bag.Add(i);
            for (int i = bag.Count - 1; i > 0; i--) { int j = rng.Range(0, i + 1); int tmp = bag[i]; bag[i] = bag[j]; bag[j] = tmp; }
            if (bag.Count > 1 && bag[0] == Current) { int tmp = bag[0]; bag[0] = bag[1]; bag[1] = tmp; }
        }

        /// <summary>The track that will play after this one (so it can be prepared in advance).</summary>
        public int Peek()
        {
            if (next < 0)
            {
                if (bag.Count == 0) Refill();
                next = bag[0];
                bag.RemoveAt(0);
            }
            return next;
        }

        /// <summary>Moves on to the next track and returns it.</summary>
        public int Next()
        {
            Current = Peek();
            next = -1;
            return Current;
        }
    }
}
