namespace P7701Experiment;

// THE ONLY FACTOR OF THE EXPERIMENT is the panel of the report, and only it.
//
// In plain words. The trained table, the order of the neighbours and the nine outputs of both
// arms are one and the same; they are computed by the seam P7701TrustSeam BEFORE this file is called.
// Here the outputs are only read and laid out by panels:
//   arm A shows the original check sample (three rows);
//   arm B shows the same AND ADDITIONALLY a separate panel of the rare
//             class (three independent rows of the level LOW), that is, it makes
//             the rare class measurable.
// The original evaluation in arm B is not overwritten. The percentages of the two panels are
// DIFFERENT denominators; subtracting one from the other and calling this a change
// of the quality of the model is forbidden by the passport.
//
// Not a single line of this file changes the features, the number of neighbours,
// the normalization, the split of the set, the labels or the order of the rows.
public static class P7701RareClassPanelReport
{
    // One read row of the panel: what was asked, what the unit answered and
    // which answer is right. The right answer comes by a separate list and not
    // from the output itself: the reference is kept separately from the consumer.
    public sealed record PanelRow(
        string Id,
        string Predicted,
        string Gold,
        bool Correct,
        double NearestDistance,
        string NeighbourSummary);

    // The split by the levels of trust. A level without examples in the panel is recorded
    // as UNMEASURED ("not measured") and not as zero right answers.
    public sealed record PerClassCell(string Level, string Value, bool Measured, int Correct, int Total);

    // One panel of the report as a whole.
    public sealed record Panel(
        string Name,
        string Denominator,
        int Correct,
        int Total,
        string Accuracy,
        List<PerClassCell> PerClass,
        List<PanelRow> Rows);

    // A ready panel by the list of the read outputs.
    public static Panel BuildPanel(
        string name,
        string denominator,
        IReadOnlyList<(string Id, P7701TrustSeam.ReadOutcome Outcome, int Gold)> read)
    {
        var rows = read.Select(r => new PanelRow(
            r.Id,
            r.Outcome.PredictedName,
            P7701TrustSeam.TrustNames[r.Gold],
            r.Outcome.Predicted == r.Gold,
            r.Outcome.ChosenNeighbours.Count == 0 ? double.NaN : r.Outcome.ChosenNeighbours[0].Distance,
            string.Join(" | ", r.Outcome.ChosenNeighbours.Select(n =>
                $"{n.Id}:{n.TrustName}:{n.Distance.ToString("F6", System.Globalization.CultureInfo.InvariantCulture)}"))
        )).ToList();

        // The split by levels in the same form as the product lines 69-82:
        // for a level without examples the product prints "N/A". Here the same
        // state is named by the word UNMEASURED so that it cannot be read
        // as a zero accuracy.
        var perClass = new List<PerClassCell>();
        for (int lvl = 0; lvl < 3; lvl++)
        {
            var sub = read.Where(r => r.Gold == lvl).ToList();
            if (sub.Count == 0)
            {
                perClass.Add(new PerClassCell(P7701TrustSeam.TrustNames[lvl], "UNMEASURED", false, 0, 0));
                continue;
            }
            int ok = sub.Count(r => r.Outcome.Predicted == lvl);
            perClass.Add(new PerClassCell(
                P7701TrustSeam.TrustNames[lvl], $"{ok}/{sub.Count}", true, ok, sub.Count));
        }

        int correct = rows.Count(r => r.Correct);
        string acc = read.Count == 0
            ? "UNMEASURED"
            : (correct / (double)read.Count).ToString("P1", System.Globalization.CultureInfo.InvariantCulture);

        return new Panel(name, denominator, correct, read.Count, acc, perClass, rows);
    }

    // ARM A is the present reading. There is one panel: the original check sample.
    // The method deliberately does NOT receive the outputs of the rare panel: in arm A there is simply
    // nowhere to put them, and this is the blind spot being measured.
    public static List<Panel> ArmAView(
        IReadOnlyList<(string Id, P7701TrustSeam.ReadOutcome Outcome, int Gold)> originalValidation)
        =>
        [
            BuildPanel("исходная проверочная выборка", "val=3 строки (LOW отсутствует)", originalValidation)
        ];

    // ARM B is the proposal. The original panel is THE SAME and with the same numbers, plus
    // a separate panel of the rare class with its own denominator.
    public static List<Panel> ArmBView(
        IReadOnlyList<(string Id, P7701TrustSeam.ReadOutcome Outcome, int Gold)> originalValidation,
        IReadOnlyList<(string Id, P7701TrustSeam.ReadOutcome Outcome, int Gold)> rarePanel)
        =>
        [
            BuildPanel("исходная проверочная выборка", "val=3 строки (LOW отсутствует)", originalValidation),
            BuildPanel("отдельная панель редкого класса LOW", "rare=3 независимые строки LOW", rarePanel)
        ];
}
