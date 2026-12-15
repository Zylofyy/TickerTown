using System;
using Android.Content;
using Android.Graphics;
using Android.Runtime;
using Android.Views;
using Java.Nio;

namespace TickerTown.Droid
{
    /// <summary>
    /// Runs the game on the UI thread once per display frame, uploads the 480x270 framebuffer into a bitmap and
    /// draws it scaled (nearest-neighbour) inside the screen's safe area. Touches are converted to logical pixels.
    /// </summary>
    public sealed class GameView : View, Choreographer.IFrameCallback
    {
        readonly Game game;
        readonly Bitmap bitmap;
        readonly ByteBuffer pixels;
        readonly IntPtr pixelsAddr;
        readonly Android.Graphics.Paint paint = new Android.Graphics.Paint { FilterBitmap = false, Dither = false, AntiAlias = false };
        readonly Rect src = new Rect(0, 0, Game.W, Game.H);
        Rect dst = new Rect(0, 0, Game.W, Game.H);
        float scale = 1;
        long lastFrameNanos;
        bool running;

        // touch state gathered between frames
        float touchX = -1, touchY = -1;
        bool touchDown, downEdge, upEdge;
        public bool BackPending;
        string typed = "";
        bool backspace, enter;

        static readonly Color Border = Color.Rgb(24, 20, 37);

        public GameView(Context context, Game game) : base(context)
        {
            this.game = game;
            bitmap = Bitmap.CreateBitmap(Game.W, Game.H, Bitmap.Config.Argb8888);
            pixels = ByteBuffer.AllocateDirect(Game.W * Game.H * 4);
            pixels.Order(ByteOrder.NativeOrder());
            pixelsAddr = JNIEnv.GetDirectBufferAddress(pixels.Handle);
            Focusable = true;
            FocusableInTouchMode = true;
            KeepScreenOn = true;
        }

        public void Start()
        {
            if (running) return;
            running = true;
            lastFrameNanos = 0;
            Choreographer.Instance.PostFrameCallback(this);
        }

        public void Stop()
        {
            running = false;
            Choreographer.Instance.RemoveFrameCallback(this);
        }

        public void DoFrame(long frameTimeNanos)
        {
            if (!running) return;
            float dt = lastFrameNanos == 0 ? 1 / 60f : (frameTimeNanos - lastFrameNanos) / 1e9f;
            lastFrameNanos = frameTimeNanos;
            dt = Math.Max(0, Math.Min(0.1f, dt));
            try
            {
                FeedInput(dt);
                game.Frame(dt);
                Upload();
            }
            catch (Exception e)
            {
                // Keep the app alive; the core is defensive but a crash here would lose the session.
                Android.Util.Log.Error("TickerTown", e.ToString());
            }
            Invalidate();
            Choreographer.Instance.PostFrameCallback(this);
        }

        unsafe void Upload()
        {
            // The framebuffer stores R,G,B,A bytes in memory, which is exactly ARGB_8888's in-memory layout.
            fixed (uint* p = game.Fb.Px)
            {
                long bytes = (long)Game.W * Game.H * 4;
                System.Buffer.MemoryCopy(p, (void*)pixelsAddr, bytes, bytes);
            }
            pixels.Rewind();
            bitmap.CopyPixelsFromBuffer(pixels);
        }

        void FeedInput(float dt)
        {
            var inp = game.Input;
            int lx = touchX < 0 ? -1 : (int)Math.Floor((touchX - dst.Left) / scale);
            int ly = touchY < 0 ? -1 : (int)Math.Floor((touchY - dst.Top) / scale);
            inp.HasHover = false;
            inp.Feed(touchDown, lx, ly, downEdge, upEdge, dt);
            downEdge = upEdge = false;
            if (BackPending) { inp.Back = true; BackPending = false; }
            if (typed.Length > 0) { inp.Text += typed; typed = ""; }
            if (backspace) { inp.Backspace = true; backspace = false; }
            if (enter) { inp.Enter = true; enter = false; }
        }

        protected override void OnSizeChanged(int w, int h, int oldw, int oldh)
        {
            base.OnSizeChanged(w, h, oldw, oldh);
            ComputeDisplayRect();
        }

        public override WindowInsets OnApplyWindowInsets(WindowInsets insets)
        {
            var r = base.OnApplyWindowInsets(insets);
            ComputeDisplayRect();
            return r;
        }

        /// <summary>Largest centred rect inside the safe area, preferring crisp integer scales (same rule as the Unity host).</summary>
        void ComputeDisplayRect()
        {
            int w = Width, h = Height;
            if (w <= 0 || h <= 0) return;
            int l = 0, t = 0, r = 0, b = 0;
            if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.P)
            {
                var cut = RootWindowInsets?.DisplayCutout;
                if (cut != null) { l = cut.SafeInsetLeft; t = cut.SafeInsetTop; r = cut.SafeInsetRight; b = cut.SafeInsetBottom; }
            }
            float sw = w - l - r, sh = h - t - b;
            float s = Math.Min(sw / Game.W, sh / Game.H);
            float si = (float)Math.Floor(s);
            if (si >= 1 && (s - si < 0.34f || si >= 4)) s = si;
            int dw = (int)Math.Round(Game.W * s), dh = (int)Math.Round(Game.H * s);
            int x = l + (int)((sw - dw) / 2), y = t + (int)((sh - dh) / 2);
            dst = new Rect(x, y, x + dw, y + dh);
            scale = s;
        }

        protected override void OnDraw(Android.Graphics.Canvas canvas)
        {
            canvas.DrawColor(Border);
            canvas.DrawBitmap(bitmap, src, dst, paint);
        }

        public override bool OnTouchEvent(MotionEvent e)
        {
            switch (e.ActionMasked)
            {
                case MotionEventActions.Down:
                    touchX = e.GetX(); touchY = e.GetY();
                    touchDown = true; downEdge = true;
                    break;
                case MotionEventActions.Move:
                    if (e.PointerCount > 0) { touchX = e.GetX(0); touchY = e.GetY(0); }
                    break;
                case MotionEventActions.Up:
                case MotionEventActions.Cancel:
                    touchX = e.GetX(); touchY = e.GetY();
                    touchDown = false; upEdge = true;
                    break;
            }
            return true;
        }

        public override bool OnKeyDown([GeneratedEnum] Keycode keyCode, KeyEvent e)
        {
            if (keyCode == Keycode.Del) { backspace = true; return true; }
            if (keyCode == Keycode.Enter) { enter = true; return true; }
            if (keyCode == Keycode.Escape) { BackPending = true; return true; }
            if (keyCode == Keycode.Space && game.World != null && !(game.Top is TextEntryScene)) { game.Speed = game.Speed == 0 ? 1 : 0; return true; }
            int c = e.UnicodeChar;
            if (c >= 32 && c < 127) { typed += (char)c; return true; }
            return base.OnKeyDown(keyCode, e);
        }
    }
}
