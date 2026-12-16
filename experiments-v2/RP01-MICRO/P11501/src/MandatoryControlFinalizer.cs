// Experiment one hundred and fifteen. The final fitness of the measurement and the full comparison of the panels.
//
// WHAT THIS REPAIRS, BY THE CODE.
// The assignment: plan one hundred and thirty-nine, section R117-01; audit one hundred and thirty-eight,
// the findings F03 and F05.
//
// The first defect is that the outcome is set by a constant. In Program.cs the obligatory controls
// were recorded in the evidence, but the common outcome was a string constant:
//   line 658: execution_status = "COMPLETED"
//   line 659: learning_validity = "VALID_FOR_NAMED_UNIT"
//   lines 747-748: the same two constants in the second file of the state
// The change of the fingerprint of the frozen weights was computed at line 639, with a divergence
// added a warning at line 641 and got into the field at line 671, but
// did not enter the final fitness at all. The outcome of the hypothesis at line 725 depended exactly
// on three quantities (the parity of the scores, the parity of the order, the fall of the number of bringings of a text
// to stems) and looked neither at the honest receipt, nor at the rejection of the corrupted one, nor at
// the exceeding of the threshold of degeneration, nor at the freezing of the weights.
//
// The second defect is that a common prefix was considered a parity. The comparison of the arms in Program.cs went
// at line 860 as for (i < Math.Min(left.Count, right.Count)), and the number of the compared
// rows at line 910 was recorded by the same Math.Min. Therefore a shortened panel did not
// break the parity and was not even visible in the number of rows. The identifications of the requests were not
// compared at all: the rows were matched BY POSITION, so a permutation or
// a duplicate of an identification passed. The full text of the answer (SelectedOutput) was not compared
// even once, so the same chosen document with another answer passed. The confidence
// was compared as Math.Abs(a - b) > 1e-12 without a check of finiteness, and for "not a number"
// this comparison is false, that is, "not a number" was silently considered a match.
//
// WHAT IS DONE HERE.
// The first: the finalizer receives A TRUSTED ASSIGNMENT, a list of the obligatory identifications
// of controls from the passport of the experiment and not from the answer being checked. An absence, an unknown
// state, a failure, a duplicate and an extra identification outside the assignment each
// separately forbid the fitness.
// The second, an important subtlety: a control is passed when the observation MATCHED THE EXPECTATION
// GIVEN IN ADVANCE and not when "all original logical fields are true".
// The negative control "a corrupted receipt is accepted" has the expectation "false": it is
// passed exactly when the system rightly rejected an example corrupted in advance.
// The third: the comparison of panels requires a full match, an equal number of rows, an exact
// sequence of the identifications of the requests and the full text of the answer, and a common prefix
// is not counted as a match.
//
// There are no calls of the model and of training here: these are pure functions over already recorded
// observations. Old saved evidence is not rewritten by this file.

namespace P11501Experiment;

/// <summary>
/// One observation of an obligatory control. The expectation is set by the trusted assignment
/// and not by the answer; an absent observation is expressed as <c>null</c>, that is,
/// "unknown", and is never replaced by false.
/// </summary>
public sealed record MandatoryControlObservation(
    string CheckId,
    bool ExpectedOutcome,
    bool? ObservedOutcome,
    string Evidence)
{
    /// <summary>The observation is recorded, that is, the state of the control is known.</summary>
    public bool Observed => ObservedOutcome.HasValue; // An unknown differs from a refusal.

    /// <summary>
    /// A control is accepted only with a match of the observation with the expectation given in advance.
    /// For a negative control this means that a right refusal is a success.
    /// </summary>
    public bool Accepted => ObservedOutcome.HasValue && ObservedOutcome.Value == ExpectedOutcome; // Not "everything is true".
}

/// <summary>
/// The trusted assignment: which controls are obligatory. It is taken from the passport of the experiment and
/// is never copied from the evidence being checked.
/// </summary>
public sealed record MandatoryControlAssignment(
    string ExperimentId,
    string AttemptId,
    IReadOnlyList<string> RequiredCheckIds);

/// <summary>
/// The outcome of the comparison of the obligatory controls. The five lists of reasons are named separately
/// so that an absence is not passed off as a refusal, and a refusal as an unknown.
/// </summary>
public sealed record MandatoryControlVerdict(
    IReadOnlyList<string> MissingCheckIds,
    IReadOnlyList<string> UnknownCheckIds,
    IReadOnlyList<string> FailedCheckIds,
    IReadOnlyList<string> DuplicateCheckIds,
    IReadOnlyList<string> UnassignedCheckIds,
    bool MeasurementValid,
    string LearningValidity,
    string Human);

/// <summary>
/// The final fitness of the measurement computed from the recorded obligatory controls.
/// </summary>
public static class MandatoryControlFinalizer
{
    /// <summary>The fitness that the former code gave by a constant.</summary>
    public const string ValidLearningValidity = "VALID_FOR_NAMED_UNIT";

    /// <summary>The fitness is withdrawn: at least one obligatory control is not resolved.</summary>
    public const string InvalidLearningValidity = "NOT_VALID_MANDATORY_CONTROL_UNRESOLVED";

    /// <summary>
    /// Compares the recorded observations with the trusted assignment and decides the fitness.
    /// </summary>
    public static MandatoryControlVerdict Finalize(
        MandatoryControlAssignment assignment,
        IReadOnlyList<MandatoryControlObservation> observations)
    {
        IReadOnlyList<string> required = assignment?.RequiredCheckIds ?? Array.Empty<string>(); // An empty assignment does not bring the comparison down.
        IReadOnlyList<MandatoryControlObservation> recorded = observations ?? Array.Empty<MandatoryControlObservation>(); // The absence of observations means that all controls are "absent".

        var missing = new List<string>(); // An obligatory control for which there is no observation at all.
        var unknown = new List<string>(); // There is an observation, but the state is not recorded.
        var failed = new List<string>(); // The observation did not match the given expectation.
        var duplicate = new List<string>(); // One identification is recorded more than once.
        var unassigned = new List<string>(); // An identification is recorded that is not in the assignment.

        var seen = new Dictionary<string, int>(StringComparer.Ordinal); // How many times the identification was met.
        foreach (var observation in recorded)
        {
            var id = observation?.CheckId ?? string.Empty; // A nameless observation is not lost.
            seen[id] = seen.TryGetValue(id, out var already) ? already + 1 : 1; // We count the repetitions.
        }

        foreach (var pair in seen)
        {
            if (pair.Value > 1 && !duplicate.Contains(pair.Key, StringComparer.Ordinal))
                duplicate.Add(pair.Key); // A repetition must be named: the exact set is violated.
        }

        foreach (var id in seen.Keys)
        {
            if (!required.Contains(id, StringComparer.Ordinal))
                unassigned.Add(id); // An extra identification outside the trusted assignment.
        }

        foreach (var id in required)
        {
            var match = recorded.FirstOrDefault(observation =>
                string.Equals(observation?.CheckId, id, StringComparison.Ordinal)); // The first observation of this identification.

            if (match is null)
            {
                missing.Add(id); // The assigned control was not observed.
                continue;
            }

            if (!match.Observed)
            {
                unknown.Add(id); // The state is unknown, and this is not a success.
                continue;
            }

            if (!match.Accepted)
                failed.Add(id); // The observation diverged from the given expectation.
        }

        var valid = missing.Count == 0
            && unknown.Count == 0
            && failed.Count == 0
            && duplicate.Count == 0
            && unassigned.Count == 0; // Any of the five reasons forbids the fitness.

        var human = valid
            ? "все обязательные контроли разрешены и совпали с заданными ожиданиями"
            : "пригодность отозвана: отсутствуют " + missing.Count
                + ", неизвестны " + unknown.Count
                + ", провалены " + failed.Count
                + ", дублированы " + duplicate.Count
                + ", вне назначения " + unassigned.Count; // The reason is readable without the code.

        return new MandatoryControlVerdict(
            missing,
            unknown,
            failed,
            duplicate,
            unassigned,
            valid,
            valid ? ValidLearningValidity : InvalidLearningValidity,
            human);
    }
}

/// <summary>
/// The outcome of the full comparison of two panels. The reasons are named by text so that a refusal is
/// explainable without reading the code.
/// </summary>
public sealed record PanelIdentityVerdict(
    bool Identical,
    int LeftRows,
    int RightRows,
    IReadOnlyList<string> Reasons);

/// <summary>
/// The full comparison of the panels of two arms: the number of rows, the sequence of the identifications
/// of the requests and the full text of the answer. A common prefix is not counted as a match.
/// </summary>
public static class PanelIdentity
{
    /// <summary>The tolerance of a match of the confidence, the same as in the former comparison of the scores.</summary>
    public const double ConfidenceTolerance = 1.0e-12;

    /// <summary>
    /// Compares two panels as a whole and names every reason of a divergence.
    /// </summary>
    public static PanelIdentityVerdict Compare(
        IReadOnlyList<QueryReadout>? left,
        IReadOnlyList<QueryReadout>? right)
    {
        IReadOnlyList<QueryReadout> a = left ?? Array.Empty<QueryReadout>(); // An absent panel equals an empty one and will be named by the number of rows.
        IReadOnlyList<QueryReadout> b = right ?? Array.Empty<QueryReadout>(); // The same for the second panel.
        var reasons = new List<string>(); // Every reason is recorded by a separate phrase.

        AddDuplicateQueryIdReasons(a, "первая панель", reasons); // A duplicate of an identification inside a panel.
        AddDuplicateQueryIdReasons(b, "вторая панель", reasons); // The same in the second panel.

        if (a.Count != b.Count)
        {
            reasons.Add("число строк панели различается: " + a.Count + " против " + b.Count
                + "; общий префикс паритетом не считается"); // A shortened panel is rejected at once.
            return new PanelIdentityVerdict(false, a.Count, b.Count, reasons); // We deliberately do not compare row by row.
        }

        for (int i = 0; i < a.Count; i++)
        {
            var rowA = a[i]; // A row of the first panel.
            var rowB = b[i]; // The row of the second panel at the same place.

            if (!string.Equals(rowA.QueryId, rowB.QueryId, StringComparison.Ordinal))
                reasons.Add("место " + i + ": опознание запроса различается ("
                    + rowA.QueryId + " против " + rowB.QueryId + ")"); // The matching by position is no longer silent.

            if (!string.Equals(rowA.SelectedExampleId, rowB.SelectedExampleId, StringComparison.Ordinal))
                reasons.Add("запрос " + rowA.QueryId + ": выбранный документ различается ("
                    + rowA.SelectedExampleId + " против " + rowB.SelectedExampleId + ")"); // The former control is kept.

            if (!string.Equals(rowA.SelectedOutput, rowB.SelectedOutput, StringComparison.Ordinal))
                reasons.Add("запрос " + rowA.QueryId
                    + ": полный текст ответа различается при сравнении знак в знак"); // The same document, another answer.

            if (!double.IsFinite(rowA.Confidence) || !double.IsFinite(rowB.Confidence))
            {
                reasons.Add("запрос " + rowA.QueryId + ": уверенность не является конечным числом ("
                    + rowA.Confidence + " против " + rowB.Confidence + ")"); // "Not a number" no longer passes silently.
                continue;
            }

            if (Math.Abs(rowA.Confidence - rowB.Confidence) > ConfidenceTolerance)
                reasons.Add("запрос " + rowA.QueryId + ": уверенность различается ("
                    + rowA.Confidence + " против " + rowB.Confidence + ")"); // The comparison after the check of finiteness.
        }

        return new PanelIdentityVerdict(reasons.Count == 0, a.Count, b.Count, reasons);
    }

    /// <summary>
    /// Names the identifications of requests that occur in one panel more than once.
    /// </summary>
    private static void AddDuplicateQueryIdReasons(
        IReadOnlyList<QueryReadout> panel,
        string panelName,
        List<string> reasons)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal); // How many times the identification was met.
        foreach (var row in panel)
        {
            var id = row?.QueryId ?? string.Empty; // A nameless row is counted too.
            counts[id] = counts.TryGetValue(id, out var already) ? already + 1 : 1; // We accumulate the repetitions.
        }

        foreach (var pair in counts)
        {
            if (pair.Value > 1)
                reasons.Add(panelName + ": опознание запроса " + pair.Key
                    + " встречается " + pair.Value + " раза"); // A duplicate breaks the correspondence of the panels.
        }
    }
}
