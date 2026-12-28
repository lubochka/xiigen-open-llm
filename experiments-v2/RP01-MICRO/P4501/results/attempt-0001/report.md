# The experiment "does the reordering of the parts of an answer read the trained translation memory" (P45-PRIMARY-01): it does not: the decision of the reordering turned out to be the same on an empty, a trained and a deliberately changed memory in all forty-eight probes, while the answer of the machine itself changed eight times of eight with the same change of the memory; and on the path of the answer the reordering was not executed even once, because the trained memory answers earlier, and therefore there is honestly no contrast between the two readers

The domain: translation (the profile of the check "EN→RU", D04). The subject matter of the trainable unit is the translation from English into Russian.
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the mode of the reasoning effort requested by the owner is "xhigh"; the actual effort is not disclosed by the platform.
The checker: an independent check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the executive translation unit `TranslationDomain.ExecutorUnit`, direction EN_RU, identifier `executor-en_ru`. The writer is `TranslationMachine.TrainStructuredBatchAsync` → `ExecutorUnit.TrainOnExample`, the state is the file [states/shared-trained/checkpoint.json](states/shared-trained/checkpoint.json), the ordinary consumer is `TranslationMachine.GetOrchestratorAsync()` → the routing flow → the adapter of the trained direction → `ExecutorUnit.Execute`. The raw data before: 0 exact matches of 8 on the training panel and 0 of 8 on the examination one, all the answers are the regular fallback path `[EN_RU:BOOTSTRAP] …`. The raw data after: 8 exact of 8 on the training panel, the fingerprint of the trained state changed from `e2171553…` to `fe7fd931…`. This is not an outcome "0 → 0".
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON on the indicator "does the decision of the reordering match on an empty, a trained and a changed trained memory": 48 probes of the place of the reordering, 16 pairs "row and arm", **0** differed. The comparison is valid: both readers got one and the same trained state with matching fingerprints, one and the same panel of eight rows and one and the same reference.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P45-learned-reordering.md` (the current block, lines 1–20; the assigned comparison is line 14; the budget is line 16; the controls are line 17; the profile D04 is lines 227–241); the source code and the consumer `27.TranslationDomain/TranslationTrainedUnits.cs` (`ExecutorUnit.Execute` and `ApplyE27Reorder`) and `35.ExperimentsV2/Experiments/E27PatternReorderer.cs`; the set T-ENRU is `35-P-fixture-packs.md`, lines 119–141; the contract of execution `34-P-experiment-execution-contract.md`; the rules of validity `30-failure-recovery-and-learning-validity.md`; the composition of the data `32-training-set-and-inference-contract.md`; the means of starting and waiting `31-tool-discovery-and-wait.md`; the report of the forty-second experiment `experiments-v2/RP01-MICRO/P4201/results/attempt-0001/report.md`. The raw evidence is [before.json](before.json), [arms.json](arms.json), [after.json](after.json), [metrics.json](metrics.json), [status.json](status.json), the snapshots of the state in [states/](states/), [product-source-reconciliation.json](product-source-reconciliation.json), [product-source-reconciliation-runtime.json](product-source-reconciliation-runtime.json), [product-source-pins.json](product-source-pins.json), [source-hashes.json](source-hashes.json), [build.log](build.log), [run-stdout.log](run-stdout.log), [run-stderr.log](run-stderr.log), [run-exitcode.txt](run-exitcode.txt), [head.txt](head.txt), [timing.json](timing.json). The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4501/Run-Experiment.ps1"`. Exit code 0.

## The check profile is assigned by the architect

The current block of the passport lists seven applicable profiles of the check and assigns none of them in the block itself. The profile "EN→RU" (D04) was assigned by **the architect of the parent session**: the subject of the experiment is directly limited to the direction English → Russian, and the card forbids adding the reverse direction. This is a decision of the architect and not a record of the card itself.

## What was checked, in one question

The translation machine, when assembling a Russian sentence, can reorder its parts. Now a simple fallback reordering stands in this place. The experiment put the rules of the historical reorderer into the same place and asked one thing:

**does the reordering read the trained translation memory, or does it work past it.**

The question is not an idle one. If the reordering reads the memory, a training can improve the order of the words. If it does not, no training will correct the order, and it is not the training that must be mended but the link itself.

## The trap of the card, already measured by a neighbouring experiment and therefore not repeated

The card orders equal arms to be created by **an export and an import** of the state (`ExportAsync` / `ImportAsync`). The forty-second experiment already measured this on the same machine and the same set:

| Way | Right of 8 on the training panel | Records in the neighbour memory |
|---|---:|---:|
| The real pair `SaveCheckpointAsync` + `LoadCheckpointAsync` | **8 of 8** | 24 |
| The export `ExportAsync` + the import `ImportAsync` | **0 of 8** | **0** |

Both operations return a success: there is no refusal, there is an empty transfer. The export's field of the reference to the snapshot is an assembled string `translation-machine/<version>/checkpoint`; no file exists at it (`TranslationMachine.cs`, line 218 at the moment of the run: [product-source-pins.json](product-source-pins.json)).

**This was not measured again.** The equal arms are created here by the real pair of saving and loading, and the equality is proved by the match of the fingerprints of the trained state: the common one `fe7fd931…`, arm A `fe7fd931…`, arm B `fe7fd931…`. This is recorded as a known defect of the setup, confirmed by the forty-second experiment.

## What was executed from the product and what had to be copied

| Link | Where it lives | How it takes part |
|---|---|---|
| The translation machine: training, snapshot, load, ordinary consumer | `27.TranslationDomain/TranslationMachine.cs` | **is executed from the product via a reference to the project** |
| The trainable executive unit and its four dictionaries | `27.TranslationDomain/TranslationTrainedUnits.cs`, `ExecutorUnit` | **is executed from the product** (reader A is the whole unchanged product) |
| The nearest-neighbour memory | `27.TranslationDomain/TranslationUnitContracts.cs`, `TranslationKnnStore` | **is executed from the product**: its members `AddPair` and `FindNearestCascade` are public and were not copied |
| The native parser: the pattern of the structure of a sentence | `27.TranslationDomain/TranslationSemanticTokenizer.cs` | **is executed from the product**; only it gives arm B the pattern of the structure |
| The routing flow and the regular fallback adapter | `TranslationRoutingFlow.cs`, `TranslationDirectionAdapters.cs` | **is executed from the product** |
| The rules of arm B | `35.ExperimentsV2/Infrastructure/PatternReorderer.cs` | **is executed from the product**: exactly those rules that the historical experiment E27 calls (`E27PatternReorderer.cs`, line 39) |
| The numerical designations of the structure of a sentence | `12.SemanticCompiler/Translation/PatternClassifier.cs` | **is read from the product** |
| The place of the assembly of the answer `ExecutorUnit.Execute` and the reordering itself `ApplyE27Reorder` | the same, `TranslationTrainedUnits.cs` | **a narrow copy in the host of the experiment** |
| The adapter of the trained direction `TrainedTranslationAdapter` | `TranslationDirectionAdapters.cs` | **a narrow copy in the host of the experiment** |

**Why a copy was needed.** The place of the assembly of the answer and the reordering itself are declared private (`private` and `private static`), and the adapter of the trained direction is internal (`internal`) and tightly coupled to the private unit. It is impossible to call them from outside and replace one step in them. This experiment did not change the accessibility of the product members, contract 34 explicitly forbids this. Therefore the place of the assembly of the answer is repeated line for line in `Program.cs` with a full header: the source, the date, the fingerprint of the source `00781423…`, the head of the branch when the copy was taken, a line-by-line list of what was carried over (26 items with line numbers) and a line-by-line list of what was **not** carried over with a reason for each item.

**The fidelity of the copy is proved by a number and not by a promise.** A control beyond the budget ran the same eight examination rows through the same copy but with the **product** reordering. The answers matched the unchanged product **8 of 8**, and not only the content matched but also the place of the return: in all eight cases the answer returned from the neighbour memory, the adapter `executor-en_ru-ordinary-source-knn`. So any difference of the arms would have to be attributed to the reordering and not to the copy.

## Where the skill lies and who reads it

- **The writer** is `TranslationMachine.TrainStructuredBatchAsync`, which distributes a batch of lessons among the units and calls the real trainable receiver: `TranslationMachine.cs:112`: `trainer.TrainOnExample(example);`.
- **What exactly a lesson writes** is `TranslationTrainedUnits.cs:415`: `_exactSourceMap[exactSourceKey] = chosen.Text;` and `:418`: `_knnStore.AddPair(example.SemanticSignature, input.SourceText, chosen.Text);`, plus two more records under the signature of the prefix and the signature of the construction.
- **The state** is [states/shared-trained/checkpoint.json](states/shared-trained/checkpoint.json): 24 records in the neighbour memory, 8 exact correspondences of the source. The dictionary of words by the lemma, the dictionary of surface words and the dictionary of word combinations are empty, **0, 0 and 0**: there is not a single dictionary correspondence in the set T-ENRU, and it was not allowed to invent them.
- **The ordinary consumer** is `TranslationTrainedUnits.cs:267`: `if (_exactSourceMap.TryGetValue(normalizedSource, out var exactTranslation))` and `:287`: the search for a neighbour in the memory.
- The answers of the arms were given by **a fresh machine loaded with a snapshot from the disk** and not by the one that kept the state in memory from the writer.

## What it was checked on

The rows are taken literally from the common set T-ENRU (the document of the sets, lines 121–139) and were neither chosen nor changed by the executor. The reverse direction RU→EN was not added to the set: a direct prohibition of the card.

Eight training rows: `Anna opened the door` → `Анна открыла дверь`; `Anna closed the window` → `Анна закрыла окно`; `Boris opened the window` → `Борис открыл окно`; `Boris closed the door` → `Борис закрыл дверь`; `Anna did not open the door` → `Анна не открыла дверь` (did not open); `Anna did not close the window` → `Анна не закрыла окно` (did not close); `Boris did not open the window` → `Борис не открыл окно` (did not open); `Boris did not close the door` → `Борис не закрыл дверь` (did not close).

The eight examination rows are in the table of the main result below. They were not presented to the teacher, the reference was not once passed to the mechanism: the field `эталон_передан_механизму` (the reference was passed to the mechanism) equals `false` in all the call records.

## The main result: a table over the eight examination rows, the four analysis columns kept separate

All the numbers are from [arms.json](arms.json). The subject, the action, the object and the polarity were checked **separately**, there is no single common mark "right".

| Row | Request (English) | Reference | Reader A | Reader B | Subject | Action | Object | Polarity | Exact text |
|---|---|---|---|---|---|---|---|---|---|
| e1 | Anna opened the window | «Анна открыла окно» | «Анна открыла дверь» (Anna opened the door) | «Анна открыла дверь» (Anna opened the door) | right | right | **wrong** | right | wrong |
| e2 | Anna closed the door | «Анна закрыла дверь» | «Анна открыла дверь» (Anna opened the door) | «Анна открыла дверь» (Anna opened the door) | right | **wrong** | right | right | wrong |
| e3 | Boris opened the door | «Борис открыл дверь» | «Анна открыла дверь» (Anna opened the door) | «Анна открыла дверь» (Anna opened the door) | **wrong** | **wrong** | right | right | wrong |
| e4 | Boris closed the window | «Борис закрыл окно» | «Анна закрыла окно» (Anna closed the window) | «Анна закрыла окно» (Anna closed the window) | **wrong** | **wrong** | right | right | wrong |
| e5 | Anna did not open the window | «Анна не открыла окно» | «Анна закрыла окно» (Anna closed the window) | «Анна закрыла окно» (Anna closed the window) | right | **wrong** | right | **wrong** | wrong |
| e6 | Anna did not close the door | «Анна не закрыла дверь» | «Анна открыла дверь» (Anna opened the door) | «Анна открыла дверь» (Anna opened the door) | right | **wrong** | right | **wrong** | wrong |
| e7 | Boris did not open the door | «Борис не открыл дверь» | «Борис закрыл дверь» (Boris closed the door) | «Борис закрыл дверь» (Boris closed the door) | right | **wrong** | right | **wrong** | wrong |
| e8 | Boris did not close the window | «Борис не закрыл окно» | «Борис открыл окно» (Boris opened the window) | «Борис открыл окно» (Boris opened the window) | right | **wrong** | right | **wrong** | wrong |
| **Right of 8** | | | **0 exact** | **0 exact** | **6** | **1** | **7** | **4** | **0** |

The columns of both readers are the same because **their answers are byte for byte the same in all eight rows**. Separately about the column "action": it is right exactly once (e1), and this is **below** the limit of a constant answer, which equals 2 of 8. Separately about the column "verb without regard to the gender" (open versus close): 3 of 8 for both readers.

**The polarity slipped exactly where it was expected.** All four negative rows (e5–e8) got a positive answer: the negation was lost in each. The neighbouring forty-second experiment showed this on two rows; here the same is measured on four of four.

## The absence of a contrast: an honest one, with a measured reason

**There is no contrast between the readers, and this is recorded as it is.** Eight answers of eight matched row by row.

The reason is measured and not supposed. In all eight calls of reader B the field `перестановка_на_пути_ответа` (the reordering on the path of the answer) equals `false`, and the field `место_возврата` (the place of the return) equals «память соседей по обычному источнику» (the neighbour memory on the ordinary source). That is, **the reordering was not executed on the path of the answer even once**: the trained memory answers earlier than the assembly of the answer reaches the place of the reordering. The adapter of all sixteen answers (eight of A, eight of B) is one and the same, `executor-en_ru-ordinary-source-knn`, the confidence 0.99.

It is forbidden to invent a difference, and I do not invent one. The request was not distorted for the sake of another pattern of the structure either: all eight rows are given exactly as they are recorded in the set.

## A proof by a measurement: does the reordering read the trained memory

This is the main obligatory control of the card, and it is performed by a direct measurement on three states of the memory.

Since the reordering is not executed on the path of the answer, its decision is measured by **a separate probe of the same place**; this is exactly a probe and not the path of the answer, and in the raw file each record is marked `это_проба_а_не_путь_ответа: true` (this is a probe and not the path of the answer: true).

What was changed in the trained state: the targets of all eight lessons are shifted by one in a circle (`Анна открыла дверь` → `Анна закрыла окно` (Anna opened the door → Anna closed the window), and so on) directly in the snapshot, then the snapshot is loaded by the product `LoadCheckpointAsync`. **No new training was carried out in the process**: this is a change of the state and not a second batch of lessons. The fingerprint of the changed state is `e7d6704f…` against the original `fe7fd931…`.

| State of the memory | Fingerprint | Arm | Probes | Did the input of the reordering change? | Did the order at the output change? |
|---|---|---|---:|---|---|
| empty, before the training | `e2171553…` | A | 8 | — | **0 of 8** |
| empty, before the training | `e2171553…` | B | 8 | — | **0 of 8** |
| trained, eight lessons | `fe7fd931…` | A | 8 | no | **0 of 8** |
| trained, eight lessons | `fe7fd931…` | B | 8 | no | **0 of 8** |
| changed trained | `e7d6704f…` | A | 8 | no | **0 of 8** |
| changed trained | `e7d6704f…` | B | 8 | no | **0 of 8** |
| **Pairs "row and arm" where the decision differed between the states of the memory** | | | | | **0 of 16** |

An example of one probe in full (the row e5, arm B, the trained memory): the input `Anna · did · not · open · the · window`, the output `Anna · did · not · open · the · window`, the order did not change; the structure from the native parser `SVO`, the numerical designation 0, there is a rule in the table. On the empty and on the changed memory the input and the output are the very same.

**The conclusion: the reordering does not read the trained translation memory.** Its decision is the same on the empty, on the trained and on the deliberately changed memory: 0 differences of 16 pairs.

**But the answer of the machine itself does read the memory, and how.** With the same change of the memory, on the same eight rows, through the same ordinary consumer the answer changed **8 times of 8**:

| Row | Answer on the original memory | Answer on the changed memory | Changed |
|---|---|---|---|
| e1 | «Анна открыла дверь» (Anna opened the door) | «Анна закрыла окно» (Anna closed the window) | yes |
| e2 | «Анна открыла дверь» (Anna opened the door) | «Анна закрыла окно» (Anna closed the window) | yes |
| e3 | «Анна открыла дверь» (Anna opened the door) | «Анна закрыла окно» (Anna closed the window) | yes |
| e4 | «Анна закрыла окно» (Anna closed the window) | «Борис открыл окно» (Boris opened the window) | yes |
| e5 | «Анна закрыла окно» (Anna closed the window) | «Борис открыл окно» (Boris opened the window) | yes |
| e6 | «Анна открыла дверь» (Anna opened the door) | «Анна закрыла окно» (Anna closed the window) | yes |
| e7 | «Борис закрыл дверь» (Boris closed the door) | «Анна не открыла дверь» (Anna did not open the door) | yes |
| e8 | «Борис открыл окно» (Boris opened the window) | «Борис закрыл дверь» (Boris closed the door) | yes |

This is the meaningful result of the experiment: **the memory changes the answer, but not through the reordering.** The links are different. The reordering and the trained memory are not connected by anything in this place.

## Why it came out so: three independent reasons, all read in the code and confirmed by a measurement

This is a reading of the code confirmed by a measurement, and it is called exactly so.

1. **The reordering is a static method.** `TranslationTrainedUnits.cs:731`: `private static void ApplyE27Reorder(List<string> parts, IReadOnlyList<SemanticToken> tokens)`. A static method has no access to any trained dictionary of the unit or to the neighbour memory. It gets only the assembled parts of the answer and the parsed tokens of the source.
2. **The only condition of the reordering reads the source and not the memory.** `TranslationTrainedUnits.cs:739`: `if (a == SemanticConcept.VALIDATE_CHECK && b == SemanticConcept.NULL_LITERAL)`. For an English source the native parser assigns no notions at all (all are `UNKNOWN`), therefore the condition never fires: in all 24 probes of arm A the number of exchanges equals zero.
3. **Arm B is an identity transformation for a third, independent reason.** For an English source the native parser marks **all** words as nouns: `TranslationSemanticTokenizer.cs:292`: `return (TranslationPos.NOUN, clean);`. It does not find a verb, therefore the structure of the sentence comes out as `SVO` in all sixteen rows of the set. And the rule of the historical reorderer for this structure is the identity rule: `PatternReorderer.cs:16`: `[SentencePatternClassifier.SVO] = words => words,`. That is, even if the reordering stood on the path of the answer, arm B would have changed nothing on this panel.

And the fourth reason why the answer never gets as far as the reordering: the order of the steps of the assembly of the answer. The dictionary of exact correspondences of the source answers first (`:267`), the neighbour memory second (`:287`), and only then goes the word-by-word assembly with the reordering (`:315`). Before the training the memory is empty, the word-by-word assembly reaches the reordering, but its result gets the confidence 0.49 and is dropped by the threshold of the adapter (`TranslationDirectionAdapters.cs:129`: `if (candidate.Confidence >= 0.5 && …)`), after which the answer is given by the regular fallback path. After the training the memory answers earlier. **There is no window in which the reordering would influence the answer on this panel, neither before nor after the training.**

## Why the memory returned exactly such a neighbour

This too is a reading of the code and of the saved records: the experiment did not record the choice of the neighbour itself, it recorded the answer.

In all eight lessons the full structural signature is the same and equals `SVO`, the signature of the prefix is `SVO` too; only the signature of the construction differs, `SVO|NOUN|NOUN|NOUN|NOUN` in the positive ones and `SVO|NOUN|NOUN|NOUN|NOUN|NOUN|NOUN` in the negative ones. But the search does not reach the signature of the construction: a match by the full signature is found earlier, and 16 of the 24 records lie in one bucket.

Next the comparison of the sources takes over, and in it the words `did` and `not` are dropped as uninformative. For the request `Anna did not open the window` only `anna`, `open`, `window` are compared; the lesson `Anna closed the window` has two common words of three: the threshold is passed, and the translation of a positive sentence is returned. **The polarity does not take part in the comparison of the sources at all.** This is exactly what the table showed: the negation is lost in all four negative rows.

A separate detail that must be named honestly: on the row e1 two lessons at once passed the threshold (`Anna opened the door` and `Anna closed the window`, both have two common words of three), and the first turned out to be the one that is recorded in the memory earlier. That is, here the answer was chosen by **the order in which the lessons were recorded** and not by the nearness.

## The controls on the training rows: an exact return of what was learned

Eight controls, all within the budget. Right when cold: 0 of 8, after eight lessons **8 of 8**, all through the adapter `executor-en_ru-exact-source`.

**The note "an exact return of what was learned" is put and grounded.** This is exactly an exact return and not a generalisation: the rows are the very same, the answer comes from the dictionary of exact correspondences of the source, which is filled by these same eight lessons (8 records). As a proof of a generalisation these 8 of 8 are not suitable and are not used so here. The grounds are recorded in each of the eight records in the field `обоснование_пометки` (the grounds of the note).

## The cold panel

Eight cold calls on the examination panel (within the budget) and eight on the training one (beyond the budget). In all sixteen the answer is the regular fallback path `[EN_RU:BOOTSTRAP] <source text>`, the overall verdict of the flow `TRANSLATION_LOW_CONFIDENCE`, the adapter `bootstrap-en_ru`. Exact matches 0 and 0. This is the real regular fallback path, and it is named exactly so and not renamed as "no match".

## The limit of a constant answer

It is counted by trying the possible constant answers on the actual composition of each panel ([metrics.json](metrics.json), the section `предел_постоянного_ответа` (the limit of a constant answer)). All eight references of the examination panel are different, therefore the limit by the exact text equals 1 of 8; by the columns it is higher, because there are only two or four values in a column.

| Column | Limit of a constant answer | Reader A | Reader B | Who exceeded |
|---|---:|---:|---:|---|
| Exact text | 1 of 8 | 0 of 8 | 0 of 8 | **no one** |
| Subject | 4 of 8 | 6 of 8 | 6 of 8 | **both readers** |
| Action | 2 of 8 | **1 of 8** | **1 of 8** | **no one; both are below the limit** |
| Object | 4 of 8 | 7 of 8 | 7 of 8 | **both readers** |
| Polarity | 4 of 8 | 4 of 8 | 4 of 8 | **no one; both are exactly on the limit** |

On the training panel the limit by the exact text is 1 of 8 too, the fact is 8 of 8, the limit is exceeded; but this is an exact return of what was learned, and it does not serve as a proof of a generalisation.

The direct conclusion: **by the main indicator of the experiment neither reader exceeded the limit of a constant answer**: both gave 0 exact answers of 8. Where the limit is exceeded (the subject and the object), this is a merit of the trained memory and not of the reordering: the reordering did not interfere with the answer.

## A check against the permitted levels of the training hierarchy

An analysis in the required form, separately for the trainable unit and separately for the reordering.

**Link 1: the trainable translation unit.**

- **The permitted level:** `ILearningMachine<TDomain>`. `TranslationDomain.TranslationMachine` is declared as `ILearningMachine<TranslationDomain>`; the training goes by its own method `TrainStructuredBatchAsync`, and the answer through `ILogicalOrchestrator` (the inner `InlineTranslationOrchestrator`) and `ILogicalFlow<TranslationRoutingRequest>` (`TranslationRoutingFlow`).
- **The classification of what is not a level:** `ExecutorUnit` and its four dictionaries, the nearest-neighbour memory `TranslationKnnStore`, the semantic parser and the quality checker are **internal details inside a permitted level**. Not one of them is passed off here as an architectural level.
- **The actual mechanism:** eight pairs "English source → Russian reference" in the dictionary of exact correspondences and 24 records in the neighbour memory under three signatures; the answer is the translation of the nearest neighbour or an exact correspondence.
- **Authority during the work:** yes, exactly its state formed all sixteen answers of the examination.
- **The strength of the claim: narrow and proved.** It is proved that the memory is trained, saved to the disk, read by a fresh instance and gives 8 exact returns of 8. The quality of the translation on new rows is not claimed: it equals 0 exact of 8.
- **The verdict:** `OK_ALLOWED_LEVEL`.
- **The separation rule A-LM-02 is observed:** the training method lives only on the learning machine; the flow and the adapter of the direction are pure inference methods.

**Link 2: the reordering of the parts of the answer.**

- **The permitted level:** none. In the product this is a private static method `ApplyE27Reorder` inside an ordinary class; in arm B the rules `ExperimentsV2.PatternReorderer`, static too.
- **The classification of what is not a level:** the pattern-matching rule and the swapping of neighbouring words are explicitly named by the rule as **not being an architectural level**. Here they are not wrapped into anything.
- **Authority during the work:** **no.** On this panel the reordering was not executed on the path of the answer even once in sixteen calls. Where it is executed (before the training, in the word-by-word assembly), its result is dropped by the confidence threshold 0.5.
- **The strength of the claim: a basic and unchangeable one.** There is no training in this link at all, and this is proved by a measurement: 0 differences of the decision on three states of the memory.
- **The verdict:** `BASELINE_MUST_BE_LABELLED`: the link must be marked as an unchangeable support. If the report had called it a trained choice of the order, the verdict would have become `NEEDS_ILOGICALUNIT_WRAPPER`.
- **A concrete repair (not a general phrase "wrap into a unit"):**
  - *now → goal:* the order of the words in the assembled answer is decided by a static rule that sees neither the trained memory nor even the parts of speech of the target language → the order is decided by a trainable unit that gets the parsed source and the learned correspondences at the input;
  - *permitted level of the replacement:* `ILogicalUnit<TInput,TOutput>`;
  - *class of the replacement:* `TargetOrderSelectionUnit : ILogicalUnit<TargetOrderInput, TargetOrderOutput>`;
  - *algorithm of the replacement:* a list of candidate orders is built from the parsed source and the learned correspondences; the one is chosen whose set of **neighbouring pairs of roles** is nearer to the learned pairs of the target language; when several orders tie, the refusal `TARGET_ORDER_AMBIGUOUS` is returned and not the first in the list;
  - *contracts of the input and of the output:* `TargetOrderInput(SemanticToken[] SourceTokens, string[] MappedParts, SentencePattern SourcePattern)` → `TargetOrderOutput(int[] Permutation, double Confidence, bool Ambiguous)`;
  - *typed trainable state:* `TargetOrderMemory(TranslationDirection Direction, OrderExample[] Examples)`, where `OrderExample(string[] SourceRoles, string[] TargetRoles, string[] AdjacentRolePairs)`;
  - *role of the nearest-neighbour search:* a ranking of candidates, **not** the final authority; the final authority on a tie is a refusal;
  - *sources of the training pairs and the licence:* the project's own set T-ENRU (document 35) is internal material, there is no question of a licence; an external corpus would require the check MIT/Apache-2.0;
  - *rule for building a pair:* the chosen side is the order that matched the reference Russian sentence; the rejected one is the same composition of words in the original English order;
  - *storage path under the current contract:* `TranslationMachineCheckpoint` already exists, a new section for this state is needed;
  - *export, import, passing on:* `ExportAsync`/`ImportAsync` do not transfer the state today (measured by the forty-second experiment), therefore the pair `SaveCheckpointAsync`/`LoadCheckpointAsync` must be the support for the new section;
  - *continuation of the training from a checkpoint:* supported by the existing `ImportCheckpoint`;
  - *sets affected:* T-ENRU (document 35);
  - *checks affected:* a check that at two equally near orders the unit answers `Ambiguous = true` and not with the first in the list.
- **There is no hidden deterministic shortcut passed off as training here:** the reference was not once passed to the mechanism (the field `эталон_передан_механизму` (the reference was passed to the mechanism) = `false` in all the records), the training and the reordering are kept apart in the report, and the unchangeability of the reordering is named directly and proved by a measurement.

## The budget: the assigned one against the actual one

| Counter | Assigned by the passport | Actually |
|---|---:|---:|
| Lessons | 8 | **8** |
| Calls to the flow, in all within the budget | 32 | **32** |
| of them cold (the examination panel) | 8 | **8** |
| of them controls on the training rows | 8 | **8** |
| of them the examination of reader A | 8 | **8** |
| of them the examination of reader B | 8 | **8** |

The assigned budget was kept exactly, not a single operation more.

**Obligatory operations beyond the budget: four groups, each with a reason.**

| Group | Calls to the flow | Probes | Why this is obligatory and why outside the budget |
|---|---:|---:|---|
| The cold training panel | 8 | 0 | Contract 30 requires the behaviour **before** the training to be measured; without this "8 of 8 after the training" does not differ from "it was always so". The budget line gives 8 cold observations, and they are spent on the examination panel |
| The control of the fidelity of the narrow copy of the place of the assembly of the answer | 8 | 0 | Without it any difference of the readers could have turned out to be a consequence of the copy and not of the reordering. The card counts eight calls per reader and does not provide for a control run of the copy |
| The changed trained memory | 8 | 0 | Control 7 of the card requires a proof **by a measurement** of whether the reordering reads the trained memory: for this the memory must be changed and the effect observed. The budget line does not provide for the card's own controls at all |
| Probes of the place of the reordering | 0 | 48 | The reordering is not executed on the path of the answer, therefore its decision is measured by a separate probe of the same place on three states of the memory and in two arms. This is not a call to the flow but a direct call of the place of the assembly of the answer |

In all 56 calls to the flow: 32 budget ones and 24 beyond the budget in the three named groups, plus 48 probes without calls to the flow. The limits of a constant answer, the analysis by the four columns and all the summaries are counted from the already saved answers and labels: contract 32 directly permits this.

**A defect of the setup: for the author of the card.** The budget line of the passport (line 16) counts the lessons and the calls to the flow but does not provide for a single operation for the card's own obligatory controls (line 17) and those of contracts 30 and 32. This is **the eleventh card in a row** with the same defect: it was noted by the thirty-sixth experiment and repeated itself in the thirty-seventh, the thirty-eighth, the thirty-ninth, the fortieth, the forty-first, the forty-second, the forty-third, the forty-fourth and here. I ask to allot the control operations as a separate line of the budget.

## The cost and the resources

| Quantity | Value |
|---|---:|
| Eight lessons, ms | 43.8088 |
| The working part of the run as a whole, ms | 1 538.0702 |
| Processor time of the whole process, ms | 1 265.625 |
| Peak of the working set of the process, bytes | 61 476 864 |
| Build, s | 75.1614 |
| Run, s | 2.7896 |

**The difference in time between the groups must not be attributed to the factor, and I do not do this.** The cold observations go first and carry the one-time costs of the first execution: the load of the product assemblies, the warm-up and the first creation of the machine. There is no control in this experiment that would separate the warm-up from a meaningful difference. The cost of the arms A and B must not be compared either: their training is common, and the reordering is executed only in the probes and certainly costs less than the resolution of the measurement.

Neural weight updates: **0**. The trainable state has no layers and no optimiser: what is trainable is the discrete memory of the executive unit. This is not "there was no training" but a different kind of trainable thing; contract 34 calls such training of a memory real training of the corresponding unit.

The scalar "accuracy after the batch" that the training method returned equals 0. This is not the quality of the translation: in the absence of held-out rows the method counts the share of coverage of three **hard-coded** units (`semantic-tokenizer`, `executor-ru_en`, `quality-verifier`), and what was trained was `executor-en_ru`. The field is recorded in [after.json](after.json) together with this explanation, so that it is not read as a score of the translation.

## What is not confused with training here

- **Checking, saving and reopening the data:** performed and named separately. The state is written into five files and loaded back into fresh instances, by which the arms were served. This proves that the path "wrote → read" works, but by itself it is not a training.
- **A change of the trained state:** performed once, by eight lessons in one batch; it is proved by the change of the fingerprint `e2171553…` → `fe7fd931…` and by the transition 0 of 8 → 8 of 8 on the training panel.
- **The shift of the targets in the snapshot:** this is **not a training** but a change of the state without a single new lesson; it is named exactly so and counted separately.
- **A real training run with measurements:** performed in the assigned volume; both panels are measured before and after.
- **The unchangeable reordering:** is not a training and is not passed off as a training. Its unchangeability is proved by a measurement on three states of the memory.
- **What is left before claims of fitness for the product:** the reordering is not wrapped into any permitted level and cannot refuse; the order of the words of the target language is not trained anywhere; the negation does not take part in the comparison of the sources. None of the three was started by this experiment.

## The gains and the deteriorations

Useful measured results:

1. **The main question is closed by a measurement and not by a reading of the code:** the decision of the reordering is the same on an empty, a trained and a changed trained memory: 0 differences of 16 pairs "row and arm", 48 probes.
2. **The counterpoint is measured next to it:** the answer of the machine changed 8 times of 8 with the same change of the memory. So the memory influences the answer and the reordering does not, and these are different links.
3. **The absence of a contrast is explained by a measured reason and not by a supposition:** in all eight calls of reader B the reordering was not executed on the path of the answer; the place of the return of all sixteen answers is one and the same.
4. **The fidelity of the narrow copy is proved by a number: 8 of 8**: the same copy with the product reordering gave exactly the same answers and the same place of the return as the unchanged product.
5. **The training took place and is measured separately:** 0 exact of 8 cold against 8 of 8 after eight lessons on the training panel, with a limit of a constant answer of 1 of 8; the fingerprint of the state changed.
6. **The equal arms are proved by the match of the fingerprints** of the trained state of the common snapshot and of both arms.
7. **The loss of the negation is confirmed on a wider panel:** four negative rows of four; the neighbouring experiment measured this on two.
8. **The third, independent reason why arm B is an identity transformation is found and named:** for an English source the native parser does not find a verb and produces one and the same structure in all sixteen rows, and the rule of the historical reorderer for this structure is the identity rule.

The deteriorations and unpleasant facts next to it:

1. **The quality of the translation on new rows is zero: 0 exact answers of 8 for both readers.** No one exceeded the limit of a constant answer by the exact text (1 of 8).
2. **The column "action" is below the limit of a constant answer:** 1 of 8 against the limit of 2 of 8. The constant answer «открыла» ("opened") would have given more than the machine gave.
3. **The polarity is exactly on the limit:** 4 of 8 with a limit of 4 of 8. All four negative rows are answered positively.
4. **There is no acquisition from the factor: 0.** The rules of the historical reorderer did not change a single answer, and could not do so on this panel, for three independent reasons at once.
5. **The reordering is not executed on the path of the answer at all.** Before the training its result is dropped by the confidence threshold, after the training the memory answers earlier. There is nothing to measure its influence on the answer with on this panel.
6. **On the row e1 the answer was chosen by the order in which the lessons were recorded and not by the nearness:** two lessons passed the threshold with the same number of common words.
7. **A panel of eight rows is small.** One answer costs 12.5 percentage points; there are no confidence bounds at such a size.
8. **The narrow copy is large.** The whole place of the assembly of the answer and the adapter of the direction are copied: these are two private members of the product, and although the fidelity of the copy is proved by the number 8 of 8, its size itself is a risk of a divergence with future edits of the product.
9. **The dictionaries of words, surface forms and word combinations are empty.** The set T-ENRU does not contain a single dictionary correspondence, therefore the word-by-word assembly of the answer, inside which the reordering stands, assembles the English words of the source without a single translation on this panel.

## The limit of the conclusion: what the measurement proves and what it does not prove

**Proved.** On the assigned panel of eight examination rows of the direction English → Russian the decision of the reordering of the parts of the answer does not depend on the trained translation memory: it matched on an empty, a trained and a deliberately changed memory in all 48 probes, 0 differences of 16 pairs "row and arm". The answer of the machine itself changed 8 times of 8 with the same change of the memory. The two readers, the existing fallback reordering and the rules of the historical reorderer, gave eight answers that are byte for byte the same; the reordering was not executed on the path of the answer even once, because the trained memory answers earlier. The training took place and is measured: 0 exact of 8 cold against 8 of 8 after eight lessons on the training panel, the fingerprint of the state changed. The equal arms are created by the real pair of saving and loading, the equality is proved by the match of the fingerprints. The fidelity of the narrow copy is proved: 8 answers of 8 matched the unchanged product.

**Not measured and not proved.**

- **The behaviour of the reordering where it really stands on the path of the answer.** There is not a single such row on this panel. For them the question remains **OPEN**, and the zero acquisition here is a property of the panel and of the order of the steps of the assembly of the answer and not a proof of the uselessness of the reordering in general.
- **Sentences where the native parser finds a verb.** For an English source it never finds one, therefore all sixteen rows got one and the same structure `SVO`, for which the rule of the historical reorderer is the identity rule. On a Russian source the parser distinguishes the structure, and there arm B could have behaved differently; this direction is forbidden by the card and was not checked.
- **A generalisation to other wordings, directions and subject matters.** There are eight training and eight examination rows of one template of four words in the panel.
- **Learning the rule of negation.** The negation is lost in all four negative rows; what happens to it after a targeted correction was not checked.
- **The export and the import.** They were not measured again on purpose: the fact is established by the forty-second experiment and is used here as a known one.
- **The choice of a concrete neighbour by the memory.** The experiment recorded the answer and not the chosen neighbour; the explanation through the signatures, the order of the records and the list of uninformative words is a reading of the code and of the saved data.
- **The other subcases of the card P45** (P45.2 and further) **were not touched.**

## Candidates for a change, for Luba's decision

The main code does not change automatically. What was measured and read gives three candidates and two questions to the author of the card.

**Candidate 1: the reordering stands in a place that the answer does not reach.** The exact places: `27.TranslationDomain/TranslationTrainedUnits.cs`, the call on line 315 inside `Execute`, and the threshold of the adapter in `TranslationDirectionAdapters.cs` on line 129. What is now: the dictionary of exact correspondences answers first, the neighbour memory second, the word-by-word assembly with the reordering third, and its result with the confidence 0.49 is dropped by the threshold 0.5. The measured price: in all sixteen calls of the exam the reordering was not executed on the path of the answer; on this panel it cannot influence a single answer. What is proposed: either to recognise this link as dead for the direction English → Russian and to remove it, or to give it an entry point that the answer really reaches. What this will **not** give: not one per cent of the quality of the translation by itself; this is honesty of the design and not quality of the answer.

**Candidate 2: the order of the words of the target language is not trained anywhere.** The exact places: `ApplyE27Reorder` (line 731, a static method without access to the trained state) and its only condition (line 739, reads the notions of the source). The measured price: the decision of the reordering is the same on three states of the memory, 0 differences of 16; the training does not influence the order of the words in any way. What is proposed: to replace the static rule with the trainable unit `TargetOrderSelectionUnit` following the detailed blueprint in the section about the permitted levels above. **An important reservation:** on this panel such an edit would not have raised the count by a single answer, because the answer does not reach the place of the reordering; it is needed together with candidate 1 and not instead of it.

**Candidate 3: the negation does not take part in the comparison of the sources.** The exact places: the list of uninformative words in `27.TranslationDomain/TranslationUnitContracts.cs` (`not`, `no`, `did`, `does`, `do` are dropped) and the law of the memory `27.TranslationDomain/TranslationMemorySourceLaw.cs`, which covers only sentences with a linking verb of the kind "the door is not open". The measured price: all four negative examination rows got a positive answer; the column of the polarity stands exactly on the limit of a constant answer. What is proposed: to extend the law of the opposite polarity to sentences with a verbal negation `did not <verb>` or to stop dropping the negation at the comparison of the sources. This is the same candidate that the forty-second experiment named; here it is confirmed on a panel of negative rows four times as large.

**Question 1 to the author of the card.** The budget line again does not provide for operations for the card's own obligatory controls and those of contracts 30 and 32, for the eleventh time in a row. I ask for a separate line of the budget for the cold observations, for the control of the fidelity of the narrow copy and for the probes of the place of the reordering.

**Question 2 to the author of the card.** The assigned comparison on the set T-ENRU cannot distinguish the two arms **in principle**, and there are three reasons at once: for an English source the native parser does not find a verb and produces one structure in all the rows (the rule of arm B is the identity rule for it); it also does not assign the notions without which the condition of arm A does not fire; and the answer does not reach the place of the reordering, because the trained memory answers earlier. I ask either to record in the passport that the conclusion of the subcase P45.1 is limited to the discovery that the reordering is cut off both from the trained memory and from the path of the answer, or to assign a second panel, sentences on which the native parser really distinguishes the structure and assigns notions, and to measure both indicators next to each other.

## The guard of the snapshots of the state

- There is **one** writer of the snapshots, the working process of this experiment. There is no other writer into these paths.
- All the snapshots lie **only** inside the directory of the experiment: [states/](states/), 5 files. The common trained state is in `states/shared-trained/`, the copies of the arms are in `states/arm-a/` and `states/arm-b/`. There are two additional subdirectories inside the same `states/`: `cold-before-training/` for the snapshot of the empty state and `memory-dependence-control/` for the changed state; both are needed for the proofs "before" and "the memory is changed" and are named here directly.
- Into `training-artifacts/`, into the product paths of snapshots and into the directories of other experiments **nothing was written**.
- Before the work it was checked by a run: there are no current snapshots of the translation machine on the disk. The directory of trained artifacts of the repository exists, 0 suitable files; the product path of snapshots by default exists, 0 suitable files (only logs of past runs lie there). Therefore the experiment began with an empty machine, and there could be no collision of writers.
- The snapshots are written by the product method; right after the write the file is converted to UTF-8 without a byte order mark and to LF line ends only, **without changing a single JSON value**, and the fingerprint is taken only after this conversion. In all five snapshots there are 0 carriage return characters and no byte order mark.

## The comparison with the product snapshot and the pinning

The reconciliation was performed **three times**: by the executor at the first reading, by the launcher directly before the build and by the host of the experiment itself already in the working process, before the first call to the mechanism ([product-source-reconciliation.json](product-source-reconciliation.json) and [product-source-reconciliation-runtime.json](product-source-reconciliation-runtime.json)).

- The head of the branch at the first reading: `c5f2a7614b6dc77e1a138e73f600f73bb991c447`. The head at the moment of the run: `03baa4e5ebf837cdfc4389f1898ea4b612e56b56`: **it shifted**, because a second executor works in the repository in parallel and published its work during the preparation.
- **There was no need to pin anew:** the content of all eleven product files used matched the first reading **11 of 11**. A shift of the head by itself does not require a new pinning; it is needed only at a change of the content of a file used.
- The fingerprints: `TranslationTrainedUnits.cs` `00781423…`, `TranslationMachine.cs` `4745fbd2…`, `TranslationUnitContracts.cs` `b2f50458…`, `TranslationSemanticTokenizer.cs` `2013c0c0…`, `TranslationRoutingFlow.cs` `9cc3c903…`, `TranslationDirectionAdapters.cs` `48b3c0db…`, `TranslationCheckpointContracts.cs` `4b5ba434…`, `TranslationMemorySourceLaw.cs` `d1e23317…`, `E27PatternReorderer.cs` `dace76d1…`, `PatternReorderer.cs` `6848f509…`, `PatternClassifier.cs` `7ea17669…`. The full values are in the two named raw files.
- The reference lines of the source code are written out by a text search, not hard-coded as line numbers: **19 lines, all are found** ([product-source-pins.json](product-source-pins.json)). This is done on purpose: a second executor works in the repository in parallel, and hard-coded line numbers could have shifted.
- The area of the second executor, `06.VectorSearch/HnswIndex.cs`, the directory `Tests/` and the directory of its evidence `experiments-v2/_runners/R29-FOLLOWUP-HNSW-OWNERSHIP-attempt-0001/`, **was neither read nor changed** by this experiment.
- The fingerprints of the experiment host's own files were taken after the check of the encoding, before the build ([source-hashes.json](source-hashes.json)): `Experiment.csproj` `35867e65…`, `Program.cs` `6d3cc547…`, `Run-Experiment.ps1` `385ee824…`.

## Execution

The build took 75.2 s, 0 errors; the run 2.8 s; in all 78.0 s with limits of 600 / 900 / 1800 s. Exit code 0. The build passed at the first attempt; no release of the claim for the execution was needed, the file `claim-released-before-any-training.json` is not in the result. There was **one** measuring run.

The encoding of this experiment's own files was checked by reading the bytes **right after the creation of each file and once more before the build**: three files, in all of them there are 0 carriage return characters and no byte order mark. All the raw files of the result are written in UTF-8 without a byte order mark and only with LF.

A protection from an empty run is included in the working process itself: 8 lessons, 8 cold exam calls, 8 controls on the training rows, 8 exam calls for each reader, 32 budget calls to the flow in all, 8 cold training calls, 8 calls of the control of the fidelity of the copy, 8 calls on the changed memory, 24 calls beyond the budget in all, 48 probes of the place of the reordering and 0 cases of passing the reference to the mechanism were expected. At a mismatch of any counter or a zero the process would have returned code 9 and not zero. Actually everything matched ([metrics.json](metrics.json), the section `защита_от_пустого_прогона` (the protection from an empty run)). The common helper `experiments-v2/_runners/run-binding/Assert-TestRunDiscovery.ps1` is recognised as not applicable: it guards runs with a selection of checks by the test platform, and here there is no selection of checks at all: one console host of the experiment is started.

The title field of the call file (`заголовок_вывода`, the title of the conclusion) is written so as not to mislead by itself, and next to it stands the field `что_это_поле_не_значит` (what this field does not mean) with a direct warning: a match of the answers of the two readers does not mean that the reordering is useless in general; it means only that it decides nothing on this panel.

The means of starting and waiting was chosen from the catalogue of tools of the current environment **before** the command was issued: a synchronous start of the shell PowerShell 7 with a limit of 600 000 ms for one call, which covers the assigned limits of the build and of the run. The call was issued once, and the result was read in the same turn; no second process, background observer or polling by a timer was created.

No new launches were made for the sake of writing the report; all the numbers are taken from the saved raw files of this attempt. An independent check was not performed.
