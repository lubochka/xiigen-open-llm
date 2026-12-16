$ErrorActionPreference = 'Stop'
$review = $PSScriptRoot
$author = Split-Path -Parent $review
$out = Join-Path $review 'rerun'
if (Test-Path -LiteralPath $out) { throw "Refusing to overwrite reviewer output: $out" }
$exe = (Get-Command dotnet -CommandType Application).Source
$dll = Join-Path $author 'harness/bin/Release/net9.0/P86Harness.dll'
$before = @(Get-ChildItem -LiteralPath $author -File -Recurse | Where-Object {
    -not $_.FullName.StartsWith($review + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)
} | ForEach-Object { @{ path=$_.FullName; bytes=$_.Length; sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() } })
$before | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $review 'author-files-before.json') -Encoding utf8
$provenance = Get-Content -LiteralPath (Join-Path $author 'native-provenance.json') -Raw | ConvertFrom-Json
$protected = @($provenance.checks | ForEach-Object { $_.source; $_.pdb; $_.dll; $_.loadedPath }) + @($dll)
$protectedBefore = @($protected | Sort-Object -Unique | ForEach-Object { @{path=$_; sha256=(Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash.ToLowerInvariant()} })
$protectedBefore | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $review 'protected-files-before.json') -Encoding utf8
New-Item -ItemType Directory -Path $out | Out-Null
Copy-Item -LiteralPath (Join-Path $author 'inputs.json') -Destination (Join-Path $out 'inputs.json')
$start = (Get-Date).ToUniversalTime().ToString('o')
$watch = [Diagnostics.Stopwatch]::StartNew()
& $exe $dll $out *> (Join-Path $review 'rerun.log')
$exit = $LASTEXITCODE
$watch.Stop()
$changed = @($before | Where-Object { -not (Test-Path -LiteralPath $_.path) -or (Get-FileHash -LiteralPath $_.path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $_.sha256 })
$protectedChanged = @($protectedBefore | Where-Object { -not (Test-Path -LiteralPath $_.path) -or (Get-FileHash -LiteralPath $_.path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $_.sha256 })
$receipt = @{
    reviewer='/root/p86_independent_astra_review'; requestedModel='gpt-6-astra'; requestedReasoning='ultra'; runtimeModelAttestation='NOT_AVAILABLE'
    executable=$exe; arguments=@($dll,$out); command=('"{0}" "{1}" "{2}"' -f $exe,$dll,$out)
    workingDirectory=(Get-Location).Path; startedUtc=$start; endedUtc=(Get-Date).ToUniversalTime().ToString('o')
    elapsedMs=$watch.Elapsed.TotalMilliseconds; exitCode=$exit; output='rerun.log'; built=false
    authorFilesChecked=$before.Count; changedAuthorFiles=$changed; protectedFilesChecked=$protectedBefore.Count; changedProtectedFiles=$protectedChanged
    environment=@{os=[Environment]::OSVersion.VersionString; is64BitProcess=[Environment]::Is64BitProcess; powershell=$PSVersionTable.PSVersion.ToString(); processorCount=[Environment]::ProcessorCount; culture=[Globalization.CultureInfo]::CurrentCulture.Name; timezone=[TimeZoneInfo]::Local.Id}
    boundary='One rerun of the already-built isolated harness. No build, training, inference, optimizer, checkpoint, source edits or git writes.'
}
$receipt | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $review 'rerun-command-receipt.json') -Encoding utf8
$receipt | Select-Object exitCode, elapsedMs, authorFilesChecked, protectedFilesChecked, built | ConvertTo-Json
if ($changed.Count -or $protectedChanged.Count) { throw 'Unexpected protected file change; see receipt' }
exit $exit
