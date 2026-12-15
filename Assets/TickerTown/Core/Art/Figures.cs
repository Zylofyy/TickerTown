using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>
    /// 2.5D standing figures. Each character is built from shaded volumes (an ellipsoid head, a
    /// tapered torso, capsule limbs, a hair shell) seen in three-quarter view, lit by a key light
    /// from the left or the right, and drawn natively at any height so people further back in a
    /// room are smaller without resampling. Sprites face right; mirror them to face left (and pick
    /// the opposite light side so the light stays on the same side of the room).
    /// </summary>
    public static class Figures
    {
        /// <summary>Animation frames: idle, breathing in, blink, and two waving poses.</summary>
        public const int Idle = 0, Breathe = 1, Blink = 2, WaveA = 3, WaveB = 4, FrameCount = 5;

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>A figure `height` pixels tall (feet on the bottom row), facing right.</summary>
        public static Sprite Get(Look l, int height, bool lightFromRight, int frame)
        {
            height = Math.Max(24, height);
            string key = l.Key() + "|" + height + "|" + (lightFromRight ? 1 : 0) + "|" + frame;
            if (cache.TryGetValue(key, out var s)) return s;
            if (cache.Count > 900) cache.Clear();
            s = Build(l, height, lightFromRight ? 1 : -1, frame);
            cache[key] = s;
            return s;
        }

        public static void ClearCache() => cache.Clear();

        /// <summary>Canvas width for a figure of the given height.</summary>
        public static int WidthFor(int height) => (int)Math.Ceiling(height * 0.62f) | 1;

        // ------------------------------------------------------------------ colour ramps

        static readonly uint CoolShadow = Pal.Hex(0x3a4466), DeepShadow = Pal.Hex(0x262b44), WarmLight = Pal.Hex(0xfff2d0);

        /// <summary>Five tones from deep shadow to highlight, hue-shifted (cool shadows, warm lights).</summary>
        public static uint[] Ramp(uint b)
        {
            return new[]
            {
                Pal.Mix(Pal.Scale(b, 0.55f), DeepShadow, 0.3f),
                Pal.Mix(Pal.Scale(b, 0.78f), CoolShadow, 0.16f),
                b,
                Pal.Mix(b, WarmLight, 0.22f),
                Pal.Mix(b, Pal.White, 0.45f),
            };
        }

        // ------------------------------------------------------------------ the sculpting canvas

        const byte None = 0, PHead = 1, PTorso = 2, PArm = 3, PLeg = 4, PHair = 5, PHips = 6, PNeck = 7, PCoat = 8;

        sealed class Sculpt
        {
            public readonly int W, H;
            public readonly uint[] Col;
            public readonly byte[] Idx, Part;
            readonly float lx, ly, lz;

            public Sculpt(int w, int h, int side)
            {
                W = w; H = h; Col = new uint[w * h]; Idx = new byte[w * h]; Part = new byte[w * h];
                float x = side * 0.66f, y = -0.56f, z = 0.5f, n = (float)Math.Sqrt(x * x + y * y + z * z);
                lx = x / n; ly = y / n; lz = z / n;
            }

            public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
            public bool Opaque(int x, int y) => In(x, y) && (Col[y * W + x] >> 24) != 0;
            public byte PartAt(int x, int y) => In(x, y) ? Part[y * W + x] : None;

            /// <summary>Lambert shading quantised to the ramp; shiny materials reach the highlight.</summary>
            public int Shade(float nx, float ny, float nz, bool shiny, int bias)
            {
                float v = nx * lx + ny * ly + nz * lz;
                int i = v < -0.2f ? 0 : v < 0.22f ? 1 : v < 0.66f ? 2 : v < 0.9f || !shiny ? 3 : 4;
                return Math.Max(0, Math.Min(shiny ? 4 : 3, i + bias));
            }

            public void Put(int x, int y, uint[] ramp, int i, byte part)
            {
                if (!In(x, y)) return;
                int k = y * W + x;
                Col[k] = ramp[i]; Idx[k] = (byte)i; Part[k] = part;
            }

            /// <summary>
            /// A shaded ellipsoid. `lowerCurve` below 1 flattens the curvature of the lower half, so a face
            /// keeps its tone down to the chin instead of turning away from the light like the top of a ball.
            /// </summary>
            public void Ellipsoid(float cx, float cy, float rx, float ry, uint[] ramp, byte part, bool shiny = false, int bias = 0, Func<int, int, bool> clip = null, float lowerCurve = 1f)
            {
                for (int y = (int)(cy - ry - 1); y <= (int)(cy + ry + 1); y++)
                    for (int x = (int)(cx - rx - 1); x <= (int)(cx + rx + 1); x++)
                    {
                        float fx = (x + 0.5f - cx) / rx, fy = (y + 0.5f - cy) / ry, d = fx * fx + fy * fy;
                        if (d > 1f || (clip != null && !clip(x, y))) continue;
                        float ny = fy > 0 ? fy * lowerCurve : fy;
                        Put(x, y, ramp, Shade(fx, ny, (float)Math.Sqrt(Math.Max(0, 1 - fx * fx - ny * ny)), shiny, bias), part);
                    }
            }

            /// <summary>
            /// The head: an ellipsoid that is round (face 0), tapers to a narrow chin (1) or is squared off at the
            /// jaw (2). The lower half is shaded flatter so the face keeps one tone down to the chin.
            /// </summary>
            public void Head(float cx, float cy, float rx, float ry, uint[] ramp, int face)
            {
                for (int y = (int)(cy - ry - 1); y <= (int)(cy + ry + 1); y++)
                    for (int x = (int)(cx - rx - 2); x <= (int)(cx + rx + 2); x++)
                    {
                        float fx = (x + 0.5f - cx) / rx, fy = (y + 0.5f - cy) / ry;
                        bool inside;
                        if (fy <= 0 || face == 0) inside = fx * fx + fy * fy <= 1;
                        else if (face == 1) { float t = fx * (1 + 0.32f * fy * fy); inside = t * t + fy * fy <= 1; }
                        else inside = Math.Pow(Math.Abs(fx), 2.7) + Math.Pow(fy, 2.7) <= 1;
                        if (!inside) continue;
                        float nx = Math.Max(-1, Math.Min(1, fx)), ny = fy > 0 ? fy * 0.3f : fy;
                        Put(x, y, ramp, Shade(nx, ny, (float)Math.Sqrt(Math.Max(0, 1 - nx * nx - ny * ny)), false, 0), PHead);
                    }
            }

            /// <summary>Copies a head pixel one step outwards, so a nose can break the line of the cheek.</summary>
            public void Bump(int x, int y, int fromX)
            {
                if (!In(x, y) || !In(fromX, y) || Part[y * W + fromX] != PHead) return;
                int k = y * W + x, f = y * W + fromX;
                Col[k] = Col[f]; Idx[k] = Idx[f]; Part[k] = PHead;
            }

            /// <summary>The rightmost head pixel on a row (the near cheek in 3/4 view), or -1.</summary>
            public int HeadEdge(int y)
            {
                if (y < 0 || y >= H) return -1;
                for (int x = W - 1; x >= 0; x--) if (Part[y * W + x] == PHead) return x;
                return -1;
            }

            /// <summary>A tapered cylinder between two points (limbs, neck).</summary>
            public void Capsule(float ax, float ay, float r0, float bx, float by, float r1, uint[] ramp, byte part, bool shiny = false, int bias = 0, bool edge = false)
            {
                float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
                int x0 = (int)(Math.Min(ax, bx) - Math.Max(r0, r1) - 1), x1 = (int)(Math.Max(ax, bx) + Math.Max(r0, r1) + 1);
                int y0 = (int)(Math.Min(ay, by) - Math.Max(r0, r1) - 1), y1 = (int)(Math.Max(ay, by) + Math.Max(r0, r1) + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float t = len2 > 0 ? Math.Max(0, Math.Min(1, ((px - ax) * dx + (py - ay) * dy) / len2)) : 0;
                        float qx = ax + dx * t, qy = ay + dy * t, r = r0 + (r1 - r0) * t;
                        float ex = px - qx, ey = py - qy, d2 = ex * ex + ey * ey;
                        if (d2 > r * r) continue;
                        float nx = ex / r, ny = ey / r, nz = (float)Math.Sqrt(Math.Max(0, 1 - nx * nx - ny * ny));
                        int i = Shade(nx, ny * 0.6f - 0.1f, nz, shiny, bias);
                        if (edge && d2 > (r - 0.9f) * (r - 0.9f)) i = Math.Min(i, 1);   // a crisp edge where limbs overlap the body
                        Put(x, y, ramp, i, part);
                    }
            }

            /// <summary>The torso: shoulders rounded off, tapering to the waist.</summary>
            public void Torso(float cx, float top, float bottom, float shoulder, float waist, uint[] ramp, byte part, int bias = 0)
            {
                float cap = (bottom - top) * 0.2f;
                for (int y = (int)top; y <= (int)bottom; y++)
                {
                    float t = (y + 0.5f - top) / (bottom - top);
                    float hw = shoulder + (waist - shoulder) * t;
                    if (y + 0.5f < top + cap) { float k = (top + cap - (y + 0.5f)) / cap; hw *= 0.5f + 0.5f * (float)Math.Sqrt(Math.Max(0, 1 - k * k)); }
                    for (int x = (int)(cx - hw - 1); x <= (int)(cx + hw + 1); x++)
                    {
                        float u = (x + 0.5f - cx) / hw;
                        if (u < -1 || u > 1) continue;
                        float ny = y + 0.5f < top + cap ? -0.55f : -0.08f;
                        Put(x, y, ramp, Shade(u, ny, (float)Math.Sqrt(Math.Max(0, 1 - u * u)), false, bias), part);
                    }
                }
            }

            /// <summary>Repaints existing pixels of `onPart` inside a region with another ramp, keeping their shading.</summary>
            public void Detail(Func<int, int, bool> inside, uint[] ramp, byte onPart, int x0, int y0, int x1, int y1, int bias = 0)
            {
                for (int y = Math.Max(0, y0); y <= Math.Min(H - 1, y1); y++)
                    for (int x = Math.Max(0, x0); x <= Math.Min(W - 1, x1); x++)
                    {
                        int k = y * W + x;
                        if ((onPart != None && Part[k] != onPart) || (Col[k] >> 24) == 0 || !inside(x, y)) continue;
                        int i = Math.Max(0, Math.Min(4, Idx[k] + bias));
                        Col[k] = ramp[i]; Idx[k] = (byte)i;
                    }
            }

            public void Dot(int x, int y, uint c) { if (In(x, y)) { Col[y * W + x] = c; } }

            /// <summary>Selective outline: a darker version of the colour it borders (inky at the feet).</summary>
            public void SelOut()
            {
                var add = new uint[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        if (Opaque(x, y)) continue;
                        uint n = 0;
                        if (Opaque(x, y + 1)) n = Col[(y + 1) * W + x];
                        else if (Opaque(x - 1, y)) n = Col[y * W + x - 1];
                        else if (Opaque(x + 1, y)) n = Col[y * W + x + 1];
                        else if (Opaque(x, y - 1)) n = Col[(y - 1) * W + x];
                        if (n != 0) add[y * W + x] = Pal.Mix(Pal.Scale(n, 0.42f), Pal.Ink, 0.45f);
                    }
                for (int i = 0; i < add.Length; i++) if (add[i] != 0) Col[i] = add[i];
                // the soles sit on the floor: make the bottom edge ink
                for (int x = 0; x < W; x++) for (int y = H - 1; y >= H - 3; y--) if (Opaque(x, y)) { Col[y * W + x] = Pal.Ink; break; }
            }

            public Sprite ToSprite() => new Sprite(W, H, (uint[])Col.Clone());
        }

        // ------------------------------------------------------------------ the figure

        static Sprite Build(Look l, int height, int side, int frame)
        {
            int w = WidthFor(height);
            var s = new Sculpt(w, height, side);
            float u = height / 64f, c = w / 2f;
            // body height from the feet up; a small figure keeps the head a little bigger so faces still read
            float hu = u * (height < 56 ? 1.06f : 1f);
            float bob = frame == Breathe ? Math.Max(1, (int)Math.Round(0.6f * u)) : 0;
            float Y(float v) => height - (64 - v) * u;          // body coordinates (0 = top of head .. 64 = soles)

            uint skinB = Look.SkinBase[l.Skin];
            var skin = Ramp(skinB);
            var hair = Ramp(Look.HairBase[l.HairColor]);
            bool coat = l.Outfit == Outfit.LabCoat;
            uint clothC = coat ? Pal.White : l.Cloth;
            var cloth = Ramp(clothC);
            var cloth2 = Ramp(l.Cloth2);
            var white = Ramp(Pal.Hex(0xe8ecf4));
            uint pantsC = l.Outfit == Outfit.Suit ? Pal.Scale(l.Cloth, 0.86f) : l.Pants;
            var pants = Ramp(pantsC);
            var shoes = Ramp(l.Outfit == Outfit.Suit || l.Outfit == Outfit.Vest ? Pal.Hex(0x2a1f2b) : Pal.Hex(0x3e2731));
            bool shirtArms = l.Outfit == Outfit.Vest || l.Outfit == Outfit.Apron;
            var sleeve = shirtArms ? white : cloth;

            float hx = c + 0.7f * u, hy = Y(9.6f) - bob;                     // head centre (turned a little towards the facing side)
            float hrx = (l.Face == 0 ? 6.3f : l.Face == 1 ? 5.8f : 6.1f) * hu, hry = (l.Face == 0 ? 6.9f : l.Face == 1 ? 7.25f : 7.0f) * hu;
            float sh = Y(18.6f) - bob, hip = Y(38.6f);                          // shoulder and hip lines
            float front = c + 1.9f * u;                                         // the visual centre line of the chest in 3/4 view

            // ---- back hair and anything behind the head
            if (l.Hair == HairStyle.Long) s.Ellipsoid(hx - 1.2f * u, Y(15f) - bob, 6.9f * hu, 10.5f * hu, hair, PHair, true, -1);
            if (l.Hair == HairStyle.Bob) s.Ellipsoid(hx - 0.8f * u, Y(11.5f) - bob, 7.1f * hu, 7.6f * hu, hair, PHair, true, -1, (x, y) => x + 0.5f < hx);   // behind the head only, never past the cheek
            if (l.Hair == HairStyle.Curly) s.Ellipsoid(hx - 0.4f * u, Y(8.4f) - bob, 7.8f * hu, 7.6f * hu, hair, PHair, false, -1);
            if (l.Hair == HairStyle.Ponytail) s.Capsule(hx - 5.2f * u, Y(6.5f) - bob, 2.3f * u, hx - 7.6f * u, Y(17.5f) - bob, 1.3f * u, hair, PHair, true, -1);
            if (l.Outfit == Outfit.Hoodie) s.Ellipsoid(c - 2.6f * u, Y(18.2f) - bob, 4.2f * u, 2.8f * u, cloth, PTorso, false, -1);

            // ---- far side: arm and leg (in the body's shadow)
            bool wave = frame == WaveA || frame == WaveB;
            s.Capsule(c - 6.2f * u, sh + 1.4f * u, 2.0f * u, c - 6.9f * u, hip - 2.6f * u, 1.7f * u, sleeve, PArm, false, -1);
            uint[] farHand = skin;
            if (l.Outfit == Outfit.TShirt) s.Capsule(c - 6.6f * u, sh + 9f * u, 1.75f * u, c - 6.9f * u, hip - 2.6f * u, 1.6f * u, skin, PArm, false, -1);
            s.Ellipsoid(c - 6.9f * u, hip - 1.0f * u, 1.7f * u, 1.9f * u, farHand, PArm, false, -1);

            if (!l.Skirt) s.Capsule(c - 2.1f * u, hip - 1f * u, 2.6f * u, c - 1.9f * u, Y(60.5f), 1.9f * u, pants, PLeg, false, -1);
            else s.Capsule(c - 1.8f * u, Y(50f), 1.6f * u, c - 1.7f * u, Y(60.5f), 1.3f * u, skin, PLeg, false, -1);
            s.Ellipsoid(c - 1.2f * u, Y(61.6f), 3.0f * u, 1.7f * u, shoes, PLeg, true, -1);

            // ---- hips, near leg, shoes
            if (!l.Skirt)
            {
                s.Torso(c, hip - 2.5f * u, hip + 2.6f * u, 5.7f * u, 5.3f * u, pants, PHips);
                s.Capsule(c + 2.3f * u, hip - 1f * u, 2.7f * u, c + 2.4f * u, Y(60.6f), 2.0f * u, pants, PLeg, false, 0, true);
            }
            else
            {
                s.Capsule(c + 2.2f * u, Y(50f), 1.7f * u, c + 2.3f * u, Y(60.6f), 1.4f * u, skin, PLeg, false, 0, true);
                var skirt = Ramp(l.Cloth2 == Pal.White ? pantsC : l.Cloth2);
                s.Torso(c + 0.2f * u, hip - 2.5f * u, Y(50.5f), 5.7f * u, 7.4f * u, skirt, PHips);
                s.Detail((x, y) => y >= (int)Y(50f), skirt, PHips, 0, 0, w, height, -1);
            }
            s.Ellipsoid(c + 3.4f * u, Y(61.9f), 3.2f * u, 1.8f * u, shoes, PLeg, true);

            // ---- torso and outfit
            s.Torso(c, sh, hip + 0.4f * u, 7.2f * u, 5.7f * u, cloth, PTorso);
            int x0 = 0, x1 = w - 1, yT = (int)sh, yB = (int)hip + 1;
            float neckW = 1.9f * u;
            switch (l.Outfit)
            {
                case Outfit.Suit:
                case Outfit.Blazer:
                case Outfit.LabCoat:
                    {
                        var inner = l.Outfit == Outfit.Suit ? white : cloth2;
                        float depth = l.Outfit == Outfit.Suit ? 8.6f : 9.4f;
                        s.Detail((x, y) => Math.Abs(x + 0.5f - front) < (2.6f * u) * (1 - (y + 0.5f - sh) / (depth * u)) && y + 0.5f - sh < depth * u, inner, PTorso, x0, yT, x1, yB);
                        if (l.Outfit == Outfit.Suit)
                        {
                            s.Detail((x, y) => Math.Abs(x + 0.5f - (front + 0.2f * u)) < Math.Max(0.6f, 0.65f * u) && y + 0.5f > sh + 0.8f * u && y + 0.5f < sh + 10.5f * u, Ramp(l.Cloth2), PTorso, x0, yT, x1, yB);
                            for (int k = 0; k < 2; k++) s.Dot((int)(front + 1.4f * u), (int)(sh + (12.5f + k * 3.5f) * u), Ramp(clothC)[0]);
                        }
                        // lapel edges
                        s.Detail((x, y) => { float d = (y + 0.5f - sh) / (depth * u); float e = Math.Abs(x + 0.5f - front) - 2.6f * u * (1 - d); return d >= 0 && d < 1.05f && e >= 0 && e < 0.9f; }, cloth, PTorso, x0, yT, x1, yB, -1);
                        if (l.Outfit == Outfit.LabCoat)
                        {
                            s.Torso(c, hip - 1.5f * u, Y(48f), 6.1f * u, 6.7f * u, cloth, PCoat);
                            s.Detail((x, y) => Math.Abs(x + 0.5f - (front + 0.3f * u)) < 0.55f, cloth, PCoat, x0, yT, x1, height, -1);
                            s.Detail((x, y) => Math.Abs(x + 0.5f - (front + 0.3f * u)) < 0.55f && y > sh + 9f * u, cloth, PTorso, x0, yT, x1, yB, -1);
                        }
                        break;
                    }
                case Outfit.Hoodie:
                    s.Detail((x, y) => Math.Abs(x + 0.5f - front) < 3.4f * u && y + 0.5f > hip - 6.5f * u && y + 0.5f < hip - 1.5f * u, cloth, PTorso, x0, yT, x1, yB, -1);
                    s.Detail((x, y) => (Math.Abs(x + 0.5f - (front - 1.2f * u)) < 0.5f || Math.Abs(x + 0.5f - (front + 1.2f * u)) < 0.5f) && y + 0.5f > sh + 0.5f * u && y + 0.5f < sh + 6f * u, white, PTorso, x0, yT, x1, yB);
                    break;
                case Outfit.Apron:
                    s.Detail((x, y) => true, white, PTorso, x0, yT, x1, yB);
                    s.Detail((x, y) => x + 0.5f > front - 4.4f * u && x + 0.5f < front + 4.6f * u && y + 0.5f > sh + 5.5f * u, cloth, PTorso, x0, yT, x1, yB);
                    s.Detail((x, y) => (Math.Abs(x + 0.5f - (front - 3.4f * u)) < 0.6f * u || Math.Abs(x + 0.5f - (front + 3.6f * u)) < 0.6f * u) && y + 0.5f <= sh + 5.5f * u, cloth, PTorso, x0, yT, x1, yB);
                    break;
                case Outfit.Vest:
                    s.Detail((x, y) => Math.Abs(x + 0.5f - front) < 2.2f * u * (1 - (y + 0.5f - sh) / (11f * u)) || x + 0.5f < c - 5.6f * u, white, PTorso, x0, yT, x1, yB);
                    s.Detail((x, y) => Math.Abs(x + 0.5f - (front + 0.2f * u)) < Math.Max(0.6f, 0.6f * u) && y + 0.5f > sh + 0.8f * u && y + 0.5f < sh + 9f * u, Ramp(l.Cloth2), PTorso, x0, yT, x1, yB);
                    break;
                case Outfit.Turtleneck:
                    s.Detail((x, y) => y + 0.5f > hip - 1.4f * u, cloth, PTorso, x0, yT, x1, yB, -1);
                    break;
                case Outfit.TShirt:
                    s.Detail((x, y) => Math.Abs(x + 0.5f - (front + 0.4f * u)) < 1.8f * u && Math.Abs(y + 0.5f - (sh + 6f * u)) < 1.4f * u, cloth2, PTorso, x0, yT, x1, yB);
                    break;
                case Outfit.Blouse:
                    s.Detail((x, y) => Math.Abs(x + 0.5f - front) < 2.2f * u * (1 - (y + 0.5f - sh) / (5.5f * u)) && y + 0.5f - sh < 5.5f * u, skin, PTorso, x0, yT, x1, yB);
                    s.Detail((x, y) => y + 0.5f > hip - 3f * u && y + 0.5f < hip - 2f * u, cloth, PTorso, x0, yT, x1, yB, -1);
                    break;
                case Outfit.Sweater:
                    s.Detail((x, y) => y + 0.5f > hip - 2.2f * u && ((x + y) & 1) == 0, cloth, PTorso, x0, yT, x1, yB, -1);
                    break;
            }
            if (!l.Skirt && l.Outfit != Outfit.LabCoat && l.Outfit != Outfit.Apron)
                s.Detail((x, y) => y == (int)(hip + 0.4f * u), Ramp(Pal.Hex(0x2a1f2b)), PHips, x0, yT, x1, height);

            // ---- neck (shadowed under the chin) and the head
            bool collar = l.Outfit == Outfit.Turtleneck;
            s.Capsule(hx - 0.4f * u, hy + 5.6f * hu, neckW, hx - 0.6f * u, sh + 1.2f * u, neckW * 1.05f, collar ? cloth : skin, PNeck, false, collar ? 0 : -1);
            s.Head(hx, hy, hrx, hry, skin, l.Face);

            // ---- face: everything sits on a few pixels, so each feature is placed by hand
            bool detail = hu >= 0.85f;                                         // freckles, lines and make-up only when there's room
            int eyeY = (int)(hy + 0.9f * hu), eh = Math.Max(1, (int)Math.Round(1.7f * hu));
            int nearEye = (int)(hx + 2.7f * hu), farEye = (int)(hx - 0.9f * hu);
            int noseX = (int)(hx + 4.6f * hu), noseY = (int)(hy + 2.6f * hu);
            int mouthY = (int)(hy + 4.6f * hu), mouthX = (int)(hx + 1.7f * hu);
            int cheekY = eyeY + eh + 1;
            uint ink = Pal.Ink;
            uint lip = Look.SkinLine[l.Skin];
            bool bigEyes = l.Eyes == 1 && detail, narrow = l.Eyes == 2;
            int nearW = bigEyes || narrow ? 2 : 1;                            // the near eye's width; the far one is foreshortened to 1
            uint iris = EyeColor.Iris[Math.Max(0, Math.Min(EyeColor.Iris.Length - 1, l.Iris))];
            if (l.Skin == 2 || l.Skin == 3) iris = Pal.Mix(iris, ink, 0.35f);         // a hint of colour, not a glow
            uint Tint(uint c, float k) => Pal.Mix(skinB, c, k);

            if (detail && l.Has(FaceMark.Blush))
            {
                uint blush = Tint(l.Skin >= 2 && l.Skin <= 3 ? Pal.Rust : Pal.Salmon, l.Skin >= 2 && l.Skin <= 3 ? 0.3f : 0.42f);
                s.Dot(nearEye + 1, cheekY, blush); s.Dot(nearEye + 2, cheekY, blush); s.Dot(farEye - 1, cheekY, blush);
            }

            // eyes
            if (frame == Blink)
            {
                for (int k = 0; k < nearW; k++) s.Dot(nearEye + k, eyeY + eh - 1, skin[0]);
                s.Dot(farEye, eyeY + eh - 1, skin[0]);
            }
            else if (narrow)
            {
                // heavy lids over a single row: cool, sleepy or sharp, depending on the brows
                int r = eyeY + eh - 1;
                s.Dot(nearEye, r, ink); s.Dot(nearEye + 1, r, l.Iris != 0 ? iris : ink); s.Dot(farEye, r, ink);
                if (eh > 1) { s.Dot(nearEye, r - 1, skin[1]); s.Dot(nearEye + 1, r - 1, skin[1]); s.Dot(farEye, r - 1, skin[1]); }
            }
            else
            {
                for (int k = 0; k < eh; k++)
                {
                    bool bottom = k == eh - 1 && eh > 1;
                    for (int j = 0; j < nearW; j++) s.Dot(nearEye + j, eyeY + k, bottom && l.Iris != 0 ? iris : ink);
                    s.Dot(farEye, eyeY + k, bottom && l.Iris != 0 ? iris : ink);
                }
                if (hu >= 0.95f) s.Dot(nearEye + nearW - (bigEyes ? 1 : 0), eyeY, Pal.White);   // catch-light
            }
            if (detail && l.Has(FaceMark.Shadow))
            {
                uint sh2 = Tint(l.Lip, 0.55f);
                for (int j = 0; j < nearW; j++) s.Dot(nearEye + j, eyeY - 1, sh2);
                s.Dot(farEye, eyeY - 1, sh2);
            }
            if (detail && l.Has(FaceMark.Lashes) && frame != Blink)
            {
                int top = narrow ? eyeY + eh - 2 : eyeY - 1;
                s.Dot(nearEye + nearW, top, ink); s.Dot(farEye - 1, top, ink);
            }
            if (detail && l.Has(FaceMark.Bags))
            {
                uint bag = Pal.Mix(skin[1], skin[2], 0.35f);
                for (int j = 0; j < nearW; j++) s.Dot(nearEye + j, eyeY + eh, bag);
                s.Dot(farEye, eyeY + eh, bag);
            }

            // brows
            uint brow = l.Brow == BrowStyle.Thick ? hair[0] : l.Brow == BrowStyle.Thin ? Pal.Mix(hair[1], skin[2], 0.3f) : hair[1];
            int browY = eyeY - 2;
            void B(int x, int y) => s.Dot(x, y, brow);
            if (!detail) { B(nearEye, browY); B(nearEye + 1, browY); B(farEye, browY); }
            else switch (l.Brow)
            {
                case BrowStyle.Thick:
                    B(nearEye - 1, browY); B(nearEye, browY); B(nearEye + 1, browY); B(nearEye + 2, browY); B(nearEye, browY - 1); B(nearEye + 1, browY - 1);
                    B(farEye - 1, browY); B(farEye, browY); B(farEye, browY - 1);
                    break;
                case BrowStyle.Arched:
                    B(nearEye - 1, browY); B(nearEye, browY - 1); B(nearEye + 1, browY - 1); B(nearEye + 2, browY);
                    B(farEye - 1, browY); B(farEye, browY - 1);
                    break;
                case BrowStyle.Stern:                                           // inner ends pulled down
                    B(nearEye - 1, browY + 1); B(nearEye, browY); B(nearEye + 1, browY); B(nearEye + 2, browY - 1);
                    B(farEye - 1, browY - 1); B(farEye, browY);
                    break;
                case BrowStyle.Worried:                                         // inner ends lifted
                    B(nearEye - 1, browY - 1); B(nearEye, browY); B(nearEye + 1, browY); B(nearEye + 2, browY);
                    B(farEye - 1, browY); B(farEye, browY - 1);
                    break;
                case BrowStyle.Cocked:                                          // one brow up: sceptical, amused, smug
                    B(nearEye - 1, browY - 1); B(nearEye, browY - 1); B(nearEye + 1, browY - 1); B(nearEye + 2, browY);
                    B(farEye - 1, browY); B(farEye, browY);
                    break;
                case BrowStyle.Thin:
                    B(nearEye, browY); B(nearEye + 1, browY); B(farEye, browY);
                    break;
                default:
                    B(nearEye - 1, browY); B(nearEye, browY); B(nearEye + 1, browY);
                    B(farEye - 1, browY); B(farEye, browY);
                    break;
            }

            // nose: the longer ones stick out past the cheek
            int edge = s.HeadEdge(noseY), edgeUp = s.HeadEdge(noseY - 1);
            switch (l.Nose)
            {
                case NoseStyle.Button:
                    s.Dot(noseX - 1, noseY, skin[1]); s.Dot(noseX, noseY, skin[1]);
                    if (hu >= 0.95f) s.Dot(noseX, noseY - 1, skin[3]);
                    break;
                case NoseStyle.Straight:
                    s.Dot(noseX, noseY, skin[1]);
                    s.Bump(edge + 1, noseY, edge);
                    break;
                case NoseStyle.Big:
                    s.Dot(noseX, noseY, skin[1]); s.Dot(noseX - 1, noseY, skin[1]);
                    s.Bump(edgeUp + 1, noseY - 1, edgeUp); s.Bump(edge + 1, noseY, edge);
                    if (hu >= 1.1f) s.Bump(edge + 1, noseY + 1, edge);
                    break;
                case NoseStyle.Upturned:
                    s.Dot(noseX, noseY, skin[1]);
                    s.Bump(edgeUp + 1, noseY - 1, edgeUp);
                    break;
                default:
                    s.Dot(noseX, noseY, skin[1]); if (hu >= 1f) s.Dot(noseX, noseY - 1, skin[2]);
                    break;
            }

            // beards go under the mouth so it stays readable
            if (l.Beard == 3) s.Detail((x, y) => { float fx = (x + 0.5f - hx) / hrx, fy = (y + 0.5f - hy) / hry; return fy > 0.5f && fx > -0.8f; }, hair, PHead, 0, 0, w, height);
            if (l.Beard == 1)
            {
                // stubble: a sparse stipple along the jaw and chin, tinted towards the hair colour
                for (int y = (int)(hy + 0.55f * hry); y < height; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float fx = (x + 0.5f - hx) / hrx, fy = (y + 0.5f - hy) / hry;
                        if (s.PartAt(x, y) != PHead || fy <= 0.6f || fx < -0.55f || ((x + 2 * y) & 3) != 0) continue;
                        s.Dot(x, y, Pal.Mix(s.Col[y * w + x], hair[1], 0.4f));
                    }
            }

            // mouth
            bool painted = l.Has(FaceMark.Lipstick) && l.Beard == 0;
            uint m = painted ? Pal.Mix(l.Lip, skin[2], 0.3f) : lip, mSoft = Pal.Mix(m, skin[2], 0.45f), lower = Pal.Mix(l.Lip, skinB, 0.6f);
            int mouth = detail ? l.Mouth : l.Mouth == MouthStyle.Grin ? MouthStyle.Smile : l.Mouth;
            switch (mouth)
            {
                case MouthStyle.Smile:
                    s.Dot(mouthX, mouthY, m); s.Dot(mouthX + 1, mouthY, m); s.Dot(mouthX + 2, mouthY - 1, m); s.Dot(mouthX - 1, mouthY - 1, mSoft);
                    break;
                case MouthStyle.Grin:
                    s.Dot(mouthX - 1, mouthY - 1, m); s.Dot(mouthX + 2, mouthY - 1, m);
                    s.Dot(mouthX, mouthY, Pal.White); s.Dot(mouthX + 1, mouthY, Pal.White);
                    s.Dot(mouthX, mouthY + 1, Pal.Mix(m, ink, 0.5f)); s.Dot(mouthX + 1, mouthY + 1, painted ? lower : Pal.Mix(m, ink, 0.5f));
                    break;
                case MouthStyle.Smirk:
                    s.Dot(mouthX - 1, mouthY, mSoft); s.Dot(mouthX, mouthY, m); s.Dot(mouthX + 1, mouthY, m); s.Dot(mouthX + 2, mouthY - 1, m);
                    break;
                case MouthStyle.Stern:
                    for (int k = painted ? 0 : -1; k <= 2; k++) s.Dot(mouthX + k, mouthY, painted ? m : Pal.Mix(m, ink, 0.3f));
                    break;
                case MouthStyle.Frown:
                    s.Dot(mouthX, mouthY, m); s.Dot(mouthX + 1, mouthY, m); s.Dot(mouthX - 1, mouthY + 1, mSoft); s.Dot(mouthX + 2, mouthY + 1, m);
                    break;
                default:
                    s.Dot(mouthX, mouthY, m); s.Dot(mouthX + 1, mouthY, m);
                    break;
            }
            if (painted && detail && mouth != MouthStyle.Grin && mouth != MouthStyle.Frown) s.Dot(mouthX + 1, mouthY + 1, lower);
            if (l.Beard == 2) for (int k = -1; k < 3; k++) s.Dot(mouthX + k, mouthY - 1, hair[1]);

            // lines, freckles and moles
            if (detail)
            {
                uint line = Pal.Mix(skin[1], skin[2], 0.3f);
                if ((l.Has(FaceMark.Laugh) || l.Age >= 2) && l.Beard != 3) s.Dot(mouthX + 3, mouthY - 1, line);
                if (l.Age >= 2) { s.Dot(nearEye + nearW + 1, eyeY + eh - 1, line); s.Dot(nearEye + nearW, eyeY + eh + 1, line); }
                if (l.Has(FaceMark.Freckles))
                {
                    // a light dusting across the nose and cheeks
                    uint fr = Tint(l.Skin >= 2 && l.Skin <= 3 ? Pal.Ink : Pal.Rust, l.Skin >= 2 && l.Skin <= 3 ? 0.22f : 0.3f);
                    s.Dot(nearEye - 1, cheekY, fr); s.Dot(nearEye + 1, cheekY, fr); s.Dot(nearEye + 2, cheekY - 1, fr); s.Dot(farEye, cheekY, fr);
                }
                if (l.Has(FaceMark.Mole))
                {
                    uint mo = Pal.Mix(skinB, ink, 0.6f);
                    if (l.Mole == 0) s.Dot(mouthX + 3, mouthY - 2, mo);
                    else if (l.Mole == 1) s.Dot(nearEye + 2, cheekY + 1, mo);
                    else if (l.Beard == 0) s.Dot(mouthX - 1, mouthY + 2, mo);
                }
            }

            // ---- hair shell over the head
            float hairFront, hairBack;           // hairline height (as a fraction of the head radius, -1 top .. 1 chin) at the face and at the back
            bool longHair = l.Hair == HairStyle.Long || l.Hair == HairStyle.Bob;
            switch (l.Hair)
            {
                case HairStyle.Bald: hairFront = 2; hairBack = 2; break;
                case HairStyle.Buzz: hairFront = -0.5f; hairBack = 0.25f; break;
                case HairStyle.Slick: hairFront = -0.45f; hairBack = 0.3f; break;
                case HairStyle.Long: case HairStyle.Bob: hairFront = -0.32f; hairBack = 0.95f; break;
                default: hairFront = -0.38f; hairBack = 0.38f; break;
            }
            if (l.Hair == HairStyle.Bald)
                s.Ellipsoid(hx - 3.8f * hu, hy - 0.2f * hu, 2.6f * hu, 2.4f * hu, hair, PHair, false, 0, (x, y) => s.PartAt(x, y) == PHead && x + 0.5f < hx - 2.6f * hu);
            else
            {
                float capRx = hrx + 0.7f * hu, capRy = hry * 0.82f, capCx = hx - 0.6f * hu, capCy = hy - 1.6f * hu;
                if (l.Hair == HairStyle.Buzz) { capRx = hrx + 0.2f * hu; capRy = hry * 0.92f; capCy = hy - 0.8f * hu; }
                if (l.Hair == HairStyle.Curly) { capRx = hrx + 1.6f * hu; capRy = hry * 0.9f; }
                // The hairline: down to `hairBack` behind the ear, up at the fringe across the whole face, with
                // the step at the temple so the far cheek and eye stay clear.
                // Past the edge of the face the cap is clipped to the same line, so no stray hair sticks out in
                // front of the cheek (curls are allowed to puff out).
                Func<int, int, bool> line = (x, y) =>
                {
                    float fx = (x + 0.5f - hx) / hrx;
                    float t = Math.Max(0, Math.Min(1, (fx + 0.68f) / 0.36f));
                    float limit = hairBack + (hairFront - hairBack) * t * t * (3 - 2 * t);
                    bool onHead = s.PartAt(x, y) == PHead;
                    if (!onHead && (fx < 0 || l.Hair == HairStyle.Curly)) return true;
                    return (y + 0.5f - hy) / hry < limit;
                };
                s.Ellipsoid(capCx, capCy, capRx, capRy, hair, PHair, l.Hair != HairStyle.Curly && l.Hair != HairStyle.Buzz, 0, line);
                if (longHair)
                {
                    // hair falling past the ear: to the jaw for a bob, down behind the far shoulder when long
                    float tx = hx - 5.0f * hu, ty = hy - 1.5f * hu;
                    if (l.Hair == HairStyle.Bob) s.Capsule(tx, ty, 2.4f * hu, hx - 5.3f * hu, hy + 6.2f * hu, 2.3f * hu, hair, PHair, true);
                    else
                    {
                        s.Capsule(tx, ty, 2.4f * hu, hx - 5.6f * hu, sh, 2.4f * hu, hair, PHair, true);
                        s.Capsule(hx - 5.6f * hu, sh, 2.4f * hu, c - 5.9f * u, Y(25f) - bob, 1.8f * u, hair, PHair, true, -1);
                    }
                }
                if (l.Hair == HairStyle.SidePart) s.Detail((x, y) => Math.Abs(x + 0.5f - (hx + 1.4f * hu)) < 0.6f && y + 0.5f < hy - 3.2f * hu, hair, PHair, 0, 0, w, height, -1);
                if (l.Hair == HairStyle.Spiky)
                    for (int k = 0; k < 4; k++) { float sx = hx - 4f * hu + k * 2.8f * hu; s.Capsule(sx, hy - hry * 0.75f, 1.3f * hu, sx + 1.4f * hu, hy - hry - 2.6f * hu, 0.4f, hair, PHair, true); }
                if (l.Hair == HairStyle.Bun) s.Ellipsoid(hx - 2.4f * hu, hy - hry - 0.6f * hu, 2.6f * hu, 2.3f * hu, hair, PHair, true);
                if (l.Hair == HairStyle.Curly)
                    for (int k = 0; k < 7; k++) { float a = (float)(Math.PI * (1.05 + k * 0.15)); s.Ellipsoid(capCx + (float)Math.Cos(a) * capRx * 0.9f, capCy + (float)Math.Sin(a) * capRy * 0.9f, 2.2f * hu, 2.0f * hu, hair, PHair); }
                if (l.Hair == HairStyle.Buzz) s.Detail((x, y) => ((x * 7 + y * 3) % 5) == 0, hair, PHair, 0, 0, w, height, -1);
            }

            // ear on the side of the head, over the hair
            if (!longHair)
            {
                s.Ellipsoid(hx - 4.6f * hu, hy + 1.3f * hu, 1.2f * hu, 1.8f * hu, skin, PHead, false, 0);
                s.Dot((int)(hx - 4.6f * hu), (int)(hy + 1.3f * hu), skin[1]);
            }

            // ---- accessories
            if (l.Glasses > 0)
            {
                uint g = l.Glasses == 3 ? Pal.Ink : Pal.Hex(0x5a6988);
                int gy = eyeY - 1, by = eyeY + eh;
                for (int k = -1; k <= 2; k++) s.Dot(nearEye + k, gy, g);          // top rims
                for (int k = -1; k <= 1; k++) s.Dot(farEye + k, gy, g);
                s.Dot(nearEye - 1, by, g); s.Dot(nearEye + 1, by, g); s.Dot(farEye, by, g);   // lower rims, open in the middle
                s.Dot(farEye + 2, gy, g);                                          // bridge
                for (int k = 2; k < 4; k++) s.Dot(farEye - k, gy, g);              // the arm back towards the ear
                if (l.Glasses == 3) { s.Dot(nearEye + 1, eyeY, g); s.Dot(nearEye - 1, eyeY, g); s.Dot(farEye + 1, eyeY, g); }
            }
            if (l.Accessory == Accessory.Cap)
            {
                var capR = Ramp(Pal.Steel);
                s.Ellipsoid(hx - 0.4f * hu, hy - 3.2f * hu, hrx + 0.6f * hu, hry * 0.62f, capR, PHair, true, 0, (x, y) => y + 0.5f < hy - 2.6f * hu);
                s.Capsule(hx + 2f * hu, hy - 2.9f * hu, 1.0f * hu, hx + 8.2f * hu, hy - 2.4f * hu, 0.9f * hu, capR, PHair, false, -1);
            }
            if (l.Accessory == Accessory.Headphones)
            {
                var hp = Ramp(Pal.Slate);
                s.Capsule(hx - 4.8f * hu, hy + 0.5f * hu, 0.8f * hu, hx - 1f * hu, hy - hry - 0.7f * hu, 0.8f * hu, hp, PHair, true);
                s.Ellipsoid(hx - 5f * hu, hy + 1.2f * hu, 2.1f * hu, 2.6f * hu, hp, PHair, true);
            }
            if (l.Accessory == Accessory.Headband)
                s.Detail((x, y) => { float fy = (y + 0.5f - (hy - 3.6f * hu)); return fy >= 0 && fy < Math.Max(1, 1.2f * hu); }, Ramp(l.Cloth2 == Pal.White ? Pal.Red : l.Cloth2), PHair, 0, 0, w, height);
            if (l.Accessory == Accessory.Earrings && !longHair) s.Dot((int)(hx - 4.9f * hu), (int)(hy + 3.4f * hu), Pal.Gold);   // long hair hides the ears

            // ---- near arm, in front of the body (or waving)
            if (!wave)
            {
                float ax = c + 6.1f * u, ay = sh + 1.4f * u, bx = c + 6.9f * u, by = hip - 2.6f * u;
                s.Capsule(ax, ay, 2.1f * u, bx, by, 1.8f * u, sleeve, PArm, false, 0, true);
                if (l.Outfit == Outfit.TShirt) s.Capsule(ax + 0.4f * u, sh + 9f * u, 1.8f * u, bx, by, 1.65f * u, skin, PArm, false, 0, true);
                s.Ellipsoid(bx + 0.1f * u, hip - 1.0f * u, 1.8f * u, 2.0f * u, skin, PArm);
            }
            else
            {
                // raised hand waving beside the head
                float ex = c + 9.2f * u, ey = sh - 1.5f * u;                      // elbow
                float hxw = frame == WaveA ? c + 9.6f * u : c + 11.6f * u, hyw = hy - 2.5f * hu;
                s.Capsule(c + 6.1f * u, sh + 1.4f * u, 2.1f * u, ex, ey, 1.9f * u, sleeve, PArm, false, 0, true);
                s.Capsule(ex, ey, 1.9f * u, hxw, hyw + 1.6f * u, 1.6f * u, l.Outfit == Outfit.TShirt ? skin : sleeve, PArm, false, 0, true);
                s.Ellipsoid(hxw, hyw, 1.8f * u, 2.1f * u, skin, PArm);
            }

            s.SelOut();
            return s.ToSprite();
        }
    }
}
