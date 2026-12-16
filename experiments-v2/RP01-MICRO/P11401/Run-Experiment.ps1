# Experiment one hundred and fourteen: "A zero pair weight really excludes the contribution".
# Passport: cards/P114-zero-weight-pair.md, section P114-PRIMARY-01, subcase
# P114.2, the check profile D01.
#
# The order assigned by the passport: first check the existing terminal
# receipt, so as not to reissue an attempt already paid for; then build its
# own owner in release mode; then execute exactly this limited program
# of three arms; then return the terminal exit code.
#
# The claim of the attempt is created by the program itself in the mode "only if the file does not exist"
# BEFORE the build and before any training: this is early protection from a repeated launch.

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$Host114 = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11401'
$Result = "$Host114/results/attempt-0001"
$BuildLog = "$Result/build-1.stdout.log"
$RunLog = "$Result/runtime.stdout.log"

New-Item -ItemType Directory -Force -Path $Result | Out-Null

# All text evidence must be ready for publication from the first write:
# an encoding without a byte order mark, a line feed as a single character, without
# trailing spaces. The shell writes a carriage return by default, and the check
# of whitespace in differences fails on this, so every file written here
# is brought to the needed form right after the write.
function Write-EvidenceText {
    param([string]$Path, [string[]]$Lines)
    $text = (($Lines | ForEach-Object { $_.TrimEnd() }) -join "`n") + "`n"
    [System.IO.File]::WriteAllText($Path, $text, (New-Object System.Text.UTF8Encoding($false)))
}

function Repair-EvidenceText {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return }
    $raw = [System.IO.File]::ReadAllText($Path)
    $lines = $raw -split "`r`n|`r|`n" | ForEach-Object { $_.TrimEnd() }
    $text = ($lines -join "`n").TrimEnd("`n") + "`n"
    [System.IO.File]::WriteAllText($Path, $text, (New-Object System.Text.UTF8Encoding($false)))
}

# 1. An existing terminal receipt means that the attempt is already paid for.
if (Test-Path -LiteralPath "$Result/exit.json") {
    Write-Host 'P11401_TERMINAL_RECEIPT_EXISTS: терминальная расписка этой попытки уже есть; повторный запуск не выполняется.'
    Get-Content -LiteralPath "$Result/exit.json" -Raw | Write-Host
    exit 4
}

# 2. The build of the experiment owner in release mode. The limit of the passport is six hundred seconds.
$buildStart = Get-Date
& dotnet build "$Host114/Experiment.csproj" -c Release --nologo 2>&1 |
    Tee-Object -FilePath $BuildLog
$buildCode = $LASTEXITCODE
$buildSeconds = ((Get-Date) - $buildStart).TotalSeconds

Repair-EvidenceText -Path $BuildLog

if ($buildCode -ne 0) {
    Write-Host "P11401_BUILD_FAILED: сборка вернула код $buildCode за $([math]::Round($buildSeconds,1)) секунд."
    Write-EvidenceText -Path "$Result/build-1.receipt.json" -Lines (@{
        stage = 'build'
        exit_code = $buildCode
        seconds = $buildSeconds
        log = 'build-1.stdout.log'
    } | ConvertTo-Json)
    exit $buildCode
}

Write-EvidenceText -Path "$Result/build-1.receipt.json" -Lines (@{
    stage = 'build'
    exit_code = 0
    seconds = $buildSeconds
    log = 'build-1.stdout.log'
    deadline_seconds = 600
    within_deadline = ($buildSeconds -le 600)
} | ConvertTo-Json)

# 3. One sequential launch of the built owner. The limit of the passport for
#    the execution time is one thousand two hundred seconds.
$runStart = Get-Date
& dotnet "$Host114/bin/Release/net9.0/P11401Experiment.dll" 2>&1 |
    Tee-Object -FilePath $RunLog
$runCode = $LASTEXITCODE
$runSeconds = ((Get-Date) - $runStart).TotalSeconds

Repair-EvidenceText -Path $RunLog

Write-EvidenceText -Path "$Result/run-1.receipt.json" -Lines (@{
    stage = 'runtime'
    exit_code = $runCode
    seconds = $runSeconds
    log = 'runtime.stdout.log'
    deadline_seconds = 1200
    within_deadline = ($runSeconds -le 1200)
} | ConvertTo-Json)

Write-Host "P11401 завершён кодом $runCode за $([math]::Round($runSeconds,1)) секунд; сборка $([math]::Round($buildSeconds,1)) секунд."
exit $runCode
