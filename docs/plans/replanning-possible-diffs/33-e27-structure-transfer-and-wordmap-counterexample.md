# E27: the transfer of the sentence structure and a specification of the path of the trained dictionary

Date: 2026-10-16. Only READ_ONLY_RESEARCH. Core `259c61769c3c`, helper N26-A from planning `959e3eb11c95`. No new translations, tests and training were started.

## What is confirmed

The old E27 and the present method `ApplyE27Reorder` really solve tasks of a different scale. The old mechanism rearranges the parts of a sentence by a structure indicated in advance; the present method swaps the neighbouring concepts `VALIDATE_CHECK` and `NULL_LITERAL` for the form "null check".

In [E27PatternReorderer.cs](../../../35.ExperimentsV2/Experiments/E27PatternReorderer.cs), lines 24–44, the baseline keeps the original order, and enhanced calls the rearrangement with the already set `SourcePattern`. In [the saved result of 1 May](../../../35.ExperimentsV2/results/E27-PATTERN-REORDERER/results/run-2026-05-01-001.json) exact-match grew from 0.2857 to 1 on seven cases. This is a useful fixed algorithm, and not a training of a neural model.

A specification of the count: **seven cases, six different kinds of structure**; SOV occurs twice. The library [PatternReorderer.cs](../../../35.ExperimentsV2/Infrastructure/PatternReorderer.cs), lines 12–68, contains SVO, SOV, VSO, IMPERATIVE_V, IMPERATIVE_VS, TOPIC_OV. The POS tags and SourcePattern in the control cases are set manually (`E27 :67–112`), therefore 7/7 does not measure the recognition of the structure from raw language.

The separate metric `IsSVO` in the same raw result equals **0.5714**, and not 1. Its heuristic checks the first noun/pronoun before the first verb (`PatternReorderer :78–84`); this is another condition than the correctness of the known imperative variants. Both metrics must not be presented as a single "100% grammatical correctness".

## An essential correction to the helper conclusion

The helper `26-NEW-E27-STRUCTURAL-REORDER-COVERAGE-LOSS-2026-10-16.md` correctly describes the narrowing of the transformation itself, but places it too narrowly only in the fallback branch after the other decisions.

In [TranslationTrainedUnits.cs](../../../27.TranslationDomain/TranslationTrainedUnits.cs) there are **two** read calls:

- `:314–315` — at the building of a fallback answer from the original words and the available translations;
- `:386–387` — inside **TryComposeFromWordMappings**, if the number of composed parts equals the number of the original tokens. This method is called before kNN (`:273–277`).

Therefore the statement "the trained dictionary always bypasses even the present E27 correction" is wrong. A fully covered dictionary can apply it. A partially covered dictionary skips it and is able to return an answer at `mappedTokens>=2` and a coverage of not less than half (`:389–400`). The coverage conditions, the order of the call and the transformation itself are three different causes, they must not be merged.

The body of `ApplyE27Reorder :731–741` really contains only a neighbouring swap. It does not accept `SourcePattern` and does not transfer the old table of sentence rearrangements. But a simple connection of the old table without a real recognition of the structure will not reproduce the old success either: in the experiment this structure was given in advance.

## The domain and causal limit

The old English word forms in the marked examples check concrete structural operations. They do not establish a universal order for Russian, English, SQL or C#. The current method has a narrow useful goal — the English combination "null check". This function can be kept and the missing structure researched without declaring the deterministic rules harmful.

The direct RP01 Student does not call this ExecutorUnit in the researched exam. Therefore the gap belongs first of all to the hybrid translation consumer. Its contribution to the zero RP01 free scores is not established.

## A future distinguishing experiment

Keep one trained word/phrase/kNN memory and one real parser. On new sentences compare separately the cases fully and partially covered by the dictionary; record which branch really returned the answer. In the structural comparison change only the rearrangement function, and get the SourcePattern from the same parser. The gold structure can be used only as a diagnostic upper limit, separately from the result of the ordinary consumer.

Count the keeping of the actor, the object, the negation and the meaning, and not only the closeness of the order to SVO. A wrong/unknown pattern must have a safe refusal or the keeping of the original structure, and not a forced "right" rearrangement. This is a design of a future check; the current result is a primary comparison of the source and a correction of a too wide helper conclusion.
