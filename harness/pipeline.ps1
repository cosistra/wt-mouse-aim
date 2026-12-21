# The pipeline runner: flies the APPROVED batches in pipeline/queue.json, one at a time, lowest
# `rank` first, each through autorun.ps1. No LLM: it only moves statuses (running -> done | flagged
# | failed | invalid) and records run tag + HEAD. Analysis is the analyst agent's job. Protocol:
# pipeline/README.md.
#   pwsh -NoProfile -File harness/pipeline.ps1
param(
    [string]$Queue = (Join-Path (Split-Path -Parent $PSScriptRoot) 'pipeline\queue.json'),
    [int]$MaxBatches = 50
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
# Stay awake between batches too (autorun holds its own request while a batch flies). Process-scoped.
Add-Type -Namespace Wtm -Name Power -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint f);'
[void][Wtm.Power]::SetThreadExecutionState([uint32]2147483649)

function Read-Queue { Get-Content $Queue -Raw | ConvertFrom-Json }
function Set-Batch([string]$id, [hashtable]$f) {
    # Re-read right before writing: the agents edit other rows while a batch flies.
    # ponytail: read-modify-write with no lock; an agent write landing in the same instant is lost.
    # Add a lock file if that is ever seen.
    $q = Read-Queue
    $b = $q.batches | Where-Object id -eq $id
    foreach ($k in $f.Keys) { $b | Add-Member -NotePropertyName $k -NotePropertyValue $f[$k] -Force }
    $q | ConvertTo-Json -Depth 20 | Set-Content $Queue -Encoding utf8NoBOM
}
function Test-Batch($b) {
    $dirty = git -C $repo status --porcelain -- '*.cs' cards harness
    if ($dirty) { return "uncommitted changes in code, cards or harness ($($dirty -join '; ')): autorun builds the working tree, so the run would not be reproducible from HEAD" }
    if (-not $b.pass -or -not $b.control) { return 'no pre-registered pass or control' }
    foreach ($c in $b.queue -split ';') {
        $f = Join-Path $repo "cards\$c.json"
        if (-not (Test-Path $f)) { continue }   # a built-in card lives in ScenarioPlayer.cs
        $out = python "$repo\debugtests\check-card.py" $f 2>&1 | Out-String
        if ($LASTEXITCODE) { return "check-card failed on $c" }
        $m = [regex]::Match($out, '(\d+) lane\(s\)')
        if ($m.Success -and [int]$m.Groups[1].Value -gt 10 -and $b.timeScale -gt 2) {
            return "$c flies $($m.Groups[1].Value) lanes at once; more than 10 is certified only at 2x or below (R53)"
        }
    }
    ''
}

if ((Read-Queue).batches | Where-Object status -eq 'running') {
    throw 'queue.json already has a running batch. If no runner is alive, set that row back to approved (or to failed) first.'
}
$bad = 0; $n = 0
while ($n -lt $MaxBatches) {
    $b = (Read-Queue).batches | Where-Object status -eq 'approved' |
         Sort-Object { if ($null -ne $_.rank) { [int]$_.rank } else { 999 } } | Select-Object -First 1
    if (-not $b) { Write-Host 'pipeline: nothing approved, done.'; break }
    $why = Test-Batch $b
    if ($why) { Set-Batch $b.id @{ status = 'invalid'; verdict = "runner preflight: $why" }; Write-Host "pipeline: $($b.id) invalid: $why"; continue }
    while (Get-Process NuclearOption -ErrorAction SilentlyContinue) {
        Write-Host 'pipeline: the game is running (never killed by this script); waiting 2 min'; Start-Sleep 120
    }
    $t0 = Get-Date
    Set-Batch $b.id @{ status = 'running'; head = (git -C $repo rev-parse --short HEAD); startedUtc = $t0.ToUniversalTime().ToString('o') }
    Write-Host "pipeline: $($b.id) -> autorun -Queue '$($b.queue)' -TimeScale $($b.timeScale)"
    pwsh -NoProfile -File "$PSScriptRoot\autorun.ps1" -Queue $b.queue -TimeScale $b.timeScale | Out-Host
    $code = $LASTEXITCODE
    # The archive's own summary, not the console: its first line names the run and the status.
    $sum = Get-ChildItem "$repo\debugtests\archive" -Directory | Where-Object LastWriteTime -gt $t0 |
           ForEach-Object { Join-Path $_.FullName 'autorun-summary.txt' } | Where-Object { Test-Path $_ } |
           Sort-Object { (Get-Item $_).LastWriteTime } | Select-Object -Last 1
    $run = if ($sum) { [regex]::Match((Get-Content $sum -TotalCount 1), 'autorun (R\d+)').Groups[1].Value } else { '' }
    $st  = if (-not $run) { 'failed' } elseif ($code -eq 0) { 'done' } else { 'flagged' }
    Set-Batch $b.id @{ status = $st; run = $run; finishedUtc = (Get-Date).ToUniversalTime().ToString('o')
                       summary = if ($sum) { [IO.Path]::GetRelativePath($repo, $sum) } else { $null } }
    Write-Host "pipeline: $($b.id) $st $run"
    $n++
    if ($st -eq 'done') { $bad = 0 } elseif (++$bad -ge 2) { Write-Host 'pipeline: two non-ok batches in a row, stopping.'; exit 1 }
}
exit 0
