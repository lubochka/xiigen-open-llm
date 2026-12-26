# METHOD-KNN-TARGET-SCOPE-01: the area of the target category: 2 of 4 became 4 of 4 with the controls preserved

## What was changed

One factor, only in the training. The memory of methods learns the pairs "the current method → the next one" and votes with the category of the next one; the category is computed from the signs of its body, including the nested declarations. Arm A stores the next method as before. Arm B records a separate projection for the target side of a pair: the signs of only the control operations of the outer method, without uncalled nested local functions and lambdas. The lessons and the order, the features of the current method and of the query, the Jaccard distance, one neighbour, the neighbourhood of the pairs and the rule of the category are as before; the original methods are not mutated, the check and the observation are identical in the arms. The pinned state of the code is `e5fbd6050bbdada4c2def5392ac8e2a7f3bb0e99`; three sources are copied, the fingerprints matched.

## What it was checked on

Four training files with two outer methods each (8 methods, 4 pairs) and four queries. Two target ones: next to them in the lesson stands a method with an uncalled nested guard and one with an uncalled handler lambda. Two controls: an outer guard and an outer error handling must be preserved. The reference was set before the run and not passed to the trainer. The constant answer "mixed" gives 2 of 4, and this is the value before the training: a fallback answer and not knowledge. The budget of an arm: 8 extractions, 1 training, 4 readings before and 4 after; neural updates and generations: zero.

## The answers and the price

| Query, purpose | Reference | A before | A after | B before | B after |
|---|---|---|---|---|---|
| Q1, an uncalled nested guard next to it | mixed | mixed | **guard check** | mixed | **mixed** |
| Q2, an uncalled handler lambda next to it | mixed | mixed | **error handling** | mixed | **mixed** |
| Q3, control: an outer guard | guard check | mixed | guard check | mixed | guard check |
| Q4, control: an outer handling | error handling | mixed | error handling | mixed | error handling |
| **Right of 4** | — | 2 (the fallback answer) | **2** | 2 (the fallback answer) | **4** |
| Target Q1–Q2 right of 2 | — | 0 | 0 | 0 | **2** |
| Controls Q3–Q4 right of 2 | — | 0 | 2 | 0 | **2** |
| False guard or handling | — | — | Q1, Q2 | — | **none** |
| Pairs in the memory after the training | 4 | — | 4 | — | 4 |

The signs of the next method in the pairs, here the factor is visible:

| Lesson | A: the next method | B: the next method |
|---|---|---|
| file 0 | Block, If, LessThan, LocalFunction, NumericLiteral, Ret | **NumericLiteral, Ret** |
| file 1 | Block, Catch, Decl, NumericLiteral, Ret, SimpleLambda, Try | **Decl, NumericLiteral, Ret** |
| file 2 | If, LessThan, NumericLiteral, Ret | the same |
| file 3 | Block, Catch, NumericLiteral, Ret, Try | the same |

| Price | A | B | B−A |
|---|---:|---:|---|
| **Allocated in the training, bytes** | 1 112 | 2 136 | **+1 024** |
| Allocated in the reading before / after, bytes | 856 / 8 584 | 856 / 8 584 | 0 / 0 |
| Allocated in the extraction, bytes | 4 995 528 | 4 983 192 | −12 336 |
| Time of the extraction / training / reading after, ms | 259.49 / 6.53 / 18.57 | 163.51 / 3.72 / 11.87 | −95.98 / −2.81 / −6.70 |
| Processor time over the measured intervals, ms | 218.75 | 171.88 | −46.87 |
| Peak memory of the process, bytes | 41 046 016 | 40 890 368 | −155 648 |
| The projection next to the original sets | — | 8 sets, 28 elements against 36 original ones | — |

## The gains and the deteriorations

The gain in quality: 2 of 4 right after the training against 4 of 4; on the target ones 0 of 2 against 2 of 2; two false categories against zero. Both controls are preserved in both arms: the correction removes the pollution from uncalled nested bodies without erasing the outer duties. The comparison is homogeneous: the features of the queries and of the current sides, the nearest neighbour, the number of neighbours and the order matched; only the set of signs of the target side differs.

There is one deterioration: the training allocates 1 024 bytes more: these are the new sets for the target sides. I do not consider the other divergences of the price a factor: identical code performs the extraction, and it diverged by 96 ms and 12 336 bytes: the spread of the measurement is larger than the effect. The readings allocate identically byte for byte.

## The border and the candidate

The panel is narrow: the four queries repeat the structure of the training current methods (the distance to the neighbour is zero), therefore what is checked is the removal of the pollution on familiar structures and not a choice from all the categories. The contract is conditional: the nested bodies are not called, the semantics of local functions that are called was not assessed. The candidate is written out: [candidate.md](candidate.md); the transfer is up to the owner.

The raw data: [the summary](summary.json), [arm A](A/arm.json), [arm B](B/arm.json), [the research](study.json), [the inputs](inputs.json); in the host [the only factor](../../one-factor.diff) and the logs.
