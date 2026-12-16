// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// A NEW BRIDGE EXPLICITLY ASSIGNED BY THE PASSPORT. This is not a copy of a product file and
// not an existing product link.
//
// Passport P32-PRIMARY-01 (line 15 of the card): "A new bridge in H explicitly
// connects the Unit output with this selector". Before this experiment the output of the trained
// nearest-neighbour unit and the code of selecting a skill are not connected in the product by anything:
// 22.AgentAlgorithms/Skills/SkillRetriever.cs neither accepts nor reads the output
// of a unit, and 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs knows nothing
// about the catalogue of skills. This file is the missing link created inside
// the experiment.
//
// The bridge is executed in BOTH arms so that the only difference stays
// whether the key of the selection reads the received signal:
//   arm A: the signal is built and recorded in the raw data but does not enter the key
//             of the selection (the former order is kept);
//   arm B: the signal enters the key of the selection before the choice of a skill.

namespace P3201Experiment;

using AgentInfrastructure.Logical;

// What the unit learns: the route and a reference to a skill.
public sealed record RouteDecision(string Route, string SkillId);

// The signal that the bridge passes to the selection: which skill the trained memory named
// and with which confidence.
public sealed record LearnedRouteSignal(string Route, string SkillId, double RouteScore, bool Available);

public static class P3201UnitToSelectorBridge
{
    // The signal when there is no trained unit yet (the cold observations) or when
    // the unit returned a refusal.
    public static readonly LearnedRouteSignal Unavailable = new("", "", 0.0, false);

    // Turn the ordinary envelope of the result of a logical unit into a signal
    // of the selection. No reference is read here: only the fields of the answer
    // of the unit itself are taken.
    public static LearnedRouteSignal From(LogicalUnitResult<RouteDecision> unitResult)
    {
        var decision = unitResult.Output;
        return new LearnedRouteSignal(
            decision.Route,
            decision.SkillId,
            unitResult.Confidence,
            true);
    }

    // The trained score of the route for a concrete skill of the catalogue: the confidence
    // of the unit goes to the skill that it named, the others get zero.
    public static double RouteScoreFor(LearnedRouteSignal signal, P3201Skill skill)
    {
        if (!signal.Available)
            return 0.0;
        return string.Equals(signal.SkillId, skill.SkillId, StringComparison.Ordinal)
            ? signal.RouteScore
            : 0.0;
    }
}
