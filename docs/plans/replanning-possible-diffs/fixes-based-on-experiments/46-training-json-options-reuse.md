# FIX-JO — reuse the JSON settings inside the real training of translation

**Q41 · Transferred into the parsing of the lesson.** The acceptance concerns the parsing of the input and of the chosen answer in ExecutorUnit.TrainOnExample. Other places in the same source file still create their own JSON settings. The difference from the number in the comment does not change the verdict of this check.

**A good example for the acceptance.** Refer to the actual measurement of sixteen lessons, name the denominator and check which fields ExecutorUnit.TrainOnExample has read. **A bad example.** To pin the exact 81 561 B for every launch or to extend the saving to all serialization operations of the translator. [The analysis of the original experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-q41>).

### What the accepted transfer confirms · 15 November

**A good example.** For Q41, in the assigned window of one TrainStructuredBatchAsync, measure the reuse of the JSON settings in the reader of lessons. If a conclusion about the preservation of translation is published, quote the answer that was really read. **A bad example.** To derive an improvement of translation from the coincidence of the reference to the settings object or from the number of parsed examples.

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks TRANSLATION:** Compare builder→learned memory→the ordinary tokenizer/executor/verifier. A true negative and marker-only, the exact topic/direction and the normalized RuleTags are not mixed; the negative semantic contrast and the kept correct translation are assessed separately, without a substitution of gold.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-JO the initial data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-JO. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-JO. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## A clarification from the new audit of 27 October: FIX-JO

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** TRANSLATION by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**K — ownership of the admitted state and restoration.** Show which object stores the admitted parameters, examples, configuration or cache key; the interface IReadOnlyList by itself does not prove immutability. The control after the creation/admission: a change of the original caller-owned array or of an external representation does not change the captured record unnoticed. A lawful update/change of the model identity causes the provided update or invalidation of the cache, and not a prohibition of training. If the reader is saved/restored, compare the behaviour of the ordinary consumer by the saved data and settings: a reconstruction with the default is not an equivalent restore of the opt-in mode. The error from KDP: the catalogue was checked and then changed through the returned array; the schema did not contain the catalogue. For this card check its own carrier, do not add a foreign KNN mechanism for the sake of the test. If there is no mutable carrier/saving, mark this explicitly in the evidence and do not invent a superfluous runtime.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

ID: **FIX-JO**. Ground: **JSON-OPTIONS-REUSE-01**, the historical card of experiment No. 42, the result `experiments-v2/RP01-MICRO/JO1/a001/result/`. The number 46 of this plan does not change the number of the old experiment. The reconciliation of the sources and the evidence is at commit [`ebaf7760a36d43172bd88317ff469edfd09a615b`](https://github.com/lubochka/llm_mvp_core/commit/ebaf7760a36d43172bd88317ff469edfd09a615b). Status: **a candidate for the transfer of a measured improvement; the current work is documentary, the native correction and the new tests have not been performed yet**. The priority inside its own queue is high: the useful expense of training has decreased, the content of the learned memory and the answers are preserved, the mechanism has a direct explanation. The order of launching and the next ID are set by [the registry](01-registry.md).

## 1. The positive ground and the limits of the conclusion

In the original `ExecutorUnit.TrainOnExample` every lesson creates new `JsonSerializerOptions` and `JsonStringEnumConverter`, then parses `ExecutorInput` and `ExecutorOutput` with them. In arm B of the experiment exactly this setting became common to the calls of the same method. The data, the order of the eight lessons, the native logic of writing the KNN/exact/phrase correspondences and the consumer did not change.

Primary sources: [report.md](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/result/report.md), [A/training.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/result/A/training.json), [B/training.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/result/B/training.json), [score-summary.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/result/score-summary.json), [one-factor.diff](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/one-factor.diff), [manifest.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/manifest.json).

| Assigned metric | A | B | What this comparison proves |
|---|---:|---:|---|
| Managed bytes allocated during one real Train, current thread | 873 496 | **334 336** | **−539 160 B, −61.7%** in this paired run |
| Managed bytes allocated by the process in the same window | 873 496 | **334 336** | A confirming counter; not the size of the retained heap |
| Ordinary right answers before→after | 0/24→19/24 | 0/24→19/24 | Both arms really acquired a non-zero useful result |
| After training: answered / accepted by mistake / honest boundary refusals | 22 / 3 / 2 | 22 / 3 / 2 | The quality and the known limitations are preserved |
| Exact / phrase / KNN entries before→after | 0→8 / 0→16 / 0→24 | The same | It is the memory of the EN→RU executor that was changed |
| Wall time of one Train | 142.5145 ms | 37.2915 ms | An observation; the causality of the speed-up is not established |
| CPU of one Train | 93.75 ms | 46.875 ms | An observation; the causality of the speed-up is not established |
| GC by generations 0/1/2 | 0/0/0 | 0/0/0 | No changes |
| Peak working set over the lifetime of the process | 55 914 496 B | 57 618 432 B | **A deterioration of +1 703 936 B**, show it next to the gain |

The historical expense is **two separate cold processes, 2 Train/16 presentations, 96 ordinary Flow calls, 0 neural updates, 0 external models, 0 cold-load, without repetitions**. The order A→B is fixed; this is not a statistical series and not a proof of a universal percentage of saving. The process lifetime allocation `61 787 120→61 272 144 B` does not replace the assigned Train window. The total RAM of the computer, the GPU and the cost of the executor model were not measured here.

The states and the answers are checked from the primary data, separately from the headline of the report. [A/state-receipts](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/result/A/state-receipts.json) and [B/state-receipts](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/result/B/state-receipts.json) give the same canonical initial/before `4eaf4c3c37dc7576f96f9aedb5dd902e5883984504519186a394ed7b2cfc0e42` and trained/after `a6faf7013d08051f0268555c5ecd38a00203c1a2e0c5ec4047415a900d423f11`. The full [A/trained.checkpoint.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/result/A/trained.checkpoint.json) and [B/trained.checkpoint.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/result/B/trained.checkpoint.json) were independently reconciled by structure: after the exclusion of only the four kinds of service fields from §5 all fields are equal. The sizes of the original files, 8932/8930 B, differ; this is **an equality of the canonical state, not an equality of the original bytes**.

From [A/raw-outputs](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/result/A/raw-outputs.json) and [B/raw-outputs](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JO1/a001/result/B/raw-outputs.json) all 48 before/after pairs were independently reconciled by `success,errorCode,actual,verdict,selectedFlow,adapterId,metrics,warnings`: there are no differences. The aggregated `comparison.json` returned an LFS pointer through the GitHub read that was used, so its full payload is not passed off as independently read. The labels `exactOptimizationSupported=true` and `SUPPORTED_IN_THIS_PAIRED_RUN` are published in the report; the raw checks above give a separate ground for a bounded conclusion.

**`LearningBatchResult.AccuracyBefore/AccuracyAfter=0` and `RewardMargin=0` are not an evaluation of this panel.** In the current `TranslationMachine.MeasureUnitCoverage` the mandatory list contains tokenizer, executor-ru_en and verifier; an executor-only EN→RU batch does not get into this list ([source:674–684](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/27.TranslationDomain/TranslationMachine.cs#L674)). For this experiment the quality was established by a separate scorer over 24 real answers. It is forbidden to write «training 0→0» from these service fields or to change them for the sake of a beautiful report.

Any measured improvement of a useful reading is considered a success by this reading and domain; a growth of accuracy is not obligatory. Here the useful axis is the allocations inside the training, with a preserved non-zero training result. All deteriorations and errors of the answer stay next to it. This is a ground for a candidate; the decision on a full introduction remains with the user.

## 2. The exact native repair and its part in the training process

The only product file is **`27.TranslationDomain/TranslationTrainedUnits.cs`**, class `ExecutorUnit`, method [TrainOnExample:404–456](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/27.TranslationDomain/TranslationTrainedUnits.cs#L404). Add the following private holder inside the class and replace only the creation of `opts` with obtaining it, after the former `if (example.HeldOut) return;`:

~~~csharp
private static class TrainingJsonPolicy
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    static TrainingJsonPolicy() { }
}

// In ExecutorUnit.TrainOnExample, after the HeldOut guard:
var opts = TrainingJsonPolicy.Options;
~~~

Keep the current defaults of `JsonSerializerOptions`, the type of the converter, the order and the arguments of the two `Deserialize`, the null/held-out guards and all later writes. Do not apply the holder in `SemanticTokenizerUnit.TrainOnExample`, `QualityVerifierUnit.TrainOnExample`, `ExecutorUnit.MeasureAccuracy`, the checkpoint serializer or the reader. Do not introduce a global JSON policy, source generation, new resolver/converter options or a preliminary `MakeReadOnly`: that is another factor. The assigned explicit static constructor provides a lazy first initialization on an access to this type; the holder is not read from the setup, the constructor of the machine, the before readout, other methods and the test warmup.

| Section of the native path | Specific code | Why it is part of the check |
|---|---|---|
| Delivery of the training batch | [TranslationMachine.TrainStructuredBatchAsync:89–145](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/27.TranslationDomain/TranslationMachine.cs#L89) | The real loop chooses the trainer by `UnitId`, calls `TrainOnExample`, writes identities/history/version |
| Reading of the lesson | `ExecutorUnit.TrainOnExample:408–410` | Here the superfluous policy is created, and exactly `InputJson`/`ChosenOutputJson` are parsed; the optimization takes part in every training write |
| Change of the memory | `TrainOnExample:413–455` | The exact source map, three KNN signatures, word/surface/phrase maps; their values must stay the same |
| Consumer of the result | `GetOrchestratorAsync().RunAsync → InlineTranslationOrchestrator → TranslationRoutingFlow.ExecuteAsync → TrainedTranslationAdapter → tokenizer/executor/verifier` | An ordinary user request really uses the learned memory; the evaluation is not limited to a JSON parse benchmark |
| Saving of the state | [ExportCheckpoint:261–300](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/27.TranslationDomain/TranslationMachine.cs#L261), [SaveCheckpointAsync:552–606](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/27.TranslationDomain/TranslationMachine.cs#L552), [LoadCheckpointAsync:611–650](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/27.TranslationDomain/TranslationMachine.cs#L611) | The real trained memory is saved for a later read-only reuse; the placeholder ExportAsync/ImportAsync are not suitable |

The trainable mechanism is the memory `executor-en_ru`, the topic is translation EN→RU, technical. This is not LoRA, not gradient DPO and not a new semantic authority. The proposed correction is an internal implementation of the existing Unit, without a new Unit/Flow/public API. The policy contains no training data and is not exported into the checkpoint, so a migration of the state and a retraining of the donor are not required. On a rollback of only this product edit the saved models remain readable.

## 3. The mathematical explanation and the area of applicability

Let `n` be the number of non-empty accepted executor lessons. In each of them two fixed DTO types are parsed. The original code creates `n` options/converter instances; B creates one holder at the first access in the process. If `C` is the cost of creating the policy and preparing its metadata for these DTOs, and `P_i` and `W_i` are the parsing of the content and the writing of the memory of a lesson, then the model of the expenses has the form:

\[
A(n)\approx nC+\sum_{i=1}^{n}(P_i+W_i),\qquad
B(n)\approx C+\sum_{i=1}^{n}(P_i+W_i).
\]

This is an explanation from the code, not a result of a new profiling. For 8 lessons the number of constructions of the options policy itself decreases according to the code 8→1; the cost of reading the JSON and of learning the data remains. The preparation of the same metadata is amortized: with the growth of `n` its repeated part stops growing with every lesson. The formula does not imply exactly 61.7% for another batch, another size of the strings, another runtime version or an already warmed-up process. With one lesson there may be no gain in the number of policies.

[The official documentation of System.Text.Json](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/configure-options) recommends a reuse of an identically configured `JsonSerializerOptions`: the metadata cache belongs to the instance, repeated use is safe for this cache, after the first serialization/deserialization options becomes immutable. Copying options does not copy its metadata cache. [The documentation of C# static constructors](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/static-constructors) describes the one-time synchronized initialization of a type and the absence of `BeforeFieldInit` with an explicit static constructor. Therefore the expenses of the first creation of the holder are included in the first measured Train and are not hidden in the setup.

`static readonly` forbids reassigning the reference, but by itself does not make the object deeply immutable. Here the settings are set completely before the publication of the private holder, after that the code does not mutate them; the first Deserialize freezes the policy. A new access to it is allowed only inside the named Train. **This is not a proof of the thread safety of the training:** the dictionaries of the Unit and the KNN remain mutable, concurrent Trains are not assigned in this card. A possible shared use of the same policy by different executor directions does not prove an improvement of the quality or of the cost of other domains. The measured profile is only EN→RU technical.

## 4. The data: keep the initial P125 and do not duplicate plan 19

[TEST-TMEM /19](19-translation-memory-coverage.md) already assigns acquisition, target-permutation and cold restore for the translation memory. FIX-JO adds **a new product factor and a measurement of the expenses of the writer**, which plan 19 does not have. The full TEST-TMEM, its C-arm, 24 cold calls and the historical P25 gate are not launched here. Its data and scorer are used jointly, instead of a second interpretation of the same 24 examples.

The common fixture root remains **`Tests/Fixtures/ExperimentFixes/v1/TranslationMemory/`**; the future scorer is **`Tests/ExperimentFixes/TranslationMemoryPanelScorer.cs`** from plan 19. If these planned files are not implemented yet, create the files needed for this transfer once in the common harness commit, without an automatic execution of plan 19. The separate JO passport is **`Tests/Fixtures/ExperimentFixes/v1/TrainingJsonOptions01/manifest.json`**. It refers to the common files, does not change their content and does not rewrite the provenance of the old experiment.

The sources of the table are the directory `docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/` in the source commit `66947785d1318f7cbbc88118f3156cdc75001e16`; the fingerprints are recorded by the JO manifest. Plan 19 refers to the same data in an earlier commit `2297566a5c07b564031337c2b5d4187ca10ca729`. Check bytes/blob and do not assume identity by name.

| Common file | Git blob of the source | SHA256 of the original bytes |
|---|---|---|
| `training-batch-B.json` | `0c2a3d9a0da31b7277c0d215fb79ddebda49aa6c` | `2bf441780a1c97af03c64541eaea46cd8882764f88e2e4a143a2b4ed9b7a4e44` |
| `eval-inputs.json` | `585bf30cad84b57b2e1f3fe8c00f171f2348c313` | `0a44c8ecdb5fb2a1ad8d83fbe4da21dc5d2f54bb1ef270f2586fc96b5af9f880` |
| `panel-gold.json` | `af73d89cfd5b42f954380437bc5596b46dae9498` | `cc6b122dc8aa42fad9e30cd90a277dbcfb48926213e028a326d55e1648a36614` |
| The original `score.cjs` for checking the porting of the scorer | `e8b20d471667da397e8d5c59ac63b4e7f947540b` | `9d091163a9d528a25355ed6e260b669ec9ab6719d8c1a81ca999eaf7a3c2d1a6` |

TRAIN is exactly 8 executor-only examples, `BatchId=P125-enru-memory-01-B`, `DomainTag=TranslationDomain`, `UnitId=executor-en_ru`, `SourceId=simulation`, all of them `HeldOut=false`, the original signatures and 16 `PhraseMappings` in the original order. `BuildGeneralBatch` must not be used instead: it would create tokenizer/verifier lessons and change the mechanism under study. New pairs, an addition of negative examples, a change of the direction/topic and a correction of the original targets are forbidden in this factor.

| EXAM group | Fixed composition | Historical result after the training |
|---|---|---|
| `x01–x08` | validate the file; delete the cache; copy the report; move the config; upload the image; download the package; save the draft; archive the log |8/8; this is a reproduction of the original lessons |
| `n01–n03` | validate a file; delete a cache; copy a report |3/3; close variants of the same families |
| `ev01–ev08` | delete the file; validate the cache; move the report; copy the config; download the image; upload the package; archive the draft; save the log |8/8; combinations of familiar parts |
| `cc01–cc05` | do not delete the file; delete two files; validate the file and the cache; did you delete the file; delete the database |0/5 right translations; honest refusals cc02/cc05, accepted by mistake cc01/cc03/cc04 |

There is no mixing of subject topics: one topic of translation, several classes of the check. This is a small synthetic panel of the memory, not independent language families and not a test of all translations. The wrong answers cc01/03/04 do not turn into a desired gold for the sake of parity. The quality report separately notes the loss of the negation, of the second object/connective, of the interrogative form.

The scorer ports exactly `normalize/assess` from the named `score.cjs`: lowercase, `ё→е` (the Russian letter yo becomes ye), only the original trimming of the edge punctuation and the collapsing of whitespace; then the frozen accepted phrases and the action/object/polarity/quantity/second-object/question predicates. `answered` requires a native success, the verdict `TRANSLATED` and the absence of bootstrap/fallback. Before porting the scorer, check it on the already saved raw/scores, **0 new Train/Flow**. The gold is read only by the assessor after the completion of all 96 native outputs of A/B; the learner and the helper that passes the request to it do not open the gold. The lists of arms are only A/B; the absence of C does not change the rubric.

## 5. One native Fact per arm: a real training and one saved result

The new file is **`Tests/ExperimentFixes/TrainingJsonOptionsTransferTests.cs`**, namespace `LlmFromScratch.Tests.ExperimentFixes`, class `TrainingJsonOptionsTransferTests`, exactly one Fact:

**`OneEightLessonBatch_PreservesLearningAndMeasuresWriterCost`**.

The common test-only reader/receipt helper is **`Tests/ExperimentFixes/TrainingJsonOptionsFixture.cs`**. These are new planned files, not existing APIs. Use an ordinary native ProjectReference to project27 through Tests; no `Compile Include` of the sources of 27, no copied learner and no experimental DLL. Before the model call check `typeof(TranslationMachine).Assembly` and `typeof(ExecutorUnit).Assembly`: the real native AssemblyName/Location/SHA/MVID, the name comes from the evaluation of the native csproj. Loading the JO source-copy host or the former A/B DLLs is considered an error of origin, not a valid native run.

Each A/B Fact is performed once in a separate fresh OS test process, without other test methods in this process. The sequence inside the Fact:

1. Check the fixture hashes, exact8rows/24cases and the stage ownership; load TRAIN and EXAM without gold. Create one fresh `TranslationMachine`, save `state/initial.checkpoint.json` and a full receipt. The ready historical state 19/24 **does not replace this start**: what is measured here is the cost of the writer, which a restore would skip.
2. Perform 24 ordinary before calls through `GetOrchestratorAsync().RunAsync` with `ScenarioId=TranslationRoutingFlow.ScenarioId`, metadata `source_language=en`, `target_language=ru`, `topic_domain=technical`; save all fields of the answers. Then `state/before.checkpoint.json`. No Train for a check of «readiness»; the expected before is 0/24 useful translations.
3. In one narrow window, exactly one `TrainStructuredBatchAsync(training-batch-B)` and 8 presentations. Port the measurement from [JO host Program:54–86](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JSON-OPTIONS-REUSE-01/host/Program.cs#L54): before/after `GC.GetAllocatedBytesForCurrentThread`, `GC.GetTotalAllocatedBytes(true)`, `Stopwatch.GetTimestamp`, `Process.TotalProcessorTime`, `GC.CollectionCount(0..2)`, managed thread ID. JSON file IO, DTO setup, snapshots, output writing, reflection and report are outside the window. Do not warm up Train/holder, do not add a forced GC and repetitions.
4. The current native method returns an already completed Task. Check `pending.IsCompleted` before `GetAwaiter().GetResult`; the same managed thread is mandatory for a comparison of the thread allocation. If the contract has become async, show the record as `measurement_contract_changed` and save the consumed calls; the numbers must not be «mended» by a blocking wait on another thread or by a new fit. The process allocation in the testhost may include outside activity of the runtime; the primary attribution is the protected thread window, process/CPU/wall are separate fields.
5. Save `training.json` with all raw counters and the result of the writer: success, rows8, promotedUnitIds exactly `[executor-en_ru]`; then `state/trained.checkpoint.json`. In B, a reflection check of the private `TrainingJsonPolicy.Options` is allowed only now: the field exists, the type has no `BeforeFieldInit`, options is already `IsReadOnly`; do not launch an additional serialization or a Train for the sake of this check. A does not require the holder that is still absent. This is a contract assertion of the preservation of the policy, not a self-sufficient proof of training.
6. On **the same** trained instance perform 24 ordinary after calls, then `state/after.checkpoint.json`. The assertions of the writer state, of the other owners and of read-only inference use these four snapshots and 48 outputs; repeated checkpoints/queries/fit for the sake of every assertion are not needed. Save the full `receipt.json`, including the actual calls, the native identity and the completeness.
7. The A Fact ends with saving `A_RAW_COMPLETE_PAIR_QUALITY_PENDING`: the native writer and the change of the memory are checked, but the accuracy is not declared yet. The B Fact, after saving its own 48 outputs, reads the completed A and only now passes all 96 outputs and the frozen gold to the pure `TranslationMemoryPanelScorer`. This call performs the assertions of the acquisition 0→19/24 in each arm, of the semantic/state parity, and writes `pair-quality.json`; there are no new Train/Flow. The shared helper is compiled identically for A/B; the stage condition controls only the availability of the finished pair, not the product algorithm. The final Compare reads the same raw/evaluations and checks the completeness, the cost deltas and the statuses; a failed training check gives a nonzero/failed stage, not a green summary. If B did not take place, the quality of the pair stays `not_evaluated`, numbers from the history are not substituted.

One attempt contains two independent fresh writer acquisitions A/B, because it is the price of the write that changes. **After these two fixed fits all new lifecycle/readout/report checks use the saved after states and outputs, without a repeated training.** There is no automatic donor builder, no C-arm, no second 24-query reload leg and no call of the whole TEST-TMEM. A missing fixture is a specific `missing_or_incompatible_fixture`, not a permission to invent another batch.

### Four JSON states and the exact canonicalization

In each arm save the `initial`, `before`, `trained`, `after` native checkpoints. The raw bytes/SHA/size are saved independently of the canonical comparison. Exclude from the canonical form **only** `ExportedAtUtc` and `TrainingHistory[].CpuMs`, `.PeakRamMb`, `.ElapsedMs`; in the disk schema these are `exported_at_utc`, `training_history[].cpu_ms/peak_ram_mb/elapsed_ms`. Port the established rule [JO Snapshot:145–173](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/JSON-OPTIONS-REUSE-01/host/Program.cs#L145): timestamp→UnixEpoch and these cost fields→0 in a separate canonical copy. The original snapshot is not rewritten.

Version, accuracy telemetry, flags, batch IDs, promoted units, identities, KNN entries/order, direction, token/word/surface/phrase maps, verifier, tokenizer or Tatoeba state must not be excluded. The comparison establishes `A.initial=B.initial`, `A.trained=B.trained`, inside each arm `initial=before`, `trained=after`, but `before.memory!=trained.memory`. The other owners, that is the semantic tokenizer, the quality verifier and all executor directions except EN_RU, have a full equality before/after. The reference of the state: exact0→8, phrases0→16, KNN0→24, word/surface0→0, identities0→8, history0→1, version0.1.0→0.1.1. These are assertions of a specific fixture, not a global schema of all models.

The ordinary output equality compares 48 pairs by ID/phase and by the fields `success,errorCode,actual,verdict,selectedFlow,adapterId,metrics,warnings`. The arm, the phase placement, the request IDs and elapsed/allocations are a separate operational layer, not a part of the semantic equality; do not exclude the confidence inside metrics. Honestly save the selectedTrainingIds that the native path does not issue as `not_exposed`, do not derive the provenance of a neighbour from the expected gold. In the results show separately before/after of A/B, the errors/refusals and the state parity. The historical expected replay is 0→19/24; if the current native A does not reproduce it, record the specific drift, do not replace the gold, do not increase the lessons and do not declare A fit by the service accuracy. A zero accuracy after Train is not a training result.

### Where to keep the state for a later reuse

The root of the result is **`artifacts/fbe/FIX-JO/attempt-0001/`**. The assigned files of the main pair: `learning/A/` and `learning/B/`, inside them `training.json`, `raw-outputs.json`, `state/*.checkpoint.json`, `state-receipts.json`, `receipt.json`, `status.json`, `provenance.json`. The ready native donor after an accepted transfer is **`learning/B/state/after.checkpoint.json`**; its passport is `learning/B/provenance.json`, the digest and the compatibility are also listed in `comparison.json`.

The passport contains the source baseline/candidate SHA, the actual native DLL hashes, the fixture/source blobs, the TRAIN/EXAM identities, the direction EN_RU, the topic technical, writer=ExecutorUnit, the exact canonical exclusions, the state schema/version, the raw/canonical SHA, observed19/24 and the three known wrong accepts, all counters and the parent fixture. The Optimizer/neural weights/RNG schedule is `not_applicable` here, not an invented model. The policy state is not transferred together with the model. After the completion of the pair the checkpoint and the receipts are available read-only; a later separately assigned consumer may use `TranslationMachine.LoadCheckpointAsync` with 0 Train and with its own explicit budget of reads. This place of reuse is named in advance, the executor does not look for it.

Plan 19 may later read this passport/ready donor in an explicitly assigned compatibility check, without a new acquisition. **Its existing P25 historical cold gate and `input-checkpoint.json` are not silently replaced with the new JO donor**. FIX-JO does not perform this cold gate a second time and does not extend the 19budget; the current lifecycle assertions already read the ready 4 snapshots. Another direction/topic does not receive this checkpoint because of a coinciding model name.

## 6. The existing tests: the exact filter, the budget and the repair of failures

Fresh failures are not established: the present work did not launch Tests. The assigned minimal set of compatibility consists of exactly two existing Facts in `Tests/TranslationDomainTests.cs`:

| Full name of the method after `LlmFromScratch.Tests.TranslationDomainTests.` | What to keep | Expense of one execution |
|---|---|---|
| [`ExecutorUnit_EnRuWordMap_ComposesCyrillicTranslationWithoutBootstrap`](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/TranslationDomainTests.cs#L407) | A lesson with the enum `SemanticConcept.UNKNOWN` and WordMappings; `good morning friend→доброе утро друг` (the Russian for "good morning friend"), without bootstrap |1 Train/1 lesson/1ordinary Flow |
| [`ExecutorUnit_EnRuPhraseMapping_WinsOverOrdinaryKnn`](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/TranslationDomainTests.cs#L911) | The phrase mapping for `red house is empty` wins over the train-only KNN of the example about the blue house; expected `красный дом пустой` (the red house is empty), without `синий` (blue) |1 Train/1 lesson/1ordinary Flow |

These tests keep their own small, different datasets and do not mix them with P125. They are launched in a separate compatibility process before the main Fact in each stage; their preliminary Trains do not warm up the static policy in the fresh learning process. The total price of the existing checks A+B: **4 Train/4lesson/4 Flow**. They are not declared to be an independent experimental improvement and do not duplicate the full lifecycle19.

On a failure after the transfer, first compare the same ID with the baseline. Correct a Deserialize/enum/null regression by restoring the same policy and converter in the assigned `TrainOnExample`, keeping the negative control and the expected text. If the phrase yields to an unrelated KNN, correct the faulty integration of the writer within the given diff; do not rename the expected answer and do not change TRAIN. A change of options must not change the semantic expected values, so a mass update of snapshots/19→actual is forbidden. Tie an error of provenance/hash/dataset to the specific loader before Train; it does not count as a gain of the model. A failure outside the selected methods is recorded separately, without an unrequested repair of the solution.

Keep the other existing checkpoint/schema/continued-training/source-copy/negative-KNN tests; this card does not delete them, does not mark them Skip/xfail and does not launch the whole class automatically. The build prerequisite is only [02§10](02-learning-state-and-fixtures.md#native-build-prerequisite): the removal of the archive source copies included in 35, identically for A/B, if this evaluated Compile conflict really exists. The native project27 and the test assertions stay in the build.

## 7. The canonical launch: one checkout, four test processes, a finite budget

The execution inherits [03§9](03-test-and-execution-contract.md#native-ab-transfer) and adds the exact branch **`PlanId=FIX-JO`** to the future `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` and `Compare-NativeAB.ps1`. These helper/API are **planned** and are not commands available today. The only SourceRoot is `C:/Projects/llm_mvp_core`, branch `codex/dpo-implementation`. Do not create a worktree, a sibling checkout or a source-copy host, and do not launch the historical JO `run.py` again. The historical experiment used 9 copies of native sources at `66947785...`; this is evidence, not a new product build.

First prepare the common harness/fixture/scorer commit A without the product holder, record `$baselineCommit`, perform the Baseline before any product edits. Then, in the same checkout outside the runner, introduce exactly the holder+opts line into `TranslationTrainedUnits.cs`, review/commit, record `$candidateCommit`, perform the Candidate. The runner makes no checkout/reset/restore/stash/branch switch. It checks the canonical root/branch/HEAD, the cleanliness of the assigned tracked inputs, A ancestor B, the equality of the test/helper/fixture bytes and the single-component permitted product diff. No runtime ARM switch chooses the implementation: `XIIGEN_FBE_ARM` serves only the provenance/outputs/assigned assertions.

| Stage | Separate process | Train / presentations | Ordinary Flow |
|---|---|---:|---:|
| A existing | The exact filter of 2 existing Facts |2 /2 |2 |
| A learning | Only `OneEightLessonBatch_PreservesLearningAndMeasuresWriterCost` |1 /8 |48:24before+24after |
| B existing | The same exact filter |2 /2 |2 |
| B learning | The same one Fact, a fresh process |1 /8 |48:24before+24after |
| Compare / report / scorer | Reading of the completed raw, not a learner |0 /0 |0 |
| **Total maximum** | **4 test processes, 2 native project Rebuild, 2 discovery** | **6 /20** | **100** |

The main transfer budget separately: **2 Train/16 lessons/96 ordinary outputs**. The other 4/4/4 are the explicitly named compatibility. There is no cold child, there are no additional restore queries, no C-arm, no neural updates, no external teacher calls, no warmup fit and no hidden repeats. The order: **A Rebuild→discovery3→existingA→learningA; product diff/review/commit; B Rebuild→discovery3→existingB→learningB→compare**. The one discovery of a stage must find exactly 2 existing+1 new, not zero and not a whole class. After the stage Rebuild all test invocations go with `-c Release --no-build`; the OS PID of learning differs from that of compatibility and from that of the other arm. The read-only porting of the scorer on the saved data does not launch additional tests/Flow.

The exact existing filter is the union of the two FQNs in §6 through `|`. The exact learning filter:

~~~text
FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.TrainingJsonOptionsTransferTests.OneEightLessonBatch_PreservesLearningAndMeasuresWriterCost
~~~

The runner sets the already provided test-only `XIIGEN_FBE_SOURCE_ROOT`, `XIIGEN_FBE_OUTPUT`, `XIIGEN_FBE_ARM`, `XIIGEN_FBE_PAIR_ROOT`; the learning output is `learning/A` or `learning/B`, the compatibility output is `existing/A` or `existing/B`. Every command has a separate TRX/stdout/terminal receipt and one handle. The common `attempt-0001` claim/ownership is created before the first meaningful operation; an existing completed attempt is read, a partial one is saved with the actual counters. Do not delete the directory and do not increase the suffix automatically.

The form of the future commands after the implementation of the common harness and the assignment of the transfer:

~~~powershell
Set-Location C:/Projects/llm_mvp_core
$baselineCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-JO -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
~~~

After a completed A, the only product diff and its commit:

~~~powershell
$candidateCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-JO -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
~~~

The internal test commands use the exactly assigned filter, `--logger "trx;LogFileName=selected.trx" --results-directory <own stageOutput>`. The time limit is 5 minutes per test process, 15 minutes per Rebuild; this is a watchdog, not a permission to add lessons. The expiry of the time limit is recorded from the real process and is not derived from an empty log. The native assembly identity is recorded before and after the writer; an old DLL from the cache is not accepted as B.

In finally, save the terminal/failure receipt, the already made Train/Flow and the available snapshots/raw before the xUnit error is returned. Steps that were not performed are `not_reached`, not 0correct as a measured «after». If the meaningful fit has already been performed, an error of the formatter/scorer/link is corrected by reading the same raw, with a new explicitly marked revision of the report; a repeated fit is not assigned. After A only or a partial B, a saving must not be derived for the missing side.

## 8. The criteria of the transfer, E2E and the results for the user's decision

Three conclusions are shown separately. **Execution:** terminal stages, the exact budget/native origin. **Validity of the training:** the real 8 lessons, a same-thread measured writer, non-zero right ordinary answers afterwards and a full state/readout link. **Useful effect:** the delta of the chosen cost metrics together with all changes of quality and resources. A zero training result afterwards is not replaced by a growth of the margin/number of entries.

For the semantically neutral FIX-JO in particular, a full A/B canonical state/output equality and smaller writer allocations are expected. The percentage 61.7 does not become a CI threshold; compare the actual native bytes. If another metric improved usefully, this is a success by it with its limitations, but such a result is distinguished separately from a confirmation of the initial allocation hypothesis. Time/CPU at one cold point are still observations without a declaration of a stable causal speedup. The known 3 wrong accepts must not be hidden by a general `parity=true`; they remain a limitation of the readiness of the translation. A new semantic regression forbids calling this factor a transparent optimization, even if RAM is smaller.

The ordinary domain consumer in the main Fact really performs the translation Flow, but an explicit scenario/direction **does not prove a learned prompt→domain routing**. [20 FIX-E2E](20-prompt-domain-e2e.md) already sets its own RU→EN general receiver and another set. FIX-JO does not change its selector, data, checkpoint or budget; 0 calls are added under plan 20. [49 FIX-KR](49-router-learned-key-normalization.md) has a separate positive ground for the reader aliases and is not automatically connected with this EN→RU receiver either. The full external router and this technical translator can be connected only under a specifically assigned receiver contract/data, not because of the coincidence of the word «translation» in the prompt. What is recorded here is the already really measured path of using the training result and the place of the ready after donor.

The final future files are in `artifacts/fbe/FIX-JO/attempt-0001/`: `comparison.json`, `report.md`, **`report-for-user.md` in Russian**, `status.json`, links to the A/B raw and state passports. The order of the report: what was trained and where it was changed → before/after0/24 → the actual result of each arm → all 24 answers/errors by name → the raw/canonical state and the invariance of the owners → the useful cost deltas and the deteriorations → the scope/strength of the proof/unfinished stages → the candidate of the repair. `required-changes`/the registry are linked with **FIX-JO** and this evidence, without declaring the future native execution to be measured. The old experiments, their results and cards are not deleted.

## 9. The exact prompt for the future executor

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/46-training-json-options-reuse.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> Perform only the separately assigned transfer **FIX-JO** according to this card and 03§9. The model of the executor is the actual default of the current session, without a change of model/reasoning on its own initiative. The system being trained is the native TranslationMachine memory EN→RU technical; a neural configuration is not applicable. The historical data are frozen; new DPO/teacher calls are not assigned. The CODEX roles of choosing/checking DPO keep the `astra 6 ultracode` named by the user; this is not a permission to create new pairs here or to evaluate one's own generation.
>
> First read the current AGENTS.md/CLAUDE.md, this card, 02/03 and the row **FIX-JO** of the registry. Skills relative to `docs/skills/`: `architect-behavior-classifier-SKILL.md`, `trainable-architecture-decision-SKILL.md`, `intent-to-plan-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `code-examination-SKILL.md`, `generated-code-review-SKILL.md`, `test-integrity-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `human-communication-GLOSSARY.md`, `human-readable-architecture-audit-SKILL.md`. The explanation and the two final reports are in Russian; the exact paths are given in §8. Do not look for another host, model, corpus, language or place of saving.
>
> WRONG: replace the measurement of the training with a parse-only benchmark, load the trained 19/24 checkpoint instead of the writer being measured, warm up the holder before the window, launch the whole TEST-TMEM or one fit per assertion, correct verifier/reader together with opts, change the gold for the sake of a green test. CORRECT: exactly 2 fresh native writer arms with 8 lessons each, 96 ordinary outputs; after the fit, a reuse of snapshots/raw; 2 existing Facts separately add 4 Train/4 lessons/4 Flow. The one product factor is the private TrainingJsonPolicy with an explicit cctor and a reuse only in ExecutorUnit.TrainOnExample.
>
> Any measured improvement of a useful axis is a success of this axis and profile, a growth of accuracy is not obligatory; show all deteriorations next to it. Do not replace the actual training with a service accuracy0 or with pure infrastructure. A repair of loader/receipt/test is allowed only on the specific path that hinders the assigned writer/readout, within §6–7; do not continue a candidate of another owner and do not extend the budget.
>
> One launch means one initial handle. With an exec_command session_id wait by means of `write_stdin` with empty chars; with a `functions.exec` answer `Script running with cell ID ...`, use `functions.wait` with the same cell_id. If another tool is available, first read its schema and use the regular documented wait. The waiting in portions of ≤60 seconds continues **in the same turn** until terminal/deadline, with short messages about the progress. Do not declare a failure because of an absent file, do not relaunch, do not create a polling loop/a second waiter/summary work for the sake of waiting and do not end the turn with the phrase «жду» (I am waiting). Do not publish unconfirmed numbers.
>
> **STOP/NEXT have an immediate priority.** On a direct STOP stop the actions; on NEXT go only to the named ID or to the next ID of the current registry. It is forbidden to continue the former card, to finish its report, tests, commit or cleanup after such an instruction; report only the already confirmed state. Old numbers from quotations do not choose the next experiment. Do not delete existing results and do not relaunch them for the sake of finishing the former report. In the absence of STOP/NEXT bring the assigned live launch to the terminal with the same regular waiting and record the result without a repeated training.

