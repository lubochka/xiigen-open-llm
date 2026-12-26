# Tests for code editing: fuzzy matching and multi-patch
## Plan v1.0

**Project:** `LlmFromScratch.sln` — `Tests/` and `21.AgentInfrastructure/Editing/`
**This document does not concern XIIGen.**

---

## What we test and why

From the Aider research: **without fuzzy matching the number of errors in applying a patch**
**grows 9 times.** The LLM often returns a search text with
insignificant differences — an extra space, a different line break, a shift
of indentation. The current `FileChangeApplier` uses `StringComparison.Ordinal`
and in such cases returns `PATCH_NOT_FOUND` instead of a successful application.

**Two improvements — two sets of tests:**

| Improvement | Tests | Status before |
|---|---|---|
| Fuzzy matching (whitespace normalization) | 8 tests | FAIL — not implemented |
| Multiple patches (ApplyManyPatchesAsync) | 6 tests | FAIL — the method does not exist |
| False-CONJ in ComplexTaskDecomposer | 4 tests | FAIL — not protected |

TDD order: write the tests → see FAIL → implement → PASS.

---

## Part 1: Fuzzy matching in FileChangeApplier

### New interface

```csharp
// Add to FileChangeApplier.cs next to ApplyPatchAsync:
public async Task<OperationResult<bool>> ApplyPatchFuzzyAsync(
    string filePath,
    string searchText,
    string replacementText)
```

**Algorithm (two passes):**
```
Pass 1: exact match (Ordinal) — no changes
Pass 2 (if Pass 1 → PATCH_NOT_FOUND):
  1. Normalize searchText: remove trailing spaces, unify CRLF→LF
  2. Normalize content in the same way
  3. Search for the normalized searchText in the normalized content
  4. If found → apply the replacement to the ORIGINAL content
     (the replacement finds the right range through the mapping of normalized positions)
  5. If not found → PATCH_NOT_FOUND (no changes)
```

Important: the application goes to the **original** content — not the normalized one.
Normalization only for the search, not for the result.

### Tests (add to AgentInfrastructureTests.cs)

```csharp
// ── FileChangeApplier — Fuzzy matching ───────────────────────────────────────

[Fact]
public async Task FileChangeApplier_TrailingSpaceInSearch_MatchesFuzzy()
{
    // The LLM returned a search text with an extra space at the end
    var reader = new InMemoryCodeReader(new Dictionary<string, string>
    {
        ["src/foo.cs"] = "int x = 1;\nint y = 2;"
    });
    var writer = new InMemoryCodeWriter();
    var applier = new FileChangeApplier(reader, writer);

    // The exact match will fail — there is an extra space
    var exactResult = await applier.ApplyPatchAsync("src/foo.cs", "int x = 1; ", "int x = 42;");
    Assert.Equal("PATCH_NOT_FOUND", exactResult.ErrorCode);

    // The fuzzy match must work
    var fuzzyResult = await applier.ApplyPatchFuzzyAsync("src/foo.cs", "int x = 1; ", "int x = 42;");
    Assert.True(fuzzyResult.IsSuccess);
    Assert.Equal("int x = 42;\nint y = 2;", writer.Written["src/foo.cs"]);
}

[Fact]
public async Task FileChangeApplier_CrlfVsLf_MatchesFuzzy()
{
    // A file with LF, the LLM returned CRLF in the search text
    var reader = new InMemoryCodeReader(new Dictionary<string, string>
    {
        ["src/foo.cs"] = "void M()\n{\n    return;\n}"
    });
    var writer  = new InMemoryCodeWriter();
    var applier = new FileChangeApplier(reader, writer);

    string searchWithCrlf  = "void M()\r\n{\r\n    return;\r\n}";
    string replacement     = "void M()\n{\n    return 42;\n}";

    var result = await applier.ApplyPatchFuzzyAsync("src/foo.cs", searchWithCrlf, replacement);
    Assert.True(result.IsSuccess);
    Assert.Contains("return 42;", writer.Written["src/foo.cs"]);
}

[Fact]
public async Task FileChangeApplier_IndentationMismatch_MatchesFuzzy()
{
    // A file with 4 spaces, the LLM returned 2 spaces in the search text
    var reader = new InMemoryCodeReader(new Dictionary<string, string>
    {
        ["src/foo.cs"] = "class C\n{\n    void M()\n    {\n        return;\n    }\n}"
    });
    var writer  = new InMemoryCodeWriter();
    var applier = new FileChangeApplier(reader, writer);

    // The LLM used 2 spaces
    string searchWith2 = "    void M()\n    {\n        return;\n    }";
    string replWith2   = "    void M()\n    {\n        return 42;\n    }";

    // Exact match — OK (they are the same in this case)
    // The test is specific: search contains the right context but with extra spaces at the line ends
    string searchTrail = "    void M()  \n    {  \n        return;  \n    }  ";
    var result = await applier.ApplyPatchFuzzyAsync("src/foo.cs", searchTrail, replWith2);
    Assert.True(result.IsSuccess);
    Assert.Contains("return 42;", writer.Written["src/foo.cs"]);
}

[Fact]
public async Task FileChangeApplier_FuzzyAmbiguous_ReturnsAmbiguous()
{
    // The fuzzy match must also check for multiplicity
    var reader = new InMemoryCodeReader(new Dictionary<string, string>
    {
        ["src/foo.cs"] = "int x = 1;\nint x = 1;"
    });
    var writer  = new InMemoryCodeWriter();
    var applier = new FileChangeApplier(reader, writer);

    // Extra space + two matches → still AMBIGUOUS
    var result = await applier.ApplyPatchFuzzyAsync("src/foo.cs", "int x = 1; ", "int x = 42;");
    Assert.Equal("PATCH_AMBIGUOUS", result.ErrorCode);
}

[Fact]
public async Task FileChangeApplier_FuzzyExactFirst_ExactWins()
{
    // If the exact match works, fuzzy must not change anything
    var reader = new InMemoryCodeReader(new Dictionary<string, string>
    {
        ["src/foo.cs"] = "int x = 1;"
    });
    var writer  = new InMemoryCodeWriter();
    var applier = new FileChangeApplier(reader, writer);

    var result = await applier.ApplyPatchFuzzyAsync("src/foo.cs", "int x = 1;", "int x = 42;");
    Assert.True(result.IsSuccess);
    Assert.Equal("int x = 42;", writer.Written["src/foo.cs"]);
}
```

### Implementation of ApplyPatchFuzzyAsync (add to FileChangeApplier.cs)

```csharp
// Fuzzy patch application: first an exact match,
// then a search with whitespace normalization if the exact one did not work.
public async Task<OperationResult<bool>> ApplyPatchFuzzyAsync(
    string filePath,
    string searchText,
    string replacementText)
{
    // Step 1: try the exact match
    var exactResult = await ApplyPatchAsync(filePath, searchText, replacementText);
    if (exactResult.IsSuccess || exactResult.ErrorCode != "PATCH_NOT_FOUND")
        return exactResult;

    // Step 2: normalize and try again
    var readResult = await _reader.ReadFileAsync(filePath);
    if (!readResult.IsSuccess) return exactResult; // return the original error

    string content       = readResult.Value!;
    string normalContent = NormalizeWhitespace(content);
    string normalSearch  = NormalizeWhitespace(searchText);

    int occurrences = CountOccurrences(normalContent, normalSearch);

    if (occurrences == 0)
        return OperationResult<bool>.Fail(
            $"Search text not found in '{filePath}' (fuzzy match also failed).",
            "PATCH_NOT_FOUND");

    if (occurrences > 1)
        return OperationResult<bool>.Fail(
            $"Search text appears {occurrences} times (fuzzy). Make the patch more specific.",
            "PATCH_AMBIGUOUS");

    // Find the position in the normalized text and apply it to the original
    // We use the mapping of normalized positions to the original ones
    int normIdx  = normalContent.IndexOf(normalSearch, StringComparison.Ordinal);
    int origStart = MapNormalizedToOriginal(content, normalContent, normIdx);
    int origEnd   = MapNormalizedToOriginal(content, normalContent,
                                             normIdx + normalSearch.Length);

    if (origStart < 0 || origEnd < 0 || origEnd > content.Length)
        return OperationResult<bool>.Fail("Fuzzy position mapping failed.", "PATCH_NOT_FOUND");

    string patched = content[..origStart] + replacementText + content[origEnd..];
    return await _writer.WriteFileAsync(filePath, patched);
}

// Normalization: remove trailing whitespace from each line, CRLF→LF
private static string NormalizeWhitespace(string text)
{
    var lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
    return string.Join("\n", lines.Select(l => l.TrimEnd()));
}

// Mapping of a position in the normalized string back to the original
private static int MapNormalizedToOriginal(
    string original, string normalized, int normalizedPos)
{
    if (normalizedPos <= 0) return 0;
    if (normalizedPos >= normalized.Length) return original.Length;

    // Walk along both strings at the same time, skipping the normalized characters
    int o = 0, n = 0;
    while (n < normalizedPos && o < original.Length)
    {
        char oc = original[o];
        char nc = n < normalized.Length ? normalized[n] : '\0';
        if (oc == nc) { o++; n++; }
        else if (oc == '\r' && o + 1 < original.Length && original[o + 1] == '\n')
            o++; // skip the \r of the CRLF
        else if (oc == ' ' || oc == '\t')
        {
            // Trailing whitespace is skipped in the normalization
            // If the next character in normalized is \n, this space was trailing
            if (nc == '\n' || nc == '\0') o++;
            else { o++; n++; }
        }
        else { o++; n++; }
    }
    return o;
}
```

---

## Part 2: Multiple patches (ApplyManyPatchesAsync)

### New interface

```csharp
// Apply several patches in one operation.
// If one patch fails, stop and return an error
// with the index of the first failed patch.
public record MultiPatchResult(
    int    AppliedCount,
    string? FirstFailedErrorCode,
    int     FirstFailedIndex);    // -1 if all passed

public async Task<OperationResult<MultiPatchResult>> ApplyManyPatchesAsync(
    string filePath,
    IReadOnlyList<(string Search, string Replacement)> patches,
    bool useFuzzy = true)
```

**Semantics:**
- The patches are applied in order to the intermediate state of the file
- The first failure stops everything (atomicity: either all or none)
- `useFuzzy=true` includes fuzzy matching for each patch

### Tests

```csharp
// ── FileChangeApplier — Multi-patch ──────────────────────────────────────────

[Fact]
public async Task FileChangeApplier_TwoPatches_BothApplied()
{
    var reader = new InMemoryCodeReader(new Dictionary<string, string>
    {
        ["src/foo.cs"] = "int x = 1;\nint y = 2;"
    });
    var writer  = new InMemoryCodeWriter();
    var applier = new FileChangeApplier(reader, writer);

    var patches = new (string, string)[]
    {
        ("int x = 1;", "int x = 42;"),
        ("int y = 2;", "int y = 99;"),
    };
    var result = await applier.ApplyManyPatchesAsync("src/foo.cs", patches);

    Assert.True(result.IsSuccess);
    Assert.Equal(2, result.Value!.AppliedCount);
    Assert.Equal(-1, result.Value!.FirstFailedIndex);
    Assert.Equal("int x = 42;\nint y = 99;", writer.Written["src/foo.cs"]);
}

[Fact]
public async Task FileChangeApplier_ThreePatches_SecondFails_StopsAndReverts()
{
    // If the second patch failed, the file must not be changed (atomicity)
    var original = "void A() {}\nvoid B() {}\nvoid C() {}";
    var reader = new InMemoryCodeReader(new Dictionary<string, string>
    {
        ["src/foo.cs"] = original
    });
    var writer  = new InMemoryCodeWriter();
    var applier = new FileChangeApplier(reader, writer);

    var patches = new (string, string)[]
    {
        ("void A() {}", "void A() { return; }"),
        ("void NONEXISTENT() {}", "void X() {}"),  // failure
        ("void C() {}", "void C() { return; }"),
    };
    var result = await applier.ApplyManyPatchesAsync("src/foo.cs", patches);

    Assert.False(result.IsSuccess);
    Assert.Equal("PATCH_NOT_FOUND", result.Value!.FirstFailedErrorCode);
    Assert.Equal(1, result.Value!.FirstFailedIndex);
    // The file must not be changed — atomicity
    Assert.False(writer.Written.ContainsKey("src/foo.cs"));
}

[Fact]
public async Task FileChangeApplier_SequentialPatches_SecondUsesResultOfFirst()
{
    // The second patch searches for text that appeared as a result of the first patch
    var reader = new InMemoryCodeReader(new Dictionary<string, string>
    {
        ["src/foo.cs"] = "var x = GetValue();"
    });
    var writer  = new InMemoryCodeWriter();
    var applier = new FileChangeApplier(reader, writer);

    var patches = new (string, string)[]
    {
        ("var x = GetValue();", "var x = GetValue();\nif (x == null) return;"),
        ("if (x == null) return;", "if (x == null) throw new ArgumentNullException();"),
    };
    var result = await applier.ApplyManyPatchesAsync("src/foo.cs", patches);

    Assert.True(result.IsSuccess);
    Assert.Equal(2, result.Value!.AppliedCount);
    Assert.Contains("ArgumentNullException", writer.Written["src/foo.cs"]);
}

[Fact]
public async Task FileChangeApplier_EmptyPatchList_SucceedsWithZero()
{
    var reader = new InMemoryCodeReader(new Dictionary<string, string>
    {
        ["src/foo.cs"] = "int x = 1;"
    });
    var writer  = new InMemoryCodeWriter();
    var applier = new FileChangeApplier(reader, writer);

    var result = await applier.ApplyManyPatchesAsync("src/foo.cs",
        Array.Empty<(string, string)>());

    Assert.True(result.IsSuccess);
    Assert.Equal(0, result.Value!.AppliedCount);
    // The file was not rewritten — no changes
    Assert.False(writer.Written.ContainsKey("src/foo.cs"));
}
```

### Implementation of ApplyManyPatchesAsync (add to FileChangeApplier.cs)

```csharp
public async Task<OperationResult<MultiPatchResult>> ApplyManyPatchesAsync(
    string filePath,
    IReadOnlyList<(string Search, string Replacement)> patches,
    bool useFuzzy = true)
{
    if (patches.Count == 0)
        return OperationResult<MultiPatchResult>.Ok(
            new MultiPatchResult(0, null, -1));

    // Read the file once
    var readResult = await _reader.ReadFileAsync(filePath);
    if (!readResult.IsSuccess)
        return OperationResult<MultiPatchResult>.Fail(
            readResult.ErrorMessage, readResult.ErrorCode);

    string current = readResult.Value!;

    for (int i = 0; i < patches.Count; i++)
    {
        var (search, replacement) = patches[i];

        // Apply the patch to the current state in memory
        string normal    = useFuzzy ? NormalizeWhitespace(current)  : current;
        string normSearch = useFuzzy ? NormalizeWhitespace(search)   : search;

        int occurrences = CountOccurrences(
            useFuzzy ? normal : current,
            useFuzzy ? normSearch : search);

        if (occurrences == 0)
            return OperationResult<MultiPatchResult>.Ok(
                new MultiPatchResult(i, "PATCH_NOT_FOUND", i));

        if (occurrences > 1)
            return OperationResult<MultiPatchResult>.Ok(
                new MultiPatchResult(i, "PATCH_AMBIGUOUS", i));

        // Apply
        if (useFuzzy)
        {
            int normIdx   = normal.IndexOf(normSearch, StringComparison.Ordinal);
            int origStart = MapNormalizedToOriginal(current, normal, normIdx);
            int origEnd   = MapNormalizedToOriginal(current, normal,
                                                     normIdx + normSearch.Length);
            if (origStart < 0 || origEnd < 0)
                return OperationResult<MultiPatchResult>.Ok(
                    new MultiPatchResult(i, "PATCH_NOT_FOUND", i));
            current = current[..origStart] + replacement + current[origEnd..];
        }
        else
        {
            current = current.Replace(search, replacement, StringComparison.Ordinal);
        }
    }

    // All patches passed — write the file once
    var writeResult = await _writer.WriteFileAsync(filePath, current);
    if (!writeResult.IsSuccess)
        return OperationResult<MultiPatchResult>.Fail(
            writeResult.ErrorMessage, writeResult.ErrorCode);

    return OperationResult<MultiPatchResult>.Ok(
        new MultiPatchResult(patches.Count, null, -1));
}
```

---

## Part 3: False-CONJ in ComplexTaskDecomposer

Lesson from E21: the conjunction "and" inside one task must not split it.
"Find null and log them" is one task, not two.

### Tests (add to AgentAlgorithmsTests.cs)

```csharp
// ── ComplexTaskDecomposer — False conjunction guard ───────────────────────────

[Fact]
public void ComplexTaskDecomposer_FalseConjunction_StaysAsSingleTask()
{
    // "and" inside one operation — do NOT split
    var decomposer = new ComplexTaskDecomposer();

    var result = decomposer.Decompose("Find methods that return null and log them");
    Assert.True(result.IsSuccess);

    // ONE sub-episode must remain, not two
    Assert.Single(result.Value!);
}

[Fact]
public void ComplexTaskDecomposer_TrueConjunction_SplitsIntoTwo()
{
    // "and" between two independent operations — split
    var decomposer = new ComplexTaskDecomposer();

    var result = decomposer.Decompose("Add null check to ValidateToken and write unit tests for it");
    Assert.True(result.IsSuccess);

    // There must be TWO sub-episodes
    Assert.Equal(2, result.Value!.Count);
}

[Fact]
public void ComplexTaskDecomposer_FalseConjunctionWithCheck_Preserved()
{
    // "and" in "check null and empty" — one operation
    var decomposer = new ComplexTaskDecomposer();

    var result = decomposer.Decompose("Check null and empty before accessing the property");
    Assert.True(result.IsSuccess);
    Assert.Single(result.Value!);
}

[Fact]
public void ComplexTaskDecomposer_TrueConjunctionThenSplit_SplitsCorrectly()
{
    // "then" between independent operations — split
    var decomposer = new ComplexTaskDecomposer();

    var result = decomposer.Decompose("Fix the null reference exception then add a regression test");
    Assert.True(result.IsSuccess);
    Assert.Equal(2, result.Value!.Count);
    Assert.Equal("Fix the null reference exception", result.Value![0].Description);
}
```

### Change in ComplexTaskDecomposer.cs

Add a check that both parts after the split have an independent verb:

```csharp
// In SplitAtConjunctions: check that the split gives independent operations
private static bool IsIndependentOperation(string part)
{
    var lower = part.ToLowerInvariant().Trim();
    // An operation is independent if it starts with a verb (imperative)
    var imperativeStarters = new[]
    {
        "add", "create", "write", "build", "implement", "fix", "refactor",
        "update", "remove", "delete", "check", "test", "verify", "review"
    };
    return imperativeStarters.Any(v => lower.StartsWith(v + " ") || lower == v);
}

// In Decompose: split only if both parts are independent
private static List<string> SplitAtConjunctions(string text)
{
    // ... existing code ...
    // After the split: remove the cases where the right part is not independent
    var filtered = new List<string>();
    for (int i = 0; i < result.Count; i++)
    {
        if (i == 0 || IsIndependentOperation(result[i]))
            filtered.Add(result[i]);
        else
            // Attach it to the previous one (it was a false conjunction)
            filtered[^1] += /* original conjunction */ " " + result[i];
    }
    return filtered;
}
```

---

## The order of the execution in Claude Code

```
1. Run the existing tests — make sure there are 0 failures
   dotnet test Tests/LlmFromScratch.Tests.csproj

2. Add new tests to AgentInfrastructureTests.cs (Fuzzy + MultiPatch)
   Add new tests to AgentAlgorithmsTests.cs (FalseConj)
   → Expect FAIL on the new tests (TDD: red phase)

3. Implement ApplyPatchFuzzyAsync in FileChangeApplier.cs
   Implement the MultiPatchResult record + ApplyManyPatchesAsync
   → Run the tests → PASS on fuzzy + multi-patch

4. Update ComplexTaskDecomposer.cs — add IsIndependentOperation
   → Run the tests → PASS on the false-CONJ tests

5. Check that ALL old tests still PASS
   dotnet test Tests/LlmFromScratch.Tests.csproj → 0 failures
```

---

## Final test count

| File | Before | After | New |
|---|---|---|---|
| AgentInfrastructureTests.cs | 4 FileChangeApplier | 13 | +5 fuzzy +4 multi-patch |
| AgentAlgorithmsTests.cs | 4 ComplexTaskDecomposer | 8 | +4 false-CONJ |
| **Total new** | | | **13** |

---

*Test plan v1.0 — FileChangeApplier + ComplexTaskDecomposer · does not concern XIIGen*
