# P53–P55: useful results, accounting errors and the limits of the transfer

30.10.2026. **READ_ONLY_RESEARCH + the assigned Markdown.** There are no new trainings, inference, tests, builds, changes of product/runner/data/weights and no Git mutations. This is one bounded analysis of three sources; not an audit of the whole catalogue. The parent reported the current local HEAD `e1bc67a3cb5`; the bodies of the named methods were read from the working tree. An independent check of the publication of this HEAD was not performed here.

Practical result: P53 justifies a repair of the batch failure in the translator; P54 the usefulness of a different choice of learned phrases, but with an observed growth of allocation; P55 the elimination of one confident negation error. **No source gives unconditional admission of a general transfer.** The addressed future works are [109](../109-p53-p55-transfer-plan-2026-10-30.md); the new bounded check of the completeness of enumeration is [PHRASE-COVERAGE-CAP-01](../../experimets/cards/PHRASE-COVERAGE-CAP-01.md).

## 1. Primary sources and narrow results

| Source | Primary files | Measured result | Admission limitation |
|---|---|---|---|
| P53-PRIMARY-01 / P53.1 | [report](../../../../../experiments-v2/RP01-MICRO/P5301/results/attempt-0001/report.md), [metrics](../../../../../experiments-v2/RP01-MICRO/P5301/results/attempt-0001/metrics.json), [arms](../../../../../experiments-v2/RP01-MICRO/P5301/results/attempt-0001/arms.json), [before](../../../../../experiments-v2/RP01-MICRO/P5301/results/attempt-0001/before.json), [after](../../../../../experiments-v2/RP01-MICRO/P5301/results/attempt-0001/after.json) | After the failure of the corrupted batch, A left 5 entries, B 0. The sound batch gives 3/3 for both; the old `keep` is kept | B is checkpoint staging in the test bench; the atomicity of publication on an error of Import itself is not proven. On the sound batch allocation +11.19% |
| P54-PRIMARY-01 / P54.1 | [report](../../../../../experiments-v2/RP01-MICRO/P5401/results/attempt-0001/report.md), [metrics](../../../../../experiments-v2/RP01-MICRO/P5401/results/attempt-0001/metrics.json), [arms](../../../../../experiments-v2/RP01-MICRO/P5401/results/attempt-0001/arms.json), [before](../../../../../experiments-v2/RP01-MICRO/P5401/results/attempt-0001/before.json), [after](../../../../../experiments-v2/RP01-MICRO/P5401/results/attempt-0001/after.json) | 3/4 → 4/4; on `close user session` coverage 2/3 → 3/3, 3/3 training answers kept | B is a copy of the composer; the full native B was not executed. Allocation +75.18%; the general limit 2^8 is wrong |
| P55-PRIMARY-01 / P55.1 | [report](../../../../../experiments-v2/RP01-MICRO/P5501/results/attempt-0001/report.md), [metrics](../../../../../experiments-v2/RP01-MICRO/P5501/results/attempt-0001/metrics.json), [arms](../../../../../experiments-v2/RP01-MICRO/P5501/results/attempt-0001/arms.json), [before](../../../../../experiments-v2/RP01-MICRO/P5501/results/attempt-0001/before.json), [after](../../../../../experiments-v2/RP01-MICRO/P5501/results/attempt-0001/after.json) | 3/4 → 4/4; R2 `can't` stops getting a positive translation. Memory separately 1/4 → 4/4; retention 3/3 | B is CopiedExecutorReader; native B was not executed. Resources per arm are unknown; the report undercounts training and calls |

All three sources contain real training `executor-en_ru`. This is training of a discrete memory, not an update of neural weights. There is no ground to call the gain of the reader metric a speed-up/improvement of the training process. Repeated exact-source controls are not counted as generalization. P54/P55 give +25 p.p. and +33⅓% relative to A over four rows; one distinguishing query does not turn into a large corpus.

## 2. P53: a batch failure leaves part of the write

Data: the setup `keep → сохрани`; then `open file → открой файл` and the row `t-invalid` with `ChosenOutputJson = "{"`. The sound control replaces the second row with `close file → закрой файл`. The panel is these three sources; a constant answer gives at most 1/3. Cold 0/3, after the setup 1/3, after the sound batch 3/3.

The exact product path: [TranslationMachine.TrainStructuredBatchAsync:89](../../../../../27.TranslationDomain/TranslationMachine.cs) → [ExecutorUnit.TrainOnExample:404](../../../../../27.TranslationDomain/TranslationTrainedUnits.cs) → the ordinary `GetOrchestratorAsync/RunAsync`. In the machine the trainer call is on line 112; bookkeeping identities on 114–121; the version and history are updated only on 131–144. The executor first deserializes JSON409–410, then writes exact map415, three KNN entries 418–422 and the assigned mappings. An error in the second row leaves the write of the first.

The five added entries of A are three KNN pairs, one exact entry, one identity. This is **not a useful acquisition from a successful batch**, but a side effect of the failure. On the corrupted batch B keeps the original 1/3 instead of the wrongly acquired A2/3; comparing this as a regression of translation training is wrong. On the lawful control both branches acquire two answers and keep the old one.

The measured B: [P5301/Program.cs:718–779](../../../../../experiments-v2/RP01-MICRO/P5301/Program.cs) exports the state, trains a separate `TranslationMachine`, then imports the prepared checkpoint. This confirms protection of the live state against the named preparation error. A failure of the final `ImportCheckpoint` was not injected. The proof must not be extended to cancellation, concurrent readers, several Units, lack of memory or any exception.

**Corrections to the wording of the source:**

- Report:140 claims that the saved identity will force a repeated row to be skipped. The current code does not do this: the trainer is called **before** the identity check, and the check only avoids duplicating the list entry. A hidden skip of training cannot be derived from the observed remaining identity. Idempotency stays a separate contract of owner 106.
- `StableState` in Program:1016–1030 includes learned containers, version/accuracy/flags, identities and only five history fields. It excludes ExportedAtUtc and telemetry history. Therefore what matched is the **canonical checked composition**, not all bytes of the full checkpoint and not a proven durable bundle.
- `LearningBatchResult.CpuMs` is now computed from `Environment.TickCount64` (TranslationMachine:139); this is not an independent CPU-time measurement. Do not use the field name as proof of CPU.

Resources A/B: the corrupted batch 649856/650320 allocated bytes; the sound one 481264/535136, that is +53872 bytes, **+11.193856%**. Wall Train 14/13 ms and 4/6 ms respectively; one measurement does not establish causality or a stable throughput. The whole run 2975 ms, peak45 MB. The direct exception for logical integrity explains the usefulness of the result; it does not make the resource deteriorations absent. The new additional admission bug/cleanup requires no deterioration of the quality and speed of native Train; this is not proven here yet.

The historical budget: 14 **attempts of training rows**, 24 flow calls against the plan 9/18. These are not 14 independent fits. The reasons for the overruns are published; repeating them to correct the report is not assigned.

For 109 a smaller future candidate was chosen: a syntactic JSON check of all really assigned non-held-out rows of the known trainers **before the first TrainOnExample**. This is an unmeasured alternative, not a result of B. It addresses exactly P53.1; a general transaction for an arbitrary failure stays open. Full copying of the state is not transferred automatically with a claim of an acceptable price.

## 3. P54: useful coverage, an expensive incomplete enumeration

Three lessons: `close user → закрой пользователя`, `user session → сеанс пользователя`, `close → закрой`. Each has one `ExecutorPhraseMapping`; WordMappings=null. The exact DTO is shown in [P5401/Program.cs:1233–1248](../../../../../experiments-v2/RP01-MICRO/P5401/Program.cs). The product [AddPhraseMapping:756–760](../../../../../27.TranslationDomain/TranslationTrainedUnits.cs) stores one value per normalized key and does not create additional alternatives.

On `close user session` the product [TryComposeFromPhraseMappings:798–857](../../../../../27.TranslationDomain/TranslationTrainedUnits.cs) takes `close user`, covers 2/3 and refuses at 0.85. Then the real consumer outputs from ordinary-source-knn «закрой пользователя» (close the user) with the final `TRANSLATED`/0.99. B chooses `close` + `user session` and gets the correct text. «Coverage» must not be passed off as correctness: at the eight-word edge B covers 3/8 instead of 2/8, but both refuse; with nine words B goes back to greedy.

The B answer is assembled from components: a successful compose or the actual old fallback. [Report:143](../../../../../experiments-v2/RP01-MICRO/P5401/results/attempt-0001/report.md) explicitly admits that this is not a full run of the new product. The copy with the factor switched off agreed on six rows, but does not prove all future native branches.

The observed allocation on four rows: 19336 →33872 bytes, +14536, **+75.175838%**. Time 37983.8 →130173 µs: B was run first without warm-up; the causal price is not established. Total Train100 ms, the whole run 2258 ms, peak47 MB. One allocation observation is not a series of repeats, but it must not be hidden or written off to the CPU exception. The numerical gate «>5% improvement without >5% other regressions» is not closed. Historically 3 lessons, 26 readings instead of 16: 10 ordinary consumer, 7 copied greedy, 9 copied enumeration.

**Two new addressed boundaries of the source:**

1. [EnumerateSegmentations:1048–1083](../../../../../experiments-v2/RP01-MICRO/P5401/Program.cs) first does `Walk(i+1)`, then branches on each matching span. Therefore this is not a choice of eight independent boolean flags. With one value of each source span the number of full paths satisfies `F(0)=1; F(n)=F(n-1)+sum(F(n-l),l=1..n)`:1,2,5,13,34,89,233,610,1597. The operational cap256 is real, but the mathematical guarantee of a full traversal `2^8` is wrong. On the original panel the cap is not reached; the positive result is kept.
2. [ReadLearnedMaps:1146–1154](../../../../../experiments-v2/RP01-MICRO/P5401/Program.cs) restores the ordinal from the array `Lessons`, not only from the checkpoint. [ExportCheckpoint:499–503](../../../../../27.TranslationDomain/TranslationTrainedUnits.cs) sorts the phrase map by key and does not save the ordinal. The lesson-order tie-break must not be declared restorable from this snapshot alone. The unique best path of the original exam is not refuted by this; variants with equal coverage require a separate contract.

The future product candidate 109 uses an exact bounded search for the best path, not a return of the best of the first 256. A semantic choice of roles is not acquired by this. For a deterministic tie-break, the canonical source-key order with an explicit version was chosen; this is a **proposed adaptation**, not an already measured lesson-order variant. The scope of the first integration is EN→RU, up to 8 normalized source tokens, without an applicable word-map fallback; outside this scope the current path is kept. Allocation and Train are checked separately; the status stays CONDITIONAL.

> **Note of 10 November 2026 (executor): the memory-expense numbers «before → after» and the growth of plus**
> **75.175838 percent in this section belong to the REJECTED PROTOTYPE of the experiment — the very one that**
> **this analysis examined.** For the analysis of 30 October 2026 this is the right subject: its own
> READ_ONLY boundary explicitly excluded new runs, and it honestly called the observation a single one.
> These numbers must not be carried over to the planner installed in the product.
>
> **The prediction of the last paragraph of the section came true.** The paragraph above says that the future
> product candidate uses an exact bounded search for the best path, not a return of the best of the
> first 256, that allocation and Train are checked separately and that the status stays CONDITIONAL. That is
> how it turned out: the phrase-coverage qualification slice accepted on 10 November 2026 measured the installed
> form for the first time, and its expense turned out to be different in size and in nature.
>
> **What was measured for the installed planner.** The slice of the qualification of the phrase coverage (the stable
> name `FIX-P54-PHRASE-COVERAGE`), accepted on 10 November 2026, measured the installed form
> for the first time: an isolated comparison of two assemblers on six readings gives 9 248 against 1 344 bytes, plus
> 588.1 percent; the dense input gives 4 656 against 224 bytes, plus 1 978.57 percent; the share of a whole
> product reading of six rows: 239 488 bytes in all, the share of the planner about 3.3 percent, and this
> share is declared a LOWER ESTIMATE, and not an exact share.
>
> **Which decision was made and by whom.** The third denominator governs: the share of a whole product
> reading. The first two compare the planner with the former assembler, which is not able to do what is required,
> therefore such a ratio measures the price of a new ability, and not a deterioration of the product. The transfer is admitted
> as a small deterioration below the owner's threshold of five percent, but NOT WITH A MARGIN: it is separated from the
> threshold by 1.7 percentage points, and three conditions are named, under any of which the admission is cancelled.
> The parent architect made the decision and published it.
>
> **A caveat about the form: the prototype numbers are inapplicable not only by size, but also in essence.** The
> product contains a different algorithm than the prototype: dynamic programming with one best
> path per point instead of enumeration. The prototype paid with memory for storing all ready variants;
> the installed form does not do this by construction.
>
> **Where the evidence and the decision lie.** The evidence directory of the slice is
> `artifacts/fbe/FIX-P54-PHRASE-COVERAGE/attempt-0001/`; it has the memory use measurement document
> (`allocation-measurement.md`, the section "The verdict by the threshold") and the document of claim boundaries
> (`claim-boundaries.md`). The decision about the denominator is the note of the transfer usefulness filter
> (`../../claude-transfer-benefit-filter-2026-11-10.md`, the section "The architect's decision of the same day: which
> denominator governs the admission by memory expense"). The same substitution of the carrier is already marked in the registry
> of transfers (`../01-registry.md`, the row of the queue about the phrase coverage).
>
> **The original text of the analysis was deliberately left unchanged:** it stays the history of what was
> observed and recorded on 30 October, including both addressed boundaries of the source that it found, and this
> note gives the current position next to it. The table of section 1 of this same document carries the rounded form
> of the same prototype number — plus 75.18 percent — and was also left as it is.

## 4. P55: negation on the only distinguishing row

Lessons: `I can open the door → Я могу открыть дверь`; `I cannot open the door → Я не могу открыть дверь`; `I never open the door → Я никогда не открываю дверь`. Panel R1/R3 repeats the first/third TRAIN, R4 repeats the second; **the only new row is R2 `I can't open the door`**. Its gold is «Я не могу открыть дверь» (I cannot open the door). The limit of a constant answer is 2/4, in TRAIN1/3.

The current [TranslationMemorySourceLaw.Compare:24–41](../../../../../27.TranslationDomain/TranslationMemorySourceLaw.cs) understands a narrow copular regex, including `the box is not empty`; for R2 it returns Unknown. [TranslationKnnStore.FindExactWithSourceGuard:268–291](../../../../../27.TranslationDomain/TranslationUnitContracts.cs) removes only Contradiction. Regex192 splits at the apostrophe, the filter 195–200 removes `not/no`, SourceTokens308–314 removes the short remainder `t`: for the query `can't` the positive source `can` gets similarity1.00. The ordinary consumer errs exactly here.

The measured [PolarityFieldLawB:111–212](../../../../../experiments-v2/RP01-MICRO/P5501/Program.cs) is a closed English dictionary of contractions and simple/always negation markers. Different unambiguous classes give a veto; two negative markers return to the old law. This is a rule-based admission **of actually learned candidates**, not training the model on negation. Correctness A3/4 → B4/4, false acceptances 1→0; coverage in the definition of the copied reader does not change. A cold low-confidence bootstrap must not be considered a proven confident false acceptance.

Memory-only1/4 →4/4 bypasses the exact-source interception, so it is a separate component indicator, not three additional corrections of the ordinary consumer. The full native A is reproduced; [BuildReader:1635–1649](../../../../../experiments-v2/RP01-MICRO/P5501/Program.cs) shows that B is a copied store/executor. Native B and its fresh-load are still needed.

**The accounting is corrected without a new run:**

- Program:1163 runs a batch of 3 lessons on the main machine; 1189–1194 creates a second product reference executor and calls `TrainOnExample` 3 more times. In total **6 native presentations**, of which 3 are the common A/B producer and 3 the additional reference. Report:128 «exactly once, with three lessons» is wrong for the full run. The validity of the common A/B learned state is not cancelled.
- `budget.actual_counters`:30 panel/control calls +8 memory-only +12 admission +4 sensitivity +5 edge = **59 readings/probes**, not 30+24. These are mixed levels: 8 ordinary native flow calls, 4 reference Executor readings, the rest copied reader/store and law probes. Do not call all 59 full model/flow calls.
- The only whole-run set: 4296.7822 ms wall, 750 ms CPU, 2454784 allocated bytes, 46780416 bytes peak. There are no comparable A/B costs and no Train speed. «No deteriorations measured» does not mean a proven absence of resource regressions.

The source itself leaves the second representation defect (`not/no`/apostrophe) unchanged. Its repair should not be attached to the current factor. 109 plans an English opt-in exactly on the EN_RU executor; the generic store/other directions keep the former default. The version of the policy and its code identity are part of the set under 101. Double negation, the scope of negation, other languages and all contractions are not declared qualified on the basis of four rows.

## 5. A new bounded experiment on the completeness of traversal

[PHRASE-COVERAGE-CAP-01](../../experimets/cards/PHRASE-COVERAGE-CAP-01.md), the proposed Q128, is **NOT_RUN**. Natively trained are 28 unique contiguous spans of the suffix positions1..7 of the phrase `Brave red birds build warm nests beside rivers` and one prefix0..1. WordMappings are absent. Neither the long EXAM nor the short `Brave red birds` is part of TRAIN.

After checking exactly 29 phrase keys and the absence of other alternatives, the full DFS has `F(7)+F(6)=610+233=843` leaves on the long row; the short one has 7. A256 ends inside the skip of the first word; B2048 fits the full search. The general bound 1597 applies only with no more than 8 source tokens, one value per normalized span and no additional branching word options. It does not carry over to another graph of variants.

Gold does not take part in the scorer. Both branches use one copied composer, one checkpoint and one metadata order; only the cap changes. The short query gives a non-zero positive learned control. The full recipe, budgets, loader and resources are defined in the card; the expected 843/7 and the correct answers are analytic expectations, not measured results. This experiment does not start the transfer of P54 automatically.

## 6. Owners, coverage of reading and exceptions

| Current plan | What stays with it |
|---|---|
| [101](../101-persistent-state-bundle-contract-2026-10-30.md) | Completeness of state/bundle and fresh-process without a repeated Train; not a new serializer in 109 |
| [102 R3/R4](../102-late-transfer-repair-plan-2026-10-29.md) / [103](../103-transfer-queue-commit-mapping-2026-10-30.md) | `PredicateDatasetRouter` of project 22. P53 belongs to `TranslationMachine` of project 27; this is a different receiver and append path |
| [104](../104-late-learning-evidence-audit-2026-10-30.md) | Audit of P42–P52; not a new check of P53–P55 |
| [105](../105-late-learning-transfer-plan-2026-10-30.md) | P51 topic-key, P52 verified annotations, the conditional P50. Their fields/API are not reinvented here; the common future readback harness keeps one owner |
| [106](../106-feedback-and-transition-memory-plan-2026-10-30.md) | P42 correction adapter and the P47 transition address; the presence of a lesson identity does not mean that Train is idempotent |
| [107](../107-warm-start-learning-coverage-2026-10-30.md) | P49 warm-start coverage of the experimental network; it is not attached to the translation dict/phrase/source-law tasks |

Read in full: three reports and selected primary JSON fields/counters; the exact learning/reader/guard/search methods of the three hosts and of the product; the listed existing tests by name. Raw files are not passed off as independently repeated runtime results. The reconciliation of 101–107 was targeted: 101 was read in full; for the rest, the owners, the status, the corresponding contracts and limits. Truncated output is not counted as a full reading.

AGENTS/CLAUDE and the skills architect-behavior-classifier, planning-session-startup, plan-review, generated-code-review, output-readability, human-readable-architecture-audit, prompt-patch-authoring are available and were reread in targeted fragments; earlier readings of this research session do not replace a full reload of a new large file. A full load of governance/skills, an audit of all callers and green tests are **not claimed**. There are no nested agents. The parent checks e093/R3/R4 separately and integrates the queue; this package does not close the whole research task.
