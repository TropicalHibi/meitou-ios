# Goes through the iPhone app's steps from a Windows PC and collects what a phone test needs: a screenshot of each step, Meitou's own logs, its memory
# numbers and its crash reports. It taps nothing: it starts the app with "--start <step>" and waits for the app's Logs/test-status.txt
# (docs/ios-port.md "Starting the game"). The phone keeps three changes: Apple's developer image stays mounted until the next restart, Meitou has a save
# or a benchmark's results when a step makes them, and "stress" leaves its own folder.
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
# Every benchmark runs twice, as <step>-1 and <step>-2. Before the first one comes a run that does not count, <step>-first: after some updates the game
# builds the town's walking maps in it. A benchmark fails when it can't be compared: it started too warm, in Low Power Mode, before the maps were there ...
# "benchmark,benchlow,benchmedium" are seven runs of three minutes, with up to 20 minutes of cooling before six of them.
# "defaults" opens the main menu as a first install would, with settings of its own that it throws away, and checks that Restore defaults brings the same
# settings back. Your settings and saves are not touched.
# "water" and "grass" take a picture of the swamp round Shark and of Okran's Pride, without people or interface, with any build that has the main menu.
# "waterturned" is the swamp from another side, and "thickgrass" has ten times the grass of the lowest preset (from the shared build of Issues 11 and 14 on).
# "stress" plays by itself for -StressMinutes (docs/ios-port.md "The long run"): five characters walk the streets of Mongrel, a third of the time with the
# usual enemies, then with the largest enemy squads and four times as many. Its settings and saves are in Documents/MeitouStress on the phone, which each
# run makes anew, so that it touches none of the player's. It ends Meitou when it is over.
#   powershell -ExecutionPolicy Bypass -File tools/scripts/phone-test.ps1 [-Steps picture,menu] [-Output <folder>]
# Needs uv (winget install --id=astral-sh.uv -e), the iPhone connected and unlocked, Developer Mode on, and the Kenshi files on the phone.
# The battery's temperature is read over the cable once a minute.
# Only Meitou's files are read. Your team's ID and the phone's identifiers are taken out of the texts. The results belong outside the repo.
# Look at the pictures before you share them: when Meitou ended or closed by itself, they show whatever was on the phone's screen, such as notifications.
# -TimeoutMinutes is how long a step may take (15). When Meitou can't be started, the steps after it are left out.
# (Runs on PowerShell 7 and Windows PowerShell 5.1.)
param(
    [string[]] $Steps = @("shaders", "defaults", "picture", "floor", "menu"),
    [string] $Output = (Join-Path ([Environment]::GetFolderPath("MyDocuments")) "MeitouPhoneTest"),
    [int] $TimeoutMinutes = 15,
    # How long the real game, or a menu that is left open, goes on after its picture came.
    [int] $PlayMinutes = 5,
    # How long "stress" plays, after its start of a few minutes.
    [ValidateRange(3, 600)]
    [int] $StressMinutes = 60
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
    "benchmedium", "defaults", "stress")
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
# How many runs of each benchmark there were, and whether the one that does not count is over.
$benchRuns = @{}
$benchReady = $false
# Whether a needed call to the phone failed, and whether its launch-options.txt has a step's options now: no step may follow either.
$phoneFailed = $false
$optionsOut = $false
# What ran: the name in the results and the app's step.
$ran = [Collections.Generic.List[object]]::new()
# The battery's temperatures: the step, the time and degrees Celsius of each reading.
$temperatures = [Collections.Generic.List[object]]::new()
$scratch = Join-Path ([IO.Path]::GetTempPath()) ("meitou-phone-test-" + [Guid]::NewGuid().ToString("N"))

# Runs the tool; its output as lines. $LASTEXITCODE tells whether it worked.
function Invoke-Phone([string[]] $Arguments) {
    & uvx --managed-python $tool @Arguments 2>&1 | ForEach-Object { "$_" }
}

# Throws, after the tool's own words, when a needed call failed.
function Assert-Phone([string] $What, [object[]] $Lines) {
    if ($LASTEXITCODE -eq 0) { return }
    $Lines | Select-Object -Last 15 | ForEach-Object { Write-Host "  $_" }
    $script:phoneFailed = $true
    throw "$What failed. Is the phone connected and unlocked?"
}

# Keeps Windows from going to sleep, which would end a step.
function Set-Awake([bool] $Awake) {
    if ($env:OS -ne "Windows_NT") { return }

    if (-not ("PhoneTest.Power" -as [type])) {
        Add-Type -Namespace PhoneTest -Name Power -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);'
    }
    # ES_CONTINUOUS, with ES_SYSTEM_REQUIRED while it runs.
    $flags = if ($Awake) { [uint32] 2147483649 } else { [uint32] 2147483648 }
    [PhoneTest.Power]::SetThreadExecutionState($flags) | Out-Null
}

# The app's name on this phone, to which the sideloading tool adds a team's ID. The list of other apps is not kept.
function Find-App {
    $list = Invoke-Phone @("apps", "list", "--type", "User")
    Assert-Phone "Reading the list of apps" @("Does the iPhone trust this PC?")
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
    Write-Host "$Name starts although the battery is still warmer."
}

# Why a step was too warm at its start to be compared, or nothing.
function Get-WarmDoubt([string] $Name) {
    $first = $temperatures | Where-Object { $_.Step -eq $Name } | Select-Object -First 1
    # A degree more than what Wait-Cool waits for: the reading right before the launch is a new one.
    if ($first -and $first.Degrees -gt $coolDegrees + 1) { "the battery was still too warm at the start" }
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

# What the launch of a step adds to the app's own command line and memory settings; "$Kind" is the step's name in this script.
function Get-Launch([string] $Step, [string] $Kind) {
    $preset = if ($presets.ContainsKey($Kind)) { " --preset $($presets[$Kind])" } else { "" }
    # The tool ends a running copy of the app first.
    @("developer", "dvt", "launch", "$app --start $Step$preset")

    if ($cleanups.ContainsKey($Kind)) { $cleanups[$Kind] }
    elseif ($Kind -ne $Step -and -not $preset -and $Kind -notin "menuopen", "paused") { $memorySettings }
}

# Starts the app with one of its steps and waits for it; the real game then goes on for a while. "$Kind" is the step's name in this script, "$Name" the one
# in the results, "$Proof" a text that the log must have. "$Uncounted" is for a benchmark whose numbers do not matter.
function Test-Step([string] $Step, [string] $Kind = $Step, [string] $Expected = "done", [string] $Proof = "", [string] $Name = $Kind, [switch] $Uncounted) {
    Write-Host "$Name ..."
    $ran.Add([PSCustomObject]@{ Name = $Name; Step = $Step })
    Add-Temperature $Name -Now
    if ($Kind -like "bench*") { $script:runBefore = Get-BenchmarkRun $Name }
    $lines = Invoke-Phone (Get-Launch $Step $Kind)
    Assert-Phone "Starting Meitou" $lines

    $result = Wait-Step $Step $Name
    if ($result -eq "done" -and $Kind -in "newgame", "continue", "trymenu", "trynoparticles", "tryashlands", "trygame", "menuopen", "paused") {
        $result = Wait-Play $Step $Name
    }
    # The plants near the camera come a little after the first picture.
    if ($result -eq "done" -and $Kind -in "water", "waterturned", "grass", "thickgrass") { Start-Sleep -Seconds (3 * $pause) }
    Add-Temperature $Name -Now
    Save-Results $Name $result

    $good = $result -eq $Expected
    if ($good -and $Expected -eq "ended") { $good = Test-LastRun $Name $Step "the game ended with code 0" }
    $doubts = @(if ($Proof -and -not (Test-LastRun $Name $Step $Proof)) { "the log lacks '$Proof'" }
        if ($Kind -eq "shaders") { Get-ShaderDoubt }
        # "paused" is meant to be paused.
        if ($Kind -ne "paused") { Get-PauseDoubt $Name $Step }
        if ($Kind -like "bench*" -and -not $Uncounted) { Get-BenchmarkDoubts $Name })
    $but = if ($doubts.Count -gt 0) { ", but $($doubts -join ' and ')" } else { "" }
    $what = if ($Uncounted) { "$result, a first run that does not count" } else { $result }
    Format-Result $Name ($good -and $doubts.Count -eq 0) "$what$but$(Get-FrameText $Name $Step)$(Get-BenchmarkText $Name)"
}

# Says that the game paused itself because the app was left or something covered it, or nothing. "stress" lets it go on, other steps stay paused.
function Get-PauseDoubt([string] $Name, [string] $Step) {
    $times = @(Get-LastRun $Name $Step | Select-String -SimpleMatch "game      paused: it lost the focus").Count
    if ($times -gt 0) { "times the game paused itself, since the app was left or something such as a call or Control Center covered it: $times" }
}

# Why the shader check did not pass, or nothing: the app says "done" however it went.
function Get-ShaderDoubt {
    $file = Join-Path $folder "shaders.log"
    $line = if (Test-Path $file) { Select-String "RESULT (\d+) passed, (\d+) refused" $file | Select-Object -Last 1 }
    if (-not $line) { return "shaders.log has no result" }

    $passed, $refused = $line.Matches[0].Groups[1].Value, $line.Matches[0].Groups[2].Value
    if ([int] $refused -gt 0 -or [int] $passed -eq 0) { "$refused shaders were refused and $passed passed (shaders.log)" }
}

# Runs a benchmark twice, each time from a cool battery; the first one of all has a run before it that does not count.
function Test-Benchmark([string] $Kind) {
    if (-not $benchReady) {
        $script:benchReady = $true
        Test-Step "benchmark" $Kind "ended" -Name "$Kind-first" -Uncounted
    }

    $rates = @()
    $comparable = $true
    foreach ($round in 1, 2) {
        $benchRuns[$Kind] = 1 + $benchRuns[$Kind]
        $name = "$Kind-$($benchRuns[$Kind])"
        Wait-Cool $name
        Test-Step "benchmark" $Kind "ended" -Name $name

        $run = Read-BenchmarkRun $name
        if ($null -eq $run -or $null -eq $run.result) { return "     ${Kind}: nothing to compare, since $name has no result" }
        $rates += [double] $run.result.fps
        if (@(Get-BenchmarkDoubts $name).Count -gt 0) { $comparable = $false }
    }
    if (-not $comparable) { return "     ${Kind}: the two runs can't be compared, see FAIL above" }

    $culture = [Globalization.CultureInfo]::InvariantCulture
    $apart = 100 * [Math]::Abs($rates[0] - $rates[1]) / [Math]::Max($rates[0], $rates[1])
    [string]::Format($culture, "     {0}: {1:0.0} and {2:0.0} frames a second, {3:0} % apart", $Kind, $rates[0], $rates[1], $apart)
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

# What the app noted of a benchmark; nothing for other steps, and for builds or runs that noted nothing.
function Read-BenchmarkRun([string] $Name) {
    $file = Join-Path $folder "$Name-phone.json"
    if (-not (Test-Path $file)) { return }

    # The app writes a new note at the start of a run. The same one as before the step is an earlier run's.
    $text = [IO.File]::ReadAllText($file)
    if ($text -and $text -ne $runBefore) { $text | ConvertFrom-Json }
}

# Why a benchmark can't be compared with others, one text for each reason.
function Get-BenchmarkDoubts([string] $Name) {
    Get-WarmDoubt $Name
    $run = Read-BenchmarkRun $Name
    if ($null -eq $run) { return "the app noted nothing of this run" }

    if ($run.left) { "the app was left during the run" }
    if ($run.changed) { "launch-options.txt changed it" }
    if ($run.lowPower) { "Low Power Mode was on" }
    # The app's own rule for a town that was not ready. Older builds do not have it.
    if ($null -ne $run.result -and $run.result.townWasReady -eq $false) { "the game was still building the town's walking maps" }
}

# What the app noted of a benchmark, for the summary; empty for other steps, and without a note.
function Get-BenchmarkText([string] $Name) {
    $run = Read-BenchmarkRun $Name
    if ($null -eq $run) { return "" }

    $culture = [Globalization.CultureInfo]::InvariantCulture
    $memory = "$($run.preset), memory $(($run.memory / 1GB).ToString("0.0", $culture)) GB at most, heat $($run.heatBefore) at the start and $($run.heat) at most"
    if ($run.pluggedIn) { $memory += ", on the cable" }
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

# The lines of a step's log since its last start, for the log keeps earlier launches; none when this launch did not come that far, as in the shader check.
function Get-LastRun([string] $Name, [string] $Step) {
    $log = Join-Path $folder "$Name-log.txt"
    if (-not (Test-Path $log)) { return }

    $all = @(Get-Content $log)
    $start = $all | Select-String "phone     starting $Step" | Select-Object -Last 1
    if ($null -eq $start) { return }

    # The app opens the log with a line of its own, and the game once more after the start.
    $openedSince = @($all | Select-Object -Skip $start.LineNumber | Select-String "^==== ").Count
    if ($openedSince -le 1) { $all | Select-Object -Skip ($start.LineNumber - 1) }
}

# Opens the phone's Settings over the running game, which has to save, and waits for the save.
function Test-Leave {
    Write-Host "leave ..."
    if (-not (Test-Running)) { return "FAIL leave: no game runs; put it after newgame or continue" }

    $made = "save on leaving the app: written"
    # Without a step before it: the last start, whichever it was.
    $started = if ($ran.Count -gt 0) { $ran[$ran.Count - 1].Step } else { "" }
    Copy-FromPhone "Logs/log.txt" "leave-log.txt" | Out-Null
    $earlier = @(Get-LastRun "leave" $started | Select-String -SimpleMatch $made).Count
    Invoke-Phone @("developer", "dvt", "launch", "com.apple.Preferences") | Out-Null

    # iOS gives the app about half a minute.
    foreach ($try in 1..8) {
        Start-Sleep -Seconds $pause
        Copy-FromPhone "Logs/log.txt" "leave-log.txt" | Out-Null
        $saves = @(Get-LastRun "leave" $started | Select-String -SimpleMatch $made)
        if ($saves.Count -gt $earlier) { return "OK   leave: $($saves[-1].Line.Trim())" }
    }
    "FAIL leave: the log has no save"
}

# Runs the main menu step with options for the game, in place of the ones on the phone, which come back afterwards.
function Test-WithOptions([string] $Name, [string] $Options, [string] $Expected, [string] $Proof = "") {
    $kept = Join-Path $folder "launch-options-before.txt"
    Save-Options $kept

    $script:optionsOut = $true
    try {
        Send-Options "$Options`n"
        Test-Step "menu" $Name $Expected $Proof
    }
    finally {
        Send-Options ([IO.File]::ReadAllText($kept)) "The phone's own launch-options.txt is not back: it is in $kept. Copy it to On My iPhone > Meitou."
        $script:optionsOut = $false
    }
}

# Whether the tool says that a file is not on the phone. It wraps its lines.
function Test-Missing([object[]] $Lines) {
    ($Lines -join "") -replace "\s" -match "Nosuchfileonthedevice|AFCstatusOBJECT_NOT_FOUND"
}

# Keeps the text of the phone's launch-options.txt in a file. Stops, before anything changed, when it can't be read.
function Save-Options([string] $File) {
    if (Test-Path $File) { Remove-Item $File }
    $lines = Invoke-Phone @("apps", "pull", "--documents", $app, "/Documents/launch-options.txt", $File)
    if ($LASTEXITCODE -eq 0 -and (Test-Path $File)) { return }

    # Only the phone's word for a missing file counts. One with just a comment then stays: this script deletes nothing there.
    if (Test-Missing $lines) {
        [IO.File]::WriteAllText($File, "# Options for the game, see docs/ios-port.md`n")
        return
    }
    $lines | Select-Object -Last 15 | ForEach-Object { Write-Host "  $_" }
    $script:phoneFailed = $true
    throw "Reading launch-options.txt failed, so nothing was changed. Is the phone connected and unlocked?"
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
function Invoke-Step([string] $Step) {
    switch ($Step) {
        "leave" { Test-Leave }
        { $_ -like "bench*" } { Test-Benchmark $Step }
        "trymenu" { Test-Step "menu" $Step }
        "trynoparticles" { Test-WithOptions $Step "--no-particles" "done" }
        "tryashlands" { Test-WithOptions $Step "--no-population --time 12 --camera-code $ashlands" "done" }
        "tryworld" { Test-WithOptions $Step "--no-gpu --new-game Wanderer --quit-after 300" "ended" }
        "trygame" { Test-WithOptions $Step "--new-game Wanderer" "done" }
        "defaults" { Test-Step $Step $Step "ended" "defaults  the same after Restore defaults" }
        "menuopen" { Test-Step "menu" $Step }
        "paused" { Test-WithOptions $Step "--new-game Wanderer --exec pause" "done" "console  paused" }
        "water" { Test-WithOptions $Step "--no-population --view swamp-low" "done" }
        "grass" { Test-WithOptions $Step $grass "done" }
        "waterturned" { Test-WithOptions $Step "--no-population --view swamp-low --yaw 240" "done" }
        "thickgrass" { Test-WithOptions $Step "$grass --exec 'gfx `"Grass density x`" 1'" "done" "console  Grass density x: 1" }
        "stress" {
            Wait-Cool $Step
            Test-Stress
        }
        default { Test-Step $Step }
    }
}

#region The long run

# The town, its characters, and the port the game listens on, on the phone only. The cable carries it to the PC.
$stressTown = "Mongrel"
$stressMembers = 5
$gamePort = 48100
# The run's own settings and saves, in the app's Documents folder.
$stressFolder = "MeitouStress"
# Enemies that come every two minutes, with the usual squads and with the large ones, and the most that stand at once.
$waveUsual = 2
$waveLarge = 8
$waveMost = 30
# The line to the game: the client, its reader and writer, the number of the last command, the minute the large squads
# came in (-1: not yet), and how many enemies were asked for and came.
$line = @{ Client = $null; Reader = $null; Writer = $null; Id = 0; Port = 0; Forward = $null; Large = -1; Asked = 0; Came = 0 }
# What the run notes down: a row a minute, and what went wrong.
$stressRows = [Collections.Generic.List[object]]::new()
$stressNotes = [Collections.Generic.List[string]]::new()

# Plays the long run; its lines for the summary.
function Test-Stress {
    Write-Host "stress: $StressMinutes minutes in $stressTown. Leave the phone alone, connected and unlocked, and this PC on ..."
    $container = Find-DataFolder
    if (-not $container) { return "FAIL stress: the phone does not tell the app's folder, so nothing was started" }

    # A line there wins over what the launch gives, also over the run's own folder.
    $options = Join-Path $scratch "options.txt"
    Save-Options $options
    if (@(Get-Content $options | Where-Object { $_.Trim() -and -not $_.StartsWith("#") }).Count -gt 0) {
        return "FAIL stress: launch-options.txt on the phone has options, so nothing was started. Take them out first (On My iPhone > Meitou)"
    }

    # Settings of an earlier run would still have the large squads. The folder is this step's own.
    $lines = Invoke-Phone @("apps", "rm", "--documents", $app, "/Documents/$stressFolder")
    if ($LASTEXITCODE -ne 0 -and -not (Test-Missing $lines)) {
        $lines | Select-Object -Last 15 | ForEach-Object { Write-Host "  $_" }
        return "FAIL stress: the last run's $stressFolder folder could not be deleted, so nothing was started"
    }
    $line.Large = -1
    $line.Asked = 0
    $line.Came = 0
    $stressRows.Clear()
    $stressNotes.Clear()
    Add-Temperature "stress" -Now
    $result = "not started"
    $ran.Add([PSCustomObject]@{ Name = "stress"; Step = "newgame" })
    try {
        $variables = @("--env", "MEITOU_DATA_DIR=$container/Documents/$stressFolder", "--env", "MEITOU_CONTROL_PORT=$gamePort")
        $lines = Invoke-Phone (@("developer", "dvt", "launch", "$app --start newgame") + $variables)
        Assert-Phone "Starting Meitou" $lines
        $result = Wait-Step "newgame" "stress"
        if ($result -eq "done") { $result = Invoke-Stress }
    }
    finally {
        Close-Game
        Add-Temperature "stress" -Now
        Save-Results "stress"
        # Not left running: a game played on from here would be saved in the run's own folder.
        Stop-App
        $process = Get-AppProcess
        $stopped = $process -eq 0
        if (-not $stopped) { Write-Host "Close Meitou on the phone in the app switcher now. Don't play on in this game: the next run deletes it." }
        $stressRows | Export-Csv -NoTypeInformation (Join-Path $folder "stress-minutes.csv")
        $stressNotes | Set-Content (Join-Path $folder "stress-notes.txt")
    }

    $problem = Get-StressProblem $result
    $squads = if ($line.Large -ge 0) { "large enemy squads from minute $($line.Large)" } else { "without the large enemy squads" }
    $paused = Get-PauseDoubt "stress" "newgame"
    if ($paused) { $squads += ", $paused" }
    Format-Result "stress" (-not $problem) "$(if ($problem) { $problem } else { $result }) after $($stressRows.Count) of $StressMinutes minutes, $squads"
    if (-not $stopped) { "     Meitou may still run on the phone: close it in the app switcher, and don't play on in this game" }
    Get-StressTable
}

# Why the run doesn't count, or nothing: also when it lasted to the end without its characters, enemies or large squads.
function Get-StressProblem([string] $Result) {
    if ($Result -ne "done") { return $Result }
    if ($stressRows.Count -lt 0.8 * $StressMinutes) { return "too many minutes without the squad" }
    if (@($stressRows | Where-Object { $_.Members -lt $stressMembers / 2 }).Count -gt $stressRows.Count / 2) { return "too few characters" }
    if ($line.Came -eq 0 -or $line.Came -lt $line.Asked / 2) { return "too few enemies" }
    if ($line.Large -lt 0) { return "the large squads could not be set" }
}

# The app's folder on the phone, which changes with an installation; nothing when the phone does not tell it.
function Find-DataFolder {
    $answer = (Invoke-Phone @("apps", "query", $app)) -join "`n"
    if ($answer -match '"Container":\s*"([^"]+)"') { $Matches[1] }
}

# Notes something for the results, with the time.
function Add-Note([string] $Text) {
    $stressNotes.Add(("{0:HH:mm:ss} {1}" -f (Get-Date), $Text))
}

# Carries the game's port over the cable to a free one of this PC.
function Start-Forward {
    $free = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $free.Start()
    $line.Port = $free.LocalEndpoint.Port
    $free.Stop()

    $words = @("--managed-python", $tool, "usbmux", "forward", "$($line.Port)", "$gamePort")
    $line.Forward = Start-Process uvx -ArgumentList $words -NoNewWindow -PassThru -RedirectStandardOutput (Join-Path $scratch "forward.txt") `
        -RedirectStandardError (Join-Path $scratch "forward-errors.txt")
}

# Connects to the game; false when it does not answer in time, or when the app is gone. A cable that was out comes back by itself.
function Connect-Game([int] $Minutes = 1) {
    $limit = (Get-Date).AddMinutes($Minutes)
    $why = ""
    while ((Get-Date) -lt $limit) {
        Disconnect-Game
        if ($line.Forward.HasExited) { Start-Forward }
        try {
            $line.Client = [Net.Sockets.TcpClient]::new("127.0.0.1", $line.Port)
            $line.Client.ReceiveTimeout = 15000
            $stream = $line.Client.GetStream()
            $line.Reader = [IO.StreamReader]::new($stream)
            $line.Writer = [IO.StreamWriter]::new($stream)
            $line.Writer.NewLine = "`n"
            $line.Writer.AutoFlush = $true
            if ((Send-Game "events off").ok) { return $true }
        }
        catch { $why = $_.Exception.Message }
        Start-Sleep -Seconds $pause
        if (-not (Test-Running)) { break }
    }
    Add-Note "no connection: $why"
    $false
}

# Drops the connection.
function Disconnect-Game {
    if ($line.Client) { $line.Client.Dispose() }
    $line.Client = $null
}

# Ends the connection and what carries it. The tool runs in processes of its own below uvx.
function Close-Game {
    Disconnect-Game
    if (-not $line.Forward) { return }

    if ($env:OS -eq "Windows_NT") { & taskkill /T /F /PID $line.Forward.Id 2>&1 | Out-Null }
    else { Stop-Process -Id $line.Forward.Id -ErrorAction SilentlyContinue }
    $line.Forward.WaitForExit(5000) | Out-Null
    $line.Forward = $null
}

# Sends one of the game's console commands (docs/agent-playtest.md); its reply, with "ok" and "data" or "error". Throws when the connection is lost.
# "$NoReply" does not wait for one that comes much later.
function Send-Game([string] $Command, [switch] $NoReply) {
    if (-not $line.Client) { throw "not connected" }

    $line.Id++
    $line.Writer.WriteLine("$($line.Id) $Command")
    if ($NoReply) { return }

    while ($true) {
        $text = $line.Reader.ReadLine()
        if ($null -eq $text) { throw "the game closed the connection" }
        $reply = $text | ConvertFrom-Json
        if ($reply.id -ne $line.Id) { continue }

        if (-not $reply.ok) { Add-Note "${Command}: $($reply.error)" }
        return $reply
    }
}

# Selects characters and waits until the game shows them selected: commands for the selection would still go to the one before. False when it does not.
function Select-Characters([string[]] $Ids) {
    if (-not (Send-Game "select $($Ids -join ' ')").ok) { return $false }

    foreach ($try in 1..40) {
        $now = (Send-Game "state").data
        if ($now.selected -eq $Ids.Count -and ($Ids.Count -gt 1 -or $now.player.id -eq $Ids[0])) { return $true }
        Start-Sleep -Milliseconds 50
    }
    Add-Note "not all selected: $($Ids -join ' ')"
    $false
}

# Sets the run up and plays it; "done", or how it stopped before that.
function Invoke-Stress {
    Start-Forward
    if (-not (Connect-Game)) { return "the game does not answer over the cable" }

    try {
        $route = @(Enter-Town)
        if ($route.Count -lt 3) { return "no way through the streets of $stressTown was found" }
        Add-Members $route[0] 1
    }
    catch { return "stopped while it was set up ($($_.Exception.Message))" }

    Invoke-Minutes $route
}

# Puts the first character into the town and finds the squad's way through it. The game is paused meanwhile: the town's middle may be inside a building,
# where standing at night is a crime.
function Enter-Town {
    $first = @(Get-Characters | Where-Object { $_.player })[0]
    if (-not $first -or -not (Select-Characters @($first.id))) { return }
    if (-not (Send-Game "tp $stressTown").ok) { return }

    Start-Sleep -Seconds 2
    Send-Game "pause" | Out-Null
    $town = (Send-Game "town $stressTown").data
    if (-not $town) { return }

    $route = @(Find-LoadedRoute $town)
    if ($route.Count -lt 3) { return }

    Add-Note "the way: $(($route | ForEach-Object { "$($_.X) $($_.Z)" }) -join ', ')"
    if (-not (Move-Squad @($first.id) $route[0])) { return }
    Send-Game "resume" | Out-Null
    $route
}

# The squad's way once the town has loaded: a building that has not looks like open ground. So the places must come out the same twice, some of them
# indoors, and the way must still be free a while later.
function Find-LoadedRoute($Town) {
    $before = ""
    foreach ($try in 1..12) {
        Start-Sleep -Seconds (3 * $pause)
        # In case it loads only while the game runs.
        if ($try -eq 6) { Send-Game "resume" | Out-Null }
        $spots = @(Get-Spots $Town)
        $free = @($spots | Where-Object { Test-Outdoors $_.X $_.Z })
        $now = ($free | ForEach-Object { "$($_.X) $($_.Z)" }) -join ","
        $same = $now -eq $before
        $before = $now
        if (-not $same -or $free.Count -eq $spots.Count) { continue }

        $route = @(Find-Route $free)
        if ($route.Count -lt 3) { continue }
        Start-Sleep -Seconds (3 * $pause)
        $bad = @(1..($route.Count - 1) | Where-Object { -not (Test-Way $route[$_ - 1] $route[$_]) })
        if ($bad.Count -eq 0) { return $route }
    }
}

# Places round the middle of the town, 40 metres away at most, which is well inside its walls.
function Get-Spots($Town) {
    foreach ($reach in 0, 100, 200, 300, 400) {
        foreach ($turn in 0..7) {
            if ($reach -eq 0 -and $turn -gt 0) { continue }
            $angle = $turn * [Math]::PI / 4
            [PSCustomObject]@{ X = [int] ($Town.x + $reach * [Math]::Cos($angle)); Z = [int] ($Town.z + $reach * [Math]::Sin($angle)) }
        }
    }
}

# Three to five of the free places, each a straight walk from the one before, on which there is no building: so nobody walks into a shop.
function Find-Route([object[]] $Free) {
    $best = @()
    # The game puts a squad down in a row of 10 units each along x.
    $starts = @($Free | Where-Object { (Test-Outdoors ($_.X + 20) $_.Z) -and (Test-Outdoors ($_.X + 40) $_.Z) } | Select-Object -First 8)
    foreach ($start in $starts) {
        $route = @($start)
        while ($route.Count -lt 5) {
            $last = $route[-1]
            $next = $Free | Where-Object { $_ -notin $route -and (Get-Distance $_ $last) -ge 90 } | Sort-Object { Get-Distance $_ $last } |
                Select-Object -First 6 | Where-Object { Test-Way $last $_ } | Select-Object -First 1
            if (-not $next) { break }
            $route += $next
        }
        if ($route.Count -gt $best.Count) { $best = $route }
        if ($best.Count -ge 5) { break }
    }
    $best
}

# The distance between two places, in the game's units (10 are a metre).
function Get-Distance($From, $To) {
    [Math]::Sqrt([Math]::Pow($From.X - $To.X, 2) + [Math]::Pow($From.Z - $To.Z, 2))
}

# Whether a place is on open ground, not on a building's floor.
function Test-Outdoors([int] $X, [int] $Z) {
    $answer = Send-Game "ground-at $X $Z"
    $answer.ok -and $answer.data.text -match " floor -1 "
}

# Whether the way between two places is a straight one over open ground, a metre and a half to each side too.
function Test-Way($From, $To) {
    $path = Send-Game "path-check $($From.X) $($From.Z) $($To.X) $($To.Z)"
    if (-not $path.ok -or -not $path.data.reachable -or $path.data.length -gt 1.1 * $path.data.straight) { return $false }

    $parts = [Math]::Ceiling((Get-Distance $From $To) / 20)
    $sideX = 15 * ($From.Z - $To.Z) / (Get-Distance $From $To)
    $sideZ = 15 * ($To.X - $From.X) / (Get-Distance $From $To)
    foreach ($side in 0, 1, -1) {
        foreach ($part in 0..$parts) {
            $x = [int] ($From.X + ($To.X - $From.X) * $part / $parts + $side * $sideX)
            $z = [int] ($From.Z + ($To.Z - $From.Z) * $part / $parts + $side * $sideZ)
            if (-not (Test-Outdoors $x $z)) { return $false }
        }
    }
    $true
}

# The characters round the camera, the squad's too, as the game lists them.
function Get-Characters {
    $answer = Send-Game "world --kind character --radius 5000 --limit 1500"
    if ($answer.ok) { $answer.data }
}

# Fills the squad up from "$Living" characters and makes it strong enough for an hour. It holds its ground, so that nobody runs after an enemy into a
# building.
function Add-Members($At, [int] $Living) {
    for ($number = $Living; $number -lt $stressMembers; $number++) {
        Send-Game "spawn-at $($At.X) $($At.Z) `"Dust Bandit`" --faction player" | Out-Null
    }
    $squad = @(Get-Squad (Get-Characters))
    if ($squad.Count -lt $stressMembers) { Add-Note "only $($squad.Count) characters in the squad" }
    if (-not (Select-Characters @($squad | ForEach-Object { $_.id }))) { return }
    Send-Game "maxstats" | Out-Null
    Send-Game "stance hold on" | Out-Null
}

# The living characters of the player among some.
function Get-Squad([object[]] $Characters) {
    $Characters | Where-Object { $_.player -and $_.state -ne "dead" }
}

# Teleports characters to a place, the camera with them. Whether it did: without the selection somebody else would go.
function Move-Squad([string[]] $Ids, $To) {
    if (-not (Select-Characters $Ids)) { return $false }
    (Send-Game "tp $($To.X) $($To.Z)").ok
}

# Plays until the time is over; "done", or how it stopped before that.
function Invoke-Minutes($Route) {
    # The summary counts the time from this command on, which the log shows.
    Send-Game "speed 1" | Out-Null
    $began = Get-Date
    $minute = 0
    $state = @{ Ids = @(); Enemies = @(); Standing = 0; Looked = $false; Tick = -1; Still = 0 }

    while ($minute -lt $StressMinutes) {
        try {
            if ($line.Large -lt 0 -and $minute -ge $StressMinutes / 3) {
                $picture = Join-Path $folder "stress-usual.png"
                if (-not (Test-Path $picture)) { Invoke-Phone @("developer", "dvt", "screenshot", $picture) | Out-Null }
                # Again next minute when it did not work.
                if (Set-LargeSquads) { $line.Large = $minute }
            }
            if (-not (Test-Clock $state)) { return "the game stood still" }
            Invoke-Minute $Route $state $minute ($line.Large -ge 0)
            while ((Get-Date) -lt $began.AddMinutes($minute + 1)) {
                Start-Sleep -Seconds (2 * $pause)
                Watch-Squad $Route $state
            }
        }
        catch {
            Add-Note "minute ${minute}: $($_.Exception.Message)"
            if (-not (Test-Running)) { return "closed" }
            if (-not (Connect-Game 10)) { return $(if (Test-Running) { "the game stopped answering" } else { "closed" }) }
            while ((Get-Date) -lt $began.AddMinutes($minute + 1)) { Start-Sleep -Seconds $pause }
        }
        $minute = [Math]::Max($minute, [int] [Math]::Floor(((Get-Date) - $began).TotalMinutes))
    }

    try { Test-Clock $state | Out-Null }
    catch { Add-Note "at the end: $($_.Exception.Message)" }
    if ($state.Still -gt 0) { "the game stood still" } else { "done" }
}

# Whether the game's clock still runs, asked once a minute: false when it did not three times. A window or a message can hold it.
function Test-Clock($State) {
    $now = (Send-Game "state").data
    if ($now.tick -eq $State.Tick) {
        $State.Still++
        Add-Note "the game stands still, on the screen '$($now.screen)'"
    }
    else { $State.Still = 0 }
    $State.Tick = $now.tick
    $State.Still -lt 3
}

# What happens once a minute: the squad is healed and counted, and every second minute it starts its way again, with new
# characters for dead ones, and meets enemies.
function Invoke-Minute($Route, $State, [int] $Minute, [bool] $Large) {
    Add-Temperature "stress" -Now
    $all = @(Get-Characters)
    $squad = @(Get-Squad $all)
    $State.Ids = @($squad | ForEach-Object { $_.id })
    $State.Looked = $false
    # One who is knocked out may get up again.
    $enemies = @($all | Where-Object { $_.id -in $State.Enemies -and $_.state -ne "dead" })
    $State.Enemies = @($enemies | ForEach-Object { $_.id })
    $State.Standing = @($enemies | Where-Object { $_.state -eq "alive" }).Count

    $stressRows.Add([PSCustomObject]@{
        Time = Get-Date -Format "HH:mm:ss"
        Minute = $Minute
        LargeSquads = $Large
        Battery = if ($temperatures.Count -gt 0) { $temperatures[-1].Degrees.ToString([Globalization.CultureInfo]::InvariantCulture) } else { "" }
        Characters = $all.Count
        Alive = @($all | Where-Object { $_.state -eq "alive" }).Count
        Fighting = @($all | Where-Object { $_.inCombat }).Count
        Hostile = @($all | Where-Object { $_.hostile -and $_.state -eq "alive" }).Count
        Members = $squad.Count
        MembersStanding = @($squad | Where-Object { $_.state -eq "alive" }).Count
    })

    foreach ($member in $squad) {
        if (Select-Characters @($member.id)) { Send-Game "heal" | Out-Null }
    }
    if ($Minute % 2 -eq 0) {
        if ($squad.Count -lt $stressMembers) {
            Add-Note "$($stressMembers - $squad.Count) of the squad are dead: new ones come"
            Add-Members $Route[0] $squad.Count
            $State.Ids = @(Get-Squad (Get-Characters) | ForEach-Object { $_.id })
        }
        Start-Walk $Route $State
        Add-Enemies $Route $State $Large
    }
    if ($State.Ids.Count -gt 0) {
        Send-Game "camera focus $($State.Ids[0])" | Out-Null
        Send-Game "camera orbit $($State.Ids[0]) 120 --over 50" -NoReply
    }
}

# Puts the squad on the start of its way and sends it along and back.
function Start-Walk($Route, $State) {
    if ($State.Ids.Count -eq 0) { return }

    if (-not (Move-Squad $State.Ids $Route[0])) { return }

    $places = @($Route[1..($Route.Count - 1)]) + @($Route[($Route.Count - 2)..0])
    $queue = ""
    foreach ($round in 1..12) {
        foreach ($place in $places) {
            Send-Game "order move $($place.X) $($place.Z)$queue" | Out-Null
            $queue = " --queue"
        }
    }
}

# Brings enemies who attack the squad onto its way.
function Add-Enemies($Route, $State, [bool] $Large) {
    $wanted = if ($Large) { $waveLarge } else { $waveUsual }
    foreach ($number in 1..$wanted) {
        if ($State.Standing -ge $waveMost) { return }
        $place = $Route[$number % $Route.Count]
        $enemy = Send-Game "spawn-at $($place.X) $($place.Z) `"Dust Bandit`" --faction hostile --aggro"
        $line.Asked++
        if ($enemy.ok) {
            $State.Enemies += $enemy.data.id
            $State.Standing++
            $line.Came++
        }
    }
}

# Looks after the squad between the minutes: the clock runs, no conversation is open, and nobody is inside a building.
function Watch-Squad($Route, $State) {
    $now = (Send-Game "state").data
    if ($now.paused) {
        Add-Note "the game was paused"
        Send-Game "resume" | Out-Null
    }
    if ((Send-Game "dialogue").data.open) { Send-Game "dialogue end" | Out-Null }
    # The game opens a building while a character of the player is inside. Once a minute at most, so that the squad gets somewhere.
    if (@($now.interior.views | Where-Object { $_ }).Count -gt 0 -and -not $State.Looked) {
        $State.Looked = $true
        Add-Note "somebody was inside a building: the squad starts its way again"
        # Without somebody who died since the minute began: the dead can't be selected.
        $State.Ids = @(Get-Squad (Get-Characters) | ForEach-Object { $_.id })
        Start-Walk $Route $State
    }
}

# Sets the game's own sliders for the size and the number of enemy squads to their most, 3 and 4 times. They act on squads that are made from
# now on. Whether it worked.
function Set-LargeSquads {
    Send-Game "ui-open settings:gameplay" | Out-Null
    Start-Sleep -Seconds 2
    $done = 0
    foreach ($name in "Squad size multiplier", "Global population multiplier") {
        $set = Send-Game "ui-set `"$name`" 1"
        if ($set.ok) {
            Add-Note $set.data.text
            $done++
        }
    }
    Send-Game "ui-click Close" | Out-Null
    # It fades out.
    Start-Sleep -Seconds 1
    $closed = (Send-Game "state").data.screen -ne "settings"
    if (-not $closed) { Add-Note "the settings window did not close" }

    $done -eq 2 -and $closed
}

# The run in parts of ten minutes, from the app's log: frames a second, the longest frame, stops of over half a second, which the
# app counts apart, the most memory and the heat level.
function Get-StressTable {
    $parts = [ordered] @{}
    $seconds = -1.0
    $memory = 0
    foreach ($text in Get-LastRun "stress" "newgame") {
        if ($text -match "^phone .*memory (\d+)[.\d]* MB") { $memory = [int] $Matches[1] }
        elseif ($text -match "console  > speed 1$") { $seconds = 0.0 }
        elseif ($seconds -ge 0 -and $text -match "^phone .*frames: ([\d.]+) ms each, ([\d.]+) ms at most.*heat (\w+)") {
            $each = [double]::Parse($Matches[1], [Globalization.CultureInfo]::InvariantCulture)
            $most = [double]::Parse($Matches[2], [Globalization.CultureInfo]::InvariantCulture)
            $key = [string] [Math]::Floor($seconds / 600)
            if (-not $parts.Contains($key)) { $parts[$key] = @{ Lines = 0; Sum = 0.0; Most = 0.0; Stops = 0; Gap = 0.0; Memory = 0; Heat = "" } }
            $part = $parts[$key]
            $part.Lines++
            $part.Sum += $each
            $part.Most = [Math]::Max($part.Most, $most)
            $part.Heat = $Matches[3]
            $seconds += 0.6 * $each
        }
        elseif ($parts.Count -gt 0 -and $text -match "^phone .*drawing again after ([\d.]+) s") {
            $gap = [double]::Parse($Matches[1], [Globalization.CultureInfo]::InvariantCulture)
            $parts[$parts.Count - 1].Stops++
            $parts[$parts.Count - 1].Gap = [Math]::Max($parts[$parts.Count - 1].Gap, $gap)
            $seconds += $gap
        }
        if ($seconds -ge 0 -and $parts.Count -gt 0) { $parts[$parts.Count - 1].Memory = [Math]::Max($parts[$parts.Count - 1].Memory, $memory) }
    }

    foreach ($key in $parts.Keys) {
        $part = $parts[$key]
        $stops = if ($part.Stops -gt 0) { "$($part.Stops) stops of up to $($part.Gap.ToString([Globalization.CultureInfo]::InvariantCulture)) s" } else { "no stop over 0.5 s" }
        $text = "     from minute {0}: {1:0.0} frames a second, longest frame {2:0} ms, {3}, memory {4} MB at most, heat {5}"
        [string]::Format([Globalization.CultureInfo]::InvariantCulture, $text, 10 * [int] $key, 1000 * $part.Lines / $part.Sum, $part.Most, $stops,
            $part.Memory, $part.Heat)
    }
}

#endregion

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
    $lines = foreach ($run in $ran) {
        "== $($run.Name)"
        Get-TemperatureLines $run.Name
        Get-LastRun $run.Name $run.Step | Where-Object { $_ -match "^phone .*(memory|collecting|battery|frames:)" }
    }
    $lines | Set-Content (Join-Path $folder "numbers.txt")
}

# Runs the steps, with their lines in the summary as they come. Whether none broke off. After a failed call to the phone the rest is left out.
function Invoke-Steps {
    $whole = $true
    for ($number = 0; $number -lt $Steps.Count; $number++) {
        $step = $Steps[$number]
        try {
            Invoke-Step $step | ForEach-Object { $summary.Add($_) }
        }
        catch {
            $whole = $false
            $summary.Add("FAIL ${step}: $($_.Exception.Message)")
            if (-not $phoneFailed -and -not $optionsOut) { continue }

            $rest = @($Steps | Select-Object -Skip ($number + 1))
            if ($rest) { $summary.Add("     left out: $($rest -join ', ')") }
            break
        }
    }
    $whole
}

New-Item -ItemType Directory -Force $folder, $scratch | Out-Null
try {
    Set-Awake $true
    $app = Find-App

    $mode = Invoke-Phone @("mounter", "query-developer-mode-status")
    if (($mode -join " ") -notmatch "true") {
        Write-Host "Turn on Developer Mode on the iPhone first: Settings > Privacy & Security > Developer Mode."
        exit 1
    }
    $mount = Invoke-Phone @("mounter", "auto-mount")
    Assert-Phone "Mounting Apple's developer image" $mount

    $summary = [Collections.Generic.List[string]]::new()
    Write-Host "Set Auto-Lock to Never on the phone (Settings > Display & Brightness): a locked phone can't start Meitou."
    $whole = Invoke-Steps
    # Now, in case something below fails, and again with the crash reports.
    $summary | Set-Content (Join-Path $folder "summary.txt")
    foreach ($log in "meitou-ios.log", "kenshi-files.log") { Copy-FromPhone $log $log | Out-Null }
    $summary.Add((Copy-CrashReports))
    Export-Numbers

    $summary | Set-Content (Join-Path $folder "summary.txt")
    $summary | ForEach-Object { Write-Host $_ }
    Write-Host "Everything is in $folder. Look at the pictures before you share them."
    if (-not $whole) { exit 1 }
}
catch {
    Write-Host $_.Exception.Message
    exit 1
}
finally {
    Set-Awake $false
    Remove-Item -Recurse -Force $scratch
}
