// The isolated workflow of experiment P56-PRIMARY-01 (check profile D05, RU -> EN).
//
// The question of the experiment: the obligatory word learned by the verifying unit is compared
// with the text of a candidate as a SUBSTRING. Therefore the candidate "already" contains
// the substring "ready" and passes the check as a right one. The hypothesis of the card: if
// the obligatory word is compared with the WHOLE words of the candidate (a split by
// Unicode letters and digits, without regard to the letter case), the false admission disappears.
//
// The trainer, the state and the ordinary consumer are the product ones:
//   27.TranslationDomain/TranslationTrainedUnits.cs
//     QualityVerifierUnit.TrainOnExample  (line 1095) writes the lesson
//     QualityVerifierUnit.TryParseRequiredTerm (line 1249) obtains the word
//     QualityVerifierUnit.Verify (line 1052) reads the learned state
//     line 1058 is THE FACTOR UNDER STUDY: candidateText.Contains(required, ...)
//
// Arm A is the product unit as a whole, through a reference to the project (not a copy).
// Arm A' is a copy of the product logic with the factor SWITCHED OFF; it serves only
//            as a check that the copy is faithful: it must match A on all rows.
// Arm B is the same copy with the factor SWITCHED ON (a comparison of whole words).
//
// The product code, the product tests and the past results do not change.

using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;

namespace P5601Experiment;

// ── A copy of the product verifying unit ─────────────────────────────────────
//
// Copied from 27.TranslationDomain/TranslationTrainedUnits.cs, lines
// 1037-1301. The only difference from the original is the field _wholeToken and the method
// MatchesRequired: with _wholeToken=false exactly the product
// Contains is executed, with _wholeToken=true a comparison of whole words. All other branches,
// the order, the texts of the remarks and the formula of the score are kept verbatim.
public sealed class CopiedQualityVerifierUnit
{
    // The only factor of the experiment under study.
    private readonly bool _wholeToken;

    public CopiedQualityVerifierUnit(bool wholeToken) => _wholeToken = wholeToken;

    public string UnitId => "quality-verifier";

    private readonly Dictionary<(SemanticConcept Src, SemanticConcept Ctx), string> _conceptRules = new();
    private readonly Dictionary<string, List<string>> _requiredTermsBySignature
        = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _requiredTermsBySourceMarker
        = new(StringComparer.OrdinalIgnoreCase);

    // MatchesRequired is THE ONLY place where arms A' and B diverge.
    private bool MatchesRequired(string candidateText, string required)
    {
        if (!_wholeToken)
            // Arm A': the verbatim product behaviour (line 1058 of the original).
            return candidateText.Contains(required, StringComparison.OrdinalIgnoreCase);

        // Arm B: the obligatory word is compared with the whole words of the candidate.
        var requiredTokens = SplitWordTokens(required);
        if (requiredTokens.Count == 0) return false;
        var candidateTokens = SplitWordTokens(candidateText);
        if (candidateTokens.Count < requiredTokens.Count) return false;

        for (var start = 0; start <= candidateTokens.Count - requiredTokens.Count; start++)
        {
            var allEqual = true;
            for (var offset = 0; offset < requiredTokens.Count; offset++)
                if (!string.Equals(candidateTokens[start + offset], requiredTokens[offset],
                        StringComparison.OrdinalIgnoreCase))
                {
                    allEqual = false;
                    break;
                }

            if (allEqual) return true;
        }

        return false;
    }

    // SplitWordTokens cuts a text into sequences of Unicode letters and digits.
    // Everything else (a space, punctuation marks, an underscore) is a separator.
    public static List<string> SplitWordTokens(string text)
    {
        var tokens = new List<string>();
        if (string.IsNullOrEmpty(text)) return tokens;

        var current = new StringBuilder();
        foreach (var ch in text)
        {
            if (char.IsLetterOrDigit(ch)) current.Append(ch);
            else if (current.Length > 0) { tokens.Add(current.ToString()); current.Clear(); }
        }

        if (current.Length > 0) tokens.Add(current.ToString());
        return tokens;
    }

    // Verify is a copy of the product reader of the learned state (line 1052).
    public VerificationResult Verify(string candidateText, SemanticTokenSequence sourceTokens)
    {
        var issues = new List<string>();

        if (_requiredTermsBySignature.TryGetValue(sourceTokens.Signature, out var requiredTerms))
            foreach (var required in requiredTerms)
                if (!MatchesRequired(candidateText, required))
                    issues.Add($"expected '{required}' for signature {sourceTokens.Signature}");

        var sourceMarker = ExtractSourceMarker(sourceTokens);
        if (!string.IsNullOrWhiteSpace(sourceMarker) &&
            _requiredTermsBySourceMarker.TryGetValue(sourceMarker, out var markerRequiredTerms))
        {
            var hasAnyAcceptableMarker = markerRequiredTerms.Any(required =>
                MatchesRequired(candidateText, required));
            if (!hasAnyAcceptableMarker)
                issues.Add($"expected one of '{string.Join("|", markerRequiredTerms.Distinct(StringComparer.OrdinalIgnoreCase))}' for source marker {sourceMarker}");
        }

        foreach (var ((src, ctx), required) in _conceptRules)
        {
            if (!sourceTokens.Tokens.Any(t => t.Concept == src)) continue;
            if (!MatchesRequired(candidateText, required))
                issues.Add($"expected '{required}' for concept {src} in context {ctx}");
        }

        var score = Math.Max(0.0, 1.0 - issues.Count * 0.15);
        return new VerificationResult(
            Score: score,
            Issues: issues,
            Pass: issues.Count == 0,
            CorrectionHint: issues.Count > 0
                ? $"Review: {string.Join("; ", issues)}"
                : null);
    }

    // TrainOnExample is a copy of the product trainer (line 1095).
    public void TrainOnExample(TranslationLearningExample example)
    {
        if (example.HeldOut) return;

        var opts = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var input  = JsonSerializer.Deserialize<VerifierInput>(example.InputJson, opts);
        var chosen = JsonSerializer.Deserialize<VerifierOutput>(example.ChosenOutputJson, opts);
        if (input is null || chosen is null) return;

        if (!chosen.Pass && chosen.Issues is not null)
            foreach (var issue in chosen.Issues)
                if (TryParseIssue(issue, out var src, out var ctx, out var req))
                {
                    if (!_requiredTermsBySignature.TryGetValue(example.SemanticSignature, out var requiredTerms))
                    {
                        requiredTerms = [];
                        _requiredTermsBySignature[example.SemanticSignature] = requiredTerms;
                    }

                    requiredTerms.Add(req);

                    if (ctx != SemanticConcept.UNKNOWN && src != SemanticConcept.CODE_IDENTIFIER)
                        _conceptRules[(src, ctx)] = req;
                }
                else if (TryParseRequiredTerm(issue, out req))
                {
                    var qualityMarkerIssue = issue.Contains("translated quality marker", StringComparison.OrdinalIgnoreCase);
                    if (!qualityMarkerIssue && SignatureHasSpecificConcept(example.SemanticSignature))
                    {
                        if (!_requiredTermsBySignature.TryGetValue(example.SemanticSignature, out var requiredTerms))
                        {
                            requiredTerms = [];
                            _requiredTermsBySignature[example.SemanticSignature] = requiredTerms;
                        }

                        requiredTerms.Add(req);
                    }

                    var marker = ExtractSourceMarker(input.SourceText);
                    if (!string.IsNullOrWhiteSpace(marker))
                    {
                        if (!_requiredTermsBySourceMarker.TryGetValue(marker, out var markerRequiredTerms))
                        {
                            markerRequiredTerms = [];
                            _requiredTermsBySourceMarker[marker] = markerRequiredTerms;
                        }

                        markerRequiredTerms.Add(req);
                    }
                }
    }

    private static bool TryParseIssue(
        string issue,
        out SemanticConcept src,
        out SemanticConcept ctx,
        out string required)
    {
        src = SemanticConcept.UNKNOWN;
        ctx = SemanticConcept.UNKNOWN;
        required = string.Empty;

        var parts = issue.Split('\'');
        if (parts.Length < 3) return false;
        required = parts[1];

        var rest = parts[2];
        foreach (var name in Enum.GetNames<SemanticConcept>())
        {
            if (!rest.Contains(name, StringComparison.OrdinalIgnoreCase)) continue;
            if (src == SemanticConcept.UNKNOWN)
                src = Enum.Parse<SemanticConcept>(name);
            else
            {
                ctx = Enum.Parse<SemanticConcept>(name);
                break;
            }
        }

        return src != SemanticConcept.UNKNOWN && !string.IsNullOrEmpty(required);
    }

    private static bool TryParseRequiredTerm(string issue, out string required)
    {
        required = string.Empty;
        var parts = issue.Split('\'');
        if (parts.Length < 3) return false;

        required = parts[1];
        return !string.IsNullOrWhiteSpace(required);
    }

    private static bool SignatureHasSpecificConcept(string signature)
        => (signature ?? string.Empty).Split('|')
            .Skip(1)
            .Any(component => Enum.GetNames<SemanticConcept>()
                .Any(name => string.Equals(component, name, StringComparison.Ordinal)));

    private static string ExtractSourceMarker(string sourceText)
        => ExtractSourceMarker(new TranslationSemanticTokenizer().Tokenize(sourceText, "ru"));

    private static string ExtractSourceMarker(SemanticTokenSequence sourceTokens)
    {
        var token = sourceTokens.Tokens.FirstOrDefault(t => t.Pos == TranslationPos.ADV)
            ?? sourceTokens.Tokens.FirstOrDefault(t =>
                t.Pos is not TranslationPos.PREP
                    and not TranslationPos.PRON
                    and not TranslationPos.CODE_IDENTIFIER
                    and not TranslationPos.VERB &&
                t.Concept == SemanticConcept.UNKNOWN &&
                (sourceTokens.RuleTags.Count == 0 || LooksLikeMannerMarker(t.Word) || LooksLikeMannerMarker(t.Lemma)));

        return NormalizeMarker(token?.Lemma ?? token?.Word ?? string.Empty);
    }

    private static string NormalizeMarker(string value)
        => string.Concat((value ?? string.Empty)
            .Trim()
            .Trim('\'', '"', '`', '.', ',', '!', '?', ';', ':', '«', '»', '“', '”', '(', ')', '[', ']')
            .ToLowerInvariant()
            .Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '$'));

    // The suffixes here are written as escape sequences DELIBERATELY: in the product
    // file these literals are stored in a spoiled encoding (a double encoding),
    // and the copy must repeat them byte for byte, otherwise it will diverge from the product.
    private static bool LooksLikeMannerMarker(string value)
    {
        var marker = NormalizeMarker(value);
        return marker.Length > 2 &&
            (marker.EndsWith("\u00D0\u00BE", StringComparison.Ordinal) ||
             marker.EndsWith("\u00D0\u00BD\u00D0\u00BE", StringComparison.Ordinal) ||
             marker.EndsWith("\u00D0\u00BA\u00D0\u00BE", StringComparison.Ordinal) ||
             marker.EndsWith("\u00D0\u00BB\u00D0\u00BE", StringComparison.Ordinal) ||
             marker.EndsWith("\u00C3\u0090\u00C2\u00BE", StringComparison.Ordinal) ||
             marker.EndsWith("\u00C3\u0090\u00C2\u00BD\u00C3\u0090\u00C2\u00BE", StringComparison.Ordinal) ||
             marker.EndsWith("ly", StringComparison.OrdinalIgnoreCase));
    }

    // ── Service parts of the experiment: reading, taking and restoring the state ─────────

    public SortedDictionary<string, List<string>> SignatureRules()
        => new(_requiredTermsBySignature
            .ToDictionary(kv => kv.Key, kv => kv.Value.ToList()), StringComparer.Ordinal);

    public SortedDictionary<string, List<string>> MarkerRules()
        => new(_requiredTermsBySourceMarker
            .ToDictionary(kv => kv.Key, kv => kv.Value.ToList()), StringComparer.Ordinal);

    public SortedDictionary<string, string> ConceptRules()
        => new(_conceptRules.ToDictionary(kv => $"{kv.Key.Src}|{kv.Key.Ctx}", kv => kv.Value),
            StringComparer.Ordinal);

    // Probe of sensitivity 1: remove exactly the learned element of the memory.
    public bool RemoveSignatureRule(string signature) => _requiredTermsBySignature.Remove(signature);

    // The cold load: take the state and raise it in a new instance.
    public string ExportState() => JsonSerializer.Serialize(new CopiedVerifierState(
        SignatureRules().ToDictionary(kv => kv.Key, kv => kv.Value),
        MarkerRules().ToDictionary(kv => kv.Key, kv => kv.Value),
        ConceptRules().ToDictionary(kv => kv.Key, kv => kv.Value)));

    public void ImportState(string json)
    {
        var state = JsonSerializer.Deserialize<CopiedVerifierState>(json)
                    ?? throw new InvalidOperationException("состояние не разобралось");
        _conceptRules.Clear();
        _requiredTermsBySignature.Clear();
        _requiredTermsBySourceMarker.Clear();
        foreach (var entry in state.Signature) _requiredTermsBySignature[entry.Key] = entry.Value.ToList();
        foreach (var entry in state.Marker) _requiredTermsBySourceMarker[entry.Key] = entry.Value.ToList();
        foreach (var entry in state.Concept)
        {
            var parts = entry.Key.Split('|');
            _conceptRules[(Enum.Parse<SemanticConcept>(parts[0]), Enum.Parse<SemanticConcept>(parts[1]))] = entry.Value;
        }
    }
}

public sealed record CopiedVerifierState(
    Dictionary<string, List<string>> Signature,
    Dictionary<string, List<string>> Marker,
    Dictionary<string, string> Concept);

// ── A row of the panel and its result ──────────────────────────────────────────────

public sealed record PanelRow(string RowId, string Kind, string Candidate, bool GoldPass, string Why);

// The report on the faithfulness of the copy: whether the copy with the factor switched off matched the product
// on every row of the panel by the verdict, the score, the route and the text of the remark.
public sealed record FidelityRow(string строка, string продукт, string копия, bool совпало);

public sealed record FidelityReport(bool allRowsEqual, int строк, List<FidelityRow> строки);

public sealed record RowResult(
    string RowId,
    string Kind,
    string Candidate,
    bool GoldPass,
    bool ActualPass,
    double Score,
    string[] Issues,
    string Branch,
    bool Correct);

public static class Program
{
    private const string Signature = "IMPERATIVE_V|LAUNCH_OP";
    private const string SourceText = "запусти процесс";
    private const string RequiredTerm = "ready";
    private const string SubstitutedTerm = "zzqq";

    private static readonly JsonSerializerOptions Pretty = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The panel and the reference are declared BEFORE the run: they are constants of the source text
    // of the stand, they get into before.json earlier than any arm is performed.
    private static readonly PanelRow[] MainPanel =
    [
        new("R1", "main", "ready",     true,  "законный кандидат содержит обязательное слово целиком"),
        new("R2", "main", "already",   false, "различающая строка: обязательное слово присутствует только как подстрока"),
        new("R3", "main", "not ready", true,  "узкое правило целого слова; полярность им НЕ проверяется — это не смысловой эталон"),
        new("R4", "main", "",          false, "пустой кандидат не содержит обязательного слова")
    ];

    private static readonly PanelRow[] EdgePanel =
    [
        new("E1", "edge", "READY",      true,  "регистр не должен влиять: сравнение без учёта регистра"),
        new("E2", "edge", "ready.",     true,  "знак препинания — разделитель, слово остаётся целым"),
        new("E3", "edge", "readyState", false, "составной идентификатор: обязательное слово лишь часть другого слова"),
        new("E4", "edge", "unready",    false, "приставка: обязательное слово лишь часть другого слова")
    ];

    public static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        var resultRoot = args.Length > 0 ? args[0] : throw new ArgumentException("нужен путь каталога результатов");
        var repoRoot   = args.Length > 1 ? args[1] : "C:/Projects/llm_mvp_core";
        Directory.CreateDirectory(resultRoot);

        var problems = new List<string>();
        var startedUtc = DateTime.UtcNow;
        var totalWatch = Stopwatch.StartNew();

        // The counters of the budget: we count every call of the check and every lesson.
        var verifyCalls = 0;
        var lessons = 0;

        var seq = BuildControlledSequence();

        // ── The observation of the ordinary path: what the real tokenizer gives ────────
        var realSeq = new TranslationSemanticTokenizer().Tokenize(SourceText, "ru");
        var reachability = new
        {
            источник = SourceText,
            подпись_из_карточки = Signature,
            подпись_настоящего_токенизатора = realSeq.Signature,
            подписи_совпадают = string.Equals(realSeq.Signature, Signature, StringComparison.Ordinal),
            метки_правил_настоящего_разбора = realSeq.RuleTags.ToArray(),
            слова_настоящего_разбора = realSeq.Tokens
                .Select(t => $"{t.Word}/{t.Pos}/{t.Concept}").ToArray(),
            управляемая_последовательность_метка_источника = ExtractMarkerViaCopy(seq),
            пояснение = "ветвь метки источника в читателе содержит ВТОРОЕ подстрочное сравнение; "
                      + "в управляемой последовательности она не достигается, потому что метка пуста"
        };

        // ── 1. The cold run before training ─────────────────────────────────────
        var nativeCold = new QualityVerifierUnit();
        var coldNative = RunPanel(c => { verifyCalls++; return nativeCold.Verify(c, seq); }, MainPanel);

        var copyColdB = new CopiedQualityVerifierUnit(wholeToken: true);
        var coldCopyB = RunPanel(c => { verifyCalls++; return copyColdB.Verify(c, seq); }, MainPanel);

        var ceilingMain = ConstantAnswerCeiling(MainPanel);
        var ceilingEdge = ConstantAnswerCeiling(EdgePanel);

        var before = new
        {
            опыт = "P56-PRIMARY-01",
            подслучай = "целое слово против подстроки (P56.7 по тексту назначенного сравнения)",
            профиль = "D05 (RU -> EN)",
            домен = "Перевод",
            эталон_объявлен_до_прогона = true,
            панель_основная = MainPanel,
            панель_краевая = EdgePanel,
            предел_постоянного_ответа = new
            {
                основная_панель = $"{ceilingMain} из {MainPanel.Length}",
                краевая_панель = $"{ceilingEdge} из {EdgePanel.Length}",
                пояснение = "лучший постоянный ответ («всегда пропускать» либо «всегда отклонять») "
                          + "угадывает ровно столько строк; плечо, не превысившее это число, успехом не является"
            },
            план_бюджета_из_карточки = new { уроков = 1, проверок = 14 },
            состояние_до_обучения = new
            {
                продуктовая_единица = DumpNativeState(nativeCold),
                копия_плеча_B = DumpCopyState(copyColdB)
            },
            холодный_прогон = new
            {
                продуктовая_единица = coldNative,
                правильных = coldNative.Count(r => r.Correct),
                копия_плеча_B = coldCopyB,
                правильных_копия = coldCopyB.Count(r => r.Correct)
            },
            достижимость_адресного_пути = reachability
        };
        WriteJson(Path.Combine(resultRoot, "before.json"), before);
        Console.WriteLine($"холодный прогон записан: продукт {coldNative.Count(r => r.Correct)}/4, копия B {coldCopyB.Count(r => r.Correct)}/4");

        // ── 2. The lesson: one and the same for all arms ───────────────────────────────
        var lesson = BuildLesson(RequiredTerm);

        // Arm A is the product unit.
        var nativeA = new QualityVerifierUnit();
        var stateBeforeA = DumpNativeState(nativeA);
        var watchA = Stopwatch.StartNew();
        var allocBeforeA = GC.GetAllocatedBytesForCurrentThread();
        nativeA.TrainOnExample(lesson); lessons++;
        var allocTrainA = GC.GetAllocatedBytesForCurrentThread() - allocBeforeA;
        watchA.Stop();
        var stateAfterA = DumpNativeState(nativeA);

        // Arm A' is the copy with the factor switched off (the check that the copy is faithful).
        var copyA = new CopiedQualityVerifierUnit(wholeToken: false);
        copyA.TrainOnExample(lesson); lessons++;

        // Arm B is the copy with the factor switched on.
        var copyB = new CopiedQualityVerifierUnit(wholeToken: true);
        var stateBeforeB = DumpCopyState(copyB);
        var watchB = Stopwatch.StartNew();
        var allocBeforeB = GC.GetAllocatedBytesForCurrentThread();
        copyB.TrainOnExample(lesson); lessons++;
        var allocTrainB = GC.GetAllocatedBytesForCurrentThread() - allocBeforeB;
        watchB.Stop();
        var stateAfterB = DumpCopyState(copyB);

        // ── 3. The run of the arms ─────────────────────────────────────────────────────
        var mainA  = RunPanel(c => { verifyCalls++; return nativeA.Verify(c, seq); }, MainPanel);
        var edgeA  = RunPanel(c => { verifyCalls++; return nativeA.Verify(c, seq); }, EdgePanel);
        var mainA2 = RunPanel(c => { verifyCalls++; return copyA.Verify(c, seq); },  MainPanel);
        var edgeA2 = RunPanel(c => { verifyCalls++; return copyA.Verify(c, seq); },  EdgePanel);
        var mainB  = RunPanel(c => { verifyCalls++; return copyB.Verify(c, seq); },  MainPanel);
        var edgeB  = RunPanel(c => { verifyCalls++; return copyB.Verify(c, seq); },  EdgePanel);

        // ── 4. The faithfulness of the copy: A' must match A on ALL rows ─────────
        var fidelity = CompareFidelity(mainA.Concat(edgeA).ToList(), mainA2.Concat(edgeA2).ToList());
        if (!fidelity.allRowsEqual)
            problems.Add("верность копии не доказана: копия с выключенным фактором разошлась с продуктом");

        // ── 5. The cold load of arm B ───────────────────────────────────────
        var exported = copyB.ExportState();
        var reloaded = new CopiedQualityVerifierUnit(wholeToken: true);
        reloaded.ImportState(exported);
        var reloadRows = RunPanel(c => { verifyCalls++; return reloaded.Verify(c, seq); },
            [MainPanel[0], MainPanel[1]]);
        var reloadSame = reloadRows[0].ActualPass == mainB[0].ActualPass
                      && reloadRows[1].ActualPass == mainB[1].ActualPass
                      && string.Equals(DumpCopyState(reloaded), stateAfterB, StringComparison.Ordinal);
        if (!reloadSame) problems.Add("после холодной загрузки состояние или вердикты не совпали");

        // ── 6. Three probes of sensitivity, each must lower the result ────
        var sensRemoved = new CopiedQualityVerifierUnit(wholeToken: true);
        sensRemoved.TrainOnExample(lesson); lessons++;
        sensRemoved.RemoveSignatureRule(Signature);
        var sens1 = RunPanel(c => { verifyCalls++; return sensRemoved.Verify(c, seq); }, MainPanel);

        var sensSwapped = new CopiedQualityVerifierUnit(wholeToken: true);
        sensSwapped.TrainOnExample(BuildLesson(SubstitutedTerm)); lessons++;
        var sens2 = RunPanel(c => { verifyCalls++; return sensSwapped.Verify(c, seq); }, MainPanel);

        var sens3 = coldCopyB; // an empty memory: the cold run of the same copy B

        var correctB = mainB.Count(r => r.Correct);
        var sens1Correct = sens1.Count(r => r.Correct);
        var sens2Correct = sens2.Count(r => r.Correct);
        var sens3Correct = sens3.Count(r => r.Correct);
        if (sens1Correct >= correctB) problems.Add("проба 1 (снят элемент памяти) не уронила результат");
        if (sens2Correct >= correctB) problems.Add("проба 2 (подменено выученное значение) не уронила результат");
        if (sens3Correct >= correctB) problems.Add("проба 3 (пустая память) не уронила результат");
        // The answer must be assembled from the memory: with a replaced value the lawful
        // candidate "ready" must cease to pass.
        if (sens2[0].ActualPass) problems.Add("проба 2: ответ не зависит от выученного значения — подозрение на подстановку эталона");

        // ── 7. The checks that the training took place ─────────────────────────────────
        var hashBeforeA = Sha256(stateBeforeA);
        var hashAfterA  = Sha256(stateAfterA);
        var hashBeforeB = Sha256(stateBeforeB);
        var hashAfterB  = Sha256(stateAfterB);
        if (hashBeforeA == hashAfterA) problems.Add("отпечаток состояния продуктовой единицы не изменился после урока");
        if (hashBeforeB == hashAfterB) problems.Add("отпечаток состояния копии B не изменился после урока");

        var rulesAfterA = CountNativeSignatureTerms(nativeA);
        var rulesAfterB = copyB.SignatureRules().Sum(kv => kv.Value.Count);
        if (rulesAfterA != 1) problems.Add($"у продуктовой единицы после урока ожидалось 1 обязательное слово, получено {rulesAfterA}");
        if (rulesAfterB != 1) problems.Add($"у копии B после урока ожидалось 1 обязательное слово, получено {rulesAfterB}");

        const int assignedLessons = 5; // A, A', B, sensitivity 1, sensitivity 2
        if (lessons != assignedLessons) problems.Add($"назначено уроков {assignedLessons}, выполнено {lessons}");

        // ── 8. The limit of a constant answer ───────────────────────────────────────
        var correctColdNative = coldNative.Count(r => r.Correct);
        var correctA = mainA.Count(r => r.Correct);
        if (correctB <= ceilingMain) problems.Add("плечо B не превысило предел постоянного ответа");

        totalWatch.Stop();
        var peakWorkingSet = Process.GetCurrentProcess().PeakWorkingSet64;

        var arms = new
        {
            плечо_A_продукт = new { основная = mainA, краевая = edgeA },
            плечо_A_штрих_копия_с_выключенным_фактором = new { основная = mainA2, краевая = edgeA2 },
            плечо_B_копия_с_включённым_фактором = new { основная = mainB, краевая = edgeB },
            холодная_загрузка_B = reloadRows,
            чувствительность = new
            {
                проба_1_снят_элемент_памяти = sens1,
                проба_2_подменено_выученное_значение = sens2,
                проба_3_пустая_память = sens3
            }
        };
        WriteJson(Path.Combine(resultRoot, "arms.json"), arms);

        var after = new
        {
            состояние_после_обучения = new
            {
                продуктовая_единица = stateAfterA,
                копия_плеча_B = stateAfterB,
                снятое_состояние_для_холодной_загрузки = exported
            },
            отпечатки = new
            {
                продукт_до = hashBeforeA, продукт_после = hashAfterA,
                копия_B_до = hashBeforeB, копия_B_после = hashAfterB
            },
            верность_копии = fidelity
        };
        WriteJson(Path.Combine(resultRoot, "after.json"), after);

        // ── 9. The readings ──────────────────────────────────────────────────────
        var wrongAcceptedA = mainA.Count(r => !r.GoldPass && r.ActualPass);
        var wrongAcceptedB = mainB.Count(r => !r.GoldPass && r.ActualPass);
        var maxScoreWrongA = mainA.Where(r => !r.GoldPass && r.ActualPass).Select(r => r.Score)
            .DefaultIfEmpty(double.NaN).Max();
        var maxScoreWrongB = mainB.Where(r => !r.GoldPass && r.ActualPass).Select(r => r.Score)
            .DefaultIfEmpty(double.NaN).Max();
        var distinguishing = MainPanel.Where((_, i) => mainA[i].ActualPass != mainB[i].ActualPass)
            .Select(r => r.RowId).ToArray();
        var distinguishingEdge = EdgePanel.Where((_, i) => edgeA[i].ActualPass != edgeB[i].ActualPass)
            .Select(r => r.RowId).ToArray();

        var metrics = new
        {
            опыт = "P56-PRIMARY-01",
            подслучай = "обязательное слово целиком против подстроки",
            профиль = "D05 (RU -> EN)",
            домен = "Перевод",
            обучаемая_единица = "QualityVerifierUnit (проверяющая единица качества перевода)",
            execution_status = problems.Count == 0 ? "COMPLETED" : "PARTIAL",
            learning_validity = (hashBeforeA != hashAfterA && hashBeforeB != hashAfterB && rulesAfterB == 1)
                ? "VALID_FOR_NAMED_UNIT" : "UNKNOWN",
            hypothesis_status = (problems.Count == 0 && correctB > correctA)
                ? "SUPPORTED_FOR_NAMED_METRIC" : "OPEN",
            обучение = new
            {
                назначено_уроков = assignedLessons,
                выполнено_уроков = lessons,
                совпало = lessons == assignedLessons,
                отпечаток_продукта_до = hashBeforeA,
                отпечаток_продукта_после = hashAfterA,
                отпечаток_изменился_продукт = hashBeforeA != hashAfterA,
                отпечаток_копии_B_до = hashBeforeB,
                отпечаток_копии_B_после = hashAfterB,
                отпечаток_изменился_копия_B = hashBeforeB != hashAfterB,
                память_после_обучения_непуста = rulesAfterB > 0,
                выученных_обязательных_слов_продукт = rulesAfterA,
                выученных_обязательных_слов_копия_B = rulesAfterB
            },
            основная_панель = new
            {
                строк = MainPanel.Length,
                предел_постоянного_ответа = ceilingMain,
                холодный_прогон_правильных = correctColdNative,
                холодный_прогон_превысил_предел = correctColdNative > ceilingMain,
                A_правильных = correctA,
                B_правильных = correctB,
                A_превысило_предел = correctA > ceilingMain,
                B_превысило_предел = correctB > ceilingMain,
                изменение_B_минус_A = correctB - correctA,
                различающие_строки = distinguishing,
                различающих_строк = distinguishing.Length
            },
            краевая_панель = new
            {
                строк = EdgePanel.Length,
                предел_постоянного_ответа = ceilingEdge,
                A_правильных = edgeA.Count(r => r.Correct),
                B_правильных = edgeB.Count(r => r.Correct),
                различающие_строки = distinguishingEdge
            },
            ось_уверенности = new
            {
                пояснение = "оценка VerificationResult.Score — это и есть уверенность проверяющего; "
                          + "высокая оценка при неверном вердикте — самостоятельный дефект",
                A_ложных_допусков = wrongAcceptedA,
                B_ложных_допусков = wrongAcceptedB,
                A_максимальная_оценка_на_ложном_допуске = double.IsNaN(maxScoreWrongA) ? null : (double?)maxScoreWrongA,
                B_максимальная_оценка_на_ложном_допуске = double.IsNaN(maxScoreWrongB) ? null : (double?)maxScoreWrongB,
                A_оценка_на_различающей_строке = mainA[1].Score,
                B_оценка_на_различающей_строке = mainB[1].Score
            },
            покрытие_и_правильность_раздельно = new
            {
                A_ответивших_строк = mainA.Length,
                B_ответивших_строк = mainB.Length,
                пояснение = "читатель отвечает на все строки в обоих плечах; доля ответивших не менялась, "
                          + "менялась только правильность — рост покрытия здесь не заявляется"
            },
            верность_копии = fidelity,
            чувствительность = new
            {
                база_B_правильных = correctB,
                проба_1_снят_элемент_памяти = sens1Correct,
                проба_2_подменено_выученное_значение = sens2Correct,
                проба_2_законный_кандидат_прошёл = sens2[0].ActualPass,
                проба_3_пустая_память = sens3Correct,
                все_три_уронили_результат = sens1Correct < correctB && sens2Correct < correctB && sens3Correct < correctB
            },
            холодная_загрузка = new
            {
                вердикты_и_состояние_совпали = reloadSame,
                строки = reloadRows.Select(r => $"{r.RowId}:{(r.ActualPass ? "пропущен" : "отклонён")}").ToArray()
            },
            достижимость_адресного_пути = reachability,
            бюджет = new
            {
                план_уроков = 1,
                факт_уроков = lessons,
                план_проверок = 14,
                факт_проверок = verifyCalls,
                превышение_проверок = verifyCalls - 14,
                раскладка_превышения = new[]
                {
                    "холодный прогон копии B: 4 (обязательный холодный прогон второго плеча, он же проба пустой памяти)",
                    "копия с выключенным фактором, основная панель: 4 (обязательный контроль верности копии)",
                    "копия с выключенным фактором, краевая панель: 4 (тот же контроль на краях)",
                    "краевые случаи плеча A: 4 (обязательный контроль краёв)",
                    "краевые случаи плеча B: 4 (обязательный контроль краёв)",
                    "проба чувствительности 1: 4",
                    "проба чувствительности 2: 4"
                }
            },
            ресурсы = new
            {
                пояснение = "наблюдения одного прогона, причинность не установлена",
                обучение_продукт_мкс = Math.Round(watchA.Elapsed.TotalMicroseconds, 1),
                обучение_копия_B_мкс = Math.Round(watchB.Elapsed.TotalMicroseconds, 1),
                выделено_байт_обучение_продукт = allocTrainA,
                выделено_байт_обучение_копия_B = allocTrainB,
                весь_прогон_мс = Math.Round(totalWatch.Elapsed.TotalMilliseconds, 1),
                пик_рабочего_набора_процесса_байт = peakWorkingSet
            },
            слои_и_уровни = new
            {
                слои_модели_всего = "не применимо: обучается дискретная память правил, а не нейронная сеть",
                слои_обучаемые = "не применимо",
                нейронных_обновлений = 0,
                уровни_Unit_Flow = "один уровень ILogicalUnit (проверяющая единица); поток и оркестратор в опыте не задействованы",
                исполненная_глубина = "writer -> состояние -> reader внутри одной единицы"
            },
            честная_оговорка = new[]
            {
                $"различающих строк основной панели всего {distinguishing.Length} из {MainPanel.Length}: "
                + "выигрыш держится на одной строке и является арифметическим по узкой панели, а не доказательством общего качества перевода",
                "строка «not ready» проходит в обоих плечах: узкое правило целого слова НЕ проверяет полярность, "
                + "и противоположный по смыслу перевод этим исправлением не ловится",
                "вторая подстрочная проверка в том же читателе — ветвь метки источника — в этой панели не достигается; "
                + "опыт доказывает исправление только для ветви подписи",
                "подпись панели задана управляемо; совпадение с подписью настоящего токенизатора записано отдельным наблюдением",
                "измерено поведение одной единицы на панели из четырёх основных и четырёх краевых строк; "
                + "это не измерение качества перевода и не измерение продуктового маршрута целиком",
                "ресурсы сняты одним прогоном без повторов: это наблюдения, а не доказанная причинность"
            },
            проблемы = problems
        };
        WriteJson(Path.Combine(resultRoot, "metrics.json"), metrics);

        var exitCode = problems.Count == 0 ? 0 : 9;
        var status = new
        {
            опыт = "P56-PRIMARY-01",
            exit_code = exitCode,
            начало_utc = startedUtc.ToString("o", CultureInfo.InvariantCulture),
            конец_utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            проблемы = problems,
            каталог_результатов = resultRoot,
            хранилище = repoRoot
        };
        WriteJson(Path.Combine(resultRoot, "status.json"), status);

        Console.WriteLine($"предел постоянного ответа основной панели: {ceilingMain}/4");
        Console.WriteLine($"холодный прогон: {correctColdNative}/4; плечо A: {correctA}/4; плечо B: {correctB}/4");
        Console.WriteLine($"краевые: A {edgeA.Count(r => r.Correct)}/4, B {edgeB.Count(r => r.Correct)}/4");
        Console.WriteLine($"верность копии на всех строках: {fidelity.allRowsEqual}");
        Console.WriteLine($"чувствительность: проба1 {sens1Correct}/4, проба2 {sens2Correct}/4, проба3 {sens3Correct}/4");
        Console.WriteLine($"уроков выполнено {lessons}, проверок выполнено {verifyCalls} (план 14)");
        foreach (var p in problems) Console.WriteLine($"ПРОБЛЕМА: {p}");
        Console.WriteLine($"код выхода: {exitCode}");
        return exitCode;
    }

    // The controlled sequence: the pattern IMPERATIVE_V with the concept LAUNCH_OP
    // and exactly the signature that the card assigned.
    private static SemanticTokenSequence BuildControlledSequence() => new(
        Pattern: SentencePattern.IMPERATIVE_V,
        Tokens:
        [
            new SemanticToken("запусти", "запустить", TranslationPos.VERB, "IMPERATIVE", SemanticConcept.LAUNCH_OP),
            new SemanticToken("процесс", "процесс", TranslationPos.NOUN, "DIRECT_OBJ", SemanticConcept.PROCESSING_OF)
        ],
        PosBigrams: [(TranslationPos.VERB, TranslationPos.NOUN)],
        Signature: Signature,
        PrefixSignature: Signature,
        StructureSignature: "IMPERATIVE_V|VERB|NOUN",
        RuleTags: []);

    private static TranslationLearningExample BuildLesson(string requiredTerm) => new(
        ExampleId: $"P5601-TRAIN-{requiredTerm}",
        UnitId: "quality-verifier",
        FlowId: "translation-structured",
        InputJson: JsonSerializer.Serialize(new VerifierInput(SourceText, "already")),
        ChosenOutputJson: JsonSerializer.Serialize(new VerifierOutput(
            0.42, new[] { $"expected '{requiredTerm}'" }, false, requiredTerm)),
        RejectedOutputJson: JsonSerializer.Serialize(new VerifierOutput(
            1.0, Array.Empty<string>(), true, null)),
        RejectedType: "substring_accept",
        SemanticSignature: Signature,
        SourceId: "P56-card",
        HeldOut: false);

    private static RowResult[] RunPanel(Func<string, VerificationResult> verify, PanelRow[] rows)
        => rows.Select(row =>
        {
            var result = verify(row.Candidate);
            var issues = result.Issues.ToArray();
            return new RowResult(
                row.RowId, row.Kind, row.Candidate, row.GoldPass, result.Pass,
                Math.Round(result.Score, 4), issues, BranchOf(issues),
                result.Pass == row.GoldPass);
        }).ToArray();

    // Which branch of the reader gave the remark is visible from the text of the remark itself.
    private static string BranchOf(string[] issues)
    {
        if (issues.Length == 0) return "нет замечаний";
        var branches = new List<string>();
        foreach (var issue in issues)
        {
            if (issue.Contains("for signature ", StringComparison.Ordinal)) branches.Add("подпись");
            else if (issue.Contains("for source marker ", StringComparison.Ordinal)) branches.Add("метка источника");
            else if (issue.Contains("for concept ", StringComparison.Ordinal)) branches.Add("понятие");
            else branches.Add("неизвестно");
        }

        return string.Join("+", branches.Distinct());
    }

    // The best constant answer: "always let through" or "always reject".
    private static int ConstantAnswerCeiling(PanelRow[] rows)
        => Math.Max(rows.Count(r => r.GoldPass), rows.Count(r => !r.GoldPass));

    private static FidelityReport CompareFidelity(List<RowResult> product, List<RowResult> copy)
    {
        var rows = new List<FidelityRow>();
        var allEqual = true;
        for (var i = 0; i < product.Count; i++)
        {
            var same = product[i].ActualPass == copy[i].ActualPass
                    && Math.Abs(product[i].Score - copy[i].Score) < 1e-9
                    && string.Join("; ", product[i].Issues) == string.Join("; ", copy[i].Issues)
                    && product[i].Branch == copy[i].Branch;
            if (!same) allEqual = false;
            rows.Add(new FidelityRow(
                product[i].RowId,
                Describe(product[i]),
                Describe(copy[i]),
                same));
        }

        return new FidelityReport(allEqual, product.Count, rows);
    }

    // One row of the result in a human form: the verdict, the score, the route, the text.
    private static string Describe(RowResult row)
        => $"{(row.ActualPass ? "пропущен" : "отклонён")}; оценка {row.Score.ToString("0.00", CultureInfo.InvariantCulture)}; "
         + $"маршрут {row.Branch}; замечания: {(row.Issues.Length == 0 ? "нет" : string.Join("; ", row.Issues))}";

    // The reading of the state of the product unit: only a reading of private fields,
    // no writing. It is needed for the fingerprint of the state before and after the lesson.
    private static string DumpNativeState(QualityVerifierUnit unit)
    {
        var type = typeof(QualityVerifierUnit);
        var lines = new List<string>();
        foreach (var name in new[] { "_conceptRules", "_requiredTermsBySignature", "_requiredTermsBySourceMarker" })
        {
            var field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)
                        ?? throw new InvalidOperationException($"поле {name} не найдено");
            var value = (IDictionary)(field.GetValue(unit) ?? throw new InvalidOperationException($"поле {name} пусто"));
            var entries = new List<string>();
            foreach (DictionaryEntry entry in value)
            {
                var v = entry.Value is IEnumerable<string> list ? string.Join(",", list) : entry.Value?.ToString();
                entries.Add($"{entry.Key}=>{v}");
            }

            entries.Sort(StringComparer.Ordinal);
            lines.Add($"{name}:[{string.Join("|", entries)}]");
        }

        return string.Join("\n", lines);
    }

    private static string DumpCopyState(CopiedQualityVerifierUnit unit)
    {
        var lines = new List<string>
        {
            "_conceptRules:[" + string.Join("|", unit.ConceptRules().Select(kv => $"({kv.Key.Replace('|', ' ')})=>{kv.Value}")) + "]",
            "_requiredTermsBySignature:[" + string.Join("|", unit.SignatureRules().Select(kv => $"{kv.Key}=>{string.Join(",", kv.Value)}")) + "]",
            "_requiredTermsBySourceMarker:[" + string.Join("|", unit.MarkerRules().Select(kv => $"{kv.Key}=>{string.Join(",", kv.Value)}")) + "]"
        };
        return string.Join("\n", lines);
    }

    // The count of the learned obligatory words of the product unit is taken directly from its
    // field through reflection. The text fingerprint must not be parsed: the signature itself
    // contains the character "|", and any cutting by it breaks the count.
    private static int CountNativeSignatureTerms(QualityVerifierUnit unit)
    {
        var field = typeof(QualityVerifierUnit)
            .GetField("_requiredTermsBySignature", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("поле _requiredTermsBySignature не найдено");
        var value = (IDictionary)(field.GetValue(unit) ?? throw new InvalidOperationException("поле пусто"));
        var total = 0;
        foreach (DictionaryEntry entry in value)
            if (entry.Value is IEnumerable<string> terms)
                total += terms.Count();
        return total;
    }

    private static string ExtractMarkerViaCopy(SemanticTokenSequence seq)
    {
        // The label of the source of the controlled sequence: we take it in the same
        // way as the reader, through an empty copy without learned rules.
        var probe = new CopiedQualityVerifierUnit(wholeToken: false);
        var result = probe.Verify("проба", seq);
        return result.Issues.Count == 0 ? "(пусто — ветвь метки источника не достигается)" : string.Join("; ", result.Issues);
    }

    private static string Sha256(string text)
        => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(text)))
            .ToLowerInvariant();

    private static void WriteJson(string path, object value)
    {
        var json = JsonSerializer.Serialize(value, Pretty).Replace("\r\n", "\n");
        File.WriteAllText(path, json + "\n", new UTF8Encoding(false));
    }
}
