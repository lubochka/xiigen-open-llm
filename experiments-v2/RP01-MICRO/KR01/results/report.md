# KN-ROUTER-LEARNED-KEY-01: the reader began to write the names of technologies in the same way as the lesson recorded them

The topic of the training: orchestration (in the card it is denoted by the number seven, `D07`); the contexts
of the routes are "code" (`code`) and "documentation" (`docs`).
The executor: Claude Opus 5 in Claude Code, the working mode of the session.
Checker: the check was not performed.
execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`; the unit is the memory of the profiles of the router
(the trainer `RoutingProfileTrainer.Train`, the reader `BaselineKeywordCandidateGenerator.ScoreAsync`,
the consumer `TrainableRoutingFlow.RouteAsync`); the raw data "before" and "after" are the fields `before` and
`after` in `A.json` and `B.json`.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: on the axis "how many of the four assigned
queries got the right route".
The sources: the card of the experiment
`../../../../docs/plans/replanning-possible-diffs/experimets/cards/KN-ROUTER-LEARNED-KEY-01.md`;
the raw files `A.json`, `B.json`; the logs `A-build.log`, `B-build.log`, `A-run.log`, `B-run.log`;
the command is `Run.ps1` next to the arms. The completed trainings are recorded separately from the expenses;
there are no arms that were not performed.

## What was changed

The lesson records key words into the memory of the route and in the process **brings the spelling to
a single form**: `C#` becomes `csharp`, `.NET` becomes `dotnet`, then everything goes to lower
case. This is done by the trainer `RoutingProfileTrainer.ExtractKeywords`.

The reader `BaselineKeywordCandidateGenerator.ScoreAsync` built the string of the query **only** in
lower case, without these two replacements. Therefore the notation `C# .NET` in a query did not match
the learned key `csharp`, and a part of the already recorded knowledge was not found.

The only factor: in the arm "change", before the conversion to lower case,
**exactly the same two replacements are added, in the same order**. The thresholds, the substring comparison, the profiles,
the weights, the data and the consumer did not change.

- The arm "control" (A) is the present reader.
- The arm "change" (B) is the same line plus two replacements:

```csharp
var text = $"{request.OriginalPrompt} {request.TaskSlice} {request.RequiredDirection} {request.DomainHint}"
    .Replace("C#", "csharp", StringComparison.OrdinalIgnoreCase)
    .Replace(".NET", "dotnet", StringComparison.OrdinalIgnoreCase)
    .ToLowerInvariant();
```

A comparison of the two copies showed exactly this difference and nothing more: `diff -r A/src B/src`
printed only four lines in the file of the reader.

## What it was checked on

Two lessons, one presentation each:

| Order | Query of the lesson | Chosen route | Rejected one |
|---|---|---|---|
| 1 | `C# .NET` | `code` | `docs` |
| 2 | `manual guide` | `docs` | `code` |

The four tasks of the panel: `C# .NET` → `code`; `.NET C#` → `code`; `csharp dotnet` → `code`;
`manual guide` → `docs`. A hint of the topic and a direction were not set either in the lessons or in
the panel: their bonus would have hidden the loss being checked.

The initial state of each process is an empty dictionary of profiles, set explicitly. In each
process: four answers before the training, one training on two lessons, the same four answers
after.

The budget matched the assigned one: **2 trainings, 4 presentations of the training rows, 16 readings
of a route** (one training, two rows and eight readings per arm). The recording of decisions,
the wrapper of the flow, the preference training and repetitions were not called. Beyond the comparison
one preflight build of both arms was performed into a temporary directory outside the repository: it proved
that both copies compile cleanly, did not create the assigned build directories and did not
perform a single training or reading; its temporary folder is deleted, its absence
is checked.

## What came out

### Each actual answer

| Stage | Query | Expected | Control: answer | Control: right | Change: answer | Change: right |
|---|---|---|---|---|---|---|
| before the lessons | `C# .NET` | `code` | refusal (edge of knowledge) | no | refusal (edge of knowledge) | no |
| before the lessons | `.NET C#` | `code` | refusal | no | refusal | no |
| before the lessons | `csharp dotnet` | `code` | refusal | no | refusal | no |
| before the lessons | `manual guide` | `docs` | refusal | no | refusal | no |
| after the lessons | `C# .NET` | `code` | **refusal** | **no** | **`code`** | **yes** |
| after the lessons | `.NET C#` | `code` | **refusal** | **no** | **`code`** | **yes** |
| after the lessons | `csharp dotnet` | `code` | `code` | yes | `code` | yes |
| after the lessons | `manual guide` | `docs` | `docs` | yes | `docs` | yes |

### The summary indicators

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right answers of four | 0 | 2 | 0 | **4** | Two notations where the technology is written as `C#`/`.NET` are no longer lost |
| Refusals "edge of knowledge" of four | 4 | 2 | 4 | **0** | The control does not make a mistake but refuses to answer |
| Wrong routes of four | 0 | 0 | 0 | 0 | Neither arm chose the other route |
| Confidence on `C# .NET` | 0.010 | 0.200 | 0.010 | **0.440** | The threshold of the routing is 0.40; 0.200 is below it, 0.440 above |
| Matches of a key on `C# .NET` | 0 | 0 | 0 | **2** | Two learned keys instead of zero |
| Learned keys of the route "code" | — | `csharp`, `dotnet` | — | `csharp`, `dotnet` | They match |
| Learned keys of the route "documentation" | — | `guide`, `manual` | — | `guide`, `manual` | They match |
| Size of the learned state, bytes | — | 426 | — | 426 | The memory did not grow |
| Layers of the model | 0 | 0 | 0 | 0 | There are no weights of a neural network here |
| Levels of the unit / the flow | 1 / 1 | 1 / 1 | 1 / 1 | 1 / 1 | One local counter and one flow |

**The trained states of the two arms matched completely**: identical profiles, identical
keys, an identical size. The answers before the training in the two arms matched character by character too.

### The price of the transition, in training and in reading

| Quantity | Control | Change | Difference |
|---|---:|---:|---:|
| Training, time, ms | 6.1373 | 3.5537 | −2.5836 |
| Training, processor time, ms | 0 | 0 | 0 |
| Training, allocated by the thread, bytes | 10 984 | 4 440 | −6 544 |
| Heap before / after the training, bytes | 725 144 / 733 112 | 733 112 / 733 112 | — |
| The peak of the working set of the process, bytes | 27 594 752 | 27 414 528 | −180 224 |
| Reading before the lessons: time / allocated / processor | 72.0073 ms / 16 400 B / 62.5 ms | 53.1761 ms / 24 344 B / 46.875 ms | — |
| Reading after the lessons: time / allocated / processor | 3.6600 ms / 8 200 B / 0 ms | 1.8921 ms / 8 200 B / 0 ms | — |

## The gains and the deteriorations

**The gain, the main and measured one.** Knowledge that was already recorded began to be found: two queries
where the technologies are written as in natural speech (`C# .NET`, `.NET C#`) passed from a refusal to
the right route. 2 of 4 right answers against 4 of 4 with a completely identical
trained memory. This is a correction of **the reading of an already recorded key** and not a new training and
not a new ability to choose routes.

**There are no deteriorations in quality.** The route `docs` is preserved, the already canonical spelling
(`csharp dotnet`) works in both arms, neither arm output the other route.

**Deteriorations and neutral shifts in the expenses.**

1. The change adds two string replacements to each reading. This is a real additional
   work, but at this size it does not stand out from the error: after the training both arms
   showed an identical 8 200 allocated bytes, and before the training the arm with the change
   allocated 7 944 bytes more. The program uses an inexact counter of allocations
   (`GC.GetTotalAllocatedBytes(false)`) that grows in steps, therefore the price of the two replacements
   is not measured here but drowned in the step of the counter.
2. The training time and the allocations around the training differ (−2.58 ms and −6 544 bytes), although
   **the code of the training in the two arms is identical byte for byte and the factor does not concern it at all**. This is
   a built-in negative control: on these axes at such a size the difference is not
   attributed to the factor.
3. The first reading in each process takes tens of milliseconds: this is the just-in-time compilation
   and not the price of the replacements.
4. The peak of the working set in the change arm is 180 224 bytes lower; the quantity is noisy, no conclusion is drawn
   from it.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** The training really took place: before the lessons both arms
refused to answer all four queries (a confidence of 0.010, not one key), after
two lessons both recorded identical profiles. With an identical memory the only difference
in the spelling of the query by the reader moves two answers from a refusal to the right route.
The threshold is visible in the numbers: without matches of a key the confidence of 0.200 is below the threshold of 0.40 and the answer
becomes a refusal; with two matches the confidence of 0.440 and the gap of the scores of 2 are above
the minimum of 0.05, the route is output.

**What the measurement did not do.**

- The panel of four rows is not an independent check: `C# .NET` and `manual guide` match two training queries
  word for word, `.NET C#` is their rearrangement, `csharp dotnet` is the
  canonical spelling of the same words. Not one row introduces a new semantic family,
  therefore a wide generalisation is not proved.
- A constant answer "code" would give 3 of 4 on this panel. The control with its 2 of 4 is below this
  line, the change with 4 of 4 is above. An important reservation: the two misses of the control are refusals
  to answer and not mistaken routes.
- The price of the two replacements on a large number of readings and on long queries is not measured.
- Two routes and two lessons are checked; the behaviour with many routes, a hint of the topic and
  a set direction was not checked.

**An independent check was not performed.**

**The exact address of the future correction**, for a decision of Luba; the product code was not changed by this
experiment: `26.TrainableRouter/Training/BaselineKeywordCandidateGenerator.cs`, the method
`ScoreAsync`, the only line that builds `text`: add before the conversion to
lower case exactly two replacements, in the same order as in the trainer: `C#` → `csharp`,
`.NET` → `dotnet`, both case-insensitive. The ready text of the edit lies next to it in
`../B/src/BaselineKeywordCandidateGenerator.cs`; the analysis of the candidate is in `candidate.md`.

The raw files: `A.json`, `B.json`; the logs of the build and of the run are in the same directory. The environment:
`dotnet` 10.0.302, the working environment `net9.0`, the shell `pwsh` 7.6.7. Both builds passed without
a single warning, both runs ended with a zero code and an empty output.
