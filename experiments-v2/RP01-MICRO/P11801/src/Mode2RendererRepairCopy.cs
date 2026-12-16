// Experiment one hundred and eighteen. A narrow mechanical copy of ONE product method of composing an answer
// with one factor. The product code does not change by a single byte; this is a proposed edit checked
// on a copy, as the card of the experiment directly requires.
//
// What is copied and from where. The source: 42.ProjectWikiDomain/TrainedRouteComposerUnit.cs.
//   RenderMode2Plan            : lines 38-62  (the composition of the answer of the generalized mode)
//   SerializeChosen            : lines 84-89  (how the learned body of the plan gets into the answer)
//   NormalizeOneLine           : lines 91-92  (bringing a text to one line)
// The fingerprint of the source file by the SHA-256 algorithm is saved in the raw evidence of the experiment.
//
// THE ONLY FACTOR of this copy is the field ReadLearnedPlanTextOnExactPromptMatch.
//   false: the copy must compose the answer BYTE FOR BYTE as the product method does. This is checked
//           by a separate control of the exactness of the copy: if at least one character diverges, the experiment must
//           show it because otherwise arm A stops being the product.
//   true : the proposed edit: if the request EXACTLY matches the request of a learned pair of the same
//           mode, the saved text of the plan of this pair is put into the body of the answer. For all other
//           requests the composition stays the former one. This is the bounded proposal of section P118.3
//           of the card: "for an exact normalized Prompt match of the same Mode use the saved
//           Chosen.PlanText as the body, keep the separate route/FlowRef metadata; for other
//           requests the former renderer".
//
// The similarity threshold, the order of the neighbours, the search itself of the nearest example, the classifier of the boundary of a request
// and the training are not affected by this copy: it receives AT THE INPUT exactly the neighbour that the product
// search chose and exactly the contract of the request that the product classifier gave.

namespace P11801Experiment;

using ProjectWikiDomain;

/// <summary>
/// A copy of the product composition of the answer of the generalized mode with one factor.
/// </summary>
public sealed class Mode2RendererRepairCopy
{
    /// <summary>
    /// The only factor. Switched off, the copy equals the product; switched on, it is the proposed edit.
    /// </summary>
    public bool ReadLearnedPlanTextOnExactPromptMatch { get; init; }

    /// <summary>
    /// A copy of the product RenderMode2Plan (TrainedRouteComposerUnit.cs, lines 38-62).
    /// The order of the lines, their text and the separator are taken verbatim.
    /// </summary>
    public string RenderMode2Plan(
        OrchestrationTrainingPair? nearest,
        HumanIntentContract contract,
        string prompt)
    {
        // A verbatim copy of lines 43-47 of the product: the title, the intent and the echo of the request.
        var lines = new List<string>();
        lines.Add("ORCHESTRATION_PLAN");
        lines.Add($"intent={contract.Kind}");
        lines.Add($"prompt={NormalizeOneLine(prompt)}");

        // A verbatim copy of lines 48-55 of the product: the scope of the flow, the scope of the phase and two requirements.
        if (contract.AllowedFlowScope.Count > 0)
            lines.Add($"flow_scope={string.Join(",", contract.AllowedFlowScope)}");
        if (contract.PhaseScope.Count > 0)
            lines.Add($"phase_scope={string.Join(",", contract.PhaseScope)}");
        if (contract.RequiresApprovalGate)
            lines.Add("approval_gate=required");
        if (contract.RequiresSaveState)
            lines.Add("save_state=required");

        // A verbatim copy of lines 57-58 of the product: the reference to the number of the sample lesson. Exactly this line
        // is the "template": it names the number of the pair but does not carry a single word of its plan.
        if (nearest is not null)
            lines.Add($"style_source={nearest.PairId}");

        // A verbatim copy of line 60 of the product: the name of the mode.
        lines.Add("mode=generalized_non_lookup");

        // THE ONLY SUBSTANTIVE DIFFERENCE OF THE COPY FROM THE PRODUCT.
        // At this place the product finishes the composition (line 61) and never puts the learned body of the plan
        // into the answer. The edit adds the body ONLY with an exact match of the request with the request
        // of a learned pair: then the saved text of the plan of this pair is read. The metadata of the route
        // (the line style_source and the name of the mode) stay at their places and above in the text, so
        // the former readers of the answer do not break.
        if (ReadLearnedPlanTextOnExactPromptMatch &&
            nearest is not null &&
            IsExactPromptMatch(prompt, nearest.Prompt))
        {
            lines.Add(SerializeChosen(nearest.Chosen));
        }

        // A verbatim copy of line 61 of the product: the lines are glued by the line feed of the environment.
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// An exact match of the requests after bringing them to one line and to lower case.
    /// This is NOT a measure of similarity and NOT a new threshold: the match is either exact or there is none.
    /// </summary>
    public static bool IsExactPromptMatch(string prompt, string lessonPrompt)
        => string.Equals(
            NormalizeOneLine(prompt).ToLowerInvariant(),
            NormalizeOneLine(lessonPrompt).ToLowerInvariant(),
            StringComparison.Ordinal);

    /// <summary>
    /// A copy of the product SerializeChosen (TrainedRouteComposerUnit.cs, lines 84-89).
    /// Exactly here the learned text of the plan gets into the body of the answer.
    /// </summary>
    public static string SerializeChosen(OrchestrationPlanChosen chosen)
        => string.Join(Environment.NewLine, new[]
        {
            $"FLOW_REF={chosen.FlowRef}",
            $"TITLE={NormalizeOneLine(chosen.Title)}",
            chosen.PlanText
        });

    /// <summary>
    /// A copy of the product NormalizeOneLine (TrainedRouteComposerUnit.cs, lines 91-92).
    /// </summary>
    private static string NormalizeOneLine(string text)
        => string.Join(" ", (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
