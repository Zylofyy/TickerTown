#!/usr/bin/env bash
# Builds a signed, installable APK of Ticker Town without Unity, using .NET for Android.
# Needs: .NET 8 SDK with the android workload (dotnet workload install android),
#        the Android SDK (platform 34 + build-tools 34) and a JDK (17 or 21).
# Usage: ANDROID_HOME=/path/to/android-sdk android/build-apk.sh
set -euo pipefail
cd "$(dirname "$0")/TickerTown.Android"
SDK="${ANDROID_HOME:-${ANDROID_SDK_ROOT:-$HOME/Android/Sdk}}"
dotnet publish -c Release -p:AndroidSdkDirectory="$SDK"
mkdir -p ../../dist
cp bin/Release/net8.0-android/com.tickertown.game-Signed.apk ../../dist/TickerTown.apk
echo "APK: $(cd ../../dist && pwd)/TickerTown.apk"
