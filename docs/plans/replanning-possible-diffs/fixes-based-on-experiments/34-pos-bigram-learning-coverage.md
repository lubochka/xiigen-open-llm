# 34. Pin the learning of the word order from neighbouring parts of speech

### Q45. The correction of the panel test is accepted on 15 November

In commit 58d55397459 the mandatory historical answers of PQ01 are withdrawn. The four errors from the sheet of the experiment are kept as an observation. The test on six known lessons through the public Predict distinguishes two orders of the same parts of speech. The substitution of the correct answer passed 4/4, the deliberate corruption of the order accounting gave 3/4, the clean version 4/4. [The product test](../../../../Tests/ExperimentFixes/PosQueryBigramPanelTests.cs) · [The original answers](../../../../experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/per-row.json) · [The archived run of the deliberate corruption](../../../../artifacts/fbe/Q45-POS-PANEL-UNPIN/attempt-0001/tests/run-03-mutation-order-loss.trx).

**A good example.** On the memory of section 3 given in advance, check the public Predict for Q1 and Q3. The same parts of speech are presented in a different order, and the answer follows from the majority of three neighbours. For R15 check the reuse of the features of the query on this same algorithm. **A bad example.** If the answer on row 11 improves, to require that it remain among the errors [11, 21, 24, 30]. The large panels and the numbers 2/4 → 4/4 described below belong to the former recipe. For the acceptance of the transfer the check of the mechanism is enough. The evaluation of quality remains a separate work on a real set.


### Q45. Which answers stand behind the total accuracy · 9–15 November

**A good example.** In the existing panel name separately the 26 familiar sequences and the six new ones. For a change of quality on new inputs name the acquired and the lost rows, as in the retention check RQ1/RQ2 of Q20.

**A bad example.** Derive an improvement of the new sequences from the total accuracy of 28/32. The six new ones have two correct each before and after; an identical sum does not yet show whether the same two rows were preserved. [Details and primary sources](audits/2026-11-15/weekly-transfer-audit.md).

### What the answer of the trained unit is checked for · 15 November

**A good example.** In PQ01 the native unit really answers before and after training. Of the 32 exam rows, the POS sequence of 26 occurred literally in TRAIN. On them the result is 9/26 → 26/26. On the six new ones it is 2/6 → 2/6. Among the new sequences rows 4 and 19 acquired the correct answer, rows 11 and 21 lost it (the numbering of per-row.json begins with zero). In the small panel of the card set the permutations Q1 `[3,8,7,10]` and Q3 `[8,3,7,10]`, read the predicted labels SVO and VSO. It is admissible to check the label exactly.

**A bad example.** Read the memory size 128 or call 11/32 → 28/32 proof of a generalization to new word orders. When novelty is credited, the input POS sequences themselves must be compared, even if their IDs are different.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q45](01-registry.md#work-test-pos). This is a separate task to check the training. The product executor takes it only on an assignment to this row. For a separate check of POS use the six given lessons. Q1 [3,8,7,10] and Q3 [8,3,7,10] differ by the order of the same features. Read SVO and VSO through the trained classifier. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks TRANSLATION:** Compare builder→learned memory→the ordinary tokenizer/executor/verifier. A true negative and marker-only, the exact topic/direction and the normalized RuleTags are not mixed; the negative semantic contrast and the kept correct translation are assessed separately, without a substitution of gold.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check the reading of exactly the memory changed by the assigned Train, with real keys and payload up to the consumer and after the restore. The lawful kNN retrieval is preserved; it is forbidden to substitute the gold/the archive oracle for the current search in the trained memory. A separate PASS of the structure or a constant counter does not prove this consumer or new updates.

For TEST-POS the source data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Save the row-by-row outcomes and the independent gold of the chosen domain together with the final share. The same overall accuracy can hide the loss of a former lesson and an accidental gain of another row; a change of scorer/support does not by itself prove training. For this card confirm the assigned Train and the reading of its result by a real consumer; strengthen the existing check with the saved learned state instead of duplicating an artificial test.

Applicability: TEST-POS. The ground and the addressed checks are in [plan85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the statement of the task, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The panel must preserve the exact set of unique RowId, Kind and gold. The counterexample of P05: [T1,T2]→[T1,T1] has the same size, but hides a lost lesson. The counterexample of P11: 2/4→2/4 hides an E1 gain and an E2 loss; count the constant-answer baseline separately. 1→0 after real training remains a valid regression. A shift of the weights does not by itself qualify the result, PARTIAL and a zero assigned Train do not close the training goal.

Applicability: TEST-POS. Control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

**Clarification of the execution, 27 October 2026.** For two orders of the same parts of speech the expected labels are set independently before Train. A call of the new Predict/SequenceDistance to build the expected answer is forbidden. Compare the saved before/after one by one and show a constant-class control: the number of records of the memory does not distinguish useful training from a constant answer. One assigned fit and all former readouts are reused; the separate FIX-PQ does not replace this test of acquisition.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

ID: **TEST-POS**. Status: **a plan of the missing training coverage of the existing native learner**, without a change of the product algorithm. The ground is the positive E25-PATTERN-CLASSIFIER. The checked slice: `1fa9bac16ff209646f7abbd29dad2461df3ed538`. The order and the next ID are only in [registry 01](01-registry.md); this item is placed before TEST-ORDER. Mandatory are [the states and fixtures 02](02-learning-state-and-fixtures.md) and [the tests, skills, waiting, STOP/NEXT 03](03-test-and-execution-contract.md).

The goal of the future test is to show that one fit of the real `SemanticCompiler.PatternClassifier` acquires the distinction of two orders of the same parts of speech. For now only this plan is added; new Train, inference, build and test were not performed. The topic of the training is **translation**; the task is the determination of an abstract word order, the profile `pos-order-svo-vso`. SVO/VSO are classes of one task; POS, kNN and the direction of the language are not called separate domains. The test does not evaluate the translation of a sentence and does not assign a POS mechanism for the C# AST.

## 1. The proven ground and the exact novelty

| Primary evidence | Measured improvement | Price and limits |
|---|---|---|
| [E25 raw, 1 May](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/35.ExperimentsV2/results/E25-PATTERN-CLASSIFIER/results/run-2026-05-01-001.json) | `top1_accuracy 0.3438 → 0.875`; 160 examples, 32 validation; hard subset 28, accuracy 0.8571 | The recorded time of baseline/enhanced is `0.4 → 15.4 ms`. This is the time of readout/scoring after Train, not the cost of the whole training. Memory is not measured |
| [E25 raw, 7 May](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E25-PATTERN-CLASSIFIER/results/run-2026-05-07-001.json) | The same shares and sizes; in the JSON itself `tier=1`, despite the name of the parent folder | Readout/scoring `0.4 → 6.6 ms`. The second saved run of the same synthetic task does not count as an independent corpus or a check of tier4 |

[The runner](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/35.ExperimentsV2/Experiments/E25PatternClassifier.cs#L20-L47) generates 160 POS sequences, splits them 80/20 and really calls `Train(train)` before `Predict(val)`. Therefore the trained state does take part in the measured result here. The alias [GlobalUsings.cs](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/35.ExperimentsV2/GlobalUsings.cs#L11) points to `SemanticCompiler.PatternClassifier` of project 12. A random split does not separate the template families; the exact historical table, the intersection of the sequences and the SHA of the binary are not recorded in raw. The percentage does not carry over to real languages, a new corpus or the final accuracy of translation.

Any measured improvement of a useful reading is a success by this reading and profile; a growth of accuracy is not obligatory for a resource gain. The other readings, including deteriorations, are shown beside it. In this ground the accuracy grew; this does not cancel the increased latency. The future panel below has the status **NOT_MEASURED**: its criterion `2/4 → 4/4` is derived from the code and the mathematics, and is not declared a new run.

[Study 17](../17-positive-pos-knn-versus-production-rules.md) already describes E25 and the difference of projects 12/29. Its audit is not repeated. The novelty is an exact permanent test of one native fit on six rows, four new inputs given in advance, a control of the same set of POS at a different order, an independent gold, a budget and a command.

The existing coverage is not called absent. [E25E26E27Tests](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/Tests/ExperimentsV2Tests.cs#L1565-L1624) already has `E25_Run_Tier1_ProducesResult`, `E25_Run_EnhancedNotWorseThanBaseline`, three rule tests and a check of the generator. The second Run really trains the kNN; its general criterion admits a loss of up to 0.05 relative to the baseline. It does not record before/after on one instance and does not check opposite orders at the same set of POS. In [SemanticCompilerTests](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/Tests/SemanticCompilerTests.cs#L159-L182) three `PredictByRules` are checked. The new card complements these checks; it does not replace them and does not weaken the assertions. The check of the novelty is limited to 29 documents of this package, the two listed test files and the primary learner/runner; a full audit of all tests is not claimed.

## 2. The real mechanism and the area of the change

In [PatternClassifier.cs:39–54](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/12.SemanticCompiler/Translation/PatternClassifier.cs#L39-L54):

```csharp
public void Train(IReadOnlyList<(int[] PosSeq, int Pattern)> examples)
{
    _train.Clear();
    _train.AddRange(examples);
}
// Predict: OrderBy(SequenceDistance).Take(_k).GroupBy(Pattern)
//          .OrderByDescending(g => g.Count()).First().Key
```

**Now:** `Train` replaces the table of labelled sequences; `Predict` reads this table. At an empty table the reader calls `PredictByRules`. **In the future coverage:** the same public API and the same `k=3`; before the fit write down four answers, pass six lessons once, then write down four answers for the same inputs. Do not change the training arrays after they are passed: `AddRange` keeps references to them. There is no optimizer, LoRA, DPO, generation by a teacher or new numeric vector here.

The place of the new code is only `Tests/ExperimentFixes/PatternClassifierLearningTests.cs`, the evaluator assigned below and the fixture JSON. The native class remains an existing internal detail of the semantic compiler, it is not declared a new `ILearningMachine` or a new router. A copy of the learner, a reflection access to `_train`, passing the gold into `Predict`, new production interfaces and a rewriting of `SequenceDistance` are not needed.

### Why the component of project 29 must not be replaced at the same time

[SemanticCompiler29.PatternClassifier](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/29.SemanticCompiler/Translation/PatternClassifier.cs#L8-L65) takes words, derives POS by short lists and applies fixed rules; it has no `Train`. The found [fusion consumer:213–238](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/18.CapabilityTraining/LlmIngredientLogicalUnits.cs#L213-L238) uses exactly this version, adding 0.20 for a coincidence of the label. The historical E25 measured another task: POS → structure, not text → POS → the choice of the final answer. A useful measurement does not prove that a change of this fusion component will improve the answer. TEST-POS does not change project 29, the fusion coefficient, the source normalization or the runtime dispatch.

## 3. The mathematical ground and the domain limits

For the sequence `s` the code [78–86](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/12.SemanticCompiler/Translation/PatternClassifier.cs#L78-L86) builds the set of neighbouring ordered pairs `B(s)={(s_i,s_(i+1))}`. The distance:

`d(a,b) = 1 − |B(a) ∩ B(b)| / |B(a) ∪ B(b)|`.

The three nearest rows vote for a class. This keeps the local direction of the pairs. The control `Q1=[3,8,7,10]` and `Q3=[8,3,7,10]` has one and the same multiset `{3,7,8,10}`, but different pairs `(3,8)/(8,7)` and `(8,3)/(3,7)`. A deterministic classifier to which only this multiset is available must give the same answer to both rows; at an opposite gold at least one will be wrong. The same is true for Q2/Q4. Therefore 4/4 on the panel cannot be obtained by a constant label or by unigram features alone. This is a limited proof of the expressiveness of the representation and a criterion of the test, and not a measurement of a new training.

| Input | The three nearest training rows in the established order | Distances | The result of the vote expected in advance |
|---|---|---|---|
| Q1 | T1, T2, T3 | 1/3, 4/5, 4/5 | SVO |
| Q2 | T2, T1, T3 | 1/4, 4/5, 5/6 | SVO |
| Q3 | T4, T5, T6 | 1/3, 4/5, 4/5 | VSO |
| Q4 | T5, T4, T2 | 1/4, 4/5, 5/6 | VSO |

In Q2 the third, T3, shares the distance with T5; in Q4 the third, T2, shares it with T6. In both rows the first two votes already belong to the needed class, therefore the expected label does not depend on the choice in this tie. The exact neighbor IDs are an explanation of the mathematics, not a mandatory private-state oracle. The test checks the public answers and the source data, it does not copy the internal algorithm to form expected.

A set of bigrams does not keep the number of repetitions and the whole global order. For example, `[7,8,7]` and `[7,8,7,8,7]` have the same set of pairs and distance 0. A classification of synthetic POS gives no general guarantee for negation, agreement, all languages, long dependencies or the order of the C# AST. These topics are not added to the new panel; otherwise the task and the ground of the experiment change. The highest justified priority is the training coverage of this concrete ability, and not a universal product replacement.

## 4. The fully given panel of one topic

Tags from the native source: `DET=0`, `PRON=3`, `NOUN=7`, `VERB=8`, `ADJ=9`, `ADV=10`. Classes: `SVO=0`, `VSO=2`; native fallback `IMPERATIVE_V=3` is not renamed. The SVO/VSO forms have the same structural meaning as the templates [GenerateExamples:94–103](https://github.com/lubochka/llm_mvp_core/blob/1fa9bac16ff209646f7abbd29dad2461df3ed538/12.SemanticCompiler/Translation/PatternClassifier.cs#L94-L103), but the rows below are a new authored regression fixture, not the restored historical160.

TRAIN, exactly in the order T1 → T6:

| ID | POS array | Authored label |
|---|---|---|
| T1 | `[3,8,7]` | 0 / SVO |
| T2 | `[3,8,9,7]` | 0 / SVO |
| T3 | `[3,8,0,7]` | 0 / SVO |
| T4 | `[8,3,7]` | 2 / VSO |
| T5 | `[8,3,9,7]` | 2 / VSO |
| T6 | `[8,3,0,7]` | 2 / VSO |

EXAM, four separate inputs, none is equal to TRAIN; the examiner gets the ID/array, the learner gets **only the array**:

| ID | POS array | Separate gold | Analytically expected native BEFORE | Analytically expected AFTER |
|---|---|---|---|---|
| Q1 | `[3,8,7,10]` | 0 / SVO | 0 / SVO | 0 / SVO |
| Q2 | `[3,8,9,7,10]` | 0 / SVO | 0 / SVO | 0 / SVO |
| Q3 | `[8,3,7,10]` | 2 / VSO | 3 / IMPERATIVE_V | 2 / VSO |
| Q4 | `[8,3,9,7,10]` | 2 / VSO | 3 / IMPERATIVE_V | 2 / VSO |

The two balanced classes give a constant baseline of 2/4. Q1/Q3 and Q2/Q4 are negative controls of a loss of the order inside one topic; not a mixture of several subject sets. The gold is written here before reading the future outputs, is kept separately and is not derived from `PredictByRules`, from the nearest row or from the actual result. BEFORE is taken by a real `Predict` of the empty table, and not by an artificial record of these expected values. AFTER is taken by a real `Predict` after the only fit. The length/number of the examples, k, the tags and the labels are not tuned to reach a green result.

The panel checks a near-template transfer with an added final ADV; this is not a family-disjoint or a language corpus. All four new expected are not measured yet. Do not pass off the future 4/4 as the historical .875, do not add a hidden bootstrap and do not enlarge the set to get the needed percentage.

## 5. State and reuse without a new search

The native `PatternClassifier` in the fully read file has no save/load/export API. The historical trained table is not saved in the two raw. Therefore a compatible ready checkpoint is not assigned here. Exactly one minimal fit is used, then both tests reuse one and the same immutable result of the acquisition. This is an explicit exception to the preference of restoration, caused by the real API; it does not permit creating a new lifecycle or passing off the JSON of the lessons as a trained model.

| Planned path | Exact content/responsibility |
|---|---|
| `Tests/Fixtures/ExperimentFixes/v1/PosBigram/train.json` | `[{"id":"T1","pos":[3,8,7],"label":0}, …]`, exactly T1–T6 from section 4 |
| `Tests/Fixtures/ExperimentFixes/v1/PosBigram/eval-inputs.json` | Exactly Q1–Q4, the fields id/pos; without gold/neighbor/route hints |
| `Tests/Fixtures/ExperimentFixes/v1/PosBigram/panel-gold.json` | Exactly Q1–Q4, the fields id/label from the separate gold; the evaluator reads it after all outputs are saved |
| `Tests/Fixtures/ExperimentFixes/v1/PosBigram/provenance.json` | The passport below; SHA256 of the really written bytes of the three data files, without self-hashing of the manifest |
| `Tests/ExperimentFixes/PatternClassifierLearningTests.cs` | Two `[Fact]` of section 6; the native type is named by the full `SemanticCompiler.PatternClassifier`, the ordinary existing reference of project 12 |
| `Tests/ExperimentFixes/PosBigramLearningFixture.cs` | One xUnit `IClassFixture` for both tests; it loads the material, creates the native k=3, writes before → Train → after and an immutable receipt; there is no second fit |
| `Tests/ExperimentFixes/PosBigramPanelScorer.cs` | Only an evaluator: independent row correctness, class support/confusion, the retention of the two old correct ones and the acquisition of the two new ones; without Train or a runtime decision |

The passport for the common loader of document 02:

| Field | Value |
|---|---|
| `fixture_id` | `pos-bigram-native-v1` |
| `source_commit`, `source_paths` | `1fa9bac16ff209646f7abbd29dad2461df3ed538`; the exact native/runner/raw paths of sections 1–2 |
| `fixture_authority_card`, `fixture_authority_commit` | The path of this card 34 and the real commit of its published version at the implementation, not `latest` |
| `topic`, `profile`, `learner` | `перевод` (translation); `pos-order-svo-vso`; `SemanticCompiler.PatternClassifier.Train/Predict` |
| `state_kind`, `donor_path` | `single-fit-in-memory-table`; `not_applicable:no_native_save_load_or_historical_table` |
| `model_identity` | `SemanticCompiler.PatternClassifier`, assembly `SemanticCompiler`, pinned source, `k=3`, the tag schema and the exact PatternNames from the native source |
| `tokenizer_identity` | `not_applicable:author_pos_arrays`; the text POS tagger and BPE are not called |
| `optimizer_policy`, `rng_policy` | `not_applicable:no_numeric_optimizer`; `not_applicable:deterministic_no_rng` |
| `train_ids`, `exam_ids`, `sha256` | T1–T6 and Q1–Q4 in the order of section 4; the hashes of the real fixture bytes |
| `model_facing_material_digest` | SHA256 of the bytes of `train.json`; separately the digest of the ordered `(int[] PosSeq,int Pattern)` after deserialization, before Train |
| `qualified_metric`, `historical_limitations` | Historical E25 top1; future panel `not_measured`; synthetic/non-family-disjoint, timing excludes Train, a native checkpoint is absent |

Use the `Tests/ExperimentFixes/ExperimentFixtureLoader.cs` assigned in 02; if it is not created yet, create only this common loader with the branch `single-fit-in-memory-table`. For this panel it validates JSON/identity and returns immutable arrays, it does not call the H512 donor, a neural bootstrap, an optimizer/RNG loader or an external teacher. Do not serialize `_train` by reflection. A restart of another test process means a new cold fit and must be counted as a new run, and not called a restore.

## 6. The tests and the finite budget

One class `LlmFromScratch.Tests.ExperimentFixes.PatternClassifierLearningTests` uses one `IClassFixture<PosBigramLearningFixture>`. Both checks get the already written receipt of one acquisition; the order of the calls of the test methods does not affect the training.

1. `NativeFitAcquiresVsoWithoutLosingSvo`: check the immutability of the training arrays and the IDs; the real outputs before/after, `train_calls=1`, `train_rows=6`, `predict_calls_before=4`, `predict_calls_after=4`; correctness BEFORE 2/4, AFTER 4/4, SVO 2/2 retained, VSO 0/2→2/2. These are criteria of the future test, not current measurements. The number of calls is recorded by the test fixture at the boundary of the real public calls, without a fake learner.
2. `SamePosMultisetWithDifferentOrderKeepsDifferentLearnedLabels`: on the same receipts check the equal sorted POS arrays Q1/Q3 and Q2/Q4, the different assigned gold and the different real AFTER labels; the absence of exact TRAIN/EXAM duplicates. It does not call Train/Predict anew. The control is tied to the result of one training, it is not an independent training experiment.

The budget of the new panel: **1 Train × 6 rows, 4 BEFORE + 4 AFTER = 8 Predict**, 0 additional fit, 0 neural updates, 0 teacher calls, 0 old E25 Run. There is no acquisition until the "first successful result": six rows are the whole fixed budget. Measure wall/CPU/allocated bytes for Train separately from the two readout sections; keep any deteriorations/growth of memory. The budget does not permit a warm-up Train, a multiple benchmark, the choice of the best seed or a repetition for a "prettier" time. At such a size one measurement of time is descriptive, without a conclusion about an acceleration.

### The old checks and the analysis of failures

| Existing check/symptom | Decision within TEST-POS |
|---|---|
| `E25_Run_Tier1_ProducesResult`, `E25_Run_EnhancedNotWorseThanBaseline` | Leave the sources and the assertions. Do not include them in the new targeted filter: they perform additional synthetic Train and do not belong to the budget of the panel. This is a limitation of this run, not a Skip/deletion of existing tests |
| `E25_PredictByRules_ImperativeV_DetectedWhenVerbFirst`, `E25_PredictByRules_SVO_WhenNounBeforeVerb`, `E25_PredictByRules_SOV_WhenVerbLast` | Keep and run as three old native fallback contracts |
| `SemanticCompiler_PatternClassifier_Imperative_VerbFirst`, `SemanticCompiler_PatternClassifier_SVO_NounVerbNoun`, `SemanticCompiler_PatternClassifier_SOV_EndsWithVerb` | Keep and run; do not change the rule expectations to learned labels |
| The new AFTER is equal to BEFORE or changed SVO to VSO | Check the namespace, one real Train, k=3, the JSON numbers, the order/immutability of the arrays and the separateness of the gold. Correct the test wiring, do not substitute actual as expected and do not change the native fallback |
| The production API changed after the pinned source or the native reader does not give the claimed result | Save the concrete diff/unsuccessful receipt and name the unfulfilled criterion. This test-only plan does not give the right to replace the algorithm/data or to mask a defect. The measured historical success remains historical |
| The build does not reach the test discovery | Apply only the [common precondition 02§10](02-learning-state-and-fixtures.md#native-build-prerequisite), identical for all; do not mend the whole solution and do not count zero tests as PASS |

This documentary session did not establish any fresh failing tests. No name above is declared red without a new log. The common contract 03 about changing tests is in force; the tolerance 0.05 of the old historical test is not carried over to the new exact-label test and is not tightened covertly in this scope.

## 7. Commands, artifacts and waiting

The Windows root: `C:/Projects/llm_mvp_core`. The existing Tests project: `Tests/LlmFromScratch.Tests.csproj`, Release/net9.0. Before the first command perform only the common precondition 02§10. The new test source is implemented first; until it appears, no run of the new filter is assigned.

**Baseline before the new test code:** exactly six existing rule tests, 0 Train:

```powershell
Set-Location C:/Projects/llm_mvp_core
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~E25E26E27Tests.E25_PredictByRules_|FullyQualifiedName~SemanticCompilerTests.SemanticCompiler_PatternClassifier_" --logger "trx;LogFileName=TEST-POS-baseline.trx" --results-directory artifacts/fbe/TEST-POS/attempt-0001/baseline
```

**After adding the tests/fixtures:** eight tests, including two new ones; only one shared fit:

```powershell
Set-Location C:/Projects/llm_mvp_core
$env:XIIGEN_FBE_SOURCE_ROOT = 'C:/Projects/llm_mvp_core'
$env:XIIGEN_FBE_OUTPUT = 'C:/Projects/llm_mvp_core/artifacts/fbe/TEST-POS/attempt-0001/resources'
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~PatternClassifierLearningTests|FullyQualifiedName~E25E26E27Tests.E25_PredictByRules_|FullyQualifiedName~SemanticCompilerTests.SemanticCompiler_PatternClassifier_" --logger "trx;LogFileName=TEST-POS.trx" --results-directory artifacts/fbe/TEST-POS/attempt-0001/tests
```

Zero or the absence of one of the named tests is not a PASS. Reconcile the Discovery with the names, not only with the final count. The fixture loader gets the source root from `XIIGEN_FBE_SOURCE_ROOT`, and the output from `XIIGEN_FBE_OUTPUT`; both variables are mandatory and are checked before BEFORE/Train. Under the source root there must exist `Tests/LlmFromScratch.Tests.csproj`, `12.SemanticCompiler/SemanticCompiler.csproj` and exactly the assigned JSON in `Tests/Fixtures/ExperimentFixes/v1/PosBigram/`. Do not rely on CopyToOutputDirectory, do not search over the computer and do not substitute another folder. The output must be exactly `source_root/artifacts/fbe/TEST-POS/attempt-0001/resources`; the absence/incorrectness of a variable gives a concrete setup-failure with zero training calls. The new input paths are computed only from the named source root. Write the native before/after into `resources/acquisition.json`, the comparison of the scorer into `resources/comparison.json`, the Russian conclusion into `report.md` in the root of the attempt.

Before the after-command the executor checks the initial handle and the absence of former training outputs. `baseline/` and `tests/`, created by the logger, do not block the first training. The first action of the fixture after the check of env/data-paths, before BEFORE and Train: an atomic `FileMode.CreateNew`, `FileAccess.Write`, `FileShare.None` for `resources/ownership.json` with PID/runId/startUTC. An existing ownership or the former `acquisition.json`/`comparison.json`/`status.json` forbid a new fit; it is forbidden to delete the marker, to overwrite the results or to make an autosuffix. Written into `status.json` is running, then in `finally` the terminal success/failure with the stage, the exception and the really completed counts. An error of the setup before the capture of the ownership is output to TRX/stdout with zero counts, without creating a false training receipt. An emergency exit without finally is determined by the initial tool handle/exit. The absence of a file is not proof of the absence of a run.

The runtime receipt contains the source/build identity, the manifest/data hashes, the real counts, the outputs by IDs, the times of the separate stages and the limitations; the report is formed from the completed receipt without Train. When a result exists, first read status/handle; do not repeat the acquisition because of the absence of a log. A live process is awaited by the regular wait of **the same** confirmed handle: `write_stdin` for `exec_command.session_id`, `functions.wait` only for `Script running with cell ID`, or the documented wait of the current PowerShell tool. The intervals are not longer than 60 seconds, without a background polling loop and without a new waiter process. Do not end the turn with the phrase «жду» (I am waiting) while permitted actions of waiting are available.

## 8. The boundary prompt → domain E2E

TEST-POS does not train `PromptFlowGroundingModel`, does not return `FlowRef` and does not choose a subject domain. `SVO=0` is a syntactic label, not domain0. The architecture of [FIX-E2E20](20-prompt-domain-e2e.md), the three topics and the six queries are kept; this addition needs **0 new E2E queries, 0 additional Train, 0 topics**. Its point of integration now is Test → native project12 learner → scorer. Including this learner into the text receiver/fusion requires a separate measurement of the influence on the result of the recipient, and here it is not passed off as a proven transfer. The Code/AST structure and natural-language POS do not substitute each other.

## 9. The ready prompt to the executor

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/34-pos-bigram-learning-coverage.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a foreign mechanism.
>
> Carry out only the assigned TEST-POS according to registry 01. The goal is a permanent native test of the acquisition of the SVO/VSO distinction after one fit; do not transfer the learner into product 29 or fusion now. Read AGENTS.md, CLAUDE.md, this card, 02/03; the skills `docs/skills/architect-behavior-classifier-SKILL.md`, `trainable-architecture-decision-SKILL.md`, `intent-to-plan-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `code-examination-SKILL.md`, `generated-code-review-SKILL.md`, `test-integrity-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `human-communication-GLOSSARY.md`. The model is the actual current model of the session by default, without an override. Use exactly the native `SemanticCompiler.PatternClassifier`, k=3, the files and the JSON lines of sections 4–5, the named tests and the commands 6–7. First the common precondition 02§10 and the baseline of the six rule-tests. Then one shared fixture: 4 real BEFORE, one Train of six rows, 4 AFTER; both new tests read this receipt without a second fit. The gold is separate and does not enter the learner. Do not run the old E25 Run, do not delete source/results. WRONG: to test another namespace, a rewritten copy of the algorithm, a ready answer instead of Train or a bag-of-POS, to mix in AST/other topics, to call .875 or the future 4/4 one's own new measurement. CORRECT: one native acquisition, independent outputs/gold, identical multisets with an opposite order and actually different labels, an explicit price. Recognize any useful measured gain by its reading; show all deteriorations, do not count 0→0 as a training result. At a failure mend the concrete wiring/fixture error, do not change the gold/k/native algorithm for the sake of PASS. The native state is not serialized: save/load is absent; no hidden bootstrap, reflection restore or search for another donor. Await a live run by the regular wait of the same handle until the terminal outcome, do not end the turn and do not create polling/relaunch. At a direct STOP/NEXT stop the old card immediately: it is forbidden to finish writing its report, tests, code, commit or cleanup under the pretext of completion; report only the confirmed status, at NEXT take the given ID of the registry. The report is in Russian according to 03§8, from the completed receipts, without a repeated training; the next ID is only from the registry.
