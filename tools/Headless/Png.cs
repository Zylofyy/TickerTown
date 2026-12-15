using System;
using System.IO;
using System.IO.Compression;

namespace TickerTown.Headless
{
    /// <summary>Minimal PNG encoder for RGBA32 framebuffers.</summary>
    public static class Png
    {
        static readonly uint[] crcTable = MakeCrcTable();

        static uint[] MakeCrcTable()
        {
            var t = new uint[256];
            for (uint n = 0; n < 256; n++)
            {
                uint c = n;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                t[n] = c;
            }
            return t;
        }

        static uint Crc(byte[] type, byte[] data)
        {
            uint c = 0xFFFFFFFF;
            foreach (var b in type) c = crcTable[(c ^ b) & 0xFF] ^ (c >> 8);
            foreach (var b in data) c = crcTable[(c ^ b) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFF;
        }

        static void WriteBE(Stream s, uint v)
        {
            s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v);
        }

        static void Chunk(Stream s, string type, byte[] data)
        {
            var t = System.Text.Encoding.ASCII.GetBytes(type);
            WriteBE(s, (uint)data.Length);
            s.Write(t, 0, 4);
            s.Write(data, 0, data.Length);
            WriteBE(s, Crc(t, data));
        }

        public static void Save(string path, uint[] px, int w, int h, int scale = 1)
        {
            int sw = w * scale, sh = h * scale;
            var raw = new byte[(sw * 4 + 1) * sh];
            int o = 0;
            for (int y = 0; y < sh; y++)
            {
                raw[o++] = 0;
                for (int x = 0; x < sw; x++)
                {
                    uint c = px[(y / scale) * w + (x / scale)];
                    raw[o++] = (byte)(c & 255);
                    raw[o++] = (byte)((c >> 8) & 255);
                    raw[o++] = (byte)((c >> 16) & 255);
                    raw[o++] = (byte)(c >> 24);
                }
            }
            byte[] comp;
            using (var ms = new MemoryStream())
            {
                using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) z.Write(raw, 0, raw.Length);
                comp = ms.ToArray();
            }
            using (var f = File.Create(path))
            {
                f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
                var ihdr = new byte[13];
                ihdr[0] = (byte)(sw >> 24); ihdr[1] = (byte)(sw >> 16); ihdr[2] = (byte)(sw >> 8); ihdr[3] = (byte)sw;
                ihdr[4] = (byte)(sh >> 24); ihdr[5] = (byte)(sh >> 16); ihdr[6] = (byte)(sh >> 8); ihdr[7] = (byte)sh;
                ihdr[8] = 8; ihdr[9] = 6; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
                Chunk(f, "IHDR", ihdr);
                Chunk(f, "IDAT", comp);
                Chunk(f, "IEND", new byte[0]);
            }
        }
    }
}
