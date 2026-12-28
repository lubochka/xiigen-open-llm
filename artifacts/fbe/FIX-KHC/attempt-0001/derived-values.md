# Machine-verifiable values of the document: where each one comes from

Date of re-derivation: 12 November 2026, 19:49.

## Method of obtaining

All values below were obtained mechanically in one pass, not carried over
from earlier rounds:

- line numbers and line counts: from the LIVE tree: `grep -n` over the file and
  `wc -l`;
- source fingerprints: `git hash-object <path>` over the live tree;
- fingerprints of libraries and foreign files: from the re-taken evidence of the arms
  `arm-before/assembly-stamp.txt`, `arm-after/assembly-stamp.txt`,
  `arm-before/source-stamp.txt`, `arm-after/source-stamp.txt`, that is, from
  the very files that the document refers to.

## Live tree: the labeller `12.SemanticCompiler/Prediction/FileActionKnn.cs`

| Quantity | Value | Instrument |
|---|---|---|
| line count now | 239 | `wc -l` |
| line count in the head | 201 | `git show HEAD:… \| wc -l` |
| `internal static SyntaxNode Parse` | line 22 | `grep -n` |
| `public static int Label(string` | line 33 | `grep -n` |
| `internal static int Label(SyntaxNode` | line 53 | `grep -n` |
| `public static float\[\] FeatureVector(string` | line 142 | `grep -n` |
| `internal static float\[\] FeatureVector(SyntaxNode` | line 151 | `grep -n` |
| `public int Predict` | line 203 | `grep -n` |
| `OrderBy` | lines 209, 212 | `grep -n`; the second address is `OrderByDescending` in line 212, it is caught by a search for the same substring |
| `OrderByDescending` | line 212 | `grep -n` |
| `ThenBy` | line 213 | `grep -n` |
| `private static double CosineDistance` | line 219 | `grep -n` |
| `public FileActionKnnPredictor` | line 190 | `grep -n` |
| file fingerprint | `a80489ddf372ca879d4430b54853658afdd17d83` | `git hash-object` |

## Fingerprints of the changed sources before and after the transfer, instrument `git rev-parse`

These values are quoted in the table of the first section of the document. They also lie in
the arm markers (`arm-before/source-stamp.txt` and `arm-after/source-stamp.txt`);
here they are also given with the history instrument, so that the declared scope of the extract is
closed completely.

**An important caveat about the instrument, and I myself stumbled on it while closing this**
**gap.** At first I took `git rev-parse HEAD:<path>` and got
the **after** values instead of the **before** values. The reason: the transfer is already published
by commit `07dfcbe36af`, so the head contains it, not the state before it.
The right address of the "before" state is the parent of the publication. This is the same class of defect
as an outdated pin in a project document: a reference is right only relative to the
slice in which it was taken.

| Object | before the transfer, `07dfcbe36af^` | after the transfer, `07dfcbe36af` |
|---|---|---|
| `12.SemanticCompiler/Prediction/FileActionKnn.cs` | `1f967628d150ce5affe691321c457fde682e36dc` | `a80489ddf372ca879d4430b54853658afdd17d83` |
| `12.SemanticCompiler/SemanticCompilerFacade.cs` | `7f4f316954a78f1f1e3b3e5074c4e45de58dc5d9` | `0c861c30755cd15f81fa208f9671b2846ae3e04d` |

Instrument: `git rev-parse 07dfcbe36af^:<path>` and `git rev-parse 07dfcbe36af:<path>`.
The head at the moment of this record is `040d2039aa2b`, and it is already past the publication,
so `HEAD` is not suitable for the "before" state.

## What physically lies on lines 138-139 of the labeller now

```
            predefined.Keyword.RawKind == (int)SyntaxKind.IntKeyword);
    }
```

## Live tree: the facade `12.SemanticCompiler/SemanticCompilerFacade.cs`

| Quantity | Value | Instrument |
|---|---|---|
| line count now | 405 | `wc -l` |
| direct text parses | lines 281,374 | `grep -n` |
| call of the parse helper | line 259 | `grep -n` |
| file fingerprint | `0c861c30755cd15f81fa208f9671b2846ae3e04d` | `git hash-object` |

## Library fingerprints from the re-taken evidence of the arms, instrument `git hash-object`

| Object | arm "before" | arm "after" |
|---|---|---|
| `SemanticCompiler.dll` | `7ddcf34af37640e4d75267c69bae1772cd4ac009` | `6cb03875031e543a925ddb201b75b4a7e8766c86` |
| `LlmFromScratch.Tests.dll` | `17b53bac28b0f0679ba2f6fc5a25e7b4859611f9` | `154bd278f072b947d5263cf315df2c10df4127bd` |

## Fingerprints of foreign files from the evidence of the arms, instrument `git hash-object`

| Object | arm "before" | arm "after" | matched |
|---|---|---|---|
| `R0201SummaryRawProvenanceTests.cs` | `073a00676ede9f08662ae2cb0a32a93596db1c62` | `073a00676ede9f08662ae2cb0a32a93596db1c62` | yes |
| `summarize-test-batches.ps1` | `800fdc32e1a2774f10d036eceb49b382b27d612b` | `800fdc32e1a2774f10d036eceb49b382b27d612b` | yes |

## Fingerprints of check files from the evidence of the arms, instrument `git hash-object`

| Object | arm "before" | arm "after" | matched |
|---|---|---|---|
| `FileActionPreparationLearningTests.cs` | `8e90cdd5ddcc51ae19138948956a09e3394e4a6a` | `8e90cdd5ddcc51ae19138948956a09e3394e4a6a` | yes |
| `FileActionPreparationFixture.cs` | `e7226ed0f5dea104541070b6e34c165fb0613374` | `e7226ed0f5dea104541070b6e34c165fb0613374` | yes |

## Expense from the evidence of the arms

| Arm | allocated over the window | evidence |
|---|---:|---|
| before | 5004544 bytes | `arm-before/alone/prepared-pairs-observation.md` |
| after | 4966168 bytes | `arm-after/alone/prepared-pairs-observation.md` |
