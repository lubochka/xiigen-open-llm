# Audit of transfers after the acceptance of A07 and a check of the accuracy of the experiments

**Addition after the connection was restored, core 6b52307d:** the former audit and its source pins are kept below. The later check of F03 confirms the missed regression **51/51 + a separate 3/3**, the corrected oracle of fields and the existing handling of a failure inside the single-shot write; early capture, closing and bypassing writers stay open. [Fresh review](codex-resumption-core-review.md), [independent recomputation of six raw](codex-resumption-experiment-review.md), [preservation of publications and reconciliation of the queue](codex-resumption-checkpoint.md). The next step in the [plan](codex-repair-plan.md) is updated; the sections f089/f95 below are evidence for their own slices.

Date: 12 November 2026, Asia/Jerusalem. Author: Codex. Scope: `llm_mvp_core/codex/dpo-implementation` and `xiigen-planning/llm_plan3`. This is a continuation of the previous audits with a recheck of the fresh state, not a re-issue of all old remarks as new ones.

**Result of the audit: the accepted correction of the choice of an admissible phrase plan is confirmed. The later draft of F03 has already added directory capture and a single-shot write to the shared sink; the next work is to bring this mechanism to the real entries and to the closing of the attempt, then the external result of execution and the mandatory restrictions of P50.** In the experimental conclusions, the origin of the improvement, the composition of the check panel, the price of the full chosen class and the independent ceiling of the constant answer were clarified. Addressed changes were made in six current cards; the full execution plan is in [codex-repair-plan.md](codex-repair-plan.md).

The audit and the plan are complete in the named scope. The implementation of the remaining product corrections and their native acceptance are not declared by this document.

## 1. On what state the conclusions are based

| Source | Pinned state | What was done with it |
|---|---|---|
| Core | [f089a7d55d359ff103d0cdd9ddfb26eee346a16b](https://github.com/lubochka/llm_mvp_core/commit/f089a7d55d359ff103d0cdd9ddfb26eee346a16b) | The current consumer/producer/writer, the existing checks and the saved results were read; critical inputs are protected by Git blob SHA |
| Later delta of core | [f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64](https://github.com/lubochka/llm_mvp_core/commit/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64) | Before publication, the new sink, the ownership tests and the saved results were checked separately; the former f089 counterexamples are not presented as the present implementation |
| Acceptance of A07 | [b64ba198f6939440bb7e03365648d3b128720f37](https://github.com/lubochka/llm_mvp_core/commit/b64ba198f6939440bb7e03365648d3b128720f37) | Compared with the present ordinary consumer and the named TRX |
| Planning | [60a43da35df6452299134e1827014d6dc06e97e0](https://github.com/lubochka/xiigen-planning/commit/60a43da35df6452299134e1827014d6dc06e97e0) | The setups were checked and dated clarifications were made without changing the historical results |
| Former audit and board | [audit of 12 November](../codex-audit.md), [board at the original slice](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/docs/plans/replanning-possible-diffs/claude-audit-board-2026-11-11.md) | Each current row below distinguishes a fresh check from an inherited remainder; the outdated remark about the unconnected planner is withdrawn |

The work was split into independent checks of the product, of the experiments and of the execution of the attempt. The parent repeated their programs on the same pinned inputs; the JSON matched byte for byte. In addition, the mandatory restrictions of P50 and the loss formula were checked. These are four kinds of evidence: reading of the source, recomputation of saved rows, an independent mathematical/file counterexample and reading of the former native result. They do not add up to a number of «new product tests».

In this environment, `dotnet` and `pwsh` are absent. No new native tests, training, Generate or model Save/Load were run. The saved TRX below are the former execution, rechecked by content. The numbers of future execution in the plan have the status of an assigned budget.

## 2. The transfer of phrase admission: what was really accepted

The ordinary path in `TranslationTrainedUnits.cs` already calls `PlanAdmissible` with the same admission rule by which the ready answer is checked. EN_RU, a maximum of eight normalized words, the ban on accepted one-word mappings and the current thresholds are kept. Consequently, the old R03/F01 «connect the new planner to the ordinary consumer» is no longer a task. Explicit dated corrections were added to the old audit and plan; their historical bytes are kept. [Detailed check](codex-product-review.md).

The current algorithm keeps the best path for each **exact number of phrases**. Its completeness depends on the monotonicity of admission in coverage at a fixed number of phrases and on coverage being the first substantive criterion. A future optimization by categories 0/1/2+ is not yet the current implementation.

An independent exhaustive search on strings of length 1–5 checked **33 866 graphs**: the Python projection of the present algorithm has **0 discrepancies** with the full search for the admissible optimum. The former rule with a single winner diverges on **2 136 graphs**. This is a distinguishing negative control; it does not measure translation quality, C# runtime, memory or the future optimization. [Program](codex-product-recheck.py), [result and test names](codex-product-rechecked.json).

From the saved A07 TRX, the real result rows were read again:

| Package | Saved execution | What it confirms |
|---|---|---|
| Two named classes | 30/30 Passed: coverage 20 and admission 10 | The current selected checks of coverage and admission |
| Four checks of the card | 4/4 Passed | The named neighbouring checks of TranslationDomainTests |
| Revert to the former algorithm | 25 Passed / 5 Failed | Sensitivity of two ordinary ProductPath and three Planner cases; the old coverage class stays 20/20 |

Keeping this acceptance does not close three remainders. The two new ProductPath bodies do not run Save/Load; the neighbouring general roundtrip does not prove precisely their behaviour after the restoration. The existing component allocation guards are useful but do not give a comparable measurement of the whole ordinary path. DenseEdges with 14 phrases is not an upper bound: eight different words have 27 multi-word substrings of their own of length 2–7 even without singles and the full exact-source key. The reachability of such trained memory through the real producer and the actual ordinary route has not yet been executed. [Limits and addressed remainder](codex-product-review.md).

## 3. Current defects of transfer and execution

### 3.1. Confidence is confirmed by a route of another flow

In `PromptFlowGroundingModel.TryGround`, the nearest confirming pair is searched globally; the body through `FindLearnedPair` is already filtered by the chosen FlowRef. Therefore a correct body does not prove that the confidence is lawful.

On the pinned formula A=(FLOW-01, alpha), B=(FLOW-02, beta), query `beta FLOW-01`: A is selected, its own similarity equals 0, B of the other flow gives 1/3, and the confidence of A becomes 29/30. The reverse order of lessons does not change the counterexample. This is a computation of the formula, not the probability of a correct answer or a new native result. The addressed repair is the existing FlowRef overload in the confirming search; ranking, thresholds and the useful body filter are kept. The active revision remains a separate task. [Sources, computation, card 48](codex-product-review.md).

### 3.2. Late F03: capture is implemented, coverage and closing are still incomplete

On the main slice f089, the shared sink returned the former untracked root and replaced files; these counterexamples are kept as history. Before the final publication the branch moved to **f95a96b**. The new sink already checks occupied/untracked, captures the marker through CreateNew, writes single-shot evidence through a temporary file and a non-overwriting rename, and checks the relative path. The old claim «the present sink has no capture at all» is withdrawn. [Later check of the sources](codex-late-ownership-review.md).

However, the order «before training» is proven only for the synthetic OwnThenTrain. In the ordinary P58, the factory is still called through Lazy at the first WriteEvidence: the main Fact has already performed the cold read, TrainBatch and the repeated read. The direct FIX-P56 is not changed. A shared owner for the external stdout/TRX, a real race of two processes, a check of the binding fields and the regression callers are also not accepted on the basis of the presence of one marker.

The fresh check found two more limits of the new implementation: CompleteAttempt writes the completion file, but the same sink continues to accept writes; OrdinalIgnoreCase in containment admits a neighbouring directory with a different case of the name on a case-sensitive FS. An additional bypass: ResolvePath returns the existing raw path, after which a caller-level replacing write bypasses the single-shot method; this does not refute the protection of File.Move itself. These are source-level/Python counterexamples, not new C# runs. The evidence and the necessary changes are listed in the later memo. The external launcher still has its own live claim and terminal; the task is to reconcile coverage and state while keeping the useful new protection of the sink.

The old [11 observations on f089](codex-attempt-review.md) are not renamed into a check of the corrected sink. The new saved native receipts of F03 were analysed separately in the [evidence check](codex-late-ownership-evidence.md): 14/14 and 14/14 contain 9 ownership +4 sink +1 caller, reviewer13/13 the same 9+4 without caller. Each mutation gives 8 Passed/1 Failed on its distinguishing control. This is not a regression of thirteen ordinary callers. DLL/source binding is incomplete; the absence of such a link is not proof of a wrong DLL.

### 3.3. The inner result is not yet the result of the process

In P58, some assertions stand before the final write, the last one after `status.json/report.md`. In Learn07, `ExitCode=null` is already corrected; the old remark about a false zero must not be repeated here. But shared artifacts and the local `parent-review` are written before the last assertions.

An additional counterexample concerns the summarizer: a missing TRX and a journal `COMPLETED_GREEN` with total=passed=1 give, in the checked branch, OpenCount=0 and ReadableBatchCount=1. A marking of the provenance `JOURNAL_ONLY/NOT_PROVEN_RAW` is needed; the journal must not increase the confirmed completeness of raw. This is not proof that the native runner really performed PASS. [Check and 11 observation records in eight scenarios](codex-attempt-review.md).

### 3.4. The mandatory guard of P50 does not govern usability

The current `P5001/attempt-0002/Program.cs` adds the mismatch between the number of main lessons and the assigned eight to `guardProblems`. But `learningValidity` and `hypothesisStatus` do not depend on this list; the end of this path returns 0.

A fresh translation of these branches with an explicit artificial fixture «9 lessons instead of 8; positive metrics» simultaneously obtains `COMPLETED_WITH_GUARD_PROBLEMS`, `VALID_FOR_NAMED_UNIT`, `SUPPORTED_FOR_NAMED_METRIC` and return 0. The saved experiment was not changed; the ninth lesson was not run. The correction must link the mandatory guards, scientific usability and the process exit through one result builder. [Pinned source counterexample](codex-cross-check.py), [JSON](codex-cross-check.json).

### 3.5. The returned loss and the gradient diverge under saturation

At the current `ProbeNeuralNetwork.TrainStep`, the loss equals `-log(max(p_target, 1e-7))`, and the derivative is computed as `p-y`. With logits [0, -20] and target=1, the first formula gives approximately **16.11809565**, the stable cross-entropy **20.000000002**. The finite difference of the clipped loss equals 0, whereas the backward target-gradient of approximately -0.999999998 coincides with the derivative of the stable cross-entropy.

The fresh check uses Python double and the pinned C# formulas; it is not a finite-difference check of all parameters of the C# float network. The plan is to reconcile the returned quantity with the already chosen gradient through log-sum-exp, then check the real parameter blocks. Zeroing the gradient for saturated wrong examples is not a correction. [Computation and limitations](codex-cross-check.json).

## 4. Experiments: arithmetic, the origin of the improvement and the price of the command

The recomputation pins **32 inputs: 25 raw JSON and 7 C# sources**, including three producer helpers. In the intermediate publication there were 29 inputs; after peer review three dependencies were added, and the former JSON is kept separately. The lesson multipliers are now derived from builder paths. P50 raw are checked here by fingerprints; a new numeric verdict of P50 on these files is not claimed. [Report](codex-post-admission-experiment-review.md), [manifest](codex-post-admission-inputs.json), [program](codex-post-admission-experiments.py), [result v2](codex-post-admission-recomputed-v2.json).

| Experiment | Fresh check | Which conclusion is admissible |
|---|---|---|
| P48 | Both arms 12/16; six answers changed: three gains and three losses | An equal aggregate does not mean identical behaviour. A paired table gains/losses is needed |
| P49 | Cold EXAM: 2 exact-pair seen, 1 seen-input/new-target, 1 unseen input. Warm+new: 4 exact-pair seen | A new target with a familiar input is not a new input; exposure is counted for a concrete phase and state |
| P49, new project | The only gain `c-f3-p2`, 3→0, is already present in new TRAIN | 7/8 versus 6/8 is a measured improvement of the panel, but it does not prove transfer to an unknown pair |
| P52 | Cold answer 0/4; independent gold-frequency ceiling 2/4. In the trained arms the answers are 4/4 and 4/4, the tense address 1/4→3/4 | Do not mix cold performance, the best constant answer and a separate addressed indicator |
| P58 | The corrected e1 gets 1/1 through exact-source; the other seven literal Source get 0/7 in all three arms | Local assimilation of the correction is confirmed. The full panel after the correction is not an independent held-out set |
| P58, counterexample | Usability of the wrong actually issued answer changes 0→1 | This is a separate useful limit of lesson validity; it must not be erased by the absence of a difference in the final accuracy of the arms |

For P58, e1 is `Anna opened the window`: before the correction «Анна открыла дверь» (Anna opened the door) was obtained, while the correct target is «Анна открыла окно» (Anna opened the window). The same source/target pair then becomes part of the corrective lesson. After the correction, the only correct answer comes through `executor-en_ru-exact-source`. The split 1+7 is determined by the **literal Source**: the absence of aliases, of model key matches or of a source-family overlap for the other seven is not proven.

The price of the chosen command also differs from the price of the main Fact:

| Selection according to the current source | Unit TrainOnExample calls | Direct Tokenize→Execute reads |
|---|---:|---:|
| Main P58 Fact | 105 | 56 |
| The whole P58 class, 16 Fact declarations | **261** | **104** |
| Main P52 Fact | 12 | 12 |
| The whole P52 class, 2 Fact declarations | **36** | **28** |

This is a **conditional source-derived budget**: each selected Fact is executed once, all successful paths are taken, there are no retries. It is not a historical counter, native discovery, a number of unique training pairs or a count of the full orchestrator Flow. The producer of the shared batch adds three Unit examples per pair; setup, controls and additional Facts are included. Before the next run, the actual discovered IDs and the counters of the same assembly are needed. [Derivation of the multipliers and the breakdown](codex-post-admission-recomputed-v2.json).

## 5. Reconciliation with the current board: nothing lost and nothing accepted twice

| Row | Status after this audit | Next action |
|---|---|---|
| B01/F01 | The connection and the choice of the admissible plan are accepted; the old remark is withdrawn | Remainder: after-load, an extended panel, a resource contract; 0/1/2+ is a separate decision |
| B02/F11 | Inherited recomputation of Wiki: 7 updates, 4 active and 14 empty epochs out of 18; the full replay was not repeated here | Correct the units and assign a lawful early-stop; do not hardcode four epochs |
| B03/F06 | P52 ceiling 2/4 freshly confirmed; cold 0/4 is a different quantity | Correct the producer/the prose of the measuring instrument and the independent control |
| B04/F10 | The current formula and the numeric counterexample are freshly checked | Stable loss + a consistent finite difference on the real code |
| B05/F03 | On the later f95 the sink got claim/single-shot; ordinary timing, sealed state and platform containment are not yet closed | Complete the coverage up to setup/Train and the closing; do not write the new mechanism again |
| B06/F04 | P58, Learn07 and the missing-TRX fallback are freshly checked | External terminal and the provenance of all final counters |
| B07 | The historical full run stays interrupted | 13 751 pass / 501 fail / 94 not executed — 14 346 former rows, not today's summary and not a full inventory |
| B08/F12 | 119 classes without an explicit route are an inherited inventory finding | Retake the exact list on the final build, assign each class; no new discovery was run here |
| B09 | The collapse of absent/empty/all-missing solution is freshly checked | Explicit synthetic fallback; a corrupted real solution does not widen the search |
| B10/F09 | The provenance of the actually issued answer stays open under the former contract | Receipt of the ordinary issuing path, authenticity and idempotency |
| B11/F08 | The active revision and the membership of body/weights stay open | One atomic active revision; preservation of history and roundtrip |
| B12 | The former limit empty/zero neighbour is not closed; the confidence witness of another flow is freshly confirmed separately | First the narrow same-flow witness; then separate empty/zero and active-revision controls |
| B13/F02 | Guards of the new planner exist; the matched ordinary share and the upper bound of density are not proven | A paired ordinary measurement with the actual route and an honest denominator |
| B14/F05 | The fresh source counterexample of P50 is reproduced | Mandatory guards govern validity and the non-zero exit |
| B15/F07 | The exposure of P49 and the origin of the only gain are clarified | Three exposure groups, separate wording for local assimilation and for transfer |
| B16/F13 | The full price of P58 and P52 is clarified from the sources and helpers | Price of the whole selector, setup and controls before the run, actual counters after it |

The later f95 changed only two C# ownership files and their artifacts; the sources of the other product and experimental conclusions did not change according to compare. Inherited rows are not counted as new findings or freshly executed tests. The narrow former acceptance of FIX-P56 whole-word and its roundtrip is not revoked by this audit; its writer is considered separately. The already corrected non-finite guards P48/P49, the ceiling helper P58, the body FlowRef filter and the narrow Wiki transfers do not go back to the status «missing».

## 6. Which current cards were strengthened

| Document | The error the addition protects against | Checkable requirement |
|---|---|---|
| [03-test-and-execution-contract.md](../../../03-test-and-execution-contract.md) | Published protection taken for ownership; the inner report for the terminal; a solution error for permission to traverse | Owner before setup, loser Train=0, native cases for bypassing writers, external IDs/exit, a separate synthetic fallback |
| [90-review-and-publication.md](../../../90-review-and-publication.md) | A review extends the acceptance of a neighbouring component to the whole path | Coverage of the concrete ordinary entry, raw provenance, distinguishing negative and lawful positive controls |
| [109-p53-p55-transfer-plan-2026-10-30.md](../../../109-p53-p55-transfer-plan-2026-10-30.md) | An old remark was repeated after the correction; the helper budget was presented as a whole-path gain | Keep A07, name the current algorithm, after-load of new cases, matched route/windows, real density and memory size |
| [48-learned-route-body-identity.md](../../../48-learned-route-body-identity.md) | A correct body hides the confidence witness of another flow | Candidate, witness and body of one ordinary answer; FlowRef/PairId/score; reverse order and fresh-load |
| Planning N33 | The main Fact presented as the whole price of the command; pair novelty as input novelty | Selector-wide cost with producer/setup/controls and row-level exposure |
| Planning N60-01 | The corrected example continues to be called an independent EXAM | Corrected-item recall separately from the other literal Source, actual adapter, limit aliases/family and the full budget of the class |

[Changes of N33/N60 and of the planning navigation](https://github.com/lubochka/xiigen-planning/commit/67535cfa3fa1673daf1b92ef6ca8484fb0390c70). In total, six current cards, two former core reports and one former planning navigator were changed. These are nine existing documents, not a claim of an edit of the whole card library. The added materials and the new planning review are listed separately in the publications.

The old bytes of 03/90, of the two former core reports and of three former planning files are kept as a prefix. For 109/48 the addition is located after the heading: removing it exactly restores the original bytes. This audit package did not rewrite the historical raw and production/test code; the new F03 is a separate external commit included in the fresh check. The new Python programs are audit tools inside the documentation package.

## 7. Reproducibility, skills and intermediate saves

Commands for the pinned checkout and free output names:

```bash
python3 codex-product-recheck.py --core /path/to/core-at-f089 --output product-fresh.json
python3 codex-post-admission-experiments.py --core /path/to/core-at-f089 --output experiments-fresh.json
python3 codex-attempt-counterexamples.py --repo-root /path/to/core-at-f089 --output attempts-fresh.json
python3 codex-cross-check.py --core /path/to/core-at-f089 --output cross-fresh.json
```

The four programs given belong to the main f089 slice; the later F03 has its own programs and pins in the corresponding memos. Running the old attempt checker on the changed sink f95 must refuse on the SHA rather than silently confirm the old defect. Each program checks its own source pins and refuses when the output is occupied. The attempt probe first captures the file exclusively: an error after the capture can leave an unfinished file, which is not a JSON result. During the parent check, two erroneous commands with a flat source directory left such empty scratch files; they are not included in the evidence. A repeat with the correct repository layout reproduced the result successfully. This was not corrected by overwriting the old output.

After peer review, the experimental manifest was extended from 29 to 32, and the result was put into a separate v2 JSON. V1 stays the history of the first publication. The product checker additionally rechecks all 7 source and 5 raw blobs before writing, not only before computing. [Intermediate check](codex-verification-stage02.json), [final check](codex-final-verification.json).

The directions named by the user from `docs/skills` were used: architecture and its checking, setting up/checking the plan, prompt authoring, ordinary-path tests, QA, automation and failure analysis, human communication. The sub-reports name the skills read and the limits of the reading. A full rereading of 195 skills, of both multi-thousand-line agent files, of all 131 experiments or of the whole test suite is not claimed. The skills were applied to the checkable contract and an understandable result; no additional rounds of approvals were created instead of work.

Publications were made during the work, as requested:

1. [d68d1587 — the source slice and a fresh check of the accepted admission](https://github.com/lubochka/llm_mvp_core/commit/d68d1587fca114500d0e95aa559b7a8372526b92).
2. [246446cc — the product/experimental package and cards 109/48](https://github.com/lubochka/llm_mvp_core/commit/246446cc57ad3e0975abceeb926336a0f4c1b072).
3. [67535cfa — the cards and a separate planning memo](https://github.com/lubochka/xiigen-planning/commit/67535cfa3fa1673daf1b92ef6ca8484fb0390c70).

Each publication was made with a check of the expected parent and a readback of all files. The final commit adds the present reconciliation, the plan, the attempt evidence, the clarified v2 and the corrections of the old reports. The final SHA is reported after a successful update of the branch; it is not invented inside its own commit.
