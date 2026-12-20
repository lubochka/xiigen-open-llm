# A correction of the evidence boundary: what is measured in the receipt of the additional check and what equals zero by construction

This is a correction of the evidence boundary to the receipt of the additional check of the omitted stretch
of the eighth experiment (the directory of the receipt
`experiments-v2/RP01-MICRO/P0801/results/attempt-0001/consumer-completion-0001`).

The document is added and rewrites nothing. The historical bytes of the run
remained as they are: the source of the host of the additional check
(`experiments-v2/RP01-MICRO/P0801/consumer-completion/Program.cs`), the receipt
(`receipt.json`), the acceptance document (`status.json`), the report (`report.md`) and
the logs of the run (`run.log`, `build.log`, `host.log`) did not change.

The conclusion of the run does not change: the consumer is really executed, all eight outputs
agreed, the trained state did not shift. The result
`CONSUMER_ROUTE_EXECUTED_AND_MATCHED` remains in force. Corrected is not the conclusion but
which numbers exactly have the right to be called a proof of this conclusion.

## 1. What exactly is corrected and why it matters

There are two different zeros, and in the receipt they stand side by side as if they were the same.

**A zero because it was counted.** A counter was set up, it observed real
events, the events did not happen even once. Such a zero carries information about the run: it
could have turned out different and would have shown this. If the continuation had suddenly made
a superfluous forward pass, the counter of the forward passes of the continuation would have become one and
the divergence would have been seen.

**A zero because it cannot be otherwise.** The value comes from a field to which
nobody assigns anything, or from a literal written directly into the source.
Such a zero carries no information about the run at all: it would have been exactly the same if
the run had broken, if it had trained a model, if it had not been started at all.

The danger is in the neighbourhood. In the section of the calls of the receipt (`calls`) the structural zeros
stand in one list with real counters, in the same form. The reader
honestly concludes that all these numbers were counted by observation, and considers
the proof "there were no updates" stronger than it really is. This is the same
class of defect that the whole current audit repairs: **a number that by
construction cannot turn out different is written next to real measurements
as a measurement**.

The statement "no training took place" itself is proved, but by other
evidence, listed in section 5 of this correction, and not by these zeros.

## 2. The exact list of the fields that are a structural zero and not a measurement

The common source for most of the rows below is the field of the count of the updates of the optimizer
`_updates`, declared in `consumer-completion/Program.cs` at line 108. To this
field **no value is assigned anywhere**: in the whole file it is only compared
and substituted into a text. This was confirmed by the compiler itself at the build: the log of
the build `build.log`, line 15:

```text
Program.cs(108,24): warning CS0649: Field 'Program._updates' is never assigned
to, and will always have its default value 0
```

| What is recorded | Where this is seen | Where the value comes from | File and line of the source |
| --- | --- | --- | --- |
| The count of the updates of the optimizer in the section of the calls of the receipt (`calls.optimizer_updates`) | `receipt.json` | the never assigned field `_updates` | `Program.cs`, line 509 (the declaration of the field is at line 108) |
| The count of the updates of the optimizer in the acceptance document (`actual_counts.optimizer_updates`) | `status.json` | the same never assigned field `_updates` | `Program.cs`, line 848 |
| The added updates in the section of the origin (`parent_lineage.additional_updates_here`) | `receipt.json` | the same never assigned field `_updates` | `Program.cs`, line 453 |
| The backward passes in the section of the calls of the receipt (`calls.backward_calls`) | `receipt.json` | the literal `0` written directly into the source | `Program.cs`, line 510 |
| The backward passes in the acceptance document (`actual_counts.backward_calls`) | `status.json` | the literal `0` written directly into the source | `Program.cs`, line 848 |
| The phrase of the report about the actual dose: "…random choices 8, updates 0" | `report.md`, line 67 | a substitution of the never assigned field `_updates` | `Program.cs`, line 778 |
| The phrase of the report about the step counter: "additional updates zero, backward passes zero" | `report.md`, line 27 | prose written directly into the source, without a substitution of any counter | `Program.cs`, line 732 |
| The line of the log of the run: «после работы: … обновлений 0» (after the work: … updates 0) | `run.log`, line 25 | a substitution of the never assigned field `_updates` | `Program.cs`, line 419 |

What is **not in this list and must not be in it**:

- The planned value of the updates in the subsection of the plan (`calls.planned.optimizer_updates`)
  is taken from the constant of the plan `PlannedUpdates` (`Program.cs`, line 100).
  This is the plan, it honestly lies in the subsection `planned` and does not call itself
  a measurement.
- The running totals of the backward passes and updates
  (`cumulative_counts.total_backwards` and `cumulative_counts.total_updates`,
  both equal 4) are taken from real quantities of the parent attempt
  (`Program.cs`, lines 524 and 525). These are transferred measurements of the parent and not
  zeros of the additional check.

An additional observation of the same class found in this check: the equality
to zero of the count of the updates also takes part in the computation of the result of the run itself:
`Program.cs`, line 437, the term `_updates == 0` in a long condition that
chooses between `CONSUMER_ROUTE_EXECUTED_AND_MATCHED` and
`CONSUMER_ROUTE_NEEDS_FIX`. This term is always true and therefore adds no distinguishing
force to the result. The neighbouring term `_decodeForwards == 0` in the same
line, on the contrary, is real: the count of the forward passes of the continuation is accumulated from
observations and could have turned out nonzero.

## 3. Why these zeros are structural

In the host of the additional check there is not a single step of the optimizer and not a single backward
pass: not "they did not happen" but **there is nowhere for them to happen**:

- The optimizer is created (`Program.cs`, line 303), and the portable state
  of the parent attempt is loaded into it (lines 304–308), but in the whole file
  it is accessed exactly twice: the loading of the state (line 308) and the unloading
  of the state for the comparison (line 402). The method of the step of the optimizer is not called
  anywhere.
- There is not a single call of a backward pass in the file: a search over the text of the source gives
  zero matches for the call `Backward(`. The words "backward passes" occur
  only where the quantities of the parent attempt are transferred.
- Consequently there is no path by which the count of the updates or the count of the backward passes
  could grow. The zero here is not a result of an observation but a property
  of the construction of the host.

This, by the way, is exactly the reason why the compiler issued a warning about
a field that is never assigned: it saw the same thing that is described above.

## 4. The check at line 417 cannot fire

A hard check stands in the source (`Program.cs`, lines 417–418):

```csharp
if (_updates != PlannedUpdates) // There must be zero updates.
    throw new InvalidOperationException("R28S1_UPDATES_NOT_ZERO:" + _updates);
```

On the left is a field to which nobody assigns a value, that is, a constant zero.
On the right is the constant of the plan `PlannedUpdates`, equal to zero (`Program.cs`,
line 100). The condition is always false, the exception cannot be thrown at
any outcome of the run. **This is a tautology: the check checks nothing and
cannot serve as a proof.**

For comparison, the neighbouring check at line 415 is real:

```csharp
if (momentsAfter.Step != ExpectedOptimizerStep) // The step counter must stay 404.
    throw new InvalidOperationException("R28S1_OPTIMIZER_STEP_MOVED:" + momentsAfter.Step);
```

Here the left part is obtained by unloading the state of the optimizer after the whole work
(line 402). It could have turned out different, and then the run would have failed. It is exactly this
check, and not the tautology at line 417, that carries the evidential load.

## 5. By what the conclusion "the state did not change" is really proved

Below are listed exactly those quantities that were really observed, with their
values from the receipt.

**The step counter of the optimizer before and after.** Before the work the state of the parent
is loaded and the step counter is checked for equality to 404 (`Program.cs`, lines
306–307). After the whole work the moments are unloaded anew (line 402) and the counter
is checked again by a hard check (lines 415–416): it remained **404**. In the receipt
this is the section of the origin: `optimizer_step_before` 400, `optimizer_step_after`
404, `optimizer_step_after_completion` 404.

**The fingerprint of the trainable arrays before and after.** It is computed over the arrays themselves
(`Program.cs`, lines 313 and 404), both times it gave one and the same value:

```text
37e94d41663ddd6a6df7c570c14ebb665d3b8b6fd4f947e22f2a6805ea387416
```

**The fingerprint of the frozen arrays before and after.** It is computed in the same place (`Program.cs`,
lines 314 and 405), both times one and the same value:

```text
7a3fef561118070b2a69dc9374bdd3d0a7113187180cfcfdc07f14554934d1ed
```

**The bytes of the checkpoint in memory before and after, and their match with the saved
file.** They are computed over the content of the model in memory (`Program.cs`, lines 315 and
406), both times they gave one value, and it matched the declared fingerprint of the file
of the weights `S1.weights.bin`:

```text
d4817625ffcd3d5cb5939d2793731881393dd814050f0d9fff6f0585647b1e78
```

**The bytes of the moments of the optimizer after the work and their match with the saved
file.** The unloaded moments gave a fingerprint that matched the declared
fingerprint of the file of the moments `S1.optimizer.bin`:

```text
7b35c9cf47f601f76d98e6cb8e4fc34a870ef35a5fd1ccc84c2e321f7d458aff
```

**The fingerprints of the three files of the state before the reading and after the whole work.** Each file
was checked separately: first the declared fingerprint was compared with the actual one
(`Program.cs`, lines 168–175), then the fingerprint was recomputed after the work
(lines 410–414). All three matched before and after:

| Role of the file | Path | Fingerprint before the reading and after the work |
| --- | --- | --- |
| weights | `results/attempt-0001/S1.weights.bin` | `d4817625ffcd3d5cb5939d2793731881393dd814050f0d9fff6f0585647b1e78` |
| moments of the optimizer | `results/attempt-0001/S1.optimizer.bin` | `7b35c9cf47f601f76d98e6cb8e4fc34a870ef35a5fd1ccc84c2e321f7d458aff` |
| the snapshot of the generator of random numbers | `results/attempt-0001/S1.rng.json` | `fd5ebc3cc4be30392246ed07eed86c10dd97b1320a3e3ddf6a8e555c228d206e` |

These five groups of observations are enough. If a training had taken place, the step
counter would have shifted, or the fingerprints of the trainable arrays would have diverged, or the
bytes of the checkpoint would have diverged. Not one of these observations depends on the never assigned
field of the count of the updates.

## 6. Which counters of the receipt remain honest measurements

There is no need to touch or re-explain these counters: they are accumulated from real
observations inside each output (`Program.cs`, lines 600–603), and any
deviation would have been seen in them.

| Counter | Where it is seen | How it is accumulated | Observed value |
| --- | --- | --- | --- |
| Generations | `calls.generations` | increased by one at each output, `Program.cs`, line 600 | 8 |
| Forward passes of the prefill | `calls.prefill_forward_calls` | summed from the quantity returned by the generation itself, `Program.cs`, line 601 | 8 |
| Forward passes of the continuation | `calls.decode_forward_calls` | summed from the quantity returned by the generation itself, `Program.cs`, line 602 | 0 |
| Calls of the function of choosing the character | `calls.sampler_invocations` | summed from the difference of the counter of the wrapper before and after the output, `Program.cs`, lines 596, 599, 603 | 8 |

The count of the forward passes of the continuation should be noted separately: it also equals zero, but
this is a **zero of the first kind, a counted one**. It is summed from eight real
observations, each of which returned zero, and if even one had returned more,
the number would have become nonzero. This is exactly how a conscientious zero in
a receipt must look; the difference from the zeros of section 2 is best seen here.

## 7. A candidate of an improvement for the future, not applied now

Two corrections of the source are possible, both equivalent in essence:

1. **Assign the count of the updates from a real point of observation**: for example,
   take the difference of the step counter of the optimizer before and after the work, that is,
   a quantity that really could turn out nonzero. Then the number in the
   receipt will become a measurement, and the check at line 417 will stop being
   a tautology.
2. **Rename the field and the fields of the receipt so that the name itself says "zero by
   construction"**: for example, name them so that it is clear: in this host there is
   no path of an update. Then the number will remain structural but will stop
   passing itself off as a measurement.

**Why neither of them is applied now.** An edit of the source without a rebuild
would have separated the text `Program.cs` and the binary file that really produced
this receipt: the reader would see a source that the run did not execute, and this
would be a defect of honesty worse than the one being corrected. And a rebuild with a restart
would have required a second run beyond the assigned dose of eight generations, that
is, an expense that is not allotted to this work. Therefore the only
way that breaks nothing is chosen: to leave the historical bytes untouched and by a separate
document to narrow what these numbers prove.

## What was not changed by this correction

- The source of the host of the additional check `consumer-completion/Program.cs` did not change.
- The receipt `receipt.json`, the acceptance document `status.json`, the report `report.md`,
  the logs `run.log`, `build.log`, `host.log` did not change.
- The run was not restarted, the build was not repeated.
- The product, the historical files of the eighth experiment and the card of the experiment were not touched.
- No records were made into the version control system by this work.
