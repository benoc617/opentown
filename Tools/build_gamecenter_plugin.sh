#!/bin/sh
# Rebuilds the macOS Game Center plugin from the source the iOS build compiles itself.
cd "$(dirname "$0")/.." && clang++ -fobjc-arc -fmodules -bundle -arch arm64 -arch x86_64 -mmacosx-version-min=11.0 \
    -framework GameKit -framework AppKit -framework Foundation \
    Assets/Plugins/iOS/OpenTownGameCenter.mm -o Assets/Plugins/macOS/OpenTownGameCenter.bundle
