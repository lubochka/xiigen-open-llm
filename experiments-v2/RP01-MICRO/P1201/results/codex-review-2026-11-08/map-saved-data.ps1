# A compact map of the saved data of the thirteenth experiment (the bounds of the optimizer: rate, clipping, partial state).
# Read only. It prints the paths of the keys and the leaf values, so that the check can then be written against the actual fields.
$ErrorActionPreference = 'Stop'
$R = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/results/attempt-0001'

function Show-Node {
    # Recursively prints the path of a key and the value; folds arrays to the length and the first element.
    param($Node, [string]$Path, [int]$Depth)
    if ($Depth -lt 0) { return }
    if ($Node -is [System.Collections.IEnumerable] -and $Node -isnot [string]) {
        $arr = @($Node)
        Write-Output "$Path [массив, длина $($arr.Count)]"
        if ($arr.Count -gt 0) { Show-Node -Node $arr[0] -Path "$Path[0]" -Depth ($Depth - 1) }
        return
    }
    if ($Node -is [System.Management.Automation.PSCustomObject]) {
        foreach ($p in $Node.PSObject.Properties) {
            if ($p.Value -is [System.Management.Automation.PSCustomObject] -or
                ($p.Value -is [System.Collections.IEnumerable] -and $p.Value -isnot [string])) {
                Show-Node -Node $p.Value -Path "$Path.$($p.Name)" -Depth ($Depth - 1)
            } else {
                Write-Output "$Path.$($p.Name) = $($p.Value)"
            }
        }
        return
    }
    Write-Output "$Path = $Node"
}

foreach ($f in @('status.json','timing.json','gold-oracle.json','source-snapshot-compare.json')) {
    Write-Output "################ $f"
    Show-Node -Node (Get-Content -LiteralPath (Join-Path $R $f) -Raw | ConvertFrom-Json) -Path '' -Depth 5
}
foreach ($f in @('metrics.json','arms.json','before.json','after.json','source-hashes.json')) {
    Write-Output "################ $f — только верхние ключи и их тип"
    $o = Get-Content -LiteralPath (Join-Path $R $f) -Raw | ConvertFrom-Json
    foreach ($p in $o.PSObject.Properties) {
        $t = if ($p.Value -is [System.Collections.IEnumerable] -and $p.Value -isnot [string]) { "массив[$(@($p.Value).Count)]" }
             elseif ($p.Value -is [System.Management.Automation.PSCustomObject]) { 'объект: ' + (($p.Value.PSObject.Properties.Name) -join ', ') }
             else { "значение = $($p.Value)" }
        Write-Output "  $($p.Name) -> $t"
    }
}
