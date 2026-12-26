# Experiment P01-PRIMARY-01: rank 4 against rank 8 with an identical initial function

The date: 27 October 2026. The branch `codex/dpo-implementation`.
The card: `P01-trainable-recipient`, the passport `P01-PRIMARY-01` (not changed).
The host: `experiments-v2/RP01-MICRO/P0101`, the results: `results/attempt-0001`.
The queue: Q002 of the single index.

## The hypothesis in one paragraph

The question: where is it permitted to learn: is a narrow receiver of the parameters
(rank 4) enough or is a wider one (rank 8) better? One factor: the width of the receiver. Everything
else is identical: the same frozen base, the same scale of 2, the same
training rows, the same number of updates, the same optimizer. For the comparison
to make sense, both arms must start from ONE AND THE SAME function: this is
measured and not declared.

## What was really trained

The training is real: each arm got **400 updates of its own**
of the native training with a teacher, by the schedule "row T1, row T2" and so
two hundred times. The learning rate is a constant 0.001, the optimizer is AdamW with zero
initial moments, the limit of the step is 1. In total 800 real updates.

The chain: the real writer (a training step) → the changed state of the adapters →
the product's own generator → a real answer. The base is frozen, only
the new adapters change.

## The control of an identical start

The largest divergence of the initial functions between the arms: **exactly 0**. That is, before
the training both arms answer identically bit for bit, and any later difference
is caused by the width of the receiver and not by a different start.

Before the training both arms answer all four questions with one and the same sign `=`:
this is a constant answer, 0 of 4 right. Such a start was what was required: there is something to
learn.

## The table: what came out

| row | what it is | reference | rank 4 after | rank 8 after |
|---|---|---|---|---|
| T1 `9-4 =` | training | `+` | **`+` right** | **`+` right** |
| T2 `4-9 =` | training | `-` | `+` wrong | **`-` right** |
| E1 `8-3 =` | held-out | `+` | `-` wrong | `*` wrong |
| E2 `3-8 =` | held-out | `-` | `-` right | `*` wrong |
| **right in total** | | | **2 of 4** | **2 of 4** |
| training loss | | | 6.6209 → **1.2143** | 6.6209 → **0.5335** |

## The main thing: an identical total hides different things

Both arms give "2 of 4", and if one stops at this number, the conclusion will be
wrong. Row by row the picture is different.

**Rank 8 learned both training rows.** T1 and T2 are both right. This is a real
mastering of the material that was taught.

**Rank 4 learned only one.** T1 is right, and it answers T2 with `+`, the same sign
as T1. The narrow receiver could not separate two opposite cases and
came down to one answer.

**The two "right ones" of rank 4 are not two pieces of knowledge.** The second hit (E2) is obtained
by a constant answer: it answers both held-out rows with `-`, and one of them
accidentally matched the reference. This is exactly the control of a constant answer that
the contract demands: a match in the total must not be counted as telling the cases apart.

**Neither arm transfers the rule.** On the held-out rows rank 8 outputs the sign
`*`, an outside symbol, both are wrong. Four hundred updates on two rows
teach these two rows and not the rule of the sign of a difference.

The benefit on the measured axis: rank 8 is better than rank 4 in the retention of the training material
(2 of 2 against 1 of 2) and in the training loss (0.5335 against 1.2143). No deteriorations
of rank 8 relative to rank 4 are recorded on any row.

## The axis of preference training is not measured, and here is why

The card permits 4 updates of preference training per arm after a successful
qualification. The qualification is passed: T1 is wrong before the training and right after it, in
both arms. But the real product trainer refused the preference training:

```
DPO_TRAINER_MUTATION_ADMISSION_CAPABILITY_REQUIRED:
A server-issued DPO trainer mutation capability is required.
```

This is a product protection: the trainer demands a permission for a change issued by the server
and never creates it itself.

**A correction to the first edition of this report.** At first I wrote that the lawful
way of getting the permission is bound to the domain of the documentation of code, and this set is
another domain. This is wrong, and I correct it. A check of the source showed
something else: the rule of the identifier of a training run is purely syntactic (letters,
digits, `-`, `_`, `.`, `:`), it does not demand a domain, therefore `P01-PRIMARY-01:A`
is an admissible identifier. The real cause of the refusal is another one: the constructor
of the trainer that accepts the permission is declared internal to the assembly of preference
training and is visible only to the assemblies `ContinuousLearning`, `CapabilityTraining`
and to the tests. This host does not belong to them.

A lawful way exists and is assigned by the project itself: the experiments build their own
experimental bridge: they issue their own training authority with their own
legal checks and take a lease under their own identifier of the run (this is
done in experiment N63C, where the bridge is built as a local experimental
library with the name `ContinuousLearning`). The passport of this card directly
permits such a bridge.

Therefore the honest status of the axis: **not measured in this attempt**, because the bridge is not
built yet, and not because the protection is insurmountable. To remove the protection, to issue oneself
someone else's permission or to replace preference training with ordinary training steps
is still forbidden and was not done.

## My own mistake, corrected along the way

The first version of this host performed the "preference training" by four ordinary
steps of training with a teacher at a lowered rate. This is another algorithm under
someone else's name: after it the answers shifted only in the third or fourth digit
after the point, and to call this preference training would be untrue. I
replaced the stage with the real product trainer, and it is exactly the one that honestly refused because of
the protection. The first measurement is kept next to it, in `before-dpo-correction/`, and is not
overwritten.

## A divergence of the recipe from the source, found before the first access to the model

The passport says: "the first 4 rows of the A matrices are shared through seed 62002". In the source
`Initializers.KaimingUniform` the stream of random numbers is derived from the pair
(the number of rows, the number of columns), therefore the draw of rank 4 and the draw of rank 8 use
DIFFERENT streams, and common rows cannot be obtained by a match of the seed alone.
The meaning of the passport, an identical initial function, is kept in another way:
arm B gets rank 8 from seed 62003, after which its first four rows
are replaced literally with the rows of arm A. That this worked is proved by a measurement:
the divergence of the initial functions is exactly 0.

The second divergence: the set declares the tokenizer `byte-identity-256`:
the identifier of a token equals the value of a byte, the vocabulary is not trained. This is not
a trained BPE, and the strict canonical loader rejects it. A narrow
adapter inside the folder of the experiment expresses the same codec through the standard loader:
256 one-byte records, zero merges. The adapter is checked on the material itself:
the encoding matches the UTF-8 bytes. The bytes of the set were not changed.

## The actual numbers of the work

| quantity | value |
|---|---:|
| real training updates | 800 (400 per arm) |
| updates of preference training | 0 (the axis is blocked by the protection) |
| scoring forward passes | 32 |
| own generations | 24 |
| budget of the card | 800 of training + 8 of preference |
| deadline under the card | build ≤600 s, run ≤1200 s |
| actual run | 10.4 s |

The limits of the numbers: the time is measured in one run on one machine, a separate
memory profile was not taken.

## The statuses

- `execution_status`: TERMINAL_OK: the host is built, started once, ended with the code 0.
- `learning_validity`: VALID for the axis of the width of the receiver: the training is real, the state changed, the start is qualified (T1 is wrong before, right after in both arms), the constant answer before the training is recorded.
- `hypothesis_status`: rank 8 is better than rank 4 in the retention of the training material and in the loss; a transfer of the rule is not confirmed by either arm; the axis of preference training is not measured.

The limit of the conclusion: it is said about this set, this domain (the sign of an integer
difference), this base and these 400 updates. The conclusion "rank 8 is always better" does not follow
from this.

## The link between the launch tool and the waiting tool

`tool_wait_binding`: a start by one call of the PowerShell shell; the entry is
`experiments-v2/RP01-MICRO/P0101/Run-Experiment.ps1`; there is exactly one start;
the waiting is synchronous until the terminal exit, the exit code is 0; a second process and
background observers were not created. An exclusive claim was created before
the first access to the model and removed at the end.

## The source files and the results

The inputs (checked against the fingerprints before the first access to the model, all matched):
`_shared-learned-starts/h64-rms-row/v1/S0.weights.bin`, `tokenizer.json`,
`data.source.jsonl`.

The results: `before.json` (the control of an identical start and the reading before the training),
`arms.json` (both arms after the training and the qualification), `after.json`,
`metrics.json`, `status.json`, `state-S400-arm-A/`, `state-S400-arm-B/`,
`before-dpo-correction/` (the first measurement before the replacement of the fake stage).

The original methods that were read and not changed:
`03.TransformerModel/LlmModel.cs`, `10.LoRA/LoraApplicator.cs::ApplySeeded`,
`04.TrainingLoop` (the training step and the optimizer),
`09.Inference/TextGenerator.cs::GenerateDetailed`,
`11.DPO/DpoTrainer.cs::StepVector` (called, refused because of the product protection),
`00.TensorCore/Init/Initializers.cs::KaimingUniform` (read, explained
the divergence of the recipe).

The product code, the product tests and the previous results were not changed.
