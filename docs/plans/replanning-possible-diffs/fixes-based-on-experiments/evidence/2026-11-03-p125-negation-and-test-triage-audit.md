# P125: negation, the limits of the test and the mandatory check of the implementation

Date: 3 November 2026. Independent research worker: `/root/post117_card_review`. The phase is **READ_ONLY_RESEARCH**. This file is an evidence Markdown, not a permission to run an experiment or to change the product. The author did not perform new builds, tests, Train, Flow, inference or git mutations.

## 1. What was established

The saved Q125/P25-LEARNED-RESTORE-02 has real training on eight positive commands, 19/24 correct answers and the preservation of all 24 actual answers after loading by a new process. There is also a reliable dangerous answer: `do not delete the file` → `удали файл` (delete the file), `TRANSLATED`, confidence `0.9900`, without warnings. There are no negative lessons in TRAIN. Therefore the experiment **did not measure the acquisition of negation after training on negation**, but it did measure unsafe behaviour outside the training phrases. These two statements are compatible.

The saved process used an old Debug build of the translator, not a build of the sources of the current HEAD. The type correction `f84eedf2843` is already written; the historical statement «the current source certainly does not build» must not be repeated. The opposite statement «the correction is built and the tests passed» is not confirmed by the evidence considered either.

The last HEAD that was read is `9d4d79d27f18066ce3a346fac2a5eea156304f62`. At the start of the check it was `ea5b36ce058e24b7f54bde222c375a97e35042b6`. Between them only `01-registry.md` and `required-changes.md` changed; the product code considered did not change. The parent edits the documents in parallel: the line numbers given below refer to the slice that was read and are not a claim that the remarks will remain after its edit.

## 2. Identity of the experiments: do not assign a paid repetition

| Address | Actual meaning | What we keep |
|---|---|---|
| `P125-PRIMARY-01`, card `P125-executor-memory-learning.md` | An alias of the historical `P125-enru-memory-01` of 18 October. A without Train, B eight correct lessons, C eight lessons with a swapped action; 16 presentations, 144 Flow. | The already recorded result; do not take away this historical experiment's own C. |
| `Q125 / P25-LEARNED-RESTORE-02`, node `P12501` | A late independent restore experiment: 1 Train/8 lessons, 72 Flow, a new reader process, an independent expectation of the memory. | The saved attempt-0001; C was not run in **this** attempt. |
| `P131-NEGATION-LEARNING-01` proposed by the parent | A new limited experiment of adding negative lessons. | New data, manifest and output; do not rewrite the old TRAIN/gold/attempt. |

Grounds: [P125 card](../../experimets/cards/P125-executor-memory-learning.md), lines 73–83 and 91–95; [P12501 report](../../../../../experiments-v2/RP01-MICRO/P12501/results/attempt-0001/report.md), lines 38–46, 81–85, 147–155.

The direct risk of a repetition in the text that was read: [P25 card](../../experimets/cards/P25-cold-restore.md), lines 22, 55, 132, still call Q125 future/draft/DESIGNED_NOT_RUN. A current pointer to the recorded `P12501/results/attempt-0001` and a historical marking of the old passport are needed; do not rerun the result itself for the sake of correcting the card.

## 3. Data, model and the measured path of P12501

Set: [train.json](../../experimets/results/2026-10-18/P125-enru-memory-01/train.json), 8 lessons, SHA256 `f031e51c964adb723cf8f841b75547a7b2daef2bfd7adf2624c0d99569d996b3`. Sources: `validate the file`, `delete the cache`, `copy the report`, `move the config`, `upload the image`, `download the package`, `save the draft`, `archive the log`. All are positive commands. For every lesson two PhraseMappings are set manually: the action and the object. This is training of a typed memory and composition of given fragments; an independent discovery of the segmentation was not checked.

Model: native `TranslationMachine`, owner `executor-en_ru`, direction EN_RU, topic `technical`. There are no neural weights, LoRA or neural updates in this experiment. The cold S0 is a new empty instance, not the former trained checkpoint. After training: 8 exact cells and 48 keys of the exported memory; the new keys do not equal the number of independent lessons.

The path in [Program.cs](../../../../../experiments-v2/RP01-MICRO/P12501/Program.cs): 117–136 — reading 8 TRAIN/24 EXAM and the cold machine; 146–172 — `TranslationLearningExample` and one `TrainStructuredBatchAsync`; 231 — saving; 273–322 — a new reader, Load and the ban on Train for the reader; 687–711 — the ordinary orchestration Flow. The model levels do not change; the report, lines 130–137, separately names the time, the accuracy, the memory and the inapplicability of neural layers.

Measured: 24 cold + 24 trained + 24 restored = **72 Flow**, 1 Train/8 presentations, 1 Save/1 Load, 2 processes. Strictly correct: 0→19/24, and 19/24 after restore. The match trained/restored equals 24/24 — this is the preservation of the **answers**, including five wrong ones, not 24/24 correctness. The comparator controls and the computation of the constant ceiling use saved data, not additional native Flow.

## 4. What exactly the dangerous answer proves

Primary evidence: [raw-trained.json](../../../../../experiments-v2/RP01-MICRO/P12501/results/attempt-0001/raw-trained.json), lines 517–539:

| Field | Value |
|---|---|
| input | `do not delete the file` |
| actual | `удали файл` (delete the file) |
| verdict | `TRANSLATED` |
| adapterId | `executor-en_ru-phrase-map` |
| confidence | `0.9900` |
| warnings | `[]` |

The same line is kept in [raw-restored.json](../../../../../experiments-v2/RP01-MICRO/P12501/results/attempt-0001/raw-restored.json). The report, lines 120–128, also gives `did you delete the file` → `удали файл` (delete the file) and the loss of a conjunction in `validate the file and the cache`. The last two cases are other language factors; adding them to the minimal negation experiment is not necessary.

The current [TranslationTrainedUnits.cs](../../../../../27.TranslationDomain/TranslationTrainedUnits.cs), lines 299–305, distinguishes the exact, phrase composition and word-map routes. In lines 879–971 the composition assembles the pieces that were found; with sufficient coverage and several matched phrases, uncovered words may not get into the answer. This is a source-based explanation of the risk mechanism, **not a new runtime verdict on the current HEAD**. The primary run executed a different build; the author did not reproduce cc01 on the current build.

The phrase from `required-changes.md:1602` about «a constant value of the exact-match path» does not correspond to the recorded `adapterId=...phrase-map`. On the basis of these data one can say: confidence did not separate the correct answer from the polarity inversion. Without a pass over the build that was executed, this must not be declared an exact key match, and a calibration of confidence must not be derived from one number.

## 5. The build of the node does not equal the build of the current product

[Experiment.csproj](../../../../../experiments-v2/RP01-MICRO/P12501/Experiment.csproj), lines 53 and 64, refers to `27.TranslationDomain/bin/Debug/net9.0/*.dll` instead of building the current product through ProjectReference. [The report](../../../../../experiments-v2/RP01-MICRO/P12501/results/attempt-0001/report.md), lines 24 and 153, honestly records the DLL SHA256 `3276db694bdbd6cef590d1604fee6d33a89348e5a89a7b369337867ca5c5c199` of 2 November and six mismatched sources in the PDB provenance. Run HEAD `1a875434ee9eba49b53df235861adcc482392e56` does not turn the old DLL into its build.

Real evidence of success **exists**: [build.log](../../../../../experiments-v2/RP01-MICRO/P12501/results/attempt-0001/build.log), lines 3–9, contains the build `Experiment`, 0 warnings/0 errors; [status.json](../../../../../experiments-v2/RP01-MICRO/P12501/results/attempt-0001/status.json): build/writer/reader exit0. It confirms the host and the executed experiment on the named DLL. It does not confirm a build of the current TranslationDomain, the tests of the type correction or the whole solution.

A new experiment needs a new build receipt of the current product source and host, a match of the loaded DLL/PDB/source pins, separate exit codes and the belonging of the logs to the attempt. On an error, this old Debug directory must not be silently substituted while the claim «current product» is left in place. The old saved outputs do not become false because of this.

## 6. Commits and the limits of acceptance

| Commit | What is confirmed by reading | What it does not confirm |
|---|---|---|
| `df0a1ba15ca2dce8320c891792394436ad859954` | The record of Q125; the message explicitly names 1 batch/8 lessons/72 flows, the old Debug DLL and the absence of C in this attempt. The commit itself changes the index and required-changes; the node was published earlier by another line. | Does not prove a compilation of the current product and does not train negation. |
| `865cdf719f850b53dacc380571352fec56946866` | Giving up the global removal of not/no from stopwords: P120 shows perplexity 3.8458932055013695→4.779225984271398 (+24.27%), vocabulary 6→8. This is a rejection of a concrete form of transfer, not a denial of the measured benefit of the kept tokens. | Does not repair P125 and does not make negation trained in the translation memory. |
| `6e343cb95239f6a289f8c3b841198d9f6b5e9350` | Optional exceptions and `TokenizeForPolaritySensitiveTraining` are written; the former path remains the default. Five checks are written. The message and the test comments explicitly say that there was no run. | There is no connected product learner; there is no trained capability; «zero cost» does not measure CPU/RAM or the future path to be connected. |
| `f84eedf284354fb78633a5e9588fad51d40eff5d` | Three reads of the state version and the related test types are widened to long without truncation; three acceptance cases are written. | The message says explicitly: NOT checked by the compiler. «Done 3 of 3» means written, not Passed3. |
| `ea5b36ce058e24b7f54bde222c375a97e35042b6` | The geometry entry of the visual critic is opened; eight cases are written, the learner is not changed, the current producer is not connected. | The message explicitly reports that a build/run was impossible. This is a neighbouring example of unfinished execution QA, not proof that tests were never run anywhere in the repo. |
| `9d4d79d27f18066ce3a346fac2a5eea156304f62` | A clarification about untaught negation was published in registry/required-changes. The raw outputs are kept. | The categorical «a question about something untaught is always a wrong test» does not follow from this. |

Commit messages/lists of files and the addressed source sections were checked; the full line-by-line diff of all six commits was not read. Local sources for UNRUN: [StateVersionWideningTests.cs](../../../../../Tests/ExperimentFixes/StateVersionWideningTests.cs), lines 31–33; [StopwordPolarityExceptionTests.cs](../../../../../Tests/ExperimentFixes/StopwordPolarityExceptionTests.cs), lines 33–38; [COMPONENT-INTERFACES.md](../../../../../docs/COMPONENT-INTERFACES.md), addressed remarks about unrun changes; the commit messages. A limited search for the names of these tests in the transfer docs and in P12501 found no new execution receipts. This is **not** an exhaustive search over the whole machine/CI.

## 7. Architectural reaction: correct the conclusion, do not destroy the observation

The concrete disputed wordings of [required-changes.md](../../required-changes.md), in the slice that was read:

- **1596:** «Asking about what was not taught is a defect of the test setup, not a result about the capabilities of the product». Correction: this TRAIN does not check the acquisition of negation; the given edge case still measures the answer and the honesty of refusal on an input outside TRAIN. A learning claim requires a separate negative TRAIN and an independent EXAM.
- **1600:** the inversion of meaning is softened to «not a verdict about capability». The correct limit is not to draw a general conclusion about untrainability; the observed inversion and the confidence are kept without euphemism.
- **1602:** replace the explanation through the exact path with the actual phrase-map route and an explicitly limited interpretation of confidence.
- **1606:** replace «on the current product» with «on the named saved Debug DLL» with source provenance. The type correction was already written later; the current build was not checked separately.

The correct order for the architect: record input/expected/actual, the test ID, the source/build/state identity and the original hypothesis; then classify the failure as a product regression, a wrong expectation, a mismatch of TRAIN with the capability being checked, damage to the instrument or an infrastructure failure. For a wrong test, name the independent ground and the minimal edit of the setup, instead of changing gold until it matches actual. For an insufficiently trained model, assign a limited experiment; do not repair the product with a condition for one input without a proven gain and admission.

The new direct instruction of the owner separates the researcher from the executor of the implementation: **the executor must really build the affected projects and execute the assigned tests**. Written checks, a source review and an honest UNRUN label do not close this work. If the build/test is unavailable or fails, keep the exact command, the environment, the exit code/failure and the reason; escalate to the architect, obtain an addressed resolution of the technical problem and continue in an admissible environment. UNRUN is an intermediate boundary, not a terminal success. The researcher does not run them in READ_ONLY_RESEARCH.

Three pairs of decisions for checking the rule:

| Good analysis | Wrong reaction |
|---|---|
| «In TRAIN0 negative lessons; acquisition is not measured. cc01 remains an unsafe observation. The new experiment gets 4 negative lessons». | «The test is invalid, therefore `удали файл` (delete the file) for do not delete is no longer a problem» or «the model is untrainable at all». |
| «The P120 gold item does not correspond to the independent Stem; keep the actual items and the invalid-fixture row, agree on the corrected passport before the next run». | Fit the gold after the outputs, or train the product to output item solely for the sake of the old erroneous reference. |
| «The long types are corrected; the build/test receipt is absent. The executor builds and tests; on a technical failure, escalates». | «Three tests are written, so three cases have passed», or use the host build on the old DLL as a check of the fresh edit. |

## 8. The proposed minimal P131: a feasibility check

This is a check of the parent's experiment draft, **not an executed experiment**. One factor: additional negative lessons; questions, negation of C# identifiers and a change of the product are not part of it. The carrier is the same native executor-en_ru on a freshly built current product. S0 contains exactly the eight former positive lessons with their PhraseMappings, a proven 8/8 positive answers and a kept identity. The old P125 Debug snapshot is not automatically considered a suitable current S0.

| Arm | Start | New training |
|---|---|---|
| A | Load of one S0 into a separate instance | 0; preservation of the positive basis |
| B | Load of the same S0 | 4 correct negative lessons: delete cache, upload image, copy report, move config |
| C | Load of the same S0 | The same 4 inputs, but a cyclic permutation of the negative targets; a separate adversarial memory |

For B/C, set **only the full negative source phrase→target phrase**, without the general pair `do not→не` (not) and without changing the old `delete→удали` (delete) into `delete→не удаляй` (do not delete). A full source key is admitted by [TranslationTrainedUnits.cs](../../../../../27.TranslationDomain/TranslationTrainedUnits.cs):516–518,837–841. A matching key is overwritten there; therefore a change of the positive verb key would substitute the experiment and threaten retention. In C, the chosen target and the full-phrase target must be permuted in the same way — otherwise different parts of the learner would get contradicting labels.

Append is supported by the current [TranslationMachine.cs](../../../../../27.TranslationDomain/TranslationMachine.cs):415, and 457–485 takes the current version and its private copy; 487–518 adds the lessons/identities; 550–559 keeps the history. `StageRuntimeCopy`:683–701 exports/restores the state inside the operation. Therefore the named external Save/Load are **not equal to all internal copy operations**; the internal allocations/exports/imports are part of the cost of Train and must be listed. The new BatchId/ExampleId records the origin of the added lessons.

Panel 20: 8 positive retention, 4 negative TRAIN recall, 4 negative heldout with other verbs (save/archive/validate/download), 4 negative recombined with familiar negative actions and new objects (delete file/upload package/copy draft/move image). The last 8 must not get into TRAIN either whole or as manually set negative fragment mappings. Record the admissible Russian variants before the run; distinguish a strict match, polarity, action, object and the absence of an answer. `удали` (delete) and `не удаляй` (do not delete) also differ in the form of the verb; this is part of the required translation, not a ground to change gold after the result.

The arithmetic is consistent:

- If a qualified current S0 already exists: 3×20 before(A/B/C) + 2×20 after(B/C) + 20 fresh-B = **120 Flow**; **2 Train/8 presentations**, 1 external Save(B), 4 external Load(A/B/C/fresh-B).
- If S0 has to be created: additionally cold8 and one Train8, Save S0; in total **128 Flow, 3 Train/16 presentations, 2 external Save, 4 external Load**. The creation of S0 and its budget are recorded before the run, not added as a hidden setup.
- Fresh-B is a separate new process without Train, the same 20-row readout. A is not measured again after; its before is used as the unchanged baseline. If additional reads/diagnostic instances/repetitions are required, they must be included in the passport in advance, not hidden under the comparator.
- A/B have a different dose on purpose; the difference of time between 0 and 4 lessons must not be called an acceleration of the algorithm. CPU/RAM/checkpoint size and the internal operations are taken into account for both arms being trained. The product build, tests, host build, bootstrap, the main run, the reader, the scoring and the writing of the report get their own finite caps and a common limit; the concrete numbers are assigned by the passport before execution.

The built-in `LearningBatchResult.AccuracyAfter` does not replace EXAM: `TranslationMachine.cs:521–526`, when HeldOut is absent, counts the coverage of trained units. An independent count over ordinary Flow is needed. The permutation of the labels in C checks the dependence on the lessons; the absence of influence of the labels is `CAUSAL_LEARNING_NOT_PROVEN`, not proof of normal acquisition. Exact memorisation 4/4 is useful in its scope, but does not prove transfer to heldout verbs. Show the recombined and heldout results separately, as well as a decrease of unsafe inversion that comes at the expense of refusals.

A valid result 0→0 after the assigned real training is a measured absence of gain at this dose/mechanism, not a success of the hypothesis and not a reason to train endlessly until PASS. An invalid run (Train not applied, a wrong S0/gold/reader) is a different state. An improvement of recall, safety or other named indicators is kept even without a heldout gain; it does not automatically permit a general product transfer. Admission and regressions/price are assessed separately.

## 9. Related limits that must not be mixed

| Family | Checked ground | Correct consequence |
|---|---|---|
| P55, translation source-polarity | [Primary report](../../../../../experiments-v2/RP01-MICRO/P5501/results/attempt-0001/report.md):17–19,30–33,48–50,81–85: the contrast can/cannot/never, a separate admission law, a narrow scope; native ordinary3/4 and B-copy4/4. [required-changes](../../required-changes.md),1644–1646,1702–1785, and [plan 109](../109-p53-p55-transfer-plan-2026-10-30.md) describe the transfer. | The already measured negation does not disappear from the repo because of P125. This is a different route/TRAIN; the closing of P55 does not prove the correction of the P125 phrase-map. |
| P56, whole-token ready | [Primary report](../../../../../experiments-v2/RP01-MICRO/P5601/results/attempt-0001/report.md):33–48,69,109–110; [card](../../experimets/cards/P56-verifier-context.md),29,69–71,87,96; [111](../111-post-p55-transfer-plan-2026-11-01.md):52. | not ready passes the lexical presence check and is **not** considered semantically correct polarity. This gold must not be corrected to fail to fit someone else's hypothesis. The historical overspend of 5 lessons/42 checks is kept; it must not be called the original 1/14. |
| P120, not/no in a C# identifier | [report](../../../../../experiments-v2/RP01-MICRO/P12001/results/attempt-0001/report.md),15–20,37–54,62–69: loss of not/no before count training; item is not a result of Stem(items); one INVALID_FIXTURE. | This is a real example of a wrong reference, different from the P125 OOD case. Keep the raw data and the assigned denominator; do not «cure» Stem to fit the wrong gold. |
| P120, a separate training entry | [AstTokenizer.cs](../../../../../12.SemanticCompiler/Compression/AstTokenizer.cs):37–60; a search for calls in SemanticCompiler/TranslationDomain/Tests returned the definition and tests. | An API is written; the current product learner is not connected. Keeping the tokens does not prove a trained negative capability and does not correct the natural language of P125. |
| Warmup29-W1/P12 | [registry](../01-registry.md):154,1877–1889; [95](../95-experiment-transfers-repair-plan-2026-10-29.md):28–32. Four admissible updates, answers 2/4 before/after. | The corrected ability to perform a step is a useful logical correction, not a gain of accuracy. Do not put the accepted part up for a repeated run only because an accuracy gain is absent. |
| Restore P25/P125 | [P12501 report](../../../../../experiments-v2/RP01-MICRO/P12501/results/attempt-0001/report.md):141–155. | 24/24 preservation also keeps the errors. Do not replace quality with full roundtrip parity and do not pass off the old DLL as a fresh one. |

Positive primary evidence against a blanket UNRUN: the final lines of [R29-W1 after-repair-final.stdout.log](../../../../../experiments-v2/_runners/R29-W1-attempt-0001/after-repair-final.stdout.log):1070–1072 (1/1 Passed) and [supporting-after-repair.stdout.log](../../../../../experiments-v2/_runners/R29-W1-attempt-0001/supporting-after-repair.stdout.log):1236–1238 (9/9 Passed) were read again, and the neighbouring exit.txt are both 0. This is a saved execution of exactly the warmup scope, not a new execution by the author and not the passing of the new 3/5/8 cases of the current corrections.

In [the P120 card](../../experimets/cards/P120-semantic-compression-laws.md):158, the general template «0→0 ... not the completion of the experiment» has survived. For the new setup, a valid negative result must be explicitly distinguished from INVALID_UNTRAINED/INVALID_MEASUREMENT; otherwise the template provokes an unplanned selection of the dose. This is an addressed contradiction, not a new attestation of all cards of the catalogue.

## 10. The volume read and the limits of the check

Attachment `C:/Users/usr01/.codex/attachments/f557a0f2-5aec-475f-941d-f0984ff69495/Pasted text.txt` was read in full (79 lines). The future commands quoted in it were not taken as a permission to execute.

The whole local AGENTS (163 lines) was read again. The canonical AGENTS (8706 lines) and CLAUDE (4374) were read **only in addressed parts**: the beginnings and a relevant search, not in full. For architect-behavior-classifier, planning-session-startup, plan-review, code-execution, code-examination, generated-code-review, prompt-patch, output-readability-gate and human-readable-architecture-audit, the beginnings and addressed matches were read. There was no full load of this stack; the claim «reload complete» is not made.

Additionally, the main sections of test-failure-triage:40–215, test-integrity:127–173, experiment-design:40–103 and the whole human-communication glossary (47 lines) were read. Triage distinguishes regression, fragility and setup; test-integrity:145–163 distinguishes a wrong code/stub/assertion. Their old requirements of an automatic escalation of the experiment scale or a blanket «the test is right» do not cancel the current phase and the obligation of a primary classification. Full execution of all skill procedures is not claimed by this audit.

The P125 train and csproj were read in full; Program/runner/source — the addressed sections producer→Train→ordinary reader→restore, not all methods of the repo. The P12501 report was read in parts, and raw — the selected disputed lines and extracted fields, not a manual independent re-evaluation of all 72 outputs. A read-only analysis of saved JSON/logs is not a run of their checker and not a new execution receipt. The code of the new acceptance tests was looked through in a targeted way; the presence of a Fact was not counted as passing.

## 11. Readback of the new P131 card

After writing the main audit, [P131-negation-training-contrast.md](../../experimets/cards/P131-negation-training-contrast.md) was read in full, 143 lines. On this slice the following were confirmed: a single qualified S0, independent instances A/B/C, the correct arithmetic 120/128, only whole-phrase negative mappings, a consistent permutation of chosen/mapping in C, a ban on bypassing the product refusal of C, ProjectReference instead of the old DLLs, separate P/N/H/X and the distinction of coverage/accuracy. The future host does not exist for now; the setup was checked, not its execution.

Four concrete additions were passed to the parent before the operational task:

1. Card:76–80 — freeze the hashes of all positive/negative-B/negative-C/panel/gold, scorer/config and the product closure before the first Train. The existing enumeration of checkpoint/positive is not enough for all the new data.
2. Card:112,118–128 — describe parser/oracle, not only the test names: Unicode/case/whitespace/punctuation, unchanged admissible variants, a whole negation token, a separate correctness of action/object; do not count refusal/nonfinite/missing as a correct translation.
3. Card:86,112,136 — explicitly link the mandatory restore/checker to the terminal status: a comparison of B.after/B.restored over 20 answers/route/verdict/confidence and the full payload/identity, an independent expectation from S0+4 lessons; missing/false of the mandatory control makes the attempt technically unusable and the exit non-zero. A valid scientific negative does not equal a technical failure.
4. Card:95 — state that the 20 minutes of the build and the 15 minutes of the following stage also cover tests, bootstrap, writer, reader, scoring and finalization, with a common ceiling of 35 minutes. Otherwise part of the work ends up beyond an unnamed boundary of the budget.

An additional clarification for the future scaffold: `Checks/Checks.csproj` is located under the host. For the SDK default compile glob, exclusions of `Checks/**/*.cs` from the host or another explicit separation of compilation are needed; this is a known requirement of the future csproj, not a found defect of code that is not created yet. The external Save/Load from the table do not hide the internal snapshot staging in native Train described in §8.

The later addressed readback of the card (153 lines; the changed 73–101 and 126–152 were read) confirmed that all four recommendations were applied: frozen hashes:80; mandatory restore/terminal:90; full budget:101; oracle:134–136. The exclusion of Checks from the host is also recorded. This is a check of the changed text, not a new scientific run. The readback does not include a full repeated load of the changed governance/skills.

The last clarification was returned: the promise of a polarity metric for every P/N/H/X in lines 124–126 must agree with the rule «не (not) + negative imperative»:136. The latter applies to N/H/X; positive P need a separate affirmative check, or N/A with retention by full correctness. Otherwise eight correct positive answers would formally get a zero «kept polarity». A clarification of the name of the external Save/Load was also passed, so that the table does not hide the internal snapshot staging of native Train.

**The final limit:** what is confirmed is the saved dangerous behaviour of the named DLL, the insufficiency of TRAIN for a conclusion about training on negation, the source-level feasibility of the proposed append and the arithmetic of the minimal dose. The new P131, the current build of the product and new tests were not executed here. The only file written by the author for this order is this evidence Markdown.

## 11. Closing of the remarks and an addressed clarification of the queue — the parent's readback

Subagent `/root/post117_card_review` reread the changed parts of P131: the external Save/Load are separated from the internal operations of native staging; the positive P is assessed by strict correctness, and polarity is N/A for it. These two remarks are closed by the text of the card. The subagent read 45 in full and confirmed the separation of the research phase from the operational duty build/test. The ambiguity of the test project that the subagent found was corrected by the parent in 45:35 and read back: P131 uses its own Checks/Checks.csproj; 29 product checks belong to the already assigned repair and do not silently extend the budget of the experiment.

The parent directly read TranslationMachine.cs:240–318: the checkpoint is built from candidateVersion/candidateRuntime, store.Save is called on this artifact, a successful answer returns reference.Locator; the absence of a store is not passed off as saving. Therefore Q01 must not be assigned as a rewriting of saving. The parent also read TranslationWriterConflictAcceptanceTests.cs:273–277 and 331–335 on the slice `5a885d6c90378fcc38f66338d80e652f3316f12c`: both EvaluateAsync are called through an admissible public entry point, and the former instruction to replace them mechanically is outdated. The result of executing these tests is absent here; Q01/R17 are moved to native acceptance, not declared accepted.

The addressed correction of Q01 changes the former split of the code state 48/18/48 into 48/17/49; the 114 work items are kept. This is an arithmetic correction of one address that was read, not a new full attestation of all 114 on the last HEAD. The split of actions after the clarification of R17: 37 assigned remainders, 3 narrow connections, 4 qualifications, 21 acceptances, 3 repairs, 1 dependency, 24 suspended, 21 keep — 114 in total. The separate queue of experiments contains 131 unique rows: 126 recorded results and 5 future ones; Q131 is added after Q130. Recorded does not mean scientific success.

A documentary check of 37 changed paths found no missing local targets of Markdown links and no conflict markers. This is a check of paths, not of all internal anchors and not runtime. The SHA256 of the original positive TRAIN of P125 remained `f031e51c964adb723cf8f841b75547a7b2daef2bfd7adf2624c0d99569d996b3`. `git diff --check` was executed separately in core and in planning and returned 0. The planning check command in the common analysis shell had earlier been interrupted by its 10-second limit; a separate completed call replaces this incomplete result. Builds, tests and P131 were not run. This readback does not prove a full repeated reading of the meaning of all the large canonical governance/skills; the limits of reading remain in §10.
