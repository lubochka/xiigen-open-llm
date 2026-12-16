$ErrorActionPreference='Stop'
$run=$PSScriptRoot
$source='C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/11-QUICK-CAUSAL-PILOT-FIXTURE.json'
$fixture=Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
if($fixture.train.Count -ne 8 -or $fixture.heldout.Count -ne 8){throw 'Unexpected source fixture counts'}
@{sourceId='simulation';sourceFixture=$source;sourceSha256=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash.ToLowerInvariant();lessons=$fixture.train}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath "$run/train.json" -Encoding utf8
$panel=[System.Collections.Generic.List[object]]::new()
for($i=0;$i -lt 8;$i++){$panel.Add(@{id=('x{0:D2}' -f ($i+1));bucket='exact';source=$fixture.train[$i].source})}
$panel.Add(@{id='n01';bucket='near';source='validate a file'})
$panel.Add(@{id='n02';bucket='near';source='delete a cache'})
$panel.Add(@{id='n03';bucket='near';source='copy a report'})
foreach($e in $fixture.heldout){$panel.Add(@{id=$e.id;bucket='composition';source=$e.source})}
foreach($e in $fixture.challenges){$panel.Add(@{id=$e.id;bucket='edge';source=$e.source})}
$panel.Add(@{id='cc05';bucket='edge';source='delete the database'})
if($panel.Count -ne 24){throw 'Panel count must be24'}
@{direction='EN_RU';sourceLanguage='en';targetLanguage='ru';topicDomain='technical';cases=$panel}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/eval-inputs.json" -Encoding utf8
Write-Output 'Prepared8 TRAIN-only lessons and24 evaluation inputs with no gold.'
