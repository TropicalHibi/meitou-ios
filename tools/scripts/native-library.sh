# Shared by the build-*-ios.sh scripts, which source it: builds one pinned native library as a framework for src/Meitou.iOS. Runs in macOS's bash 3.2.
# Without an argument, a script builds ios-runtime/<name>.framework (arm64, iOS 27.0), on a Mac with Xcode selected. With "linux", it builds the same
# sources with the same options for the harness (tools/ios-harness), in $MEITOU_IOS_TOOLS.
# A framework that the same scripts and tools already built is kept.
set -euo pipefail
min_ios=27.0
scripts="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
root="$(cd "$scripts/../.." && pwd)"

# start_library <framework name> <version> <platform>: sets $framework and $work, or ends the script when the framework is up to date.
start_library() {
  name="$1" version="$2" platform="${3:-ios}"
  case "$platform" in
    ios) output="$root/ios-runtime" ;;
    linux) output="${MEITOU_IOS_TOOLS:-$HOME/.cache/meitou-ios}" ;;
    *) echo "Usage: $(basename "$0") [linux]" >&2; exit 2 ;;
  esac

  framework="$output/$name.framework"
  stamp="$output/$name.stamp"
  wanted="$(build_inputs)"
  if [ -f "$framework/$name" ] && [ "$(cat "$stamp" 2>/dev/null)" = "$wanted" ]; then
    echo "$framework is up to date"
    exit 0
  fi

  work="$(mktemp -d)"
  trap 'rm -rf "$work"' EXIT
}

# What decides the result: the platform, the two scripts and the compiler.
build_inputs() {
  echo "$platform"
  cat "$scripts/native-library.sh" "$scripts/$(basename "$0")" | shasum -a 256
  if [ "$platform" = ios ]; then xcodebuild -version; else cc --version | head -1; fi
}

# fetch <directory in $work> <SHA-256> <URL>: downloads a source archive, checks it and unpacks it.
fetch() {
  curl --fail --silent --show-error --location --retry 3 --output "$work/$1.archive" "$3"
  echo "$2  $work/$1.archive" | shasum -a 256 -c -
  mkdir "$work/$1"
  tar -xf "$work/$1.archive" -C "$work/$1" --strip-components=1
}

# compile_c <output> <arguments>: compiles C files into one shared library.
compile_c() {
  local library="$1"
  shift
  if [ "$platform" = ios ]; then
    xcrun --sdk iphoneos clang -arch arm64 "-miphoneos-version-min=$min_ios" -O3 -dynamiclib -Wl,-headerpad_max_install_names "$@" -o "$library"
  else
    cc -O3 -fPIC -shared "$@" -o "$library" -lpthread
  fi
}

# build_with_cmake <source directory> <target> <options>: builds one target in $work/build.
build_with_cmake() {
  local source="$1" target="$2" python
  shift 2
  python="$(command -v python3)"
  set -- "$@" -DCMAKE_BUILD_TYPE=Release -DCMAKE_POLICY_VERSION_MINIMUM=3.5 \
    "-DPYTHON_EXECUTABLE=$python" "-DPython_EXECUTABLE=$python" "-DPython3_EXECUTABLE=$python"
  if [ "$platform" = ios ]; then
    set -- "$@" -DCMAKE_SYSTEM_NAME=iOS -DCMAKE_OSX_SYSROOT=iphoneos -DCMAKE_OSX_ARCHITECTURES=arm64 "-DCMAKE_OSX_DEPLOYMENT_TARGET=$min_ios" \
      -DCMAKE_MACOSX_BUNDLE=OFF -DCMAKE_SHARED_LINKER_FLAGS=-Wl,-headerpad_max_install_names
  fi

  cmake -S "$source" -B "$work/build" "$@"
  cmake --build "$work/build" --config Release --target "$target" --parallel "$(getconf _NPROCESSORS_ONLN)"
}

# finish_library <built library> <licence file>...: puts the library into its framework. Fails when an iOS library needs one that iOS lacks.
finish_library() {
  local library="$1" licence
  shift
  rm -rf "$framework" "$stamp"
  mkdir -p "$framework"
  cp -L "$library" "$framework/$name"
  for licence in "$@"; do { cat "$licence"; echo; } >> "$framework/LICENSE"; done

  if [ "$platform" = ios ]; then
    write_info_plist
    xcrun install_name_tool -id "@rpath/$name.framework/$name" "$framework/$name"
    xcrun strip -x "$framework/$name"
    check_ios_library
  fi

  echo "$wanted" > "$stamp"
  echo "Built $framework $version"
}

# A bundle identifier takes no underscore.
write_info_plist() {
  cat > "$framework/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleExecutable</key>
  <string>$name</string>
  <key>CFBundleIdentifier</key>
  <string>com.tropicalhibi.meitou.${name//_/-}</string>
  <key>CFBundleInfoDictionaryVersion</key>
  <string>6.0</string>
  <key>CFBundleName</key>
  <string>$name</string>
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
}

check_ios_library() {
  local foreign
  test "$(lipo -archs "$framework/$name")" = arm64

  otool -L "$framework/$name"
  foreign="$(otool -L "$framework/$name" | awk 'NR > 1 { print $1 }' | grep -vE "^(/usr/lib/|/System/Library/|@rpath/$name\.framework/)" || true)"
  if [ -n "$foreign" ]; then
    echo "$name needs libraries that iOS does not have: $foreign" >&2
    exit 1
  fi
}
