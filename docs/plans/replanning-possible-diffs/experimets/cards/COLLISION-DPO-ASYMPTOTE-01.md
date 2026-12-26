# COLLISION-DPO-ASYMPTOTE-01 — is it true that preference steps fade out and do not bring to the former level

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**The addressed boundary LEARN/METRIC:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the right answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately. Distinguish the scale, the denominator, the trajectory mean, last-pre-update and the final checkpoint; unknown is not 0. The negative witness is an identical outcome at gained/lost or a substitution of the final by the average; the positive one — the same raw give the right row-by-row output. A recount of the kept raw is a separate check of the meter with Train0; it does NOT replace the mandatory updates/training cycle of this card. Do not add new unassigned auxiliary training; a source proof, a scientific launch and a formatter check have different statuses.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN full-catalogue-learning-2026-10-27 -->
> **A full training cycle is mandatory (27.10.2026).** In this diagnostic comparison perform the acquisition/continuation, the damaging and the correcting lessons assigned below, and not only recount the metric of the kept curve. Record the initial trained state before the factor and the final state after real updates; before/after are taken from the already assigned panels, without hidden additional calls. Show the correctness and the retention together with the margin, an independent gold and all deteriorations. A new programme with zero Train does not close the card; the old receipts are kept. The exact schedule and budget below are not replaced by another dose. The full catalogue and the boundaries of the check — [37](../37-full-catalogue-learning-coverage.md), the rule — [30](../30-failure-recovery-and-learning-validity.md).

> **Executor:** the model of the current session, a Russian report, the exact H/R/entry from the card and skills/launch-wait from [31](../31-tool-discovery-and-wait.md). After launch wait for the terminal of the same handle in the current turn, without duplicates and a polling service. STOP/NEXT from Luba are immediate: do not continue the previous experiment with a report or cleanup. This is a documentary contract; runtime is not allowed now.
<!-- END full-catalogue-learning-2026-10-27 -->
<!-- BEGIN result-navigation-2026-10-27 -->
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG33/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 107. It **does not change** the cards of the experiments 57–59, 67–106 and
does not relaunch them.

## Where the question came from

The experiment 106 collected three measured points of the pace of preference steps, taken from three different levels
of the advantage:

| The level from which the steps were started | The pace per step | Where from |
|---:|---:|---|
| +0.0003 | 0.00503 | experiment 104 |
| +0.2473 | 0.003508 | experiment 106 |
| +0.3756 | 0.00287 | experiment 105 |

They lay on the straight line **pace = 0.00503 − 0.00576 × advantage** almost perfectly: a line through the two
extreme ones predicts for the middle point 0.003607 at the fact 0.003508, a divergence of three
percent.

And from this straight line I drew a conclusion that I **did not measure**:

> the pace turns into zero at an advantage around **+0.87**. That is, preference steps alone
> will not bring the model to the former ceiling +0.9558 — they will asymptotically run into approximately
> +0.87. This is a recount by three points, and not a measurement, and it must be checked by a separate experiment.

This experiment checks. The conclusion is important for the product: if it is right, the repair by preference steps
has a ceiling, and the last section to the former level will have to be closed by something else. If
it is wrong — the steps bring to the end, simply slowly, and no special mechanism is needed.

The thread has already twice checked my own unchecked numbers in this way: the experiment 99 checked
the estimate "420 lessons" from the experiment 98 and confirmed it, the experiment 102 checked the table of thresholds from the experiment
100 and refuted it. This is the third such case.

## The single factor — the length of the chain of preference steps

The rate of the lessons is `3e-3`, the rate of the preference steps is the card's `1e-5`. Both arms get
**one and the same**: a diluted spoiling (eighty lessons of correction, ten spoiled
lessons every other one, lessons 81–100) and twenty lessons of repetition. Further only the number
of preference steps differs.

| Arm | Preference steps after twenty lessons | Repair applications in total |
|---|---:|---:|
| **A** | **40** — the bundle of the experiment 105 and the arm of the late transition of the experiment 106 | 60 |
| **B** | **150** | 170 |

The arm A serves as a built-in check: it must coincide with the arm "late transition" of the experiment
106 in full. The first forty steps of the arm B must coincide with the arm A — this is the second check,
obtained for free.

One hundred and fifty steps are chosen because exactly at this length the two hypotheses diverge
confidently: the straight line gives +0.7124, a constant pace +0.8213, a gap of 0.11 — three times bigger than any
error observed in the thread.

## What counts as the result

1. **The advantage of the affected row after each of the one hundred and fifty steps.** This is the curve by which
   it is visible whether the pace fades out or not.
2. **The pace of the last ten steps.** The straight line predicts 0.00093 per step, a constant pace —
   0.00220. This is the cleanest distinction.
3. **The advantage at the steps 40, 80, 120 and 150** against the predictions of the straight line: +0.5701, +0.6325,
   +0,6820, +0,7124.
4. **The right characters of the answer over the whole length.** The experiments 104–106 did not find a single fall
   at steps from a full answer; on a long chain this is checked for the first time.
5. **The loss on the right text** along the long chain — a check that it does not start to grow, as it
   did at the long repair by lessons in the experiment 103.
6. **Built-in check number one**: all one hundred and twenty lessons and all forty steps of the arm A
   must coincide with the arm "late transition" of the experiment 106 byte by byte.
7. **Built-in check number two**: the first one hundred and twenty lessons and the first forty steps of the arm B
   must coincide with the arm A byte by byte.

## The prediction declared in advance

**The main one.** I expect that the straight line will be confirmed: the advantage after one hundred and fifty steps will turn out in
the band **+0.66…+0.76**, and the pace of the last ten — **below 0.0013 per step**.

The basis: three measured points lie on a straight line with a divergence of three percent, and I have no
reason to expect that beyond the measured range it will break. The band is taken wider
than the point prediction +0.7124, because an extrapolation four times farther than the measured is
always a risk.

**Second.** I expect that the answer will stay full, 22 of 23, at all one hundred and fifty steps.

**Third.** I expect that the loss on the right text **will not start to grow**, unlike the long
repair by lessons: a preference step does not present the right text and must not displace it.

If the advantage exceeds **+0.80** or the pace of the last ten stays above **0.0018**, the straight line
is refuted, the conclusion about the asymptote +0.87 from the report of the experiment 106 must be removed, and I will mark it.

If the advantage turns out **below +0.66**, the pace fades out even faster than the straight line, and the asymptote lies below
+0.87 — then the ceiling of the repair by steps is even closer, and this is also important.

## Limits declared in advance

One run per arm. One hundred and fifty steps are one horizon; "fades out at one hundred and fifty" does not
prove the behaviour at a thousand. The straight line is built by three points in the range of the advantage from 0.0003
to 0.3756, and is checked in the range from 0.49 to about 0.7 — this is an extrapolation, and
a confirmation will only mean that it works there too. The asymptote +0.87 is not directly
measured by this experiment: to approach it, thousands of steps are needed. The run is long, of the order of an hour, and this is
the only experiment of the thread of such a duration. The speed of the preference steps stays the card
`1e-5`. One affected row, `Abs`; one rate of the lessons, `3e-3`. Experiments 87 and 97–99 showed
the binding of the numbers to the row and to the rate. The right characters of the answer are counted at a prompted
continuation. The acquisition is common and goes at `3e-3`. The model and the lessons are inherited from experiments 57,
69, 73 and 88. A transfer to the product is decided by Luba.

