# iOS

`src/Meitou.iOS` is an iPhone app (`net11.0-ios`, arm64, iOS 27.0 or later, landscape) on .NET's own UIKit and Metal bindings. At launch it checks
that Core, Data, Simulation and the game's assembly work, without game files (`Checks/EngineChecks.cs`), while a test screen (`Trial`) uses the
[platform's parts](#the-platforms-parts) in the game's place, under a panel about [the player's Kenshi files](#the-kenshi-files). Of the game itself only the mode that describes its settings runs
([The game's assembly](#the-games-assembly)).

- The screen pulses: blue while the checks run, then green (all passed) or red (one failed). A tap or a key makes it flash white, and a soft tone
  sounds every two seconds. Orange: Metal or the test screen failed; the reason is in the logs.
- `Logs/log.txt` in the same folder as the log below is the game's own log: the folders, frame times, input, sound and interruptions of the test screen.
- The log is `meitou-ios.log` in the Files app, On My iPhone > Meitou; the launch before is in `meitou-ios-previous.log`. Each line is on disk before
  the next step, so after a crash the last `START` line names the check that was running.
- It is not in `MeitouClient.slnx`, so desktop builds do not need the iOS workload.
- `.github/workflows/ios.yml` builds the unsigned `.ipa` (artifact `meitou-ios-unsigned`) for pushes to `ios-port` and pull requests into it. It goes
  on past warnings, fails at the end if there were any, and checks the result with `tools/scripts/check-ipa.sh`.
- `codemagic.yaml` does the same on [Codemagic](https://docs.codemagic.io/specs-macos/xcode-27-2/), started by hand for any branch. Change the two together.
- A sideloading tool signs the `.ipa`, `Frameworks/libzstd.framework` included. No certificate or profile belongs in the repo or in the workflow.
- **Observed**: [iloader](https://github.com/nab138/iloader) installs it. When its sign-in failed with error -29004, "Reset Anisette State" and the
  anisette server "SideStore (.io)" in its settings helped.
- The workload set decides the Xcode: 11.0.101.1 (iOS SDK 27.2.11078) takes Xcode 27.2 only. Change `TargetFramework`, the workload set and the
  Xcode in both build files together.
- On a Mac: `dotnet workload install ios --version 11.0.101.1`, `tools/scripts/build-zstd-ios.sh`, then
  `dotnet publish src/Meitou.iOS -c Release`.

## The game's assembly

`Meitou.iOS.csproj` references `Meitou.Game.csproj` as it is, and the last check calls its entry point with `--settings-schema`. The reference's
settings and calling the entry point come from [KenshiDroid](https://github.com/udarmolota/KenshiDroid) by udarmolota (GPL-3.0).

- iOS has no ASP.NET Core. **Verified** in a trimmed, precompiled Linux build and on the phone: neither step needs it, and the only type that does not
  load is `Administration.AdminSite`'s `<Command>d__15`. The check logs such types; they do not fail it.
- That type answers commands sent from a dedicated server's admin page. Only `HeadlessGameLoop` (`--no-gpu`) starts the page, and only with `--server`,
  an admin port and a password, so singleplayer does not reach it. `JitWarmup` lists every type of the game, but goes on without those that do not load.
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
the game's entry point. The rules each class follows are in the interfaces' comments.

| Interface | iPhone's class in `src/Meitou.iOS` | Desktop's class |
| --- | --- | --- |
| `IMetalDisplay` | `Display/PhoneDisplay` | `MetalDisplay`, also an `IDesktopWindow` |
| `IGameInput` | `Input/PhoneInput` | `SilkGameInput` |
| `IAudioOutput`, fed by `MixBlocks` | `Audio/PhoneAudio` | `AudioOutput` |
| `IGameFolders` | `Files/PhoneFolders` | `DesktopFolders` |

- **Threads:** the game runs on a thread of its own with an 8 MB stack. The main thread only posts sizes, keys and touches, which the game thread takes
  in `HandleEvents`. The game thread must never wait for the main one: `PhoneDisplay.Leave` has the main thread wait for the game.
- **Background:** iOS [refuses GPU work](https://developer.apple.com/documentation/metal/preparing-your-metal-app-to-run-in-the-background) that is not
  scheduled when the app goes to the background. `BackgroundGate` holds the game thread between two frames until the app is back.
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

**Copying.** The phone needs room for the whole folder (Steam lists 14 GB for Kenshi, mods come on top).

1. On the PC, copy the `Kenshi` folder (Steam: Manage > Browse local files, one folder up) to a USB drive formatted as exFAT.
2. To play without mods, delete `mods` and `data/mods.cfg` **on the USB drive**. Without `mods.cfg` the game starts without mods; a mod it lists that is not
   there is skipped.
3. On the phone, open the Files app and copy the folder from the drive into On My iPhone > Meitou, so that `Meitou/Kenshi/data/gamedata.base` exists.
4. Open the app. Its number of files and bytes must be those of the folder on the drive.

**Deleting the app deletes the Kenshi files and the saves with it.** Install a newer build over the old one instead.

- Kenshi's own saves are not in that folder ([where saves live](formats/save.md#where-saves-live)). Meitou's go to `Documents/Meitou/save`.
- The check needs the four base data files and `resources.cfg`, reads the data without mods, and repeats while the number or size of the files changes.
  A copy that pauses for over 3 seconds counts as finished: tap Check again before comparing the numbers.
  Folders that `resources.cfg` names and that are not there are only listed, since the game goes on without them.
- A cut-off texture or sound is not noticed: only the data files are read to their end.
- The folder is marked as left out of iCloud and device backups at every check, since copying it anew loses the mark (`Files/BackupMark`).
- iPhone storage tells `Data` from `data`. `GameFiles.Resolve` finds other capitals, also below folders that may be entered but not listed.
  **Verified** on Linux (`GameFilesTests`). That an iPhone app can't list the folders above its own is expected, not yet seen on a phone; the check
  "File name capitals" goes through them.
- The `data` folder, the four base data files, `data/mods.cfg` and `data/particles` are opened exactly as written: the panel names one whose capitals
  differ.
- The panel's Copy and Paste use the clipboard through the game's input, as the game does.

## Zstandard

ZstdNet 1.6.0 has no library for iOS. `tools/scripts/build-zstd-ios.sh` builds one from the official 1.6.0 source, whose SHA-256 it checks, and
`ZstdLibrary` points ZstdNet at it. **Verified**: the Linux library in the ZstdNet 1.6.0 package reports 1.6.0 (`ZSTD_versionString`).

## FreeType

The iOS library in FreeTypeSharp 3.1.0 (`FreeType2.xcframework`) needs 23 libpng functions that the package does not bring, so an app with it does not
link. **Verified** with the library's symbol list and a Mac build. `Meitou.iOS.csproj` leaves the package's files out; the `FreeTypeSharp.dll` the game is
compiled against still goes in and imports from `freetype`. Text cannot be drawn on iOS until a FreeType library is added.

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
