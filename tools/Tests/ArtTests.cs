using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Xunit;

namespace TickerTown.Tests
{
    public class ArtTests
    {
        // ------------------------------------------------------------ PNG decoding

        static byte[] Chunk(string type, byte[] body)
        {
            var ms = new MemoryStream();
            void U32(uint v) { ms.WriteByte((byte)(v >> 24)); ms.WriteByte((byte)(v >> 16)); ms.WriteByte((byte)(v >> 8)); ms.WriteByte((byte)v); }
            U32((uint)body.Length);
            var tb = System.Text.Encoding.ASCII.GetBytes(type);
            ms.Write(tb, 0, 4); ms.Write(body, 0, body.Length);
            uint crc = 0xFFFFFFFF;
            foreach (byte b in Concat(tb, body)) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1; }
            U32(~crc);
            return ms.ToArray();
        }

        static byte[] Concat(byte[] a, byte[] b) { var o = new byte[a.Length + b.Length]; a.CopyTo(o, 0); b.CopyTo(o, a.Length); return o; }

        static int Paeth(int a, int b, int c) { int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c); return pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }

        /// <summary>Encodes raw scanlines, cycling through all five filter types row by row.</summary>
        static byte[] EncodePng(int w, int h, int colorType, byte[] raw, int bpp, byte[] plte = null, byte[] trns = null)
        {
            int stride = w * bpp;
            var filtered = new MemoryStream();
            for (int y = 0; y < h; y++)
            {
                int f = y % 5;
                filtered.WriteByte((byte)f);
                for (int i = 0; i < stride; i++)
                {
                    int x = raw[y * stride + i], a = i >= bpp ? raw[y * stride + i - bpp] : 0;
                    int b = y > 0 ? raw[(y - 1) * stride + i] : 0, c = y > 0 && i >= bpp ? raw[(y - 1) * stride + i - bpp] : 0;
                    int v = f == 0 ? x : f == 1 ? x - a : f == 2 ? x - b : f == 3 ? x - ((a + b) >> 1) : x - Paeth(a, b, c);
                    filtered.WriteByte((byte)v);
                }
            }
            var z = new MemoryStream();
            using (var zs = new ZLibStream(z, CompressionLevel.Optimal, true)) filtered.WriteTo(zs);
            var ihdr = new byte[13];
            ihdr[0] = (byte)(w >> 24); ihdr[1] = (byte)(w >> 16); ihdr[2] = (byte)(w >> 8); ihdr[3] = (byte)w;
            ihdr[4] = (byte)(h >> 24); ihdr[5] = (byte)(h >> 16); ihdr[6] = (byte)(h >> 8); ihdr[7] = (byte)h;
            ihdr[8] = 8; ihdr[9] = (byte)colorType;
            var png = new MemoryStream();
            png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            void Put(byte[] c) => png.Write(c, 0, c.Length);
            Put(Chunk("IHDR", ihdr));
            if (plte != null) Put(Chunk("PLTE", plte));
            if (trns != null) Put(Chunk("tRNS", trns));
            Put(Chunk("IDAT", z.ToArray()));
            Put(Chunk("IEND", new byte[0]));
            return png.ToArray();
        }

        [Fact]
        public void DecodesRgbaWithEveryFilter()
        {
            int w = 7, h = 10;
            var raw = new byte[w * h * 4];
            var rnd = new Random(3);
            rnd.NextBytes(raw);
            var s = PngDecoder.Decode(EncodePng(w, h, 6, raw, 4));
            Assert.Equal(w, s.W); Assert.Equal(h, s.H);
            for (int i = 0; i < w * h; i++)
            {
                uint px = s.Px[i];
                Assert.Equal(raw[i * 4], (byte)(px & 255));
                Assert.Equal(raw[i * 4 + 1], (byte)((px >> 8) & 255));
                Assert.Equal(raw[i * 4 + 2], (byte)((px >> 16) & 255));
                Assert.Equal(raw[i * 4 + 3], (byte)(px >> 24));
            }
        }

        [Fact]
        public void DecodesIndexedWithTransparency()
        {
            int w = 9, h = 6;
            var plte = new byte[] { 255, 0, 0, 0, 255, 0, 0, 0, 255 };
            var trns = new byte[] { 255, 128, 0 };
            var raw = new byte[w * h];
            for (int i = 0; i < raw.Length; i++) raw[i] = (byte)(i % 3);
            var s = PngDecoder.Decode(EncodePng(w, h, 3, raw, 1, plte, trns));
            for (int i = 0; i < raw.Length; i++)
            {
                uint px = s.Px[i];
                int k = raw[i];
                if (trns[k] == 0) { Assert.Equal(0u, px); continue; }   // fully transparent pixels are normalised to 0
                Assert.Equal(plte[k * 3], (byte)(px & 255));
                Assert.Equal(plte[k * 3 + 1], (byte)((px >> 8) & 255));
                Assert.Equal(plte[k * 3 + 2], (byte)((px >> 16) & 255));
                Assert.Equal(trns[k], (byte)(px >> 24));
            }
        }

        // ------------------------------------------------------------ bundled location art

        static string ArtDir()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets/TickerTown/Resources/TTArt"))) d = d.Parent;
            Assert.True(d != null, "Assets/TickerTown/Resources/TTArt not found");
            return Path.Combine(d.FullName, "Assets/TickerTown/Resources/TTArt");
        }

        static byte[] LoadArt(string name)
        {
            string p = Path.Combine(ArtDir(), name + ".bytes");
            return File.Exists(p) ? File.ReadAllBytes(p) : null;
        }

        sealed class ArtPlatform : IPlatform
        {
            public string Load(string key) => null;
            public void Save(string key, string data) { }
            public void Delete(string key) { }
            public void PlaySfx(Sfx s) { }
            public void SetMusic(bool on) { }
            public void NextTrack() { }
            public string NowPlaying => null;
            public void Quit() { }
            public byte[] LoadAsset(string name) => LoadArt(name);
        }

        public static IEnumerable<object[]> RoomIds()
        {
            foreach (var id in new[] { "home0", "home1", "home2", "cafe", "exchange", "tower", "bar", "park", "bank", "hall", "office1", "office2" })
                yield return new object[] { id };
        }

        [Theory]
        [MemberData(nameof(RoomIds))]
        public void EveryRoomHasCompleteArt(string id)
        {
            ArtStore.Loader = LoadArt;
            ArtStore.Reset();
            var room = Stage.Room(id);
            Assert.NotNull(room);
            foreach (var tod in Stage.Tods)
            {
                var img = ArtStore.Get(id + "_" + tod);
                Assert.NotNull(img);
                Assert.Equal(Backgrounds.W, img.W);
                Assert.Equal(Backgrounds.H, img.H);
                foreach (var p in room.Props) Assert.NotNull(ArtStore.Get(id + "_" + tod + "_" + p.Name));
                foreach (var b in room.Backdrops) Assert.NotNull(ArtStore.Get(b.Layer + "_" + tod));
            }
            foreach (var a in room.Anims) Assert.NotNull(ArtStore.Get("a_" + a.Name));
            foreach (var m in room.Movers) Assert.NotNull(ArtStore.Get("a_" + m.Name));
            if (room.Backdrops.Count > 0) Assert.True(room.HasHole, id + " shows a backdrop but has no window");
            if (!id.StartsWith("home"))
            {
                int open = room.Spots.FindAll(s => s.Who == null || s.Who.Length == 0).Count;
                Assert.True(open >= LocationScene.PageSize, id + " needs a spot for every person on a page");
            }
            else Assert.Equal(4, room.Monitors.Count);
        }

        [Fact]
        public void LiveDetailsHaveTheirAnchors()
        {
            ArtStore.Loader = LoadArt;
            ArtStore.Reset();
            Assert.True(Stage.Room("exchange").Anchors.ContainsKey("ticker"));
            Assert.True(Stage.Room("bar").Anchors.ContainsKey("tv"));
            Assert.True(Stage.Room("hall").Anchors.ContainsKey("banner"));
            Assert.True(Stage.Room("office1").Anchors.ContainsKey("sign"));
            Assert.True(Stage.Room("office2").Anchors.ContainsKey("sign"));
            foreach (var id in new[] { "cafe", "exchange", "bank" }) Assert.True(Stage.Room(id).Anchors.ContainsKey("clock"), id);
            foreach (var id in new[] { "home0", "home1", "home2" })
            {
                var r = Stage.Room(id);
                Assert.True(r.Anchors.ContainsKey("photo"), id);
                Assert.True(r.Hotspots.ContainsKey("desk") && r.Hotspots.ContainsKey("bed"), id);
            }
        }

        [Fact]
        public void EveryHomeHasACatWithSomewhereToGo()
        {
            ArtStore.Loader = LoadArt;
            ArtStore.Reset();
            foreach (var id in new[] { "home0", "home1", "home2" })
            {
                var pet = Stage.Room(id).Pet;
                Assert.NotNull(pet);
                foreach (var kind in new[] { "floor", "bowl", "sun", "bed", "desk" }) Assert.Contains(pet.Spots, s => s.Kind == kind);
                foreach (var s in pet.Spots)
                    if (s.From >= 0) { Assert.InRange(s.From, 0, pet.Spots.Count - 1); Assert.Equal(-1, pet.Spots[s.From].From); }
            }
            foreach (var pose in new[] { "walk", "sit", "groom", "eat", "sleep", "leap" })
                for (int size = 0; size < 4; size++) Assert.NotNull(Stage.AnimFrame("cat_" + pose + "_" + size, 0, out _, out _));
        }

        [Fact]
        public void TheCatWandersForHoursWithoutLeavingTheRoom()
        {
            ArtStore.Loader = LoadArt;
            ArtStore.Reset();
            var room = Stage.Room("home1");
            var cat = new HouseCat(room.Pet, 1, 9);
            int poses = 0;
            for (int i = 0; i < 20 * 60 * 30; i++)              // half an hour at 20 fps, through every time of day
            {
                cat.Update(1 / 20f, (i / (20 * 60 * 8)) % 4);
                var a = cat.Actor(1, Hud.Height);
                Assert.NotNull(a);
                Assert.InRange(a.X, 0, Game.W);
                Assert.InRange(a.Y, 100, Backgrounds.H);
                if (i % 997 == 0) { cat.Pet(); poses++; }
            }
            Assert.True(poses > 0);
        }

        [Fact]
        public void StaffStandWhereTheyWork()
        {
            ArtStore.Loader = LoadArt;
            ArtStore.Reset();
            var cafe = Stage.Room("cafe");
            var spots = Stage.AssignSpots(cafe, new List<string> { "penny", "theo", "luca" });
            Assert.Contains("luca", spots["luca"].Who);
            Assert.True(spots["penny"].Who == null || spots["penny"].Who.Length == 0);
            Assert.NotSame(spots["penny"], spots["theo"]);
        }

        [Fact]
        public void EveryLocationRendersWithArtAtEveryTimeOfDay()
        {
            var g = new Game(new ArtPlatform());
            var w = World.NewGame("Test", 5);
            w.MarkDone("prologue"); w.SetFlag("prologue_done");
            g.StartWorld(w, 0);
            for (int i = 0; i < 30; i++) { g.Input.Feed(false, -1, -1, false, false, 1 / 60f); g.Frame(1 / 60f); }
            g.Speed = 0;
            Assert.True(ArtStore.Available);
            foreach (int hour in new[] { 23, 7, 12, 19 })
            {
                long target = (long)(w.Day + 1) * Cal.DayMin + hour * 60;
                w.AdvanceTo(target);
                foreach (var loc in new[] { "home", "cafe", "exchange", "tower", "bar", "park", "bank", "hall" })
                {
                    while (g.Depth > 0) g.Pop();
                    w.Location = loc;
                    g.Push(g.SceneForLocation(loc));
                    for (int i = 0; i < 3; i++) { g.Input.Feed(false, -1, -1, false, false, 1 / 60f); g.Frame(1 / 60f); }
                    // the room area should be a picture, not a flat fill
                    var seen = new HashSet<uint>();
                    for (int y = Hud.Height + 10; y < Hud.Height + 200; y += 7)
                        for (int x = 0; x < Game.W; x += 7) seen.Add(g.Fb.Px[y * Game.W + x]);
                    Assert.True(seen.Count > 40, loc + " at " + hour + "h looks empty");
                }
            }
        }
    }
}
