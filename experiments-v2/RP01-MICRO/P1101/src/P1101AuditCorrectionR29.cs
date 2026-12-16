// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The recomputation of the acceptance receipt of experiment P11.1 by the already saved data of the attempt.
//
// It does NOT launch the experiment and does NOT train: it reads the saved before.json, arms.json,
// metrics.json and status.json, runs them through the current common builder and
// puts the corrected receipt into a new directory. The accesses to the model are zero,
// the optimizer updates are zero. The former files of the attempt are not overwritten.

using System.Text; // The UTF-8 encoding without a byte order mark is needed.
using System.Text.Encodings.Web; // Needed so that Russian strings do not turn into escape sequences.
using System.Text.Json; // Needed to read the saved readings and to write the corrected receipt.

namespace P1101Experiment;

/// <summary>The correction of the acceptance receipt of P11.1 by the saved data of the attempt.</summary>
internal static class P1101AuditCorrectionR29
{
    /// <summary>The name of the mode by which the experiment's host calls only the recomputation.</summary>
    internal const string ModeName = "audit-correction-r29";

    /// <summary>The expected full expenditure of the run by analysis 87: all the phases together.</summary>
    private static readonly P1101BudgetExpectation Expected = new()
    {
        TotalModelForwards = 59, // Forty main forward passes of the model plus nineteen control ones.
        TotalModelBackwards = 9, // Eight training backward passes plus one control one.
        TotalLayerForwards = 3, // Two proofs of the factor and one forward pass of the layer for the oracle.
        TotalLayerBackwards = 1 // One backward pass of the layer for the oracle.
    };

    private static readonly JsonSerializerOptions Json =
        new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }; // The common writing settings.

    /// <summary>Reads the saved attempt, builds the corrected receipt and writes it next to it.</summary>
    internal static int Run(string resultRoot)
    {
        var destination = Path.Combine(resultRoot, "audit-correction-r29"); // The new directory of the correction.
        if (Directory.Exists(destination)) throw new IOException("P1101_R29_OUTPUT_ALREADY_EXISTS"); // We do not touch the former result.
        using var arms = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "arms.json"))); // The arms and the guards.
        using var metrics = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "metrics.json"))); // The expenditure and the panel.
        using var status = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "status.json"))); // The execution of the run.

        var guards = arms.RootElement.GetProperty("guards"); // The guards of the former run as observations.
        var oracle = arms.RootElement.GetProperty("oracle").GetProperty("result"); // The outcome of the independent addition oracle.
        var budgetBlock = metrics.RootElement.GetProperty("budget"); // The section of the expenditure.
        var actual = budgetBlock.GetProperty("actual"); // The main part of the expenditure.
        var control = budgetBlock.GetProperty("control_calls_outside_training_and_panel"); // The control part of the expenditure.
        var panel = metrics.RootElement.GetProperty("panel"); // The panel before and after the training.

        var observation = new P1101DiagnosticObservation
        {
            ExperimentId = status.RootElement.GetProperty("experiment").GetString()!, // Whose run this is.
            ExecutionStatus = status.RootElement.GetProperty("execution_status").GetString()!, // How it is executed.
            ArmA = Arm("A", arms, panel), // The observations of the arm of the assigned ablation.
            ArmB = Arm("B", arms, panel), // The observations of the arm of the product backward pass.
            Controls = new P1101ControlObservation
            {
                ScatterOracleAgrees = oracle.GetProperty("Agrees").GetBoolean(), // The addition oracle agreed.
                AbsentRowsExactlyZero = oracle.GetProperty("AbsentRowsAreExactlyZero").GetBoolean(), // The zeros are in place.
                RepeatedIdRows = oracle.GetProperty("RepeatedIdRows").GetInt32(), // How many rows received a repeated contribution.
                FiniteDifferenceAgreed = guards.GetProperty("finite_difference_agreed").GetInt32(), // The coordinates that agreed by brute force.
                FiniteDifferenceTotal = guards.GetProperty("finite_difference_total").GetInt32(), // The coordinates checked by brute force.
                ArmBChangedRowsConfined = guards.GetProperty("arm_b_changed_rows_confined_to_reachable").GetBoolean(),
                ReferenceIntact = guards.GetProperty("reference_intact").GetBoolean(), // The reference model is intact.
                BeforePanelsAgreeAcrossArms = BeforePanelsAgree(panel) // Compared by the saved answers and not declared.
            },
            Budget = new P1101BudgetObservation
            {
                TrainForwards = actual.GetProperty("train_forwards").GetInt32(), // The training forward passes.
                TrainBackwards = actual.GetProperty("train_backwards").GetInt32(), // The training backward passes.
                Generations = actual.GetProperty("generations").GetInt32(), // The generations of an answer.
                ScoringForwards = actual.GetProperty("scoring_forwards").GetInt32(), // The scoring forward passes.
                ControlModelForwards = control.GetProperty("model_forwards").GetInt32(), // The control forward passes of the model.
                ControlModelBackwards = control.GetProperty("model_backwards").GetInt32(), // The control backward passes of the model.
                ControlLayerForwards = control.GetProperty("embedding_layer_forwards").GetInt32(), // The forward passes of the layer.
                ControlLayerBackwards = control.GetProperty("embedding_layer_backwards").GetInt32(), // The backward passes of the layer.
                DeadlineHeld = guards.GetProperty("deadline_held").GetBoolean() // The time limit is kept.
            },
            ExpectedBudget = Expected // The full expenditure named by analysis 87.
        };

        var receipt = P1101DiagnosticReceipt.Build(observation); // The current common builder and not a copy of the rule.
        Directory.CreateDirectory(destination); // The directory is created only after a successful building.
        WriteNew(Path.Combine(destination, "corrected-receipt.json"), JsonSerializer.Serialize(new
        {
            source_attempt = resultRoot, // Where the saved data is taken from.
            model_calls = 0, // The model was not called a single time in this recomputation.
            optimizer_updates = 0, // There are no new optimizer updates.
            builder = "P1101/src/P1101DiagnosticReceipt.cs", // Who built the receipt.
            receipt // The corrected receipt itself.
        }, Json));

        var failed = receipt.FailedMandatoryControls.Count == 0
            ? "нет"
            : string.Join(", ", receipt.FailedMandatoryControls); // The human list of failures.
        WriteNew(Path.Combine(destination, "report.md"),
            "# P11.1: приёмка диагностики пересчитана по сохранённым данным\n\n"
            + $"Обязательных контролей {receipt.MandatoryControls.Count}; не прошли: {failed}. "
            + $"Общий итог приёмки: {receipt.AllMandatoryControlsAccepted}. Исход гипотезы: {receipt.HypothesisStatus}.\n\n"
            + "Главное исправление: панель конечной разности и неизменность ответов плеча A теперь входят в общий итог. "
            + "Раньше они считались и печатались, но на вердикт не влияли, поэтому провал контроля «в лоб» мог остаться "
            + "внутри квитанции при общем «гипотеза подтверждена».\n\n"
            + $"Расходы прогона считаются вместе с контрольными фазами: прямых проходов модели "
            + $"{receipt.Budget.TotalModelForwards} ({receipt.Budget.MainModelForwards} основных и "
            + $"{receipt.Budget.ControlModelForwards} контрольных), обратных проходов модели "
            + $"{receipt.Budget.TotalModelBackwards}, прямых проходов слоя вложений {receipt.Budget.LayerForwards}, "
            + $"обратных {receipt.Budget.LayerBackwards}.\n\n"
            + $"Вызовы оптимизатора и действующие изменения разведены: плечо A — {receipt.ArmA.OptimizerCalls} вызовов и "
            + $"{receipt.ArmA.EffectiveUpdates} действующих изменений, плечо B — {receipt.ArmB.OptimizerCalls} и "
            + $"{receipt.ArmB.EffectiveUpdates}.\n\n"
            + $"Ответы: постоянный ответчик знаком «+» угадал бы {receipt.ConstantPlusBaselineCorrect} из "
            + $"{receipt.PanelRows}; лучшее плечо дало {Math.Max(receipt.ArmA.CorrectAfter, receipt.ArmB.CorrectAfter)}. "
            + $"Превышение тривиального предела: {receipt.BeatsConstantPlusBaseline}. Допуск переноса: "
            + $"{receipt.TransferAdmission}.\n\n"
            + "Переходы строк: " + string.Join("; ", receipt.RowTransitions
                .Select(row => $"{row.Arm}/{row.RowId} {row.Before}→{row.After} {row.Transition}")) + ".\n\n"
            + "Это пересчёт сохранённой записи, а не новый опыт обучения. Обращений к модели 0, обновлений 0. "
            + "Прежние before.json, arms.json, after.json, metrics.json и status.json не изменялись.\n");

        Console.WriteLine($"R29: обязательных контролей {receipt.MandatoryControls.Count}, провалов "
            + $"{receipt.FailedMandatoryControls.Count}; приёмка {receipt.AllMandatoryControlsAccepted}; "
            + $"гипотеза {receipt.HypothesisStatus}; допуск {receipt.TransferAdmission}; обращений к модели 0.");
        return 0; // The recomputation is done.
    }

    /// <summary>The observations of one arm assembled from the saved records of the lessons and the panel.</summary>
    private static P1101ArmObservation Arm(string arm, JsonDocument arms, JsonElement panel)
    {
        var steps = arms.RootElement.GetProperty("steps").EnumerateArray()
            .Where(step => step.GetProperty("Arm").GetString() == arm).ToArray(); // The lessons of precisely this arm.
        if (steps.Length == 0) throw new InvalidOperationException("P1101_R29_NO_STEPS:" + arm); // Without lessons there is no arm.
        var totals = arms.RootElement.GetProperty("totals").GetProperty("arm_" + arm.ToLowerInvariant()); // The outcome of the table's shift.
        return new P1101ArmObservation
        {
            Arm = arm, // The name of the arm.
            Before = Answers(panel.GetProperty("before"), arm + ":до"), // The answers before the training.
            After = Answers(panel.GetProperty("after"), arm + ":после"), // The answers after the training.
            OptimizerCalls = steps.Length, // How many times the optimizer was called.
            EffectiveUpdates = steps.Count(step => step.GetProperty("ChangedCoordinates").GetInt32() > 0), // How many changed the table.
            ChangedCoordinates = totals.GetProperty("ChangedCoordinates").GetInt32(), // How many numbers shifted in all.
            FrozenBaseIntact = arms.RootElement.GetProperty("guards").GetProperty("frozen_base_intact").GetBoolean()
        };
    }

    /// <summary>The answers of one panel of one arm, selected by the recorded state of the reading.</summary>
    private static P1101PanelAnswer[] Answers(JsonElement rows, string state)
    {
        var selected = rows.EnumerateArray()
            .Where(row => row.GetProperty("State").GetString() == state)
            .Select(row => new P1101PanelAnswer
            {
                RowId = row.GetProperty("Id").GetString()!, // The name of the panel row.
                Kind = row.GetProperty("Kind").GetString()!, // The kind of the row.
                Gold = row.GetProperty("Gold").GetString()!, // The right sign by the independent reference.
                Produced = row.GetProperty("GreedyText").GetString()! // The sign that the model output.
            }).ToArray();
        if (selected.Length == 0) throw new InvalidOperationException("P1101_R29_NO_PANEL:" + state); // An empty selection is a refusal.
        return selected; // The answers of one half of the panel.
    }

    /// <summary>Whether the panels of both arms matched before the training: this is compared by the numbers and not declared.</summary>
    private static bool BeforePanelsAgree(JsonElement panel)
    {
        var left = Answers(panel.GetProperty("before"), "A:до"); // The answers of arm A before the training.
        var right = Answers(panel.GetProperty("before"), "B:до").ToDictionary(row => row.RowId, StringComparer.Ordinal);
        return left.Length == right.Count
            && left.All(row => right.TryGetValue(row.RowId, out var other)
                && string.Equals(other.Produced, row.Produced, StringComparison.Ordinal)); // Character for character.
    }

    /// <summary>Writing a new file: an existing file is never overwritten.</summary>
    private static void WriteNew(string path, string content)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read); // Only creation.
        using var writer = new StreamWriter(stream, new UTF8Encoding(false)); // UTF-8 without a byte order mark.
        writer.Write(content.Replace("\r\n", "\n")); // Line breaks are converted to LF.
    }
}
