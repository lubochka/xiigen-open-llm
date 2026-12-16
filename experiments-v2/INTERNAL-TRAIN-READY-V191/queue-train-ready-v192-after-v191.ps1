$ErrorActionPreference = "Stop"

$Project = "C:\Projects\llm_mvp_core\experiments-v2\INTERNAL-TRAIN-READY-V191\runner\InternalTrainReadyDpoRunner\InternalTrainReadyDpoRunner.csproj"
$V191Root = "C:\Projects\llm_mvp_core\experiments-v2\INTERNAL-TRAIN-READY-V191\results\train-ready-v191-full-20260510-203855"
$V191Summary = Join-Path $V191Root "internal-train-ready-dpo-summary.json"
$V192Source = "C:\Users\usr01\Documents\xiigen\llm mvp\internal learnin 2\model-led-run-20260508-v1\train-ready-v2\dpo-pairs-merged-v192.jsonl"
$ResultRoot = "C:\Projects\llm_mvp_core\experiments-v2\INTERNAL-TRAIN-READY-V191\results"
$QueueLog = Join-Path $ResultRoot "train-ready-v192-queue.log"

"$(Get-Date -Format o) queue started; waiting for $V191Summary" | Add-Content -LiteralPath $QueueLog -Encoding UTF8
while (-not (Test-Path -LiteralPath $V191Summary)) {
  Start-Sleep -Seconds 30
}

$RunId = "train-ready-v192-full-" + (Get-Date -Format "yyyyMMdd-HHmmss")
$RunRoot = Join-Path $ResultRoot $RunId
New-Item -ItemType Directory -Force -Path $RunRoot | Out-Null
$OutLog = Join-Path $RunRoot "process-output.log"
$ErrLog = Join-Path $RunRoot "process-error.log"
"$(Get-Date -Format o) v191 complete; launching $RunId" | Add-Content -LiteralPath $QueueLog -Encoding UTF8

$Args = "run --project ""$Project"" -- --source ""$V192Source"" --run-id ""$RunId"" --batch-size 16 --context 96 --save-every 25"
$p = Start-Process -FilePath "dotnet" -ArgumentList $Args -WorkingDirectory "C:\Projects\llm_mvp_core" -RedirectStandardOutput $OutLog -RedirectStandardError $ErrLog -WindowStyle Hidden -PassThru
"$(Get-Date -Format o) launched $RunId pid=$($p.Id)" | Add-Content -LiteralPath $QueueLog -Encoding UTF8
