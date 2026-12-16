# The repository DPO sets

This directory is the canonical home of training pairs of preferences. If a pair must be
used repeatedly, it is stored here as an ordinary file of the repository and not
as a cache, a temporary output of a test, a quarantine, a neighbouring working copy, another disk
or another branch.

```text
training-data/dpo/<domain>/<design-pattern>/<version>/manifest.json
training-data/dpo/<domain>/<design-pattern>/<version>/pairs/<pair-id>.dpo-pair.json
```

The human contract is simple:

- a set belongs to a concrete task, domain, pattern and version;
- the manifest stores the passport of the set: which rows and answers lay in the request, which
  teacher had the right to write pairs and which files must lie next to it;
- before training or a continuation the code opens the set from disk and compares this
  passport;
- a repeated identical request reuses the already saved pairs and does not call the
  teacher again;
- a paid reference can be a guideline of quality and a source of a checksum
  but becomes neither the chosen nor the rejected training side;
- if the files are damaged, incomplete or belong to another task, the system
  reports an error before training, before a call of the teacher and before the old data are replaced.

On a repeated request the system first checks the passport of the saved set: to
which task it belongs and whether the files did not change. If the set suits, it
reads the former pairs and does not address the Chinese model. If there is no set yet,
the Chinese model creates both sides of a new pair. The answer of the paid model serves as a
guideline but gets into neither training side. A new pair is saved before
training. If the files are damaged or belong to another task, the system reports
an error and does not replace them by new data.

## The CrossStack business flow graph

The canonical address:

```text
training-data/dpo/cross-stack-business-flow-graph/ilearning-unit/<version>/
```

For CrossStack the training part and the deferred checking part must be two
different saved sets. They have different addresses or versions, different information about the
split and different checksums of the request. They cannot refer to one and the
same manifest or to one and the same fingerprint of a row, otherwise the quality check
would receive a hint from the training data.

If a suitable set already exists, the code opens `manifest.json` and all files of
`pairs/*.dpo-pair.json` from disk and gives further only the newly read
data. If there is really no set and the directory is clean, only the
creator of pairs passed into this mode is launched. After the creation the pairs are at once sealed
by a manifest, opened back and only then become an input for a check,
metrics or training.

The old deterministic CrossStack generator stays the original check of the form of the
matrix. It does not turn into a real corpus of the teacher. This address is needed as a
future seam for real rows where both training sides are created by an admitted
open teacher. In the current slice Qwen/Ollama is not launched here, no
real rows of the teacher are created, no model is trained and no weights are published.

## Translation

For Translation the repository path first looks for an already saved set and compares the
passport of the request. If the passport matched, the pairs of this saved
set are used; a new client of the teacher is not created. The old artifacts outside the repository
are not needed for this. Only with a real absence of the manifest can the command
connect an admitted local Qwen/Ollama context of creation.

When creating new Translation pairs the launching code reads the checked paid
references, puts their exact checksums into the passport of the request and asks the
local Qwen once per pair to write both training sides: `chosen` and
`rejected`. The paid answer guides the quality of the task but is not copied into a
saved side. While the pairs are being created, a repository reservation holds the place
of the record; after the record the code opens the same files anew. A repeated identical
launch begins with these files and not with the factory of the teacher.

## The orchestration of a programming task

The canonical address:

```text
training-data/dpo/programming-task-orchestration/ilearning-orchestrator/<version>/
```

The continuation of the orchestration of a programming task also begins from disk. A ready
set is opened from disk; with its clean absence a creation through a
permitted teacher is admissible with an obligatory saving and reopening. If the
files are damaged or the passport belongs to another request, the command reports an
error without replacing the data and before a new checkpoint is written.

At a continuation the command takes the trainable text only from the files of DPO pairs:
`chosen` and `rejected`. The original corpus of paid references is needed for a check of the
passport and for a safe link with the task: the number of the row, the original `PairId`, the hash of the
paid plan, the identifier of the request and the address of the set.
`OrchestrationPlanMachine` saves the checked route marks and the memory of the
nearest examples. Exam rows, already applied pairs and the limit of cycles
influence only the choice of admissible new pairs.

If a pair is duplicated, swapped, not bound to an original row, lost a
file, belongs to a changed corpus or tries to substitute a paid answer as a
training side, the command stops before the checkpoint is changed. A new
pair must be saved and opened back before it is applied. This path now
updates the memory of the route choice; this is not a gradient DPO training of a common
neural model and not a proof of a launch of the real Qwen.

The old saved pairs matter for a future teacher as history,
reproducibility and good/bad examples of the form of an answer. They do not mean an
automatic repetition of all past changes of weights. The teacher can receive a
paid reference of a separate training task as a guideline, but this reference does not
become a side of DPO. Closed exam tasks and the deferred references bound to them
are not given to the teacher. The target, not yet ready, quality cycle
must after a new pair compare the trial version with the original evaluation and either
accept the improvement or return the full snapshot of the state before this pair.

## Code documentation

The canonical addresses:

- `training-data/dpo/csharp-code-documentation/ilearning-unit/<version>/`;
- `training-data/dpo/angular-code-documentation/ilearning-unit/<version>/`;
- `training-data/dpo/sql-code-documentation/ilearning-unit/<version>/`.

These domains use paid or reference documentation only as a goal of
quality and as a part of the passport of the request. The saved DPO sides must be
written by an admitted local Qwen/Ollama teacher, then saved and opened from
disk before training. A repeated identical request must read the same manifest and
the same files of pairs without a new connection of a client of the teacher.

For compatibility the old `RoutingDpoPair[] DpoPairs` stay an evaluation
artifact. In the repository mode the future source of training is the separately
named `RepositoryOwnedDpoPairs`, opened from disk, and a receipt with the source, the
hash of the manifest, the path of the manifest, the hash of the passport of the request and the hashes of the files of pairs.

This README exists so that a fresh clone at once contains the visible canonical
home of DPO sets even before the first real domain set is published.

## Technical reference

| Exact address or class | What it does in human terms |
|---|---|
| `RepositoryOwnedDpoDatasetResolver.OpenExistingOrCreateAndSealAsync` | First tries to open a suitable saved set. Only with a clean absence takes a reservation and permits one call of the creator of pairs. |
| `RepositoryOwnedDpoDatasetManifestSealer` | Writes the pairs and the manifest, then opens the same files back and compares the checksums. |
| `RepositoryOwnedTrainingArtifactLayout.CreateDpoDatasetAddress` | Builds the safe path `training-data/dpo/<domain>/<design-pattern>/<version>/`. |
| `TranslationRepositoryOwnedTrainingRunContextFactory` | For Translation chooses the "disk first" path: reopen the set or prepare an admitted local Qwen/Ollama context with a clean absence. |
| `TranslationDpoTrainEvaluateRunner` and `TranslationDpoTrainingHandoffBuilder.BuildRepositoryOwnedDpoTrainHandoff` | Pass the Translation pairs from the saved set into the DPO training route. |
| `OrchestrationRepositoryOwnedDpoDatasetAuthoring.BuildTeacherPrompt` | Forms a request to the future orchestration teacher; the paid reference stays a guideline and not a training side. |
| `MaterializeRepositoryOwnedOrchestrationDpoPairsForContinuation` | For the current continuation of orchestration chooses new pairs bound to the corpus and does not repeat the already applied ones. |
| `CrossStackBusinessFlowGraphRepositoryOwnedDpoDatasetAuthoring` | Stores a typed carrier of data for restoring a CrossStack pair after it is opened from disk. |
| `CrossStackBusinessFlowGraphDpoGenerator` | Stays a deterministic original guideline for a check of the form and not a real author of a training corpus. |
| `CodeDocumentationTrainingRunner` and `CodeDocumentationBatchFileRunner` | Have a separate repository-owned entrance for future DPO pairs of documentation. |

| Technical term in the code | Human meaning |
|---|---|
| `request identity` | The passport of the request: the checksums of the task, the references, the teacher, the generation policy and the settings of the creator. |
| `paid-reference` | A paid reference of quality: it can be hashed and used as a guideline but must not be saved as `chosen` or `rejected`. |
| `mismatch` | The files or the passport do not belong to the request that the command wants to perform now. |
| `partial dataset` | Only a part of the set is visible: for example, there is a folder of pairs without a correct manifest. |
| `malformed pair file` | The file of a pair cannot be safely read as the expected DPO pair. |
| `sealed dataset` | The set is saved with a manifest, checksums and a successful reopening from disk. |
