// The repeated analysis of the five results of experiment one hundred and seven by the ALREADY SAVED
// materials of the attempt.
//
// WHAT THIS DOES IN SIMPLE WORDS. It takes the ready files of the past attempt, assembles
// typed receipts of the three mandatory controls from them and runs each of them
// through the unchanged evaluator TWICE: on honest data and on a corrupted copy.
// Alongside, it shows the technical outcome of each side by ONE decision rule,
// the same one by which the live run returns the exit code.
//
// There is no training here at all: not a single access to the trainable memory, not a single
// new lesson, not a single paid call. The cost of the run is only
// the reading of files.
//
// The original attempt is not changed. The result is written into a separate directory and
// refers to the fingerprints of the files read from the original attempt. The historical numbers
// of the past run are not rewritten: the expenditure of 51 with 50 assigned is shown as
// it was.
//
// Why the budget is moved into a separate section. In the pairs "honest / corrupted"
// what is checked is the influence of PRECISELY the mandatory control, so the budget there is held
// within the assigned one: otherwise each side would fail by the budget and the influence
// of the control would not be visible. The saved run's own budget outcome
// is shown in its own section and equals an overrun.

namespace P10701;

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

internal static class OutcomeReplay
{
    // The rules of writing the final file: a readable indent and Russian letters as they are.
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The main entry of the repeated analysis. savedDir is the directory of the saved attempt,
    // outDir is where to put the receipt of the repeated analysis.
    internal static int Run(string savedDir, string outDir)
    {
        // The result directory is created before the write.
        Directory.CreateDirectory(outDir);

        // The five files of the saved attempt that are needed for the receipts.
        var candidatesPath = Path.Combine(savedDir, "raw", "candidates-width3.json");
        var permutationPath = Path.Combine(savedDir, "raw", "permutation-control.json");
        var controlledPath = Path.Combine(savedDir, "raw", "controlled-reader.json");
        var metricsPath = Path.Combine(savedDir, "metrics.json");
        var exitPath = Path.Combine(savedDir, "exit.json");

        // The absence of any file is an honest refusal with the exact path and not a zero.
        foreach (var path in new[] { candidatesPath, permutationPath, controlledPath, metricsPath, exitPath })
        {
            if (!File.Exists(path))
            {
                Console.Error.WriteLine("ОТКАЗ: не найден файл сохранённой попытки " + path);
                return 2;
            }
        }

        // The text of each file is read once: the fingerprint is computed by it too.
        var candidatesText = File.ReadAllText(candidatesPath);
        var permutationText = File.ReadAllText(permutationPath);
        var controlledText = File.ReadAllText(controlledPath);
        var metricsText = File.ReadAllText(metricsPath);
        var exitText = File.ReadAllText(exitPath);

        // Parsing the files read into a tree of values.
        using var candidates = JsonDocument.Parse(candidatesText);
        using var permutation = JsonDocument.Parse(permutationText);
        using var controlled = JsonDocument.Parse(controlledText);
        using var metrics = JsonDocument.Parse(metricsText);
        using var exitDoc = JsonDocument.Parse(exitText);

        // The independent sources of truth for the expectations.
        var corpus = Program.LessonCorpus();
        var recordToLesson = Program.MeasuredRecordToLesson();

        // The mapping "record -> route and steps" is assembled from the saved sets
        // THEMSELVES and not from the corpus: in this way the control reads the observation and not the reference.
        var observedRecords = BuildObservedRecords(candidates.RootElement);

        // ---------- The honest receipts of the three mandatory controls ----------

        // Control 1: the actually obtained sets of all the panel rows.
        var permutationRows = new List<PermutationRow>();
        foreach (var pool in candidates.RootElement.GetProperty("наборы").EnumerateArray())
        {
            // One set of a panel row: the place, the record, the lesson, the route, the steps, the similarity.
            var list = new List<Candidate>();
            foreach (var candidate in pool.GetProperty("кандидаты").EnumerateArray())
            {
                list.Add(new Candidate(
                    candidate.GetProperty("место").GetInt32(),
                    candidate.GetProperty("запись").GetString(),
                    candidate.GetProperty("логический_урок").GetString(),
                    candidate.GetProperty("маршрут").GetString(),
                    candidate.GetProperty("шаги").EnumerateArray().Select(step => step.GetString()).ToArray(),
                    candidate.GetProperty("похожесть").GetDouble()));
            }

            permutationRows.Add(new PermutationRow(
                pool.GetProperty("вход_ид").GetString(),
                pool.GetProperty("панель").GetString(),
                list.ToArray()));
        }

        // The declared number of permutations is summed over the rows of the saved
        // receipt of the permutation control.
        var declaredPermutations = permutation.RootElement.GetProperty("строки")
            .EnumerateArray()
            .Sum(row => row.GetProperty("перестановок_проверено").GetInt32());

        var permutationReceipt = new PermutationReceipt(
            permutationRows.ToArray(),
            declaredPermutations,
            permutation.RootElement.GetProperty("нашлись_группы_равной_похожести_в_настоящих_наборах").GetBoolean(),
            permutation.RootElement.GetProperty("победитель_не_изменился_нигде").GetBoolean());

        // The expectation of the permutation control: here there IS a past number of permutations,
        // so it is fixed and compared.
        var permutationExpectation = new PermutationExpectation(
            permutationRows.Count,
            declaredPermutations,
            corpus,
            recordToLesson);

        // Control 2: two controlled calls of the reader.
        var firstCall = controlled.RootElement.GetProperty("вызов_1");
        var secondCall = controlled.RootElement.GetProperty("вызов_2_перестановка");
        var declaredSimilarity = firstCall.GetProperty("объявленная_похожесть").GetDouble();
        var firstIds = firstCall.GetProperty("порядок").EnumerateArray().Select(id => id.GetString()).ToArray();
        var secondIds = secondCall.GetProperty("порядок").EnumerateArray().Select(id => id.GetString()).ToArray();

        var controlledReceipt = new ControlledReaderReceipt(
            BuildPool(firstIds, declaredSimilarity, observedRecords, recordToLesson),
            BuildPool(secondIds, declaredSimilarity, observedRecords, recordToLesson),
            firstCall.GetProperty("маршрут").GetString(),
            firstCall.GetProperty("шаги").EnumerateArray().Select(step => step.GetString()).ToArray(),
            firstCall.GetProperty("шаги_взяты_у_записи").GetString(),
            secondCall.GetProperty("маршрут").GetString(),
            secondCall.GetProperty("шаги").EnumerateArray().Select(step => step.GetString()).ToArray(),
            secondCall.GetProperty("шаги_взяты_у_записи").GetString(),
            secondCall.GetProperty("победитель_не_изменился").GetBoolean());

        var controlledExpectation = new ControlledReaderExpectation(
            firstIds,
            "review-first",
            corpus,
            recordToLesson);

        // Control 3: the recount of the duplicates of one lesson.
        var duplicateBlock = controlled.RootElement.GetProperty("пересчёт_дубликатов_без_нового_чтения");
        var duplicatePool = new List<Candidate>();
        var rank = 0;
        foreach (var entry in duplicateBlock.GetProperty("набор").EnumerateArray())
        {
            // The record, its lesson and the declared similarity are taken from the saved
            // receipt; the steps from the observed records of the same run.
            var recordId = entry.GetProperty("запись").GetString();
            duplicatePool.Add(new Candidate(
                rank++,
                recordId,
                entry.GetProperty("урок").GetString(),
                entry.GetProperty("маршрут").GetString(),
                observedRecords[recordId].Steps,
                entry.GetProperty("похожесть").GetDouble()));
        }

        var duplicateReceipt = new DuplicateDedupReceipt(
            duplicatePool.ToArray(),
            duplicateBlock.GetProperty("различных_логических_уроков").GetInt32(),
            duplicateBlock.GetProperty("маршрут").GetString(),
            // The saved receipt did not store the steps of the winner of this control:
            // the field stays empty, and the evaluator directly says that the comparison is skipped.
            null,
            duplicateBlock.GetProperty("решено_правилом").GetString());

        var duplicateExpectation = new DuplicateDedupExpectation(
            2,
            "build-first",
            corpus,
            recordToLesson);

        // ---------- The numbers of the saved run, as they were ----------
        var accuracy = metrics.RootElement.GetProperty("точность");
        var savedDeltaControl = accuracy.GetProperty("разница_B_минус_A_контрольные").GetInt32();
        var savedDeltaExam = accuracy.GetProperty("разница_B_минус_A_экзамен").GetInt32();
        var savedArmAProof = metrics.RootElement.GetProperty("равенство_плеча_A_продуктовому_пути").GetString();
        var savedArmAIsProductPath = savedArmAProof.StartsWith("доказано", StringComparison.Ordinal);
        var savedBudgetSpent = exitDoc.RootElement.GetProperty("итого_назначенных_вызовов").GetInt32();
        var savedBudgetAssigned = exitDoc.RootElement.GetProperty("назначено_бюджетом").GetInt32();
        var savedExitCode = exitDoc.RootElement.GetProperty("код_выхода").GetInt32();
        var savedExitReason = exitDoc.RootElement.GetProperty("причина").GetString();

        // The honest verdicts of all three controls by the saved data.
        var honestPermutation = PureControlEvaluators.EvaluatePermutationStability(permutationReceipt, permutationExpectation);
        var honestControlled = PureControlEvaluators.EvaluateControlledReader(controlledReceipt, controlledExpectation);
        var honestDuplicate = PureControlEvaluators.EvaluateDuplicateDedup(duplicateReceipt, duplicateExpectation);

        // The basis of the inputs of the decision. The budget here is held within the assigned one,
        // because the pairs check the influence of PRECISELY the control. The saved run's own
        // budget outcome is computed separately below.
        OutcomeInputs BaseInputs(OutcomeVerdict perm, OutcomeVerdict ctrl, OutcomeVerdict dup, int budgetSpent, int refused) =>
            new(
                ProcessReachedCompletion: true,
                ArmAIsProductPath: savedArmAIsProductPath,
                PermutationControl: perm,
                ControlledReaderControl: ctrl,
                DuplicateDedupControl: dup,
                BudgetSpent: budgetSpent,
                BudgetAssigned: savedBudgetAssigned,
                RefusedPaidCalls: refused,
                ArmBMinusArmAControl: savedDeltaControl,
                ArmBMinusArmAExam: savedDeltaExam,
                StateReadMode: OutcomeStatus.SameLiveObjectRead,
                TransferStatus: OutcomeStatus.TransferArmAOnly);

        // ---------- The pairs "honest / corrupted" for each control ----------
        var pairs = new List<Dictionary<string, object>>
        {
            // The permutation control: the corruption reverses the steps of ONE record
            // inside a block of equal similarity of a real set.
            MandatoryControlHarness.RunPair(
                "обязательный контроль 1: устойчивость к порядку равных кандидатов",
                "ответ не имеет права меняться от порядка кандидатов с равной похожестью ни в одной строке панели",
                "ReverseStepsInsideOneEqualBlock",
                "в первой строке панели, где есть кандидаты с равной похожестью, у ВТОРОЙ записи этого блока перевёрнуты шаги; записи, похожести и состав набора те же",
                permutationReceipt,
                permutationExpectation,
                ControlMaterialMutators.ReverseStepsInsideOneEqualBlock,
                PureControlEvaluators.EvaluatePermutationStability,
                verdict => OutcomeAssembly.Decide(BaseInputs(verdict, honestControlled, honestDuplicate, savedBudgetAssigned, 0)),
                receipt => DescribePermutation(receipt)),

            // The controlled calls of the reader: the corruption reverses the steps of ONE record
            // of the controlled set, and the answer begins to depend on the order.
            MandatoryControlHarness.RunPair(
                "обязательный контроль 2: управляемые вызовы читателя на равных кандидатах",
                "два порядка одних и тех же записей с одной объявленной похожестью обязаны дать один маршрут и одни шаги",
                "ReverseStepsOfOneEqualCandidate",
                "у записи, которая стоит второй в первом порядке, перевёрнуты шаги; состав записей и объявленная похожесть не менялись",
                controlledReceipt,
                controlledExpectation,
                ControlMaterialMutators.ReverseStepsOfOneEqualCandidate,
                PureControlEvaluators.EvaluateControlledReader,
                verdict => OutcomeAssembly.Decide(BaseInputs(honestPermutation, verdict, honestDuplicate, savedBudgetAssigned, 0)),
                receipt => DescribeControlled(receipt)),

            // The duplicates of one lesson: the corruption declares a technical duplicate another
            // logical lesson, and the votes of the duplicate stop being joined.
            MandatoryControlHarness.RunPair(
                "обязательный контроль 3: дубликаты одного урока не голосуют дважды",
                "технические дубликаты одного логического урока обязаны голосовать один раз",
                "SplitDuplicateLessonIdentity",
                "второй технической записи урока u1 объявлена ДРУГАЯ личность урока; состав записей, маршруты и похожести не менялись",
                duplicateReceipt,
                duplicateExpectation,
                ControlMaterialMutators.SplitDuplicateLessonIdentity,
                PureControlEvaluators.EvaluateDuplicateDedup,
                verdict => OutcomeAssembly.Decide(BaseInputs(honestPermutation, honestControlled, verdict, savedBudgetAssigned, 0)),
                receipt => DescribeDuplicate(receipt)),

            // The duplicates of one lesson, the second corruption, of another kind. The identities of the lessons,
            // the routes and the steps stay honest, only the similarity of the record
            // of the single lesson changes. Therefore the comparison with the corpus passes, and
            // the refusal must come precisely from the rule about duplicates.
            MandatoryControlHarness.RunPair(
                "обязательный контроль 3-б: дубликаты одного урока, порча похожести",
                "правильный учёт дубликатов обязан дать заранее назначенный маршрут, а не маршрут удвоенного голоса",
                "LowerSimilarityOfSingleLesson",
                "похожесть записи одиночного урока u5 опущена ниже похожести двух дубликатов урока u1; личности уроков, маршруты и шаги честные",
                duplicateReceipt,
                duplicateExpectation,
                ControlMaterialMutators.LowerSimilarityOfSingleLesson,
                PureControlEvaluators.EvaluateDuplicateDedup,
                verdict => OutcomeAssembly.Decide(BaseInputs(honestPermutation, honestControlled, verdict, savedBudgetAssigned, 0)),
                receipt => DescribeDuplicate(receipt))
        };

        // ---------- Red checks of the harness itself ----------
        // A negative control makes sense only if it is ABLE not to fire.
        var redChecks = new List<Dictionary<string, object>>();

        // Red check 1: the empty corruption for each of the three controls.
        redChecks.Add(RedCheckNoChange(
            "перестановка равных кандидатов",
            MandatoryControlHarness.RunPair(
                "КРАСНАЯ-ПРОВЕРКА", "порча, которая ничего не меняет, не даёт различающей силы",
                "NoChange", "материал не изменён вообще",
                permutationReceipt, permutationExpectation,
                ControlMaterialMutators.NoChange,
                PureControlEvaluators.EvaluatePermutationStability,
                verdict => OutcomeAssembly.Decide(BaseInputs(verdict, honestControlled, honestDuplicate, savedBudgetAssigned, 0)),
                receipt => DescribePermutation(receipt))));

        redChecks.Add(RedCheckNoChange(
            "управляемые вызовы читателя",
            MandatoryControlHarness.RunPair(
                "КРАСНАЯ-ПРОВЕРКА", "порча, которая ничего не меняет, не даёт различающей силы",
                "NoChange", "материал не изменён вообще",
                controlledReceipt, controlledExpectation,
                ControlMaterialMutators.NoChange,
                PureControlEvaluators.EvaluateControlledReader,
                verdict => OutcomeAssembly.Decide(BaseInputs(honestPermutation, verdict, honestDuplicate, savedBudgetAssigned, 0)),
                receipt => DescribeControlled(receipt))));

        redChecks.Add(RedCheckNoChange(
            "дубликаты одного урока",
            MandatoryControlHarness.RunPair(
                "КРАСНАЯ-ПРОВЕРКА", "порча, которая ничего не меняет, не даёт различающей силы",
                "NoChange", "материал не изменён вообще",
                duplicateReceipt, duplicateExpectation,
                ControlMaterialMutators.NoChange,
                PureControlEvaluators.EvaluateDuplicateDedup,
                verdict => OutcomeAssembly.Decide(BaseInputs(honestPermutation, honestControlled, verdict, savedBudgetAssigned, 0)),
                receipt => DescribeDuplicate(receipt))));

        // Red check 2: the FORMER completion rule. It exited with zero
        // unconditionally, so it must admit ALL three corrupted receipts.
        // This is exactly the proof that it is the new rule that catches the defect.
        var corruptedPermutation = ControlMaterialMutators.ReverseStepsInsideOneEqualBlock(permutationReceipt);
        var corruptedControlled = ControlMaterialMutators.ReverseStepsOfOneEqualCandidate(controlledReceipt);
        var corruptedDuplicate = ControlMaterialMutators.SplitDuplicateLessonIdentity(duplicateReceipt);
        var newRuleOnCorrupted = OutcomeAssembly.Decide(BaseInputs(
            PureControlEvaluators.EvaluatePermutationStability(corruptedPermutation, permutationExpectation),
            PureControlEvaluators.EvaluateControlledReader(corruptedControlled, controlledExpectation),
            PureControlEvaluators.EvaluateDuplicateDedup(corruptedDuplicate, duplicateExpectation),
            savedBudgetAssigned, 0));

        redChecks.Add(new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["красная_проверка"] = "R2-прежнее-правило-завершения",
            ["смысл"] = "прежняя ветка завершения выходила кодом 0 безусловно, не читая ни одного из трёх обязательных контролей, поэтому все три испорченные квитанции она допускала",
            ["прежнее_правило_код_выхода_на_испорченных"] = 0,
            ["прежнее_правило_допустило_испорченные"] = true,
            ["новое_правило_код_выхода_на_испорченных"] = newRuleOnCorrupted.ExitCode,
            ["новое_правило_валидность_измерения"] = newRuleOnCorrupted.MeasurementStatus,
            ["новое_правило_приёмка"] = newRuleOnCorrupted.Acceptance,
            ["новое_правило_причины"] = newRuleOnCorrupted.MeasurementFailureReasons,
            ["красная_проверка_прошла"] = newRuleOnCorrupted.ExitCode != OutcomeAssembly.ExitCompleted
                                         && newRuleOnCorrupted.Acceptance != OutcomeStatus.AcceptancePass
        });

        // ---------- A valid "arm B is not better than arm A" ----------
        // A valid measurement with a zero difference must be a technical
        // success and a scientific zero AT THE SAME TIME.
        var validZero = OutcomeAssembly.Decide(BaseInputs(honestPermutation, honestControlled, honestDuplicate, savedBudgetAssigned, 0));

        // ---------- The saved run's own budget outcome ----------
        // The historical numbers are not rewritten: the expenditure is shown as it was.
        var savedBudgetOutcome = OutcomeAssembly.Decide(BaseInputs(
            honestPermutation, honestControlled, honestDuplicate, savedBudgetSpent, 0));

        // How many pairs turned out really discriminating.
        var discriminating = pairs.Count(pair => (bool)pair["чувствительна_к_порче"]);
        var harnessErrors = pairs.Count(pair => pair["ошибка_оснастки"] is not null);
        var redOk = redChecks.All(check => (bool)check["красная_проверка_прошла"]);

        // The final receipt of the repeated analysis.
        var payload = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["зачем"] = "исправление S02: пять результатов опыта разведены, и три обязательных контроля реально управляют техническим исходом",
            ["что_исправлено"] = "прежняя ветка завершения вычисляла устойчивость к перестановке, управляемые вызовы читателя и контроль дубликатов, записывала их и выходила кодом 0 безусловно; теперь каждый контроль проверяет отдельный неизменный оценщик, а код выхода назначает одна чистая функция решения",
            ["источник_данных"] = savedDir.Replace('\\', '/'),
            ["обучений_здесь"] = 0,
            ["обращений_к_обучаемой_памяти_здесь"] = 0,
            ["оплачиваемых_вызовов_здесь"] = 0,
            ["отпечатки_прочитанных_файлов_исходной_попытки"] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["raw/candidates-width3.json"] = MandatoryControlHarness.Sha256Hex(candidatesText),
                ["raw/permutation-control.json"] = MandatoryControlHarness.Sha256Hex(permutationText),
                ["raw/controlled-reader.json"] = MandatoryControlHarness.Sha256Hex(controlledText),
                ["metrics.json"] = MandatoryControlHarness.Sha256Hex(metricsText),
                ["exit.json"] = MandatoryControlHarness.Sha256Hex(exitText)
            },
            ["договор_оценщика"] = PureControlEvaluators.ContractId,
            ["договор_решения_об_итоге"] = OutcomeAssembly.ContractId,
            ["отпечаток_неизменного_оценщика"] = MandatoryControlHarness.EvaluatorFingerprint(),
            ["честные_вердикты_сохранённого_прогона"] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["перестановка_равных_кандидатов"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["допущено"] = honestPermutation.Admitted,
                    ["причина"] = honestPermutation.Reason
                },
                ["управляемые_вызовы_читателя"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["допущено"] = honestControlled.Admitted,
                    ["причина"] = honestControlled.Reason
                },
                ["дубликаты_одного_урока"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["допущено"] = honestDuplicate.Admitted,
                    ["причина"] = honestDuplicate.Reason
                },
                ["перестановок_в_сохранённой_квитанции"] = declaredPermutations,
                ["победитель_набора_с_дубликатами"] = duplicateReceipt.DeclaredRoute
            },
            ["валидное_B_не_лучше_A"] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["смысл"] = "действительное измерение с нулевой разницей — это успешное техническое исполнение И научный ноль одновременно, а не отказ",
                ["разница_контрольные"] = savedDeltaControl,
                ["разница_экзамен"] = savedDeltaExam,
                ["завершение_процесса"] = validZero.ProcessStatus,
                ["валидность_измерения"] = validZero.MeasurementStatus,
                ["научный_результат"] = validZero.HypothesisResult,
                ["объяснение_научного_результата"] = validZero.HypothesisExplanation,
                ["код_выхода"] = validZero.ExitCode,
                ["приёмка"] = validZero.Acceptance,
                ["технический_успех_при_научном_нуле"] = validZero.ExitCode == OutcomeAssembly.ExitCompleted
                                                         && validZero.HypothesisResult == OutcomeStatus.NoObservedGain
            },
            ["бюджетный_итог_сохранённого_прогона"] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["смысл"] = "соблюдение бюджета — СВОЙ результат опыта: при действительном измерении и научном нуле расход всё равно не принят",
                ["израсходовано_назначенных_вызовов"] = savedBudgetSpent,
                ["назначено_бюджетом"] = savedBudgetAssigned,
                ["исторические_числа_не_переписаны"] = true,
                ["состояние_бюджета"] = savedBudgetOutcome.BudgetStatus,
                ["объяснение_бюджета"] = savedBudgetOutcome.BudgetExplanation,
                ["валидность_измерения"] = savedBudgetOutcome.MeasurementStatus,
                ["научный_результат"] = savedBudgetOutcome.HypothesisResult,
                ["приёмка"] = savedBudgetOutcome.Acceptance,
                ["код_выхода_по_новому_правилу"] = savedBudgetOutcome.ExitCode,
                ["код_выхода_сохранённого_прогона_как_он_был"] = savedExitCode,
                ["причина_сохранённого_прогона_как_она_была"] = savedExitReason,
                ["что_изменилось_бы"] = $"прежняя ветка завершения вышла кодом {savedExitCode} со словами «{savedExitReason}»; новое правило при тех же числах даёт код {savedBudgetOutcome.ExitCode} и приёмку {savedBudgetOutcome.Acceptance}"
            },
            ["режим_чтения_состояния"] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["подпись"] = OutcomeStatus.SameLiveObjectRead,
                ["что_это_значит"] = "сохранённое состояние читал ТОТ ЖЕ живой объект обученной единицы после сохранения, а не новый объект после загрузки",
                ["отдельным_утверждением_о_сохранённой_памяти_не_является"] = true,
                ["что_нужно_для_такого_утверждения"] = "новый объект или новый процесс, загрузка конкретных компонентов и обычный потребитель без обучения; этим прогоном это НЕ проверено"
            },
            ["перенос"] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["подпись"] = OutcomeStatus.TransferArmAOnly,
                ["что_это_значит"] = "обычный продуктовый потребитель использовал результат в плече A; читатель плеча B живёт только в хозяине опыта и в продукт не перенесён"
            },
            ["границы_вывода"] = new[]
            {
                "проверены только три обязательных контроля этого опыта; прочие условия приёмки этим прогоном НЕ проверены и простым вычитанием не удостоверяются",
                "в парах «честно / испорчено» бюджет удержан в пределах назначенного, чтобы показывать влияние ИМЕННО обязательного контроля; собственный бюджетный итог сохранённого прогона показан отдельным разделом",
                "сохранённая квитанция контроля дубликатов шаги победителя не хранила, поэтому одна сверка шагов в этом контроле пропущена, о чём оценщик говорит прямо",
                "шаги записей управляемых наборов и набора дубликатов взяты из сохранённых наборов шириной три того же прогона, а не из корпуса уроков"
            },
            ["всего_пар_честно_испорчено"] = pairs.Count,
            ["различающих"] = discriminating,
            ["ошибок_оснастки"] = harnessErrors,
            ["красные_проверки_прошли"] = redOk,
            ["красные_проверки"] = redChecks,
            ["пары_честно_испорчено"] = pairs
        };

        // The result file is written next to the other materials of the correction.
        var outPath = Path.Combine(outDir, "outcome-separation-replay.json");

        // The line breaks are brought to one form: the receipt carries fingerprints,
        // so its bytes must be the same on any system.
        var outJson = JsonSerializer.Serialize(payload, JsonOpts).Replace("\r\n", "\n").Replace("\r", "\n");
        if (!outJson.EndsWith("\n")) outJson += "\n";
        File.WriteAllBytes(outPath, new UTF8Encoding(false).GetBytes(outJson));

        // A short human output to the terminal.
        Console.WriteLine($"Повторный разбор пяти результатов: пар «честно / испорчено» {pairs.Count}, различающих {discriminating}, ошибок оснастки {harnessErrors}.");
        foreach (var pair in pairs)
        {
            Console.WriteLine($"  {pair["условие"]} [{pair["состояние"]}] порча {pair["вид_порчи"]}");
            Console.WriteLine($"      честно: допущено={pair["на_честных_данных_допустил"]}, код выхода={pair["на_честных_данных_код_выхода"]}, приёмка={pair["на_честных_данных_приёмка"]}, научный результат={pair["на_честных_данных_научный_результат"]}");
            Console.WriteLine($"      испорчено: отвергнуто={pair["на_испорченных_данных_отверг"]}, код выхода={pair["на_испорченных_данных_код_выхода"]}, приёмка={pair["на_испорченных_данных_приёмка"]}");
            Console.WriteLine($"      исход настоящего читателя на испорченных: {pair["исход_настоящего_читателя_на_испорченных"]}");
            Console.WriteLine($"      точная причина отказа: {pair["точная_причина_отказа"]}");
        }

        Console.WriteLine("Красные проверки оснастки:");
        foreach (var check in redChecks)
            Console.WriteLine($"  {check["красная_проверка"]}: прошла={check["красная_проверка_прошла"]}");

        Console.WriteLine($"Валидное «B не лучше A»: код выхода {validZero.ExitCode}, научный результат {validZero.HypothesisResult}, приёмка {validZero.Acceptance}.");
        Console.WriteLine($"Бюджет сохранённого прогона: {savedBudgetSpent} из {savedBudgetAssigned} — {savedBudgetOutcome.BudgetStatus}, приёмка {savedBudgetOutcome.Acceptance}, код выхода по новому правилу {savedBudgetOutcome.ExitCode} (сохранённый прогон вышел кодом {savedExitCode}).");
        Console.WriteLine("Записано: " + outPath.Replace('\\', '/'));

        // A nonzero exit code if the harness does not distinguish the corruption or a red
        // check did not pass. This is the health of the HARNESS and not a verdict on the run.
        return harnessErrors == 0 && discriminating == pairs.Count && redOk ? 0 : 4;
    }

    // The expectation of the red check: there must be NO discriminating power.
    private static Dictionary<string, object> RedCheckNoChange(string which, Dictionary<string, object> pair) =>
        new(StringComparer.Ordinal)
        {
            ["красная_проверка"] = "R1-пустая-порча: " + which,
            ["смысл"] = "конструктор порчи не изменил материал, поэтому контроль не имеет права считаться различающим",
            ["ожидалось"] = "чувствительна_к_порче = false",
            ["фактически_чувствительна"] = pair["чувствительна_к_порче"],
            ["вход_реально_изменился"] = pair["вход_реально_изменился"],
            ["состояние"] = pair["состояние"],
            ["красная_проверка_прошла"] = (bool)pair["чувствительна_к_порче"] == false
        };

    // The mapping "record -> route and steps" from the saved sets of width three.
    private static Dictionary<string, (string Route, string[] Steps)> BuildObservedRecords(JsonElement candidates)
    {
        // Each record occurs in the sets many times; the first
        // occurrence is taken, and the match of the others is not assumed but checked.
        var map = new Dictionary<string, (string Route, string[] Steps)>(StringComparer.Ordinal);
        foreach (var pool in candidates.GetProperty("наборы").EnumerateArray())
        {
            foreach (var candidate in pool.GetProperty("кандидаты").EnumerateArray())
            {
                var recordId = candidate.GetProperty("запись").GetString();
                var route = candidate.GetProperty("маршрут").GetString();
                var steps = candidate.GetProperty("шаги").EnumerateArray().Select(step => step.GetString()).ToArray();

                // The first occurrence is remembered.
                if (!map.TryGetValue(recordId, out var seen))
                {
                    map[recordId] = (route, steps);
                    continue;
                }

                // A repeated occurrence must match, otherwise the saved sets
                // contradict each other, and one must know about this at once.
                if (!string.Equals(seen.Route, route, StringComparison.Ordinal) || !Program.StepsEqual(seen.Steps, steps))
                    throw new InvalidOperationException($"сохранённые наборы противоречат друг другу по записи «{recordId}»");
            }
        }

        return map;
    }

    // A set of the assigned records with one declared similarity.
    private static Candidate[] BuildPool(
        string[] recordIds,
        double declaredSimilarity,
        Dictionary<string, (string Route, string[] Steps)> observedRecords,
        IReadOnlyDictionary<string, string> recordToLesson)
    {
        // The order of the records is kept: it is precisely the subject of the control.
        var pool = new Candidate[recordIds.Length];
        for (var i = 0; i < recordIds.Length; i++)
        {
            var observed = observedRecords[recordIds[i]];
            pool[i] = new Candidate(i, recordIds[i], recordToLesson[recordIds[i]], observed.Route, observed.Steps, declaredSimilarity);
        }

        return pool;
    }

    // The human description of the outcome of the real reader by the permutation receipt.
    private static string DescribePermutation(PermutationReceipt receipt)
    {
        // The first row that has candidates with an equal similarity is described.
        foreach (var row in receipt.Rows)
        {
            if (!row.Pool.GroupBy(candidate => candidate.Similarity).Any(group => group.Count() > 1)) continue;
            var baseChoice = Program.SelectLawfulMajority(row.Pool);
            var variants = Program.PermuteWithinEqualSimilarityBlocks(row.Pool)
                .Select(permuted => Program.SelectLawfulMajority(permuted))
                .Select(choice => $"«{choice.Route}» [{string.Join(",", choice.Steps)}]")
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            return $"строка {row.RowId}: исходный ответ «{baseChoice.Route}» [{string.Join(",", baseChoice.Steps)}]; разных ответов по перестановкам: {variants.Length} ({string.Join(" / ", variants)})";
        }

        return "строк с равными похожестями нет";
    }

    // The human description of the outcome of the real reader by the receipt of the controlled
    // calls.
    private static string DescribeControlled(ControlledReaderReceipt receipt)
    {
        // The recount of both orders by the real reader.
        var first = Program.SelectLawfulMajority(receipt.FirstOrder);
        var second = Program.SelectLawfulMajority(receipt.SecondOrder);
        return $"порядок [{string.Join(",", receipt.FirstOrder.Select(c => c.RecordId))}] даёт «{first.Route}» [{string.Join(",", first.Steps)}] от записи «{first.StepsSourceRecordId}»; " +
               $"порядок [{string.Join(",", receipt.SecondOrder.Select(c => c.RecordId))}] даёт «{second.Route}» [{string.Join(",", second.Steps)}] от записи «{second.StepsSourceRecordId}»";
    }

    // The human description of the outcome of the real reader by the receipt of duplicates.
    private static string DescribeDuplicate(DuplicateDedupReceipt receipt)
    {
        // The recount of the set by the real reader.
        var choice = Program.SelectLawfulMajority(receipt.Pool);
        return $"набор [{string.Join(",", receipt.Pool.Select(c => c.RecordId + ":" + c.LessonId))}] даёт «{choice.Route}» при {choice.DistinctLessonVotes} различных уроках ({choice.DecidedBy})";
    }
}
