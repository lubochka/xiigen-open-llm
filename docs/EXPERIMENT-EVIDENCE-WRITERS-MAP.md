# The map of the writers of experiment evidence

Date of the record: 9 November 2026. Branch: `codex/dpo-implementation`.

## Why this document exists

The trials of the experiments write files of evidence themselves. While an attempt is not published, this is
harmless. As soon as an attempt is committed, its folder becomes a published
observation, and the next run of the same trial can silently overwrite foreign
published bytes: it will become impossible to check the experiment without spoiling it. The common sink of
experiment evidence (`Tests/ExperimentFixes/ExperimentEvidenceSink.cs`) decides exactly one
question: where a trial is permitted to write.

This document answers the question **"what is already closed"** without a repeated measurement. It is needed
because the coverage was measured anew twice and gave contradictory numbers: a static
count by matches of the sink's name does not tell a real writer into the working copy from a
trial that writes into a temporary folder. The numbers below were measured from the repository and not
from matches in text.

Related documents: `docs/EVIDENCE-SCOPES-HOWTO-ru.md` (the boundaries of evidence),
`docs/skills/test-integrity-SKILL.md` (what must not be done to a trial for the sake of a green result).

## The decision per tree: where the sink is needed and with which policy

The decision was made by the architect and is recorded here once, so that the differences between the trees are not
worked out anew.

| Tree | What it is | Sink | Policy |
|---|---|---|---|
| The tree of transfer receipts (`artifacts/smart-skills-semantic-quality-completion/…`) | A receipt of an attempt of a transfer: past raw data must not be edited, the number of the attempt must not be chosen at will | needed | **refusal** |
| Training artifacts (`training-artifacts/…`) | Observations of engineering checks of training | needed | **refusal**, but the verdict goes by the actual target path of the run (see below) |
| Receipts right in the folder of the experiment checks (`experiments-v2/…`, `artifacts/fbe/…`, `Tests/ExperimentFixes`) | Receipts of runs next to the checks themselves | needed | by default, **redirect** |
| The tree of quality results | Results of quality measurements | **not needed at all** | — |

### Why for training artifacts the verdict is taken by the actual path of the run

The architect's correction of 9 November 2026, after measuring the live tree.

The stable parent of the attempt `training-artifacts/engineering-checks/rp01-stage-timing-20261016`
is already tracked by the repository (228 files in 36 subfolders). Every run creates a **new
unique** folder of the form `parity-…`, `runner-…`, `admission-…`. So this writer structurally does not overwrite foreign published
bytes.

Two extremes follow from this, and both are wrong:

- to judge whether something is published **by the stable parent**: the refusal would always fire, and the check
  could never record an observation again. This directly breaks the rule "evidence
  is submitted to the repository and not erased";
- to judge **by the unique child folder and consider the protection switched on**: it is always empty,
  the refusal will never fire, and the protection adds nothing while the path is unique.

The accepted decision: a sink with the policy of refusal, the verdict by the **actual target path**.
Today the refusal does not fire even once, and this is right: writing an observation succeeds. It will fire
only if someone later passes an already published path: then the write will be visibly
rejected by an exception with the exact path. A redirect is forbidden here: nothing may be ignored under
the training artifacts.

## Writers that have been switched to the sink

"Tracked files" is the number of files that the repository tracks in the target folder as of
9 November 2026. "Date" is the first commit that brought the use of the sink into this file.

| Trial | What it checks | Target folder | Policy | Tracked files | Date |
|---|---|---|---|---|---|
| `DpoStepVectorTimingTests` | the time of preference training steps | `training-artifacts/engineering-checks/rp01-stage-timing-20261016/<run folder>` | refusal, the verdict by the actual path | 228 (at the parent) | not committed at the moment of the record |
| `PromptToTaskP7AGeneralizationRepairTests` | a repair of generalization in the task "from a request to a task" | `artifacts/smart-skills-semantic-quality-completion/p7a-prompt-to-task-generalization-repair` | refusal | 5 | 2026-11-09 |
| `PromptToTaskP7EvalAblationTests` | an evaluation with ablations in the task "from a request to a task" | `artifacts/smart-skills-semantic-quality-completion/p7-prompt-to-task-eval-ablation-review` | refusal | 9 | 2026-11-09 |
| `PromptToTaskP7GFormalEvalAblationConfirmationTests` | a confirmation of the ablations in the task "from a request to a task" | `artifacts/smart-skills-semantic-quality-completion/p7g-prompt-to-task-formal-eval-ablation-confirmation` | refusal | 9 | 2026-11-09 |
| `TranslationTrainingJsonPolicyReuseAllocationTests` | the cost of recording a lesson by the translation executor unit: common parse settings instead of creating new ones for every lesson (row 41 of the queue of transfers, work identifier FIX-JO) | `artifacts/fbe/FIX-JO/attempt-0001` | redirect | 0 at the moment of the record | 2026-11-09 |
| `EmbeddingLearningReachabilityTests` | the reachability of embedding learning | `experiments-v2/RP01-MICRO/P1101/results/attempt-0001` | redirect | 13 | 2026-11-09 |
| `P4801WeightingCurriculumCeilingTests` | the ceiling of the weighting curriculum | `experiments-v2/RP01-MICRO/P4801/results/attempt-0003` | redirect | 7 | 2026-11-09 |
| `P4901FinitenessGovernedWarmStartTests` | a warm start under a finiteness control | `experiments-v2/RP01-MICRO/P4901/results/attempt-0003` | redirect | 8 | 2026-11-09 |
| `P5201RejectedAnnotationAddressArmsTests` | the addresses of rejected marks | `experiments-v2/RP01-MICRO/P5201/results/attempt-0002` | redirect | 7 | 2026-11-09 |
| `P5801CorrectiveLessonCounterExampleArmsTests` | counterexamples of a correcting lesson | `experiments-v2/RP01-MICRO/P5801/results/attempt-0002` | redirect | 8 | 2026-11-09 |
| `ProbeNeuralNetworkGradientTests` | the gradient of a probe network | `experiments-v2/_runners/C04-PROBENN-BACKWARD-attempt-0001` | redirect | 6 | 2026-11-09 |
| `TranslationBatchJsonLearningTests` | training by a batch in the JSON format | `experiments-v2/_runners/FIX-P53-BATCH-JSON-attempt-0001/receipts` | redirect | 7 | 2026-11-09 |
| `TranslationExactTopicMemoryTests` | the exact memory of a topic | `experiments-v2/_runners/FIX-P51-TOPIC-attempt-0001/receipts` | redirect | 8 | 2026-11-09 |
| `TranslationRequiredWholeTermLearningTests` | learning a mandatory whole term | `experiments-v2/_runners/FIX-P56-WHOLE-TERM-attempt-0001/receipts` | redirect | 3 | 2026-11-09 |
| `TranslationSourcePolarityLearningTests` | the polarity of the source | `experiments-v2/_runners/FIX-P55-SOURCE-POLARITY-attempt-0001/receipts` | redirect | 11 | 2026-11-09 |
| `TranslationLateCorrectionAnnotationConsistencyTests` | the consistency of late corrections | `artifacts/fbe/FIX-P52-TAGS/attempt-0001` | redirect | 7 | 2026-11-09 |
| `TranslationWordRoleConsistencyTests` | the consistency of the role of a word | `artifacts/fbe/FIX-124-S05/attempt-0001` | redirect | 16 | 2026-11-09 |
| `TranslationBatchTypeMismatchRollbackTests` | a rollback on a mismatch of the batch type | `Tests/ExperimentFixes` | redirect | 195 | 2026-11-09 |

Writers switched to the sink in total: **17**, of them **4** with the policy of refusal.

Separately: `WarmupFirstSupervisedUpdateTests` (the first training update after the warmup)
uses only the check of being published, without a write through the sink. This is a **reader of the
verdict and not a writer**; it is not part of the count of writers.

## Checked and turned out false

| What was checked | Why it turned out to be a false finding |
|---|---|
| Five candidates for writing into training artifacts | The root turned out to be fake: it resolved into a temporary folder with a fake solution file and not into the working copy. The names of these five candidates were not passed to me in the work order; I did not restore them from memory |
| Matches of the sink's name in text as a measure of coverage | A static measurement by matches gave contradictory numbers twice: it does not tell a writer into the working copy from a write into a temporary folder and does not tell a writer from a reader of the verdict |
| Reading with a check of the fingerprint | Such a trial only compares bytes already published and writes nothing; it does not need the sink |
| The name of a tree inside an exclusion filter | A match of the name of a tree in a filter string does not mean a write into this tree |

A separate false alarm about this same writer: it was expected to overwrite published
bytes. The measurement showed that it does not: every run creates a new unique folder. The danger
here is not overwriting but the **form of the repository**: unpublished leftovers of runs inside
a published tree.

## Not checked yet

Honestly: there was no systematic pass over the other trials.

- Trials that mention the tree of evidence in their text and do **not** use the sink: **97**.
- Of them, the ones that also create folders or write files: **65**.

This is a **pool of candidates and not a list of writers**. From the experience of five false findings, most of such
trials write into a temporary folder. The sign by which a candidate is confirmed: the root
really resolves into the working copy (checked by the existence of the project file in this
root), and the target folder lies in one of the trees of the table of decisions above. It has to be checked
by reading the code that resolves the root and not by a match of strings.

## The state of the tree of training artifacts as of 9 November 2026

`training-artifacts/engineering-checks/` has three tracked roots of engineering checks:
`dpo-zero-weight-exclusion-20261102`, `rp01-stage-timing-20261016`,
`runner-bounded-deadline-20261108`; 279 tracked files in total.

Inside `rp01-stage-timing-20261016` after the transfer and the checking runs:

| What | How many |
|---|---|
| Folders on disk | 98 |
| Of them tracked by the repository | 36 (228 files) |
| Of them created by the checking runs of this transfer | 32 (148 files) |
| Of them **empty**, without a single file | 30 |

The numbers add up: 36 + 32 + 30 = 98.

The rule of storage is kept: ignored paths under `training-artifacts` are 0 (the
negation rule wins, the path is explicitly included).

### An important clarification to the count of unpublished leftovers

The former measurement of the disk gave "50 unpublished leftovers of past runs". The analysis
showed that these are not 50 leftovers with evidence but **30 empty folders plus 20
folders of the same checking run** (now there are 32 of them). The repository shows only 32
untracked paths, because it tracks files and not folders: an empty folder does not exist
for it.

A practical conclusion for the decision about the form of the repository: not 50 leftovers have to be submitted to the repository
but only the folders with files. Thirty empty folders contain no evidence at all:
they are traces of runs that created the root and wrote nothing into it.

The decision about the leftovers is made by the owner of the tree: either the folders with files are submitted to the repository
as observations, or the check receives a run folder outside the published tree. The second
way requires a separate decision, because a redirect into an ignored folder under the
training artifacts is forbidden.
