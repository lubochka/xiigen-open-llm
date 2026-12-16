// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

// The named scale policy of the two feature channels of a KNN (K-Nearest
// Neighbours) logical unit.
//
// Why this type exists. The learned unit compares a question against its lessons
// over two channels of one vector: the subword token channel and the predicate
// channel. Both channels used to be divided by one single L2 (Euclidean length)
// norm of the whole vector, so the share of similarity a channel could win was
// decided by how many times that channel fired, not by what it means. A question
// of eighty words left the predicate channel about one thousandth of the energy,
// which is the measured number in the owner card of this work: a share of
// 0.001237 under the joint norm against 0.5 under separate channel norms.
//
// What this type does NOT do. It is an internal scale parameter of one unit
// instance, not a router and not a quality rule. Equal channel weights are a
// policy a named consumer chooses deliberately together with its price; they are
// not a universal improvement. That is why the legacy policy stays the default
// for every existing caller and the balanced policy has to be named out loud.
//
// The policy is a named value, never a stored function: a function could not be
// written into a model identity, compared between a writer and a reader, or read
// back from a manifest, and the owner card forbids serialising one.
public sealed class KnnVectorizationPolicy
{
    // Identity of the historical policy: one joint L2 norm over the whole vector.
    // A model trained before this type existed is exactly this policy, so the
    // name is also what a legacy index must be read as.
    public const string JointL2PolicyId = "joint-l2-v1";

    // Identity of the balanced policy: each live channel is first brought to its
    // own scale, so two live channels end up with one half of the energy each.
    public const string BalancedHalvesPolicyId = "balanced-halves-v1";

    // Hold the identity and the single behavioural difference, nothing else: a
    // policy that carried more state could drift away from its own name.
    private KnnVectorizationPolicy(string policyId, bool normalisesChannelsSeparately)
    {
        // The name travels with the model: it goes into the trained manifest.
        PolicyId = policyId;

        // The only arithmetic difference between the two named versions.
        NormalisesChannelsSeparately = normalisesChannelsSeparately;
    }

    // The historical scale, kept as the default of every existing training entry.
    // Both channels share one norm, so a long text keeps crowding the predicate
    // channel out. This is deliberately unchanged: the owner card and the registry
    // both require the joint norm to remain the default.
    public static KnnVectorizationPolicy JointL2V1 { get; } = new(JointL2PolicyId, false);

    // The balanced scale, available only when a caller names it. Each live channel
    // is pre-scaled to length one over the square root of two, after which the
    // unchanged joint step leaves exactly one half of the energy to each of the
    // two live channels, the whole length to a single live channel, and zero to an
    // input that has no channel at all.
    public static KnnVectorizationPolicy BalancedHalvesV1 { get; } = new(BalancedHalvesPolicyId, true);

    // The name of this policy, as it is written into the trained manifest.
    public string PolicyId { get; }

    // Whether each channel is brought to its own scale before the joint norm.
    // Visible to the unit in this assembly and to the test assembly, so a check
    // can state which of the two named versions it is measuring.
    internal bool NormalisesChannelsSeparately { get; }

    // Resolve a policy reference that a caller may have left unset.
    //
    // A missing policy is NOT an error and NOT a new behaviour: it is the
    // historical scale. Every training entry that existed before this type routes
    // through here, so the absence of a choice can only ever mean the legacy
    // numbers, never the balanced ones.
    internal static KnnVectorizationPolicy ResolveOrLegacy(KnnVectorizationPolicy? requested) =>
        requested ?? JointL2V1;
}
