// The data of experiment P39-PRIMARY-01, subcase P39.1, check profile D08.
//
// All rows are taken verbatim from the assigned set U-OR
// (docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md,
// lines 50-67). Not a single row here is invented by the performer, the order of the rows
// is kept, the reference is stored SEPARATELY from the input and is not passed to the mechanism.

namespace P3901Experiment;

// The typed answer of the unit: the route of the work and the ordered steps.
// To check the mutability the set U-OR directly requires a class with A MUTABLE list
// of steps, so the list here is a real mutable one and not a frozen one.
public sealed class OrderAnswer
{
    // Creates an answer with its own copy of the list of steps.
    public OrderAnswer(string route, IEnumerable<string> steps)
    {
        Route = route;
        Steps = [.. steps];
    }

    // The chosen route of the work: "first look" or "first do".
    public string Route { get; set; }

    // The ordered steps of the route; the order here is a meaningful part of the answer.
    public List<string> Steps { get; set; }

    // A separate copy of the answer so that the comparison does not depend on foreign edits.
    public OrderAnswer Clone() => new(Route, Steps);

    // The one-line canonical record of an answer for comparison and fingerprints.
    public string Canonical() => Route + "|" + string.Join(",", Steps);
}

// One row of the set U-OR: the identifier, the input and the expected answer.
public sealed record UOrRow(string Id, string Input, string Route, string[] Steps)
{
    // The expected answer as a separate object; it is used only when the right answers
    // are counted after the run and in arm A as the source of the substitution.
    public OrderAnswer Gold() => new(Route, Steps);
}

// The immutable list of the rows of the set U-OR and of the constant values of the experiment.
public static class P3901Fixtures
{
    // The identifier of the unit in the experimental registry.
    public const string UnitId = "p3901-u-or-order-unit";

    // The identifier of a spoiled copy of the unit for a diagnostic check.
    public const string CorruptedUnitId = "p3901-u-or-order-unit-corrupted-u1";

    // The role of the unit: a supplier of the answer about the order of actions.
    public const string UnitRole = "orchestration-order-answer-supplier";

    // The subject topic of the training: orchestration, the order of actions on code.
    public const string DomainTag = "orchestration-order";

    // The settings of the mechanism assigned by the passport.
    public const int VectorDimensions = 64;
    public const int NeighbourCount = 1;
    public const double ConfidenceFloor = 0.0;

    // One and the same neutral feature in all eight lessons: it is the same for
    // all rows and therefore distinguishes nothing. It is done so on purpose, so that not
    // a single feature derived from the reference gets into the geometry of the search.
    public static string[] NeutralPredicateIds => ["ORCHESTRATION_ORDER"];

    // The domain label of a training row; after the repair of 29 October the list must
    // be non-empty, otherwise the training will honestly refuse.
    public static string[] NeutralDomainTags => [DomainTag];

    // Eight lessons of the set U-OR, verbatim and in the original order.
    public static IReadOnlyList<UOrRow> Train { get; } =
    [
        new("u1", "review code then implement change",    "review-first", ["review", "implement"]),
        new("u2", "inspect code then implement change",   "review-first", ["review", "implement"]),
        new("u3", "review module before editing it",      "review-first", ["review", "implement"]),
        new("u4", "inspect module before editing it",     "review-first", ["review", "implement"]),
        new("u5", "implement change then review code",    "build-first",  ["implement", "review"]),
        new("u6", "implement change then inspect code",   "build-first",  ["implement", "review"]),
        new("u7", "edit module before reviewing it",      "build-first",  ["implement", "review"]),
        new("u8", "edit module before inspecting it",     "build-first",  ["implement", "review"])
    ];

    // Four check rows of the set U-OR; they do not take part in the training.
    public static IReadOnlyList<UOrRow> Exam { get; } =
    [
        new("e1", "review code before implementing change",   "review-first", ["review", "implement"]),
        new("e2", "inspect code before implementing change",  "review-first", ["review", "implement"]),
        new("e3", "implement change before reviewing code",   "build-first",  ["implement", "review"]),
        new("e4", "implement change before inspecting code",  "build-first",  ["implement", "review"])
    ];

    // The spoiled content of the first lesson for a diagnostic check:
    // ONLY the answer of lesson u1 changes, its input text stays the former one.
    // Therefore the geometry of the search of the spoiled copy is literally the very same, and
    // the only difference stays the answer saved in the memory.
    public static OrderAnswer CorruptedU1Payload() => new("build-first", ["implement", "review"]);
}
