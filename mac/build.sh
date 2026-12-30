#!/bin/bash
# Builds the Mac app, for Apple silicon and for Intel, into dist/mac. Run it on a Mac with the .NET 10 SDK.
# The app is signed "ad hoc": without a paid Apple developer account, macOS asks once whether to open it.
set -euo pipefail
cd "$(dirname "$0")"
export AVALONIA_TELEMETRY_OPTOUT=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
name=Cu-Cu-Cute-Cursor; out=../dist/mac; version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' CuCuCuteCursor.csproj)
rm -rf "$out"; mkdir -p "$out/icon.iconset"
for s in 16 32 128 256; do
  sips -z $s $s ../web/icon.png --out "$out/icon.iconset/icon_${s}x${s}.png" >/dev/null
  [ $s = 256 ] || sips -z $((s*2)) $((s*2)) ../web/icon.png --out "$out/icon.iconset/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$out/icon.iconset" -o "$out/icon.icns"
for arch in ${ARCHS:-arm64 x64}; do
  app="$out/$arch/$name.app"; mkdir -p "$app/Contents/Resources"
  dotnet publish -c Release -r osx-$arch -o "$app/Contents/MacOS" --nologo -v quiet
  cp "$out/icon.icns" "$app/Contents/Resources/"
  cat > "$app/Contents/Info.plist" <<P
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>$name</string>
<key>CFBundleDisplayName</key><string>$name</string>
<key>CFBundleIdentifier</key><string>com.github.streetflyer.cu-cu-cute-cursor</string>
<key>CFBundleExecutable</key><string>$name</string>
<key>CFBundleIconFile</key><string>icon</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleShortVersionString</key><string>$version</string>
<key>CFBundleVersion</key><string>$version</string>
<key>LSMinimumSystemVersion</key><string>14.0</string>
<key>LSUIElement</key><true/>
<key>NSHighResolutionCapable</key><true/>
</dict></plist>
P
  codesign --force --deep --sign - "$app"
  codesign --verify --deep --strict "$app"
  label=$([ $arch = arm64 ] && echo Apple-silicon || echo Intel)
  ditto -c -k --keepParent "$app" "$out/$name-Mac-$label.zip"
  ls -l "$out/$name-Mac-$label.zip"
done
