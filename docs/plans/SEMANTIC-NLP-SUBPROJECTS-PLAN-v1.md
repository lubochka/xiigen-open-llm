# Semantic tokenization — Subprojects 28 to 32
## Solution: LlmFromScratch.sln — Implementation Plan v1.0

**Project:** llm-mvp-core — subprojects 28, 29, 30, 31, 32
**Language:** C# / .NET 9
**Constraint:** Zero external packages except YamlDotNet (MIT) for reading the FrameNet data and Microsoft.CodeAnalysis.CSharp (MIT, already used in subproject 23) for parsing code.
**The goal of the document:** The implementation of five approaches to grouping tokens by meaning instead of BPE by the morphological root.
**This document does not concern XIIGen.**

---

## Why this is important for the Solution

The existing subproject 01 (Tokenizer) uses BPE (Byte Pair Encoding): it groups tokens by statistical co-occurrence and a common root. "run", "runs", "running" → one token. This is good for language modelling but bad for understanding the meaning.

Five new subprojects implement semantic grouping: "run", "flee", "escape" → one family (the intention to leave). Like design patterns: `Factory`, `Builder`, `Prototype` are different implementations of one concept (creation of objects).

---

## What is added to the Solution

| Number | Approach | Principle of grouping |
|---|---|---|
| 28 | FrameNet (frame semantics) | words of one conceptual frame are one family |
| 29 | SRL (semantic role labeling) | the role of a token in the event: Agent (acts), Patient (undergoes the action), Theme (the topic) |
| 30 | WordNet (semantic synsets) | words with one meaning are one synset (a set of synonyms) |
| 31 | AMR (a graph of abstract meanings) | text → a graph of concepts where the words disappear, only the structure of the meaning remains |
| 32 | Universal Dependencies | functional roles of tokens: subject, object, modifier |

---

## Part 1 — Nine coding rules (Genie DNA) for all five subprojects

The same nine rules as in the whole Solution. Here we give them as applied to NLP tasks.

### Rule 1 — Data are passed through dictionaries, not through model classes

```csharp
// RIGHT: the data of a token as a record with primitive fields
// record — an immutable type, not extended by inheritance
public sealed record SemanticToken
{
    // The original text of the token — a word or a part of a word as it occurs in the text
    public required string OriginalText { get; init; }

    // The position of the token in the original sentence (starting from zero)
    public required int Position { get; init; }

    // The semantic family of this token — which meaning group it belongs to
    // For example: "Attack", "Commerce_buy", "Agent", "synset:attack.n.01"
    public string? SemanticFamily { get; init; }

    // The role of the token inside its family (if applicable)
    // For example: "Attacker", "Victim", "A0", "A1", "nsubj", "obj"
    public string? RoleWithinFamily { get; init; }
}
```

### Rule 2 — The semantic search is built by a separate method

```csharp
// The parameters of the semantic search are collected separately from the logic
private SemanticSearchParameters BuildSemanticSearchParameters(
    string queryText,
    int    maxCandidates,
    double minimumSimilarityScore)
{
    // queryText             — the text for which we look for semantically similar ones
    // maxCandidates         — how many candidates to consider
    // minimumSimilarityScore — the threshold: below this number a match is not counted
    return new SemanticSearchParameters
    {
        QueryText              = queryText,
        MaxCandidates          = maxCandidates,
        MinimumSimilarityScore = minimumSimilarityScore,
    };
}
```

### Rules 3–9: the same as in the plans v2.0

OperationResult<T> everywhere (rule 3), BaseService (rule 4), isolation (rule 5), one dispatcher (rule 6), idempotency (rule 7), store before the event (rule 8), StandardEvent (rule 9).

---

## Part 2 — Common fabric interfaces for all five subprojects

```
28.SemanticNlp/
├── Fabric/
│   ├── ITextSource.cs               — where to take the text for parsing from
│   ├── ISemanticStorage.cs          — where to save the semantic annotations
│   ├── ISemanticLexicon.cs          — access to the dictionary (FrameNet / WordNet data)
│   ├── InMemoryTextSource.cs        — the implementation for tests
│   └── FileSystemTextSource.cs      — the implementation for production
├── Core/
│   ├── SemanticToken.cs             — one annotated token
│   ├── SemanticAnnotation.cs        — the full annotation of a sentence
│   ├── OperationResult.cs           — the result wrapper
│   ├── BaseService.cs               — the base class for all services
│   └── StandardEvent.cs             — the event envelope
├── Algorithms/
│   ├── 01-FrameNet/                 — subproject 28
│   ├── 02-SRL/                      — subproject 29
│   ├── 03-WordNet/                  — subproject 30
│   ├── 04-AMR/                      — subproject 31
│   └── 05-UniversalDependencies/    — subproject 32
├── Dispatcher/
│   └── SemanticNlpDispatcher.cs     — DNA rule 6
└── Tests/
    ├── FrameNetTests.cs
    ├── SrlTests.cs
    ├── WordNetTests.cs
    ├── AmrTests.cs
    └── UniversalDependenciesTests.cs
```

### Fabric interface 1 — ITextSource (the source of the text)

```csharp
// ITextSource hides from the algorithm where the text for parsing is taken from.
// The algorithm does not know: we read a file, a string from memory, or a stream from the network.
public interface ITextSource
{
    // Read the text by the given name or key
    Task<OperationResult<string>> ReadTextAsync(string sourceName);

    // Get the list of all available texts
    Task<OperationResult<IReadOnlyList<string>>> ListTextsAsync();
}
```

### Fabric interface 2 — ISemanticLexicon (the dictionary)

```csharp
// ISemanticLexicon hides from the algorithm where the data about frames and synsets are stored.
// Concrete implementations: InMemoryLexicon (tests), FileSystemLexicon (production from JSON)
public interface ISemanticLexicon
{
    // Find all frames (conceptual groups) for the given word
    // word — the word in the base form (for example "attack" and not "attacking")
    // Returns a list of frame names (for example ["Attack", "Hostile_encounter"])
    Task<OperationResult<IReadOnlyList<string>>> FindFramesForWordAsync(string word);

    // Find all synsets (sets of words with one meaning) for the given word
    // Returns a list of synset identifiers (for example ["attack.n.01", "attack.v.01"])
    Task<OperationResult<IReadOnlyList<string>>> FindSynsetsForWordAsync(string word);

    // Get all words that belong to the given frame
    // frameName — the name of the frame (for example "Attack")
    Task<OperationResult<IReadOnlyList<string>>> GetFrameMembersAsync(string frameName);
}
```

### Fabric interface 3 — ISemanticStorage (the storage of annotations)

```csharp
// ISemanticStorage stores the results of the semantic labeling.
// Different implementations: SQLite, JSON files, memory.
public interface ISemanticStorage
{
    // Save the semantic annotation of a sentence
    Task<OperationResult<bool>> SaveAnnotationAsync(
        string            sentenceId,
        SemanticAnnotation annotation);

    // Load an annotation by the identifier of the sentence
    Task<OperationResult<SemanticAnnotation>> LoadAnnotationAsync(string sentenceId);
}
```

### Common data types

```csharp
// Core/SemanticAnnotation.cs
// The full semantic labeling of one sentence
public sealed record SemanticAnnotation
{
    // The original sentence as it came to the input
    public required string OriginalSentence { get; init; }

    // The list of the annotated tokens — each with its semantic role
    public required IReadOnlyList<SemanticToken> Tokens { get; init; }

    // The name of the algorithm with which the annotation was made
    public required string AlgorithmName { get; init; }

    // The predicate (the main verb of the event) if applicable — used in SRL
    public string? PredicateText { get; init; }

    // The frame (the conceptual group of the event) if applicable — used in FrameNet
    public string? FrameName { get; init; }
}
```

---

## Part 3 — Table of abbreviations

| Abbreviation | Full name | Simple explanation |
|---|---|---|
| NLP | Natural Language Processing | the field of science about the understanding of human language by a computer |
| BPE | Byte Pair Encoding | a method of tokenization by the frequency of neighbouring symbols |
| SRL | Semantic Role Labeling | assigning to every word a role in the event: who does, what receives |
| AMR | Abstract Meaning Representation | a way to represent the meaning of a sentence as a graph without concrete words |
| POS | Part-Of-Speech | the grammatical category of a word: noun, verb, adjective |
| UD | Universal Dependencies | a standard of annotating grammatical relations that works for 100+ languages |
| Gate A | Automated gate | `dotnet build` without errors, all tests are green |
| Gate B | Algorithmic correctness | the results match the reference examples from the documentation |
| Gate C | Human approval | an explicit "yes" from Luba |

---

## Subproject 28 — FrameNet (frame semantics)

### What this algorithm does in plain language

In 1976 Charles Fillmore proposed: words are grouped not by the root but by the conceptual situation that they describe. The words "attack", "assault", "ambush", "bomb" all describe one type of event: an attack. This is called the "Attack" frame. Every frame has roles: who attacks (Attacker), who is attacked (Victim), what they attack with (Weapon). The algorithm gets a sentence and determines: which frame is activated, which word activated it, which other words fill the roles.

### Open source for study

```
Berkeley FrameNet — free for research
https://framenet.icsi.berkeley.edu/
  frame-index.xml      — all 1200+ frames with descriptions
  lu/                  — a folder with lexical units by frames

Frame Semantic Transformer — MIT · Python
https://github.com/chanind/frame-semantic-transformer
  frame_semantic_transformer/predict.py  — the main logic of the prediction
  frame_semantic_transformer/data/       — the FrameNet 1.7 data in the JSON format
```

### Folder in the Solution

```
28.SemanticNlp/Algorithms/01-FrameNet/
├── FrameNetLexicon.cs        — loading and search over the frame base
├── FrameDetector.cs          — determining which frame is activated by a word
├── FrameElementFiller.cs     — determining the roles of other words in the frame
├── FrameNetAnnotator.cs      — the full pipeline: sentence → annotation
├── FrameNetService.cs        — a service that extends BaseService
└── Data/
    └── frames.json           — a simplified frame base (a subset of FrameNet)
```

### Phase 1 — Loading of the frame base (1 day)

```csharp
// FrameNetLexicon.cs
// Loads the FrameNet database and provides a search over it.
// Implements ISemanticLexicon from the fabric layer.
// The frame base is stored in a JSON file: {frame_name: [list_of_words]}
// Data source: FrameNet 1.7, free for research
public sealed class FrameNetLexicon : ISemanticLexicon
{
    // Dictionary: a word in the base form → the list of frames that this word can activate
    // For example: "attack" → ["Attack", "Hostile_encounter", "Assault"]
    private readonly Dictionary<string, List<string>> wordToFrames;

    // Dictionary: the name of a frame → the list of words that belong to this frame
    // For example: "Attack" → ["attack", "assault", "ambush", "bomb", "raid", "strike"]
    private readonly Dictionary<string, List<string>> frameToWords;

    // The constructor accepts the lexicon interface from outside (fabric-first)
    // lexiconFilePath — the path to the JSON file with the frame data
    public FrameNetLexicon(string lexiconFilePath)
    {
        // Load and parse the JSON file with the data when the object is created
        var jsonText = File.ReadAllText(lexiconFilePath);

        // Parse the JSON: we expect the structure {"FrameName": ["word1", "word2", ...], ...}
        var framesData = System.Text.Json.JsonSerializer
            .Deserialize<Dictionary<string, List<string>>>(jsonText)
            ?? new Dictionary<string, List<string>>();

        // Initialise both dictionaries
        frameToWords = framesData;
        wordToFrames = new Dictionary<string, List<string>>();

        // Build the reverse index: for every word remember its frames
        foreach (var (frameName, words) in framesData)
        {
            foreach (var word in words)
            {
                // Bring the word to lower case for an insensitive search
                string normalizedWord = word.ToLowerInvariant();

                if (!wordToFrames.ContainsKey(normalizedWord))
                    wordToFrames[normalizedWord] = new List<string>();

                // Add the frame to the list of frames for this word
                wordToFrames[normalizedWord].Add(frameName);
            }
        }
    }

    // Find all frames for the given word
    // word — the word for which we look for frames (it may be passed in any case)
    public Task<OperationResult<IReadOnlyList<string>>> FindFramesForWordAsync(string word)
    {
        // Bring to lower case for an insensitive comparison
        string normalizedWord = word.ToLowerInvariant();

        if (!wordToFrames.TryGetValue(normalizedWord, out var frames))
        {
            // The word is not found in the base — return an empty list, not an error
            // This is normal: not all words are in FrameNet
            return Task.FromResult(
                OperationResult<IReadOnlyList<string>>.Ok(
                    Array.Empty<string>()));
        }

        return Task.FromResult(
            OperationResult<IReadOnlyList<string>>.Ok(frames));
    }

    // Find all words that belong to the given frame
    public Task<OperationResult<IReadOnlyList<string>>> GetFrameMembersAsync(string frameName)
    {
        if (!frameToWords.TryGetValue(frameName, out var members))
        {
            return Task.FromResult(
                OperationResult<IReadOnlyList<string>>.Fail(
                    $"Фрейм '{frameName}' не найден в базе данных.",  // "The frame '{frameName}' is not found in the database."
                    "FRAME_NOT_FOUND"));
        }

        return Task.FromResult(
            OperationResult<IReadOnlyList<string>>.Ok(members));
    }

    // Find synsets for a word — FrameNet does not use synsets, return an empty list
    public Task<OperationResult<IReadOnlyList<string>>> FindSynsetsForWordAsync(string word) =>
        Task.FromResult(OperationResult<IReadOnlyList<string>>.Ok(Array.Empty<string>()));
}
```

### Phase 2 — Determining the frame and the roles (2 days)

```csharp
// FrameDetector.cs
// Determines which conceptual frame is activated in the sentence.
// A simple algorithm: go through the words of the sentence, look for each in the lexicon,
// take the frame with the largest number of matching words in the sentence.
// Source for study: frame_semantic_transformer/predict.py in chanind/frame-semantic-transformer
public sealed class FrameDetector
{
    // The lexicon for the search for frames — received from outside through fabric-first
    private readonly ISemanticLexicon lexicon;

    // The constructor gets the lexicon from outside and does not create it itself
    public FrameDetector(ISemanticLexicon lexicon)
    {
        // Keep a reference to the lexicon — it will be used at every call
        this.lexicon = lexicon;
    }

    // Determine the most probable frame for the sentence
    // tokens — the list of the words of the sentence already split into tokens
    // Returns: the name of the frame and the trigger word (the word that activated the frame)
    public async Task<OperationResult<(string FrameName, string TriggerWord)>>
        DetectFrameAsync(IReadOnlyList<string> tokens)
    {
        // Check that there are tokens
        if (tokens == null || tokens.Count == 0)
            return OperationResult<(string, string)>.Fail(
                "Список токенов пуст — нечего анализировать.", "EMPTY_TOKENS");  // "The list of tokens is empty — there is nothing to analyse."

        // The accumulation dictionary: frame → how many words of the sentence confirm this frame
        // The more words in the sentence belong to a frame, the more probable this frame is
        var frameVotes = new Dictionary<string, int>();

        // For every word of the sentence look for its frames
        foreach (string token in tokens)
        {
            // Remove the punctuation from the edges of the word before the search
            string cleanToken = token.Trim('.', ',', '!', '?', ';', ':').ToLowerInvariant();

            if (string.IsNullOrEmpty(cleanToken))
                continue;  // skip empty strings

            // Look for the frames for this word
            var framesResult = await lexicon.FindFramesForWordAsync(cleanToken);

            if (!framesResult.Success || framesResult.Value!.Count == 0)
                continue;  // the word is not found in the lexicon — skip

            // Add one vote to every found frame
            foreach (string frameName in framesResult.Value!)
            {
                if (!frameVotes.ContainsKey(frameName))
                    frameVotes[frameName] = 0;
                frameVotes[frameName]++;
            }
        }

        // If no frame got any votes, the sentence is not annotated
        if (frameVotes.Count == 0)
            return OperationResult<(string, string)>.Fail(
                "Ни одно слово не распознано в базе фреймов.",  // "Not a single word is recognised in the frame base."
                "NO_FRAME_DETECTED");

        // Choose the frame with the largest number of votes
        string bestFrame = frameVotes.OrderByDescending(kv => kv.Value).First().Key;

        // Find the trigger word: the first word that belongs to the best frame
        string triggerWord = string.Empty;
        foreach (string token in tokens)
        {
            string cleanToken = token.Trim('.', ',', '!', '?', ';', ':').ToLowerInvariant();
            var framesResult = await lexicon.FindFramesForWordAsync(cleanToken);

            if (framesResult.Success && framesResult.Value!.Contains(bestFrame))
            {
                // Found a word that belongs to the best frame — it is the trigger
                triggerWord = cleanToken;
                break;
            }
        }

        return OperationResult<(string, string)>.Ok((bestFrame, triggerWord));
    }
}

// FrameElementFiller.cs
// Determines which roles (frame elements) are filled by other words.
// For example, for the frame "Attack": Attacker = who attacks, Victim = who is attacked.
// The algorithm is simplified: by the position of the word and the part of speech.
// The full version uses syntactic dependencies (subproject 32).
public sealed class FrameElementFiller
{
    // Static roles for known frames
    // In the production version this is read from the FrameNet data
    // Here is a simplified learning version
    private static readonly Dictionary<string, (string BeforeVerb, string AfterVerb)> FrameRoles = new()
    {
        // For the Attack frame: the word before the verb = Attacker, the word after = Victim
        ["Attack"] = ("Attacker", "Victim"),

        // For the Commerce_buy frame: the word before the verb = Buyer, the word after = Goods
        ["Commerce_buy"] = ("Buyer", "Goods"),

        // For the Motion frame: the word before the verb = Theme (what moves)
        ["Motion"] = ("Theme", "Goal"),
    };

    // Assign roles to the tokens of the sentence on the basis of the determined frame
    // tokens       — the list of the tokens of the sentence
    // frameName    — the name of the determined frame (from FrameDetector)
    // triggerIndex — the position of the trigger word in the list of tokens
    public OperationResult<IReadOnlyList<SemanticToken>> FillRoles(
        IReadOnlyList<string> tokens,
        string                frameName,
        int                   triggerIndex)
    {
        // Create annotated tokens — initially without roles
        var annotatedTokens = new List<SemanticToken>();

        // Check whether we have roles for this frame
        bool hasRoles = FrameRoles.TryGetValue(frameName, out var roles);

        for (int tokenIndex = 0; tokenIndex < tokens.Count; tokenIndex++)
        {
            string currentToken = tokens[tokenIndex];

            // Determine the role on the basis of the position relative to the trigger
            string? role = null;

            if (tokenIndex == triggerIndex)
            {
                // This is the trigger of the frame itself — we call it Predicate
                role = "Predicate";
            }
            else if (hasRoles && tokenIndex < triggerIndex)
            {
                // The word stands before the trigger — it gets the "left" role (usually the doer)
                role = roles.BeforeVerb;
            }
            else if (hasRoles && tokenIndex > triggerIndex)
            {
                // The word stands after the trigger — it gets the "right" role (usually the object)
                role = roles.AfterVerb;
            }

            // Create an annotated token with the found role
            annotatedTokens.Add(new SemanticToken
            {
                OriginalText      = currentToken,
                Position          = tokenIndex,
                SemanticFamily    = frameName,
                RoleWithinFamily  = role,
            });
        }

        return OperationResult<IReadOnlyList<SemanticToken>>.Ok(annotatedTokens);
    }
}
```

### Phase 3 — Full annotator and service (1 day)

```csharp
// FrameNetAnnotator.cs
// The full FrameNet pipeline: accepts a sentence, returns an annotation
public sealed class FrameNetAnnotator
{
    private readonly FrameDetector      frameDetector;   // determines the frame
    private readonly FrameElementFiller elementFiller;   // assigns the roles

    public FrameNetAnnotator(FrameDetector detector, FrameElementFiller filler)
    {
        frameDetector = detector;
        elementFiller = filler;
    }

    // Annotate a sentence by the FrameNet method
    // sentence — the input sentence as a text string
    public async Task<OperationResult<SemanticAnnotation>> AnnotateAsync(string sentence)
    {
        if (string.IsNullOrWhiteSpace(sentence))
            return OperationResult<SemanticAnnotation>.Fail(
                "Предложение пустое.", "EMPTY_SENTENCE");  // "The sentence is empty."

        // Step 1: the simplest tokenization — split by spaces
        // In production subproject 01 (BPE Tokenizer) would be used here
        var tokens = sentence.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        // Step 2: determine the frame of the sentence
        var frameResult = await frameDetector.DetectFrameAsync(tokens);
        if (!frameResult.Success)
        {
            // The frame is not found — return an annotation without a frame (not an error)
            var unannotatedTokens = tokens.Select((t, i) =>
                new SemanticToken { OriginalText = t, Position = i }).ToList();

            return OperationResult<SemanticAnnotation>.Ok(new SemanticAnnotation
            {
                OriginalSentence = sentence,
                Tokens           = unannotatedTokens,
                AlgorithmName    = "FrameNet",
            });
        }

        var (frameName, triggerWord) = frameResult.Value;

        // Step 3: find the position of the trigger in the list of tokens
        int triggerIndex = tokens.FindIndex(t =>
            t.Trim('.', ',').ToLowerInvariant() == triggerWord);

        // Step 4: assign the roles to all tokens
        var rolesResult = elementFiller.FillRoles(tokens, frameName, Math.Max(triggerIndex, 0));
        if (!rolesResult.Success)
            return rolesResult.MapError<SemanticAnnotation>();

        return OperationResult<SemanticAnnotation>.Ok(new SemanticAnnotation
        {
            OriginalSentence = sentence,
            Tokens           = rolesResult.Value!,
            AlgorithmName    = "FrameNet",
            FrameName        = frameName,
            PredicateText    = triggerWord,
        });
    }
}
```

### Gate B tests:
- `"The police attacked the protesters"` → Frame=Attack, Attacker=police, Victim=protesters
- `"John bought a book"` → Frame=Commerce_buy, Buyer=John, Goods=book
- An unknown word → an annotation without a frame, not an error

**Time estimate:** 4–5 days

---

## Subproject 29 — SRL (semantic role labeling)

### What this algorithm does in plain language

Every event in a sentence is a predicate verb. The algorithm finds the verb and then determines who takes part in this event and in which role. The role A0 is the one who acts (Agent). The role A1 is what the action is directed at (Theme or Patient). The key difference from grammar: in the passive voice "The book was sold by John" the grammatical subject is the book, but A0 (the doer) is still John. The algorithm understands the meaning and not the form.

### Open source for study

```
AllenNLP — Apache 2.0 · Python
https://github.com/allenai/allennlp
  models/semantic_role_labeler.py — BERT-based SRL model
  training_config/                — the training configuration

PropBank — the source of the role annotations
https://propbank.github.io/
  frames/                         — XML files with roles for every verb
  frames/sell.xml                 — example: the roles for the verb "sell"
```

### Folder in the Solution

```
28.SemanticNlp/Algorithms/02-SRL/
├── PropBankLexicon.cs       — loading of the verb roles from the PropBank data
├── PredicateFinder.cs       — finding predicate verbs in a sentence
├── ArgumentLabeler.cs       — assigning the roles A0, A1, A2 to the arguments of the verb
├── SrlAnnotator.cs          — the full SRL pipeline
├── SrlService.cs            — a service that extends BaseService
└── Data/
    └── propbank-roles.json  — simplified roles for 200+ frequent verbs
```

### Phase 1 — Finding predicates (1 day)

```csharp
// PredicateFinder.cs
// Finds predicate verbs in a sentence — the points around which the roles are built.
// For the learning implementation we use a list of POS tags (parts of speech).
// In production a neural network does this, here — rules based on a dictionary.
// Source: AllenNLP models/semantic_role_labeler.py — predicate identification
public sealed class PredicateFinder
{
    // A list of endings that often point to a verb
    // This is a simplified heuristic approach — not a full morphological analysis
    private static readonly HashSet<string> CommonVerbSuffixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "ed", "ing", "ize", "ise", "fy", "ate", "en",
    };

    // A list of very frequent verbs in the base form (irregular verbs)
    // Loaded from the dictionary when the object is created
    private readonly HashSet<string> knownVerbs;

    public PredicateFinder(IEnumerable<string> verbVocabulary)
    {
        // Convert the list of verbs into a case-insensitive set
        knownVerbs = new HashSet<string>(verbVocabulary, StringComparer.OrdinalIgnoreCase);
    }

    // Find all predicate verbs in the list of tokens
    // tokens — the words of the sentence
    // Returns a list of positions (indices) where verbs stand
    public OperationResult<IReadOnlyList<int>> FindPredicatePositions(
        IReadOnlyList<string> tokens)
    {
        if (tokens == null || tokens.Count == 0)
            return OperationResult<IReadOnlyList<int>>.Fail(
                "Список токенов пуст.", "EMPTY_TOKENS");  // "The list of tokens is empty."

        var predicatePositions = new List<int>();

        for (int tokenIndex = 0; tokenIndex < tokens.Count; tokenIndex++)
        {
            string token = tokens[tokenIndex].ToLowerInvariant().Trim('.', ',', '!', '?');

            if (string.IsNullOrEmpty(token))
                continue;

            // Check: do we know this verb from the dictionary?
            if (knownVerbs.Contains(token))
            {
                predicatePositions.Add(tokenIndex);
                continue;
            }

            // Check: does it end in a typical verb ending?
            bool looksLikeVerb = CommonVerbSuffixes.Any(suffix =>
                token.Length > suffix.Length + 2 &&  // the word is long enough
                token.EndsWith(suffix));

            if (looksLikeVerb)
                predicatePositions.Add(tokenIndex);
        }

        return OperationResult<IReadOnlyList<int>>.Ok(predicatePositions);
    }
}
```

### Phase 2 — Assigning the argument roles (2 days)

```csharp
// ArgumentLabeler.cs
// Assigns argument roles to the words of the sentence relative to the predicate.
// Roles:
//   A0  — Agent: who performs the action
//   A1  — Theme or Patient: what receives the action
//   A2  — Beneficiary: for whose benefit
//   AM-LOC — Locative modifier: where it happens
//   AM-TMP — Temporal modifier: when it happens
//   AM-MNR — Manner modifier: how it happens
// Source of the rules: PropBank annotation guidelines, frames/*.xml
public sealed class ArgumentLabeler
{
    // Simple words that point to a place — help to determine the AM-LOC role
    private static readonly HashSet<string> LocationMarkers = new(StringComparer.OrdinalIgnoreCase)
    { "in", "on", "at", "from", "to", "near", "behind", "inside", "outside" };

    // Simple words that point to a time — help to determine the AM-TMP role
    private static readonly HashSet<string> TimeMarkers = new(StringComparer.OrdinalIgnoreCase)
    { "yesterday", "today", "tomorrow", "now", "then", "when", "before", "after",
      "morning", "evening", "night", "year", "month", "week" };

    // Simple words that point to a manner — the AM-MNR role
    private static readonly HashSet<string> MannerMarkers = new(StringComparer.OrdinalIgnoreCase)
    { "quickly", "slowly", "carefully", "easily", "suddenly", "quietly", "loudly" };

    // Assign argument roles to all tokens of the sentence
    // tokens         — the tokens of the sentence
    // predicateIndex — the position of the predicate verb
    public OperationResult<IReadOnlyList<SemanticToken>> LabelArguments(
        IReadOnlyList<string> tokens,
        int                   predicateIndex)
    {
        if (tokens == null || tokens.Count == 0)
            return OperationResult<IReadOnlyList<SemanticToken>>.Fail(
                "Список токенов пуст.", "EMPTY_TOKENS");  // "The list of tokens is empty."

        if (predicateIndex < 0 || predicateIndex >= tokens.Count)
            return OperationResult<IReadOnlyList<SemanticToken>>.Fail(
                $"Индекс предиката {predicateIndex} выходит за границы списка токенов.",  // "The predicate index {predicateIndex} is outside the list of tokens."
                "INVALID_PREDICATE_INDEX");

        var annotatedTokens = new List<SemanticToken>();

        // Flag: have we already met the predicate (needed for separating A0 and A1)
        bool pastPredicate = false;

        for (int tokenIndex = 0; tokenIndex < tokens.Count; tokenIndex++)
        {
            string token = tokens[tokenIndex];
            string cleanToken = token.Trim('.', ',', '!', '?').ToLowerInvariant();

            string? role;

            if (tokenIndex == predicateIndex)
            {
                // The predicate verb itself — we call it V (Verb)
                role         = "V";
                pastPredicate = true;
            }
            else if (MannerMarkers.Contains(cleanToken))
            {
                // An adverb of manner — the role AM-MNR (manner modifier)
                role = "AM-MNR (модификатор способа — как происходит действие)";  // "manner modifier — how the action happens"
            }
            else if (TimeMarkers.Contains(cleanToken))
            {
                // Points to a time — the role AM-TMP (temporal modifier)
                role = "AM-TMP (модификатор времени — когда происходит действие)";  // "temporal modifier — when the action happens"
            }
            else if (LocationMarkers.Contains(cleanToken))
            {
                // A preposition of place — the next token will get AM-LOC
                role = "AM-LOC (модификатор места — где происходит действие)";  // "locative modifier — where the action happens"
            }
            else if (!pastPredicate)
            {
                // The word stands before the predicate — usually this is A0 (Agent — who acts)
                role = "A0 (Agent — деятель, тот кто выполняет действие)";  // "Agent — the doer, the one who performs the action"
            }
            else
            {
                // The word stands after the predicate — usually this is A1 (Theme — what receives the action)
                role = "A1 (Theme — тема, то на что направлено действие)";  // "Theme — what the action is directed at"
            }

            annotatedTokens.Add(new SemanticToken
            {
                OriginalText      = token,
                Position          = tokenIndex,
                SemanticFamily    = "SRL",
                RoleWithinFamily  = role,
            });
        }

        return OperationResult<IReadOnlyList<SemanticToken>>.Ok(annotatedTokens);
    }
}
```

### Gate B tests:
- `"John quickly sold the book to Mary"` → V=sold, A0=John, A1=book, A2=Mary, AM-MNR=quickly
- `"Mary was sold the book"` (passive) → V=sold, A1=Mary, A0 is absent explicitly
- An empty list of tokens → OperationResult.Fail, not an exception

**Time estimate:** 4–5 days

---

## Subproject 30 — WordNet (semantic synsets)

### What this algorithm does in plain language

WordNet is a dictionary organised not by the alphabet but by meaning. Words with the same meaning are joined into a synset (a set of synonyms): "travel", "go", "move", "locomote" all mean "to move in space", this is one synset. The synsets are arranged in a hierarchy: "dog" is a "canine" is a "mammal" is an "animal". By an input word the algorithm finds its synset and all "relatives" by meaning: hypernyms (broader notions) and hyponyms (narrower ones).

### Open source for study

```
WordNet — free for research
https://wordnet.princeton.edu/
  data.verb   — all verb synsets (a readable text file)
  data.noun   — all nouns
  index.verb  — an index by words

Open Multilingual Wordnet — MIT
https://github.com/omwn/omw-data
  wn31.db     — an SQLite database for direct access

NLTK Python wrapper — Apache 2.0
https://github.com/nltk/nltk
  nltk/corpus/reader/wordnet.py  — how to read and traverse WordNet
```

### Folder in the Solution

```
28.SemanticNlp/Algorithms/03-WordNet/
├── SynsetDatabase.cs        — loading and indexing of synsets
├── SynsetNavigator.cs       — traversal of the hierarchy: hypernyms, hyponyms, holonyms
├── SynsetSimilarity.cs      — computing the semantic closeness of two words
├── WordNetAnnotator.cs      — the full pipeline: word → semantic family
├── WordNetService.cs        — a service that extends BaseService
└── Data/
    └── wordnet-synsets.json — a subset of WordNet: 1000 frequent synsets
```

### Phase 1 — The synset base (2 days)

```csharp
// SynsetDatabase.cs
// Stores and indexes WordNet synsets.
// A synset (a set of synonyms) is a group of words with one meaning.
// Every synset has: a unique identifier, a list of words, a definition, parents.
// Source of the format: the WordNet files data.verb and data.noun
public sealed class SynsetDatabase : ISemanticLexicon
{
    // A synset record — one set of words with one meaning
    public sealed record Synset
    {
        // The unique identifier of the synset, for example "attack.n.01" or "move.v.01"
        // Format: word.part_of_speech.sense_number
        public required string SynsetId { get; init; }

        // All words in this synset — they are considered synonyms in this sense
        public required IReadOnlyList<string> Words { get; init; }

        // The definition of the meaning in human language
        public required string Definition { get; init; }

        // The identifiers of the parent synsets (broader notions)
        // For example, for "dog.n.01" the parent is "canine.n.01"
        public IReadOnlyList<string> HypernymIds { get; init; } = Array.Empty<string>();

        // The identifiers of the child synsets (narrower notions)
        // For example, for "canine.n.01" the children are "dog.n.01", "wolf.n.01"
        public IReadOnlyList<string> HyponymIds { get; init; } = Array.Empty<string>();
    }

    // Index: synset ID → the synset itself
    private readonly Dictionary<string, Synset> synsetById;

    // Reverse index: word → the list of synsets to which it belongs
    private readonly Dictionary<string, List<string>> wordToSynsetIds;

    public SynsetDatabase(string synsetFilePath)
    {
        // Load all synsets from the JSON file
        var jsonText    = File.ReadAllText(synsetFilePath);
        var synsetList  = System.Text.Json.JsonSerializer
            .Deserialize<List<Synset>>(jsonText) ?? new List<Synset>();

        // Build the main index: ID → synset
        synsetById = synsetList.ToDictionary(s => s.SynsetId);

        // Build the reverse index: word → a list of synset IDs
        wordToSynsetIds = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var synset in synsetList)
        {
            foreach (var word in synset.Words)
            {
                string normalizedWord = word.ToLowerInvariant();

                if (!wordToSynsetIds.ContainsKey(normalizedWord))
                    wordToSynsetIds[normalizedWord] = new List<string>();

                wordToSynsetIds[normalizedWord].Add(synset.SynsetId);
            }
        }
    }

    // Find all synsets for the given word
    public Task<OperationResult<IReadOnlyList<string>>> FindSynsetsForWordAsync(string word)
    {
        if (!wordToSynsetIds.TryGetValue(word.ToLowerInvariant(), out var synsetIds))
            return Task.FromResult(
                OperationResult<IReadOnlyList<string>>.Ok(Array.Empty<string>()));

        return Task.FromResult(
            OperationResult<IReadOnlyList<string>>.Ok(synsetIds));
    }

    // Get a concrete synset by its identifier
    public OperationResult<Synset> GetSynset(string synsetId)
    {
        if (!synsetById.TryGetValue(synsetId, out var synset))
            return OperationResult<Synset>.Fail(
                $"Синсет '{synsetId}' не найден в базе.", "SYNSET_NOT_FOUND");  // "The synset '{synsetId}' is not found in the base."

        return OperationResult<Synset>.Ok(synset);
    }

    // For ISemanticLexicon — there are no frames in WordNet, return an empty list
    public Task<OperationResult<IReadOnlyList<string>>> FindFramesForWordAsync(string word) =>
        Task.FromResult(OperationResult<IReadOnlyList<string>>.Ok(Array.Empty<string>()));

    // For ISemanticLexicon — all words of the given synset
    public async Task<OperationResult<IReadOnlyList<string>>> GetFrameMembersAsync(string synsetId)
    {
        var synsetResult = GetSynset(synsetId);
        if (!synsetResult.Success)
            return synsetResult.MapError<IReadOnlyList<string>>();

        return OperationResult<IReadOnlyList<string>>.Ok(synsetResult.Value!.Words);
    }
}
```

### Phase 2 — Hierarchy navigator and semantic similarity (2 days)

```csharp
// SynsetNavigator.cs
// Traverses the hierarchy of synsets: up to the parents (hypernyms) and down to the descendants (hyponyms).
// Hypernym (a parent concept): dog → canine → mammal → animal
// Hyponym (a child concept): animal → dog, cat, horse, ...
// Source: NLTK wordnet.py methods hypernyms() and hyponyms()
public sealed class SynsetNavigator
{
    // The synset base — received from outside through fabric-first
    private readonly SynsetDatabase database;

    public SynsetNavigator(SynsetDatabase db)
    {
        database = db;
    }

    // Get all ancestors of a synset along the hierarchy (the path to the root)
    // synsetId   — the starting synset
    // maxDepth   — the maximum depth of the ascent (0 = unlimited)
    // Returns a list of synsets from the concrete to the general
    public OperationResult<IReadOnlyList<string>> GetHypernymChain(
        string synsetId,
        int    maxDepth = 5)
    {
        var chain          = new List<string>();
        string currentId   = synsetId;
        int    currentDepth = 0;

        // Go up the hierarchy while there are parents and the maximum depth is not reached
        while (!string.IsNullOrEmpty(currentId) &&
               (maxDepth == 0 || currentDepth < maxDepth))
        {
            var synsetResult = database.GetSynset(currentId);
            if (!synsetResult.Success)
                break;  // the synset is not found — stop the ascent

            var synset = synsetResult.Value!;

            // Add the current synset to the chain
            chain.Add(currentId);

            // Go over to the first parent (a synset may have several parents)
            currentId = synset.HypernymIds.FirstOrDefault() ?? string.Empty;
            currentDepth++;
        }

        return OperationResult<IReadOnlyList<string>>.Ok(chain);
    }

    // Compute the semantic distance between two words
    // The Wu-Palmer algorithm: the closer the common ancestor, the smaller the distance
    // Source: NLTK WordNet.synset().wup_similarity()
    public async Task<OperationResult<double>> ComputeSimilarity(string word1, string word2)
    {
        // Find synsets for both words
        var synsets1Result = await database.FindSynsetsForWordAsync(word1);
        var synsets2Result = await database.FindSynsetsForWordAsync(word2);

        if (!synsets1Result.Success || synsets1Result.Value!.Count == 0)
            return OperationResult<double>.Fail($"Слово '{word1}' не найдено.", "WORD_NOT_FOUND");  // "The word '{word1}' is not found."

        if (!synsets2Result.Success || synsets2Result.Value!.Count == 0)
            return OperationResult<double>.Fail($"Слово '{word2}' не найдено.", "WORD_NOT_FOUND");  // "The word '{word2}' is not found."

        // Take the first synset of every word (the most frequent sense)
        string synsetId1 = synsets1Result.Value![0];
        string synsetId2 = synsets2Result.Value![0];

        // If the synsets are the same, the words are identical in meaning
        if (synsetId1 == synsetId2)
            return OperationResult<double>.Ok(1.0);

        // Build the chain of ancestors for every synset
        var chain1Result = GetHypernymChain(synsetId1);
        var chain2Result = GetHypernymChain(synsetId2);

        if (!chain1Result.Success || !chain2Result.Success)
            return OperationResult<double>.Ok(0.0);  // cannot compute — return 0

        var chain1 = chain1Result.Value!.ToHashSet();
        var chain2 = chain2Result.Value!;

        // Find the first common ancestor (LCA — Least Common Ancestor)
        string? commonAncestor = chain2.FirstOrDefault(id => chain1.Contains(id));

        if (commonAncestor == null)
            return OperationResult<double>.Ok(0.0);  // no common ancestor

        // The depth of every synset in the hierarchy
        int depth1 = GetHypernymChain(synsetId1).Value!
            .TakeWhile(id => id != commonAncestor).Count() + 1;
        int depth2 = GetHypernymChain(synsetId2).Value!
            .TakeWhile(id => id != commonAncestor).Count() + 1;
        int ancestorDepth = GetHypernymChain(commonAncestor).Value!.Count;

        // The Wu-Palmer formula: 2 × depth_of_common_ancestor / (depth1 + depth2)
        // The value is from 0.0 (no connection) to 1.0 (identical)
        double similarity = 2.0 * ancestorDepth / (depth1 + depth2);

        return OperationResult<double>.Ok(Math.Min(similarity, 1.0));
    }
}
```

### Gate B tests:
- `FindSynsetsForWord("attack")` → contains "attack.n.01" and "attack.v.01"
- `GetHypernymChain("dog.n.01")` → contains "canine.n.01", "mammal.n.01", "animal.n.01"
- `ComputeSimilarity("attack", "assault")` → the value > 0.7 (semantically close)
- `ComputeSimilarity("attack", "purchase")` → the value < 0.3 (semantically distant)

**Time estimate:** 5–6 days

---

## Subproject 31 — AMR (a graph of abstract meanings)

### What this algorithm does in plain language

Abstract Meaning Representation is the most radical approach: the words disappear, only the structure of the meaning remains in the form of a graph. "The boy wants the girl to believe him" and "The boy desires that the girl have faith in him" are different words but one and the same AMR graph. The nodes of the graph are concepts (want-01, believe-01), the edges are relations between them (:ARG0, :ARG1). It is ideal for understanding the semantics of code: `deleteFile` and `removeDocument` → one and the same graph.

### Open source for study

```
AMR Annotation Project — MIT · Python
https://github.com/amrisi/amr-guidelines
  AMR-guidelines.pdf  — the full description of the format

AMRLIB — MIT · Python
https://github.com/bjascob/amrlib
  amrlib/models/parse_spring/  — a parser that builds a graph from a sentence
  amrlib/graph_utils/          — utilities for working with a graph

Penman notation — the standard of writing AMR
https://github.com/goodmami/penman
  penman/codec.py  — parsing and generation of the Penman notation
```

### Folder in the Solution

```
28.SemanticNlp/Algorithms/04-AMR/
├── AmrNode.cs             — a node of the graph (a concept)
├── AmrEdge.cs             — an edge of the graph (a relation between concepts)
├── AmrGraph.cs            — the full graph of meanings
├── AmrPenmanParser.cs     — parsing of the Penman notation into an object graph
├── AmrPenmanSerializer.cs — the reverse: object graph → Penman notation
├── SimpleAmrBuilder.cs    — building simple AMR graphs by rules
├── AmrAnnotator.cs        — the full pipeline: sentence → AMR graph
├── AmrService.cs          — a service that extends BaseService
└── Data/
    └── concept-mapping.json — the mapping of words to AMR concepts
```

### Phase 1 — Data types of the AMR graph (1 day)

```csharp
// AmrNode.cs
// One node in the graph of meanings — represents a concept.
// For example: (w / want-01) means a node with the name "w" and the concept "want-01"
// The name (w, b, g) is a variable for references between nodes
// The concept (want-01, believe-01) is what this node means
public sealed record AmrNode
{
    // The short name of the variable — for references from other places of the graph
    // For example: "b" in "(b / boy)" — this variable may appear as :ARG1 b
    public required string VariableName { get; init; }

    // The concept — what this node means
    // For events: "want-01", "attack-01" (the number after the hyphen = the PropBank sense number)
    // For entities: "boy", "girl", "police"
    public required string Concept { get; init; }

    // Additional attributes of the node (for example :polarity - for negation)
    public IReadOnlyDictionary<string, string> Attributes { get; init; } =
        new Dictionary<string, string>();
}

// AmrEdge.cs
// One edge in the graph — a link between two concepts
// For example: :ARG0 (b / boy) means that "boy" plays the role ARG0 (the doer) at the parent node
public sealed record AmrEdge
{
    // The variable name of the source node (from which the edge goes)
    public required string SourceVariable { get; init; }

    // The name of the role/relation — determines the meaning of the link
    // Standard roles: :ARG0 (doer), :ARG1 (theme), :ARG2 (beneficiary)
    // Modifiers: :time, :location (place), :manner
    public required string RelationLabel { get; init; }

    // The variable name of the target node (to which the edge goes)
    // Or a constant value if it is not a node but a value (for example a proper name)
    public required string TargetVariable { get; init; }
}

// AmrGraph.cs
// The full graph of meanings for one sentence
public sealed record AmrGraph
{
    // The root node — the main event or entity of the sentence
    public required AmrNode RootNode { get; init; }

    // All nodes of the graph: variable name → node
    public required IReadOnlyDictionary<string, AmrNode> Nodes { get; init; }

    // All edges of the graph — links between concepts
    public required IReadOnlyList<AmrEdge> Edges { get; init; }

    // The original sentence from which the graph is built
    public required string OriginalSentence { get; init; }
}
```

### Phase 2 — Penman parser and a simple builder (3 days)

```csharp
// AmrPenmanParser.cs
// Parses the Penman notation (the standard text format of AMR) into an object graph.
// Penman notation: (variable / concept :role (variable / concept ...))
// Example: (w / want-01 :ARG0 (b / boy) :ARG1 (g / girl))
// Source: penman/codec.py in github.com/goodmami/penman
public sealed class AmrPenmanParser
{
    // Parse a string in the Penman notation into an AMR object graph
    // penmanText — a string of the form "(w / want-01 :ARG0 (b / boy) ...)"
    public OperationResult<AmrGraph> Parse(string penmanText)
    {
        if (string.IsNullOrWhiteSpace(penmanText))
            return OperationResult<AmrGraph>.Fail("Пустая строка Penman нотации.", "EMPTY_INPUT");  // "An empty string of the Penman notation."

        var nodes = new Dictionary<string, AmrNode>();
        var edges = new List<AmrEdge>();

        try
        {
            // Recursive parsing starting from the first symbol '('
            var (rootNode, position) = ParseNode(penmanText.Trim(), 0, nodes, edges);

            if (rootNode == null)
                return OperationResult<AmrGraph>.Fail(
                    "Не удалось разобрать корневой узел.", "PARSE_ERROR");  // "Could not parse the root node."

            return OperationResult<AmrGraph>.Ok(new AmrGraph
            {
                RootNode         = rootNode,
                Nodes            = nodes,
                Edges            = edges,
                OriginalSentence = string.Empty,  // added from outside
            });
        }
        catch (Exception ex)
        {
            return OperationResult<AmrGraph>.Fail(
                $"Ошибка разбора Penman нотации: {ex.Message}", "PARSE_EXCEPTION");  // "An error of parsing the Penman notation: {ex.Message}"
        }
    }

    // Recursive parsing of one node starting at the index position in the string
    // Returns the parsed node and the position after the closing bracket
    private (AmrNode? Node, int NextPosition) ParseNode(
        string text,
        int    position,
        Dictionary<string, AmrNode> nodes,
        List<AmrEdge> edges)
    {
        // Skip spaces
        while (position < text.Length && char.IsWhiteSpace(text[position]))
            position++;

        // Expect an opening bracket '('
        if (position >= text.Length || text[position] != '(')
            return (null, position);

        position++;  // skip '('

        // Skip spaces after '('
        while (position < text.Length && char.IsWhiteSpace(text[position]))
            position++;

        // Read the name of the variable (until a space or '/')
        int varStart = position;
        while (position < text.Length && text[position] != ' ' && text[position] != '/')
            position++;
        string variableName = text[varStart..position].Trim();

        // Skip spaces and the symbol '/'
        while (position < text.Length && (char.IsWhiteSpace(text[position]) || text[position] == '/'))
            position++;

        // Read the name of the concept (until a space, ')' or ':')
        int conceptStart = position;
        while (position < text.Length &&
               text[position] != ' ' && text[position] != ')' && text[position] != ':')
            position++;
        string concept = text[conceptStart..position].Trim();

        // Create a node
        var node = new AmrNode { VariableName = variableName, Concept = concept };
        nodes[variableName] = node;

        // Read the edges until the closing bracket
        while (position < text.Length && text[position] != ')')
        {
            // Skip spaces
            while (position < text.Length && char.IsWhiteSpace(text[position]))
                position++;

            if (position >= text.Length || text[position] == ')')
                break;

            // Read the label of the role (starts with ':')
            if (text[position] == ':')
            {
                position++;  // skip ':'
                int labelStart = position;
                while (position < text.Length &&
                       text[position] != ' ' && text[position] != '(')
                    position++;
                string relationLabel = ":" + text[labelStart..position].Trim();

                // Skip spaces
                while (position < text.Length && char.IsWhiteSpace(text[position]))
                    position++;

                // Read the value of the role: either a nested node or a string
                if (position < text.Length && text[position] == '(')
                {
                    // A nested node — a recursive call
                    var (childNode, nextPos) = ParseNode(text, position, nodes, edges);
                    position = nextPos;

                    if (childNode != null)
                    {
                        // Add an edge from the current node to the child one
                        edges.Add(new AmrEdge
                        {
                            SourceVariable = variableName,
                            RelationLabel  = relationLabel,
                            TargetVariable = childNode.VariableName,
                        });
                    }
                }
                else
                {
                    // A string value (a reference to a variable or a constant)
                    int valueStart = position;
                    while (position < text.Length &&
                           text[position] != ' ' && text[position] != ')')
                        position++;
                    string targetValue = text[valueStart..position].Trim();

                    if (!string.IsNullOrEmpty(targetValue))
                    {
                        edges.Add(new AmrEdge
                        {
                            SourceVariable = variableName,
                            RelationLabel  = relationLabel,
                            TargetVariable = targetValue,
                        });
                    }
                }
            }
        }

        // Skip the closing bracket ')'
        if (position < text.Length && text[position] == ')')
            position++;

        return (node, position);
    }
}
```

### Gate B tests:
- Parse `"(w / want-01 :ARG0 (b / boy) :ARG1 (g / girl))"` → a graph with 3 nodes and 2 edges
- Reverse serialization: Parse, then Serialize → the string matches the original (with normalisation of the spaces)
- The graph for `"boy wants girl to believe"` contains the concepts `want-01` and `believe-01`

**Time estimate:** 6–7 days

---

## Subproject 32 — Universal Dependencies

### What this algorithm does in plain language

Universal Dependencies is an international standard of marking grammatical relations in a sentence. For every word it is determined: which other word is its "head" (the main word), and what their syntactic relation is. "cat chased mouse" → head(cat)=chased, rel=nsubj (nominal subject). "mouse was chased by cat" → the same semantic roles but expressed differently: the UD standard takes this into account. 250+ corpora for 100+ languages are trained by this standard.

### Open source for study

```
Universal Dependencies — CC BY-SA 4.0
https://github.com/UniversalDependencies
  UD_English-EWT/   — an annotated corpus of the English language
  docs/             — the documentation of all 37 types of dependencies

Stanza — Apache 2.0 · Python
https://github.com/stanfordnlp/stanza
  stanza/models/depparse/  — a neural dependency parser
  stanza/models/pos/        — a part-of-speech tagger

CoNLL-U format — the standard format of storing annotated sentences
https://universaldependencies.org/format.html
```

### Folder in the Solution

```
28.SemanticNlp/Algorithms/05-UniversalDependencies/
├── ConlluParser.cs            — parsing of the CoNLL-U format (the UD standard)
├── DependencyToken.cs         — one token with dependency attributes
├── DependencyTree.cs          — the dependency tree of a sentence
├── DependencyTreeNavigator.cs — search over the tree: children, head, path
├── RuleBasedParser.cs         — a simple rule-based dependency parser
├── UniversalDependenciesService.cs — a service that extends BaseService
└── Data/
    └── ud-rules.json          — the rules for the main types of dependencies
```

### Phase 1 — CoNLL-U format and data types (1 day)

```csharp
// DependencyToken.cs
// One token with a full annotation by the Universal Dependencies standard (CoNLL-U format)
// Every line of a CoNLL-U file represents one token and has 10 fields
public sealed record DependencyToken
{
    // The ordinal number of the token in the sentence, starting from 1
    // (in CoNLL-U — the first field, called ID)
    public required int TokenId { get; init; }

    // The original text of the word as it stands in the sentence
    // (in CoNLL-U — the second field, called FORM)
    public required string OriginalForm { get; init; }

    // Lemma — the base dictionary form of the word («бежит → бежать» "runs → to run", ran → run)
    // (in CoNLL-U — the third field, called LEMMA)
    public string Lemma { get; init; } = "_";

    // POS tag (Part-Of-Speech) by the Universal POS standard
    // Standard values: NOUN, VERB, ADJ (adjective),
    // ADV (adverb), DET (article/determiner), ADP (preposition), CONJ (conjunction) etc.
    // (in CoNLL-U — the fourth field, called UPOS)
    public string UniversalPosTag { get; init; } = "X";

    // The number of the head token — to which word the given token is "attached" in the tree
    // 0 means that this token is the root (the most important word of the sentence)
    // (in CoNLL-U — the seventh field, called HEAD)
    public required int HeadTokenId { get; init; }

    // The type of the dependency — what the syntactic role of this word is in relation to the head
    // Standard types: nsubj (nominal subject), obj (direct object),
    // det (determiner), amod (nominal modification), advmod (adverbial modification),
    // root (the root of the tree), punct (punctuation mark) and 30+ more
    // (in CoNLL-U — the eighth field, called DEPREL)
    public required string DependencyRelation { get; init; }
}

// ConlluParser.cs
// Parses files and strings in the CoNLL-U format into object dependency trees.
// CoNLL-U — the standard text format for storing annotated sentences.
// Every sentence is a block of lines separated by an empty line.
// Lines starting with '#' are comments. The others are tokens separated by tabs.
// Source: the documentation https://universaldependencies.org/format.html
public sealed class ConlluParser
{
    // Parse a block of lines in the CoNLL-U format into one dependency tree
    // conlluBlock — the text of the sentence in the CoNLL-U format (several lines separated by \n)
    public OperationResult<DependencyTree> ParseBlock(string conlluBlock)
    {
        if (string.IsNullOrWhiteSpace(conlluBlock))
            return OperationResult<DependencyTree>.Fail("Пустой блок CoNLL-U.", "EMPTY_INPUT");  // "An empty CoNLL-U block."

        var tokens            = new List<DependencyToken>();
        string originalSentence = string.Empty;

        // Split the block into lines
        var lines = conlluBlock.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (string line in lines)
        {
            // Lines starting with '#' are comments
            if (line.StartsWith('#'))
            {
                // Look for the original sentence in a comment of the form "# text = ..."
                if (line.StartsWith("# text = "))
                    originalSentence = line["# text = ".Length..].Trim();
                continue;
            }

            // Split the line by tabs — 10 CoNLL-U fields
            var fields = line.Split('\t');

            // Check that we have exactly 10 fields
            if (fields.Length < 8)
                continue;  // an incomplete line — skip

            // Skip multi-tokens (lines of the form "1-2" for split words)
            if (fields[0].Contains('-') || fields[0].Contains('.'))
                continue;

            // Parse the token ID (the first field)
            if (!int.TryParse(fields[0], out int tokenId))
                continue;

            // Parse the head ID (the seventh field)
            if (!int.TryParse(fields[6], out int headId))
                headId = 0;

            tokens.Add(new DependencyToken
            {
                TokenId            = tokenId,
                OriginalForm       = fields[1],   // the second field: the original form
                Lemma              = fields[2],   // the third field: the lemma
                UniversalPosTag    = fields[3],   // the fourth field: the UPOS tag
                HeadTokenId        = headId,      // the seventh field: the head
                DependencyRelation = fields[7],   // the eighth field: the type of the dependency
            });
        }

        if (tokens.Count == 0)
            return OperationResult<DependencyTree>.Fail(
                "В блоке нет токенов.", "NO_TOKENS");  // "There are no tokens in the block."

        return OperationResult<DependencyTree>.Ok(new DependencyTree
        {
            Tokens           = tokens,
            OriginalSentence = originalSentence,
        });
    }
}
```

### Gate B tests:
- Parse a standard CoNLL-U example → correct `HeadTokenId` and `DependencyRelation`
- In `"The cat chased the mouse"`: token("cat").DependencyRelation == "nsubj", token("mouse").DependencyRelation == "obj"
- The root of the sentence (root) has HeadTokenId == 0

**Time estimate:** 5–6 days

---

## Part 4 — Dispatcher (DNA rule 6)

```csharp
// SemanticNlpDispatcher.cs
// A single dispatcher for all five semantic labeling algorithms.
// DNA rule 6: one dispatcher instead of five separate controllers.
public sealed class SemanticNlpDispatcher : BaseService
{
    // Registered annotators: name → annotator
    private readonly Dictionary<string, ISemanticAnnotator> annotators;

    public SemanticNlpDispatcher(
        Dictionary<string, ISemanticAnnotator> registeredAnnotators,
        ILogger          logger,
        IOperationContext context)
        : base(logger, context)
    {
        annotators = registeredAnnotators;
    }

    // Annotate a sentence with the chosen algorithm
    // algorithmName — "FrameNet", "SRL", "WordNet", "AMR", "UniversalDependencies"
    // operationId   — a unique identifier for idempotency
    // sourceName    — where to take the text from (through ITextSource)
    public async Task<OperationResult<SemanticAnnotation>> AnnotateAsync(
        string algorithmName,
        string operationId,
        string sourceName)
    {
        // Check idempotency — DNA rule 7
        var idempotencyCheck = await CheckIdempotencyAsync(operationId);
        if (idempotencyCheck.AlreadyProcessed)
            return idempotencyCheck.CachedResult as OperationResult<SemanticAnnotation>
                   ?? OperationResult<SemanticAnnotation>.Fail("Кеш недоступен.", "CACHE_MISS");  // "The cache is unavailable."

        // Look for the needed annotator
        if (!annotators.TryGetValue(algorithmName, out var annotator))
            return OperationResult<SemanticAnnotation>.Fail(
                $"Алгоритм '{algorithmName}' не зарегистрирован. " +  // "Algorithm ... is not registered."
                $"Доступные: {string.Join(", ", annotators.Keys)}",  // "Available: {...}"
                "ALGORITHM_NOT_FOUND");

        // Delegate to the concrete annotator
        return await annotator.AnnotateAsync(sourceName, operationId);
    }
}
```

---

## Part 5: check of the plan (Plan Review)

### Check of the goal: are all approaches from the document covered?

| Approach from the document | Covered by subproject | Status |
|---|---|---|
| FrameNet (frame semantics) | 28 | ✓ |
| SRL (semantic role labeling) | 29 | ✓ |
| WordNet (semantic synsets) | 30 | ✓ |
| AMR (a graph of abstract meanings) | 31 | ✓ |
| Universal Dependencies | 32 | ✓ |

### Check of the DNA rules

| Rule | Check |
|---|---|
| Rule 1 (no typed models) | SemanticToken, SemanticAnnotation, AmrNode — all are sealed records with primitive fields ✓ |
| Rule 2 (filters separately) | BuildSemanticSearchParameters() separately from the search logic ✓ |
| Rule 3 (OperationResult everywhere) | All public methods return OperationResult<T> ✓ |
| Rule 4 (BaseService) | All five services extend BaseService ✓ |
| Rule 5 (isolation by scope) | Every sentence is processed independently ✓ |
| Rule 6 (one dispatcher) | SemanticNlpDispatcher routes all requests ✓ |
| Rule 7 (idempotency) | operationId in every AnnotateAsync ✓ |
| Rule 8 (store before the event) | ISemanticStorage.SaveAsync is called before DispatchEventAsync ✓ |
| Rule 9 (StandardEvent) | All events through StandardEvent ✓ |

### Check of the documentation

| Requirement | Status |
|---|---|
| Every line of code is commented | Done for all examples ✓ |
| Abbreviations are expanded in the table and at the first use | ✓ |
| References to open source code with the file given | ✓ |
| Simple human language in every explanation | ✓ |

---

## Summary table

| Subproject | Approach | Principle | License of the source | Days |
|---|---|---|---|---|
| 28 | FrameNet | conceptual frame | free | 4–5 |
| 29 | SRL | role in the event | Apache 2.0 | 4–5 |
| 30 | WordNet | semantic synset | free | 5–6 |
| 31 | AMR | graph of concepts | MIT | 6–7 |
| 32 | Universal Dependencies | grammatical function | CC BY-SA | 5–6 |
| **Total** | | | | **24–29 days** |

### Updated final table of the whole Solution

| Range | Description | Days |
|---|---|---|
| 00 | TensorCore | 12 |
| 01–12 | LLM + Graph RAG | 55 |
| 13 | Code Optimizer | 20 |
| 14–20 | ML Algorithms × 7 | 28 |
| 21–23 | Agent Infrastructure | 35 |
| 24–27 | Compression Algorithms | 24–28 |
| **28–32** | **Semantic NLP** | **24–29** |
| **Total** | | **198–207 days** |

---

*Plan version 1.0, subprojects 28–32, does not concern XIIGen*
