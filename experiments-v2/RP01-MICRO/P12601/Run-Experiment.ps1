# The only external entry of the training repeat of the panel of the saved state 04-07.
#
# One run of the orchestration. The arms go sequentially in the assigned order:
# R1-A, R1-B, R2-A, R2-B, OPT-A, OPT-B, LF-A, LF-B.
# Beyond the assigned arms: an untrained baseline point (zero training steps) and
# a fresh load of the saved state in a separate process. Both are separate
# accounting items, outside the ceiling assigned by the program.
#
# The build does not compile the tip of the branch: pinned ready assemblies
# of the boundary are connected by the paths of the hint. This is declared directly in the evidence of the run.

param(
    [string]$OutputRoot = ''
)

$ErrorActionPreference = 'Stop'
$node = Split-Path -Parent $MyInvocation.MyCommand.Path
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH

# The root of the result: either the assigned one or the first free attempt number.
if ($OutputRoot -eq '') {
    for ($i = 1; $i -le 99; $i++) {
        $candidate = "$node/results/attempt-{0:D4}" -f $i
        if (-not (Test-Path -LiteralPath $candidate)) { $OutputRoot = $candidate; break }
    }
}
if ($OutputRoot -eq '') { throw 'NO_FREE_RESULT_ROOT' }
if (Test-Path -LiteralPath $OutputRoot) { throw "RESULT_ROOT_EXISTS: $OutputRoot" }
New-Item -ItemType Directory -Force -Path $OutputRoot | Out-Null

$log = "$OutputRoot/cycle.log"
function Say([string]$m) {
    $line = "$(Get-Date -Format 'HH:mm:ss') $m"
    $line | Out-File -FilePath $log -Encoding utf8 -Append
    Write-Output $line
}
Say "result root = $OutputRoot"
Say "node = $node"

# The assigned order: the factor, the arm, the number of training steps.
$plan = @(
    @{F = 'R1';  Arm = 'A'; Updates = 2},
    @{F = 'R1';  Arm = 'B'; Updates = 2},
    @{F = 'R2';  Arm = 'A'; Updates = 2},
    @{F = 'R2';  Arm = 'B'; Updates = 2},
    @{F = 'OPT'; Arm = 'A'; Updates = 2},
    @{F = 'OPT'; Arm = 'B'; Updates = 2},
    @{F = 'LF';  Arm = 'A'; Updates = 1},
    @{F = 'LF';  Arm = 'B'; Updates = 1}
)

# ── Building all eight settings ───────────────────────────────────────────────
Say 'build 8 settings (4 factors x 2 arms)'
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
$buildSeconds = 0
foreach ($p in $plan) {
    $name = "$($p.F)-$($p.Arm)"
    $t0 = Get-Date
    & dotnet build "$node/hosts/$($p.F)/Runner.csproj" -c Release -nologo -p:Variant=$($p.Arm) `
        *> "$OutputRoot/build-$name.log"
    $code = $LASTEXITCODE
    $took = ((Get-Date) - $t0).TotalSeconds
    $buildSeconds += $took
    if ($code -ne 0) {
        Say "BUILD_BLOCKED $name exit=$code took=$([math]::Round($took,1))s"
        throw "P12601 build $name failed; no run. See build-$name.log"
    }
    Say "build ok $name took=$([math]::Round($took,1))s"
}
Say "build total = $([math]::Round($buildSeconds,1))s"

# ── The arms one at a time, sequentially ──────────────────────────────────────
$runSeconds = 0
foreach ($p in $plan) {
    $name = "$($p.F)-$($p.Arm)"
    $dir = "$OutputRoot/$name"
    Say "$name start (assigned updates = $($p.Updates))"
    $t0 = Get-Date
    & dotnet "$node/hosts/$($p.F)/bin/$($p.Arm)/Release/net9.0/N62Runner.dll" `
        --factor $($p.F) --arm $($p.Arm) $dir *> "$OutputRoot/$name.log"
    $code = $LASTEXITCODE
    $took = ((Get-Date) - $t0).TotalSeconds
    $runSeconds += $took
    if ($code -ne 0) {
        Say "ARM_FAILED $name exit=$code took=$([math]::Round($took,1))s"
        throw "P12601 $name failed; preserve evidence in $dir and $OutputRoot/$name.log"
    }
    Say "$name done took=$([math]::Round($took,1))s"
}

# ── The untrained baseline point: the third number of the stage memory-against-generalisation ──
Say 'untrained base point (zero updates) start'
$t0 = Get-Date
& dotnet "$node/hosts/LF/bin/A/Release/net9.0/N62Runner.dll" `
    --untrained-baseline "$OutputRoot/untrained-baseline.json" *> "$OutputRoot/untrained-baseline.log"
$code = $LASTEXITCODE
if ($code -ne 0) { Say "UNTRAINED_BASELINE_FAILED exit=$code"; throw 'P12601 untrained baseline failed; preserve evidence.' }
Say "untrained base point done took=$([math]::Round(((Get-Date) - $t0).TotalSeconds,1))s"

# ── A fresh load of the saved state in a SEPARATE process ─────────────────────
# The reader trains nothing; the process numbers must differ.
foreach ($pair in @(@{F = 'R1'; Arm = 'B'; Kind = 'dt'}, @{F = 'LF'; Arm = 'B'; Kind = 'lf'})) {
    $armDir = "$OutputRoot/$($pair.F)-$($pair.Arm)"
    $ckptDir = "$armDir/checkpoints"
    if (-not (Test-Path -LiteralPath $ckptDir)) { Say "RESTORE_SKIPPED_NO_CHECKPOINT_DIR $($pair.F)-$($pair.Arm)"; continue }
    $ckpt = Get-ChildItem -LiteralPath $ckptDir -Filter 'dpo_policy_step_*.bin' |
        Sort-Object Name | Select-Object -Last 1
    if ($null -eq $ckpt) { Say "RESTORE_SKIPPED_NO_POLICY_CHECKPOINT $($pair.F)-$($pair.Arm)"; continue }
    $out = "$OutputRoot/restore-$($pair.F)-$($pair.Arm).json"
    Say "fresh load in separate process from $($ckpt.Name) ($($pair.F)-$($pair.Arm))"
    & dotnet "$node/hosts/$($pair.F)/bin/$($pair.Arm)/Release/net9.0/N62Runner.dll" `
        --verify-restore $ckpt.FullName $($pair.Kind) $out *> "$OutputRoot/restore-$($pair.F)-$($pair.Arm).log"
    $code = $LASTEXITCODE
    if ($code -ne 0) { Say "RESTORE_FAILED $($pair.F)-$($pair.Arm) exit=$code"; throw 'P12601 restore verification failed; preserve evidence.' }
    Say "fresh load done $($pair.F)-$($pair.Arm)"
}

# ── The summary of the run from the REAL listing of the directory ─────────────
$produced = Get-ChildItem -LiteralPath $OutputRoot -Recurse -File |
    ForEach-Object { $_.FullName.Replace((Resolve-Path -LiteralPath $OutputRoot).Path, '').Replace('\', '/').TrimStart('/') } |
    Sort-Object
$summary = [ordered]@{
    experiment             = 'SAVED-STATE-PANEL-LEARNED-02'
    queue_row              = 126
    node                   = $node.Replace('\', '/')
    result_root            = $OutputRoot.Replace('\', '/')
    utc                    = (Get-Date).ToUniversalTime().ToString('o')
    arms_planned           = $plan.Count
    assigned_updates_total = ($plan | Measure-Object -Property Updates -Sum).Sum
    build_seconds          = [math]::Round($buildSeconds, 1)
    run_seconds            = [math]::Round($runSeconds, 1)
    build_boundary         = 'pinned prebuilt boundary assemblies via HintPath; branch tip was not compiled'
    files_produced         = $produced
}
$summary | ConvertTo-Json -Depth 6 | Out-File -FilePath "$OutputRoot/run-summary.json" -Encoding utf8
Say "P12601_DONE arms=$($plan.Count) updates=$(($plan | Measure-Object -Property Updates -Sum).Sum)"
