// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProjectWikiDomain;

public sealed class PromptFlowGroundingModel
{
    // The reason name for an old snapshot: the route has several target groups and no order of their acceptance.
    public const string AmbiguousLegacyTargetRevisionReason = "ambiguous_legacy_target_revision";

    private readonly OrchestrationKnnStore _knn = new();
    private readonly Dictionary<string, OrchestrationFlowGroundingWeights> _weights = new(StringComparer.Ordinal);

    public int KnnSize => _knn.Count;

    public int WeightsSize => _weights.Count;

    public void Train(OrchestrationTrainingPair pair)
    {
        if (pair.Mode != PairMode.Mode1LearnedFlowGrounding || string.IsNullOrWhiteSpace(pair.FlowRef))
            return;

        // FIX-RET: the former lessons of this route are read BEFORE the new one is added:
        // otherwise the new lesson would get into this same list and turn out to be compatible
        // with itself, that is, the accumulation admission would stop checking anything.
        var storedSameFlowPairs = ExportPairs()
            .Where(stored => string.Equals(stored.FlowRef, pair.FlowRef, StringComparison.Ordinal))
            .ToArray();

        // The former writing of the lesson into the neighbour memory, without changes.
        _knn.Add(pair);

        // The fresh weights are computed as before: all fields of the record are taken from this computation.
        var fresh = BuildWeights(pair);

        // The former trained weights of this route: while there are none, there is nothing to accumulate with.
        var hasPreviousWeights = _weights.TryGetValue(pair.FlowRef, out var previous);

        // FIX-RET-ACTIVE-REVISION: the active revision of the target is read from the recorded state of the
        // route and is not derived anew from the whole history. It is exactly by this that one record controls
        // two sides consistently: the accumulation admission here and the choice of the body to output
        // in the search for the trained pair below.
        var activeRevision = hasPreviousWeights ? previous!.ActiveTargetRevision : null;

        // A state trained before this edit: the route has weights, but there is no recorded revision.
        // We restore such a revision from the history only when it is unambiguous; guessing
        // the "last" target by the order of the pair identity is forbidden.
        if (hasPreviousWeights && activeRevision is null)
            activeRevision = RestoreActiveRevisionFromUnambiguousHistory(pair.FlowRef, storedSameFlowPairs);

        // Merging makes sense only when the route already has trained weights and when the new
        // lesson teaches THE SAME active target, that is, it is a compatible paraphrase and not a correction.
        if (hasPreviousWeights && activeRevision is not null &&
            TeachesTheSameTarget(activeRevision, pair))
        {
            // The former input dictionary is taken as the basis: a key missing from the fresh
            // computation is an absence, not a subtraction, so previously
            // learned keys simply stay in place and the answer is not lost.
            // The former weights are certainly present here: this branch is entered by the flag of their presence above,
            // but the compiler tracks only the dictionary lookup call itself, so the absence
            // of a null reference is marked explicitly.
            var mergedInputFeatures = previous!.InputFeatureWeights.ToDictionary(
                feature => feature.Key,
                feature => feature.Value,
                StringComparer.OrdinalIgnoreCase);

            // For each key, ignoring case, the maximum of the old and the new
            // is taken: a repeated token gets the maximum, not the sum.
            foreach (var feature in fresh.InputFeatureWeights)
                mergedInputFeatures[feature.Key] = Math.Max(
                    mergedInputFeatures.GetValueOrDefault(feature.Key),
                    feature.Value);

            // Exactly one dictionary is merged, the input features; the other seven
            // fields of the weight record stay from the fresh computation, as before.
            // The ninth field is the same active revision with an extended membership: the target number does not
            // change because the target did not change, while the new lesson joins its members and starts
            // to take part in the choice of the body to output.
            fresh = fresh with
            {
                InputFeatureWeights = mergedInputFeatures,
                ActiveTargetRevision = activeRevision with
                {
                    MemberPairIds = WithMember(activeRevision.MemberPairIds, pair.PairId)
                }
            };
        }
        else
        {
            // Either this is the first lesson of the route, or the target has really been corrected, or the old
            // state did not give an unambiguous revision. In all three cases the features are replaced
            // by fresh ones (the former behaviour), and a NEW active revision starts from this
            // one lesson. The former pairs are not deleted from the neighbour memory: they stay as history
            // but are not members of the active target, so they no longer decide either the accumulation of features
            // or the output of the body. The revision number grows by one from the former one and serves
            // only as an identity: the order of revisions is not derived from the pair identity.
            fresh = fresh with
            {
                ActiveTargetRevision = new ActiveFlowTargetRevision(
                    pair.FlowRef,
                    (activeRevision?.RevisionId ?? 0) + 1,
                    pair.Chosen.FlowRef,
                    pair.ExpectedRouteMode,
                    NormalizeWhitespace(pair.Chosen.PlanText),
                    [pair.PairId])
            };
        }

        // Writing into the weight memory: for a compatible paraphrase these are the merged
        // features, in any other case the former full replacement.
        _weights[pair.FlowRef] = fresh;
    }

    public FlowGroundingResult? TryGround(string prompt, HumanIntentContract contract)
    {
        if (_knn.Count == 0 || _weights.Count == 0)
            return null;

        var queryText = BuildQueryText(prompt, contract);
        var tokens = OrchestrationKnnStore.Tokenize(queryText).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var best = _weights
            .Select(pair => new
            {
                FlowRef = pair.Key,
                InputScore = ScoreTokens(tokens, pair.Value.InputFeatureWeights),
                AllowedScopeScore = ScoreTokens(tokens, pair.Value.AllowedScopeFeatures),
                Weights = pair.Value
            })
            .Select(item => new
            {
                item.FlowRef,
                Score = item.InputScore + item.AllowedScopeScore,
                item.InputScore,
                item.AllowedScopeScore,
                item.Weights
            })
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.AllowedScopeScore)
            .ThenBy(item => item.FlowRef, StringComparer.Ordinal)
            .FirstOrDefault();

        // The refusal for the reason "the number was not measured" stands BEFORE the comparison with the threshold.
        // The score is the sum of trained weights over the matched tokens, there is no division
        // in it, so an unmeasured value can come only from the trained
        // state: the weights come with the loaded checkpoint and undergo no
        // check on the way. The honest boundary: nobody has observed
        // a not-a-number weight; this is a protection against a reachable input, not a description
        // of a breakage that happened. The single comparison with the threshold is powerless here:
        // "not a number" is false in any comparison, so the former door "the score is not
        // greater than zero" silently answered "the threshold is passed", and plus infinity
        // it considered the best candidate altogether.
        if (best is null || !ProjectWikiMeasuredNumberRule.IsMeasured(best.Score))
            return null;

        // The former comparison with the former threshold: neither the value nor the strictness
        // changed. A person can tell the two refusals apart by place: above, "there is no trained
        // score"; here, "the score is too small"; the first trouble is cured
        // by repairing the measurement or the trained state, the second by improving
        // the model. The null reference without a reason is kept as it was; the only thing that changed
        // is that with an unmeasured number the refusal comes earlier.
        if (best.Score <= 0.0)
            return null;

        var nearest = _knn.FindNearestWithScore(queryText, PairMode.Mode1LearnedFlowGrounding);

        // The same measured check for the second term of the confidence, for the sake of
        // equal protection of both and not because a trouble was observed here.
        // The honest boundary: today it is impossible to go through this branch. The neighbour's score is
        // the Jaccard measure (the share of common tokens among all), it is computed nearby, in
        // the store of trained examples, with explicit protections against division by zero,
        // so it cannot become "not a number" or infinity. This is a protection for
        // the future, in case the similarity measure is changed, for example to the cosine one, where
        // a zero vector gives a division by zero; no failing test for it
        // exists, so it is not a proven repair.
        if (nearest is null || !ProjectWikiMeasuredNumberRule.IsMeasured(nearest.Score))
            return null;

        // The former comparison with the former threshold, without changes.
        if (nearest.Score <= 0.0)
            return null;

        var confidence = ComputeInputOnlyConfidence(best.Score, nearest.Score);

        // Here the confidence is measured already by construction: both terms passed
        // the check above, and the assembly itself refuses on unmeasured terms before
        // the arithmetic. Relying on taking the minimum was not possible: the minimum
        // of one and "not a number" is again "not a number", so this door let it
        // through, while the minimum of one and plus infinity silently gives exactly
        // one, that is, the greatest possible confidence from an unmeasured
        // weight.
        if (confidence < 0.50)
            return null;

        return new FlowGroundingResult(
            best.FlowRef,
            confidence,
            BuildRuntimeEvidenceFeatures(best.Weights),
            best.Weights.PhaseWeights.Keys.Order(StringComparer.Ordinal).ToArray(),
            best.Weights.ArtifactWeights.Keys.Order(StringComparer.Ordinal).ToArray(),
            best.Weights.GateWeights.Keys.Order(StringComparer.Ordinal).ToArray());
    }

    public OrchestrationTrainingPair? FindLearnedPair(
        string prompt,
        HumanIntentContract contract,
        FlowGroundingResult grounding)
    {
        var queryText = BuildLearnedPairQueryTextWithoutPredictedFlow(prompt, contract, grounding);

        // FIX-IM: the route is already decided by the learned weights above, so the body
        // must come from that same route. Without the restriction the global nearest
        // neighbour can win on token overlap alone and hand back another route's plan
        // under the chosen route's heading. The query itself is unchanged: the predicted
        // route is a filter here, never a feature added to the search text.
        if (string.IsNullOrWhiteSpace(queryText))
            return null;

        // An admitted revision owns the current body; ambiguous legacy history has none.
        if (!_weights.TryGetValue(grounding.FlowRef, out var weights) || // Read the selected route's recorded state.
            weights.ActiveTargetRevision is not { } revision) // Do not reopen history when admission failed.
            return null; // Preserve the caller's existing fallback when no current body is proved.

        return _knn.FindNearest( // Filter revision members before ranking so retired bodies cannot win.
            queryText, // Keep the existing query without adding revision or route identifiers.
            PairMode.Mode1LearnedFlowGrounding, // Preserve the learned-flow mode restriction.
            grounding.FlowRef, // Preserve the already selected route restriction.
            revision.MemberPairIds); // Admit only lessons belonging to its current target revision.
    }

    // An old snapshot without a recorded revision. Several target groups do not allow a body to be chosen:
    // the method returns the name of the ambiguity, not a new variety of revision and not a pair.
    public string? MissingActiveBodyReason(string flowRef)
    {
        // An empty route or a route without weights is an absence of state, not a dispute of groups.
        if (string.IsNullOrWhiteSpace(flowRef) || !_weights.TryGetValue(flowRef, out var weights))
            return null; // There is nothing to name an ambiguity for: there is no recorded route.

        // The revision is already recorded: then its members choose the body, and this reason is not needed.
        if (weights.ActiveTargetRevision is not null)
            return null; // The dispute of the old groups is closed by the recorded members.

        // The lessons of the route from the neighbour memory: their targets show whether there is one group or several.
        var storedSameFlowPairs = _knn.ExportPairs()
            .Where(stored => string.Equals(stored.FlowRef, flowRef, StringComparison.Ordinal)) // Only the lessons of the chosen route.
            .ToArray(); // We fix the list before counting the groups.

        // A target group is the same explicit tuple as in the accumulation admission: the target route, the mode and the body.
        var targetGroupCount = storedSameFlowPairs
            .Select(stored => ( // The tuple of one target, without the pair identity and without the order of writing.
                stored.Chosen.FlowRef,
                stored.ExpectedRouteMode,
                NormalizeWhitespace(stored.Chosen.PlanText)))
            .Distinct() // A repeat of the same body remains one group.
            .Count(); // The number of different targets, not the number of lessons.

        // One group is not called ambiguous: it can be restored. Several cannot.
        return targetGroupCount > 1 ? AmbiguousLegacyTargetRevisionReason : null;
    }

    public IReadOnlyList<OrchestrationTrainingPair> ExportPairs()
        => _knn.ExportPairs();

    public IReadOnlyDictionary<string, OrchestrationFlowGroundingWeights> ExportWeights()
        => _weights
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            // What goes out is a separate copy of the weight record, not the live record of the model:
            // otherwise the caller would get the same eight nested dictionaries, and its edit
            // would silently change the trained answer. The comparer of the outer dictionary and the order
            // of the keys are as before.
            .ToDictionary(pair => pair.Key, pair => CopyWeights(pair.Value), StringComparer.Ordinal);

    public void ImportState(
        IEnumerable<OrchestrationTrainingPair> pairs,
        IReadOnlyDictionary<string, OrchestrationFlowGroundingWeights> weights)
    {
        _knn.ImportPairs(pairs);
        _weights.Clear();
        foreach (var pair in weights)
        {
            // What is taken in is a separate copy of the weight record, not the record of the passed
            // state object: otherwise after the import the model and the holder of that object
            // would share one and the same eight nested dictionaries and the revision members.
            var copied = CopyWeights(pair.Value);

            // FIX-RET-ACTIVE-REVISION: a revision is accepted only after a referential integrity
            // check, and it is restored from the history if the snapshot does not have one.
            _weights[pair.Key] = copied with
            {
                ActiveTargetRevision = AdmitImportedRevision(pair.Key, copied.ActiveTargetRevision)
            };
        }
    }

    // FIX-RET-ACTIVE-REVISION: import of a target revision. The references are checked, not the payload of the
    // lessons: that the revision's route corresponds to the key of the trained weights and that its members are
    // present in the imported neighbour memory. The bodies of the lessons themselves are deliberately NOT compared
    // here: this is separate work on the integrity of identities, and the existing sensitivity check
    // of the acceptance directly requires that a substituted body reach the answer and turn red in the acceptance.
    private ActiveFlowTargetRevision? AdmitImportedRevision(
        string flowRef,
        ActiveFlowTargetRevision? imported)
    {
        // The lessons of this route from the already imported neighbour memory: the references are checked against them.
        var storedSameFlowPairs = _knn.ExportPairs()
            .Where(stored => string.Equals(stored.FlowRef, flowRef, StringComparison.Ordinal))
            .ToArray();

        // A snapshot saved before this edit carries no revision: we restore it from the history,
        // and only when the history is unambiguous.
        if (imported is null)
            return RestoreActiveRevisionFromUnambiguousHistory(flowRef, storedSameFlowPairs);

        // The revision's route must match the key under which its weights lie. A renamed
        // or thinned-out snapshot does not pass this, and such a route has no proven
        // active body.
        if (!string.Equals(imported.FlowRef, flowRef, StringComparison.Ordinal))
            return null;

        // The members are narrowed to the lessons that really exist in the imported memory: a reference to
        // a missing lesson must not look like a proven body.
        var presentMembers = imported.MemberPairIds
            .Where(member => storedSameFlowPairs.Any(stored =>
                string.Equals(stored.PairId, member, StringComparison.Ordinal)))
            .ToArray();

        // Not a single lesson of the revision is left: there is no active body.
        return presentMembers.Length == 0
            ? null
            : imported with { MemberPairIds = presentMembers };
    }

    // FIX-RET-ACTIVE-REVISION: restoring a revision from the history of a route for a state
    // saved before this edit. Only one unambiguous situation is permitted: all former
    // lessons of the route teach one and the same target, that is, there is exactly one compatible group. If
    // there are several groups, the absence of a revision is returned: the order of acceptance of the targets is not
    // recorded in the old snapshot, and deriving it from the pair identity, the file name or the order of writing is forbidden.
    private static ActiveFlowTargetRevision? RestoreActiveRevisionFromUnambiguousHistory(
        string flowRef,
        IReadOnlyList<OrchestrationTrainingPair> storedSameFlowPairs)
    {
        // There is no history: there is nothing to restore.
        if (storedSameFlowPairs.Count == 0)
            return null;

        // The first lesson of the history serves as the target pattern with which all the others are compared.
        var sample = storedSameFlowPairs[0];

        // The pattern must itself pass the former conditions: the same flow grounding learning mode and the same
        // non-empty route of the lesson.
        if (sample.Mode != PairMode.Mode1LearnedFlowGrounding ||
            string.IsNullOrWhiteSpace(sample.FlowRef) ||
            !string.Equals(sample.FlowRef, flowRef, StringComparison.Ordinal))
            return null;

        // The same accepted comparison of targets as in the accumulation admission: a divergence of even one
        // lesson means several target groups, that is, an ambiguous history.
        if (!CanAccumulateCompatibleInputFeatures(sample, storedSameFlowPairs))
            return null;

        // An unambiguous history: the revision gets the target of the pattern and all lessons of the route as members.
        // The number is the first one, because the snapshot did not record how many corrections there were before it.
        return new ActiveFlowTargetRevision(
            flowRef,
            1,
            sample.Chosen.FlowRef,
            sample.ExpectedRouteMode,
            NormalizeWhitespace(sample.Chosen.PlanText),
            storedSameFlowPairs.Select(stored => stored.PairId).ToArray());
    }

    // FIX-RET-ACTIVE-REVISION: whether the new lesson teaches the same target as the recorded active
    // revision. The comparison is the same explicit tuple and the same whitespace normalisation as in the accepted
    // accumulation admission: the lesson's route, the route of the positive target, the expected route mode and
    // the plan body. There is not a single guess by the words of the request here.
    private static bool TeachesTheSameTarget(
        ActiveFlowTargetRevision revision,
        OrchestrationTrainingPair candidate)
        => string.Equals(revision.FlowRef, candidate.FlowRef, StringComparison.Ordinal)
            && string.Equals(revision.ChosenFlowRef, candidate.Chosen.FlowRef, StringComparison.Ordinal)
            && revision.ExpectedRouteMode == candidate.ExpectedRouteMode
            && string.Equals(
                revision.NormalizedPlanText,
                NormalizeWhitespace(candidate.Chosen.PlanText),
                StringComparison.Ordinal);

    // FIX-RET-ACTIVE-REVISION: the members of the revision with the added lesson. The order of the former lessons
    // is kept, and a repeat of the same identity does not create a second entry: direct repeated training
    // of one identity does not double the members, just as the neighbour memory does not double a pair.
    private static IReadOnlyList<string> WithMember(
        IReadOnlyList<string> memberPairIds,
        string pairId)
        => memberPairIds.Contains(pairId, StringComparer.Ordinal)
            ? memberPairIds.ToArray()
            : memberPairIds.Append(pairId).ToArray();

    public IReadOnlyDictionary<string, IReadOnlyList<string>> ExportPatternMap()
        => _knn.ExportPairs()
            .GroupBy(pair => pair.FlowRef ?? "UNKNOWN", StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group.Select(pair => pair.PairId).Order(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);

    // FIX-RET: the accumulation admission is decided by comparing the positive targets of the lessons and
    // not by the similarity of the request texts: there is not a single semantic guess by the words of
    // the request here. Only a paraphrase that teaches the same route and the same
    // plan body counts as compatible; any divergence of the target is a correction, and
    // then the former replacement of features is kept.
    private static bool CanAccumulateCompatibleInputFeatures(
        OrchestrationTrainingPair candidate,
        IReadOnlyList<OrchestrationTrainingPair> storedSameFlowPairs)
    {
        // There is nothing to accumulate with while the route has not a single former lesson.
        if (storedSameFlowPairs.Count == 0)
            return false;

        // The normalised positive plan body of the new lesson is the only
        // value by which the targets of the lessons are compared.
        var candidatePlanText = NormalizeWhitespace(candidate.Chosen.PlanText);

        // One divergence of the target is enough not to permit accumulation.
        foreach (var stored in storedSameFlowPairs)
        {
            // The same lesson mode: accumulation concerns only grounding learning.
            if (stored.Mode != PairMode.Mode1LearnedFlowGrounding)
                return false;

            // The same non-empty route of the lesson.
            if (string.IsNullOrWhiteSpace(stored.FlowRef) ||
                !string.Equals(stored.FlowRef, candidate.FlowRef, StringComparison.Ordinal))
                return false;

            // The same route in the positive target.
            if (!string.Equals(stored.Chosen.FlowRef, candidate.Chosen.FlowRef, StringComparison.Ordinal))
                return false;

            // The same expected route mode.
            if (stored.ExpectedRouteMode != candidate.ExpectedRouteMode)
                return false;

            // The same positive plan body after whitespace normalisation.
            if (!string.Equals(
                    NormalizeWhitespace(stored.Chosen.PlanText),
                    candidatePlanText,
                    StringComparison.Ordinal))
                return false;
        }

        // All former lessons of this route teach the same: accumulation is permitted.
        return true;
    }

    // The plan text is normalised by whitespace only: the case is not converted and
    // the content of the positive target does not change, so that an incompatible lesson
    // cannot be passed off as a compatible one.
    private static string NormalizeWhitespace(string text)
        => string.Join(" ", (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    // FIX-XFER: a separate copy of the weight record, for passing the state out and accepting
    // the state in. The weight record consists of eight nested dictionaries, but only
    // the outer dictionary was copied, so the live model and the external checkpoint envelope
    // held one and the same nested dictionaries. An ordinary read takes the input features
    // and the allowed scope features from them, that is, an edit of a dictionary at the caller changed the choice
    // of the route and the body of the plan that was output. Neither the algorithm, nor the checkpoint format, nor
    // the training dose changes here: what is carried over is the keys, the values and the actual
    // comparer of the source.
    private static OrchestrationFlowGroundingWeights CopyWeights(OrchestrationFlowGroundingWeights weights)
        => new(
            // The input features: the first of the two dictionaries that an ordinary read reads.
            CopyFeatureWeights(weights.InputFeatureWeights),
            // The allowed scope features: the second term of the route score.
            CopyFeatureWeights(weights.AllowedScopeFeatures),
            // An ordinary read does not read the label descriptor features, but the ownership must be
            // separate for all eight fields, otherwise the boundary is only half closed.
            CopyFeatureWeights(weights.LabelDescriptorFeatures),
            // The "evidence only" target: it is not read by an ordinary read either and is copied for the
            // same reason of complete ownership.
            CopyFeatureWeights(weights.EvidenceOnlyTargetFeatures),
            // The phase weights go into the read result object.
            CopyFeatureWeights(weights.PhaseWeights),
            // The artifact weights go into the read result object.
            CopyFeatureWeights(weights.ArtifactWeights),
            // The gate weights go into the read result object.
            CopyFeatureWeights(weights.GateWeights),
            // The stack weights are not read by an ordinary read; they are copied for complete ownership.
            CopyFeatureWeights(weights.StackWeights),
            // FIX-RET-ACTIVE-REVISION: the ninth field is a separate copy of the active revision. The members of
            // the revision decide from which lessons the body to output is taken, so they must not be handed
            // out as a live list: an edit of such a list at the caller would silently change
            // the plan that is output, exactly as an edit of the nested weight dictionaries did before.
            CopyActiveRevision(weights.ActiveTargetRevision));

    // A copy of the active revision: the record carries all fields as values except the members, so it is
    // precisely the members that are copied. A null revision stays null.
    private static ActiveFlowTargetRevision? CopyActiveRevision(ActiveFlowTargetRevision? revision)
        => revision is null
            ? null
            : revision with { MemberPairIds = revision.MemberPairIds.ToArray() };

    // A copy of one feature dictionary: the keys and the values are carried over as is.
    private static IReadOnlyDictionary<string, float> CopyFeatureWeights(
        IReadOnlyDictionary<string, float> source)
    {
        // The comparer is taken from the source itself. All eight nested dictionaries of this
        // record are created case-insensitive, and replacing that with a case-sensitive comparison
        // would silently lose an already learned key: a saved "Gate B" would no longer
        // be found by "gate b".
        var comparer = source is Dictionary<string, float> concrete
            ? concrete.Comparer
            : (IEqualityComparer<string>)StringComparer.OrdinalIgnoreCase;

        // The fallback path is case-insensitive, by the same fact: the model's own dictionaries
        // are only ever like that, so a foreign dictionary implementation gets the same
        // key lookup behaviour and not a stricter one.
        var copy = new Dictionary<string, float>(source.Count, comparer);

        // Carrying over key by key: the new dictionary no longer refers to the dictionary of the source.
        foreach (var feature in source)
            copy[feature.Key] = feature.Value;

        return copy;
    }

    private static OrchestrationFlowGroundingWeights BuildWeights(OrchestrationTrainingPair pair)
    {
        return new OrchestrationFlowGroundingWeights(
            BuildTokenWeights(BuildInputOnlyTrainingTokens(pair)),
            BuildTokenWeights(BuildAllowedScopeFeatureTokens(pair)),
            BuildTokenWeights(OrchestrationKnnStore.Tokenize(pair.Chosen.Title)),
            BuildTokenWeights(BuildEvidenceOnlyTargetTokens(pair)),
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
            {
                ["classification"] = 1.0f,
                ["plan"] = 1.0f,
                ["gate"] = 1.0f
            },
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
            {
                ["learned-flow-plan"] = 1.0f,
                ["state"] = 0.5f
            },
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
            {
                ["Gate B"] = 1.0f,
                ["approval"] = 0.5f
            },
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
            {
                ["project-wiki"] = 1.0f,
                ["orchestration"] = 1.0f
            });
    }

    private static IReadOnlyList<string> BuildInputOnlyTrainingTokens(OrchestrationTrainingPair pair)
        => OrchestrationKnnStore.Tokenize(pair.Prompt);

    private static IReadOnlyList<string> BuildAllowedScopeFeatureTokens(OrchestrationTrainingPair pair)
        => OrchestrationKnnStore.Tokenize(pair.FlowRef ?? string.Empty);

    private static IReadOnlyList<string> BuildEvidenceOnlyTargetTokens(OrchestrationTrainingPair pair)
        => OrchestrationKnnStore.Tokenize($"{pair.FlowRef} {pair.Chosen.FlowRef}");

    private static IReadOnlyDictionary<string, float> BuildTokenWeights(IEnumerable<string> tokens)
        => tokens
            .GroupBy(token => token, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => (float)Math.Min(3, group.Count()), StringComparer.OrdinalIgnoreCase);

    private static IReadOnlyList<string> BuildRuntimeEvidenceFeatures(OrchestrationFlowGroundingWeights weights)
        => weights.InputFeatureWeights.Keys
            .Concat(weights.AllowedScopeFeatures.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.Ordinal)
            .Take(8)
            .ToArray();

    private static string BuildQueryText(string prompt, HumanIntentContract contract)
        => string.Join(
            ' ',
            new[]
            {
                prompt,
                string.Join(' ', contract.AllowedFlowScope),
                string.Join(' ', contract.RequestedFlowTextSpans),
                string.Join(' ', contract.HumanConstraints)
            }.Where(part => !string.IsNullOrWhiteSpace(part)));

    private static string BuildLearnedPairQueryTextWithoutPredictedFlow(
        string prompt,
        HumanIntentContract contract,
        FlowGroundingResult grounding)
        => string.Join(
            ' ',
            new[]
            {
                prompt,
                string.Join(' ', contract.AllowedFlowScope),
                string.Join(' ', contract.RequestedFlowTextSpans),
                string.Join(' ', contract.HumanConstraints),
                string.Join(' ', grounding.EvidenceFeatures)
            }.Where(part => !string.IsNullOrWhiteSpace(part)));

    private static double ComputeInputOnlyConfidence(double inputOnlyScore, double nearestScore)
    {
        // A confidence assembled from unmeasured terms is rejected before
        // any comparison with a threshold. Zero here means "there is no confidence",
        // exactly the same value as for the non-positive scores below, and
        // the former threshold door rejects it. This way this assembly cannot return
        // an unmeasured number to any future caller. The honest boundary:
        // today it is impossible to go through this branch, both terms are checked at
        // the caller; this is a protection of the contract, not a proven repair.
        if (ProjectWikiMeasuredNumberRule.AnyNotMeasured(inputOnlyScore, nearestScore))
            return 0.0;

        // The former comparisons with the former thresholds and the former formula, without
        // a single change of values.
        return inputOnlyScore <= 0.0 || nearestScore <= 0.0
            ? 0.0
            : Math.Min(1.0, 0.70 + inputOnlyScore * 0.10 + nearestScore * 0.20);
    }

    private static double ScoreTokens(
        IReadOnlySet<string> tokens,
        IReadOnlyDictionary<string, float> weights)
        => weights
            .Where(pair => tokens.Contains(pair.Key))
            .Sum(pair => pair.Value);
}
