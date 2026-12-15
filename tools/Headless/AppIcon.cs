using System;
using System.IO;

namespace TickerTown.Headless
{
    /// <summary>Draws the launcher icon from the game's own palette and pixel art (48x48 base, written at Android densities).</summary>
    public static class AppIcon
    {
        public static void Write(string resDir)
        {
            const int S = 48;
            var fb = new Framebuffer(S, S);
            fb.Clear(0); // transparent
            // rounded tile
            Paint.Grad(fb, 2, 2, S - 4, S - 4, Pal.DeepBlue, Pal.Plum);
            uint clear = 0;
            foreach (var (cx, cy) in new[] { (2, 2), (S - 3, 2), (2, S - 3), (S - 3, S - 3) })
                for (int d = 0; d < 3; d++) { fb.Set(cx + (cx < S / 2 ? d : -d), cy, clear); fb.Set(cx, cy + (cy < S / 2 ? d : -d), clear); }
            // skyline
            int[] bx = { 4, 10, 15, 22, 28, 34, 39 }, bh = { 9, 14, 7, 12, 16, 8, 11 }, bw = { 6, 5, 7, 6, 6, 5, 5 };
            for (int i = 0; i < bx.Length; i++)
            {
                fb.Fill(bx[i], S - 3 - bh[i], bw[i], bh[i], Pal.Navy);
                for (int wy = S - bh[i]; wy < S - 5; wy += 3) for (int wx = bx[i] + 1; wx < bx[i] + bw[i] - 1; wx += 2) if (((wx + wy) & 3) != 0) fb.Set(wx, wy, Pal.Gold);
            }
            // rising chart line, 2px thick, with a glow
            int[] pts = { 32, 30, 33, 26, 28, 22, 24, 17, 19, 13, 9 };
            for (int i = 0; i < pts.Length - 1; i++)
            {
                int x0 = 5 + i * 3 + i / 2, x1 = 5 + (i + 1) * 3 + (i + 1) / 2;
                for (int o = -1; o <= 2; o++) fb.Line(x0, pts[i] + o, x1, pts[i + 1] + o, o == -1 || o == 2 ? Pal.Forest : Pal.Lime);
            }
            // arrow head
            int ax = 5 + 10 * 3 + 5, ay = 9;
            for (int k = 0; k < 6; k++) { fb.HLine(ax - k + 1, ay - 3 + k, 1 + k, Pal.Lime); fb.VLine(ax + 1, ay - 3 + k, 1, Pal.Lime); }
            // coin
            fb.DrawScaled(Icons.Coin, 6, 6, 2);
            Directory.CreateDirectory(resDir);
            string[] dens = { "mdpi", "hdpi", "xhdpi", "xxhdpi", "xxxhdpi" };
            int[] mult2 = { 2, 3, 4, 6, 8 }; // size = 48 * mult2 / 2
            for (int i = 0; i < dens.Length; i++)
            {
                string d = Path.Combine(resDir, "mipmap-" + dens[i]);
                Directory.CreateDirectory(d);
                int size = S * mult2[i] / 2;
                var big = new uint[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) big[y * size + x] = fb.Px[(y * S / size) * S + x * S / size];
                Png.Save(Path.Combine(d, "ic_launcher.png"), big, size, size, 1);
            }
            Png.Save(Path.Combine(resDir, "icon_preview.png"), fb.Px, S, S, 8);
            Console.WriteLine("Icons written to " + resDir);
        }
    }
}
