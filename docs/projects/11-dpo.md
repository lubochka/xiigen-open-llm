# 11.DPO - implementation documentation

`11.DPO` is the infrastructure of Direct Preference Optimization: it teaches the policy model to prefer the good answer `chosen` to the bad answer `rejected` relative to the frozen/reference model. In human terms this is like training an editor by pairs: "such an answer is better, such a one is worse", but the fact of one pair or one JSONL file by itself does not yet prove that the editor works well for real users.

The input data of the project are preference pairs, token tensors and masks. A training step returns `DpoMetrics` and publishes a linked pair: the weights of the policy model `dpo_policy_step_000001.bin`, then the metrics `dpo_step_000001.json`. The changing path is available only with a permission issued by the server boundary. Important: `11.DPO` is not a ready product model, not a source of decisions on which answers to consider good or bad, and not `ILearningMachine`; this is low-level training infrastructure. The calling side still answers for the admissibility of the data, the manifest, the registry of versions, the promotion, the repeated load and a separate evaluation.

## The exact CodeDocumentation material: RP01.01A

`DpoBatch` by default keeps the profile `legacy-full-sequence-mean-v1`: the average next-token log-prob over the full sequence. The server CodeDocumentation producer explicitly chooses `segmented-byte-BPE-v2` and passes `DpoExactPairMaterial`, both masks of real tokens and both masks of response targets. The public `EvaluateAverageNextTokenLogProbability` keeps the former average.

For a non-negative fractional legacy mask the score is a weighted average: `sum(mask * logP) / sum(mask)`. `BackwardLogProbs` uses the same weights and denominator: the contribution of a target equals `mask / sum(mask)`. Zero targets give no contribution; with a zero sum the backward pass stays empty. Binary legacy masks and binary response masks of the exact profile keep the former derivatives. This is an agreement of the derivative; by itself it does not prove a gain in the model quality.

For the exact profile the original `x`, `y+`, `y−` pass a strict UTF-8 roundtrip. Every non-empty segment is encoded separately: `p=Encode(x)`, `a+=Encode(y+)`, `a−=Encode(y−)`; the sequences equal `concat(p,a)`. No `Compact`, added space, EOS or truncation. The answer mask marks the positions `promptLength ≤ j < realLength`; `logits[j−1]` predict `ids[j]`. The first and the last token of the answer enter the SUM log-prob, the prompt and the right padding are excluded from the direct targets. The prompt stays the context and a participant of the gradient chain. Backward for this profile also uses the sum, without a division by the number of answer tokens.

The unchangeable carrier binds the raw strings, the fingerprint of the existing admission, the state of the tokenizer, the versions material/framing/objective, the lengths, the IDs and the masks by one digest. The digest itself does not give the right to train. `Step`, `StepMany`, `StepVector` and `EvaluateMany` separate the tensors from a changeable caller and check the profile, the binding, the whole IDs and the capacity of both models before forward; the changing entrances do this before the trainer permit. An unknown/absent version, an incomplete carrier, a wrong mask, a foreign admission or changed IDs give `DPO_EXACT_MATERIAL_INVALID`; an excess of the context gives `DPO_EXACT_MATERIAL_CAPACITY_EXCEEDED`. These refusals do not truncate the material and do not substitute `[0]`.

The checks of `DpoExactPairMaterialTests` use synthetic models and temporary directories: a contrast after 480 characters, Unicode/CRLF/spaces, the BPE boundary of segments, masks, independent finite differences, early refusals and mutations of the caller inside the permit callbacks. They check the engineering contract and not an improvement of the Student. RP01.01B still owns the full contract of the LoRA recipient, the state and the reporting of the objective; RP01.01C owns ordinary generation. The scientific result stays `NOT_MEASURED`.

### RP01.01B/A: the stable objective and the saved version

The exact profile uses the objective `response-sum-softplus-signal-weighted-v3`. For the margin `m` the loss equals `max(0,-m)+log1p(exp(-abs(m)))`; log1p is computed with compensation of rounding in double, while a very small tail is kept directly. The derivative is computed without subtracting one from the rounded sigmoid: for `m≥0` it is `-exp(-m)/(1+exp(-m))`, for `m<0` it is `-1/(1+exp(m))`. Therefore a negative margin of `-100` gives a loss of about 100, while the positive `20` and `100` keep a representable positive loss and a negative gradient.

`StepVector` applies for every exact pair **one and the same** multiplier `normalizedWeight × VectorSignal` to the reported `Loss` and the derivative. `Step`, `StepMany` and `EvaluateMany` use the same stable scalar objective without the teaching-vector multiplier, keeping the former averaging over the batch. The legacy profile keeps the former loss, average and vector reporting. Material/framing stay v2; the new objective identity enters the digest of the carrier.

`DpoMetrics.ObjectiveVersion` is written by the existing trainer serializer for a homogeneous exact set and is read from the ordinary metrics JSON. Legacy and a mixed set receive null; the field is absent when null, therefore the legacy JSON keeps the former form. This is the identity of the metric, not a check of the compatibility of the objective with a restored optimizer/RNG. `DpoObjectiveConsistencyTests` checks tails, finite differences, real entrypoints, JSON readback and the multiplier by the actual AdamW moments. The isolated project-LoRA fixture checks the direction of the preference, a change of only the permitted adapter keys and the immutability of base/reference. The full production allowlist/state/journal/reopen contract RP01.01B and the ordinary RP01.01C stay open; the scientific result is `NOT_MEASURED`.

### RP01.01B/B-C: the real recipient of LoRA and the continuation of the state

In the exact path of CodeDocumentation `DpoProjectLoraRecipient` builds the bindings from the `AdapterParameters` of the actually installed `LoraLinear`, then finds their canonical keys through `GetCheckpointParameterEntries`. What is checked: slots/config, unique A/B, the full composition of base + allowed adapters, an exact match of the active policy parameters with the allowed objects and an independent frozen reference. The check is repeated around the permit, before the optimizer and before the publication. AdamW receives exactly these objects. The generic constructor and the legacy trainer keep the former behaviour.

Import and export permit only allowed moment keys with a matching shape; sparse moments stay sparse. The check passes before the first RNG restore. `DpoExecutionProfile` binds the actually checked exact batch with the tuple material/framing/objective and the full allowed map; the bundle passes this identity to the existing writer. `DpoContinuationProof` issues the canonical manifest owner after disk/address/hash/readback and binds the profile, the optimizer bytes, the RNG and the source identity. A substitution of labels by the caller does not create a proof. An external continuation and a locally captured preparation rollback use different existing entrances of restoration; the latter does not require an external source proof.

The former step snapshot, the AdamW/RNG rollback and the publication transaction are used. Isolated narrow checks confirm an allowed-only update, a frozen base/reference, an early refusal of flags/base moments, a sparse state, a publication failure rollback and a real v5 continuation. They do not measure the usefulness of training. The full crash/power-loss experiment and the ordinary RP01.01C were not performed; Student `NOT_MEASURED`, Astra `NOT_PERFORMED`. The version field in metrics by itself still does not prove the compatibility of the state.

## 1. UML and the data flow

```mermaid
classDiagram
    class DpoPair {
        +string Prompt
        +string Chosen
        +string Rejected
    }
    class DpoTrainerPairAdmission {
        +DpoPairSideAuthorKind ChosenAuthor
        +DpoPairSideAuthorKind RejectedAuthor
        +bool HasPaidExternalModelSide
        +string ContentFingerprintSha256
        +string IssuerName
    }
    class AdmittedDpoPair {
        +DpoPair Pair
        +DpoTrainerPairAdmission Admission
    }
    class DpoTrainerPairCustoms {
        +CreateAdmitted(...) AdmittedDpoPair
    }
    class DpoDatasetRow {
        +DpoPair Pair
        +DpoTrainerPairAdmission? Admission
    }
    class DpoDataset {
        -ReadOnlyCollection~DpoDatasetRow~ _rows
        +int Count
        +IReadOnlyList~DpoDatasetRow~ Rows
        +Load(string path) DpoDataset
        +Shuffle(int? seed) IEnumerable~DpoPair~
        +this[int i] DpoPair
        +GetRow(int i) DpoDatasetRow
    }
    class DpoBatch {
        +Tensor ChosenIds
        +Tensor RejectedIds
        +Tensor ChosenMask
        +Tensor RejectedMask
        +DpoTrainerPairAdmission? Admission
    }
    class DpoTrainer {
        -LlmModel _policy
        -LlmModel _reference
        -AdamW _optimizer
        -string _checkpointDir
        +Step(DpoBatch batch, int step) DpoMetrics
        +StepMany(IReadOnlyList~DpoBatch~ batches, int step) DpoMetrics
        +EvaluateMany(IReadOnlyList~DpoBatch~ batches, int step) DpoMetrics
        +StepVector(IReadOnlyList~DpoVectorBatch~ batches, int step) DpoMetrics
    }
    class DpoMetrics {
        +int Step
        +float Loss
        +float ChosenReward
        +float RejectedReward
        +float RewardMargin
        +float Accuracy
    }
    class DpoVectorBatch {
        +DpoBatch Batch
        +float[] TeachingVector
        +float Weight
    }
    class LlmModel {
        +Forward(Tensor ids) Tensor
        +Parameters()
        +ZeroGrad()
    }
    class AdamW {
        +Step(parameters, lr)
    }
    class Tensor {
        +Data
        +Shape
        +Grad
    }

    DpoDataset --> DpoDatasetRow : stores JSONL rows
    DpoDatasetRow --> DpoPair : preserves legacy pair surface
    DpoDatasetRow --> DpoTrainerPairAdmission : optional sidecar admission
    DpoTrainerPairCustoms --> AdmittedDpoPair : issues admitted pair
    AdmittedDpoPair --> DpoPair : preserves raw strings
    AdmittedDpoPair --> DpoTrainerPairAdmission : carries provenance admission
    DpoPair ..> DpoBatch : external tokenization creates tensors
    DpoBatch --> DpoTrainerPairAdmission : optional phase-1 transport slot
    DpoBatch --> DpoTrainer : chosen/rejected ids and masks
    DpoTrainer --> LlmModel : compares policy and reference log-probs
    DpoTrainer --> AdamW : updates policy parameters
    DpoTrainer --> DpoMetrics : returns metrics and publishes artifact pair
    DpoVectorBatch --> DpoBatch : wraps batch with teaching vector weight
    DpoTrainer ..> Tensor : reads ids/masks and writes logits gradients

    note for DpoPair "FULLY IMPLEMENTED\nJSONL shape: Prompt, Chosen, Rejected.\nSource metadata is absent now."
    note for DpoTrainerPairAdmission "PHASE 1 + TRAINER DOOR ARE READY\nThe authors of the sides, paid-side flag,\nissuer and SHA-256 of the raw text.\nMutating trainer entrances are protected 3/3."
    note for AdmittedDpoPair "PHASE 1 IS READY\nCarries a poor pair and the matching admission\nfrom DpoTrainerPairCustoms."
    note for DpoTrainerPairCustoms "PHASE 1 IS READY\nThe only factory of admission in 11.DPO.\nDoes not accept a separate paid bool."
    note for DpoDatasetRow "THE DATASET PHASE IS READY\nA pair + nullable admission.\nDoes not claim trainable."
    note for DpoDataset "FULLY IMPLEMENTED + ADMISSION\nLegacy rows admission null;\nexact-case authors/issuer mint customs admission;\nRows is a read-only snapshot."
    note for DpoBatch "FULLY IMPLEMENTED + SLOT\nDTO with chosen/rejected token ids,\nmasks of the shape [1,T] and nullable admission.\nMutation requires admission."
    note for DpoTrainer "PARTIAL AS TRAINING INFRA\nAdmission door + permit before weights.\nThe manifest, the registry and the evaluation stay outside."
    note for DpoMetrics "FULLY IMPLEMENTED\nStores loss/rewards/margin/accuracy\nof one step or of an average batch set."
    note for DpoVectorBatch "FULLY IMPLEMENTED\nWraps DpoBatch with a teaching vector\nand a weight for StepVector."
    note for LlmModel "EXTERNAL DEPENDENCY\nPolicy is updated, reference compares."
    note for AdamW "EXTERNAL DEPENDENCY\nMakes an optimizer step over the policy parameters."
    note for Tensor "EXTERNAL DEPENDENCY\nCarries ids/masks/logits gradients."
```

| Class | What it does | Status |
|---|---|---|
| `DpoPair` | Describes one preference pair: prompt, chosen, rejected. | Full DTO, without metadata |
| `DpoPairSideAuthorKind` | Types the author of every side of the pair: the user, the local model, the open teacher, a deterministic generator or a paid external model. | Contract of phase 1 |
| `DpoTrainerPairAdmission` | Stores the authorship of chosen/rejected, the derived paid-side flag, the issuer and the SHA-256 fingerprint of the exact UTF-8 bytes of the three strings; the trainer uses stable error codes for the fail-closed door. | Contract of phase 1 + enforcement on the mutating trainer entrances |
| `AdmittedDpoPair` | Carries `DpoPair` together with the matching admission issued by the customs. | Contract of phase 1 |
| `DpoTrainerPairCustoms` | Creates an admitted pair from three raw strings, two author enums and an issuer; derives the paid-side presence itself. | Factory of phase 1 |
| `DpoDatasetRow` | Carries a legacy `DpoPair` next to a nullable `DpoTrainerPairAdmission` if the JSONL line contains a full passport. | Dataset prerequisite, not a trainability claim |
| `DpoDataset` | Loads legacy JSONL as pairs with `Admission=null`; maps an exact-case full `chosenAuthor`/`rejectedAuthor`/`admissionIssuerName` through `DpoTrainerPairCustoms`; the public `Rows` gives a read-only snapshot. | Full loading utility + admission-aware sidecar |
| `DpoBatch` | Stores token ids and masks for the chosen/rejected sequences; the nullable `Admission` carries the passport, but null is permitted only for read/evaluation/legacy transport. | Full DTO + transport slot |
| `DpoTrainer` | Before a mutation requires a non-paid pair admission and a server mutation permit, then computes the loss/gradients, makes an optimizer step and publishes the pair "weights + metrics". | Working training infrastructure with a trainer admission door, not a full life cycle of a product model |
| `DpoMetrics` | Passes loss, reward margin and accuracy. | Full metrics DTO |
| `DpoVectorBatch` | Adds a teaching vector and a weight to `DpoBatch` for the weighted path. | Full auxiliary DTO |
| `LlmModel` | The Policy/reference model from `03.TransformerModel`. | External project |
| `AdamW` | The optimizer from `04.TrainingLoop`. | External project |
| `Tensor` | TensorCore ids, masks, logits gradients. | External project |

### Simulations of the UML connections

| Connection | Example input | What happens | Expected result | What must not be claimed |
|---|---|---|---|---|
| `DpoDataset -> DpoDatasetRow` | Legacy JSONL: `{"Prompt":"p1","Chosen":"c1","Rejected":"r1"}` | `Load(path)` reads a non-empty line, stores `DpoPair` and sets `Admission=null`. | `Count=1`, `ds[0].Prompt="p1"`, `ds.GetRow(0).Admission=null`. | It must not be claimed that the JSONL has already trained a model. |
| `DpoDataset -> DpoTrainerPairCustoms` | JSONL with `Prompt`, `Chosen`, `Rejected`, `chosenAuthor`, `rejectedAuthor`, `admissionIssuerName` | Only an exact-case full trio author/issuer launches the customs; duplicate and wrong-case core/admission fields, partial, unknown enum, numeric author and corrupted JSON fail closed. | `DpoDatasetRow.Admission` carries the authors, the issuer, the paid-side flag and the fingerprint of the same raw strings. | It must not be claimed trainable for a paid side: the loader reads the passport, while the trainer door refuses before a mutation. |
| `DpoTrainerPairCustoms -> AdmittedDpoPair` | `question`, `chosen`, `rejected`, two `DpoPairSideAuthorKind`, `issuerName` | The factory checks null, a blank issuer and an unknown enum, keeps the raw strings in `DpoPair`, computes a length-framed SHA-256 and derives the paid-side flag from the sides. | `AdmittedDpoPair.Pair` and `Admission` correspond to one payload. | It must not be claimed that the passport itself replaces the server mutation permit. |
| `DpoPair -> DpoBatch` | `Prompt="p"`, `Chosen="4"`, `Rejected="5"` | In the current project tokenization/batching is done by external code; `DpoDataset` does not build tensors itself. | `DpoBatch` with `ChosenIds`, `RejectedIds`, masks comes out. | A batching that `DpoDataset` does not have must not be ascribed to it. |
| `DpoBatch -> DpoTrainerPairAdmission` | `Admission=null` or a passport from `AdmittedDpoPair` | The slot carries the passport next to the tensors and stays nullable for legacy/evaluation paths. | A missing passport at a mutating trainer entrance gives `DPO_PAIR_ADMISSION_MISSING`; a paid side gives `DPO_PAIR_ADMISSION_PAID_MODEL_SIDE`. | `EvaluateMany` must not be considered admission enforcement: this is a read-only path. |
| `DpoBatch -> DpoTrainer` | `ChosenIds=[1,2,3]`, `RejectedIds=[4,5,6]`, masks all 1, a legal non-paid `Admission` | `Step` first checks the pair admission, then the server mutation permit, then computes the policy/reference log-probs. | Returns `DpoMetrics` and publishes artifacts only after both doors. | One batch must not be considered a proof of user quality or of the lifecycle of a version. |
| `DpoTrainer -> LlmModel` | The trainable and the reference `LlmModel` | The reference model gives an unchanged original score; the trainable one receives the back propagation of the error. | The parameters of the trainable model pass an optimizer step and are saved into a binary file. | Readiness of the registry, of promotion or of a repeated load must not be claimed: this is the responsibility of the calling side. |
| `DpoTrainer -> AdamW` | Gradients after `BackwardLogProbs` | `_optimizer.Step(_policy.Parameters().Where(parameter => parameter.Value.RequiresGrad), lr: _learningRate);` passes to the optimizer only the parameters of the trainable model for which the gradient is permitted. | Only these parameters are updated; then `_policy.ZeroGrad()` clears their gradients. | The frozen parameters of the trainable model and the whole reference model are not updated. |
| `DpoTrainer -> DpoMetrics` | `margin=0.3` | The loss function is computed as `-log(sigmoid(margin))`, accuracy = `1`. | The metrics are returned and published after the weights file as the second part of the result of the step. | The metrics of the training set do not prove an improvement on held-out data. |
| `DpoVectorBatch -> DpoBatch` | `Weight=2`, a teaching vector with active slots | `StepVector` normalizes the weight and strengthens the gradient through `VectorSignal`. | Weighted metrics and an optimizer step. | It must not be claimed that a teaching vector is a semantic oracle. |
| `DpoTrainer -> Tensor` | ids/mask shape `[1,T]` | `LogProbs` reads the logits, the mask skips padding; `BackwardLogProbs` writes the logits grad. | Only unmasked positions are taken into account. | The masks must not be ignored when the loss is described. |

## 2. Algorithms without code in plain language

### Algorithm A: the JSONL shape through `DpoPair`

Imagine a training card: a question is on one side, two answers are on the other, a good one and a bad one. `DpoPair` stores only these three strings.

**The signatures and the data types:**

```csharp
public record DpoPair
// Fields: Prompt:string, Chosen:string, Rejected:string
// Example: Prompt="What is 2+2?", Chosen="4", Rejected="5"
```

The current algorithm:
1. The DTO accepts `Prompt`, `Chosen`, `Rejected`.
2. The default value for every field is an empty string.
3. The DTO has no `source`, `metadata`, `near_miss_reason`, `domain`, `quality_label` or another provenance field.

Branches and limits:
- If the JSONL contains only three fields, all three are kept.
- If the project needs source metadata, it has to be added by a separate future work order; the current code does not store it.

What it does NOT do:
- Does not check the quality of the pair.
- Does not prove that rejected is a real near-miss negative.
- Does not contain tokenizer output.

Status: a full DTO of the current minimal JSONL form.

### Algorithm A0.1: the quarantine of old three-field DPO sets

The old files `experiments-v2/INTERNAL-TRAIN-READY-V191/results/**/dpo-pairs-normalized.jsonl`
contain only `Prompt`, `Chosen` and `Rejected`. They stay a useful
historical base: from them one can understand which pairs were already built and how many
rows there were in former experiments. But after `DpoTrainerPairAdmission` appeared these
files must not be silently fed into the mutating trainer: they have no authorship of the sides,
no issuer and no license decision on the source.

The live quarantine lies in
`training-data/legacy-dpo-artifact-quarantine/2026-08-30/`. The main manifest
has the status `BASELINE_ONLY_COLD_START_FOREST`; the fields `training_allowed` and
`semantic_publication_allowed` equal `false`. The registry
`legacy-three-field-datasets.jsonl` lists 61 such files, 37,647 non-empty
lines, the SHA-256 of every file and the human reason: this is a historical
cold-start base and not training material.

There is only one way back into training: to rebuild the rows through
`DpoTrainerPairAdmission`, an explicit `side authorship` and `licensing gate`. An old
JSONL is not promoted in hindsight even if it can be read through
`DpoDataset.Load`.

### Algorithm A1: the admission of a pair and the trainer door

`DpoTrainerPairAdmission` is the passport of the origin of a pair and not the decision itself
to train a model. It fixes two sides of authorship, the issuer and the fingerprint
of the content. The fingerprint is computed as SHA-256 over the versioned domain separator
`DPO_TRAINER_PAIR_ADMISSION_CONTENT_SHA256_V1` and the three length-framed UTF-8
fields `prompt`, `chosen`, `rejected`. The strings are not trimmed and not normalized:
one space, a line break or a swap of roles change the hash.

**The signatures and the data types:**

```csharp
public enum DpoPairSideAuthorKind
public sealed record DpoTrainerPairAdmission
public sealed record AdmittedDpoPair
public static class DpoTrainerPairCustoms
public static AdmittedDpoPair CreateAdmitted(
    string question,
    string chosen,
    string rejected,
    DpoPairSideAuthorKind chosenAuthor,
    DpoPairSideAuthorKind rejectedAuthor,
    string issuerName)
```

The current algorithm:
1. The public factory accepts three raw strings, the authors chosen/rejected and the name of the issuer.
2. `null` in any text string is rejected before the fingerprint.
3. An empty or whitespace-only `issuerName` is rejected, because such a passport
   cannot be linked with a responsible boundary.
4. An unknown enum value is rejected on each side separately.
5. `HasPaidExternalModelSide` is derived only from the two enum values; the caller does not
   pass a separate boolean.
6. `AdmittedDpoPair` returns a poor `DpoPair` with raw strings and the matching
   `DpoTrainerPairAdmission`.

The phase boundary as of 28.08.2026:
- the contract, the optional slot and the admission-aware dataset loader are ready;
- protected trainer entrances: `3/3` (`Step`, `StepMany`, `StepVector`);
- filled product bridges: `5/5`;
- the old `DpoBatch` with `Admission = null` stay valid for legacy read and
  `EvaluateMany`, but the mutating trainer entrances refuse before the permit;
- `DpoDatasetRow` can store the passport next to the legacy `DpoPair`, but this does not
  make the row permitted for training;
- stable refusal codes enforced in trainer door:
  `DPO_PAIR_ADMISSION_MISSING` and `DPO_PAIR_ADMISSION_PAID_MODEL_SIDE`.

What it does NOT do:
- Does not turn `DpoDatasetRow.Admission` into a trainability flag.
- Does not migrate legacy JSONL into admission automatically.
- Does not declare a pair train-allowed only because an admission was created.
- Does not replace the server mutation permit: a valid passport without
  `DpoMutationAdmissionCapability` still receives the old mutation-denied
  refusal.

Status: the contract of the origin of a pair + the dataset prerequisite + the trainer admission
door are ready for the mutating entrances; the full lifecycle of a trained product
model is still outside `11.DPO`.

### Algorithm B: `DpoDataset.Load(string path)` and `Shuffle(int? seed)`

`DpoDataset` is like a folder with preference cards: it reads the cards from a file, keeps the order and can give a shuffled copy for training.

**The signatures and the data types:**

```csharp
public static DpoDataset Load(string path)
public IEnumerable<DpoPair> Shuffle(int? seed = null)
public DpoPair this[int i] => _rows[i].Pair
public IReadOnlyList<DpoDatasetRow> Rows { get; }
public DpoDatasetRow GetRow(int i)
// Input of Load: the path to the JSONL
// Output of Load: DpoDataset with Count, a legacy indexer and sidecar rows
```

The current algorithm of `Load`:
1. Reads all lines of the file through `File.ReadAllLines(path)`.
2. Drops the blank/whitespace lines.
3. First parses every remaining line as a JSON object.
4. Enumerates the properties of the object by hand: a duplicate `Prompt`/`Chosen`/
   `Rejected`/`chosenAuthor`/`rejectedAuthor`/`admissionIssuerName` and
   case-insensitive matches with a wrong case fail closed.
   Unrelated extension fields stay permitted.
5. If there is not a single field `chosenAuthor`, `rejectedAuthor`,
   `admissionIssuerName`, the line stays legacy: it is deserialized into `DpoPair`,
   and `DpoDatasetRow.Admission` equals `null`.
6. If a part of the trio of admission metadata is present, the loader fails closed:
   a partial authorship is not completed by guesses.
7. If all three fields are present, the loader requires string author names, a string
   issuer and exact-case raw `Prompt`/`Chosen`/`Rejected`.
8. An unknown enum, a numeric author, a blank issuer, conflicting core text casing or
   corrupted JSON fail closed.
9. A full admitted row is created through `DpoTrainerPairCustoms.CreateAdmitted`;
   the loader does not create a training admission by hand.
10. Saves a private snapshot into a one-time `ReadOnlyCollection`: `Rows`,
    `Count`, the indexer and `Shuffle` read one coherent collection, but the caller
    cannot change the list by a downcast.

The current algorithm of `Shuffle`:
1. Creates `Random(seed)` with a given seed or an ordinary `Random()`.
2. Copies only legacy-compatible `DpoPair` from `_rows`.
3. Does a Fisher-Yates shuffle from the end of the list to the beginning.
4. Returns the copy without mutating the original `_rows`.

Branches and limits:
- An empty file gives `Count=0`.
- Blank lines are ignored.
- A seed makes the shuffle reproducible.
- An out-of-range indexer is not intercepted by hand; the standard exception of the list works.
- A paid external side can be loaded and studied through `Admission`, but the loader
  has no property `IsTrainable` and does not replace the future trainer refusal.
- Batching/tokenization are not implemented in `DpoDataset`.

What it does NOT do:
- Does not turn strings into tensors.
- Does not validate the semantic quality of chosen/rejected.
- Does not create a train/eval split.

Status: a full loading and shuffle utility but not a batching pipeline.

### Algorithm C: `DpoBatch` sets the role of tensors and masks

`DpoBatch` is no longer text cards but a prepared package of numbers: the tokens of the good answer and of the bad answer separately, plus masks, so that padding does not affect the loss.

**The signatures and the data types:**

```csharp
public record DpoBatch
// Input fields:
// ChosenIds: Tensor [1,T], RejectedIds: Tensor [1,T]
// ChosenMask: Tensor [1,T], RejectedMask: Tensor [1,T]
// Output: a DTO for DpoTrainer.Step/StepMany/EvaluateMany
```

The current algorithm:
1. `ChosenIds` contains the token IDs of the preferred answer as a `Tensor`.
2. `RejectedIds` contains the token IDs of the rejected answer as a `Tensor`.
3. `ChosenMask` and `RejectedMask` put `1` for real tokens and `0` for padding.
4. `DpoTrainer.LogProbs` uses the mask with a shift of 1: the position `i+1` determines whether the target token is counted.

Branches and limits:
- If a mask position equals `0`, the token is not added to the log-prob average.
- If all mask positions after the shift equal `0`, `LogProbs` returns `0`.
- The code does not store the raw prompt text inside `DpoBatch`.

What it does NOT do:
- Does not tokenize itself.
- Does not guarantee the same length of chosen/rejected; this is the responsibility of the creating code.
- Is not a checkpoint or a training report.

Status: a full DTO for the tensor path.

### Algorithm D: `DpoTrainer.Step(DpoBatch batch, int step)`

This is the heart of DPO: the trainer compares how much the policy prefers chosen to rejected, but does this relative to the reference, so as not to consider any change good automatically.

**The signatures and the data types:**

```csharp
public DpoMetrics Step(DpoBatch batch, int step)
// Input: DpoBatch batch, int step
// Output: DpoMetrics { Step, Loss, ChosenReward, RejectedReward, RewardMargin, Accuracy }
```

The current algorithm:
1. Checks `batch.Admission`: a missing admission throws
   `DPO_PAIR_ADMISSION_MISSING`, a paid chosen/rejected side throws
   `DPO_PAIR_ADMISSION_PAID_MODEL_SIDE`.
2. Requests the server mutation permit (`DpoMutationAdmissionCapability`). Before the permission is
   issued, when the capability has a declared owner, the boundary compares this owner with the
   set of weights that will actually change: the fingerprint is assembled from the live identity of
   the parameter objects of the recipient, the identity of the frozen reference and the names of the binding keys
   (`MutatedWeightsIdentity`). A contradiction of the declarations is refused by a named code,
   `DPO_TRAINER_DECLARED_OWNER_OVER_FOREIGN_WEIGHTS` or
   `DPO_TRAINER_WEIGHTS_CLAIMED_BY_ANOTHER_OWNER`, before any change of the weights. The half of the comparison
   "owner → set of weights" acts within one admission lease, the half "set of weights →
   owner" is common to the issuer instance; therefore a second honest pass of the same project with a
   reloaded model goes through, while a substitution of the overlay of a foreign project inside one lease does not.
   The details and the honest boundaries: `docs/COMPONENT-INTERFACES.md`, the section on comparing the owner at the
   boundary of changing live weights, the update of 13 November 2026.
3. Computes `refChosenLogP` and `refRejectedLogP` through the frozen/reference model.
4. Computes `polChosenLogP` and `polRejectedLogP` through the trainable policy model.
5. Computes `chosenReward = Beta * (polChosenLogP - refChosenLogP)`.
6. Computes `rejectedReward = Beta * (polRejectedLogP - refRejectedLogP)`.
7. Computes `margin = chosenReward - rejectedReward`.
8. For legacy computes `loss = -log(sigmoid(margin) + 1e-8)`; for exact the stable `softplus(-margin)` from RP01.01B/A above.
9. The gradient margin mathematically equals `sigmoid(margin)-1`; the exact branch computes it by stable formulas without cancellation. In `StepVector` the loss and the gradient of the exact profile receive the same `normalizedWeight × VectorSignal`.
10. Does backward with `chosen_upstream = Beta × gradMargin` and the opposite `rejected_upstream = -Beta × gradMargin`.
11. Calls `_optimizer.Step(_policy.Parameters().Where(parameter => parameter.Value.RequiresGrad), lr: _learningRate);`: only the parameters of the trainable model for which the gradient is permitted get into the step. The frozen parameters and the reference model are not updated; after the step `_policy.ZeroGrad()` clears the accumulated gradients of the trainable model.
12. If after this mutation the operation fails before the finished publication of the pair of
    checkpoint files, the trainer returns the state of the trainable model in
    memory and the state of `AdamW` to the snapshot before the attempt. The snapshot covers the base
    parameters, the parameters of the attached LoRA adapters, the sign `RequiresGrad`,
    the gradients and the accumulated gradient estimates with the AdamW step counter. The reference
    model does not change.
13. Creates `DpoMetrics`.
14. Fully writes the temporary files of the weights and the metrics, then publishes `dpo_policy_step_*.bin` first and `dpo_step_*.json` last.

Branches and limits:
- `Accuracy=1`, if `margin > 0`; otherwise `0`.
- `Beta` is fixed as `0.1f`.
- The reference model is not passed to the optimizer and is not updated.
- Both final files form the result of one step; a lone weights or metrics file is considered an unfinished publication.
- The admission of the pair is checked before the server permission to change the model, before the
  optimizer or the random generator changes and before the files are published.
- One and the same live trainable model `LlmModel` cannot perform two
  changing DPO steps at the same time even with different publication numbers: the protection local
  to the process rejects an overlap before the snapshot and the file reservation.
- A rollback of the live state is performed only while the publication is not finished. If
  both final files are already written and then the release of the reservation fails,
  the weights are not rolled back: the published checkpoint is already the
  authoritative result.
- The snapshot of this slice does not store the state of the random generator inside
  LoRA/Dropout; an exact numeric repetition is proven for the deterministic path of
  training, including LoRA with `Dropout=0`.

What it does NOT do:
- Does not create DPO pairs.
- Does not create a manifest and does not register the published version.
- Does not promote a version, does not load it anew and does not launch an evaluation on a held-out sample.
- Does not restore a process after a shutdown and does not save the state of the
  optimizer or of the random generators into a durable checkpoint.
- Does not prove a user-facing improvement without a separate evaluation.

Status: one working training step, but without the full lifecycle of a trained product model.

### Algorithm E: `StepMany`, `EvaluateMany` and `StepVector`

These methods extend one step: `StepMany` averages several batches, `EvaluateMany` computes the metrics without an update, `StepVector` adds a weight and a teaching vector signal.

**The signatures and the data types:**

```csharp
public DpoMetrics StepMany(IReadOnlyList<DpoBatch> batches, int step)
public DpoMetrics EvaluateMany(IReadOnlyList<DpoBatch> batches, int step)
public DpoMetrics StepVector(IReadOnlyList<DpoVectorBatch> batches, int step)
public sealed record DpoVectorBatch(DpoBatch Batch, float[] TeachingVector, float Weight = 1f)
```

The current algorithm of `StepMany`:
1. If the list is empty, throws `ArgumentException`.
2. Before any permit/mutation/artifact pass checks the admission of all
   batches; valid-first/bad-later does not change the weights and does not publish artifacts.
3. If there is one batch, delegates to `Step`, which holds the same door again.
4. For several batches computes rewards/loss/margin for each.
5. Scales the gradient through `1 / batches.Count`.
6. Makes one optimizer step and returns the average metrics.

The current algorithm of `EvaluateMany`:
1. An empty list is forbidden.
2. Computes the same rewards/loss/margin.
3. Returns the average metrics.
4. Does not require a pair admission, because it does not call the back propagation of the
   error, the optimizer step and the publication of files.

The current algorithm of `StepVector`:
1. An empty vector batch list is forbidden.
2. Before any permit/mutation/artifact pass checks
   `vectorBatch.Batch.Admission` for the whole collection.
3. Normalizes the weights through the sum of `Math.Max(0.01f, Weight)`.
4. Computes `VectorSignal`: an empty vector gives `1`, active slots strengthen the signal up to the clamp `[1,2]`.
5. Multiplies the gradient by the weighted vector signal.
6. Makes one optimizer step and publishes the linked pair of weights and metrics files.

Branches and limits:
- Empty lists are an error.
- A missing or paid admission at `Step`/`StepMany`/`StepVector` fails before the permit
  request and before the weights change.
- `EvaluateMany` does not save the JSON metrics and does not check the admission.
- `StepVector` does not prove that the teaching vector is semantically right; it only changes the weighting.

What it does NOT do:
- Does not conduct a full training run orchestration.
- Does not choose a held-out validation set.
- Does not perform a fresh-load/continue-training probe.

Status: working auxiliary training/evaluation paths with honest lifecycle gaps.

### Algorithm F: `DpoMetrics`, what the fields prove and do not prove

The metrics are a thermometer of one step and not a health certificate of the whole system. They show loss/reward/margin in a concrete run.

**The signatures and the data types:**

```csharp
public record DpoMetrics
// Step:int, Loss:float, ChosenReward:float, RejectedReward:float,
// RewardMargin:float, Accuracy:float
```

The current algorithm:
1. `Step` carries the step number that the caller passed.
2. `Loss` shows the DPO loss for a pair or an average set.
3. `RewardMargin` equals `ChosenReward - RejectedReward`.
4. `Accuracy` equals `1`/`0` for a single step or the average fraction for many/vector paths.
5. `CheckpointPublication` serializes the DTO into a temporary JSON file and publishes it after the weights file.

Branches and limits:
- In `Step` the accuracy is binary.
- In `StepMany`/`StepVector` the accuracy can be an average fraction.
- The metrics do not contain CPU/RAM, a dataset hash, a checkpoint path or a model manifest.

What it does NOT do:
- Does not prove that the user scenario became better.
- Is not a weights file and does not prove that the linked checkpoint file successfully passed a repeated load.
- Does not replace an evaluation report.

Status: a full metrics DTO of the current trainer path.

## 3. Short code references with an explanation

### `DpoPair`: the minimal JSONL form without metadata

`11.DPO/Models/DpoPair.cs:3-8`

```csharp
public record DpoPair
{
    public string Prompt   { get; init; } = "";
    public string Chosen   { get; init; } = "";
    public string Rejected { get; init; } = "";
}
```

> Why it matters: this is the current contract of a DPO row. It confirms the presence of prompt/chosen/rejected but also proves the absence of source metadata in the current DTO.

### `DpoDataset.Load`: JSONL loading, the admission sidecar and the blank-line filter

The current source: `11.DPO/DpoDataset.cs`.

```csharp
var rows = File.ReadAllLines(path)
    .Where(l => !string.IsNullOrWhiteSpace(l))
    .Select(ParseRow)
    .ToList();
```

> How it works: a legacy line stays `DpoPair` with `Admission=null`. A line
> with a full `chosenAuthor`/`rejectedAuthor`/`admissionIssuerName` receives
> `DpoDatasetRow.Admission` only through `DpoTrainerPairCustoms`. `Prompt`,
> `Chosen`, `Rejected` and the admission trio are accepted only in exact case:
> duplicate or wrong-case known fields fail closed, unrelated extension
> fields are ignored for compatibility. This is not batching: tensors appear
> later, outside `DpoDataset`.

### `DpoDataset.Shuffle`: a reproducible shuffle

The current source: `11.DPO/DpoDataset.cs`.

```csharp
var rng  = seed.HasValue ? new Random(seed.Value) : new Random();
var copy = _rows.Select(row => row.Pair).ToList();
for (int i = copy.Count - 1; i > 0; i--)
{
    int j = rng.Next(i + 1);
    (copy[i], copy[j]) = (copy[j], copy[i]);
}
```

> Why it matters: the shuffle works on a copy, therefore the original dataset is not mutated. A seed gives a repeatable order for tests but is not a proof of the quality of the data.

### `DpoTrainer.Step`: the policy/reference comparison and the reward margin

The current source: `11.DPO/DpoTrainer.cs`, the methods `Step`, `LogProbs` and
`ForwardPolicyLogProbs`. The reference model scores both answers without a graph of
gradients. The trainable model creates separate graphs for the preferred and
the rejected answer. The reward of every side measures the deviation of the trainable
model from the reference one, and the difference of the rewards becomes the argument of the loss function.

> Why it matters: direct preference optimization compares not only two answers
> but also the change relative to the frozen original model. This confirms
> the formula of one step but not the quality on a held-out sample.

### `DpoTrainer.Step`: the gradients, the optimizer and the publication of the result

The current source: `11.DPO/DpoTrainer.cs`, the methods `Step`,
`BackwardLogProbs`, `ExecuteWithPublication` and
`CheckpointPublication.Publish`. The opposite signs of the gradient strengthen the
preferred answer and weaken the rejected one. The optimizer receives only
the parameters of the trainable model with a permitted gradient. After the weights change
the trainer publishes the binary file of the policy model and then the JSON metrics file.

> What this proves: a successful changing step leaves a linked pair of weights and
> metrics. What it does not prove: the calling side still has to create a manifest,
> register and promote the version, load it again and check it on
> held-out data.

### `LogProbs`: the masks and the shift to the next token

The method `DpoTrainer.ComputeLogProbs` in `11.DPO/DpoTrainer.cs`.

```csharp
for (int i = 0; i < t - 1; i++)
{
    float maskVal = mask.Data[i + 1];
    if (maskVal == 0f) continue;

    int targetId = (int)ids.Data[i + 1];

    // LogSoftmax of the row i
    float maxVal = float.NegativeInfinity;
    for (int j = 0; j < v; j++)
        if (logits.Data[i * v + j] > maxVal)
            maxVal = logits.Data[i * v + j];

    float logSumExp = 0f;
    for (int j = 0; j < v; j++)
        logSumExp += MathF.Exp(logits.Data[i * v + j] - maxVal);
    logSumExp = MathF.Log(logSumExp);

    float logP = logits.Data[i * v + targetId] - maxVal - logSumExp;
    sum += logP * maskVal;
    cnt += maskVal;
}
```

> Why it matters: the loss is computed over the next token and skips padding through the mask. If this branch is forgotten, the document will falsely describe DPO as a comparison of the whole sequence without masking.

### `CheckpointPublication`: a consistent pair of weights and metrics

The current source: `11.DPO/DpoTrainer.cs`, the nested class
`CheckpointPublication`. The method first fully writes and flushes both temporary files to
disk. The proof of ownership links the cleanup with a concrete
file object. Then the weights file is moved to the final place first
and the metrics file last; the presence of both final parts means a
finished publication of the step.

> What this proves: the low-level trainer saves not only the metrics but also
> the weights of the policy model. What it does not prove: the manifest, the registry, the promotion,
> a repeated load, the continuation of training and the quality on a held-out sample.

## 4. QA, tests and honest gaps

For this update of 23 August 2026 the project `11.DPO` was built without errors and
warnings, and all 30 target tests of `DpoTrainerTests` passed. This is a narrow
check of the trainer; it does not replace a full run of the whole system.

| Test file | What it covers | What this proves | What it does not prove |
|---|---|---|---|
| `Tests/DpoDatasetTests.cs:20-47` | `Load` count and the preservation of fields. | JSONL lines turn into `DpoPair`, the fields are not lost. | Does not prove the quality of the preference data. |
| `Tests/DpoDatasetTests.cs:49-75` | An empty file and blank lines. | `Count=0` for an empty file, blank lines ignored. | Does not prove batching/tokenization. |
| `Tests/DpoDatasetTests.cs:77-117` | Seeded shuffle and an out-of-range indexer. | The shuffle is repeatable with a seed, contains all items; the indexer throws the standard exception. | Does not prove a train/eval split. |
| `Tests/DpoTrainerPairAdmissionTests.cs`, dataset loader admission tests | Legacy rows expose `Admission=null`; complete exact-case author/issuer rows mint customs admission; duplicate/wrong-case known fields and partial/unknown/corrupt rows fail closed; a paid side stays readable; a legacy trainer mutation fails with a missing admission. | The dataset prerequisite is ready, the public `Rows` is read-only and does not break Count/indexer/Shuffle; the trainer door does not let a legacy row train a model without a passport. | Does not prove a full suite or the quality of the data. |
| `Tests/PoorDpoPairConstructionGuardTests.cs` | Roslyn semantic census of direct `DPO.Models.DpoPair` construction sites: unqualified, qualified, `global::`, type alias, namespace alias, cross-file global alias, target-typed return/local/property initializer. | New product training sites outside the customs fail by the guard; the translation held-out must be non-training with `Admission=null`; the external experiment is counted as a historical prohibited/non-product but not as a legal training allowance; the actual repo census compiles all scanned source trees, and a DPO-like unresolved/null/error type fails fast, so that diagnostics do not become a false negative. | Does not prove the quality of the data or a full suite. |
| `Tests/DpoTrainerTests.cs`, tests of the main metrics of a step | The contracts of the step number, the loss function, accuracy and the difference of rewards. | One step returns consistent metrics. | Does not prove an improvement of user behaviour. |
| `Tests/DpoTrainerTests.cs`, tests of the publication | The JSON metrics are read, the binary weights file loads, temporary files do not stay after a success. | The trainer publishes a linked pair of files and the checkpoint weights file is fit for loading. | Does not prove the registration, the promotion or the quality after a load. |
| `Tests/DpoTrainerTests.cs`, tests of repetitions and conflicts | An existing or incomplete pair, a parallel attempt and a busy reservation stop before an unwanted mutation. | A repetition does not overwrite the published result and releases its own reservation. | Does not prove the whole life cycle of a version beyond the trainer. |
| `Tests/DpoTrainerTests.cs`, the test of a repeated preference | Several steps and a change of the difference of rewards in a synthetic example. | The trainable model really changes in a controlled check. | Does not prove the quality on an independent held-out sample. |
| `Tests/DpoTrainerTests.cs`, trainer pair-admission door tests | A missing admission for `Step`/`StepMany`/`StepVector`, a paid chosen/rejected, a legal success, `StepMany`/`StepVector` valid-then-bad atomicity, a null nested vector batch before the permit, a failure before an observable permit, a valid admission without/revoked permit, a read-only `EvaluateMany`, an authorless stop of the external historical experiment. | The protected mutating trainer entrances are closed `3/3` before permit/optimizer/RNG/artifacts; a valid passport does not replace the server mutation permit. | Does not prove a full suite, bridge correctness beyond focused manifests or a user-facing improvement. |
| `Tests/CapabilityResultTranslatorAndDeeperModelTests.cs`, the integration single step | The tokenizer, the model and the data package go through one training step. | The integration path returns reasonable metrics and publishes the result of the step. | Does not prove the readiness of a user function from beginning to end. |

Honest gaps:
- A full run of the whole system was not performed in this narrow check of the trainer.
- `DpoDataset` does not do tokenization/batching.
- `DpoPair` does not store source metadata.
- `DpoDatasetRow.Admission` is not a trainability flag; the mutating trainer
  entrances additionally require a non-paid passport and the server mutation permit.
- `DpoTrainer` saves the weights and the metrics but does not create a manifest, does not register and does not promote a version.
- There is no proof of a user-facing improvement without a downstream evaluation.

## 5. Links with the neighbouring projects

| Neighbouring project | Link | Honest boundary |
|---|---|---|
| `00.TensorCore` | Gives `Tensor`, gradients and tensor operations. | Tensor math is not DPO quality evidence. |
| `03.TransformerModel` | Gives `LlmModel` policy/reference and logits. | The presence of a model does not prove a trained product capability. |
| `04.TrainingLoop` | Gives the `AdamW` optimizer. | An optimizer step does not replace an evaluation report. |
| `10.LoRA` | Connected as a project dependency. | `DpoTrainer` itself works with `LlmModel` in the current code; LoRA wiring is not an obligatory part of `Step`. |
| The upper training contour and `25.ModelServer` | Checks the data and issues a valid permission to change the model. | The low-level trainer accepts the permission but does not decide the questions of the license, the origin and the split of the samples itself. |
| The calling life cycle of the model | Creates a manifest, registers and promotes a version, loads it again and conducts an evaluation. | The pair of the trainer's files is the input of this contour and not a proof of its completion. |

### How the batch approval of candidates is linked with DPO

The batch approval of runtime candidates lives above `11.DPO`: it does not change
`DpoTrainer`, does not add new tensors and does not make a training step. Its role is
to prepare a safe input for a future training intake. Every candidate
first stays a review-only row in the local Design-to-Code journal; then a
server-permitted boundary approves the list of candidates atomically. Only
after this the approved handoff can become a source of `chosen/rejected` data
for the low-level DPO trainer.

The boundary matters for honesty: if one request in the batch is bad, not a single candidate
becomes a training one; if the batch is successful, the order of the results matches the
order of the requests, and the storage leaves evidence on the number of approvals and on
one rewrite of the journal. Before a mutation it checks the whole batch and uses one
snapshot of the real post-evaluation state-store. The limits are 256 requests and 256 KiB of
total serialized UTF-8 metadata. A cancellation acts until the atomic replacement of the
authority file; after it the commit is considered to have taken place, while a recoverable failure of
the index or of the custody tail is marked as a deferred repair and not as a false refusal.
For the journal this means one initial scan before the mutation and not more than one
reconciling scan after the commit; the outer post-evaluation state-store is read at that
by one common snapshot, while the journal is rewritten exactly once.
This speeds up the preparation of the data but is still not
a proof of an improvement of the policy model: only the
following train/fresh-load/continue/evaluation lifecycle can give such a claim.

On Linux/WSL this DPO intake can now go through the same durable storage
layer as Windows. The lower boundary `DesignConversionHandleBoundDirectory`
no longer stops the execution with the message "Windows only": it pins the
root folder through a directory descriptor, opens files relative to it, does not
follow symbolic links, checks `device+inode`, publishes without
overwriting a foreign final name and flushes the directory to disk after a change
of the namespace.
This does not make a DPO model trained; this only removes the platform plug
because of which Linux/WSL did not get to the real checks of the post-evaluation and
local-promotion storages.

The storage of the material of a candidate is the same kind of preparatory layer above
`DpoTrainer` and not the training step itself. It holds a private service envelope
that links a JSONL authority record with the material of the candidate before the promotion.
On Windows this envelope still goes through the existing
`SecureLocalFileBoundary`: the ACL, the ban on reparse transitions and the check of the
identity of the open descriptor stay the same. On Linux/WSL a string path is no longer
considered a proof of ownership: the root of the service storage, `stage` and `committed`
are held open, the prepared file is read as an ordinary name with the rights of
the owner only, without a symbolic link and without additional hard links,
while `Commit` publishes it into `committed` through a cross-directory rename without
an overwrite and a flush of both directories to disk. When WSL `/mnt/c` returns
`EINVAL` on `renameat2(RENAME_NOREPLACE)`, the code uses the fallback path proven by a probe,
`linkat` + `unlinkat`: the final name is created without an overwrite,
a collision returns `EEXIST`, after the original name is removed one
ready file with the same file identity stays. On a v9fs mount of a Windows disk
the POSIX rights are not considered a separate proof of "owner only" ownership,
therefore the code does not pretend that
`0777 uid=0` from WSL is a private Linux model; there the protection is still
given by the held directories, the ban on following links, the identity of the file and the
single hard link. Therefore a symbolic link,
a directory instead of a file, an extra hard link, a substitution of the root and a collision on the
final name fail closed and keep the foreign object as evidence. This
changes only the way of protecting the service envelope on Linux/WSL; the hash of the receipt,
the schema, the JSONL authority journal and the agreements on the identity of the candidate's material do not
become different.

For the DPO local-promotion journal this is especially important: Windows checks that the
journal file has no foreign NTFS alternate data streams, while Linux/WSL does not call
this Windows DLL at all. This is not a switching off of the common protection. On Linux
an ordinary leaf file without symlink-follow, a stable `device+inode` and the
single hard link are already checked; NTFS streams are simply not the Linux risk
that should block training.

An important boundary of honesty: Linux does not promise a Windows-style ban on a foreign rename.
If a non-complying process puts a foreign file on the destination during
the publication, the old verified state is already saved in `.publication-backup`, the new
temp is removed, the foreign destination stays untouched, and the DPO storage returns a
trust error. The next inventory no longer raises such a backup into the
live state automatically: after a restart the name of a backup file by itself does not
prove that our transaction created it. The code keeps the destination and the backup
as evidence and requires a manual comparison. In an ordinary successful publication the cleanup
can remove only the backup that is still bound to the open,
identity-checked handle of this same operation and only after a durable flush of the
new destination.

The post-evaluation state-store received the same honest `/mnt/c` path without a change of
the Windows semantics. On v9fs `renameat2(RENAME_NOREPLACE)` can return
`EINVAL`, therefore a same-directory publication does not fall into "Linux unsupported" but
goes over to a strict `linkat` + `unlinkat` fallback inside the held directory:
it does not overwrite a taken name, checks the same `device+inode`, expects a
link count of `2` before the unlink and `1` after it, and flushes both directory metadata
changes. Recovery after a crash window is permitted only for the exact same identity
and a valid state payload; a foreign temp, another inode, another size or a backup
without a live link stay fail-closed evidence. On `/mnt/c` POSIX owner-only
privacy is not claimed, because v9fs can show `0777 uid=0`; there the
boundary is given by retained handles, no-follow open, identity and link count.

The inventory now has a name-only preflight: before leaf handles are opened and
before recovery it counts only persisted state/backup names. If the quota is already
exceeded, the store returns a bounded failure without opening the third state leaf and
without launching the cleanup. This matters for the DPO intake: a storage failure stays a
deterministic safety boundary and not a side mutation when a
directory is read.

The check of this change is not a full DPO green. On the current diff isolated
WSL evidence showed a point check of Linux UTF-8 validation 1 of 1 and the whole
class of the post-evaluation state-store 122 of 122. The next pair-store slice removed the
late WSL failure at the training-intake pair-store/corpus stage: the final
combined WSL run through the live source-isolated after-core harness passed 11 of
11: the resolver 7 of 7, host integration 3 of 3 and the same exact concurrent corpus
replay 1 of 1. This is still not a full corpus/DPO suite green and not a proof of the
quality of a trained model.

The training-intake DPO pair-store on WSL `/mnt/c` has a separate, intentionally narrow
rule. The common `FileDpoPairStore` still fails closed on v9fs if the
file system does not prove a Linux owner-only boundary for lock/state. Only the
product path of the DesignConversion training intake moves the pair-store from the
artifact-root into a native Linux state storage: an explicit
`NativeStateRootOverride` from the host/live-local options has priority, otherwise
`XDG_STATE_HOME` and then `$HOME/.local/state` are used. `/tmp` is not a
production default; it is permitted only as an explicitly passed root of a test
process. A deterministic manifest with the binding of the
artifact-root identity/fingerprint to the native pair-store root, device/inode, the
effective user, the filesystem type and the WSL machine/distro identity stays in the artifact-root but without pair
records. If a legacy in-artifact pair directory already contains bytes, the code considers
this split-brain/migration debt and fails closed before a record into the native store.
The native root is separately forbidden on `9p`, `drvfs` and `v9fs` even with a non-standard
mount point; the first race of the manifest after the native root is created accepts
only an exact binding.

The evidence and the debt on this slice are separated intentionally. WSL Ubuntu 24.04 net9
confirmed the native state root under `/tmp/pair-store-final-xdg.6PFkPB`: the directories of the
pair-store were `0700`, the service files `0600`, the cleanup confirmed the absence of
this temporary root after the run. The Windows after-core run executed 4 of 11
discovered rows: 3 passed, the exact concurrent corpus replay failed, 7 WSL-only
rows were skipped. A separate regression harness over five DPO/pair-store
families executed 155 rows, 142 passed, 13 failed; three point refusals
repeated on the base control commit
(`4aecdeabc2ab660b3905a03374a72ea68b84b17d`). Therefore this record closes
only the narrow WSL relocation/integration slice and keeps Windows/concurrency and the
old regression debt as separate work.

### The lock of publishing a DPO checkpoint on Linux/WSL

`DpoTrainer` uses a small service file before the publication of the pair
"policy checkpoint + metrics". Windows keeps the former contract:
a new file, a held descriptor, a lock of a byte range and a deletion through
the same descriptor.
Linux/WSL x64 uses another contract: the service file is permanent and is reused
by the next launch. The presence of the name by itself does not mean active work.

The Linux trainer opens the held parent directory without following a link,
then calls `openat` for the service file with `O_RDWR|O_CREAT|O_NOFOLLOW|
O_CLOEXEC` and the rights `0600`. `fstat` must confirm an ordinary file, one
hard link and a size of not more than 4 KiB. After this an independent file
descriptor receives the system lock `flock(LOCK_EX|LOCK_NB)` and stays
open until the end of the
publication and of the internal cleanup of the step. The release is done only by `LOCK_UN` and
closing; the trainer never deletes the Linux service file by name.

The bridge with the quality check holds its own descriptors of the accepted temporary and
final files until a success or a rollback. Before a deletion it opens the name again
through the held descriptor of the parent, compares the device and the number of the file
object (`device+inode`), the number of links and the checksum with the long-held
file and only then calls `unlinkat` and `fsync`. A foreign substitution,
a symbolic link, an additional hard link or a moved directory
are kept, and the operation fails closed. The support is proven only for Linux/WSL
x64. If the lease has no live held file descriptor, Linux keeps the
file and the directory as an understandable cleanup debt, because one path, the former
`device+inode` and the same hash no longer prove ownership after a possible
substitution. Linux arm64, macOS and unknown systems do not use this `stat` layout.
This corrects a safe publication and cleanup but does not prove the quality or the
readiness of a trained model.

## 6. Checks against false readiness

- JSONL presence is only the presence of preference rows, not evidence of training.
- `dpo_policy_step_000001.bin` and `dpo_step_000001.json` together are the result of a step; one file without the other means an unfinished publication.
- The presence of the pair of files does not yet prove the creation of a manifest, the registration, the promotion, a repeated load or the quality on a held-out sample.
- One successful `Step` does not prove that the user behaviour improved.
- A DPO utility becomes trainable infrastructure only when there are real chosen/rejected data, policy/reference models, a checkpoint/export/import path, manifest/locator and an evaluation.
- A deterministic or synthetic test setup must not be passed off as a product DPO-authoring authority.
- `11.DPO` is not `ILearningMachine`; the training boundary here is at `DpoTrainer` and not at the logical hierarchy.

## 7. The table of the implementation status

| Component | File | Status | What really works now |
|---|---|---|---|
| `DpoPair` | `11.DPO/Models/DpoPair.cs` | Full DTO | Stores `Prompt`, `Chosen`, `Rejected`; metadata/source fields are absent. |
| `DpoDatasetRow` | `11.DPO/Models/DpoDatasetRow.cs` | Dataset prerequisite | Stores `DpoPair` and a nullable `DpoTrainerPairAdmission`; does not contain a trainability flag. |
| `DpoDataset.Load` | `11.DPO/DpoDataset.cs` | Full utility + admission sidecar | Legacy JSONL receives `Admission=null`; an exact-case full author/issuer trio creates an admission through the customs; duplicate/wrong-case/partial/unknown/corrupt rows fail closed; unrelated extension fields are ignored. |
| `DpoDataset.Shuffle` | `11.DPO/DpoDataset.cs` | Full utility | Does a Fisher-Yates shuffle of a copy of `DpoPair`; a seed gives a repeatable order and does not mutate `_rows`. |
| `DpoBatch` | `11.DPO/Models/DpoBatch.cs` | Full DTO + nullable admission transport | Stores `ChosenIds`, `RejectedIds`, `ChosenMask`, `RejectedMask` as `Tensor`; `Admission=null` is permitted for legacy/evaluation but not for a mutating trainer step. |
| `DpoTrainer.Step` | `11.DPO/DpoTrainer.cs` | Full for one low-level step + admission door | Before permit/optimizer/artifacts requires a non-paid admission, then computes the scores of the trainable and the reference model, the loss function and the gradients, makes an optimizer step and publishes the weights with the metrics. |
| `DpoTrainer.StepMany` | `11.DPO/DpoTrainer.cs` | Full for a step over a list of batches + atomic admission prevalidation | Before permit/mutation checks the admission of the whole collection, then averages several batches, scales the gradients, makes one optimizer step and publishes the linked pair of files. |
| `DpoTrainer.EvaluateMany` | `11.DPO/DpoTrainer.cs` | Full evaluation utility | Computes the average metrics without backward/update/save and does not require an admission. |
| `DpoTrainer.StepVector` | `11.DPO/DpoTrainer.cs` | Weighted training utility + admission door | Before permit/mutation checks the nested `DpoVectorBatch.Batch.Admission` of the whole collection, then adds vector-based weighting; does not prove the semantic correctness of teaching vectors. |
| `DpoMetrics` | `11.DPO/Models/DpoMetrics.cs` | Full DTO | Stores `Step`, `Loss`, `ChosenReward`, `RejectedReward`, `RewardMargin`, `Accuracy`. |
| `DpoVectorBatch` | `11.DPO/DpoTrainer.cs` | Full DTO | Stores `DpoBatch`, `TeachingVector`, `Weight` for `StepVector`. |

## 8. Summary for Luba

`11.DPO` already contains a real low-level mechanism of a training step: preference pairs, an admission-aware loader of JSON lines, a tensor package, a fail-closed trainer admission door, a comparison of the trainable and the reference model, the difference of rewards, the loss function, the back propagation of the error, an optimizer step and the publication of the pair "weights + metrics". The dataset prerequisite is ready: legacy lines stay without an admission and are read/evaluate-only, complete author/issuer lines receive a passport sidecar, and the guard keeps product training construction behind `DpoTrainerPairCustoms`. The honest status: product bridges with an admission are now `5/5`, protected trainer entrances `3/3`, but this is still the infrastructure of preference training and not a finished trained product model. To claim that the behaviour really improved, the calling side must supplement this pair with a manifest and a record in the registry, promote the version, load it anew, check the continuation of training and conduct an independent evaluation on held-out data.

## 9. Where the preference pairs for training must live

`11.DPO` stays the mathematical and file consumer of admitted pairs: it trains on what has already passed the external admission but does not choose the domain, the teacher and the canonical address of the set itself. For domain sets the canonical address is now set by `14.ContinuousLearning`: `training-data/dpo/<domain>/<design-pattern>/<version>/pairs` inside the repository.

This matters for the rule "the reference of a paid model does not become a side of a pair by itself". The reference can be a measuring target, while DPO pairs must be generated and saved as a separate set that can be reread, checked, reused and improved. The current slice adds a safe address and connects the existing `FileDpoPairStore` to this address; it does not create the pairs themselves, does not write a manifest and does not prove the quality of training.

The next slice must write a manifest and real DPO bytes at this address, while the slice checkpoint/weights must save the weights of the model next to an explicit passport of the version, so that training continues from disk and does not start anew every time.

## 10. The convergence monitor: what it really computes

> **A note of 01.11.2026 (the executor of transfers), added by appending; the text
> above did not change.** In the sections above the convergence monitor
> (`11.DPO/DpoConvergenceMonitor.cs`) was absent altogether, while its declaration called
> its parameter the window of a moving average. This is an inaccuracy, and it is corrected in the
> comments without a change of behaviour: the type has neither a buffer of losses nor
> any averaging.

**What it does.** Every call "is it time to stop" is one comparison of the
current loss with the loss of the previous call. The parameter `windowSteps` is the
**observation interval**, that is, how many optimizer steps the calling side
passes between two questions; inside it is used in exactly one place:
it is added to the counter `StepsTaken`, that is, it serves as an account of the steps passed and
not as an averaging window. The threshold is compared with the absolute difference of two neighbouring
observations.

**The main consequence for the calling side.** The first call only remembers the
initial loss, and an answer "yes" needs two stable comparisons in a row, therefore
the earliest possible "yes" is the **third** call. If the caller asks the monitor
once per observation interval, a "yes" is first possible at the step "three intervals", and a
step budget smaller than three intervals switches the check off entirely. With a budget of
exactly three intervals the "yes" comes at the last step and does not save a single
step, therefore a real shortening of the run begins with the budget "three intervals
plus one step". Measured by execution on the intervals 1, 2, 7, 25 and 331: the first
shortening budgets are 4, 7, 22, 76 and 994.

**Who calls it.** Two production consumers: a thin wrapper
`DefaultLogicalCapabilityTrainer.ConvergenceMonitor`
(`18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:264`) that is
used by the training loop in
`18.CapabilityTraining/LlmIngredientLogicalUnits.cs:1461`, and the bridge of policy
checkpoints of the design conversion domain
(`44.DesignConversionDomain/DesignConversionDpoPolicyCheckpointBridge.cs:6194`).
Since 1 November 2026 the bridge **reports to the diagnostics journal** before the first step when
its setting makes the detection of convergence unreachable, instead of staying silent
(`ConvergenceDetectionIsUnreachable` and `TraceUnreachableConvergenceDetection` in the same
file). The training loop in project 18 gave no such sign: **historically,
before 01.11.2026; the current state is described in the second note below**. A threshold of 0 in the bridge
means an intentional switching off of the check and causes no warning; in the loop of
project 18 a threshold of 0, on the contrary, makes the stop impossible, because the comparison
"the change is less than zero" is never true.

### A note of 01.11.2026, the second record (the executor of transfers): the second consumer is cured, and it had two illnesses

> Added by appending; the text above did not change except for the mark "historically" on
> one phrase that this edit made no longer true.

**What changed in the code.** The training loop in the skill training project
(`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`) now gives exactly one human-readable sign
before the first step if its setting looks
tuned for an early stop but cannot stop. There were two
illnesses there, and each has its own sign:

1. **Unreachability with a short budget.** The sign
   `ConvergenceDetectionIsUnreachable` (lines 797–803) is computed only from
   the setting (the threshold is not zero, the interval is not less than one, the budget is not greater than three
   intervals) and intentionally does not look at whether the monitor object was created. Otherwise it
   would silently disappear together with the monitor with a zero threshold.
2. **A dead check with a zero threshold.** The sign
   `ConvergenceDetectionIsDisabledByZeroThreshold` (lines 810–812) is a separate
   case and not a particular kind of the first: the comparison "the change is less than zero" is false for
   any pair of observations, including two equal losses, because zero is never less than
   zero. With a zero threshold the monitor is no longer created at all (line 1563),
   as with the neighbouring consumer, so that two consumers of one mechanism say
   the same thing about zero.

The order is strict: with a zero threshold only the sign of zero speaks (lines 829 and
846), because reporting unreachability where convergence is
switched off altogether means making noise about two different things from one setting.

**Why this is stronger here than in the bridge.** The step budget of this unit is strictly
limited by the contract: from 1 to 5 (`MinimumSupportedMaxStepCount` and
`MaximumSupportedMaxStepCount`, lines 697 and 699). Therefore **with an observation
interval of two and above the check of convergence is dead with any permitted
budget**: not "may be unreachable" but always dead, by arithmetic.
Measured by execution over the whole permitted space (budgets 1..5 ×
intervals 1..30, 150 settings): exactly **two** settings shorten the run,
the interval 1 with the budget 4 and the interval 1 with the budget 5; there are **zero** settings with an interval of two
and above that shorten the run.

**The present production behaviour and not an edge case.** The record of a preference
training request has its own default values: budget 1, interval 25, threshold
0.002 (lines 576–578). There are three production callers, and **only one passes
the interval** (`18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:2298` takes
it from the settings key `dpo.convergence_window_steps`, by default 1). The two others
(`14.ContinuousLearning/Training/DpoTrainingExecution.cs:446` and
`25.ModelServer/DesignConversion/DesignConversionDpoTrainingHandoff.cs:405`)
do not pass the interval at all, so they take 25, so their check of convergence is
**dead forever**. The default setting of the record itself is dead too.

**An independent confirmation of the rule of three questions from the side of the product.** This is not a
conclusion of the oracle: the product's own test
`LogicalDpoTrainingUnit_ConvergenceStopsBeforeConfiguredMaximum`
(`Tests/LlmIngredientLogicalUnitTests.cs:775`) with the interval 1 and the budget 5
asserts exactly `DpoStepCount == 3` (line 803). The product itself documents the
rule from which the defect follows.

**The zero threshold in the tree.** There is no settings key for the threshold at all;
there is only the key of the interval, therefore the threshold can come only from code. Not a single
production caller passes a threshold, not a single test gives zero here. A zero
threshold is met in the tree only in the settings of the bridge and only in tests, and there it
is handled deliberately. At that the check of the settings of this unit lets zero through
intentionally: it rejects only a non-numeric value, a negative one and an interval
less than one (lines 897–899). Therefore zero is left a lawful value and not
turned into a refusal: a refusal would break the accepted contract and contradict the
neighbouring consumer.

**The edit is observably neutral.** Proven by execution: the former loop (the monitor was
always created) and the present one perform the same number of
steps with a zero threshold on all 150 settings; there are zero that diverge. Only knowingly
dead questions disappear: there were 27 of them over the whole space, and not one of them ever
answered "yes". The reported number of steps is taken from a local variable (line
1655), and the monitor's own account is not read anywhere in this file.

**What this record does not prove.** There is no measured training experiment exactly on this
consumer. The ground of the edit is the same evidence of experiment seventy-eight
plus the removal of an obvious logical error of detection. No speed-up or improvement of
training is promised here.

### A note of 01.11.2026, the third record (the executor of transfers): a separate field of the unscaled loss, which has no reader yet

> Added by appending; the text above did not change in a single line.

**What was wrong, and this was measured on live code.** In the vector path the contribution of every
pair is multiplied by the normalized weight. On the branch of **exact** pairs the loss is
additionally multiplied by the density of the teaching vector
(`11.DPO/DpoTrainer.cs:1006`, the branching `IsExact(batch) ? scaledWeight :
vectorWeight`; the normalized weight is on line 940, the one multiplied by the density is on
944). At that the reward of the preferred answer, the reward of the rejected one, the margin and the share of
right ones (lines 1007–1010) are accumulated on the **pure normalized weight**. So the loss is
scaled differently from every quantity next to which it is printed, and differently
from itself on the neighbouring path. And the stop guard compares exactly the loss with an **immovable**
threshold, therefore the threshold turned out to depend on the density of the vector,
that is, on a property of the data and not on the course of training.

**What was added.** The field `DpoMetrics.UnscaledLoss` is the same objective function of a step
accumulated **without** the density multiplier: the contribution of every row is multiplied only by
its normalized weight. The existing field `Loss` **did not change** either in name or in
value.

**Why the accumulation is row by row and not by dividing the ready sum.** The
unscaled loss **cannot** be obtained by dividing the weighted sum by the average density:
with different density values in one batch such a division gives
another number. The counterexample of the contract, checked by a number
(`Tests/ExperimentFixes/oracle-dpo-unscaled-loss.ps1`, panel 1): row weights of
one half, densities one and two, losses two tenths and eight tenths give a
weighted loss of **0.9**, a right unscaled one of **0.5**, while a division by the
average density gives **0.6**. The error is one tenth, that is, twenty percent of the right quantity.
An amendment of the audit of 02.11.2026: the former 40% was an error of the verbal computation; the
numbers 0.9/0.5/0.6 and the row-by-row formula UnscaledLoss are kept.
Therefore the sum is accumulated row by row, **before** the individual scaling of a row
(`11.DPO/DpoTrainer.cs`, the second sum next to the first), and **does not branch** by the
exactness of the pair: both branches are computed in the same way, therefore the branch of exact pairs and the ordinary
branch become comparable with each other.

**An honest boundary that explains why the defect lived until the audit.** On a **homogeneous**
batch the forbidden division gives a **right** answer (panel 2 of the same program).
Therefore the error is not visible at all: it appears only with a different density in one
batch. Having read "divide by the average density", one can fail to notice for years that the
trick works only on homogeneous data.

**An empty value and zero are different things.** The field is declared optional and
is skipped at writing when it is absent, by the same trick as `ObjectiveVersion`.
**Empty** means "was not computed": for example, a receipt written before this
edit. **Zero** means "computed and equal to zero". Writing an unknown quantity
as zero means lying in the direction of "zero was spent", and such a number is read as a
measured fact. This is the same lesson as in the edit on the origin of the numbers of the actual
consumption.

**The field is filled on all four producing paths, and this is not a formality.**
The single step, the group step, the evaluation and the vector path. On the first three
there is no density multiplier at all, therefore the unscaled quantity there **equals** the
ordinary one. Filling it is still obligatory: leave the field empty where there is no
density, and the stop guard that reads the new field **would stop
stopping the training** on these paths altogether. That is exactly why four paths and not
two branches of one path.

**The compatibility of the written receipts is kept, and this was checked.** A receipt
is written by the ordinary `JsonSerializer.Serialize` (`11.DPO/DpoTrainer.cs`, the record of the
temporary metrics file). A former receipt without the field is read, gives an empty
value and is written back **by the same bytes**; a new one contains the field and also
passes the circle. Not a single existing check fixes either the bytes or the composition of the
fields of a receipt: the body with eleven fields in the checks of the training endpoint
is the answer of the endpoint with a terminal outcome, while `metrics.json` in the check of the
read-ahead is a frozen artifact of an experiment with a training section.

**The boundary of distinguishability of the sensitivity.** The corrupted variant, the one where the new
sum also branches by the exactness of the pair and therefore matches the former one, is distinguishable
**on exactly two rows of four**: only when there is an exact pair in the set with a
density different from one. The density equals one with an empty teaching
vector (`VectorSignal`: one plus the share of significant slots out of sixty, with a
ceiling of two). So on ordinary pairs and on exact pairs with empty vectors the
corruption is **indistinguishable**.

**The main reservation of this record: the field has NO reader yet.** Both stop guards,
`18.CapabilityTraining/LlmIngredientLogicalUnits.cs:1620` and
`44.DesignConversionDomain/DesignConversionDpoPolicyCheckpointBridge.cs:6221` —
**are not switched over** and still read the former field `Loss`. Therefore
**the removal of the dependence of the stop threshold on the density of the teaching vector is NOT claimed by this
record**: there is a field, there is no reader. The claim will become possible
only after both guards are switched over together with a new check that observes
which field the real loop gives to the guard.

**What this record does not prove.** A gain in stopping is **not claimed at all**:
with a threshold of two thousandths the saving of steps is zero, and the factor turns the decision over only
inside the band from 0.0002091527 to 0.00022655725. For the settings inside this band and
for the path of exact pairs the future switching of the guards is a **change of behaviour**, and this is
named in advance. The native acceptance of the platform was not executed: `NOT_EXECUTED` and not
`PASS`: the lane of building and testing is closed by the rights of the session. There is no measured training experiment
on this edit; trainings, passes of the model and runs of the platform are zero.

### A record of 2026-11-02 — both stop guards are switched over to the unscaled loss

**What changed for the product.** The threshold of stopping the training no longer depends on the
density of the teaching vector. Before, both guards compared with an immovable
threshold the field `Loss`, which on the vector path is multiplied by the density of the vector
on the branch of exact pairs, while the rewards, the margin and the share of right ones are not. Therefore the decision
"the training converged" depended on a property of the data and not on the course of training. Now
both guards read the field of the unscaled loss added by the previous
record and compare with the threshold the quantity computed before the individual
multiplication. The reservation of the previous record, "the field has no reader yet", is closed by this
record.

**Both consumers are switched over together, and this was the only right
decision.** Skill training
(`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`): the reading of the new field is on
line 1637, the question to the guard is on 1659. The bridge of checkpoints
(`44.DesignConversionDomain/DesignConversionDpoPolicyCheckpointBridge.cs`):
the reading is on 6237, the question on 6257. Switching one without the other would mean leaving
two consumers of one mechanism with a **different** understanding of convergence, which is worse than
the initial state, in which they were at least wrong in the same way.

**The different order of conditions in the two consumers is kept intentionally.** Skill training
first asks about the observation interval, then about the presence of the
monitor, then asks the question; the bridge first asks about the presence of the monitor,
then about the interval. This work order **did not** align them: the order of conditions is a
separate factor, and the rule of the work order is one factor per transfer. Both orders give the
same decision, and this was measured by a verbatim transfer of both loops.

**An empty field does not stop the training, and the decision is named aloud.** If the
receipt of a step came without the unscaled quantity, the question about convergence is not
asked at all, and one warning per run goes to the journal
(`unscaledLossUnavailableReported` on lines 1583 and 6209). Why exactly so and
not zero: zero would be unchanged from step to step, two calm comparisons in a row
would come at once, and the training would stop at the third step **by a quantity
that nobody computed**. The difference was measured: five steps against three.

**The decision to stop turns over in both directions, and this is exactly
the proof that the new field is different and not softer.** On a distinguishing set of
receipts where the unscaled quantity calmed down (changes by 0.0001 per
step) while the ordinary one is noisy (0.02 per step, because the density stretches it), the former
variant does not stop at all in five steps, while the new one stops at the
third. On the reverse set, where the ordinary one looks calmed down while the
unscaled one still changes, the former stops at the third step, while the
new one goes through the whole budget of five. A one-sided shift could be written off as a
displacement of the threshold; a two-sided turnover cannot.

**The boundary of distinguishability, named directly.** The former and the new behaviour are distinguishable
**only** when three conditions are met at once: the threshold is not zero; the two fields of the receipt
differ, that is, there is an exact pair in the set with a density different from
one; and the step budget exceeds three observation intervals, otherwise the question about
convergence is not asked three times and the monitor has no time to answer "yes" in either
variant. With equal fields the difference is zero, which is expected, because on ordinary paths
without a density the fields match by construction. With a zero threshold the monitor is not
created at all, and the new field changes nothing.

**The boundary of the permanent check is a separate hole, and it is named here and not
hidden.** The new acceptance
(`Tests/ExperimentFixes/DpoConvergenceGuardReadsUnscaledLossTests.cs`) holds
the choice of the field in two different ways. For the two known consumers,
by a structural assertion: the argument of the guard must be the verified value of a
local variable, and this variable must receive its value from the
unscaled field. For all other production code, by a complete sweep
that looks among the arguments of a call for an access to a member with the name `Loss`. The sweep
holds a **direct** supply of the field and **does not hold** a supply through an intermediate
variable: let a future consumer write `var x = metrics.Loss;` and give the guard
`x`, and the sweep will stay silent. This is the same class of error that was met three times on this day:
the idiom is lawful, the parse is silent, the answer is wrong. The sweep is intentionally not rewritten for
chains of assignments: an arbitrary chain cannot be tracked without a semantic model,
and an attempt to do this by text gives false failures, which are worse than an
absent check. **For a new consumer the acceptance is the structural
assertion, and it has to be extended to this consumer** by adding its path
to the list at the top of the check file.

**Why this check could not be behavioural.** Both existing files of
checks of the reachability of the stop, `CapabilityTrainingDpoConvergenceReachabilityTests`
and `DesignConversionDpoConvergenceReachabilityTests`, **themselves** model the loop with
their own parameter of a flat loss and call the guard directly; they do not go through the receipt
at all. So not a single existing check observes which field the real loop
passes: they check the behaviour of the guard on a substituted number and
not the choice of the field at the place of the call. The new check reads the actual text of both
production loops and closes exactly the choice of the field.

**The area of textual assertions is narrowed for a measured reason and not for
convenience.** The assertions are limited to the observation branch, the conditional statement
inside which the call of the guard stands, and not to the enclosing method. The reason
was measured: in the skill training method a **reporting** reader
`lastMetrics?.Loss ?? 0f` (line 1699) lives nearby, which this work order intentionally did not touch.
A ban on reading the ordinary field in the area of the method would give a **false failure**.

**What stayed unclosed is named as separate work.** The reporting reader on
line 1699 reduces the absence of a receipt to zero and shows the
scaled quantity in the report. This is a **separate row of work**: the report and the decision to
stop are different consumers, and mixing them in one transfer would mean
breaking the rule of one factor. Also not touched is the sum weighted by pairs in
`ProjectWikiDpoMetricRunner.cs`: this is a third consumer of the same number and
separate work.

**What this is NOT proven by.** The native acceptance of the platform was **not executed**:
`NOT_EXECUTED` and not `PASS`. The exact commands and the exact refusals: building the checking
platform (`dotnet build` on the project file `Tests/Tests.csproj`) was refused by the rights of the
session, "Permission to use Bash with command … has been denied"; running the new
check by its full name (`dotnet test` with the filter
`FullyQualifiedName~DpoConvergenceGuardReadsUnscaledLoss`) was refused by the policy,
"Blocked by security policy: matches deny pattern". Only
checkable programs on the Roslyn parser and a verbatim transfer of the logic were run: the guard
(`Tests/ExperimentFixes/oracle-dpo-guard-reads-unscaled-loss.ps1`, 14 comparisons) and
the distinguishing power of the acceptance itself
(`Tests/ExperimentFixes/oracle-dpo-guard-test-discriminates.ps1`, 9 comparisons, in
which the observation branch is substituted back by the former single-line one, and the acceptance
**fails** for both consumers). Trainings, passes of the model and runs of the platform are
zero. **A gain in stopping is not claimed at all.** Exactly one thing is claimed: the
removal of the dependence of the stop threshold on the density of the teaching vector.
