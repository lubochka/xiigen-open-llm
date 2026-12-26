# FROZEN-BASE-CHECK-QUALIFIED-01: how much the check of the frozen base costs if training really goes on

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed STATE/LEARN boundary:** Check the full typed learned payload and the applicable RNG/tokenizer/index/maps, the state directly after the intervention and a separate fresh-load only through the assigned API. The positive old answer is kept; an external mutation/a foreign identity must be detected. Count/hash by themselves do not prove a restoration. Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN full-catalogue-learning-2026-10-27 -->
> **A full training cycle is mandatory (27.10.2026).** The name diagnostic/reader/qualification does not free a new program from the assigned real training. Use the concrete learner, data, start and budget of this card; a trained checkpoint is a start, not a replacement of the training section. Zero for a control arm or a reader is admissible after a common Train; a whole program at zero is not accepted. Before/after and a non-zero acquired/kept skill are mandatory, the state/counters and an independent answer do not substitute for each other. A historical readback is not launched as a new experiment; its separate training repeat is given in the passport. The full catalogue and the addressed exceptions: [37](../37-full-catalogue-learning-coverage.md), the rule: [30](../30-failure-recovery-and-learning-validity.md).

> **Executor:** the model of the current session, a Russian report, the exact H/R/entry from the card and skills/launch-wait from [31](../31-tool-discovery-and-wait.md). After launch wait for the terminal of the same handle in the current turn, without duplicates and a polling service. STOP/NEXT from Luba are immediate: do not continue the previous experiment with a report or cleanup. This is a documentary contract; runtime is not allowed now.
<!-- END full-catalogue-learning-2026-10-27 -->
<!-- BEGIN result-navigation-2026-10-27 -->
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of experiment 60. It **does not change** the cards of experiments 04, 05, 06 and 07 and
does not relaunch them.

## Why it was needed

Today the panel over the saved states proved something unpleasant: in experiments 04, 05, 06 and 07
there was no training at all — zero right characters of the answer in all nine states, the average rank
of the right character around the three-hundredth place. Their resource numbers are correct as a measurement of cost, but
they have no right to be called "the same learning work, but cheaper": there was no learning work.

The panel by itself did not contain a correction step — it only measured. This experiment
does exactly that: it takes the same resource factor and measures it **where training really
goes on**.

The analysis of all fifty-six experiments also named a fallback path for such a case: a new check
of two arms on an already ready trained start, and even assigned the source of the state.

## The single factor

The factor of experiment 04 is taken — **how the bits of the frozen base are compared** inside the check
of admissibility of the preference trainer. The check is performed at each step and changes nothing;
it only makes sure that the frozen part of the model stayed the same.

- **The arm A — as it was.** An element-by-element comparison: each number is turned into bits
  separately, then the two sequences are compared element by element.
- **The arm B — the correction.** The very same bits are compared by whole byte ranges. For
  an array whose length in bytes does not fit into an integer, the original path stays, so that
  big arrays are not lost.

Exactly the same bits are compared, including the signed zero and the payload of NaNs. So
the result of training must coincide **byte by byte**, and only the price must differ. If
the results diverge, the conclusion about the cost is invalid, and this must be said directly.

## What is added compared with experiment 04

Exactly one thing: **the start is taken trained, and not clean**. The package of the common
trained state `h512-dt-segmented/v1` assigned by the analysis is declared ready, qualified and
containing mastered lessons at the thousandth step of the optimizer. Before the measurement this is checked
by the panel: if on the trained start the right characters of the answer are zero, the experiment honestly reports that
the start was not confirmed, and the conclusion about "the same learning work" is again not declared.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ01` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ01/Run.ps1` |
| Result | `FBQ01/results-NN` — the entry itself chooses the first free number |
| Trained start | `experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-segmented/v1/S0.weights.bin` |
| Lessons | `docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01/train.jsonl` |

The sources and both variants of the factor are taken from the host of experiment 04 and **are only read**. The package
of the trained state is opened read-only. The product code does not change.

## Budgets assigned in advance

| What | Value | Why so much |
|---|---:|---|
| Preference updates per arm | 20 | ten passes over two lessons: enough for the difference in allocations to go beyond the noise, and small enough for one short run |
| Forward passes of the panel | 4 per panel | two lessons, the right and the rejected sides |
| Panels | 2 per arm | before and after the measured window |

The numbers are assigned before the run and are not chosen by the result.

## What counts as the result

1. **Whether the trained start was confirmed.** How many right characters of the answer the assigned
   package gives on the same two lessons. Zero means that the conclusion about the cost hangs again, and this
   is written directly.
2. **Whether the arms coincided byte by byte**: the losses of all twenty steps, the final fingerprints of the weights and
   of the optimizer state, all readings of the panels. Without this the difference in price means nothing.
3. **The difference in price**: allocated bytes, time, processor time, garbage collections, memory peak.
4. **The preservation of what was learned** after twenty updates in both arms.

A negative outcome is a full-fledged result: if on the trained start too there is no difference in price
or the arms diverged, this is written directly.

## Limits declared in advance

What is measured is the cost of one check inside a training step, and not of the whole training. Time and the memory
peak are noisy by nature; the main reading is the allocated bytes. Twenty updates are a small
budget: the conclusion concerns the price on this trajectory, and not the quality of training. The package of the trained
state is accepted as given by its passport and is checked by the panel, but is not
trained anew. A transfer to the product is decided by Luba.

