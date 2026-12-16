# A check of the checkpoints of the fourteenth experiment and of the integrity of all its saved files.
# The size 320618 is the very sign by which in rows 009–011 the loss of two carriage
# return bytes was found (the original size was 320620). Here it must be established: is this a loss or
# the legitimate size of exactly this artifact. Read only.
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
$R = 'experiments-v2/RP01-MICRO/P1301/results/attempt-0001'

function BlobId { param([byte[]]$b)
    $h=[Text.Encoding]::ASCII.GetBytes("blob $($b.Length)`0"); $buf=New-Object byte[] ($h.Length+$b.Length)
    [Array]::Copy($h,0,$buf,0,$h.Length); [Array]::Copy($b,0,$buf,$h.Length,$b.Length)
    $s=[Security.Cryptography.SHA1]::Create(); try { (($s.ComputeHash($buf)|ForEach-Object{$_.ToString('x2')}) -join '') } finally { $s.Dispose() } }
function Sha256 { param([byte[]]$b)
    $s=[Security.Cryptography.SHA256]::Create(); try { (($s.ComputeHash($b)|ForEach-Object{$_.ToString('x2')}) -join '') } finally { $s.Dispose() } }

Write-Output '######## 1. Контрольные точки: размер, отпечаток, указатель ли это'
foreach ($arm in @('A-C4-FINITE','B-C4-FINITE')) {
    $rel = "$R/checkpoints/$arm/dpo_policy_step_000001.bin"
    $b = [IO.File]::ReadAllBytes((Join-Path (Get-Location) $rel))
    $head = (& git rev-parse "HEAD:$rel" 2>$null); $head = "$head".Trim()
    $mine = BlobId $b
    $first = [Text.Encoding]::ASCII.GetString($b, 0, [Math]::Min(64, $b.Length))
    Write-Output "  плечо $arm"
    Write-Output "    байт: $($b.Length)"
    Write-Output "    SHA-256: $(Sha256 $b)"
    Write-Output "    объект на диске: $mine"
    Write-Output "    объект на вершине: $head"
    # For a path under the large file storage, the tip holds a pointer and not the data,
    # so object identifiers must not be compared here: we compare the data with the pointer.
    $pubText = ((& git cat-file blob $head 2>$null) -join "`n")
    if ($pubText -match 'oid sha256:([0-9a-f]{64})') {
        $wantOid = $Matches[1]
        $wantSize = if ($pubText -match 'size (\d+)') { [int]$Matches[1] } else { -1 }
        Write-Output "    в вершине лежит УКАЗАТЕЛЬ хранилища больших файлов: $wantSize байт / $wantOid"
        Write-Output "    данные на диске совпали с указателем: $(((Sha256 $b) -eq $wantOid) -and ($b.Length -eq $wantSize))"
    } else {
        Write-Output "    байты совпали с вершиной: $($mine -eq $head)"
    }
    Write-Output "    это указатель большого файла: $($first.StartsWith('version https://git-lfs'))"
    # How the file ends: two carriage return bytes in the tail are a sign of the former loss.
    $tail = ($b[($b.Length-6)..($b.Length-1)] | ForEach-Object { $_.ToString('x2') }) -join ' '
    Write-Output "    последние 6 байт: $tail"
    # The accompanying record of the step.
    $j = Get-Content -LiteralPath (Join-Path (Get-Location) "$R/checkpoints/$arm/dpo_step_000001.json") -Raw
    Write-Output "    запись шага: $($j -replace '\s+',' ')"
}

Write-Output ''
Write-Output '######## 2. Что сам опыт записал про размер и отпечаток этих файлов'
$txt = @()
foreach ($f in @('status.json','arms.json','after.json','metrics.json','report.md')) {
    $c = Get-Content -LiteralPath (Join-Path (Get-Location) "$R/$f") -Raw
    foreach ($pat in @('320618','320620','dpo_policy_step','checkpoint')) {
        $m = [regex]::Matches($c, ".{0,110}$pat.{0,110}")
        foreach ($x in $m) { $txt += "  [$f] ...$($x.Value -replace '\s+',' ')..." }
    }
}
if ($txt.Count -eq 0) { Write-Output '  упоминаний размера/отпечатка контрольных точек в сохранённых данных НЕ НАЙДЕНО' }
else { $txt | Select-Object -Unique -First 14 }

Write-Output ''
Write-Output '######## 3. Сравнение с донором обученного старта и с контрольными точками других опытов'
foreach ($rel in @('experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/S0.weights.bin',
                   'experiments-v2/RP01-MICRO/P1001/results/attempt-0001/checkpoints/dpo_policy_step_000001.bin')) {
    $p = Join-Path (Get-Location) $rel
    if (Test-Path -LiteralPath $p) {
        $b = [IO.File]::ReadAllBytes($p)
        Write-Output "  $($b.Length) байт  SHA-256 $(Sha256 $b)  $rel"
    } else { Write-Output "  ОТСУТСТВУЕТ  $rel" }
}

Write-Output ''
Write-Output '######## 4. Целость всех сохранённых файлов опыта'
# AN IMPORTANT CORRECTION. Large binary files are stored through Git Large File Storage (LFS,
# a storage of large files). For them the repository itself holds NOT the content but a pointer
# of three lines: the version, the fingerprint and the size. Therefore comparing the object identifier
# of the actual data with the published object is MEANINGLESS for such paths: they
# must differ. The right check is to compare the fingerprint and the size from the pointer
# with the actual data on disk.
$all = @(& git ls-files -- 'experiments-v2/RP01-MICRO/P1301') | Where-Object { $_ -and ($_ -notlike '*codex-review-2026-11-08*') }
$bad = 0; $lfsChecked = 0; $plainChecked = 0
foreach ($rel in $all) {
    $b = [IO.File]::ReadAllBytes((Join-Path (Get-Location) $rel))
    $head = (& git rev-parse "HEAD:$rel" 2>$null); $head = "$head".Trim()
    $pub = (& git cat-file blob $head 2>$null)
    $pubText = ($pub -join "`n")
    if ($pubText -match 'version https://git-lfs' -and $pubText -match 'oid sha256:([0-9a-f]{64})' ) {
        # A path under the large file storage: we compare the fingerprint and the size from the pointer.
        $wantOid = $Matches[1]
        $wantSize = if ($pubText -match 'size (\d+)') { [int]$Matches[1] } else { -1 }
        $gotOid = Sha256 $b
        $lfsChecked++
        if (($gotOid -ne $wantOid) -or ($b.Length -ne $wantSize)) {
            $bad++
            Write-Output "  РАСХОЖДЕНИЕ (данные не совпали с указателем) $rel"
            Write-Output "     указатель: $wantSize байт / $wantOid"
            Write-Output "     на диске : $($b.Length) байт / $gotOid"
        }
    } else {
        # An ordinary path: we compare the object identifier of the raw bytes.
        $plainChecked++
        if ((BlobId $b) -ne $head) { $bad++; Write-Output "  РАСХОЖДЕНИЕ $rel" }
    }
}
Write-Output "  файлов опыта проверено: $($all.Count) (под хранилищем больших файлов: $lfsChecked, обычных: $plainChecked); расхождений: $bad"
if ($bad -ne 0) { exit 2 } else { exit 0 }
