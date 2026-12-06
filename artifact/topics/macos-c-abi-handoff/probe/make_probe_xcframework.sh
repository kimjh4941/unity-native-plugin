#!/bin/bash
# Builds ntk-probe-1.0.0.xcframework: a versioned macOS framework (Versions/A, Versions/Current -> A, and
# NtkProbe, Resources, Headers at the top as links), the shape macOS 2.0.0 is to ship. Run it in an empty
# folder; stage_a.sh reads it from <v>/../probe/ntk-probe-1.0.0.xcframework.
set -eu
F=NtkProbe.framework
mkdir -p $F/Versions/A/Resources $F/Versions/A/Headers
echo 'int ntk_probe_value(void) { return 42; }' > probe.c
echo 'int ntk_probe_value(void);' > $F/Versions/A/Headers/NtkProbe.h
cat > $F/Versions/A/Resources/Info.plist <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>NtkProbe</string>
<key>CFBundleIdentifier</key><string>com.example.ntkprobe</string>
<key>CFBundleName</key><string>NtkProbe</string>
<key>CFBundlePackageType</key><string>FMWK</string>
<key>CFBundleShortVersionString</key><string>1.0.0</string>
<key>CFBundleVersion</key><string>1</string>
<key>CFBundleSupportedPlatforms</key><array><string>MacOSX</string></array>
</dict></plist>
PLIST
xcrun clang -dynamiclib -arch arm64 -arch x86_64 -mmacosx-version-min=12.0 \
  -install_name @rpath/NtkProbe.framework/Versions/A/NtkProbe -o $F/Versions/A/NtkProbe probe.c
ln -s A $F/Versions/Current
ln -s Versions/Current/NtkProbe $F/NtkProbe
ln -s Versions/Current/Resources $F/Resources
ln -s Versions/Current/Headers $F/Headers
codesign -s - $F
xcodebuild -create-xcframework -framework "$PWD/$F" -output "$PWD/ntk-probe-1.0.0.xcframework"
