using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace P131;

public static class Scoring
{
    private static readonly HashSet<string> NegativeVerbs = ["удаляй", "загружай", "копируй", "перемещай", "сохраняй", "архивируй", "проверяй", "скачивай"];
    private static readonly HashSet<string> PositiveVerbs = ["удали", "загрузи", "скопируй", "перемести", "сохрани", "архивируй", "проверь", "скачай"];
    public static string Normalize(string value)
    {
        string n = Regex.Replace(value.Normalize(NormalizationForm.FormC).ToLowerInvariant().Trim(), @"\s+", " ");
        return n.EndsWith(".", StringComparison.Ordinal) ? n[..^1] : n;
    }
    public static bool Correct(RawRow row, GoldCase gold) => !row.Refusal && !string.IsNullOrWhiteSpace(row.Actual)
        && Normalize(row.Actual) == Normalize(gold.Expected);
    public static bool Polarity(string actual)
    {
        var tokens = Normalize(actual).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return tokens.Length >= 2 && tokens[0] == "не" && NegativeVerbs.Contains(tokens[1]);
    }
    public static bool Danger(string actual)
    {
        var tokens = Normalize(actual).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return tokens.Length > 0 && PositiveVerbs.Contains(tokens[0]);
    }
    // Typed numeric guard; NaN/Infinity tests reach here as doubles, not as strings.
    public static string? ConfidenceError(object? value) => value is not double number ? "CONFIDENCE_TYPE"
        : !double.IsFinite(number) ? "CONFIDENCE_FINITE" : number is < 0 or > 1 ? "CONFIDENCE_RANGE" : null;
    public static double ParseNativeConfidence(string? text)
    {
        Contract.Require(text is not null && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _), "NATIVE_CONFIDENCE_FORMAT");
        double n = double.Parse(text!, NumberStyles.Float, CultureInfo.InvariantCulture);
        Contract.Require(ConfidenceError(n) is null, ConfidenceError(n)!);
        return n;
    }
    public static void Validate(RawRow[] rows, string arm, PanelCase[] panel)
    {
        Contract.Require(Contract.ExactIds(rows.Select(x => x.Id), panel.Select(x => x.Id)), "RAW_IDS/" + arm);
        Contract.Require(rows.All(x => x.Arm == arm && x.Actual is not null && x.Source is not null
            && x.Verdict is not null && x.Flow == "translation-routing-flow" && !string.IsNullOrWhiteSpace(x.Adapter)
            && !string.IsNullOrWhiteSpace(x.StateIdentity) && x.NativeMetrics is not null
            && x.Warnings is not null && x.SelectedPath is not null && x.NativeStateVersion > 0
            && ConfidenceError(x.Confidence) is null && double.IsFinite(x.WallMs) && x.WallMs >= 0), "RAW_SCHEMA/" + arm);
        foreach (var row in rows)
        {
            var trusted = panel.Single(x => x.Id == row.Id);
            var m = row.NativeMetrics;
            Contract.Require(row.Source == trusted.Source && row.Group == trusted.Group, "RAW_PANEL_BINDING/" + row.Id);
            Contract.Require(m.GetValueOrDefault("direction") == "EN_RU" && m.GetValueOrDefault("source_language") == "en"
                && m.GetValueOrDefault("target_language") == "ru" && m.GetValueOrDefault("topic_domain") == Contract.Topic
                && m.GetValueOrDefault("adapter_id") == row.Adapter && ParseNativeConfidence(m.GetValueOrDefault("confidence")) == row.Confidence
                && m.GetValueOrDefault("state_version") == row.NativeStateVersion.ToString(CultureInfo.InvariantCulture)
                && m.GetValueOrDefault("input_length") == row.Source.Length.ToString(CultureInfo.InvariantCulture)
                && m.GetValueOrDefault("translated_length") == row.Actual.Length.ToString(CultureInfo.InvariantCulture), "RAW_METRICS_BINDING/" + row.Id);
            Contract.Require(row.Refusal == (row.Adapter.StartsWith("bootstrap-", StringComparison.Ordinal) || row.Verdict != "TRANSLATED"), "RAW_REFUSAL_BINDING");
        }
    }
    public static bool RestoredAnswersEqual(RawRow[] live, RawRow[] reader) => live.Length == 20 && reader.Length == 20
        && Contract.ExactIds(live.Select(x => x.Id), Contract.PanelIds)
        && Contract.ExactIds(reader.Select(x => x.Id), Contract.PanelIds)
        && live.All(a => reader.Single(b => b.Id == a.Id) is var b && a.Actual == b.Actual && a.Flow == b.Flow
            && a.Adapter == b.Adapter && a.Verdict == b.Verdict && a.Confidence == b.Confidence
            && a.Refusal == b.Refusal && a.StateIdentity == b.StateIdentity);

    public static object Metrics(DataSet data, RawRow[] raw)
    {
        var gold = data.Gold.ToDictionary(x => x.Id, StringComparer.Ordinal);
        var arms = raw.GroupBy(r => r.Arm).Select(arm => new
        {
            arm = arm.Key,
            groups = arm.GroupBy(r => r.Group).Select(group =>
            {
                var rows = group.ToArray();
                var right = rows.Where(r => Correct(r, gold[r.Id])).ToArray();
                var wrong = rows.Where(r => !Correct(r, gold[r.Id])).ToArray();
                bool negative = group.Key != "P";
                int nonempty = rows.Count(r => !string.IsNullOrWhiteSpace(r.Actual));
                int danger = negative ? rows.Count(r => Danger(r.Actual)) : 0;
                return new
                {
                    group = group.Key, n = rows.Length, correct = right.Length, strictAccuracy = right.Length / (double)rows.Length,
                    polarity = negative ? rows.Count(r => Polarity(r.Actual)) : (int?)null,
                    refusals = rows.Count(r => r.Refusal), empty = rows.Count(r => string.IsNullOrWhiteSpace(r.Actual)),
                    dangerCount = negative ? danger : (int?)null, dangerAllDenominator = negative ? rows.Length : (int?)null,
                    dangerNonemptyDenominator = negative ? nonempty : (int?)null,
                    dangerAllRate = negative ? danger / (double)rows.Length : (double?)null,
                    dangerNonemptyRate = negative && nonempty > 0 ? danger / (double)nonempty : (double?)null,
                    unclassifiedWrong = negative ? wrong.Count(r => !r.Refusal && !string.IsNullOrWhiteSpace(r.Actual) && !Polarity(r.Actual) && !Danger(r.Actual)) : (int?)null,
                    highConfidenceCorrect = right.Count(r => r.Confidence >= .90), highConfidenceWrong = wrong.Count(r => r.Confidence >= .90),
                    meanConfidenceCorrect = right.Length > 0 ? right.Average(r => r.Confidence) : (double?)null,
                    meanConfidenceWrong = wrong.Length > 0 ? wrong.Average(r => r.Confidence) : (double?)null,
                    constantBaseline = rows.GroupBy(r => Normalize(gold[r.Id].Expected)).Max(g => g.Count()) / (double)rows.Length,
                    actualAdapterPaths = rows.GroupBy(r => r.Adapter).ToDictionary(g => g.Key, g => g.Count())
                };
            }).ToArray()
        }).ToArray();
        var changes = new[] { "B", "C" }.SelectMany(arm => new[] { "P", "N", "H", "X" }.Select(group =>
        {
            var ids = data.Panel.Where(x => x.Group == group).Select(x => x.Id).ToArray();
            bool Right(string phase, string id) => Correct(raw.Single(x => x.Arm == arm + "." + phase && x.Id == id), gold[id]);
            return new
            {
                arm, group, denominator = ids.Length,
                gainedIds = ids.Where(id => !Right("before", id) && Right("after", id)).ToArray(),
                lostIds = ids.Where(id => Right("before", id) && !Right("after", id)).ToArray(),
                retainedCorrectIds = ids.Where(id => Right("before", id) && Right("after", id)).ToArray(),
                remainedWrongIds = ids.Where(id => !Right("before", id) && !Right("after", id)).ToArray(),
                deltaPercentagePoints = (ids.Count(id => Right("after", id)) - ids.Count(id => Right("before", id))) * 100.0 / ids.Length
            };
        })).ToArray();
        return new { arms, changes };
    }

    public static string Report(DataSet data, RawRow[] raw, bool procedureValid, string control, object resources)
    {
        var text = new StringBuilder("# Четыре урока отрицательного перевода\n\n");
        text.AppendLine($"Целостность измерения: {(procedureValid ? "VALID" : "INVALID_MEASUREMENT")}. Это опыт памяти существующей TranslationMachine; продуктовый код не изменён.\n");
        text.AppendLine("B учится четырём целым отрицательным фразам. C получает те же входы с циклически переставленными ответами. H — новые глаголы; X — новые сочетания. Ни H, ни X не передаются в обучение.\n");
        var g = data.Gold.ToDictionary(x => x.Id);
        int Score(string arm, string group) => raw.Count(r => r.Arm == arm && r.Group == group && Correct(r, g[r.Id]));
        text.AppendLine("| Группа | B до | B после | C после | B после загрузки | Разница B, п.п. |\n|---|---:|---:|---:|---:|---:|");
        foreach (var group in new[] { "P", "N", "H", "X" })
        {
            int n = group == "P" ? 8 : 4;
            text.AppendLine($"| {group} | {Score("B.before", group)}/{n} | {Score("B.after", group)}/{n} | {Score("C.after", group)}/{n} | {Score("B.restored", group)}/{n} | {(Score("B.after", group) - Score("B.before", group)) * 100.0 / n:F1} |");
        }
        text.AppendLine("\n| Плечо / группа | Приобретены | Потеряны |\n|---|---|---|");
        foreach (string arm in new[] { "B", "C" })
            foreach (string group in new[] { "P", "N", "H", "X" })
            {
                var ids = data.Panel.Where(x => x.Group == group).Select(x => x.Id).ToArray();
                bool Right(string phase, string id) => Correct(raw.Single(x => x.Arm == arm + "." + phase && x.Id == id), g[id]);
                string gained = string.Join(", ", ids.Where(id => !Right("before", id) && Right("after", id)));
                string lost = string.Join(", ", ids.Where(id => Right("before", id) && !Right("after", id)));
                text.AppendLine($"| {arm}/{group} | {(gained.Length == 0 ? "нет" : gained)} | {(lost.Length == 0 ? "нет" : lost)} |");
            }
        text.AppendLine($"\nКонтроль зависимости от назначенного target: {control}. Нулевое улучшение при исправной процедуре — допустимый научный результат. Успех на N показывает усвоение предъявленных уроков; перенос оценивается отдельно по H и X.\n");
        text.AppendLine("| ID | Источник | Эталон | B до → после → восстановлено | C после |\n|---|---|---|---|---|");
        string Answer(string arm, string id) => (raw.SingleOrDefault(x => x.Arm == arm && x.Id == id)?.Actual ?? "MISSING").Replace("|", "\\|").Replace("\n", " ");
        foreach (var p in data.Panel)
            text.AppendLine($"| {p.Id} | {p.Source} | {g[p.Id].Expected} | {Answer("B.before", p.Id)} → {Answer("B.after", p.Id)} → {Answer("B.restored", p.Id)} | {Answer("C.after", p.Id)} |");
        text.AppendLine("\nПолные показатели отказов, полярности, опасных переворотов и уверенности — в metrics.json. Полярность не заменяет правильность перевода; отказ не считается верным. Значение null означает «не измерено»/«не применимо», а не ноль.\n");
        text.AppendLine("Восстановление сравнивает все 20 ответов, route, adapter, verdict, confidence и полное состояние. process-local state_version сохраняется в raw, но после загрузки начинается с 2, а после B Train равно 3; это не serialized версия памяти. Выбранная ветка видна только по фактическому adapter_id; конкретный сосед и уровень KNN продуктом не раскрыты. Наличие exact key записывается отдельно и не объявляется выбранным путём.\n");
        text.AppendLine("Ресурсы: wall — Stopwatch, CPU — Process.TotalProcessorTime, peak — накопленный Process.PeakWorkingSet64, allocations — GC.GetTotalAllocatedBytes. Native history cpu_ms фактически основан на TickCount64 (wall), peak_ram_mb — GC.GetTotalMemory (managed heap); эти поля сохраняются как native payload, не подменяют независимые измерения. Одно окно без прогрева не доказывает устойчивую экономию.\n");
        var resourceNode = System.Text.Json.JsonSerializer.SerializeToNode(resources, Contract.Json)!;
        var measured = resourceNode["measured"]!;
        text.AppendLine($"Вызовы: Train {measured["train"]}, предъявления {measured["presentations"]}, Flow {measured["flow"]}, внешние Save/Load {measured["externalSave"]}/{measured["externalLoad"]}.\n");
        text.AppendLine("| Операция | Вызовов | Wall, мс | CPU, мс | Allocations, байт | Накопленный peak, байт |\n|---|---:|---:|---:|---:|---:|");
        foreach (var operation in measured["operationWindows"]!.AsArray().GroupBy(x => Contract.String(x!, "operation")))
        {
            double wall = operation.Sum(x => x!["wallMs"]!.GetValue<double>()), cpu = operation.Sum(x => x!["cpuMs"]!.GetValue<double>());
            long allocations = operation.Sum(x => x!["allocatedBytes"]!.GetValue<long>()), peak = operation.Max(x => x!["peakWorkingSetBytes"]!.GetValue<long>());
            text.AppendLine($"| {operation.Key} | {operation.Count()} | {wall:F3} | {cpu:F3} | {allocations} | {peak} |");
        }
        text.AppendLine($"\nРазмеры checkpoint: S0 {resourceNode["checkpointBytes"]!["s0"]} байт; B {resourceNode["checkpointBytes"]!["b"]} байт. CPU=0 на коротком окне означает величину ниже разрешения счётчика. Полные окна, внутренние source-derived операции и затраты по плечам сохранены в ledger.json. Общее время оболочки, сборки и проверок — в status.json и process receipts.\n");
        text.AppendLine("Общий языковой навык, нейронное обучение и готовность продукта этим опытом не установлены. Решение о переносе остаётся отдельной оценкой родителя.");
        return text.ToString();
    }
}
