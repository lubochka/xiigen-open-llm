// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P0501Experiment;

// Reads the paid P0501 result and exercises the live builder. No model dependency.
internal static class P0501AuditCorrectionR29
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    internal static int Run(string resultRoot)
    {
        var destination = Path.Combine(resultRoot, "audit-correction-r29");
        if (Directory.Exists(destination)) throw new IOException("R29_OUTPUT_ALREADY_EXISTS");
        using var claim = new FileStream(Path.Combine(resultRoot, "audit-correction-r29.claim"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var before = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "before.json")));
        using var after = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "after.json")));
        using var arms = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "arms.json")));
        using var status = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "status.json")));
        P0501PanelReading[] Panel(JsonElement rows) => rows.EnumerateArray().Select(row => new P0501PanelReading
        {
            RowId = row.GetProperty("Id").GetString()!, Kind = row.GetProperty("Kind").GetString()!,
            Gold = row.GetProperty("Gold").EnumerateArray().Select(x => x.GetString()!).ToArray(),
            ProducedRaw = row.GetProperty("ProducedRaw").GetString()!, FullReaderCorrect = row.GetProperty("Correct").GetBoolean()
        }).ToArray();
        var saved = new Dictionary<string, P0501ArmReadings>(StringComparer.Ordinal);
        foreach (var name in new[] { "A", "B" })
        {
            var key = "arm_" + name.ToLowerInvariant();
            var arm = arms.RootElement.GetProperty(key);
            saved[name] = new P0501ArmReadings
            {
                Before = Panel(before.RootElement.GetProperty(key)), After = Panel(after.RootElement.GetProperty(key).GetProperty("rows")),
                CompletedUpdates = arm.GetProperty("step_records").GetArrayLength(),
                WeightsSha256Before = before.RootElement.GetProperty("weights_sha256").GetString()!,
                WeightsSha256After = arm.GetProperty("weights_sha256_after").GetString()!,
                NamedWeightShiftMaxAbsolute = arm.GetProperty("max_absolute_weight_delta").GetDouble()
            };
        }
        var receipt = P0501LearningQualificationReport.Build("P05-PRIMARY-01", status.RootElement.GetProperty("execution_status").GetString()!, saved, 4);
        var controls = Controls(saved);
        if (controls.Count != 8 || controls.Any(x => !x.Passed)) throw new InvalidOperationException("R29_SEMANTIC_CONTROL_FAILED");
        Directory.CreateDirectory(destination);
        WriteNew(Path.Combine(destination, "corrected-receipt.json"), JsonSerializer.Serialize(receipt, Json));
        WriteNew(Path.Combine(destination, "semantic-controls.json"), JsonSerializer.Serialize(new
        {
            model_calls = 0, optimizer_updates = 0, controls_are_synthetic_builder_inputs = true,
            builder = "P0501/src/P0501LearningQualificationReport.cs", controls
        }, Json));
        WriteNew(Path.Combine(destination, "report.md"), $"# P05: целостность квитанции исправлена\n\n" +
            $"По сохранённым данным выполнены {receipt.CompletedUpdates} обновлений прежнего опыта. Полный reader остаётся 0/8 до и после; учебная цель {receipt.LearningGoal}.\n\n" +
            "Восемь семантических контролей вызвали действующий построитель: дубликат, потерянный ID, Kind, gold, перестановка, 0 updates, PARTIAL и потеря умения 1→0. Все восемь прошли. Это проверка квитанции, не новый опыт обучения. Обращений к модели и новых updates: 0.\n\n" +
            "Поля исполнения, фактического обучения, целостности панели, квалификации, гипотезы и допуска переноса разделены. Старые raw и audit-correction-79 не перезаписаны. Полная учебная цель остаётся открытой для P05Q01.\n");
        Console.WriteLine($"R29: 8/8 semantic controls; old updates={receipt.CompletedUpdates}; goal={receipt.LearningGoal}; model calls=0.");
        return 0;
    }

    private sealed record Control(string Id, bool Passed, string Observed);
    private static List<Control> Controls(Dictionary<string, P0501ArmReadings> saved)
    {
        var result = new List<Control>();
        var source = saved["A"];
        Dictionary<string, P0501ArmReadings> Two(P0501ArmReadings arm) => new(StringComparer.Ordinal) { ["A"] = arm, ["B"] = arm };
        void Refuses(string id, P0501PanelReading[] after, string expected)
        {
            try { P0501LearningQualificationReport.Build("SYNTHETIC-R29", "TERMINAL_OK", Two(source with { After = after }), 4); result.Add(new(id, false, "ACCEPTED")); }
            catch (InvalidOperationException error) { result.Add(new(id, error.Message.StartsWith(expected, StringComparison.Ordinal), error.Message)); }
        }
        var duplicate = source.After.ToArray(); duplicate[1] = duplicate[0];
        Refuses("duplicate-after-id", duplicate, "P0501_QUALIFICATION_DUPLICATE_ROW");
        var missing = source.After.ToArray(); missing[1] = missing[1] with { RowId = "UNEXPECTED-ID" };
        Refuses("lost-id-same-count", missing, "P0501_QUALIFICATION_ROW_SET_DIFFERS");
        var kind = source.After.ToArray(); kind[0] = kind[0] with { Kind = "экзамен" };
        Refuses("changed-kind", kind, "P0501_QUALIFICATION_KIND_DIFFERS");
        var gold = source.After.ToArray(); gold[0] = gold[0] with { Gold = ["wrong-gold"] };
        Refuses("changed-gold", gold, "P0501_QUALIFICATION_GOLD_DIFFERS");
        var original = P0501LearningQualificationReport.Build("SYNTHETIC-R29", "TERMINAL_OK", Two(source), 4);
        var reordered = P0501LearningQualificationReport.Build("SYNTHETIC-R29", "TERMINAL_OK", Two(source with { After = source.After.Reverse().ToArray() }), 4);
        result.Add(new("row-permutation", original.LearningValidity == reordered.LearningValidity && reordered.Arms.All(x => x.Groups.Sum(g => g.CorrectAfter) == 0), reordered.LearningValidity));
        var correct = source.Before.Select(row => row with { FullReaderCorrect = true, ProducedRaw = row.Gold[0] }).ToArray();
        var known = source with { Before = correct, After = correct, CompletedUpdates = 4 };
        var zero = P0501LearningQualificationReport.Build("SYNTHETIC-R29", "TERMINAL_OK", Two(known with { CompletedUpdates = 0 }), 4);
        result.Add(new("correct-with-zero-updates", !zero.RealTrainingPerformed && zero.LearningGoal == "OPEN" && !zero.RequiredTrainingCompleted, zero.LearningValidity));
        var partial = P0501LearningQualificationReport.Build("SYNTHETIC-R29", "PARTIAL", Two(known), 4);
        result.Add(new("correct-with-partial-execution", partial.LearningGoal == "OPEN" && !partial.ExecutionComplete, partial.LearningValidity));
        var oneBefore = source.Before.Select((row, i) => row with { FullReaderCorrect = i == 0, ProducedRaw = i == 0 ? row.Gold[0] : row.ProducedRaw }).ToArray();
        var regression = P0501LearningQualificationReport.Build("SYNTHETIC-R29", "TERMINAL_OK", Two(source with { Before = oneBefore, CompletedUpdates = 4 }), 4);
        result.Add(new("learned-regression-one-to-zero", regression.LearningValidity == "VALID_FOR_NAMED_UNIT" && regression.LearningGoal == "OPEN" && regression.ExecutionComplete && regression.RequiredTrainingCompleted && regression.Arms.All(x => x.Groups.Sum(g => g.CorrectAfter) == 0), regression.LearningValidity + "; goal=" + regression.LearningGoal));
        return result;
    }

    private static void WriteNew(string path, string content)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false)); writer.Write(content);
    }
}
