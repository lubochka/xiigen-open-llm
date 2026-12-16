// A NARROW COPY OF A PRIVATE WRAPPER, THE FULL COPYING HEADER
// ============================================================================
// The source: C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E21PromptSplitter.cs
// The date of taking the copy: 29 October 2026.
// The fingerprint of the source (SHA256 of the whole file at the moment of taking the copy):
//   bde0cbf56992597f54c61ec15b10f6166ae4d22e533b8a52bed573eb88a17a89
// The fingerprint of the same file at the tip of the branch (git blob):
//   8db39e6488c052f702f95c3ec259bbfb7fc39eba
// The tip of the branch at the moment of taking the copy:
//   985e8105e0a8602c24a4407ead1874fa009a038f (the branch codex/dpo-implementation)
//
// WHY A COPY WAS NEEDED AT ALL.
// Arm A of the experiment is "the former count of the number of stages in the working mode",
// that is, the method `ProductionSplitCount`. It is declared `private static` inside
// the class `E21PromptSplitter`, and both of its stubs are `private sealed class`
// inside the same class. None of the three members is available from outside, and
// the only public entry point of the class, `Run(int tier)`, starts a completely different
// work: it itself generates a synthetic set of 83 rows, itself splits it and
// itself counts the accuracy. The assigned arm A cannot be started through the public entry
// point. This experiment does not change the accessibility of the product members.
//
// WHAT IS CARRIED OVER LINE BY LINE (17 lines of code in total).
//   lines 226-232  the method ProductionSplitCount(string) -> int
//   lines 234-239  the class  InMemoryCompilerStorage (a storage stub)
//   lines 241-244  the class  NoopCompilerEventLogger (a journal stub)
//
// WHAT IS CHANGED IN THE CARRIED-OVER LINES (three changes, none concerns
// the computation; the expressions, the order of the computations and the returned values are verbatim).
//   1. `private static` -> `public static` of the method: otherwise the host of the experiment cannot
//      call it.
//   2. `private sealed class` -> `internal sealed class` of the two stubs and
//      raising them from the body of the owner class to the level of the file: nested in
//      a foreign private class they cannot exist here.
//   3. The namespace: `ExperimentsV2` -> `P4101Experiment`.
//
// WHAT IS NOT CARRIED OVER AND WHY (line by line of the source).
//   lines   1-5    the license header and the namespace declaration:
//                   replaced by the header of this copy and its namespace.
//   lines   8-17   a comment about the hypothesis of the original experiment:
//                   not code; it belongs to another comparison.
//   lines  20-70   the method Run(int tier):
//                   this is a whole independent run of a synthetic set
//                     of 83 rows with its own split and its own accuracy. The experiment
//                     does not study it, and it would replace the assigned panel.
//   lines  74-206  GenerateExamples(seed, scale):
//                   the generation of a synthetic set. The panel of this experiment
//                     is set by the passport by name, it generates no own rows.
//   lines 208-213  ConjSplit(string):
//                   a split by a regular expression. This is ANOTHER arm
//                     of the original experiment ("baseline"), not provided for by the assigned
//                     comparison P41.1.
//   lines 215-224  TuneThreshold(List<...>):
//                   the original fit of the threshold. The passport assigns ANOTHER fit:
//                     over the grid [0.3; 0.5; 0.7] on four training boundary
//                     scores and not by the step 0.05 on a synthetic set.
//                     The original method is read and quoted in the report
//                     ONLY as a reading of code and not as a measurement.
//   lines 246-249  Stopwatch()/ElapsedMs(long):
//                   the time meters of the original run; the host of the experiment has
//                     its own clock around every call.
//
// WHAT IS NOT COPIED AT ALL: the whole meaningful computation. The splitter
// `SemanticCompiler29.Decomposer.Decompose` and its contracts are executed FROM
// THE PRODUCT by a reference to the project 29.SemanticCompiler.
// ============================================================================

namespace P4101Experiment;

// The carried-over wrapper. The body verbatim repeats lines 226-232 of the source.
public static class ProductionSplitCountCopy
{
    // The full name of the actually called product member, for the record in the raw
    // evidence of the experiment.
    public const string ProductMemberCalled =
        "SemanticCompiler29.Decomposer.Decompose(String) -> SemanticCompiler29.OperationResult<String[]>";

    // Lines 226-232 of the source. The threshold is not passed here and is not read here:
    // the method has exactly one parameter, the text of the request.
    public static int ProductionSplitCount(string prompt)
    {
        var storage = new InMemoryCompilerStorage();
        var logger = new NoopCompilerEventLogger();
        var result = new SemanticCompiler29.Decomposer(storage, logger).Decompose(prompt);
        return result.IsSuccess ? result.Value!.Length : 1;
    }

    // The same computation but with a return of the subtasks themselves. It is needed only to record in
    // the raw evidence WHAT exactly the product splitter returned;
    // the number of stages is taken exactly as in line 231 of the source.
    public static (int Count, string[] Parts, bool Success, string ErrorCode) ProductionSplitDetail(string prompt)
    {
        var storage = new InMemoryCompilerStorage();
        var logger = new NoopCompilerEventLogger();
        var result = new SemanticCompiler29.Decomposer(storage, logger).Decompose(prompt);
        return result.IsSuccess
            ? (result.Value!.Length, result.Value!, true, "")
            : (1, Array.Empty<string>(), false, result.ErrorCode);
    }
}

// Lines 234-239 of the source: a stub of storage in memory.
internal sealed class InMemoryCompilerStorage : SemanticCompiler29.ICompilerStorage
{
    private readonly Dictionary<string, SemanticCompiler29.PipelineOutput> _items = new(StringComparer.Ordinal);
    public void Save(string key, SemanticCompiler29.PipelineOutput output) => _items[key] = output;
    public SemanticCompiler29.PipelineOutput? Load(string key) => _items.TryGetValue(key, out var output) ? output : null;
}

// Lines 241-244 of the source: a stub of the journal that writes nothing.
internal sealed class NoopCompilerEventLogger : SemanticCompiler29.ICompilerEventLogger
{
    public void Log(SemanticCompiler29.StandardEvent evt) { }
}
