# Goes through the iPhone app's steps from a Windows PC and collects what a phone test needs: a screenshot of each step, Meitou's own logs, its memory
# numbers and its crash reports. It taps nothing: it starts the app with "--start <step>" and waits for the app's Logs/test-status.txt
# (docs/ios-port.md "Starting the game"). The phone keeps two changes: Apple's developer image stays mounted until the next restart, and Meitou has a save
# or a benchmark's results when a step makes them.
# Steps of its own, beside the app's: "leave" opens the phone's Settings over the game that the step before started, which has to save then, so that
# "newgame,leave,continue" plays, saves and loads. It writes over the save that Meitou made when a game was left before (the slot autosave-left): save
# such a game under a name first. "trymenu", "tryworld" and "trygame" are for a build without the app's own memory settings and New game
# button: they give .NET the settings at the launch, and the game its options through launch-options.txt, which gets its old text back.
# "trynoparticles" is "trymenu" without particles, and "tryashlands" is the Christmas menu's view of the Ashlands without its people and interface: the
# frame times of the three tell what slows a menu that stays open.
# "menuopen" leaves the main menu open for -PlayMinutes, and "paused" does so with a new playthrough that pauses itself: the summary's frame times must
# stay the same.
# "benchloose", "benchnew" and "benchboth" are the benchmark with other settings of .NET's memory cleanup, which replace the app's for that launch:
# without packing the heap, with 64 instead of 16 MB of new objects between two cleanups, and both. Each benchmark waits until the battery is cool.
# "benchlow" and "benchmedium" are the benchmark on the presets Low and Medium, "benchmark" is always Potato. Low and Medium need more memory: when iOS
# closes the app, the summary says so with the highest memory use, and the next step follows. Put these last.
# "benchmark", "benchlow" and "benchmedium" are the runs of the app's own Benchmark button, but the phone is on the cable, which warms it.
# "defaults" opens the main menu as a first install would, with settings of its own that it throws away, and checks that Restore defaults brings the same
# settings back. Your settings and saves are not touched.
# "water" and "grass" take a picture of the swamp round Shark and of Okran's Pride, without people or interface, with any build that has the main menu.
# "waterturned" is the swamp from another side, and "thickgrass" has ten times the grass of the lowest preset (from the shared build of Issues 11 and 14 on).
#   powershell -ExecutionPolicy Bypass -File tools/scripts/phone-test.ps1 [-Steps picture,menu] [-Output <folder>]
# Needs uv (winget install --id=astral-sh.uv -e), the iPhone connected and unlocked, Developer Mode on, and the Kenshi files on the phone.
# The battery's temperature is read over the cable once a minute.
# Only Meitou's files are read. Your team's ID and the phone's identifiers are taken out of the texts. The results belong outside the repo.
# Look at the pictures before you share them: when Meitou ended or closed by itself, they show whatever was on the phone's screen, such as notifications.
# If Meitou closes by itself, a step waits its full time: -TimeoutMinutes sets it (15).
# (Runs on PowerShell 7 and Windows PowerShell 5.1.)
param(
    [string[]] $Steps = @("shaders", "picture", "floor", "menu"),
    [string] $Output = (Join-Path ([Environment]::GetFolderPath("MyDocuments")) "MeitouPhoneTest"),
    [int] $TimeoutMinutes = 15,
    # How long the real game, or a menu that is left open, goes on after its picture came.
    [int] $PlayMinutes = 5
)
# Not "Stop": Windows PowerShell would take the tool's progress lines for errors. Exit codes are checked instead.
$ErrorActionPreference = "Continue"

# One fixed version, so that a new release cannot change what this does.
$tool = "pymobiledevice3@11.84.0"
$appId = "com.tropicalhibi.meitou"

# -File hands "picture,menu" over as one word.
$Steps = @($Steps | ForEach-Object { $_ -split "," } | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ })
$known = @("shaders", "picture", "floor", "menu", "newgame", "leave", "continue", "benchmark", "trymenu", "trynoparticles", "tryashlands", "tryworld",
    "trygame", "menuopen", "paused", "water", "waterturned", "grass", "thickgrass", "benchloose", "benchnew", "benchboth", "benchlow",
    "benchmedium", "defaults")
$unknown = @($Steps | Where-Object { $_ -notin $known })
if ($unknown.Count -gt 0) { Write-Host "Unknown step: $($unknown -join ', '). There are $($known -join ', ')."; exit 2 }
if (-not (Get-Command uvx -ErrorAction SilentlyContinue)) { Write-Host "uv is missing: winget install --id=astral-sh.uv -e, then a new window."; exit 2 }

# RuntimeMemory.props of the app, as .NET reads them from the environment (both in hexadecimal).
$memorySettings = @("--env", "DOTNET_GCConserveMemory=5", "--env", "DOTNET_GCGen0MaxBudget=0x1000000")
# The settings of the benchmarks that compare them.
$cleanups = @{
    benchloose = @("--env", "DOTNET_GCConserveMemory=0")
    benchnew = @("--env", "DOTNET_GCGen0MaxBudget=0x4000000")
    benchboth = @("--env", "DOTNET_GCConserveMemory=0", "--env", "DOTNET_GCGen0MaxBudget=0x4000000")
}
# The presets of the benchmarks that are not on Potato.
$presets = @{ benchlow = "low"; benchmedium = "medium" }
# The battery's temperature a benchmark starts at, in degrees Celsius, and the minutes to wait for it at most.
$coolDegrees = 38
$coolMinutes = 20
# The view of the Christmas menu (TitleSpots, "Ashlands").
$ashlands = "01008BD247000082448062DC479A9999BF713D0A3E00E01245"
# The view of the grass in Okran's Pride.
$grass = "--no-population --at -48153,-25640 --distance 300 --pitch 20 --time 12"
# Seconds between two looks at the phone.
$pause = 5
$folder = Join-Path $Output (Get-Date -Format "yyyy-MM-dd_HH-mm-ss")
# The app's note on the benchmark before the running step.
$runBefore = ""
# The battery's temperatures: the step, the time and degrees Celsius of each reading.
$temperatures = [Collections.Generic.List[object]]::new()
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

# The number of the app's process, 0 when it does not run; nothing when the phone does not say.
function Get-AppProcess {
    $answer = @(Invoke-Phone @("developer", "dvt", "process-id-for-bundle-id", $app)) | Where-Object { $_ -match "^\s*\d+\s*$" } | Select-Object -Last 1
    if ($LASTEXITCODE -eq 0 -and $null -ne $answer) { [int] $answer }
}

# Whether the app still runs; true when the phone does not say.
function Test-Running {
    $process = Get-AppProcess
    $null -eq $process -or $process -ne 0
}

# Ends the app, as the next launch would, without a save. A failure leaves it running until then.
function Stop-App {
    $process = Get-AppProcess
    if ($process) { Invoke-Phone @("developer", "dvt", "kill", "$process") | Out-Null }
}

# The app's status line, without its line end; empty when there is none.
function Get-Status {
    if (-not (Copy-FromPhone "Logs/test-status.txt" "status.txt")) { return "" }

    $file = Join-Path $folder "status.txt"
    [IO.File]::ReadAllText($file).Trim()
    Remove-Item $file
}

# Notes the battery's temperature for a step, at most once a minute unless "$Now". Nothing else that the phone tells about the battery is kept.
function Add-Temperature([string] $Step, [switch] $Now) {
    $last = if ($temperatures.Count -gt 0) { $temperatures[-1].At } else { [DateTime]::MinValue }
    if (-not $Now -and ((Get-Date) - $last).TotalSeconds -lt 60) { return }

    # iOS gives hundredths of a degree.
    $answer = (Invoke-Phone @("diagnostics", "battery", "single")) -join "`n"
    if ($answer -notmatch '"Temperature":\s*(\d+)') { return }
    $temperatures.Add([PSCustomObject]@{ Step = $Step; At = Get-Date; Degrees = [int] $Matches[1] / 100 })
}

# The temperatures of a step, one per line for the numbers.
function Get-TemperatureLines([string] $Step) {
    $temperatures | Where-Object { $_.Step -eq $Step } | ForEach-Object {
        "battery temperature {0:HH:mm:ss} {1} C" -f $_.At, $_.Degrees.ToString("0.0", [Globalization.CultureInfo]::InvariantCulture)
    }
}

# How warm the battery got in a step, for the summary.
function Get-TemperatureText([string] $Step) {
    $degrees = @($temperatures | Where-Object { $_.Step -eq $Step } | ForEach-Object { $_.Degrees })
    if ($degrees.Count -eq 0) { return "battery temperature unknown" }

    $most = ($degrees | Measure-Object -Maximum).Maximum
    $texts = @($degrees[0], $most, $degrees[-1]) | ForEach-Object { $_.ToString("0.0", [Globalization.CultureInfo]::InvariantCulture) }
    "battery $($texts[0]) C at the start, $($texts[1]) C at most, $($texts[2]) C at the end"
}

# Waits until the app says that the step is done or has ended; what it said, "closed" when the app is gone without a word, or "timeout".
function Wait-Step([string] $Step, [string] $Name) {
    $limit = (Get-Date).AddMinutes($TimeoutMinutes)
    while ((Get-Date) -lt $limit) {
        # The app replaces the line of the launch before right at its start.
        Start-Sleep -Seconds $pause
        Add-Temperature $Name
        if ((Get-Status) -match "^${Step}: (done|ended)$") { return $Matches[1] }
        if (-not (Test-Running)) { return "closed" }
    }
    "timeout"
}

# Waits until the battery has cooled down, for benchmarks that can be compared; not when the phone does not tell its temperature. Ends the app first: the
# game of the step before would keep the phone warm.
function Wait-Cool([string] $Name) {
    Stop-App
    Write-Host "$Name waits until the battery is at $coolDegrees C, $coolMinutes minutes at most ..."
    $limit = (Get-Date).AddMinutes($coolMinutes)
    while ((Get-Date) -lt $limit) {
        $known = $temperatures.Count
        Add-Temperature "cooling before $Name" -Now
        if ($temperatures.Count -eq $known -or $temperatures[-1].Degrees -le $coolDegrees) { return }
        Start-Sleep -Seconds (6 * $pause)
    }
}

# Lets the game go on for a while, for its memory, heat and frame times; "done", or how it stopped before that.
function Wait-Play([string] $Step, [string] $Name) {
    $limit = (Get-Date).AddMinutes($PlayMinutes)
    while ((Get-Date) -lt $limit) {
        Start-Sleep -Seconds $pause
        Add-Temperature $Name
        if ((Get-Status) -match "^${Step}: ended$") { return "ended" }
        if (-not (Test-Running)) { return "closed" }
    }
    "done"
}

# Takes the picture and the logs of a step that ended with "$Result".
function Save-Results([string] $Name, [string] $Result = "") {
    Invoke-Phone @("developer", "dvt", "screenshot", (Join-Path $folder "$Name.png")) | Out-Null
    Copy-FromPhone "Logs/log.txt" "$Name-log.txt" | Out-Null
    if ($Name -eq "shaders") { Copy-FromPhone "shaders.log" "shaders.log" | Out-Null }
    if ($Name -like "bench*") {
        Copy-FromPhone "Benchmark/phone.json" "$Name-phone.json" | Out-Null
        # Without an end, the game's own files are still those of the benchmark before.
        if ($Result -ne "ended") { return }
        foreach ($file in "summary.md", "result.json", "frames.csv") { Copy-FromPhone "Benchmark/$file" "$Name-$file" | Out-Null }
    }
}

# A line of the summary: whether the step went as it should, and how it ended.
function Format-Result([string] $Name, [bool] $Good, [string] $Text) {
    $picture = if (Test-Path (Join-Path $folder "$Name.png")) { "screenshot taken" } else { "no screenshot" }
    "$(if ($Good) { "OK  " } else { "FAIL" }) ${Name}: $Text, $picture, $(Get-TemperatureText $Name)"
}

# Starts the app with one of its steps and waits for it; the real game then goes on for a while. "$Name" is the step's name in the results, "$Proof" a text
# that the log must have.
function Test-Step([string] $Step, [string] $Name = $Step, [string] $Expected = "done", [string] $Proof = "") {
    Write-Host "$Name ..."
    Add-Temperature $Name -Now
    # The tool ends a running copy of the app first.
    $preset = if ($presets.ContainsKey($Name)) { " --preset $($presets[$Name])" } else { "" }
    $launch = @("developer", "dvt", "launch", "$app --start $Step$preset")
    if ($cleanups.ContainsKey($Name)) { $launch += $cleanups[$Name] }
    elseif ($Name -ne $Step -and -not $preset -and $Name -notin "menuopen", "paused") { $launch += $memorySettings }
    if ($Name -like "bench*") { $script:runBefore = Get-BenchmarkRun $Name }
    $lines = Invoke-Phone $launch
    Assert-Phone "Starting Meitou" $lines

    $result = Wait-Step $Step $Name
    if ($result -eq "done" -and $Name -in "newgame", "continue", "trymenu", "trynoparticles", "tryashlands", "trygame", "menuopen", "paused") {
        $result = Wait-Play $Step $Name
    }
    # The plants near the camera come a little after the first picture.
    if ($result -eq "done" -and $Name -in "water", "waterturned", "grass", "thickgrass") { Start-Sleep -Seconds (3 * $pause) }
    Add-Temperature $Name -Now
    Save-Results $Name $result

    $good = $result -eq $Expected
    if ($good -and $Expected -eq "ended") { $good = Test-LastRun $Name $Step "the game ended with code 0" }
    $doubt = ""
    if ($Proof -and -not (Test-LastRun $Name $Step $Proof)) { $good, $doubt = $false, ", but the log lacks '$Proof'" }
    Format-Result $Name $good "$result$doubt$(Get-FrameText $Name $Step)$(Get-BenchmarkText $Name)"
}

# The app's note on its last benchmark as text, from the phone; empty without one.
function Get-BenchmarkRun([string] $Name) {
    # A step can run twice in one go: its first note must not count for the second.
    $file = Join-Path $folder "$Name-phone.json"
    if (Test-Path $file) { Remove-Item $file }
    if (-not (Copy-FromPhone "Benchmark/phone.json" "$Name-phone.json")) { return "" }

    [IO.File]::ReadAllText($file)
    Remove-Item $file
}

# What the app noted of a benchmark, for the summary; empty for other steps, and for builds that note nothing.
function Get-BenchmarkText([string] $Name) {
    $file = Join-Path $folder "$Name-phone.json"
    if (-not (Test-Path $file)) { return "" }

    # The app writes a new note at the start of a run. The same one as before the step is an earlier run's.
    $text = [IO.File]::ReadAllText($file)
    if ($text -eq $runBefore) { return ", but the app noted nothing of this run" }
    $run = $text | ConvertFrom-Json

    $culture = [Globalization.CultureInfo]::InvariantCulture
    $memory = "$($run.preset), memory $(($run.memory / 1GB).ToString("0.0", $culture)) GB at most, heat $($run.heat) at most"
    if ($run.pluggedIn) { $memory += ", on the cable" }
    if ($run.changed) { $memory += ", CHANGED by launch-options.txt" }
    if ($null -eq $run.result) { return ", until then $memory" }
    ", $($run.result.fps.ToString("0.0", $culture)) frames a second, longest stop $(($run.result.longestMilliseconds / 1000).ToString("0.00", $culture)) s, $memory"
}

# The first and the last frame time in the log of a step, for the summary; empty with fewer than two.
function Get-FrameText([string] $Name, [string] $Step) {
    $times = @(Get-LastRun $Name $Step | Select-String "^phone .*frames: ([\d.]+) ms each" | ForEach-Object { $_.Matches[0].Groups[1].Value })
    if ($times.Count -lt 2) { return "" }
    ", $($times[0]) ms a frame at first and $($times[-1]) ms at the end"
}

# Whether the log of a step has a text since the step's last start.
function Test-LastRun([string] $Name, [string] $Step, [string] $Text) {
    @(Get-LastRun $Name $Step | Select-String -SimpleMatch $Text).Count -gt 0
}

# The lines of a step's log since its last start: the log keeps earlier launches.
function Get-LastRun([string] $Name, [string] $Step) {
    $log = Join-Path $folder "$Name-log.txt"
    if (-not (Test-Path $log)) { return }

    $all = @(Get-Content $log)
    $starts = @($all | Select-String "phone     starting $Step")
    $first = if ($starts.Count -gt 0) { $starts[-1].LineNumber - 1 } else { 0 }
    $all | Select-Object -Skip $first
}

# Opens the phone's Settings over the running game, which has to save, and waits for the save.
function Test-Leave([string] $Before) {
    Write-Host "leave ..."
    if (-not (Test-Running)) { return "FAIL leave: no game runs; put it after newgame or continue" }

    $made = "save on leaving the app: written"
    Copy-FromPhone "Logs/log.txt" "leave-log.txt" | Out-Null
    $earlier = @(Get-LastRun "leave" $Before | Select-String -SimpleMatch $made).Count
    Invoke-Phone @("developer", "dvt", "launch", "com.apple.Preferences") | Out-Null

    # iOS gives the app about half a minute.
    foreach ($try in 1..8) {
        Start-Sleep -Seconds $pause
        Copy-FromPhone "Logs/log.txt" "leave-log.txt" | Out-Null
        $saves = @(Get-LastRun "leave" $Before | Select-String -SimpleMatch $made)
        if ($saves.Count -gt $earlier) { return "OK   leave: $($saves[-1].Line.Trim())" }
    }
    "FAIL leave: the log has no save"
}

# Runs the main menu step with options for the game, in place of the ones on the phone, which come back afterwards.
function Test-WithOptions([string] $Name, [string] $Options, [string] $Expected, [string] $Proof = "") {
    $kept = Join-Path $folder "launch-options-before.txt"
    Save-Options $kept

    try {
        Send-Options "$Options`n"
        Test-Step "menu" $Name $Expected $Proof
    }
    finally {
        Send-Options ([IO.File]::ReadAllText($kept)) "The phone's own launch-options.txt is not back: it is in $kept. Copy it to On My iPhone > Meitou."
    }
}

# Keeps the text of the phone's launch-options.txt in a file. Stops, before anything changed, when it can't be read.
function Save-Options([string] $File) {
    if (Test-Path $File) { Remove-Item $File }
    $lines = Invoke-Phone @("apps", "pull", "--documents", $app, "/Documents/launch-options.txt", $File)
    if ($LASTEXITCODE -eq 0 -and (Test-Path $File)) { return }

    # Only the phone's word for a missing file counts (the tool wraps its lines). One with just a comment then stays: this script deletes nothing there.
    if (($lines -join "") -replace "\s" -match "Nosuchfileonthedevice|AFCstatusOBJECT_NOT_FOUND") {
        [IO.File]::WriteAllText($File, "# Options for the game, see docs/ios-port.md`n")
        return
    }
    Write-Host "Reading launch-options.txt failed, so nothing was changed:"
    $lines | Select-Object -Last 15 | ForEach-Object { Write-Host "  $_" }
    exit 1
}

# Replaces the text of the phone's launch-options.txt; "$Advice" is said when that fails.
function Send-Options([string] $Text, [string] $Advice = "") {
    $file = Join-Path $scratch "launch-options.txt"
    [IO.File]::WriteAllText($file, $Text)
    $lines = Invoke-Phone @("apps", "push", "--documents", $app, $file, "/Documents/launch-options.txt")
    if ($LASTEXITCODE -ne 0 -and $Advice) { Write-Host $Advice }
    Assert-Phone "Writing launch-options.txt" $lines
}

# Runs one step of the list; its line for the summary.
function Invoke-Step([string] $Step, [string] $Before) {
    switch ($Step) {
        "leave" { Test-Leave $Before }
        { $_ -like "bench*" } {
            Wait-Cool $Step
            Test-Step "benchmark" $Step "ended"
        }
        "trymenu" { Test-Step "menu" $Step }
        "trynoparticles" { Test-WithOptions $Step "--no-particles" "done" }
        "tryashlands" { Test-WithOptions $Step "--no-population --time 12 --camera-code $ashlands" "done" }
        "tryworld" { Test-WithOptions $Step "--no-gpu --new-game Wanderer --quit-after 300" "ended" }
        "trygame" { Test-WithOptions $Step "--new-game Wanderer" "done" }
        "defaults" { Test-Step $Step $Step "done" "defaults  the same after Restore defaults" }
        "menuopen" { Test-Step "menu" $Step }
        "paused" { Test-WithOptions $Step "--new-game Wanderer --exec pause" "done" "console  paused" }
        "water" { Test-WithOptions $Step "--no-population --view swamp-low" "done" }
        "grass" { Test-WithOptions $Step $grass "done" }
        "waterturned" { Test-WithOptions $Step "--no-population --view swamp-low --yaw 240" "done" }
        "thickgrass" { Test-WithOptions $Step "$grass --exec 'gfx `"Grass density x`" 1'" "done" "console  Grass density x: 1" }
        default { Test-Step $Step }
    }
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

# The lines with memory, battery, temperature and frame numbers of every step, in one file.
function Export-Numbers {
    $lines = foreach ($step in $Steps | Where-Object { $_ -ne "leave" }) {
        $inMenu = $step -like "try*" -or $step -in "menuopen", "paused", "water", "waterturned", "grass", "thickgrass"
        $started = if ($inMenu) { "menu" } elseif ($step -like "bench*") { "benchmark" } else { $step }
        "== $step"
        Get-TemperatureLines $step
        Get-LastRun $step $started | Where-Object { $_ -match "^phone .*(memory|collecting|battery|frames:)" }
    }
    $lines | Set-Content (Join-Path $folder "numbers.txt")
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

    $before = ""
    $summary = @(foreach ($step in $Steps) {
        Invoke-Step $step $before
        $before = $step
    })
    foreach ($log in "meitou-ios.log", "kenshi-files.log") { Copy-FromPhone $log $log | Out-Null }
    $summary += Copy-CrashReports
    Export-Numbers

    $summary | Set-Content (Join-Path $folder "summary.txt")
    $summary | ForEach-Object { Write-Host $_ }
    Write-Host "Everything is in $folder. Look at the pictures before you share them."
}
finally {
    Remove-Item -Recurse -Force $scratch
}
