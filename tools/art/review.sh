#!/usr/bin/env bash
# Re-export art and capture in-game shots of rooms: tools/art/review.sh <artfile> [rooms]
#   tools/art/review.sh cafe            -> exports locations/cafe.px.js, shoots room "cafe"
#   tools/art/review.sh home home0,home1
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"
OUT="${REVIEW_OUT:-$HERE/out/stage}"
node "$HERE/export.mjs" --only "$1"
export PATH="$PATH:/root/.dotnet" DOTNET_NOLOGO=1
dotnet "$HERE/../Headless/bin/Release/net8.0/Headless.dll" stage "$OUT" "${2:-$1}"
