# One public contrast of translation memory

The ordinary `TranslationMachine` now throws away the record "the box is empty" at the request "the box is not empty". If later in the same pool there is an admissible "a box is not empty", the search reaches this record. If there is no suitable translation, the user receives an explicitly marked Bootstrap with `TRANSLATION_LOW_CONFIDENCE`, a warning and `Summary.Passed=false`.

This is a narrow deterministic limitation of the admission and not a trained ranker, an adaptive k or a change of neural weights. The translations are taken from the saved memory. The rule itself contains no Russian answers and does not generate a translation.

## The real path and the boundary of the rule

```mermaid
flowchart LR
    A[A request with the languages en and ru] --> B[The ordinary TranslationMachine orchestrator]
    B --> C[Tokens and structural addresses]
    C --> D[Common saved pairs]
    D --> E[A comparison of the source sentences before the number of candidates is limited]
    E --> F[An admissible candidate]
    F --> G[Executor and the final check]
    E --> H[No suitable record]
    H --> I[An explicit answer with a low confidence]
```

`TranslationMemorySourceLaw.Compare` reads **both** source texts. Only a separate English sentence of the form `the/a/an + noun + is/was + [not] + predicate` is supported, with an optional final full stop or exclamation mark. The permitted nouns: box, door, file, room, house, window, container, document, folder, account, connection. The predicates: empty, full, open, closed, ready, available, valid, invalid, enabled, disabled, safe, unsafe, null. This is a closed area of the analysis of parts of speech, not a full English parser.

| Computed field | Source and meaning | Reader |
|---|---|---|
| subject | An explicit noun in the supported template; without pronouns and reference resolution | A comparison of the role query–candidate |
| copula | The same `is` or the same `was`; different tenses give UNKNOWN | The same comparison |
| predicate | The same predicate from the closed list | The same comparison |
| polarity | The presence of `not` exactly before this predicate | The same comparison |
| compatibility | Compatible with the same polarity, Contradiction with the opposite, UNKNOWN outside the area | `TranslationKnnStore.FindExactWithSourceGuard`, before `Take(k)` |

For example, for the one request "the box is not empty" the candidate "the box is empty" receives Contradiction, and "a box is not empty" receives Compatible. This is a dependence on the candidate that really changes the composition of the pool. A difference of English articles is admitted: this experiment keeps one and the same named property, the Russian answer does not express the article. The model makes no assertions about the identity of objects in the discourse.

Quotation marks, `not only`, compound sentences, an unknown part of speech, a pronoun reference, an incomplete input, another subject/predicate/tense give UNKNOWN. UNKNOWN is not forbidden by this rule: the former similarity checks and the final check continue to act. The rule does not prove the correctness of any remaining translation. It does not correct the former word/phrase mappings and does not check the semantic truth of the saved targets themselves.

The execution policy: `en-simple-copular-polarity-v1`. It is computed from the already saved `Source`; the serialized schema of the checkpoint stays 1, a reindex is not required. The trained examples in memory, the exact-source/word/phrase maps and the tokenizer corrections stay with `TranslationMachine`; the ranking and the thresholds were not trained here. `TrainedTranslationAdapter` and `QualityVerifierUnit` keep the final decision about the candidate. A Bootstrap through `TranslationRoutingFlow` is no longer passed off as a successful translation even with its former neutral confidence of 0.5.

## Reproduction

Launch from the root of the repository. The initialization creates only public fixed simulation examples through the existing memory API. It refuses to overwrite a checkpoint. The measured launch only restores the state; if there is none, the launch ends with an error.

```powershell
dotnet build tools/Rp01TranslationDomainLawContrast/Rp01TranslationDomainLawContrast.csproj
dotnet tools/Rp01TranslationDomainLawContrast/bin/Debug/net9.0/Rp01TranslationDomainLawContrast.dll tools/Rp01TranslationDomainLawContrast/fixtures.json <new-state-directory> <unused-result-path> --initialize
dotnet tools/Rp01TranslationDomainLawContrast/bin/Debug/net9.0/Rp01TranslationDomainLawContrast.dll tools/Rp01TranslationDomainLawContrast/fixtures.json <same-state-directory> <result.json>
```

The primary experiment: [before.json](../../.kiro/xiigen-slices/work/results/RP01-05C-domain-law-20261016/before.json) and [after.json](../../.kiro/xiigen-slices/work/results/RP01-05C-domain-law-20261016/after.json). `fixtures.json`, the source pools and six checkpoints have the same hashes between the arms. The source of the stand is also unchanged after the final fixing of the baseline. Its DLL is rebuilt with the new dependency, therefore the hash of the stand's DLL differs; this is recorded, and the identity of the binaries is not claimed. Separate early receipts save a corrected error of the serialization of the stand and an inexact auxiliary null target from a preliminary check; they are not part of the comparable v2 comparison.

In the JSON the fields `actual`, `adapterId`, `verdict`, `summary` are received from the **ordinary** `TranslationMachine.GetOrchestratorAsync().RunAsync`. `tokens`, `cascade` and `executorTrace` are separate diagnostic observations on the restored KNN entries. In particular, `executorTrace` uses a new `ExecutorUnit` without its exact-source/word/phrase maps and **is not an internal trace of a call of the machine**. Therefore in the exact-memory control its adapter can differ from the real `adapterId`. `source-law-feature-trace.json` separately observes the result of `Compare` from the actually built DLL through reflection; this is also a separate probe and not a hidden instrumental trace of the orchestrator.

## The observed result and the price

| Six public requests | Before | After |
|---|---:|---:|
| A wrongly accepted translation | 4 | 0 |
| A right translation | 2 | 3 |
| An explicit absence of a translation | 0 | 3 |
| Coverage by an answer | 6/6 | 3/6 |
| The share of right ones among the issued translations | 2/6 | 3/3 |

A refusal is not counted as a translation. In one request with an admissible late record its observed reaching changed 0/1 → 1/1. The positive control and the exact saved phrase with `not only … but also …` were kept. The last case shows the preservation of exact memory and not a generalization to an unknown scope of negation. These are open examples and a check of the algorithm; an independent closed exam and the quality on other families are not measured.

The process of the stand measured restore + diagnostic probes + six ordinary requests: 145.6381 → 220.0017 ms; CPU 140.625 → 203.125 ms; the allocation of managed memory 2,866,624 → 3,066,200 bytes; the observed peak working set 40,464,384 → 45,703,168 bytes. The sum of the time of only the ordinary requests: 13.6861 → 20.3912 ms. This is one short cold process per arm without repetitions; there is no statistical conclusion about efficiency. The external time of the command is stored separately in `before-outer-ms.txt` / `after-outer-ms.txt`; the build, the initialization and the whole PC are not part of the internal timer. Zero external model calls; the Student θ effect and interaction are NOT_MEASURED. The neural C#/ENRU outcomes are not re-evaluated by this experiment.

The nearest checks protect three new risks: an exclusion before the number of candidates is limited at all levels of the cascade; the absence of a hard veto for UNKNOWN; an explicit low-confidence result of the ordinary consumer after a restoration. The already existing source-aware fallback, rule-tagged mapping and ordinary ENRU KNN checks are reused. The targeted launch: 12 passed, 0 failed, 0 skipped ([TRX](../../.kiro/xiigen-slices/work/results/RP01-05C-domain-law-20261016/tests/rp01-05c-targeted.trx)). The Theory forcibly places records under real query signatures for a check of the branches; the natural path of a training-key collision is confirmed by a separate saved public experiment. The full Windows/coverage campaign was not launched.

The falsifier: if a supported opposite-polarity candidate is still chosen, an admissible late record is lost because of an early `Take(k)`, UNKNOWN receives a veto or an empty pool is returned as a successful translation, the assertion about this joint is refuted. A wider guarantee requires a separate context of parts of speech/roles and a new independent experiment.

The RP02.01D handover: the actual symbols `TranslationMemorySourceLaw.Compare` → `TranslationKnnStore.FindExactWithSourceGuard` → `ExecutorUnit.TrySelectKnnCandidate`; policy v1, checkpoint schema 1. The open gap: candidate-conditioned relations for the other grammatical forms and learned scoring among the admissible candidates. The trigger is the next permitted informative contrast/feature passport. RP02.02D owns the actual next-step decoder binding; this answer-memory experiment gives no next-token result. The many-to-many Units/learned Flow stay RP03, the async Orchestrator/higher Graph RP04, continual RP05, projection RP18.
