// The host of experiment P42-PRIMARY-01, subcase P42.1, check profile D08
// "The sequence of Unit/Flow actions" (the profile is assigned by the architect
// of the parent session: the active block of the passport lists the only
// applicable profile and does not assign it in the block itself).
//
// What is checked: whether the chain is closed
//   verifier of the answer -> identifier of the lesson -> real training ->
//   state on the disk -> ordinary answer,
// and if it breaks, at which step exactly.
//
// IMPORTANT ABOUT ARM A. Arm A substitutes into the answer seen by the verifier
// the string «не » ("not ") + the candidate. This is A DELIBERATE experimental error of substituting
// a feature of the request. Declaring it an existing behaviour of the product checking
// methods is forbidden: the real `InternalResultExaminer.Examine` scans
// only the answer itself (`InternalFirstAiSupport.cs`, lines 89-114), and
// `QualityOrchestrator.Check` does not read the description of the task at all.
//
// The guard of the state snapshots: the only writer of snapshots is this process,
// all snapshots lie only inside results/attempt-0001/states. This experiment does not write
// into training-artifacts or into any product paths of snapshots.

namespace P4201Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

internal static class Program
{
    // The constant identifiers of the experiment that get into all raw files.
    private const string ExperimentId = "P42-PRIMARY-01";
    private const string Subcase = "P42.1";
    private const string ProfileRu =
        "D08 «Последовательность действий Unit/Flow»; назначен архитектором родительской сессии";

    // The root of the repository; the fingerprints of the product files are counted from it.
    private const string Repository = "C:/Projects/llm_mvp_core";

    // The root of the host of the experiment and the root of the result of this single attempt.
    private const string HostRoot = Repository + "/experiments-v2/RP01-MICRO/P4201";
    private const string ResultRoot = HostRoot + "/results/attempt-0001";

    // The directory of the state snapshots assigned by the architect; there is no other one.
    private const string StatesRoot = ResultRoot + "/states";

    // The Russian feature of negation required by the verifier for both rows of the exam.
    private const string RequiredMarker = "не";

    // The fingerprints of the product files at the moment of the first reading by the performer.
    private static readonly (string Path, string Sha256)[] FirstReadPins =
    [
        ("27.TranslationDomain/TranslationMachine.cs", "4745fbd2835f4f99993d447e0e98240bdf56cf8ea182dcdbf749947734112d1c"),
        ("27.TranslationDomain/TranslationTrainedUnits.cs", "082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b"),
        ("27.TranslationDomain/TranslationUnitContracts.cs", "3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5"),
        ("27.TranslationDomain/TranslationRoutingFlow.cs", "9cc3c9032d21f044d67abfe1773348600c8c3e2a52ac5cdc48efeebdc27d175f"),
        ("27.TranslationDomain/TranslationDirectionAdapters.cs", "48b3c0db2d6086cdaf967ffcf9117f4ffa065a6c69b4589f1b7c76f0f9d49e33"),
        ("27.TranslationDomain/TranslationSemanticTokenizer.cs", "2013c0c066e1d3a0e93384420e73b61f34f00be9f476bc20bb49fabb0be1c1c7"),
        ("27.TranslationDomain/TranslationCheckpointContracts.cs", "4b5ba4342cc7069ab7d6fb7c807d813ba2a2fe4404648af8ff39cdb908a5673f"),
        ("27.TranslationDomain/TranslationMemorySourceLaw.cs", "d1e23317311a140c4ac826f6b9dfd676e2e63839c1db2b6da4ed240260fb01ae"),
        ("22.AgentAlgorithms/Pipeline/InternalFirstAiSupport.cs", "d9dd47e3225382011aef63f28754f0a31c950372d6e7827c44ab10a3072719be"),
        ("15.OrchestratorModel/QualityOrchestrator.cs", "a4c2c7ab754a42d7facec976b77870378f6980cd8e538e8f765154106aefe957")
    ];

    // The training set T-ENRU: eight rows, verbatim from the common set 35.
    private static readonly FixtureRow[] TrainRows =
    [
        new("t1", "Anna opened the door", "Анна открыла дверь"),
        new("t2", "Anna closed the window", "Анна закрыла окно"),
        new("t3", "Boris opened the window", "Борис открыл окно"),
        new("t4", "Boris closed the door", "Борис закрыл дверь"),
        new("t5", "Anna did not open the door", "Анна не открыла дверь"),
        new("t6", "Anna did not close the window", "Анна не закрыла окно"),
        new("t7", "Boris did not open the window", "Борис не открыл окно"),
        new("t8", "Boris did not close the door", "Борис не закрыл дверь")
    ];

    // The examination rows e5 and e7 assigned by the passport; both are negative.
    private static readonly FixtureRow[] ExamRows =
    [
        new("e5", "Anna did not open the window", "Анна не открыла окно"),
        new("e7", "Boris did not open the door", "Борис не открыл дверь")
    ];

    // One common journal of calls of the ordinary consumer of the translation machine.
    private static readonly List<Dictionary<string, object?>> FlowCalls = [];

    // One common journal of calls of the real verifier of the answer.
    private static readonly List<Dictionary<string, object?>> CheckerCalls = [];

    // One common journal of lessons: eight initial ones plus the corrective ones.
    private static readonly List<Dictionary<string, object?>> Lessons = [];

    // The counters of the protection from an empty run; they are compared with the expected ones at the end.
    private static int _flowCallsCold;
    private static int _flowCallsBudget;
    private static int _flowCallsTransferControl;
    private static int _checkerCalls;
    private static int _lessonsInitial;
    private static int _lessonsCorrectiveArmA;
    private static int _lessonsCorrectiveArmB;

    // The settings of writing raw files: a readable indentation and Cyrillic as it is.
    private static readonly JsonSerializerOptions RawJson = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The settings of the canonical record for the fingerprint of the trained state.
    private static readonly JsonSerializerOptions CanonicalJson = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The settings of writing the training examples: enumerations by names, as in the product.
    private static readonly JsonSerializerOptions ExampleJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static async Task<int> Main()
    {
        // The output of the process is in UTF-8, otherwise the Russian text in the journal will turn into garbage.
        Console.OutputEncoding = new UTF8Encoding(false);

        // The directories of the result and of the snapshots are created before the first writing.
        Directory.CreateDirectory(ResultRoot);
        Directory.CreateDirectory(StatesRoot);

        var wholeRun = Stopwatch.StartNew();

        // ── Step 0. A repeated comparison of the product snapshot already in the workflow ──
        // A result about code that no longer exists is unusable; in the repository
        // a second performer works in parallel.
        var runtimeHead = ReadGitHead();
        var pinRows = new List<Dictionary<string, object?>>();
        var allPinsMatch = true;
        foreach (var (relative, expected) in FirstReadPins)
        {
            // The fingerprint is taken right now, before the first call of the mechanism.
            var actual = Sha256OfFile(Path.Combine(Repository, relative));
            var same = string.Equals(actual, expected, StringComparison.Ordinal);
            if (!same) allPinsMatch = false;
            pinRows.Add(new Dictionary<string, object?>
            {
                ["путь"] = relative,
                ["отпечаток_сейчас"] = actual,
                ["отпечаток_при_первом_чтении"] = expected,
                ["содержимое_совпало"] = same
            });
        }

        WriteJson($"{ResultRoot}/product-source-reconciliation-runtime.json", new Dictionary<string, object?>
        {
            ["когда_снято"] = "в рабочем процессе, до первого обращения к механизму",
            ["вершина_ветки_в_прогоне"] = runtimeHead,
            ["все_файлы_совпали_с_первым_чтением"] = allPinsMatch,
            ["файлы"] = pinRows,
            ["исполняется_из_продукта"] = new[]
            {
                "27.TranslationDomain/TranslationMachine.cs — обучение, снимок, загрузка, обычный потребитель",
                "27.TranslationDomain/TranslationTrainedUnits.cs — обучаемая исполнительная единица ExecutorUnit",
                "27.TranslationDomain/TranslationRoutingFlow.cs и TranslationDirectionAdapters.cs — обычный путь ответа",
                "22.AgentAlgorithms/Pipeline/InternalFirstAiSupport.cs — назначенный проверяющий ответа"
            },
            ["прочитано_но_не_исполнялось"] = new[]
            {
                "15.OrchestratorModel/QualityOrchestrator.cs — прочитан целиком и процитирован в отчёте; прогоном не исполнялся"
            },
            ["скопировано_в_опыт_строк"] = 0
        });

        if (!allPinsMatch)
        {
            // There was not a single call of the mechanism yet, so the attempt is not spent.
            Console.WriteLine("ОСТАНОВКА: продуктовый исходник изменился за время подготовки.");
            WriteJson($"{ResultRoot}/claim-released-before-any-training.json", new Dictionary<string, object?>
            {
                ["released_utc"] = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                ["reason"] = "сверка в рабочем процессе показала другое содержимое продуктового файла",
                ["calls"] = 0
            });
            return 8;
        }

        // ── Step 1. The cold observations BEFORE training (a group above the budget) ──────
        // Contract 30 requires measuring the behaviour before training; the passport gives no budget line
        // for cold observations.
        var machine = new TranslationMachine();
        var coldTrainPanel = new List<Dictionary<string, object?>>();
        foreach (var row in TrainRows)
            coldTrainPanel.Add(await AskOrdinaryConsumerAsync(
                machine, "холодные наблюдения до обучения", inBudget: false, arm: "общая", row));
        var coldExamPanel = new List<Dictionary<string, object?>>();
        foreach (var row in ExamRows)
            coldExamPanel.Add(await AskOrdinaryConsumerAsync(
                machine, "холодные наблюдения до обучения", inBudget: false, arm: "общая", row));

        // A snapshot of the empty state: it proves that the training began from zero.
        var coldState = await SaveAndFingerprintAsync(machine, $"{StatesRoot}/cold-before-training/checkpoint.json");

        // ── Step 2. Eight initial lessons through the executing unit ────────
        var tokenizer = new TranslationSemanticTokenizer();
        var executorUnitId = TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU);
        var initialExamples = new List<TranslationLearningExample>();
        foreach (var row in TrainRows)
        {
            var example = BuildExecutorLesson($"t-enru-{row.Id}", row.SourceEn, row.GoldRu, tokenizer, executorUnitId);
            initialExamples.Add(example);
            _lessonsInitial++;
            Lessons.Add(new Dictionary<string, object?>
            {
                ["порядок"] = Lessons.Count + 1,
                ["группа"] = "восемь начальных уроков",
                ["в_бюджете"] = true,
                ["плечо"] = "общая модель до разделения",
                ["опознаватель_урока"] = example.ExampleId,
                ["единица_получатель"] = example.UnitId,
                ["источник_en"] = row.SourceEn,
                ["выбранный_ответ_ru"] = row.GoldRu,
                ["структурная_подпись"] = example.SemanticSignature,
                ["происхождение"] = "строка учебного набора T-ENRU"
            });
        }

        var initialBatch = new TranslationLearningBatch(
            BatchId: "p4201-t-enru-initial",
            DomainTag: TranslationMachine.DomainTag,
            Examples: initialExamples,
            SourceIds: ["T-ENRU"]);

        var trainStopwatch = Stopwatch.StartNew();
        var trainResult = await machine.TrainStructuredBatchAsync(initialBatch);
        trainStopwatch.Stop();
        if (!trainResult.IsSuccess)
        {
            Console.WriteLine($"ОСТАНОВКА: начальное обучение отказало: {trainResult.ErrorCode} {trainResult.ErrorMessage}");
            return 11;
        }

        // ── Step 3. Eight controls on the training rows (within the budget) ───────────
        // This is an exact return of what was learned and not a generalization: the rows are the very same.
        var trainControls = new List<Dictionary<string, object?>>();
        foreach (var row in TrainRows)
            trainControls.Add(await AskOrdinaryConsumerAsync(
                machine, "контроли на обучающих строках", inBudget: true, arm: "общая", row));

        // ── Step 4. Two initial real answers to e5 and e7 (within the budget) ───────
        var initialExam = new List<Dictionary<string, object?>>();
        foreach (var row in ExamRows)
            initialExam.Add(await AskOrdinaryConsumerAsync(
                machine, "начальные ответы на экзаменационных строках", inBudget: true, arm: "общая", row));

        // The real answers of the model by rows; substituting the reference instead of them is forbidden.
        var actualAnswers = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < ExamRows.Length; i++)
            actualAnswers[ExamRows[i].Id] = (string)initialExam[i]["ответ"]!;

        // ── Step 5. The common trained snapshot and two equal arms by the real pair ───
        var sharedState = await SaveAndFingerprintAsync(machine, $"{StatesRoot}/shared-trained/checkpoint.json");

        var armALoad = await TranslationMachine.LoadCheckpointAsync($"{StatesRoot}/shared-trained/checkpoint.json");
        var armBLoad = await TranslationMachine.LoadCheckpointAsync($"{StatesRoot}/shared-trained/checkpoint.json");
        if (!armALoad.IsSuccess || !armBLoad.IsSuccess)
        {
            Console.WriteLine("ОСТАНОВКА: загрузка снимка в плечи отказала.");
            return 12;
        }

        var armAMachine = armALoad.Value!.Machine;
        var armBMachine = armBLoad.Value!.Machine;

        var armABefore = await SaveAndFingerprintAsync(armAMachine, $"{StatesRoot}/arm-a/checkpoint-before-corrections.json");
        var armBBefore = await SaveAndFingerprintAsync(armBMachine, $"{StatesRoot}/arm-b/checkpoint-before-corrections.json");

        // ── Step 6. Eight checks: 4 cases per arm by the real verifier ────
        var examiner = new AgentAlgorithms.InternalResultExaminer();
        var corrections = new Dictionary<string, List<CorrectionOrder>>(StringComparer.Ordinal)
        {
            ["A"] = [],
            ["B"] = []
        };

        foreach (var arm in new[] { "A", "B" })
        {
            foreach (var row in ExamRows)
            {
                // A spoiled reference: the same reference with the word «не» ("not") removed.
                var corruptedGold = RemoveMarker(row.GoldRu, RequiredMarker);
                var actual = actualAnswers[row.Id];

                // If the real answer matched the spoiled reference, both
                // sources are kept, but there will be only one lesson of it.
                var sameText = string.Equals(actual, corruptedGold, StringComparison.Ordinal);

                foreach (var candidate in new[]
                         {
                             new CandidateRow("настоящий ответ модели", actual, true),
                             new CandidateRow("закреплённый эталон с удалённым словом «не»", corruptedGold, false)
                         })
                {
                    // Arm A substitutes a feature of the request into the answer, a deliberate error.
                    var internalResponse = arm == "A"
                        ? RequiredMarker + " " + candidate.Text
                        : candidate.Text;

                    var examination = examiner.Examine(
                        originalRequest: row.SourceEn,
                        internalResponse: internalResponse,
                        requiredPredicates: [RequiredMarker],
                        arbiterConstraints: []);

                    _checkerCalls++;

                    if (!examination.IsSuccess)
                    {
                        Console.WriteLine($"ОСТАНОВКА: проверяющий отказал: {examination.ErrorCode}");
                        return 13;
                    }

                    var verdict = examination.Value!;
                    // A refusal of the verifier is exactly NeedsExternalAi: the answer is weak
                    // and the named feature is absent.
                    var rejected = verdict.NeedsExternalAi;

                    string? correctionLessonId = null;
                    var producedCorrection = false;

                    // A corrective lesson is born only of a rejected
                    // REAL answer; a diagnostic candidate does not teach.
                    if (candidate.IsActualModelOutput && rejected)
                    {
                        correctionLessonId = $"t-enru-correction-{row.Id}-arm{arm}";
                        corrections[arm].Add(new CorrectionOrder(correctionLessonId, row, actual, verdict.MissingPredicates));
                        producedCorrection = true;
                    }

                    CheckerCalls.Add(new Dictionary<string, object?>
                    {
                        ["порядок"] = _checkerCalls,
                        ["плечо"] = arm,
                        ["строка"] = row.Id,
                        ["вид_кандидата"] = candidate.Kind,
                        ["текст_кандидата"] = candidate.Text,
                        ["настоящий_ответ_совпал_с_испорченным_эталоном"] = sameText,
                        ["исходный_запрос_переданный_проверяющему"] = row.SourceEn,
                        ["ответ_переданный_проверяющему"] = internalResponse,
                        ["подстановка_признака_запроса_в_ответ"] = arm == "A",
                        ["требуемые_признаки"] = new[] { RequiredMarker },
                        ["ограничения_арбитра"] = Array.Empty<string>(),
                        ["уверенность"] = verdict.Confidence,
                        ["найденные_признаки"] = verdict.PresentPredicates,
                        ["отсутствующие_признаки"] = verdict.MissingPredicates,
                        ["нужна_внешняя_помощь"] = verdict.NeedsExternalAi,
                        ["названный_пробел"] = verdict.MissingCompetence,
                        ["вердикт"] = rejected ? "ЗАБРАКОВАН" : "ПРИНЯТ",
                        ["родился_исправляющий_урок"] = producedCorrection,
                        ["опознаватель_урока"] = correctionLessonId,
                        ["фактически_вызванный_член"] =
                            "AgentAlgorithms.InternalResultExaminer.Examine(String, String, String[], String[], Double) -> OperationResult<ResultExamination>"
                    });
                }
            }
        }

        // ── Step 7. The corrective lessons into the real training of every arm ───────
        var armAApplied = await ApplyCorrectionsAsync(armAMachine, "A", corrections["A"], tokenizer, executorUnitId);
        var armBApplied = await ApplyCorrectionsAsync(armBMachine, "B", corrections["B"], tokenizer, executorUnitId);
        _lessonsCorrectiveArmA = armAApplied;
        _lessonsCorrectiveArmB = armBApplied;

        // ── Step 8. Two answers after in every arm (within the budget) ──────────────
        var afterArmA = new List<Dictionary<string, object?>>();
        foreach (var row in ExamRows)
            afterArmA.Add(await AskOrdinaryConsumerAsync(
                armAMachine, "ответы после исправлений", inBudget: true, arm: "A", row));

        var afterArmB = new List<Dictionary<string, object?>>();
        foreach (var row in ExamRows)
            afterArmB.Add(await AskOrdinaryConsumerAsync(
                armBMachine, "ответы после исправлений", inBudget: true, arm: "B", row));

        // The snapshots of the arms after: the comparison of the fingerprints proves a change or its absence.
        var armAAfter = await SaveAndFingerprintAsync(armAMachine, $"{StatesRoot}/arm-a/checkpoint-after-corrections.json");
        var armBAfter = await SaveAndFingerprintAsync(armBMachine, $"{StatesRoot}/arm-b/checkpoint-after-corrections.json");

        // ── Step 9. The control of carrying the state over (a group above the budget) ──────────
        // The passport names "Export/Import" as the mechanism of equal arms. In the code itself
        // the opposite is written: the export returns only metadata, the import does not restore
        // the state. This is measured by a number and not asserted.
        var diskPairLoad = await TranslationMachine.LoadCheckpointAsync($"{StatesRoot}/shared-trained/checkpoint.json");
        if (!diskPairLoad.IsSuccess)
        {
            Console.WriteLine("ОСТАНОВКА: контрольная загрузка снимка отказала.");
            return 14;
        }

        var diskPairMachine = diskPairLoad.Value!.Machine;
        var diskPairPanel = new List<Dictionary<string, object?>>();
        foreach (var row in TrainRows)
            diskPairPanel.Add(await AskOrdinaryConsumerAsync(
                diskPairMachine, "контроль переноса: настоящая пара сохранения и загрузки",
                inBudget: false, arm: "контроль", row));

        var exportResult = await machine.ExportAsync();
        if (!exportResult.IsSuccess)
        {
            Console.WriteLine("ОСТАНОВКА: вывоз отказал.");
            return 15;
        }

        var importedMachine = new TranslationMachine();
        var importResult = await importedMachine.ImportAsync(exportResult.Value!);
        var exportImportPanel = new List<Dictionary<string, object?>>();
        foreach (var row in TrainRows)
            exportImportPanel.Add(await AskOrdinaryConsumerAsync(
                importedMachine, "контроль переноса: вывоз и ввоз", inBudget: false, arm: "контроль", row));

        var importedState = await SaveAndFingerprintAsync(
            importedMachine, $"{StatesRoot}/export-import-control/checkpoint.json");

        // ── Step 10. The protection from an empty run ──────────────────────────────────
        var expectedCold = TrainRows.Length + ExamRows.Length;                 // 10
        var expectedBudget = TrainRows.Length + ExamRows.Length + ExamRows.Length * 2; // 14
        var expectedTransfer = TrainRows.Length * 2;                           // 16
        var expectedChecks = ExamRows.Length * 2 * 2;                          // 8

        var guard = new Dictionary<string, object?>
        {
            ["холодных_обращений_ожидалось"] = expectedCold,
            ["холодных_обращений_фактически"] = _flowCallsCold,
            ["бюджетных_обращений_ожидалось"] = expectedBudget,
            ["бюджетных_обращений_фактически"] = _flowCallsBudget,
            ["обращений_контроля_переноса_ожидалось"] = expectedTransfer,
            ["обращений_контроля_переноса_фактически"] = _flowCallsTransferControl,
            ["проверок_ожидалось"] = expectedChecks,
            ["проверок_фактически"] = _checkerCalls,
            ["начальных_уроков_ожидалось"] = TrainRows.Length,
            ["начальных_уроков_фактически"] = _lessonsInitial,
            ["исправляющих_уроков_плечо_A"] = _lessonsCorrectiveArmA,
            ["исправляющих_уроков_плечо_B"] = _lessonsCorrectiveArmB,
            ["потолок_исправляющих_на_плечо"] = 2,
            ["общий_потолок_уроков"] = 12,
            ["уроков_всего"] = _lessonsInitial + _lessonsCorrectiveArmA + _lessonsCorrectiveArmB
        };

        var guardPassed =
            _flowCallsCold == expectedCold &&
            _flowCallsBudget == expectedBudget &&
            _flowCallsTransferControl == expectedTransfer &&
            _checkerCalls == expectedChecks &&
            _lessonsInitial == TrainRows.Length &&
            _lessonsCorrectiveArmA <= 2 &&
            _lessonsCorrectiveArmB <= 2 &&
            (_lessonsInitial + _lessonsCorrectiveArmA + _lessonsCorrectiveArmB) <= 12 &&
            FlowCalls.Count > 0 &&
            CheckerCalls.Count > 0;
        guard["пройдена"] = guardPassed;

        // ── Step 11. The computations for the report ─────────────────────────────────────────
        var trainControlsCorrect = trainControls.Count(r => (bool)r["точно_совпал_с_эталоном"]!);
        var coldTrainCorrect = coldTrainPanel.Count(r => (bool)r["точно_совпал_с_эталоном"]!);
        var coldExamCorrect = coldExamPanel.Count(r => (bool)r["точно_совпал_с_эталоном"]!);
        var initialExamCorrect = initialExam.Count(r => (bool)r["точно_совпал_с_эталоном"]!);
        var afterACorrect = afterArmA.Count(r => (bool)r["точно_совпал_с_эталоном"]!);
        var afterBCorrect = afterArmB.Count(r => (bool)r["точно_совпал_с_эталоном"]!);
        var diskPairCorrect = diskPairPanel.Count(r => (bool)r["точно_совпал_с_эталоном"]!);
        var exportImportCorrect = exportImportPanel.Count(r => (bool)r["точно_совпал_с_эталоном"]!);

        // The limit of a constant answer on the panel of the verifier is counted by an enumeration
        // of both possible constant verdicts over the actual reference of the panel.
        var checkerCeiling = new Dictionary<string, object?>();
        foreach (var arm in new[] { "A", "B" })
        {
            var armRows = CheckerCalls.Where(c => (string)c["плечо"]! == arm).ToList();
            // The reference of the verdict: the candidate contains the required feature -> accept.
            var goldAccept = armRows.Count(c => ContainsMarker((string)c["текст_кандидата"]!, RequiredMarker));
            var goldReject = armRows.Count - goldAccept;
            var constantCeiling = Math.Max(goldAccept, goldReject);
            var actualCorrect = armRows.Count(c =>
                ContainsMarker((string)c["текст_кандидата"]!, RequiredMarker) == ((string)c["вердикт"]! == "ПРИНЯТ"));
            var distinctVerdicts = armRows.Select(c => (string)c["вердикт"]!).Distinct(StringComparer.Ordinal).Count();
            checkerCeiling[arm] = new Dictionary<string, object?>
            {
                ["случаев"] = armRows.Count,
                ["эталон_принять"] = goldAccept,
                ["эталон_забраковать"] = goldReject,
                ["предел_постоянного_вердикта"] = constantCeiling,
                ["верных_вердиктов_фактически"] = actualCorrect,
                ["различных_вердиктов_на_панели"] = distinctVerdicts,
                ["предел_превышен"] = actualCorrect > constantCeiling
            };
        }

        // The limit of a constant answer on the translation panels: all references are different.
        var translationCeilings = new Dictionary<string, object?>
        {
            ["панель_восьми_обучающих_строк"] = new Dictionary<string, object?>
            {
                ["строк"] = TrainRows.Length,
                ["различных_эталонов"] = TrainRows.Select(r => r.GoldRu).Distinct(StringComparer.Ordinal).Count(),
                ["предел_постоянного_ответа"] = 1,
                ["холодно_верных"] = coldTrainCorrect,
                ["после_обучения_верных"] = trainControlsCorrect,
                ["предел_превышен_после_обучения"] = trainControlsCorrect > 1
            },
            ["панель_двух_экзаменационных_строк"] = new Dictionary<string, object?>
            {
                ["строк"] = ExamRows.Length,
                ["различных_эталонов"] = ExamRows.Select(r => r.GoldRu).Distinct(StringComparer.Ordinal).Count(),
                ["предел_постоянного_ответа"] = 1,
                ["холодно_верных"] = coldExamCorrect,
                ["начальных_верных"] = initialExamCorrect,
                ["после_плечо_A_верных"] = afterACorrect,
                ["после_плечо_B_верных"] = afterBCorrect,
                ["предел_превышен_плечом_A"] = afterACorrect > 1,
                ["предел_превышен_плечом_B"] = afterBCorrect > 1
            }
        };

        // A step-by-step record of the chain: the proof for every link, by arms.
        var chain = new Dictionary<string, object?>();
        foreach (var arm in new[] { "A", "B" })
        {
            var armCorrections = corrections[arm];
            var beforeState = arm == "A" ? armABefore : armBBefore;
            var afterState = arm == "A" ? armAAfter : armBAfter;
            var afterPanel = arm == "A" ? afterArmA : afterArmB;
            var rejectedActual = CheckerCalls.Count(c =>
                (string)c["плечо"]! == arm &&
                (string)c["вид_кандидата"]! == "настоящий ответ модели" &&
                (string)c["вердикт"]! == "ЗАБРАКОВАН");

            var answerChanged = new List<Dictionary<string, object?>>();
            for (var i = 0; i < ExamRows.Length; i++)
            {
                var before = (string)initialExam[i]["ответ"]!;
                var after = (string)afterPanel[i]["ответ"]!;
                answerChanged.Add(new Dictionary<string, object?>
                {
                    ["строка"] = ExamRows[i].Id,
                    ["ответ_до"] = before,
                    ["ответ_после"] = after,
                    ["ответ_изменился"] = !string.Equals(before, after, StringComparison.Ordinal),
                    ["стал_точно_эталоном"] = string.Equals(after, ExamRows[i].GoldRu, StringComparison.Ordinal)
                });
            }

            chain[arm] = new Dictionary<string, object?>
            {
                ["шаг_1_проверяющий"] = new Dictionary<string, object?>
                {
                    ["выполнен"] = true,
                    ["проверок"] = CheckerCalls.Count(c => (string)c["плечо"]! == arm),
                    ["забраковано_настоящих_ответов"] = rejectedActual,
                    ["доказательство"] = "записи проверок в checks.json с фактически вызванным членом"
                },
                ["шаг_2_опознаватель_урока"] = new Dictionary<string, object?>
                {
                    ["выполнен"] = armCorrections.Count > 0,
                    ["опознаватели"] = armCorrections.Select(c => c.LessonId).ToArray(),
                    ["доказательство"] = "поле опознаватель_урока в записи проверки и в записи урока"
                },
                ["шаг_3_настоящее_обучение"] = new Dictionary<string, object?>
                {
                    ["выполнен"] = armCorrections.Count > 0,
                    ["уроков"] = armCorrections.Count,
                    ["единица_получатель"] = executorUnitId,
                    ["доказательство"] = "TrainStructuredBatchAsync -> ExecutorUnit.TrainOnExample; опознаватель урока виден в снимке состояния"
                },
                ["шаг_4_состояние"] = new Dictionary<string, object?>
                {
                    ["отпечаток_до"] = beforeState.LearnedStateSha256,
                    ["отпечаток_после"] = afterState.LearnedStateSha256,
                    ["состояние_изменилось"] = !string.Equals(
                        beforeState.LearnedStateSha256, afterState.LearnedStateSha256, StringComparison.Ordinal),
                    ["точных_соответствий_источника_до"] = beforeState.ExactSourceEntries,
                    ["точных_соответствий_источника_после"] = afterState.ExactSourceEntries,
                    ["записей_памяти_соседей_до"] = beforeState.KnnEntries,
                    ["записей_памяти_соседей_после"] = afterState.KnnEntries,
                    ["опознаватели_уроков_в_снимке_после"] = afterState.StructuredIdentityIds
                },
                ["шаг_5_обычный_ответ"] = answerChanged,
                ["цепочка_замкнута"] = armCorrections.Count > 0 &&
                    !string.Equals(beforeState.LearnedStateSha256, afterState.LearnedStateSha256, StringComparison.Ordinal) &&
                    answerChanged.Any(a => (bool)a["ответ_изменился"]!)
            };
        }

        // ── Step 12. Writing the raw files ────────────────────────────────────────
        WriteJson($"{ResultRoot}/before.json", new Dictionary<string, object?>
        {
            ["что_это"] = "состояние и ответы ДО обучения; группа сверх бюджета",
            ["почему_сверх_бюджета"] = "договор 30 требует измерить поведение до обучения; бюджетная строка паспорта холодных наблюдений не предусматривает",
            ["снимок_пустого_состояния"] = coldState.ToJson(),
            ["холодная_панель_восьми_обучающих_строк"] = coldTrainPanel,
            ["холодная_панель_двух_экзаменационных_строк"] = coldExamPanel,
            ["верных_холодно_на_обучающих"] = coldTrainCorrect,
            ["верных_холодно_на_экзаменационных"] = coldExamCorrect
        });

        WriteJson($"{ResultRoot}/arms.json", new Dictionary<string, object?>
        {
            ["учебный_набор"] = TrainRows.Select(r => new Dictionary<string, object?>
            {
                ["строка"] = r.Id, ["источник_en"] = r.SourceEn, ["эталон_ru"] = r.GoldRu
            }).ToArray(),
            ["экзаменационные_строки"] = ExamRows.Select(r => new Dictionary<string, object?>
            {
                ["строка"] = r.Id,
                ["источник_en"] = r.SourceEn,
                ["эталон_ru"] = r.GoldRu,
                ["испорченный_эталон_без_не"] = RemoveMarker(r.GoldRu, RequiredMarker),
                ["настоящий_ответ_модели"] = actualAnswers[r.Id]
            }).ToArray(),
            ["начальное_обучение"] = new Dictionary<string, object?>
            {
                ["уроков"] = trainResult.Value!.RowsTrained,
                ["единицы_получившие_обучение"] = trainResult.Value!.PromotedUnitIds,
                ["время_мс"] = trainStopwatch.Elapsed.TotalMilliseconds,
                ["скалярная_точность_после_партии"] = trainResult.Value!.AccuracyAfter,
                ["что_эта_скалярная_точность_значит"] =
                    "MeasureUnitCoverage по трём жёстко названным единицам (semantic-tokenizer, executor-ru_en, quality-verifier); обучался executor-en_ru, поэтому доля равна нулю и качеством перевода не является"
            },
            ["уроки"] = Lessons,
            ["контроли_на_обучающих_строках"] = trainControls,
            ["начальные_ответы_на_экзаменационных_строках"] = initialExam,
            ["проверки"] = CheckerCalls,
            ["ответы_после_плечо_A"] = afterArmA,
            ["ответы_после_плечо_B"] = afterArmB,
            ["снимки_состояния"] = new Dictionary<string, object?>
            {
                ["пустое_до_обучения"] = coldState.ToJson(),
                ["общее_обученное"] = sharedState.ToJson(),
                ["плечо_A_до_исправлений"] = armABefore.ToJson(),
                ["плечо_A_после_исправлений"] = armAAfter.ToJson(),
                ["плечо_B_до_исправлений"] = armBBefore.ToJson(),
                ["плечо_B_после_исправлений"] = armBAfter.ToJson(),
                ["контроль_вывоза_и_ввоза"] = importedState.ToJson()
            },
            ["равенство_плеч_до_исправлений"] = new Dictionary<string, object?>
            {
                ["отпечаток_общего_обученного"] = sharedState.LearnedStateSha256,
                ["отпечаток_плеча_A"] = armABefore.LearnedStateSha256,
                ["отпечаток_плеча_B"] = armBBefore.LearnedStateSha256,
                ["плечи_равны_между_собой"] = string.Equals(
                    armABefore.LearnedStateSha256, armBBefore.LearnedStateSha256, StringComparison.Ordinal),
                ["плечи_равны_общему_обученному"] = string.Equals(
                    sharedState.LearnedStateSha256, armABefore.LearnedStateSha256, StringComparison.Ordinal)
            }
        });

        WriteJson($"{ResultRoot}/after.json", new Dictionary<string, object?>
        {
            ["пошаговая_цепочка_по_плечам"] = chain,
            ["панель_после_плечо_A"] = afterArmA,
            ["панель_после_плечо_B"] = afterArmB,
            ["верных_после_плечо_A"] = afterACorrect,
            ["верных_после_плечо_B"] = afterBCorrect,
            ["измерение_неизменности"] = new Dictionary<string, object?>
            {
                ["плечо_A"] = new Dictionary<string, object?>
                {
                    ["исправляющих_уроков"] = _lessonsCorrectiveArmA,
                    ["отпечаток_до"] = armABefore.LearnedStateSha256,
                    ["отпечаток_после"] = armAAfter.LearnedStateSha256,
                    ["состояние_не_изменилось"] = string.Equals(
                        armABefore.LearnedStateSha256, armAAfter.LearnedStateSha256, StringComparison.Ordinal)
                },
                ["плечо_B"] = new Dictionary<string, object?>
                {
                    ["исправляющих_уроков"] = _lessonsCorrectiveArmB,
                    ["отпечаток_до"] = armBBefore.LearnedStateSha256,
                    ["отпечаток_после"] = armBAfter.LearnedStateSha256,
                    ["состояние_не_изменилось"] = string.Equals(
                        armBBefore.LearnedStateSha256, armBAfter.LearnedStateSha256, StringComparison.Ordinal)
                }
            }
        });

        WriteJson($"{ResultRoot}/transfer-control.json", new Dictionary<string, object?>
        {
            ["что_это"] = "измерение того, переносят ли вывоз и ввоз обученное состояние; группа сверх бюджета",
            ["почему_сверх_бюджета"] = "паспорт называет механизмом равных плеч Export/Import, но в коде написано обратное; это надо было измерить, а не утверждать",
            ["прочитанное_в_коде"] = new[]
            {
                "27.TranslationDomain/TranslationMachine.cs, строки 203-224: ExportAsync возвращает только запись метаданных; поле CheckpointRef названо в самом комментарии заглушкой",
                "27.TranslationDomain/TranslationMachine.cs, строки 226-256: ImportAsync восстанавливает только два скаляра — точность и версию",
                "27.TranslationDomain/TranslationMachine.cs, строки 552 и 611: SaveCheckpointAsync и LoadCheckpointAsync — настоящая пара сохранения и загрузки"
            },
            ["вывоз"] = new Dictionary<string, object?>
            {
                ["успех"] = exportResult.IsSuccess,
                ["machine_id"] = exportResult.Value!.MachineId,
                ["версия"] = exportResult.Value!.Version,
                ["checkpoint_ref"] = exportResult.Value!.CheckpointRef,
                ["manifest_ref"] = exportResult.Value!.ManifestRef,
                ["точность_при_вывозе"] = exportResult.Value!.AccuracyAtExport,
                ["файл_по_ссылке_существует"] = File.Exists(exportResult.Value!.CheckpointRef)
            },
            ["ввоз"] = new Dictionary<string, object?>
            {
                ["успех"] = importResult.IsSuccess,
                ["вернул"] = importResult.Value
            },
            ["панель_настоящей_пары_сохранения_и_загрузки"] = diskPairPanel,
            ["панель_после_вывоза_и_ввоза"] = exportImportPanel,
            ["верных_настоящая_пара"] = diskPairCorrect,
            ["верных_вывоз_и_ввоз"] = exportImportCorrect,
            ["состояние_после_вывоза_и_ввоза"] = importedState.ToJson(),
            ["состояние_общее_обученное"] = sharedState.ToJson(),
            ["итог_числом"] =
                $"настоящая пара переносит {diskPairCorrect} из {TrainRows.Length}; вывоз с ввозом переносят {exportImportCorrect} из {TrainRows.Length}"
        });

        var totalFlowCalls = _flowCallsCold + _flowCallsBudget + _flowCallsTransferControl;
        wholeRun.Stop();

        WriteJson($"{ResultRoot}/metrics.json", new Dictionary<string, object?>
        {
            ["опыт"] = ExperimentId,
            ["подслучай"] = Subcase,
            ["профиль_проверки"] = ProfileRu,
            ["заголовок_вывода"] = BuildHeadline(chain, _lessonsCorrectiveArmA, _lessonsCorrectiveArmB),
            ["что_это_поле_не_значит"] =
                "оно не значит, что подстановка признака запроса в ответ есть поведение продуктовых методов проверки: плечо A — нарочная экспериментальная ошибка",
            ["цепочка_по_шагам"] = chain,
            ["предел_постоянного_вердикта_на_панели_проверяющего"] = checkerCeiling,
            ["предел_постоянного_ответа_на_переводческих_панелях"] = translationCeilings,
            ["контроль_переноса_состояния"] = new Dictionary<string, object?>
            {
                ["настоящая_пара_верных_из_8"] = diskPairCorrect,
                ["вывоз_и_ввоз_верных_из_8"] = exportImportCorrect,
                ["записей_памяти_соседей_в_обученном"] = sharedState.KnnEntries,
                ["записей_памяти_соседей_после_вывоза_и_ввоза"] = importedState.KnnEntries,
                ["точных_соответствий_источника_в_обученном"] = sharedState.ExactSourceEntries,
                ["точных_соответствий_источника_после_вывоза_и_ввоза"] = importedState.ExactSourceEntries
            },
            ["бюджет"] = new Dictionary<string, object?>
            {
                ["назначено_начальных_уроков"] = 8,
                ["фактически_начальных_уроков"] = _lessonsInitial,
                ["назначено_исправляющих_на_плечо"] = 2,
                ["фактически_исправляющих_плечо_A"] = _lessonsCorrectiveArmA,
                ["фактически_исправляющих_плечо_B"] = _lessonsCorrectiveArmB,
                ["общий_потолок_уроков"] = 12,
                ["фактически_уроков_всего"] = _lessonsInitial + _lessonsCorrectiveArmA + _lessonsCorrectiveArmB,
                ["назначено_обращений_к_потоку"] = 14,
                ["фактически_бюджетных_обращений"] = _flowCallsBudget,
                ["назначено_проверок"] = 8,
                ["фактически_проверок"] = _checkerCalls,
                ["сверх_бюджета_группа_1_холодные_наблюдения"] = _flowCallsCold,
                ["сверх_бюджета_группа_2_контроль_переноса"] = _flowCallsTransferControl,
                ["обращений_к_потоку_всего"] = totalFlowCalls
            },
            ["разрешённые_уровни_иерархии_обучения"] = new Dictionary<string, object?>
            {
                ["разрешённый_уровень"] = "ILearningMachine<TDomain> — TranslationDomain.TranslationMachine",
                ["вложенный_разрешённый_уровень"] = "ILogicalFlow<TranslationRoutingRequest> — TranslationRoutingFlow; ILogicalOrchestrator — InlineTranslationOrchestrator",
                ["внутренние_детали_не_являющиеся_уровнем"] =
                    "ExecutorUnit и его четыре словаря; TranslationKnnStore; SemanticTokenizerUnit; QualityVerifierUnit; InternalResultExaminer",
                ["полномочие_во_время_работы"] = "у ExecutorUnit внутри TrainedTranslationAdapter — есть; у проверяющего над обучением — только через переходник этого опыта"
            },
            ["защита_от_пустого_прогона"] = guard,
            ["ресурсы"] = new Dictionary<string, object?>
            {
                ["начальное_обучение_мс"] = trainStopwatch.Elapsed.TotalMilliseconds,
                ["рабочая_часть_прогона_мс"] = wholeRun.Elapsed.TotalMilliseconds,
                ["процессорное_время_процесса_мс"] = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds,
                ["пик_рабочего_набора_байт"] = Process.GetCurrentProcess().PeakWorkingSet64
            },
            ["сторож_снимков"] = new Dictionary<string, object?>
            {
                ["единственный_писатель"] = "этот процесс",
                ["каталог_снимков"] = StatesRoot,
                ["снимков_записано"] = Directory.Exists(StatesRoot)
                    ? Directory.GetFiles(StatesRoot, "*.json", SearchOption.AllDirectories).Length
                    : 0,
                ["в_training_artifacts_не_писали"] = true,
                ["в_продуктовые_пути_снимков_не_писали"] = true
            }
        });

        var chainClosedAnywhere = chain.Values.Any(v => (bool)((Dictionary<string, object?>)v!)["цепочка_замкнута"]!);
        var anyCorrection = (_lessonsCorrectiveArmA + _lessonsCorrectiveArmB) > 0;

        WriteJson($"{ResultRoot}/status.json", new Dictionary<string, object?>
        {
            ["опыт"] = ExperimentId,
            ["подслучай"] = Subcase,
            ["профиль_проверки"] = ProfileRu,
            ["execution_status"] = guardPassed ? "COMPLETED" : "PARTIAL",
            ["execution_status_доказательство"] = new Dictionary<string, object?>
            {
                ["все_этапы_пройдены"] = guardPassed,
                ["обращений_к_обычному_потребителю_всего"] = totalFlowCalls,
                ["проверок_настоящим_проверяющим"] = _checkerCalls,
                ["уроков_всего"] = _lessonsInitial + _lessonsCorrectiveArmA + _lessonsCorrectiveArmB,
                ["продуктовый_снимок_совпал"] = allPinsMatch,
                ["вершина_ветки_в_прогоне"] = runtimeHead
            },
            ["learning_validity"] = trainControlsCorrect > coldTrainCorrect
                ? "VALID_FOR_NAMED_UNIT"
                : "INVALID_ZERO_TO_ZERO",
            ["learning_validity_доказательство"] = new Dictionary<string, object?>
            {
                ["единица"] = $"TranslationDomain.ExecutorUnit, направление EN_RU, опознаватель {executorUnitId}",
                ["писатель"] = "TranslationDomain.TranslationMachine.TrainStructuredBatchAsync -> ExecutorUnit.TrainOnExample(TranslationLearningExample)",
                ["состояние"] = "results/attempt-0001/states/shared-trained/checkpoint.json",
                ["обычный_потребитель"] = "TranslationMachine.GetOrchestratorAsync() -> RunAsync -> TranslationRoutingFlow -> TrainedTranslationAdapter -> ExecutorUnit.Execute",
                ["сырое_до"] = $"холодно верных {coldTrainCorrect} из {TrainRows.Length} на обучающих строках и {coldExamCorrect} из {ExamRows.Length} на экзаменационных",
                ["сырое_после"] = $"после восьми уроков верных {trainControlsCorrect} из {TrainRows.Length} на обучающих строках",
                ["это_не_ноль_в_ноль"] = trainControlsCorrect > coldTrainCorrect,
                ["нейронных_обновлений"] = 0,
                ["почему_нейронных_нет"] = "обучаемое — дискретная память исполнительной единицы: точные соответствия источника, память соседей и словари; слоёв и оптимизатора у неё нет"
            },
            ["hypothesis_status"] = anyCorrection && chainClosedAnywhere
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "OPEN",
            ["hypothesis_status_доказательство"] = new Dictionary<string, object?>
            {
                ["показатель"] = "замкнутость цепочки проверяющий -> опознаватель урока -> обучение -> состояние -> обычный ответ, по плечам",
                ["плечо_A_цепочка_замкнута"] = ((Dictionary<string, object?>)chain["A"]!)["цепочка_замкнута"],
                ["плечо_B_цепочка_замкнута"] = ((Dictionary<string, object?>)chain["B"]!)["цепочка_замкнута"],
                ["исправляющих_уроков_всего"] = _lessonsCorrectiveArmA + _lessonsCorrectiveArmB,
                ["отсутствие_контраста"] = !anyCorrection,
                ["чего_показатель_не_доказывает"] =
                    "он не доказывает качества перевода на новых строках и не переносится на продуктовый маршрут проверки: подстановка признака запроса в ответ — нарочная ошибка этого опыта"
            },
            ["независимая_проверка"] = "не выполнялась",
            ["исполнитель"] = "Claude Opus 5 (claude-opus-5); запрошенное усилие рассуждения xhigh, фактическое платформой не раскрывается"
        });

        Console.WriteLine($"холодных обращений: {_flowCallsCold}; бюджетных: {_flowCallsBudget}; контроль переноса: {_flowCallsTransferControl}");
        Console.WriteLine($"проверок: {_checkerCalls}; уроков начальных: {_lessonsInitial}; исправляющих A/B: {_lessonsCorrectiveArmA}/{_lessonsCorrectiveArmB}");
        Console.WriteLine($"контроли на обучающих строках: верно {trainControlsCorrect} из {TrainRows.Length} (холодно {coldTrainCorrect})");
        Console.WriteLine($"перенос состояния: настоящая пара {diskPairCorrect} из {TrainRows.Length}; вывоз и ввоз {exportImportCorrect} из {TrainRows.Length}");
        Console.WriteLine($"цепочка замкнута хотя бы в одном плече: {chainClosedAnywhere}");

        if (!guardPassed)
        {
            Console.WriteLine("ОСТАНОВКА: защита от пустого прогона не пройдена.");
            return 9;
        }

        return 0;
    }

    // One row of the set: the identifier, the English source, the Russian reference.
    private sealed record FixtureRow(string Id, string SourceEn, string GoldRu);

    // One candidate given to the verifier.
    private sealed record CandidateRow(string Kind, string Text, bool IsActualModelOutput);

    // The work order for a corrective lesson born of a refusal of the verifier.
    private sealed record CorrectionOrder(string LessonId, FixtureRow Row, string RejectedAnswer, string[] Missing);

    // The fingerprint of the trained state: it does not depend on the time of writing.
    private sealed record StateFingerprint(
        string Path,
        string LearnedStateSha256,
        int KnnEntries,
        int ExactSourceEntries,
        int WordMapEntries,
        int PhraseMapEntries,
        int StructuredIdentities,
        string[] StructuredIdentityIds,
        long FileBytes,
        int CarriageReturnsInFile)
    {
        public Dictionary<string, object?> ToJson() => new()
        {
            ["файл"] = Path,
            ["отпечаток_обученного_состояния"] = LearnedStateSha256,
            ["записей_памяти_соседей"] = KnnEntries,
            ["точных_соответствий_источника"] = ExactSourceEntries,
            ["словарных_соответствий_слов"] = WordMapEntries,
            ["соответствий_словосочетаний"] = PhraseMapEntries,
            ["опознавателей_уроков"] = StructuredIdentities,
            ["список_опознавателей"] = StructuredIdentityIds,
            ["байт_в_файле"] = FileBytes,
            ["символов_возврата_каретки"] = CarriageReturnsInFile
        };
    }

    // A call of the ordinary consumer: exactly the path that the product uses.
    private static async Task<Dictionary<string, object?>> AskOrdinaryConsumerAsync(
        TranslationMachine machine, string group, bool inBudget, string arm, FixtureRow row)
    {
        // The orchestrator is taken from the machine itself and not assembled by the experiment by hand.
        var orchestratorResult = await machine.GetOrchestratorAsync();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException($"оркестратор недоступен: {orchestratorResult.ErrorCode}");

        var request = new LogicalOrchestratorRequest(
            RunId: $"p4201-{group}-{arm}-{row.Id}-{FlowCalls.Count + 1}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: row.SourceEn,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = "general"
            });

        var stopwatch = Stopwatch.StartNew();
        var result = await orchestratorResult.Value!.RunAsync(request);
        stopwatch.Stop();

        var answer = result.IsSuccess ? result.Value!.FinalHumanResult : $"ОТКАЗ:{result.ErrorCode}";
        var verdict = result.IsSuccess ? result.Value!.OverallVerdict : "FAILED";
        var adapterId = result.IsSuccess && result.Value!.FlowResult.Metrics.TryGetValue("adapter_id", out var a) ? a : "";
        var confidence = result.IsSuccess && result.Value!.FlowResult.Metrics.TryGetValue("confidence", out var c) ? c : "";

        // The counters are kept by groups so that the budget and what is above it do not mix.
        if (!inBudget && group.StartsWith("холодные", StringComparison.Ordinal)) _flowCallsCold++;
        else if (!inBudget) _flowCallsTransferControl++;
        else _flowCallsBudget++;

        var record = new Dictionary<string, object?>
        {
            ["порядок"] = FlowCalls.Count + 1,
            ["группа"] = group,
            ["в_бюджете"] = inBudget,
            ["плечо"] = arm,
            ["строка"] = row.Id,
            ["источник_en"] = row.SourceEn,
            ["эталон_ru"] = row.GoldRu,
            ["ответ"] = answer,
            ["общий_вердикт_потока"] = verdict,
            ["переходник"] = adapterId,
            ["уверенность"] = confidence,
            ["точно_совпал_с_эталоном"] = string.Equals(answer, row.GoldRu, StringComparison.Ordinal),
            ["содержит_признак_не"] = ContainsMarker(answer, "не"),
            ["эталон_передан_механизму"] = false,
            ["время_мс"] = stopwatch.Elapsed.TotalMilliseconds,
            ["фактически_вызванный_член"] =
                "TranslationDomain.TranslationMachine.GetOrchestratorAsync() -> ILogicalOrchestrator.RunAsync(LogicalOrchestratorRequest) -> LogicalOrchestratorResult"
        };

        FlowCalls.Add(record);
        return record;
    }

    // One lesson of the executing unit: exactly what ExecutorUnit.TrainOnExample can do.
    private static TranslationLearningExample BuildExecutorLesson(
        string lessonId, string sourceEn, string goldRu, TranslationSemanticTokenizer tokenizer, string unitId)
    {
        // The structural signature is taken from the product semantic parser.
        var sequence = tokenizer.Tokenize(sourceEn, "en");

        var input = new ExecutorInput(sourceEn, "en", "general");
        // The set T-ENRU has no word and phrase correspondences, and they must not be invented.
        var chosen = new ExecutorOutput(goldRu, 0.93, null, null);
        // The rejected side: an untranslated source. ExecutorUnit.TrainOnExample
        // does not read it at all (lines 404-456), so it does not affect the measurement.
        var rejected = new ExecutorOutput(sourceEn, 0.31, null, null);

        return new TranslationLearningExample(
            ExampleId: lessonId,
            UnitId: unitId,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(input, ExampleJson),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, ExampleJson),
            RejectedOutputJson: JsonSerializer.Serialize(rejected, ExampleJson),
            RejectedType: "t_enru_untranslated_source",
            SemanticSignature: sequence.Signature,
            SourceId: "T-ENRU",
            HeldOut: false);
    }

    // The adapter of a refusal into real training: one refusal -> one corrective lesson.
    private static async Task<int> ApplyCorrectionsAsync(
        TranslationMachine armMachine,
        string arm,
        IReadOnlyList<CorrectionOrder> orders,
        TranslationSemanticTokenizer tokenizer,
        string unitId)
    {
        if (orders.Count == 0) return 0;

        var examples = new List<TranslationLearningExample>();
        foreach (var order in orders)
        {
            // The correction is trained by the same pinned reference and not by the candidate.
            var example = BuildExecutorLesson(order.LessonId, order.Row.SourceEn, order.Row.GoldRu, tokenizer, unitId);
            examples.Add(example);
            Lessons.Add(new Dictionary<string, object?>
            {
                ["порядок"] = Lessons.Count + 1,
                ["группа"] = "исправляющие уроки",
                ["в_бюджете"] = true,
                ["плечо"] = arm,
                ["опознаватель_урока"] = order.LessonId,
                ["единица_получатель"] = unitId,
                ["источник_en"] = order.Row.SourceEn,
                ["выбранный_ответ_ru"] = order.Row.GoldRu,
                ["структурная_подпись"] = example.SemanticSignature,
                ["происхождение"] = "отказ настоящего проверяющего на настоящем ответе модели",
                ["забракованный_ответ"] = order.RejectedAnswer,
                ["отсутствовавшие_признаки"] = order.Missing
            });
        }

        var batch = new TranslationLearningBatch(
            BatchId: $"p4201-corrections-arm{arm}",
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: ["T-ENRU"]);

        var result = await armMachine.TrainStructuredBatchAsync(batch);
        if (!result.IsSuccess)
            throw new InvalidOperationException($"исправляющее обучение отказало: {result.ErrorCode}");

        return examples.Count;
    }

    // A snapshot of the state and its fingerprint that does not depend on the time of writing.
    private static async Task<StateFingerprint> SaveAndFingerprintAsync(TranslationMachine machine, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var saveResult = await machine.SaveCheckpointAsync(path);
        if (!saveResult.IsSuccess)
            throw new InvalidOperationException($"запись снимка отказала: {saveResult.ErrorCode} {saveResult.ErrorMessage}");

        // The product writes the snapshot; here it is brought to LF without changing
        // a single JSON value so that carriage returns do not get into the repository.
        var raw = File.ReadAllText(path, Encoding.UTF8);
        var normalized = raw.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!normalized.EndsWith("\n", StringComparison.Ordinal)) normalized += "\n";
        File.WriteAllText(path, normalized, new UTF8Encoding(false));

        var bytes = File.ReadAllBytes(path);
        var carriageReturns = bytes.Count(b => b == 13);

        var checkpointResult = machine.ExportCheckpoint();
        if (!checkpointResult.IsSuccess)
            throw new InvalidOperationException($"сборка снимка отказала: {checkpointResult.ErrorCode}");

        var checkpoint = checkpointResult.Value!;
        var executorEnRu = checkpoint.Executors.FirstOrDefault(e => e.Direction == TranslationDirection.EN_RU);

        // Only the trained state enters the fingerprint: the time of writing, the time counters
        // and the histories of batches are excluded from it deliberately.
        var canonical = new Dictionary<string, object?>
        {
            ["knn"] = checkpoint.KnnStore.Entries
                .Select(e => $"{e.Signature}\u0001{e.Source}\u0001{e.Target}")
                .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            ["tokenizer_pattern"] = checkpoint.SemanticTokenizer.PatternCorrections
                .Select(p => $"{p.Signature}\u0001{p.Pattern}")
                .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            ["tokenizer_signature"] = checkpoint.SemanticTokenizer.SignatureCorrections
                .Select(p => $"{p.NormalizedRawText}\u0001{p.Pattern}\u0001{p.TokenizerSignature}")
                .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            ["executors"] = checkpoint.Executors
                .OrderBy(e => e.Direction.ToString(), StringComparer.Ordinal)
                .Select(e => new Dictionary<string, object?>
                {
                    ["direction"] = e.Direction.ToString(),
                    ["word"] = e.WordMap.Select(w => $"{w.Lemma}\u0001{w.Concept}\u0001{w.Target}")
                        .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
                    ["surface"] = e.SurfaceWordMap.Select(w => $"{w.Key}\u0001{w.Value}")
                        .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
                    ["phrase"] = e.PhraseMap.Select(w => $"{w.Key}\u0001{w.Value}")
                        .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
                    ["exact"] = e.ExactSourceMap.Select(w => $"{w.Key}\u0001{w.Value}")
                        .OrderBy(s => s, StringComparer.Ordinal).ToArray()
                }).ToArray(),
            ["verifier_concept"] = checkpoint.QualityVerifier.ConceptRules
                .Select(r => $"{r.SourceConcept}\u0001{r.ContextConcept}\u0001{r.Required}")
                .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            ["verifier_signature"] = checkpoint.QualityVerifier.RequiredTermsBySignature
                .Select(r => $"{r.Key}\u0001{string.Join("\u0002", r.Values)}")
                .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            ["verifier_marker"] = checkpoint.QualityVerifier.RequiredTermsBySourceMarker
                .Select(r => $"{r.Key}\u0001{string.Join("\u0002", r.Values)}")
                .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            ["identities"] = (checkpoint.StructuredTrainingIdentities ?? [])
                .Select(i => $"{i.ExampleId}\u0001{i.UnitId}\u0001{i.SourceId}")
                .OrderBy(s => s, StringComparer.Ordinal).ToArray()
        };

        var canonicalText = JsonSerializer.Serialize(canonical, CanonicalJson);
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalText))).ToLowerInvariant();

        return new StateFingerprint(
            Path: path.Replace(ResultRoot + "/", "", StringComparison.Ordinal),
            LearnedStateSha256: fingerprint,
            KnnEntries: checkpoint.KnnStore.Entries.Count,
            ExactSourceEntries: executorEnRu?.ExactSourceMap.Count ?? 0,
            WordMapEntries: executorEnRu?.WordMap.Count ?? 0,
            PhraseMapEntries: executorEnRu?.PhraseMap.Count ?? 0,
            StructuredIdentities: checkpoint.StructuredTrainingIdentities?.Count ?? 0,
            StructuredIdentityIds: (checkpoint.StructuredTrainingIdentities ?? [])
                .Select(i => i.ExampleId).OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            FileBytes: bytes.LongLength,
            CarriageReturnsInFile: carriageReturns);
    }

    // The removal of a separate feature word from the reference; this is the spoiled candidate.
    private static string RemoveMarker(string text, string marker)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var kept = words.Where(w => !string.Equals(w, marker, StringComparison.OrdinalIgnoreCase));
        return string.Join(" ", kept);
    }

    // The check of the presence of the feature in exactly the way in which the verifier looks for it.
    private static bool ContainsMarker(string text, string marker)
        => (text ?? string.Empty).ToLowerInvariant().Contains(marker.ToLowerInvariant(), StringComparison.Ordinal);

    // The title of the output is written so that it does not mislead by itself.
    private static string BuildHeadline(Dictionary<string, object?> chain, int correctionsA, int correctionsB)
    {
        var closedA = (bool)((Dictionary<string, object?>)chain["A"]!)["цепочка_замкнута"]!;
        var closedB = (bool)((Dictionary<string, object?>)chain["B"]!)["цепочка_замкнута"]!;
        return
            $"плечо A: исправляющих уроков {correctionsA}, цепочка замкнута — {closedA}; " +
            $"плечо B: исправляющих уроков {correctionsB}, цепочка замкнута — {closedB}";
    }

    // The fingerprint of a file by its content; it is used to compare the product snapshot.
    private static string Sha256OfFile(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    // The tip of the branch is read directly from git, without intermediaries.
    private static string ReadGitHead()
    {
        var info = new ProcessStartInfo("git", $"-C \"{Repository}\" rev-parse HEAD")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        using var process = Process.Start(info);
        if (process is null) return "НЕИЗВЕСТНО";
        var output = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        return string.IsNullOrWhiteSpace(output) ? "НЕИЗВЕСТНО" : output;
    }

    // A single writing of text: UTF-8 without a byte order mark and only LF.
    private static void WriteTextLf(string path, string text)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!normalized.EndsWith("\n", StringComparison.Ordinal)) normalized += "\n";
        File.WriteAllText(path, normalized, new UTF8Encoding(false));
    }

    // Writing a raw file of the result in JSON with a readable indentation.
    private static void WriteJson(string path, object value)
        => WriteTextLf(path, JsonSerializer.Serialize(value, RawJson));
}
