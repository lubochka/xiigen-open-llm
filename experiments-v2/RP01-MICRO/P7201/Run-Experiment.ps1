# Launching experiment P72-PRIMARY-01 ("the project condition in the memory of transitions"),
# subcase P72.1, the check profile D08, the data set SEQ-CODE.
#
# One sequential run. The product code does not change, Git is not used.
# The order of the steps: a check of an already existing attempt -> an exclusive claim ->
# a Release build with a log -> one run with a log -> the log of the steps.
# The limits by contract 34: the build no longer than 600 s, the run no longer than 900 s,
# all together no longer than 1800 s. Reaching a limit is an honest partial result.

$ErrorActionPreference = 'Continue'
Set-StrictMode -Off

# The directory of the experiment host is the directory of the script itself.
$H = $PSScriptRoot
# The directory of the readings of the assigned attempt.
$R = Join-Path $H 'results\attempt-0001'
# The root of the repository: three levels up from the host.
$Repo = (Resolve-Path (Join-Path $H '..\..\..')).Path
# The passport of the experiment.
$Card = Join-Path $Repo 'docs\plans\replanning-possible-diffs\experimets\cards\P72-project-conditioning.md'
# The original mechanism from which two private methods are copied verbatim.
$Origin = Join-Path $Repo '35.ExperimentsV2\Experiments\E28ProjectAdaptor.cs'
# The host's own source: the program itself compares its copies with the source.
$Self = Join-Path $H 'Program.cs'
# The file of the exclusive claim: a second attempt is not launched silently.
$Claim = Join-Path $H 'execution.claim'

$totalWatch = [System.Diagnostics.Stopwatch]::StartNew()
$journal = @()

# Adds a step to the log and prints it in human language.
function Add-Step {
    param([string]$Name, [int]$Code, [string]$Note = '')
    $script:journal += [pscustomobject]@{
        шаг              = $Name
        код_возврата     = $Code
        примечание       = $Note
        время_utc        = (Get-Date).ToUniversalTime().ToString('o')
        секунд_от_начала = [math]::Round($script:totalWatch.Elapsed.TotalSeconds, 3)
    }
    Write-Host ("[шаг] {0} -> код возврата {1} {2}" -f $Name, $Code, $Note)
}

# The fingerprint of the bytes of a file; the absence of a file is recorded in words.
function Get-Sha256 {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return 'ФАЙЛ ОТСУТСТВУЕТ' }
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

# A time-limited launch that saves the output into one log.
function Invoke-Bounded {
    param([string]$Exe, [string[]]$Arguments, [string]$LogPath, [int]$TimeoutSec)
    $outTmp = "$LogPath.out.tmp"
    $errTmp = "$LogPath.err.tmp"
    $p = Start-Process -FilePath $Exe -ArgumentList $Arguments -NoNewWindow -PassThru `
        -RedirectStandardOutput $outTmp -RedirectStandardError $errTmp -WorkingDirectory $H
    $exited = $p.WaitForExit($TimeoutSec * 1000)
    if (-not $exited) {
        try { $p.Kill($true) } catch { }
        $code = 124
    } else {
        $p.WaitForExit()
        $code = $p.ExitCode
    }
    $lines = @("--- команда: $Exe $($Arguments -join ' ') ---")
    if (Test-Path -LiteralPath $outTmp) { $lines += Get-Content -LiteralPath $outTmp -Encoding utf8 }
    if (Test-Path -LiteralPath $errTmp) {
        $e = Get-Content -LiteralPath $errTmp -Encoding utf8
        if ($e) { $lines += '--- поток ошибок ---'; $lines += $e }
    }
    $lines += "--- код возврата: $code; секунд: $([math]::Round($script:totalWatch.Elapsed.TotalSeconds,3)) ---"
    Set-Content -LiteralPath $LogPath -Value $lines -Encoding utf8
    Remove-Item -LiteralPath $outTmp -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $errTmp -Force -ErrorAction SilentlyContinue
    return $code
}

Write-Host 'Опыт P72-PRIMARY-01, подслучай P72.1, профиль D08, набор SEQ-CODE.'
Write-Host "Хост: $H"
Write-Host "Показания: $R"

# --- Step 1. An already existing attempt is not overwritten. ----------------
if (Test-Path -LiteralPath (Join-Path $R 'status.json')) {
    Write-Host 'НАЙДЕНА УЖЕ ВЫПОЛНЕННАЯ ПОПЫТКА. Её содержимое не перезаписывается.'
    Get-Content -LiteralPath (Join-Path $R 'status.json') -Raw | Write-Host
    Add-Step -Name 'проверка существующей попытки' -Code 3 -Note 'status.json уже есть; прогон не выполняется'
    exit 3
}
New-Item -ItemType Directory -Force -Path $R | Out-Null
Add-Step -Name 'каталог показаний готов' -Code 0 -Note $R

# --- Step 2. The exclusive claim before the first call of the mechanism. ----
try {
    $fs = [System.IO.File]::Open($Claim, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes(
        "P72-PRIMARY-01 / P72.1 / D08 / SEQ-CODE`nначало_utc=$((Get-Date).ToUniversalTime().ToString('o'))`nPID=$PID`nпоказания=$R`n")
    $fs.Write($bytes, 0, $bytes.Length)
    $fs.Dispose()
    Add-Step -Name 'исключительная заявка создана' -Code 0 -Note $Claim
} catch {
    Write-Host "ЗАЯВКА УЖЕ ЗАНЯТА: $Claim. Второй прогон не запускается."
    Add-Step -Name 'исключительная заявка' -Code 4 -Note $_.Exception.Message
    exit 4
}

# --- Step 3. The fingerprints of the inputs before the build. ---------------
$shaCardBefore = Get-Sha256 $Card
$shaOrigin = Get-Sha256 $Origin
$shaSelf = Get-Sha256 $Self
Write-Host "Отпечаток паспорта: $shaCardBefore"
Write-Host "Отпечаток исходного механизма: $shaOrigin"
Write-Host "Отпечаток исходника хоста: $shaSelf"
Add-Step -Name 'отпечатки входов записаны' -Code 0

# --- Step 4. The Release build. ---------------------------------------------
$buildLog = Join-Path $R 'build.log'
$buildCode = Invoke-Bounded -Exe 'dotnet' -Arguments @(
    'build', (Join-Path $H 'Experiment.csproj'), '-c', 'Release', '--nologo'
) -LogPath $buildLog -TimeoutSec 600
Add-Step -Name 'сборка Release' -Code $buildCode -Note $buildLog
if ($buildCode -ne 0) {
    Write-Host "СБОРКА НЕ ПРОШЛА, код возврата $buildCode. Прогон не выполняется."
    $journal | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $R 'journal.json') -Encoding utf8
    exit $buildCode
}

# --- Step 5. One run of the built assembly. ---------------------------------
$dll = Join-Path $H 'bin\Release\net9.0\P7201.dll'
if (-not (Test-Path -LiteralPath $dll)) {
    Write-Host "СБОРКА НЕ НАЙДЕНА: $dll"
    Add-Step -Name 'поиск сборки' -Code 5 -Note $dll
    $journal | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $R 'journal.json') -Encoding utf8
    exit 5
}
$runLog = Join-Path $R 'run.log'
$runCode = Invoke-Bounded -Exe 'dotnet' -Arguments @($dll, $R, $Card, $Origin, $Self) `
    -LogPath $runLog -TimeoutSec 900
Add-Step -Name 'прогон опыта' -Code $runCode -Note $runLog

# --- Step 6. The log of the steps and the return code of the run. -----------
$shaCardAfter = Get-Sha256 $Card
$summary = [pscustomobject]@{
    опыт                   = 'P72-PRIMARY-01 / P72.1 / D08 / SEQ-CODE'
    host                   = $H
    показания              = $R
    снимок_паспорта        = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
    паспорт_sha256_до      = $shaCardBefore
    паспорт_sha256_после   = $shaCardAfter
    паспорт_не_менялся     = ($shaCardBefore -eq $shaCardAfter)
    исходник_механизма_sha256 = $shaOrigin
    исходник_хоста_sha256  = $shaSelf
    код_возврата_сборки    = $buildCode
    код_возврата_прогона   = $runCode
    всего_секунд           = [math]::Round($totalWatch.Elapsed.TotalSeconds, 3)
    git_команды            = 'нет'
    шаги                   = $journal
}
$summary | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $R 'journal.json') -Encoding utf8
Write-Host "Журнал шагов: $(Join-Path $R 'journal.json')"
Write-Host "Код возврата прогона: $runCode"
exit $runCode
