using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>
    /// Dividend, Uncle Walt's orange tabby, who came with the apartment. She wanders the floor,
    /// eats at her bowls in the morning, naps in the sunbeam by day, sits on your desk in front of
    /// the screens, sleeps on the bed at night, and purrs when you tap her. She lives in the room's
    /// depth: her size follows how far back she is and she's sorted with the furniture.
    /// </summary>
    public sealed class HouseCat
    {
        public const string Name = "Dividend";

        enum Act { Walk, Jump, Sit, Groom, Eat, Sleep }

        readonly PetInfo pet;
        readonly Rng rng;
        float x, y, animT, timer, purr, jumpT;
        int face = 1, size, at;
        Act act = Act.Sit;
        readonly Queue<int> path = new Queue<int>();
        int target = -1;
        float jx0, jy0, jx1, jy1;
        int jumpSize0, jumpSize1;
        readonly List<float[]> hearts = new List<float[]>();

        const float WalkSpeed = 20f, JumpTime = 0.55f;

        public HouseCat(PetInfo pet, int tod, ulong seed)
        {
            this.pet = pet;
            rng = new Rng(seed);
            // start somewhere sensible for the time of day
            at = Find(tod == 0 ? "bed" : tod == 1 ? "bowl" : tod == 2 && rng.Chance(0.5) ? "sun" : "floor");
            var s = pet.Spots[at];
            x = s.X; y = s.Y; size = SizeOf(s, s.Y);
            face = s.Face != 0 ? s.Face : (rng.Chance(0.5) ? 1 : -1);
            BeginRest(tod);
        }

        int Find(string kind)
        {
            var options = new List<int>();
            for (int i = 0; i < pet.Spots.Count; i++) if (pet.Spots[i].Kind == kind) options.Add(i);
            if (options.Count == 0) for (int i = 0; i < pet.Spots.Count; i++) if (pet.Spots[i].Kind == "floor") options.Add(i);
            return options.Count == 0 ? 0 : options[rng.Range(0, options.Count)];
        }

        int SizeOf(PetSpot s, float atY) => s != null && s.Size >= 0 ? s.Size : pet.SizeAt(atY);
        bool Raised(int i) => pet.Spots[i].From >= 0;

        /// <summary>Settle into whatever this spot is for.</summary>
        void BeginRest(int tod)
        {
            var s = pet.Spots[at];
            if (s.Face != 0) face = s.Face;
            switch (s.Kind)
            {
                case "bed": act = Act.Sleep; timer = tod == 0 ? rng.Range(40, 90) : rng.Range(15, 35); break;
                case "sun": act = rng.Chance(0.6) ? Act.Sleep : Act.Groom; timer = act == Act.Sleep ? rng.Range(18, 40) : rng.Range(4, 8); break;
                case "bowl": act = Act.Eat; timer = rng.Range(4, 8); break;
                case "desk": act = Act.Sit; timer = rng.Range(8, 18); break;
                default: act = rng.Chance(0.35) ? Act.Groom : Act.Sit; timer = rng.Range(3, 9); break;
            }
            animT = 0;
        }

        /// <summary>Pick the next place to go, depending on the time of day.</summary>
        void ChooseNext(int tod)
        {
            string kind;
            double r = rng.Next();
            switch (tod)
            {
                case 0: kind = r < 0.65 ? "bed" : "floor"; break;
                case 1: kind = r < 0.35 ? "bowl" : r < 0.6 ? "sun" : r < 0.75 ? "desk" : "floor"; break;
                case 2: kind = r < 0.4 ? "sun" : r < 0.6 ? "desk" : r < 0.7 ? "bowl" : "floor"; break;
                default: kind = r < 0.3 ? "desk" : r < 0.55 ? "bed" : r < 0.65 ? "bowl" : "floor"; break;
            }
            int to = Find(kind);
            if (to == at) to = Find("floor");
            if (to == at) { BeginRest(tod); return; }
            // down from the bed or desk, across the floor, then up if the target is raised
            path.Clear();
            if (Raised(at)) path.Enqueue(pet.Spots[at].From);
            if (Raised(to)) path.Enqueue(pet.Spots[to].From);
            path.Enqueue(to);
            NextLeg();
        }

        void NextLeg()
        {
            if (path.Count == 0) return;
            target = path.Dequeue();
            if (target == at && path.Count > 0) target = path.Dequeue();
            var s = pet.Spots[target];
            bool jump = Raised(target) || Raised(at);
            if (jump)
            {
                act = Act.Jump; jumpT = 0;
                jx0 = x; jy0 = y; jx1 = s.X; jy1 = s.Y;
                jumpSize0 = size; jumpSize1 = SizeOf(s, s.Y);
            }
            else act = Act.Walk;
            face = s.X >= x ? 1 : -1;
            animT = 0;
        }

        public void Update(float dt, int tod)
        {
            animT += dt;
            if (purr > 0) purr -= dt;
            for (int i = hearts.Count - 1; i >= 0; i--) { hearts[i][2] += dt; if (hearts[i][2] > 1.6f) hearts.RemoveAt(i); }
            switch (act)
            {
                case Act.Walk:
                    {
                        var s = pet.Spots[target];
                        float dx = s.X - x, dy = s.Y - y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                        float step = WalkSpeed * dt * (0.6f + 0.4f * size / 3f);    // further away looks slower
                        if (d <= step) { x = s.X; y = s.Y; Arrive(tod); }
                        else { x += dx / d * step; y += dy / d * step; }
                        size = pet.SizeAt(y);
                        break;
                    }
                case Act.Jump:
                    {
                        jumpT += dt / JumpTime;
                        float k = Math.Min(1, jumpT);
                        x = jx0 + (jx1 - jx0) * k;
                        y = jy0 + (jy1 - jy0) * k;
                        size = k < 0.5f ? jumpSize0 : jumpSize1;
                        if (jumpT >= 1) { x = jx1; y = jy1; Arrive(tod); }
                        break;
                    }
                default:
                    if (purr <= 0) timer -= dt;
                    if (timer <= 0) ChooseNext(tod);
                    break;
            }
        }

        void Arrive(int tod)
        {
            at = target;
            size = SizeOf(pet.Spots[at], y);
            if (path.Count > 0) NextLeg();
            else BeginRest(tod);
        }

        /// <summary>Arc height of the current jump (pixels above the straight line).</summary>
        float JumpLift() => act == Act.Jump ? (float)Math.Sin(Math.Min(1, jumpT) * Math.PI) * (18 + Math.Abs(jy1 - jy0) * 0.3f) : 0;

        string Pose()
        {
            if (purr > 0) return "sit";
            switch (act)
            {
                case Act.Walk: return "walk";
                case Act.Jump: return "leap";
                case Act.Groom: return "groom";
                case Act.Eat: return "eat";
                case Act.Sleep: return "sleep";
                default: return "sit";
            }
        }

        Sprite Current(int tod, out int frames)
        {
            string anim = "cat_" + Pose() + "_" + Math.Max(0, Math.Min(pet.Lengths.Length - 1, size));
            var probe = Stage.AnimFrame(anim, 0, out frames, out float fps);
            if (probe == null) return null;
            int frame = act == Act.Sit && purr > 0 ? 6 : (int)(animT * fps);   // purring: eyes closed
            var spr = Stage.AnimFrame(anim, frame, out frames, out fps);
            return Stage.ActorSprite("cat|" + anim + "|" + (((frame % frames) + frames) % frames), spr, tod);
        }

        /// <summary>The cat as a depth-sorted actor (room coordinates, drawn at vertical offset oy).</summary>
        public StageActor Actor(int tod, int oy)
        {
            var spr = Current(tod, out _);
            if (spr == null) return null;
            float lift = JumpLift();
            int cx = (int)Math.Round(x), feet = (int)Math.Round(y);
            bool flip = face < 0;
            int len = pet.Lengths[Math.Max(0, Math.Min(pet.Lengths.Length - 1, size))];
            bool asleep = Pose() == "sleep";
            return new StageActor
            {
                X = cx, Y = feet,
                Draw = f =>
                {
                    int groundY = act == Act.Jump ? (int)Math.Round(jy0 + (jy1 - jy0) * Math.Min(1, jumpT)) : feet;
                    f.BlendEllipse(cx, groundY + oy - 1, len / 2 - (int)(lift / 6), Math.Max(1, len / 12), Pal.Ink, 100);
                    f.Draw(spr, cx - spr.W / 2, feet + oy - spr.H + 1 - (int)lift, flip);
                    if (asleep)
                        for (int i = 0; i < 2; i++)
                        {
                            float p = (animT * 0.5f + i * 0.5f) % 1;
                            Txt.Draw(f, "z", cx + (flip ? -len / 3 : len / 3) + (int)(p * 6), feet + oy - spr.H - 2 - (int)(p * 14), Pal.Mix(Pal.White, Pal.Steel, p), Fonts.Small);
                        }
                    foreach (var h in hearts)
                    {
                        int hy = (int)(h[1] - h[2] * 16);
                        if (h[2] < 1.2f || ((int)(h[2] * 10) & 1) == 0) f.Draw(Icons.HeartFull, (int)h[0] - 3, hy + oy);
                    }
                },
            };
        }

        /// <summary>Where to tap the cat (screen coordinates).</summary>
        public RectI Hit(int oy)
        {
            int len = pet.Lengths[Math.Max(0, Math.Min(pet.Lengths.Length - 1, size))];
            int h = Pose() == "sleep" ? len / 2 + 6 : len + 4;
            return new RectI((int)x - len / 2 - 4, (int)(y - JumpLift()) + oy - h, len + 8, h + 4);
        }

        /// <summary>A pat: she sits up, closes her eyes and purrs; little hearts float up.</summary>
        public void Pet()
        {
            if (act == Act.Walk) { act = Act.Sit; timer = rng.Range(3, 6); path.Clear(); at = NearestFloorSpot(); }
            purr = 2.6f;
            for (int i = 0; i < 3; i++) hearts.Add(new float[] { x + rng.Range(-6, 7), y - 10 - i * 3, -i * 0.25f });
        }

        int NearestFloorSpot()
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < pet.Spots.Count; i++)
            {
                if (Raised(i)) continue;
                float dx = pet.Spots[i].X - x, dy = pet.Spots[i].Y - y, d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        public bool Asleep => Pose() == "sleep" && purr <= 0;
    }
}
