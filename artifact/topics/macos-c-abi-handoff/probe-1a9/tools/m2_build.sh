#!/bin/bash
# M-2: link and embed the two frameworks in the IL2CPP export by hand, build without and then with the C ABI
# linked into GameAssembly, and run the pre-launch checks.
set -u
W=$HOME/Desktop/ntk-macos-1a9-probe
REPO=$HOME/Desktop/unity-native-plugin
NTK=$HOME/Desktop/native-toolkit/artifact/topics/macos-c-abi/results/probes/1a9-unity-handoff
source "$REPO/scripts/ios_script_common.sh"
export DEVELOPER_DIR=/Applications/Xcode26.6.app/Contents/Developer
XB="$DEVELOPER_DIR/usr/bin/xcodebuild"
out="$W/exports/m2"; rm -rf "$out"; ditto "$W/exports/m2-base" "$out"
mkdir -p "$out/unity-native-plugin/Frameworks"
for x in ntk-probe-mac-1.0.0 ntk-probe-mac-capi-1.0.0; do ditto "$W/probe-out/$x.xcframework" "$out/unity-native-plugin/Frameworks/$x.xcframework"; done
ruby "$W/tools/m2_link.rb" "$out/m2-base.xcodeproj" NtkProbe1a9 1 ntk-probe-mac-1.0.0.xcframework ntk-probe-mac-capi-1.0.0.xcframework 2>/dev/null
cp "$NTK/unity/Main.cpp" "$out/NtkProbe1a9/Main.cpp"
/usr/libexec/PlistBuddy -c "Add :NTKProbeBuildToken string il2cpp-at1-$(date -u +%Y%m%dT%H%M%SZ)" "$out/NtkProbe1a9/Info.plist"
select_team || exit 1
TEAM="$TEAM" ruby "$W/tools/patch_export.rb" "$out/m2-base.xcodeproj" NtkProbe1a9 1 0 team || exit 1
TEAM=""
build() {
  local log="$W/logs/xcodebuild-m2-$1.log"; rm -f "$log"
  run_limited "xcodebuild-m2-$1" 2400 900 "$log" "$log" \
    "$XB" -project "$out/m2-base.xcodeproj" -scheme NtkProbe1a9 -configuration Release -destination 'generic/platform=macOS' -derivedDataPath "$out/dd" build
  if grep -q 'BUILD SUCCEEDED' "$log"; then echo "build $1: succeeded"; return 0; fi
  echo "build $1: failed"
  grep -E 'Undefined symbols|_ntk_[a-z_]*|ld: |error:' "$log" | grep -v -i 'team\|certificate\|profile' | sed "s#$W/#<w>/#g; s#$HOME#~#g" | sort | uniq -c | sort -rn | head -12
  return 1
}
echo "== (a) the C ABI linked and embedded in the app target only"
build a
echo "GameAssembly compiled in (a): $(grep -c 'GameAssembly' "$W/logs/xcodebuild-m2-a.log") lines mention it; Ld GameAssembly: $(grep -c '^Ld .*GameAssembly.dylib' "$W/logs/xcodebuild-m2-a.log")"
echo "== (b) the C ABI also linked into GameAssembly through il2cpp --linker-flags (embedded in the app only)"
ruby "$W/tools/m2_gameassembly_flags.rb" "$out/GameAssembly.xcodeproj" 2>/dev/null
build b || exit 1
app="$out/dd/Build/Products/Release/NtkProbe1a9.app"
echo "== pre-launch checks: m2"
echo "frameworks: $(ls "$app/Contents/Frameworks" | tr '\n' ' ')"
for fw in NtkProbeMac NtkProbeMacCApi; do echo "links $fw: $(cd "$app/Contents/Frameworks/$fw.framework" && find . -type l | sort | tr '\n' ' ')"; done
echo "otool -L app:"; otool -L "$app/Contents/MacOS/NtkProbe1a9" | grep -i 'ntk\|GameAssembly'
ga="$(find "$app" -name 'GameAssembly.dylib' | head -1)"
echo "GameAssembly at: ${ga#$app/}"
echo "otool -L GameAssembly:"; otool -L "$ga" | grep -i ntk
echo "rpaths GameAssembly: $(otool -l "$ga" | awk '/LC_RPATH/{f=1} f&&/path /{print $2; f=0}' | tr '\n' ' ')"
echo "verify: $(codesign --verify --deep --strict --verbose=2 "$app" 2>&1 | tail -1 | sed "s#^.*/build/#build/#")"
echo "entitlement keys: $(codesign -d --entitlements - --xml "$app" 2>/dev/null | plutil -convert json -o - - 2>/dev/null | python3 -I -c 'import json,sys; print(" ".join(sorted(json.load(sys.stdin))))')"
echo "token: $(/usr/libexec/PlistBuddy -c 'Print :NTKProbeBuildToken' "$app/Contents/Info.plist")"
