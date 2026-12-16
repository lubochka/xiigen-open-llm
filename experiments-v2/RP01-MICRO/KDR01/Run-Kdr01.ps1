# The only external entry of experiment KNN-DOMAIN-CONSTRUCTOR-ROUTE-01.
# The trained router determines the profile of a query; by this profile the registry
# resolves, as one bundle, the saved trained state and the array of domain
# functions; the additional constructor receives both; the answer comes from
# the trained memory. An unknown or ambiguous query does not build the domain model
# at all. In a separate stage, one new C# lesson is written only into the
# profile that the router chose.
# An occupied results directory is not overwritten and is not started again.
param(
    [string]$Experiment = 'KNN-DOMAIN-CONSTRUCTOR-ROUTE-01',
    [string]$Attempt = '01'
)

$ErrorActionPreference = 'Stop'
$p = Split-Path -Parent $MyInvocation.MyCommand.Path
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$p/cycle.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }
"start $Experiment attempt $Attempt" | Out-File -FilePath $log -Encoding utf8

$R = "$p/results/attempt-$Attempt"
if (Test-Path -LiteralPath $R) { Say "RESULT_ROOT_OCCUPIED $R"; throw "RESULT_ROOT_OCCUPIED" }
New-Item -ItemType Directory -Force -Path $R | Out-Null
Say "result root = $R"

Say 'build'
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build "$p/Kdr01.csproj" -c Release -nologo > "$p/build.log" 2>&1
if ($LASTEXITCODE -ne 0) { Say "BUILD_FAILED $LASTEXITCODE"; throw "BUILD_FAILED" }
Say 'build ok'

Say 'run'
& "$p/bin/Release/net9.0/Kdr01Probe.exe" $R > "$p/run.log" 2>&1
$code = $LASTEXITCODE
Say "run exit = $code"
if ($code -ne 0) { throw "RUN_FAILED $code" }
Say 'done'
