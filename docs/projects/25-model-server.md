# 25.ModelServer - implementation documentation

RP01.03A, partial C0 recovery 15.10.2026: the explicit `/code-documentation/repository-owned-dpo/scientific/resume-baseline-and-hold` uses the former strict raw-v2 intake and a stable run ID, a server-owned policy and a caller/host lifetime. The Source/legal/parent admission precedes the custody-protected run lease; the server reopens the exact intent/source binding and permits only a clean pre-executor state through the existing journal owner. All retained C0 slots are checked before new calls; the five saved raws are reused without a repeated generation. The genuine evaluator result/provenance is saved before the advancement, a cached result is not passed off as a new CallIssued. The existing executor/Trial loop ends with HELD_FOR_SCIENCE with a separate logical/current-call/UNKNOWN-history accounting. A canonical attempt, a post-update/held state, an orphan, a drift and a concurrent same-run request refuse. There is no automatic retry, timeout, new grant or publication before an independent T2. [The exact CLI/operation contract](../../tools/Rp01RawDpoLesson/README.md).

RP01.03A, 15.10.2026: before the inactive materialization the hosted activator calls the
existing server-owned initial-training owner to bind the full B0/LoRA.
Only the explicit former `ROOT_B0_FIRST_UPDATE` with a matching canonical parent, the
strict latest-compatible manifest/weights, the topology and the seed creates a typed
`RepositoryOwnedFullLoraCheckpointDescriptor`. A partially given or wrong
choice closes the materialization. A switched-off choice keeps the base-only contract.
The retained checkpoint is additionally checked by the exact hash/length and the schema;
the topology reaches all three independent loads through the provider options,
where seeded slots are created before the import of the saved tensors. This does not derive a
training/optimizer/continuation permission from metadata and does not change the late
check of the legal context. A real startup and training are not proven by this description.

The new public API codec/descriptor use the canonical `OperationResult<T>`;
the startup and the retained loader handle a refusal before readiness or before the model set is issued.
An ordinary raw `train-existing` by the published contract returns
`409/ScientificHoldRequired` before the initial choice. Separate checks of
`Required/Invalid` belong to `RequireChoice/Bind`; the fixture does not imitate the
scientific policy to go around the early guard and does not launch C0 or training.

RP01.03A, 15.10.2026: the former `DPO_PAIR_ROOT` stays the address of the canonical dataset.
After a successful repository-owned resolution and a check of the sealed manifest the loader
passes the explicit role `SealedRepositorySource` into the retained owner. It opens the
sealed directory for reading and traversal, with the former no-follow/identity and the ban on
delete sharing in Windows. The mutable pair-store role and the Adapter/Cache/Registry
writer capabilities keep the former guards; a sealed source is not permitted
through a mutable `DpoPairs`. There are no new client/env switches and no diagnostic CLI.
The singleton `AcquireRetainedFileAccess` and the hosted activator still perform a
real bind/materialization before readiness. A successful real startup and the first
Student update are not yet confirmed by this change of the sources.

One separately permitted retained diagnostic of 14.10.2026 finished without a timer:
84 prompt / 256 generated tokens, `LENGTH_LIMIT`, there is no generation error,
the native summary is 35.59 seconds. The output SHA-256 is `a6515a506f8bd46db1374c486df963c92316c1ff0024205135105bbc43f16e42`;
config/tokenizer/immutable snapshot/base/LoRA A/B/RNG did not change. What was received is an output of an
untrained Student; the C# utility, the DPO gain, the SEALED exam and ordinary adoption were not measured.
The time of one observation is not a minimum of the model or the next deadline.

The user's acting instruction of 14.10.2026 cancelled the automatic timeout of the local
Student. The retained-control entry checks the protected former snapshot and permits a
prediction only after an exact full-state reproduction of the owner START; the config/tokenizer/
weights are not rewritten. The tool supports a manual Ctrl+C/stop/process-shutdown cancellation, a
heartbeat and an observation of resources, without an automatic wall-clock/RAM stop. The old
30-second diagnostic stays history. Only the public Student time-control
protocol is changed; the decoder, the token budget, the panel, Gold and the thresholds do not change.

RP01: a separate local [Student control](../../tools/Rp01StudentControls/README.md)
now creates a canonical generation configuration/tokenizer and a private untrained
snapshot through the real reader → repository-owned START → the common Student generation.
The reader is available to this tool without a new parser and keeps `Denied` for an ordinary
cold start. The optional `baseInitializationSeed` separately sets a scoped initialization of the
base weights only with clean missing; the absence of the field does not change the legacy RNG. The LoRA
authority stays separate. The control does not give raw Model/handle to a public caller, does not
publish an accepted manifest and launches neither the optimizer nor the Teacher.

The initial and retained controls call an initial-only discovery inside the same START.
In the presence of a checkpoint candidate the owner returns
`REPOSITORY_OWNED_MODEL_INITIAL_CONTROL_CHECKPOINT_PRESENT` before the custody preparation
and the opening of manifest/DPO/weights. The private snapshot is opened only after a clean
initial admission; the ordinary Generate keeps the default load of the accepted checkpoint.
This guard repair is checked separately without a Student prediction: the successful diagnostic
above refers to a previous version of the sources.

The actual control of 14.10.2026: a production Small with a context of 2048 and a BPE vocabulary of 629,
built only on four permitted TRAIN teaching inputs. The reader loaded the live
config bytes; two owner STARTs gave one full checkpoint hash, while the only diagnostic
over the shared generation was cancelled by the 30-second deadline. The weights/base/LoRA A/B/RNG before and after
matched; a successful answer, quality and training are not proven. The private snapshot and the receipts
are saved in `RP01.03A-initial-control-binding-20261014`; the first refusal and the later
retained diagnostic separately permitted by the user have different receipts/source pins.
The ordinary endpoint/adoption, the old code P and the full closed exam were not checked by this launch.

RP01: an untrained original baseline before the first lesson is a separate bootstrap composition: the separate offline command `--code-documentation-bootstrap-parent --dataset-version <version> --dataset-manifest-sha256 <lowercase SHA256>` creates the first saved **untrained** baseline only with a separate permission of the operator, before the future step RP01.03A.T0. T0 itself permits only reading the state and fixing the scientific controls; it does not permit a bootstrap record, a call of the Teacher or an optimizer step. The command ends the process after the result and does not launch an HTTP host. Without this command `Main` goes on with the ordinary server launch; normal generation and the DPO coordinator keep the former bans on a hidden cold start and an absent parent.

The operator independently permits this stage through `XIIGEN_CODE_DOCUMENTATION_BASELINE_BOOTSTRAP_ENABLED=true` as well as the existing `DESIGN_CONVERSION_MODELSERVER_REPOSITORY_OWNED_TRAINING_ENABLED=true` and `DESIGN_CONVERSION_MODELSERVER_REPOSITORY_OWNED_TRAINING_ALLOW_COLD_START=true`. An exact non-empty reason in `DESIGN_CONVERSION_MODELSERVER_REPOSITORY_OWNED_TRAINING_COLD_START_REASON` (up to 512 characters, without control chars or edge whitespace) and unique non-empty provenance refs in `DESIGN_CONVERSION_MODELSERVER_REPOSITORY_OWNED_TRAINING_PROVENANCE_REFS` (the separator is `;`, 1–32 strings, each up to 512 characters) are required. Only an explicit `true` permits the stage. The startup values are captured once before the custody/model effects. An optional asserted repository root must match the pinned `C:\Projects\llm_mvp_core`; there is no CLI root override. Unknown/repeated/incomplete arguments are rejected before the artifacts are read.

The command uses the same strict generation profile and canonical tokenizer described below, with the same generation opt-in/hash keys. It does not create profile/tokenizer and does not substitute the tiny/default model. The DPO address is derived from the canonical root, the domain/design pattern of the checked profile and the given dataset version. The chosen manifest hash must match the current sealed manifest; the full opening through `RepositoryOwnedDpoDatasetManifestSealer.OpenSealedTrainingEligible` checks again the pair bytes, the schema, the identity, teacher/content/authorship and the existing persisted governance decision (licence, quarantine, evidence). The owner open keeps the existing custody preparation; this is not a promise of the absence of all filesystem effects. The governance validation confirms the saved decision and does not itself establish the rights to the source. The real operator must have valid rights and provenance for the chosen material; a hash by itself is not a permission.

After the admission the command passes a copy of the checked request with the exact authorized cold-start reason to the internal publication owner. Only this owner calls the initial START: the command does not create a preliminary model. A typed `AlreadyPresent` means that the only START loaded a compatible parent; the publication and Step 2 are not called. A Corrupt/incompatible/ambiguous state does not become a fresh model. Only a clean missing lineage passes the former atomic sealer as Step 1 and returns a typed `Created` with written/reopened evidence. Then a separate fresh START with `ColdStartPolicy.Denied` must load the same manifest/weights/runtime/model/tokenizer identities. A success reports `INITIAL_BASELINE_CREATED / NO_TRAINING` (exit 0). Validation/START/cancellation before the entrance into the checkpoint sealer return `REFUSED` (exit 1). A private owner callback marks the entrance into the sealer; an error after this boundary returns a typed `ReconciliationRequired`, and a failure of the subsequent denied reload also reports `RECONCILIATION_REQUIRED` (exit 2): compare the state with the disk, do not repeat an unknown record and do not create the next step. START and the custody stay the existing IO/model boundaries; this is not a promise of a pure filesystem read. A repetition of a successful bootstrap does not add Step 2.

The baseline initialization does not call the Teacher, the judge, DpoTrainer or the optimizer and does not spend a DPO pair, does not write a training-attempt journal and does not measure an improvement. The internal `PublishInitialBaseline` itself calls START and saves its own fresh model: the caller does not pass it a model that could have been trained or changed. The manifest receives a separate schema `repository-owned-model-checkpoint-manifest-v2-initial-baseline` and a typed `dpoApplication: 1` (`InitialBaselineNoUpdate`). The role is included in the canonical bytes and the manifest self hash; the parser permits it only for a parentless Step 1 with a cold-start reason. A fresh denied START must confirm this role together with the full identity of the weights. The DPO identity here is a genuine reference to the checked material and not a testimony that the optimizer was applied. The existing lineage owner reopens the provenance dataset but does not consider its pairs applied only for this checked role; the first real lesson can use the chosen pair. Ordinary and legacy v1 manifests, including a first step with a cold-start reason, keep the ban on a repeated PairId/SHA and the conflict of changed bytes. The V1 canonical bytes/self hash do not receive a new null field and are not rewritten. A real creation of a baseline requires a separately permitted profile/resource budget; the focused synthetic fixture checks only the lifecycle guards. P/C0/T, a real Student update, an independent sealed exam and cold ordinary adoption stay separate stages of RP01.

RP01.01C: the ordinary local `POST /api/code-documentation/generate` accepts the JSON `requestId`, `domainSlug`, `ownerInput`, `contractVersion` (`code-documentation-student-generation-v1`). Unknown fields, including weight/trial paths and client settings, are rejected before the loader. The answer contains the actual text, the repository-published checkpoint identity, the input/tokenizer/settings/framing identity, counts/stop and the measured timings. Errors keep a typed code; a cancellation is `CANCELLED`, unknown counts are null. TIME_LIMIT without a deadline is not claimed.

The ordinary standalone launch of `Main` is configured by the operator: `XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED=true` and `XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256=<lowercase SHA256 of the exact bytes of generation-v1.json>`. The files have the fixed addresses `config/code-documentation/generation-v1.json` and `config/code-documentation/tokenizer.json` under the existing canonical trusted root of the host. The operator provides regular files and the directory `code-documentation` with owner-only custody in advance; a reparse traversal and an unproven custody are rejected. The loader of the generation configuration opens only `FileMode.Open/FileAccess.Read`: it does not create files, does not correct the ACL and does not load the model. The Missing/disabled opt-in returns `CODE_DOCUMENTATION_GENERATION_NOT_CONFIGURED` (503); an enabled wrong schema/hash is `CODE_DOCUMENTATION_GENERATION_CONFIGURATION_INVALID`, unavailable/custody/bounded-read artifacts are `CODE_DOCUMENTATION_GENERATION_CONFIGURATION_UNAVAILABLE` (503). An error does not turn into a fresh model or a partially configured service.

The config ≤64 KiB is a strict UTF8 JSON with `version: "code-documentation-generation-server-config-v1"`, `domainSlug`, `designPatternSlug`, `modelIdSlug`, `modelVersion`, `modelConfig`, `runtimeCompatibility`, `settings`. All nine writable model fields are obligatory: `vocabSize`, `contextLen`, `hiddenDim`, `numLayers`, `numHeads`, `numKvHeads`, `ffnHiddenDim`, `ropeTheta`, `rmsNormEps`; the computed `headDim`/`kvGroupSize` are not inputs. Runtime contains `configSha256`, `topologySha256`, `tokenizerSha256`, `trainerSha256`, `schemaSha256`, `compatibilityKey`. Settings contains `maxNewTokens`, `temperature`, `topK`, `topP`, `seed`, `maxAnswerChars`: the former assessment bounds are used (1–2048 tokens and ≤context, temperature 0–2, topK 0–10000, topP >0–1, answer chars 1–65536). The optional `loraConfig` (`rank`, `alpha`, `dropout`, `targetModules`) and `adapterSeedAuthority` (`rootInitializationSeed`, `policyDropoutStreamDomain`, `referenceDropoutStreamDomain`) are given together for the exact saved topology; the values are not derived from the weights. Unknown/duplicate fields are forbidden in every object. The tokenizer must be a canonical artifact from `BpeTokenizer.Save`, with a matching raw/canonical SHA and runtime tokenizer identity; the reused canonical parser keeps its production byte/token/vocabulary budgets.

The typed embedding through `Program.CreateLocalLoopbackHost(generationOptions: new CodeDocumentationGenerationOptions(startRequest, tokenizer, settings))` stays available and uses the same root check. The artifact route is always `ColdStartPolicy.Denied`, it chooses the existing latest-compatible published lineage through START, without client paths, trial/step selectors or inference from a training switch. All variants keep the former local exposure and the process-owned startup authority. The current verified manifest contains no EOS: the ordinary facade reports `LENGTH_LIMIT`. The scientific selected/adopted model, a new OS process, DTC/IDE and a Student improvement are not proven by this bootstrap.

Status D3G: parent review passed. Tests, the build and a runtime smoke were not launched in this documentation subphase.

## 0. A human explanation

`25.ModelServer` is now like a dispatch office of cards for trained logical units: it can take a local `GeneratedCapabilityCheckpointManifest`, check that the checkpoint file really exists, compute the SHA256 and assemble `RemoteUnitManifest`. The common transport types of a remote unit themselves (`IRemoteUnitLocator`, `RemoteUnitManifest`, `InMemoryRemoteUnitLocator`, `RemoteLogicalUnitProxy`) now physically live in `21.AgentInfrastructure/ModelServer`, so that client projects can read the passport of a published unit without a reference to the server executable. `25.ModelServer` stays the owner of the publication, the checkpoint addresses and the server authority but is not a full model server: there is no HTTP client here, no network sending of weights, no remote inference, no fresh-load check of a model and no proof of product quality.

The main honest boundary: `LocalModelRepository.UploadAsync` is called `Upload`, but by the current code it builds a local remote manifest and a SHA and does not send weights to the network. When the server or a downstream client uses `RemoteLogicalUnitProxy.ExecuteAsync`, it uses the shared transport from `21.AgentInfrastructure/ModelServer`: the proxy finds the manifest through the locator and returns the original `request.Input` with evidence by the manifest; it does not call a remote model and does not perform runtime inference.

### The server launch of code documentation training

`25.ModelServer` now has an internal local route
`POST /internal/continuous-learning/code-documentation/repository-owned-dpo/train-and-publish`.
It is needed for the full CodeDocumentation cycle: open the already saved DPO from
`training-data/dpo`, check manifest/receipt/pairs, load the last
compatible checkpoint from `training-artifacts/models`, perform DPO through the
only server `IServerOwnedDpoTrainingLeaseBroker` and publish the
next checkpoint back into `training-artifacts/models`.

The client JSON is intentionally small: the documentation domain, the design pattern, the version of the
DPO set, the run id, the result of the routing run and the provenance refs. The client cannot
pass a repository path, a tokenizer, the form of the model, LoRA, runtime hashes, a
cold-start policy, a number of DPO steps or a broker. These values are taken only from the
live configuration of ContinuousLearning that the server has already accepted and holds
through `ServerOwnedContinuousLearningFileAccess`.

The route fails closed before files are written if the server training authority is not
active, the retained tokenizer is not bound, the legal evidence is not checked, the domain is not
in the CodeDocumentation allowlist, the design pattern does not match the allowlist,
or the requested DPO manifest is not the manifest that the startup has already
read as the current one. A success answer contains only relative paths and
hashes; absolute local paths are not returned. The CLI that will call
this route after the batch runner stays a separate next slice.

### Where the boundary between 25 and 21 is now

`25.ModelServer` holds the server authority: `IModelRepository`, `IModelServer`, `LocalModelRepository`, `ModelEndpointRegistry`, the endpoint composition and the publication of checkpoints. `21.AgentInfrastructure/ModelServer` holds the shared transport: `IRemoteUnitLocator`, `RemoteUnitManifest`, `RemoteModelConfig`, `RemoteLoraConfig`, `InMemoryRemoteUnitLocator`, `RemoteLogicalUnitProxy`. The namespace of these transport types stayed `ModelServer.*` so as not to break the already existing consumers, but the live physical path now begins with `21.AgentInfrastructure/ModelServer/...`.

## DesignConversion DPO handoff admission

`DesignConversionDpoTrainingHandoff` now passes into `LogicalDpoPreferenceExample`
only the already-resolved `ChosenAuthorKind` and `RejectedAuthorKind` from
`DesignConversionDpoTrainingRecord`. It does not derive the authorship anew from
deterministic provenance, score or the order of chosen/rejected: this matters, because
the directed teacher side can be `OpenTeacher`, the incumbent side
`LocalModel`, while the Capability/Logical DPO bridge must receive the already chosen
passport of the sides.

If a training record comes without both sides of authorship, the handoff fails before the
provider invocation and before the checkpoint directory. The successful path receives
`DpoBatch.Admission` from `LogicalDpoTrainingUnit` with the issuer
`LogicalDpoTrainingUnit` and the fingerprint over the raw optimizer `Prompt`/`Chosen`/
`Rejected`. The Runtime/held-out DesignConversion paths stay without a training
admission: they are not an entrance of the optimizer training door.

### The configuration of the local Qwen judge

A separate explicit startup opt-in was added for the CodeDocumentation author: `XIIGEN_CONTINUOUS_LEARNING_TP1_AUTHORING_PROFILE_ID=qwen35-local-authoring-cpu-bounded-v1` together with `XIIGEN_CONTINUOUS_LEARNING_TP1_AUTHORING_PROFILE_SHA256=c1973891d1414f24b8625668446f5b33ffddeb433acb9b15daedc00d52d8aea5`. The loader from `14.ContinuousLearning` reads both values once and saves the exact profile in the immutable teacher configuration; an unknown or mismatching pair refuses. In the absence of both variables the former authoring default stays. The new CPU (the central processor) profile limits the full prompt+output by a context of 2048, a reserve of 512, a deadline of 600 seconds, two threads/a batch of 16/without a GPU, switched-off thinking, no-truncation/no-shift and `keep_alive=0`. The body, the proof of the profile, the deadline and the CodeDocumentation policy/creator identity are linked by one choice; the authoring wrapper passes the same passport, and a foreign factory is rejected before the call. The details and the scientific boundaries are in [the ContinuousLearning documentation](14-continuous-learning.md#rp0102ba1-a-separate-limited-cpu-profile-of-the-author).

This is an implementation of a limited authoring contract, `IMPLEMENTED_NOT_OBSERVED`: a real full lesson/training/quality were not launched in this slice. The configuration choice does not give source rights, does not open the protected OneLesson and does not change the frozen Evaluation or its budget. The values 512/600 are finite protocol limits after A0 with a cold load of 39.69 seconds and not a measured guarantee of a lesson or a minimum of the model.

The model-server composition passes to the independent DesignConversion evaluator the same
three obligatory production pins of the local model: the model id, the Ollama manifest
digest and the model-layer digest. The evaluator does not choose a model from the local list and
does not access a paid external service. Its evaluation-only request requires
strict JSON, switches reasoning off (`think=false`), limits the answer to 256
tokens and has a separate 120-second deadline. The legacy teacher-authoring request and
its 30-second limit do not change because of this.

The presence of the composition and of correct metadata is not yet a proof of
quality. The contract focused batch checks the serialization, the fingerprint, the
timeouts, the parser and the fail-closed boundaries without a model. The real proof is a
separate Windows canary with an explicit
`XIIGEN_RUN_LOCAL_QWEN_JUDGE_CANARY=1`: the four answers of the pinned Qwen must
choose one and the same good HTML/CSS before and after the sides are swapped. Without the
flag the result is honestly not executed; a Smart App Control block does not replace the
quality oracle. The canary does not create training pairs, does not call the trainer and does not
change a checkpoint or weights.

This handoff is one of the five product places that create
`LogicalDpoPreferenceExample`: it copies the authors of both sides of the rich pair,
while the current and repeated Capability rows receive a checked deterministic
authorship. The old string overload without authors is kept only for
compatibility and stops in `LogicalDpoTrainingUnit.PrepareExecution` before the
tokenization and the optimizer. Then the only common factory
`DpoTrainerPairCustoms.CreateAdmitted` links the original strings and the authors before the
text is shortened; there is no parallel public path of issuing an admission.

The current status: all five product places of creating a pair are accounted for, and the three
changing entrances of the trainer require an admission and forbid a paid external model on
either side. The point package at the tip
`c325d52a37c8faeb8923fb1d7d44f5f4215ef05c` passed 18 of 18 checks. The full
set of tests was not launched and is not declared green.

## 1. UML for draw.io

```mermaid
classDiagram
    class IModelRepository {
        <<interface>>
        LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath, ct)
        UploadAsync(manifest, serverBaseUrl, ct)
    }
    class IModelServer {
        <<interface>>
        PublishAsync(manifest, weights, ct)
        OpenWeightsAsync(unitId, ct)
    }
    class IRemoteUnitLocator {
        <<interface>>
        LocateAsync(unitId, ct)
        RegisterAsync(manifest, ct)
    }
    class LocalModelRepository {
        LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath, ct)
        UploadAsync(manifest, serverBaseUrl, ct)
        ComputeSha256(path)
    }
    class InMemoryRemoteUnitLocator {
        LocateAsync(unitId, ct)
        RegisterAsync(manifest, ct)
    }
    class RemoteLogicalUnitProxy {
        ExecuteAsync(request, cancellationToken)
    }
    class ModelEndpointRegistry {
        Register(manifest)
        Resolve(unitId)
    }
    class RemoteUnitManifest
    class RemoteModelConfig
    class RemoteLoraConfig
    class ILogicalUnit_string_string

    IModelRepository <|.. LocalModelRepository
    IRemoteUnitLocator <|.. InMemoryRemoteUnitLocator
    ILogicalUnit_string_string <|.. RemoteLogicalUnitProxy
    LocalModelRepository ..> RemoteUnitManifest
    LocalModelRepository ..> RemoteModelConfig
    LocalModelRepository ..> RemoteLoraConfig
    InMemoryRemoteUnitLocator --> RemoteUnitManifest
    RemoteLogicalUnitProxy --> IRemoteUnitLocator
    RemoteLogicalUnitProxy ..> RemoteUnitManifest
    ModelEndpointRegistry --> RemoteUnitManifest
    RemoteUnitManifest --> RemoteModelConfig
    RemoteUnitManifest --> RemoteLoraConfig

    note for IModelRepository "CONTRACT\nLoading weights from a local fallback and assembling a remote manifest."
    note for IModelServer "CONTRACT\nThe interface of a future publish/open server; no implementation was found in 25.ModelServer."
    note for IRemoteUnitLocator "CONTRACT\nRegistering and finding a remote unit manifest by UnitId."
    note for LocalModelRepository "PARTIAL\nOpens local weights, checks the checkpoint and builds RemoteUnitManifest; does no HTTP upload."
    note for InMemoryRemoteUnitLocator "FULL FOR IN-MEMORY\nStores the manifest in a Dictionary; not production discovery."
    note for RemoteLogicalUnitProxy "BOOTSTRAP/PROXY\nWraps the manifest into LogicalUnitResult; does not call a remote model."
    note for ModelEndpointRegistry "FULL FOR IN-MEMORY\nRegisters an endpoint in a Dictionary and looks it up by UnitId."
    note for RemoteUnitManifest "DTO\nDescribes the remote endpoint, provenance, the model/lora config and the tokenizer path."
```

| Class | What it does | Status |
|---|---|---|
| `IModelRepository` | The contract of loading weights and publishing a manifest from a local checkpoint | contract |
| `IModelServer` | The contract of a real server-side publish/open | a contract without an implementation in this project |
| `IRemoteUnitLocator` | The lookup/register contract for `RemoteUnitManifest` | contract |
| `LocalModelRepository` | Reads a local weights file and builds `RemoteUnitManifest` with a SHA | partial: a local assembly, not the network |
| `InMemoryRemoteUnitLocator` | Stores manifests in the memory of the process | implemented in-memory |
| `RemoteLogicalUnitProxy` | Performs `ILogicalUnit<string,string>` through a manifest lookup | proxy/bootstrap, not inference |
| `ModelEndpointRegistry` | An in-memory registry of endpoints | implemented in-memory |
| `RemoteUnitManifest` / configs | The DTOs of a remote unit, a model and LoRA | implemented records |

### Simulations of the UML connections

| Connection | Example input | What happens | Expected result | What must not be considered a proof |
|---|---|---|---|---|
| `IModelRepository` -> `LocalModelRepository` | `UploadAsync(manifest, "https://models.local")`, where `PolicyCheckpointPath` exists | The manifest, cancellation, the server URL, the checkpoint path are checked; the endpoint `/models/{UnitId}` and the checkpoint SHA are built | `OperationResult<RemoteUnitManifest>.Ok(remote)` with `ServerBaseUrl`, `UnitEndpoint`, provenance and config | It must not be said that the weights were really sent to a server |
| `LocalModelRepository` -> `RemoteUnitManifest` | `UnitId="unit-orchestration-plan-v1"`, `TrainingRunId="train-ready-v309"` | The data from the training manifest are moved into the remote record | The remote manifest contains the unit metadata, `RemoteModelConfig`, `RemoteLoraConfig`, the tokenizer path and `RegisteredAtUtc` | This must not be considered fresh-load, continue-training or the quality of the model |
| `IRemoteUnitLocator` -> `InMemoryRemoteUnitLocator` | `RegisterAsync(remoteManifest)` then `LocateAsync(unitId)` | The manifest is put into `_manifests`, then taken out by `UnitId` | `Ok(true)` on register and `Ok(manifest)` on locate | An in-memory locator does not prove production discovery or a network |
| `RemoteLogicalUnitProxy` -> `IRemoteUnitLocator` | `ExecuteAsync(request)` for the registered `_unitId` | The proxy calls `LocateAsync`, takes the manifest and builds `LogicalUnitResult<string>` | The output equals `request.Input`, confidence `1.0`, predicate `REMOTE_UNIT`, evidence `ManifestSha256` | This is not remote inference and not a semantic processing of a text |
| `ModelEndpointRegistry` -> `RemoteUnitManifest` | `Register(manifest)` with `UnitEndpoint="/models/u1"` | The registry validates UnitId/endpoint and puts the manifest into a Dictionary | `Resolve("u1")` returns the same manifest | This is not an HTTP route and not a lifecycle registry outside the process |
| `RemoteUnitManifest` -> configs | `RemoteModelConfig(2048,96,64,2,4,4,128)` and `RemoteLoraConfig(2,4,0.05,["q_proj"])` | The DTO stores the form of the model and the LoRA adapter parameters | These fields are available to downstream consumers | The presence of a config does not prove that a model file is loaded and compatible |

## 2. Algorithms without code in plain language

### Algorithm A: `LocalModelRepository.UploadAsync(GeneratedCapabilityCheckpointManifest manifest, string serverBaseUrl, CancellationToken ct = default)`

Imagine that before sending a parcel a warehouse worker checks the waybill and the box itself, weighs it and prints an address card. `UploadAsync` now does exactly this: it checks the input manifest and the local checkpoint, computes the SHA and prints a remote manifest. There is no courier in this code who really takes the file to a server.

**Input:** `GeneratedCapabilityCheckpointManifest` from `18.CapabilityTraining`, `serverBaseUrl`, `CancellationToken`.

**Output:** `Task<OperationResult<RemoteUnitManifest>>`.

**The current steps:**
1. If `manifest == null`, return `MANIFEST_REQUIRED`.
2. If `ct.IsCancellationRequested`, return `MODEL_UPLOAD_CANCELLED`.
3. If `serverBaseUrl` is empty, return `SERVER_URL_REQUIRED`.
4. If `manifest.PolicyCheckpointPath` is empty or the file does not exist, return `POLICY_CHECKPOINT_NOT_FOUND`.
5. Assemble the endpoint `/models/{Uri.EscapeDataString(manifest.UnitId)}`.
6. Compute `ManifestSha256` through reading the checkpoint file and `SHA256.HashData`.
7. Move the branch/run/dataset provenance, the model config, the LoRA config, the tokenizer path and the registration time into `RemoteUnitManifest`.
8. Return `Ok(remote)`.

**What the algorithm does not do:** it does not call `IModelServer.PublishAsync`, does not open an HTTP connection, does not copy weights to a server, does not check that the remote endpoint is really available.

### Algorithm B: `LocalModelRepository.LoadWeightsAsync(string unitId, string? serverBaseUrl, string localFallbackPath, CancellationToken ct = default)`

This is a local emergency access to the weights file: if there are a `unitId` and a path to the file, the method opens a read stream.

**Input:** `unitId`, an optional `serverBaseUrl`, `localFallbackPath`, `CancellationToken`.

**Output:** `Task<OperationResult<Stream>>`.

**The current branches:** an empty `unitId` -> `UNIT_ID_REQUIRED`; cancellation -> `MODEL_LOAD_CANCELLED`; an empty path -> `LOCAL_PATH_REQUIRED`; an absent file -> `MODEL_WEIGHTS_NOT_FOUND`; an existing file -> `Ok(File.OpenRead(localFallbackPath))`.

**What it does not do:** it does not use `serverBaseUrl` for a network load and does not validate the content of the checkpoint as a working model.

### Algorithm C: `InMemoryRemoteUnitLocator.RegisterAsync(RemoteUnitManifest manifest, CancellationToken ct = default)`

This is a phone book in the memory of the process. It accepts the card of a remote unit and puts it under the key `UnitId`.

**Input:** `RemoteUnitManifest`.

**Output:** `Task<OperationResult<bool>>`.

**The current branches:** `manifest == null` -> `MANIFEST_REQUIRED`; cancellation -> `UNIT_REGISTER_CANCELLED`; an empty `UnitId` -> `UNIT_ID_REQUIRED`; an empty `ServerBaseUrl` or `UnitEndpoint` -> `REMOTE_ENDPOINT_REQUIRED`; a valid manifest -> `_manifests[UnitId] = manifest` and `Ok(true)`.

**What it does not do:** it does not save the manifest to disk, does not synchronize the registry between processes, does not check the availability of the remote URL.

### Algorithm D: `InMemoryRemoteUnitLocator.LocateAsync(string unitId, CancellationToken ct = default)`

A search in the same phone book: a `unitId` came, the locator looks into the Dictionary.

**Input:** `unitId`.

**Output:** `Task<OperationResult<RemoteUnitManifest>>`.

**The current branches:** an empty `unitId` -> `UNIT_ID_REQUIRED`; cancellation -> `UNIT_LOOKUP_CANCELLED`; the key is found -> `Ok(manifest)`; the key is not found -> `REMOTE_UNIT_NOT_FOUND`.

### Algorithm E: `RemoteLogicalUnitProxy.ExecuteAsync(LogicalUnitRequest<string> request, CancellationToken cancellationToken = default)`

This is not a remote model but a stub proxy of the level `ILogicalUnit`: it confirms that the unit is registered and returns a result with evidence from the manifest.

**Input:** `LogicalUnitRequest<string>` with `Input`, `RunId`, `UnitId`, flags and metadata.

**Output:** `Task<OperationResult<LogicalUnitResult<string>>>`.

**The current steps:**
1. If `request == null`, return `REQUEST_REQUIRED`.
2. Call `_locator.LocateAsync(_unitId, cancellationToken)`.
3. If the locator returned an error, pass on `ErrorMessage` and `ErrorCode`.
4. If the manifest is found, create `LogicalUnitResult<string>`:
   - `UnitId`, `UnitRole`, `DomainTag` are taken from the manifest;
   - `Output` equals `request.Input`;
   - `Confidence` is always `1.0`;
   - `PredicateIds` contains `REMOTE_UNIT`;
   - `EvidenceIds` contains `manifest.ManifestSha256`.
5. Return `Ok(output)`.

**What it does not do:** it does not do remote inference, does not send a prompt to a server, does not apply LoRA/checkpoint and does not change the input.

### Algorithm F: `ModelEndpointRegistry.Register(RemoteUnitManifest manifest)` and `Resolve(string unitId)`

This is a simple in-memory table of endpoints, not an HTTP router.

**Input:** for `Register`, `RemoteUnitManifest`; for `Resolve`, `unitId`.

**Output:** `OperationResult<bool>` or `OperationResult<RemoteUnitManifest>`.

**Branches:** `Register` blocks `null`, an empty `UnitId`, an empty `UnitEndpoint`; a successful manifest is put into `_endpoints`. `Resolve` blocks an empty `unitId`, then returns the found manifest or `ENDPOINT_NOT_FOUND`.

### Algorithm G: contracts and DTOs

`IModelRepository`, `IModelServer`, `IRemoteUnitLocator` set the boundaries of a future lifecycle. `RemoteUnitManifest`, `RemoteModelConfig`, `RemoteLoraConfig` describe where the unit supposedly is, from which training run it came and which shape/config parameters consumers must know. These are contract data, not runtime proof.

## 3. Short code quotes with exact references

### The repository contract

`25.ModelServer/Contracts/IModelRepository.cs:6-18`

```csharp
public interface IModelRepository
{
    Task<OperationResult<Stream>> LoadWeightsAsync(
        string unitId,
        string? serverBaseUrl,
        string localFallbackPath,
        CancellationToken ct = default);

    Task<OperationResult<RemoteUnitManifest>> UploadAsync(
        GeneratedCapabilityCheckpointManifest manifest,
        string serverBaseUrl,
        CancellationToken ct = default);
}
```

> **Why it matters:** this is the public boundary: loading weights returns a `Stream`, while an "upload" returns only `RemoteUnitManifest`. The contract itself does not prove that there is an implementation of a network publication.

### The guard branches of `UploadAsync`

`25.ModelServer/Local/LocalModelRepository.cs:32-47`

```csharp
public Task<OperationResult<RemoteUnitManifest>> UploadAsync(
    GeneratedCapabilityCheckpointManifest manifest,
    string serverBaseUrl,
    CancellationToken ct = default)
{
    if (manifest is null)
        return Task.FromResult(OperationResult<RemoteUnitManifest>.Fail("Manifest is required.", "MANIFEST_REQUIRED"));

    if (ct.IsCancellationRequested)
        return Task.FromResult(OperationResult<RemoteUnitManifest>.Fail("Model upload was cancelled.", "MODEL_UPLOAD_CANCELLED"));

    if (string.IsNullOrWhiteSpace(serverBaseUrl))
        return Task.FromResult(OperationResult<RemoteUnitManifest>.Fail("Server base URL is required.", "SERVER_URL_REQUIRED"));

    if (string.IsNullOrWhiteSpace(manifest.PolicyCheckpointPath) || !File.Exists(manifest.PolicyCheckpointPath))
        return Task.FromResult(OperationResult<RemoteUnitManifest>.Fail("Policy checkpoint must exist before upload.", "POLICY_CHECKPOINT_NOT_FOUND"));
```

> **How to read:** these checks protect against an empty manifest, a cancellation, an empty URL and an absent checkpoint. The last branch matters: the checkpoint file must exist before the manifest is published. But this is still a local check of a file and not a load of the model into the runtime.

### Assembling `RemoteUnitManifest` and the SHA

`25.ModelServer/Local/LocalModelRepository.cs:49-77`

```csharp
var endpoint = $"/models/{Uri.EscapeDataString(manifest.UnitId)}";
var remote = new RemoteUnitManifest(
    manifest.UnitId,
    manifest.UnitRole,
    manifest.DomainTag,
    manifest.Version,
    serverBaseUrl.TrimEnd('/'),
    endpoint,
    ComputeSha256(manifest.PolicyCheckpointPath),
    manifest.TrainingBranch ?? "",
    manifest.TrainingRunId ?? "",
    manifest.SourceDatasetSha256 ?? "",
    new RemoteModelConfig(
        manifest.VocabSize,
        manifest.ContextLen,
        manifest.HiddenDim,
        manifest.NumLayers,
        manifest.NumHeads,
        manifest.NumKvHeads,
        manifest.FfnHiddenDim),
    new RemoteLoraConfig(
        manifest.LoraRank,
        manifest.LoraAlpha,
        manifest.LoraDropout,
        manifest.LoraTargetModules),
    manifest.TokenizerPath,
    DateTimeOffset.UtcNow);

return Task.FromResult(OperationResult<RemoteUnitManifest>.Ok(remote));
```

> **What it proves:** the manifest receives the endpoint, the checkpoint SHA, the training branch/run/dataset, the model config, the LoRA config and the tokenizer path. **What it does not prove:** that `/models/...` exists on a server, that the weights were uploaded there, that the checkpoint can be fresh-loaded or that training can be continued.

### In-memory locator

`21.AgentInfrastructure/ModelServer/Remote/InMemoryRemoteUnitLocator.cs:10-22`

```csharp
public Task<OperationResult<RemoteUnitManifest>> LocateAsync(
    string unitId,
    CancellationToken ct = default)
{
    if (string.IsNullOrWhiteSpace(unitId))
        return Task.FromResult(OperationResult<RemoteUnitManifest>.Fail("Unit id is required.", "UNIT_ID_REQUIRED"));

    if (ct.IsCancellationRequested)
        return Task.FromResult(OperationResult<RemoteUnitManifest>.Fail("Unit lookup was cancelled.", "UNIT_LOOKUP_CANCELLED"));

    return _manifests.TryGetValue(unitId, out var manifest)
        ? Task.FromResult(OperationResult<RemoteUnitManifest>.Ok(manifest))
        : Task.FromResult(OperationResult<RemoteUnitManifest>.Fail($"Remote unit not registered: {unitId}", "REMOTE_UNIT_NOT_FOUND"));
}
```

> **Why it matters:** the lookup has honest error branches. This proves a controlled behaviour of the in-memory registry but not production discovery.

`21.AgentInfrastructure/ModelServer/Remote/InMemoryRemoteUnitLocator.cs:25-42`

```csharp
public Task<OperationResult<bool>> RegisterAsync(
    RemoteUnitManifest manifest,
    CancellationToken ct = default)
{
    if (manifest is null)
        return Task.FromResult(OperationResult<bool>.Fail("Remote unit manifest is required.", "MANIFEST_REQUIRED"));

    if (ct.IsCancellationRequested)
        return Task.FromResult(OperationResult<bool>.Fail("Unit registration was cancelled.", "UNIT_REGISTER_CANCELLED"));

    if (string.IsNullOrWhiteSpace(manifest.UnitId))
        return Task.FromResult(OperationResult<bool>.Fail("Unit id is required.", "UNIT_ID_REQUIRED"));

    if (string.IsNullOrWhiteSpace(manifest.ServerBaseUrl) || string.IsNullOrWhiteSpace(manifest.UnitEndpoint))
        return Task.FromResult(OperationResult<bool>.Fail("Server URL and endpoint are required.", "REMOTE_ENDPOINT_REQUIRED"));

    _manifests[manifest.UnitId] = manifest;
    return Task.FromResult(OperationResult<bool>.Ok(true));
}
```

> **How it works:** the registration validates a minimal remote address and puts the manifest into a Dictionary. After the process ends these data will disappear.

### The proxy as `ILogicalUnit<string,string>`

`21.AgentInfrastructure/ModelServer/Remote/RemoteLogicalUnitProxy.cs:7-20`

```csharp
public sealed class RemoteLogicalUnitProxy : ILogicalUnit<string, string>
{
    private readonly string _unitId;
    private readonly IRemoteUnitLocator _locator;

    public RemoteLogicalUnitProxy(string unitId, IRemoteUnitLocator locator)
    {
        _unitId = unitId;
        _locator = locator;
    }

    public async Task<OperationResult<LogicalUnitResult<string>>> ExecuteAsync(
        LogicalUnitRequest<string> request,
        CancellationToken cancellationToken = default)
```

> **Why it matters:** this is a real connection to the hierarchy: the proxy implements `ILogicalUnit<string,string>`. But the type of a wrapper does not make it `ILearningMachine` and does not add training.

`21.AgentInfrastructure/ModelServer/Remote/RemoteLogicalUnitProxy.cs:22-41`

```csharp
if (request is null)
    return OperationResult<LogicalUnitResult<string>>.Fail("Logical unit request is required.", "REQUEST_REQUIRED");

var located = await _locator.LocateAsync(_unitId, cancellationToken);
if (!located.IsSuccess)
    return OperationResult<LogicalUnitResult<string>>.Fail(located.ErrorMessage, located.ErrorCode);

var manifest = located.Value!;
var output = new LogicalUnitResult<string>(
    manifest.UnitId,
    manifest.UnitRole,
    manifest.DomainTag,
    request.Input,
    1.0,
    ["REMOTE_UNIT"],
    [manifest.DomainTag],
    [manifest.ManifestSha256],
    []);

return OperationResult<LogicalUnitResult<string>>.Ok(output);
```

> **What it proves:** if the locator found the manifest, the proxy returns a logical result with provenance evidence. **What it does not prove:** remote inference. `request.Input` becomes `Output` without a call of the model.

### Endpoint registry

`25.ModelServer/Http/ModelEndpointRegistry.cs:10-22`

```csharp
public OperationResult<bool> Register(RemoteUnitManifest manifest)
{
    if (manifest is null)
        return OperationResult<bool>.Fail("Remote unit manifest is required.", "MANIFEST_REQUIRED");

    if (string.IsNullOrWhiteSpace(manifest.UnitId))
        return OperationResult<bool>.Fail("Unit id is required.", "UNIT_ID_REQUIRED");

    if (string.IsNullOrWhiteSpace(manifest.UnitEndpoint))
        return OperationResult<bool>.Fail("Unit endpoint is required.", "UNIT_ENDPOINT_REQUIRED");

    _endpoints[manifest.UnitId] = manifest;
    return OperationResult<bool>.Ok(true);
}
```

`25.ModelServer/Http/ModelEndpointRegistry.cs:25-33`

```csharp
public OperationResult<RemoteUnitManifest> Resolve(string unitId)
{
    if (string.IsNullOrWhiteSpace(unitId))
        return OperationResult<RemoteUnitManifest>.Fail("Unit id is required.", "UNIT_ID_REQUIRED");

    return _endpoints.TryGetValue(unitId, out var manifest)
        ? OperationResult<RemoteUnitManifest>.Ok(manifest)
        : OperationResult<RemoteUnitManifest>.Fail($"Endpoint not registered: {unitId}", "ENDPOINT_NOT_FOUND");
}
```

> **How to read:** the registry repeats the lookup/register pattern but synchronously and without cancellation. This is a local table of endpoints, not web server routing.

### DTO remote manifest

`21.AgentInfrastructure/ModelServer/Remote/RemoteUnitManifest.cs:3-17`

```csharp
public sealed record RemoteUnitManifest(
    string UnitId,
    string UnitRole,
    string DomainTag,
    string Version,
    string ServerBaseUrl,
    string UnitEndpoint,
    string ManifestSha256,
    string TrainingBranch,
    string TrainingRunId,
    string SourceDatasetSha256,
    RemoteModelConfig ModelConfig,
    RemoteLoraConfig LoraConfig,
    string TokenizerPath,
    DateTimeOffset RegisteredAtUtc);
```

> **Why it matters:** the DTO stores the locator/provenance/config fields needed by the life cycle of a model. But the DTO by itself is not a manifest file, does not open a checkpoint and does not confirm runtime model quality.

## 4. The `ILogicalUnit` hierarchy

`RemoteLogicalUnitProxy` takes part only at the level `ILogicalUnit<string,string>`.

```text
Level 2: ILogicalUnit<string,string>
  Accepts: LogicalUnitRequest<string>(RunId, UnitId, UnitRole, DomainTag, Input, Flags, Metadata)
  Returns: LogicalUnitResult<string>(UnitId, UnitRole, DomainTag, Output, Confidence, PredicateIds, DomainTags, EvidenceIds, Metrics)
  Role: a proxy wrapper that turns the found RemoteUnitManifest into LogicalUnitResult.
```

What is absent in `25.ModelServer`: there is no `ILearningMachine`, no `ILogicalOrchestrator`, no `ILogicalFlow`, no `ILearningMachinePair`, no train/export/import lifecycle inside this project. Training stays at the boundaries of neighbouring projects such as `18.CapabilityTraining`; `25.ModelServer` only helps to describe and find a published unit.

### The public path of approving Design-to-Code candidates

`25.ModelServer` takes part in the Design-to-Code utility contour through
`DesignConversionDpoUsefulnessApi`: the calling path can pass not one but
several runtime candidates at once that are permitted to be approved for a further
DPO intake. The server part does not forge a reviewer authority and does not go around the
admission/capability boundary: it gives unchangeable requests to
`44.DesignConversionDomain`, and the local storage itself checks the state of
every candidate before the first mutation. A public batch is limited to 256 requests and
256 KiB of exact UTF-8 metadata. One operation takes the power over the journal once,
makes one initial scan of the journal, receives one common snapshot of the real
post-evaluation state-store and rewrites the journal once. After the commit
not more than one reconciling scan of the already fixed bytes is permitted for
an exact cache and a derived index; this is not an external snapshot of the state and not
a read candidate by candidate. The server does not create a separate path of approval
that could go around these checks.

The practical meaning for a model-server scenario is simple: a long review-only
improvement loop with 100 source pairs creates 200 candidates. After the first
small control cases the remaining candidates can be approved by one
limited batch, and the local journal will be rewritten once and not hundreds of
times. A cancellation before the atomic replacement keeps the old bytes. After the replacement the operation
returns a confirmed commit even if the secondary index requires a
deferred repair; it does not pass such a case off as a cancelled record. This
speeds up the preparation of data for training but does not change the honest boundary:
approved candidates are not yet a trained model, a remote publication
or a proof of quality.

The platform boundary for this path now distinguishes Windows and Linux/WSL
honestly. On Windows a handle-bound opening without reparse-follow and
obligatory share-mode guarantees are kept. On Linux/WSL `44.DesignConversionDomain`
pins the durable root by an open directory file descriptor, opens leaf
files through `openat`, checks `device+inode`, takes an advisory `flock` for the
mutation lease, publishes through a no-overwrite rename and flushes the directory. Therefore a
model-server scenario on Linux no longer fails at the first storage call as
"Windows-only"; it reaches the same business checks of the candidates, of the post-evaluation
state and of the DPO/local-promotion journal.

The local promotion journal has a separate Windows check of NTFS alternate
data streams: a file with a foreign stream is rejected even if its main bytes
look correct. On Linux/WSL this step is not called, because it does not
correspond to the Linux storage model; the checks of an ordinary leaf file, the
`device+inode` identity and the link count stay. Therefore the model-server path on Linux
no longer turns the absence of `kernel32.dll` into a false storage error.

The new portable contention check refers exactly to the mutation lease:
the common sidecar is opened through `DesignConversionDeterministicMutationLock`,
on Windows a dispute is recognized by the share/lock codes `32/33`, and on Linux/WSL only
by the errno `11` normalized inside the acquire path of this sidecar. This can
happen at the .NET opening of the file or at an explicit `flock` but does not extend to
foreign raw `IOException(11)`. This is not the same oracle as the Windows
delete share for a directory handle and a foreign rename. An unknown `IOException` is not
retried as "busy"; it stays a storage failure. If the model-server was cancelled
while it waits for this lease, the cancelled attempt does not write new bytes of the authority, the
DPO/local-promotion journal, the activation state or the cache, while a retry after the
lease is released passes once through the ordinary business branch.

At that Linux/WSL is not claimed as "blocks everything the same way as Windows".
A non-complying process can still do an ordinary rename over the destination.
The contract of the model-server storage in this case is this: the old verified state is
saved in `.publication-backup`, the foreign destination is not touched, our temporary
file is removed, and the call returns a storage/trust failure instead of a false successful
publication or a silent overwrite. If such a backup is discovered already after a
restart, the model-server does not consider it a live authority by the name of the file alone:
reading and the list fail closed with a message about a manual comparison, while the destination, the
backup and the foreign bytes stay on disk for the operator. An automatic cleanup is
permitted only inside the same successful publication, when the backup is still open
and is compared by identity, and the new destination is already durable.

The public reading of the status now separately closes a platform hole with
Windows-style local paths. Before, the sanitizer relied on
`Path.IsPathFullyQualified`, and under Linux/WSL this check did not recognize
`C:\tenant\...`, `C:/tenant/...`, `C:\`, `C:/` and UNC addresses as sensitive
paths. Now the status readback hashes such values regardless of the testhost
OS, keeping ordinary safe labels and the already canonical `sha256:*` refs
without extra hashing. This changes only the public form of metadata; the policy of
access to artifacts, the tenant ownership and the refs-only boundary stay the same.
The same public boundary closes POSIX forms and escaped variants:
`/tmp/...`, `/root/...`, `/home/user/...`, `\/home\/user\/...`, UNC,
Windows drive paths and `file://...` turn into stable `*:sha256:<16>`
refs. Live-local ready/health no longer publishes a logical artifact ref with the
segment `root`; a neutral stable label comes out
`artifact://pass143/live-local/render-artifacts/store`.

### What this changes in the acceptance of a DPO training by the model server on Linux/WSL

The path "bridge with the quality check → DPO trainer → cleanup of the temporary directory"
now distinguishes the life time of the lock and of the directory itself. On Linux/WSL x64
the trainer reuses a permanent service file and holds a
real system lock `flock` on it until its publication ends; the presence of the file without a
taken lock does not prevent a new launch. The bridge opens a separate descriptor of the
proven file in a temporary directory that belongs to it and can delete it
only with a confirmed cleanup of the whole directory. An ordinary checkpoint
directory keeps the service file for reuse.

The same rule of a held file descriptor now acts for the temporary and final
files of the bridge: a foreign replacement with the same bytes is not deleted after the
checking stream is closed. The measured result of this slice after the protection of the unretained
cleanup: the three former red Linux checks passed 3 of 3; the identity group
passed 6 of 6; the group of raised signal passed 9 of 9; the wide Linux set
around the DPO lock, the held files and the durable storage passed 36 of 36. This
is not a full run of the whole system. The support is claimed here only for x64; Linux
arm64 and macOS fail closed.

### Order-independent local DPO promotion readiness

The local publication of the training intake no longer depends on which
`LlmModel` were built earlier in the same testhost. The test DPO base provider
creates policy/reference/fresh-load models inside an explicit
`Initializers.UseDeterministicSeed(...)` scope, therefore the initial checkpoint
is bound to the published root seed and the model configuration and not to the
process-wide position of the weight generator.

This is not a "green shortcut": `localPromotionReady` still becomes true
only after a real evaluated DPO held-out gate. If the measured accuracy is below the
threshold of 0.90, ModelServer returns an unready local publication and claims neither
product-ready nor a remote upload.

## 5. QA / test mapping

The tests were read for the mapping but not launched in this documentation subphase.

| Test | What it checks | What it does not prove |
|---|---|---|
| `Tests/DistributedModelArchitectureTests.cs:14-50` `LocalModelRepository_UploadBuildsRemoteManifestWithTrainingProvenance` | Creates a temporary checkpoint/tokenizer, calls `UploadAsync`, checks `UnitId`, `ServerBaseUrl`, `UnitEndpoint`, the branch/run/dataset provenance and a non-empty SHA | Does not prove a network upload, remote endpoint availability, a fresh-load of the checkpoint or the quality of the model |
| `Tests/DistributedModelArchitectureTests.cs:52-92` `RemoteUnitLocator_RegistersManifestAndProxyExecutesThroughLogicalUnitContract` | Registers `RemoteUnitManifest`, performs `RemoteLogicalUnitProxy`, checks `Output == request.Input`, the predicate `REMOTE_UNIT`, the evidence `ABC123` | Does not prove remote inference, model execution or semantic processing |
| `Tests/ProjectWikiDomainTests.cs:587-617` query-planning publisher | Uses `InMemoryRemoteUnitLocator` in the project wiki publication path and checks that the published endpoint can be located | Does not prove a production locator, a remote server or a common completeness of the asset lifecycle |
| `Tests/ProjectWikiDomainTests.cs:740-769` answer-composer publisher | Likewise checks the publication of the answer-composer manifest and the endpoint lookup | Does not prove runtime serving and does not replace a fresh-load/continue-training probe |
| `Tests/DesignConversionModelServerImprovementLoopTests.cs` a long review-only Design-to-Code scenario | 100 source pairs and 200 candidates are saved, the last 196 approvals go through a public batch and give one rewrite of the authority journal | Does not prove a full suite, the quality of a model or remote runtime inference |

## 6. Anti-false-done and honest boundaries

- `RemoteUnitManifest` and a locator entry are shared transport/provenance records from `21.AgentInfrastructure/ModelServer` but not a full model lifecycle.
- `InMemoryRemoteUnitLocator` is a test/in-process implementation from `21.AgentInfrastructure/ModelServer`, not production remote server evidence.
- `LocalModelRepository.UploadAsync` computes the SHA and builds a remote manifest but does not do a HTTP/network upload in the current code.
- `RemoteLogicalUnitProxy.ExecuteAsync` returns `LogicalUnitResult<string>` with the same text that came in the input; this is not remote model inference.
- Checkpoint existence and the SHA are useful for the integrity of a file but by themselves do not prove fresh-load, continue-training, runtime inference or product quality.
- JSON/report/static the presence of a manifest must not be accepted as a proof of a trained product model.
- `25.ModelServer` is not a Level 5 `ILearningMachine`; this is a server-authority layer for repository/publication, while the locator/proxy/remote manifest transport is now taken out into `21.AgentInfrastructure/ModelServer`.

## 7. The status of the implementation

| Component | File | Status | What really works now |
|---|---|---|---|
| `IModelRepository` | `25.ModelServer/Contracts/IModelRepository.cs` | contract | Declares `LoadWeightsAsync` and `UploadAsync` |
| `IModelServer` | `25.ModelServer/Contracts/IModelServer.cs` | skeleton of a contract | Declares `PublishAsync` and `OpenWeightsAsync`; no implementation was found in 25.ModelServer |
| `IRemoteUnitLocator` | `21.AgentInfrastructure/ModelServer/Contracts/IRemoteUnitLocator.cs` | shared transport contract | Declares `LocateAsync` and `RegisterAsync`; physical owner 21, server authority remains 25 |
| `LocalModelRepository` | `25.ModelServer/Local/LocalModelRepository.cs` | partial | Opens a local fallback stream; builds a remote manifest and the SHA; does not send weights to the network |
| `InMemoryRemoteUnitLocator` | `21.AgentInfrastructure/ModelServer/Remote/InMemoryRemoteUnitLocator.cs` | full for in-memory | Validates and stores manifests in a Dictionary, returns not-found/cancel/required errors |
| `RemoteLogicalUnitProxy` | `21.AgentInfrastructure/ModelServer/Remote/RemoteLogicalUnitProxy.cs` | bootstrap/proxy | Looks for the manifest and returns `LogicalUnitResult<string>`; output equals input, confidence is always `1.0` |
| `ModelEndpointRegistry` | `25.ModelServer/Http/ModelEndpointRegistry.cs` | full for in-memory | Registers/resolves an endpoint in a Dictionary |
| `RemoteUnitManifest`, `RemoteModelConfig`, `RemoteLoraConfig` | `21.AgentInfrastructure/ModelServer/Remote/RemoteUnitManifest.cs` | shared transport DTOs | Store the endpoint/provenance/model/LoRA/tokenizer fields |

### The authoritative journal and the recoverable index of Design-to-Code

For the local results of Design-to-Code the server path trusts
`conversion-results.jsonl`: a successful append of a line to this journal is already a
fixed product fact. The neighbouring
`conversion-results.index.json` only speeds up reading and can be fully
restored from the JSONL. Therefore a refusal of the atomic replacement of the index does not roll back and
does not mask the already fixed result: the answer marks a deferred
update of the index and directly forbids claiming cross-file atomicity.

This boundary is now checked in the same way in Windows and Linux/WSL. The test code
introduces one `IOException` right before the atomic publication of the
derived index; it no longer relies on the non-portable semantics of
`FileShare`. The production path receives no new public switch:
the internal callback is absent by default, the old index is kept, the
temporary file is deleted, and the next successful record builds an up-to-date index
over all lines of the authoritative journal.

A separate portable check protects a refusal of writing
`conversion-results.jsonl` itself. It does not use `FileShare.Read`, because this
mode blocks a writer in Windows but does not have to block it in Linux/WSL.
Instead of this an internal callback throws `IOException` once right before the
journal is opened. The production path and the public API do not change: the error stays
safe and typed, the journal and the index do not change, the gate is released, and
one subsequent repetition adds the record exactly once and leaves no temporary
files.

## 9 December 2026: the path of continuing training with a teacher is declared in the inventory of ready paths

The path of continuing training with a teacher, `/api/code-documentation/supervised/continue`,
was mapped unconditionally in the same registration area as the neighbouring paths of
continuous training, but it was absent in the server's own inventory of ready paths.
The inventory is not a decoration: consumers of the ready file read it, and they treat an absence
of a path in it as an undeclared path. The client that sends by the ready
file refuses exactly like this, with the code `READY_JSON_SUBMIT_ROUTE_NOT_ADVERTISED`,
although the sign "training paths are mapped" in the same file already stood true.

Now this path is declared in both lists of the inventory on a par with the path of preference
training, the paths of evaluating a saved model and the path of readiness of continuous
training: the path itself is in the list of paths, and it is also, together with its only
request method (sending a body), in the list of paths with a method. The change is
additive: not a single existing record of the inventory is touched, no public
switches were added, the behaviour of the entry point itself did not change. With an
unconfigured continuation the entry point still refuses with its named
code, as before this edit.

The boundary of the proof. The new check goes by an ordinary product caller
that assembles the readiness inventory and asserts the presence of the path in both lists.
The sensitivity is proven by a rollback of exactly this edit: on the rollback only the
new check turns red, with the message "the path was not found in the collection". This edit
proves neither the quality of training, nor a full consumer cycle of continuing
training with a teacher, nor that the path answers with a success when the permission is
configured: it proves only that a mapped path is declared in the readiness
inventory.

## 9 December 2026. The order of steps of the continuation with a teacher: the reservation of the child slot comes after a checked non-empty plan

The receipt of the coordinator of continuing training with a teacher
(`CodeDocumentationSupervisedContinuationCoordinator.ExecuteCoreAsync`) enumerates the
performed steps in their actual order. For a fresh successful lesson this
order is: permission of the choice; a check of the admission to a new edit; assembling the request
for a start; creating the session; **opening its own choice transaction**; the training step;
accepting the candidate; publishing the checkpoint.

The reservation of the child slot stands fifth and not second, and this is not an accident of the markup.
Only an already checked non-empty executable plan of lessons has the right to take a new child
slot: the code itself says this directly by the line "Only a validated, nonempty
executable plan may reserve a new child slot". Above it stands an early return for a
fully deferred batch: when the admission of lessons deferred all rows, the coordinator
gives a receipt with the outcome `DeferredOnly`, having kept the cursor and the parent, and does not
open a transaction at all. If the reservation were made right after the permission of the choice, a fully
deferred batch would take a child slot for nothing, which is exactly what the
contract of the short lessons card forbids.

For an already accepted repetition the same step is the second one, and this is not a contradiction: there
the transaction is not created but read ready by the former reservation, and further the receipt goes
by its own branch: a check of a ready publication or a restoration of the accepted model with a
publication.

What changed on this day. The product code did not change by a single line.
What became outdated was the expectation of the network check of the entry point
(`MappedSelectorOnlyRouteReachesCoordinatorReceiptAndKeepsHostAccessControls`):
it required a reservation right after the permission of the choice, that is, described an order
cancelled by the accepted contract on deferred batches. The expectation is brought to the
actual order of the live coordinator; its other assertions are neither weakened
nor deleted: the same eight steps and the same strict comparison of the
sequence.

The boundary of the proof. Bringing a check to an already accepted contract
proves only one thing: the network receipt enumerates the steps in the order in
which the coordinator really adds them. It proves neither the quality of
training, nor a full consumer cycle of the continuation, nor the behaviour on
deferred batches and on accepted repetitions: those branches have their own checks.

## 9 December 2026. The expectations of the coordinator's checks: the order of steps and reading a failure from the receipt

The product code did not change by a single line on this day. What became outdated was the expectations of
three checks of the coordinator itself, and this is in what exactly.

The first outdated expectation is the order of steps. Two checks of a positive lesson
(`ServerConfiguredSelectorTrainsExactlyOnceAfterOpeningItsOwnTransactionFirst` and
`NewEpochWithoutSidecarsTrainsFromZeroAfterOpeningItsOwnTransaction`) required
the opening of one's own transaction to stand before the check of the admission to a new edit.
For a fresh choice this is wrong, and the code is right. There are two places of recording this step in the
coordinator, and they differ in meaning: the early one (lines 480 and 490) only
reads an already existing transaction and creates no reservation, while the late one (lines 655 and 659)
creates a new one and stands after a checked non-empty executable plan of lessons.
Therefore for a fresh choice the observed order is: parsing the choice, a check of the
admission to a new edit, assembling the request for a start, creating the session, opening its own
transaction, the training step, accepting the candidate, the publication. So it must be: otherwise a
fully deferred batch would create a reservation and hold a child slot without
performing a single update of the model; this is the contract of the short lessons card of
7 December 2026. For a resumption the same step stays early, and this is not a
contradiction: there the transaction already exists and is only read, so an accepted
repetition of the same choice is checked and returned before the admission and is not considered
outdated.

The second outdated expectation is the way of reading a failure. The check of a mismatch of the
actual optimizer settings with the admission
(`ActualTrainerLearningRateAndClippingMismatchRefuseBeforeAttachment`) required
an unsuccessful envelope of the result and took the refusal code from it. The coordinator now
gives a refusal of the execution stage by a successful envelope, while the sign of the failure, the code and the
message are put inside the receipt: the outcome `Failed`, the fields `ErrorCode` and
`ErrorMessage` (the assembly of the receipt is in lines 664–669 of the coordinator). This was done so
that the steps already passed stay visible from outside. Such a contract creates no empty permission,
and the proof of it is the entry point itself: the public sign of
success is derived from the outcome of the receipt (line 111 of the entry point file), and so is the status
code of the answer (line 318). That is, the host does not receive "all is well" on a
failed training. The expectation is brought to reading the receipt; all essential
assertions of this check are kept in full: the model did not change bit for bit, no set
of keys was added and there was no attachment, there are no gradients, the optimizer step is
zero and the records are zero, the randomness state is the same, there is no candidate file,
the session was created exactly once, and the message still requires the name of the
field that diverged.

What stayed unclosed and why. The same replacement of reading a failure in the check of
resuming the publication of an accepted lesson
(`AcceptedLessonPublicationFailureRecoversWithoutRetraining`) uncovered a separate
defect that the former expectation about the envelope had covered by itself. The receipt of this
check reports `SFT_TRAINING_STEP_FAILED` (the training step was not performed) and not the
refusal of sealing `SFT_CHECKPOINT_UNAVAILABLE` that the scenario waits for.
The instrument is the saved harness of the collapsed run: it contains only the parent
checkpoint and an empty reservation, while there are no child checkpoint, accepted parts of the
state and child weights at all; the run before the edit has exactly the same
harness, that is, the breakage precedes this edit. The cause is not in the product: the fake
executor of the series in this check is declared with five parameters, while the contract of the
series executor carries six: the optional `stepCompleted` was added last
(the file that executes training with a teacher, lines 223–230). Because of this the substitute
stopped being an implementation of the contract, the default body of the contract works, it
calls a single step, and the substitute intentionally throws an exception there, and the trainer
quenches it into a named refusal code. The consequence: the essential promises of this
check (exactly one update, an accepted candidate, a written weights file) are
unreachable now, the scenario "the training passed but the publication failed" is not
reproduced. Adjusting the expected refusal code to the observed one is forbidden here:
this would pass a broken scenario off as green. The decision on this defect is up to the
architect; along the way it is worth rereading the assertion in the comment of the contract of the
series executor that an optional last parameter changes not a single
existing substitute: for a substitute that overrode the
series it is wrong: it unbound silently.

The boundary of the proof. Bringing these expectations to the live contract proves
only one thing: the coordinator's receipt enumerates the steps in the order in which it
really adds them, and carries the outcome, the code and the message of a failure of the execution
stage inside itself. It proves neither the quality of training, nor a full
consumer cycle of the continuation, nor a resumption of the publication of an accepted lesson:
this branch stays unproven until the decision on the defect above.

## 09.12.2026 — two red checks of the unit turned out to be defects of the instrument and not of the product

Both checks lived in `Tests/DesignConversionModelServerExecutableHostTests.cs` and
turned red for their own reasons. The product code did not change by a single line;
the fingerprint of `25.ModelServer/Program.cs` before and after the work matches bit for bit
(sha256 `6b5b7346ca51804dbed74352bb7747c8c9d08c39d533fd17b35b1d8ca83dcb51`).

**The first instrument: looking a method up by one name with two overloads.** The check of the
contract of an optional nullable policy provider took the method through
`typeof(Program).GetMethod(nameof(Program.CreateLocalLoopbackHost))`. This
public entrance has two overloads: one begins with the array of process arguments, the
other with the settings of creating documentation. Reflection cannot choose one of two
by one name and throws `AmbiguousMatchException` even before the first assertion.
That is, the instrument did not check the contract at all: it broke itself. At that the contract itself
was fulfilled by both overloads: in each the provider parameter is optional,
nullable and of the same type. The repair: the overloads are enumerated by name through
`GetMethods` and the contract is checked for EACH public overload and not for one.
This is a strengthening: a violation of the contract by at least one overload now turns the
check red. Proven by a breakage within bounds: the parameter of the second overload was made
non-nullable with the default value kept, and the check failed exactly at the
place ("Nullable was expected, NotNull was received"), after which the source was returned
bit for bit.

How to recognize this defect of the instrument: the message `AmbiguousMatchException` instead of a
failed assertion; a failure in `System.RuntimeType.GetMethodImpl` in the stack trace;
`GetMethod(имя)` (that is, with a name) without a list of parameter types next to a product entrance that
has overloads. The sign that this is the instrument and not the product: the check
fails BEFORE any assertion and not on a comparison of the expected with the actual.
A dangerous trap: the temptation to "take at least some one overload" by an exact
list of types; then the check is green again, but the second signature stays without
coverage, and an obligatory or non-nullable provider in it will pass unnoticed.

**The second instrument: an outdated settings harness.** The check
`ProgramCreateLocalLoopbackHost_LocalEvaluatorTrueOwnsExactRootUntilApplicationStopping`
expected true from the sign of a local independent preference evaluator. The sign
becomes true only if the composition of continuous training asks for it, and that one
takes it from the plan of the composition; the plan is created only in the state "enabled" of the settings
parser. The parser requires values to be present: every obligatory one is read
through `ReadRequired` and fails closed when absent, after which the state
"enabled" does not come and there is no plan at all. Since the harness was written
eight values became obligatory that the dictionary of the harness did not set: the
identification of the storage model (the identifier and the version) and six values of the
compatibility of the execution environment (five hashes and the compatibility key). The repair:
the dictionary of the harness is supplemented by exactly these eight values in a permitted form:
the slugs of the model only by lowercase letters, digits and a hyphen, the hashes by 64 lowercase
hexadecimal characters, the compatibility key of lowercase letters, digits, a hyphen, an
underscore and a dot. The assertion of the check did not change, the expectation stayed
true, the settings parser was not bypassed.

How to recognize this defect of the instrument: the check fails on `Assert.True` of a sign
that is switched on only by a whole state of the settings, and at that not a single
message of a refusal is visible outside, because the parser fails closed and silently
gives the state "disabled". The way of sorting it out is not to guess but to take from the
live parser the full list of obligatory keys and subtract from it what the
harness sets; the difference is the cause. The right method is to count the keys
programmatically by the calls of `ReadRequired` and `ReadBounded*` in the loader
`ContinuousLearningModelServerConfigurationLoader` and not by eye over the list of
declared names: there are noticeably more declared names than obligatory ones, and some
values are optional or keep the default value in the absence of a PAIR of
values (the passports of the creation and evaluation profiles behave so).

The common lesson of both cases: a red check is not yet the fault of the product. Before
changing the product, one has to answer whether the check fails on a comparison of the expected with the
actual (then look at the product) or breaks earlier, on reflection, on the
harness, on the settings (then it is the instrument). Weakening an assertion, changing an
expectation from true to false or bypassing the settings parser is forbidden in such a case:
this would hide both defects and deprive the checks of their meaning.

What this work does NOT prove: neither the quality of training, nor the work of the local
independent preference evaluator in practice: the harness only brings the settings to the
state in which the composition recognizes the evaluator as requested. A full run of all
checks of the project was not made here either: the measurement went over three classes of the unit.
