using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Procedurally composes 40x40 character portraits from a <see cref="Look"/>.</summary>
    public static class Portraits
    {
        public const int Size = 40;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(Look l, Expr e = Expr.Neutral)
        {
            string key = l.Key() + "|" + (int)e;
            if (cache.TryGetValue(key, out var s)) return s;
            s = Build(l, e);
            cache[key] = s;
            return s;
        }

        const float Cx = 19.5f, Cy = 17f;

        static float HeadRx(Look l) => l.Face == 1 ? 8.5f : l.Face == 2 ? 9.2f : 9.5f;
        static float HeadRy(Look l) => l.Face == 1 ? 11.5f : 11f;

        static bool InHead(Look l, int x, int y)
        {
            float rx = HeadRx(l), ry = HeadRy(l);
            float fx = (x + 0.5f - Cx) / rx, fy = (y + 0.5f - Cy) / ry;
            if (fx * fx + fy * fy <= 1f) return true;
            if (l.Face == 2 && y >= 16 && y <= 25 && x >= 11 && x <= 28) return true; // square jaw
            return false;
        }

        static Sprite Build(Look l, Expr e)
        {
            var c = new Canvas(Size, Size);
            uint skin = Look.SkinBase[l.Skin], skinS = Look.SkinShade[l.Skin], lip = Look.SkinLine[l.Skin];
            uint hair = Look.HairBase[l.HairColor], hairS = Look.HairShadeC[l.HairColor], hairH = Look.HairHi[l.HairColor];

            // 1. back hair layer
            if (l.Hair == HairStyle.Long) c.Ellipse(Cx, 22, 12.5f, 15f, hair);
            if (l.Hair == HairStyle.Ponytail) { c.Ellipse(30.5f, 18, 3.5f, 8, hair); c.Ellipse(31, 25, 2.5f, 4, hairS); }
            if (l.Hair == HairStyle.Bob) c.Ellipse(Cx, 18, 11.5f, 11.5f, hair);
            if (l.Hair == HairStyle.Curly)
            {
                c.Ellipse(Cx, 14, 13.5f, 11, hair);
                var rr = new Rng(Rng.Hash(l.Key()));
                for (int i = 0; i < 14; i++)
                {
                    double a = Math.PI * (0.95 + 1.1 * i / 13.0);
                    c.Ellipse(Cx + (float)Math.Cos(a) * 12.5f, 14 + (float)Math.Sin(a) * 10.5f, 2.6f, 2.6f, rr.Chance(0.5) ? hair : hairS);
                }
            }

            // 2. neck and torso
            c.Rect(16, 25, 8, 8, skinS);
            DrawTorso(c, l);

            // 3. ears + head
            c.Ellipse(10.5f, 18.5f, 1.8f, 2.6f, skin);
            c.Ellipse(28.5f, 18.5f, 1.8f, 2.6f, skin);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if (InHead(l, x, y)) c.Set(x, y, skin);
            // shading on the right side of the face
            float hrx = HeadRx(l);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if (c.Get(x, y) == skin && InHead(l, x, y) && (x + 0.5f - Cx) / hrx > 0.62f) c.Set(x, y, skinS);
            c.Set(29, 19, skinS); c.Set(29, 18, skinS);

            // 4. face
            bool dark = l.Skin == 2 || l.Skin == 3;
            if (l.Has(FaceMark.Blush) || e == Expr.Happy || e == Expr.Smug)
            {
                uint blush = Pal.Mix(skin, dark ? Pal.Rust : Pal.Salmon, dark ? 0.35f : l.Has(FaceMark.Blush) ? 0.45f : 0.55f);
                c.Set(13, 21, blush); c.Set(14, 21, blush); c.Set(25, 21, blush); c.Set(26, 21, blush);
            }
            DrawEyes(c, l, e);
            DrawBrows(c, l, e, hairS);
            DrawNose(c, l, skin, skinS);
            uint line = Pal.Mix(skin, skinS, 0.7f);
            if (l.Age >= 2) { c.Set(12, 19, line); c.Set(27, 19, line); }
            if (l.Age >= 2 || l.Has(FaceMark.Laugh)) { c.Set(15, 23, line); c.Set(24, 23, line); }
            if (l.Has(FaceMark.Freckles))
            {
                uint fr = Pal.Mix(skin, dark ? Pal.Ink : Pal.Rust, dark ? 0.25f : 0.32f);
                c.Set(13, 20, fr); c.Set(15, 21, fr); c.Set(14, 22, fr); c.Set(18, 20, fr);
                c.Set(21, 20, fr); c.Set(24, 21, fr); c.Set(26, 20, fr); c.Set(25, 22, fr);
            }
            if (l.Has(FaceMark.Mole))
            {
                uint mo = Pal.Mix(skin, Pal.Ink, 0.6f);
                if (l.Mole == 0) c.Set(24, 23, mo); else if (l.Mole == 1) c.Set(26, 22, mo); else c.Set(17, 27, mo);
            }

            // 5. facial hair (before mouth so the mouth stays visible)
            if (l.Beard > 0) DrawBeard(c, l, hair, hairS, skin);
            DrawMouth(c, l, e, lip);

            // 6. front hair
            DrawFrontHair(c, l, hair, hairS, hairH, skin);

            // 7. glasses + accessories
            if (l.Glasses > 0) DrawGlasses(c, l.Glasses);
            DrawAccessory(c, l);

            c.Outline(Pal.Ink);
            return c.ToSprite();
        }

        static void DrawTorso(Canvas c, Look l)
        {
            uint cl = l.Cloth, cl2 = l.Cloth2, sh = Pal.Scale(l.Cloth, 0.72f);
            uint body = l.Outfit == Outfit.LabCoat ? Pal.White : cl;
            uint bodyS = l.Outfit == Outfit.LabCoat ? Pal.Silver : sh;
            c.Ellipse(Cx, 41.5f, 16.5f, 10.5f, body);
            // right-side shading
            for (int y = 30; y < Size; y++)
                for (int x = 27; x < Size; x++)
                    if (c.Get(x, y) == body) c.Set(x, y, bodyS);

            switch (l.Outfit)
            {
                case Outfit.Suit:
                case Outfit.Blazer:
                    // shirt / blouse V
                    c.Trap(31, 39, 15.5f, 23.5f, 19.5f, 19.5f, l.Outfit == Outfit.Suit ? Pal.White : cl2);
                    if (l.Outfit == Outfit.Suit)
                    {
                        c.Rect(19, 32, 2, 7, cl2);
                        c.Set(19, 31, Pal.Scale(cl2, 0.8f)); c.Set(20, 31, Pal.Scale(cl2, 0.8f));
                    }
                    // lapels
                    for (int i = 0; i < 6; i++) { c.Set(15 + i / 2, 31 + i, sh); c.Set(24 - i / 2, 31 + i, sh); }
                    break;
                case Outfit.Sweater:
                    c.Trap(30, 31, 15, 24, 14, 25, sh);
                    for (int x = 8; x < 32; x += 3) c.Set(x, 36, Pal.Scale(cl, 1.25f));
                    break;
                case Outfit.Hoodie:
                    c.Ellipse(Cx, 31.5f, 8.5f, 3, sh);
                    c.Rect(16, 30, 8, 2, Look.SkinShade[l.Skin]);
                    c.Rect(17, 33, 1, 5, Pal.White); c.Rect(22, 33, 1, 5, Pal.White);
                    break;
                case Outfit.Blouse:
                    c.Trap(31, 35, 16, 23, 19.5f, 19.5f, Look.SkinBase[l.Skin]);
                    c.Set(18, 37, cl2); c.Set(21, 37, cl2);
                    break;
                case Outfit.LabCoat:
                    c.Trap(31, 39, 15.5f, 23.5f, 18, 21, cl2);
                    for (int i = 0; i < 8; i++) { c.Set(15 + i / 3, 31 + i, Pal.Silver); c.Set(24 - i / 3, 31 + i, Pal.Silver); }
                    c.Rect(25, 35, 3, 2, Pal.Blue);
                    break;
                case Outfit.Apron:
                    c.Ellipse(Cx, 41.5f, 16.5f, 10.5f, cl2);
                    c.Rect(13, 34, 14, 6, cl);
                    c.Rect(13, 31, 2, 3, cl); c.Rect(25, 31, 2, 3, cl);
                    c.Rect(16, 30, 8, 2, Look.SkinShade[l.Skin]);
                    break;
                case Outfit.TShirt:
                    c.Ellipse(Cx, 31.2f, 4.5f, 1.6f, Look.SkinShade[l.Skin]);
                    c.Rect(18, 35, 4, 3, cl2);
                    break;
                case Outfit.Vest:
                    c.Ellipse(Cx, 41.5f, 16.5f, 10.5f, Pal.White);
                    c.Trap(32, 39, 8, 15, 6, 16, cl); c.Trap(32, 39, 24, 31, 23, 33, cl);
                    c.Rect(19, 32, 2, 7, cl2);
                    break;
                case Outfit.Turtleneck:
                    c.Rect(15, 26, 10, 6, cl);
                    for (int y = 27; y < 32; y += 2) c.Rect(15, y, 10, 1, sh);
                    break;
            }
        }

        static void DrawEyes(Canvas c, Look l, Expr e)
        {
            int y = 17;
            int lx = 14, rx = 23;
            uint ink = Pal.Ink, skin = Look.SkinBase[l.Skin], skinS = Look.SkinShade[l.Skin];
            uint iris = EyeColor.Iris[Math.Max(0, Math.Min(EyeColor.Iris.Length - 1, l.Iris))];
            if (l.Skin == 2 || l.Skin == 3) iris = Pal.Mix(iris, ink, 0.35f);
            bool tinted = l.Iris != 0;
            if (l.Has(FaceMark.Bags))
                foreach (int x0 in new[] { lx, rx }) { c.Set(x0, y + 2, Pal.Mix(skin, skinS, 0.6f)); c.Set(x0 + 1, y + 2, Pal.Mix(skin, skinS, 0.6f)); }
            if (e == Expr.Happy)
            {
                // closed, upturned eyes
                foreach (int x0 in new[] { lx, rx })
                {
                    c.Set(x0 - 1, y + 1, ink); c.Set(x0, y, ink); c.Set(x0 + 1, y, ink); c.Set(x0 + 2, y + 1, ink);
                }
                return;
            }
            foreach (int x0 in new[] { lx, rx })
            {
                int outer = x0 == lx ? x0 - 1 : x0 + 2;
                if (e == Expr.Surprised)
                {
                    c.Rect(x0 - 1, y - 1, 3, 4, Pal.White);
                    c.Rect(x0, y, 1, 2, ink);
                    continue;
                }
                if (l.Has(FaceMark.Shadow)) { c.Set(outer, y - 1, Pal.Mix(skin, l.Lip, 0.6f)); c.Set(outer, y, Pal.Mix(skin, l.Lip, 0.35f)); }
                switch (l.Eyes)
                {
                    case 1: // big eyes
                        c.Rect(x0, y - 1, 2, 3, ink);
                        c.Set(outer, y, Pal.White);                       // a glint of white at the outer corner
                        c.Set(x0 + 1, y - 1, Pal.White);
                        if (tinted) { c.Set(x0, y, iris); c.Set(x0, y + 1, iris); c.Set(x0 + 1, y + 1, iris); }
                        break;
                    case 2: // narrow
                        c.Rect(x0, y, 2, 2, ink);
                        c.Rect(x0 - 1, y - 1, 4, 1, skinS);
                        if (tinted) c.Set(x0, y + 1, iris);
                        break;
                    default:
                        c.Rect(x0, y - 1, 2, 3, ink);
                        c.Set(x0 + 1, y - 1, Pal.White);
                        if (tinted) { c.Set(x0, y + 1, iris); c.Set(x0 + 1, y + 1, iris); }
                        break;
                }
                if (l.Has(FaceMark.Lashes)) c.Set(outer, l.Eyes == 2 ? y - 1 : y - 2, ink);
                if (e == Expr.Smug) c.Rect(x0 - 1, y - 1, 4, 1, skinS); // heavy lids
            }
        }

        static void DrawNose(Canvas c, Look l, uint skin, uint skinS)
        {
            uint hi = Pal.Mix(skin, Pal.White, 0.3f);
            switch (l.Nose)
            {
                case NoseStyle.Button:
                    c.Set(20, 20, skinS); c.Set(19, 22, skinS); c.Set(20, 22, skinS); c.Set(19, 21, hi);
                    break;
                case NoseStyle.Straight:
                    c.Set(20, 18, Pal.Mix(skin, skinS, 0.5f)); c.Set(20, 19, skinS); c.Set(20, 20, skinS); c.Set(20, 21, skinS); c.Set(19, 22, skinS);
                    break;
                case NoseStyle.Big:
                    c.Set(20, 19, skinS); c.Set(20, 20, skinS); c.Set(21, 21, skinS); c.Set(21, 22, skinS);
                    c.Set(18, 22, skinS); c.Set(19, 22, skinS); c.Set(20, 21, hi);
                    break;
                case NoseStyle.Upturned:
                    c.Set(20, 20, skinS); c.Set(19, 22, skinS); c.Set(20, 21, hi);
                    break;
                default:
                    c.Set(20, 20, skinS); c.Set(20, 21, skinS); c.Set(19, 22, skinS);
                    break;
            }
        }

        static void DrawBrows(Canvas c, Look l, Expr e, uint col)
        {
            int y = 15;
            if (l.Hair == HairStyle.Bald && l.HairColor >= 5) col = Pal.Gray;
            if (e == Expr.Neutral || e == Expr.Happy)
                switch (l.Brow)
                {
                    case BrowStyle.Thick:
                        c.Rect(12, y, 5, 1, col); c.Rect(13, y - 1, 4, 1, col); c.Rect(23, y, 5, 1, col); c.Rect(23, y - 1, 4, 1, col);
                        return;
                    case BrowStyle.Arched:
                        c.Set(13, y, col); c.Rect(14, y - 1, 2, 1, col); c.Set(16, y, col);
                        c.Set(23, y, col); c.Rect(24, y - 1, 2, 1, col); c.Set(26, y, col);
                        return;
                    case BrowStyle.Stern: e = Expr.Angry; break;
                    case BrowStyle.Worried: e = Expr.Sad; break;
                    case BrowStyle.Cocked: e = Expr.Smug; break;
                    case BrowStyle.Thin:
                        col = Pal.Mix(col, Look.SkinBase[l.Skin], 0.25f);
                        c.Rect(14, y, 3, 1, col); c.Rect(23, y, 3, 1, col);
                        return;
                }
            switch (e)
            {
                case Expr.Angry:
                    c.Set(13, y - 1, col); c.Set(14, y - 1, col); c.Set(15, y, col); c.Set(16, y, col);
                    c.Set(23, y, col); c.Set(24, y, col); c.Set(25, y - 1, col); c.Set(26, y - 1, col);
                    break;
                case Expr.Sad:
                    c.Set(13, y, col); c.Set(14, y, col); c.Set(15, y - 1, col); c.Set(16, y - 1, col);
                    c.Set(23, y - 1, col); c.Set(24, y - 1, col); c.Set(25, y, col); c.Set(26, y, col);
                    break;
                case Expr.Surprised:
                    c.Rect(13, y - 2, 4, 1, col); c.Rect(23, y - 2, 4, 1, col);
                    break;
                case Expr.Smug:
                    c.Rect(13, y, 4, 1, col); c.Rect(23, y - 1, 4, 1, col);
                    break;
                default:
                    c.Rect(13, y, 4, 1, col); c.Rect(23, y, 4, 1, col);
                    break;
            }
        }

        static void DrawMouth(Canvas c, Look l, Expr e, uint lip)
        {
            int y = 24;
            bool painted = l.Has(FaceMark.Lipstick) && l.Beard == 0;
            uint skin = Look.SkinBase[l.Skin];
            if (painted) lip = Pal.Mix(l.Lip, skin, 0.2f);
            if (e == Expr.Neutral)
                switch (l.Mouth)
                {
                    case MouthStyle.Smile:
                        c.Rect(17, y, 6, 1, lip); c.Set(16, y - 1, lip); c.Set(23, y - 1, lip);
                        if (painted) c.Rect(18, y + 1, 4, 1, Pal.Mix(l.Lip, skin, 0.5f));
                        return;
                    case MouthStyle.Grin: e = Expr.Happy; break;
                    case MouthStyle.Smirk: e = Expr.Smug; break;
                    case MouthStyle.Frown: e = Expr.Sad; break;
                    case MouthStyle.Stern:
                        c.Rect(17, y, 6, 1, painted ? lip : Pal.Mix(lip, Pal.Ink, 0.35f));
                        return;
                }
            if (painted && e != Expr.Happy && e != Expr.Surprised) c.Rect(18, y + 1, 4, 1, Pal.Mix(l.Lip, skin, 0.5f));
            switch (e)
            {
                case Expr.Happy:
                    c.Rect(17, y, 6, 2, Pal.Ink);
                    c.Rect(18, y, 4, 1, Pal.White);
                    c.Set(16, y - 1, lip); c.Set(23, y - 1, lip);
                    break;
                case Expr.Sad:
                    c.Rect(17, y, 6, 1, lip); c.Set(16, y + 1, lip); c.Set(23, y + 1, lip);
                    break;
                case Expr.Angry:
                    c.Rect(17, y, 6, 1, Pal.Ink); c.Set(16, y + 1, lip); c.Set(23, y + 1, lip);
                    break;
                case Expr.Surprised:
                    c.Rect(18, y - 1, 3, 3, Pal.Ink);
                    break;
                case Expr.Smug:
                    c.Rect(17, y, 5, 1, lip); c.Set(22, y - 1, lip); c.Set(23, y - 1, lip);
                    break;
                default:
                    c.Rect(17, y, 6, 1, lip);
                    c.Set(16, y - 1, Pal.Mix(Look.SkinBase[l.Skin], lip, 0.5f));
                    c.Set(23, y - 1, Pal.Mix(Look.SkinBase[l.Skin], lip, 0.5f));
                    break;
            }
        }

        static void DrawBeard(Canvas c, Look l, uint hair, uint hairS, uint skin)
        {
            if (l.Beard == 1)
            {
                uint st = Pal.Mix(skin, hairS, 0.45f);
                for (int y = 21; y < 30; y++)
                    for (int x = 10; x < 30; x++)
                        if (InHead(l, x, y) && ((x + y) & 1) == 0 && (y >= 23 || x < 15 || x > 24)) c.Set(x, y, st);
            }
            else if (l.Beard == 2)
            {
                c.Rect(16, 22, 8, 2, hair);
                c.Set(16, 23, hairS); c.Set(23, 23, hairS);
            }
            else
            {
                for (int y = 20; y < 32; y++)
                    for (int x = 9; x < 31; x++)
                    {
                        bool chin = ((x + 0.5f - Cx) / 8.5f) * ((x + 0.5f - Cx) / 8.5f) + ((y + 0.5f - 26) / 5.5f) * ((y + 0.5f - 26) / 5.5f) <= 1;
                        if ((InHead(l, x, y) && y >= 21) || chin) c.Set(x, y, x > 25 ? hairS : hair);
                    }
                c.Rect(16, 22, 8, 1, hairS);
                c.Rect(17, 23, 6, 2, skin); // mouth gap
            }
        }

        delegate int Hairline(int x);

        static void Cap(Canvas c, float top, float rx, float ry, Hairline line, int sideW, int sideDown, uint hair)
        {
            float cy = top + ry;
            for (int y = (int)top - 1; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float fx = (x + 0.5f - Cx) / rx, fy = (y + 0.5f - cy) / ry;
                    if (fx * fx + fy * fy > 1) continue;
                    bool side = (x < Cx - rx + sideW || x > Cx + rx - sideW - 1) && y < sideDown;
                    if (y < line(x) || side) c.Set(x, y, hair);
                }
        }

        static void ShadeHair(Canvas c, uint hair, uint hairS, uint hairH, int yMax)
        {
            // darker right edge, a few highlight pixels top-left
            for (int y = 0; y < yMax; y++)
                for (int x = 26; x < Size; x++)
                    if (c.Get(x, y) == hair && (c.Get(x + 1, y) != hair || x > 28)) c.Set(x, y, hairS);
            for (int x = 13; x < 19; x++)
                for (int y = 0; y < 12; y++)
                    if (c.Get(x, y) == hair && c.Get(x, y - 1) != hair) { c.Set(x, y + 1, hairH); break; }
        }

        static void DrawFrontHair(Canvas c, Look l, uint hair, uint hairS, uint hairH, uint skin)
        {
            switch (l.Hair)
            {
                case HairStyle.Short:
                    Cap(c, 5, 10.2f, 9, x => 11, 2, 18, hair);
                    break;
                case HairStyle.SidePart:
                    Cap(c, 5, 10.2f, 9, x => x < 15 ? 10 : 12 + (x - 15) / 6, 2, 18, hair);
                    c.Set(15, 6, hairS); c.Set(15, 7, hairS);
                    break;
                case HairStyle.Long:
                    Cap(c, 5, 10.5f, 9, x => (x > 16 && x < 23) ? 12 : 11, 2, 18, hair);
                    c.Rect(9, 12, 3, 18, hair); c.Rect(28, 12, 3, 18, hairS);
                    break;
                case HairStyle.Bun:
                    c.Ellipse(Cx, 4.5f, 4.5f, 3.8f, hair);
                    Cap(c, 5, 10.2f, 9, x => 11, 2, 17, hair);
                    break;
                case HairStyle.Bald:
                    for (int y = 11; y < 20; y++) { c.Set(10, y, hair); c.Set(11, y, hair); c.Set(28, y, hair); c.Set(29, y, hair); }
                    c.Set(16, 7, Pal.Mix(skin, Pal.White, 0.4f)); c.Set(17, 7, Pal.Mix(skin, Pal.White, 0.4f));
                    break;
                case HairStyle.Bob:
                    Cap(c, 5, 10.8f, 9, x => 12, 3, 27, hair);
                    break;
                case HairStyle.Ponytail:
                    Cap(c, 5, 10.2f, 9, x => (x < 17) ? 12 : 11, 2, 17, hair);
                    c.Rect(28, 10, 2, 3, Pal.Red);
                    break;
                case HairStyle.Curly:
                    Cap(c, 3, 11.5f, 10, x => 11, 2, 17, hair);
                    break;
                case HairStyle.Slick:
                    Cap(c, 5, 10.2f, 9, x => 10, 2, 17, hair);
                    for (int x = 13; x < 27; x += 4) c.Set(x, 8, hairH);
                    break;
                case HairStyle.Spiky:
                    Cap(c, 5, 10.2f, 9, x => 11, 2, 17, hair);
                    for (int i = 0; i < 5; i++)
                    {
                        int sx = 12 + i * 4;
                        c.Set(sx, 4, hair); c.Set(sx + 1, 4, hair); c.Set(sx + 1, 3, hair); c.Set(sx + 1, 2, hair);
                    }
                    break;
                case HairStyle.Buzz:
                    for (int y = 0; y < 12; y++)
                        for (int x = 0; x < Size; x++)
                            if (InHead(l, x, y) && y < 11) c.Set(x, y, ((x + y) & 1) == 0 ? hair : Pal.Mix(hair, skin, 0.5f));
                    break;
            }
            ShadeHair(c, hair, hairS, hairH, 30);
        }

        static void DrawGlasses(Canvas c, int style)
        {
            uint f = style == 3 ? Pal.Ink : Pal.Slate;
            if (style == 1)
            {
                c.Rect(12, 16, 5, 1, f); c.Rect(12, 20, 5, 1, f); c.Rect(11, 17, 1, 3, f); c.Rect(17, 17, 1, 3, f);
                c.Rect(22, 16, 5, 1, f); c.Rect(22, 20, 5, 1, f); c.Rect(21, 17, 1, 3, f); c.Rect(27, 17, 1, 3, f);
                c.Rect(18, 17, 3, 1, f);
            }
            else if (style == 2)
            {
                c.Rect(11, 16, 7, 1, f); c.Rect(11, 20, 7, 1, f); c.Rect(11, 16, 1, 5, f); c.Rect(17, 16, 1, 5, f);
                c.Rect(21, 16, 7, 1, f); c.Rect(21, 20, 7, 1, f); c.Rect(21, 16, 1, 5, f); c.Rect(27, 16, 1, 5, f);
                c.Rect(18, 17, 3, 1, f);
            }
            else
            {
                c.Rect(11, 16, 7, 4, Pal.Ink); c.Rect(21, 16, 7, 4, Pal.Ink); c.Rect(18, 17, 3, 1, Pal.Ink);
                c.Set(12, 17, Pal.Steel); c.Set(22, 17, Pal.Steel);
            }
        }

        static void DrawAccessory(Canvas c, Look l)
        {
            switch (l.Accessory)
            {
                case Accessory.Earrings:
                    c.Set(10, 22, Pal.Gold); c.Set(29, 22, Pal.Gold);
                    break;
                case Accessory.Cap:
                    c.Ellipse(Cx, 9, 10.5f, 5, Pal.Steel);
                    c.Rect(9, 9, 22, 3, Pal.Steel);
                    c.Rect(12, 11, 18, 1, Pal.Slate);
                    c.Rect(9, 9, 22, 1, Pal.Gray);
                    break;
                case Accessory.Headband:
                    c.Rect(10, 10, 20, 2, l.Cloth2 == Pal.White ? Pal.Red : l.Cloth2);
                    break;
                case Accessory.Headphones:
                    for (int x = 10; x < 30; x++)
                    {
                        float fx = (x + 0.5f - Cx) / 10.5f;
                        int y = (int)(14 - Math.Sqrt(Math.Max(0, 1 - fx * fx)) * 11);
                        c.Set(x, y, Pal.Slate);
                    }
                    c.Rect(8, 15, 3, 6, Pal.Slate); c.Rect(29, 15, 3, 6, Pal.Slate);
                    break;
            }
        }
    }
}
