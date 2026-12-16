// The data of experiment P41-PRIMARY-01, subcase P41.1. All rows are taken verbatim from
// the active block of the passport (card P41-stop-and-split.md, lines 9 and 14)
// and were neither chosen nor added to by the performer.
//
// The boundary scores are A CONTROLLED INPUT. This is a direct reservation of the passport: the experiment is about
// a parametric training of a decision on an already ready score and not about extracting
// a meaning from an arbitrary request.
//
// "do not split" = one sub-stage; "split" = two sub-stages.

namespace P4101Experiment;

public static class P4101Fixtures
{
    // The request on which arm A works. The passport: "For the requests
    // `review then implement` the decision forms one or two sub-stages".
    public const string Prompt = "review then implement";

    // The grid of the fit assigned by the passport.
    public static readonly double[] Grid = [0.3, 0.5, 0.7];

    // The training boundary scores: .2 and .4 are do not split; .6 and .8 are split.
    // ONLY these four rows are seen by the writer.
    public static readonly BoundaryDevRow[] Dev =
    [
        new("dev-0.2", 0.2, 1),
        new("dev-0.4", 0.4, 1),
        new("dev-0.6", 0.6, 2),
        new("dev-0.8", 0.8, 2)
    ];

    // The check panel: two check rows and two edge ones.
    // Its reference is not passed to the writer a single time.
    public static readonly PanelRow[] Panel =
    [
        new("test-0.3", 0.3, 1, "проверочная"),
        new("test-0.7", 0.7, 2, "проверочная"),
        new("edge-0.0", 0.0, 1, "крайняя (отрицательный контроль)"),
        new("edge-1.0", 1.0, 2, "крайняя (отрицательный контроль)")
    ];
}

// A row of the check panel: the boundary score, the reference number of sub-stages and the role.
public sealed record PanelRow(string RowId, double Score, int GoldStages, string Role);
