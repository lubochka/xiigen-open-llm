# SEPARATOR-FORMAT-MISMATCH-01 — whether the divergence of the separator is sufficient to explain the only miss of the trained model

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed LEARN boundary:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**The original address from the passport:** `11.DPO/Models/DpoExactPairMaterial.cs`; reconcile the role of this file and the actually reached native/copy path by the card's own runner. Examples 120 do not add foreign fixtures/thresholds to its set.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN full-catalogue-learning-2026-10-27 -->
> **A full training cycle is mandatory (27.10.2026).** The name diagnostic/reader/qualification does not free a new program from the assigned real training. Use the concrete learner, data, start and budget of this card; a trained checkpoint is a start, not a replacement of the training section. Zero for a control arm or a reader is admissible after a common Train; a whole program at zero is not accepted. Before/after and a non-zero acquired/kept skill are mandatory, the state/counters and an independent answer do not substitute for each other. A historical readback is not launched as a new experiment; its separate training repeat is given in the passport. The full catalogue and the addressed exceptions: [37](../37-full-catalogue-learning-coverage.md), the rule: [30](../30-failure-recovery-and-learning-validity.md).

> **Executor:** the model of the current session, a Russian report, the exact H/R/entry from the card and skills/launch-wait from [31](../31-tool-discovery-and-wait.md). After launch wait for the terminal of the same handle in the current turn, without duplicates and a polling service. STOP/NEXT from Luba are immediate: do not continue the previous experiment with a report or cleanup. This is a documentary contract; runtime is not allowed now.
<!-- END full-catalogue-learning-2026-10-27 -->
<!-- BEGIN result-navigation-2026-10-27 -->
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SEP01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. The card is written **before** any run and does not change after the run.
This is a direct continuation of the correction to experiment 132
[«the divergence of the format between training and measurement»](../../../../experiments-v2/RP01-MICRO/DQ01/results-02/CORRECTION-2026-10-25-separator-mismatch.md),
which itself named this experiment its next step and honestly recorded that the sufficiency
of the explanation **is not measured**.

## What is already known and is not repeated

Experiment 132 measured: after sixty lessons of acquisition the parent checkpoint
puts in the first place 22 characters of the answer out of 23 on the repairing row Abs and 20 of 21 on the row to be damaged,
Sign. In both cases **exactly one and the same** position is wrong: the very first position
of the answer: character number 408 (`st`) is required, the model puts character number 10 (line break).

Reading the code of both sides showed a divergence of the formats:

| Side | How the sequence is joined | File |
|---|---|---|
| training | `prompt + "\n" + chosen` | `DQ01/host/DonorQualificationProbe.cs`, the acquiring phase |
| measurement | the characters of the request and the characters of the answer back to back, without a separator | `11.DPO/Models/DpoExactPairMaterial.cs`, method `Tokens` |

That is, at the transition position training requires a line break, while measurement requires the first character
of the answer. The model predicts a line break, exactly what it was taught.

**What this reading does NOT prove:** that a correction of the separator will remove the wrong position. This is
an assumption. It is exactly what is measured here.

## The single studied factor

**The joining format of the measured sequence.** Training, material, checkpoint,
number of lessons, learning rate, order of the rows: everything stays the same as in experiment 132. One and
the same trained model is read in two ways:

- **the panel format** (as in experiment 132): the characters of the request and the characters of the answer back to back, without a separator;
- **the training format** (new): `prompt + "\n" + chosen`, the answer positions are counted after
  the separator.

Nothing else changes. The two readings are taken from **one and the same** state of the weights in
one and the same run, so the difference between them cannot be explained by different training.

## The built-in checks declared in advance

These checks must agree; if any one does not agree, the instrument is declared broken, and
the readings of the factor are not read.

1. **A match with experiment 132 in the panel format.** The reading in the panel format must give exactly
   the same numbers: the repairing Abs 22 of 23, the wrong position is 22 from the end (the first), the place of the right
   last character 1; the one to be damaged, Sign, 20 of 21, the wrong position is 20 from the end (the first),
   the place of the right last character 1.
2. **A byte-wise match of the trained states.** The saved weights must match experiment
   132 by fingerprint: the repairing Abs `59810def905c4ead2f22985c5e1d525f59feb45590256eca8b492a293206d44f`,
   the one to be damaged, Sign, `af714d961cc8d2cdc22a245afe3202e71564e9c5ac5f50dd09a8f7af4db426e4`,
   size 47 899 519 bytes each. This is the same check of determinism that passed in experiments
   131 and 132.
3. **The preservation of the prefix at encoding.** The characters `prompt + "\n"` must remain the beginning
   of the characters `prompt + "\n" + chosen`. If the vocabulary glues a character across the boundary, the two formats
   compare **different** target sequences, and then the comparison is by construction
   impossible: this is an admissible outcome declared in advance, not an error of the run.
4. **A match of the target characters.** With check 3 agreeing, the set of the answer target characters
   must match in the two formats character by character. The difference must be only in the left context.

## The yardsticks declared in advance

1. **The number of right characters of the answer** in each format, for each trained row.
2. **The numbers of the wrong positions** (counting from the end) in each format.
3. **The place of the right character in the first position of the answer** in each format: in the panel format it
   is known (5 on the row Abs, 100 on the row Sign); in the training format it is measured for the first time.
4. **The place of the right character in the last position of the answer** in each format.
5. **What the model puts in the first place in the first position of the answer** in each format: a decoding
   of the character in words, not only the number.
6. **The full expense** as three separate numbers: the lessons of acquisition, the lessons of the consumers, the steps
   of preference training; plus the number of measuring passes and the time of the run.

## The main prediction

**The divergence of the separator is sufficient: in the training format both rows give a full match,
wrong positions zero.**

The checked parts:

1. The repairing row Abs in the training format: **23 of 23**, wrong positions zero.
2. The row to be damaged, Sign, in the training format: **21 of 21**, wrong positions zero.
3. In the panel format both rows stay as in experiment 132 (22 of 23 and 20 of 21), that is,
   the difference is created exclusively by the format.
4. The place of the right character in the first position of the answer in the training format is **1** on both
   rows.

The basis. In the training format the first position of the answer sees on the left exactly the same context on
which it was taught sixty times: the request row and a line break. All the other positions in
both formats see an identical right prefix and are already right now. So the only
difference is concentrated in one position, and in its own format it must match.

## The rival predictions

1. **The explanation is partial.** In the training format the first position becomes right, but
   another position, previously right, breaks. Then the miss also has a second cause, and the count does not reach
   the full one.
2. **The explanation is not confirmed.** The first position stays wrong also in the training format.
   Then the cause is not in the separator, the correction to experiment 132 must be weakened, and the question
   is opened anew.
3. **The training format is worse.** In the training format there are fewer right characters than in the panel format.
   This would mean that a shift of the context by one character breaks what was learned, and the learning is much
   more fragile than was thought.
4. **The comparison is impossible.** The vocabulary glues a character across the boundary of the request and the answer, check 3
   does not agree, and the two formats compare different target sequences. This is a strong
   structural result: it means that «to correct the separator» is not at all
   an unambiguous operation.

## The honest score of the former predictions of this thread

So that the prediction above is read with the right weight: in experiment 131 not one of the five
declared predictions came true; in experiment 132 the main prediction is refuted entirely, one rival
came half true. My ability to guess the outcome in this thread is not confirmed yet.

## What counts as the result

- **The explanation is sufficient** if both rows in the training format give a full match, and in
  the panel format stay the same as before. Then the thread gets a corrected instrument, and the absolute
  claim «the model masters 22 characters of 23» is replaced by «the model masters the answer in full,
  and 22 of 23 is the limit of measurement in a format foreign to the training».
- **The explanation is insufficient** in any other case. This is an admissible and useful outcome: it
  keeps the measurement of experiment 132 and returns the question of the cause of the miss to the open state.

## The limitations declared in advance

1. **This is an experiment about measurement, not about training.** It does not make the model better and does not change a single
   weight beyond the same acquiring phase as in experiment 132.
2. **All readings are taken with a forced feeding of the right prefix.** Free
   generation is not measured in either format. The conclusion «the model reproduces the answer in full»
   means only «completes it from the right beginning».
3. **Two rows are two rows.** The conclusion does not extend to the whole material without a separate
   check.
4. **The experiment does not assign a correction of the product code.** Which format to consider right for
   a prepared pair is a separate decision, not a conclusion of the diagnostic instrument.
5. **The former results of the thread are not recomputed.** The gap of the formats does not affect the comparisons of arms
   inside the thread: it is identical in all arms and cancels out in the comparison.
6. **The cards of other experiments and their results do not change.** The instrument is diagnostic; the product
   code is not touched.

## The budget of expense declared in advance

The same order as in experiment 132 is expected: 120 lessons of acquisition (60 per row), 0 lessons
of the consumers, 0 steps of preference training, about 30 measuring passes, about three
minutes. Exceeding this order by more than twice is declared a sign that the instrument does
not what is assigned.

