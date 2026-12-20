# Invariants and the expected behaviour of experiment 102

Written down BEFORE the first build. The order is mandatory: first the invariant of the product,
then the change, and only then the check. The reverse order, from the numbers to the
explanation, is forbidden.

## Part 1. Invariants of the product that the experiment must not violate

**I-1. Only the server issues the permission to change the weights.** The product step of
preference training refuses without a permission. The experiment must go through the regular
chain of issue in full and must not bypass it. A violation: the public constructor of the trainer
without a permission, a home-made intermediary of the lease, a disabled guard.

**I-2. The reference of the training is unchangeable.** The reference model is not trained and does not change
by a single byte over the whole run. A violation: any change of its fingerprint.

**I-3. The frozen base is unchangeable.** Only the trainable adapters are trained
(16 tensors). The base weights do not change by a single byte. A violation: a change of the
fingerprint of the base weights.

**I-4. Reading does not train.** Neither the prompted continuation nor the model's own
decoding calls the weight optimizer or changes the state. A violation:
any divergence of the fingerprints before and after the reading.

**I-5. The fresh optimizer of preferences starts from zero.** The moments of the supervised
training (step 1000) are not imported into the training by preferences. The step of the optimizer
goes 0 → 1. A violation: a nonzero step before the training.

**I-6. Both modes of reading receive one and the same state.** At the stage "before" it is the start,
at the stage "after" it is one and the same result of the single update. A violation:
different states of the two arms at one stage.

**I-7. The reference prefix does not get into the arm of the model's own decoding.** Arm B
is given only the prompt. A violation: passing the reference answer or a part of it to the
input of the generation.

**I-8. The budget is finite and fixed in advance.** One update, two backward passes,
not more than 192 forward passes of the model, four generations of 46 tokens each. A violation:
an excess; the run must return a nonzero exit code and not "adjust" the report.

**I-9. Only the caller sets the sign of the end of the answer.** It is switched off, so all
four generations reach the length limit. A violation: the stop reason "end of the
answer".

**I-10. A hit in the exact memory of the prompt is not generalization.** The training
row was learned by the start in full, therefore its correctness is counted separately from
generalization. A violation: to claim the correctness of the training row as a proof of
a trained capability.

**I-11. The training pair holds the order of only the two named answers.** The backward
pass is received by exactly the preferred and the rejected sides. The third, unnamed
answer is held by nothing. This is a property of the product read in the live code
(`11.DPO/DpoTrainer.cs`, lines 1018–1024) and not an assumption.

## Part 2. What exactly is changed and what is NOT changed

**The product code is not changed in a single file.** The measured logic is connected by
reference: the narrow assembly of the experiment compiles the product sources by their paths
(`Compile Include` on `14.ContinuousLearning`, `26.TrainableRouter` and one file
of the settings reader from `25.ModelServer`), the bytes were not copied.

**The only new code of the experiment** is `src/P102TrainingStepBridgeCopy.cs`. It is a copy of the
sequence of calls of the regular chain; for every piece carried over the
source file and the lines of the exemplary host are named. The copy is called a copy in the first line
of the file.

**The name of the assembly of the experiment is `ContinuousLearning`, and this is not a bypass of the guard but the only
legitimate way.** The ground is measured: the only implementation in the product of the issuer of
the permission is declared in this very library, and its construction is a closed member of the same
assembly. The friends of the preference library and of the training library overlap in exactly
one name, the assembly of the tests. Therefore the code of the training step must be executed inside
the training library; the exemplary host is built exactly so, and exactly this is prescribed by
the training program.

**Factor A/B is not in the code at all.** The arms differ only by the mode of reading one and
the same state: the prompted continuation against the model's own decoding.
No edit of the product is needed for this.

## Part 3. The expected observable behaviour

| Invariant | Expected observation |
|---|---|
| I-1 | The chain passes, the trainer is created, the step is executed; on a refusal: a nonzero exit code and the text of the refusal |
| I-2 | The fingerprint of the reference is the same on all snapshots |
| I-3 | The fingerprint of the base weights is the same on all snapshots |
| I-4 | The fingerprints of the trainable weights before and after every reading match; 0 divergences of 4 points |
| I-5 | The step of the optimizer: 0 before, 1 after |
| I-6 | One and the same value of the fingerprint on both arms of one stage |
| I-7 | The input of the generation is given only the prompt; this is visible in the raw data |
| I-8 | 192 forward passes: 184 of decoding + 4 prompted continuations + 4 inside the step |
| I-9 | The stop reason of all four generations is the length limit; 46 tokens are output each time |
| I-10 | The fields "training row: exact memory" and "exam: a probe of generalization" are recorded separately |
| I-11 | At the positions of the answer the strongest NOT named candidate, its logit and rank are computed, before and after the update |

## Part 4. Only now the checks

**C-1. The measuring instrument is checked on references BEFORE the first access to the model.** Nine
cases with an answer known beforehand. The comparison of the whole answer must give the right
verdict in all nine; the check by a piece of text must diverge from it in at least
one. On any wrong verdict the experiment stops before the first call of the model.

**C-2. The acceptance must catch a corruption.** Seven conditions of the acceptance are run twice: on
the real value (it must pass) and on a deliberately corrupted one (it must fail).
The corruptions: a substituted character of the fingerprint after the reading; the fingerprint after the training replaced
by the fingerprint before it; the step of the optimizer after replaced by the step before; the number of passes replaced by
193; the identifier of the first token shifted by one; the verdict for a wrong digit
declared right; all identifiers of the vocabulary declared named. If even one
corrupted input passed, this is a defect of the acceptance, the run returns code 7. A green
check must not redefine a broken invariant.

**C-3. Next to every number of accuracy stand the threshold of degeneration and the trivial rule.**
For the accuracy by tokens the trivial rule is: always answer with the most frequent token
of the reference answer. For the match with the reference under the model's own decoding:
always answer with the memorized training sentence; the threshold is the length of the common beginning of the
training reference and the checked one. For a panel of two rows the threshold is 1 of 2.

**C-4. The answers not named by the training are measured.** At every position of the answer
the strongest candidate that is neither in the preferred nor in the
rejected side of the pair is recorded: its identifier, logit and rank, and also at how many positions
it took the top place and at how many it overtook the reference, before and after the update. The count is taken from
the logits already captured, without a single extra pass of the model.

**C-5. The control of the first token of the answer is byte for byte.** The product consumer returns
the full logits of the first position of the answer and the exact chosen token, therefore the match of
the arms at the first position is checked by the identifier and not by the text. The expectation: 4
matches of 4.

**C-6. The budget is compared and is a condition of refusal.** Exceeding 192 forward
passes returns code 8.

## Part 5. What this experiment will NOT be able to claim

The full set of a "trained capability" is not here: there is no held-out sample (the exam is
one row of the same template), there is no ablation without the trained state, there is no fresh load
of the state from disk, there is no continuation of training from a loaded point. Therefore
only a limited diagnostic with one real update is claimed, and this
is recorded by a field in the raw data. To claim a trained capability with such a set would
be the gravest class of error.
