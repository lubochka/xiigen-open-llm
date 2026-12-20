# A reuse of the norm of the query in a search over the graph of neighbours

The experiment "HNSW-QUERY-NORM-REUSE-01", the run `run01`, 23 October 2026.

## What was checked

When the nearest-neighbour unit learns, it puts each lesson into an index
over a small-world graph. The insertion of one lesson looks for its place: three methods
of going round the graph, the greedy descent, the search of a layer and the choice of neighbours, compare
the vector of the lesson with all the candidates through the cosine. The original calculation of the cosine
adds up three sums in one loop: the scalar product, the squares of the first
vector and the squares of the second. The first vector is the query itself, and it does not change
within one call of a method of going round. That is, the sum of its squares is computed
anew as many times as there were comparisons.

Exactly one change was checked: compute the sum of the squares of the query once
per call of a method of going round and pass it ready into the calculation of the cosine. Everything
else is kept without changes: the scalar product, the norm of the stored
vector, the single precision, the threshold of a small denominator, the order of the candidates,
the sorting, the width of the search, the seed of the randomness.

## How this was checked

The student is the real nearest-neighbour unit of the project (`KnnLogicalUnit`)
and not an artificial blank. The topic of the training is translation from English into
Russian, short technical instructions. The unit learns in its ordinary way:
its own vocabulary for splitting words is trained, an index over a graph is built, each
lesson is put into it by a call of the insertion. The answers are read by the same real
path of execution of the unit: the input → the trained splitting → the vector → the search over
the graph → the answer of the nearest example.

The two arms are two separate copies of the source code in their own directories, built
into two separate applications and started as two separate processes, one
after the other. Arm A is the original calculation. Arm B is the same plus the only
change. The bytes of all ten sources and three data sets are taken from
the pinned snapshot of the repository `fb9175cc752d41e1cb525e0609b7c96140940217`
and compared by the fingerprint of the object before any edit; all thirteen matched.

Each arm goes through two panels. The warm panel: training on the first four
lessons and twenty four readings. The main panel: a new training on all
eight lessons and the same twenty four readings. The main panel is
a rebuilding of the memory from scratch on an extended set and not a continuation from
a saved point.

## The training really took place

This is the main condition: without a real training it is senseless to measure
the expense.

| Check of the training | Requirement | Arm A | Arm B |
|---|---|---|---|
| Different right complete answers on the warm panel | not fewer than two | 4 | 4 |
| New right exact answers after the extension | not fewer than one | 4 | 4 |
| Number of lessons in the index | 4 → 8 | 4 → 8 | 4 → 8 |

Four different right answers after four lessons are above the constant
answer, which would give one of four. Four new right exact
answers after the extension are a reading of material that was not in
the memory of the unit at all before the extension: the words «загрузи изображение» (load the image), «скачай пакет» (download the package),
«сохрани черновик» (save the draft), «архивируй журнал» (archive the journal) appeared only with the lessons from the fifth
to the eighth.

## The memory of the two arms matched exactly

One may claim "the same memory cost less" only with a proved
match of the memory itself. It is proved:

- the fingerprint of the saved index matched on both panels: after four
  lessons `8513b90d12…`, after eight `f99a0382…`, one and the same value
  in both arms;
- all twenty four answers matched character by character, together with the bit
  representation of the confidence, the list of the evidence and the warnings;
  zero divergences of twenty four on each panel;
- the description of the model matched in all meaningful fields; only two
  fields of the expense differ, the training time and the number of allocated bytes, and they are shown
  separately and not as a sign of a match;
- the number of comparisons of the cosine inside each insertion is identical in both arms:
  0, 2, 4, 6, 8, 10, 12, 14. So the graph was built identically and one and
  the same was compared.

## How much arithmetic is really removed

| Work on the norm of the query on the main panel | Arm A | Arm B | Difference |
|---|---:|---:|---:|
| Constructions of the sum of the squares of the query | 56 | 14 | −42 (−75 %) |
| Added elements of the vector | 3584 | 896 | −2688 (−75 %) |

Arm A builds the sum anew for each comparison, there are fifty six of them. Arm B
builds it once per entry into a method of going round, there are fourteen of them. This is counted
by the actual counters of the path passed and not measured with a stopwatch: what we have before
us is the arithmetic of the removed work and not the time of the processor.

## The measured expense: there is no gain, and the cause cannot be attributed

| Expense of the main panel (eight lessons) | Arm A | Arm B | Difference |
|---|---:|---:|---:|
| Complete training, milliseconds | 3.1809 | 3.9071 | +0.7262 (+22.83 %) |
| Sum of the nested insertions, milliseconds | 0.6745 | 0.8039 | +0.1294 (+19.18 %) |
| Allocated over the training, bytes | 590 816 | 590 872 | +56 (+0.01 %) |
| Allocated by the nested insertions, bytes | 15 592 | 15 648 | +56 (+0.36 %) |

Arm B turned out to be not cheaper but more expensive by the measured time. But this
must not be attributed to the change, and here is why.

**A negative control speaks against causality.** The first insertion
of each training puts a lesson into an empty index: there is nothing to compare with,
it makes not one cosine and not one entry into a method of going round: the
change does not concern it at all. This first insertion too turned out to be slower
in arm B: 0.0122 against 0.0102 milliseconds, that is, by the same approximately
twenty per cent. A control measurement that the change does not influence
in any way shifted in the same direction and by the same share as the measurements that
it does influence. So the difference is explained by the spread between runs
and not by the factor.

**The warm panel gave the opposite sign.** The first training in each
process: arm A 100.7398 milliseconds, arm B 83.0755. There arm B
turned out to be faster, by 17.7 milliseconds. Two measurements of one and the same
change diverged in direction, therefore neither of them proves
the cause.

**The scale is incommensurable.** 2688 multiplications with accumulation are removed. The training
on the main panel takes about three milliseconds, and the main part of them
is taken by the training of the vocabulary that splits words, with three hundred and twenty merges, and not by
going round a graph of eight nodes. The saved arithmetic drowns in this by
orders of magnitude.

**The processor time was not measured at this scale.** The counter
of the processor time of the process is updated in steps of approximately fifteen
milliseconds, and the measured stretch is about three. Both arms showed zero, and
this means "less than a step of the counter" and not "nothing at all".

**The small growth of the allocations is explained completely.** Plus fifty six
bytes are exactly eight bytes per each of the seven insertions that called
the choice of neighbours. The closure in the choice of neighbours now captures one field
more, the ready sum of the squares of the query, and the object of the capture grows by
one aligned field. On the warm panel the same rule gives plus thirty two
bytes: eight bytes per each of four such insertions.

## The quality of the answers

| Class of cases | Arm A | Arm B |
|---|---|---|
| Old exact ones (lessons one to four) | 4 of 4 | 4 of 4 |
| New exact ones (lessons five to eight) | 4 of 4 | 4 of 4 |
| Close rephrasings | 3 of 3 | 3 of 3 |
| Composite ones (a new action with a new object) | 0 of 8 | 0 of 8 |
| Edge ones (a negation, a number, a question, a conjunction) | 0 of 5 | 0 of 5 |

The quality of the two arms is identical, there is no deterioration from the change. The zeros in the composite
and the edge classes are the limit of the memory itself of eight lessons and not a trace
of the change: to «удали файл» (delete the file) the unit answers «проверь файл» (check the file), because
the nearest learned example is exactly that one, and «удали файл» was not shown to it.
The exact cases are a reading of the learned material and not a proof
of a transfer to unseen examples.

## The budget and the environment

Exactly as much was spent as was assigned, not one superfluous operation:
two trainings, twelve insertions, forty eight readings and two savings
of the index per arm. Superfluous warm-ups, repetitions of the measurement, a reverse order,
a teacher, preferences and new queries: zero.

The environment of the run: `python` 3.14.7 from `C:\Python314`, `dotnet` 10.0.302 with the working
environment `Microsoft.NETCore.App` 9.0.18, `pwsh` 7.6.7. Both builds passed without
a single warning. The longest path is 98 characters with a limit of 200.

## Honest reservations

- One pair of runs does not prove a stable speed-up or slowing down;
  here this is said directly, because the negative control and
  the opposite sign of the warm panel point at it directly.
- The work on the norm that is given is arithmetic by the actual counters and not
  a measured processor time.
- Eight nodes do not include the reverse pruning of the links on the upper levels and
  do not check simultaneous access: these paths are not covered by the change.
- A complete restoration of the unit from the saved index was not
  measured here; only the index itself was saved, outside the measured interval.
- Before the only permitted run a preflight check was made in
  my temporary copy outside the repository: the preparation, two builds and the path up to
  the first training (the check of the owner, the mark of the issue, the parsing of the set
  of data on a deliberately spoiled last lesson). Not one operation
  of training was performed in it: the counters of that check showed zero
  trainings, zero insertions, zero readings and zero savings. The card
  of the experiment itself was not changed.
- The first call of the wrapper refused before the claim was reserved: the name `python`
  was resolved to two entries at once. No claim, no working copies and no
  results were created at that; the search for the tool was mended in the
  wrapper itself, the factor, the data and the measurements were not touched.

## The states

| What is assessed | Value | Human meaning |
|---|---|---|
| Execution | `COMPLETED` | both arms went through completely, the budget is not exceeded |
| Validity of the training | `VALID` | the training took place and is proved in both arms |
| Hypothesis | `NOT_SUPPORTED_FOR_MEASURED_AXIS` | on the measured axis there is no gain; at this size the change does not pay off |

The raw files: the readings of the arms in `results/A` and `results/B`, the summary in
`results/metrics.json`, the origin of the bytes in `results/provenance.json`,
the logs of the start in `logs`.
