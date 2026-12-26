# OPTIMIZER-STEP-READ-QUALIFIED-01 — how much memory reading the step number without copying the accumulated estimates saves, if the training is real

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed LEARN boundary:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN full-catalogue-learning-2026-10-27 -->
> **A full training cycle is mandatory (27.10.2026).** The name diagnostic/reader/qualification does not free a new program from the assigned real training. Use the concrete learner, data, start and budget of this card; a trained checkpoint is a start, not a replacement of the training section. Zero for a control arm or a reader is admissible after a common Train; a whole program at zero is not accepted. Before/after and a non-zero acquired/kept skill are mandatory, the state/counters and an independent answer do not substitute for each other. A historical readback is not launched as a new experiment; its separate training repeat is given in the passport. The full catalogue and the addressed exceptions: [37](../37-full-catalogue-learning-coverage.md), the rule: [30](../30-failure-recovery-and-learning-validity.md).

> **Executor:** the model of the current session, a Russian report, the exact H/R/entry from the card and skills/launch-wait from [31](../31-tool-discovery-and-wait.md). After launch wait for the terminal of the same handle in the current turn, without duplicates and a polling service. STOP/NEXT from Luba are immediate: do not continue the previous experiment with a report or cleanup. This is a documentary contract; runtime is not allowed now.
<!-- END full-catalogue-learning-2026-10-27 -->
<!-- BEGIN result-navigation-2026-10-27 -->
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/OPT01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of the experiment 64. It **does not change** the cards of the experiments 06, 60, 61, 62 and
63 and does not relaunch them.

## Why it was needed

Today's panel proved that the resource numbers of experiments 04, 05, 06 and 07 were measured where
there was no training: zero right characters of the answer in all states. For the factor of experiment 04 this
has already been corrected: experiment 60 re-measured it on a trained start. The factor of experiment 06 remains
not re-measured.

Experiment 63 added something important to this: **time cannot be measured on this machine**: over sixteen
minutes it slows down twofold, and the drift is larger than any measured effect. On the other hand, allocated bytes
are a deterministic counter. Over three past experiments one and the same setting gave
1 879 198 594, 1 879 189 403 and 1 879 152 341 bytes per update: a divergence of 0.0025 %.

Therefore this experiment measures exactly what the machine is able to measure, and exactly the factor that
by its nature saves memory, not time.

## The single factor

Inside preference training there is a callback that saves the state of the random number
generator. It needs **only the step number of the optimizer**. For the sake of this number the original code
made a full portable export of the optimizer state, that is, it **copied the arrays**
**of the accumulated estimates** of the first and second moments.

- **Arm A, as it was**: a full portable export for the sake of one number.
- **Arm B, the correction**: reading the verified metadata (format version, step number,
  names, shapes and lengths) **without copying the arrays themselves**. The checks are the same: a full check
  of the recipient plus a comparison of the names, shapes and lengths.

The owner's external calls of the export, the rollback, the publication and the capture of the generator state itself do not
change. For a recipient that is not a low-rank adapter, the behaviour is the same as before.

## What is added compared with experiment 06

Two changes of the method, both named in advance:

1. **The start is a trained one**: the same bundle as in experiments 60–63. Before the measurement this
   is checked by a panel.
2. **The metric is allocated bytes, not time.** Time is recorded, but is not a conclusion:
   experiment 63 showed that it cannot be measured on this machine. Three repeats per setting with
   alternation of the order, so as to name both the size and the spread.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/OPT01` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/OPT01/Run.ps1` |
| Result | `OPT01/results-NN`, inside it one folder per run |
| Trained start | the same package as in experiments 60–63, reconciled by the fingerprint |

The sources and both variants of the factor are taken from the host of experiment 06 and **are only read**. The product
code is not changed.

## Budget and order assigned in advance

Ten updates per run, six runs, three per setting, order `A B B A B A`.
The sums of the positions are 11 against 10, almost even.

## What counts as the result

1. **Allocated bytes per update** in each setting: three values, the median and the spread.
2. **The size may be named only if the ranges of the three repeats do not overlap**: the same
   criterion as in experiment 63, and it will be observed just as strictly.
3. **Whether the training matched byte for byte in all six runs.** Without this the comparison is invalid.
4. **Whether the trained start was confirmed** — the same 33 characters of 33 on both lessons.
5. Time and the memory peak are recorded next to it **as observations, not as a conclusion**: experiment 63 showed
   why.

A negative outcome is a full-fledged result: if the saving turns out to be inside the spread, then
the factor gives no measurable benefit at this volume, and this must be said directly.

## Limits declared in advance

Three repeats are three points. The saving is by its nature proportional to the size of the accumulated estimates,
that is, to the number of trainable parameters; on a model with a different number of adapters the share will be different.
What is measured is one callback inside a training step, not the whole training. The machine is not isolated,
therefore time is not concluded here at all. Luba decides on the transfer into the product.

