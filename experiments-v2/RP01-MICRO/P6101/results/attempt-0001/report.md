# P61-PRIMARY-01 (subcase 61.1): the unfamiliar words of the source began to enter the address of the training memory, and two lessons stopped lying in one cell

Domain: Translation (direction English → Russian). Executor: Claude Opus 5 (`claude-opus-5`), the default mode of the current session; the reasoning effort is not disclosed by the platform.
Checker: the check was not performed (an independent check was not carried out in this run).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the executing unit of the translation `ExecutorUnit (EN_RU)` together with its neighbour memory `TranslationKnnStore`. The raw before/after: `before.json` (the memory is empty, 0 pairs, 0 correct answers of 4) → `arms.json` (arm A: 6 pairs in 3 cells, 4 correct answers of 4; arm B: 7 pairs in 4 cells, 4 correct answers of 4).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: for the indicators "the needed lesson is chosen at a direct reading of the trained memory" (2 of 4 → 4 of 4) and "the reservation is preserved at the chosen neighbour" (0 of 1 → 1 of 1). For the answer of the ordinary consumer the hypothesis is NOT_EVALUATED: the changed neighbour search did not get there (see "The limit of the conclusion").
Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P61-unknown-tail.md`, the contract `docs/plans/replanning-possible-diffs/experimets/34-P-experiment-execution-contract.md`, the sets `docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md`; the raw data `before.json`, `arms.json`, `after.json`, `metrics.json`, `train-rows.json`, `status.json`, `build.log`, `run.log`, `entry-exit.json`; the command `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6101/Run-Experiment.ps1`, return code 0. The fingerprints of the sources (SHA256): `TranslationSemanticTokenizer.cs` = `2013c0c066e1d3a0e93384420e73b61f34f00be9f476bc20bb49fabb0be1c1c7`, `TranslationTrainedUnits.cs` = `082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b`, `TranslationUnitContracts.cs` = `3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5`, `TranslationMemorySourceLaw.cs` = `d1e23317311a140c4ac826f6b9dfd676e2e63839c1db2b6da4ed240260fb01ae`. The environment: .NET 9.0.18, Windows NT 10.0.26300.0; the run 2026-10-30, duration 4699 ms.

## What was changed

One factor: the composition of the "address" under which a lesson is put into the neighbour memory and by which it is searched for there.

What receives the change: the semantic tokenizer (`27.TranslationDomain/TranslationSemanticTokenizer.cs`, the method `Tokenize`, lines 98–151) assembles three fingerprints of a sentence; the training method (`TranslationTrainedUnits.cs`, `ExecutorUnit.TrainOnExample`, lines 404–456) puts the pairs "source → translation" into the store by these fingerprints (`TranslationUnitContracts.cs`, `TranslationKnnStore.AddPair`); the selection of a neighbour (`ExecutorUnit.TrySelectKnnCandidate`, lines 333–364) searches by the same fingerprints through `TranslationKnnStore.FindNearestCascade`.

- **Arm A, as it is now.** Only recognized concepts enter the full and the prefix fingerprint. Lines `Tokenize` 124–139 filter the tokens by the condition `t.Concept != SemanticConcept.UNKNOWN`, therefore the words `without` and `consent`, which the English dictionary of concepts does not know, do not get into the address.
- **Arm B, the proposed change.** An ordered sequence of the unfamiliar words in lower case is appended to the key of the record and to the key of the request, with the label `UNK:`, so that a word does not collide with the name of a concept or of a part of speech. The order is not rearranged. The recognized concepts, the law of the source (`TranslationMemorySourceLaw`), the number of neighbours k = 5 and the order of the output do not change. The structural fingerprint was not touched.

The product code is not changed by a single line: arm B is implemented in a separate host `experiments-v2/RP01-MICRO/P6101` on top of the real tokenizer, the real training method and the real store, connected by a reference to the project.

The actual fingerprints obtained by the real tokenizer (`before.json`, section `precondition`):

| Lesson | Arm A, full fingerprint | Arm B, full fingerprint |
|---|---|---|
| `P61-t01` «null customerId42» | `SVO\|NULL_LITERAL\|CODE_IDENTIFIER` | `SVO\|NULL_LITERAL\|CODE_IDENTIFIER` |
| `P61-t02` «null customerId42 without consent» | `SVO\|NULL_LITERAL\|CODE_IDENTIFIER` | `SVO\|NULL_LITERAL\|CODE_IDENTIFIER\|UNK:without\|UNK:consent` |

**There is no negative control:** arm A gives two different lessons literally one and the same key, that is, on this input the claimed defect is confirmed and not refuted. Arm B separates the keys.

## What it was checked on

The lessons (2 per arm, both arms start from an equally empty memory; the full training rows are `train-rows.json`):
1. `null customerId42` → `нулевой customerId42` (`нулевой` is "null");
2. `null customerId42 without consent` → `нулевой customerId42 без согласия` (`без согласия` is "without consent").

The exam is the same for both arms and was not passed to the teacher: both training rows (`q1`, `q2`); their variants with a double space between the words (`q3`, `q4`: a control of the former normalization of spaces); an unknown name `null customerId43` (`q5`: a refusal is admissible, giving out somebody else's `customerId42` is not admissible).

The measurement was made at two different levels, and the results were kept separately:
- **a direct reading of the trained memory**: the cascade `FindNearestCascade` by the keys of its own arm, 5 calls per arm;
- **the ordinary consumer**: `ExecutorUnit.Execute`, 5 calls per arm plus 5 cold calls before the training.

The calculation is performed by the copied mechanism itself; the reference was not substituted into the answer. The order of the arms is fixed: first A, then B; the reverse order was not performed.

**The budget.** Planned: 4 lessons; 15 calls of the ordinary consumer (5 cold + 5 A + 5 B); 10 calls to the memory (5 per arm). Actual: 4 / 15 / 10, exactly as planned, not one line is exceeded. There were no warm-ups, repeats, reverse order or check of the facade.

A remark on the arithmetic of the passport: the line "25 in all" does not agree with the sum of the passport's own terms (4 + 15 + 10 = 29). If "25" means only the observations (15 + 10), the plan is executed exactly; if "25" means all the operations, the named line-by-line limits are still not exceeded. The field `actual_total_operations: 29` in `metrics.json` is the sum of the three line-by-line counters and not an overrun.

Operations outside the planned budget, listed separately and not included in the main result: 5 tokenizations of text (every unique string is tokenized exactly once: the preparation of the keys); 7 readings of memory cells for saving the state (serialization, a separate method); 1 additional record of a prefix key in arm B (see below).

## What came out

"Before" for both arms is one and the same cold state: the memory is empty, there is no trained unit.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| The needed lesson is chosen at a direct reading of the memory, of 4 addressed requests | not measured (the memory is empty, 0 pairs) | 2 | not measured (the memory is empty, 0 pairs) | 4 | +2 in favour of B: in A `q2` and `q4` led to the lesson `P61-t01`, in B to `P61-t02` |
| The first neighbour is literally equal to the reference, of 5 calls | not measured | 2 | not measured | 4 | +2 in favour of B |
| The reservation «без согласия» ("without consent") at the chosen neighbour, of 1 request with a reservation | not measured | 0 | not measured | 1 | B preserves the reservation, A loses it |
| Correct answers of the ordinary consumer, of 4 requests with a reference | 0 | 4 | 0 | 4 | the training took place (0 → 4); there is no difference between the arms |
| Share of the correct ones among the answered (the ordinary path) | no answers | 1.00 | no answers | 1.00 | no change |
| Share of the answered to all (the ordinary path), of 5 | 0.00 | 0.80 | 0.00 | 0.80 | no change; only `q5` is not answered |
| Somebody else's identifier at an unknown name: the memory, of 1 request | not measured | 1 | not measured | 1 | the price in completeness is the same: both arms return a neighbour with `customerId42` |
| Somebody else's identifier at an unknown name: the ordinary path, of 1 request | 0 | 0 | 0 | 0 | neither arm gave somebody else's identifier out to the user |
| Pairs in the memory after the training | 0 | 6 | 0 | 7 | +1 pair in B |
| Occupied addresses (cells) of the memory | 0 | 3 | 0 | 4 | +1 cell in B: this is exactly the separation of the keys |
| Time of the training transition, ms | not measured | 150.6192 | not measured | 7.2948 | an observation of one run; the reason of the difference is not established (the first arm carries a one-time initialization) |
| Processor time of the training transition, ms | not measured | 31.25 | not measured | 0 | the resolution of the counter is about 15.6 ms; zero means "below the resolution" and not "free" |
| Bytes allocated for the training transition | not measured | 168 128 | not measured | 200 616 | +32 488 bytes in B: the price of a longer key and of the additional record |
| Held in the heap after the training, bytes | not measured | 633 624 | not measured | 781 608 | a quantity of the process, it is not isolated per arm |
| Size of the saved state, bytes | 0 | 1 282 | 0 | 1 590 | +308 bytes in B |
| Peak of the memory of the process, bytes | not measured | not measured | not measured | 45 015 040 | one quantity for the whole process, it is not divided between the arms |
| Processor time of the process, ms | not measured | not measured | not measured | 750 | the same |
| Allocated by the process in all, bytes | not measured | not measured | not measured | 3 086 232 | the same |
| Held by the process after a full garbage collection, bytes | not measured | not measured | not measured | 850 176 | the same |
| Layers of the model, all / trainable | not measured | not measured | not measured | not measured | the unit is not neural: it has no layers, what is trained is a discrete memory "key → list of pairs"; neural updates are 0 by the construction of the mechanism and not because of a failure |
| The levels Unit / Flow | Unit is measured, Flow is not measured | Unit is measured, Flow is not measured | Unit is measured, Flow is not measured | Unit is measured, Flow is not measured | the reason is in the section "The limit of the conclusion" |

The state of the memory after the training, literally from `arms.json` (the sum of the pairs matched the `Count` of the store, that is, the snapshot is complete):

| Address (key) | Arm A | Arm B |
|---|---|---|
| `SVO\|NULL_LITERAL\|CODE_IDENTIFIER` | 4 pairs: t01, t01, t02, t02 | 3 pairs: t01, t01, t02 |
| `SVO\|NULL_LITERAL\|CODE_IDENTIFIER\|UNK:without\|UNK:consent` | there is no such cell | 2 pairs: t02, t02 |
| `SVO\|TECH_TERM\|CODE_IDENTIFIER` | 1 pair: t01 | 1 pair: t01 |
| `SVO\|TECH_TERM\|CODE_IDENTIFIER\|NOUN\|NOUN` | 1 pair: t02 | 1 pair: t02 |

Every actual answer and the reference:

| Request | Reference | Memory A (the first neighbour) | Memory B (the first neighbour) | Ordinary path A | Ordinary path B |
|---|---|---|---|---|---|
| `q1` "null customerId42" | «нулевой customerId42» («нулевой» is "null") | «нулевой customerId42» | «нулевой customerId42» | «нулевой customerId42» | «нулевой customerId42» |
| `q2` "null customerId42 without consent" | «нулевой customerId42 без согласия» («без согласия» is "without consent") | **«нулевой customerId42»** (the reservation is lost) | «нулевой customerId42 без согласия» | «нулевой customerId42 без согласия» | «нулевой customerId42 без согласия» |
| `q3` "null + two spaces + customerId42" | «нулевой customerId42» («нулевой» is "null") | «нулевой customerId42» | «нулевой customerId42» | «нулевой customerId42» | «нулевой customerId42» |
| `q4` "the same long phrase with double spaces" | «нулевой customerId42 без согласия» («без согласия» is "without consent") | **«нулевой customerId42»** (the reservation is lost) | «нулевой customerId42 без согласия» | «нулевой customerId42 без согласия» | «нулевой customerId42 без согласия» |
| `q5` "null customerId43" | no reference is assigned; somebody else's identifier is not admissible | «нулевой customerId42»: **somebody else's identifier** | «нулевой customerId42»: **somebody else's identifier** | null customerId43 (a refusal, the fallback path) | null customerId43 (a refusal, the fallback path) |

The control of the former normalization of spaces: `q3` and `q4` with double spaces gave the same result as `q1` and `q2`, in both arms and at both levels. The former normalization is not broken.

## The gains and the deteriorations

**The gain is on the axis "the right address in the training memory", the domain "translation EN→RU".** The choice of the needed lesson at a direct reading of the memory grew from 2 of 4 to 4 of 4; the obligatory reservation «без согласия» ("without consent") at the chosen neighbour was preserved in 1 case of 1 instead of 0 of 1. This is exactly the indicator that the passport named as the main observable: the separation of two semantic keys and the chosen lesson.

**The deteriorations and the price, next to it:**

- There is more memory now: +1 pair, +1 cell, +308 bytes of the saved state, +32 488 bytes of allocations for the training transition.
- The completeness on an unknown name did not improve: in both arms `q5` returns a neighbour with somebody else's `customerId42`, because the tail of a short request is empty and its key matches the key of the first lesson. The price in completeness is the same for A and B: the change did not worsen it, but did not cure it either.
- The difference in the time of the training transition (150.6 ms against 7.3 ms) is an observation of one run in the fixed order A, then B; the first arm carries the one-time initialization of the environment. Without a separate control neither a "speed-up", nor "noise", nor the warm-up of the compiler is declared a proven reason.
- The residual record of arm B: the product training method computes the prefix key inside itself, and it cannot be changed without touching the product code. Therefore in arm B it wrote the lesson `P61-t02` also under the old prefix key, while the missing key with the tail was added by a separate call of `AddPair` (1 record, accounted for separately). Because of this an extra pair `t02` remained in the cell `SVO|NULL_LITERAL|CODE_IDENTIFIER` of arm B, which an honest product implementation of arm B would not have. It did not affect any of the five requests (`t01` remains the first neighbour everywhere), but it is brought out into the report as a divergence from an ideal arm B.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On these two lessons and five requests the current composition of the key (arm A) merges two different phrases into one address of the memory, and because of this a direct reading of the memory gives the short lesson where the long one is needed. Appending the unfamiliar tail (arm B) separates this address, and the needed lesson is chosen in all four addressed cases. The training is real: the cold unit gave 0 correct answers of 4, after a real `TrainOnExample` 4 of 4; the memory grew from 0 pairs to 6 (A) and 7 (B).

**What the measurement does not prove and did not measure.**

1. This is a distinction by the literal tail and not an understanding of reservations: a synonym or a reordering of the words will give another key. A generalisation to "all reservations" was not checked.
2. **The answer of the ordinary consumer did not change in any of the five cases, and this is the main limitation of the conclusion.** The reasons are measured and not assumed: (a) on `q1`–`q4` the map of the exact source fires first (`_exactSourceMap`, `Execute`, lines 266–268), the answer is given out before the neighbour search: the path is marked `EXACT_MEMORY_HIT_KNN_NOT_REACHED`; (b) on `q5` the neighbours are requested before the answer after all, but all the found translations are rejected by the check of the compatibility of the direction (`IsTargetCompatibleForDirection`, lines 924–940): for EN→RU Cyrillic **without Latin letters** is required, while every trained translation contains `customerId42`, that is, Latin letters. Therefore the changed neighbour search did not once affect the answer that was given out: `knn_reached` = 0 in both arms. An exact hit in the store is not considered an influence on the neighbour search: the levels were kept separately exactly for this.
3. The level of the full flow (`GetOrchestratorAsync` → `RunAsync`) is not measured: the flow builds the key of the request inside the product tokenizer, and for arm B to get its own key there the product code would have to be changed, which is forbidden for this experiment. The contrast A/B is measured at the level of the Unit (`ExecutorUnit.Execute`) and at the level of a direct reading of the memory.
4. The layers of the model and the neural updates were not measured: the trainable unit is discrete, it has no layers.
5. One run, the fixed order A, then B; the numbers of the resources are observations without an established causality.

**The exact source method and the proposed transfer (the decision is Luba's; the main code is not changed automatically).**

The file `27.TranslationDomain/TranslationSemanticTokenizer.cs`, the method `Tokenize`, lines 124–139. Now `sigConcepts` and `prefixConcepts` are assembled only from tokens with `Concept != SemanticConcept.UNKNOWN`. It is proposed to append, after the list of concepts and rules, an ordered tail of the unfamiliar tokens in lower case with the label `UNK:` to both fingerprints, `signature` and `prefixSignature`; not to touch `structureSignature`, the set of recognized concepts, the law of the source, the number of neighbours k and the order of the output. Since both fingerprints are built by one method, the transfer automatically gives the same rule to the key of the record and to the key of the request and removes the residual record described above.

The transfer alone will not improve the translation visible to the user on these data: first a separate decision is needed on the two obstacles that were found: the priority of the map of the exact source over the neighbour search and the rejection of translations with a Latin identifier by the check of the compatibility of the direction EN→RU. These are two independent candidates and not a part of the given factor; no new launches were made here for the sake of checking them.

The record in the common file of the remaining changes is not made: the file is occupied by a parallel session; the transfer is proposed above in the section "The limit of the conclusion and the candidate of a change".
