#!/bin/bash
# MU-14 (stage 4 item 6, and the recheck of native-toolkit 6eda1a40 on 2026-12-06): the package as a git URL user
# gets it. Creates a disposable project with the given Unity version, installs this repository's package by
# git+file URL at the given commit (the full hash: Package Manager refuses a short one), adds UserBuild.cs and
# UserScript.cs, exports for macOS (Mono, Create Xcode Project, minimum 15.0), builds ad-hoc with xcodebuild, and
# checks the .app: codesign --verify, the two frameworks and their symlinks (each must keep
# "<name> -> Versions/Current/<name>", "Resources -> Versions/Current/Resources" and "Versions/Current -> A", with
# nothing real outside Versions). The launch is a separate step in the VM, never on this Mac:
#   scripts/verify_unity_mac.sh --where vm --launch-app <the APP= path this prints>
#
#   artifact/topics/macos-c-abi-2/probe-mu14/mu14.sh <unity version> <full commit hash> [<work folder>]
#
# The work folder (default: a temp folder) gets proj-<version>/ and out-<version>/. Logs keep the home folder;
# replace it before copying anything out.
set -euo pipefail
VER="$1"; COMMIT="$2"
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO="$(git -C "$HERE" rev-parse --show-toplevel)"
W="${3:-$(mktemp -d -t ntk-mu14)}"
source "$REPO/scripts/ios_script_common.sh"
U="/Applications/Unity/Hub/Editor/$VER/Unity.app/Contents/MacOS/Unity"
P="$W/proj-$VER"; OUT="$W/out-$VER"
rm -rf "${P:?}" "${OUT:?}"; mkdir -p "$OUT"
run_limited mu14-create 1800 600 "$OUT/create.log" "$OUT/create.console.log" "$U" -batchmode -quit -createProject "$P" -logFile "$OUT/create.log"
python3 -I - "$P/Packages/manifest.json" "git+file://$REPO?path=Packages/com.jonghyunkim.nativetoolkit#$COMMIT" <<'PY'
import json, sys
p, url = sys.argv[1], sys.argv[2]
m = json.load(open(p)); m["dependencies"]["com.jonghyunkim.nativetoolkit"] = url
json.dump(m, open(p, "w"), indent=2)
PY
mkdir -p "$P/Assets/Editor" "$P/Assets/Scripts"
cp "$HERE/UserBuild.cs" "$P/Assets/Editor/"; cp "$HERE/UserScript.cs" "$P/Assets/Scripts/"
run_limited mu14-export 3600 900 "$OUT/export.log" "$OUT/export.console.log" "$U" -batchmode -projectPath "$P" \
  -buildTarget OSXUniversal -executeMethod UserBuild.Export -out "$OUT/export" -logFile "$OUT/export.log" \
  || { grep -E 'error|BuildFailed|MU14|Exception' "$OUT/export.log" | sed "s#$HOME#~#g" | head -10; echo "export failed"; exit 1; }
echo "compile errors: $(grep -c 'error CS' "$OUT/export.log" || true), warnings in package: $(grep -c 'nativetoolkit.*warning CS' "$OUT/export.log" || true)"
grep -E '\[NativeToolkit\]\[macOS\]\[Setup\]|\[MU14\]' "$OUT/export.log" | sed "s#$HOME#~#g" | tail -3
X="$(ls -d "$OUT/export"/*.xcodeproj | head -1)"
grep -c 'native-toolkit: notification install (begin)' "$OUT/export/NtkMu14/Main.cpp" | sed 's/^/Main.cpp install blocks: /'
run_limited mu14-xcodebuild 3600 900 "$OUT/xcodebuild.log" "$OUT/xcodebuild.log" xcodebuild -project "$X" -scheme NtkMu14 \
  -configuration Release -derivedDataPath "$OUT/dd" CODE_SIGN_IDENTITY=- CODE_SIGN_STYLE=Manual DEVELOPMENT_TEAM= \
  || { grep -E 'error:' "$OUT/xcodebuild.log" | sed "s#$HOME#~#g" | sort -u | head -5; echo "xcodebuild failed"; exit 1; }
APP="$(find "$OUT/dd/Build/Products" -maxdepth 2 -name 'NtkMu14.app' | head -1)"
codesign --verify --deep --strict "$APP" && echo "codesign --verify: ok"
for fw in MacLibrary MacLibraryCApi; do
  f="$APP/Contents/Frameworks/$fw.framework"
  echo "$fw.framework: $( [ -d "$f" ] && echo present || echo MISSING ), symlinks: $(find "$f" -type l | wc -l | tr -d ' '), regular files outside Versions: $(find "$f" -maxdepth 1 -type f | wc -l | tr -d ' '), dirs outside Versions: $(find "$f" -mindepth 1 -maxdepth 1 -type d ! -name Versions | wc -l | tr -d ' ')"
  (cd "$f" && find . -type l | sort | while read -r l; do echo "  $l -> $(readlink "$l")"; done)
done
echo "executable: $(lipo -archs "$APP/Contents/MacOS/NtkMu14")"
echo "APP=$APP"
