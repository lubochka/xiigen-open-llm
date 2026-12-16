$ErrorActionPreference = 'Stop'
$SourceCore = 'C:/Projects/llm_mvp_core'
$Core = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AST01'
$Planning = 'C:/Users/usr01/Documents/xiigen/llm mvp/design to code session' # read-only
$HostDir = $Core
$Out = Join-Path $HostDir 'results/attempt-0001'
if (Test-Path -LiteralPath $Out) { throw 'ATTEMPT_EXISTS_NO_REPLAY' }
$Claim = [System.IO.File]::Open((Join-Path $HostDir 'execution.claim'), [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
$Claim.Dispose()
& 'C:/Python314/python.exe' (Join-Path $HostDir 'prepare.py') --source-core $SourceCore --core $Core --planning $Planning --out $Out
if ($LASTEXITCODE -ne 0) { throw 'AST preparation failed; no training started.' }
function InvokeAstPhase([string]$Phase) {
    & 'C:/Python314/python.exe' (Join-Path $HostDir 'run.py') --host $HostDir --out $Out --phase $Phase
    if ($LASTEXITCODE -ne 0) { throw "AST phase $Phase failed; no automatic retry." }
}
InvokeAstPhase 'build'
InvokeAstPhase 'nA'
InvokeAstPhase 'nB'
InvokeAstPhase 'wB'
InvokeAstPhase 'wA'
InvokeAstPhase 'compare'
