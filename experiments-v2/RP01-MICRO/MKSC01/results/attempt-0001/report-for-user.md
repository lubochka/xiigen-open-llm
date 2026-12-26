# The experiment "the target area of the search for the nearest methods" (card METHOD-KNN-TARGET-SCOPE-01, number 32) is performed: the correction gave 4 right answers of 4 instead of 2, and both control cases survived

## What this was

There is a trainable memory of methods: it remembers the pairs "this method, and after it in the file comes such a one" and, for a new query, answers which kind of method must come next: a guard check, an error handling, a loop, a mixed one and so on. It determines the kind of the next method from the signs of its body.

The cause at the level of the code: the traversal of the body goes over **all** nested nodes. If a local function or a lambda is declared inside a method, their content gets into the signs of the outer method. In the training data such a nested function **is not called**: it is simply declared next to the rest. But its `if` and `return` make the whole outer method a "guard check", and its `try`/`catch` an "error handling". The memory learns to answer not by what the method does but by what lies in it uncalled.

- **Arm A, as it is now:** the target side of a pair stores the signs with all the nested content.
- **Arm B, the correction:** for the target side of a pair a separate projection is computed: only the control operations of the outer method itself; nested local functions and lambdas that are not called are not opened and do not get into the set themselves.

The one and only factor is this alone, and only in the training. The raw lessons and their order, the signs of the current method and of the query, the measure of closeness, the number of neighbours (one), the neighbourhood of the pairs and the rule for determining the kind did not change. The original packed methods are not changed, therefore the same method, when it becomes the "current" one in the next pair, remains as before.

## The divergences worth knowing

1. **I checked the build before the assigned run.** The card permits one sequential run; a compilation error would have burned the attempt. Therefore first a separate build (the log is outside the project), then the assigned chain of commands. The training is performed once.
2. **The queries were extracted by the same common path as the lessons**: the card directly permits this. So the projection of the area was computed for the queries too, but it did not get into the training map: the trainer got exactly eight records for the eight training methods, and this is checked before the training in both arms.

## The result

| Indicator | Arm A (as it is now) | Arm B (the area of the outer method) |
|---|---|---|
| **Right answers of 4 after the training** | 2 | **4** |
| Of them the two target queries | 0 of 2 | **2 of 2** |
| Of them the two negative controls | 2 of 2 | 2 of 2 |
| False "guard" / "error handling" | Q1 and Q2 | **none** |
| Positive control: what was before the training | 2 of 4: this is the constant fallback answer "mixed" | the same |
| The query "a loop, next to it an uncalled nested guard" | **guard check** (wrong) | **mixed** (right) |
| The query "a while loop, next to it an uncalled lambda with error handling" | **error handling** (wrong) | **mixed** (right) |
| The control "an outer guard check" | guard check (right) | guard check (right) |
| The control "an outer error handling" | error handling (right) | error handling (right) |
| Pairs in the trained memory | 4 | 4 |
| Signs of the queries and of the current sides of the pairs | set | **matched arm A** |
| Nearest neighbour of each query | the same pair | **the same pair** |
| **Price: memory allocated in the training** | 1 112 bytes | **2 136 bytes (+1 024)** |
| Price: allocated in the reading before / after | 856 / 8 584 bytes | 856 / 8 584 bytes |
| Price: allocated in the extraction | 4 995 528 bytes | 4 983 192 bytes |
| Price: time of the extraction / training / reading | 259.5 / 6.5 / 18.6 ms | 163.5 / 3.7 / 11.9 ms |
| Price: peak memory of the process | 41 046 016 bytes | 40 890 368 bytes |
| Volume of the projection next to the original sets | — | 8 sets, 28 elements against 36 original ones |

The main thing is visible in the trained pairs themselves, where the factor works:

| Lesson | What arm A remembered about the next method | What arm B remembered |
|---|---|---|
| file 0 (next to it an uncalled nested guard) | block, **if**, less than, **local function**, number, **return** | **number, return** |
| file 1 (next to it an uncalled lambda with error handling) | block, **catch**, declaration, number, return, **lambda**, **try** | **declaration, number, return** |
| file 2 (there are no nested bodies) | if, less than, number, return | **the same** |
| file 3 (there are no nested bodies) | block, catch, number, return, try | **the same** |

That is, the correction worked exactly where the problem was and touched nothing where there are no nested bodies. This also explains why the control cases survived.

Separately and honestly about arm A: the number "2 of 4" is there both before and after the training, but these are **different** twos. Before the training the memory is empty and answers "mixed" to everything: the two matches are accidental, owing to the composition of the data. After the training A confidently answers "guard/handling/guard/handling": the two controls are guessed right, and both target queries are spoiled by the nested content. Therefore "2 and 2" is not "nothing changed" but "learned the wrong thing".

## The gain and the deteriorations next to it

**The gain:** 4 of 4 right answers after the training against 2 of 4; on the two target queries 2 of 2 against 0 of 2; zero false kinds against two; both negative controls are preserved. The comparison is homogeneous: the signs of the queries, the signs of the current sides, the nearest neighbour, the number of neighbours and the order of the pairs matched in the arms: only the set of signs of the target side differs.

**The deteriorations next to it:** the training in the corrected arm allocates 1 024 bytes more: these are the new sets of signs for the target sides, a direct price of the factor. I do not consider the other divergences of the price a factor and do not record them as a gain: one and the same code performs the extraction in both arms, and it diverged by 96 milliseconds and 12 336 bytes, that is, the measurement's own spread is larger than the effect. The readings before and after allocate identically byte for byte in both arms.

## The three statuses separately

**The execution is done.** One build, one preparation of the directory, two arms once each in the assigned order, one summary. The budget matched the set one: 8 extractions, 1 training, 4 readings before and 4 after per arm; neural updates, generations and calls of the compiler: zero.

**The validity of the training: the measurement is valid.** The memory really learned: there were zero pairs, there are now 4 in each arm; before the training both arms answered all four queries with the fallback "mixed", after it they answer according to the learned pairs. The reference answers were stored in the host and not passed to the trainer. The difference between the arms is observable directly in the content of the trained pairs.

**The hypothesis is confirmed.** The pollution of the target category by uncalled nested bodies is real, and its removal corrects both target queries without breaking the outer duties.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\MKSC01\results\attempt-0001`. In it: the passport of the research, the frozen inputs, for each arm the issuance receipt and the full receipt of the run (the answers to all four queries before and after, right and false, the signs of the queries and of all eight training methods together with their projection, all four trained pairs, the nearest neighbours with the distances, the price of each stage), the summary of the arms, the technical report, the candidate of the change and this report.

The host of the experiment: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\MKSC01`, three sources copied from the pinned state of the code with matching fingerprints, the file of the differences with the only factor, a thin entry point, the project file and the logs of the build and of the runs.

The record about the candidate is added to the summary list of necessary changes (the section "METHOD-KNN-TARGET-SCOPE-01", the file `required-changes.md`).

I did not touch the card, other experiments and the product code. I did not run tests and checksums: under your rule they are not needed for these experiments.

## What the experiment did not prove

The panel is narrow and selected: the four queries repeat the structure of the four training "current" methods, the distance to the nearest neighbour is zero. What is checked is the removal of the pollution on familiar structures and not the choice of a kind from all possible variants of the language, nor a transfer to unfamiliar families of code.

The contract is conditional, and this is important: the nested bodies in the set **are not called**. If a local function is called from the outer method, its operations perhaps should influence the kind of the outer method: such a case was not checked here and the correction does not extend to it.

The number of neighbours equals one as the card demands; with five neighbours on four pairs the vote would come down to the majority and the experiment would lose its meaning. The full product path with five neighbours is a separate work.

The time and the processor time are not a proof here: identical code of the extraction diverged by 96 milliseconds between the arms. Only the difference of the allocations in the training, 1 024 bytes, is reliable.

## About Git

I did not commit and did not merge. The branch is `codex/dpo-implementation`, the same as before, I did not switch it. The experiment lies on the disk untracked; the record in the summary list of changes is added and not committed either. If you say so, I will commit.

## What is next

According to the card's route, the next experiment is "the table of the rotation coefficients in training" (number 33 in the index): one training factor on a small model, the exact inputs and the budget are set by the card. It waits for your word: say "go on" and I will take it.
