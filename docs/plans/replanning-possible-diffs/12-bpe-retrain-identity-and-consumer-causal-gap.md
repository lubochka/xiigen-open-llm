# RP01/possible-diffs: BPE re-train drift, learned-state identity and the boundaries of the consumer

**Date:** 2026-10-16. **Status:** independent source-focused DRAFT. **Done in this pass:** the current implementations of `KnnLogicalUnit`, `BpeTokenizer`, `TransformerEmbeddingKnnLogicalUnit`, the original RP01 contract and the published audits 01–20 were examined; only an external Node.js check of one BPE iteration was performed. **Not done:** a native .NET experiment, model training, a blind evaluation, an independent CODEX/Astra review. The influence on quality is H so far, not M.

Parallel detailed documents and an executable small proxy:
- [N21: BPE order/growth/OS drift](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/21-INDEPENDENT-BPE-RETRAIN-VOCAB-DRIFT-2026-10-16.md> "Historical ref llm_plan3; the local file may differ")
- [N22: KNN state identity and Transformer confidence](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/22-INDEPENDENT-KNN-STATE-IDENTITY-AND-CONFIDENCE-2026-10-16.md> "Historical ref llm_plan3; the local file may differ")
- [MICRO-BPE first-merge runnable JS proxy](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/21-MICRO-BPE-FIRST-MERGE-PROXY.mjs> "Historical ref llm_plan3; the local file may differ")

Pinned model implementation for comparison: `83590a462b2f8aedc9d3ab4cb775193eb9c25ce5`. Branch `codex/dpo-implementation` later reached `0eccbdc3c4efb90adf1d699806cbfa9f5610998d`; inspected diff changes published diagnostic results/tool/docs, not the cited implementation bodies. Current core documentation already includes many earlier analyses: [00](00-README.md), [04](04-hypotheses-and-source-coverage.md), [09](09-domain-functions-and-sibling-branches.md), [10](10-historical-function-transfer-and-learning.md) and [11](11-new-helper-source-reconciliation.md). Do not count these findings of other authors as new discoveries here.

## Three NON-equivalent kinds of learning are singled out, instead of a single metric

`1. Student-DPO/LoRA`: [`CodeDocumentationSimulationDpoExperiment.cs`](<C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:103> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L103-L139; the local file may differ") updates the generative model; reported 500 pairs/50 updates per domain and 0/3 C#, 0/4 EN→RU free correct answers, although the LoRA is changed.

`2. Structured translation memory`: [`TranslationTrainedUnits.cs`](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:403> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L403-L445; the local file may differ") has trained exact/phrase/word/KNN/correction maps. A proven training of this Unit does not equal a change of the neural Student and does not have to get into its `TextGenerator`.

`3. Generic KNN memory`: [`KnnLogicalUnit.Train`](<C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:102> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L102-L181; the local file may differ") trains the tokenizer BPE320 on the inputs, builds HNSW vectors, keeps `Output`, and [`ExecuteAsync`](<C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:200> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L200-L262; the local file may differ") chooses the nearest output. A change of its learned memory cannot be proven by the metrics of Student DPO.

**The architectural chain of the proof of usefulness:** `approved_lesson → actual_recipient → state_before/after → query_feature_vector → ranked_hits → selected_learned_output → final_consumer_output → independent_law_grade`. If `actual_recipient` in the RP01 Student is only LoRA, do not declare the missing KNN the cause of 0/4 without a comparison of composite serving. [The ProductHost mismatch is described in detail](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/18-PRODUCTHOST-GENERATION-RETRIEVAL-BYPASS.md> "Historical ref llm_plan3; the local file may differ").

## NEW-C21.1: Learned coordinates are corpus-order-dependent, not only HNSW-dependent

**The exact primary chain:**

- [`KnnLogicalUnit.cs:116–153`](<C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:116> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L116-L153; the local file may differ"): `string.Join(Environment.NewLine, examples.Select(textSelector))` → new `BpeTokenizer` → `Train(...,320)` → new `HnswIndex` → `Vectorize`.
- [`BpeTokenizer.cs:42–68`](<C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs:42> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L42-L68; the local file may differ") and [`526–537`](<C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs:526> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L526-L537; the local file may differ"): the pairs are traversed in the order of the corpus chunks; with an identical frequency there is no explicitly given canonical tie-break; token IDs are assigned starting from 256.
- [`KnnLogicalUnit.cs:264–299`](<C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:264> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L264-L299; the local file may differ"): BPE IDs are hashed `tokenId % tokenTierWidth` and normalized; the order of the tokens is not kept separately.
- [`BpeTokenizer.cs:112–124`](<C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs:112> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L112-L124; the local file may differ"): a canonical `ComputeStateSha256` already exists that allows checking the actual difference.
- [`LogicalKnnModelManifest.cs type location`](<C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:17> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L17-L29; the local file may differ"): the version of BPE and the SHA output/index are absent.

**The minimal performed counterexample, ONLY proxy first-merge:** `[abab,cdcd]` and `[cdcd,abab]` with identical pair frequencies assign token 256 to the byte pair `97,98` and `99,100` respectively. The result of the local Node.js: `PASS_PROXY_ONLY`. This is a mathematical demonstration of the dependence of the early `CountPairs+MaxBy` on the order, and not an execution of native C# or a check of the retrieval of answers. The native `BpeTokenizer.Train(vocabSize:320)` can level or amplify the difference; look at the actual SHA and coordinates. The ANN RNG error, the old E07 AST mismatch or the N20 candidate-set BM25 scaling must not be replaced with a conclusion about BPE.

**New testable changes:**
- `N21-ORDER`: identical train inputs/labels, but another order.
- `N21-GROWTH`: an additional unrelated lawful lesson → retraining of BPE → the old vectors/ranks can change.
- `N21-OS`: `Environment.NewLine` gives `\r\n` on Windows and `\n` on Linux; the corpus of bytes is not identical, different merges are possible. This is a sub-hypothesis, not a measured regression.

**Refute:** the native tokens/shas are identical in the target panel or differ, but the clean paired heldout correctness does not change; the report is `NO_MECHANISM` or `REPRESENTATION_DRIFT_ONLY` respectively.

## NEW-C22.1 — Manifest ∉ frozen identity of learned memory

The code declares role/count/ingredients in the manifest, but not a unique tokenizer hash, a training row+label fingerprint and an index-output mapping checksum. The field `TrainingExampleCount` can stay the same after a permutation/correction of labels. This is a source-verified **insufficiency of identity metadata**, not a proven failure of the checkpoint. The consequence for the audit: any “same manifest” and “successfully restored” must additionally show the learned-state SHA; otherwise deployment can accept another learner under the former logical ID. Check: `MICRO-IDENTITY-01` from the planned [N22](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/22-INDEPENDENT-KNN-STATE-IDENTITY-AND-CONFIDENCE-2026-10-16.md> "Historical ref llm_plan3; the local file may differ").

## NEW-C22.2 — Transformer KNN confidence floor is a scoring transform, not a law verdict

In [`LlmIngredientLogicalUnits.cs:166–210`](<C:/Projects/llm_mvp_core/18.CapabilityTraining/LlmIngredientLogicalUnits.cs:166> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L166-L210; the local file may differ") confidence = clamp(round(`0.50 + .49*fusedScore`)) and there are no warnings. Per [`ScoreCandidates`](<C:/Projects/llm_mvp_core/18.CapabilityTraining/LlmIngredientLogicalUnits.cs:215> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L215-L244; the local file may differ"), all components of fused are non-negative after clamp, consequently a non-empty candidate pool outputs confidence≥.50. This does not mean the probability of a correct law. The difference from the already known generic-KNN confidence/warning [DIF-404](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/04-KNN-HYBRID-RETRIEVAL.md> "Historical ref llm_plan3; the local file may differ"): this method uses Transformer fusion and does not add warnings. It is unknown how the field is used by a concrete production caller; `P1 conditional`.

## Why this is linked with the original remark about the “unsuccessful matrix”

[E07→E09](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/12-MATRIX-TO-KNN-EXPERIMENT-MISREADS.md> "Historical ref llm_plan3; the local file may differ") and [E40V2 learned TrustScorer→fixed rule](10-historical-function-transfer-and-learning.md) demonstrate: people could call a bad encoding/alignment, a small sample or another consumer a “failure”, and not a bad subject function. The exact migration **of one identical matrix algorithm into the same KNN function** is `USER-REPORTED / SOURCE_LINEAGE_OPEN` so far, therefore the restoration must not be replaced by a mechanical copying of old code.

## Source, limitation, honest acceptance

- `C` = the behavior of the code at the pinned SHA; `P` = external proxy arithmetic; `H` = a supposed change of knowledge/quality; `M` = a native and paired semantic result (currently **absent**).
- The proposals do not change the code, native state, the frozen 500 DPO or historical results. The next executable minimal protocol: [13](13-micro-bpe-retrain-executor-work-order.md).
- The human role of choosing the lesson and evaluating the quality of DPO is performed by **CODEX with Astra 6 UltraCode**; both sides `chosen` / `rejected` of new DPO are generated by a permitted **external open Chinese model**. The author of DPO is not a judge; CODEX evaluates the model utility separately. In this source session there is no such external run/verdict.

## The applied skills and the real scope

`docs/skills/architect-behavior-classifier-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `experiment-design-SKILL.md`, `claim-as-hypothesis-SKILL.md` and `conversation-intent-and-self-reflection-SKILL.md` were used in a targeted way. This is NOT their full certification; there is no independent code-review/30-pass evidence here. The scope of the search: selective primary methods and RAG pointers; the full corpus of all branches/all RAG documents was not read.
