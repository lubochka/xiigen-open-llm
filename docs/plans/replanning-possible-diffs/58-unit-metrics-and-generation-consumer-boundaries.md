# 58. The Unit score, the final translation and the length limit of the Student

2026-10-16. **READ_ONLY_RESEARCH**. The code and the saved answers are read; there are no new calls of the Student, training, tests or builds. This is an addressed check of N33, and not a new exam. Core source: `019cb5a43e2fb817d4353c4218f6d5a90342ea0c`; helper — the edition after `4778f38b21`.

The main result: **the limit of 4096 characters does not explain C# 0/3** in the six checked saved answers. The second result: averaging over Units really exists, but the found product runners get another quantity in the field `AccuracyAfter` — the coverage of the trained Units, since they pass a batch without held-out. The name of the field by itself does not define the metric.

## 1. What AccuracyAfter means

In [TrainStructuredBatchAsync](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:103) `AccuracyBefore` is taken from the past `_accuracyAfterLastBatch`. This is not a repeated assessment of the original state on the current set. After the training one of two formulas is chosen:

| Input | What is computed | What cannot be derived from this |
|---|---|---|
| There are records `HeldOut=true` | The mean of the results of separate `UnitId` groups, each group with an equal weight | The share of right user translations or a gain on the same set before/after |
| Held-out is absent | The share of the touched Units of the triple SemanticTokenizer, ExecutorRuEn, QualityVerifier | The accuracy of solving tasks; even less the accuracy of other language directions |

Source: [the choice of the formula and saving](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:124), [macro mean](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:662), [coverage](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:674). The earlier known problems of the previous score and of RU_EN coverage are not considered new discoveries of N33.

The helper example `1/1` at Unit X and `0/9` at Unit Y rightly gives macro=0.50 and micro=0.10. But these ten records are **tasks for Units**, not automatically ten user requests. Different Units solve different tasks, and one request may pass several Units. Therefore the phrase "90% of user requests are wrong" does not follow from this arithmetic without a separate correspondence to the requests. Even a micro mean must not be mixed without a check from a rule tag check, a translation and a check of a bad candidate.

## 2. A real consumer is found, but it is important to trace its input

`TranslationProductHeldOutRunner` checks `AccuracyAfter >= AccuracyBefore + .02` together with runtimeProductAccuracy≥.95, a limit of bootstrap and checks of the direction, the alphabet, emoji and names. However it creates a batch with **heldOut:false** and a fresh TranslationMachine. So in this chain the condition +.02 belongs to coverage, and not to the described macro mean. The same applies to its general multilingual branch.

- [RU_EN batch and the call](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationProductHeldOutRunner.cs:125), [the composite gate](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationProductHeldOutRunner.cs:222).
- [The general batch](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationProductHeldOutRunner.cs:308), [the general gate](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationProductHeldOutRunner.cs:408).
- `TranslationBatch029Runner` separately builds a held-out batch, but passes only trainBatch into TrainStructuredBatch; the held-out is then checked by the ordinary orchestrator. Its gate also joins `.02`, runtimeProductAccuracy and bootstrap. [The building and the call](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationBatch029Runner.cs:152), [gate](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationBatch029Runner.cs:238).

Thus a use of the field in determining `MeetsAccuracyTargets` is found, but **an acceptance of the model only by the macro mean is not proven**. The runners return a report; an actual promotion of the checkpoint by this condition is not established here. Separate checks of the final answers exist, although their marker-based metric requires its own subject assessment. One can neither ignore this control nor call it a universal proof of meaning.

## 3. MaxAnswerChars is a limit of the consumer, and not of the decoder

[The general generator](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationStudentGeneration.cs:61) checks the positivity of MaxAnswerChars and includes it in the hash of the settings, but passes MaxNewTokens, temperature, topK/topP and seed to the decoder. The comment of line 75 directly leaves the limit of the output to the consumer.

- [Simulation evaluation](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoEvaluation.cs:90) keeps a raw receipt. There is no own semantic assessment in this operation.
- [SavedModelAssessment](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSavedModelAssessmentService.cs:548) first gets and, with an enabled capture, keeps the full answer, then at exceeding MaxAnswerChars returns GenerationFailed. This is a refusal, not a truncation of the text.

Different SettingsSha256 therefore do not necessarily mean different decoding parameters. A difference of the contracts really exists, but by itself does not prove an implementation error, a loss of a weight or a worsening of training. ENRU uses a separate TranslationGeneration delegate; the conclusion was not carried over to it without a check.

## 4. A check on real saved C# answers

Six `generation-0000..0002.json` and two `intent.json` are read in the catalogues:

- [C0](C:/Projects/llm_mvp_core/training-artifacts/experiments/code-documentation-simulation/simulation-csharp-c0-free3-20261015-01/intent.json)
- [Trial](C:/Projects/llm_mvp_core/training-artifacts/experiments/code-documentation-simulation/simulation-csharp-t-free3-20261015-01/intent.json)

The file SHA256 of all six receipts and the SHA256 of the text of each answer coincided with [the saved correspondence table](C:/Projects/llm_mvp_core/.kiro/xiigen-slices/work/results/RP01-simulation-main500-execution-20261015/unblind-mapping.private.json). The texts of the closed tasks and answers are not copied into this report. This is a check of the saved material, not a new blind assessment and not a confirmation of all binary pins.

| Case | UTF-16 length C0 / Trial | UTF-8 bytes C0 / Trial | Generated tokens | StopReason |
|---|---:|---:|---:|---|
| near-004 | 168 / 168 | 192 / 192 | 48 / 48 | LENGTH_LIMIT |
| near-012 | 152 / 152 | 170 / 170 | 48 / 48 | LENGTH_LIMIT |
| near-022 | 153 / 153 | 177 / 177 | 48 / 48 | LENGTH_LIMIT |

In both intents: maxAnswerChars=4096, maxNewTokens=48, temperature=0, topK=0, topP=1, seed=20261014. The answers of one row of the table coincide byte for byte between C0 and Trial.

**Consequence:** the concrete char-limit refusal would not have triggered on any of these texts; it does not explain the former result C# 0/3. The observed token limit is another question. From it one cannot conclude that a continuation of the output would have become right, or recompute the old verdict. The cause of the identical free answers remains a subject of the investigation.

## 5. Corrections to the future experiment

Fully read are [the N33 metric finding](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/33-NOVEL-UNIT-SCORE-AND-STUDENT-LENGTH-PARITY-2026-10-16.md>) and [the proposed micro protocol](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/33-MICRO-RECIPIENT-AND-METRIC-QUALITY-EXPERIMENT-2026-10-16.md>). They were not executed.

For a future check of the denominator it is enough to keep separately the UnitId, the number of tasks and right solutions of each group, the type of the metric and the real results of the Flow. One and the same frozen panel must be assessed on both states. Do not rename coverage into accuracy. The argument 1/1 against 0/9 is an arithmetic control, and not a proof of the quality of a real translation.

For a future check of the length first define the contract raw/served. A repeated expensive generation for explaining the already saved six C# answers is not needed: the relevant char-limit hypothesis is excluded here by reading. A check of two artificially small limits will demonstrate the policy of the consumer, but not a new training.

The helper merges independent questions: Unit training, restore, averaging, the char limit and the next lesson. They need not be automatically turned into one mandatory launch. The threshold «+2/8» belongs to the helper's proposal; it is not accepted by the user as a new quota of success and is not carried over to RP01. Any execution requires a separate direct permission. Reading the corresponding tests is not equal to a historical native launch that took place.

Open: a caller with a real mixed held-out that takes a decision exactly by the macro mean; the prevalence of this interpretation error in historical reports; the limit of the achievable quality at the current B0, DPO material and recipient. These questions are not closed by this counter-check.
