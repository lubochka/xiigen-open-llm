# FROZEN-BASE-CHECK-ORDER-CONTROL-01: is the gain in time not explained simply by the order of launch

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ02/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of experiment 61. It **does not change** the card of experiment 60 and does not
relaunch it.

## Why it was needed

Experiment 60 gave a strong result: on the trained start the correction of the bit comparison of the frozen
of the base reduced the time of twenty updates from 203 769 to 154 996 milliseconds, that is, by 23.9 %,
and the processor time by 22.1 %. The training at that coincided byte by byte, so the comparison
is lawful.

This result has exactly one weakness, and I recorded it in the report myself: **one run per arm and
a fixed order — first as it was, then the correction.** One ordered pair does not
prove causality. The gain could partly come from the fact that the second process found
the disk cache of the operating system warmed up: the trained start weighs 47.9 MB and is read from disk
twice per run.

This experiment closes exactly this hole.

## The single factor does not change, the order changes

The factor is the same and the code is the same: the arm A compares the bits of the frozen base element by element, the arm B —
by whole byte ranges. Both models, the trained start, the lessons, the seeds and the settings
coincide with experiment 60.

What changes is **the order of launch**: first the correction, then the original variant.

| Experiment | Order | What this checks |
|---|---|---|
| 60 | A, then B | the size of the gain |
| **61** | **B, then A** | whether the gain is not created by the order |

If the correction is faster **in both orders**, the order as an explanation falls away. If in
the reverse order the gain disappears or changes sign, then in experiment 60 the warmth of the cache
was measured, and its conclusion about time must be downgraded.

## The budget assigned in advance

Ten updates per arm instead of twenty. The reason is named in advance and is not connected with
the result: the trainer saves a full snapshot of the model at each step, 47.9 MB each, and the run
of experiment 60 added 958 MB to the storage. With the expected difference of about 2.4 seconds per update
ten steps are enough for a gap of more than twenty seconds to go far beyond the noise,
and the volume of the storage is halved.

The comparison with experiment 60 is made **per update**, therefore the different number of steps does not
hinder the comparison.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ02` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ02/Run.ps1` |
| Result | `FBQ02/results-NN` — the entry itself chooses the first free number |
| Trained start | the same package as in experiment 60, checked by the fingerprint |

The host of experiment 60 and the sources of the host of experiment 04 **are only read**. The product code does not change.

## What counts as the result

1. **Time and processor time per update** in each arm in the reverse order.
2. **Comparison with experiment 60**: whether the sign and the order of magnitude of the gain were kept.
3. **Whether the arms coincided byte by byte** in the training — otherwise the comparison of the price is again invalid.
4. **Whether the trained start was confirmed** — the same 33 characters of 33 on both lessons.

A negative outcome is a full-fledged and important result: it will downgrade the conclusion of experiment 60 from "the correction
saves a quarter of the time" to "a difference was observed that is explainable by the order".

## Limits declared in advance

Two orders are still two points, and not statistics. The experiment answers the question "is the gain not created
by the order", and not "what is the exact size of the gain". The machine is not isolated: other
load on it may influence the time, and this is not controlled. What is measured is the price of one check
inside a training step, and not of the whole training. A transfer to the product is decided by Luba.

