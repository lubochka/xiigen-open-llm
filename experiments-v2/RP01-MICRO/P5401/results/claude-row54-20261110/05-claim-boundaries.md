# 05. The limits of the claim: what is observed, what is proven, what is not proven, what was not measured

Every line is given with its grounds in the evidence or in the code.

## What the experiment OBSERVED on its build (the snapshot `aab5e514`, the file fingerprint `007814230cef…`)

| Observation | Evidence |
|---|---|
| A cold memory: the four rows of the panel are answered by the fallback path `bootstrap-en_ru` with confidence 0.5, 0 exact of 4 | `before.json` → `холодное_состояние.ответы` (the answers of the cold state), 4 records |
| Three lessons through the product trainer (`TranslationMachine.TrainStructuredBatchAsync`, `Program.cs` 243) change the fingerprint of the state `cfee431c…` → `ae569381…`, write 3 phrase mappings, 3 records of the exact memory, 9 records of the associative memory; the dictionaries of words are empty | `before.json` → `обучение` (the training), `состояние_после_уроков` (the state after the lessons) |
| The ordinary product consumer (the real orchestrator, `Program.cs` 1175–1197) after the lessons: the three training rows are answered by the exact memory (`…-exact-source`), the exam `close user session` is answered «закрой пользователя» ("close the user") from the address `…-ordinary-source-knn`, the confidence of the flow is 0.99, the verdict is `TRANSLATED`: it is strictly not equal to the reference «закрой сеанс пользователя» ("close the user session") | `arms.json` → `плечо_A.основная_панель_продуктовый_потребитель` (arm A, the main panel, the product consumer) |
| The copy of the assembler with the factor switched off (the greedy one) covers 2 of 3 on the exam (the span `[0..1] close user`), the refusal "the coverage is below the threshold"; the copy with the enumeration covers 3 of 3 (`[0..0] close` + `[1..2] user session`, the ordinal numbers 3, 2) and assembles «закрой сеанс пользователя» ("close the user session"), having enumerated 5 splits | `arms.json` → the copies A and B on `r1` |
| The copy with the factor switched off predicted the route and the text of the product on all six rows (3 interceptions by the exact memory with the same text; 3 refusals of the assembly with a departure further along the chain) | `arms.json` → `контроль_верности_копии` (the control of the fidelity of the copy), 6 × `Matches=true`; recounted by me from the addresses of the product |
| The edge of 8 words: the greedy copy 2 of 8, the enumeration 3 of 8, both refused at the threshold (0.375 < 0.85; the relaxation requires ≥ 0.50), the product is `bootstrap-en_ru`; the edge of 9 words: the enumeration fell back to the greedy choice, the results of the copies are identical in 11 fields | `arms.json`, `after.json` → the edges |
| The price of the enumeration on four rows: +14 536 bytes of allocations; the time +92 189 µs in one measurement without a warm-up and in the order "B before A" (`Program.cs` 280–293: arm B is measured first) | `metrics.json` → `ресурсы` (the resources) |

## What is PROVEN for the named unit (`executor-en_ru`, the direction EN→RU, the topic general)

- The chain "trainer → state → ordinary consumer" took place: the fingerprint changed, what was assigned equals what was performed (3 = 3), the memory is not empty, the consumer answers with the learned text on the three training rows. This is exactly `learning_validity: VALID_FOR_NAMED_UNIT`; it is confirmed by the raw data and by the ten guards of the program (`metrics.json` → `контроли` (the controls)).
- On this code snapshot the product greedy choice of a split on the exam `close user session` loses the word `session` and leads the request away from the branch of the phrase assembly, and the answer comes from the branch of the associative memory with a high confidence of the flow. This is confirmed not only by the copy but also by the actual address of the route of the product answer (`…-ordinary-source-knn`).
- The enumeration of non-overlapping spans (in the copy) gives a full coverage and the correct text on the same data. The difference is attributed to one factor, because the copy with the factor switched off agreed with the product on all six rows.

## What is proven NARROWLY (with the reservations that the report names itself)

- The final answer of arm B on the exam is a component reading (the copy) and not a run of the full product flow with a changed assembler; the report says this directly (line 143). The product code was not changed in the experiment (`git diff` of the publication commit for `27.TranslationDomain` is empty).
- The victory of arm B is arithmetical: it is given by the one-word mapping `close → закрой`; the report (line 120) and `metrics.json` (`честная_оговорка` (the honest reservation)) name this.

## Generalisation to held-out examples

- There **is** a held-out sample, **but it is of one row**: the exam `close user session` is not among the three lessons (`close user`, `user session`, `close`); it checks precisely an assembly from learned parts. The three training rows are positive controls and not an exam. The two edge rows have no reference (only the coverage and the route are measured). In total, generalisation is proven on **one** held-out row of one topic of one direction.
- The product's own measure of how well it is trained measured nothing: `TrainingHistory` = "accuracy 0.0000 -> 0.0000", because `HeldOut=false` on all three lessons (`before.json`); the acquired skill is visible only through the experiment's own panel.
- The conclusion is not carried over to natural text, other topics and directions (RU→EN, HE, ES): the report itself denies this (line 142).

## What was NOT MEASURED at all

- A semantic choice among splits that are equal in coverage, the roles of the words, the relation "action to object" (subcase P54.6): the report, line 141.
- The rightness of the threshold 0.85: the report, line 144.
- The pure price of the enumeration in time (the order of the runs, no warm-up): the report, line 145; it was measured once.
- The index shift on the fallback path by words (subcase P54.2): the dictionaries of words are empty, the path was not executed: the report, line 146; confirmed by a guard (`Program.cs` 272–273).
- The relative order of phrases of equal length (insertion against the alphabet): the report, line 147.
- The subcases P54.3, P54.4, P54.5, P54.7 of the card: they were not measured (the card, line 66: they are not considered performed by this PRIMARY).
- The price of the planner installed into the product (it is a different one: dynamic programming, not an enumeration): not by this experiment; the card, line 17, directly forbids carrying over +14 536 bytes as the price of the new code.
- The layer that set the confidence 0.99 on the falsely accepted answer: the report records the number but does not analyse that the unit on this route sets 0.84 (the snapshot, line 291), while 0.99 comes from the acceptance gate of the flow. The commit of the transfer `b46d1af4` calls this "the second deciding address".

## What the report ITSELF honestly denies about itself

The section "What the experiment does NOT prove" (lines 139–147) has seven items; all seven agree with the raw data, not one contradicts the evidence. In addition: "Checker: the check was not performed" (line 5); "No new runs were made for the sake of writing the report" (line 155); "The product code was not changed" (lines 34, 155).

## A check that there was no tailoring (break the factor, and the result must change)

It exists, it is built into the program, it is passed:

| Probe | What is broken | Expectation | Result | Code |
|---|---|---|---|---|
| 1. Removing the one-word mapping | `close → закрой` is removed from the memory of phrases (`Program.cs` 344–348) | the coverage of arm B must fall, the correctness must be lost | 3 → 2 of 3, a refusal at the threshold, 3 splits enumerated | `after.json` → `проба_снятия_однословного_соответствия` (the probe of removing the one-word mapping) |
| 2. Substituting a learned value | `user session → СЕАНСЗАМЕНА` ("SESSIONREPLACEMENT") (352–359) | the answer must follow the memory and not the reference | «закрой СЕАНСЗАМЕНА» ("close SESSIONREPLACEMENT"), the correctness is false | `after.json` → `проба_подмены_выученного_значения` (the probe of substituting a learned value) |
| 3. An empty memory of phrases | all the mappings are removed (362–364) | both readers refuse | both `Succeeded=false` | `after.json` → `проба_пустой_памяти_оборотов` (the probe of an empty memory of phrases) |

If any probe does not fall, this adds a record to `problems` (375–380) and gives the return code 9 (740); the return code 0 is confirmed by a separate carrier. In addition: the control of the fidelity of the copy (6 of 6) is a check that the copy without the factor behaves like the product, that is, that the difference A/B is not an artefact of the copy. What the probes do not check: that a product flow with the enumeration inside would give the same outcome (this is the component boundary named above).

## The final boundary that the evidence really holds

"On the snapshot `aab5e514` (the file `TranslationTrainedUnits.cs` with the fingerprint `007814230cef…`) with three EN→RU lessons the product greedy choice of a split on the only held-out row `close user session` covered 2 words of 3, did not pass the threshold 0.85 and left the answer to the branch of the associative memory, «закрой пользователя» (close the user), with the confidence of the flow 0.99; the copy of the assembler with the enumeration of non-overlapping spans covered 3 of 3 on the same data and assembled «закрой сеанс пользователя» (close the user session); the panel 3 of 4 → 4 of 4 with the limit of a constant answer 1 of 4; one acquisition, zero losses; the three sensitivity probes fell; the product code was not changed." Everything beyond this boundary is not proven by this experiment.
