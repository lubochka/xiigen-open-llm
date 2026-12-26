# E08 — Sentence structure vs flat text (ordinary language)
## Experiment Plan v1.0 · LlmFromScratch.sln

**Question:** does the principle of AST tokens (E06) work outside code —
on ordinary human text?

**This document does not concern XIIGen.**

---

## The hypothesis

E06 showed 93.5% accuracy on code because the C# grammar is rigid:
after `public void` the method name almost always comes.
The grammar of human language is softer, but it exists too:
after «я вчера» (I yesterday) a verb almost always comes, after «очень» (very) — an adjective.

If the AST tree (code syntax) is replaced by a sentence parse tree
(subject, predicate, object), the advantage of the structural
representation must be preserved, but it will be smaller than on code.

**Lower bound:** if the improvement on text is < 5%, the principle works
only thanks to the rigidity of compiler grammars, not universally.

**Upper bound:** if the improvement is > 15%, the principle is fundamental
and applies to all sequential data with a hierarchical structure.

---

## What changes (the E06 analogue for text)

| Parameter | Baseline | Enhanced |
|---|---|---|
| Tokenization | BPE by words and subwords | Syntactic roles from the parse tree |
| Token unit | «вчера» (yesterday), «##ого» (a subword suffix), «пошёл» (went) | `ADV`, `VERB`, `NOUN`, `SUBJ`, `OBJ` |
| Parse source | None | SpaCy (en_core_web_sm) or Stanza |
| Vocabulary | 500-2000 subwords | ~50 syntactic labels (Universal Dependencies) |
| Metric | N-gram perplexity, top1 accuracy | The same |

Universal Dependencies (UD) is a standard set of ~40 roles:
`NOUN`, `VERB`, `ADJ`, `ADV`, `PUNCT`, `DET`, `ADP`, `PRON`...
Plus dependency relations: `nsubj`, `dobj`, `amod`, `advmod`...

---

## Dataset

**Do not use** Wikipedia or books directly —
the volume is too large, the quality is hard to control.

**Use:** the first 500 sentences from each of:
- English: `nltk.corpus.gutenberg` (classic books, MIT)
- Optional: scientific abstracts from arXiv (structured English)

Why exactly these: a predictable structure, sufficient sentence length,
no internet noise, easy to load.

**Tiers (similar to E06):**
```
Tier 1: 100 sentences  ~2 000 words    < 5 seconds
Tier 2: 1 000 sentences ~20 000 words  < 60 seconds
Tier 3: 10 000 sentences ~200 000 words < 10 minutes
```

---

## Implementation (C#)

```csharp
// TextDependencyTokenizer.cs
// Calls SpaCy through a subprocess (Python) or Stanza through HTTP.
// Returns the sequence of syntactic labels for a sentence.
public sealed class TextDependencyTokenizer
{
    // Parse a sentence and return a list of UD labels.
    // For example: "The cat sat" → ["DET", "NOUN", "VERB"]
    // Or with dependencies: "The/det cat/nsubj sat/ROOT"
    public OperationResult<IReadOnlyList<string>> Parse(string sentence);

    // Normalize the labels into integers (analogue of kindToIndex in E06).
    public OperationResult<IReadOnlyList<int>> ParseToIds(string sentence);
}
```

Two implementation variants:
- **Variant A (fast):** run a Python script through `Process`,
  pass the text through stdin, receive JSON with the labels through stdout
- **Variant B (clean):** an HTTP service in Python (FastAPI + SpaCy),
  C# makes requests through `HttpClient`

Variant A is recommended for Scale 0-1 (less infrastructure).

```python
# spacy_server.py (for variant A)
import sys, json, spacy
nlp = spacy.load("en_core_web_sm")
for line in sys.stdin:
    doc = nlp(line.strip())
    labels = [token.dep_ for token in doc]  # or token.pos_ for the part of speech
    print(json.dumps(labels))
    sys.stdout.flush()
```

---

## Metrics and success criterion

**Primary metric:** top1 accuracy (analogue of E06 in 34.Experiments)

**Scaling signal:** `ud_saturation_ratio` — how many new UD labels
appear in validation vs training. It must saturate quickly
(UD has only ~40 labels — fewer than the AST types in C#).

**"Passed" criterion:** improvement ≥ 5% on Tier 1.

**Interpretation of the result:**

| Improvement | What it means |
|---|---|
| < 5% | The principle works only for rigid grammars (compilers). The hypothesis is partly true. |
| 5–15% | The principle works for hierarchical structures of any nature. |
| > 15% | The syntactic representation is fundamentally more efficient than flat subwords. |

---

## Additional test: comparison of languages

After the base test (English) run the same experiment on:
- Hebrew — a different word order, rich morphology
- Russian — free word order, cases

If the improvement holds across different languages, the principle is language-independent.
This is a direct argument for using the UD representation in multilingual models.

---

## Connection with other experiments

- **E06 (AST, code):** a direct analogue. Compare `ud_saturation_ratio`
  with `ast_saturation_ratio` — for code it must saturate more slowly
  (more node types than UD labels).
- **E07v2 (structural vector):** if E08 shows that syntactic
  roles help, this is an additional dimension for the E07v2 vector.

---

## Order of execution

```
1. Install SpaCy: pip install spacy && python -m spacy download en_core_web_sm
2. Write TextDependencyTokenizer.cs (Variant A — subprocess)
3. Write E08TextStructure.cs following the model of E06AstRoslyn.cs
4. Load Tier 1 (100 Gutenberg sentences)
5. runner.Run("E08", scale: 0)
6. Check that the UD vocabulary saturated quickly (< 40 labels)
7. If it passed → runner.Run("E08", scale: 1)
```

---

*E08 plan v1.0 — text syntax experiment · does not concern XIIGen*
