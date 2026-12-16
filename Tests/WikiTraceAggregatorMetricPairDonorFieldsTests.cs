// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Text.Json;
using ContinuousLearning;
using ProjectWikiDomain;
using Xunit.Abstractions;

// A test of the transfer of an experiment's finding about the loss of a training pair's content.
//
// In human terms. The pipeline that trains the summary of traces takes a ready training pair
// (the original trace, a right summary, a wrong summary) and turns it into
// a measurement row on which the preference model trains. The converter
// read only the number and the kind of the defect from the pair, so all the lessons with the same
// kind of the defect became byte for byte one and the same row: different original
// situations merged into one task even before the splitting into tokens.
//
// These tests go through the real product path: a real
// pipeline is launched, and then the rows are read that the real measurement module itself
// saved to disk. There are neither stubs nor a repetition of the converter's logic here.
public sealed class WikiTraceAggregatorMetricPairDonorFieldsTests : IDisposable
{
    // The batch number is the same as in the existing test of the pipeline: this way
    // the comparison with its behaviour stays honest.
    private const string BatchId = "wiki-trace-aggregator-batch-001";

    // The default tokenization settings of the product measurement module
    // (the vocabulary size 2048, the context length 192). The distinguishability of the lessons through the eyes
    // of the model is checked precisely on the product values and not on reduced ones.
    private const int ProductionVocabSize = 2048;
    private const int ProductionContextLen = 192;

    private readonly ITestOutputHelper _output;

    // A separate temporary directory for each run: the results of others are not touched.
    private readonly string _artifactRoot = Path.Combine(
        Path.GetTempPath(),
        $"wiki-trace-donor-fields-{Guid.NewGuid():N}");

    public WikiTraceAggregatorMetricPairDonorFieldsTests(ITestOutputHelper output)
    {
        _output = output;
    }

    public void Dispose()
    {
        // The temporary surface is deleted right after the test.
        if (Directory.Exists(_artifactRoot))
            Directory.Delete(_artifactRoot, recursive: true);
    }

    [Fact]
    public async Task WikiTraceAggregatorMetricRows_CarryTraceChosenAndRejectedOfEachPair()
    {
        // A fast real run: one epoch is needed only so that the product
        // measurement module itself writes the rows to disk. Not a single assertion below
        // depends on the accuracy of the training, so the run can be kept short.
        var runner = new ProjectWikiDpoMetricRunner(
            CreateProjectWikiLegalTeacherAdmissionAuthority(),
            epochCount: 1,
            learningRate: 5e-2f,
            vocabSize: 256,
            contextLen: 16,
            hiddenDim: 16,
            numLayers: 1,
            numHeads: 4,
            numKvHeads: 1,
            ffnHiddenDim: 32,
            deterministicFreshInitialization: true);

        var result = await new WikiTraceAggregatorTrainingPipeline(dpoMetricRunner: runner)
            .RunOneBatchAsync(_artifactRoot, BatchId, "https://models.local");

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.NotNull(result.Value!.DpoMetrics);
        var metrics = result.Value.DpoMetrics!;

        // The original pairs are taken right from the result of the pipeline: these are exactly the
        // objects that the converter received as its input.
        var donorPairs = result.Value.TrainingBatch.Pairs
            .Concat(result.Value.HeldOutBatch.Pairs)
            .ToDictionary(pair => pair.PairId, StringComparer.Ordinal);
        var trainingPairIds = result.Value.TrainingBatch.Pairs
            .Select(pair => pair.PairId)
            .ToHashSet(StringComparer.Ordinal);

        // The measurement rows are read from the file that the measurement module itself wrote.
        var persistedRows = ReadPersistedRows(metrics.SourcePath);
        Assert.Equal(100, persistedRows.Count);

        // The kind of the defect restored by the product code is read from its own
        // diagnostics file: this shows that the tag of the wrong answer is intact.
        var persistedRejectedTypes = ReadPersistedRejectedTypes(metrics.PairDiagnosticsPath);

        var violations = new List<string>();

        // Condition 1. Each of the three substantive fields of the pair must
        // actually take part in the corresponding field of the measurement row.
        var rowsMissingTrace = 0;
        var rowsMissingChosen = 0;
        var rowsMissingRejected = 0;
        foreach (var row in persistedRows)
        {
            if (!donorPairs.TryGetValue(row.PairId, out var pair))
            {
                violations.Add($"строка измерения {row.PairId} не сопоставлена ни одной исходной паре");
                continue;
            }

            if (!row.Prompt.Contains(pair.A, StringComparison.Ordinal))
                rowsMissingTrace++;
            if (!row.Chosen.Contains(pair.Chosen, StringComparison.Ordinal))
                rowsMissingChosen++;
            if (!row.Rejected.Contains(pair.Rejected, StringComparison.Ordinal))
                rowsMissingRejected++;
        }

        _output.WriteLine($"строк измерения всего: {persistedRows.Count}");
        _output.WriteLine($"строк без исходного следа пары: {rowsMissingTrace}");
        _output.WriteLine($"строк без правильной сводки пары: {rowsMissingChosen}");
        _output.WriteLine($"строк без неправильной сводки пары: {rowsMissingRejected}");

        if (rowsMissingTrace > 0)
            violations.Add($"исходный след пары отсутствует в запросе у {rowsMissingTrace} из {persistedRows.Count} строк");
        if (rowsMissingChosen > 0)
            violations.Add($"правильная сводка пары отсутствует в принятом ответе у {rowsMissingChosen} из {persistedRows.Count} строк");
        if (rowsMissingRejected > 0)
            violations.Add($"неправильная сводка пары отсутствует в отклонённом ответе у {rowsMissingRejected} из {persistedRows.Count} строк");

        // Condition 2. Lessons with the same kind of the defect but a different original
        // trace must give DIFFERENT measurement rows.
        var groups = persistedRows
            .Where(row => donorPairs.ContainsKey(row.PairId))
            .GroupBy(row => donorPairs[row.PairId].RejectedType, StringComparer.Ordinal)
            .ToArray();
        var collapsedGroups = 0;
        var comparedGroups = 0;
        foreach (var group in groups)
        {
            var rows = group.ToArray();
            // The precondition of the proof: the original traces inside a group must
            // differ, otherwise the comparison would prove nothing.
            var distinctTraces = rows
                .Select(row => donorPairs[row.PairId].A)
                .Distinct(StringComparer.Ordinal)
                .Count();
            if (rows.Length < 2 || distinctTraces < 2)
                continue;

            comparedGroups++;
            var distinctRows = rows
                .Select(row => $"{row.Prompt}\u001f{row.Chosen}\u001f{row.Rejected}")
                .Distinct(StringComparer.Ordinal)
                .Count();
            // The boundary of the comparison is the number of DIFFERENT original traces in the group and not
            // the number of lessons: the creator of the pairs itself repeats one and the same trace,
            // because the training part and the check part overlap in common
            // units. The converter cannot and must not give more distinct rows than there are
            // distinct traces; what is checked is precisely the absence of sticking together:
            // there must be a measurement row of its own for each distinct trace.
            if (distinctRows < distinctTraces)
            {
                collapsedGroups++;
                violations.Add(
                    $"вид дефекта {group.Key}: уроков {rows.Length} с {distinctTraces} разными исходными следами; " +
                    $"ожидалось различных строк измерения столько же, сколько разных следов ({distinctTraces}), " +
                    $"получено {distinctRows}");
            }
        }

        _output.WriteLine($"групп одного вида дефекта сравнено: {comparedGroups}; групп со слипшимися строками: {collapsedGroups}");

        // Condition 3. The admission conditions of the measurement rows are still fulfilled:
        // the tag of the wrong answer is in place, the sides do not match, and
        // the product code still restores the exact kind of the defect.
        var rowsWithoutWrongMarker = persistedRows
            .Count(row => !row.Rejected.Contains("[WRONG:", StringComparison.Ordinal));
        var rowsWithEqualSides = persistedRows
            .Count(row => string.Equals(row.Chosen.Trim(), row.Rejected.Trim(), StringComparison.Ordinal));
        var rowsWithWrongDefectType = persistedRows.Count(row =>
            donorPairs.ContainsKey(row.PairId) &&
            persistedRejectedTypes.TryGetValue(row.PairId, out var recovered) &&
            !string.Equals(recovered, donorPairs[row.PairId].RejectedType, StringComparison.Ordinal));

        _output.WriteLine($"строк без пометки неправильного ответа: {rowsWithoutWrongMarker}");
        _output.WriteLine($"строк, где обе стороны совпали: {rowsWithEqualSides}");
        _output.WriteLine($"строк с неверно восстановленным видом дефекта: {rowsWithWrongDefectType}");

        if (rowsWithoutWrongMarker > 0)
            violations.Add($"пометка неправильного ответа потеряна у {rowsWithoutWrongMarker} строк");
        if (rowsWithEqualSides > 0)
            violations.Add($"принятый и отклонённый ответы совпали у {rowsWithEqualSides} строк");
        if (rowsWithWrongDefectType > 0)
            violations.Add($"вид дефекта восстановлен неверно у {rowsWithWrongDefectType} строк");

        // Condition 4. The measured consequence from the experiment: through the eyes of the model the lessons must
        // stop being one and the same task. As long as the converter reads
        // only the kind of the defect, the number of distinguishable vectors EQUALS the number of kinds
        // of the defect. After the repair there must become more distinguishable vectors.
        var trainingRows = persistedRows
            .Where(row => trainingPairIds.Contains(row.PairId))
            .ToArray();
        var distinctDefectTypes = trainingRows
            .Select(row => donorPairs[row.PairId].RejectedType)
            .Distinct(StringComparer.Ordinal)
            .Count();
        var distinctModelVectors = trainingRows
            .Select(ModelVisibleVectorKey)
            .Distinct(StringComparer.Ordinal)
            .Count();

        _output.WriteLine(
            $"уроков обучения: {trainingRows.Length}; видов дефекта: {distinctDefectTypes}; " +
            $"различимых векторов глазами модели: {distinctModelVectors}");

        if (distinctModelVectors <= distinctDefectTypes)
        {
            violations.Add(
                $"глазами модели уроки всё ещё слиты: уроков {trainingRows.Length}, видов дефекта {distinctDefectTypes}, " +
                $"различимых векторов {distinctModelVectors}; ожидалось больше, чем видов дефекта");
        }

        Assert.True(
            violations.Count == 0,
            "Строка измерения обязана нести все три содержательных поля исходной пары и различать уроки:" +
            Environment.NewLine +
            string.Join(Environment.NewLine, violations.Select((text, index) => $"{index + 1}. {text}")));
    }

    // The key of the model's view of a row: the real product tokenization
    // through the entry point of the measurement module that the existing
    // admission tests also use. A match of the keys means that for the model this is one lesson.
    private static string ModelVisibleVectorKey(PersistedMetricRow row)
    {
        var batch = ProjectWikiDpoMetricRunner.BuildTrainingBatchPreviewForTesting(
            new ProjectWikiDpoMetricPair(row.PairId, row.Prompt, row.Chosen, row.Rejected),
            ProductionVocabSize,
            ProductionContextLen);
        return string.Join(",", batch.ChosenIds.Data) +
               "|" + string.Join(",", batch.RejectedIds.Data) +
               "|" + string.Join(",", batch.ChosenMask.Data) +
               "|" + string.Join(",", batch.RejectedMask.Data);
    }

    // Reading the measurement rows from the file written by the product measurement module.
    private static List<PersistedMetricRow> ReadPersistedRows(string sourcePath)
    {
        var rows = new List<PersistedMetricRow>();
        foreach (var line in File.ReadAllLines(sourcePath))
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            rows.Add(new PersistedMetricRow(
                root.GetProperty("id").GetString()!,
                root.GetProperty("prompt").GetString()!,
                root.GetProperty("chosen").GetString()!,
                root.GetProperty("rejected").GetString()!));
        }

        return rows;
    }

    // The kind of the defect that the product code restored itself and wrote to the diagnostics.
    private static Dictionary<string, string> ReadPersistedRejectedTypes(string diagnosticsPath)
    {
        var types = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadAllLines(diagnosticsPath))
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            types[root.GetProperty("pairId").GetString()!] =
                root.GetProperty("rejectedType").GetString()!;
        }

        return types;
    }

    // The teacher's admission for the measurement module: the same assembly as in the existing
    // tests of this module, otherwise the run refuses even before the training.
    private static ServerOwnedLegalTrainingTeacherAdmissionAuthority
        CreateProjectWikiLegalTeacherAdmissionAuthority()
    {
        var configuration = ContinuousLearningTp1DpoConfiguration.Create(
            "qwen3.5:9b",
            new string('d', 64),
            new string('c', 64),
            LegalTrainingTeacherAdmissionAuthority.MaxBatchRows,
            $"sha256:{new string('a', 64)}",
            $"sha256:{new string('b', 64)}",
            Enumerable.Range(1, 32)
                .Select(static value => checked((byte)value))
                .ToArray());
        if (!configuration.IsSuccess || configuration.Value is null)
        {
            throw new InvalidOperationException(
                $"ProjectWiki legal-teacher test configuration admission failed: {configuration.ErrorCode}");
        }

        return ServerOwnedLegalTrainingTeacherAdmissionAuthority
            .IssueFromAdmittedConfiguration(
                configuration.Value,
                static () => true);
    }

    // One saved measurement row in human names of the fields.
    private sealed record PersistedMetricRow(
        string PairId,
        string Prompt,
        string Chosen,
        string Rejected);
}
