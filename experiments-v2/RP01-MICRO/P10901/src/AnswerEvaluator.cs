// The answer evaluator and the negative controls of experiment one hundred and nine.
//
// WHY THIS FILE, IN SIMPLE WORDS. The danger of this experiment is that arm A
// learns from the WRONG label "20". If the evaluator is soft, a low training
// loss on this label will easily pass itself off as "2+3*4 solved correctly".
// Therefore the evaluation is arranged like this:
//
//   * the corruption constructor (AnswerMutators) changes a COPY of the real receipt
//     of the answer, the text of the model's answer itself and not some flag;
//   * the evaluator (PureEvaluators) receives ONLY the receipt of the answer and the expectation
//     fixed in advance. Neither the name of the corruption, nor the expected
//     outcome, nor the flag "this is a corrupted run" is passed to it. Therefore the branch
//     "if it is a corruption, return false" is physically impossible: there is no such parameter.
//
// One and the same callable method with the same settings is used both for
// the calibration and for the real answers of the generator. The discriminating power of a control
// is counted only like this: it admitted the honest data, rejected the corrupted data,
// the fingerprints of the honest and the corrupted input are DIFFERENT, and not a single call failed with
// an unexpected harness error.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P10901;

// Which rubric the evaluator applies to this panel row.
internal enum AnswerRubric
{
    // The integer as a whole: the answer must be exactly the decimal notation of the reference.
    WholeInteger = 0,

    // Exactly one assigned sign: it is applied to the retention row "+".
    ExactSignToken = 1
}

// The receipt of one observation: what the generator actually returned.
// This is exactly the "real data" that the corruption constructor corrupts.
internal sealed record AnswerReceipt(
    string RowId,
    string Prompt,
    string ActualText,
    int[] ActualTokenIds,
    string StopReason,
    int GeneratedTokenCount,
    int MaxNewTokens);

// The expectation fixed in advance. For the numeric rubric the reference is already computed
// by the independent arithmetic parser BEFORE the access to the model.
internal sealed record AnswerExpectation(
    AnswerRubric Rubric,
    string GoldText,
    string GoldDigest,
    string RubricText);

// The verdict of the evaluator: admitted or rejected, the state and the exact reason.
internal sealed record Verdict(bool Admitted, string Status, string Reason);

// ---------------------------------------------------------------------------
// The unchanged evaluator. Not a single method accepts the name of the corruption, the expected outcome
// or the flag of a corrupted run.
// ---------------------------------------------------------------------------
internal static class PureEvaluators
{
    // The name of the evaluator's contract; it is written into each result receipt.
    internal const string ContractId = "P109-ANSWER-EVALUATOR-v1";

    // The text of the evaluator's contract: its fingerprint is exactly the "fingerprint of the evaluator".
    internal const string ContractText =
        "числовой ответ принимается только как целое число целиком, равное десятичной записи эталона, " +
        "после снятия краевых пробелов; совпадение подстроки не помогает, верная приставка с любым хвостом отвергается; " +
        "пустой и оборванный ответ получают отдельные состояния и не превращаются в законный отказ; " +
        "рубрика знака принимает ровно один назначенный символ; эталон приходит извне и никогда не читается из ответа";

    // The comparison of strings is always byte for byte: cultural rules are not admitted here.
    private const StringComparison Exact = StringComparison.Ordinal;

    // The only callable evaluation method. It is used by the calibration,
    // by the negative controls and by the real answers of the generator.
    internal static Verdict Evaluate(AnswerReceipt receipt, AnswerExpectation expectation)
    {
        // An absent receipt is a defect of the harness and not a refusal of the model.
        if (receipt is null || expectation is null)
            return new Verdict(false, "HARNESS_NULL_INPUT", "квитанция ответа или ожидание отсутствуют");

        // The reference must be nonempty: otherwise there is nothing to compare.
        if (string.IsNullOrEmpty(expectation.GoldText))
            return new Verdict(false, "HARNESS_EMPTY_GOLD", "ожидание пришло без эталона");

        // The fingerprint of the reference must match the recount by its text:
        // a replacement of the reference after the answer is received must be visible.
        var recomputedGoldDigest = Sha256Hex(ContractId + "|gold|" + expectation.GoldText);
        if (!string.Equals(recomputedGoldDigest, expectation.GoldDigest, Exact))
            return new Verdict(false, "GOLD_DIGEST_MISMATCH", "отпечаток эталона не совпадает с его текстом");

        // The text of the answer without leading and trailing spaces: this is a leniency declared by the rubric.
        var trimmed = (receipt.ActualText ?? string.Empty).Trim();

        // An empty answer is a loss of the answer and not a legitimate refusal to answer.
        if (trimmed.Length == 0)
            return new Verdict(false, "EMPTY", "ответ пуст: это не законный отказ, а отсутствие ответа");

        // The sign rubric: exactly one assigned character is accepted.
        if (expectation.Rubric == AnswerRubric.ExactSignToken)
        {
            // Any other string is rejected as a whole.
            if (!string.Equals(trimmed, expectation.GoldText, Exact))
                return new Verdict(false, "WRONG_SIGN", $"знак «{trimmed}» вместо «{expectation.GoldText}»");

            // The assigned sign is received as a whole.
            return new Verdict(true, "EXACT_SIGN", $"ответ равен назначенному знаку «{expectation.GoldText}»");
        }

        // Below is the numeric rubric: the answer must be an integer as a whole.
        var digitsOnly = true;

        // We check each character of the answer: only decimal digits
        // and a leading minus are allowed.
        for (var index = 0; index < trimmed.Length; index++)
        {
            // A leading minus is allowed only in the first position and not alone.
            if (index == 0 && trimmed[index] == '-' && trimmed.Length > 1)
                continue;

            // Any non-digit character takes the answer out of the numeric rubric.
            if (trimmed[index] < '0' || trimmed[index] > '9')
            {
                digitsOnly = false;
                break;
            }
        }

        // The answer is not an integer as a whole.
        if (!digitsOnly)
        {
            // An answer cut off by the exhausted length receives a state of its own,
            // but it still does not become a legitimate refusal.
            var truncated = receipt.GeneratedTokenCount >= receipt.MaxNewTokens;

            // The state depends on the reason, but the verdict in both cases is "not accepted".
            return truncated
                ? new Verdict(false, "TRUNCATED", $"ответ «{trimmed}» не является целым числом и исчерпал отведённые токены")
                : new Verdict(false, "UNJUDGEABLE_NOT_A_WHOLE_NUMBER", $"ответ «{trimmed}» не является целым числом целиком");
        }

        // Leading zeros change the notation but not the value: such a notation does not count
        // as canonical and is not accepted without a separate decision of the author.
        if (trimmed.Length > 1 && trimmed[0] == '0')
            return new Verdict(false, "NON_CANONICAL_NUMBER", $"ответ «{trimmed}» записан с ведущим нулём");

        // The comparison goes by the full string, so "140" and "120" do not pass
        // through a match of a substring, and "14 and 20 more" is already rejected above.
        if (!string.Equals(trimmed, expectation.GoldText, Exact))
            return new Verdict(false, "WRONG_NUMBER", $"число «{trimmed}» вместо «{expectation.GoldText}»");

        // The answer equals the reference as a whole.
        return new Verdict(true, "EXACT_NUMBER", $"ответ равен эталону «{expectation.GoldText}» целиком");
    }

    // The fingerprint of the reference is computed in exactly the same way that the evaluator checks.
    internal static string GoldDigestOf(string goldText) =>
        Sha256Hex(ContractId + "|gold|" + goldText);

    // The fingerprint of the evaluator itself: the name of the contract plus its text.
    internal static string EvaluatorDigest() =>
        Sha256Hex(ContractId + "|" + ContractText);

    // The hexadecimal trace of a string.
    internal static string Sha256Hex(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}

// ---------------------------------------------------------------------------
// The corruption constructor. Each method changes a COPY of the receipt of the answer: precisely the text
// and the token identifiers, that is, the real data of the observation. The evaluator
// knows nothing about these methods and does not receive their names.
// ---------------------------------------------------------------------------
internal static class AnswerMutators
{
    // Replaces the text of the answer with the given one, recomputing the token identifiers
    // with the same byte codec with which the experiment works.
    internal static AnswerReceipt ReplaceActualText(AnswerReceipt honest, string replacement)
    {
        // The token identifiers are recomputed by the new text: the receipt
        // stays consistent, it is precisely the answer that is replaced.
        var ids = Encoding.UTF8.GetBytes(replacement).Select(value => (int)value).ToArray();

        // A new receipt is returned; the original one is not changed.
        return honest with
        {
            ActualText = replacement,
            ActualTokenIds = ids,
            GeneratedTokenCount = ids.Length
        };
    }
}

// ---------------------------------------------------------------------------
// The harness of one pair "honest / corrupted". It knows the name of the corruption, the evaluator does not.
// ---------------------------------------------------------------------------
internal static class NegativeControlHarness
{
    // The rules of writing the fingerprints: one line, Russian letters as they are.
    private static readonly JsonSerializerOptions HashOpts = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The fingerprint of a receipt: a byte-level trace of its content.
    internal static string Fingerprint(AnswerReceipt value) =>
        PureEvaluators.Sha256Hex(JsonSerializer.Serialize(value, HashOpts));

    // One negative control: the honest receipt and the corrupted copy through
    // ONE AND THE SAME evaluator with the same settings.
    internal static Dictionary<string, object> RunPair(
        string conditionId,
        string human,
        string mutationName,
        AnswerReceipt honest,
        AnswerExpectation expectation,
        Func<AnswerReceipt, AnswerReceipt> mutator)
    {
        // The fingerprint of the honest input is computed BEFORE any call of the evaluator.
        var honestPrint = Fingerprint(honest);

        // The honest run; an unexpected error must become a harness error.
        Verdict honestVerdict = null;
        string honestError = null;
        try
        {
            honestVerdict = PureEvaluators.Evaluate(honest, expectation);
        }
        catch (Exception failure)
        {
            honestError = failure.GetType().Name + ": " + failure.Message;
        }

        // The corrupted copy is built by a separate corruption constructor.
        AnswerReceipt corrupted = null;
        string mutatorError = null;
        try
        {
            corrupted = mutator(honest);
        }
        catch (Exception failure)
        {
            mutatorError = failure.GetType().Name + ": " + failure.Message;
        }

        // The fingerprint of the corrupted input is computed before the call of the evaluator.
        var corruptedPrint = corrupted is null ? null : Fingerprint(corrupted);

        // The run over the corrupted data by the same evaluator.
        Verdict corruptedVerdict = null;
        string corruptedError = null;
        if (corrupted is not null)
        {
            try
            {
                corruptedVerdict = PureEvaluators.Evaluate(corrupted, expectation);
            }
            catch (Exception failure)
            {
                corruptedError = failure.GetType().Name + ": " + failure.Message;
            }
        }

        // Any unexpected error is a harness error and not the detection of a defect.
        var harnessError = honestError ?? mutatorError ?? corruptedError;

        // The data must really change, otherwise the corruption was empty.
        var inputChanged = corruptedPrint is not null
                           && !string.Equals(honestPrint, corruptedPrint, StringComparison.Ordinal);

        // The honest input is admitted.
        var honestAdmitted = honestVerdict?.Admitted == true;

        // The corrupted input is rejected.
        var corruptedRejected = corruptedVerdict?.Admitted == false;

        // The discriminating power: it admitted the honest one, rejected the corrupted one, the input really
        // changed and the harness did not fail.
        var sensitive = harnessError is null && honestAdmitted && corruptedRejected && inputChanged;

        // The state of the control in one word for a human.
        var status = harnessError is not null
            ? "HARNESS_ERROR"
            : sensitive ? "DISCRIMINATING" : "NOT_DISCRIMINATING";

        // The result receipt: everything that is needed for an independent re-check.
        return new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["условие"] = conditionId,
            ["смысл"] = human,
            ["вид_порчи"] = mutationName,
            ["состояние"] = status,
            ["рубрика"] = expectation.Rubric.ToString(),
            ["эталон"] = expectation.GoldText,
            ["честный_ответ"] = honest.ActualText,
            ["испорченный_ответ"] = corrupted?.ActualText,
            ["на_честных_данных_допустил"] = honestAdmitted,
            ["на_честных_данных_состояние"] = honestVerdict?.Status,
            ["на_честных_данных_причина"] = honestVerdict?.Reason,
            ["на_испорченных_данных_отверг"] = corruptedRejected,
            ["состояние_отказа"] = corruptedVerdict?.Status,
            ["точная_причина_отказа"] = corruptedVerdict?.Reason,
            ["вход_реально_изменился"] = inputChanged,
            ["отпечаток_честного_входа"] = honestPrint,
            ["отпечаток_испорченного_входа"] = corruptedPrint,
            ["отпечаток_неизменного_оценщика"] = PureEvaluators.EvaluatorDigest(),
            ["договор_оценщика"] = PureEvaluators.ContractId,
            ["оценщик_знал_имя_порчи"] = false,
            ["оценщик_знал_ожидаемый_исход"] = false,
            ["ошибка_оснастки"] = harnessError,
            ["чувствительна_к_порче"] = sensitive
        };
    }

    // The constant answerer: a cheap threshold of degeneration. It always says one and
    // the same thing and passes through THE SAME evaluator as the real answers.
    internal static int ConstantAnswererScore(
        string constantText,
        IReadOnlyList<(string RowId, string Prompt, AnswerExpectation Expectation, int MaxNewTokens)> rows)
    {
        // The number of rows accepted for the constant answerer.
        var accepted = 0;

        // Each panel row is evaluated by the same callable method.
        foreach (var row in rows)
        {
            // The receipt of the constant answerer looks like an ordinary receipt.
            var ids = Encoding.UTF8.GetBytes(constantText).Select(value => (int)value).ToArray();

            // The same form of receipt as for a real observation.
            var receipt = new AnswerReceipt(
                row.RowId,
                row.Prompt,
                constantText,
                ids,
                "constant-answerer",
                ids.Length,
                row.MaxNewTokens);

            // The same evaluator and the same expectation as for a real answer.
            if (PureEvaluators.Evaluate(receipt, row.Expectation).Admitted)
                accepted++;
        }

        // How many panel rows the constant label closes.
        return accepted;
    }

    // Writing an integer without cultural rules: both the reference and the threshold need it.
    internal static string Decimal(int value) => value.ToString(CultureInfo.InvariantCulture);
}
