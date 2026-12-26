# ARCHITECTURE.md — LlmFromScratch System Architecture

Last update: 2026-09-08 (repository-owned reference-matching calibration manifest sealer/opener, repository-owned frozen reference corpus disk sealer/opener and canonical address boundary, repository-owned training artifact clone custody preparation for DPO/model strict readers, DesignConversion repository-owned DPO dataset creation/reuse, DesignConversion ModelServer improvement-loop server-owned DPO context wiring, Translation DPO source-row identity reuse guard, Orchestration DPO clean-miss creation/reuse, Translation CLI repository-owned DPO/model entrypoint, CodeDocumentation server-owned DPO training lease broker/executor, CodeDocumentation CLI ModelServer train-and-publish bridge, tracked lease clone-safety and cross-process incremental trainer child checkpoints, shared remote routing transport extracted below ModelServer authority, repository model index manifest/checkpoint hash binding)

## Documentation Navigation

This architecture file is the high-level system map. Detailed, human-readable
implementation documentation for each project is indexed in
[`docs/projects/PROJECT-DOCUMENTATION-INDEX.md`](projects/PROJECT-DOCUMENTATION-INDEX.md).
Use those per-project documents for UML, algorithm steps, code references,
test/QA mapping, and honest status boundaries. This file intentionally does not
duplicate every project-level detail.

### Repository-wide source scanners used by tests

Some architecture tests inspect the repository tree to prove source ownership:
for example, one literal should have exactly one production owner, or one
contract record should have exactly one production definition. Those tests must
scan source files through `RepositorySourceScanner`, not through a raw recursive
`Directory.EnumerateFiles` call.

The reason is practical and architectural: the repository can contain service
folders from previous test runs, evidence capture, build output, or protected
temporary lock probes. Those folders are not product source. A source-ownership
test should skip them and tolerate inaccessible leftovers, while still failing
when the same literal or type is duplicated in real source code.

### Repository model index integrity

`models/index.json` is an inventory of already-materialized repository assets,
not a source of trust by string pointer. A model row is active/preservable only
when it names both a repository-relative `manifest_path` and `checkpoint_path`,
contains lowercase SHA-256 bindings for the manifest and checkpoint, and those
hashes match the current physical files in the checkout. The
`manifest_checkpoint_sha256` field intentionally repeats the physical
checkpoint hash: it binds the manifest row to the same checkpoint bytes that the
loader will open.

`00.Core/RepositoryModelIndexIntegrityGuard.cs` owns this repository-wide
validation. Domain publishers such as Translation remain consumers: before they
update `models/index.json`, they validate all existing rows and fail closed if
an unrelated row is incomplete, points outside the repository, crosses a
reparse point, names a missing file, or has stale hashes. Phase 08 lifecycle
checks also use the guard, so a manifest-only row no longer makes an
orchestration common leg look active.

The `orchestration-v1` registry row now binds the existing
`models/orchestration/orchestration-v1/manifest.json` and
`models/orchestration/orchestration-v1/orchestration-v1-checkpoint.json` bytes
by SHA-256. This was metadata binding only: no checkpoint, manifest payload,
training data, training run, or semantic-quality field changed.

### Cross-platform ownership for test output roots

Tests that create generated evidence outside the repository use
`TestOwnedOutputRoot` instead of writing directly into a developer-selected path.
The helper creates a GUID-named direct child under the operating system temp
directory, rejects repository paths, rejects parent traversal, and refuses to walk
through an existing link or reparse segment.

The platform contract is intentionally asymmetric. Windows keeps the strongest
guarantee: cleanup opens each traversed directory with a native handle that does
not follow reparse points and does not allow delete-sharing, so another process
cannot rename that directory while cleanup is enumerating it. Linux and macOS
cannot provide the same mandatory no-delete-share rule, so their contract is
no-follow ownership rather than rename prevention: cleanup opens the directory
with `O_DIRECTORY`, `O_NOFOLLOW`, and `O_CLOEXEC`, takes an advisory `flock`, and
fails closed if the final path component is a symbolic link. The Unix regression
test proves that a directory link inside the owned root is removed as a link and
does not delete the external target.

### DesignConversion durable storage on Windows and Linux

`44.DesignConversionDomain/DesignConversionHandleBoundDirectory.cs` is the
shared durable-file boundary for post-evaluation state and Design-to-Code DPO
storage. It is not a plain `File.Move` wrapper: callers use it when a JSON or
JSONL authority file must be opened, inventoried, replaced, or deleted without
following links into a different authority tree.

Windows remains the strongest implementation. It opens every root segment and
leaf relative to retained native handles with no-reparse flags, validates the
final handle path and file identity, relies on Windows share modes for the
exclusive mutation lease, and flushes the containing directory after namespace
changes.

Linux/WSL now has a separate production backend instead of failing as an
unsupported platform. The Linux backend pins the root with an opened directory
file descriptor, opens leaves with `openat` plus `O_NOFOLLOW` and `O_CLOEXEC`,
validates regular files by stable `device+inode` identity, uses advisory
`flock` where the store requires an exclusive mutation lease, publishes with
collision-denying `renameat2(RENAME_NOREPLACE)`, deletes with `unlinkat`, and
calls `fsync` on the containing directory after publication or deletion. This
support is intentionally documented as Linux/WSL support, not broad Unix
support: macOS still fails closed until it has its own audited constants,
identity structure, and atomic rename primitive.

The portable contention of the mutation lease is a separate sidecar contract,
`DesignConversionDeterministicMutationLock`, and not a renaming of the Windows
delete-share oracle. Before writing the authority, the checkpoint, the run/local-promotion
journals and the activation registry the code must obtain the common lease: Windows
classifies only share/lock violations `32/33`, Linux/WSL counts as
contention only the error errno `11` received inside the narrow acquire path
of this sidecar: either when the .NET layer opens the file or at our
`flock(LOCK_EX|LOCK_NB)`. Any other `IOException`, including a raw errno `11`
outside the acquire path, stays an ordinary storage failure and is not retried.
A cancellation while waiting for the lease ends before the publication boundary: the old
bytes, journals and caches stay as they were, and a repeat after the lease is released
performs exactly one mutation.

The same file is the only low-level POSIX authority for Design-to-Code runtime
checkpoint publication: Linux advisory publication locks, physical directory
identity, symbolic-link path screening, and no-follow regular-file snapshots
are exposed to the checkpoint bridge through this boundary rather than through
duplicate `libc` declarations. That keeps ownership and failure classification
in one audited place; the bridge still performs fresh-load, route validation,
rollback, and Windows-native publication through its existing path.

The service storage of candidate material uses the same boundary instead of the former
Linux/WSL check "by file name". The protected object is the secret envelope
that binds the candidate material to the local journal of powers. If a
process can substitute the root of the service folder, replace the prepared file
by a symbolic link, add a hard link or put a foreign ready file
under the expected name, the later acceptance will read foreign evidence under a
trusted name. After a rename or a substitution a string path no longer
proves ownership, therefore Linux keeps the root of the service
storage, `stage` and `committed` open, performs operations relative to these folders
with `O_NOFOLLOW`, requires owner-only rights and an ordinary file with one
link, publishes the prepared envelope into `committed` through a cross-folder
rename without overwriting or, on a v9fs mount of a Windows drive, through
`linkat` + `unlinkat` between the held folders. A probe on `/mnt/c` showed:
`renameat2(RENAME_NOREPLACE)` returns `EINVAL`, while `linkat` creates a link
relative to the held root, gives `EEXIST` when the name is taken, leaves
the ready file with one link after the original name is removed, and both folders
can be flushed to disk. If WSL works with a Windows drive through v9fs, the rights and
the numeric POSIX owner are not passed off as proof of privacy: what stays there is
opening without following links, the file identity and the hard link counter, while
the "owner only" rights are applied only on the file systems where they
really are Linux ownership. Windows keeps its former route
`SecureLocalFileBoundary` with ACL, a ban on `reparse` transitions and a check of
the identity of the open descriptor; the Linux route adds portable
evidence and does not weaken the Windows evidence. The remaining debt is explicitly
limited: the native layout Linux/WSL x64 is supported, while macOS, Linux arm64 and
unknown platforms fail closed until they have their own constants and rules of
file identity.

For Design-to-Code DPO checkpoint publication, the step reservation has two
explicit platform contracts. Windows keeps its create-new handle, byte-range
lock, and delete-on-close behavior. Linux/WSL x64 instead uses a persistent,
deterministically named service lock file: the trusted checkpoint parent is
opened with `O_DIRECTORY`, `O_NOFOLLOW`, and `O_CLOEXEC`; the lock leaf is
opened without following links, validated as a regular file, and protected by
an independent `flock(LOCK_EX|LOCK_NB)` through final publication and producer
cleanup. Release only unlocks and closes that fd. An existing sidecar is normal
reuse and is never treated as an active reservation merely because its name
exists. These Linux primitives live in
`DesignConversionHandleBoundDirectory`; duplicate raw POSIX bridge declarations
are not part of the contract.

The evaluated bridge separately retains Linux file descriptors for its owned
temporary and final files. Before `unlinkat`, it reopens the file name through
the retained parent-directory descriptor and compares that directory entry with
the physical identity of the long-held file. A
replacement, symlink, hard link, or moved root is preserved and the operation
fails closed. If a legacy lease has only a path, hash, and prior identity
snapshot, Linux keeps the file as explicit cleanup debt instead of deleting by
metadata after the original handle is gone. The bridge may remove the persistent
service lock file only while removing an independently proven owned scratch
namespace; a normal checkpoint directory keeps it for reuse. These native layouts are verified only on Linux/WSL x64.
Linux arm64, macOS, and unknown operating systems fail closed rather than reuse
the x64 `stat` layout or claim equivalent support.

Checkpoint publication and promoted-parent continuation deliberately keep a
different runtime oracle on Windows and Linux. Windows `FileShare.Read`/
`FileShare.Delete` is mandatory kernel sharing: while the retained handle is
alive, direct write/delete/move attempts are expected to fail. Linux `flock` is
only advisory, so legal readers, replay-safe concurrent publishers, and test
callbacks must still be able to open the artifacts; the Linux guarantee is
instead the retained directory/file identity opened with no-follow semantics,
length plus SHA-256 readback, and already-materialized path-free snapshots for
deferred checkpoint transfer. After prepare, any retained policy/runtime
checkpoint mutation is classified as a write failure. Rollback is allowed only
through the same retained handle, then it must flush, reread the same handle,
and compare length and hash; if identity was lost or the pathname now refers to
a foreign/same-content replacement, cleanup never deletes that pathname and
leaves it as explicit reconciliation debt.

Leaf-name validation also follows the actual platform contract. Every backend
rejects empty names, embedded NUL characters, separators, and dot components.
Linux/WSL additionally enforces the Linux `NAME_MAX` boundary as 255 UTF-8
bytes. Windows keeps its native UTF-16 component rule, so a legal 86-character
Chinese name is not rejected merely because its UTF-8 representation is 258
bytes.

For the post-evaluation state store on WSL `/mnt/c` a separate same-directory
publication route matters. v9fs on a Windows drive can return `EINVAL` for
`renameat2(RENAME_NOREPLACE)`, therefore the Linux backend does not declare such an environment
unsupported at once but uses a strict fallback path through the held directory
fd: `linkat` creates the canonical name only if it is free, then the code compares
`device+inode` and link-count `2`, does `fsync` of the target folder, removes
the temp name through `unlinkat`, does `fsync` of the source folder and checks that the
canonical file has one link left. This keeps no-overwrite and durability
without claiming Windows-style protection from any foreign rename.

Recovery after a crash in this window does not restore "any `.tmp`". It
accepts only a temp name built by our writer, with the same
`device+inode`, size and valid JSON payload as the canonical state; otherwise
the store fails closed. On `/mnt/c` POSIX owner-only privacy is not claimed either:
v9fs can show `0777 uid=0`, therefore the evidence there is the held folders,
`O_NOFOLLOW`, the identity and the link count and not the owner rights. Before opening leaf
handles the inventory does a name-only preflight: it counts only state/backup names
and checks the quota before recovery, so that exceeding the limit neither opens an extra leaf
handle nor launches a cleanup.

The fresh check of this slice is honestly limited to WSL isolated evidence: the targeted
Linux UTF-8 validation passed 1 of 1, and the whole class
`DesignConversionPostEvaluationStateStoreTests` passed 122 of 122 on the current
diff. After a separate edit of the training-intake DPO pair store the final combined
WSL run through the live source-isolated after-core harness passed 11 of 11:
resolver 7 of 7, host integration 3 of 3 and the exact concurrent corpus replay 1
of 1. A green full corpus/DPO suite is not claimed here.

Training-intake DPO pair-store deliberately has a narrower WSL relocation than
the generic `FileDpoPairStore`. Generic pair-store storage still fails closed on
v9fs when the filesystem cannot prove the required owner-only lock/state
boundary. Only the DesignConversion training-intake product DB resolves its
pair-store root away from an artifact root on `/mnt/c`: if the artifact root is
on a WSL Windows-drive mount and the legacy in-artifact pair directory is empty,
`DesignConversionTrainingIntakeDpoPairStoreRootResolver` chooses a native Linux
state base, creates
`xiigen/design-conversion/training-intake-dpo-pairs/<fingerprint>`, and writes
`training-intake-dpo-pair-store-root.manifest.json` in the artifact root. The
manifest binds the artifact-root identity/fingerprint to the native pair-store
root, native directory device/inode/effective user, filesystem type, and WSL
machine/distro identity. Missing native root, changed identity, or changed
configured state source fails closed; the manifest is not itself a pair-record
journal. First-start publication writes manifest bytes to a unique temp leaf in
the same handle-bound artifact directory, flushes that file, then uses
no-replace rename plus directory flush for the final manifest name. A concurrent
resolver that loses publication accepts only exact final bytes and cleans only
its own temp leaf.

The native state base is deterministic: explicit
`DesignConversionTrainingIntakeDpoPairStoreOptions.NativeStateRootOverride`
wins, otherwise the resolver uses `XDG_STATE_HOME`, then `$HOME/.local/state`.
Production never defaults this store to `/tmp`; `/tmp` is only acceptable when a
test process explicitly passes it as the native state root. A non-empty legacy
pair directory under the artifact root is treated as split-brain/migration debt
and fails closed before any native store is selected. The native root is rejected
on `9p`, `drvfs`, and `v9fs` mountinfo entries even when they use a nonstandard
mountpoint. During first-start races the resolver reopens the artifact-root
manifest and accepts only exact bytes for the same binding. Windows and normal
Linux artifact roots keep the old in-artifact root, so their storage contract is
unchanged.

### Scoped deterministic initialization for DPO base models

`00.TensorCore/Init/Initializers` keeps the legacy process-wide random generator
for existing unscoped callers, but it also exposes
`Initializers.UseDeterministicSeed(ulong)`. The scope is bound to the current
logical execution context, supports nested `using` blocks, and restores the
previous seed context on dispose. It does not expose a mutable `Random` instance
and does not reset the process-wide fallback generator.

DesignConversion DPO base-provider tests use this scoped seed while constructing
the policy, reference and fresh-load `LlmModel` objects. That makes the initial
base checkpoint a function of the published root seed and model config, not of
which neighbouring test happened to construct a transformer first. The local
promotion gate still uses the real evaluated DPO held-out score; if that score
falls below the configured threshold, readiness remains false.

### DesignConversion DPO pair admission boundary

DesignConversion training rows now carry pair-side author kinds on the live
`DesignConversionDpoTrainingRecord`/stored-example surface and preserve those
fields through content capture. The bridge does not infer legal authorship from
score: independent teacher preference maps generated side to `OpenTeacher` and
incumbent side to `LocalModel`, while an incumbent-preferred receipt reverses
chosen/rejected but keeps the same source identities. Exact
`DeterministicNoExternalTeacher` provenance remains the only way to mint a
`DeterministicGenerator`/`DeterministicGenerator` admission.

`DesignConversionDpoPolicyCheckpointBridge` creates `DpoBatch.Admission` only for
standalone/evaluated training inputs and binds it to raw
`Prompt`/`Chosen`/`Rejected`, not to token ids or post-tokenization tensors.
Candidate-only teacher authoring is still quarantine/no-train-authority until an
independent preference receipt exists. Held-out packing and runtime inference
intentionally keep `DpoBatch.Admission = null`, because they are evaluation or
serving paths, not trainer-entry authorization.

### Local Qwen as an independent DesignConversion judge

`DesignConversionLocalIndependentPreferenceEvaluator` now asks the pinned local
Qwen/Ollama model to compare the rendered HTML and CSS of the generated and
incumbent candidates. The prompt lists the only two allowed labels,
`generated` and `incumbent`, separately from the instruction and tells the model
to choose the better content. It does not contain a copyable pseudo-answer.
The response parser still accepts only the canonical five-field JSON schema,
the exact request and candidate identities, and one of those two labels.
Missing, timed-out, malformed, extra-field or identity-mismatched output creates
neither a preference receipt nor a training pair. A valid receipt is consumed
once; there is no fallback to a deterministic metadata comparison.

The evaluation-only inference profile is intentionally different from teacher
authoring: explicit JSON output, `think=false`, `num_ctx=8192`,
`temperature=0`, `seed=0`, `num_predict=256` and a 120-second request deadline.
Its canonical configuration fingerprint is
`00be8f07e2f5d5d6e4a8c3a389a643dbcd4a1b37af4112432c9872ffd137b1cc`;
the output-affecting options and the separate deadline are bound into that
fingerprint. The authoring profile keeps its previous byte-exact request,
30-second deadline and fingerprint
`b6b088d7fbee1bece702df1448e309b8a88335178a5bc84b2376bd68699453bf`.
`DeterministicDesignConversionComparisonProvider` and other metadata-only
comparators remain useful preflight evidence, but they are not independent
quality judges and cannot mint this receipt.

Capability/Logical DPO now closes the remaining product bridge. The
Capability trainer marks current and sealed replay rows as
`DeterministicGenerator`/`DeterministicGenerator`, while the raw replay-mixer
compatibility overload deliberately remains authorless and cannot enter
training admission. `DesignConversionDpoTrainingHandoff` copies directed
author kinds into the same `LogicalDpoTrainingUnit` bridge without reinference.

Prompt 10 status after capability-pair admission remains human-scoped, not a
full-suite claim: product bridges with pair admission are `5/5`. The low-level
trainer now adds the final fail-closed door on all three mutating entrances:
`Step`, `StepMany`, and `StepVector` require a non-paid
`DpoTrainerPairAdmission` before the server mutation permit, optimizer/RNG
mutation, or artifact publication. `EvaluateMany` stays read-only and does not
require admission.

### DesignConversion DPO checkpoint mutation admission boundary

Promoted-parent continuation now carries a live, internal
`DesignConversionDpoCheckpointMutationAdmission` in memory. The admission is
minted only after the retained parent artifacts have been reread, current
source/policy contracts have passed the existing current-only validators, and
the policy checkpoint bytes match the contract SHA-256, byte length and leaf
file identity. It binds that checkpoint identity, artifact-set identity,
policy-contract schema, training-context schema version, legal-teacher
commitment fingerprint, base checkpoint SHA and current source/training
manifest SHA. The same already-verified checkpoint snapshot bytes are cloned
into two strictly scoped one-shot sources: a hidden bridge-proof source for
expected-state construction, and the existing provider-transfer source for the
built-in checkpoint-backed provider.

The admission is not a second DPO pair authority and is not a persisted sidecar:
read-only import, load, evaluation and export can still inspect legacy or
unattested checkpoints. Mutating continuation cannot. The continuation provider
fails closed before opening tokenizer/checkpoint sources when admission is
missing, legacy/unattested or mismatched. The bridge owns the mutable-base
proof: before provider model-set acquisition it recomputes the checkpoint
SHA/length from the admitted bytes, opens only the hidden bridge-proof source,
loads bridge-owned policy/reference/fresh-load models from that exact
checkpoint, and stores only an internal expected model-set state fingerprint.
Provider acquisition is a non-authoritative load/read of an untrusted
candidate, not a server-owned mutation boundary. After provider model-set
acquisition, the bridge compares the actual returned policy/reference/fresh-load
weights against that fingerprint; only after that comparison succeeds may the
first server-owned mutation permit be acquired (`policy_provider_result`), and
only then may LoRA/trainer step or artifact publication proceed. Providers never
supply checkpoint mutation authority on the returned model set, and the proof is
not a public bearer token that can be copied with a record `with`; a custom
provider that returns public-contract-compatible but foreign weights is
quarantined with the typed mismatch error before any mutation permit is issued.
A hand-written JSON file cannot grant mutation authority.
The typed prepared evaluated overload follows the same ordering: its prepared
capture step is immutable clone/revalidation bookkeeping and never acquires a
server-owned mutation permit before provider actual-state validation.

Re-attestation/rebuild remains a controlled verifier operation. It must bind
the exact checkpoint SHA-256, byte length and file identity to the validated
current source/policy contracts, source/training manifest SHA and legal-teacher
commitment fingerprint. If an older checkpoint has no current source/training
manifest evidence, it remains readable but quarantined from mutation until a
trusted rebuild or re-attestation supplies that input.

The fresh evidence boundary as of 2026-08-25 stays narrow. WSL Ubuntu 24.04 on
net9 passed the final combined run 11 of 11 with a native state root under
`/tmp/pair-store-final-xdg.6PFkPB`; the native directories were `0700`, the files
lock/ledger/consumption were `0600`, and the temporary state root was removed after the check.
The Windows after-core launch was not blocked by App Control: of 11 discovered
rows 4 were executed, 3 passed, 1 failed, the exact concurrent corpus replay, and 7 WSL-only
tests were skipped by platform. This Windows failure is classified as
an unresolved old concurrency debt and not as a proven breakage of the WSL
pair-store relocation. The wider WSL regression harness over five families
gave 142 passed of 155 executed; three selected failures were reproduced on the base
control commit (`4aecdeabc2ab660b3905a03374a72ea68b84b17d`), therefore there is no
full pair-store-family green claim here.

The local-promotion journal has one extra Windows-only custody check: NTFS
alternate data streams. Windows rejects a journal member when the canonical
`::$DATA` stream is not the only stream attached to the file. Linux/WSL does not
call the Windows `kernel32.dll` inspection path, because NTFS alternate streams
are not the Linux filesystem surface being defended there; after the
no-follow regular-file, stable `device+inode`, and link-count checks pass,
the Linux journal continues instead of failing as a Windows DLL load error.

The publication race guarantee is intentionally different per platform. Windows
keeps the old destination open with sharing that blocks external rename/delete
until publication has either moved it to backup or failed. Linux advisory locks
cannot stop an uncooperative `rename`, so Linux preserves the verified old
destination in the canonical `.publication-backup` file before exposing the
race window. If another process then creates or renames a foreign file onto the
destination name, publication fails with a trust-boundary collision error,
keeps the foreign file untouched, removes its own temp, and leaves the old
state in backup for manual reconciliation. A backup that is found only after a
restart is not treated as trustworthy authority by its filename alone: the
store fails closed with a human reconciliation message and preserves every
destination and backup file instead of promoting the backup automatically.
During a normal successful publication, the still-open, identity-checked backup
may be deleted only after the new destination and the containing directory have
been durably flushed.

### Private persistence for dynamic graph composition state

The local dynamic graph composition server writes checkpoints only into a
managed private directory tree. Before `DynamicGraphCompositionSessionPersistence`
opens that tree, `DynamicGraphCompositionFileSystemPolicy` normalizes the path,
keeps the readiness file outside the state directory, creates missing parents,
and then verifies that the final directory is private.

On Windows, the privacy check accepts only the current account, LocalSystem, and
built-in administrators. A directory that inherited broad access for groups such
as Users, Authenticated Users, or Everyone is rejected before any checkpoint is
written. On Unix-like runners, the directory must be owner-only. This fail-closed
rule protects the selected-target evidence handle: the checkpoint may keep the
minimal proof needed to restore a composition session, but it must not be stored
under a location that other local principals can read or rewrite by default.

The production round-trip test for the selected-target evidence handle therefore
creates a private root explicitly before constructing the persistence service.
That fixture setup does not relax production security. It removes dependence on
the developer machine's default profile-directory permissions, then lets the
production policy prove the real invariant: broad inherited access stays
rejected, while an owner-only directory can persist and restore a sanitized
checkpoint without writing the sensitive capture payload back to disk.

---

## 1. Subproject Dependency Graph

```mermaid
graph TD
    Core["00.Core<br/>ILogicalUnit · ILogicalFlow · ILogicalOrchestrator<br/>ILearningMachine · OperationResult&lt;T&gt;"]
    TensorCore["00.TensorCore<br/>Tensor ops · SIMD · autograd"]
    Tokenizer["01.Tokenizer<br/>BPE tokenizer"]
    TransformerModel["03.TransformerModel<br/>Attention blocks · LlmModel"]
    Embeddings["05.Embeddings<br/>EmbeddingLayer"]
    LoRA["10.LoRA<br/>LoraApplicator"]
    DPO["11.DPO<br/>DpoTrainer"]
    AgentInfra["21.AgentInfrastructure<br/>AgentLoop · FileChangeApplier · ISessionStorage"]
    AgentAlgo["22.AgentAlgorithms<br/>AgentOrchestrator · DependencyGraph · KnnSkillFilter"]
    SemanticCompiler["29.SemanticCompiler<br/>Full E01-E27 pipeline"]
    OrchestratorModel["15.OrchestratorModel<br/>OrchestratorFacade · QualityOrchestrator<br/>ProjectWikiOrchestrationFlow"]
    ContinuousLearning["14.ContinuousLearning<br/>IncrementalTrainer · FeedbackRouter"]
    SearchEngine["12.SearchEngine<br/>BM25 evidence search"]
    GraphRag["08.GraphRag<br/>HybridRetriever semantic context"]
    ProjectWikiDomain["42.ProjectWikiDomain<br/>Code trace / documentation graph / project wiki<br/>Bootstrap ILogicalUnit wrappers<br/>OrchestrationPlanMachine · PromptFlowGroundingModel"]
    TranslationDomain["27.TranslationDomain<br/>RU↔EN · HE↔EN translation training<br/>TranslationMachine · ILearningMachine&lt;TranslationDomain&gt;<br/>asset lifecycle"]
    SmartSkillsDomain["43.SmartSkillsDomain<br/>SkillSelectionMachine · 11 semantic units<br/>XiigenExtensionRequest/Response API boundary"]
    ExperimentsV2["35.ExperimentsV2<br/>E01-E50 runner"]

    TensorCore --> TransformerModel
    Tokenizer --> TransformerModel
    TransformerModel --> LoRA
    TransformerModel --> DPO
    LoRA --> ContinuousLearning
    DPO --> ContinuousLearning
    Core --> AgentInfra
    Core --> OrchestratorModel
    Core --> ProjectWikiDomain
    Core --> TranslationDomain
    DPO --> TranslationDomain
    AgentInfra --> AgentAlgo
    AgentInfra --> SemanticCompiler
    AgentInfra --> OrchestratorModel
    AgentInfra --> ContinuousLearning
    AgentAlgo --> OrchestratorModel
    SemanticCompiler --> OrchestratorModel
    SemanticCompiler --> ContinuousLearning
    SearchEngine --> ProjectWikiDomain
    GraphRag --> ProjectWikiDomain
    ProjectWikiDomain --> OrchestratorModel
    Core --> SmartSkillsDomain
    SmartSkillsDomain --> ProjectWikiDomain
    SmartSkillsDomain --> OrchestratorModel
```

---

## 2. Agent Pipeline Data Flow (15.OrchestratorModel)

Accepts a user task string; returns a quality-checked, merged result string.

```mermaid
flowchart LR
    Task["User Task<br/>(string)"]
    SC["StopSignalDetector<br/>29.StopSignalDetector<br/>≤4 words → DONE"]
    EC["EpisodeClassifier<br/>29.RouteClassifier<br/>→ Domain (BUG/PLAN/ARCH/REFACTOR/CODE_Q)"]
    ED["EpisodeDecomposer<br/>22.ComplexTaskDecomposer<br/>→ SubTask[]"]
    DG["DependencyGraph<br/>22.DependencyGraph<br/>→ sorted levels"]
    AL["AgentLauncher<br/>22.AgentOrchestrator<br/>→ string[] results"]
    RM["ResultMerger<br/>ITemplateBeautifier<br/>→ merged string"]
    QO["QualityOrchestrator<br/>16-check pattern<br/>→ pass / RETRY"]
    Out["OperationResult&lt;string&gt;<br/>(final answer)"]

    Task --> SC
    SC -->|"not stop"| EC
    EC --> ED
    ED --> DG
    DG --> AL
    AL --> RM
    RM --> QO
    QO -->|"pass"| Out
    QO -->|"fail → retry ≤3"| AL
```

Key interfaces used at each step:

| Step | Interface | Source project |
|---|---|---|
| StopSignalDetector | `IStopSignalDetector` (Core/Interfaces.cs) | 15.OrchestratorModel |
| EpisodeClassifier | `IRouteClassifier29` | 29.SemanticCompiler |
| EpisodeDecomposer | `ITaskDecomposer` | 22.AgentAlgorithms |
| DependencyGraph | `DependencyGraph` (class, reused) | 22.AgentAlgorithms |
| AgentLauncher | `IAgentMessageBus` | 22.AgentAlgorithms |
| ResultMerger | `ITemplateBeautifier` | 15.OrchestratorModel Fabric |
| QualityOrchestrator | (internal) | 15.OrchestratorModel |

---

## 3. Continuous Learning Pipeline Data Flow (14.ContinuousLearning)

This layer is responsible for the path "permitted training data → changed state of the model → saved result". It is important to keep three different things apart: DPO pairs first live as a saved set with a checked passport in the repository; `IncrementalTrainer` already has a real common LoRA/DPO path through `StableDpoTrainingExecutor` and `11.DPO:DpoTrainer`; the current command for continuing orchestration for now updates the memory of nearest examples and the route choice weights in `OrchestrationPlanMachine` and not the neural weights of the common trainer.

```mermaid
flowchart LR
    Root["Project root"]
    PI["Project indexer<br/>reads code and prepares a training example"]
    Cache["Cache of training examples by domain<br/>stores JSON on disk"]
    FR["Feedback router<br/>prepares DPO pairs with weights"]
    IT["IncrementalTrainer<br/>LoRA and admitted DPO through DpoTrainer"]
    DMR["Registry of domain adapters<br/>saves ModelAdapter"]
    Out["Launch of the training circuit<br/>returns the saved adapters"]

    Root --> PI
    PI --> Cache
    Cache --> IT
    FR --> IT
    IT --> DMR
    DMR --> Out
```

Delegation rules: this layer connects ready components and does not rewrite them.

| Concern | Delegated to | Rule |
|---|---|---|
| Determining the language and the route | `ISemanticCompiler29` from project 29 | The principle of delegation |
| The gradient update of LoRA | `LoraApplicator` from 10.LoRA | The rule of delegating training |
| Training on DPO preferences | `DpoTrainer` from 11.DPO | The rule of delegating training |
| The formula of the maximum weight | `D-09: total/(domains×rare)` | The recorded decision `D-09` |

### Frozen reference corpus foundation

`14.ContinuousLearning/Core/FrozenReferenceCorpus.cs` holds the foundation for
frozen reference corpora and for the machine calibration of the rules that match
"student answer — reference". `14.ContinuousLearning/Training/RepositoryOwnedReferenceCorpusManifest.cs`
closes the next storage slice: a caller-supplied `FrozenReferenceCorpus`
is sealed into a repository-owned directory and after a restart is strictly
restored from the same Git-visible bytes.

One `FrozenReferenceEntry` stores six mandatory meanings: the input of the subject
owner, the answer of a closed paid model as the reference, a separate
`PaidReferenceProvenance`, `DomainTag`, `SubjectId`, the side of the split
train/held-out and the fingerprint of the source entity. `PaidReferenceProvenance`
is intentionally not a `TrainingTeacherProvenance`: it proves a closed paid
reference, the UTC time of receiving the reference, the hash of the reference text and two bans:
a paid reference never becomes a training example and never becomes
the chosen/rejected side of DPO. Therefore paid bytes can be an instrument of measurement
but not a source of gradient.

`FrozenReferenceCorpus.Build` accepts the name, the version, the caller-supplied UTC time of
freezing and the entries. Version and `FrozenAtUtc` are part of the canonical SHA-256, therefore
the next freezing gets a new identity even with the same logical entries.
The corpus admits exactly one `DomainTag` and one `SubjectId`, deterministically
sorts the entries by id, publishes count/list/hash and rejects, failing closed,
duplicate entry ids, unsafe identities, noncanonical hashes and a source entity
that got into both train and held-out. The split is checked before the
hash is published, so that a leak could not become a "valid immutable corpus".

`ReferenceMatchingRuleIdentity` stores the machine identity of the rule and a human
description of the instrument. `ReferenceMatchingCalibrationInput` requires two explicit sets:
known-positive pairs for the false miss and known-negative pairs for the false hit.
Every `ReferenceMatchingCalibrationPair` carries `ReferenceEntryId`; when a
calibration is created, this id is looked up in the corpus, and the hash of the normalized `ReferenceAnswer`
is compared with the exact paid-reference hash of this entry. This way arbitrary pairs
cannot be signed with the hash of another corpus. The calibration result stores the
false-miss count/rate and the false-hit count/rate separately; the canonical `ResultSha256`
v2 binds the numbers to `CorpusSha256`, the rule identity/version, the calibration-set
hash and the full ordered membership list of `known_positive`/`known_negative`
PairId and not only to the denominator counts.

`14.ContinuousLearning/Core/DpoPairReferencePreferenceMatchingRule.cs`
closes the next generic measurement step: given one existing
`ContinuousLearning.DpoPair`, its `DpoTrainerPairAdmission`, one concrete
`FrozenReferenceEntry`, subject id, existing subject matcher identity and
existing `ReferenceMatchingRulePredicate`, it checks whether the DPO chosen side
matches the frozen paid reference while the rejected side does not. It does not
copy subject matchers, invent caller scores, compute distances, call a model, or
write DPO rows. Binding is non-circular: the pair domain, rule identity domain,
frozen entry domain, caller subject id, frozen entry subject id and normalized
owner input must agree, while `FrozenReferenceEntry.EntryId` is only an input
identity for the concrete reference entry and is not stored in either DPO side.
The paid reference answer remains the predicate reference argument; its
normalized hash must not equal either chosen or rejected content, so copying the
paid answer into a DPO side fails closed before the subject predicate runs.
The result records the exact `DpoTrainerPairAdmission.ContentFingerprintSha256`
and includes it as `admission_content_fingerprint_sha256` in the canonical
`ResultSha256`, so two accepted pairs against the same frozen reference and rule
still produce different result hashes when their admitted Prompt/Chosen/Rejected
bytes differ. The raw prompt, chosen answer, rejected answer and paid reference
answer are not stored in the result.

The preference status is intentionally four-way: accepted only for
`chosen=true/rejected=false`; both-match tie, neither-match and rejected-only
all remain rejected with distinct statuses. Authorship is read from the actual
DPO admission and rich pair side authorship: `PaidExternalModel` is rejected on
either side, unsupported/missing authorship is rejected, and the admission
fingerprint must bind to the exact Prompt/Chosen/Rejected bytes. Nonfatal
subject-predicate exceptions return a typed failure like the generic calibration
evaluator; cancellation is not swallowed, matching the existing snapshot
exception policy. This is still a code-level measuring instrument, not a paid
corpus, production DPO generation path, checkpoint, training run, model update,
or quality claim.

`27.TranslationDomain/LanguageTranslateReferenceMatchingRule.cs` is the first
subject adapter on top of this generic contract. It declares a stable
`ReferenceMatchingRuleIdentity` only for the domain `language-translate`, includes
in the identity of the scorer `NormalizationProfile`, `MetricProfile` and the explicitly named
threshold/policy, while the outer predicate keeps the common order
`candidateAnswer, referenceAnswer`. Inside the boundary the adapter calls
`LanguageTranslateHeldOutScorer.ScoreOne(referenceAnswer, candidateAnswer)`;
invalid Unicode, oversized input and a scorer failure give a fail-closed `false`, while
`EvaluateCalibration` delegates the computations to the common
`ReferenceMatchingRuleCalibrationEvaluator` instead of copying the evaluator.
The adapter stays an instrument of frozen-reference calibration, not a universal
rule for other domains, not a teacher, not a training path and not DPO.

`44.DesignConversionDomain/DesignConversionReferenceMatchingRule.cs` adds a
design-to-code adapter for the same generic contract. The payload stays typed
canonical JSON (`domain_tag`, `subject_id`, `pattern_id`, `role`, `visual_axis`,
`markup_axis`), where `PatternId` is pinned as `design-to-code`, and the roles
are asymmetric: `student_candidate` is compared with `paid_reference`. The raw JSON
matcher checks only the full upstream-admitted payload contract; by itself it does not
prove that arbitrary JSON was created by the server. The caller must serialize
the canonicalized output of the trust-boundary layer. It is not enough to get a match from two
independent high-score payloads: the candidate visual comparison must refer
to the same frozen expected image id and SHA-256 as the paid reference, and
`markup_axis.expected_markup_fingerprint` must match the frozen reference.
In this slice the admitted policy is intentionally local-PNG-only: the evidence refs must
repeat the live `ServerOwnedLocalPngComparisonProvider` field-bound refs
`local-png-comparison:{ComparisonRequestId}`,
`expected-sha256:{ExpectedImageSha256}`,
`rendered-sha256:{ActualImageSha256}` and `diff-sha256:{DiffImageSha256}`, plus
ProviderKind, Boundary and the canonicalized marker. An external visual-AI receipt is not
admitted by this rule version without a separate exact receipt-field validation.
Fixture/tests for this adapter use only in-memory fake paid
provenance; they do not create a production paid corpus, DPO rows, weights,
a checkpoint or training authority.

`26.TrainableRouter/Training/OrchestrationReferenceMatchingRule.cs` adds a
frozen-reference adapter for decomposing a programming task into orchestration steps.
This is a code-level measurement adapter and not a new authority for the runtime planner:
`OrchestrationAcceptanceGateEvaluator` stays a separate self-referential gate
and is not promoted, because it passes `ExpectedSteps` back to the keyword planner and
does not compare the actual decomposition with an independent frozen reference. The new
payload is strict canonical JSON with the schema
`xiigen.orchestration-reference-decomposition.v1`, domain
`programming-task-orchestration`, subject
`orchestration-task-decomposition`, the pattern `ilearning-orchestrator` and the roles
`student_candidate` → `paid_reference`. The binding intentionally does not use
`FrozenReferenceEntry.EntryId`, because the entry id hashes the answer itself; instead
of it both sides must match on the non-circular `reference_case_id`,
`scenario_id` and the canonical `source_entity_fingerprint`.

The matcher counts only the structure candidate/reference: exact step-id coverage,
exact ordered step sequence, exact DAG dependency edge set, exact phase-tag set
and exact step-to-phase assignment. Dependency edges and phase tag sets
are normalized as sets, while the ordered step sequence keeps the ordinal order.
Every dependency edge must go topologically forward, from a smaller step
order to a larger one; the cycle check is performed explicitly and before the forward-order check, so that a
cyclic payload fails closed with a stable cycle code and a single backward edge with
a stable order-invalid code. Step descriptions stay audit prose and are not
an authority. Malformed/unknown fields, unsafe ids,
duplicate/noncontiguous orders, bad dependency endpoints, self-edges, cycles,
backward edges, a role swap, a wrong envelope or arbitrary self-score fields fail
closed. This slice does not create a production paid corpus, persisted calibration
numbers, DPO rows, model weights, checkpoints or a training-quality claim.

`42.ProjectWikiDomain/ProjectWikiReferenceEvidencePayload.cs` and three separate
ProjectWiki adapters close the code-documentation subjects inside the common domain
`project-local-wiki`: C# lives in
`42.ProjectWikiDomain/ProjectWikiCodeDocumentationReferenceMatchingRule.cs`
with the subject `code-documentation-csharp`, Angular lives in
`42.ProjectWikiDomain/ProjectWikiAngularCodeDocumentationReferenceMatchingRule.cs`
with the subject `code-documentation-angular`, SQL lives in
`42.ProjectWikiDomain/ProjectWikiSqlCodeDocumentationReferenceMatchingRule.cs`
with the subject `code-documentation-sql`. The payload has the typed/versioned JSON form
`schema`, `subject_id`, `answer`, `evidence_ids`: the subject is in the canonical
payload and is not derived from prose, a file extension, an SQL-looking `procedure:`
label or the prefix of an evidence id. This is needed because C#, Angular and SQL live
under one generic domain `project-local-wiki`, and one DomainTag does not separate
the subject reference corpora. The answer is normalized as bounded frozen-reference
content, the evidence ids are normalized to NFC and sorted `StringComparer.Ordinal`,
while duplicate/unsafe/oversized ids, an unsafe subject and a malformed payload give
a fail-closed refusal. The matching rules compare only the exact set of evidence ids
inside their typed subject and not the similarity of prose. Therefore two answers with a different
text but the same evidence ids and the same subject match, while a missing/extra id
or a C#/Angular/SQL subject mismatch does not match.

It is important not to mix this instrument with the existing
`ProjectWikiAnswerComposerTrainingRunner.ExactEvidenceAccuracy`: the historical
metric of the runner now checks subset coverage of the required ids inside the student's
answer, therefore extra ids can pass that gate. The new frozen-reference
adapter is stricter: it requires exact set equality against the paid-reference payload.
This slice does not create a production paid-reference corpus, does not publish calibration
numbers, does not call teacher/model and does not launch DPO/training. The SQL adapter
stays the same kind of frozen-reference instrument: it accepts only its own typed
subject and exact evidence ids and not SQL-looking text.

`RepositoryOwnedReferenceCorpusManifestSealer` writes `corpus.json` first and
`manifest.json` last into the already existing address
`training-data/reference-corpora/<domain>/<subject>/<version>/`. Manifest
binds schema/context, domain, subject, corpus version/name, UTC freeze time,
entry count, `CorpusSha256`, repository-relative directory, payload path,
payload byte length, payload SHA-256, manifest path and manifest self-hash.
A repeat with the same address and the same bytes is idempotent; another corpus under the same
version returns a conflict and does not overwrite the bytes already published.

The strict opener first checks the canonical repository-owned address and the public
clone-custody preparation for `training-data/reference-corpora`, then reads the
bounded stable `manifest.json`, checks the exact JSON shape, the manifest self-hash,
repository-relative payload path, strict descendant relationship, absence of
reparse/symlink-like segments, payload byte length/hash, payload header and
the reconstructed `FrozenReferenceCorpus` identity. A substitution of the payload, the manifest
content, the payload path, domain/subject/version or missing bytes close
the path with a refusal: the opener does not call model/teacher, does not regenerate the corpus and does not
accept a caller-provided fallback.

When restoring the paid-reference flags the JSON fields are not trusted: the opener
recreates `PaidReferenceProvenance` and `FrozenReferenceEntry` through the public
factories, therefore a closed paid reference stays only a reference for measurement and does not
become a train input or the chosen/rejected side of DPO.

`RepositoryOwnedReferenceMatchingCalibrationManifestSealer` adds the next
durable layer for already-computed calibration numbers. The address is built only
through `RepositoryOwnedTrainingArtifactLayout.CreateReferenceMatchingCalibrationAddress`
and has the form
`training-data/reference-corpora/<domain>/<subject>/<corpusVersion>/calibrations/<ruleId>/<ruleIdentitySha256Hex>/<calibrationSetSha256Hex>/manifest.json`.
Before persist and open the sealer opens the linked frozen corpus anew through
`RepositoryOwnedReferenceCorpusManifestSealer.OpenSealed`; caller-provided corpus
a hash or the presence of a file are not an authority. The manifest stores only the
schema/version/context, canonical repo-relative address, linked corpus manifest
path/hash, domain/subject/corpus version, corpus SHA/count, rule domain/id/version,
human-readable rule identity description and identity SHA, calibration-set SHA,
known positive/negative counts and IDs,
false-miss count/rate/IDs, the false-hit count/rate/IDs, the evaluator `ResultSha256` and
manifest self-hash. Raw paid reference answers, raw candidate answers, DPO sides,
weights and checkpoints are not serialized. Same exact bytes at the same address
are idempotent; different valid numbers at the same address return conflict; any
missing/tampered linked corpus, self-hash, count/rate/id/result relationship or
unsafe address fails closed. `ResultSha256` uses the membership-bound v2
canonical form, including ordered known-positive and known-negative PairId
arrays before false-miss/false-hit IDs. The stored rule description is also
canonical: open reconstructs `ReferenceMatchingRuleIdentity` from the manifest
fields and exact-compares the normalized description, domain, rule id, version
and identity SHA.

`EvaluatePersistAndSeal` is the live one-call entrypoint for domain workers that
already have a calibration input and a domain rule predicate. It evaluates the
rule, derives the repository-owned calibration address from the sealed corpus
domain/version, the explicit subject slug, the rule id/identity hash and the
calibration-set hash, then persists the manifest through the same strict sealer.
It validates that address and reopens the linked sealed corpus before the
predicate runs, so a wrong repo, wrong subject or missing corpus cannot execute
domain code and cannot create a calibration tree. This keeps future domain
slices from quietly counting calibration numbers in memory and forgetting to
publish the reusable manifest beside the corpus.

What remains for the next slices: bringing in real paid-reference answers after
they are obtained with permission, production frozen-reference corpora, production
calibration manifests for real domain datasets and the other domain-specific
matching rules with their own calibration next to every rule. The current
translation adapter has been checked only on small synthetic/fake unit fixtures; it
does not create a real paid corpus, does not launch Qwen/Ollama, the teacher or model
inference, does not generate DPO pairs, does not train a model and does not change the checkpoint
storage. A new version of the corpus must be added as a new `<corpusVersion>`
directory instead of overwriting the old version.

### Semantic-compiler cache ownership inside Continuous Learning

The canonical semantic-compiler cache has two deliberately separate ownership
lifetimes:

- The parent owner is `ServerOwnedContinuousLearningFileAccess`. It keeps the
  admitted mutation roots exclusive until the caller disposes that parent owner.
  A second parent owner is rejected while the first one is alive, with the stable
  mutation-domain-owned exception.
- The child cache authority is `ServerOwnedContinuousLearningCacheRootCapability`.
  It is one-shot and owns only the `.semantic-compiler.owner.lock` handle for
  the compiler cache root.
- `CanonicalSemanticCompilerCache.Open` owns the child cache authority during
  recovery. If recovery rejects a corrupt on-disk image, `Open` closes the child
  cache lock immediately and seals the failed cache object, but it does not
  dispose the broader parent owner that the caller acquired.
- Tests prove this boundary by checking both sides: a failed open closes the
  child handle while the parent owner can still validate its retained cache leaf;
  a new parent owner is allowed only after the previous parent owner and cache
  have both ended.

POSIX support for the Continuous Learning child capabilities is intentionally
narrower than the Windows handle contract. Cache, registry, and adapter leaves
are opened relative to retained directory file descriptors with no-follow flags
and are validated by regular-file identity, owner, permissions, size, and link
count. Linux still has no hostile-proof “unlink this opened inode” or “rename
this opened source inode if destination is free” primitive for these leaves:
name-based namespace calls can select a replacement name after validation.
Therefore exact physical delete and source-name replace on POSIX validate the
opened fd and then fail closed with
`CONTINUOUS_LEARNING_POSIX_EXACT_NAMESPACE_MUTATION_UNSUPPORTED` before any
namespace mutation. Adapter publication keeps the portable create-only subset:
it creates the final leaf with no-replace/no-follow open and treats the receipt
as trusted only after serializer completion, file flush, hash/readback,
identity recheck, and root directory fsync. POSIX `ELOOP` from `O_NOFOLLOW` is
an unsafe path-identity failure, not an empty inventory entry.

### Retained incremental-training factory ownership

The retained incremental-training factory uses the same parent/child ownership
shape as the semantic-compiler cache. The parent owner is
`ServerOwnedContinuousLearningFileAccess`: it keeps the admitted mutation roots
exclusive until the caller disposes that parent owner. The factory does not own
that parent lease. It only consumes two one-shot child capabilities from it:
`RegistryRoot` for the retained registry and `AdapterRoot` for exact adapter
artifact reads.

That split is intentional. While a parent lease is alive, a second parent lease
must be rejected before it reaches the factory, because two broad retained
owners would make mutation admission ambiguous. If factory binding fails after
it has acquired `RegistryRoot` but before a complete factory exists, the partial
registry child is disposed in the bind cleanup. If failure happens before
`AdapterRoot` acquisition, that adapter child is not consumed. After successful
binding, factory disposal closes both child capabilities; the parent lease still
belongs to the caller and must be disposed separately before a new parent owner
can be admitted.

### Readiness reason after retained-file trust loss

Continuous Learning treats startup materialization failure and later retained
file trust loss as two different fail-closed reasons. A materialization failure
means the server could not build the inactive model artifacts from the admitted
files. A later retained-file trust loss means the already held filesystem
objects no longer match the retained identity, so the operator must see that
the files themselves are no longer trusted. The server remains not ready in
both cases, but the later trust-loss reason becomes the current readiness
reason because it is more actionable and prevents stale materialization status
from hiding a filesystem identity problem.

---

## 4. Project Wiki Documentation Flow (42.ProjectWikiDomain)

Turns a user request to document a .NET project into an in-memory code trace, documentation graph, negative DPO candidates, evidence index, and project-local wiki answer layer. Persisted `.xiigen/wiki-domain/` files are optional snapshots; the orchestrated flow does not depend on those files for its core path.

```mermaid
flowchart LR
    Request["User documentation request<br/>project_root metadata"]
    Adapter["ProjectDocumentationPipelineFlowAdapter<br/>ILogicalFlow string"]
    Pipeline["ProjectDocumentationPipelineOrchestrator<br/>INTAKE_ACCEPTED trace"]
    Docs["DocumentationOrchestrator<br/>code trace + documentation graph"]
    Neg["NegativeDtoDocumentationOrchestrator<br/>wrong-but-plausible DPO rows"]
    Index["ProjectEvidenceIndex<br/>BM25 via 12.SearchEngine"]
    Retriever["WikiContextRetriever<br/>Mode 3 BM25 / optional Mode 2 semantic"]
    Wiki["ProjectLocalWikiOrchestrator<br/>verified project answer"]
    Verdict["DOCUMENTATION_GRAPH_READY_TRAINING_RUNNER_MISSING<br/>until a trainer publishes weights"]

    Request --> Adapter
    Adapter --> Pipeline
    Pipeline --> Docs
    Docs --> Neg
    Docs --> Index
    Index --> Retriever
    Retriever --> Wiki
    Pipeline --> Verdict
```

Key contracts:

| Concern | Current implementation |
|---|---|
| User entry point | `LogicalOrchestratorAssistant` registers `ProjectDocumentationPipelineFlowAdapter` under `project_documentation_pipeline` |
| Code trace | `ProjectCodeTrace` starts at `INTAKE_ACCEPTED` and records source file, method, call edge, and value-flow counts |
| Documentation fields | meaning, location, parameters, return value, callers, callees, framework version, C# language version |
| Negative DPO | `NegativeDtoDocumentationOrchestrator` produces rejected sides with `[WRONG: ...]` annotations |
| Search | Mode 3 lexical retrieval uses `SearchEngineFacade`; Mode 2 semantic retrieval is optional through `GraphRag.HybridRetriever` |
| Training status | The flow reports `runner_missing` instead of claiming trained local weights |

CodeDocumentation DPO now has its own server-owned mutation lease doorway on
`IServerOwnedDpoTrainingLeaseBroker`:
`AcquireCodeDocumentationTrainingLease(DpoTrainingContentBatch, trainingRunId)`.
The door exists so a documentation trainer can ask the ModelServer authority to
bind one exact bounded DPO content batch to one bounded canonical training run
id in the `code-documentation-dpo` request namespace. The caller does not get a
provenance forge, a second authority, or a reusable mutation token; the
authority derives deterministic content-bound provenance and issues the same
opaque, revocable `ServerOwnedLegalTrainingTeacherAdmissionLease` used by the
existing server-owned DPO mutation boundary. Invalid, blank, overlong, or
non-canonical run ids fail closed with the existing legal training-content
invalid error before a lease is issued.

This doorway itself remains admission-only. The public
`CodeDocumentationServerOwnedDpoTrainingExecutor` is the new training consumer
of that doorway: it accepts rich `ContinuousLearning.DpoPair` rows, policy and
frozen reference models, tokenizer, LoRA config, a sealed
`RepositoryOwnedModelCheckpointAddress`, the server-owned lease broker, bounded
training run id and DPO step count. Before acquiring a lease or creating files it
fails closed on null dependencies, the same object used as both policy and
reference, non-canonical run ids, invalid DPO step counts, or an address that
cannot be rebuilt exactly through
`RepositoryOwnedTrainingArtifactLayout.CreateModelCheckpointAddress(...)`. Pair
input is then captured once through `DpoPairBatchSnapshot.Capture`; the same
immutable snapshot is used for both content projection and the internal training
request, so caller-owned list mutation after lease acquisition cannot swap in a
different or authorless DPO row. An empty captured snapshot fails before broker,
model, or file mutation.

The checkpoint address step and the DPO optimizer step count are intentionally
different contracts. The address step is repository lineage: `000002` means the
saved model is the second checkpoint in the model chain. `DpoStepCount` is the
bounded optimizer work inside this one training run. A continued
CodeDocumentation model may therefore load checkpoint `000001`, write child
checkpoint root `000002`, and still ask `DpoTrainer` for exactly one DPO step.
The executor accepts that shape and validates returned trainer files by the
requested DPO step count (`dpo_policy_step_000001.bin` and
`dpo_step_000001.json` inside the `000002` checkpoint root), while the path
itself remains constrained to the canonical sealed checkpoint root.

After that preflight, the executor projects the exact pair content with
`DpoPairTrainingContentAuthority.Project`, acquires
`AcquireCodeDocumentationTrainingLease(...)`, and calls the existing internal
`StableDpoTrainingExecutor`, which in turn reaches `11.DPO/DpoTrainer`; it does
not copy DPO math or mint a parallel mutation authority. Returned evidence is
typed and accepted only when `DpoTrainer`'s final policy checkpoint and metrics
file names are non-empty and lie exactly in the sealed checkpoint root.

`CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinator` closes the
runner/final-weights lifecycle link for CodeDocumentation. It accepts the routing
run that already produced a repository-owned DPO receipt, the exact DPO dataset
address, a repository-owned model START request, tokenizer, LoRA config,
server-owned training lease broker, bounded run id, one DPO step count, UTC
publication time and provenance refs. Before training, it reopens the DPO
dataset from `training-data/dpo` with the request identity stored in the sealed
manifest, compares the reopened manifest, pair count and ordered pair files
against the routing-run receipt, and rejects a detached in-memory pair list that
does not match the repository dataset. Only the reopened repository pairs are
sent to `CodeDocumentationServerOwnedDpoTrainingExecutor`.

The coordinator then starts the policy model through
`CodeDocumentationRepositoryOwnedModelCheckpointStartService`, clones that
started model as a frozen reference before mutation, trains the policy once, and
uses `CodeDocumentationRepositoryOwnedModelCheckpointPublicationService` to
publish the full child model under `training-artifacts/models`. For a resumed
parent checkpoint `000001`, trainer evidence may be
`dpo_policy_step_000001.bin` inside child root `000002`; the full model
publication still writes `weights.bin` and `manifest.json` to that same child
root. START accepts the same LoRA topology used by the DPO run, recreates those
adapter slots before `LoadCheckpoint`, and therefore can reopen the published
child checkpoint on the next run instead of falling back to a fresh model.
Cancellation is passed into the real server-owned DPO executor, so a
cancelled run stops the training operation rather than merely stopping the
caller that was waiting for it. Malformed DPO receipts, including a missing
ordered-pair list, are rejected before model START, training, or child
checkpoint publication. This proves the CodeDocumentation path can reuse
generated DPO rows and save trained model weights in the repository instead of
using a cache, quarantine folder, alternate worktree, or fresh model restart.

The remote routing transport is now physically owned by
`21.AgentInfrastructure/ModelServer/*` while keeping the existing
`ModelServer.Contracts` and `ModelServer.Remote` namespaces. This is an
intentional compatibility shape: `IRemoteUnitLocator`, `RemoteUnitManifest`,
`RemoteModelConfig`, `RemoteLoraConfig`, `InMemoryRemoteUnitLocator`, and
`RemoteLogicalUnitProxy` describe the shared manifest/lookup envelope used by
routers, tests, and the server. They do not decide that a model may mutate, do
not publish weights, and do not create a second training authority.

The generic HTTP JSON POST helper used by feature clients lives beside that
remote transport in `21.AgentInfrastructure/ModelServer/Http`. It knows how to
combine an explicit loopback-only, root-only HTTP(S) base URI, a rooted relative
ModelServer route, JSON serialization, a bounded response body and a bounded
timeout, but it does not know repository roots, model configuration,
tokenizers, LoRA topology, compatibility hashes, lease brokers, step counts or
checkpoint publication policy. Remote hosts, userinfo, query strings,
fragments and non-root base paths are rejected at the shared transport boundary,
so a training payload containing full routing/DPO content cannot be redirected
through a caller-controlled remote URI.

`25.ModelServer` still owns the server-side admission and checkpoint
publication authority. `26.TrainableRouter` now depends only on the lower shared
transport layer for local bootstrap, manifest lookup and the narrow
CodeDocumentation DPO train-and-publish wire client, not on the server
executable. This lets ModelServer call the already published CodeDocumentation
training coordinator and lets the CLI ask ModelServer to publish a child
checkpoint without creating a project cycle.

The internal route
`POST /internal/continuous-learning/code-documentation/repository-owned-dpo/train-and-publish`
is the live ModelServer entrypoint for the full CodeDocumentation
repository-owned DPO lifecycle. It accepts domain slug, design-pattern slug,
dataset version, training run id, the routing-run receipt, and provenance refs.
It deliberately does not accept repository root, model config, tokenizer path,
LoRA config, runtime compatibility hashes, cold-start policy, DPO step count, or
broker identity. The server resolves all of those from the admitted
ContinuousLearning plan and from `ServerOwnedContinuousLearningFileAccess`, then
passes the exact DI `IServerOwnedDpoTrainingLeaseBroker` into
`CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinator`.

The endpoint fails closed unless the retained objects are bound, legal evidence
is verified, training activation is active, the DesignConversion teacher
association is provider-bound, and the requested DPO manifest is exactly the
current manifest that startup read from `training-data/dpo`. A caller cannot
choose another dataset version in the same repository, cannot switch to another
checkout, and cannot force cold start from HTTP. Because this route's startup
uses `ColdStartPolicy.Denied`, a successful wire response is discriminated from
failure responses by a positive parent checkpoint and an exact child step of
`parent+1`; impossible null-parent success evidence fails closed instead of
being serialized as a checkpoint claim. Failure response fields may stay
nullable because they carry no publication proof. Successful responses expose
only repository-relative DPO/model paths and hashes; absolute private paths stay
inside the process.

`experiments-v2/CODE-DOC-BATCH-RUNNER/runner/CodeDocBatchRunner` now has the
explicit CLI bridge into that endpoint. Repository-owned DPO mode still first
creates or reopens the sealed DPO manifest under `training-data/dpo`. When
`--model-server-base-uri <http(s)://localhost:port|127.0.0.1:port|[::1]:port>`
is also supplied, the CLI posts exactly once after the successful DPO receipt
to the shared client in `26.TrainableRouter`. The URI is normalized to a local
root and must not contain remote hosts, userinfo, non-root paths, query strings
or fragments. The JSON request carries only domain slug, design-pattern slug,
dataset version, training run id, routing-run evidence and provenance refs; it
never carries repository root, model config, tokenizer, LoRA, runtime
compatibility, cold-start choice, DPO step count, lease/broker identity or
absolute paths. The default synchronous wait is six hours and the maximum
accepted wait is twenty-four hours; the owned `HttpClient` timeout is infinite,
so only the explicit linked token controls the wait. If the caller times out or
is cancelled, ModelServer may already have crossed a durable mutation boundary,
so the CLI honestly treats the run as failed and claims no checkpoint unless a
bounded, validated success contract is received. If the URI is absent, the run
remains DPO-only and the summary/report/stdout explicitly say that no model
checkpoint is claimed. If ModelServer is unavailable, times out, rejects the
request, returns a DPO manifest mismatch, returns overlarge/non-contract JSON,
unsafe evidence refs, null-parent success evidence, or rooted/escaping model
paths, the CLI exits 1, writes a failure report, and does not claim model
publication.

### 4.2 Phase 37 — OrchestrationPlanMachine and PromptFlowGroundingModel

`OrchestrationPlanMachine : ILearningMachine<OrchestrationPlanDomain>` (added Phase 37) is the trained orchestration planning machine housed in `42.ProjectWikiDomain`.

`PromptFlowGroundingModel` — trained subcomponent of OrchestrationPlanMachine with three generation modes:

| Mode | Name | Description |
|---|---|---|
| Mode 1 | `LearnedFlowGrounding` | Learned K-NN (K-Nearest Neighbours) flow grounding from training corpus |
| Mode 2 | `Generalization` | Generates plan for novel prompts via learned generalization |
| Mode 3 | `HumanExplanation` | Generates human-readable explanation of the selected flow |

Key contracts added in Phase 37:

| Contract | Description |
|---|---|
| `FlowGroundingResult` | Record: FlowRef, Confidence, EvidenceFeatures, PredictedPhaseSequence, PredictedArtifactNames, PredictedGateSequence |
| `OrchestrationFlowGroundingWeights` | FlowRefWeights, PhaseWeights, ArtifactWeights, GateWeights, StackWeights |
| `OrchestrationGenerationResult` | PlanText, GenerationRouteMode, BoundarySource, MlGenerated, IntentKind, FlowGrounding, Warnings |

Contracts permanently removed in Phase 37 (must not be re-introduced):

| Removed | Reason |
|---|---|
| `PromptFlowIndex` | Replaced by `PromptFlowGroundingModel` (trained) |
| `GenerationRouteMode.KnownFlowRetrieval` | Removed generation mode |
| `RetrievalSource` | Removed |
| `_flowIndex` field | Removed from OrchestrationPlanMachine |

`FlowReferenceDetector` — build-time corpus labeling and audit tool ONLY. Must never be reachable from `GeneratePlanAsync`, runtime route classifiers, or any production path. Reaching `FlowReferenceDetector` from a runtime route is a D-16 violation.

### 4.1 Project Wiki Plugin Orchestration Path (TD2)

The plugin entrypoint (`xiigen.orchestratePrompt` VS Code command) enters through `ProjectWikiPluginOrchestrationAdapter`. After TD2, the adapter routes through `ILogicalOrchestrator` when one is configured; without an orchestrator it falls back to direct `SubmitUserTaskApi` (BOOTSTRAP_FALLBACK, logged as a warning).

```mermaid
flowchart LR
    Plugin["Plugin host<br/>xiigen.orchestratePrompt"]
    Adapter["ProjectWikiPluginOrchestrationAdapter<br/>OrchestrateAsync"]
    Orch["ILogicalOrchestrator.RunAsync<br/>ScenarioId = project-wiki-orchestration-flow"]
    Flow["ProjectWikiOrchestrationFlow<br/>ILogicalFlow&lt;string&gt;<br/>15.OrchestratorModel"]
    Bootstrap["SubmitUserTaskApi<br/>BOOTSTRAP_FALLBACK<br/>direct six-unit call"]
    Units["6 Bootstrap ILogicalUnit impls<br/>IntentBuilder · ProjectScanner<br/>EvidencePlanner · UnitSelector<br/>RouteComposer · Verifier"]
    Result["ProjectWikiPluginOrchestrationResult<br/>AnswerPreviewOrPlanSummary"]

    Plugin --> Adapter
    Adapter -->|orchestrator present| Orch
    Orch --> Flow
    Flow --> Bootstrap
    Adapter -->|BOOTSTRAP_FALLBACK| Bootstrap
    Bootstrap --> Units
    Units --> Result
```

| Concern | Implementation |
|---|---|
| Flow registration | `LogicalOrchestratorAssistant.CreateDefault()` registers `ProjectWikiOrchestrationFlow` under `project-wiki-orchestration-flow` |
| Bootstrap unit separation | Each of the 6 Bootstrap classes implements `ILogicalUnit<TIn, TOut>` and delegates to the existing static classes — no behaviour change (TD1 separation rule A-LM-03) |
| BOOTSTRAP_FALLBACK | Active when `ILogicalOrchestrator` is null in the adapter; will be removed after a trained unit replaces the Bootstrap default |
| Metadata keys | `active_repo_path`, `linked_repo_paths` (CSV), `user_facing_entrypoint` passed through `LogicalOrchestratorRequest.Metadata` |

---

## 5. Translation Training Domain (27.TranslationDomain)

Active training domain implementing `ILearningMachine<TranslationDomain>` for RU↔EN and HE↔EN translation.

```mermaid
flowchart LR
    Input["TranslationRoutingRequest<br/>(SourceLanguage, TargetLanguage, TopicDomain, InputText)"]
    Flow["TranslationRoutingFlow<br/>ILogicalFlow&lt;TranslationRoutingRequest&gt;<br/>id: translation-routing-flow"]
    Adapter["Direction Adapters<br/>RU_EN · EN_RU · HE_EN · EN_HE"]
    Tokenizer["SemanticTokenizerUnit<br/>POS bigrams · rule tags<br/>(tense, gender, agreement, case)"]
    Executor["ExecutorUnit<br/>word choice · word order<br/>KNN FindNearestCascade"]
    Verifier["QualityVerifierUnit<br/>term completeness · quality check"]
    Machine["TranslationMachine<br/>ILearningMachine&lt;TranslationDomain&gt;<br/>100+100 training loop<br/>target: runtimeProductAccuracy ≥ 0.95"]

    Input --> Flow
    Flow --> Adapter
    Adapter --> Tokenizer
    Adapter --> Executor
    Adapter --> Verifier
    Tokenizer --> Machine
    Executor --> Machine
    Verifier --> Machine
```

Key facts:

| Concern | Implementation |
|---|---|
| Machine contract | `TranslationMachine : ILearningMachine<TranslationDomain>` in `27.TranslationDomain/` |
| Three trainable units | `SemanticTokenizerUnit` (structural signature), `ExecutorUnit` (word choice/order), `QualityVerifierUnit` (term completeness) |
| Learned required term is matched as whole words | `QualityVerifierUnit.Verify` checks two learned requirements with `ContainsRequiredTermAsWholeWords` — a term learned under a structural signature, and a learned acceptable word of the source marker: both the candidate and the term are cut into maximal runs of letters and digits (so space, punctuation and underscore end a word) and the term must appear as adjacent whole words, case-insensitively. A bare substring test previously accepted `already`, `unready` and `readyState` as proof that the required word `ready` was present, so a wrong translation was reported as passing. Scope after the source-marker transfer: two branches now use this whole-word comparison — the `_requiredTermsBySignature` branch and the source-marker branch (`_requiredTermsBySourceMarker`, whose learned list of acceptable words is satisfied by any one of them) — because the bare substring test there also accepted `uncalmly` as proof of the learned acceptable word `calmly`. Only the concept-rule branch (`_conceptRules`) is unchanged and keeps its own substring matching, as a separate owner with its own assigned transfer. No stemming, Unicode normalization, fuzzy matching or polarity is applied. |
| KNN cascade | `TranslationKnnStore.FindNearestCascade`: Full → Prefix → Structure → BootstrapFallback |
| Every cascade tier applies the source-overlap floor | `TranslationKnnStore.FindNearestCascade` gives the full-signature tier the same floor the broad tiers already used (`SourceAwareBroadSignatureSimilarity`, 0.35), so the most precise tier can no longer be more permissive than the tiers below it. Previously a detailed signature received a floor of zero, so that tier returned the first stored pair of the matching shape whatever its words were: a query about one subject received another subject's learned translation, and a subject with nothing learned about it received that same translation instead of a refusal. A structural signature proves only that two sentences are built alike, never that they are about the same thing. Unchanged: the prefix floor (0.25), the structure floor (0.35), the overlap measure (share of the query's informative words found in the stored source), the neighbour count, the tier order, and the opt-in English polarity field. The shape-only `IsLowInformationSignature` check that chose between two floors is removed, because only one floor remains. Measured consequences: **no correct answer is lost.** Training writes every learned pair under three addresses (`TranslationTrainedUnits.cs` stores it under the full, the prefix and the structure signature), and an empty tier result falls through to the next tier, so a genuine paraphrase whose overlap is 0.3333 is refused by this tier and then answered correctly by the prefix tier at 0.25. A query that retains no informative word after the low-information filter is now refused instead of receiving the first stored pair of the address unexamined. Still open and deliberately not closed by this change: an unrelated subject that shares the same signature and the same 0.3333 overlap is still answered from the prefix tier, because the 0.25 floor does not separate it from a paraphrase — a paraphrase wins there only by being stored first. A caller that supplies no query source text receives nothing from this tier (no caller in this repository does that). |
| A tier of unusable candidates no longer ends the lookup | `TranslationKnnStore.FindNearestCascade` takes an optional trailing `candidatePredicate`. Each tier's already-ranked and already-capped result is filtered by it, and a tier emptied that way falls through to the next tier instead of ending the search; passing nothing keeps the previous behaviour for every other consumer. `ExecutorUnit` supplies the judgement it already applied afterwards: the target must be non-empty and usable for the direction (for English→Russian, Cyrillic, no Latin letter, not a copy of the source). Previously the cascade returned the first non-empty tier, the executor discarded every candidate in it, and `TrySelectKnnCandidate` reported "nothing learned" although training writes every pair under the full, the prefix and the structure address alike, so a usable answer often sat one tier down. **Admission order corrected 9 November 2026 (assigned remainder of this transfer):** the full admission — the source law, the source-overlap floor and the caller's candidate check — now runs INSIDE each tier BEFORE the neighbour cap, and the tier-stop decision is taken on the admitted result rather than on the capped one. A usable entry standing behind unusable ones in the same tier is therefore reachable: with a cap of five, a sixth usable entry behind five unusable ones is now returned, and with a cap of one the single slot goes to the usable pair. `ExecutorUnit` passes its FULL admission into the cascade, including its own source-overlap floor, which previously stayed after the cascade and reproduced the same disease on a different condition: a tier arrived non-empty, the floor rejected every pair in it, and there was no way back to a broader tier. No threshold value changed (ordinary English→Russian floor 0.60, lawful semantic branch floor 0.0) and no candidate is reordered — the cap simply runs last, over the pairs that already passed admission. **Historical wording (first transfer, until 9 November 2026, kept on purpose):** "the filter runs after the neighbour cap, so a sixth usable entry standing behind five unusable ones in the same tier is still unreachable, and no candidate is reordered or re-admitted; the source-similarity floor stays after the cascade with its threshold unchanged" — that was the real and honestly stated boundary of the first transfer, not an error of reporting; pointer: the work row "the cascade looks for the next usable answer" (row 146 of the work registry `docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md`) and its child remainder 124-S10 about the executor's own output. This is a change of the order in which fitness is asked, not new training and not a measured gain in translation quality. **Scope:** the defect needs an address holding only unusable targets, which arises when the signature a lesson declares differs from the one the tokenizer derives for the same source; when the two agree, the usable answer already sits in the answering tier and the previous code found it. **Cost:** up to two extra tier lookups and one list per consulted tier; not measured for time or memory. |
| A human-verified opposite lesson is no longer discarded as a near duplicate | `TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness` gains a second overload that takes the training-history pairs themselves plus a manifest of `VerifiedTranslationContrast` entries; `TranslationBatch029Runner.RunAsync` takes the manifest as a last optional parameter and uses the new overload only when a manifest is actually supplied. The near-duplicate rule measures how many words two source sentences share, so a sentence that reverses the meaning with the single Russian word `не` ("not") shares most of its words with the positive sentence: the measured overlap of such a contrast with its own history row is 0.8333, while a pointless repeat that differs only by an exclamation mark measures 1.0000 — the rule treated both the same way and threw the opposite-meaning lesson away. With the manifest, a candidate the rule rejected is admitted after all when a manifest entry exists for exactly that candidate, names a reference pair that is really in the history passed to the call, carries `Verified`, names the law `polarity`, matches both pairs' content hashes (SHA-256 over the UTF-8 JSON array `[Id, Direction, ASide, Chosen]` computed by one shared helper), carries a full 64-character hexadecimal review receipt, keeps the same direction, and has a source side and a chosen side that both really differ from the reference. Measured consequences on the fixed three-row panel: the unchanged code answered 2 of 3 and refused the negative sentence (3 pairs in memory, 1 exact-source entry); with the admitted contrast the same panel answered 3 of 3 (6 pairs, 2 entries), the old correct answer was kept, the punctuation duplicate stayed rejected in both arms, and neither arm ever answered with the opposite meaning. At the runner boundary this is filtered rows 0 → 1 and `UnitExamplesTrained` 3 → 6. **Not claimed:** nothing here recognises novelty by itself — the person decides and the product only checks the form of that decision; one boolean in a manifest is never read as proof that a translation is correct; an exact correction of the *same* source sentence is deliberately not let through (that stays a separate owner's path); a duplicate without a manifest, a manifest with any missing or mismatched field, a reference outside the passed history, an unverified entry, any law other than `polarity`, an empty or short receipt, and substituted candidate or reference bytes all keep the original rejection, without an exception and without an error. The scope is one manually verified Russian→English polarity contrast, not all languages, all negations or automatic novelty. **Cost:** one extra lesson is trained (three extra unit examples) and the manual verification step is real human work; per rejected candidate that carries a manifest entry the check adds one dictionary lookup, a few string comparisons and up to two SHA-256 computations. Time was not measured for this factor — the experiment's two arms are not comparable on time because the first arm absorbed the one-off cost of the first call. |
| The trained instance of a Batch-029 run can be asked named questions after training | `TranslationBatch029Runner.RunAsync` takes two further trailing optional parameters: `postTrainingReads` (a list of `TranslationPostTrainingReadRequest`) and `postTrainingCheckpointPath`. The trained machine is created inside `RunAsync` and never handed outward, and the report's `CheckpointRef` comes from `ExportAsync`, which is a version label and not a path to weights (loading it answers `CHECKPOINT_NOT_FOUND`); so until now the only readable answers were the held-out exam rows, and both polarities of one sentence could not be read from that same instance at all. With a read request each named source is translated through the SAME orchestrator path the held-out rows use, with the same three request marks (`source_language=ru`, `target_language=en`, `topic_domain=general`), and the report carries per read the actual emitted text, exact match against a stated expectation, the bootstrap-fallback flag and the product's own `adapter_id`, `topic_domain`, `source_language` and `target_language`. Marker containment stays out of this verdict on purpose: `ExtractProductMarker` returns the same word `This` for `This important file is already available` and for its negation, so substituting one for the other passes a marker check. With `postTrainingCheckpointPath` that exact machine is written by the ordinary `SaveCheckpointAsync`, and `PostTrainingCheckpointRef` is the real absolute file a fresh object reopens with `LoadCheckpointAsync` without retraining. Measured on the fixed P65 panel (history `P65-t01`, candidate `P65-t02`, exam `P65-t04`): with the candidate's own manifest the admitted contrast gives `UnitExamplesTrained` 6 and both polarities read back exactly (`already available` / `no longer available`), both from `executor-ru_en-exact-source`, and the same two answers come back after a cold reopen of the saved file. **Observed defect this row does not fix:** when the confirmation is moved to the neighbouring pair the contrast is correctly not admitted (`FilteredBatchTrainRows` 0, `UnitExamplesTrained` 3) and the old lesson is kept, but the negative question is then answered `This important file is already available` — the opposite meaning — from `executor-ru_en-knn`, because the semantic-concept branch of the KNN cascade has a source-similarity floor of 0.0 and the 0.60 floor exists only for the ordinary EN_RU branch. That is a refusal-contract defect, separate from pair admission, and it is pinned verbatim in the test instead of being smoothed away. **Not claimed:** a read proves only what that instance answers for that source at that moment — it is not translation quality, not a measured training gain, and not evidence about any sentence that was not asked; a run without a read request is byte-for-byte the previous behaviour (empty read list, no file, every other report field and held-out answer unchanged). **Cost:** one orchestrator call per requested read and one checkpoint write when a path is given; nothing is trained by a read. |
| Language rule tags | `RU:SUBJECT:FEM/MASC`, `RU:TENSE:PAST`, `RU:VERB_GENDER:*`, `RU:AGREEMENT:*`, `RU:CASE:DATIVE` — emitted by `TranslationSemanticTokenizer` |
| Training loop | 100 source/target pairs → 300 unit-level DPO examples → train → test 100 never-seen pairs → repeat until accuracy ≥ 0.95 |
| Test status | 44 tests passing as of phase 24, 2026-05-29 (commit `a5e74154`) |
| Governing docs | `docs/plans/TRANSLATION-DOMAIN-TRAINING-GUIDE-v1.md`, `TRANSLATION-CORPUS-SOURCING-PLAN-v1.md`, `TRANSLATION-UNIT-DPO-PAIR-AUTHORING-GUIDE-v1.md` |
| Pending phase 25 | Runner gate threshold in code and three test assertions currently at 0.85 (target 0.95); mojibake test data fix pending |

### Translation DPO audit text is not model text

Translation preference rows may carry audit-only annotations such as
`[WRONG: ...]`, phrase-boundary blocks such as `[PHRASE: source => target]`,
and agreement hints such as `[AGREEMENT: source => target]`.
Those annotations stay in the raw `SourcePair` so the row can still be inspected
later, but `TranslationDpoTextFeaturizer` removes them before tokenization and
fingerprinting. This prevents the trainer from learning the diagnostic label
instead of the natural translation difference.

The model-visible sanitizer removes only closed bracket blocks whose trimmed
content starts with `WRONG:`, or starts with `PHRASE:` / `AGREEMENT:` and
contains `=>`. Ordinary bracket text, `PHRASE:` / `AGREEMENT:` text without the
arrow, and unclosed brackets remain visible as translation content. If the
chosen or rejected side becomes empty after this cleanup, the bridge rejects the
row before tensor creation. The final tensor context starts with
`translation-dpo-final-token-tensors-v2`, marking that tokens and fingerprints
use the cleaned model-visible text while audit records keep the original bytes.

### Translation DPO keeps the ModelServer reproducibility context

Translation DPO training is allowed to start only when the ModelServer-owned
random context is present and valid. `44.DesignConversionDomain` still owns the
server-side seed/config fingerprint and stream-domain names, but the shared
training boundary is now the neutral `11.DPO/DpoTrainingReproducibilityContext`
contract. `27.TranslationDomain.Tools/TranslationDpoModelServerCoordinator`
is the adapter between those two worlds; `27.TranslationDomain` itself depends
only on the DPO contract and does not depend on `44.DesignConversionDomain`.

The runner validates this context before reading the corpus, creating output or
checkpoint directories, constructing policy/reference/fresh-load factories,
requesting the mutation-admission lease, or writing reports. A missing,
tampered, non-canonical, or mismatched context is a fail-closed error before
training side effects.

Every new Translation DPO report carries
`DpoTrainingReproducibilityEvidence`: the typed context, a canonical SHA-256 of
that context, and evidence refs for the root seed, training configuration
fingerprint, derivation scheme, and context hash. Old reports still deserialize
with nullable evidence, but continuation refuses them until a source report has
valid evidence matching the continuation context.

Current limitation: this slice preserves and checks the server context; it does
not yet prove bit-identical checkpoints or wire the context into every
stochastic adapter/topology preparation step. That proof remains the next
Translation DPO reproducibility slice.

### Translation DPO can reuse repository-owned training pairs

`TranslationDpoTrainEvaluateRunner` now has an explicit
`TranslationRepositoryOwnedDpoDatasetContext`. `Disabled` preserves the legacy
seed-corpus plus translation-artifact path. When enabled, the context carries a
typed `RepositoryOwnedDpoDatasetAddress` and
`RepositoryOwnedDpoDatasetRequestIdentity`; both are validated before training
side effects.

The enabled runner is disk-first, but clean-miss reuse is not manifest-only.
When the run has a local Qwen authoring context, it first loads the current
validated translation training artifact, recomputes the request identity from
the same source rows that would be shown to Qwen, and only then asks
`RepositoryOwnedDpoDatasetResolver` for the exact sealed dataset under
`training-data/dpo/<domain>/<pattern>/<version>`. An exact sealed hit still
uses the reopened common `DpoPair` records and does not call Qwen again. If the
manifest describes yesterday's prompt/input/source/direction/weak candidate
while today's paid answer is unchanged, the identity changes and the run fails
closed before old pairs can reach the trainer. Request-identity mismatch,
corrupt manifests, hash-mismatched pair files, partial datasets and other
non-clean store states fail before trainer mutation, report output or checkpoint
output. A caller that supplies an already trusted explicit identity without a
clean-miss authoring context may still use the resolver as an early sealed-open
boundary.

The translation handoff preserves the rich repository passport instead of
reopening the row as anonymous `User/User` text. Each repository-owned
translation training record carries `TranslationRepositoryOwnedDpoPairPassport`
beside the legacy three-field `DPO.Models.DpoPair`: the bound open-teacher
provenance, the governance decision and the chosen/rejected side authorship
that were sealed with the common row. For a clean-miss Translation dataset,
the trainer admission must match that passport exactly: both chosen and
rejected are authored by the admitted local Qwen teacher and carry the same
content-bound passport, issuer fingerprint and raw Prompt/Chosen/Rejected
bytes. The common file store still accepts the older one-teacher-side form,
but rejects two teacher sides unless both point to that one matching, valid
Qwen/Ollama passport. Missing or mutated passport fields,
governance, teacher identity or side authors fail before tokenization, trainer
mutation, report output or checkpoint output. Legacy seed rows stay explicit
`User/User` rows and do not carry a repository-owned passport.

Only a clean miss may read the existing validated translation artifact as paid
reference material. The old path that relabelled those paid rows as external
teacher output has been removed. Instead, the runner computes the typed request
identity from canonical source-row digests plus immutable authoring policy. Each
source-row digest includes the row order, row id, row source, direction, prompt,
input text, paid reference answer and weak candidate. Inside the resolver's
creation reservation it lazily constructs the admitted local Qwen/Ollama client
and makes exactly one call for each pair being created. Qwen returns distinct
chosen and rejected sides; strict JSON, canonical authoring profile, model
provenance and the exact-byte paid-reference ban are checked before anything can
be sealed. The resolver
atomically seals the rich pairs, freshly reopens them, and only those reopened
bytes reach training. A second identical run reuses the sealed rows before the
client factory or legacy artifact can run.

Honest boundary: the common `DpoPair` record does not carry all fields needed to
reconstruct translation held-out evaluation rows, such as the expected target
translation and held-out row identity. This slice therefore reuses only training
pairs from the repository-owned store and still requires an explicit held-out
seed source for evaluation. It does not silently treat teacher output as
held-out truth. Model weight continuation is a separate enabled context on the
same runner. In that enabled route the caller's legacy checkpoint directory is
not used for weights, metrics, locks, or reports; it remains compatible only for
the disabled legacy path.

`TranslationRepositoryOwnedTrainingRunContextFactory` is the small bridge for
callers that know the repository-owned dataset address. It builds the canonical
address and, on a hit, copies the manifest's exact `RequestIdentity` into the
enabled context without constructing a teacher. On a genuine missing manifest,
it can instead carry an explicit clean-miss authoring context whose Qwen model,
generation policy, creator identity and lazy client factory are validated
without invoking that factory. A present but damaged or identity-invalid
manifest is never treated as a clean miss. The matching model checkpoint
context still binds the same repository root, domain and design pattern. Full
pair-byte integrity, checkpoint loading and checkpoint publication remain
runner/resolver/sealer responsibilities.

`27.TranslationDomain.Tools train-translation-dpo` now exposes that bridge as a
CLI entrypoint. The repo-owned mode is intentionally all-or-nothing: the command
accepts repository root, DPO domain, DPO design pattern, DPO dataset version,
model id, model version, five runtime fingerprints and one compatibility key
together. Supplying only a cold-start note or only one repository field fails
before training, because that would let a rerun invent a new identity instead of
opening the saved repository dataset. When all fields are present, the CLI
first opens the sealed
`training-data/dpo/<domain>/<pattern>/<version>/manifest.json`. Only when it is
genuinely absent does the CLI resolve the existing server-owned local Qwen
configuration and attach a lazy authoring client; it never substitutes an echo
or fake teacher. The coordinator passes that context into the asynchronous
runner, and the runner publishes weights only under
`training-artifacts/models/<domain>/<pattern>/<model>/<version>/checkpoints`.
An explicit cold-start reason authorizes the first checkpoint only when no
compatible parent exists; later runs load the latest compatible sealed
checkpoint from disk and continue from it. Coordinator failures keep the stable
public error code but include a safe inner runner code so an executor can tell
whether the stop happened while opening the saved DPO, building the handoff,
loading the parent checkpoint or publishing the new checkpoint without leaking
private absolute paths.

### Orchestration DPO creates and reuses repository-owned training pairs

The command `continue-orchestration-training` applies the rule "disk first" to the
orchestration rows of a programming task. Now its proven duty is
narrow: to open the DPO pairs from
`training-data/dpo/programming-task-orchestration/ilearning-orchestrator/<version>`,
not to take the training side from the paid reference, to skip the exam pairs and the pairs already
applied, to apply the new pairs to `OrchestrationPlanMachine`, to write
the checkpoint, to open it again, to compare it with the intended state and only
after this to report success. This is the preservation of the memory of nearest examples and of the route
choice and not a proven improvement of the quality of the model.

On a repeated request the command first checks the passport of the saved set:
the domain, the pattern, the version, the link to the source row, the checksums of the paid
references and the identity of the admitted teacher. If the passport fits, the command reads the
former pairs from disk and does not create a local Qwen client. Only when the set
really does not exist and the folder is clean is one call of the local
Qwen/Ollama admitted to create a pair. The teacher writes both sides of DPO, `chosen` and
`rejected`; the paid plan stays a landmark and a hash input of the passport but does not
become a side of the pair. After the writing the command opens the files back, and
the continuation consumes only this checked saved set.

Technical reference: this order is kept by
`RepositoryOwnedDpoDatasetResolver.OpenExistingOrCreateAndSealAsync`,
`RepositoryOwnedDpoDatasetManifestSealer`,
`OrchestrationRepositoryOwnedDpoDatasetAuthoring.BuildTeacherPrompt` and the typed
request identity with hash fields for the source rows, the paid answers, the teacher,
the generation policy and the effective creator configuration.

The target independent quality loop has not been declared implemented yet. In it a
separate checker first evaluates the last accepted weights or state
on closed tasks. The teacher receives only the class of weakness, a separate training
task and the old saved training pairs as examples of a good/bad answer.
The new pair is saved before it is applied; then a full snapshot from before the pair
is saved separately as the rollback point. After one new pair is applied, the full
trial version after the pair is written, and it is exactly this version that the checker evaluates again. A proven
improvement publishes a new accepted version, a deterioration returns the full snapshot
from before the pair, and equality or uncertainty does not count as an improvement. If after a
failure the pair has already been applied and waits for evaluation, recovery loads the trial version
after the pair and does not apply it a second time; if the journal or the trial version
is damaged, recovery returns the snapshot from before the pair and records the error.

```mermaid
flowchart TD
    Command["The command for continuing orchestration"]
    DiskPairs["The saved DPO set with a checked passport"]
    RouteMemory["The current route memory of OrchestrationPlanMachine"]
    SaveCheck["Write the checkpoint, open it, compare, then report"]
    Judge["The target separate quality checker"]
    Teacher["The target Chinese teacher for one new pair"]
    PrePair["The target full snapshot before the pair"]
    Trial["The target trial version after the pair"]
    Rollback["The target rollback to the full snapshot before the pair"]

    Command --> DiskPairs
    DiskPairs --> RouteMemory
    RouteMemory --> SaveCheck
    Judge -.->|the check before and after the pair still has to be connected| Command
    Teacher -.->|the old pairs still have to be given as examples| DiskPairs
    Command -.->|still has to be saved before applying| PrePair
    Command -.->|still has to be saved after applying| Trial
    Trial -.->|worse, equal or an error| Rollback
```

The existing technical checks of the local slice concern the invariants of
storage, of reopening and of refusal on a write error with a test
executor. They are not a launch of the real Qwen/Ollama, a check of
the quality of the model or a proof of the target `>=95%`.

### Translation DPO resumes from repository-owned model checkpoints

`TranslationDpoTrainEvaluateRunner` also accepts
`TranslationRepositoryOwnedModelCheckpointContext`. `Disabled` keeps the legacy
path compatible. When enabled, the context carries a typed address for exactly
one model identity under
`training-artifacts/models/<domain>/<design-pattern>/<model>/<version>`, an
exact `RepositoryOwnedModelRuntimeCompatibility`, explicit provenance refs, and
a cold-start policy. The Translation layer never treats an arbitrary output or
checkpoint directory as the model authority on this route.

The enabled path is fail-closed and loader-first. After the mandatory seeded
LoRA triple is prepared for policy/reference/fresh-load, but before the trainer
lease and before the first trainer mutation, the runner calls
`RepositoryOwnedModelCheckpointLoader.LoadLatestCompatible`. A sealed compatible
parent is loaded into the policy model through the loader-owned verified weight
stream and the run records that parent identity. Only a clean missing tree or a
clean tree with no sealed candidate may cold-start, and only when the context
explicitly allows it with a human reason. Corrupt, ambiguous, unavailable, or
incompatible-only checkpoint states stop the run instead of falling back to a
fresh model.

After loader/start evidence is known and before `DpoTrainer` is created, the
runner derives exactly one next-step root under
`training-artifacts/models/<domain>/<design-pattern>/<model>/<version>/checkpoints/<step>`.
Cold start uses step 1; continuation uses the checked parent step plus one.
`DpoTrainer` writes its policy checkpoint, metrics and lock files into that same
repository step root. The sealer then copies the actual trainer-written
`dpo_policy_step_*.bin` bytes into `weights.bin`, writes the manifest beside it,
and immediately reopens the sealed checkpoint before a success report can be
written. Publication or reopen failure is therefore a run failure, not a
successful DPO report with only a legacy local checkpoint.

Before the first mutation the runner now puts a small
journal of publication intent into the same step folder:
`translation-repository-owned-model-checkpoint-pending-publication.json`. This is
neither a new storage nor a cache: the journal lives next to the future
`weights.bin`/`manifest.json` under the existing
`training-artifacts/models/.../checkpoints/<step>`, stays Git-visible and
describes exactly the current request: the checkpoint address, the DPO manifest, the runtime
fingerprints, the parent/cold-start reason, the trainer step and the provenance. After
`DpoTrainer` has written the policy checkpoint and the metrics, the runner atomically adds
the SHA-256 and the size of both trainer files to the journal. Recovery accepts only such a
bound journal: a crash before the hashes are bound gives no right to train again or
to overwrite bytes that are already visible.

During recovery the runner does not do the dangerous chain "checked the file, closed it,
then opened the same path again". The parent checkpoint, the trainer policy and the trainer
metrics are opened with a held read handle, their SHA-256 and length are compared with
manifest/journal, the stream is rewound, and exactly these already checked bytes
are passed to `LlmModel.LoadCheckpoint`, the sealer copy or the JSON decoder of the metrics.
If someone tries to replace the file between the check and the consumption, recovery either
sees a refusal of the file system or goes on reading the old held handle;
the path is not trusted a second time.

Before the strict loader the runner scans only the checkpoints of this model and looks for a
pending journal. One matching journal is admitted to recovery; several
journals, a foreign journal or trainer/sealer bytes without a final manifest and without
a journal lead to a fail-closed refusal. An already sealed step without a journal is first opened as
a normal parent, therefore a broken-off step 2 after a published step 1
is restored as a continuation and not as a new cold start. If all fields matched and
the orphan `weights.bin` has the same bytes as the trainer policy, the runner
finishes writing the manifest through the common sealer or reopens the manifest already
written, loads the restored policy and writes a fresh JSON report after a
safe held-out evaluation. The journal is removed only after a durable `WriteReport`;
if the report failed already after the manifest, a retry finishes the same step and does not
move on to the next checkpoint. If the bytes, the hashes of the trainer files,
the parent, the DPO manifest or the runtime did not match, the path fails closed and overwrites nothing.
Therefore a repeat does not create new DPO and does not train an already published step anew.

Current proof boundary: focused tests exercise deterministic tiny fixtures in
temporary repo-shaped roots and verify manifests, bytes, parent lineage, DPO
manifest binding, fail-closed negative states, and the rule that
`training-artifacts` remains visible to Git. They do not run a real Chinese
teacher/model, do not create live canonical training data or weights in the
checkout, and do not claim semantic translation quality.

---

## 5b. Smart Skills Domain (43.SmartSkillsDomain — Phase 39/40)

Smart skills domain providing skill selection and AI extension capabilities.

| Component | Description |
|---|---|
| `SkillSelectionMachine` | Implements `ILearningMachine<SkillSelectionDomain>` and `IMachineTraining<SkillSelectionDomain>` (product-facing adapter) |
| `SmartSkillsSemanticUnitCatalog` | 11 trainable semantic units (see §Phase 39 runtime flow below) |
| `XiigenExtensionRequest / XiigenExtensionResponse` | Thin-client API boundary consumed by three external host extension repos |
| `Phase40ExtensionContracts` | Phase40ExtensionHostKind, Phase40EvidenceScope, Phase40CoreDecisionSourceKind |
| `OrchestrationReasoningMachine` | Skeleton only — status: `not_trained_no_learned_guide_state`; NOT trained |
| `PromptToTaskMachine` | Skeleton only — NOT trained |

> Note: `OrchestrationReasoningMachine` and `PromptToTaskMachine` are NOT in the v20 orchestration plan. They are governed by `ORCHESTRATION-AND-PROMPT-TO-TASK-EXTENSIONS-STATE.json` (separate paused plan).

Orchestration reasoning source admission treats host check labels separately from
model identity. The list `HostCheckSets=["claude","cursor","codex"]` is accepted
as human-readable local host surfaces to verify, because it does not authorize a
teacher, source, checkpoint or paid model. The same words remain forbidden in
identity-bearing fields: a scenario/source ref such as
`fixture://scenario/anthropic/claude/source` still fails closed. Host labels also
fail closed when they look like model names, providers, paths, URIs or digests
(`anthropic/claude`, `claude-3-5-sonnet`, `gpt-5`, `openai`, `sha256:...`).

`TrainMachineBatchAsync` on `SkillSelectionMachine` accepts `SkillSelectionMachinePair` DPO (Direct Preference Optimization) rows.

Adaptive state stored at: `<project root>\.xiigen\smart-skills\` (per decision A-LM-10).

### Phase 39 — Skill Selection Runtime Flow

```
XiigenExtensionRequest
  → [43.SmartSkillsDomain] SkillSelectionMachine.SelectSkillsAsync()
    → 11 trainable semantic units (executed in sequence):
        1.  prompt_understanding   — extracts intent and topic from raw prompt
        2.  task_understanding     — identifies task scope and constraints
        3.  task_type              — classifies task domain (code, doc, test, etc.)
        4.  routing                — determines which skill domains are relevant
        5.  skill_candidates       — generates candidate skill list from domain knowledge
        6.  skill_selection        — selects final skills from candidates
                                     (trainable; DeterministicFinalAuthority = false)
        7.  prompt_context         — builds context packet for skill injection
        8.  result_gap             — inspects AI output for missing skills after first response
        9.  output_validation      — validates output quality and completeness
        10. task_completion        — assesses task completion from output
        11. intermediate_checks    — runs domain-specific check sets
    → SkillSelectionDecision → XiigenExtensionResponse

DPO signal: written by DpoSignalWriter after result_gap inspection.
```

### Core/Host Extension Boundary (Phase 40)

`43.SmartSkillsDomain` is the core library. Three thin-client host extension repos exist externally:

| Repo | Path |
|---|---|
| claude-xiigen-smart-skills | `C:\Users\usr01\Documents\xiigen\extensions reasearch\` |
| codex-xiigen-smart-skills | (external repo) |
| cursor-xiigen-smart-skills | (external repo) |

Host repos send `XiigenExtensionRequest` to the xiigen executable and receive `XiigenExtensionResponse`.

| Host repos CONTAIN | Host repos must NOT contain (A-LM-11) |
|---|---|
| Entrypoints · check-set clients · hooks.json packaging | Training logic · corpus · skill library source · semantic selection code |

---

## 6. SemanticCompiler Pipeline (29.SemanticCompiler)

Five-stage pipeline from raw text to predicates + domain classification.

```mermaid
flowchart LR
    Raw["PipelineInput<br/>(raw text)"]
    SD["StackDetector<br/>E20 — runs FIRST<br/>→ 'csharp'/'typescript'/'python'/'unknown'"]
    AT["AstTokenizer<br/>+ RoleAssigner<br/>→ role-tagged tokens[]"]
    SN["SemanticNormalizer<br/>E15 +9.7%<br/>stemming + stop-word removal"]
    FC["FamilyCollapser<br/>E16 +8.4%<br/>word family → root form"]
    LE["LogicExtractor<br/>E17 +97%<br/>→ VALIDATE_OP(X), NULL_CHECK(Y)"]
    RC["RouteClassifier<br/>E18 95% accuracy<br/>→ Domain enum"]
    DC["Decomposer<br/>E21 +11%<br/>→ SubEpisode[]"]
    SSD["StopSignalDetector<br/>E33 4 signals<br/>→ bool"]
    DGP["DependencyGraph<br/>E35 reuse<br/>→ sorted levels"]
    TB["TemplateBeautifier<br/>E27<br/>→ formatted string"]
    Out["PipelineOutput<br/>(domain, predicates, stack, ratio)"]

    Raw --> SD
    SD --> AT
    AT --> SN
    SN --> FC
    FC --> LE
    LE --> RC
    RC --> DC
    DC --> DGP
    DGP --> TB
    RC --> Out
    LE --> Out
    SD --> Out
```

---

## 7. Key Architectural Principles

| Principle | Rule | Where enforced |
|---|---|---|
| No concrete types at boundaries | Fabric First (Rule 2) | All `*/Fabric/Interfaces.cs` |
| No throw for business logic | `OperationResult<T>` (Rule 1) | All public methods |
| No external ML | Rule 10 | TensorCore is only tensor primitive |
| No reimplementation | Principle 4 | 14 injects 29; 15 injects 22 DependencyGraph |
| No fake training claim | Project wiki flow reports `runner_missing` until a trainer publishes weights | 42.ProjectWikiDomain |
| Branch convention | CLAUDE.md — use current branch; do not assume main | Follow branch rule in `CLAUDE.md`; never run `git checkout` as implicit fix |

---

## How permitted pairs turn into a new checkpoint file

The upper level first decides whether a pair of answers may be used: it checks
the licence and the provenance and does not allow the training sample and the held-out
evaluation sample to intersect. Only after this does the tokenizer pack the preferred and
the rejected answers into tensors of the shape `[1, context length]`. The low-level
`DpoTrainer` does not repeat these checks and cannot give itself the right to
change the model: before computing gradients it requires a valid server
permission.

The frozen reference model evaluates both answers without gradients, while the
model being trained builds graphs for both answers. The contributions of all permitted pairs are accumulated
and lead to one optimizer step. Then the trainer writes two
temporary files completely and moves into the final place first the weights
`dpo_policy_step_*.bin` and last the metrics `dpo_step_*.json`. The presence of both
final parts means that the publication of the step is complete. The metrics of the training
set do not prove quality on held-out examples: the calling side must
add a manifest, register and promote the version, load the weights anew and
carry out a separate evaluation on the held-out sample.

```mermaid
flowchart TD
    Admission["Check of the licence, the provenance<br/>and the separation of training and evaluation"]
    Packed["Packed tensors<br/>[1, context length]"]
    Capability["Server permission<br/>to change the model"]
    Reference["The frozen<br/>reference model"]
    Policy["The model being trained"]
    Aggregate["Accumulate the contribution<br/>of all permitted pairs"]
    Optimizer["One optimizer step"]
    Temporary["Write the temporary weights<br/>and metrics completely"]
    Weights["Move the weights<br/>into the final place"]
    Metrics["Move the metrics last:<br/>the step is published completely"]
    Lifecycle["The manifest, the registry<br/>and the promotion of the version"]
    Evaluation["Loading anew<br/>and evaluation on the held-out sample"]

    Admission --> Packed
    Packed --> Capability
    Capability --> Reference
    Capability --> Policy
    Reference --> Aggregate
    Policy --> Aggregate
    Aggregate --> Optimizer
    Optimizer --> Temporary
    Temporary --> Weights
    Weights --> Metrics
    Metrics --> Lifecycle
    Lifecycle --> Evaluation
```

---

## Local acceptance of a trained model and remote publication

Local acceptance and publication on a server are two different trust boundaries. The method
`RunTrainingIntakeAndPromoteLocalAsync` first checks the trained result and
can save a local checkpoint file of the model together with a receipt. This
result permits further local work but by itself does not give the right to
send the model over the network.

Local acceptance requires confirmations that the training was really
performed, the weights were changed, the checkpoint file was loaded anew, and the evaluation
sample is separated from the training one and passed the given quality threshold. After these
checks `LocalPromotionReady` and `TrainingRun.ModelUploadReady` can be
true. The last field means only "the local file is suitable for a possible
later sending" and not "the file has already been sent".

If a remote uploader is not configured, the built-in mode
`BuiltInLocalReceiptOnly` creates only a local receipt. In such a result:

- the kind of publication is `LocalOnlyNoRemoteAttempt`, and the state is `NotUploaded`;
- `UploadAttempted`, `ExternalCloudUploadAttempted` and
  `Manifest.ModelServerUploadAttempted` stay false;
- `Manifest.ModelServerPromotionClaimed` and the flag that the server loading was checked
  stay false;
- `product_ready` stays false, and there is no proof of deployment.

Remote publication requires a separate server authority: an explicitly configured
uploader, checked limits of budget and integrity, and a binding to the
route and the tenant. A local receipt cannot replace this authority. Therefore
a locally accepted model can be ready as a checked artifact but not as
a published server model and not as a production-ready version of the product.

### Batch approval of runtime candidates before training

Runtime candidates for Design-to-Code first get into the local journal
`44.DesignConversionDomain` as records that still need a human or
server-permitted review. The public boundary
`DesignConversionDpoUsefulnessApi.ApproveRuntimeCreatedDpoCandidatesAsync`
passes an immutable list of approval requests to the storage. The storage
first checks the whole list: the record exists, the candidate was found exactly one
time, the reviewer and the reason are not empty, the candidate is still in the expected
state, the post-evaluation eligibility does not forbid training, and one and the same
candidate did not get into the batch twice. Before the common lock is taken, `null`
elements, more than 256 requests and total request fields above 256 KiB in
their exact serialized UTF-8 form are also rejected. For the whole current version of the journal the eligibility
policy makes one snapshot of the real post-evaluation state store and not a
separate external read for every candidate. The authority journal itself has
another honest boundary: one initial scan gives a checkable snapshot before the mutation,
and after a completed replacement no more than one reconciling scan is allowed for
the exact cache and the derived index. That is, a successful batch makes no more than
two full reads of the journal but still only one rewrite of it.

Only after the whole batch has been checked successfully does the journal change in memory and
get rewritten to disk by one crash-safe replacement of a temporary file. If any
request is invalid or a cancellation comes before the final replacement, the old journal stays
the main one, the temporary file is cleaned up, and no half-approved candidates
appear. The old single approval method stays compatible: it simply
wraps one request into a batch of one element and, as before, returns a
structured result `CANCELLED` before the errors of the input arguments, without
throwing an exception. After the atomic replacement of the authority file the
commit has already happened: the caller token is no longer used for reading again, for
the index or for the custody tail. A failure of this recoverable tail returns a successful
result with an explicit note about a deferred repair and not the false answer "nothing was
written"; after the commit the prepared custody data are not deleted by the scenario
of a cancelled call.

Fast reading through the durable index now returns the records found by the index
with the same later filter as the full scan. This matters for a long
improvement loop: 200 candidate approvals no longer make the journal
read and rewrite itself 200 times. At the same time a batch approval is not a
training of the model, does not promote a checkpoint and does not prove quality; it only
prepares candidates that have already been checked for the later training intake.

### The public identity of a model is not a path

The public identity of a base model describes the model and not the place where it is stored.
The source `DesignConversionCheckpointBackedDpoPolicyBaseProvider.Create` creates a
typed value `DesignConversionDpoPolicyBaseIdentity`, after which
`DesignConversionDpoPolicyBaseMetadata.IsValidIdentity` serves as the single boundary of
the check both for the source and for the server transfer. The method
`DesignConversionDpoTrainingHandoff.ValidatePolicyBase` calls exactly this
common check before the result files are created, therefore the server does not maintain a
separate copy of the rules that gradually diverges.

Inner forward slashes that separate the namespace from the model are permitted in a model
identifier: for example, `organization/model@revision`. At the same time the boundary
rejects absolute Unix paths, absolute and relative paths with a Windows drive
letter (`C:/private/model` and `C:private/model`), network UNC paths, back
slashes, the traversal segments `.` and `..`, and HTML and JSON markup. The boundary must not forbid all
forward slashes: this would destroy an ordinary public name
`organization/model@revision`.

After the check the safe value is carried through
`BuildBridgeEvidenceRefs` and `DesignConversionDpoPolicyCheckpointTrainingContext`.
The promotion contracts in `DesignConversionDpoPromotionArtifactContracts` and
the execution machine `DesignConversionMachine` call the same common check
again before the context is used. Only after this can the bridge, the context, the
evidence and the external publishers show the public name of the model. Thus
the path of the data looks like this:

`source → the common identity check → the bridge, the context and the evidence → the repeated check at run time → the external publishers`.

---

## 7b. Removed Runtime Contracts (Phase 37)

The following contracts are permanently removed and must not be re-introduced:

| Removed | What replaced it |
|---|---|
| `PromptFlowIndex` | `PromptFlowGroundingModel` (trained; see §4.2) |
| `GenerationRouteMode.KnownFlowRetrieval` | Removed generation mode — no replacement route |
| `RetrievalSource` | Removed |
| `_flowIndex` field | Removed from `OrchestrationPlanMachine` |

`FlowReferenceDetector` — build-time corpus labeling and audit tool ONLY. Must never be reachable from: `GeneratePlanAsync`, runtime route classifiers, or any production path. Reaching `FlowReferenceDetector` from a runtime route is a D-16 violation.

---

## 8. OperationResult\<T\> Namespace Map

Three separate `OperationResult<T>` types exist — never mix them:

| Assembly | Namespace | Used in |
|---|---|---|
| AgentInfrastructure | `AgentInfrastructure.OperationResult<T>` | 21, 14, 15, 42 (external API) |
| SemanticCompiler29 | `SemanticCompiler29.OperationResult<T>` | 29 |
| AgentAlgorithms | `AgentAlgorithms.OperationResult<T>` | 22 internally |

Cross-assembly files that need both must alias: `using SC29 = SemanticCompiler29;`

---

## 9. BaseService Pattern

All services that need session storage inherit `BaseService`:

```csharp
// AgentInfrastructure.BaseService — single constructor parameter, no overloads.
public abstract class BaseService
{
    protected readonly ISessionStorage _storage;
    protected BaseService(ISessionStorage storage) => _storage = storage;
}
```

Subclasses: `ProjectIndexer`, `DomainDatasetCache`, `FeedbackRouter`,
`IncrementalTrainer`, `DomainModelRegistry`, `ContinuousLearningPipeline`.

---

## 10. ILearningMachine\<TDomain\> — Trainable Machine Hierarchy (TD3)

Five abstraction levels from raw tensor ops up to the full learning machine:

```
Level 5: ILearningMachine<TDomain>        — TrainBatchAsync, EvaluateAsync, ExportAsync, ImportAsync, GetOrchestratorAsync
Level 4: ILogicalOrchestrator              — RunAsync(LogicalOrchestratorRequest) → LogicalOrchestratorResult
Level 3: ILogicalFlow<TInput>              — ExecuteAsync(LogicalFlowRequest<TInput>) → LogicalFlowResult
Level 2: ILogicalUnit<TInput, TOutput>     — ExecuteAsync(LogicalUnitRequest<TInput>) → LogicalUnitResult<TOutput>
Level 1: ILearningMachinePair<TP, TG>      — Personal + Global machines + anonymised sync
```

Training path separation rule (A-LM-02 — locked):
- `Train()` lives **only** on `ILearningMachine` — never on `ILogicalUnit` or `ILogicalFlow`.
- `ILogicalUnit` is the smallest executable cell; it does not know about training.
- `ILogicalOrchestrator` routes and executes; it does not know about training.
- A domain learning machine wraps an orchestrator and adds the training loop above it.

```mermaid
graph TD
    LM["ILearningMachine&lt;TDomain&gt;<br/>TrainBatchAsync · EvaluateAsync<br/>ExportAsync · ImportAsync<br/>GetOrchestratorAsync"]
    Pair["ILearningMachinePair&lt;TPersonal, TGlobal&gt;<br/>Personal · Global<br/>SyncPersonalToGlobalAsync<br/>PullGlobalToPersonalAsync"]
    Orch["ILogicalOrchestrator<br/>RunAsync"]
    Flow["ILogicalFlow&lt;TInput&gt;<br/>ExecuteAsync"]
    Unit["ILogicalUnit&lt;TInput, TOutput&gt;<br/>ExecuteAsync"]

    LM -->|GetOrchestratorAsync| Orch
    Pair -->|Personal| LM
    Pair -->|Global| LM
    Orch --> Flow
    Flow --> Unit
```

Key decisions:

| Decision | Rule |
|---|---|
| A-LM-01 | `ILearningMachine` sits above `ILogicalOrchestrator` in the hierarchy |
| A-LM-02 | `Train()` is **only** on `ILearningMachine` — never on `ILogicalUnit` or `ILogicalFlow` |
| A-LM-03 | Bootstrap implementations keep existing static logic — no regression during TD1 transition |
| A-LM-07 | Global server = `25.ModelServer` + new endpoint in `15.OrchestratorModel` |
| A-LM-08 | `SyncPersonalToGlobalAsync` sends only anonymised learning signals, never raw user data |
| A-LM-10 | Smart skills adaptive state stored at `<project root>\.xiigen\smart-skills\` |
| A-LM-11 | Host extension repos must NOT contain training logic, corpus, skill library source, or semantic selection code |

### Level 5 Implementors (Phase 37–39 additions)

| Machine | Location | Notes |
|---|---|---|
| `OrchestrationPlanMachine : ILearningMachine<OrchestrationPlanDomain>` | 42.ProjectWikiDomain (Phase 37) | `TrainBatchAsync` accepts orchestration DPO pairs; `GetOrchestratorAsync` returns `ILogicalOrchestrator` for wiki orchestration flow |
| `SkillSelectionMachine : ILearningMachine<SkillSelectionDomain>` | 43.SmartSkillsDomain (Phase 39) | Also implements `IMachineTraining<SkillSelectionDomain>`; `TrainMachineBatchAsync` accepts `SkillSelectionMachinePair` DPO rows |

## Translation DPO seeded topology boundary

Translation DPO training now treats the server-published random seed and the LoRA topology as one authority-bound reproducibility context. The neutral contract lives in `11.DPO`: it records rank, alpha, dropout and ordered target projections, hashes that topology into the DPO reproducibility context, and prepares policy, reference and fresh-load models through one atomic seeded LoRA call.

`44.DesignConversionDomain` remains the owner of the canonical Design-to-Code LoRA shape. It exposes only a neutral descriptor to the outer translation coordinator, so `27.TranslationDomain` does not copy DesignConversion constants and does not depend on DesignConversionDomain.

Initial translation training order is:

1. ModelServer publishes the reproducibility context and model set.
2. The coordinator converts the DesignConversion topology into the neutral DPO context.
3. The runner applies the seeded LoRA topology to policy, reference and fresh-load together.
4. Only after that does `DpoTrainer` train and write the first policy checkpoint.

Continuation order is:

1. The source report must carry current reproducibility evidence, seeded topology evidence and the SHA-256 of the first policy checkpoint.
2. The runner validates that the fresh-load model already has the server-owned LoRA slots before `LoadCheckpoint`.
3. The runner validates the reference role provenance separately.
4. Only then is the previous policy checkpoint loaded and continued.

## Canonical training artifacts inside the repository

The work program requires DPO datasets and common model checkpoint bytes to be owned by the canonical repository instead of a cache, TestResults folder, quarantine folder, or stray worktree. The first implemented DPO boundary is the DPO dataset address: production configuration must provide `XIIGEN_CONTINUOUS_LEARNING_REPOSITORY_ROOT`, and `XIIGEN_CONTINUOUS_LEARNING_DPO_PAIR_ROOT` is accepted only in the exact `training-data/dpo/<domain>/<design-pattern>/<version>/pairs` shape inside that same root.

`RepositoryOwnedTrainingArtifactLayout` now names two deterministic repository-owned layouts. DPO rows live at `training-data/dpo/<domain>/<design-pattern>/<version>/pairs` with a sibling `training-data/dpo/<domain>/<design-pattern>/<version>/manifest.json`. Common model checkpoint storage lives at `training-artifacts/models/<domain>/<design-pattern>/<model-id>/<version>/checkpoints/<step>/weights.bin` with a sibling `manifest.json`, where `<step>` is a positive six-digit step. Both layouts return forward-slash repository-relative names for ledgers and reports, while runtime file access stays on absolute canonical paths under the validated repository root.

The common checkpoint storage boundary is deliberately storage-only. `RepositoryOwnedModelCheckpointManifestSealer` seals caller-supplied weight bytes with schema/context, domain, design pattern, model id, version, step, repository-relative paths, weight SHA-256 and byte length, parent checkpoint identity or an explicit first-checkpoint cold-start reason, DPO dataset manifest identity, runtime compatibility fingerprints, UTC creation time, provenance refs and manifest self-hash. The DPO manifest identity must use the exact `training-data/dpo/<domain>/<design-pattern>/<dataset-version>/manifest.json` shape, the domain plus design pattern must match the checkpoint address, and the DPO dataset must reopen through `RepositoryOwnedDpoDatasetManifestSealer.OpenSealed`. A hash-matching JSON file is not accepted as DPO evidence unless the sibling pair files also pass the DPO sealer's integrity checks. A non-first checkpoint parent is not trusted as caller text: the sealer rebuilds the parent address in the same domain, pattern, model and version, opens that parent as sealed, and then checks the parent manifest path, step, weight SHA-256 and byte length.

It writes hidden same-directory staging files, flushes them, publishes `weights.bin` first and `manifest.json` last, and opens a checkpoint as sealed only after the manifest self-hash and weight byte hash/length match. If a crash left the exact `weights.bin` without a manifest, an identical retry may finish by publishing the manifest after a stable hash/length read; different orphan bytes are a conflict and are preserved.

This storage slice deliberately does not shell out to Git at runtime. Project sentinels prove only that the path has the expected repository shape; they do not prove that this checkout is the canonical worktree or that it is on the right branch. Branch choice, conflict checks, tracked-state checks, commit and push remain publication duties. The `.gitattributes` policy routes only `training-artifacts/models/**/weights.bin` through Git LFS and keeps `training-artifacts/models/**/manifest.json` as text. Repository-owned DPO `manifest.json` files and `pairs/*.dpo-pair.json` rows under `training-data/dpo/<domain>/<design-pattern>/<version>/` remain Git-visible text with LF-stable bytes; frozen reference-corpus `manifest.json` files under `training-data/reference-corpora/<domain>/<subject>/<version>/` are also LF-stable Git-visible text. These JSON bytes are not put in Git LFS, and `.gitignore` remains unchanged. This does not claim that real trained weights, a real Chinese teacher/model run, fresh clone/Git LFS materialization, or model-quality evaluation are already complete; the focused tests seal only small deterministic test bytes.

`RepositoryOwnedTrainingArtifactCloneCustodyPreparer` is the production handoff between Git transport and strict repository-owned readers. The required order after a fresh clone is: `git clone` / `git lfs pull`, then custody preparation, then disk-first DPO/model/reference reuse. The public `PrepareForStrictReaders` boundary covers the canonical `training-data/dpo`, `training-artifacts/models` and `training-data/reference-corpora` roots. On Linux it opens those selected roots through no-follow handles and narrows clone-like `0755` directories / `0644` files to owner-only local custody before public strict readers trust any manifest. Symlinks, hardlinked file leaves, reparse-like unexpected shapes, group/other-writable entries, executable files or paths that cannot be rebound to the opened handle fail closed instead of being chmodded by a path-check-then-use shortcut. The hardlink check is handle-based (`fstat` link count) because changing mode through an opened fd would otherwise also change an outside alias to the same inode. The preparer deliberately does not chmod the whole repository, `training-artifacts/.dpo-dataset-creation-leases`, diagnostics, logs, temp folders or future runtime-only artifacts. On Windows it returns a typed no-op result at the existing ACL boundary; Unix mode custody is not pretended there.

Internal DPO-only reads still prepare only `training-data/dpo`; internal model checkpoint reads and latest-compatible discovery still prepare `training-artifacts/models` plus linked DPO data once for that outer disk-first call. Those internal DPO-only and model+DPO contexts intentionally do not touch `training-data/reference-corpora`. Nested candidate, parent-lineage and DPO-manifest opens then receive a stack-local opaque custody context bound to the same canonical repository root, so recursive validation does not rescan the clone tree and no global/static cache can leak authority between calls.

`RepositoryOwnedModelCheckpointLoader` adds the latest-compatible read boundary for common model checkpoints. It searches exactly `training-artifacts/models/<domain>/<design-pattern>/<model-id>/<version>/checkpoints` under the validated repository root supplied by the caller. It does not scan repository siblings, user caches, Ollama storage, other drives, alternate worktrees, or any `latest.bin` shortcut. Discovery enumerates only immediate checkpoint step directories, ignores hidden staging/lock/temp entries, parses the canonical six-digit step name as a number, and rejects unsafe numeric aliases or duplicate step representations instead of choosing arbitrarily.

Every numeric candidate is rebuilt through `RepositoryOwnedTrainingArtifactLayout.CreateModelCheckpointAddress` and then opened with `RepositoryOwnedModelCheckpointManifestSealer.OpenSealed`. That sealed open now rebuilds the linked DPO dataset address from `training-data/dpo/<same-domain>/<same-design-pattern>/<dataset-version>/manifest.json`, opens it through the DPO dataset sealer, verifies the DPO manifest self-hash, verifies the ordered pair files, and only then compares the checkpoint's recorded DPO manifest identity. The checkpoint's own DPO path and hash strings are not treated as proof that the DPO dataset still exists or still has the same training rows. Parent checkpoint lineage continues to be verified recursively through sealed parent opens.

Compatibility is fail-closed and exact: config, topology, tokenizer, trainer, schema and the compatibility key must all match the caller's expected `RepositoryOwnedModelRuntimeCompatibility`. A higher sealed checkpoint with a different compatibility fingerprint is reported and skipped so a lower sealed compatible checkpoint can be loaded. A corrupt, incomplete, tampered, unsafe, or ambiguous numeric candidate fails the whole discovery and does not silently fall back to older weights, because the loader cannot prove whether that invalid candidate should have been the latest usable state.

After the greatest numeric compatible checkpoint is selected, the loader opens `weights.bin` again from the verified canonical path, reads it through the fresh handle with a bounded length, recomputes SHA-256 and byte length, and compares both values with the sealed-open result and manifest. The returned result carries the verified manifest, diagnostics and an owned readable weight stream positioned at the beginning; it is not a path-only or manifest-only load result. This slice proves deterministic latest-compatible discovery and fresh byte loading over repository-owned sealed artifacts. It still does not train, fine-tune, generate DPO, choose a cold-start policy, wire the trainer resume path, or create real trained weights.

`RetainedCheckpointBackedIncrementalTrainingSessionFactory` now has a repository-owned start overload for an explicit `RepositoryOwnedIncrementalTrainingSessionStartRequest`. The request carries the exact repository root, domain, design pattern, model id, model version, expected runtime compatibility and an optional explicit cold-start authorization with a bounded human reason. On this route the factory asks `RepositoryOwnedModelCheckpointLoader` for the latest compatible sealed checkpoint before it builds the incremental session. When the loader succeeds, the builder receives the loader-owned fresh weight stream, the retained base checkpoint is not opened, and the created `IncrementalTrainingSession` exposes the selected `RepositoryOwnedModelCheckpointManifest` as `ResumeParentCheckpoint` for later lineage wiring. Only a missing checkpoint tree or an existing tree with no sealed candidate may cold-start from the retained base, and only when the request explicitly authorizes that cold start with a human reason; invalid requests, incompatible-only candidates, corrupt/tampered candidates, ambiguous numeric candidates and unavailable storage all fail closed without retained-base fallback. Ordinary `Create(string domain)` can now use the same repository-owned start path when the retained factory was bound with an explicit domain-to-start-request resolver; resolver failures, missing mappings and domain mismatches fail closed instead of silently re-entering retained-base legacy. When no resolver is configured, ordinary `Create(string domain)` keeps the retained-base legacy behavior and does not attach repository start metadata. Later published slices wire production server configuration, DPO reuse, and accepted child checkpoint publication onto this start metadata; read the following paragraphs for the live state instead of treating this storage-start slice as the end of the lifecycle.

Production configuration now constructs that repository-owned start request before materialization. The domain and design-pattern slugs come from the already-admitted DPO pair root `training-data/dpo/<domain>/<design-pattern>/<dataset-version>/pairs`; the repository model id, model version, five SHA-256 runtime fingerprints and compatibility key are explicit environment values. Startup validates the corresponding checkpoint address under `training-artifacts/models/<domain>/<design-pattern>/<model-id>/<version>/checkpoints/000001` without creating it, stores the request in the deferred plan, and passes a resolver into the retained factory. The resolver accepts only the exact configured domain and defaults cold start to denied, so a missing saved model does not silently restart training from the legacy base. The materialized trainer still receives the inactive guard until the existing DesignConversion teacher-association capability is finalized; this slice therefore proves configuration and retained-factory wiring, not live training execution, save lineage, or DPO reuse.

`RepositoryOwnedIncrementalTrainingCheckpointPublisher` is the next-save bridge for any session that carries a typed repository-owned start request. For a resumed session, metadata carries the parent manifest and the original repository start request, so the publisher can build only `parent.Step + 1` in the same repository, domain, design pattern, model id and version. For an explicitly authorized repository-owned cold start, metadata carries the same exact start request plus the bounded human reason; the publisher writes the first full-model checkpoint at step `000001`, records `ParentCheckpoint = null`, and stores that exact cold-start reason in the manifest. Invalid cold-start combinations, including denied policy or a policy reason that differs from the metadata reason, fail before the model tree or checkpoint manifest is created. It writes the full model checkpoint directly into the sealer's protected staging file under `training-artifacts/models/.../checkpoints/<step>`; there is no cache/quarantine/TestResults copy and no alternate worktree authority. The new manifest records the parent checkpoint identity or first-checkpoint cold-start reason, the exact sealed DPO dataset manifest identity that was already bound to the session start request and supplied the new training rows, runtime compatibility and provenance refs, then `OpenSealed` and the loader can verify the checkpoint by reopening both the model bytes and the linked DPO pair files.

The publisher also revalidates the direct-call boundary and now requires `CurrentDpoDatasetManifest` on every repository-owned start request before it publishes. Even though `IncrementalTrainer` already reopens the current sealed DPO dataset and compares it with the accepted rows on the normal training path, a direct `PublishNext` caller cannot substitute a different sealed DPO manifest for the same session or supply provenance only as a publication argument. The publisher compares the durable session binding — repository-relative manifest path plus sealed manifest SHA-256 — with the caller-supplied DPO identity before the checkpoint writer can create `weights.bin`, publisher-owned staging files, or `manifest.json`; absence of the session binding, a different path, or a matching path with a different sealed manifest hash all fail closed before writes. `RepositoryCheckpointPublisher_RevalidatesCurrentDpoManifestBindingBeforePublication` deterministically proves two small fixture branches: a mismatched current/caller DPO manifest returns fail-closed and leaves the next checkpoint files absent, while the same bound manifest still publishes and reopens as sealed. The null-binding regression test proves that a resumed session with no current DPO binding fails even when the caller supplies a valid sealed DPO identity, and it leaves weights, manifest and publisher-owned staging leaves absent. These tests prove only this storage/provenance guard over deterministic fixture bytes; they do not prove a real teacher run, DPO corpus quality, training quality, model quality, fresh clone materialization, or Git publication.

The current integration slice connects this publisher with the production path `IncrementalTrainer`. If the session began from a sealed repository-owned parent checkpoint `000001`, the trainer first passes the usual acceptance boundaries: DPO/transaction admission, the creation of a durable candidate, the supervised update, the checks that the base weights did not change, that the adapter parameters are finite and that there is an adapter delta. If the repository-owned start was a permitted cold start from the retained base, the same accepted boundary must end with a first-step publication: the first model becomes `training-artifacts/models/.../checkpoints/000001/{weights.bin,manifest.json}` with `ParentCheckpoint = null`, the exact human reason and the exact sealed DPO binding from the start request of the session itself. This is needed so that the next process calls the loader, finds `000001` and continues, and does not begin from zero again. The public path `TrainAsync` without a transaction stops any repository-owned session with an error before the model is changed and the files are saved, because only `transaction.CompleteCandidate` confirms that the result is accepted and reliably secured. Only after a successful acceptance does the trainer call the publication bridge and seal the first/child checkpoint in the same branch `training-artifacts/models/.../checkpoints`; an absent or mismatched current sealed DPO binding stops the path before the child checkpoint is published. The manifest `000002` for resume is opened as sealed and contains the parent identity pointing at `000001`: the repository-relative manifest path, the step, the parent weights SHA-256 and the byte length. If the update is rejected or the training step fails before the accepted boundary, the next `weights.bin` and `manifest.json` are not published. If the publication bridge cannot seal the checkpoint, the trainer returns a fail-closed result instead of an adapter-only success.

If a retry finds an already persisted durable adapter candidate from a repository-owned cold start whose full checkpoint publication failed, `IncrementalTrainer` still cannot report adapter-only success or run DPO/supervised mutation again. The retry reopens the same transaction candidate through `FileDpoPairStore`, repeats the safe-path/reparse, size, SHA-256 and adapter-format checks, recreates the compatible LoRA topology in the fresh session, loads those exact adapter bytes, and then calls `RepositoryOwnedIncrementalTrainingCheckpointPublisher` to seal the missing checkpoint `000001`. Missing, corrupt or hash-mismatched candidates, changed seed/provenance, incompatible base/tokenizer/model/LoRA identity, missing sealed current DPO manifest, or publisher failure all fail closed. The recovery path never invents model weights, never treats `training-artifacts` as disposable, and completes only when the repository owns a sealed `{weights.bin,manifest.json}` pair for the first checkpoint.

DesignConversion uses the same human meaning of the rule in its lifecycle API. The publication `DesignConversionRepositoryOwnedModelCheckpointLifecycle.PublishNext` is no longer an independent permission for the first checkpoint: the request must carry a `DesignConversionRepositoryOwnedModelCheckpointStart` obtained from `PrepareStartAsync` after the disk-first check of `training-artifacts/models`. For a cold start this start proves that a compatible parent was really absent and that the reason for the first step matches the permitted reason. For a continuation this start contains the same parent manifest that will get into the child lineage. Without such a prepared start a direct publish returns a fail-closed result and does not create `weights.bin` or `manifest.json`.

The next proof slice closes a fresh-instance continuation inside the same OS process. The test path first publishes the accepted child checkpoint `000002`, then creates a new retained session factory, a new start request with a separate sealed current DPO dataset `v0003` and a new durable transaction. The factory calls `RepositoryOwnedModelCheckpointLoader.LoadLatestCompatible`, chooses the sealed `000002`, opens and hashes its weights anew, does not open the legacy retained base checkpoint, builds a new session from these bytes and after the accepted update publishes the sealed `000003`. For child checkpoints that contain LoRA adapter records, the repository-owned session creation now first tries the ordinary base-model loading and repeats the loading into an adapter-aware model only with a repository-owned start, an explicitly passed LoRA config and a typed `LLM_CHECKPOINT_PARAMETER_COUNT_MISMATCH` from a private checkpoint validation exception; malformed, config-mismatch, key/shape, I/O and other nonfatal failures do not trigger adapter retry. The materialized TP1 composition canonicalizes one effective LoRA config (`loraConfig ?? IncrementalTrainer.DefaultConfig`) and passes that same explicit config to both retained Bind and `CreateTp1Trainer`; retained Bind no longer silently substitutes the default when its adapter config parameter is null, so a null config means no adapter retry. The honest boundary of this paragraph stays narrow: this is a same-process fresh factory/start-request/transaction proof on a small OS-temp fixture, not real trained weights, a fresh clone/Git LFS materialization or a model-quality evaluation.

Cross-process continuation now checks that this same repository-owned chain does not rest on the managed memory of the parent test. The parent side creates only a small temporary repo-shaped root, seals the DPO dataset and publishes the LoRA-bearing checkpoint `000002`. Then a separate `dotnet vstest` process receives only absolute paths and the serialized JSON configuration for model/training/LoRA; checkpoint bytes, model instances, delegates, the transaction and factory objects are not passed across the process boundary. The child process builds the production retained factory, `RepositoryOwnedModelCheckpointLoader`, `IncrementalTrainer`, the durable DPO transaction and the checkpoint publisher anew, loads exactly the sealed `000002`, performs the accepted tiny continuation and publishes the sealed `000003`. After the child process exits the parent opens `000003` again through the sealer, hashes the weights and checks that the parent identity points at the exact `000002` and the DPO lineage points at the current sealed `training-data/dpo/bug/incremental-trainer-dpo-wiring/v0003/manifest.json`.

The negative branch for a LoRA-bearing parent is closed at this boundary too: if the child process does not receive an explicit LoRA config, session creation fails before trainer execution. The DPO executor and the supervised executor stay at zero calls, the legacy retained base checkpoint is not opened, and `000003/weights.bin` plus `000003/manifest.json` do not appear.

The boundary of the result stays a test one and small. These are deterministic fixtures, not a real Chinese model/teacher, not a production DPO corpus, not real trained weights and not a claim about model quality. The test root has the shape of a repository and writes its `training-data`/`training-artifacts` only inside a temporary fixture and not into the canonical checkout. The storage rule does not change: nothing under `training-artifacts` may be hidden by `.gitignore`, `.git/info/exclude` or a global ignore rule; if a future runtime-only file cannot be versioned, it must live outside `training-artifacts`.

The DPO dataset manifest boundary seals already-admitted rich DPO pairs at their address. `RepositoryOwnedDpoDatasetManifestSealer` prepares canonical DPO custody once inside the public manifest-operation boundary after taking the process-local seal lease: an already-existing dataset root is prepared before strict writable-root validation, while a missing dataset root is first created through `EnsureWritableDatasetRoot` and then prepared so newly created intermediate directories are narrowed before the file lease or pair payload writes. The sealer then passes the opaque `PreparedContext` through its internal write, fresh-read and final-open path instead of rewalking `training-data/dpo`. It writes pairs through the existing `FileDpoPairStore`, reopens them through a fresh store reader, hashes the exact `<pairId>.dpo-pair.json` bytes, and publishes a sibling `manifest.json` whose own SHA-256 is computed over the canonical manifest with an empty self-hash field. Standalone repository-address factory entrypoints in `ContinuousLearningDpoPairStores` still prepare canonical DPO custody with `RepositoryOwnedTrainingArtifactCloneCustodyPreparer.PrepareDpoContextForStrictReaders` before handing the `pairs` root to the strict `FileDpoPairStore`; this lets a valid Git-cloned `training-data/dpo/.../pairs` tree be narrowed back to owner-only modes on Linux/WSL without weakening the generic store. Arbitrary string-root factory entrypoints deliberately do not run repository custody preparation, so unsafe caller-supplied roots still fail closed under `FileDpoPairStore` and are not chmod-published into acceptability. Opening a sealed dataset rejects missing, extra, corrupt, reordered, or hash-mismatched pair files before any training code can consume the rows.

The boundary of early reuse of DPO works like a check of the passport
of the set before new pairs are created. The calling code passes the exact repository
address of the set and, when necessary, the function that creates pairs. First the system
tries to open an already saved manifest and return the pairs from disk. If this
worked, the Chinese model is not asked anew. If there is no manifest and the folder is
clean, the system takes a repository reservation for the creation and only then permits
one call of the creator. After the creation the set is sealed, opened back
and from then on only the version read anew is used.

The reservation lives outside the DPO set itself but also stays visible to Git under
`training-artifacts/.dpo-dataset-creation-leases/...`. The stable one-byte
lock file stays after the release, so that Linux processes do not diverge over
different inodes. If the waiting is busy, is cancelled, a path substitution is found,
the lock file has a wrong form, the manifest is damaged, there is a folder of pairs without a manifest
or data of another request, the creator of pairs is not called and the old set is not
replaced. If the creator itself failed, only the exact root of the set that is not
sealed yet is removed, so that the next launch could try again without
inheriting partial files. The current focused tests prove storage and
coordination on deterministic fixtures, including two separate
`dotnet vstest` processes; they do not prove the quality of the Chinese teacher and do not
prove real training of the model.

Technical reference: this contract is implemented by
`RepositoryOwnedDpoDatasetResolver`; the path of the reservation is
`training-artifacts/.dpo-dataset-creation-leases/<domain>/<design-pattern>/<dataset-version>.lock`;
the exact waiting is limited to ten seconds; the successful path opens
`manifest.json` and `pairs/*.dpo-pair.json`, then compares the request identity,
the hashes of the pair files and of the manifest.

If a tracked lock file already exists but is empty or otherwise malformed, that is treated as repository damage, not as a newly created lock. The resolver refuses the request before the DPO creator can run and leaves the damaged lock bytes untouched, so a corrupt lease cannot silently trigger another teacher call or overwrite repository-owned DPO data.

`RepositoryOwnedDpoDatasetResolver.OpenExistingOrCreateAndSealAsync` is the server entry point for an asynchronous creator of pairs. It first tries to open an already sealed dataset with the same typed request identity and only on a provably clean absence takes a repository-owned reservation. An identity error, a broken manifest, a legacy manifest, a visible partial dataset, busy/cancelled storage or an exception of the creator close the path before the teacher: the creator is not called, a partial root is cleaned up only within the exact unsealed dataset root, and the stable lock file stays as a part of the waiting contract.

The graph of the CrossStack business flow uses the same mechanism as a repository seam
for a future real corpus. The canonical DPO address is built only as
`training-data/dpo/cross-stack-business-flow-graph/ilearning-unit/<version>/`;
an arbitrary folder of artifacts does not count as a source of truth. The launch first
opens or creates the training set and the held-out checking set, then strictly
opens them back. If a suitable set already exists, even a fresh adapter after a
restart does not call the creator. If the set really does not exist, only the
passed and admitted creator is launched, then the set is sealed and opened
back; the metrics, the check and the launch get only the data read anew.
A damaged, foreign or incomplete state, or an attempt to make train and held-out
one and the same set, stop the path before the creator is called, so that a bad
state of the repository does not become a second teacher call or a silent
regeneration.

Technical reference: the domain fields for restoring
`CrossStackBusinessFlowGraphDpoPair` are stored by
`CrossStackBusinessFlowGraphRepositoryOwnedDpoDatasetAuthoring`; the public entry point
`RunRepositoryOwnedBatchAsync` goes through the same resolver for train and
held-out split.

CrossStack repository-owned admission is stricter than the common storage sealer: both chosen and rejected trainable sides must be `OpenTeacher` outputs with the same content-bound passport. `DeterministicGenerator`, user/local authorship, paid-model authorship or a copied paid-reference answer on either side is not admitted as CrossStack real corpus.

For CrossStack the train and held-out repository-owned datasets are two different custody records, not two views of one array. Pipeline rejects same manifest, same split metadata, same request identity hash or identical reopened payload before the existing validation/metric/training path. The deterministic `CrossStackBusinessFlowGraphDpoGenerator` remains baseline/eval-only; repository-owned CrossStack DPO is a storage/reuse boundary for later admitted real rows. This slice does not run Qwen/Ollama, does not create real teacher-authored DPO rows, does not perform real model training and does not publish weights.

`DesignConversionRepositoryOwnedDpoTransactionContext` carries this authority through the model-server request, the thin-client runtime, the improvement-loop coordinator and the teacher-authoring runtime. The context is intentionally small: on/off, the canonical `training-data/dpo/<domain>/<design-pattern>/<version>/manifest.json` and the hash of the request identity. If an enabled context is absent or not canonical, the coordinator and teacher authoring fail closed before inference. If the context is null or explicitly disabled, the old legacy route stays.

The ModelServer improvement-loop route now assembles this context itself from the server configuration. `Program` chooses the trusted root of the live checkout, takes the already validated TP1 Qwen/Ollama teacher configuration and passes them through `DesignConversionModelServerAspNetHostStartup` and `DesignConversionModelServerEndpointRegistry` into `DesignConversionModelServerImprovementLoopHandler`. The handler uses `InitialPackage` HTML/CSS only as a paid reference for the canonical hash; raw HTML/CSS does not get into the manifest, the pairs or the public response. Client JSON cannot set the repository root, the teacher identity, the generation policy, the creator identity or a ready repository-owned context. If the repository-owned mode is on but the server config is absent or not canonical, the route returns a fail-closed error before the candidate strategy, the teacher call, `training-data/dpo` and `training-artifacts`. The current focused test proves only the route composition on a temporary repo-shaped fixture and the fail-closed absence of the server teacher; it does not launch the real Qwen, does not create real DPO rows and does not write real model weights into the canonical checkout.

The switched-on DesignConversion improvement loop now works disk-first. Before teacher authoring the coordinator opens the exact sealed rich-pair dataset through the resolver; on an exact sealed hit it ends the loop as `repository_owned_dpo_dataset_existing_reused`, does not call the teacher and does not create a local DPO copy in the artifact DB. This rule also applies to a repeated launch that may receive `quality_reached` already on the first evaluation: the absence of new teacher-authored pairs does not count as a reason to build local DPO, because the authority already lies on disk.

A clean absence of the dataset is the only missing state that admits one teacher call. After authoring the coordinator accepts only rich passport-bearing records through the existing generator/independent-preference authority, projects them through `DesignConversionTrainingIntakeDpoPairAuthority`, replaces the common teacher request id by deterministic child request ids for every durable pair row, atomically seals the dataset under `training-data/dpo/...`, reopens the manifest and the ordered pair files, and then uses only the reopened repository bytes. A repeated call with the same request identity reuses these bytes without the teacher. Empty accepted records, a projection failure, a corrupt/incomplete write, an absent artifact DB, a mismatch or a foreign manifest end fail-closed without partial DPO.

The repository-owned DPO manifest uses schema v2 and a typed request identity. For a Translation clean miss this identity is built not from the paid-answer hash alone but from a canonical source-row digest: the order of the row, the id, source, direction, prompt, input, the paid reference and the weak candidate. This is needed so that old DPO is not reused if the paid reference stayed the same but the task, the input or the weak side of the pair changed. Raw paid answers do not get into the dataset: the manifest stores only a hash representation of the request, the stable open-teacher model artifact identity, the generation-policy identity and the creator/effective-configuration identity. The sealer additionally forbids an exact-byte match of chosen/rejected with the paid-reference hash set. This is an exact byte boundary of safety, not a semantic-equivalence detector. This slice does not launch training and does not write real model weights: it only creates, seals and reuses repository-owned DPO pairs that the next training slice must consume.
