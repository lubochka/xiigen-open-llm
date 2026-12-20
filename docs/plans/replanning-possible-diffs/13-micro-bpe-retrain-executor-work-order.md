# MICRO-BPE-RETRAIN-01: a check whether KNN forgets old lessons at a rebuild of BPE

**16.10.2026 · DRAFT / NOT_RUN / INDEPENDENT_CODEX_REVIEW_PENDING.** The primary source and the hypothesis: [12: BPE + KNN source audit](12-bpe-retrain-identity-and-consumer-causal-gap.md), [21: a separate detailed document of planning](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/21-INDEPENDENT-BPE-RETRAIN-VOCAB-DRIFT-2026-10-16.md> "Historical ref llm_plan3; the local file may differ").

**The question to a human:** after the addition of one correct example KNN stopped answering previously learned requests correctly: is this the retraining of the BPE vocabulary itself, the competition of neighbours or the randomness of the HNSW graph? Do not take a change of a hash for a change of quality.

## The assignment and hard boundaries

- `CURRENT TASK`: one small Tier1 paired experiment on `KnnLogicalUnit<string,string>`: the order drift and the drift at a growth of the corpus, exact cosine before the native HNSW shadow. Real native answers and a semantic evaluation are mandatory for a claim about quality.
- `NOT THE TASK`: do not correct DPO/LoRA, do not overwrite the frozen C#500/ENRU500, do not perform 500 DPO, Windows CI, do not change the source code Student/ProductHost, do not obtain new baselines from non-matching validation subsets.
- `EVIDENCE-ONLY`: the historical E07/E09/E34/E40V2, the tool micro-KNN-order, the already existing sources and the [proxy BPE first merge](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/21-MICRO-BPE-FIRST-MERGE-PROXY.mjs> "Historical ref llm_plan3; the local file may differ"). No old metric counts as a fresh trial.
- `required_skills_and_gates`: `architect-behavior-classifier-SKILL.md`; `human-readable-architecture-audit-SKILL.md`; `trainable-architecture-decision-SKILL.md`; `phase-planning-SKILL.md`; `reference-inventory-and-source-map-SKILL.md`; `plan-review-SKILL.md`; `generated-code-review-SKILL.md`; `experiment-design-SKILL.md`; `claim-as-hypothesis-SKILL.md`; `prompt-patch-authoring-SKILL.md`; `conversation-intent-and-self-reflection-SKILL.md`. All from `docs/skills/`. One bottleneck, one patch.
- `context_files_to_read`: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, `01.Tokenizer/BpeTokenizer.cs`, `01.Tokenizer/RegexSplitter.cs`, `06.VectorSearch/HnswIndex.cs`, the documents [12](12-bpe-retrain-identity-and-consumer-causal-gap.md), [N21](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/21-INDEPENDENT-BPE-RETRAIN-VOCAB-DRIFT-2026-10-16.md> "Historical ref llm_plan3; the local file may differ") and [11A](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/11A-MICRO-KNN-ORDER-CAUSAL-PILOT.md> "Historical ref llm_plan3; the local file may differ").
- `implementation_or_artifact_details`: a new isolated console harness, not a production-class patch. Write the results into a unique run folder `.kiro/xiigen-slices/work/results/MICRO-BPE-RETRAIN-01/<run-id>/`. Pin the source SHA, fixture SHA, recipe SHA, source-test runner SHA before the start of the probe.
- `original_task_requirements_to_cover`: BPE/embedding, actual KNN learned output, re-train memory, code vs historical learning, cold identity and true consumer, tiny causal A/B, CODEX judge. Do NOT issue a verdict on all 44 DIF.
- `mental_simulation_required`: check that there is no heldout leakage in tokenizer training, that the label mapping did not change, that a single factor could not be the ANN graph, and that the final answer of the Unit really changed.
- `good_example`: a frozen train/heldout and labels, same law, exact cosine, only the corpus order/BPE differs, an independent law grader after the answer.
- `bad_example`: A/B both rebuild a random HNSW, edit the vocabulary and the scoring at the same time, then declare causality; or feed the expected predicates into the metadata of the request.
- `allowed_files`: an isolated tools/harness, new recipe/fixture/results, a separate post-run evidence addendum. `forbidden_files`: production model/loRA/DPO classes, historical results, frozen datasets/checkpoints, files of other agents.
- `allowed_commands`: read-only inspection of Git, `dotnet --info`, `dotnet build` and `dotnet run` for the named isolated project, a check of hash/exit/status. `forbidden_commands`: merge/rebase/force-push and any edits of the production source, repeated Windows GitHub Actions, tuning of the exam after the results are opened.
- `verification_required`: CODEX/Astra 6 UltraCode separately approves the pre-registered rubric; native outputs and errors must have exact command/assembly SHA receipts; an independent review on the exact candidate before ACCEPT.
- `return_packet_schema`: `claim_scope, evidence_scope, count_claimed, independent_evidence_count, subagent_id_or_NONE, downgrade_needed, source_sha, fixture_sha, commands, exit_codes, per-case outputs, correct_count, false_safe, paired_diffs, verdict`. List separately the executions NOT_RUN and the unavailable models.

## Frozen recipe

**ExperimentId:** `MICRO-BPE-RETRAIN-01`, **Tier:** 1, **Metric:** subject correctness on 16 source-disjoint heldout and the number of critical errors, additionally recall@1/cosine rank and drift of token IDs. The choice of 8–16 train examples and of an independent law is made by CODEX/Astra 6 UltraCode **before** the results. Not a single heldout label or source text is used in tokenizer training, the vector or the search. `k=1` for the exact part, `vectorDimensions=64`, `textSelector=x=>x`, empty oracle predicates. For the actual Unit shadow keep `k=3` separately.

| Arm | Tokenizer / data | What changes relative to the base | Why |
| --- | --- | --- | --- |
| A baseline | train T01..T08 order P0; own BPE320 | nothing | the original learned memory |
| B reorder | exactly T01..T08 with the same IDs/Outputs in the reverse order P1 chosen in advance; BPE320 re-fit | only the order of the training records | N21-ORDER |
| C grow | T01..T08 + one lawful unrelated T09, BPE320 re-fit | the addition of a lesson and the tokenizer | the observed forgetting |
| D grow/frozen | T01..T09, but **BPE from A**, the new example is indexed in the former space | the same additional lesson without tokenizer re-fit | separate the competition of neighbours from re-fit |
| E label shuffle | exact hit IDs/ranks as C, outputs permuted in the resolution layer | only the labels | check a trainable, and not a purely deterministic, use |

In all A/B/C/D recompute exactly **exact cosine**, fix a common id tie-break, excluding the random HNSW. After the causal evaluation perform a shadow through the real `KnnLogicalUnit.Train → ExecuteAsync`, recording the actual other ANN hit pool; do not substitute exact and ANN for each other.

## L0: confirm or refute the change of the features

1. Fix the corpus SHA, order, stable IDs and labels; check train/heldout source-disjoint.
2. For A/B/C/D call the **production** `BpeTokenizer.Train(vocabSize:320)`, save `ComputeStateSha256`, at least the first 64 merges, the token IDs of all former train/heldout rows.
3. Build the real 64D token-tier + predicate-tier vectors on an identical `KnnLogicalUnit.Vectorize` (through a safe test-only access/reflection or a narrow extracted test helper, not a new formula surrogate). For C/D compare the coordinates of the old lessons before cosine.
4. The status `BPE_DRIFT_CONFIRMED` only if matching old texts give different tokens or 64D coords; if only the artifacts SHA differ, but the relevant feature did not change, it is `NO_FEATURE_DRIFT_ON_PANEL`.

An additional **separate** L0-OS: one and the same corpus and order with join(LF) versus join(CRLF); do not mix with A/B/C/D.

## L1: distinguish the mechanism from harm for training

Run the same 16 blinded queries for A/B/C/D exact. Record: `query_id, source_family, user_request_sha, tokenizer_sha, old/new token_ids_sha, topK hit IDs/scores, selected training_output, semantic correct, false_safe, latency, actual recipient`. The examiner gets the chosen text and the rubric only after inference.

The threshold of a **pilot signal**, not of a proof of generalization: at least 4/16 formerly-correct queries became wrong in B or C, while D returns a substantial share of these cases to a correct state, without label leakage. If the token IDs changed but accuracy did not, it is `REPRESENTATION_DRIFT_ONLY`. If all changes of top1 are linked only to the random HNSW graph, it is `ANN_CONFOUNDED`. If there is no causal change, it is `NOT_SUPPORTED_ON_PANEL`. For a weak/small effect `INCONCLUSIVE`, a Tier2 with stratified domains is possible; a useful algorithm must not be closed forever as FAILED because of a small Tier1.

## L2: check the recipient, the application and the restoration

By a narrow readback reconcile the tokenizer identity, vector/index identity and the stored output map between the native memory and a new process. If the generic KNN has no available cold restore API, the honest status is `RESTORE_NOT_SUPPORTED`, not `RESTORE_FAILED`. Do not declare the direct generation `TextGenerator` a use of KNN: the trace `unit_id → actual_execute → chosen_hit → selected_answer → final_user_output` is required.

## Roles and the final verdict

**CODEX with Astra 6 UltraCode performs the human role of choosing the training task and evaluating the quality of DPO; an external permitted open Chinese model creates BOTH sides chosen and rejected of each new DPO pair.** In this KNN Tier1 no DPO pairs are created, therefore the external model is not called. CODEX/Astra also approves the law gold and independently evaluates the quality of the final answer Unit/Student. Writing a document must not be passed off as an actual CODEX run. The permitted conclusions: `MECHANISM_CONFIRMED / REPRESENTATION_DRIFT_ONLY / QUALITY_PILOT_SIGNAL / ANN_CONFOUNDED / INCONCLUSIVE / DATA / TOOL`, with exactly indicated native-versus-proxy and readback evidence.
