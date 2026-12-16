// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
using System.Text.Json;
using ContinuousLearning;
using DPO.Models;

namespace P1401Experiment;

// The only factor: A deliberately records the chosen-kind into both sides.
// B carries both kinds over independently. Such a loss is not claimed in the product.
internal sealed record PairCarrier(string Prompt, string Chosen, string Rejected,
    string Domain, DateTimeOffset CapturedAt, DpoPairSideAuthorKind ChosenKind,
    DpoPairSideAuthorKind RejectedKind, TrainingDataGovernanceDecision? Governance,
    TrainingTeacherProvenance? Provenance)
{
    public static PairCarrier Encode(ContinuousLearning.DpoPair pair, bool lossy) => new(
        pair.Prompt, pair.Chosen, pair.Rejected, pair.Domain, pair.CapturedAt,
        pair.ChosenAuthorship!.AuthorKind,
        lossy ? pair.ChosenAuthorship.AuthorKind : pair.RejectedAuthorship!.AuthorKind,
        pair.GovernanceDecision, pair.TeacherProvenance);

    public ContinuousLearning.DpoPair Decode() => new(Prompt, Chosen, Rejected, Domain, CapturedAt)
    {
        ChosenAuthorship = new DpoPairSideAuthorship(ChosenKind),
        RejectedAuthorship = new DpoPairSideAuthorship(RejectedKind),
        GovernanceDecision = Governance,
        TeacherProvenance = Provenance
    };

    public static PairCarrier Roundtrip(ContinuousLearning.DpoPair pair, bool lossy)
        => JsonSerializer.Deserialize<PairCarrier>(JsonSerializer.Serialize(Encode(pair, lossy)))!;
}
