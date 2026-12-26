# DPO-TERMINAL-TARGET-QUALIFIED-01 — does preference training distinguish the last character of the answer if the start already knows it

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC02/results-02/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card. It **does not change** the card
[DPO-SHIFTED-CONTEXT-01](DPO-SHIFTED-CONTEXT-01.md) and does not relaunch it. This is a corrected
setup, assigned by the analysis of all fifty-six experiments.

## Why it was needed

The original experiment 43 checked a narrow but important place: in preference training the forward pass
takes the whole sequence, and the losses are counted only by the targets up to the second-to-last row
of logits. So **the last character of the answer does not take part in training**.

What it showed and what it did not show:

| Check | Outcome |
|---|---|
| The boundary of length 64 and 65 | checked: the arm A refuses at length 65 even before updates |
| Partial acquisition in the arm B | yes: 3 correct characters of 49 became 4 |
| **The last character** | **0 of 2 before and 0 of 2 after** |
| The choice between two candidates | 1 of 2 before and 1 of 2 after |
| The surprisal of the whole answer | became worse |

The analysis said directly: a repetition of the former long cycle of two hundred updates on the calibration and
two hundred on the comparison will not correct this. Another setup is needed:

> Fix a trainable minimal contrastive pair, the exact characters of the prompt, of the right
> and the rejected answer and the last target character in the mask. Separately qualify the start on
> the last character; the budget of acquisition must be justified by the achievement of this goal and have
> a finite limit.

The cause of the former zero is visible to the naked eye: **one cannot measure the distinguishing of what
the model does not know at all.** If before the intervention the last character is not guessed in either of
the two rows, then after the intervention too there is nothing to measure — any outcome will be zero.

## What changes in the setup

The single factor stays the former one and with the same code: **how the capacity is counted and which
target survives to the losses**.

- **The arm A** — the original path: the forward pass over the whole length, the capacity is checked by the full
  length, the last target does not survive to the losses.
- **The arm B** — the same carrier, the same targets, masks, passport and admission; the capacity is checked
  by the length of the input without the last character, all four forward passes get the common prefix, and
  the last target is kept.

Exactly one thing is added: **a stretch of acquisition before the comparison**. It is common for both arms,
teaches with a teacher on the right text, goes on as long as the last character of both rows is not
yet guessed, and has a hard finite limit. If the limit was not enough, this is written
directly, and the conclusion about distinguishing is not declared.

## Why the set of length 64 is taken, and not 65

At length 65 the arm A refuses even before updates — this is already measured and there is no point in repeating it.
At length 64 **both arms work**, and the difference of the factor is visible in a pure form: the only
differing character stands at the position 63, the arm A does not reach it by the design of the losses,
the arm B keeps it. This is the honest comparison, and not a refusal against work.

| Set | Length | Differing character | Arm A | Arm B |
|---|---:|---:|---|---|
| boundary | 65 | 64 | refusal before updates, already measured | works |
| **control** | **64** | **63** | **works, but does not see the character** | **works and sees** |

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC02` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC02/Run.ps1` |
| Result | `SC02/results-NN` — the entry itself chooses the first free number |
| Material | the control set of the original experiment 43, byte by byte |

The sources and both variants of the factor are taken from the host of experiment 43 and **are only read**. The product
code does not change. The directory of the result is always new.

## Budgets assigned in advance

| What | Value | Why so much |
|---|---:|---|
| Limit of acquisition | 2000 updates | a finite ceiling; an early stop as soon as the last character of both rows is guessed |
| Inspection during acquisition | every 25 updates | two forward passes per inspection, does not affect training |
| Learning rate of acquisition | one thousandth | the same as in the neighbouring experiments of this series |
| Preference updates per arm | 200 | as many as in the original experiment, so that a negative outcome cannot be written off to a small budget |

These numbers are assigned before the run and are not chosen by the result. The former two-phase cycle of
two hundred updates of calibration and two hundred of comparison is not repeated: there is no calibration here, and
two hundred preference updates go **from a qualified start**, and not from the donor.

## Data — literally, without search and generation

The control set of the original experiment, two rows, fingerprint
`649df762a811b645b3fb67f35d705031f848ff205d6dec8f5e0f471714dfe048`:

- the prompt `// file: One.cs`, the right answer `static int One()=>1;` and a line about the returned
  value `1`, the rejected one — the same, but `2`;
- the prompt `// file: Two.cs`, mirrored: the right one `2`, the rejected one `1`.

The right and the rejected answers differ by **exactly one last character**. This is what makes
the set a minimal contrastive pair: everything except the last character coincides.

## What counts as the result

1. **The qualification of the start.** Whether the last character of both rows is guessed before the comparison. How many
   updates of acquisition went into this and whether it fit within the limit. If not — say so honestly and do not
   declare a conclusion about distinguishing.
2. **The distinguishing of the last character after preference training** — separately for each arm:
   whether the character is right among the whole vocabulary, whether the choice between two candidates is right, the surprisal and
   the rank of the right character.
3. **The control of the preservation of the other positions.** How many correct characters in the rest of the answer
   before and after. A gain on the last character at the price of destroying the rest is not a gain.
4. **The equality of everything except the factor**: the same start, the same material, the same number
   of updates, the same seeds.
5. Separately — the examination rows, read only.

A negative outcome is a full-fledged result: if even from a qualified start the last
character is not distinguished, then the matter is not in not knowing the answer, but in the very design of the losses, and this
is stronger than the former conclusion.

## Limits declared in advance

The limit of acquisition is finite and assigned in advance; failing to reach it is not fitted to a success
by increasing the budget. The number of updates of the comparison is assigned in advance and is not chosen by
the result; the former cycle of two hundred and two hundred is not repeated automatically. One
minimal contrastive pair is measured, and not the general quality of the model. All readings are taken with a teacher's
prompting. The refusal of the arm A at length 65 is not rechecked here: it is already measured. A transfer to the product
is decided by Luba.

> Note 23.10.2026 (executor), after the run `SC02/results-02`: the premise of the section "Why
> the set of length 64 is taken, and not 65" **is refuted by measurement**. At length 64 the row of logits
> number 62 predicts the character number 63, that is, the arm A sees the last character. The arms
> differ only in the eighth digit after the decimal point by the surprisal of the answer, the losses of the steps
> coincide byte by byte, the ranks of the last character coincide. The factor works only at length 65.
> The original text of the section is kept as it is; the conclusion and the proof are in the report of the run.
>
> There also is the second result: a qualifying start is unreachable on this model — 2000 updates with
> a teacher, where the last character certainly enters the targets, left it guessed 0 of 2. So
> the former zero of the experiment 43 is explained by the abilities of the model, and not by the design of the losses of preference
> training.

