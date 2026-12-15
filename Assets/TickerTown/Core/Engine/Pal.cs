using System;

namespace TickerTown
{
    /// <summary>
    /// Fixed 32-colour palette (ENDESGA 32) plus colour helpers.
    /// Colours are packed RGBA32 little-endian: R | G&lt;&lt;8 | B&lt;&lt;16 | A&lt;&lt;24,
    /// which matches Unity's TextureFormat.RGBA32 byte order.
    /// </summary>
    public static class Pal
    {
        public const uint Clear = 0;

        public static uint Rgb(int r, int g, int b) => (uint)(r | (g << 8) | (b << 16) | (255 << 24));
        public static uint Hex(int hex) => Rgb((hex >> 16) & 255, (hex >> 8) & 255, hex & 255);

        public static readonly uint Ink = Hex(0x181425);
        public static readonly uint Navy = Hex(0x262b44);
        public static readonly uint Slate = Hex(0x3a4466);
        public static readonly uint Steel = Hex(0x5a6988);
        public static readonly uint Gray = Hex(0x8b9bb4);
        public static readonly uint Silver = Hex(0xc0cbdc);
        public static readonly uint White = Hex(0xffffff);
        public static readonly uint Red = Hex(0xe43b44);
        public static readonly uint DarkRed = Hex(0xa22633);
        public static readonly uint Orange = Hex(0xf77622);
        public static readonly uint Gold = Hex(0xfeae34);
        public static readonly uint Yellow = Hex(0xfee761);
        public static readonly uint Lime = Hex(0x63c74d);
        public static readonly uint Green = Hex(0x3e8948);
        public static readonly uint Forest = Hex(0x265c42);
        public static readonly uint Teal = Hex(0x193c3e);
        public static readonly uint Blue = Hex(0x0099db);
        public static readonly uint DeepBlue = Hex(0x124e89);
        public static readonly uint Cyan = Hex(0x2ce8f5);
        public static readonly uint Beige = Hex(0xead4aa);
        public static readonly uint Tan = Hex(0xe4a672);
        public static readonly uint Brown = Hex(0xb86f50);
        public static readonly uint DarkBrown = Hex(0x733e39);
        public static readonly uint Umber = Hex(0x3e2731);
        public static readonly uint Copper = Hex(0xd77643);
        public static readonly uint Rust = Hex(0xbe4a2f);
        public static readonly uint Skin = Hex(0xe8b796);
        public static readonly uint SkinShade = Hex(0xc28569);
        public static readonly uint Plum = Hex(0x68386c);
        public static readonly uint Pink = Hex(0xb55088);
        public static readonly uint Salmon = Hex(0xf6757a);
        public static readonly uint Magenta = Hex(0xff0044);

        // UI semantic colours
        public static uint Up => Lime;
        public static uint Down => Red;
        public static uint Text => White;
        public static uint TextDim => Gray;
        public static uint Panel => Navy;
        public static uint PanelDark => Ink;
        public static uint Accent => Gold;

        /// <summary>Maps a sprite-art character to a palette colour. Digits are recolour slots and return Clear here.</summary>
        public static uint FromChar(char c)
        {
            switch (c)
            {
                case 'k': return Ink;
                case 'K': return Navy;
                case 'n': return Slate;
                case 'G': return Steel;
                case 'g': return Gray;
                case 'W': return Silver;
                case 'w': return White;
                case 'r': return Red;
                case 'R': return DarkRed;
                case 'o': return Orange;
                case 'Y': return Gold;
                case 'y': return Yellow;
                case 'l': return Lime;
                case 'L': return Green;
                case 'd': return Forest;
                case 'D': return Teal;
                case 'b': return Blue;
                case 'B': return DeepBlue;
                case 'c': return Cyan;
                case 'u': return Beige;
                case 't': return Tan;
                case 'h': return Brown;
                case 'H': return DarkBrown;
                case 'x': return Umber;
                case 'q': return Copper;
                case 'Q': return Rust;
                case 's': return Skin;
                case 'S': return SkinShade;
                case 'p': return Plum;
                case 'P': return Pink;
                case 'm': return Salmon;
                case 'M': return Magenta;
                default: return Clear;
            }
        }

        public static int R(uint c) => (int)(c & 255);
        public static int G(uint c) => (int)((c >> 8) & 255);
        public static int B(uint c) => (int)((c >> 16) & 255);
        public static int A(uint c) => (int)(c >> 24);

        public static uint Mix(uint a, uint b, float t)
        {
            if (t <= 0) return a;
            if (t >= 1) return b;
            int r = (int)(R(a) + (R(b) - R(a)) * t);
            int g = (int)(G(a) + (G(b) - G(a)) * t);
            int bl = (int)(B(a) + (B(b) - B(a)) * t);
            return Rgb(r, g, bl);
        }

        public static uint Scale(uint c, float f)
        {
            return Rgb(Math.Min(255, (int)(R(c) * f)), Math.Min(255, (int)(G(c) * f)), Math.Min(255, (int)(B(c) * f)));
        }

        public static uint Multiply(uint c, float r, float g, float b)
        {
            return Rgb(Math.Min(255, (int)(R(c) * r)), Math.Min(255, (int)(G(c) * g)), Math.Min(255, (int)(B(c) * b)));
        }
    }
}
