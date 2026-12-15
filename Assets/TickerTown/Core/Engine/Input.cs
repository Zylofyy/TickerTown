using System;

namespace TickerTown
{
    /// <summary>
    /// Platform-neutral pointer/keyboard state in logical (framebuffer) pixels.
    /// The host feeds raw state each frame via <see cref="Feed"/>; edges and drag tracking are derived here.
    /// </summary>
    public sealed class InputState
    {
        public int X = -1, Y = -1;
        public bool Down, Pressed, Released;
        public int PressX, PressY;
        public int DragMax;          // max distance from the press point while held
        public int DX, DY;           // movement since the previous frame while held
        public int Wheel;            // mouse wheel notches (+ = scroll up)
        public bool Back;            // Android back / Escape
        public string Text = "";     // characters typed this frame (desktop convenience)
        public bool Backspace, Enter;
        public bool Consumed;        // set by widgets that swallow the current press
        public bool HasHover;        // true for mouse pointers (enables hover highlights)
        public float HeldTime;       // seconds the pointer has been held

        int lastX, lastY;

        /// <summary>Feed raw pointer state. downEdge/upEdge capture presses that start and end within one frame.</summary>
        public void Feed(bool down, int x, int y, bool downEdge, bool upEdge, float dt)
        {
            Consumed = false;
            bool wasDown = Down;
            Pressed = false; Released = false;
            DX = 0; DY = 0;

            if (x >= -10000) { X = x; Y = y; }

            if ((down && !wasDown) || (downEdge && !wasDown))
            {
                Pressed = true;
                PressX = X; PressY = Y;
                DragMax = 0; HeldTime = 0;
                lastX = X; lastY = Y;
            }
            if (down || Pressed)
            {
                DX = X - lastX; DY = Y - lastY;
                lastX = X; lastY = Y;
                DragMax = Math.Max(DragMax, Math.Abs(X - PressX) + Math.Abs(Y - PressY));
                HeldTime += dt;
            }
            if ((!down && (wasDown || Pressed)) || (upEdge && Pressed))
            {
                Released = true;
            }
            Down = down && !Released;
        }

        public void ClearKeys()
        {
            Wheel = 0; Back = false; Text = ""; Backspace = false; Enter = false;
        }
    }
}
