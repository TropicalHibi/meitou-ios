# Goes through the iPhone app's steps from a Windows PC and collects what a phone test needs: a screenshot of each step, Meitou's own logs, its memory
# numbers and its crash reports. It taps nothing: it starts the app with "--start <step>" and waits for the app's Logs/test-status.txt
# (docs/ios-port.md "Starting the game"). It changes nothing on the phone, except that Apple's developer image gets mounted until the next restart.
#   powershell -ExecutionPolicy Bypass -File tools/scripts/phone-test.ps1 [-Steps picture,menu] [-Output <folder>]
# Needs uv (winget install --id=astral-sh.uv -e), the iPhone connected and unlocked, Developer Mode on, and the Kenshi files on the phone.
# Only Meitou's files are read. Your team's ID and the phone's identifiers are taken out of the texts. The results belong outside the repo.
# Look at the pictures before you share them: when Meitou ended or closed by itself, they show whatever was on the phone's screen, such as notifications.
# If Meitou closes by itself, a step waits its full time: -TimeoutMinutes sets it (15).
# (Runs on PowerShell 7 and Windows PowerShell 5.1.)
param(
    [string[]] $Steps = @("shaders", "picture", "floor", "menu"),
    [string] $Output = (Join-Path ([Environment]::GetFolderPath("MyDocuments")) "MeitouPhoneTest"),
    [int] $TimeoutMinutes = 15
)
# Not "Stop": Windows PowerShell would take the tool's progress lines for errors. Exit codes are checked instead.
$ErrorActionPreference = "Continue"

# One fixed version, so that a new release cannot change what this does.
$tool = "pymobiledevice3@11.84.0"
$appId = "com.tropicalhibi.meitou"

# -File hands "picture,menu" over as one word.
$Steps = @($Steps | ForEach-Object { $_ -split "," } | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ })
$known = @("shaders", "picture", "floor", "menu", "newgame", "continue", "benchmark")
$unknown = @($Steps | Where-Object { $_ -notin $known })
if ($unknown.Count -gt 0) { Write-Host "Unknown step: $($unknown -join ', '). There are $($known -join ', ')."; exit 2 }
if (-not (Get-Command uvx -ErrorAction SilentlyContinue)) { Write-Host "uv is missing: winget install --id=astral-sh.uv -e, then a new window."; exit 2 }

$folder = Join-Path $Output (Get-Date -Format "yyyy-MM-dd_HH-mm-ss")
$scratch = Join-Path ([IO.Path]::GetTempPath()) ("meitou-phone-test-" + [Guid]::NewGuid().ToString("N"))

# Runs the tool; its output as lines. $LASTEXITCODE tells whether it worked.
function Invoke-Phone([string[]] $Arguments) {
    & uvx --managed-python $tool @Arguments 2>&1 | ForEach-Object { "$_" }
}

# Stops with the tool's own words when a needed step failed.
function Assert-Phone([string] $What, [object[]] $Lines) {
    if ($LASTEXITCODE -eq 0) { return }
    Write-Host "$What failed:"
    $Lines | Select-Object -Last 15 | ForEach-Object { Write-Host "  $_" }
    exit 1
}

# The app's name on this phone, to which the sideloading tool adds a team's ID. The list of other apps is not kept.
function Find-App {
    $list = Invoke-Phone @("apps", "list", "--type", "User")
    Assert-Phone "Reading the list of apps" @("Is the iPhone connected and unlocked, and is this PC trusted?")
    $found = $list | Select-String ([Regex]::Escape($appId) + "[\w.]*") | Select-Object -First 1
    if ($null -eq $found) { Write-Host "Meitou is not on this phone: install it first."; exit 1 }
    $found.Matches[0].Value
}

# A text without the team's ID and the identifiers that crash reports carry.
function Hide-Identifiers([string] $Text) {
    if ($app.Length -gt $appId.Length + 1) { $Text = $Text.Replace($app.Substring($appId.Length + 1), "TEAM") }
    $keys = "crashReporterKey|deviceIdentifierForVendor|sleepWakeUUID|bootSessionUUID|codeSigningTeamID|incident_id|incident"
    $Text = $Text -replace "(?i)(`"(?:$keys)`"\s*:\s*`")[^`"]*", '$1hidden'
    $Text -replace "[0-9A-Fa-f]{8}(-[0-9A-Fa-f]{4}){3}-[0-9A-Fa-f]{12}", "hidden"
}

# Fetches one file of the app's Documents folder into the results; false when it is not there.
function Copy-FromPhone([string] $Remote, [string] $Name) {
    $file = Join-Path $scratch $Name
    if (Test-Path $file) { Remove-Item $file }
    Invoke-Phone @("apps", "pull", "--documents", $app, "/Documents/$Remote", $file) | Out-Null
    if (-not (Test-Path $file)) { return $false }

    $text = Hide-Identifiers ([IO.File]::ReadAllText($file))
    [IO.File]::WriteAllText((Join-Path $folder $Name), $text)
    $true
}

# Waits until the app says that the step is done or has ended; what it said, or "timeout".
function Wait-Step([string] $Step) {
    $name = "status.txt"
    $limit = (Get-Date).AddMinutes($TimeoutMinutes)
    while ((Get-Date) -lt $limit) {
        # The app replaces the line of the launch before right at its start.
        Start-Sleep -Seconds 5
        if (-not (Copy-FromPhone "Logs/test-status.txt" $name)) { continue }

        $status = [IO.File]::ReadAllText((Join-Path $folder $name)).Trim()
        Remove-Item (Join-Path $folder $name)
        if ($status -match "^${Step}: (done|ended)$") { return $Matches[1] }
    }
    "timeout"
}

# Starts the app with one step, waits for it, and takes its picture and log.
function Test-Step([string] $Step) {
    Write-Host "$Step ..."
    # The tool ends a running copy of the app first.
    $lines = Invoke-Phone @("developer", "dvt", "launch", "$app --start $Step")
    Assert-Phone "Starting Meitou" $lines

    $result = Wait-Step $Step
    Invoke-Phone @("developer", "dvt", "screenshot", (Join-Path $folder "$Step.png")) | Out-Null
    Copy-FromPhone "Logs/log.txt" "$Step-log.txt" | Out-Null
    if ($Step -eq "benchmark") {
        foreach ($name in "summary.md", "result.json", "frames.csv") { Copy-FromPhone "Benchmark/$name" "benchmark-$name" | Out-Null }
    }
    if ($Step -eq "shaders") { Copy-FromPhone "shaders.log" "shaders.log" | Out-Null }

    $picture = if (Test-Path (Join-Path $folder "$Step.png")) { "screenshot taken" } else { "no screenshot" }
    "${Step}: $result, $picture"
}

# Meitou's crash reports only. Apple's memory reports (JetsamEvent) name other apps, so they stay on the phone.
function Copy-CrashReports {
    $raw = Join-Path $scratch "crashes"
    New-Item -ItemType Directory -Force $raw | Out-Null
    Invoke-Phone @("crash", "pull", $raw, "--match", "^Meitou") | Out-Null
    $reports = @(Get-ChildItem $raw -Recurse -File)
    foreach ($report in $reports) {
        [IO.File]::WriteAllText((Join-Path $folder $report.Name), (Hide-Identifiers ([IO.File]::ReadAllText($report.FullName))))
    }
    "crash reports of Meitou on the phone, older ones too: $($reports.Count)"
}

# The lines with memory numbers of every step, in one file.
function Export-Memory {
    $lines = foreach ($step in $Steps) {
        $log = Join-Path $folder "$step-log.txt"
        if (-not (Test-Path $log)) { continue }

        # The log keeps earlier launches: from the start of this step on.
        $all = @(Get-Content $log)
        $starts = @($all | Select-String "phone     starting $step")
        $first = if ($starts.Count -gt 0) { $starts[-1].LineNumber - 1 } else { 0 }
        "== $step"
        $all | Select-Object -Skip $first | Where-Object { $_ -match "^phone .*(memory|battery)" }
    }
    $lines | Set-Content (Join-Path $folder "memory.txt")
}

New-Item -ItemType Directory -Force $folder, $scratch | Out-Null
try {
    $app = Find-App

    $mode = Invoke-Phone @("mounter", "query-developer-mode-status")
    if (($mode -join " ") -notmatch "true") {
        Write-Host "Turn on Developer Mode on the iPhone first: Settings > Privacy & Security > Developer Mode."
        exit 1
    }
    $mount = Invoke-Phone @("mounter", "auto-mount")
    Assert-Phone "Mounting Apple's developer image" $mount

    $summary = @(foreach ($step in $Steps) { Test-Step $step })
    foreach ($log in "meitou-ios.log", "kenshi-files.log") { Copy-FromPhone $log $log | Out-Null }
    $summary += Copy-CrashReports
    Export-Memory

    $summary | Set-Content (Join-Path $folder "summary.txt")
    $summary | ForEach-Object { Write-Host $_ }
    Write-Host "Everything is in $folder. Look at the pictures before you share them."
}
finally {
    Remove-Item -Recurse -Force $scratch
}
