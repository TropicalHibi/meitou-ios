#!/usr/bin/env bash
# Builds ios-runtime/libzstd.framework (arm64, iOS 27.0) for src/Meitou.iOS: ZstdNet ships no library for iOS. On a Mac, with Xcode selected.
# Zstandard 1.6.0 (BSD-3-Clause), the version the libraries of ZstdNet 1.6.0 report (ZSTD_versionString); change the two together.
set -euo pipefail
version=1.6.0
sha256=2ba599ae2a257976278e7e71e998433a387bfd18aa7b78678229fd5d84f5e9b8
min_ios=27.0

root="$(cd "$(dirname "$0")/../.." && pwd)"
framework="$root/ios-runtime/libzstd.framework"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

curl --fail --silent --show-error --location --retry 3 --output "$work/zstd.tar.gz" \
  "https://github.com/facebook/zstd/releases/download/v$version/zstd-$version.tar.gz"
echo "$sha256  $work/zstd.tar.gz" | shasum -a 256 -c -
tar -xzf "$work/zstd.tar.gz" -C "$work"
source="$work/zstd-$version"

rm -rf "$framework"
mkdir -p "$framework"
xcrun --sdk iphoneos clang -arch arm64 "-miphoneos-version-min=$min_ios" -O3 -dynamiclib \
  -DZSTD_MULTITHREAD -DXXH_NAMESPACE=ZSTD_ -install_name @rpath/libzstd.framework/libzstd \
  "$source"/lib/{common,compress,decompress,dictBuilder}/*.c -o "$framework/libzstd"
cp "$source/LICENSE" "$framework/LICENSE"

cat > "$framework/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleExecutable</key>
  <string>libzstd</string>
  <key>CFBundleIdentifier</key>
  <string>com.tropicalhibi.meitou.libzstd</string>
  <key>CFBundleInfoDictionaryVersion</key>
  <string>6.0</string>
  <key>CFBundleName</key>
  <string>libzstd</string>
  <key>CFBundlePackageType</key>
  <string>FMWK</string>
  <key>CFBundleShortVersionString</key>
  <string>$version</string>
  <key>CFBundleVersion</key>
  <string>$version</string>
  <key>CFBundleSupportedPlatforms</key>
  <array>
    <string>iPhoneOS</string>
  </array>
  <key>MinimumOSVersion</key>
  <string>$min_ios</string>
</dict>
</plist>
PLIST

test "$(lipo -archs "$framework/libzstd")" = arm64
