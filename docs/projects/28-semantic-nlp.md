# 28.SemanticNlp

Documentation status: D28 documented - parent review passed.

## 1. A human explanation

`28.SemanticNlp` is a set of semantic NLP helpers: FrameNet, SRL, WordNet, Universal Dependencies and AMR. The project takes a sentence as a string and returns `SemanticAnnotation`: a list of tokens with a semantic family, a role, a possible predicate and a frame.

Important for Luba: this is text analysis infrastructure on rules, dictionaries and simple heuristics. It helps to mark up English example sentences but is not a trained model of language understanding. The project has no proven `ILearningMachine` cycle and no checkpoint/manifest/locator/export/import/fresh-load/continue-training life cycle. `28.SemanticNlp/state.json` is useful as the historical status of the project but by itself is not fresh runtime proof of quality.

## 2. UML / the data flow

```mermaid
flowchart LR
    Input["sentence + algorithmName + operationId"] --> Dispatcher["SemanticNlpDispatcher"]
    Dispatcher --> Annotator["ISemanticAnnotator"]
    Annotator --> FrameNet["FrameNetService / FrameNetAnnotator"]
    Annotator --> SRL["SrlService / SrlAnnotator"]
    Annotator --> WordNet["WordNetService / WordNetAnnotator"]
    Annotator --> UD["UniversalDependenciesService / UniversalDependenciesAnnotator"]
    Annotator --> AMR["AmrService / AmrAnnotator"]
    FrameNet --> Storage["ISemanticStorage / InMemorySemanticStorage"]
    SRL --> Storage
    WordNet --> Storage
    UD --> Storage
    AMR --> Storage
    FrameNet --> Events["ISemanticEventLogger"]
    SRL --> Events
    WordNet --> Events
    UD --> Events
    AMR --> Events
    Storage --> Output["SemanticAnnotation"]
```

## 3. Simulations of the links

| Link | Example input | What happens | Expected result | What this does NOT prove |
|---|---|---|---|---|
| `sentence` -> `SemanticNlpDispatcher.AnnotateAsync` | `algorithmName="FrameNet"`, `operationId="op1"`, `sentence="John bought a book"` | The dispatcher looks for the annotator by name without regard to case and writes a routing event. | The request goes to `FrameNetService`; an unknown name gives `ALGORITHM_NOT_FOUND`. | This does not prove the quality of the FrameNet markup, only the fact of routing. |
| `FrameNetService` -> `FrameDetector` | `"The police attacked the protesters"` | The words are compared with a local FrameNet lexicon, the frame with the maximum number of votes wins. | `Attack`, trigger `attacked`, roles such as `Attacker`/`Victim`. | This is not trained semantic reasoning; the dictionary is small and local. |
| `SrlAnnotator` -> `PredicateFinder` | `"John quickly sold the book to Mary"` | The first verb is looked for by the dictionary/suffixes, then roles are assigned by position and markers. | `sold` as `V`, `John` as `A0`, `book` as `A1`, `quickly` as `AM-MNR`. | This does not prove a full SRL parser for an arbitrary language. |
| `WordNetAnnotator` -> `SynsetDatabase` | `"the dog is an animal"` | For every token the first synset from the in-memory base is taken. | `dog` receives `synset:dog.n.01`, unknown words receive `null`. | The first synset is not disambiguation and not a trained understanding of meaning. |
| `UniversalDependenciesAnnotator` -> `RuleBasedParser` | `"The cat chased the mouse"` | The first verb found becomes `root`, the nearest nominal on the left is `nsubj`, on the right `obj`. | `chased/root`, `cat/nsubj`, `mouse/obj`. | This is not a general-purpose UD parser; this is a rule-based helper. |
| `AmrAnnotator` -> `SimpleAmrBuilder` | `"boy wants girl"` | The first predicate becomes the root concept `wants-01`, ARG0/ARG1 are taken as the nearest non-verb tokens. | An AMR graph with a root and the edges `:ARG0`, `:ARG1`. | This is not a full AMR model and does not guarantee a correct semantic generalization. |
| Service -> `InMemorySemanticStorage` | `operationId="op1"` | The annotation is saved into a dictionary by id; a repeated id can return a cached/idempotent result through the service. | `LoadAnnotationAsync("op1")` returns the saved annotation. | An in-memory record is not a persisted asset lifecycle or product-readiness evidence. |

## 4. Algorithms without code

### Fabric contracts

`ISemanticAnnotator.AnnotateAsync(string operationId, string sentence)` accepts a stable operation id and a sentence, returns `OperationResult<SemanticAnnotation>`. `AlgorithmName` is used by the dispatcher as the route key. The contract does not train a model and does not guarantee the quality of a concrete algorithm.

`ISemanticStorage.SaveAnnotationAsync(string sentenceId, SemanticAnnotation annotation)` and `LoadAnnotationAsync(string sentenceId)` set the interface of storing annotations. The current implementation `InMemorySemanticStorage` stores data in the memory of the process; this is convenient for tests and demos but is neither a checkpoint nor a registry.

### Core DTOs and the result

`SemanticToken` is one token in the original order: `OriginalText`, `Position`, `SemanticFamily`, `RoleWithinFamily`. `SemanticAnnotation` is the whole answer: the original sentence, the list of tokens, the name of the algorithm, an optional `PredicateText` and `FrameName`.

`OperationResult<T>` sets the common success/error style: `Ok(value)` or `Fail(message, code)`. Errors such as `EMPTY_SENTENCE`, `NO_FRAME_DETECTED`, `ALGORITHM_NOT_FOUND` are a diagnostic of the branch and not metrics of the quality of the model.

### `SemanticNlpDispatcher.AnnotateAsync(string algorithmName, string operationId, string sentence)`

Input: the name of the algorithm, the operation id, the sentence. Output: `OperationResult<SemanticAnnotation>`.

Steps:
1. Looks for the annotator by `algorithmName`.
2. If there is no such name, returns `ALGORITHM_NOT_FOUND` and the list of available keys.
3. If the name is found, writes the event `semantic.dispatch.requested`.
4. Delegates the call to the concrete `ISemanticAnnotator`.

It does not: choose the "best" algorithm, combine the results of several analyzers, train a router.

### `FrameNetService.AnnotateAsync(string operationId, string sentence)`

Input: an id and an English sentence. Output: `SemanticAnnotation` with `AlgorithmName="FrameNet"`, a possible `FrameName`, `PredicateText` and roles.

The current logic:
1. `FrameNetAnnotator` splits the string by spaces.
2. `FrameDetector.DetectFrameAsync` counts the votes of the words by the local `FrameNetLexicon`.
3. If the frame is not found, a successful but unannotated annotation is returned.
4. If the frame is found, `FrameElementFiller.FillRoles` assigns `Predicate`, the roles before/after the trigger.
5. `FrameNetService` saves the result and writes a completion event; a repeated `operationId` is short-circuited through idempotency.

It does not: use the real FrameNet corpus, learn, evaluate confidence.

### `SrlService.AnnotateAsync(string operationId, string sentence)`

Input: an id and a sentence. Output: an SRL annotation.

The current logic:
1. `PredicateFinder.CreateDefault()` contains a small list of English verbs and suffix heuristics.
2. `SrlAnnotator` chooses the first predicate found.
3. `ArgumentLabeler` assigns `V`, `A0`, `A1`, `AM-LOC`, `AM-TMP`, `AM-MNR` by position and marker words.
4. If there is no predicate, a successful unannotated annotation is returned.

It does not: build a syntax tree, solve a complex semantic ambiguity.

### `WordNetService.AnnotateAsync(string operationId, string sentence)`

Input: an id and a sentence. Output: a token-level `synset:<id>` for known words.

The current logic:
1. `SynsetDatabase.CreateDefault()` creates a small in-memory hierarchy of synsets.
2. `WordNetAnnotator` cleans punctuation and looks for the first synset for every token.
3. `SynsetNavigator.GetHypernymChain` climbs by the first hypernym.
4. `ComputeSimilarityAsync(string word1, string word2)` takes the first synset of every word and computes a Wu-Palmer-like similarity.

It does not: choose a meaning by the context, and it does not prove WordNet coverage for the product.

### `UniversalDependenciesService.AnnotateAsync(string operationId, string sentence)`

Input: an id and a sentence. Output: `SemanticAnnotation`, where `SemanticFamily="UD"`, while `RoleWithinFamily` equals the relation (`root`, `nsubj`, `obj`, `det`, `dep`).

The current logic:
1. `RuleBasedParser.Parse(string sentence)` looks for the root as the first verb, otherwise the first token.
2. Nominals are determined by exclusion: not a verb and not a determiner.
3. The nearest nominal on the left receives `nsubj`, on the right `obj`.
4. `UniversalDependenciesAnnotator` carries the tree over into the common `SemanticAnnotation`.

It does not: it is not a full CoNLL-U/UD parser for real corpora; `ConlluParser` reads blocks, but the runtime annotator uses a rule-based parser.

### `AmrService.AnnotateAsync(string operationId, string sentence)`

Input: an id and a sentence. Output: `SemanticAnnotation`, where `PredicateText` can contain a serialized Penman, while `FrameName` is the root concept.

The current logic:
1. `SimpleAmrBuilder.BuildFromSentence` cleans the tokens.
2. The first predicate becomes the root concept `<token>-01`.
3. The first non-verb token before the root becomes `:ARG0`, after the root `:ARG1`.
4. `AmrPenmanSerializer` serializes the graph into a Penman-like string.
5. `AmrAnnotator` returns the common token annotation with concept roles.

It does not: train an AMR parser, derive sense numbers from data, guarantee AMR compatibility for complex sentences.

## 5. Short quotes from the code

`28.SemanticNlp/Fabric/Interfaces.cs:59-67`

```csharp
public interface ISemanticAnnotator
{
    // Stable name of this annotator: "FrameNet", "SRL", "WordNet", "AMR", "UD".
    string AlgorithmName { get; }

    // Run the algorithm against the given sentence and return a full annotation.
    // The same operationId returns the cached result on repeat calls.
    Task<OperationResult<SemanticAnnotation>> AnnotateAsync(string operationId, string sentence);
}
```

Why it matters: this is the common contract for all algorithms. The input is `operationId` and `sentence`, the output is `OperationResult<SemanticAnnotation>`. This proves a single API but does not prove the training or the quality of each annotator.

`28.SemanticNlp/Core/Types.cs:29-45`

```csharp
public sealed record SemanticAnnotation
{
    // Original sentence as received on input — kept verbatim for traceability.
    public required string OriginalSentence { get; init; }

    // The list of annotated tokens; same length and order as the input tokens.
    public required IReadOnlyList<SemanticToken> Tokens { get; init; }

    // Which algorithm produced this annotation: "FrameNet", "SRL", "WordNet", etc.
    public required string AlgorithmName { get; init; }

    // The trigger predicate (main verb) when the algorithm reports one (SRL/FrameNet).
    public string? PredicateText { get; init; }

    // The activated frame name when the algorithm reports one (FrameNet only).
    public string? FrameName { get; init; }
}
```

Why it matters: this is the form of the result for all helpers. The presence of `FrameName` or `PredicateText` is the markup of the current algorithm and not a proof of semantic understanding.

`28.SemanticNlp/Dispatcher/SemanticNlpDispatcher.cs:37-57`

```csharp
    public async Task<OperationResult<SemanticAnnotation>> AnnotateAsync(
        string algorithmName, string operationId, string sentence)
    {
        if (!_annotators.TryGetValue(algorithmName, out var annotator))
            return OperationResult<SemanticAnnotation>.Fail(
                $"Unknown algorithm '{algorithmName}'. Available: {string.Join(", ", _annotators.Keys)}",
                "ALGORITHM_NOT_FOUND");

        // Record the routing decision before delegating; useful for audit.
        _eventLogger.Log(new StandardEvent(
            EventType:   "semantic.dispatch.requested",
            OperationId: operationId,
            OccurredAt:  DateTimeOffset.UtcNow,
            Payload:     new Dictionary<string, object>
            {
                ["algorithm"] = algorithmName,
                ["sentence"]  = sentence,
            }));

        return await annotator.AnnotateAsync(operationId, sentence);
    }
```

Why it matters: the dispatcher only routes and logs. It does not choose a model by quality and does not build an ensemble.

`28.SemanticNlp/Algorithms/FrameNet.cs:157-182`

```csharp
        if (frameVotes.Count == 0)
            return OperationResult<(string, string)>.Fail(
                "No word in the sentence belongs to any known frame", "NO_FRAME_DETECTED");

        // Pick the frame with the highest vote count; ties broken by name to be deterministic.
        string winningFrame = frameVotes
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key, StringComparer.Ordinal)
            .First().Key;

        // The trigger is the first token that belongs to the winning frame.
        string triggerWord = string.Empty;
        foreach (var rawToken in tokens)
        {
            string cleanToken = rawToken.Trim('.', ',', '!', '?', ';', ':').ToLowerInvariant();
            if (cleanToken.Length == 0) continue;

            var framesResult = await _lexicon.FindFramesForWordAsync(cleanToken);
            if (framesResult.IsSuccess && framesResult.Value!.Contains(winningFrame))
            {
                triggerWord = cleanToken;
                break;
            }
        }

        return OperationResult<(string, string)>.Ok((winningFrame, triggerWord));
```

Why it matters: FrameNet chooses the frame by a vote of the dictionary and not by a neural classifier.

`28.SemanticNlp/Algorithms/Srl.cs:199-205`

```csharp
    public Task<OperationResult<SemanticAnnotation>> AnnotateAsync(string sentence)
    {
        if (string.IsNullOrWhiteSpace(sentence))
            return Task.FromResult(OperationResult<SemanticAnnotation>.Fail(
                "Sentence is empty", "EMPTY_SENTENCE"));

        // Whitespace tokenization — sufficient for English example sentences.
```

Why it matters: the SRL pipeline explicitly begins with a simple guard and whitespace tokenization. This is useful for training examples but is not production NLP tokenization.

`28.SemanticNlp/Algorithms/WordNet.cs:239-261`

```csharp
            string clean   = surface.Trim('.', ',', '!', '?', ';', ':').ToLowerInvariant();

            // Look up synsets for the cleaned form.
            var lookup = await _database.FindSynsetsForWordAsync(clean);
            string? synsetId = (lookup.IsSuccess && lookup.Value!.Count > 0)
                ? lookup.Value![0]
                : null;

            annotated.Add(new SemanticToken
            {
                OriginalText     = surface,
                Position         = tokenIndex,
                SemanticFamily   = synsetId is null ? null : $"synset:{synsetId}",
                RoleWithinFamily = synsetId is null ? null : "Member",
            });
        }

        return OperationResult<SemanticAnnotation>.Ok(new SemanticAnnotation
        {
            OriginalSentence = sentence,
            Tokens           = annotated,
            AlgorithmName    = "WordNet",
        });
```

Why it matters: the WordNet helper takes the first synset found. This is not contextual disambiguation.

`28.SemanticNlp/Algorithms/UniversalDependencies.cs:132-177`

```csharp
        // Find the root — the first verb in the sentence.
        var predicateResult = _predicateFinder.FindPredicatePositions(rawTokens);
        if (!predicateResult.IsSuccess)
            return predicateResult.MapError<DependencyTree>();

        int rootIndex = predicateResult.Value!.Count > 0 ? predicateResult.Value![0] : 0;

        // Identify nominal tokens by exclusion — anything that is not a verb and not
        // a determiner is treated as a noun for the purposes of nsubj / obj.
        var verbIndexes = predicateResult.Value!.ToHashSet();
        bool IsDeterminer(int index) => DeterminerWords.Contains(rawTokens[index]);
        bool IsNominal(int index)    => !verbIndexes.Contains(index) && !IsDeterminer(index);

        // Pick nsubj — the closest nominal token before the root.
        int nsubjIndex = -1;
        for (int tokenIndex = rootIndex - 1; tokenIndex >= 0; tokenIndex--)
            if (IsNominal(tokenIndex)) { nsubjIndex = tokenIndex; break; }

        // Pick obj — the closest nominal token after the root.
        int objIndex = -1;
        for (int tokenIndex = rootIndex + 1; tokenIndex < rawTokens.Count; tokenIndex++)
            if (IsNominal(tokenIndex)) { objIndex = tokenIndex; break; }

        // Build DependencyToken records. Token ids are 1-based per CoNLL-U.
        var tokens = new List<DependencyToken>(rawTokens.Count);
        for (int tokenIndex = 0; tokenIndex < rawTokens.Count; tokenIndex++)
        {
            string surface = rawTokens[tokenIndex];

            string upos;
            string deprel;
            int    headId;

            if (tokenIndex == rootIndex)
            {
                upos   = "VERB";
                deprel = "root";
                headId = 0;
            }
            else if (tokenIndex == nsubjIndex)
            {
                upos   = "NOUN";
                deprel = "nsubj";
                headId = rootIndex + 1;
            }
            else if (tokenIndex == objIndex)
```

Why it matters: the UD helper is explicitly rule-based and positional; it is not a trained dependency parser.

`28.SemanticNlp/Algorithms/Amr.cs:236-259`

```csharp
    public OperationResult<AmrGraph> BuildFromSentence(string sentence)
    {
        if (string.IsNullOrWhiteSpace(sentence))
            return OperationResult<AmrGraph>.Fail(
                "Sentence is empty", "EMPTY_SENTENCE");

        var tokens = sentence.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(token => token.Trim('.', ',', '!', '?', ';', ':'))
            .Where(token => token.Length > 0)
            .ToList();

        if (tokens.Count == 0)
            return OperationResult<AmrGraph>.Fail("No usable tokens", "NO_TOKENS");

        var predicateResult = _predicateFinder.FindPredicatePositions(tokens);
        if (!predicateResult.IsSuccess)
            return predicateResult.MapError<AmrGraph>();

        // Pick the first predicate; use the first token if none was detected.
        int rootIndex = predicateResult.Value!.Count > 0 ? predicateResult.Value![0] : 0;

        // Build the predicate concept as "lemma-01" — sense numbers are not derivable
        // from text alone, so we always pick "01" for this learning implementation.
        string rootConcept = tokens[rootIndex].ToLowerInvariant() + "-01";
```

Why it matters: the AMR builder uses the simple rule `<token>-01`; this is not a full AMR parser.

`28.SemanticNlp/Fabric/InMemoryStorage.cs:27-45`

```csharp
public sealed class InMemorySemanticStorage : ISemanticStorage
{
    // Map of sentenceId → the annotation last written under that id.
    private readonly Dictionary<string, SemanticAnnotation> _annotations = [];

    // Save replaces any prior annotation under the same id (idempotent overwrite).
    public Task<OperationResult<bool>> SaveAnnotationAsync(string sentenceId, SemanticAnnotation annotation)
    {
        _annotations[sentenceId] = annotation;
        return Task.FromResult(OperationResult<bool>.Ok(true));
    }

    // Load returns the saved annotation; failure when nothing has been written under that id.
    public Task<OperationResult<SemanticAnnotation>> LoadAnnotationAsync(string sentenceId)
        => Task.FromResult(_annotations.TryGetValue(sentenceId, out var annotation)
            ? OperationResult<SemanticAnnotation>.Ok(annotation)
            : OperationResult<SemanticAnnotation>.Fail(
                $"Annotation '{sentenceId}' not found", "ANNOTATION_NOT_FOUND"));
}
```

Why it matters: the storage is in-memory now. It confirms a local preservation in the process but not a project asset lifecycle.

## 6. QA / the test map

The tests were read and mapped but not launched in this documentation subphase.

| Area | Test anchors | What they cover | What they do not prove |
|---|---|---|---|
| FrameNet | `Tests/SemanticNlpTests.cs` `FrameNet_DetectsAttackFrame`, `FrameNet_FillsAttackerAndVictimRoles`, `FrameNet_DetectsCommerceBuyFrame` | Dictionary discovery of a frame, role filling, saving and idempotency. | Do not prove the full FrameNet corpus or the quality on a real dataset. |
| SRL | `Srl_PredicateFinder_LocatesVerbInSentence`, `Srl_LabelsAgentThemeAndManner`, `Srl_NoVerbProducesUnlabelledAnnotation` | The verb dictionary/suffixes, the A0/A1/AM-* rules, a graceful no-predicate branch. | Do not prove state-of-the-art SRL. |
| WordNet | `WordNet_FindsSynsetForKnownWord`, `WordNet_HypernymChainGoesUpToRoot`, `WordNet_WuPalmerSimilarity_CloseWordsScoreHigh` | In-memory synset lookup, hypernym chain, similarity range. | Do not prove the coverage of WordNet or contextual disambiguation. |
| AMR | `Amr_PenmanParser_ParsesNestedNodes`, `Amr_PenmanRoundTrip_PreservesStructure`, `Amr_SimpleBuilder_UsesFirstVerbAsRoot` | Penman parse/serialize and a simple sentence-to-AMR builder. | Do not prove a full AMR markup. |
| Universal Dependencies | `Ud_ConlluParser_ReadsTextCommentAndTokens`, `Ud_RuleBasedParser_AssignsNsubjAndObj`, `Ud_AnnotatorEmitsRelationsAsRoles` | CoNLL-U parsing helper, rule-based root/nsubj/obj, conversion to `SemanticAnnotation`. | Do not prove a UD parser for an arbitrary text. |
| Dispatcher | `Dispatcher_RoutesEachAlgorithmToTheRightService`, `Dispatcher_FailsClearlyForUnknownAlgorithm`, `Dispatcher_LogsRoutingEvent` | The algorithms are available by name, unknown branch, routing log. | Do not prove an automatic choice of the best NLP algorithm. |

## 7. Status and limitations

| Component | Current status | Honest boundary |
|---|---|---|
| Fabric contracts | A real interface layer for text source, lexicon, storage, events, annotator. | A contract is not runtime proof and contains no trained lifecycle. |
| `InMemorySemanticStorage` | A real in-memory storage of annotations. | There is no file/db persistence, manifest, checkpoint or locator. |
| `SemanticNlpDispatcher` | Real routing by the name of the algorithm. | There is no learned router or quality arbitration. |
| FrameNet | A small dictionary and role filling rules. | Not a corpus-trained FrameNet model. |
| SRL | A list of verbs, suffixes, positional argument labels. | Not a trained SRL model. |
| WordNet | An in-memory synset graph and first-sense annotation. | Not a semantic disambiguation model. |
| Universal Dependencies | A CoNLL-U parser helper and a rule-based parser. | Not a universal dependency parser. |
| AMR | Penman parser/serializer and a simple builder. | Not a trained AMR parser. |
| `state.json` | The historical status/description of the project. | A JSON/status file does not replace fresh runtime tests and product evidence. |

## 8. Anti-false-done

The machine-checkable boundary: anti-false-done for D28 means that a dictionary, a rule, a JSON or a static report are not accepted as a proof of a trained NLP runtime.

- The presence of `SemanticNlpDispatcher`, `FrameNetService`, `WordNetService` and other classes is not a proof of trained language understanding.
- JSON/status/report/static docs are not a proof of runtime semantic quality.
- The in-memory storage and the event log are useful for test tracing but are not a checkpoint/manifest/locator/export/import/fresh-load/continue lifecycle.
- A Rule-based/KNN-like/dictionary helper must not be hidden as a trained semantic model.
- Claims of the level "a ready NLP model" need separate runtime/evaluation evidence, held-out data, persisted assets and load/use checks; this lifecycle is not visible in the current `28.SemanticNlp`.
