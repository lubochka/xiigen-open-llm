# 03. The references of the report to the code: against the snapshot of the experiment and against the live tip

## Which code snapshot the report has in mind

**The report itself does not name the snapshot**: neither in line 15 (the references to methods and lines) nor in line 151 (the candidate for a change) is there a commit, an object hash or a file fingerprint. The anchor exists only outside the report:

- `Run-Experiment.ps1`, lines 51–62: the tip of the first reading `d190722004b0bc45e4ef343e3824d84e343c0374` and the pinned SHA-256 fingerprints of six product files, among them `27.TranslationDomain/TranslationTrainedUnits.cs` = `082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b`; the wrapper compares the content and not the tip (lines 182–195), and without a match it does not build (`exit 5`, line 202).
- `experiments-v2/_runners/P54-PHRASE-COMPOSITION-attempt-0001/head-attempt-01.txt`: the tip at the run `aab5e5143f2516b92b42ce82606759bb6b4ef0b2` (the parent of the publication commit). The report refers to this directory only as to "the logs" (lines 9 and 157), without an indication that the tip lies there.

I checked `git show <snapshot>:27.TranslationDomain/TranslationTrainedUnits.cs` with a count of the SHA-256: on `d1907220…`, `6e58d068…` (the snapshot of the card), `aab5e514…` and `70a1c253…` the file is one and the same: 1311 lines, the fingerprint equals the pinned `007814230cef…`. On the live tip `bca8ef846fca…` the file is different: 1704 lines, the fingerprint `bcc71dfc8ad2…`; between 30 October and 10 November it was changed by seven commits (`2004e81030c`, `d3df5e25723`, `1aaa3bcde57`, `7f0836d568a`, `0213a843012`, `a25f0cc918a`, `3f5aaa3db05`), and by the transfer `b46d1af4c900` (+107/−18 lines in this file). All the shifts of the numbers below are a consequence of later edits and not of references that were wrong originally.

## The table of the references

| No. | Where in the report | Declared | Against the snapshot `aab5e514` (= the pinned fingerprint) | Against the live tip `bca8ef84` | Verdict |
|---:|---|---|---|---|---|
| 1 | line 15 | `ExecutorUnit.TryComposeFromPhraseMappings`, lines 798–857 | the declaration on 798; the last `return` statement on 857; the closing brace 858 | the declaration on 1013, the body up to 1106 | confirmed against the snapshot; on the live code a shift of +215 |
| 2 | line 15 | `ExecutorUnit.TrainOnExample` (line 404) | the declaration on 404 | 591 | confirmed; a shift |
| 3 | line 15 | `AddPhraseMapping` (line 756) | the declaration on 756; the call from `TrainOnExample` on 455 | 971 (the call 652) | confirmed; a shift |
| 4 | line 15 | `ExecutorUnit.Execute` (line 264) | the declaration on 264 | 391 | confirmed; a shift |
| 5 | line 15 | the order: the exact memory → the assembly of a phrase → the dictionary of words → the associative memory | 267 the exact one; 270 the assembly of a phrase; 273 the dictionary of words; 283/287 the associative one (semantic or ordinary) | 399 → 402 → 405 → 420: the same order; the exact memory is now addressed by the pair "topic and source" (396–397) | confirmed on both |
| 6 | lines 19–28, the quotation of the code | seven lines of the greedy step + the closing brace | lines 826–835; **in the file between `matchedTokens += …` (830) and `i += …` (833) there stand two more lines, 831 `matchedPhraseSpans++;` and 832 `matchedPhraseTokens += phrase.SourceTokens.Length;`; in the quotation they are omitted without an omission mark** | the same lines on 1073–1082, inside the `else` branch | the quotation is **not verbatim**: two lines are omitted; the meaning of the greedy choice is not distorted |
| 7 | line 151 | lines 824–845: the greedy loop of the choice of a span | 824 `while (i < sourceTokens.Length)` … 845 `}`: exactly the loop | 1071–1092 | confirmed exactly; a shift |
| 8 | lines 34, 83, 101 | the coverage threshold 0.85 | 850 `coverage < 0.85` | 1098 | confirmed |
| 9 | lines 34, 101 | the relaxation for two or more repeating phrases, not less than 0.50 | 848–849 `matchedPhraseSpans >= 2 && … >= 0.50` | 1096–1097 | confirmed |
| 10 | line 34 | the check of the composition of the target for the direction | 854 `IsPhraseMapTargetCompatibleForDirection` | 1102 | confirmed |
| 11 | lines 85–87 | the address of the route `executor-en_ru-ordinary-source-knn`, the confidence 0.99, the verdict `TRANSLATED` | the address is assembled on 292; **the unit on this route sets the confidence 0.84 (line 291)**; 0.99 and the verdict are values of the flow: the consumer in the experiment goes through the orchestrator (`Program.cs` 1175–1197), and `arms.json` stores the answer of the flow | — | the address is confirmed; the number 0.99 is correct as an observation of the flow, but the report does not name the layer that set it (see file 09, defect of the report No. 4) |
| 12 | line 17 | the assembler sorts the phrases by decreasing length | 816 `OrderByDescending(entry => entry.SourceTokens.Length)` | 1034 | confirmed |
| 13 | line 34 | "the normalization of the keys… is repeated word for word" | 804–807 the normalization; in the copy `Program.cs` 876–879 | — | confirmed by the text of the copy |
| 14 | line 15 | "this memory is read by the ordinary consumer, `GetOrchestratorAsync` and the translation flow" | `Program.cs` 1175 `machine.GetOrchestratorAsync()`, 1186 `TranslationRoutingFlow.ScenarioId`, 1197 `RunAsync` | — | confirmed (a call of the real orchestrator) |
| 15 | line 9, 157 | the logs in `experiments-v2/_runners/P54-PHRASE-COMPOSITION-attempt-0001/`: `build-attempt-01.log`, `run-stdout-attempt-01.log`, `run-stderr-attempt-01.log`, `run-exitcode-attempt-01.txt` | — | all four exist and are tracked by Git; the fifth file `head-attempt-01.txt` is not named in the report | confirmed |
| 16 | line 32 | the limit of the enumeration 2^8 = 256; no more than eight meaningful words | `Program.cs` 125–126 `EnumerationCap = 256`; `MaxContentTokensForEnumeration` is used on 884 and in the guards 328–332 | — | confirmed |
| 17 | line 110 | a failure of the probes would have raised the return code 9 | `Program.cs` 375–380 `problems.Add(...)` at every probe that did not fall; 740 `exitCode = problems.Count == 0 ? 0 : 9` | — | confirmed |

In total: 17 references are checked; 17 are confirmed against the snapshot, of them one (No. 6) with a reservation about a quotation that is not verbatim, one (No. 11) with a reservation about the unnamed layer of the confidence. On the live tip the line numbers of Nos. 1–4, 6–10 are shifted by later edits; the order of the routes (No. 5) and the thresholds (Nos. 8–10) are preserved.

## The copy of the assembler in the source of the experiment: is the "word for word" claim true

`Program.cs`, lines 863–868 (a comment) and 869–935 (`Compose`): after the choice of the plan (the greedy one, `BuildGreedyPlan`, or the one by enumeration, `BuildEnumeratedPlan`, lines 890–893) the admission rules are repeated: the threshold 0.85 (903), the relaxation ≥2 spans and ≥0.50 (897–898), the normalization of the assembled text (915), the check of the composition of the target (916), an empty text (922). One factor: the choice of the plan at `enumerating && слов ≤ 8` (the number of words) (884–885). This agrees with the product lines 847–857 of the snapshot. I did not compare `BuildGreedyPlan`/`BuildEnumeratedPlan` themselves (lines 941–1134) with the product line by line; their fidelity is proven in the experiment by the control of the fidelity of the copy (6 of 6 rows): see file 05.

A difference of the copy that the report itself names (line 147): in the product the memory of phrases is walked in the order of insertion, in the copy in the order of the state snapshot (alphabetically); on these data the result is the same, which is confirmed by the control of the fidelity, which agreed.

## The references of the card to the code (for completeness)

The card, line 162: `TryComposeFromPhraseMappings` 798–857; `TrainOnExample → AddPhraseMapping` 453–455 and 756–760: everything matches the snapshot `007814230cef…` (453–455: the condition and the loop over `PhraseMappings` with a call of `AddPhraseMapping`; 756–760: the body of the method). The card, line 247, names an older snapshot `0b76ab950d8…` with a different object hash: I did not compare it (outside the work order).

## The live code after the transfer (for file 06)

On the tip `bca8ef84` the method `TryComposeFromPhraseMappings` (1013–1106) contains a branching: at `IsPhraseCoveragePlannerScope(tokens, sourceTokens)` (1043) the plan is chosen by the planner `TranslationPhraseCompositionPlanner.Plan(...)` (1050–1055), otherwise the former greedy loop stands word for word (1070–1092). The admission scope (1122–1144): only EN→RU, no more than `TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens` = 8 words (`TranslationPhraseCompositionPlanner.cs`, line 73), and not one source word has an accepted one-word translation. The comment in the code (1045–1049) directly names experiment 54 and the counterexample `close user session`.
