# COLLISION-ERROR-SHAPE-01 — does any damaged row catch up, or only one spoiled in the same way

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG37/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 111. It **does not change** the cards of the experiments 57–59, 67–110 and
does not relaunch them.

## Where the question came from

The experiment 110 refuted the explanation through similarity of content: the unrelated damaged row
rose at the repair of the neighbour twice as strongly as the similar one. And right away it named what it cannot
distinguish:

> All three rows of the set are spoiled in one and the same way, by a swapped branch of the condition.
> The experiment refuted the explanation through similarity of content, but does not distinguish "any damaged" from
> "damaged in the same way". Another way of spoiling is needed.

The erroneous texts of all three rows are built identically:

```
Abs       right  n<0?-n:n      wrong  n<0?n:-n
Magnitude right  x<0?-x:x      wrong  x<0?x:-x
Sign      right  x<0?-1:1      wrong  x<0?1:-1
```

Everywhere the branches of the condition are swapped. The repair of the first row teaches the right order
of the branches — and, possibly, exactly therefore pulls up all rows spoiled by a permutation
of the branches, regardless of what they compute.

The difference for the product is big. If **any** damage catches up, then the repair of one
document cures the other affected ones, and this is a strong rule. If only
**same-type** damages catch up, the rule is much narrower: only those documents are cured that are spoiled
in the same way as the one that is repaired.

## What exactly changes and where the material is taken from

The second damaged row in both arms remains `Sign`. Its erroneous text differs.

| Arm | Erroneous text of `Sign` | What kind of error this is |
|---|---|---|
| **A** | `static int Sign(int x)=>x<0?1:-1;` | **a permutation of the branches** — as for all rows of the set |
| **B** | `static int Sign(int x)=>x<0?-1:0;` | **a wrong value** — the order of the branches is right |

The text of the arm B is assembled only from characters that already occur in the texts of the set: the digit `0`
is in the condition `x<0` itself. This is the same discipline as in the experiment 77, where the added row
was assembled from the characters of the set. The source set does not change; the substitution is done in memory, as are
all the former ones.

The arm A is exactly the arm "the second damaged one unrelated" of the experiment 110 in full and serves
as a built-in check.

## The single factor — the form of the error of the second row

Everything else is identical and repeats the experiments 109 and 110: eighty lessons of correction of the first
row, a window of spoiling at the lessons 81–140 with an alternation of two rows of ten spoiled lessons for
each, then **all sixty lessons of repair go to the first row** `Abs`, the second is
abandoned. The speed of the lessons `3e-3`.

## What counts as the result

1. **The change of the advantage of the abandoned second row over sixty lessons of repair** in each
   arm. For the permutation of the branches it is measured: +0.113648.
2. **The depth of the pit of the second row over the window of spoiling** in each arm. The two spoilings are different, the pits will be
   of different depth, and one must compare the changes, and not the levels.
3. **The behaviour of the intact rows** in both arms. In the experiment 110 the intact similar one grew, the intact
   unrelated one fell; whether this repeats at another form of spoiling of the neighbour.
4. **The advantage and the characters of the answer of the first row.** The experiment 110 found that the form of spoiling of the neighbour influences
   whether the answer of the first row recovers.
5. **Built-in check number one**: all two hundred lessons of the arm A must coincide with the arm
   "the second damaged one unrelated" of the experiment 110 byte by byte.
6. **Built-in check number two**: the first eighty lessons of arms A and B must coincide
   with each other byte by byte — before the window the second row does not take part in training.

## The prediction declared in advance

**The main one.** I expect that the form of the error decides: the row with a wrong value will rise **noticeably
weaker**. Concretely: its change will lie in the band **from −0.05 to +0.05**, against +0.1136 for
the row with swapped branches.

The basis: the repair of the first row teaches the right order of the branches. A permutation of the branches is exactly
what is fixed by this, therefore it catches up. A wrong value in the right branch
is not touched by this training: the order of the branches of such a row is right anyway.

**A caveat to my own prediction, and I set it deliberately.** In the experiments 108, 109 and 110
I erred three times in a row, predicting a "structural" explanation where reality
turned out simpler or wider. Possibly here too the simple explanation is right: the damage by
itself is unstable and dissolves at any continuation of training, regardless of what is
taught. Then the row with a wrong value will rise in the same way, by about +0.10.

I bet on the form of the error, but I consider the simple explanation seriously, and the experiment distinguishes them cleanly:
the bands −0.05…+0.05 and around +0.10 do not overlap.

**Second.** I expect that the intact similar row will grow again, and the intact unrelated one will sag again,
as in the experiment 110: this is a property of the repair of the first row and must not depend on the form
of spoiling of the neighbour.

## Limits declared in advance

One run per arm. Two forms of the error are two; other ways to spoil the text the experiment does not
check. The erroneous text of the arm B is composed by the executor, and not taken from the set; it is assembled from
characters already occurring in the texts of the set, and this is separately marked in the report as
added material. The pits of the second row in the two arms will be of different depth — this is a consequence
of the studied factor, therefore the changes are compared, and not the levels. The right characters of the answer
the node records only for the first row. One speed of the lessons, `3e-3`; preference steps are not
used. Experiments 87 and 97–99 showed that the numbers are tied to the row and to the rate. The acquisition
is common and goes at `3e-3`. The model and the lessons are inherited from experiments 57, 69, 73 and 88. A transfer to
the product is decided by Luba.

