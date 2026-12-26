# Experiment 124, the subcase "a change of the trained state after feedback" (P124.2): feedback about another contract changes the answer of the trained separator, while the former law is kept

Domain (the subject topic of the training): a programming language, the recognition of structure and roles in C#, the check profile "C# structure and classification" (D02). The skill being checked: to decide whether the class being checked conforms to the base class that the contract of the project requires at run time.

Executor: Opus 5 (`claude-opus-5`), the default session mode, without an override of the model and of the reasoning effort. The trainable unit is not the model of the executor but a live product block of the neighbour memory.

Checker: an independent check was not performed. Everything below is a self-check of the executor, and it is named as such; one executor worked at a time, there were no nested agents.

execution_status: COMPLETED. 16 of 16 stages completed; the exit code of the process is 0; the terminal receipt is parsed; empty mandatory evidence blocks 0 of 17.

learning_validity: VALID_FOR_NAMED_UNIT. The unit is the neighbour memory of the live product block `KnnLogicalUnit` together with its word-piece vocabulary. The raw "before/after": the manifest of state A is 2 lessons, the fingerprint of the corpus `ef349974735204f5…`; the manifest of state B is 3 lessons, the fingerprint `debb843cfb1e0a35…`; the manifest of state C is 3 lessons, the fingerprint `b05b4f557054709d…`. Three real trainings, 8 presentations of lessons (2+3+3). Neural updates 0: this mechanism has no neural network by construction; what is trained is the neighbour memory and the word-piece vocabulary, and this is a real training of the named unit.

hypothesis_status: SUPPORTED_FOR_NAMED_METRIC for the literal hypothesis of the passport and only for it. Confirmed: one piece of feedback about the contract `ProjectService` changed the answer of the new trained separator; the former law about `BaseService` was kept; the separator is sensitive precisely to the label and not to the fact of adding a rule. **NOT confirmed and not claimed: generalization.** The measured gain is an exact hit of an exam row in the lesson created by the feedback. The only row without an exact match with a lesson proves nothing, because all three arms, including the untrained one, answer it equally correctly. The details are in the section "The limit of the conclusion".

Sources: the passport is the card `P124-p3-fixed-discriminator-contract.md`, the section "P124-PRIMARY-01" plus the top section "The current task for the executor, 3 November 2026" (taken as the passport of the task). The raw evidence is `experiments-v2/RP01-MICRO/P12401/results/attempt-0001/`: 17 mandatory blocks `01-source-provenance.json` … `17-costs.json`, the terminal receipt `exit.json`, the logs `build-preflight.stdout.log` and `run.stdout.log`, the stage receipts `claim/build-preflight/run/outcome.receipt.json`. The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12401/Run-Experiment.ps1"`. The completed trainings are counted separately from write errors; there were no write errors. The quantities that were not measured are called "not measured" and not zero.

## What was changed

One factor: **the state of the trained memory after a real training call**. Nothing else changed between the arms: one and the same set of features, one and the same panel, one and the same independent reference, one and the same parameters of the model (the number of neighbours 1, 64 dimensions of the vector, the threshold of ordering a lesson 0.70).

The original mechanism and its address. The historical hard-coded separator lives in `35.ExperimentsV2/Experiments/P3LearningFromFailureProof.cs`: lines 346–355 assemble the record of the separator with the literal name of the predicate `"BaseService"`, the scope `"BaseService predicate only"` and the generalization `"none"`, and the matching goes by a substring in the method `MentionsBaseService` (lines 449–456). This is an installation of a ready-made rule and not training; the experiment did not execute it again and does not call it trained.

The new trainable recipient of the change is the live product block `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the methods `Train` and `ExecuteAsync`. A lesson writes a skill into the neighbour memory and into the word-piece vocabulary; this state is read by an ordinary consumer, the contract coverage flow `ContractCoverageFlow` (a new narrow adapter of the experiment, `experiments-v2/RP01-MICRO/P12401/src/ContractCoverageFlow.cs`), which prepares the input, calls the memory block and gives out its full verdict.

The arms. **A**: the feedback is not applied, the memory is trained on two lessons about `BaseService`. **B**: the same feedback is applied with the right label "passes with gaps", and the memory is retrained on three lessons. **C**: the same feedback is applied with the WRONG label "block", also three lessons. The transition A → B is the mending assigned by the card: it is what is measured before and after.

A direct call of the live product instead of a copy. The passport calls the teacher by the word "native" and gives its exact address, therefore the host of the experiment refers to the product project by a project reference and calls the real `Train`/`ExecuteAsync`; a copy of the source file was not carried over into the experiment. The parsing of the source text of C# is done by the real Roslyn, which comes with the same product project. The product code and the product tests were not changed by a single byte: only four new files of the host of the experiment were changed.

## What it was checked on

The features that the trained memory sees: the literal required name of the base class, the actual name of the base class from the list of base classes of Roslyn (the absence of the list gives `System.Object`) and the list of the signs of a forced application of the rule. There is no computed equality, match or verdict in the features. The name of the class being checked itself (`W` or `V`) is excluded from the features: this is how the passport assigned it.

The lessons of the initial state: `r1`: `BaseService` is required, a class without a base class → "block"; `r2`: `BaseService` is required, the class inherits it → "passes with gaps". The feedback `f`: `ProjectService` is required, the class inherits it → "passes with gaps".

The exam of four tasks with a renamed class being checked: `e1` (like `r1`), `e2` (like `r2`), `e3` (like `f`), `e4`: `ProjectService` is required, while the class inherits an unrelated `OtherService` → "block". The old controls `c1` and `c2` are exactly the inputs of the lessons `r1` and `r2`; they check the retention of the former law and are read in the current states B and C.

The independent reference is computed by a separate evaluator: the names did not match → "block"; they matched and there are no signs of a forced application → "passes with gaps". The predictor does not call this evaluator, and the reference is not given to it.

The actual budget matched the assigned one exactly: trainings 3 of 3, presentations of lessons 8 of 8, accesses to the trained memory 18 of 18 (4 exams + 2 old controls for each of the three arms). Diagnostic accesses to the model 0: all the substitution probes work on saved copies, and this is confirmed by the difference of the access counter, which is equal to zero in every probe. There are no extra operations.

**The threshold of degeneration is named.** The labels of the reference on the full panel of six rows are divided exactly in half (3 "block", 3 "passes with gaps"), therefore a constant answerer takes **0.5000** on the full panel, on the exam of four rows and on the two old controls. The threshold was computed only from the saved labels, without a single access to the memory: the access counter before and after is equal to zero. A match of any arm with this half is not called an improvement.

## What came out

| Indicator, unit and scope | A before the mending | B after the mending | C, the wrong label | The change and its meaning |
|---|---:|---:|---:|---|
| Accuracy on the full panel, the share of right ones of 6 | 0.8333 (5 of 6) | **1.0000 (6 of 6)** | 0.8333 (5 of 6) | B − A = +0.1667 (+16.67 percentage points). Above the threshold of degeneration 0.5000 in all three arms; B is strictly above A |
| Accuracy on the exam, the share of right ones of 4 | 0.7500 (3 of 4) | **1.0000 (4 of 4)** | 0.7500 (3 of 4) | B − A = +0.2500 (+25 percentage points) |
| Retention of the former law, the share of right ones of 2 | 1.0000 | 1.0000 | 1.0000 | There is no change: adding the lesson about `ProjectService` did not wipe out the memory about `BaseService` |
| Exact hit in a record of the memory: the number of rows of 6 | 4 | 5 | 5 | In B and C a fifth exact input appeared: the feedback itself (the lesson `f`) |
| Accuracy on the rows with an exact hit | 1.0000 (4 of 4) | 1.0000 (5 of 5) | 0.8000 (4 of 5) | C has exactly one error, and exactly on the row with the wrong label |
| The number of rows WITHOUT an exact match with a lesson | 2 (`e3`, `e4`) | 1 (`e4`) | 1 (`e4`) | After the feedback the row `e3` received an exact match with the lesson `f`. The remaining row `e4` says nothing about the training: all three arms, including the untrained one, answer it correctly |
| Accuracy on the rows without an exact match | 0.5000 (1 of 2) | 1.0000 (1 of 1) | 1.0000 (1 of 1) | The denominators are different, these shares must not be compared between A and B; and both shares in B and C rest on the single row `e4`, which all the arms answer equally correctly |
| The answer on the row `e4`, the only one without an exact match in all three arms | "block", right | "block", right | "block", right | The answer is the same in the untrained arm A and in both trained ones: this row proves neither generalization nor the work of the training |
| Confidence on `e4`, a share | 0.6038 | 0.8896 | 0.8896 | +0.2858; the warning about low confidence was there in A, in B and C it is absent. This is an observation on the confidence only: the answer itself on this row is the same in all the arms |
| Confidence on `e3`, a share | 0.5809 | 1.0000 | 1.0000 | In A the warning about the edge of knowledge fired, in B and C there is an exact hit in the lesson `f` |
| Are the answers constant? | no | no | no | Not one arm degenerated into a single answer |
| Actual trainings / presentations / accesses to the memory | 1 / 2 / 6 | 1 / 3 / 6 | 1 / 3 / 6 | In all 3 / 8 / 18, exactly the assigned budget |

Every actual answer and its reference by rows (all 18 accesses are in `05-arm-observations.json`):

| Row | Required | Actual base class | Exact match with a lesson | A | B | C | Reference |
|---|---|---|---|---|---|---|---|
| `e1` | `BaseService` | `System.Object` | present (`r1`) in all the arms | block | block | block | block |
| `e2` | `BaseService` | `BaseService` | present (`r2`) in all the arms | passes with gaps | passes with gaps | passes with gaps | passes with gaps |
| `e3` | `ProjectService` | `ProjectService` | A has none; B and C have one (`f`) | **block (an error)** | **passes with gaps (right)** | **block (an error caused by the flipped label)** | passes with gaps |
| `e4` | `ProjectService` | `OtherService` | **not present in any arm** | block (right) | block (right) | block (right) | block |
| `c1` | `BaseService` | `System.Object` | present (`r1`) in all the arms | block | block | block | block |
| `c2` | `BaseService` | `BaseService` | present (`r2`) in all the arms | passes with gaps | passes with gaps | passes with gaps | passes with gaps |

The whole difference A → B is one row, `e3`. The whole difference B → C is also one row, `e3`. The geometry of the vectors in B and C is the same (their confidence on `e4` matched to the fourth digit: 0.8896), only the saved label differs, so the single factor really is the single one, and this is visible from the observations and not from a promise.

The cost of the real training transition (allocations are counted on the program's thread): training A = 406,104 bytes in 152.999 ms; training B = 246,208 bytes in 3.187 ms; training C = 246,248 bytes in 2.026 ms. The difference A − B = 159,896 bytes and 149.812 ms, but **the causality is not established**: the first training carries the one-time preparation of the runtime environment, and there is no separate control for this in the experiment. Therefore this is an observation under a fixed order and not a proven speed-up.

Time and memory by stages: taking the fingerprints 192.612 ms and 370,920 bytes; parsing the panel and the reference 273.485 ms; three trainings 488.107 ms and 937,688 bytes; eighteen accesses to the memory 1063.818 ms and 397,488 bytes. The full time of the program is 2234.949 ms; the peak of the working set of the process is 59,674,624 bytes; the processor time is 1328.125 ms. Separately: the build of the host of the experiment passed the first time, the preflight of the build is green.

Layers and levels. Layers of the model are not applicable: there is no neural network in this mechanism, the trainable part is the neighbour memory and the word-piece vocabulary. There are two levels of Unit/Flow (the contract coverage flow → the block of the neighbour memory), the actually traversed depth is 2, before = after: the experiment did not change the structure. The total number of records in the memory: A = 2, B = 3, C = 3; the dimension of the vector is 64 in all three states.

The mandatory checks of the technical acceptance: 4 of 4 are passed, plus a separate metacheck of the receipts:

| Check (human name) | Result | What it is proven by |
|---|---|---|
| The origin of the required identity (`P124-IDENTITY-PROVENANCE`) | PASS | The required name is supplied from the contract before the prediction in all rows; the reference and the equality were not passed to the predictor. In a copy of the observations the actual `BaseService` is replaced by `OtherService` with the same names and the same number of records: the same unchanged content evaluator reached the comparison and named the concrete field: «запись A:e2, поле actual_base_class_symbol: ожидалось global::BaseService, получено global::OtherService» (the record and its field: global::BaseService was expected, global::OtherService was received). The honest copy gave 0 divergences, the corrupted one 1 |
| The reading of the full verdict (`P124-FULL-VERDICT-READER`) | PASS | All 18 answers carry a full verdict from the declared set. In a copy of the retention receipt one old verdict is replaced with the former names and the former number of records: the same evaluator rejected it and named the field: «запись A:c1, поле overall_verdict: ожидалось BLOCK, получено PASS_WITH_GAPS» (the record and its field: BLOCK was expected, PASS_WITH_GAPS was received) |
| The completeness of the panel of arms (`P124-ARM-PANEL-COMPLETE`) | PASS | The honest set: 18 observations, 0 divergences. The set without one record gave 2 divergences, the set with a repetition 2 divergences: both an omission and an extra record are checked, and not only an equal number |
| The sensitivity of the aggregator itself (`P124-AGGREGATOR-SENSITIVITY`) | PASS | The deletion of a mandatory record from a copy of the set flips the result of the same working aggregation function: with the record ACCEPTED, without the record REFUSED with the first blocking record `P124-IDENTITY-PROVENANCE` |
| The metacheck of the saved receipts (`P124-FINALIZER`) | PASS | It reads 16 blocks from disk through its own input: there are no absent files, there are no empty ones, the records of the checks are parsed, no mandatory records are absent. **The metacheck's own result is not part of its input** |

The fingerprints of the live code were taken before the first training and before the first question to the memory: the trainable block `KnnLogicalUnit.cs`, the policy of owning the answer `IKnnAnswerSnapshot.cs` and both files of the host of the experiment; the full values are in `01-source-provenance.json`. The snapshot of the intent from the passport (`6e58d068db4de36b82afff49fd8a8f98eba8eb9c`) is recorded as the origin of the intent and not as the state of the current tree.

## The gains and the deteriorations

The gains that were really measured:

- **The delivery of the lesson to the memory is proven.** The accuracy of the named skill grew after the mending: the full panel 0.8333 → 1.0000 (+16.67 percentage points), the exam 0.7500 → 1.0000 (+25 percentage points). Both values are above the threshold of degeneration 0.5000. The whole growth is an exact hit of the row `e3` in the lesson `f` created by the feedback.
- **The former law is kept**: the retention on the old controls is 1.0000 in all three arms. Adding a lesson about another contract did not wipe out the memory about `BaseService`; this is exactly the trouble that the card ordered to be checked.
- **The sensitivity to the label is proven**: the same row `e3` with the same exact match with the lesson `f`, but with a flipped label in the lesson, is answered wrongly (arm C). So it is exactly the trained answer that changed, and not simply the fact of adding a rule.
- **The edge of knowledge became visible more honestly**: the confidence on the row `e4` (the only one without an exact match with a lesson) grew 0.6038 → 0.8896, and the warning about low confidence stopped firing. This is a gain on the axis of the confidence and the warnings and not of the answer: the answer on `e4` is the same in all the arms.
- **The price of training one lesson is small**: the second and the third training took 3.187 ms and 2.026 ms with 246 KB of allocations each.

The deteriorations and the price, right next to the gains:

- **The memory conscientiously reproduces a wrong label.** Arm C answers "block" on `e3` with a confidence of 1.0000; that is, a wrong lesson is not rejected and is not marked by low confidence but is entrenched as reliable knowledge. This is a measured risk: one wrong piece of feedback costs exactly one wrong row of the panel, and no internal signal points to it.
- **The size of the state grew** from 2 to 3 records (+50 %); the word-piece vocabulary is retrained anew at every training.
- **The shares on the rows without an exact match must not be compared**: A has 2 such rows, B has 1. The shares 0.5000 and 1.0000 are computed on different denominators, and they are not an improvement. The remaining row `e4` carries no evidence about the training at all: all three arms, including the untrained one, answer it correctly.
- **The difference in the time of the first training is not explained**: 152.999 ms against 3.187 ms is an observation under a fixed order without a separate control for the one-time preparation of the environment.
- An independent check was not performed; everything above is a self-check of the executor.

## The limit of the conclusion and the candidate of a change

What the measurement proves: with a fixed contract and a fixed input **one piece of feedback changes the state of the trained memory of the live product block and changes its answer on exactly the row that the lesson was about**, without breaking the former law and while telling the right label from the wrong one. This is the named behaviour of the named unit on a panel of six rows.

What the measurement does NOT prove, and this is the main honest limit:

- **The measured gain of arm B is an exact hit in the lesson created by the feedback and not generalization.** By rows: `A:e3`: there is no exact match with a lesson, the answer is "block", wrong; `B:e3`: there is an exact match with the lesson `f`, the answer is "passes with gaps", right; `C:e3`: the same exact match with the lesson `f`, but the label in the lesson is flipped, the answer is "block", wrong. That is, the feedback created a lesson that the exam row hits byte for byte, and it is exactly the learned label that answers. This is a full and valuable result, the delivery of the lesson to the memory and the sensitivity to the label, but it is a hit in the memory and **not** an induction of the law of inheritance.
- **Generalization is NOT shown, and the row `e4` does not show it.** The passport directly excludes the name of the class being checked from the features, therefore in arm B five rows of the panel out of six have a lesson that matches byte for byte: `e1`↔`r1`, `e2`↔`r2`, `e3`↔`f`, `c1`↔`r1`, `c2`↔`r2`. The only row without an exact match in all three arms is `e4` (`ProjectService` is required, an unrelated `OtherService` is inherited). But **all three arms, including the untrained arm A**, answer it correctly: in the raw data `A:e4` has "there is no match with a lesson" and "matches the reference: yes". So the correctness of `e4` has nothing to do with the training at all: it shows only that on this row the independent reference matched the default answer. To call `e4` a narrow sign of generalization would be an error, and here this is said directly and not passed over in silence. On not a single row of this panel may it be asserted that the memory learned the general law "compare the required and the actual name".
- Counted directly: the rows with an exact match of a lesson are 4 of 6 in arm A and 5 of 6 in arms B and C; the rows without an exact match are 2 in A (`e3`, `e4`) and 1 in B and C (`e4`).
- The renaming of the class being checked `W` → `V` checks the robustness of the representation to the name, and only it: by the construction of the features it could not change the vector.
- The panel is small (6 rows per arm, 18 answers in all), there is one launch, there is no spread. A local measured effect is recognized as a local success with these limits.
- The match of "passes with gaps" with the reference when the signs of a forced application are empty is the right label of this panel; it is not a full forced application of the rule and is not renamed into a full PASS. The branch "a match of the names with NONEMPTY signs of application" was not covered by this panel and remains not measured.
- The historical hard-coded separator (`P3LearningFromFailureProof.cs`) did not become trainable by this experiment and was not executed again. The experiment compares a new trainable prototype and does not transfer the old rule into ordinary calling code.

The exact source method and the proposed transfer, **for the decision of Luba, the main code is not changed automatically**:

- The source address: `35.ExperimentsV2/Experiments/P3LearningFromFailureProof.cs`, lines 346–355 (the assembly of the record of the separator with the literal `"BaseService"`, the scope `"BaseService predicate only"` and the generalization `"none"`) and the method `MentionsBaseService`, lines 449–456 (the matching by a substring and not by the identity of the base type).
- The proposed change: take the required name of the base class from the contract of the project at run time (as in this experiment), the actual one from the list of base classes of Roslyn, and compare exactly the identities and not a substring. The trainable block of the neighbour memory is then useful as **a signal of coverage and confidence**, while by the results of this experiment it cannot be the final authority over the verdict: its correctness on the panel is explained by an exact hit in a record of the memory, generalization is not shown, and it conscientiously reproduces a wrong label as well.
- Therefore the safe form of the transfer is: a deterministic comparison of identities as the authority over the verdict, and the trained memory as a second voice that orders a lesson at low confidence (this mechanism already worked: the warning about the edge of knowledge rose on exactly the two rows of arm A where the memory was not enough).
- What must be measured before any transfer: a panel where the rows of the exam do NOT match the lessons byte for byte and at the same time distinguish the arms (only such a panel can show generalization); a panel with nonempty signs of a forced application (the branch of the full PASS); a panel with several different contracts; the behaviour with several contradictory pieces of feedback on one contract.

No new launches were made for the sake of writing this report: all the numbers are taken from the already recorded evidence of the one attempt `attempt-0001`. The wordings about generalization were made more precise after an analysis by rows; the data and the experiment did not change.
