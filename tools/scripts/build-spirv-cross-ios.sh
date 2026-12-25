#!/usr/bin/env bash
# Builds libspirv-cross.framework for src/Meitou.iOS: Silk.NET.SPIRV.Cross.Native ships no library for iOS. How to run it: native-library.sh.
# SPIRV-Cross of Vulkan SDK 1.4.321.0 (Apache-2.0), which gives the same Metal code as the desktop libraries of Silk.NET.SPIRV.Cross.Native 2.23.0
# (docs/ios-port.md "Shader compilers"); change the two together.
. "$(dirname "$0")/native-library.sh"
start_library libspirv-cross 1.4.321 "$@"
fetch spirv-cross 6037555620c27105bf1d4068a6eeb4b0d7953630d556a1ca9799dfe06fd2fb68 \
  "https://github.com/KhronosGroup/SPIRV-Cross/archive/refs/tags/vulkan-sdk-$version.0.tar.gz"

build_with_cmake "$work/spirv-cross" spirv-cross-c-shared -DSPIRV_CROSS_SHARED=ON -DSPIRV_CROSS_STATIC=OFF -DSPIRV_CROSS_CLI=OFF \
  -DSPIRV_CROSS_ENABLE_TESTS=OFF

library="$work/build/libspirv-cross-c-shared.so"
if [ "$platform" = ios ]; then library="$work/build/libspirv-cross-c-shared.dylib"; fi
finish_library "$library" "$work/spirv-cross/LICENSE"
