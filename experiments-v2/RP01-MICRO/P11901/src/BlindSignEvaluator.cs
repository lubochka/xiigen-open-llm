// Experiment one hundred and nineteen. The meter: the blind evaluator, the threshold of degeneration,
// the calibration of the rubric and the numeric checkers of receipts.
//
// TWO WARNINGS FROM REAL FAILURES THAT THIS FILE CLOSES.
//
// The first. In experiment one hundred and sixteen the first launch failed the control of blindness:
// a computed property got into the input of the evaluator, and the evaluator actually saw
// the answer to its question. Therefore the input record `BlindCase` has EXACTLY four
// fields, an opaque key, the prompt, the actual answer and the reference, and not
// a single computed property. The verdict is computed INSIDE the evaluator and lives in
// a separate record `BlindVerdict`. A separate check of a leak serializes the input
// and looks in it for the name of the arm, the value of the factor, the name of the stage, the name of the corruption and the words
// of the expected outcome.
//
// The second. In experiment one hundred and eighteen the rubric of the meter read the template, and
// the common word of a step matched the title line ABOVE the needed place: a right
// answer received a wrong verdict. Here the same would look so: the sign
// "minus" occurs inside the prompt itself `9-4`, so a rubric that
// looks for the sign ANYWHERE in the text will declare right an answer that in fact
// is wrong. Therefore the rubric hits EXACTLY the area of the answer: the whole generated
// continuation is compared after trimming the spaces. Next to it stands
// a calibration trap case that catches exactly this error of the rubric: if
// the substring rubric does NOT err on it, the trap has lost
// its sensitivity and the calibration is not accepted.

using System.Globalization;
using System.Text;
using System.Text.Json;

namespace P11901Experiment;

// The input of the blind evaluator. EXACTLY four fields and not a single computed property.
public sealed record BlindCase(string OpaqueId, string Prompt, string Answer, string Gold);

// The verdict over one case. It is computed inside the evaluator and does not get into the input.
public sealed record BlindVerdict(string OpaqueId, string Answer, string Gold, bool Exact, int AnswerLength);

// The outcome of the blind evaluation.
public sealed record BlindSummary(int Total, int Correct, double Accuracy, BlindVerdict[] Verdicts);

// One calibration case of the rubric: what is given, which reference, which verdict
// we expect of the right rubric and which of the deliberately leaky substring one.
public sealed record RubricCalibrationCase(
    string Name,
    string Answer,
    string Gold,
    bool ExpectedExactVerdict,
    bool ExpectedSubstringVerdict,
    bool ActualExactVerdict,
    bool ActualSubstringVerdict,
    bool IsTrapForSubstringRubric,
    bool CalibrationPass);

// The verdict of the numeric checker of a receipt of the updater of the weights. The checker
// sees only the numbers: neither the name of the arm nor the name of the corruption.
public sealed record AdamWReceiptVerdict(
    bool Accepted,
    double WorstAbsoluteMismatch,
    double WorstRelativeMismatch,
    string Reason);

// The verdict of the checker of the origin of the final state.
public sealed record ProvenanceVerdict(bool Accepted, string Reason);

public static class BlindSignEvaluator
{
    // ------------------------------------------------------------------
    // THE RUBRIC. The right rubric hits exactly the area of the answer: the whole
    // generated text after trimming the spaces must match the reference.
    // ------------------------------------------------------------------
    public static bool ExactAnswer(string answer, string gold)
        => answer.Trim() == gold.Trim();

    // A DELIBERATELY LEAKY rubric: it looks for the reference sign anywhere in the text.
    // It is used ONLY as a measure of the sensitivity of the calibration and never
    // takes part in the measurement of the result of the experiment.
    public static bool SubstringAnswer(string answer, string gold)
        => answer.Contains(gold.Trim(), StringComparison.Ordinal);

    // ------------------------------------------------------------------
    // The blind evaluation. The evaluator receives only an opaque key, the prompt,
    // the actual answer and the reference.
    // ------------------------------------------------------------------
    public static BlindSummary Evaluate(IReadOnlyList<BlindCase> cases)
    {
        var verdicts = new List<BlindVerdict>(cases.Count);
        int correct = 0;
        foreach (var item in cases)
        {
            bool exact = ExactAnswer(item.Answer, item.Gold);
            if (exact) correct++;
            verdicts.Add(new BlindVerdict(item.OpaqueId, item.Answer, item.Gold, exact, item.Answer.Length));
        }
        return new BlindSummary(cases.Count, correct,
            cases.Count == 0 ? 0d : (double)correct / cases.Count, verdicts.ToArray());
    }

    // ------------------------------------------------------------------
    // THE THRESHOLD OF DEGENERATION. A constant answerer that always answers with one and
    // the same sign closes a part of the panel without any training. Any
    // claim about the accuracy is compared with this threshold and not with zero.
    // ------------------------------------------------------------------
    public static (string BestConstant, int Rows, int Total, double Share) DegeneracyThreshold(
        IReadOnlyList<BlindCase> panel)
    {
        string best = string.Empty;
        int bestRows = 0;
        foreach (var candidate in panel.Select(x => x.Gold.Trim()).Distinct(StringComparer.Ordinal))
        {
            int rows = panel.Count(x => x.Gold.Trim() == candidate);
            if (rows > bestRows) { bestRows = rows; best = candidate; }
        }
        return (best, bestRows, panel.Count,
            panel.Count == 0 ? 0d : (double)bestRows / panel.Count);
    }

    // ------------------------------------------------------------------
    // THE CALIBRATION OF THE RUBRIC. The right rubric must give a right verdict on
    // all cases. The leaky substring rubric must ERR on at least
    // one trap case: otherwise the trap is useless and the calibration is not
    // accepted.
    // ------------------------------------------------------------------
    public static RubricCalibrationCase[] CalibrateRubric()
    {
        // The trap repeats the failure of experiment one hundred and eighteen on this material:
        // in the text "C# result sign: 9-4 = +" the sign "minus" occurs inside
        // the prompt itself, so the substring rubric will declare right an answer
        // whose reference is "minus" although the model answered "plus".
        var cases = new[]
        {
            (Name: "верный плюс", Answer: "+", Gold: "+", Exact: true, Substring: true, Trap: false),
            (Name: "верный минус", Answer: "-", Gold: "-", Exact: true, Substring: true, Trap: false),
            (Name: "неверный знак", Answer: "+", Gold: "-", Exact: false, Substring: false, Trap: false),
            (Name: "ловушка: эталонный знак внутри подсказки", Answer: "C# result sign: 9-4 = +", Gold: "-",
                Exact: false, Substring: true, Trap: true),
            (Name: "ловушка: пустой ответ", Answer: "", Gold: "+", Exact: false, Substring: false, Trap: false),
            (Name: "пробелы вокруг верного знака", Answer: " + ", Gold: "+", Exact: true, Substring: true, Trap: false),
        };

        var result = new List<RubricCalibrationCase>(cases.Length);
        foreach (var item in cases)
        {
            bool actualExact = ExactAnswer(item.Answer, item.Gold);
            bool actualSubstring = SubstringAnswer(item.Answer, item.Gold);
            // The calibration of a case passes when the right rubric gave
            // the expected verdict AND the leaky rubric behaved as predicted.
            bool pass = actualExact == item.Exact && actualSubstring == item.Substring;
            result.Add(new RubricCalibrationCase(item.Name, item.Answer, item.Gold,
                item.Exact, item.Substring, actualExact, actualSubstring, item.Trap, pass));
        }
        return result.ToArray();
    }

    // The calibration of the rubric is accepted when all cases passed AND the trap really
    // diverges: the right rubric says "wrong", the leaky one "right".
    public static bool RubricCalibrationAccepted(IReadOnlyList<RubricCalibrationCase> cases)
        => cases.All(x => x.CalibrationPass)
           && cases.Any(x => x.IsTrapForSubstringRubric
                             && !x.ActualExactVerdict && x.ActualSubstringVerdict);

    // ------------------------------------------------------------------
    // THE CALIBRATION OF TELLING TWO METRICS APART. The passport requires printing separately
    // the log probability of the reference answer and the log of the odds ratio
    // "the reference against the rejected one": one can deteriorate while the other grows.
    //
    // An example of the passport, only arithmetic, not a measured result of the experiment:
    // the reference 0.40 -> 0.35, the rejected 0.30 -> 0.20. The absolute log
    // probability of the reference deteriorates, and the odds ratio improves from 4/3 to
    // 7/4. A report has no right to write "there are no deteriorations".
    //
    // The checker RECOMPUTES both metrics from the raw probabilities and compares them with
    // the signed fields. If THE NAMES of these two metrics are swapped in a copy of a receipt
    // with the former values, the recomputation will not match the signatures, and
    // the semantic check will refuse without seeing the name of the corruption.
    // ------------------------------------------------------------------
    public static ProvenanceVerdict VerifyMetricIdentity(
        double goldProbabilityBefore,
        double goldProbabilityAfter,
        double rejectedProbabilityBefore,
        double rejectedProbabilityAfter,
        double labelledAbsoluteBefore,
        double labelledAbsoluteAfter,
        double labelledLogOddsBefore,
        double labelledLogOddsAfter,
        double tolerance)
    {
        double absoluteBefore = Math.Log(goldProbabilityBefore);
        double absoluteAfter = Math.Log(goldProbabilityAfter);
        double logOddsBefore = Math.Log(goldProbabilityBefore / rejectedProbabilityBefore);
        double logOddsAfter = Math.Log(goldProbabilityAfter / rejectedProbabilityAfter);

        if (Math.Abs(absoluteBefore - labelledAbsoluteBefore) > tolerance
            || Math.Abs(absoluteAfter - labelledAbsoluteAfter) > tolerance)
        {
            return new ProvenanceVerdict(false,
                "подписанный абсолютный логарифм вероятности эталона не совпал с пересчётом из сырых вероятностей");
        }

        if (Math.Abs(logOddsBefore - labelledLogOddsBefore) > tolerance
            || Math.Abs(logOddsAfter - labelledLogOddsAfter) > tolerance)
        {
            return new ProvenanceVerdict(false,
                "подписанный логарифм отношения шансов не совпал с пересчётом из сырых вероятностей");
        }

        return new ProvenanceVerdict(true,
            "обе метрики подписаны верно и пересчитаны независимо: абсолютная величина и отношение шансов различены");
    }

    // ------------------------------------------------------------------
    // THE NUMERIC CHECKER OF A RECEIPT OF THE UPDATER OF THE WEIGHTS. It sees only the numbers.
    // It recomputes the step anew by the formula of the updater and compares with
    // the recorded weight after the step. An honest receipt passes; a copy in
    // which the learning rate or the number of the step was changed with the former moments
    // and the former result must be rejected.
    // ------------------------------------------------------------------
    // THE TOLERANCE IS SCALED BY THE SIZE OF THE STEP AND NOT BY THE SIZE OF THE WEIGHT. This is
    // a correction of the meter after its own failure in the attempt
    // attempt-0001: there the tolerance was absolute (one hundred-thousandth) with a weight
    // of about 0.113, while the step itself equals about 1.5 times ten to the minus sixth,
    // that is, the tolerance was six times GREATER than the whole step being checked, and a copy
    // of the receipt with a tripled learning rate passed the check. Now
    // exactly the step is compared: the difference of the predicted and the recorded weight
    // against the size of the actual step, with a lower threshold by the resolution
    // of single precision (the relative interval is about 1.2 times ten to the
    // minus seventh).
    public static AdamWReceiptVerdict VerifyAdamWStep(
        double learningRate,
        int stepAfter,
        double beta1,
        double beta2,
        double epsilon,
        double weightDecay,
        double weightBefore,
        double gradient,
        double firstMomentBefore,
        double secondMomentBefore,
        double weightAfter,
        double updateRelativeTolerance)
    {
        if (stepAfter <= 0)
            return new AdamWReceiptVerdict(false, double.PositiveInfinity, double.PositiveInfinity,
                "номер шага обновителя не положителен");

        double bc1 = 1d - Math.Pow(beta1, stepAfter);
        double bc2 = 1d - Math.Pow(beta2, stepAfter);
        double first = beta1 * firstMomentBefore + (1d - beta1) * gradient;
        double second = beta2 * secondMomentBefore + (1d - beta2) * gradient * gradient;
        double expected = weightBefore * (1d - learningRate * weightDecay)
            - learningRate * (first / bc1) / (Math.Sqrt(second / bc2) + epsilon);

        double absolute = Math.Abs(expected - weightAfter);
        double actualUpdate = Math.Abs(weightAfter - weightBefore);
        double spacingFloor = SinglePrecisionSpacing(weightBefore, weightAfter);
        double allowed = Math.Max(spacingFloor, updateRelativeTolerance * actualUpdate);
        double relativeToUpdate = actualUpdate <= 0d ? 0d : absolute / actualUpdate;
        bool accepted = absolute <= allowed;

        return new AdamWReceiptVerdict(accepted, absolute, relativeToUpdate,
            accepted
                ? "независимый пересчёт шага обновителя совпал с записанным весом после шага: расхождение "
                  + absolute.ToString("G4", CultureInfo.InvariantCulture) + " при величине шага "
                  + actualUpdate.ToString("G4", CultureInfo.InvariantCulture)
                : "независимый пересчёт шага обновителя не совпал: расхождение "
                  + absolute.ToString("G4", CultureInfo.InvariantCulture) + " при величине шага "
                  + actualUpdate.ToString("G4", CultureInfo.InvariantCulture)
                  + ", допуск " + allowed.ToString("G4", CultureInfo.InvariantCulture));
    }

    // The interval between neighbouring single-precision numbers near a given
    // value. Below this threshold a divergence is physically indistinguishable and not
    // "within a generous tolerance".
    public static double SinglePrecisionSpacing(double left, double right)
        => 1.2e-7 * Math.Max(Math.Abs(left), Math.Abs(right)) + 1e-30;

    // ------------------------------------------------------------------
    // THE CHECKER OF THE ORIGIN OF THE FINAL STATE. The final numbers must
    // be bound to the state AFTER the last update. A replacement by
    // the state before the last update must be rejected by
    // the origin and not by the plausibility of the numbers.
    // ------------------------------------------------------------------
    public static ProvenanceVerdict VerifyFinalCheckpointProvenance(
        string declaredStateSha256,
        string postUpdateStateSha256,
        string lastPreUpdateStateSha256)
    {
        if (string.Equals(declaredStateSha256, postUpdateStateSha256, StringComparison.OrdinalIgnoreCase))
        {
            return new ProvenanceVerdict(true,
                "конечные числа привязаны к состоянию после последнего обновления");
        }

        if (string.Equals(declaredStateSha256, lastPreUpdateStateSha256, StringComparison.OrdinalIgnoreCase))
        {
            return new ProvenanceVerdict(false,
                "конечные числа привязаны к состоянию ДО последнего обновления: отказ по происхождению");
        }

        return new ProvenanceVerdict(false,
            "отпечаток состояния в конечной записи не совпал ни с одним наблюдённым состоянием плеча");
    }

    // ------------------------------------------------------------------
    // THE CONTROL OF A LEAK INTO THE INPUT OF THE EVALUATOR. The input is serialized and checked for
    // forbidden traces: the name of the arm, the value of the factor, the name of the stage, the name of the corruption,
    // the words of the expected outcome. It is checked separately that the input record has
    // exactly four fields.
    // ------------------------------------------------------------------
    public static (bool Clean, string[] Findings, int FieldCount, string[] FieldNames) LeakCheck(
        IReadOnlyList<BlindCase> cases)
    {
        var fields = typeof(BlindCase).GetProperties()
            .Where(p => p.Name != "EqualityContract")
            .Select(p => p.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        var serialized = JsonSerializer.Serialize(cases, new JsonSerializerOptions { WriteIndented = false });
        var findings = new List<string>();

        // The forbidden traces. The one-character "A" and "B" are not looked for: the letter A
        // legitimately occurs in the prompts, so exactly the labels of the arms are looked for.
        var forbidden = new (string Token, string Human)[]
        {
            ("arm-A", "метка плеча A"),
            ("arm-B", "метка плеча B"),
            ("armId", "поле имени плеча"),
            ("1e-05", "значение фактора одна стотысячная"),
            ("3e-05", "значение фактора три стотысячных"),
            ("0.00001", "значение фактора одна стотысячная"),
            ("0.00003", "значение фактора три стотысячных"),
            ("learningRate", "имя фактора"),
            ("before", "имя стадии до обновления"),
            ("after", "имя стадии после обновления"),
            ("expected", "ожидаемый исход"),
            ("damaged", "имя порчи"),
            ("corrupt", "имя порчи"),
            ("retention", "вид строки панели"),
            ("exam", "вид строки панели"),
        };

        foreach (var item in forbidden)
        {
            if (serialized.Contains(item.Token, StringComparison.OrdinalIgnoreCase))
                findings.Add("во входе оценщика найден запрещённый след: " + item.Human + " (" + item.Token + ")");
        }

        if (fields.Length != 4)
            findings.Add("во входной записи оценщика не четыре поля, а " + fields.Length.ToString(CultureInfo.InvariantCulture));

        var expectedFields = new[] { "Answer", "Gold", "OpaqueId", "Prompt" };
        if (!fields.SequenceEqual(expectedFields, StringComparer.Ordinal))
            findings.Add("набор полей входной записи отличается от разрешённого");

        return (findings.Count == 0, findings.ToArray(), fields.Length, fields);
    }

    // An opaque key of the case: a truncated SHA-256 of the name of the arm, the stage and
    // the row. The names of the arm and the stage do not get into the key itself in a readable form, and
    // the primitive is named explicitly: it is not `String.GetHashCode`.
    public static string OpaqueKey(string armId, string stage, string rowId)
        => LrStepVectorCopy.ShaText("P11901|" + armId + "|" + stage + "|" + rowId)[..16];

    // A human explanation of the threshold of degeneration by one phrase.
    public static string DegeneracyHuman(string bestConstant, int rows, int total)
        => "постоянный ответчик, который всегда отвечает знаком «" + bestConstant + "», закрывает "
           + rows.ToString(CultureInfo.InvariantCulture) + " строк из "
           + total.ToString(CultureInfo.InvariantCulture)
           + "; любое заявление о точности сравнивается с этим порогом, а не с нулём";

    // A reading back of the text of the evidence: the marks of a spoiled encoding.
    public static string[] MojibakeMarkers(string text)
    {
        var markers = new[] { "Ð", "Ñ", "Â", "â\u0080\u0099", "â\u0080\u009c", "�" };
        var found = new List<string>();
        foreach (var marker in markers)
            if (text.Contains(marker, StringComparison.Ordinal))
                found.Add(marker);
        return found.ToArray();
    }

    // The check of the format of the text of the evidence before the return of the package: without a byte
    // order mark, with a single line feed and without trailing spaces.
    public static (bool Clean, string[] Findings) EvidenceTextFormat(string text)
    {
        var findings = new List<string>();
        if (text.StartsWith('﻿')) findings.Add("найдена метка порядка байтов");
        if (text.Contains('\r')) findings.Add("найден возврат каретки");
        foreach (var line in text.Split('\n'))
            if (line.Length > 0 && (line[^1] == ' ' || line[^1] == '\t'))
            {
                findings.Add("найдена строка с хвостовым пробелом");
                break;
            }
        var mojibake = MojibakeMarkers(text);
        if (mojibake.Length > 0) findings.Add("найдены метки испорченной кодировки: " + string.Join(", ", mojibake));
        return (findings.Count == 0, findings.ToArray());
    }

    // A service assembly of the string of the fingerprint of the answers of the panel.
    public static string AnswersFingerprint(IEnumerable<string> answers)
    {
        var builder = new StringBuilder();
        foreach (var answer in answers) builder.Append(answer).Append('|');
        return LrStepVectorCopy.ShaText(builder.ToString());
    }
}
