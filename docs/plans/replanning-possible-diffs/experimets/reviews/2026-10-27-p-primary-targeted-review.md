# An addressed review of the new PRIMARY: 27 October 2026

Worker: `/root/transfer_math_audit`. Phase READ_ONLY_RESEARCH + Markdown. This is a separate review of **the parent's** P42, P64, P92, P94, P111, P118 and the common 34/35. Read: the new top passports, the assigned methods and the limited fixture/evidence; the 470 historical subcases were not reread. The own 50 P passports and TTQ02 are authored work with a self-readback, described in [promotion evidence](2026-10-27-p-card-promotion-evidence.md), and not an independent review.

## The found mismatches and the readback of the fixes

| Surface | The proven problem of the initial passport | The minimal fix and the read state |
|---|---|---|
| [P42](../cards/P42-checker-arbiter.md) | A "request+answer" does not match the current source. `QualityOrchestrator.Check` checks the length/result return; `InternalResultExaminer.Examine` looks for predicates only in the response. EN `not` at a simple concat does not become RU `не` (not). | The parent assigned an explicit experimental ingress ablation: native Examine, `predicates=[не]`, A response=`"не "+candidate`, B=response. Actual and synthetic candidates are distinguished; only a wrong actual one produces a corrective lesson. The fixed description was read. |
| [P64](../cards/P64-tier-postfilter.md) | The native writer automatically puts each target also into PrefixSignature/StructureSignature. At a match of full/prefix the right third target can get into the full bucket and destroy the contrast. A conditional renaming of only the third key is not enough. | Mandatory controlled `P64_FULL`/`P64_PREFIX` at the writer and the component reader, a key-collision guard; the native additional records are kept. The owner is fixed to FindNearestCascade. The ordinary Flow is separated from the proof of the cascade. The readback confirmed it. |
| [P92](../cards/P92-dpo-memory-flow-bridge.md) | Projector and Project are internal; the absence of a Unit returns UniversalNineNodeDevelopmentFlow, and not a no-hit. The factory default domain=subPhaseId=plan does not match the trainable DomainTag=orchestration. | The public TransformerKnnTrainingExample are used directly, with an explicit boundary "not production admission/DPO". A executes the real fallback; B the real learned Flow. Role/trust, UseLearnedUnitWhenAvailable=true and unitDomainTag=orchestration are assigned explicitly. The readback of all three fixes is confirmed. |
| [P94](../cards/P94-typed-many-results.md), [P111](../cards/P111-reward-credit.md) | The native KnnLogicalUnit does not allow Train(empty); the private ctor does not provide an empty instance. Cold must not be counted as native retrieval. P111 restoration through an additional Train would exceed the budget. | Cold is now NO_TRAINED_UNIT before the registration. P94: 5 cold + 10 retrieval. P111: 2 cold + 14 retrieval, 6 lesson presentations; S0 are the unchanged original instances, restoration of references without a new fit. The substantive readback is confirmed. |
| [34](../34-P-experiment-execution-contract.md) | The priority of an individual deadline was given only to neural ones, although the native passports also have explicit limits. | The explicit budget/deadline of any PRIMARY now has priority. A common distinction of cold observation/native query/updates was added. The readback is confirmed. |
| [35](../35-P-fixture-packs.md) | The U-OR cold panel could be treated as an impossible empty native KNN; the FORMULA header spoke of two formulas at four rows. | 12 NO_TRAINED_UNIT for the empty KNN, the baseline Flow only at a direct assignment; four formulas. The readback is confirmed. |

The primary sources for the conclusions:

- [QualityOrchestrator.Check](C:/Projects/llm_mvp_core/15.OrchestratorModel/QualityOrchestrator.cs:35), [InternalResultExaminer.Examine](C:/Projects/llm_mvp_core/22.AgentAlgorithms/Pipeline/InternalFirstAiSupport.cs:89).
- [ExecutorUnit.TrainOnExample](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:405): the records signature/prefix/structure on lines 417–422; [FindNearestCascade](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationUnitContracts.cs:246); [full/prefix construction](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationSemanticTokenizer.cs:124).
- [internal projector](C:/Projects/llm_mvp_core/18.CapabilityTraining/GeneratedCapabilityExecutableManifestProjector.cs:321), [the public training DTO](C:/Projects/llm_mvp_core/18.CapabilityTraining/LlmIngredientLogicalUnits.cs:30), [native memory Train](C:/Projects/llm_mvp_core/18.CapabilityTraining/LlmIngredientLogicalUnits.cs:99), [factory ctor/Create](C:/Projects/llm_mvp_core/18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:7292).
- [KnnLogicalUnit.Train(empty) refusal](C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:120).

## The checked counts and the absence of additional conclusions

| Passport/set | The final count by the fixed document |
|---|---|
| P42 | 8 setup lessons, up to 4 corrections; 14 Flow, 8 checker calls. The absence of a wrong actual gives NO_CONTRAST of the learning part. |
| P64 | 4 lessons; 6 ordinary Flow + 4 component + 2 component after reload = 12 readouts. |
| P92 | 1 memory fit on 8 rows; 24 Flow; cap 20 encoder Embed/Forward = 8 fit + 12 B; 0 gradient updates. This is a new retrieval memory on a frozen encoder, not training of the encoder. |
| P94 | 4 lessons; 5 cold observations + 10 retrieval; cap 16 node calls. |
| P111 | 6 lesson presentations; 2 cold + 14 native queries. The missing owner refusal is checked before the restoration/repair-fit. |
| P118 | 4 independent machines × 2 lessons = 8; 2 cold + 8 trained GeneratePlanAsync = 10. The mode is not forced; the actual route defines the limit of the conclusion. |
| 35 | U-OR: 8 TRAIN/4 EXAM; M-CODE: 8 file-local pairs; SEQ-CODE: 12 pairs and 200×12=2400 updates per arm; T-ENRU: 8/8; FORMULA: 4/4; DOC-FACT: 4/4. This is a count of the assigned data, not the result of learning them. |

For [P118](../cards/P118-projectwiki-content.md) the hash of the assigned `results/2026-10-20/IDENTITY-M1-01/A/states.json` is confirmed: `e74255093298c06374dc1a1e7d52aee57bf06da3d9eabf3ceb9915cd94397144`. [TrainOrchestrationBatchAsync](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/OrchestrationPlanMachine.cs:172) really separates the Mode1/Mode2 writers, and [GeneratePlanAsync](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/OrchestrationPlanMachine.cs:60) chooses the actual learned/fallback route. No additional substantive defect of this chosen passport was established in the given scope; this is not a confirmation of a future effect.

The P92 configuration keeps one actual initialization in a frozen checkpoint with a SHA. A non-existent seed parameter of LlmModel is not assigned. After the snapshot a repeated random creation of the encoder does not count as a restore. A successful Build, the registration, the output shape and exact runtime counters stay a future qualification, not proven by this review.

## The limits of the evidence

The passports are originally pinned to `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`. The last read-only `git rev-parse HEAD` during the completion gave `dc8eb29bd3a8fa0429d0263cb056799b3ae25f25`: the shared checkout moved in parallel. The review relies on the named actually read sources and the live Markdown; the completeness of an inter-commit audit is not claimed. Before a future execution 34 requires keeping the real source identities and an explicit A/B patch.

The edits of the parent's cards were made by the parent; the worker reported concrete remarks and read the fixed parts. In the current work no runtime hosts, datasets, model state or product deltas were created; build/test/train/inference were not performed. No number of rows, cards or fixed remarks here denotes a number of experimental cycles.

