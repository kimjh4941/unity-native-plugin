#!/bin/bash
set -u
S=$HOME/Desktop/ntk-macos-1a9-probe/s1
REPO=$HOME/Desktop/unity-native-plugin
source "$REPO/scripts/ios_script_common.sh"
U=/Applications/Unity/Hub/Editor/6000.4.2f1/Unity.app/Contents/MacOS/Unity
A="$S/proj"; B="$S/projB"; PKG=Packages/com.jonghyunkim.nativetoolkit
git -C "$A" checkout -q -B s1-spike
git -C "$A" add -A "$PKG" && git -C "$A" -c user.name=s1 -c user.email=s1@example.invalid commit -q -m "s1 spike" || exit 1
HEAD="$(git -C "$A" rev-parse HEAD)"; echo "commit $HEAD"
echo "links in git: $(git -C "$A" ls-files -s "$PKG/Plugins/macOS" | awk '$1=="120000"' | wc -l)"
if [ ! -d "$B" ]; then run_limited create 1800 600 "$S/logs/b-create.log" "$S/logs/b-create.console.log" "$U" -batchmode -nographics -createProject "$B" -logFile "$S/logs/b-create.log" -quit; fi
python3 -I - "$B/Packages/manifest.json" "$A" "$HEAD" <<'PY'
import json, sys
p, repo, head = sys.argv[1:4]
m = json.load(open(p)); m["dependencies"]["com.jonghyunkim.nativetoolkit"] = f"git+file://{repo}?path=Packages/com.jonghyunkim.nativetoolkit#{head}"
json.dump(m, open(p, "w"), indent=2)
PY
mkdir -p "$B/Assets/S1/Editor"; cp "$S/src/S1Probe.cs" "$B/Assets/S1/"; cp "$S/src/Editor/S1Build.cs" "$B/Assets/S1/Editor/"
out="$S/out-gitb"; rm -rf "$out"; log="$S/logs/b-export.log"; rm -f "$log"
run_limited b-export 3600 900 "$log" "$S/logs/b-export.console.log" "$U" -batchmode -projectPath "$B" -buildTarget OSXUniversal -executeMethod S1Build.Export -ntkOut "$out" -logFile "$log"
echo "export exit=$?"
grep -n 'S1EXPORT\|\[NativeToolkit\]\[macOS\]\|\[Build\]\[macOS\]\|error CS\|Exception' "$log" | sed "s#$S/#<s1>/#g" | cut -c1-220 | head -12
cache="$(ls -d "$B"/Library/PackageCache/com.jonghyunkim.nativetoolkit@* | head -1)"
echo "PackageCache links: $(find "$cache/Plugins/macOS" -type l | wc -l)"
echo "assemblies: $(ls "$B/Library/ScriptAssemblies" | grep -i 'nativetoolkit.*dll' | tr '\n' ' ')"
for x in mac-native-toolkit-2.0.0 mac-native-toolkit-capi-2.0.0; do echo "export links $x: $(find "$out/unity-native-plugin/Frameworks/$x.xcframework" -type l | wc -l)"; done
echo "Main.cpp: decl=$(grep -c 'declaration (begin)' "$out/NtkStage1/Main.cpp") call=$(grep -c 'ntk_notification_install();' "$out/NtkStage1/Main.cpp")"
pbx="$(ls -d "$out"/*.xcodeproj | head -1)/project.pbxproj"; echo "pbxproj: core=$(grep -c 'mac-native-toolkit-2.0.0.xcframework' "$pbx") capi=$(grep -c 'mac-native-toolkit-capi-2.0.0.xcframework' "$pbx")"
export DEVELOPER_DIR=/Applications/Xcode26.6.app/Contents/Developer
run_limited b-xcb 1800 600 "$S/logs/b-xcb.log" "$S/logs/b-xcb.log" xcodebuild -project "$(ls -d "$out"/*.xcodeproj | head -1)" -target NtkStage1 -configuration Release SYMROOT="$out/build" OBJROOT="$out/obj" CODE_SIGN_IDENTITY=- CODE_SIGN_STYLE=Manual DEVELOPMENT_TEAM= build
echo "xcodebuild: $(grep -c 'BUILD SUCCEEDED' "$S/logs/b-xcb.log")"
codesign --verify --deep --strict "$out/build/Release/NtkStage1.app" 2>&1 | grep -v prepared | sed "s#$S/#<s1>/#"
