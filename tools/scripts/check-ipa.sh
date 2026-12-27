#!/bin/bash
# Checks the unsigned iOS .ipa on a Mac: check-ipa.sh <file.ipa>. Lists every problem and fails if there is one. Runs in macOS's bash 3.2.
set -u
ipa="$1"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
problems=0

problem() {
  echo "::error::$1"
  problems=$((problems + 1))
}

list_contents() {
  ls -l "$ipa"
  du -sk .
  find . -type f -exec ls -l {} + | awk '{print $5, $9}'
  plutil -p Info.plist
}

check_architectures() {
  local file library archs
  for library in libzstd freetype shaderc_shared libspirv-cross; do
    [ -f "Frameworks/$library.framework/$library" ] || problem "Frameworks/$library.framework is missing."
  done

  for file in "$executable" Frameworks/*.framework/*; do
    if ! file -b "$file" | grep -q Mach-O; then continue; fi

    archs="$(lipo -archs "$file")"
    [ "$archs" = arm64 ] || problem "$file is for '$archs', not arm64."
  done
}

check_unsigned() {
  local file
  for file in embedded.mobileprovision _CodeSignature; do
    [ ! -e "$file" ] || problem "$file is in: the .ipa must be unsigned."
  done
}

# The executable asks for the higher memory limit, in a signature without a certificate: the sideloading tools read the request there.
check_memory_request() {
  local copy="$work/executable" signature entitlements
  # Outside the app, where codesign looks at the file alone.
  cp "$executable" "$copy"

  signature="$(codesign --display --verbose=2 "$copy" 2>&1)"
  grep -q '^Signature=adhoc$' <<< "$signature" || problem "$executable has no signature, or one with a certificate: $signature"

  entitlements="$(codesign --display --entitlements - --xml "$copy" 2>/dev/null | tr -d '[:space:]')"
  grep -qF '<key>com.apple.developer.kernel.increased-memory-limit</key><true/>' <<< "$entitlements" ||
    problem "$executable does not ask for the higher memory limit."
}

# The game's assemblies are in; no SDL, no ASP.NET Core and no desktop files came with them.
check_game_files() {
  local file
  for file in MeitouClient.dll SharpMetal.dll; do
    [ -n "$(find . -name "$file")" ] || problem "$file is missing."
  done

  while IFS= read -r file; do
    [ -z "$file" ] || problem "$file does not belong in the app."
  done <<< "$(find . -iname '*sdl*' -o -iname 'Microsoft.AspNetCore*' -o -name MeitouClient.revision -o -name MeitouClient.runtimeconfig.json)"

  if LC_ALL=C grep -q SDL_ "$executable"; then problem "SDL is linked into $executable."; fi
}

# The icon's files are where Info.plist says, in the sizes that iPhones show: without them iOS shows a blank icon and says nothing.
check_icon() {
  local name scale file size
  name="$(plutil -extract CFBundleIcons.CFBundlePrimaryIcon.CFBundleIconFiles.0 raw Info.plist)" || problem "Info.plist names no icon."

  for scale in 2 3; do
    file="$name@${scale}x.png"
    size="$(sips -g pixelWidth -g pixelHeight "$file" 2>/dev/null | awk '/pixel(Width|Height):/ { printf "%s ", $2 }')"
    [ "$size" = "$((60 * scale)) $((60 * scale)) " ] || problem "$file is missing, or not $((60 * scale)) pixels wide and high."
  done
}

# Without its picture the start screen is only dark and says nothing.
check_start_picture() {
  [ -s StartPicture.png ] || problem "StartPicture.png is missing."
}

check_licences() {
  local file
  for file in LICENSE LICENSE-EXCEPTION.md THIRD_PARTY_NOTICES.md; do
    [ -s "$file" ] || problem "$file is missing."
  done
}

check_platforms() {
  local file platform
  while IFS= read -r -d '' file; do
    if ! file -b "$file" | grep -q Mach-O; then continue; fi

    platform="$(xcrun vtool -show-build "$file" | awk '$1 == "platform" { print toupper($2) }' | sort -u)"
    echo "$file: $platform"
    [ "$platform" = IOS ] || problem "$file is built for '$platform', not iOS."
  done < <(find . -type f -print0)
}

unzip -q "$ipa" -d "$work" || exit 1
cd "$work"/Payload/*.app || exit 1
executable="$(plutil -extract CFBundleExecutable raw Info.plist)" || exit 1

list_contents
check_architectures
check_unsigned
check_memory_request
check_game_files
check_icon
check_start_picture
check_licences
check_platforms
otool -L "$executable"

echo "Problems: $problems"
[ "$problems" -eq 0 ]
