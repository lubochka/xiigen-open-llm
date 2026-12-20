# Experiment TTQ02: where the errors really are after a real training

The date: 27 October 2026. The branch `codex/dpo-implementation`.
The card: `DPO-TERMINAL-TARGET-QUALIFIED-02` (was not changed).
The host: `experiments-v2/RP01-MICRO/TTQ02`, the results: `results/attempt-0001`.

## The hypothesis in one paragraph

The question of the card: after sixty real updates of the training, do the errors of the model
sit in the last character of the answer or in other places? Before, the failure was explained
by a peculiarity of exactly the last position. If this explanation is right, then in
a trained row the last character must remain wrong, and the others
right. This is checked by a forced feeding of the right beginning: the model does not
compose the answer freely but answers at each place which character goes next.

## What was really trained

The training is a real one, not a loading of a ready result. The passport of the card declared
a frozen reader of saved weights (zero new updates). The standing
rule of Luba of 27.10.2026, "not one experiment is allowed without a training,
if there is no training it must be repeated as it is done in the original", has
priority, and it is also reasonable in substance: a reader of an already ready file
diagnoses nothing, because nothing changes. Therefore the training is **repeated by
the recipe of the original**: the same text, the same optimiser, the same rate of the training
0.003, the same up to sixty updates, the same check of the acquisition every ten.

The whole chain: a real writer (the training step) → the changed state
of the model → the reader → a real answer. The fingerprint of the state before the training is
`3fc59d00c2b22943`, after the training `9dc0eb81b2703578`; the host would have refused
to continue if the state had not changed.

## The most important thing: the repetition matched the original byte for byte

The fingerprint of the state obtained by the training here **matched the fingerprint
of the state saved by the original**: `9dc0eb81b270357869b17513…` in both
cases. This means two things. The training of the original is reproducible and not accidental.
And the measuring instrument in this host reads the model in the same way as the original read it: independently
of the training, the panel of the state saved by the original gave exactly the numbers
that are recorded in the card: 22 of 23, 0 of 29 and 2 of 21.

## The table: before the training and after the training

The exact layout of the input (the beginning separately, the answer separately, a gluing without
a separator). "Right characters" is how many characters of the answer the model guessed with
a forced feeding of the right beginning.

| row | entered the training | right before | right after | characters in all | last character before | last character after |
|---|---|---:|---:|---:|---|---|
| T1 "Abs" | yes | 0 | **22** | 23 | wrong | **right** |
| Q1 "Magnitude", the same rule, another name | no | 0 | 0 | 29 | wrong | wrong |
| Q2 "Sign", an outside control | no | 0 | **2** | 21 | wrong | wrong |

## The answer to the question of the card

**In the trained row the error is not in the last character.** After sixty
updates exactly one position of twenty-three is wrong in the row T1, and it is
position number 11 in the middle of the answer: the piece `st` was expected there, and the model put
a line feed; the right answer stood fifth in its order. The last character
with this is guessed, and guessed with confidence: the right answer stands first.

The old explanation "the exceptionality of the last position is to blame" is not
confirmed by this. Causal attention deprives each position of the right context and
not only the last one, and the measurement shows exactly this.

**In the untrained rows the last character is also wrong, but it does not stand out.** In
Q1 all 29 positions are wrong, of them 28 are not the last; in Q2 19 of 21 are wrong, of
them 18 are not the last. That is, the matter is not in the last character but in the row
not being learned at all. For a comparison of the depth of the miss: the right last
character of Q1 has rank 154 of 629, of Q2 22, while the trained T1 has 1.

## The benefit and the deteriorations, honestly

The benefit: on the trained row zero right characters became twenty-two of
twenty-three, and the last character became right. This is a real acquisition of a skill
on the material that was taught.

There are no deteriorations on any row: not one row became worse than it was.

There is no transfer to other rows. Q1, the same rule under another name,
was zero of twenty-nine and remained so. **This is zero→zero, and it is not considered
a training result.** Q2 moved from zero to two of twenty-one;
there is a movement, but the last character is wrong as before, and this must not be called a transfer
of the rule.

The qualification of the card (the last character is right on at least two rows of three on
condition that the right characters did not become fewer by more than one) is **not passed**:
the right last character came out on one row of three, exactly on the one that
was taught.

## The actual numbers of the work

| quantity | value |
|---|---:|
| real updates of the training | 60 |
| forward passes of the model | 24 |
| loss at the first update | 7.759556 |
| loss at the last update | 0.000841 |
| build of the host | ≈26 s |
| run of the host | 63.4 s |
| deadline by the card | the build ≤600 s, the reading ≤600 s, in all ≤1200 s |

The limits of these numbers: the time is measured on one machine by one run, no separate
profile of the memory was taken, therefore the quantities are fit as an order of magnitude and not as
an exact cost.

## A correction along the way and a repeated measurement

The first measurement diverged from the original, and this is recorded as it is. At first I read the criterion
of the stop of the training by the joint layout of the input, while
the original reads it by the exact DPO layout. Because of this the training
stopped at the tenth update instead of the sixtieth, and the row T1 gave 21 of
23 instead of 22 of 23. The divergence is caught not by eye but by a comparison with the saved
result of the original: the match of the fingerprints gave "no".

After the correction of the criterion to the layout of the original the training went through all
sixty updates, T1 gave 22 of 23, and the fingerprint of the state matched
the original byte for byte. The first measurement is saved next to it, in
`before-correction/`, and is not overwritten.

## The check of the oracle

An independent comparison of the indexing is performed without a repeated access to the model: for
each of the eighteen rows read it is checked that the number of targets equals the length
of the answer, that there is exactly one terminal position and it is the last, and that
the predicting row is always one to the left of the target. Divergences zero.

## The statuses

- `execution_status`: TERMINAL_OK: the host is built, started once, ended normally with the code 0.
- `learning_validity`: VALID: the training is a real one, the state changed, the acquisition on the trained row is confirmed and reproduces the original byte for byte. Zero→zero on Q1 is not passed off as a training result.
- `hypothesis_status`: REFUTED for the trained row: the error after the training lies not in the last character; for the untrained rows the last character is wrong, but it does not stand out against the background of the other positions.
- The qualification of the card: NOT_QUALIFIED (1 of 3 rows).

The limit of the conclusion: what is said refers to this checkpoint, this material and these
two layouts of the input. The assertion "there are no fit models in the family" does not
follow from this.

## The connection of the instruments of the run and of the waiting

`tool_wait_binding`: a start by one call of the PowerShell shell from the present session;
the scheme is read from the description of the tool; the entry is
`experiments-v2/RP01-MICRO/TTQ02/Run-Experiment.ps1`; there is exactly one start;
a synchronous waiting until the terminal exit, the exit code 0; no second process
was created, no background observers were created. The exclusive claim
`execution.claim` was created before the first access to the model and was taken off at the end.

## The source files and the results

The inputs (all five are compared by the fingerprints of the content before the first access to the model,
all matched):

- the base state `training-artifacts/models/csharp-code-documentation/ilearning-unit/rp01-csharp-small/v1/checkpoints/000001/weights.bin`;
- the state saved by the original, `experiments-v2/RP01-MICRO/N63C-PROBE/results-03/authority-acquired.bin`;
- `config/code-documentation/generation-v1.json`, `config/code-documentation/tokenizer.json`;
- the set `correction-collision.json` from the planning folder; its state "not admitted as DPO material" is preserved, the reader does not turn it into an admission.

The results: `input-manifest.json` (the identities of the inputs), `per-position.json`
(each position of each row in both layouts for the three states),
`training-progress.json` (the losses and the checks of the acquisition), `metrics.json` (the outcome),
`status.json`, `before-correction/` (the first measurement before the correction of the criterion).

The original methods that were read and not changed:
`03.TransformerModel/LlmModel.cs::LoadCheckpoint/Forward`,
`01.Tokenizer/BpeTokenizer.cs::Encode/Decode`,
`04.TrainingLoop` (the training step and the optimiser),
`26.TrainableRouter/Training/CodeDocumentationRepositoryOwnedModelCheckpointStartService.cs::PrepareStart`
(it is checked that it only reads and counts the fingerprint in the memory, and
publishes nothing), `25.ModelServer/ContinuousLearning/CodeDocumentationGenerationConfiguration.cs::ReadVerified`.

The product code, the product tests and the previous results were not changed.
No candidate of a correction of the product is proposed by the outcome of this experiment: the experiment is
a diagnostic one, and its conclusion is negative for the former explanation.
