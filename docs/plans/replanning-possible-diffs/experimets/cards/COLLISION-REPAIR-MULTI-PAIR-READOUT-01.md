# COLLISION-REPAIR-MULTI-PAIR-READOUT-01 — a yardstick over five held-out pairs instead of one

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG64/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. The card is written **before** any run and does not change after the run.
This is a direct execution of the question that was named by
[the experiment 139](../../../../experiments-v2/RP01-MICRO/CDG63/results-01/report.md) itself.

## What is known and what remained unclear

The experiment 139 closed the question about the yardstick over time and found the cause of its unfitness:

- one stopping point gives a spread of **0.249369** at the grain size five and **0.555212** at
  the grain size twenty, whereas the value to be distinguished is **0.0216**;
- averaging over forty lessons lowers the spread, but leaves **0.254377** at the grain size
  twenty; a window of one hundred and twenty lessons leaves **0.104047**;
- the increments of the three held-out rows over one lesson are **almost not linked with each other** — in absolute value not
  more than 0.108;
- a step of about **0.015** per lesson does not depend on the type of the lesson.

Hence the conclusion of the experiment 139: **one held-out pair gives not a measure of the ability, but one realization
of the wandering.** Therefore averaging over time inside one pair helps only partly — the
wandering has no return to the mean inside the window.

A direct consequence, which is what is checked here: if the wanderings of **different pairs** are not linked with
each other, then the mean over several pairs dampens the wandering, and averaging over time does not. As long as this is
not checked, the thread has no fit yardstick, and all comparative experiments are meaningless.

## The single studied factor

**The number of held-out pairs by which one and the same ability is measured: five instead of one.**

The checked ability is the sign rule: return −1 for a negative value and +1 otherwise.
Five pairs set one and the same rule with different names and different names of the variable:

| Pair | Prompt | Right answer | Wrong answer |
|---|---|---|---|
| 1 | `// file: Sign.cs` | `x<0?-1:1` | `x<0?1:-1` |
| 2 | `// file: Signum.cs` | `v<0?-1:1` | `v<0?1:-1` |
| 3 | `// file: Direction.cs` | `d<0?-1:1` | `d<0?1:-1` |
| 4 | `// file: Polarity.cs` | `p<0?-1:1` | `p<0?1:-1` |
| 5 | `// file: SignOf.cs` | `n<0?-1:1` | `n<0?1:-1` |

The first pair is exactly the one by which the thread measured until now. It must reproduce the former
reading exactly, otherwise the new harness is assembled wrongly.

**Everything else repeats the experiment 139 character for character:** the same two grain sizes of the block (five and twenty),
the same stretch of 240 lessons, the same interval of 23 lessons, the same arms of 410 lessons. The new
measurements are **only reading**: they do not change the weights and do not take part in training.

## The built-in checks declared in advance

1. **The lessons 1–410 of the arm "by five"** must coincide bit by bit with the arm of the same name of the experiment 139 by
   all fourteen former values: **5740 reconciled values**. This is the biggest check
   of the thread, and it proves that the added readings **did not disturb training**.
2. **Lessons 1–410 of the arm "by twenty"** — the same: **5740 values**.
3. **The first of the five pairs must coincide with the former reading** `heldoutMarginTwo` at each
   lesson of both arms: **820 values**. This is a check of the new harness itself: if it is assembled
   correctly, the old reading is reproduced exactly.
4. **The composition of the stretch** is the former one: 240 lessons of the stretch each, 120 repair lessons and 120 lessons of other rows each, blocks of
   five and of twenty, the end of the stretch is a repair one, in total 410 lessons.

The check 1 is more important than the others by meaning: if it does not agree, then the measurement disturbs
training, and this by itself is a big finding that changes the trust in all former runs of the thread.

## The yardsticks declared in advance

1. **The spread of each of the five pairs separately** at the stopping points 290…410, in each arm.
2. **The spread of the mean over the five pairs** at the same points, in each arm.
3. **The ratio of the second to the median of the first** — how many times averaging over pairs lowers
   the spread.
4. **The link of the increments of the five pairs with each other** over one lesson: the median of the pairwise links in absolute value.
5. **A comparison with averaging over time:** the spread of the mean over five pairs against the spread
   of the mean over forty lessons of one pair (0.067594 and 0.254377 from the experiment 139).
6. **The fitness of the yardstick:** whether the spread of the mean over pairs turned out smaller than the value 0.0216 that
   the thread must distinguish.
7. **The full expense** as three separate numbers: the lessons of acquisition, the lessons of the arms, the steps of preference
   training; plus the measurement passes and the time.

## The main prediction

**The wanderings of different pairs are not linked, therefore the mean over five pairs dampens the spread noticeably more strongly
than averaging over time.**

The checked parts:

1. **Wandering is inherent in any pair, and not only in the former one:** no fewer than three pairs of five have
   a spread over the stopping points of not less than **0.10** in at least one arm.
2. **Averaging over pairs works:** the spread of the mean over five pairs is **less than half** of the median
   of the spreads of separate pairs, in both arms.
3. **The cause is confirmed:** the median of the pairwise links of the increments of the five pairs in absolute value is **not more than
   0,3**.

The basis. The experiment 139 measured the links of the increments of three **different** rows and got in absolute value not more than
0.108. Five pairs of one and the same ability are an intermediate case: they are closer to each other by
meaning than three different rows, therefore the link may turn out higher. The threshold 0.3 is chosen as
the middle between the observed 0.108 and the level 0.5, above which averaging over pairs will stop
helping.

A warning about the strength of the basis: the thread has not measured the link between pairs of **one** row even once.
If the five pairs turn out strongly linked, the second part will not come true, and then averaging over pairs
will not give a fit yardstick either. This is the most probable cause of the failure of the prediction, and it is written
here in advance. The score of the thread by the main predictions is **three hits of nine**.

## The rival predictions

1. **The pairs move together.** The median of the pairwise links is more than 0.5. Then the wandering is a property
   of the state of the model, and not of a separate pair, averaging over pairs will not help, and the thread must look for
   a yardstick otherwise: for example, by the agreement of several states or by the share of correct tokens instead of
   the advantage.
2. **Averaging helps, but there is still no yardstick.** The spread of the mean over five pairs is less than
   half of the median, but more than 0.0216. Then the direction is right, but five pairs are too few, and the next
   step is to count how many pairs are needed.
3. **The former pair is atypical.** The spread of the first pair differs from the median of the others by more than
   twice. Then part of the former conclusions of the thread could suffer not from wandering in general, but from
   an unlucky choice of exactly this pair.
4. **The instrument is broken or the measurement disturbs training.** The check 1 or 3 gives a divergence, or
   the composition of the stretch is not the right one, or the reading goes beyond −0.80…+0.80.

## The honest score of the former predictions of this thread

Experiment 131 — zero of five. Experiments 132, 134, 135, 136 — refuted. Experiment 133 — came true, but
the cause was found by reading the code before the run. Experiment 137 — refuted by the rule of the card. Experiments 138
and 139 — came true fully. Result: **three hits of nine**.

Separately: the experiment 139 showed that the comparative conclusions of the experiments 134–138 are **not supported**
by measurement. This experiment is an attempt to return to the thread the possibility to compare anything at all.

## What counts as the result

- **Averaging over pairs gives a fit yardstick** — the thread gets an instrument, and all comparisons cancelled by the experiment
  139 can be recounted.
- **Helps, but too little** — the direction is right, we count the needed number of pairs.
- **The pairs move together** — the direction is wrong, and this is valuable: it saves the thread further attempts
  to average.
- **The measurement disturbs training** — the heaviest finding: all runs of the thread are in doubt.

## The limitations declared in advance

1. **Five pairs are five pairs.** How many pairs are needed for a fit yardstick, this experiment does not determine,
   unless five turn out to be not enough.
2. **One ability is checked** — the sign rule. The conclusion is not transferred to the neighbouring and the third row
   without a check.
3. **The five pairs are written by me and differ only by names.** They do not cover other ways
   to set the same rule: another type of value, another syntax, another form of the prompt.
4. **The stopping points 290…410**, as in the experiment 139; the earlier part of the stretch is not analysed.
5. **Two grain sizes: five and twenty.**
6. **One length of the interval, 23.**
7. **One learning rate is checked**, the full one.
8. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
9. All readings are taken with a forced feeding of the right prefix; free generation
   is not measured.
10. This is a diagnostic instrument. The product code does not change, the cards and results of other
    experiments do not change; the file of the source data of the experiment does not change — the new pairs live in the
    instrument itself, like the former distant row.

## The budget of expense declared in advance

The arms are the same as in the experiment 139: 410 lessons each, 820 training updates. The measurement passes
will become approximately twice as many — about 13 200 against 6614, because at each lesson
eight readings are added. The experiment 139 took 48 minutes 41 seconds.

Since only part of the work doubles, and a recount by volume let me down twice, the band is taken
wide: **60–110 minutes**. A sign of malfunction is declared to be an excess above 220 minutes.

