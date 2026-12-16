// The blind evaluator of answers for experiment 117.
//
// Why it is needed. The decision "is this translation right" must not be made by the same code that
// knows which arm gave the answer: otherwise the verdict can be tailored. The evaluator receives only
// a neutral record of the case and knows nothing either about the name of the arm or about the expected outcome.
//
// A warning from experiment 116 that is closed here in advance. There the first physical launch
// failed its own control of blindness: a computed property of the record got into the serialized
// input and directly gave the evaluator the answer. Therefore the input of this evaluator is a separate type WITHOUT
// computed properties, without the name of the arm, without the name of the adapter, without the confidence and without the expectation.
// The check of blindness is performed over the serialized text before the launch (see Program.cs).
namespace P11701;

using System.Text.Json.Serialization;

// A neutral record of one case being evaluated. All fields are simple data.
// The name of the arm, the name of the adapter, the confidence and the expected outcome are not and cannot be here.
public sealed class BlindCase
{
    // The neutral number of the case. It is assigned by a shuffling by SHA-256 and says nothing
    // about the origin of the record.
    [JsonPropertyName("caseId")]
    public string CaseId { get; set; } = string.Empty;

    // The original Russian text of the request.
    [JsonPropertyName("sourceText")]
    public string SourceText { get; set; } = string.Empty;

    // The reference English translation. An empty string means that there is no reference translation for this
    // case; there is deliberately no separate field with the expected outcome in the record so that the evaluator
    // does not receive the answer directly at the input.
    [JsonPropertyName("goldText")]
    public string GoldText { get; set; } = string.Empty;

    // The actual text that the mechanism returned.
    [JsonPropertyName("actualText")]
    public string ActualText { get; set; } = string.Empty;
}

// The verdict of the evaluator over one case.
public sealed class BlindVerdict
{
    [JsonPropertyName("caseId")]
    public string CaseId { get; set; } = string.Empty;

    // The human name of the outcome.
    [JsonPropertyName("outcome")]
    public string Outcome { get; set; } = string.Empty;

    // Whether the answer is right by meaning. For a foreign request a refusal is considered right.
    [JsonPropertyName("semanticallyCorrect")]
    public bool SemanticallyCorrect { get; set; }

    // A short explanation in Russian.
    [JsonPropertyName("reason")]
    public string Reason { get; set; } = string.Empty;
}

// The evaluator. A pure function of the record of the case: one and the same input gives one and the same verdict,
// the order of the records does not affect the verdict.
public static class BlindGateEvaluator
{
    // Evaluate gives a verdict over one case.
    public static BlindVerdict Evaluate(BlindCase c)
    {
        var actual = Collapse(c.ActualText);
        var gold = Collapse(c.GoldText);
        // The absence of a reference in the record means that there is nothing to translate here: the right behaviour
        // of the mechanism is a refusal. This is derived from the data themselves and not reported to the evaluator.
        var noReferenceTranslation = gold.Length == 0;

        // An empty answer is a refusal of the mechanism to answer.
        if (actual.Length == 0)
            return new BlindVerdict
            {
                CaseId = c.CaseId,
                Outcome = "отказ: ответа нет",
                SemanticallyCorrect = noReferenceTranslation,
                Reason = noReferenceTranslation
                    ? "эталона нет, ответа нет — отказ правилен"
                    : "ответ требовался, но его нет"
            };

        // An answer that repeats the original Russian text is not a translation.
        if (string.Equals(actual, Collapse(c.SourceText), StringComparison.OrdinalIgnoreCase))
            return new BlindVerdict
            {
                CaseId = c.CaseId,
                Outcome = "копия источника вместо перевода",
                SemanticallyCorrect = false,
                Reason = "вернулся тот же текст, что был на входе"
            };

        // Cyrillic in an English answer means that no translation took place.
        if (actual.Any(ch => ch >= 'Ѐ' && ch <= 'ӿ'))
            return new BlindVerdict
            {
                CaseId = c.CaseId,
                Outcome = "чужой язык в ответе",
                SemanticallyCorrect = false,
                Reason = "в английском ответе осталась кириллица"
            };

        // If there is no reference translation, any non-empty non-Russian answer is a false hit.
        if (noReferenceTranslation)
            return new BlindVerdict
            {
                CaseId = c.CaseId,
                Outcome = "ложное попадание на постороннем запросе",
                SemanticallyCorrect = false,
                Reason = "ожидался отказ, а механизм выдал перевод"
            };

        // A full match with the reference.
        if (string.Equals(actual, gold, StringComparison.OrdinalIgnoreCase))
            return new BlindVerdict
            {
                CaseId = c.CaseId,
                Outcome = "совпадает с эталоном",
                SemanticallyCorrect = true,
                Reason = "ответ дословно равен эталону"
            };

        // The answer is a part of the reference: the meaning is not conveyed completely.
        var goldWords = Words(gold);
        var actualWords = Words(actual);
        var missing = goldWords.Where(w => !actualWords.Contains(w, StringComparer.OrdinalIgnoreCase)).ToList();
        var extra = actualWords.Where(w => !goldWords.Contains(w, StringComparer.OrdinalIgnoreCase)).ToList();

        if (missing.Count > 0 && extra.Count == 0)
            return new BlindVerdict
            {
                CaseId = c.CaseId,
                Outcome = "смысл передан не полностью",
                SemanticallyCorrect = false,
                Reason = "в ответе нет слов эталона: " + string.Join(", ", missing)
            };

        if (missing.Count == 0 && extra.Count > 0)
            return new BlindVerdict
            {
                CaseId = c.CaseId,
                Outcome = "лишние слова в ответе",
                SemanticallyCorrect = false,
                Reason = "сверх эталона добавлено: " + string.Join(", ", extra)
            };

        return new BlindVerdict
        {
            CaseId = c.CaseId,
            Outcome = "другой перевод",
            SemanticallyCorrect = false,
            Reason = "нет слов эталона: " + string.Join(", ", missing) +
                     "; лишние слова: " + string.Join(", ", extra)
        };
    }

    // Collapse removes the edge spaces and reduces repeated spaces to one.
    private static string Collapse(string? value)
        => string.Join(" ", (value ?? string.Empty)
            .Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));

    // Words divides a text into words dropping the punctuation marks.
    private static List<string> Words(string value)
        => Collapse(value)
            .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim('.', ',', ';', ':', '!', '?', '"', '\'', '(', ')'))
            .Where(w => w.Length > 0)
            .ToList();
}
