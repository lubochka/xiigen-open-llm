// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// ══════════════════════════════════════════════════════════════════════════
// THE HEADER OF THE COPIED SECTION
//
// The source: C:/Projects/llm_mvp_core/22.AgentAlgorithms/Skills/SkillRetriever.cs
//   lines 20-27 (the expression of the former order of the selection inside the method Retrieve),
//   line 59  (the private record RankedSkill),
//   lines 50-57 (the private method JaccardSim).
// The date of copying: 29 October 2026.
// SHA256 of the source file at the moment of copying:
//   f897b8c42fe4dc130345dbc43c243599e9bbbb2bde5b76df659170f871ad8b12
//   (132 lines; the snapshot of the working tree 8bfede6f243b696d69dd3c3311a316516dda8b95).
//
// WHAT IS COPIED LINE BY LINE:
//   * the assembly of the set of labels of the request: FamilyCollapser.CollapseString(...) with
//     a set without regard to the letter case (source line 20);
//   * the enumeration of the catalogue, the computation of the Jaccard measure between the set of labels
//     of the request and the set of labels of the condition of a skill, the descending ordering
//     of the score and the materialization of the array (source lines 21-27);
//   * the body of the Jaccard measure as a whole, including the case "both sets are empty -> 1.0" and
//     the case "the union is empty -> 0.0" (source lines 50-57);
//   * the form of the record "skill + score" (source line 59).
//
// WHAT IS NOT CARRIED OVER AND WHY:
//   * the filter `.Where(trigger => !trigger.AlwaysOn)` (source line 22):
//     in the assigned check profile D07 there are no obligatory skills, the catalogue
//     is frozen and consists of exactly two skills; the field AlwaysOn is
//     absent in it, so the filter has nothing to select. Exactly the absence
//     of obligatory skills and the absence of a planning flow is the reason
//     why profile D07 is assigned and profile D08 is rejected;
//   * the threshold of confidence 0.40 and the branch of the rollback to the full category (source
//     lines 28-35): this is a separate subcase P32.3 "obligatory skills and
//     the full loading budget", it does not enter the assigned comparison;
//   * the addition of obligatory skills and the cut to five (source
//     lines 37-38): the budget of the assigned comparison chooses exactly one skill
//     per request, and there are no obligatory skills in the catalogue;
//   * the parameter expectedCategory (source lines 18, 31-32): this is a field
//     of the reference of the verifier, and giving it into the selection is a separate subcase
//     P32.2. It is not passed here so that the reference does not get into the input of the choice.
//
// A DIVERGENCE OF THE SHORT RECORD OF THE PASSPORT FROM THE ACTUAL CODE:
//   the passport (line 9 of the card and the work order to the performer) states ScoreForKnn
//   as lines 42-57. Actually the method ScoreForKnn takes lines 42-48, and
//   lines 50-57 are a separate private method JaccardSim that it
//   calls. The actual code is copied; the divergence is named here and in
//   the report.
//
// THE METHOD ScoreForKnn IS NOT COPIED: both arms call the real product
// method on an instance of AgentAlgorithms.Skills.SkillRetriever.
// ══════════════════════════════════════════════════════════════════════════

namespace P3201Experiment;

using FamilyCollapser = SemanticCompiler.FamilyCollapser;
using ProductionSkillRetriever = AgentAlgorithms.Skills.SkillRetriever;

// The record "skill + score" is the form of the original private record RankedSkill
// (source line 59).
public sealed record P3201RankedSkill(P3201Skill Skill, double Score);

// The full layout of the selection for one request in one arm: all keys that
// took part or were deliberately ignored.
public sealed record P3201SelectionTrace(
    double PriorRankReview,
    double PriorRankBuild,
    double ScoreForKnnReview,
    double ScoreForKnnBuild,
    double RouteScoreReview,
    double RouteScoreBuild,
    double ArmKeyReview,
    double ArmKeyBuild,
    bool ArmKeysTied,
    string SelectedSkillId);

public static class P3201SelectorArms
{
    // ── The copied section: the former order of the selection ────────────────────────
    // Source lines 20-27. The only substitution is the frozen catalogue
    // of the experiment instead of SkillTriggerLibrary.All.
    public static P3201RankedSkill[] PriorRank(string taskDescription)
    {
        var queryTags = FamilyCollapser.CollapseString(taskDescription ?? string.Empty).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var ranked = P3201Catalog.All
            .Select(trigger => new P3201RankedSkill(
                trigger,
                JaccardSim(queryTags, FamilyCollapser.CollapseString(trigger.Condition).ToHashSet(StringComparer.OrdinalIgnoreCase))))
            .OrderByDescending(item => item.Score)
            .ToArray();
        return ranked;
    }

    // Source lines 50-57, carried over without changes.
    private static double JaccardSim(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 && b.Count == 0)
            return 1.0;
        var intersection = a.Count(b.Contains);
        var union = a.Count + b.Count - intersection;
        return union == 0 ? 0.0 : (double)intersection / union;
    }
    // ── The end of the copied section ─────────────────────────────────────────

    // Arm A. The final choice leaves THE FORMER order. The score of the fitness
    // of a skill and the trained score of the route are computed (their cost is paid in
    // both arms) but do not enter the key of the choice.
    public static P3201SelectionTrace SelectArmA(
        ProductionSkillRetriever retriever,
        string taskDescription,
        LearnedRouteSignal signal)
    {
        var ranked = PriorRank(taskDescription);
        var priorReview = ScoreOf(ranked, P3201Catalog.ReviewSkillId);
        var priorBuild = ScoreOf(ranked, P3201Catalog.BuildSkillId);

        // Computed and dropped: the real product ScoreForKnn.
        var knnReview = retriever.ScoreForKnn(taskDescription, P3201Catalog.ReviewSkill.Condition);
        var knnBuild = retriever.ScoreForKnn(taskDescription, P3201Catalog.BuildSkill.Condition);

        // Computed and dropped: the trained score of the route through the new bridge.
        var routeReview = P3201UnitToSelectorBridge.RouteScoreFor(signal, P3201Catalog.ReviewSkill);
        var routeBuild = P3201UnitToSelectorBridge.RouteScoreFor(signal, P3201Catalog.BuildSkill);

        // The key of arm A is the former order, nothing more.
        var selected = ranked[0].Skill.SkillId;

        return new P3201SelectionTrace(
            priorReview, priorBuild,
            knnReview, knnBuild,
            routeReview, routeBuild,
            priorReview, priorBuild,
            priorReview == priorBuild,
            selected);
    }

    // Arm B. Exactly this score is switched on BEFORE the choice of a skill: the key of the choice is
    // the real product ScoreForKnn plus the trained score of the route.
    // The tie rules are the former ones: the same stable descending ordering over
    // the same frozen catalogue.
    public static P3201SelectionTrace SelectArmB(
        ProductionSkillRetriever retriever,
        string taskDescription,
        LearnedRouteSignal signal)
    {
        var ranked = PriorRank(taskDescription);
        var priorReview = ScoreOf(ranked, P3201Catalog.ReviewSkillId);
        var priorBuild = ScoreOf(ranked, P3201Catalog.BuildSkillId);

        var knnReview = retriever.ScoreForKnn(taskDescription, P3201Catalog.ReviewSkill.Condition);
        var knnBuild = retriever.ScoreForKnn(taskDescription, P3201Catalog.BuildSkill.Condition);

        var routeReview = P3201UnitToSelectorBridge.RouteScoreFor(signal, P3201Catalog.ReviewSkill);
        var routeBuild = P3201UnitToSelectorBridge.RouteScoreFor(signal, P3201Catalog.BuildSkill);

        var keyReview = knnReview + routeReview;
        var keyBuild = knnBuild + routeBuild;

        var keyed = new[]
        {
            new P3201RankedSkill(P3201Catalog.ReviewSkill, keyReview),
            new P3201RankedSkill(P3201Catalog.BuildSkill, keyBuild)
        };
        var selected = keyed.OrderByDescending(item => item.Score).ToArray()[0].Skill.SkillId;

        return new P3201SelectionTrace(
            priorReview, priorBuild,
            knnReview, knnBuild,
            routeReview, routeBuild,
            keyReview, keyBuild,
            keyReview == keyBuild,
            selected);
    }

    private static double ScoreOf(P3201RankedSkill[] ranked, string skillId)
    {
        foreach (var item in ranked)
            if (string.Equals(item.Skill.SkillId, skillId, StringComparison.Ordinal))
                return item.Score;
        throw new InvalidOperationException($"Навык отсутствует в порядке отбора: {skillId}");
    }
}
