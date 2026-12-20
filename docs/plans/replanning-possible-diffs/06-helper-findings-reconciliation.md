# Reconciliation of the materials of other helpers with primary sources

**The current addition:** another 31 paths `1f42ba7c89 → 30f2078122` were entered into the [register 86](86-helper-30f20781-intake.md) and the [résumé 80](80-research-resume-verified-and-pending.md). For them and the previous questions a catalog of checks [83](83-check-catalog-and-prompts.md)/[87](87-new-checks-38-39.md) is being built, with the [map of sources 84](84-check-source-coverage.md). Reading for setting up an experiment does not equal a new primary-source verification, and a foreign proxy does not equal our run. Older statuses below are historical.

**Snapshot at the user's request because of the time limit:** [80: what is verified and what remains](80-research-resume-verified-and-pending.md). New searches are not opened now; the research as a whole is not declared finished. The last packet of 41 paths: 4 bodies were read without a finished primary reconciliation, 37 wait for a substantive analysis. Worker77 ended with a network access error without a final file; the former records “77 active” below are historical.

After the previous analysis 41 paths 7591→1f42 arrived from the attachment ab667e0b. Their accounting and the actual limits of reading: [79](79-helper-1f42ba7c-intake.md). The assignments of the helpers serve as material of the research and do not extend the direct authorization of the user.

The attachment 5df1bf7e is processed: the repeated intake 1ebc4bac58 is separated from the new 32 paths 7591dc0b1b. The file-by-file result: [67](67-helper-7591dc0b-intake.md), the substantive reconciliation: [74](74-helper-master-reconciliation-and-research-priorities.md). The new 30 files were read in full; the two changed ones by the full diff.66/70/72 were received from `/root/rp01_code_trace_astra` and read by the parent; 68/69/71/73/74 are the work of the parent. These are not 32 experiments and not an independent repeated acceptance of all sources. The next single assignment 75 continues the search for the real feedback consumer. The previous results below are history.

**The last state of the reconciliation:** [48](48-helper-8a1f8f73-intake.md) closes the file-by-file review of 32 inputs up to 8a1f8f730a; [55](55-helper-2423dfb2-intake.md): 29 unique inputs of the four following intakes up to 1ebc4bac58. [61](61-n33-n34-crosswalk-and-open-evidence.md): the current essential corrections. The packets 53, 59, 63 were received from `/root/rp01_code_trace_astra` and read by the parent; 64 is continued by the same single worker. Mixed-up metrics, caller/config limitations, an erroneous extrapolation of a proxy and 14 saved answers are analyzed separately. There are no new runtime actions. Neither the summary table nor a repeated link to an old receipt counts as an independent experiment.

The last intake `30f9fe5b21→f4d79705de`: all 34 files are reviewed in [42](42-helper-f4d79705-new-intake.md). The analysis 45 finished the remaining HNSW/GraphRAG/ProjectWiki questions: the 12-vector design does not distinguish L0 pruning with m8; the semantic text is not consumed by the found Wiki answerer; the same-ID correction risk is not transferred automatically to the sealed CLI with content-derived IDs. These clarifications keep the future check of the effect and the positive Mode1/retrieval consumers. Not a single new runtime was started. The later search concerns open primary-source leads, not a repeated execution of the assignments of the helpers.

Date: 16 October 2026. The foreign catalog `C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/` was only read. The parent reported an update of planning to `152b3fa19d`; a network fetch/pull was not performed by this executor. The texts of the helpers are pointers and setups of hypotheses, not independent runtime evidence. Here `source checked` is always accompanied by **experimental pending** for the causal effect.

The bodies of README, 00-MASTER, both 12-matrix, 11-E51, 13-parity were read; later the body of 11A-MICRO-KNN-ORDER and its fixture. 13-MICRO-KNN-CAUSAL-LEARNING was read partially: the beginning and sections 3–7 are available in the output, the middle was cut off. Two large answers were truncated; the key 12-matrix/11-E51/00 were reread after that by bounded reads. The addition below refers to the new drop `470a01fbd2d8` that the parent reported; the executor did not pull.

The current phase is READ_ONLY_RESEARCH. H-04 describes the original design; the later erroneous execution of E-01 and its cancellation are reflected in [07, stage 9](07-study-log-2026-10-16.md). The new changed fixture is not linked with that run. The other checks here remain designs, without a permission of execution.

## H-01. E07 really did not check all the features listed in the tier description

Source of the hypothesis: [12-MATRIX-TO-KNN-EXPERIMENT-MISREADS.md](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/12-MATRIX-TO-KNN-EXPERIMENT-MISREADS.md>):7–19.

Read primarily: [E07StructuralContextToken.cs](../../../35.ExperimentsV2/Experiments/E07StructuralContextToken.cs):87–113,138–225,275–315. `Train` and `Predict` use only `(BpeId, AstNodeType, AstDepth)`; the tier is not passed to the trainer. `posMap[i]` is indexed by the ordinal number of BPE, and the map is built by `charPos = (int)(s * step)`. The same was found in `git show 88a880abf4:<file>`, the snapshot of 7 May; the exact build binding to the run of 1 May is not established separately.

Raw [E07 Tier2 of 1 May](../../../35.ExperimentsV2/results/E07-STRUCTURAL-CONTEXT-TOKEN/results/run-2026-05-01-002.json):7–17 contains .1502 → .131, −12.78%, `ast_parent added`. By the code that was read this is not a controlled experiment of adding parent. The size of the actual alignment error is not measured. The positive late E09 with AST extraction remains another algorithm and sample; there is no proven literal port E07→E09.

**Decision:** source checked; the exact meaning of the old negative result is limited; experimental pending. G-05 was added. [E-03/03b/03c](05-small-discriminating-experiments.md) change alignment, key and labels separately on identical data. Counter-evidence to an excessive conclusion: even a correct alignment does not guarantee the superiority of a sparse N-gram or kNN.

## H-02. E51 keeps a real useful mechanism but is not equal to training a free answer

Source: [11-E51-KNN-ORACLE-SPLIT-AND-POSITIVE-MECHANISMS](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/11-E51-KNN-ORACLE-SPLIT-AND-POSITIVE-MECHANISMS-2026-10-16.md>):7–55.

The primary archived reports were read through `git show f6032aff81f1f83de7c09cf9b9efe6b058dd12b9:experiments-v2/...`: E51A `run-2026-05-11-044429.md:5–25` reports overlap .205→1, domain/trace 100% on V01…V13; E51B `run-2026-05-04-072046.md:5–15` reports trace 100% on 4 TE and 2 CH. This is Markdown content, not an LFS pointer.

The current [E51A source](../../../35.ExperimentsV2/Experiments/E51ACodeContextPipeline.cs):254–275 chooses the domain-scoped Jaccard nearest and copies `best.RequiredPredicates`; :854–893 really repeats CodeContext from T for all V. [E51B source](../../../35.ExperimentsV2/Experiments/E51BDynamicFlowMiniE2E.cs):210–240 returns `expected.WorkStatement/SchemePlan/AppliedResult/FinalResult`; :247 chooses a branch by `record.Id == "CH-01"`. The diff of these two source files between f6032aff and HEAD is only five lines of license header in each. This links the chosen ref with the code; the build SHA of the historical processes themselves is absent, in particular the report of 4 May must not be bound automatically to the later integration commit of 7 May.

**Decision:** source checked, archived metrics read, experimental pending. The real retrieval/routing and the familiar context could give usefulness; oracle fields do not prove learned generation. The wording “E51 did not learn at all” is not accepted. For C# predicate selection: [E-06](05-small-discriminating-experiments.md); for Flow output/CH-ID: E-07. See G-06.

## H-03. A common root vocabulary is a real invariant for cosine, but a different contract than scalar DPO

Source: the same 11-E51:57–63. Read primarily: [TrainingVectorBuilder.cs](../../../23.SemanticCompilerAdapter/TrainingVectorBuilder.cs):19–22,47–61,77–98: `Build(prompt)` creates a vocabulary from one prompt; an overload accepts a common vocabulary. E51B :307–341 uses one training vocabulary for query and memory. Therefore these modes must not be mixed in nearest search without checking the meaning of the coordinates.

**Decision:** source checked; experimental pending by [E-05](05-small-discriminating-experiments.md). In the current DPO the coordinates are not compared by cosine: `VectorSignal` uses the number of active slots. This limits the causal transfer of the root-space error to RP01, but does not remove the question about the lost semantic function. Vocabulary and loss must not be changed at the same time.

## H-04. The ready micro-set of the order is accepted; the design is clarified by the actual core API

Source: [11A-MICRO-KNN-ORDER](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/11A-MICRO-KNN-ORDER-CAUSAL-PILOT.md>):39–78 and the JSON fixture. The code [KnnLogicalUnit.cs](../../../21.AgentInfrastructure/Logical/KnnLogicalUnit.cs):138–153 shows that a change of textSelector changes the corpus for BPE training. The thesis “one and the same BPE when tags are appended” does not hold without a frozen-tokenizer seam.

Our [E-01](05-small-discriminating-experiments.md) uses the ready 16/16 raw inputs, but moves the order feature into the existing PredicateIds; the query accepts them in metadata (:217). BPE/raw text are now identical. The predicate HashSet is not strengthened by repeats (:303–309); the weight 2 is already set (:287). The HNSW RNG unseeded (:36 in HnswIndex) remains an explicitly marked control. The feature helper does not output an answer; the label flip checks the dependence of the answer on the memory.

**Decision:** source checked; trial selected, **NOT RUN**. This is a check of the architecture for the order of actions and of the quality of the trained memory. With a positive result one still must not speak about DPO, EN→RU or a correction of RP01 ordinary generation.

## H-05. The translation Units are separate mutable recipients

Source: 00-MASTER:7–14,40–47. Read: [TranslationTrainedUnits.cs](../../../27.TranslationDomain/TranslationTrainedUnits.cs):70–114,232–259,403–450: corrections, `_knnStore`, word/phrase/exact maps, the writing of chosen into `TrainOnExample`, signature/prefix/structure entries and a deterministic expansion of gender forms. This is not only one nearest lookup; rejected is not used as a DPO objective in the examined part. For the ordinary `ExecutorUnit.Execute` the entry was found at :264; the full current Execute and all verifier/restore owners were not read in this pass.

**Decision:** source checked for storage/features; a fuller consumer/restore checked is not claimed; experimental pending E-08/09. The messages of the helpers about `TranslationMachine.TrainBatchAsync +.01`, metadata-only import and cache mtime are so far **not rechecked primarily** here. They must not be attached to the RP01 full LoRA restore as a found defect. EN→RU needs its own role/negation laws and state receipts.

## H-06. EOS/stop-token: a targeted candidate, not yet primarily checked here

Source: 00-MASTER:18 and the `01.Tokenizer/BpeTokenizer.cs:37–68`, `09.Inference/TextGenerator.cs:212–249` named by it. The bodies of these ranges were not read in this investigation. Status **helper claim received; source check pending; experimental pending** E-13. Do not assert that the former RP01 0/3 or 0/4 are caused by EOS; the helper itself distinguishes `Generate` and `GenerateDetailed`.

## H-07. The wording “real optimizer run” does not confirm a change of the parameters

Source: [13-CAUSAL-LEARNING-PARITY-PROTOCOL.md](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/13-CAUSAL-LEARNING-PARITY-PROTOCOL.md>):7–10 lists V191/V194/V210 and calls StepMany/SaveCheckpoint. In [I-01](01-historical-experiments-and-comparability.md) identical weights and the absence of graph backward are shown primarily on **v309**. Therefore the consent of the authors or a call of `optimizer.Step` does not prove a nonzero update.

**Decision:** the conflict of terms is narrowed; do not consider all listed versions a no-op because of one v309. Their binary before/after and source snapshot were not read here. For a check of the mechanical effect of backward: E-16; for the historical success: the exact donor receipt. Neither a positive margin nor our source evidence closes the experimental question of useful neural learning.

## H-08. The old roles of the author of the data do not override the current simulation

The README of the helpers:15–22 and 13-parity:33–34 keep the old scheme of an external Chinese model. The direct current assignment of the user permitted simulation; the origin of the new RP01 data is called only simulation here. This conflict of authority does not require a model experiment and is not a hypothesis of quality. The quality of simulation against another pair is checked separately by E-12, without renaming the provenance and without starting the external Teacher at the current stage.

## H-09. The history matrix→kNN remains open even after the new materials

Both helper 12-matrix directly distinguish N-gram transitions, numerical matrix multiplication and the conceptual Unit, and mark the literal port as not found. We agree with this **status of the search**, but do not declare the recollection of the user refuted. G-01 contains the primary P→code path; H-01 adds a concrete false interpretation of the negative E07. The next experimental cards will check the usefulness of the structural feature/function, but the exact historical lineage requires a source ID/diff of the late successful run.

Not a single essential quality cause in this reconciliation is closed by static reading. Positive, negative and undetermined outcomes of future experiments must be kept separately by domains and consumers. The general coverage table: [04](04-hypotheses-and-source-coverage.md); the log of corrections: [07](07-study-log-2026-10-16.md).

## H-10. Morphology from a sibling branch: the non-transfer is confirmed, a quality result has not been found yet

The helper `13-LANGUAGE-TRANSLATE-BRANCH-MORPHOLOGY-GAPS.md` and `12-SIBLING-BRANCH-MORPHOLOGY-DPO-CONTRACT-AND-E52-2026-10-16.md` were read in full; their information about E52/DPO was not rechecked in full. For morphology the primary bodies `MorphFamilyIndex`/`MorphDimensionAppender` and the commit `986579ae86`, refs/contains/callers were obtained. [N-01](09-domain-functions-and-sibling-branches.md) clarifies: the added coordinate is the size of the family, not the root identity; the found callers are tests. **Source checked; experimental pending.** The presence of a prototype is useful as an address of a skipped function, but gives no right to assert a measured historical gain of translation. The future contrast: one corpus/candidate set, baseline embedding versus the added scalar, separately for RU/EN/HE.

## H-11. The Identity/predicate/domain risks belong to a concrete common kNN class

The helper `14-KNN-IDENTITY-PREDICATE-SCOPE-REBUILD-GAPS.md` was read in full. By the current `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:146–153,216–230` a conditional gap is confirmed: identical IDs after Trim overwrite the output in the dictionary, although both vectors are added to the index; query predicates are accepted only with the runtime type `string[]`. An input of another type turns into an empty set. `ExecuteAsync:221–244` does not filter the found rows by the domain of the request. These are source properties of this owner, not already found causes of RP01.

In the found old E13B caller the IDs are unique, `PredicateIds=[]`, the metadata are empty; the data are of only one domain. Therefore exactly these three risks do not explain its positive result or its later disappearance. For the current capability consumer there is another owner: `18.CapabilityTraining/LlmIngredientLogicalUnits.cs:123–126` rejects repeated IDs; the projector of the corpus also rejects duplicates. The verdict of the common class must not be copied onto it. The actual product caller that passes `List<string>`/JSON into the common unit was not found by a targeted search.

**Source checked, the condition of occurrence was not found in the inspected RP01 route; experimental pending.** The designs of checks remain separate: two canonical-ID collision examples; the same predicates in different metadata types; one mixed domain pool versus separated indexes. Each changes one variable. For the RP01 code a proven path to this owner is needed first. A repair of the common contract with a confirmed input does not replace the diagnosis of LoRA.

## H-12. Restore: the new scope of the corpus is confirmed, RNG does not equal a proven drift of the answer

The helper topology/rebuild led to a primary comparison of the loader. [N-03](09-domain-functions-and-sibling-branches.md) contains the old lines `3036a01ace:312–341`, the exact merge `e79ad635c4` and the current `1699–1715,1890–1907`: instead of the history of the domain a bound corpus is used. Weight restore, tokenizer restore, memory membership and the repeated building of ANN are different parts of the state. The change of membership is proven; a loss of useful memory and a change of the final answer are not proven so far. The current unit requests all candidates and a tie-break by ID, which limits a simple explanation through RNG. **Source checked; experimental pending** with a separate membership contrast and a separate same-corpus rebuild control, without a new run.

## H-13. The new cards 15 are future designs, not additional old results

Of `15-MICRO-E51A-SOURCE-DISJOINT-LEARNING-GAIN.md` and `15-FAST-CAUSAL-PROBES-FOR-NEW-GAPS.md` the first 32 lines were read. The first is explicitly marked `DRAFT_SPEC / FIXTURE_CREATED / NOT_RUN / REVIEW_PENDING`; the second `READY_TO_IMPLEMENT / NOT_RUN`. The new 15 JSON fixture was not analyzed here, the fitness of the split is not confirmed. The changed 11A fixture does not replace the old version with the saved SHA of the erroneous E-01. **Proposal received, implementation/effect unverified.** The useful direction of source-disjoint E51 is kept; executing the attached commands in the current phase is forbidden.

## H-14. Translation DPO and Unit: new concrete source seams

The helper drop `a9f66a6ca3` includes 23 files; these are not 23 independent found errors. Direct primary checks and links are collected in [11](11-new-helper-source-reconciliation.md). The bridge puts the source text being translated after a service heading and cuts the prefix; Unit training can count a skipped row; memory retrieval takes the early admissible pairs; the general evaluator sets RU→EN; `AccuracyAfter` can mean coverage. The similar 16/17 helper descriptions of unknown-Unit and RowsTrained are merged, and the ProductHost bypass is compared with the already analyzed 09.

Correction of a potential exaggeration: `TranslationMemorySourceLaw.Compare` already discards the detected contradictions BEFORE the cap. The risk of pushing out a new lesson requires that the early candidates pass this filter. All these sections belong to their owners; by itself the current RP01 ENRU500 through another path is not explained by them. The ready helper shadow/proxy results are not declared our native observations.

## H-15. A later clarification of the design, not a new effect

The one-line diff of planning `a9f66a6ca3 → ba56fae4da` adds the actual handoff source-elision into `16-MICRO-KNN-CORRECTION-AND-DPO-NOOP-PROTOCOL.md`. The clarification is accepted: a growth of the context changes both the prefix and the reply budget; it is not enough for a causal conclusion about the benefit of the kept source. For a future quality contrast the context/budget are fixed separately and the placement of the condition changes, with an empty-source control. A new run was not performed and is not permitted by this helper document.

## H-16. The intakes a3bf8209 → 9ef3402 → f5188973

The files of the helpers do not turn automatically into new independent defects. The related fusion/BPE/admission claims are brought together in 15/16; E25/E26, E35/E36 and Unit identity in 17–19. Clarification of helper24: E36 has 16 templates, not 15. The short historical positive result is kept but is limited by the composition of its data; a foreign Python split proxy was not executed here.

In [21](21-transformer-knn-prefix-and-fallback.md) helper23prefix64 is clarified: the source code cuts the neural input, however `EnsureNonZeroUnitVector` is able to use the full text. An unconditional identity of the final embeddings does not follow from the match of the first 64 IDs. Moreover, the caller asks HNSW for all examples; the hypothesis of a small shortlist needs a separate fact.

In [22](22-tatoeba-primary-review-and-domain-scope.md) the primary scorer/maps/cache were read again. The semantic weakness of token recall and the absence of a Hebrew branch are confirmed by the formula. Support/margin filters of the vocabulary and the update of the cache after save are kept as counter-arguments to an excessive conclusion. Conditional questions of phrase tie and scope language were added. The proxy scripts/result JSON of the helpers do not count as our run or measured RP01 quality. The external file N12 in the same folder is not attributed to the parent researcher.

## H-17. Clarification of new language claims and further historical reconciliation

In [23](23-language-context-and-learned-rule-scope.md) a too broad claim about the letter case of the language was corrected: `BuildRuleTags` compares ignoring case, whereas `ClassifyPos/ResolveConcept` require the exact `ru`. Therefore “RU breaks all rules” is wrong; the concrete branches have to be checked. Similarly, a context stored in a learned key does not mean its application in a consumer. Signature and SourceMarker have different AND/OR rules.

The helper pointer to historical real neural learning led to the primary weights and raw records in [25](25-historical-neural-learning-donor.md). They really contain a change of the head, but 44/50 → 49/50 is also linked with five changed rejected. On the unchanged 45 triples the accuracy stayed 44. On the next identical set of 50 triples there is a small improvement of the mean margin without a growth of accuracy. These data are not rejected and not raised to a proof of a free answer. The second subject planner was found as a separate consumer.

The new .mjs/.py, executor prompts and JSON proxies of the helpers remain external materials. Their presence does not permit us to run the algorithms. The primary findings that were read and the proposals not yet read must remain distinguishable.

## H-18. The intake 959e3eb11c: confirmations and concrete clarifications

- AdamW N26-B: the real caller of the current RP01 is confirmed. The common scalar and the relative per-pair weights must not be mixed; here Prepare sets Weight=1, therefore the zero-weight remark does not describe these batches. [30](30-teaching-vector-adamw-and-current-recipient.md).
- Stop-target and sampler: the exact material does not add a separate EOS target; the topK/topP branches are really alternative. But the greedy RP01 does not use the disputed sampling branch, and detailed generation checks vocabulary/IDs. [31](31-answer-boundary-and-decoding-scope.md).
- E30: the absence of Current in the address of the memory and the different tasks of v1/v2 are confirmed. The saved V2 baseline has six hits, contrary to the comment about zero vectors and a full miss. A comment is not an observation. [32](32-e30-lost-transition-context-and-historical-comparison.md).
- E27: a narrow current swap function instead of a table of sentence structure is confirmed. **Clarified:** these are seven old cases, not seven different structures; the current swap is called also in a fully covered wordmap, not only in fallback. [33](33-e27-structure-transfer-and-wordmap-counterexample.md).

E32 groups and E39 gates were then checked by primary sources in [34](34-decomposition-quality-and-execution-verdicts.md): the production decomposer has a cap, and not always a constant number of results; the quality checker is really available through the reflection bridge, but an execution PASS does not mean a substantive acceptance. The Shape/dimension source was read again in [37](37-new-helper-findings-data-history-and-language.md); a mismatch of dimensions was not found in the real RP01. E09 target/tie were then checked primarily in [38](38-e09-transfer-labels-and-opt-in-consumer.md): the port exists, but the ordinary training/enabling/consumer was not found in tracked C#. RuleTags parity is analyzed in the upper section of [23](23-language-context-and-learned-rule-scope.md): the field itself is kept, the two search keys diverge.

## H-19. The full input manifest of the three last pulls

**A newer intake:** [42](42-helper-f4d79705-new-intake.md) contains 34 additional files up to f4d79705de; the former manifest of 71 remains independent. In [43](43-unicode-language-gates-and-proxy-fidelity.md) the Unicode/script/gate conditions are confirmed and the numerical interpretation of a foreign Python proxy is corrected. In [44](44-structured-lessons-roles-keys-and-word-alignment.md) the parser concept/context, rejected annotation, tokenizer/index and first-word mapping were checked; limitations to future protocols were added. The matrix of 4/16 candidates is not a ready set: actual_counts=0.

Separately [41](41-current-dpo-gradient-chain-source-review.md) gives source counter-evidence to the simple version “DPO loses the gradient”: fresh graphs, additive leaf accumulation, frozen-weight propagation, the corrected RmsNorm and managed MatMul/Transpose. This is not a numerical certification of the whole trainer. The next bounded search 45 is executed by the same single Astra; runtime is forbidden.

An additional old lead that is not part of the 71 files: the primary E52 is now read in [40](40-e52-contract-success-and-answer-independent-veto.md). It is confirmed that 0%→100% refers to four contract traces; the three baseline=false are literal, idle DidRun means the output of an event. A concrete boundary of the duplicate-account arbiter was revealed: the request itself can satisfy all unsafe substring checks, because of which the distinction of the answers disappears. Runtime causality and the training consumer are not proven.

The file-by-file reconciliation 35 is finished for the composition of the intake: all 71 files have a result of the review and an address of the analysis. An independent 36 was received from `/root/rp01_code_trace_astra`: the current replay selector differs from the legacy latest10; the parent state separately; the cache alias is conditional and requires a live process; the readiness reset does not clear the memory. For Batch029 the created heldOutBatch does not enter the Unit score, although product-heldout works separately. The verifier scorer uses ru and the base tokenizer instead of the ordinary trained tokenizer. These differences are not declared the cause of the isolated RP01 without a caller and a paired observation of quality.

The parent and the child separately noted an error of the applicability of gold polarity: imperative→completed-result is not an ordinary EN_RU translation. The existing helper fixture was not changed, not run and not accepted automatically as a reference. This is a clarification of the scientific design, not a new experiment.

The attachment of the user covers `9ef3402ffd → 30f9fe5b21`: 71 unique files (52 Markdown, 12 JSON, 6 mjs, 1 py). [35](35-latest-helper-intake-and-fresh-review.md) links every intake with an analysis and the boundary of the check. External proxy receipts are read as claims of their authors; they are not counted as our native experiments. The inventory does not replace a substantive reconciliation.

In [37](37-new-helper-findings-data-history-and-language.md) N27 are kept/clarified: the statistics of the minibatches and of the prefix are confirmed by reading 500 rows; the stratified schedule is named explicitly in a comment, but not in the field manifest schedule. E48 contains an intermediate useful signal with a final FAIL, and its 57 val predicates give 56 evaluable transitions. E44/E45 mix target pairs and order/weight. E50 compares two statistics of one trajectory, E49 is a different mechanism than the current search for bridge paths. The RU→EN rule can itself create a wrong WordMapping; the ordinary caller of the frequency builder is so far found only in Tests. There is a negation control for narrow copular clauses, therefore the general conclusion “the whole kNN ignores not” is wrong.
