# Adds the C ABI to every il2cpp --compile-cpp call in GameAssembly's build script (the target's link
# phase is not used: il2cpp links GameAssembly.dylib itself).
require 'xcodeproj'
p = Xcodeproj::Project.open(ARGV[0])
ph = p.targets.first.shell_script_build_phases.first
flags = '--linker-flags="$PROJECT_DIR/unity-native-plugin/Frameworks/ntk-probe-mac-capi-1.0.0.xcframework/macos-arm64_x86_64/NtkProbeMacCApi.framework/NtkProbeMacCApi"'
n = ph.shell_script.scan('"$IL2CPP" --compile-cpp').size
ph.shell_script = ph.shell_script.gsub('"$IL2CPP" --compile-cpp', "\"$IL2CPP\" #{flags} --compile-cpp")
p.save
puts "added the C ABI to #{n} il2cpp calls"
