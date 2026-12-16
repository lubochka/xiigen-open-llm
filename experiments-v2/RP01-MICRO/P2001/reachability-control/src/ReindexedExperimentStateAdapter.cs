// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Text.Json;
using AgentInfrastructure;
using Tokenizer;
using P2001;
using HnswIndex = P2001.SeededHnswIndex;

/// <summary>
/// A new diagnostic adapter of the restoration for the experiment about protecting edges.
///
/// Why it exists. The existing state adapter can only save and
/// honestly writes about itself "a restoration is not claimed". The ordinary training does not
/// suit this check for two reasons at once: it trains the vocabulary anew
/// (and the vocabulary must stay the same, otherwise there is nothing to compare) and rigidly
/// creates an index for eight neighbours, at which the pruning
/// does not fire a single time on eight nodes. Therefore here the state is raised from already
/// saved bytes, and the search structure is rebuilt on the same
/// frozen trained vectors with another number of neighbours.
///
/// What it does not do. It does not train the vocabulary, does not change a single trained number,
/// does not replace the number of neighbours in the old saved file of the structure
/// and does not pass itself off as the standard restoration of the product.
/// </summary>
public sealed partial class KnnLogicalUnit<TInput, TOutput>
{
    /// <summary>
    /// Raises the saved trained state and builds anew only the search
    /// structure: the same vectors, the same order, another number of neighbours.
    /// </summary>
    public static OperationResult<KnnLogicalUnit<TInput, TOutput>> RestoreReindexedExperimentState(
        string trainedStateRoot,
        IReadOnlyList<string> savedIds,
        IReadOnlyList<float[]> savedVectors,
        Func<TInput, string> textSelector,
        bool protectEdges,
        int m,
        int efConstruction,
        int efSearch,
        int seed)
    {
        // The input is checked before any building: a half-made structure does not go out.
        if (string.IsNullOrWhiteSpace(trainedStateRoot) || !Directory.Exists(trainedStateRoot))
            return Fail("Сохранённое состояние не найдено.", "RESTORE_STATE_ROOT_MISSING");
        if (textSelector is null)
            return Fail("Нужен тот же отборщик текста, что и при обучении.", "RESTORE_TEXT_SELECTOR_REQUIRED");
        if (savedIds is null || savedVectors is null || savedIds.Count == 0 || savedIds.Count != savedVectors.Count)
            return Fail("Списки обозначений и векторов обязаны быть непустыми и одной длины.", "RESTORE_VECTOR_INPUT_INVALID");

        var tokenizerPath = Path.Combine(trainedStateRoot, "tokenizer.json");
        var statePath = Path.Combine(trainedStateRoot, "state.json");
        if (!File.Exists(tokenizerPath) || !File.Exists(statePath))
            return Fail("В сохранённом состоянии нет словаря или описания состояния.", "RESTORE_STATE_FILES_MISSING");

        try
        {
            // The vocabulary is taken as it is: it is not trained anew.
            var tokenizer = BpeTokenizer.Load(tokenizerPath);

            using var state = JsonDocument.Parse(File.ReadAllBytes(statePath));
            var root = state.RootElement;
            var unitId = root.GetProperty("UnitId").GetString() ?? string.Empty;
            var unitRole = root.GetProperty("Role").GetString() ?? string.Empty;
            var domainTag = root.GetProperty("Domain").GetString() ?? string.Empty;
            var dimensions = root.GetProperty("Dimensions").GetInt32();
            var k = root.GetProperty("K").GetInt32();
            var confidenceFloor = root.GetProperty("ConfidenceFloor").GetDouble();

            // The mapping "designation → example and answer" is copied from the saved state.
            var savedExamples = new List<LogicalKnnTrainingExample<TInput, TOutput>>();
            foreach (var element in root.GetProperty("Examples").EnumerateArray())
            {
                var example = element.Deserialize<LogicalKnnTrainingExample<TInput, TOutput>>(ExampleJson);
                if (example is null || string.IsNullOrWhiteSpace(example.ExampleId))
                    return Fail("Сохранённый пример не читается или не имеет обозначения.", "RESTORE_EXAMPLE_INVALID");
                savedExamples.Add(example with { ExampleId = example.ExampleId.Trim() });
            }

            if (savedExamples.Count != savedIds.Count)
                return Fail("Число сохранённых примеров не совпало с числом переданных векторов.", "RESTORE_EXAMPLE_COUNT_MISMATCH");

            // The order must match designation for designation: this is the same set and not a similar one.
            for (var index = 0; index < savedIds.Count; index++)
            {
                if (!string.Equals(savedExamples[index].ExampleId, savedIds[index]?.Trim(), StringComparison.Ordinal))
                    return Fail($"Порядок обозначений разошёлся на месте {index}.", "RESTORE_ID_ORDER_MISMATCH");
                if (savedVectors[index] is null || savedVectors[index].Length != dimensions)
                    return Fail($"Вектор на месте {index} не той ширины, что записана в состоянии.", "RESTORE_VECTOR_WIDTH_MISMATCH");
            }

            var exampleMap = new Dictionary<string, LogicalKnnTrainingExample<TInput, TOutput>>(StringComparer.Ordinal);
            foreach (var example in savedExamples)
                if (!exampleMap.TryAdd(example.ExampleId, example))
                    return Fail($"Обозначение {example.ExampleId} встречается дважды.", "RESTORE_DUPLICATE_EXAMPLE_ID");

            // The structure is built anew exactly on the frozen trained vectors.
            // A copy of the array is needed so that a foreign edit from outside does not change the memory of the experiment.
            var index0 = new HnswIndex(m: m, efConstruction: efConstruction, efSearch: efSearch, seed: seed, protectEdges: protectEdges);
            for (var position = 0; position < savedIds.Count; position++)
            {
                index0.Add([.. savedVectors[position]], savedExamples[position].ExampleId);
                ActiveProbe.IndexAddsCompleted++; // It is counted as a restoration and not as a lesson.
            }

            // The passport of the saved state is carried over, but the kind of the structure is named honestly.
            var savedManifest = root.GetProperty("Manifest").Deserialize<LogicalKnnModelManifest>(ExampleJson);
            var manifest = savedManifest is null
                ? new LogicalKnnModelManifest(unitId, unitRole, domainTag, exampleMap.Count, dimensions, k,
                    confidenceFloor, 0d, 0L, "01.Tokenizer:BpeTokenizer",
                    $"P2001.SeededHnswIndex(reindexed m={m})", ["restore-reindexed-diagnostic-adapter"])
                : savedManifest with
                {
                    VectorIndexKind = $"{savedManifest.VectorIndexKind} (перестроена заново, число соседей {m})",
                    TrainingTimeMs = 0d,
                    ManagedAllocationBytes = 0L,
                    IngredientIds = [.. savedManifest.IngredientIds, "restore-reindexed-diagnostic-adapter"]
                };

            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Ok(new KnnLogicalUnit<TInput, TOutput>(
                unitId, unitRole, domainTag, tokenizer, index0, exampleMap, textSelector,
                dimensions, k, confidenceFloor, manifest));
        }
        catch (Exception exception)
        {
            return Fail(exception.Message, "RESTORE_REINDEXED_STATE_FAILED");
        }
    }

    /// <summary>
    /// Saves ONLY the rebuilt search structure into the directory of this control
    /// so that its size in bytes is measured and not declared. The saved state
    /// of the original experiment is not touched by this.
    /// </summary>
    public void SaveRebuiltIndex(string path) => _index.Save(path);

    // The same reading settings that the experiment used when writing the state.
    private static readonly JsonSerializerOptions ExampleJson = new() { IncludeFields = true };

    private static OperationResult<KnnLogicalUnit<TInput, TOutput>> Fail(string message, string code)
        => OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(message, code);
}
