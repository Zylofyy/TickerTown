using System;
using System.Collections.Generic;

namespace TickerTown
{
    public enum Sfx { Click, Buy, Sell, Coin, Error, Notify, Bell, Travel, Heart, Page, Blip, Open, Close, Fanfare, Meow }

    /// <summary>Tiny synth producing mono float samples for the sound effects (the music is in <see cref="Lofi"/>).</summary>
    public static class Synth
    {
        public const int Rate = 22050;

        static float Square(double ph, double duty = 0.5) => (ph - Math.Floor(ph)) < duty ? 0.5f : -0.5f;
        static float Tri(double ph) { double f = ph - Math.Floor(ph); return (float)(f < 0.5 ? 4 * f - 1 : 3 - 4 * f) * 0.5f; }
        static float Noise(Rng r) => (float)(r.Next() * 2 - 1) * 0.4f;

        static double NoteHz(int midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);

        delegate float Wave(double phase, double t);

        static float[] Tone(double dur, Func<double, double> freq, Wave wave, double attack = 0.005, double release = 0.05, float vol = 0.35f)
        {
            int n = (int)(dur * Rate);
            var buf = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                ph += freq(t) / Rate;
                double env = Math.Min(1, t / attack) * Math.Min(1, (dur - t) / release);
                buf[i] = (float)(wave(ph, t) * env) * vol;
            }
            return buf;
        }

        static float[] Seq(params float[][] parts)
        {
            int n = 0; foreach (var p in parts) n += p.Length;
            var b = new float[n]; int o = 0;
            foreach (var p in parts) { Array.Copy(p, 0, b, o, p.Length); o += p.Length; }
            return b;
        }

        public static float[] Make(Sfx s)
        {
            switch (s)
            {
                case Sfx.Click: return Tone(0.035, t => 1200, (p, t) => Square(p, 0.25), 0.001, 0.02, 0.18f);
                case Sfx.Blip: return Tone(0.03, t => 880, (p, t) => Square(p), 0.001, 0.02, 0.10f);
                case Sfx.Page: return Tone(0.06, t => 600 + t * 4000, (p, t) => Tri(p), 0.002, 0.03, 0.25f);
                case Sfx.Open: return Tone(0.09, t => 500 + t * 3000, (p, t) => Square(p, 0.25), 0.002, 0.04, 0.16f);
                case Sfx.Close: return Tone(0.09, t => 800 - t * 3000, (p, t) => Square(p, 0.25), 0.002, 0.04, 0.16f);
                case Sfx.Buy:
                    return Seq(Tone(0.06, t => NoteHz(72), (p, t) => Square(p, 0.25)), Tone(0.10, t => NoteHz(79), (p, t) => Square(p, 0.25), 0.002, 0.08));
                case Sfx.Sell:
                    return Seq(Tone(0.06, t => NoteHz(79), (p, t) => Square(p, 0.25)), Tone(0.10, t => NoteHz(72), (p, t) => Square(p, 0.25), 0.002, 0.08));
                case Sfx.Coin:
                    return Seq(Tone(0.05, t => NoteHz(83), (p, t) => Square(p)), Tone(0.18, t => NoteHz(88), (p, t) => Square(p), 0.002, 0.15, 0.3f));
                case Sfx.Meow:
                    // "mi-aow": a nasal glide up and back down, with a little vibrato
                    return Tone(0.42, t => 520 + 420 * Math.Pow(Math.Sin(Math.PI * Math.Min(1, t / 0.42)), 0.8) + 18 * Math.Sin(t * 70),
                        (p, t) => (float)(0.7 * Tri(p) + 0.3 * Square(p, 0.3)), 0.03, 0.12, 0.26f);
                case Sfx.Error: return Tone(0.18, t => 140, (p, t) => Square(p), 0.002, 0.05, 0.25f);
                case Sfx.Notify:
                    return Seq(Tone(0.07, t => NoteHz(76), (p, t) => Tri(p)), Tone(0.12, t => NoteHz(81), (p, t) => Tri(p), 0.002, 0.1, 0.4f));
                case Sfx.Heart:
                    return Seq(Tone(0.07, t => NoteHz(72), (p, t) => Tri(p)), Tone(0.07, t => NoteHz(76), (p, t) => Tri(p)), Tone(0.16, t => NoteHz(79), (p, t) => Tri(p), 0.002, 0.14, 0.4f));
                case Sfx.Bell:
                    {
                        int n = (int)(1.6 * Rate);
                        var b = new float[n];
                        for (int i = 0; i < n; i++)
                        {
                            double t = i / (double)Rate;
                            double env = Math.Exp(-t * 2.5);
                            double v = Math.Sin(2 * Math.PI * 660 * t) + 0.6 * Math.Sin(2 * Math.PI * 1320 * 1.01 * t) + 0.3 * Math.Sin(2 * Math.PI * 1980 * 0.99 * t);
                            b[i] = (float)(v * env * 0.22 * ((i / (Rate / 10)) % 2 == 0 ? 1 : 0.9));
                        }
                        return b;
                    }
                case Sfx.Travel:
                    {
                        var r = new Rng(7);
                        int n = (int)(0.5 * Rate);
                        var b = new float[n];
                        for (int i = 0; i < n; i++)
                        {
                            double t = i / (double)Rate;
                            b[i] = Noise(r) * (float)(Math.Sin(Math.PI * t / 0.5) * 0.35);
                        }
                        return b;
                    }
                case Sfx.Fanfare:
                    return Seq(Tone(0.12, t => NoteHz(72), (p, t) => Square(p, 0.25)), Tone(0.12, t => NoteHz(76), (p, t) => Square(p, 0.25)),
                        Tone(0.12, t => NoteHz(79), (p, t) => Square(p, 0.25)), Tone(0.4, t => NoteHz(84), (p, t) => Square(p, 0.25), 0.002, 0.3, 0.35f));
            }
            return new float[1];
        }

    }
}
