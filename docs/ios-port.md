# iOS

`src/Meitou.iOS` is an iPhone app (`net11.0-ios`, arm64, iOS 27.0 or later, landscape) on .NET's own UIKit and Metal bindings. At launch it checks
that Core, Data and Simulation work, without game files (`Checks/EngineChecks.cs`). Nothing of the game itself runs yet.

- The screen pulses blue while the checks run, then stays green (all passed) or red (one failed). Orange: no Metal, whatever the checks found.
- The log is `meitou-ios.log` in the Files app, On My iPhone > Meitou; the launch before is in `meitou-ios-previous.log`. Each line is on disk before
  the next step, so after a crash the last `START` line names the check that was running.
- It is not in `MeitouClient.slnx`, so desktop builds do not need the iOS workload.
- `.github/workflows/ios.yml` builds the unsigned `.ipa` (artifact `meitou-ios-unsigned`) for pushes to `ios-port` and pull requests into it.
  A sideloading tool signs it, `Frameworks/libzstd.framework` included. No certificate or profile belongs in the repo or in the workflow.
- The workload set decides the Xcode: 11.0.101.1 (iOS SDK 27.2.11078) takes Xcode 27.2 only. Change `TargetFramework`, the workload set and the
  Xcode path together.
- On a Mac: `dotnet workload install ios --version 11.0.101.1`, `tools/scripts/build-zstd-ios.sh`, then
  `dotnet publish src/Meitou.iOS -c Release`.

## Zstandard

ZstdNet 1.6.0 has no library for iOS. `tools/scripts/build-zstd-ios.sh` builds one from the official 1.6.0 source, whose SHA-256 it checks, and
`ZstdLibrary` points ZstdNet at it. **Verified**: the Linux library in the ZstdNet 1.6.0 package reports 1.6.0 (`ZSTD_versionString`).

## Trimming

The .NET libraries are trimmed, Meitou's and the packages' assemblies are not (`TrimMode=partial`), and every trimming warning fails the build.

- `Trimming/KeptTypes.xml` keeps the .NET types whose members the replication codecs look up by name.
- `Trimming/SilencedWarnings.xml` hides reviewed warnings, one code in one class per entry, with the reason. An entry also hides **new** warnings of
  that code in that class: review the whole list after every upstream sync.
- Reflection-based JSON is on (`JsonSerializerIsReflectionEnabledByDefault`): the saves use it. **Verified** in a trimmed Linux build: with it off,
  `ContainerSave` throws `InvalidOperationException` and the trimmer does not say so. The JSON check covers it.

## Confirmed on the phone

**Verified** by hand on an iPhone 18 Pro, with the app that only cleared the screen (PR #5): landscape in both directions, full screen, pulsing blue,
back from the Home Screen, lock and unlock.
