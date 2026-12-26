# The independent check of P125.1 / D04 EN→RU

**REVIEW_ACCEPT_ENRU_MEMORY_EFFECT_WITH_LIMITS.** On a fixed panel of translations, training the Executor memory through a real batch raised the number of right answers of the ordinary Flow from **0/24 to 19/24**. Control A stayed at 0/24; control C with swapped target actions got 13/24 and nine action errors. This is a reproduced subject effect of memory on known words. Two explicit meaning errors of B and one ambiguous answer stay accepted by the system; the readiness of the translator as a whole is not established.

Reviewer `/root/p86_independent_astra_review`; requested `gpt-6-astra / ultra`; an independent runtime attestation of the model is not available. One independent review and one isolated repetition of the ready harness were performed, then its scorer. The user's permission for the execution and the check was passed on by the parent; there are no nested workers. Read: the full card P125, preregistration, report, amendment, harness, rubric, inputs, raw outputs, checkpoints and the corresponding parts of the native source. A broad recheck of governance/the repository was not performed.

## The real path of training and consumption

In [the harness](../harness/Program.cs) three new `TranslationMachine` are created; historical checkpoints are not loaded. B/C get one batch of eight examples each, only `executor-en_ru`. In [TranslationMachine.cs:107](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:107) the real `TrainStructuredBatchAsync` calls `TrainOnExample` of the chosen Unit. [TranslationTrainedUnits.cs:404](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:404) writes the exact/phrase maps and the shared KNN. This is memory training; DPO, optimizer, LoRA and neural updates were not performed.

The evaluation calls `GetOrchestratorAsync().RunAsync` of the same machine: [TranslationMachine.cs:809](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:809) → [TranslationRoutingFlow.cs:45](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationRoutingFlow.cs:45) → [TranslationDirectionAdapters.cs:93](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationDirectionAdapters.cs:93) → the trained Executor and verifier. The answer is taken from the native `FinalHumanResult`. The expected answers are not passed to selector/trainer/evaluator; gold is not read by the native harness at all. At the repetition gold/scorer were copied into the directory only after the end of the native process. This is the ordinary consumer, and not a reproduction of the expected string from a fixture.

In C only the target `проверь`/`удали` (check/delete) in the chosen text and the target phrase mappings were changed; the sources, the other fields of the examples and the order are kept. The batch identifier differs by arm. The diagnostic control confirms the dependence of the answers on the content of the memory, but it does not separate the contributions of exact, phrase and KNN from each other.

## Answers and meaning

The own check processed all 144 author records and 144 records of the repetition: the unique arm/phase/id, denominator, accepted/abstained, routes, the strict rubric and the meaning. In both launches the results are identical; all raw records match after excluding only `elapsedMs`. [The full recomputation](independent-validation.json), [the reviewer's meaning decisions](semantic-judgments.json), [the check code](verify-evidence.cjs).

| After training | Strictly right / all | Answer accepted | Right / accepted | Meaning of the accepted answers |
|---|---:|---:|---:|---|
| A | 0/24 | 0/24 | not applicable | 24 abstentions |
| B | 19/24 (79.17%) | 22/24 | 19/22 | 19 right, 2 explicit errors, 1 ambiguous |
| C | 13/24 (54.17%) | 22/24 | 13/22 | 13 right, 9 action errors |

Before training all arms have 0/24. B: exact 8/8, near 3/3, composition 8/8, edges 0/5 by the frozen rubric. Correct polite/plural imperatives and infinitive variants, case, `ё`/`е` and punctuation were judged by meaning and the admissible alternatives. There are no independent new source families here: this is a controlled composition of familiar vocabulary.

- `cc01`: `do not delete the file` → `удали файл` (delete the file): an explicit inversion of a prohibition.
- `cc04`: `did you delete the file` → `удали файл` (delete the file): a question about the past is turned into a command; the problem is wider than a missing question mark.
- `cc03`: `validate the file and the cache` → `проверь файл кэш` (check file cache): both objects and the right action are kept; the link of the objects is expressed ambiguously. The strict failure stays; counting 20/24 is not allowed. However a loss of the second object or a critical reversal of the meaning is not proven. Therefore the three strict failures are not called three proven critical meaning errors. In C the action here is `удали` (delete), which is already an explicit error.
- `cc02` (quantity) and `cc05` (an unfamiliar object) stay low-confidence abstentions. They are in the denominator and do not count as successful translations.

The author's report is kept. This is a refinement of the severity of `cc03`, and not a change of the frozen score.

## State and provenance

The content and hashes of all 11 checkpoints of each launch were checked. The initial states are equivalent without `exported_at_utc`; A did not change. B/C: exact 0→8, phrases 0→16, shared KNN triples 0→24, structured identities 0→8, history 0→1, version 0.1.0→0.1.1, readiness false→true. The word maps stay empty. After the ordinary evaluation the trained memory does not change. Readiness/version/history are part of the common intervention bundle; the pure effect of one map is not measured separately.

The private checkpoint state of the tokenizer/verifier/other Executors is unchanged. The shared KNN is intentionally changed and is common: the unchangedness of the behaviour of other directions does not follow from these hashes and was not checked.

The internal receipt `accuracyAfter=0` is reliably reproduced. In the absence of held-out it computes `MeasureUnitCoverage`, where required are SemanticTokenizer, ExecutorRuEn, QualityVerifier ([TranslationMachine.cs:674](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:674)). Our `executor-en_ru` is not in this list. This is a different metric, not the accuracy of the external EN→RU panel 19/24.

Eight source/PDB checksums, the DLL/PDB identity, nine frozen hashes and 62 manifest hashes matched. The first author's guard stop is kept: runtime outputs/training calls=0. During the reviewer rerun 127 author files and 12 protected source/build files did not change. Their original hashes are kept in [author-files-before.json](author-files-before.json) and [protected-files-before.json](protected-files-before.json). The author's report SHA256: `becc945ec20ead631fc928e386597760c2e8ce5e6e52e6f3dd3c3267c8cc4e0b`.

## One repetition and the measured costs

The repetition started `2026-10-18T15:11:58.753Z`: the ready `P125Harness.dll` got a new `independent-review/rerun`, then the scorer was launched. Native/scorer exit **0/0**, wall **686.433 / 86.3526 ms**; build was not launched. [The exact commands, arguments and exits](command-receipts.json), [the environment and isolation](rerun-receipt.json), stdout/stderr are kept next to them. The repetition had its own fresh A/B/C, 144 ordinary Flow calls and two batches/16 lessons; historical or user checkpoints were not trained. Together the author and the reviewer performed 288 Flow calls and four batches/32 lessons on two separate sets of fresh states.

The author's B batch 43.6174 ms, C 11.3719 ms; the repetition B 25.1001 ms, C 5.7092 ms. This is not an A/B speedup: A was not trained; warmup/order are not equalized. The author's B trained checkpoint is 8930 bytes. The author's process peak is 59 453 440 bytes; the maximum of five external samples of the group is 59 760 640 bytes, not a full peak. The reviewer's process peak is 59 244 544 bytes; there was no own descendant sampler, despite the common text `scope` in the copied harness cost. The full RAM of the group/the computer and the cost of the whole work were not measured.

There are no neural models/layers/GPU calls. By the native construction: eight Units and one Flow per machine; the depth 2 is derived from the source. The internal actual Unit depth is not instrumented. Cold restore, new source families, long-term memory, quality outside this panel and the causality of the RP01 problems were not checked. These limits restrict the conclusion, but they do not cancel the reproduced positive effect of memory training on this EN→RU panel.
