#!/bin/bash
# Stage 1, IL2CPP (MU-3): export with IL2CPP, check the GameAssembly flags, build through the scheme, pre-launch checks.
set -u
S=$HOME/Desktop/ntk-macos-1a9-probe/s1
REPO=$HOME/Desktop/unity-native-plugin
source "$REPO/scripts/ios_script_common.sh"
U=/Applications/Unity/Hub/Editor/6000.4.2f1/Unity.app/Contents/MacOS/Unity
A="$S/proj"; out="$S/out-il"
export NATIVE_TOOLKIT_DIST_ROOT=$HOME/Desktop/native-toolkit/dist
cp "$S/src/S1Probe.cs" "$A/Assets/S1/"
rm -rf "$out"; log="$S/logs/il-export.log"; rm -f "$log"
run_limited il-export 5400 1500 "$log" "$S/logs/il-export.console.log" "$U" -batchmode -projectPath "$A" -buildTarget OSXUniversal -executeMethod S1Build.Export -ntkOut "$out" -ntkBackend il2cpp -logFile "$log"
echo "export exit=$?"
grep -n 'S1EXPORT\|\[NativeToolkit\]\[macOS\]\[Setup\]\|error CS\|BuildFailedException' "$log" | sed "s#$S/#<s1>/#g" | cut -c1-240 | head
echo "projects: $(ls -d "$out"/*.xcodeproj | xargs -n1 basename | tr '\n' ' ')"
echo "il2cpp calls: $(grep -o -- '--compile-cpp' "$out/GameAssembly.xcodeproj/project.pbxproj" | wc -l | tr -d ' ') with C ABI flag: $(grep -o 'linker-flags=..PROJECT_DIR/unity-native-plugin/Frameworks/mac-native-toolkit-capi-2.0.0.xcframework' "$out/GameAssembly.xcodeproj/project.pbxproj" | wc -l | tr -d ' ')"
echo "Main.cpp: call=$(grep -c 'ntk_notification_install();' "$out/NtkStage1/Main.cpp")"
export DEVELOPER_DIR=/Applications/Xcode26.6.app/Contents/Developer
select_team || exit 1
xp="$(ls -d "$out"/*.xcodeproj | grep -v GameAssembly)"
run_limited il-ga 3600 1200 "$S/logs/il-ga.log" "$S/logs/il-ga.log" xcodebuild -project "$out/GameAssembly.xcodeproj" -scheme GameAssembly -configuration Release -destination 'generic/platform=macOS' -derivedDataPath "$out/dd" build
echo "GameAssembly: $(grep -c 'BUILD SUCCEEDED' "$S/logs/il-ga.log")"; grep -E 'Undefined symbols|"_[A-Za-z_]+", referenced' "$S/logs/il-ga.log" | sort | uniq -c | head -8
run_limited il-xcb 3600 1200 "$S/logs/il-xcb.log" "$S/logs/il-xcb.log" xcodebuild -project "$xp" -scheme NtkStage1 -configuration Release -destination 'generic/platform=macOS' -derivedDataPath "$out/dd" CODE_SIGN_STYLE=Automatic DEVELOPMENT_TEAM="$TEAM" ENABLE_APP_SANDBOX=YES ENABLE_HARDENED_RUNTIME=NO build
TEAM=""
echo "xcodebuild: $(grep -c 'BUILD SUCCEEDED' "$S/logs/il-xcb.log")"
grep -E 'Undefined symbols|ld: |error:' "$S/logs/il-xcb.log" | grep -v -i 'team\|certif\|profile\|warning' | sort | uniq -c | head -6
app="$out/dd/Build/Products/Release/NtkStage1.app"
echo "frameworks: $(ls "$app/Contents/Frameworks" 2>/dev/null | tr '\n' ' ')"
ga="$app/Contents/Frameworks/GameAssembly.dylib"
echo "GameAssembly deps: $(otool -L "$ga" 2>/dev/null | grep -i maclib | sed 's/(.*//' | tr -s ' ' | tr '\n' ' ')"
echo "GameAssembly rpaths: $(otool -l "$ga" 2>/dev/null | awk '/LC_RPATH/{f=1} f&&/path /{print $2; f=0}' | tr '\n' ' ')"
codesign --verify --deep --strict --verbose=1 "$app" 2>&1 | grep -v prepared | tail -2 | sed "s#$S/#<s1>/#"
