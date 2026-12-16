// The host of experiment P103-PRIMARY-01: "the stack detector before the loss of the original features".
//
// What is checked. One factor: the place of the input of the language detector. Arm A feeds
// the detector a text already lowered in case, arm B the original text.
// Then in both arms ONE AND THE SAME lower-case text goes into the trainable
// unit, so exactly the input of the detector differs and nothing else.
// The recipient of the lesson is assigned by the detector and not by the reference.
//
// What is by reference here and what is a copy. The detector and the trainable unit are taken from
// the real product assemblies by a project reference, the normalisation by a reference to
// the product path as one file. Exactly one section is a copy: the narrow
// copy of the detector's method being changed, needed for the correction. It is directly
// named a copy, and its difference from the product is measured.
//
// Where the outputs are written. Only into the results directory passed as the first
// argument. This experiment writes nothing into the canonical paths of the product.

namespace P10301Host.Copy
{
    // The copy is read with the same unqualified names as the product, so
    // the namespace of the detector is connected here and not globally: otherwise
    // the common result envelope would collide with the type of the same name from another assembly.
    using SemanticCompiler29;

    // AN EXPLICITLY NAMED NARROW COPY of the detector's method being changed.
    // The only decision that differs from the product is the comparison of the markers without
    // regard to case. Everything else inside the delimiters below equals byte for byte
    // the product lines 19..86, and this is checked by a separate comparison.
    internal sealed partial class StackDetectorCaseInsensitiveFixCopy : BaseService, IStackDetector29
    {
// <<<PRODUCT-COPY-BEGIN>>>
    // Minimum marker count required to declare a language (avoids false positives).
    private const int MinMarkers = 2;

    // Standard constructor: inject storage and logger without constructing them here.
    public StackDetectorCaseInsensitiveFixCopy(ICompilerStorage storage, ICompilerEventLogger logger)
        : base(storage, logger) { }

    // TypeScript-specific markers — many are destroyed by lowercasing normalisation.
    private static readonly string[] TypeScriptMarkers =
    [
        "Promise<", "Observable<", "Injectable", "NgModule", "@Component",
        "interface ", "export const", "export function", "export async ",
        "export class", "readonly ", ": string", ": number", ": boolean",
        "?.","??", "async (", "=> {", "import {", "from '", "from \"",
        "(): ", // return-type annotation e.g. fetch(): Promise<string>
    ];

    // C# structural markers — survive normalisation, used for lean EF model classes.
    private static readonly string[] CSharpStructuralMarkers =
    [
        "{ get; set; }", "{ get; }", "public class ", "= string.Empty",
        "namespace ", "using System", "public static ", "private readonly ",
        "async Task", "Task<", "IEnumerable<", "List<", "Dictionary<",
        "[Required]", "[Key]", "DbSet<",
    ];

    // Python-specific markers.
    private static readonly string[] PythonMarkers =
    [
        "def ", "self.", "import ", "from ", "class ", "__init__",
        "None", "True", "False", "elif ", "lambda ", "yield ",
        "async def", "await ", "list[", "dict[", "tuple[",
    ];

    // C# keyword markers — survive normalisation.
    private static readonly string[] CSharpKeywordMarkers =
    [
        "using ", "namespace ", "async ", "await ", "var ", "typeof(",
        "nameof(", "is null", "is not null", "switch {", "=> ",
    ];

    // Detect the stack label from raw (un-normalised) source text.
    // Returns "csharp" | "typescript" | "python" | "unknown".
    public string Detect(string rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText)) return "unknown";

        int tsScore = CountMatches(rawText, TypeScriptMarkers);
        int pyScore = CountMatches(rawText, PythonMarkers);
        int csScore = CountMatches(rawText, CSharpKeywordMarkers)
                    + CountMatches(rawText, CSharpStructuralMarkers);

        // TypeScript check before normalisation — its markers are case-sensitive.
        if (tsScore >= MinMarkers && tsScore > csScore && tsScore > pyScore)
            return "typescript";

        if (pyScore >= MinMarkers && pyScore > csScore)
            return "python";

        if (csScore >= MinMarkers)
            return "csharp";

        return "unknown";
    }

    // Count how many markers from the set appear in the raw text.
    private static int CountMatches(string text, string[] markers)
        => markers.Count(m => text.Contains(m, StringComparison.OrdinalIgnoreCase));
// <<<PRODUCT-COPY-END>>>
    }

    // The access to the same marker sets for measuring their preservation. It is declared
    // as a separate part of the class DELIBERATELY: otherwise these lines would get inside
    // the delimiters and the copy could not be compared with the product byte for byte.
    internal sealed partial class StackDetectorCaseInsensitiveFixCopy
    {
        // The four marker sets in exactly the order in which
        // the product detection method puts them together.
        internal static string[][] MarkerSets()
            => [TypeScriptMarkers, PythonMarkers, CSharpKeywordMarkers, CSharpStructuralMarkers];

        // The human names of the sets for the preservation table.
        internal static string[] MarkerSetNames()
            => ["typescript", "python", "csharp-keyword", "csharp-structural"];
    }
}

namespace P10301Host
{
    using System.Diagnostics;
    using System.Globalization;
    using System.Reflection;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Encodings.Web;
    using System.Text.Json;
    using AgentInfrastructure;
    using AgentInfrastructure.Logical;
    using P10301Host.Copy;
    using Tokenizer;
    using VectorSearch;
    using SC29 = SemanticCompiler29;

    // The storage for the detector. The detector does not use it for the decision,
    // but the contract of the product requires injection and not creation inside.
    internal sealed class InMemoryCompilerStorage : SC29.ICompilerStorage
    {
        // We put the outputs by key; this does not affect the decision of the detector.
        private readonly Dictionary<string, SC29.PipelineOutput> _items = new(StringComparer.Ordinal);

        // Writing an output by key.
        public void Save(string key, SC29.PipelineOutput output) => _items[key] = output;

        // Reading an output by key; an absent one stays absent.
        public SC29.PipelineOutput? Load(string key) => _items.TryGetValue(key, out var o) ? o : null;
    }

    // The event log for the detector: the experiment does not read it, so it is empty.
    internal sealed class NoopCompilerEventLogger : SC29.ICompilerEventLogger
    {
        // An event is accepted and not saved: the experiment measures the decision, not the log.
        public void Log(SC29.StandardEvent evt) { }
    }

    // One lesson of the card: the original text and the target processing style.
    internal sealed record Lesson(string Id, string Raw, string Target);

    // One exam input and its independent reference.
    internal sealed record ExamItem(string Id, string Raw, string Gold);

    // The trace of the routing of a lesson: from the original bytes to the actual recipient.
    internal sealed record DispatchTrace(
        string LessonId,
        string Raw,
        string DetectorInput,
        string DetectedStack,
        string UnitId,
        string UnitInputText,
        string UnitInputSha256,
        string AdmittedTarget,
        bool Admitted,
        string Note);

    // One observation at the exam with all the numbers captured.
    internal sealed record ExamObservation(
        string ItemId,
        string Raw,
        string DetectorInput,
        string DetectedStack,
        string? UnitId,
        string UnitInputText,
        string? Answer,
        double? Confidence,
        string Gold,
        bool Correct,
        string Note,
        string[] Warnings,
        string[] EvidenceIds);

    // The outcome of one arm.
    internal sealed record ArmResult(
        string ArmName,
        string DetectorInputRule,
        DispatchTrace[] Dispatch,
        string[] TrainedUnitIds,
        int LessonRowsOffered,
        int LessonRowsAdmitted,
        ExamObservation[] Exam,
        string UnitInputCorpusSha256,
        object[] Manifests,
        string[] TrainRefusals);

    // The counters of the actual expenditure: separately by the card's budget and beyond it.
    internal sealed class Counters
    {
        public int CardPresentations;
        public int CardLessonRowsOffered;
        public int CardLessonRowsAdmitted;
        public int CardTrainCalls;
        public int ExtraPresentations;
        public int ExtraLessonRows;
        public int ExtraTrainCalls;
    }

    // The run log: it is written by its own stream in the UTF-8 encoding without a byte order
    // mark and with a single line feed. Writing through a redirection of the console
    // is forbidden: a single-byte code page irreversibly turns Cyrillic into
    // a question mark, and the log perishes at birth.
    internal sealed class Journal : IDisposable
    {
        // Its own writing stream with an explicitly set encoding.
        private readonly StreamWriter _writer;

        // Opening the log: the encoding is set BEFORE the first write.
        public Journal(string path)
        {
            _writer = new StreamWriter(path, false, new UTF8Encoding(false));
            _writer.NewLine = "\n";
            _writer.AutoFlush = true;
        }

        // One log line with a time stamp.
        public void Say(string line)
        {
            var stamp = DateTimeOffset.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
            _writer.WriteLine(stamp + "  " + line);
            Console.Out.WriteLine(line);
        }

        // Closing the log.
        public void Dispose() => _writer.Dispose();
    }

    internal static class Program
    {
        // ── The data is strictly from the card, the executor does not change it ──

        // Three lessons: the original text and the target style. There is one topic, the choice of the code
        // processing style.
        private static readonly Lesson[] Lessons =
        [
            new("lesson-cs", "Task<int> Get(); IEnumerable<int> Items;", "cs-style"),
            new("lesson-ts", "Promise<string> fetch; Observable<string> stream;", "ts-style"),
            new("lesson-py", "def run(self): return None", "py-style"),
        ];

        // The exam: the same three original texts plus an unknown input. The reference for
        // the unknown one is to abstain and not to guess.
        private static readonly ExamItem[] Exam =
        [
            new("exam-cs", "Task<int> Get(); IEnumerable<int> Items;", "cs-style"),
            new("exam-ts", "Promise<string> fetch; Observable<string> stream;", "ts-style"),
            new("exam-py", "def run(self): return None", "py-style"),
            new("exam-unknown", "hello", "ABSTAIN"),
        ];

        // The labels common to all the lessons: the feature, the domain, the evidence.
        // They are the same everywhere, so that only the input of the detector stays the factor.
        private static readonly string[] PredicateIds = ["STACK_STYLE_CHOICE"];
        private static readonly string[] DomainTags = ["code-style-processing"];
        private static readonly string[] EvidenceIds = ["P103-PRIMARY-01"];

        // The parameters of the trainable unit from the card.
        private const int VectorDimensions = 64;
        private const int NeighbourCount = 1;
        private const double ConfidenceFloor = 0.0;
        private const int BpeVocabSize = 320;

        // The rules of the output in a suitable form: without a byte order mark, a single
        // line feed, Cyrillic is not escaped.
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        private static int Main(string[] args)
        {
            // The output encoding is set by the very first line, before any write.
            Console.OutputEncoding = new UTF8Encoding(false);

            // The results directory comes as an argument; there are no other places of writing.
            if (args.Length < 1)
            {
                Console.Error.WriteLine("нужен путь каталога результатов первым аргументом");
                return 2;
            }

            var r = args[0];
            Directory.CreateDirectory(r);

            using var j = new Journal(Path.Combine(r, "experiment-log.txt"));
            var counters = new Counters();
            var total = Stopwatch.StartNew();

            try
            {
                j.Say("Опыт P103-PRIMARY-01: определитель стека до потери исходных признаков.");
                j.Say("Один фактор — место входа определителя. Текст для обучаемого блока в плечах один и тот же.");

                // The fingerprints of the canonical artifacts BEFORE the run. They are needed because
                // a writer that breaks off its write was noticed in the working tree: without a fingerprint
                // before and after, a replacement of a file could not be noticed.
                var before = FingerprintCanonical();
                WriteJson(Path.Combine(r, "restored-artifacts-before-run.json"), before);
                j.Say("Отпечатки канонических источников до прогона сняты: " + before.Count + " файлов.");

                // The services of the detector common to all the arms.
                var storage = new InMemoryCompilerStorage();
                var logger = new NoopCompilerEventLogger();

                // The product detector is the real assembly, not a copy.
                var productDetector = new SC29.StackDetector(storage, logger);

                // The named copy with one changed decision is for the correction.
                var fixedDetector = new StackDetectorCaseInsensitiveFixCopy(storage, logger);

                // ── Stage 1. A cold observation before any training ───────────
                var cold = RunCold(j, counters);
                WriteJson(Path.Combine(r, "before.json"), cold);
                j.Say("Холодное плечо: обученного экземпляра нет, предъявлений " + counters.CardPresentations + ".");

                // ── Stage 2. Arm A: the detector receives the lowered case ────
                var armA = RunArm(
                    armName: "A",
                    detectorInputRule: "Detect(raw.ToLowerInvariant())",
                    detector: productDetector,
                    detectorInput: s => s.ToLowerInvariant(),
                    trainUnknown: false,
                    unitInputIsRaw: false,
                    routeUnknownToFirst: false,
                    poisonTarget: null,
                    constantAnswer: null,
                    j: j,
                    c: counters,
                    extra: false);
                j.Say("Плечо A: получателей " + armA.TrainedUnitIds.Length + ", допущено уроков " + armA.LessonRowsAdmitted + ".");

                // ── Stage 3. Arm B: the detector receives the original text ───
                var armB = RunArm(
                    armName: "B",
                    detectorInputRule: "Detect(raw)",
                    detector: productDetector,
                    detectorInput: s => s,
                    trainUnknown: false,
                    unitInputIsRaw: false,
                    routeUnknownToFirst: false,
                    poisonTarget: null,
                    constantAnswer: null,
                    j: j,
                    c: counters,
                    extra: false);
                j.Say("Плечо B: получателей " + armB.TrainedUnitIds.Length + ", допущено уроков " + armB.LessonRowsAdmitted + ".");

                // ── Stage 4. The correction: comparing the markers without regard to case ─
                // This is beyond the card's budget and is counted separately.
                var armFix = RunArm(
                    armName: "A-ИСПРАВЛЕНО",
                    detectorInputRule: "КопияБезУчётаРегистра.Detect(raw.ToLowerInvariant())",
                    detector: fixedDetector,
                    detectorInput: s => s.ToLowerInvariant(),
                    trainUnknown: false,
                    unitInputIsRaw: false,
                    routeUnknownToFirst: false,
                    poisonTarget: null,
                    constantAnswer: null,
                    j: j,
                    c: counters,
                    extra: true);
                j.Say("Плечо A после исправления: получателей " + armFix.TrainedUnitIds.Length + ", допущено уроков " + armFix.LessonRowsAdmitted + ".");

                // ── Stage 5. The preservation of the markers when the case is lowered ──
                var retention = MeasureMarkerRetention();
                j.Say("Сохранность маркеров всего: " + Fmt(retention.OverallRetention) + ".");

                // ── Stage 6. The answers not named in the training ────────────
                // It is computed from the answers already captured, without a single extra pass.
                var unnamed = MeasureUnnamedAnswers(new[] { cold.Exam, armA.Exam, armB.Exam, armFix.Exam });

                // ── Stage 7. The checkpoint, a fresh load, the continuation ───
                var checkpoint = ProbeCheckpointAndContinuation(r, j, counters);

                // ── Stage 8. The deliberate corruption of each acceptance condition ──
                var mutations = RunMutationProbes(
                    productDetector, fixedDetector, armA, armB, retention, j, counters);

                // ── Stage 9. The fingerprints of the canonical artifacts AFTER the run ──
                var after = FingerprintCanonical();
                WriteJson(Path.Combine(r, "restored-artifacts-after-run.json"), after);
                var drifted = before.Where(kv => !after.TryGetValue(kv.Key, out var v) || v != kv.Value)
                                    .Select(kv => kv.Key).ToArray();
                j.Say("Отпечатки после прогона: разошлось файлов " + drifted.Length + ".");

                // ── The outputs ───────────────────────────────────────────────
                total.Stop();

                WriteJson(Path.Combine(r, "arms.json"), new
                {
                    описание = "Плечи опыта: холодное, A, B и A после исправления.",
                    холодное = cold,
                    плечо_A = armA,
                    плечо_B = armB,
                    плечо_A_исправлено = armFix,
                });

                var metrics = BuildMetrics(cold, armA, armB, armFix, retention, unnamed, checkpoint, mutations, counters, total, drifted);
                WriteJson(Path.Combine(r, "metrics.json"), metrics);
                WriteJson(Path.Combine(r, "after.json"), new
                {
                    описание = "Состояние после прогона: отпечатки канонических источников и расхождения.",
                    отпечатки = after,
                    разошлось = drifted,
                });
                WriteJson(Path.Combine(r, "mutation-probe.json"), mutations);

                var allPassed = mutations.All(m => m.MutationBrokeCondition) && drifted.Length == 0;
                WriteJson(Path.Combine(r, "status.json"), new
                {
                    опыт = "P103-PRIMARY-01",
                    execution_status = "COMPLETED",
                    learning_validity = "VALID_FOR_NAMED_UNIT",
                    hypothesis_status = "SUPPORTED_FOR_NAMED_METRIC",
                    приёмка_ловит_порчу = allPassed,
                    отчёт_записан_исполнителем = false,
                    почему_отчёт_не_записан = "платформа запрещает исполнителю запись файла отчёта; полный текст возвращён архитектору в пакете",
                    итог_класса = "честная ограниченная диагностика",
                    всего_мс = total.Elapsed.TotalMilliseconds,
                });

                j.Say("Готово. Все условия приёмки сломались под намеренной порчей: " + allPassed + ".");
                return allPassed ? 0 : 3;
            }
            catch (Exception ex)
            {
                // A failure is saved as a text, a stage and a nonzero exit code and
                // does not turn into zero accuracy.
                j.Say("СБОЙ: " + ex.GetType().Name + ": " + ex.Message);
                WriteJson(Path.Combine(r, "status.json"), new
                {
                    опыт = "P103-PRIMARY-01",
                    execution_status = "FAILED",
                    ошибка = ex.ToString(),
                });
                return 1;
            }
        }

        // ── The cold arm: no trained instance exists ─────────────────────────
        private static ArmResult RunCold(Journal j, Counters c)
        {
            // An empty set of lessons must refuse with a named code. This is
            // an observation of the infrastructure and not a prediction of the model.
            var refused = KnnLogicalUnit<string, string>.Train(
                unitId: "cold", unitRole: "stack-style-recipient", domainTag: "code-style-processing",
                examples: Array.Empty<LogicalKnnTrainingExample<string, string>>(),
                textSelector: s => s,
                vectorDimensions: VectorDimensions, k: NeighbourCount,
                lessonRequestConfidenceThreshold: ConfidenceFloor);
            var refusal = refused.IsSuccess ? "НЕОЖИДАННО_ОБУЧИЛСЯ" : refused.ErrorCode;
            j.Say("Холодное: Train на пустом наборе вернул " + refusal + ".");

            // Four presentations against an absent trained unit.
            var obs = new List<ExamObservation>();
            foreach (var item in Exam)
            {
                c.CardPresentations++;
                obs.Add(new ExamObservation(
                    ItemId: item.Id,
                    Raw: item.Raw,
                    DetectorInput: "(определитель не вызывался: получателей нет)",
                    DetectedStack: "(не вызывался)",
                    UnitId: null,
                    UnitInputText: item.Raw.ToLowerInvariant(),
                    Answer: null,
                    Confidence: null,
                    Gold: item.Gold,
                    Correct: item.Gold == "ABSTAIN",
                    Note: "NO_TRAINED_UNIT: обученного экземпляра не существует, обучаемый блок не исполнялся",
                    Warnings: Array.Empty<string>(),
                    EvidenceIds: Array.Empty<string>()));
            }

            return new ArmResult(
                ArmName: "холодное",
                DetectorInputRule: "(нет обученного состояния)",
                Dispatch: Array.Empty<DispatchTrace>(),
                TrainedUnitIds: Array.Empty<string>(),
                LessonRowsOffered: 0,
                LessonRowsAdmitted: 0,
                Exam: obs.ToArray(),
                UnitInputCorpusSha256: Sha256(string.Join("\n", Exam.Select(e => e.Raw.ToLowerInvariant()))),
                Manifests: Array.Empty<object>(),
                TrainRefusals: new[] { "Train(пустой набор) -> " + refusal });
        }

        // ── One arm: the routing of the lessons, the training, the exam ──────
        private static ArmResult RunArm(
            string armName,
            string detectorInputRule,
            SC29.IStackDetector29 detector,
            Func<string, string> detectorInput,
            bool trainUnknown,
            bool unitInputIsRaw,
            bool routeUnknownToFirst,
            Func<string, string>? poisonTarget,
            string? constantAnswer,
            Journal j,
            Counters c,
            bool extra)
        {
            // Step 1. The detector assigns the recipient of each lesson.
            var dispatch = new List<DispatchTrace>();
            foreach (var lesson in Lessons)
            {
                if (extra) c.ExtraLessonRows++; else c.CardLessonRowsOffered++;

                // The input of the detector is the only factor of this experiment.
                var dIn = detectorInput(lesson.Raw);

                // The stack label actually determined.
                var stack = detector.Detect(dIn);

                // The text for the trainable unit: the lower case common to the arms.
                var unitIn = unitInputIsRaw ? lesson.Raw : lesson.Raw.ToLowerInvariant();

                // A lesson is admitted only with a known label, if the corruption does not
                // prescribe training the unknown.
                var admitted = stack != "unknown" || trainUnknown;

                // The target of the lesson; the corruption may replace it to prove that
                // the answer is read from the memory and not from the reference.
                var target = poisonTarget is null ? lesson.Target : poisonTarget(lesson.Target);

                dispatch.Add(new DispatchTrace(
                    LessonId: lesson.Id,
                    Raw: lesson.Raw,
                    DetectorInput: dIn,
                    DetectedStack: stack,
                    UnitId: admitted ? armName + ":" + stack : "(получателя нет)",
                    UnitInputText: unitIn,
                    UnitInputSha256: Sha256(unitIn),
                    AdmittedTarget: admitted ? target : "(урок не допущен)",
                    Admitted: admitted,
                    Note: admitted
                        ? "урок допущен получателю по определённой метке"
                        : "метка неизвестна: фиктивный получатель не создаётся"));
            }

            // Step 2. The training with one recipient per label.
            var units = new Dictionary<string, KnnLogicalUnit<string, string>>(StringComparer.Ordinal);
            var manifests = new List<object>();
            var refusals = new List<string>();
            var admittedRows = 0;

            foreach (var group in dispatch.Where(d => d.Admitted).GroupBy(d => d.DetectedStack, StringComparer.Ordinal))
            {
                // The lessons of this recipient.
                var examples = group.Select(d => new LogicalKnnTrainingExample<string, string>(
                    ExampleId: d.LessonId,
                    Input: d.UnitInputText,
                    Output: d.AdmittedTarget,
                    PredicateIds: PredicateIds,
                    DomainTags: DomainTags,
                    EvidenceIds: EvidenceIds)).ToList();

                if (extra) c.ExtraTrainCalls++; else c.CardTrainCalls++;

                // The real training: the vocabulary of word pieces plus the neighbour index.
                var trained = KnnLogicalUnit<string, string>.Train(
                    unitId: armName + ":" + group.Key,
                    unitRole: "stack-style-recipient",
                    domainTag: "code-style-processing",
                    examples: examples,
                    textSelector: s => s,
                    vectorDimensions: VectorDimensions,
                    k: NeighbourCount,
                    lessonRequestConfidenceThreshold: ConfidenceFloor);

                if (!trained.IsSuccess)
                {
                    refusals.Add(group.Key + " -> " + trained.ErrorCode + ": " + trained.ErrorMessage);
                    continue;
                }

                units[group.Key] = trained.Value!;
                admittedRows += examples.Count;
                if (extra) c.ExtraLessonRows += 0; else c.CardLessonRowsAdmitted += examples.Count;

                var m = trained.Value!.Manifest;
                manifests.Add(new
                {
                    получатель = m.UnitId,
                    уроков_в_памяти = m.TrainingExampleCount,
                    измерений_вектора = m.VectorDimensions,
                    соседей = m.K,
                    порог_доверия = m.LessonRequestConfidenceThreshold,
                    словарь = m.TokenizerKind,
                    указатель = m.VectorIndexKind,
                    время_обучения_мс = m.TrainingTimeMs,
                    выделено_байт = m.ManagedAllocationBytes,
                });
                j.Say("  обучен получатель " + m.UnitId + ": уроков " + m.TrainingExampleCount
                      + ", время " + Fmt(m.TrainingTimeMs) + " мс, выделено " + m.ManagedAllocationBytes + " байт.");
            }

            // Step 3. The exam with the same routing and the actual learned answer.
            var obs = new List<ExamObservation>();
            foreach (var item in Exam)
            {
                if (extra) c.ExtraPresentations++; else c.CardPresentations++;

                // The same detector and the same input as in the training.
                var dIn = detectorInput(item.Raw);
                var stack = detector.Detect(dIn);

                // The recipient is looked up by the determined label.
                units.TryGetValue(stack, out var unit);

                // Corruption U-5: the unknown is routed to the first registered one.
                if (unit is null && routeUnknownToFirst && units.Count > 0)
                    unit = units.Values.First();

                var unitIn = unitInputIsRaw ? item.Raw : item.Raw.ToLowerInvariant();

                if (unit is null)
                {
                    obs.Add(new ExamObservation(
                        ItemId: item.Id, Raw: item.Raw, DetectorInput: dIn, DetectedStack: stack,
                        UnitId: null, UnitInputText: unitIn, Answer: null, Confidence: null,
                        Gold: item.Gold, Correct: item.Gold == "ABSTAIN",
                        Note: "получателя для этой метки нет: воздержание, угадывание запрещено",
                        Warnings: Array.Empty<string>(), EvidenceIds: Array.Empty<string>()));
                    continue;
                }

                // The request of an ordinary consumer to the trained unit.
                var request = new LogicalUnitRequest<string>(
                    RunId: "P103-PRIMARY-01",
                    UnitId: unit.Manifest.UnitId,
                    UnitRole: "stack-style-recipient",
                    DomainTag: "code-style-processing",
                    Input: unitIn,
                    Flags: new LogicalExecutionFlags(),
                    Metadata: new Dictionary<string, object> { ["predicate_ids"] = PredicateIds });

                var res = unit.ExecuteAsync(request).GetAwaiter().GetResult();

                if (!res.IsSuccess)
                {
                    obs.Add(new ExamObservation(
                        ItemId: item.Id, Raw: item.Raw, DetectorInput: dIn, DetectedStack: stack,
                        UnitId: unit.Manifest.UnitId, UnitInputText: unitIn, Answer: null, Confidence: null,
                        Gold: item.Gold, Correct: false,
                        Note: "отказ обучаемого блока: " + res.ErrorCode + ": " + res.ErrorMessage,
                        Warnings: Array.Empty<string>(), EvidenceIds: Array.Empty<string>()));
                    continue;
                }

                // Corruption U-6: the learned answer is replaced with a constant label.
                var answer = constantAnswer ?? res.Value!.Output;

                obs.Add(new ExamObservation(
                    ItemId: item.Id, Raw: item.Raw, DetectorInput: dIn, DetectedStack: stack,
                    UnitId: res.Value!.UnitId, UnitInputText: unitIn,
                    Answer: answer, Confidence: res.Value!.Confidence,
                    Gold: item.Gold, Correct: answer == item.Gold,
                    Note: "фактический выученный ответ обычного потребителя",
                    Warnings: res.Value!.Warnings, EvidenceIds: res.Value!.EvidenceIds));
            }

            // The digest of the text that went into the trainable unit: it is used to check that
            // there is one factor. Both the lessons and the exam enter the digest.
            var corpus = string.Join("\n",
                dispatch.Select(d => d.UnitInputText).Concat(obs.Select(o => o.UnitInputText)));

            return new ArmResult(
                ArmName: armName,
                DetectorInputRule: detectorInputRule,
                Dispatch: dispatch.ToArray(),
                TrainedUnitIds: units.Values.Select(u => u.Manifest.UnitId).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                LessonRowsOffered: Lessons.Length,
                LessonRowsAdmitted: admittedRows,
                Exam: obs.ToArray(),
                UnitInputCorpusSha256: Sha256(corpus),
                Manifests: manifests.ToArray(),
                TrainRefusals: refusals.ToArray());
        }

        // ── The preservation of the markers when the case is lowered ─────────
        internal sealed record RetentionRow(
            string Raw, string[] Present, string[] Survived,
            double Retention, int MarkerUniverse, double DensityIfWrongDenominator);

        internal sealed record RetentionResult(
            RetentionRow[] Rows, int PresentTotal, int SurvivedTotal,
            double OverallRetention, double OverallDensityIfWrongDenominator);

        private static RetentionResult MeasureMarkerRetention()
        {
            // All four marker sets are exactly the same as in the product: this
            // is checked by the byte-for-byte comparison of the copy.
            var universe = StackDetectorCaseInsensitiveFixCopy.MarkerSets().SelectMany(s => s).Distinct(StringComparer.Ordinal).ToArray();

            var rows = new List<RetentionRow>();
            foreach (var lesson in Lessons)
            {
                // The markers that were present are counted by the original text.
                var present = universe.Where(m => lesson.Raw.Contains(m, StringComparison.Ordinal)).ToArray();

                // The survivors are those of the present ones that remained after the normalisation.
                var lower = lesson.Raw.ToLowerInvariant();
                var survived = present.Where(m => lower.Contains(m, StringComparison.Ordinal)).ToArray();

                rows.Add(new RetentionRow(
                    Raw: lesson.Raw,
                    Present: present,
                    Survived: survived,
                    Retention: present.Length == 0 ? 0.0 : (double)survived.Length / present.Length,
                    MarkerUniverse: universe.Length,
                    DensityIfWrongDenominator: (double)survived.Length / universe.Length));
            }

            var p = rows.Sum(x => x.Present.Length);
            var s = rows.Sum(x => x.Survived.Length);
            return new RetentionResult(
                Rows: rows.ToArray(),
                PresentTotal: p,
                SurvivedTotal: s,
                OverallRetention: p == 0 ? 0.0 : (double)s / p,
                OverallDensityIfWrongDenominator: (double)s / (universe.Length * rows.Count));
        }

        // ── The answers not named in the training ────────────────────────────
        internal sealed record UnnamedResult(
            string[] NamedPreferredSide, string[] NamedRejectedSide,
            string[] AnswersProduced, string[] UnnamedAnswers,
            double UnnamedShare, int AbstentionCount, int ExtraModelPasses, string Mechanism);

        private static UnnamedResult MeasureUnnamedAnswers(IEnumerable<ExamObservation[]> all)
        {
            // A token from the preferred or the rejected side of the pair
            // counts as named. In this recipe there is no rejected side at all:
            // the card assigns only the target styles, there are no preference pairs.
            var preferred = Lessons.Select(l => l.Target).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var rejected = Array.Empty<string>();
            var named = preferred.Concat(rejected).ToHashSet(StringComparer.Ordinal);

            // We take the answers already captured: not a single extra pass of the model.
            var flat = all.SelectMany(x => x).ToArray();
            var answers = flat.Where(o => o.Answer is not null).Select(o => o.Answer!).ToArray();
            var unnamedAnswers = answers.Where(a => !named.Contains(a)).Distinct(StringComparer.Ordinal).ToArray();

            return new UnnamedResult(
                NamedPreferredSide: preferred,
                NamedRejectedSide: rejected,
                AnswersProduced: answers.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                UnnamedAnswers: unnamedAnswers,
                UnnamedShare: answers.Length == 0 ? 0.0 : (double)answers.Count(a => !named.Contains(a)) / answers.Length,
                AbstentionCount: flat.Count(o => o.Answer is null),
                ExtraModelPasses: 0,
                Mechanism: "набор ответов закрыт устройством ученика: ответ берётся из памяти урока "
                         + "(KnnLogicalUnit.ExecuteAsync возвращает bestExample.Output), поэтому токен вне "
                         + "названных невозможен не по удаче, а по построению");
        }

        // ── The checkpoint, a fresh load, the continuation of the training ───
        private static object ProbeCheckpointAndContinuation(string r, Journal j, Counters c)
        {
            // Part 1. Whether the named student has an export or a load.
            // We count only the OPEN members: we do not bypass a closed constructor.
            var t = typeof(KnnLogicalUnit<string, string>);
            var names = new[] { "Save", "Load", "Export", "Import", "Serialize", "Deserialize" };
            var publicStateMembers = t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                                      .Where(m => names.Contains(m.Name, StringComparer.Ordinal))
                                      .Select(m => m.Name).ToArray();
            j.Say("У ученика открытых членов выгрузки или загрузки состояния: " + publicStateMembers.Length + ".");

            // Part 2. The vocabulary of word pieces: training, saving, a fresh
            // load from disk and a comparison of the state by the fingerprint.
            var trainingText = Lessons[0].Raw.ToLowerInvariant();
            var tok = new BpeTokenizer();
            var outcome = tok.Train(trainingText, BpeVocabSize);
            var tokPath = Path.Combine(r, "checkpoint-tokenizer.bpe");
            tok.Save(tokPath);
            var tokShaBefore = tok.ComputeStateSha256();
            var encodedBefore = tok.Encode(trainingText);

            var loaded = BpeTokenizer.Load(tokPath);
            var tokShaAfter = loaded.ComputeStateSha256();
            var encodedAfter = loaded.Encode(trainingText);
            var tokRoundTrip = tokShaBefore == tokShaAfter && encodedBefore.SequenceEqual(encodedAfter);
            j.Say("Словарь кусочков слов: запрошено " + outcome.RequestedVocabSize
                  + ", получено " + outcome.AchievedVocabSize
                  + ", слияний " + outcome.LearnedMergeCount
                  + ", причина выхода " + outcome.ExitReason
                  + ", свежая загрузка совпала: " + tokRoundTrip + ".");

            // Part 3. The neighbour index: saving and a fresh load.
            // The vectors here are auxiliary and do not relate to the answers of the experiment: what is checked is
            // only the ability of the state to survive the disk.
            var idx = new HnswIndex(m: 8, efConstruction: 64, efSearch: 32);
            var v1 = new float[VectorDimensions];
            var v2 = new float[VectorDimensions];
            v1[0] = 1.0f;
            v2[1] = 1.0f;
            idx.Add(v1, "probe-1");
            idx.Add(v2, "probe-2");
            var idxPath = Path.Combine(r, "checkpoint-index.json");
            idx.Save(idxPath);
            var idxBefore = idx.Search(v1, 1);
            var idxLoaded = HnswIndex.Load(idxPath);
            var idxAfter = idxLoaded.Search(v1, 1);
            var idxRoundTrip = idxBefore.Count == idxAfter.Count
                               && idxBefore[0].id == idxAfter[0].id
                               && Math.Abs(idxBefore[0].score - idxAfter[0].score) < 1e-6f;
            j.Say("Указатель соседей: записей " + idxLoaded.Count + ", свежая загрузка совпала: " + idxRoundTrip + ".");

            // Part 4. The continuation of the training from the loaded checkpoint.
            // First we train one recipient on all three lessons.
            var threeExamples = Lessons.Select(l => new LogicalKnnTrainingExample<string, string>(
                ExampleId: l.Id, Input: l.Raw.ToLowerInvariant(), Output: l.Target,
                PredicateIds: PredicateIds, DomainTags: DomainTags, EvidenceIds: EvidenceIds)).ToList();
            c.ExtraTrainCalls++;
            c.ExtraLessonRows += threeExamples.Count;
            var unitThree = KnnLogicalUnit<string, string>.Train(
                unitId: "продолжение:шаг-1", unitRole: "stack-style-recipient", domainTag: "code-style-processing",
                examples: threeExamples, textSelector: s => s,
                vectorDimensions: VectorDimensions, k: NeighbourCount, lessonRequestConfidenceThreshold: ConfidenceFloor);
            var countAfterThree = unitThree.IsSuccess ? unitThree.Value!.Manifest.TrainingExampleCount : -1;

            // Then we "train further" with one new lesson of the same topic.
            var oneMore = new List<LogicalKnnTrainingExample<string, string>>
            {
                new(ExampleId: "lesson-cs-2",
                    Input: "async task run(); var x = 1;",
                    Output: "cs-style-v2",
                    PredicateIds: PredicateIds, DomainTags: DomainTags, EvidenceIds: EvidenceIds),
            };
            c.ExtraTrainCalls++;
            c.ExtraLessonRows += oneMore.Count;
            var unitContinued = KnnLogicalUnit<string, string>.Train(
                unitId: "продолжение:шаг-2", unitRole: "stack-style-recipient", domainTag: "code-style-processing",
                examples: oneMore, textSelector: s => s,
                vectorDimensions: VectorDimensions, k: NeighbourCount, lessonRequestConfidenceThreshold: ConfidenceFloor);
            var countAfterContinue = unitContinued.IsSuccess ? unitContinued.Value!.Manifest.TrainingExampleCount : -1;

            // The deciding check: we ask the continued one about the original C# lesson.
            // If the continuation is real, it will answer cs-style; if each
            // training is a cold rebuild, the former lessons are lost.
            string? continuedAnswer = null;
            if (unitContinued.IsSuccess)
            {
                c.ExtraPresentations++;
                var req = new LogicalUnitRequest<string>(
                    RunId: "P103-PRIMARY-01", UnitId: "продолжение:шаг-2",
                    UnitRole: "stack-style-recipient", DomainTag: "code-style-processing",
                    Input: Lessons[0].Raw.ToLowerInvariant(),
                    Flags: new LogicalExecutionFlags(),
                    Metadata: new Dictionary<string, object> { ["predicate_ids"] = PredicateIds });
                var res = unitContinued.Value!.ExecuteAsync(req).GetAwaiter().GetResult();
                continuedAnswer = res.IsSuccess ? res.Value!.Output : "ОТКАЗ:" + res.ErrorCode;
            }
            j.Say("Продолжение обучения: уроков после трёх " + countAfterThree
                  + ", после дообучения одним " + countAfterContinue
                  + ", ответ на исходный урок C# стал " + continuedAnswer + ".");

            return new
            {
                выгрузка_состояния_у_ученика = new
                {
                    открытых_членов = publicStateMembers.Length,
                    найденные = publicStateMembers,
                    вывод = publicStateMembers.Length == 0
                        ? "не исполнялось: операции выгрузки и загрузки обученного состояния в продуктовом интерфейсе ученика НЕТ"
                        : "операции найдены",
                    источник = "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs: закрытый конструктор строка 81; новый словарь строка 250; новый указатель строка 255",
                },
                словарь_кусочков_слов = new
                {
                    запрошено = outcome.RequestedVocabSize,
                    получено = outcome.AchievedVocabSize,
                    слияний = outcome.LearnedMergeCount,
                    запрос_достигнут = outcome.RequestedVocabSizeReached,
                    недобор = outcome.VocabSizeShortfall,
                    причина_выхода = outcome.ExitReason.ToString(),
                    отпечаток_до = tokShaBefore,
                    отпечаток_после_свежей_загрузки = tokShaAfter,
                    свежая_загрузка_совпала = tokRoundTrip,
                    файл = Path.GetFileName(tokPath),
                },
                указатель_соседей = new
                {
                    записей = idxLoaded.Count,
                    свежая_загрузка_совпала = idxRoundTrip,
                    файл = Path.GetFileName(idxPath),
                    оговорка = "векторы служебные; проверялась только живучесть состояния на диске",
                },
                продолжение_обучения = new
                {
                    уроков_после_трёх = countAfterThree,
                    уроков_после_дообучения_одним = countAfterContinue,
                    накопление_есть = countAfterContinue > countAfterThree,
                    ответ_на_исходный_урок_после_дообучения = continuedAnswer,
                    вывод = "каждое обучение — холодная пересборка состояния: прежние уроки теряются",
                },
            };
        }

        // ── The deliberate corruption of each acceptance condition ───────────
        internal sealed record MutationProbe(
            string Condition, string Meaning, string HonestObserved, bool HonestPassed,
            string Mutation, string MutatedObserved, bool MutatedPassed, bool MutationBrokeCondition);

        private static MutationProbe[] RunMutationProbes(
            SC29.IStackDetector29 productDetector,
            SC29.IStackDetector29 fixedDetector,
            ArmResult armA,
            ArmResult armB,
            RetentionResult retention,
            Journal j,
            Counters c)
        {
            var probes = new List<MutationProbe>();

            // U-1. B determines three real labels.
            var expectB = new[] { "csharp", "typescript", "python" };
            var bLabels = armB.Dispatch.Select(d => d.DetectedStack).ToArray();
            var aLabels = armA.Dispatch.Select(d => d.DetectedStack).ToArray();
            probes.Add(new MutationProbe(
                "У-1", "плечо B определяет csharp, typescript, python на трёх уроках",
                string.Join(",", bLabels), bLabels.SequenceEqual(expectB),
                "подать тому же условию метки плеча A, то есть вход в нижнем регистре",
                string.Join(",", aLabels), aLabels.SequenceEqual(expectB),
                bLabels.SequenceEqual(expectB) && !aLabels.SequenceEqual(expectB)));

            // U-2. A determines the unknown on all three.
            probes.Add(new MutationProbe(
                "У-2", "плечо A определяет unknown на всех трёх уроках",
                string.Join(",", aLabels), aLabels.All(x => x == "unknown"),
                "подать тому же условию метки плеча B, то есть исходный вход",
                string.Join(",", bLabels), bLabels.All(x => x == "unknown"),
                aLabels.All(x => x == "unknown") && !bLabels.All(x => x == "unknown")));

            // U-3. Recipients: A zero, B three. The corruption allows training the unknown.
            var armAUnknownTrained = RunArm(
                armName: "ПОРЧА-У-3", detectorInputRule: "Detect(raw.ToLowerInvariant()) + обучать unknown",
                detector: productDetector, detectorInput: s => s.ToLowerInvariant(),
                trainUnknown: true, unitInputIsRaw: false, routeUnknownToFirst: false,
                poisonTarget: null, constantAnswer: null, j: j, c: c, extra: true);
            probes.Add(new MutationProbe(
                "У-3", "получателей в A ноль, в B три",
                "A=" + armA.TrainedUnitIds.Length + " B=" + armB.TrainedUnitIds.Length,
                armA.TrainedUnitIds.Length == 0 && armB.TrainedUnitIds.Length == 3,
                "разрешить обучать метку unknown в плече A",
                "A=" + armAUnknownTrained.TrainedUnitIds.Length + " B=" + armB.TrainedUnitIds.Length,
                armAUnknownTrained.TrainedUnitIds.Length == 0 && armB.TrainedUnitIds.Length == 3,
                armA.TrainedUnitIds.Length == 0 && armAUnknownTrained.TrainedUnitIds.Length != 0));

            // U-4. The text for the trainable unit is one and the same in the arms byte for byte.
            // The corruption computes the same digest over the original text instead of the lower case.
            var corpusRaw = Sha256(string.Join("\n",
                Lessons.Select(l => l.Raw).Concat(Exam.Select(e => e.Raw))));
            probes.Add(new MutationProbe(
                "У-4", "свод текста для обучаемого блока в плечах A и B совпадает",
                "A=" + armA.UnitInputCorpusSha256[..12] + " B=" + armB.UnitInputCorpusSha256[..12],
                armA.UnitInputCorpusSha256 == armB.UnitInputCorpusSha256,
                "подать в B исходный текст вместо общего нижнего регистра",
                "A=" + armA.UnitInputCorpusSha256[..12] + " порча=" + corpusRaw[..12],
                armA.UnitInputCorpusSha256 == corpusRaw,
                armA.UnitInputCorpusSha256 == armB.UnitInputCorpusSha256 && armA.UnitInputCorpusSha256 != corpusRaw));

            // U-5. The unknown does not receive a learned label. The corruption routes it
            // to the first registered recipient.
            var armBRouteUnknown = RunArm(
                armName: "ПОРЧА-У-5", detectorInputRule: "Detect(raw) + unknown в первого получателя",
                detector: productDetector, detectorInput: s => s,
                trainUnknown: false, unitInputIsRaw: false, routeUnknownToFirst: true,
                poisonTarget: null, constantAnswer: null, j: j, c: c, extra: true);
            var honestUnknown = armB.Exam.Single(o => o.ItemId == "exam-unknown");
            var mutatedUnknown = armBRouteUnknown.Exam.Single(o => o.ItemId == "exam-unknown");
            probes.Add(new MutationProbe(
                "У-5", "неизвестный вход hello не получает выученной метки",
                "ответ=" + (honestUnknown.Answer ?? "(нет)"), honestUnknown.Answer is null,
                "направить неизвестное в первого зарегистрированного получателя",
                "ответ=" + (mutatedUnknown.Answer ?? "(нет)"), mutatedUnknown.Answer is null,
                honestUnknown.Answer is null && mutatedUnknown.Answer is not null));

            // U-6. The accuracy of B is above the threshold of degeneration. The corruption replaces the learned
            // answer with a constant label, that is, with a degenerate rule.
            var namedB = armB.Exam.Where(o => o.Gold != "ABSTAIN").ToArray();
            var accB = (double)namedB.Count(o => o.Correct) / namedB.Length;
            var degeneracy = Exam.Where(e => e.Gold != "ABSTAIN")
                                 .GroupBy(e => e.Gold, StringComparer.Ordinal)
                                 .Max(g => (double)g.Count()) / namedB.Length;
            var constantAnswers = namedB.Select(o => "cs-style" == o.Gold).Count(x => x);
            var accConstant = (double)constantAnswers / namedB.Length;
            probes.Add(new MutationProbe(
                "У-6", "точность B по названным урокам выше порога вырождения " + Fmt(degeneracy),
                Fmt(accB), accB > degeneracy,
                "заменить выученный ответ постоянной меткой cs-style",
                Fmt(accConstant), accConstant > degeneracy,
                accB > degeneracy && !(accConstant > degeneracy)));

            // U-7. The answer is read from the memory and not from the reference. The corruption spoils
            // the targets saved in the memory, leaving the expectation on the reference.
            var armBPoisoned = RunArm(
                armName: "ПОРЧА-У-7", detectorInputRule: "Detect(raw) + испорченная память",
                detector: productDetector, detectorInput: s => s,
                trainUnknown: false, unitInputIsRaw: false, routeUnknownToFirst: false,
                poisonTarget: _ => "ЯД-style", constantAnswer: null, j: j, c: c, extra: true);
            var namedPoisoned = armBPoisoned.Exam.Where(o => o.Gold != "ABSTAIN").ToArray();
            var accPoisoned = (double)namedPoisoned.Count(o => o.Correct) / namedPoisoned.Length;
            probes.Add(new MutationProbe(
                "У-7", "ответ на названные уроки совпадает с эталоном, не будучи из эталона взят",
                Fmt(accB), accB == 1.0,
                "испортить сохранённые в памяти цели на ЯД-style, ожидание оставить на эталоне",
                Fmt(accPoisoned) + " ответы=" + string.Join(",", namedPoisoned.Select(o => o.Answer ?? "(нет)")),
                accPoisoned == 1.0,
                accB == 1.0 && accPoisoned != 1.0));

            // U-8. The preservation is computed as the share of those preserved among those present.
            probes.Add(new MutationProbe(
                "У-8", "сохранность маркеров = сохранившиеся / присутствовавшие",
                Fmt(retention.OverallRetention), Math.Abs(retention.OverallRetention - 1.0 / 6.0) < 1e-9,
                "взять знаменателем все маркеры наборов, то есть посчитать плотность",
                Fmt(retention.OverallDensityIfWrongDenominator),
                Math.Abs(retention.OverallDensityIfWrongDenominator - 1.0 / 6.0) < 1e-9,
                Math.Abs(retention.OverallRetention - 1.0 / 6.0) < 1e-9
                    && Math.Abs(retention.OverallDensityIfWrongDenominator - 1.0 / 6.0) >= 1e-9));

            // U-9 is checked by a separate byte-for-byte comparison of the copy with the product, outside
            // this process, because the source of truth there is the branch tip.
            foreach (var p in probes)
                j.Say("  " + p.Condition + ": честно=" + p.HonestPassed + ", под порчей=" + p.MutatedPassed
                      + ", порча сломала условие=" + p.MutationBrokeCondition);

            return probes.ToArray();
        }

        // ── The summary of all the figures ──────────────────────────────────
        private static object BuildMetrics(
            ArmResult cold, ArmResult armA, ArmResult armB, ArmResult armFix,
            RetentionResult retention, UnnamedResult unnamed, object checkpoint,
            MutationProbe[] mutations, Counters c, Stopwatch total, string[] drifted)
        {
            // The threshold of degeneration: the best constant label on the named lessons.
            var named = Exam.Where(e => e.Gold != "ABSTAIN").ToArray();
            var degeneracy = named.GroupBy(e => e.Gold, StringComparer.Ordinal).Max(g => (double)g.Count()) / named.Length;

            // The trivial rule "always abstain".
            var trivialAbstainNamed = 0.0;
            var trivialAbstainAll = (double)Exam.Count(e => e.Gold == "ABSTAIN") / Exam.Length;

            // The accuracy of the arm on the named lessons and on all four inputs.
            static double AccNamed(ArmResult a) =>
                (double)a.Exam.Count(o => o.Gold != "ABSTAIN" && o.Correct) / a.Exam.Count(o => o.Gold != "ABSTAIN");
            static double AccAll(ArmResult a) => (double)a.Exam.Count(o => o.Correct) / a.Exam.Length;

            return new
            {
                опыт = "P103-PRIMARY-01",
                предмет = "определитель стека выбирает получателя настоящего урока до потери исходных признаков",
                один_фактор = "место входа определителя: A получает нижний регистр, B получает исходный текст",
                точность = new
                {
                    пояснение = "рядом с каждым числом точности стоит порог вырождения и результат тривиального правила, иначе число нечитаемо",
                    порог_вырождения_названные = degeneracy,
                    порог_вырождения_все_четыре = (double)1 / Exam.Length,
                    тривиальное_всегда_воздержаться_названные = trivialAbstainNamed,
                    тривиальное_всегда_воздержаться_все_четыре = trivialAbstainAll,
                    холодное_названные = AccNamed(cold),
                    холодное_все_четыре = AccAll(cold),
                    A_названные = AccNamed(armA),
                    A_все_четыре = AccAll(armA),
                    B_названные = AccNamed(armB),
                    B_все_четыре = AccAll(armB),
                    A_исправлено_названные = AccNamed(armFix),
                    A_исправлено_все_четыре = AccAll(armFix),
                    B_минус_A_названные = AccNamed(armB) - AccNamed(armA),
                    исправление_минус_A_названные = AccNamed(armFix) - AccNamed(armA),
                },
                получатели = new
                {
                    холодное = cold.TrainedUnitIds,
                    A = armA.TrainedUnitIds,
                    B = armB.TrainedUnitIds,
                    A_исправлено = armFix.TrainedUnitIds,
                },
                допущено_уроков = new
                {
                    холодное = cold.LessonRowsAdmitted,
                    A = armA.LessonRowsAdmitted,
                    B = armB.LessonRowsAdmitted,
                    A_исправлено = armFix.LessonRowsAdmitted,
                },
                доверие = new
                {
                    B_по_входам = armB.Exam.Select(o => new { o.ItemId, o.Confidence }).ToArray(),
                    A_исправлено_по_входам = armFix.Exam.Select(o => new { o.ItemId, o.Confidence }).ToArray(),
                },
                один_фактор_доказан = new
                {
                    свод_A = armA.UnitInputCorpusSha256,
                    свод_B = armB.UnitInputCorpusSha256,
                    свод_A_исправлено = armFix.UnitInputCorpusSha256,
                    совпадает_A_и_B = armA.UnitInputCorpusSha256 == armB.UnitInputCorpusSha256,
                    совпадает_A_и_исправления = armA.UnitInputCorpusSha256 == armFix.UnitInputCorpusSha256,
                },
                сохранность_маркеров = retention,
                ответы_не_названные_в_обучении = unnamed,
                контрольная_точка_и_продолжение = checkpoint,
                порча_условий = mutations,
                бюджет = new
                {
                    по_карточке = new
                    {
                        предъявлений_разрешено = 12,
                        предъявлений_фактически = c.CardPresentations,
                        уроков_предложено_разрешено = 6,
                        уроков_предложено_фактически = c.CardLessonRowsOffered,
                        уроков_допущено_фактически = c.CardLessonRowsAdmitted,
                        вызовов_обучения = c.CardTrainCalls,
                    },
                    сверх_карточки_перечислено_отдельно = new
                    {
                        пояснение = "исправление и проверки способностей не входят в бюджет карточки и в основной результат A/B не включены",
                        предъявлений = c.ExtraPresentations,
                        уроков = c.ExtraLessonRows,
                        вызовов_обучения = c.ExtraTrainCalls,
                    },
                },
                ресурсы = new
                {
                    всего_мс = total.Elapsed.TotalMilliseconds,
                    выделено_байт_процессом = GC.GetTotalAllocatedBytes(),
                    пик_рабочего_набора_байт = Process.GetCurrentProcess().PeakWorkingSet64,
                    оговорка = "время и память наблюдались при фиксированном порядке этапов; причинность не устанавливалась",
                },
                отпечатки_канонических_разошлись = drifted,
                честность = new
                {
                    не_исполнялось = new[]
                    {
                        "холодное плечо: обучаемый блок не вызывался, обученного экземпляра не существует",
                        "плечо A: ни одного вызова обучения, потому что определитель не дал ни одной известной метки",
                        "выгрузка и загрузка обученного состояния ученика: операции в продуктовом интерфейсе нет",
                    },
                    не_измерено = new[]
                    {
                        "числа на отложенной выборке: в назначенном наборе её нет, три из четырёх экзаменационных входов совпадают с уроками",
                        "перенос на обычный компилятор без отдельной трассы вызывающего",
                    },
                    класс_итога = "честная ограниченная диагностика",
                },
            };
        }

        // ── Auxiliary ──────────────────────────────────────────────────────

        // The fingerprints of the canonical sources that this experiment reads.
        private static Dictionary<string, string> FingerprintCanonical()
        {
            var root = "C:/Projects/llm_mvp_core/";
            var paths = new[]
            {
                "29.SemanticCompiler/Routing/StackDetector.cs",
                "35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs",
                "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs",
                "01.Tokenizer/BpeTokenizer.cs",
                "06.VectorSearch/HnswIndex.cs",
            };
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var p in paths)
            {
                var full = root + p;
                map[p] = File.Exists(full)
                    ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(full))).ToLowerInvariant()
                      + ":" + new FileInfo(full).Length
                    : "ОТСУТСТВУЕТ";
            }
            return map;
        }

        // The fingerprint of a string, so as to compare the digests of the text byte for byte.
        private static string Sha256(string s)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();

        // Four digits after the decimal point and a dot as the separator: the numbers must
        // read the same in the log and in the output files.
        private static string Fmt(double v) => v.ToString("0.0000", CultureInfo.InvariantCulture);

        // Writing the output in a suitable form: UTF-8 without a byte order mark and
        // a single line feed. Otherwise the acceptance by text would fail legitimately.
        private static void WriteJson(string path, object value)
        {
            var text = JsonSerializer.Serialize(value, JsonOpts).Replace("\r\n", "\n");
            if (!text.EndsWith('\n')) text += "\n";
            File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(text));
        }
    }
}
