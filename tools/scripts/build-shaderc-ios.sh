#!/usr/bin/env bash
# Builds shaderc_shared.framework for src/Meitou.iOS: Silk.NET.Shaderc.Native ships no library for iOS. How to run it: native-library.sh.
# shaderc v2024.1 with the glslang, SPIRV-Tools and SPIRV-Headers its DEPS file names (Apache-2.0; glslang BSD and MIT), which give the same SPIR-V as
# the desktop libraries of Silk.NET.Shaderc.Native 2.23.0 (docs/ios-port.md "Shader compilers"); change the two together.
. "$(dirname "$0")/native-library.sh"
start_library shaderc_shared 2024.1 "$@"
fetch shaderc eb3b5f0c16313d34f208d90c2fa1e588a23283eed63b101edd5422be6165d528 \
  "https://github.com/google/shaderc/archive/refs/tags/v$version.tar.gz"
fetch glslang aa27e4454ce631c5a17924ce0624eac736da19fc6f5a2ab15a6c58da7b36950f \
  https://github.com/KhronosGroup/glslang/archive/142052fa30f9eca191aa9dcf65359fcaed09eeec.tar.gz
fetch spirv-tools 03ee1a2c06f3b61008478f4abe9423454e53e580b9488b47c8071547c6a9db47 \
  https://github.com/KhronosGroup/SPIRV-Tools/archive/dd4b663e13c07fea4fbb3f70c1c91c86731099f7.tar.gz
fetch spirv-headers 5d866ce34a4b6908e262e5ebfffc0a5e11dd411640b5f24c85a80ad44c0d4697 \
  https://github.com/KhronosGroup/SPIRV-Headers/archive/5e3ad389ee56fca27c9705d093ae5387ce404df4.tar.gz

build_with_cmake "$work/shaderc" shaderc_shared -DSHADERC_SKIP_TESTS=ON -DSHADERC_SKIP_EXAMPLES=ON -DSHADERC_SKIP_COPYRIGHT_CHECK=ON \
  -DSPIRV_SKIP_EXECUTABLES=ON -DENABLE_GLSLANG_BINARIES=OFF \
  "-DSHADERC_GLSLANG_DIR=$work/glslang" "-DSHADERC_SPIRV_TOOLS_DIR=$work/spirv-tools" "-DSHADERC_SPIRV_HEADERS_DIR=$work/spirv-headers"

library="$work/build/libshaderc/libshaderc_shared.so"
if [ "$platform" = ios ]; then library="$work/build/libshaderc/libshaderc_shared.dylib"; fi
finish_library "$library" "$work/shaderc/LICENSE" "$work/glslang/LICENSE.txt" "$work/spirv-tools/LICENSE" "$work/spirv-headers/LICENSE"
