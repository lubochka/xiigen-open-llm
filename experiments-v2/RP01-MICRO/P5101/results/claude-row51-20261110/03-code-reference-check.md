# A check of the references of the report against the live code (a reading only)

The way: I opened each reference of the report to the product in the live tree at the head
`e83985475161c0a9648234867edb779b96303fc9` and read whether the code says what
the report asserts. The product was not edited. There is nothing to open the historical snapshot with:
git commands are forbidden by this work order, therefore I cannot prove "how it was on 30 October"
and do not pretend that I can.

## The main fact that explains most of the discrepancies

The run of the experiment went at the head `5068766db7d95d3c750cb8af88609f94e663eabf`
(it is recorded in `head.txt` of the journal of the run on 30 October). The card in the block of the audit of
1 November (lines 21–31) directly reports: the typed key of topic/source and a strict
import of old snapshots **are introduced into the product** by the commit `513965c79a21`, the address ones
8/8, a fresh load 4/4.

That is, after the experiment the product changed exactly in the place that the experiment
studied. Therefore four references of the report to line numbers today point to the wrong
place. The class of the defect named in the work order, "an assertion with a reference that
the reference itself does not confirm", is formally applicable: something else is written at the stated address
today. But the reason here is not an invention but a shift of the numbering; and it is
aggravated by the fact that **nowhere in its text does the report name the snapshot
of the code to which its line numbers refer**. This is the correctable defect:
a reference without a snapshot becomes uncheckable after ten days.

## The table of the check

| Reference of the report | What is at this address today | Total |
| --- | --- | --- |
| The file `27.TranslationDomain/TranslationTrainedUnits.cs` (line 15) | exists, 1703 lines | confirmed |
| "The field `_exactSourceMap` (line 251)" (line 194) | line 251 is the declaration of the method of measuring the accuracy `MeasureAccuracy`. The name `_exactSourceMap` **does not occur in the file even once**. Today the field is called `_exactTopicSourceMap` and is declared on line 371 as `Dictionary<TranslationExactSourceKey, string>` | **not confirmed: the name and the line are outdated** |
| "`ExecutorUnit.TrainOnExample` (line 413): `_exactSourceMap[NormalizeMapKey(input.SourceText)] = chosen.Text`" (lines 15–16) | the class `ExecutorUnit` begins at 338, its `TrainOnExample` at 591; line 413 is a comment about the threshold of the search over neighbours. Today's record of a lesson (lines 601–606): the key is assembled by the common builder `TranslationExactSourceKey.Create(input.SourceText, input.TopicDomain)` and written into `_exactTopicSourceMap` | **not confirmed: the line is outdated, and the record itself already contains the topic** |
| "The same address is read by `ExecutorUnit.Execute` (lines 266–268)" (line 17) | lines 266–268 are the inside of `MeasureAccuracy`, a comparison of a parsing sample. `Execute` is declared on line 391 | **not confirmed: the line is outdated** |
| "The topic of the request reaches the executor… but does not enter the address and is not used in `Execute` at all" (lines 17–20) | today `Execute(SemanticTokenSequence tokens, string topicDomain)` (line 391) builds the key from the topic (lines 396–397) and reads the cell of this topic only (line 399). The comment of the code directly says: "The request topic is no longer ignored" | **not confirmed on the live code: the assertion referred to the state before the introduction** |
| "The topic is passed by `TranslationDirectionAdapters.cs`, line 125" (lines 18–19) | line 125 literally: `var candidate = _executor.Execute(tokens, request.TopicDomain);` | **confirmed exactly, line for line** |
| The training chain of arm A: `TranslationMachine.TrainStructuredBatchAsync` → `ExecutorUnit.TrainOnExample` → the state → `GetOrchestratorAsync` → `RunAsync` (lines 21–22) | `TrainStructuredBatchAsync` exists: `TranslationMachine.cs`, line 415. `TrainOnExample` of the executor is line 591. The chain is confirmed as a product one | confirmed |
| "As a separate task, the compatibility with the snapshots (`ExecutorUnitCheckpoint.ExactSourceMap`)" (lines 203–206) | the field exists, but today the export writes it **empty on purpose** (line 717) and adds two new ones: `ExactSourceKeyVersion` = `TranslationExactSourceKey.ContextualTopicVersion` (718) and `TopicSourceMap` (719). The import restores the memory from the paired address through `TryCreateFromStoredPair` (lines 748–750) | **it is confirmed that the task existed; and it is confirmed that it is already solved, and more strictly than the report proposed** |
| The proposal of the report: old records without a topic "must either be read as the topic `general` or be marked with a version of the scheme" (lines 204–206) | the live code chose the second way and **directly refused** the first: the comment on lines 744–747 says that the topic of an old file is not restorable, therefore it is "never silently renamed into general", and the checker rejects an old non-empty dictionary by the source | a discrepancy in favour of the product: a stricter variant is chosen |
| "The existing protection of the path of nearest neighbours for EN→RU requires at least two common meaningful words" (lines 173–175) | confirmed by three places: the constant `EnRuOrdinaryKnnMinimumSharedSourceTokens = 2` (line 351), the check `if (overlap < …)` (line 1256), the dropping of little informative words before the count (lines 1265–1269); next to it the threshold of similarity of the source 0.60 (line 350) | **confirmed** |
| The proposal of the report: on the exact path at a miss to record the outcome "there is no match by the topic" in the name of the path of the answer or in the diagnostics (lines 199–202) | in the live `Execute` at a miss the control silently goes to the path of phrases, then of words, then of neighbours; there is **no** separate observable outcome "there is no match by the topic" on the exact path | **not implemented: this is an open work** |
| The host of the experiment `experiments-v2/RP01-MICRO/P5101/Program.cs`, the class `ExperimentalExecutorUnit` (lines 24–25) | the class is declared on line 74 | confirmed |
| "Exactly three places are changed, marked with the words «ФАКТОР A/B» (THE FACTOR A/B)" (lines 26–28) | the word «ФАКТОР» (FACTOR) occurs in 6 lines: 68 and 82 are explaining comments, and there are **four** marked places in the code: the builder of the key `BuildExactKey` (113), the reading (131), the refusal "there is no match by the topic" (138), the record (219). Besides, the copy adds a harness of the measurement not marked by the factor: the set of known sources `_knownNormalizedSources`, the fields `LastExactOutcome`, `LastNormalizedSource` and the counters | **inexact: three logical changes, but four marked places and an additional harness** |
| "The copy is put into the real route flow `TranslationRoutingFlow` next to the real parser of words and the checker" (lines 30–32) | real `SemanticTokenizerUnit` (769), `QualityVerifierUnit` (770) and `TranslationRoutingFlow` (778) are created in the host; the executor-copy is put into this flow (771) | confirmed |
| The source "the journals of the run `experiments-v2/_runners/P51-TRANSLATION-CONTEXT-attempt-0001`" (line 8) | the directory exists: `build.log` (33 748 bytes, not a single line `error CS`), `head.txt`, `run-exitcode.txt` = 0, `run-stdout.log`, `run-stderr.log` = 0 bytes | confirmed |
| The source "the passport…, the block `P51-PRIMARY-01`, lines 1–33" (line 8) | the block `P51-PRIMARY-01` takes lines 59–90 of the card today; lines 1–33 are the entry block of the executor, addition 116 and the block of the audit. The reference does not lead to the named block | **not confirmed: the reference to the lines of the card is wrong** |

## A separate finding: a discrepancy of the copy and the product in the record to the neighbours

The live product records a pair to the neighbours by the **canonical** key:
`_knnStore.AddPair(TranslationSemanticKey.Canonicalize(example.SemanticSignature), …)`
(line 612). The copy of the experiment records the signature **as it is**:
`_knnStore.AddPair(example.SemanticSignature, …)` (line 225 of the host).

This is not a proof of a wrong copy. The comment of the live code (lines 608–611)
itself says that "before, the key of the training row as it is stood here", that is,
the form of the copy matches what was in the product before a later repair.
There is nothing to check this by the history with (git is forbidden by the work order), therefore the conclusion is this:
the discrepancy is explained by a late change of the product and not by a distortion of the copy, and
the control of the fidelity of the copy («ИДЕНТИЧНО» (identical) in all four answers) confirms
the fidelity of the copy on its own snapshot.

## A summary of the references

- confirmed exactly: 7 references (including the most important one for the conclusion,
  the threshold of two common words on the path of neighbours, and the passing of the topic in the adapter, line
  for line);
- not confirmed because of the shift of the numbering after the introduction: 4 references
  (the field and its line, the line of the record of a lesson, the line of the reading, the assertion "the topic is not used in
  `Execute` at all");
- a wrong reference to the lines of the card: 1;
- an inexact count of the marked places in the host of the experiment: 1;
- a proposal of the report already fulfilled in the product more strictly than proposed: 1;
- a proposal of the report not fulfilled to this day: 1 (the observable outcome "there is no
  match by the topic" on the exact path).

Not one of the checks revealed an assertion that would contradict the code **on
the snapshot of the experiment**. All four misses are a consequence of the product having gone ahead
and the report not having tied its line numbers to a snapshot.
