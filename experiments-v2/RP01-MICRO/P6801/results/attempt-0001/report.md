# The step by which the position advances in the loader of pretraining data: windows that are "almost one and the same thing" against windows "in a row" (passport of the current experiment P68-PRIMARY-01, subcase 68.1)

In plain words: the loader of training data cuts the stream of tokens into windows. After
giving out one sample it shifts its reading position. In arm A the position
moves by one token: neighbouring windows repeat each other almost entirely. In
arm B the position moves by the whole length of the window: the windows go in a row and do not
overlap. The number of training updates in the arms is the same, four in each.
What changed is how much different text the training manages to see in these four
updates.

Domain: the programming language C#, the stream of pretraining tokens.
Executor: the model Opus 5, the maximum reasoning effort (requested as
`requested_model: opus`, `requested_reasoning_effort: max`; the actual name
of the model of the runtime is not disclosed by the platform, no guess is put down).
Checker: the check was not performed; an independent check of the result remains with
the parent architect at the acceptance.

execution_status: COMPLETED.

learning_validity: VALID_FOR_NAMED_UNIT. The unit of measurement is the loss per token on the
common exam, natural logarithms (nats) per token, 24 scored tokens in 6
windows. What receives the training is the four trainable arrays of the low-rank adapters
of the query and of the value inside the native transformer model
(`lora.block_0000.q_proj.lora_a`, `lora.block_0000.q_proj.lora_b`,
`lora.block_0000.v_proj.lora_a`, `lora.block_0000.v_proj.lora_b`). The raw
values: before the updates 6.765594 (the control, a separate unchangeable copy
of the initial state); after arm A 6.746507; after arm B 6.737085. The state
of the weights changed in both arms: the fingerprint of the state before the updates
`bb40855cfbdb7abf…` against `296550d410b520a0…` in arm A and `4fb3909f1b8f6b1f…`
in arm B, that is, the transition "zero to zero" is neither claimed nor used here.

hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: for the named unit (the loss per
token on the common exam) and the named coverage of the positions of the source. For a generalisation to
the full corpus, other window lengths and other shares of the training the conclusion is not proven.

Sources: the passport of the current experiment is lines 1–27 of the file
`docs/plans/replanning-possible-diffs/experimets/cards/P68-pretrain-pipeline.md`
(the card is not changed by a single byte, the fingerprint before and after the work matches:
`2bf73004ab4b1f5fe28a8bf46cb7738f864a9aecc8199e5ccd15bbd12a9714a1`, 112366
bytes); the raw readings are `environment.json`, `gold.json`, `before.json`,
`arms.json`, `after.json`, `metrics.json`, `status.json`, the directory `states/`,
the directories `A/` and `B/`, `source-pins.txt`, `one-factor.diff`, `byte-facts.txt`,
`build.log`, `run-stdout.log`, `run-stderr.log`; the only launch command is
`pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6801/Run-Experiment.ps1"`.
8 of the 8 planned training updates are completed, there were no errors of
saving; there are no unknown values in the readings.

## What was changed

The only factor is one line that advances the reading position in the loader
of training data, the file `02.DatasetPipeline/DataLoader.cs`, the method `NextBatch`,
line 55.

- Arm A is the original product code, called as it is: the class
  `DatasetPipeline.DataLoader`, the line `_pos++;`. Nothing was copied and nothing was
  edited.
- Arm B is a narrow copy of only this one file inside the directory of the experiment:
  `experiments-v2/RP01-MICRO/P6801/src/DataLoaderWindowStride.cs`, the line
  `_pos += _seqLen;`.

The exact difference of the copy against the product file is pinned in `one-factor.diff` and
checked by a reverse substitution: the explanatory block is taken out of the copy, the
added line that attaches the product namespace is deleted, the
namespace, the class and the constructor are renamed back, the step of the position
is returned to the product form; after this the copy matches the product
file line by line, 0 divergences. That is, besides the factor there are exactly four
technical differences without which two classes with one name could not have been compiled into
one assembly.

Where a lesson writes the skill and who reads it: a lesson is written by the native method of supervised
training `04.TrainingLoop/Trainer.cs`, the method `TrainSupervisedNextTokenStep`:
the forward pass, the cross-entropy, the backward pass, the limiting of the norm
of the gradient, the step of the AdamW optimizer. It changes the four trainable arrays
of the low-rank adapters of the query and of the value; the base weights of the model are frozen.
This state is read by the ordinary forward pass of the model at the exam and at the check
of the retention of the donor signs.

What is common in the two arms, because it is literally one and the same product code with
one and the same data: the builder of the set (`DatasetBuilder.BuildAsync`), the end-of-file
marker (the value 1), the shift of the target by one token to the right, the sorting of the shards
by ordinal, the donor byte tokenizer for 256 values without a repeated
training of the vocabulary, the initial state, the settings of the training (a constant rate
of 0.001, weight 1, the same trainable keys), the common exam. The fingerprints of the product
sources were pinned before the build and matched: the loader `b8c1891f419b1263…`,
the builder of the set `9de198e34cc8f914…`, the trainer `f62ac9a1085a855e…`.

## What it was checked on

The training set is two files in a fixed alphabetical order, written by the
host of the experiment itself with exactly the assigned bytes, without a byte order mark and without
a final line feed:

- `a.cs` = `class A{int F(){return 1;}}` (27 bytes, the fingerprint `f93d1c8ccc50d812…`);
- `b.cs` = `class B{int G(){return 2;}}` (27 bytes, the fingerprint `3858eeb3037fc5c8…`).

The exam is `c.cs` = `class C{int H(){return 3;}}` (27 bytes, the fingerprint
`1d7cc638fe587f20…`).

After the assembly of the shards by the native builder the actual training stream equals
the assigned one: the bytes of the first file, the end-of-file marker, the bytes of the second file,
the end-of-file marker; the length is 56 tokens, the shard `shard_0000.npy` has 240 bytes,
the fingerprint `a1f0f36cb9126498…`. The statement is checked by a comparison of the whole stream with
the assigned one and not by sampling. The exam stream is 28 tokens, the shard has 184
bytes, the fingerprint `712305f00229b49a…`.

The number of exam windows: the length of the exam, 28 tokens, is less than 33, therefore
all the whole windows with the step 4 are taken, there are 6 of them (the integer part of the difference of the length and one,
divided by 4). The reference was not padded. The reference is kept separately from the consumer, in
`gold.json`, and is used only for a comparison of an already obtained answer.

The initial state is the common trained start
`experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1`. The checks
of identity passed in the control and in both arms: the fingerprint of the weights matched the passport
(`8721dd57b11fa61b…`), the moments of the optimizer are loaded and withstood a reverse
export without divergences, the step of the optimizer is 400 as in the passport, the state
of the random number generator is restored with a check of the identity of the topology and
of the adapters. Every arm restored its own independent state; the reference
of the comparison is a separate unchangeable copy of the initial state. There was no training from zero
here.

The proof of an equal start: the fingerprint of the whole state of the weights before the updates
matched the control one in both arms:
`bb40855cfbdb7abf7135569ecfbbcde2d9bc8bb574ab5c787945ea979bfb9930`. This is exactly
why one measurement "before" on the control copy honestly serves as the value "before"
for both arms, and exactly why the first loss of the training matched in the arms to
the last digit (6.579848): their first window is one and the same, they begin to diverge
only from the second call to the loader.

The actual calls and presentations, checked by an assertion BEFORE any
update (the offsets and the shift of the target):

| Arm | Offsets of the windows | Text of the windows | Unique positions of the input | Unique positions of the target | Presentations of the target | Repeated presentations of the target |
|---|---|---|---:|---:|---:|---:|
| A | 0, 1, 2, 3 | `clas`, `lass`, `ass `, `ss A` | 7 | 7 (positions 1–7) | 16 | 9 |
| B | 0, 4, 8, 12 | `clas`, `s A{`, `int `, `F(){` | 16 | 16 (positions 1–16) | 16 | 0 |

Every native row of the input together with the last target was passed
to the training block as one sequence of 5 tokens; all 8 such
sequences are recorded in `arms.json`.

The planned and the actual budget:

| Item | Plan | Actual |
|---|---|---|
| Assembly of the common training shards | 1 | 1 |
| Calls to the loader per arm | 4 | 4 |
| Training updates, in all | 8 | 8 |
| Presentations of targets, in all | 32 | 32 |
| Forward passes of the exam per entity | no more than 8 | 6 control, 6 arm A, 6 arm B |
| Generations for the retention per arm | 2, one token each | 2, one token each |
| Forward and backward passes of the training | 8 | 8 |
| Build, seconds | no more than 600 | 80.2 the build of the host and 0.67 the assembly of the shards |
| Run, seconds | no more than 1200 | 9.97 |
| In all, seconds | no more than 1800 | 4.36 inside the program of the experiment |

The extra operations beyond the literal lines of the budget, named separately:

1. A second call of the native builder of the set, for the common exam stream.
   The line of the budget speaks of one assembly of the common training shards; the exam is assembled
   by the same builder and by the same rule of the end-of-file marker, so as not to repeat
   this rule by hand. Both arms read one and the same exam shard,
   therefore the equality of the conditions is not violated. This assembly adds no calls to the
   model.
2. Nothing more was executed beyond the budget: the dose of the calls to the model was
   not raised, there were no repeated runs, there was no picking of the number of the attempt.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---|---|---|---|---|
| Loss per token, the common exam, nats per token (24 tokens, 6 windows) | 6.765594 | 6.746507 | 6.765594 | 6.737085 | Arm A: minus 0.019086; arm B: minus 0.028509. Both improved; the improvement of B is approximately 1.49 times greater. The value "before" is common and is proven by the match of the fingerprint of the state |
| Unique positions of the target in the source, count | 0 | 7 | 0 | 16 | With the same 16 presentations B covered 2.29 times more different positions of the source |
| Repeated presentations of the target, count | 0 | 9 | 0 | 0 | In A nine of the sixteen presentations are a repeat of an already shown position; B has no repeats |
| Retention of the donor sign T1 (the row "C# result sign: 9-4 =" expects a plus), exact match | yes | yes | yes | yes | The sign acquired before the experiment is retained both times; the loss on the reference grew slightly: 1.347864 to 1.363024 in A and to 1.379176 in B |
| Donor row T2 (the row "C# result sign: 4-9 =" expects a minus), exact match | no | no | no | no | This row was wrong before the experiment too: the donor acquired only T1. Therefore the transition "no to no" proves nothing about the training and is recorded so |
| Step of the optimizer | 400 | 404 | 400 | 404 | Exactly four real updates per arm |
| Fingerprint of the state of the weights | `bb40855c…` | `296550d4…` | `bb40855c…` | `4fb3909f…` | The state really shifted in both arms, and it shifted differently |

The cost of a real training transition (four updates per arm):
arm A: 45.1 milliseconds by the clock, 46.9 milliseconds of processor time,
4 696 680 allocated bytes; arm B: 66.3 milliseconds by the clock, 15.6
milliseconds of processor time, 4 684 544 allocated bytes; the difference
B minus A: plus 21.2 milliseconds by the clock, minus 31.3 milliseconds
of processor time, minus 12 136 allocated bytes.

In separate lines:

- Time by the monotonic clock: arm A 45.1 ms; arm B 66.3 ms.
- Processor time of the process: arm A 46.9 ms; arm B 15.6 ms. The counter
  of the processor time of the process has, on an interval of the order of 50 milliseconds, a step
  of about 15.6 ms, therefore these two numbers are not a controlled comparison
  of the cost. Arm A went first and bore the initial compilation of the code into
  machine code; no control was set up for this. Therefore no conclusion is made about which arm is cheaper in
  processor time.
- Allocated bytes: arm A 4 696 680; arm B 4 684 544. The numbers are practically equal,
  which agrees with the equal number of updates.
- Peak of the working set of the process: 53 493 760 bytes. Peak of the paged memory:
  64 491 520 bytes. Total processor time of the process: 1593.75 ms.
- The layers of the model: one layer, four query heads, two key and value heads,
  the hidden layer 64, the intermediate layer 176, the context 64, the vocabulary 256.
- The levels Unit and Flow: not measured; what is trained in this mechanism is a native model with
  adapters, the levels of the architectural hierarchy do not take part here.
- The effort of preparation: there was no separate preparation in this experiment, a
  ready common trained start with 400 updates was used.

For a short panel: every actual answer and the reference.

The common exam, the loss per window (nats per token), the windows at the offsets 0, 4, 8, 12,
16, 20:

| Window | Input | Control before | A after | B after |
|---|---|---|---|---|
| 1 | `clas` | 6,579848 | 6,451982 | 6,466116 |
| 2 | `s C{` | 7,181060 | 7,171882 | 7,147174 |
| 3 | `int ` | 7,260650 | 7,260132 | 7,227176 |
| 4 | `H(){` | 6,584860 | 6,588579 | 6,576378 |
| 5 | `retu` | 6,172881 | 6,196948 | 6,185761 |
| 6 | `rn 3` | 6,814264 | 6,809523 | 6,819904 |

It is visible that the improvement is not uniform over the windows: both arms have windows where the loss
grew slightly: windows 4 and 5 in A, window 6 in B. This is recorded as it is, without
tailoring.

The retention of the donor signs, one generated token per row:

| Row | Reference | Control before | A after | B after |
|---|---|---|---|---|
| T1 "C# result sign: 9-4 =" | plus | plus, matched, loss 1.347864 | plus, matched, loss 1.363024 | plus, matched, loss 1.379176 |
| T2 "C# result sign: 4-9 =" | minus | plus, did not match, loss 2.428025 | plus, did not match, loss 2.360085 | plus, did not match, loss 2.370099 |

The saved states of the arms: `A/S1.weights.bin` (`bbc71625a4239b4e…`),
`A/S1.optimizer.bin` (`a37965be5785b3b4…`), `B/S1.weights.bin`
(`5e4283c86d4a4d7d…`), `B/S1.optimizer.bin` (`1693892b12284bc5…`). The files
of the state of the random number generator match in the arms (`46471795e76adde1…` in
both): this is expected and honest: the dropout equals zero, the training consumed
no random values, only the recorded number of the step changed.

## The gains and the deteriorations

The gains:

1. The coverage of the source. With the same 16 presentations of targets arm B covered 16
   different positions of the stream, arm A 7. This is a direct measurement and not an estimate.
2. The loss per token on the common exam. The improvement of B is greater: minus 0.028509
   against minus 0.019086 nats per token, that is, approximately 1.49 times. Per one
   update this is minus 0.007127 for B against minus 0.004772 for A.
3. The absence of repeats. In A nine of the sixteen presentations of the target are a repeated
   presentation of an already shown position; B has none of these. This is exactly the reason
   of the difference in the coverage at an equal number of updates.

The deteriorations and the price, right next to the gains:

1. The loss on the donor sign T1 grew in both arms, in B slightly more: 1.347864
   to 1.363024 in A and to 1.379176 in B. The exact match is retained both
   times, but the direction of the drift is visible, and in B it is greater. The explanation is simple: in
   the same four updates B pulls the weights towards a greater number of different new positions.
2. The time by the clock is greater in B: 66.3 ms against 45.1 ms. This is a measurement without a control
   for the initial compilation and the order of the arms, therefore it is not claimed
   as the price of the factor; all that is claimed is that the numbers are such.
3. The part of the stream that is not covered. In four updates both arms remained inside
   the first training file: A reached the target position 7, B reached 16 with the length of the stream
   56. The boundary between the files, that is, the end-of-file marker at position 27, is not crossed by either
   arm. Therefore no new effect of the boundary is named here,
   and none could have been measured.

An expectation is not called a result: everything listed above is measured numbers from
the raw readings and not an assumption about how a full corpus will behave.

## The limit of the conclusion and the candidate of a change

What the measurement proves:

- on the assigned data a step of the position by the whole length of the window gives, at an equal number
  of updates, a 2.29 times greater coverage of different positions of the source, 16 against 7, and
  zero repeated presentations instead of nine;
- on the common exam of 6 windows and 24 tokens the loss per token after four
  updates is lower in arm B: 6.737085 against 6.746507 at the common start 6.765594;
- both arms were really trained: the fingerprint of the state of the weights changed, the step
  of the optimizer grew from 400 to 404, the transition "zero to zero" was not used;
- the donor sign T1 acquired before the experiment is retained by both arms.

What the measurement did not do and what does not follow from it:

- this is not a measurement on a full corpus and not a run of the common dispatcher
  of pretraining: the training stream is 56 tokens from two short files, the exam is 28
  tokens from one file;
- four updates per arm are not a proof of the behaviour at a long
  training; the difference of 0.009422 nats per token is obtained on one pair of runs, without
  repeats and without an interval estimate;
- a window length of 1 analytically gives the same step in both arms, therefore a third
  training arm was not launched: this is an explanation and not a measurement;
- the boundary between the files was not checked by either arm, the effect of the boundary is not
  measured;
- the comparison of the cost in processor time and in clock time is not a controlled one, because
  the order of the arms and the initial compilation were not controlled; noise and the initial
  compilation are not explained without a control;
- a generalisation to other domains, other window lengths, another batch size and other
  models is not proven;
- a change of the measuring instrument is not called an improvement of the model: the instrument is one and the same in
  the control and in both arms, the definition of the loss is taken from the same native
  trainer.

The exact source method and the proposed transfer: the file
`02.DatasetPipeline/DataLoader.cs`, the method `NextBatch`, line 55. The proposal is
to make the step by which the position advances configurable, with a default value
equal to the length of the window, instead of a hard-wired step of one token. The detailed record
of the candidate, including the proposed form of the edit, the risks and the obligatory checks, lies
next to this report: `кандидат-переноса.md` (the candidate of the transfer). The main code is not changed automatically; the decision
is taken by the owner of the project. The common registry of transfers
`docs/plans/replanning-possible-diffs/required-changes.md` is not
touched by this experiment: uncommitted work of a parallel session lies there, and a record there
would have published somebody else's unfinished work. This is a recorded documentation debt.

No new runs were made for the sake of writing this report: all the numbers are taken from
the raw readings of the only attempt.

## The byte facts of the created files

The line endings were not normalized in any file: the bytes are pinned as they are, and
the fingerprints inside the readings are computed from these bytes. There is no byte order mark
anywhere, and there are no real trailing spaces, that is, a space or a tab before the end
of a line, anywhere: zero in all the files.

| File | Bytes | Pairs of a carriage return and a line feed | Lone line feeds | Byte order mark | Trailing spaces |
|---|---|---|---|---|---|
| `Experiment.csproj` | 5278 | 0 | 68 | no | 0 |
| `Program.cs` | 70255 | 0 | 1123 | no | 0 |
| `src/DataLoaderWindowStride.cs` | 5349 | 0 | 107 | no | 0 |
| `Run-Experiment.ps1` | 27645 | 0 | 454 | no | 0 |
| `results/attempt-0001/after.json` | 975 | 18 | 0 | no | 0 |
| `results/attempt-0001/arms.json` | 31784 | 975 | 0 | no | 0 |
| `results/attempt-0001/before.json` | 2230 | 49 | 0 | no | 0 |
| `results/attempt-0001/build.log` | 1120 | 18 | 0 | no | 0 |
| `results/attempt-0001/byte-facts.txt` | 2373 | 0 | 44 | no | 0 |
| `results/attempt-0001/environment.json` | 1728 | 18 | 0 | no | 0 |
| `results/attempt-0001/execution.claim` | 351 | 0 | 6 | no | 0 |
| `results/attempt-0001/gold.json` | 3759 | 208 | 0 | no | 0 |
| `results/attempt-0001/metrics.json` | 3261 | 64 | 0 | no | 0 |
| `results/attempt-0001/one-factor.diff` | 2397 | 0 | 35 | no | 0 |
| `results/attempt-0001/run-stderr.log` | 0 | 0 | 0 | no | 0 |
| `results/attempt-0001/run-stdout.log` | 1028 | 9 | 0 | no | 0 |
| `results/attempt-0001/source-pins.txt` | 3888 | 0 | 38 | no | 0 |
| `results/attempt-0001/status.json` | 4585 | 94 | 0 | no | 0 |

The source files of the host of the experiment are written with lone line feeds, exactly
as the product loader is written too: the file
`02.DatasetPipeline/DataLoader.cs` has zero pairs of a carriage return and 80 lone
line feeds. This is exactly why the narrow copy is comparable with the product file
line by line. The readings in the JSON format are written by the standard library and
therefore carry pairs of a carriage return and a line feed: these are bytes of the program, nobody
rewrote them. The file of attribute rules, `.gitattributes`, was not changed:
the pin of the directory is added by the parent at the boundary of the publication.

The binary files of the states (`A/S1.weights.bin` 320620 bytes, `A/S1.optimizer.bin`
7384 bytes, `B/S1.weights.bin` 320620 bytes, `B/S1.optimizer.bin` 7384 bytes),
the shards (`data/train-shards/shard_0000.npy` 240 bytes,
`data/exam-shards/shard_0000.npy` 184 bytes) and the text inputs (`a.cs`, `b.cs`,
`c.cs`, 27 bytes each, without a final line feed) have no notion of "line
endings"; their fingerprints are listed above and in `arms.json`.