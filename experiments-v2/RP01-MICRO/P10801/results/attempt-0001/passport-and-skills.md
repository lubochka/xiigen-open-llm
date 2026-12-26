# The passport of experiment 108 (P108-PRIMARY-01) and the stack of skills

Executor: Opus 5 (`claude-opus-5`), the default session mode, without a reassignment of the model.
Checker: the check was not performed (an independent checker was not assigned by this work order).
The directory of the host: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10801`.
The directory of the results: `.../results/attempt-0001`; before this work only `Experiment.csproj` lay in the directory of the host,
there was no former attempt with a result, there was nothing to overwrite.

## Four lines before the first lesson

**expected_positive_example.** The input `implement change before reviewing code` (an exam input,
not part of the training), the identifiers of the predicates `implement,review` in a write-protected wrapper.
The expected answer is the route "build first" (`build-first`) and the steps `implement,review`, and
the identifiers must reach the second half of the query vector. A positive training signal is
the transition "there is no answer" → "the right route and the right order of the steps" exactly from the trained memory.

**false_PASS_that_I_must_exclude.** The first: to accept "the route is right, the steps are reversed" as a
success. The order of the steps is the very subject of the lesson. The second: a constant label; if the reader always
answered "review first", it would get not more than 2 of 4 on the exam and 4 of 8 on the control rows; these
thresholds are written next to every number of accuracy. The third, the main one for this card: to declare
"the carrier is supported" because the check by type (`is`) returned true for a cast to an interface.
A cast of `string[]` to `IReadOnlyList<string>` does NOT create a new runtime type, therefore what
serves as the proof is the actual vector and the chosen record and not the check by type alone. The fourth:
to count a general runtime exception as a named refusal.

**actual_consumer.** `LearnedUnitRegistry` (the boundary of an ordinary consumer inside the host
of the experiment) → `KnnLogicalUnit<string, OrchestrationAnswer>.ExecuteAsync` → `LogicalUnitResult.Output`
(the route and the steps) and `LogicalUnitResult.PredicateIds` (the identifiers in the answer). The honest limit: in
the product code `KnnLogicalUnit<,>` has NO callers, therefore the "product path" here is the
product reading method of the unit itself (`ExecuteAsync`, line 366 of the source file) and not a
product flow that calls it. The registry and the panel are the harness of the experiment.

**recovery_after_issued_training.** There is one training per attempt. Right after it the state
is saved into `results/attempt-0001/state`: the neighbour index (`S0.index.json`), the word-piece
vocabulary (`S0.tokenizer.json` plus the signature `ComputeStateSha256`), the map of the records (`S0.examples.json`) and the
settings (`S0.config.json`). If the report or a late stage fails, the recovery reads exactly this
saved state, and the number of additional trainings is zero. The unit has no native loading point,
therefore the identity of the state in the arms is `SAME_LIVE_OBJECT_READ`: both arms read one live object.

## Two physical attempts of the run

The first physical attempt stopped with code 3 ("arm A did not prove the product path") BEFORE the comparison
of the arms. The cause is a defect of the host of the experiment itself and not of the product, the set or the reference: the block of the proof
of the product path built the vector from an empty field of the value of the carrier instead of the actual value
of this input. All readings of the first attempt are kept whole in `raw/aborted-run-1` together with the cause
in `why.json`; its expense (one training, eight presentations of lessons, four cold observations,
eight training control readings, twelve observations of arm A) is included in the accounting. The dose per attempt was not
changed. Over both attempts: trainings 2, presentations of lessons 16.

## Five questions before the execution

| Question | Concrete evidence of this experiment |
|---|---|
| What is trained and who reads it? | The topic is the orchestration of work with code, the task is to choose the route and the order of the steps. The recipient of the lesson is `KnnLogicalUnit<string, OrchestrationAnswer>`; the mechanism is the word-piece vocabulary plus the neighbour index; the owner of the state is the trained unit itself; the ordinary consumer is its own `ExecuteAsync` through the registry |
| What exactly differs? | Exactly one factor: the intake of the predicate identifiers. There is one common S0, there is one training, the panels are frozen, both branches are really reached |
| What will the checker notice? | The fields of the real result: the route, the steps, the identifiers in the answer, the confidence, the answering record, the sum and the occupied places of the second half of the vector, the signature of the vector. A reachable corruption: reverse the steps of the answer and the order of the delivered identifiers. A refusal with a concrete cause: `PREDICATE_IDS_NULL_ELEMENT` |
| What is paid for? | A panel of 36 requests, two unfit inputs with four accesses to the readers, in total 40 actual accesses with 38 assigned; two physical attempts of the run, two trainings, 16 presentations of lessons; the nested axes (the searches inside the product reading, the searches of the seam, the constructions of the vector without a search) are counted separately |
| What will happen after an error? | The stage and the saved state are named: after the training the state lies in `state/`, a repair of the report is permitted without a new training. The first attempt failed before the comparison of the arms: its bytes are kept and not rewritten |

## Five results separately

| Field | Value of this experiment |
|---|---|
| process_status | the process is completed, exit code 0, the final stage is the writing of the readings; the first physical attempt ended with code 3 and is kept |
| measurement_status | the calibration of the evaluator (5 of 5), the control by a corruption of real data (the verdict changed) and the proof of the product path (12 of 12) are passed |
| budget_status | the panel 36 of 36; unfit inputs 2 with 4 accesses; the count of accesses is exceeded by 2 with a named cause; two physical attempts are counted |
| hypothesis_result | the delivery of the identifiers into the features: arm A 4 of 12, arm B 12 of 12; the mean confidence 0.6030 against 0.8773; the accuracy of the route 12 of 12 in both arms |
| transfer_status | not proven: an ordinary product flow does not call this unit |

## The sources that were read

| Source | What was taken from it |
|---|---|
| `docs/plans/replanning-possible-diffs/experimets/cards/P108-metadata-carrier.md` | the passport: the hypothesis, the source address, the assigned comparison, the budget, the controls, the paths of the host and of the results, the skeleton of the report |
| `.../34-P-experiment-execution-contract.md` | the order of the execution, the composition of the output files, the limits of the build and the run, the rule "an exclusive claim before the first access to the model" |
| `.../35-P-fixture-packs.md`, the section "U-OR" | eight lessons, four exams, the thresholds of degeneration, the rule of one training for a comparison of readers |
| `.../39-transfer-evidence-contract-2026-10-30.md` | a single record of the planned expense before the first call, the accounting of the past physical attempts, the keeping of the representation actually read |
| `.../40-effective-executor-context-2026-11-02.md` | the roles of the skills, the limits of the authority, the behaviour on a failure |
| `.../codex-41-post107-executor-checks-2026-11-02.md` | the five questions before the execution, "the evaluator must not know which error is expected from it", the five results separately, the identity of the state |
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` | the original intake of the identifiers (line 366), the builder of the vector (line 452), the normalization (line 491); the signature of the file `3dfc1e9f40f0800e6cb8b431efc1609dbce1d08a9fc35d1e8a5ea298b2b5d70a` |
| `00.Core/LogicalContracts.cs` | the contracts of the request and of the result of the logical unit |
| `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs` | the policy of owning the answer: for a mutable type of the answer an explicit policy of copying is passed |
| `experiments-v2/RP01-MICRO/P10701` | the sample of the composition of the artifacts of the previous experiment: `Program.cs`, `Run-Experiment.ps1`, `Experiment.csproj`, the composition of `results/attempt-0001` |

## The loaded rules and skills

Before the work the following were read freshly and in full: `AGENTS.md` (8705 lines), `CLAUDE.md` (4373 lines),
`docs/RUSSIAN-STATUS-AND-EXECUTION-LOG-TEMPLATE.md` (410 lines) and eighteen files of skills in
`docs/skills/` (17784 lines in total): the classifier of the behaviour of the architect, the startup of a planning
session, plan review, generated code review, code exploration, code execution,
implementation integrity, test integrity, the authorship of prompt edits, skill injection, the output
readability gate, the dictionary of human communication, the golden rule of a task slice, verification before
completion, claim verification, scepticism towards the conclusion, the decision about a trainable architecture,
the human-readable architecture audit. There are no skipped files.
