#!/usr/bin/env bash
# Builds StreakEngine.xcframework and the App Intents static framework WITHOUT code signing,
# for CI machines that have no Apple Team ID. The MAUI build then embeds them, and the final
# IPA is signed at install time (Sideloadly / AltStore re-sign every embedded framework).
#
# Usage: scripts/build-ios-native-unsigned.sh [device|simulator|both]   (default: both)
# The widget extension (StreakSaverExtension) is not built here: it needs an App Group,
# which free Apple IDs do not get.
set -eo pipefail
WHICH="${1:-both}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
IOS_DIR="$ROOT/src/ios"
ARTIFACTS="$IOS_DIR/artifacts"
MAUI_JS="$ROOT/src/TiktokStreakSaver/Resources/Raw/tiktok_automation.js"
ENGINE_RES="$IOS_DIR/StreakEngine/StreakEngine/Resources"

xcodebuild -version
mkdir -p "$ARTIFACTS" "$ENGINE_RES"
cp "$MAUI_JS" "$ENGINE_RES/tiktok_automation.js"

cd "$IOS_DIR"
if command -v xcodegen >/dev/null 2>&1; then
  xcodegen generate
else
  echo "xcodegen not found; using the committed StreakNative.xcodeproj."
fi

NOSIGN=(CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO CODE_SIGN_IDENTITY= DEVELOPMENT_TEAM=)

archive() { # scheme destination archivePath
  xcodebuild archive -project StreakNative.xcodeproj -scheme "$1" -destination "$2" \
    -archivePath "$3" SKIP_INSTALL=NO BUILD_LIBRARY_FOR_DISTRIBUTION=YES "${NOSIGN[@]}"
}

ENGINE_ARGS=()
INTENTS_ARGS=()
if [ "$WHICH" = "device" ] || [ "$WHICH" = "both" ]; then
  archive StreakEngine "generic/platform=iOS" "$ARTIFACTS/StreakEngine-iOS"
  archive StreakAppIntents "generic/platform=iOS" "$ARTIFACTS/StreakAppIntents-iOS"
  ENGINE_ARGS+=(-framework "$ARTIFACTS/StreakEngine-iOS.xcarchive/Products/Library/Frameworks/StreakEngine.framework")
  INTENTS_ARGS+=(-framework "$ARTIFACTS/StreakAppIntents-iOS.xcarchive/Products/Library/Frameworks/StreakAppIntents.framework")
fi
if [ "$WHICH" = "simulator" ] || [ "$WHICH" = "both" ]; then
  archive StreakEngine "generic/platform=iOS Simulator" "$ARTIFACTS/StreakEngine-Sim"
  archive StreakAppIntents "generic/platform=iOS Simulator" "$ARTIFACTS/StreakAppIntents-Sim"
  ENGINE_ARGS+=(-framework "$ARTIFACTS/StreakEngine-Sim.xcarchive/Products/Library/Frameworks/StreakEngine.framework")
  INTENTS_ARGS+=(-framework "$ARTIFACTS/StreakAppIntents-Sim.xcarchive/Products/Library/Frameworks/StreakAppIntents.framework")
fi

rm -rf "$ARTIFACTS/StreakEngine.xcframework" "$ARTIFACTS/StreakAppIntents.xcframework"
xcodebuild -create-xcframework "${ENGINE_ARGS[@]}" -output "$ARTIFACTS/StreakEngine.xcframework"
xcodebuild -create-xcframework "${INTENTS_ARGS[@]}" -output "$ARTIFACTS/StreakAppIntents.xcframework"

copy_metadata() { # archive dest
  local src="$1/Products/Library/Frameworks/StreakAppIntents.appintents/Metadata.appintents"
  if [ -d "$src" ]; then
    rm -rf "$2"
    cp -R "$src" "$2"
    echo "Copied App Intents metadata: $2"
  else
    echo "::warning::App Intents metadata not found at $src (Shortcuts actions may be missing)"
  fi
}
[ -d "$ARTIFACTS/StreakAppIntents-iOS.xcarchive" ] && copy_metadata "$ARTIFACTS/StreakAppIntents-iOS.xcarchive" "$ARTIFACTS/StreakAppIntentsMetadata.appintents"
[ -d "$ARTIFACTS/StreakAppIntents-Sim.xcarchive" ] && copy_metadata "$ARTIFACTS/StreakAppIntents-Sim.xcarchive" "$ARTIFACTS/StreakAppIntentsMetadata-Sim.appintents"

echo "Native artifacts:"
find "$ARTIFACTS" -maxdepth 3 \( -name '*.xcframework' -o -name '*.appintents' -o -name '*.framework' \) | sort
