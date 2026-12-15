using System;
using System.Collections.Generic;
using System.Text;

namespace TickerTown
{
    public sealed class Glyph
    {
        public int W;
        public bool[] Bits; // W * font height
    }

    /// <summary>Variable-width bitmap font defined from string art.</summary>
    public sealed class BitmapFont
    {
        public readonly int Height;     // glyph cell height in pixels
        public readonly int LineHeight; // advance between lines
        public readonly int Spacing = 1;
        public readonly bool UpperOnly;
        readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();

        public BitmapFont(int height, int lineHeight, bool upperOnly)
        {
            Height = height; LineHeight = lineHeight; UpperOnly = upperOnly;
        }

        public void Add(char c, params string[] rows)
        {
            int w = 0;
            foreach (var r in rows) w = Math.Max(w, r.Length);
            var g = new Glyph { W = w, Bits = new bool[w * Height] };
            for (int y = 0; y < rows.Length && y < Height; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    g.Bits[y * w + x] = rows[y][x] == '#';
            glyphs[c] = g;
        }

        public void AddSpace(char c, int w) => glyphs[c] = new Glyph { W = w, Bits = new bool[w * Height] };

        public Glyph Get(char c)
        {
            if (UpperOnly) c = char.ToUpperInvariant(c);
            if (glyphs.TryGetValue(c, out var g)) return g;
            if (glyphs.TryGetValue(char.ToUpperInvariant(c), out g)) return g;
            return glyphs['?'];
        }

        public int Measure(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int w = 0, best = 0;
            foreach (char c in s)
            {
                if (c == '\n') { best = Math.Max(best, w - Spacing); w = 0; continue; }
                w += Get(c).W + Spacing;
            }
            return Math.Max(best, w - Spacing);
        }

        public int Draw(Framebuffer fb, string s, int x, int y, uint color, int scale = 1)
        {
            if (string.IsNullOrEmpty(s)) return x;
            int startX = x;
            foreach (char c in s)
            {
                if (c == '\n') { x = startX; y += LineHeight * scale; continue; }
                var g = Get(c);
                for (int gy = 0; gy < Height; gy++)
                    for (int gx = 0; gx < g.W; gx++)
                        if (g.Bits[gy * g.W + gx])
                        {
                            if (scale == 1) fb.Set(x + gx, y + gy, color);
                            else fb.Fill(x + gx * scale, y + gy * scale, scale, scale, color);
                        }
                x += (g.W + Spacing) * scale;
            }
            return x;
        }

        /// <summary>Word-wraps text to a pixel width, honouring explicit newlines.</summary>
        public List<string> Wrap(string text, int maxWidth)
        {
            var lines = new List<string>();
            if (text == null) return lines;
            foreach (var para in text.Split('\n'))
            {
                var words = para.Split(' ');
                var sb = new StringBuilder();
                foreach (var word in words)
                {
                    string trial = sb.Length == 0 ? word : sb + " " + word;
                    if (Measure(trial) <= maxWidth || sb.Length == 0)
                    {
                        sb.Clear(); sb.Append(trial);
                    }
                    else
                    {
                        lines.Add(sb.ToString());
                        sb.Clear(); sb.Append(word);
                    }
                }
                lines.Add(sb.ToString());
            }
            return lines;
        }
    }

    public static class Fonts
    {
        public static readonly BitmapFont Main = BuildMain();
        public static readonly BitmapFont Small = BuildSmall();

        static BitmapFont BuildMain()
        {
            // Cap height 7 (rows 0-6), descenders on rows 7-8.
            var f = new BitmapFont(9, 10, false);
            f.AddSpace(' ', 3);
            f.Add('A', ".##.", "#..#", "#..#", "####", "#..#", "#..#", "#..#");
            f.Add('B', "###.", "#..#", "#..#", "###.", "#..#", "#..#", "###.");
            f.Add('C', ".##.", "#..#", "#...", "#...", "#...", "#..#", ".##.");
            f.Add('D', "###.", "#..#", "#..#", "#..#", "#..#", "#..#", "###.");
            f.Add('E', "####", "#...", "#...", "###.", "#...", "#...", "####");
            f.Add('F', "####", "#...", "#...", "###.", "#...", "#...", "#...");
            f.Add('G', ".##.", "#..#", "#...", "#.##", "#..#", "#..#", ".###");
            f.Add('H', "#..#", "#..#", "#..#", "####", "#..#", "#..#", "#..#");
            f.Add('I', "###", ".#.", ".#.", ".#.", ".#.", ".#.", "###");
            f.Add('J', "..##", "...#", "...#", "...#", "#..#", "#..#", ".##.");
            f.Add('K', "#..#", "#..#", "#.#.", "##..", "#.#.", "#..#", "#..#");
            f.Add('L', "#...", "#...", "#...", "#...", "#...", "#...", "####");
            f.Add('M', "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#");
            f.Add('N', "#..#", "##.#", "##.#", "#.##", "#.##", "#..#", "#..#");
            f.Add('O', ".##.", "#..#", "#..#", "#..#", "#..#", "#..#", ".##.");
            f.Add('P', "###.", "#..#", "#..#", "###.", "#...", "#...", "#...");
            f.Add('Q', ".##.", "#..#", "#..#", "#..#", "#..#", "#.#.", ".#.#");
            f.Add('R', "###.", "#..#", "#..#", "###.", "#.#.", "#..#", "#..#");
            f.Add('S', ".###", "#...", "#...", ".##.", "...#", "...#", "###.");
            f.Add('T', "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#..");
            f.Add('U', "#..#", "#..#", "#..#", "#..#", "#..#", "#..#", ".##.");
            f.Add('V', "#...#", "#...#", "#...#", ".#.#.", ".#.#.", ".#.#.", "..#..");
            f.Add('W', "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#");
            f.Add('X', "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#");
            f.Add('Y', "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#..");
            f.Add('Z', "####", "...#", "..#.", "..#.", ".#..", "#...", "####");

            f.Add('a', "....", "....", ".##.", "...#", ".###", "#..#", ".###");
            f.Add('b', "#...", "#...", "###.", "#..#", "#..#", "#..#", "###.");
            f.Add('c', "...", "...", ".##", "#..", "#..", "#..", ".##");
            f.Add('d', "...#", "...#", ".###", "#..#", "#..#", "#..#", ".###");
            f.Add('e', "....", "....", ".##.", "#..#", "####", "#...", ".###");
            f.Add('f', ".##", "#..", "###", "#..", "#..", "#..", "#..");
            f.Add('g', "....", "....", ".###", "#..#", "#..#", "#..#", ".###", "...#", ".##.");
            f.Add('h', "#...", "#...", "###.", "#..#", "#..#", "#..#", "#..#");
            f.Add('i', "#", ".", "#", "#", "#", "#", "#");
            f.Add('j', "..#", "...", "..#", "..#", "..#", "..#", "..#", "#.#", ".#.");
            f.Add('k', "#...", "#...", "#..#", "#.#.", "##..", "#.#.", "#..#");
            f.Add('l', "#.", "#.", "#.", "#.", "#.", "#.", ".#");
            f.Add('m', ".....", ".....", "##.#.", "#.#.#", "#.#.#", "#.#.#", "#.#.#");
            f.Add('n', "....", "....", "###.", "#..#", "#..#", "#..#", "#..#");
            f.Add('o', "....", "....", ".##.", "#..#", "#..#", "#..#", ".##.");
            f.Add('p', "....", "....", "###.", "#..#", "#..#", "#..#", "###.", "#...", "#...");
            f.Add('q', "....", "....", ".###", "#..#", "#..#", "#..#", ".###", "...#", "...#");
            f.Add('r', "...", "...", "#.#", "##.", "#..", "#..", "#..");
            f.Add('s', "....", "....", ".###", "#...", ".##.", "...#", "###.");
            f.Add('t', ".#.", ".#.", "###", ".#.", ".#.", ".#.", "..#");
            f.Add('u', "....", "....", "#..#", "#..#", "#..#", "#..#", ".###");
            f.Add('v', ".....", ".....", "#...#", "#...#", ".#.#.", ".#.#.", "..#..");
            f.Add('w', ".....", ".....", "#...#", "#...#", "#.#.#", "#.#.#", ".#.#.");
            f.Add('x', ".....", ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#");
            f.Add('y', "....", "....", "#..#", "#..#", "#..#", "#..#", ".###", "...#", ".##.");
            f.Add('z', "....", "....", "####", "...#", "..#.", ".#..", "####");

            f.Add('0', ".##.", "#..#", "#.##", "##.#", "#..#", "#..#", ".##.");
            f.Add('1', "..#.", ".##.", "..#.", "..#.", "..#.", "..#.", ".###");
            f.Add('2', ".##.", "#..#", "...#", "..#.", ".#..", "#...", "####");
            f.Add('3', "###.", "...#", "...#", ".##.", "...#", "...#", "###.");
            f.Add('4', "#..#", "#..#", "#..#", "####", "...#", "...#", "...#");
            f.Add('5', "####", "#...", "###.", "...#", "...#", "#..#", ".##.");
            f.Add('6', ".##.", "#...", "#...", "###.", "#..#", "#..#", ".##.");
            f.Add('7', "####", "...#", "...#", "..#.", ".#..", ".#..", ".#..");
            f.Add('8', ".##.", "#..#", "#..#", ".##.", "#..#", "#..#", ".##.");
            f.Add('9', ".##.", "#..#", "#..#", ".###", "...#", "...#", ".##.");

            f.Add('!', "#", "#", "#", "#", "#", ".", "#");
            f.Add('"', "#.#", "#.#");
            f.Add('#', ".....", ".#.#.", "#####", ".#.#.", "#####", ".#.#.");
            f.Add('$', "..#..", ".####", "#.#..", ".###.", "..#.#", "####.", "..#..");
            f.Add('%', ".....", "##..#", "##.#.", "..#..", ".#.##", "#..##");
            f.Add('&', ".#..", "#.#.", ".#..", "#.#.", "#..#", "#.#.", ".#.#");
            f.Add('\'', "#", "#");
            f.Add('(', ".#", "#.", "#.", "#.", "#.", "#.", ".#");
            f.Add(')', "#.", ".#", ".#", ".#", ".#", ".#", "#.");
            f.Add('*', "...", "#.#", ".#.", "#.#");
            f.Add('+', "...", "...", ".#.", "###", ".#.");
            f.Add(',', "..", "..", "..", "..", "..", "..", ".#", "#.");
            f.Add('-', "...", "...", "...", "###");
            f.Add('.', ".", ".", ".", ".", ".", ".", "#");
            f.Add('/', "...#", "...#", "..#.", ".#..", ".#..", "#...", "#...");
            f.Add(':', ".", ".", "#", ".", ".", "#");
            f.Add(';', "..", "..", ".#", "..", "..", ".#", "#.");
            f.Add('<', "...", "..#", ".#.", "#..", ".#.", "..#");
            f.Add('=', "...", "...", "###", "...", "###");
            f.Add('>', "...", "#..", ".#.", "..#", ".#.", "#..");
            f.Add('?', ".##.", "#..#", "...#", "..#.", ".#..", "....", ".#..");
            f.Add('@', ".###.", "#...#", "#.###", "#.#.#", "#.##.", "#....", ".###.");
            f.Add('[', "##", "#.", "#.", "#.", "#.", "#.", "##");
            f.Add('\\', "#...", "#...", ".#..", ".#..", "..#.", "..#.", "...#");
            f.Add(']', "##", ".#", ".#", ".#", ".#", ".#", "##");
            f.Add('^', ".#.", "#.#");
            f.Add('_', "....", "....", "....", "....", "....", "....", "....", "####");
            f.Add('`', "#.", ".#");
            f.Add('|', "#", "#", "#", "#", "#", "#", "#");
            f.Add('~', "....", "....", "....", ".#.#", "#.#.");
            f.Add('{', ".#", "#.", "#.", "##", "#.", "#.", ".#");
            f.Add('}', "#.", ".#", ".#", "##", ".#", ".#", "#.");
            // Special symbols
            f.Add('▲', ".....", ".....", ".....", "..#..", ".###.", "#####"); // ▲
            f.Add('▼', ".....", ".....", ".....", "#####", ".###.", "..#.."); // ▼
            f.Add('♥', ".....", ".#.#.", "#####", "#####", ".###.", "..#.."); // ♥
            f.Add('•', "..", "..", "..", "##", "##");                         // •
            f.Add('…', ".....", ".....", ".....", ".....", ".....", ".....", "#.#.#"); // …
            f.Add('★', ".....", "..#..", "..#..", "#####", ".###.", ".#.#.", "#...#"); // ★
            f.Add('→', ".....", ".....", "...#.", "#####", "...#."); // →
            f.Add('←', ".....", ".....", ".#...", "#####", ".#..."); // ←
            f.Add('♪', "..##.", "..#.#", "..#..", "..#..", ".##..", "###..", ".#..."); // ♪
            return f;
        }

        static BitmapFont BuildSmall()
        {
            var f = new BitmapFont(5, 6, true);
            f.AddSpace(' ', 2);
            f.Add('0', "###", "#.#", "#.#", "#.#", "###");
            f.Add('1', ".#.", "##.", ".#.", ".#.", "###");
            f.Add('2', "###", "..#", "###", "#..", "###");
            f.Add('3', "###", "..#", ".##", "..#", "###");
            f.Add('4', "#.#", "#.#", "###", "..#", "..#");
            f.Add('5', "###", "#..", "###", "..#", "###");
            f.Add('6', "###", "#..", "###", "#.#", "###");
            f.Add('7', "###", "..#", "..#", ".#.", ".#.");
            f.Add('8', "###", "#.#", "###", "#.#", "###");
            f.Add('9', "###", "#.#", "###", "..#", "###");
            f.Add('A', ".#.", "#.#", "###", "#.#", "#.#");
            f.Add('B', "##.", "#.#", "##.", "#.#", "##.");
            f.Add('C', ".##", "#..", "#..", "#..", ".##");
            f.Add('D', "##.", "#.#", "#.#", "#.#", "##.");
            f.Add('E', "###", "#..", "##.", "#..", "###");
            f.Add('F', "###", "#..", "##.", "#..", "#..");
            f.Add('G', ".##", "#..", "#.#", "#.#", ".##");
            f.Add('H', "#.#", "#.#", "###", "#.#", "#.#");
            f.Add('I', "###", ".#.", ".#.", ".#.", "###");
            f.Add('J', "..#", "..#", "..#", "#.#", ".#.");
            f.Add('K', "#.#", "#.#", "##.", "#.#", "#.#");
            f.Add('L', "#..", "#..", "#..", "#..", "###");
            f.Add('M', "#...#", "##.##", "#.#.#", "#...#", "#...#");
            f.Add('N', "#..#", "##.#", "#.##", "#..#", "#..#");
            f.Add('O', ".#.", "#.#", "#.#", "#.#", ".#.");
            f.Add('P', "##.", "#.#", "##.", "#..", "#..");
            f.Add('Q', ".#.", "#.#", "#.#", "##.", ".##");
            f.Add('R', "##.", "#.#", "##.", "#.#", "#.#");
            f.Add('S', ".##", "#..", ".#.", "..#", "##.");
            f.Add('T', "###", ".#.", ".#.", ".#.", ".#.");
            f.Add('U', "#.#", "#.#", "#.#", "#.#", "###");
            f.Add('V', "#.#", "#.#", "#.#", ".#.", ".#.");
            f.Add('W', "#...#", "#...#", "#.#.#", "##.##", "#...#");
            f.Add('X', "#.#", "#.#", ".#.", "#.#", "#.#");
            f.Add('Y', "#.#", "#.#", ".#.", ".#.", ".#.");
            f.Add('Z', "###", "..#", ".#.", "#..", "###");
            f.Add('.', ".", ".", ".", ".", "#");
            f.Add(',', ".", ".", ".", "#", "#");
            f.Add('%', "#.#", "..#", ".#.", "#..", "#.#");
            f.Add('$', ".##", "##.", ".#.", ".##", "##.");
            f.Add('+', "...", ".#.", "###", ".#.");
            f.Add('-', "...", "...", "###");
            f.Add('/', "..#", "..#", ".#.", "#..", "#..");
            f.Add(':', ".", "#", ".", "#");
            f.Add('(', ".#", "#.", "#.", "#.", ".#");
            f.Add(')', "#.", ".#", ".#", ".#", "#.");
            f.Add('?', "##.", "..#", ".#.", "...", ".#.");
            f.Add('!', "#", "#", "#", ".", "#");
            f.Add('\'', "#", "#");
            f.Add('&', ".#.", "#.#", ".#.", "#.#", ".##");
            f.Add('#', "#.#", "###", "#.#", "###", "#.#");
            f.Add('x', "...", "#.#", ".#.", "#.#");
            f.Add('…', "...", "...", "...", "...", "#.#");
            f.Add('~', "....", "....", ".#.#", "#.#.");
            f.Add('<', "..#", ".#.", "#..", ".#.", "..#");
            f.Add('>', "#..", ".#.", "..#", ".#.", "#..");
            f.Add('=', "...", "###", "...", "###");
            f.Add('"', "#.#", "#.#");
            f.Add('*', "#.#", ".#.", "#.#");
            f.Add('_', "...", "...", "...", "...", "###");
            f.Add('▲', "...", ".#.", "###");
            f.Add('▼', "...", "###", ".#.");
            f.Add('♥', "...", "#.#", "###", ".#.");
            f.Add('♪', ".##", ".#.", ".#.", "##.", "##.");
            return f;
        }
    }

    /// <summary>Text drawing helpers with alignment and drop shadow.</summary>
    public static class Txt
    {
        public static int Draw(Framebuffer fb, string s, int x, int y, uint c, BitmapFont font = null, int scale = 1)
            => (font ?? Fonts.Main).Draw(fb, s, x, y, c, scale);

        public static void Shadow(Framebuffer fb, string s, int x, int y, uint c, uint shadow, BitmapFont font = null, int scale = 1)
        {
            font = font ?? Fonts.Main;
            font.Draw(fb, s, x + scale, y + scale, shadow, scale);
            font.Draw(fb, s, x, y, c, scale);
        }

        public static void Outlined(Framebuffer fb, string s, int x, int y, uint c, uint outline, BitmapFont font = null, int scale = 1)
        {
            font = font ?? Fonts.Main;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (dx != 0 || dy != 0) font.Draw(fb, s, x + dx * scale, y + dy * scale, outline, scale);
            font.Draw(fb, s, x, y, c, scale);
        }

        public static void Center(Framebuffer fb, string s, int cx, int y, uint c, BitmapFont font = null, int scale = 1)
        {
            font = font ?? Fonts.Main;
            font.Draw(fb, s, cx - font.Measure(s) * scale / 2, y, c, scale);
        }

        public static void Right(Framebuffer fb, string s, int rx, int y, uint c, BitmapFont font = null, int scale = 1)
        {
            font = font ?? Fonts.Main;
            font.Draw(fb, s, rx - font.Measure(s) * scale, y, c, scale);
        }

        public static int Width(string s, BitmapFont font = null) => (font ?? Fonts.Main).Measure(s);

        /// <summary>Draws wrapped text and returns the height used.</summary>
        public static int Wrapped(Framebuffer fb, string s, int x, int y, int w, uint c, BitmapFont font = null, int maxLines = 999)
        {
            font = font ?? Fonts.Main;
            var lines = font.Wrap(s, w);
            int n = Math.Min(lines.Count, maxLines);
            for (int i = 0; i < n; i++) font.Draw(fb, lines[i], x, y + i * font.LineHeight, c);
            return n * font.LineHeight;
        }

        /// <summary>Truncates with an ellipsis to fit a width.</summary>
        public static string Fit(string s, int w, BitmapFont font = null)
        {
            font = font ?? Fonts.Main;
            if (font.Measure(s) <= w) return s;
            while (s.Length > 1 && font.Measure(s + "…") > w) s = s.Substring(0, s.Length - 1);
            return s + "…";
        }
    }
}
