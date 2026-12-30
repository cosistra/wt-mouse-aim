<#
Unattended harness batch: boot the game into WTM-Range, fly -Queue, quit, then index and archive.

    ./harness/autorun.ps1 -Queue "oblique-6-c"                  # one fleet
    ./harness/autorun.ps1 -Queue "a;b,c" -TimeoutMin 90         # ScenarioBatchQueue syntax
    ./harness/autorun.ps1 -Queue "oblique-6-c" -TimeScale 2     # game clock 2x (WTM_TIMESCALE)
    ./harness/autorun.ps1 -SelfTest                             # the player's side: mouse, brake key, reticle, turrets (SelfTest.cs)

-SelfTest uses made-up mouse and button input. Its window sits off the screen and never takes the focus or the pointer, so it can run
while you work. Screenshots go to %TEMP%\wtm-selftest; exit 0 means every check passed.

It deploys the HARNESS DLL for the run and puts the DLL that was there back afterwards. The queue
reaches the mod through the WTM_AUTORUN env var, never through the cfg file
(TestDrone.AutorunInit). Exit code 0 means it flew AND indexed captures; anything else is 1. The
summary is printed and also saved beside the archived captures.
#>
param(
    [string]$Queue,
    [switch]$SelfTest,
    [string]$Takeoff,        # with -SelfTest: only take off from a runway, "VTOLTrainer1:0.3:45:8;..." = jsonKey:fuel share:rotate m/s:climb deg. Writes takeoff.csv
    [switch]$Shots,          # with -SelfTest: only take the pictures for the mod's pages, in full resolution
    [int]$TimeoutMin = 120,
    [ValidateRange(1, 8)][double]$TimeScale = 1,
    [switch]$NoBuild
)
$ErrorActionPreference = 'Stop'
if ([bool]$Queue -eq [bool]$SelfTest) { throw 'give either -Queue or -SelfTest' }
if ($Shots -and -not $SelfTest) { throw '-Shots needs -SelfTest' }
if ($SelfTest -and -not $PSBoundParameters.ContainsKey('TimeoutMin')) { $TimeoutMin = 6 }
$repo = Split-Path -Parent $PSScriptRoot
$game = ((& "$repo\build\locate-game.ps1") -split '\|')[0]
$bep  = Join-Path $game 'BepInEx'
$dll  = Join-Path $bep 'plugins\WTMouseAim\NuclearOption-MouseAim.dll'
$log  = Join-Path $bep 'LogOutput.log'
$done = Join-Path $bep 'wtm-autorun.done'
$ll   = Join-Path $env:USERPROFILE 'AppData\LocalLow\Shockfront\NuclearOption'
function Py { python @args; if ($LASTEXITCODE) { throw "python $($args[0]) failed ($LASTEXITCODE)" } }
# Keep the machine awake (the display too: with Modern Standby the PC sleeps when it goes off, R227) for as long as THIS process lives: an unattended batch
# must not sleep mid-capture. Process-scoped on purpose: unlike powercfg, it ends with the script
# even when the script is killed. ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED.
Add-Type -Namespace Wtm -Name Power -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint f);'
[void][Wtm.Power]::SetThreadExecutionState([uint32]2147483651)

if (Get-Process NuclearOption -ErrorAction SilentlyContinue) {
    throw 'Nuclear Option is running. Close it first: this script only ever stops a game it started.'
}

# --- preflight: only the queued cards (the full grid carries known baseline failures) ---------
$names = $Queue -split '[;,]' | ForEach-Object { $_.Trim() } | Where-Object { $_ } | Select-Object -Unique
$files = @(foreach ($n in $names) {
    $f = Join-Path $repo "cards\$n.json"
    if (Test-Path $f) { $f } else { Write-Warning "card '$n' is not in cards/ (built-in?): not preflighted" }
})
# check-card predicts each card's capture count; the run must deliver it (a fleet whose every lane
# was refused also ends "cleanly"). Unknown (0) when a queued card is a built-in.
$expect = 0
if ($files) {
    $cc = python "$repo\debugtests\check-card.py" @files 2>&1 | Out-String
    Write-Host $cc
    if ($LASTEXITCODE) { throw 'check-card failed' }
    if ($files.Count -eq $names.Count) {
        $expect = ([regex]'(\d+) captures').Matches($cc) | ForEach-Object { [int]$_.Groups[1].Value } | Measure-Object -Sum | ForEach-Object Sum
    }
}
Py "$repo\debugtests\check-mission.py" "$repo\harness\WTM-Range\WTM-Range.json"

# --- install: harness DLL (old one backed up), cards, mission ----------------------------------
$backup = Join-Path $env:TEMP 'wtm-autorun-dll.bak'
# Only a PUBLIC DLL is ever backed up: a killed run skips `finally`, and backing up the harness DLL
# it left behind would "restore" the harness into the install for good.
if (-not (Select-String -Path $dll -Pattern 'TestDrone' -SimpleMatch -Quiet)) { Copy-Item $dll $backup -Force }
elseif (-not (Test-Path $backup)) { throw "the installed DLL is a harness build and $backup is missing: deploy the public DLL first" }
if ($NoBuild) {
    # The local build hook and a plain `dotnet build` both write the PUBLIC DLL here: flying that
    # would boot, find no harness and deliver zero captures after a full wait.
    if (-not (Select-String -Path "$repo\bin\Release\NuclearOption-MouseAim.dll" -Pattern 'TestDrone' -SimpleMatch -Quiet)) {
        throw '-NoBuild, but bin\Release holds a PUBLIC build: drop -NoBuild or build with -p:Harness=true'
    }
} else {
    $dotnet = 'dotnet'
    if (-not (& dotnet --list-sdks 2>$null)) { $dotnet = Join-Path $HOME '.dotnet\dotnet.exe' }
    & $dotnet build "$repo\NuclearOption-MouseAim.csproj" -c Release -p:Harness=true | Out-Host
    if ($LASTEXITCODE) { throw 'harness build failed' }
}
$cardDir = Join-Path $bep 'config\wtmouseaim-cards'
New-Item -ItemType Directory -Force $cardDir, "$ll\Missions\WTM-Range" | Out-Null
Copy-Item "$repo\cards\*.json" $cardDir -Force
# Cards the repo no longer has go from the game folder too (deleted ones by name from git, and players' samples that expired). Others are not ours.
$old = @(git -C $repo log --diff-filter=D --name-only --format= -- 'cards/*.json' | Split-Path -Leaf) + @(Get-ChildItem $cardDir -Filter 'player-*.json' | ForEach-Object Name)
$old | Sort-Object -Unique | Where-Object { -not (Test-Path "$repo\cards\$_") -and (Test-Path "$cardDir\$_") } | ForEach-Object { Remove-Item "$cardDir\$_" }
Copy-Item "$repo\harness\WTM-Range\WTM-Range.json" "$ll\Missions\WTM-Range\" -Force

# The run counter lives in <game> and restarts at 1 on a fresh BepInEx (it did for NO 0.35), so a
# new batch would land in the corpus under an OLD tag. Keep it past the highest tag captures.db holds.
$runFile = Join-Path $bep 'mouseaim-run.txt'
$maxRun = [int](python "$repo\debugtests\index-captures.py" --query "SELECT max(CAST(substr(run_tag,2) AS INT)) FROM captures" --format csv | Select-Object -Last 1)
$cur = 0; if (Test-Path $runFile) { [void][int]::TryParse((Get-Content $runFile -Raw).Trim(), [ref]$cur) }
if ($cur -lt $maxRun) { Set-Content $runFile $maxRun -NoNewline; Write-Host "[autorun] run counter $cur -> $maxRun (corpus max)" }

# Leave no trace for the player: Unity saves the window size it was launched with, so every batch left the
# next hand flight at 640x360 windowed. The player's own values are kept in a file (a killed run skips
# `finally`), never taken from a run's leftovers; with none saved they are removed, which is the game's
# default: native resolution, fullscreen. Sound is muted inside the game (TestDrone.AutorunInit), and
# Windows' per-app volume is left alone because Windows would remember it.
$prefs  = 'HKCU:\Software\Shockfront\NuclearOption'
$scrBak = Join-Path $env:TEMP 'wtm-autorun-screen.json'
$scrRx  = '^Screenmanager (Resolution (Width|Height|Use Native|Window Width|Window Height)|Fullscreen mode|Window Position [XY])_h\d+$'
function Get-ScreenPrefs {
    $h = @{}; $k = Get-Item $prefs -ErrorAction SilentlyContinue
    if ($k) { foreach ($n in $k.GetValueNames()) { if ($n -match $scrRx) { $h[$n] = $k.GetValue($n) } } }
    $h
}
function Restore-ScreenPrefs {
    if (-not (Test-Path $prefs)) { return }
    foreach ($n in (Get-ScreenPrefs).Keys) { Remove-ItemProperty $prefs -Name $n }
    if (Test-Path $scrBak) {
        $o = Get-Content $scrBak -Raw | ConvertFrom-Json
        foreach ($q in $o.PSObject.Properties) { Set-ItemProperty $prefs -Name $q.Name -Value ([int]$q.Value) -Type DWord }
    }
}
$scr = Get-ScreenPrefs
$ours = ($scr.Keys | Where-Object { $_ -match 'Resolution Width_h' -and $scr[$_] -in 640, 1936 }) -and ($scr.Keys | Where-Object { $_ -match 'Resolution Height_h' -and $scr[$_] -in 360, 1089 })
if (-not $ours) { if ($scr.Count) { $scr | ConvertTo-Json | Set-Content $scrBak } else { Remove-Item $scrBak -ErrorAction SilentlyContinue } }
Add-Type -Namespace Wtm -Name Win -MemberDefinition '[DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr h, int cmd); [DllImport("user32.dll")] public static extern bool IsIconic(System.IntPtr h); [DllImport("user32.dll")] public static extern bool SetWindowPos(System.IntPtr h, System.IntPtr after, int x, int y, int w, int t, uint flags);'

$status = 'no done-file'
$launched = Get-Date
try {
    Copy-Item "$repo\bin\Release\NuclearOption-MouseAim.dll" $dll -Force
    Remove-Item $done -ErrorAction SilentlyContinue

    # --- fly. -closeafter is the game's own hard cap; the outer wait is the backstop ------------
    if ($SelfTest) {
        $env:WTM_SELFTEST = Join-Path $env:TEMP 'wtm-selftest'
        New-Item -ItemType Directory -Force $env:WTM_SELFTEST | Out-Null
        if ($Shots) { $env:WTM_SHOTS = '1' }
        if ($Takeoff) { $env:WTM_TAKEOFF = $Takeoff }
    } else { $env:WTM_AUTORUN = $Queue }
    $env:WTM_TIMESCALE = "$TimeScale"
    $argv = '-autoHost', '-mission', 'WTM-Range', '-state', 'SinglePlayer', '-socket', 'Offline',
            '-limitframerate', '60', '-closeafter', "$($TimeoutMin * 60)",
            '-screen-fullscreen', '0', '-screen-width', $(if ($Shots) { '1936' } else { '640' }), '-screen-height', $(if ($Shots) { '1089' } else { '360' })   # 1936x1089: 16:9, and nobody's own setting
    $p = Start-Process (Join-Path $game 'NuclearOption.exe') -ArgumentList $argv -WorkingDirectory $game -WindowStyle Minimized -PassThru
    Write-Host "[autorun] game pid $($p.Id), queue '$Queue', timeScale $TimeScale, cap $TimeoutMin min"
    # Keep its window minimised, without taking the focus (7); the taskbar button stays, so a run can be seen.
    $until = (Get-Date).AddMinutes($TimeoutMin + 5)
    while (-not $p.WaitForExit(500) -and (Get-Date) -lt $until) {
        $p.Refresh()
        if ($SelfTest) {
            # A minimised window renders nothing, and the checks measure the picture: show it without activating (4), off the screen and at the bottom (NOSIZE | NOACTIVATE).
            if ($p.MainWindowHandle -ne [IntPtr]::Zero) {
                if ([Wtm.Win]::IsIconic($p.MainWindowHandle)) { [void][Wtm.Win]::ShowWindow($p.MainWindowHandle, 4) }
                [void][Wtm.Win]::SetWindowPos($p.MainWindowHandle, [IntPtr]1, -20000, 0, 0, 0, 0x11)
            }
        }
        elseif ($p.MainWindowHandle -ne [IntPtr]::Zero -and -not [Wtm.Win]::IsIconic($p.MainWindowHandle)) { [void][Wtm.Win]::ShowWindow($p.MainWindowHandle, 7) }
    }
    if (-not $p.HasExited) {
        Stop-Process -Id $p.Id -Force
        [void]$p.WaitForExit(30000)   # Stop-Process returns before the process is gone; `finally` checks it
        $status = 'TIMEOUT: killed'
    }
    Start-Sleep 3     # let the log writer release the file
    if (Test-Path $done) { $status = (Get-Content $done)[0] }
}
finally {
    Remove-Item Env:WTM_AUTORUN, Env:WTM_TIMESCALE, Env:WTM_SELFTEST, Env:WTM_SHOTS, Env:WTM_TAKEOFF -ErrorAction SilentlyContinue
    if (-not $p -or -not (Get-Process -Id $p.Id -ErrorAction SilentlyContinue)) { Copy-Item $backup $dll -Force; Restore-ScreenPrefs }
}

if ($SelfTest) {
    if (Test-Path $done) { Get-Content $done | Select-Object -Skip 4 | Write-Host }
    Write-Host "[selftest] $status, screenshots in $(Join-Path $env:TEMP 'wtm-selftest')"
    if ($status -eq 'ok') { exit 0 } else { exit 1 }
}

# --- collect: index + archive before the next launch overwrites LogOutput.log -----------------
# A game that died before logging leaves the PREVIOUS session's log: indexing that would re-file an
# old run under this one. So the run tag comes from the done-file (line 3), else from a log written
# after the launch, else there is no run.
$text  = if ((Get-Item $log).LastWriteTime -gt $launched) { Get-Content $log -Raw } else { '' }
$run   = if (Test-Path $done) { (Get-Content $done)[2] } else { ([regex]'\[session\] run (R\d+)').Match($text).Groups[1].Value }
$cards = ([regex]'\[card\] \d+ card\(s\) bound \([^)]*\)').Match($text).Value
$exc   = ([regex]'Exception').Matches($text).Count
$suite = ([regex]'\[card\] suite ended[^\r\n]*').Matches($text) | ForEach-Object Value
$n = 0
if ($run) {
    python "$repo\debugtests\index-captures.py" $bep --cards "$repo\cards" | Out-Host
    $n = [int](python "$repo\debugtests\index-captures.py" --query "SELECT count(*) FROM captures WHERE run_tag='$run'" --format csv | Select-Object -Last 1)
}
$summary = @(
    "autorun $run  status: $status  captures: $n of $(if ($expect) { $expect } else { '?' })  exceptions in log: $exc",
    "queue: $Queue", $cards) + $suite
if ($n -gt 0) {
    python "$repo\debugtests\index-captures.py" --with-rows $run | Out-Host
    python "$repo\debugtests\index-captures.py" $bep --archive "$repo\debugtests\archive" --run $run | Out-Host
    $out = Get-ChildItem "$repo\debugtests\archive" -Directory -Filter "$run-*" | Sort-Object LastWriteTime | Select-Object -Last 1
    Copy-Item $log (Join-Path $out.FullName "LogOutput-$run.log") -Force
    if (Test-Path "$ll\Player.log") { Copy-Item "$ll\Player.log" (Join-Path $out.FullName "Player-$run.log") -Force }
    $summary += python "$repo\debugtests\index-captures.py" --check $run | Out-String
    if ($LASTEXITCODE -ne 0) {
        $status = 'flagged'; $summary[0] = $summary[0] -replace 'status: ok', 'status: flagged'
        $summary += "autorun ${run}: --check flagged this batch (clock or lanes), exit 1"
    }
    $summary | Set-Content (Join-Path $out.FullName 'autorun-summary.txt')
}
$summary | Write-Host
if ($status -eq 'ok' -and $n -gt 0 -and $n -ge $expect) { exit 0 } else { exit 1 }
