// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The recomputation of the derived accuracy figures of experiment P10-PRIMARY-01 by the already saved
// data of the attempt. The experiment is not launched anew: zero accesses to the model,
// zero optimizer updates, zero forward and backward passes.
//
// What for. The human report of the attempt contains three statements about the accuracy that
// were computed by hand. Two of them are stated in the favourable direction: the margin over
// the absolute tolerance is named "no less than four times", although it equals 3.713, and
// the half-sum of the margins is named "no worse than 3.6e-4", although the measured one equals 3.6132e-4.
// Here the same figures are computed by the current builder, each statement
// is compared with the measured value, and the result is written as a new supplement.
// The primary report and the former raw files are not overwritten.

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P1001Experiment;

/// <summary>The mode of recomputing the derived accuracy figures without an access to the model.</summary>
internal static class P1001AuditCorrectionR29
{
    /// <summary>The name of the mode by which the experiment's host chooses the recomputation instead of the run.</summary>
    internal const string ModeName = "audit-correction-r29";

    /// <summary>The common writing settings: with indents and without escaping of Cyrillic.</summary>
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The statement of the report: the margin over the absolute tolerance is "no less than four times".</summary>
    private const double StatedAbsoluteMarginLowerBound = 4d;

    /// <summary>The statement of the report: the largest relative error is "4.1e-4".</summary>
    private const double StatedRelativeErrorUpperBound = 4.1e-4;

    /// <summary>The statement of the report: the half-sum of the margins is "no worse than 3.6e-4".</summary>
    private const double StatedMarginSymmetryUpperBound = 3.6e-4;

    /// <summary>Recompute the derived figures and write the supplement to the report.</summary>
    /// <param name="resultRoot">The folder of the experiment's saved attempt.</param>
    internal static int Run(string resultRoot)
    {
        var destination = Path.Combine(resultRoot, "audit-correction-r29"); // The new directory of the supplement.
        if (Directory.Exists(destination)) // A former supplement is not overwritten under any conditions.
            throw new IOException("P1001_R29_OUTPUT_ALREADY_EXISTS");
        using var claim = new FileStream(Path.Combine(resultRoot, "audit-correction-r29.claim"), FileMode.CreateNew, FileAccess.Write, FileShare.None); // The claim mark of the recomputation.

        var savedPath = Path.Combine(resultRoot, "derivative-comparison.json"); // The saved comparisons of the derivatives.
        using var saved = JsonDocument.Parse(File.ReadAllBytes(savedPath)); // Reading the raw file of the attempt without changes.
        var tolerances = saved.RootElement.GetProperty("tolerances"); // The tolerances pinned by the passport of the experiment.
        var maxAbsoluteTolerance = tolerances.GetProperty("max_absolute").GetDouble(); // The limiting absolute error.
        var maxRelativeTolerance = tolerances.GetProperty("max_relative").GetDouble(); // The limiting relative error.
        var nearZeroThreshold = tolerances.GetProperty("near_zero_threshold").GetDouble(); // The threshold of a near-zero value.

        var comparisons = ReadComparisons(saved.RootElement); // The six comparisons from the saved file.
        var figures = P1001DerivativeAccuracySummary.Build(comparisons, maxAbsoluteTolerance, maxRelativeTolerance, nearZeroThreshold); // The current builder.

        var claims = new[] // The three statements of the human report, compared with the measured figures.
        {
            P1001DerivativeAccuracySummary.CheckLowerBound(
                "отчёт: запас по абсолютному допуску не менее четырёх раз",
                StatedAbsoluteMarginLowerBound, figures.AbsoluteToleranceMarginFactor),
            P1001DerivativeAccuracySummary.CheckUpperBound(
                "отчёт: наибольшая относительная погрешность 4,1e-4",
                StatedRelativeErrorUpperBound, figures.MaxRelativeError),
            P1001DerivativeAccuracySummary.CheckUpperBound(
                "отчёт: полусумма запасов не хуже 3,6e-4",
                StatedMarginSymmetryUpperBound, figures.MaxAbsoluteMarginSymmetry)
        };

        var controls = Controls(comparisons, maxAbsoluteTolerance, maxRelativeTolerance, nearZeroThreshold, figures); // The eight mandatory controls.
        if (controls.Count != 8 || controls.Any(control => !control.Passed)) // One failure of a mandatory control stops the recomputation.
            throw new InvalidOperationException("P1001_R29_MANDATORY_CONTROL_FAILED:" + string.Join(",", controls.Where(c => !c.Passed).Select(c => c.Id)));

        Directory.CreateDirectory(destination); // The directory of the supplement is created only after the successful controls.
        WriteNew(Path.Combine(destination, "corrected-derived-figures.json"), JsonSerializer.Serialize(new
        {
            model_calls = 0, // The recomputation does not access the model.
            optimizer_updates = 0, // The recomputation does not change a single weight.
            source_raw_file = "results/attempt-0001/derivative-comparison.json", // Where the figures are taken from.
            builder = "P1001/src/P1001DerivativeAccuracySummary.cs", // Who computed them.
            tolerances = new { max_absolute = maxAbsoluteTolerance, max_relative = maxRelativeTolerance, near_zero_threshold = nearZeroThreshold }, // The tolerances of the attempt.
            figures, // All the derived accuracy figures.
            published_report_claims = claims // The result of comparing the three statements of the report.
        }, Json));
        WriteNew(Path.Combine(destination, "mandatory-controls.json"), JsonSerializer.Serialize(new
        {
            model_calls = 0, // The controls work on synthetic inputs of the builder.
            controls_are_synthetic_builder_inputs = true, // Not one control launches the experiment.
            builder = "P1001/src/P1001DerivativeAccuracySummary.cs", // It is the current builder that is checked.
            controls // The eight mandatory controls with the observed result.
        }, Json));
        WriteNew(Path.Combine(destination, "report.md"), BuildReport(figures, claims, controls)); // The human supplement to the report.

        Console.WriteLine($"R29-D1: сравнений {figures.ComparisonCount}, согласовались {figures.AgreedComparisonCount}; "
            + $"наибольшая абсолютная погрешность {figures.MaxAbsoluteError.ToString("G17", System.Globalization.CultureInfo.InvariantCulture)}; "
            + $"запас по абсолютному допуску {figures.AbsoluteToleranceMarginFactor.ToString("G10", System.Globalization.CultureInfo.InvariantCulture)}; "
            + $"заявлений отчёта не выдержано {claims.Count(c => !c.Holds)} из {claims.Length}; контролей {controls.Count}/8; обращений к модели 0.");
        return 0; // The recomputation is performed in full.
    }

    /// <summary>Read the six comparisons from the saved file of the attempt.</summary>
    private static List<P1001DerivativeComparison> ReadComparisons(JsonElement root)
    {
        var result = new List<P1001DerivativeComparison>(); // The accumulator of the comparisons.
        foreach (var coordinate in root.GetProperty("coordinates").EnumerateArray()) // Going over the coordinates of the saved file.
        {
            var name = coordinate.GetProperty("coordinate").GetString()!; // The short name of the coordinate.
            var bindingKey = coordinate.GetProperty("binding_key").GetString()!; // The binding name in the checkpoint.
            var index = coordinate.GetProperty("index").GetInt32(); // The number's index inside the matrix.
            foreach (var step in coordinate.GetProperty("per_epsilon").EnumerateArray()) // Going over the three values of the perturbation step.
            {
                result.Add(new P1001DerivativeComparison
                {
                    Coordinate = name, // The coordinate of this comparison.
                    BindingKey = bindingKey, // The binding of this coordinate.
                    Index = index, // The number's index inside the matrix.
                    Epsilon = step.GetProperty("epsilon").GetDouble(), // The value of the perturbation step.
                    AnalyticDerivative = step.GetProperty("analytic_derivative").GetDouble(), // The analytic derivative.
                    FiniteDifference = step.GetProperty("finite_difference").GetDouble(), // The central finite difference.
                    AbsoluteError = step.GetProperty("absolute_error").GetDouble(), // The saved absolute error.
                    RelativeError = step.GetProperty("relative_error").GetDouble(), // The saved relative error.
                    NearZeroFiniteDifference = step.GetProperty("near_zero_finite_difference").GetBoolean(), // The flag of a near-zero value.
                    MarginSymmetry = step.GetProperty("margin_symmetry_should_be_near_zero").GetDouble() // The half-sum of the margins under a symmetric perturbation.
                });
            }
        }
        return result; // The full set of the attempt's comparisons.
    }

    /// <summary>One mandatory control of the recomputation.</summary>
    /// <param name="Id">The short name of the control.</param>
    /// <param name="Passed">Whether the control is passed.</param>
    /// <param name="Observed">What exactly was observed.</param>
    private sealed record Control(string Id, bool Passed, string Observed);

    /// <summary>The eight mandatory controls of the builder of the derived figures.</summary>
    private static List<Control> Controls(
        IReadOnlyList<P1001DerivativeComparison> comparisons,
        double maxAbsoluteTolerance,
        double maxRelativeTolerance,
        double nearZeroThreshold,
        P1001DerivativeAccuracyFigures figures)
    {
        var result = new List<Control>(); // The accumulator of the results of the controls.

        var overstated = P1001DerivativeAccuracySummary.CheckLowerBound("контроль", StatedAbsoluteMarginLowerBound, figures.AbsoluteToleranceMarginFactor); // An overstated lower bound of the margin.
        result.Add(new("overstated-lower-bound-rejected", !overstated.Holds, overstated.Human)); // The statement "no less than four times" must be rejected.

        var understated = P1001DerivativeAccuracySummary.CheckUpperBound("контроль", StatedMarginSymmetryUpperBound, figures.MaxAbsoluteMarginSymmetry); // An understated upper bound of the error.
        result.Add(new("understated-upper-bound-rejected", !understated.Holds, understated.Human)); // The statement "no worse than 3.6e-4" must be rejected.

        var honest = P1001DerivativeAccuracySummary.CheckUpperBound("контроль", StatedRelativeErrorUpperBound, figures.MaxRelativeError); // A right upper bound.
        result.Add(new("true-upper-bound-accepted", honest.Holds, honest.Human)); // A right statement must be accepted: otherwise the control distinguishes nothing.

        var meanAbsolute = comparisons.Average(row => row.AbsoluteError); // The average value of the error.
        var meanMargin = maxAbsoluteTolerance / meanAbsolute; // The margin that would come out of the average.
        result.Add(new("worst-row-not-mean",
            figures.MaxAbsoluteError == comparisons.Max(row => row.AbsoluteError) && meanMargin > figures.AbsoluteToleranceMarginFactor,
            $"худшее сравнение {figures.MaxAbsoluteErrorRow}; запас по худшему {Text(figures.AbsoluteToleranceMarginFactor)}, по среднему был бы {Text(meanMargin)}")); // The margin is taken by the worst comparison and not by the average.

        var oneStepDiverges = comparisons // A synthetic set: one coordinate diverges at one perturbation step.
            .Select(row => row.Coordinate == comparisons[0].Coordinate && row.Epsilon == comparisons[^1].Epsilon
                ? Diverge(row) // This row is led beyond both tolerances.
                : row)
            .ToArray();
        var divergedFigures = P1001DerivativeAccuracySummary.Build(oneStepDiverges, maxAbsoluteTolerance, maxRelativeTolerance, nearZeroThreshold); // The same builder on the synthetic set.
        result.Add(new("per-comparison-agreement-not-per-coordinate",
            divergedFigures.EveryCoordinateAgreedOnSomeEpsilon && !divergedFigures.AllComparisonsAgreed && divergedFigures.AgreedComparisonCount == comparisons.Count - 1,
            $"прежний вердикт по координатам {divergedFigures.EveryCoordinateAgreedOnSomeEpsilon}, согласие по сравнениям {divergedFigures.AgreedComparisonCount} из {divergedFigures.ComparisonCount}")); // The agreement by coordinate does not replace the agreement over each comparison.

        result.Add(new("absolute-and-relative-margins-are-separate-axes",
            figures.AbsoluteToleranceMarginFactor < StatedAbsoluteMarginLowerBound && figures.RelativeToleranceMarginFactor > StatedAbsoluteMarginLowerBound,
            $"запас по абсолютному допуску {Text(figures.AbsoluteToleranceMarginFactor)}, по относительному {Text(figures.RelativeToleranceMarginFactor)}")); // The margin of one axis does not confirm a statement about the other.

        var withoutWorst = comparisons.Where(row => row.RowId != figures.MaxAbsoluteErrorRow).ToArray(); // The set without the worst comparison.
        var shortFigures = P1001DerivativeAccuracySummary.Build(withoutWorst, maxAbsoluteTolerance, maxRelativeTolerance, nearZeroThreshold); // The builder on the shortened set.
        result.Add(new("dropping-the-worst-comparison-is-visible",
            shortFigures.ComparisonCount == comparisons.Count - 1 && shortFigures.AbsoluteToleranceMarginFactor > figures.AbsoluteToleranceMarginFactor,
            $"без худшего сравнения осталось {shortFigures.ComparisonCount}, запас вырос до {Text(shortFigures.AbsoluteToleranceMarginFactor)}")); // The loss of a row is visible in the count and does not hide behind a grown margin.

        var tampered = comparisons.ToArray(); // A copy of the set for replacing a saved field.
        tampered[0] = tampered[0] with { AbsoluteError = tampered[0].AbsoluteError / 10d }; // The saved error is adjusted by hand.
        result.Add(Refuses("tampered-saved-absolute-error-refused", tampered, maxAbsoluteTolerance, maxRelativeTolerance, nearZeroThreshold, "P1001_DERIVED_ABSOLUTE_ERROR_MISMATCH")); // An adjusted raw file must be rejected.

        return result; // The eight mandatory controls.
    }

    /// <summary>Lead a comparison beyond both tolerances while keeping the internal consistency of its fields.</summary>
    private static P1001DerivativeComparison Diverge(P1001DerivativeComparison row)
    {
        var shifted = row.AnalyticDerivative * 0.5d; // The finite difference is moved to half of the analytic derivative.
        var absolute = Math.Abs(row.AnalyticDerivative - shifted); // The absolute error is recomputed honestly.
        var scale = Math.Max(Math.Abs(row.AnalyticDerivative), Math.Abs(shifted)); // The scale of the relative error.
        return row with
        {
            FiniteDifference = shifted, // The new finite difference.
            AbsoluteError = absolute, // A consistent absolute error.
            RelativeError = scale > 0d ? absolute / scale : 0d, // A consistent relative error.
            NearZeroFiniteDifference = Math.Abs(shifted) < 1e-6 // The flag of a near-zero value is recomputed by the same threshold.
        };
    }

    /// <summary>The control of the refusal: the builder must reject an unfit set with a named code.</summary>
    private static Control Refuses(
        string id,
        IReadOnlyList<P1001DerivativeComparison> comparisons,
        double maxAbsoluteTolerance,
        double maxRelativeTolerance,
        double nearZeroThreshold,
        string expectedCode)
    {
        try // A successful assembly of an unfit set would mean that there is no control.
        {
            P1001DerivativeAccuracySummary.Build(comparisons, maxAbsoluteTolerance, maxRelativeTolerance, nearZeroThreshold);
            return new Control(id, false, "ПРИНЯТО"); // The builder accepted what it had to reject.
        }
        catch (InvalidOperationException error) // The expected refusal with a named code.
        {
            return new Control(id, error.Message.StartsWith(expectedCode, StringComparison.Ordinal), error.Message); // The refusal code must match.
        }
    }

    /// <summary>Assemble the human supplement to the report of the attempt.</summary>
    private static string BuildReport(
        P1001DerivativeAccuracyFigures figures,
        IReadOnlyList<P1001StatedBound> claims,
        IReadOnlyList<Control> controls)
    {
        var text = new StringBuilder(); // The accumulator of the human text of the supplement.
        text.Append("# P10: дополнение к отчёту — точность производных чисел\n\n");
        text.Append("Это дополнение, а не замена. Первичный отчёт попытки остаётся исторической записью и не переписан. ");
        text.Append("Числа ниже посчитаны кодом из сохранённого файла сравнений производных; обращений к модели 0, обновлений оптимизатора 0.\n\n");
        text.Append("## Что было неправильно\n\n");
        text.Append("Первичный отчёт заявил, что все шесть сравнений уложились в абсолютный допуск «с запасом не менее четырёх раз», ");
        text.Append($"и что полусумма запасов при симметричном возмущении «не хуже 3,6e-4». Измеренный запас равен {Text(figures.AbsoluteToleranceMarginFactor)}, ");
        text.Append($"а измеренная полусумма равна {Text(figures.MaxAbsoluteMarginSymmetry)}. Обе границы были заявлены в выгодную сторону. ");
        text.Append("Третье заявление — наибольшая относительная погрешность 4,1e-4 — выдерживает измеренное значение и остаётся в силе.\n\n");
        text.Append("## Производные числа по сохранённым сравнениям\n\n");
        text.Append("| Показатель | Значение | Где измерено |\n|---|---|---|\n");
        text.Append($"| Сравнений всего | {figures.ComparisonCount} | две координаты на три значения шага возмущения |\n");
        text.Append($"| Уложились в допуск по отдельности | {figures.AgreedComparisonCount} из {figures.ComparisonCount} | правило допуска хозяина опыта |\n");
        text.Append($"| Наибольшая абсолютная погрешность | {Text17(figures.MaxAbsoluteError)} | {figures.MaxAbsoluteErrorRow} |\n");
        text.Append($"| Запас по абсолютному допуску | {Text(figures.AbsoluteToleranceMarginFactor)} раза | допуск 1e-4 к худшему сравнению |\n");
        text.Append($"| Наибольшая относительная погрешность | {Text17(figures.MaxRelativeError)} | {figures.MaxRelativeErrorRow} |\n");
        text.Append($"| Запас по относительному допуску | {Text(figures.RelativeToleranceMarginFactor)} раза | допуск 1e-2 к худшему сравнению |\n");
        text.Append($"| Наибольшая полусумма запасов | {Text17(figures.MaxAbsoluteMarginSymmetry)} | {figures.MaxAbsoluteMarginSymmetryRow} |\n");
        text.Append($"| Околонулевых конечных разностей | {figures.NearZeroComparisonCount} | особое правило не применялось |\n\n");
        text.Append("## Сверка заявлений первичного отчёта\n\n");
        foreach (var claim in claims) // Each statement is shown on a separate line with a human conclusion.
            text.Append($"- {claim.Id}: {(claim.Holds ? "выдерживает" : "НЕ ВЫДЕРЖИВАЕТ")} — {claim.Human}.\n");
        text.Append("\n## Обязательные контроли построителя\n\n");
        foreach (var control in controls) // Each control is shown with the observed result.
            text.Append($"- {control.Id}: {(control.Passed ? "пройден" : "ПРОВАЛЕН")} — {control.Observed}.\n");
        text.Append("\n## Граница этого дополнения\n\n");
        text.Append("Все шесть сравнений по-прежнему проходят: исправлены выводимые числа, а не результат опыта. ");
        text.Append("Согласие считается по каждому сравнению отдельно; прежний более слабый вердикт «каждая координата согласовалась хотя бы на одном шаге» сохранён рядом отдельным полем. ");
        text.Append("Это дополнение не доказывает ни новых координат, ни многотокенной маски, ни других предметных областей и не является новым обучением.\n");
        return text.ToString(); // The ready human text of the supplement.
    }

    /// <summary>The human form of a number with ten significant digits.</summary>
    private static string Text(double value) => value.ToString("G10", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The full form of a number without a loss of significant digits.</summary>
    private static string Text17(double value) => value.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Write a new file without overwriting an existing one.</summary>
    private static void WriteNew(string path, string content)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read); // The mode of creating a new file.
        using var writer = new StreamWriter(stream, new UTF8Encoding(false)); // The UTF-8 encoding without a byte order mark.
        writer.Write(content.Replace("\r\n", "\n")); // The line break is always LF.
    }
}
