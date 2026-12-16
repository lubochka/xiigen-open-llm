$ErrorActionPreference = 'Stop'
# Preparation of experiment N63-CORRECTION-COLLISION.
# 1) copies all .cs files of three libraries (except bin/obj) into the assigned source-copy root;
# 2) pins the actual final list of files with explicit Compile Include entries;
# 3) creates one 32-byte study salt, shared by arms A and B;
# 4) writes the composition manifest.
# The bridge N63CollisionBridge.cs already lying in the copy is not deleted and gets into the list.

$K = 'C:/Projects/llm_mvp_core'
$host_root = "$K/experiments-v2/RP01-MICRO/N63C"
$src_root = "$K/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common"

$libs = @(
    @{ Name = 'TrainingLoop';       From = "$K/04.TrainingLoop" },
    @{ Name = 'DPO';                From = "$K/11.DPO" },
    @{ Name = 'ContinuousLearning'; From = "$K/14.ContinuousLearning" }
)

$manifest = @{}

foreach ($lib in $libs) {
    $name = $lib.Name
    $from = $lib.From
    $to = "$src_root/$name"
    New-Item -ItemType Directory -Path $to -Force | Out-Null

    $sources = Get-ChildItem -LiteralPath $from -Recurse -File -Filter *.cs |
        Where-Object {
            $rel = $_.FullName.Substring($from.Replace('/', '\').Length).Replace('\', '/').TrimStart('/')
            -not ($rel -like 'bin/*' -or $rel -like 'obj/*')
        }

    $copied = 0
    foreach ($file in $sources) {
        $rel = $file.FullName.Substring($from.Replace('/', '\').Length).Replace('\', '/').TrimStart('/')
        $target = Join-Path $to $rel
        $targetDir = Split-Path -Parent $target
        if (-not (Test-Path -LiteralPath $targetDir)) {
            New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
        }
        Copy-Item -LiteralPath $file.FullName -Destination $target -Force
        $copied++
    }

    # The actual final compilation list: everything that really lies in the copy,
    # including the experiment bridge. A wildcard over the changing product tree is not used.
    $final = Get-ChildItem -LiteralPath $to -Recurse -File -Filter *.cs |
        ForEach-Object { $_.FullName.Replace('\', '/') } |
        Sort-Object

    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('<Project>')
    $lines.Add('  <ItemGroup>')
    foreach ($path in $final) {
        $lines.Add("    <Compile Include=""$path"" />")
    }
    $lines.Add('  </ItemGroup>')
    $lines.Add('</Project>')
    Set-Content -LiteralPath "$host_root/Sources.$name.props" -Value $lines -Encoding utf8

    $manifest[$name] = @{
        productSource   = $from
        copyRoot        = $to
        copiedFromProduct = $copied
        compiledFileCount = $final.Count
    }
    "copied $name : product=$copied compiled=$($final.Count)"
}

# One study salt, the same in A and B. This is not the RNG of the trainee.
$salt_path = "$host_root/authority-salt.bin"
if (-not (Test-Path -LiteralPath $salt_path)) {
    $salt = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($salt) } finally { $rng.Dispose() }
    [System.IO.File]::WriteAllBytes($salt_path, $salt)
    'authority salt created'
} else {
    'authority salt already present; kept'
}

$boundary = Get-ChildItem -LiteralPath "$K/tools/Rp01SimulationDpo/bin/Release/net9.0" -File -Filter *.dll |
    ForEach-Object { $_.Name } | Sort-Object

$payload = [ordered]@{
    experiment        = 'N63-CORRECTION-COLLISION'
    sourcePin         = '81141d57b847bc050881c2fabba8302ac18c0f8a'
    libraries         = $manifest
    binaryBoundaryDir = "$K/tools/Rp01SimulationDpo/bin/Release/net9.0"
    binaryBoundaryDllsPresent = $boundary
    replacedBySourceCopy = @('TrainingLoop', 'DPO', 'ContinuousLearning')
    utc               = [DateTimeOffset]::UtcNow.ToString('o')
}
$payload | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$host_root/dependency-manifest.json" -Encoding utf8
'prepare done'
