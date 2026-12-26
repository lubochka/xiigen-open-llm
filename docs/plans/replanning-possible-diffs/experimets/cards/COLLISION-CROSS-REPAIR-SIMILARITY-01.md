# COLLISION-CROSS-REPAIR-SIMILARITY-01 — does it depend on similarity that an abandoned row repairs itself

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG36/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 110. It **does not change** the cards of the experiments 57–59, 67–109 and
does not relaunch them.

## Where the question came from

The experiment 109 found something unexpected and itself named what it does not know. When two rows are damaged and the whole
repair is given to one, the second — the abandoned one — **did not fall, but rose by +0.0543 by itself**, from
−0.039535 to +0.014810. This is the opposite of the experiment 100, where the repair of the affected row knocked the intact
neighbours down.

The report of the experiment 109 recorded the explanation as a guess and at once marked it with a boundary:

> It seems that the repair of one document partly repairs a related damaged one. These two
> rows in the set are marked as "the same rule, another name" [...] This was not measured directly:
> the experiment did not compare the transfer to a similar and to a dissimilar row, and I do not claim this.

This experiment compares. The set has exactly what is needed: the third row is marked as
**an unrelated control** (`unrelated-sign-control`). `Abs` and `Magnitude` compute the absolute value and
differ only by the name of the variable and the name of the function; `Sign` computes the sign — another
rule, another answer, another length.

For the product the difference is big. If the transfer goes only between similar documents, then at
a contamination one must repair one of each group of similar ones. If the transfer is general, then one can repair
any one and expect that the others will catch up.

## The single factor — which second row is damaged

The speed of the lessons `3e-3`. The arrangement exactly as in the experiment 109: eighty lessons of correction
of the first row, then a window of spoiling at the lessons 81–140, where every second lesson is spoiled and
the spoiled lessons go in turn to two rows — ten to each. Then **all sixty
lessons of repair go to the first row**, the second is abandoned.

| Arm | Second damaged row | How it is similar to the first |
|---|---|---|
| **A** | **`Magnitude`** — "the same rule, another name" | the same computation, another name |
| **B** | **`Sign`** — an unrelated control | another rule, another answer |

The first damaged row in both arms is `Abs`, and the whole repair in both arms goes
only to it. The arm A is exactly the arm "the whole repair to the first row" of the experiment 109 in full and serves
as a built-in check.

## What counts as the result

1. **The change of the advantage of the abandoned row over sixty lessons of repair** in each arm. For
   the similar row it is measured: +0.054346. For the unrelated one it is measured here.
2. **The depth of the pit of the abandoned row over the window of spoiling** in each arm. The rows start from different
   levels, therefore one must compare not the levels, but the changes.
3. **The advantage of the first row at the end.** It must be close in both arms: its repair is
   identical. A divergence will show how much the spoiling of another row interferes with its own
   repair.
4. **The right characters of the answer of the first row.** In the experiment 109 they did not recover over
   sixty lessons; whether this repeats at another neighbouring spoiling.
5. **Built-in check number one**: all two hundred lessons of the arm A must coincide with the arm
   "the whole repair to the first row" of the experiment 109 byte by byte.
6. **Built-in check number two**: the first eighty lessons of arms A and B must coincide
   with each other byte by byte — before the start of the window the second row does not take part in training.

## The prediction declared in advance

**The main one.** I expect that the similarity decides: the unrelated row **will not rise**. Concretely: its
change over sixty lessons of repair will turn out in the band **from −0.05 to +0.02**, against
+0.0543 for the similar one.

The basis: the right text of `Abs` and the right text of `Magnitude` coincide almost character by character
and differ only by the names; training one of them pulls up the probability of the other.
The right text of `Sign` does not intersect with them, and there is nothing to pull it. In addition the experiment 100
measured that the repair of one row knocks unrelated neighbours **down** — here this knocking down must
partly compensate the damage, but not outweigh it.

**Second.** I expect that the first row will finish close in both arms: the divergence **less
than 0.05**, because its repair is one and the same.

**Third.** I expect that the answer of the first row again will not recover over sixty lessons and
will stay 21 of 23 in both arms.

If the unrelated row **rises in the same way** as the similar one, the explanation through similarity
is refuted: the repair of any row repairs any damaged one, and this is a much stronger and
more useful rule. If the unrelated one **falls noticeably** — more than by 0.05, — then
the similarity not only helps, but protects against the knocking down that otherwise happens.

## Limits declared in advance

One run per arm. Two pairs of rows are compared, and not similarity in general; there are no intermediate
degrees of similarity in the set. The rows start from different levels of the advantage, therefore one must compare
the changes, and not the levels, and the report must observe this. The damage of the second row in the two
arms is numerically not identical: the dose of lessons is the same, but the rows are different, and the pits will be of different
depth — this is a consequence of the studied factor, and not a hindrance, but it means that the comparison goes
by the direction and the order of magnitude, and not by an exact number. The right characters of the answer the node
records only for the first row. One speed of the lessons, `3e-3`; preference steps are not
used. Experiments 87 and 97–99 showed that the numbers are tied to the row and to the rate. The acquisition
is common and goes at `3e-3`. The model and the lessons are inherited from experiments 57, 69, 73 and 88. A transfer to
the product is decided by Luba.

