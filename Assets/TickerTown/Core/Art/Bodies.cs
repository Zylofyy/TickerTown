using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Small head icons for the map and lists (full figures are in <see cref="Figures"/>).</summary>
    public static class Bodies
    {
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

        /// <summary>A tiny 9x9 head icon used on the city map.</summary>
        public static Sprite Head(Look l)
        {
            string key = "head|" + l.Key();
            if (cache.TryGetValue(key, out var s)) return s[0];
            var c = new Canvas(11, 11);
            uint skin = Look.SkinBase[l.Skin], hair = Look.HairBase[l.HairColor];
            if (l.Hair == HairStyle.Long || l.Hair == HairStyle.Bob || l.Hair == HairStyle.Curly) c.Ellipse(5.5f, 5.5f, 5, 5, hair);
            c.Ellipse(5.5f, 6, 4, 4.5f, skin);
            if (l.Hair != HairStyle.Bald) { c.Ellipse(5.5f, 3.5f, 4.5f, 3, hair); c.Rect(2, 5, 7, 1, skin); }
            c.Set(4, 6, Pal.Ink); c.Set(7, 6, Pal.Ink);
            c.Outline(Pal.Ink);
            var sp = c.ToSprite();
            cache[key] = new[] { sp };
            return sp;
        }
    }
}
