// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// A separate post-processor next to the host of experiment P05-PRIMARY-01.
//
// It does NOT launch the experiment. It reads the raw data of the past attempt already saved
// and writes a CORRECTED receipt into a NEW directory
// results/attempt-0001/audit-correction-79/. The former before.json, arms.json,
// after.json, metrics.json, status.json, report.md and the logs are not
// overwritten and not deleted: their content fingerprints (SHA-256, Secure
// Hash Algorithm 256, a content fingerprint) are taken before the write and again
// after the write, and both sets are put into the new directory as evidence.
//
// The budget of this post-processor is strict: 0 calls to the model, 0 optimizer
// updates. There is neither training, nor generation, nor restoration of weights here.
//
// The file belongs to the host of the experiment and goes under the relaxation for experiments: there is no
// product OperationResult here, a refusal is expressed by an exception, as in the whole host.

using System.Security.Cryptography; // Needed for the content fingerprints of the former files.
using System.Text; // Needed for the UTF-8 (Unicode Transformation Format, 8-bit) encoding without a byte order mark.
using System.Text.Json; // Needed to read the saved readings and to write the corrected receipt.

namespace P0501Experiment;

/// <summary>The correction of the receipt of a training already performed: only reading what is saved and writing into a new directory.</summary>
internal static class P0501AuditCorrection79Postprocess
{
    /// <summary>The name of the mode by which this post-processor is called from the host's entry point.</summary>
    internal const string ModeName = "audit-correction-79";

    /// <summary>The name of the new correction directory: the former files of the attempt stay untouched next to it.</summary>
    internal const string OutputDirectoryName = "audit-correction-79";

    /// <summary>The former files of the attempt that must stay the same byte for byte.</summary>
    private static readonly string[] PreservedFiles =
        ["before.json", "arms.json", "after.json", "metrics.json", "status.json", "report.md", "run.log", "build.log", "head.txt"];

    /// <summary>The names of the states for which the former single-character reader is restored.</summary>
    private const string StateStart = "S0-СТАРТ"; // The saved start before any update.
    private const string StateArmAfterA = "A4-ПОСЛЕ-ЧЕТЫРЁХ-ОБНОВЛЕНИЙ-ПЛЕЧА-A"; // The end of the training of arm A.
    private const string StateArmAfterB = "B4-ПОСЛЕ-ЧЕТЫРЁХ-ОБНОВЛЕНИЙ-ПЛЕЧА-B"; // The end of the training of arm B.

    /// <summary>The common writing settings: a readable indent, as in all the readings of the experiment.</summary>
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>Perform the correction of the receipt from the data of the given attempt already saved.</summary>
    internal static int Run(string resultRoot)
    {
        // Without the folder of the attempt there is nothing to correct: this is a refusal and not an empty result.
        if (!Directory.Exists(resultRoot))
            throw new DirectoryNotFoundException("P0501_CORRECTION_RESULT_ROOT_MISSING:" + resultRoot);

        // The fingerprints of the former files are taken BEFORE any write: this is the original state of the attempt.
        var digestsBefore = DigestPreservedFiles(resultRoot);

        // The saved readings are read as they are, not one file changes during the reading.
        using var before = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "before.json")));
        using var after = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "after.json")));
        using var arms = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "arms.json")));
        using var status = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "status.json")));

        // The outcome of the execution is taken from the former receipt: it stays the same and is not revised.
        var executionStatus = status.RootElement.GetProperty("execution_status").GetString()!;
        // The content fingerprint of the start's weights is common to both arms: both started from one point.
        var startDigest = before.RootElement.GetProperty("weights_sha256").GetString()!;

        // The readings of both arms are assembled into the form that the active builder accepts.
        var readings = new Dictionary<string, P0501ArmReadings>(StringComparer.Ordinal)
        {
            ["A"] = ReadArm(before.RootElement, after.RootElement, arms.RootElement, "arm_a", startDigest), // Arm A.
            ["B"] = ReadArm(before.RootElement, after.RootElement, arms.RootElement, "arm_b", startDigest) // Arm B.
        };

        // The corrected receipt is computed by the active builder and is not rewritten by hand.
        var receipt = P0501LearningQualificationReport.Build("P05-PRIMARY-01", executionStatus, readings);

        // The former single-character reader is restored from the same saved raw answers.
        var restoration = RestoreDonorReadings(before.RootElement, after.RootElement);

        // The new directory is created separately: not one former file gets into it or is moved.
        var outputRoot = Path.Combine(resultRoot, OutputDirectoryName);
        Directory.CreateDirectory(outputRoot);

        // The corrected receipt goes into the new directory as a separate file.
        WriteText(Path.Combine(outputRoot, "corrected-receipt.json"), JsonSerializer.Serialize(receipt, Json));
        // The restoration of the former reader goes as a separate file: this is a different claim.
        WriteText(Path.Combine(outputRoot, "single-character-reader-restoration.json"), JsonSerializer.Serialize(new
        {
            what_this_is = "восстановление ПРЕЖНЕГО однознакового читателя донора по уже сохранённым сырым ответам", // What this is.
            what_this_is_not = P0501LearningQualificationReport.SingleCharacterReaderBoundary, // What this is not.
            model_calls = 0, // There are no calls to the model.
            optimizer_updates = 0, // There are no optimizer updates.
            readings = restoration // The restored readings themselves.
        }, Json));

        // The fingerprints of the former files are taken AFTER the write: the match proves that they were not touched.
        var digestsAfter = DigestPreservedFiles(resultRoot);
        // Any divergence of the fingerprints would mean an overwrite of the former result: this is a refusal.
        foreach (var pair in digestsBefore)
            if (!string.Equals(pair.Value, digestsAfter[pair.Key], StringComparison.Ordinal))
                throw new InvalidOperationException("P0501_CORRECTION_OVERWROTE_PRESERVED_FILE:" + pair.Key);

        // Both sets of fingerprints are saved side by side as machine evidence that the files are intact.
        WriteText(Path.Combine(outputRoot, "preserved-source-digests.json"), JsonSerializer.Serialize(new
        {
            rule = "прежние файлы результата не перезаписываются и не удаляются; отпечатки содержимого сняты до и после записи исправления", // The rule.
            digests_before_correction = digestsBefore, // The fingerprints before the write.
            digests_after_correction = digestsAfter, // The fingerprints after the write.
            all_preserved_files_unchanged = true // Checked by the comparison above, otherwise there would be a refusal.
        }, Json));

        // The human explanation is put next to it: the receipt is read by the operator and not only by the machine.
        WriteText(Path.Combine(outputRoot, "README.md"), BuildHumanReadme(receipt, restoration));

        // A short human conclusion into the run log: what came out and where it lies.
        Console.WriteLine("P0501: исправленная квитанция записана в " + outputRoot);
        Console.WriteLine("P0501: годность учебного сравнения: " + receipt.LearningValidity);
        Console.WriteLine("P0501: учебная цель: " + receipt.LearningGoal);
        Console.WriteLine("P0501: обращений к модели 0, обновлений оптимизатора 0, прежние файлы не изменены");
        return 0; // The correction of the report is finished without refusals.
    }

    /// <summary>Assemble the readings of one arm from the saved files of the attempt.</summary>
    private static P0501ArmReadings ReadArm(
        JsonElement before, JsonElement after, JsonElement arms, string armProperty, string startDigest)
    {
        // The panel capture before the training lies in the start reading under the name of the arm.
        var beforeRows = ReadPanel(before.GetProperty(armProperty));
        // The panel capture after the training lies in the final reading of the same arm.
        var afterRows = ReadPanel(after.GetProperty(armProperty).GetProperty("rows"));
        // The description of the arm holds the receipts of all the performed training steps.
        var arm = arms.GetProperty(armProperty);
        return new P0501ArmReadings
        {
            Before = beforeRows, // The panel before the training.
            After = afterRows, // The panel after the training.
            CompletedUpdates = arm.GetProperty("step_records").GetArrayLength(), // The actual step receipts.
            WeightsSha256Before = startDigest, // The content fingerprint of the start's weights.
            WeightsSha256After = arm.GetProperty("weights_sha256_after").GetString()!, // The content fingerprint of the weights after.
            NamedWeightShiftMaxAbsolute = arm.GetProperty("max_absolute_weight_delta").GetDouble() // The largest weight shift.
        };
    }

    /// <summary>Read one capture of the panel from the saved array of rows.</summary>
    private static IReadOnlyList<P0501PanelReading> ReadPanel(JsonElement rows)
        => rows.EnumerateArray().Select(row => new P0501PanelReading
        {
            RowId = row.GetProperty("Id").GetString()!, // The name of the panel row.
            Kind = row.GetProperty("Kind").GetString()!, // The kind of the row: training, exam, retention.
            Gold = row.GetProperty("Gold").EnumerateArray().Select(value => value.GetString()!).ToArray(), // The permissible right answers.
            ProducedRaw = row.GetProperty("ProducedRaw").GetString() ?? string.Empty, // The raw answer without trimming.
            FullReaderCorrect = row.GetProperty("Correct").GetBoolean() // The verdict of the declared eight-character reader.
        }).ToArray();

    /// <summary>Restore the former single-character reader for the retention rows in three states.</summary>
    private static IReadOnlyList<P0501SingleCharacterReading> RestoreDonorReadings(JsonElement before, JsonElement after)
    {
        // Three states: the saved start and the end of the training of each arm.
        var states = new (string State, JsonElement Rows)[]
        {
            (StateStart, before.GetProperty("arm_a")), // The start is common: the panels of both arms match at the start.
            (StateArmAfterA, after.GetProperty("arm_a").GetProperty("rows")), // The end of the training of arm A.
            (StateArmAfterB, after.GetProperty("arm_b").GetProperty("rows")) // The end of the training of arm B.
        };
        // The restored readings of all the retention rows in all the states are put here.
        var readings = new List<P0501SingleCharacterReading>();
        foreach (var state in states)
        {
            // The retention rows are selected by the same kind that the experiment itself writes.
            foreach (var row in ReadPanel(state.Rows)
                         .Where(row => string.Equals(row.Kind, P0501LearningQualificationReport.RetentionKind, StringComparison.Ordinal)))
            {
                // The restoration is performed by the active builder and not by a separate copy of the rule.
                readings.Add(P0501LearningQualificationReport.RestoreSingleCharacterReading(
                    row.RowId, state.State, row.Gold, row.ProducedRaw));
            }
        }

        // Without a single retention row there is nothing to restore: this is a refusal and not an empty result.
        if (readings.Count == 0) throw new InvalidOperationException("P0501_CORRECTION_NO_RETENTION_ROWS");
        return readings;
    }

    /// <summary>Take the content fingerprints of all the former files of the attempt.</summary>
    private static Dictionary<string, string> DigestPreservedFiles(string resultRoot)
    {
        // The fingerprints are put down by the file name in the constant order of the list.
        var digests = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in PreservedFiles)
        {
            // The full path of a former file inside the folder of the attempt.
            var path = Path.Combine(resultRoot, name);
            // A missing file is marked explicitly: this is a fact and not a reason for a refusal.
            digests[name] = File.Exists(path)
                ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant()
                : "ОТСУТСТВУЕТ";
        }

        return digests;
    }

    /// <summary>The human explanation of the correction for the operator.</summary>
    private static string BuildHumanReadme(
        P0501LearningQualificationReceipt receipt, IReadOnlyList<P0501SingleCharacterReading> restoration)
    {
        // The text is assembled line by line, so that the line break is the same in the whole file.
        var text = new StringBuilder();
        text.AppendLine("# Исправление квитанции пятого опыта по разбору 79"); // The heading.
        text.AppendLine(); // An empty line after the heading.
        text.AppendLine("## Что было неправильно"); // The first section.
        text.AppendLine(); // An empty line before the paragraph.
        text.AppendLine("Прежняя квитанция объявляла учебное сравнение годным только потому, что веса обоих плеч сдвинулись."); // The essence of the defect.
        text.AppendLine("Ни один ответ панели при этом не был верным: ноль из восьми до обучения и ноль из восьми после обучения в обоих плечах."); // The fact.
        text.AppendLine("Сдвиг весов доказывает изменение состояния, но не освоенное поведение."); // The separation of the notions.
        text.AppendLine(); // A separator.
        text.AppendLine("## Что стало"); // The second section.
        text.AppendLine(); // A separator.
        text.AppendLine("- исполнение: " + receipt.ExecutionStatus); // The outcome of the execution.
        text.AppendLine("- настоящее обучение выполнялось: " + (receipt.RealTrainingPerformed ? "да" : "нет")); // The real training.
        text.AppendLine("- выполнено обновлений весов: " + receipt.CompletedUpdates.ToString()); // The number of updates.
        text.AppendLine("- годность учебного сравнения: " + receipt.LearningValidity); // The fitness.
        text.AppendLine("- учебная цель: " + receipt.LearningGoal + " — " + receipt.LearningGoalReason); // The state of the goal.
        text.AppendLine(); // A separator.
        text.AppendLine("## Квалификация каждой группы потребителей отдельно"); // The third section.
        text.AppendLine(); // A separator.
        foreach (var arm in receipt.Arms) // Each arm is described by its own list of groups.
            foreach (var group in arm.Groups) // Each group receives its own line.
                text.AppendLine("- плечо " + arm.Arm + ", группа «" + group.Group + "»: верных до "
                    + group.CorrectBefore.ToString() + " из " + group.Total.ToString()
                    + ", верных после " + group.CorrectAfter.ToString() + " из " + group.Total.ToString()
                    + "; вердикт " + group.Qualification); // The numbers and the verdict are side by side.
        text.AppendLine(); // A separator.
        text.AppendLine("## Восстановленный прежний однознаковый читатель донора"); // The fourth section.
        text.AppendLine(); // A separator.
        text.AppendLine(P0501LearningQualificationReport.SingleCharacterReaderBoundary + "."); // The direct boundary.
        text.AppendLine(); // A separator.
        foreach (var reading in restoration) // Each restored reading is on a separate line.
            text.AppendLine("- строка " + reading.RowId + ", состояние " + reading.State
                + ": первый знак " + (reading.Resolved ? "«" + reading.FirstCharacter + "» (" + reading.FirstCharacterCodePoint + ")" : "UNKNOWN")
                + ", верный однознаковый ответ «" + (reading.GoldSingleCharacter ?? "нет") + "»"
                + ", вердикт прежнего читателя " + (reading.SingleCharacterReaderCorrect switch
                {
                    true => "верно", // The former reader recognised the answer as right.
                    false => "неверно", // The former reader recognised the answer as wrong.
                    _ => "нет вердикта" // There is no verdict: the character is not restored or the reader is inapplicable.
                })); // The full human line of the reading.
        text.AppendLine(); // A separator.
        text.AppendLine("## Чего это исправление НЕ делает"); // The fifth section.
        text.AppendLine(); // A separator.
        foreach (var boundary in receipt.Boundaries) text.AppendLine("- " + boundary); // The boundaries are listed as they are.
        text.AppendLine(); // A separator.
        text.AppendLine("Прежние файлы попытки не перезаписаны и не удалены; их отпечатки содержимого до и после записи лежат в `preserved-source-digests.json`."); // The preservation of the former files.
        text.AppendLine("Бюджет исправления: 0 обращений к модели, 0 обновлений оптимизатора."); // The budget.
        return text.ToString(); // The ready human document.
    }

    /// <summary>Write the text in the UTF-8 encoding without a byte order mark, as the rules of the repository require.</summary>
    private static void WriteText(string path, string content)
        => File.WriteAllText(path, content.ReplaceLineEndings("\n"), new UTF8Encoding(false));
}
