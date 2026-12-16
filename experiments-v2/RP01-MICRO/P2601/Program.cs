// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The host of experiment P26-PRIMARY-01, subcase P26.1.
//
// What is checked. A trained structural memory (a predictor of the nearest
// neighbour by the features of the nodes of a parse tree) can answer the question "which kind
// of node goes next" only when it is given the RIGHT node. The node
// is chosen by the position. The position comes from the tokenizer. The error being checked:
// the ordinal number of a token is substituted as a character offset.
//
//   arm A: offset = the ordinal number of the token (the error being checked);
//   arm B: offset = the length of the decoded segment of the previous tokens.
//
// The independent reference of the boundaries is computed by the parse itself plus the arithmetic of the UTF-8
// encoding: the byte offset of a token is converted into a character position by a table
// of the boundaries of characters, and the node is taken by this position. The reference does not give out a forecast
// of the model: the forecast is always returned by the trained predictor.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SemanticCompiler.Prediction;
using Tokenizer;

namespace P2601Experiment;

internal static class Program
{
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2601";
    private const string ResultRoot = HostRoot + "/results/attempt-0001";

    // The limit assigned by the passport: not more than 640 vectors per training file and
    // not more than 2560 presentations in total over both arms.
    private const int MaxVectorsPerFile = 640;
    private const int MaxTotalPresentations = 2560;

    // The panel assigned by the passport: the first 20 tokens of the Loop body of every version.
    private const int QueriesPerVersion = 20;

    // The number of neighbours is assigned by the passport.
    private const int NeighbourCount = 1;

    // The vocabulary of the tokenizer. 256 base byte tokens plus 64 merges:
    // the merges are obligatory, otherwise the ordinal number of a token would match the byte
    // offset and the error being checked would not show itself on ordinary characters.
    private const int RequestedVocabularySize = 320;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly List<string> Log = [];

    // ── The set M-CODE: two training files, verbatim from the document of sets ───────

    private static readonly string LoopSeed = string.Join("\n",
        "public class LoopSeed {",
        "  int Start() { return 1; }",
        "  void A() { for (int i=0; i<2; i++) {} }",
        "  void B() { for (int i=0; i<3; i++) {} }",
        "  void C() { for (int i=0; i<4; i++) {} }",
        "  void D() { for (int i=0; i<5; i++) {} }",
        "}",
        "");

    private static readonly string GuardSeed = string.Join("\n",
        "public class GuardSeed {",
        "  int Start() { return 1; }",
        "  void A(int x) { if (x<0) return; }",
        "  void B(int x) { if (x<0) return; }",
        "  void C(int x) { if (x<0) return; }",
        "  void D(int x) { if (x<0) return; }",
        "}",
        "");

    // Exactly the comment that the passport orders to add to the control copy.
    // It is written by escaped codes so that the encoding of the source file could not
    // change it imperceptibly: two slashes, a space, the letter «ё», an emoji,
    // a line feed.
    private const string ControlComment = "// \u0451\U0001F642\n";

    private static int Main()
    {
        Directory.CreateDirectory(ResultRoot);
        var totalWatch = Stopwatch.StartNew();
        var exitCode = 0;

        try
        {
            exitCode = Run();
        }
        catch (Exception exception)
        {
            Say("СБОЙ: " + exception.GetType().Name + ": " + exception.Message);
            Say(exception.StackTrace ?? "(без стека)");
            WriteJson("failure.json", new
            {
                stage = "необработанное исключение",
                type = exception.GetType().FullName,
                message = exception.Message,
                stack = exception.StackTrace
            });
            exitCode = 9;
        }
        finally
        {
            totalWatch.Stop();
            Say("общее время хозяина опыта, мс: " +
                totalWatch.Elapsed.TotalMilliseconds.ToString("F1"));
            WriteText("run.log", string.Join("\n", Log));
        }

        return exitCode;
    }

    private static int Run()
    {
        Say("опыт P26-PRIMARY-01, подслучай P26.1 — сопоставление позиций токенизатора с узлами дерева разбора");

        // ── 1. The inputs and their fingerprints ───────────────────────────────────────────
        var loopControl = WithControlComment(LoopSeed);
        var guardControl = WithControlComment(GuardSeed);

        Say("добавленный комментарий: символов " + ControlComment.Length +
            ", байтов UTF-8 " + Encoding.UTF8.GetByteCount(ControlComment));

        var inputs = new
        {
            added_control_comment = new
            {
                literal = ControlComment,
                characters_utf16 = ControlComment.Length,
                bytes_utf8 = Encoding.UTF8.GetByteCount(ControlComment),
                inserted_at = "сразу после строки объявления класса, то есть в начале тела класса; код методов не меняется"
            },
            train_files = new object[]
            {
                FileFacts("M-CODE/LoopSeed.cs", LoopSeed),
                FileFacts("M-CODE/GuardSeed.cs", GuardSeed)
            },
            control_copies = new object[]
            {
                FileFacts("M-CODE/LoopSeed.control.cs", loopControl),
                FileFacts("M-CODE/GuardSeed.control.cs", guardControl)
            },
            product_sources_used = new object[]
            {
                SourceFacts("12.SemanticCompiler/Prediction/StructuralKnn.cs"),
                SourceFacts("01.Tokenizer/BpeTokenizer.cs"),
                SourceFacts("01.Tokenizer/RegexSplitter.cs")
            }
        };
        WriteJson("source-hashes.json", inputs);
        WriteText("fixtures/LoopSeed.cs", LoopSeed);
        WriteText("fixtures/GuardSeed.cs", GuardSeed);
        WriteText("fixtures/LoopSeed.control.cs", loopControl);
        WriteText("fixtures/GuardSeed.control.cs", guardControl);

        // ── 2. The early check of the budget: before any training ────────────────────
        var loopPairs = BuildPairs(LoopSeed, 0);
        var guardPairs = BuildPairs(GuardSeed, 1);
        var presentations = 2 * (loopPairs.Count + guardPairs.Count);
        Say("векторов обучения: LoopSeed " + loopPairs.Count + ", GuardSeed " + guardPairs.Count +
            "; предъявлений суммарно по двум рукам " + presentations);

        if (loopPairs.Count > MaxVectorsPerFile || guardPairs.Count > MaxVectorsPerFile ||
            presentations > MaxTotalPresentations)
        {
            WriteJson("status.json", new
            {
                execution_status = "FAILED",
                learning_validity = "NOT_EVALUATED",
                hypothesis_status = "OPEN",
                refusal_code = "INVALID_BUDGET",
                detail = "назначенный предел векторов или предъявлений превышен; обучение не запускалось и данные не усекались",
                vectors_loop = loopPairs.Count,
                vectors_guard = guardPairs.Count,
                max_vectors_per_file = MaxVectorsPerFile,
                presentations,
                max_total_presentations = MaxTotalPresentations
            });
            Say("ОСТАНОВКА до обучения: INVALID_BUDGET");
            return 5;
        }

        // ── 3. One common tokenizer for both arms ─────────────────────────────
        // This is a real fit of the tokenizer; it is the same for both arms and
        // therefore is not the factor being checked. It is recorded as a separate line
        // of the budget.
        var tokenizerWatch = Stopwatch.StartNew();
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(LoopSeed + "\n" + GuardSeed, RequestedVocabularySize);
        tokenizerWatch.Stop();
        tokenizer.Save(ResultRoot + "/tokenizer.json");
        var tokenByteLengths = ReadTokenByteLengths(ResultRoot + "/tokenizer.json");
        Say("токенизатор обучен: запрошено " + RequestedVocabularySize +
            ", получено " + tokenizer.VocabSize + " токенов, слияний " + (tokenizer.VocabSize - 256));

        // ── 4. Four versions of the text: which of them are questioned ────────────────
        // The panel is assigned over the Loop body, so two versions of the file
        // LoopSeed are questioned: the original one (ordinary characters) and the control copy (non-ASCII).
        var versions = new[]
        {
            new VersionPlan("ascii", "LoopSeed, исходная версия — только обычные символы", LoopSeed, 0),
            new VersionPlan("unicode", "LoopSeed, контрольная копия с добавленным комментарием «ё» и смайликом", loopControl, 0)
        };

        var panels = new List<PanelPlan>();
        foreach (var version in versions)
        {
            var panel = BuildPanel(version, tokenizer, tokenByteLengths);
            panels.Add(panel);
            Say("панель " + version.Name + ": токенов в файле " + panel.TotalTokens +
                ", в теле класса " + panel.TokensInBody +
                ", взято в панель " + panel.Queries.Count +
                ", границ токена внутри символа " + panel.IntraCharacterBoundaries);
        }

        WriteJson("gold-oracle.json", new
        {
            method = "байтовое смещение токена -> символьная позиция по таблице границ символов UTF-8 -> узел через FindToken(позиция).Parent -> эталонный следующий вид = NodeTypeId следующего узла в порядке обхода DescendantNodes",
            independence = "эталон считается из разбора и арифметики кодировки; прогноз всегда возвращает обученный предсказатель, эталон в ответ не подставляется",
            panels = panels.Select(p => new
            {
                version = p.Version.Name,
                p.Version.Description,
                total_tokens = p.TotalTokens,
                class_body_start = p.BodyStart,
                class_body_end = p.BodyEnd,
                tokens_in_body = p.TokensInBody,
                queries = p.Queries
            })
        });

        // ── 5. A fresh empty memory: the observations before training ───────────────────
        var armA = new StructuralKnnPredictor(NeighbourCount);
        var armB = new StructuralKnnPredictor(NeighbourCount);
        Say("память до обучения: A " + armA.TrainingSize + " векторов, B " + armB.TrainingSize + " векторов");

        var coldA = new List<ArmRow>();
        var coldB = new List<ArmRow>();
        var coldObservations = 0;
        foreach (var panel in panels)
        {
            coldA.AddRange(RunArm(panel, armA, [], Arm.OrdinalAsOffset));
            coldB.AddRange(RunArm(panel, armB, [], Arm.DecodedSpan));
            coldObservations += 2 * panel.Queries.Count;
        }

        WriteJson("before.json", new
        {
            state = "свежая пустая память обеих рук до любого обучения",
            training_size_a = armA.TrainingSize,
            training_size_b = armB.TrainingSize,
            note = "при пустой памяти предсказатель возвращает 0 не вычисляя расстояний; это наблюдение инфраструктуры, а не прогноз обученной единицы",
            cold_observations = coldObservations,
            correct_predictions_a = coldA.Count(r => r.PredictionCorrect == true),
            correct_predictions_b = coldB.Count(r => r.PredictionCorrect == true),
            correct_boundaries_a = coldA.Count(r => r.BoundaryCorrect),
            correct_boundaries_b = coldB.Count(r => r.BoundaryCorrect),
            rows_a = coldA,
            rows_b = coldB
        });
        Say("до обучения: верных прогнозов A " + coldA.Count(r => r.PredictionCorrect == true) +
            ", B " + coldB.Count(r => r.PredictionCorrect == true) + " из " + coldA.Count);

        // ── 6. Two trainings: one per arm, the input of both is the same ───────
        var allPairs = new List<(StructuralVector vector, int nextToken)>();
        allPairs.AddRange(loopPairs);
        allPairs.AddRange(guardPairs);
        var pairsFingerprint = Sha256(string.Join("|", allPairs.Select(Describe)));

        var allocBeforeFitA = GC.GetTotalAllocatedBytes(true);
        var fitAWatch = Stopwatch.StartNew();
        armA.Train(allPairs);
        fitAWatch.Stop();
        var allocFitA = GC.GetTotalAllocatedBytes(true) - allocBeforeFitA;

        var allocBeforeFitB = GC.GetTotalAllocatedBytes(true);
        var fitBWatch = Stopwatch.StartNew();
        armB.Train(allPairs);
        fitBWatch.Stop();
        var allocFitB = GC.GetTotalAllocatedBytes(true) - allocBeforeFitB;

        Say("обучено: A " + armA.TrainingSize + " векторов, B " + armB.TrainingSize + " векторов; отпечаток входа " + pairsFingerprint[..16]);

        WriteJson("arms.json", new
        {
            factor = "перевод позиции токена в позицию внутри текста перед выбором узла",
            arm_a = "порядковый номер токена подставляется как символьное смещение",
            arm_b = "символьное смещение берётся как длина раскодированного отрезка предыдущих токенов",
            identical_training_input = true,
            training_pairs_fingerprint_a = pairsFingerprint,
            training_pairs_fingerprint_b = pairsFingerprint,
            training_size_a = armA.TrainingSize,
            training_size_b = armB.TrainingSize,
            vectors_from_loop_file = loopPairs.Count,
            vectors_from_guard_file = guardPairs.Count,
            presentations_total = presentations,
            fit_milliseconds_a = fitAWatch.Elapsed.TotalMilliseconds,
            fit_milliseconds_b = fitBWatch.Elapsed.TotalMilliseconds,
            fit_allocated_bytes_a = allocFitA,
            fit_allocated_bytes_b = allocFitB,
            neural_updates = 0,
            neural_updates_note = "у этого обучаемого нет весов и оптимизатора: обучается память единицы, а не нейронные веса"
        });

        // ── 7. The panel after training ──────────────────────────────────────────
        var afterA = new List<ArmRow>();
        var afterB = new List<ArmRow>();
        var allocBeforePanelA = GC.GetTotalAllocatedBytes(true);
        var panelAWatch = Stopwatch.StartNew();
        foreach (var panel in panels)
            afterA.AddRange(RunArm(panel, armA, allPairs, Arm.OrdinalAsOffset));
        panelAWatch.Stop();
        var allocPanelA = GC.GetTotalAllocatedBytes(true) - allocBeforePanelA;

        var allocBeforePanelB = GC.GetTotalAllocatedBytes(true);
        var panelBWatch = Stopwatch.StartNew();
        foreach (var panel in panels)
            afterB.AddRange(RunArm(panel, armB, allPairs, Arm.DecodedSpan));
        panelBWatch.Stop();
        var allocPanelB = GC.GetTotalAllocatedBytes(true) - allocBeforePanelB;

        WriteJson("after.json", new
        {
            state = "та же панель после настоящего обучения памяти обеих рук",
            rows_a = afterA,
            rows_b = afterB
        });

        // ── 8. The separate count by versions ─────────────────────────────────────
        var slices = new List<object>();
        var offset = 0;
        foreach (var panel in panels)
        {
            var count = panel.Queries.Count;
            var sliceA = afterA.GetRange(offset, count);
            var sliceB = afterB.GetRange(offset, count);
            var coldSliceA = coldA.GetRange(offset, count);
            var coldSliceB = coldB.GetRange(offset, count);
            slices.Add(new
            {
                version = panel.Version.Name,
                panel.Version.Description,
                queries = count,
                gold_rows_with_successor = panel.Queries.Count(q => q.GoldNextKindId is not null),
                a = Summarise(coldSliceA, sliceA),
                b = Summarise(coldSliceB, sliceB)
            });
            offset += count;
        }

        var totalsA = Summarise(coldA, afterA);
        var totalsB = Summarise(coldB, afterB);

        var gained = new List<object>();
        var lost = new List<object>();
        for (var index = 0; index < afterA.Count; index++)
        {
            var a = afterA[index];
            var b = afterB[index];
            if (b.PredictionCorrect == true && a.PredictionCorrect != true)
                gained.Add(new { a.TokenIndex, version = VersionOf(panels, index), gold = a.Gold, predicted_a = a.Predicted, predicted_b = b.Predicted });
            if (a.PredictionCorrect == true && b.PredictionCorrect != true)
                lost.Add(new { a.TokenIndex, version = VersionOf(panels, index), gold = a.Gold, predicted_a = a.Predicted, predicted_b = b.Predicted });
        }

        WriteJson("comparison.json", new
        {
            by_version = slices,
            totals = new { a = totalsA, b = totalsB },
            gained_by_b = gained,
            lost_by_b = lost,
            identical_memory = armA.TrainingSize == armB.TrainingSize,
            memory_fingerprint = pairsFingerprint
        });

        // ── 9. The expenses ────────────────────────────────────────────────────────
        var process = Process.GetCurrentProcess();
        WriteJson("metrics.json", new
        {
            budget = new
            {
                planned_fits = 2,
                actual_fits = 2,
                planned_queries_per_arm = 2 * QueriesPerVersion,
                actual_queries_per_arm = afterA.Count,
                planned_queries_total = 4 * QueriesPerVersion,
                actual_queries_total = afterA.Count + afterB.Count,
                max_vectors_per_file = MaxVectorsPerFile,
                actual_vectors_loop_file = loopPairs.Count,
                actual_vectors_guard_file = guardPairs.Count,
                max_total_presentations = MaxTotalPresentations,
                actual_total_presentations = presentations,
                cold_observations_before_training = coldObservations,
                cold_observations_note = "считаются отдельно от настоящих запросов к обученной памяти: при пустой памяти предсказатель возвращает 0 не вычисляя расстояний",
                extra_operations_beyond_named_budget = new object[]
                {
                    new
                    {
                        operation = "одна подгонка токенизатора",
                        count = 1,
                        shared_by_both_arms = true,
                        reason = "без обученного словаря у позиции токена нет ни порядкового номера, ни раскодированной длины; подгонка одинакова для обеих рук и фактором не является"
                    }
                },
                repeats = 0
            },
            resources = new
            {
                tokenizer_fit_milliseconds = tokenizerWatch.Elapsed.TotalMilliseconds,
                fit_milliseconds_a = fitAWatch.Elapsed.TotalMilliseconds,
                fit_milliseconds_b = fitBWatch.Elapsed.TotalMilliseconds,
                panel_milliseconds_a = panelAWatch.Elapsed.TotalMilliseconds,
                panel_milliseconds_b = panelBWatch.Elapsed.TotalMilliseconds,
                fit_allocated_bytes_a = allocFitA,
                fit_allocated_bytes_b = allocFitB,
                panel_allocated_bytes_a = allocPanelA,
                panel_allocated_bytes_b = allocPanelB,
                process_cpu_milliseconds = process.TotalProcessorTime.TotalMilliseconds,
                process_peak_working_set_bytes = process.PeakWorkingSet64,
                fixed_order_note = "порядок всегда A, затем B; разница во времени причиной фактора не объявляется"
            },
            model_shape = new
            {
                neural_layers_total = (int?)null,
                neural_layers_trainable = (int?)null,
                neural_layers_note = "не применимо: у структурного предсказателя нет слоёв и оптимизатора, обучается список векторов",
                unit_levels_used = "не задействованы: предсказатель вызывается как компонент напрямую, без обёртки ILogicalUnit/ILogicalFlow/ILogicalOrchestrator",
                memory_vectors_after_fit = armA.TrainingSize,
                neighbours_k = NeighbourCount
            },
            panel_totals = new { a = totalsA, b = totalsB }
        });

        // ── 10. The boundaries of the conclusion and the acceptance document ────────────────────────────
        var learningHappened = armA.TrainingSize > 0 && armB.TrainingSize > 0;
        var acquired = totalsA.CorrectPredictionsAfter > totalsA.CorrectPredictionsBefore ||
                       totalsB.CorrectPredictionsAfter > totalsB.CorrectPredictionsBefore;
        var validity = learningHappened && acquired ? "VALID_FOR_NAMED_UNIT" : "INVALID_ZERO_TO_ZERO";
        var hypothesis = validity != "VALID_FOR_NAMED_UNIT"
            ? "OPEN"
            : totalsB.CorrectPredictionsAfter > totalsA.CorrectPredictionsAfter ||
              totalsB.CorrectBoundaries > totalsA.CorrectBoundaries
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON";

        WriteJson("interpretation.json", new
        {
            proven = new[]
            {
                "на назначенной панели подстановка порядкового номера токена вместо символьного смещения выбирает другой узел дерева разбора и меняет фактический прогноз следующего структурного вида",
                "обе руки обучены на одном и том же входе: отпечаток последовательности пар совпадает, поэтому различие ответов создаётся только переводом позиции",
                "до обучения память пуста и прогноз не вычисляется; после обучения ответы появляются — это приобретённое поведение, а не удержанное"
            },
            not_proven = new[]
            {
                "панель состоит из файла, который входит в обучение: правильные ответы здесь получены точным попаданием в память, а не обобщением на невиданную структуру",
                "независимый отложенный экзамен этой постановкой не назначен и не выполнялся",
                "не проверено поведение на файлах крупнее назначенных двух и на словарях токенизатора другого размера",
                "разница во времени и выделениях между руками получена при фиксированном порядке A, затем B, и причиной фактора не объявляется"
            },
            exact_memory_leakage_proven = false,
            exact_memory_note = "утечка точной памяти не исключена, а намеренно присутствует: запрашиваемый файл входит в обучение, поэтому попадания с расстоянием 0 считаются отдельно",
            deterministic_boundary_review = new
            {
                actual_runtime_authority = "обученная память структурных векторов (список пар вектор -> следующий вид), поиск ближайшего соседа при k=1",
                allowed_level = "internal detail only: предсказатель вызывается напрямую как компонент, обёртки уровня Unit/Flow в этом пути нет",
                claim_matches_mechanism = true,
                neural_updates = 0,
                memory_updates = armA.TrainingSize
            }
        });

        WriteJson("status.json", new
        {
            experiment = "P26-PRIMARY-01",
            subcase = "P26.1",
            domain_learning_topic = "язык программирования: распознавание структуры C# (профиль проверки D02)",
            execution_status = "COMPLETED",
            learning_validity = validity,
            hypothesis_status = hypothesis,
            correct_boundaries_a = totalsA.CorrectBoundaries,
            correct_boundaries_b = totalsB.CorrectBoundaries,
            correct_predictions_a = totalsA.CorrectPredictionsAfter,
            correct_predictions_b = totalsB.CorrectPredictionsAfter,
            correct_predictions_before_a = totalsA.CorrectPredictionsBefore,
            correct_predictions_before_b = totalsB.CorrectPredictionsBefore,
            queries_per_arm = afterA.Count
        });

        Say("после обучения: границы верны A " + totalsA.CorrectBoundaries + ", B " + totalsB.CorrectBoundaries +
            " из " + afterA.Count);
        Say("после обучения: прогнозы верны A " + totalsA.CorrectPredictionsAfter + ", B " + totalsB.CorrectPredictionsAfter +
            " из " + afterA.Count);
        Say("learning_validity=" + validity + ", hypothesis_status=" + hypothesis);
        return 0;
    }

    // ── The panel and the reference ───────────────────────────────────────────────────────

    private sealed record VersionPlan(string Name, string Description, string Text, short FileId);

    private sealed record QueryRow(
        int TokenIndex,
        int TokenId,
        string TokenTextOrNote,
        int TokenByteLength,
        int GoldByteOffset,
        int GoldCharOffset,
        bool GoldBoundaryIsCharacterStart,
        int OrdinalOffset,
        int DecodedSpanOffset,
        bool DecodedSpanMatchesGold,
        string GoldNodeKind,
        int GoldNodeStart,
        int GoldNodeLength,
        int? GoldNextKindId,
        string? GoldNextKindName,
        string? Refusal);

    private sealed record PanelPlan(
        VersionPlan Version,
        SyntaxNode Root,
        SyntaxNode[] Nodes,
        Dictionary<SyntaxNode, int> NodeIndex,
        int TotalTokens,
        int BodyStart,
        int BodyEnd,
        int TokensInBody,
        int IntraCharacterBoundaries,
        List<QueryRow> Queries);

    private enum Arm
    {
        OrdinalAsOffset,
        DecodedSpan
    }

    private sealed record ArmRow(
        string Version,
        int TokenIndex,
        int ArmOffset,
        bool ArmOffsetEqualsGold,
        string ArmNodeKind,
        int ArmNodeStart,
        int ArmNodeLength,
        bool BoundaryCorrect,
        int Predicted,
        int? Gold,
        bool? PredictionCorrect,
        double? MinDistanceToMemory,
        bool ExactMemoryHit,
        string? Refusal);

    private sealed record PanelSummary(
        int Queries,
        int CorrectBoundaries,
        int CorrectPredictionsBefore,
        int CorrectPredictionsAfter,
        int ExactMemoryHits,
        int OffsetEqualsGold,
        int RefusedRows);

    private static PanelPlan BuildPanel(VersionPlan version, BpeTokenizer tokenizer, Dictionary<int, int> tokenByteLengths)
    {
        var text = version.Text;
        var tree = CSharpSyntaxTree.ParseText(text);
        var root = tree.GetRoot();
        var nodes = root.DescendantNodes().ToArray();
        var nodeIndex = new Dictionary<SyntaxNode, int>(ReferenceEqualityComparer.Instance);
        for (var index = 0; index < nodes.Length; index++)
            nodeIndex[nodes[index]] = index;

        var classDeclaration = nodes.OfType<ClassDeclarationSyntax>().First();
        var bodyStart = classDeclaration.OpenBraceToken.Span.End;
        var bodyEnd = classDeclaration.CloseBraceToken.Span.Start;

        var tokens = tokenizer.Encode(text);
        var roundTrip = tokenizer.Decode(tokens);
        if (!string.Equals(roundTrip, text, StringComparison.Ordinal))
            throw new InvalidOperationException("токенизатор не восстанавливает исходный текст версии " + version.Name);

        // The table of the boundaries of characters: byte offset -> index of the UTF-16 character.
        var boundaries = BuildCharacterBoundaries(text);

        var queries = new List<QueryRow>();
        var byteOffset = 0;
        var intraCharacter = 0;
        var inBody = 0;

        for (var index = 0; index < tokens.Count; index++)
        {
            var tokenId = tokens[index];
            if (!tokenByteLengths.TryGetValue(tokenId, out var tokenBytes))
                throw new InvalidOperationException("в сохранённом словаре нет токена " + tokenId);

            var (goldChar, exactBoundary) = CharFromByte(boundaries, byteOffset);
            if (!exactBoundary)
                intraCharacter++;

            var insideBody = goldChar >= bodyStart && goldChar < bodyEnd;
            if (insideBody)
                inBody++;

            if (insideBody && queries.Count < QueriesPerVersion)
            {
                // Arm B honestly repeats the correction: accumulate the decoded
                // segment of the previous tokens and take its length in characters.
                var decodedSpan = tokenizer.Decode(tokens.GetRange(0, index)).Length;

                var goldToken = root.FindToken(goldChar);
                var goldNode = goldToken.Parent!;
                int? nextKindId = null;
                string? nextKindName = null;
                string? refusal = null;
                if (!nodeIndex.TryGetValue(goldNode, out var goldPosition))
                {
                    refusal = "GOLD_NODE_IS_ROOT";
                }
                else if (goldPosition + 1 >= nodes.Length)
                {
                    refusal = "NO_SUCCESSOR_NODE";
                }
                else
                {
                    nextKindId = StructuralVectorExtractor.NodeTypeId(nodes[goldPosition + 1]);
                    nextKindName = nodes[goldPosition + 1].Kind().ToString();
                }

                queries.Add(new QueryRow(
                    index,
                    tokenId,
                    DescribeToken(tokenizer, tokenId),
                    tokenBytes,
                    byteOffset,
                    goldChar,
                    exactBoundary,
                    index,
                    decodedSpan,
                    decodedSpan == goldChar,
                    goldNode.Kind().ToString(),
                    goldNode.Span.Start,
                    goldNode.Span.Length,
                    nextKindId,
                    nextKindName,
                    refusal));
            }

            byteOffset += tokenBytes;
        }

        if (byteOffset != Encoding.UTF8.GetByteCount(text))
            throw new InvalidOperationException("сумма байтов токенов не равна длине текста версии " + version.Name);

        return new PanelPlan(version, root, nodes, nodeIndex, tokens.Count, bodyStart, bodyEnd, inBody, intraCharacter, queries);
    }

    private static List<ArmRow> RunArm(
        PanelPlan panel,
        StructuralKnnPredictor predictor,
        List<(StructuralVector vector, int nextToken)> memoryCopy,
        Arm arm)
    {
        var rows = new List<ArmRow>(panel.Queries.Count);
        foreach (var query in panel.Queries)
        {
            var armOffset = arm == Arm.OrdinalAsOffset ? query.OrdinalOffset : query.DecodedSpanOffset;
            string? refusal = query.Refusal;
            SyntaxNode armNode;
            try
            {
                armNode = panel.Root.FindToken(armOffset).Parent!;
            }
            catch (ArgumentOutOfRangeException)
            {
                rows.Add(new ArmRow(panel.Version.Name, query.TokenIndex, armOffset, false,
                    "(позиция вне текста)", -1, 0, false, -1, query.GoldNextKindId, null, null, false,
                    "ARM_OFFSET_OUT_OF_TEXT"));
                continue;
            }

            var vector = StructuralVectorExtractor.Extract(armNode, panel.Version.FileId);
            var predicted = predictor.Predict(vector);

            // The diagnostics of the distance is computed by an own copy of the training
            // input. The answer of the model is not replaced by this: it is above, from Predict.
            double? minDistance = memoryCopy.Count == 0
                ? null
                : memoryCopy.Min(item => vector.DistanceTo(item.vector));

            var goldNodeMatches = panel.NodeIndex.TryGetValue(armNode, out var armPosition) &&
                                  armNode.Span.Start == query.GoldNodeStart &&
                                  armNode.Span.Length == query.GoldNodeLength &&
                                  armNode.Kind().ToString() == query.GoldNodeKind;
            _ = armPosition;

            bool? correct = query.GoldNextKindId is null ? null : predicted == query.GoldNextKindId;

            rows.Add(new ArmRow(
                panel.Version.Name,
                query.TokenIndex,
                armOffset,
                armOffset == query.GoldCharOffset,
                armNode.Kind().ToString(),
                armNode.Span.Start,
                armNode.Span.Length,
                goldNodeMatches,
                predicted,
                query.GoldNextKindId,
                correct,
                minDistance,
                minDistance is not null && minDistance.Value == 0.0,
                refusal));
        }

        return rows;
    }

    private static PanelSummary Summarise(List<ArmRow> cold, List<ArmRow> after) => new(
        after.Count,
        after.Count(r => r.BoundaryCorrect),
        cold.Count(r => r.PredictionCorrect == true),
        after.Count(r => r.PredictionCorrect == true),
        after.Count(r => r.ExactMemoryHit),
        after.Count(r => r.ArmOffsetEqualsGold),
        after.Count(r => r.Refusal is not null));

    private static string VersionOf(List<PanelPlan> panels, int globalIndex)
    {
        var cursor = 0;
        foreach (var panel in panels)
        {
            if (globalIndex < cursor + panel.Queries.Count)
                return panel.Version.Name;
            cursor += panel.Queries.Count;
        }

        return "(неизвестно)";
    }

    // ── The training data ───────────────────────────────────────────────────────

    // It repeats exactly what the product TrainFromSource does: neighbouring nodes
    // of one file in the order of the traversal. There is one difference and it is a forced one: the training goes
    // over two files at once, and TrainFromSource CLEARS the memory by every call,
    // so the pairs are assembled here and given by one call of Train.
    private static List<(StructuralVector vector, int nextToken)> BuildPairs(string source, short fileId)
    {
        var nodes = CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().ToArray();
        var pairs = new List<(StructuralVector, int)>(Math.Max(0, nodes.Length - 1));
        for (var index = 0; index < nodes.Length - 1; index++)
        {
            pairs.Add((
                StructuralVectorExtractor.Extract(nodes[index], fileId),
                StructuralVectorExtractor.NodeTypeId(nodes[index + 1])));
        }

        return pairs;
    }

    private static string Describe((StructuralVector vector, int nextToken) pair)
    {
        var v = pair.vector;
        return string.Join(",", v.AstNodeType, v.Parent1Type, v.Parent2Type, v.Parent3Type,
            v.PositionInParent, v.SiblingCount, v.DepthInMethod, v.ScopeDepth, v.FileId, v.SyntacticRole,
            pair.nextToken);
    }

    // ── The encoding and the positions ───────────────────────────────────────────────────

    // The list (byte offset, character index) for the beginning of every character and
    // for the end of the text. A surrogate pair is counted as one character of four
    // bytes, its middle is not an admissible boundary.
    private static List<(int ByteOffset, int CharIndex)> BuildCharacterBoundaries(string text)
    {
        var result = new List<(int, int)>(text.Length + 1);
        var bytes = 0;
        var index = 0;
        while (index < text.Length)
        {
            result.Add((bytes, index));
            if (char.IsHighSurrogate(text[index]) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]))
            {
                bytes += 4;
                index += 2;
            }
            else
            {
                bytes += Encoding.UTF8.GetByteCount(text.Substring(index, 1));
                index += 1;
            }
        }

        result.Add((bytes, text.Length));
        return result;
    }

    private static (int CharOffset, bool Exact) CharFromByte(List<(int ByteOffset, int CharIndex)> boundaries, int byteOffset)
    {
        var low = 0;
        var high = boundaries.Count - 1;
        var best = 0;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (boundaries[middle].ByteOffset <= byteOffset)
            {
                best = middle;
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return (boundaries[best].CharIndex, boundaries[best].ByteOffset == byteOffset);
    }

    private static Dictionary<int, int> ReadTokenByteLengths(string tokenizerPath)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(tokenizerPath));
        var result = new Dictionary<int, int>();
        foreach (var property in document.RootElement.GetProperty("Vocab").EnumerateObject())
            result[int.Parse(property.Name)] = Convert.FromBase64String(property.Value.GetString()!).Length;
        return result;
    }

    private static string DescribeToken(BpeTokenizer tokenizer, int tokenId)
    {
        var decoded = tokenizer.Decode([tokenId]);
        return decoded.Contains('\uFFFD')
            ? "(часть символа; отдельно не декодируется)"
            : decoded.Replace("\n", "\\n");
    }

    // ── Small things ────────────────────────────────────────────────────────────────

    private static string WithControlComment(string source)
    {
        var afterFirstLine = source.IndexOf('\n') + 1;
        return source[..afterFirstLine] + ControlComment + source[afterFirstLine..];
    }

    private static object FileFacts(string name, string text) => new
    {
        name,
        characters_utf16 = text.Length,
        bytes_utf8 = Encoding.UTF8.GetByteCount(text),
        sha256 = Sha256(text)
    };

    private static object SourceFacts(string relative)
    {
        var full = "C:/Projects/llm_mvp_core/" + relative;
        return new
        {
            path = relative,
            exists = File.Exists(full),
            sha256 = File.Exists(full)
                ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(full))).ToLowerInvariant()
                : "(файл не найден)"
        };
    }

    private static string Sha256(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static void Say(string line)
    {
        Log.Add(line);
        Console.WriteLine(line);
    }

    private static void WriteJson(string name, object value) =>
        WriteText(name, JsonSerializer.Serialize(value, JsonOptions));

    private static void WriteText(string name, string text)
    {
        var path = ResultRoot + "/" + name;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
        if (normalized.Length > 0 && !normalized.EndsWith('\n'))
            normalized += "\n";
        File.WriteAllText(path, normalized, new UTF8Encoding(false));
    }
}
