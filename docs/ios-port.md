# iOS

`src/Meitou.iOS` is an iPhone app (`net11.0-ios`, arm64, iOS 27.0 or later, landscape) on .NET's own UIKit and Metal bindings. At launch it checks
that Core, Data, Simulation and the game's assembly work, without game files (`Checks/EngineChecks.cs`). Of the game itself only the mode that
describes its settings runs ([The game's assembly](#the-games-assembly)).

- The screen pulses blue while the checks run, then stays green (all passed) or red (one failed). Orange: no Metal, whatever the checks found.
- The log is `meitou-ios.log` in the Files app, On My iPhone > Meitou; the launch before is in `meitou-ios-previous.log`. Each line is on disk before
  the next step, so after a crash the last `START` line names the check that was running.
- It is not in `MeitouClient.slnx`, so desktop builds do not need the iOS workload.
- `.github/workflows/ios.yml` builds the unsigned `.ipa` (artifact `meitou-ios-unsigned`) for pushes to `ios-port` and pull requests into it. It goes
  on past warnings, fails at the end if there were any, and checks the result with `tools/scripts/check-ipa.sh`.
- `codemagic.yaml` does the same on [Codemagic](https://docs.codemagic.io/specs-macos/xcode-27-2/), started by hand for any branch. Change the two together.
- A sideloading tool signs the `.ipa`, the frameworks in `Frameworks` included. No certificate or profile belongs in the repo or in the workflow.
- The workload set decides the Xcode: 11.0.101.1 (iOS SDK 27.2.11078) takes Xcode 27.2 only. Change `TargetFramework`, the workload set and the
  Xcode in both build files together.
- On a Mac: `dotnet workload install ios --version 11.0.101.1`, every `tools/scripts/build-*-ios.sh` (needs CMake), then
  `dotnet publish src/Meitou.iOS -c Release`.

## The game's assembly

`Meitou.iOS.csproj` references `Meitou.Game.csproj` as it is, and the last check calls its entry point with `--settings-schema`. The reference's
settings and calling the entry point come from [KenshiDroid](https://github.com/udarmolota/KenshiDroid) by udarmolota (GPL-3.0).

- iOS has no ASP.NET Core. **Verified** in a trimmed, precompiled Linux build: neither step needs it, and the only type that does not load is
  `Administration.AdminSite`'s `<Command>d__15`. The check logs such types; they do not fail it.
- `UseAppHost=false` on the reference keeps the game's desktop launcher file out of the published app.
- The game's `Assets` and `locale` folders go beside the executable, where the game reads them. The iOS SDK copies only file types it knows and leaves
  the rest out with a warning, so `GameFiles.targets` marks both folders as resources (`PublishFolderType`). **Verified** with `run.sh files` of
  [the harness](../tools/ios-harness/README.md), which runs that step of the SDK: without the mark it fails on the same 22 files as the Mac build.
- Silk.NET picks SDL for iOS, which would link SDL2, CoreBluetooth and OpenGLES into the app: the project excludes its four packages.
- Silk.NET.Vulkan 2.23.0's iOS version imports 234 functions from `__Internal`, which the iOS SDK has the linker require (**Verified** in
  `dotnet-linker`'s `ListExportedSymbols`). The project leaves it out; the game's own `Silk.NET.Vulkan.dll`, which loads Vulkan at run time, still goes in.
- The check logs the memory use before and after it: on iOS the footprint that counts against the app's limit.

### Runtime settings

`MeitouClient.runtimeconfig.json` is left out of the app. Its settings are **not applied on iOS**; memory settings are chosen when the game runs there.

| Setting | Desktop value |
| --- | --- |
| `System.GC.Server` | true |
| `System.GC.HeapCount` | 4 |
| `System.GC.NoAffinitize` | true |
| `System.GC.Gen0MaxBudget` | 16777216 |
| `System.Runtime.TieredCompilation` | false |
| `System.Runtime.TieredPGO` | false |
| `System.Reflection.Metadata.MetadataUpdater.IsSupported` | false |
| `System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization` | false |

## The platform's parts

`GamePlatform` (`src/Meitou.Game/Host`) holds what the system supplies to the game: the desktop's classes, unless `GamePlatform.Use` replaced them before
the game's entry point. The rules each class follows are in the interfaces' comments. The app's own classes go here:

| Folder in `src/Meitou.iOS` | Holds | Desktop's class |
| --- | --- | --- |
| `Display` | `IMetalDisplay` | `MetalDisplay`, also an `IDesktopWindow` |
| `Input` | `IGameInput` | `SilkGameInput` |
| `Audio` | `IAudioOutput`, fed by `MixBlocks` | `AudioOutput` |
| `Files` | `IGameFolders` | `DesktopFolders` |

The Mac window has [not been tested](metal-backend.md#the-window-on-macos) since it went behind these interfaces.

## Native libraries

The app brings four, each a signed framework that `NativeLibraries` points its package at. One script per library, `tools/scripts/build-*-ios.sh`, builds
it from pinned source whose SHA-256 it checks. With `linux`, the script builds the same source with the same options for
[the harness](../tools/ios-harness/README.md).

| Library | Source | Why the package's own way fails on iOS | What the app does |
| --- | --- | --- | --- |
| Zstandard | 1.6.0 | ZstdNet 1.6.0 has no library for iOS | Resolver on ZstdNet |
| FreeType | 2.13.2, without PNG | `FreeTypeSharp.dll` (net9.0) sets a resolver of its own, which throws `PlatformNotSupportedException` on iOS. The package's iOS library needs 23 libpng functions that it does not bring. | The package's netstandard2.0 DLL, which has no resolver (`FreeType.targets`), and a resolver on it |
| shaderc | v2024.1 | Silk.NET.Shaderc.Native 2.23.0 has no library for iOS | `ResolvingUnmanagedDll`, which .NET raises for the game's own lookup |
| SPIRV-Cross | `vulkan-sdk-1.4.321.0` | None for iOS; Silk.NET looks for it inside the program, and its loader throws `ArgumentNullException` | Silk.NET's platform set to macOS, and a path of the app's in its resolver |

- **Verified** by running each on Linux, and in the packages' code. The netstandard2.0 DLL has the same assembly version and the same 155 imports.
- Both build files keep the built libraries between builds. A script builds its library again unless the two scripts (pinned version, hash and options) and
  Xcode are the same as when it was built (`<library>.stamp`).
- OpenAL Soft is not in: the phone plays the mix through Apple's audio. Voice chat therefore has no microphone on iOS.
- The desktop libraries report Zstandard 1.6.0, FreeType 2.13.2, glslang 14.1.0 and SPIRV-Cross 0.67.0 (**Verified**).

### Shader compilers

The phone compiles the game's shaders as a Mac does ([the shader chain](metal-backend.md#the-shader-chain)), and the libraries have to give the same result
as the desktop's. **Verified** on Linux with `run.sh compare`: the 188 shaders in static strings that compile as they stand give the same SPIR-V and the
same Metal code, byte for byte, with the versions above. SPIRV-Cross of SDK 1.4.328.0, which also reports 0.67.0, changes 34 of them.

`MslTranslator` asks for iOS's Metal code on iOS. **Verified** on Linux with that setting: `MetalComputeKernelTests` passes. Metal's own compiler on the
phone is the app's "Shaders" check.

### FreeType

- PNG is needed only for fonts that store glyphs as PNG pictures (`sbix`, `CBDT`). **Verified** on the 15 font files of a Steam install (`data/gui/fonts` and the
  Japanese, Korean, Russian and Chinese `locale` folders): all have outlines and none has such a table. A mod's font could; those glyphs would not draw.
- **Verified** on Linux: DejaVu Sans and Inter, 400 glyphs at 4 sizes and 4 ways of hinting each, come out the same as with the desktop's library.

## Trimming

The .NET libraries are trimmed, Meitou's and the packages' assemblies are not (`TrimMode=partial`), and every trimming warning fails the job.

- `Trimming/KeptTypes.xml` keeps the .NET types whose members the replication codecs look up by name, and three attributes that code reads and the
  iOS SDK would remove (`TrimAttributes.LinkDescription.xml`, `DebuggerSupport=false`).
- `Trimming/Trimming.props` prints every warning inside packages, and restores two of .NET's defaults for a trimmed app that the iOS SDK misses because
  it sets `PublishTrimmed` too late: `System.Data.DataSet.XmlSerializationIsSupported` off, and IL2121 (a silencing that is not needed) off.
  **Verified** on the Mac build: without the second, `Microsoft.Data.Sqlite` 11.0.0 alone gives two IL2121.
- `Trimming/SilencedWarnings.xml` hides reviewed warnings, one code in one class or method per entry (packages: below), with the reason. An entry also
  hides **new** warnings of that code there: review the whole list after every upstream sync, and remove the entries that `run.sh unused` of
  [the harness](../tools/ios-harness/README.md) lists.
- Reflection-based JSON is on (`JsonSerializerIsReflectionEnabledByDefault`): the saves use it. **Verified** in a trimmed Linux build: with it off,
  `ContainerSave` throws `InvalidOperationException` and the trimmer does not say so. The JSON check covers it.
- **Before the first real game launch**, review `JitWarmup` and its entries: it has methods compiled ahead of use, and iOS has no JIT.
- Before mods, review the entries of `ModHost` and `ModLoadContext`: a mod may need a .NET member that was trimmed.
- The entries for packages hide a code in the **whole package**. Review a package's entries when its version changes and at the first use named here:

| Package | Version | Codes | Acceptable while | Review at first use of |
| --- | --- | --- | --- | --- |
| 0Harmony (Lib.Harmony) | 3.0.0-rc.7 | 16 | nothing is patched | mods |
| MoonSharp.Interpreter (MoonSharp) | 3.0.0-beta.1 | 7 | no Lua runs | Lua, mods |
| Newtonsoft.Json | 13.0.1 | 11 | only DiscordRPC uses it | Discord |
| DiscordRPC (DiscordRichPresence) | 1.6.1.70 | 2 | Discord is not used | Discord |
| Silk.NET.OpenAL | 2.23.0 | 2 | no sound is played | sound |
| Silk.NET.Input.Common | 2.23.0 | 1 | no input is read | input |
| Silk.NET.Windowing.Common | 2.23.0 | 1 | Silk.NET opens no window | input |

## Confirmed on the phone

**Verified** by hand on an iPhone 18 Pro, with the app that only cleared the screen (PR #5): landscape in both directions, full screen, pulsing blue,
back from the Home Screen, lock and unlock.

**Verified** on an iPhone 18 Pro, iOS 27.2.1, .NET 11.0.1, with the checks of Core, Data and Simulation (PR #8): all 8 passed.

| What | Result |
| --- | --- |
| BC textures | supported |
| Dynamic code | supported, not compiled |
| Expression tree | 40 ns per call; plain C# 33 ns |
| Generic method | 229 ns per call |
| 288 commands | built in 69 ms |
| Zstandard 1.6.0, JSON | passed |
