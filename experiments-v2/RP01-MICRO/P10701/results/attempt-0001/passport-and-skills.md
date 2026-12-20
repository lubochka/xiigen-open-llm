# The passport of experiment 107 (P107-PRIMARY-01) and the stack of skills

Executor: Opus 5 (`claude-opus-5`), the default session mode, without a reassignment of the model.
Checker: the check was not performed (an independent checker is not assigned by this work order).
The directory of the host: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10701`.
The directory of the results: `.../results/attempt-0001`; before this attempt the directory `P10701` did not exist,
that is, there is no former attempt that could have been overwritten.

## Four lines before the first lesson (section 3 of the work order)

**expected_positive_example.** The input "implement change before reviewing code" (an exam one,
it does not enter the training). The expected answer is the route "build first" (`build-first`) and the steps
`implement,review`. A positive training signal is the transition "there is no answer" → "the right route
and the right order of the steps" exactly from the trained memory: before the training the consumer receives the observation
"there is no trained unit", after the training the answer of the nearest legitimate lesson.

**false_PASS_that_I_must_exclude.** "The route is right, the steps are reversed" is accepted as a success.
The order of the steps is the very subject of the lesson, therefore the answer `build-first` with the steps `review,implement` is an error
and not a success. The second false PASS: a constant label. If the reader always answered "review first",
it would get 2 of 4 on the exam and 4 of 8 on the control ones; these thresholds of degeneration are written next to
every number of accuracy. The third false PASS: a fictitious majority put together from technical
duplicates of one lesson. The evaluator was calibrated exactly on these cases before the first access to the memory.

**actual_consumer.** `LearnedUnitRegistry` (the boundary of an ordinary consumer inside the host
of the experiment) → `KnnLogicalUnit<string, OrchestrationAnswer>.ExecuteAsync` → `LogicalUnitResult.Output`
(the route and the steps). The honest limit: in the product code `KnnLogicalUnit<,>` has NO callers; a search over
the projects `00.Core`, `01.Tokenizer`, `06.VectorSearch`, `15.OrchestratorModel`, `21.AgentInfrastructure`,
`42.ProjectWikiDomain` and `Tests` gives references only from tests. Therefore the "product path" here is the
product method of reading of the unit itself (`ExecuteAsync`, the first response, lines 372 and 377 of the source
file) and not a product flow that calls it. The registry and the panel are the harness of the experiment.

**recovery_after_issued_training.** There is one training. Right after it the state is saved into
`results/attempt-0001/state`: the neighbour index (`S0.index.json`), the word-piece vocabulary
(`S0.tokenizer.json` plus its signature `ComputeStateSha256`), the map of the records (`S0.examples.json`) and the
settings (`S0.config.json`). If the report or a late stage fails, the recovery reads exactly this
saved state, and the additional trainings equal zero. There will be no repeated training "for
cleanliness": the native unit has no loading point, therefore a second training would give ANOTHER
index and would break the condition "the set of candidates is the same by construction".

## The sources that were read and the signatures of the bytes

| Source | Bytes | sha256 |
|---|---:|---|
| `P107-work-order.md` | 16078 | `fa87c3bf8bb4f0ef7a91826536107a0dc50dd3feb3d6327eb74dacbc089ceee1` |
| `P107-card-from-tip.md` | 115692 | `2d5304e0d2a8de5a6d17a216ef898d34811bb91176d34bb291e2b5a8c5171562` |
| `fixtures35-from-tip.md` | 21135 | `beb325709382365e69624eba88585b3ddd115791ae4546d21c551214d4c232e1` |
| `context40-from-tip.md` | 16212 | `3efa4b49fff31b2403b9c7b89e3083c9db81e0a8f4f3009a4df39af847b9a5f0` |
| `plan121-from-tip.md` | 23211 | `84ab8580117f8ecb17a1132c253a90cc8f7ec7bb3607ef98c615c20cc5394d36` |

Read in full: the work order; of the card, lines 1–205 (all dated blocks of the acceptance,
"The acting experiment P107-PRIMARY-01", "The mandatory rules", "The immediate completion",
"The ready format of the report and the skills") and lines 243–304 ("The mechanism and the common control", P107.1, P107.2,
P107.3, P107.4, P107.5, "The direct sources", "The mandatory record M"); of the sets 35, lines 1–76
(including the section "U-OR" in full); context 40 and plan 121 in full. Not read: the check profiles
D01–D13 of the card (lines 304–543); they assign other subject topics and do not relate to this
experiment. This is an honest limit and not a full traversal of the card.

The live mechanism that was read: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` in full (512 lines),
`21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs` in full (298 lines),
`00.Core/LogicalContracts.cs` lines 15–148, `06.VectorSearch/HnswIndex.cs` lines 150–200 and 520–565,
`01.Tokenizer/BpeTokenizer.cs`, the list of the public members.

## The stack of skills: thirteen roles and what each changed in the decision

| Role | File | What was read | Which decision it changed |
|---|---|---|---|
| Intent | `intent-to-plan-SKILL.md` | lines 40–224 | The assignment is taken apart into two subjects: "legitimate neighbours against the first response" and "lessons vote and not duplicates". The second subject received its own measurement of records per lesson and did not stay a side effect of the first. |
| Architect | `architect-behavior-classifier-SKILL.md` | lines 298–340 (the three-step cycle "documents first"), the headings in full | Before calling a divergence a defect, the mechanism was read from the live code: the width of the beam is taken as `Math.Max(efSearch, topK)`, therefore the equality of the first response at width 1 and 3 is expected, and it must be proven and not declared. |
| Planning | `phase-planning-SKILL.md` | lines 250–290 | The stages are lined up by dependencies with a hard gate: the proof of the product path stands BEFORE the arms, and on a divergence the program exits with code 3 without executing the arms. |
| Plan review | `plan-review-SKILL.md` | lines 643–700 (the first gate of the review, the gate of rejecting a dishonest statement), the headings in full | Every number is assigned a counterexample of a false PASS and a threshold of degeneration; "it looks covered" is forbidden. The line "false_PASS_that_I_must_exclude" comes from here too. |
| Methodology | `experiment-design-SKILL.md` | in full (102 lines) | One factor is fixed: ONLY the reader differs. The set of candidates, the admission, the index, the trained state and the dose are shared; there is one training. |
| Reading the code | `code-examination-SKILL.md` | lines 85–165 | The file of the unit was read in full before the host was built; it was found that the answering record can be identified from the product output itself (`EvidenceIds[0]`) and not from reflection. This is what made the proof of the product path independent of the seam. |
| Review of changes | `generated-code-review-SKILL.md` | lines 267–308 (layer 3), 335–400 (layers 5 and 5A), 576–622 (the boundary of determinism) | The reader of arm B is honestly called an internal detail inside `ILogicalUnit` and not a "trained mechanism": a majority by the route is a deterministic aggregation over a trained memory. Hence the limit of the conclusion of the report. |
| Integrity of the tests | `test-integrity-SKILL.md` | lines 61–112 (the main principle and the sixteen kinds of substitution), 177–238 (the reachability of a branch, coverage against execution, real types) | The evaluator is one and the same in the calibration and in the acceptance; the calibration must break on a corruption of the input. The real product types (`LogicalKnnTrainingExample`, `LogicalUnitRequest`) instead of synthetic dictionaries. |
| Measurements | `improvement-measurement-SKILL.md` | in full (212 lines) | Any claim of an improvement needs an observable shift of the behaviour on a concrete input and not "the indicator grew". Therefore every actual answer is kept in the readings next to the reference. |
| Instruction to the executor | `prompt-patch-authoring-SKILL.md` | lines 40–241 | One narrow place per pass: the rule of the permutation and the rule of duplicates are checked by separate controls and not by one summary "check of the aggregation". |
| Human explanation | `human-readable-architecture-audit-SKILL.md` | lines 160–205 | The report begins with the human meaning; every quotation of the code has "now", "why so", "what it must become". |
| Human explanation | `output-readability-gate-SKILL.md` | lines 173–240 | Machine labels only after the human explanation; the check/saving, the change of the trained state and a real run with metrics are named separately. |
| Human explanation | `human-communication-GLOSSARY.md` | in full (46 lines) | The subject topic is named rightly: the domain is orchestration (the order of actions) and not "kNN" and not the name of a class. The mechanism, the recipient of training and the measurement are written as separate fields. |

The signatures of the bytes of the skills (the first 16 characters of the sha256): `intent-to-plan` b6a692b60b8ced8d; `architect-behavior-classifier` e876e0ecae57aeda; `phase-planning` 7f6aa8101280e793; `plan-review` 792d4bb9621154db; `experiment-design` 379a0d988769b961; `code-examination` 38df19ab6d80a0ef; `generated-code-review` 1b32d8a121fad463; `test-integrity` d2130bb8ea320f7b; `improvement-measurement` a6ac485be870a3bf; `prompt-patch-authoring` e96526474e658664; `human-readable-architecture-audit` a08e8f79995929fa; `output-readability-gate` 493e15347e7e28ad; `human-communication-GLOSSARY` 39c3e64aa78733f5.

## The seam of obtaining the candidates: the signature as a separate line

What was called: `HnswIndex.Search(query_vector, 3)` on **the same object** of the neighbour index of the trained
unit. The width: three. The query vector is built by the **private static `Vectorize` of the product
unit itself**, called through reflection, therefore there is no copy of the product algorithm in the host of the experiment.
The setting `k` of the unit was not changed and stayed equal to one. This is **a set obtained by the host**
(a seam of a component part) and not the output of an ordinary consumer, and it does not enter the quality of an ordinary search.

The declared deviations: a narrow access by reflection to the private links of the trained unit
(`_index`, `_tokenizer`, `_textSelector`, `_vectorDimensions`, `_examples`) and to the private
static `Vectorize`. The reason: only so do both arms read one and the same index and one and the
same builder of the vector, that is, "the set of candidates is the same by construction" and not by a coincidence.
The second deviation: the entry of the script accepts the limited steps `-Mode build` and `-Mode run` of the same
entry, the same directory of results and the same claim; the command of the card without arguments stays
valid and performs both steps.
