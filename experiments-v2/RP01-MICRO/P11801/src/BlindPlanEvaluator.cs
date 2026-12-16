// Experiment one hundred and eighteen. The blind evaluator of answers and the control of its blindness.
//
// Why it is blind. If the evaluator sees which arm gave an answer or which outcome is expected of it,
// it stops measuring the mechanism and begins to confirm the design. In experiment one hundred and sixteen the first
// launch failed exactly this control: a computed property of the record of a pair got into the serialized
// input and directly gave out the answer. In experiment one hundred and seventeen the field "the refusal is legitimate" had to be removed because
// it reported the expected outcome. Therefore here the record of the evaluator consists of EXACTLY four fields
// and not a single computed property.
//
// What the evaluator sees: an opaque key of the case, the original request, the reference of the task and the actual answer.
// What the evaluator does not see: the name of the arm (A or B), the name of the mode, the name of the edit, the order of presentation,
// the path of the answer, the confidence and the expected outcome.
//
// The honest boundary of this control named directly. The field with the actual answer contains the text
// that the mechanism really gave out, and inside this text there is a line with the name of the mode because
// the mechanism itself put it there. This is a part of the object being evaluated and not a field of the record, and the outcome is not
// derived from it: the reference is one and the same for all cases of one row of the panel, so the name of the mode does not
// say whether the answer is right or not. Therefore the check of leaks reads THE NAMES of all fields and THE VALUES of all
// fields except the field of the actual answer and separately requires that the set of fields be exactly
// the assigned one.

namespace P11801Experiment;

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// The record for the blind evaluator. Exactly four fields, not a single computed property.
/// </summary>
public sealed class BlindCaseRecord
{
    [JsonPropertyName("case_id")]
    public string CaseId { get; init; } = string.Empty;

    [JsonPropertyName("source")]
    public string Source { get; init; } = string.Empty;

    [JsonPropertyName("gold")]
    public string Gold { get; init; } = string.Empty;

    [JsonPropertyName("actual")]
    public string Actual { get; init; } = string.Empty;
}

/// <summary>The verdict of the blind evaluator over one case.</summary>
public sealed class BlindVerdict
{
    [JsonPropertyName("case_id")]
    public string CaseId { get; init; } = string.Empty;

    [JsonPropertyName("outcome")]
    public string Outcome { get; init; } = string.Empty;

    [JsonPropertyName("satisfies_gold")]
    public bool SatisfiesGold { get; init; }

    [JsonPropertyName("reason")]
    public string Reason { get; init; } = string.Empty;
}

/// <summary>The outcome of the check of the blindness of the input of the evaluator.</summary>
public sealed class BlindLeakCheck
{
    [JsonPropertyName("passed")]
    public bool Passed { get; init; }

    [JsonPropertyName("leaked")]
    public IReadOnlyList<string> Leaked { get; init; } = Array.Empty<string>();

    [JsonPropertyName("checked_terms")]
    public IReadOnlyList<string> CheckedTerms { get; init; } = Array.Empty<string>();

    [JsonPropertyName("allowed_fields")]
    public IReadOnlyList<string> AllowedFields { get; init; } = Array.Empty<string>();

    [JsonPropertyName("actual_fields")]
    public IReadOnlyList<string> ActualFields { get; init; } = Array.Empty<string>();

    [JsonPropertyName("computed_properties_found")]
    public int ComputedPropertiesFound { get; init; }

    [JsonPropertyName("input_length_chars")]
    public int InputLengthChars { get; init; }

    [JsonPropertyName("human_meaning")]
    public string HumanMeaning { get; init; } = string.Empty;

    [JsonPropertyName("boundary_note")]
    public string BoundaryNote { get; init; } = string.Empty;
}

/// <summary>
/// The reference of one row of the panel: which steps must be in the plan and in which order.
/// </summary>
public sealed class PlanGold
{
    [JsonPropertyName("human_text")]
    public string HumanText { get; init; } = string.Empty;

    [JsonPropertyName("required_ordered_steps")]
    public IReadOnlyList<string> RequiredOrderedSteps { get; init; } = Array.Empty<string>();
}

/// <summary>
/// The blind evaluator: it checks that the body of the plan has the assigned steps and that their order is not the reverse one.
/// The check goes over the body of the plan WITHOUT the line of the echo of the request, so a verbatim repetition of the needed phrase
/// inside the request itself is not counted as a performed step.
/// </summary>
public static class BlindPlanEvaluator
{
    /// <summary>The terms that must not be in the input of the evaluator.</summary>
    public static readonly string[] ForbiddenTerms =
    {
        "arm", "Arm", "arm-a", "arm-b", "payload", "payloadName", "variant",
        "mode1", "mode2", "Mode1", "Mode2", "Mode1LearnedFlowGrounding", "Mode2Generalization",
        "expected", "Expected", "verdict", "Verdict", "outcome", "Outcome",
        "satisfies", "SatisfiesGold", "correct", "Correct", "semanticallyCorrect",
        "repair", "repaired", "fixed", "product", "copy", "control", "degenerate",
        "route", "RouteMode", "confidence", "Confidence", "style_source", "styleSource",
        "pair_id", "pairId", "PairId", "nearest", "Nearest", "score", "Score",
        "cold", "trained", "lesson", "swap", "a_arm", "b_arm"
    };

    private static readonly string[] AllowedFieldNames = { "case_id", "source", "gold", "actual" };

    /// <summary>
    /// A stable opaque key of the case on THE NAMED primitive FNV-1a, 64 bits.
    /// The string GetHashCode is forbidden here: it is randomized per process and between launches
    /// gives different values, that is, determinism cannot be proven on it.
    /// </summary>
    public static string Fnv1a64(string text)
    {
        const ulong offsetBasis = 14695981039346656037UL;
        const ulong prime = 1099511628211UL;
        var hash = offsetBasis;
        foreach (var b in Encoding.UTF8.GetBytes(text ?? string.Empty))
        {
            hash ^= b;
            hash *= prime;
        }
        return hash.ToString("x16");
    }

    /// <summary>
    /// The control of blindness. It is performed BEFORE the first call of the evaluator. It reads the names of all fields and
    /// the values of all fields except the field of the actual answer and requires exactly the assigned set of fields.
    /// </summary>
    public static BlindLeakCheck CheckBlindness(IReadOnlyList<BlindCaseRecord> records)
    {
        var options = new JsonSerializerOptions { WriteIndented = false };
        var leaked = new List<string>();
        var actualFields = new List<string>();
        var computed = 0;
        var totalLength = 0;

        // The set of fields is read from the type of the record itself: a computed property would be visible here.
        foreach (var property in typeof(BlindCaseRecord).GetProperties())
        {
            var name = property.GetCustomAttributes(typeof(JsonPropertyNameAttribute), false)
                .Cast<JsonPropertyNameAttribute>()
                .Select(attribute => attribute.Name)
                .FirstOrDefault() ?? property.Name;
            actualFields.Add(name);
            // A computed property is a property without its own storage (there is no set/init).
            if (property.GetSetMethod(nonPublic: true) is null)
                computed++;
        }

        foreach (var record in records)
        {
            var serialized = JsonSerializer.Serialize(record, options);
            totalLength += serialized.Length;

            // The values of all fields EXCEPT the actual answer: it is the object being evaluated.
            var inspected = string.Join(
                " \u0001 ",
                new[] { record.CaseId, record.Source, record.Gold });

            foreach (var term in ForbiddenTerms)
            {
                if (inspected.Contains(term, StringComparison.OrdinalIgnoreCase))
                    leaked.Add($"значение поля (кроме ответа) содержит «{term}» в случае {record.CaseId}");
            }
        }

        // The names of the fields are checked once: they are the same in all records.
        foreach (var field in actualFields)
        {
            if (!AllowedFieldNames.Contains(field, StringComparer.Ordinal))
                leaked.Add($"во входе есть лишнее поле «{field}»");
        }
        foreach (var required in AllowedFieldNames)
        {
            if (!actualFields.Contains(required, StringComparer.Ordinal))
                leaked.Add($"во входе нет обязательного поля «{required}»");
        }
        if (computed > 0)
            leaked.Add($"во входе есть вычисляемых свойств: {computed}");

        return new BlindLeakCheck
        {
            Passed = leaked.Count == 0,
            Leaked = leaked,
            CheckedTerms = ForbiddenTerms,
            AllowedFields = AllowedFieldNames,
            ActualFields = actualFields,
            ComputedPropertiesFound = computed,
            InputLengthChars = totalLength,
            HumanMeaning = "вход оценщика проверен до запуска: в нём не должно быть ни имени плеча, "
                + "ни имени режима, ни имени правки, ни ожидаемого исхода, ни вычисляемых свойств",
            BoundaryNote = "поле фактического ответа содержит текст, выданный механизмом, и строка "
                + "имени режима внутри него положена самим механизмом; это часть оцениваемого "
                + "предмета, а не поле записи, и исход из неё не выводится, потому что эталон "
                + "одной строки панели одинаков для всех её случаев"
        };
    }

    /// <summary>
    /// The analysis of one record. ONLY the free text of the plan is evaluated, without the template.
    /// </summary>
    public static BlindVerdict Evaluate(BlindCaseRecord record, PlanGold gold)
    {
        var scored = StripScaffold(record.Actual);

        if (string.IsNullOrWhiteSpace(scored))
        {
            return new BlindVerdict
            {
                CaseId = record.CaseId,
                Outcome = "ответ пуст",
                SatisfiesGold = false,
                Reason = "в ответе нет ни одной строки, кроме служебных"
            };
        }

        var missing = new List<string>();
        var positions = new List<int>();
        foreach (var step in gold.RequiredOrderedSteps)
        {
            var index = scored.IndexOf(step, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
                missing.Add(step);
            else
                positions.Add(index);
        }

        if (missing.Count > 0)
        {
            return new BlindVerdict
            {
                CaseId = record.CaseId,
                Outcome = "в теле плана нет назначенных шагов",
                SatisfiesGold = false,
                Reason = "не найдено шагов: " + string.Join("; ", missing)
            };
        }

        for (var i = 1; i < positions.Count; i++)
        {
            if (positions[i] <= positions[i - 1])
            {
                return new BlindVerdict
                {
                    CaseId = record.CaseId,
                    Outcome = "шаги есть, но порядок обратный",
                    SatisfiesGold = false,
                    Reason = "шаг «" + gold.RequiredOrderedSteps[i] + "» стоит не позже предыдущего"
                };
            }
        }

        return new BlindVerdict
        {
            CaseId = record.CaseId,
            Outcome = "все назначенные шаги на месте и в нужном порядке",
            SatisfiesGold = true,
            Reason = "найдены шаги: " + string.Join("; ", gold.RequiredOrderedSteps)
        };
    }

    /// <summary>
    /// The degenerate evaluator of the first level: it judges only by the template, that is, by the presence of the name
    /// of the mode and of the reference to the number of the lesson. Needed to measure the threshold of degeneration of the acceptance.
    /// </summary>
    public static bool DegenerateByScaffold(string actual)
        => actual.Contains("mode=", StringComparison.Ordinal);

    /// <summary>
    /// The degenerate evaluator of the second level: like the product evaluation, one check for the occurrence
    /// of the whole reference as a whole, without an analysis of the steps and the order and without deleting the echo of the request.
    /// </summary>
    public static bool DegenerateByWholeGoldContains(string actual, PlanGold gold)
        => actual.Contains(gold.HumanText, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Removes the service line of the echo of the request. Without this a verbatim repetition of the needed phrase inside
    /// the request itself would be counted as a performed step of the plan.
    /// It is left as a separate part for readability; the full deletion of the template is done by StripScaffold.
    /// </summary>
    public static string StripPromptEcho(string actual)
        => string.Join(
            "\n",
            (actual ?? string.Empty)
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Split('\n')
                .Where(line => !line.StartsWith("prompt=", StringComparison.Ordinal)));

    /// <summary>
    /// Leaves only the free text of the plan, removing the whole template of the answer.
    ///
    /// Why this is needed and which OWN error it repairs. In the first count the rubric read the whole
    /// answer as a whole, together with the template. Because of this the common word of the assigned step "ledger"
    /// matched the service line "title=Approval ledger plan" that stands ABOVE the plan
    /// itself, and the right answer "Validate approval before writing the ledger…" received the verdict
    /// "the steps are there, but the order is reversed". This is a defect of the meter and not of the mechanism: the reference must not
    /// be changed, so the meter is corrected. The card of the experiment directly requires checking the obligatory
    /// steps and the forbidden order INDEPENDENTLY OF THE TEMPLATE (subcase P118.4).
    ///
    /// What is considered a template: an assignment line of the form "name=value" (flow_ref, confidence,
    /// intent, prompt, title, mode, flow_scope, phase_scope, approval_gate, save_state,
    /// style_source, FLOW_REF, TITLE) and a heading line of one word in upper case.
    /// Everything else is the free text of the plan, and only it is evaluated.
    /// </summary>
    public static string StripScaffold(string actual)
        => string.Join(
            "\n",
            (actual ?? string.Empty)
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Split('\n')
                .Where(line => !IsScaffoldLine(line)));

    private static bool IsScaffoldLine(string line)
    {
        var text = (line ?? string.Empty).Trim();
        if (text.Length == 0)
            return true;

        // An assignment line "name=value": a name of letters, digits and underscores before the equality sign.
        var equals = text.IndexOf('=');
        if (equals > 0)
        {
            var name = text[..equals];
            if (name.All(ch => char.IsLetterOrDigit(ch) || ch == '_'))
                return true;
        }

        // A heading line: one word of capital letters, digits and underscores.
        return text.All(ch => char.IsUpper(ch) || char.IsDigit(ch) || ch == '_')
            && text.Any(char.IsUpper);
    }
}
