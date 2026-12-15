using System;
using System.Collections.Generic;
using Xunit;

namespace TickerTown.Tests
{
    public class AudioTests
    {
        [Fact]
        public void TheShufflePlaysEveryTrackBeforeRepeatingAndNeverTheSameTwiceInARow()
        {
            var j = new Jukebox(123);
            var first = new HashSet<int>();
            for (int i = 0; i < Lofi.TrackCount; i++) first.Add(j.Next());
            Assert.Equal(Lofi.TrackCount, first.Count);
            int last = j.Current;
            for (int i = 0; i < 200; i++)
            {
                int peek = j.Peek();
                int n = j.Next();
                Assert.Equal(peek, n);
                Assert.NotEqual(last, n);
                last = n;
            }
        }

        [Fact]
        public void TenDistinctlyNamedTracks()
        {
            var titles = new HashSet<string>();
            for (int i = 0; i < Lofi.TrackCount; i++) titles.Add(Lofi.Title(i));
            Assert.Equal(10, titles.Count);
        }

        [Fact]
        public void EveryTrackIsTwoMinutesOfCleanEvenlyLevelledAudio()
        {
            for (int i = 0; i < Lofi.TrackCount; i++)
            {
                var t = Lofi.Make(i);
                double secs = t.Length / (double)Synth.Rate, sum = 0, peak = 0;
                foreach (var v in t) { Assert.False(float.IsNaN(v) || float.IsInfinity(v)); sum += v * v; peak = Math.Max(peak, Math.Abs(v)); }
                double rms = Math.Sqrt(sum / t.Length);
                Assert.Equal(Lofi.Seconds * Synth.Rate, t.Length);
                Assert.Equal(120.0, secs, 6);
                Assert.InRange(peak, 0.3, 0.95);
                Assert.InRange(rms, 0.1, 0.2);
                Assert.True(Math.Abs(t[0]) < 0.01 && Math.Abs(t[t.Length - 1]) < 0.01, Lofi.Title(i) + " should fade in and out");
            }
        }

        [Fact]
        public void TracksAreDeterministic()
        {
            var a = Lofi.Make(3);
            var b = Lofi.Make(3);
            Assert.Equal(a.Length, b.Length);
            for (int i = 0; i < a.Length; i += 997) Assert.Equal(a[i], b[i]);
        }
    }
}
