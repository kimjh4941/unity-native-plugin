#!/bin/bash
# make_app.sh <variant> <install_at 0-3> <token> [hardened 0|1] [sign team|adhoc] [extra entitlements: key,key]
# Exports the check scene once (exports/base, through PreBuildProcessor and PostBuildProcessor), copies it
# to exports/<variant>, applies the 1a-9 changes (Main.cpp, NTK_1A9_INSTALL_AT, the build token, sandbox,
# signing), builds Release, and runs the pre-launch checks. Prints no team, certificate, user or home.
set -u
W=$HOME/Desktop/ntk-macos-1a9-probe
REPO=$HOME/Desktop/unity-native-plugin
NTK=$HOME/Desktop/native-toolkit/artifact/topics/macos-c-abi/results/probes/1a9-unity-handoff
source "$REPO/scripts/ios_script_common.sh"
UNITY_EXE=/Applications/Unity/Hub/Editor/6000.4.2f1/Unity.app/Contents/MacOS/Unity
export DEVELOPER_DIR=/Applications/Xcode26.6.app/Contents/Developer
XB="$DEVELOPER_DIR/usr/bin/xcodebuild"
variant="$1" at="$2" token="$3" hardened="${4:-0}" sign="${5:-team}" extra="${6:-}"
PRODUCT=NtkProbe1a9
A="$W/projA"
base="$W/exports/base"
mkdir -p "$W/exports" "$W/logs"

if [ ! -d "$base" ]; then
  echo "== export base (Unity 6000.4.2f1, Mono, PreBuildProcessor/PostBuildProcessor)"
  log="$W/logs/export-base.log"; rm -f "$log"
  NATIVE_TOOLKIT_DIST_ROOT="$W/dist" run_limited export 3600 900 "$log" "$W/logs/export-base.console.log" \
    "$UNITY_EXE" -batchmode -projectPath "$A" -buildTarget OSXUniversal \
    -executeMethod Ntk1a9Build.Export -ntkOut "$base" -logFile "$log" || { echo "export failed"; grep -n 'error\|Exception' "$log" | head; exit 1; }
  grep -n 'NTK1A9 \|\[Build\]\[macOS\]' "$log" | sed "s#$W/#<w>/#g" | cut -c1-200
fi

out="$W/exports/$variant"
rm -rf "$out"; ditto "$base" "$out"
xp="$(ls -d "$out"/*.xcodeproj)"
[ -f "$out/$PRODUCT/Main.cpp" ] || { echo "no $PRODUCT/Main.cpp in the export"; exit 1; }
cp "$NTK/unity/Main.cpp" "$out/$PRODUCT/Main.cpp"
plist="$out/$PRODUCT/Info.plist"
/usr/libexec/PlistBuddy -c "Delete :NTKProbeBuildToken" "$plist" 2>/dev/null
/usr/libexec/PlistBuddy -c "Add :NTKProbeBuildToken string $token" "$plist"
if [ "$sign" = team ]; then select_team || exit 1; fi
TEAM="${TEAM:-}" ruby "$W/tools/patch_export.rb" "$out" "$PRODUCT" "$at" "$hardened" "$sign" || exit 1
TEAM=""
if [ -n "$extra" ]; then
  ent="$out/$PRODUCT/ntk1a9.entitlements"
  printf '<?xml version="1.0" encoding="UTF-8"?>\n<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">\n<plist version="1.0"><dict>\n<key>com.apple.security.app-sandbox</key><true/>\n' > "$ent"
  IFS=, read -ra keys <<< "$extra"; for k in "${keys[@]}"; do printf '<key>%s</key><true/>\n' "$k" >> "$ent"; done
  printf '</dict></plist>\n' >> "$ent"
  ruby -e 'require "xcodeproj"; p=Xcodeproj::Project.open(ARGV[0]); t=p.targets.find{|x|x.name==ARGV[1]}; t.build_configurations.each{|c| c.build_settings["CODE_SIGN_ENTITLEMENTS"]=ARGV[2]}; p.save' "$xp" "$PRODUCT" "$PRODUCT/ntk1a9.entitlements"
  echo "entitlements file: sandbox + $extra"
fi

echo "== xcodebuild $variant (Xcode 26.6, Release)"
xlog="$W/logs/xcodebuild-$variant.log"; rm -f "$xlog"
run_limited "xcodebuild-$variant" 1800 600 "$xlog" "$xlog" \
  "$XB" -project "$xp" -target "$PRODUCT" -configuration Release SYMROOT="$out/build" OBJROOT="$out/obj" build
code=$?
if ! grep -q 'BUILD SUCCEEDED' "$xlog"; then
  echo "build failed ($code); errors (counted, not shown when they may name the team):"
  grep -c 'error:' "$xlog"; grep 'error:' "$xlog" | grep -v -i 'team\|certificate\|profile\|signing' | sed "s#$W/#<w>/#g; s#$HOME#~#g" | head -5
  exit 1
fi
app="$out/build/Release/$PRODUCT.app"
echo "== pre-launch checks: $variant"
echo "frameworks: $(ls "$app/Contents/Frameworks" | grep -i ntk | tr '\n' ' ')"
for fw in NtkProbeMac NtkProbeMacCApi; do
  echo "links $fw: $(cd "$app/Contents/Frameworks/$fw.framework" && find . -type l | sort | tr '\n' ' ')"
done
echo "otool -L:"; otool -L "$app/Contents/MacOS/$PRODUCT" | grep -i ntk
echo "verify: $(codesign --verify --deep --strict --verbose=2 "$app" 2>&1 | tail -1 | sed "s#^.*/build/#build/#")"
echo "sandbox entitlement: $(codesign -d --entitlements - --xml "$app" 2>/dev/null | plutil -convert json -o - - 2>/dev/null | python3 -I -c 'import json,sys; print(json.load(sys.stdin).get("com.apple.security.app-sandbox"))')"
echo "entitlement keys: $(codesign -d --entitlements - --xml "$app" 2>/dev/null | plutil -convert json -o - - 2>/dev/null | python3 -I -c 'import json,sys; print(" ".join(sorted(json.load(sys.stdin))))')"
echo "flags: $(codesign -dv "$app" 2>&1 | grep -o 'flags=[^ ]*' | head -1)"
t_app="$(codesign -dv "$app" 2>&1 | grep '^TeamIdentifier=')"
for fw in NtkProbeMac NtkProbeMacCApi; do
  t_fw="$(codesign -dv "$app/Contents/Frameworks/$fw.framework" 2>&1 | grep '^TeamIdentifier=')"
  echo "team $fw: $([ "$t_fw" = "$t_app" ] && echo same-as-app || echo different)"
done
echo "token: $(/usr/libexec/PlistBuddy -c 'Print :NTKProbeBuildToken' "$app/Contents/Info.plist")"
echo "bundle id: $(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$app/Contents/Info.plist")"
echo "app: <w>/exports/$variant/build/Release/$PRODUCT.app"
