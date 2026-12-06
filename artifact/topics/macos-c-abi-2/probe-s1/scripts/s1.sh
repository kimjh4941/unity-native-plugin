#!/bin/bash
# Stage 1 spike driver (no launch). Steps: settings probe, Xcode export + checks, export again, non-Xcode export.
set -u
S=$HOME/Desktop/ntk-macos-1a9-probe/s1
REPO=$HOME/Desktop/unity-native-plugin
source "$REPO/scripts/ios_script_common.sh"
U=/Applications/Unity/Hub/Editor/6000.4.2f1/Unity.app/Contents/MacOS/Unity
A="$S/proj"; PKG="$A/Packages/com.jonghyunkim.nativetoolkit"
export NATIVE_TOOLKIT_DIST_ROOT=$HOME/Desktop/native-toolkit/dist
mkdir -p "$A/Assets/S1/Editor" "$S/logs"
cp "$S/src/S1Probe.cs" "$A/Assets/S1/"; cp "$S/src/Editor/S1Build.cs" "$A/Assets/S1/Editor/"
unity() { local label="$1"; shift; local log="$S/logs/$label.log"; rm -f "$log"
  run_limited "$label" 3600 900 "$log" "$S/logs/$label.console.log" "$U" -batchmode -projectPath "$A" -buildTarget OSXUniversal -logFile "$log" "$@"
  echo "$label exit=$?"; grep -n 'S1EXPORT\|S1SETTING\|\[NativeToolkit\]\[macOS\]\|\[Build\]\[macOS\]\|error CS\|BuildFailedException' "$log" | sed "s#$S/#<s1>/#g" | cut -c1-260 | sort -u -t: -k2 | head -40; }
links() { find "$1" -type l 2>/dev/null | sed "s#^$1/##" | sort | tr '\n' ' '; echo; }
check_export() { local out="$1"
  echo "-- projects: $(ls -d "$out"/*.xcodeproj | xargs -n1 basename | tr '\n' ' ')"
  for x in mac-native-toolkit-2.0.0 mac-native-toolkit-capi-2.0.0; do echo "-- export links $x: $(links "$out/unity-native-plugin/Frameworks/$x.xcframework")"; done
  local pbx="$(ls -d "$out"/*.xcodeproj | grep -v GameAssembly | head -1)/project.pbxproj"
  echo "-- pbxproj mentions: core=$(grep -c 'mac-native-toolkit-2.0.0.xcframework' "$pbx") capi=$(grep -c 'mac-native-toolkit-capi-2.0.0.xcframework' "$pbx")"
  echo "-- Main.cpp markers: decl=$(grep -c 'notification install declaration (begin)' "$out/NtkStage1/Main.cpp") call=$(grep -c 'notification install (begin)' "$out/NtkStage1/Main.cpp") calls=$(grep -c 'ntk_notification_install();' "$out/NtkStage1/Main.cpp")"; }

echo "== 1 settings"; unity settings -executeMethod S1Build.ListMacOSSettings
echo "== 2 Xcode export"; rm -rf "$S/out-a"; unity export-a -executeMethod S1Build.Export -ntkOut "$S/out-a"
for x in mac-native-toolkit-2.0.0 mac-native-toolkit-capi-2.0.0; do echo "-- Plugins/macOS links $x: $(links "$PKG/Plugins/macOS/$x.xcframework")"; done
ls "$PKG/Plugins/macOS"
check_export "$S/out-a"; cp "$S/out-a/NtkStage1/Main.cpp" "$S/logs/Main.cpp.after-a"
echo "== 3 export again into the same folder"; unity export-a2 -executeMethod S1Build.Export -ntkOut "$S/out-a"; check_export "$S/out-a"
echo "== 4 export without Xcode"; rm -rf "$S/out-b"; unity export-b -executeMethod S1Build.Export -ntkOut "$S/out-b.app" -ntkXcode 0; ls "$S" | grep out-b
