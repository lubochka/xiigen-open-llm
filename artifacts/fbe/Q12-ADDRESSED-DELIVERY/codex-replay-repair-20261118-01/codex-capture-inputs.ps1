param([Parameter(Mandatory=$true)][string]$Stage)
$ErrorActionPreference = 'Stop'
$repo = 'C:\Projects\llm_mvp_core'
$evidence = $PSScriptRoot
$queue = [Collections.Generic.Queue[string]]::new()
$queue.Enqueue((Join-Path $repo 'Tests\LlmFromScratch.Tests.csproj'))
$visited = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$inputs = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$graph = [Collections.Generic.List[object]]::new()
while ($queue.Count -gt 0) {
    $project = $queue.Dequeue()
    if (-not $visited.Add($project)) { continue }
    $arguments = @('msbuild', $project, '-nologo', '-p:Configuration=Release', '-getItem:Compile,ProjectReference', '-getProperty:TargetPath,IntermediateOutputPath,MSBuildAllProjects')
    $raw = & dotnet @arguments 2>&1
    $code = $LASTEXITCODE
    if ($code -ne 0) {
        $raw | Set-Content -LiteralPath (Join-Path $evidence ($Stage + '-evaluation-failed.log'))
        throw "MSBuild evaluation failed for $project with exit $code"
    }
    $evaluated = ($raw -join "`n") | ConvertFrom-Json
    [void]$inputs.Add($project)
    foreach ($item in $evaluated.Items.Compile) {
        # Generated bin/obj inputs change during compilation and are covered by the build log.
        if ($item.FullPath -notmatch '[\\/](bin|obj)[\\/]') { [void]$inputs.Add($item.FullPath) }
    }
    foreach ($import in ($evaluated.Properties.MSBuildAllProjects -split ';')) {
        if ($import -and (Test-Path -LiteralPath $import -PathType Leaf) -and $import -notmatch '[\\/](bin|obj)[\\/]') { [void]$inputs.Add($import) }
    }
    $references = @($evaluated.Items.ProjectReference | ForEach-Object { $_.FullPath })
    foreach ($reference in $references) { $queue.Enqueue($reference) }
    $graph.Add([pscustomobject]@{ project=$project; target=$evaluated.Properties.TargetPath; intermediate=$evaluated.Properties.IntermediateOutputPath; references=$references; compileCount=@($evaluated.Items.Compile).Count })
}
$hashes = @($inputs | Sort-Object | ForEach-Object {
    $file = Get-Item -LiteralPath $_
    [pscustomobject]@{ path=$file.FullName; sha256=(Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash; bytes=$file.Length; mtimeUtc=$file.LastWriteTimeUtc.ToString('o') }
})
$graph | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $evidence ($Stage + '-project-graph.json')) -Encoding utf8NoBOM
$hashes | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $evidence ($Stage + '-compiler-inputs.json')) -Encoding utf8NoBOM
[pscustomobject]@{stage=$Stage; projects=$graph.Count; inputs=$hashes.Count; capturedUtc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json
