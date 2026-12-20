# The experiment "the full context, a projection of only the scored rows" (card N-HEAD-01, number 31) is performed: the training came out identical bit for bit, but there is practically no saving: 0.14% of the memory, the time is not measurable

## What this was

The model learns on pairs "a good answer against a bad one" from the documentation of C#. One step of such a training is arranged like this: the model reads the whole sequence, the prompt and the answer, and at the end the **language head** turns each position into scores of all 629 words of the vocabulary. But only the answer is scored: of 124 positions 33 are meaningful. The other 91 positions are the prompt, their scores are computed and thrown away.

- **Arm A, as it is now:** the head computes the scores over all 124 positions.
- **Arm B, the correction:** the whole path up to the head is computed as before (this is important: the context is needed entirely), and the head is applied only to the 33 scored positions. The choice of the positions is made differentiable: in the backward pass the gradient returns exactly to its original positions, the others get zero.

The one and only factor is this alone. The goal of the training, the answer masks, the identifiers, the padding, the reference model, the adapters, the optimizer, the generator of random numbers and the publication are identical in the arms. The observation (copies of the scores and gradients) is switched on in both arms, so as not to make either of them cheaper.

The training is real: both arms restored the common trained start, made two real preference updates each and saved the checkpoints.

## The divergences worth knowing

1. **I checked the build before the assigned start.** The card permits exactly one sequential run, and a compilation error would have burned the attempt of the training. Therefore first I built both arms separately (the logs lie outside the project), made sure that everything compiles, and only then performed the assigned chain of commands. This is a preparation and not a repeated start of the training: the training is performed once.
2. **A mistake in my derived field of the report.** In the file of the indicators of each arm the field "backward passes" is derived by a formula and shows 8 per arm. This is wrong: by the measured counters there are 4 of them per arm (2 per step), that is, 8 for both arms, exactly as in the budget of the card. I did not correct the already written file of the arm: it is a part of the raw data. The right number is taken from the measured counters and stands in the report.

## The result

| Indicator | Arm A (as it is now) | Arm B (only the scored rows) |
|---|---|---|
| **Quality: right targets of the answer of 33, before → after** | 33 → 33 | 33 → 33 |
| Quality: place of the right word in the list (rank) | 1 | 1 |
| Positive control: the skill was there before the intervention | yes, both rows | yes, both rows |
| **Negative control: the scores of the scored rows, 8 comparisons** | — | **matched bit for bit** |
| Negative control: the gradients of the adapters, 32 records | — | **matched bit for bit** |
| Negative control: the final weights and moments of the optimizer | — | **matched bit for bit** |
| Negative control: the whole file of the weights, 47 899 519 bytes | set | **the same fingerprint** |
| Subject row D-T1: loss / reward margin | 0.3575644 / 1.1646881 | the same |
| Subject row D-T2: loss / reward margin | 0.3298104 / 1.2564831 | the same |
| Number of updates of the model / step of the optimizer | 2 / 2 | 2 / 2 |
| Shift of the weights over the training, length of the vector | 0.0035133 | 0.0035133 |
| **Price: memory allocated over the training** | 3 768 492 880 bytes | **3 763 341 608 bytes (−0.14%)** |
| Price: processor time | 31 296.9 ms | 31 390.6 ms (+0.3%) |
| Price: training time | 34 925.9 ms | 39 406.1 ms (+12.8%) |
| Price: peak memory of the process | 1 190 719 488 bytes | 1 017 573 376 bytes |
| Price: bytes of weights saved | 47 899 519 | 47 899 519 |
| The mechanism in B: choices of rows / with a gradient / backward ones | — | 8 / 4 / 4 (264 and 132 rows) |

The main thing is the top of the table together with the bottom. The top: the correction **spoiled nothing and changed nothing in the result**: what matched is not only the answers but also all the intermediate numbers: the scores, the losses, the reward margins, the gradients of each of the 16 trainable tensors, the final weights, the moments of the optimizer and even the whole 47-megabyte file of the weights down to the fingerprint. This is exactly the proof that the differentiable choice of rows is connected correctly: if even one gradient had been lost, the numbers would have diverged.

The bottom: the saving is 5 151 272 bytes, that is, 0.14%. The cause is simple and visible from the construction of the model: with 124 positions, 33 scored ones, 4 layers and a hidden size of 512 the language head is only a few per cent of the work of one update. To cut off 73% of a few per cent is fractions of a per cent.

**About the time separately and honestly.** The training time of the corrected arm is 12.8% longer, but I do not call this a slowing down. The proof is next to it: the step of the optimizer does in both arms provably identical work on gradients identical bit for bit, and it diverged by +621 ms at the first step and by −271 ms at the second. That is, the own spread of the measurement on this machine is larger than the whole possible effect of the factor. By the processor time the difference is 0.3%: this is noise too.

## The gain and the deteriorations next to it

**The gain:** with a result of the training identical bit for bit 5 151 272 bytes less are allocated (−0.14%), and identically at both steps (−2.57 and −2.58 megabytes): this is a deterministic quantity and not noise.

**The deteriorations next to it:** the processor time is 0.3% larger, the training time is 12.8% larger (both quantities are within the spread of the measurement), the average loss of the answer after the training grew slightly, identically in both arms. The peak memory of the process is 173 megabytes lower in the corrected arm, but this is the whole process together with the start and the one-off compilation and not the memory of the training itself, and this is one start per arm.

## The three statuses separately

**The execution is performed.** The check of the environment, two builds, two processes of the training: arm A, then arm B, once each, in the assigned order. The budget matched the set one: 2 preference updates, 8 training passes, 4 backward passes and 4 diagnostic readings per arm; generations zero; calls of external models zero; common preparatory updates zero: the start is taken ready.

**The validity of the training: the measurement is valid.** The weights really changed: the shift over the training by the length of the vector is 0.0035, the largest correction 2.0e-5 with a training rate of 1e-5; the optimizer reached step 2; both pairs gave a positive reward margin. The skill was shown **before** the intervention (both rows were predicted completely right) and was preserved after it: this is a retention and not an acquisition, and I do not pass it off as a new training.

**The hypothesis is not confirmed at a useful size.** The equivalence is proved strictly, the saving is measured, but it is 0.14%, and the axis of the time is not interpreted with one start per arm. A candidate of the change is not written out, there is no record in the summary list of changes.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\NH01\results\attempt-0001`. In it: the plan of the attempt, the logs of the check of the environment and of both builds, the receipts of the issue and return of the arms, the common salt of the permission for the training, the comparison of the arms `comparison.json` and both reports. In each arm: the passport of the run with the fingerprints of all its own sources, the state before and after (the named weights of the adapters, the moments of the optimizer, the snapshot of the generator of random numbers), the full observations of the scores of each of the eight passes, the gradients of all 16 tensors before each step of the optimizer, the checkpoints of the optimizer and of the generator, the final file of the weights of 47 megabytes and the file of the indicators.

The host of the experiment: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\NH01`. In it are 124 copied sources of five libraries, three variant files for each arm, the bridge of the experiment, a thin entry point, the build files, a byte copy of the training data, the file of the differences between the arms, the passport of the research, the origin of the sources and the list of the dependencies. Each of the 124 sources is taken directly from the local object of the pinned state of the code, and its fingerprint is compared with the table of the card: all matched.

Information about the run: one preparatory check of the build (the logs are outside the project), then one start of the assigned chain of commands in the background, without waiting in a loop and without repetitions. The working build directories `bin`, `libbin` and `obj` remained inside the project; they are untracked; if you say to remove them, I will.

I did not touch the card, other experiments and the product code. I did not start tests and checksums: by your rule they are not needed for these experiments.

## What the experiment did not prove

The panel is tiny and simulated: two pairs, 124 positions, 33 scored ones. The share of the language head in the work of an update is small here, therefore the absence of a noticeable saving **does not mean** that the idea is useless. Where the answer is short relative to a long prompt, or the vocabulary is much larger than 629 words, or the model is larger, the share of the head grows: the experiment was not carried out on such a panel.

The time and the processor time are not measured with the needed precision: the spread on this machine is larger than the effect. One cannot say "faster" or "slower" by these data; the saving of the memory is the only quantity that I consider reliable, and it is small.

The quality of the model was not measured here at all: the panel was solved completely right already before the intervention, there is no held-out sample, free generation was not started. The experiment speaks about the price of an update and an exact match of the result, and not about the model having become better.

## About Git

I did not commit and did not merge. The branch is `codex/dpo-implementation`, the previous one, I did not switch it. The experiment lies on the disk untracked. There is no record in the summary list of necessary changes: it is written only with a useful measured gain. If you say so, I will commit.

## What is next

By the route of the card the next experiment is "the target area of the search for the nearest methods" (number 32 in the index): what is checked is a training projection of only the methods called further, without uncalled local functions. It waits for your word: say "go on" and I will take it.
