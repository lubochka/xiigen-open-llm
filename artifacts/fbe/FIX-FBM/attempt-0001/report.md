# One step of preference training on a restored trained start

Work: queue row 31 of the registry of corrections based on the experiments (work identifier FIX-FBM).
Card: `docs/plans/replanning-possible-diffs/fixes-based-on-experiments/42-frozen-broadcast-map.md`, the section with the anchor `q31-next`.
Date of the run: 14.11.2026. Tree: `C:\Projects\llm_mvp_core`, branch `codex/dpo-implementation`.

## What was checked and why

On the ninth of November the optimization of the broadcast multiplication was accepted: when BOTH inputs
are frozen (neither of them requires a derivative), the backward-pass map is no longer created,
because its only reader — the backward-pass closure — is not built in this case either.
The contract checks of that commit showed that numbers and shapes did not change in the process.

The contract checks answer the question "are the values the same as before?". They do NOT answer the question
"has training not been spoiled?". This check answers exactly the second one: an already trained
state is taken, its acquired preference is read BEFORE the step, ONE ordinary step of
preference training is made, and the preference is read AFTER. If the accepted optimization broke something
in the training path, it will show up here: either as a loss of the acquired answer, or as a
zero update, or as a corruption of what must not change.

## How this is built

The trained start was taken from the common donor `experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1`.
The previous producer already performed a thousand steps of supervised training; the check does not
repeat them and does not copy the weights to itself: forty-eight megabytes stay with the donor, and the passport
of the check pins them with fingerprints.

The fingerprints of the six donor files were compared BEFORE the first pass of the model. All six matched the
card's table, and the sizes in bytes matched too (the size comparison catches a substitution of the real
weights by a pointer of the large-file storage). The accumulated moments of the supervised training
(`S0.optimizer.bin`) were NOT imported: the preference trainer here is fresh and goes from zero to
one; otherwise step 0 would be a continuation of someone else's training.

The reference model stayed the original untrained baseline and completely frozen. The product
start chose it by itself, and this is checked by seven signs: the parent's passport is not empty, the reason for a
cold start is absent, the step number is 1, the parent checkpoint is empty, the role is
"original baseline without update", the weights fingerprint is `a65887cc…b37911`, the fingerprint field of the
checkpoint passport is `c5f4f7da…c0246d`, 55 parameter records, of which 39 are of the base. The trained start
is loaded ONLY into the trainable model: otherwise the preference difference would be computed relative to
the model itself.

One source pair was fed (`simulation-csharp-doc-f06-008`): a request about the postfix
increment; the right answer names 10, the wrong one 11. The pair was assembled into a training batch
by the product preparer `LogicalDpoPreparedBatchMaterializer`, not by a copy of the algorithm in the
check. The carriers matched the passport: the request is 75 tokens, the right side 121, the wrong one
118, answer targets 121 − 75 = 46.

Separately about WHOSE carrier this is. Before, the check compared the numbers of its own repeated
encoding and the reader's denominator, while from the batch object that the trainer really receives
it read not a single number; that is, a copy of the joining rule was checked, not the
carrier fed to the trainer. Now the carrier fingerprint
`f7083c1cb18d7469779568ae09e23521449540f5351b3a764f64aeef88a55327` and the padded length 121
are read FROM THE batch object ITSELF, together with the lengths of the request and of both sides; both numbers
are pinned in the passport. This assertion works in both modes, because the carrier
depends only on the donor's vocabulary and on the texts of the pair, and the model is not needed to assemble it.

## What the reading BEFORE and AFTER showed

BEFORE the step the trainable model named the right next token at all 46 answer positions.
The acquired answer is in place: the model remembers that the postfix increment assigns the former
value.

AFTER the step: the same 46 of 46, the same sequence fingerprint
`ef6de2b4…eceeab52`. The preference training step did not erase the acquired knowledge.

The mean log-probability of the answer moved in the seventh digit:
it was `-1,7858360112747416E-05`, it became `-1,7807560043359633E-05`. The shift is upwards, that is,
the confidence in the right answer grew slightly. This is an observation, not a declared goal: one step
on one pair does not set such a goal.

## Figures

| What | Value |
|---|---|
| Right answer positions BEFORE the step | 46 of 46 |
| Right answer positions AFTER the step | 46 of 46 |
| Sequence fingerprint before and after | `ef6de2b4…eceeab52` (one and the same) |
| Step of the preference trainer | 0 → 1 |
| Step number in the metrics | 1 |
| Length of the difference of the tuning adapters | 0.00225587145855641 (one aggregate length over all arrays at once) |
| Adapter arrays in the snapshot | 16 (the names are listed in the difference evidence) |
| Values in them | 53 248 |
| Base of the trainable model | did not change (bitwise) |
| Reference model | did not change (bitwise) |

**What in this table is measured and what is not.** The difference length is ONE aggregate
Euclidean length over all sixteen adapter arrays at once. Such a sum does not
answer the question whether each array moved: a non-zero aggregate length would be given even by
one array of sixteen. The former report line "adapter arrays affected
16 of 16" did not have this measurement and was a claim, not an observation;
therefore it was corrected to what was actually taken: the number of arrays in the snapshot and
their names. A separate number of arrays with a non-zero difference and the difference for each
array are recorded as evidence starting with this edit of the check; they are not in the published
bytes of this attempt, and they cannot be added there, because they need
a new training step, while a published observation is not overwritten.

**Unchangedness of the base and of the reference model.** Both conditions were checked by assertions of the
run by a bitwise comparison of fingerprints before and after: this is an observation of the run. But into the
published difference evidence they got as CONSTANTS from the source, that is, the evidence
file itself does not prove them. Starting with this edit the check writes to disk all
four fingerprints (the base of the trainable model before and after, the reference model before and after), and both
fields become the result of comparing these fingerprints. A third field appears there too:
the fingerprint of the trainable model's base must DIFFER from the fingerprint of the base of the
reference model. Without it, loading the trained start into both models would pass green,
because each fingerprint was compared with itself.

**The step's expense block.** In the published evidence it consisted entirely of constants.
Under the card's rule on resource transfer, a counter constant is not an
observation. Starting with this edit, what is measured is measured (the number of trainer updates
is taken as the difference of the step number at the trainer itself, the number of batches from the actually
fed batch), and what is not measured is marked as not measured: there is no counter of model
passes and no counter of calls of the training producers within the scope of this check, and
this is said directly instead of a number.
| Loss of the step | 1.9336709E-05 |
| Reward of the right side | 35.547302 |
| Reward of the wrong side | 24.470661 |
| Reward margin | 11.076641 |
| Learning rate | 1E-05 |
| Weight decay | 0.01 |
| AdamW moments | 0.9 and 0.95, smoothing 1E-08 |

**The loss and the rewards were computed BEFORE the update was applied** (stage `PRE_UPDATE`). These are measures
of the state on which the step was computed, not an evaluation of the weights obtained after the step. They
must not be called an evaluation of the published result.

The coefficient of divergence from the reference model (0.1) lives inside the product trainer as a
private constant without outside access. The check does not override it; this is recorded in the evidence
as an honest limitation of visibility, not as a measured value.

## Names of the checks and outcomes

The training step (result file `fbm-learning.trx`):

- `LlmFromScratch.Tests.ExperimentFixes.FrozenBroadcastLearningTests.RestoredPostfixDpo_PreservesLearningState`: passed.

The nine contract cases of the accepted optimization, rechecked on the same tree
(result file `fbm-contracts.trx`), all nine passed:

- `FrozenValues_PreserveDataAndStorage`
- `FrozenRankOffset_PreservesRightAlignment`
- `FrozenInvalidShapes_PreserveErrors(rankViolation: True)`
- `FrozenInvalidShapes_PreserveErrors(rankViolation: False)`
- `RequiresGradCombinations_PreserveBackward(trainBig: True, trainSmall: True)`
- `RequiresGradCombinations_PreserveBackward(trainBig: True, trainSmall: False)`
- `RequiresGradCombinations_PreserveBackward(trainBig: False, trainSmall: True)`
- `RequiresGradCombinations_PreserveBackward(trainBig: False, trainSmall: False)`
- `PreCancelledFrozenBroadcast_Throws`

The verdict was read by the names of the cases from the result files. The "total" field is self-referential and
does not prove completeness of coverage, therefore it was not taken as a basis of the verdict.

Before the run it was checked that the built library is newer than the edited sources; otherwise
the old build would have been measured.

## Repair after the return from the independent reviewer (14.11.2026)

The reviewer returned "corrections needed". The main point was that the published training
check no longer ran at all on the published tree: the evidence directory got into the
repository, and the product evidence sink refuses a write into a published
observation even before the model is restored. The breakage was reproduced by a run:
`Failed 1, Passed 0`, the refusal «ЗАПИСЬ В ОПУБЛИКОВАННУЮ ПОПЫТКУ ОПЫТА ОТКЛОНЕНА. Почему нельзя: хранилище отслеживает внутри каталога файлов: 13» (WRITE INTO A PUBLISHED EXPERIMENT ATTEMPT REJECTED. Why it is not allowed: the repository tracks files inside the directory: 13)
(log `q31-before-fix.log`,
result file `q31-before-fix.trx`). That is, neither the owner nor the reviewer could
recheck a single number without spoiling the experiment.

It was mended the way the card prescribes: one training receipt per arm, and a repetition of the assertions
reads it WITHOUT training. The check got a second mode: REPEATED COMPARISON. The mode
is chosen by the same product question to the repository by which the sink refuses, and it is
printed as the first line of the output, therefore one mode cannot be replaced by the other unnoticed.

The runs after the repair, verdict by the names of the cases:

- `RestoredPostfixDpo_PreservesLearningState`: passed, run 1
  (`q31-after-fix-run1.trx`): repeated-comparison mode, no training, no evidence written.
- `RestoredPostfixDpo_PreservesLearningState`: passed, run 2
  (`q31-after-fix-run2.trx`): the same mode, the terminal receipt is already in place.
- The nine contract cases: all nine passed (`fbm-contracts-after-fix.trx`), the names
  are the same as in the list above; the base snapshot before the edits is `fbm-contracts-before-fix.trx`.

The proof that the new comparison of numbers really distinguishes: in the passport
one pinned number was spoiled — the step loss an order of magnitude larger —
`RestoredPostfixDpo_PreservesLearningState` turned red with the message
«потеря шага: закреплено 0,00019336709, прочитано 1,9336709E-05; расхождение 0,000174030381 больше разрешённого 1,9336709E-10 (относительный допуск 1E-06)»
(step loss: pinned 0.00019336709, read 1.9336709E-05; the divergence is larger than the allowed 1.9336709E-10, relative tolerance 1E-06)
(`q31-sensitivity-corrupted-loss.trx`). The passport was returned to the observed number, and the run
is green again (`q31-sensitivity-restored.trx`). This was a corruption of the passport, not of the product:
the product code did not change in any run.

Discovery was checked separately and showed the assigned cases: the training filter gives exactly
one case, the contract filter exactly nine; there are no extra or missing ones.

### The terminal receipt of the completion of the attempt and its honest limit

By the product's own definition an attempt without a completion file counts as interrupted, and
this attempt had no such file: the former check did not create it. Now the standard
completion of the attempt is invoked, and the receipt is written by the product writer into the paired area of the
arm of this attempt — `learning/A` inside the same directory, the subpath named by the card in the
section on the output. This area is not yet tracked by the repository, which was checked by a separate
command, therefore writing into it is lawful. Next to the receipt the product writer left
the ownership receipt and the run log; the log got the actual filter of the run, the test
project, the build intent and the discovery result; before, these fields were "not set".

The limit that cannot be closed by this is named directly: the product detector of an interrupted
attempt looks for the receipt in the ROOT of the attempt directory. The product does not write a single byte into the root, neither
a new file nor over an old one: under the refusal policy it throws an exception, under the
redirect policy it moves the run into a side directory of test results. Therefore for the root the attempt
is still read as interrupted. This can be closed in two ways, and both are outside this
work order: a free attempt number, which the owner assigns, or an edit of the product
sink. Writing a new observation now finishes in the standard way by itself, therefore the next
attempt will no longer have such a debt.

## What is NOT proved

1. **46 of 46 is one reading with teacher forcing, NOT an independent exam.** At each
   answer position the model is already given the right previous token, and only this is checked:
   that the needed next one stands in first place. There is no free generation here. Keeping
   46 of 46 means the preservation of the acquired answer, not a proof of generalization.
2. **There is no resource comparison in this scope.** The historical numbers of the experiment
   (minus 9 891 576 bytes, 0.535 percent) are a measurement of another instrument and someone else's work; they are not
   claimed as this check's own and were not reproduced here.
3. **One pair, one step.** The quality of training, convergence, the influence on other tasks and
   behaviour over a long distance are not measured by this check.
4. **The mean likelihood is not comparable with the card's numbers.** The card shows
   `0,000013250273 → 0,000013182895`; here the values are different, because the reading is performed
   by the product profile `dpo-segmented-no-separator`, while the historical measurement was made by its own
   reader. What matches is the direction of the shift, not the magnitude. The other numbers — the length
   of the adapter difference, the loss and the reward margin — were reproduced exactly.
4a. **On the reading profile itself, without keeping silent.** The profile "end to end, without a separator"
   is described by the product in its own code as EXACTLY THE reading that lost the first token of the
   answer, and the product keeps it as a diagnostic control, not as a measure of acquisition; the product
   predicate for stopping training explicitly rejects this profile with a separate refusal code
   («остановку обучения нельзя решать по диагностическому профилю чтения» (the stop of training must not be decided by a diagnostic reading profile)). The choice of the profile
   was assigned by the card — the material of the direct preference comparison is joined exactly the same way — and in
   this scope it is defensible: one must compare the reading by which the trainer computes its pair.
   Here the first answer position is right, and right with rank one: in the reading evidence the first
   answer position has target token 73, chosen token 73 and rank of the right token 1.
   That is, exactly the token on which this profile was once lost is read correctly.
   But this reading must not be called a measure of acquisition: the product itself does not allow it.
4b. **Composition of the tree: the verdict of the run is common to four changes, not to one.** After
   the commit with which the optimization of the map of the frozen broadcast multiplication was accepted
   (`4a727793306`), the tensor core file changed in three more accepted commits: `8a5b1b12feb`
   (an extra copy of the input in the attention normalization was removed), `1a66159f9d0` (the denominator of the
   smooth gate is computed once in the training pass) and `b9c68a99fd6` (the
   traversal order of the right gradient of matrix multiplication was rearranged). The run was performed on the tree with all
   four, therefore it proves not "this one optimization is harmless" but "on this tree
   training has not been spoiled". The cautious conclusion is kept in the process and becomes even broader:
   the historical numbers were reproduced exactly, so none of the four changes
   altered the arithmetic of this training step.
5. **The origin of the pair is modelling.** The field "checked by the language runtime" equals
   "no". This material must not be called a corpus of the paid teacher or a legally checked
   set.
6. **The check does not prove the absence of defects of the accepted optimization in general**: only that
   on this restored state and this step training has not been spoiled.

## Problems and blockers

No product defects were found. The whole product path — the choice of the start from the repository,
loading of the checkpoint, preparation of the preference batch, the training step, writing the evidence —
worked without a bypass and without weakening the tolerance.

One error was in my own work and was corrected before the report: the first run wrote
the evidence with escaped Russian letters, that is, a person who opened the file would not have read
the explanations. The directory of that attempt was my own, not yet accepted output, created
minutes earlier by this same run and not tracked by the version control system; it was deleted by the exact
path with a match check, after which the run was repeated. All evidence has now been checked for
the absence of escape sequences.

Separately noted as a trap of the task setup: the "passport fingerprint" of the reference checkpoint in the card is
the field `manifestSha256` INSIDE the passport, not the fingerprint of the file `manifest.json` (the file has a
different one). A comparison of the file would give a false refusal of the baseline selection. The difference is pinned in the passport
of the check.

## The files

Created (within the bounds of the allowed write):

- `Tests/Fixtures/ExperimentFixes/v1/FrozenBroadcastMap01/manifest.json`: the passport of the check:
  fingerprints and sizes of the donor, the decision not to import the moments, the identity of the reference model, the configuration
  of the model and of the adapters, seeds, compatibility of the environment, the source pair, carriers, the reading profile,
  the validity condition, the limits of the scope.
- `Tests/ExperimentFixes/PostfixDpoStateFixture.cs`: the restoration helper: comparison of the donor,
  building of the start request, double selection of the reference and the trainable model from the repository, loading
  of the trained weights and of the random-stream state only into the trainable one, collection of the adapters, assembly of the
  training batch by the product preparer, creation of the trainer, reading of the answer, snapshots.
- `Tests/ExperimentFixes/FrozenBroadcastLearningTests.cs`: exactly one training case
  `RestoredPostfixDpo_PreservesLearningState` of nine steps with comments. After the repair
  it has two modes: writing a new observation (the directory is not yet in the repository) and a repeated
  comparison of the published evidence (the directory is in the repository), without training and without writing evidence.

Evidence in this directory (`artifacts/fbe/FIX-FBM/attempt-0001`):

- `before.json`: reading of the preference BEFORE the step.
- `after.json`: reading of the preference AFTER the step.
- `train-cost.json`: loss, rewards, reward margin, stage `PRE_UPDATE`, configuration of the
  trainer, step 0 → 1.
- `adapter-delta.json`: length of the adapter difference, coverage, unchangedness of the base and of the reference model.
- `optimizer-state.json`: snapshot of the trainer state.
- `random-state.json`: snapshot of the random-stream state.
- `input-manifest.json`: origin receipt: which bytes and which builds computed the result.
- `fbm-learning.trx`: result file of the training run.
- `fbm-contracts.trx`: result file of the recheck of the nine contract cases.
- `report.md`: this report.
- `владение-попыткой.json` (attempt ownership), `где-лежат-доказательства.txt` (where the evidence lies): receipts written by the
  product evidence writer itself.

Added by the repair of 14.11.2026 (all files inside the same attempt directory):

- `q31-before-fix.log`, `q31-before-fix.trx`: the breakage before the repair, reproduced.
- `q31-after-fix-run1.log/.trx`, `q31-after-fix-run2.log/.trx`: two mandatory runs
  after the repair, both in repeated-comparison mode.
- `q31-sensitivity-corrupted-loss.log/.trx`: the red run with a spoiled number in the
  passport; `q31-sensitivity-restored.log/.trx`: the green run after the passport was returned.
- `fbm-contracts-before-fix.log/.trx`, `fbm-contracts-after-fix.log/.trx`: the nine
  contract cases before and after the repair.
- `build-test.log`, `transfer-contracts.trx`, `q31-repeat.log`, `q31-repeat.trx`: logs and
  result files of the runs of the previous executor of this same work, moved here from the
  audit directory: the project does not keep result files of runs under the audits folder.
- `learning/A/`: the paired area of the arm: an ownership receipt with the actual filter of the run,
  a run log with the discovery result, a hint about the place of the evidence and the terminal receipt
  `завершение-попытки.json` (attempt completion), written by the standard completion of the attempt.

The product code was not changed by a single edit: only three paths of the checks and of the passport were changed
(`Tests/ExperimentFixes/FrozenBroadcastLearningTests.cs`,
`Tests/ExperimentFixes/PostfixDpoStateFixture.cs`,
`Tests/Fixtures/ExperimentFixes/v1/FrozenBroadcastMap01/manifest.json`) and this evidence directory.
The contract checks were not touched, evidence directories were not deleted or overwritten, and the attempt number
was not self-assigned.

## The service fields

- `comments_added_human=true`: every new and changed line of the checks, of the helper and of the
  passport carries a human comment under rule 3 of the project.
- `docs_updated=artifacts/fbe/FIX-FBM/attempt-0001/report.md`: the report of this attempt was brought
  in line with what was actually measured, and the reading profile and the composition of the tree are disclosed in it.
  Cards, the registry, skills and agent files stayed outside the edits: they are outside the allowed
  write boundary of this work order. The behaviour of the product did not change, therefore the repair creates no product
  documentation debt.
- Commit and push were not performed: rights to write into the version control system were not granted by this work order;
  the publication boundary belongs to the parent after acceptance.
