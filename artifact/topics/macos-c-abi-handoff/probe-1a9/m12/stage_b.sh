#!/bin/bash
# Stage B: the package as a git URL user gets it. The package state stage A left in projA (Plugins/macOS
# with the symlinked probe, committed) -> git+file URL -> Library/PackageCache -> AssetDatabase ->
# export (no define: no Pre/Post) -> MacFrameworkPatcher -> xcodebuild -> .app -> codesign.
set -u
REPO=$HOME/Desktop/unity-native-plugin
source "$REPO/scripts/ios_script_common.sh"
V="$1"
UNITY_EXE=/Applications/Unity/Hub/Editor/6000.4.2f1/Unity.app/Contents/MacOS/Unity
XB=/Applications/Xcode26.3.app/Contents/Developer/usr/bin/xcodebuild
export DEVELOPER_DIR=/Applications/Xcode26.3.app/Contents/Developer
A="$V/projA"; B="$V/projB"; PKG=Packages/com.jonghyunkim.nativetoolkit
links() { find "$1" -type l 2>/dev/null | sed "s#^$1/##" | sort; }

echo "== commit the package state in projA (its own .git copy)"
git -C "$A" checkout -q -B verify-mac-symlinks || exit 1
git -C "$A" add -A "$PKG" && git -C "$A" -c user.name=verify -c user.email=verify@example.invalid commit -q -m "verify: symlinked probe in Plugins/macOS" || exit 1
HEAD="$(git -C "$A" rev-parse HEAD)"; echo "commit $HEAD"
echo "-- symlinks as git stores them (mode 120000):"
git -C "$A" ls-files -s "$PKG/Plugins/macOS" | awk '$1=="120000"{print $4}' | sed "s#^$PKG/Plugins/macOS/##"
git -C "$A" ls-files "$PKG/Plugins/macOS" | grep -v '/macos-arm64_x86_64/' 

if [ ! -d "$B" ]; then
  echo "== create projB"
  run_limited create 1800 600 "$V/create.log" "$V/create.console.log" \
    "$UNITY_EXE" -batchmode -nographics -createProject "$B" -logFile "$V/create.log" -quit
  echo "exit=$?"
fi
python3 -I - "$B/Packages/manifest.json" "$A" "$HEAD" <<'PY'
import json, sys
path, repo, head = sys.argv[1:4]
with open(path, encoding="utf-8") as f: m = json.load(f)
m["dependencies"]["com.jonghyunkim.nativetoolkit"] = f"git+file://{repo}?path=Packages/com.jonghyunkim.nativetoolkit#{head}"
with open(path, "w", encoding="utf-8") as f: json.dump(m, f, indent=2)
PY
mkdir -p "$B/Assets/Editor"; cp "$V/VerifyMacBuild.cs" "$B/Assets/Editor/VerifyMacBuild.cs"

out="$V/out-b"; rm -rf "$out"; log="$V/unity-b.log"; rm -f "$log"
echo "== unity import + export + MacFrameworkPatcher (projB)"
run_limited export-b 3600 900 "$log" "$V/unity-b.console.log" \
  "$UNITY_EXE" -batchmode -projectPath "$B" -buildTarget OSXUniversal \
  -executeMethod VerifyMacBuild.Export -vmOut "$out" -vmDev 0 -vmPatch 1 -logFile "$log"
echo "exit=$?"
grep -n 'VMB \|\[NativeToolkit\]\[macOS\]\|\[Build\]\[macOS\]\|error CS\|Exception' "$log" | cut -c1-220 | head -20
echo "-- warnings mentioning the frameworks, links or meta files:"
grep -n -i 'symlink\|symbolic\|NtkProbe\|ntk-probe\|has no meta file\|immutable' "$log" | grep -v '\[NativeToolkit\]\[macOS\]' | cut -c1-220 | head -10
cache="$(ls -d "$B"/Library/PackageCache/com.jonghyunkim.nativetoolkit@* 2>/dev/null | head -1)"
echo "-- PackageCache: ${cache#$B/}"
for x in ntk-probe-mac-1.0.0 ntk-probe-mac-capi-1.0.0; do echo "-- PackageCache links $x:"; links "$cache/Plugins/macOS/$x.xcframework"; echo "   files: $(find "$cache/Plugins/macOS/$x.xcframework" -type f | wc -l | tr -d ' ')"; done
echo "-- NativeToolkit assemblies:"; ls "$B/Library/ScriptAssemblies" | grep -i nativetoolkit
for x in ntk-probe-mac-1.0.0 ntk-probe-mac-capi-1.0.0; do echo "-- export Frameworks links $x:"; links "$out/unity-native-plugin/Frameworks/$x.xcframework"; done
echo "-- every framework / xcframework in the export (double copies):"
find "$out" \( -name 'NtkProbeMac.framework' -o -name 'NtkProbeMacCApi.framework' -o -name '*.xcframework' \) -not -path '*/Versions/*' | sed "s#^$out/##"
xp="$(ls -d "$out"/*.xcodeproj 2>/dev/null | head -1)"; pbx="$xp/project.pbxproj"
echo "-- pbxproj mentions: core=$(grep -c 'ntk-probe-mac-1.0.0.xcframework' "$pbx") capi=$(grep -c 'ntk-probe-mac-capi-1.0.0.xcframework' "$pbx")"
echo "== xcodebuild (projB)"
xlog="$V/xcodebuild-b.log"; rm -f "$xlog"
run_limited xcodebuild-b 1800 600 "$xlog" "$xlog" \
  "$XB" -project "$xp" -configuration Release SYMROOT="$out/build" OBJROOT="$out/obj" \
  CODE_SIGN_IDENTITY=- CODE_SIGN_STYLE=Manual DEVELOPMENT_TEAM= build
echo "exit=$?"; grep -n 'error:\|BUILD SUCCEEDED\|BUILD FAILED' "$xlog" | head -10
app="$(find "$out/build" -maxdepth 2 -name '*.app' | head -1)"
echo "-- app: ${app#$out/}"
if [ -n "$app" ]; then
  echo "-- app Frameworks:"; ls "$app/Contents/Frameworks" | grep -i 'probe\|unitymac'
  for fw in NtkProbeMac NtkProbeMacCApi; do echo "-- app $fw links:"; links "$app/Contents/Frameworks/$fw.framework"; done
  for fw in NtkProbeMac NtkProbeMacCApi; do
    echo "-- codesign --verify --strict $fw.framework:"; codesign --verify --strict --verbose=2 "$app/Contents/Frameworks/$fw.framework" 2>&1 | sed 's#^.*/Contents/#Contents/#'
  done
  echo "-- codesign --verify --deep --strict app:"; codesign --verify --deep --strict --verbose=2 "$app" 2>&1 | sed "s#^$out/##" | tail -3
fi
