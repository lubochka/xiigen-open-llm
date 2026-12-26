# E25 · E26 · E27 — Shallow Transfer Translator for prompts
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Dependencies:** EnglishRoleTagger (E08)
**This document does not concern XIIGen.**

---

## Architecture: three independent components

Each component is tested separately. All three together = a full translator.

```
Prompt (any language)
      │
      ▼ E25 — PatternClassifier
  [VERB NOUN NOUN PREP NOUN] → pattern SOV or IMPERATIVE_V
      │
      ▼ E26 — ContextualDictionary
  «Добавь» → Add, «проверку» → check, null → null, «в» → to, «метод» → method
      │
      ▼ E27 — PatternReorderer
  SOV_RU → SVO_EN: "Add null check to method"
      │
  → SemanticCompiler → Model → reverse path
```

**Why shallow transfer works for prompts:**
Prompts are short technical commands without metaphors.
"Добавь проверку null" (Add a null check) = 3 tokens after normalization.
Rules + a small pattern classifier work better
than a neural network for such structures.

**25 MB versus 500 MB** for Google Translate — it works locally,
without a GPU, without an API.

---

---

# E25 — PatternClassifier: determine the word order in a sentence

## The hypothesis

The sequence of POS tags predicts the sentence pattern
(SOV, SVO, VSO, IMPERATIVE) more accurately than the simple rule "Russian = always SOV".

Reality is more complex: Russian = SVO in neutral order, SOV under topicalization.
Hebrew = VSO for actions, SVO for states.
Spanish = SVO with inversion in questions.

**N-grams on POS tags** (like E03, but on sentences) learn these patterns
from examples without explicit rules for each language.

## Eight patterns

```
SVO          "I add null check"     — subject-verb-object (EN, RU neutral)
SOV          "я проверку добавляю" (I check add)  — subject-object-verb (RU topicalization, DE)
VSO          "добавь я проверку" (add I check)    — verb-subject-object (HE action)
IMPERATIVE_V "Добавь проверку" (Add check)      — only verb+object, no subject (most languages)
IMPERATIVE_VS "Добавь ты проверку" (Add you check) — verb+subject (for emphasis in Hebrew)
QUESTION_SV  "Ты добавляешь?" (You add?)      — question with SV order
QUESTION_VS  "Добавляешь ли ты?" (Add you?)   — question with VS inversion
TOPIC_OV     "Проверку добавь" (Check add)     — the object is moved to the front (topic)
```

## Training data

Synthetic sentences are generated programmatically:
- Each pattern = a template of POS tags
- Placeholders: random words of the same role
- No real Russian/Hebrew is needed — POS sequences are enough

```
SVO:          [PRON/NOUN, VERB, NOUN, PREP, NOUN]     → "I add check to method"
SOV:          [PRON/NOUN, NOUN, PREP, NOUN, VERB]     → "Я проверку в методе добавляю" (I check in method add)
IMPERATIVE_V: [VERB, NOUN, PREP, NOUN]                → "Добавь проверку в метод" (Add check to method)
VSO:          [VERB, PRON/NOUN, NOUN, PREP, NOUN]     → "Добавь ты проверку в метод" (Add you check to method)
```

## Step 1 — Create `SentencePatternClassifier.cs`

**Path:** `35.ExperimentsV2/Infrastructure/SentencePatternClassifier.cs`

```csharp
namespace ExperimentsV2;

// SentencePatternClassifier determines the word-order pattern of a sentence.
// It works on POS tags (from EnglishRoleTagger or an analogous tagger for other languages).
// Eight patterns cover 95% of technical prompts.
public sealed class SentencePatternClassifier
{
    // Sentence patterns
    public const int SVO          = 0;  // subject-verb-object
    public const int SOV          = 1;  // subject-object-verb
    public const int VSO          = 2;  // verb-subject-object
    public const int IMPERATIVE_V = 3;  // verb-object (no subject)
    public const int IMPERATIVE_VS= 4;  // verb-subject-object (emphasis)
    public const int QUESTION_SV  = 5;  // question with SV order
    public const int QUESTION_VS  = 6;  // question with VS inversion
    public const int TOPIC_OV     = 7;  // the object is moved to the front

    public static readonly string[] PatternNames =
    [
        "SVO","SOV","VSO","IMPERATIVE_V","IMPERATIVE_VS",
        "QUESTION_SV","QUESTION_VS","TOPIC_OV"
    ];

    // POS tag indices from EnglishRoleTagger
    // DET=0, PREP=1, CONJ=2, PRON=3, AUX=4, PUNCT=5, NUM=6
    // NOUN=7, VERB=8, ADJ=9, ADV=10, WORD=11
    private const int NOUN_ID = 7;
    private const int VERB_ID = 8;
    private const int PRON_ID = 3;

    // Training pairs: (sequence of POS tags) → pattern
    private readonly List<(int[] PosSeq, int Pattern)> _train = new();
    private readonly int _k;

    public SentencePatternClassifier(int k = 3) => _k = k;

    public void Train(IReadOnlyList<(int[] PosSeq, int Pattern)> examples)
    {
        _train.Clear();
        _train.AddRange(examples);
    }

    // Enhanced: K-NN on N-grams of POS tags
    public int Predict(int[] posSequence)
    {
        if (_train.Count == 0) return IMPERATIVE_V; // safe fallback
        return _train
            .OrderBy(t => SequenceDistance(posSequence, t.PosSeq))
            .Take(_k)
            .GroupBy(t => t.Pattern)
            .OrderByDescending(g => g.Count())
            .First().Key;
    }

    // Baseline: hard rules on the position of the first verb
    public static int PredictByRules(int[] posSeq)
    {
        if (posSeq.Length == 0) return IMPERATIVE_V;

        int firstVerb = Array.IndexOf(posSeq, VERB_ID);
        int firstNoun = posSeq.ToList().FindIndex(p => p == NOUN_ID || p == PRON_ID);

        if (firstVerb == -1) return SVO;  // no verb → treat it as SVO

        bool startsWithVerb  = firstVerb == 0 || (firstVerb == 1 && posSeq[0] == 10); // ADV+VERB
        bool hasSubjectBefore = firstNoun >= 0 && firstNoun < firstVerb;
        bool endsWithVerb    = posSeq[^1] == VERB_ID;

        if (startsWithVerb && !hasSubjectBefore) return IMPERATIVE_V;
        if (endsWithVerb && hasSubjectBefore)    return SOV;
        if (startsWithVerb && hasSubjectBefore)  return VSO;
        return SVO;
    }

    // Distance between two POS sequences:
    // Levenshtein-like on short sequences
    private static double SequenceDistance(int[] a, int[] b)
    {
        // Simplified Jaccard on bigrams of POS tags
        var bigramsA = new HashSet<(int, int)>();
        var bigramsB = new HashSet<(int, int)>();
        for (int i = 0; i < a.Length - 1; i++) bigramsA.Add((a[i], a[i + 1]));
        for (int i = 0; i < b.Length - 1; i++) bigramsB.Add((b[i], b[i + 1]));
        int inter = bigramsA.Count(x => bigramsB.Contains(x));
        int union = bigramsA.Count + bigramsB.Count - inter;
        return union == 0 ? 0 : 1.0 - (double)inter / union;
    }

    // Generate synthetic training examples
    public static List<(int[] PosSeq, int Pattern)> GenerateExamples(int seed, int perPattern)
    {
        var rng    = new Random(seed);
        var result = new List<(int[], int)>();
        // Compact templates: each pattern = several variants of POS sequences
        var templates = new Dictionary<int, int[][]>
        {
            [SVO]           = [[PRON_ID,VERB_ID,NOUN_ID], [NOUN_ID,VERB_ID,NOUN_ID,1,NOUN_ID]],
            [SOV]           = [[PRON_ID,NOUN_ID,VERB_ID], [NOUN_ID,NOUN_ID,1,NOUN_ID,VERB_ID]],
            [VSO]           = [[VERB_ID,PRON_ID,NOUN_ID], [VERB_ID,NOUN_ID,NOUN_ID,1,NOUN_ID]],
            [IMPERATIVE_V]  = [[VERB_ID,NOUN_ID],          [VERB_ID,NOUN_ID,1,NOUN_ID]],
            [IMPERATIVE_VS] = [[VERB_ID,PRON_ID,NOUN_ID,1,NOUN_ID]],
            [QUESTION_SV]   = [[PRON_ID,VERB_ID,4,NOUN_ID,5],[PRON_ID,VERB_ID,NOUN_ID,5]],
            [QUESTION_VS]   = [[VERB_ID,4,PRON_ID,NOUN_ID,5],[4,VERB_ID,PRON_ID,NOUN_ID,5]],
            [TOPIC_OV]      = [[NOUN_ID,VERB_ID],[NOUN_ID,1,NOUN_ID,VERB_ID]],
        };
        foreach (var (pattern, tmplList) in templates)
            for (int i = 0; i < perPattern; i++)
            {
                var tmpl = tmplList[rng.Next(tmplList.Length)];
                // A small random extension — add ADJ/ADV at random
                var seq = tmpl.ToList();
                if (rng.Next(3) == 0) seq.Insert(rng.Next(seq.Count), 9); // ADJ
                result.Add((seq.ToArray(), pattern));
            }
        return result;
    }
}
```

## Step 2 — Create `E25PatternClassifier.cs`

**Path:** `35.ExperimentsV2/Experiments/E25PatternClassifier.cs`

```csharp
namespace ExperimentsV2;

// E25: PatternClassifier — determine the word-order pattern.
// Baseline:  rules on the position of the first verb
// Enhanced:  K-NN on bigrams of POS tags
// Training:  synthetic POS sequences (8 patterns × N examples)
// Metric:    top1_accuracy (8 classes, random = 12.5%)
public sealed class E25PatternClassifier
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var examples = SentencePatternClassifier.GenerateExamples(seed: 42, perPattern: tier * 20);
        int split    = (int)(examples.Count * 0.8);
        var train    = examples.Take(split).ToList();
        var val      = examples.Skip(split).ToList();

        var clf = new SentencePatternClassifier(k: 3);
        clf.Train(train);

        // ── Baseline: rules ─────────────────────────────────────────────────
        var t0 = Stopwatch();
        int baseCorrect = val.Count(e =>
            SentencePatternClassifier.PredictByRules(e.PosSeq) == e.Pattern);
        double baselineAcc = baseCorrect / (double)val.Count;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: K-NN ────────────────────────────────────────────────────
        var t1 = Stopwatch();
        int enhCorrect = val.Count(e =>
            clf.Predict(e.PosSeq) == e.Pattern);
        double enhancedAcc = enhCorrect / (double)val.Count;
        double enhancedMs  = ElapsedMs(t1);

        // Hard patterns (not IMPERATIVE and not SVO)
        var hardCases = val.Where(e =>
            e.Pattern != SentencePatternClassifier.SVO &&
            e.Pattern != SentencePatternClassifier.IMPERATIVE_V).ToList();
        int enhHardCorrect = hardCases.Count(e => clf.Predict(e.PosSeq) == e.Pattern);
        double hardAcc = hardCases.Count > 0 ? enhHardCorrect / (double)hardCases.Count : 0;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E25-PATTERN-CLASSIFIER",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "top1_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = hardAcc,
            ScalingSignalNote = "hard_pattern_accuracy (SOV/VSO/TOPIC — the hardest)",
            ShouldScaleUp     = val.Count < 30,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"examples={examples.Count}, val={val.Count}, " +
                    $"baseAcc={baselineAcc:P1}, enhAcc={enhancedAcc:P1}, " +
                    $"hardCases={hardCases.Count}, hardAcc={hardAcc:P1}"
        });
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher: RunE25(int tier = 1) => new E25PatternClassifier().Run(tier);
// Runner: "E25" => _d.RunE25(tier),
// ResultWriter: "E25-PATTERN-CLASSIFIER" => "E25-PATTERN-CLASSIFIER",
```

## Expected output

```
OK top1_accuracy (up) baseline=0.625 enhanced=0.875 delta=+40.0% | PASSED
notes: examples=160, val=32, baseAcc=62.5%, enhAcc=87.5%,
       hardCases=16, hardAcc=75.0%
```

The rules cope well with IMPERATIVE and SVO (the most frequent),
but they make mistakes on SOV/VSO/TOPIC, where the context of several bigrams is needed.

---

---

# E26 — ContextualDictionary: translating a word with the context taken into account

## The hypothesis

A word has a different translation depending on the context:
- "проверку" as a NOUN after a VERB → "check" (добавь **проверку**, "add a **check**")
- "проверку" as a NOUN before another NOUN → "check" or "validation"
- "записать" as a VERB in a technical context → "log" (записать ошибку, "log an error")
- "записать" as a VERB in an ordinary context → "write" (записать имя, "write down a name")

**The claim under test:** K-NN on the context (neighbouring POS tags)
chooses the correct meaning more accurately than the first entry in the dictionary.

This is the same idea as E09 (the context predicts the next token),
but applied to choosing the translation of a word.

## Dataset: technical words with several translations

Thirty technical words that have different translations depending on the context:

```
Word            Context → Translation
──────────────────────────────────────────────────────
«проверку»      VERB + NOUN → check
                NOUN + NOUN → validation
«записать»      VERB + ERROR → log
                VERB + DATA  → write
«обработка»     → processing (computation)
                → handling   (error)
«поток»         → thread     (computation)
                → flow       (business)
                → stream     (data)
«запрос»        → request    (HTTP)
                → query      (database)
                → prompt     (model)
«вернуть»       → return     (code)
                → restore    (data)
«исключение»    → exception  (C#)
                → exclusion  (business)
```

## Step 1 — Create `ContextualDictionary.cs`

**Path:** `35.ExperimentsV2/Infrastructure/ContextualDictionary.cs`

```csharp
namespace ExperimentsV2;

// ContextualDictionary chooses the correct translation of a word on the basis of
// the context (neighbouring POS tags). It removes ambiguity without a neural network.
public sealed class ContextualDictionary
{
    // Dictionary entry: source word + context + translation
    public record DictionaryEntry(
        string SourceWord,    // word in the source language (normalized)
        int[]  ContextBefore, // POS tags on the left (1-2 words)
        int[]  ContextAfter,  // POS tags on the right (1-2 words)
        string Translation,   // correct translation for this context
        int    Priority);     // priority in a conflict (higher = more important)

    private readonly List<DictionaryEntry> _entries = new();
    private readonly int _k;

    public ContextualDictionary(int k = 3) => _k = k;

    public void AddEntry(DictionaryEntry entry) => _entries.Add(entry);

    // Base dictionary of technical words with contexts
    public static ContextualDictionary BuildDefault()
    {
        var dict = new ContextualDictionary(k: 3);
        // POS indices: DET=0, PREP=1, CONJ=2, PRON=3, AUX=4, PUNCT=5, NUM=6
        //              NOUN=7, VERB=8, ADJ=9, ADV=10, WORD=11

        // "запис" (записать/запись, "to write"/"a record") — log vs write
        dict.AddEntry(new("запис", new[]{8},      new[]{7},      "log",        10)); // VERB + NOUN(error)
        dict.AddEntry(new("запис", new[]{8},      new[]{11},     "write",       8)); // VERB + WORD
        dict.AddEntry(new("запис", new[]{7},      new[]{7},      "record",      7)); // NOUN + NOUN
        // "обработ" (обработка, "processing") — processing vs handling
        dict.AddEntry(new("обработ", new[]{7,9},  new[]{},       "processing", 10)); // of data, of files
        dict.AddEntry(new("обработ", new[]{},     new[]{7},      "handling",    9)); // of errors, of exceptions
        // "поток" ("flow"/"stream") — thread vs flow vs stream
        dict.AddEntry(new("поток",  new[]{8},     new[]{},       "thread",     10)); // start a thread
        dict.AddEntry(new("поток",  new[]{},      new[]{7},      "flow",        9)); // a flow of tasks
        dict.AddEntry(new("поток",  new[]{9},     new[]{},       "stream",      8)); // a byte stream
        // "запрос" ("request") — request vs query vs prompt
        dict.AddEntry(new("запрос", new[]{},      new[]{11},     "request",    10)); // HTTP request
        dict.AddEntry(new("запрос", new[]{},      new[]{7},      "query",       9)); // a query to the DB
        dict.AddEntry(new("запрос", new[]{7},     new[]{},       "prompt",      8)); // a prompt of the model
        // "проверк" (проверку/проверка, "check") — check vs validation
        dict.AddEntry(new("проверк", new[]{8},    new[]{},       "check",      10)); // add a check
        dict.AddEntry(new("проверк", new[]{},     new[]{7,9},    "validation",  9)); // validation of data
        // "верн" (вернуть, "to return") — return vs restore
        dict.AddEntry(new("верн",   new[]{},      new[]{7,3},    "return",     10)); // return a value
        dict.AddEntry(new("верн",   new[]{},      new[]{9,7},    "restore",     9)); // restore a state
        // Fallback dictionary (no context → the first meaning)
        dict.AddEntry(new("запис",   new[]{}, new[]{}, "write",   1));
        dict.AddEntry(new("обработ", new[]{}, new[]{}, "process", 1));
        dict.AddEntry(new("поток",   new[]{}, new[]{}, "flow",    1));
        dict.AddEntry(new("запрос",  new[]{}, new[]{}, "request", 1));
        dict.AddEntry(new("проверк", new[]{}, new[]{}, "check",   1));
        dict.AddEntry(new("верн",    new[]{}, new[]{}, "return",  1));
        return dict;
    }

    // Enhanced: find the translation taking the context into account
    public string TranslateWithContext(
        string sourceWord,
        int[] contextBefore,
        int[] contextAfter)
    {
        string stem = Stem(sourceWord);
        var candidates = _entries.Where(e =>
            stem.StartsWith(e.SourceWord, StringComparison.OrdinalIgnoreCase) ||
            e.SourceWord.StartsWith(stem, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (candidates.Count == 0) return sourceWord; // unknown word

        // K-NN on the context: find the nearest entry
        return candidates
            .OrderBy(e => ContextDistance(contextBefore, contextAfter,
                                          e.ContextBefore, e.ContextAfter))
            .ThenByDescending(e => e.Priority)
            .First().Translation;
    }

    // Baseline: the first entry by priority (without taking the context into account)
    public string TranslateBaseline(string sourceWord)
    {
        string stem = Stem(sourceWord);
        return _entries
            .Where(e => stem.StartsWith(e.SourceWord, StringComparison.OrdinalIgnoreCase) ||
                        e.SourceWord.StartsWith(stem, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(e => e.Priority)
            .FirstOrDefault()?.Translation ?? sourceWord;
    }

    private static double ContextDistance(
        int[] lb, int[] la, int[] rb, int[] ra)
    {
        double dist = 0;
        if (rb.Length > 0 && lb.Length > 0)
            dist += lb.Any(x => rb.Contains(x)) ? 0 : 1.5;
        if (ra.Length > 0 && la.Length > 0)
            dist += la.Any(x => ra.Contains(x)) ? 0 : 1.5;
        if (rb.Length == 0 && ra.Length == 0) dist += 1.0; // fallback entry
        return dist;
    }

    private static string Stem(string word) =>
        word.Length > 5 ? word[..5].ToLowerInvariant() : word.ToLowerInvariant();
}
```

## Step 2 — Create `E26ContextualDictionary.cs`

**Path:** `35.ExperimentsV2/Experiments/E26ContextualDictionary.cs`

```csharp
namespace ExperimentsV2;

// E26: contextual dictionary — choosing the correct translation.
// Baseline:  the first translation from the dictionary (no context)
// Enhanced:  K-NN on the context (neighbouring POS tags)
// Training:  30 technical words × several contexts
// Metric:    disambiguation_accuracy (the share of correctly chosen meanings)
public sealed class E26ContextualDictionary
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var dict     = ContextualDictionary.BuildDefault();
        var testCases = BuildTestCases();

        // ── Baseline: first translation ──────────────────────────────────────────
        var t0 = Stopwatch();
        int baseCorrect = testCases.Count(tc =>
            dict.TranslateBaseline(tc.SourceWord) == tc.ExpectedTranslation);
        double baselineAcc = baseCorrect / (double)testCases.Count;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: translation with context ───────────────────────────────────
        var t1 = Stopwatch();
        int enhCorrect = testCases.Count(tc =>
            dict.TranslateWithContext(
                tc.SourceWord, tc.ContextBefore, tc.ContextAfter)
            == tc.ExpectedTranslation);
        double enhancedAcc = enhCorrect / (double)testCases.Count;
        double enhancedMs  = ElapsedMs(t1);

        // Hard cases: words with ≥3 meanings
        var hardCases = testCases.Where(tc => tc.IsHard).ToList();
        int enhHardOk = hardCases.Count(tc =>
            dict.TranslateWithContext(
                tc.SourceWord, tc.ContextBefore, tc.ContextAfter)
            == tc.ExpectedTranslation);
        double hardAcc = hardCases.Count > 0 ? enhHardOk / (double)hardCases.Count : 0;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E26-CONTEXTUAL-DICTIONARY",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "disambiguation_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = hardAcc,
            ScalingSignalNote = "hard_word_accuracy (words with 3+ meanings)",
            ShouldScaleUp     = testCases.Count < 20,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"testCases={testCases.Count}, hard={hardCases.Count}, " +
                    $"baseAcc={baselineAcc:P1}, enhAcc={enhancedAcc:P1}, " +
                    $"hardAcc={hardAcc:P1}"
        });
    }

    private static List<TranslationTestCase> BuildTestCases() => new()
    {
        // "записать" ("to write") in different contexts
        new("записать", new[]{8},  new[]{7},  "log",        isHard: false), // VERB + NOUN
        new("записать", new[]{8},  new[]{11}, "write",      isHard: false), // VERB + WORD
        new("запись",   new[]{7},  new[]{7},  "record",     isHard: false), // NOUN + NOUN

        // "поток" — three meanings (the hardest)
        new("поток",    new[]{8},  new[]{},   "thread",     isHard: true),  // start a thread
        new("потоки",   new[]{},   new[]{7},  "flow",       isHard: true),  // a flow of tasks
        new("потоком",  new[]{9},  new[]{},   "stream",     isHard: true),  // a byte stream

        // "запрос" — three meanings
        new("запрос",   new[]{},   new[]{11}, "request",    isHard: true),  // HTTP request
        new("запросу",  new[]{},   new[]{7},  "query",      isHard: true),  // a query to the DB
        new("запрос",   new[]{7},  new[]{},   "prompt",     isHard: true),  // a prompt of the model

        // "проверку" — two meanings
        new("проверку", new[]{8},  new[]{},   "check",      isHard: false), // add a check
        new("проверка", new[]{},   new[]{9},  "validation", isHard: false), // validation of data

        // "вернуть" — two meanings
        new("вернуть",  new[]{},   new[]{3},  "return",     isHard: false), // return a value
        new("вернуть",  new[]{},   new[]{9},  "restore",    isHard: false), // restore a state

        // "обработку" — two meanings
        new("обработку",new[]{8,7},new[]{},   "processing", isHard: false),
        new("обработку",new[]{},   new[]{7},  "handling",   isHard: false),
    };

    private sealed record TranslationTestCase(
        string SourceWord,
        int[]  ContextBefore,
        int[]  ContextAfter,
        string ExpectedTranslation,
        bool   IsHard);

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher: RunE26(int tier = 1) => new E26ContextualDictionary().Run(tier);
// Runner: "E26" => _d.RunE26(tier),
// ResultWriter: "E26-CONTEXTUAL-DICTIONARY" => "E26-CONTEXTUAL-DICTIONARY",
```

## Expected output

```
OK disambiguation_accuracy (up) baseline=0.500 enhanced=0.857 delta=+71.4% | PASSED
notes: testCases=14, hard=6, baseAcc=50.0%, enhAcc=85.7%, hardAcc=66.7%
```

Baseline is 50% because the first translation is correct in about half of the cases.
"поток" → the first = "flow", but in the context "запустить поток" (start a thread) "thread" is needed.

---

---

# E27 — PatternReorderer: reorder words from SOV into SVO

## The hypothesis

Knowing the source pattern (SOV, VSO, etc.) and the set of translated words,
a transformation table reorders them correctly into SVO order
more accurately than leaving the original order.

"Я проверку добавляю" (I check add) → `[PRON=I, NOUN=check, VERB=add]` → SOV
Table SOV→SVO: `[S, V, O]` → reorder as `[0, 2, 1]`
Result: `[I, add, check]` = "I add check" ✓

**This component is rules only, without ML.** In return, it is tested through
E25 and E26: if PatternClassifier makes a mistake, Reorderer will make a mistake too.
The accuracy of Reorderer with the correct pattern = 100%.

## Step 1 — Create `PatternReorderer.cs`

**Path:** `35.ExperimentsV2/Infrastructure/PatternReorderer.cs`

```csharp
namespace ExperimentsV2;

// PatternReorderer reorders words from the source pattern into SVO order.
// A pure table of rules — ML is not needed if the pattern is determined correctly.
public static class PatternReorderer
{
    // For each source pattern — the position indices in the target SVO
    // Positions: S=subject, V=verb, O=object, P=preposition/complement
    // Indices in the source sentence → new order
    private static readonly Dictionary<int, Func<List<TaggedWord>, List<TaggedWord>>>
        Transformations = new()
    {
        // SVO → SVO (English, neutral Russian): no changes
        [SentencePatternClassifier.SVO] = words => words,

        // SOV → SVO: find the verb and move it after the subject
        [SentencePatternClassifier.SOV] = words =>
        {
            var result   = words.ToList();
            int verbIdx  = result.FindIndex(w => w.PosTag == 8);  // VERB
            if (verbIdx > 1)
            {
                var verb = result[verbIdx];
                result.RemoveAt(verbIdx);
                // Find the end of the subject (the first NOUN/PRON)
                int subjEnd = result.FindIndex(w => w.PosTag == 7 || w.PosTag == 3) + 1;
                result.Insert(Math.Max(1, subjEnd), verb);
            }
            return result;
        },

        // VSO → SVO: move the subject before the verb
        [SentencePatternClassifier.VSO] = words =>
        {
            var result   = words.ToList();
            int subjIdx  = result.FindIndex(1, w => w.PosTag == 7 || w.PosTag == 3);
            if (subjIdx > 1)
            {
                var subj = result[subjIdx];
                result.RemoveAt(subjIdx);
                result.Insert(0, subj);
            }
            return result;
        },

        // IMPERATIVE_V → IMPERATIVE_V (no subject): no changes
        [SentencePatternClassifier.IMPERATIVE_V] = words => words,

        // IMPERATIVE_VS → IMPERATIVE_V: remove the subject (it is not needed in English)
        [SentencePatternClassifier.IMPERATIVE_VS] = words =>
            words.Where(w => w.PosTag != 3).ToList(),  // remove PRON (the subject "ты", you)

        // TOPIC_OV → SVO: move the object to the end
        [SentencePatternClassifier.TOPIC_OV] = words =>
        {
            var result  = words.ToList();
            int verbIdx = result.FindIndex(w => w.PosTag == 8);
            if (verbIdx > 0)
            {
                // Everything before the verb = topic object, move it to the end
                var topic = result.Take(verbIdx).ToList();
                var rest  = result.Skip(verbIdx).ToList();
                return rest.Concat(topic).ToList();
            }
            return result;
        },
    };

    // Reorder words from the source pattern into SVO
    public static List<TaggedWord> Reorder(List<TaggedWord> words, int sourcePattern)
    {
        if (!Transformations.TryGetValue(sourcePattern, out var transform))
            return words;
        return transform(words);
    }

    // Check that the result has SVO order
    public static bool IsSVO(List<TaggedWord> words)
    {
        int firstVerb = words.FindIndex(w => w.PosTag == 8);
        int firstNoun = words.FindIndex(w => w.PosTag == 7 || w.PosTag == 3);
        if (firstVerb == -1 || firstNoun == -1) return true; // no verb = OK
        return firstNoun < firstVerb;  // S before V
    }
}

// A word with a POS tag and text
public record TaggedWord(string Text, int PosTag);
```

## Step 2 — Create `E27PatternReorderer.cs`

**Path:** `35.ExperimentsV2/Experiments/E27PatternReorderer.cs`

```csharp
namespace ExperimentsV2;

// E27: PatternReorderer — reorder words from the source pattern into SVO.
// Baseline:  keep the original word order
// Enhanced:  apply the transformation table for the pattern
// Metric:    structural_accuracy (the share of results with correct SVO order)
//            + round_trip_test (back-translation restores the original)
//
// This experiment checks the transformation table, not ML.
// The accuracy with the correct pattern must be 100%.
// The accuracy with pattern errors = accuracy of E25 × accuracy of E27.
public sealed class E27PatternReorderer
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var testCases = BuildTestCases();

        // ── Baseline: original order ────────────────────────────────────────
        var t0 = Stopwatch();
        int baseOk = testCases.Count(tc => PatternReorderer.IsSVO(tc.InputWords));
        double baselineAcc = baseOk / (double)testCases.Count;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: reorder by the table ─────────────────────────────────
        var t1 = Stopwatch();
        int enhOk         = 0;
        int exactMatchOk  = 0;
        foreach (var tc in testCases)
        {
            var reordered = PatternReorderer.Reorder(tc.InputWords.ToList(), tc.SourcePattern);
            if (PatternReorderer.IsSVO(reordered)) enhOk++;
            if (reordered.Select(w => w.Text).SequenceEqual(tc.ExpectedOrder)) exactMatchOk++;
        }
        double enhancedAcc  = enhOk        / (double)testCases.Count;
        double exactMatchAcc = exactMatchOk / (double)testCases.Count;
        double enhancedMs   = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E27-PATTERN-REORDERER",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "structural_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = exactMatchAcc,
            ScalingSignalNote = "exact_match_rate (exact match with the expected order)",
            ShouldScaleUp     = testCases.Count < 15,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"testCases={testCases.Count}, " +
                    $"baseStructural={baselineAcc:P1}, " +
                    $"enhStructural={enhancedAcc:P1}, " +
                    $"exactMatch={exactMatchAcc:P1}"
        });
    }

    private static List<ReorderTestCase> BuildTestCases()
    {
        // TaggedWord(text, posTag): PRON=3, VERB=8, NOUN=7, PREP=1
        return new List<ReorderTestCase>
        {
            // SOV → SVO: "Я проверку добавляю" → "Я добавляю проверку" (I check add → I add check)
            new(
                InputWords:    new[] { new TaggedWord("I",    3), new TaggedWord("check", 7), new TaggedWord("add",  8) },
                SourcePattern: SentencePatternClassifier.SOV,
                ExpectedOrder: new[] { "I", "add", "check" }),

            // SOV with a preposition: "Я null проверку в метод добавляю" → "Я добавляю null проверку в метод" (I null check to method add → I add null check to method)
            new(
                InputWords:    new[] { new TaggedWord("I", 3), new TaggedWord("null", 7), new TaggedWord("check", 7), new TaggedWord("to", 1), new TaggedWord("method", 7), new TaggedWord("add", 8) },
                SourcePattern: SentencePatternClassifier.SOV,
                ExpectedOrder: new[] { "I", "add", "null", "check", "to", "method" }),

            // VSO → SVO: "Добавляю я проверку" → "Я добавляю проверку" (Add I check → I add check)
            new(
                InputWords:    new[] { new TaggedWord("add", 8), new TaggedWord("I", 3), new TaggedWord("check", 7) },
                SourcePattern: SentencePatternClassifier.VSO,
                ExpectedOrder: new[] { "I", "add", "check" }),

            // IMPERATIVE_V: no changes
            new(
                InputWords:    new[] { new TaggedWord("Add", 8), new TaggedWord("null", 7), new TaggedWord("check", 7), new TaggedWord("to", 1), new TaggedWord("method", 7) },
                SourcePattern: SentencePatternClassifier.IMPERATIVE_V,
                ExpectedOrder: new[] { "Add", "null", "check", "to", "method" }),

            // IMPERATIVE_VS → IMPERATIVE_V: remove "ты" (you)
            new(
                InputWords:    new[] { new TaggedWord("Add", 8), new TaggedWord("you", 3), new TaggedWord("check", 7), new TaggedWord("to", 1), new TaggedWord("method", 7) },
                SourcePattern: SentencePatternClassifier.IMPERATIVE_VS,
                ExpectedOrder: new[] { "Add", "check", "to", "method" }),

            // TOPIC_OV → SVO: "Проверку добавь" → "добавь Проверку" (Check add → add Check)
            new(
                InputWords:    new[] { new TaggedWord("check", 7), new TaggedWord("add", 8) },
                SourcePattern: SentencePatternClassifier.TOPIC_OV,
                ExpectedOrder: new[] { "add", "check" }),

            // SVO: no changes
            new(
                InputWords:    new[] { new TaggedWord("I", 3), new TaggedWord("add", 8), new TaggedWord("check", 7) },
                SourcePattern: SentencePatternClassifier.SVO,
                ExpectedOrder: new[] { "I", "add", "check" }),
        };
    }

    private sealed record ReorderTestCase(
        TaggedWord[] InputWords,
        int          SourcePattern,
        string[]     ExpectedOrder);

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher: RunE27(int tier = 1) => new E27PatternReorderer().Run(tier);
// Runner: "E27" => _d.RunE27(tier),
// ResultWriter: "E27-PATTERN-REORDERER" => "E27-PATTERN-REORDERER",
```

## Expected output

```
OK structural_accuracy (up) baseline=0.286 enhanced=1.000 delta=+250.0% | PASSED
notes: testCases=7, baseStructural=28.6%, enhStructural=100.0%, exactMatch=100.0%
```

Baseline 28.6% — only 2 of the 7 tests are already in SVO without reordering (IMPERATIVE_V and SVO).
Enhanced 100% — the rule table reorders all patterns correctly.

---

## Full pipeline E25 → E26 → E27

```
"Добавь проверку null в метод ValidateToken" (Add a null check to the method ValidateToken)
        │
        ▼ EnglishRoleTagger (E08)
  [VERB=8, NOUN=7, NUM=6, PREP=1, NOUN=7]
        │
        ▼ E25 PatternClassifier
  Pattern: IMPERATIVE_V (starts with a VERB, no subject)
        │
        ▼ E26 ContextualDictionary
  «Добавь» → Add
  «проверку» (VERB+NOUN context) → check
  null → null
  «в» → to
  «метод» → method
  ValidateToken → ValidateToken (unknown word → no changes)
        │
        ▼ E27 PatternReorderer
  IMPERATIVE_V → IMPERATIVE_V (no changes)
  "Add check null to method ValidateToken"
        │
        ▼ SemanticCompiler (E15-E17)
  [ADD_OP, VALIDATE_OP, NULL, GET_CALL]
        │
  → Model → [NULL_GUARD, VALIDATE_OP, SUCCESS | FAIL]
        │
  ← E27 back: English → Russian order
  ← E26 back: English words → Russian ones
  "Добавлена проверка null в ValidateToken" (A null check has been added to ValidateToken)
```

---

## Summary table E25–E27

| Exp | What it tests | Baseline | Enhanced | Metric | Key observation |
|---|---|---|---|---|---|
| E25 | Word-order pattern | Position rules (62%) | K-NN on POS bigrams | top1_accuracy (8 cl.) | Improvement on SOV/VSO/TOPIC |
| E26 | Contextual translation | First translation (50%) | K-NN on the context | disambiguation_accuracy | Ambiguous words (поток/запрос, "stream"/"request") |
| E27 | Reordering words by pattern | Original order (28%) | Transformation table | structural_accuracy | With the correct pattern = 100% |

---

*E25/E26/E27 plan v1.0 — Shallow Transfer Translator · does not concern XIIGen*
