#!/bin/bash
# M-6: export, apply the 1a-9 changes, export again into the same folder, and see what stayed.
set -u
W=$HOME/Desktop/ntk-macos-1a9-probe
REPO=$HOME/Desktop/unity-native-plugin
NTK=$HOME/Desktop/native-toolkit/artifact/topics/macos-c-abi/results/probes/1a9-unity-handoff
source "$REPO/scripts/ios_script_common.sh"
UNITY_EXE=/Applications/Unity/Hub/Editor/6000.4.2f1/Unity.app/Contents/MacOS/Unity
out="$W/exports/m6"; rm -rf "$out"
export_once() {
  local log="$W/logs/m6-export-$1.log"; rm -f "$log"
  NATIVE_TOOLKIT_DIST_ROOT="$W/dist" run_limited "m6-export-$1" 3600 900 "$log" "$W/logs/m6-export-$1.console.log" \
    "$UNITY_EXE" -batchmode -projectPath "$W/projA" -buildTarget OSXUniversal -executeMethod Ntk1a9Build.Export -ntkOut "$out" -logFile "$log"
  echo "export $1 exit=$?"
  grep -n 'NTK1A9 \|Linked and embedded\|Put back' "$log" | sed "s#$W/#<w>/#g" | cut -c1-160
}
state() {
  local xp; xp="$(ls -d "$out"/*.xcodeproj | tr '\n' ' ')"
  echo "-- state $1: projects=$(echo $xp | sed "s#$out/##g")"
  echo "   Main.cpp probe lines: $(grep -c 'native-toolkit 1a-9 probe' "$out/NtkProbe1a9/Main.cpp")"
  echo "   Info.plist token: $(/usr/libexec/PlistBuddy -c 'Print :NTKProbeBuildToken' "$out/NtkProbe1a9/Info.plist" 2>&1)"
  ruby -e 'require "xcodeproj"; p=Xcodeproj::Project.open(ARGV[0]); t=p.targets.find{|x|x.name=="NtkProbe1a9"}; c=t.build_configurations.find{|x|x.name=="Release"}.build_settings; puts "   GCC_PREPROCESSOR_DEFINITIONS=#{c["GCC_PREPROCESSOR_DEFINITIONS"].inspect} ENABLE_APP_SANDBOX=#{c["ENABLE_APP_SANDBOX"].inspect} CODE_SIGN_STYLE=#{c["CODE_SIGN_STYLE"].inspect} DEVELOPMENT_TEAM=#{c["DEVELOPMENT_TEAM"].to_s.empty? ? "empty" : "set"}"; fw=t.frameworks_build_phase.files.map{|f| f.display_name}.grep(/ntk-probe/); em=t.copy_files_build_phases.flat_map{|ph| ph.files.map(&:display_name)}.grep(/ntk-probe/); puts "   link phase: #{fw.inspect}"; puts "   embed phase: #{em.inspect}"; puts "   file refs: #{p.files.map(&:path).grep(/ntk-probe/).inspect}"; puts "   FRAMEWORK_SEARCH_PATHS=#{c["FRAMEWORK_SEARCH_PATHS"].inspect}"; puts "   LD_RUNPATH_SEARCH_PATHS=#{c["LD_RUNPATH_SEARCH_PATHS"].inspect}"' "$(ls -d "$out"/*.xcodeproj | head -1)"
}
export_once 1
state "after first export"
cp "$NTK/unity/Main.cpp" "$out/NtkProbe1a9/Main.cpp"
/usr/libexec/PlistBuddy -c "Add :NTKProbeBuildToken string m6-$(date -u +%Y%m%dT%H%M%SZ)" "$out/NtkProbe1a9/Info.plist"
select_team || exit 1
TEAM="$TEAM" ruby "$W/tools/patch_export.rb" "$out" NtkProbe1a9 1 0 team
TEAM=""
state "after the 1a-9 changes"
export_once 2
state "after exporting again"
