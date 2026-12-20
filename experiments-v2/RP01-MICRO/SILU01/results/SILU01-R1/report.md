# Experiment 46: a reuse of the denominator of the sigmoid inside a real training

The card: "a reuse of the SiLU denominator in a real training"
(SILU-SIGMOID-REUSE-01, number 46 in the index of the execution). The trainable unit is
a small neural network in C# (a vocabulary of 256 byte characters, one layer, the hidden
width 64) with four trainable arrays of adapters on the queries and values
of attention. It is trained by an ordinary training step of the project: a forward pass, a count of the error,
a backward pass, a clipping of the gradient, a step of the optimiser, a clearing of the gradients.

## The status and the decision

| Field | Value |
|---|---|
| Execution | COMPLETED: both phases went through, the exit code 0, there were no repetitions |
| Validity of the training | VALID_FOR_NAMED_UNIT: the common start is qualified, both arms really trained |
| Hypothesis | SUPPORTED_FOR_NAMED_METRIC: there is a measured improvement in the time of the training |
| Terminal status | MEASURED_SUCCESS_BY_METRIC |

The decision in simple words: the replacement **does not change the training at all**: all four
online errors, all the weights after the training, the state of the optimiser and all 2048
saved logits matched bit for bit. By the time of the measured training the arm with
the saved denominator turned out faster by 2.21 ms of 22.17 ms (−9.96 %).
The price is exactly 59 232 additional bytes of memory allocated. The amount of the gain in
time is **not established** by this one run: see the section "The improvements next to
the deteriorations".

## The hypothesis and the domain

In the activation function SiLU (`x * sigmoid(x)`) one and the same exponent is counted
twice: the first time in the forward pass, when the denominator
`1 + exp(-x)` is computed, and the second time in the backward pass, when the same sigmoid is needed for
the gradient. The hypothesis: if the denominator of the forward pass is saved and read
in the backward one, the time of the whole training step will decrease with the very same numerical
updates. The price is an additional array of activations and its lifetime in the graph.

The domain is **programming**, a very narrow task: to give out one character of the sign of the result
of a simple arithmetic expression in the style of C#. A transfer to a long generation
of code, a translation, documentation or orchestration is not proved by this experiment.

The set is pinned by the card and consists of four rows:

| Identifier | Role | Prompt | The only character of the answer |
|---|---|---|---|
| T+ | training | `C# result sign: 9-4 =` | `+` |
| T- | training | `C# result sign: 4-9 =` | `-` |
| E+ | examination | `C# result sign: 8-3 =` | `+` |
| E- | examination | `C# result sign: 3-8 =` | `-` |

The encoding is UTF-8 bytes, the vocabulary 256, without a division into parts of words, without
an initial and a final marker. The prompt takes 21 bytes, the prompt with the answer
22; one training step learns on all 21 shifted targets, including the character of the answer.
The examination rows are not trained, do not choose a snapshot and are not an admission.

## Which S0 is really restored

A ready trained start for this size of the model did not exist: the family
`h64-silu` was not on the disk. The card assigns this very experiment as its only producer,
therefore the first phase of the start produced a start by the original semantics
of arm A, and the second phase restored it.

**The producer.** 400 real training steps in the order T+, T−, T+, T− and eight
common readings: four rows each before the training and after it. The factor at the preparation was
switched off.

**The admission of the start by the card** is fulfilled completely:

| Condition of the card | Observation |
|---|---|
| At least one training row went from wrong to right | T+ did: before the training the character `=` was predicted, after it `+` |
| At least one right training answer after the training | there is one, it is T+ |
| The trainable weights changed | the fingerprint before and after is different |
| All the errors are finite | all 400 are finite |
| The step of the optimiser equals 400 | equals 400 |

**The reproduction of the historical probe.** The card gives the readings of the old
probe "LEARN-SANITY-PROBE". This run repeated them to all the printed digits:

| Measurement | The history from the card | This run |
|---|---|---|
| Training ones, right before the training | 0 of 2 | 0 of 2 |
| Training ones, average loss of the right character before the training | 7.960885496452843 | 7.9608854964528425 |
| Training ones, average rank of the right character before the training | 206.5 | 206.5 |
| Training ones, right after 400 steps | 1 of 2 | 1 of 2 |
| Training ones, average loss after 400 steps | 1.8879445998230966 | 1.8879445998230966 |
| Training ones, average rank after 400 steps | 1.5 | 1.5 |
| Examination ones, right after 400 steps | 1 of 2 | 1 of 2 |
| Examination ones, average loss after | 2.7988595276200154 | 2.7988595276200154 |
| Examination ones, average rank after | 2.5 | 2.5 |

The character of the error described by the card matched too: after 400 steps on both training
rows the model answers `+`, and on both examination ones `-`. This means that
the rule of the sign is not learned; one concrete answer is learned. The result 1 of 2 on
a balanced set equals a constant answer and is not a general law.

**An independent match with a neighbouring family.** The bytes of the trained start of this
family matched the bytes of the neighbouring family `h64-rope-table`, prepared by
another experiment, on another pinning commit of the sources and with another factor
that is switched on. The fingerprint of the weights of both is 8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec,
all 400 errors of the training matched. The explanation is simple and checked by the files
of the state of the generator: the initial seeds of the adapters are derived from the root seed
62002 and do not depend on the name of the stream, and only the seeds of the dropout
depend on the name of the stream, and it equals zero here and does not draw random numbers even once. The identifiers
of the topology of the families with this are different, as the contract about common starts requires.
The practical sense: two independent turns with different pinnings of the sources
reproduced one and the same trained start to a byte, and neither of the two factors
leaked into the preparation.

**What both arms restored.** Each arm created its own model,
assigned the adapters before the loading of the weights, loaded the very same bytes of the weights,
created its own optimiser, entered into it the very same saved state
of the moments (step 400) and restored the state of the random number generator with the same
identifiers. The composition of both models is 4 trainable arrays and 12 frozen ones.
The readings of the arms before the intervention matched the readings of the start exactly, that is,
the restoration really returned the same state and not a similar one.

## One factor and the real training path

Exactly one file of the pinned copy of the sources is changed,
`src/00.TensorCore/Core/TensorOps.cs`, the method `Silu(Tensor, CancellationToken)`.
The difference is saved next to it in `factor.patch`; the other 35 files are equal byte for byte to
the pinned state.

The essence of the change:

1. with the switch on, and only if the input really takes part in
   the backward pass, an array of the denominator with the length of the input is created;
2. in the forward pass `d = 1 + exp(-x)` is counted, then `x / d`, then `d`
   is saved;
3. in the backward pass the sigmoid is taken as `1 / d`;
4. the formula of the gradient, the order of the multiplications, the links of the graph, the accumulation of the gradient,
   the checks of the cancellation and the forms did not change;
5. when the input does not take part in the backward pass, the array is not created and the forward
   pass remains literally the original one.

The real training path in which all this works: the training step of the training
loop → the model → the block of the transformer → the feed-forward layer SwiGLU →
the activation SiLU → the backward pass → the optimiser. There is no separate auxiliary
measurement of the exponent and there cannot be one: the counters read the very same path.

The switch was off at the preparation, on the whole arm A and at all the readings
of both arms; it was on only at the four measured updates of arm B. This
is confirmed by the counters: arrays of the denominator at the readings are zero in both arms,
at the training of arm A zero, at the training of arm B four.

## Before/after for each set and metric

Four readings of four rows each: before and after the training of each arm.

| Row | Before the training, the arms A and B | After the training, the arms A and B |
|---|---|---|
| T+ | right; the loss 1.3478641664021307; rank 1 | right; the loss 1.3276255041653302; rank 1 |
| T- | wrong, it answers `+`; the loss 2.4280250332440625; rank 2 | wrong, it answers `+`; the loss 2.40304968078006; rank 2 |
| E+ | wrong, it answers `-`; the loss 3.0501598550872044; rank 4 | wrong, it answers `-`; the loss 3.0497207704061644; rank 4 |
| E- | right; the loss 2.5475592001528264; rank 1 | right; the loss 2.5262719741704727; rank 1 |

Exact answers are 2 of 4 before the intervention and 2 of 4 after: the four additional
updates improved the loss of the right character on all four rows but did not add
a single new right answer. This is expected: the four steps are the price
of the measurement and not an attempt to train the model further.

**The main thing for the hypothesis: the two arms matched bit for bit.**

| What was compared | Values compared | Diverged |
|---|---|---|
| Four online errors of the training | 4 | 0 |
| Named trainable weights after the training | 896 | 0 |
| Transferable state of the optimiser | 7384 bytes | 0, the fingerprints matched |
| Logits of all the rows before the training | 1024 | 0 |
| Logits of all the rows after the training | 1024 | 0 |

Both arms came to step 404 of the optimiser, both changed the trainable weights and both
left the frozen weights untouched. No numerical risk of the variant is found.

## The cost of the preparation and of the native updates

| Phase | Real updates | Backward passes | Readings without a training | Time by the clock | Processor time |
|---|---:|---:|---:|---:|---:|
| The producer of the common start (paid for once) | 400 | 400 | 8 | 3739.36 ms | 2843.75 ms |
| Arm A | 4 | 4 | 8 | 22.17 ms | 15.625 ms |
| Arm B | 4 | 4 | 8 | 19.96 ms | 15.625 ms |
| In total | 408 | 408 | 24 | — | — |

The budget assigned by the card matched the observed one to a single unit: 408 updates,
8976 encoded bytes of the sequences, 8568 shifted targets, 24
additional readings. Accesses to an external teacher, to a model of quality and
generations of preference pairs: zero. The emergency wall of 300 seconds was not reached
in any phase: the preparation took 3.74 seconds, both arms together 0.15 of a second.

The cost of the preparation is a separate item. It must not be passed off as a speed-up of the arms, and
at a future reuse of this same start it is not paid again.

## The improvements next to the deteriorations

| Quantity | Arm A | Arm B | Difference |
|---|---:|---:|---|
| Time of the four updates | 22.1668 ms | 19.9589 ms | **−2.2079 ms (−9.96 %)** |
| Targets per second with a denominator of 84 targets | 3789.45 | 4208.65 | +11.06 % |
| Bytes allocated over the training | 13 639 760 | 13 698 992 | **+59 232 (+0.43 %)** |
| Processor time | 15.625 ms | 15.625 ms | 0: this is one count of the counter |
| Garbage collections | 2 / 0 / 0 | 2 / 0 / 0 | the same |
| Peak of the working set of the process | 55 828 480 | 55 828 480 | cumulative, is not divided by arms |
| Arrays of the denominator over the training | 0 | 4 | +4 |
| Their payload | 0 bytes | 59 136 bytes | +59 136 |
| The greatest array of one forward pass | 0 bytes | 14 784 bytes | the card predicted exactly 14 784 |

The measurements of the time of each update: arm A 5.3532 / 5.8871 / 5.3934 /
5.5267 ms; arm B 4.6229 / 5.7067 / 4.9929 / 4.6295 ms. Arm B is faster on
three updates of four, on the second the difference almost disappears.

**What of this may be asserted and what may not.**

- **The expense of memory is explained completely and is a real deterioration.**
  The difference of 59 232 bytes is decomposed exactly: 4 arrays of 14 784 bytes of the payload
  each give 59 136, the remaining 96 bytes are the headers of the four arrays of
  24 bytes each. The prediction of the card (21 positions × 176 of the width × 4 bytes) agreed with
  the observation without a remainder.
- **The direction in time matched the hypothesis, but the amount is not established.**
  The factor removes exactly 14 784 computations of the exponent (4 updates × 3696
  elements). The measured 2.2079 ms give 149 nanoseconds per one removed
  exponent, which is an order of magnitude more than one exponent over a single-precision
  number costs. So the greater part of the measured difference is the noise of one
  run and not the removed arithmetic. What is asserted is the direction, not the amount.
- **The processor time is not evidence.** Its resolution here is
  15.625 ms, both arms gave exactly one count.
- **The order of the arms is pinned, A, then B.** There is one run, there are no repetitions, therefore
  no causality in time is declared, and the peak of the working set of the process is not divided
  by arms.
- **The training neither deteriorated nor improved.** It matched bit for bit, that is,
  the factor is numerically neutral on the checked path.

## The limitations and the candidate of a correction

Limitations:

1. There is one domain, and it is a very narrow one: one character of the sign of the result of a simple expression. A transfer is not
   proved.
2. There is one model: the vocabulary 256, one layer, the width 64, the width of the feed-forward
   layer 176, the length of the input 21. Other sizes were not checked.
3. The rule of the sign is not learned: 1 right training answer of 2 equals a constant
   answer. The general training goal remains open, and this experiment did not close it: it is
   about the cost of a training from this limited state.
4. The path of an inference without a training was neither checked nor sped up: the switch at
   the readings is off, no array is created there. The expenses of an unconditional cache at
   an industrial inference are not established by this experiment.
5. One run per arm, a fixed order, short times.

The candidate of a correction is recorded separately in `candidate.md` and briefly in the summary list
of the required changes. This is a candidate and not an edit of the product: the product code was not
changed, the product tests were not touched, the full cycle of integration was not passed.

## The actual counts, pins and raw artifacts

| What | Value |
|---|---|
| Pinning commit of the sources | fb9175cc752d41e1cb525e0609b7c96140940217 |
| Fingerprint of the tree of the sources | e448640bd1f2fe2c65adcc0b5ffcb02e7f5539e6 |
| Files in the closure | 36, all the fingerprints matched the table of the card |
| Files changed | 1 (`src/00.TensorCore/Core/TensorOps.cs`) |
| Common start of the family | `h64-silu`, the version v1, the fingerprint of the set e2119091142292b32aa457e7ac6691302b55e38f9f0ca97ecb8bde07a2bab4ee |
| Identifier of the topology | c8d4a2f9fc2a338c39618bd8f76146c799d99c5385b2e2629dce1bb2d19403e2 |
| Identifier of the setting of the adapters | 53ac9cf859c32cef6d478e08a9fc4f7ab4258700eb3208a77463f214ace02ee4 |
| Acquired row of the start | T+ |
| Step of the optimiser of the start | 400; for each arm 400 → 404 |
| Updates | 400 for the producer, 4 for each arm, in all 408 |
| Readings without a training | 8 for the producer, 16 for the consumer, in all 24 |
| Accesses to a teacher, to a model of quality, generations of pairs | 0, 0, 0 |
| Build | the development kit 10.0.302, the execution by the runtime 9.0.18, the target platform net9.0 |

The raw evidence lies next to this: `raw.json`: the full readings, including all 256
logits of each row of each reading; `per-row.csv`: the table of the rows;
`costs.csv`: all the measurements of the cost; `status.json`: the three statuses for a machine;
`candidate.md`: the candidate. The common start and its passport of the preparation lie in
`_shared-learned-starts/h64-silu/v1` and in `s0/SILU01-R1`; the claims of the start and
of the native entry are in the root of the experiment; the journals of the build and of the start are in `logs`.

Noted separately: before the only permitted start a check of readiness was performed in the draft directory
of the session (a build and the connectedness of the calls, without a single
update of the model). Its outcomes are recorded in `run-contract.md`. It does not enter the budget
and is not a proof of the hypothesis.
