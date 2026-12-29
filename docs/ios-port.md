# iOS

`src/Meitou.iOS` is an iPhone app (`net11.0-ios`, arm64, iOS 27.0 or later, landscape) on .NET's own UIKit and Metal bindings. At launch it checks
that Core, Data, Simulation and the game's assembly work, without game files (`Checks/EngineChecks.cs`), while a test screen (`Trial`) uses the
[platform's parts](#the-platforms-parts) in the game's place, under a panel about [the player's Kenshi files](#the-kenshi-files). The panel's buttons then
[start the game](#starting-the-game).

- The start screen is dark, with the planets of Meitou's icon (`assets/branding/meitou-icon-2048.png`) until the game starts. The panel's first line says
  whether the checks run or all passed; a red bar means that one failed. Orange: Metal or the test screen failed; the reason is in the logs.
- `Logs/log.txt` in the same folder as the log below is the game's own log: the folders, frame times, input and interruptions of the test screen.
- The log is `meitou-ios.log` in the Files app, On My iPhone > Meitou; the launch before is in `meitou-ios-previous.log`. Each line is on disk before
  the next step, so after a crash the last `START` line names the check that was running.
- It is not in `MeitouClient.slnx`, so desktop builds do not need the iOS workload.
- `.github/workflows/ios.yml` builds the unsigned `.ipa` (artifact `meitou-ios-unsigned`) for pushes to `ios-port` and pull requests into it. It goes
  on past warnings, fails at the end if there were any, and checks the result with `tools/scripts/check-ipa.sh`.
- `codemagic.yaml` does the same on [Codemagic](https://docs.codemagic.io/specs-macos/xcode-27-2/), started by a push to the branch `codemagic`,
  which is used for nothing else, or by hand for any branch. The push reaches it through a webhook in the repo's settings, for push events only; a fork has
  its own settings, so its pushes and pull requests start nothing. A build is stopped after 20 minutes. Change the two together.
- A sideloading tool signs the `.ipa`, the frameworks in `Frameworks` included. No certificate or profile belongs in the repo or in the workflow.
  The build only gives the executable a signature without a certificate, which carries [the request for more memory](#the-memory-limit).
- **Observed**: [iloader](https://github.com/nab138/iloader) installs it. When its sign-in failed with error -29004, "Reset Anisette State" and the
  anisette server "SideStore (.io)" in its settings helped. On 2026-12-28 that server was down: the settings list others.
- `.github/workflows/pr-tests.yml` runs the desktop's quick tests on every pull request, on Linux. It repeats the `quick` job of upstream's `tests.yml`:
  compare the two after an upstream sync. It leaves out the tests marked `[Slow]` (those that need Kenshi's files or a GPU are among them) and `[Bench]`
  (they assert a timing), and `tests.yml`'s replay checks on Windows and macOS. It does not build or check the iPhone app: `ios.yml` and
  [the harness](../tools/ios-harness/README.md) do.
- The workload set decides the Xcode: 11.0.101.1 (iOS SDK 27.2.11078) takes Xcode 27.2 only. Change `TargetFramework`, the workload set and the
  Xcode in both build files together.
- On a Mac: `dotnet workload install ios --version 11.0.101.1`, every `tools/scripts/build-*-ios.sh` (needs CMake), then
  `dotnet publish src/Meitou.iOS -c Release`.

### Releases

- A release is the `.ipa` of a green run of `ios.yml` that passed the phone test, not a new build, renamed to `<tag>.ipa`. No app code may
  differ between that run's commit and the tag.
- Its tag and title are `meitou-<Meitou's version>-iOS-<app's version>`, such as `meitou-0.52.0-iOS-0.1`: the Meitou release it is based on, then
  `ApplicationDisplayVersion`. Meitou's own releases use `v<version>`. The notes name the commit it was built from.
- `ApplicationDisplayVersion` goes up before the first build after a release: bug reports name it.

## The game's assembly

`Meitou.iOS.csproj` references `Meitou.Game.csproj` as it is, and the check "Game" calls its entry point with `--settings-schema`. The reference's
settings and calling the entry point come from [KenshiDroid](https://github.com/udarmolota/KenshiDroid) by udarmolota (GPL-3.0).

- iOS has no ASP.NET Core. **Verified** in a trimmed, precompiled Linux build and on the phone: neither step needs it, and the only type that does not
  load is the compiled form of `Administration.AdminSite.Command` (`<Command>d__18`). The check logs such types; they do not fail it.
- That type answers commands sent from a dedicated server's admin page. Only `HeadlessGameLoop` (`--no-gpu`) starts the page, and only with `--server`,
  an admin port and a password, so singleplayer does not reach it. `JitWarmup` lists every type of the game, but goes on without those that do not load.
- The app carries Meitou's `LICENSE`, `LICENSE-EXCEPTION.md` and `THIRD_PARTY_NOTICES.md`, as the desktop's packages do; `check-ipa.sh` looks for them.
- The icon is two plain files, `AppIcon/AppIcon60x60@2x.png` and `@3x.png`, named in `Info.plist` ([Apple](https://developer.apple.com/documentation/bundleresources/information-property-list/cfbundleicons/cfbundleprimaryicon)):
  no asset catalog has to be compiled. They are `assets/branding/meitou-icon-2048.png` at 86% of the width on the colour (14, 13, 16), since iOS wants no
  transparency. `check-ipa.sh` fails without them.
- `UseAppHost=false` on the reference keeps the game's desktop launcher file out of the published app.
- The game's `Assets` and `locale` folders go beside the executable, where the game reads them. The iOS SDK copies only file types it knows and leaves
  the rest out with a warning, so `GameFiles.targets` marks both folders as resources (`PublishFolderType`). **Verified** with `run.sh files` of
  [the harness](../tools/ios-harness/README.md), which runs that step of the SDK: without the mark it fails on the same 22 files as the Mac build.
- Silk.NET picks SDL for iOS, which would link SDL2, CoreBluetooth and OpenGLES into the app: the project excludes its four packages.
- Silk.NET.Vulkan 2.23.0's iOS version imports 234 functions from `__Internal`, which the iOS SDK has the linker require (**Verified** in
  `dotnet-linker`'s `ListExportedSymbols`). The project leaves it out; the game's own `Silk.NET.Vulkan.dll`, which loads Vulkan at run time, still goes in.
- The check logs the memory use before and after it: on iOS the footprint that counts against the app's limit.

### Starting the game

Once the Kenshi files are ready and the checks are over, the panel offers these steps. All but the shader check take the screen until the app is closed
(`Start/GameLauncher`, `Start/GameThread`).

| Button | `--start` | What runs |
| --- | --- | --- |
| Check all shaders | `shaders` | The 191 whole shaders in the game's static strings, as the game compiles them, go through Metal's compiler; `shaders.log` lists the refusals |
| First picture | `picture` | The game's loading screen, with nothing loading |
| Test floor | `floor` | The game with `--sandbox 1`: one character on a flat floor |
| Main menu | `menu` | The game's normal start |
| New game | `newgame` | `--new-game Wanderer` |
| Continue | `continue` | `--load` with the newest whole save, Meitou's or one in the Kenshi folder; off without one |
| Benchmark | `benchmark` | `--benchmark` with `shark-flyby` at the chosen preset; results in `Documents/Benchmark`, then the game ends ([more](#the-benchmark)) |
| None | `defaults` | The main menu in an empty data folder in the caches (`Start/DefaultsTest`), as after a first install, then changed settings and Restore defaults. `log.txt` has a line `defaults  the same ...`, or one `FAILED` for each setting that differs; then the game ends |

- `--start <step>` among the app's launch arguments starts a step by itself, a benchmark at Potato or at `--preset <low or medium>`.
  `Logs/test-status.txt` says how far it is: `waiting`, then `Floor: done` or `Floor: ended`. `tools/scripts/phone-test.ps1` uses both to go through
  the steps from a Windows PC; its `leave` step opens the phone's Settings over the game and waits for the save.
- `Documents/launch-options.txt` adds [launch options](launch-options.md) after the app's own (`Start/GameArguments`), so they win. A word
  `MEITOU_...=value` is an environment variable, single quotes keep double ones inside (`--exec 'gfx "Grass density x" 1'`), and a line that starts
  with # is left out. It is read when the app starts.
- A first start writes the settings file with the Potato preset, the frame limit 60, the larger interface and without Discord, tutorial hints
  or Instant replay (`Start/FirstSettings`); without a file the game takes High. Restore defaults brings these back too
  (`GamePlatform.FirstSettings`), besides what it resets on a PC; it leaves Instant replay as it is, on a PC too.
  The harness's check "Restore defaults" compares the two over stand-ins for the graphics settings, also after a restart; the step `defaults` does so
  with the real ones.
- Instant replay, on by default on a PC, records every tick into up to 256 MB ([replay](replay.md#capture)). `ReplaySettings` also turns it off once in
  settings from before v0.54.0, which don't have it, before anything else saves them (`FirstSettings.Update`).
- `--fps-limit <n>` in that file is the [frame limit](#the-platforms-parts) at the start, 0 for none; the game saves it like one chosen
  in its settings. The benchmark always runs without one.
- `--metal-gpu-budget` is a third of the memory iOS lets the app use, at least 1024 MB: the game's default is made for Macs.
- `Logs/log.txt` gets the time, shader time and memory of each loading step, the frame times with iOS's heat level, a line whenever the memory use
  changed by 128 MB, and the battery's charge and the heat level at the start, the end, every 5 minutes and when the heat changes.
- `phone-test.ps1` reads the battery's temperature over the cable once a minute: `summary.txt` has each step's first, highest and last one,
  `numbers.txt` all.
- The screen stays on while the game is in front.
- An error that ends the game is in `log.txt` as `the game failed`. A catch filter writes it (`Start/GameThread`), before the error releases anything on
  its way out: in the middle of a frame a Metal encoder is open, and Metal aborts the app when the frame's autorelease pool goes with it.
  **Observed** in four crash reports of PR #22's build (`MTLReportFailure` under `-[_MTLCommandEncoder dealloc]`), whose logs had no error.
- .NET on iOS has no `Process.TotalProcessorTime`, console input or process start: they throw `PlatformNotSupportedException` (**Verified** in 11.0.1's
  `Process.iOS.cs` and with the platform analyzer). `GameConsole.CloseLog` reads the console again, so the app takes its log off the console instead
  before the game opens `log.txt` anew (`Start/AppLog`): with both, two writers would write over each other (**Verified** on Linux). Don't set
  `MEITOU_LOG_TIMES` there.

### The long run

`phone-test.ps1 -Steps stress` plays by itself for an hour (`-StressMinutes`). It needs nothing in the app:

- The game's [control channel](agent-playtest.md#4-the-control-channel) listens on the phone's own 127.0.0.1 (`MEITOU_CONTROL_PORT`, set at the launch), and
  `pymobiledevice3 usbmux forward` carries the port over the cable.
- `MEITOU_DATA_DIR` points at `Documents/MeitouStress`, which each run makes anew: Potato and the first settings, and all of the run's saves. The player's
  settings and saves in `Documents/Meitou` are never opened, also when the run is cut off. The path comes from the phone (`apps query`), since it changes
  with an installation. A `launch-options.txt` with options could override it, so the step refuses to start then. The script ends the app afterwards, or says
  that the player has to, when the cable is out.
- A new Wanderer game is moved to Mongrel and gets four more characters, all with every stat at 100. The game's `state` lists a building while a character
  of the player is inside: they go back to the street then, once a minute at most, since a shop at night is trespassing. Their way is made of
  straight legs without a building's floor (`ground-at`, `path-check`), and they hold their ground instead of running after enemies.
- For a third of the time two bandits come every two minutes. Then the game's Squad size and Global population multipliers go to 3 and 4, for squads made from
  then on, and eight come. The squad is healed every minute, and dead members are replaced.
- The step fails when the app ends, when the game's clock stands still for three minutes or at the end, when the multipliers could not be set, or when the
  characters, most enemies or a fifth of the minutes are missing.
- `summary.txt` has the frames a second, longest frame, stops of over 0.5 s, memory and heat of every ten minutes, `stress-minutes.csv` the characters and
  the battery of every minute, `stress-notes.txt` what went wrong.
- The frame times are for coming down over the hour, not for comparing with the benchmark: the channel costs a little all the time, listing all characters
  once a minute costs a frame some, and the cable charges the phone, which may warm it. The run says nothing about touch.
- **Observed** in one run on an iPhone 18 Pro, iOS 27.3.1, commit 595b03246 (Meitou v0.52.0), Potato, on the cable: no crash; 59.2, 57.8, 50.0, 42.4, 40.4
  and 39.1 frames a second in the six parts of ten minutes; up to 5358 MB; battery 38.1 to 49.2 °C, heat Serious from minute 7. The large squads
  came from minute 20. In minutes 40 to 60 it drew 41 frames a second between fights and 37 during them (stretches of 600 frames without and with a
  `fight` line), with 33 to 49 bodies on the ground; in minutes 10 to 20, 58 and 55 with 8 to 13. Heat and what lies on the ground are not told apart.
  The only stops of over 0.5 s, 0.5 and 3.8 s, came with a phone call that was declined.

### The benchmark

The button first shows a hint, with what does not fit now (Low Power Mode, plugged in, warm), and the choice of Potato, Low or Medium. `Bench/BenchmarkScreen`
reads the heat level and the memory use once a second and shows the result when the game has ended.

- The numbers are the `flight` group of the game's `result.json`: the average and longest frame time without the 15 seconds in which the town settles.
  Meitou's launcher shows the same group. The app adds its own highest memory use, loading included, and the heat level at the start and at most.
- **The first run after some updates is slower:** the game keeps the walking maps of the town ([bench](bench.md)) and builds them anew when
  `NavMeshCache.BuilderVersion` rises. The town then settles for over 30 s instead of 15. **Observed** on an iPhone 18 Pro at Potato: 31 and 48 frames a
  second with maps to build, 56 and 59 without; the phone was also warmer in the first two. A settling of over 20 s (`FlightResult.TownWasReady`), Low
  Power Mode, leaving the app or a changed `launch-options.txt` make a result not comparable: the screen says why and has no Share button.
- The scene is always 1920x1080 without a frame limit ([bench](bench.md)); play draws at the player's Render resolution.
- The game neither reads nor writes the player's settings in a benchmark (`UserConfig.ForBenchmark`), so the preset is never kept, however the run ends.
- The phone test script starts the same run as the button: the same command line, no other memory settings (**Verified** by the check "Benchmark" and
  in the script), and `launch-options.txt` counts for both. Around it, the script does one run that does not count (`<step>-first`), then two of each
  preset. It fails those that can't be compared. It waits for a battery of at most 38 °C before each of the two, starts without the hint, and
  keeps the phone on the cable, over which it reads the status every 5 s and the battery's temperature once a minute. Charging warms the phone: the
  result says when it was plugged in.
- An app gets no temperature from iOS ([Apple](https://developer.apple.com/forums/thread/696700)), only four
  [levels](https://developer.apple.com/documentation/foundation/processinfo/thermalstate-swift.enum).
- **Share result** opens the form `.github/ISSUE_TEMPLATE/benchmark.yml` in the browser with the phone's model, the versions of iOS and the app, and the
  numbers (`Bench/BenchmarkReport`, `Start/IssueForm`). The app sends nothing itself.
- `Documents/Benchmark/phone.json` holds the run from its start. One without a result at the next start means that the app closed meanwhile: the start
  screen says so once, and that can be shared too. A run that the player left is forgotten instead, since they may have closed the app.

### Saves

- **Leaving the app saves the game** into the slot `autosave-left`, at most once a minute (`Start/LeaveSave`). The app asks as soon as something covers it,
  while the game still runs, and asks iOS for time until the save is written. `GamePlatform.AskForSave` carries the request; `GameSaves` takes it between
  two ticks. All games share the slot, so a new game's save takes the place of the one before.
  Nothing is saved under a loading screen or in the benchmark, and the desktop never asks.
- **Leaving the app also pauses the game** as the player's own pause does, so the player resumes it (`GamePlatform.PausesWhenLeft`, `MetalGameLoop`'s
  loss of the focus). Whatever takes the focus does it: the lock, the home screen, the app switcher, Control Center, a call. Not at the title, under a
  loading screen, in the benchmark or on another player's server. The log then has `paused: it lost the focus`: `phone-test.ps1` counts these lines, fails
  a step that they left paused, and lets the long run go on within about 10 seconds, whose paused frames are in its table too.
- **A save cut off while it was written:** `SaveWriter` moves the old save to `<name>.old` before the new one takes its name. When only the `.old` one is
  there, the app gives it its name back before the game starts (`Start/SaveFolders`). It deletes nothing.
- The game's `--continue` also takes a cut-off save's `_current<N>` or `.old` folder, so the app picks the save itself and uses `--load`.
- The app clears the settings' `continueSave` at each start, so the menu's Continue takes Meitou's newest save: iOS can move the app's folder with an
  update, and then a kept path is wrong.

### The memory limit

The game needs more memory than iOS gives an app by default, so the app asks for `com.apple.developer.kernel.increased-memory-limit`
(`MemoryRequest.entitlements`). The sideloading tools read such requests only from the code signature in the executable, so `MemoryRequest.targets` has
`codesign` write one without a certificate; the tool puts its own in its place. `check-ipa.sh` fails without the request, or with a certificate.

- **Verified** in the source of iloader 2.4.1 to 2.4.8 (its library `isideload`): up to 2.4.5 it turns the higher limit on for every app, from 2.4.6 on
  only for an app that asks. So does AltStore Classic 2.3 (`FetchProvisioningProfilesOperation`, AltSign's `ALTFeatureForEntitlement`).
- **Verified** on Linux with iloader's signing library, `apple-codesign-quick` 0.2.0, on a small arm64 iOS executable signed this way by `rcodesign`: it
  finds the request there and none in an unsigned one. That version and 0.1.0, of iloader 2.4.1 to 2.4.5, replace the signature.
- SideStore does not turn the limit on for a free Apple account (**Verified** in SideSign 752d1ef, `Feature.freeFeatures`).
- **Observed** on an iPhone 18 Pro, iOS 27.3.1: 8192 MB with the build of c9be08d87, 6144 MB with every build before it on the same iOS. That build is the
  first with the request above and with `LSSupportsGameMode` and a games `LSApplicationCategoryType` in `Info.plist`; which of them did it was not tested apart.
- **Observed** with 595b03246 on the same phone: while a phone call covered the app the limit was 6144 MB (5020.7 used, 1123.3 left) and iOS warned of low
  memory; afterwards it was 8192 MB again.
- **Verified** on the same phone with iloader 2.4.8 (the app of a3d5688d under an ID of its own, so that no earlier grant counts): 8192 MB, all 25 checks
  passed, no warning. The game was not played from that installation; every other result here comes from iloader 2.4.5 or older.
- `Logs/log.txt` has the limit in the line `phone     starting ...`. Under 5 GB the start screen warns the player (`Start/MemoryWarning`), but starts the
  game all the same.

### Runtime settings

`MeitouClient.runtimeconfig.json` is left out of the app, so its settings are **not applied on iOS**. `RuntimeMemory.props` sets the app's own:
`System.GC.ConserveMemory` 5 and `System.GC.Gen0MaxBudget` 16777216. The check "Memory settings" fails when the runtime did not take them.

- .NET for iOS has no server garbage collector (`clrdefinitions.cmake`), and it sizes the heap by the phone's memory, not by the app's limit.
- **Observed** on Linux, 11.0.1, workstation collector, 780 MB of live objects and 160 MB/s of new ones for 60 s: peak and longest pause.

| Settings | Peak | Pause |
| --- | --- | --- |
| None | 2.2 GB | 47 ms |
| The app's two | 1.4 GB | 35 ms |
| A hard limit of 2000 MB | 2.0 GB | 517 ms |

On the phone, PR #19's build, 6144 MB for the app, Potato, **Observed** in one run each; the two settings came from the environment:

| Step | Memory when shown | Highest logged | Managed heap at most |
| --- | --- | --- | --- |
| Test floor, without them | 1.6 GB | 1.7 GB | 0.6 GB |
| Main menu with its 3D scene, without them | 4.5 GB | 4.5 GB, then 3.8 GB | 2.3 GB |
| The same, with the two settings | 3.4 GB | 3.9 GB | 1.8 GB |
| New game in The Hub, with the two settings | 4.3 GB | 4.5 GB, then 4.2 GB | 2.4 GB |

PR #21's build, commit d8b2707a3, **Observed** in one run each: test floor 2.0 GB at most, main menu without the two settings 4.6 GB. The new game with them
had 4923 MB at most (managed heap 2603 MB, 1221 MB left, one iOS warning) and 4477 MB later (heap 1619 MB).

PR #22's build, commit 66b268425, with the early collections below, **Observed** in one run each:

| Step | Highest logged | Collections |
| --- | --- | --- |
| New game in The Hub, 12 minutes | 4783 MB, one iOS warning | 3 early ones |
| Play by hand, two places | 4812 MB, no iOS warning | 7 early ones |
| Meitou's benchmark at Shark, 109 s | 5047 MB, 15 iOS warnings | 6 early ones; 30 of all stop the game for more than 60 ms, and all together for 8.3 s |

The same build's benchmark with other settings from the environment, 90 s each in this order, **Observed** in one run each. Each run waited for a battery of
38 °C, but the first began at 31.5 °C. The longest pause includes the benchmark's settling; the frame rate is that of the flight after it.

| Conserve memory, new objects | Flight | Pauses in all, longest | Highest logged | Battery at the end |
| --- | --- | --- | --- | --- |
| 5, 16 MB (the app's) | 56 frames a second | 0.7 s, 54 ms | 4752 MB | 38.6 °C |
| 0, 16 MB | 54 | 1.6 s, 616 ms | 4776 MB | 41.7 °C |
| 5, 64 MB | 53 | 0.7 s, 117 ms | 4700 MB | 43.1 °C |
| 0, 64 MB | 49 | 1.3 s, 393 ms | 4842 MB | 43.4 °C |

None of the four had an iOS warning. The run of 109 s above, with the app's settings and the battery at 42.6 to 48.2 °C, had 48 frames a second in the flight,
and 22 full collections instead of 5.

- `Start/MemoryPressure` asks for a collection beside the running game when iOS gives less than 2048 MB more and the managed heap grew by 256 MB
  since its smallest size. The log's `collecting` lines have the memory and the total time that collections paused the game.
- **Observed** on Linux with the app's settings, 1300 MB of live objects, 40 MB/s that live for 3 s and 80 MB/s that die at once, 60 s, two runs each:
  heap 2.2 GB at most without the early collections and 1.9 GB with them, process 1.7 and 1.4 GB, the longest pause 7 ms in both.

The desktop's settings:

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
- **Frame rate:** the game's Frame limit, 60 at first and at most 120, is the rate `Display/ScreenLink` asks of the screen, and a frame starts at each
  of its ticks (`Display/FrameTicks`, `IMetalDisplay.LimitFrames`). An iPhone's ProMotion screen has 120, 80, 60, 48, 40, 30 and less; a limit between two
  takes the nearer, and one above 120 becomes 60. Above 60 needs `CADisableMinimumFrameDurationOnPhone` in `Info.plist`, and iOS shows fewer in Low
  Power Mode or on a hot phone
  ([Apple](https://developer.apple.com/documentation/quartzcore/optimizing-iphone-and-ipad-apps-to-support-promotion-displays)). `Start/FrameSettings`
  makes a saved limit outside 30 to 120 the default at each start: the game's own is 150.
- **Input:** a Bluetooth keyboard and [touch](#touch), which post to the same `PhoneInput`.
- **Sound:** an Apple audio queue, without OpenAL. The ring switch mutes it. The voice chat microphone is off: it uses OpenAL directly.
- **Files:** .NET's per-user data folder is the app's Documents, so settings and saves are in `Documents/Meitou`, seen in the Files app and backed up.
  Logs go to `Documents/Logs`, screenshots to `Documents/Screenshots`. `--cache-root` is to be `Library/Caches/Meitou`, which is not backed up.
  **Verified** in .NET 11.0.1's iOS library (`Environment.GetFolderPath`).
- **Game Mode:** `LSSupportsGameMode` in `Info.plist` makes the app eligible; iOS turns it on when the game starts, and decides itself
  ([Apple](https://developer.apple.com/documentation/bundleresources/information-property-list/lssupportsgamemode)). The player sees it
  and turns it off in Control Centre: the game's name with "Game Overlay" at the top, then Controls. Off stays off for that game
  ([Apple](https://support.apple.com/en-us/105118)). The older `GCSupportsGameMode` ends with iOS 18.6, so the app leaves it out.
  `LSApplicationCategoryType` names a game category, as [Apple's forum](https://developer.apple.com/forums/thread/782343) advises for Game Mode; its
  reference lists it for the Mac only.
- **Web pages:** the game's links and its Feedback button go through `GamePlatform.OpenPage`, since iOS starts no other program. Feedback opens this
  repository's bug form (`GamePlatform.FeedbackPage`, `Start/ProblemReport`) with the version, phone and iOS filled in by the ids of its fields in
  `.github/ISSUE_TEMPLATE/bug.yml`. GitHub shows the form of the default branch. The commit in the version is the merge commit in a pull request's build.
- SharpMetal marks its types as macOS only, so the files in `Display` that use it [silence CA1416](ios-silenced-warnings.md).
  Its calls go to the Objective-C runtime, as on a Mac.

### Touch

`src/Meitou.iOS/Touch` makes fingers the mouse and keys that the game knows. The gestures follow
[KenshiDroid](https://github.com/udarmolota/KenshiDroid) by udarmolota (GPL-3.0).

| Fingers | Game |
| --- | --- |
| Tap | Select button (left click) |
| Drag | Select button held |
| Long press, 0.35 s | Command button (right) held until the finger lifts, at least 0.3 s |
| Tap with Right click held | Command button, pressed and let go in one frame |
| Drag up or down in a menu | The wheel, one notch per 32 points; sideways, or with two fingers, it drags |
| Two-finger pinch | One notch of the wheel per 12% |
| Two-finger drag | Orbit's button held; magnified, it moves the picture instead |
| Stick | The four camera keys, in eight directions |
| Cursor pad, in the stick's place | Moves a drawn pointer by twice the finger's way; a tap clicks where it is |
| A key in the picture | Held until the finger lifts, while other fingers do the rest |

- **What the game needs** (**Verified** in its code, `KitInput`, `MetalGameLoop.OnMouseMove`, `ContextMenuWindow`): its interface looks at the pointer once a
  frame, so a drag presses where the finger came down and moves from the next frame on (`PhoneInput.NextFrame`). While the camera turns it puts the pointer
  back, so only the way counts (`MovePointer`). The order menu opens after 0.2 s, on a portrait 0.25 s, and a sooner release is the quick order:
  hence the 0.3 s, which `PhoneInput.Hold` times on the game's thread, with a frame drawn after it. Lists take the wheel's sign only: hence whole notches.
- `PlayerKeys` presses what `controls.cfg` and the saved settings bind to each action, and reads the settings again after each change.
- The game's [phone layout](meitou-ui.md#the-phone-layout) draws the keys of play in rails and tells the app where they are (`InterfaceNeeds.Keys`);
  `ScreenKeys` holds them. The app adds the stick, Stop, Cursor, Right click, Magnify, Keyboard and Hide between the rails, and takes them away where
  a panel or window opens; in build mode they move up, clear of its plates. In the original look, which has no such keys, two rows at the top have them; there Menu and Load are held for 0.5 s.
- The keyboard's return key is Enter and closes it.
- Magnify enlarges the picture twice on the screen; the game draws no more pixels.
- `TouchSettings` writes the Interface scale that makes a bar's unit 0.62 points (150% on an iPhone 18 Pro, 100% on an iPad), once:
  `meitou.user.json.touch` beside the settings marks it. After a reset of the settings, deleting the mark writes it again.
- **Sizes on the phone** (**Verified**, screenshots of an iPhone 18 Pro, 100%): a bar's unit is 0.41 points, the bars' text is 4 to 5 points and the main
  menu's rows are 13 points high.
- The app passes the screen's size as `--phone-screen`, which [sizes the menus](meitou-ui.md#on-a-phone). In a menu the touch controls are hidden, but for
  Magnify and Keyboard at the side. The keyboard opens when a finger taps into a text field, and the picture moves up as far as the field needs.
- The gestures, the stick, the keys and the settings need no UIKit, and the check "Touch" runs them.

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
as the desktop's. **Verified** on Linux with `run.sh compare`: the 191 whole shaders in static strings give the same SPIR-V and the same Metal
code, byte for byte, with the versions above. SPIRV-Cross of SDK 1.4.328.0, which also reports 0.67.0, changed 34 of 188 when it was tried.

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
- `Trimming/SilencedWarnings.xml` hides reviewed warnings. [Silenced warnings](ios-silenced-warnings.md) lists each one, why it is safe and when to look
  at it again, with every other warning silenced for the app.
- Reflection-based JSON is on (`JsonSerializerIsReflectionEnabledByDefault`): the saves use it. **Verified** in a trimmed Linux build: with it off,
  `ContainerSave` throws `InvalidOperationException` and the trimmer does not say so. The JSON check covers it.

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
| The world without pictures, 300 s | 1319 MB at most, 30 frames a second (its limit) |
| New game in The Hub, Potato | [memory](#runtime-settings); 16.7 ms a frame for 5 minutes |
| Main menu left open (the Ashlands Christmas scene) | 16.7 ms a frame at first, 59.4 ms after 9000 frames; memory stays; a restart is fast again |

The 10 refused shaders are not ones the game compiles. Their static strings are sources with more samplers than Metal's 16; the renderers port them to read
their textures through [the bindless table](metal-backend.md#the-bindless-table) first. **Verified** on Linux: the ported ones have no sampler outside the table.

**Verified** by hand and with `phone-test.ps1` on the same phone (PR #21, commit d8b2707a3): "Check all shaders" passed 191 and refused 0, all 16 checks pass,
no crash; [memory](#runtime-settings); the new game in The Hub draws a frame in 16.67 ms after loading.

**Verified** by hand and with `phone-test.ps1` on the same phone (PR #22, commit 66b268425): "Check all shaders" passed 191 and refused 0, all 22 checks pass,
no crash. Locking the phone, turning the camera with two fingers and placing a building work; [memory](#runtime-settings).

| What | Result |
| --- | --- |
| Main menu left open for 5 minutes | 16.67 to 17.06 ms a frame after the first 600 |
| New game paused for 5 minutes | 16.67 ms a frame after the first 600 |
| New game in The Hub for 12 minutes, Potato | 16.67 ms a frame; Kenshi's own autosave written |
| Leaving the app | saved in 0.24 and 0.35 s in play, and after 15.9 s when left while loading; Continue loads that save |
| Play by hand | the longest frame 0.36 s, just after loading |
| Meitou's benchmark at Shark, Potato | 41 to 56 frames a second on average in its four parts, battery 48.2 °C, heat Serious |
| Water, grass, and ten times the grass | drawn |

**Verified** by hand and with `phone-test.ps1` on the same phone (PR #26, commit 4e642df19, on Meitou v0.50.0): "Check all shaders" passed 191 and refused 0,
all 22 checks pass, no crash. Choosing and scrolling the starts under New game, saving under a new name and loading that save, which PR #22's build could
crash in, work in three fresh starts. The build window's storage line was not seen: it needs research.

| What | Result |
| --- | --- |
| New game in The Hub, and Continue, Potato | 16.68 ms a frame at the end; 4639 and 4255 MB at most |
| Leaving the app | saved in 0.27 and 0.45 s |
| Frame limit | all six rates can be chosen; 30 is even; 40 is kept over a restart; 120 stays smooth after the Home Screen |
| Frame limit at 120, Potato | 8.33 to 8.35 ms a frame for 30 seconds, heat Nominal; also smooth at 5x speed |
| Play at 5x speed on the way into Squin, heat Serious | 26.5 ms a frame, with stops of up to 1.3 s; none noticed at 2x in Squin |
| Meitou's benchmark at Shark, Potato, cool phone | 61.5 frames a second over the whole run, 58.9 in the flight; battery 30.7 to 38.8 °C; 4777 MB at most, no iOS warning |
| The same after five other steps, and with the town's walking maps still to build ([why it matters](#the-benchmark)) | 39.5 frames a second over the whole run, 31.4 in the flight; battery 38.0 to 44.2 °C; 5038 MB at most, 13 iOS warnings |

**Verified** by hand on the same phone (PR #32, commit a3d5688d, on Meitou v0.52.0): the start screen is dark with the planets in light and dark mode, without
a flash or a beep, and its buttons work with the phone held either way round. Leaving the app, locking the phone and Control Center pause a game, which goes on
at its speed from before; a game that was paused stays paused. The touch buttons work, every window's X can be tapped, and the side bars fold and stay folded.
Loading a save, saving under a new name and loading that work. The settings are right, Feedback opens the filled-in form, Host only says that the
server could not be started, and the message after the game ends is readable. `phone-test.ps1` and the
benchmark were not run on this build.
