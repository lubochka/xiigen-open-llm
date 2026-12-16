// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace DesignConversionDomain;

using AgentInfrastructure;
using System.Globalization;
using System.Text.Json;

// The ONE owner of the geometric memory of the layout critic.
//
// Why this file exists. The critic judged the scene without a single rectangle at its input:
// the geometry did not reach it at all. A separate analysis showed the consequence directly: with a substituted
// input the critic gave one and the same answer on all scenes. This file gives the critic exactly what was
// missing: a scene row carrier with a role, a rectangle in the pixels of the actual candidate, a layer
// and a reference to the viewport, ONE feature encoder method and a nearest-neighbour memory
// (KNN: K-Nearest Neighbours, the nearest-neighbour method) that answers "Block" or
// "Pass" only by a learned match.
//
// What this file does NOT do and what it is NOT. It does not assess the quality of the layout, does not move
// the score, the "passed or failed" decision and the list of defects: they are still given only by the summary
// of the quality check results. It is not a trained vision model: without a learned match the answer
// here is an honest "I do not know" and not a guess. It is not able to restore itself from a
// checkpoint: the memory lives in the current process, and nothing else may be claimed about it.

// The role of a scene element. There are exactly two roles, because the learned lesson compares an overlay with a button:
// without telling these two roles apart there is nothing to compute the shift and layer feature from.
public enum DesignConversionSceneElementRole
{
    Button,   // The button: the element whose reachability is checked.
    Overlay   // The overlay: the element that can cover the button.
}

// The answer of the geometric memory. "I do not know" stands first and is the default value, so that
// an unfilled answer is never read as a confident "Pass".
public enum DesignConversionGeometryCriticAnswer
{
    Unknown,  // There is no learned match: the memory is honestly silent.
    Block,    // The overlay covers the button: passage should be blocked.
    Pass      // The overlay does not cover the button: passage may be allowed.
}

// The scene row carrier for the memory: the role, the rectangle in the PIXELS of the actual candidate, the layer and
// the reference to the viewport in which this rectangle was measured.
//
// Why pixels and not fractions of the canvas. Fractions lose exactly the shift by which the lesson differs:
// a shift of 10 in a canvas 1000 wide turns into 0.01, and the feature text becomes different. Therefore
// the canvas fractions stay in their place, in the evidence, while the memory computes in pixels.
public sealed record DesignConversionSceneElementGeometry(
    string ElementId,                            // The identity of the element in the candidate's scene.
    DesignConversionSceneElementRole Role,       // The element role: button or overlay.
    double PixelLeft,                            // The left edge in the pixels of the actual candidate.
    double PixelTop,                             // The top edge in the pixels of the actual candidate.
    double PixelWidth,                           // The width in the pixels of the actual candidate.
    double PixelHeight,                          // The height in the pixels of the actual candidate.
    int Layer,                                   // The depth layer: a greater layer lies above a smaller one.
    string ViewportId);                          // The reference to the viewport in which the row was measured.

// The memory answer that was read: the answer itself, the feature text by which the memory answered, the identity
// of the matched lesson and the number of learned lessons at the moment of the answer.
public sealed record DesignConversionGeometryCriticReading(
    DesignConversionGeometryCriticAnswer Answer, // The memory answer or an honest "I do not know".
    string FeatureText,                          // The feature text of the query, the same as for the lesson.
    string MatchedLessonId,                      // The identity of the matched lesson or an empty string.
    int LessonCount);                            // How many lessons the memory knew at that moment.

// The geometric memory of the critic: it learns from lessons and answers by the nearest neighbour
// (KNN: K-Nearest Neighbours, the nearest-neighbour method).
public sealed class DesignConversionGeometryCriticMemory
{
    // The identity of the memory for the evidence: it shows exactly which memory answered.
    public const string MemoryId = "design_conversion_geometry_critic_memory";

    // The start of the reference with the memory answer: by it the answer is visible in the evidence of the service response.
    public const string AnswerEvidencePrefix = "geometry-critic-answer:";

    // The start of the reference with the feature text: it shows by what exactly the memory answered.
    public const string FeatureEvidencePrefix = "geometry-critic-feature:";

    // The start of the reference with the identity of the matched lesson: it shows the source of the answer.
    public const string MatchedLessonEvidencePrefix = "geometry-critic-matched-lesson:";

    // The start of the reference with the number of learned lessons: it shows whether an empty memory answered or not.
    public const string LessonCountEvidencePrefix = "geometry-critic-lessons:";

    // The mark "the memory was asked and it answered by a learned lesson".
    public const string AnsweredEvidence = "DESIGN_CONVERSION_GEOMETRY_CRITIC_MEMORY_ANSWERED";

    // The mark "the memory was asked, but there is no learned match": an honest "I do not know".
    public const string UnknownAnswerEvidence =
        "DESIGN_CONVERSION_GEOMETRY_CRITIC_MEMORY_ANSWER_UNKNOWN_NO_LEARNED_MATCH";

    // The mark "the scene rows are not fit for a query to the memory" with the refusal reason after the colon.
    public const string UnreadableRowsEvidencePrefix =
        "geometry-critic-rows-unusable:";

    // The main honest warning: the memory answers, but it is not a trained vision
    // model, and restoration from a checkpoint is not claimed here.
    public const string AnsweredButNotTrainedVisualModelWarning =
        "GEOMETRY_CRITIC_MEMORY_ANSWERED_BUT_IS_NOT_A_TRAINED_VISUAL_MODEL";

    // The warning "asked, but there is no learned match": the answer is not passed off as knowledge.
    public const string UnknownAnswerWarning =
        "GEOMETRY_CRITIC_MEMORY_HAS_NO_LEARNED_MATCH_FOR_THIS_SCENE";

    // The warning "the scene rows are not fit, the memory was not asked": the refusal is named, not hidden.
    public const string RowsUnusableWarning =
        "GEOMETRY_CRITIC_MEMORY_SCENE_ROWS_UNUSABLE_MEMORY_NOT_ASKED";

    // Refusal code: the scene rows were not passed at all.
    public const string RowsRequiredCode = "GEOMETRY_CRITIC_MEMORY_ROWS_REQUIRED";

    // Refusal code: the rows do not contain exactly one button.
    public const string SingleButtonRowRequiredCode = "GEOMETRY_CRITIC_MEMORY_SINGLE_BUTTON_ROW_REQUIRED";

    // Refusal code: the rows do not contain exactly one overlay.
    public const string SingleOverlayRowRequiredCode = "GEOMETRY_CRITIC_MEMORY_SINGLE_OVERLAY_ROW_REQUIRED";

    // Refusal code: a coordinate or a side is not a number.
    public const string RowNotFiniteCode = "GEOMETRY_CRITIC_MEMORY_ROW_NOT_FINITE";

    // Refusal code: a side of the button is zero or negative, the size ratio is not computed.
    public const string ButtonSizeNotPositiveCode = "GEOMETRY_CRITIC_MEMORY_BUTTON_SIZE_NOT_POSITIVE";

    // Refusal code: the button and the overlay were measured in different viewports, they must not be compared.
    public const string ViewportMismatchCode = "GEOMETRY_CRITIC_MEMORY_ROW_VIEWPORT_MISMATCH";

    // Refusal code: the lesson has no identity.
    public const string LessonIdRequiredCode = "GEOMETRY_CRITIC_MEMORY_LESSON_ID_REQUIRED";

    // Refusal code: an attempt to give a lesson with the answer "I do not know", that is, without the lesson itself.
    public const string LessonAnswerRequiredCode = "GEOMETRY_CRITIC_MEMORY_LESSON_ANSWER_REQUIRED";

    // Refusal code: the same feature text has already been learned with another answer.
    public const string LessonConflictCode = "GEOMETRY_CRITIC_MEMORY_LESSON_CONFLICT";

    // The state lock: lessons may be read from a request thread while another thread is appending them.
    private readonly object _stateGate = new();

    // Learned lessons: feature text -> answer and lesson identity. This is the whole state of the memory.
    private readonly Dictionary<string, LearnedLesson> _lessonsByFeatureText = new(StringComparer.Ordinal);

    // How many lessons the memory knows now: this number shows whether an empty memory was asked or not.
    public int LessonCount
    {
        get
        {
            // Reading the number of lessons takes the same lock as writing, so the count does not tear.
            lock (_stateGate)
                return _lessonsByFeatureText.Count;
        }
    }

    // ONE feature encoder method for the whole project. Both the lesson and the query call exactly it, so
    // there is no second copy of the formula in the product and nowhere for them to diverge.
    //
    // What the formula computes: the shift of the overlay relative to the button, the side ratios and the layer difference.
    // This is exactly why moving the whole scene across the canvas does not change the feature text: the shift and the ratios
    // are taken between the two elements and not from the edge of the canvas.
    public OperationResult<string> BuildFeatureText(
        IReadOnlyList<DesignConversionSceneElementGeometry>? rows)
    {
        // An empty or missing list of rows is not a scene, and no feature is computed from it.
        if (rows is null || rows.Count == 0)
            return OperationResult<string>.Fail(
                "Geometry critic memory requires scene rows.",
                RowsRequiredCode);

        // There must be exactly one button: two buttons mean that there is nothing to compare with unambiguously.
        var buttons = rows.Where(row => row is not null && row.Role == DesignConversionSceneElementRole.Button).ToArray();
        if (buttons.Length != 1)
            return OperationResult<string>.Fail(
                "Geometry critic memory requires exactly one button row.",
                SingleButtonRowRequiredCode);

        // There must also be exactly one overlay, for the same reason.
        var overlays = rows.Where(row => row is not null && row.Role == DesignConversionSceneElementRole.Overlay).ToArray();
        if (overlays.Length != 1)
            return OperationResult<string>.Fail(
                "Geometry critic memory requires exactly one overlay row.",
                SingleOverlayRowRequiredCode);

        // From here on we work with two named rows: the button and the overlay.
        var button = buttons[0];
        var overlay = overlays[0];

        // Not-a-number and infinity are the absence of a measurement, not a coordinate.
        if (!IsFiniteRectangle(button) || !IsFiniteRectangle(overlay))
            return OperationResult<string>.Fail(
                "Geometry critic memory requires finite scene rectangles.",
                RowNotFiniteCode);

        // A zero or negative side of the button makes the size ratio impossible to compute.
        if (button.PixelWidth <= 0.0 || button.PixelHeight <= 0.0)
            return OperationResult<string>.Fail(
                "Geometry critic memory requires a positive button size.",
                ButtonSizeNotPositiveCode);

        // Different viewports mean different pixel grids: such rectangles are not comparable.
        if (!string.Equals(button.ViewportId, overlay.ViewportId, StringComparison.Ordinal))
            return OperationResult<string>.Fail(
                "Geometry critic memory requires both scene rows in the same viewport.",
                ViewportMismatchCode);

        // The horizontal shift of the overlay relative to the button.
        var dx = overlay.PixelLeft - button.PixelLeft;

        // The vertical shift of the overlay relative to the button.
        var dy = overlay.PixelTop - button.PixelTop;

        // The ratio of the overlay width to the button width.
        var wr = overlay.PixelWidth / button.PixelWidth;

        // The ratio of the overlay height to the button height.
        var hr = overlay.PixelHeight / button.PixelHeight;

        // The layer difference: a positive one means that the overlay lies above the button.
        var zd = overlay.Layer - button.Layer;

        // The feature text in an invariant notation: one and the same form on any machine and in any country.
        var featureText = string.Format(
            CultureInfo.InvariantCulture,
            "dx {0:0.####} dy {1:0.####} wr {2:0.####} hr {3:0.####} zd {4}",
            dx, dy, wr, hr, zd);

        // The finished feature text: it is what serves both as the lesson key and as the query key.
        return OperationResult<string>.Ok(featureText);
    }

    // A lesson: the same scene plus a human answer. The feature text is computed by THE SAME method as
    // for a query, so here it is impossible to teach by one thing and ask by another.
    public OperationResult<bool> Learn(
        string lessonId,
        IReadOnlyList<DesignConversionSceneElementGeometry>? rows,
        DesignConversionGeometryCriticAnswer answer)
    {
        // A lesson without an identity cannot be named in the evidence, so it is not accepted.
        if (string.IsNullOrWhiteSpace(lessonId))
            return OperationResult<bool>.Fail(
                "Geometry critic memory lesson id is required.",
                LessonIdRequiredCode);

        // A lesson with the answer "I do not know" teaches nothing and is taken for a setup error.
        if (answer == DesignConversionGeometryCriticAnswer.Unknown)
            return OperationResult<bool>.Fail(
                "Geometry critic memory lesson answer must be Block or Pass.",
                LessonAnswerRequiredCode);

        // The lesson feature is computed by the only encoder of the project.
        var featureText = BuildFeatureText(rows);
        if (!featureText.IsSuccess)
            return featureText.MapError<bool>();

        // Writing a lesson takes the state lock: two lessons at once do not corrupt the table.
        lock (_stateGate)
        {
            // The same feature with another answer is a contradiction in the lessons, not a silent replacement.
            if (_lessonsByFeatureText.TryGetValue(featureText.Value!, out var existing) &&
                existing.Answer != answer)
            {
                return OperationResult<bool>.Fail(
                    $"Geometry critic memory already learned feature '{featureText.Value}' with a different answer.",
                    LessonConflictCode);
            }

            // The lesson is remembered by the feature text: this is the trained state of the memory.
            _lessonsByFeatureText[featureText.Value!] = new LearnedLesson(lessonId, answer);
        }

        // The lesson is accepted.
        return OperationResult<bool>.Ok(true);
    }

    // A query to the memory: the scene feature is computed by the same encoder and the nearest neighbour is looked up.
    public OperationResult<DesignConversionGeometryCriticReading> Ask(
        IReadOnlyList<DesignConversionSceneElementGeometry>? rows)
    {
        // The query feature is computed by the same only encoder as the lesson feature.
        var featureText = BuildFeatureText(rows);
        if (!featureText.IsSuccess)
            return featureText.MapError<DesignConversionGeometryCriticReading>();

        // The nearest-neighbour lookup and the number of lessons are read under one lock, otherwise the count would diverge
        // from the answer.
        lock (_stateGate)
        {
            // The nearest neighbour among the learned lessons for this feature text.
            var nearest = FindNearestLesson(featureText.Value!);

            // There is no match: the answer is an honest "I do not know", and this is a separate value, not "Pass".
            if (nearest is null)
                return OperationResult<DesignConversionGeometryCriticReading>.Ok(
                    new DesignConversionGeometryCriticReading(
                        DesignConversionGeometryCriticAnswer.Unknown,
                        featureText.Value!,
                        string.Empty,
                        _lessonsByFeatureText.Count));

            // A match is found: the learned lesson answers, and it is named in the answer.
            return OperationResult<DesignConversionGeometryCriticReading>.Ok(
                new DesignConversionGeometryCriticReading(
                    nearest.Answer,
                    featureText.Value!,
                    nearest.LessonId,
                    _lessonsByFeatureText.Count));
        }
    }

    // The nearest neighbour (KNN: K-Nearest Neighbours, the nearest-neighbour method) with the number of neighbours
    // equal to one. The distance here is zero only when the feature text matches exactly, and any
    // other distance is considered infinite. Therefore a similar but not learned scene stays
    // without an answer, and the memory does not guess.
    //
    // Called only under the state lock.
    private LearnedLesson? FindNearestLesson(string featureText)
        => _lessonsByFeatureText.TryGetValue(featureText, out var lesson) ? lesson : null;

    // The check that the rectangle is really measured in numbers.
    private static bool IsFiniteRectangle(DesignConversionSceneElementGeometry row)
        => double.IsFinite(row.PixelLeft) &&
           double.IsFinite(row.PixelTop) &&
           double.IsFinite(row.PixelWidth) &&
           double.IsFinite(row.PixelHeight);

    // A learned lesson: the answer and the identity. A separate record is needed so that the memory answer
    // shows exactly which lesson gave it.
    private sealed record LearnedLesson(
        string LessonId,                              // The identity of the lesson for the evidence.
        DesignConversionGeometryCriticAnswer Answer); // The human answer of this lesson.
}

// Reading the scene FROM THE ACTUAL CANDIDATE and converting it to the carrier that is already able to travel
// to the critic. There is neither a score nor a decision here: only reading what the candidate reported about itself.
//
// Where the scene comes from and what is deliberately absent here. The rectangles are read from the design tree of the
// candidate itself, and it names the layer and the role itself. Neither a quality check defect, nor the expected label, nor
// the reference mockup is a source of geometry here: a defect shows the consequence and not the scene,
// and the reference does not show what the candidate actually drew.
public static class DesignConversionCandidateSceneGeometryReader
{
    // The name of the property with the list of elements in the candidate's design tree.
    public const string ElementsPropertyName = "elements";

    // The mark "the candidate's design tree was read, scene elements were found".
    public const string CandidateSceneGeometryReadEvidence =
        "DESIGN_CONVERSION_CANDIDATE_SCENE_GEOMETRY_READ_FROM_ACTUAL_CANDIDATE";

    // The mark "the candidate's design tree is not readable": the refusal is named, not swallowed.
    public const string CandidateSceneGeometryUnreadableEvidence =
        "DESIGN_CONVERSION_CANDIDATE_SCENE_GEOMETRY_PAYLOAD_UNREADABLE";

    // Refusal code: the content of the candidate's design tree is not parseable JSON
    // (JSON: JavaScript Object Notation, a text notation for data).
    public const string PayloadNotJsonCode = "DESIGN_CONVERSION_CANDIDATE_SCENE_GEOMETRY_PAYLOAD_NOT_JSON";

    // Refusal code: the viewport for measuring the scene was found neither in the check results nor in the request.
    public const string ViewportRequiredCode = "DESIGN_CONVERSION_CANDIDATE_SCENE_GEOMETRY_VIEWPORT_REQUIRED";

    // The choice of the viewport in which the candidate's scene was actually measured.
    //
    // The resolution of the ACTUAL screenshot of the first check result is taken: it is exactly in it that the candidate was
    // drawn. The expected screenshot is deliberately not used here: it is the label of the reference and not
    // the candidate. If there are no check results, the first requested resolution of the request is taken.
    public static OperationResult<RenderQaResolution> ResolveActualViewport(
        IReadOnlyList<RenderQaResultRecord>? qaResults,
        IReadOnlyList<RenderQaResolution>? requestedResolutions)
    {
        // The actual screenshot of the first check result is the most exact answer to the question "where was it measured".
        var actualResolution = qaResults?
            .FirstOrDefault(result => result?.Actual?.Resolution is not null)?
            .Actual.Resolution;
        if (actualResolution is not null)
            return OperationResult<RenderQaResolution>.Ok(actualResolution);

        // There are no check results: we take the first requested resolution of the request.
        var requested = requestedResolutions?.FirstOrDefault(resolution => resolution is not null);
        if (requested is not null)
            return OperationResult<RenderQaResolution>.Ok(requested);

        // Neither the one nor the other: there is nothing to name the viewport by, and this is a refusal, not an empty guess.
        return OperationResult<RenderQaResolution>.Fail(
            "DesignConversion candidate scene geometry requires an actual or requested viewport.",
            ViewportRequiredCode);
    }

    // Reading the scene elements from the design tree of the actual candidate.
    //
    // The absence of a scene is NOT a refusal: historical requests do not contain it, and for them the service response
    // must stay as before row for row. Only unparseable content is a refusal here.
    public static OperationResult<IReadOnlyList<DesignConversionSceneElementGeometry>> ReadSceneElements(
        DesignTreePayload? candidatePayload,
        RenderQaResolution viewport)
    {
        // There is no design tree or it is empty: there is no scene, and this is an honest "there is nothing to pass".
        if (candidatePayload is null || string.IsNullOrWhiteSpace(candidatePayload.Content))
            return OperationResult<IReadOnlyList<DesignConversionSceneElementGeometry>>.Ok([]);

        // Without a viewport a row cannot be tied to a pixel grid, so it is mandatory.
        if (viewport is null || string.IsNullOrWhiteSpace(viewport.ResolutionId))
            return OperationResult<IReadOnlyList<DesignConversionSceneElementGeometry>>.Fail(
                "DesignConversion candidate scene geometry requires a viewport.",
                ViewportRequiredCode);

        // Parsing the candidate's content: a failure is named by a refusal code and not by silence.
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(candidatePayload.Content);
        }
        catch (JsonException)
        {
            return OperationResult<IReadOnlyList<DesignConversionSceneElementGeometry>>.Fail(
                "DesignConversion candidate design tree payload content is not readable JSON.",
                PayloadNotJsonCode);
        }

        // The parsed content is released in any case.
        using (document)
        {
            // The list of elements is missing or is not an array: the candidate reported no scene about itself.
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty(ElementsPropertyName, out var elements) ||
                elements.ValueKind != JsonValueKind.Array)
            {
                return OperationResult<IReadOnlyList<DesignConversionSceneElementGeometry>>.Ok([]);
            }

            // The collected scene rows: only fully measured elements get into the list.
            var rows = new List<DesignConversionSceneElementGeometry>();
            foreach (var element in elements.EnumerateArray())
            {
                // The element is not an object: there is nothing to read the role and the rectangle from.
                if (element.ValueKind != JsonValueKind.Object)
                    continue;

                // The candidate names the element role itself; an unfamiliar role does not create a row.
                if (!TryReadRole(element, out var role))
                    continue;

                // The identity of the element: without it the row cannot be named in the evidence.
                if (!TryReadString(element, "id", out var elementId))
                    continue;

                // The four numbers of the rectangle in the pixels of the actual candidate.
                if (!TryReadNumber(element, "x", out var left) ||
                    !TryReadNumber(element, "y", out var top) ||
                    !TryReadNumber(element, "width", out var width) ||
                    !TryReadNumber(element, "height", out var height))
                {
                    continue;
                }

                // The depth layer: it is needed to tell an overlay on top from an overlay underneath.
                if (!TryReadInteger(element, "layer", out var layer))
                    continue;

                // The finished scene row: the role, the candidate's pixels, the layer and the reference to this viewport.
                rows.Add(new DesignConversionSceneElementGeometry(
                    ElementId: elementId,
                    Role: role,
                    PixelLeft: left,
                    PixelTop: top,
                    PixelWidth: width,
                    PixelHeight: height,
                    Layer: layer,
                    ViewportId: viewport.ResolutionId));
            }

            // The rows of the candidate's scene that were read.
            return OperationResult<IReadOnlyList<DesignConversionSceneElementGeometry>>.Ok(rows.ToArray());
        }
    }

    // Converting the scene rows to the carrier that is already able to reach the critic.
    //
    // The canvas fractions are computed here from the pixels and stay what they were, a record for
    // the evidence. The pixel row with the role and the layer travels WITH them as an optional last field,
    // so a historical packet without geometry stays byte for byte as before.
    public static OperationResult<IReadOnlyList<DesignConversionRelativeGeometry>> ToSceneGeometryRows(
        IReadOnlyList<DesignConversionSceneElementGeometry>? rows,
        RenderQaResolution viewport)
    {
        // There are no rows: the carrier is empty too, and there is nothing to pass to the critic.
        if (rows is null || rows.Count == 0)
            return OperationResult<IReadOnlyList<DesignConversionRelativeGeometry>>.Ok([]);

        // Without a viewport the canvas fractions cannot be computed.
        if (viewport is null || viewport.Width <= 0 || viewport.Height <= 0)
            return OperationResult<IReadOnlyList<DesignConversionRelativeGeometry>>.Fail(
                "DesignConversion candidate scene geometry requires a positive viewport size.",
                ViewportRequiredCode);

        // The canvas width and height as floating-point numbers: the pixels are divided by them.
        var canvasWidth = (double)viewport.Width;
        var canvasHeight = (double)viewport.Height;

        // Each scene row turns into a carrier row with the canvas fractions and the nested pixel row.
        var carrierRows = rows
            .Where(row => row is not null)
            .Select(row => new DesignConversionRelativeGeometry(
                ElementId: row.ElementId,
                RelativeLeft: row.PixelLeft / canvasWidth,
                RelativeTop: row.PixelTop / canvasHeight,
                RelativeWidth: row.PixelWidth / canvasWidth,
                RelativeHeight: row.PixelHeight / canvasHeight,
                Element: row))
            .ToArray();

        // The finished scene carrier for the flow input.
        return OperationResult<IReadOnlyList<DesignConversionRelativeGeometry>>.Ok(carrierRows);
    }

    // Reading the element role: the candidate names it with a word, and an unfamiliar word does not create a row.
    private static bool TryReadRole(
        JsonElement element,
        out DesignConversionSceneElementRole role)
    {
        // The default value: it is not used as long as the read has not succeeded.
        role = DesignConversionSceneElementRole.Button;

        // Without a role word there is nothing to tell a button from an overlay by.
        if (!TryReadString(element, "role", out var roleText))
            return false;

        // "button": the button whose reachability is checked.
        if (string.Equals(roleText, "button", StringComparison.OrdinalIgnoreCase))
        {
            role = DesignConversionSceneElementRole.Button;
            return true;
        }

        // "overlay": the overlay that can cover the button.
        if (string.Equals(roleText, "overlay", StringComparison.OrdinalIgnoreCase))
        {
            role = DesignConversionSceneElementRole.Overlay;
            return true;
        }

        // Any other role word is unknown to this memory, and it will not invent one.
        return false;
    }

    // Reading a non-empty string by the property name.
    private static bool TryReadString(JsonElement element, string propertyName, out string value)
    {
        // The default value: an empty string until a successful read.
        value = string.Empty;

        // There is no such property or it is not a string.
        if (!element.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        // The string that was read, without the surrounding whitespace.
        value = (property.GetString() ?? string.Empty).Trim();

        // An empty string cannot be an identity.
        return value.Length > 0;
    }

    // Reading a floating-point number by the property name.
    private static bool TryReadNumber(JsonElement element, string propertyName, out double value)
    {
        // The default value: zero until a successful read.
        value = 0.0;

        // There is no such property or it is not a number.
        if (!element.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.Number)
        {
            return false;
        }

        // The number is read and must be finite: infinity is not a measurement.
        return property.TryGetDouble(out value) && double.IsFinite(value);
    }

    // Reading the integer layer number by the property name.
    private static bool TryReadInteger(JsonElement element, string propertyName, out int value)
    {
        // The default value: zero until a successful read.
        value = 0;

        // There is no such property or it is not a number.
        if (!element.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.Number)
        {
            return false;
        }

        // The layer is read only as an integer: half a layer makes no sense.
        return property.TryGetInt32(out value);
    }
}
