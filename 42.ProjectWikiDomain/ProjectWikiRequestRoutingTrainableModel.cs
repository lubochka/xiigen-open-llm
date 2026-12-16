// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProjectWikiDomain;

// The decimal notation of the word length in a coordinate name must be the same on any machine,
// so the length is printed with the invariant culture, not with the culture of the current thread.
using System.Globalization;
using System.Text;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

public sealed class ProjectWikiRequestRoutingTrainableModel
{
    public const double MinimumHeldOutRouteAccuracy = 0.95;
    public const double MinimumWrongAnnotationRate = 1.0;
    public const double MinimumAverageConfidence = 0.85;
    public const double MinimumTopTwoMargin = 0.02;
    public const double MinimumSelectionConfidence = 0.85;

    /// <summary>
    /// The old concatenating encoder of coordinate names: a single word is stored under the word itself,
    /// a pair of adjacent words under a concatenation through an underscore. It is here that the word
    /// `load_customer` and the pair `load`+`customer` give one address `load_customer` and share one
    /// learned weight. This branch is kept NOT as a working choice but as the only way
    /// to honestly read the already saved states: their weights lie at these addresses.
    /// </summary>
    public const string LegacyJoinedFeatureKeyCodecVersion = "legacy-joined-v1";

    /// <summary>
    /// The new encoder of coordinate names with a namespace and a length: `u:13:load_customer` for
    /// a single word and `b:4:load:8:customer` for a pair. The namespace (`u` versus `b`)
    /// separates the feature kinds themselves, and the length removes the last way of confusing them: without it
    /// the pair `a`+`b:c` and the pair `a:b`+`c` would again merge into one name. Every new training
    /// is written with this encoder.
    /// </summary>
    public const string NamespacedLengthFeatureKeyCodecVersion = "namespaced-length-v2";

    /// <summary>
    /// The former order of the names of the route's OUTPUT labels: fifteen classes, the last of them
    /// the negative one. This axis describes the set of output labels and has nothing in common with
    /// the encoder of INPUT coordinate names above: that one is responsible for the addresses of the request
    /// features, this one for which route belongs to which coordinate.
    /// </summary>
    public const string LegacyFifteenLabelOrderVersion = "wiki-route-labels-15-v1";

    /// <summary>
    /// The current order of the output label names: the same fifteen classes at the same positions,
    /// then the system boundary mapper, then the cross-stack business flow graph.
    /// </summary>
    public const string ExtendedSeventeenLabelOrderVersion = "wiki-route-labels-17-v2";

    /// <summary>
    /// The mark given to a state that was migrated from fifteen coordinates to
    /// seventeen: its former admission on held-out rows is no longer in force, because
    /// the former scores were measured in another label space.
    /// </summary>
    public const string MigratedLabelOrderRequalificationWarning =
        "request_routing_migrated_label_order_requires_requalification";

    private const int EpochCount = 18;
    private const double LearningRate = 0.14;
    private const double LowConfidenceCeiling = 0.49;
    private const double NumericZero = 0.000000001;

    private static readonly ProjectWikiRequestRouteKind[] Labels =
    [
        ProjectWikiRequestRouteKind.ProjectWikiRequestRouterTraining,
        ProjectWikiRequestRouteKind.NegativeDpoTraining,
        ProjectWikiRequestRouteKind.ProjectValidation,
        ProjectWikiRequestRouteKind.AnswerComposerTraining,
        ProjectWikiRequestRouteKind.DocumentationGeneratorTraining,
        ProjectWikiRequestRouteKind.CodeTraceTraining,
        ProjectWikiRequestRouteKind.EntityImpactTraining,
        ProjectWikiRequestRouteKind.DocumentationBuild,
        ProjectWikiRequestRouteKind.StackVersionTraining,
        ProjectWikiRequestRouteKind.AnswerVerifierTraining,
        ProjectWikiRequestRouteKind.TraceAggregatorTraining,
        ProjectWikiRequestRouteKind.QueryPlanningTraining,
        ProjectWikiRequestRouteKind.ContextRoutingTraining,
        ProjectWikiRequestRouteKind.WikiQuestionAnswer,
        ProjectWikiRequestRouteKind.NotProjectWiki,
        // The two missing training classes are appended AFTER the negative class, not in its
        // place and not in the middle: the first fifteen labels must stay at their former
        // positions, otherwise every already saved weight would move into a foreign coordinate.
        ProjectWikiRequestRouteKind.SystemBoundaryMapperTraining,
        // The order of these two names is not arbitrary: it is exactly the order in which they were written by the
        // measured arm B of the taxonomy experiment, whose saved states this class must read.
        ProjectWikiRequestRouteKind.CrossStackBusinessFlowGraphTraining
    ];

    // The coordinate of the negative class, found BY NAME once when the type is loaded.
    // By name and not by position: the label list is appended at the end, so the number of the last
    // coordinate no longer equals the number of the negative class. The field stands right below the list
    // deliberately: static fields are computed in the order in which they are written, and the list must exist
    // before this name is looked up in it.
    private static readonly int NotProjectWikiIndex =
        Array.IndexOf(Labels, ProjectWikiRequestRouteKind.NotProjectWiki);

    // The actual order of the label names of this build, computed once. This is the very
    // order that is written into the saved state and with which a read state is compared.
    private static readonly string[] CurrentLabelNames =
        Labels.Select(label => label.ToString()).ToArray();

    // The verbatim order of the label names BEFORE the two training classes were appended. It is needed as
    // an identifying pattern: only an exact match with it permits reading
    // a 15-dimensional state and padding it with two zero coordinates. The list is written
    // by names and not as a slice of the current list: the pattern of the past must remain the past
    // even if the current list is one day rearranged.
    private static readonly string[] LegacyFifteenLabelNames =
    [
        nameof(ProjectWikiRequestRouteKind.ProjectWikiRequestRouterTraining),
        nameof(ProjectWikiRequestRouteKind.NegativeDpoTraining),
        nameof(ProjectWikiRequestRouteKind.ProjectValidation),
        nameof(ProjectWikiRequestRouteKind.AnswerComposerTraining),
        nameof(ProjectWikiRequestRouteKind.DocumentationGeneratorTraining),
        nameof(ProjectWikiRequestRouteKind.CodeTraceTraining),
        nameof(ProjectWikiRequestRouteKind.EntityImpactTraining),
        nameof(ProjectWikiRequestRouteKind.DocumentationBuild),
        nameof(ProjectWikiRequestRouteKind.StackVersionTraining),
        nameof(ProjectWikiRequestRouteKind.AnswerVerifierTraining),
        nameof(ProjectWikiRequestRouteKind.TraceAggregatorTraining),
        nameof(ProjectWikiRequestRouteKind.QueryPlanningTraining),
        nameof(ProjectWikiRequestRouteKind.ContextRoutingTraining),
        nameof(ProjectWikiRequestRouteKind.WikiQuestionAnswer),
        nameof(ProjectWikiRequestRouteKind.NotProjectWiki)
    ];

    private readonly Dictionary<string, double[]> _tokenWeights;
    private readonly double[] _biases;

    // The coordinate name encoder of THIS model. It is immutable and is chosen once at
    // creation: for training, the new one; for a restored state, the one with which this
    // state was written. One field per model and not a parameter per call, precisely so
    // that training and reading a decision cannot accidentally diverge in the coordinate addresses.
    private readonly string _featureKeyCodecVersion;
    private readonly ProjectWikiRequestRoutingGateEvidence? _gateEvidence;

    private ProjectWikiRequestRoutingTrainableModel(
        Dictionary<string, double[]> tokenWeights,
        double[] biases,
        // A mandatory parameter without a default value, deliberately: the encoder must not be
        // "forgotten", otherwise a silent default value will one day read foreign addresses.
        string featureKeyCodecVersion,
        ProjectWikiRequestRoutingGateEvidence? gateEvidence = null)
    {
        _tokenWeights = tokenWeights;
        _biases = biases;
        _featureKeyCodecVersion = featureKeyCodecVersion;
        _gateEvidence = gateEvidence;
    }

    public static ProjectWikiRequestRoutingTrainableModel Train(IReadOnlyList<ProjectWikiRequestRoutingDpoPair> rows)
    {
        // Any new training, including training on an empty set, writes coordinates with the NEW
        // encoder: only it keeps a single word and a pair of words at different addresses.
        // The old branch exists solely for reading previously saved states and
        // is never chosen by new training.
        var model = new ProjectWikiRequestRoutingTrainableModel(
            [],
            new double[Labels.Length],
            NamespacedLengthFeatureKeyCodecVersion);
        // The features of a lesson depend only on its text, so they are the same in all
        // epochs: we compute them once per row instead of EpochCount times. The array lives
        // only inside this call, one element per row, without grouping
        // identical texts: the order of the rows, the number of presentations and the weights do not change.
        // The encoder is taken from the model itself and not from the constant again: this way the addresses
        // at which training WRITES the weights coincide by construction with the addresses at which
        // this same model will READ them when making a decision.
        var prepared = rows
            .Select(row => (Row: row, Features: Featurize(row.Prompt, model._featureKeyCodecVersion)))
            .ToArray();
        for (var epoch = 0; epoch < EpochCount; epoch++)
        {
            foreach (var item in prepared)
            {
                var row = item.Row;
                var features = item.Features;
                var expected = LabelIndex(row.ExpectedRouteKind);

                // If not a single score is measured, there is no prediction and nowhere
                // to move the weights: in this case the former helper would return
                // a not-a-number route, and the weight edit would go by an arbitrary
                // label, spoiling the state even more. Such a lesson row
                // is skipped. The honest boundary: today it is impossible to go through this
                // branch: training starts from zero weights, and the lesson
                // features are finite, so the scores here are always measured; this is
                // a protection of the contract, not a proven repair.
                if (!model.TryPredictIndex(features, out var predicted))
                    continue;

                if (predicted == expected)
                    continue;

                foreach (var (token, value) in features)
                {
                    var weights = model.GetWeights(token);
                    weights[expected] += LearningRate * value;
                    weights[predicted] -= LearningRate * value;
                }

                model._biases[expected] += LearningRate;
                model._biases[predicted] -= LearningRate;
            }
        }

        return model;
    }

    public static ProjectWikiRequestRoutingTrainableModel FromSnapshot(ProjectWikiRequestRoutingModelSnapshot snapshot)
    {
        // The encoder is resolved as the FIRST action, before the weights are transferred and before any route
        // is read. The order here is part of the contract, not a style: a corrupted state must
        // be rejected before even one decision is made on its weights.
        var featureKeyCodecVersion = ResolveFeatureKeyCodecVersion(snapshot.FeatureKeyCodecVersion);

        // The order of the output label names is resolved likewise as the SECOND action and for the same
        // reason as the feature encoder: before the weights are transferred and before any route
        // is read. If the label list is not recognised, not a single decision is made on these
        // weights, because it is unknown which coordinate belongs to which route.
        var labelOrder = ResolveLabelOrder(snapshot.Labels);

        // The weights are transferred ONLY after the label order has been recognised, and they are transferred by
        // the positions of the RECOGNISED list: the former named coordinates stay in their
        // places, the appended ones get zero. The names of the feature coordinates are not
        // renamed or multiplied in the process: from one merged weight it is impossible to find out
        // which part of it belonged to the word and which to the pair of words.
        return new(
            snapshot.TokenWeights.ToDictionary(
                item => item.Key,
                item => MigrateVectorToCurrentLabels(item.Value, labelOrder, $"tokenWeights['{item.Key}']"),
                StringComparer.Ordinal),
            MigrateVectorToCurrentLabels(snapshot.Biases, labelOrder, "biases"),
            featureKeyCodecVersion,
            // The admission of a state that was read is decided separately: a state migrated from fifteen
            // coordinates loses its former admission, while one already written in the new order
            // keeps its own and is checked by the former gate.
            ResolveGateEvidenceAfterLabelOrderMigration(snapshot, labelOrder));
    }

    /// <summary>
    /// Turns the order of label names recorded in the state into a recognised version of this
    /// order and refuses if the order is not recognised.
    ///
    /// Why this comparison appeared at all. The former reader did not look at the label list at all: it
    /// took the weight vectors and fitted their length to the current number of labels, dropping the surplus and
    /// padding what was missing with zeros, silently and by positions. While the number of labels did not change,
    /// the fitting was an identity and did no harm. The moment the list grew from
    /// fifteen to seventeen, the same fitting began to carry LEARNED MEANING INTO A FOREIGN
    /// COORDINATE for any state written in another order, and not a single test would have turned
    /// red by itself: the lengths would have matched, and a route would have been chosen confidently and wrongly.
    ///
    /// Three outcomes, and why exactly these. An exact match with the former list of fifteen
    /// names means a state written before the extension: its fifteen coordinates keep their
    /// positions, the two new ones get zero. An exact match with the current list of seventeen
    /// names is accepted as is. Everything else (a missing list, an empty list,
    /// another order, a duplicate name, another list length) means a corrupted or foreign
    /// state, and the answer is a refusal.
    ///
    /// Why a refusal and not fitting by length. Guessing by length looks tempting: fifteen
    /// numbers are probably the former order. But fifteen numbers could also have come from a foreign model
    /// with another set of labels, and then the error is silent and exactly where it is most costly.
    ///
    /// Why the labels have no "the field is absent altogether" case, unlike the feature encoder. The label
    /// list is a non-empty positional member of the state record, it exists in every
    /// saved state from the very first one. Therefore a missing or empty list is
    /// not "a state older than the axis" but a sign of a corrupted record.
    ///
    /// Why an exception and not a result envelope. The same reason as for the feature
    /// encoder: the transfer card prescribed the refusal as an exception, and on the working path the state
    /// loader (`ProjectWikiRequestRoutingSnapshotLoader`) already wraps the restoration and
    /// turns such a refusal into a named refusal envelope with the unusable-state code.
    /// </summary>
    private static LabelOrderPlan ResolveLabelOrder(string[]? storedLabels)
    {
        // There is no list at all: there is nothing to read such a state with, because nothing declares
        // which routes the coordinates belong to.
        if (storedLabels is null)
            throw new InvalidDataException(
                "Project wiki request routing snapshot carries no route label list; recognized label orders are " +
                $"'{LegacyFifteenLabelOrderVersion}' ({LegacyFifteenLabelNames.Length} labels) and " +
                $"'{ExtendedSeventeenLabelOrderVersion}' ({CurrentLabelNames.Length} labels).");

        // The former order of fifteen names: fifteen coordinates are kept, the two
        // appended ones get zero.
        if (LabelNamesMatchExactly(storedLabels, LegacyFifteenLabelNames))
            return new LabelOrderPlan(LegacyFifteenLabelOrderVersion, LegacyFifteenLabelNames.Length, true);

        // The current order of seventeen names: the state is accepted as is, there is no
        // migration, so its admission is its own as well.
        if (LabelNamesMatchExactly(storedLabels, CurrentLabelNames))
            return new LabelOrderPlan(ExtendedSeventeenLabelOrderVersion, CurrentLabelNames.Length, false);

        // An empty list lands in the same place as a foreign order, a duplicate name and another list
        // length, and this is deliberate: padding or cutting such a vector by positions is forbidden.
        throw new InvalidDataException(
            $"Project wiki request routing snapshot declares an unrecognized route label order of {storedLabels.Length} " +
            $"labels [{string.Join(", ", storedLabels)}]; recognized label orders are " +
            $"'{LegacyFifteenLabelOrderVersion}' ({LegacyFifteenLabelNames.Length} labels) and " +
            $"'{ExtendedSeventeenLabelOrderVersion}' ({CurrentLabelNames.Length} labels).");
    }

    /// <summary>
    /// The recognised label order of the state that was read: its compatibility version, how many
    /// coordinates this order declares and whether the state must be migrated to the current list.
    /// </summary>
    private readonly record struct LabelOrderPlan(string Version, int DeclaredLabelCount, bool RequiresMigration);

    /// <summary>
    /// Compares two lists of label names character by character and by position, without regard to culture:
    /// a label name is an identifying mark, not human text. Exact list
    /// equality closes three troubles at once with one check: another order will not match,
    /// another length will not match, and a duplicate name will not match because in both
    /// identifying patterns all names are different.
    /// </summary>
    private static bool LabelNamesMatchExactly(string[] storedLabels, string[] recognizedLabels)
    {
        // A different length is a different order; there is nothing further to compare.
        if (storedLabels.Length != recognizedLabels.Length)
            return false;

        for (var index = 0; index < storedLabels.Length; index++)
        {
            // The name must stand in the same place as in the pattern: it is precisely the position of the name
            // that is the address of the learned weight.
            if (!StringComparer.Ordinal.Equals(storedLabels[index], recognizedLabels[index]))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Carries one weight vector of the state that was read into the current label space by
    /// the positions of the RECOGNISED list and refuses if the vector length does not match the number
    /// of coordinates declared by this list.
    ///
    /// How this differs from the former silent fitting. The former helper took any vector
    /// of any length, copied as many numbers as fitted, and left the rest as zeros.
    /// Here the vector length is a checked condition and not something to be fitted: a vector of
    /// fourteen or sixteen numbers with a recognised list of fifteen means
    /// a corrupted record, not grounds for padding it with a zero.
    /// </summary>
    private static double[] MigrateVectorToCurrentLabels(double[] values, LabelOrderPlan labelOrder, string vectorName)
    {
        // There is no vector at all: this is a corrupted record, not an empty state.
        if (values is null)
            throw new InvalidDataException(
                $"Project wiki request routing snapshot vector '{vectorName}' is missing while its declared label order " +
                $"'{labelOrder.Version}' requires {labelOrder.DeclaredLabelCount} coordinates.");

        // The length must exactly match the number of coordinates declared by the recognised list.
        if (values.Length != labelOrder.DeclaredLabelCount)
            throw new InvalidDataException(
                $"Project wiki request routing snapshot vector '{vectorName}' has {values.Length} coordinates while its " +
                $"declared label order '{labelOrder.Version}' requires {labelOrder.DeclaredLabelCount}.");

        // The current label space cannot be narrower than the recognised one: otherwise the transfer would lose
        // learned coordinates instead of adding to them.
        if (labelOrder.DeclaredLabelCount > Labels.Length)
            throw new InvalidDataException(
                $"Project wiki request routing snapshot vector '{vectorName}' declares {labelOrder.DeclaredLabelCount} " +
                $"coordinates while this build knows only {Labels.Length} route labels.");

        // The former coordinates move to THEIR OWN positions, the appended ones stay zeros:
        // precisely zeros, not an average, not a copy of a neighbour and not a hidden mask.
        var migrated = new double[Labels.Length];
        Array.Copy(values, migrated, labelOrder.DeclaredLabelCount);
        return migrated;
    }

    /// <summary>
    /// Decides which admission on held-out rows the state that was read receives.
    ///
    /// A state already written in the current label order migrates nothing: its admission
    /// stays the one that came with the snapshot and is checked by the former gate without changes.
    ///
    /// A state migrated from fifteen coordinates to seventeen loses its former admission.
    /// The reason is not a formal one: adding even zero coordinates can change the best
    /// route, the second largest and the margin between them: it is enough for the former scores
    /// to be negative, and then a fresh zero becomes the best. So the former admission numbers
    /// were measured on another model and cannot be a permission in force; historical
    /// evidence they can be, so the observations themselves are kept as is.
    ///
    /// What is deliberately absent here. The quality assessment is not improved by a migration: neither the
    /// accuracy, nor the fraction of wrong marks, nor the average confidence, nor the thresholds, nor the identifying
    /// number of the evaluation is touched. Exactly two flags change, "admission passed" and "publication
    /// permitted", and both only towards prohibition, plus a mark is added by which
    /// a person sees the reason.
    /// </summary>
    private static ProjectWikiRequestRoutingGateEvidence ResolveGateEvidenceAfterLabelOrderMigration(
        ProjectWikiRequestRoutingModelSnapshot snapshot,
        LabelOrderPlan labelOrder)
    {
        // The snapshot's historical observations are taken as is and are not edited in a single number.
        var storedGate = snapshot.ToGateEvidence();

        // There was no migration: the snapshot's admission stays its admission.
        if (!labelOrder.RequiresMigration)
            return storedGate;

        // The snapshot's former marks are kept before the new one so that the reader does not lose what
        // the snapshot reported about itself; a missing list of marks is considered empty.
        string[] storedWarnings = storedGate.Warnings ?? [];

        // There was a migration: the admission is closed, publication is forbidden, the reason is named
        // by a mark.
        return storedGate with
        {
            HeldOutGatePassed = false,
            PublishAllowed = false,
            Warnings = [.. storedWarnings, MigratedLabelOrderRequalificationWarning]
        };
    }

    /// <summary>
    /// Turns the encoder name recorded in the state into the encoder with which this
    /// state will be read, and refuses if the name is not recognised.
    ///
    /// Three outcomes, and why exactly these. A missing value is every state
    /// written before the version axis appeared, so it means the old concatenating encoder:
    /// this way already saved training keeps finding its weights. One of the two recognised
    /// names is accepted as is. Everything else, an empty string and any unfamiliar name,
    /// means a corrupted or foreign state, and the answer is a refusal.
    ///
    /// Why a refusal and not choosing the encoder by the look of the addresses. Guessing looks tempting:
    /// addresses of the new kind start with `u:` and `b:`. But the word `u` in a request is a legitimate word, and
    /// the old encoder could have written the address `u:13:load_customer` as an ordinary pair of words.
    /// So guessing errs silently and precisely on those states where an error is most costly,
    /// and that is why it is not here.
    ///
    /// Why an exception and not a result envelope. The project rule requires a result envelope from a public
    /// method; here the transfer card prescribed the refusal precisely as an exception,
    /// and this is kept consciously. On the working path this does NOT let the exception out:
    /// the state loader (`ProjectWikiRequestRoutingSnapshotLoader`) already wraps the restoration
    /// call and turns such a refusal into a named refusal envelope with the unusable-state
    /// code.
    /// </summary>
    private static string ResolveFeatureKeyCodecVersion(string? storedFeatureKeyCodecVersion)
    {
        // There is no field at all: this state is older than the version axis itself and must be read by the old
        // branch. The check stands separately from the name comparison so that "no field" is never
        // mixed up with "the field is there but empty".
        if (storedFeatureKeyCodecVersion is null)
            return LegacyJoinedFeatureKeyCodecVersion;

        // There are exactly two recognised names, and they are compared character by character, without regard to
        // culture: an encoder name is an identifying mark, not human text.
        if (StringComparer.Ordinal.Equals(storedFeatureKeyCodecVersion, LegacyJoinedFeatureKeyCodecVersion) ||
            StringComparer.Ordinal.Equals(storedFeatureKeyCodecVersion, NamespacedLengthFeatureKeyCodecVersion))
            return storedFeatureKeyCodecVersion;

        // An empty string lands in the same place as any unfamiliar name, and this is deliberate:
        // a field that is present but empty is a sign of a corrupted record, not a sign of an old
        // state. Falling back to the new encoder is forbidden here: this would silently read
        // foreign addresses and would output a confident but foreign route.
        throw new InvalidDataException(
            "Project wiki request routing snapshot declares an unknown feature key codec version " +
            $"'{storedFeatureKeyCodecVersion}'; recognized versions are " +
            $"'{LegacyJoinedFeatureKeyCodecVersion}' and '{NamespacedLengthFeatureKeyCodecVersion}'.");
    }

    public ProjectWikiRequestRoutingDecision Route(string prompt)
        => DecideOrDefer(prompt, requireEvaluationGate: true);

    internal ProjectWikiRequestRoutingDecision RouteForEvaluation(string prompt)
        => DecideOrDefer(prompt, requireEvaluationGate: false);

    // Attaching the gate evidence carries the encoder TOGETHER with the weights. Otherwise the new
    // model would get the same coordinate addresses but would read them by another branch, which is
    // exactly the silent corruption against which this whole axis was introduced. On the working path this
    // is the only step between training and saving the state: the training composition calls
    // `WithGateEvidence(...).ToSnapshot(...)`, so a loss of the encoder precisely here would reach
    // the saved file.
    public ProjectWikiRequestRoutingTrainableModel WithGateEvidence(ProjectWikiRequestRoutingGateEvidence gateEvidence)
        => new(CopyTokenWeights(_tokenWeights), _biases.ToArray(), _featureKeyCodecVersion, gateEvidence);

    public ProjectWikiRequestRoutingModelSnapshot ToSnapshot(ProjectWikiRequestRoutingGateEvidence? gateEvidence = null)
    {
        var selectedGate = gateEvidence ?? _gateEvidence ?? MissingEvaluationGate();
        return new ProjectWikiRequestRoutingModelSnapshot(
            "averaged-token-perceptron-v1",
            // The actual order of the label names of THIS build, as its own copy of the array. A copy and not
            // the shared static array: otherwise a reader of the state could imperceptibly change
            // the identifying pattern by which this same state is later compared.
            [.. CurrentLabelNames],
            CopyTokenWeights(_tokenWeights),
            _biases.ToArray(),
            EpochCount,
            _tokenWeights.Count,
            selectedGate.TrainingRowCount,
            selectedGate.HeldOutRowCount,
            selectedGate.EvaluationId,
            selectedGate.RouteAccuracy,
            selectedGate.WrongAnnotationRate,
            selectedGate.AverageConfidence,
            selectedGate.SemanticQualityClaimed,
            selectedGate.HeldOutGatePassed,
            selectedGate.MinimumRouteAccuracy,
            selectedGate.MinimumWrongAnnotationRate,
            selectedGate.MinimumAverageConfidence,
            selectedGate.MinimumTopTwoMargin,
            selectedGate.MinimumSelectionConfidence,
            selectedGate.PublishAllowed,
            selectedGate.Warnings)
        {
            // The encoder is written into the state next to the weights because it is the key to
            // their addresses: without it a future reader does not know under which names these weights lie.
            // The model kind does not change in the process: the new axis describes the input coordinate names,
            // not the set of the route's output labels.
            FeatureKeyCodecVersion = _featureKeyCodecVersion,
            // The compatibility version of the actual order of the output labels, written next to
            // the order itself. The order itself stays the main thing: the reader recognises it by an exact
            // comparison of the name list, because already saved 15-dimensional states do not carry
            // this axis at all. The version is needed by a person and by a future reader as a short
            // name of the same fact. The value is constant here precisely because a state that was
            // read is migrated to the current order at load, and so any
            // state being saved is already written in the current order.
            LabelOrderVersion = ExtendedSeventeenLabelOrderVersion
        };
    }

    public static ProjectWikiRequestRoutingDecision BuildLowConfidenceDecision(
        string reason,
        ProjectWikiRequestRoutingDecisionStatus status = ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
        ProjectWikiRequestRoutingGateEvidence? gateEvidence = null,
        double topTwoMargin = 0,
        string[]? warnings = null)
    {
        var selectedWarnings = warnings is { Length: > 0 }
            ? warnings
            : ["request_routing_deferred_needs_second_pass"];
        return new ProjectWikiRequestRoutingDecision(
            ProjectWikiRequestRouteKind.NotProjectWiki,
            "main-orchestrator",
            reason,
            LowConfidenceFromMargin(topTwoMargin),
            [],
            selectedWarnings)
        {
            DecisionStatus = status,
            GateEvidence = gateEvidence,
            TopTwoMargin = topTwoMargin
        };
    }

    private ProjectWikiRequestRoutingDecision DecideOrDefer(string prompt, bool requireEvaluationGate)
    {
        // Reading a decision must build the coordinate names with THE SAME encoder with which they
        // were written, otherwise not a single learned weight will be found: the scores will be made up of the
        // biases alone, and the router will confidently answer the wrong thing. The encoder is taken from the model
        // itself, so a trained state and a restored state are read equally correctly.
        var features = Featurize(prompt ?? "", _featureKeyCodecVersion);
        var scores = Score(features);

        // The contract of the selection helper has changed, and this is the main thing in this edit:
        // previously it promised "there is always a best one", now it honestly answers that
        // there was nothing to choose from. Why the former promise is wrong for an unmeasured
        // score is explained in detail at the helper itself below.
        var hasMeasuredScore = TryMaxMeasuredIndex(scores, out var predicted);
        var topTwoMargin = ComputeTopTwoMargin(scores);

        if (!HasTrainedSignal())
            return BuildLowConfidenceDecision(
                "Request routing deferred for second pass because this trainable model has no trained route weights.",
                ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
                _gateEvidence,
                topTwoMargin,
                ["request_routing_model_untrained"]);

        // The refusal for the reason "not a single route score is measured" stands before
        // the comparisons with the thresholds: there is simply nothing to compare. It does not replace
        // the check "all scores are zero" and does not change its meaning: an unmeasured
        // score is not a zero, so that door did not see this case and
        // could not see it. A person can tell the three refusal reasons apart: "the model is not
        // trained", "there are no trained scores at all" and "all scores are zero"; the first
        // is cured by training, the second by repairing the measurement or the trained
        // state, the third by improving the model.
        if (!hasMeasuredScore)
            return BuildLowConfidenceDecision(
                "Request routing deferred for second pass because no route score is a measured finite number.",
                ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
                _gateEvidence,
                topTwoMargin,
                ["request_routing_scores_" + ProjectWikiMeasuredNumberRule.NotMeasuredReasonSuffix]);

        if (scores.All(IsZero))
            return BuildLowConfidenceDecision(
                "Request routing deferred for second pass because every route score is zero.",
                ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
                _gateEvidence,
                topTwoMargin,
                ["request_routing_scores_all_zero"]);

        // The refusal for the reason "the margin between the two best is not measured" stands BEFORE
        // the comparison with the margin threshold. This case is reachable even when a choice
        // has been made: an unmeasured score takes no part in the choice, but it stays in the computation
        // of the margin, and plus infinity at the top gives an infinite
        // margin. The single comparison with the threshold is powerless here: "not a number" is false in
        // any comparison, and infinity is greater than any threshold, so
        // the former door silently answered "the margin is sufficient".
        if (!ProjectWikiMeasuredNumberRule.IsMeasured(topTwoMargin))
            return BuildLowConfidenceDecision(
                "Request routing deferred for second pass because the top-two route margin is not a measured finite number.",
                ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
                _gateEvidence,
                topTwoMargin,
                ["request_routing_margin_" + ProjectWikiMeasuredNumberRule.NotMeasuredReasonSuffix]);

        // The former comparison with the former margin threshold; neither the value nor the strictness
        // changed.
        if (topTwoMargin < MinimumTopTwoMargin)
            return BuildLowConfidenceDecision(
                "Request routing deferred for second pass because the top-two route margin is below the selection threshold.",
                ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
                _gateEvidence,
                topTwoMargin,
                ["request_routing_margin_below_gate"]);

        // The held-out evaluation gate. The decision is made by the check ITSELF by the TRUSTED thresholds of this
        // file, not by a passed flag read from the snapshot and not by thresholds that came together with
        // the snapshot. The refusal reason names the exact field, not only the general mark.
        var gateRefusal = requireEvaluationGate
            ? DescribeEvaluationGateRefusal(_gateEvidence)
            : null;
        if (gateRefusal is not null)
            return BuildLowConfidenceDecision(
                gateRefusal.Value.Reason,
                ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
                _gateEvidence,
                topTwoMargin,
                // The general mark is kept first so that the former readers of the warnings
                // keep seeing it; the second one names the exact field.
                ["request_routing_missing_or_failed_eval_gate", gateRefusal.Value.Warning]);

        var confidence = CalibratedConfidence(scores, predicted, topTwoMargin);

        // Here the confidence is measured already by construction: the chosen route
        // points to a measured score, the margin is checked above, and the assembly itself
        // refuses on unmeasured terms before the arithmetic. Relying on
        // clamping to an interval was not possible: clamping "not a number" to an interval
        // is again "not a number", so this door let it through and the route
        // was chosen with an unmeasured confidence.
        if (confidence < MinimumSelectionConfidence)
            return BuildLowConfidenceDecision(
                "Request routing deferred for second pass because calibrated confidence is below the selection threshold.",
                ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
                _gateEvidence,
                topTwoMargin,
                ["request_routing_confidence_below_gate"]);

        var routeKind = Labels[predicted];
        return routeKind switch
        {
            ProjectWikiRequestRouteKind.ProjectWikiRequestRouterTraining => Decision(routeKind, ProjectWikiRequestRouterUnit.UnitId, "The held-out-gated request routing baseline selected request-router training.", confidence, ["developer_prompt", "route_kind_taxonomy"], topTwoMargin),
            ProjectWikiRequestRouteKind.NegativeDpoTraining => Decision(routeKind, NegativeDpoGeneratorTrainingRunner.UnitId, "The held-out-gated request routing baseline selected negative DPO training.", confidence, ["accepted_documentation_units", "negative_type_taxonomy"], topTwoMargin),
            ProjectWikiRequestRouteKind.ProjectValidation => Decision(routeKind, nameof(ProjectWikiRealProjectValidationRunner), "The held-out-gated request routing baseline selected real project wiki validation.", confidence, ["project_roots", "wiki_domain_root", "validation_question_set", "exact_evidence_gate"], topTwoMargin),
            ProjectWikiRequestRouteKind.AnswerComposerTraining => Decision(routeKind, ProjectWikiAnswerComposerTrainingRunner.UnitId, "The held-out-gated request routing baseline selected answer composition training.", confidence, ["retrieved_evidence", "answer_contract"], topTwoMargin),
            ProjectWikiRequestRouteKind.DocumentationGeneratorTraining => Decision(routeKind, DocumentationGeneratorUnit.UnitId, "The held-out-gated request routing baseline selected documentation generator training.", confidence, ["documentation_unit", "required_fields"], topTwoMargin),
            ProjectWikiRequestRouteKind.CodeTraceTraining => Decision(routeKind, CodeTraceBuilderUnit.UnitId, "The held-out-gated request routing baseline selected code trace training.", confidence, ["source_text", "expected_call_edges", "expected_value_flows"], topTwoMargin),
            ProjectWikiRequestRouteKind.EntityImpactTraining => Decision(routeKind, EntityImpactMapperUnit.UnitId, "The held-out-gated request routing baseline selected entity impact training.", confidence, ["entity_name", "evidence_records", "touchpoint_taxonomy"], topTwoMargin),
            ProjectWikiRequestRouteKind.DocumentationBuild => Decision(routeKind, ProjectDocumentationPipelineOrchestrator.FlowId, "The held-out-gated request routing baseline selected documentation build.", confidence, ["project_root", "documentation_version"], topTwoMargin),
            ProjectWikiRequestRouteKind.StackVersionTraining => Decision(routeKind, StackAndVersionClassifierUnit.UnitId, "The held-out-gated request routing baseline selected stack/version training.", confidence, ["csproj_text", "stack_version_taxonomy"], topTwoMargin),
            ProjectWikiRequestRouteKind.AnswerVerifierTraining => Decision(routeKind, ProjectAnswerVerifier.UnitId, "The held-out-gated request routing baseline selected answer verifier training.", confidence, ["candidate_answer", "evidence_index", "expected_project_id"], topTwoMargin),
            ProjectWikiRequestRouteKind.TraceAggregatorTraining => Decision(routeKind, WikiTraceAggregatorUnit.UnitId, "The held-out-gated request routing baseline selected trace aggregation training.", confidence, ["wiki_query_traces", "wiki_unit_traces"], topTwoMargin),
            ProjectWikiRequestRouteKind.QueryPlanningTraining => Decision(routeKind, ProjectWikiQueryPlanningFlow.FlowId, "The held-out-gated request routing baseline selected query planning training.", confidence, ["developer_prompt", "query_plan_taxonomy"], topTwoMargin),
            ProjectWikiRequestRouteKind.ContextRoutingTraining => Decision(routeKind, WikiContextRoutingUnit.UnitId, "The held-out-gated request routing baseline selected context routing training.", confidence, ["query_plan", "retriever_availability"], topTwoMargin),
            ProjectWikiRequestRouteKind.WikiQuestionAnswer => Decision(routeKind, ProjectLocalWikiOrchestrator.FlowId, "The held-out-gated request routing baseline selected project-local wiki answering.", confidence, ["project_id", "wiki_domain_root", "question"], topTwoMargin),
            // Two new branches: without them the trained coordinate would stay unavailable
            // to the consumer: the choice would be made, but the parsing of its name would fall through to the general
            // case below and would answer with the main orchestrator, that is, with the negative class.
            // The target and the mandatory inputs are taken VERBATIM from the corresponding branches of the static
            // router (`ProjectWikiRequestRouterUnit`), so that the trained and the static
            // choice require one and the same from the recipient and not two different sets of inputs.
            ProjectWikiRequestRouteKind.SystemBoundaryMapperTraining => Decision(routeKind, SystemBoundaryMapperUnit.UnitId, "The held-out-gated request routing baseline selected system-boundary mapper training.", confidence, ["project_evidence", "route_or_call_markers", "data_markers", "boundary_taxonomy"], topTwoMargin),
            ProjectWikiRequestRouteKind.CrossStackBusinessFlowGraphTraining => Decision(routeKind, CrossStackBusinessFlowGraphUnit.UnitId, "The held-out-gated request routing baseline selected cross-stack business-flow graph training.", confidence, ["system_boundary_map", "angular_client_markers", "server_api_markers", "stored_procedure_markers", "ui_consumer_markers"], topTwoMargin),
            _ => Decision(ProjectWikiRequestRouteKind.NotProjectWiki, "main-orchestrator", "The held-out-gated request routing baseline selected the main orchestrator.", confidence, [], topTwoMargin)
        };
    }

    private ProjectWikiRequestRoutingDecision Decision(
        ProjectWikiRequestRouteKind routeKind,
        string targetUnitId,
        string reason,
        double confidence,
        string[] requiredInputs,
        double topTwoMargin)
        => new(routeKind, targetUnitId, reason, confidence, requiredInputs, [])
        {
            DecisionStatus = ProjectWikiRequestRoutingDecisionStatus.Selected,
            GateEvidence = _gateEvidence,
            TopTwoMargin = topTwoMargin
        };

    private bool TryPredictIndex(Dictionary<string, double> features, out int predicted)
        // The same changed contract as in choosing the best one: there may be no
        // prediction at all if not a single score is measured.
        => TryMaxMeasuredIndex(Score(features), out predicted);

    private double[] Score(Dictionary<string, double> features)
    {
        var scores = _biases.ToArray();
        foreach (var (token, value) in features)
        {
            if (!_tokenWeights.TryGetValue(token, out var weights))
                continue;

            for (var index = 0; index < scores.Length; index++)
                scores[index] += weights[index] * value;
        }

        return scores;
    }

    private double[] GetWeights(string token)
    {
        if (_tokenWeights.TryGetValue(token, out var weights))
            return weights;

        weights = new double[Labels.Length];
        _tokenWeights[token] = weights;
        return weights;
    }

    private bool HasTrainedSignal()
        => _biases.Any(value => !IsZero(value)) ||
           _tokenWeights.Values.Any(weights => weights.Any(value => !IsZero(value)));

    // GateRefusal: one gate refusal reason: a human phrase and a mark with the exact field.
    // Visibility inside the assembly and not inside the class: this same type is now read by a second
    // consumer of the same domain, the narrow entry of the training composition.
    //
    // The exact limit of this visibility, and it is wider than the domain assembly. The type above and the
    // check below are visible inside the domain assembly and ALSO to the test assembly, through the already
    // existing friend assembly entry in the project file
    // `42.ProjectWikiDomain.csproj`, which was added there earlier and for another reason: for
    // the internal answer read path `RouteForEvaluation`. This edit did not create
    // that entry, and the project file was not changed.
    //
    // What the extension nevertheless does NOT do. The public contract of the domain is not extended: not
    // a single public member is added, the public selection entry and its thresholds
    // are not touched. And not a single test uses this path: the extended part has exactly
    // two consumers, this same class's own selection entry and the narrow entry
    // of the training composition, and both are inside the domain.
    internal readonly record struct GateRefusal(string Reason, string Warning);

    // DescribeEvaluationGateRefusal: the ONLY check of the held-out evaluation gate. Null
    // means "the gate is passed"; otherwise the reason and the exact field are named.
    //
    // Why it became visible inside the assembly. This same admission policy is needed by a second
    // consumer, the narrow entry of the training composition before the training dispatch. Copying it
    // there was not allowed: two copies of one policy would diverge exactly as three separate
    // records of the publication threshold once diverged. Therefore the check is not copied and
    // not changed but PROVIDED: not a single threshold, not a single text, not a single reason code and
    // none of the four steps below is touched. The topic choice is not repeated in the process:
    // the check accepts the gate evidence and not the request string, so a second
    // route choice by words cannot arise from it.
    //
    // What was wrong, in human terms. The former check compared three observations with
    // thresholds that CAME TOGETHER WITH THE SNAPSHOT (`gateEvidence.Minimum...`) and additionally
    // required the passed flag saved in the snapshot. The trusted thresholds of this file, 0.95,
    // 1.0 and 0.85, took no part in the comparison at all: they filled only an empty gate. Therefore
    // a snapshot that brought its own zero thresholds and a passed flag opened the route for any
    // observations. The finiteness of the numbers was not checked either for the observations or for the thresholds:
    // plus infinity is greater than any threshold, that is, an unmeasured observation passed the gate, while
    // "not a number" gave a refusal without naming the field.
    //
    // What it became. First it is checked that all three observations are real measured numbers. Then
    // that the saved thresholds are measured AND match the policy in force: finiteness by
    // itself is not a permitted threshold. Only then come the comparisons, and the observations
    // are compared with the TRUSTED thresholds. The saved passed flag remains, but it can
    // only FORBID: permission is given by the comparison, not by a flag from the snapshot.
    //
    // What was added on 13 November 2026. Between the measured check and the comparison of the thresholds a range
    // step appeared: each of the three fractions must lie in the interval from zero to one inclusive.
    // A finite number above one, for example an accuracy of 1.01, previously passed both the
    // measured check as a real number and the comparison "not below 0.95", that is, it opened the route
    // with a value that a fraction cannot have. The order of the steps is mandatory in both directions:
    // an unmeasured number is still refused with the former reason "not measured" and not with the new
    // range reason.
    //
    // What is deliberately absent here. Neither reducing infinity to one, nor substituting zero, nor
    // lowering the thresholds in force: an unmeasured value is a refusal, not grounds for softening a threshold.
    internal static GateRefusal? DescribeEvaluationGateRefusal(
        ProjectWikiRequestRoutingGateEvidence? gateEvidence)
    {
        // There is no gate at all: the snapshot came without evidence of an evaluation on held-out rows.
        if (gateEvidence is null)
            return new GateRefusal(
                "Request routing deferred for second pass because no held-out evaluation gate is attached to this snapshot.",
                "request_routing_snapshot_missing_eval_gate");

        // Step 1: all three compared observations must be real measured numbers.
        if (!ProjectWikiMeasuredNumberRule.IsMeasured(gateEvidence.RouteAccuracy))
            return new GateRefusal(
                "Request routing deferred for second pass because the held-out route accuracy of this snapshot is not a measured number.",
                "request_routing_gate_route_accuracy_" + ProjectWikiMeasuredNumberRule.NotMeasuredReasonSuffix);
        if (!ProjectWikiMeasuredNumberRule.IsMeasured(gateEvidence.WrongAnnotationRate))
            return new GateRefusal(
                "Request routing deferred for second pass because the wrong-annotation rate of this snapshot is not a measured number.",
                "request_routing_gate_wrong_annotation_rate_" + ProjectWikiMeasuredNumberRule.NotMeasuredReasonSuffix);
        if (!ProjectWikiMeasuredNumberRule.IsMeasured(gateEvidence.AverageConfidence))
            return new GateRefusal(
                "Request routing deferred for second pass because the average confidence of this snapshot is not a measured number.",
                "request_routing_gate_average_confidence_" + ProjectWikiMeasuredNumberRule.NotMeasuredReasonSuffix);

        // Step 1a: each of the three fractions must lie in the interval from zero to one inclusive.
        // It stands AFTER the measured check and BEFORE the comparison of the thresholds and the comparisons with them:
        // an unmeasured number must be named by the former reason "not measured", and a finite number outside the
        // interval by its own one. Exactly zero and exactly one are legitimate and get no refusal.
        if (!ProjectWikiMeasuredNumberRule.IsMeasuredFraction(gateEvidence.RouteAccuracy))
            return new GateRefusal(
                "Request routing deferred for second pass because the held-out route accuracy of this snapshot is outside the zero-to-one range.",
                "request_routing_gate_route_accuracy_" + ProjectWikiMeasuredNumberRule.FractionOutOfRangeReasonSuffix);
        if (!ProjectWikiMeasuredNumberRule.IsMeasuredFraction(gateEvidence.WrongAnnotationRate))
            return new GateRefusal(
                "Request routing deferred for second pass because the wrong-annotation rate of this snapshot is outside the zero-to-one range.",
                "request_routing_gate_wrong_annotation_rate_" + ProjectWikiMeasuredNumberRule.FractionOutOfRangeReasonSuffix);
        if (!ProjectWikiMeasuredNumberRule.IsMeasuredFraction(gateEvidence.AverageConfidence))
            return new GateRefusal(
                "Request routing deferred for second pass because the average confidence of this snapshot is outside the zero-to-one range.",
                "request_routing_gate_average_confidence_" + ProjectWikiMeasuredNumberRule.FractionOutOfRangeReasonSuffix);

        // Step 2: the saved thresholds must match the policy in force in this file.
        // Whether a threshold is measured is checked by the same comparison: an unmeasured number does not equal
        // the trusted threshold at any value of it.
        if (gateEvidence.MinimumRouteAccuracy != MinimumHeldOutRouteAccuracy)
            return new GateRefusal(
                "Request routing deferred for second pass because the stored route-accuracy threshold of this snapshot does not match the active policy threshold.",
                "request_routing_gate_route_accuracy_threshold_untrusted");
        if (gateEvidence.MinimumWrongAnnotationRate != MinimumWrongAnnotationRate)
            return new GateRefusal(
                "Request routing deferred for second pass because the stored wrong-annotation threshold of this snapshot does not match the active policy threshold.",
                "request_routing_gate_wrong_annotation_rate_threshold_untrusted");
        if (gateEvidence.MinimumAverageConfidence != MinimumAverageConfidence)
            return new GateRefusal(
                "Request routing deferred for second pass because the stored average-confidence threshold of this snapshot does not match the active policy threshold.",
                "request_routing_gate_average_confidence_threshold_untrusted");

        // Step 3: the saved passed flag can only forbid. It does not give permission:
        // the comparisons with the trusted thresholds still follow below.
        if (!gateEvidence.HeldOutGatePassed)
            return new GateRefusal(
                "Request routing deferred for second pass because the snapshot itself records that its held-out evaluation gate did not pass.",
                "request_routing_gate_not_passed_in_snapshot");

        // Step 4: comparisons with the TRUSTED thresholds of this file, not with the snapshot ones.
        if (gateEvidence.RouteAccuracy < MinimumHeldOutRouteAccuracy)
            return new GateRefusal(
                "Request routing deferred for second pass because the held-out route accuracy is below the active policy threshold.",
                "request_routing_gate_route_accuracy_below_gate");
        if (gateEvidence.WrongAnnotationRate < MinimumWrongAnnotationRate)
            return new GateRefusal(
                "Request routing deferred for second pass because the wrong-annotation rate is below the active policy threshold.",
                "request_routing_gate_wrong_annotation_rate_below_gate");
        if (gateEvidence.AverageConfidence < MinimumAverageConfidence)
            return new GateRefusal(
                "Request routing deferred for second pass because the average confidence is below the active policy threshold.",
                "request_routing_gate_average_confidence_below_gate");

        // All four steps are passed: the gate is opened by the check itself.
        return null;
    }

    private static ProjectWikiRequestRoutingGateEvidence MissingEvaluationGate()
        => new(
            "missing-held-out-evaluation-gate",
            0,
            0,
            0,
            0,
            0,
            false,
            false,
            false,
            MinimumHeldOutRouteAccuracy,
            MinimumWrongAnnotationRate,
            MinimumAverageConfidence,
            MinimumTopTwoMargin,
            MinimumSelectionConfidence,
            ["request_routing_snapshot_missing_eval_gate"]);

    /// <summary>
    /// Finds the coordinate of a lesson by its label and sends an unfamiliar label to the negative
    /// class.
    ///
    /// What was wrong here. An unfamiliar label went to `Labels.Length - 1`, that is, to
    /// the LAST coordinate of the list. This gave the right answer only while the negative class
    /// stood last in the list. After the two training classes were appended, the last coordinate
    /// belongs to the cross-stack business flow graph, so a lesson with an unfamiliar label would train
    /// exactly that one, and precisely this, not the extension itself, was the dangerous part of the transfer.
    ///
    /// What it became. The coordinate of the negative class is taken by its NAME, computed
    /// once when the type is loaded. For all fifteen former labels the answer is verbatim the same as
    /// before: their positions did not move.
    /// </summary>
    private static int LabelIndex(ProjectWikiRequestRouteKind routeKind)
    {
        var index = Array.IndexOf(Labels, routeKind);
        // A familiar label answers with its position, an unfamiliar one with the explicitly found negative
        // class and not with the last coordinate of the list.
        return index < 0 ? NotProjectWikiIndex : index;
    }

    /// <summary>
    /// Chooses the highest MEASURED route score and honestly tells
    /// the caller when there are no measured scores at all.
    ///
    /// Why the former contract "there is always a best one" is wrong for an unmeasured
    /// score. The former helper started with index zero and displaced it
    /// only by the condition "strictly greater than the current best". For "not a number"
    /// any comparison is false, so a not-a-number score at index zero was displaced
    /// by nothing and was returned as the best: the model chose precisely the route
    /// whose score it does not have.
    ///
    /// Why the choice itself must be protected and not only the margin door. Further on this
    /// trouble was caught by nothing. The margin between the two best is computed by sorting
    /// in descending order, and in that comparer "not a number" goes to the end, so with
    /// three or more routes the top two are finite and the margin door passes
    /// LEGITIMATELY. The check "all scores are zero" is silent too: "not a number" is not
    /// a zero. As a result the route was chosen, and the confidence assembled from
    /// a not-a-number score passed the selection threshold door as well.
    ///
    /// What changed in behaviour. Unmeasured scores take no part in the choice.
    /// For a set in which all scores are measured the answer is verbatim the same as
    /// before: the same traversal order and the same strict comparison, so with
    /// equal scores the earlier route still wins.
    /// </summary>
    private static bool TryMaxMeasuredIndex(double[] values, out int best)
    {
        // Until a measured score is met there is no best one: a negative
        // index means exactly "nothing has been chosen yet".
        best = -1;
        for (var index = 0; index < values.Length; index++)
        {
            // An unmeasured score can neither win nor lose: in
            // comparisons it is silent, so it is simply not part of the choice.
            if (!ProjectWikiMeasuredNumberRule.IsMeasured(values[index]))
                continue;

            // The first measured score met becomes the best; after that comes
            // the former strict comparison, which keeps the former tie-break in
            // favour of the earlier route.
            if (best < 0 || values[index] > values[best])
                best = index;
        }

        // The answer "yes" means that the chosen index points to a measured
        // score; the answer "no" means that there was nothing to choose from.
        return best >= 0;
    }

    private static double ComputeTopTwoMargin(double[] scores)
    {
        if (scores.Length == 0)
            return 0;

        var ordered = scores.OrderByDescending(score => score).Take(2).ToArray();
        return ordered.Length < 2 ? Math.Max(0, ordered[0]) : Math.Max(0, ordered[0] - ordered[1]);
    }

    private static double CalibratedConfidence(double[] scores, int predicted, double topTwoMargin)
    {
        // A confidence assembled from an unmeasured term is rejected before
        // any comparison with a threshold, both before the margin threshold here and before the selection
        // threshold at the caller. Zero means "there is no confidence" and is reliably below
        // any selection threshold, so this assembly cannot return
        // an unmeasured number to any future caller. The honest boundary:
        // today it is impossible to go through this branch (both the margin and the score of the chosen
        // route are checked at the caller above); this is a protection of the contract, not
        // a proven repair.
        if (ProjectWikiMeasuredNumberRule.AnyNotMeasured(topTwoMargin, scores[predicted]))
            return 0.0;

        // The former comparison with the former threshold and the former formula, without
        // changes.
        if (topTwoMargin < MinimumTopTwoMargin)
            return LowConfidenceFromMargin(topTwoMargin);

        var marginConfidence = 1.0 / (1.0 + Math.Exp(-4.0 * topTwoMargin));
        var scoreConfidence = 1.0 / (1.0 + Math.Exp(-Math.Max(0, scores[predicted])));
        return Math.Clamp(0.70 + marginConfidence * 0.20 + scoreConfidence * 0.09, MinimumSelectionConfidence, 0.99);
    }

    private static double LowConfidenceFromMargin(double topTwoMargin)
    {
        // Even a REFUSAL must not carry an unmeasured confidence. This
        // helper is called from the public assembly of a deferred decision, where
        // the margin arrives as an argument, so an unmeasured number can reach
        // this place. For "not a number" both division and clamping to an interval again
        // give "not a number", and the deferred decision would go to the reader with
        // a confidence that cannot be compared with any threshold. Zero
        // means "there is no confidence". The observed margin itself is kept in the decision
        // as is: it is important for the reader to see exactly what arrived.
        if (!ProjectWikiMeasuredNumberRule.IsMeasured(topTwoMargin))
            return 0.0;

        // The former formula with the former thresholds, without changes.
        var normalized = Math.Max(0, topTwoMargin) / Math.Max(MinimumTopTwoMargin, NumericZero);
        return Math.Clamp(normalized * LowConfidenceCeiling, 0, LowConfidenceCeiling);
    }

    private static bool IsZero(double value)
        => Math.Abs(value) <= NumericZero;

    /// <summary>
    /// Builds the request features: one coordinate for each word and for each pair of adjacent
    /// words, with the value "how many times it occurred", scaled by the common normaliser.
    ///
    /// What was wrong here. The coordinate name of a single word was the word itself, and that of
    /// a pair was a concatenation of two words through an underscore. Therefore the word `load_customer` and the
    /// pair `load`+`customer` gave one and the same name `load_customer`, landed at one address, and both
    /// branches below ADDED their frequencies into one weight. For training this means that two different
    /// signs of the request moved one and the same learned value and could never again be
    /// told apart.
    ///
    /// What it became. The new encoder gives each feature kind its own namespace and
    /// adds the word length: `u:13:load_customer` versus `b:4:load:8:customer`. The length is needed
    /// not for beauty but to close the last gap: without it the pair `a`+`b:c` and the pair `a:b`+`c`
    /// would again merge into one name `b:a:b:c`. With the length, parsing is unambiguous.
    ///
    /// What was deliberately NOT changed: word extraction, lowercasing, the characters allowed
    /// inside a word, character-by-character comparison of names, the counting of frequencies itself, the order
    /// of both loops and the normaliser formula. The only change is what a coordinate is called.
    ///
    /// About the normaliser value. After the addresses are separated, the number of different coordinates in
    /// a request with a collision becomes greater, so the common normaliser of such
    /// a request changes. This is a consequence of removing the collision with the FORMER formula, not a new
    /// formula: previously two features shared one coordinate and entered the sum of squares once
    /// together, now each enters with its own.
    /// </summary>
    private static Dictionary<string, double> Featurize(string text, string featureKeyCodecVersion)
    {
        var tokens = RegexLikeWords(text).ToArray();
        var features = new Dictionary<string, double>(StringComparer.Ordinal);

        // The branch is chosen once per call, by the encoder of the model itself. The old branch below
        // builds exactly the same names that were built before this edit, in the same order, so
        // for any already saved state the set of coordinates, the order in which they are added,
        // the normaliser and the order in which the scores are summed stay as before to the last digit.
        var useNamespacedKeys = StringComparer.Ordinal.Equals(
            featureKeyCodecVersion,
            NamespacedLengthFeatureKeyCodecVersion);

        foreach (var token in tokens)
        {
            // The coordinate name of a single word: with a namespace and a length in the new
            // encoder, the word itself in the old one.
            var unigramKey = useNamespacedKeys ? UnigramFeatureKey(token) : token;
            features[unigramKey] = features.TryGetValue(unigramKey, out var value) ? value + 1.0 : 1.0;
        }

        for (var index = 0; index + 1 < tokens.Length; index++)
        {
            // The coordinate name of a pair of adjacent words: separate in the new encoder, concatenated
            // with an underscore in the old one. It is this concatenation that collided with the name of a word.
            var bigramKey = useNamespacedKeys
                ? BigramFeatureKey(tokens[index], tokens[index + 1])
                : $"{tokens[index]}_{tokens[index + 1]}";
            features[bigramKey] = features.TryGetValue(bigramKey, out var value) ? value + 1.0 : 1.0;
        }

        var normalizer = Math.Max(1.0, Math.Sqrt(features.Values.Sum(value => value * value)));
        foreach (var key in features.Keys.ToArray())
            features[key] /= normalizer;
        return features;
    }

    /// <summary>
    /// The coordinate name of a single word in the new encoder: `u:13:load_customer`.
    /// The prefix `u` separates the feature kind, the word length makes the parsing of the name unambiguous.
    /// </summary>
    private static string UnigramFeatureKey(string token)
        // The length is taken in the units in which the runtime itself measures a string and is printed with the
        // invariant culture: a coordinate name must be the same on any machine.
        => string.Concat("u:", token.Length.ToString(CultureInfo.InvariantCulture), ":", token);

    /// <summary>
    /// The coordinate name of a pair of adjacent words in the new encoder: `b:4:load:8:customer`.
    /// The prefix `b` separates the feature kind, and the two lengths do not let two different word pairs
    /// merge into one name.
    /// </summary>
    private static string BigramFeatureKey(string left, string right)
        // The length of each word is printed before the word itself, so the reader of the name always
        // knows where the left word ends and the right one begins, even if there is
        // a colon inside a word.
        => string.Concat(
            "b:",
            left.Length.ToString(CultureInfo.InvariantCulture),
            ":",
            left,
            ":",
            right.Length.ToString(CultureInfo.InvariantCulture),
            ":",
            right);

    private static IEnumerable<string> RegexLikeWords(string text)
    {
        var builder = new StringBuilder();
        foreach (var character in text)
        {
            if (char.IsLetterOrDigit(character) || character == '_' || character == '-')
            {
                builder.Append(char.ToLowerInvariant(character));
                continue;
            }

            if (builder.Length == 0)
                continue;

            yield return builder.ToString();
            builder.Clear();
        }

        if (builder.Length > 0)
            yield return builder.ToString();
    }

    private static Dictionary<string, double[]> CopyTokenWeights(Dictionary<string, double[]> tokenWeights)
        => tokenWeights.ToDictionary(item => item.Key, item => item.Value.ToArray(), StringComparer.Ordinal);

    // The former helper `NormalizeVector` is removed together with its only use.
    // It took a vector of any length and silently fitted it to the current number of labels: it dropped
    // the surplus and padded what was missing with zeros. While the number of labels did not change, the fitting
    // was an identity; after the list was extended it would have started carrying learned meaning into a foreign
    // coordinate for any state written in another order. Its place was taken by
    // `MigrateVectorToCurrentLabels`, for which the vector length is a checked condition and not
    // something to be fitted.
}

public sealed class ProjectWikiRequestRoutingUnit : ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>
{
    public const string UnitId = "project-wiki-request-routing-unit";
    public const string UnitRole = "project_wiki_request_routing_confidence_decision";
    public const string DomainTag = "project-wiki";

    private readonly ProjectWikiRequestRoutingTrainableModel? _model;

    public ProjectWikiRequestRoutingUnit(ProjectWikiRequestRoutingTrainableModel? model = null)
    {
        _model = model;
    }

    public Task<OperationResult<LogicalUnitResult<ProjectWikiRequestRoutingDecision>>> ExecuteAsync(
        LogicalUnitRequest<ProjectWikiRequestRoutingInput> request,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<LogicalUnitResult<ProjectWikiRequestRoutingDecision>>.Fail("Request routing cancelled.", "REQUEST_ROUTING_CANCELLED"));

        if (request is null)
            return Task.FromResult(OperationResult<LogicalUnitResult<ProjectWikiRequestRoutingDecision>>.Fail("Logical unit request is required.", "LOGICAL_UNIT_REQUEST_REQUIRED"));

        if (string.IsNullOrWhiteSpace(request.Input.Prompt))
            return Task.FromResult(OperationResult<LogicalUnitResult<ProjectWikiRequestRoutingDecision>>.Fail("Prompt is required.", "PROMPT_REQUIRED"));

        var model = request.Input.ModelSnapshot is null
            ? _model
            : ProjectWikiRequestRoutingTrainableModel.FromSnapshot(request.Input.ModelSnapshot);
        var decision = model is null
            ? ProjectWikiRequestRoutingTrainableModel.BuildLowConfidenceDecision(
                "Request routing deferred for second pass because no trained request-routing snapshot is loaded.",
                ProjectWikiRequestRoutingDecisionStatus.NoRoute,
                warnings: ["request_routing_snapshot_missing"])
            : model.Route(request.Input.Prompt);
        var evidenceIds = string.IsNullOrWhiteSpace(decision.GateEvidence?.EvaluationId)
            ? []
            : new[] { decision.GateEvidence.EvaluationId };
        var result = new LogicalUnitResult<ProjectWikiRequestRoutingDecision>(
            string.IsNullOrWhiteSpace(request.UnitId) ? UnitId : request.UnitId,
            UnitRole,
            DomainTag,
            decision,
            decision.Confidence,
            ["project_wiki_request_routing_gate"],
            [DomainTag, "request-routing"],
            evidenceIds,
            decision.Warnings);

        return Task.FromResult(OperationResult<LogicalUnitResult<ProjectWikiRequestRoutingDecision>>.Ok(result));
    }
}
