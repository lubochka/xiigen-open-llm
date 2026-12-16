# 23.SemanticCompilerAdapter — implementation documentation

## 0. A short map for Luba

`23.SemanticCompilerAdapter` is an adapter between the semantic compiler projects (`12.SemanticCompiler`, `29.SemanticCompiler`) and the logical infrastructure from `00.Core`/`21.AgentInfrastructure`. It takes a user prompt or an already compiled `DevelopmentPromptCompilation` and turns it into canonical text, a predicate vector, a domain classification or attributed segment documents. There are two `ILogicalUnit` inside: `DomainClassifierUnit` and `AttributedSegmentRouter`; they help the logical orchestrator layers receive a typed output and not a raw string. Important: this is not a project-level `ILearningMachine`, not a full runtime semantic compiler and not a proof of a trained model; the larger part of the behaviour is deterministic/helper, while `Train(...)` of the classifier trains a local in-memory `RouteClassifier` without a export/import/manifest/fresh-load lifecycle.

## 1. A simple UML for draw.io

```mermaid
classDiagram
    class SemanticTeachingPromptCompiler {
      +Compile(prompt)
      +BuildCanonicalPromptText(compiled)
      +BuildTokenizerSeedText(compiled, canonicalText)
    }
    class TrainingVectorBuilder {
      +Build(compiled)
      +BuildVector(roots, predicates, prompt, rootVocab)
      +PredicateSlotFor(predicate)
    }
    class DomainClassifierUnit {
      +Train(examples)
      +Classify(request)
      +ExecuteAsync(request, cancellationToken)
    }
    class ContextPacketReader {
      +Read(metadata)
      +TryReadDomain(metrics, domain)
      +TryReadConfidence(metrics, confidence)
    }
    class AttributedSegmentRouter {
      +Route(segments, metadata)
      +ExecuteAsync(request, cancellationToken)
    }
    class ExpressionCompletionCore {
      +Train(completeExpressions)
      +Normalise(value)
      +Lookup(partial)
    }
    class SemanticCompilerAdapterProject {
      ProjectReference 00.Core
      ProjectReference 12.SemanticCompiler
      ProjectReference 29.SemanticCompiler
    }

    SemanticTeachingPromptCompiler --> TrainingVectorBuilder : compiled prompt -> teaching vector
    DomainClassifierUnit --> ContextPacketReader : metadata/prior context -> context signals
    DomainClassifierUnit --> TrainingVectorBuilder : predicate ids -> slots
    AttributedSegmentRouter --> DomainClassifierUnit : segment text/predicates -> domain
    ExpressionCompletionCore --> ExpressionCompletionCore : complete rows -> lookup memory
    SemanticCompilerAdapterProject --> SemanticTeachingPromptCompiler : project wiring
    SemanticCompilerAdapterProject --> DomainClassifierUnit : logical-unit wiring

    note for SemanticTeachingPromptCompiler "FULL\nBuilds the canonical prompt, the tokenizer seed and the vector for teaching/training texts."
    note for TrainingVectorBuilder "FULL\nDeterministically encodes roots, predicates, the domain slot and the prompt length into vector[60]."
    note for DomainClassifierUnit "PARTIAL/ADAPTER\nILogicalUnit; keyword/predicate/context classifier, optional in-memory Train path."
    note for ContextPacketReader "FULL\nReads only typed ContextSignals/metadata keys; not reflection over project 21."
    note for AttributedSegmentRouter "FULL/ADAPTER\nRoutes compiled segments through the classifier, an existing domain can override."
    note for ExpressionCompletionCore "FULL FOR EXACT MEMORY\nCreates a lookup by expression partial; an unseen partial honestly abstains."
    note for SemanticCompilerAdapterProject "FULL WIRING\nRefers to 00.Core, 12.SemanticCompiler, 29.SemanticCompiler."
```

| Node | What it does | Status | Where it lives |
|---|---|---|---|
| `SemanticTeachingPromptCompiler` | Translates a prompt into the canonical representation for the teaching/training side | ✅ Full | `23.SemanticCompilerAdapter/SemanticTeachingPromptCompiler.cs` |
| `TrainingVectorBuilder` | Builds a fixed-width vector from predicates, domain hints and normalized roots | ✅ Full deterministic helper | `23.SemanticCompilerAdapter/TrainingVectorBuilder.cs` |
| `DomainClassifierUnit` | Classifies the domain by the prompt, predicates and context; implements `ILogicalUnit` | ⚠️ Partial: the logical unit works, the trained path is in-memory only | `23.SemanticCompilerAdapter/DomainClassifierUnit.cs` |
| `ContextPacketReader` | Reads safe context signals from metadata/object without reflection | ✅ Full helper | `23.SemanticCompilerAdapter/ContextPacketReader.cs` |
| `AttributedSegmentRouter` | Divides a compiled prompt into segment documents and assigns domain/confidence/evidence | ✅ Full adapter unit | `23.SemanticCompilerAdapter/AttributedSegmentRouter.cs` |
| `ExpressionCompletionCore` | Does an exact lookup completion by the normalized left part of an expression | ✅ Full exact-memory helper | `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs` |
| `SemanticCompilerAdapterProject` | Assembles the adapter assembly and the project references | ✅ Full wiring | `23.SemanticCompilerAdapter/SemanticCompilerAdapter.csproj` |

### 1.1 Simulations for every UML connection

| Link | Example input | What happens | Expected result | What is forbidden to accept as the result |
|---|---|---|---|---|
| `SemanticTeachingPromptCompiler -> TrainingVectorBuilder` | Prompt: `fix the null ref in Angular service` | The compiler builds `DevelopmentPromptCompilation`, then the vector builder encodes predicates/domain/roots | `TeachingVector.Length == 60`, the canonical text contains `semantic_domain:` and `semantic_stack:` | The vector must not be considered a proof of a trained model |
| `DomainClassifierUnit -> ContextPacketReader` | `PriorContext = ContextSignals(PriorDomains=[BUG], confidence=0.93)` | The classifier reads typed signals, raises the confidence when the domain matches | `UsedContext=true`, the evidence includes `context_domain_match`/`context_prior_confidence` | A context boost is not a human approval or a runtime truth |
| `DomainClassifierUnit -> TrainingVectorBuilder` | Predicate ids `["IMPLEMENT", "TEST"]` | `EncodePredicateProfile` converts the ids into numeric slots | The sorted slots `[5,6]` are returned | A slot mapping is not a semantic training asset |
| `AttributedSegmentRouter -> DomainClassifierUnit` | Segment `fix crash`, predicates `["IMPLEMENT"]` | The router calls the classifier for every segment, but an existing domain can override | The segment receives `Domain.BUG` or the given existing domain | The router does not train the classifier and does not do product reasoning |
| `ExpressionCompletionCore -> ExpressionCompletionCore` | Corpus `Revenue - Cost = Profit`, query `Revenue - Cost =` | Train builds a lookup by the normalised partial, Lookup returns the completion | `(Matched=true, Completion="Profit")` | An exact lookup is not a general algebra model |
| `SemanticCompilerAdapterProject -> SemanticTeachingPromptCompiler` | Build adapter project | `.csproj` connects `29.SemanticCompiler` | The compiler can use `DevelopmentPromptCompiler` | A project reference does not prove a runtime integration |
| `SemanticCompilerAdapterProject -> DomainClassifierUnit` | Logical unit consumer references assembly | `.csproj` connects `00.Core` | `DomainClassifierUnit` can implement `ILogicalUnit<...>` | The presence of an interface does not make the project `ILearningMachine` |

## 2. Algorithms without code in plain language

### 2.1 Reading the context packet

An analogy: `ContextPacketReader` is a secretary who reads only a card with signals prepared in advance and does not climb into a foreign system through reflection.

| Field | Value |
|---|---|
| Class | `ContextPacketReader` |
| Method/function | `Read(IReadOnlyDictionary<string, object>? metadata)`, `Read(object? contextPacket)`, `TryReadDomain(...)`, `TryReadConfidence(...)` |
| File and line | `23.SemanticCompilerAdapter/ContextPacketReader.cs:28`, `23.SemanticCompilerAdapter/ContextPacketReader.cs:44`, `23.SemanticCompilerAdapter/ContextPacketReader.cs:51` |
| Input parameters/DTO | Metadata dictionary; the keys `context.signals`, `context.packet`, `domain.label`, `domain.confidence` |
| Output DTO/result | `ContextSignals(PriorDomains, CompletedSubPhases, ActiveKnowledgeEdges, PriorConfidenceMap)` or parsed values |
| Status | ✅ Full deterministic helper |

The steps of the current algorithm:

1. If the metadata are `null`, `ContextSignals.Empty` is returned.
2. If there is the key `context.signals`, a typed object is read through `Read(object?)`.
3. Otherwise the legacy/transitional key `context.packet` is checked.
4. A raw packet is not parsed by reflection; only `ContextSignals` is accepted.
5. `TryReadDomain` and `TryReadConfidence` separately read string metrics.

What it does NOT do: it does not read the project 21 contracts through reflection, does not validate a runtime truth, is not a permission/approval gate.

### 2.2 Domain classification

An analogy: `DomainClassifierUnit` is like a dispatcher who first looks at the trained card of predicates, then at explicit words such as `fix`, then at the context from the previous step, and only after this sets label/confidence.

| Field | Value |
|---|---|
| Class | `DomainClassifierUnit` |
| Method/function | `Classify(DomainClassifierRequest request)`, `Train(IReadOnlyList<(int[] Predicates, Domain Domain)> examples)`, `ExecuteAsync(LogicalUnitRequest<DomainClassifierRequest> request, CancellationToken cancellationToken)` |
| File and line | `23.SemanticCompilerAdapter/DomainClassifierUnit.cs:95`, `23.SemanticCompilerAdapter/DomainClassifierUnit.cs:59`, `23.SemanticCompilerAdapter/DomainClassifierUnit.cs:37` |
| Input parameters/DTO | `DomainClassifierRequest(Prompt, Predicates, DevelopmentPredicateIds, PipelinePredicates, NormalizedText, CompilerDomain, PriorContext, Metadata)` |
| Output DTO/result | `DomainClassification(Label, Confidence, Evidence, UsedContext)` or `LogicalUnitResult<DomainClassification>` |
| Status | ⚠️ Partial: there is a `ILogicalUnit` path; `Train` is in-memory, without a persisted model lifecycle |

The steps of the current algorithm:

1. If there is no prompt and there are no predicates, returns `Domain.UNKNOWN`, confidence `0.20`, evidence `empty_prompt`.
2. `ClassifyBaseDomain` tries the trained predicate K-NN path if `_trained=true` and there are predicates.
3. If the trained path did not work, the direct question and runtime failure keyword signals are checked.
4. If there are predicates but the classifier is not trained, a deterministic predicate affinity is used.
5. Otherwise the keyword fallback from the semantic compiler is called.
6. The confidence is computed by the amount of keyword evidence, then corrected by K-NN/path/context.
7. The context can raise the confidence when the domain matches or lower it on a shift; the result is clamped `0.20..0.99`.

What it does NOT do: it does not export/import a model, does not save a checkpoint, does not prove a trained product model, does not replace `ILearningMachine`.

### 2.3 Routing attributed segments

An analogy: `AttributedSegmentRouter` is an editor who takes several paragraphs of one task, puts a domain label on every paragraph and gathers cards for the downstream flow.

| Field | Value |
|---|---|
| Class | `AttributedSegmentRouter` |
| Method/function | `ExecuteAsync(LogicalUnitRequest<DevelopmentPromptCompilation> request, CancellationToken cancellationToken)`, `Route(IReadOnlyList<AttributedSegmentInput> segments, IReadOnlyDictionary<string, object>? metadata)` |
| File and line | `23.SemanticCompilerAdapter/AttributedSegmentRouter.cs:34`, `23.SemanticCompilerAdapter/AttributedSegmentRouter.cs:70` |
| Input parameters/DTO | `DevelopmentPromptCompilation` or `AttributedSegmentInput(SegmentId, Text, PredicateIds, ExistingDomain)` |
| Output DTO/result | `AttributedSegmentDocument[]` or `LogicalUnitResult<AttributedSegmentDocument[]>` |
| Status | ✅ Full adapter unit |

The steps of the current algorithm:

1. `ExecuteAsync` respects cancellation and returns `CANCELLED`.
2. If the compilation has 0-1 segments, one synthetic segment is built from the whole prompt.
3. If there is more than one segment, every compiled segment receives a deterministic id `${RunId}-segment-N`.
4. `Route` calls `DomainClassifierUnit.Classify(...)` for every segment.
5. If `ExistingDomain` is given and is not `UNKNOWN`, it overrides the classifier label.
6. An array of documents is returned, and the confidence of the result equals the minimum confidence among the segment documents.

What it does NOT do: it does not train the classifier, does not sew a full orchestration plan together, does not prove the correctness of routing in a host.

### 2.4 Expression completion exact-memory

An analogy: this is a small dictionary of formulas: if there was the line `Revenue - Cost = Profit` before, the question `Revenue - Cost =` will return `Profit`; if there was no such left part, it is honestly silent.

| Field | Value |
|---|---|
| Class | `ExpressionCompletionCore` and `ExpressionCorpusBuilder` |
| Method/function | `Train(IReadOnlyList<string> completeExpressions)`, `Lookup(string partial)`, `Normalise(string value)`, `ExtractPairs(...)` |
| File and line | `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs:54`, `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs:91`, `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs:67` |
| Input parameters/DTO | Complete expression rows; example `Revenue - Cost = Profit`; query partial `Revenue - Cost =` |
| Output DTO/result | `ExpressionCompletionCore?`, `(bool Matched, string? Completion)` |
| Status | ✅ Full exact-memory helper |

The steps of the current algorithm:

1. `ExtractPairs` skips empty lines, lines without `=`, an empty left or right part.
2. `Train` builds a dictionary: normalized partial -> completion.
3. `Normalise` cleans brackets/stars/placeholders, brings operators to spaces, collapses whitespace, lowercases.
4. `Lookup` returns `(false,null)` for an empty partial.
5. Otherwise a lookup by the exact normalized key.

What it does NOT do: it does not generalize mathematics, does not derive new formulas, is not a neural expression model.

### 2.5 Building the training vector

An analogy: `TrainingVectorBuilder` turns a prompt into a fixed questionnaire of 60 cells: the first cells are for predicate signals, then the domain slot, then the roots, the last cell is a simple complexity signal.

| Field | Value |
|---|---|
| Class | `TrainingVectorBuilder` |
| Method/function | `Build(DevelopmentPromptCompilation compiled)`, `BuildVector(string[] roots, string[] predicates, string prompt, IReadOnlyDictionary<string,int> rootVocab)`, `PredicateSlotFor(string predicate)` |
| File and line | `23.SemanticCompilerAdapter/TrainingVectorBuilder.cs:20`, `23.SemanticCompilerAdapter/TrainingVectorBuilder.cs:72`, `23.SemanticCompilerAdapter/TrainingVectorBuilder.cs:149` |
| Input parameters/DTO | Compiled prompt with `DevelopmentPredicateIds`, `PipelinePredicates`, `NormalizedText`, `Domain`; root vocabulary |
| Output DTO/result | `float[60]` |
| Status | ✅ Full deterministic vector helper |

The steps of the current algorithm:

1. Assembles the vector text from predicates, normalized text, pipeline predicates and `semantic_domain`.
2. Normalizes the roots from the text.
3. Expands the predicates through `PredicateNamesForRoot`.
4. Creates a root vocabulary of a maximum of 32 roots.
5. `BuildVector` increases the predicate slots, sets one domain slot, adds root counts and the complexity marker `1` or `2`.

What it does NOT do: the vector is not a trained embedding; this is a hand-built feature vector.

### 2.6 Compiling a semantic teaching prompt

An analogy: this is a translator from a human phrase into a training card: the raw prompt stays for the trace, while the model/training side receives the canonical text, the tokenizer seed and the vector.

| Field | Value |
|---|---|
| Class | `SemanticTeachingPromptCompiler` |
| Method/function | `Compile(string prompt)`, `BuildCanonicalPromptText(DevelopmentPromptCompilation compiled)`, `BuildTokenizerSeedText(DevelopmentPromptCompilation compiled, string? canonicalText)` |
| File and line | `23.SemanticCompilerAdapter/SemanticTeachingPromptCompiler.cs:19`, `23.SemanticCompilerAdapter/SemanticTeachingPromptCompiler.cs:35`, `23.SemanticCompilerAdapter/SemanticTeachingPromptCompiler.cs:47` |
| Input parameters/DTO | raw prompt string; example `fix the null ref in Angular service` |
| Output DTO/result | `SemanticTeachingPromptRepresentation(RawText, Compilation, CanonicalText, TokenizerSeedText, TeachingVector)` |
| Status | ✅ Full adapter helper |

The steps of the current algorithm:

1. Delegates the raw prompt to `DevelopmentPromptCompiler`.
2. If the compiler returned a fail, the error is carried into the adapter result.
3. Builds the canonical text from development predicates, normalized text, pipeline predicates, explicit sub-phase hints, the semantic domain and the stack.
4. Builds the tokenizer seed with the canonical predicate vocabulary and the segment predicates/text.
5. Builds `TeachingVector` through `TrainingVectorBuilder.Build(compiled)`.

What it does NOT do: it does not create DPO pairs itself, does not train LoRA/DPO, does not prove runtime model quality.

### 2.7 Project wiring

An analogy: `.csproj` is a socket: it shows to which neighbouring projects the adapter is connected but does not prove that somebody really pressed a button at runtime.

| Field | Value |
|---|---|
| Class | `SemanticCompilerAdapter.csproj` |
| Method/function | MSBuild project references |
| File and line | `23.SemanticCompilerAdapter/SemanticCompilerAdapter.csproj:1` |
| Input parameters/DTO | Build graph |
| Output DTO/result | Assembly `SemanticCompilerAdapter` |
| Status | ✅ Full project wiring |

The steps of the current algorithm:

1. Target framework `net9.0`.
2. Assembly/root namespace `SemanticCompilerAdapter`.
3. References to `00.Core`, `12.SemanticCompiler`, `29.SemanticCompiler`.
4. Does not launch a runtime flow and does not train a model.

## 3. Where the logic sits in the code

| Logic | File | Why this place matters | What it proves | What it does not prove |
|---|---|---|---|---|
| Context signal read | `23.SemanticCompilerAdapter/ContextPacketReader.cs:28` | The metadata/context boundary without reflection | The adapter accepts only typed signals | Does not prove an authority approval |
| Domain classification | `23.SemanticCompilerAdapter/DomainClassifierUnit.cs:95` | The main domain decision path | There are K-NN/profile/keyword/context branches | Does not prove a persisted trained model |
| Logical unit wrapping | `23.SemanticCompilerAdapter/DomainClassifierUnit.cs:37` | The return of `LogicalUnitResult` for the infrastructure | The unit is compatible with registry/orchestrator | Does not make a project-level `ILearningMachine` |
| Segment routing | `23.SemanticCompilerAdapter/AttributedSegmentRouter.cs:70` | Segment-by-segment domain attribution | Existing domain override and classifier path | Does not prove host e2e routing |
| Expression memory | `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs:54` | Exact train/lookup storage | Known partial recall, unseen abstain | Is not a semantic expression model |
| Vector builder | `23.SemanticCompilerAdapter/TrainingVectorBuilder.cs:72` | Fixed feature contract | `float[60]` deterministic vector | Is not a learned embedding |
| Teaching prompt compiler | `23.SemanticCompilerAdapter/SemanticTeachingPromptCompiler.cs:19` | Raw prompt -> canonical training side | Canonical text/tokenizer seed/vector | Does not train DPO/LoRA |
| Project references | `23.SemanticCompilerAdapter/SemanticCompilerAdapter.csproj:9` | Assembly dependency boundary | Adapter compiles against core/compiler projects | Does not prove a runtime invocation |

## 4. Short important code quotes

> **Why it matters:** it is visible here that `ContextPacketReader` does not climb into a foreign packet by reflection; it accepts ready `ContextSignals` or returns empty.
>
> **What enters:** a metadata dictionary with `context.signals` or `context.packet`.
>
> **What comes out:** `ContextSignals`.
>
> **What it does not prove:** that the context is a runtime truth or a human approval.

`23.SemanticCompilerAdapter/ContextPacketReader.cs:28-42`

```csharp
    public static ContextSignals Read(IReadOnlyDictionary<string, object>? metadata)
    {
        if (metadata is null)
            return ContextSignals.Empty;

        if (metadata.TryGetValue(ContextSignalsMetadataKey, out var signals))
            return Read(signals);

        // Transitional compatibility: callers may place pre-extracted signals under
        // the older packet key. Raw LogicalContextPacket is intentionally not read
        // here because project 23 must not reflect over project 21 contracts.
        return metadata.TryGetValue(ContextPacketMetadataKey, out var packet)
            ? Read(packet)
            : ContextSignals.Empty;
    }
```

> **Why it matters:** this is the full `ILogicalUnit` wrapper for the classifier: the cancellation branch, the classify call, the output/evidence packing.
>
> **What enters:** `LogicalUnitRequest<DomainClassifierRequest>`.
>
> **What comes out:** `OperationResult<LogicalUnitResult<DomainClassification>>`.
>
> **What it does not prove:** the presence of a export/import/checkpoint lifecycle for a trained classifier.

`23.SemanticCompilerAdapter/DomainClassifierUnit.cs:37-57`

```csharp
    public Task<AgentInfrastructure.OperationResult<LogicalUnitResult<DomainClassification>>> ExecuteAsync(
        LogicalUnitRequest<DomainClassifierRequest> request,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(AgentInfrastructure.OperationResult<LogicalUnitResult<DomainClassification>>.Fail("Cancelled.", "CANCELLED"));

        var classification = Classify(request.Input);
        var result = new LogicalUnitResult<DomainClassification>(
            request.UnitId,
            request.UnitRole,
            request.DomainTag,
            classification,
            classification.Confidence,
            classification.Evidence,
            [DomainTag, classification.Label.ToString()],
            classification.Evidence,
            []);

        return Task.FromResult(AgentInfrastructure.OperationResult<LogicalUnitResult<DomainClassification>>.Ok(result));
    }
```

> **Why it matters:** `Train` here changes only the local classifier state and `_trained`; this is a trainable-adjacent helper but not a persisted model asset.
>
> **What enters:** the pairs `(int[] Predicates, Domain Domain)`.
>
> **What comes out:** a side effect inside `_classifier`, `_trained=true` if there are examples.
>
> **What it does not prove:** a checkpoint, a manifest, a locator, fresh-load or continue-training.

`23.SemanticCompilerAdapter/DomainClassifierUnit.cs:64-68`

```csharp
    public void Train(IReadOnlyList<(int[] Predicates, Domain Domain)> examples)
    {
        _classifier.Train(examples);
        _trained = examples.Count > 0;
    }
```

> **What changed in the behaviour (2026-10-30):** the canonical `RouteClassifier.Train` now owns copies of the passed feature arrays and replaces the memory by one operation only after a full check of the batch. For this consumer two visible properties fixed by checks follow from this: an outer edit of the passed feature array after training does not change the answer of `Classify`; an unfit new batch (an absent reference, an empty batch, a lesson without a feature array, a break of the reading) is rejected by an exception right on the line `_classifier.Train(examples)`, the flag `_trained` stays the former one, and the consumer goes on answering by the trained path and does not roll down into the fallback path of feature similarity.

> **Why it matters:** this block shows the order of the domain branch: trained predicate K-NN, direct question, runtime failure, predicate affinity, keyword fallback.
>
> **What enters:** `DomainClassifierRequest` with prompt/predicates.
>
> **What comes out:** the internal `BaseDomainClassification`.
>
> **What it does not prove:** that the keyword/predicate fallback is a trained semantic authority.

`23.SemanticCompilerAdapter/DomainClassifierUnit.cs:153-177`

```csharp
    private BaseDomainClassification ClassifyBaseDomain(DomainClassifierRequest request)
    {
        if (_trained && request.Predicates is { Length: > 0 } predicates)
        {
            var classified = _classifier.Classify(predicates);
            if (classified.IsSuccess)
                return new BaseDomainClassification(classified.Value, UsedKnn: true, UsedPredicateAffinity: false);
        }

        var evidenceText = request.NormalizedText ?? request.Prompt;
        if (HasDirectQuestionSignal(evidenceText))
            return new BaseDomainClassification(Domain.CODE_Q, UsedKnn: false, UsedPredicateAffinity: false);

        if (HasRuntimeFailureSignal(evidenceText))
            return new BaseDomainClassification(Domain.BUG, UsedKnn: false, UsedPredicateAffinity: false);

        if (request.Predicates is { Length: > 0 } untrainedPredicates)
        {
            var affinity = ClassifyByPredicateAffinity(untrainedPredicates);
            if (affinity != Domain.UNKNOWN)
                return new BaseDomainClassification(affinity, UsedKnn: false, UsedPredicateAffinity: true);
        }

        return new BaseDomainClassification(SemanticCompiler.RouteClassifier.ClassifyByKeywords(evidenceText), UsedKnn: false, UsedPredicateAffinity: false);
    }
```

> **What changed in the behaviour (2026-11-01), and this consumer is the place where the price is visible.** The canonical classifier of project 29 stopped answering with the topic of the first stored lesson when there is no evidence. It now returns the refusal `NO_EVIDENCE_FOR_DECISION` in three cases: the profile is empty, the profile is absent and, the main one for this consumer, **not a single learned lesson shares a single feature with the request** (the best, that is, the smallest, distance equals one). The first two cases do not get here: the guard `request.Predicates is { Length: > 0 }` in the first line of the shown block cuts them off itself. The third case **passes** the guard, because the profile is not empty, and it is exactly this one that changes the answer of this consumer.
>
> The code of this file did not change by a single line. What changes is what the first branch returns: on a refusal the check `classified.IsSuccess` does not pass, and the control falls further, into the declared deterministic chain: a direct question, then the sign of a runtime failure, then predicate affinity, then keywords. There is no crash; the refusal gets exactly into the documented fallback path.
>
> The price was measured and not assumed: the checkable program `Tests/ExperimentFixes/oracle-route-classifier-zero-similarity.ps1` (panel 3) transfers this chain verbatim and runs it on the seven lessons by which the product seeds the classifier (`21.AgentInfrastructure/Logical/PromptDomainClassifier.cs:79-87`).
>
> | A request without common features | Before | Now | The branch that fired |
> |---|---|---|---|
> | a feature outside the lessons, a neutral text | `BUG`, confidence 0.90, argument `trained_predicate_knn` | `BUG`, confidence **0.20**, argument `predicate_affinity` | predicate affinity |
> | the same feature, a text with a direct question | `BUG`, confidence 0.90 | **`CODE_Q`**, confidence 0.90 | direct question |
> | the same feature, a text about a failure | `BUG`, confidence 0.90 | `BUG`, confidence 0.90 | the sign of a failure |
> | unknown features, a neutral text | `BUG`, confidence 0.90 | **`CODE_Q`**, confidence **0.20** | keywords |
>
> That is, the topic changes in two cases of four, the confidence falls from 0.90 to 0.20 in two of four as well. On nine requests that have at least one common feature not a single answer changed: 9 of 9 both for the classifier and for this consumer.
>
> **What this note does not claim.** That the former answer was worse by topic: in two cases of four the topic stayed the same, only its origin and confidence changed. That the new answer is right: it only stopped being given without evidence. That an answer on a request with an overlap is meaningful: the same panel measured that with five neighbours and seven lessons the vote is not weighted by distance, therefore seven control requests of nine receive one and the same topic `BUG`, including requests literally equal to lessons of the topics `PLAN`, `CODE_Q` and `REFACTOR`. The context packets of this consumer were neither passed nor modelled in the panels. Building and running the platform tests were not performed: they are closed by the rights of the session.

> **Why it matters:** the router builds segment documents and honestly uses `ExistingDomain` as an override if it is already known.
>
> **What enters:** a list of `AttributedSegmentInput`.
>
> **What comes out:** `AttributedSegmentDocument[]`.
>
> **What it does not prove:** that the classifier was trained or that the downstream flow chose the right strategy.

`23.SemanticCompilerAdapter/AttributedSegmentRouter.cs:70-96`

```csharp
    public AttributedSegmentDocument[] Route(
        IReadOnlyList<AttributedSegmentInput> segments,
        IReadOnlyDictionary<string, object>? metadata = null)
    {
        if (segments.Count == 0)
            return [];

        return segments
            .Select(segment =>
            {
                var classified = _classifier.Classify(new DomainClassifierRequest(
                    segment.Text,
                    Predicates: DomainClassifierUnit.EncodePredicateProfile(segment.PredicateIds),
                    Metadata: metadata));
                var domain = segment.ExistingDomain is { } existing && existing != Domain.UNKNOWN
                    ? existing
                    : classified.Label;
                return new AttributedSegmentDocument(
                    segment.SegmentId,
                    segment.Text,
                    segment.PredicateIds,
                    domain,
                    classified.Confidence,
                    classified.Evidence);
            })
            .ToArray();
    }
```

> **Why it matters:** the expression core builds an exact lookup; if the corpus gave no valid pairs, `null` is returned.
>
> **What enters:** complete expression rows.
>
> **What comes out:** `ExpressionCompletionCore?` with `_lookup`.
>
> **What it does not prove:** general reasoning over formulas.

`23.SemanticCompilerAdapter/ExpressionCompletionCore.cs:54-65`

```csharp
    public static ExpressionCompletionCore? Train(IReadOnlyList<string> completeExpressions)
    {
        var pairs = ExpressionCorpusBuilder.ExtractPairs(completeExpressions);
        if (pairs.Count == 0)
            return null;

        var lookup = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (partial, completion) in pairs)
            lookup[Normalise(partial)] = completion;

        return new ExpressionCompletionCore(lookup);
    }
```

> **Why it matters:** the vector contract is explicitly fixed at `float[60]`; this is deterministic feature construction.
>
> **What enters:** roots, predicate names, the prompt, the root vocabulary.
>
> **What comes out:** `float[] vector`.
>
> **What it does not prove:** a learned embedding or a semantic model.

`23.SemanticCompilerAdapter/TrainingVectorBuilder.cs:72-97`

```csharp
    public static float[] BuildVector(
        string[] roots,
        string[] predicates,
        string prompt,
        IReadOnlyDictionary<string, int> rootVocab)
    {
        var vector = new float[VectorWidth];
        foreach (var predicate in predicates)
        {
            var slot = PredicateSlotFor(predicate);
            if (slot >= 0 && slot < PredicateSlotCount)
                vector[slot] += 1f;
        }

        var domainSlot = PredicateSlotCount + PredictDomainSlot(prompt);
        vector[domainSlot] = 1f;

        foreach (var root in roots)
        {
            if (rootVocab.TryGetValue(root, out var slot) && slot < RootSlotCount)
                vector[PredicateSlotCount + DomainSlotCount + slot] += 1f;
        }

        vector[VectorWidth - 1] = prompt.Contains(" and ", StringComparison.OrdinalIgnoreCase) ? 2f : 1f;
        return vector;
    }
```

> **Why it matters:** the compiler output keeps the raw text, the compiled structure, the canonical text, the tokenizer seed and the vector together.
>
> **What enters:** a raw prompt string.
>
> **What comes out:** `SemanticTeachingPromptRepresentation`.
>
> **What it does not prove:** that DPO/LoRA training has already been performed.

`23.SemanticCompilerAdapter/SemanticTeachingPromptCompiler.cs:19-33`

```csharp
    public OperationResult<SemanticTeachingPromptRepresentation> Compile(string prompt)
    {
        var compiled = _compiler.Compile(prompt);
        if (!compiled.IsSuccess)
            return compiled.MapError<SemanticTeachingPromptRepresentation>();

        var canonicalText = BuildCanonicalPromptText(compiled.Value!);
        var tokenizerSeed = BuildTokenizerSeedText(compiled.Value!, canonicalText);
        return OperationResult<SemanticTeachingPromptRepresentation>.Ok(new SemanticTeachingPromptRepresentation(
            prompt?.Trim() ?? string.Empty,
            compiled.Value!,
            canonicalText,
            tokenizerSeed,
            TrainingVectorBuilder.Build(compiled.Value!)));
    }
```

> **Why it matters:** the project wiring shows that the adapter links exactly the core contracts and the semantic compiler assemblies.
>
> **What enters:** the build graph.
>
> **What comes out:** the assembly `SemanticCompilerAdapter`.
>
> **What it does not prove:** a runtime host path or a trained model lifecycle.

`23.SemanticCompilerAdapter/SemanticCompilerAdapter.csproj:9-13`

```xml
  <ItemGroup>
    <ProjectReference Include="..\00.Core\Core.csproj" />
    <ProjectReference Include="..\12.SemanticCompiler\SemanticCompiler.csproj" />
    <ProjectReference Include="..\29.SemanticCompiler\SemanticCompiler.csproj" />
  </ItemGroup>
```

## 5. Test, e2e and QA mapping (QA/test mapping)

In this documentation subphase the tests were read/compared but not launched.

| Behaviour | Level of the check | Current evidence | Status | Next work order if there is a gap |
|---|---|---|---|---|
| Keyword fallback for `DomainClassifierUnit` | unit | `Tests/PromptRoutingInputCompilerUnitTests.cs:23-67` | covered, read-not-run | N/A |
| Context confidence match/shift/clamp | unit | `Tests/PromptRoutingInputCompilerUnitTests.cs:95-136` | covered, read-not-run | N/A |
| `ContextPacketReader` empty/typed signals | unit | `Tests/PromptRoutingInputCompilerUnitTests.cs:139-180` | covered, read-not-run | N/A |
| Segment routing and existing domain override | unit | `Tests/PromptRoutingInputCompilerUnitTests.cs:200-235` | covered, read-not-run | N/A |
| Canonical prompt/vector integration | unit/integration | `Tests/CompiledPromptTrainingTests.cs:87-95`, `Tests/DevelopmentPromptCompilerTeachingIntegrationTests.cs:11-50` | covered, read-not-run | N/A |
| LogicalUnit implementation/registry path | unit/integration | `Tests/DpcDomainClassifierLogicalUnitTests.cs:44-67`, `Tests/DpcDomainClassifierLogicalUnitTests.cs:145-210` | covered, read-not-run | N/A |
| K-NN predicate evidence path | unit | `Tests/DomainClassifierKnnPathTests.cs:10-20` | covered, read-not-run | N/A |
| Expression exact lookup, normalization, abstain | unit | `Tests/ExpressionCompletionTests.cs:51-76`, `Tests/ExpressionCompletionTests.cs:91-152`, `Tests/ExpressionCompletionTests.cs:285-337` | covered, read-not-run | N/A |
| Persisted model lifecycle for classifier | none in this project | Source has `Train(...)` but no export/import/manifest/fresh-load | gap/not claimed | Future trainable asset work order if needed |
| Host/plugin runtime path | none in this project | Adapter assembly only | gap/not claimed | Future host-specific work order |

## 6. Anti-false-done checks

| Gate | The check for D4I |
|---|---|
| Human-readable | The document explains the adapter boundary in plain language before the details of the code |
| UML | There is a Mermaid class diagram and it contains notes |
| UML simulations | Every arrow has an example and an expected result |
| Algorithms | All required classes have method/function, parameters, input/output and the current steps |
| Code refs | The quotes have line refs and a WHY/HOW/WHAT explanation |
| Status honesty | `DomainClassifierUnit.Train` is called in-memory/local and not a model lifecycle |
| No JSON-only done | Static/source/test refs do not replace runtime/host evidence |
| No hidden deterministic shortcut | Keyword/predicate/context/vector/exact lookup are called helper/deterministic and not a trained semantic authority |
| Trainable claim | There is no claim of a project-level trained `ILearningMachine`; the `ILogicalUnit` boundary is documented separately |
| Testability | Tests mapped/read-not-run, host/persisted lifecycle gaps are named |

## 7. Status table

| Component | File | Status | What really works now |
|---|---|---|---|
| `ContextPacketReader` | `23.SemanticCompilerAdapter/ContextPacketReader.cs` | ✅ Full | `Read(...)` returns a typed `ContextSignals` or empty; `TryReadDomain`/`TryReadConfidence` parse metrics |
| `DomainClassifierUnit` | `23.SemanticCompilerAdapter/DomainClassifierUnit.cs` | ⚠️ Partial | The `ExecuteAsync`, `Classify`, keyword/predicate/context branches work; `Train` only local in-memory route classifier, without an asset lifecycle |
| `AttributedSegmentRouter` | `23.SemanticCompilerAdapter/AttributedSegmentRouter.cs` | ✅ Full | `ExecuteAsync`/`Route` build `AttributedSegmentDocument[]`, the existing domain override works |
| `ExpressionCompletionCore` | `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs` | ✅ Full | `Train`, `Normalise`, `Lookup` do exact-memory completion and abstain for unknown |
| `ExpressionCorpusBuilder` | `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs` | ✅ Full | `ExtractPairs` builds partial/completion pairs and skips invalid rows |
| `TrainingVectorBuilder` | `23.SemanticCompilerAdapter/TrainingVectorBuilder.cs` | ✅ Full | `Build`, `BuildVector`, `PredicateSlotFor`, `PredictDomainSlot` build a deterministic `float[60]` |
| `SemanticTeachingPromptCompiler` | `23.SemanticCompilerAdapter/SemanticTeachingPromptCompiler.cs` | ✅ Full | `Compile` returns raw, compiled, canonical text, the tokenizer seed and the teaching vector |
| `SemanticCompilerAdapter.csproj` | `23.SemanticCompilerAdapter/SemanticCompilerAdapter.csproj` | ✅ Full | `net9.0`, assembly/root namespace, references to `00.Core`, `12.SemanticCompiler`, `29.SemanticCompiler` |

## 8. Hierarchy / runtime boundary

`DomainClassifierUnit` implements level 2: `ILogicalUnit<DomainClassifierRequest, DomainClassification>`. `AttributedSegmentRouter` implements level 2: `ILogicalUnit<DevelopmentPromptCompilation, AttributedSegmentDocument[]>`. They accept a typed `LogicalUnitRequest<TInput>` and return `LogicalUnitResult<TOutput>` through `OperationResult`. There is no level 5 `ILearningMachine<TDomain>` in this project: there is no `TrainBatchAsync`, `EvaluateAsync`, `ExportAsync`, `ImportAsync`, manifest, checkpoint locator, fresh-load or continue-training evidence. Therefore D4I must treat the adapter as a infrastructure/logical-unit helper and not as a finished trained semantic authority.

```text
Level 5: ILearningMachine<TDomain>
  Absent in this project.

Level 2: DomainClassifierUnit : ILogicalUnit<DomainClassifierRequest, DomainClassification>
  Accepts: prompt/predicates/context metadata.
  Returns: label/confidence/evidence/usedContext.
  Role: a domain adapter for logical routing.

Level 2: AttributedSegmentRouter : ILogicalUnit<DevelopmentPromptCompilation, AttributedSegmentDocument[]>
  Accepts: a compiled prompt with segments/predicates/domain.
  Returns: attributed segment documents.
  Role: a segment-level router for downstream orchestration.
```

## 9. Sources and drift check

Compared with:

- `23.SemanticCompilerAdapter/ContextPacketReader.cs`
- `23.SemanticCompilerAdapter/AttributedSegmentRouter.cs`
- `23.SemanticCompilerAdapter/DomainClassifierUnit.cs`
- `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs`
- `23.SemanticCompilerAdapter/TrainingVectorBuilder.cs`
- `23.SemanticCompilerAdapter/SemanticTeachingPromptCompiler.cs`
- `23.SemanticCompilerAdapter/SemanticCompilerAdapter.csproj`
- `Tests/PromptRoutingInputCompilerUnitTests.cs`
- `Tests/CompiledPromptTrainingTests.cs`
- `Tests/DevelopmentPromptCompilerTeachingIntegrationTests.cs`
- `Tests/DpcDomainClassifierLogicalUnitTests.cs`
- `Tests/DomainClassifierKnnPathTests.cs`
- `Tests/ExpressionCompletionTests.cs`
- `docs/projects/PROJECT-DOCUMENTATION-TEMPLATE.md`
- `docs/projects/PROJECT-DOCUMENTATION-INDEX.md`
- `docs/projects/_status/coverage-matrix.json`

Documentation status: draft pending parent review  
Last verified against source: 2026-06-08  
Known gaps: there is no direct host/plugin runtime evidence; there is no persisted trained `ILearningMachine` lifecycle for the classifier; tests read/mapped but not run
