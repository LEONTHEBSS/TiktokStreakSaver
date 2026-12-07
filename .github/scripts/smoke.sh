#!/usr/bin/env bash
# Installs the APK, launches it, and fails if the process dies or a fatal exception appears.
APK="$1"; PKG=com.jon2g.tiktokstreaksaver
mkdir -p out
adb logcat -c
adb install -r "$APK" || { echo "install failed"; exit 1; }
adb shell monkey -p $PKG -c android.intent.category.LAUNCHER 1
sleep 25
adb logcat -d > out/logcat.txt
if ! adb shell pidof $PKG >/dev/null; then echo "FAIL: app process is not running"; grep -E "FATAL EXCEPTION|AndroidRuntime|mono|Unhandled" out/logcat.txt | head -40; exit 1; fi
if grep -q "FATAL EXCEPTION" out/logcat.txt; then grep -A25 "FATAL EXCEPTION" out/logcat.txt | head -60; exit 1; fi
echo "PASS: app running after 25s"
