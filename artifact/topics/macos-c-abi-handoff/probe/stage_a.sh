#!/bin/bash
# Stage A: the embedded package (this repository's form, define on). dist (symlinks) -> Plugins/macOS
# (PreBuildProcessor) -> AssetDatabase -> export (PostBuildProcessor) -> xcodebuild -> .app -> codesign.
set -u
REPO=$HOME/Desktop/unity-native-plugin
source "$REPO/scripts/ios_script_common.sh"
V="$1"
UNITY_EXE=/Applications/Unity/Hub/Editor/6000.4.2f1/Unity.app/Contents/MacOS/Unity
XB=/Applications/Xcode26.3.app/Contents/Developer/usr/bin/xcodebuild
export DEVELOPER_DIR=/Applications/Xcode26.3.app/Contents/Developer
A="$V/projA"; DIST="$V/dist"; PIN="$A/Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS"

if [ ! -d "$A" ]; then
  echo "== clone project (APFS clone)"
  mkdir -p "$A"
  for e in Assets Packages ProjectSettings Library .git; do cp -cR "$REPO/$e" "$A/$e" || exit 1; done
  rm -rf "$A/Assets/_Recovery" "$A/Assets/_Recovery.meta"
  mkdir -p "$A/Assets/Editor"; cp "$V/VerifyMacBuild.cs" "$A/Assets/Editor/VerifyMacBuild.cs"
  echo "== fake dist 9.9.9 with the real 1.3.0 and a symlinked probe"
  mkdir -p "$DIST/9.9.9/mac"
  ditto $HOME/Desktop/native-toolkit/dist/1.14.0/mac/unity-mac-native-toolkit-1.3.0.xcframework "$DIST/9.9.9/mac/unity-mac-native-toolkit-1.3.0.xcframework"
  ditto "$V/../probe/ntk-probe-1.0.0.xcframework" "$DIST/9.9.9/mac/ntk-probe-1.0.0.xcframework"
  printf 'dist_version: 9.9.9\nxcframeworks: unity-mac-native-toolkit-1.3.0.xcframework, ntk-probe-1.0.0.xcframework\n' > "$PIN/VERSION.txt"
fi

links() { find "$1" -type l 2>/dev/null | sed "s#^$1/##" | sort; }
echo "== dist links"; links "$DIST/9.9.9/mac/ntk-probe-1.0.0.xcframework"

for mode in release dev release2; do
  dev=0; [ "$mode" = dev ] && dev=1
  out="$V/out-$mode"; rm -rf "$out"; log="$V/unity-$mode.log"; rm -f "$log"
  echo "== unity export ($mode)"
  NATIVE_TOOLKIT_DIST_ROOT="$DIST" run_limited "export-$mode" 3600 900 "$log" "$V/unity-$mode.console.log" \
    "$UNITY_EXE" -batchmode -projectPath "$A" -activeBuildProfile "Assets/Settings/Build Profiles/macOS Profile.asset" \
    -executeMethod VerifyMacBuild.Export -vmOut "$out" -vmDev "$dev" -logFile "$log"
  echo "exit=$?"
  grep -n 'VMB \|\[Build\]\[macOS\]\|error CS\|BuildFailedException' "$log" | cut -c1-220 | head -30
  echo "-- warnings mentioning the frameworks or links:"
  grep -n -i 'symlink\|symbolic\|NtkProbe\|ntk-probe' "$log" | grep -v '\[Build\]\[macOS\]' | cut -c1-220 | head -10
  echo "-- Plugins/macOS links:"; links "$PIN/ntk-probe-1.0.0.xcframework"
  ls "$PIN"
  echo "-- export Frameworks links:"; links "$out/unity-native-plugin/Frameworks/ntk-probe-1.0.0.xcframework"
  echo "-- every NtkProbe / UnityMacPlugin framework in the export (double copies):"
  find "$out" \( -name 'NtkProbe.framework' -o -name 'UnityMacPlugin.framework' -o -name '*.xcframework' \) -not -path '*/Versions/*' | sed "s#^$out/##"
  xp="$(ls -d "$out"/*.xcodeproj 2>/dev/null | head -1)"; pbx="$xp/project.pbxproj"
  echo "-- pbxproj mentions: probe=$(grep -c 'ntk-probe-1.0.0.xcframework' "$pbx") bridge=$(grep -c 'unity-mac-native-toolkit-1.3.0.xcframework' "$pbx")"
  echo "== xcodebuild ($mode)"
  xlog="$V/xcodebuild-$mode.log"; rm -f "$xlog"
  cfg=Release; [ "$dev" = 1 ] && cfg=Debug
  run_limited "xcodebuild-$mode" 1800 600 "$xlog" "$xlog" \
    "$XB" -project "$xp" -configuration "$cfg" SYMROOT="$out/build" OBJROOT="$out/obj" \
    CODE_SIGN_IDENTITY=- CODE_SIGN_STYLE=Manual DEVELOPMENT_TEAM= build
  echo "exit=$?"; grep -n 'error:\|BUILD SUCCEEDED\|BUILD FAILED' "$xlog" | head -10
  app="$(find "$out/build" -maxdepth 2 -name '*.app' | head -1)"
  echo "-- app: ${app#$out/}"
  if [ -n "$app" ]; then
    echo "-- app Frameworks:"; ls "$app/Contents/Frameworks" | grep -i 'probe\|unitymac'
    echo "-- app NtkProbe links:"; links "$app/Contents/Frameworks/NtkProbe.framework"
    for fw in NtkProbe UnityMacPlugin; do
      echo "-- codesign --verify --strict $fw.framework:"; codesign --verify --strict --verbose=2 "$app/Contents/Frameworks/$fw.framework" 2>&1 | sed 's#^.*/Contents/#Contents/#'
    done
    echo "-- codesign --verify --deep --strict app:"; codesign --verify --deep --strict --verbose=2 "$app" 2>&1 | sed "s#^$out/##" | tail -3
    echo "-- otool -L main executable (probe/bridge):"; otool -L "$app/Contents/MacOS/"* 2>/dev/null | grep -i 'probe\|UnityMacPlugin'
  fi
done
