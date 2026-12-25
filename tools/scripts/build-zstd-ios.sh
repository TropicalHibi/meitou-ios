#!/usr/bin/env bash
# Builds libzstd.framework for src/Meitou.iOS: ZstdNet ships no library for iOS. How to run it: native-library.sh.
# Zstandard 1.6.0 (BSD-3-Clause), the version the libraries of ZstdNet 1.6.0 report (ZSTD_versionString); change the two together.
. "$(dirname "$0")/native-library.sh"
start_library libzstd 1.6.0 "$@"
fetch zstd 2ba599ae2a257976278e7e71e998433a387bfd18aa7b78678229fd5d84f5e9b8 \
  "https://github.com/facebook/zstd/releases/download/v$version/zstd-$version.tar.gz"

options="-DZSTD_MULTITHREAD -DXXH_NAMESPACE=ZSTD_"
if [ "$platform" = linux ]; then options="$options -DZSTD_DISABLE_ASM"; fi
# $options is several arguments.
compile_c "$work/libzstd" $options "$work"/zstd/lib/{common,compress,decompress,dictBuilder}/*.c

finish_library "$work/libzstd" "$work/zstd/LICENSE"
