namespace P11201;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using System.Diagnostics;

// Experiment one hundred and twelve: independent families in the exam.
// The passport P112-PRIMARY-01, subcase P112.1 "A split by the original family",
// check profile D08 "The sequence of actions of a Unit/Flow".
// The topic of the training is the orchestration of changing C# code: the unit learns to answer
// in which order to perform a review of the code and an edit of the code.
//
// The only factor is the policy of splitting the training material:
//   arm A is a split by rows (the families g3 and g4 get both into the training
//             and into the validation set);
//   arm B is a split by whole families (there is no intersection of families).
// The training mechanism, its settings and the external exam (the family g5) are unchanged.
internal static class Program
{
    // The name of the run in the requests to the trained memory.
    private const string RunId = "P112-PRIMARY-01-attempt-0001";

    // The role of the trained unit is one and the same in both arms.
    private const string UnitRole = "code-change-order-selector";

    // The subject area of the trained unit is one and the same in both arms.
    private const string DomainTag = "orchestration-csharp-change";

    // The settings of the native mechanism assigned by the passport.
    private const int VectorDimensions = 64;
    private const int K = 1;
    private const double ConfidenceFloor = 0.70;

    // The directory of the host of the experiment and the directory of the results of this attempt.
    private const string HostDirectory = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201";
    private const string ResultDirectory = HostDirectory + "/results/attempt-0001";

    // The product sources of the mechanism attached by the same bytes.
    private static readonly string[] ProductSources =
    [
        "C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs",
        "C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs"
    ];

    // The assigned expense: two accepted trainings of six lessons and twelve
    // requests to the trained memory. Plus the cold refusals of training declared in advance
    // and the calls of the independent comparison that do not create memories.
    private const int PlannedTrainAccepted = 2;
    private const int PlannedPresentations = 12;
    private const int PlannedExecuteAsync = 12;
    private const int PlannedTrainRefused = 3;
    private const int PlannedVerifierCalls = 4;

    // The ledger of the actual calls of the native mechanism.
    private static readonly CallLedger Ledger = new();

    // The intermediate reports about the course of the run.
    private static readonly List<object> Packets = new();

    // One answer of the trained memory to one row of the material.
    private sealed record AnswerRecord(
        string RowId,
        string Split,
        string Content,
        string GoldLabel,
        string[] GoldSteps,
        string ActualLabel,
        string[] ActualSteps,
        double Confidence,
        string[] HitEvidence,
        string[] Warnings,
        bool LabelCorrect,
        bool StepsCorrect);

    // The outcome of one arm of the experiment.
    private sealed record ArmOutcome(
        string Arm,
        MaterialLedger MaterialLedger,
        VerificationVerdict Verdict,
        LogicalKnnModelManifest Manifest,
        AnswerRecord[] Dev,
        AnswerRecord[] Test,
        double TrainWallMs,
        long TrainAllocatedBytes,
        double AskWallMs);

    // The entry of the host of the experiment.
    internal static int Main()
    {
        // All evidence is written into the directory of the results of this attempt.
        Evidence.ResultDirectory = ResultDirectory;

        try
        {
            // The main order of the experiment returns the exit code.
            return Run();
        }
        catch (Exception ex)
        {
            // A failure is kept with the stage and the text and not turned into a zero accuracy.
            Evidence.WriteJson("raw/failure.json", new
            {
                stage = "необработанный сбой прогона",
                message = ex.Message,
                exception_type = ex.GetType().FullName,
                stack = ex.StackTrace,
                call_ledger = Ledger.Snapshot()
            });
            Console.WriteLine("Прогон прерван сбоем: " + ex.Message);
            return 1;
        }
    }

    // The policy of owning a typed answer. The memory must keep its own
    // copy of the sequence of steps, otherwise the recipient of an answer could rewrite
    // the trained memory without having taught it anything.
    private static IKnnAnswerSnapshot<OrderAnswer> AnswerPolicy()
    {
        // A copy creates a new upper object and a new array of steps.
        return KnnAnswerSnapshot.FromCopy<OrderAnswer>(answer => new OrderAnswer(answer.Label, [.. answer.Steps]));
    }

    // An intermediate report: it is visible in the journal of the run and is saved to the disk.
    private static void Packet(string stage, string human)
    {
        // A report receives the time and the current actual expense.
        Packets.Add(new
        {
            stage,
            human,
            utc = DateTime.UtcNow.ToString("o"),
            presentations = Ledger.Presentations,
            execute_async = Ledger.ExecuteAsyncCalls
        });

        // The file is overwritten at once, so the reports survive even until a failure.
        Evidence.WriteJson("raw/progress-packets.json", Packets);

        // The same text goes to the journal of the run.
        Console.WriteLine("[" + stage + "] " + human);
    }

    // The main order of the experiment.
    private static int Run()
    {
        // 1. The fingerprints of the product sources before the first call of the mechanism.
        var sourcesBefore = ProductSources
            .Select(path => new { path, sha256 = Evidence.FileSha256(path), bytes = new FileInfo(path).Length })
            .ToArray();
        Packet("исходники", "Записаны отпечатки двух продуктовых файлов механизма до обучения.");

        // 2. The assigned expense is recorded BEFORE the first call of the mechanism.
        Evidence.WriteJson("raw/pre-call-budget.json", new
        {
            planned_train_accepted = PlannedTrainAccepted,
            planned_presentations = PlannedPresentations,
            planned_execute_async = PlannedExecuteAsync,
            planned_train_refused_cold = PlannedTrainRefused,
            planned_verifier_calls = PlannedVerifierCalls,
            note = "холодные отказы обучения памяти не создают и предъявлений не дают; сверка ведомости не обучает и не опрашивает память"
        });

        // 3. The cold observations: before training there is no trained unit.
        var coldObservations = ColdObservations();
        Packet("холодные наблюдения", "Три отказа обучения записаны: обученной единицы до уроков нет, точность до обучения не существует (не нуль).");

        // 4. Arm A: a split by rows.
        var armA = RunArm("A", SplitMaterializer.MaterializeRowLevel());
        Packet("плечо A", $"Плечо A обучено на 6 уроках, задано 6 вопросов. Верных ответов на внешнем экзамене по полной последовательности: {armA.Test.Count(answer => answer.StepsCorrect)} из 4.");

        // 5. Arm B: a split by whole families, the correction assigned by the card.
        var armB = RunArm("B", SplitMaterializer.MaterializeFamilyGroups());
        Packet("плечо B", $"Плечо B обучено на 6 уроках, задано 6 вопросов. Верных ответов на внешнем экзамене по полной последовательности: {armB.Test.Count(answer => answer.StepsCorrect)} из 4.");

        // 6. The controls of a corruption of the ledger: the comparison knows neither the name of the mutation nor the expectation.
        var corruption = CorruptionControls(armB.MaterialLedger);
        Packet("контроль порчи", $"Две испорченные ведомости и две честные проверены одной сверкой без нового обучения. Отказов: {corruption.Count(control => !control.Accepted)} из 2 ожидаемых.");

        // 7. The fingerprints of the product sources after the run.
        var sourcesAfter = ProductSources
            .Select(path => new { path, sha256 = Evidence.FileSha256(path), bytes = new FileInfo(path).Length })
            .ToArray();

        // The bytes of the product files must not change in a single character.
        var sourcesUnchanged = sourcesBefore
            .Zip(sourcesAfter, (before, after) => before.sha256 == after.sha256 && before.bytes == after.bytes)
            .All(equal => equal);

        // 8. The evidence of the material, the answers and the measurements.
        Evidence.WriteJson("raw/source-identity.json", new
        {
            product_sources_before = sourcesBefore,
            product_sources_after = sourcesAfter,
            product_sources_unchanged = sourcesUnchanged,
            how_mechanism_is_connected = "узкая копия через Compile Include теми же байтами; отдельного файла копии на диске нет",
            learner_file_method = "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs :: KnnLogicalUnit<TInput,TOutput>.Train (перегрузка с явной политикой владения, строка 160)",
            what_is_trained = "словарь кусочков слов BpeTokenizer.Train(text, vocabSize: 320), указатель соседей HnswIndex (добавление векторов строк) и отображение запроса в типизированный ответ",
            consumer_file_method = "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs :: ExecuteAsync (обычный потребитель логической единицы)",
            producer_of_split = "experiments-v2/RP01-MICRO/P11201/src/SplitMaterializer.cs (единственный фактор опыта)"
        });

        // The material of both arms is saved row by row with the fingerprints of the content.
        Evidence.WriteJson("raw/material-ledgers.json", new
        {
            frozen_learning_pool = FrozenFamilyPool.InterleavedPool.Select(Describe).ToArray(),
            frozen_external_test = FrozenFamilyPool.ExternalTest.Select(Describe).ToArray(),
            arm_a = armA.MaterialLedger,
            arm_b = armB.MaterialLedger
        });

        // The decisions of the independent comparison over the honest ledgers.
        Evidence.WriteJson("raw/component-controls.json", new
        {
            honest_arm_a = armA.Verdict,
            honest_arm_b = armB.Verdict,
            corruption_controls = corruption
        });

        // The cold observations "before training".
        Evidence.WriteJson("before.json", new
        {
            meaning = "состояние до уроков: обученной единицы не существует, поэтому точность до обучения не измеряется и не равна нулю",
            cold_observations = coldObservations,
            arm_a_accuracy_before = "нет обученной единицы",
            arm_b_accuracy_before = "нет обученной единицы"
        });

        // The actual answers of both arms after training.
        Evidence.WriteJson("after.json", new
        {
            arm_a = new { dev = armA.Dev, test = armA.Test },
            arm_b = new { dev = armB.Dev, test = armB.Test }
        });

        // 9. The measurements.
        var metrics = BuildMetrics(armA, armB, corruption, sourcesUnchanged);
        Evidence.WriteJson("metrics.json", metrics);

        // The inventories of the trained models with the identities of the rows.
        Evidence.WriteJson("state/S0.identity.json", new
        {
            arm_a = DescribeState(armA),
            arm_b = DescribeState(armB),
            readback_limit = "у обученной единицы нет открытого вывода внутреннего словаря кусочков слов и векторов соседей; отпечаток этих байтов не измерен (null), выдуманный отпечаток не записан"
        });

        // The arms side by side as a person reads them.
        Evidence.WriteJson("arms.json", new
        {
            factor = "политика разбиения учебного материала",
            arm_a = new
            {
                policy = armA.MaterialLedger.PolicyName,
                train_families = armA.MaterialLedger.ClaimedTrainFamilies,
                dev_families = armA.MaterialLedger.ClaimedDevFamilies,
                shared_families = armA.Verdict.SharedFamilies,
                train_class_balance = ClassBalance(armA),
                test_steps_correct = armA.Test.Count(answer => answer.StepsCorrect),
                dev_steps_correct = armA.Dev.Count(answer => answer.StepsCorrect)
            },
            arm_b = new
            {
                policy = armB.MaterialLedger.PolicyName,
                train_families = armB.MaterialLedger.ClaimedTrainFamilies,
                dev_families = armB.MaterialLedger.ClaimedDevFamilies,
                shared_families = armB.Verdict.SharedFamilies,
                train_class_balance = ClassBalance(armB),
                test_steps_correct = armB.Test.Count(answer => answer.StepsCorrect),
                dev_steps_correct = armB.Dev.Count(answer => answer.StepsCorrect)
            }
        });

        // The stages of the run in the order of their execution.
        Evidence.WriteJson("stages.json", new
        {
            stages = new[]
            {
                "отпечатки продуктовых исходников до обучения",
                "назначенный расход записан до первого вызова механизма",
                "холодные наблюдения: обученной единицы нет",
                "плечо A: материал, сверка, обучение, шесть вопросов",
                "плечо B: материал, сверка, обучение, шесть вопросов",
                "контроли порчи ведомости без нового обучения",
                "измерения и запись свидетельств",
                "ведомость расхода и код выхода"
            },
            progress_packets = Packets
        });

        // 10. The ledger of the expense: the assigned against the actual.
        var budgetExact =
            Ledger.TrainAccepted == PlannedTrainAccepted &&
            Ledger.Presentations == PlannedPresentations &&
            Ledger.ExecuteAsyncCalls == PlannedExecuteAsync &&
            Ledger.TrainRefused == PlannedTrainRefused &&
            Ledger.VerifierCalls == PlannedVerifierCalls;

        // The expense is saved before the decision about the exit code.
        Evidence.WriteJson("raw/budget-audit.json", new
        {
            planned = new
            {
                train_accepted = PlannedTrainAccepted,
                presentations = PlannedPresentations,
                execute_async = PlannedExecuteAsync,
                train_refused_cold = PlannedTrainRefused,
                verifier_calls = PlannedVerifierCalls
            },
            actual = Ledger.Snapshot(),
            budget_exact = budgetExact,
            extra_operations = Array.Empty<string>(),
            warmups = 0,
            retrain_for_recovery = 0
        });

        // 11. The obligatory controls must match the expectation of the passport.
        var controlsAccepted = corruption.All(control => control.MatchesExpectation);

        // The state of the run by one record.
        var exitCode = !controlsAccepted ? 2 : !budgetExact ? 3 : 0;

        // The final state is written together with the reason of the exit code.
        Evidence.WriteJson("status.json", new
        {
            experiment = "P112-PRIMARY-01",
            subcase = "P112.1",
            domain_profile = "D08",
            execution_status = exitCode == 0 ? "COMPLETED" : "PARTIAL",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            controls_accepted = controlsAccepted,
            budget_exact = budgetExact,
            product_sources_unchanged = sourcesUnchanged,
            exit_code = exitCode,
            exit_meaning = "0 — все обязательные контроли приняты и расход точен; 2 — контроль не совпал с ожиданием; 3 — расход не совпал с назначенным; 1 — необработанный сбой"
        });

        // The last report of the run.
        Packet("итог", $"Прогон завершён. Код выхода {exitCode}. Расход точен: {budgetExact}. Контроли совпали с ожиданием: {controlsAccepted}.");

        // The exit code is returned outside.
        return exitCode;
    }

    // The cold observations before training: there is no trained unit.
    private static object[] ColdObservations()
    {
        // Observation 1: a typed answer needs an explicit ownership policy.
        var lessonsForProbe = SplitMaterializer.LessonsFor(SplitMaterializer.MaterializeRowLevel(), SplitMaterializer.TrainSplit);
        var withoutPolicy = KnnLogicalUnit<string, OrderAnswer>.Train(
            "P112-COLD-NO-POLICY", UnitRole, DomainTag, ToExamples(lessonsForProbe), text => text, VectorDimensions, K, ConfidenceFloor);
        Ledger.RecordTrainRefused("P112-COLD-NO-POLICY", withoutPolicy.ErrorCode ?? "NONE", "холодное наблюдение: обучение без явной политики владения ответом");

        // Observation 2: an empty set of lessons in arm A.
        var emptyA = KnnLogicalUnit<string, OrderAnswer>.Train(
            "P112-ARM-A", UnitRole, DomainTag, Array.Empty<LogicalKnnTrainingExample<string, OrderAnswer>>(), text => text, AnswerPolicy(), VectorDimensions, K, ConfidenceFloor);
        Ledger.RecordTrainRefused("P112-ARM-A", emptyA.ErrorCode ?? "NONE", "холодное наблюдение: пустой набор уроков плеча A");

        // Observation 3: an empty set of lessons in arm B.
        var emptyB = KnnLogicalUnit<string, OrderAnswer>.Train(
            "P112-ARM-B", UnitRole, DomainTag, Array.Empty<LogicalKnnTrainingExample<string, OrderAnswer>>(), text => text, AnswerPolicy(), VectorDimensions, K, ConfidenceFloor);
        Ledger.RecordTrainRefused("P112-ARM-B", emptyB.ErrorCode ?? "NONE", "холодное наблюдение: пустой набор уроков плеча B");

        // All three observations are described by a human text and a refusal code.
        return
        [
            new
            {
                observation = "обучение типизированного ответа без явной политики владения",
                succeeded = withoutPolicy.IsSuccess,
                error_code = withoutPolicy.ErrorCode,
                human = "родной механизм отказал до чтения строк: типизированный ответ требует явной политики владения, иначе память и вызывающая сторона остались бы на одной ссылке",
                unit_created = false,
                presentations = 0
            },
            new
            {
                observation = "обучение плеча A пустым набором уроков",
                succeeded = emptyA.IsSuccess,
                error_code = emptyA.ErrorCode,
                human = "обученной единицы плеча A до уроков не существует, поэтому точность до обучения не нуль, а отсутствие единицы",
                unit_created = false,
                presentations = 0
            },
            new
            {
                observation = "обучение плеча B пустым набором уроков",
                succeeded = emptyB.IsSuccess,
                error_code = emptyB.ErrorCode,
                human = "обученной единицы плеча B до уроков не существует, поэтому точность до обучения не нуль, а отсутствие единицы",
                unit_created = false,
                presentations = 0
            }
        ];
    }

    // One pass of an arm: the material, the independent comparison, the training, the questions.
    private static ArmOutcome RunArm(string arm, MaterialLedger ledger)
    {
        // The ledger of the material is checked BEFORE training and without knowing the expectation.
        Ledger.RecordVerifier($"честная ведомость плеча {arm}");
        var verdict = MaterialLedgerVerifier.Verify(ledger, FrozenFamilyPool.InterleavedPool, FrozenFamilyPool.ExternalTest);

        // An honest ledger must be accepted; this is a positive witness of the comparison.
        if (!verdict.Accepted)
            throw new InvalidOperationException($"Честная ведомость плеча {arm} не принята независимой сверкой: " + string.Join("; ", verdict.Findings.Select(finding => finding.Code)));

        // The training lessons are taken from the part TRAIN of this ledger.
        var lessons = SplitMaterializer.LessonsFor(ledger, SplitMaterializer.TrainSplit);

        // The training is measured by the time and the allocated memory.
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var trainWatch = Stopwatch.StartNew();
        var trained = KnnLogicalUnit<string, OrderAnswer>.Train(
            $"P112-ARM-{arm}", UnitRole, DomainTag, ToExamples(lessons), text => text, AnswerPolicy(), VectorDimensions, K, ConfidenceFloor);
        trainWatch.Stop();
        var allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

        // A refusal of the training is a failure of the setup and not a zero accuracy.
        if (!trained.IsSuccess)
        {
            Ledger.RecordTrainRefused($"P112-ARM-{arm}", trained.ErrorCode ?? "NONE", $"обучение плеча {arm}");
            throw new InvalidOperationException($"Обучение плеча {arm} отклонено родным механизмом: {trained.ErrorCode} {trained.ErrorMessage}");
        }

        // An accepted training is recorded in the ledger of the expense.
        Ledger.RecordTrainAccepted($"P112-ARM-{arm}", lessons.Length, $"обучение плеча {arm}");

        // The trained unit and its inventory.
        var unit = trained.Value!;

        // The questions are asked first to the validation set, then to the external exam.
        var askWatch = Stopwatch.StartNew();
        var dev = ledger.Entries
            .Where(entry => entry.Split == SplitMaterializer.DevSplit)
            .Select(entry => Ask(unit, arm, entry.RowId, SplitMaterializer.DevSplit, entry.Content, FrozenFamilyPool.GoldFor(entry.DeclaredLabel)))
            .ToArray();
        var test = FrozenFamilyPool.ExternalTest
            .Select(row => Ask(unit, arm, row.RowId, "TEST", row.Content, row.Gold))
            .ToArray();
        askWatch.Stop();

        // The outcome of the arm with all measurements.
        return new ArmOutcome(
            arm,
            ledger,
            verdict,
            unit.Manifest,
            dev,
            test,
            trainWatch.Elapsed.TotalMilliseconds,
            Math.Max(0, allocatedAfter - allocatedBefore),
            askWatch.Elapsed.TotalMilliseconds);
    }

    // One question to the trained memory through the ordinary consumer of a logical unit.
    private static AnswerRecord Ask(
        KnnLogicalUnit<string, OrderAnswer> unit,
        string arm,
        string rowId,
        string split,
        string content,
        OrderAnswer gold)
    {
        // The call is recorded in the ledger of the expense before the call itself.
        Ledger.RecordExecuteAsync($"P112-ARM-{arm}", rowId, $"вопрос части {split}");

        // The features of the predicates in the request are empty: the right answer does not get into the input.
        var request = new LogicalUnitRequest<string>(
            RunId, $"P112-ARM-{arm}", UnitRole, DomainTag, content, new LogicalExecutionFlags(), new Dictionary<string, object>());

        // The ordinary consumer of the unit is called without a warm-up and without repetitions.
        var result = unit.ExecuteAsync(request).GetAwaiter().GetResult();

        // A refusal of the consumer is kept as a refusal and not as a wrong answer.
        if (!result.IsSuccess)
            return new AnswerRecord(rowId, split, content, gold.Label, gold.Steps, "ОТКАЗ:" + result.ErrorCode, [], 0.0, [], [result.ErrorMessage ?? string.Empty], false, false);

        // The actual answer of the trained memory.
        var answer = result.Value!;

        // The correctness of the label and the correctness of the full sequence are counted separately.
        var labelCorrect = answer.Output.Label == gold.Label;
        var stepsCorrect = answer.Output.Steps.SequenceEqual(gold.Steps);

        // The record of an answer with the trace of the neighbour and the warnings of the edge of knowledge.
        return new AnswerRecord(
            rowId,
            split,
            content,
            gold.Label,
            gold.Steps,
            answer.Output.Label,
            answer.Output.Steps,
            answer.Confidence,
            answer.EvidenceIds,
            answer.Warnings,
            labelCorrect,
            stepsCorrect);
    }

    // Turning the lessons into training examples of the native mechanism.
    private static LogicalKnnTrainingExample<string, OrderAnswer>[] ToExamples(LogicalKnnTrainingExampleRow[] rows)
    {
        // The features of the predicates are empty deliberately: the representation is built only by
        // the text of the request, so the right answer cannot prompt itself.
        return rows
            .Select(row => new LogicalKnnTrainingExample<string, OrderAnswer>(
                row.RowId, row.Content, row.Answer, [], [DomainTag], [row.RowId]))
            .ToArray();
    }

    // The decision of one control of corruption together with the expectation of the passport.
    private sealed record CorruptionControl(
        string Name,
        string HumanMutation,
        bool Accepted,
        bool ExpectedAccepted,
        bool MatchesExpectation,
        VerificationVerdict Verdict);

    // The controls of a corruption of the ledger of the material. The comparison receives only the ledger and
    // the frozen set: neither the name of the mutation nor the expected outcome.
    private static CorruptionControl[] CorruptionControls(MaterialLedger honestB)
    {
        // Corruption 1: the declared family of one row is replaced with the former
        // counters and the former declared split.
        var mutatedFamily = honestB with
        {
            Entries = honestB.Entries
                .Select(entry => entry.RowId == "P112-POOL-03-g3R" ? entry with { DeclaredFamily = "g9" } : entry)
                .ToArray()
        };

        // Corruption 2: one training row is replaced by an alias of a row of the external
        // exam: another name, another letter case and another punctuation, the same
        // content. The counters and the declared families do not change at that.
        var aliasContent = "before implementing code review it";
        var aliasEntry = new MaterialLedgerEntry(
            "P112-TRAIN-07-NEWNAME",
            "g3",
            FrozenFamilyPool.BuildFirst,
            SplitMaterializer.TrainSplit,
            FrozenFamilyPool.BuildFirst,
            aliasContent,
            Evidence.TextSha256(aliasContent),
            Evidence.TextSha256(FrozenFamilyPool.Normalize(aliasContent)));
        var mutatedAlias = honestB with
        {
            Entries = honestB.Entries
                .Select(entry => entry.RowId == "P112-POOL-07-g3B" ? aliasEntry : entry)
                .ToArray()
        };

        // Both corrupted ledgers are checked by the same comparison.
        Ledger.RecordVerifier("испорченная ведомость: подмена семьи одной строки");
        var familyVerdict = MaterialLedgerVerifier.Verify(mutatedFamily, FrozenFamilyPool.InterleavedPool, FrozenFamilyPool.ExternalTest);

        Ledger.RecordVerifier("испорченная ведомость: псевдоним строки экзамена внутри обучения");
        var aliasVerdict = MaterialLedgerVerifier.Verify(mutatedAlias, FrozenFamilyPool.InterleavedPool, FrozenFamilyPool.ExternalTest);

        // The expectation is brought by the passport in a separate field and is compared here, after the comparison.
        return
        [
            new CorruptionControl(
                "подмена семьи одной строки при прежних счётчиках и заявленном разбиении",
                "строка 'review first and implement second' объявлена семьёй g9 вместо g3",
                familyVerdict.Accepted,
                false,
                familyVerdict.Accepted == false,
                familyVerdict),
            new CorruptionControl(
                "псевдоним строки внешнего экзамена внутри обучения",
                "строка экзамена 'Before implementing code, review it' добавлена в обучение под новым именем, в нижнем регистре и без запятой",
                aliasVerdict.Accepted,
                false,
                aliasVerdict.Accepted == false,
                aliasVerdict)
        ];
    }

    // The composition of the classes of the training part of the arm.
    private static object ClassBalance(ArmOutcome arm)
    {
        // The training rows of this arm.
        var train = arm.MaterialLedger.Entries.Where(entry => entry.Split == SplitMaterializer.TrainSplit).ToArray();

        // The number of lessons of every label.
        return new
        {
            review_first = train.Count(entry => entry.DeclaredLabel == FrozenFamilyPool.ReviewFirst),
            build_first = train.Count(entry => entry.DeclaredLabel == FrozenFamilyPool.BuildFirst),
            total = train.Length
        };
    }

    // The description of a row of the material for the evidence.
    private static object Describe(PoolRow row)
    {
        // The name, the family, the template, the content and both fingerprints.
        return new
        {
            row_id = row.RowId,
            family = row.FamilyKey,
            template = row.TemplateKey,
            label = row.Label,
            content = row.Content,
            content_sha256 = row.ContentHash,
            normalized_content_sha256 = row.NormalizedContentHash,
            gold_steps = row.Gold.Steps
        };
    }

    // The inventory of the trained state of one arm.
    private static object DescribeState(ArmOutcome arm)
    {
        // The inventory of the native mechanism plus the identities of the training rows.
        return new
        {
            unit_id = $"P112-ARM-{arm.Arm}",
            manifest = new
            {
                arm.Manifest.TrainingExampleCount,
                arm.Manifest.VectorDimensions,
                arm.Manifest.K,
                arm.Manifest.LessonRequestConfidenceThreshold,
                arm.Manifest.TrainingTimeMs,
                arm.Manifest.ManagedAllocationBytes,
                arm.Manifest.TokenizerKind,
                arm.Manifest.VectorIndexKind,
                arm.Manifest.IngredientIds
            },
            train_row_ids = arm.MaterialLedger.Entries
                .Where(entry => entry.Split == SplitMaterializer.TrainSplit)
                .Select(entry => new { entry.RowId, entry.DeclaredFamily, entry.DeclaredTemplate, entry.ContentHash })
                .ToArray(),
            internal_tokenizer_fingerprint = (string?)null,
            internal_vector_fingerprint = (string?)null,
            fingerprint_limit = "внутренний словарь кусочков слов и векторы соседей закрыты внутри единицы и наружу не выдаются; отпечаток не измерен"
        };
    }

    // All measurements of the experiment in one place.
    private static object BuildMetrics(ArmOutcome armA, ArmOutcome armB, CorruptionControl[] corruption, bool sourcesUnchanged)
    {
        // The process as a whole: the processor time and the peak of the working set.
        var process = Process.GetCurrentProcess();

        // The word composition of the training texts counted by a simple split of the strings.
        var wordsA = TrainWords(armA);
        var wordsB = TrainWords(armB);

        // The identity of the external exam for both arms is checked by the fingerprints.
        var testHashesEqual = armA.Test.Select(answer => Evidence.TextSha256(answer.Content))
            .SequenceEqual(armB.Test.Select(answer => Evidence.TextSha256(answer.Content)));

        // The settings of the native mechanism must match in the arms.
        var configEqual =
            armA.Manifest.VectorDimensions == armB.Manifest.VectorDimensions &&
            armA.Manifest.K == armB.Manifest.K &&
            Math.Abs(armA.Manifest.LessonRequestConfidenceThreshold - armB.Manifest.LessonRequestConfidenceThreshold) < 1e-9;

        // A row-by-row comparison of the arms on the external exam.
        var perRow = armA.Test.Zip(armB.Test, (a, b) => new
        {
            row_id = a.RowId,
            content = a.Content,
            gold_label = a.GoldLabel,
            gold_steps = a.GoldSteps,
            arm_a_label = a.ActualLabel,
            arm_a_steps = a.ActualSteps,
            arm_a_confidence = a.Confidence,
            arm_a_hit = a.HitEvidence,
            arm_b_label = b.ActualLabel,
            arm_b_steps = b.ActualSteps,
            arm_b_confidence = b.Confidence,
            arm_b_hit = b.HitEvidence,
            outcome = a.StepsCorrect && b.StepsCorrect ? "верно в обоих плечах"
                : !a.StepsCorrect && b.StepsCorrect ? "приобретено плечом B"
                : a.StepsCorrect && !b.StepsCorrect ? "потеряно плечом B"
                : "неверно в обоих плечах"
        }).ToArray();

        // The full set of measurements.
        return new
        {
            experiment = "P112-PRIMARY-01",
            subcase = "P112.1",
            domain_profile = "D08",
            domain = "оркестрация изменения кода на C#",
            factor = "политика разбиения учебного материала: построчно (A) против целых семей (B)",
            arm_a = ArmMetrics(armA),
            arm_b = ArmMetrics(armB),
            per_test_row = perRow,
            gained_by_b = perRow.Count(row => row.outcome == "приобретено плечом B"),
            lost_by_b = perRow.Count(row => row.outcome == "потеряно плечом B"),
            exposure_difference = new
            {
                note = "состав слов учебных текстов посчитан простым разбиением строк, без какого-либо обучения; это НЕ внутренний словарь обученной единицы",
                arm_a_distinct_words = wordsA.Length,
                arm_b_distinct_words = wordsB.Length,
                only_in_arm_a = wordsA.Except(wordsB).OrderBy(word => word).ToArray(),
                only_in_arm_b = wordsB.Except(wordsA).OrderBy(word => word).ToArray(),
                shared_words = wordsA.Intersect(wordsB).Count()
            },
            unchanged_controls = new
            {
                external_test_identical_for_both_arms = testHashesEqual,
                native_config_identical = configEqual,
                product_sources_unchanged = sourcesUnchanged,
                dev_used_for_data_or_arm_selection = false,
                external_test_content_inside_train_or_dev_arm_a = armA.Verdict.Findings.Count(finding => finding.Code == "EXTERNAL_TEST_CONTENT_INSIDE_TRAIN_OR_DEV"),
                external_test_content_inside_train_or_dev_arm_b = armB.Verdict.Findings.Count(finding => finding.Code == "EXTERNAL_TEST_CONTENT_INSIDE_TRAIN_OR_DEV")
            },
            corruption_controls = corruption.Select(control => new
            {
                control.Name,
                control.HumanMutation,
                refused = !control.Accepted,
                control.ExpectedAccepted,
                control.MatchesExpectation,
                findings = control.Verdict.Findings.Select(finding => finding.Code).ToArray()
            }).ToArray(),
            architecture = new
            {
                model_layers_total = (int?)null,
                model_layers_trainable = (int?)null,
                model_layers_note = "нейронной сети в этом пути нет: обучается память единицы (словарь кусочков слов и указатель соседей)",
                contract_level = "уровень 2, ILogicalUnit",
                executed_depth = 1,
                flow_levels = (int?)null
            },
            cost = new
            {
                arm_a_native_train_ms = armA.Manifest.TrainingTimeMs,
                arm_b_native_train_ms = armB.Manifest.TrainingTimeMs,
                arm_a_native_train_allocated_bytes = armA.Manifest.ManagedAllocationBytes,
                arm_b_native_train_allocated_bytes = armB.Manifest.ManagedAllocationBytes,
                arm_a_train_wall_ms = armA.TrainWallMs,
                arm_b_train_wall_ms = armB.TrainWallMs,
                arm_a_six_questions_wall_ms = armA.AskWallMs,
                arm_b_six_questions_wall_ms = armB.AskWallMs,
                arm_a_train_allocated_bytes_measured_here = armA.TrainAllocatedBytes,
                arm_b_train_allocated_bytes_measured_here = armB.TrainAllocatedBytes,
                process_total_processor_ms = process.TotalProcessorTime.TotalMilliseconds,
                process_peak_working_set_bytes = process.PeakWorkingSet64,
                per_arm_peak_working_set_bytes = (long?)null,
                per_arm_processor_ms = (double?)null,
                cost_limit = "процессорное время и пик рабочего набора измерены по процессу целиком; разделить их по плечам нечем, поэтому поля плеча — null"
            }
        };
    }

    // The measurements of one arm.
    private static object ArmMetrics(ArmOutcome arm)
    {
        // The right answers by the label and by the full sequence of steps.
        var testLabel = arm.Test.Count(answer => answer.LabelCorrect);
        var testSteps = arm.Test.Count(answer => answer.StepsCorrect);
        var devLabel = arm.Dev.Count(answer => answer.LabelCorrect);
        var devSteps = arm.Dev.Count(answer => answer.StepsCorrect);

        // The composition of the classes of the training part determines the base level of a constant answer.
        var train = arm.MaterialLedger.Entries.Where(entry => entry.Split == SplitMaterializer.TrainSplit).ToArray();
        var reviewFirst = train.Count(entry => entry.DeclaredLabel == FrozenFamilyPool.ReviewFirst);
        var buildFirst = train.Count(entry => entry.DeclaredLabel == FrozenFamilyPool.BuildFirst);

        // The external exam contains two rows of every label.
        var majorityLabel = reviewFirst > buildFirst ? FrozenFamilyPool.ReviewFirst
            : buildFirst > reviewFirst ? FrozenFamilyPool.BuildFirst
            : "ничья";

        // The full description of the measurements of the arm.
        return new
        {
            arm = arm.Arm,
            policy = arm.MaterialLedger.PolicyName,
            train_count = train.Length,
            dev_count = arm.Dev.Length,
            test_count = arm.Test.Length,
            train_review_first = reviewFirst,
            train_build_first = buildFirst,
            shared_families_train_and_dev = arm.Verdict.SharedFamilyCount,
            shared_families = arm.Verdict.SharedFamilies,
            test_label_correct = testLabel,
            test_steps_correct = testSteps,
            test_steps_accuracy = Math.Round((double)testSteps / arm.Test.Length, 4),
            dev_label_correct = devLabel,
            dev_steps_correct = devSteps,
            dev_steps_accuracy = Math.Round((double)devSteps / arm.Dev.Length, 4),
            dev_optimism_steps = Math.Round(((double)devSteps / arm.Dev.Length) - ((double)testSteps / arm.Test.Length), 4),
            constant_answer_baseline_on_test = majorityLabel == "ничья"
                ? "ничья в учебном составе: постоянный ответ даёт 2 из 4 при любом выборе"
                : $"постоянный ответ '{majorityLabel}' даёт 2 из 4",
            answers_at_or_above_floor = arm.Dev.Concat(arm.Test).Count(answer => answer.Confidence >= ConfidenceFloor),
            answers_below_floor = arm.Dev.Concat(arm.Test).Count(answer => answer.Confidence < ConfidenceFloor),
            knowledge_edge_warnings = arm.Dev.Concat(arm.Test).Count(answer => answer.Warnings.Length > 0),
            accuracy_before_training = "нет обученной единицы"
        };
    }

    // The composition of the different words of the training part of the arm.
    private static string[] TrainWords(ArmOutcome arm)
    {
        // The text of the training rows is split by spaces, the punctuation is removed by the normalization.
        return arm.MaterialLedger.Entries
            .Where(entry => entry.Split == SplitMaterializer.TrainSplit)
            .SelectMany(entry => FrozenFamilyPool.Normalize(entry.Content).Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Distinct()
            .OrderBy(word => word)
            .ToArray();
    }
}
