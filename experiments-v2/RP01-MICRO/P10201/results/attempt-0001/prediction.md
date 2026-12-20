# The prediction of experiment 102, written down BEFORE the first build

Experiment: "Teacher forcing and own decoding" (passport `P102-PRIMARY-01`,
row 102 of the queue of the single index). Executor: Opus 5 (the internal name
of the model is `claude-opus-5`), the default session mode.

Written down before the first build of the host of the experiment, before the first access to the trained
state and before the first call of the model. Not one number below was obtained by a launch.

## What is already measured by reading the code BEFORE the prediction (these are not predictions)

I separate honestly: these are facts already verified and not guesses. They also gave the
ground for the predictions below.

1. **Both modes of reading go by real public product calls.**
   The detailed generation is public (`09.Inference/TextGenerator.cs`, line 129);
   the forward pass of the model is public (`03.TransformerModel/LlmModel.cs`, line 142);
   the sampler at a temperature not above zero returns a strict argmax
   (`09.Inference/Sampler.cs`, lines 20–24). A copy for the reading is not needed in
   either arm, unlike experiment 100, which had to copy the
   sampler.
2. **The sign of the end of the answer is switched off, so the answer always reaches the length
   limit.** With `verifiedEosToken = null` the loop goes to `maxNewTokens`, the stop
   reason is the length limit (`09.Inference/TextGenerator.cs`, lines 236–273).
3. **The budget of the card is derived exactly from this loop of generation.** One pass for the
   prompt plus 45 step-by-step ones = 46 passes per generation; 4 generations =
   184; plus 4 teacher-forced ones and 4 for the policy with the reference = 192. It matches
   "≤192 Forward" of the passport to the unit.
4. **The seven closed links of experiment 101 are confirmed by a direct reading of the
   access modifiers** and not by a repeated probe with the compiler: the issue
   of the server permission is closed (`14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs`,
   lines 1126, 1149, 1183, all of them `internal static`); the creation of the trainer for
   project adapters is closed (`11.DPO/DpoTrainer.cs`, line 478); the recipient
   of training is closed by its class (`11.DPO/DpoTrainer.cs`, line 190); the capture
   of the execution profile is closed (`11.DPO/DpoTrainer.cs`, line 134); the assembling
   of the exact pair is closed (`11.DPO/Models/DpoExactPairMaterial.cs`, line 64);
   the issue of the permission to change the weights is closed
   (`11.DPO/DpoMutationAdmissionCapability.cs`, line 33); the internal interface
   of the issuer is closed by its type (`11.DPO/DpoMutationAdmissionCapability.cs`,
   line 12).
5. **The cause that experiment 101 did not have is found.** The friends of the preference
   library: `ContinuousLearning`, `CapabilityTraining`,
   `LlmFromScratch.Tests`. The friends of the continuous learning library:
   `42.ProjectWikiDomain`, `27.TranslationDomain`, `TrainableRouter`,
   `LlmFromScratch.Tests`. **The overlap is exactly one name, and it is the assembly
   of the tests.** Therefore no external host of an experiment, except the test one, can
   pass the chain in full. This is not "closed in general" but exactly one place.
6. **The dependency closure is clean.** Not one needed project (preferences,
   capability training, generation, the model, the vocabulary, the tensor base,
   the training loop, the adapters) refers to the continuous learning
   library, therefore the narrow assembly of the experiment can carry its name without a collision.

## The predictions (checkable, in order)

### About the composition of the trainable unit

**1.** The trainable numeric values: **53,248** in **16** tensors: four layers,
in each an adapter of rank 8 on the query projection (input 512, output 512 → 4096 +
4096 = 8192) and on the value projection (input 512, output 128 with two key-value
heads of 64 each → 4096 + 1024 = 5120), in total 13,312 per layer.
*The condition of a refutation:* if the value projection outputs the full 512, the number will be
**65,536**. This is decided by the size of the output of the value projection in the live code.

### About the initial state of the training objective: the main difference from experiment 101

**2.** The initial preference margin is **strictly greater than zero**, the loss of the training objective
is **less** than 0.6931472, the correctness of the pair equals **1**, already before the single
update.

The ground: the policy receives a trained start (a thousand steps of supervised training
on exactly this pair, the acquisition is proven by the field of the start "the whole pinned
training answer is exact after the training"), while the reference stays the canonical
untrained beginning. In experiment 101 the policy and the reference received **the same**
weights, therefore its margin was exactly 0 and the loss exactly the natural logarithm of two.
Here this is not so by construction.

I predict the order: the margin is not less than 0.5; the loss is not greater than 0.5.
*The condition of a refutation:* a margin near zero would mean that the reference is in fact not
the canonical untrained one, or that the trained start does not prefer the right
answer; either would be a finding more important than the experiment itself.

### About the price of the single update

**3.** The shift of one coordinate in the **first** update of a fresh weight
optimizer equals **the full step 1.0·10⁻⁵** for the coordinates with a nonzero gradient and not a
share of it. The ground is the algebra of the first step: the bias corrections give
the ratio "the first moment to the root of the second" equal to the sign of the gradient, exactly
one in absolute value; the weight decay adds only −1·10⁻⁷·θ.
I predict the mean over the coordinates with a nonzero gradient within
0.9·10⁻⁵ … 1.0·10⁻⁵ and the largest in absolute value not above 1.01·10⁻⁵.

This is a **refinement** of the number of experiment 101: it measured 4.543·10⁻⁶, that is, 0.454
of a full step, but this is the mean over **ten** updates with a possible change of the sign.
For the one first update the share must be one.
*The condition of a refutation:* a mean of about 0.45·10⁻⁵ would mean that a part of the
coordinates has an exactly zero gradient and got into the mean; then count
the share of the zero ones separately.

**4.** The step of the optimizer 0 → **1**; the frozen base weights do not change by a single
byte; the reference model does not change by a single byte.

### About the fact that reading does not train

**5.** Both modes of reading give **zero** calls of the optimizer and **zero** changes of the
weights. I will separate this by **two independent signs**, the fingerprint of the trainable weights
and the fingerprint of the moments of the optimizer with its step, plus a third one, the state of
the randomness. I predict: points with a change of the state from the reading **0 of 4**
(the training row and the exam row, before and after the update).

### About the budget

**6.** Exactly 1 update, 2 backward passes, 4 forward passes inside the training
step, 4 teacher-forced passes, 184 step-by-step passes of decoding, in total
**192**. All four generations will return the stop reason "length limit" and exactly
**46** output tokens each.

### About the control of the first token of the answer

**7.** The first token of the answer matches between the teacher-forced arm and the arm of
the model's own decoding: **4 matches of 4** (both rows, both stages).
The ground: at the first position of the answer both arms are conditioned by one and the same
prompt with an empty prefix of the answer, so the argmax is one and the same.
*The condition of a refutation:* a mismatch would mean that the teacher-forced arm
joins the prompt and the answer differently (for example, through a separator); this is a defect
of the measuring instrument and not a property of the model, and I must name it.

### About the subject answers before the update

**8.** The training row, own decoding, before the update: the first tokens
reproduce the preferred answer `It writes 10 because postfix increment
assigns the old value to y.` **exactly**, and the depth of the match equals the full length of
this sentence. After that, since the sign of the end of the answer is switched off, there come
incoherent tokens up to the forty-sixth.

**9.** The exam row, own decoding, before the update: the model
will **not** output `It writes 20 …`. Most probably it will output the memorized `It writes
10 …`, that is, it will carry over the figure from the training and not from the prompt: supervised
training on one example teaches the surface string and not the rule "x gives
the output x". The subject correctness of the exam is **0 of 1**.
*Other outcomes named in advance:* the figure "11" from the rejected answer, or not
a figure at all. I predict "10" as the most probable one.

### About the subject of the experiment itself: the asymmetry of the two modes

**10.** The accuracy by tokens under the prompted continuation is **not lower** than the accuracy
of the model's own decoding on the same row, on both rows and at both
stages; on the exam row the inequality is **strict**.

The ground by the mechanism: under the prompted continuation the prefix at every position is
right, therefore the error does not accumulate; under the model's own decoding one
flipped position changes the output token, and the whole further answer
is conditioned by an already wrong prefix. This is exactly the area where the finding of
experiment 101 must show itself most strongly.

**11.** The single update **will not change a single output token** either on
any row or in any arm. The ground: experiment 101 needed from the
eleventh to the twenty-fifth update at the same learning rate to
flip the exam token, and that on a model with the hidden size 64 and
adapters of rank 4; here one update shifts every coordinate by
1·10⁻⁵.

This is my main "expected hit". If it misses, I take it apart down to the
mechanism and verify it by a second independent method.

**12.** The loss under the prompted continuation on the **training** row will decrease,
in absolute value by not more than 1·10⁻². The preference margin will grow.
**I do not predict the sign of the change on the exam row** and I say this
directly: exactly there sits the effect of "the third, unnamed
answer" found by experiment 101, and I cannot derive its sign from the mechanism.

**13.** A check of the mechanism of experiment 101 on this model: on the
exam row there will be **at least one** position of the answer where the top
one turns out to be a token that is neither the right token nor a token
of the rejected variant, that is, "the third, unnamed one". I predict not fewer than
one such position.

### About the degeneracy of the indicator, announced in advance

**14.** The panel is two rows. The trivial rule "always answer with the memorized
training sentence" gives **1 of 2**. I predict a measured subject
accuracy of exactly **1 of 2**, that is, **the indicator is degenerate**, and I announce this before
the run. Therefore the main result will be not the average number but the composition: which
answer is gained and which one is lost. I do not trust the average: in experiment 101
the average did not change, while the composition of the right answers did.

### About the measuring instrument

**15.** The check of correctness by comparing **the whole token** and the check **by searching for
a piece of text** will diverge **in not fewer than one** of my reference cases.
In experiment 100 they diverged in 2 of 5, in experiment 101 in 4 of 9.

### About the time

**16.** The build will take not longer than 120 s with a limit of 600 s; the run not longer than 300 s with a
limit of 1200 s.

### About my own files

**17.** In all the text files of the result byte thirteen will occur **zero**
times, checked by a direct count and not by a search pattern.

## What I do not undertake to predict with this prediction

- The sign and the size of the change on the exam row after the update.
- The size of the change of the logits in units: in experiment 101 on another
  topology it came to about 0.007 per update; carrying this number over to the hidden
  size 512 and four layers is not justified.
- The share of the coordinates with an exactly zero gradient.
- Whether what is found will yield to a correction and at what price.
- The behaviour at another learning rate, with another start and another pair.
