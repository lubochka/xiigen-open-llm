$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/r/0001) { throw 'ATTEMPT_EXISTS_NO_REPLAY: no build; no training' }
# Host execution claim. The file is never deleted; it is opened with no sharing and
# held for the whole run, so a second owner cannot start while this one works.
$Claim = [System.IO.File]::Open('C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/execution.claim', [System.IO.FileMode]::OpenOrCreate, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
try {

$Root = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01'
function Invoke-AssignedBuild([string]$Arm, [string[]]$BuildArgs) {
    $Build = Start-Process -FilePath 'dotnet' -ArgumentList $BuildArgs -WorkingDirectory $Root -WindowStyle Hidden -PassThru -RedirectStandardOutput "$Root/build-$Arm.stdout.log" -RedirectStandardError "$Root/build-$Arm.stderr.log"
    # Touch the handle while the child is alive; otherwise Windows PowerShell 5.1
    # closes it and reports an empty ExitCode for a build that actually succeeded.
    $Build.Handle | Out-Null
    if (-not $Build.WaitForExit(60000)) {
        & taskkill.exe /PID $Build.Id /T /F | Out-Null
        throw "PREPARATION_FAILED: build $Arm timeout60s; preserve claim/logs; no training or retry"
    }
    $Build.WaitForExit()
    $Build.Refresh()
    if ($Build.ExitCode -ne 0) { throw "PREPARATION_FAILED: build $Arm exit $($Build.ExitCode); no training or retry" }
}
Invoke-AssignedBuild 'A' @('build', 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/Runner.csproj', '-c', 'Release', '-p:Variant=A', '-p:BaseIntermediateOutputPath=C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/obj/A/', '-p:MSBuildProjectExtensionsPath=C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/obj/A/', '-p:ImportDirectoryBuildProps=false', '-p:ImportDirectoryBuildTargets=false')
Invoke-AssignedBuild 'B' @('build', 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/Runner.csproj', '-c', 'Release', '-p:Variant=B', '-p:BaseIntermediateOutputPath=C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/obj/B/', '-p:MSBuildProjectExtensionsPath=C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/obj/B/', '-p:ImportDirectoryBuildProps=false', '-p:ImportDirectoryBuildTargets=false')

dotnet C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/bin/A/Release/net9.0/BpeRealizedRunner.dll run-pair --peer C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/bin/B/Release/net9.0/BpeRealizedRunner.dll --fixture C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BR01/in/fixture.json --attempt 0001
if ($LASTEXITCODE -ne 0) { throw 'ATTEMPT_FAILED: preserve partial artifacts; no retry' }

}
finally { $Claim.Dispose() }
