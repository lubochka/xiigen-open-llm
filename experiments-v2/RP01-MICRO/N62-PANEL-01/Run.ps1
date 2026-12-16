# Launch of the diagnostic panel of position 04 (card N62-R1, experiment N62-R1-01).
# The panel only reads the saved states: zero training, zero optimizer steps.
$ErrorActionPreference = 'Stop'
Set-Location 'C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\N62-PANEL-01'

$exe = Join-Path (Get-Location) 'bin\Release\net9.0\N62Panel.exe'
if (-not (Test-Path $exe)) { throw "N62_PANEL_EXE_MISSING: $exe" }

& $exe
Write-Host "PANEL_EXIT=$LASTEXITCODE"
