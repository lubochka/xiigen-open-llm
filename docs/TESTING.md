# Testing

## Regression of the access rights of the intermediate trained-weights candidate in the preference-training transaction

On the transaction path of preference training (DPO) the regression showed itself
like this: the trainer of incremental learning, `IncrementalTrainer`, saved the
intermediate file of the trained-weights candidate through an adapter save to a
string path, `LlmModel.SaveAdapterCheckpoint(string)`. This path was given out by the
reservation of the candidate, `FileDpoPairStore.CandidateReservation`, but the file itself
was created by something that is not the protected storage. Therefore in Linux it could get access
rights wider than "only the owner of the file can read and write". The check of the
candidate, `InspectCandidate`, honestly rejected such a file through the check of
safe Unix rights, `HasSafeUnixFileMode`. The next step saw an already begun
mutation without an accepted exact candidate and returned
`DPO_TRANSACTION_RECOVERY_REQUIRED`.

The correction: the transaction trainer no longer creates the intermediate file of the
candidate of trained weights itself. It passes the model to the candidate save,
`CandidateReservation.SaveAdapterCheckpoint`, while the protected storage of pairs,
`FileDpoPairStore`, under the current lease of the right to mutate the domain creates the file
through a stream with access only for the owner. After opening, the storage checks
that the open file descriptor leads exactly to the expected file, checks the Linux
rights, the size and the format of the saved weights, and then performs a
forced write to disk, `Flush(true)`. This does not weaken the check of the
candidate, `InspectCandidate`, the check of safe Unix rights,
`HasSafeUnixFileMode`, or the behaviour "recovery is required",
`DPO_TRANSACTION_RECOVERY_REQUIRED`; the file of the adapter outside a transaction,
`<domain>.lora`, stays on the former path.

A short check of this slice:

```bash
dotnet test Tests/LlmFromScratch.Tests.csproj --filter FullyQualifiedName~IncrementalTrainerDpoWiringTests.AdmittedFakeDpoAndFakeSupervisedStep_CreateDurableCandidateWithoutFinalRegistryPublication --no-restore --nologo
dotnet test Tests/LlmFromScratch.Tests.csproj --filter "FullyQualifiedName~IncrementalTrainerDpoWiringTests.ConfiguredDpoStepCount_ReachesIncrementalTrainerExecutorRequest|FullyQualifiedName~IncrementalTrainerDpoWiringTests.DpoArtifactAcceptance_UsesActualStepWithinConfiguredMaximum|FullyQualifiedName~IncrementalTrainerDpoWiringTests.DpoExecutionsUseFreshPerRunDirectoriesAndPreserveEarlierArtifactPairs|FullyQualifiedName~IncrementalTrainerDpoWiringTests.Pipeline_MultiDomainRoutesEveryPairExactlyOnceWithoutDrop|FullyQualifiedName~IncrementalTrainerDpoWiringTests.Pipeline_TransactionCapDrainsExactSnapshotAndLeavesRemainderReservable|FullyQualifiedName~IncrementalTrainerDpoWiringTests.ProductionTp1Composition_ConfiguredStepTwoPublishesStepTwoDpoArtifacts" --no-restore --nologo
```

A green result proves only this slice with the intermediate candidate of
trained weights and the related wiring paths of the components. It does not replace the full
set of tests and does not prove a publication into the final registry of models.

## A cross-process check of the repository-owned DPO continuation

`IncrementalTrainerDpoWiringTests.RepositoryOwnedResumedTraining_VstestChildProcessReloadsPublished000002AndPublishes000003`
checks not one more in-process object graph but a real process boundary.
The parent part of the test creates a temporary repo-shaped root, seals the DPO
dataset and publishes the LoRA-bearing checkpoint `000002`. The child launch starts
as a separate `dotnet vstest` process and receives only paths plus the serialized
model/training/LoRA configuration; the bytes of the checkpoint, the models, delegates, the
transaction and factory objects cannot come from the memory of the parent.

The child process creates anew the production retained factory,
`RepositoryOwnedModelCheckpointLoader`, `IncrementalTrainer`, durable DPO
the transaction and the checkpoint publisher. The successful branch must load the exact
sealed `000002`, perform the accepted tiny continuation and publish the sealed
`000003`. After the child process exits the parent opens `000003` again,
hashes the weights and checks the lineage: the parent identity points at the same
`000002`, and the DPO identity points at the sealed
`training-data/dpo/bug/incremental-trainer-dpo-wiring/v0003/manifest.json`.

The negative branch is in the same xUnit fact: a LoRA-bearing parent without an
explicit LoRA config gives `TRAINING_SESSION_CREATION_FAILED` before the trainer is
executed. Therefore the DPO executor and the supervised executor have zero calls,
the legacy retained base checkpoint is not opened, and `000003/weights.bin` /
`000003/manifest.json` are not created.

The focused command after a Release build:

```powershell
dotnet vstest Tests\bin\Release\net9.0\LlmFromScratch.Tests.dll --TestCaseFilter:"FullyQualifiedName~IncrementalTrainerDpoWiringTests.RepositoryOwnedResumedTraining_VstestChildProcessReloadsPublished000002AndPublishes000003"
```

The boundary of the proof is narrow: tiny deterministic fixtures, without a real Chinese
model/teacher, without a production DPO corpus, without real trained weights, without a
model-quality claim and without a fresh clone/Git LFS materialization. The test writes
repo-shaped `training-data`/`training-artifacts` only inside a temporary fixture,
does not create canonical repo artifacts and is not a reason to add ignore
rules: nothing under `training-artifacts` may be hidden by git ignores.

## Restoring an interrupted publication of a Translation DPO checkpoint

Eight focused checks uphold one plain-language contract: if the publication of a
Translation DPO checkpoint was interrupted, a repeat must finish the same
repository-owned step and neither train the next one nor guess at bytes that belong to someone else.
`Run_RepositoryOwnedModelCheckpointPendingTrainerFilesSealWithoutRetraining`
creates the trainer's policy/metrics, an orphan `weights.bin` with the same bytes and a
bound pending journal for the first checkpoint. The runner must finish writing the manifest,
load the restored policy, write the report and delete the journal only after a
successful report. `Run_RepositoryOwnedModelCheckpointPendingPublicationRecoversContinuationStepAfterParent`
adds a sealed step 1 and an interrupted step 2: recovery must load the parent,
publish step 2 and not create step 3.

Two additional TOCTOU checks close the window "checked the path, closed it,
then opened what was already a different file". `Run_RepositoryOwnedModelCheckpointPendingPublicationConsumesHeldParentWeights`
tries to replace the parent's `weights.bin` after the hash/length check; the runner
must either get a refusal of the OS to replace or still load the already held
bytes. `Run_RepositoryOwnedModelCheckpointPendingPublicationConsumesHeldTrainerArtifacts`
tries in the same way to replace the trainer policy and metrics after the check of the journal-bound
hash/length; the sealer, the JSON metrics reader and `LlmModel.LoadCheckpoint` must
consume the same open stream and not trust the path a second time.

The negative checks protect the boundary from self-deception. Foreign orphan weights
do not match the trainer policy: the manifest is not written. Trainer/weights without a
pending journal is an ambiguous state, the runner does not guess the owner of the bytes.
Tampered metrics after the hash binding are fail-closed, because the journal no longer
corresponds to the trainer file. The report-write retry models a crash after
`weights.bin`/`manifest.json` but before the JSON report: the journal stays, a repeat
rewrites only the report of the same step and does not begin the next checkpoint. These
tests prove only a small deterministic recovery slice in a temporary
fixture. They do not launch Qwen, Ollama or real training, do not create
canonical production weights and do not replace a full run of all translation tests.

The focused command:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj --no-restore --filter "FullyQualifiedName~TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointPendingTrainerFilesSealWithoutRetraining|FullyQualifiedName~TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointPendingPublicationRejectsForeignOrphanWeights|FullyQualifiedName~TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointPendingPublicationRejectsAmbiguousArtifactsWithoutJournal|FullyQualifiedName~TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointPendingPublicationRecoversContinuationStepAfterParent|FullyQualifiedName~TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointPendingPublicationConsumesHeldParentWeights|FullyQualifiedName~TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointPendingPublicationConsumesHeldTrainerArtifacts|FullyQualifiedName~TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointPendingPublicationRejectsTamperedMetricsBinding|FullyQualifiedName~TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointReportWriteRetryFinishesSamePublishedStep"
```

The TOCTOU command for the two held-stream tests:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj --no-restore --filter "FullyQualifiedName~TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointPendingPublicationConsumesHeldParentWeights|FullyQualifiedName~TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointPendingPublicationConsumesHeldTrainerArtifacts"
```

## A fresh-clone check of a repository-owned model checkpoint through Git LFS

`RepositoryOwnedTrainingArtifactLayoutTests.ModelCheckpointGitLfs_FreshCloneMaterializesWeightsAndLoaderOpensLatestCompatible`
checks the last piece of the publication chain without real training.
The test creates only a temporary source repo, a bare remote and a fresh clone; no fixture weights appear in the working
tree of the project. The temporary repo receives the same
LFS attribute as the canonical repo: `training-artifacts/models/**/weights.bin`
is stored through Git LFS, while the neighbouring `manifest.json` stays an ordinary text
file.

A green check proves five things: `weights.bin` receives the LFS filter,
the object in the Git commit is an LFS pointer, the local bare remote receives the LFS
object, a fresh clone materializes the original small bytes instead of the pointer,
and `RepositoryOwnedModelCheckpointLoader.LoadLatestCompatible` opens the cloned
checkpoint as the latest compatible one according to the same runtime/DPO fingerprints. If
`git lfs` is unavailable, the test must fail with an explicit reason of a prerequisite failure;
a skip does not count as a proof.

An important Unix boundary: Git and Git LFS carry the content of files but are not a
custody provisioner for the owner-only rights that repository-owned
readers require. Therefore the production primitive
`RepositoryOwnedTrainingArtifactCloneCustodyPreparer` is launched before the loader
and normalizes the rights only in the temporary clone and only for the chosen
repository-owned roots. The public `PrepareForStrictReaders` covers
`training-data/dpo`, `training-artifacts/models` and
`training-data/reference-corpora`; the internal DPO-only/model+DPO contexts for the
current DPO/model readers keep the old narrow semantics and do not touch the reference
root. The proof covers the LFS materialization plus the opening by the loader
after the mandatory production custody preparation; it does not prove a ready
deployment/startup automation around this primitive.

The focused command:

```bash
dotnet test /mnt/c/Projects/llm_mvp_core/Tests/LlmFromScratch.Tests.csproj --no-build --nologo --filter FullyQualifiedName~RepositoryOwnedTrainingArtifactLayoutTests.ModelCheckpointGitLfs_FreshCloneMaterializesWeightsAndLoaderOpensLatestCompatible
```

An additional command for the preparation boundary itself:

```bash
dotnet test /mnt/c/Projects/llm_mvp_core/Tests/LlmFromScratch.Tests.csproj --no-build --nologo --filter FullyQualifiedName~RepositoryOwnedTrainingArtifactLayoutTests.CloneCustodyPreparer
```

The honest boundary: the bytes in this test are a small deterministic fixture, not
real NegativeDpoGenerator weights, not a Qwen/Ollama run and not production training.
The check does not add ignore rules: `training-artifacts/` stays entirely
Git-visible, including lock/temp/log/TestResults/bin/obj and the model weights.

## A cross-process check of creating a repository-owned DPO dataset

`RepositoryOwnedDpoDatasetManifestTests.AsyncResolver_GitCloneStyleTrackedLeaseVstestChildProcessesReserveOnceReuseDiskAndFailClosed`
checks a separate thing: not the continuation of a trained model but the creation and
the reuse of the DPO set itself, which must live in the repository. The parent
creates a temporary repo-shaped root and puts a stable single-byte lock into
`training-artifacts/.dpo-dataset-creation-leases/...` in advance
in the way it could come from an ordinary Git clone: folders with the rights `0755`, the
file with the rights `0644`. This is not ignored runtime garbage; everything under
`training-artifacts` stays trackable.

Two child `dotnet vstest` processes simultaneously request one and the same
absent DPO dataset. The successful branch must call the creator exactly once and
seal the DPO under `training-data/dpo/...`, and both processes must open one
and the same sealed manifest and the same pair-file hash from disk. Then a third separate
process repeats the request and must get a reuse with zero creator calls. After
this the mismatch scenario with another request identity must be fail-closed: without
overwriting, without repeated generation and without a second DPO appearing instead of the already
sealed one.

The Linux part of the test additionally proves the mode of a fresh clone: the resolver
safely narrows the rights only for the exact chain
`.dpo-dataset-creation-leases/<domain>/<design-pattern>` and for the exact lock file,
through the no-follow/open-handle path. The root `training-artifacts` is not chmod'ed
as a whole, because real DPO and checkpoints/weights must stay
ordinary repository artifacts. The honest boundary: the creator in the test is
deterministic and small; the real Chinese teacher model, the quality of DPO,
the speed of training and the accuracy of the model are not checked by this test.

A separate regression test
`RepositoryOwnedDpoDatasetManifestTests.Resolver_ExistingZeroByteCreationLeaseLockFailsClosedWithoutRewriteOrCreator`
checks a damaged tracked lock: if the file already exists but is empty, the resolver
does not consider it "just created", does not write the right byte into it, does not
call the creator and does not create a dataset. This protects the rule "nothing under
`training-artifacts` is ignored": since the lock is versioned, the code must
safely tell a normal single-byte lock from a damaged file.

The focused command after a Release build:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~Resolver_ExistingZeroByteCreationLeaseLockFailsClosedWithoutRewriteOrCreator|FullyQualifiedName~AsyncResolver_GitCloneStyleTrackedLeaseVstestChildProcessesReserveOnceReuseDiskAndFailClosed"
```

## Addressing and the sealed opening of frozen reference corpora

`RepositoryOwnedTrainingArtifactLayoutTests.ReferenceCorpusAddress_*` check the
address contract for frozen reference corpora:
the path must be
`training-data/reference-corpora/<domainSlug>/<subjectSlug>/<corpusVersion>/`,
and the manifest the neighbouring `manifest.json`. The checks cover deterministic
repo-relative paths, the refusal of a fabricated address by `IsValidReferenceCorpusAddress`,
the refusal of an unsafe slug without creating a tree, the refusal of a repository root without sentinels,
the refusal on an observed reparse point and the refusal on an ordinary-file collision in the
mandatory chain of directories.

`RepositoryOwnedTrainingArtifactLayoutTests.CloneCustodyPreparer_*Reference*`
check the custody boundary for this root: the public `PrepareForStrictReaders`
narrows the existing clone-like `training-data/reference-corpora`, reports
exactly this repo-relative root, a repeated launch is idempotent, and a symlink/hardlink
leaf inside the root is fail-closed where the platform helper really created such an
object. A separate compact test pins down that the internal DPO-only and model+DPO
contexts do not prepare a clone-like reference root.

`RepositoryOwnedReferenceCorpusManifestTests` checks the implemented
disk-owned sealer/opener on top of this address. The successful scenario writes
`corpus.json` and then `manifest.json`, nulls the in-memory corpus reference, and a
fresh open restores an equivalent `FrozenReferenceCorpus` with the same
entry ids, the train/held-out split and the paid-reference prohibition flags. The negative fail-closed
scenarios cover a tampered payload byte, the manifest self-hash,
the manifest identity, the entry count and an unsafe payload path escape. Checked separately are an
idempotent repeat with the same bytes, a conflict for another version of the content under the same
address and a refusal of a address/corpus version mismatch without creating a tree.

`RepositoryOwnedTrainingArtifactLayoutTests.ReferenceMatchingCalibrationAddress_*`
checks the deterministic address for persisted calibration numbers:
`training-data/reference-corpora/<domain>/<subject>/<corpusVersion>/calibrations/<ruleId>/<ruleIdentitySha256Hex>/<calibrationSetSha256Hex>/manifest.json`.
Unsafe slug/hash inputs fail before any `training-data` tree is created.

`RepositoryOwnedReferenceMatchingCalibrationManifestTests` checks the new
manifest-only sealer/opener. The successful scenario first seals the linked
`FrozenReferenceCorpus`, then writes the calibration manifest, reopens it and checks
the separate false-miss and false-hit IDs/rates. The negative fail-closed scenarios cover
the manifest self-hash, a linked-corpus path escape, the corpus hash/count,
rule identity/version, known-set counts, false-miss and false-hit counts/rates/
id-list and result-hash tampering, known-positive/known-negative PairId
substitution, cross-set intersection and non-canonical rule description
whitespace, plus the missing/tampered linked sealed corpus. Checked separately are
idempotent repeat, conflict when a different valid
result is written to the same address, and absence of raw paid/candidate answer
bytes in the calibration manifest.

The same test class now covers the domain-worker convenience entrypoint:
`EvaluatePersistAndSeal` evaluates the matching predicate, derives the exact
repository path and reopens the manifest at the same address. It also proves that
a wrong subject or missing linked sealed corpus does not call the predicate and
does not create a parallel manifest tree, and that predicate failure stops before
writing any calibration file.

`ReferenceMatchingRuleCalibrationTests` pins the `ResultSha256` canonical
schema v2: the hash includes the complete ordered known-positive and
known-negative PairId membership, not just denominators and false-id outcomes.

The focused command for layout/custody:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj --no-restore --filter "FullyQualifiedName~RepositoryOwnedTrainingArtifactLayoutTests.ReferenceCorpusAddress|FullyQualifiedName~RepositoryOwnedTrainingArtifactLayoutTests.ReferenceMatchingCalibrationAddress|FullyQualifiedName~RepositoryOwnedTrainingArtifactLayoutTests.GitIgnore_DoesNotHideRepositoryOwnedTrainingHomes"
```

The focused command for sealer/opener:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj --filter "FullyQualifiedName~RepositoryOwnedReferenceCorpusManifestTests|FullyQualifiedName~RepositoryOwnedReferenceMatchingCalibrationManifestTests" --no-restore --nologo --verbosity quiet
```

The honest boundary: these tests create only a small deterministic
`FrozenReferenceCorpus` fixture in a temporary repo-shaped root. They prove the
addressing, the fail-closed form of the path, the public clone custody for the reference root,
Git-visible `corpus.json`/`manifest.json`, a strict reopen and the absence of
`.gitignore` hiding of the root. They do not create real paid-model answers, do not
launch Qwen/Ollama, teacher/model inference, DPO generation or a training run,
do not publish real corpus bytes into the canonical checkout and do not prove the quality of a
future matching rule.

`LanguageTranslateReferenceMatchingRuleTests` checks the first subject-specific
translation adapter on top of the generic frozen-reference calibration contract. The fixture
creates only in-memory fake paid provenance with an explicit test-only comment:
this is not a production paid corpus and not bytes under
`training-data/reference-corpora/**`. The focused evidence covers the deterministic
identity for `language-translate`, the scorer normalization/metric profiles,
threshold/policy, self-reference false miss 0, same-domain foreign answer false
hit 0 with a strict policy, the threshold/candidate mutation sensitivity,
the fail-closed invalid/oversized/invalid-Unicode scorer input and the generic rejection of a
foreign entry/reference hash before calibration numbers appear.

The focused command for the translation reference matching rule:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~LanguageTranslateReferenceMatchingRuleTests"
```

`DesignConversionReferenceMatchingRuleTests` checks the design-to-code adapter
on top of the generic frozen-reference calibration contract. The fixture creates only
in-memory fake paid provenance with an explicit test-only comment; this is not a production
paid corpus, not a DPO row, not a model call, not weights, not a checkpoint and not a training
artifact. The focused evidence covers the deterministic identity for
`design-conversion`/`design-tree-to-markup`/`design-to-code`, binding policy
`candidate expected_image_id/SHA-256 == frozen paid_reference expected_image_id/SHA-256`,
`expected_markup_fingerprint` binding, local-PNG-only field-bound refs, no-match
for a high-score decoy with a foreign expected reference, the mutation sensitivity to the
expected SHA, the markup fingerprint and the visual/markup thresholds, the fail-closed
self-comparison image id/SHA, missing markup, malformed/wrong-schema/extra-field
raw JSON, swapped roles, wrong subject/pattern, duplicate evidence refs,
NaN/infinity/out-of-range scores, copied-marker-only metadata echo, local-policy
rejection for an external receipt marker, a wrong-rule identity and a wrong corpus subject
before metrics appear, and a false-hit 0 through the common
`ReferenceMatchingRuleCalibrationEvaluator`.

The focused command for the DesignConversion reference matching rule:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~DesignConversionReferenceMatchingRuleTests"
```

`ProjectWikiCodeDocumentationReferenceMatchingRuleTests` checks the ProjectWiki
frozen-reference adapter for C# documentation evidence ids,
`ProjectWikiAngularCodeDocumentationReferenceMatchingRuleTests` checks the
separate Angular adapter, and
`ProjectWikiSqlCodeDocumentationReferenceMatchingRuleTests` checks the separate
SQL adapter. The fixture creates only in-memory fake paid provenance; it does not
publish a real paid corpus, does not call teacher/model, does not generate DPO and does not
launch training. The tests prove the canonical payload shape `schema` →
`subject_id` → `answer` → `evidence_ids`, the ordinal sorting, an exact-set match with
another order of the ids, no match for missing and extra ids, a fail-closed
duplicate/malformed/wrong-schema/unsafe subject/unsafe ids/oversized input,
empty-set semantics, wrong-rule identity rejection before calibration numbers,
corpus subject rejection before calibration numbers, same-domain foreign
evidence false-hit 0, the mutation sensitivity and that `FromAnswer` takes only an
explicit subject plus typed `ProjectWikiAnswer.EvidenceIds` and not a regex from prose.
Separate C#, Angular and SQL tests use identical evidence-id strings for
C#/Angular/SQL payloads to prove that one common DomainTag
`project-local-wiki` by itself no longer mixes the subjects. The SQL tests
additionally check that `.sql`, `procedure:` and SQL-looking prose are not an
authority without a typed subject.

The focused command for the ProjectWiki C#/Angular/SQL reference matching rules:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~ProjectWikiSqlCodeDocumentationReferenceMatchingRuleTests|FullyQualifiedName~ProjectWikiAngularCodeDocumentationReferenceMatchingRuleTests|FullyQualifiedName~ProjectWikiCodeDocumentationReferenceMatchingRuleTests"
```

The honest boundary next to the ProjectWiki answer composer: the existing field
`ExactEvidenceAccuracy` in `ProjectWikiAnswerComposerTrainingRunner` stays a
historical subset gate: it checks that the required evidence ids are present
in the answer but does not forbid extra ids. The new frozen-reference instrument is
separate and stricter: candidate/reference payloads must have exactly equal
evidence-id sets.

The batch routing next to this slice is pinned by exact class-boundary terms:
`FrozenReferenceCorpusTests` and `ReferenceMatchingRuleCalibrationTests` go in the
existing group `teaching-translation-dpo`, because they check the generic
calibration contract for the boundary of further training/translation/DPO, while
`RepositoryOwnedReferenceCorpusManifestTests` goes in
`repository-owned-training-artifacts`, because this is storage sealer/opener for
repository-owned frozen reference corpus bytes.

## A fast targeted run from the changed test files

If a small edit changed one or several test files, one can first
get a human explanation of which main groups are affected:

```powershell
.\tools\test-batches\select-impacted-batches.ps1 -ChangedSince origin/codex/dpo-implementation
```

`-ChangedSince` suits a delta between commits that is already committed. For a
dirty working tree pass concrete files through `-ChangedPath` or
`-ChangedPathsFile`, because uncommitted changes are not visible yet
`git diff --name-only <base> HEAD`.

For several dirty paths use `-ChangedPath path1,path2` or a file
with a list through `-ChangedPathsFile`. The launchers switch off positional
parameters, so that the second path cannot accidentally become `RepoRoot` or another
service argument.

The passed paths are brought to a full path inside the current repository:
a repeat of one file in a different case is counted once, while a path outside the
working copy stops the selector. So a targeted run cannot accidentally
check a "similar" file from a neighbouring folder.

The same logic is built into the PowerShell launcher. It computes `-Only` itself from a
live C# parse of the test classes and the current list of groups, then passes only the chosen batch ids into the
WSL runner:

```powershell
.\tools\test-batches\run-test-batches.ps1 -ChangedSince origin/codex/dpo-implementation -NoBuild -MaxLeaves 2
```

C# test harnesses that launch `.ps1` directly use a common
test-only resolver of PowerShell. On Linux/WSL only PowerShell Core from
`PATH` is permitted: first the ordinary Unix name `pwsh`, then the Windows-style name `pwsh.exe`.
The second variant is needed for WSL: the Codex runtime can add Windows PowerShell
Core to `PATH` exactly as `pwsh.exe`, although this is still the new PowerShell Core and
not the old Windows PowerShell. Linux/WSL must not go to
`powershell`/`powershell.exe`, because this is Windows PowerShell 5 and it can
hide a portability defect instead of an honest red test. On Windows
`%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe` is checked first,
then `PATH` in the order `powershell.exe`, `powershell`, `pwsh.exe`, `pwsh`.
If no shell is found, the test fails with an explicit `InvalidOperationException` with the list of the
checked candidates. Such a green targeted check proves only the
portable launch of the corresponding PowerShell-based harnesses and not the common
status of the whole batch runner or of the product suite.

When WSL launches Windows `pwsh.exe`, the test harness does not call `wslpath` in a
separate process: it builds the Windows path itself. `/mnt/<drive>/...` becomes an
ordinary `C:\...`, while Linux paths such as `/tmp/...` become UNC paths
`\\wsl.localhost\<distribution>\...`; the name of the distribution is taken only from
`WSL_DISTRO_NAME` and is checked as a safe UNC segment. If this name is
absent or the path cannot be converted without guessing, the launch fails explicitly.
The generated launcher of the first local stage of training applies the same
boundary only to known file values: `server_command_path`, the values
after `--ready-file`, `--artifact-db-root`,
`--measurement-gate-thresholds-file` and the six environment variables with the paths
checkpoint/tokenizer/adapter/cache/registry/DPO-pairs. Tokens, salt, digest,
model id, refs and the other non-path values stay byte for byte the same;
private JSON is not rewritten during the launch.

In the extension-token-quality artifact JSON private references can keep the
Windows spelling `C:\Projects\llm_mvp_core\...`; Linux/WSL must not read
such a string as a relative file. The producer of evidence files in this
group writes a stable reference to the current canonical repo and not the runtime path
of a concrete WSL launch. The consumers of artifact references use a common
test-only resolver: refs of the current canonical repo are converted into the current
`RepoRoot`, relative refs under `artifacts/...` are also read from `RepoRoot`, and
sibling files such as `request.json` are derived only after the response file has been
resolved. References to the old sibling `llm_mvp_core-DpoImplementation` and to
external repos are fail-closed through `InvalidOperationException`.

The tracked evidence of this group must be idempotent: if the code, the
source data and the chosen batch did not change, a repeated launch has no right
to rewrite the committed JSON only because of the current clock or because the test
started from WSL. For this the production machines PromptToTask, OrchestrationReasoning
and SkillSelection keep the real UTC time by default, but the test fixtures
pass a fixed `savedAtUtc`. All repo-owned fields `source_state_ref`,
`output_files` and loader diagnostics are written in the single form
`C:\Projects\llm_mvp_core\...`; external paths stay external and are not masked.

The same rule holds for the baseline candidate of PromptToTask from the training
split: the test creates the committed checkpoint, manifest, lifecycle export and
reports with a fixed `savedAtUtc`. The first launch after a clean checkout, a
repeated launch from Windows and a repeated launch from WSL must leave one and
the same canonical path `C:\Projects\llm_mvp_core\...` and not change the SHA-256 of the
tracked evidence if neither the input rows nor the code that builds the
candidate changed.
The check of such a slice: launch `extension-token-quality`, take the SHA-256 of all
tracked files under `artifacts/extension-runtime-token-quality-learnability`, then
launch the same batch once more and make sure that the second run did not change a single
byte of the tracked evidence.

A green result of such a slice proves only the portability of reading the current
artifact refs and the protection from the old sibling checkout. It does not mean that the
next separate red checks of the same group have already been repaired: the user-facing
improvements screen still has to actually show the adaptive task/plan/skills.

### A self-contained bundle for the OrchestrationReasoning checkpoint

`OrchestrationReasoningMachine.SaveCheckpointAsync` publishes neither a single JSON
nor only the triple `checkpoint + manifest + source-admission-proof`. The live
portable artifact is the whole folder of the checkpoint bundle: the proof lies next to the checkpoint and
the manifest, and under the bundle-local source-material refs lie copies of the
payload, the source manifest, the admission ledger and the admission evidence. The checkpoint and
the proof must refer only to these relative bundle-local paths; the temporary
corpus from which the state was trained is not a part of the
trusted loading after the saving.

Therefore the portability test copies or moves the whole bundle folder. Copying
only the `*.json` triple without the sibling proof file and without the real
`source-materials/<n>/payload.jsonl`,
`source-materials/<n>/manifest.json`,
`source-materials/<n>/source-admission-ledger.json`,
`source-materials/<n>/source-admission-evidence.json` does not prove
portability and must be fail-closed on a fresh load. On a fresh load the proof
opens the bundle-local source materials anew, compares the SHA-256 of the payload/manifest/ledger/
evidence with the receipt and assembles learned-state/admission anew; rooted
Windows/Unix/UNC refs, a `..` traversal and a mismatch of the persisted manifest refs with the
proof refs must stop before the surrounding checkout or cwd is used.
The saving publishes `payload + source manifest + ledger + evidence + proof +
checkpoint + manifest` in one transaction: on an error or a cancellation the new files and the
empty bundle folders created only by this attempt are rolled back together.

### The portable hash contract for the TOKEN-04 scored JSON projection

TOKEN-04 `output_hash` is computed over a narrow indented JSON projection of the answer and
not over the full response file. In `System.Text.Json` the indented newline depends on
the platform: Windows gives CRLF, Linux/WSL gives LF. Therefore identical JSON could
receive different SHA-256 when recomputed in WSL, although the projection did not change in
content.

The contract for the scored projection is now explicit: before `output_hash` all real
line breaks inside the projection are normalized to the canonical CRLF. This keeps the
historical committed hashes of TOKEN-04 and makes the generation/check the same
on Windows and Linux/WSL. File artifacts that are already written as UTF-8 without a
BOM with LF stay a separate file contract; CRLF concerns exactly the
string of the projection that is hashed.

Generating the capture/input rows for adaptive-effect-gap-02:

```powershell
pwsh ./tools/token-04-rerun-after-quality-gap-repair-01.ps1 -RunId "token-04-rerun-after-adaptive-effect-gap-02" -PhaseId "TOKEN-04-RERUN-AFTER-ADAPTIVE-EFFECT-GAP-02" -OutputPrefix "token-04-rerun-after-adaptive-effect-gap-02" -UserAdaptiveAssetRoot "artifacts/extension-runtime-token-quality-learnability/adaptive-effect-gap-02/user-cache"
```

Scoring generated input rows:

```powershell
pwsh ./tools/token-quality-full-host-scorer.ps1 -InputPath "artifacts/extension-runtime-token-quality-learnability/token-04-rerun-after-adaptive-effect-gap-02-quality-scoring-inputs.jsonl" -PairInputPath "artifacts/extension-runtime-token-quality-learnability/token-04-rerun-after-adaptive-effect-gap-02-fresh-pair-results.jsonl" -PhaseId "TOKEN-04-SCORE-AFTER-ADAPTIVE-EFFECT-GAP-02" -OutputPrefix "token-04-score-after-adaptive-effect-gap-02" -NextBoundedWorkOrder "QUALITY-SEMANTIC-GATES-03: adaptive effect is now visible, but quality gates and semantic-quality gates must still be repaired/evaluated before token savings or semantic claims."
```

The minimal WSL check of this contract:

```bash
dotnet test Tests/LlmFromScratch.Tests.csproj --filter FullyQualifiedName~ExtensionToken04QualityScoringArtifactsTests.ScoredJsonProjectionHash_CanonicalizesLfAndCrlf --no-restore --nologo
dotnet test Tests/LlmFromScratch.Tests.csproj --filter FullyQualifiedName~ExtensionToken04QualityScoringArtifactsTests.Token04ScoreAfterAdaptiveEffectGap02Artifacts_ShowAdaptiveEffectButNoQualityOrTokenClaims --no-restore --nologo
```

These checks prove only the portable projection hash and the repeated
checkability of the current 108-row artifact. They do not prove token savings,
semantic quality, learnability, training, checkpoint promotion, locator update
or final extension readiness.

### The narrow portability of reading host sources for the check of quality semantic gate 19

The check of quality semantic gate 19 reads source/launcher files of three known
host repositories only through a separate test-only whitelist: the Claude, Cursor and
Codex host adapters. This whitelist contains exactly six canonical Windows
refs and maps them under the runtime parent of the current `RepoRoot`, therefore the same
test reads `C:\Projects\...` on Windows and the corresponding runtime path in
Linux/WSL without a hardcoded `/mnt/c`.

This portability concerns only the inspection test. It does not widen the common
artifact resolver `ExtensionRuntimeTokenQualityArtifactPaths`, does not permit
reading arbitrary sibling repos and does not change the product behaviour of `TargetLocator`.
New host paths are added only by an explicit edit of the whitelist and must
stop fail-closed if the path is empty, relative, a traversal, belongs to the
current core repo or an unknown host repo, or is not among these six files.

### Portable reading of source roots for the classifier of development stages (`WDA-01`)

The tests of the classifier of development stages (`WDA-01`) validate that
the source-ledger rows point at existing exact source paths/files in the
user's external library and in the current repository, while scoring uses the
semantic fields of a source-ledger row. This boundary does not read document contents
for scoring and does not prove a content-backed classification; bringing the
classifier to a content-backed classification stays a separate product
debt. The files must not be copied into `Tests/`, replaced by fixtures or skipped
on Linux/WSL: if the root is not found or lacks the exact required files, the test
must fail closed with a message saying which candidates were checked and which files were
missing.

The order of root resolution:

1. Repository source root: first `XIIGEN_WDA01_REPOSITORY_ROOT`, otherwise a search
   upwards from `AppContext.BaseDirectory` to the solution marker `LlmFromScratch.sln`.
   The root is accepted only if it has the solution marker and the two source files
   that are used by the held-out rows.
2. Orchestrator experiment source root: first a non-empty
   `XIIGEN_WDA01_ORCHESTRATOR_EXPERIMENT_ROOT`; if it is set and wrong, the
   resolver is fail-closed and does not fall back to the legacy one. The legacy override
   `XIIGEN_ORCHESTRATOR_EXPERIMENT_ROOT` is used only when the new env
   is absent or empty. If both envs are absent/empty,
   Documents-backed library `Documents/xiigen/llm mvp/orchestrator experiment`.
3. External source root: first `XIIGEN_WDA01_EXTERNAL_SOURCE_ROOT`, otherwise
   Documents-backed library
   `Documents/xiigen/llm mvp/external-sources-training-sets/wave-1/CB4-stage-3-pairs`.

On Windows the Documents root is taken from `Environment.SpecialFolder.MyDocuments`.
On Linux/WSL the resolver additionally checks the native mount
`/mnt/c/Users/<profile>/Documents/...`: it enumerates only one level of
profiles under `/mnt/c/Users`, does not scan drives recursively and does not call
`wslpath`. If more than one profile gives valid required files, the resolver is
fail-closed with `WDA01_AMBIGUOUS_SOURCE_ROOT`, lists the roots found and asks
to set an exact env override. If the env override contains a drive-qualified Windows path such as
`C:\Users\...\Documents\...`, the resolver tries it as the original string and then
as `/mnt/<drive>/...`, so that Linux does not take a Windows path for a filename.

### Portable checks of the registry of training adapters

A part of the checks `DomainModelRegistry` stays Windows-only on purpose, because
it proves exactly the Windows share/handle oracle: one process holds
a file descriptor, while the second write path must be fail-closed before the publication. Such
a scenario cannot be honestly moved to Linux through `FileShare.None`, because
Linux does not make the same share bans mandatory for a neighbouring file
opening.

The portable lock contract on both operating systems is proven by the neighbouring
cross-process check: a separate helper process holds the byte-range lock
`.registry.json.lock`, while the registry must wait until the timeout, publish
nothing and then recover after the lock is released. It is exactly this
check that is common to Windows and Linux.

The rollback checks do not use Windows FileShare as a blocker. They go
through an internal test seam right before the real restoration of the old
`registry.json`: the seam throws `IOException`, the publication has already had time to leave a
backup or a zero-byte absence marker, and the next launch of the registry must restore
the previous state and remove the recovery garbage. In production this seam is always
`null`, therefore the working behaviour does not change.

The check of an unreadable ordinary file first checks what the platform is able to do.
Windows uses an exclusive handle. Linux is admitted only if a probe with
`chmod 000` really receives `UnauthorizedAccessException`; a privileged
Linux/WSL, where the process reads the file anyway, honestly gets a skip with a clear
reason. This is better than a green result from `FileShare.None`, which on
Linux does not prove that an ordinary file is unreadable.

The minimal WSL check after a change of the root resolution:

```bash
cd /mnt/c/Projects/llm_mvp_core
dotnet build Tests/LlmFromScratch.Tests.csproj --no-restore --nologo
dotnet vstest Tests/bin/Debug/net9.0/LlmFromScratch.Tests.dll --TestCaseFilter:"FullyQualifiedName=LlmFromScratch.Tests.WdaOrchestrationExperimentTests.WDA01_DocumentClassification_ClassifiesAllCanonicalSubPhases|FullyQualifiedName=LlmFromScratch.Tests.WdaOrchestrationExperimentTests.WDA01_Wave2CenterBatch001HeldOut_ClassifiesAllRows|FullyQualifiedName=LlmFromScratch.Tests.WdaOrchestrationExperimentTests.WDA01_SourceRootResolver_TranslatesWindowsOverrideToWslMount|FullyQualifiedName=LlmFromScratch.Tests.WdaOrchestrationExperimentTests.WDA01_SourceRootResolver_DiscoversMountedWindowsDocumentsProfileOnLinux|FullyQualifiedName=LlmFromScratch.Tests.WdaOrchestrationExperimentTests.WDA01_SourceRootResolver_RejectsInvalidNewOverrideBeforeLegacy|FullyQualifiedName=LlmFromScratch.Tests.WdaOrchestrationExperimentTests.WDA01_SourceRootResolver_FailsClosedWhenTwoMountedWindowsProfilesAreValid"
```

For a test-only candidate activation in the check of the active product API target binding
(quality semantic gate 17, QSG-17) it is not enough that the files checkpoint/manifest
simply exist, are parsed as JSON and have matching hashes. A candidate
created by the check of the target/rollback/locator candidate set (quality semantic gate
16, QSG-16) counts as safe for such a local activation only if the
real production loaders accepted all three machines: PromptToTask,
OrchestrationReasoning and SkillSelection. This is important because of strict contracts:
OrchestrationReasoning requires the current schema/provenance proof, which can be
rehydrated from the source materials; the source refs in the proof are portable
relative paths only inside the tree of the checkpoint directory, and at loading
empty, rooted Windows/Unix/UNC and `..` traversal refs are rejected, fail-closed, before
the source files are read, so that the candidate asset subtree can be moved without the cwd
fallback. SkillSelection
requires `checkpointSha256` / `checkpoint_sha256` in the manifest and compares it with the
actual checkpoint. The presence of a file, of valid JSON or of a hash recorded in advance
does not by itself prove that the product API will be able to load the candidate
assets.

Before the QSG-17 test-only activation the locator evidence must pass a strict
check of the input refs. The persisted locator must contain exactly three unique
machines (PromptToTask, OrchestrationReasoning and SkillSelection), and for every
row `proposed_target_ref`, `proposed_manifest_ref`,
`target_sha256`, `rollback_ref` and `rollback_sha256` are mandatory. The SHA must be 64-character
hex, the refs must be only repo-relative: without rooted Windows/Unix paths, without a
`..` traversal, after the resolution stay inside the exact target/rollback
artifact roots and match the canonical checkpoint/manifest paths from the QSG-16
`BuildMachineAssets`. QSG-17 has no right to complete an absent manifest
ref or to synthesize a missing SHA from the current file: bad evidence fails before the
production loader and the host-shaped probes with a human-readable diagnostic, while a safe
activation still compares the persisted hashes with the actual files.
If the product API itself returns a failed `OperationResult` or an empty response,
QSG-17 also, fail-closed, writes a diagnostic host runtime row with the error
code/message and does not dereference the response before `IsSuccess`.

`RepositoryModelIndexIntegrityGuardTests` checks the shared `models/index.json`
trust boundary directly. The focused cases cover the live repository index,
one-character manifest/checkpoint hash mutations, missing files, path escape,
duplicate `model_id`, manifest-only rows, and reparse-point traversal where the
platform allows creating the link. The consumer regressions live next to their
domains: `Phase08CommonUserTwoLegLifecycleTests` proves a manifest-only
orchestration registry row is not active, and `TranslationModelAssetTests`
proves a corrupt unrelated existing row blocks publish before `models/index.json`
is rewritten.

Targeted command example after building `Tests/LlmFromScratch.Tests.csproj`:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj --no-restore --no-build --filter "FullyQualifiedName~RepositoryModelIndexIntegrityGuardTests|FullyQualifiedName~Phase08CommonUserTwoLegLifecycleTests|FullyQualifiedName~TranslationModelAssetTests"
```

For the adaptive-effect-gap-02 orchestration cache the source materials of the admission lie
inside the checkpoint bundle itself:
`orchestration-reasoning/orchestration-reasoning-v1/source-admission/pattern-*`.
This is not cosmetics of paths but a part of the check of portability: the checkpoint and the manifest
store only bundle-local refs, while the proof file next to the checkpoint rereads the
payload, the manifest, the ledger and the evidence from the same folder. If an absolute
Windows/Unix path, an old sibling checkout or `..` appears in such a ref,
the loader must stop before the file is read.

The same check is mandatory for the target package
`adaptive-learnability-01/user-cache-continued`, which is rebuilt by
`ExtensionQualitySemanticGates16CandidateProbeTests`. For
OrchestrationReasoning every source pattern passes into the trainer not an absolute
`manifestPath` but a bundle-local `learnedStateManifestRef` of the form
`source-admission/pattern-01/manifest.json`. After the generation the test directly
reads `checkpoint.json`, `manifest.json` and `checkpoint.source-admission-proof.json`:
the composite `learnedState.manifestId` must consist of the same `manifest_ref`
that are recorded in the proof, through `;delta:`. Absolute paths such as `/mnt/c/...`
or `C:\...` are forbidden in this field, because the package must survive a move
between checkouts and operating systems; the production loader rightly
compares the checkpoint with the proof and rejects a mismatch, fail-closed.

The narrow check of this scenario is launched from WSL in the root of
`/mnt/c/Projects/llm_mvp_core`, without a restore:

```bash
dotnet test Tests/LlmFromScratch.Tests.csproj --filter FullyQualifiedName~ExtensionQualitySemanticGates16CandidateProbeTests --no-restore --nologo
dotnet test Tests/LlmFromScratch.Tests.csproj --filter FullyQualifiedName~ExtensionQualitySemanticGates17ProductRuntimeVerificationTests --no-restore --no-build --nologo
git diff --check
```

If the second launch cannot use the binaries already built, it is permitted
to repeat it without `--no-build`, but there is no need to launch the full suite or the old
wide batch: this case is proven by the narrow pair of the target package generator →
product-runtime verification.

The ordinary test `ExtensionAdaptiveEffectGap02Tests` has no right to update the
committed fixture. It creates temporary owned assets, checks the API effect and at
the end compares a snapshot of the protected files of the repository before and after the launch.
An intentional update of the committed fixture is done only as a separate
development operation: temporarily switch on the bounded copy helper, rebuild
`artifacts/extension-runtime-token-quality-learnability/adaptive-effect-gap-02` once
through the production `OrchestrationReasoningTrainer.MaterializeAsync` and
`OrchestrationReasoningMachine.SaveCheckpointAsync`, then delete the write-capable
helper before the commit. The final code of the test must have no env switch
that can write into the repository on an ordinary launch.

For edits of the batch infrastructure itself the PowerShell wrapper first launches the
mandatory short guard and only then moves on to the chosen main
groups. If only a fast signal is needed that the main list of groups,
the weak snapshot and the guard have not diverged, add `-FocusedObligationsOnly`: then the
heavy main group does not start.

If such an automatic launch receives a positive `-MaxLeaves`, this
limit is common to the sets of mandatory checks (`focused manifest`) and to the main groups. PowerShell
passes the current remainder to the first child launch, after it ends reads the
growth of `leaf-journal.tsv` and only then decides whether the next
manifest or the main group may be launched. Leaves already closed do not spend the new
remainder on resume. If the remainder became zero, the next child process is not launched:
zero is not passed as `--max-leaves 0`, because for a bash launch this
means the unlimited mode.

With an explicit `-RunRoot` the short mandatory results are written into a stable
neighbouring folder `RunRoot-focused-obligations\<manifest>`. A repeat of the same command
continues the same focused folder, while the main `RunRoot` stays separate and
does not mix its summaries with the short leaf journals.

If a positive `-MaxLeaves` is given without an explicit `-RunRoot`, the PowerShell wrapper
itself chooses one main folder `TestResults/batches-<slice>/run-<UTC>Z`,
prints it as the path for continuation and passes it to the Linux launch. So the
wrapper sees the growth of `leaf-journal.tsv` of the main child process and does not
print a false remainder after a portion that was really executed.

`TestResults` is a working folder of evidence and not a part of the source code.
New results, journals, sequences and hang dumps must live
only there or in another already excluded results folder. The old files under
`Tests/TestResults` were taken off tracking: they can stay on the local
disk as historical evidence, but a new commit must not add them
to the index again.

If one small group inside an already chosen main
group has to be checked, name it through `--leaf-id`. First choose exactly one main
group through `--only`, then name, for example, `--leaf-id leaf-005`. The command
builds the full plan of small groups for this main group, launches only the
chosen portion and leaves the other portions open. Such a folder of
results is checked as incomplete (`-AllowIncomplete`) and cannot be called a
full check of the whole group.

To check the choice without WSL use `-PlanOnly` together with `-ChangedPath` or
`-ChangedSince`. In this mode the wrapper prints the human names of the chosen
groups, the executable `-Only` and the short mandatory checks and then
stops before the tests are launched.

This is the first fast check of a fresh change and not a claim of full-suite green:
a green targeted run says something only about the chosen batches. If the selector did not
find a safe automatic map for a production file, a document, a
deleted file or a C# file with an ambiguous test attribute, it
stops and asks for an explicit `-Only` or a focused manifest without returning a
partial list.

The selector no longer uses `Tests/TestSuiteBatchLegacySnapshot.txt` as a
map of the owners of tests. This weak snapshot can be empty; it stays a
checkable control list of old classes without their own exact
route, but the chosen groups are taken from the current `batches.tsv`, the name of
the test class and the test assembly. The old parameter `SnapshotPath` is kept for the
compatibility of commands and does not determine the route. If one source file is connected to two assemblies, for example
`Tests/DesignConversionModelActivationRegistryTests.cs`, the launcher chooses
both needed addresses: the main group of design conversion and the separate group
of switching on the model.

The automatic choice needs PowerShell 7 with an available built-in Roslyn
(`Microsoft.CodeAnalysis*.dll`). If the parser is unavailable or a method is marked with an
attribute that cannot be reliably linked to xUnit, the choice stops and
requires a manual `-Only`: a partial green check is worse than an honest refusal.

The batch launcher chooses methods through the owner of the class. It takes the full
list of tests of a concrete assembly, assigns every method to the first suitable
row of `batches.tsv` by the name of the class and only then passes the exact names of the
methods to VSTest. A large exact filter is passed through a settings file (`.runsettings`),
therefore long groups do not depend on the limit of Linux arguments. The checking
script compares the results with the saved full list of tests and catches both
missing methods and methods that do not belong in a closed group.

The preparation of the full list of tests is also limited in time: the
limit of a small portion is used (`--leaf-timeout`), and next to the cache the command, the
start and end time, the duration, stdout/stderr and the exit code are saved. If this step
hung, the launcher returns an error and does not accept the old list of methods.

The protection from a hung test process is checked by a separate short
self-check without product tests. It creates a synthetic VSTest that
writes a partial result and hangs, after which the launcher must abort it
by an external limit, save stdout/stderr, the command, `blame-hang.runsettings` and
record the state of the small group as `LEAF_TIMED_OUT` and not as a green
result from an old file.

```bash
bash tools/test-batches/run-test-batches.sh \
  --no-build \
  --self-check-hang-guard \
  --run-root "TestResults/hang-guard-self-check-$(date -u +%Y%m%dT%H%M%SZ)"
```

This command proves only that the protection from hanging and the recording of evidence work. It
does not replace a full batch run and does not mean that the product tests are green.

The self-check of the choice by class does not launch .NET tests:

```bash
bash tools/test-batches/run-test-batches.sh \
  --no-build \
  --self-check-class-first-selection \
  --run-root "TestResults/class-first-selection-self-check-$(date -u +%Y%m%dT%H%M%SZ)"
```

## A narrow check of restoring a publication journal that is split into separate files

The test `LocalArtifactDb_ForcedRotationPreservesReplayRepairListAndRollback`
is now meant for a real launch on Linux and not for a silent successful
exit before the main logic. It checks the restoration of the list of local
publications after a failure while writing this list, a repeat without creating a new
model or sending the result, and a rollback to the previous active local model.
This test does not prove the quality of an external model, training on the full corpus
or the green status of the whole set of tests.

The narrow filter for a manual check:

```bash
env -u PROJECT_WIKI_TRAINING_ARTIFACT_ROOT \
  dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build \
  --filter "FullyQualifiedName=DesignConversionDpoStorageTests.LocalArtifactDb_ForcedRotationPreservesReplayRepairListAndRollback"
```

## A narrow check of the rollover of a local model's publication journal when it fills up

Two checks of the publication journal of a local model are executed in Linux/WSL and do not
silently exit before the main logic. The first checks the rollover of a pair of files when
the operation journal is already full while the projection file is still empty. The second checks the
reverse case: only the projection file is full, but the new generation must be
common to both sides of the journal. The neighbouring checks of the behaviour when a file is
locked are not changed by this edit and are not included in the command below.

The limited command after the test project is built:

```bash
env -u PROJECT_WIKI_TRAINING_ARTIFACT_ROOT \
  dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build \
  --filter "FullyQualifiedName=DesignConversionDpoStorageTests.LocalPromotionJournalSet_OperationPressureRotatesPairWithZeroByteProjection|FullyQualifiedName=DesignConversionDpoStorageTests.LocalPromotionJournalSet_ProjectionOnlyPressureRotatesCoordinatedGeneration"
```

A green result of this command proves only the execution of two scenarios of
rollover when the journal fills up. It does not replace the full set of tests of the project and
does not cover the behaviour when a file is locked.

## A focused check of the measurement noise passport

The slice of the noise passport is checked in a targeted way, without claiming a full-suite green. The basic command for a local build:

```powershell
dotnet build Tests\LlmFromScratch.Tests.csproj -c Release --nologo
```

The focused slice is launched through an exact-method manifest. It intentionally does not
use the substring `FullyQualifiedName~`: the noise passport must now
prove not only set/rows/mean but also the identity of the instrument: the scorer id, the scorer
version, the normalization profile and the metric profile.

```powershell
$runRoot = "TestResults\measurement-noise-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\measurement-noise-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\measurement-noise-focused.tsv -RunRoot $runRoot -Focused
```

If only the xUnit discovery has to be narrowed by hand, a short ad-hoc
filter is permitted, but it does not replace the manifest-bound evidence from runner/verifier:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --no-build --nologo --filter "FullyQualifiedName~MeasurementNoisePolicyTests|FullyQualifiedName~DesignConversionG3NoiseFloorTests|FullyQualifiedName~DesignConversionMeasurementGateTests|FullyQualifiedName~ContinuousLearningTp1EvaluationScoringRunnerTests|FullyQualifiedName~ContinuousLearningTp1EvaluationReviewRunnerTests|FullyQualifiedName~DesignConversionG3AcceptancePolicyTests"
```

The expected semantic matrix: identical repeated scores give a sample stddev of `0` but not a zero floor from `2 * sqrt(p * (1 - p) / N)`; an improvement is accepted only strictly above the floor; a score equal to the floor and a score inside the band do not pass the measurement gate as a proven gain; the absence of a calibration stays the status `difference_not_proven_no_calibration`; until a real passport-bound calibration appears, the TP1 review accepts only `MeasurementNoiseFloor = null` and exactly this status; a passport of another instrument or an inconsistent passport, including another instrument's scorer id/version/normalization/metric profile, gives a fail-closed refusal.

### The compatibility of the measurement fingerprint when a noise passport is added

The canonical fingerprint has two explicit versions. A request that has neither an
expected identity of the scorer nor a noise passport is still serialized with the exact
historical bytes of the schema `design-conversion-caller-admission-measurement-v1`:
markers of the absent new fields are not added there. Therefore existing
records without a calibration need no migration, and the old independent hash references
go on checking the same contract.

The presence of an expected identity or a passport switches on the schema
`design-conversion-caller-admission-measurement-v2`. It contains both
markers, the full expected identity and, when there is one, the full passport with all
repeated scores in the original order. An expected identity without a passport is a
permissible honest description of an instrument that has not been calibrated yet, but all five of its
fields are checked by the same limits of length and of the safe alphabet as in the
passport. A passport without an expected identity is rejected before the hash is computed.

The intermediate erroneous variant "the name v1 plus new passport fields" does not count
as a synonym of either version. If such a fingerprint already got into a temporary
artifact, it must not be rewritten from the old hash alone: the record is recreated from
the full original request. The target manifest additionally launches three
end-to-end independent references of the old format; changing their expected values for the sake of
a green result is forbidden.

## A focused check of the portability of the TP1 evaluation runner

The portable unit tests `ContinuousLearningTp1EvaluationRunnerTests` must
explicitly replace only the publication shell on `FakePublicationBoundary`.
This does not weaken the production runner: `EvaluationRunnerDependencies.Production`
still creates `WindowsEvaluationPublicationBoundary`, while a launch without a
test seam on Linux/WSL must stay a refusal
`TP1_EVALUATION_PLATFORM_UNSUPPORTED`.

The meaning of the slice: fake-client checks on WSL get to their business verdicts and
do not fail earlier at the production Windows gate. The errors must stay
concrete: invalid provenance, permit unused/double, blank output, teacher
failure, cancellation and the capability-invalid guard for a client that wrongly
opens the training capability. A successful fake publication additionally
checks that staging did not leak, while the failure paths did not perform unintended
publish.

```powershell
dotnet build Tests\LlmFromScratch.Tests.csproj -c Release --nologo
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --no-build --nologo --filter "FullyQualifiedName=LlmFromScratch.Tests.ContinuousLearningTp1EvaluationRunnerTests.SuccessfulRun_PublishesOnlyObservationAndManifestWithNegativeInvariants|FullyQualifiedName=LlmFromScratch.Tests.ContinuousLearningTp1EvaluationRunnerTests.InvalidProvenance_AbortsWithoutFinalDirectory|FullyQualifiedName=LlmFromScratch.Tests.ContinuousLearningTp1EvaluationRunnerTests.ProvenanceClaimingMultipleInvocations_AbortsWithoutPublication|FullyQualifiedName=LlmFromScratch.Tests.ContinuousLearningTp1EvaluationRunnerTests.MissingOrDoublePermitIssue_AbortsWithoutPublication|FullyQualifiedName=LlmFromScratch.Tests.ContinuousLearningTp1EvaluationRunnerTests.BlankOutput_AbortsWithoutFinalDirectory|FullyQualifiedName=LlmFromScratch.Tests.ContinuousLearningTp1EvaluationRunnerTests.MidRunFailure_CleansStagingAndDoesNotPublish|FullyQualifiedName=LlmFromScratch.Tests.ContinuousLearningTp1EvaluationRunnerTests.Cancellation_CleansStagingAndDoesNotPublish|FullyQualifiedName=LlmFromScratch.Tests.ContinuousLearningTp1EvaluationRunnerTests.DualEvaluationAndTrainingClient_IsRejectedBeforeEvaluation"
```

Manifest-bound evidence for the portability slice uses an exact-method manifest:

```powershell
$runRoot = "TestResults\tp1-evaluation-runner-portability-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\tp1-evaluation-runner-portability-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\tp1-evaluation-runner-portability-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 8 exact method FQNs and
at least 9 physical xUnit rows. This check is not a full-suite green and does not
replace the separate Windows-only checks of the production publication boundary.

## A focused check of the TP1 ceiling and of the noise passport of the review package

The TP1 local-teacher ceiling accepts from the review package only an honest noise passport
without a calibration: `measurement_noise_floor = null` and
`measurement_noise_status = difference_not_proven_no_calibration`. This does not
raise trust and does not give `PASS`, a TP1 exit, TP2 or DPO-ready. Any non-null
floor, a serialized status `improved_beyond_measurement_noise`
(a proven improvement), `regressed_beyond_measurement_noise` (a proven
deterioration), `indistinguishable_within_measurement_noise` (the difference is inside the noise
floor), `measurement_noise_passport_invalid` (the passport is invalid), any other
status and any new extra field inside `runs[]` must fail closed before
the publication.

```powershell
dotnet build Tests\LlmFromScratch.Tests.csproj -c Release --nologo
$runRoot = "TestResults\tp1-local-teacher-ceiling-noise-passport-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\tp1-local-teacher-ceiling-noise-passport-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\tp1-local-teacher-ceiling-noise-passport-focused.tsv -RunRoot $runRoot -Focused
```

## A focused check of the admission of a DPO pair

The slice of the pair admission checks the contract of provenance, the customs factory,
the nullable slot in `DpoBatch`, the admission-aware `DpoDataset` loader and the guard of a direct
creation of a poor `DPO.Models.DpoPair`. This is not a full suite: the current
translation/Wiki/DesignConversion/Capability scopes bring the common count of product
bridges to `5/5`, while the separate trainer-door slice below closes the protected
trainer entrances as `3/3`. A legacy batch without an admission is now read and
evaluated, but the mutating `Step`/`StepMany`/`StepVector` fail with a typed
`DPO_PAIR_ADMISSION_MISSING` before the mutation permit.

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~DpoTrainerPairAdmissionTests|FullyQualifiedName~PoorDpoPairConstructionGuardTests"
```

Manifest-bound evidence is launched without `-NoBuild`, so that the runner itself builds
the current `DPO.dll` and `LlmFromScratch.Tests.dll`, and then the verifier pins the
focused scope and the ban on a full-suite claim:

```powershell
$runRoot = "TestResults\dpo-pair-admission-contract-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\dpo-pair-admission-contract-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\dpo-pair-admission-contract-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: the root `state.txt` = `FINISHED`,
`verification_scope=FOCUSED`, `full_suite_claim_allowed=false`, one manifest
row, 25 exact FQNs and 25 physical xUnit rows, non-empty DLL
`11.DPO/bin/Release/net9.0/DPO.dll` and
`Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll`. The semantic status: the
dataset prerequisite is ready, legacy rows have `Admission=null`, complete
author/issuer rows with the exact-case `Prompt`/`Chosen`/`Rejected` create an admission
through customs, the public `Rows` does not allow mutating the private snapshot by a downcast,
duplicate/wrong-case core/admission fields fail closed, the paid side is readable but
not trainable. The Roslyn semantic guard pins customs as the only legal
product-training construction site; the translation held-out stays an explicit
evaluation, while an external experiment counts as a historical prohibited/non-product
site and is not part of the product allowlist. The self-fixture of the guard covers
unqualified, qualified, `global::`, type alias, namespace alias,
a cross-file global alias from a separate source file, a target-typed return/local and a
target-typed property initializer; the actual repo census compiles all scanned
source trees in one semantic compilation, therefore a product file need not
contain the text `DpoPair` next to a target-typed `new()`. Every
`BaseObjectCreationExpressionSyntax` is checked by the semantic model, while a DPO-like
syntax with a unresolved/null/error type fails fast instead of giving a false negative.
This manifest stays bridge/contract evidence; the trainer door is proven by a
separate focused manifest below.

## The check of the quarantine of old DPO artifacts

The check of the quarantine answers a simple human question: all old
three-field pairs and old seed-run folders are recorded as a historical base, and
not one such file can become training material again unnoticed. Therefore
it scans the historical `dpo-runs` inside the source artifacts of the project,
for example `43.LearningLocalWikiData/artifacts/.../dpo-runs/.../dpo-pairs.jsonl`.

The root `Results` and `TestResults` are not a source of training pairs. These are
working folders of evidence of the current launches, service folders
with limited rights can stay there. The scan of the quarantine must cut off only
`Results/...` and `TestResults/...` from the root of the repository: an inaccessible folder
of test results must not break the check of the manifest and must not get into the
list of historical DPO artifacts. Nested folders with the same names are not
hidden: `docs/plans/Results/...`, `artifacts/Results/...` or
`training-data/.../Results/...` can be a real historical base, and
the manifest must see the `dpo-runs` that lie there.
The historical `artifacts` are not excluded in this case, because it is in them that the
checked base lies. The old root `evidence/run` also counts as runtime output,
but nested folders `evidence` inside the documentation or training-data are not
hidden: if a historical `dpo-runs` appears there, the manifest must see
and describe it.
An ordinary folder of the project must not be skipped silently: a reading error outside the service
runtime folders means a red check, because otherwise a real old
training file can disappear from the traversal without a record in the quarantine. The jsonl hashes
are computed over canonical UTF-8 text ignoring the service BOM and with the line
breaks `LF`, so that one and the same git file is checked in the same way from Windows and
Linux working copies.

The narrow check of this contract:

```powershell
wsl.exe -d Ubuntu-24.04 --cd /mnt/c/Projects/llm_mvp_core --exec /usr/bin/timeout 180s dotnet vstest Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll --TestCaseFilter:"FullyQualifiedName~LegacyDpoArtifactQuarantineManifestTests"
```

## A focused check of the DPO trainer pair admission door

This slice checks the last fail-closed door right in
`DpoTrainer`: all mutating entry points `Step`, `StepMany` and `StepVector` require a
passport before the server mutation permit is requested, before the optimizer/RNG mutation and the publication of
checkpoint/artifacts. A missing admission gives a typed
`DPO_PAIR_ADMISSION_MISSING`; `PaidExternalModel` on the chosen or the rejected side
gives a typed `DPO_PAIR_ADMISSION_PAID_MODEL_SIDE`. `StepMany` and `StepVector`
first check the whole collection, therefore valid-first/bad-later does not change the model
and does not create artifacts. `EvaluateMany` stays read-only and accepts a missing
or a paid admission.

```powershell
$runRoot = "TestResults\dpo-trainer-pair-admission-door-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\dpo-trainer-pair-admission-door-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\dpo-trainer-pair-admission-door-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 23 exact FQNs and 23
physical xUnit rows. The semantic status: protected trainer entrances `3/3`,
a legacy `DpoDataset` batch stays `Admission=null`, a vector valid-first/bad-later
and a null nested batch fail before the permit, the external historical experiment runner is not
patched to mint an admission and also stops at the trainer door. A valid passport does not replace
`DpoMutationAdmissionCapability`: an absent or a revoked permit keeps the old
mutation-denied refusal without a change of the weights.

## A focused check of the owner reconciliation at the boundary of changing live weights (13 November 2026)

This slice checks not the presence of a permission but the CORRECTNESS OF THE ADDRESS: whether the declared
owner matches the set of weights that will actually change. The class is
`Tests/ExperimentFixes/DpoMutationOwnerIdentityTests.cs`, eleven checks. The six former ones
work on fingerprint strings made different in advance and describe the boundary of the capability. The five added on
13 November 2026 go along the real path "producer of the recipient → trainer": a pair of models with a
reproducible filling, installed overlays with pinned seeds, a captured
recipient, and the reconciliation fires right in the constructor of the trainer, before the results folder is
created and before the first pass of the model.

What exactly the added checks prove. An honest repeat of one owner over one real
recipient passes every time, including a repeated capture of the recipient over the same
objects of the model. A substitution of the overlay of another project captured from the same checkpoint
file is refused with the named code `DPO_TRAINER_DECLARED_OWNER_OVER_FOREIGN_WEIGHTS`: for such
recipients the content of the frozen reference, the names of the keys and the bytes of the weights match, and only
the objects of the quantities stay different, and it is exactly this that the live identity of parameters distinguishes. The refusal
happened before the weights were changed: the values of all quantities, the step and both moments of the optimizer, the state of the
random stream were compared before and after and did not change. A second owner on weights already pinned
is refused with the code `DPO_TRAINER_WEIGHTS_CLAIMED_BY_ANOTHER_OWNER` through the common register of the issuer, while
over its own set of weights it passes. The ordinary issuer
(`ServerOwnedLegalTrainingTeacherAdmissionLease.IssueDpoTrainerMutationAdmissionCapability`)
carries the declared owner from the server admission, and an empty assignment receives the named refusal
`LEGAL_TRAINING_UNKNOWN_PROJECT_DESTINATION`. A second honest attempt of the same project after the
model is reloaded passes, because the half "owner → set of weights" acts within
one lease; a substitution inside one lease is still refused.

```powershell
dotnet build Tests\LlmFromScratch.Tests.csproj
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build --filter "FullyQualifiedName~DpoMutationOwnerIdentityTests" --logger "console;verbosity=detailed"
```

The expected result is read BY THE NAMES of the checks and not by the field "total": it counts only what was selected
by the filter. All eleven are green. The sensitivity was checked by restoring the former formula of the fingerprint
(the content of the reference plus the names of the keys, without the live part): exactly the substitution check
`SubstitutingAnotherProjectsAdapterFromTheSameCheckpoint_IsRefusedBeforeAnyWeightChanges` fails, and it
fails by a comparison of values (`Assert.Equal` expected the refusal code and observed "the substitution was accepted")
and not by an out-of-bounds crash or a null dereference.

What this slice does not prove. It does not make the name of an assembly a checkable identity: under a permitted
name one can issue a capability to oneself and declare any owner, and the first of the former checks
reproduces this bypass directly. A fresh lease plus a substitution by the very first move is not caught by it either.
Both cases are closed only by the trusted list "project → its model", the separate work of record 117
of the single registry of transfers. The slice does not measure the quality of training: there is not a single training step in it.

## A focused check of rich pair authorship and FileDpoPairStore v5

This slice checks the authorship of the sides of a rich continuous-learning DPO pair, the
strict v5 persistence in `FileDpoPairStore` and the DesignConversion single/atomic
intake projection before the durable pair store. The capability bridge and the ModelServer handoff
now consume these typed author kinds downstream: the common count of admission bridges
became `5/5`, while the protected trainer entrances are closed by a separate trainer-door
manifest as `3/3`.

The targeted local check:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~ContinuousLearningDpoPairAuthorshipPersistenceTests|FullyQualifiedName~DesignConversionDualTargetTeacherExternalConsumptionTests.LocalArtifactPairProjection|FullyQualifiedName~DesignConversionDpoStorageTests.LocalArtifactDb_RunTrainingIntakeAsync_PersistsApprovedPairsThroughDurableStoreBeforeRunner|FullyQualifiedName~DesignConversionDpoStorageTests.LocalArtifactDb_RunTrainingIntakeAsync_ExactDualTargetTeacherAggregate_PersistsOnlyOrderedTrainChildrenBeforeCoordinatorFailure"
```

Manifest-bound evidence is launched without `-NoBuild`: the runner itself builds the
current Release DLLs, writes the physical TRX and pins the focused scope.
The verifier is launched with the same manifest and `-Focused`.

```powershell
$runRoot = "TestResults\rich-pair-authorship-store-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\rich-pair-authorship-store-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\rich-pair-authorship-store-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 19 exact method FQNs and 45
physical xUnit rows. The difference is intentional: the tamper theory expands into three
cases (one-sided authorship, an undefined enum and a forged OpenTeacher passport);
two forged deterministic-no-external theories expand into 9 classes of
contradictions each for the persistence and transaction gates; two unsafe RequestId
theories expand into 5 classes: empty, whitespace-only, trimmed, control
char and overlong. The check proves the constructor immutability/passport rules,
router mappings, permitted OpenTeacher side, rejection of unknown/contradictory
events, external provenance-to-side linkage, exact deterministic-no-external
provenance and safe RequestId for non-OpenTeacher v5 authors, v5 restart/roundtrip,
identity mutation by author,
v4 readable-but-not-training-ready legacy, atomic group child validation and
DesignConversion single/atomic intake projection without v4 fallback.

Storage-local regression keeps two separate external-teacher fixtures: passport
and `OpenTeacher`/`LocalModel` side authorship without
`independent_preference_proven=true` is still rejected as
`DESIGN_CONVERSION_DPO_PAIR_AUTHORSHIP_MISSING_OR_INVALID`, while the
allowlisted ordinary local-promotion fixture adds that independent-preference
proof but does not set the dual-target corpus marker
`runtime_rejected_independently_evaluated=true`. So the single-pair bridge does not
bypass the rich authorship contract and at the same time does not pretend to be a corpus-admission
path, which is checked by separate atomic external-consumption tests.

The order of the guards in the closed executor with legal authority is pinned separately:
the absolute legal ban on using the output of a closed proprietary model
as a training target is checked BEFORE the validity of the pair's passport.
The pre-flight legal check gathers the distinct teacher passports of the training
rows and judges them by the same primitive of legal authority as the combined
pre-flight check, therefore the refusal stays identifiable as a legal one
(`LEGAL_TEACHER_CLOSED_PROPRIETARY_DENIED`, `LEGAL_TEACHER_NOT_ALLOWLISTED`) and not
as a refusal because of a faulty record
(`DESIGN_CONVERSION_DPO_PAIR_AUTHORSHIP_MISSING_OR_INVALID`). A strictly
deterministic path without an external teacher does not get into the legal batch and
passes as before. The order is pinned by the check
`DpoTrainerPolicyCheckpointBridge_ClosedProprietaryTeacherDenialPrecedesAllowlistFailure`.


The bridge no longer builds the comparison models of the proof that the continuation is unchanged
itself. It asks the injected supplier for them through the entry point "give the comparison set"
of the narrow contract of continuation, while it still computes the fingerprint of the expected state
on its own side. This restores rule 2 of the project ("fabric first"):
the injected supplier became the only source of language models for the bridge, and the
creation of a model no longer occurs in the bridge file even once. A continuation path on a
supplier without a continuation contract, and also a supplier of a continuation contract
that did not override the comparison entry point, refuse with the closed code
`DESIGN_CONVERSION_DPO_POLICY_BASE_VERIFICATION_MODEL_SET_UNAVAILABLE`.

The comparison set is expendable: the admitted checkpoint is loaded into it, and
it does not touch the trained models. Therefore it comes through a separate entry point and not through a
repeated request for the set of trained models: the counter of requests to the
supplier is not increased by this entry point, comparison requests have their own counter.
An observation that matters for future checks: the role of a model (policy, reference,
fresh load) affects the seeding of the canonical topology of small corrections but **does not
survive the loading of a checkpoint**: after the loading the state of the three roles is
determined by the checkpoint itself. Therefore a comparison of the roles makes sense
only before the loading and only under deterministic seeding; this is exactly how the
check `ProviderSuppliedVerificationSetMatchesBridgeOwnedConstructionByteForByte` is built.
The refusal of the cast and the default refusal are pinned by the check
`ContinuationVerificationSetIsFailClosedWithoutContinuationContract`.

The boundary against forging the provenance of the execution state was widened by exactly one
server fact. The detector of a claim of trained inference is built as a ban by
default: any truthful provenance label that is not in the list of server
facts without authority counts as a claim. The label "the repository contract
of training pairs is valid" was put on this list because the gate that checks it
concerns only the routes that are SWITCHED ON: with a switched-off contract there is nothing to
decline, and `Ok(true)` answers the question "did the check decline the contract?" and does not
claim that the contract exists. The mode is carried by the paired label "switched on", and it is
truthfully False. This label is not a claim of being trained.

Why putting it on the list did not become a hole for forgery, and this is pinned by a permanent check:
`SubmitAndEvaluateAsync_ClientMetadataCannotForgeServerOwnedRepositoryOwnedDpoValidity`:
what the client sent does not get into the provenance of the execution state at all, neither
under the bare name of a server fact nor under the namespace of the request. The check
distinguishes the owner of the value on purpose: the client sends a value
OPPOSITE to the one that the server will compute, and the server's one must stay in the
provenance. The sensitivity was proven by a mutation: with the entry removed from the list
both checks turn red, this one and the check of the trainable execution flow.
The same separation of duties holds for `IncrementalTrainerDpoWiringTests`:
a structurally bad teacher passport stays inside the pair as input data for the
check of the trainer's admission, but a trusted object of the authorship of the `OpenTeacher` side
is created only for a passport that already passes the production contract of a reference
to an open teacher. Therefore the negative tests of bad passports get to the
boundary of the trainer and do not fail prematurely inside the test fixture.
Independent-preference proof is immutable payload-custody governance, so the
fixture stamps it before custody binding; reviewer approval evidence remains a
separate mutable transition that the local artifact DB later records and
rebinds without changing teacher content.

## A focused check of the admission of a translation pair

This slice checks only Prompt 10 translation substage 2/5: the handoff issues an
admission from a valid passport of the row, the bridge carries it into the training
`DpoBatch`, the held-out evaluation batch stays without an admission, and the raw
Prompt/Chosen/Rejected must not be changed after the passport is issued. This is not a full suite:
historically this manifest was substage 2/5; the current total picture after
Wiki, DesignConversion and Capability is `5/5` product bridges with admission.
The protected trainer entrances are checked by a separate trainer-door manifest as
`3/3`.

The targeted local check:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~TranslationDpoTrainingHandoffTests|FullyQualifiedName~TranslationDpoTrainerBridgeTests|FullyQualifiedName~TranslationHandoffPerSideAuthorshipTests"
```

Manifest-bound evidence is launched without `-NoBuild`: the runner itself builds
the current DLLs, writes the physical TRX and pins the focused scope. The verifier must
be launched with the same manifest and `-Focused`.

```powershell
$runRoot = "TestResults\translation-pair-admission-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\translation-pair-admission-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\translation-pair-admission-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 38 physical xUnit rows
for the translation handoff/bridge/authorship, the admission issuer is exactly
`TranslationDpoTrainingHandoffBuilder`, both sides are `User`, the fingerprint is over the raw
pair, held-out `DpoBatch.Admission = null`.

## A focused check of the admission of a Wiki pair

This slice checks only ProjectWiki bridge substage 3/5: the DPO metric runner
issues an admission for the training `DpoBatch` that go into `DpoTrainer.StepMany`,
while the held-out tokenization and the pair diagnostics stay evaluation-only with
`DpoBatch.Admission = null`. Both sides of a Wiki pair are now admitted as
`DeterministicGenerator`, because the current 11 product pipeline converters
build `ProjectWikiDpoMetricPair` from the deterministic seeds/templates/signals, without a
User/Local/Open/Paid source side. This is not a full suite: historically Wiki was
substage 3/5; after DesignConversion and Capability the common count is `5/5` product
bridges with admission; the protected trainer entrances are checked by a separate
trainer-door manifest as `3/3`.

The minimal test seam: `BuildTrainingBatchPreviewForTesting`,
`BuildEvaluationBatchPreviewForTesting` and `batchObserverForTesting` show
which `DpoBatch` is built for preview/tokenization/StepMany/diagnostics; they do not
change the product routing and are needed only to check that a training admission does not
leak into the evaluation path.

The targeted local check:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~ProjectWikiDpoMetricRunnerPairAdmissionTests"
```

Manifest-bound evidence is launched without `-NoBuild`: the runner itself builds
the current DLLs, writes the physical TRX and pins the focused scope. The verifier must
be launched with the same manifest and `-Focused`.

```powershell
$runRoot = "TestResults\project-wiki-pair-admission-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\project-wiki-pair-admission-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\project-wiki-pair-admission-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 4 physical xUnit rows,
the admission issuer is exactly `ProjectWikiDpoMetricRunner`, both sides are
`DeterministicGenerator`, the fingerprint is over the raw `Prompt`/`Chosen`/`Rejected` without the
tokenization prefix `Answer:`, for held-out and diagnostics `DpoBatch.Admission =
null`.

## A focused check of the CodeDocumentation server-owned DPO training lease broker

This slice checks only the server door of admitting a mutation for DPO training on
code documentation. `IServerOwnedDpoTrainingLeaseBroker` accepts the exact
`DpoTrainingContentBatch` and a bounded canonical `trainingRunId`, while
`ServerOwnedLegalTrainingTeacherAdmissionAuthority` issues a lease through the same
server-owned deterministic/bound `AcquireTrainingLease` path but in a separate
namespace `code-documentation-dpo`. Invalid run ids must fail closed with the
existing `LEGAL_TEACHER_TRAINING_CONTENT_INVALID` before a lease is issued.

The check proves only the admission door: a distinct namespace, the exact content
identity, the impossibility of applying the lease to a changed batch through the existing
content-binding seam, and also the refusal of the mutation permit after dispose/revocation.
It does not create DPO, does not train a model, does not load or publish a checkpoint,
does not write reports and does not touch `training-artifacts/**`.

The targeted local check:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~CodeDocumentationServerOwnedDpoTrainingLeaseBrokerTests"
```

## A focused check of the CodeDocumentation server-owned DPO training executor

This slice checks the public consumer over the lease broker:
`CodeDocumentationServerOwnedDpoTrainingExecutor` validates a bounded request before the
mutation/files, rejects an alias `ReferenceEquals(policy, reference)` before the lease and the
LoRA topology mutation, rebuilds `RepositoryOwnedModelCheckpointAddress`
through the layout, captures the caller-owned pair input once through
`DpoPairBatchSnapshot.Capture`, obtains the CodeDocumentation lease and then
passes the same immutable snapshot into the existing
`StableDpoTrainingExecutor`/`11.DPO:DpoTrainer`.

The positive test uses a tiny in-process `LlmModel`, the reference cloned
bit-for-bit from the starting policy, fake repository-shaped temp root outside
the live checkout, one valid DPO step, the SHA-256 of the policy before/after and non-empty final
`dpo_policy_step_000001.bin` / `dpo_step_000001.json` inside the sealed
`ArtifactAddress.CheckpointRoot`. The mutating-list test proves that the broker
can replace a caller-owned element with another authorless row after the content is
obtained, but the training still uses the captured original snapshot, and the content
identity matches the original and not the replacement. The negative tests prove that a
refusing broker and the same policy/reference object stop before
the weights are changed and before a checkpoint directory is created.

A separate positive adversarial test separates two numbers that must not be
mixed. The repository checkpoint step is the place of the model in the chain of saved
weights (`000002` = the second checkpoint). The DPO step count is how many optimizer
steps one launch performs. Therefore a test with the checkpoint address `000002` and
`DpoStepCount = 1` must pass: the trainer writes
`dpo_policy_step_000001.bin` and `dpo_step_000001.json` right into the root of the checkpoint
`000002` and does not require trainer step `2`. This protects the continuation of training from a
saved model instead of starting anew. This does not prove the
CodeDocumentation runner wiring, the production corpus quality or the final weights
publication lifecycle; these links are checked by a separate lifecycle test below.

`CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinatorTests`
closes the focused lifecycle for code documentation. The positive test creates a
small repo-shaped fixture, seals the DPO dataset in `training-data/dpo`,
seals the parent model checkpoint `000001` in `training-artifacts/models`,
then launches the coordinator. The check accepts only this result: the DPO is
opened back from the repository manifest, the policy is loaded through START, one
DPO step is performed through the server-owned lease, the child checkpoint `000002` is published
as `weights.bin` + `manifest.json`, and the next START with the same LoRA description
opens this checkpoint from disk and already sees step `000002`.
The negative test replaces the pairs in the memory of the runner while the old receipt is kept and must
fail before training/publication: the child `weights.bin` and `manifest.json` do not
appear. A separate negative test breaks the receipt as if the process had brought a
DPO passport without an ordered list of pair files; the coordinator must return a
clear error before START/training/publication, and a child checkpoint must not
appear. This proves the lifecycle and the protection from a substituted or a broken
description of the DPO pairs on fixture bytes; it does not launch the real Qwen and does not
claim the quality of the trained model.

The targeted local check:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~CodeDocumentationServerOwnedDpoTrainingExecutorTests"
dotnet test Tests\LlmFromScratch.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinatorTests"
```

## A focused check of the common remote transport below the ModelServer authority

This slice checks neither training nor the publication of a model but the direction of the
dependencies. The common types of the remote manifest/locator/proxy lie in
`21.AgentInfrastructure/ModelServer/*`, so that `26.TrainableRouter` could
route local bootstrap requests without a reference to the executable project
`25.ModelServer`. The ModelServer itself goes on owning admission and the publication of
checkpoints; the common transport does not become a second authority over training.

The main guard is
`DistributedModelArchitectureTests.RemoteRoutingTransportLivesBelowModelServerAuthority`.
It reads the real `.csproj` and checks three things: `26.TrainableRouter` no longer
refers to `25.ModelServer`, both projects use the common
`21.AgentInfrastructure`, and the four moved source files exist in the
lower layer. The other checks of the same class confirm that the former
`RemoteUnitManifest`, `InMemoryRemoteUnitLocator` and `RemoteLogicalUnitProxy`
still execute the same manifest/lookup/proxy contract.

The targeted local check:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~DistributedModelArchitectureTests"
```

## A focused check of the honesty of the CrossStackBusinessFlowGraph seed

This slice checks that the deterministic seed for the end-to-end business graph stays a
cold-start baseline and not a basis for a semantic `Trusted` publication.
The generator must build the full matrix of 10 domains x 5 rejected types without a
hidden round index and without `Take(50)`. The independent validator computes the
wrong-annotation rate and the matrix cells anew from the raw rows, compares the internal provenance
proof, the split role and the SHA-256 of the exact ordered rows; the public `SourceKind` stays
only a description and by itself gives no provenance.

A separate no-truncation check now goes through the same production
seed/batch path but with a private test seam for 11 explicit domains: 11 domains x 5
rejected types give 55 rows. This crosses the former limit of 50 rows, therefore
a regression of the form `Take(50)` breaks the row count and the full matrix-cell check and is not
masked by exactly 50 rows. This test does not prove the semantic quality of the
answers, does not create a real DPO set and does not launch training.

```powershell
$runRoot = "TestResults\cross-stack-flow-seed-honesty-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\cross-stack-flow-seed-honesty-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\cross-stack-flow-seed-honesty-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 16 exact method FQNs and 16
physical xUnit rows. The semantic status: the batch has
`SourceKind=DeterministicSeed`, `IndependentlyEvaluated=false` before the validator;
the pipeline validates train and held-out separately, writes the generator self-score
separately from the validator's recomputed rate, returns baseline/no semantic
publication and does not call the publisher. The permitted side effects are only the
training/evaluation baseline artifacts: raw train/held-out rows, independent
validation report, the DPO metrics/diagnostics/checkpoints and the versioned
`BaselineOnlyNotPromotable` disposition with allowlist/fingerprints. All these
baseline writes go through a temp file in the same folder and a replace; a successful run does not
leave `.tmp` files and compares the exact allowlist (`cross_stack_batch_root`:
five batch files + the nested baseline-only `dpo-runs/**`,
`project_wiki_dpo_metric_run_root`: metric JSONL/diagnostics/summary/checkpoints
and the reservation sidecars `checkpoints/.dpo_step_*.lock`).
This is not a semantic authority.
The publisher additionally refuses a null/forged/replayed authority,
`DeterministicSeed`, `Unknown` and unaccepted candidates before trusted
files are created, an upload is made or a registry register happens. Since an importer of a real
`RealRepositoryCorpus` does not exist yet, a live semantic authority minter for
this unit does not exist either; the public publisher route without an opaque authority
is a refusing one, and a positive trusted path is not fabricated in the test.

## A focused check of the admission of a DesignConversion pair

This slice checks only Prompt 10 DesignConversion substage 4/5:
the teacher-authored generated side maps into `OpenTeacher`, the incumbent side into
`LocalModel`, while an independent preference direction can turn chosen/rejected around
without deriving the authorship from the score. The standalone and the evaluated training batch receive
`DpoBatch.Admission` with a fingerprint over the raw `Prompt`/`Chosen`/`Rejected`; the held-out
packing and the runtime inference stay without a trainer admission. Candidate-only
authoring rows stay quarantine/no-train-authority even with a server-owned route
binding.

For the scenario where one request of an open teacher is used both for a
training record and for a record held out for checking, the test data must set the
provenance of both sides of the pair before the protective checksums of the content of the
record are computed. The passport of the teacher call says which external teacher worked but does not
replace the answer to the question who wrote the chosen side and who wrote the
rejected side. In this positive example the chosen side belongs to the
open teacher and the rejected one to the local model; then the preparation of the data
rebuilds the canonical form of the record.

This narrow check does not close five scenarios of storage and of publishing a new
version of a model where a proof of an independent comparison is missing. They must not be
repaired by simply setting the flag "an independent comparison is confirmed": such
records need a valid source of this proof. The protective checks with an
unknown or a contradictory provenance stay refusing and must not
get into the creation of a training batch.

This is not a full suite: the current common status of Prompt 10 after the Capability scope is
`5/5` product bridges with admission. The launch below stays bridge evidence and
does not by itself prove the DPO trainer door; the trainer's door is closed by a separate
focused manifest as `3/3`.

The targeted local check:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~DesignConversionDpoPairAdmissionBridgeTests|FullyQualifiedName~DesignConversionDpoPolicyRepresentationTests"
```

Manifest-bound evidence is launched without `-NoBuild`: the runner itself builds
the current DLLs, writes the physical TRX and pins the focused scope. The verifier must
be launched with the same manifest and `-Focused`.

```powershell
$runRoot = "TestResults\design-conversion-pair-admission-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-pair-admission-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-pair-admission-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 15 exact FQNs and 20
physical xUnit rows for the DesignConversion pair admission + two canonical
policy representation seams. The difference is intentional: one exact FQN
`EvaluatedComposite_TrainabilityFailuresStopBeforeOptimizerLeaseAndFileAuthority`
is a parameterized theory and expands into six trainability cases
(train/heldout × `AllowsTraining=false`, `ContainsUserPrivateData=true`,
quarantined=true). The admission issuer is exactly
`DesignConversionDpoPolicyCheckpointBridge`, generated teacher side =
`OpenTeacher`, incumbent side = `LocalModel`, deterministic fallback =
`DeterministicGenerator`/`DeterministicGenerator`, the fingerprint is over the raw pair,
held-out/runtime inference `DpoBatch.Admission = null`.

## The contract and the real canary of the independent local Qwen judge

The contract package does not call the model. It pins the exact body of the request
of the evaluation-only profile (`format=json`, `think=false`, `num_ctx=8192`,
`temperature=0`, `seed=0`, `num_predict=256`), a separate limit of 120 seconds,
the fingerprint of the profile, the invariability of the 30-second teacher-authoring request, a
strict parser, fail-closed errors and a one-time receipt. The manifest has two rows
and 24 physical checks; this is focused evidence and neither a full run nor a
proof of the quality of the model's answer.

```powershell
$runRoot = "TestResults\design-conversion-local-independent-qwen-judge-contract"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-local-independent-qwen-judge-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-local-independent-qwen-judge-focused.tsv -RunRoot $runRoot -Focused
```

A separate Windows canary is a real quality oracle. It performs four
calls of one and the same quality pair: the good variant is twice on the
`generated` side and then twice on the `incumbent` side. The evaluation metadata of the
sides are identical, therefore the decision can be made only from the HTML/CSS. All four
answers must choose one and the same good content, while the direction must
change after the swap. Every call keeps `temperature=0`, `seed=0`,
`think=false`, the limit of 256 tokens and the maximum of 120 seconds. A timeout, malformed JSON, an
unknown field or an inconsistent choice with the canary switched on is a failure and not a
skip. The test does not pass the receipt to the generator of training pairs and does not call the trainer.

Before the launch the operator explicitly sets `XIIGEN_RUN_LOCAL_QWEN_JUDGE_CANARY=1` and
three production pins: `XIIGEN_CONTINUOUS_LEARNING_TP1_MODEL_ID`,
`XIIGEN_CONTINUOUS_LEARNING_TP1_OLLAMA_MANIFEST_DIGEST` and
`XIIGEN_CONTINUOUS_LEARNING_TP1_OLLAMA_MODEL_LAYER_DIGEST`. Without the flag or outside
Windows the test gets a discovery-time `Skip` through the local `FactAttribute`: in
the TRX this is an honest `NotExecuted`, without a runtime `$XunitDynamicSkip$` failure. At
the acceptance with the flag on Windows exactly 1 of 1 passed row and not a
single skip are required; absent production pins, a timeout, malformed JSON or a wrong
choice of Qwen must be `Failed` and not a skip.

This one xUnit row wraps four real production attempts. Until a
separate Windows launch with the opt-in and the pins of the model, 0 of 4 of them are accepted, therefore the
runtime quality stays a red/unproven boundary even with a green
contract package of 24 of 24. Adding the class to
`TestSuiteBatchLegacySnapshot.txt` does not raise this status: inventory membership
only guarantees that the canary will not get lost when the batches are planned.

An old TRX created before the discovery-time skip is read by the verifier narrowly: only
the exact FQN
`DesignConversionLocalIndependentQwenRuntimeCanaryTests.LocalQwenJudge_FourCallsChooseSameQualityAndReverseDirectionOnSwap`
and only a saved message with the prefix `$XunitDynamicSkip$WINDOWS_ONLY_RUNTIME:`
are normalized into `NotExecuted`. This historical normalization depends on the
recorded evidence and not on today's environment variable of the verifier:
one and the same old TRX must give the same counts with the env unset and env=1.
Any other FQN, another `$XunitDynamicSkip$...` prefix and any real quality
failure stay red. A fresh Windows acceptance with
`XIIGEN_RUN_LOCAL_QWEN_JUDGE_CANARY=1` is not normalized through an old TRX:
it must really pass 1/1 or fail.

```powershell
$env:XIIGEN_RUN_LOCAL_QWEN_JUDGE_CANARY = "1"
$runRoot = "TestResults\design-conversion-local-independent-qwen-judge-canary"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-local-independent-qwen-judge-canary.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-local-independent-qwen-judge-canary.tsv -RunRoot $runRoot -Focused
```

Smart App Control `0x800711C7` blocks only the Windows runtime lane and does not make
it green. In such a case the contract package continues in WSL; the real
canary stays unproven until the four production calls are finished.

## A focused check of the admission for mutating a DesignConversion DPO checkpoint

This slice checks the Prompt 12 checkpoint-mutation quarantine: the legacy/current
read-only inspection stays permitted, but a continuation/mutable DPO base
requires a live `DesignConversionDpoCheckpointMutationAdmission`. The admission is
created only by the verifier factory after the current contract validation and a reconciliation of the
checkpoint SHA-256, byte length, file/relative identity, training-context schema,
legal-teacher commitment fingerprint, the base checkpoint SHA and the source/training
manifest SHA. The bridge no longer accepts an admission from a provider-returned
`ModelSet`: the promoted parent creates a separate hidden bridge-proof one-shot
source and a separate provider-transfer one-shot source, the bridge itself builds
the expected fingerprint of the actual policy/reference/fresh-load weights from
the admitted checkpoint A and rejects a custom provider that returns
public-contract-compatible mutable state that belongs to something else.

The test `ContractPair` does not store the checkpoint bytes in the public or
the serializable graph either. The actual snapshot is passed to the helper separately: the verifier
receives the actual number of the DPO step as a separate argument, computes SHA-256 and the length once from the
bytes, derives the canonical file name from this independent step
and creates an admission only after a match with the contract. A separate copy of the
same immutable snapshot is given to the bridge as a one-time proof source. Therefore the
parent and the child use the step directly from their own bridge result, a damaged
and a truncated checkpoint use the original actual step, while an agreed substitution of
`DpoStepCount` + the file name + the artifact-set binding cannot attest itself.

The targeted local check:

```powershell
dotnet vstest Tests\bin\Release\net9.0\LlmFromScratch.Tests.dll --TestCaseFilter:"FullyQualifiedName=DesignConversionCheckpointBackedDpoPolicyBaseProviderTests.CreateContinuedModelSetAsync_MissingAdmissionFailsBeforeOpeningAnySource|FullyQualifiedName=DesignConversionCheckpointBackedDpoPolicyBaseProviderTests.CreateContinuedModelSetAsync_AdmissionMismatchFailsTypedBeforeSource|FullyQualifiedName=DesignConversionDpoPolicyContinuationTests.ContinuationProviderForeignActualWeightsFailBridgeOwnedProofBeforeArtifacts|FullyQualifiedName=DesignConversionDpoStorageTests.EvaluatedBridge_TypedContinuationProviderForeignActualWeightsFailsBeforeAnyRealPermitOrArtifacts|FullyQualifiedName=DesignConversionDpoPolicyContinuationTests.ContractSchemaMatrix_AllowsLegacyInspectionButQuarantinesMutationContinuation|FullyQualifiedName=DesignConversionDpoPromotedParentContinuationTests.PromotedParentContinuationUsesSeparateProofAndProviderSourcesEndToEnd|FullyQualifiedName=DesignConversionDpoPolicyContinuationTests.ColdBridgePublicationContinuesThroughRealChildAndGrandchildLineage|FullyQualifiedName=DesignConversionDpoPolicyContinuationTests.ContractTamperingFailsBeforeOpeningCheckpointSource|FullyQualifiedName=DesignConversionDpoPolicyContinuationTests.CoordinatedStepFileAndBindingTamperingCannotMintAdmission|FullyQualifiedName=DesignConversionDpoPolicyContinuationTests.ContractsBindCanonicalArtifactSetAndSerializeNoCheckpointOrRawPath|FullyQualifiedName=DesignConversionDpoPolicyContinuationTests.MalformedTruncatedOversizedAndMutatedStreamsAreRejected"
```

Manifest-bound evidence is launched without `-NoBuild`, so that the runner builds the
current DLLs, writes the physical TRX and pins the focused scope:

```powershell
$runRoot = "TestResults\design-conversion-checkpoint-mutation-admission-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-checkpoint-mutation-admission-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-checkpoint-mutation-admission-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 15 exact method FQNs and
at least 22 physical xUnit rows. The slice proves only the quarantine/admission boundary,
including a bridge-owned actual-state mismatch, a zero-mutation-permit custom-provider
attack in the standalone path and the typed evaluated continuation path, plus the
post-validation first real permit ordering, the actual custody of the parent and the
child checkpoint and the absence of raw checkpoint bytes in the serializable pair;
it does not replace the full
DesignConversion or solution test suite.

## A focused check of the endpoint codec of the activated-checkpoint loader

This slice checks the address of a unit when an activated
DesignConversion checkpoint is loaded from the repository manifest. A valid endpoint is
exactly `/models/` plus `Uri.EscapeDataString(expectedUnitId)`, a `Ordinal` comparison.
It is important that the encoded identity is not a file path. Unit ids such as
`a/b`, `a\b` and the literal `a%2Fb` stay different permitted identities only
when the slash/backslash/percent are inside one canonical
percent-encoded segment.

Fail-closed refusals: query, fragment, absolute URI, authority-relative URI,
wrong prefix, raw extra segment, raw backslash, raw traversal, decoded
`.`/`..` traversal components, malformed `%`, lowercase/noncanonical percent
form, alternate percent spelling and double-identity mismatch. Remote URL
is assembled only after a separate check of the server base URL and of the endpoint codec; the common
decoded filesystem path check is not applied to `/models/<encoded identity>` itself
sanitizer.

```powershell
$runRoot = "TestResults\design-conversion-loader-endpoint-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-loader-endpoint-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-loader-endpoint-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 6 exact method FQNs and
at least 40 physical xUnit rows after the theory expansion. The slice neither corrects nor
proves the uploader's remote manifest hash; the uploader is checked separately.

## A focused check of the hash contract of the DesignConversion repository uploader

This slice checks only the uploader that publishes the DesignConversion model repository.
An important legacy contract: the field `ManifestSha256` in `RemoteUnitManifest` means the
SHA-256 of the actually uploaded payload bytes at `PolicyCheckpointPath` and not of a
separate JSON manifest. For non-eval these are the same bytes of the freshly loaded runtime
checkpoint; for evaluated DPO the policy bytes are uploaded, while the hash of the runtime checkpoint
stays a separate `RuntimeProvenanceSha256`. Therefore the fake/local repository and
`ValidateUploadedManifest` must compare the remote `ManifestSha256` with the
upload-manifest `ManifestSha256`, which equals the policy payload SHA.

```powershell
dotnet build Tests\LlmFromScratch.Tests.csproj -c Release --nologo
$runRoot = "TestResults\design-conversion-model-repository-promotion-uploader-focused"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-model-repository-promotion-uploader-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-model-repository-promotion-uploader-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 4 exact method FQNs and 4
physical xUnit rows. Two mutation checks must fail closed before load,
register and locate if the remote repository returned a `ManifestSha256` that does not belong to those
payload bytes. This slice is not a full-suite green and does not widen the contract of
`RemoteUnitManifest` by separate remote `PolicyCheckpointSha256` /
`RuntimeProvenanceSha256` fields.

## A focused check of the admission of a Capability pair

This slice closes the Prompt 10 Capability/ModelServer bridge as the fifth product
bridge. It checks that `LogicalDpoTrainingUnit` issues an admission over the raw
`Prompt`/`Chosen`/`Rejected` before `Compact`, requires both sides of authorship before
tokenizer/optimizer, while the current and the sealed replay rows receive
`DeterministicGenerator`/`DeterministicGenerator`. The raw compatibility overload in
`AutonomousLearningReplayMixer` stays authorless and therefore does not become
training-ready. ContinuousLearning v5 carries `OpenTeacher`/`LocalModel` from the
rich pair, a v4 authorless row fails before the logical request/optimizer.
The DesignConversion ModelServer handoff copies the directed author kinds from the record;
the runtime/held-out paths do not receive a training admission.

The targeted local check:

```powershell
$capabilityPairAdmissionFilter = @(
    "FullyQualifiedName=LlmFromScratch.Tests.LlmIngredientLogicalUnitTests.LogicalDpoTrainingUnit_ExecutesLoraAndDpoThroughLogicalUnit",
    "FullyQualifiedName=LlmFromScratch.Tests.LlmIngredientLogicalUnitTests.LogicalDpoTrainingUnit_BatchesMultiplePreferencesIntoOneOptimizerStep",
    "FullyQualifiedName=LlmFromScratch.Tests.LlmIngredientLogicalUnitTests.LogicalDpoTrainingUnit_PrepareExecution_MintsAdmissionFromRawPreferenceStrings",
    "FullyQualifiedName=LlmFromScratch.Tests.LlmIngredientLogicalUnitTests.LogicalDpoTrainingUnit_RejectsMissingOneSidedAndUndefinedAuthorsBeforeTokenizerOrOptimizer",
    "FullyQualifiedName=LlmFromScratch.Tests.LlmIngredientLogicalUnitTests.LogicalDpoPreferenceExample_ProductCreationSiteCensus_StaysAtSeven",
    "FullyQualifiedName=LlmFromScratch.Tests.LlmIngredientLogicalUnitTests.LogicalDpoTrainingUnit_RejectsAdversarialRowsBeforePermitOrMutation",
    "FullyQualifiedName=LlmFromScratch.Tests.LlmIngredientLogicalUnitTests.LogicalDpoTrainingUnit_UsesRetainedTokenizerAfterCallerMutationFollowingRevalidation",
    "FullyQualifiedName=LlmFromScratch.Tests.CapabilityResultTranslatorAndDeeperModelTests.LogicalDpoTrainingUnit_UsesSameLivePolicyAndReapplyIsIdempotent",
    "FullyQualifiedName=LlmFromScratch.Tests.AutonomousLearningReplayMixerTests.BuildPreferences_MixesReplayWithoutConstructingProject16ReplayBuffer",
    "FullyQualifiedName=LlmFromScratch.Tests.AutonomousLearningReplayMixerTests.BuildPreferences_DeletedReplayReceiptCannotDowngradeToLegacyReplay",
    "FullyQualifiedName=LlmFromScratch.Tests.AutonomousLearningReplayMixerTests.BuildPreferences_RawCompatibilityOverloadKeepsAuthorKindsAbsent",
    "FullyQualifiedName=LlmFromScratch.Tests.DefaultLogicalCapabilityTrainerTests.DefaultLogicalCapabilityTrainer_UsesOneLeaseForExactCanonicalBatchAndAllMutations",
    "FullyQualifiedName=LlmFromScratch.Tests.DefaultLogicalCapabilityTrainerTests.DefaultLogicalCapabilityTrainer_AdmissionBatchExactlyMatchesIndependentlyReconstructedCurrentAndReplayRows",
    "FullyQualifiedName=LlmFromScratch.Tests.IncrementalTrainerDpoWiringTests.StableDpoAdapter_PureMappingPreservesOwnedRequestWithoutExecution",
    "FullyQualifiedName=LlmFromScratch.Tests.IncrementalTrainerDpoWiringTests.StableDpoExecutor_ProductionRequestAndMutationSinkSharePreparedInputs",
    "FullyQualifiedName=LlmFromScratch.Tests.IncrementalTrainerDpoWiringTests.StableDpoExecutor_V4AuthorlessPairStopsBeforeLogicalRequestOrOptimizer",
    "FullyQualifiedName=DesignConversionModelServerApiTests.DpoTrainingHandoff_DeepSnapshotsCallerCollectionsBeforeAuthorityLease",
    "FullyQualifiedName=DesignConversionModelServerApiTests.DesignConversionDpoTrainingHandoff_MissingPairAuthorsFailBeforeProvider"
) -join "|"
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --nologo --filter $capabilityPairAdmissionFilter
```

Manifest-bound evidence is launched without `-NoBuild`: the runner itself builds
the current DLLs, writes the physical TRX and pins the focused scope. The verifier must
be launched with the same manifest and `-Focused`.

```powershell
$runRoot = "TestResults\capability-pair-admission-focused-p10-20260828-001"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\capability-pair-admission-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\capability-pair-admission-focused.tsv -RunRoot $runRoot -Focused
```

The expected scope: `verification_scope=FOCUSED`,
`full_suite_claim_allowed=false`, one manifest row, 18 exact FQNs and 18
physical xUnit rows. Seven admission/fail-closed rows prove the raw
fingerprint/issuer, missing/one-sided/undefined author fail-before-tokenizer,
the raw helper authorless, an old live-policy synthetic pair with explicit
`DeterministicGenerator`/`DeterministicGenerator`, v4 authorless
fail-before-optimizer, ModelServer missing authors fail before the provider and the
product creation-site census is exactly five. The other rows are touched regressions
for the current/replay deterministic admission, the v5 rich author copy, the ModelServer
successful handoff copy and the existing logical DPO execution. Two ModelServer
methods stay in the global xUnit namespace as
`DesignConversionModelServerApiTests.*`; this is the current `--list-tests` readback and
not a shortened filter. This is neither a full suite nor an independent protected trainer
enforcement run; the trainer-door focused manifest closes `Step`/`StepMany`/
`StepVector` as `3/3`.

## The isolation of the DesignConversion model-server and machine tests

The tests of the local DPO publication of the model server and the direct tests of `DesignConversionMachine`
use one in-process transformer/DPO runtime. Therefore the check of quality must not
depend on which neighbouring test built `LlmModel` first and
shifted the process-wide initialization of the weights. The test DPO provider creates
policy/reference/fresh-load base models inside an explicit deterministic seed scope,
while a route-level regression separately builds several "noise" models before the
local publication.

This rule does not weaken quality. If the trained model scored below the
required threshold, the local publication stays not ready; the test isolation
only guarantees that one and the same scenario gets one and the same start.

Two checks of the module that carries trained weights over into a model for launching were clarified.
If before the last write the former file was replaced by another physical file with
the same content, the rollback cannot prove that the original file was kept. Therefore
the module reports that the state of the publication is unknown and does not give an ordinary
write error. If two parallel executors write exactly the same
content in turn, the second launch safely repeats the first. An attempt to replace
existing data with different content is still checked separately.
These checks concern only the replacement of a file and the order of writes; they do not
prove that all tests of the project passed.

## Reading old formats of training pairs in the protected Linux folder

The tests `DpoPairSchemaV2Tests` check that the already saved records of schema 1 and
the historical records of schema 2 are read byte for byte: the identifier of the pair, the absence of new
metadata and the literal JSON are not rewritten for the sake of the current version. These records
are created by hand, bypassing the ordinary writer, therefore on Linux the temporary folder
of the fixture must be private to the owner from the start. The pair file stays accessible
only to the owner, as before.

This does not weaken the protection of the storage. If a folder already exists with unsafe
rights, `FileDpoPairStore` must refuse access and not change or repair
the rights for the calling code. Therefore next to the reading of old formats
four Linux checks of the safety of the root, of the lock file and of the canonical record are performed; they
confirm that an unsafe folder does not turn into published data.

## Saving and repeating two linked training pairs

`DpoPairAtomicGroupPersistenceTests` checks a pair of linked records as one
atomic group: an incomplete temporary file must not reveal one of the two
linked records, an old replay journal must reserve the whole group, and a
finished transaction must leave one journal record that forbids
processing the parent request again. Some of these scenarios create by hand
a temporary file, a journal or saved model parameters, bypassing the ordinary
product writer.

In Linux such test files must also be created through the protected file
boundary with the owner's rights. Otherwise the test checks the accidental rights of the temporary
folder of the test and neither the saving of two linked training pairs nor the repeat after
a restart. At the same time the expected bytes, hashes, group identifiers and admission
rules do not change: unsafe folders and files are still checked by
separate Linux refusal scenarios.

## Restoring a finished training operation and an interrupted cleaning of the journal

`DpoPairTransactionRegressionTests` checks a single training pair in three
scenarios: an already published operation must survive a restart, an interrupted
cleaning of the journal must converge on a repeat, and an old replay journal of schema 1
must still reserve the original request. These scenarios write
the historical journal and the saved model parameters by hand on purpose, to check the
reading of old formats and not the current path of writing.

In Linux such temporary test files are created with access only for the owner.
The file of the saved model parameters is written into an already open protected stream
and is closed before the change of the data begins, but the reservation of the candidate
is held until the operation ends. This keeps the same bytes, hashes and expectations of the
transaction but does not let the accidental rights of a temporary file replace
the check of the restoration.

## A repeated admission of a corpus through one native storage of training pairs

After the storage of training pairs was moved from the Windows drive into the native file
system of WSL, the test of a repeated launch must not assemble the old path
`<artifact-root>/training-intake-dpo-pairs` by hand. The actual folder is taken from
`TrainingIntakeDpoPairStoreRootResolutionForTesting`. The test compares the whole
passport of the binding before and after the database is reopened: the path, the manifest, the
fingerprint of the artifact root and the physical fields of the device/inode/effective user.
So a match of one path string cannot be mistaken for the absence of a
split-brain between two storages.

Linux-only manifest
`tools/test-batches/design-conversion-training-intake-dpo-pair-store-replay-focused.tsv`
launches exactly three methods: an ordinary repeat after a restart, a concurrent
repeat and a refusal when an already bound native folder disappeared. In WSL
the existence of the manifest and the absence of records in the old
folder on `/mnt/c` are checked additionally.

```powershell
$runRoot = Join-Path $PWD "TestResults\design-conversion-training-intake-dpo-pair-store-replay-focused-$(Get-Date -Format 'yyyyMMddTHHmmssZ')"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-training-intake-dpo-pair-store-replay-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\design-conversion-training-intake-dpo-pair-store-replay-focused.tsv -RunRoot $runRoot -Focused
```

The expected result is three executed and passed tests without exceptions. This
narrow run proves only that there is a single pair store and that there is no repeated
machine mutation; it does not replace the original group of tests and a full run of the solution.

## Publishing a manifest based on the capability of the platform and not on the name of the OS

`TeachingRegistryPersistenceTests.ManifestIdentityCustody_CapabilityContractPublishesOrFailsBeforeMutation`
protects the contract of publishing the manifest of a trained capability. Historically
the check expected a refusal on any non-Windows system, because the safe
custody of the file identity was then only a Windows branch. After the Linux x64 path was
added this meaning changed: a supported platform must
safely publish the manifest and read it through the inventory, while an
unsupported platform must return the former stable refusal code before
a folder or a file is created. The old string name of the refusal code is kept for the sake of the
compatibility of journals, but the test no longer interprets it as a ban on Linux.

If the public constructor `JsonlDesignConversionLocalArtifactDb` changes,
the check must cover two generations of entry points at the same time. The three former
reflected signatures end with `provider=null` and are needed by old binary and
reflection calls. The three current signatures additionally accept the scalar
settings of the storage of training pairs through the named argument
`trainingIntakeDpoPairStoreOptions`. The overload priority must leave
calls without these settings on the former entry point and calls with the settings on the current one;
both paths must come to one common initialization.

For the reflection contract of the method `Program.CreateLocalLoopbackRouteRegistry` the test
pins this order of the parameters by name: `artifactDb`,
`dpoPolicyBaseProvider`, `measurementGateThresholdConfiguration`, then
`trainingIntakeDpoPairStoreOptions`. The setting of the threshold of the measurement check
must stay the third parameter and the setting of the storage of training pairs
the fourth. Both parameters are optional, admit `null` and have the default value
`null`; therefore an old call with three positional arguments
still passes exactly the threshold as the third argument. The check "the last
parameter is the threshold" is wrong for `Program.CreateLocalLoopbackRouteRegistry`.
Such a strict contract remains only with the method
`Program.CreateLocalLoopbackServiceComposition`.

The minimal manual filter for such a change:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --no-build --nologo --filter "FullyQualifiedName=DesignConversionDpoStorageTests.LocalArtifactDb_PublicConstructorSurface_PreservesQuotaPrefixesWithOptionalProviderTail|FullyQualifiedName=DesignConversionDpoStorageTests.LocalArtifactDb_ExplicitUploaderNull_BindsToLegacyUploaderConstructor|FullyQualifiedName=DesignConversionDpoStorageTests.LocalArtifactDb_PublicConstructors_BindLegacyPrefixesAndNamedOptions|FullyQualifiedName=Tests.DesignConversionTrainingIntakeDpoPairStoreRootResolverTests.ProductConstructor_ExplicitNativeRoot_UsesResolverWithoutInjectedPairStore"
```

## The common preparation of data for the check of admitting design-to-code training pairs

The tests of the corpus admission use a common helper method that prepares a
training pair from `DesignConversionLocalIndependentPreferenceEvaluatorTests`.
It has to be called directly and not by looking it up and calling it by a string name:
the compiler checks the passed arguments at build time. Otherwise a test can fail
at `TargetParameterCountException` before the admission of the corpus, the storage and the
absence of changes of the model without a permission are checked.

The scenarios of local publication that check the journal, the limit of its size,
the lifetime of the server permission and the cleanup after a revocation use check pairs
given in advance. The helper function separately checks
the preservation and the provenance of the content, the different sources and that these
check data need no separate admission. Therefore the tests get to the section where the
journal, the permission and the revocation are checked, without weakening the protection of training pairs.

For pairs that need a separate admission of the data set, the local publication
received only an internal entry point. It accepts an internal request with a
confirmation of the admission from the same process, compares again the current records, the
proof of provenance, the confirmation of an independent comparison and the
saved final result on a repeated request. The public entry point
without such a confirmation still stops these data before the executor and
before the model is changed.

Historically this internal path stopped after one server external
transaction for an already admitted group: the bridge of local publication could not yet
accept a confirmed group. The current slice closes exactly this gap: after the
external transaction is committed, the local tail receives the child rows from the
storage, continues the model locally, writes a local-only receipt and returns a
durable local-ready record. This still does not mean a remote upload to the
model server and does not mean an automatic activation of the model in production.

The scenario of an external teacher with a permission stays a separate open problem.
The old positive test in `Tests/DesignConversionDpoStorageTests.cs`
(`LocalArtifactDb_RunTrainingIntakeAndPromoteLocalAsync_UsesInjectedLegalTeacherAuthorityForAllowlistedExternalTeacher`)
was checked and now fails on a wrong authorship of an ordinary check pair. The record
of an admitted data set and handing the authority over to the bridge that publishes weights are the
next gaps and not the direct cause of the first failure. This is neither
a proof of the quality of the real Qwen model nor training of a working model.

Separate negative checks hold the boundary of safety: a candidate without a
confirmed independent comparison stays in quarantine, a valid pair without an
internal confirmation of the admission does not pass the public entry point of local
publication, and a repeated request does not return the saved result if
the confirmation of the independent comparison or the proof of provenance were substituted.

A damaged form of the internal request must also be closed by a controlled
refusal before the executor: there is no pair, no confirmation of an independent comparison, no
proof of provenance, the list of training or control
rows is absent, or a row inside the former object is replaced by `null`. Such a refusal
returns the code of an invalid admission and does not create a journal of local publication,
an output folder or files of the atomic external transaction.

A safe narrow repeated check is launched from the root of this working copy
after a build. It takes the internal successful path, its repeat, the old public
refusals without an admission, a cloned forged proof of provenance and a
substitution of a row inside the very same object of the proof of provenance. One
method is a parameterized test and expands into seven physical
result rows, therefore the expected total of the narrow launch is 9 method names and 15
physical result rows.

```powershell
$filter = "FullyQualifiedName=Tests.DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_CommitsExternalConsumptionOnceAndExactReplayHasNoNewEffects|FullyQualifiedName=Tests.DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_TamperedReplayReceiptCannotReturnCachedTerminal|FullyQualifiedName=Tests.DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_InvalidSourceProofFailsBeforeRunnerOrArtifacts|FullyQualifiedName=Tests.DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_SameObjectSourceProofMutationFailsBeforeRunnerOrCachedReplay|FullyQualifiedName=Tests.DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_MalformedRequestShapeFailsInvalidBeforeRunnerOrArtifacts|FullyQualifiedName=Tests.DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_NonCorpusIntakeRequestFailsBeforeOrdinaryPromotion|FullyQualifiedName=Tests.DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithoutCorpusAdmission_RejectsValidDualTargetTeacherPartitionBeforeExternalConsumptionOrMutation|FullyQualifiedName=Tests.DesignConversionDpoCorpusAdmissionTests.LocalPromotionIdempotentReplay_RevalidatesCorpusAdmissionRequirementBeforeReturningCachedSuccess|FullyQualifiedName=Tests.DesignConversionDpoCorpusAdmissionTests.RealTrainingIntake_AdmitsOnceAfterStoredRevalidationAndRestartReplayHasZeroEffects"
wsl.exe -d Ubuntu-24.04 --cd /mnt/c/Projects/llm_mvp_core --exec /usr/bin/env -u PROJECT_WIKI_TRAINING_ARTIFACT_ROOT /usr/bin/timeout 180s dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --nologo --filter $filter
```

This run proves that the preparation of the test data and the entry into the
check of the product work. It does not prove the quality of training, does not make the external
teacher scenario green and does not replace all checks of the design-to-code module.

## The actual folder of the pair storage in an atomic design-to-code write

The checks of an atomic write of training pairs must look not at the historical path
under the root of artifacts but at the saved decision of the database about the folder. In WSL
the protected storage can be in a separate folder inside Linux,
therefore the test reads `PairStoreRootDirectory` from the current database and checks there the
absence of single, group and transaction files, one record of external
consumption, the replay journal and the ban on changing the data again.

If a folder appears instead of the line-by-line journal of local promotion,
the result depends on the platform's way of opening a file: Linux rejects
such a substitution as a violation of the kind of the file, while Windows returns an ordinary refusal to read
through the system opening "only an ordinary file". In the checked scenario the failure
is created at the boundary of the launch: one record about the consumption of the
training group has time to be saved, but the local model is not published. A repeat with the same key
must stop with an early refusal of recovery before the observers and the call of the
executor: it does not call the supplier of the model and does not change the saved bytes.
A short check of three exact scenarios in this place proves only this
protection of recovery after a failure; it does not prove repeated training of the weights
on an old version and does not replace the full set of checks of the design-to-code module.

## POSIX retained custody for Continuous Learning

The Linux/WSL checks `ServerOwnedContinuousLearningFileAccessTests` protect not
a path string but the held file identity. The mandatory regressions: a successful
happy path with an independent `openat` reading of the base checkpoint, a refusal of a final
symlink, a sticky loss after delete/recreate of the artifact, a sticky loss after a replacement of the
root folder and a refusal of a group-writable terminal root.

These tests are Linux x64-only: another Unix must not automatically inherit the
constants of `openat`, `O_NOFOLLOW` and the layout of `stat`. The Windows tests stay
separate, because they prove a stronger handle/share-mode
guarantee and not the advisory-lock model of Linux.

After the POSIX retained check the affected model-server groups
and the capability classes `ServerOwnedContinuousLearningCacheRootCapabilityTests`,
`ServerOwnedContinuousLearningAdapterRootCapabilityTests` and
`ServerOwnedContinuousLearningRegistryRootCapabilityTests` are run separately. This lane is needed
to catch not only the admission of the base checkpoint but also the honest Linux boundary for
cache/adapter/registry: retained directory descriptor, no-follow opens,
a fail-closed exact delete/replace, a create-only adapter/registry publication and a
ban on a fallback to string paths.

The capability lane is intentionally divided by platforms. The Windows classes stay the
source of the handle/share-mode/delete-pending oracle and are launched through the project
host, because the cross-process owner-lock helper takes `DOTNET_HOST_PATH` from
`dotnet test`; a direct `dotnet vstest <dll>` on Windows launches the helper through
`testhost` and can give an infrastructural `testhost.runtimeconfig.json` failure.
Linux/WSL launches the direct DLL and executes the POSIX facts together with the platform-free
public-contract checks; only the old Windows handle/share-mode/delete-pending
assertions must be a discovery-time xUnit skip. A runtime `SkipException` does not suit
here: VSTest 17.12 shows it as a failure with `$XunitDynamicSkip$`.

The durable mutation lock has a separate focused acceptance:
`tools/test-batches/design-conversion-durable-mutation-lock-focused.tsv`.
It checks not "Windows delete-share everywhere" but the portable expectation of a sidecar
lease: Windows contention is only `32/33`, Linux contention is only our
normalization of errno `11` inside the acquire path of the sidecar, an unknown
`IOException` does not launch a retry loop. This is important for Linux/WSL: "busy" can
come both from the .NET opening of the file and from an explicit `flock`, but only inside
`DesignConversionDeterministicMutationLock`. The cancellation scenarios must prove the
absence of new bytes, of journal/cache mutations and of repeats before the lease is released;
the checkpoint writer-lock scenarios check an exact conflict without writing
checkpoint/temp. The Destination/index/journal read-only oracles stay separate
checks and do not count as a proof of this lease contract.

### The honest status of Windows-only checks in a full WSL run

If a test proves Windows handle-relative semantics, Windows file-identity
custody or a Windows retained capability, it must not fail in WSL only
because the platform is different. The right status of such a test outside Windows is
`NotExecuted`: the test is visible in the report but honestly marked as requiring Windows.

For this, Windows-only families use local `Fact`/`Theory`
attributes that set `Skip` during the discovery of tests. The method
`RequireWindows()` stays inside the body as a second safeguard: if a test
was accidentally called bypassing the xUnit discovery, it still will not begin to prove a
Windows contract on Linux. But `Assert.True(OperatingSystem.IsWindows())` alone
does not suit a full WSL run: it turns the boundary of a platform into a red
defect of the product and hinders seeing real failures.

The first corrected slice of 26.08.2026 moves four families to this status:
retained registry publication, canonical semantic-compiler cache, retained
the checkpoint-backed training session factory and the server-owned continuous-learning
file access. A Windows run of these tests stays mandatory: `NotExecuted` in
WSL does not mean "the check passed", it means "this part has to be proven on a
Windows runner".

The acceptance check of this slice launches exactly these four families to
make sure of two things: the Windows-only rows are visible in the discovery and receive
`NotExecuted`, while the portable Linux/POSIX rows in the same files go on being
executed.

```powershell
wsl -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet vstest Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll /TestCaseFilter:"FullyQualifiedName~CanonicalSemanticCompilerCacheTests|FullyQualifiedName~RetainedCheckpointBackedIncrementalTrainingSessionFactoryTests|FullyQualifiedName~RetainedDomainModelRegistryTests|FullyQualifiedName~ServerOwnedContinuousLearningFileAccessTests" /Logger:"trx;LogFileName=windows-only-status-slice.trx"'
```

The control evidence of the slice of 26.08.2026 after a Linux build: `Failed 0`,
`Passed 13`, `Skipped 97`, `Total 110`; all 97 rows `NotExecuted` carry the
reason `WINDOWS_ONLY_CAPABILITY_ORACLE`. This is not a permanent norm of a full
run: in new runs the actual rows `UnitTestResult` have to be counted
and not the field of the TRX header.

The slice of 31.08.2026 for the local artifact database adds the same honest form to
four checks of open files of Windows. The scenarios read like this:

1. A repeated addition uses the ready index and does not reread the
   locked journal.
2. A refused write into a locked journal does not add a new record to the index.
3. The journal and the index are kept when replacing the file is forbidden, and then the same operation
   passes successfully on a repeated attempt.
4. The confirmation is kept with a locked index, and a repeated request
   restores the index.

After these plain-language scenarios the command below lists the exact names
of the methods, so that the checker launches only the needed rows of tests. On Linux/WSL
four Windows checks must give `NotExecuted` with a clear reason, while two
neighbouring portable tests of rotating the publication journal must really
be executed.

```powershell
wsl.exe -d Ubuntu-24.04 --cd /mnt/c/Projects/llm_mvp_core --exec env -u PROJECT_WIKI_TRAINING_ARTIFACT_ROOT timeout 180s dotnet test /mnt/c/Projects/llm_mvp_core/Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll --filter 'FullyQualifiedName=DesignConversionDpoStorageTests.LocalArtifactDb_SteadyStateAppendUsesCachedIndexWithoutRereadingRecordsAcrossInstances|FullyQualifiedName=DesignConversionDpoStorageTests.LocalArtifactDb_AppendFailureDoesNotAdvanceIndexOrExposePhantomRecord|FullyQualifiedName=DesignConversionDpoStorageTests.LocalArtifactDb_ApprovalRewriteFailureKeepsAuthorityAndIndexAndAllowsRetry|FullyQualifiedName=DesignConversionDpoStorageTests.LocalArtifactDb_ApprovalRewriteLockedIndexReturnsDeferredSuccessAndReplayHealsIndex|FullyQualifiedName=DesignConversionDpoStorageTests.LocalPromotionJournalSet_OperationPressureRotatesPairWithZeroByteProjection|FullyQualifiedName=DesignConversionDpoStorageTests.LocalPromotionJournalSet_ProjectionOnlyPressureRotatesCoordinatedGeneration' --logger 'trx;LogFileName=windows-open-file-status-slice.trx' --results-directory /mnt/c/Projects/llm_mvp_core/TestResults/<run-root>
```

The acceptance of this slice counts the physical rows `UnitTestResult`: 2
`Passed` are expected for the portable neighbours and 4 `NotExecuted` for the four checks of
open files of Windows. This does not prove the execution of these four methods on
Windows; a separate launch in Windows with the same exact set is needed for that.

For a comparison with the full published ccda run the old
fixed numbers of the previous carriers must not be carried over. The current pre-diff base over two
test assemblies before this slice: `11308` total, `10820` passed, `396` failed and
`92` NotExecuted according to the actual rows `UnitTestResult`. The next full
run is recounted anew; the focused evidence `97` skipped above
proves only these four families and does not replace the full Windows-lane debt.

A full batch run on the slice `f91d6c36` is read as a product RED: the RunRoot
`TestResults/batches-full-f91d6c36-20260829T193803Z` has `FINISHED`, projected
current rows `18`, raw journal rows `19`, total `11571`, passed `11188`, failed
`124`, not executed `259`, evidence problems `0`, but a full-suite green is still
false because of real failed/not-executed rows. The extra raw row is a
superseded `LEAF_INCOMPLETE` and not a second batch.

The actual matrix for the slice of 26.08.2026:

```powershell
dotnet build Tests\LlmFromScratch.Tests.csproj -c Release --nologo
```

Expected: `Build succeeded`, `0 Error(s)`.

```powershell
wsl -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet build 14.ContinuousLearning/ContinuousLearning.csproj -c Release -nr:false'
```

Expected: `Build succeeded`, `0 Error(s)`. For a fresh WSL test DLL
the same test-project build is performed in Linux:

```powershell
wsl -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet build Tests/LlmFromScratch.Tests.csproj -c Release -nr:false'
```

Expected: `Build succeeded`, `0 Error(s)`. Old analyzer/platform
warnings from unrelated projects are possible; they are not a POSIX acceptance gate until they
become errors. The reference of the test project to `43.SmartSkillsDomain.Dashboard`
is pinned to `net9.0`, so that the Linux SDK does not try to import
`Microsoft.NET.Sdk.WindowsDesktop` for `net9.0-windows`.

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --no-build --nologo --filter "FullyQualifiedName~ServerOwnedContinuousLearningFileAccessTests|FullyQualifiedName~ServerOwnedContinuousLearningCacheRootCapabilityTests|FullyQualifiedName~ServerOwnedContinuousLearningAdapterRootCapabilityTests|FullyQualifiedName~ServerOwnedContinuousLearningRegistryRootCapabilityTests"
```

Expected on Windows: `Passed 124`, `Skipped 24`, `Failed 0`,
`Total 148`. Skipped here are only POSIX-only tests.

```powershell
wsl -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet vstest Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll --TestCaseFilter:"FullyQualifiedName~ServerOwnedContinuousLearningCacheRootCapabilityTests|FullyQualifiedName~ServerOwnedContinuousLearningAdapterRootCapabilityTests|FullyQualifiedName~ServerOwnedContinuousLearningRegistryRootCapabilityTests"'
```

Expected in WSL Ubuntu 24.04/.NET 9: `Passed 28`, `Skipped 75`,
`Failed 0`, `Total 103`. Passed here are Linux x64 public capability checks for an
no-follow symlink/ELOOP rejection, POSIX fail-closed exact delete/replace,
deterministic substitution-window survival, adapter direct create-only publish,
registry direct create-only first publication, root delete/recreate sticky loss,
unsafe owner-lock mode and a hardlink rejection plus the platform-free
adapter/registry contract checks. Skipped is only the Windows-only capability
oracle, which does not count as passed; in the TRX this is `NotExecuted 75`.

```powershell
wsl -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet vstest Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll --TestCaseFilter:"FullyQualifiedName~Posix"'
```

Expected: `Passed 24`, `Skipped 0`, `Failed 0`, `Total 24`:
7 direct retained file-access POSIX tests and 17 POSIX capability tests.

```powershell
wsl -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet vstest Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll --TestCaseFilter:"FullyQualifiedName~ContinuousLearningModelServerCompositionTests|FullyQualifiedName~ContinuousLearningModelServerReadinessEndpointTests"'
```

Expected for the affected model-server regression: `Passed 214`, `Skipped 0`,
`Failed 0`, `Total 214`.

### A full batch run with protection from hanging

A full run must no longer depend on one three-hour process. For
this the runner `tools/test-batches/run-test-batches.sh` and the PowerShell
wrapper `tools/test-batches/run-test-batches.ps1` were added. They read the ladder
`tools/test-batches/batches.tsv`, launch the batches one at a time through a direct
`dotnet vstest` over an already built DLL and write right after every batch the
root markers `state.txt`, `exit.txt`, a row in `journal.tsv` and a separate
attempt folder `attempt-NNNN/`. Inside the attempt lie its own
`result.trx`, `state.txt`, `exit.txt`, `stdout.log`, `stderr.log`,
`effective-filter.txt` and `blame-hang.runsettings`.

Before the first batch the runner builds all executable files that the tests later
use as ready artifacts: the main test assembly, the assembly of switching on the
design conversion model and the local server tool
`tools/DesignConversionLiveLocalServer`. This is important for an honest red
signal: the checks of the local server must fail because of the behaviour of the product and not
because `DesignConversionLiveLocalServer.dll` was not prepared before
the batches were launched. The key `--no-build` leaves this responsibility to the caller.

If the last catch-all row with an asterisk (`*`) for a concrete test
assembly became really empty, the launcher must not turn this into a green
results file (`TRX`). It writes a separate state `EMPTY_VERIFIED`,
saves the full list of methods of the assembly and the proof that all methods have already been
assigned to earlier groups, but it does not create an attempt to launch tests through
VSTest and does not launch an empty filter or `*`. In the summary such a row is counted
separately from the passed tests: it has zero physical results
(`UnitTestResult`). The checking script accepts this only for the last residual row
of the main list of groups and rejects a named emptiness, an arbitrary list
of groups or a choice of separate methods (`custom`/`focused`), an outdated receipt, an
empty or unsuccessfully obtained list of tests (`ListTests`), a change of the
saved list and a new method that should have got into the remainder.

A short check of this branch is launched without a build and without the full set of tests:

```powershell
wsl -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && bash tools/test-batches/run-test-batches.sh --no-build --self-check-empty-residual --run-root "TestResults/empty-residual-self-check-$(date -u +%Y%m%dT%H%M%SZ)"'
```

For a self-check of the checking script only its new route can be called:

```powershell
C:\Users\usr01\.cache\codex-runtimes\codex-primary-runtime\dependencies\native\powershell\pwsh.exe -NoLogo -NoProfile -File tools\test-batches\verify-test-batches.ps1 -SelfCheckEmptyResidual
```

The Ready/health JSON of the local server publishes `sourceIdentity` only as a
safe identity of the launched code. The actual `sourceCommit` is taken from the
assembly metadata, then from the informational version, then from `git rev-parse HEAD`
of the current working directory; if git is unavailable, the field stays honestly
incomplete, and the server does not fail. `expectedSourceCommit` from
`--expected-source-commit` or an environment variable is only an expectation for a
comparison and never becomes a fallback source of the actual commit. The public
ready/health fields must not include the stderr of git, local paths of the repository,
DLL paths, user folders or `file://` URIs.

The Browser/PNG readiness of the local server is proven by two different layers.
`browserRendererRuntimeAvailable` means only that the server-owned resolver
found a Chromium-family executable; this is not a green render yet. For a
machine-backed local one the mandatory startup proof is published separately:
`browserRendererPngProofRequired`, `browserRendererPngProofAttempted`,
`browserRendererPngProofValid`, `browserRendererPngProofStartupStatus`,
`browserRendererPngProofNonReadyCode`, the counters of the expected/observed viewport and the
number of materialized PNG evidence. A green PNG proof requires real PNG bytes, a
checked PNG signature, sha256, the size of the viewport and nonblank pixels; an absent
browser, a crash of Chromium or the impossibility to write render artifacts stay
`bounded_non_ready` and not `productReady=true`.

Before a browser-dependent run the environment can be checked like this:

```powershell
Get-Command chromium,chromium-browser,google-chrome,google-chrome-stable,chrome,msedge -ErrorAction SilentlyContinue | Select-Object Name,Source
Test-Path 'C:\Program Files\Google\Chrome\Application\chrome.exe'
wsl -d Ubuntu-24.04 -- bash -lc 'command -v chromium || command -v chromium-browser || command -v google-chrome || command -v google-chrome-stable || true'
```

For a live-local check use a focused test or a runner with a TRX that does not
replace the browser with a stub. If the browser is found but the PNG materialization did not
pass, the expected public result is `browserRendererPngProofValid=false`,
`browserRendererPngProofStartupStatus=bounded_non_ready` and a concrete
`browserRendererPngProofNonReadyCode`, for example
`MACHINE_BACKED_API_PNG_MATERIALIZATION_FAILED`.
In a WSL/container launch from the user `root` the Chromium-family runtime
requires `--no-sandbox`; the live-local provider adds it only in this
Linux-root case, while the network perimeter stays closed through a strict CSP and
`--host-resolver-rules=MAP * ~NOTFOUND`.
The public response/status JSON for the same slice stays refs/hash-only:
Linux temp paths such as `/tmp/design-conversion-live-local-server-tests/...`
from checkpoint/runtime warnings are hashed by the same leakage guard, because a
green PNG proof must not reveal the local file topology of the testhost.

The root `result.trx` appears only after a check of the current attempt:
the file must not be empty, must be parsed as a TRX and must contain
actual rows `UnitTestResult`. Therefore an old result in the root of a batch
can no longer close a new interrupted launch: if `current-attempt.txt`
points at an attempt without `result.trx`, the verifier counts the batch as unclosed.
The check is performed by a full XML parser through the standard library of
Python 3 in WSL: the runner requires correct XML, at least one row
`UnitTestResult`, numeric `Counters` (`total`, `executed`, `passed`, `failed`,
`notExecuted`) and an exact match of the counters with the actual outcome rows.
Only `Passed`, `Failed` and `NotExecuted` are supported: an unknown outcome
is closed as invalid. The equalities
`executed = Passed + Failed` and `total = executed + NotExecuted` must hold; the detailed
families `error`, `timeout`, `aborted` and the like must be numeric
zeros. In honest TRX from VSTest the service attribute `Counters.notExecuted` can be
zero even with physical rows `NotExecuted`, therefore only
zero or the exact physical number is permitted for it; the canonical part of the sum is taken from the
rows themselves. All other divergences stay a broken result.
A file that looks like a TRX only as text stays `INVALID_RESULT` and is not
copied into the root of the batch.

The minimum number of results (`min_rows`) from `tools/test-batches/batches.tsv`
is closed only by physical rows `UnitTestResult`. For the ordinary mode
these are the rows of the root TRX of the current attempt; for a group of small portions
(`leaf-pack`) the sum of the TRX of the closed portions (`leaf`) and neither the estimate from
`leaf-plan.tsv` nor the numbers from `leaf-journal.tsv` or the root `journal.tsv`.
If a closed green or red result is below the threshold, the launcher (`runner`)
records `INVALID_TOO_FEW_ROWS`, and the checking script (`verifier`) returns an
error even with `-AllowIncomplete`. This flag is needed only for an honest
unfinished folder of results (`RunRoot`) after
`MaxLeaves`/`MaxElapsedMinutes`; it does not launder an old green result below the
minimum. Explicit `NotExecuted` are counted in `total` but are not added to `passed`.

### The summarizer of batches already gathered

After a batch launch use the portable summarizer:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\summarize-test-batches.ps1 `
  -RunRoot .\TestResults\batches-<slice>\run-<utc> `
  -AllowIncomplete
```

It does not launch tests again. Its task is to read the already created
`journal.tsv`, the closed `result.trx` and, if a batch was divided into small portions,
`leaf-journal.tsv`; then to write two human-readable files next to the result:
`summary.md` and `notrun-report.md`. This is a separate layer on top of the launcher:
the launcher saves the attempts, the checking script catches a broken structure, and the
summarizer answers a human "how many in total, how many passed, how many failed, what was not
executed".

The summarizer counts the physical rows `UnitTestResult` and not the header `Counters`.
This is important for WSL runs: in some TRX the header reports zero
`notExecuted`, although the result rows themselves are honestly marked as `NotExecuted`.
The summarizer also does not merge identical test names from different assemblies: if two
assemblies gave two physical rows with one `testName`, these are two result rows
until a separate architectural decision about deduplication. A timeout of a small portion
without a readable TRX gets into `notrun-report.md` as a separate row with the number
and does not turn into a green batch.

The fast self-check of the summarizer:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\summarize-test-batches.ps1 -SelfCheck
```

#### An addition of 12.11.2026: the origin of the numbers and the refusal because of unproven completeness

This is an addition to the section above; the former wordings stay in force.

The summarizer names the origin of every number. Before, a number taken from the journal
with an absent `result.trx` was added to the numbers read from
real results files, and after the addition they could not be told apart: a journal without
a raw file turned into "the tests passed completely". Now `summary.md`
has the line `Происхождение чисел: TRX | JOURNAL_ONLY | MIXED | NONE` (origin of the numbers; the last one means
"there is not a single number in the result"; this is an ordinary outcome for a corrupted, confirmed
empty group whose claimed total count is not imported into the result), two counters,
`заявлено журналом без сырого файла результатов` (claimed by the journal without a raw results file) and
`заявлено ИСПОЛНЕННЫМИ без сырого подтверждения (NOT_PROVEN_RAW)` (claimed EXECUTED without a raw confirmation), and in the table of batches the columns
`Происхождение` (origin) and `Не доказано сырым` (not proven by raw data). The line
`Подтверждённой полнотой этот итог НЕ является...` (this result is NOT a confirmed completeness) is printed only with a non-zero count of unverified ones.

A batch with a declared and absent `result.trx` no longer counts as read
and moves the run into an unclosed state; therefore the counter was renamed to
`Батчей с прочитанным и подтверждённым результатом` (batches with a result that was read and confirmed). A platform skip and a
confirmed empty group with an honest journal row claim zero executed
checks and are not touched by this gate.

All four branches with journal numbers read the ones claimed as executed from the
journal row. Therefore a row of a skip or of an empty group that claims
executed checks is reported by a warning with the name of the batch and the number, does not
get into the confirmed ones and gives the exit code `66`. For a confirmed empty
group the claimed total count is intentionally not imported into the result: the lie is caught by the count of the
ones claimed as executed and not by arithmetic, therefore the line about the ones claimed
as executed without a raw confirmation has no prefix "of them".

The exit code `66` means "the result has checks claimed as executed without a
raw results file". It is not removed by the flag `-AllowIncomplete` and differs
from the code `65` (unclosed batches remain), so that the caller can tell "the folder was not
read to the end" from "the numbers are not proven". The external output was supplemented by the line
`provenance=... journalOnly=... notProvenRaw=...`.

**A clarification of the meaning of `-AllowIncomplete` (see above).** This flag still
means only "I am reading an honestly unfinished folder of results" and still does
not launder an old green result below the minimum. Now it is additionally said directly:
it does not permit accepting numbers **without proof**. Unproven
completeness is a separate problem with its own exit code `66`, and the flag does not suppress it.

The self-check creates a temporary synthetic folder under the ignored
`TestResults/`, checks the traps "a wrong TRX header" and "an identical test name
in two assemblies" and then deletes only its own exact folder. It is not a
full run of the project.

The self-check of the lower threshold is launched from WSL without a build:

```bash
bash tools/test-batches/run-test-batches.sh \
  --no-build \
  --self-check-min-rows \
  --run-root "TestResults/min-rows-self-check-$(date -u +%Y%m%dT%H%M%SZ)"
```

A red batch counts as a closed result: it gave a results file and the exact
numbers of the failures. Only a batch without evidence counts as unclosed: for example,
one interrupted by the time limit without `result.trx` or a launch that left
only the state `STARTED`. This difference is important for training: a red result
shows what to repair next, while an unclosed result gives no right to move the
lock of the full check.

Every command of a run carries three levels of protection. `blame-hang.runsettings` with a
limit of ten minutes is needed to name a hung test. The inner
`TestSessionTimeout` in the same runsettings limits the VSTest session itself.
The outer `timeout --kill-after=60s` limits the host process if what hangs is
not a test but the launcher itself. Such a direct route was chosen because `dotnet
test --no-build` in WSL can end with code `0` and leave no `TRX`, that is,
give an invalid result. The results folder is always under
`TestResults/`, because it is excluded from version control; the old path
`evidence/run/` is also excluded and is not used for new runs.

Exceeding the time is stored as a counter of the batch in `timeout-count.txt`. The first
timeout gives the state `RETRY_REQUIRED_TIMEOUT`: this means "repeat the same
batch", without an automatic division. The second timeout with
`split_on_repeat_timeout=true` gives the state `SPLIT_REQUIRED` and the file
`split-plan.tsv`. If the filter can be split automatically, the plan will have two
child rows `A` and `B` with non-overlapping positive terms and
explicit exclusions. If the filter does not contain at least two positive
terms, the runner writes an honest row `manual` instead of a claim about an
automatic division. The verifier does not take the words of the plan on trust: it
enumerates anew the current test classes of the original batch and of both child rows,
prints separately the number of positive terms and the number of classes really
found, then requires a zero overlap, zero losses and zero extra
classes. Therefore the record "4 terms" is never passed off as "4 classes" without an
actual enumeration of the sources.

An example of launching two cheap batches from Windows:

```powershell
$runRoot = "C:\Projects\llm_mvp_core\TestResults\batches-smoke\run-manual"
tools\test-batches\run-test-batches.ps1 -Only "extension-token-quality,platform-capability-oracles" -RunRoot $runRoot
```

An example of a launch from WSL:

```bash
tools/test-batches/run-test-batches.sh --only extension-token-quality,platform-capability-oracles --run-root TestResults/batches-smoke/run-manual
```

A repeat of the same command with the same `RunRoot` is not a new run but a
resumption. The launcher reads `state.txt` of every batch and skips only
closed batches. A closed green or red batch must have a non-empty TRX of the
current attempt and not simply an old file in the root. If the process is already gone but the
current attempt gave no results file or gave an empty/unparsable file, the
state becomes `INVALID_NO_TRX`, and such a batch is executed anew at the
next launch. Therefore "the process returned zero" no longer means "the batch is
ready": readiness is proven only by a non-empty and parsed results file.

A large batch is now additionally cut into sequential leaves. The batch
stays the human unit of the plan (`design-conversion-local-host`,
`core-m-z-and-remainder` and so on), while a leaf is a technical portion inside it
that saves progress more often. The default mode is `pack`: the runner with a fresh
`dotnet vstest /ListTests` enumerates the methods of the current DLL under the effective filter and
groups the cases of one theory into one method FQN. The indivisible unit by default is
`class:<FQN>`: `[Collection(..., DisableParallelization = true)]` by itself
is a scheduling label and not a proof of a common state, because
leaves are executed sequentially and without parallel processes anyway. Into the
unit `collection:<name>` the runner joins classes only when the original
`CollectionDefinition` is really bound to `ICollectionFixture<...>` or when the
existing manifest `tools/test-batches/leaf-shared-collections.tsv` explicitly
marks the collection as shared-state. If a fixture binding is visible in the sources
but the name `CollectionDefinition` cannot be resolved, the planning stops
fail-closed: it is better not to launch a leaf than to cut a common fixture unnoticed.
The target of 35–40 physical rows and the limit of 60 rows are applied only between such
whole units: the runner has no right to cut one class or a real shared
collection for the sake of a nice size. If one indivisible unit is larger than the limit, it
gets into a separate oversized leaf with a reason in `leaf-oversized-units.tsv`.
The diagnostic mode `method-diagnostic` makes one leaf per method and is needed
only explicitly, when the operator consciously takes apart an oversized pack that hung
again; `off` returns the old behaviour "one batch, one VSTest".

The class `DesignConversionLiveLocalServerTests` is the only canonical
exception to the ordinary packing of the local host: it is measurably too large
for one portion, therefore it lives in the group
`design-conversion-live-local-server-method-diagnostic` and is launched one
method at a time. This does not extend `method-diagnostic` to all classes of
`design-conversion-local-host`: the other server classes stay in the ordinary
packing. If this class or its xUnit collection gets a real common
resource of tests (`IClassFixture<...>`, `ICollectionFixture<...>` or a write into
`leaf-shared-collections.tsv`), the planning of the new group must stop
fail-closed and not silently cut the common resource. For this one route the
source map does not try to be a full C# compiler: any list of base
classes or interfaces of the exact class, a common object of the current collection
obtained through inheritance or a type alias, the same kind of list in any
partial part of the definition class of this collection, another collection or an
absent description of the current collection count as unsafe for
an automatic launch by methods.

The class of the tests of the DPO storage (`DesignConversionDpoStorageTests`) stays in its
existing group (`design-conversion-dpo-storage`), but inside this group it is
divided into small sequential portions by methods (`class-method-pack`).
The other classes of the same group are not divided by methods: they still go
as whole class or collection units. In the historical run of
2026-08-29 this class gave 430 physical checks and took 443.68 seconds in
one portion; one method of confirming many candidates for training
(`LocalArtifactDb_BatchApprovalApprovesManyRuntimeCandidatesWithOneAuthorityRewrite`)
took 252.166 seconds. Therefore the launch scenario takes exactly this method out into a separate
portion and puts the other methods together in small groups. These numbers are only a
historical reference: the current number of methods and physical checks is always taken
from the fresh files `leaf-discovery.tsv`, `leaf-methods.tsv` and
`leaf-pack-report.tsv`. With an incomplete map of the sources or when common
resources, class attributes or inheritance appear, the division is forbidden; this
is checked in all parts of the class. A class of the same name from another
namespace does not count as a proof that this global class may be divided.

Leaf filters are always exact: `FullyQualifiedName=...` joined through `|`.
Substring filters inside a leaf are forbidden, so that the method `Foo.Bar` does not take
`Foo.BarExtended`. A closed leaf additionally compares the TRX membership: the verifier and the
runner read the physical `UnitTestResult`, link `testId` with
`UnitTest/TestMethod className+name` and check that every row belongs to the
exact method set of the leaf, without rows that belong elsewhere, missing rows or extra rows. The plan of the leaves is tied
to a fingerprint: the current `HEAD`, the SHA-256 of the test DLL, the SHA-256 of the runner and of the verifier,
the SHA-256 of `batches.tsv`, the selected effective filter, the operating system, the version and
the details of .NET/runtime/testhost, the leaf timeout/session/hang/max-limit settings,
the SHA-256 of the actual runsettings XML, the SHA-256 of the discovery seed and the SHA-256 of
`leaf-source-collections.tsv` plus the SHA-256 of `leaf-source-exact-bindings.tsv`.
If the fingerprint does not match, the runner
stops fail-closed: an old leaf plan must not be resumed on another DLL, with
another runner/verifier, another source map class/collection or with other
runtime settings.

The cancellation of publishing a result of training is checked by a separate short set of
Linux tests: the weight checkpoint files created by the current launch must be
deleted, while a foreign file with the same bytes under the same name must stay. This
check does not replace a full check of the storage and does not mean that the whole
project is in order.

The evidence inside the leaf-run root:

```text
verification-scope.tsv       ← CANONICAL/FOCUSED the scope and the ban on a full-suite claim for focused
batch-01-design-conversion-live-local-server-method-diagnostic/
    leaf-source-collections.tsv ← the source map class/collection/shared fixture
    leaf-source-exact-bindings.tsv ← the exact link of a class with its source files for narrow exceptions
    leaf-discovery.tsv          ← the current method FQNs and the estimate of physical rows
    leaf-fingerprint.tsv        ← the binding of the plan to HEAD/DLL/runner/batches.tsv
    leaf-plan.tsv               ← stable leaf packs and exact filters
    leaf-methods.tsv            ← every discovered method in exactly one leaf + class/unit
    leaf-pack-report.tsv        ← class/unit/shared-collection split count and the pack summary
    leaf-oversized-units.tsv    ← indivisible units larger than the hard cap
    leaf-runsettings.xml        ← the runsettings XML whose SHA is part of the fingerprint
    leaf-testhost-files.tsv     ← testhost/TestPlatform files whose SHA is part of the fingerprint
    leaf-journal.tsv            ← a row for every leaf attempt
    leaf-001/
        current-attempt.txt
        attempt-0001/
            result.trx
            state.txt
            exit.txt
            stdout.log
            stderr.log
```

A repeat of the command with the same `RunRoot` skips only the closed leaves
`COMPLETED_GREEN` and `COMPLETED_RED`; a leaf with `STARTED`, `RUNNING`,
`LEAF_TIMED_OUT` or an invalid TRX is executed anew without overwriting the
evidence of the neighbours. A red leaf does not stop the other leaves: this is a
product signal and not an infrastructural break. If the launch was stopped by
`MaxLeaves` or `MaxElapsedMinutes`, the root receives the state `INCOMPLETE`
and not `FINISHED`; the verifier accepts such a partial run only with an explicit
`-AllowIncomplete`, and it never counts as a green or a red full
run.

The parent folder of a group of small portions (`leaf-pack`) is not skipped
as a ready group (`batch`) before the entry into `run_leaf_batch`: otherwise an old plan could
bypass the reconciliation of the fingerprint (`fingerprint`) of the current code, DLL, filter and
settings. A repeat inside `run_leaf_batch` skips only the already closed portions
(`leaf`), while the final minimum is still recounted from their TRX.

The resumption is done by the same command and the same `RunRoot`. `journal.tsv`
stays an append-only journal of events: the row `LEAF_INCOMPLETE` of the first
pass is not deleted, while the later terminal row of the same batch becomes the
current projection. The runner summary and the verifier print the projected counts from the
last row of every batch in the order of the manifest, while the raw event count is given
separately as `run_root_raw_journal_rows`. If the resume reached `FINISHED`, the
old `incomplete-reason.txt` is deleted atomically, so that yesterday's cause of the
interruption is not read as the current status.

A good example: one batch first recorded `LEAF_INCOMPLETE` and then on a repeat
of the same command was closed as `COMPLETED_GREEN`; projected rows = 1, raw journal rows
= 2, the result takes the terminal counts. A bad example: two different terminal rows of
one batch with counts/result paths that do not match; the verifier must count this as a
conflict of evidence and not silently choose the last row.

For the current local groups of design conversion the exact numbers must always be taken from a
fresh plan-only, because they depend on the current DLL. After the slow
server class was separated, the first group,
`design-conversion-live-local-server-method-diagnostic`, contains one class,
`DesignConversionLiveLocalServerTests`: a fresh plan showed 46 methods, 46
sequential portions and 60 estimated rows, and every portion contains
exactly one method. The old group `design-conversion-local-host` stays an ordinary
packed group for the other classes of the local host: a fresh plan showed
214 methods, 7 portions and 321 estimated rows. These numbers are not a contract
for a future DLL: after changes of the tests plan-only has to be launched again and
the fresh `leaf-pack-report.tsv` and `leaf-oversized-units.tsv` read.

An example of a plan-only inventory of the slow server class:

```powershell
$runRoot = ".\TestResults\leaf-plan-design-conversion-live-local-server"
tools\test-batches\run-test-batches.ps1 -Only "design-conversion-live-local-server-method-diagnostic" -RunRoot $runRoot -PlanOnly
```

An example of a short bounded launch of one server portion:

```powershell
tools\test-batches\run-test-batches.ps1 -Only "design-conversion-live-local-server-method-diagnostic" -RunRoot $runRoot -MaxLeaves 1 -MaxElapsedMinutes 25
tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

For the old group of the local host the example stays an ordinary `pack` plan:

```powershell
$runRoot = ".\TestResults\leaf-plan-design-conversion-local-host"
tools\test-batches\run-test-batches.ps1 -Only "design-conversion-local-host" -RunRoot $runRoot -PlanOnly -LeafMode pack
```

A short limited launch of the first two small portions of the storage group:

```powershell
$runRoot = ".\TestResults\batches-design-conversion-dpo-storage-method-pack"
tools\test-batches\run-test-batches.ps1 -Only "design-conversion-dpo-storage" -RunRoot $runRoot -NoBuild -MaxLeaves 2
tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

If after a fresh check of the plan not the first but a concrete small
group is needed, use the Linux command below and keep the same folder of results
for the check:

```bash
bash tools/test-batches/run-test-batches.sh \
  --only design-conversion-dpo-storage \
  --run-root TestResults/batches-design-conversion-dpo-storage-method-pack \
  --no-build \
  --leaf-id leaf-005 \
  --max-leaves 1
```

Such a launch checks only the already chosen portions and their journals. It does not
measure the total duration of the whole storage group, does not launch the whole
historical set of 430 physical rows and is not a full check of the
project. All variants of a parameterized test are executed together; if there are
more of them than the limit, a separate large portion is created with a record in
`leaf-oversized-units.tsv`, while the method itself is not cut in half.

Every launch creates `plan.tsv`. This is a dry plan without guesses: for all
rows of the ladder it shows the original filter and the actual `effective_filter`
that will go into VSTest. Even if a late residual
batch was chosen through `--only`, the early rows of the same DLL still add their exclusions. Therefore
the residual batch of the main assembly does not turn back into a wildcard `*` but
takes only the classes not assigned yet.

The ladder of batches is now checked by a separate command:

```powershell
tools\test-batches\verify-test-batches.ps1
```

It prints human-readable counters: how many public test classes were left
without a batch, how many classes received a duplicate assignment, how many
indivisible serial groups were broken and whether the separate Windows assembly of
the desktop panel is taken into account. Additionally the verifier checks that the late residual
batch has real exclusions and not `*`, and performs a small self-check of the
attempt logic: an old root TRX plus a new unfinished attempt must
count as a problem and not as a ready batch. A second self-check creates a
syntactically correct XML with one `Passed` row and a false `executed=0`:
both the runner and the verifier must reject it as a contradictory result.

So that this check does not spend time on one and the same traversal of the list of groups for
every exact rule, the checking script builds once a map "class and
assembly → the first group" for the current main list. The map lives only inside
one launch. If a rule is called with changed rows, without the needed key
or with an arbitrary list, the checking script returns to a fresh computation of the
assignment by the first match; therefore a lost class does not hide, while another
assembly, a similar class name and the same short name in another namespace
cannot be included into the target group by mistake.

The same checking script parses the filters of the rows of the list of groups in advance into
positive and negative conditions and reuses them in the main loop.
This acceleration acts only inside one launch and only with an exact
match of the original filter string; a changed string, including a change of the
case of an operator name, is checked afresh by the old path. An unclear branch of a
filter stays lazy: a matched early branch passes, while a reachable
unsupported branch gives an error, as before the acceleration.

The short self-check of this acceleration does not launch .NET tests:

```powershell
pwsh -NoProfile -File .\tools\test-batches\verify-test-batches.ps1 -SelfCheckPreparedFilterParsing
```

The fast self-check of this route is launched without a build:

```powershell
pwsh -NoProfile -File .\tools\test-batches\verify-test-batches.ps1 -SelfCheckExactHumanBatchAssignmentMap
```

Any violation returns a non-zero exit code. If an already
created run folder has to be checked, pass it explicitly:

```powershell
tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot
```

For a short acceptance of a checkpoint there is a separate focused mode. It does not replace the
canonical ladder of the current `batches.tsv`: focused admits only a custom manifest with
one or several rows and only exact method FQNs of the form
`FullyQualifiedName=Class.Method` joined through `|`. A substring
`FullyQualifiedName~`, a wildcard `*`, negations, empty terms and repeated methods
are rejected, fail-closed. The runner writes `verification-scope.tsv`, while the leaf
fingerprint carries `verification_scope=FOCUSED` and
`full_suite_claim_allowed=false`; the verifier in this mode checks the evidence of the
chosen methods themselves but does not do the global all-class assignment and never
prints a full-suite green.
An additional check is also tied to the current list (`focused manifest`): the set `batch_id`, the SHA256
of the list file, `selected_filter` in `leaf-fingerprint.tsv` and the union of
`leaf-methods.tsv` must exactly match the exact methods of the current
`BatchesFile`. If the manifest is replaced after the run by another valid
exact list, the verifier must end red, even when the old TRX by itself
parses correctly.

A good example of a focused check:

```powershell
$manifest = "$runRoot\public-path-sanitizer-batches.tsv"
tools\test-batches\run-test-batches.ps1 -BatchesFile $manifest -Only "public-path-sanitizer-checkpoint" -RunRoot $runRoot -LeafMode pack -Focused
tools\test-batches\verify-test-batches.ps1 -BatchesFile $manifest -RunRoot $runRoot -Focused
```

Bad examples that must end with an error:

```powershell
tools\test-batches\run-test-batches.ps1 -BatchesFile $manifest -RunRoot $runRoot
tools\test-batches\verify-test-batches.ps1 -BatchesFile $manifest -RunRoot $runRoot
tools\test-batches\verify-test-batches.ps1 -Focused
```

The first and the second examples try to pass off an exact-method focused manifest as an
ordinary canonical run; the third switches focused on with the default canonical
ladder. Old roots without `verification-scope.tsv` stay readable:
an ordinary 18-row ladder receives the label `CANONICAL_LEGACY`, while an old
focused root is accepted only with explicit `-Focused` and a custom manifest as
`FOCUSED_LEGACY`.

For `RunRoot` the verifier is strict: the root state must be `FINISHED`,
`journal.tsv` must not be empty, every folder `batch-*` must have a row in the
journal, and the current status is taken from the last row of a batch in the order of the manifest.
The states `RUNNING`/`STARTED`/unknown ones are forbidden, closed red and green
batches must have a parsable TRX with actual result rows, and the numbers in
the current row of the journal must match the TRX. A platform skip is accepted
only as an explicit `SKIPPED_PLATFORM` with a reason, the number of rows not executed and
without a fictitious green result; the focused verifier in this single case does not
require a leaf/TRX but compares `total` with the current manifest `min_rows`; the raw rows
of the journal stay visible as a separate counter.

The separate assembly of the desktop observation panel (`Tests.ApiDashboardWpf`) targets
Windows and contains nine checks. In Linux/WSL it is not removed from the plan:
the batch `api-dashboard-wpf-windows` receives the state `SKIPPED_PLATFORM`, writes the
reason into its folder and counts nine rows as not executed. This is an honest
boundary of the environment and neither a green result nor a lost batch.

This Windows group now has the exact class-boundary filter
`FullyQualifiedName~ApiDashboardWindowInteractiveTests.` instead of a wildcard. The
sources now have exactly one public test class of this assembly,
`ApiDashboardWindowInteractiveTests`, and nine `[Fact]` methods; therefore
`min_rows=9` stays as it was. The final dot makes the filter a class boundary:
it covers `ApiDashboardWindowInteractiveTests` and the methods of the form
`ApiDashboardWindowInteractiveTests.SomeFact` but does not capture a future
`ApiDashboardWindowInteractiveTestsLookalike`. Such a lookalike class must
receive a separate human-named route and not get into the WPF batch by accident.
After this edit the canonical TSV contained 24 groups: 23 with an explicit
`FullyQualifiedName~...` signal and one wildcard remainder
`core-m-z-and-remainder`. The active weak snapshot shrank to eight rows; the next
server-owned replay/passport slice shrinks the remainder once more.
This is a source-only proof of the map and not a proof of the Windows/WPF runtime:
the window and automation still require a separate Windows launch.

The group `server-owned-replay-manifest-attestation` separates one class
`LlmFromScratch.Tests.ServerOwnedLogicalCapabilityReplayVerificationCompositionTests`.
The source now has three test methods and five physical xUnit rows: the theory
of the HMAC configuration gives three rows, while two facts check the exact replay
attestation and the passport of the executed manifest. `batches.tsv` uses the
class-boundary filter
`FullyQualifiedName~LlmFromScratch.Tests.ServerOwnedLogicalCapabilityReplayVerificationCompositionTests.`:
the dot after the name of the class is needed for the runtime `Class.Method`, but it does not capture a
future `ServerOwnedLogicalCapabilityReplayVerificationCompositionTestsLookalike`.
After this compression the canonical TSV contained 25 groups: 24 rows with an explicit
`FullyQualifiedName~...` signal and one wildcard remainder
`core-m-z-and-remainder`; the next Phase 08 lifecycle slice shrinks the remainder
once more.

The group `phase08-common-user-two-leg-lifecycle` separates one class,
`LlmFromScratch.Tests.Phase08CommonUserTwoLegLifecycleTests`. The source now has
four `[Fact]` methods; `min_rows=3` stays the lower bound for a targeted run.
The TSV uses the class-boundary filter
`FullyQualifiedName~LlmFromScratch.Tests.Phase08CommonUserTwoLegLifecycleTests.`:
the dot is needed so that VSTest matches `Class.Method` but a future
`Phase08CommonUserTwoLegLifecycleTestsLookalike` does not get into this short
group. After the previous Phase 08 compression there historically were 26 groups and six
weak rows. After the singleton slice there were historically 27 groups: 26
named and one residual. The slice of the structure of flows and of the hierarchy of correcting
a result historically brought the ladder to 28 groups: 27 named and one
residual. The three groups of recording pairs, of executing a graph and of the protected folder
of saved models brought the ladder to 31 groups: 30 named and one
residual. The next separation of the slow local server brought the current
list to 32 groups: 31 named and one residual, and the list of classes without
their own exact route to an empty active snapshot.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-phase08-common-user-two-leg-lifecycle"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "phase08-common-user-two-leg-lifecycle" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

Such a targeted launch proves only the Phase 08 portable profile/share/
continue/rollback group and is not a full-suite green.

The group `singleton-flow-node-identity` separates one class,
`LlmFromScratch.Tests.SingletonIdentityTests` from `UniversalFlowSingletonTests.cs`.
Four checks confirm that a repeated creation of the work scheme returns the
same objects of flows and nodes and does not add repeated registrations. Their separate
launch does not check the whole project. The neighbouring classes
`ConcurrentExecutionIsolationTests` and `DeduplicationTests` from the same file
stay in their groups. The filter
`FullyQualifiedName~LlmFromScratch.Tests.SingletonIdentityTests.` is given as a
technical example after the plain-language description: the final dot separates the name
of the needed class from similar names such as `SingletonIdentityTestsLookalike`. At the
moment of the singleton slice there were 27 groups: 26 named and one residual; this is
a historical count after the next separation. The slice of the structure of flows and
of the hierarchy of correcting a result historically brought the ladder to 28 groups: 27
named and one residual. The current three groups of recording pairs, of executing
a graph and of the protected folder of saved models brought the ladder to 31
groups: 30 named and one residual. The next separation of the slow
local server brought the current list to 32 groups: 31 named and one
residual. The list of classes without their own exact route is now empty;
this does not remove the catch-all residual row.
The original list of classes without an exact route stays immutable: new classes must not
be added to it.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-singleton-flow-node-identity"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "singleton-flow-node-identity" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

Such a separate launch proves only the common objects of flows and nodes and the
absence of a repeated registration; it does not close the state of the whole project.

The group `logical-topology-and-result-gap` separates the two remaining light classes
of checking the logical structure: `LlmFromScratch.Tests.TopologyMutationFlowTests`
and `ResultGapLogicalHierarchyTests`. The first class contains sixteen `[Fact]`
about mutations of the structure of flows, the second one four `[Fact]` about the link of a node, a flow and the
orchestrator when a result is corrected. Therefore `min_rows=20` is
twenty physical checks and not two classes. The TSV uses a filter with
the boundary of the full name of the class
`FullyQualifiedName~LlmFromScratch.Tests.TopologyMutationFlowTests.|FullyQualifiedName~ResultGapLogicalHierarchyTests.`:
the final dot is needed by the VSTest launch filter, which sees methods as
`Class.Method`, and does not capture future
`TopologyMutationFlowTestsLookalike` or `ResultGapLogicalHierarchyTestsLookalike`.
At the moment of this compression there historically were 28 groups: 27 named and one
residual. The list of classes without their own exact route contained three
old rows; the immutable original list of weak classes does not change.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-logical-topology-and-result-gap"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "logical-topology-and-result-gap" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

This separate launch confirms only the structure of flows and the hierarchy
of correcting a result; it does not confirm that all tests of the project pass.

The group `result-gap-training-pair-writer` separates the class
`ResultGapPhase07DpoWriterTests`, which records anonymized training
pairs and rows of corrections. The class has six ordinary tests, therefore `min_rows=6`
means six executions and not the quality of training. The filter
`FullyQualifiedName~ResultGapPhase07DpoWriterTests.` ends with a dot:
it keeps the launch on the full name of the class and does not capture a similar name.
In the TSV this exact row stands early, at order 11, right after
`design-conversion-remainder-n-z`, that is, before the wide `dynamic-graph`,
`teaching-translation-dpo` and `orchestration-skills-wiki`: the launcher checks the
groups by the first match and never gets as far as putting it into a wide route by a
word from the name of a method.

A short launch of recording pairs:

```powershell
$runRoot = ".\TestResults\batches-result-gap-training-pair-writer"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "result-gap-training-pair-writer" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

This separate launch confirms only the route of recording anonymized pairs and
corrections; it does not launch training of the model and does not prove the quality of training.

The group `single-combination-graph-runner` separates the class
`SingleCombinationGraphCandidateRunnerTests`, which checks the execution
of one variant of a graph, cancellation and exceeding the time. Fourteen ordinary
tests and two tests with two sets of input data give 18 executions, therefore
`min_rows=18`. The filter
`FullyQualifiedName~SingleCombinationGraphCandidateRunnerTests.` also
ends with a dot and keeps the launch on the full name of the class.
This exact row stands early, at order 12, before the wide graph, training and
orchestration groups. Therefore all 18 rows of test execution stay in their own
group,
including the method
`PublicSurface_IsOneAsyncCandidateMethodWithoutMultiPlanOrchestrationOrTrainingAuthority`,
where the word `Orchestration` is only in the name of the method and not in the name of the class.

A short launch of executing a graph:

```powershell
$runRoot = ".\TestResults\batches-single-combination-graph-runner"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "single-combination-graph-runner" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

The group `retained-domain-model-registry` separates the class
`RetainedDomainModelRegistryTests`, which checks the protected folder
of saved models. In Linux a short launch gives 42 result rows: three
portable rows are executed, and 39 Windows-only rows are honestly counted as
NotExecuted. This is neither a green substitution nor a skip of the whole group. The filter
`FullyQualifiedName~RetainedDomainModelRegistryTests.` ends with a dot,
therefore a future `RetainedDomainModelRegistryTestsLookalike` will not widen the group
silently.

A short launch of the protected folder together with the residue:

```powershell
$runRoot = ".\TestResults\batches-retained-domain-model-registry"
pwsh -NoProfile -File .\tools\test-batches\run-test-batches.ps1 -Only "retained-domain-model-registry,core-m-z-and-remainder" -RunRoot $runRoot -LeafMode pack -NoBuild
pwsh -NoProfile -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

After the slow local server was separated there are 32 physical runner groups in total:
31 named and one residual. On top of them
`tools/test-batches/batches.tsv` itself stores a checkable logical ladder of the version
`test-suite-batch-ladder-v1`: the seven rules of prompt 249, sixteen planned
logical batches and a mapping of every physical row to exactly one logical batch.
This is one carrier and not a second launch list. The runner goes on executing
the physical rows, while `TestSuiteBatchInventoryGuardTests` and
`verify-test-batches.ps1` fail if the logical metadata lost a batch,
referred to an unknown physical row, recorded a duplicate or hid the
Windows-only WPF assembly outside logical batch 16.

When extending the ladder first choose the human logical batch according to the seven
rules in the header of `batches.tsv`, then add or refine a physical row.
If a new test starts a process, a server, a browser or another common runtime
resource, it is the author's duty to give it an existing or a new
group that forbids parallelism; otherwise the first-match classification goes by the
discovered assembly + class FQN. Theories and data rows affect the runtime weight and
the TRX counters but do not give one discovered class owner several batch owners.

The active
list of classes without their own exact route is empty; the residual row
stays a safety net for future new classes and must be confirmed as
empty by a separate state and not by an empty launch of tests.

`LanguageTranslateReferenceMatchingRuleTests` is addressed by the existing row
`core-g-l` next to `LanguageTranslateHeldOutScorerTests` through the exact
`FullyQualifiedName~LlmFromScratch.Tests.LanguageTranslateReferenceMatchingRuleTests.`, therefore the new
class does not widen the wildcard remainder and does not require a second batch canon.
`ProjectWikiCodeDocumentationReferenceMatchingRuleTests`,
`ProjectWikiAngularCodeDocumentationReferenceMatchingRuleTests` and
`ProjectWikiSqlCodeDocumentationReferenceMatchingRuleTests` are addressed by the
existing ProjectWiki group `orchestration-skills-wiki`, because their fully
qualified class names contain `ProjectWiki`, and this row has the filter
`FullyQualifiedName~ProjectWiki` before the wildcard remainder. Therefore for this slice
`tools/test-batches/batches.tsv` does not change.

`OrchestrationReferenceMatchingRuleTests` checks only the new code-level
frozen-reference measurement adapter in
`26.TrainableRouter/Training/OrchestrationReferenceMatchingRule.cs`. The focused
tests create in-memory fake paid provenance for the
`FrozenReferenceCorpus` fixture but do not create a production paid corpus, DPO rows,
teacher calls, model weights, checkpoints or training artifacts. The positive
case proves that prose descriptions are not an authority: the match
is built from the exact bindings (`reference_case_id`, `scenario_id`,
`source_entity_fingerprint`), step-id coverage, ordered step sequence,
DAG/topologically-forward dependency edge set, the phase-tag set and the step-to-phase
assignment. The negative cases mutate role/envelope, the bindings, the order,
missing/extra steps, dependencies, phase tags, duplicate ids/orders/edges,
missing endpoints, self-edge, two-node cycle, longer cycle, backward edge,
unknown fields and an arbitrary high-score property; a separate raw JSON case
checks that an identical invalid cyclic candidate/reference still gives a
fail-closed `false`. This is not a test of `OrchestrationAcceptanceGateEvaluator`:
the current acceptance gate stays a separate self-referential mechanism and is not
promoted to an authority for the frozen reference.

The focused launch of the new adapter:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~OrchestrationReferenceMatchingRuleTests"
```

`DpoPairReferencePreferenceMatchingRuleTests` checks only the generic
deterministic meter "the chosen side is closer to the frozen reference than the
rejected side" in
`14.ContinuousLearning/Core/DpoPairReferencePreferenceMatchingRule.cs`. The tests
use in-memory fake paid provenance and a simple test-only subject predicate,
so as not to duplicate the Translation/DesignConversion/ProjectWiki/Orchestration
matchers and not to call teacher/model/training/DPO generation. The positive
case requires `chosen=true` and `rejected=false`; the mutation cases cover
chosen/rejected swap, both-match tie, neither-match, paid reference copied into
either side, `PaidExternalModel` authorship in either admission side,
prompt/owner-input mismatch, domain/subject/rule-identity mismatch, predicate
failure/cancellation, missing rich side authorship, admission author kind
mismatch at the same content fingerprint, deterministic result surface without
Score/Distance properties, and result-hash binding to the exact
`DpoTrainerPairAdmission.ContentFingerprintSha256` without storing raw
Prompt/Chosen/Rejected bytes or the paid answer.

The focused launch of the new preference adapter:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~DpoPairReferencePreferenceMatchingRuleTests"
```

A separate xUnit guard `TestSuiteBatchInventoryGuardTests` checks not the TRX
of the last run but the map of the test ladder itself. It reads
`tools/test-batches/batches.tsv`, finds the three live test assemblies, including the
Windows-only `Tests.ApiDashboardWpf`, builds the first-match assignments of classes and
compares the weak part of the result with
`Tests/TestSuiteBatchLegacySnapshot.txt`.
The runner is responsible for launching rows and recording evidence, the verifier for
the validity of RunRoot/TRX, and the inventory guard catches a drift before the launch: a new assembly
without a manifest row, a class that accidentally got into the wildcard remainder, a broken
indivisible group or a manual exact-method filter inside the canonical TSV.

The active snapshot is not refreshed automatically and is no longer a full
inventory of the current public test classes. After the groups of
orchestration, routing, the boundaries of connecting the product, test
infrastructure, switching on the model, the WPF panel, server-owned replay/passport,
the Phase 08 lifecycle, the singleton checks of common flows/nodes, the structure
of flows/the hierarchy of correcting a result, recording pairs, executing a graph and
the protected folder of saved models were separated, the list of classes without their own
exact route is empty.
It stores only old weak
classes that for now
get into the wildcard remainder without an explicit `FullyQualifiedName~...` rule.
The immutable baseline of these old weak rows lies in
`Tests/TestSuiteBatchLegacyWeakBaseline.txt`: the active snapshot can only
shrink, which happens when a class receives a strong route. A new weak class is not
added to the snapshot; the right repair is to give it a human-readable prefix in
`batches.tsv` or consciously choose an existing group. The body of the baseline is
additionally pinned by an external SHA-256 anchor in `TestSuiteBatchManifest`,
therefore adding a new weak class to the active snapshot and to the
baseline at the same time is rejected even with correctly recomputed header hashes. The hash
is computed over the LF canon of the body and does not depend on a CRLF/LF checkout. The tests themselves do not
rewrite these files. For a short check of the logical ladder there is the focused manifest
`tools/test-batches/test-suite-batch-inventory-guard-focused.tsv`: it lists
only three exact acceptance method FQNs for the logical-ladder guard. The old wide
inventory diagnostic pack is launched separately and is not mixed with the acceptance
of this slice. This focused manifest does not give the right to claim that all
tests of the project pass.

The minimal check of the logical ladder does not launch the full suite:

```powershell
dotnet build Tests\LlmFromScratch.Tests.csproj -c Release --nologo
$runRoot = Join-Path $PWD ("TestResults\test-batch-ladder-guard-" + (Get-Date -Format "yyyyMMddTHHmmssZ"))
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -BatchesFile .\tools\test-batches\test-suite-batch-inventory-guard-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused -NoBuild
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -BatchesFile .\tools\test-batches\test-suite-batch-inventory-guard-focused.tsv -RunRoot $runRoot -Focused
```

For a canonical discovery-only check of the full inventory without executing tests
launch only the verifier on the main `batches.tsv`; it reads the source/test
inventory, builds the first-match classification and prints the counters of missing,
duplicate and unmapped logical rows:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1
```

A focused run root is temporary evidence under the ignored `TestResults/`. After
reading `summary.md`, `journal.tsv`, the focused `result.trx` and the output of the verifier,
delete only the exact child folders created by this check
(`test-batch-ladder-*`). Do not delete the whole `TestResults/` and do not move these
folders into the tracked tree.

The group `training-entrypoints-and-admission` is moved into the canonical TSV separately from the
wildcard remainder. It catches six input classes of training:
`DpoTrainerPairAdmissionTests`, `LegacyDpoArtifactQuarantineManifestTests`,
`ModelConfigTests`, `PretrainingRunnerTests`, `SchedulerTests` and
`TrainerTests`. This is a fast route for the upcoming edits of training: a failure in
this group shows a problem of the admission of a pair, of the quarantine of old DPO artifacts,
of the model config, of the base trainer, of pretraining or of the scheduler and not the noise of a
large residual batch.

The group `model-core-math-tokenizer` is moved into the canonical TSV separately from the
wildcard remainder. It catches sixteen classes of the mathematics of the model, tensors,
sampling, the tokenizer and the transformer, so that breakages of the computing kernel of the model
are checked by a separate understandable route and not together with unrelated remainder groups
for the letters M-Z.
In the TSV this group is listed by full class names: `MachineLearningTests`,
`MatrixAlgorithmsTests`, `MeanPoolingTests`, `NpyReaderTests`,
`NpyWriterTests`, `P08SamplerCompositionTests`,
`RotaryEmbeddingPositionOffsetTests`, `SamplerTests`,
`SimdMatMulTests`, `TensorCoreTests`, `TensorOpsCausalMaskWithPastTests`,
`TextGeneratorSeededSamplingTests`, `TokenizerEdgeCaseTests`, `TokenizerTests`,
`TransformerKnnTokenizerE15Tests` and `TransformerModelTests`. These are intentionally not the
short words `Tokenizer`, `Transformer`, `Tensor` or `Npy`: the VSTest
runtime filter looks at the full name of a method and could accidentally capture a method of another
class.

The sixteenth class of this group is the checks of sequential cut-offs when the
next token is chosen (`P08SamplerCompositionTests` in the folder `Tests/ExperimentFixes`).
It got here because it checks the same mathematics of choosing a token as
`SamplerTests`: first a mask by the number of candidates, then a cut-off by the sum of
probabilities over the candidates already selected. The explicit full prefix in the TSV was added
at once together with the class: a new class without a human-readable address would fail the inventory of
test groups (`new_test_class_without_strong_batch_signal`), while adding such a
class to the active snapshot of weak classes is forbidden by the rules of the snapshot itself.

The group `semantic-compiler-search-vector` is moved into the canonical TSV separately from the
wildcard remainder. It catches ten classes of semantic compilation, search and
vector search: `OssEquivalentsTests`, `OssEquivalentsV4Tests`,
`PatternFusionTests`, `RoslynCodeAnalyzerTests`, `SearchEngineTests`,
`SemanticCompiler29Tests`, `SemanticCompilerTests`, `SemanticNlpTests`,
`VectorSearchEdgeCaseTests` and `VectorSearchTests`. This is a fast route for
edits of search and of the semantic compiler: it shows a problem in this
surface separately from the common `core-m-z-and-remainder`. The TSV uses
full class names with the namespace `LlmFromScratch.Tests`, so as not to catch a
similar method of another class. This batch does not equal a full green suite:
after it a canonical summary over all groups is still needed.

The group `orchestration-routing-product-boundaries` is taken out in the canonical TSV
separately from the wildcard remainder. It catches seven classes of the path of connecting the product:
`MultiSubPhaseRouterLearnedAuthorityTests`, `OrchestratorModelTests`,
`PluginBoundaryTests`, `PromptRoutingInputCompilerUnitTests`,
`ReflectionWiringTests`, `SolutionProductProjectRegistrationTests` and
`ThinClientApiContractTests`. These checks cover the path "prompt -> compiled
request -> route choice -> orchestrator/model -> reflection wiring ->
plugin/thin-client boundary" with a short separate signal. The TSV uses
full class-level `FullyQualifiedName~...` terms; `ProjectTaskOrchestrationPipelineTests`
is not included here, because it already receives a strong route in the group
`orchestration-skills-wiki` earlier in the first-match ladder.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-orchestration-routing-product-boundaries"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "orchestration-routing-product-boundaries" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

Such a targeted run is useful for a fast diagnosis of the routing/wiring/plugin
surface but does not give the right to write "the whole test check is green". The full
status of the tree appears only from the summary of all thirty groups.

The group `test-infrastructure-evidence-measurement` separates five classes that
watch over the honesty of the test machine itself: `CrossStackFlowSeedHonestyTests`,
`MeasurementNoisePolicyTests`, `TestOwnedOutputRootTests`,
`TestSuiteBatchInventoryGuardTests` and `WorkLeftRagEvidenceIndexTests`. Here
the isolation of temporary files, the RAG inventory, the measurement noise policy and
the guard of dividing tests are checked. They no longer hide in the wildcard remainder, therefore
a breakage of a batch tool gets a short address.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-test-infrastructure-evidence-measurement"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "test-infrastructure-evidence-measurement" -RunRoot $runRoot
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

This targeted run is needed for a fast check of the infrastructure of tests and
measurements. It is not a full-suite green and says nothing about the state of all
project tests.

A short launch of the server-owned replay/passport group:

```powershell
$runRoot = ".\TestResults\batches-server-owned-replay-manifest-attestation"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "server-owned-replay-manifest-attestation" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

This targeted run proves only the server replay/passport group; it is not a
full-suite green and does not close the remaining classes of the wildcard remainder.

The group `model-activation` separates six classes of the separate assembly of switching on the
design conversion model:
`DesignConversionActivatedModelRepositoryHostRuntimeTests`,
`DesignConversionExternalVisualAiReceiptTrustTests`,
`DesignConversionHumanApprovalTests`,
`DesignConversionImprovementLoopSemanticsTests`,
`DesignConversionModelActivationRegistryTests` and
`DesignConversionModelActivationRouteRuntimeTests`. In `batches.tsv` these classes
are recorded by class-boundary terms with a dot after the name of the class, for example
`FullyQualifiedName~DesignConversionHumanApprovalTests.`. This is not a short
substring: the VSTest runtime filter matches `Class.Method` but does not match a
future `ClassLookalike.Method`. A new similar class will stay outside
`model-activation` and will require a separate human-named route and will not
silently change the time of the run.

A short launch of the group of switching on the model:

```powershell
$runRoot = ".\TestResults\batches-model-activation"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "model-activation" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

This targeted run proves only the separate assembly of switching on the model; it
is not a full-suite green and does not check the production modules of training.

### A refs-only switch-on of a ready local DPO model

The command `activate-local-promotion` checks the safe path of switching on an already
ready local promotion record. An external caller does not bring
`DesignConversionPromotedModelActivationRecord`, `Publication`, `Candidate` or
filesystem paths. It passes only the tenant/auth/idempotency/expected generation
and a selector built from safe scalars:

```json
{
  "action": "activate-local-promotion",
  "tenantId": "tenant-design-conversion-route-alpha",
  "requestedByRef": "operator:local-model-lifecycle",
  "reason": "activate already reviewed local promotion",
  "idempotencyKey": "activate-local:<stable-operation-id>",
  "expectedGeneration": 0,
  "localPromotionSelector": {
    "promotionUploadRef": "local://design-conversion/promoted/<manifest-id>",
    "promotedModelId": "<promoted-model-id>",
    "version": "<exact-model-version>",
    "checkpointSha256": "<64 lowercase hex sha256>"
  }
}
```

The meaning of the boundary: the private checkpoint/artifact paths stay only in the
server-owned durable local-promotion journal. The API reads
`ListTrainingIntakeLocalPromotionRecordsAsync`, filters exactly one ready
record of the same tenant by the exact selector, checks that this row is
current, and only then passes the full internal activation record to the existing
`DesignConversionModelActivationRegistry.ActivateAsync`. `promote-local` does not
become an auto-activation because of this.

A good example: the selector contains `promotionUploadRef`, `promotedModelId`,
the exact `version` and the canonical `checkpointSha256`; the answer returns refs/hash
(`checkpointPathRef`) and `productReady=false`.

A bad example: the caller sends a serialized `Candidate`, `Publication`, an absolute
checkpoint path or chooses only by `modelId/version` without the promotion ref and SHA.
Such a request must fail before the mutation.

The focused check of the new slice:

```powershell
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet test Tests/DesignConversion.ModelActivation.Tests/DesignConversion.ModelActivation.Tests.csproj -c Release --filter "FullyQualifiedName~ModelActivationRoute_ActivateLocalPromotion"'
```

This claim honestly proves only the refs-only activation route with test
durable local-promotion records. It does not prove the full `model-activation`
batch, the DPO trainer, the cloud upload/deploy, public HTTP hosting or production
readiness.

The live file `tools/test-batches/leaf-mode-overrides.tsv` now sets three
targeted modes of division. For
`design-conversion-live-local-server-method-diagnostic` this is needed because of a
measurably too large server class: every method receives its own
portion, results file and exact `FullyQualifiedName=...` filter. For
`test-infrastructure-evidence-measurement` this is needed because
`TestSuiteBatchInventoryGuardTests` itself checks heavy mutations of the manifest,
the snapshot and the verifier: one hung method now leaves a debt only for its own
portion, while the RAG and measurement methods that already passed keep separate journals,
results files and fingerprints. At the same time `tools/test-batches/batches.tsv`
still assigns whole classes, so that the static inventory does not lose a class and does
not give a duplicate. For `design-conversion-dpo-storage` the mode `class-method-pack`
divides by methods only the global class `DesignConversionDpoStorageTests` and
isolates the historically slow method of confirming candidates but does not let
this mode spread to neighbouring classes or other groups. When an interrupted
run is continued, the mode, the settings file and the correspondence of the classes to the
sources are compared; the results of the former division do not suit a new plan.

For the guard methods that check several mutations of one list of groups
inside one test the snapshot of the inventory must be built once and passed into all
checks. A repeated full traversal for every mutation turns one leaf into a series
of heavy scans: on a hang such a method loses resumability and can
wreck the whole diagnostic run.

For a short check `-MaxLeaves` or `-MaxElapsedMinutes` can be added.
This is an honest limited set: the verifier with `-AllowIncomplete` will keep the already
closed leaves and explicitly show how many remain. Such a set helps to
hand the check over between invocations but does not replace a full run of the chosen group
and all the more is not a green full run of all tests.

`-MaxLeaves` counts new attempts to execute portions (`leaf`) in total per
call of the launcher (`runner`), even if the chosen list passes through
several groups. For example, with a limit of 3 the first invocation can execute two portions
of the first group and one portion of the next; the third group will not begin an extra test until
the next continuation with the same `RunRoot`. A repeat of the same command with the same
`RunRoot` receives a new budget, skips the already closed portions and continues from
the first open one. `-MaxLeaves 0` means the absence of a limit on the number
of portions.

In the PowerShell wrapper a positive `-MaxLeaves` is compatible only with the leaf modes
`pack` and `method-diagnostic`. The mode `-LeafMode off` does not write `leaf-journal.tsv`,
therefore the wrapper refuses such a combination before WSL; the unlimited
`-LeafMode off -MaxLeaves 0` stays an ordinary launch.

`-MaxElapsedMinutes` is checked before the next portion is launched. It does not promise
to stop the total time of the command hard at exactly this minute and does not abort an already
started VSTest in the middle; a separate attempt keeps its own timeouts.
The limits are recorded in `verification-scope.tsv` as an honest context of the current
call, but the control fingerprint of the plan (`fingerprint`) goes on depending
only on the meaning of the plan: override/mode/filter/source-map/test DLL/runsettings.
Therefore a change of the budget is permitted, while a change of the override or of a filter is still
refused, fail-closed.

With an automatic launch of the PowerShell wrapper this time limit is for now
counted separately in every child process. The total time of the whole command
can be longer; in this correction only the limit of the number of
portions became common (`MaxLeaves`).

The fast self-check of the counter across groups uses a synthetic `dotnet`
that imitates listing tests (`ListTests`) and results files (`TRX`);
it does not launch product tests:

```bash
bash tools/test-batches/run-test-batches.sh --no-build --self-check-invocation-budget --run-root "TestResults/invocation-budget-self-check-$(date -u +%Y%m%dT%H%M%SZ)"
```

The separate self-check of the PowerShell wrapper does not launch product .NET tests:
it performs a controlled substitution of the choice of groups and of the Linux launch (`fake selector`,
`fake WSL`), checks the common budget between the additional and the main child
processes, a stable continuation of the additional check, the rejection of bad
evidence and that the stdout of a child process does not become the exit code:

```powershell
pwsh -NoProfile -File .\tools\test-batches\self-check-wrapper-budget.ps1 -EvidenceRoot .\TestResults\wrapper-budget-self-check-<date>
```

For an audit of resume `RunRoot/run-invocations.tsv` is written next to it. This is neither a
fingerprint nor a condition of the compatibility of the plan but an append-only history of calls:
the runner first checks the existing chain and then appends exactly one
new row. The first row stores the budget of the first invocation, the second the budget of
the next one, and so on. Every row contains an ordinal invocation-id, the
UTC time, the chosen groups, the requested and the actual leaf mode, `MaxLeaves`,
`MaxElapsedMinutes`, the hash of all previous rows and the hash of the row itself. The verifier
checks this chain and the link with `journal.tsv`, therefore an absent or a
corrupted header, a deletion of an early invocation, a broken sequence, a
duplicate id, text instead of a numeric budget or a substitution of an old row
becomes separate red evidence and not a silent loss of history.

In this group the RAG inventory must work both under Windows and from WSL. The product loader
for the evidence index converts a Windows-absolute path of the form `C:\...` into
`/mnt/c/...` before any joining of paths, therefore a refusal is not masked by a
relative Linux tail. The WorkLeft test sources are first checked in the
live folder of the session and then in `archive`, where the old files were moved
after the consolidation of 25.08.2026; the expected hashes do not change in the process.

## A focused check of the quarantine of old DPO artifacts

This slice checks that the old three-field DPO sets and the seed folders
`dpo-runs` stay only a historical cold-start base. The check does not
train a model and does not delete files: it compares the manifest, two JSONL registries,
SHA-256 and the number of non-empty lines over the live repository.

The live quarantine:
`training-data/legacy-dpo-artifact-quarantine/2026-08-30/manifest.json`.
On 30.08.2026 it covers 61 files
`experiments-v2/INTERNAL-TRAIN-READY-V191/results/**/dpo-pairs-normalized.jsonl`
with 37 647 lines and 439 `dpo-runs/**/dpo-pairs.jsonl` files with 43 550
lines; next to them 7 held-out files with 350 lines are counted. All records have
`BASELINE_ONLY_COLD_START_FOREST`, `training_allowed=false` and
`semantic_publication_allowed=false`.

The check by a script:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\training-artifacts\verify-legacy-dpo-artifact-quarantine.ps1
```

The focused test:

```powershell
dotnet test Tests\LlmFromScratch.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~LlmFromScratch.Tests.LegacyDpoArtifactQuarantineManifestTests"
```

This scope proves only the quarantine of historical DPO artifacts. It is not a
full run, does not launch training and does not permit a semantic
publication of old pairs.

`DesignConversionLocalIndependentQwenRuntimeCanaryTests` stays in the common
inventory but not in the weak snapshot: in the first-match ladder it receives the strong
signal `DesignConversionL` and gets into the DesignConversion remainder from A to M. This
membership does not accept real answers of Qwen and does not change the boundary of quality:
the contract evidence stays a separate layer of 24 of 24, while the runtime canary without a
Windows opt-in, the model and the three production pins stays at 0 of 4 accepted
real calls. In Linux/WSL this is an honest Skip/NotExecuted and neither a green one nor a
reason to remove the canary from the inventory.

The focused GitHub Actions workflow writes evidence just as explicitly, though without the
batch ladder: every focused `dotnet test` receives its own folder
`TestResults/focused-verification/<human-name>/` with `result.trx`, `output.log`,
`state.txt` and `exit.txt`. The six focused test steps are marked
`continue-on-error: true`, so that a red test does not stop the gathering of evidence
for the next tests. The final `upload-artifact` is launched with `if: always()`
and attaches all TRX/log/state/exit files that had time to appear. Only
after the upload a separate aggregation gate reads all six folders and makes the job
red if at least one folder is absent, does not contain a non-empty TRX, has a state other than
`COMPLETED_GREEN` or a non-zero exit. If GitHub killed a step on timeout,
`state.txt` will stay `RUNNING`, and the final gate will honestly show an unclosed
test instead of a silent loss of evidence.

## A portable check of the deferred publication of a derived index

The file `conversion-results.jsonl` stays the authoritative journal of the results of
Design-to-Code. The file `conversion-results.index.json` is a derived accelerator of
reading: it can be built anew from the journal, therefore a failure of its publication
after a successful JSONL write returns an honest successful result with the flags
"the index is deferred" and "cross-file atomicity is not claimed". The old bytes of the index
do not change, the temporary `*.write.tmp` is deleted, and the next write
restores the index from the whole authoritative journal.

This failure should not be imitated by holding the destination file through
`FileShare`: Windows and Linux/WSL permit the replacement of an open file differently.
Three negative tests use an internal callback right before the
atomic `File.Move` and throw `IOException` exactly once. The callback is `null`
by default, does not widen the public API and does not change the production
classification of `IOException` or `UnauthorizedAccessException`.

The short check is tied to two manifest rows: three negative scenarios
and the five nearest positive scenarios of growth, restoration and cancellation.

```powershell
$runRoot = Join-Path $PWD ("TestResults\design-conversion-derived-index-deferred-focused-" + (Get-Date -Format "yyyyMMddTHHmmssZ"))
tools\test-batches\run-test-batches.ps1 -BatchesFile tools\test-batches\design-conversion-derived-index-deferred-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused -NoBuild
tools\test-batches\verify-test-batches.ps1 -BatchesFile tools\test-batches\design-conversion-derived-index-deferred-focused.tsv -RunRoot $runRoot -Focused
```

This focused run expects at least eight physical xUnit rows without
skips. It proves only the boundary of the authoritative journal and of the derived
index; the right to declare the whole set of tests green stays `false`.

## A portable refused write of the authoritative JSONL journal

A refused write of `conversion-results.jsonl` itself differs from a refusal of the derived
index: the operation returns a typed safe error, while the original bytes
of the journal and of the index stay unchanged. The journal must not be held with `FileShare.Read` for
such a check: Windows forbids a competing write, while Linux/WSL can
permit it. The test uses the already existing internal callback right before
the authority file is opened and throws `IOException` exactly once. The next
write by the same instance must end within a limited time, which
proves that the gate was released; a fresh reader and the physical lines confirm a
single record without a duplicate, while no temporary `*.tmp` files are left.

The narrow manifest contains the changed negative test and four unique
positive neighbours: the ordinary first/second append, waiting for the mutation lease, an
idempotent repeat with a restoration of the index and a cancellation without a mutation.

```powershell
$runRoot = Join-Path $PWD ("TestResults\design-conversion-authority-jsonl-write-failure-focused-" + (Get-Date -Format "yyyyMMddTHHmmssZ"))
tools\test-batches\run-test-batches.ps1 -BatchesFile tools\test-batches\design-conversion-authority-jsonl-write-failure-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused -NoBuild
tools\test-batches\verify-test-batches.ps1 -BatchesFile tools\test-batches\design-conversion-authority-jsonl-write-failure-focused.tsv -RunRoot $runRoot -Focused
```

At least five physical xUnit rows are expected, without failures and skips. This
run proves only the refused write of the authoritative journal and its recovery;
it is not a full run of the tests.

## A portable refusal to publish the training journals

The journals of requests `training-intake-requests.jsonl` and of launches
`training-intake-runs.jsonl` are published by a common static
copy-on-write operation. The internal test callback is called after `FlushAsync` and
`Flush(flushToDisk: true)`, after the cancellation check, but right before
`File.Replace` or `File.Move`. In production the callback is `null`; it receives
only the kind of the journal (`TrainingIntakeRequests` or `TrainingIntakeRuns`) and does not
receive a path, JSON or an idempotency key. Therefore the seam does not become a new
channel of data leakage and does not change the existing classification of `IOException` and
`UnauthorizedAccessException`.

Three negative tests no longer rely on `FileShare`: such a lock
stops the replacement of a file in Windows but may not stop it in Linux/WSL.
A one-time callback through `Interlocked` throws `IOException` exactly on
the first attempt to publish. The tests check the old bytes of the journal, the absence of
`*.copyonwrite.tmp`, a stable safe error without a path and private markers,
the release of the gate and a single record after a repeat by the same instance.

First the build in the permitted WSL environment and a targeted check of the three negative
methods:

```powershell
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet build Tests/LlmFromScratch.Tests.csproj -c Release --nologo'
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter "FullyQualifiedName=DesignConversionLocalArtifactDbTrainingIntakeDurabilityTests.CreateTrainingIntakeAsync_InjectedPublicationFailureAfterTempFlush_FailsClosedPreservesBytesAndRetryAppendsOnce|FullyQualifiedName=DesignConversionLocalArtifactDbTrainingIntakeDurabilityTests.CreateTrainingIntakeAsync_WriteFailure_ReturnsStableSafeErrorWithoutPathTempExceptionTenantKeyOrPrivateMarker|FullyQualifiedName=DesignConversionLocalArtifactDbTrainingRunDurabilityTests.RunTrainingIntakeAsync_InjectedPublicationFailureAfterTempFlush_FailsSafelyPreservesBytesAndRetryAppendsOnce"'
```

The canonical short check adds four positive neighbouring
scenarios and ties the result to the sources, the DLL and the manifest:

```powershell
$runRoot = Join-Path $PWD ("TestResults\design-conversion-training-journal-publication-failure-focused-" + (Get-Date -Format "yyyyMMddTHHmmssZ"))
tools\test-batches\run-test-batches.ps1 -BatchesFile tools\test-batches\design-conversion-training-journal-publication-failure-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused -NoBuild
tools\test-batches\verify-test-batches.ps1 -BatchesFile tools\test-batches\design-conversion-training-journal-publication-failure-focused.tsv -RunRoot $runRoot -Focused
```

Exactly seven physical xUnit rows are expected without failures and skips, and the verifier
must return code `0`. This check proves only the boundary of publishing two
journals and four neighbouring contracts; it is not a full run and does not give the
right to declare the whole set of tests green.

## A portable refusal to publish the journal of local promotion

The journal of local promotion first publishes a limited durable pending
and only then assembles and atomically replaces the target JSONL file. The internal test
callback is placed after the cancellation check and right before the publication of the
pending file, inside the existing boundary of error handling. In production it
is `null`, does not receive a path, a journal record or the identifiers of the operation and does not
change `CancellationToken.None`, fsync, recovery, the exception filters or the order
pending → temporary file → replacement. A one-time `IOException` therefore
reproduces the refusal in the same way in Windows and Linux/WSL without relying on different rules of
`FileShare`.

Two negative tests check that the target bytes are unchanged, an exact stable
error without a path and private markers, the absence of pending/temp/stage traces and a
successful repeat by the same database object within ten seconds. The repeat calls the callback
a second time and adds exactly one record without a duplicate. Four positive neighbours
protect the ordinary two writes and replay, waiting for the common mutation lease for the
promotion and the rollback, and a single rollback after an unfinished promotion.

The build of the test project and a targeted check of the two negative methods:

```powershell
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet build Tests/LlmFromScratch.Tests.csproj -c Release --nologo'
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter "FullyQualifiedName=DesignConversionLocalArtifactDbTrainingLocalPromotionDurabilityTests.RunTrainingIntakeAndPromoteLocalAsync_InjectedPendingJournalPublicationFailure_FailsSafelyPreservesBytesAndRetryAppendsOnce|FullyQualifiedName=DesignConversionLocalArtifactDbTrainingLocalPromotionDurabilityTests.RollbackTrainingIntakeLocalPromotionAsync_InjectedPendingJournalPublicationFailure_FailsSafelyPreservesBytesAndRetryAppendsOnce"'
```

The canonical short package ties six exact methods to the sources, the DLL
and the manifest:

```powershell
$runRoot = Join-Path $PWD ("TestResults\design-conversion-local-promotion-journal-publication-failure-focused-" + (Get-Date -Format "yyyyMMddTHHmmssZ"))
tools\test-batches\run-test-batches.ps1 -BatchesFile tools\test-batches\design-conversion-local-promotion-journal-publication-failure-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused -NoBuild
tools\test-batches\verify-test-batches.ps1 -BatchesFile tools\test-batches\design-conversion-local-promotion-journal-publication-failure-focused.tsv -RunRoot $runRoot -Focused
```

Exactly six physical xUnit rows are expected without failures and skips, and the verifier
must return code `0`. The whole affected class is checked separately by a limited
launch:

```powershell
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && timeout 600s dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~DesignConversionLocalArtifactDbTrainingLocalPromotionDurabilityTests"'
```

The control launch of this slice executed 29 physical rows: 29 passed, there are no failures
and skips. None of these runs is a full check of the whole
set of tests or gives the right to declare it green.

## A portable refusal to publish the registry of model activation

The activation registry first creates a new temporary file, writes JSON without a BOM,
performs an asynchronous flush and a forced flush to disk, closes the file and
only then atomically replaces the current snapshot. The internal test callback
is placed between the durable write of the temporary file and the replacement. In production it is
`null`, does not receive a path, JSON, a tenant or an operation key and therefore does not
widen the surface of leakage.

The negative test introduces a one-time `IOException` through `Interlocked` and does not
rely on the rules of read-only/FileShare that differ between Windows and Linux.
It checks the exact safe code and the error text without a private marker,
unchanged old bytes, one old durable operation, the absence of temporary
files and the former version both in the warm cache and in a new instance of the registry.
A repeat of the same command by the same instance must end within ten seconds,
call the callback a second time, publish generation 2 and leave exactly two
durable operations without a duplicate.

First the test project is built and the exact negative method is launched in the
permitted WSL environment. Then the canonical short package adds four
positive neighbouring scenarios and ties the result to the sources, the DLL and
manifest:

```powershell
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet build Tests/LlmFromScratch.Tests.csproj -c Release --nologo'
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter "FullyQualifiedName=DesignConversionModelActivationRegistryTests.ActivateAsync_InjectedPublicationFailureAfterTempFlush_PreservesCachedAndDurableSnapshotAndRetryPublishesOnce"'
$runRoot = Join-Path $PWD ("TestResults\design-conversion-model-activation-store-publication-failure-focused-" + (Get-Date -Format "yyyyMMddTHHmmssZ"))
tools\test-batches\run-test-batches.ps1 -BatchesFile tools\test-batches\design-conversion-model-activation-store-publication-failure-focused.tsv -RunRoot $runRoot -LeafMode pack -Focused -NoBuild
tools\test-batches\verify-test-batches.ps1 -BatchesFile tools\test-batches\design-conversion-model-activation-store-publication-failure-focused.tsv -RunRoot $runRoot -Focused
```

Exactly five physical xUnit rows are expected without failures and skips, and the verifier
must return code `0`. The whole class of the registry is checked by a separate limited
launch. These checks are not a full run of the whole set of tests and do not
give the right to declare it green.

The control launch of the slice executed five physical rows: 5 passed, there are no failures and
skips, the verifier returned code `0`. A separate launch of the whole class of the registry
executed 73 rows: 73 passed, there are no failures and skips.

## Saving trained weights while an open file is held

This slice protects the saving of weights and metrics after the accuracy of
Design-to-Code is measured on Linux/WSL over `/mnt/c`. The error was not in the cleanup: an ordinary
`.NET File.Move` moved the temporary file to the final name, but while the second
open file was still held to prove ownership, the final name was
visible in the folder and at the same time could not be opened for reading. The
"physical file object" here means the same file on disk and not a
new name with similar bytes. The checksum is the SHA-256 with which the tests
check that the content was not substituted. The observer is a handler of the stages of
saving through which the bridge confirms the ownership of the files; the tests
additionally observe its work.

After a Release build two short portions are launched: the first portion of five
exact methods checks the three original failures of saving the measured accuracy and
two protections of the file publication; the second portion of two methods separately
checks the ordinary trainer without an observer and the existing protection from a foreign
hardlink-substituted final file:

```powershell
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && env -u PROJECT_WIKI_TRAINING_ARTIFACT_ROOT timeout 240s dotnet build Tests/LlmFromScratch.Tests.csproj -c Release --nologo'
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && env -u PROJECT_WIKI_TRAINING_ARTIFACT_ROOT timeout 180s dotnet test Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll --filter "FullyQualifiedName=DesignConversionDpoStorageTests.EvaluatedBridge_PersistsHeldOutAccuracyIntoRuntimeCheckpointExportMachineAndReload|FullyQualifiedName=DesignConversionDpoStorageTests.ImportedEvaluatedRuntimeEvidence_IsSnapshotAndClearsAfterTrainBatch|FullyQualifiedName=DesignConversionDpoStorageTests.ImportedEvaluatedRuntimeEvidence_ClearsAfterSuccessfulEvaluateAsync|FullyQualifiedName=DesignConversionDpoStorageTests.DpoTrainer_LinuxNoReplacePublicationKeepsFinalOpenWithRetainedStagingProof|FullyQualifiedName=DesignConversionDpoStorageTests.DpoTrainer_LinuxExistingFinalDestinationFailsClosedAndPreservesForeignBytes"'
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && env -u PROJECT_WIKI_TRAINING_ARTIFACT_ROOT timeout 180s dotnet test Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll --filter "FullyQualifiedName=DesignConversionDpoStorageTests.DpoTrainer_LinuxNoObserverPublicationUsesRealProofAndPublishesPolicyAndMetrics|FullyQualifiedName=DesignConversionDpoStorageTests.DpoTrainer_ForeignHardLinkedFinalReplacementIsRejectedAndPreserved"'
```

The physical TRX/XML has to be checked against the full names of the methods and the outcome of every
row; the header `Passed!` is not by itself sufficient proof.
Seven rows in two portions are not a full run of the whole class or of the whole
set of tests.

## A permitted external teacher and the honest authorship of the sides of a pair

> Note 2026-09-01 (executor): the exact dual-target external-teacher
> aggregate now separates two duties. The external teacher request
> is written off and committed exactly once, only to pin the reference
> pairs. After this the ordinary local runner receives store-minted child records and
> must really continue the local model; the successful path is accepted only
> when a continue-training probe proves that the checkpoint changed after a fresh
> load. This is neither a readiness flag nor a repeated consumption of the external teacher.
> After a store-owned committed external consumption the bridge does not hold the parent
> lease for the composite and does not write off the original teacher request again: the bridge
> receives two store-minted child passports from the committed transaction/group
> identities and the real custody payload. The train partition for the bridge keeps
> the order of the prepared batches but materializes every matched row through
> the checked custody secret; the final resolved records no longer count as already
> revealed.
> For a committed external promotion the bridge receives a separate store-minted
> transfer-row override: the ordinary evaluated packing takes the materialized
> `TrainRecords`, while the identity/source sets are reconciled with the consumed partition.
> The positive storage helper moves one held-out child into the same
> review-pending lifecycle as the train children: first Save writes
> a public row without the raw payload, then the approval mints persisted
> custody evidence, and the bridge now reveals the held-out from the storage evidence
> and not from the caller's in-memory row. The helper does not assemble custody by hand:
> after the runtime-approved metadata and the artifact proof refs it reuses the
> canonical `AttachOptimizerPayloadCustody` with the original real html/css.
> The committed external local-promotion path accepts a replay with an already recorded
> Intent but does not skip the validation of the state machine: Prepare/Intent are brought up
> before the pair-store/result gates, while Prepared/Committed stay only in
> `StorePromoteLocalIdempotencyResultAsync`.
> The Prepared journal hashes must also be based on pair-store rows:
> the committed external path writes store-minted transfer pairs through the same
> `PersistFinalTrainingIntakeDpoPairsBeforeRunner`, without substituting the caller's
> originals and without skipping the pair-store evidence.
> The partition checks after the runner no longer use one old snapshot for
> all boundaries. The admitted comparison takes a frozen snapshot, the check before the bridge
> and the check before the publication reread the training-intake records; for the
> committed external path only two train rows are replaced by store-minted
> transfer rows, while the held-out exam stays a fresh read. If a held-out row
> changes after the runner, the local publication must stop, fail-closed, before
> upload/activation.
> A focused exact run must check two different things: the external reference was consumed
> once, while a replay calls neither an external teacher request nor a local
> continuation of training any more; at the same time the first launch must have
> `CheckpointMutated=true`, a verified continue-training and a promoted checkpoint
> different from the checkpoint of the external transaction.

This slice protects two early barriers around a locally hosted open
teacher.

The first group of checks concerns the internal admission of a corpus. First a request
with the right confirmation of the comparison but with wrong settings of saving
the trained model must stop before three actions: before the one-time
receipt of the admission is spent, before the training machine is launched and before the
supplier of the base policy is called. After this a repeated request with the same receipt
and corrected settings must pass the whole local tail: one
server external transaction pins the reference pair, then the ordinary
local runner continues the model on store-minted child pairs, the bridge
saves the checkpoint, writes a local-only receipt, checks a fresh load and
returns a durable local-ready model record. This proves that a bad
request did not burn the one-time admission, and a good request no longer gets stuck after
external-consumption commit.

This bridge checks four plain-language scenarios. The successful scenario:
the admitted corpus keeps the train/held-out partition, the custody commitment, the
child identities and the source-proof identities; two training rows become
store-owned child transfer rows, while the held-out rows stay an exam and do not
become training-grade by accident. A repeat of the same request returns the
saved result without a second external write-off, without a new local
mutation, without a new publication, without new journal/pair files. The scenario
of wrong settings stops before the receipt, the runner, the output directory, the
publication and the machine mutation. The scenario of a substituted receipt has no right
to return a cached terminal result. The scenario of a non-corpus request must not fall into the
ordinary promote-local route.

The limit of the claim: the green checks below prove only this local
bridge and the neighbouring generic committed-external local-continuation tail. They do not
prove external AI/eval/cloud execution, a remote upload to the model
server, an automatic activation of the model for production traffic, a full
solution build on WSL or the whole test suite. The publication in this slice stays a
local-only receipt: the manifest explicitly does not claim a remote upload or a model-server
promotion.

The second group concerns ordinary rows with an open teacher. The teacher's passport
says which model took part but does not say who wrote each side of the
pair. Therefore the helper function of the tests now adds an explicit authorship
before the hidden content of the pair is bound to the hashes. At the same time a row with the status
"awaiting a check" without a separate independent proof of preference
is still not admitted through the trainer's entry point. The neighbouring successful test checks
a separate path of measuring and saving the model: the authorship and the teacher's permission
are checked for the training and the held-out check examples.

The actual Debug run of this bridge slice in WSL was performed by these commands:

```bash
cd /mnt/c/Projects/llm_mvp_core
timeout 240s dotnet build --no-restore
timeout 240s dotnet test Tests/LlmFromScratch.Tests.csproj --no-restore --filter 'FullyQualifiedName~DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_CommitsExternalConsumptionOnceAndExactReplayHasNoNewEffects'
timeout 360s dotnet test Tests/LlmFromScratch.Tests.csproj --no-build --filter 'FullyQualifiedName~DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_CommitsExternalConsumptionOnceAndExactReplayHasNoNewEffects|FullyQualifiedName~DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_InvalidBridgeOptionsFailBeforeCorpusReceiptOrMachine|FullyQualifiedName~DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_TamperedReplayReceiptCannotReturnCachedTerminal|FullyQualifiedName~DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_NonCorpusIntakeRequestFailsBeforeOrdinaryPromotion'
timeout 360s dotnet test Tests/LlmFromScratch.Tests.csproj --no-build --filter 'FullyQualifiedName~DesignConversionDpoStorageTests.LocalArtifactDb_RunTrainingIntakeAndPromoteLocalAsync_ExactDualTargetTeacherAggregate'
```

The results of this Debug run: the solution build returned code `1` only because of
six WSL errors of the absent WindowsDesktop SDK in desktop projects, while
`44.DesignConversionDomain` and `Tests/LlmFromScratch.Tests.csproj`
compiled. The primary corpus replay test passed `1/1`. The corpus-neighbour
set passed `9/9`: these are four named tests where the invalid bridge options
expand into six physical theory rows. The generic committed-external
local-continuation set passed `5/5`.

The short check after a Release build consists of two separate groups of tests:

```powershell
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && env -u PROJECT_WIKI_TRAINING_ARTIFACT_ROOT timeout 240s dotnet build Tests/LlmFromScratch.Tests.csproj -c Release --nologo'
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && env -u PROJECT_WIKI_TRAINING_ARTIFACT_ROOT timeout 180s dotnet test Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll --no-build --filter "FullyQualifiedName~DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_InvalidBridgeOptionsFailBeforeCorpusReceiptOrMachine|FullyQualifiedName~DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_CommitsExternalConsumptionOnceAndExactReplayHasNoNewEffects|FullyQualifiedName~DesignConversionDpoCorpusAdmissionTests.LocalPromotionWithCorpusAdmission_TamperedReplayReceiptCannotReturnCachedTerminal"'
wsl.exe -d Ubuntu-24.04 -- bash -lc 'cd /mnt/c/Projects/llm_mvp_core && env -u PROJECT_WIKI_TRAINING_ARTIFACT_ROOT timeout 180s dotnet test Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll --no-build --filter "FullyQualifiedName~DesignConversionDpoStorageTests.BuildOrdinaryExternalTeacherApprovedRuntimeRecord_CarriesOpenTeacherSideAuthorshipBeforeIntake|FullyQualifiedName~DesignConversionDpoStorageTests.EvaluatedBridge_ValidExternalTeacherAcrossTrainAndHeldOutSucceedsAndDeduplicatesRequest"'
```

These short commands check only the chosen boundaries. The now closed bridge
from an admitted open-teacher corpus to a durable local publication is
checked by separate tests of a repeated launch after a failure and a cancellation. They do not
launch a cloud upload, an activation on the model server, the whole set of tests or a
check of Windows.

## The old journal of the quality threshold and portable line breaks

The check of an old repeat of a local publication of a model reassembles the
operation journal by hand to remove from the result only the version of the rule of the quality
threshold. This must leave the journal internally valid: the repeat must get
to the comparison of the threshold rules and stop exactly there, without launching training,
a publication or an activation of the model.

The working writer of the operation journal always ends every record as a CRLF-terminated line.
Therefore the tests that change the records of this journal by hand must also write
CRLF. If an ordinary writing of lines with LF is used on Linux, the reader rightly
considers the file damaged and returns a refusal of the operation state earlier than the needed
check. Such a result does not prove the behaviour of an old valid journal;
it proves only the protection from a broken file.

The short check of this slice consists of three semantic points: an old valid
journal without the version of the rule must fail on a conflict of the threshold rule; the current
journal with the version of the rule must be repeated without new training; an intentionally
corrupted chain of operations must still stop as a damaged
operation journal.

## Holding the publication artifacts during a deferred loading

The check of a deferred loading of a model must take into account the different semantics of file
names on Windows and Linux. On Windows an open file with a narrow mode of shared
access blocks deletion, writing and renaming, therefore the test directly
checks that an outside attack on the name of the file does not pass while the loader stands
paused.

On Linux an open descriptor does not forbid `unlink` or `rename` of a name in a
folder. If the test itself deletes a path from the manifest, it will destroy the input of the loader and
get an error of an absent file and not a proof that the artifact is held.
Therefore the Linux branch of this check does not do destructive operations with names:
it checks that all expected paths exist and the bytes did not change during the
pause. The Linux protections from a substitution of the physical file object are checked by
separate identity-bound tests of the trainer and of the file bridge.

A separate Linux check of the limit of the length of a name expects `ArgumentException`.
This does not weaken the fail-closed behaviour of the storage: a name longer than 255 bytes of UTF-8
is stopped before the system call as a wrong input leaf component, while
damaged or substituted saved files are still checked by
separate scenarios of a refusal of the storage.

In the same small sheet there is a check of cleanup after a non-fatal primary error and a
fatal error of releasing the reservation. The current Linux implementation can already
delete the temporary file that belongs to the attempt through the held descriptor, therefore
a repeat after such an error must get to a successful publication of the step and not
lock in an old collision of a temporary file.
