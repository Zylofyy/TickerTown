using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace TickerTown.Droid
{
    [Activity(
        Label = "Ticker Town",
        MainLauncher = true,
        Icon = "@mipmap/ic_launcher",
        Theme = "@android:style/Theme.Black.NoTitleBar.Fullscreen",
        ScreenOrientation = ScreenOrientation.SensorLandscape,
        LaunchMode = LaunchMode.SingleTask,
        ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize
            | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation | ConfigChanges.UiMode)]
    public class MainActivity : Activity
    {
        Game game;
        GameView view;
        AndroidPlatform platform;

        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            Window.AddFlags(WindowManagerFlags.KeepScreenOn | WindowManagerFlags.Fullscreen);
            if (Build.VERSION.SdkInt >= BuildVersionCodes.P)
                Window.Attributes.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
            platform = new AndroidPlatform(this);
            game = new Game(platform);
            view = new GameView(this, game);
            SetContentView(view);
            view.RequestFocus();
            HideSystemBars();
        }

        void HideSystemBars()
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
            {
                Window.SetDecorFitsSystemWindows(false);
                var c = Window.InsetsController;
                if (c != null)
                {
                    c.Hide(WindowInsets.Type.SystemBars());
                    c.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
                }
            }
            else
            {
#pragma warning disable CS0618
                Window.DecorView.SystemUiVisibility = (StatusBarVisibility)(SystemUiFlags.ImmersiveSticky | SystemUiFlags.Fullscreen | SystemUiFlags.HideNavigation
                    | SystemUiFlags.LayoutFullscreen | SystemUiFlags.LayoutHideNavigation | SystemUiFlags.LayoutStable);
#pragma warning restore CS0618
            }
        }

        public override void OnWindowFocusChanged(bool hasFocus)
        {
            base.OnWindowFocusChanged(hasFocus);
            if (hasFocus) HideSystemBars();
        }

        protected override void OnResume()
        {
            base.OnResume();
            platform.OnResume();
            view.Start();
        }

        protected override void OnPause()
        {
            // Save whenever the app leaves the screen (home button, phone call, switching apps).
            game.OnBackground();
            view.Stop();
            platform.OnPause();
            base.OnPause();
        }

        protected override void OnDestroy()
        {
            platform.Release();
            base.OnDestroy();
        }

#pragma warning disable CS0672, CS0618
        public override void OnBackPressed()
        {
            // The game handles "back" itself (close panels, leave screens); it never exits the app this way.
            view.BackPending = true;
        }
#pragma warning restore CS0672, CS0618
    }
}
