#!/usr/bin/env bash
# Builds freetype.framework for src/Meitou.iOS: the iOS library in FreeTypeSharp needs libpng, which it does not bring. How to run it: native-library.sh.
# FreeType 2.13.2 (FreeType License), the version FreeTypeSharp 3.1.0's desktop libraries report; change the two together.
# Without PNG: no Kenshi font has PNG glyphs (docs/ios-port.md "FreeType"). The rest is off so that no library of the build machine gets in.
. "$(dirname "$0")/native-library.sh"
start_library freetype 2.13.2 "$@"
fetch freetype 12991c4e55c506dd7f9b765933e62fd2be2e06d421505d7950a132e4f1bb484d \
  "https://downloads.sourceforge.net/project/freetype/freetype2/$version/freetype-$version.tar.xz"

build_with_cmake "$work/freetype" freetype -DBUILD_SHARED_LIBS=ON \
  -DFT_DISABLE_PNG=ON -DFT_DISABLE_ZLIB=ON -DFT_DISABLE_BZIP2=ON -DFT_DISABLE_BROTLI=ON -DFT_DISABLE_HARFBUZZ=ON

library="$work/build/libfreetype.so"
if [ "$platform" = ios ]; then library="$work/build/libfreetype.dylib"; fi
finish_library "$library" "$work/freetype/docs/FTL.TXT"
