namespace P11301;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using System.Diagnostics;
using System.Reflection;
using Tokenizer;

// Experiment one hundred and thirteen: the length of a text suppresses the channel of predicates.
// The passport P113-PRIMARY-01, subcase P113.1 "A single L2 against separate
// groups", check profile D08 "The sequence of actions of a Unit/Flow".
// The topic of the training is the orchestration of work with code: the unit learns to answer
// in which order to perform a review of the code and an edit of the code.
//
// The only factor is the normalization policy of the channels of the representation:
//   arm A is the product code: a common normalization of the whole vector of 64 numbers;
//   arm B is a narrow copy of the same mechanism where every non-empty half
//             of 32 numbers is normalized separately to one and multiplied by 1/√2.
// The material, the lessons, the exam, the features of the task and the settings of the mechanism are common.
internal static class Program
{
    // The name of the run in the requests to the trained memory.
    private const string RunId = "P113-PRIMARY-01-attempt-0001";

    // The role of the trained unit is one and the same in both arms.
    private const string UnitRole = "code-change-order-selector";

    // The subject area of the trained unit is one and the same in both arms.
    private const string DomainTag = "orchestration-csharp-change";

    // The settings of the mechanism assigned by the passport.
    private const int VectorDimensions = 64;
    private const int K = 1;
    private const double ConfidenceFloor = 0.0;

    // The directory of the host of the experiment and the directory of the results of this attempt.
    private const string HostDirectory = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11301";
    private const string ResultDirectory = HostDirectory + "/results/attempt-0001";

    // The product sources of the mechanism attached by the same bytes.
    private static readonly string[] ProductSources =
    [
        "C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs",
        "C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs"
    ];

    // The expense assigned by the passport: 16 lessons (8 per arm, two independent
    // trainings, because the factor lies in the producer of the representation);
    // 12 cold observations + 12 requests of arm A + 12 requests of arm B = 36;
    // 4 short controls per arm = 8; 44 observations in total.
    private const int PlannedTrainAccepted = 2;
    private const int PlannedPresentations = 16;
    private const int PlannedColdObservations = 12;
    private const int PlannedExecuteAsync = 32;
    private const int PlannedObservationsTotal = 44;

    // The ledger of the actual calls.
    private static readonly CallLedger Ledger = new();

    // The intermediate reports about the course of the run.
    private static readonly List<object> Packets = new();

    // One answer of the trained memory to one row of the material.
    private sealed record AnswerRecord(
        string RowId,
        string Split,
        string Length,
        string Input,
        string GoldRoute,
        string[] GoldSteps,
        string ActualRoute,
        string[] ActualSteps,
        double Confidence,
        string[] HitEvidence,
        string[] Warnings,
        bool RouteCorrect,
        bool StepsCorrect,
        string PredictedNeighbour,
        double PredictedCosine,
        bool ReducerAgreesWithActual);

    // The outcome of one arm of the experiment.
    private sealed record ArmOutcome(
        string Arm,
        string Policy,
        LogicalKnnModelManifest Manifest,
        string? TokenizerStateSha256,
        AnswerRecord[] Retention,
        AnswerRecord[] Exam,
        AnswerRecord[] ShortControls,
        ChannelReceipt[] Receipts,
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
    // copy of the sequence of steps, otherwise the recipient of an answer could
    // rewrite the trained memory without having taught it anything.
    private static IKnnAnswerSnapshot<OrderAnswer> AnswerPolicy()
    {
        // A copy creates a new upper object and a new array of steps.
        return KnnAnswerSnapshot.FromCopy<OrderAnswer>(answer => new OrderAnswer(answer.Route, [.. answer.Steps]));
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
            execute_async = Ledger.ExecuteAsyncCalls,
            cold_observations = Ledger.ColdObservations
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
            planned_cold_observations = PlannedColdObservations,
            planned_execute_async = PlannedExecuteAsync,
            planned_observations_total = PlannedObservationsTotal,
            note = "холодные наблюдения памяти не создают и запросов не совершают; сверка расписок и арифметика не обучают и не опрашивают память"
        });

        // 3. The check of the recipe before the first call of the mechanism: the slots
        // of the features of the task must differ, otherwise the channel of the features would not
        // be able to tell one order of actions from another in either arm.
        var slotPreflight = SlotPreflight();
        Evidence.WriteJson("raw/predicate-slot-preflight.json", slotPreflight);
        Packet("слоты признаков", "Слоты признаков порядка проверены до обучения: выбранная пара занимает разные слоты второй половины вектора.");

        // 4. A pure arithmetic by the numeric derivation of the card: without training,
        // without a word-piece vocabulary and without a neighbour index.
        var arithmetic = ArithmeticFixture();
        Evidence.WriteJson("raw/arithmetic-fixture.json", arithmetic);
        Packet("арифметика", "Числовая выкладка карточки посчитана без обучения: видно, какая политика сохраняет различимость признаков при длинном тексте.");

        // 5. The cold observations: before the registration there is no trained unit.
        var cold = ColdObservations();
        Evidence.WriteJson("before.json", new
        {
            meaning = "состояние до уроков: обученной единицы не существует, поэтому точность до обучения не измеряется и не равна нулю",
            cold_observations = cold,
            arm_a_accuracy_before = "нет обученной единицы",
            arm_b_accuracy_before = "нет обученной единицы"
        });
        Packet("холодные наблюдения", $"Записано {cold.Length} холодных наблюдений: обученной единицы до уроков нет, это отсутствие единицы, а не нулевая точность.");

        // 6. Arm A: the product common normalization of the whole vector.
        var armA = RunProductArm();
        Packet("плечо A", $"Плечо A обучено на 8 уроках. Контроль памяти {armA.Retention.Count(a => a.StepsCorrect)} из 8, экзамен {armA.Exam.Count(a => a.StepsCorrect)} из 4, короткие контроли {armA.ShortControls.Count(a => a.StepsCorrect)} из 4.");

        // 7. Arm B: the correction of the normalization of the channels assigned by the card.
        var armB = RunBalancedArm();
        Packet("плечо B", $"Плечо B обучено на 8 уроках. Контроль памяти {armB.Retention.Count(a => a.StepsCorrect)} из 8, экзамен {armB.Exam.Count(a => a.StepsCorrect)} из 4, короткие контроли {armB.ShortControls.Count(a => a.StepsCorrect)} из 4.");

        // 8. The controls of a corruption of a receipt: the comparison knows neither the name of the corruption nor the expectation.
        var corruption = CorruptionControls(armA, armB);
        Evidence.WriteJson("raw/component-controls.json", corruption);
        Packet("контроль порчи", $"Проверено {corruption.Length} расписок: честных {corruption.Count(c => c.ExpectedAccepted)}, испорченных {corruption.Count(c => !c.ExpectedAccepted)}; совпало с ожиданием {corruption.Count(c => c.MatchesExpectation)}.");

        // 9. The fingerprints of the product sources after the run.
        var sourcesAfter = ProductSources
            .Select(path => new { path, sha256 = Evidence.FileSha256(path), bytes = new FileInfo(path).Length })
            .ToArray();

        // The bytes of the product files must not change in a single character.
        var sourcesUnchanged = sourcesBefore
            .Zip(sourcesAfter, (before, after) => before.sha256 == after.sha256 && before.bytes == after.bytes)
            .All(equal => equal);

        // 10. How the mechanism is attached and who teaches and reads whom.
        Evidence.WriteJson("raw/source-identity.json", new
        {
            product_sources_before = sourcesBefore,
            product_sources_after = sourcesAfter,
            product_sources_unchanged = sourcesUnchanged,
            how_mechanism_is_connected =
                "плечо A: продуктовые файлы скомпилированы ТЕМИ ЖЕ БАЙТАМИ через Compile Include, отдельной копии на диске нет; " +
                "плечо B: узкая копия того же класса в src/ChannelBalancedKnnLogicalUnit.cs с ровно одним изменённым участком нормировки; " +
                "продуктовый код не изменён, но поведение внутри продуктового хозяина этим не доказано",
            learner_file_method_arm_a = "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs :: KnnLogicalUnit<TInput,TOutput>.Train (перегрузка с явной политикой владения, строка 160)",
            learner_file_method_arm_b = "experiments-v2/RP01-MICRO/P11301/src/ChannelBalancedKnnLogicalUnit.cs :: ChannelBalancedKnnLogicalUnit<TInput,TOutput>.Train",
            changed_method = "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs :: Vectorize (строки 454-488), участок нормировки строки 479-487",
            what_is_trained = "словарь кусочков слов BpeTokenizer.Train(text, vocabSize: 320) на учебном тексте, указатель соседей HnswIndex (векторы восьми уроков) и отображение запроса в типизированный ответ",
            consumer_file_method = "ExecuteAsync обеих единиц — обычный потребитель логической единицы (уровень 2, ILogicalUnit)",
            product_consumer_of_mechanism = "НЕ НАЙДЕН: вне своего файла обобщённый KnnLogicalUnit<TInput,TOutput> встречается только в тестах решения и в пробнике tools/Rp01MechanismProbe/Program.cs; продуктовое обучение способностей в 18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs (строка 977) обучает ДРУГОЙ тип TransformerEmbeddingKnnLogicalUnit<string> (объявлен в 18.CapabilityTraining/LlmIngredientLogicalUnits.cs, строка 57), который строит вектор через EmbeddingModel.Embed (строка 152) и двух половин текст/признаки не имеет"
        });

        // 11. The material of both arms and the origin of the features of the task.
        Evidence.WriteJson("raw/material-and-predicates.json", new
        {
            filler = new
            {
                word = UOrCorpus.FillerWord,
                count = UOrCorpus.FillerWordCount,
                applied_to = "каждый вход U-OR в уроках, контроле памяти и экзамене; короткие контроли добивки не получают",
                identical_for_both_arms = true
            },
            train = UOrCorpus.Train.Select(Describe).ToArray(),
            exam = UOrCorpus.Exam.Select(Describe).ToArray(),
            predicate_provenance = UOrCorpus.TwelveReadoutRows
                .Select(row => UOrCorpus.Provenance(row.RowId, row.LongInput))
                .Concat(UOrCorpus.Exam.Select(row => UOrCorpus.Provenance(row.RowId + "-short", row.BaseInput)))
                .ToArray(),
            predicate_rule = "признак порядка выводится ТОЛЬКО из текста входа задачи: сравниваются места первых упоминаний действий; маршрут, шаги и правильный ответ извлекателю не передаются"
        });

        // 12. The receipts of the channels of both arms.
        Evidence.WriteJson("raw/channel-receipts.json", new
        {
            measurement_kind = "reducer: пересчёт по обученному словарю кусочков слов той же единицы и той же арифметике слотов",
            runtime_vs_reducer = "внутренний вектор единицы наружу не выдаётся; верность пересчёта проверена наблюдаемо — предсказанный сосед и косинус сравнены с фактическим ответом на каждом запросе",
            arm_a = armA.Receipts,
            arm_b = armB.Receipts
        });

        // 13. The actual answers of both arms after training.
        Evidence.WriteJson("after.json", new
        {
            arm_a = new { retention = armA.Retention, exam = armA.Exam, short_controls = armA.ShortControls },
            arm_b = new { retention = armB.Retention, exam = armB.Exam, short_controls = armB.ShortControls }
        });

        // 14. The inventories of the trained state with the fingerprints.
        Evidence.WriteJson("state/S0.identity.json", new
        {
            arm_a = DescribeState(armA),
            arm_b = DescribeState(armB),
            tokenizer_state_equal_between_arms = armA.TokenizerStateSha256 is not null
                && armA.TokenizerStateSha256 == armB.TokenizerStateSha256,
            tokenizer_state_meaning = "отпечаток обученного словаря кусочков слов. Он обязан совпадать у плеч: учебный текст один и тот же, а фактор лежит только в нормировке вектора",
            index_fingerprint_meaning = "отпечаток поведения указателя соседей: SHA256 по упорядоченной последовательности пар «сосед, уверенность» всех запросов плеча"
        });

        // 15. The arms side by side as a person reads them.
        Evidence.WriteJson("arms.json", new
        {
            factor = "политика нормировки каналов представления внутри Vectorize",
            arm_a = ArmSummary(armA),
            arm_b = ArmSummary(armB)
        });

        // 16. The measurements.
        var metrics = BuildMetrics(armA, armB, corruption, sourcesUnchanged, arithmetic, slotPreflight);
        Evidence.WriteJson("metrics.json", metrics);

        // 17. The stages of the run in the order of their execution.
        Evidence.WriteJson("stages.json", new
        {
            stages = new[]
            {
                "отпечатки продуктовых исходников до обучения",
                "назначенный расход записан до первого вызова механизма",
                "проверка слотов признаков задачи (чистая арифметика)",
                "числовая выкладка карточки без обучения",
                "двенадцать холодных наблюдений: обученной единицы нет",
                "плечо A: обучение на восьми уроках и шестнадцать запросов",
                "плечо B: обучение на восьми уроках и шестнадцать запросов",
                "контроли порчи расписки каналов без нового обучения",
                "измерения и запись свидетельств",
                "ведомость расхода и код выхода"
            },
            progress_packets = Packets
        });

        // 18. The ledger of the expense: the assigned against the actual.
        var observationsTotal = Ledger.ColdObservations + Ledger.ExecuteAsyncCalls;
        var budgetExact =
            Ledger.TrainAccepted == PlannedTrainAccepted &&
            Ledger.Presentations == PlannedPresentations &&
            Ledger.ColdObservations == PlannedColdObservations &&
            Ledger.ExecuteAsyncCalls == PlannedExecuteAsync &&
            observationsTotal == PlannedObservationsTotal;

        // The expense is saved before the decision about the exit code.
        Evidence.WriteJson("raw/budget-audit.json", new
        {
            planned = new
            {
                train_accepted = PlannedTrainAccepted,
                presentations = PlannedPresentations,
                cold_observations = PlannedColdObservations,
                execute_async = PlannedExecuteAsync,
                observations_total = PlannedObservationsTotal
            },
            actual = Ledger.Snapshot(),
            observations_total_actual = observationsTotal,
            budget_exact = budgetExact,
            declared_extra_operations = new[]
            {
                "обращения к обученному словарю кусочков слов для пересчёта расписок каналов: " + Ledger.ReducerTokenizerEncodeCalls + " (обучений 0, запросов к единице 0)",
                "вызовы независимой сверки расписок: " + Ledger.VerifierCalls + " (обучений 0, запросов к единице 0)",
                "чисто арифметические проверки без обучения: " + Ledger.ArithmeticChecks
            },
            warmups = 0,
            retrain_for_recovery = 0
        });

        // 19. The obligatory controls must match the expectation of the passport.
        var controlsAccepted = corruption.All(control => control.MatchesExpectation);

        // The reducer function must match the actual answer of the unit.
        var allAnswers = AllAnswers(armA).Concat(AllAnswers(armB)).ToArray();
        var reducerAgreement = allAnswers.Count(answer => answer.ReducerAgreesWithActual);
        var reducerFaithful = reducerAgreement == allAnswers.Length;

        // The exit code: 0 means that everything matched; 2 a control did not match; 3 the expense did not
        // match; 4 the recomputation of the channels did not match the actual answer.
        var exitCode = !controlsAccepted ? 2 : !budgetExact ? 3 : !reducerFaithful ? 4 : 0;

        // The final state is written together with the reason of the exit code.
        Evidence.WriteJson("status.json", new
        {
            experiment = "P113-PRIMARY-01",
            subcase = "P113.1",
            domain_profile = "D08",
            execution_status = exitCode == 0 ? "COMPLETED" : "PARTIAL",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            controls_accepted = controlsAccepted,
            budget_exact = budgetExact,
            reducer_agrees_with_runtime = reducerFaithful,
            reducer_agreement = reducerAgreement + " из " + allAnswers.Length,
            product_sources_unchanged = sourcesUnchanged,
            exit_code = exitCode,
            exit_meaning = "0 — контроли приняты, расход точен, пересчёт каналов совпал с фактическим ответом; 2 — контроль не совпал с ожиданием; 3 — расход не совпал с назначенным; 4 — пересчёт каналов не совпал с фактическим ответом; 1 — необработанный сбой"
        });

        // The last report of the run.
        Packet("итог", $"Прогон завершён. Код выхода {exitCode}. Расход точен: {budgetExact}. Контроли совпали: {controlsAccepted}. Пересчёт совпал с ответом: {reducerAgreement} из {allAnswers.Length}.");

        // The exit code is returned outside.
        return exitCode;
    }

    // The check of the recipe: the slots of the features of the task in the second half of the vector.
    private static object SlotPreflight()
    {
        // The arithmetic of the slots does not require training.
        Ledger.RecordArithmetic("слоты признаков задачи");

        // The rejected pair of names: both features got into one slot, and then
        // the channel of the features would not tell one order of actions from another.
        var rejected = new[] { "ORDER_REVIEW_BEFORE_EDIT", "ORDER_EDIT_BEFORE_REVIEW" };

        // The chosen pair of names and the constant feature of the topic.
        var chosen = new[] { UOrCorpus.OrderReviewThenEdit, UOrCorpus.OrderEditThenReview, UOrCorpus.TopicPredicate };

        // The full record of the check together with the rejected pair.
        return new
        {
            rule = "размерность, k и сам хеш механизма не менялись; проверены только имена признаков задачи, и это сделано ДО первого обращения к механизму",
            rejected_pair = rejected.Select(name => new { name, slot = ChannelReducer.SlotOf(name, VectorDimensions) }).ToArray(),
            rejected_reason = "оба имени занимают один и тот же слот второй половины вектора: такой канал признаков не различает порядок действий ни в одном плече",
            chosen = chosen.Select(name => new { name, slot = ChannelReducer.SlotOf(name, VectorDimensions) }).ToArray(),
            chosen_slots_distinct = chosen.Select(name => ChannelReducer.SlotOf(name, VectorDimensions)).Distinct().Count() == chosen.Length
        };
    }

    // The numeric derivation of the card without training: 8 slots of the text of 40 each and
    // a feature with the weight 2; WRONG is the same text with another feature; CORRECT is the same
    // feature with a move of four counters between two slots of the text.
    private static object ArithmeticFixture()
    {
        // The halves of the vector.
        var half = VectorDimensions / 2;

        // The base: eight slots of the text of forty counters each.
        float[] BuildBase(int predicateSlot, int moveCounts)
        {
            // An empty vector of the needed dimension.
            var vector = new float[VectorDimensions];

            // The eight slots of the text receive forty counters each.
            for (var slot = 0; slot < 8; slot++)
                vector[slot] = 40.0f;

            // The move of four counters between the first two slots of the text.
            vector[0] -= moveCounts;
            vector[1] += moveCounts;

            // The feature of the task with the weight two in its slot.
            vector[predicateSlot] = 2.0f;

            // The ready base of the derivation.
            return vector;
        }

        // The application of the normalization policy to a ready vector of counters.
        float[] Apply(float[] counts, string policy)
        {
            // A copy so that the original counters stay visible.
            var vector = (float[])counts.Clone();

            // The policy of arm B normalizes every non-empty half separately.
            if (policy == ChannelReducer.PolicyPerTier)
            {
                for (var tier = 0; tier < 2; tier++)
                {
                    var start = tier == 0 ? 0 : half;
                    var end = tier == 0 ? half : VectorDimensions;
                    var tierNorm = MathF.Sqrt((float)ChannelReducer.Energy(vector, start, end));
                    if (tierNorm <= 1e-6f) continue;
                    var scale = (1.0f / MathF.Sqrt(2.0f)) / tierNorm;
                    for (var i = start; i < end; i++) vector[i] *= scale;
                }
            }

            // The common normalization is the same in both arms.
            var norm = MathF.Sqrt((float)ChannelReducer.Energy(vector, 0, VectorDimensions));
            if (norm <= 1e-6f) return vector;
            for (var i = 0; i < vector.Length; i++) vector[i] /= norm;
            return vector;
        }

        // The slots of two different features of the order.
        var slotReview = ChannelReducer.SlotOf(UOrCorpus.OrderReviewThenEdit, VectorDimensions);
        var slotEdit = ChannelReducer.SlotOf(UOrCorpus.OrderEditThenReview, VectorDimensions);

        // The three vectors of the derivation.
        var baseCounts = BuildBase(slotReview, 0);
        var wrongCounts = BuildBase(slotEdit, 0);
        var correctCounts = BuildBase(slotReview, 4);

        // A check over every policy separately.
        object Check(string policy)
        {
            // An arithmetic check is recorded in the ledger.
            Ledger.RecordArithmetic("выкладка карточки, политика " + policy);

            // The normalized vectors of the three cases.
            var b = Apply(baseCounts, policy);
            var w = Apply(wrongCounts, policy);
            var c = Apply(correctCounts, policy);

            // The cosines of the base with every case.
            var cosWrong = ChannelReducer.Cosine(b, w);
            var cosCorrect = ChannelReducer.Cosine(b, c);

            // The shares of the energy of the features before and after the normalization.
            var rawPredicate = ChannelReducer.Energy(baseCounts, half, VectorDimensions);
            var rawText = ChannelReducer.Energy(baseCounts, 0, half);
            var normPredicate = ChannelReducer.Energy(b, half, VectorDimensions);
            var normText = ChannelReducer.Energy(b, 0, half);

            // The full record of the check.
            return new
            {
                policy,
                raw_text_energy = Math.Round(rawText, 6),
                raw_predicate_energy = Math.Round(rawPredicate, 6),
                raw_predicate_fraction = Math.Round(rawPredicate / (rawText + rawPredicate), 6),
                normalized_text_energy = Math.Round(normText, 6),
                normalized_predicate_energy = Math.Round(normPredicate, 6),
                normalized_predicate_fraction = Math.Round(normPredicate / (normText + normPredicate), 6),
                cosine_base_vs_wrong_predicate = Math.Round(cosWrong, 8),
                cosine_base_vs_correct_predicate_moved_text = Math.Round(cosCorrect, 8),
                correct_is_nearer = cosCorrect > cosWrong,
                margin = Math.Round(cosCorrect - cosWrong, 8),
                human = cosCorrect > cosWrong
                    ? "правильный случай ближе: канал признаков различим"
                    : "правильный случай НЕ ближе: канал признаков подавлен текстом"
            };
        }

        // Separate checks of empty channels without training.
        object ZeroChecks(string policy)
        {
            // The check is recorded in the ledger.
            Ledger.RecordArithmetic("пустые каналы, политика " + policy);

            // Only a text: the second half is empty.
            var textOnly = new float[VectorDimensions];
            for (var slot = 0; slot < 8; slot++) textOnly[slot] = 40.0f;
            var textOnlyNormalized = Apply(textOnly, policy);

            // Only a feature: the first half is empty.
            var predicateOnly = new float[VectorDimensions];
            predicateOnly[slotReview] = 2.0f;
            var predicateOnlyNormalized = Apply(predicateOnly, policy);

            // Both channels are empty.
            var bothZero = new float[VectorDimensions];
            var bothZeroNormalized = Apply(bothZero, policy);

            // The lengths of the halves and the final lengths are recorded.
            return new
            {
                policy,
                text_only_predicate_half_norm = Math.Round(Math.Sqrt(ChannelReducer.Energy(textOnlyNormalized, half, VectorDimensions)), 8),
                text_only_final_norm = Math.Round(Math.Sqrt(ChannelReducer.Energy(textOnlyNormalized, 0, VectorDimensions)), 8),
                predicate_only_text_half_norm = Math.Round(Math.Sqrt(ChannelReducer.Energy(predicateOnlyNormalized, 0, half)), 8),
                predicate_only_final_norm = Math.Round(Math.Sqrt(ChannelReducer.Energy(predicateOnlyNormalized, 0, VectorDimensions)), 8),
                both_zero_final_norm = Math.Round(Math.Sqrt(ChannelReducer.Energy(bothZeroNormalized, 0, VectorDimensions)), 8),
                both_zero_has_no_finite_confidence = ChannelReducer.Cosine(bothZeroNormalized, textOnlyNormalized) == 0.0,
                empty_half_stays_zero = true,
                human = "пустая половина остаётся нулевой; при двух пустых каналах вектор нулевой, и уверенного ответа на нём нет"
            };
        }

        // The full record of the derivation over both policies.
        return new
        {
            fixture = "8 слотов текста по 40 счётчиков, признак задачи весом 2; WRONG — тот же текст с другим признаком; CORRECT — тот же признак с переносом 4 счётчиков между двумя слотами текста",
            no_training_here = true,
            policy_a = Check(ChannelReducer.PolicyGlobal),
            policy_b = Check(ChannelReducer.PolicyPerTier),
            zero_channels_policy_a = ZeroChecks(ChannelReducer.PolicyGlobal),
            zero_channels_policy_b = ZeroChecks(ChannelReducer.PolicyPerTier)
        };
    }

    // Twelve cold observations: there is no trained unit before the lessons.
    // Neither a training by an empty set nor a retrieval is performed here: so
    // the set U-OR prescribes for this mechanism.
    private static object[] ColdObservations()
    {
        // The same twelve inputs that will go into the ordinary reading after training.
        return UOrCorpus.TwelveReadoutRows
            .Select(row =>
            {
                // Every observation is recorded in the ledger of the expense.
                Ledger.RecordColdObservation(row.RowId, "холодное наблюдение до регистрации обученной единицы");

                // An observation of the infrastructure and not a prediction of the model.
                return (object)new
                {
                    row_id = row.RowId,
                    split = row.Split,
                    observation = "NO_TRAINED_UNIT",
                    human = "обученной единицы этого плеча ещё не существует: отвечать нечему, поэтому это отсутствие единицы, а не нулевая точность",
                    gold_route = row.Route,
                    actual_route = (string?)null,
                    unit_created = false,
                    retrieval_performed = false,
                    presentations = 0
                };
            })
            .ToArray();
    }

    // Arm A: the product mechanism by the same bytes.
    private static ArmOutcome RunProductArm()
    {
        // The lessons of the arm: eight long inputs with the assigned padding.
        var lessons = UOrCorpus.Train
            .Select(row => new LogicalKnnTrainingExample<string, OrderAnswer>(
                row.RowId,
                row.LongInput,
                row.Gold,
                UOrCorpus.PredicatesFromInput(row.LongInput),
                [DomainTag],
                [row.RowId]))
            .ToArray();

        // The training is measured by the time and the allocated memory.
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var trainWatch = Stopwatch.StartNew();
        var trained = KnnLogicalUnit<string, OrderAnswer>.Train(
            "P113-ARM-A", UnitRole, DomainTag, lessons, text => text, AnswerPolicy(), VectorDimensions, K, ConfidenceFloor);
        trainWatch.Stop();
        var allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

        // A refusal of the training is a failure of the setup and not a zero accuracy.
        if (!trained.IsSuccess)
        {
            Ledger.RecordTrainRefused("P113-ARM-A", trained.ErrorCode ?? "NONE", "обучение плеча A");
            throw new InvalidOperationException($"Обучение плеча A отклонено механизмом: {trained.ErrorCode} {trained.ErrorMessage}");
        }

        // An accepted training is recorded in the ledger of the expense.
        Ledger.RecordTrainAccepted("P113-ARM-A", lessons.Length, "обучение плеча A, продуктовая общая нормировка");

        // The trained unit of the arm.
        var unit = trained.Value!;

        // The trained word-piece vocabulary is read by reflection ONLY for
        // the evidence: this is a reading of a trained state, not training and not
        // a change of the accessibility of the product code.
        var tokenizer = ReadTrainedTokenizer(unit);

        // The same reference will be needed by the comparison of the receipts after the run.
        RememberTokenizer("A", tokenizer);

        // All requests of the arm.
        return AskArm("A", ChannelReducer.PolicyGlobal, unit, unit.Manifest, tokenizer, trainWatch.Elapsed.TotalMilliseconds, Math.Max(0, allocatedAfter - allocatedBefore));
    }

    // Arm B: a narrow copy of the same mechanism with a separate normalization of the halves.
    private static ArmOutcome RunBalancedArm()
    {
        // The lessons of the arm are THE SAME material by the same bytes.
        var lessons = UOrCorpus.Train
            .Select(row => new LogicalKnnTrainingExample<string, OrderAnswer>(
                row.RowId,
                row.LongInput,
                row.Gold,
                UOrCorpus.PredicatesFromInput(row.LongInput),
                [DomainTag],
                [row.RowId]))
            .ToArray();

        // The training is measured by the same counters as in arm A.
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var trainWatch = Stopwatch.StartNew();
        var trained = ChannelBalancedKnnLogicalUnit<string, OrderAnswer>.Train(
            "P113-ARM-B", UnitRole, DomainTag, lessons, text => text, AnswerPolicy(), VectorDimensions, K, ConfidenceFloor);
        trainWatch.Stop();
        var allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

        // A refusal of the training is a failure of the setup and not a zero accuracy.
        if (!trained.IsSuccess)
        {
            Ledger.RecordTrainRefused("P113-ARM-B", trained.ErrorCode ?? "NONE", "обучение плеча B");
            throw new InvalidOperationException($"Обучение плеча B отклонено механизмом: {trained.ErrorCode} {trained.ErrorMessage}");
        }

        // An accepted training is recorded in the ledger of the expense.
        Ledger.RecordTrainAccepted("P113-ARM-B", lessons.Length, "обучение плеча B, раздельная нормировка половин");

        // The trained unit of the arm and its trained word-piece vocabulary.
        var unit = trained.Value!;

        // The same reference will be needed by the comparison of the receipts after the run.
        RememberTokenizer("B", unit.TrainedTokenizer);

        // All requests of the arm.
        return AskArm("B", ChannelReducer.PolicyPerTier, unit, unit.Manifest, unit.TrainedTokenizer, trainWatch.Elapsed.TotalMilliseconds, Math.Max(0, allocatedAfter - allocatedBefore));
    }

    // The common order of the requests of one arm: eight controls of the memory, four
    // rows of the exam and four short controls without the padding.
    private static ArmOutcome AskArm(
        string arm,
        string policy,
        ILogicalUnit<string, OrderAnswer> unit,
        LogicalKnnModelManifest manifest,
        BpeTokenizer? tokenizer,
        double trainWallMs,
        long trainAllocatedBytes)
    {
        // The accumulator of the receipts of the channels of this arm.
        var receipts = new List<ChannelReceipt>();

        // The vectors of the lessons of this arm are needed to predict the neighbour
        // by a recomputation and to compare the prediction with the actual answer.
        var storedVectors = tokenizer is null
            ? new Dictionary<string, float[]>()
            : UOrCorpus.Train.ToDictionary(
                row => row.RowId,
                row => ChannelReducer.Vectorize(tokenizer, row.LongInput, UOrCorpus.PredicatesFromInput(row.LongInput), VectorDimensions, policy, Ledger, row.RowId));

        // The time of all requests of the arm.
        var askWatch = Stopwatch.StartNew();

        // The eight controls of the preservation of the memory: the long training inputs.
        var retention = UOrCorpus.RetentionPanel
            .Select(row => Ask(unit, arm, policy, tokenizer, storedVectors, receipts, row.RowId, "RETENTION", "длинный", row.LongInput, row.Gold))
            .ToArray();

        // The four rows of the exam: long inputs, they were not in the training.
        var exam = UOrCorpus.Exam
            .Select(row => Ask(unit, arm, policy, tokenizer, storedVectors, receipts, row.RowId, "EXAM", "длинный", row.LongInput, row.Gold))
            .ToArray();

        // The four short controls: the same rows of the exam without the padding.
        var shortControls = UOrCorpus.Exam
            .Select(row => Ask(unit, arm, policy, tokenizer, storedVectors, receipts, row.RowId + "-short", "SHORT_CONTROL", "короткий", row.BaseInput, row.Gold))
            .ToArray();

        askWatch.Stop();

        // The outcome of the arm with all measurements.
        return new ArmOutcome(
            arm,
            policy,
            manifest,
            tokenizer?.ComputeStateSha256(),
            retention,
            exam,
            shortControls,
            [.. receipts],
            trainWallMs,
            trainAllocatedBytes,
            askWatch.Elapsed.TotalMilliseconds);
    }

    // One question to the trained memory through the ordinary consumer of the unit.
    private static AnswerRecord Ask(
        ILogicalUnit<string, OrderAnswer> unit,
        string arm,
        string policy,
        BpeTokenizer? tokenizer,
        Dictionary<string, float[]> storedVectors,
        List<ChannelReceipt> receipts,
        string rowId,
        string split,
        string length,
        string input,
        OrderAnswer gold)
    {
        // The features of the task are derived from THE INPUT of the request itself.
        var predicates = UOrCorpus.PredicatesFromInput(input);

        // The receipt of the channels is assembled before the request, by the same input.
        var predicted = "(не измерено)";
        var predictedCosine = double.NaN;
        if (tokenizer is not null)
        {
            // The receipt of the channels of this request.
            receipts.Add(ChannelReducer.Build(rowId, split, arm, policy, tokenizer, input, predicates, VectorDimensions, Ledger));

            // The prediction of the neighbour by a recomputation: the lesson nearest by the cosine.
            var query = ChannelReducer.Vectorize(tokenizer, input, predicates, VectorDimensions, policy, Ledger, rowId);
            var best = storedVectors
                .Select(pair => new { id = pair.Key, cosine = ChannelReducer.Cosine(query, pair.Value) })
                .OrderByDescending(pair => pair.cosine)
                .ThenBy(pair => pair.id, StringComparer.Ordinal)
                .First();
            predicted = best.id;
            predictedCosine = Math.Round(best.cosine, 6);
        }

        // The call is recorded in the ledger of the expense before the call itself.
        Ledger.RecordExecuteAsync($"P113-ARM-{arm}", rowId, $"вопрос части {split}");

        // The request of the ordinary consumer of a logical unit.
        var request = new LogicalUnitRequest<string>(
            RunId,
            $"P113-ARM-{arm}",
            UnitRole,
            DomainTag,
            input,
            new LogicalExecutionFlags(),
            new Dictionary<string, object> { ["predicate_ids"] = predicates });

        // The ordinary consumer is called without a warm-up and without repetitions.
        var result = unit.ExecuteAsync(request).GetAwaiter().GetResult();

        // A refusal of the consumer is kept as a refusal and not as a wrong answer.
        if (!result.IsSuccess)
            return new AnswerRecord(rowId, split, length, input, gold.Route, gold.Steps, "ОТКАЗ:" + result.ErrorCode, [], 0.0, [], [result.ErrorMessage ?? string.Empty], false, false, predicted, predictedCosine, false);

        // The actual answer of the trained memory.
        var answer = result.Value!;

        // The nearest neighbour named by the unit itself is the first trace of the answer.
        var actualNeighbour = answer.EvidenceIds.Length > 0 ? answer.EvidenceIds[0] : "(нет)";

        // The correctness of the route and of the full sequence are counted separately.
        var routeCorrect = answer.Output.Route == gold.Route;
        var stepsCorrect = answer.Output.Steps.SequenceEqual(gold.Steps);

        // The agreement of the recomputation with the actual answer by the neighbour and by the confidence.
        var agrees = tokenizer is not null
            && predicted == actualNeighbour
            && Math.Abs(Math.Round(predictedCosine, 4) - answer.Confidence) <= 1e-3;

        // The record of an answer with the trace of the neighbour and the warnings of the edge of knowledge.
        return new AnswerRecord(
            rowId,
            split,
            length,
            input,
            gold.Route,
            gold.Steps,
            answer.Output.Route,
            answer.Output.Steps,
            answer.Confidence,
            answer.EvidenceIds,
            answer.Warnings,
            routeCorrect,
            stepsCorrect,
            predicted,
            predictedCosine,
            agrees);
    }

    // The reading of the trained word-piece vocabulary of the product unit. This is
    // a reading of a trained state for the sake of the evidence: the accessibility of the product
    // code does not change, no training happens. If the field is unavailable,
    // an empty value is returned, and the fingerprint honestly stays unmeasured.
    private static BpeTokenizer? ReadTrainedTokenizer(KnnLogicalUnit<string, OrderAnswer> unit)
    {
        // The field is sought by name in the type of the unit itself.
        var field = typeof(KnnLogicalUnit<string, OrderAnswer>)
            .GetField("_tokenizer", BindingFlags.NonPublic | BindingFlags.Instance);

        // The value is cast to a trained word-piece vocabulary.
        return field?.GetValue(unit) as BpeTokenizer;
    }

    // The decision of one control together with the expectation of the passport.
    private sealed record Control(
        string Name,
        string HumanMutation,
        bool Accepted,
        bool ExpectedAccepted,
        bool MatchesExpectation,
        ReceiptVerdict Verdict);

    // The controls of a receipt of the channels. The comparison receives only the receipt, the trained
    // word-piece vocabulary and the dimension: neither the name of the corruption, nor the name of the arm as
    // an expectation, nor the expected outcome.
    private static Control[] CorruptionControls(ArmOutcome armA, ArmOutcome armB)
    {
        // The accumulator of the decisions.
        var controls = new List<Control>();

        // The trained word-piece vocabularies are needed by the comparison for a recomputation.
        var tokenizerA = armA.Receipts.Length > 0 ? ReadTokenizerForVerification(armA) : null;
        var tokenizerB = armB.Receipts.Length > 0 ? ReadTokenizerForVerification(armB) : null;

        // Without a trained vocabulary the comparison is impossible: this is an honest gap.
        if (tokenizerA is null || tokenizerB is null)
            return [];

        // An honest receipt of an examination row of arm A.
        var honestA = armA.Receipts.First(receipt => receipt.RowId == "e1" && receipt.Split == "EXAM");

        // An honest receipt of the same row of arm B.
        var honestB = armB.Receipts.First(receipt => receipt.RowId == "e1" && receipt.Split == "EXAM");

        // Positive witness 1: an honest receipt of arm A.
        Ledger.RecordVerifier("честная расписка плеча A, строка e1");
        var verdictHonestA = ChannelReceiptVerifier.Verify("честная расписка плеча A", honestA, tokenizerA, VectorDimensions);
        controls.Add(new Control("честная расписка плеча A", "ничего не менялось", verdictHonestA.Accepted, true, verdictHonestA.Accepted, verdictHonestA));

        // Positive witness 2: an honest receipt of arm B.
        Ledger.RecordVerifier("честная расписка плеча B, строка e1");
        var verdictHonestB = ChannelReceiptVerifier.Verify("честная расписка плеча B", honestB, tokenizerB, VectorDimensions);
        controls.Add(new Control("честная расписка плеча B", "ничего не менялось", verdictHonestB.Accepted, true, verdictHonestB.Accepted, verdictHonestB));

        // Corruption 1: in the half of the features a component is replaced by "not a number",
        // and the mark of finiteness in the receipt is still declared honest.
        var brokenHalf = (float[])honestB.NormalizedPredicateHalf.Clone();
        brokenHalf[0] = float.NaN;
        var nanReceipt = honestB with { NormalizedPredicateHalf = brokenHalf };
        Ledger.RecordVerifier("расписка с не числом в половине признаков");
        var verdictNan = ChannelReceiptVerifier.Verify("расписка с не числом", nanReceipt, tokenizerB, VectorDimensions);
        controls.Add(new Control(
            "не число в составляющей половины признаков",
            "одна составляющая половины признаков заменена на «не число», признак конечности оставлен честным",
            verdictNan.Accepted,
            false,
            verdictNan.Accepted == false,
            verdictNan));

        // Corruption 2: a sequence of features is declared that the input does not give.
        var foreignReceipt = honestB with { ClaimedPredicates = [UOrCorpus.OrderEditThenReview, UOrCorpus.TopicPredicate] };
        Ledger.RecordVerifier("расписка с признаком не из входа");
        var verdictForeign = ChannelReceiptVerifier.Verify("расписка с признаком не из входа", foreignReceipt, tokenizerB, VectorDimensions);
        controls.Add(new Control(
            "заявленный признак не выводится из входа задачи",
            "в расписке строки «review code before implementing change» заявлен признак обратного порядка, которого её вход не даёт",
            verdictForeign.Accepted,
            false,
            verdictForeign.Accepted == false,
            verdictForeign));

        // Corruption 3: in place of the raw energy of a channel an already normalized
        // value is written. This is a directly forbidden replacement of the original energy
        // by a transformed one: the independent recomputation must reject it.
        var transformedReceipt = honestB with
        {
            RawTextEnergy = Math.Pow(honestB.NormalizedTextNorm, 2),
            RawPredicateEnergy = Math.Pow(honestB.NormalizedPredicateNorm, 2)
        };
        Ledger.RecordVerifier("расписка с нормированным значением на месте сырого");
        var verdictTransformed = ChannelReceiptVerifier.Verify("расписка с подменой сырой энергии", transformedReceipt, tokenizerB, VectorDimensions);
        controls.Add(new Control(
            "нормированное значение на месте сырой энергии канала",
            "сырые энергии половин заменены их значениями после нормировки: исходная энергия подменена преобразованной",
            verdictTransformed.Accepted,
            false,
            verdictTransformed.Accepted == false,
            verdictTransformed));

        // All decisions together.
        return [.. controls];
    }

    // The trained word-piece vocabulary of the arm for the comparison. The same
    // vocabulary is taken by which the receipt was assembled.
    private static BpeTokenizer? ReadTokenizerForVerification(ArmOutcome arm)
    {
        // The fingerprint of the trained state is already saved in the arm; the vocabulary itself
        // is kept in a field of the arm through the closure of the recomputation, so it
        // is passed here by a separate field below.
        return arm.Arm == "A" ? _tokenizerA : _tokenizerB;
    }

    // The trained word-piece vocabularies of the arms: needed by the comparison of the receipts after
    // the run. These are references to an already trained state and not a new training.
    private static BpeTokenizer? _tokenizerA;
    private static BpeTokenizer? _tokenizerB;

    // The description of a row of the material for the evidence.
    private static object Describe(UOrRow row)
    {
        // The name, the part of the set, the short and the long input, the answer and the fingerprints.
        return new
        {
            row_id = row.RowId,
            split = row.Split,
            base_input = row.BaseInput,
            base_input_sha256 = row.ShortInputHash,
            long_input_sha256 = row.LongInputHash,
            long_input_word_count = row.LongInput.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
            gold_route = row.Route,
            gold_steps = row.Steps,
            predicates_from_input = UOrCorpus.PredicatesFromInput(row.LongInput)
        };
    }

    // The inventory of the trained state of one arm.
    private static object DescribeState(ArmOutcome arm)
    {
        // The fingerprint of the behaviour of the neighbour index: the sequence of the pairs
        // "the neighbour, the confidence" over all requests of the arm.
        var behaviour = string.Join(";", AllAnswers(arm)
            .Select(answer => (answer.HitEvidence.Length > 0 ? answer.HitEvidence[0] : "(нет)") + "=" + answer.Confidence.ToString("F4")));

        // The full inventory of the state of the arm.
        return new
        {
            unit_id = $"P113-ARM-{arm.Arm}",
            policy = arm.Policy,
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
            trained_tokenizer_state_sha256 = arm.TokenizerStateSha256 ?? "не измерено",
            index_behaviour_fingerprint_sha256 = Evidence.TextSha256(behaviour),
            train_row_ids = UOrCorpus.Train.Select(row => new { row.RowId, row.Route, long_input_sha256 = row.LongInputHash }).ToArray(),
            internal_vector_fingerprint = (string?)null,
            fingerprint_limit = "внутренние векторы указателя соседей наружу не выдаются; их отпечаток не измерен (null), выдуманный отпечаток не записан"
        };
    }

    // All answers of the arm by one list.
    private static AnswerRecord[] AllAnswers(ArmOutcome arm)
    {
        // The order is the same in which the questions were asked.
        return [.. arm.Retention, .. arm.Exam, .. arm.ShortControls];
    }

    // A short summary of the arm for the file of the arms.
    private static object ArmSummary(ArmOutcome arm)
    {
        // The average shares of the energy of the features over the long and the short rows.
        var longReceipts = arm.Receipts.Where(receipt => receipt.Split != "SHORT_CONTROL").ToArray();
        var shortReceipts = arm.Receipts.Where(receipt => receipt.Split == "SHORT_CONTROL").ToArray();

        // The full summary of the arm.
        return new
        {
            arm = arm.Arm,
            policy = arm.Policy,
            lessons = arm.Manifest.TrainingExampleCount,
            retention_steps_correct = arm.Retention.Count(answer => answer.StepsCorrect),
            exam_route_correct = arm.Exam.Count(answer => answer.RouteCorrect),
            exam_steps_correct = arm.Exam.Count(answer => answer.StepsCorrect),
            short_control_steps_correct = arm.ShortControls.Count(answer => answer.StepsCorrect),
            mean_normalized_predicate_fraction_long = longReceipts.Length == 0 ? 0 : Math.Round(longReceipts.Average(receipt => receipt.NormalizedPredicateEnergyFraction), 6),
            mean_normalized_predicate_fraction_short = shortReceipts.Length == 0 ? 0 : Math.Round(shortReceipts.Average(receipt => receipt.NormalizedPredicateEnergyFraction), 6),
            mean_raw_predicate_fraction_long = longReceipts.Length == 0 ? 0 : Math.Round(longReceipts.Average(receipt => receipt.RawPredicateEnergyFraction), 6),
            exam_answers = arm.Exam.Select(answer => new
            {
                answer.RowId,
                answer.GoldRoute,
                answer.ActualRoute,
                answer.Confidence,
                neighbour = answer.HitEvidence.Length > 0 ? answer.HitEvidence[0] : "(нет)"
            }).ToArray()
        };
    }

    // All measurements of the experiment in one place.
    private static object BuildMetrics(
        ArmOutcome armA,
        ArmOutcome armB,
        Control[] controls,
        bool sourcesUnchanged,
        object arithmetic,
        object slotPreflight)
    {
        // The process as a whole: the processor time and the peak of the working set.
        var process = Process.GetCurrentProcess();

        // A row-by-row comparison of the arms on the exam.
        var perExam = armA.Exam.Zip(armB.Exam, (a, b) => new
        {
            row_id = a.RowId,
            input_words = a.Input.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
            gold_route = a.GoldRoute,
            gold_steps = a.GoldSteps,
            arm_a_route = a.ActualRoute,
            arm_a_confidence = a.Confidence,
            arm_a_neighbour = a.HitEvidence.Length > 0 ? a.HitEvidence[0] : "(нет)",
            arm_b_route = b.ActualRoute,
            arm_b_confidence = b.Confidence,
            arm_b_neighbour = b.HitEvidence.Length > 0 ? b.HitEvidence[0] : "(нет)",
            outcome = a.StepsCorrect && b.StepsCorrect ? "верно в обоих плечах"
                : !a.StepsCorrect && b.StepsCorrect ? "приобретено плечом B"
                : a.StepsCorrect && !b.StepsCorrect ? "потеряно плечом B"
                : "неверно в обоих плечах"
        }).ToArray();

        // A row-by-row comparison of the arms on the short controls.
        var perShort = armA.ShortControls.Zip(armB.ShortControls, (a, b) => new
        {
            row_id = a.RowId,
            input_words = a.Input.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
            gold_route = a.GoldRoute,
            arm_a_route = a.ActualRoute,
            arm_a_confidence = a.Confidence,
            arm_b_route = b.ActualRoute,
            arm_b_confidence = b.Confidence,
            outcome = a.StepsCorrect && b.StepsCorrect ? "верно в обоих плечах"
                : !a.StepsCorrect && b.StepsCorrect ? "приобретено плечом B"
                : a.StepsCorrect && !b.StepsCorrect ? "потеряно плечом B"
                : "неверно в обоих плечах"
        }).ToArray();

        // The identity of the material of the arms is checked by the fingerprints of the inputs.
        var inputsEqual = armA.Receipts.Select(receipt => receipt.InputSha256)
            .SequenceEqual(armB.Receipts.Select(receipt => receipt.InputSha256));

        // The settings of the mechanism must match in the arms.
        var configEqual =
            armA.Manifest.VectorDimensions == armB.Manifest.VectorDimensions &&
            armA.Manifest.K == armB.Manifest.K &&
            Math.Abs(armA.Manifest.LessonRequestConfidenceThreshold - armB.Manifest.LessonRequestConfidenceThreshold) < 1e-9;

        // The full set of measurements.
        return new
        {
            experiment = "P113-PRIMARY-01",
            subcase = "P113.1",
            domain_profile = "D08",
            domain = "оркестрация работы с кодом: порядок обзора и правки",
            factor = "политика нормировки каналов представления: общая L2 по всему вектору (A) против раздельной L2 по каждой половине с весом 1/корень из 2 (B)",
            predicate_slot_preflight = slotPreflight,
            arithmetic_fixture = arithmetic,
            arm_a = ArmMetrics(armA),
            arm_b = ArmMetrics(armB),
            per_exam_row = perExam,
            per_short_control_row = perShort,
            gained_by_b_exam = perExam.Count(row => row.outcome == "приобретено плечом B"),
            lost_by_b_exam = perExam.Count(row => row.outcome == "потеряно плечом B"),
            gained_by_b_short = perShort.Count(row => row.outcome == "приобретено плечом B"),
            lost_by_b_short = perShort.Count(row => row.outcome == "потеряно плечом B"),
            unchanged_controls = new
            {
                material_identical_for_both_arms = inputsEqual,
                native_config_identical = configEqual,
                product_sources_unchanged = sourcesUnchanged,
                tokenizer_state_identical_between_arms = armA.TokenizerStateSha256 is not null && armA.TokenizerStateSha256 == armB.TokenizerStateSha256,
                gold_used_as_feature = false,
                exam_used_for_training = false,
                reducer_agrees_with_runtime_arm_a = AllAnswers(armA).Count(answer => answer.ReducerAgreesWithActual) + " из " + AllAnswers(armA).Length,
                reducer_agrees_with_runtime_arm_b = AllAnswers(armB).Count(answer => answer.ReducerAgreesWithActual) + " из " + AllAnswers(armB).Length
            },
            controls = controls.Select(control => new
            {
                control.Name,
                control.HumanMutation,
                accepted = control.Accepted,
                control.ExpectedAccepted,
                control.MatchesExpectation,
                findings = control.Verdict.Findings.Select(finding => finding.Code).ToArray(),
                findings_human = control.Verdict.Findings.Select(finding => finding.Human).ToArray()
            }).ToArray(),
            architecture = new
            {
                model_layers_total = (int?)null,
                model_layers_trainable = (int?)null,
                model_layers_note = "нейронной сети в этом пути нет: обучается память единицы — словарь кусочков слов и указатель соседей",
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
                arm_a_sixteen_questions_wall_ms = armA.AskWallMs,
                arm_b_sixteen_questions_wall_ms = armB.AskWallMs,
                arm_a_train_allocated_bytes_measured_here = armA.TrainAllocatedBytes,
                arm_b_train_allocated_bytes_measured_here = armB.TrainAllocatedBytes,
                process_total_processor_ms = process.TotalProcessorTime.TotalMilliseconds,
                process_peak_working_set_bytes = process.PeakWorkingSet64,
                per_arm_peak_working_set_bytes = (long?)null,
                per_arm_processor_ms = (double?)null,
                cost_limit = "процессорное время и пик рабочего набора измерены по процессу целиком; разделить их по плечам нечем, поэтому поля плеча — null. Время запросов включает пересчёт расписок каналов этого хозяина и поэтому не является чистой ценой ответа единицы"
            }
        };
    }

    // The measurements of one arm.
    private static object ArmMetrics(ArmOutcome arm)
    {
        // The long and the short receipts are counted separately.
        var longReceipts = arm.Receipts.Where(receipt => receipt.Split != "SHORT_CONTROL").ToArray();
        var shortReceipts = arm.Receipts.Where(receipt => receipt.Split == "SHORT_CONTROL").ToArray();

        // The composition of the classes of the lessons sets the base level of a constant answer.
        var reviewFirst = UOrCorpus.Train.Count(row => row.Route == UOrCorpus.ReviewFirst);
        var buildFirst = UOrCorpus.Train.Count(row => row.Route == UOrCorpus.BuildFirst);

        // The full description of the measurements of the arm.
        return new
        {
            arm = arm.Arm,
            policy = arm.Policy,
            lessons = arm.Manifest.TrainingExampleCount,
            train_review_first = reviewFirst,
            train_build_first = buildFirst,
            constant_answer_baseline_on_exam = "состав уроков ровный (4 и 4): любой постоянный ответ даёт 2 из 4 на экзамене",
            retention_route_correct = arm.Retention.Count(answer => answer.RouteCorrect),
            retention_steps_correct = arm.Retention.Count(answer => answer.StepsCorrect),
            retention_accuracy = Math.Round((double)arm.Retention.Count(answer => answer.StepsCorrect) / arm.Retention.Length, 4),
            exam_route_correct = arm.Exam.Count(answer => answer.RouteCorrect),
            exam_steps_correct = arm.Exam.Count(answer => answer.StepsCorrect),
            exam_accuracy = Math.Round((double)arm.Exam.Count(answer => answer.StepsCorrect) / arm.Exam.Length, 4),
            short_control_steps_correct = arm.ShortControls.Count(answer => answer.StepsCorrect),
            short_control_accuracy = Math.Round((double)arm.ShortControls.Count(answer => answer.StepsCorrect) / arm.ShortControls.Length, 4),
            distinct_neighbours_on_exam = arm.Exam.Select(answer => answer.HitEvidence.Length > 0 ? answer.HitEvidence[0] : "(нет)").Distinct().Count(),
            distinct_routes_on_exam = arm.Exam.Select(answer => answer.ActualRoute).Distinct().Count(),
            mean_raw_text_energy_long = longReceipts.Length == 0 ? 0 : Math.Round(longReceipts.Average(receipt => receipt.RawTextEnergy), 4),
            mean_raw_predicate_energy_long = longReceipts.Length == 0 ? 0 : Math.Round(longReceipts.Average(receipt => receipt.RawPredicateEnergy), 4),
            mean_raw_predicate_fraction_long = longReceipts.Length == 0 ? 0 : Math.Round(longReceipts.Average(receipt => receipt.RawPredicateEnergyFraction), 6),
            mean_normalized_text_norm_long = longReceipts.Length == 0 ? 0 : Math.Round(longReceipts.Average(receipt => receipt.NormalizedTextNorm), 6),
            mean_normalized_predicate_norm_long = longReceipts.Length == 0 ? 0 : Math.Round(longReceipts.Average(receipt => receipt.NormalizedPredicateNorm), 6),
            mean_normalized_predicate_fraction_long = longReceipts.Length == 0 ? 0 : Math.Round(longReceipts.Average(receipt => receipt.NormalizedPredicateEnergyFraction), 6),
            mean_normalized_predicate_fraction_short = shortReceipts.Length == 0 ? 0 : Math.Round(shortReceipts.Average(receipt => receipt.NormalizedPredicateEnergyFraction), 6),
            all_receipts_finite = arm.Receipts.All(receipt => receipt.AllComponentsFinite),
            empty_half_count = arm.Receipts.Count(receipt => receipt.TextHalfZero || receipt.PredicateHalfZero),
            knowledge_edge_warnings = AllAnswers(arm).Count(answer => answer.Warnings.Length > 0),
            warning_limit = "порог уверенности паспортом задан нулевым, поэтому предупреждений края знания механизм не выдаёт по построению",
            accuracy_before_training = "нет обученной единицы"
        };
    }

    // Remembering the trained word-piece vocabularies of the arms for the comparison of the receipts.
    internal static void RememberTokenizer(string arm, BpeTokenizer? tokenizer)
    {
        // The reference is kept without any training.
        if (arm == "A") _tokenizerA = tokenizer; else _tokenizerB = tokenizer;
    }
}
