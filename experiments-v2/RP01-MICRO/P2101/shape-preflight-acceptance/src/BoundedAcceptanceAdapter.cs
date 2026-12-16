// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

/// <summary>
/// A bounded admission adapter for the experiment about the preliminary shape check.
///
/// Why it exists. The original experiment proved only half of the contract: the protection
/// rejects a wrong input. The second half, that it lets a right input
/// through, was not checked at all, and a protection that rejects everything in a row
/// would pass the original experiment completely. Here exactly what is needed to
/// check the admission is added: the addition of a right vector under a new designation and
/// the carry-over of the mapping "designation → example and answer" AFTER a successful
/// addition, plus an independent typed reading back.
///
/// What it does not do. It does not train the vocabulary, does not teach, does not change the rule of the choice
/// at equal distances and does not touch the protection itself: that stays the product
/// factor of the experiment as the original host recorded it.
/// </summary>
public sealed partial class KnnLogicalUnit<TInput, TOutput>
{
    /// <summary>
    /// Adds a vector under a new designation and only AFTER a successful addition
    /// puts into the mapping a copy of the saved example under the same new
    /// designation. One addition into the structure is not enough for the module:
    /// without a record in the mapping the module could not answer with this designation.
    /// </summary>
    public void AddVectorAndCloneExample(float[] vector, string newExampleId, string sourceExampleId)
    {
        if (!_examples.TryGetValue(sourceExampleId, out var source))
            throw new InvalidOperationException($"SOURCE_EXAMPLE_MISSING: {sourceExampleId}");
        if (_examples.ContainsKey(newExampleId))
            throw new InvalidOperationException($"NEW_EXAMPLE_ID_ALREADY_PRESENT: {newExampleId}");

        // First the structure. If the protection refuses, the exception will go up and
        // the mapping will stay untouched: a half-made record does not arise.
        _index.Add(vector, newExampleId);

        // A copy of the saved example under a new designation: the answer and the labels are the same.
        _examples[newExampleId] = source with { ExampleId = newExampleId };
    }

    /// <summary>An independent typed reading back: whether there is such a designation and what is in it.</summary>
    public LogicalKnnTrainingExample<TInput, TOutput>? ReadExample(string exampleId)
        => _examples.TryGetValue(exampleId, out var example) ? example : null;

    /// <summary>How many designations the mapping of the module knows (not the search structure).</summary>
    public int MappingCount => _examples.Count;

    /// <summary>
    /// One search over the structure with the given width: it is needed exactly to check that
    /// the new designation is really present among the results.
    /// </summary>
    public (string Id, float Score)[] SearchIndexForMembership(float[] query, int topK, int efSearch)
    {
        _index.SetEfSearch(efSearch);
        return [.. _index.Search(query, topK).Select(hit => (hit.id, hit.score))];
    }

    /// <summary>
    /// A one-time control "reject everything": the expected width is set to one
    /// that no vector can have. The protection itself does not change at that,
    /// only its setting inside this control changes.
    /// </summary>
    public void ConfigureRejectEverythingControl()
    {
        _index.GuardIngress = true;
        _index.ExpectedDimensions = -1;
    }
}
