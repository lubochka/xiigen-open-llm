# F-02 · E35/E36: two seeds of the same name turned validation into a selection by class; the E35 “KNN” did not train

**16 October 2026. SOURCE_CONFIRMED + ARCHIVE_CONFIRMED + PYTHON_PROXY_CONFIRMED; NATIVE_DOTNET_NOT_RUN; INDEPENDENT_CODEX_REVIEW_PENDING.** Core audited `83590a462b2f8aedc9d3ab4cb775193eb9c25ce5`. This is a new addition to [10: E40V2 historical transfer](10-historical-function-transfer-and-learning.md) and [12: current BPE/KNN gaps](12-bpe-retrain-identity-and-consumer-causal-gap.md), and not a replacement or an edit of the old receipts.

The full targeted report for RAG/planning: [23-NEW-E35-E36-COUPLED-RNG-AND-FALSE-KNN-PASS](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-NEW-E35-E36-COUPLED-RNG-AND-FALSE-KNN-PASS-2026-10-16.md> "Historical ref llm_plan3; the local file may differ"). An executable controlled [Python proxy](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-E35-E36-COUPLED-SEED-SPLIT-PROXY.py> "Historical ref llm_plan3; the local file may differ"). It does not replace a native case trace.

## The structural cause and why this is not just a “small validation”

In [E35.Run:18–32](<C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E35DependencyDetector.cs:18> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L18-L32; the local file may differ"):
- dataset generation: `GenerateDependencyPairs(seed:42)`;
- splitting: a **new** `Random(42)`, `shuffled=pairs.OrderBy(_ => rng.Next())`, the last 20% go into val.

In [E35.GenerateDependencyPairs:72–103](<C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E35DependencyDetector.cs:72> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L72-L103; the local file may differ") the generator makes one `rng.Next(14)` per row, where the template indices 0..7 are sequentially the class SEQUENTIAL, 8..13 the class PARALLEL.

Consequently, both `Random(42)` get the same original PRNG draw at row i: `Next(14)` chooses the template index, `Next()` returns the base magnitude sort key. A larger key means a larger template index. The selection of the top 20% by the sort key means a targeted selection of the upper templates, which are grouped by one class. The composition of the classes is not independent of the split, even if the source code looks like a random shuffle.

[E36.Run:20–34](<C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E36FeedbackCorrector.cs:20> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L20-L34; the local file may differ") repeats the same pattern. [E36.GeneratedTemplates:80–113](<C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E36FeedbackCorrector.cs:80> "Historical ref 83590a462b2f8aedc9d3ab4cb775193eb9c25ce5, L80-L113; the local file may differ") are ordered by the target component: 32 (4), 33 (3), 34 (3), 35 (3), 37 (3), therefore val selects mostly the last two categories.

AGREEMENT WITH THE ORIGINAL ARCHIVED NUMBERS:

| Historical file | val and composition | Baseline | Enhanced | recorded verdict |
| --- | --- | ---: | ---: | --- |
| [E35 Tier1](<C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E35-DEPENDENCY-DETECTOR/results/run-2026-04-30-001.json>) | 10/10 PARALLEL | 0% | 10% | PASSED |
| [E35 Tier2](<C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E35-DEPENDENCY-DETECTOR/results/run-2026-04-30-002.json>) | 20/20 PARALLEL | 0% | 30% | PASSED |
| [E36 Tier1](<C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E36-FEEDBACK-CORRECTOR/results/run-2026-04-30-001.json>) | 8/8, only two categories | 0% | 25% | PASSED |
| [E36 Tier2](<C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E36-FEEDBACK-CORRECTOR/results/run-2026-05-01-002.json>) | 16/16, only two categories | 0% | 0% | FAILED |

A locally **executed Python proxy** of the classic seeded System.Random sequence built: E35 Tier1 PARALLEL10, Tier2 PARALLEL20; E36 Tier1 component35×4+component37×4, Tier2 component35×11+component37×5. These figures are compatible with the saved `parallels` and `component_coverage=.4`, but **a native .NET replay of E36 per row has not been performed yet**. The exact claim: the source and the archive show a coupled split and an artificial class skew; a causal remap of the quality after the correction of the split requires a separate run.

## One more new cause of a false interpretation: E35 is not a KNN learner

The [E35 header](<C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E35DependencyDetector.cs>) declares `Enhanced: K-NN on predicate overlap + produces/consumes signal`. But [`IsSequential(a,b)`](<C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E35DependencyDetector.cs>) is a pure function `CollapseString + (CREATE/UPDATE && GET) || overlap>=2` that has no train set, neighbor index, state update or learned label. The enhanced score counts only this deterministic heuristic on `val`. The saved `PASSED` therefore does not testify to training and cannot serve as a baseline “earlier KNN learned on E35”.

On the contrary, [E36 Train+top3](<C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E36FeedbackCorrector.cs>) really creates `trainK` from feedback/TargetComponent labels, computes `TagDist`, chooses `Take(3)` and makes a majority vote. This is a real **train-example-dependent** procedure, but its former `PASSED` on a narrow panel must not be transferred to new corrections or the current generic KNN. The current [`KnnLogicalUnit`](<C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs>) with `k=3` takes only `hits[0]`, and not the E36 majority vote. The exact origin of the algorithm between versions is **USER_REPORTED / LINEAGE_UNPROVEN**: a Git/consumer trace is required; do not declare a match of names a proven port.

## MICRO-E35-E36-SPLIT-01: the nearest cheap experiment

**Goal:** separately prove that the historical verdict is caused by a biased split, and check whether any useful learned KNN ability of E36 survives after the correction of the selection.

**Input:** the same 14 templates of E35 and 16 of E36, the same generator seed42, the unchanged code `IsSequential/TagDist`, k3, classes and gold. **A:** the historical split with seed42 for sorting; **B:** an independent shuffle seed43, fixed before viewing the results; **C:** a stratified fixed validation over all labels. For an honest check of generalization a separate `D`: disjoint template families/synonyms not used in the selection of candidates; this is another question, do not mix it into a simultaneous A/B.

**L0, no training changes:** native .NET output for A/B/C `template-id, source-class, shuffle-key, train/val flag`, source/code SHA. Require:
- A reproduces `E35 val all PARALLEL` and `E36 only components 35/37`; otherwise declare `PROXY_NATIVE_MISMATCH`, do not build conclusions on Python.
- B/C have SEQUENTIAL/PARALLEL for E35, all five labels for E36; if not, the split is invalid.
- For E35 the training corpus does not take part in `IsSequential` even with a shuffle/removal of train rows.
- For E36 the negative control `shuffle trained labels while frozen tags` must change the predictions; otherwise it is a hidden deterministic match.

**L1, paired evaluation:** baseline/enhanced on **the same B/C queries**. Metrics of E35 `balanced_acc, per-class recall, false_PARALLEL critical scheduling`; of E36 `5-class confusion, macro-F1, per-class recall, train-match/source-family leakage`. Take into account that there are only 14/16 unique templates, do not claim a broad generalization. Distinguish `learning_from_labels` and `hardcoded feature heuristic` explicitly. Never use the archived 0→30% as a gain of the calibrated neural network of RP01.

**Decision:** if B/C break the old PASS, mark `HISTORICAL_GATE_INVALID_FOR_LEARNING`, do not erase the archive. If E36 keeps a positive paired effect, this is a legitimate candidate for a separate learned Unit/KNN consumer. If the E35 heuristic helps, keep it as a deterministic feature/rule with a lawful authority, do **not** mark it a trainable KNN. If the quality on C is undetermined, `UNDERPOWERED`, prepare a Tier2 source-family experiment, not multi-day CI.

## Code, plan, prompt and the human role

First read `docs/skills/architect-behavior-classifier-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `experiment-design-SKILL.md`, `prompt-patch-authoring-SKILL.md` and `conversation-intent-and-self-reflection-SKILL.md`. One isolated read-only/test-only runner is permitted; an edit of historical receipts, frozen RP01/LoRA, ProductHost and CI is forbidden. Publication of the result as `ACCEPT` only after an independent check of the exact SHA, the command/exit code and a blinded semantic gold.

**The human role (choice of tasks, training/judging of the DPO quality) is performed by CODEX with Astra 6 UltraCode. An external open permitted Chinese model authors both DPO sides, chosen and rejected. The evaluation of their quality is also CODEX/Astra.** This micro-experiment does not create new DPO, therefore the teacher is not called. CODEX evaluates the class-labeled gold and the source of the result. During the current documentary audit CODEX/Astra were not called and native tests were not run.

**Return packet:** `claim_scope, evidence_scope, source_sha, fixture_sha, same-panel case_ids, per-class distributions, baseline_enhanced_correct, false_PARALLEL, E36 confusion, negative_label_control, test_command, native_exit_status, quality_change_after_split, independent_review, unresolved_causality, verdict`. The document is ready as a **DRAFT**, not as a confirmed decision of RP01.
