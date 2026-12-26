# P110: keep the numeric gain, do not assign a general replacement of the kernel

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q65](01-registry.md#work-t110). This is a separate reading of the results. The saved inputs and the checker named below are sufficient for it. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<a id="current-transfer-task"></a>
## The current entry of the transfer after the analysis of the audit — 3 November 2026

**Owner: T110 / P110, a conditional numeric transfer.** Keep the numeric gain of P110 and the existing ban on a general replacement of the kernel without its own admission. Check exactly the assigned numeric consumer and its mathematical function. This correction clarifies the existing task in [the registry](01-registry.md), it does not add a queue and does not cancel its admission based on benefit and regressions. The present order is a correction of the documentation; the execution of a product repair requires its own direct assignment.

**Good example:** Finite values pass an independent calculation within the original tolerance; NaN/Infinity and a wrong type are rejected before the comparison.

**A bad example and the expected correction:** Tolerance or expected are taken from the receipt being checked; a common scalar matched with a wrong output. Units, formula, precision and price are needed; a pure calculation is not called a measurement of the speed of the whole training.

**The mandatory part of the task being handed over:**

> Read completely this plan `C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-130-p110-numeric-projection-disposition-2026-11-02.md`, the chosen owner section and [contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md): AGENTS/CLAUDE, architecture, planning, plan-review, code-execution/code-examination/generated-code-review, prompt-patch-authoring and human communication; the main full list is §1. For tests add test-integrity, test-failure-triage, bug-to-tests. Read [44, §10–12](../experimets/codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md#10-one-current-entry-instead-of-several-contradictory-assignments). State what is already implemented and which one remainder is assigned; do not rewrite a working guard. Bind your own good/bad examples to the working caller and to the final decision. At a failure first save input/expected/actual, the version and the stage; do not weaken a correct regression test, change an outdated expectation only by an independent contract. Keep raw and the fixed gold. Do not pass off an expected red/green by the source as an executed test. Do not repeat an experiment for the sake of a report or of an absent acceptance. A new check with a model is permitted only in an assigned runtime slice with a finite budget; the current edit of documents does not permit it. The assigned paths/commands/fixtures are taken from the owner section, name an absent field to the author. Write the result in Russian: the effect before/after, the accuracy, the deteriorations, the checked code, the acceptance not performed. Wait for the original handle at a permitted execution; a direct STOP/NEXT is immediate.

The ground: [the addressed analysis of the remaining gaps](evidence/2026-11-03-post117-executor-context-review.md). The old results and limitations below are kept; when an old description differs from the live code, apply this delta by the named scope, do not count the whole transfer as closed.


<!-- POST113-CURRENT-2026-11-02:START -->
## Independent strengthening — P110: the missing full tolerance and NaN

R03 of plan 135 reproduced a false admission of NaN. The finiteness of the historical outputs was checked separately and was not refuted. `scalar-equivalence.json` keeps the full outputs A/B/oracle, but only `declared_abs_tolerance_min/max`: there is no per-coordinate vector of tolerances and no full W2. A future fixture must not read a non-existing field, substitute the maximum for all `t_i` or restore the weights from a hash.

The stage on saved data recomputes the errors, argmax and the finiteness of the numbers. A repeated check of the historical per-coordinate tolerance gets the status `NOT_OBSERVED_FROM_SAVED_TOLERANCE`. To check the comparator itself, a separate synthetic fixture is assigned: `expected=[2,1]`, `actual=[2,1]`, `tolerance=[0.000001,0.000001]`. The honest pair is accepted; in the single finite corruption `actual[1]=1.01`, therefore argmax and length are the former ones, but the numeric tolerance is violated. 10 more corruptions are listed in §4: three non-numeric/infinite values each for actual and expected, and four inadmissible tolerances. In each corruption exactly one field changes; the transport signature, if applied, is recomputed, the frozen expected is not.

The budget is 44 pure comparisons: 32 saved A/B outputs, one finite corruption, one honest synthetic case and 10 inadmissible numeric inputs. Train, Predict, MatVec and Encode: 0. Such a gate checks the protection of the comparator, but does not restore the missing exact tolerance for 16 historical rows. The HOLD of the general replacement of the kernel is kept.

Ground: [audit 134](codex-134-post113-transfer-and-experiment-audit-2026-11-02.md), [plan 135](codex-135-post113-addressed-repair-plan-2026-11-02.md). This is a clarification of an already published owner; no new owner of the implementation is created. Native code was not executed by the current audit.
<!-- POST113-CURRENT-2026-11-02:END -->

02.11.2026. Research slice: `21007e25ec3f6f6634dd8733fc8631ae267e518c`. Author: `/root/post107_card_context`. **Planning and reading of saved data; no new runs and no product edits.**

SIMD reduced the worst absolute error on the measured trained matrix by 58.04%. At the same time the worst relative error grew by about 59.98%, and some inputs became worse also in absolute error. Therefore the local gain is kept, but the condition «a gain of more than 5% without other deteriorations of more than 5%, except CPU» for a general replacement is not closed. **Status: HOLD of the general replacement; the measured equality within the declared tolerance is accepted as a local result.** This is not a new permission to repeat P110.

## 1. What was really measured

The identifier is **P110-PRIMARY-01**, the directory **P11001**, row Q110. The directory `P1101` belongs to the eleventh experiment and its repair R29; its data are not mixed in here.

Primary sources: [passport](../experimets/cards/P110-numeric-matrix-cost.md), [report](../../../../experiments-v2/RP01-MICRO/P11001/results/attempt-0001/report.md), [row-by-row numeric output](../../../../experiments-v2/RP01-MICRO/P11001/results/attempt-0001/raw/scalar-equivalence.json), [corruption of a coordinate](../../../../experiments-v2/RP01-MICRO/P11001/results/attempt-0001/raw/corruption-control.json), [expense](../../../../experiments-v2/RP01-MICRO/P11001/results/attempt-0001/raw/budget-audit.json), [terminal receipt](../../../../experiments-v2/RP01-MICRO/P11001/results/attempt-0001/run-1.receipt.json). The terminal that was read: exit 0, `timed_out=false`, `child_terminal_confirmed=true`; this is a historical run by another executor.

| Axis | A — MatVecPlain | B — MatVec | Admissible conclusion |
|---|---:|---:|---|
| Maximum absolute error relative to one double oracle | 1.3435864723e−6 | 5.6376216051e−7 | Local improvement of 58.04% |
| Maximum relative error | 2.0233471079e−5 | 3.2370326193e−5 | Deterioration of 59.98%; must not be hidden behind the absolute maximum |
| Absolute error for token 0, including panel-01 | 1.4852156571e−7 | 4.2888152052e−7 | Deterioration of 188.77%; repeated rows are not independent experiments |
| Absolute error for token 1 | 3.7434353040e−7 | 4.5848879893e−7 | Deterioration of about 22.48% |
| Accepted full outputs / matching argmax | 16/16 | 16/16 | Both implementations are within the tolerance declared in advance |
| Window of 16 answers | 3.8354 ms | 1.3959 ms | Observation −63.60%, causality not established |
| Time of the kernel itself | 0.5039 ms | 0.7418 ms | Observation +47.21%, the opposite sign |
| Allocations of the arm | 11 744 bytes | 11 032 bytes | −712 bytes; equal arrays, a possible influence of the counter is not checked |

One network 22→32→22, seed 42, LR 0.05, 200 × 12 = 2400 updates. Loss 3.067961→0.412131; panel 0/16→12/16 with a proven ceiling of 12/16 and a constant answer of 6/16. This is an acquisition of mappings by the common network before A/B, not an advantage of SIMD in training. All four exam inputs already occur in TRAIN after encoding: a conclusion about generalization is closed.

The whole cost: 1 fit, 2400 updates, 32 native Predict (16 before + 16 after), 32 adapter Predict (16 A + 16 B), 64 in total; separately 43 physical kernel calls (32 for the arms + 1 repeated control + 10 component controls), 11 different inputs. Preparation 3.3077 ms / 33 664 bytes; training 156.5562 ms / 156.25 CPU-ms / 3 863 504 bytes. Warm-ups and additional gradients: 0. The process peak is 45 883 392 bytes; the peak per arm and the hardware operations inside Vector.Dot are not measured. The number of unique inputs is not an expense.

## 2. The real mechanism and the limits of its owner

At the pinned slice [ProbeNeuralNetwork.cs:71](../../../../35.ExperimentsV2/Core/ProbeNeuralNetwork.cs:71) trains embedding, W1/b1 and W2/b2. [Predict:184](../../../../35.ExperimentsV2/Core/ProbeNeuralNetwork.cs:184) computes the answer with its own loop `sum += _w2[i, j] * h[j]` (:197–203). [SimdMatMul.cs:17](../../../../35.ExperimentsV2/Core/SimdMatMul.cs:17) uses Vector.Dot and a scalar tail; :44 is a sequential float loop. A different order of summation explains the possibility of different errors, but does not prove a universal superiority of one order.

```mermaid
classDiagram
  class ProbeNeuralNetwork
  class LearnedProjectionAdapter
  class SimdMatMul
  class ScalarProjectionOracle
  ProbeNeuralNetwork --> LearnedProjectionAdapter : extracted weights and hidden
  LearnedProjectionAdapter --> SimdMatMul : A or B
  ScalarProjectionOracle --> LearnedProjectionAdapter : independent comparison
  note for ProbeNeuralNetwork "Existing training probe network; native Predict without SimdMatMul for now"
  note for LearnedProjectionAdapter "Only the host of P11001; not a production caller"
  note for SimdMatMul "Two existing numeric kernels"
  note for ScalarProjectionOracle "Double oracle; not a producer of the answer"
```

| Link | Concrete value and expected meaning |
|---|---|
| Network→adapter | One trained W2 22×32 and one hidden 32; after the arms the weights are the former ones |
| adapter→kernel | panel-01/token 0: both logits 22, one argmax; the numbers are still compared in full |
| oracle→comparison | Coordinate 7 is shifted by 0.0019770386 with a tolerance of 1.9770386e−6: a refusal exactly on that coordinate |

Outside Tests/experiments-v2 the search `git grep` by tracked source SHA found SimdMatMul at E12MatrixOpt, and ProbeNeuralNetwork at E11/E28/E29/E31/E44/E45/E48. This is the measurement infrastructure of project 35, **not the established main LLM learner and not the prompt→domain route of the product**. `Compile Include` in [Experiment.csproj](../../../../experiments-v2/RP01-MICRO/P11001/Experiment.csproj) builds the same bytes into P11001Experiment and does not call the standard ExperimentsV2.dll. The missing caller is a limitation of the transfer, not by itself a proven bug of the product.

[Plan 105](105-addressed-repair-plan-2026-10-30.md) already has a repair of the backward pass of Probe; [45](45-attention-transpose-strides.md) has another tensor/transpose path. These owners are not replaced and not reopened. In fixes at the slice there is no separate transfer plan for the measured P11001; the links P1101/R29 are another result. A search for exact PRIMARY/mechanisms was also performed over the local DPOLegalLearning, DpoImplementation, orchestrator-extensions, external_domains, language_translate; fetch was not performed, and the completeness of the remote history is not claimed.

## 3. The mathematical contract of a future qualification

For a row of length n=32, u=2^−24: γn=nu/(1−nu). The source oracle declares `tol_i=γn Σ|W_ij h_j| + u(|b_i|+Σ|W_ij h_j|)` before the answer. The tolerance depends on the input and the weights, not on the received A/B. Compare all 22 numbers, the absolute error, the relative error with an explicitly named denominator, argmax and near-tie separately. Near a zero reference the relative error is ill-conditioned; this requires a criterion chosen in advance, not the removal of an inconvenient metric after the result.

The policy «B is always more exact» is rejected by the already saved token 0 / token 1. An edit of the storage of W2 to flat row-major is not assigned: it would affect TrainStep and the existing guarantee «all derivatives on the weights before the step». If a narrow probe transfer is chosen later, a single projection method must serve train-forward and Predict while keeping the deferred updates; the flatten-cache must be updated after each change of W2. Changing only the reader while leaving an outdated copy of the matrix is forbidden.

## 4. The concrete next check and the test repair

The nearest admissible result after a separate assignment is a **qualification of the saved numbers**, without a repeated PRIMARY: the future `Tests/ExperimentFixes/P110NumericQualificationTests.cs`, a common fixture reads the saved full_output A/B and the oracle from scalar-equivalence. There are no full per-coordinate tolerances there: the 32 saved comparisons recompute errors/finite and do not give a new pointwise admission PASS. An explicit synthetic comparator fixture with a tolerance set in advance serves the negative cases, as clarified above. Tests:

- `SavedLearnedProjection_ReportsAbsoluteAndRelativeTradeoff`: all 16 rows, one oracle per row, both errors side by side; do not turn the abs gain alone into a global PASS.
- `FullOutputComparison_RejectsChangedCoordinateWithSameArgmax`: a deep copy of the explicit synthetic comparator fixture; change one coordinate while keeping argmax, length and the agreed transport digest; the same evaluator must reach the numeric boundary, original/gold unchanged; an honest synthetic counterpart with a tolerance set in advance is accepted.
- `NumericQualification_RejectsNonFiniteAndInvalidTolerance`: Exactly 10 separate inputs: actual = NaN, +Infinity, −Infinity (3); expected = NaN, +Infinity, −Infinity (3); tolerance = NaN, +Infinity, −Infinity, −1 (4). In each, one field of the honest finite fixture changes and the rest are kept; each input gives a technical refusal. In the current experimental NumericOutputVerifier the ordinary `abs > tolerance` by itself does not reject NaN; it must not be copied as a universal ready acceptor.

The planned budget of this stage: **Train 0, Predict 0, MatVec 0, Encode 0**; 32 saved error/finite comparisons, 1 finite synthetic mutant, 1 lawful synthetic counterpart, 10 numeric-invalid cases = 44 pure comparisons. The test file does not exist yet; the command, only after its implementation and a separate assignment:

```powershell
dotnet test C:/Projects/llm_mvp_core/Tests/LlmFromScratch.Tests.csproj --filter "FullyQualifiedName~P110NumericQualificationTests"
```

This is not a transfer of speed/training. If a change of W2/layout is permitted later, the existing `ProbeNeuralNetworkGradientTests.WholeOneStepVector_MatchesTheGradientTakenBeforeTheStep` and `LossUsedForFiniteDifferences_AgreesWithTheProductionForwardPass` are mandatory; the fixture private-field shape may be adapted to the new layout, but the mathematical expected derivatives must not be replaced by the received numbers. Not all Tests/SimdMatMulTests check this class: there is TensorOps/SimdOps there, therefore a common green filter is not a native Probe proof. Do not rewrite the historical red journals and the P110 raw.

For a general replacement the following are still missing: an agreed multi-axis tolerance, a confirmed ordinary consumer, a full plan of its saving/Load, an exact dose budget of native regression/E2E. This is a concrete HOLD of the dependent stage; new sizes 64×64/512×64 and new training runs are not assigned by this document. Adding an experimental adapter must not be used to pass off Prompt→domain→learner→restore as a path that has been taken.

## 5. The prompt to hand over

> **This part is handed over together with the task:** apply [the current entry point of this plan](#current-transfer-task), its own pair of good/bad examples and [44, §10–12](../experimets/codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md#10-one-current-entry-instead-of-several-contradictory-assignments). The main skill stack is 120 §1; for failures additionally test-integrity, test-failure-triage and bug-to-tests. Parts already written are kept. Check the path up to final acceptance, an independent expected value and the full assigned composition; do not present the source of a test as its run. With a documentary order: only documents and saved evidence, without runtime. The old PRIMARY is not a repair command. A direct STOP/NEXT is immediate.

> Open in full the card's own plan C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-130-p110-numeric-projection-disposition-2026-11-02.md and its primary sources. Before a new assignment, perform a fresh full reading of AGENTS/CLAUDE and of the main+role stack according to C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md §1, the roles according to C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md §2, the applicable checks according to C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. Only the directly assigned stage; now READ_ONLY_RESEARCH+Markdown, a run is forbidden. The default model of the current session, without an arbitrary replacement. Do not confuse P11001 with P1101. Keep the abs gain and all rel/per-row regressions; do not copy the old NEXT as a permission. If the saved-only stage of §4 is assigned, the budget Train/Predict/MatVec is 0, without retraining for the restoration. Required IDs are defined before execution; check_passed compares raw_actual with frozen_expected; a correct raw false of a refusal is not an error. Missing/duplicate/NOT_RUN/exception or nonzero/timeout/unknown terminal do not give an accepted attempt. Keep input/expected/actual/stack/SHA until the correction; fixture/stale expectation/product regression/infrastructure separately. STOP/NEXT of the user are immediate; do not relaunch and do not move automatically to the next ID.

## 6. The limit of reading and readiness

Fresh full reload of this session: local AGENTS, RTK, canonical AGENTS/CLAUDE, the 12 main skills of contract 120 and 5 applicable roles (intent-to-plan, phase-planning, improvement-measurement, experiment-design, test-integrity); truncations are restored. The context tool refused access to the canonical root; the permitted host read-only fallback was applied. The primary reports/raw and the named sources were read in a targeted way; a full reading of all cards/branches is not claimed. The author's reconciliation is not an independent review; the parent checks this document separately. Not a single future command was run here.

> Note of 25 November 2026 (executor): the stage assigned by section 4 is executed:
> the qualification of the saved numbers. The queue row is
> «numeric projection with a checkable error» (work number 65 in the list of exact works of 22 November).
> **What was added:** one new file `Tests/ExperimentFixes/P110NumericQualificationTests.cs`
> with three checks: `SavedLearnedProjection_ReportsAbsoluteAndRelativeTradeoff`,
> `FullOutputComparison_RejectsChangedCoordinateWithSameArgmax` and
> `NumericQualification_RejectsNonFiniteAndInvalidTolerance`. There is not a single edit outside the directory
> `Tests`: `35.ExperimentsV2` and `experiments-v2` were only read,
> the hold on the general replacement of the kernel and the ban on rewriting the storage of the matrix of the second
> layer were respected.
>
> **What defect this acceptance guards against.** In the checking test bench
> (`experiments-v2/RP01-MICRO/P11001/src/NumericOutputVerifier.cs:49`) a coordinate
> is declared unfit by the rule «the difference is greater than the tolerance». If the difference is not a number,
> the comparison of a non-number with a number is false, the coordinate does not get into the refusal, and the unfit
> output is declared ACCEPTED. The acceptor of the new check decides the fitness of the numbers themselves
> and of the tolerance BEFORE the comparison, therefore such an input gets a technical refusal.
> The difference is measured and written into the check itself: on the same ten unfit inputs
> the rule of the test bench would have declared four of them fit: a non-number output, a non-number reference,
> a non-number tolerance and an infinite tolerance.
>
> **What the recomputation of the saved numbers confirms.** Sixteen rows of the panel,
> two arms per row: thirty-two comparisons. The recomputed largest
> errors matched the saved ones EXACTLY, without any tolerance of the match: the worst
> absolute error of the scalar arm 1.3435864723021496e-6 against 5.637621605103504e-7
> for the vector arm, the worst relative 2.023347107943543e-5 against 3.237032619314696e-5.
> Hence both axes of the card: the absolute gain of 58.04% and the simultaneous
> relative deterioration of 59.98%. The deterioration of 188.77% for input zero and of
> 22.48% for input one are also reproduced and are claimed separately, therefore a gain on one
> axis does not become a common «passed».
>
> **A reading trap that was found and that the next executor should know about.**
> The saved outputs of the arms are single precision, the reference is double. If one reads
> the outputs of the arms directly in double precision, the recomputation diverges from the saved numbers
> by up to 4.7e-7, and instead of the gain of 58.04% one gets a deterioration of 6.56%.
> The check reads them as single and widens them to double, that is, exactly as
> the run itself compared them.
>
> **The historical per-coordinate tolerance stays unobserved.** In the saved
> rows there are only the smallest and the largest declared tolerances of a row;
> there is no vector of tolerances there. The check asserts this by a search over the fields of the row themselves and sets
> the status `NOT_OBSERVED_FROM_SAVED_TOLERANCE`; the largest tolerance is not substituted for all
> coordinates, and the weights are not restored from the fingerprint.
>
> **The budget of the stage was kept:** training 0, predictions 0, matrix-by-vector
> multiplications 0, encodings 0; comparisons 44: thirty-two saved, one honest
> synthetic case, one finite deliberate corruption, ten inadmissible numeric inputs.
>
> **Run by name, through the discovery of checks.** The base measurement on the unchanged
> source with a forced rebuild gave 44 names of the affected family
> (`ProbeNeuralNetworkGradientTests`, `ProbeWarmStartLearningTests`,
> `P4801WeightingCurriculumCeilingTests`, `P4901FinitenessGovernedWarmStartTests`,
> `SimdMatMulTests`) and zero names of the new check; this is what confirms that the row was
> open. After the transfer, a run of the same family plus three new names:
> 47 names were requested and executed, 0 failures, no name of the base measurement disappeared
> from the run. There is not a single pre-existing red test in this family; the expectations
> of the existing checks did not change.
>
> **Three deliberate corruptions turned red, each by its own assertion.** The corruptions are of values within
> the boundaries of the code, without crashes and without going out of the array. A shift of one coordinate
> of the saved output of the vector arm by 1e-5: 4.2888152052000805e-7 was expected,
> 1.0027974069237722e-5 was received. Softening the corrupted coordinate of the synthetic fixture from
> 1.01 to 1.0000005 with the former chosen class and the former length: expected was
> a numeric refusal, received was an acceptance. Weakening the boundary of the negative tolerance:
> a technical refusal was expected, a numeric one was received. After each failure the source
> was restored BYTE FOR BYTE — the fingerprint of the file is again
> `2a2ebbd5dc5667882e4c035551fc7e14d860785bf9e681741ba447683e2ec1dd`, 57367 bytes —
> a forced rebuild was performed, and the positive control is green again:
> no source file is newer than the built check assembly.
>
> **What this work does NOT prove.** It does not lift the hold on the general replacement
> of the numeric kernel and does not add a per-coordinate tolerance for the sixteen
> historical rows. It says nothing about the speed of training or of the answer and does not
> prove the superiority of one order of summation over another. It does not change
> the product code: a separate projection and an error-based tolerance
> still do not exist in `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs:184-205`, and this
> stays on hold according to the text of this very card. The numbers of the former experiments were not
> remeasured. Evidence: `artifacts/fbe/Q65-NUMERIC-PROJECTION-QUALIFICATION/`.
>
> **Deviation from the text of the card:** the result directory of the run is placed in the evidence
> (`artifacts/fbe/...`), not in `experiments-v2/_runners/...`, because the work order
> of the executor forbids writing into the directory of the experiment test benches.
