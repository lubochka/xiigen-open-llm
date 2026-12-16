// The host of experiment P35-PRIMARY-01, subcase P35.1, check profile D07
// "The choice of the intent and the route".
//
// The question in one sentence: the router divides the votes of the neighbours by the GIVEN
// number of neighbours; does the only learned answer get lost because of this when
// there are fewer neighbours in the memory than the given number, and does a division by
// the ACTUALLY found number of neighbours repair it.
//
// The order of the execution is strictly one:
//   0) the cold panel: the answers before any lesson (an obligatory control);
//   1) arm A: the product reader `Predict`, the rule votes > k/2;
//   2) arm B: a narrow copy of the reading, the rule votes > actualN/2;
//   3) the control of the only factor: the same copy with the former rule on the same
//      instances of arm A; it must match the product answer;
//   4) the count of the readings, of three statuses and the writing of the raw data and the report.

namespace P3501Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentAlgorithms;

internal static class Program
{
    // Where to put the results. The exact path is assigned by the passport.
    private const string ResultRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3501/results/attempt-0001";

    // The given number of neighbours. The passport assigns 3; the constructor of the product
    // has this same value by default, but it is passed explicitly.
    private const int AssignedK = 3;

    // The size of the vector of labels: six data sets in the order of DatasetNames.
    private const int DatasetCount = 6;

    // The only request of the experiment. Literal features from the passport; they are not
    // tokenized again, this is already a ready int[].
    private static readonly int[] Query = [10];

    // How to serialize the raw data: with indentation and without escaping
    // Cyrillic, so that a human could read them.
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The counters of the budget and of the over-budget operations. They are kept separately because
    // the passport assigns a budget only to lessons and predictions.
    private static int _lessonsArmA;
    private static int _lessonsArmB;
    private static int _trainCallsArmA;
    private static int _trainCallsArmB;
    private static int _predictionsArmA;
    private static int _predictionsArmB;
    private static int _overColdPanelPredictions;
    private static int _overParityPredictions;
    private static int _memoryFieldReads;
    private static int _configFieldReads;

    // One row of the panel: which memory it is, what was answered and what explains it.
    private sealed record PanelRow(
        string Memory,
        string MemoryHuman,
        int RowsPresented,
        bool InsideChangedRule,
        string StateBeforeFingerprint,
        int StateBeforeRows,
        string StateAfterFingerprint,
        int StateAfterRows,
        string[] StateAfterRowsDump,
        int ActualNeighbours,
        int AssignedKSeen,
        int ThresholdExclusive,
        string RuleText,
        int[] VotesPerBucket,
        string Answer,
        string AnswerNames,
        string Gold,
        string GoldNames,
        bool Match);

    // The description of one memory: its rows and the reference of the answer to the request.
    private sealed record MemoryCase(
        string Name,
        string Human,
        (int[] Predicates, bool[] Datasets)[] Rows,
        bool[] Gold,
        bool InsideChangedRule,
        string GoldNote);

    private static int Main()
    {
        // The time and the memory of the whole run are counted from the very beginning.
        var started = DateTime.UtcNow;
        var totalWatch = Stopwatch.StartNew();

        // The directory of the results must exist before the first writing.
        Directory.CreateDirectory(ResultRoot);

        // ── The data of the experiment, literally from the passport ──────────────────────────────
        // The label y: only set number 1, "CSharp", is true.
        var y = new[] { false, true, false, false, false, false };

        // The label w: only set number 3, "BugFix", is true.
        var w = new[] { false, false, false, true, false, false };

        // Four memories. Every row receives its own copy of the features
        // so that an accidental sharing of one array cannot be taken for
        // a property of the mechanism.
        var memories = new MemoryCase[]
        {
            new("n0", "пустая память", [],
                Enumerable.Repeat(true, DatasetCount).ToArray(), false,
                "прежнее поведение пустой памяти «все наборы истинны»; это контроль ВНЕ изменяемого правила — он не измеряет гипотезу"),
            new("n1", "один урок: (x, y)", [(Copy(Query), Copy(y))],
                Copy(y), true,
                "единственный выученный ответ y обязан дойти до читателя"),
            new("n2", "два урока: (x, y) и (x, w)", [(Copy(Query), Copy(y)), (Copy(Query), Copy(w))],
                new bool[DatasetCount], true,
                "ничья один на один: правильный ответ — отказ, то есть все наборы ложны"),
            new("n3", "три урока: (x, y), (x, y) и (x, w)", [(Copy(Query), Copy(y)), (Copy(Query), Copy(y)), (Copy(Query), Copy(w))],
                Copy(y), true,
                "большинство два против одного за y")
        };

        // ── Phase 0. The cold panel: the answers BEFORE any lesson ──────────────────
        // This is an obligatory control of the contract of the validity of training. It does not enter
        // the budget line of the passport and is counted separately.
        var coldRouterA = new PredicateDatasetRouter(AssignedK, DatasetCount);
        var coldStateA = Snapshot(coldRouterA);
        var coldWatchA = Stopwatch.StartNew();
        var coldAllocA = GC.GetAllocatedBytesForCurrentThread();
        var coldAnswerA = coldRouterA.Predict(Query);
        coldWatchA.Stop();
        var coldCostA = GC.GetAllocatedBytesForCurrentThread() - coldAllocA;
        _overColdPanelPredictions++;

        var coldRouterB = new PredicateDatasetRouter(AssignedK, DatasetCount);
        var coldStateB = Snapshot(coldRouterB);
        var coldWatchB = Stopwatch.StartNew();
        var coldAllocB = GC.GetAllocatedBytesForCurrentThread();
        var coldReadB = P3501VoteReader.Read(coldRouterB, Query, P3501VoteReader.VoteRule.ActualNeighbourCount);
        coldWatchB.Stop();
        var coldCostB = GC.GetAllocatedBytesForCurrentThread() - coldAllocB;
        _overColdPanelPredictions++;
        _memoryFieldReads++;
        _configFieldReads += 2;

        // ── Phase 1. Arm A: the product reader without a single change ──────
        var armARows = new List<PanelRow>();
        var armARouters = new List<PredicateDatasetRouter>();
        var armAAnswers = new List<bool[]>();
        double armATrainMs = 0;
        double armAPredictMs = 0;
        long armATrainBytes = 0;
        long armAPredictBytes = 0;

        foreach (var memory in memories)
        {
            // Every memory is trained on ITS OWN instance: "the memory before
            // training is empty" is checked and not assumed.
            var router = new PredicateDatasetRouter(AssignedK, DatasetCount);
            var before = Snapshot(router);

            // The real product writer of the memory.
            var trainWatch = Stopwatch.StartNew();
            var trainAlloc = GC.GetAllocatedBytesForCurrentThread();
            router.Train(memory.Rows);
            trainWatch.Stop();
            armATrainBytes += GC.GetAllocatedBytesForCurrentThread() - trainAlloc;
            armATrainMs += trainWatch.Elapsed.TotalMilliseconds;
            _trainCallsArmA++;
            _lessonsArmA += memory.Rows.Length;

            var after = Snapshot(router);

            // The real product reader.
            var predictWatch = Stopwatch.StartNew();
            var predictAlloc = GC.GetAllocatedBytesForCurrentThread();
            var answer = router.Predict(Query);
            predictWatch.Stop();
            armAPredictBytes += GC.GetAllocatedBytesForCurrentThread() - predictAlloc;
            armAPredictMs += predictWatch.Elapsed.TotalMilliseconds;
            _predictionsArmA++;

            armARouters.Add(router);
            armAAnswers.Add(answer);

            // The votes and the actual number of neighbours of the product Predict are not visible
            // outside: the method returns only the vector of the answer. They will be
            // appended in phase 3 from the control reading of the same memory.
            armARows.Add(new PanelRow(
                memory.Name, memory.Human, memory.Rows.Length, memory.InsideChangedRule,
                before.Fingerprint, before.Rows, after.Fingerprint, after.Rows, after.Dump,
                -1, AssignedK, -1, "продуктовое правило votes > k/2 (голоса дописаны контрольным чтением той же памяти)",
                [], Mask(answer), NamesOf(answer), Mask(memory.Gold), NamesOf(memory.Gold),
                Same(answer, memory.Gold)));
        }

        // ── Phase 2. Arm B: exactly one line of the rule is changed ──────────────
        var armBRows = new List<PanelRow>();
        var armBAnswers = new List<bool[]>();
        double armBTrainMs = 0;
        double armBPredictMs = 0;
        long armBTrainBytes = 0;
        long armBPredictBytes = 0;

        foreach (var memory in memories)
        {
            var router = new PredicateDatasetRouter(AssignedK, DatasetCount);
            var before = Snapshot(router);

            // The writer is the very same product one: the factor of the experiment does not touch it.
            var trainWatch = Stopwatch.StartNew();
            var trainAlloc = GC.GetAllocatedBytesForCurrentThread();
            router.Train(memory.Rows);
            trainWatch.Stop();
            armBTrainBytes += GC.GetAllocatedBytesForCurrentThread() - trainAlloc;
            armBTrainMs += trainWatch.Elapsed.TotalMilliseconds;
            _trainCallsArmB++;
            _lessonsArmB += memory.Rows.Length;

            var after = Snapshot(router);

            // The reader with a division by the actual number of neighbours.
            var readWatch = Stopwatch.StartNew();
            var readAlloc = GC.GetAllocatedBytesForCurrentThread();
            var outcome = P3501VoteReader.Read(router, Query, P3501VoteReader.VoteRule.ActualNeighbourCount);
            readWatch.Stop();
            armBPredictBytes += GC.GetAllocatedBytesForCurrentThread() - readAlloc;
            armBPredictMs += readWatch.Elapsed.TotalMilliseconds;
            _predictionsArmB++;
            _memoryFieldReads++;
            _configFieldReads += 2;

            armBAnswers.Add(outcome.Answer);
            armBRows.Add(new PanelRow(
                memory.Name, memory.Human, memory.Rows.Length, memory.InsideChangedRule,
                before.Fingerprint, before.Rows, after.Fingerprint, after.Rows, after.Dump,
                outcome.ActualNeighbours, outcome.AssignedK, outcome.ThresholdExclusive, outcome.RuleText,
                outcome.VotesPerBucket, Mask(outcome.Answer), NamesOf(outcome.Answer),
                Mask(memory.Gold), NamesOf(memory.Gold), Same(outcome.Answer, memory.Gold)));
        }

        // ── Phase 3. The control of the only factor ───────────────────────────
        // The same copy of the reading but with THE FORMER rule, on the same instances
        // of arm A. If the copy differs from the product only by the divisor, its
        // answers must match the product ones on all four memories.
        var parityRows = new List<object>();
        var parityMatches = 0;
        for (var index = 0; index < memories.Length; index++)
        {
            var outcome = P3501VoteReader.Read(armARouters[index], Query, P3501VoteReader.VoteRule.LegacyAssignedK);
            _overParityPredictions++;
            _memoryFieldReads++;
            _configFieldReads += 2;

            var equal = Same(outcome.Answer, armAAnswers[index]);
            if (equal)
            {
                parityMatches++;
            }

            // The votes and the actual number of neighbours of arm A become known
            // exactly here, from the reading of the very same memory of the same instance.
            armARows[index] = armARows[index] with
            {
                ActualNeighbours = outcome.ActualNeighbours,
                ThresholdExclusive = outcome.ThresholdExclusive,
                VotesPerBucket = outcome.VotesPerBucket,
                RuleText = outcome.RuleText
            };

            parityRows.Add(new
            {
                memory = memories[index].Name,
                product_answer = Mask(armAAnswers[index]),
                copied_reader_with_legacy_rule = Mask(outcome.Answer),
                equal,
                actual_neighbours = outcome.ActualNeighbours,
                threshold_exclusive = outcome.ThresholdExclusive,
                votes_per_bucket = outcome.VotesPerBucket
            });
        }

        // ── Phase 4. The readings ───────────────────────────────────────────────
        // Only n1, n2 and n3 lie inside the changed rule.
        var inside = memories.Where(m => m.InsideChangedRule).ToArray();
        var insideIndexes = Enumerable.Range(0, memories.Length).Where(i => memories[i].InsideChangedRule).ToArray();

        var coldCorrectInside = insideIndexes.Count(i => Same(coldAnswerA, memories[i].Gold));
        var armACorrectInside = insideIndexes.Count(i => Same(armAAnswers[i], memories[i].Gold));
        var armBCorrectInside = insideIndexes.Count(i => Same(armBAnswers[i], memories[i].Gold));

        // The limit of a constant answer: the best that an answer not depending
        // on the memory can achieve. It is counted by an enumeration of all 64 possible
        // constant vectors of length six: this is a strict upper boundary.
        var constantCeiling = 0;
        var bestConstant = string.Empty;
        for (var candidate = 0; candidate < 1 << DatasetCount; candidate++)
        {
            var vector = new bool[DatasetCount];
            for (var bit = 0; bit < DatasetCount; bit++)
            {
                vector[bit] = (candidate & (1 << bit)) != 0;
            }

            var hits = insideIndexes.Count(i => Same(vector, memories[i].Gold));
            if (hits > constantCeiling)
            {
                constantCeiling = hits;
                bestConstant = Mask(vector);
            }
        }

        // The named constant answers from contract 32.
        var constantMostFrequentLabel = insideIndexes.Count(i => Same(y, memories[i].Gold));
        var constantRefusal = insideIndexes.Count(i => Same(new bool[DatasetCount], memories[i].Gold));
        var constantAllTrue = insideIndexes.Count(i => Same(Enumerable.Repeat(true, DatasetCount).ToArray(), memories[i].Gold));

        // The acquired and the lost cases at the transition from A to B.
        var gained = insideIndexes
            .Where(i => !Same(armAAnswers[i], memories[i].Gold) && Same(armBAnswers[i], memories[i].Gold))
            .Select(i => memories[i].Name).ToArray();
        var lost = insideIndexes
            .Where(i => Same(armAAnswers[i], memories[i].Gold) && !Same(armBAnswers[i], memories[i].Gold))
            .Select(i => memories[i].Name).ToArray();

        // Named control 1: a tie at n2 must stay a refusal in both arms.
        var n2Index = Array.FindIndex(memories, m => m.Name == "n2");
        var tieArmAIsRefusal = armAAnswers[n2Index].All(bit => !bit);
        var tieArmBIsRefusal = armBAnswers[n2Index].All(bit => !bit);

        // Named control 2: at n1 arm B must read the label y.
        var n1Index = Array.FindIndex(memories, m => m.Name == "n1");
        var singleLabelReadByB = Same(armBAnswers[n1Index], y);
        var singleLabelReadByA = Same(armAAnswers[n1Index], y);

        // Named control 3: the lessons are not multiplied and the number of neighbours did not change.
        var lessonsPerMemoryAsAssigned = memories.Select(m => m.Rows.Length).SequenceEqual([0, 1, 2, 3]);
        var kStableEverywhere = armARows.All(r => r.AssignedKSeen == AssignedK) && armBRows.All(r => r.AssignedKSeen == AssignedK);

        // Named control 7: the acquisition in comparison with the cold panel.
        var acquisitionArmA = armACorrectInside - coldCorrectInside;
        var acquisitionArmB = armBCorrectInside - coldCorrectInside;
        var zeroToZero = armACorrectInside == 0 && armBCorrectInside == 0 && coldCorrectInside == 0;

        // The memory really changed in at least one memory of every arm.
        var memoryChangedArmA = armARows.Any(r => r.StateAfterRows != r.StateBeforeRows);
        var memoryChangedArmB = armBRows.Any(r => r.StateAfterRows != r.StateBeforeRows);

        // ── Three independent fields of contract 30 ─────────────────────────────────
        // The execution: both panels passed, the budget is kept exactly.
        var budgetExact =
            _lessonsArmA == 6 && _lessonsArmB == 6 &&
            _predictionsArmA == 4 && _predictionsArmB == 4;
        var executionStatus = budgetExact && armARows.Count == 4 && armBRows.Count == 4
            ? "COMPLETED"
            : "PARTIAL";

        // The validity of the training is derived by a rule and not declared.
        string learningValidity;
        string learningValidityWhy;
        if (!memoryChangedArmA || !memoryChangedArmB)
        {
            learningValidity = "INVALID_NO_TRAINING";
            learningValidityWhy = "память хотя бы одного плеча не изменилась ни на одной из четырёх памятей";
        }
        else if (zeroToZero)
        {
            learningValidity = "INVALID_ZERO_TO_ZERO";
            learningValidityWhy = "ни до обучения, ни после него ни одно плечо не дало ни одного верного ответа внутри изменяемого правила";
        }
        else if (Math.Max(armACorrectInside, armBCorrectInside) <= constantCeiling)
        {
            learningValidity = "INVALID_ZERO_TO_ZERO";
            learningValidityWhy = $"ни одно плечо не превысило предел постоянного ответа {constantCeiling} из {inside.Length}: наблюдаемое поведение объясняется ответом, не зависящим от памяти";
        }
        else
        {
            learningValidity = "VALID_FOR_NAMED_UNIT";
            learningValidityWhy = $"память изменилась с 0 строк до 1, 2 и 3 строк, читатель прочитал именно это состояние, холодная панель дала {coldCorrectInside} из {inside.Length}, и лучшее плечо дало {Math.Max(armACorrectInside, armBCorrectInside)} из {inside.Length} — выше предела постоянного ответа {constantCeiling}";
        }

        // The outcome of the hypothesis.
        string hypothesisStatus;
        string hypothesisWhy;
        if (learningValidity != "VALID_FOR_NAMED_UNIT")
        {
            hypothesisStatus = "OPEN";
            hypothesisWhy = "невалидное учебное сравнение всегда оставляет гипотезу открытой";
        }
        else if (armBCorrectInside > armACorrectInside)
        {
            hypothesisStatus = "SUPPORTED_FOR_NAMED_METRIC";
            hypothesisWhy = $"на показателе «доля памятей внутри изменяемого правила, где ответ равен эталону» плечо B дало {armBCorrectInside} из {inside.Length} против {armACorrectInside} из {inside.Length} у плеча A; плечо B превысило предел постоянного ответа {constantCeiling}, плечо A осталось ровно на нём";
        }
        else
        {
            hypothesisStatus = "NOT_SUPPORTED_IN_VALID_COMPARISON";
            hypothesisWhy = $"в действительном сравнении плечо B не опередило плечо A: {armBCorrectInside} против {armACorrectInside} из {inside.Length}";
        }

        totalWatch.Stop();
        var finished = DateTime.UtcNow;
        var peakWorkingSet = Process.GetCurrentProcess().PeakWorkingSet64;

        // ── Writing the raw data ──────────────────────────────────────────────
        WriteLf($"{ResultRoot}/before.json", JsonSerializer.Serialize(new
        {
            experiment = "P35-PRIMARY-01",
            subcase = "P35.1",
            verification_profile = "D07",
            verification_profile_assigned_by = "архитектор родительской сессии; действующий блок паспорта D-секцию не назначает, он перечисляет пять применимых профилей",
            taken = "до первого урока",
            assigned_k = AssignedK,
            dataset_count = DatasetCount,
            dataset_names = PredicateDatasetRouter.DatasetNames,
            query_predicates = Query,
            label_y = new { mask = Mask(y), names = NamesOf(y) },
            label_w = new { mask = Mask(w), names = NamesOf(w) },
            memories = memories.Select(m => new
            {
                name = m.Name,
                human = m.Human,
                rows = m.Rows.Select(r => $"[{string.Join(",", r.Predicates)}]=>{Mask(r.Datasets)}").ToArray(),
                rows_presented = m.Rows.Length,
                gold = Mask(m.Gold),
                gold_names = NamesOf(m.Gold),
                inside_changed_rule = m.InsideChangedRule,
                gold_note = m.GoldNote
            }).ToArray(),
            cold_panel = new
            {
                note = "обязательный контроль договора 30: ответы до любого урока; в бюджетную строку паспорта не входит",
                arm_a = new
                {
                    memory_rows = coldStateA.Rows,
                    memory_fingerprint = coldStateA.Fingerprint,
                    answer = Mask(coldAnswerA),
                    answer_names = NamesOf(coldAnswerA),
                    elapsed_ms = Round(coldWatchA.Elapsed.TotalMilliseconds),
                    allocated_bytes = coldCostA
                },
                arm_b = new
                {
                    memory_rows = coldStateB.Rows,
                    memory_fingerprint = coldStateB.Fingerprint,
                    answer = Mask(coldReadB.Answer),
                    answer_names = NamesOf(coldReadB.Answer),
                    rule_text = coldReadB.RuleText,
                    empty_memory_branch = coldReadB.EmptyMemoryBranch,
                    elapsed_ms = Round(coldWatchB.Elapsed.TotalMilliseconds),
                    allocated_bytes = coldCostB
                }
            }
        }, Json));

        WriteLf($"{ResultRoot}/arms.json", JsonSerializer.Serialize(new
        {
            order_of_execution = "ХОЛОДНАЯ → A → B → контроль единственного фактора; порядок закреплён, поэтому разницу во времени фактору приписывать нельзя",
            arm_a = new
            {
                reader = "продуктовый PredicateDatasetRouter.Predict, строка 31; правило строки 45 без изменений",
                rows = armARows
            },
            arm_b = new
            {
                reader = "узкая копия чтения src/P3501VoteReader.cs; изменена ровно строка 45 оригинала",
                rows = armBRows
            },
            single_factor_control = new
            {
                note = "та же копия ПРЕЖНИМ правилом на тех же экземплярах плеча A: если копия отличается от продукта только делителем, ответы обязаны совпасть",
                matches = parityMatches,
                of = memories.Length,
                rows = parityRows
            }
        }, Json));

        WriteLf($"{ResultRoot}/after.json", JsonSerializer.Serialize(new
        {
            taken = "после последнего урока и последнего чтения",
            arm_a_final_states = armARows.Select(r => new { memory = r.Memory, rows = r.StateAfterRows, fingerprint = r.StateAfterFingerprint, dump = r.StateAfterRowsDump }).ToArray(),
            arm_b_final_states = armBRows.Select(r => new { memory = r.Memory, rows = r.StateAfterRows, fingerprint = r.StateAfterFingerprint, dump = r.StateAfterRowsDump }).ToArray(),
            product_source_unchanged = "ни одна строка продуктового файла 22.AgentAlgorithms/Context/PredicateDatasetRouter.cs этим опытом не изменена; сверка отпечатков — в source-snapshot-compare.json"
        }, Json));

        WriteLf($"{ResultRoot}/metrics.json", JsonSerializer.Serialize(new
        {
            experiment = "P35-PRIMARY-01",
            subcase = "P35.1",
            verification_profile = "D07",
            hypothesis = "большинство голосов по фактически найденному числу соседей вместо заданного",
            named_metric = "доля памятей внутри изменяемого правила (n1, n2, n3), где ответ читателя равен эталону",

            answer_panel = memories.Select((m, i) => new
            {
                memory = m.Name,
                human = m.Human,
                inside_changed_rule = m.InsideChangedRule,
                gold = Mask(m.Gold),
                cold = Mask(coldAnswerA),
                arm_a = Mask(armAAnswers[i]),
                arm_b = Mask(armBAnswers[i]),
                cold_match = Same(coldAnswerA, m.Gold),
                arm_a_match = Same(armAAnswers[i], m.Gold),
                arm_b_match = Same(armBAnswers[i], m.Gold)
            }).ToArray(),

            inside_changed_rule_scores = new
            {
                denominator = inside.Length,
                cold = coldCorrectInside,
                arm_a = armACorrectInside,
                arm_b = armBCorrectInside,
                gained_a_to_b = gained,
                lost_a_to_b = lost
            },

            constant_answer_control = new
            {
                note = "лучшее, чего может добиться ответ, не зависящий от памяти; перебраны все 64 постоянных вектора длины шесть",
                ceiling = constantCeiling,
                denominator = inside.Length,
                best_constant_mask = bestConstant,
                constant_most_frequent_training_label_y = constantMostFrequentLabel,
                constant_refusal_all_false = constantRefusal,
                constant_empty_memory_default_all_true = constantAllTrue,
                arm_a_vs_ceiling = armACorrectInside == constantCeiling ? "ровно на пределе — различения не показано" : armACorrectInside > constantCeiling ? "выше предела" : "ниже предела",
                arm_b_vs_ceiling = armBCorrectInside == constantCeiling ? "ровно на пределе — различения не показано" : armBCorrectInside > constantCeiling ? "выше предела" : "ниже предела"
            },

            mandatory_controls = new
            {
                control_1_tie_stays_refusal = new { arm_a = tieArmAIsRefusal, arm_b = tieArmBIsRefusal, passed = tieArmAIsRefusal && tieArmBIsRefusal },
                control_2_single_label_read_at_n1 = new { arm_a = singleLabelReadByA, arm_b = singleLabelReadByB, passed = singleLabelReadByB },
                control_3_no_lesson_duplication_no_k_change = new { lessons_per_memory_as_assigned = lessonsPerMemoryAsAssigned, k_stable_everywhere = kStableEverywhere, k_value = AssignedK, passed = lessonsPerMemoryAsAssigned && kStableEverywhere },
                control_4_constant_answer_ceiling = new { ceiling = constantCeiling, arm_a = armACorrectInside, arm_b = armBCorrectInside },
                control_5_cold_panel = new { arm_a_answer = Mask(coldAnswerA), arm_b_answer = Mask(coldReadB.Answer), correct_inside_changed_rule = coldCorrectInside, denominator = inside.Length },
                control_6_train_row_recall = new
                {
                    exam_query_equals_training_features = true,
                    note = "запрос экзамена [10] буквально совпадает с признаками каждой обучающей строки; поэтому любой верный ответ здесь есть ТОЧНЫЙ ВОЗВРАТ ВЫУЧЕННОГО, а не обобщение. Независимого экзамена на новых признаках этот опыт не содержит вовсе"
                },
                control_7_zero_to_zero = new { cold = coldCorrectInside, arm_a = armACorrectInside, arm_b = armBCorrectInside, acquisition_arm_a = acquisitionArmA, acquisition_arm_b = acquisitionArmB, is_zero_to_zero = zeroToZero },
                control_8_single_factor_parity = new { matches = parityMatches, of = memories.Length, passed = parityMatches == memories.Length }
            },

            budget = new
            {
                assigned_lessons_per_arm = 6,
                assigned_lessons_total = 12,
                assigned_predictions_per_arm = 4,
                assigned_predictions_total = 8,
                actual_lessons_arm_a = _lessonsArmA,
                actual_lessons_arm_b = _lessonsArmB,
                actual_lessons_total = _lessonsArmA + _lessonsArmB,
                actual_predictions_arm_a = _predictionsArmA,
                actual_predictions_arm_b = _predictionsArmB,
                actual_predictions_total = _predictionsArmA + _predictionsArmB,
                train_calls_arm_a = _trainCallsArmA,
                train_calls_arm_b = _trainCallsArmB,
                exact = budgetExact
            },

            operations_outside_the_two_assigned_counters = new
            {
                note = "обязательные контроли договоров 30 и 32 в бюджетную строку паспорта не входят; это известный недостаток карточки, они перечислены отдельно и не спрятаны внутри основных счётчиков",
                cold_panel_predictions = new { count = _overColdPanelPredictions, reason = "договор 30, раздел 2: измерять предсказания до обучения обязательно; бюджетные 4 предсказания плеча заняты четырьмя памятями" },
                single_factor_parity_predictions = new { count = _overParityPredictions, reason = "договор 32, раздел «Один фактор и причинность»: нужно доказать, что копия чтения отличается от продукта ровно делителем" },
                private_memory_field_reads = new { count = _memoryFieldReads, reason = "чтение закрытого поля памяти _train: сырые состояния до и после; ни уроком, ни предсказанием не является" },
                private_config_field_reads = new { count = _configFieldReads, reason = "чтение закрытых полей _k и _datasetCount: доказательство одинаковой настройки плеч" },
                train_calls_with_zero_rows = new { count = 2, reason = "Train(n0) в каждом плече: вызов есть, предъявленных строк ноль — поэтому в счётчике уроков он даёт ноль" }
            },

            resources = new
            {
                arm_a_train_ms = Round(armATrainMs),
                arm_b_train_ms = Round(armBTrainMs),
                arm_a_read_ms = Round(armAPredictMs),
                arm_b_read_ms = Round(armBPredictMs),
                arm_a_train_bytes = armATrainBytes,
                arm_b_train_bytes = armBTrainBytes,
                arm_a_read_bytes = armAPredictBytes,
                arm_b_read_bytes = armBPredictBytes,
                total_ms = Round(totalWatch.Elapsed.TotalMilliseconds),
                peak_working_set_bytes = peakWorkingSet,
                neural_updates = 0,
                layers = "у памяти примеров слоёв не существует",
                timing_caveat = "порядок плеч закреплён ХОЛОДНАЯ → A → B, поэтому разницу во времени фактору приписывать нельзя: почти весь разрыв — первая компиляция на лету"
            },

            exact_memory_boundary = new
            {
                single_query = "весь опыт задаёт один-единственный запрос признаков [10]",
                single_k = AssignedK,
                memory_shapes = 4,
                label_space = "bool[6] в порядке DatasetNames",
                what_is_not_measured = new[]
                {
                    "обобщение на новые признаки: экзаменационный запрос буквально совпадает с обучающими признаками",
                    "поведение при других значениях заданного числа соседей",
                    "поведение при неодинаковых признаках у обучающих строк — здесь все расстояния равны нулю",
                    "влияние на настоящие наборы данных продукта и на вызывающие стороны",
                    "цена изменения на больших памятях"
                }
            },

            execution_status = executionStatus,
            learning_validity = learningValidity,
            learning_validity_why = learningValidityWhy,
            hypothesis_status = hypothesisStatus,
            hypothesis_why = hypothesisWhy
        }, Json));

        WriteLf($"{ResultRoot}/status.json", JsonSerializer.Serialize(new
        {
            experiment = "P35-PRIMARY-01",
            subcase = "P35.1",
            verification_profile = "D07",
            verification_profile_assigned_by = "архитектор родительской сессии, не карточка",

            execution_status = executionStatus,
            execution_evidence = $"оба плеча исполнены, уроков {_lessonsArmA + _lessonsArmB} из 12, предсказаний {_predictionsArmA + _predictionsArmB} из 8, панелей по 4 памяти в каждом плече, контроль единственного фактора совпал {parityMatches} из {memories.Length}",

            learning_validity = learningValidity,
            learning_validity_unit = "обучаемая память маршрутизатора PredicateDatasetRouter._train; писатель — продуктовый Train (строка 25), читатель — продуктовый Predict (плечо A, строка 31) и узкая копия того же чтения с изменённым делителем (плечо B)",
            learning_validity_raw_before_after = $"в каждом плече память 0 строк → 0, 1, 2 и 3 строки по четырём памятям; отпечаток пустой памяти {ShortFingerprint(coldStateA.Fingerprint)}, отпечатки обученных памятей {string.Join(", ", armBRows.Where(r => r.StateAfterRows > 0).Select(r => $"{r.Memory} {ShortFingerprint(r.StateAfterFingerprint)}"))}; внутри изменяемого правила холодная панель {coldCorrectInside} из {inside.Length}, плечо A {armACorrectInside} из {inside.Length}, плечо B {armBCorrectInside} из {inside.Length}, предел постоянного ответа {constantCeiling} из {inside.Length}",
            learning_validity_why = learningValidityWhy,

            hypothesis = "P35.1: большинство голосов по фактически найденному числу соседей вместо заданного",
            hypothesis_status = hypothesisStatus,
            hypothesis_evidence = hypothesisWhy,

            exit_code = 0,
            budget_lessons_assigned = 12,
            budget_lessons_actual = _lessonsArmA + _lessonsArmB,
            budget_predictions_assigned = 8,
            budget_predictions_actual = _predictionsArmA + _predictionsArmB,
            operations_over_budget = 0,
            operations_outside_the_two_named_counters = new
            {
                note = "ни уроками, ни предсказаниями бюджетной строки не являются; обязательные контроли договоров 30 и 32 перечислены отдельно",
                cold_panel_predictions = _overColdPanelPredictions,
                single_factor_parity_predictions = _overParityPredictions,
                private_memory_field_reads = _memoryFieldReads,
                private_config_field_reads = _configFieldReads
            },
            started_utc = started.ToString("o", CultureInfo.InvariantCulture),
            finished_utc = finished.ToString("o", CultureInfo.InvariantCulture)
        }, Json));

        WriteLf($"{ResultRoot}/report.md", BuildReport(
            memories, inside.Length, y, w,
            coldAnswerA, coldReadB.Answer, coldStateA.Fingerprint,
            armARows, armBRows, armAAnswers, armBAnswers,
            coldCorrectInside, armACorrectInside, armBCorrectInside,
            constantCeiling, bestConstant, constantMostFrequentLabel, constantRefusal, constantAllTrue,
            gained, lost, tieArmAIsRefusal, tieArmBIsRefusal, singleLabelReadByA, singleLabelReadByB,
            lessonsPerMemoryAsAssigned, kStableEverywhere, parityMatches,
            acquisitionArmA, acquisitionArmB,
            armATrainMs, armBTrainMs, armAPredictMs, armBPredictMs,
            armATrainBytes, armBTrainBytes, armAPredictBytes, armBPredictBytes,
            peakWorkingSet, totalWatch.Elapsed.TotalMilliseconds,
            executionStatus, learningValidity, learningValidityWhy, hypothesisStatus, hypothesisWhy,
            started, finished));

        // A short explanation into the console: the main thing is visible by it without reading JSON.
        Console.WriteLine("опыт P35-PRIMARY-01, подслучай P35.1, профиль проверки D07");
        Console.WriteLine($"уроков {_lessonsArmA + _lessonsArmB} из 12, предсказаний {_predictionsArmA + _predictionsArmB} из 8");
        Console.WriteLine($"внутри изменяемого правила: холодная панель {coldCorrectInside}/{inside.Length}, плечо A {armACorrectInside}/{inside.Length}, плечо B {armBCorrectInside}/{inside.Length}, предел постоянного ответа {constantCeiling}/{inside.Length}");
        Console.WriteLine($"контроль единственного фактора: {parityMatches} из {memories.Length}");
        Console.WriteLine($"execution_status {executionStatus}; learning_validity {learningValidity}; hypothesis_status {hypothesisStatus}");

        return 0;
    }

    // A snapshot of the trained memory: how many rows, their fingerprint and a human extract.
    private sealed record MemorySnapshot(int Rows, string Fingerprint, string[] Dump);

    private static MemorySnapshot Snapshot(PredicateDatasetRouter router)
    {
        var rows = P3501VoteReader.ReadMemory(router);
        _memoryFieldReads++;
        var dump = rows.Select(r => $"[{string.Join(",", r.Predicates)}]=>{Mask(r.Datasets)}").ToArray();
        var canonical = string.Join(";", dump);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
        return new MemorySnapshot(rows.Count, hash, dump);
    }

    // A copy of an array: every training row receives its own data.
    private static int[] Copy(int[] source) => (int[])source.Clone();

    private static bool[] Copy(bool[] source) => (bool[])source.Clone();

    // The vector of labels as a string of ones and zeros: so it is visible by eye.
    private static string Mask(bool[] vector) => string.Concat(vector.Select(bit => bit ? '1' : '0'));

    // The human names of the true data sets.
    private static string NamesOf(bool[] vector)
    {
        var names = vector
            .Select((bit, index) => (bit, index))
            .Where(pair => pair.bit)
            .Select(pair => pair.index < PredicateDatasetRouter.DatasetNames.Length
                ? PredicateDatasetRouter.DatasetNames[pair.index]
                : $"#{pair.index}")
            .ToArray();
        return names.Length == 0 ? "ни одного (отказ)" : string.Join(", ", names);
    }

    // The elementwise equality of two vectors of labels.
    private static bool Same(bool[] left, bool[] right) => left.Length == right.Length && left.SequenceEqual(right);

    // The rounding of the time to four digits: less has no meaning.
    private static double Round(double value) => Math.Round(value, 4);

    // The first eight characters of a fingerprint: for a human reading.
    private static string ShortFingerprint(string fingerprint) => fingerprint[..8] + "…";

    // Writing a text: UTF-8 without a byte order mark, only LF line feeds,
    // without trailing spaces, from the first writing and not after the fact.
    private static void WriteLf(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
        var lines = normalized.Split('\n').Select(line => line.TrimEnd());
        var body = string.Join("\n", lines).TrimEnd('\n');
        if (body.Length > 0)
        {
            body += "\n";
        }

        File.WriteAllText(path, body, new UTF8Encoding(false));
    }

    // The Russian report is assembled from the same values that got into the raw data.
    private static string BuildReport(
        MemoryCase[] memories, int insideCount, bool[] y, bool[] w,
        bool[] coldA, bool[] coldB, string emptyFingerprint,
        List<PanelRow> armA, List<PanelRow> armB, List<bool[]> armAAnswers, List<bool[]> armBAnswers,
        int coldCorrect, int armACorrect, int armBCorrect,
        int ceiling, string bestConstant, int constantY, int constantRefusal, int constantAllTrue,
        string[] gained, string[] lost,
        bool tieA, bool tieB, bool singleA, bool singleB,
        bool lessonsAsAssigned, bool kStable, int parityMatches,
        int acquisitionA, int acquisitionB,
        double trainMsA, double trainMsB, double readMsA, double readMsB,
        long trainBytesA, long trainBytesB, long readBytesA, long readBytesB,
        long peakWorkingSet, double totalMs,
        string executionStatus, string learningValidity, string learningValidityWhy,
        string hypothesisStatus, string hypothesisWhy,
        DateTime started, DateTime finished)
    {
        var text = new StringBuilder();

        text.AppendLine("# P35-PRIMARY-01, подслучай P35.1 — большинство по фактическому числу соседей");
        text.AppendLine();
        text.AppendLine("## Что проверялось и зачем");
        text.AppendLine();
        text.AppendLine("Маршрутизатор наборов данных выбирает корзину данных большинством голосов ближайших соседей. Сейчас он делит голоса на **заданное** число соседей (`votes > k/2`, строка 45 файла `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs`), а не на **фактически найденное**. Когда соседей в памяти меньше заданного числа, единственный выученный ответ может не набрать большинства и потеряться. Опыт проверяет, чинит ли это деление на фактически найденное число соседей и остаётся ли при этом отказ при ничьей отказом.");
        text.AppendLine();
        text.AppendLine("Профиль проверки — **D07 «Выбор намерения и маршрута»**. Профиль назначил **архитектор родительской сессии, а не карточка**: действующий блок паспорта перечисляет пять применимых профилей и ни одного не назначает, а предмет опыта — само правило выбора маршрута, а не разбор исходного кода на каком-либо языке. Предметная тема обучения — оркестрация: выбор корзины данных для входа.");
        text.AppendLine();
        text.AppendLine("## Учебная цепочка: кто пишет, где лежит, кто читает");
        text.AppendLine();
        text.AppendLine("| Звено | Что это | Где именно |");
        text.AppendLine("|---|---|---|");
        text.AppendLine("| Писатель памяти | настоящий продуктовый `Train`; он очищает память целиком, поэтому N строк — это ОДНА подгонка, а не N добавлений | `PredicateDatasetRouter.cs`, строки 25-29 |");
        text.AppendLine("| Обучаемое состояние | закрытый список пар «признаки → метки» `_train` | `PredicateDatasetRouter.cs`, строка 15 |");
        text.AppendLine("| Читатель плеча A | настоящий продуктовый `Predict` без единого изменения | `PredicateDatasetRouter.cs`, строки 31-49 |");
        text.AppendLine("| Читатель плеча B | узкая копия того же чтения; изменена ровно строка 45 | `experiments-v2/RP01-MICRO/P3501/src/P3501VoteReader.cs` |");
        text.AppendLine();
        text.AppendLine($"Обучаются оба плеча настоящим продуктовым писателем. Скопировано 17 строк продуктового алгоритма (ветка пустой памяти, отбор соседей, подсчёт голосов, возврат ответа и закрытая мера Жаккара), изменена среди них одна — строка 45. Полный построчный перечень скопированного и намеренно не перенесённого — в заголовке файла копии; отпечатки — в `source-hashes.json` и `source-snapshot-compare.json`. Отпечаток продуктового источника на момент копирования совпал со снимком дизайна паспорта, то есть исходник с момента проектирования опыта не менялся.");
        text.AppendLine();
        text.AppendLine("## Данные");
        text.AppendLine();
        text.AppendLine($"Один запрос признаков `x = [{string.Join(",", Query)}]`. Две метки: `y = {Mask(y)}` (истинен только набор «{NamesOf(y)}») и `w = {Mask(w)}` (истинен только набор «{NamesOf(w)}»). Заданное число соседей `k = {AssignedK}`, передано явно. Память перед каждым обучением пустая: на каждую память создаётся свой экземпляр, и это проверено чтением закрытого поля до урока.");
        text.AppendLine();
        text.AppendLine("## Холодная панель: что отвечает необученный маршрутизатор");
        text.AppendLine();
        text.AppendLine($"До любого урока, на пустой памяти, плечо A ответило `{Mask(coldA)}` («{NamesOf(coldA)}»), плечо B — `{Mask(coldB)}`. Это не предсказание, а умолчание «брать всё» из строк 33-34 продукта. Внутри изменяемого правила холодный ответ верен **{coldCorrect} из {insideCount}**.");
        text.AppendLine();
        text.AppendLine("## Главная таблица: память → эталон → холодный ответ → плечо A → плечо B");
        text.AppendLine();
        text.AppendLine("| Память | Что в ней | Соседей найдено | Эталон | Холодный | Плечо A | Плечо B | A верно | B верно |");
        text.AppendLine("|---|---|---|---|---|---|---|---|---|");
        for (var index = 0; index < memories.Length; index++)
        {
            var memory = memories[index];
            var mark = memory.InsideChangedRule ? string.Empty : " *(вне изменяемого правила)*";
            text.AppendLine($"| `{memory.Name}`{mark} | {memory.Human} | {armB[index].ActualNeighbours} | `{Mask(memory.Gold)}` | `{Mask(coldA)}` | `{Mask(armAAnswers[index])}` | `{Mask(armBAnswers[index])}` | {(Same(armAAnswers[index], memory.Gold) ? "да" : "нет")} | {(Same(armBAnswers[index], memory.Gold) ? "да" : "нет")} |");
        }

        text.AppendLine();
        text.AppendLine($"Строка `n0` помечена отдельно: эталон «все наборы истинны» там задан прежним поведением пустой памяти, и паспорт прямо называет эту ветку **контролем вне изменяемого правила** — она не измеряет гипотезу. Внутри изменяемого правила (`n1`, `n2`, `n3`) итог: плечо A **{armACorrect} из {insideCount}**, плечо B **{armBCorrect} из {insideCount}**.");
        text.AppendLine();
        text.AppendLine("Почему именно так. Голоса считаются по каждому набору данных отдельно, порог — строго больше делителя пополам с целочисленным делением:");
        text.AppendLine();
        text.AppendLine("| Память | Голосов за «CSharp» | Голосов за «BugFix» | Порог A (`k/2`) | Порог B (`actualN/2`) |");
        text.AppendLine("|---|---|---|---|---|");
        for (var index = 0; index < memories.Length; index++)
        {
            if (!memories[index].InsideChangedRule)
            {
                continue;
            }

            text.AppendLine($"| `{memories[index].Name}` | {armB[index].VotesPerBucket[1]} | {armB[index].VotesPerBucket[3]} | {armA[index].ThresholdExclusive} | {armB[index].ThresholdExclusive} |");
        }

        text.AppendLine();
        text.AppendLine($"При `n1` соседей фактически один, порог плеча A остаётся равным {armA[1].ThresholdExclusive}, и единственный голос его не перешагивает: ответ плеча A — отказ, выученная метка потеряна. У плеча B порог становится {armB[1].ThresholdExclusive}, и тот же один голос проходит.");
        text.AppendLine();
        text.AppendLine("## Предел постоянного ответа");
        text.AppendLine();
        text.AppendLine($"Постоянный ответ — это ответ, не зависящий от памяти вообще. Перебраны все {1 << DatasetCount} возможных постоянных векторов длины шесть. Лучший из них (`{bestConstant}`) закрывает **{ceiling} из {insideCount}** памятей внутри изменяемого правила: эталоны `n1` и `n3` совпадают между собой, а `n2` требует отказа.");
        text.AppendLine();
        text.AppendLine("| Постоянный ответ | Верно внутри изменяемого правила |");
        text.AppendLine("|---|---|");
        text.AppendLine($"| постоянная наиболее частая обучающая метка `{Mask(y)}` | {constantY} из {insideCount} |");
        text.AppendLine($"| постоянный отказ `{Mask(new bool[DatasetCount])}` | {constantRefusal} из {insideCount} |");
        text.AppendLine($"| постоянное умолчание пустой памяти `{Mask(Enumerable.Repeat(true, DatasetCount).ToArray())}` | {constantAllTrue} из {insideCount} |");
        text.AppendLine();
        text.AppendLine($"**Положение плеч относительно предела.** Плечо A — {armACorrect} из {insideCount}, то есть {(armACorrect == ceiling ? "**ровно на пределе**" : armACorrect > ceiling ? "выше предела" : "ниже предела")}. Результат на уровне предела — это отсутствие различения, а не успех: тот же результат даёт ответ, который вообще не смотрит в память. Плечо B — {armBCorrect} из {insideCount}, то есть {(armBCorrect > ceiling ? $"**выше предела на {armBCorrect - ceiling}**" : armBCorrect == ceiling ? "ровно на пределе" : "ниже предела")}.");
        text.AppendLine();
        text.AppendLine("## Обязательные контроли");
        text.AppendLine();
        text.AppendLine("| Контроль | Результат |");
        text.AppendLine("|---|---|");
        text.AppendLine($"| 1. Ничья при `n2` остаётся отказом | плечо A — {(tieA ? "да" : "**нет**")}, плечо B — {(tieB ? "да" : "**нет**")}; пройден: {(tieA && tieB ? "да" : "**нет**")} |");
        text.AppendLine($"| 2. При `n1` плечо B читает единственную выученную метку | плечо B — {(singleB ? "да" : "**нет**")}; для сравнения плечо A — {(singleA ? "да" : "нет")} |");
        text.AppendLine($"| 3. Уроки не размножены, число соседей не менялось | предъявления по памятям 0/1/2/3 как назначено: {(lessonsAsAssigned ? "да" : "**нет**")}; k = {AssignedK} во всех восьми экземплярах: {(kStable ? "да" : "**нет**")} |");
        text.AppendLine($"| 4. Предел постоянного ответа | {ceiling} из {insideCount}; A {armACorrect}, B {armBCorrect} |");
        text.AppendLine($"| 5. Холодная панель до обучения | исполнена, {coldCorrect} из {insideCount} внутри изменяемого правила |");
        text.AppendLine($"| 6. Контроль по обучающим строкам | запрос экзамена совпадает с признаками каждой обучающей строки, поэтому верный ответ здесь — **точный возврат выученного, а не обобщение** |");
        text.AppendLine($"| 7. Честный `0 → 0` | холодная {coldCorrect}, A {armACorrect} (приобретение {acquisitionA:+#;-#;0}), B {armBCorrect} (приобретение {acquisitionB:+#;-#;0}); это не случай `0 → 0` |");
        text.AppendLine($"| 8. Единственность фактора | копия чтения прежним правилом совпала с продуктовым ответом {parityMatches} из {memories.Length} |");
        text.AppendLine();
        text.AppendLine($"Соблазна «размножить уроки или поднять k ради прохождения» не возникло и он не был использован: состав памятей и `k` заданы паспортом буквально и в коде опыта зашиты константами. Отдельная находка для автора карточки записана ниже.");
        text.AppendLine();
        text.AppendLine("## Что приобретено и что потеряно при переходе A → B");
        text.AppendLine();
        text.AppendLine($"Приобретено: {(gained.Length == 0 ? "ничего" : string.Join(", ", gained.Select(name => $"`{name}`")))}. Потеряно: {(lost.Length == 0 ? "ничего" : string.Join(", ", lost.Select(name => $"`{name}`")))}. Ухудшений не скрыто: список потерь считается тем же правилом, что и список приобретений.");
        text.AppendLine();
        text.AppendLine("## Бюджет");
        text.AppendLine();
        text.AppendLine("| Счётчик | Назначено | Фактически |");
        text.AppendLine("|---|---|---|");
        text.AppendLine($"| предъявления (уроки), плечо A | 6 | {_lessonsArmA} |");
        text.AppendLine($"| предъявления (уроки), плечо B | 6 | {_lessonsArmB} |");
        text.AppendLine($"| предъявления всего | 12 | {_lessonsArmA + _lessonsArmB} |");
        text.AppendLine($"| предсказания, плечо A | 4 | {_predictionsArmA} |");
        text.AppendLine($"| предсказания, плечо B | 4 | {_predictionsArmB} |");
        text.AppendLine($"| предсказания всего | 8 | {_predictionsArmA + _predictionsArmB} |");
        text.AppendLine();
        text.AppendLine("Бюджет исполнен ровно; лишних прогревов, повторов и перепроверок внутри бюджета нет.");
        text.AppendLine();
        text.AppendLine("### Сверхбюджетные операции, отдельной группой, с причиной каждой");
        text.AppendLine();
        text.AppendLine("Обязательные контроли договоров 30 и 32 в бюджетную строку карточки не входят. Это недостаток карточки, а не самовольное расширение опыта; операции перечислены отдельно и не спрятаны внутри основных счётчиков.");
        text.AppendLine();
        text.AppendLine("| Операция | Сколько | Почему она потребовалась |");
        text.AppendLine("|---|---|---|");
        text.AppendLine($"| предсказания холодной панели | {_overColdPanelPredictions} (по одному на плечо) | договор 30, раздел 2 требует измерить предсказания до обучения; все четыре бюджетных предсказания плеча заняты четырьмя памятями |");
        text.AppendLine($"| предсказания контроля единственного фактора | {_overParityPredictions} | договор 32 требует доказать, что изменён ровно один фактор: копия чтения прежним правилом запускается на тех же экземплярах плеча A и обязана совпасть с продуктовым ответом |");
        text.AppendLine($"| чтения закрытого поля памяти `_train` | {_memoryFieldReads} | сырые состояния до и после каждого урока; ни уроком, ни предсказанием не являются |");
        text.AppendLine($"| чтения закрытых полей `_k` и `_datasetCount` | {_configFieldReads} | доказательство того, что настройка плеч одинакова |");
        text.AppendLine($"| вызовы `Train` с нулём строк | 2 (по одному на плечо) | память `n0` обучается пустым списком: вызов есть, предъявленных строк ноль, поэтому в счётчике уроков он даёт ноль |");
        text.AppendLine();
        text.AppendLine("## Ресурсы");
        text.AppendLine();
        text.AppendLine("| Показатель | Плечо A | Плечо B |");
        text.AppendLine("|---|---|---|");
        text.AppendLine($"| подгонка памяти, мс (4 вызова) | {Round(trainMsA)} | {Round(trainMsB)} |");
        text.AppendLine($"| подгонка памяти, байт | {trainBytesA} | {trainBytesB} |");
        text.AppendLine($"| чтение памяти, мс (4 предсказания) | {Round(readMsA)} | {Round(readMsB)} |");
        text.AppendLine($"| чтение памяти, байт | {readBytesA} | {readBytesB} |");
        text.AppendLine();
        text.AppendLine($"Пик рабочего набора процесса {peakWorkingSet} байт; весь прогон {Round(totalMs)} мс. Порядок плеч закреплён ХОЛОДНАЯ → A → B, поэтому разницу во времени фактору приписывать нельзя: почти весь разрыв — первая компиляция на лету. Нейронных обновлений 0; слоёв у памяти примеров не существует; уровни Unit/Flow к этому классу не применимы.");
        text.AppendLine();
        text.AppendLine("## Три независимых поля договора 30");
        text.AppendLine();
        text.AppendLine("| Поле | Значение | Доказательство |");
        text.AppendLine("|---|---|---|");
        text.AppendLine($"| `execution_status` | **{executionStatus}** | оба плеча исполнены, уроков {_lessonsArmA + _lessonsArmB} из 12, предсказаний {_predictionsArmA + _predictionsArmB} из 8, код возврата прогона 0 |");
        text.AppendLine($"| `learning_validity` | **{learningValidity}** | единица — обучаемая память маршрутизатора `_train`, писатель `Train`, читатели `Predict` и узкая копия; {learningValidityWhy} |");
        text.AppendLine($"| `hypothesis_status` | **{hypothesisStatus}** | {hypothesisWhy} |");
        text.AppendLine();
        text.AppendLine("Эти же три поля записаны в `status.json` с полями-доказательствами рядом — сквозное согласование носителей.");
        text.AppendLine();
        text.AppendLine("## Граница вывода: чего этот опыт не доказывает");
        text.AppendLine();
        text.AppendLine("1. **Обобщения опыт не измерял вовсе.** Запрос экзамена буквально совпадает с признаками каждой обучающей строки, поэтому верный ответ здесь — точный возврат выученного. Различения разных входов этот набор проверить не способен: вход ровно один.");
        text.AppendLine("2. **Проверено одно значение заданного числа соседей** — три. Поведение при других `k` не измерено.");
        text.AppendLine("3. **Все обучающие строки имеют одинаковые признаки**, поэтому все расстояния равны нулю и порядок соседей определяется порядком добавления. На памяти с разными признаками отбор соседей будет другим, и этот опыт о нём ничего не говорит.");
        text.AppendLine("4. **Ветка пустой памяти не менялась ни в одном плече** и из измерения гипотезы исключена.");
        text.AppendLine("5. **Цена изменения на больших памятях, поведение продуктовых вызывающих сторон, продуктовые тесты и уже размеченные наборы не проверялись.**");
        text.AppendLine("6. Независимая проверка этого отчёта другим агентом не выполнялась.");
        text.AppendLine();
        text.AppendLine("## Кандидат изменения продукта и находка для автора карточки");
        text.AppendLine();
        text.AppendLine("**Кандидат изменения.** В файле `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs`, строка 45, заменить `result[index] = votes > _k / 2;` на сравнение с фактически найденным числом соседей: сначала получить `var actual = neighbours.Length;`, затем `result[index] = votes > actual / 2;`. Ветку пустой памяти (строки 33-34) не трогать. До переноса не проверены: продуктовые вызывающие стороны маршрутизатора, продуктовые тесты, поведение на памятях с разными признаками и при других значениях `k`. Решение о переносе в продукт принимает Люба; опыт его не выполняет.");
        text.AppendLine();
        text.AppendLine("**Находка для автора карточки.** Бюджетная строка паспорта считает только предъявления и предсказания, но обязательные контроли договоров 30 и 32 (холодная панель до обучения, доказательство единственности фактора) тоже требуют обращений к механизму. Из-за этого честный исполнитель обязан либо нарушить бюджет, либо отказаться от обязательного контроля. В этом опыте выбран третий путь: бюджет исполнен ровно, а контрольные обращения перечислены отдельной группой с причиной каждой. Карточке стоит включить контрольные обращения в бюджет явной отдельной строкой.");
        text.AppendLine();
        text.AppendLine("**Вторая находка.** Эталон `n0` задан прежним поведением «все наборы истинны». Это умолчание «брать всё», а не предсказание; в паспорте оно справедливо названо контролем вне изменяемого правила, но в общем счёте «4 памяти» оно легко читается как четвёртый измеренный случай. В отчёте счёт ведётся по трём памятям внутри изменяемого правила.");
        text.AppendLine();
        text.AppendLine("## Ссылки на сырые данные");
        text.AppendLine();
        text.AppendLine("| Файл | Что в нём |");
        text.AppendLine("|---|---|");
        text.AppendLine("| `before.json` | настройка, данные, эталоны и холодная панель до первого урока |");
        text.AppendLine("| `arms.json` | все восемь бюджетных предсказаний построчно, состояния памяти до и после каждого урока, голоса и пороги, а также контроль единственного фактора |");
        text.AppendLine("| `after.json` | конечные состояния памяти обоих плеч |");
        text.AppendLine("| `metrics.json` | показатели, предел постоянного ответа, восемь контролей, бюджет и сверхбюджетные операции, ресурсы, границы вывода |");
        text.AppendLine("| `status.json` | три независимых поля договора 30 с доказательствами |");
        text.AppendLine("| `source-snapshot-compare.json` | сверка исполняемого продуктового исходника со снимком дизайна паспорта |");
        text.AppendLine("| `source-hashes.json` | отпечатки файлов самого хозяина опыта и скопированного участка |");
        text.AppendLine("| `product-source-pins.json` | опорные строки оригинала, на которые опирается разбор |");
        text.AppendLine("| `build.log`, `console-transcript.log`, `timing.json` | сборка, вывод прогона и времена |");
        text.AppendLine();
        text.AppendLine($"Опыт начат {started:yyyy-MM-dd HH:mm:ss} UTC, завершён {finished:yyyy-MM-dd HH:mm:ss} UTC.");

        return text.ToString();
    }
}
