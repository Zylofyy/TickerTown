using System;
using System.Collections.Generic;

namespace TickerTown
{
    public enum Btn { Normal, Primary, Danger, Gold, Ghost, Tab, TabOn, Blue }
    public enum PanelStyle { Dark, Darker, Paper, Screen, Glass }

    public sealed class ScrollState
    {
        public float Y, Vel;
        public int ContentH, ViewH;
        public void Reset() { Y = 0; Vel = 0; }
        public void ScrollTo(int y) { Y = y; Clamp(); }
        public void Clamp()
        {
            float max = Math.Max(0, ContentH - ViewH);
            if (Y < 0) { Y = 0; Vel = 0; }
            if (Y > max) { Y = max; Vel = 0; }
        }
    }

    /// <summary>Immediate-mode pixel UI. Widgets draw and return interaction results in the same call.</summary>
    public sealed class Ui
    {
        public readonly Framebuffer Fb;
        public readonly InputState In;
        public bool Interactive = true;
        public Action<Sfx> Sound;
        public float Time; // seconds since boot, for blinking etc.

        /// <summary>When true, every interactive widget records its label and rect (used by automated UI tests).</summary>
        public bool Record;
        public readonly List<KeyValuePair<string, RectI>> Recorded = new List<KeyValuePair<string, RectI>>();

        void Rec(string label, RectI r)
        {
            if (Record && Interactive && label != null) Recorded.Add(new KeyValuePair<string, RectI>(label, r));
        }

        public Ui(Framebuffer fb, InputState input) { Fb = fb; In = input; }

        bool PointerInClip => Fb.Clip.Contains(In.X, In.Y);

        public bool Hit(RectI r)
        {
            return Interactive && !In.Consumed && In.Released && In.DragMax < 7
                && r.Contains(In.X, In.Y) && r.Contains(In.PressX, In.PressY) && PointerInClip;
        }

        public bool Held(RectI r)
        {
            return Interactive && In.Down && In.DragMax < 7 && r.Contains(In.PressX, In.PressY) && r.Contains(In.X, In.Y) && PointerInClip;
        }

        public bool Hover(RectI r) => Interactive && In.HasHover && !In.Down && r.Contains(In.X, In.Y) && PointerInClip;

        /// <summary>Swallows presses inside r (for modal panels drawn above other widgets).</summary>
        public void Block(RectI r)
        {
            if (Interactive && r.Contains(In.PressX, In.PressY) && (In.Released || In.Down)) In.Consumed = true;
        }

        public void Consume() { In.Consumed = true; }

        // ---------------- panels ----------------

        public void Panel(RectI r, PanelStyle style = PanelStyle.Dark)
        {
            var fb = Fb;
            switch (style)
            {
                case PanelStyle.Dark:
                    fb.RoundFill(r.X, r.Y, r.W, r.H, Pal.Ink);
                    fb.Fill(r.X + 1, r.Y + 1, r.W - 2, r.H - 2, Pal.Navy);
                    fb.HLine(r.X + 2, r.Y + 1, r.W - 4, Pal.Slate);
                    break;
                case PanelStyle.Darker:
                    fb.RoundFill(r.X, r.Y, r.W, r.H, Pal.Slate);
                    fb.Fill(r.X + 1, r.Y + 1, r.W - 2, r.H - 2, Pal.Ink);
                    break;
                case PanelStyle.Paper:
                    fb.RoundFill(r.X, r.Y, r.W, r.H, Pal.DarkBrown);
                    fb.Fill(r.X + 1, r.Y + 1, r.W - 2, r.H - 2, Pal.Beige);
                    fb.HLine(r.X + 1, r.Bottom - 2, r.W - 2, Pal.Tan);
                    fb.VLine(r.Right - 2, r.Y + 1, r.H - 2, Pal.Tan);
                    break;
                case PanelStyle.Screen:
                    fb.RoundFill(r.X, r.Y, r.W, r.H, Pal.Steel);
                    fb.Fill(r.X + 1, r.Y + 1, r.W - 2, r.H - 2, Pal.Ink);
                    break;
                case PanelStyle.Glass:
                    fb.FillBlend(r.X, r.Y, r.W, r.H, Pal.Ink, 200);
                    fb.RoundBox(r.X, r.Y, r.W, r.H, Pal.Slate);
                    break;
            }
        }

        public void Divider(int x, int y, int w) { Fb.HLine(x, y, w, Pal.Slate); }

        // ---------------- buttons ----------------

        static void Colors(Btn style, bool enabled, out uint face, out uint hi, out uint lo, out uint text)
        {
            if (!enabled) { face = Pal.Navy; hi = Pal.Slate; lo = Pal.Ink; text = Pal.Steel; return; }
            switch (style)
            {
                case Btn.Primary: face = Pal.Green; hi = Pal.Lime; lo = Pal.Forest; text = Pal.White; break;
                case Btn.Danger: face = Pal.DarkRed; hi = Pal.Red; lo = Pal.Umber; text = Pal.White; break;
                case Btn.Gold: face = Pal.Gold; hi = Pal.Yellow; lo = Pal.Copper; text = Pal.Ink; break;
                case Btn.Blue: face = Pal.DeepBlue; hi = Pal.Blue; lo = Pal.Navy; text = Pal.White; break;
                case Btn.Ghost: face = Pal.Clear; hi = Pal.Clear; lo = Pal.Clear; text = Pal.Silver; break;
                case Btn.Tab: face = Pal.Ink; hi = Pal.Navy; lo = Pal.Ink; text = Pal.Gray; break;
                case Btn.TabOn: face = Pal.Slate; hi = Pal.Steel; lo = Pal.Slate; text = Pal.White; break;
                default: face = Pal.Slate; hi = Pal.Steel; lo = Pal.Ink; text = Pal.White; break;
            }
        }

        public bool Button(RectI r, string label, Btn style = Btn.Normal, bool enabled = true, Sprite icon = null, BitmapFont font = null, string id = null)
        {
            bool held = enabled && Held(r);
            bool hit = enabled && Hit(r);
            bool hover = enabled && Hover(r);
            if (enabled) Rec(id ?? label, r);
            DrawButton(r, label, style, enabled, held, hover, icon, font);
            if (hit) { Sound?.Invoke(Sfx.Click); In.Consumed = true; }
            return hit;
        }

        public void DrawButton(RectI r, string label, Btn style, bool enabled, bool held, bool hover, Sprite icon, BitmapFont font)
        {
            var fb = Fb;
            font = font ?? Fonts.Main;
            Colors(style, enabled, out uint face, out uint hi, out uint lo, out uint text);
            int dy = held ? 1 : 0;
            if (style == Btn.Ghost)
            {
                fb.RoundBox(r.X, r.Y + dy, r.W, r.H, hover || held ? Pal.Silver : Pal.Steel);
                if (held) fb.FillBlend(r.X + 1, r.Y + 1 + dy, r.W - 2, r.H - 2, Pal.White, 30);
            }
            else if (style == Btn.Tab || style == Btn.TabOn)
            {
                fb.Fill(r.X, r.Y, r.W, r.H, face);
                if (style == Btn.TabOn) fb.HLine(r.X, r.Y, r.W, Pal.Gold);
                else if (hover) fb.HLine(r.X, r.Y, r.W, Pal.Steel);
            }
            else
            {
                fb.RoundFill(r.X, r.Y + dy, r.W, r.H - (held ? 1 : 0), Pal.Ink);
                fb.Fill(r.X + 1, r.Y + 1 + dy, r.W - 2, r.H - 3, face);
                if (!held) fb.HLine(r.X + 1, r.Bottom - 2, r.W - 2, lo);
                fb.HLine(r.X + 2, r.Y + 1 + dy, r.W - 4, hi);
                if (hover) fb.FillBlend(r.X + 1, r.Y + 2 + dy, r.W - 2, r.H - 4, Pal.White, 28);
            }

            int contentW = (label != null ? font.Measure(label) : 0) + (icon != null ? icon.W + (string.IsNullOrEmpty(label) ? 0 : 3) : 0);
            int cx = r.X + (r.W - contentW) / 2;
            int textH = font == Fonts.Small ? 5 : 7;
            int cy = r.Y + (r.H - (style == Btn.Tab || style == Btn.TabOn ? 0 : 1) - textH) / 2 + dy;
            if (icon != null)
            {
                fb.Draw(icon, cx, r.Y + (r.H - 1 - icon.H) / 2 + dy);
                cx += icon.W + 3;
            }
            if (!string.IsNullOrEmpty(label)) font.Draw(fb, label, cx, cy, text);
        }

        /// <summary>Invisible hit area (for clickable scene objects). Optionally draws a hover/press highlight.</summary>
        public bool Area(RectI r, bool highlight = false, string label = null)
        {
            Rec(label, r);
            bool hit = Hit(r);
            if (highlight && (Held(r) || Hover(r))) Fb.FillBlend(r.X, r.Y, r.W, r.H, Pal.White, 30);
            if (hit) { Sound?.Invoke(Sfx.Click); In.Consumed = true; }
            return hit;
        }

        public int Tabs(RectI r, string[] labels, int selected, BitmapFont font = null)
        {
            int n = labels.Length;
            int x = r.X;
            for (int i = 0; i < n; i++)
            {
                int w = (r.W - (x - r.X)) / (n - i);
                var tr = new RectI(x, r.Y, w - 1, r.H);
                if (Button(tr, labels[i], i == selected ? Btn.TabOn : Btn.Tab, true, null, font)) selected = i;
                x += w;
            }
            return selected;
        }

        /// <summary>A "- value +" stepper; returns the delta pressed (-1, 0, +1).</summary>
        public int Stepper(RectI r, string value, bool canDec = true, bool canInc = true)
        {
            int d = 0;
            int bw = Math.Min(16, r.H + 2);
            if (Button(new RectI(r.X, r.Y, bw, r.H), "-", Btn.Normal, canDec)) d = -1;
            if (Button(new RectI(r.Right - bw, r.Y, bw, r.H), "+", Btn.Normal, canInc)) d = 1;
            Fb.Fill(r.X + bw + 1, r.Y, r.W - 2 * bw - 2, r.H - 1, Pal.Ink);
            Txt.Center(Fb, value, r.X + r.W / 2, r.Y + (r.H - 8) / 2, Pal.White);
            return d;
        }

        public bool Toggle(RectI r, string label, bool on)
        {
            if (Button(r, (on ? "[x] " : "[ ] ") + label, on ? Btn.Blue : Btn.Normal)) return !on;
            return on;
        }

        public void Bar(RectI r, float t, uint fill, uint back = 0)
        {
            t = Math.Max(0, Math.Min(1, t));
            Fb.Fill(r, back == 0 ? Pal.Ink : back);
            int w = (int)Math.Round((r.W - 2) * t);
            if (w > 0)
            {
                Fb.Fill(r.X + 1, r.Y + 1, w, r.H - 2, fill);
                Fb.HLine(r.X + 1, r.Y + 1, w, Pal.Mix(fill, Pal.White, 0.35f));
            }
        }

        /// <summary>Five hearts representing a 0-100 relationship score.</summary>
        public void Hearts(int x, int y, int rel)
        {
            for (int i = 0; i < 5; i++)
            {
                int v = rel - i * 20;
                var spr = v >= 20 ? Icons.HeartFull : v >= 8 ? Icons.HeartHalf : Icons.HeartEmpty;
                Fb.Draw(spr, x + i * 8, y);
            }
        }

        public void Label(int x, int y, string s, uint c, BitmapFont font = null) => Txt.Draw(Fb, s, x, y, c, font);

        // ---------------- scrolling ----------------

        /// <summary>Begins a scroll viewport; returns the y offset to subtract from content. Call EndScroll after.</summary>
        public int BeginScroll(RectI view, ScrollState st, int contentH, float dt)
        {
            st.ContentH = contentH; st.ViewH = view.H;
            if (Interactive)
            {
                if (In.Down && view.Contains(In.PressX, In.PressY) && In.DragMax >= 5)
                {
                    st.Y -= In.DY;
                    st.Vel = dt > 0 ? -In.DY / dt : 0;
                }
                else if (!In.Down)
                {
                    if (Math.Abs(st.Vel) > 5) { st.Y += st.Vel * dt; st.Vel *= (float)Math.Pow(0.03, dt); }
                    else st.Vel = 0;
                }
                if (In.Wheel != 0 && view.Contains(In.X, In.Y)) { st.Y -= In.Wheel * 20; st.Vel = 0; }
            }
            st.Clamp();
            Fb.PushClip(view);
            return (int)Math.Round(st.Y);
        }

        public void EndScroll(RectI view, ScrollState st)
        {
            Fb.PopClip();
            if (st.ContentH > st.ViewH)
            {
                int trackH = view.H - 2;
                int thumbH = Math.Max(8, trackH * st.ViewH / st.ContentH);
                int thumbY = view.Y + 1 + (int)((trackH - thumbH) * (st.Y / Math.Max(1, st.ContentH - st.ViewH)));
                Fb.Fill(view.Right - 2, view.Y + 1, 1, trackH, Pal.Navy);
                Fb.Fill(view.Right - 2, thumbY, 1, thumbH, Pal.Steel);
            }
        }
    }
}
