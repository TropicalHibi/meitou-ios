# iOS

`src/Meitou.iOS` is an iPhone app (`net11.0-ios`, arm64, iOS 27.0 or later, landscape) on .NET's own UIKit and Metal bindings. At launch it checks
that Core, Data, Simulation and the game's assembly work, without game files (`Checks/EngineChecks.cs`), while a test screen (`Trial`) uses the
[platform's parts](#the-platforms-parts) in the game's place, under a panel about [the player's Kenshi files](#the-kenshi-files). The panel's buttons then
[start the game](#starting-the-game).

- The screen pulses: blue while the checks run, then green (all passed) or red (one failed). A tap or a key makes it flash white, and a soft tone
  sounds every two seconds. Orange: Metal or the test screen failed; the reason is in the logs.
- `Logs/log.txt` in the same folder as the log below is the game's own log: the folders, frame times, input, sound and interruptions of the test screen.
- The log is `meitou-ios.log` in the Files app, On My iPhone > Meitou; the launch before is in `meitou-ios-previous.log`. Each line is on disk before
  the next step, so after a crash the last `START` line names the check that was running.
- It is not in `MeitouClient.slnx`, so desktop builds do not need the iOS workload.
- `.github/workflows/ios.yml` builds the unsigned `.ipa` (artifact `meitou-ios-unsigned`) for pushes to `ios-port` and pull requests into it. It goes
  on past warnings, fails at the end if there were any, and checks the result with `tools/scripts/check-ipa.sh`.
- `codemagic.yaml` does the same on [Codemagic](https://docs.codemagic.io/specs-macos/xcode-27-2/), started by a push to the branch `codemagic`,
  which is used for nothing else, or by hand for any branch. The push reaches it through a webhook in the repo's settings, for push events only; a fork has
  its own settings, so its pushes and pull requests start nothing. A build is stopped after 20 minutes. Change the two together.
- A sideloading tool signs the `.ipa`, the frameworks in `Frameworks` included. No certificate or profile belongs in the repo or in the workflow.
- **Observed**: [iloader](https://github.com/nab138/iloader) installs it. When its sign-in failed with error -29004, "Reset Anisette State" and the
  anisette server "SideStore (.io)" in its settings helped.
- `.github/workflows/pr-tests.yml` runs the desktop's quick tests on every pull request, on Linux. It repeats the `quick` job of upstream's `tests.yml`:
  compare the two after an upstream sync. It leaves out the tests marked `[Slow]` (those that need Kenshi's files or a GPU are among them) and `[Bench]`
  (they assert a timing), and `tests.yml`'s replay checks on Windows and macOS. It does not build or check the iPhone app: `ios.yml` and
  [the harness](../tools/ios-harness/README.md) do.
- The workload set decides the Xcode: 11.0.101.1 (iOS SDK 27.2.11078) takes Xcode 27.2 only. Change `TargetFramework`, the workload set and the
  Xcode in both build files together.
- On a Mac: `dotnet workload install ios --version 11.0.101.1`, every `tools/scripts/build-*-ios.sh` (needs CMake), then
  `dotnet publish src/Meitou.iOS -c Release`.

## The game's assembly

`Meitou.iOS.csproj` references `Meitou.Game.csproj` as it is, and the check "Game" calls its entry point with `--settings-schema`. The reference's
settings and calling the entry point come from [KenshiDroid](https://github.com/udarmolota/KenshiDroid) by udarmolota (GPL-3.0).

- iOS has no ASP.NET Core. **Verified** in a trimmed, precompiled Linux build and on the phone: neither step needs it, and the only type that does not
  load is `Administration.AdminSite`'s `<Command>d__15`. The check logs such types; they do not fail it.
- That type answers commands sent from a dedicated server's admin page. Only `HeadlessGameLoop` (`--no-gpu`) starts the page, and only with `--server`,
  an admin port and a password, so singleplayer does not reach it. `JitWarmup` lists every type of the game, but goes on without those that do not load.
- The app carries Meitou's `LICENSE`, `LICENSE-EXCEPTION.md` and `THIRD_PARTY_NOTICES.md`, as the desktop's packages do; `check-ipa.sh` looks for them.
- `UseAppHost=false` on the reference keeps the game's desktop launcher file out of the published app.
- The game's `Assets` and `locale` folders go beside the executable, where the game reads them. The iOS SDK copies only file types it knows and leaves
  the rest out with a warning, so `GameFiles.targets` marks both folders as resources (`PublishFolderType`). **Verified** with `run.sh files` of
  [the harness](../tools/ios-harness/README.md), which runs that step of the SDK: without the mark it fails on the same 22 files as the Mac build.
- Silk.NET picks SDL for iOS, which would link SDL2, CoreBluetooth and OpenGLES into the app: the project excludes its four packages.
- Silk.NET.Vulkan 2.23.0's iOS version imports 234 functions from `__Internal`, which the iOS SDK has the linker require (**Verified** in
  `dotnet-linker`'s `ListExportedSymbols`). The project leaves it out; the game's own `Silk.NET.Vulkan.dll`, which loads Vulkan at run time, still goes in.
- The check logs the memory use before and after it: on iOS the footprint that counts against the app's limit.

### Starting the game

Once the Kenshi files are ready and the checks are over, the panel offers four steps. The last three take the screen until the app is closed
(`Start/GameLauncher`, `Start/GameThread`).

| Button | `--start` | What runs |
| --- | --- | --- |
| Check all shaders | `shaders` | The 188 whole shaders in the game's static strings go through Metal's compiler; `shaders.log` lists the refusals |
| First picture | `picture` | The game's loading screen, with nothing loading |
| Test floor | `floor` | The game with `--sandbox 1`: one character on a flat floor |
| Main menu | `menu` | The game's normal start |

- `--start <step>` among the app's launch arguments starts a step by itself. `Logs/test-status.txt` says how far it is: `waiting`, then `Floor: done` or
  `Floor: ended`. `tools/scripts/phone-test.ps1` uses both to go through the steps from a Windows PC.
- `Documents/launch-options.txt` adds [launch options](launch-options.md) after the app's own (`Start/GameArguments`), so they win. A word
  `MEITOU_...=value` is an environment variable, and a line that starts with # is left out. It is read when the app starts.
- A first start writes the settings file with the Potato preset and without Discord (`Start/FirstSettings`); without a file the game takes High.
- `--metal-gpu-budget` is a third of the memory iOS lets the app use, at least 1024 MB: the game's default is made for Macs.
- `Logs/log.txt` gets the time, shader time and memory of each loading step, the frame times, and a line whenever the memory use changed by 128 MB.
- The screen stays on while the game is in front.
- .NET on iOS has no `Process.TotalProcessorTime`, console input or process start: they throw `PlatformNotSupportedException` (**Verified** in 11.0.1's
  `Process.iOS.cs` and with the platform analyzer). `GameConsole.CloseLog` reads the console again, so the app takes its log off the console instead
  before the game opens `log.txt` anew (`Start/AppLog`): with both, two writers would write over each other (**Verified** on Linux). Don't set
  `MEITOU_LOG_TIMES` there.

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
the game's entry point. The rules each class follows are in the interfaces' comments.

| Interface | iPhone's class in `src/Meitou.iOS` | Desktop's class |
| --- | --- | --- |
| `IMetalDisplay` | `Display/PhoneDisplay` | `MetalDisplay`, also an `IDesktopWindow` |
| `IGameInput` | `Input/PhoneInput` | `SilkGameInput` |
| `IAudioOutput`, fed by `MixBlocks` | `Audio/PhoneAudio` | `AudioOutput` |
| `IGameFolders` | `Files/PhoneFolders` | `DesktopFolders` |

- **Threads:** the game runs on a thread of its own with an 8 MB stack. The main thread only posts sizes, keys and touches, which the game thread takes
  in `HandleEvents`. The main thread never waits for the game.
- **Background:** iOS [refuses GPU work](https://developer.apple.com/documentation/metal/preparing-your-metal-app-to-run-in-the-background) that is not
  scheduled when the app goes to the background. Every command buffer goes through `IMetalDisplay.Commit`, where `BackgroundGate` holds it, from any
  thread, until the app is back; the main thread waits until those sent before are scheduled. Between two frames the gate holds the game thread itself.
- **Frame rate:** iOS keeps the app at 60 without `CADisableMinimumFrameDurationOnPhone` in `Info.plist`.
- **Input:** a Bluetooth keyboard, and a tap as a left click. On-screen controls can post to the same `PhoneInput`.
- **Sound:** an Apple audio queue, without OpenAL. The ring switch mutes it. The voice chat microphone is off: it uses OpenAL directly.
- **Files:** .NET's per-user data folder is the app's Documents, so settings and saves are in `Documents/Meitou`, seen in the Files app and backed up.
  Logs go to `Documents/Logs`, screenshots to `Documents/Screenshots`. `--cache-root` is to be `Library/Caches/Meitou`, which is not backed up.
  **Verified** in .NET 11.0.1's iOS library (`Environment.GetFolderPath`).
- SharpMetal marks its types as macOS only, so the files in `Display` that use it silence CA1416. Its calls go to the Objective-C runtime, as on a Mac.

The Mac window has [not been tested](metal-backend.md#the-window-on-macos) since it went behind these interfaces.

## The Kenshi files

The app ships no game files. The player copies their own Kenshi folder into the app's folder; `Files/KenshiFolder` finds, counts and reads it, and never
writes to it. The panel (`Display/FilesPanel`) shows the result; the details are in `kenshi-files.log`, beside `meitou-ios.log`.

**Copying:** the [install guide](ios-install.md#2-copy-kenshi-to-the-phone) has the steps. **Verified** on the phone (below): the copy over the cable and
its size. A copy without mods leaves out `mods` and `data/mods.cfg`: without `mods.cfg` the game starts without mods, and a mod it lists that is not there
is skipped.

- **Deleting the app deletes the Kenshi files and the saves with it.** Installing a build over it with the same Apple account keeps them; another account
  makes a separate app, since the sideloading tool adds the team's ID to the app's name.
- The check never writes there, but the game does: it stores the language in `settings.cfg` and its mod list in `data/mods.cfg`. Once it has run, the
  number of bytes can differ from the PC's.
- Kenshi's own saves are not in that folder ([where saves live](formats/save.md#where-saves-live)). Meitou's go to `Documents/Meitou/save`.
- The check needs the four base data files and `resources.cfg`, reads the data without mods, and repeats while the number or size of the files changes.
  A copy that pauses for over 3 seconds counts as finished: tap Check again before comparing the numbers.
  Folders that `resources.cfg` names and that are not there are only listed, since the game goes on without them.
- A cut-off texture or sound is not noticed: only the data files are read to their end.
- The folder is marked as left out of iCloud and device backups at every check, since copying it anew loses the mark (`Files/BackupMark`).
- iPhone storage tells `Data` from `data`. `GameFiles.Resolve` finds other capitals, also below folders that may be entered but not listed.
  **Verified** on Linux (`GameFilesTests`) and on the phone, by the check "File name capitals" below the app's own folder.
- The `data` folder, the four base data files, `data/mods.cfg` and `data/particles` are opened exactly as written: the panel names one whose capitals
  differ.
- The panel's Copy and Paste use the clipboard through the game's input, as the game does.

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
- `GameMetadata.Load` silences IL2026 for loading any type or field of the game's assembly, because that assembly is not trimmed. If it ever is, that
  has to be reworked.
- **Before the first real game launch**, review `JitWarmup` and its entries: it has methods compiled ahead of use, and iOS has no JIT.
- Before mods, review the entries of `ModHost` and `ModLoadContext`: a mod may need a .NET member that was trimmed.
- The entries for packages hide a code in the **whole package**. Review a package's entries when its version changes and at the first use named here:

| Package | Version | Codes | Acceptable while | Review at first use of |
| --- | --- | --- | --- | --- |
| 0Harmony (Lib.Harmony) | 3.0.0-rc.7 | 16 | nothing is patched | mods |
| MoonSharp.Interpreter (MoonSharp) | 3.0.0-beta.1 | 7 | no Lua runs | Lua, mods |
| Newtonsoft.Json | 13.0.1 | 11 | only DiscordRPC uses it | Discord |
| DiscordRPC (DiscordRichPresence) | 1.6.1.70 | 2 | Discord is not used | Discord |
| Silk.NET.OpenAL | 2.23.0 | 2 | sound does not go through OpenAL | OpenAL |
| Silk.NET.Input.Common | 2.23.0 | 1 | only its key and button names are used | its devices |
| Silk.NET.Windowing.Common | 2.23.0 | 1 | Silk.NET opens no window | its windows |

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

**Verified** on the same phone and versions, with the check of the game (PR #9): blue, then green, all 9 passed. The app was commit b3637e0af, built by
Codemagic without warnings.

| What | Result |
| --- | --- |
| App size | 236 MB installed |
| GPU | Apple A20 Pro, BC textures supported |
| Dynamic code | supported, not compiled |
| Expression tree | 34 ns per call; plain C# 25 ns; first compile 2.9 ms |
| Generic method | 209 ns per call |
| Simulation codec | write 405 ns, read 340 ns |
| 289 commands | built, with the first write, in 97 ms |
| Zstandard 1.6.0 | 256 KiB packed in 0.9 ms, unpacked in 0.4 ms |
| JSON | first write 13.3 ms, first read 1.1 ms |
| The game's assembly | loaded in 13 ms; 5552 types, 1 not loaded (above) |
| `--settings-schema` | 23 ms; 11 sections, 181 settings |
| Memory | 117.5 MB before the check of the game, 158.3 MB after |

**Verified** on the same phone and versions, with the platform's parts and the native libraries (PR #16, commit 4e15b3261): blue, then green, all 13 passed
in half a second. The test screen pulsed and flashed on a tap; silent mode muted its tone; drawing and sound stopped and went on around the Home Screen and
the lock.

| What | Result |
| --- | --- |
| Screen | 2622 x 1206, 60 frames per second; longest frame 32.8 ms |
| A Metal call from C# | 35 ns |
| Sound | played on the speaker |
| Settings, logs, screenshots, caches | their folders can be written to |
| FreeType 2.13.2 | font opened in 2.5 ms, a square of 8 x 8 pixels drawn |
| One small shader, first use | GLSL to SPIR-V 38 ms, to Metal's language 9 ms, compiled by Metal in 128 ms |

**Verified** on the same phone and versions, with the check of the player's Kenshi files (PR #17, commit 89b527e6e): blue, then green, all 15 passed in
0.6 seconds.

| What | Result |
| --- | --- |
| Copy from the PC over the cable | about 20 minutes with pymobiledevice3 |
| Files found | 15514 files, 12317637920 bytes: the same as on the PC |
| Game data, without mods | 55154 records, read in about 0.3 s |
| Memory | 157 MB before reading it, 301 MB after |
| Names with other capitals | found |
| Left out of backups | the folder's mark is set |
| Copy and paste | both ways with Notes |
| The same build installed over the app | the files stayed, found in about 3 s |

**Verified** by hand and with `phone-test.ps1` on the same phone, with the Kenshi files (PR #17, commit 89b527e6e, and PR #19, commit 50116492): all four
steps of [Starting the game](#starting-the-game) end without a crash report, and all 16 checks pass. The loading picture, the character on the floor and the
menu with its 3D scene show; the Options button works. The picture goes on after 10 seconds on the Home Screen, and the screen stays on past a 30-second
auto-lock. The menu's text is very small.

| What | Result |
| --- | --- |
| The increased memory limit | granted: 6144 MB; the GPU recommends 8192 MB |
| Test floor | 1581 MB when shown |
| Main menu, Potato, 1311 x 603 | loaded in about 50 s; 4495 MB when shown, 3838 MB soon after |
| Main menu, first 600 frames | 19 ms each, 434.5 ms at most |
| Check all shaders | 47 s; 178 passed, 10 refused, 14 not whole |

The 10 refused shaders are not ones the game compiles. Their static strings are sources with more samplers than Metal's 16; the renderers port them to read
their textures through [the bindless table](metal-backend.md#the-bindless-table) first. **Verified** on Linux: the ported ones have no sampler outside the table.
