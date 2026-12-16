using AgentInfrastructure;
using AgentInfrastructure.Logical;

namespace Teaching20RowsCurrentRunner;

// This carrier is created only after the Program routing boundary owns and validates every decision.
public sealed record TeachingProgramTrainingInput(
    SubPhaseRoutingDecision[] RoutedDecisions,
    string[] BeforeSubPhaseIds,
    LogicalCapabilityTrainingRequest TrainingRequest);

// This boundary owns raw routing results before deterministic ordering, branch mapping, or trainer-input creation.
public static class TeachingKnowledgeEdgeBranchMapper
{
    private const string DecisionsRequiredCode = "TEACHING_BRANCH_ROUTING_DECISIONS_REQUIRED";
    private const string DecisionsRequiredMessage = "Teaching branch routing decisions are required.";
    private const string DecisionInvalidCode = "TEACHING_BRANCH_ROUTING_DECISION_INVALID";
    private const string DecisionInvalidMessage = "Teaching branch routing decision is invalid.";
    private const string AuthorityRoleInvalidCode = "TEACHING_BRANCH_AUTHORITY_ROLE_INVALID";
    private const string AuthorityRoleInvalidMessage = "Teaching branch routing authority role is invalid.";

    // Program calls this method with the complete route envelope; trainer input is constructed only after admission.
    public static OperationResult<TeachingProgramTrainingInput> PrepareProgramTrainingInput(
        string rowId,
        string userRequest,
        string sourcePath,
        string conversationUuid,
        string messageUuid,
        OperationResult<SubPhaseRoutingDecision[]>? route,
        LogicalOrchestratorRequest originalRequest,
        InMemoryLogicalTopologyRegistry topology,
        InMemoryLogicalFlowRegistry flows,
        InMemoryLogicalUnitRegistry units,
        SemanticCompiler29.Domain domain)
    {
        if (route is null)
        {
            return OperationResult<TeachingProgramTrainingInput>.Fail(
                "Teaching branch routing result is required.",
                "TEACHING_BRANCH_ROUTING_RESULT_REQUIRED");
        }

        if (!route.IsSuccess)
        {
            return OperationResult<TeachingProgramTrainingInput>.Fail(
                route.ErrorMessage,
                route.ErrorCode);
        }

        var admitted = SnapshotAndValidateDecisions(route.Value);
        if (!admitted.IsSuccess)
        {
            return OperationResult<TeachingProgramTrainingInput>.Fail(
                admitted.ErrorMessage,
                admitted.ErrorCode);
        }

        // Sorting and capping happen only on the validated, independently owned snapshot.
        var cappedDecisions = admitted.Value!
            .OrderByDescending(decision => decision.Confidence)
            .ThenBy(decision => decision.PredictedSubPhaseId, StringComparer.Ordinal)
            .Take(AdaptiveLogicalOrchestrator.MaxAdaptiveBranchCount)
            .ToArray();
        var beforeSubPhaseIds = cappedDecisions
            .Select(decision => decision.PredictedSubPhaseId)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var branches = BuildOwnedBranches(
            rowId,
            userRequest,
            sourcePath,
            conversationUuid,
            messageUuid,
            cappedDecisions);
        var trainingRequest = new LogicalCapabilityTrainingRequest(
            rowId,
            originalRequest,
            branches,
            topology,
            flows,
            units)
        {
            Domain = domain
        };

        return OperationResult<TeachingProgramTrainingInput>.Ok(new TeachingProgramTrainingInput(
            cappedDecisions,
            beforeSubPhaseIds,
            trainingRequest));
    }

    // Compatibility callers use the same snapshot-first admission path as Program.
    public static OperationResult<LogicalFlowResult[]> Build(
        string rowId,
        string userRequest,
        string sourcePath,
        string conversationUuid,
        string messageUuid,
        IReadOnlyList<SubPhaseRoutingDecision>? decisions)
    {
        var admitted = SnapshotAndValidateDecisions(decisions);
        return admitted.IsSuccess
            ? OperationResult<LogicalFlowResult[]>.Ok(BuildOwnedBranches(
                rowId,
                userRequest,
                sourcePath,
                conversationUuid,
                messageUuid,
                admitted.Value!))
            : OperationResult<LogicalFlowResult[]>.Fail(admitted.ErrorMessage, admitted.ErrorCode);
    }

    // Deep-own the list and every nested evidence array before inspecting decision contents.
    private static OperationResult<SubPhaseRoutingDecision[]> SnapshotAndValidateDecisions(
        IReadOnlyList<SubPhaseRoutingDecision>? decisions)
    {
        if (decisions is null)
            return DecisionsRequiredFailure();

        SubPhaseRoutingDecision?[] owned;
        try
        {
            var raw = decisions.ToArray();
            if (raw.Length == 0)
                return DecisionsRequiredFailure();

            owned = new SubPhaseRoutingDecision?[raw.Length];
            for (var index = 0; index < raw.Length; index++)
            {
                var decision = raw[index];
                if (decision is null)
                    continue;

                var evidencePredicates = decision.EvidencePredicates?.ToArray();
                owned[index] = new SubPhaseRoutingDecision(
                    decision.DocumentId,
                    decision.SourceStatus,
                    decision.PredictedPhaseId,
                    decision.PredictedSubPhaseId,
                    decision.Confidence,
                    decision.NearestWrongSubPhaseScore,
                    evidencePredicates!,
                    decision.KnowledgeEdge,
                    decision.FailureClassification)
                {
                    AuthorityRole = decision.AuthorityRole
                };
            }
        }
        catch (Exception exception) when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return DecisionInvalidFailure();
        }

        // Validation observes only the independently owned snapshot.
        if (owned.Any(decision => decision is null))
            return DecisionInvalidFailure();

        var stable = owned.Select(decision => decision!).ToArray();
        if (stable.Any(decision => !RoutingAuthorityVocabulary.IsCanonicalRole(decision.AuthorityRole)))
            return AuthorityRoleInvalidFailure();

        if (stable.Any(decision =>
                decision.EvidencePredicates is null
                || !IsCanonicalValue(decision.DocumentId)
                || !IsCanonicalValue(decision.SourceStatus)
                || !IsCanonicalValue(decision.PredictedPhaseId)
                || !IsCanonicalValue(decision.PredictedSubPhaseId)
                || !IsCanonicalValue(decision.FailureClassification)
                || !double.IsFinite(decision.Confidence)
                || decision.Confidence is < 0d or > 1d
                || !double.IsFinite(decision.NearestWrongSubPhaseScore)
                || decision.NearestWrongSubPhaseScore is < 0d or > 1d
                || !decision.EvidencePredicates.All(IsCanonicalValue)))
        {
            return DecisionInvalidFailure();
        }

        return OperationResult<SubPhaseRoutingDecision[]>.Ok(stable);
    }

    // Materialize branches only from admitted, independently owned decisions.
    private static LogicalFlowResult[] BuildOwnedBranches(
        string rowId,
        string userRequest,
        string sourcePath,
        string conversationUuid,
        string messageUuid,
        IReadOnlyList<SubPhaseRoutingDecision> decisions)
    {
        var branches = new LogicalFlowResult[decisions.Count];
        for (var index = 0; index < decisions.Count; index++)
        {
            var decision = decisions[index];
            var summary = new LogicalFlowSummary(
                $"{rowId}-{decision.PredictedSubPhaseId}-summary",
                1,
                0,
                1,
                "knowledge-edge",
                false,
                false,
                true,
                "teach_generated_capability",
                1,
                "Routed branch has no learned capability before teaching.",
                $"Teaching branch for real session row {rowId}.",
                0,
                0);

            var metrics = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["missing_sub_phase"] = decision.PredictedSubPhaseId,
                ["routed_phase_id"] = decision.PredictedPhaseId,
                ["routed_sub_phase_id"] = decision.PredictedSubPhaseId,
                [RoutingAuthorityVocabulary.MetadataKey] = decision.AuthorityRole,
                ["sub_phase_id"] = decision.PredictedSubPhaseId,
                ["phase_id"] = decision.PredictedPhaseId,
                ["routing_confidence"] = decision.Confidence.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["source_row_id"] = rowId,
                ["source_conversation_uuid"] = conversationUuid,
                ["source_message_uuid"] = messageUuid,
                ["knowledge_edge"] = "true"
            };

            branches[index] = new LogicalFlowResult(
                $"knowledge-edge-{decision.PredictedSubPhaseId}-{rowId}",
                $"generated-capability-{decision.PredictedSubPhaseId}",
                "KNOWLEDGE_EDGE",
                $"Real session teaching row {rowId}: {userRequest}",
                summary,
                metrics,
                [sourcePath],
                [$"knowledge_edge:missing_capability:{decision.PredictedSubPhaseId}"]);
        }

        return branches;
    }

    private static OperationResult<SubPhaseRoutingDecision[]> DecisionsRequiredFailure()
        => OperationResult<SubPhaseRoutingDecision[]>.Fail(DecisionsRequiredMessage, DecisionsRequiredCode);

    private static OperationResult<SubPhaseRoutingDecision[]> DecisionInvalidFailure()
        => OperationResult<SubPhaseRoutingDecision[]>.Fail(DecisionInvalidMessage, DecisionInvalidCode);

    private static OperationResult<SubPhaseRoutingDecision[]> AuthorityRoleInvalidFailure()
        => OperationResult<SubPhaseRoutingDecision[]>.Fail(AuthorityRoleInvalidMessage, AuthorityRoleInvalidCode);

    private static bool IsCanonicalValue(string? value)
        => !string.IsNullOrWhiteSpace(value)
           && StringComparer.Ordinal.Equals(value, value.Trim())
           && value.All(character => !char.IsControl(character));

}
