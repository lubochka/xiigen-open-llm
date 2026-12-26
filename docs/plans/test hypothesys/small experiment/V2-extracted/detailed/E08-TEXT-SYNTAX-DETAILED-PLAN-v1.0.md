# E08 — Sentence structure in ordinary language
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2` (we add a new experiment)\
**Dataset:** Moby Dick (Project Gutenberg, public domain) — 1 .txt file\
**External dependencies:** Python + SpaCy (installed once)\
**This document does not concern XIIGen.**

---

## What we do

We check: does the principle of AST tokens (structural types instead of
flat subwords) work on human text, and not on code?

Instead of Roslyn → SpaCy (Python). Instead of SyntaxKind → Universal Dependencies pos-tags.
Example: "The cat sat" → `["DET", "NOUN", "VERB"]`

---

## Step 0 — Prepare the dataset (once)

### 0a. Download the text file

```
# In the terminal (PowerShell or bash):
curl -o moby-dick.txt https://www.gutenberg.org/files/2701/2701-0.txt
```

Or in C# code at the first run:
```csharp
using var client = new HttpClient();
await File.WriteAllTextAsync("moby-dick.txt",
    await client.GetStringAsync("https://www.gutenberg.org/files/2701/2701-0.txt"));
```

The file weighs ~1.2 MB. It contains ~220 000 words.

Save the file to: `C:\Projects\llm_mvp_core\text-datasets\moby-dick.txt`
(or any path — it will be passed to `DatasetLoader.LoadText()`)

### 0b. Install Python and SpaCy

```
pip install spacy
python -m spacy download en_core_web_sm
```

Check that it works:
```python
# In Python:
import spacy
nlp = spacy.load("en_core_web_sm")
doc = nlp("The cat sat on the mat")
print([token.pos_ for token in doc])
# We expect: ['DET', 'NOUN', 'VERB', 'ADP', 'DET', 'NOUN']
```

### 0c. Create the Python script service

**Path:** `35.ExperimentsV2/Infrastructure/spacy_pos_tagger.py`

```python
#!/usr/bin/env python3
"""
Reads sentences from stdin (one sentence per line),
returns POS tags as JSON (an array of strings) to stdout.
Used from C# through Process.
"""
import sys
import json
import spacy

nlp = spacy.load("en_core_web_sm")

for line in sys.stdin:
    line = line.strip()
    if not line:
        print("[]")
        sys.stdout.flush()
        continue
    doc = nlp(line)
    tags = [token.pos_ for token in doc if not token.is_space]
    print(json.dumps(tags))
    sys.stdout.flush()
```

---

## Step 1 — Create TextDatasetLoader.cs

**Path:** `35.ExperimentsV2/Infrastructure/TextDatasetLoader.cs`

```csharp
namespace ExperimentsV2;

// TextDatasetLoader loads text files for E08.
// It splits them into sentences at full stops/exclamation marks/question marks.
public static class TextDatasetLoader
{
    // Load the first maxSentences sentences from a text file.
    // textFilePath — the absolute path to the .txt file.
    public static OperationResult<TextDatasetContents> Load(
        string textFilePath, int maxSentences)
    {
        if (!File.Exists(textFilePath))
            return OperationResult<TextDatasetContents>.Fail(
                $"File not found: {textFilePath}");

        string raw = File.ReadAllText(textFilePath, System.Text.Encoding.UTF8);

        // Split into sentences at . ! ?
        // Remove very short (< 5 words) and very long (> 50 words) ones
        var sentences = raw
            .Split(new[] { '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s =>
            {
                int words = s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
                return words >= 5 && words <= 50;
            })
            .Take(maxSentences)
            .ToList()
            .AsReadOnly();

        if (sentences.Count == 0)
            return OperationResult<TextDatasetContents>.Fail(
                "No suitable sentences in the file");

        return OperationResult<TextDatasetContents>.Ok(new TextDatasetContents
        {
            FilePath  = textFilePath,
            Sentences = sentences,
            CombinedText = string.Join(" ", sentences)
        });
    }
}

public sealed record TextDatasetContents
{
    public required string FilePath  { get; init; }
    public required IReadOnlyList<string> Sentences { get; init; }
    public required string CombinedText { get; init; }
    public int SentenceCount => Sentences.Count;
}
```

---

## Step 2 — Create SpacyPosTagger.cs

**Path:** `35.ExperimentsV2/Infrastructure/SpacyPosTagger.cs`

```csharp
using System.Diagnostics;
using System.Text.Json;

namespace ExperimentsV2;

// SpacyPosTagger calls the Python script spacy_pos_tagger.py through a subprocess.
// It passes sentences to stdin and gets POS tags from stdout as JSON.
public sealed class SpacyPosTagger : IDisposable
{
    private readonly Process _process;
    private bool _disposed;

    // scriptPath — the absolute path to spacy_pos_tagger.py
    public SpacyPosTagger(string scriptPath)
    {
        if (!File.Exists(scriptPath))
            throw new FileNotFoundException($"Script not found: {scriptPath}");

        _process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName               = "python",
                Arguments              = $"\"{scriptPath}\"",
                RedirectStandardInput  = true,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            }
        };
        _process.Start();
    }

    // Get POS tags for one sentence.
    // Returns a list of strings like ["DET", "NOUN", "VERB", "ADP", "DET", "NOUN"]
    public OperationResult<IReadOnlyList<string>> GetPosTags(string sentence)
    {
        try
        {
            // Remove line breaks from the sentence (the script reads line by line)
            string sanitized = sentence.Replace('\n', ' ').Replace('\r', ' ');
            _process.StandardInput.WriteLine(sanitized);
            _process.StandardInput.Flush();

            string? line = _process.StandardOutput.ReadLine();
            if (line == null)
                return OperationResult<IReadOnlyList<string>>.Fail("SpaCy did not answer");

            var tags = JsonSerializer.Deserialize<List<string>>(line);
            if (tags == null || tags.Count == 0)
                return OperationResult<IReadOnlyList<string>>.Fail("Empty answer from SpaCy");

            return OperationResult<IReadOnlyList<string>>.Ok(tags.AsReadOnly());
        }
        catch (Exception ex)
        {
            return OperationResult<IReadOnlyList<string>>.Fail($"SpaCy error: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _process.StandardInput.Close(); } catch { }
        try { _process.WaitForExit(2000); } catch { }
        try { _process.Kill(); } catch { }
        _process.Dispose();
    }
}
```

---

## Step 3 — Create E08TextSyntax.cs

**Path:** `35.ExperimentsV2/Experiments/E08TextSyntax.cs`

```csharp
namespace ExperimentsV2;

// E08: comparison of POS tags (structural word types) vs BPE subwords
// on ordinary English text.
// An analogue of E06 (AST vs BPE), but for human language.
// Baseline: bigram on the BPE tokens of the text (vocab 512)
// Enhanced: bigram on POS tags (vocab ~17 Universal Dependencies tags)
public sealed class E08TextSyntax
{
    // scriptPath — path to spacy_pos_tagger.py
    private readonly string _scriptPath;

    public E08TextSyntax(string scriptPath)
    {
        _scriptPath = scriptPath;
    }

    public OperationResult<ExperimentV2Result> Run(
        TextDatasetContents dataset,
        int tier = 1)
    {
        if (dataset.SentenceCount < 10)
            return OperationResult<ExperimentV2Result>.Fail("Too few sentences");

        // ── Baseline: BPE on the whole text ─────────────────────────────────────
        var t0  = Stopwatch();
        var bpeTok = new Tokenizer.BpeTokenizer();
        bpeTok.Train(dataset.CombinedText, vocabSize: 512);
        var bpeTokens = bpeTok.Encode(dataset.CombinedText);

        int bpeSplit   = (int)(bpeTokens.Count * 0.8);
        var bpeTrain   = bpeTokens.Take(bpeSplit).ToList();
        var bpeVal     = bpeTokens.Skip(bpeSplit).ToList();

        var baseBigram = new BigramModelV2();
        baseBigram.Train(bpeTrain);
        var baseEval   = baseBigram.Evaluate(bpeVal);
        if (!baseEval.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail("Baseline: " + baseEval.ErrorMessage);

        (double bpePerp, double bpeTop1, _, _) = baseEval.Value!;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: POS tags through SpaCy ───────────────────────────────────
        var t1 = Stopwatch();
        var posTokens = new List<int>();
        var posVocab  = new Dictionary<string, int>(); // tag → numeric id

        using var tagger = new SpacyPosTagger(_scriptPath);

        foreach (var sentence in dataset.Sentences)
        {
            var tagsResult = tagger.GetPosTags(sentence);
            if (!tagsResult.IsSuccess) continue;

            foreach (var tag in tagsResult.Value!)
            {
                if (!posVocab.TryGetValue(tag, out int tagId))
                    posVocab[tag] = tagId = posVocab.Count;
                posTokens.Add(tagId);
            }
        }

        if (posTokens.Count < 10)
            return OperationResult<ExperimentV2Result>.Fail(
                "SpaCy returned too few tags. Check that Python and SpaCy are installed.");

        int posSplit   = (int)(posTokens.Count * 0.8);
        var posTrain   = posTokens.Take(posSplit).ToList();
        var posVal     = posTokens.Skip(posSplit).ToList();

        var enhBigram  = new BigramModelV2();
        enhBigram.Train(posTrain);
        var enhEval    = enhBigram.Evaluate(posVal);
        if (!enhEval.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail("Enhanced: " + enhEval.ErrorMessage);

        (double posPerp, double posTop1, _, _) = enhEval.Value!;
        double enhancedMs = ElapsedMs(t1);

        // Scaling signal: how much smaller the POS vocabulary is than the BPE vocabulary
        double vocabRatio = (double)posVocab.Count / bpeTok.VocabSize;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E08-TEXT-SYNTAX",
            Tier              = tier,
            BaselinePrimary   = bpePerp,
            EnhancedPrimary   = posPerp,
            PrimaryMetricName = "perplexity",
            LowerIsBetter     = true,
            ScalingSignal     = vocabRatio,
            ScalingSignalNote = "pos_vocab_ratio (POS types / BPE types — smaller = more compact)",
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes             = $"sentences={dataset.SentenceCount}, " +
                                $"bpeTokens={bpeTokens.Count}, bpeVocab={bpeTok.VocabSize}, " +
                                $"posTokens={posTokens.Count}, posVocab={posVocab.Count} " +
                                $"({string.Join(",", posVocab.Keys.Take(10))}), " +
                                $"bpeTop1={bpeTop1:P1}, posTop1={posTop1:P1}"
        });
    }

    private static long   Stopwatch() => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t0)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t0)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

## Step 4 — Add to the Runner

E08 requires a separate run with a text dataset — not through `RunAll()`
(there are only C# files there). Add a separate method:

### Add a public method to `ExperimentRunner.cs`:

```csharp
// Run E08 with a text dataset.
// textFilePath — path to the .txt file (for example moby-dick.txt)
// scriptPath  — path to spacy_pos_tagger.py
public OperationResult<ExperimentV2Result> RunE08Text(
    string textFilePath,
    string scriptPath,
    int maxSentences = 500,
    int tier = 1)
{
    Console.Write($"[E08] Loading text ({maxSentences} sentences)... ");
    var loadResult = TextDatasetLoader.Load(textFilePath, maxSentences);
    if (!loadResult.IsSuccess)
    {
        Console.WriteLine($"ERROR: {loadResult.ErrorMessage}");
        return OperationResult<ExperimentV2Result>.Fail(loadResult.ErrorMessage);
    }
    var dataset = loadResult.Value!;
    Console.WriteLine($"{dataset.SentenceCount} sentences loaded.");

    Console.Write($"[E08] Running (POS tags through SpaCy)... ");
    var experiment = new E08TextSyntax(scriptPath);
    var result = experiment.Run(dataset, tier);

    if (!result.IsSuccess)
    {
        Console.WriteLine($"ERROR: {result.ErrorMessage}");
        return result;
    }

    var writeOp = ResultWriter.Write(result.Value!, _outputRoot);
    string fileLine = writeOp.IsSuccess ? $"-> {writeOp.Value}" : $"WRITE FAILED";

    var v = result.Value!;
    string status = v.Passed ? "PASSED" : (v.ShouldScaleUp ? "SCALE_UP" : "FAILED");
    Console.WriteLine(
        $"perplexity down baseline={v.BaselinePrimary:F2} " +
        $"enhanced={v.EnhancedPrimary:F2} delta={v.ImprovementPct:+0.0;-0.0}% | {status}");
    Console.WriteLine($"  {fileLine}");

    return result;
}
```

### In `ResultWriter.FolderName()`:
```csharp
"E08-TEXT-SYNTAX" => "E08-TEXT-SYNTAX",
```

---

## Step 5 — Run

```csharp
var runner = new ExperimentRunner(
    projectRoot: @"C:\Projects\llm_mvp_core",
    outputRoot:  @"C:\Projects\llm_mvp_core\experiments-v2");

runner.RunE08Text(
    textFilePath: @"C:\Projects\llm_mvp_core\text-datasets\moby-dick.txt",
    scriptPath:   @"C:\Projects\llm_mvp_core\35.ExperimentsV2\Infrastructure\spacy_pos_tagger.py",
    maxSentences: 500,
    tier: 1);
```

**Expected output:**
```
[E08] Loading text (500 sentences)... 500 sentences loaded.
[E08] Running (POS tags through SpaCy)...
perplexity down baseline=312.45 enhanced=8.23 delta=+97.4% | PASSED
  -> .../E08-TEXT-SYNTAX/results/run-YYYY-MM-DD-001.json
```

**Expected numbers in notes:**
```
sentences=500, bpeTokens=8420, bpeVocab=512,
posTokens=12340, posVocab=17 (NOUN,VERB,DET,ADP,ADJ,ADV,PUNCT,PRON,...),
bpeTop1=8.2%, posTop1=41.5%
```

**Interpretation:**
- `posVocab=17` — only 17 unique POS tags (against 512 BPE) — the vocabulary is tiny
- `posTop1=41%` vs `bpeTop1=8%` — POS predicts significantly better
- Compare with E06 on code: there AST top1=50% vs BPE top1=21%

---

## If Python/SpaCy is not installed

Error when running: `Script not found` or `SpaCy returned too few tags`

Check:
```
python --version         # must be 3.8+
python -m spacy info     # must show the installed models
python -m spacy validate # check that en_core_web_sm is loaded
```

If `python` is not found — try `python3` and change
in `SpacyPosTagger.cs` the line `FileName = "python"` to `FileName = "python3"`.

---

*E08 plan v1.0 · does not concern XIIGen*
