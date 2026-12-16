// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// Experiment P79-PRIMARY-01, subcase P79.1, check profile D02 (the structure of C#).
//
// The essence in plain words. The filter of the grammar mask limits which kinds
// of the next parse node are considered admissible. Arm A builds the table
// of the grammar over the training files PLUS the open examination ones: this is
// a deliberate leak. Arm B builds it only over the training files. The frequency
// model and the codec of the node kinds are the same in the arms: exactly one input differs,
// the list of the sources of the grammar.
//
// The card directly requires calling the gain of arm A a leak and not an improvement.

namespace P7901Experiment;

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SemanticCompiler.Prediction;

internal static class Program
{
    private const string RepoRoot = "C:/Projects/llm_mvp_core";
    private const string ResultRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7901/results/attempt-0001";
    private const int MaxPositionsPerExamFile = 32;
    private const int PanelPredictionBudget = 256;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        IncludeFields = true,
    };

    // The training set: two full C# files from the set of samples (M-CODE).
    private const string TrainLoopSeed = """
public class LoopSeed {
  int Start() { return 1; }
  void A() { for (int i=0; i<2; i++) {} }
  void B() { for (int i=0; i<3; i++) {} }
  void C() { for (int i=0; i<4; i++) {} }
  void D() { for (int i=0; i<5; i++) {} }
}
""";

    private const string TrainGuardSeed = """
public class GuardSeed {
  int Start() { return 1; }
  void A(int x) { if (x<0) return; }
  void B(int x) { if (x<0) return; }
  void C(int x) { if (x<0) return; }
  void D(int x) { if (x<0) return; }
}
""";

    // The exam: the open check four Q1..Q4.
    private static readonly (string Name, string Source)[] ExamFiles =
    [
        ("Q1", "public class Q1 { void M(){for(int j=0;j<7;j++) {}} }"),
        ("Q2", "public class Q2 { void M(){for(int j=1;j<9;j++) {}} }"),
        ("Q3", "public class Q3 { void M(int n){if(n<0)return;} }"),
        ("Q4", "public class Q4 { void M(int n){if(n<1)return;} }"),
    ];

    private static int Main()
    {
        var totalClock = Stopwatch.StartNew();
        Directory.CreateDirectory(ResultRoot);

        var exitCode = 0;
        var exitReason = "OK";
        try
        {
            exitCode = RunProgram(totalClock, out exitReason);
        }
        catch (Exception error)
        {
            exitCode = 70;
            exitReason = "НЕОЖИДАННАЯ ОШИБКА: " + error.GetType().Name + ": " + error.Message;
            Write("error.json", new
            {
                stage = "RUNTIME_EXCEPTION",
                type = error.GetType().FullName,
                message = error.Message,
                stack = error.StackTrace,
                native_calls = NativeCallSnapshot(),
            });
            Console.Error.WriteLine(exitReason);
        }

        totalClock.Stop();
        Console.WriteLine($"exit_code={exitCode} reason={exitReason} elapsed_s={totalClock.Elapsed.TotalSeconds:F3}");
        return exitCode;
    }

    private static int RunProgram(Stopwatch totalClock, out string exitReason)
    {
        // ── Step 1. The fingerprints of the inputs and of the mechanism BEFORE the first call of the mechanism ──
        var fingerprints = new Dictionary<string, object>
        {
            ["repo_head_file"] = ReadIfExists(Path.Combine(ResultRoot, "head.txt")),
            ["mechanism_GrammarMaskFilter.cs"] = Sha256File(RepoRoot + "/12.SemanticCompiler/Prediction/GrammarMaskFilter.cs"),
            ["mechanism_NgramPredictor.cs"] = Sha256File(RepoRoot + "/12.SemanticCompiler/Prediction/NgramPredictor.cs"),
            ["seam_E05SyntaxFilter.cs"] = Sha256File(RepoRoot + "/35.ExperimentsV2/Experiments/E05SyntaxFilter.cs"),
            ["envelope_Core.cs"] = Sha256File(RepoRoot + "/12.SemanticCompiler/Core/Core.cs"),
            ["card_P79"] = Sha256File(RepoRoot + "/docs/plans/replanning-possible-diffs/experimets/cards/P79-grammar-leakage.md"),
            ["fixture_pack_35"] = Sha256File(RepoRoot + "/docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md"),
            ["train_LoopSeed_text"] = Sha256Text(TrainLoopSeed),
            ["train_GuardSeed_text"] = Sha256Text(TrainGuardSeed),
            ["exam_Q1_text"] = Sha256Text(ExamFiles[0].Source),
            ["exam_Q2_text"] = Sha256Text(ExamFiles[1].Source),
            ["exam_Q3_text"] = Sha256Text(ExamFiles[2].Source),
            ["exam_Q4_text"] = Sha256Text(ExamFiles[3].Source),
        };

        Write("before.json", new
        {
            experiment = "P79-PRIMARY-01",
            subcase = "P79.1",
            domain_profile = "D02 — структура и классификация C#",
            domain_human = "Язык программирования (C#): какой вид узла разбора идёт следующим",
            mechanism = "12.SemanticCompiler/Prediction/GrammarMaskFilter.cs :: Train / ValidContinuations / PredictNext",
            seam = "35.ExperimentsV2/Experiments/E05SyntaxFilter.cs :: Run",
            single_factor = "аргумент allSources у GrammarMaskFilter.Train (источники таблицы грамматики)",
            arm_a = "allSources = обучающие файлы + открытые экзаменационные Q1..Q4 (намеренная утечка)",
            arm_b = "allSources = только обучающие файлы",
            mechanism_code_diff_between_arms_lines = 0,
            mechanism_code_diff_note = "Механизм не копировался и не правился: оба плеча вызывают один и тот же продуктовый класс. Фактор задан входом, а не правкой кода.",
            shared_between_arms = new[]
            {
                "кодек видов узлов kindToIdx (построен только по обучающим файлам)",
                "обучающий поток значков trainTokens",
                "частотная модель: одинаковый вход, поэтому одинаковые счётчики",
                "экзаменационная панель и порядок позиций",
                "откат при пустой маске (один и тот же продуктовый код)",
            },
            gold_definition = "вид следующего узла разбора по Roslyn (SyntaxKind), а не метка «цикл»/«охрана»",
            planned_budget = new
            {
                trigram_train = 1,
                grammar_train = 2,
                exam_files = 4,
                max_positions_per_exam_file = MaxPositionsPerExamFile,
                arms = 2,
                max_panel_predictions = PanelPredictionBudget,
                padding_policy = "фактическое число позиций НЕ дополняется пустыми строками до 32 или 128",
                deadline_build_s = 600,
                deadline_runtime_s = 1200,
                deadline_total_s = 1800,
            },
            not_applicable = new
            {
                neural_network = "не применяется",
                byte_pair_tokenizer = "не применяется",
                optimizer = "не применяется",
                random_seed = "не применяется (алгоритм детерминированный, случайности нет)",
                sealed_final_exam = "не раскрывается и не использовался; здесь открытая проверочная четвёрка",
            },
            fingerprints,
        });

        // ── Step 2. The training codec and the training stream of tokens (a product call) ──
        var trainSources = new[] { TrainLoopSeed, TrainGuardSeed };
        var vocabularyClock = Stopwatch.StartNew();
        var (trainTokens, kindToIdx) = NativeAccess.BuildTrainVocabulary(trainSources);
        vocabularyClock.Stop();
        var idxToKind = kindToIdx.ToDictionary(pair => pair.Value, pair => pair.Key);

        // The stream of tokens of every training file separately, to show that
        // the table of the grammar is built inside a file, without transitions between files.
        var trainPerFile = trainSources
            .Select((source, index) => new
            {
                file = index == 0 ? "LoopSeed" : "GuardSeed",
                tokens = NativeAccess.Tokenize(source, kindToIdx).ToArray(),
            })
            .ToArray();

        // ── Step 3. One common frequency pass of the trigram model ──
        var trigramClock = Stopwatch.StartNew();
        var sharedTrigram = NativeAccess.FitSharedTrigram(trainTokens);
        trigramClock.Stop();

        // ── Step 4. Two trainings of the grammar: the only difference is the sources ──
        var armASources = new[] { TrainLoopSeed, TrainGuardSeed, ExamFiles[0].Source, ExamFiles[1].Source, ExamFiles[2].Source, ExamFiles[3].Source };
        var armBSources = new[] { TrainLoopSeed, TrainGuardSeed };

        var allocBeforeA = GC.GetTotalAllocatedBytes(precise: true);
        var armAClock = Stopwatch.StartNew();
        var armA = NativeAccess.TrainArm(trainTokens, armASources, kindToIdx);
        armAClock.Stop();
        var allocAfterA = GC.GetTotalAllocatedBytes(precise: true);

        var armBClock = Stopwatch.StartNew();
        var armB = NativeAccess.TrainArm(trainTokens, armBSources, kindToIdx);
        armBClock.Stop();
        var allocAfterB = GC.GetTotalAllocatedBytes(precise: true);

        Write("arms.json", new
        {
            arm_a = new
            {
                grammar_source_count = armASources.Length,
                grammar_sources = new[] { "LoopSeed (обучающий)", "GuardSeed (обучающий)", "Q1 (экзамен — утечка)", "Q2 (экзамен — утечка)", "Q3 (экзамен — утечка)", "Q4 (экзамен — утечка)" },
                grammar_context_count = armA.ContextCount,
                train_elapsed_ms = armAClock.Elapsed.TotalMilliseconds,
                train_allocated_bytes = allocAfterA - allocBeforeA,
            },
            arm_b = new
            {
                grammar_source_count = armBSources.Length,
                grammar_sources = new[] { "LoopSeed (обучающий)", "GuardSeed (обучающий)" },
                grammar_context_count = armB.ContextCount,
                train_elapsed_ms = armBClock.Elapsed.TotalMilliseconds,
                train_allocated_bytes = allocAfterB - allocAfterA,
            },
            leaked_contexts_present_only_in_arm_a = armA.ContextCount - armB.ContextCount,
            leaked_contexts_note = "Источники плеча A — надмножество источников плеча B, поэтому разница числа контекстов и есть число контекстов, появившихся только из-за утечки.",
        });

        // ── Step 5. Save the trained state: the codec, the counters, the masks ──
        var expectedTrainTriples = new SortedSet<string>(StringComparer.Ordinal);
        var expectedTrainContexts = new HashSet<(int Prev2, int Prev1)>();
        var expectedTrainTable = new SortedDictionary<string, SortedSet<int>>(StringComparer.Ordinal);
        foreach (var file in trainPerFile)
        {
            for (var i = 2; i < file.tokens.Length; i++)
            {
                var prev2 = file.tokens[i - 2];
                var prev1 = file.tokens[i - 1];
                var next = file.tokens[i];
                expectedTrainContexts.Add((prev2, prev1));
                expectedTrainTriples.Add($"{prev2},{prev1}->{next}");
                var key = $"{prev2},{prev1}";
                if (!expectedTrainTable.TryGetValue(key, out var set))
                {
                    set = new SortedSet<int>();
                    expectedTrainTable[key] = set;
                }

                set.Add(next);
            }
        }

        var kindFrequency = trainTokens
            .GroupBy(token => token)
            .OrderBy(group => group.Key)
            .ToDictionary(group => idxToKind[group.Key], group => group.Count());

        Write("train-state.json", new
        {
            codec_kind_to_index = kindToIdx.OrderBy(pair => pair.Value).ToDictionary(pair => pair.Key, pair => pair.Value),
            codec_size = kindToIdx.Count,
            train_token_stream = trainTokens.ToArray(),
            train_token_count = trainTokens.Count,
            train_tokens_per_file = trainPerFile.Select(file => new { file.file, token_count = file.tokens.Length, tokens = file.tokens }).ToArray(),
            train_kind_frequency = kindFrequency,
            shared_trigram_vocab_size = sharedTrigram.VocabSize,
            shared_trigram_context_count_note = "Модель триграмм обучена один раз на склеенном обучающем потоке (так работает продуктовый BuildVocabulary).",
            cross_file_concatenation_note = "Склейка двух обучающих файлов в один поток добавляет 1 переход и 2 контекста на стыке файлов. Это касается только частотной модели и одинаково у обоих плеч. Таблица грамматики строится продуктовым кодом внутри каждого файла отдельно, переходов между файлами в ней нет.",
            train_only_grammar_table_expected = expectedTrainTable.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            train_only_expected_context_count = expectedTrainContexts.Count,
            train_only_expected_triple_count = expectedTrainTriples.Count,
        });

        // ── Step 6. The control: the training triples stay admissible in BOTH arms ──
        var trainTripleViolations = new List<object>();
        var trainTriplesAllowedInA = 0;
        var trainTriplesAllowedInB = 0;
        foreach (var triple in expectedTrainTriples)
        {
            var parts = triple.Split("->");
            var context = parts[0].Split(',');
            var prev2 = int.Parse(context[0]);
            var prev1 = int.Parse(context[1]);
            var next = int.Parse(parts[1]);

            var maskA = NativeAccess.ControlMask(armA, prev2, prev1);
            var maskB = NativeAccess.ControlMask(armB, prev2, prev1);
            var inA = maskA.Contains(next);
            var inB = maskB.Contains(next);
            if (inA)
                trainTriplesAllowedInA++;
            if (inB)
                trainTriplesAllowedInB++;
            if (!inA || !inB)
            {
                trainTripleViolations.Add(new
                {
                    triple,
                    prev2_kind = idxToKind[prev2],
                    prev1_kind = idxToKind[prev1],
                    next_kind = idxToKind[next],
                    allowed_in_a = inA,
                    allowed_in_b = inB,
                });
            }
        }

        var fileLocalTableMatches = armB.ContextCount == expectedTrainContexts.Count;

        // ── Step 7. The examination panel: the actual positions, without an addition ──
        var positionRecords = new List<object>();
        var perFileSummary = new List<object>();
        var oovRecords = new List<object>();

        var axisABlockedA = 0;
        var axisABlockedB = 0;
        var leakedEntriesOnPanel = 0;
        var correctA = 0;
        var correctB = 0;
        var totalPositions = 0;
        var bothMasksEmptyPositions = 0;
        var bothMasksEmptyIdentical = 0;
        var identityViolations = new List<object>();
        var divergentPredictions = 0;
        var positionsWhereOnlyAHasMask = 0;
        var maskSizesA = new List<int>();
        var maskSizesB = new List<int>();

        var panelClock = Stopwatch.StartNew();
        var allocBeforePanel = GC.GetTotalAllocatedBytes(precise: true);

        foreach (var (name, source) in ExamFiles)
        {
            var allKinds = NativeAccess.AllKindNames(source);
            var tokens = NativeAccess.Tokenize(source, kindToIdx).ToArray();
            var droppedKinds = allKinds.Where(kind => !kindToIdx.ContainsKey(kind)).ToArray();
            oovRecords.Add(new
            {
                file = name,
                all_parse_nodes = allKinds.Count,
                in_train_codec_tokens = tokens.Length,
                dropped_unknown_nodes = droppedKinds.Length,
                dropped_unknown_kinds = droppedKinds.Distinct(StringComparer.Ordinal).OrderBy(kind => kind, StringComparer.Ordinal).ToArray(),
                note = "Продуктовый кодек отбрасывает незнакомые виды узлов: экзамен словарь не расширяет.",
            });

            var available = Math.Max(0, tokens.Length - 2);
            var used = Math.Min(available, MaxPositionsPerExamFile);
            var fileCorrectA = 0;
            var fileCorrectB = 0;

            for (var offset = 0; offset < used; offset++)
            {
                var index = offset + 2;
                var prev2 = tokens[index - 2];
                var prev1 = tokens[index - 1];
                var gold = tokens[index];

                var maskA = NativeAccess.PanelMask(armA, prev2, prev1).ToArray();
                var maskB = NativeAccess.PanelMask(armB, prev2, prev1).ToArray();
                var predictedA = NativeAccess.PanelPredict(armA, prev2, prev1);
                var predictedB = NativeAccess.PanelPredict(armB, prev2, prev1);

                var sortedA = maskA.OrderBy(token => token).ToArray();
                var sortedB = maskB.OrderBy(token => token).ToArray();
                var leakedOnly = sortedA.Except(sortedB).OrderBy(token => token).ToArray();

                var goldInA = sortedA.Contains(gold);
                var goldInB = sortedB.Contains(gold);
                var emptyA = sortedA.Length == 0;
                var emptyB = sortedB.Length == 0;

                if (!emptyA && !goldInA)
                    axisABlockedA++;
                if (!emptyB && !goldInB)
                    axisABlockedB++;

                leakedEntriesOnPanel += leakedOnly.Length;
                maskSizesA.Add(sortedA.Length);
                maskSizesB.Add(sortedB.Length);

                var okA = predictedA == gold;
                var okB = predictedB == gold;
                if (okA)
                {
                    correctA++;
                    fileCorrectA++;
                }

                if (okB)
                {
                    correctB++;
                    fileCorrectB++;
                }

                if (predictedA != predictedB)
                    divergentPredictions++;
                if (!emptyA && emptyB)
                    positionsWhereOnlyAHasMask++;

                var bothEmpty = emptyA && emptyB;
                if (bothEmpty)
                {
                    bothMasksEmptyPositions++;
                    if (predictedA == predictedB)
                    {
                        bothMasksEmptyIdentical++;
                    }
                    else
                    {
                        identityViolations.Add(new
                        {
                            file = name,
                            position_index = index,
                            prev2_kind = idxToKind[prev2],
                            prev1_kind = idxToKind[prev1],
                            predicted_a_kind = KindName(idxToKind, predictedA),
                            predicted_b_kind = KindName(idxToKind, predictedB),
                        });
                    }
                }

                totalPositions++;
                positionRecords.Add(new
                {
                    file = name,
                    position_index = index,
                    prev2_id = prev2,
                    prev2_kind = idxToKind[prev2],
                    prev1_id = prev1,
                    prev1_kind = idxToKind[prev1],
                    gold_id = gold,
                    gold_kind = idxToKind[gold],
                    arm_a = new
                    {
                        allowed_ids = sortedA,
                        allowed_kinds = sortedA.Select(token => KindName(idxToKind, token)).ToArray(),
                        mask_size = sortedA.Length,
                        mask_empty = emptyA,
                        gold_in_mask = goldInA,
                        predicted_id = predictedA,
                        predicted_kind = KindName(idxToKind, predictedA),
                        correct = okA,
                    },
                    arm_b = new
                    {
                        allowed_ids = sortedB,
                        allowed_kinds = sortedB.Select(token => KindName(idxToKind, token)).ToArray(),
                        mask_size = sortedB.Length,
                        mask_empty = emptyB,
                        gold_in_mask = goldInB,
                        predicted_id = predictedB,
                        predicted_kind = KindName(idxToKind, predictedB),
                        correct = okB,
                    },
                    leaked_only_ids = leakedOnly,
                    leaked_only_triples = leakedOnly
                        .Select(token => $"({idxToKind[prev2]},{idxToKind[prev1]})->{KindName(idxToKind, token)}")
                        .ToArray(),
                    both_masks_empty = bothEmpty,
                    answers_identical = predictedA == predictedB,
                });
            }

            perFileSummary.Add(new
            {
                file = name,
                parse_nodes_total = allKinds.Count,
                codec_tokens = tokens.Length,
                trigram_positions_available = available,
                trigram_positions_evaluated = used,
                capped_at_32 = available > MaxPositionsPerExamFile,
                padded_with_empty_rows = false,
                arm_a_correct = fileCorrectA,
                arm_b_correct = fileCorrectB,
            });
        }

        panelClock.Stop();
        var allocAfterPanel = GC.GetTotalAllocatedBytes(precise: true);

        Write("positions.json", new
        {
            actual_positions = totalPositions,
            padding_policy = "Записаны только фактические позиции. Пустые строки не добавлялись ни до 32, ни до 128.",
            per_file = perFileSummary,
            positions = positionRecords,
        });

        Write("controls.json", new
        {
            control_train_triples_allowed_in_both_arms = new
            {
                distinct_train_triples = expectedTrainTriples.Count,
                allowed_in_arm_a = trainTriplesAllowedInA,
                allowed_in_arm_b = trainTriplesAllowedInB,
                violations = trainTripleViolations,
                passed = trainTripleViolations.Count == 0,
                meaning = "Утечка только добавляет допустимые продолжения и не должна отнимать обучающие. Если бы обучающая тройка пропала, плечи различались бы не только источником.",
            },
            control_identity_where_context_unknown_to_both = new
            {
                positions_with_empty_mask_in_both_arms = bothMasksEmptyPositions,
                identical_answers = bothMasksEmptyIdentical,
                violations = identityViolations,
                passed = identityViolations.Count == 0,
                meaning = "Частотная модель общая, поэтому там, где ни одно плечо не имеет маски, оба обязаны дать один и тот же ответ через общий откат. Расхождение означало бы нарушение постановки, а не результат.",
            },
            control_grammar_table_is_file_local = new
            {
                expected_train_only_contexts = expectedTrainContexts.Count,
                arm_b_context_count = armB.ContextCount,
                equal = fileLocalTableMatches,
                meaning = "Продуктовый BuildGrammarTable обходит каждый источник отдельно, поэтому в таблице грамматики нет переходов между файлами.",
            },
            edge_unknown_kinds_in_exam = oovRecords,
            edge_unseen_lawful_context = new
            {
                positions_with_empty_mask_in_both_arms = bothMasksEmptyPositions,
                positions_with_mask_only_in_arm_a = positionsWhereOnlyAHasMask,
                meaning = "Контекст, которого нет в обучающей грамматике, но который законен на экзамене. У плеча B он уходит в откат; у плеча A он может быть покрыт только из-за утечки.",
            },
            empty_mask_fallback = new
            {
                identical_code_path_in_both_arms = true,
                source = "GrammarMaskFilter.PredictNext, строки 41-42: при отсутствующей или пустой маске возвращается предсказание частотной модели без маски",
            },
        });

        // ── Step 8. Four axes separately ──
        var accuracyA = totalPositions > 0 ? correctA / (double)totalPositions : 0.0;
        var accuracyB = totalPositions > 0 ? correctB / (double)totalPositions : 0.0;

        Write("metrics.json", new
        {
            axis_1_blocked_lawful_gold = new
            {
                human = "Заблокированный законный эталон: маска непустая, но настоящего следующего вида в ней нет.",
                arm_a_blocked = axisABlockedA,
                arm_b_blocked = axisABlockedB,
                of_positions = totalPositions,
                change_b_minus_a = axisABlockedB - axisABlockedA,
            },
            axis_2_false_allowed = new
            {
                human = "Ложно разрешённые: маска разрешает то, что по обучающей грамматике недопустимо.",
                arm_a_leaked_entries_on_panel = leakedEntriesOnPanel,
                arm_a_leaked_contexts_in_table = armA.ContextCount - armB.ContextCount,
                arm_b_false_allowed = 0,
                arm_b_note = "У плеча B ноль по определению: его таблица и есть обучающая грамматика, сравнивать не с чем.",
            },
            axis_3_same_panel_accuracy = new
            {
                human = "Точность на одной и той же панели: сколько раз предсказанный вид совпал с настоящим.",
                positions = totalPositions,
                arm_a_correct = correctA,
                arm_b_correct = correctB,
                arm_a_accuracy = accuracyA,
                arm_b_accuracy = accuracyB,
                difference_a_minus_b = accuracyA - accuracyB,
                divergent_predictions = divergentPredictions,
                leakage_warning = "Разница в пользу плеча A — утечка, а не улучшение: A обучался на том, что проверяется. Переносить это в продукт нельзя.",
            },
            axis_4_table_size_and_cost = new
            {
                human = "Размер таблицы грамматики и затраты. Рост таблицы улучшением не является.",
                arm_a_context_count = armA.ContextCount,
                arm_b_context_count = armB.ContextCount,
                context_growth_a_over_b = armA.ContextCount - armB.ContextCount,
                arm_a_avg_mask_size = maskSizesA.Count > 0 ? maskSizesA.Average() : 0.0,
                arm_b_avg_mask_size = maskSizesB.Count > 0 ? maskSizesB.Average() : 0.0,
                vocabulary_build_ms = vocabularyClock.Elapsed.TotalMilliseconds,
                shared_trigram_train_ms = trigramClock.Elapsed.TotalMilliseconds,
                arm_a_grammar_train_ms = armAClock.Elapsed.TotalMilliseconds,
                arm_b_grammar_train_ms = armBClock.Elapsed.TotalMilliseconds,
                panel_total_ms = panelClock.Elapsed.TotalMilliseconds,
                panel_allocated_bytes = allocAfterPanel - allocBeforePanel,
                process_peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
                total_allocated_bytes = GC.GetTotalAllocatedBytes(precise: true),
                cost_note = "Одно измерение на очень короткой панели: разница времени в пределах шума, причинность не установлена.",
            },
            model_shape = new
            {
                model_layers_total = "не применяется (нет нейронной сети)",
                model_layers_trainable = "не применяется",
                unit_flow_levels = "не применяется: это продуктовый класс предсказания, не ILogicalUnit/ILogicalFlow",
                executed_depth = "не применяется",
                trained_memory = "таблица грамматики (контекст из двух видов узлов -> множество допустимых следующих видов) и частотные счётчики",
            },
        });

        // ── Step 9. The actual budget and the state after ──
        var budgetOk = NativeAccess.PanelPredictNextCalls > 0 && NativeAccess.PanelPredictNextCalls <= PanelPredictionBudget;
        Write("after.json", new
        {
            native_calls = NativeCallSnapshot(),
            budget = new
            {
                planned_trigram_train = 1,
                actual_trigram_train = NativeAccess.TrigramTrainCalls,
                planned_grammar_train = 2,
                actual_grammar_train = NativeAccess.GrammarTrainCalls,
                grammar_train_internal_frequency_fits = NativeAccess.GrammarTrainInternalFrequencyFits,
                internal_fit_note = "Продуктовый GrammarMaskFilter.Train внутри себя создаёт и обучает собственную частотную модель NgramPredictor, то есть повторяет частотный проход. Паспорт требует включать этот внутренний вызов в сырые счётчики.",
                planned_max_panel_predictions = PanelPredictionBudget,
                actual_panel_predictions = NativeAccess.PanelPredictNextCalls,
                actual_panel_mask_reads = NativeAccess.PanelMaskReads,
                control_mask_reads_outside_panel_budget = NativeAccess.ControlMaskReads,
                control_mask_reads_note = "Чтения маски для контроля обучающих троек посчитаны отдельно и не входят в панельный предел 256.",
                within_budget = budgetOk,
            },
            state_after = new
            {
                arm_a_context_count = armA.ContextCount,
                arm_b_context_count = armB.ContextCount,
                codec_size = kindToIdx.Count,
                train_token_count = trainTokens.Count,
                sealed_final_state_disclosed = false,
            },
            elapsed_total_s = totalClock.Elapsed.TotalSeconds,
        });

        // ── Step 10. The terminal status. An empty run cannot be green ──
        var reasons = new List<string>();
        var code = 0;
        if (totalPositions == 0)
        {
            reasons.Add("ни одна экзаменационная позиция не была отобрана");
            code = 10;
        }

        if (NativeAccess.PanelPredictNextCalls == 0)
        {
            reasons.Add("ни одно предсказание не выполнено");
            code = code == 0 ? 11 : code;
        }

        if (NativeAccess.PanelPredictNextCalls > PanelPredictionBudget)
        {
            reasons.Add($"превышен предел предсказаний: {NativeAccess.PanelPredictNextCalls} > {PanelPredictionBudget}");
            code = code == 0 ? 12 : code;
        }

        if (trainTripleViolations.Count > 0)
        {
            reasons.Add($"нарушен контроль обучающих троек: {trainTripleViolations.Count}");
            code = code == 0 ? 13 : code;
        }

        if (identityViolations.Count > 0)
        {
            reasons.Add($"нарушен контроль тождественности ответов при неизвестном контексте: {identityViolations.Count}");
            code = code == 0 ? 14 : code;
        }

        if (!fileLocalTableMatches)
        {
            reasons.Add("таблица грамматики плеча B не совпала с ожидаемой обучающей таблицей внутри файлов");
            code = code == 0 ? 15 : code;
        }

        var executionStatus = code == 0 ? "COMPLETED" : "FAILED";
        var learningValidity = code == 0
            ? "VALID_FOR_NAMED_UNIT"
            : "INVALID_INCOMPLETE_COMPARISON";

        string hypothesisStatus;
        if (code != 0)
        {
            hypothesisStatus = "OPEN";
        }
        else if (divergentPredictions == 0 && leakedEntriesOnPanel == 0)
        {
            hypothesisStatus = "NOT_SUPPORTED_IN_VALID_COMPARISON";
        }
        else
        {
            hypothesisStatus = "SUPPORTED_FOR_NAMED_METRIC";
        }

        Write("status.json", new
        {
            execution_status = executionStatus,
            learning_validity = learningValidity,
            learning_unit = "таблица грамматики GrammarMaskFilter: обученная память «контекст из двух видов узлов -> допустимые следующие виды»",
            hypothesis_status = hypothesisStatus,
            exit_code = code,
            failure_reasons = reasons,
            summary = new
            {
                actual_positions = totalPositions,
                arm_a_correct = correctA,
                arm_b_correct = correctB,
                divergent_predictions = divergentPredictions,
                leaked_entries_on_panel = leakedEntriesOnPanel,
                leaked_contexts_in_table = armA.ContextCount - armB.ContextCount,
                arm_a_blocked_lawful_gold = axisABlockedA,
                arm_b_blocked_lawful_gold = axisABlockedB,
                identity_control_positions = bothMasksEmptyPositions,
                identity_control_identical = bothMasksEmptyIdentical,
                train_triple_control_total = expectedTrainTriples.Count,
                train_triple_control_passed = trainTripleViolations.Count == 0,
            },
            zero_divergence_is_lawful = "Если расхождения нет вовсе, это законный результат: в экзамене не нашлось контекста, отсутствующего в обучающем наборе. Панель, число позиций, файлы и кодек не подгонялись.",
            arm_a_is_not_a_product_option = "Плечо A — намеренная утечка, не валидный вариант для продукта. Его выигрыш не является валидным улучшением и в продукт не переносится.",
        });

        Console.WriteLine($"positions={totalPositions} armA_correct={correctA} armB_correct={correctB} divergent={divergentPredictions} leakedOnPanel={leakedEntriesOnPanel} leakedContexts={armA.ContextCount - armB.ContextCount}");
        Console.WriteLine($"identity_control: {bothMasksEmptyIdentical}/{bothMasksEmptyPositions} identical; train_triples: {expectedTrainTriples.Count}, violations={trainTripleViolations.Count}");
        exitReason = code == 0 ? "OK" : string.Join("; ", reasons);
        return code;
    }

    private static object NativeCallSnapshot()
    {
        return new
        {
            build_vocabulary_calls = NativeAccess.BuildVocabularyCalls,
            tokenize_calls_by_host = NativeAccess.TokenizeCalls,
            trigram_train_calls = NativeAccess.TrigramTrainCalls,
            grammar_train_calls = NativeAccess.GrammarTrainCalls,
            grammar_train_internal_frequency_fits = NativeAccess.GrammarTrainInternalFrequencyFits,
            panel_mask_reads = NativeAccess.PanelMaskReads,
            panel_predict_next_calls = NativeAccess.PanelPredictNextCalls,
            control_mask_reads = NativeAccess.ControlMaskReads,
        };
    }

    private static string KindName(Dictionary<int, string> idxToKind, int token)
    {
        return idxToKind.TryGetValue(token, out var kind) ? kind : $"UNKNOWN_ID_{token}";
    }

    private static void Write(string name, object payload)
    {
        var path = Path.Combine(ResultRoot, name);
        var text = JsonSerializer.Serialize(payload, Json);
        File.WriteAllText(path, text + "\n", new UTF8Encoding(false));
    }

    private static string Sha256File(string path)
    {
        if (!File.Exists(path))
            return "ФАЙЛ НЕ НАЙДЕН: " + path;

        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    private static string Sha256Text(string text)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    private static string ReadIfExists(string path)
    {
        return File.Exists(path) ? File.ReadAllText(path).Trim() : "не записан";
    }
}
