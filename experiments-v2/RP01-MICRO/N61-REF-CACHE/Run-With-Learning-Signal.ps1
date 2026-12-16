$ErrorActionPreference = 'Stop'
# N61 / LC-REF-CACHE. The only assigned entry: a build of two variants, a shared preparation
# of the trained start, then two measured arms in the order A -> B. There are no repeats and no warm-up.
$rcHost = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N61-REF-CACHE'
$rcOut = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N61-REF-CACHE/results'
$rcDotnet = 'C:/Program Files/dotnet/dotnet.exe'

# We build both variants before any loading of the model: the build must not go at the same time as the training.
& $rcDotnet build "$rcHost/Runner.csproj" -c Release -p:Variant=A *> "$rcHost/build-A.log"
if ($LASTEXITCODE -ne 0) { throw 'A build failed; preserve log' }
& $rcDotnet build "$rcHost/Runner.csproj" -c Release -p:Variant=B *> "$rcHost/build-B.log"
if ($LASTEXITCODE -ne 0) { throw 'B build failed; preserve log' }

# The results directory is created only by the native custody boundary of the experiment: it demands a directory with its own
# owner permissions and refuses if it was already created by an ordinary command. Therefore the logs go to host-root.

# The shared paid preparation: exactly 1000 real training steps on two pinned rows.
# The arms are admitted only with a zero exit and learning_qualified=true inside preparation.json.
& $rcDotnet "$rcHost/bin/A/Release/net9.0/N61RefCacheRunner.dll" --prepare-learned "$rcOut/common" *> "$rcHost/preparation.log"
if ($LASTEXITCODE -ne 0) { throw 'preparation incomplete or learning unqualified; preserve partial, do not start arms' }

& $rcDotnet "$rcHost/bin/A/Release/net9.0/N61RefCacheRunner.dll" --arm A "$rcOut/A" *> "$rcHost/A-process.log"
if ($LASTEXITCODE -ne 0) { throw 'A incomplete; no automatic retry' }

& $rcDotnet "$rcHost/bin/B/Release/net9.0/N61RefCacheRunner.dll" --arm B "$rcOut/B" *> "$rcHost/B-process.log"
if ($LASTEXITCODE -ne 0) { throw 'B incomplete; preserve partial' }
