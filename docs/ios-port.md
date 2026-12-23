# iOS

`src/Meitou.iOS` is an iPhone app (`net11.0-ios`, arm64, iOS 27.0 or later, landscape) on .NET's own UIKit and Metal bindings. It clears the
screen to a pulsing blue and does not use the engine yet. Without Metal the screen stays red and the reason is in the system log.

- It is not in `MeitouClient.slnx`, so desktop builds do not need the iOS workload.
- `.github/workflows/ios.yml` builds the unsigned `.ipa` (artifact `meitou-ios-unsigned`) for pushes to `ios-port` and pull requests into it.
  A sideloading tool signs it. No certificate or profile belongs in the repo or in the workflow.
- The workload set decides the Xcode: 11.0.101.1 (iOS SDK 27.2.11078) takes Xcode 27.2 only. Change `TargetFramework`, the workload set and the
  Xcode path together.
- On a Mac: `dotnet workload install ios --version 11.0.101.1`, then `dotnet publish src/Meitou.iOS -c Release`.
