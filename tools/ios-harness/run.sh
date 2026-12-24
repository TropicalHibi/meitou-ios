#!/usr/bin/env bash
# compile: compiles the iOS app's code. checks [true|false]: publishes the checks trimmed, with JSON reflection on (default) or off, and runs them.
# warnings: lists every trimming warning, the silenced ones too. Run setup.sh first.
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

case "${1:-}" in
  compile)
    dotnet build "$here/compile/Compile.csproj" "-p:IosReference=$tools/ios-ref/Microsoft.iOS.dll"
    ;;
  checks)
    publish "-p:HarnessJson=${2:-true}"
    mkdir -p "$here/checks/bin/log"
    status=0
    "$here/checks/bin/app/Harness" "$tools" "$here/checks/bin/log" || status=$?
    cat "$here/checks/bin/log/meitou-ios.log"
    exit "$status"
    ;;
  warnings)
    publish -p:HarnessSilenced=false -p:TreatWarningsAsErrors=false >"$here/checks/publish.log" 2>&1 || { cat "$here/checks/publish.log"; exit 1; }
    grep -E "warning IL|IL[0-9]{4}" "$here/checks/publish.log" | sed "s#$(cd "$here/../.." && pwd)/##g" | sort -u || true
    rm "$here/checks/publish.log"
    ;;
  *)
    echo "Usage: run.sh compile | checks [true|false] | warnings" >&2
    exit 2
    ;;
esac
