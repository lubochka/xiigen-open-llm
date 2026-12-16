// A NARROW COPY OF A SECTION OF PRODUCT CODE: the adapter from the result of compiling
// a prompt to the input of the attributing router.
//
// The source: C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E24AttributedRouter.cs
// The section: the private method `BuildSegmentInputs`, lines 192-203 of the source.
// The date of taking: 29 October 2026.
// The fingerprint of the source at the moment of taking:
//   sha256    b9a2a434fc073c64a73f3963818fd716844273ed25306c3cc36f0b407e6820c3
//   git blob  a6f8f4756daacf9b366667b5aad1c6fc3d10e34e
//   the tip of the branch c936cadfc446804a607b458cbab54a2db4c1aa6b (codex/dpo-implementation)
//
// Why a copy is needed at all. The method `BuildSegmentInputs` in the source is private
// (private static), it cannot be called from outside, and the public method `Run` of the same
// class is inapplicable to the text of this experiment: it requires at least four files
// and works on its own rigidly sewn-in examples (lines 25-26 and 134-186
// of the source). Therefore arm A reproduces exactly THE PATH of the original markup,
// the prompt compiler, then the product attributing router, and this
// adapter repeats only the matching of the fields between them.
//
// WHAT IS COPIED LINE BY LINE (the line of the source -> what exactly is carried over):
//   195 -> the name of a piece of the form "<prefix>-segment-<number>";
//   195 -> the text of a piece is taken from the field `Text` of the result of the compilation;
//   195 -> the features of a piece are taken from the field `DevelopmentPredicateIds`;
//   195 -> the already known topic of a piece is passed from the field `Domain` into the field
//          `ExistingDomain` of the input of the router. This is "the topic is assigned by
//          the original path of the markup": in the product router a non-empty
//          `ExistingDomain` has priority over its own classifier
//          (23.SemanticCompilerAdapter/AttributedSegmentRouter.cs, lines 89-91).
//
// WHAT IS NOT CARRIED OVER AND WHY:
//   194      -> the fork "there is not more than one piece ? the whole text : enumerate
//               the pieces" is not carried over;
//   196-202  -> the enumeration of the sub-pieces `compiled.Segments` with their own
//               numbering is not carried over.
//   The reason is one and the same: the boundaries of the pieces in this experiment ARE ASSIGNED by the passport
//   (lines 1-2 and 3-4 of the text), the panel consists of exactly two rows, and
//   a resegmentation by the compiler would replace the assigned panel. What exactly
//   the compiler would do itself the experiment measures all the same and records separately,
//   as diagnostics.
//   203      -> the final `.ToArray()` of the branch of sub-pieces is not carried over together with
//               the branch itself.
//
// There are no changed lines among the copied ones: the matching of the fields is repeated
// one to one. Exactly one thing is added, the number of the assigned piece instead of the number
// of a sub-piece.

namespace P3801Experiment;

using SemanticCompiler29;
using SemanticCompilerAdapter;

internal static class E24SegmentInputBridge
{
    // Build the input of the attributing router from the compilation of one
    // assigned piece. The fields are matched the same way as in the source.
    public static AttributedSegmentInput Build(
        string runId,
        int assignedSpanNumber,
        DevelopmentPromptCompilation compiled)
    {
        return new AttributedSegmentInput(
            $"{runId}-segment-{assignedSpanNumber}",
            compiled.Text,
            compiled.DevelopmentPredicateIds,
            compiled.Domain);
    }

    // A spare input for the case when the product compiler refuses
    // to compile a piece. The experiment has no right to "simply fail" because
    // something is absent: then the piece goes into the router as it is, without
    // features and without a topic known in advance, and this fact is recorded in the raw
    // data by a separate field.
    public static AttributedSegmentInput BuildWithoutCompilation(
        string runId,
        int assignedSpanNumber,
        string spanText)
    {
        return new AttributedSegmentInput(
            $"{runId}-segment-{assignedSpanNumber}",
            spanText,
            [],
            null);
    }
}
