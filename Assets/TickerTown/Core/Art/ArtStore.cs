using System;
using System.Collections.Generic;
using System.Text;

namespace TickerTown
{
    /// <summary>
    /// Pre-rendered art made with pxl (tools/art). The platform supplies the bytes (Unity Resources,
    /// Android assets, or files when running headless); images are decoded on first use and kept in
    /// a small cache. When no art is available everything falls back to the procedural painters.
    /// </summary>
    public static class ArtStore
    {
        public static Func<string, byte[]> Loader;

        static JNode manifest;
        static bool manifestTried;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly LinkedList<string> lru = new LinkedList<string>();
        static readonly HashSet<string> missing = new HashSet<string>();
        const int MaxImages = 64;

        public static JNode Manifest
        {
            get
            {
                if (!manifestTried)
                {
                    manifestTried = true;
                    try
                    {
                        var b = Loader?.Invoke("manifest");
                        if (b != null) manifest = JNode.Parse(Encoding.UTF8.GetString(b));
                    }
                    catch { manifest = null; }
                }
                return manifest;
            }
        }

        public static bool Available => Manifest != null;

        /// <summary>A decoded image by asset name, or null if it doesn't exist.</summary>
        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out var s))
            {
                lru.Remove(name); lru.AddFirst(name);
                return s;
            }
            if (missing.Contains(name) || Loader == null) return null;
            try
            {
                var bytes = Loader(name);
                if (bytes == null) { missing.Add(name); return null; }
                s = PngDecoder.Decode(bytes);
            }
            catch { missing.Add(name); return null; }
            cache[name] = s;
            lru.AddFirst(name);
            while (lru.Count > MaxImages) { cache.Remove(lru.Last.Value); lru.RemoveLast(); }
            return s;
        }

        /// <summary>Forget everything (tests, or when the loader changes).</summary>
        public static void Reset()
        {
            manifest = null; manifestTried = false;
            cache.Clear(); lru.Clear(); missing.Clear();
            Stage.Reset();
        }
    }
}
