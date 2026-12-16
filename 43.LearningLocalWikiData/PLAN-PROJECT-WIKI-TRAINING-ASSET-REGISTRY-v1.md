# The plan of putting the training of the project-local wiki in order

Status: an architectural plan.
Date: 2026-05-24.
Mode: architect.

This document does not say that the training is finished.
This document does not permit launching new batches.
This document is needed to stop the chaos around the wiki training and to give the
executor an exact, checkable scheme of work.

Until this plan is accepted, the executor is forbidden.

Forbidden before the plan is accepted:

- launching training;
- launching new batches;
- launching tests only because of a change of the plan;
- changing the branch;
- committing and pushing this plan as a finished phase;
- continuing from any checkpoint;
- saying that the task is ready.

Permitted before the plan is accepted:

- reading documents;
- looking for contradictions;
- editing the architectural plan;
- refining the boundaries between the code, data, weights and project wikis;
- describing future actions of the executor.

## 0. Governing documents and source of truth

This plan must not live separately from the other rules of the project.

Before any future execution the executor has to read:

```text
C:\Projects\llm_mvp_core\AGENTS.md
C:\Projects\llm_mvp_core\CLAUDE.md
C:\Projects\llm_mvp_core\docs\SESSION-START-PROMPT.md
C:\Projects\llm_mvp_core\42.ProjectWikiDomain\README.md
C:\Projects\llm_mvp_core\43.LearningLocalWikiData\PLAN-PROJECT-WIKI-CROSS-STACK-ADVANCED-GAP-CLOSURE-v1.md
C:\Projects\llm_mvp_core\43.LearningLocalWikiData\PLAN-PROJECT-WIKI-TRAINING-ASSET-REGISTRY-v1.md
```

The additional protocol documents from `orchestrator extension` stay
architectural sources of meaning:

```text
C:\Users\usr01\Documents\xiigen\llm mvp\orchestrator extension\EXECUTOR-STAGE-PROMPT-v2.md
C:\Users\usr01\Documents\xiigen\llm mvp\orchestrator extension\EXECUTOR-DISCIPLINE-RULES-v1.md
C:\Users\usr01\Documents\xiigen\llm mvp\orchestrator extension\PLAN-WIKI-TRAINING-GAP-CLOSURE-v1.md
C:\Users\usr01\Documents\xiigen\llm mvp\orchestrator extension\PROJECT-WIKI-QUERY-PLANNING-FLOW-PROTOCOL-v1.md
C:\Users\usr01\Documents\xiigen\llm mvp\orchestrator extension\ORCHESTRATION-TRAINING-PROTOCOL-RUNNER-REPORTING-v1.md
C:\Users\usr01\Documents\xiigen\llm mvp\orchestrator extension\PROJECT-LOCAL-WIKI-DONE-PROTOCOL-v1.md
```

If these documents contradict this plan, the executor must not choose a
convenient version itself and must not turn the contradiction into a premature stop.
It has to apply the hierarchy of sources: the current command of Luba, `AGENTS.md`,
`CLAUDE.md`, the cross-stack plan, this registry plan, then the external protocol
documents. The contradiction is recorded in the active `STATE.json`; the work continues
if the hierarchy and the document RAG give a safe non-destructive action. Only a
destructive action, a wrong-branch action or the absence of a safe action
can become `operator_input_required`.

Source of truth for learning assets:

```text
C:\Projects\llm_mvp_core\43.LearningLocalWikiData
```

Source of truth for runtime logic:

```text
C:\Projects\llm_mvp_core\42.ProjectWikiDomain
```

Source of truth for model weights:

```text
IModelRepository
```

The branch must not change automatically. If the executor is on the wrong branch,
this is a blocker and not a reason to launch `git checkout`.

## 1. The main goal

We do not train one local wiki by hand.

The main goal: XIIGen must be able to create by itself the whole set of trainable units
that are needed for the project-local wiki of any suitable project.

The right chain:

```text
request of the user
  -> understand that a project-local wiki is needed
  -> determine which wiki units are needed
  -> choose which unit is weak now
  -> build 50 valid training rows for this unit
  -> train the unit
  -> check the held-out set
  -> save the metrics, weights and manifest
  -> register the unit in the project architecture
  -> import or load the unit through the locator
  -> check on real projects as a validation target
  -> decide the next weak unit
```

The local wiki of a concrete project is a result and a checking
surface.
The trainable ability that must live in `llm_mvp_core` is the ability to
build such a wiki system for a project.

## 2. Roles and bans

### 2.1. Architect

The architect:

- formulates the goal;
- separates the code, data, weights and project-local evidence;
- designs the registry;
- determines the gates;
- looks for contradictions;
- writes the plan.

The architect does not launch training, does not launch tests, does not commit, does not push and
does not change the branch.

### 2.2. Executor

The executor appears only after the plan is accepted.

Executor:

- creates the files and the code given in the plan;
- launches only those checks that directly belong to the changed type of
  files;
- does not make architectural decisions itself;
- does not say `ready` if the gate is not passed;
- does not turn an answer to a question about the status into a stop if the next step
  is known;
- if Gate B is not passed and the gap is actionable, continues the next point of the plan.

### 2.3. Training runner

Training runner:

- trains a concrete unit;
- writes real metrics;
- saves the report;
- saves the checkpoint or a reference to it;
- does not decide what to do next architecturally.

### 2.4. Governance editor

Governance editor:

- edits rules, prompts and settings;
- checks the text, JSON and contradictions;
- does not launch `dotnet test` if executable code did not change.

## 3. Why the training cannot simply be continued

Now there are many batches, reports and checkpoints. They are moved inside
the project:

```text
C:\Projects\llm_mvp_core\43.LearningLocalWikiData
```

The move alone is not sufficient.

Before a new training the following has to be known for every batch:

- which unit it trained;
- which status it received;
- which metrics were really saved;
- whether there are train and held-out sets;
- whether there is a runner report;
- whether there is a checkpoint;
- whether the training can be continued from this checkpoint;
- whether the batch can be used as a baseline;
- or it can be stored only as the history of an error.

If this is not done, the next launch can continue the training from a bad
checkpoint or accept a rejected batch as an improvement.

## 4. What lives where

### 4.1. `42.ProjectWikiDomain`

The logic lives here.

```text
C:\Projects\llm_mvp_core\42.ProjectWikiDomain
```

Here there must be:

- trainable wiki units;
- the training orchestrator;
- generators of pairs for Direct Preference Optimization;
- training runners;
- the check of metrics;
- the logic of choosing the next weak unit;
- the logic of publishing manifests;
- flow adapters for connecting to `15.OrchestratorModel`.

Huge folders with the results of runs must not lie here.

### 4.2. `43.LearningLocalWikiData`

The training data, reports and the history of runs live here.

```text
C:\Projects\llm_mvp_core\43.LearningLocalWikiData
```

Here there must be:

- batch registry;
- the schemas of the registry;
- training batch metadata;
- runner reports;
- phase reports;
- held-out evaluation;
- resource reports;
- accepted/rejected history;
- references to checkpoints;
- small canonical examples if they are needed for a check.

This is not runtime logic.
This is an archive and the source of truth about what was really trained and which results
were received.

`43.LearningLocalWikiData` must not own runtime code. It owns the
data, reports, the registry and the history of decisions.

### 4.3. `IModelRepository`

This is an obligatory section. Without it a trained unit is not a part of the project.

`IModelRepository` answers for the real weights of the model and the checkpoints.

What must be stored in ordinary git:

- the manifest of the unit;
- a reference to the checkpoint;
- checksum;
- the version of the unit;
- the version of the base model;
- information about which runner report accepted the checkpoint;
- import/export contract;
- locator key.

What must not be stored in ordinary git without control:

- random large weights without a manifest;
- a checkpoint without metrics;
- a checkpoint without the status accepted/rejected;
- local temporary results of a runner.

If the weights are stored through Git Large File Storage, this must be explicitly recorded
in the manifest. If the weights are stored in an external artifact storage, git stores
only a reference and a checksum.

The minimal manifest of a trained unit:

```json
{
  "unit_name": "ProjectWikiQueryPlanningFlow",
  "unit_version": "v1",
  "base_model": "xiigen-small-doc-wiki-base",
  "checkpoint_ref": "model-repository://project-wiki/query-planning/v1/checkpoint-025",
  "checkpoint_checksum": "sha256:...",
  "runner_report_path": "43.LearningLocalWikiData/runner-reports/...",
  "accepted_batch_id": "project-wiki-query-planning-025",
  "import_contract": "ProjectWikiQueryPlanningManifest",
  "export_contract": "GeneratedCapabilityCheckpointManifest",
  "locator_key": "project-wiki.query-planning",
  "status": "accepted"
}
```

The gate for this section:

- every accepted unit has a manifest;
- there is a checkpoint reference in the manifest;
- the checkpoint reference points to an existing artifact or a Git LFS object;
- there is a runner report that accepted this checkpoint;
- there is a locator key;
- there is a import/export contract.

If at least one point is absent, the unit is not considered built in.

### 4.3.1. Manifest ownership

A manifest can be stored in git.
The meaning "the model is ready" must not be stored in git without a checkable reference to the weights.

The minimal files for an accepted unit:

```text
43.LearningLocalWikiData/manifests/<unit>/<version>/model-manifest.json
43.LearningLocalWikiData/reports/<unit>/<batch-id>/runner-report.json
43.LearningLocalWikiData/registry/PROJECT-WIKI-TRAINING-ASSET-REGISTRY.json
```

If the checkpoint is stored through Git Large File Storage, the manifest must
contain the object id or the checksum. If the checkpoint is stored through
`IModelRepository`, the manifest must contain the repository key.

### 4.4. `.xiigen/wiki-domain` inside the client's project

Only the local information of this project must lie inside a concrete
project:

```text
C:\Projects\<project>\.xiigen\wiki-domain
```

There can be:

- evidence graph;
- the documentation of the project;
- the links between functions;
- a local manifest;
- a reference to the project-local adapter;
- a cache for the local wiki.

The general training logic of XIIGen must not live there.

## 5. Registering a trainable unit in the system

Training by itself does not finish the task.

A unit is considered a part of the project only after the whole chain:

```text
train
  -> validate
  -> publish manifest
  -> publish checkpoint reference
  -> register FlowAdapter
  -> register locator entry
  -> import/load through locator
  -> verify route to unit
```

The obligatory integration points:

- a flow adapter in `15.OrchestratorModel/Logical/`;
- a publication of the checkpoint through `25.ModelServer`;
- access through `IRemoteUnitLocator`;
- a record in the `43.LearningLocalWikiData` registry;
- a runner report with real metrics.

The registration gate:

- the adapter is registered in `LogicalOrchestratorAssistant`;
- the locator can find the unit by `locator_key`;
- the manifest is loaded without a manual knowledge of the path;
- the training orchestrator sees this unit as available;
- a rejected checkpoint cannot be chosen as a continuation source.

## 6. Canonical units

We use one list of names, without alternative names:

```text
ProjectWikiRequestRouterUnit
StackAndVersionClassifierUnit
CodeTraceBuilderUnit
EntityImpactMapperUnit
DocumentationGeneratorUnit
NegativeDpoGenerator
ProjectWikiQueryPlanningFlow
WikiContextRoutingUnit
ProjectWikiAnswerComposer
ProjectAnswerVerifier
WikiTraceAggregator
ProjectWikiTrainingOrchestrator
```

`WikiTraceAggregator` does not simply write a report.
It helps the system to decide which unit to train next.

After a bad result a person must not guess by hand:

```text
whom to train now?
```

The system must see:

- which unit failed;
- which type of error repeats;
- which batch is needed next;
- whether it can continue;
- or the blind training has to be stopped.

## 7. The registry of training assets

A single registry has to be created:

```text
C:\Projects\llm_mvp_core\43.LearningLocalWikiData\PROJECT-WIKI-TRAINING-ASSET-REGISTRY.json
```

And a schema:

```text
C:\Projects\llm_mvp_core\43.LearningLocalWikiData\PROJECT-WIKI-TRAINING-ASSET-REGISTRY.schema.json
```

### 7.1. The obligatory fields of a registry entry

Every batch has to have a record:

```json
{
  "batch_id": "project-wiki-query-planning-025",
  "unit_name": "ProjectWikiQueryPlanningFlow",
  "unit_version": "v1",
  "status": "accepted",
  "status_reason": "held-out gate passed and combo did not regress",
  "train_rows": 50,
  "heldout_rows": 50,
  "train_path": "43.LearningLocalWikiData/...",
  "heldout_path": "43.LearningLocalWikiData/...",
  "runner_report_path": "43.LearningLocalWikiData/...",
  "metrics": {
    "accuracy": 0.92,
    "reward_margin": 0.031,
    "loss": 0.68,
    "cpu_ms": 1200,
    "ram_mb": 350,
    "elapsed_ms": 5000
  },
  "checkpoint_ref": "model-repository://...",
  "checkpoint_allowed_as_continuation": true,
  "allowed_next_action": "may_use_as_baseline",
  "source_authority": "runner_report",
  "import_export_status": "manifest_published",
  "locator_status": "registered",
  "artifact_integrity": "verified",
  "git_commit": "UNKNOWN",
  "artifact_checksum": "sha256:...",
  "lfs_oid": "UNKNOWN",
  "source_run_id": "2026-05-20-project-wiki-query-planning-promotion-025",
  "discovered_from": "43.LearningLocalWikiData/runner-metrics/...",
  "review_status": "machine_classified_pending_human_review",
  "created_at": "2026-05-24T00:00:00Z"
}
```

If a metric is absent, it must be `UNKNOWN` and not invented.

### 7.2. Status: accepted

A batch receives `accepted` only if:

- there are train rows;
- there are held-out rows;
- there is a runner report;
- the runner report contains real metrics;
- the held-out accuracy passes the threshold of the concrete unit;
- the reward margin is positive if this runner computes it;
- the combo run did not regress the baseline if a combo run is applicable;
- the checkpoint is published or is explicitly not needed for this unit type;
- there are no hard-gate violations;
- the registry entry contains an allowed next action.

Allowed next actions:

```text
may_use_as_baseline
may_use_as_replay_source
may_use_checkpoint_as_continuation
may_publish_manifest
```

### 7.3. Status: rejected

A batch receives `rejected` if:

- the reward margin is negative;
- the held-out accuracy is below the threshold;
- the combo run worsened the baseline;
- the rejected side in Direct Preference Optimization is weak or ambiguous;
- there is chosen == rejected;
- there is a missing `[WRONG: ...]`;
- there is mojibake;
- there is wrong project evidence;
- the checkpoint creates a degradation;
- the runner report is explicitly rejected.

Allowed next action:

```text
preserve_as_negative_history
do_not_continue_from_checkpoint
use_for_failure_analysis_only
```

A rejected checkpoint must not be used as a continuation source.

### 7.4. Status: experimental_no_authority

A batch receives `experimental_no_authority` if:

- there is no full runner report;
- there is no held-out set;
- it is unclear which unit was trained;
- the batch was diagnostic;
- the metrics were received not by a runner;
- the source authority is unclear;
- there is a checkpoint, but it is unknown whether it is accepted.

Allowed next action:

```text
preserve_trace_only
requires_adjudication_before_use
```

### 7.5. Status: blocked

A batch receives `blocked` if:

- the files are damaged;
- the train or held-out path is absent;
- the runner report is absent, but the batch is marked accepted;
- the checkpoint path is broken;
- the batch conflicts with another batch id;
- the registry cannot determine the unit name.

Allowed next action:

```text
repair_metadata_before_use
```

## 7.6. Training block flag

Until the registry validation is finished an explicit blocking state must exist:

```json
{
  "training_continuation_blocked_until_registry_validated": true,
  "reason": "existing artifacts are not classified yet"
}
```

No future runner may begin a new batch if this flag equals
`true`.

## 8. The algorithm of migrating the existing artifacts

Later the executor must perform the migration strictly like this:

1. Read the current branch and not change it.
2. Read the list of artifacts in `43.LearningLocalWikiData`.
3. Find all train/held-out files.
4. Find all runner reports.
5. Find all checkpoints.
6. Find all manifest files.
7. Group the artifacts by the unit name and the batch id.
8. If one artifact suits two batch ids, put both groups into
   `blocked`.
9. Build a registry entry for every group.
10. If a group is incomplete, set `blocked` or `experimental_no_authority`.
11. If the runner report is rejected, set `rejected`.
12. If the runner report is passed and all gates are fulfilled, set `accepted`.
13. Write the registry.
14. Write the artifact integrity report.
15. Write the summary report of the migration.
16. Do not launch training in this same phase.

The migration gate:

- every batch found has exactly one registry entry;
- there is no accepted entry without a runner report;
- there is no accepted entry without an allowed next action;
- there is no continuation source from a rejected batch;
- all missing metrics are recorded as `UNKNOWN`;
- every checkpoint has a checksum, object id or repository key;
- every manifest is linked with exactly one accepted batch or is marked blocked;
- the migration summary shows the counts by `accepted`, `rejected`,
  `experimental_no_authority`, `blocked`.

## 8.1. Artifact integrity audit

The migration must separately check the integrity of the move.

A file is needed:

```text
C:\Projects\llm_mvp_core\43.LearningLocalWikiData\ARTIFACT-INTEGRITY-AUDIT.json
```

It must contain:

- how many files are found;
- how many training rows are found;
- how many held-out rows are found;
- how many runner reports are found;
- how many checkpoints are found;
- how many manifests are found;
- how many files cannot be classified;
- which artifacts are absent for the accepted candidates;
- which checkpoints have no manifest;
- which reports have no batch rows;
- which batch rows have no report.

Gate audit:

- not a single accepted batch has a missing artifact;
- not a single rejected checkpoint is marked a continuation source;
- all unknown artifacts are listed explicitly;
- the audit report is saved before any new training.

## 8.2. Migration report format

The Cleanup/migration report is not a training report.

It must show:

```text
scope: cleanup_migration
training_started: false
new_batches_created: 0
accuracy: UNKNOWN unless read from runner report
reward_margin: UNKNOWN unless read from runner report
loss: UNKNOWN unless read from runner report
cpu_ms: migration process value if measured
ram_mb: migration process value if measured
elapsed_ms: migration process value if measured
accepted_count: N
rejected_count: N
experimental_no_authority_count: N
blocked_count: N
next_allowed_action: validate_registry_or_fix_blocked_entries
```

A training report must not be written for a cleanup phase.
If a runner-emitted metric is absent, the value must be `UNKNOWN`.

## 9. The right training loop after the migration

After the registry is accepted the training must go not by hand but through a loop:

```text
goal
  -> read the registry
  -> read the weak places by WikiTraceAggregator
  -> choose a weak unit
  -> build 50 rows
  -> train
  -> check held-out
  -> write the runner report
  -> update the registry
  -> publish the manifest if the gate is accepted
  -> register the unit if it became publishable
  -> decide the next unit
```

This is managed by:

```text
ProjectWikiTrainingOrchestrator
```

It must:

- accept the goal of the training;
- choose a wiki unit;
- choose a batch strategy;
- launch the runner;
- read real metrics from the report artifact;
- write the result into the registry;
- not say `done` if the gate is not passed;
- go over to the next unit if this is permitted.

## 10. The use of the test projects

The projects:

```text
C:\Projects\wizGameserver
C:\Projects\GenieDynamicServer
C:\Projects\geniesoftGameMVPServer
C:\Projects\genietasks
C:\Projects\askapediaweb
```

are used as a validation target and not as a generic training source.

On them the following has to be checked:

- whether an evidence graph is built;
- whether the stack and the version of .NET/C# are determined;
- whether bottom-up documentation is built;
- whether a call graph is built;
- whether a value flow is built;
- whether the query planner can split a question into a series of wiki search queries;
- whether the answer composer can answer with evidence ids;
- whether the verifier can catch missing evidence;
- whether the system can work with stored procedures if there are any;
- whether the system can answer developer impact questions, for example:
  "I want to add a field to an entity, where will it pass and what will it touch?"

If a project is a client's one or there is no explicit permission for training, its code must not
be used as a generic training source.

## 11. What must not be done

It is forbidden:

- to continue training from a rejected checkpoint;
- to consider the folder `runner-metrics` a proof of quality without the registry;
- to consider green unit tests a training report;
- to use a client's project as a generic training source without a permission;
- to put the general training logic into `.xiigen/wiki-domain`;
- to say `ready` if there are files but no passed gates;
- to launch new batches if it is unclear from which state we continue;
- to show accuracy, CPU, RAM or time without a saved runner report;
- to call a deterministic validation a training of a model.

## 12. What the executor must do after the plan is accepted

Only after the plan is accepted does the executor receive the tasks:

1. Create the registry schema.
2. Create the registry importer.
3. Scan `43.LearningLocalWikiData`.
4. Create `PROJECT-WIKI-TRAINING-ASSET-REGISTRY.json`.
5. Create the migration summary report.
6. Add reading the registry to `ProjectWikiTrainingOrchestrator`.
7. Add the use of the registry to `WikiTraceAggregator`.
8. Add a protection against a continuation from a rejected checkpoint.
9. Add a check of the import/export manifest for accepted units.
10. Add the registration of publishable units through the flow adapter and the locator.
11. Add the protection flag
    `training_continuation_blocked_until_registry_validated`.
12. Add an artifact integrity audit.
13. Add the cleanup/migration report.
14. Add a next-training-action report that names the next weak unit
    and the strategy of the next 50-row batch without launching training.

In this phase the executor must not launch new training batches.

## 13. Gate B for finishing the cleanup/migration phase

The cleanup/migration phase is considered finished only if:

- the registry schema exists;
- the registry exists;
- all batch artifacts found have a status;
- every accepted batch has a runner report;
- every accepted checkpoint has a manifest or an artifact reference;
- rejected checkpoints are forbidden as a continuation source;
- the artifact integrity audit is saved;
- the cleanup/migration report is saved;
- the blocking flag is removed only after a successful registry validation;
- `ProjectWikiTrainingOrchestrator` reads the registry;
- `WikiTraceAggregator` can name the next weak unit;
- `reports/PROJECT-WIKI-NEXT-TRAINING-ACTION.json` exists;
- the next-training-action report contains `training_started: false` and
  `new_batches_created: 0`;
- the next-training-action report names an actionable target unit, evidence batches
  and a concrete 50-row batch strategy;
- the migration report contains the counts by all statuses;
- there is no `UNKNOWN` in the status of a batch, only in separate metrics;
- the executor did not launch new batches during the cleanup.

The checking command of Gate B:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File 43.LearningLocalWikiData\tools\Assert-ProjectWikiTrainingAssetRegistryGate.ps1
```

The command must print:

```text
PROJECT_WIKI_TRAINING_ASSET_REGISTRY_GATE_B_PASSED
```

If any point is not fulfilled, the phase is not finished.

If the phase is not finished but the next point of the plan is known, the executor must not
stop at the report. It must use the report only as an internal
check and continue performing the next point.

## 13.1. Future checks for executor phase

When the plan is accepted and the executor begins the implementation, checks of exactly
this layer are needed and not a random full test ritual.

The future checks must cover:

- the registry loader reads all entries;
- an accepted entry without a runner report is rejected;
- a rejected checkpoint cannot be chosen as a continuation source;
- a missing metric stays `UNKNOWN`;
- the artifact integrity audit finds a dangling checkpoint;
- `ProjectWikiTrainingOrchestrator` reads the registry before choosing a unit;
- `WikiTraceAggregator` chooses the next weak unit from the registry and traces;
- a publishable unit has a manifest and a locator key.

These checks become a task of the executor only after this
architectural plan is accepted.

## 13.2. Dirty worktree and unrelated files

The executor must not repair the chaos through a rollback of foreign changes.

The rule:

- before a future implementation record the current branch and dirty files;
- do not touch unrelated files;
- do not add `.claude/settings.local.json` to a commit by accident;
- do not change the branch without an explicit instruction of Luba;
- if the needed work depends on another branch, stop as the architect and
  describe the branch conflict.

## 14. The expected result of the stage

After this plan is performed we must have:

- a clear place for all wiki learning artifacts;
- a single registry of accepted/rejected/experimental/blocked batches;
- a ban on an accidental continuation from a bad checkpoint;
- a separation between logic, learning data, model weights and project-local evidence;
- a clear import/export path for trainable units;
- a registration of units through the project infrastructure;
- a possibility to continue training through the orchestration loop;
- fewer false positive reports;
- a clear answer to the question: "what exactly do we train next and why?"

Only after this does it make sense to launch the next batches.

## 15. A human dictionary

So that the executor does not write unreadable reports, we use such simple meanings:

- batch: a package of 50 rows of training or checking;
- held-out: a checking set that the model does not see during training;
- checkpoint: a snapshot of the trained state of the model;
- manifest: the passport of a unit and a reference to its weights;
- registry: a list of all batches and their statuses;
- accepted: can be used further;
- rejected: it is not allowed to continue from this checkpoint;
- experimental: store as a trace but do not use for an advance;
- blocked: first repair the metadata or missing files;
- runner report: a saved report of a real launch of training or checking.
