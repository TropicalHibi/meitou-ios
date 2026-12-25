#!/usr/bin/env bash
# Puts what the harness needs outside the repo, in $MEITOU_IOS_TOOLS (default ~/.cache/meitou-ios): the .NET SDK, Zstandard built for Linux and
# Microsoft's iOS reference assembly and, from the iOS SDK, the list of attributes it removes and its build tasks.
# Every download is checked against a pinned hash. Skips what is there already.
set -euo pipefail
sdk=11.0.101
sdk_sha512=295c0ef8402bc44557afca3ec502aae5cff0fd3b0311e3aa617b15b04d5346bec039012c109fc27f116ab4db2b96f3af0846d72b38dfc5fd7d1aa2c0fc2d6c06
# The same Zstandard as tools/scripts/build-zstd-ios.sh, and the iOS SDK of the workload set in .github/workflows/ios.yml: change them together.
zstd=1.6.0
zstd_sha256=2ba599ae2a257976278e7e71e998433a387bfd18aa7b78678229fd5d84f5e9b8
ios=27.2.11078
ios_sha256=30574e609d623b7fdc33ee79f59d6e7dae85fdae2d11a8f98b30350290525c81
ios_sdk_sha256=827be0183b20fb87a209ee62a22b54638e1159c412c5f7b4f9e21273d92d2907

tools="${MEITOU_IOS_TOOLS:-$HOME/.cache/meitou-ios}"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
fetch() { curl --fail --silent --show-error --location --retry 3 --output "$1" "$2"; }

if [ ! -x "$tools/dotnet/dotnet" ]; then
  fetch "$work/sdk.tar.gz" "https://builds.dotnet.microsoft.com/dotnet/Sdk/$sdk/dotnet-sdk-$sdk-linux-x64.tar.gz"
  echo "$sdk_sha512  $work/sdk.tar.gz" | sha512sum -c -
  mkdir -p "$tools/dotnet"
  tar -xzf "$work/sdk.tar.gz" -C "$tools/dotnet"
fi

if [ ! -f "$tools/libzstd.framework/libzstd" ]; then
  fetch "$work/zstd.tar.gz" "https://github.com/facebook/zstd/releases/download/v$zstd/zstd-$zstd.tar.gz"
  echo "$zstd_sha256  $work/zstd.tar.gz" | sha256sum -c -
  tar -xzf "$work/zstd.tar.gz" -C "$work"
  mkdir -p "$tools/libzstd.framework"
  gcc -O3 -fPIC -shared -DZSTD_DISABLE_ASM -DZSTD_MULTITHREAD -DXXH_NAMESPACE=ZSTD_ \
    "$work/zstd-$zstd"/lib/{common,compress,decompress,dictBuilder}/*.c -o "$tools/libzstd.framework/libzstd" -lpthread
fi

if [ ! -f "$tools/ios-ref/Microsoft.iOS.dll" ]; then
  package=microsoft.ios.ref.net11.0_27.2
  fetch "$work/ios.nupkg" "https://api.nuget.org/v3-flatcontainer/$package/$ios/$package.$ios.nupkg"
  echo "$ios_sha256  $work/ios.nupkg" | sha256sum -c -
  mkdir -p "$tools/ios-ref"
  unzip -q -j "$work/ios.nupkg" ref/net11.0/Microsoft.iOS.dll -d "$tools/ios-ref"
fi

if [ ! -f "$tools/ios-ref/TrimAttributes.LinkDescription.xml" ] || [ ! -f "$tools/ios-sdk-tasks/Xamarin.MacDev.Tasks.dll" ]; then
  package=microsoft.ios.sdk.net11.0_27.2
  fetch "$work/ios-sdk.nupkg" "https://api.nuget.org/v3-flatcontainer/$package/$ios/$package.$ios.nupkg"
  echo "$ios_sdk_sha256  $work/ios-sdk.nupkg" | sha256sum -c -
  mkdir -p "$tools/ios-ref" "$tools/ios-sdk-tasks"
  unzip -q -o -j "$work/ios-sdk.nupkg" tools/TrimAttributes.LinkDescription.xml -d "$tools/ios-ref"
  unzip -q -o -j "$work/ios-sdk.nupkg" 'tools/msbuild/net11.0/*.dll' -d "$tools/ios-sdk-tasks"
fi

echo "Ready in $tools"
