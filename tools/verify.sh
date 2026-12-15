#!/usr/bin/env bash
# Runs every check that doesn't need Unity. Requires the .NET 8 SDK.
set -euo pipefail
cd "$(dirname "$0")/.."
echo "== unit tests";            dotnet test tools/Tests --nologo -v q
echo "== Unity compile check";   dotnet build tools/UnityCheck --nologo -v q | tail -3
echo "== build headless";        dotnet build -c Release tools/Headless --nologo -v q | tail -2
H="dotnet tools/Headless/bin/Release/net8.0/Headless.dll"
echo "== market simulation";     $H sim 3 | grep -E "seed|index|errors"
echo "== UI flow";               $H uiflow
echo "== autoplay (4 years)";    $H autoplay 4 | grep -E "autoplay|company:|errors"
echo "== screenshots";           $H screens tools/out/screens
