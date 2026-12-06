#!/bin/bash
# M-2: a throwaway project made with 6000.0.44f1 (no package; NtkProbeMac.cs and the check scene only),
# exported with IL2CPP, Create Xcode Project, release.
set -u
W=$HOME/Desktop/ntk-macos-1a9-probe
REPO=$HOME/Desktop/unity-native-plugin
source "$REPO/scripts/ios_script_common.sh"
U=/Applications/Unity/Hub/Editor/6000.0.44f1/Unity.app/Contents/MacOS/Unity
P="$W/il2cpp-proj"
if [ ! -d "$P" ]; then
  run_limited create 1800 600 "$W/logs/m2-create.log" "$W/logs/m2-create.console.log" \
    "$U" -batchmode -nographics -createProject "$P" -logFile "$W/logs/m2-create.log" -quit
  echo "create exit=$?"
fi
mkdir -p "$P/Assets/Ntk1a9/Editor"
cp "$W/unity-src/Ntk1a9Probe.cs" "$W/unity-src/Ntk1a9Bootstrap.cs" "$P/Assets/Ntk1a9/"
cp "$W/unity-src/Editor/Ntk1a9Build.cs" "$P/Assets/Ntk1a9/Editor/"
cp $HOME/Desktop/native-toolkit/artifact/topics/macos-c-abi/results/probes/1a9-unity-handoff/unity/NtkProbeMac.cs "$P/Assets/Ntk1a9/"
out="$W/exports/m2-base"; rm -rf "$out"
log="$W/logs/m2-export.log"; rm -f "$log"
run_limited m2-export 3600 900 "$log" "$W/logs/m2-export.console.log" \
  "$U" -batchmode -projectPath "$P" -buildTarget OSXUniversal \
  -executeMethod Ntk1a9Build.Export -ntkOut "$out" -ntkBackend il2cpp -logFile "$log"
echo "export exit=$?"
grep -n 'NTK1A9 \|error CS\|BuildFailed' "$log" | sed "s#$W/#<w>/#g" | cut -c1-200 | head
echo "-- xcodeproj in the export:"; find "$out" -maxdepth 3 -name '*.xcodeproj' | sed "s#$out/##"
