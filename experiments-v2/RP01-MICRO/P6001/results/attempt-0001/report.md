# Experiment 60, subcase 60.1 (the profile of the check EN→RU): one lesson stopped taking two places in the neighbour memory

Domain: Translation, direction "from English into Russian". Executor: Claude Opus 5 (`claude-opus-5`), the mode of the current session by default, without a reassignment.
Checker: the check was not performed, an independent checker was not involved in this attempt; everything below is written by the executor itself.
execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**; the trainable unit is the executor unit of the translation "from English into Russian" (`ExecutorUnit`, direction `EN_RU`) and its neighbour memory (`TranslationKnnStore`); the raw "before" is the cold run `before.json`, 0 of 4 training controls, all five answers were given by the fallback path; the raw "after" is `arms.json`, 4 of 4 training controls.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**: for the indicators "number of duplicates in the memory", "volume of the state", "number of different lessons in the output of five neighbours" and "reachability of the late fourth lesson".
Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P60-signature-duplicate.md`; the execution contract (file 34 in the same folder); the common sets (file 35, the section Translation DTO); the raw data `before.json`, `arms.json`, `after.json`, `metrics.json`, `state-B-checkpoint.json`, `train-rows.json`, `build.log`, `run.log`, `status.json`, `entry-exit.json`; the command `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6001/Run-Experiment.ps1`, the return code of the build 0, the return code of the run 0.

## What was changed

One factor: the training method. The source: `27.TranslationDomain/TranslationTrainedUnits.cs`, the method `ExecutorUnit.TrainOnExample`, lines 404–456 (the fingerprint of the file `082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b`). A lesson is written into the neighbour memory `TranslationKnnStore.AddPair` (`27.TranslationDomain/TranslationUnitContracts.cs`, lines 206–217, the fingerprint of the file `3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5`), and it is read by the real consumer: the same executor unit in the method `Execute` through the cascade search `FindNearestCascade` with an output of five neighbours.

- **Arm A** is the original logic: three records in a row, by the full fingerprint of the example, by the prefix one and by the structural one, without a comparison of the keys with one another.
- **Arm B** is the same logic plus exactly one change: to throw away the repeating fingerprints (the operation "keep only the distinct ones", `Distinct`) **inside one training call on one example**. Different lessons are not collapsed with one another.

The difference of the two arms (diff) is one line in the copy of the method inside the experiment's own folder:

```csharp
  var signatureKeys = new List<string>
  { example.SemanticSignature, sourceTokens.PrefixSignature, sourceTokens.StructureSignature };
- var keysToWrite = signatureKeys;                                          // arm A
+ var keysToWrite = signatureKeys.Distinct(StringComparer.Ordinal).ToList(); // arm B
  foreach (var key in keysToWrite) knnStore.AddPair(key, input.SourceText, chosen.Text);
```

The product code was not changed: the real neighbour store, the tokenizer, the flow and the machine are connected by a reference to the project. Arm A went **through the whole product path** (`TranslationMachine.TrainStructuredBatchAsync` → `ExecutorUnit.TrainOnExample`). To prove that arm B is "the product plus one change" and not another algorithm, a copy A-prime without `Distinct` was additionally run in the host: its state of the neighbour memory matched the product snapshot byte for byte (`fidelity_copy_A_state_equals_product_state = true`), and the exact memory of the source string is the same in both arms (`fidelity_exact_source_map_equal_between_arms = true`). The state of arm B is fed to the real machine by its own public restoration of a snapshot, in which exactly one part is replaced, the neighbour memory.

## What it was checked on

Four lessons, the direction "from English into Russian": `check red file` → «проверь красный файл» ("check the red file"); `check blue file` → «проверь синий файл» ("check the blue file"); `check green file` → «проверь зелёный файл» ("check the green file"); `check yellow file` → «проверь жёлтый файл» ("check the yellow file"). The word and phrase mappings are empty. The initial state of both arms is an empty memory. The set of requests: the same four rows plus a fifth one, `please check yellow file`; the checking set was not passed to the training.

**The precondition (obligatory control No. 1).** It is checked with the real tokenizer (`TranslationSemanticTokenizer.Tokenize`) whether the full fingerprint matches the prefix one. **It matches for all four lessons: both equal `SVO`.** Not one word of these phrases received a semantic concept (`check`, `red`, `file` are all "unknown"), there are no grammar features, therefore both the full and the prefix fingerprint come down to one name of the sentence pattern. This is a **real case of an alias in the product** and not a fitted example: the controlled input assigned by the card (the fingerprint of the example = the native prefix fingerprint) matched the value that the tokenizer gives out anyway, that is, it added nothing. All the lessons also have one and the same structural fingerprint: `SVO|NOUN|NOUN|NOUN`. So all four lessons share two buckets of the memory, and in the first of them every lesson takes two places in arm A.

**The budget.** The plan was executed exactly: 8 lessons (two trainings of 4 each), 20 runs through the flow (5 cold + 5 on A + 5 on B + 5 on B after the reload), 10 component calls of the neighbour search: 30 calls in total. Beyond the plan and separately: 4 presentations of a lesson to the copy A-prime for the sake of proving the exactness of the copy and 13 separate calls of the tokenizer for the precondition and for the assembly of the training rows. The field `actual_total: 38` in `metrics.json` adds the lessons together with the calls: this is a peculiarity of my own counting and not an overrun.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Records in the neighbour memory, pcs | 0 | 12 | 0 | 8 | −4. One lesson stopped taking two places |
| Duplicates (the fingerprint + the source + the translation matched), pcs | 0 | 4 | 0 | 0 | −4, all the duplicates are removed |
| Volume of the saved state of the neighbour memory, bytes | 0 | 1704 | 0 | 1164 | −540 (−31.7 %) |
| Buckets of fingerprints, pcs | 0 | 2 | 0 | 2 | No change |
| Size of the bucket `SVO`, pcs | 0 | 8 | 0 | 4 | −4 |
| Different lessons in the output of five neighbours (any of the 5 requests) | — | 3 of 5 places | — | 4 of 4 places | +1 lesson; there were 2 duplicate places, now there are 0 |
| The late fourth lesson («жёлтый», "yellow") in the output of five neighbours | — | absent | — | place 4 | Became reachable |
| Training controls through the flow, correct of 4 | 0 (cold) | 4 | 0 (cold) | 4 | The skill is acquired and preserved |
| The fifth request through the flow: is a translation given | — | no | — | yes | 0 → 1 on the axis "answered of all" |

The actual output of five neighbours at the component level, the request `please check yellow file` (it is the same for all five requests, because they have one fingerprint):

- arm A: `красный, красный, синий, синий, зелёный` (red, red, blue, blue, green): exactly the pattern "A, A, B, B, C" predicted by the card; yellow is not there;
- arm B: `красный, синий, зелёный, жёлтый` (red, blue, green, yellow): the pattern "A, B, C, D".

The actual answers of the flow (every answer and the reference):

| Request | Reference | Arm A: answer and path | Arm B: answer and path |
|---|---|---|---|
| `check red file` | «проверь красный файл» ("check the red file") | «проверь красный файл», the exact memory (the neighbour search is not reached) | the same |
| `check blue file` | «проверь синий файл» ("check the blue file") | «проверь синий файл», the exact memory (the neighbour search is not reached) | the same |
| `check green file` | «проверь зелёный файл» ("check the green file") | «проверь зелёный файл», the exact memory (the neighbour search is not reached) | the same |
| `check yellow file` | «проверь жёлтый файл» ("check the yellow file") | «проверь жёлтый файл», the exact memory (the neighbour search is not reached) | the same |
| `please check yellow file` | not assigned by the card | «[EN_RU:BOOTSTRAP] please check yellow file», the fallback path, confidence 0.5000, the verdict "low confidence" | «проверь жёлтый файл» ("check the yellow file"), the neighbour search by the ordinary source, confidence 0.9900, the verdict "translated" |

The cold state before the training: all five answers were given by the fallback path, of the form «[EN_RU:BOOTSTRAP] check red file», 0 of 4 training controls. That is, the training really took place: 0 → 4, this is not the case "0 → 0".

**The cost of the training transition.** Memory allocated: A = 333 000 bytes, B = 16 104 bytes; time: A = 236 ms, B = 5 ms. **These two rows are not comparable and are not explained by the factor**: in arm A the first run of the whole product machine was measured together with the initial warm-up of the executed code, in arm B a copy of the method after the warm-up. The reason of the difference is not established, this is not called a speed-up or a saving of main memory. Only the volume of the state is measured comparably (1704 → 1164 bytes): it is counted in one and the same way on one and the same record of the snapshot.

**The layers of the model and the levels Unit/Flow.** There are no neural layers here: not measured and not applicable, because what learns is a discrete neighbour memory, the number of weight updates equals zero by the construction of the mechanism. The levels involved are the same in both arms: level 2 (the executor unit) and level 3 (the routing flow of the translation), called through level 4 (the orchestrator). The depth of execution did not change.

**The check of the preservation after the intervention.** It was performed right after the replacement of the state and **before** any reload: 4 of 4 training controls remained correct. After a cold reload of the state (the snapshot written into text, read back, restored into a new machine) there are still 0 duplicates, 8 records, the answers match those that were before the reload.

## The gains and the deteriorations

The gains (measured):

1. **Duplicates.** 4 → 0. One lesson no longer takes two places under the same fingerprint: the checked statement is confirmed directly.
2. **The volume of the state.** 1704 → 1164 bytes, −540 bytes (−31.7 %). This is a separate benefit in its own right, independent of the quality of the answer; the card explicitly allows it.
3. **The completeness of the output of neighbours.** On all five requests the output of five places contained 3 different lessons instead of 4; after the change all 4, without duplicate places. The late fourth lesson stopped being displaced by a duplicate of the first.
4. **The answer to a new composition.** On the request `please check yellow file` arm A gave no translation at all (the fallback path returned the English string with a mark), arm B returned the translation of the needed lesson. On the axis "answered of all" 0 → 1.

The deteriorations and reservations next to it:

1. **A new acceptance of an incomplete translation.** The answer of arm B «проверь жёлтый файл» ("check the yellow file") to the request `please check yellow file` loses the word «пожалуйста» ("please"). The card assigned no reference for the fifth request, therefore this is **not a claim to a growth of accuracy**: on the axis "wrong ones accepted of all" it was 0 of 1 and became 1 of 1, if an incomplete translation is considered wrong. Arm A accepted nothing on the same request. The gain "there is an answer" and the deterioration "the answer is incomplete" go as a pair.
2. **The gain in the search must not be attributed to the flow on the four exact requests.** All four exact requests were intercepted by the exact memory of the source string (the path "exact memory, the neighbour search is not reached"), and there the arms are indistinguishable. The division of the paths is recorded separately: exact hits 4, hits by neighbours 1 (only in B), the fallback path 1 (only in A).
3. **The protective rule of the source was not weakened.** The late fourth lesson passed the real source-match threshold of 0.60 of the ordinary path "from English into Russian": `please check yellow file` and `check yellow file` have 3 significant words of 4 in common (0.75), the red, blue and green ones 2 of 4 (0.50), therefore they are honestly screened out. The difference of the arms is only in whether the yellow lesson got into the five at all. The rule `TranslationMemorySourceLaw` does not fire on these rows at all (it recognizes only simple copular sentences), and neither arm relied on it.
4. **The time and the allocation of memory of the training do not measure the factor** (see above).
5. **Zero updates of neural weights** is expected and is not a shortcoming: what learns is the neighbour memory, and its change is measured.

## The limit of the conclusion and the candidate of a change

**What is proven.** On one domain (translation, "from English into Russian"), on four lessons of one sentence form, where the full and the prefix fingerprint naturally match, the product training method puts every lesson into one and the same bucket twice; at an output of five neighbours this eats two places of five and makes the late fourth lesson unreachable. One change, throwing away the repeats of the keys inside one training call, removes all the duplicates, reduces the state by 31.7 %, returns the fourth lesson into the output and preserves all four training controls, including after a cold reload.

**What the measurement did not do.** Other translation directions, other sentence forms, lessons with recognized semantic concepts and grammar features (there the full and the prefix fingerprint diverge, and there may be no duplicate), output sizes other than five, sets of more than four lessons, the behaviour with different buckets were not checked. The speed and the memory expense of the training were not measured comparably. No reference was assigned for the fifth request, therefore I do not claim a growth of accuracy. An independent check by another executor was not carried out.

**The exact source method and the proposed transfer.** `27.TranslationDomain/TranslationTrainedUnits.cs`, `ExecutorUnit.TrainOnExample`, lines 418–422. Now there stands:

```csharp
_knnStore.AddPair(example.SemanticSignature, input.SourceText, chosen.Text);

var sourceTokens = new TranslationSemanticTokenizer().Tokenize(input.SourceText, input.SourceLang);
_knnStore.AddPair(sourceTokens.PrefixSignature, input.SourceText, chosen.Text);
_knnStore.AddPair(sourceTokens.StructureSignature, input.SourceText, chosen.Text);
```

The proposed replacement (the decision is Luba's; the main code does not change by itself):

```csharp
var sourceTokens = new TranslationSemanticTokenizer().Tokenize(input.SourceText, input.SourceLang);

// One lesson takes one place under one fingerprint: repeating keys of this same
// example are thrown away. Different lessons are not collapsed with one another: the selection
// goes only over the list of keys inside one training call.
var signatureKeys = new[]
{
    example.SemanticSignature,
    sourceTokens.PrefixSignature,
    sourceTokens.StructureSignature
}.Distinct(StringComparer.Ordinal);

foreach (var signature in signatureKeys)
    _knnStore.AddPair(signature, input.SourceText, chosen.Text);
```

What a transfer will require but was not part of this experiment: checking the already saved checkpoints, since the duplicates remain in them, and for these either a one-time cleaning at the restoration is needed or a conscious decision to leave everything as it is; running the product checks of the translation, because the order inside a bucket will shift in the existing states; rechecking the sets where the full and the prefix fingerprint are different: there the change gives no effect and must be safe. The record of the candidate in the common register of changes was not made in this attempt: the register file and the folder of the corrections are occupied by a parallel session, therefore the candidate is set out here.

**A departure from the contract, named aloud.** In the folder of the test bench there are four files instead of
the three prescribed by the execution contract (the project file, the program, the launch
script). The fourth is the local rules for storing raw bytes
(`.gitattributes`): they switch off the conversion of line feeds for the files
of the results, so that the published bytes match what the only
run wrote. The pattern is taken from a neighbouring experiment
(`experiments-v2/RP01-MICRO/P2502/.gitattributes`). The root file of rules was not
touched: uncommitted edits of a parallel session lie in it. The Russian report
deliberately did not fall under this rule and remains comparable line by line. This departure does not affect the data,
the factor, the budget and the measurements.

**No new runs were made for the sake of writing the report.** All the numbers are taken from the only run, saved in this folder.
