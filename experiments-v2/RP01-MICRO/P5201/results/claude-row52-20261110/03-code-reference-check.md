# The check of the references to the code: question 7

An analysis of the fifty-second row of the queue of experiments (identifier Q052). Every reference "file:line" from the reports is checked twice: against the snapshot of the code at the moment of the run and against the live code of the head of the branch `2f710d2b445a79ffc7d51dcd22c1b8956a852496`. I launched nothing; I used `git show <snapshot>:<path> | sed -n`, `sed -n` and `grep -n` on the live files.

## The code snapshot of the first attempt

The report of the first attempt does NOT name the code snapshot. It is recorded only in the launch logs: `experiments-v2/_runners/P52-SEMANTIC-ANNOTATION-attempt-0001/head.txt` = `703e3c5dd3a52f3dea308c1bbfcae9de167ac984` (a commit of 30.10.2026, an ancestor of the head of the branch).

Evidence: `cat head.txt` -> the value above; `git merge-base --is-ancestor 703e3c5dd3a HEAD` -> an ancestor.

## The fingerprints of the live product files read during the check

| File | Lines | SHA-256 | blob |
|---|---|---|---|
| 27.TranslationDomain/TranslationStructuredBatchBuilder.cs | 735 | 9a881dfbed9123b146c2b4ace95dd778d45790ccf31083c7eb4dabe80ceaa420 | e0f8fb71e1c53059a225ab2562a789222266c463 |
| 27.TranslationDomain/TranslationTrainedUnits.cs | 1703 | bcc71dfc8ad2ecd0b0bd3936c753d0aac29986d8dcb4565d69cf8ccf4d7d2a42 | a801d0c02cc61ab71fa9aa98ab2757498f0067c1 |
| 27.TranslationDomain/TranslationMachine.cs | 2189 | 865f4d788f29d1c0a4f88eccd5fdf421e64969c75ca64f301cead769999df50c | 1b69fb329936a45f3761dcc955a74a57ca4eafc4 |
| 27.TranslationDomain/TranslationDirectionAdapters.cs | 141 | 48b3c0db2d6086cdaf967ffcf9117f4ffa065a6c69b4589f1b7c76f0f9d49e33 | ce139d39cfab36b7e919c31398cacde225b952d5 |
| 27.TranslationDomain/TranslationSemanticTokenizer.cs | 812 | da2c0bebba70e2158d0a27208e4dbe239a803d0c6dc95f779e5990eeec24a86d | 2f47e75b2b977245faf441a3d641838b19c13e37 |
| Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs | 790 | aab9640b8184e55655aa56b388b0515d9d8cafe6474bd4448074abbaa3d63bc2 | (I did not compute it) |
| 27.TranslationDomain/TranslationVerifiedRuleTags.cs | — | (only the existence is checked: the class is declared on line 24) | — |

## The references of the report of the first attempt

| Reference in the report | On the snapshot 703e3c5dd3a | On the head 2f710d2b445 | Why it differs |
|---|---|---|---|
| `TranslationStructuredBatchBuilder.cs`, `BuildGeneralBatch` line 65 | CORRECT: line 65 `public static TranslationLearningBatch BuildGeneralBatch(` | does NOT match: the method is now on line 71 | the code was changed after the experiment (commits 1aaa3bcde57 02.11, 1c6eb412af3 01.11, 0213a843012 09.11) |
| the same file, line 98 `signature = AppendRuleTags(signature, BuildRuleTags(pair.Rejected));` | CORRECT word for word | does NOT match: line 98 is now `var sourceLanguage = SourceLanguageFor(direction);`; the call `BuildRuleTags(pair.Rejected)` is not in the file at all (grep -> 0) | the code was changed by the transfer 1c6eb412af3 (01.11): the source of the tags is only the verified side, lines 112–138 |
| the same file, `BuildRuleTags` line 434 | CORRECT: `private static IReadOnlyList<string> BuildRuleTags(string rejected)` | the method is not there; on line 434 stands `return phraseMarker?.Value ?? ExtractProductMarker(chosen);` | removed by the transfer 1c6eb412af3 |
| the same file, `AppendRuleTags` line 444 | CORRECT | now line 614 | a shift after the edits |
| `TranslationMachine.TrainStructuredBatchAsync` line 89 | CORRECT | now line 415 | the file was changed 03.11–10.11 |
| `TranslationTrainedUnits.cs` line 135 `_patternCorrections` | CORRECT: `_patternCorrections[example.SemanticSignature] = chosen.Pattern;` | now line 198 (the key is canonicalized: `TranslationSemanticKey.Canonicalize(...)`) | the code was changed on 02.11 (1aaa3bcde57 "a single key of a lesson") |
| the same file, line 418 `_knnStore.AddPair(example.SemanticSignature, …)` | CORRECT | now lines 612–619 | a shift |
| the same file, line 1008 `NormalizeMapKey` | CORRECT: `private static string NormalizeMapKey(string value)` | now line 1298 (`internal static`) | a shift |
| the same file, line 1109 `_requiredTermsBySignature` | CORRECT | now lines 1336, 1412 | a shift |
| `TranslationDirectionAdapters.cs` lines 117–140 `TrainedTranslationAdapter` | CORRECT: 117 `TranslateAsync(`, 140 `}` | CORRECT now as well: the file has not changed since 29.10 (`git log --since=2026-10-29` is empty) | — |
| `TranslationSemanticTokenizer.BuildRuleTags` lines 167–171 (in another place of the report 169–171) `AddTag("RU:TENSE:PAST")` on any verb | CORRECT: 169 `if (token.Pos == TranslationPos.VERB)`, 171 `AddTag("RU:TENSE:PAST");` | does NOT match: `BuildRuleTags` is now on line 277, `AddTag("RU:TENSE:PAST")` on 307, the condition is `reading == TranslationWordReading.VerbWithUnverifiedTenseGuess`; the comment 303–304: "That is exactly the previous guess, and it is not corrected here" | the code was changed on 09.11 (0213a843012, 486d8beeb8f); the defect "past tense on any verb" has remained in essence, which the cold panel of the second attempt confirms |

The outcome for the first attempt: 11 references; on the snapshot of the run 11 of 11 are correct; on the head of the branch 1 of 11 is correct (the adapters), the other 10 have shifted or been removed. The reason: the code was changed after the experiment; the report did not name the code snapshot (it is only in `head.txt` of the logs). The references were correct originally.

Evidence: `git show 703e3c5dd3a:27.TranslationDomain/TranslationStructuredBatchBuilder.cs | sed -n '65p;98p;434p;444p'` -> four lines word for word as in the report; `grep -n 'BuildRuleTags(pair.Rejected)' 27.TranslationDomain/TranslationStructuredBatchBuilder.cs` -> empty.

## The references of the report of the second attempt

| Reference | On the head 2f710d2b445 | Note |
|---|---|---|
| `TranslationStructuredBatchBuilder.cs` lines 112–138: "only the confirmed side serves as the source of the tag" | CORRECT: 112–114 the comment «The verified side is the only source; the "how it is wrong" side is not consulted here», 115 `Canonicalize(pair.VerifiedRuleTags)`, 125 `ReconcileTrainedTags`, 138 `AppendRuleTags(signature, BuildVerifiedRuleTags(...))` | after the commit of the attempt the file did not change (the last commit 0213a843012 is an ancestor of 8095693765f) |
| `TranslationTrainedUnits.cs`, `ExecutorUnit.Execute`, the first branch `_exactTopicSourceMap` | CORRECT: the field is line 371, the method 391, the reading 399; the key `TranslationExactSourceKey.Create(слова источника, тема)` (the words of the source, the topic): there are no rule tags in the key | the file was changed after the attempt (3f5aaa3db05 09.11 21:25, not an ancestor of 8095693765f); the branch is in place |
| `TranslationSemanticTokenizer.ComposeSignatures` | CORRECT: line 236, "the ONLY place that composes the full, prefix and structural keys" (223) | — |
| the training `TrainOnExample` of the units | CORRECT: lines 185 (the tokenizer), 591 (the executor) | — |
| "a search in TranslationStructuredBatchBuilder.cs gives zero such places" (of extracting the tags from the rejected side) | CORRECT: grep `BuildRuleTags(pair.Rejected)` -> 0; the remaining uses of `pair.Rejected` (139–143) are the type of the rejection, the phrase mappings, the rejected candidate, the agreements | — |

The outcome for the second attempt: 5 references, 5 of 5 are correct on the head. This report does not name the code snapshot either (it is determined only by the publication commit 8095693765f).

## The references of the card and of the registry to commits

All the named commits exist in the repository: cbf3b1d834c (the first attempt, 30.10), 1c6eb412af3 (the transfer under plan 105, 01.11), 76c1276584e (01.11), 790228c2561 (31.10), 6e58d068db4 (27.10), 630b2e797ae and c4d05a27963 (the reconciliation registry, 01.11).

Evidence: `git log -1 --format='%h %ad %s' <sha>` for each -> found.

Limitation: I checked the presence of the lines and methods in the text, not by execution; whether an appended tag is reachable by a request on the live code (line 138 still appends the tags to the key of a lesson) is not checked by this analysis.
