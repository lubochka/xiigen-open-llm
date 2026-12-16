# 42.ProjectWikiDomain

Documentation status: D42 documented - parent review passed.

## 1. A human map for Luba

`42.ProjectWikiDomain` is the domain of a local project wiki and of orchestration planning. Inside there are several different kinds of logic, and they must not be mixed:

- the runtime of a wiki answer: `ProjectWikiQueryPlanningFlow` plans the search, `ProjectEvidenceIndex` and `WikiContextRetriever` fetch the evidence, `ProjectLocalWikiModelUnit` assembles the answer, `ProjectAnswerVerifier` checks the citations;
- the runtime orchestration machine: `OrchestrationPlanMachine` uses the trained state of `PromptFlowGroundingModel` and `OrchestrationKnnStore`;
- the training/publishing pipeline: generators, runners, `ProjectWikiDpoMetricRunner`, manifest publishers and the registry prepare trainable-unit artifacts;
- bootstrap/support: `BootstrapOrchestrationUnits`, `HumanIntentBoundaryClassifier`, the corpus audit and fixture helpers are deterministic infrastructure.

The main honesty boundary: `PromptFlowGroundingModel` and `OrchestrationKnnStore` are trainable/learned grounding assets when the runtime machine uses their state. `FlowReferenceDetector` is only a corpus/audit/fixture/eval helper, not runtime grounding. The old `PromptFlowIndex`, `_flowIndex`, `FlowIndexRef`, `RetrievalSource`, `KnownFlowRetrieval` must not be described as the current runtime model.

## 2. UML and the movement of data

```mermaid
flowchart TD
    U["User request"] --> B["Boundary / query planning"]
    B --> E["ProjectEvidenceIndex + WikiContextRetriever"]
    E --> A["ProjectLocalWikiModelUnit + ProjectAnswerVerifier"]
    A --> R["Answer, trace, citations, warnings"]
    B --> M["OrchestrationPlanMachine"]
    M --> PG["PromptFlowGroundingModel"]
    M --> KNN["OrchestrationKnnStore Mode2/Mode3"]
    PG --> P["Orchestration plan result"]
    KNN --> P
    C["CorpusAudit/CorpusBuilder"] --> T["Mode1/Mode2/Mode3 training pairs"]
    T --> M
    TR["ProjectWikiTrainingOrchestrator"] --> PIPE["Unit training pipelines"]
    PIPE --> DPO["ProjectWikiDpoMetricRunner"]
    DPO --> PUB["ManifestPublisher + ModelServer locator"]
    PUB --> REG["ProjectWikiTrainingAssetRegistry"]
    BOOT["BootstrapOrchestrationUnits"] --> PIPE
```

| Link | Example input | What happens | Expected result | What must not be counted as a proof |
|---|---|---|---|---|
| Request -> boundary | `33* files, 34 not now` | `HumanIntentBoundaryClassifier` singles out the allowed/forbidden scope. | `FLOW-33` is permitted, `FLOW-34` is forbidden. | This is not a trained classifier. |
| Request -> query planning | "Where does DiscountCode travel?" | `ProjectWikiQueryPlanningFlow` builds steps before retrieval. | An entity-impact plan with DTO/mapper/persistence/workflow checks. | A plan does not prove the completeness of the evidence. |
| Plan -> evidence index | `campaign display name` | Direct hit + BM25 over the evidence index. | Hits with the source `direct`/`bm25`. | BM25 is not a semantic proof. |
| Retrieval -> answer | evidence hits are found | The answer unit builds the answer, the verifier checks the citations. | An answer with a trace and confidence. | A template answer is not a trained LLM. |
| Prompt -> machine | `flow 33` after training | Learned grounding looks for a trained pair. | `LearnedFlowGrounding`. | A fresh machine must not pass this branch. |
| Prompt -> fallback | migration/review/testing prompt | The policy guard does not give a learned flow-specific plan. | `Mode2Generalization`. | A fallback does not prove flow learning. |
| Corpus -> training | Mode1/2/3 pairs | Mode1 teaches `PromptFlowGroundingModel`, Mode2/3 get into the KNN stores. | A checkpoint state with weights/stores/ids. | A corpus report itself is not runtime evidence. |
| Orchestrator -> pipeline | "Train code trace builder..." | The router chooses the unit pipeline. | Batch, metric, possible manifest. | A manifest is not product quality. |
| Bootstrap -> pipeline | bootstrap logical unit request | Deterministic wrappers return results. | Support signal. | Bootstrap is not a trained orchestration. |

### 2.1. Simulations of the links in plain words

These examples are needed not for launching code but for making it clear which data really pass along the arrows of the UML and which result is expected on every branch.

| Link/branch | Example input | What is passed further | Expected result | What it does NOT prove |
|---|---|---|---|---|
| Host/API request -> PromptToTask/ProjectWiki/Orchestration path | The user asks: "Document how Campaign.GetCampaignName works and where it is located." | In the project wiki branch this becomes `ProjectWikiQuestionRequest`; in the orchestration branch a similar prompt goes into `OrchestrationPlanMachine`. | For the wiki an answer trace with evidence ids is expected; for orchestration a route mode and a plan text are expected. | The host/API request itself does not prove that there was a trained model or a production plugin runtime. |
| `ProjectLocalWikiOrchestrator` -> `ProjectEvidenceIndex` | The question: "Which method returns the campaign display name?" | `ProjectWikiQueryPlanningFlow` builds a retrieval query, then `ProjectEvidenceIndex.Search` looks for direct/BM25 evidence. | An evidence hit such as `ask:Campaign.GetCampaignName` is returned. | A BM25/direct hit does not prove semantic reasoning. |
| `ProjectEvidenceIndex`/`WikiContextRetriever` -> `ProjectAnswerVerifier` | Evidence is found, `AllowSemantic=false`. | The retriever gives `Mode3LexicalEvidence`; the answer unit assembles the answer; the verifier checks that the citations belong to this project id. | `PROJECT_WIKI_ANSWER_READY`, citation accuracy can be `1`. | This does not prove semantic retrieval or a trained LLM, only a source-grounded lexical path. |
| `OrchestrationPlanMachine` -> `PromptFlowGroundingModel` | After training comes `flow 33`. | The machine passes the prompt and `HumanIntentContract` into learned grounding. | If confidence >= 0.75 and the flow is not forbidden, the result is `LearnedFlowGrounding` with `FLOW-33`. | One fixture does not prove generalization to all user prompts. |
| `OrchestrationPlanMachine` -> `OrchestrationKnnStore` | Prompt "translate flow 33 from python/react native to node/react". | The policy guard does not permit the learned flow-specific path, therefore the machine looks for the nearest Mode2 pair. | `Mode2Generalization`, not a learned flow-specific plan. | A Mode2 fallback does not prove flow-specific learned grounding. |
| AI result/correction -> DPO metric/training/publisher/adaptive evidence | The training pipeline received 50 chosen/rejected rows and 50 held-out rows. | The runner computes unit metrics, `ProjectWikiDpoMetricRunner` checks the DPO rows, the publisher can create a manifest only after the gate. | A DPO metric report and `generated_capability_manifest.json` are possible. | A JSON/report/manifest/copy/registry entry is not model readiness without load/use/continue evidence. |
| `OrchestrationCorpusAudit` -> `OrchestrationCorpusBuilder` | The source dir contains flow docs and grok/explanation files. | The audit assembles corpus sources; the builder makes Mode1/Mode2/Mode3 pairs and leakage gates. | The build report must show the counts and the absence of exact prompt overlap. | A Audit/build report is not runtime grounding and not a silent exclude/report-0 trick. |

### 2.2. The honesty boundary for the deterministic CrossStack seed

`CrossStackBusinessFlowGraphDpoGenerator` builds a deterministic cold-start seed:
a full matrix of domains and rejected types for checking the form of training. Such a
batch is marked `SourceKind=DeterministicSeed`; its
`WrongAnnotationRate` is a historical self-score of the generator and not an
acceptance. Together with the batch the generator puts an internal provenance proof
bound to the source kind, split role, batch id and the SHA-256 of the exact ordered rows.
The public `SourceKind` after this stays only a descriptive label:
it is not enough to rewrite it through `with { SourceKind = RealRepositoryCorpus }`,
because the validator compares the proof and the raw fingerprint.

The canonical training and held-out batches still choose 10 domains each and
give 50 rows each. For checking the honesty of the generator itself there is a private
test seam: it accepts 11 explicit domains and by the same seed-to-batch code builds
55 rows. Therefore an old-boundary regression such as `Take(50)` becomes visible:
the test compares the full set of domain x rejected-type cells, the absence of duplicates and the
exact row count beyond the boundary of 50. This seam does not change the production domain
selection and is not a public arbitrary-domain API.

The semantic publication of `Trusted` for `CrossStackBusinessFlowGraphUnit` now
requires an opaque `CrossStackBusinessFlowGraphPublicationAuthority` without a public
constructor/factory. An authority can be created only after a repeated
independent check of the exact train and held-out batches: different split role/id,
batch ids, row fingerprints, source provenance, expected/actual matrix cells,
the version of the validator and the identity of the training/DPO metric results get into the proof.
`CrossStackFlowPairBatchValidator` separately recomputes the matrix completeness,
the expected/actual matrix-cell hashes and the wrong-annotation rate from raw rows; these
fingerprints together with the identities of the training run and the DPO metric run enter the
publication proof. `ValidatePublicationCandidate` rejects a `null`
authority fail-closed, while the minting uses a separate pre-authority check of the exact inputs.
Even a good deterministic seed after this stays a
baseline. There is no current importer of a real `RealRepositoryCorpus`, therefore a
live semantic authority minter is absent for this unit; the public publisher
route without an opaque authority is a refusing one, a trusted positive path must not be fabricated
by a test.

Baseline side effects are permitted intentionally and in a limited way: the pipeline can write
raw train/held-out rows, independent validation report, DPO metrics,
diagnostics and checkpoint artifacts, but a machine-readable
`BaselineOnlyNotPromotable` disposition with an source/fingerprints/versioned
allowlist has to be next to them. The batch-root allowlist includes only batch JSON/report files and a
nested baseline-only `dpo-runs/**`; the metric-run allowlist includes the metric
JSONL/diagnostics/summary/checkpoints and the reservation sidecars
`checkpoints/.dpo_step_*.lock`. These baseline files are written atomically through a
temp file in the same directory and a replace, therefore a successful run does not leave
`.tmp` artifacts.
These files are training/evaluation baseline artifacts and not a
semantic authority. `DeterministicSeed`, `Unknown`, forged/replayed authority and
unaccepted candidates are cut off by the publisher before a record of the policy/tokenizer/
`generated_capability_manifest.json`, an upload and a registry register.

### 2.2.1. CrossStack repository-owned DPO seam

The new public route for `CrossStackBusinessFlowGraphTrainingPipeline` does not
rename a deterministic seed into a real corpus. It accepts explicit
repository-owned contexts for the train and held-out split, and every context points
to a canonical address:
`training-data/dpo/cross-stack-business-flow-graph/ilearning-unit/<version>/`.
Train and held-out have to be different sealed datasets: a different version/address, a
different split role/id, different request identity hashes and different reopened
fingerprints. If they point to one manifest, one split, one request
identity or a matching payload, the pipeline refuses before the validation, metric,
training and publication path.

The disk-first behaviour is the same as that of the shared resolver. An exact hit opens
`manifest.json` and the ordered `pairs/*.dpo-pair.json` from disk, does not call the creator and
works in the same way after a fresh adapter instance/restart. A clean miss permits
only the injected/admitted creator, calls it once, seals the dataset and then
obligatorily reopens the bytes; the downstream builds `CrossStackBusinessFlowGraphDpoBatch`
only from the reopened payload and not from in-memory creator rows. A corrupt manifest, a
request-identity mismatch, a partial directory, a malformed carrier or a split
mismatch fail closed before the creator. A cancellation before the creator does not write rows outside the
exact dataset root/lease of the contract of the shared resolver.

The carrier stores enough domain fields to restore a CrossStack pair: the
pair id, source/target systems, business flow, chosen path, rejected path,
negative type, expectation, graph facts, explanation, split metadata and source
provenance. The existing deterministic generator stays baseline/eval-only and is
still needed for shape tests; this slice does not launch Qwen/Ollama, a
teacher, training, real DPO authoring or a weights publication.
The repository-owned CrossStack admission accepts only rows where both
trainable sides are `OpenTeacher` with the same content-bound passport; a paid
reference stays a hash-only input in the request identity and not a side of a pair.

### 2.3. The quarantine of already written dpo-runs

The old directories
`43.LearningLocalWikiData/artifacts/runner-metrics/**/dpo-runs/**` are not deleted:
they stay evidence of which seed pairs and deferred pairs
the Project Wiki contour produced. But their meaning is lowered to a historical base:
a deterministic seed without a full passport of the authorship of the sides is not a
semantic authority and does not become training material for the new door of the
trainer.

The live registry of the quarantine:
`training-data/legacy-dpo-artifact-quarantine/2026-08-30/seed-dpo-run-directories.jsonl`.
It contains 439 directories with `dpo-pairs.jsonl`, 43,550 non-empty lines and 7 neighbouring
`heldout-dpo-pairs.jsonl` with 350 lines. Every record has the status
`BASELINE_ONLY_COLD_START_FOREST`, `training_allowed=false` and
`semantic_publication_allowed=false`. The check recomputes SHA-256 and the lines
over the live files: a new or changed seed file without a quarantine record is
considered an error and not a new permission for training.

A rebuild into a trainable state requires a new run through
`DpoTrainerPairAdmission`, an explicit `side authorship` and a licence gate of the
sources. The former `dpo-runs` directory is not raised retroactively.

## 3. Algorithms without code in plain language

### A. `OrchestrationPlanMachine.GeneratePlanAsync(string prompt, CancellationToken ct = default)`

Where the logic is: `42.ProjectWikiDomain/OrchestrationPlanMachine.cs`. Input: a prompt and a cancellation token. Output: `OperationResult<OrchestrationGenerationResult>`.

The current behaviour: a cancellation gives `CANCELLED`; the boundary classifier builds the contract; a skill-load prompt returns a passthrough; approval phrasing adds `PLAN_ONLY_PENDING_APPROVAL`; an explanation prompt goes into Mode3; the learned route passes only if `PromptFlowGroundingModel.TryGround` returned confidence >= 0.75 and the policy guard permits; otherwise the Mode2 KNN fallback is used.

```csharp
        var grounding = _promptFlowGroundingModel.TryGround(prompt, contract);
        if (grounding is not null &&
            grounding.Confidence >= 0.75 &&
            AllowsLearnedGrounding(grounding, contract))
        {
            var learned = _promptFlowGroundingModel.FindLearnedPair(prompt, contract, grounding);
            if (learned is not null)
            {
                var text = _routeComposer.RenderLearnedFlowPlan(learned, grounding, contract, prompt);
                return Task.FromResult(OperationResult<OrchestrationGenerationResult>.Ok(new OrchestrationGenerationResult(
                    text,
                    GenerationRouteMode.LearnedFlowGrounding,
                    BoundarySource.Classifier,
                    true,
                    contract.Kind,
                    grounding,
                    warnings)));
            }
        }

        if (contract.AllowedFlowScope.Any())
            warnings.Add("learned_grounding_low_confidence_fallback_to_mode2");

        var nearestPlan = _mode2Knn.FindNearest(prompt, PairMode.Mode2Generalization);
        var planText = _routeComposer.RenderMode2Plan(nearestPlan, contract, prompt);
        return Task.FromResult(OperationResult<OrchestrationGenerationResult>.Ok(new OrchestrationGenerationResult(
            planText,
```

Source: `42.ProjectWikiDomain/OrchestrationPlanMachine.cs:86-113`. The quote proves an actual learned route and a fallback but not full product quality.

### B. `OrchestrationPlanMachine.TrainOrchestrationBatchAsync(OrchestrationTrainingBatch batch, CancellationToken ct = default)`

Input DTO: `OrchestrationTrainingBatch`. Output DTO: `OperationResult<OrchestrationTrainingBatchResult>`. The method skips already trained pair ids; Mode1 trains `PromptFlowGroundingModel`; Mode2 puts pairs into `_mode2Knn`; Mode3 into `_humanExplanationKnn`.

```csharp
        foreach (var pair in batch.Pairs)
        {
            if (_trainedPairIds.Contains(pair.PairId))
                continue;

            if (pair.Mode == PairMode.Mode1LearnedFlowGrounding)
            {
                _promptFlowGroundingModel.Train(pair);
                _mode1PromotedPairIds.Add(pair.PairId);
                mode1++;
            }
            else if (pair.Mode == PairMode.Mode2Generalization)
            {
                _mode2Knn.Add(pair);
                _mode2PromotedPairIds.Add(pair.PairId);
                mode2++;
            }
            else if (pair.Mode == PairMode.Mode3HumanExplanation)
            {
                _humanExplanationKnn.Add(pair);
                _mode3PromotedPairIds.Add(pair.PairId);
                mode3++;
            }

            _trainedPairIds.Add(pair.PairId);
```

Source: `42.ProjectWikiDomain/OrchestrationPlanMachine.cs:173-198`.

### C. `PromptFlowGroundingModel.TryGround(string prompt, HumanIntentContract contract)`

Input: a prompt + a human boundary contract. Output: `FlowGroundingResult?`. This is a learned grounding asset: without KNN/weights it returns null; with a trained state it computes token weights, the nearest Mode1 pair and confidence.

```csharp
    public FlowGroundingResult? TryGround(string prompt, HumanIntentContract contract)
    {
        if (_knn.Count == 0 || _weights.Count == 0)
            return null;

        var queryText = BuildQueryText(prompt, contract);
        var tokens = OrchestrationKnnStore.Tokenize(queryText).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var best = _weights
            .Select(pair => new
            {
                FlowRef = pair.Key,
                Score = ScoreTokens(tokens, pair.Value.FlowRefWeights),
                Weights = pair.Value
            })
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.FlowRef, StringComparer.Ordinal)
            .FirstOrDefault();

        if (best is null || best.Score <= 0.0)
            return null;

        var nearest = _knn.FindNearestWithScore(queryText, PairMode.Mode1LearnedFlowGrounding);
        if (nearest is null || nearest.Score <= 0.0)
            return null;

        var confidence = Math.Min(1.0, 0.70 + best.Score * 0.10 + (nearest?.Score ?? 0.0) * 0.20);
        if (confidence < 0.50)
            return null;
```

Source: `42.ProjectWikiDomain/PromptFlowGroundingModel.cs:21-48`.

### D. `OrchestrationKnnStore.FindNearestWithScore(string prompt, PairMode? mode = null)`

Input: a prompt and an optional `PairMode`. Output: `OrchestrationNearestPair?`. This is KNN memory over training pairs: tokenization + Jaccard + a tie-break by `PairId`.

```csharp
    public OrchestrationNearestPair? FindNearestWithScore(string prompt, PairMode? mode = null)
    {
        var promptTokens = Tokenize(prompt).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return _pairs
            .Where(pair => mode is null || pair.Mode == mode)
            .Select(pair => new OrchestrationNearestPair(
                pair,
                Jaccard(promptTokens, Tokenize(pair.Prompt).ToHashSet(StringComparer.OrdinalIgnoreCase))))
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Pair.PairId, StringComparer.Ordinal)
            .FirstOrDefault();
    }
```

Source: `42.ProjectWikiDomain/OrchestrationKnnStore.cs:32-43`.

### E. Checkpoint lifecycle: `ExportCheckpoint(...)` / `ImportCheckpoint(...)`

The checkpoint saves learned grounding KNN/weights, Mode2/Mode3 stores and trained/promoted ids. This is stronger than a JSON-only report but still requires load/use/eval for a readiness claim.

```csharp
    public OrchestrationPlanMachineCheckpoint ExportCheckpoint(OrchestrationLoopCheckpoint? loop = null)
        => new(
            2,
            MachineId,
            DomainTag,
            _currentVersion,
            DateTimeOffset.UtcNow,
            _promptFlowGroundingModel.ExportPairs(),
            _promptFlowGroundingModel.ExportWeights(),
            _mode2Knn.ExportPairs(),
            ExportPatternMap(_mode2Knn),
            _humanExplanationKnn.ExportPairs(),
            ExportPatternMap(_humanExplanationKnn),
            _trainedPairIds.Order(StringComparer.Ordinal).ToArray(),
            _mode1PromotedPairIds.Order(StringComparer.Ordinal).ToArray(),
            _mode2PromotedPairIds.Order(StringComparer.Ordinal).ToArray(),
            _mode3PromotedPairIds.Order(StringComparer.Ordinal).ToArray(),
            loop);

    public OperationResult<bool> ImportCheckpoint(OrchestrationPlanMachineCheckpoint checkpoint)
```

Source: `42.ProjectWikiDomain/OrchestrationPlanMachine.cs:306-325`.

### F. `HumanIntentBoundaryClassifier.Classify(string prompt)`

This is a deterministic policy guard. It extracts the requested/forbidden flow scope, phase scope and approval gate phrases. It is not a trainable classifier.

```csharp
        var requestedSpans = DetectRequestedFlowSpans(text);
        var forbidden = DetectForbiddenFlowScope(text);
        var allowed = requestedSpans
            .Select(FormatFlowScope)
            .Where(value => value is not null)
            .Cast<string>()
            .Except(forbidden, StringComparer.Ordinal)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var phases = DetectPhaseScope(text);
        var constraints = new List<string>();
        var requiresExplicitApprovalGate = ContainsAny(
            normalized,
            "until i approve",
            "until approved",
            "wait for approval",
            "pending approval",
            "requires approval",
            "require approval",
            "do not continue until",
            "don't continue until");
```

Source: `42.ProjectWikiDomain/HumanIntentBoundaryClassifier.cs:19-39`.

### G. `OrchestrationCorpusBuilder`, `OrchestrationCorpusAudit` and `FlowReferenceDetector`

Imagine an editor of a textbook: `OrchestrationCorpusAudit` first looks at which flow documents and explanations there are in the folders at all, while `OrchestrationCorpusBuilder` turns this material into training pairs Mode1/Mode2/Mode3 and checks whether one and the same prompt leaked between train and held-out. This is a corpus/audit/training-data helper layer, not a runtime generation path.

`FlowReferenceDetector` is permitted here only as a corpus/audit/fixture/eval helper: it helps to find mentions of a flow in files/fixture lines but takes no part in the runtime `GeneratePlanAsync`. An exact prompt leakage or an overlap is a signal of an audit failure that must fail/spoil the gate; it must not be silently excluded, showing a report-0 as if there was no problem. `OrchestrationPilotLoopRunner` then takes the pairs, trains `OrchestrationPlanMachine`, writes checkpoint/report and checks fixtures/resume.

```csharp
        var report = new OrchestrationCorpusBuildReport(
            sourceDir,
            outputPath,
            pairs.Count,
            pairs.Count(pair => pair.Mode == PairMode.Mode1LearnedFlowGrounding && !pair.IsHeldOut),
            pairs.Count(pair => pair.Mode == PairMode.Mode1LearnedFlowGrounding && pair.IsHeldOut),
            pairs.Count(pair => pair.Mode == PairMode.Mode2Generalization && !pair.IsHeldOut),
            pairs.Count(pair => pair.Mode == PairMode.Mode2Generalization && pair.IsHeldOut),
            pairs.Count(pair => pair.Mode == PairMode.Mode3HumanExplanation && !pair.IsHeldOut),
            pairs.Count(pair => pair.Mode == PairMode.Mode3HumanExplanation && pair.IsHeldOut),
            pairs.Count(pair => pair.Mode == PairMode.Mode3HumanExplanation),
            NoExactPromptOverlap(pairs, PairMode.Mode1LearnedFlowGrounding),
            NoExactPromptOverlap(pairs, PairMode.Mode2Generalization),
            NoExactPromptOverlap(pairs, PairMode.Mode3HumanExplanation),
            !mode3TrainBundles.Overlaps(mode3EvalBundles),
            !mode3TrainRefs.Overlaps(mode3EvalRefs),
            false);
```

Source: `42.ProjectWikiDomain/OrchestrationCorpusBuilder.cs:61-77`.

```csharp
    public void NoRuntimeFlowReferenceDetectorUsage()
    {
        Assert.DoesNotContain(nameof(FlowReferenceDetector), ReadProjectFile("42.ProjectWikiDomain", "OrchestrationPlanMachine.cs"));
        Assert.DoesNotContain(nameof(FlowReferenceDetector), ReadProjectFile("42.ProjectWikiDomain", "TrainedRouteComposerUnit.cs"));
        Assert.DoesNotContain(nameof(FlowReferenceDetector), ReadProjectFile("42.ProjectWikiDomain", "HumanIntentBoundaryClassifier.cs"));
    }
```

Source: `Tests/OrchestrationPlanTests.cs:326-331`.

### H. `ProjectLocalWikiOrchestrator.AskWithTraceAsync(ProjectWikiQuestionRequest request, CancellationToken ct = default)`

Input: `ProjectWikiQuestionRequest`. Output: `OperationResult<ProjectWikiAnswerTraceResult>`. The algorithm does query plan -> retrieval -> answer -> verification -> trace. This is a runtime composition, not a trained LLM.

```csharp
        var planned = await _queryPlanningFlow.PlanAsync(BuildUserQuestion(request), ct);
        if (!planned.IsSuccess)
            return planned.MapError<ProjectWikiAnswerTraceResult>();

        var context = await _retriever.RetrieveAsync(request, planned.Value!, ct);
        if (!context.IsSuccess)
            return context.MapError<ProjectWikiAnswerTraceResult>();

        var answer = await _modelUnit.AnswerAsync(request, context.Value!, ct);
        if (!answer.IsSuccess)
            return answer.MapError<ProjectWikiAnswerTraceResult>();

        var answerValue = answer.Value!;
        var enrichedWarnings = answerValue.Warnings
            .Concat(planned.Value!.Warnings)
            .Concat(["query_plan_applied"])
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        answerValue = answerValue with { Warnings = enrichedWarnings };

        var verified = _verifier.Verify(answerValue, _evidenceIndex, request.ProjectId);
        if (verified.IsPassed)
        {
            var passedTrace = BuildTrace(request, planned.Value!, context.Value!, answerValue, verified, stopwatch, cpuStart, memoryStart, "PASS");
            return OperationResult<ProjectWikiAnswerTraceResult>.Ok(new ProjectWikiAnswerTraceResult(answerValue, planned.Value!, passedTrace));
        }
```

Source: `42.ProjectWikiDomain/ProjectLocalWikiOrchestrator.cs:58-82`.

### I. Evidence/retrieval path

`ProjectEvidenceIndex.Search(string query, int topK = 5)` looks for direct evidence and BM25, then dedupes. `WikiContextRetriever.RetrieveAsync(...)` applies context routing: missing/wrong/stale branches give an empty lexical context; the semantic-unavailable branch honestly falls into the Mode3 lexical one.

```csharp
    public AgentInfrastructure.OperationResult<IReadOnlyList<ProjectWikiEvidenceHit>> Search(string query, int topK = 5)
    {
        if (string.IsNullOrWhiteSpace(query))
            return AgentInfrastructure.OperationResult<IReadOnlyList<ProjectWikiEvidenceHit>>.Ok([]);

        var searched = _search.Search(query, Math.Max(1, topK));
        if (!searched.IsSuccess)
            return AgentInfrastructure.OperationResult<IReadOnlyList<ProjectWikiEvidenceHit>>.Fail(searched.Error, "BM25_SEARCH_FAILED");

        var directHits = FindDirectEvidenceHits(query);
        var bm25Hits = searched.Value!
            .Where(result => _recordsById.ContainsKey(result.ExternalId))
            .Select(result => new ProjectWikiEvidenceHit(
                _recordsById[result.ExternalId],
                result.Score,
                "bm25"))
            .ToArray();
```

Source: `42.ProjectWikiDomain/ProjectEvidenceIndex.cs:104-120`.

```csharp
        if (routingDecision?.Value?.RouteKind is ProjectWikiContextRouteKind.MissingEvidenceAbstention or
            ProjectWikiContextRouteKind.WrongProjectRejection or
            ProjectWikiContextRouteKind.StaleDocumentationRejection)
        {
            return OperationResult<ProjectWikiRetrievedContext>.Ok(new ProjectWikiRetrievedContext(
                ProjectWikiRetrievalMode.Mode3LexicalEvidence,
                [],
                null,
                false,
                queryPlanWarnings
                    .Concat(routingDecision.Value.Warnings)
                    .Concat(["context_routing_forced_no_answer"])
                    .Distinct(StringComparer.Ordinal)
                    .ToArray()));
        }
```

Source: `42.ProjectWikiDomain/WikiContextRetriever.cs:55-68`.

### J. The training orchestrator and the trainable-unit pipeline pattern

`ProjectWikiTrainingOrchestrator.RunAsync(string prompt, string artifactRoot, string batchId = "", string serverBaseUrl = "https://models.local", string learningDataRoot = "", CancellationToken ct = default)` validates the artifact root, the optional registry continuation gate, then routes the prompt into a concrete unit pipeline: request routing, query planning, context routing, answer composer, entity impact, answer verifier, code trace, documentation generator, stack/version, system boundary, trace aggregator.

```csharp
        var routed = _router.Route(prompt);
        if (!routed.IsSuccess)
            return routed.MapError<ProjectWikiTrainingOrchestratorResult>();

        var decision = routed.Value!;
        return decision.RouteKind switch
        {
            ProjectWikiRequestRouteKind.ProjectWikiRequestRouterTraining => FromRequestRouting(
                decision,
                await _requestRouting.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "project-wiki-request-routing-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.StackVersionTraining => FromStackAndVersion(
                decision,
                await _stackAndVersion.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "stack-version-classifier-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.SystemBoundaryMapperTraining => FromSystemBoundaryMapper(
                decision,
                await _systemBoundaryMapper.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "system-boundary-mapper-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.CrossStackBusinessFlowGraphTraining => FromCrossStackBusinessFlowGraph(
                decision,
                await _crossStackBusinessFlowGraph.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "cross-stack-business-flow-graph-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.CodeTraceTraining => FromCodeTrace(
                decision,
                await _codeTrace.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "code-trace-builder-batch-001"), serverBaseUrl, ct)),
```

Source: `42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs:133-154`.

A representative pipeline by the example of code trace:

```csharp
        var train = await _generator.BuildBatchAsync(batchId, heldOut: false, ct);
        if (!train.IsSuccess)
            return train.MapError<CodeTraceBuilderTrainingPipelineResult>();
        var trainBatch = train.Value!;

        var heldOut = await _generator.BuildBatchAsync($"{batchId}-heldout", heldOut: true, ct);
        if (!heldOut.IsSuccess)
            return heldOut.MapError<CodeTraceBuilderTrainingPipelineResult>();
        var heldOutBatch = heldOut.Value!;

        var run = await _runner.TrainAndEvaluateAsync(trainBatch.Pairs, heldOutBatch.Pairs, ct);
        if (!run.IsSuccess)
            return run.MapError<CodeTraceBuilderTrainingPipelineResult>();
```

Source: `42.ProjectWikiDomain/CodeTraceBuilderTrainingPipeline.cs:53-65`.

### K. `ProjectWikiDpoMetricRunner.TrainAndEvaluateAsync(...)`

Input: `unitId`, `batchId`, 50 training rows, 50 held-out rows, `artifactRoot`. Output: `OperationResult<ProjectWikiDpoMetricRunResult>`. The method requires exactly 50/50 rows and validates the rows before the DPO metric path.

```csharp
        if (trainingRows.Count != 50)
            return OperationResult<ProjectWikiDpoMetricRunResult>.Fail("DPO metric training batch must contain exactly 50 rows.", "DPO_TRAINING_BATCH_SIZE_NOT_50");

        if (heldOutRows.Count != 50)
            return OperationResult<ProjectWikiDpoMetricRunResult>.Fail("DPO metric held-out batch must contain exactly 50 rows.", "DPO_HELDOUT_BATCH_SIZE_NOT_50");

        var validation = ValidateRows(trainingRows.Concat(heldOutRows));
        if (!validation.IsSuccess)
```

Source: `42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs:68-75`.

#### K.1. The admission of a ProjectWiki DPO pair into the training bridge

The Prompt 10 slice for the Wiki closed the legacy deterministic product bridge:
the ordinary `ProjectWikiDpoMetricRunner.TrainAndEvaluateAsync(...)` builds the training
`DpoBatch` through `ToTrainingBatch(...)` and puts next to it an admission issued by
`DpoTrainerPairCustoms.CreateAdmitted(...)` by the raw
`ProjectWikiDpoMetricPair.Prompt` / `Chosen` / `Rejected`. Tokenization prefix
`Answer:` is needed only for the model-visible ids/masks and is not part of the fingerprint.
Held-out tokenization and pair diagnostics use the evaluation variant, therefore
their `DpoBatch.Admission = null`.

The issuer of the legacy admission is exactly `ProjectWikiDpoMetricRunner`; both sides in this
old bridge are `DpoPairSideAuthorKind.DeterministicGenerator`. This decision is
limited by the deterministic Wiki converters of the list below. It is not a
fallback for repository-owned data and must not accept a User/Local/Open/Paid
side without a separate route-specific bridge.

| # | Pipeline converter | Checked source of chosen/rejected |
|---|---|---|
| 1 | `CodeTraceBuilderTrainingPipeline.ToDpoMetricPair` | `CodeTraceBuilderDpoGenerator` deterministic C# seeds + deterministic metric signals. |
| 2 | `CrossStackBusinessFlowGraphTrainingPipeline.ToMetricRows` | `CrossStackBusinessFlowGraphDpoGenerator` deterministic system-boundary seeds + graph unit output. |
| 3 | `DocumentationGeneratorTrainingPipeline.ToDpoMetricPair` | `DocumentationGeneratorDpoGenerator` deterministic documentation units + generated/signal text. |
| 4 | `EntityImpactMapperTrainingPipeline.ToDpoMetricPair` | `EntityImpactMapperDpoGenerator` deterministic entity/evidence seeds + metric signals. |
| 5 | `NegativeDpoGeneratorTrainingPipeline.ToMetricPair` legacy path | `NegativeDpoGeneratorBatchBuilder` deterministic documentation units + negative DTO bundle output; the live repository-owned NegativeDpo route uses the separate admission path of K.3. |
| 6 | `ProjectAnswerVerifierTrainingPipeline.ToDpoMetricPair` | `ProjectAnswerVerifierDpoGenerator` deterministic verifier seeds + metric signals. |
| 7 | `ProjectWikiAnswerComposerTrainingPipeline.ToDpoMetricPair` | `ProjectWikiAnswerComposerDpoGenerator` deterministic evidence records and missing-evidence templates. |
| 8 | `ProjectWikiQueryPlanningTrainingPipeline.ToMetricPair` | `ProjectWikiQueryPlanningDpoGenerator` deterministic question seeds and query-plan templates. |
| 9 | `ProjectWikiRequestRoutingTrainingPipeline.ToDpoMetricPair` | `ProjectWikiRequestRoutingDpoGenerator` deterministic prompt seeds + router decision output. |
| 10 | `WikiContextRoutingTrainingPipeline.ToDpoMetricPair` | `WikiContextRoutingDpoGenerator` deterministic context-routing seeds and route templates. |
| 11 | `WikiTraceAggregatorTrainingPipeline.ToDpoMetricPair` | `WikiTraceAggregatorDpoGenerator` deterministic query/unit trace seeds and aggregation signals. |

> Note 31.10.2026 (executor), the converter of the trace summary, row 11
> of the table above. The source of the sides of the pair did not change: it is still a
> deterministic creator of pairs. What changed is which fields of the pair reach the
> measurement row. Before, the converter read only the number and the kind of
> defect from the pair, therefore all lessons with the same kind of defect turned into
> byte for byte one and the same row: on the measured batch 50 training lessons gave
> only 5 distinguishable rows, one per kind of defect. Now the source trace of the pair
> goes into the request, the right summary into the accepted answer, the wrong summary into the
> rejected answer. The source trace stands at the beginning of the request, because the splitting into
> tokens leaves only the first `max(8, длина контекста / 4)` words of the request (that is, the context length divided by 4)
> (48 words with the product context length of 192); if appended to the end, the
> content of the lesson would fall beyond this boundary. The template mark of a wrong
> answer `[WRONG: <вид дефекта>]` (that is, the kind of defect) is kept and stands before the appended summary,
> because the kind of defect is restored by its first occurrence, and on this
> rest the shuffling of the batch by kinds of defect and the record of the kind of defect in the
> diagnostics. The form of the gluing is taken from the working sample of a neighbour in this same project
> (the converter of the graph of the end-to-end business flow, the method of building measurement
> rows). The limitation: with the reduced context length of 16 that the
> fast checks use, the budget of the request equals 8 words and is less than the
> unchangeable introduction of the trace, therefore this edit restores the distinguishability of lessons in the eyes of the model
> at the product context length and not at the
> reduced one.

#### K.2. The JSONL files of preference training (DPO) metrics are read strictly by lines

`ProjectWikiDpoMetricRunner` saves the original pairs and `dpo-pair-diagnostics.jsonl`
as JSONL: one record is one physical line. The ordinary JSON artifacts of the measurement module
stay formatted for reading by a person, but the JSONL path uses a copy of
the same serialization settings with indents switched off. This keeps the rules of the
names of JSON fields and the converters of JSON values, does not change the original
`JsonSerializerOptions` and does not break the line-by-line reading in the training pipelines.

If the text of a pair contains a line break, it stays in the JSON value as escaped
characters and does not become a new physical line of the file. Otherwise the processing pipeline
that reads `dpo-pair-diagnostics.jsonl` through `File.ReadAllLinesAsync` and
parses every line separately receives an unfinished object and fails on its
own artifact.

Honest status: this is not a full suite and not a switching on of the trainer enforcement. After
this slice product bridges with admission = `3/5`; remaining =
CapabilityTraining + DesignConversion; protected trainer entrances remain
`0/3`.

#### K.3. NegativeDpoGenerator training now opens a repository-owned DPO dataset before the runner

The live path `ProjectWikiTrainingOrchestrator ->
NegativeDpoGeneratorTrainingPipeline` for Negative DPO no longer takes
training rows from an in-memory draft as if this were repository-owned data. For
this route the caller has to pass an explicit
`NegativeDpoGeneratorRepositoryOwnedDpoDatasetContext`: canonical repository
root, dataset version, `RepositoryOwnedDpoDatasetAddress`, the exact
`RepositoryOwnedDpoDatasetRequestIdentity` and a bounded creator delegate that is
permitted only on a clean miss.

The canonical storage address for this unit:
`training-data/dpo/dpo-dataset-creation/negative-dpo-generator/<version>/`.
On an exact hit the pipeline first opens the sealed manifest and the ordered pair files
through `RepositoryOwnedDpoDatasetResolver.OpenExistingOrCreateAndSealAsync`; the
creator delegate is not called, the held-out batch is built separately, and the downstream
runner/metric receive training rows reconstructed only from the reopened disk
bytes. On a clean miss the resolver calls the creator exactly once under its own
repository-owned reservation. The bridge checks that the creator returned exactly 50
rows before the sealer call; 49/51 rows close the path without a manifest, runner, metric and
publication. After a successful gate the shared
`RepositoryOwnedDpoDatasetManifestSealer` canonicalizes ordered manifest rows by
pair id, seals the pairs, and the resolver obligatorily reopens the manifest/pair
files. Therefore `ReopenedProjectPairsSha256` means the hash of exactly the downstream
training batch in the reopened/canonical order and not the order of the original creator array.

A corrupt manifest, a request identity mismatch, a legacy/malformed dataset or a
visible partial dataset close the path before the creator, the runner, the DPO metric and the
publication. Creator failure/cancellation do not accept a partial dataset either: an
unsealed exact dataset root is removed by the shared resolver, and the downstream does not
receive rows. The old public
`NegativeDpoGeneratorTrainingPipeline.RunOneBatchAsync(...)` is left only
as a source-compatible refusing route without a repository context; in-memory training is
available separately and is honestly named
`RunLegacyInMemoryBatchAsync(...)` for old tests.

A ProjectWiki rich pair has no separate fields for the pair id and the negative type,
therefore the bridge uses a strict JSON prompt carrier
`negative-dpo-generator-repository-owned-pair-carrier-v1`. Carrier round-trips
`pair_id`, `documentation_unit_id`, the original prompt `a`, `negative_type` and
`evidence_ids`; chosen/rejected stay ordinary sides of `DpoPair`.
Every trainable side is marked by the existing `DpoPairSideAuthorship`, without a
heuristic by text. Since the shared sealer accepts a repository-owned dataset
only with a `ExternalTeacherOutput` that matches the request identity, this bridge does not
accept deterministic/deterministic rows together with a fake Qwen provenance:
a minimum of one side must be `OpenTeacher`, its passport is taken from the same
supplied provenance, and `PaidExternalModel` is forbidden on both sides. An honest
deterministic fixture can be the chosen side; the rejected side in the repository-owned
set of this path is an open-teacher side with a matching passport. The answer text of a paid model
is not recorded in chosen/rejected and does not become a side of a pair; only
hash fingerprints of the paid-reference input are permitted in the request identity.

`ProjectWikiTrainingOrchestratorResult` for the live NegativeDpo route carries the
optional repository-owned evidence: resolution source, manifest relative path,
manifest hash and the reopened project-pair hash. This is needed so that the caller sees
which sealed dataset actually fed runner/metric, without a repeated trust in
in-memory draft.

For the DPO metric runner this route is also separate. The pipeline passes into
`TrainAndEvaluateRepositoryOwnedNegativeDpoAsync(...)` at the same time the human metric
rows and the reopened `ContinuousLearning.DpoPair` from the sealed dataset. Before
tokenization/artifact writes the runner checks: exactly 50 training rows, the ordinal
correspondence between the strict carrier -> `ProjectDocumentationDpoPair` ->
`ToMetricPair(...)` and the passed metric rows, the absence of `PaidExternalModel`, a
minimum of one `OpenTeacher` side on every training pair and the match of the
content-bound OpenTeacher passport with the pair provenance. The lease is taken through
the existing `AcquireTrainingLease(DpoPairTrainingContentAuthority.Project(...),
provenance)` and not through a deterministic helper. Legacy deterministic converters
stay on the old `TrainAndEvaluateAsync(...)`.

The model state for this same live route now has a separate explicit
repository-owned context. The canonical address of the model is built only through
`RepositoryOwnedTrainingArtifactLayout`:
`training-artifacts/models/dpo-dataset-creation/negative-dpo-generator/<model-id>/<model-version>/checkpoints/<six-digit-step>/`.
Before the first DPO mutation the runner opens the latest compatible parent through
`RepositoryOwnedModelCheckpointLoader`: what must match is runtime/config, the
topology, tokenizer, trainer, schema, compatibility key and the exact sealed DPO
manifest path/hash. A corrupt, incompatible or ambiguous parent is not an
"empty tree" and not a reason to begin from zero; the path fails before `StepMany` and before
accepted child checkpoint.

If the checkpoint tree is really absent, the first cold start is permitted
only by a typed model context with a bounded human reason. Without such a permission
the route closes before `StepMany`, runner reports and a canonical model write. With a
successful step the child checkpoint is published as N+1 through the shared
`RepositoryOwnedModelCheckpointManifestSealer`: the manifest links the exact parent
manifest path/step/weights sha+length and the exact DPO manifest path/hash. After the
seal the runner at once reopens the manifest/weights bytes and compares hash/length
before the success result. A repeated launch in the same repo/model/version chooses
this child as the latest parent and continues N+1 -> N+2, the parent is not
overwritten.

An important storage boundary: `DpoTrainer` does not receive the canonical checkpoint
directory. It writes its `policy_step_*`, `metrics_step_*` and the reservation sidecar
only into the scratch folder of the concrete metric run under `artifactRoot/dpo-runs/...`.
The canonical folder
`training-artifacts/models/.../checkpoints/<six-digit-step>/` appears only
in the final shared seal and contains the accepted `weights.bin` + `manifest.json`.
Therefore a cancellation after one or several `StepMany` mutations can leave
scratch evidence of the run but cannot leave an accepted child model in the
repository.

A Failure/cancel/publication-gate failure creates no accepted child: without a sealed
`weights.bin` + `manifest.json` in the canonical checkpoint directory there is no result of the
model continuation. For the repository-owned route the final
`project-wiki-dpo-metric-summary.json` is not written after the seal: this is deliberate,
so that after an accepted checkpoint not a single fallible/cancellable
operation stays that could turn a successful publication into a false failure. The final
proof is the canonical model evidence in the result of the orchestrator and the sealed
manifest/weights on disk. `training-artifacts/` stays wholly visible to Git;
lock/tmp/log/bin/obj/TestResults and the model weights under this tree must not
fall under ignore. If a future runtime needs a disposable cache, it has to
live outside `training-artifacts/`.

The honest status of this slice: a real Qwen/Ollama, the network,
a production training, a fresh clone or a publication of real product weights were not launched here.
The focused tests use small fake/test weights and tiny deterministic
fixtures only for a mutation-sensitive check of the lifecycle; these bytes are not
a claim of a really trained NegativeDpoGenerator model.

### L. Manifest publication

`CodeTraceBuilderManifestPublisher.PublishAsync(...)` requires a passed training result, writes a local policy/tokenizer/manifest and then uses the model-server repository/locator. This is an asset publication pattern, not a proof of production remote inference.

```csharp
        var trainingRunId = $"code-trace-builder-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}";
        var runRoot = Path.Combine(artifactRoot, CodeTraceBuilderUnit.UnitId, trainingRunId);
        Directory.CreateDirectory(runRoot);
        var policyPath = Path.Combine(runRoot, "policy.bin");
        var tokenizerPath = Path.Combine(runRoot, "tokenizer.json");
        var manifestPath = Path.Combine(runRoot, "generated_capability_manifest.json");
        await File.WriteAllTextAsync(policyPath, JsonSerializer.Serialize(new
        {
            unit_id = CodeTraceBuilderUnit.UnitId,
            kind = "code_trace_builder_policy_state",
            training_result = trainingResult,
            created_at_utc = DateTimeOffset.UtcNow
        }, JsonOptions), ct);
```

Source: `42.ProjectWikiDomain/CodeTraceBuilderManifestPublisher.cs:48-60`.

### M. `BootstrapOrchestrationUnits`

Bootstrap units implement `ILogicalUnit` wrappers around the old deterministic logic. They are useful as a support/start point for training but are not a trained orchestration.

```csharp
        // Build the intent using the same Regex logic as the original BuildIntent method.
        var intent = BuildIntent(request.Input);

        // Wrap the result in the LogicalUnitResult envelope required by ILogicalUnit.
        var result = new LogicalUnitResult<TaskOrchestrationIntent>(
            UnitId: request.UnitId,
            UnitRole: "intent-builder",
            DomainTag: request.DomainTag,
            Output: intent,
            Confidence: 1.0, // Bootstrap units are deterministic — confidence is always 1.
```

Source: `42.ProjectWikiDomain/BootstrapOrchestrationUnits.cs:32-41`.

## 4. Hierarchy and status

| Level | What D42 has | Honest status |
|---|---|---|
| `ILearningMachine<TDomain>` | `OrchestrationPlanMachine : ILearningMachine<OrchestrationPlanDomain>` | A real trainable machine with a checkpoint export/import and runtime generation. |
| `ILogicalOrchestrator` | `OrchestrationPlanOrchestrator`, `ProjectLocalWikiOrchestrator` | The orchestrators wrap the machine/wiki path but do not themselves prove the quality of the model. |
| `ILogicalFlow` | `ProjectWikiQueryPlanningFlow` and related adapters | Deterministic/planned flow infrastructure. |
| `ILogicalUnit` | project wiki units and bootstrap units | Some units are trainable-adjacent through the pipeline; bootstrap units are deterministic support. |
| Product asset lifecycle | DPO runner + publishers + registry | There is a pattern generator -> runner -> metric -> publisher/manifest; readiness requires load/use/continue evidence. |

## 5. Tests and the QA mapping

The tests were read but were not launched in this documentation subphase.

| Test file | What it covers | What it does not prove |
|---|---|---|
| `Tests/OrchestrationPlanTests.cs` | Fresh vs trained machine, learned grounding, Mode2/Mode3 routing, checkpoint export/import/resume, no runtime `FlowReferenceDetector`, removed flow contracts. | Does not prove the quality of all real human prompts outside the fixtures. |
| `Tests/ProjectWikiDomainTests.cs` | Evidence index, lexical fallback, query planning, training runners/pipelines, manifest publishing patterns, project wiki orchestrator metrics. | Local/temp artifacts are not equal to a production deployment; the tests were not launched now. |

```csharp
    public async Task FreshUntrainedMachine_DoesNotGroundFlow33()
    {
        var result = await new OrchestrationPlanMachine().GeneratePlanAsync("flow 33");
        Assert.NotEqual(GenerationRouteMode.LearnedFlowGrounding, result.Value!.RouteMode);
        Assert.Null(result.Value.FlowGrounding);
        Assert.DoesNotContain("LEARNED_FLOW_GROUNDING_PLAN", result.Value.PlanText);
    }

    [Fact]
    public async Task TrainedMachine_FixtureFlow33ProducesLearnedStructure()
    {
        var result = await (await TrainedMachineAsync()).GeneratePlanAsync("flow 33");
        Assert.Contains("LEARNED_FLOW_GROUNDING_PLAN", result.Value!.PlanText);
        Assert.Equal("FLOW-33", result.Value.FlowGrounding!.FlowRef);
```

Source: `Tests/OrchestrationPlanTests.cs:400-413`.

```csharp
        var result = await orchestrator.Value!.RunAsync(new LogicalOrchestratorRequest(
            "run-project-wiki",
            ProjectLocalWikiOrchestrator.ScenarioId,
            "Document how Campaign.GetCampaignName works and where it is located.",
            new LogicalExecutionFlags(),
            new Dictionary<string, object>
            {
                ["allow_semantic"] = false,
                ["top_k"] = 2
            }));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal("PROJECT_WIKI_ANSWER_READY", result.Value!.OverallVerdict);
        Assert.Equal(ProjectLocalWikiOrchestrator.FlowId, result.Value.SelectedFlowId);
        Assert.Equal("askapediaweb", result.Value.FlowResult.Metrics["project_id"]);
        Assert.Equal("Mode3LexicalEvidence", result.Value.FlowResult.Metrics["retrieval_mode"]);
        Assert.Equal("1", result.Value.FlowResult.Metrics["citation_accuracy"]);
```

Source: `Tests/ProjectWikiDomainTests.cs:1812-1828`.

## 6. Anti-false-done

- A JSON report, a manifest, a static checker, a smoke report, a fixture-only probe, a deterministic bootstrap or a corpus audit must not be accepted as a finished trained unit.
- `FlowReferenceDetector` must not be described as runtime grounding.
- `PromptFlowIndex`, `_flowIndex`, `FlowIndexRef`, `RetrievalSource`, `KnownFlowRetrieval` are not the current runtime logic.
- `BootstrapOrchestrationUnits` is a deterministic bootstrap/support, not a trained orchestration.
- `ProjectWikiDpoMetricRunner` and metric files are useful, but product readiness requires downstream load/use/continue evidence.
- BM25/direct evidence search is source-grounded retrieval, not a semantic authority.
- Manifest/locator/checkpoint are parts of an asset lifecycle, but readiness requires a fresh load and a use in the target path.

## 7. The final status of D42

`42.ProjectWikiDomain` contains a real trainable `OrchestrationPlanMachine` with a checkpoint state, learned flow grounding (`PromptFlowGroundingModel`) and KNN memory (`OrchestrationKnnStore`). There is also a project wiki runtime path and many trainable-unit pipeline patterns. A considerable part of the project stays deterministic helpers, corpus/audit utilities, bootstrap wrappers, local reports and template/composition logic. They must not be called a ready trained semantic system without separate runtime/load/use/evaluation evidence.

## 8. Record of 2026-11-02 — a false alarm about mixing scales in the reduction over pairs, closed by a proof

**What was checked.** The recorded suspicion: in the reduction of the readings over pairs
(`42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs`, lines 662–666)
values of different scales are added, weighted with unweighted, and the result is
a number that nobody computed. The production code as a result is **not changed by a single byte**.

**The answer: the suspicion is wrong. There is no mixing.** This is proven by a chain of measurements
and not by consent.

1. **One batch of a pair is exactly one pair.** The tensors of the batch are declared with the shape
   `TensorShape(1, contextLen)` (the lines of building the batch in the runner), and this is
   directly confirmed by the comment of the declaration `DpoBatch`: "Token IDs: [1, T]".
2. **The group step of the trainer divides by the number of batches**, that is, by the number of pairs of the
   mini-batch (`11.DPO/DpoTrainer.cs`, `StepMany`: `Loss = lossSum / count`,
   where `count = batches.Count`). So the field of the summary carries an **average over pairs**
   and not a sum.
3. **The weight of a pair does not enter the loss at all.** The objective
   (`ObjectiveTerms(DpoBatch batch, float margin)`) depends only on the margin and the
   version of the material; `DpoBatch` itself has **not a single** weight field (a sweep over the
   word gave zero). Therefore a "weighted" term does not exist in this sum.
4. **Hence the arithmetic of the reduction is exact**: the sum of the products of the batch average by
   the number of its pairs, divided by the total number of pairs, is identically equal to the simple
   average over all pairs. Measured on a reachable shape to the fifteenth digit.
5. **The early return of the trainer on one batch is consistent**: a single step
   returns the same values (the loss as it is, the accuracy as one or zero, the
   margin as it is), that is, exactly what the group formula would give with one
   pair.

**Weighting by the number of pairs is a protection AGAINST mixing and not its source.** On
uneven mini-batches it is exactly what makes the result exact: an unweighted average of
averages on a set of 47 pairs deviates by five hundredths. The author did this
right.

**The reachability of the protective branches is measured: they are dead.** A training batch has to
contain exactly 50 rows (`SnapshotExactlyFiftyRows`, the refusal
`DPO_TRAINING_BATCH_SIZE_NOT_50`), there is no selection at the tokenization, the size of a
mini-batch equals 5. So exactly 10 mini-batches of 5 pairs and not a single short one.
Hence: `Math.Max(1, …)` in the denominator never fires; the protection of empty
summaries never fires; the early return of the trainer on one batch is unreachable from this
runner. None of the three can replace a measurement by a number, that
is, the illness "a zero instead of an absence" cured in the training module is absent here
even in embryo.

**The sum of the processor time: a reverse operation, the remainder is measured.** Line 666
multiplies the share of the load by the number of cores, while the computation of the share inside divides by the same
number. This is a reverse operation: identical in real arithmetic, in
double-precision arithmetic up to rounding, and the remainder is measured by a number (on the
checked sets, including a spread of values of six orders, it turned out to be
**exactly zero**). The word "exact" is not used in the conclusion: floating arithmetic has no byte-for-byte
equality. **The only real irreversibility** is the
cut from below by zero: a negative difference of the processor time counter
is lost irretrievably, and the restored sum in such a run will be understated.
This is named and not passed over in silence.

**A separate finding NOT closed by this record: the name of the field lies about its meaning.**
The fields `FinalLoss`, `FinalAccuracy`, `FinalRewardMargin` of the record
`ProjectWikiDpoMetricRunResult` are called "final" but contain an **average over
all steps of all epochs** and not the final state of the training. This is the same illness as a
zero instead of an absence: the reader is deceived not by the absence of a number but by its
name.

**The direction of the lie is named.** The average over all steps looks **worse** than the final
state if the training improves (the early untrained steps pull the average
down), and **better** than the final one if the training falls apart (a good beginning pulls the
average up). The second direction is the dangerous one: a run that ended below the threshold
can pass the threshold by the average.

**The circle of readers is measured, and it is not empty: the numbers reach decisions.** The threshold of the
publication of the manifest
(`CrossStackBusinessFlowGraphManifestPublisher.cs:84`: a refusal with
`FinalAccuracy < 0.75 || HeldOutAccuracy < 0.75 || FinalRewardMargin <= 0`); two
thresholds of the training pipeline
(`CrossStackBusinessFlowGraphTrainingPipeline.cs:197–198` and `336–337`:
`FinalAccuracy >= 0.75 && FinalRewardMargin > 0`); the integrity fingerprint of the batch
(`CrossStackBusinessFlowGraphBatchIntegrity.cs:134–136`); and the report of the training
orchestrator. So the harm here is **direct and more urgent** than in the case of the
training report analyzed earlier, where there were no readers at all. A historical trace of this is already
recorded in the plan of the origin of the code trace: for one arm the average
`finalAccuracy` corresponded to 23 of 50, while the final diagnostic of the pairs
gave 22 of 50: the average is **above** the final state, that is, exactly the dangerous
direction.

The edit is not made by this record: four production places read the name of the field, and a change of the
meaning of the threshold is a product decision and not a repair of a diagnostic. It is taken out
as a separate row of work.

> Note 02.11.2026 (executor): the finding above is CLOSED by an edit of the code. The text of the
> finding is left as it is and is read as historical: it describes the state
> before this edit. The current verdict is below.
>
> **What the code does now.** The published final fields carry one measurement of the
> FINAL trained state: after leaving the training loop the training
> set of fifty rows is measured once by the same evaluation by which the
> deferred sample is already measured, and the result goes straight into the final fields.
> The averages over the whole trajectory of the training did not disappear: they moved into three new
> separate fields of trajectory averages and stayed available as a diagnostic of the course of the
> training. The names of the three public final fields did not change, the thresholds did not
> change: seventy-five hundredths and "strictly greater than zero" are carried over
> without a change.
>
> **Where this is done.** The computation is divided in one named place inside the
> calculator of preference training metrics (the method of building the published metrics
> in the file `42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs`); the measurement of the final
> checkpoint is added next to the already existing measurement of the deferred
> sample; the new fields of averages are declared in the record of the result
> (`42.ProjectWikiDomain/ProjectWikiDomainModels.cs`).
>
> **An asymmetry that the finding did not have.** The triple over the deferred sample was a final
> measurement even before the edit: its measurement stands AFTER the training loop. Only the
> triple over the training set was wrong, therefore the edit touched three fields
> and not six.
>
> **A second, more dangerous hole found during this edit and also closed.**
> Three threshold expressions (one in the publisher of the manifest and two in the training
> pipeline) handled an UNMEASURED value differently, and none was
> right in all cases. This is measured by a run of the acceptance and not assumed.
>
> The publisher of the manifest refused by the condition "below the threshold". Both for a not-a-number and
> for an infinity such a comparison is false, therefore no refusal happened IN ANY
> of the checked cases, and further went the record of the weights, the record of the manifest, the
> upload and the registration. Leaky was exactly the gate that calls itself, in its own
> comment, the protection at the last door, and the hole stood AFTER the
> check of the authority and the verdict but BEFORE the first file.
>
> The training pipeline permitted by the reverse condition "not below the threshold" and behaved
> differently: on a not-a-number the comparison is false, and it refused RIGHTLY, while on an
> infinity it is TRUE, because an infinity is greater than any threshold, and
> it also let the publication through. That is, in the case of an infinity BOTH
> former places were wrong and not one. The first edition of this note claimed that the
> pipeline refused rightly on any unmeasured value; this was inexact,
> and a run of the acceptance caught the inexactness, therefore the wording is corrected here by the
> fact. Now the rule is recorded once
> (`42.ProjectWikiDomain/ProjectWikiDpoPublicationMetricGate.cs`), both places
> read it, and an unmeasured value refuses in the same way and with a separate
> understandable refusal code, distinguishable from "did not reach the threshold". The historical code of the
> refusal by the threshold is kept verbatim.
>
> **What it became later: fourteen doors ask the rule and not two places.**
> The paragraph above is left as history and is not rewritten; the current fact is added here.
> The rule of being measured is raised to a publicly available rule of the publication door itself
> (`42.ProjectWikiDomain/ProjectWikiDpoPublicationMetricGate.cs`), and
> fourteen acceptance doors in four files ask it: the pipeline of code traces
> (`CodeTraceBuilderTrainingPipeline.cs`, six doors), the pipeline of negative
> examples (`NegativeDpoGeneratorTrainingPipeline.cs`, five), the pipeline of
> query planning (`ProjectWikiQueryPlanningTrainingPipeline.cs`, three) and
> the publication door itself. Each one asks whether the value is measured BEFORE the comparison with the threshold,
> the reason "the number is not measured" is distinguishable everywhere from "below the threshold", and the values of the
> thresholds and the strictness of the comparisons did not change in any place.
>
> **The first boundary: what exactly passed silently.** A "not-a-number" and a
> plus infinity passed silently. A minus infinity was caught by the former comparisons themselves,
> because "minus infinity is below the threshold" is true; but they called it "below the
> threshold" and thereby sent a person to improve the model instead of repairing the measurement.
> The contribution of the edit for this case is its own human reason and not the refusal itself.
>
> **The second boundary: a finite nonsense stays uncaught.** The rule
> rejects exactly a "not-a-number" and both infinities. The range is not checked anywhere,
> therefore a finite value of the order of 1e308, including the accuracy on the deferred
> sample, which by meaning has to lie between zero and one, is considered
> measured and passes the threshold. This is recorded as a separate row in the registry of
> required changes
> (`docs/plans/replanning-possible-diffs/required-changes.md`) as a decision of the
> owner: a check of the range changes the meaning of the acceptance.
>
> **By what this is proven and by what it is not.** The sensitivity is proven by an oracle of corruption:
> the check of the refusal of the acceptance door on an unmeasured number
> (`Tests/ExperimentFixes/PublicationGateMeasuredRuleRejectsNonFiniteMetricsTests.cs`)
> gives 25 passes with the rule whole and 12 failures when the check of infinity is intentionally
> removed from the rule; the outputs of the runs are saved next to it
> (`Tests/ExperimentFixes/run-nonfinite-doors-gate-*.txt`). That all
> fourteen doors ask the rule before the comparison with the threshold is NOT
> proven by a run: to reach these doors a full training run of the pipeline is needed,
> which was not part of that piece of work; this layer is proven by a diff and the
> compiler.
>
> **The first consequence: the identity fingerprint of NEW runs will change.**
> The integrity fingerprint of a batch takes these three numbers into the hash
> (`42.ProjectWikiDomain/CrossStackBusinessFlowGraphBatchIntegrity.cs`,
> lines 134–136). The numbers became different, so the hash of new runs will become
> different. This is expected and is not a breakage: the fingerprint is computed on the fly from the
> record of the result, and the producer and the checker use one and the same
> function, therefore no divergence arises between them. The hashes already published
> are history: they are not recomputed, not rewritten and not "corrected".
> The new fields of trajectory averages are deliberately NOT added to the hash: they
> are computed from the summaries over the training steps, and the hash already covers the summaries, therefore the
> addition would be redundant.
>
> **The second consequence: the MEANING of twelve places of the report of the training orchestrator changes
> without a change of the code.** The report of the orchestrator
> (`42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs`) twelve times
> carries these three numbers over into the fields of its result (the loss, the accuracy and the
> preference margin over the training). Not one of these lines was edited, but
> the value in them is now another one: before, the trajectory average was printed,
> now it is a measurement of the final state. A change of meaning without a change of code is more dangerous
> for the reader than a change of code, therefore it is named here directly.
>
> **The boundary of the assertion.** The acceptance checks prove the logic of the decision and the
> meaning of the fields: which number gets into the published fields and which decision
> the common publication door makes in three cases: a degraded trajectory
> (the publication is rejected), a grown trajectory (the publication is permitted), an
> unmeasured value (a refusal with a distinguishable reason). The end-to-end chain inside the
> publisher of the manifest is NOT checked by the acceptance and is established by reading the code:
> the check of the authority and the source stands on lines 73–81, that is, before the
> metric threshold on line 84, and rejects any batch that a test
> is able to build. This protection was not weakened for the sake of being reachable by a test.
> The quality of the trained model is neither proven nor claimed by this edit:
> what was corrected is WHAT is measured and not how good the model is.

**By what this is NOT proven.** The training was not launched, real numbers of a run were not
taken: the **arithmetic** of the reduction is proven and not the quality of a trained model.
The native acceptance of the platform was not executed: `NOT_EXECUTED` and not `PASS`. This piece adds no acceptance
check, and this is not an omission: there is no edit, and a check
that would pass both before and after is not an acceptance. The checked program
(`Tests/ExperimentFixes/oracle-wiki-metric-pair-weighted-sum.ps1`, 35 comparisons,
exit 0) proves the arithmetic and **its own sensitivity**: it catches two introduced
corruptions, and the condition under which one of them is indistinguishable is named and measured by
a separate panel.
