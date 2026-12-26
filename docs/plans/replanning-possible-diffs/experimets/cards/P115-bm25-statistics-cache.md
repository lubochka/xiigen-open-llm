# P115. BM25 does not recompute one corpus for each candidate

<!-- POSTQ011-2026-11-04:START -->
## POSTQ011 — 2026-11-04: a short delta to 153/155 for the producer Output

**Basis:** [the POSTQ011 audit](../../fixes-based-on-experiments/codex-158-postq011-transfer-and-experiment-audit-2026-11-04.md) and [the addressed plan](../../fixes-based-on-experiments/codex-159-postq011-addressed-repair-plan-2026-11-04.md). The source cut `45bd4e371f511e29c053f8117d61f43365abb460`. This is a refinement of the current owner and the acceptance; the queue, statuses and historical results are kept. The current native acceptance is **UNRUN**; the document audit did not launch training.

**The former owner R117-04 / R28 / EVID-P115-ACCEPTANCE.** [DescribeOutput:174–176](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/18.CapabilityTraining/CorpusStatisticsSnapshot.cs#L174-L176) reduces `null` and `""` to one string before the already implemented framing. The ordinary [Train:159–199 / DescribeCorpus:484–488](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/18.CapabilityTraining/LlmIngredientLogicalUnits.cs#L159-L199) admits a null Output and uses this producer form at fingerprint/reuse. [The test null Text:353–358](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/Tests/ExperimentFixes/LexicalCorpusStatisticsTests.cs#L353-L358) calls the helper with a Text that the ordinary Train does not accept; it does not close the legal Output counterexample.

**The next addressed acceptance.** Through the lawful producer compare two corpora with identical Id/Text and different null/empty Output: the fingerprint and the decision of reuse must keep the difference provided by the contract. Keep the positive approved→cancelled and the already corrected framing; do not build a new cache and do not repeat PRIMARY. The real caller is checked, not a new helper that bypasses DescribeOutput. The current native acceptance is UNRUN.

**Kept by 153:** warm normalizations 156→4, allocations 159344→28336 bytes, parity score/rank/target/confidence for 16 candidates. Cold 4/6800 bytes and blind 10/20 are shown separately; the speedup of the cache does not become a growth of accuracy. These historical numbers were not re-measured here.
<!-- POSTQ011-2026-11-04:END -->

**An addition to the product acceptance, not a repeat of the experiment — 3 November.** By [153§1](../../fixes-based-on-experiments/codex-153-p115-p127-transfer-boundaries-2026-11-03.md) the existing owner R28/R117-04 must check Output through the actual `DescribeOutput`: the producer merges null with empty before the new framing. A direct helper test Text=null is not enough. In 153 the concrete files, the ordinary Train/reuse, a positive control of the correct answer and the commands build/discovery/tests for the assigned repair are set; they were not launched here. The indicators of P115 remain the former ones: warm156→4 normalizations, allocations159344→28336; score/rank/target/confidence matched on 16 candidates. Cold4 normalizations/6800bytes separately; blind10/20 is not an A→B growth of accuracy. RESULT_RECORDED and the original PRIMARY are kept. Include 153 and contract 46 into the copyable order for this remainder; the historical comment of the test file about the prohibition of runs does not limit the assigned QA.

<a id="current-executor-task"></a>
## The current assignment after the reconciliation of P126–P128 — 3 November 2026

<!-- CODEX-POST128-CURRENT:START -->
**Owner: `P115`. State:** The saved 10/10 checks of the finalizer in the former Debug receipt refer to that build. P126/P128 show that the local finalizer and the external exit require a separate link.

**Checked path:** The own actual BM25 cache/corpus-state → the ordinary scoring → the mandatory finalizer → process exit → the external launcher.

**Positive control:** An honest cache with a full corpus/version and the assigned outcomes passes the same final function; the semantics of scoring coincides with the factor switched off.

**Distinguishing negative control:** One failed/missing mandatory outcome or a failure of the process with the rest of the set full must not end the shell with success. The control does not start with an already unusable package.

**Result, limit and expense:** Do not derive a new PASS from the former 10/10; the current native source/DLL is checked at the implementation. Return the measured status/counters, not planned ones. The fields cache validity, scientific gain and transfer acceptance are separate; do not repeat PRIMARY to check exit.

**The text for the executor — pass it in full:**

> Work by the assigned ID `P115`; keep the original passport and its pin. Read the valid AGENTS/CLAUDE and the applicable architectural, planning/plan-review, code-examination, test-integrity, QA/automation/debug, prompt-patch-authoring and human-communication skills; record what was actually read. Trace the path: The own actual BM25 cache/corpus-state → the ordinary scoring → the mandatory finalizer → process exit → the external launcher. First prove: An honest cache with a full corpus/version and the assigned outcomes passes the same final function; the semantics of scoring coincides with the factor switched off. Then with one targeted corruption: One failed/missing mandatory outcome or a failure of the process with the rest of the set full must not end the shell with success. The control does not start with an already unusable package. A mandatory field must have a named consumer, a refusal predicate and an influence on the general result/exit. Do not derive a new PASS from the former 10/10; the current native source/DLL is checked at the implementation. Return the measured status/counters, not planned ones. The fields cache validity, scientific gain and transfer acceptance are separate; do not repeat PRIMARY to check exit. SOURCE_IMPLEMENTED and a static reconciliation do not replace the native acceptance of the final source/DLL. The build, discovery, targeted tests and a justified edit of a wrong test are part of the already assigned repair by 45/46; in the absence of a runtime keep the exact error of the environment; do not invent a PASS. Do not call a saved reanalysis a new Train/Flow. STOP/NEXT of the user has priority.

Basis: [audit 145](../../fixes-based-on-experiments/codex-145-post128-transfer-and-experiment-audit-2026-11-03.md), [addressed repair 146](../../fixes-based-on-experiments/codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-05), [native contract 45](../45-learning-claim-and-native-acceptance-contract-2026-11-03.md), [QA46](../46-qa-execution-test-repair-and-fresh-results-2026-11-03.md). The historical blocks below keep their data, gold, factor, doses and commands. The new block refines the reading and the acceptance, does not launch PRIMARY and does not confirm anew all the old results.
<!-- CODEX-POST128-CURRENT:END -->

<!-- POST117-CARD -->
## The valid strengthening after P117 — Statistics, independence and full parity

Slice of 3 November 2026: [audit 138](../../fixes-based-on-experiments/codex-138-post117-transfer-and-experiment-audit-2026-11-03.md), [plan 139](../../fixes-based-on-experiments/codex-139-post117-addressed-repair-plan-2026-11-03.md), [mandatory contract 44](../codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md). Basis: F02–F06/F10; R117-01/02/04. This block clarifies the current acceptance; the old setups below keep their data, factor, gold and cap.

**The checked path and the positive evidence:** The saved 156→4 lexical calls and 2/4 exact are kept. All 4 exam questions were tokenizer TrainingAlias: this is a preprocessing exposure. The product snapshot is already written; the full speed of the application is not proven.

**Targeted corruption and the expected refusal:** The trusted revision separately; NaN average/tolerance, a ghost doc, a same-count changed text, another output of the same ID and a cut query panel must refuse. A corpus with U+001F/U+001E has an unambiguous identity.

**The limit of the conclusion:** 18+6=24 reads; IDF cedar=log(10/9), not 0. Correct the explanation by the saved evidence; do not train anew.

**Action of the executor:** do not repeat the recorded PRIMARY/alias; use the saved bytes for the repair of checker/report. For an ID not yet executed first compare the current Q row and the direct assignment. Pure controls do not require a model; any additional native/model calls must have their own explicitly assigned finite budget before the launch, without extending the old cap. Missing/unknown of a mandatory control changes the general verdict. The whole physical expense is counted, including diagnostic instances. SOURCE_IMPLEMENTED and NATIVE_UNRUN do not replace each other.
<!-- /POST117-CARD -->

<!-- POST113-CURRENT-2026-11-02:START -->
## After P113 — the cache corresponds to the actual corpus

The cache identity links the actual document bytes, the rule of normalization/splitting and the version from which the df/tf/document lengths were obtained. The hash is recomputed from the material before the use; one declared corpus hash is not enough. A positive frozen corpus and the corresponding statistics give the former rating. A negative changes a document at the old hash or one count at the former corpus: an independent recount must refuse even if the sizes of the vocabulary are the former ones.

Measure the real rebuild/lookup calls and separately the preparation/reader cost. Do not declare a fast total with a slower kernel a general speedup. The payload of the chosen result is kept. All controls work on the assigned saved materials; an additional Fit or benchmark for a desired speed is not added.

The basis: [the addressed plan 135](../../fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md). The slice `21007e25ec3f6f6634dd8733fc8631ae267e518c`, 2 November 2026. This block clarifies the named conditions; the historical results, own data, the single factor, the training budget and the queue are kept. Spoiling a copy of a receipt does not assign new training or an additional reading of the model. The lower dated instructions apply in their original area; the new requirements do not make the old unobserved fields measured.
<!-- POST113-CURRENT-2026-11-02:END -->

<!-- POSTMERGE-HARDENING-2026-11-02:START -->
## M03/M05 — the cache belongs to the actually trained version of the corpus

The assigned consumer is TransformerEmbeddingKnnLogicalUnit.ScoreCandidates. A recomputes the tokenized documents/avgLen/df, B uses an immutable statistics snapshot of the same corpus version; the encoder/rank/output map is common. The receipt links the statistics with the real corpus and the full available scores/order, not only with the winner or the number of documents. After the single common correction-fit status→cancelled both reader checks use the new version; an old snapshot with a claimed new version must be detected by the check of the lineage of the saved data without one more query. An unused field and an unknown score are not declared measured. 2 common fits×4=8 presentations and 18 queries are kept. A serialization of the cache, a fresh import and an additional fit for the sake of a readout are not assigned by this experiment.

Basis and the chosen repair: [plan 127](../../fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md). The original results and the learning doses are kept. The controls of the implementation do not add hidden Train/Read to the scientific passport; their cost and scope are given separately.
<!-- POSTMERGE-HARDENING-2026-11-02:END -->

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[120-executor-context-and-test-repair-contract](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed limit CACHE-LIFECYCLE:** WRONG: a cache hit on a frozen corpus proves invalidation, or the check of top-k/eligibility substitutes this factor. CORRECT: TransformerEmbeddingKnnLogicalUnit.Train → corpus-version statistics → ScoreCandidates/ComputeBm25LikeScore. On two common fits of 4 lessons each compare scores/ranking and the assigned status→cancelled read after the update; an old snapshot must not return the former target. A faulty invalidation must be visible to the existing A/B status queries; the former lawful answers are retained. 8presentations/18queries remain; count the resources in the actual ScoreCandidates with identical windows; do not add Train or cap fixtures.

**The original address from the passport:** `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`; reconcile the role of this file and the actually reached native/copy path by the card's own runner. Examples 120 do not add foreign fixtures/thresholds to its set.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
**The current agreement:** [40-effective-executor-context](../40-effective-executor-context-2026-11-02.md) binds the role, the scorer and the stage of the attempt; [120-post102-transfer-and-executor-audit](https://github.com/lubochka/llm_mvp_core/blob/d18b716e4a855f6dd94415104f48999876108a51/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-post102-transfer-and-executor-audit-2026-11-02.md) is a separate source, not this contract 120 and not a permission to repeat the recorded PRIMARY. This address paragraph replaces the former common example only in its own factor; the data/doses/commands below are kept.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- POST107-CODEX-AUDIT-2026-11-02:START -->
## The valid clarification POST107 — An equal number of documents does not mean fresh corpus statistics

**Check `POST107-P115`. WRONG:** after the correction status→cancelled keep the corpus count4 and consider the former cache admissible. **CORRECT:** `TransformerEmbeddingKnnLogicalUnit.Train → ScoreCandidates/ComputeBm25LikeScore` uses the statistics of the same actually accepted corpus version. The hash/tokenized content of the corpus, the document count, avgLen, df, cache key/version, the actual score of each candidate, the rank and the chosen target are needed. A comparison of only the winner ID does not reveal a substitution of the body of the same lesson.

**An honest and a corrupted control.** A recompute and B cached on the common trained corpus give consistent scores/ranking. After the single common correction-fit both status readings must use the new content. In the control copy of the cache receipt substitute the old df/content hash at the new version: the same checker of the dependency rejects the copy even if the count did not change. It does not receive the name «stale-cache». For the other lessons compare the saved targets of the same updated state; a restoration of S0 before the retention check is inadmissible.

**Limit and budget.** The price is measured in the actual ScoreCandidates under identical cold/warm conditions; a recompute moved into the setup remains an expense. 2 common fits×4=8 presentations and 18 queries are kept. The absence of a new native corpus-cache path limits the conclusion to the level of the component; it does not justify a superfluous fit or a launch now.

The basis and the common order of the check: [audit POST107](../../fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md) and [instruction 41](../codex-41-post107-executor-checks-2026-11-02.md). This top block refines only the named evidence and the future acceptance; the original text/results below are kept, the queue and the launch permission do not change.
<!-- POST107-CODEX-AUDIT-2026-11-02:END -->

<!-- POST102-AUDIT-2026-11-02:START -->
## The valid clarification after P102 — The cache is updated together with the trained memory

**Check `POST102-P115`. WRONG.** A cache hit on one frozen set proves the correctness after any Train; the score order may be replaced by an expected ranking.

**CORRECT.** The key and the invalidation belong to the real lifecycle of the learner. After each assigned change of the corpus the statistics correspond to the new accepted state; a copied cache benchmark is separate from the native consumer.

**Addressed acceptance.** Before/after the lesson check the real scores and the ranking of the ordinary retrieval, then a repeated read with the same state. A control of a missed invalidation must become red. Compare the cost by identical warm/cold windows; do not hide the recomputation in the setup and do not increase Train for the sake of the resource.

Apply [the single context 40](../40-effective-executor-context-2026-11-02.md) and [the addressed plan 121](../../fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md): the current roles of the skills, one working evaluator, the ordinary consumer and the reaction to a test/report failure. This limits the conclusion and strengthens the acceptance; the original factor, dose, fixed panel and order are kept. A correction of the saved evidence is not a new PRIMARY, and the presence of this block does not allow a launch. The historical instructions below apply only in their original area; at a contradiction of the budget/factor an addressed decision is required before the execution.
<!-- POST102-AUDIT-2026-11-02:END -->


<!-- POST88-AUDIT-2026-11-01:START -->
## Clarification after experiment 88 — The identity of the cache follows the actual corpus

**Ground and the error that must not be repeated.** A constant name of the tokenizer does not determine the tokenization, and the former statistics may persist after a change of its owner.

**The checked requirement.** The key of the statistics links the corpus digest, the tokenizer payload identity, the preprocessing version and the snapshot revision. Check the actual scores/ranks on one pool. A target-only correction with the former tokens must honestly show an unchanged df; a change of corpus/tokenizer is checked on a pure fixture if it is not part of the assigned fit.

**The limit of the conclusion and of the execution.** New timestamps do not serve as identity. The resource price refers to the implemented ScoreCandidates, not to a copy of an earlier algorithm.

This addition has priority only in the named area. It does not increase the training budget, does not change PRIMARY/NEXT and does not assign a repeat of the completed experiment. The common accounting of all calls, the signature of the evaluated project instances and the correcting receipts: [contract 39, §11](../39-transfer-evidence-contract-2026-10-30.md#11-addition-after-p88--the-actual-budget-the-input-and-the-sensitivity). Evidence and the exact remainder: [113](../../fixes-based-on-experiments/113-post88-transfer-and-experiment-audit-2026-11-01.md), [114](../../fixes-based-on-experiments/114-post88-addressed-repair-plan-2026-11-01.md).
<!-- POST88-AUDIT-2026-11-01:END -->


<!-- AUDIT-2026-11-01:START -->
## Addition of the audit of 01.11.2026 — the validity of the cache is checked by the really changed data

**Addressed check `P115-CACHE`.** A false confirmation: after the correction the output changed, and this is declared a proof of the update of the BM25 df/avgLen, although the documents did not change.

- For both common fits keep the corpus/tokenizer/preprocessing identity, the actual tokenized documents, df, avgLen and the snapshot version. A/B must rank the same record IDs with identical scores; measure allocation/time inside the reached ScoreCandidates.
- After status→cancelled check the actual writer publication and the new answer. If the correction changes only the target and the statistical inputs are the former ones, mark the absence of an invalidation contrast; do not invent a new df and do not add a third fit for the sake of a gain.

**The limit of the conclusion.** Caching an unchanged corpus and the correctness of invalidation are different statements. Read-only queries do not change the snapshot, and a failed replacement must not publish a mixture of old outputs and a new version.

The clarification of the acceptance does not increase the budget and does not assign a new launch. Basis: [the audit of transfers and experiments of 01.11.2026](../../fixes-based-on-experiments/107-transfer-and-experiment-audit-2026-11-01.md).
<!-- AUDIT-2026-11-01:END -->

<!-- BEGIN primary-experiment-2026-10-27 -->
## The historical executed recipe P115-PRIMARY-01

**Current status: RESULT_RECORDED; the host and the saved report exist.** [Report of PRIMARY](../../../../../experiments-v2/RP01-MICRO/P11501/results/attempt-0001/report.md). The historical recipe of 27 October 2026 is kept below, snapshot `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`; it does not assign a repeat and does not confirm the acceptance of the present repair. The current stage is only a targeted reconciliation of the saved corpus/cache by the top block of this card. An honest corpus/statistics snapshot keeps scores/rank; a changed document at the old hash or a wrong count does not pass an independent recount. PRIMARY is recorded; do not assign a new fit/benchmark. This status repair is not an independent scientific attestation of P115; the missing fields and an unassigned runtime remain HOLD.

- **Hypothesis / limit of the conclusion:** P115.1: the statistics of the trained corpus once.
- **The source code and the consumer:** 18.CapabilityTraining/LlmIngredientLogicalUnits.cs — TransformerEmbeddingKnnLogicalUnit.Train/ScoreCandidates/ComputeBm25LikeScore.
- **TRAIN, EXAM, gold:** DOC-FACT. The exact common rows: [sets 35](../35-P-fixture-packs.md); the local clarifications below have priority. TEST is not passed to the learner.
- **Model, tokenizer, S0:** One frozen LlmModel V320/C128/H32/L1/Q4/KV2/FF64; one original initialization is shared by both arms; a seed constructor is not assumed. BPE320 only on TRAIN. The native TransformerEmbeddingKnnLogicalUnit: HNSW m8/efConstruction32/efSearch16. Gradient updates0; the training is a writing of examples into the memory. The P69 QA consumer separately: KnnLogicalUnit64d,k1.

### The assigned comparison

Train the native TransformerEmbeddingKnnLogicalUnit on 4 DOC-FACT lessons. A recomputes the tokenized documents/avgLen/df for each candidate. B computes one immutable statistics snapshot per corpus version. The Encoder/rank/output map is unchanged. For the correction create one common updated corpus (status→cancelled), one new native fit4 and read again with two readers.

**Budget:** 2 common fits×4=8 presentations; 4 cold+4 S0+4 A+4 B=16 queries; 1 status query each after the common update in A/B=2, total18.

**Controls and criteria:** Cache invalidation follows the writer version. Do not read the old target after the correction. Measure the allocations in the actual ScoreCandidates, not in an empty surrogate loop. Record the correct TRAIN controls, the independent EXAM, refusals, gained/lost and resources separately. Any measured improvement of a useful indicator is a success on this indicator and domain, with the deteriorations next to it. 0→0 without an acquired skill is not a training result. With retention the assertion is performed directly after the intervention, before any restoration.

### Files, launch and completion

H: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501`. Experiment.csproj, Program.cs and Run-Experiment.ps1 already exist. This is the H of the historical PRIMARY, not a new host of the repair; do not create it anew and do not launch it to check the card.

R: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501/results/attempt-0001`. Keep the state, the raw before/after, metrics.json and the Russian report.md. First read an already existing attempt; do not overwrite it and do not launch a repeat on the mere fact of the existence of a new card.

```powershell
pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501/Run-Experiment.ps1"
```

The command above is kept as the historical entry of the executed PRIMARY; it is not a command of the current repair. It was not launched in this documentary work.

**Prompt to the executor of the current stage:** POST117: read contract 44 (C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md) and the top addressed block of this card. The trusted revision separately; NaN average/tolerance, a ghost doc, a same-count changed text, another output of the same ID and a cut query panel must refuse. A corpus with U+001F/U+001E has an unambiguous identity. 18+6=24 reads; IDF cedar=log(10/9), not 0. Correct the explanation by the saved evidence; do not train anew. Count all physical attempts; missing/unknown of a mandatory check changes the result. Do not repeat the recorded PRIMARY/alias; do not extend gold and cap. Read in full C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P115-bm25-statistics-cache.md; a fresh full reading of local/canonical AGENTS, CLAUDE and the 12 main skills: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1), roles: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2), applicability and repair of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. P115-PRIMARY-01: RESULT_RECORDED, do not repeat. The current stage is only a targeted reconciliation of the saved corpus/cache by the top block of this card. An honest corpus/statistics snapshot keeps scores/rank; a changed document at the old hash or a wrong count does not pass an independent recount. PRIMARY is recorded; do not assign a new fit/benchmark. This status repair is not an independent scientific attestation of P115; the missing fields and an unassigned runtime remain HOLD. Owners of the repair: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md; read the named plans 130–133/127 by the links of the full card. Only the stage directly assigned by the user; with a documentary order runtime is forbidden. The model of the session by default, without override. The old H/R, data, factor and training dose are historical evidence, not a command of the repair. Unknown entry/mode/output/budget are returned to the author as an exact HOLD; PRIMARY does not replace them. With a separately permitted launch find launch/wait by C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md and wait for the terminal of the original handle without relaunch/polling; yield is not equal to exit. At STOP stop; at NEXT immediately go to the stage named by the user without continuing the previous one; there is no automatic next ID. Keep the original raw, on a failure input/expected/actual/reason and the source identity; distinguish an error of the fixture, an outdated expectation, a regression and infrastructure; do not change gold/threshold/Skip for the sake of PASS. Any measured improvement of a useful indicator is a success of exactly the indicator/domain; a growth of accuracy is not obligatory; the deteriorations next to it. A pure repair PASS is not a new improvement of training. The report is in Russian by the assigned path; do not replace native UNRUN/NOT_OBSERVED by a pure PASS. This card does not permit product/tests/Git/push.
<!-- END primary-experiment-2026-10-27 -->

<!-- BEGIN mandatory-learning-and-recovery-2026-10-21 -->
## Mandatory rules for a card and any of its prompts

**Finding the tool and waiting for its own operation is the duty of the executor.** Before issuing a command read [contract 31](../31-tool-discovery-and-wait.md) and the real skills/references indicated there; in the catalogue of the current environment find the launch and wait/resume/status, read their schema and keep the provider, handle, start time, H/R and deadline. Do not invent a Kiro API by a Codex example, do not ask the user to choose a tool or to run a command instead of the executor.

**Waiting is not equal to useless polling.** One issue of the entry; then the regular bounded wait/resume of the same session/cell/process ID until a terminal exit or the original experiment deadline. A normal wait may be repeated at silent/running. Two fast non-blocking reads without progress require switching to wait; if it is broken/the answers contradict each other, an independent reading of H/R/claim/exit and of its own PID+start. Do not enter Start-Sleep into a busy terminal. The limit of one wait ≤60 s is not the limit of the experiment; a yield/RPC timeout does not prove an exit/kill/zero spending. After the diagnostics a live process continues to be waited for. The absence of a log does not prove that there was no launch. Do not issue the entry again "synchronously for 25 minutes", do not pick results-NN, do not delete claim/partial, do not shorten TRAIN/steps to two minutes for the sake of the tool. At UNKNOWN keep the unknown spending and analyse the existing launch. Luba's STOP/NEXT take effect immediately.

**Do not end a turn on waiting and do not invent work.** ISSUED/WAITING → a regular blocking/event wait of the original handle → terminal/exit → reading of the assigned raw → report. A final "I am waiting for a notification / I will report later" before the result is forbidden; a promise of auto-notification does not prove a resumption. Do not create a background waiter/monitor/watchdog, polling loops, progress events every N steps, summary scripts, manifests or other work "while we wait"; do not launch agents or the next card. Ordinary waiting does not require filling the pause with work. Observe the provider no-poll/no-sleep. Check the real wait/continuation in the catalogue before launch; if it is absent, prove a concrete blocker, keep the handle and INCOMPLETE, without an invented API or relaunch. STOP/NEXT from Luba are immediate. The full order and the exceptions: [contract 31](../31-tool-discovery-and-wait.md).

**Without actual training the task is not done.** For each new experimental program, including diagnostic/reader/restore, an assigned real training section is mandatory: the original file/method, learner→changed state→ordinary consumer, the exact TRAIN/EXAM, before/after and a finite budget. A saved trained S0 is a start, but does not replace this section. For retention/restore the skill is checked before the intervention; for acquisition a cold start with the acquisition of behaviour is admissible. Zero updates are admissible for a separate control arm or a reader after a common Train, but not for the whole new program. Unit/BPE really train memory/rules; neural updates=0 for them does not mean an absence of native Train. Updates, loss, hash and a random correct token by themselves do not prove a skill; 0→0 is not a training result, partial tokens are not declared a whole answer. Keep the historical training-less receipt; its repeat gets a separate assigned recipe by the original and a new output, and is not counted as a completed new experiment. Do not repeat an already performed training section of this same attempt for the sake of a counter after a failure of the report; continue its saved stages. A separate unit check of a ready receipt is not a new training experiment. The full coverage of the cards and the addressed recipes: [37](../37-full-catalogue-learning-coverage.md).

**0 → 0, an absence of training or an incomplete A/B is not a completion of the experiment.** Record execution_status, learning_validity and hypothesis_status separately; at invalidity the training goal is OPEN. Keep the raw evidence and continue the allowed fix of the setup, and not only write "invalid" and report a success. Do not look for another checkpoint/model/host, do not change the seed/factor, do not increase the steps until PASS: the exact corrected recipe is assigned by the author of the card before a new attempt. Do not delete old experiments. A late saving error does not zero the updates that took place; an unknown number is null, an unexecuted arm is "not measured".

Any useful measured improvement in **a valid training comparison** is a success of its metric/domain; a growth of accuracy is not required, regressions are recorded next to it. A diagnostics of an invalid setup does not close the training goal. The default model of the executor without an override; the exact H/R/entry are below. The report is a Russian R/report.md. The current editing of documents does not allow a runtime. Luba's direct STOP/NEXT take effect immediately even while the goal is open.

The full final order of diagnostics and the criteria: [contract 30](../30-failure-recovery-and-learning-validity.md). At a conflict with the old text below, this block acts.
**The data composition limits the conclusion.** Before the launch the author sets the exact TRAIN/EXAM/CONTROL, the coverage of classes, the roles of negative examples, the families/overlaps and a concrete control of the constant answer. A one-class TRAIN and a gain on its only label do not prove the distinction of routes; updates/confidence do not replace this control. Different experiments do not establish the cause of a regression of the data composition. Measure any outcome, do not prescribe a deterioration; the executor does not change the set and the budget by itself. The full mandatory rule: [data composition and the admissible conclusion](../32-training-set-and-inference-contract.md).

**A kept training result is used without a repeated choice.** In an already allowed phase of execution suitable kept weights/a trained state have priority: restore them and continue the assigned experiment, without asking "A: use the result or B: train anew". A late error of a check, of a serialization or of a report by itself is not a ground to repeat Train. First read the actual receipts and establish whether the recovery/arms are not already performed; do not reissue the work that took place. Check only the compatibility and the training qualification necessary for the next step, using the available data; obtain the missing readings only by an explicitly limited recovery recipe, without optimizer updates and without a pretended restoration of the missing moments/RNG. If the fitness is proven, choose reuse automatically. If the necessary state is objectively absent, name the concrete technical gap; do not propose a repeated training "for purity", do not ask the user to remove a guard and do not pass off the size of a file/a drop of loss as a proof of a learned skill. The current document phase does not allow launches.

**The implementation does not cancel the contract.** "The code does not read RNG/optimizer/the check" means a deviation, not a permission to ignore it. Before the next model call correct the implementation in the already allowed scope or apply only the compatible restoration mode explicitly assigned in the card; do not invent an exception, do not ask to remove the guard and do not carry the weights-only DPO exception over to SFT continuation.

<!-- END mandatory-learning-and-recovery-2026-10-21 -->

**A mandatory refinement of the launch and the conclusions (new journal of 20.10).** First write/close the script and the inputs fully, then one sequential launch; do not launch at the same time as writing. Before build/Train check the existing result and an early protection against a repeat. A late FileMode.CreateNew after training protects the file, not the budget. With a timeout/unknown outcome observe the same process/session ID; a new copy, a deletion of partial/raw/claim or a third folder are forbidden. An existing JSON and an empty log do not prove a successful exit or a single launch. Equal first losses do not prove the identity of states; 4 steps/full-sequence/frozen head stay separate hypotheses. This rule enters each prompt below; the current documentary session does not launch runtime. [Details](../00-execution-policy-2026-10-20.md).

**Addition on the new conflicts (20.10).** This is the original family of hypotheses, not a separate runtime work order. Before the hand-over to the executor, the author of the concrete recipe assigns an observable positive training signal; identical 0→0, recorded weights or a saving do not prove mastering of the task. In an isolated experiment throw/try-catch/void and a minimal host are admissible, without remaking into product OperationResult/comments on each line. The session model by default is kept. On an ordinary completion of a successful assigned experiment, a Russian report and one short record of the candidate in [required-changes.md](../../required-changes.md) are mandatory; a separate order for registration, product tests/CI/Git or manual checksums are not needed. An immediate transition/stop has priority. Fixed-order time/CPU/process peak are observations without established causality. Details: [the valid rule](../00-execution-policy-2026-10-20.md); these restrictions are mandatory for each prompt below.

**Resolution of conflicts from the last audit (20.10).** The old ban on copies in `81-validation-program.md` does not apply: only the assigned A/B copy is used; product/tests/CI do not change. The restriction "do not change protected" in the helper's report related to its own order and does not cancel Luba's direct order to correct the cards. `NOT_RUN` means the absence of a result of this version, not a ban; a late card does not change the protocol of an already saved experiment and does not assign a repeat. Any useful measured improvement is a success by metric/domain, without the threshold 5% and the requirement of a growth of accuracy; incomparable costs are not attributed to the factor. Linked preparation, restore and reading of the learned state are admissible with an exact source→state→consumer; an unrelated scorer example does not assign an experiment. Instead of the missing 84 link: [the register of sources](../01-full-source-registry.md) and [the coverage map](../2026-10-19-small-learning-probes/06-findings-map.md); the next work is set by [the index](00-execution-index.md). The assigned data, domain, host and commands must not be replaced by an independent search for another experiment.

**Place in the catalogue:** a reference card. The order of the small launches and the exact recipes are in [the single index](00-execution-index.md); the number P is not the number of a launch.

## Immediate completion on Luba's instruction

**Mandatory for each subcase and each prompt to the executor of this card.** Luba's direct current instruction has priority over the requirements below to complete the report, the review or the whole cycle.

- **"Finish this experiment and go to the next one" means an immediate transition to the already assigned next task in the permitted phase.** It is forbidden first to finish writing the past report, register, passport or commands; to compute hashes; to check Git, the publication, skills or results; to perform one more review, a repeated launch or "the last useful check". It is forbidden to declare completion four times and continue the former work.
- If the next task is already named, do not choose another one and do not traverse the catalogue in search of a more ready one. If "next" is said or an ordinal number is named, take it from the single index `cards/00-execution-index.md`; do not look for N-KU-02 by analogy with N-KU-01 and do not ask a question about the choice. After the end of the assigned queue, report this briefly without resuming the past experiment. An assignment to edit cards or to describe an experiment does not by itself permit launching training.
- **"Stop everything" means stopping the work completely.** For one's own still running process only the necessary stopping action is admissible. Do not substitute a stop of the whole program for a transition command; do not substitute the next launch for a full stop command.
- Leave unfinished files and already written data as they are. Their presence does not permit continuing against the instruction. Do not delete raw/receipts and do not arrange a closing check; a short status is given only on already known facts, without new tools.
- The executor of an experiment does not take on the correction of cards: this is a separate assignment of the documentation session. Stopping one executor does not cancel a separate assignment of another session unless Luba stopped it too.

## How to execute this experiment: resolving conflicts of instructions

## The ready format of the report and the skills: without searching for a sample

**When the formatting is finished.** One Russian report.md by this frame is enough: up to 350 words of explanations plus a table of the actual metrics/answers and links to raw. At an ordinary completion of a useful measured experiment it is mandatory to add or refine one entry of up to 120 words in ../../required-changes.md with a link to the report; a separate assignment is not required. Do not perform the formatting after a command to immediately move on or stop. Read what was written once, fix only a factual error, a broken link or the encoding. Do not do cycles of stylistic improvement, Mermaid/SVG/render, Git research or a new check of the algorithm. Do not compute and do not reconcile a hash for the sake of the report. Leave the already existing technical receipts as they are; after an edit of the text the phrase «уточнён отчёт, данные и опыт не менялись» (the report was refined, the data and the experiment did not change) is enough. Do not delete old raw or receipts for the sake of simplifying the report. Record the state «независимый review не выполнен» (an independent review was not performed) honestly; it does not require looking for another model or keeping the formatting open. After these files the formatting task is completed; the next work is only the already assigned next experiment, without a new search for a format.

**The language is Russian. The format is ordinary Markdown.** The final file is `report.md` in the exact results directory of the chosen subcase named in this card; the original JSON/logs remain next to it. Do not look for other reports, a new register or a template. Before each new audit/task freshly and fully read the governance and the whole main/role stack of contract 120 from the entry block of this card; the old five skills are not a full list. Inside the same task the report/readback/wait do not require repeating the already performed full reading. Historical commands of the skills do not extend the current phase, model, data or budget.

Copy the following skeleton and fill it only with actual data. Write empty measurements as "not measured", a failure as "stage not completed", not as 0.

```markdown
# <ID>: <what changed in training, in simple words>
Domain: <subject topic>. Executor: <actual model and mode>.
Reviewer: <actual model or "was not performed">.
execution_status: <NOT_STARTED / PARTIAL / COMPLETED / FAILED / OUTCOME_UNKNOWN>.
learning_validity: <VALID_FOR_NAMED_UNIT / INVALID_NO_TRAINING / INVALID_ZERO_TO_ZERO / INVALID_UNQUALIFIED_BEFORE / INVALID_INCOMPLETE_COMPARISON / NOT_EVALUATED / UNKNOWN>; unit and raw before/after: <exactly>.
hypothesis_status: <OPEN / SUPPORTED_FOR_NAMED_METRIC / NOT_SUPPORTED_IN_VALID_COMPARISON>; invalid always leaves OPEN.
Sources: <passport, raw, commands>; completed updates separately from a saving error, unknown counts=null, an arm left undone is not measured.

## What was changed
<One factor, the source file/method, where the lesson writes the skill and who reads it.
A is the original code, B is a concrete edit of the experimental copy only.>
## What it was checked on
<Exact TRAIN/EXAM or a link to the saved data; the initial state; real calls/presentations.
The planned and the actual budget separately; list the extra operations.>
## What came out
| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| <accuracy/errors/state> | | | | | |
<The cost of the real training transition: A = …, B = …, B−A = ….
Time, CPU, allocated bytes, retained heap, RSS/peak are separate rows.
Model layers, levels Unit/Flow and preparation effort: values or not measured.
For a short panel give each actual answer and gold.>
## The gains and the deteriorations
<Any useful measured improvement is a success on this axis and domain;
an accuracy growth is not mandatory. All deteriorations next to it. An expectation is not a result.>
## The limit of the conclusion and the candidate of a change
<What the measurement proves and what it did not measure. Do not explain noise/JIT without a control.
The exact source method and the proposed diff for Luba's decision; the main code
is not changed automatically. No new launches for the sake of writing the report.>
```

**Good:** "For the same training transition A=12 MB, B=9 MB were allocated; the answers are identical. The gain in allocations is 3 MB. The peak of the process grew by 1 MB. One launch; the cause of the wall-time difference is not established". The numbers here are only a sample of the form, not a result.
**Terms and the limit of editing.** First a simple Russian name, then the exact ID/API in brackets; the status in words, the machine code next to it in backticks. Do not build Mermaid, a simulation of branches or a repeated computation of the algorithm for the sake of the report. Use the already recorded answers and counters. "Did not propose an extra cycle" does not mean "all the advice is correct"; "costs are not measured/noisy" does not mean "without additional costs". A push check, a traversal of the history and a restart of the model are not part of writing the report.
**Bad:** "All tests are green, training is fixed"; "accuracy did not grow, so the memory saving does not count"; "the memory became 9 MB" without stating what was measured.


**A relaxation for experimental code is Luba's direct refinement.** A small experimental host may use `throw`, `try/catch`, `void`, simple DTOs and its own log format. Do not rework the API of the copied algorithm for the sake of the product `OperationResult`, mandatory comments, the full code-slice workflow or the publication requirements. For an error it is enough to keep its text, the stage, the actual counters and a non-zero exit code; do not turn a failure into zero accuracy and do not swallow it. This relaxation refers to the shell of the experiment; it does not permit changing the data, the factor, the budget or the studied algorithm between A/B. The full product requirements apply later if Luba assigns the transfer of the result.

**Luba's direct refinement, 20.10.2026:** first check the change on an experimental copy of the same code and pass the results to the user; the transfer into the main code happens only by her separate decision. An assignment to design means an edit of the card; a direct assignment to launch means the execution of the experiment in the order below.

1. Execute the assigned subcase and subject topic by the concrete passport below. The lessons, EXAM, the initial state, one factor, the budget, the exact paths, dependencies and commands are set by the author of the card; the executor only materializes the given data and recipe. The executor is not assigned to choose another host, look for inputs, invent a correction or resolve a conflict of rules. There is no general `PENDING` and no repeated personal permission for each ID/SHA. If the available technical recipe is not filled in yet, this is `PREPARABLE`, an addressed shortcoming of the author of the card, not a ban on training and not a question for a new permission from Luba.

**After the completion of the two arms.** A continuation from a saved snapshot does not permit operations the user did not assign: additional warmup, equivalence, cosine, B→A or reviewer rerun. Record the already performed extra calls separately and do not perform the remaining unauthorized additions. Do not traverse the worktree, do not explore `.claire`/`.clone`, do not repair someone else's terminals, skills or agent memory for the sake of the hygiene of the experiment. An editorial edit of report.md does not require a new A/B or a hash computation: keep the old receipts, add one phrase "the text was refined, the data and the experiment did not change". Do not create new tables of checksums for the sake of the report. For the reviewer use the default model available in the session; another worker means an independent check, a self-check does not. Do not link the saving of results with a permission for commit/push or a transfer into the product.
2. This P card keeps the original variants, but does not assign a project, domain or launch by the template <ID>. The only source of the assignment is the concrete row of [the index](00-execution-index.md) and its executor card: the full path of the A/B copy, the host, the inputs, the Student, the commands and the output are assigned there. Do not look for and do not choose another project. If there is no such recipe yet for the requested subcase, this is documentary work of the author of the card, not an order to the executor to invent a host; in the permitted program move to the assigned «Next». The executor's model is the model of its session by default without override; do not confuse it with the trained Student.
3. A is the original implementation, B is its copy with one change. Keep the original commit, paths/methods, the hash of the copied files and the A/B diff. Common dependencies and initial states are identical; the actual learner is executed in the experimental project. Do not replace its computation with an expected answer or a manual imitation. The links below to the original are the origin of the code and the future address of the transfer, not a permission to edit production.
4. Perform identical lessons and control tasks before/after in A and B. For a section dependent on training a common saved trained state is admissible. Build only the exact host from the passport, then call its DLL by the command given there; do not load the assembly through PowerShell reflection and do not launch the common dispatcher. Do not add warmup, repeats, a check of the facade or new lessons beyond the counters of the card. For a very short measurement state the noise/limit of resolution rather than introducing 20+200 runs. An A/B difference does not permit an additional order B→A, a new diagnostic directory or a repeat by the reviewer. Keep the observed difference; without a separate control do not declare JIT, the launch order or "noise" a proven cause. Keep the operations already performed beyond the budget and list them separately; do not include them silently in the main result. Do not repair product tests, do not launch the full CI, the old Main500 or another S-slice for the sake of this experiment.
5. Record the real answers, training, time, memory, effort, model layers and levels Unit/Flow; mark the unmeasured explicitly. Any useful measured improvement is a success on the indicator and domain, without a mandatory accuracy growth; state the deteriorations next to it. Report and raw outputs: `C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/<дата>/<ID>/` (`<дата>` is the date). Show Luba the result and the exact candidate for the transfer. Even a successful experiment does not permit changing the main code, its tests, doing commit/push or deploying the full chain of introduction.

**Which old instructions do not apply here.** `AGENTS.md`/`CLAUDE.md`, the sections `GOLDEN RULE`, `EXECUTION_INTEGRITY_PUBLICATION_GATE` and `G-route/G-loop`, describe the product cycle; they do not turn this experiment into an introduction, a mandatory push or an endless next slice. `.kiro/skills/xiigen-code-slice/SKILL.md` sends to `.kiro/xiigen-slices/00-START.md` and someone else's active brief: do not use this transition for this card. The requirements below to change the original, to forbid an exact experimental copy or to wait for a personal admission of each version are replaced by this direct refinement of the user. Do not edit AGENTS, CLAUDE, skills and steering within the card.

**Skills and roles.** Before a new assignment read freshly and fully the main stack of [contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md#1-a-fresh-full-reading-before-a-new-audit-or-task) and the additional skills of the role from [40](../40-effective-executor-context-2026-11-02.md); the section "The ready format of the report and the skills" sets the format, and not a shortened list of reading. The executor and the sequential independent reviewer use the default model of their current session, without a model/reasoning override and without searching for Astra. This is a direct clarification by Luba of 20.10.2026. Record the actual name of the model; if the platform does not report it — "not disclosed by the platform", without a guess. No more than one active worker, without nested agents. The model of the executor is not the trainable Student/Unit. The reviewer reads the sources, the diff and the saved raw/receipts. Independence means a separate reviewer, not another model; call a self-check just that. No repeated Train/Predict or warm-ups for the sake of the review. After compaction restore the passport, the stage and the actual counts; the summary is not a new assignment.

**The parallel session improving the cards.** By Luba's direct division of the work, another session reads the reasoning of the executor and edits only the cards: it does not change the code, data, weights or runtime and does not launch experiments. Therefore its documentation edits and a new HEAD with such edits do not create a conflict for launching a ready experiment. The executor works by the fixed passport; the documentation session does not require a stop, a repeated personal admission or a new traversal of AGENTS/skills. A real overlap is possible only with actual work on the same executable files or state; it must not be assumed from one Markdown edit.

**Keeping experiments is Luba's direct rule.** New experimental files and results may be added; old experiments, sources, results and build directories `bin/obj` must not be deleted, moved or overwritten. General cleanup instructions do not permit this. A match of the path with an already started experiment does not permit recreating it: continue its fixed version, if exactly it is assigned, keeping the results already obtained. A new edition of the card does not mean a second launch or an automatic migration of the current experiment. In the documentation session only the cards may be changed.

**A version without endless rereading.** Read the actual bytes of the chosen card, the sources and the applied skills once and record their hashes in the passport. A change of HEAD because of someone else's documents does not require a repeated traversal of all AGENTS/skills and does not change the already fixed conditions of the experiment. If the used mechanism itself or its inputs changed before the launch, compare exactly this change and fix the agreed version. Do not count the hash of old bytes as the hash of the current file. Do not roll back someone else's edits; do not overwrite results.

**A mandatory addition to each prompt of the executor in this card:** "Work on an exact experimental copy of the original mechanism in the order above. Do not change the main code and the product tests; after the measurements pass the results and the proposed transfer to Luba. Do not launch the product cycle and do not reassign models on your own".


## Original variants for the author — not an executor passport

This is a historical card of variants, **not a ready executor passport**. The requested executor and reviewer: **the model of the current session by default**, sequentially, not more than one active worker; the actual assignment is recorded at the execution. A separate personal approval of each card was cancelled by the user's instruction of 20.10.2026. Student/Unit is not equal to the executor's model: the exact name, configuration and initial state are assigned by the author of the concrete recipe for one subcase and subject profile. The executor does not choose the Student from the reference.

**The original assignment and restrictions, verbatim (originally in Russian):**

«Ok, please review the latest updates of the helpers and build experiments from them, as simple and small as possible, for each domain. The task is to speed up the checking process and to narrow the learning mechanism down to very simple small examples, so as to check that the indicators improve quite quickly. The reporting must be in human language, but must show exactly which part of the learning mechanism we change and how we will test.»

«Were the experiments not built by the formula: what was — a run over a small set, a change as the experiment, a measurement of how it became with the same set?»

«well, if so, then I do not have much choice: you must put the original prompt, the skills, the initial data, the model name and the expected result into the body of the experiment, and I will have to check you before the work starts.»

«One must not substitute the user's task - measure changes in the training process - if what is measured takes no part in the training process at all - it is not a valid experiment! It is not valid to spend tokens on it! Especially when the user forbade it!»

The user's criterion: any actually measured useful gain in the process of real training is a success on the indicator and domain; a growth of accuracy is not required. All other changes and losses next to it. A separate serving/report/cold control does not become a training experiment because of formal lessons. For a change of the training itself, both arms really learn and A0/A1/B0/B1 are recorded. For the restoration or the use of its result, a common provably trained state and a comparison of the dependent section before/after one edit are admissible; the code of this link and the way of correction are mandatory. The existing acquisition/no-update controls are not renamed into new training.

**Data and the expected result:** the concrete original rows, TRAIN/EXAM and gold are below in the chosen `Dxx — check profile` and `Pxx.n — independent comparison`. They do not automatically form one common launch. Before handing over the executor card, the author fixes in its body one Pxx.n, one Dxx, the exact lessons/exam/prompt/rubric, the native writer/update/reader, the admissible files, the budget and the expected distinguishing observations. If the data in the profile are described only by a condition, this is **NEEDS_INPUT**, not a permission for the executor to invent them during the experiment.

**Unfilled fields:** `selected_subcase`, `selected_domain_profile`, the exact initial data/state/model/config/tokenizer/reference/optimizer/RNG bytes and the applicable SHA256, the actual native caller/command, one permitted mutation, output/RunId, the final counts/cost bound and a link to the valid order of the user. For the Unit path the neural fields are explicitly N/A with a reason, not invented weights. The common source below does not fill these fields automatically. As long as the author has not assigned a subcase and a full recipe, this is a reference of variants. The author closes the listed original fields before the hand-over of the assignment; the executor records only the actual observations of the assigned execution. A concrete unavailable dependency is recorded exactly, without searching for another experiment. The phase is determined by the user's last order, not by the date of the card.

**Skills inside the body:** the following hashes and addressed requirements are reused from the checked passport 04/18; this is not a claim of a new full reading of eight files for each P card.

| Skill, SHA256 and range of the previously read text | Applied requirement |
|---|---|
| [architect-behavior-classifier-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/architect-behavior-classifier-SKILL.md), `ffc5a9419be4ab42b5c1e80a3680aebbfca002ffa5f4941cdd47c7b0a6a541e3`, 281–295 | «human clarity, readable architecture» — name the real learner and the boundary of the proof |
| [planning-session-startup-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/planning-session-startup-SKILL.md), `10a5232a6d8a6539ce7c27c0b4c53cc3558be03de9ac216f7d083bbd47b940ae`, 1615–1636 | «Who executes the work and what is in scope?» — the roles, the allowed files and the current phase are written before the launch |
| [plan-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/plan-review-SKILL.md), `1cd19e54daf995b47b2f9c7babcf710d0be5101060cf10b53e2636653ceac76e`, 2115–2143 | «exact source/prompt/file lookup presented as generalization» — do not pass off a lookup or a coincidence of a training input as a new answer of the Student |
| [generated-code-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/generated-code-review-SKILL.md), `1b32d8a121fad463cdde6532cb86baa52974b6560f8a20b545f163b65e992a52`, 762–786 | «review must first verify the work-order boundary» — a check of the source does not extend the assignment to an implementation |
| [output-readability-gate-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/output-readability-gate-SKILL.md), `493e15347e7e28ad7780ad4aee088271107c64b403deb396db256846bd660a2d`, 197–218 | "What was expected and what was actually checked" — the expected and the actual fields are separate |
| [human-readable-architecture-audit-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/human-readable-architecture-audit-SKILL.md), `a08e8f79995929fafa80f32c858329ffeb11a9080caa7b89b63fe50c4a5f6a7f`, 1–55 | «distinguish the learning subject (domain), the specific task and direction»: the learning subject is taken from the chosen D profile; the mechanism is stated separately |
| [human-communication-GLOSSARY.md](C:/Projects/llm_mvp_core/docs/skills/human-communication-GLOSSARY.md), `39c3e64aa78733f542be3db562c0845d8c6e47ebe11b32127baa4fd4ca49d4eb`, 5–22 | "A domain is the subject topic on which a unit is trained." — do not call an optimizer or a hash a subject domain |
| [prompt-patch-authoring-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/prompt-patch-authoring-SKILL.md), `e96526474e658664d1594dd3d72a7a0fa87c006c045eeb498774bb3c2d475409`, 1–95 | «A patch targets exactly one bottleneck per cycle.» — one chosen factor; a change of the whole pipeline does not localize the cause |

**The visible order before execution:** execute only the concrete subcase of the assigned row of [the single index](00-execution-index.md), with a recipe filled in advance by the author: subject, Student, initial state, data, host, command and budget. The executor's model is its current one by default without override. The executor does not choose another subcase and does not investigate how to fill the gaps; the author closes them before the hand-over of the assignment. Do not automatically launch the historical budgets and the whole set of subcases. In the absence of a proven training link the author refines source→state→consumer and does not assign a check entirely outside training. Do not invent additional lessons for a formal admission.

**The rule of success of each task (Luba, 19.10.2026):** any actually measured useful improvement is a success in this indicator and subject topic: speed of training/answer, CPU, RAM/VRAM, effort, number of lessons/updates, size of the state, layers of the model, Unit/Flow, accuracy and other useful quantities. A growth of accuracy is not mandatory. The other changes and deteriorations are shown next to it; a success in RAM and a deterioration of accuracy are possible at the same time. A local measured effect is recognized as a local success with limits, without a mandatory series of repeated launches. A comparison needs identical work and a comparable measurer. A correction of the meter is a success of reliability; a change of a label/units does not equal a physical speed-up. This is not an admission to publication and not a claim about another unmeasured capability. The passport keeps the conditions of the experiment; the permission for an already assigned program acts without a repeated personal approval of each version. Concrete missing inputs are stated separately.

**Participation in training is a mandatory boundary of a task:** before the execution, the real trainable recipient, the writing of the lesson/the changed state and the reading of this state in the course of training are named; the initial state, the lessons and the exam are comparable, except for one chosen factor. The real training of neural weights or of the trainable memory of a Unit is measured. Sections before and after the update are also admissible if training or the use of the learned state depends on them: loading, preparing pairs, restoring, outputting a result. For each, state the file/method of the original code, the dependency chain, what is broken and how to fix it. The absence of a new update in such an experiment does not exclude it by itself; extra lessons for the sake of a tick are not needed. OUT_OF_LEARNING_SCOPE refers only to checks that are not connected at all to training and its result.

18 October 2026. **READ_ONLY_RESEARCH; a design, not executed.**

## Mechanism and common control

**Recipient of the change:** TransformerEmbeddingKnnLogicalUnit.ScoreCandidates/ComputeBm25LikeScore; the Tokenize statistics of the corpus are computed for each candidate. Not a generic first-hit and not a standalone RP01 training.

**Mechanism:** the concrete A/B intervention is described by the independent subcases below. This field is separated from the subject topic of the training.

Both arms use one frozen corpus and independent states from the described start, one panel and one scorer. For one A/B exactly one subcase below is chosen. All other changes are forbidden by this comparison. A positive result on any axis is kept together with the tradeoffs; the numbers of the pilots of the old sources are not a quota of success.

## Independent comparisons

<a id="s-1"></a>
### P115.1 — Cached corpus statistics against a repeated scan

**Clarification of the training applicability by N59: OUT_OF_LEARNING_SCOPE for the independent variant below; allowed calls 0.** The described scan/cache/retrieval after a change of the corpus by itself does not establish a feedback into the training. The case of an actual native learned-index update requires a named writer and a separate single factor; do not declare a query-cache hit a training success.

**A:** a repeated corpus scan for averageLength/documentFrequency. **B:** an immutable snapshot tokenizedDocuments, docLengths, totalLength, df(term), built once on the same corpus version; the query scores use the same formulas/rounding/tie order. No changes of normalization or of the candidate pool. First score/rank/output parity, then the real native latency/allocations for N8/16/32/64 and an actual larger corpus with a permitted budget. Cold cache construction and warm query costs separately. Control: 1candidate; edge: a query term is absent, and an empty corpus.

<a id="s-2"></a>
### P115.2 — Corpus update invalidates cache

**Clarification of the training applicability by N59: OUT_OF_LEARNING_SCOPE for the independent variant below; allowed calls 0.** The described scan/cache/retrieval after a change of the corpus by itself does not establish a feedback into the training. The case of an actual native learned-index update requires a named writer and a separate single factor; do not declare a query-cache hit a training success.

**A:** the cache of the previous corpusVersion after adding one lesson. **B:** rebuild the snapshot for the new immutable corpusVersion before the first query; everything else is identical. A is only a diagnostic stale-cache control, not an approved production policy. The gold scorer is built by a direct scan of the new corpus. Control: adding an identical version does not rebuild; edge: a remove/update lesson requires a new content version, not only count/mtime. Show the build cost, consistency and the real rank changes; do not attribute them to an improvement of the semantic algorithm.

## Direct sources

- [20-NEW-FINDINGS-FUSION-MEMORY-GROWTH-2026-10-16.md:21](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/20-NEW-FINDINGS-FUSION-MEMORY-GROWTH-2026-10-16.md:21>) — N20.02 repeated corpus tokenization.
- [20-NEW-GAP-NONLOCAL-FUSION-AND-BM25-SCALING-2026-10-16.md:1](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/20-NEW-GAP-NONLOCAL-FUSION-AND-BM25-SCALING-2026-10-16.md:1>) — The same hybrid owner and scaling.

These are statements of the provided research, not a fresh code audit. All related contextual mentions are in [the register of the content](../04-source-claim-ledger.md); JSON/script are the provided fixtures/proxy, not our runs. [The original setup](../../83-check-catalog-and-prompts.md) does not replace these direct bases.

## The mandatory record M for each recipe

Each D recipe creates a separate **M(D, subcase)** before/after A and B: sec/update, tokens/s, time-to-quality or updates0/n/a + operation latency; subject accuracy and critical errors; RAM of the whole group/VRAM/index/checkpoint/parameters; **model layers total/trainable**, separately **Unit/Flow levels and executed depth** (unchanged/n/a with a reason). Count also the calls, retention/recovery, sample/manual effort per mechanism. Record the rule of benefit of a structure change in advance. Units, formulas, fictional examples and the full format: [03](../03-metrics-and-reporting.md).

<a id="d01"></a>
## D01 — check profile: C# documentation

**Topic of the training (domain):** Documentation.

**Task / language / direction:** Explanation of the behaviour of a C# method.

**Input/gold:** C# `s?.Length??0` and `s.Length`: HARD: the description corresponds to the null behaviour; the input AST/contract must really give this fact.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D01):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the own output. Control/edge: renaming the method without a change of behaviour is a negative control; the needed distinguishing inputs are listed in advance; an identical number of the result does not replace the correct reason.

<a id="d02"></a>
## D02 — check profile: C# structure and classification

**Topic of the training (domain):** Programming language.

**Task / language / direction:** C#: recognition of structure, roles and responsibilities.

**Input/gold:** A structural output must belong to the declared Roslyn schema/version; an UNKNOWN next-kind admits uncertainty.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D02):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: block-body and expression-body, an empty body, identical names in the opposite order; do not present a single-label success as the fulfilment of all responsibilities.

<a id="d03"></a>
## D03 — check profile: SQL

**Topic of the training (domain):** Programming language.

**Task / language / direction:** SQL: the meaning of the query, NULL and the composition of the result.

**Input/gold:** SQL LEFT JOIN/WHERE: the HARD constraint of preserving unmatched rows is taken from the task, not from the gold SQL text.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D03):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: a customer without an order, nullable paid, duplicate orders; the SQL dialect is fixed. A permutation of aliases without a change of meaning is a negative control.

<a id="d04"></a>
## D04 — check profile: EN→RU

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→RU.

**Input/gold:** Anna did not give Boris a book: negation/roles are HARD with an unambiguous source; style is SOFT.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D04):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: `may not` requires a given context; names with punctuation and an unknown name do not permit losing the negation.

<a id="d05"></a>
## D05 — check profile: RU→EN

**Topic of the training (domain):** Translation.

**Task / language / direction:** RU→EN.

**Input/gold:** «Она не пришла» (she did not come): the explicit source polarity is mandatory; an unknown referent gender does not introduce a global ban.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D05):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: «не обязан открывать» (is not obliged to open) versus «обязан не открывать» (is obliged not to open); number 12 against 21. A permutation of whitespace is a control without a new law.

<a id="d07"></a>
## D07 — check profile: Choice of intent and route

**Topic of the training (domain):** Orchestration.

**Task / language / direction:** The choice of the intent and the route of processing a request.

**Input/gold:** The task requires only analysis, the candidate launches deploy: task scope is HARD; both analysis routes may differ by SOFT cost.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D07):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: An empty request, a mixed code+translation task, a rare intent without train support; a permutation of irrelevant punctuation is a control.

<a id="d08"></a>
## D08 — check profile: The sequence of actions Unit/Flow

**Topic of the training (domain):** Orchestration.

**Task / language / direction:** The order of actions and the analysis of the result of the flow Unit/Flow.

**Input/gold:** Validate failed: Persist is forbidden by the task contract; the Retry/Stop choice may be SOFT at an identical safety.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D08):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: cancellation before/after completion, diamond dependency, empty output, two valid alternatives; a faulty dependency is not counted as an accelerated successful Flow.

<a id="d09"></a>
## D09 — check profile: Answers from sources

**Topic of the training (domain):** The subject topic of the source documents is not established; in the conditional example, facts about the status of the project Cedar.

**Task / language / direction:** An answer from the sources with a date and confirmation; GraphRAG is a possible mechanism, not a topic.

**Input/gold:** Cedar status at a certain date: an outdated source does not confirm the current date; a missing source context requires a refusal/a clarification.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D09):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: no seeds, stale seeds, two conflicting dated documents, a short useful item after a too long one; the absence of knowledge admits a refusal.

<a id="d10"></a>
## D10 — check profile: TypeScript/Angular, conditional

**Topic of the training (domain):** Programming language.

**Task / language / direction:** TypeScript/Angular: semantics of the operators and the life cycle, a conditional profile.

**Input/gold:** Angular subscribe requires a consistent lifecycle by the input component; a style preference is not HARD.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D10):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: null/undefined, late emission after destroy, identical identifier names in different scopes; the types and the framework version are fixed.

<a id="d11a"></a>
## D11a — check profile: HE→EN, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** HE→EN, a conditional profile.

**Input/gold:** «רון לא בא» → Ron did not come; no gender ban by a neighbouring unrelated word.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D11a):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: an unknown name, RTL punctuation, diacritics variants; gold is checked by a native speaker/a reliable source before the comparison.

<a id="d11b"></a>
## D11b — check profile: EN→HE, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→HE, a conditional profile.

**Input/gold:** Ron did not come → «רון לא בא»; the explicit not is mandatory.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D11b):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the gender/referent is given by the context; the absence of Cyrillic does not prove Hebrew. A Spanish answer is a negative control of the target language.

<a id="d12a"></a>
## D12a — check profile: ES→EN, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** ES→EN, a conditional profile.

**Input/gold:** Ana no vino → Ana did not come; no is the source polarity.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D12a):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: diacritics, an admissible null subject with a known referent, an unfamiliar name; a Russian input is not ES→EN.

<a id="d12b"></a>
## D12b — check profile: EN→ES, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→ES, a conditional profile.

**Input/gold:** Ana did not come → Ana no vino; the style may vary.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D12b):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: a Spanish against a Hebrew target with a common source signature; exact-match does not penalize the variants allowed in advance.

<a id="d13"></a>
## D13 — check profile: Figma→HTML/CSS, conditional

**Topic of the training (domain):** Interface development: structure and layout of elements.

**Task / language / direction:** Figma→HTML/CSS: structure and layout of elements, a conditional profile.

**Input/gold:** Layout contract column on mobile: an output row is incompatible; the naming of the CSS class is SOFT.

**Applicable subcases:** P115.1; P115.2.

**This mechanism:** CONDITIONAL actual TransformerEmbeddingKnnLogicalUnit consumer for these text lessons. The Corpus/cache policy is one and the same; the meaning of the answer must not change at parity. The saved latency/RAM or an increased availability within the budget is a benefit in its own right.

**M(D13):** score/rank/returned-output parity, timeout/fallback coverage, native latency/allocations and storage; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: a long localized caption, a narrow viewport, identical colours with a different hierarchy; a text judge does not prove the rendered geometry.

## Branches not included

D14, D06: The applicability of exactly this mechanism to these profiles is not established yet; the absence of a recipe is not a measured negative result. The same owner/schema is needed, not another component with a similar name.

<a id="промпт-текущего-этапа-и-сохранённые-свидетельства"></a>
## Historical text of the task and the evidence

The current text to hand over is at [the beginning of the card](#current-executor-task). The lower text is kept as history; its imperatives do not assign a new launch or a continuation of an already closed stage.

> **The mandatory part of the current prompt.** POST117: read contract 44 (C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md) and the top addressed block of this card. The trusted revision separately; NaN average/tolerance, a ghost doc, a same-count changed text, another output of the same ID and a cut query panel must refuse. A corpus with U+001F/U+001E has an unambiguous identity. 18+6=24 reads; IDF cedar=log(10/9), not 0. Correct the explanation by the saved evidence; do not train anew. Count all physical attempts; missing/unknown of a mandatory check changes the result. Do not repeat the recorded PRIMARY/alias; do not extend gold and cap.

> POST117: contract 44 and the top addressed block of this card are mandatory. The trusted revision separately; NaN average/tolerance, a ghost doc, a same-count changed text, another output of the same ID and a cut query panel must refuse. A corpus with U+001F/U+001E has an unambiguous identity. 18+6=24 reads; IDF cedar=log(10/9), not 0. Correct the explanation by the saved evidence; do not train anew. Missing/unknown of a mandatory check changes the general verdict; all attempts are counted. Read in full C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P115-bm25-statistics-cache.md; a fresh full reading of local/canonical AGENTS, CLAUDE and the 12 main skills: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1), roles: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2), applicability and repair of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. P115-PRIMARY-01: RESULT_RECORDED, do not repeat. The current stage is only a targeted reconciliation of the saved corpus/cache by the top block of this card. An honest corpus/statistics snapshot keeps scores/rank; a changed document at the old hash or a wrong count does not pass an independent recount. PRIMARY is recorded; do not assign a new fit/benchmark. This status repair is not an independent scientific attestation of P115; the missing fields and an unassigned runtime remain HOLD. Owners of the repair: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md; read the named plans 130–133/127 by the links of the full card. Only the stage directly assigned by the user; with a documentary order runtime is forbidden. The model of the session by default, without override. The old H/R, data, factor and training dose are historical evidence, not a command of the repair. Unknown entry/mode/output/budget are returned to the author as an exact HOLD; PRIMARY does not replace them. With a separately permitted launch find launch/wait by C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md and wait for the terminal of the original handle without relaunch/polling; yield is not equal to exit. At STOP stop; at NEXT immediately go to the stage named by the user without continuing the previous one; there is no automatic next ID. Keep the original raw, on a failure input/expected/actual/reason and the source identity; distinguish an error of the fixture, an outdated expectation, a regression and infrastructure; do not change gold/threshold/Skip for the sake of PASS. Any measured improvement of a useful indicator is a success of exactly the indicator/domain; a growth of accuracy is not obligatory; the deteriorations next to it. A pure repair PASS is not a new improvement of training. The report is in Russian by the assigned path; do not replace native UNRUN/NOT_OBSERVED by a pure PASS. This card does not permit product/tests/Git/push.

The historical PRIMARY, own data, factor, budgets and commands above are kept. The former common prompt «choose a D section and perform A/B» is removed from the valid entry: it contradicted the recorded result. The formula and the synthetic fixture prove only their own arithmetic contract; their time is not a native cost. The saved report does not make up for the missing raw/state/consumer observations.
