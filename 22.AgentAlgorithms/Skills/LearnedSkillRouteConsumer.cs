// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Normal skill-route consumer.
//
// What it does, in plain terms. A request arrives with metadata. If it contains
// a trained router's answer and names the selected model and domain,
// the consumer verifies that the answer is valid specifically for them, and only then
// allows it into skill selection. Without an answer, skill selection behaves as
// before. If an answer exists but is invalid, the consumer REPORTS REFUSAL:
// it returns the previous skill list and separately reports the reason code. The previous
// list returned on refusal is not called a training result.
//
// Why this logic lives here rather than in the adapter node. Skill selection and loading
// belong to product-core logic. The product node only forwards request metadata and
// records the consumer's response in it, keeping the node thin.
namespace AgentAlgorithms.Skills;

// Result of one skill selection by the normal consumer: selected skills, whether it
// fell back to mandatory skills, whether the learned term was applied, and the refusal code.
// An empty refusal code means "no refusal occurred."
public sealed record LearnedSkillRouteSelection(
    IReadOnlyList<SkillTriggerLibrary.SkillTrigger> Skills,
    bool IsFallback,
    bool LearnedSignalApplied,
    string RefusalCode);

// Normal consumer: request metadata -> signal validation -> skill selection.
public static class LearnedSkillRouteConsumer
{
    // Perform one normal skill selection using a request and its metadata.
    public static LearnedSkillRouteSelection Select(
        SkillRetriever retriever,
        string taskDescription,
        IReadOnlyDictionary<string, object>? metadata,
        int? expectedCategory = null)
    {
        // The consumer cannot exist without skill retrieval: this is a caller defect.
        ArgumentNullException.ThrowIfNull(retriever);

        // Read the learned signal from request metadata; its absence is valid.
        var learnedSignal = ReadLearnedSignal(metadata);

        // Read the selected model and domain using the same rule.
        var routeConfiguration = ReadConfiguration(metadata);

        // Bind the signal to the selected configuration BEFORE returning the skill list.
        var binding = LearnedSkillRouteSignalBinder.Bind(learnedSignal, routeConfiguration);

        // Only a successfully bound signal is allowed; rejected signals do not enter selection.
        var acceptedSignal = binding.IsSuccess ? binding.Value : null;

        // Preserve the refusal code so the consumer can report it rather than remain silent.
        var refusalCode = binding.IsSuccess ? string.Empty : binding.ErrorCode;

        // Pass the configuration alongside the signal; otherwise skill selection could not verify the binding.
        var retrieval = retriever.Retrieve(
            taskDescription,
            expectedCategory,
            acceptedSignal,
            acceptedSignal is null ? null : routeConfiguration);

        // The result names both the selected skills and a truthful flag indicating whether the learned term was applied.
        return new LearnedSkillRouteSelection(
            retrieval.Skills,
            retrieval.IsFallback,
            acceptedSignal is not null,
            refusalCode);
    }

    // Read a typed trained-router signal from request metadata.
    // A missing key or a value of another type means "no signal," not an error:
    // the normal path without a learned term remains valid.
    public static LearnedSkillRouteSignal? ReadLearnedSignal(IReadOnlyDictionary<string, object>? metadata)
    {
        // Without request metadata, there is nothing to read.
        if (metadata is null)
            return null;

        // The key may be absent: this is the normal default case.
        if (!metadata.TryGetValue(LearnedSkillRouteSignalBinder.SignalMetadataKey, out var value))
            return null;

        // Accept the value only when it is actually a typed signal.
        return value as LearnedSkillRouteSignal;
    }

    // Read the selected model and domain from request metadata using the same rule.
    public static SkillRouteConfiguration? ReadConfiguration(IReadOnlyDictionary<string, object>? metadata)
    {
        // Without request metadata, there is nothing to read.
        if (metadata is null)
            return null;

        // The key may be absent: this is the normal default case.
        if (!metadata.TryGetValue(LearnedSkillRouteSignalBinder.ConfigurationMetadataKey, out var value))
            return null;

        // Accept the value only when it is actually a typed configuration.
        return value as SkillRouteConfiguration;
    }
}
