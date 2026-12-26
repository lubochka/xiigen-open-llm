# COLLISION-REPAIR-FOREIGN-COST-VS-FACT-01 — what cuts the transfer of the repair: the very fact of foreign training or its price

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG45/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. A new card of the experiment 119. It **does not change** the cards of the experiments 57–59, 67–118 and
does not relaunch them.

## Where the question comes from

The experiment 118 closed its question and right away opened the next one, recorded in its report as item 7.
It proved that the force of the repair is not explained either by the age of the model, counted in lessons, or by the number
of lessons of the repairing row itself: at an equal age and an equal practice of the repairing row the transfer
of the repair to the damaged neighbour differed six times.

| Model | Lessons in total before the repair | Lessons of the right text of the repairing row | The rise of the damaged row over 60 repair lessons |
|---|---:|---:|---:|
| the short window of the experiment 116 | 140 | 95 | +0.113648 |
| the long window of the experiment 117 | 240 | 120 | +0.172254 |
| one hundred extra lessons to its own row, experiment 117 and the arm B of the experiment 118 | 240 | 195 | +0.158957 |
| **one hundred extra lessons to a foreign row, the arm A of the experiment 118** | 240 | 95 | **+0.028757** |

The only thing that distinguishes the last row of the table: right before the window of breakage the model for one hundred
lessons learned a **foreign** row `Negate`. But this "learned a foreign row" means two
things at once, which went together in that run:

* **the fact** — the training was addressed not to the row with which one repairs afterwards;
* **the price** — the model was badly wrong on `Negate`, and the training shifted it very strongly.

The price is measured: at the first of the hundred lessons the loss is 5.4228, by the ninetieth lesson 0.0549, by the one hundred
and eightieth 0.0002; the own advantage of `Negate` went from −0.263070 to +0.665309, that
is, it shifted by 0.928379. The other rows paid for this: the repairing row `Abs` fell from
+0.955779 to +0.161631, its answer crumbled from 22 right characters of 23 to 10 (the worst over
the run — 9), the damaged row `Sign` slid from +0.164419 to −0.026479 even before any
breakage.

The question: **which of the two cuts the transfer of the repair — the very fact of foreign training or its price.**

## The single factor — the speed of the one hundred foreign lessons

Both arms get exactly 300 lessons: 80 lessons of the right text of the repairing row, then 100
lessons of the right text of the foreign row `Negate`, then the same window of breakage of 60 lessons and the
same 60 lessons of repair of the repairing row. The row, the texts, the number of lessons and their place in the stream
coincide fully in the arms. Exactly one thing differs — **the speed of training on these one hundred foreign
lessons**, that is, how strongly the model shifts on them.

| Arm | One hundred foreign lessons | Speed of the foreign lessons | Speed of all other lessons | Total |
|---|---|---:|---:|---:|
| **A, expensive foreign lessons** | 100 lessons of `Negate` | `3e-3` | `3e-3` | 300 |
| **B, cheap foreign lessons** | the same 100 lessons of `Negate` | **`3e-5`** | `3e-3` | 300 |

The speed `3e-5` is chosen as a hundredth of the speed of the thread. The accumulated shift over one hundred such lessons
approximately equals the shift from **one** lesson at the full speed: in the experiment 118 one such lesson
raised `Negate` from −0.263070 to −0.182528 and almost did not touch the repairing row. So the arm B
hears the same one hundred foreign lessons, but almost does not move on them.

The design of the window does not change: the places are scheduled in fours (two places to the first row, two
to the second; the even place of a pair is spoiled, the odd one corrects), the dose of spoiling of the second row is
fifteen lessons. The second row is `Sign`, spoiled by a permutation of the branches.

The arm A is exactly the arm "one hundred extra lessons to a foreign row" of the experiment 118 in full; it serves as
as a built-in check.

## Why the design differs from what I announced in the report of the experiment 118

In the report of the experiment 118 I named another design: to give the one hundred extra lessons to a foreign row **in
which the model is already right**, — the shift then would be small, and the row would stay foreign. I
refused it and I say why. The only such row in the set is `Magnitude`, and it
is described in the set itself as "the same rule, another name": this is almost the same row as the
repairing `Abs`, only renamed. Training on it is a disguised practice of its own
row, and then cheapness and closeness would be mixed up in one arm: the rise of the transfer could
be explained equally by the lessons being cheap and by their being almost our own. Replacing
the speed on the very same distant row keeps the fact of foreign training unchanged and changes
only the price.

## The main yardstick is declared in advance

The main yardstick is **the absolute rise of the damaged row `Sign` over sixty lessons
of repair**, as in the experiment 118 and for the same reason: the share of the pit won back is counted from the pre-window
level, and the single factor of this experiment moves the pre-window level directly. In the experiment 118
this already broke the share: the pit of the arm A came out negative (−0.019697), and the share gave a meaningless
−146 percent. The share is given next to it as the second yardstick and only where the pit is positive.

## What counts as the result

1. **The composition of both arms by the labels of the lessons** — the first check, before any conclusions: in the arm A 80
   lessons `corrected`, 100 lessons `pre-far`, in the window 15 spoiled and 15 correcting
   for each of the two rows, 60 lessons of repair; in the arm B the same, but the one hundred foreign lessons
   are labelled `pre-far-slow`; of the filler `filler-far` — 0 in both.
2. **The absolute rise of the row `Sign` over sixty lessons of repair in the arm B** — the main
   yardstick. A comparison with four known values: +0.028757 (expensive foreign lessons),
   +0.158957 (one hundred lessons to its own row), +0.172254 (long window) and +0.113648 (short window).
3. **The price of the one hundred foreign lessons in the arm B** — the loss at the first and the last of them and the shift
   of the own advantage of `Negate` over these one hundred lessons. This is a direct check that the arm
   is really cheap, and not simply different.
4. **The state of the model at the lesson 180 in the arm B** — the advantage of the repairing row `Abs`, the number
   of right characters of its answer, the advantage of `Magnitude` and the advantage of `Sign`. Here it is visible whether
   cheapness kept the model whole.
5. **The pit and the end of the window, lessons 180 and 240** — the depth of the breakage and the level at the exit from the window.
6. **The worst and the final number of right characters of the answer of the repairing row over each arm.**
7. **The repair of the repairing row itself** — the increment and the final level of its advantage over sixty
   lessons of repair in both arms. In the experiment 118 this turned out almost identical in all
   measured models, and the check is repeated.
8. **Built-in check number one**: all 300 lessons of the arm A must coincide with the arm
   "one hundred extra lessons to a foreign row" of the experiment 118 byte by byte.
9. **Built-in check number two**: the first 80 lessons of the arms A and B must coincide with
   each other byte by byte.

## The prediction declared in advance

**The yardstick is named first: the absolute rise of the row `Sign` over sixty lessons of repair in
the arm B.**

**The main one.** I expect that the arm B will raise the damaged row by **+0.13…+0.18**, that is,
it will return to the level of the arm with one hundred lessons of its own row. In other words, I expect that the transfer is cut by
**the price** of foreign training, and not by its very fact. The basis: in the experiment 118 the destruction was targeted
and huge — the repairing row sagged by 0.794148, and its answer crumbled to 9–10 characters of 23.
The text of a row that is itself destroyed has nothing to repair the neighbour with. I honestly name the weakness of this
basis: it is assembled after the fact from the same run that gave rise to the question, and I have no other
measurement.

**I write down the rival prediction right here, so that it cannot be added later.**
If the very fact of foreign training works — that is, what matters is that the one hundred lessons went not to the repairing
row, — the rise in the arm B will stay below **+0.06**, next to the arm A.

**Second.** I expect that at the lesson 180 in the arm B the repairing row `Abs` will be not lower than **+0.90**
(in the arm A there it is +0.161631), its answer will stay **22 characters of 23**, and `Sign` will be in the band
**+0.14…+0.17** (in the arm A there it is −0.026479). The basis: the accumulated shift of one hundred cheap lessons
approximately equals the shift of one full lesson, and one full lesson in the experiment 118 left `Abs` at
+0.974069 and `Sign` at +0.149926.

**Third.** I expect that the own advantage of `Negate` at the lesson 180 in the arm B will stay
**negative**, in the band **−0.26…−0.10**. This is a direct check of cheapness: if `Negate`
goes into plus, then the one hundred cheap lessons did shift the model strongly after all and the arm is not cheap.
Such an outcome will devalue the main yardstick, and I will be obliged to say this.

**Fourth.** I expect that the pit in the arm B will come out positive, in the band **+0.14…+0.19**, and
the level at the exit from the window, lesson 240, will lie around **−0.04**. The basis: three measured windows
of length sixty ended at −0.044100, −0.044462 and −0.006783, and the third is exactly
the arm with the destroyed model. If the cheap arm returns the exit of the window to −0.044, it will be confirmed
that the constancy of the bottom of the window holds while the model is whole.

**Fifth.** I expect that the repair of the repairing row itself in both arms will again turn out almost
identical: the increment **+0.40…+0.53** and the final level **+0.40…+0.47**. This prediction
intentionally goes against the main one by the mechanism: the rise of the neighbour I expect to differ six times, and
the mending of the row itself — identical. So two mechanisms are checked separately in one run.

**What this will mean.** If the rise in the arm B lies around +0.15, the conclusion is this: foreign
training by itself does not hinder the transfer of the repair, what hinders is the big shift of the model that it
drags along; what must be protected is not the addressing of the lessons, but the integrity of the already trained rows. If
the rise stays around +0.03, the conclusion is the reverse: exactly the addressing matters, and the one hundred lessons that did not
go to the repairing row cannot be replaced by anything. If the rise lies in between, around +0.08,
both mechanisms work approximately equally, and not one of them explains the sixfold difference alone.

## Limits declared in advance

One run per arm, there is no statistical error. The cheapness is made by lowering the speed, and not
by choosing the text, therefore the arm B is close to the condition "the one hundred lessons almost did not exist": the experiment separates
the price of the shift from the number of lessons of the repairing row, but does **not** separate cheap foreign training from
the absence of training altogether. The state of the optimizer in the arm B absorbs the foreign
gradients anyway, even if with a small step, therefore the model at the lesson 181 is not equal to a model that did not
get these one hundred lessons. The foreign row here is one concrete one — the farthest `Negate`; for a closer
row both the price and the transfer would be different, and this experiment does not check that. The fourth
row in both arms gets lessons and stops being an untouched control. The share of the won-back
pit in the arm A is still meaningless and is given only for the arm B. One form of the error —
a swap of the branches. The rate of the other lessons is one, `3e-3`; preference steps are not
used. Experiments 87 and 97–99 showed that the numbers are tied to the row and to the rate, so the numbers
of this experiment relate to these rows and these speeds, and only the sign is transferred. The node records the right
characters of the answer only for the repairing row. The acquisition is common and goes at `3e-3`.
The model and the lessons are inherited from experiments 57, 69, 73 and 88. A transfer to the product is decided by Luba.

