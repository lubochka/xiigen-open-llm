// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace DesignConversionDomain;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using System.Globalization;
using System.Text.RegularExpressions;

// Runtime scaffold only: these units preserve Slice 1 contracts and evidence flow.
// They do not contain learned weights, trained visual judgment, or deterministic shortcuts.
public sealed class DesignConversionRuntimeScaffoldCriticUnit : IDesignConversionCriticUnit
{
    public const string UnitId = "design_conversion_runtime_scaffold_critic";
    public const string Role = "critic_runtime_scaffold_input_evidence_only";
    public const string DomainTag = "DesignConversionDomain";
    public const string InputEvidenceOnlyWarning = "QA_DATA_IS_INPUT_EVIDENCE_NOT_HIDDEN_LEARNED_OUTPUT";

    // The mark "the scene geometry reached the critic": it is set only when the geometry rows
    // were really passed, so the evidence shows whether the critic judged with the geometry or without it.
    public const string SceneGeometrySuppliedEvidence = "DESIGN_CONVERSION_CRITIC_SCENE_GEOMETRY_SUPPLIED";

    // The mark "the geometry list was passed, but it is empty": separate from the previous one, so that an empty
    // list is not passed off as geometry that was seen.
    public const string SceneGeometrySuppliedWithoutRowsEvidence = "DESIGN_CONVERSION_CRITIC_SCENE_GEOMETRY_SUPPLIED_WITHOUT_ROWS";

    // The start of the reference with the row count: how many rows are fit out of how many passed.
    public const string SceneGeometryRowCountEvidencePrefix = "scene-geometry-usable-rows:";

    // The start of the SEPARATE reference with the pixel row: the role, the rectangle in the pixels of the actual
    // candidate, the layer and the viewport identity.
    //
    // Why a separate reference and not an addition to the former one. The former evidence line of a fit
    // row, "the element identity and exactly four canvas fractions", has already been accepted and is pinned verbatim
    // by accepted cases. Therefore it stays BYTE FOR BYTE as before, while the pixels, the role, the layer and
    // the viewport travel in their own reference with its own start. The viewport identity is mandatory here: without
    // it a future step with several resolutions would turn out to be closed.
    public const string SceneGeometryElementEvidencePrefix = "scene-geometry-element:";

    // The main honest warning of the edit: the critic now SEES the geometry, but this did not make it
    // trained. By measurement it stays an honest untrained scaffold, and the edit adds
    // only the path by which the scene reaches it.
    public const string SceneGeometrySeenButStillScaffoldWarning = "SCENE_GEOMETRY_SEEN_BUT_CRITIC_IS_STILL_UNTRAINED_SCAFFOLD";

    // The warning about unfit rows: such a row is NAMED and not condemned silently.
    public const string SceneGeometryUnusableRowWarning = "SCENE_GEOMETRY_ROW_UNUSABLE_NOT_JUDGED";

    // The warning "rows were passed, but there are no fit ones among them".
    public const string SceneGeometryNoUsableRowWarning = "SCENE_GEOMETRY_SUPPLIED_BUT_NO_USABLE_ROW";

    // The warning "the list was passed empty, there was nothing to see".
    public const string SceneGeometrySuppliedWithoutRowsWarning = "SCENE_GEOMETRY_SUPPLIED_WITHOUT_ROWS_NOTHING_SEEN";

    // The single geometric memory of the critic or its absence.
    //
    // The argument is optional, so every former call `new DesignConversionRuntimeScaffoldCriticUnit()`
    // compiles and behaves exactly as before: without a memory this unit adds not a single
    // reference and not a single warning.
    private readonly DesignConversionGeometryCriticMemory? _geometryCriticMemory;

    // The former construction of the unit without a memory: it stays the default value.
    public DesignConversionRuntimeScaffoldCriticUnit()
        : this(null)
    {
    }

    // Construction of the unit with the geometric memory connected: the same unit, the same verdict,
    // plus the memory answer in the evidence.
    public DesignConversionRuntimeScaffoldCriticUnit(
        DesignConversionGeometryCriticMemory? geometryCriticMemory)
    {
        _geometryCriticMemory = geometryCriticMemory;
    }

    // The same unit with the memory connected: the machine snapshot rebuilds the critic without starting a second
    // memory, so the owner of the geometric memory at work stays a single one.
    public DesignConversionRuntimeScaffoldCriticUnit WithGeometryCriticMemory(
        DesignConversionGeometryCriticMemory geometryCriticMemory)
        => new(geometryCriticMemory);

    public Task<OperationResult<LogicalUnitResult<DesignConversionCriticUnitOutput>>> ExecuteAsync(
        LogicalUnitRequest<DesignConversionCriticUnitInput> request,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<LogicalUnitResult<DesignConversionCriticUnitOutput>>.Fail(
                "DesignConversion critic scaffold cancelled.",
                "CANCELLED"));

        if (request is null || request.Input is null)
            return Task.FromResult(OperationResult<LogicalUnitResult<DesignConversionCriticUnitOutput>>.Fail(
                "DesignConversion critic input is required.",
                "CRITIC_INPUT_REQUIRED"));

        var input = request.Input;

        // A separate geometric consumer of the input. It stands NEXT TO the summary of the quality check
        // results and not in its place: the score and the "passed or failed" decision are still given by
        // the summary, while the geometry adds only evidence and honest warnings.
        var sceneGeometry = ReadSceneGeometry(input);

        // The query to the single geometric memory. It stands NEXT TO the summary of the check results
        // and not in its place: the score, the "passed or failed" decision and the list of defects are still
        // given only by the summary, while the memory adds its answer to the evidence and the warnings.
        var geometryMemory = AskGeometryCriticMemory(input);
        var verdict = BuildVerdictFromInputEvidence(input, sceneGeometry, geometryMemory);
        var qaEvidenceRefs = BuildQaEvidenceRefs(input);

        var output = new DesignConversionCriticUnitOutput(
            OutputId: $"{UnitId}:{request.RunId}",
            Verdict: verdict,
            QaEvidenceRefs: qaEvidenceRefs,
            AiTeacherEvidenceRefs: input.AiTeacherEvidenceRefs.ToArray(),
            DeterministicLogicClaimedAsLearning: false);

        var result = new LogicalUnitResult<DesignConversionCriticUnitOutput>(
            UnitId: UnitId,
            UnitRole: Role,
            DomainTag: DomainTag,
            Output: output,
            Confidence: verdict.Score,
            PredicateIds: ["design_conversion_critic_scaffold"],
            DomainTags: [DomainTag],
            EvidenceIds: qaEvidenceRefs
                .Concat(input.AiTeacherEvidenceRefs)
                // The geometry references go right here: when there is no geometry, the set is empty and the contents
                // of the evidence stay as before row for row.
                .Concat(sceneGeometry.EvidenceRefs)
                // The memory answer goes next by the same rule: without a memory the set is empty.
                .Concat(geometryMemory.EvidenceRefs)
                .Append("DESIGN_CONVERSION_CRITIC_RUNTIME_SCAFFOLD")
                .Append("DETERMINISTIC_LOGIC_CLAIMED_AS_LEARNING_FALSE")
                .Distinct(StringComparer.Ordinal)
                .ToArray(),
            // The scaffold warnings stay first and unchanged; the geometry warnings
            // are appended after them and only when the geometry was passed.
            Warnings: new[]
                {
                    "RUNTIME_SCAFFOLD_NOT_LEARNED_CRITIC",
                    InputEvidenceOnlyWarning
                }
                .Concat(sceneGeometry.Warnings)
                // The memory warnings are appended last and only when the memory was asked.
                .Concat(geometryMemory.Warnings)
                .ToArray());

        return Task.FromResult(OperationResult<LogicalUnitResult<DesignConversionCriticUnitOutput>>.Ok(result));
    }

    // The former rule as a FUNCTION OF THE INPUT, not a copy of the new code.
    //
    // Before the edit the contents of the critic's evidence were assembled only from the quality check results and
    // the evidence references, and it did not see the geometry in any form. Therefore this function
    // depends on the first argument (another set of references gives another answer) and does NOT depend on the second:
    // with respect to the geometry the former behaviour was constant, and this is precisely the measured defect and not
    // an invented input. The acceptance cases rest on both of these sides.
    public static IReadOnlyList<string> PriorEvidenceRefsWithoutGeometry(
        IReadOnlyList<string> qaEvidenceRefs,
        IReadOnlyList<DesignConversionRelativeGeometry>? sceneGeometry)
        => (qaEvidenceRefs ?? []).ToArray();

    private static VisualVerdict BuildVerdictFromInputEvidence(
        DesignConversionCriticUnitInput input,
        SceneGeometryReading sceneGeometry,
        GeometryCriticMemoryReading geometryMemory)
    {
        var verdicts = input.QaResults
            .Select(result => result.Verdict)
            .Concat(input.ComparisonArtifacts.Select(artifact => artifact.Verdict))
            .ToArray();

        if (verdicts.Length == 0)
        {
            return new VisualVerdict(
                VerdictId: $"{input.Request.RequestId}:critic:no-render-qa-input",
                Score: 0.0,
                Defects: [],
                // The geometry gets into the evidence of the verdict on this path as well: if no check
                // results were passed, the verdict still shows whether the critic saw the scene or not.
                EvidenceRefs: BuildQaEvidenceRefs(input)
                    .Concat(sceneGeometry.EvidenceRefs)
                    // The memory answer is visible on this path as well: the verdict always shows whether it was asked
                    // or not, even when no quality check results were passed at all.
                    .Concat(geometryMemory.EvidenceRefs)
                    .Append("NO_RENDER_QA_INPUT_SUPPLIED")
                    .ToArray(),
                Passed: false);
        }

        // The score and the decision are still only the summary of the quality check results. Neither the geometry nor
        // the answer of its memory affects these two values, so the measured numbers of past packets
        // do not shift.
        var score = verdicts.Min(verdict => verdict.Score);
        var passed = verdicts.All(verdict => verdict.Passed);
        var defects = verdicts.SelectMany(verdict => verdict.Defects).ToArray();
        var evidenceRefs = verdicts
            .SelectMany(verdict => verdict.EvidenceRefs)
            .Concat(BuildQaEvidenceRefs(input))
            .Concat(sceneGeometry.EvidenceRefs)
            // The memory answer is visible in the evidence of the verdict but not in its numbers.
            .Concat(geometryMemory.EvidenceRefs)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return new VisualVerdict(
            VerdictId: $"{input.Request.RequestId}:critic:input-evidence-aggregate",
            Score: score,
            Defects: defects,
            EvidenceRefs: evidenceRefs,
            Passed: passed);
    }

    // Reading the scene geometry: turns the relative rectangles into evidence references
    // and warnings. It decides nothing and scores nothing.
    private static SceneGeometryReading ReadSceneGeometry(DesignConversionCriticUnitInput input)
    {
        var geometry = input.SceneGeometry;

        // There is no geometry at all: we add not a single reference and not a single warning, so
        // a historical packet without geometry gives exactly the former answer.
        if (geometry is null)
            return new SceneGeometryReading(false, [], []);

        // The list was passed but is empty: this is NOT geometry that was seen, and it is named separately.
        if (geometry.Count == 0)
            return new SceneGeometryReading(
                true,
                [SceneGeometrySuppliedWithoutRowsEvidence],
                [SceneGeometrySuppliedWithoutRowsWarning]);

        var evidenceRefs = new List<string>();
        var unusableCount = 0;
        for (var index = 0; index < geometry.Count; index++)
        {
            var row = geometry[index];

            // An unfit row is NAMED with the reason and the place and not judged silently.
            var unusableReason = UnusableGeometryReason(row);
            if (unusableReason is not null)
            {
                unusableCount++;
                evidenceRefs.Add(
                    $"scene-geometry-unusable:{index.ToString(CultureInfo.InvariantCulture)}:{unusableReason}");
                continue;
            }

            // A fit row is visible in the evidence by the element identity and the four fractions.
            // This line stays byte for byte the same as it was accepted: neither pixels, nor the role,
            // nor the layer, nor the viewport is appended to it.
            evidenceRefs.Add(
                $"scene-geometry:{row.ElementId}=" +
                $"{FormatRelative(row.RelativeLeft)},{FormatRelative(row.RelativeTop)}," +
                $"{FormatRelative(row.RelativeWidth)},{FormatRelative(row.RelativeHeight)}");

            // The pixel row with the role, the layer and the viewport is visible by ITS OWN reference and only when it
            // was really passed. For a historical row without it the set of references is as before.
            if (row.Element is not null)
                evidenceRefs.Add(FormatSceneGeometryElement(row.Element));
        }

        // The count of fit and passed rows: it shows how much geometry reached the critic.
        var usableCount = geometry.Count - unusableCount;
        evidenceRefs.Add(
            $"{SceneGeometryRowCountEvidencePrefix}{usableCount.ToString(CultureInfo.InvariantCulture)}/{geometry.Count.ToString(CultureInfo.InvariantCulture)}");
        evidenceRefs.Add(SceneGeometrySuppliedEvidence);

        // The warnings: first the main one, that the geometry is visible but the critic is still a scaffold.
        var warnings = new List<string> { SceneGeometrySeenButStillScaffoldWarning };
        if (unusableCount > 0)
            warnings.Add(SceneGeometryUnusableRowWarning);
        if (usableCount == 0)
            warnings.Add(SceneGeometryNoUsableRowWarning);

        return new SceneGeometryReading(true, evidenceRefs, warnings);
    }

    // The reason why a row is unfit, or a null reference when the row is fit.
    private static string? UnusableGeometryReason(DesignConversionRelativeGeometry? row)
    {
        // A missing row: there turned out to be a null reference in the list.
        if (row is null)
            return "missing-row";

        // Without an element identity there is nothing to attribute the rectangle to.
        if (string.IsNullOrWhiteSpace(row.ElementId))
            return "empty-element-id";

        // Not-a-number and infinity are not canvas fractions but the absence of a measurement.
        if (!double.IsFinite(row.RelativeLeft) ||
            !double.IsFinite(row.RelativeTop) ||
            !double.IsFinite(row.RelativeWidth) ||
            !double.IsFinite(row.RelativeHeight))
            return "non-finite-number";

        // A zero or negative side means a rectangle without an area.
        if (row.RelativeWidth <= 0.0 || row.RelativeHeight <= 0.0)
            return "non-positive-size";

        return null;
    }

    // The notation of a fraction in an evidence reference: one and the same form on any machine and in any country.
    private static string FormatRelative(double value)
        => value.ToString("0.######", CultureInfo.InvariantCulture);

    // The notation of a pixel row of the scene in its own reference: the role, four pixel values, the layer and the viewport.
    private static string FormatSceneGeometryElement(DesignConversionSceneElementGeometry element)
        => $"{SceneGeometryElementEvidencePrefix}{element.ElementId}=" +
           $"{element.Role.ToString().ToLowerInvariant()}," +
           $"{FormatRelative(element.PixelLeft)},{FormatRelative(element.PixelTop)}," +
           $"{FormatRelative(element.PixelWidth)},{FormatRelative(element.PixelHeight)}," +
           $"layer{element.Layer.ToString(CultureInfo.InvariantCulture)}" +
           $"@{element.ViewportId}";

    // The query to the single geometric memory of the critic.
    //
    // What architecture level this is. A nearest-neighbour memory (KNN: K-Nearest Neighbours,
    // the nearest-neighbour method) is NOT an architecture pattern of the project and is not called
    // one here. It is permissible exactly as an internal detail of this logical unit of the critic,
    // which is itself the permitted level. It does not become a trained vision model, and
    // restoring its state from a checkpoint is not claimed by this piece of work.
    //
    // What it does NOT do. It takes no part in the score, in the "passed or failed" decision or in the list
    // of defects: its answer is visible only in the evidence and the warnings.
    private GeometryCriticMemoryReading AskGeometryCriticMemory(DesignConversionCriticUnitInput input)
    {
        // There is no memory: not a single reference and not a single warning, so the former answer of the unit
        // stays as before row for row, including the construction `new DesignConversionRuntimeScaffoldCriticUnit()`.
        if (_geometryCriticMemory is null)
            return GeometryCriticMemoryReading.NotAsked;

        // The pixel rows of the scene with the role and the layer: only they are fit for a query to the memory.
        var sceneElements = (input.SceneGeometry ?? [])
            .Where(row => row?.Element is not null)
            .Select(row => row!.Element!)
            .ToArray();

        // There are no pixel rows: we do not ask the memory at all and claim nothing about it.
        if (sceneElements.Length == 0)
            return GeometryCriticMemoryReading.NotAsked;

        // The memory is asked with THE SAME feature encoder with which it was taught.
        var reading = _geometryCriticMemory.Ask(sceneElements);

        // The query was rejected: the reason is NAMED by a refusal code and not silently swallowed.
        //
        // Why the honest mark goes BOTH into the references AND into the warnings. The warnings of the unit
        // are not carried over into the flow result: this is the accepted former contract, and this piece of work has
        // no right to change it. Therefore the same honest mark is put as an evidence reference: only this way
        // is the boundary visible at the ordinary output of the service and not only inside the unit.
        if (!reading.IsSuccess)
            return new GeometryCriticMemoryReading(
                [
                    $"{DesignConversionGeometryCriticMemory.UnreadableRowsEvidencePrefix}{reading.ErrorCode}",
                    DesignConversionGeometryCriticMemory.RowsUnusableWarning
                ],
                [DesignConversionGeometryCriticMemory.RowsUnusableWarning]);

        // The memory answer that was read: the answer itself, the feature text, the matched lesson and the count of lessons.
        var answer = reading.Value!;

        // The common references: the answer, the feature text by which the memory answered, and the number of learned lessons.
        var evidenceRefs = new List<string>
        {
            $"{DesignConversionGeometryCriticMemory.AnswerEvidencePrefix}{answer.Answer.ToString().ToLowerInvariant()}",
            $"{DesignConversionGeometryCriticMemory.FeatureEvidencePrefix}{answer.FeatureText}",
            $"{DesignConversionGeometryCriticMemory.LessonCountEvidencePrefix}{answer.LessonCount.ToString(CultureInfo.InvariantCulture)}"
        };

        // There is no learned match: the answer is an honest "I do not know", and it is named exactly so.
        // The same honest mark also goes as a reference so that it is visible at the output of the service.
        if (answer.Answer == DesignConversionGeometryCriticAnswer.Unknown)
        {
            evidenceRefs.Add(DesignConversionGeometryCriticMemory.UnknownAnswerEvidence);
            evidenceRefs.Add(DesignConversionGeometryCriticMemory.UnknownAnswerWarning);
            return new GeometryCriticMemoryReading(
                evidenceRefs,
                [DesignConversionGeometryCriticMemory.UnknownAnswerWarning]);
        }

        // There is a match: both the fact of the answer and the lesson that gave it are named.
        evidenceRefs.Add(DesignConversionGeometryCriticMemory.AnsweredEvidence);
        evidenceRefs.Add(
            $"{DesignConversionGeometryCriticMemory.MatchedLessonEvidencePrefix}{answer.MatchedLessonId}");

        // The main honest warning: there is an answer, there is no trained vision model. It also
        // goes as an evidence reference, because the warnings of the unit are not carried over
        // into the flow result, while this boundary must be visible where the service response is read.
        evidenceRefs.Add(
            DesignConversionGeometryCriticMemory.AnsweredButNotTrainedVisualModelWarning);
        return new GeometryCriticMemoryReading(
            evidenceRefs,
            [DesignConversionGeometryCriticMemory.AnsweredButNotTrainedVisualModelWarning]);
    }

    private static string[] BuildQaEvidenceRefs(DesignConversionCriticUnitInput input)
        => input.QaResults
            .Select(result => $"render-qa-result:{result.ResultId}")
            .Concat(input.ComparisonArtifacts.Select(artifact => $"qa-comparison-artifact:{artifact.ArtifactId}"))
            .Concat(input.ComparisonArtifacts.SelectMany(artifact => artifact.EvidenceRefs))
            .Concat(input.DeterministicEvidenceRefs
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => $"deterministic-input-evidence:{pair.Key}={pair.Value}"))
            .Append("DETERMINISTIC_QA_INPUT_EVIDENCE_ONLY")
            .Distinct(StringComparer.Ordinal)
            .ToArray();

    // The geometry that was read: whether it was passed, what of it got into the evidence and which
    // warnings it produced. There is no score and no decision here, and there cannot be.
    private sealed record SceneGeometryReading(
        bool Supplied,
        IReadOnlyList<string> EvidenceRefs,
        IReadOnlyList<string> Warnings);

    // The answer of the geometric memory that was read, in the form of references and warnings for the unit.
    // There is no score and no decision here, and there cannot be.
    private sealed record GeometryCriticMemoryReading(
        IReadOnlyList<string> EvidenceRefs,  // The references with the memory answer or with the refusal reason.
        IReadOnlyList<string> Warnings)      // The honest warnings about the memory answer.
    {
        // The memory was not asked: neither references nor warnings, the former answer of the unit does not change.
        public static GeometryCriticMemoryReading NotAsked { get; } = new([], []);
    }
}

public sealed record DesignConversionLearnedCorrectionPreference(
    string RuleId,
    double Weight,
    int ObservationCount,
    string FeatureKey,
    string Derivation);

// Runtime local improver: creates a traceable visible HTML/CSS candidate from visual defect signals.
// Stored learned weights live outside this unit; the learned wrapper may pass sanitized correction preferences.
public sealed class DesignConversionRuntimeScaffoldImproverUnit : IDesignConversionImproverUnit
{
    public const string UnitId = "design_conversion_runtime_scaffold_improver";
    public const string Role = "improver_runtime_scaffold_candidate_shell";
    public const string DomainTag = DesignConversionRuntimeScaffoldCriticUnit.DomainTag;
    public const string LearnedCorrectionChoiceAppliedEvidence = "DESIGN_CONVERSION_IMPROVER_LEARNED_CORRECTION_CHOICE_APPLIED";
    public const string LearnedCorrectionChoiceFallbackEvidence = "DESIGN_CONVERSION_IMPROVER_LEARNED_CORRECTION_NO_MATCH_FALLBACK";
    private const string LocalImproverClass = "dcm-local-improved";

    public Task<OperationResult<LogicalUnitResult<DesignConversionImproverUnitOutput>>> ExecuteAsync(
        LogicalUnitRequest<DesignConversionImproverUnitInput> request,
        CancellationToken cancellationToken = default)
        => ExecuteCoreAsync(request, [], cancellationToken);

    public Task<OperationResult<LogicalUnitResult<DesignConversionImproverUnitOutput>>> ExecuteWithLearnedCorrectionPreferencesAsync(
        LogicalUnitRequest<DesignConversionImproverUnitInput> request,
        IReadOnlyList<DesignConversionLearnedCorrectionPreference> learnedCorrectionPreferences,
        CancellationToken cancellationToken = default)
        => ExecuteCoreAsync(request, learnedCorrectionPreferences ?? [], cancellationToken);

    private Task<OperationResult<LogicalUnitResult<DesignConversionImproverUnitOutput>>> ExecuteCoreAsync(
        LogicalUnitRequest<DesignConversionImproverUnitInput> request,
        IReadOnlyList<DesignConversionLearnedCorrectionPreference> learnedCorrectionPreferences,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<LogicalUnitResult<DesignConversionImproverUnitOutput>>.Fail(
                "DesignConversion improver scaffold cancelled.",
                "CANCELLED"));

        if (request is null || request.Input is null)
            return Task.FromResult(OperationResult<LogicalUnitResult<DesignConversionImproverUnitOutput>>.Fail(
                "DesignConversion improver input is required.",
                "IMPROVER_INPUT_REQUIRED"));

        var input = request.Input;
        var localPlan = BuildLocalImprovementPlan(input.CriticVerdict.Defects, learnedCorrectionPreferences);
        var selectedRules = localPlan.SelectedRules;
        var learnedSelectionApplied = localPlan.LearnedSelectionApplied;
        var improvedHtml = selectedRules.Count == 0
            ? input.Candidate.Html
            : EnsureLocalImproverClass(input.Candidate.Html);
        var improvedCss = selectedRules.Count == 0
            ? input.Candidate.Css
            : AppendLocalImproverCss(input.Candidate.Css, selectedRules);
        var htmlChanged = !string.Equals(improvedHtml, input.Candidate.Html, StringComparison.Ordinal);
        var cssChanged = !string.Equals(improvedCss, input.Candidate.Css, StringComparison.Ordinal);
        var candidate = input.Candidate with
        {
            Html = improvedHtml,
            Css = improvedCss,
            ChangeReasons = input.Candidate.ChangeReasons
                .Append("Runtime scaffold carries critic verdict forward; no learned visual fix is claimed.")
                .Concat(selectedRules.Select(rule => learnedSelectionApplied
                    ? $"Local learned correction ranking selected {rule.RuleId}: {rule.Reason}."
                    : $"Local deterministic improver applied {rule.RuleId}: {rule.Reason}."))
                .Distinct(StringComparer.Ordinal)
                .ToArray(),
            EvidenceRefs = input.Candidate.EvidenceRefs
                .Concat(input.QaEvidenceRefs)
                .Concat(input.AiTeacherEvidenceRefs)
                .Append($"critic-verdict:{input.CriticVerdict.VerdictId}")
                .Concat(selectedRules.Select(rule => $"local-improver-rule:{rule.RuleId}"))
                .Concat(learnedSelectionApplied
                    ? selectedRules.Select(rule => $"learned-correction-choice:{rule.RuleId}")
                    : [])
                .Concat(input.CriticVerdict.Defects.Select(defect => $"visual-defect:{defect.DefectId}"))
                .Append(selectedRules.Count == 0
                    ? "DESIGN_CONVERSION_IMPROVER_NO_DEFECTS_NO_LOCAL_CHANGE"
                    : "DESIGN_CONVERSION_IMPROVER_LOCAL_NON_COPY")
                .Concat(learnedSelectionApplied
                    ? [LearnedCorrectionChoiceAppliedEvidence]
                    : localPlan.LearnedPreferencesSupplied ? [LearnedCorrectionChoiceFallbackEvidence] : [])
                .Append("DETERMINISTIC_LOGIC_CLAIMED_AS_LEARNING_FALSE")
                .Distinct(StringComparer.Ordinal)
                .ToArray(),
            Metadata = input.Candidate.Metadata
                .Concat(new Dictionary<string, string>
                {
                    ["runtime_scaffold_unit"] = UnitId,
                    ["learned_improvement_claimed"] = bool.FalseString,
                    ["qa_data_role"] = "input_evidence_only",
                    ["local_improver_behavior"] = selectedRules.Count == 0
                        ? "no_defects_no_candidate_change"
                        : learnedSelectionApplied
                            ? "learned_ranked_visible_html_css_candidate"
                            : "defect_driven_visible_html_css_candidate",
                    ["local_improver_signal_count"] = selectedRules.Count.ToString(CultureInfo.InvariantCulture),
                    ["local_improver_available_rule_ids"] = string.Join("|", localPlan.AvailableRules.Select(rule => rule.RuleId)),
                    ["local_improver_selected_rule_ids"] = string.Join("|", selectedRules.Select(rule => rule.RuleId)),
                    ["candidate_html_changed"] = htmlChanged.ToString(),
                    ["candidate_css_changed"] = cssChanged.ToString(),
                    ["learned_correction_choice_applied"] = learnedSelectionApplied.ToString(),
                    ["learned_correction_choice_source"] = learnedSelectionApplied
                        ? "local_checkpoint_sanitized_features"
                        : "none",
                    ["learned_correction_feature_key"] = localPlan.SelectedLearnedPreference?.FeatureKey ?? "none",
                    ["learned_correction_weight"] = localPlan.SelectedLearnedPreference?.Weight.ToString("0.######", CultureInfo.InvariantCulture) ?? "0",
                    ["learned_integration_status"] = learnedSelectionApplied
                        ? "bounded:learned_weights_ranked_local_correction_choice"
                        : "remaining:learned_weights_not_used_for_local_rule_choice"
                })
                .GroupBy(pair => pair.Key, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Last().Value, StringComparer.Ordinal)
        };

        var output = new DesignConversionImprovementOutput(
            OutputId: $"{UnitId}:{request.RunId}",
            CandidateId: candidate.CandidateId,
            Html: candidate.Html,
            Css: candidate.Css,
            Verdict: input.CriticVerdict,
            QaResults: [],
            EvidenceRefs: candidate.EvidenceRefs,
            Accepted: input.CriticVerdict.Passed);

        var unitOutput = new DesignConversionImproverUnitOutput(
            OutputId: output.OutputId,
            Candidate: candidate,
            Output: output,
            QaEvidenceRefs: input.QaEvidenceRefs.ToArray(),
            AiTeacherEvidenceRefs: input.AiTeacherEvidenceRefs.ToArray(),
            DeterministicLogicClaimedAsLearning: false);

        var result = new LogicalUnitResult<DesignConversionImproverUnitOutput>(
            UnitId: UnitId,
            UnitRole: Role,
            DomainTag: DomainTag,
            Output: unitOutput,
            Confidence: input.CriticVerdict.Score,
            PredicateIds: ["design_conversion_improver_scaffold"],
            DomainTags: [DomainTag],
            EvidenceIds: candidate.EvidenceRefs
                .Append("DESIGN_CONVERSION_IMPROVER_RUNTIME_SCAFFOLD")
                .Append(selectedRules.Count == 0
                    ? "DESIGN_CONVERSION_IMPROVER_NO_DEFECTS_NO_LOCAL_CHANGE"
                    : "DESIGN_CONVERSION_IMPROVER_LOCAL_NON_COPY")
                .Concat(learnedSelectionApplied
                    ? [LearnedCorrectionChoiceAppliedEvidence]
                    : localPlan.LearnedPreferencesSupplied ? [LearnedCorrectionChoiceFallbackEvidence] : [])
                .Append("DETERMINISTIC_LOGIC_CLAIMED_AS_LEARNING_FALSE")
                .Distinct(StringComparer.Ordinal)
                .ToArray(),
            Warnings:
            [
                "RUNTIME_SCAFFOLD_NOT_LEARNED_IMPROVER",
                DesignConversionRuntimeScaffoldCriticUnit.InputEvidenceOnlyWarning
            ]);

        return Task.FromResult(OperationResult<LogicalUnitResult<DesignConversionImproverUnitOutput>>.Ok(result));
    }

    public static IReadOnlyList<string> FindLocalCorrectionRuleIds(IReadOnlyList<VisualDefect> defects)
        => BuildLocalImprovementRules(defects)
            .Select(rule => rule.RuleId)
            .ToArray();

    public static string NormalizeCorrectionRuleId(string signal)
    {
        if (ContainsAny(signal, "contrast", "color", "foreground", "background"))
            return "contrast";
        if (ContainsAny(signal, "spacing", "gap", "padding", "margin", "crowded"))
            return "spacing";
        if (ContainsAny(signal, "overflow", "clip", "clipping", "wrap", "truncat"))
            return "overflow";
        if (ContainsAny(signal, "font", "text", "typography", "readability"))
            return "typography";

        var sanitized = SanitizeRuleToken(signal);
        return string.IsNullOrWhiteSpace(sanitized) ? "generic-visual-defect" : sanitized;
    }

    private static LocalImprovementPlan BuildLocalImprovementPlan(
        IReadOnlyList<VisualDefect> defects,
        IReadOnlyList<DesignConversionLearnedCorrectionPreference> learnedCorrectionPreferences)
    {
        var availableRules = BuildLocalImprovementRules(defects);
        if (availableRules.Length == 0)
        {
            return new LocalImprovementPlan(
                AvailableRules: [],
                SelectedRules: [],
                LearnedPreferencesSupplied: learnedCorrectionPreferences.Count > 0,
                LearnedSelectionApplied: false,
                SelectedLearnedPreference: null);
        }

        var bestPreferences = learnedCorrectionPreferences
            .Where(IsValidLearnedPreference)
            .GroupBy(preference => preference.RuleId, StringComparer.Ordinal)
            .Select(group => group
                .OrderByDescending(preference => preference.Weight)
                .ThenByDescending(preference => preference.ObservationCount)
                .ThenBy(preference => preference.FeatureKey, StringComparer.Ordinal)
                .First())
            .ToDictionary(preference => preference.RuleId, StringComparer.Ordinal);

        var ranked = availableRules
            .Select(rule => new
            {
                Rule = rule,
                Preference = bestPreferences.TryGetValue(rule.RuleId, out var preference)
                    ? preference
                    : null
            })
            .Where(item => item.Preference is not null && item.Preference.Weight > 0)
            .OrderByDescending(item => item.Preference!.Weight)
            .ThenByDescending(item => item.Preference!.ObservationCount)
            .ThenBy(item => item.Rule.RuleId, StringComparer.Ordinal)
            .ToArray();

        if (ranked.Length == 0)
        {
            return new LocalImprovementPlan(
                AvailableRules: availableRules,
                SelectedRules: availableRules,
                LearnedPreferencesSupplied: bestPreferences.Count > 0,
                LearnedSelectionApplied: false,
                SelectedLearnedPreference: null);
        }

        return new LocalImprovementPlan(
            AvailableRules: availableRules,
            SelectedRules: [ranked[0].Rule],
            LearnedPreferencesSupplied: true,
            LearnedSelectionApplied: true,
            SelectedLearnedPreference: ranked[0].Preference);
    }

    private static LocalImprovementRule[] BuildLocalImprovementRules(IReadOnlyList<VisualDefect> defects)
    {
        if (defects is null || defects.Count == 0)
            return [];

        var rules = new Dictionary<string, LocalImprovementRule>(StringComparer.Ordinal);
        foreach (var defect in defects)
        {
            var signal = $"{defect.Category} {defect.Severity} {defect.Description}";
            if (ContainsAny(signal, "contrast", "color", "foreground", "background"))
            {
                rules.TryAdd("contrast", new LocalImprovementRule(
                    "contrast",
                    "color:#111827;background-color:#ffffff;",
                    "raise text/background contrast from visual QA defect signal"));
            }

            if (ContainsAny(signal, "spacing", "gap", "padding", "margin", "crowded"))
            {
                rules.TryAdd("spacing", new LocalImprovementRule(
                    "spacing",
                    "gap:12px;padding:16px;",
                    "increase spacing and padding from visual QA defect signal"));
            }

            if (ContainsAny(signal, "overflow", "clip", "clipping", "wrap", "truncat"))
            {
                rules.TryAdd("overflow", new LocalImprovementRule(
                    "overflow",
                    "max-width:100%;overflow-wrap:anywhere;box-sizing:border-box;",
                    "reduce overflow and wrapping defects from visual QA signal"));
            }

            if (ContainsAny(signal, "font", "text", "typography", "readability"))
            {
                rules.TryAdd("typography", new LocalImprovementRule(
                    "typography",
                    "font-size:16px;line-height:1.5;",
                    "improve text readability from visual QA defect signal"));
            }
        }

        if (rules.Count == 0)
        {
            rules.TryAdd("generic-visual-defect", new LocalImprovementRule(
                "generic-visual-defect",
                "min-height:44px;",
                "make a bounded visible candidate change for an uncategorized visual defect"));
        }

        return rules.Values.OrderBy(rule => rule.RuleId, StringComparer.Ordinal).ToArray();
    }

    private static bool ContainsAny(string signal, params string[] tokens)
        => !string.IsNullOrWhiteSpace(signal) &&
           tokens.Any(token => signal.Contains(token, StringComparison.OrdinalIgnoreCase));

    private static bool IsValidLearnedPreference(DesignConversionLearnedCorrectionPreference preference)
        => preference is not null &&
           !string.IsNullOrWhiteSpace(preference.RuleId) &&
           double.IsFinite(preference.Weight) &&
           preference.ObservationCount > 0 &&
           !string.IsNullOrWhiteSpace(preference.FeatureKey);

    private static string SanitizeRuleToken(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var chars = value
            .Trim()
            .ToLowerInvariant()
            .Select(ch => char.IsAsciiLetterOrDigit(ch) ? ch : '_')
            .ToArray();
        return new string(chars).Trim('_');
    }

    private static string EnsureLocalImproverClass(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return $"<div class=\"{LocalImproverClass}\"></div>";

        if (html.Contains(LocalImproverClass, StringComparison.Ordinal))
            return html;

        const string classPattern = "(<[^>\\s]+[^>]*\\bclass\\s*=\\s*\")([^\"]*)(\")";
        if (Regex.IsMatch(html, classPattern, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100)))
        {
            return Regex.Replace(
                html,
                classPattern,
                match => $"{match.Groups[1].Value}{match.Groups[2].Value} {LocalImproverClass}{match.Groups[3].Value}",
                RegexOptions.IgnoreCase,
                TimeSpan.FromMilliseconds(100));
        }

        const string tagPattern = "(<[a-zA-Z][a-zA-Z0-9:-]*)(\\s|>)";
        return Regex.Replace(
            html,
            tagPattern,
            match => string.Equals(match.Groups[2].Value, ">", StringComparison.Ordinal)
                ? $"{match.Groups[1].Value} class=\"{LocalImproverClass}\">"
                : $"{match.Groups[1].Value} class=\"{LocalImproverClass}\"{match.Groups[2].Value}",
            RegexOptions.None,
            TimeSpan.FromMilliseconds(100));
    }

    private static string AppendLocalImproverCss(string css, IReadOnlyList<LocalImprovementRule> rules)
    {
        var currentCss = css ?? string.Empty;
        var declarations = string.Concat(rules.Select(rule => rule.CssDeclarations));
        return $"{currentCss}{Environment.NewLine}.{LocalImproverClass}{{{declarations}}}{Environment.NewLine}";
    }

    private sealed record LocalImprovementRule(string RuleId, string CssDeclarations, string Reason);

    private sealed record LocalImprovementPlan(
        IReadOnlyList<LocalImprovementRule> AvailableRules,
        IReadOnlyList<LocalImprovementRule> SelectedRules,
        bool LearnedPreferencesSupplied,
        bool LearnedSelectionApplied,
        DesignConversionLearnedCorrectionPreference? SelectedLearnedPreference);
}
