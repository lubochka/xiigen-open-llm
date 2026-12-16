// Arm B of experiment P41-PRIMARY-01: a trained unit of one number, the boundary
// threshold, and an ordinary consumer that reads this threshold.
//
// This is NOT a copy of product code. The passport directly assigns to the host of the experiment
// "a new object of the boundary score and a common adapter to the historical
// splitter", and also ANOTHER fit of the threshold than in the source: over the grid
// [0.3; 0.5; 0.7] on four training boundary scores, the minimum of errors, at
// equality the smaller value.
//
// The training chain is visible as a whole and is divided into three different roles:
//   the writer            is the method Fit: the only place where the state
//                         is written, and the only place that sees
//                         the training scores;
//   the state             is the field _threshold plus its export/loading through
//                         Export/Import (the state file on the disk);
//   the ordinary consumer is the method Decide: it CANNOT fit, it only
//                         reads the already written threshold. Before the state is written it
//                         does not answer at all and returns NO_TRAINED_UNIT.
//
// The reference of the check rows does not get here by design: Fit accepts
// exactly one list of training rows, and it has no other source of answers
// at all.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace P4101Experiment;

// The controlled input of the experiment: a ready boundary score. This is NOT the result of a new
// parse of the text: the passport directly stipulates that the scores are given ready.
public sealed record BoundaryScore(string RowId, double Score);

// A training row: the boundary score plus the reference number of sub-stages.
public sealed record BoundaryDevRow(string RowId, double Score, int GoldStages);

// One decision of the ordinary consumer.
public sealed record BoundaryDecision(
    bool Available,
    int Stages,
    string Code,
    double? ThresholdUsed,
    bool GoldSeen);

// The receipt of the fit for one value of the grid.
public sealed record FitGridReceipt(
    double Threshold,
    int Errors,
    int Correct,
    IReadOnlyList<FitRowReceipt> Rows);

// The receipt of the fit for one training row at one value of the grid.
public sealed record FitRowReceipt(
    string RowId,
    double Score,
    int GoldStages,
    int DecidedStages,
    bool Correct);

// The full receipt of the fit.
public sealed record FitReceipt(
    IReadOnlyList<double> Grid,
    IReadOnlyList<string> RowIdsVisibleToFit,
    string FitInputFingerprint,
    IReadOnlyList<FitGridReceipt> PerGridValue,
    double ChosenThreshold,
    int ChosenErrors,
    bool TieOccurred,
    IReadOnlyList<double> TiedCandidates,
    string TieRule,
    int Evaluations);

public sealed class BoundaryThresholdUnit
{
    // The only trained state: one number. Before the fit it does not exist.
    private double? _threshold;

    // How many times the ordinary consumer was called on THIS instance.
    public int DecisionCallCount { get; private set; }

    // Whether there is a trained state.
    public bool IsTrained => _threshold.HasValue;

    // The value of the trained state; null before the fit.
    public double? Threshold => _threshold;

    // An empty instance is created explicitly: the cold state must be
    // measurable and not asserted.
    public static BoundaryThresholdUnit CreateUntrained() => new();

    // THE WRITER. It sees only the training rows. It has no other source
    // of answers: there are neither check nor edge rows in the signature.
    public static (BoundaryThresholdUnit Unit, FitReceipt Receipt) Fit(
        IReadOnlyList<BoundaryDevRow> devRows,
        IReadOnlyList<double> grid)
    {
        if (devRows.Count == 0)
            throw new InvalidOperationException("DEV_ROWS_REQUIRED");
        if (grid.Count == 0)
            throw new InvalidOperationException("GRID_REQUIRED");

        var perValue = new List<FitGridReceipt>();
        var evaluations = 0;

        // The grid is traversed in the ascending order, and the comparison is strict. Therefore at
        // an equality of the number of errors the SMALLER value stays, exactly the tie
        // rule assigned by the passport.
        var ascending = grid.OrderBy(value => value).ToList();

        double bestThreshold = ascending[0];
        var bestErrors = int.MaxValue;

        foreach (var threshold in ascending)
        {
            var rows = new List<FitRowReceipt>();
            var errors = 0;
            foreach (var row in devRows)
            {
                // One training score = one computation of a decision.
                var decided = DecideStages(row.Score, threshold);
                evaluations++;
                var correct = decided == row.GoldStages;
                if (!correct) errors++;
                rows.Add(new FitRowReceipt(row.RowId, row.Score, row.GoldStages, decided, correct));
            }

            perValue.Add(new FitGridReceipt(threshold, errors, devRows.Count - errors, rows));

            if (errors < bestErrors)
            {
                bestErrors = errors;
                bestThreshold = threshold;
            }
        }

        var tied = perValue.Where(row => row.Errors == bestErrors).Select(row => row.Threshold).ToList();

        var unit = new BoundaryThresholdUnit { _threshold = bestThreshold };

        var receipt = new FitReceipt(
            ascending,
            devRows.Select(row => row.RowId).ToList(),
            Fingerprint(devRows),
            perValue,
            bestThreshold,
            bestErrors,
            tied.Count > 1,
            tied,
            "минимум ошибок; при равенстве — меньшее значение сетки (обход по возрастанию, сравнение строгое)",
            evaluations);

        return (unit, receipt);
    }

    // THE ORDINARY CONSUMER. It cannot fit. It does not accept a reference.
    public BoundaryDecision Decide(BoundaryScore score)
    {
        DecisionCallCount++;
        if (!_threshold.HasValue)
        {
            // The cold state is measured and not declared: the call
            // is really performed and is really rejected.
            return new BoundaryDecision(false, 0, "NO_TRAINED_UNIT", null, false);
        }

        var stages = DecideStages(score.Score, _threshold.Value);
        return new BoundaryDecision(true, stages, "OK", _threshold.Value, false);
    }

    // The rule of the decision is assigned by the passport: split when the boundary score
    // is greater than or equal to the threshold. To split means two sub-stages, otherwise one.
    private static int DecideStages(double score, double threshold)
        => score >= threshold ? 2 : 1;

    // The export of the trained state to the disk.
    public string Export()
        => "{\n  \"unit\": \"P4101Experiment.BoundaryThresholdUnit\",\n  \"trained\": "
           + (_threshold.HasValue ? "true" : "false")
           + ",\n  \"threshold\": "
           + (_threshold.HasValue ? _threshold.Value.ToString("R", CultureInfo.InvariantCulture) : "null")
           + "\n}\n";

    // The loading of the trained state into a FRESH instance: the consumer of the panel
    // reads the state from the disk and does not keep it from the writer in the memory.
    public static BoundaryThresholdUnit Import(string exported)
    {
        var marker = "\"threshold\":";
        var at = exported.IndexOf(marker, StringComparison.Ordinal);
        if (at < 0) throw new InvalidOperationException("STATE_FILE_UNREADABLE");
        var tail = exported[(at + marker.Length)..].Trim();
        var end = tail.IndexOfAny([',', '\n', '\r', '}']);
        var raw = (end < 0 ? tail : tail[..end]).Trim();
        if (raw == "null") return new BoundaryThresholdUnit();
        return new BoundaryThresholdUnit
        {
            _threshold = double.Parse(raw, CultureInfo.InvariantCulture)
        };
    }

    // The fingerprint of exactly what the writer saw at the input.
    private static string Fingerprint(IReadOnlyList<BoundaryDevRow> rows)
    {
        var text = string.Join(";", rows.Select(row =>
            row.RowId + "=" + row.Score.ToString("R", CultureInfo.InvariantCulture) + "->" + row.GoldStages));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }
}
