#!/usr/bin/env bash
# compile: compiles the iOS app's code. checks [true|false]: publishes the checks trimmed, with JSON reflection on (default) or off, and runs them.
# shaders: runs the app's "Check all shaders" in the same trimmed program, without Metal's compiler, which Linux does not have.
# warnings: lists every trimming warning, the silenced ones too. unused: lists the entries of SilencedWarnings.xml that hide nothing.
# silenced: compares docs/ios-silenced-warnings.md with every warning that the repo silences.
# files: places the game's files as the iOS SDK does, and fails on each one that it would leave out of the app.
# compare <font file>...: compiles the game's shaders and draws the fonts with the app's native libraries and with the desktop's; both have to give the same.
# Run setup.sh first.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
tools="${MEITOU_IOS_TOOLS:-$HOME/.cache/meitou-ios}"
export DOTNET_ROOT="$tools/dotnet" PATH="$tools/dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
# With the Metal backend, as on a Mac.
export MeitouMetal=true

# A property change alone does not make the build trim again.
publish() {
  rm -rf "$here/checks/bin" "$here/checks/obj"
  dotnet publish "$here/checks/Harness.csproj" -c Release -o "$here/checks/bin/app" \
    "-p:IosTrimAttributes=$tools/ios-ref/TrimAttributes.LinkDescription.xml" "$@"
}

# Runs the published checks with the given arguments, and prints their log.
run_program() {
  local status=0
  mkdir -p "$here/checks/bin/log"
  "$here/checks/bin/app/Meitou.iOS" "$tools" "$here/checks/bin/log" "$@" || status=$?
  cat "$here/checks/bin/log/meitou-ios.log"
  exit "$status"
}

# Publishes without failing on warnings, and prints the lines of its log that match the pattern.
listed() {
  local pattern="$1" log="$here/checks/publish.log"
  shift
  publish -p:TreatWarningsAsErrors=false "$@" >"$log" 2>&1 || { cat "$log" >&2; exit 1; }
  grep -E "$pattern" "$log" | sed "s#$(cd "$here/../.." && pwd)/##g" | sort -u || true
  rm "$log"
}

compare() {
  local out="$here/compare/bin/output" program="$here/compare/bin/Release/net11.0/Meitou.iOS.dll"
  if [ "$#" -eq 0 ]; then echo "Give at least one font file." >&2; exit 2; fi

  rm -rf "$here/compare/bin" "$here/compare/obj"
  dotnet build "$here/compare/Compare.csproj" -c Release
  dotnet "$program" "$here/compare/bin/desktop" "$out/desktop" "$@"
  dotnet "$program" "$tools" "$out/app" "$@"
  diff -rq "$out/desktop" "$out/app"
  echo "The app's libraries give the same as the desktop's."
}

case "${1:-}" in
  compile)
    dotnet build "$here/compile/Compile.csproj" "-p:IosReference=$tools/ios-ref/Microsoft.iOS.dll"
    ;;
  checks)
    publish "-p:HarnessJson=${2:-true}"
    run_program
    ;;
  shaders)
    publish
    run_program shaders
    ;;
  warnings)
    listed "IL[0-9]{4}" -p:HarnessSilenced=false
    ;;
  unused)
    unused="$(listed "SilencedWarnings\.xml.*IL2121" -p:HarnessUnused=true)"
    echo "${unused:-Every entry of SilencedWarnings.xml is needed.}"
    ;;
  silenced)
    python3 "$here/silenced.py"
    ;;
  files)
    dotnet msbuild "$here/checks/Harness.csproj" -restore -p:Configuration=Release "-p:IosTasks=$tools/ios-sdk-tasks" -t:CheckAppFiles -warnaserror
    ;;
  compare)
    shift
    compare "$@"
    ;;
  *)
    echo "Usage: run.sh compile | checks [true|false] | shaders | warnings | unused | silenced | files | compare <font file>..." >&2
    exit 2
    ;;
esac
