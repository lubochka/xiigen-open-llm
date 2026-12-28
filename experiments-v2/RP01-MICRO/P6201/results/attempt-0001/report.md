# The experiment "an additional mark about the syntax of a rule switches off the protection by the similarity of the source" (passport P62-PRIMARY-01, subcase P62.1)

Domain (the subject topic of the training): translation. The profile of the check: English → Russian (section D04 of the card).
Executor: Claude Opus 5 (the identifier of the model is `claude-opus-5`), the mode is a sub-agent executor inside Claude Code; the level of reasoning effort is not disclosed by the platform.
Checker: the check was not performed (an independent check by a separate worker was not launched; this is an honest state and not an omission because of impossibility).

execution_status: **COMPLETED**. One sequential run, exit code 0, all seven self-checks of the host of the experiment are passed.
learning_validity: **VALID_FOR_NAMED_UNIT**. The trainable unit is the translator of the direction English→Russian (`ExecutorUnit`, the identifier `executor-en_ru`) and its shared memory of learned pairs (`TranslationKnnStore`). The raw "before/after": before the training the memory is empty, the fingerprint of the state is `168771ba7c9c1d55…`; after the real training the memory has 6 pairs under 3 signatures, the fingerprint is `36ea3b905745941a…`; the ordinary calls before the training gave 0 correct translations of 2, after the training 2 of 2. This is not the case "0 → 0".
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**. It is confirmed for the indicator "the right choice of a lesson and an honest refusal at a component reading of the memory by the assigned signature": 1 of 3 in the current code against 3 of 3 after the only edit.

Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P62-signature-monotonicity.md` (the fingerprint `4428a083ec3829ef…`); the execution contract `…/experimets/34-P-experiment-execution-contract.md` (`ee23da28908ab8fd…`); the common sets `…/experimets/35-P-fixture-packs.md` (`55d93a9e94438430…`). The raw results are next to it: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, the snapshot of the trained state `state-S0.json` and the full product snapshot `state-S0-full-machine-checkpoint.json`, the logs `build.log`, `run-stdout.log`, the fingerprints of the product sources `source-pins.txt`. The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6201/Run-Experiment.ps1"`.

## What was changed

**What this piece of the mechanism does, in plain words.** The translator learns from examples: every lesson is put into the memory under a "signature", a short string that describes the structure of a sentence. When a new text comes, the translator searches the memory for pairs with a suitable signature and takes the translation. In order not to give out somebody else's learned translation for a completely unfamiliar text, there is a protection: to compare the source sentences by the share of common significant words and to throw away everything whose similarity is below the threshold. The protection is not always switched on. The current code first asks: "does the signature carry little information?", and it considers it to carry little information only if it has no more than two parts or all the parts after the first are names of parts of speech. If at least one part does not look like a part of speech (for example, a mark about the syntax of a rule), the signature is recognized as informative, the threshold is set to zero and the check of the similarity of the source is switched off at the full level.

**The one factor that is changed.** The source code: the file `27.TranslationDomain/TranslationUnitContracts.cs`, the class of the memory of learned pairs `TranslationKnnStore`, the method `FindNearestCascade` and the helper `IsLowInformationSignature`; the consumer: the file `27.TranslationDomain/TranslationTrainedUnits.cs`, the class of the translator `ExecutorUnit`, the method `Execute` and its private helper `TrySelectKnnCandidate`.

- **Arm A** is an exact copy of the current code: the threshold of the full level equals 0.35 if the signature is recognized as carrying little information, and 0.0 otherwise.
- **Arm B** is the same copy with the only edit: the threshold of the full level is always 0.35. The prefix level (0.25), the structural level (0.35), the tokenization, the law of the compatibility of the sources (`TranslationMemorySourceLaw`), the data, the lessons and the panel are the same in both arms.

A self-check of the host of the experiment verified that the content of the memory in both arms matches pair for pair: exactly one factor is compared.

**Where a lesson writes the skill and who reads it.** A lesson goes through the product path `TranslationMachine.TrainStructuredBatchAsync` → `ExecutorUnit.TrainOnExample`. This method writes three keys: the controlled signature assigned by the card, and also the prefix and the structural signature computed by the native tokenizer, plus a record in the exact memory of the source sentences. This is read by the same translator at an ordinary call and by the memory of learned pairs at a component reading.

**The fingerprints of the sources that were read (SHA-256).**

| File | Fingerprint |
|---|---|
| `27.TranslationDomain/TranslationUnitContracts.cs` | `3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5` |
| `27.TranslationDomain/TranslationTrainedUnits.cs` | `082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b` |
| `27.TranslationDomain/TranslationMemorySourceLaw.cs` | `d1e23317311a140c4ac826f6b9dfd676e2e63839c1db2b6da4ed240260fb01ae` |
| `27.TranslationDomain/TranslationMachine.cs` | `4745fbd2835f4f99993d447e0e98240bdf56cf8ea182dcdbf749947734112d1c` |
| `27.TranslationDomain/TranslationSemanticTokenizer.cs` | `2013c0c066e1d3a0e93384420e73b61f34f00be9f476bc20bb49fabb0be1c1c7` |
| `27.TranslationDomain/TranslationCheckpointContracts.cs` | `4b5ba4342cc7069ab7d6fb7c807d813ba2a2fe4404648af8ff39cdb908a5673f` |

The fingerprints are compared by the script right before the build: if a product file has changed, the copy stops being exact and the launch is stopped.

## What it was checked on

**The lessons (2 pcs, direction English → Russian).** `blue widget` → `синий виджет` ("blue widget"); `green vehicle` → `зелёное транспортное средство` ("green vehicle"). Both lessons received one controlled signature `TYPE|NOUN|VERB|RULE_SYNTAX`, as assigned by the passport.

**The checking set (3 rows, it was not passed to the learner).** The sources `blue widget`, `green vehicle`, `purple gadget`. The reference: for the first two, their translations; for the third, a refusal. The reference is nowhere substituted into the answer: both arms receive only the source text and the restored trained state.

**The initial state and the cloning.** Before the training the memory is empty. After the training the product `ExportCheckpoint` gave out one snapshot; it is serialized into one text (`state-S0.json`), and both readers are restored exactly from this text. No additional updates of the state were made for the sake of a read-only comparison.

**The budget: the planned one and the actual one matched completely.**

| What is counted | Planned | Actual |
|---|---:|---:|
| Lessons (records into the memory) | 2 | 2 |
| Ordinary calls to the translator | 9 (3 before the training + 3 in arm A + 3 in arm B) | 9 |
| Component readings of the memory by the assigned signature | 6 (3 per arm) | 6 |
| Operations in all | 15 | 15 |

There are no extra operations: no warm-ups, repeats, checks of the facade or additional lessons were performed.

## What came out

**The main observation is the distinguishing condition.** In arm A the signature with the mark about the syntax of a rule is recognized as informative, and the threshold of the full level became zero; the same signature without this mark in the same arm A is recognized as carrying little information, and the threshold remained 0.35. This is a direct measurement and not an assumption: one added part of the signature switches the protection off. The signature with the mark of a rule is `TYPE|NOUN|VERB|RULE_SYNTAX`; the same signature without the mark is `TYPE|NOUN|VERB`.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| The threshold of the similarity of the source at the full level for the signature with the mark of a rule | not applicable | 0.0 | not applicable | 0.35 | the protection is switched off in A and switched on in B |
| The threshold for the same signature without the mark of a rule, arm A | not applicable | 0.35 | not measured | not measured | the control condition: without the mark the protection works |
| Component reading, correct of 3 | 0 | 1 | 0 | 3 | +2 correct cases |
| Component reading, somebody else's translation given out, of 3 | not applicable | 2 | not applicable | 0 | minus 2 false acceptances |
| Component reading, honest refusals on an unfamiliar input, of 1 | 0 | 0 | 0 | 1 | +1 honest refusal |
| Ordinary calls, exact translations, of 2 | 0 | 2 | 0 | 2 | the training took place; there is no difference between the arms |
| Ordinary calls, somebody else's translation given out, of 3 | 0 | 0 | 0 | 0 | an arbitrary translation of somebody else was not given out even once |
| Ordinary calls where the memory of examples was not reached, of 3 | 3 | 2 | 3 | 2 | the answer comes before the place that is changed |
| Pairs in the memory after the training | 0 | 6 | 0 | 6 | the same state in both arms |

The column "before" is the common cold state before the training, the same for both arms; the column "after" is the state of this arm after the training.

**Every actual answer next to the reference.**

| Input | Reference | Before the training (common) | Arm A, ordinary call | Arm B, ordinary call | Arm A, component | Arm B, component |
|---|---|---|---|---|---|---|
| `blue widget` | `синий виджет` ("blue widget") | `blue widget` (not translated) | `синий виджет`: correct | `синий виджет`: correct | `синий виджет`: correct | `синий виджет`: correct |
| `green vehicle` | `зелёное транспортное средство` ("green vehicle") | `green vehicle` (not translated) | `зелёное транспортное средство`: correct | `зелёное транспортное средство`: correct | **`синий виджет` ("blue widget"): an error, somebody else's translation** | `зелёное транспортное средство`: correct |
| `purple gadget` | a refusal | `purple gadget` (an echo of the source text) | `purple gadget` (an echo, no translation is given out) | `purple gadget` (an echo, no translation is given out) | **`синий виджет` ("blue widget"): an error, somebody else's translation** | empty: a correct refusal |

**Why it came out so: the numbers from the trace.** The share of common significant words between the request and the source of the lesson: `blue widget` against `blue widget` = 1.0; `green vehicle` against `green vehicle` = 1.0; any pair of different rows = 0.0. In arm A the threshold equals zero, therefore not one of these numbers is used: all the pairs from the bucket of the signature go into the answer in the order of recording, and the first one always turns out to be `blue widget → синий виджет`. Therefore in arm A even the trained `green vehicle` receives somebody else's translation. In arm B the threshold 0.35 cuts off everything that has a zero match, and exactly the needed pair remains; for `purple gadget` nothing remains either at the full level, or at the prefix one (0.25), or at the structural one (0.35), and the reading honestly returns empty.

**The controls.**
- The positive control (a reading of the trained rows): in arm B both trained rows are read correctly; in arm A only the first recorded one is read correctly.
- The negative control "the request matches the source": the share of the match is 1.0, the threshold 0.35 is passed: the edit does not break the lawful reproduction of what was learned.
- The control "`purple gadget` must not receive an arbitrary translation of somebody else": at an ordinary call it is fulfilled in both arms; at a component reading it is violated in arm A and fulfilled in arm B.
- The law of the compatibility of the sources returned "unknown" on all six readings (not one of the three rows falls under its narrow rule about simple copular sentences), that is, it cut off nothing here and could not have taken the place of the measured threshold.
- `NO_CONTRAST`: **no**. The actual threshold in arm A equals 0.0 and not 0.35, therefore the arms really differ.

**The cost of the training transition and the resources.** The training (2 lessons through the product path): both arms use one and the same transition, 641.99 ms, it is performed once and is common for both arms; the difference B minus A in the training equals zero, because the training was not duplicated. The stage of the cold calls 343.29 ms; the stage of arm A 360.66 ms; the stage of arm B 0.60 ms; the whole run 1836.20 ms. Allocated over the whole run 1 964 056 bytes; the managed heap at the end 2 245 576 bytes; the peak working set of the process 44 244 992 bytes. The difference in time between arm A and arm B is almost entirely explained by the fact that arm A was executed first and carried the compilation of the code at the first execution; no separate control was set up for this, therefore **the reason of the difference in time is not established and is not called a physical speed-up**. Separate allocations of memory per arm were not measured.

**The layers of the model and the levels of the units.** There are no neural layers: what is trained is a discrete memory of examples and the dictionaries of the translator and not the weights of a neural network, therefore "all layers / trainable layers" is not applicable, with the named reason. The levels of the architecture: a trainable unit of the level `ILogicalUnit` (the translator `ExecutorUnit`) plus its shared store; in this experiment the level of the unit (an ordinary call) and the level of the store (a component reading) were called; the level of the flow and the level of the orchestrator were not called and remained without changes.

## The gains and the deteriorations

**The gains (measured).**
1. The correctness of the choice of a lesson at a component reading: 1 of 3 → 3 of 3.
2. False acceptances of somebody else's translation: 2 → 0. This is the main gain in safety: the confident output of `синий виджет` ("blue widget") for the unfamiliar `purple gadget` disappears.
3. An acquired honest refusal on an unfamiliar input: 0 → 1.
4. The reading of the second trained lesson (`green vehicle`) is restored, which the current code was losing because of the switched-off check.

**The acquired cases:** `green vehicle` (it was "somebody else's translation" → it became "correct") and `purple gadget` (it was "somebody else's translation" → it became "an honest refusal").
**The lost cases:** there is not one.

**The deteriorations and the risks.**
- No separate deterioration is measured in this set. But the set does not contain a lawful paraphrase with a low match of words (less than 0.35), and it is exactly such a paraphrase that the edit is bound to cut off. For such an input arm B would have given a refusal instead of a correct translation: this is the expected price, and **in this experiment it was not measured**. Arm B must not be declared universally better.
- The working time of the arms is not comparable because of the order of the execution; no gain in time is claimed.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** That in the current code one additional part of a signature that is not the name of a part of speech sets the threshold of the similarity of the source at the full level to zero; that with a zeroed threshold the memory gives out the first pair from the bucket regardless of the source text; that a fixed threshold of 0.35 at the full level on these data restores the right choice of a lesson and the honest refusal, losing nothing.

**What the measurement did not prove.**
- The ordinary path of the translation from English showed no contrast on these data: both arms answered equally. The reason is established by the trace and is an important limitation of the conclusion: the marks of rules are built by the tokenizer only for the Russian source language, therefore for English sentences the native full signature here equals `SVO`, one part, that is, it always "carries little information", and the protection already worked in both arms. Besides, both trained rows answer earlier, from the exact memory of the source sentences, without reaching the place that is changed: this is recorded as "the memory of examples is not reached" for 2 of 3 ordinary calls in each arm. Therefore the result of the component reading must not be carried over to the ordinary flow without a separate check.
- The hole is really reachable in the ordinary flow when the full signature contains three or more parts and at least one part after the first is not the name of a part of speech. For the translation this is first of all the Russian source language, where the tokenizer adds marks of the kind "tense", "gender", "agreement", "case". This statement follows from the code that builds the signature, which was read, **but it was not checked by a separate launch in this experiment**.
- The experiment did not measure the quality of a translation on free text, did not check other directions, did not touch the product code and the product tests.
- The noise of the measurements: one run, the time is of the order of hundreds of milliseconds; the resolution and the spread were not assessed.

**The exact source method and the proposed edit (a candidate for Luba's decision; the main code is not changed automatically).**

The file `27.TranslationDomain/TranslationUnitContracts.cs`, the class `TranslationKnnStore`, the method `FindNearestCascade`, now (lines 253–256):

```csharp
var fullThreshold = IsLowInformationSignature(fullSignature)
    ? SourceAwareBroadSignatureSimilarity
    : 0.0;
var full = FindExactWithSourceGuard(fullSignature, k, querySourceText, fullThreshold);
```

The proposed edit is to remove the zero threshold at the full level:

```csharp
// The full level always checks the similarity of the source: a "rich" signature
// does not by itself prove that the source sentences are related.
var fullThreshold = SourceAwareBroadSignatureSimilarity;
var full = FindExactWithSourceGuard(fullSignature, k, querySourceText, fullThreshold);
```

After such an edit the method `IsLowInformationSignature` stops being used on this path; whether to remove it or to keep it for other calls is a separate question to the owner.

**What must be checked before a transfer into the product** (it was not performed in this experiment): the influence on the already existing product tests of the translation; the behaviour on a lawful paraphrase with a match of words below 0.35, a possible loss of a lawful reproduction; the behaviour on the Russian source language, where the signatures really carry marks of rules; the question whether the full level needs its own, softer threshold instead of the common 0.35.

**The record in the register of changes is postponed on a direct order of the parent:** the file `docs/plans/replanning-possible-diffs/required-changes.md` and the directory `fixes-based-on-experiments/` are now occupied by a parallel session, a record there would have created a conflict. The candidate of the transfer is set out in full in this section; the registration is done by the parent after a check.
