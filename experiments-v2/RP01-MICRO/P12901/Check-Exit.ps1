$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/ProcessTools.ps1"
$root = "$PSScriptRoot/checks-exit-01"
if (Test-Path -LiteralPath $root) { throw 'CHECK_RECEIPT_ALREADY_EXISTS' }
[IO.Directory]::CreateDirectory($root) | Out-Null
$rows = @()
foreach ($p in @(0,9)) { foreach ($c in @(0,9)) {
    $name = "$p-$c"
    $r = Invoke-BoundedProcess (Get-Command pwsh).Source @('-NoProfile','-File',"$PSScriptRoot/Exit-Pair.ps1",'-Producer',"$p",'-Child',"$c",'-OutputRoot',"$root/$name") $name $root 45 $PSScriptRoot
    $expected = if ($p -eq 0 -and $c -eq 0) { 0 } else { 9 }
    $rows += [ordered]@{ producer=$p; child=$c; expected=$expected; actual=$r.exit_code; passed=($r.exit_code -eq $expected) }
} }
$passed = @($rows | Where-Object { -not $_.passed }).Count -eq 0
Save-Json "$root/results.json" ([ordered]@{ passed=$passed; rows=$rows; train=0; flow=0 })
$rows | ConvertTo-Json -Compress
if (-not $passed) { exit 9 }
exit 0
