param([int]$Producer, [int]$Child, [string]$OutputRoot)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/ProcessTools.ps1"
[IO.Directory]::CreateDirectory($OutputRoot) | Out-Null
$pwsh = (Get-Command pwsh).Source
$p = Invoke-BoundedProcess $pwsh @('-NoProfile','-Command',"exit $Producer") 'producer' $OutputRoot 15 $PSScriptRoot
$c = Invoke-BoundedProcess $pwsh @('-NoProfile','-Command',"exit $Child") 'child' $OutputRoot 15 $PSScriptRoot
# This is THE SAME finalizer that the main external entry uses.
exit (Get-CombinedExit $p.exit_code $c.exit_code)
