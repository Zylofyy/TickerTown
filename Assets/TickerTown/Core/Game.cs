using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Services the host engine (Unity or the headless runner) provides to the game core.</summary>
    public interface IPlatform
    {
        string Load(string key);              // null if missing
        void Save(string key, string data);
        void Delete(string key);
        void PlaySfx(Sfx s);
        /// <summary>Starts (or resumes) the shuffled lo-fi playlist, or pauses it.</summary>
        void SetMusic(bool on);
        /// <summary>Skips to the next track in the shuffle.</summary>
        void NextTrack();
        /// <summary>Title of the track playing now, or null.</summary>
        string NowPlaying { get; }
        void Quit();
        /// <summary>Bytes of a bundled art asset (Resources/TTArt/&lt;name&gt;.bytes), or null.</summary>
        byte[] LoadAsset(string name);
    }

    public sealed class Settings
    {
        public bool Sound = true, Music = true;
        public int TextSpeed = 1; // 0 slow, 1 normal, 2 instant

        public JNode ToJson() => JNode.NewObj().Set("snd", Sound).Set("mus", Music).Set("ts", TextSpeed);
        public static Settings FromJson(JNode o) => new Settings { Sound = o["snd"].B(true), Music = o["mus"].B(true), TextSpeed = o["ts"].I(1) };
    }

    public abstract class Scene
    {
        public Game G;
        public World W => G.World;
        public virtual bool IsOverlay => false;
        public virtual bool PausesClock => false;
        /// <summary>True if story cutscenes / chapter cards may interrupt this scene.</summary>
        public virtual bool AllowsInterrupts => false;
        public virtual void Enter() { }
        public virtual void Exit() { }
        public abstract void Frame(Ui ui, float dt);
        /// <summary>Handle the back button. Return true if handled.</summary>
        public virtual bool OnBack() { G.Pop(); return true; }
    }

    /// <summary>Top-level game: owns the framebuffer, input, scene stack, world and save slots.</summary>
    public sealed class Game
    {
        public const int W = 480, H = 270;
        public const float MinutesPerSecond = 2f;
        public static readonly float[] SpeedMult = { 0, 1, 3, 6 };
        public const int Slots = 3;

        public readonly Framebuffer Fb = new Framebuffer(W, H);
        public readonly InputState Input = new InputState();
        public readonly Ui Ui;
        public readonly IPlatform Platform;
        public World World;
        public Settings Settings = new Settings();
        public int Slot = 0;
        public int Speed = 1;
        public float Time;

        readonly List<Scene> stack = new List<Scene>();
        float fade;          // 0..1 black overlay
        int fadeDir;         // +1 fading out, -1 fading in
        Action fadeAction;
        public bool Transitioning => fadeDir != 0;

        public Game(IPlatform platform)
        {
            Platform = platform;
            ArtStore.Loader = platform.LoadAsset;
            ArtStore.Reset();
            Ui = new Ui(Fb, Input);
            Ui.Sound = s => PlaySfx(s);
            var st = platform.Load("settings");
            if (st != null) { try { Settings = Settings.FromJson(JNode.Parse(st)); } catch { } }
            platform.SetMusic(Settings.Music);
            Push(new TitleScene());
        }

        public Scene Top => stack.Count > 0 ? stack[stack.Count - 1] : null;
        public int Depth => stack.Count;

        public void PlaySfx(Sfx s) { if (Settings.Sound) Platform.PlaySfx(s); }

        // ---------------------------------------------------------------- scene stack

        public void Push(Scene s)
        {
            s.G = this;
            stack.Add(s);
            s.Enter();
        }

        public void Pop()
        {
            if (stack.Count == 0) return;
            var s = stack[stack.Count - 1];
            stack.RemoveAt(stack.Count - 1);
            s.Exit();
        }

        public void PopTo<T>() where T : Scene
        {
            while (stack.Count > 1 && !(Top is T)) Pop();
        }

        public bool Contains<T>() where T : Scene
        {
            foreach (var s in stack) if (s is T) return true;
            return false;
        }

        /// <summary>Replaces the whole stack with a scene, with a fade.</summary>
        public void SwitchTo(Scene s, bool doFade = true)
        {
            Action a = () =>
            {
                while (stack.Count > 0) Pop();
                Push(s);
            };
            if (doFade) FadeThen(a); else a();
        }

        public void FadeThen(Action a)
        {
            if (fadeDir != 0) { fadeAction += a; return; }
            fadeAction = a;
            fadeDir = 1;
        }

        // ---------------------------------------------------------------- navigation helpers

        public Scene SceneForLocation(string loc)
        {
            if (loc == "home") return new HomeScene();
            return new LocationScene(loc);
        }

        /// <summary>Travel to a location: advances the clock by the travel time and switches scenes.</summary>
        public void Travel(string to)
        {
            int minutes = Locations.TravelMinutes(World.Location, to);
            FadeThen(() =>
            {
                while (stack.Count > 0) Pop();
                Push(new TravelScene(World.Location, to, minutes));
            });
        }

        // ---------------------------------------------------------------- saving

        public string SlotKey(int slot) => "save" + slot;

        public void Save()
        {
            if (World == null) return;
            try
            {
                Platform.Save(SlotKey(Slot), World.ToJson().ToString());
                var meta = JNode.NewObj().Set("name", World.PlayerName).Set("date", Cal.ShortDate(World.Day)).Set("nw", World.NetWorth())
                    .Set("saved", (double)DateTime.UtcNow.Ticks);
                Platform.Save("meta" + Slot, meta.ToString());
            }
            catch (Exception e)
            {
                World.Notify("Save failed: " + e.Message, Pal.Red, Sfx.Error);
            }
        }

        public World LoadSlot(int slot)
        {
            var s = Platform.Load(SlotKey(slot));
            if (s == null) return null;
            try { return World.FromJson(JNode.Parse(s)); }
            catch { return null; }
        }

        public void SaveSettings() => Platform.Save("settings", Settings.ToJson().ToString());

        public void StartWorld(World w, int slot)
        {
            World = w;
            Slot = slot;
            Speed = 1;
            SwitchTo(SceneForLocation(w.Location));
        }

        /// <summary>Saves and returns to the title screen once the fade-out completes.</summary>
        public void QuitToTitle()
        {
            Save();
            FadeThen(() =>
            {
                while (stack.Count > 0) Pop();
                World = null;
                Push(new TitleScene());
            });
        }

        public void OnBackground()
        {
            if (World != null) Save();
        }

        // ---------------------------------------------------------------- frame

        public void Frame(float dt)
        {
            dt = Math.Min(dt, 0.1f);
            Time += dt;
            Ui.Time = Time;

            // fades
            if (fadeDir != 0)
            {
                fade += fadeDir * dt * 6f;
                if (fadeDir > 0 && fade >= 1)
                {
                    fade = 1;
                    var a = fadeAction; fadeAction = null;
                    a?.Invoke();
                    fadeDir = -1;
                }
                else if (fadeDir < 0 && fade <= 0) { fade = 0; fadeDir = 0; }
            }

            var top = Top;
            if (top != null && Input.Back && !Transitioning)
            {
                Input.Back = false;
                top.OnBack();
                top = Top;
            }

            // world clock (the phone drains faster while it's on screen)
            if (World != null) World.PhoneActive = top is PhoneScene;
            if (World != null && !Transitioning && !AnyPausing())
            {
                World.Advance(dt * MinutesPerSecond * SpeedMult[Speed]);
            }

            // story interruptions
            if (World != null && top != null && top.AllowsInterrupts && !Transitioning)
            {
                if (World.PendingCards.Count > 0)
                {
                    string card = World.PendingCards[0];
                    World.PendingCards.RemoveAt(0);
                    if (card == "report") Push(new ReportScene());
                    else if (card.StartsWith("chapter:")) Push(new ChapterCardScene(int.Parse(card.Substring(8))));
                }
                else if (World.PendingCutscenes.Count > 0)
                {
                    string id = World.PendingCutscenes[0];
                    var ev = Story.Find(id);
                    World.MarkDone(id);
                    if (ev != null) Push(new DialogueScene(ev.Node));
                }
            }

            // draw
            Ui.Recorded.Clear();
            Fb.ResetClip();
            Fb.Clear(Pal.Ink);
            int baseIdx = stack.Count - 1;
            while (baseIdx > 0 && stack[baseIdx].IsOverlay) baseIdx--;
            for (int i = Math.Max(0, baseIdx); i < stack.Count; i++)
            {
                var s = stack[i];
                Ui.Interactive = i == stack.Count - 1 && !Transitioning;
                Fb.ResetClip();
                s.Frame(Ui, dt);
            }
            Ui.Interactive = false;
            Fb.ResetClip();
            DrawToasts(dt);
            if (fade > 0) Fb.FillBlend(0, 0, W, H, Pal.Ink, (int)(Math.Min(1, fade) * 255));

            // audio + autosave
            if (World != null)
            {
                foreach (var s in World.SfxQueue) PlaySfx(s);
                World.SfxQueue.Clear();
                if (World.AutosaveRequested) { World.AutosaveRequested = false; Save(); }
            }
            Input.ClearKeys();
        }

        bool AnyPausing()
        {
            foreach (var s in stack) if (s.PausesClock) return true;
            return false;
        }

        void DrawToasts(float dt)
        {
            if (World == null) return;
            var toasts = World.Toasts;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                toasts[i].Age += dt;
                if (toasts[i].Age > 4.5f) toasts.RemoveAt(i);
            }
            int y = H - 38;
            int shown = 0;
            for (int i = toasts.Count - 1; i >= 0 && shown < 3; i--, shown++)
            {
                var t = toasts[i];
                string txt = Txt.Fit(t.Text, 300);
                int w = Txt.Width(txt) + 12;
                int x = (W - w) / 2;
                float slide = Math.Min(1, t.Age * 8);
                int yy = y - (int)((1 - slide) * -12);
                int alpha = t.Age > 4f ? (int)((4.5f - t.Age) * 2 * 230) : 230;
                Fb.FillBlend(x, yy - 1, w, 12, Pal.Ink, alpha);
                Fb.FillBlend(x, yy - 1, 2, 12, t.Color, alpha);
                if (alpha > 120) Txt.Draw(Fb, txt, x + 7, yy + 1, t.Color);
                y -= 14;
            }
        }
    }
}
