using System;
using System.IO;

namespace TickerTown.Headless
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : "art";
            if (mode == "sim")
            {
                bool ok = true;
                int n = args.Length > 1 ? int.Parse(args[1]) : 3;
                for (int i = 0; i < n; i++) ok &= SimYear.Run((ulong)(1000 + i * 7919), true);
                Console.WriteLine("Dialogue errors: " + World.DialogueErrors.Count);
                return ok ? 0 : 1;
            }
            if (mode == "autoplay")
            {
                bool ok = true;
                int n = args.Length > 1 ? int.Parse(args[1]) : 1;
                for (int i = 0; i < n; i++) ok &= Autoplay.Run((ulong)(500 + i * 104729), n == 1);
                return ok ? 0 : 1;
            }
            if (mode == "uiflow") return UiFlow.Run() ? 0 : 1;
            if (mode == "audio")
            {
                foreach (Sfx sfx in Enum.GetValues(typeof(Sfx)))
                {
                    var b = Synth.Make(sfx); float pk = 0; foreach (var v in b) pk = Math.Max(pk, Math.Abs(v));
                    Console.WriteLine($"{sfx,-8} {b.Length / (double)Synth.Rate:0.00}s peak {pk:0.00}");
                }
                var m = Lofi.Make(0); float mp = 0; double rms = 0; foreach (var v in m) { mp = Math.Max(mp, Math.Abs(v)); rms += v * v; }
                Console.WriteLine($"music    {Lofi.Title(0)}: {m.Length / (double)Synth.Rate:0.0}s peak {mp:0.00} rms {Math.Sqrt(rms / m.Length):0.000} (see the 'music' mode for all {Lofi.TrackCount})");
                return 0;
            }
            if (mode == "music")
            {
                string musicDir = args.Length > 1 ? args[1] : "out/music";
                System.IO.Directory.CreateDirectory(musicDir);
                for (int i = 0; i < Lofi.TrackCount; i++)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    var t = Lofi.Make(i);
                    double ms = sw.Elapsed.TotalMilliseconds, sum = 0, peak = 0;
                    foreach (var v in t) { sum += v * v; peak = Math.Max(peak, Math.Abs(v)); if (float.IsNaN(v)) throw new Exception("NaN in track " + i); }
                    WriteWav(System.IO.Path.Combine(musicDir, "lofi_" + i + ".wav"), t);
                    Console.WriteLine(i + "  " + Lofi.Title(i).PadRight(32) + (t.Length / (double)Synth.Rate).ToString("0.0").PadLeft(6) + " s   rendered in " + ms.ToString("0").PadLeft(5) + " ms   rms " + Math.Sqrt(sum / t.Length).ToString("0.000") + "  peak " + peak.ToString("0.000"));
                }
                return 0;
            }
            if (mode == "cat") { Screens.CatWatch(args.Length > 1 ? args[1] : "out/cat"); return 0; }
            if (mode == "portraits") { Screens.PortraitSheet(args[1], args.Length > 2 ? (Expr)Enum.Parse(typeof(Expr), args[2]) : Expr.Neutral); return 0; }
            if (mode == "faces") { Screens.FaceSheet(args[1], int.Parse(args[2]), int.Parse(args[3])); return 0; }
            if (mode == "figures") { Screens.FigureSheet(args.Length > 1 ? args[1] : "out/figures.png"); return 0; }
            if (mode == "stagebench") { Screens.StageBench(); return 0; }
            if (mode == "stage") { Screens.Stages(args.Length > 1 ? args[1] : "out/stage", args.Length > 2 ? args[2] : null); return 0; }
            if (mode == "screens") { Screens.Run(args.Length > 1 ? args[1] : "out"); return 0; }
            if (mode == "icon") { AppIcon.Write(args.Length > 1 ? args[1] : "out"); return 0; }
            string outDir = args.Length > 1 ? args[1] : "out";
            Directory.CreateDirectory(outDir);
            ArtSheet(Path.Combine(outDir, "artsheet.png"));
            return 0;
        }

        static void WriteWav(string path, float[] samples)
        {
            using (var fs = System.IO.File.Create(path))
            using (var w = new System.IO.BinaryWriter(fs))
            {
                int n = samples.Length;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(Synth.Rate); w.Write(Synth.Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
                foreach (var v in samples) w.Write((short)(Math.Max(-1f, Math.Min(1f, v)) * 32767));
            }
        }

        static void ArtSheet(string path)
        {
            var fb = new Framebuffer(480, 270);
            fb.Clear(Pal.Navy);
            var r = new Rng(42);
            for (int i = 0; i < 10; i++)
            {
                var l = Look.Random(r);
                int x = 4 + i * 47;
                fb.Fill(x, 4, 40, 40, l.Bg);
                fb.Draw(Portraits.Get(l, Expr.Neutral), x, 4);
                fb.Fill(x, 48, 40, 40, l.Bg);
                fb.Draw(Portraits.Get(l, (Expr)(1 + i % 5)), x, 48);
                var b = Figures.Get(l, 64, false, Figures.Idle);
                fb.Draw(b, x + 20 - b.W / 2, 92);
                fb.Draw(Bodies.Head(l), x + 14, 160);
            }
            Txt.Draw(fb, "The quick brown fox jumps over the lazy dog. 0123456789 $1,234.56 +2.4%", 4, 180, Pal.White);
            Txt.Draw(fb, "ABCDEFGHIJKLMNOPQRSTUVWXYZ abcdefghijklmnopqrstuvwxyz !?()[]:;'\"-+=/\\<>@#%&*", 4, 194, Pal.White);
            Txt.Draw(fb, "SMALL FONT: NMBS 48.20 +1.25% VOL 12.3K ▲ ▼", 4, 210, Pal.Lime, Fonts.Small);
            Txt.Draw(fb, "♥ ★ → ← ▲ ▼ • …", 4, 220, Pal.Gold);
            int ix = 4;
            foreach (var s in new[] { Icons.HeartFull, Icons.HeartHalf, Icons.HeartEmpty, Icons.Pause, Icons.Play, Icons.FF, Icons.FFF, Icons.Pin, Icons.Phone, Icons.Coin, Icons.Clock, Icons.Home, Icons.Back, Icons.Star, Icons.Lock, Icons.Chart, Icons.Briefcase, Icons.Person, Icons.Gift, Icons.Mail, Icons.Gear, Icons.Calendar, Icons.Check, Icons.Cross, Icons.Bell, Icons.Moon, Icons.Monitor, Icons.Building, Icons.News })
            {
                fb.Draw(s, ix, 240);
                ix += s.W + 4;
            }
            Png.Save(path, fb.Px, fb.W, fb.H, 3);
        }
    }
}
