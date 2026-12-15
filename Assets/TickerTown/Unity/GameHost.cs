using System;
using UnityEngine;

namespace TickerTown.UnityShell
{
    /// <summary>
    /// The only MonoBehaviour in the game. It runs the engine-agnostic <see cref="Game"/>, copies its
    /// 480x270 framebuffer into a point-filtered texture, draws it scaled to the screen's safe area,
    /// and feeds mouse/touch/keyboard input back in logical pixels.
    /// </summary>
    public sealed class GameHost : MonoBehaviour
    {
        Game game;
        UnityPlatform platform;
        Texture2D tex;
        uint[] upload;
        Rect displayRect;
        float scale = 1;
        Texture2D borderTex;

        static readonly Color32 BorderColor = new Color32(24, 20, 37, 255);

        /// <summary>Spawns the host automatically so pressing Play works in any scene.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
#if UNITY_2023_1_OR_NEWER
            var existing = FindAnyObjectByType<GameHost>();
#else
            var existing = FindObjectOfType<GameHost>();
#endif
            if (existing == null) new GameObject("Ticker Town").AddComponent<GameHost>();
        }

        void Awake()
        {
            if (game != null) return;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Input.multiTouchEnabled = false;
            EnsureCamera();

            tex = new Texture2D(Game.W, Game.H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "TickerTownFramebuffer",
            };
            borderTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            borderTex.SetPixel(0, 0, BorderColor);
            borderTex.Apply();
            upload = new uint[Game.W * Game.H];
            platform = new UnityPlatform(gameObject);
            game = new Game(platform);
        }

        static void EnsureCamera()
        {
            if (Camera.main != null) return;
            var go = new GameObject("Ticker Town Camera");
            DontDestroyOnLoad(go);
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BorderColor;
            cam.cullingMask = 0;
            cam.orthographic = true;
            go.tag = "MainCamera";
        }

        void ComputeDisplayRect()
        {
            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, Screen.width, Screen.height);
            float s = Mathf.Min(safe.width / Game.W, safe.height / Game.H);
            // Prefer crisp integer scaling unless it would waste a lot of screen.
            float si = Mathf.Floor(s);
            if (si >= 1 && (s - si < 0.34f || si >= 4)) s = si;
            float w = Game.W * s, h = Game.H * s;
            float x = safe.x + (safe.width - w) * 0.5f;
            float yFromBottom = safe.y + (safe.height - h) * 0.5f;
            displayRect = new Rect(Mathf.Round(x), Mathf.Round(Screen.height - yFromBottom - h), Mathf.Round(w), Mathf.Round(h));
            scale = s;
        }

        void FeedInput(float dt)
        {
            var inp = game.Input;
            Vector2 pos = Input.mousePosition;
            bool down = Input.GetMouseButton(0);
            bool downEdge = Input.GetMouseButtonDown(0);
            bool upEdge = Input.GetMouseButtonUp(0);
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                pos = t.position;
                down = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
                downEdge = t.phase == TouchPhase.Began;
                upEdge = !down;
            }
            // Unity screen coordinates have their origin at the bottom-left; the game uses top-left.
            float gx = pos.x, gy = Screen.height - pos.y;
            int lx = Mathf.FloorToInt((gx - displayRect.x) / scale);
            int ly = Mathf.FloorToInt((gy - displayRect.y) / scale);
            inp.HasHover = Input.mousePresent && Input.touchCount == 0;
            inp.Feed(down, lx, ly, downEdge, upEdge, dt);
            inp.Wheel = Mathf.RoundToInt(Input.mouseScrollDelta.y);
            if (Input.GetKeyDown(KeyCode.Escape)) inp.Back = true; // also the Android back button
            foreach (char c in Input.inputString)
            {
                if (c == '\b') inp.Backspace = true;
                else if (c == '\n' || c == '\r') inp.Enter = true;
                else inp.Text += c;
            }
            // Desktop convenience: space toggles pause.
            if (Input.GetKeyDown(KeyCode.Space) && game.World != null && !(game.Top is TextEntryScene)) game.Speed = game.Speed == 0 ? 1 : 0;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            ComputeDisplayRect();
            FeedInput(dt);
            game.Frame(dt);
            platform.Tick();

            // The framebuffer's first row is the top of the screen; texture row 0 is the bottom.
            var px = game.Fb.Px;
            for (int y = 0; y < Game.H; y++) Array.Copy(px, y * Game.W, upload, (Game.H - 1 - y) * Game.W, Game.W);
            tex.SetPixelData(upload, 0);
            tex.Apply(false);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || tex == null) return;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), borderTex);
            GUI.DrawTexture(displayRect, tex);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) game?.OnBackground();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) game?.OnBackground();
        }

        void OnApplicationQuit()
        {
            game?.OnBackground();
        }
    }
}
