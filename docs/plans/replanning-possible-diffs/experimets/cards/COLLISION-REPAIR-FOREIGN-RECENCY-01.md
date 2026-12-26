# COLLISION-REPAIR-FOREIGN-RECENCY-01 — does it matter that the foreign lessons stand right before the breakage, or is it enough that they existed at all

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG46/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. A new card of the experiment 120. It **does not change** the cards of the experiments 57–59, 67–119 and
does not relaunch them.

## Where the question comes from

The experiment 119 closed its question and right away opened the next one, recorded in its report as item 3
of the conclusion. It proved that the transfer of the repair to the damaged neighbour is cut not by the price of foreign
training: the cheap one hundred lessons of the foreign row left the model whole and collapsed
the transfer to +0.002593 anyway.

| Model | Before the repair | Own lessons | Foreign lessons | Where the foreign lessons stand | The rise of the neighbour |
|---|---:|---:|---|---|---:|
| Short window, experiment 116 | 140 | 95 | 0 | — | +0.113648 |
| Long window, experiment 117 | 240 | 120 | 0 | — | +0.172254 |
| One hundred lessons for its own row, experiments 117 and 118 | 240 | 195 | 0 | — | +0.158957 |
| One hundred expensive foreign lessons, experiments 118 and 119 | 240 | 95 | 100 | **right before the window** | +0.028757 |
| One hundred cheap foreign lessons, experiment 119 | 240 | 95 | 100 | **right before the window** | +0.002593 |

What both weak models have in common is not only that the foreign lessons existed, but also that they were
**the last** before the breakage. In all three strong models the last thing the model learned
before the window was the right text of its own repairing row.

The question: **does it matter that the foreign lessons stand immediately before the breakage, or is it enough
that they existed at all somewhere earlier.**

## The single factor — the order of the two pre-window blocks

Both arms get exactly 300 lessons and exactly the same composition: 80 lessons of the right text
of the repairing row, 100 lessons of the right text of the foreign distant row, a window of breakage of 60
lessons, 60 lessons of repair of the repairing row. Only **the order of the two pre-window
blocks** differs.

| Arm | Lessons 1–100 | Lessons 101–180 | What the model learned last before the window | Total |
|---|---|---|---|---:|
| **A, foreign lessons last** | 80 of its own row, then the start of the foreign ones | the foreign row | **the foreign row** | 300 |
| **B, own row last** | **100 of the foreign row** | **80 of its own row** | **its own row** | 300 |

More precisely: in the arm A the first 80 lessons go to its own row and the next 100 to the foreign one; in the arm B
the first 100 go to the foreign row and the next 80 to its own. The number of lessons of each row,
the window, the dose of spoiling and the repair coincide fully in the arms.

The arm A is exactly the arm "expensive foreign lessons" of the experiment 119 in full; it serves as a built-in
check.

## The main yardstick is declared in advance

The main yardstick is **the absolute rise of the damaged row `Sign` over sixty lessons
of repair in the arm B**, for the same reason as in the experiments 118 and 119: the share of the pit won back
is counted from the pre-window level, and the single factor moves the pre-window level directly.
The share is given next to it as the second yardstick and only where the pit is positive.

## What counts as the result

1. **The composition of both arms by the labels of the lessons** — the first check, before any conclusions: in both
   arms 80 lessons `corrected` and 100 lessons `pre-far` before the window, in the window 15 spoiled and
   15 correcting for each of the two rows, 60 lessons of repair; only the order
   of the pre-window blocks differs, and there is not a single lesson of the filler `filler-far`.
2. **The absolute rise of the row `Sign` over sixty lessons of repair in the arm B** — the main
   yardstick. A comparison with five known values: +0.002593 and +0.028757 (foreign lessons
   last), +0.158957, +0.172254 and +0.113648 (there were no foreign lessons).
3. **The state of the model at the lesson 100 in the arm B** — how much the one hundred foreign lessons, given right
   after the acquisition, destroy the repairing row and its answer.
4. **The state of the model at the lesson 180 in the arm B** — how much 80 lessons of its own row repair
   it back right before the window.
5. **The pit and the level at the exit from the window, lessons 180 and 240.**
6. **The worst and the final number of right characters of the answer of the repairing row over each arm.**
7. **The repair of the repairing row itself** — the increment and the final level over sixty lessons
   of repair in both arms; on five models this already turned out almost constant
   (+0.42…+0.52), and the check is repeated for the sixth time.
8. **Built-in check**: all 300 lessons of the arm A must coincide with the arm "expensive foreign
   lessons" of the experiment 119 byte by byte.

## The prediction declared in advance

**The yardstick is named first: the absolute rise of the row `Sign` over sixty lessons of repair in
the arm B.**

**The main one.** I expect that the arm B will raise the damaged row by **+0.11…+0.17**, that is,
it will return to the band of the models without foreign lessons. In other words, I expect that what decides is **the freshness**
of the last practice: the model that repairs well is the one that right before the breakage learned the very
row with whose text one repairs afterwards. The basis: in all three strong models the last
pre-window lesson was the right text of the repairing row, and in both weak ones — a foreign text;
these two groups do not differ in anything else.

**I write down the rival prediction right here, so that it cannot be added later.**
If what decides is the very fact that the foreign lessons existed somewhere in the past, the rise in the arm B
will stay below **+0.06**, next to the arm A.

**Second.** I expect that at the lesson 100 in the arm B the repairing row `Abs` will be **not higher than +0.30**, and
its answer will be **no more than 16 right characters of 23**. The basis: the same one hundred foreign lessons in
the experiment 119 dropped `Abs` from +0.955779 to +0.161631 and the answer to 10 characters, and they started from
a more trained model.

**Third.** I expect that at the lesson 180 in the arm B the repairing row will return to **+0.85 and higher**, and
the answer — to **22 characters of 23**. The basis: exactly such 80 lessons of its own row from the acquired
state gave +0.955779; here they start from a destroyed state, therefore I expect slightly
lower.

**Fourth.** I expect that the pit in the arm B will come out positive, in the band **+0.14…+0.20**, and
the level at the exit from the window, lesson 240, will lie around **−0.04**. The basis: four measured
windows of length sixty ended at −0.044101, −0.044462, −0.006783 and +0.009593, and the two
last are the models that entered the window right after the foreign lessons.

**Fifth.** I expect that the repair of the repairing row itself in both arms will again turn out almost
identical: the increment **+0.40…+0.53**, the final level **+0.40…+0.51**. This prediction
intentionally goes against the main one by the mechanism: the rise of the neighbour I expect to differ several times, and
the mending of the row itself — identical, as on the five former models.

**What this will mean.** If the rise in the arm B lies around +0.13, the conclusion is this: what harms is not
the presence of foreign training in the past, but the fact that the foreign training was **the last**; it is enough
before the correction to let the model repeat the very row with which one repairs. If the rise stays
around +0.03, the conclusion is the reverse: one hundred foreign lessons spoil the transfer regardless of where they
stand, and the repetition of its own row does not cancel them. If the rise lies in between, around +0.07,
both mechanisms work and the order explains only part of the difference.

## Limits declared in advance

One run per arm, there is no statistical error. The permutation of the blocks changes not only
the freshness, but also the state of the model at the entry into each block: in the arm B the foreign lessons go from
the acquired state, and in the arm A — from the state after 80 lessons of its own row, therefore
their price and their trace differ. This experiment does not fully separate the freshness and the state
at the entry into the window; it checks only whether the rise moves together with the order. The foreign row is one
concrete one — the farthest `Negate`. The fourth row in both arms gets lessons and
stops being an untouched control; its own advantage in the arm B will have time to partly
settle over the 80 subsequent lessons of its own row, and this is also a difference from the arm A. The share of the won-back
pit in the arm A is still meaningless (the pit is negative) and is given only for the arm B.
One form of the error is a swap of the branches. The speed of all lessons is one, `3e-3`; preference
steps are not used. Experiments 87 and 97–99 showed that the numbers are tied to the row and to
the speed, therefore the numbers relate to these rows and this speed, and only the sign is transferred.
The node records the right characters of the answer only for the repairing row. The acquisition is common and
goes at `3e-3`. The model and the lessons are inherited from experiments 57, 69, 73 and 88. A transfer to the product
is decided by Luba.

