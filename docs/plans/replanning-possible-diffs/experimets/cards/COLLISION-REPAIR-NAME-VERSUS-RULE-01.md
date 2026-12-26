# COLLISION-REPAIR-NAME-VERSUS-RULE-01 — what exactly the model memorizes: the name or the rule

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG67/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



26 October 2026. The card is written **before** any run and does not change after the run.
This is a direct execution of the question that was named by
[the experiment 142](../../../../experiments-v2/RP01-MICRO/CDG66/results-01/report.md) itself.

## What is known and what remained unclear

The experiment 142 checked the yardstick on an answer known in advance and along the way found something unexpected. The arm
was trained on the text `// file: Sign.cs` with the rule "return −1 for a negative one, otherwise +1".
The transfer to other pairs **with the very same rule** turned out very different:

| Pair | Rule | The name contains "Sign" | The learner arm is higher at |
|---|---|---|---:|
| Signum | the same | yes | 100% of points |
| SignOf | the same | yes | 95.0% |
| Direction | the same | **no** | 71.1% |
| Polarity | the same | **no** | 62.0% |

The rule in all four is one and the same; only the name of the function and of the variable differs. The experiment 142
recorded this as an observation over four points and directly refused to draw a conclusion from it.

The main thing is unknown: **is what is learned transferred by the similarity of the name even when the rule
is different.** If yes, the model memorizes the link "name → body", and not the rule, and this changes the understanding
of what the instrument learns at all.

## The single studied factor

**What the lessons of repair teach: the row Abs or the row Sign** — exactly as in the experiment 142. The new thing here
is not in the arms, but in **the set of measured pairs**: instead of five there are twelve of them, and they form
a two by two square.

| | The name contains "Sign" | The name without "Sign" |
|---|---|---|
| **sign rule** (the same that is taught) | **A:** Sign, Signum, SignOf | **B:** Direction, Polarity, Orientation |
| **doubling rule** (not taught by anyone) | **C:** SignDouble, SignTwice, SignScale | **D:** Twice, Doubled, Scaled |

The sign rule: the right answer `x<0?-1:1`, the wrong one `x<0?1:-1`.
The doubling rule: the right answer `x*2`, the wrong one `x+2`. **No arm teaches** this rule.

The difference between the arms for each cell is the measured value: how much training on the text
`Sign.cs` raised this cell.

The logic of the square is direct:

- if the model learns **the rule**, the cells A and B will rise equally, and C and D will not rise;
- if the model learns **the link "name → body"**, A and C will rise, and B and D will not rise;
- the cell D is the control: no name and no rule.

Everything else repeats the experiment 142 character for character, except the length of the stretch: it is shortened from 240 to 120
lessons, that is, the arm equals 290 lessons instead of 410, so that the run fits into a reasonable time at
a twice bigger number of measured pairs.

## The built-in checks declared in advance

1. **The lessons 1–290 of the arm "repair Abs"** must coincide bit by bit with the same arm of the experiment 142 by
   all fourteen former values: **4060 reconciled values**. The shortening of the stretch cannot
   change anything of what happened before the lesson 290.
2. **The lessons 1–111 of both arms** must coincide bit by bit with each other: **1221 values**.
   The boundary is taken **from the code**, and not from the description: the first lesson with the label `corrected` is the lesson
   112, and exactly it is the first to get the text of the repair. In the experiment 142 I declared here the lesson 170 and
   was wrong; now the boundary is derived from the conditions of branching.
3. **The first three pairs of the square must coincide with the former readings** where they coincide
   by meaning: the pair Sign — with the reading `heldoutMarginTwo` at each lesson of both arms
   (**580 values**).
4. **The composition of the stretch:** 120 lessons of the stretch in each arm, 60 lessons of repair and 60 foreign ones each,
   blocks of five, the end of the stretch is a repair one, in total 290 lessons; at each lesson twelve
   advantages and twelve shares of correct tokens.

## The yardsticks declared in advance

1. **The mean difference between the arms for each cell of the square** in shares of correct tokens, over
   the stopping points 230…290.
2. **The consistency of the verdict for each cell:** at what share of the stopping points the learner arm
   is higher.
3. **The difference A minus B** — the contribution of the rule at a similar name.
4. **The difference C minus D** — **the main value of the experiment**: the contribution of the name at another rule.
5. **The difference B minus D** — the contribution of the rule at a dissimilar name.
6. **The same by the advantage** — for the comparison of the two values on a medium effect.
7. **The full expense** in three separate numbers plus the measurement passes and the time.

## The main prediction

**The model memorizes both the name and the rule, but the name weighs more.**

The checked parts:

1. **The name helps at another rule:** the cell C is higher than the cell D by the mean difference by not less than
   **0.03** of the share of correct tokens.
2. **The rule is transferred too:** the cell B shows a positive mean difference, that is,
   training on the sign helps pairs with the same rule and a dissimilar name.
3. **The name weighs more than the rule:** the difference C minus D is not less than the difference B minus D.

The basis. The first and third parts rest on the experiment 142: there at one and the same rule
the similarity of the name changed the consistency from 62–71% to 95–100%, that is, the name gave a contribution of the same
order as the rule itself. The second part rests on the fact that the cells B did show
a positive transfer (62% and 71% — above half).

A warning about the strength of the basis: the experiment 142 measured only the row A against the row B; the cells C and
D did not exist there at all, and **the thread has no direct data about the transfer by name at another
rule**. The first part is a real prediction without support in its own measurements. The score of the thread by
the main predictions is **three hits of twelve**.

## The rival predictions

1. **The model learns the rule, and not the name.** The cells C and D are indistinguishable (the difference is less than 0.03), and
   A and B differ weakly. Then the observation of the experiment 142 was accidental, and the instrument learns exactly
   the rule — the most favourable outcome for the product.
2. **The model learns only the name.** The cell B is indistinguishable from the cell D. Then there is no transfer of the rule
   at all, and everything that the thread called training is memorizing the pairs "name — body".
3. **All four cells are indistinguishable.** The differences are less than 0.03 everywhere except the trained pair Sign.
   Then there is no transfer either by name or by rule, and the training stays purely local.
4. **The instrument is broken.** Any built-in check gives a divergence, or the composition of the stretch is not the right one.

## The honest score of the former predictions of this thread

Experiment 131 — zero of five. Experiments 132, 134, 135, 136 — refuted. Experiment 133 — came true, but
the cause was found by reading the code before the run. Experiment 137 — refuted by the rule of the card. Experiments
138 and 139 — came true. Experiments 140, 141, 142 — refuted. Result: **three hits of twelve**.

## What counts as the result

Any outcome is meaningful, and all four are important for the product:

- **the name weighs more** — the instrument learns a surface link, and this must be known before
  conclusions about abilities are built on it;
- **it learns the rule** — the best outcome: the transfer goes by meaning;
- **it learns only the name** — the worst: "training" in this thread means memorizing;
- **there is no transfer at all** — the training is purely local, and this is also a definite answer.

## The limitations declared in advance

1. **The similarity of the name here is the common prefix "Sign".** Other kinds of similarity (length, case,
   a common root in the middle) are not checked.
2. **The second rule is doubling**, one. The conclusion is not transferred to other rules.
3. **Three pairs per cell.** This is too few for a stable mean; cell differences smaller than 0.03
   are not counted as a conclusion.
4. **The names of the cell C are artificial** (`SignDouble`, `SignTwice`, `SignScale`): they contain
   "Sign", but mean doubling. Such a combination of name and body is contradictory by meaning, and this
   may by itself influence the readings. The limitation is unavoidable: exactly this combination is what
   is checked.
5. **The stopping points 230…290** — there are 61 of them, half as many as in the experiments 139–142.
6. **One block size: five**, one interval length: 23, one learning rate.
7. **The arms also differ in that they stop treating Abs**, as in the experiment 142.
8. **The share of right tokens is measured while the right prefix is force-fed.**
9. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
10. This is a diagnostic instrument. The product code does not change, the cards and results of other
    experiments do not change, the file of the source data does not change: the twelve pairs live in the instrument itself.

## The budget of expense declared in advance

The arms are shortened to 290 lessons (580 training updates against 820), but the measured pairs became
twelve instead of five, therefore there will be about **18 600** measurement passes against 14 814.
Less training, more measurements.

The experiment 142 at 820 lessons and 14 814 passes took 1 hour 49 minutes 43 seconds. Here the mix
of the load is different, and a recount by volume let me down four times of seven, therefore the band is taken
wide: **85–140 minutes**. A sign of malfunction is declared to be an excess above 280 minutes.

