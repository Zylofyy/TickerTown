using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Deterministic xorshift64* RNG whose state can be saved.</summary>
    public sealed class Rng
    {
        public ulong State;
        // Box-Muller produces normals in pairs; the cached second one is part of the state (saved with the game).
        public double Spare; public bool HasSpare;

        public Rng(ulong seed) { State = seed == 0 ? 0x9E3779B97F4A7C15UL : seed; }

        public ulong NextU64()
        {
            ulong x = State;
            x ^= x >> 12; x ^= x << 25; x ^= x >> 27;
            State = x;
            return x * 0x2545F4914F6CDD1DUL;
        }

        /// <summary>Uniform double in [0,1).</summary>
        public double Next() => (NextU64() >> 11) * (1.0 / 9007199254740992.0);
        public float NextF() => (float)Next();
        public int Range(int min, int maxExclusive) => maxExclusive <= min ? min : min + (int)(Next() * (maxExclusive - min));
        public double Range(double min, double max) => min + Next() * (max - min);
        public bool Chance(double p) => Next() < p;

        /// <summary>Standard normal via Box-Muller.</summary>
        public double Gauss()
        {
            if (HasSpare) { HasSpare = false; return Spare; }
            double u, v, s;
            do { u = Next() * 2 - 1; v = Next() * 2 - 1; s = u * u + v * v; } while (s >= 1 || s == 0);
            double m = Math.Sqrt(-2.0 * Math.Log(s) / s);
            Spare = v * m; HasSpare = true;
            return u * m;
        }

        public T Pick<T>(IList<T> list) => list[Range(0, list.Count)];

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Range(0, i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        /// <summary>Stable 64-bit hash of a string (FNV-1a), handy for deterministic per-id seeds.</summary>
        public static ulong Hash(string s)
        {
            ulong h = 14695981039346656037UL;
            foreach (char c in s) { h ^= c; h *= 1099511628211UL; }
            return h;
        }
    }
}
