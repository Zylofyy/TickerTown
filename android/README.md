# Ticker Town: native Android build (no Unity)

This folder builds an installable APK straight from the game's plain-C# core (`Assets/TickerTown/Core`), with no Unity involved.
`TickerTown.Android` is a small .NET for Android host that does what the Unity `GameHost` does:

- **`GameView`** runs the game once per display frame (Choreographer). It copies the 480x270 framebuffer into a bitmap and draws it with nearest-neighbour scaling inside the screen's safe area, using integer scales where possible. It also turns touches into game coordinates and passes physical-keyboard typing through.
- **`MainActivity`** runs fullscreen and immersive in landscape. The Android back button goes to the game's own "back". The game saves whenever it leaves the screen.
- **`AndroidPlatform`** handles saves (JSON files in the app's private storage) and audio. Sound effects and the music loop are synthesized at startup into WAV files in the cache, then played through SoundPool and MediaPlayer.

## Build

Requirements:
- .NET 8 SDK with the Android workload (`dotnet workload install android`);
- the Android SDK with `platforms;android-34` and `build-tools;34.0.0`;
- JDK 17 or 21.

```bash
ANDROID_HOME=/path/to/android-sdk android/build-apk.sh    # -> dist/TickerTown.apk
```

The APK targets Android 6.0+ (API 23) and includes arm64, 32-bit ARM and x86_64 code.

## Signing

Release builds are signed with `tickertown-sideload.keystore` (alias and both passwords: `tickertown`). Keeping the key in the project means every rebuild can install over the previous one without losing saves. It is meant for sideloading only. For the Play Store, create your own private key and point `AndroidSigningKeyStore` in the `.csproj` at it.

## Installing on a phone

1. Copy `TickerTown.apk` to the phone.
2. Open it and allow installing from that source when asked.

Or, with USB debugging enabled: `adb install -r dist/TickerTown.apk`.
