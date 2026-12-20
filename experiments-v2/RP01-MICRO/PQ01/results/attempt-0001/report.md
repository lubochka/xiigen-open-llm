# POS-QUERY-SET-ONCE-01: the set of pairs of words of the request is assembled once per answer and not anew on each learned row

The subject of the training is the order of the parts of speech in a sentence (a narrow task of the domain "translation and language
wordings"). The trainable unit is `SemanticCompiler.PatternClassifier` of project 12, not the model
of the agent. A synthetic panel does not prove the quality of a real translation.
The executor: Claude Opus 5 in Claude Code, the working mode of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the unit is the memory of samples of the classifier
(the trainer `PatternClassifier.Train`, the reader `PatternClassifier.Predict` through the closed
distance `SequenceDistance`, the consumer `LlmIngredientLogicalUnits`); the raw files "before" and "after" are
the fields `answers_before`/`answers_after` and `memory_before_train`/`memory_after_train` in `A/arm.json`
and `B/arm.json`.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC` on the axis "how many bytes a panel of
32 readings of the trained memory allocates".

The sources: the card of the experiment
`../../../../docs/plans/replanning-possible-diffs/experimets/cards/POS-QUERY-SET-ONCE-01.md`;
the raw files `A/arm.json`, `B/arm.json`, `per-row.json`, `costs.json`, `verdict.json`; the sample
`fixture.json`; the journals `build-A.log`, `build-B.log`, `prepare.log`, `run-A.log`, `run-B.log`;
the receipts of the processes `process-receipts.json`; the only factor `one-factor.diff`.

## What was changed

At each comparison of the request with one learned row the original reader assembled **two** sets
of pairs of adjacent parts of speech anew: the set of the request and the set of the row of the memory. With this the request is one and the
same for the whole answer, and there are 128 rows of the memory, so the set of the request was assembled again 128 times per one answer.

The only factor of the arm "change": the set of pairs of the request is built once right after the check
"the memory is empty", and further the already ready set is passed into the comparison. The assembly of the set of a row of the memory,
the intersection, the union, the rule `union == 0 ? 0`, the order of the enumeration, the stability at equal
distances, the number of neighbours 3 and the vote did not change. The training, the fallback to rules and the very first
cold branch without a memory were not touched.

The comparison by the source: the pinned file matched the assigned Git fingerprint
`4d7a4c6ba2c9bb84bc915adebf7bd818135ebeba` (the commit of the core `d962f95805`), the copy of the arm "control"
is equal to the source byte for byte (`ccf8dd99d8e0…` in both), the difference of the two copies is exactly the factor shown
above and nothing more (`one-factor.diff`, two places).

```csharp
// it was: the distance itself assembled the set of the request on each learned row
private static double SequenceDistance(int[] a, int[] b)
{
    var bigramsA = new HashSet<(int, int)>();
    ...
    for (int i = 0; i < a.Length - 1; i++) bigramsA.Add((a[i], a[i + 1]));

// it became: the set of the request is ready before the enumeration and is passed inside
var queryBigrams = new HashSet<(int, int)>();
for (int i = 0; i < posSequence.Length - 1; i++) queryBigrams.Add((posSequence[i], posSequence[i + 1]));
...
private static double SequenceDistance(HashSet<(int, int)> bigramsA, int[] b)
```

## What it was checked on

The data are the native generator of examples of the same pinned file, the seed 42, 20 examples per
template, exactly 160 rows. The generator is executed **once** in the common preparation, both arms read one
and the same bytes (`fixture.json`, the fingerprint `a62864516bc0…`). The first 128 rows are the training, the last
32 the examination.

The composition of the sample, counted before the training and without a single answer of the classifier:

| What was counted | Training (128) | Examination (32) |
|---|---:|---:|
| Rows | 128 | 32 |
| Different sequences | 49 | 19 |
| Repetitions of rows | 79 | — |
| Different sets of pairs of adjacent labels | 49 | 19 |
| Rows whose sequence is literally in the training | — | **26** |
| Rows where both the sequence and the class match | — | **26** |
| Sequences with contradicting classes | 0 | — |
| Classes of the examination without a support in the training | — | 0 |

The constant label is chosen in advance by the majority of the training rows: this is the class "question
subject-predicate" (number 5, 19 training rows); a tie-break by the smaller number of the class was not
needed. Such a constant answer would give **1 right of 32**, and only in its own class.

In each separate process: an empty classifier with three neighbours → 32 answers before the training → exactly
one training on 128 rows → 32 answers after the training on the same rows. The actual budget
matched the assigned one: 1 generation, 2 trainings, 128 answers, 0 neural updates, 0 warm-ups,
0 repetitions, 0 additional calls of a difficult panel (`budget.json`).

Beyond the comparison one preflight build of both arms into a temporary directory outside
the repository is performed: it proved that both copies compile cleanly (0 warnings), did not create
the assigned directories of the build and did not perform a single training or answer; the temporary directory
is deleted, its absence is checked.

## What came out

### The training really took place

The memory was read directly through a closed field before and after the training, outside the measured parts:
in both arms **0 → 128** rows, the order of the rows and the labels matched the list given byte for byte
(the fingerprint `186baee96795c382…` is the same for the input of the training and for the memory, and the same in both arms).

| Indicator of the panel of 32 rows | Control (A) | Change (B) |
|---|---:|---:|
| Right before the training | 11 | 11 |
| Right after the training | **28** | **28** |
| Growth | +17 | +17 |
| Difference of the growths between the arms | — | **0** |
| Rows that became right | 19 | 19 |
| Rows that became wrong | 2 | 2 |
| Answers that changed | 22 | 22 |
| Different classes among the right ones after | 6 of 8 | 6 of 8 |
| A constant answer would give | 1 of 32 | 1 of 32 |

28 right ones against 1 right one of a constant answer and 6 different right classes: the result is not
explained by one learned label. The answers of the two arms matched row by row both before and after the training
(0 divergences of 32 in each panel).

### The main limitation of the conclusion: the gain rests on literal repetitions

| Group of examination rows | Rows | Right before | Right after |
|---|---:|---:|---:|
| The sequence is literally in the training | 26 | 9 | **26** |
| The sequence is not in the training | 6 | 2 | **2** |

The whole growth of +17 fell on literally familiar rows. On the six rows that were not in the training
the accuracy did not change, and both losses (the rows 11 and 21, both of the class "subject-object-
predicate") happened exactly there: before the training the rules answered rightly, the vote of the neighbours after
the training did not. This is a memory of learned templates and not a proved generalisation to new
sequences.

### The price of a reading of the trained memory

| Quantity | Control (A) | Change (B) | Difference |
|---|---:|---:|---:|
| The panel after the training: allocated, bytes | 3 050 752 | **1 799 040** | **−1 251 712 (−41.0 %)** |
| The same per one answer, bytes | 95 336 | 56 220 | −39 116 |
| The panel after the training: time, ms | 20.5231 | 16.0949 | −4.4282 (−21.6 %) |
| The panel after the training: processor time, ms | 31.25 | 15.62 | −15.62 (a step of the counter) |
| The panel before the training: allocated, bytes | 3 336 | 3 336 | 0 |
| The training: allocated, bytes | 2 072 | 2 072 | 0 |
| The training: time, ms | 0.6109 | 0.5236 | −0.0873 |
| Peak of the working set of the process, bytes | 35 950 592 | 34 705 408 | −1 245 184 |
| Garbage collections in all the measured parts | 0 / 0 / 0 | 0 / 0 / 0 | 0 |

The arithmetic agrees exactly. Over a panel of 32 answers the original reader assembles the set of the request
32 × 128 = 4096 times, the changed one 32 times; 4064 assemblies are saved. We divide the saved
1 251 712 bytes by 4064 and get exactly **308 bytes for one assembly of the set not made**. There
was not a single garbage collection in the measured parts, therefore these are pure allocations and not a consequence
of the collection.

## The gains and the deteriorations

**The gain is the main one and a measured one.** The reading of an already trained memory came to allocate 41 % less
memory with completely the same answers. The saving grows with the size of the trained memory: it equals
(the number of rows of the memory − 1) × 308 bytes for each answer.

**There are no deteriorations in quality, and there should be none.** The difference of the growths between the arms equals zero: this is
an expected result for a factor of the cost and not a failure. The answers, the order, the stability at equal
distances and the vote are preserved: this is confirmed by a row-by-row match of all 64 answers.

**Deteriorations and neutral shifts in the expenses.**

1. The panel before the training allocated exactly the same 3 336 bytes in both arms. This is a built-in
   check: the cold branch without a memory is not touched by the factor.
2. The training allocated exactly the same 2 072 bytes in both arms. The code of the training is the same byte for byte,
   and the counter confirmed this: the built-in negative control worked.
3. The processor time differs by one step of the counter (15.625 ms). This is the resolution of the timer
   of Windows and not a measured saving; no conclusion is drawn from it.
4. The peak of the working set is lower by 1 245 184 bytes. The quantity is a noisy one, one run is too few.
5. The gain in time (−4.43 ms per panel) is obtained by one pair of runs in the fixed order
   "the control, then the change". A stable speed-up is not proved by this: `observed_metric_success`
   and `causal_attribution` are separated on purpose.

## The limit of the conclusion and the address of the candidate

**What the measurement proves.** The training really filled the memory (0 → 128 rows, the order is preserved),
the answers after the training changed on 22 rows of 32 and became right on 19, over six different
classes, against one right one of a constant answer. With the same memory and the same answers
the only edit of the reading decreased the allocations of the panel of a trained reading by 41 %.

**What the measurement did not do.**

- The panel is not independent: 26 of 32 examination rows literally match the training ones, and the whole
  growth of the quality fell on them. A generalisation to new sequences is not shown: on the six
  unfamiliar rows 2 of 6 both before and after.
- These are synthetic templates of a markup of parts of speech and not an examination of natural
  translation divided by families. The quality of a translation was not measured here.
- The price of the two ways of reading is measured on 128 rows of the memory and short sequences.
  The behaviour on large memories, long sentences and a multithreaded access was not checked.
- The experiment does not switch the live union of answers: it uses another classifier of the rules,
  of project 29. A correction of the neural part of RP01 is not proved by this experiment.
- An assumption of ownership: during one synchronous answer the calling code does not change the sequence
  given and the arrays of the memory. An extension to a simultaneous change was not checked.

**An independent check was not performed.**

**The exact address of a future transfer**: the decision is with Luba, the product code was not changed by this experiment:
`12.SemanticCompiler/Translation/PatternClassifier.cs`, the method `Predict` and the closed method
`SequenceDistance`. The ready text of the edit lies next to this in `../../B/Native/PatternClassifier.cs`;
the analysis of the candidate is in `candidate.md`.

The environment: the development package `dotnet` 10.0.302, the runtime `net9.0` (the execution on .NET 9.0.18),
the wrapper is Python 3.14.7. Both builds went through without a single warning, all five child processes
ended with a zero code.
