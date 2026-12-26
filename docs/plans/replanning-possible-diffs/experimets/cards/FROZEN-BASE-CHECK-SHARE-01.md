# FROZEN-BASE-CHECK-SHARE-01: what share of the training time the integrity check itself takes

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ03/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of experiment 62. It **does not change** the cards of experiments 04, 60 and 61 and does not
relaunch them.

## Why it was needed

Experiments 60 and 61 established: the correction of the way of comparing the bits of the frozen base saves from
16 to 24 % of the training time. The size turned out unexpectedly large for **one check
inside a step**, and from it follows a natural question that no one has answered so far:

**how much of the training time goes to this check itself as a whole?**

The check is performed at each step and changes nothing. It makes sure that the composition of the adapters
is not substituted, that exactly what should be is marked trainable, that the reference has not become trainable, that
its fingerprint has not changed, and that all 39 arrays of the frozen base coincide bit by bit with
the reference. The two heaviest parts — **the full hashing of the reference** and **the full bitwise
comparison of the base** — go over almost the whole model of 47.9 MB, and both are performed at each step.

Without this number one cannot discuss either the frequency of the check or its design. With it one can.

## The single factor

- **The arm A — the check as it is now**, already in the corrected form from experiments 60 and 61, that is,
  a comparison by byte ranges. This is an honest reference point: one must compare with the best of
  what there is, and not with the worst.
- **The arm B — the check is switched off entirely.** The check method returns control immediately, without
  performing a single comparison.

This is **a measurement switch-off, and not a proposal to remove the check.** The check is an insurance against
a substitution of the state; the decision about its fate is made by Luba, and this experiment only gives her a number. Not a single
product file changes: both variants lie as own copies inside the host of the experiment.

The check changes nothing, therefore the training in both arms must coincide **byte by byte**.
If it diverges, then the check had a side effect, and this will be a far more important
finding than the share of time.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ03` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ03/Run.ps1` |
| Result | `FBQ03/results-NN` — the entry itself chooses the first free number |
| Sources of the factor | `FBQ03/src/A/DpoTrainer.cs` and `FBQ03/src/B/DpoTrainer.cs` are own copies of the host |
| Trained start | the same package as in experiments 60 and 61, checked by the fingerprint |

The hosts of experiments 04, 60 and 61 **are only read**. The product code does not change.

## Budget and order assigned in advance

Ten updates per arm, as in experiment 61. The order of launch — **first the arm without the check,
then the arm with the check**, that is, unfavourable for the expected gain: from experiment 61 it is known
that the second process gets a warmed cache as a gift, and let this gift go to the
side that must be slower. This way the measured share will be a lower estimate, and not
an inflated one.

## What counts as the result

1. **The share of the check in the time of an update**: how many times faster the step goes without it.
2. **Whether the arms coincided byte by byte** in the training — otherwise the conclusion is invalid, and the divergence itself
   becomes the main finding.
3. **Whether the trained start was confirmed** — the same 33 characters of 33 on both lessons.
4. **Allocated bytes and the memory peak** — next to it, with the correction of experiment 61: the peak follows the position in
   the queue, and not the arm, and by itself is not a conclusion.

A negative outcome is a full-fledged result: if without the check the time hardly changes,
then the gain of experiments 60 and 61 came from something else inside it, and this will have to be looked for
separately.

## Limits declared in advance

One run per arm; from experiment 61 it is known that one ordered pair gives an estimate, and not
the exact size, therefore the order is chosen unfavourable for the gain. The machine is not isolated.
The share on this model and this budget is measured; on a model of another size the share will be different,
because the check goes over the whole base, while training touches only the adapters. The switch-off
of the check is a measurement device inside the copy of the experiment; the question of the fate of the check in the product is decided by
Luba.

