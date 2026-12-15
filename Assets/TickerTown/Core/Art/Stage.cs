using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Something drawn in depth order with the room's props: a character, feet at (X, Y).</summary>
    public sealed class StageActor
    {
        public int X, Y;
        public Action<Framebuffer> Draw;
    }

    public sealed class StageSpot { public int X, Y, Face; public string[] Who; }

    /// <summary>A place the house cat goes: "floor", "bowl", "sun", or the raised "bed"/"desk" (jumped onto from spot `From`).</summary>
    public sealed class PetSpot { public int X, Y, Face, From = -1, Size = -1; public string Kind; }

    public sealed class PetInfo
    {
        public readonly System.Collections.Generic.List<PetSpot> Spots = new System.Collections.Generic.List<PetSpot>();
        public int[] Lengths = { 18, 23, 29, 36 };
        public float Vy = 92, K = 0.3f;

        /// <summary>Which of the drawn sizes fits a cat standing on the floor at y (or a given spot size).</summary>
        public int SizeAt(float y)
        {
            float len = K * (y - Vy);
            int best = 0;
            for (int i = 1; i < Lengths.Length; i++) if (Math.Abs(Lengths[i] - len) < Math.Abs(Lengths[best] - len)) best = i;
            return best;
        }
    }

    public sealed class StageRoom
    {
        public string Id;
        public readonly List<Prop> Props = new List<Prop>();
        public readonly List<Anim> Anims = new List<Anim>();
        public readonly List<Light> Lights = new List<Light>();
        public readonly List<Beam> Beams = new List<Beam>();
        public readonly List<Mover> Movers = new List<Mover>();
        public readonly List<Backdrop> Backdrops = new List<Backdrop>();
        public readonly List<StageSpot> Spots = new List<StageSpot>();
        public readonly Dictionary<string, RectI> Hotspots = new Dictionary<string, RectI>();
        public readonly Dictionary<string, int[]> Anchors = new Dictionary<string, int[]>();
        public readonly List<List<RectI>> Monitors = new List<List<RectI>>();
        public RectI Hole;
        public bool HasHole;
        /// <summary>People's height by depth: feet at Y0 are H0 pixels tall, at Y1 H1 (linear between).</summary>
        public float PerspY0 = 160, PerspH0 = 58, PerspY1 = 225, PerspH1 = 74;
        /// <summary>How strongly a polished floor mirrors the people standing on it (0 = matte).</summary>
        public float Gloss;
        public bool Outdoor;
        /// <summary>The house cat's places (null in rooms without one).</summary>
        public PetInfo Pet;
        internal readonly Dictionary<int, List<float[]>> lightSources = new Dictionary<int, List<float[]>>();

        public sealed class Prop { public string Name; public int X, Y, Base; }
        public sealed class Anim { public string Name; public int X, Y, Base; public string Z; public int Tods; public bool Flip; public float Speed = 1, Phase; }
        public sealed class Light { public int X, Y, Rx, Ry, Bands; public uint Color; public float A, Flicker, Rate, Seed; public int Tods; }
        public sealed class Beam { public int[] Pts; public uint Color, MoteColor; public float Top, Bottom, Sweep, Rate; public int Tods, Motes; public float Seed; }
        public sealed class Mover { public string Name; public int Y; public float Speed, Every, Phase; public string Z; public int Tods; }
        public sealed class Backdrop { public string Layer; public int X, Y; public float Speed; public bool Wrap; }

        public RectI Anchor(string name, RectI fallback)
        {
            if (!Anchors.TryGetValue(name, out var a) || a.Length < 2) return fallback;
            return new RectI(a[0], a[1], a.Length > 2 ? a[2] : 0, a.Length > 3 ? a[3] : 0);
        }
    }

    /// <summary>
    /// Draws a pre-rendered 2.5D location: animated sky and skyline behind the windows, the lit room,
    /// props and characters sorted by depth, animated details, and a pass of moving ambient light.
    /// </summary>
    public static class Stage
    {
        public static readonly string[] Tods = { "night", "morning", "day", "evening" };
        static readonly Dictionary<string, StageRoom> rooms = new Dictionary<string, StageRoom>();

        public static void Reset() { rooms.Clear(); actorCache.Clear(); frameCache.Clear(); }

        /// <summary>Which pre-rendered room shows a location right now (home and office have upgrades).</summary>
        public static string RoomFor(string loc, World w)
        {
            if (loc == "home") return "home" + w.HomeLevel;
            if (loc == "office") return "office" + ((w.Company?.OfficeLevel ?? 1) >= 2 ? 2 : 1);
            return loc;
        }

        public static StageRoom Room(string id)
        {
            if (id == null) return null;
            if (rooms.TryGetValue(id, out var r)) return r;
            var m = ArtStore.Manifest;
            var j = m?["rooms"][id];
            if (j == null || j.IsNull) { rooms[id] = null; return null; }
            r = Parse(id, j);
            rooms[id] = r;
            return r;
        }

        static int TodMask(JNode n)
        {
            if (n.IsNull || n.Count == 0) return 15;
            int mask = 0;
            for (int i = 0; i < n.Count; i++) { int k = Array.IndexOf(Tods, n[i].S("")); if (k >= 0) mask |= 1 << k; }
            return mask;
        }

        static uint Hex(string s, uint fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            s = s.TrimStart('#');
            try { return Pal.Hex(Convert.ToInt32(s.Substring(0, 6), 16)); } catch { return fallback; }
        }

        static StageRoom Parse(string id, JNode j)
        {
            var r = new StageRoom { Id = id };
            foreach (var p in j["props"].Items()) r.Props.Add(new StageRoom.Prop { Name = p["name"].S(), X = p["x"].I(), Y = p["y"].I(), Base = p["base"].I() });
            int k = 0;
            foreach (var a in j["anims"].Items())
            {
                var info = ArtStore.Manifest["anims"][a["name"].S()];
                int h = info["h"].I(16);
                r.Anims.Add(new StageRoom.Anim
                {
                    Name = a["name"].S(), X = a["x"].I(), Y = a["y"].I(), Z = a["z"].S("back"),
                    Base = a.Has("base") ? a["base"].I() : a["y"].I() + h, Tods = TodMask(a["tods"]),
                    Flip = a["flip"].B(), Speed = (float)a["speed"].D(1), Phase = (float)a["phase"].D(k++ * 0.37),
                });
            }
            k = 0;
            foreach (var l in j["lights"].Items())
                r.Lights.Add(new StageRoom.Light
                {
                    X = l["x"].I(), Y = l["y"].I(), Rx = l["rx"].I(l["r"].I(30)), Ry = l["ry"].I(l["r"].I(30)),
                    Color = Hex(l["color"].S(), Pal.Gold), A = (float)l["a"].D(0.3), Flicker = (float)l["flicker"].D(0),
                    Rate = (float)l["rate"].D(1), Seed = k++ * 7.31f, Tods = TodMask(l["tods"]), Bands = l["bands"].I(5),
                });
            k = 0;
            foreach (var b in j["beams"].Items())
            {
                var pts = new int[b["pts"].Count];
                for (int i = 0; i < pts.Length; i++) pts[i] = b["pts"][i].I();
                r.Beams.Add(new StageRoom.Beam
                {
                    Pts = pts, Color = Hex(b["color"].S(), Pal.Yellow), Top = (float)b["top"].D(0.25), Bottom = (float)b["bottom"].D(0.05),
                    Tods = TodMask(b["tods"]), Motes = b["motes"].I(0), Seed = k++ * 3.7f,
                    Sweep = (float)b["sweep"].D(0), Rate = (float)b["rate"].D(0.5), MoteColor = Hex(b["moteColor"].S(), Pal.White),
                });
            }
            foreach (var mv in j["movers"].Items())
                r.Movers.Add(new StageRoom.Mover
                {
                    Name = mv["name"].S(), Y = mv["y"].I(), Speed = (float)mv["speed"].D(20), Every = (float)mv["every"].D(30),
                    Phase = (float)mv["phase"].D(0), Z = mv["z"].S("backdrop"), Tods = TodMask(mv["tods"]),
                });
            foreach (var b in j["backdrop"].Items())
            {
                string layer = b["layer"].S();
                var info = ArtStore.Manifest["layers"][layer];
                r.Backdrops.Add(new StageRoom.Backdrop
                {
                    Layer = layer, X = b["x"].I(0), Y = b.Has("y") ? b["y"].I() : info["y"].I(0),
                    Speed = (float)(b.Has("speed") ? b["speed"].D() : info["speed"].D(0)), Wrap = info["wrap"].B(),
                });
            }
            foreach (var s in j["spots"].Items())
            {
                if (s.Type == JType.Arr) r.Spots.Add(new StageSpot { X = s[0].I(), Y = s[1].I(), Face = s.Count > 2 ? s[2].I() : 0 });
                else
                {
                    var who = new List<string>();
                    foreach (var wn in s["who"].Items()) who.Add(wn.S());
                    r.Spots.Add(new StageSpot { X = s["x"].I(), Y = s["y"].I(), Face = s["face"].I(0), Who = who.ToArray() });
                }
            }
            if (j["hotspots"].Type == JType.Obj)
                foreach (var kv in j["hotspots"].Obj) r.Hotspots[kv.Key] = new RectI(kv.Value[0].I(), kv.Value[1].I(), kv.Value[2].I(), kv.Value[3].I());
            if (j["anchors"].Type == JType.Obj)
                foreach (var kv in j["anchors"].Obj) { var a = new int[kv.Value.Count]; for (int i = 0; i < a.Length; i++) a[i] = kv.Value[i].I(); r.Anchors[kv.Key] = a; }
            foreach (var rig in j["monitors"].Items())
            {
                var list = new List<RectI>();
                foreach (var m in rig.Items()) list.Add(new RectI(m[0].I(), m[1].I(), m[2].I(), m[3].I()));
                r.Monitors.Add(list);
            }
            var persp = j["persp"];
            if (persp.Count == 4) { r.PerspY0 = (float)persp[0].D(); r.PerspH0 = (float)persp[1].D(); r.PerspY1 = (float)persp[2].D(); r.PerspH1 = (float)persp[3].D(); }
            r.Gloss = (float)j["gloss"].D(0);
            var pet = j["pet"];
            if (pet.Type == JType.Obj)
            {
                r.Pet = new PetInfo { Vy = (float)pet["vy"].D(92), K = (float)pet["k"].D(0.3) };
                if (pet["lengths"].Count > 0) { r.Pet.Lengths = new int[pet["lengths"].Count]; for (int i = 0; i < r.Pet.Lengths.Length; i++) r.Pet.Lengths[i] = pet["lengths"][i].I(); }
                foreach (var ps in pet["spots"].Items())
                    r.Pet.Spots.Add(new PetSpot { X = ps["x"].I(), Y = ps["y"].I(), Kind = ps["kind"].S("floor"), Face = ps["face"].I(0), From = ps["from"].I(-1), Size = ps["size"].I(-1) });
            }
            r.Outdoor = j["outdoor"].B();
            var hole = j["hole"];
            if (hole.Count == 4) { r.Hole = new RectI(hole[0].I(), hole[1].I(), hole[2].I(), hole[3].I()); r.HasHole = r.Hole.W > 0; }
            return r;
        }

        // ------------------------------------------------------------------ helpers

        static float Hash(float n) { float s = (float)Math.Sin(n * 12.9898f) * 43758.5453f; return s - (float)Math.Floor(s); }

        /// <summary>Smooth 1-D value noise in [0, 1].</summary>
        public static float Noise(float x)
        {
            float i = (float)Math.Floor(x), f = x - i;
            float u = f * f * (3 - 2 * f);
            return Hash(i) * (1 - u) + Hash(i + 1) * u;
        }

        /// <summary>How characters are tinted to sit in the room's light at each time of day.</summary>
        public static void ActorTint(int tod, out float r, out float g, out float b)
        {
            switch (tod)
            {
                case 0: r = 0.66f; g = 0.68f; b = 0.86f; break;
                case 1: r = 1.0f; g = 0.93f; b = 0.86f; break;
                case 3: r = 0.95f; g = 0.84f; b = 0.8f; break;
                default: r = 1; g = 1; b = 1; break;
            }
        }

        static readonly Dictionary<string, Sprite> frameCache = new Dictionary<string, Sprite>();

        /// <summary>Frame `frame` (wrapped) of an exported animation strip as its own sprite, or null.</summary>
        public static Sprite AnimFrame(string anim, int frame, out int frames, out float fps)
        {
            frames = 1; fps = 8;
            var info = ArtStore.Manifest?["anims"][anim];
            if (info == null || info.IsNull) return null;
            frames = Math.Max(1, info["frames"].I(1));
            fps = 1000f / Math.Max(1, (float)info["ms"][0].D(125));
            frame = ((frame % frames) + frames) % frames;
            string key = anim + "#" + frame;
            if (frameCache.TryGetValue(key, out var s)) return s;
            var img = ArtStore.Get("a_" + anim);
            if (img == null) return null;
            int fw = info["w"].I(img.W);
            var px = new uint[fw * img.H];
            for (int y = 0; y < img.H; y++) Array.Copy(img.Px, y * img.W + frame * fw, px, y * fw, fw);
            if (frameCache.Count > 300) frameCache.Clear();
            return frameCache[key] = new Sprite(fw, img.H, px);
        }

        static void DrawAnim(Framebuffer fb, StageRoom.Anim a, float t, int oy)
        {
            var info = ArtStore.Manifest["anims"][a.Name];
            var img = ArtStore.Get("a_" + a.Name);
            if (img == null) return;
            int frames = Math.Max(1, info["frames"].I(1)), fw = info["w"].I(img.W);
            int frame = 0;
            if (frames > 1)
            {
                var ms = info["ms"];
                double total = 0;
                for (int i = 0; i < frames; i++) total += ms[i].D(100);
                double now = ((t + a.Phase) * 1000 * a.Speed) % total;
                for (int i = 0; i < frames; i++) { now -= ms[i].D(100); if (now < 0) { frame = i; break; } }
            }
            fb.DrawAlpha(img, a.X, a.Y + oy, frame * fw, 0, fw, img.H, a.Flip);
        }

        static void DrawMover(Framebuffer fb, StageRoom.Mover m, float t, int oy)
        {
            var info = ArtStore.Manifest["anims"][m.Name];
            var img = ArtStore.Get("a_" + m.Name);
            if (img == null || m.Speed == 0) return;
            int frames = Math.Max(1, info["frames"].I(1)), fw = info["w"].I(img.W);
            float travel = (Backgrounds.W + fw * 2) / Math.Abs(m.Speed);
            float ct = ((t + m.Phase) % Math.Max(m.Every, travel) + Math.Max(m.Every, travel)) % Math.Max(m.Every, travel);
            if (ct > travel) return;
            int x = m.Speed > 0 ? (int)(-fw + ct * m.Speed) : (int)(Backgrounds.W + ct * m.Speed);
            int frame = (int)(t * 8) % frames;
            fb.DrawAlpha(img, x, m.Y + oy, frame * fw, 0, fw, img.H, m.Speed < 0);
        }

        // ------------------------------------------------------------------ drawing

        /// <summary>
        /// Draws the room at time-of-day `tod` (0 night .. 3 evening) with the top-left at y = oy.
        /// `actors` are depth-sorted with the props; `overlay` runs after the room and back details
        /// but before the sorted pass (dynamic signs, monitors, clocks). Returns false if the room
        /// has no art, so callers can fall back to the procedural painters.
        /// </summary>
        public static bool Draw(Framebuffer fb, StageRoom room, int tod, float t, int oy, List<StageActor> actors, Action<Framebuffer> overlay = null)
        {
            if (room == null) return false;
            string T = Tods[tod];
            var body = ArtStore.Get(room.Id + "_" + T);
            if (body == null) return false;
            int bit = 1 << tod;

            // 1. sky, clouds and skyline behind the windows
            if (room.HasHole && room.Backdrops.Count > 0)
            {
                fb.PushClip(new RectI(room.Hole.X, room.Hole.Y + oy, room.Hole.W, room.Hole.H));
                foreach (var b in room.Backdrops)
                {
                    var img = ArtStore.Get(b.Layer + "_" + T) ?? ArtStore.Get(b.Layer + "_day");
                    if (img == null) continue;
                    if (b.Wrap) fb.DrawWrapped(img, (int)(t * b.Speed) - b.X, b.Y + oy, room.Hole.X, room.Hole.Right);
                    else fb.DrawAlpha(img, b.X, b.Y + oy);
                }
                foreach (var m in room.Movers) if (m.Z == "backdrop" && (m.Tods & bit) != 0) DrawMover(fb, m, t, oy);
                fb.PopClip();
            }

            // 2. the lit room
            fb.DrawAlpha(body, 0, oy);

            // 3. details on the walls and in the background
            foreach (var a in room.Anims) if (a.Z == "back" && (a.Tods & bit) != 0) DrawAnim(fb, a, t, oy);
            foreach (var m in room.Movers) if (m.Z == "back" && (m.Tods & bit) != 0) DrawMover(fb, m, t, oy);
            overlay?.Invoke(fb);

            // 4. props, sorted details and people in depth order
            var list = new List<KeyValuePair<int, Action>>();
            foreach (var p in room.Props)
            {
                var img = ArtStore.Get(room.Id + "_" + T + "_" + p.Name);
                if (img == null) continue;
                var pp = p;
                list.Add(new KeyValuePair<int, Action>(p.Base * 4, () => fb.DrawAlpha(img, pp.X, pp.Y + oy)));
            }
            foreach (var a in room.Anims)
            {
                if (a.Z != "sort" || (a.Tods & bit) == 0) continue;
                var aa = a;
                list.Add(new KeyValuePair<int, Action>(a.Base * 4 + 1, () => DrawAnim(fb, aa, t, oy)));
            }
            if (actors != null)
                foreach (var ac in actors)
                {
                    var act = ac;
                    list.Add(new KeyValuePair<int, Action>(ac.Y * 4 + 2, () => act.Draw(fb)));
                }
            list.Sort((x, y) => x.Key.CompareTo(y.Key));
            foreach (var kv in list) kv.Value();

            // 5. foreground details
            foreach (var a in room.Anims) if (a.Z == "front" && (a.Tods & bit) != 0) DrawAnim(fb, a, t, oy);
            foreach (var m in room.Movers) if (m.Z == "front" && (m.Tods & bit) != 0) DrawMover(fb, m, t, oy);

            // 6. animated ambient light: flickering lamps, breathing sun shafts, drifting dust
            foreach (var l in room.Lights)
            {
                if ((l.Tods & bit) == 0) continue;
                float k = l.A * (1 - l.Flicker * Noise(t * l.Rate * 3 + l.Seed)) * (0.94f + 0.06f * (float)Math.Sin(t * l.Rate + l.Seed));
                fb.AddGlow(l.X, l.Y + oy, l.Rx, l.Ry, l.Color, k, l.Bands);
            }
            foreach (var b in room.Beams)
            {
                if ((b.Tods & bit) == 0) continue;
                float cloud = b.Sweep != 0 ? 0.85f + 0.15f * Noise(t * 0.7f + b.Seed) // spotlights hold steady
                    : 0.55f + 0.45f * Noise(t * 0.12f + b.Seed);                            // passing clouds dim the sun
                var pts = new int[b.Pts.Length];
                int minY = int.MaxValue;
                for (int i = 1; i < pts.Length; i += 2) minY = Math.Min(minY, b.Pts[i]);
                // a sweeping beam swings its far end (every vertex below the top) from side to side
                int swing = (int)Math.Round(Math.Sin(t * b.Rate + b.Seed) * b.Sweep);
                for (int i = 0; i < pts.Length; i += 2)
                {
                    pts[i] = b.Pts[i] + (b.Pts[i + 1] > minY + 4 ? swing : 0);
                    pts[i + 1] = b.Pts[i + 1] + oy;
                }
                fb.AddPoly(pts, b.Color, b.Top * cloud, b.Bottom * cloud);
                if (b.Motes > 0) DrawMotes(fb, pts, b, t, cloud);
            }
            return true;
        }

        static void DrawMotes(Framebuffer fb, int[] pts, StageRoom.Beam b, float t, float bright)
        {
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            for (int i = 0; i < pts.Length; i += 2) { minX = Math.Min(minX, pts[i]); maxX = Math.Max(maxX, pts[i]); minY = Math.Min(minY, pts[i + 1]); maxY = Math.Max(maxY, pts[i + 1]); }
            int w = maxX - minX, h = maxY - minY;
            if (w <= 0 || h <= 0) return;
            for (int i = 0; i < b.Motes; i++)
            {
                float sx = Hash(i * 1.7f + b.Seed), sy = Hash(i * 3.1f + b.Seed);
                float x = minX + ((sx * w + (float)Math.Sin(t * 0.4f + i) * 6 + t * 1.5f) % w + w) % w;
                float y = minY + ((sy * h + t * (2 + i % 3)) % h + h) % h;
                if (!Inside(pts, x, y)) continue;
                fb.AddGlow((int)x, (int)y, 1, 1, b.MoteColor, 0.5f * bright * (0.6f + 0.4f * Noise(t * 2 + i)), 2);
            }
        }

        static bool Inside(int[] p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Length / 2 - 1; i < p.Length / 2; j = i++)
            {
                float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                if (((yi > y) != (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) c = !c;
            }
            return c;
        }

        static readonly Dictionary<string, Sprite> actorCache = new Dictionary<string, Sprite>();

        /// <summary>How tall (in pixels, even) a person standing with their feet at y should be drawn.</summary>
        public static int FigureHeight(StageRoom room, int y)
        {
            float t = (y - room.PerspY0) / (room.PerspY1 - room.PerspY0);
            float h = room.PerspH0 + (room.PerspH1 - room.PerspH0) * t;
            int hi = (int)Math.Round(Math.Max(48, Math.Min(78, h)) / 2) * 2;
            return hi;
        }

        static readonly int[] SunX = { 392, 96, 80, 400 };   // moon / sun positions in the sky art, by time of day

        /// <summary>
        /// Which side the main light falls from for someone standing at x: +1 from the right, -1 from
        /// the left. Lamps that are on, sun shafts and (by day) the windows all pull towards them.
        /// </summary>
        public static int LightSide(StageRoom room, int tod, int x)
        {
            if (!room.lightSources.TryGetValue(tod, out var src))
            {
                src = new List<float[]>();
                int bit = 1 << tod;
                foreach (var l in room.Lights) if ((l.Tods & bit) != 0) src.Add(new float[] { l.X, l.A * (l.Rx + l.Ry) / 40f });
                foreach (var b in room.Beams)
                {
                    if ((b.Tods & bit) == 0 || b.Top <= 0.003f) continue;
                    int minY = int.MaxValue; float sx = 0; int n = 0;
                    for (int i = 1; i < b.Pts.Length; i += 2) minY = Math.Min(minY, b.Pts[i]);
                    for (int i = 0; i < b.Pts.Length; i += 2) if (b.Pts[i + 1] <= minY + 4) { sx += b.Pts[i]; n++; }
                    if (n > 0) src.Add(new float[] { sx / n, b.Top * 10 });
                }
                if (room.Outdoor) src.Add(new float[] { SunX[tod], 2f });
                else if (room.HasHole && (tod == 1 || tod == 2)) src.Add(new float[] { room.Hole.X + room.Hole.W / 2f, 1.2f });
                room.lightSources[tod] = src;
            }
            float sum = 0;
            foreach (var p in src) sum += p[1] * Math.Sign(p[0] - x) / (1 + Math.Abs(p[0] - x) / 150f);
            return sum >= 0 ? 1 : -1;
        }

        /// <summary>A character frame tinted to sit in the room's light at this time of day (cached).</summary>
        public static Sprite ActorSprite(string key, Sprite src, int tod)
        {
            string k = key + "|" + tod;
            if (tod == 2) return src;
            if (actorCache.TryGetValue(k, out var s)) return s;
            if (actorCache.Count > 400) actorCache.Clear();
            ActorTint(tod, out float r, out float g, out float b);
            s = src.Tint(r, g, b);
            actorCache[k] = s;
            return s;
        }

        /// <summary>Clock hands showing the in-game time (wall clocks in the art have blank faces).</summary>
        public static void ClockHands(Framebuffer fb, int cx, int cy, int r, int minuteOfDay, uint col)
        {
            double mAng = (minuteOfDay % 60) / 60.0 * Math.PI * 2 - Math.PI / 2;
            double hAng = (minuteOfDay % 720) / 720.0 * Math.PI * 2 - Math.PI / 2;
            fb.Line(cx, cy, cx + (int)Math.Round(Math.Cos(hAng) * r * 0.5), cy + (int)Math.Round(Math.Sin(hAng) * r * 0.5), col);
            fb.Line(cx, cy, cx + (int)Math.Round(Math.Cos(mAng) * r * 0.8), cy + (int)Math.Round(Math.Sin(mAng) * r * 0.8), col);
        }

        /// <summary>A wall TV tuned to the business channel: index chart, price and a headline crawl.</summary>
        public static void MarketTv(Framebuffer fb, World w, float t, RectI r)
        {
            fb.PushClip(r);
            fb.Fill(r.X, r.Y, r.W, r.H, Pal.Navy);
            var hist = w.Market.MainIndexHist;
            int n = Math.Min(hist.Count, 40);
            if (n >= 2)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = hist.Count - n; i < hist.Count; i++) { lo = Math.Min(lo, hist[i]); hi = Math.Max(hi, hist[i]); }
                if (hi - lo < 1e-3f) hi = lo + 1;
                int ch = r.H - 18, cy = r.Y + 9;
                bool up = hist[hist.Count - 1] >= hist[hist.Count - n];
                int px = -1, py = 0;
                for (int i = 0; i < n; i++)
                {
                    int x = r.X + 2 + i * (r.W - 4) / (n - 1);
                    int y = cy + ch - (int)((hist[hist.Count - n + i] - lo) / (hi - lo) * ch);
                    if (px >= 0) fb.Line(px, py, x, y, up ? Pal.Lime : Pal.Red);
                    px = x; py = y;
                }
            }
            fb.Fill(r.X, r.Y, r.W, 8, Pal.DarkRed);
            Txt.Draw(fb, "LIVE", r.X + 2, r.Y + 1, (int)(t * 2) % 2 == 0 ? Pal.White : Pal.Salmon, Fonts.Small);
            Txt.Draw(fb, Fmt.F(w.Market.MainIndex, "0.0"), r.X + 22, r.Y + 1, Pal.Yellow, Fonts.Small);
            fb.Fill(r.X, r.Bottom - 8, r.W, 8, Pal.Ink);
            string head = w.News.Count > 0 ? w.News[w.News.Count - 1].Text.ToUpperInvariant() : "MARKETS QUIET TODAY";
            int tw = Txt.Width(head, Fonts.Small) + 30;
            Txt.Draw(fb, head, r.Right - (int)(t * 18) % (tw + r.W), r.Bottom - 7, Pal.Silver, Fonts.Small);
            fb.PopClip();
        }

        /// <summary>Spot assignment: characters who belong somewhere (staff behind counters) get it first.</summary>
        public static Dictionary<string, StageSpot> AssignSpots(StageRoom room, List<string> ids)
        {
            var result = new Dictionary<string, StageSpot>();
            var free = new List<StageSpot>(room.Spots);
            foreach (var id in ids)
            {
                var own = free.Find(s => s.Who != null && Array.IndexOf(s.Who, id) >= 0);
                if (own != null) { result[id] = own; free.Remove(own); }
            }
            var open = free.FindAll(s => s.Who == null || s.Who.Length == 0);
            int k = 0;
            foreach (var id in ids)
            {
                if (result.ContainsKey(id)) continue;
                if (k < open.Count) result[id] = open[k++];
            }
            return result;
        }
    }
}
