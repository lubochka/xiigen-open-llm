// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The host of experiment P30-PRIMARY-01, subcase P30.1
// "a trained mixing coefficient instead of the constant 0.5".
//
// What is compared. Twelve transitions of the set CODE-SEQUENCE
// (SEQ-CODE) turn into search episodes "project and current predicate -> which
// predicate goes next". The score of a candidate is made of two
// components: the word one (BM25) and the match of semantic labels (Jaccard over
// the product FamilyCollapser.CollapsedTags). The mixing coefficient decides whose
// share is larger.
//   Arm A: the coefficient is fixed at 0.5 and is not trained (a deliberately
//            frozen control arm);
//   Arm B: the coefficient is fitted by the tuning requests from the row
//            0.1 ... 0.9; at equality the smaller value is taken.
// The corpus and the set of precomputed features are ONE in both arms.
//
// This is an isolated experiment. The product code, the product tests and the common check
// cycle are not changed by it.

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P3001Experiment;

// One transition inside one file: "current predicate -> next predicate".
public sealed record TransitionPair(
    string PairId,
    string FileId,
    string ProjectToken,
    string FileToken,
    int CurrentCode,
    int NextCode,
    string Prompt);

// One row of the panel: the text of the request and the expected episode.
public sealed record PanelRow(
    string RowId,
    string Kind,
    string ProjectToken,
    string FileToken,
    string CurrentWord,
    string Text,
    int GoldEpisode);

public static class Program
{
    // The results directory of this attempt.
    private const string ResultRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3001/results/attempt-0001";

    // The local codec of the set CODE-SEQUENCE. The numbers are numbers inside
    // the set and not a promise of a match with the product enumeration.
    private static readonly string[] PredicateName =
        ["NULL_CHECK", "RETURN", "LOAD", "SAVE", "CALL", "AWAIT"];

    // The word by which a predicate gets into the text of a request and into the text of an episode.
    // The words are chosen so that each survives the product normalization
    // (it throws out everything except letters, and words shorter than two letters).
    private static readonly string[] PredicateWord =
        ["nullcheck", "return", "load", "save", "call", "await"];

    // The counters of readings by kinds. A reading is one call of the mixing for
    // one pair "request + coefficient".
    private static readonly Dictionary<string, int> Readouts = new();

    private static readonly StringBuilder Log = new();

    private static void Count(string kind) =>
        Readouts[kind] = Readouts.GetValueOrDefault(kind, 0) + 1;

    private static void Say(string line)
    {
        Log.AppendLine(line);
        Console.WriteLine(line);
    }

    public static int Main()
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        Directory.CreateDirectory(ResultRoot);
        Directory.CreateDirectory(Path.Combine(ResultRoot, "states"));

        var processStarted = Stopwatch.StartNew();
        try
        {
            RunExperiment();
            Say($"опыт завершён, всего времени {processStarted.Elapsed.TotalSeconds:F4} с");
            WriteText("run.log", Log.ToString());
            return 0;
        }
        catch (Exception ex)
        {
            Say($"ОТКАЗ ОПЫТА: {ex.GetType().Name}: {ex.Message}");
            Say(ex.StackTrace ?? "(стек недоступен)");
            WriteText("run.log", Log.ToString());
            WriteJson("status.json", new Dictionary<string, object?>
            {
                ["execution_status"] = "FAILED",
                ["error_type"] = ex.GetType().FullName,
                ["error_message"] = ex.Message,
                ["readouts"] = Readouts
            });
            return 9;
        }
    }

    private static void RunExperiment()
    {
        // ── 1. The set: twelve transitions from four training files ─────────
        // The order of the files is fixed by the set: f1, f2, f3, f4.
        var files = new (string FileId, string ProjectToken, string FileToken, int[] Seq)[]
        {
            ("f1", "projecta", "alpha",   [0, 1, 0, 1]),
            ("f2", "projecta", "bravo",   [2, 3, 2, 3]),
            ("f3", "projectb", "charlie", [0, 3, 0, 3]),
            ("f4", "projectb", "delta",   [4, 5, 4, 5]),
        };

        var pairs = new List<TransitionPair>();
        foreach (var f in files)
        {
            for (int i = 0; i + 1 < f.Seq.Length; i++)
            {
                int current = f.Seq[i];
                int next = f.Seq[i + 1];
                // The text of an episode: the project, the file, the current predicate. The answer
                // is the number of the episode, that is, the next predicate.
                string prompt = $"{f.ProjectToken} {f.FileToken} {PredicateWord[current]}";
                pairs.Add(new TransitionPair(
                    $"{f.FileId}-t{i + 1}", f.FileId, f.ProjectToken, f.FileToken,
                    current, next, prompt));
            }
        }
        Say($"переходов в корпусе: {pairs.Count} (ожидалось 12)");
        if (pairs.Count != 12) throw new InvalidOperationException("корпус не равен 12 переходам");

        // An episode = the next predicate. The number of an episode is taken from the codec of the set.
        var typeToId = new Dictionary<string, int>();
        for (int i = 0; i < PredicateName.Length; i++) typeToId[PredicateName[i]] = i;

        // The training list is exactly of the form that the carried-over code expects.
        var train = pairs
            .Select(p => (Prompt: p.Prompt, Count: 1, Type: PredicateName[p.NextCode]))
            .ToList();

        // ── 2. The panels ────────────────────────────────────────────────────────
        // The tuning requests: the same structural keys, NEW designations
        // of files. The exam does not take part in fitting the coefficient.
        var dev = new List<PanelRow>
        {
            Row("dev1", "DEV", "projecta", "echo",    0, 1),
            Row("dev2", "DEV", "projecta", "foxtrot", 2, 3),
        };

        // The exam: four rows of the set with files that were not in the training.
        var test = new List<PanelRow>
        {
            Row("t1", "TEST", "projecta", "golf",   0, 1),
            Row("t2", "TEST", "projecta", "hotel",  2, 3),
            Row("t3", "TEST", "projectb", "india",  0, 3),
            Row("t4", "TEST", "projectb", "juliet", 4, 5),
        };

        // The control on the training rows: exactly the same texts as in the corpus.
        var trainControl = pairs
            .Select((p, i) => new PanelRow(
                $"tc{i + 1}", "TRAIN_CONTROL", p.ProjectToken, p.FileToken,
                PredicateWord[p.CurrentCode], p.Prompt, p.NextCode))
            .ToList();

        // The refusal: a project and a predicate that were not in the training at all.
        var refusal = new PanelRow(
            "r1", "REFUSAL", "projectc", "kilo", "unknownpredicate",
            "projectc kilo unknownpredicate", -1);

        // The ceiling of a constant answer.
        int testConstantCeiling = test.GroupBy(r => r.GoldEpisode).Max(g => g.Count());
        int trainConstantCeiling = trainControl.GroupBy(r => r.GoldEpisode).Max(g => g.Count());
        Say($"потолок постоянного ответа: экзамен {testConstantCeiling} из {test.Count}, " +
            $"обучающие строки {trainConstantCeiling} из {trainControl.Count}");

        // ── 3. The cold state: before the corpus is fitted ───────────────────────
        var coldMatcher = new Bm25EpisodeMatcherCopy();
        var coldTrain = new List<(string Prompt, int Count, string Type)>();
        var coldRows = new List<object>();
        foreach (double alpha in new[] { 0.5, 0.1 })
        {
            foreach (var row in test)
            {
                var comp = HybridFusionCopy.ComputeComponents(row.Text, coldTrain, typeToId, coldMatcher);
                var top = HybridFusionCopy.Fuse(comp, alpha, topK: 3);
                Count("cold_before");
                coldRows.Add(new Dictionary<string, object?>
                {
                    ["row_id"] = row.RowId,
                    ["alpha"] = alpha,
                    ["query"] = row.Text,
                    ["gold_episode"] = row.GoldEpisode,
                    ["candidates_returned"] = top.Count,
                    ["answer"] = top.Count > 0 ? PredicateName[top[0].EpisodeId] : "NO_CANDIDATES",
                    ["correct"] = top.Count > 0 && top[0].EpisodeId == row.GoldEpisode
                });
            }
        }
        int coldCorrect = coldRows.Count(r => (bool)((Dictionary<string, object?>)r)["correct"]!);
        Say($"холодно, до подгонки корпуса: верных {coldCorrect} из {coldRows.Count}; " +
            $"эпизодов в указателе {coldMatcher.IndexedEpisodeCount}");

        WriteJson("before.json", new Dictionary<string, object?>
        {
            ["what_this_is"] = "состояние ДО подгонки корпуса: указатель пуст, обученного состояния нет",
            ["indexed_episodes"] = coldMatcher.IndexedEpisodeCount,
            ["indexed_terms"] = coldMatcher.Index_ReadOnly.Count,
            ["avg_doc_len"] = coldMatcher.AvgDocLen_ReadOnly,
            ["cold_readouts"] = coldRows.Count,
            ["cold_correct"] = coldCorrect,
            ["note"] = "при пустом корпусе кандидатов нет ни при каком коэффициенте смеси: "
                     + "словесный поиск возвращает пустой список при нулевом числе эпизодов, "
                     + "а меток обучения нет вовсе",
            ["rows"] = coldRows
        });

        // ── 4. The common fit of the corpus: the only training step of both arms ────
        var fitWatch = Stopwatch.StartNew();
        long fitAllocBefore = GC.GetAllocatedBytesForCurrentThread();
        var matcher = new Bm25EpisodeMatcherCopy();
        matcher.Index(train.Select(x => (x.Prompt, typeToId[x.Type])).ToList());
        long fitAllocAfter = GC.GetAllocatedBytesForCurrentThread();
        fitWatch.Stop();
        double fitMs = fitWatch.Elapsed.TotalMilliseconds;
        long fitBytes = fitAllocAfter - fitAllocBefore;
        Say($"подгонка корпуса: {pairs.Count} переходов, эпизодов {matcher.IndexedEpisodeCount}, " +
            $"слов в указателе {matcher.Index_ReadOnly.Count}, {fitMs:F4} мс, {fitBytes} байт");

        // The learned state of the word part, recorded as a whole.
        var termRows = matcher.Index_ReadOnly
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv =>
            {
                int df = kv.Value.Count;
                int n = matcher.IndexedEpisodeCount;
                return (object)new Dictionary<string, object?>
                {
                    ["term"] = kv.Key,
                    ["document_frequency"] = df,
                    ["idf"] = Math.Log((n - df + 0.5) / (df + 0.5) + 1.0),
                    ["postings"] = kv.Value.OrderBy(p => p.Key)
                        .ToDictionary(p => PredicateName[p.Key], p => p.Value)
                };
            }).ToList();

        // The learned semantic labels of every training row (the second
        // component of the score reads exactly them).
        var tagRows = pairs.Select(p => (object)new Dictionary<string, object?>
        {
            ["pair_id"] = p.PairId,
            ["prompt"] = p.Prompt,
            ["episode"] = PredicateName[p.NextCode],
            ["collapsed_tags"] = SemanticCompiler.FamilyCollapser.CollapseString(p.Prompt),
            ["normalised_words"] = SemanticCompiler.SemanticNormalizer.Normalize(p.Prompt)
        }).ToList();

        WriteJson("states/corpus-fit.json", new Dictionary<string, object?>
        {
            ["writer"] = "Bm25EpisodeMatcherCopy.Index — узкая копия продуктового "
                       + "35.ExperimentsV2/Infrastructure/BM25EpisodeMatcher.cs",
            ["shared_by_both_arms"] = true,
            ["pairs_presented"] = pairs.Count,
            ["episodes_learned"] = matcher.IndexedEpisodeCount,
            ["terms_learned"] = matcher.Index_ReadOnly.Count,
            ["avg_doc_len"] = matcher.AvgDocLen_ReadOnly,
            ["doc_lengths"] = matcher.DocLengths_ReadOnly
                .OrderBy(kv => kv.Key).ToDictionary(kv => PredicateName[kv.Key], kv => kv.Value),
            ["fit_ms"] = fitMs,
            ["fit_allocated_bytes"] = fitBytes,
            ["terms"] = termRows,
            ["training_rows_with_tags"] = tagRows
        });

        // ── 5. The precomputed features: one set for both arms ──────────
        var devComponents = dev.ToDictionary(
            r => r.RowId,
            r => HybridFusionCopy.ComputeComponents(r.Text, train, typeToId, matcher));
        var testComponents = test.ToDictionary(
            r => r.RowId,
            r => HybridFusionCopy.ComputeComponents(r.Text, train, typeToId, matcher));
        var trainControlComponents = trainControl.ToDictionary(
            r => r.RowId,
            r => HybridFusionCopy.ComputeComponents(r.Text, train, typeToId, matcher));
        var refusalComponents =
            HybridFusionCopy.ComputeComponents(refusal.Text, train, typeToId, matcher);
        Say("признаки вычислены один раз и разделяются обеими руками: " +
            $"{devComponents.Count} настроечных, {testComponents.Count} экзаменационных, " +
            $"{trainControlComponents.Count} обучающих, 1 отказ");

        // ── 6. Arm B: the fit of the coefficient by the tuning requests ───────────
        var devForTune = dev.Select(r => (devComponents[r.RowId], r.GoldEpisode)).ToList();
        var visitedAlphas = new List<double>();
        var perAlphaHits = new List<int>();
        int devReadouts = 0;
        var tuneWatch = Stopwatch.StartNew();
        long tuneAllocBefore = GC.GetAllocatedBytesForCurrentThread();
        double learnedAlpha = HybridFusionCopy.TuneAlpha_Verbatim(
            devForTune, visitedAlphas, perAlphaHits, ref devReadouts);
        long tuneAllocAfter = GC.GetAllocatedBytesForCurrentThread();
        tuneWatch.Stop();
        for (int i = 0; i < devReadouts; i++) Count("dev_alpha_fit_native");
        double tuneMs = tuneWatch.Elapsed.TotalMilliseconds;
        long tuneBytes = tuneAllocAfter - tuneAllocBefore;

        Say($"родной цикл подбора посетил {visitedAlphas.Count} значений коэффициента: " +
            string.Join(", ", visitedAlphas.Select(a => a.ToString("R", CultureInfo.InvariantCulture))));
        Say("попаданий по значениям: " + string.Join(", ", perAlphaHits));
        Say($"рука B выбрала коэффициент {learnedAlpha.ToString("R", CultureInfo.InvariantCulture)}, " +
            $"{tuneMs:F4} мс, {tuneBytes} байт, считываний {devReadouts}");

        // The row named by the passport is exactly nine values. We check which of
        // them the native loop did NOT visit and collect them by separate readings
        // to perform the assigned 18 tuning readings and to show
        // what exactly is skipped.
        var nominalGrid = Enumerable.Range(1, 9).Select(i => i / 10.0).ToList();
        var missingNominal = nominalGrid
            .Where(g => !visitedAlphas.Any(v => Math.Abs(v - g) < 1e-12))
            .ToList();
        var nominalRows = new List<object>();
        foreach (double a in missingNominal)
        {
            int hits = 0;
            foreach (var (comp, gold) in devForTune)
            {
                var top = HybridFusionCopy.Fuse(comp, a, topK: 1);
                Count("dev_nominal_grid_completion");
                if (top.Count > 0 && top[0].EpisodeId == gold) hits++;
            }
            nominalRows.Add(new Dictionary<string, object?>
            {
                ["alpha"] = a,
                ["dev_hits"] = hits,
                ["visited_by_native_loop"] = false
            });
        }
        Say($"ряд паспорта содержит 9 значений; родной цикл пропустил {missingNominal.Count}: " +
            (missingNominal.Count == 0
                ? "ни одного"
                : string.Join(", ", missingNominal.Select(a => a.ToString("R", CultureInfo.InvariantCulture)))));

        // Which coefficient the FULL row of nine values would choose with the same
        // tie rule. This is a conclusion from the numbers already received and not a new arm.
        var fullGridHits = new List<(double Alpha, int Hits, bool Visited)>();
        for (int i = 0; i < visitedAlphas.Count; i++)
            fullGridHits.Add((visitedAlphas[i], perAlphaHits[i], true));
        foreach (var r in nominalRows)
        {
            var d = (Dictionary<string, object?>)r;
            fullGridHits.Add(((double)d["alpha"]!, (int)d["dev_hits"]!, false));
        }
        fullGridHits = fullGridHits.OrderBy(x => x.Alpha).ToList();
        int bestFullHits = fullGridHits.Max(x => x.Hits);
        double bestFullAlpha = fullGridHits.Where(x => x.Hits == bestFullHits).Min(x => x.Alpha);

        WriteJson("arms.json", new Dictionary<string, object?>
        {
            ["shared_corpus_fit"] = new Dictionary<string, object?>
            {
                ["pairs"] = pairs.Count,
                ["episodes"] = matcher.IndexedEpisodeCount,
                ["ms"] = fitMs,
                ["allocated_bytes"] = fitBytes
            },
            ["arm_A"] = new Dictionary<string, object?>
            {
                ["alpha_before"] = 0.5,
                ["alpha_after"] = 0.5,
                ["alpha_fit_performed"] = false,
                ["why"] = "намеренно замороженная контрольная рука: коэффициент закреплён на 0,5",
                ["dev_readouts"] = 0
            },
            ["arm_B"] = new Dictionary<string, object?>
            {
                ["alpha_before"] = 0.5,
                ["alpha_before_note"] = "0,5 — начальное значение самого переносимого кода подбора "
                                      + "(bestAlpha = 0.5 до первого сравнения), то есть до обучения "
                                      + "рука B совпадает с рукой A",
                ["alpha_after"] = learnedAlpha,
                ["alpha_fit_performed"] = true,
                ["alpha_fit_ms"] = tuneMs,
                ["alpha_fit_allocated_bytes"] = tuneBytes,
                ["dev_readouts"] = devReadouts,
                ["visited_alphas_exact"] = visitedAlphas
                    .Select(a => a.ToString("R", CultureInfo.InvariantCulture)).ToList(),
                ["per_alpha_dev_hits"] = perAlphaHits,
                ["dev_rows"] = dev.Select(r => (object)new Dictionary<string, object?>
                {
                    ["row_id"] = r.RowId,
                    ["query"] = r.Text,
                    ["gold"] = PredicateName[r.GoldEpisode]
                }).ToList(),
                ["tie_rule"] = "строгое сравнение hits > bestHits в переносимом коде: при равенстве "
                             + "остаётся ПЕРВОЕ, то есть меньшее значение ряда"
            },
            ["nominal_grid_completion"] = new Dictionary<string, object?>
            {
                ["nominal_grid"] = nominalGrid,
                ["missing_from_native_loop"] = missingNominal,
                ["rows"] = nominalRows,
                ["full_grid_best_hits"] = bestFullHits,
                ["full_grid_best_alpha_with_same_tie_rule"] = bestFullAlpha,
                ["used_by_arm_B"] = false,
                ["why"] = "паспорт назначает ряд из девяти значений и 18 настроечных считываний; "
                        + "родной цикл накапливает шаг в double и может не дойти до последнего "
                        + "значения. Недостающие значения измерены отдельно и на выбор руки B "
                        + "не влияют"
            }
        });

        // ── 7. The exam of both arms ─────────────────────────────────────────────
        double alphaA = 0.5;
        double alphaB = learnedAlpha;

        var examA = RunPanel("A", alphaA, test, testComponents, "test_exam");
        var examB = RunPanel("B", alphaB, test, testComponents, "test_exam");

        // ── 8. The control on the training rows ─────────────────────────────────
        var trainA = RunPanel("A", alphaA, trainControl, trainControlComponents, "train_control");
        var trainB = RunPanel("B", alphaB, trainControl, trainControlComponents, "train_control");

        // ── 9. The refusal ─────────────────────────────────────────────────────────
        var refusalRows = new List<object>();
        foreach (var (armName, alpha) in new[] { ("A", alphaA), ("B", alphaB) })
        {
            var top = HybridFusionCopy.Fuse(refusalComponents, alpha, topK: 3);
            Count("refusal_probe");
            refusalRows.Add(new Dictionary<string, object?>
            {
                ["arm"] = armName,
                ["alpha"] = alpha,
                ["query"] = refusal.Text,
                ["candidates_returned"] = top.Count,
                ["answer"] = top.Count > 0 ? PredicateName[top[0].EpisodeId] : "NO_CANDIDATES",
                ["top_score"] = top.Count > 0 ? top[0].Score : (double?)null,
                ["all_scores_zero"] = top.Count > 0 && top.All(t => t.Score == 0.0),
                ["refused"] = top.Count == 0,
                ["bm25_components_present"] = refusalComponents.Bm25Normalised.Count,
                ["knn_components_present"] = refusalComponents.Knn.Count,
                ["query_tags"] = refusalComponents.QueryTags
            });
        }
        var refusalFirst = (Dictionary<string, object?>)refusalRows[0];
        Say("отказ: кандидатов возвращено " + refusalFirst["candidates_returned"]
          + ", ответ " + refusalFirst["answer"]
          + ", все оценки нулевые: " + refusalFirst["all_scores_zero"]
          + ", отказался: " + refusalFirst["refused"]);

        // ── 10. The comparison of the cut and the line-by-line forms of the computation ─────────────────
        var equivalenceRows = new List<object>();
        bool equivalenceAllEqual = true;
        foreach (var (armName, alpha) in new[] { ("A", alphaA), ("B", alphaB) })
        {
            foreach (var row in test)
            {
                var factored = HybridFusionCopy.Fuse(testComponents[row.RowId], alpha, topK: 3);
                var verbatim = HybridFusionCopy.FusedRank_Verbatim(
                    row.Text, train, typeToId, matcher, alpha, topK: 3);
                Count("equivalence_check");
                bool same = factored.Count == verbatim.Count &&
                            factored.Zip(verbatim).All(z =>
                                z.First.EpisodeId == z.Second.EpisodeId &&
                                z.First.Score.Equals(z.Second.Score));
                if (!same) equivalenceAllEqual = false;
                equivalenceRows.Add(new Dictionary<string, object?>
                {
                    ["arm"] = armName,
                    ["row_id"] = row.RowId,
                    ["alpha"] = alpha,
                    ["identical_bitwise"] = same,
                    ["factored_top1"] = factored.Count > 0 ? PredicateName[factored[0].EpisodeId] : null,
                    ["verbatim_top1"] = verbatim.Count > 0 ? PredicateName[verbatim[0].EpisodeId] : null,
                    ["factored_top1_score"] = factored.Count > 0 ? factored[0].Score : (double?)null,
                    ["verbatim_top1_score"] = verbatim.Count > 0 ? verbatim[0].Score : (double?)null
                });
            }
        }
        Say($"сверка разрезанной и построчной форм: совпали побитово во всех случаях: {equivalenceAllEqual}");

        // ── 11. The controls of the independence from the mixing coefficient ─────────────────
        // The requirement of the card: with EQUAL components the result must not
        // depend on the coefficient. It is checked on real numbers: the
        // real vector of the word component of request t1 is taken and substituted into
        // both components. This is pure arithmetic of the features already read,
        // there are no new calls of the corpus here.
        var baseComp = testComponents["t1"];
        var equalVector = baseComp.Bm25Normalised.ToDictionary(kv => kv.Key, kv => kv.Value);

        var equalControl = AlphaSweep(
            new QueryComponents
            {
                QueryText = baseComp.QueryText + " [контроль: составляющие равны]",
                Bm25Normalised = equalVector,
                Knn = equalVector.ToDictionary(kv => kv.Key, kv => kv.Value),
                RawBm25Max = baseComp.RawBm25Max,
                QueryTags = baseComp.QueryTags,
                CandidateOrder = baseComp.CandidateOrder
            }, nominalGrid, "equal_components");

        var zeroKnnControl = AlphaSweep(
            new QueryComponents
            {
                QueryText = baseComp.QueryText + " [контроль: смысловая составляющая обнулена]",
                Bm25Normalised = baseComp.Bm25Normalised,
                Knn = baseComp.CandidateOrder.ToDictionary(id => id, _ => 0.0),
                RawBm25Max = baseComp.RawBm25Max,
                QueryTags = baseComp.QueryTags,
                CandidateOrder = baseComp.CandidateOrder
            }, nominalGrid, "zero_knn_component");

        var zeroBm25Control = AlphaSweep(
            new QueryComponents
            {
                QueryText = baseComp.QueryText + " [контроль: словесная составляющая обнулена]",
                Bm25Normalised = baseComp.CandidateOrder.ToDictionary(id => id, _ => 0.0),
                Knn = baseComp.Knn,
                RawBm25Max = baseComp.RawBm25Max,
                QueryTags = baseComp.QueryTags,
                CandidateOrder = baseComp.CandidateOrder
            }, nominalGrid, "zero_bm25_component");

        Say($"контроль равных составляющих: наибольшее отклонение оценки по девяти коэффициентам "
          + $"{equalControl.MaxScoreDeviation:E3}, разных победителей {equalControl.DistinctWinners.Count}");
        Say($"контроль нулевой смысловой составляющей: разных победителей {zeroKnnControl.DistinctWinners.Count}");
        Say($"контроль нулевой словесной составляющей: разных победителей {zeroBm25Control.DistinctWinners.Count}");

        // ── 12. Where the coefficient could change the answer: exact arithmetic ─────
        // The score of a candidate is linear over the coefficient: score(a) = knn + a*(bm25-knn).
        // So the point where the winner changes can be computed and not enumerated.
        var sensitivity = test.Select(row =>
        {
            var comp = testComponents[row.RowId];
            var ids = comp.CandidateOrder;
            double ScoreAt(int id, double a) =>
                a * comp.Bm25Normalised.GetValueOrDefault(id, 0)
                + (1 - a) * comp.Knn.GetValueOrDefault(id, 0);
            int winnerAtHalf = ids.OrderByDescending(id => ScoreAt(id, 0.5)).First();
            var crossings = new List<object>();
            foreach (int id in ids.Where(i => i != winnerAtHalf))
            {
                double bw = comp.Bm25Normalised.GetValueOrDefault(winnerAtHalf, 0);
                double kw = comp.Knn.GetValueOrDefault(winnerAtHalf, 0);
                double bi = comp.Bm25Normalised.GetValueOrDefault(id, 0);
                double ki = comp.Knn.GetValueOrDefault(id, 0);
                double denom = (bw - kw) - (bi - ki);
                if (Math.Abs(denom) < 1e-15) continue;
                double a = (ki - kw) / denom;
                if (a > 0.0 && a < 1.0)
                    crossings.Add(new Dictionary<string, object?>
                    {
                        ["against_episode"] = PredicateName[id],
                        ["crossover_alpha"] = a,
                        ["inside_grid_0_1_to_0_9"] = a >= 0.1 && a <= 0.9
                    });
            }
            return (object)new Dictionary<string, object?>
            {
                ["row_id"] = row.RowId,
                ["query"] = row.Text,
                ["gold"] = PredicateName[row.GoldEpisode],
                ["winner_at_alpha_0_5"] = PredicateName[winnerAtHalf],
                ["crossovers_in_open_interval"] = crossings,
                ["winner_constant_over_whole_grid"] =
                    !crossings.Any(c => (bool)((Dictionary<string, object?>)c)["inside_grid_0_1_to_0_9"]!),
                ["components"] = ids.OrderBy(i => i).ToDictionary(
                    i => PredicateName[i],
                    i => (object)new Dictionary<string, object?>
                    {
                        ["bm25_normalised"] = comp.Bm25Normalised.GetValueOrDefault(i, 0),
                        ["knn_jaccard"] = comp.Knn.GetValueOrDefault(i, 0)
                    })
            };
        }).ToList();
        int stableRows = sensitivity.Count(s =>
            (bool)((Dictionary<string, object?>)s)["winner_constant_over_whole_grid"]!);
        Say($"строк экзамена, где победитель не меняется ни при одном коэффициенте ряда: " +
            $"{stableRows} из {test.Count}");

        // ── 13. The summary of the results ───────────────────────────────────────────
        WriteJson("after.json", new Dictionary<string, object?>
        {
            ["exam_arm_A"] = examA.Payload,
            ["exam_arm_B"] = examB.Payload,
            ["train_control_arm_A"] = trainA.Payload,
            ["train_control_arm_B"] = trainB.Payload,
            ["refusal"] = refusalRows,
            ["equivalence_factored_vs_verbatim"] = new Dictionary<string, object?>
            {
                ["all_identical_bitwise"] = equivalenceAllEqual,
                ["rows"] = equivalenceRows
            },
            ["alpha_independence_controls"] = new Dictionary<string, object?>
            {
                ["equal_components"] = equalControl.Payload,
                ["zero_knn_component"] = zeroKnnControl.Payload,
                ["zero_bm25_component"] = zeroBm25Control.Payload
            },
            ["alpha_sensitivity_closed_form"] = sensitivity
        });

        var gained = new List<string>();
        var lost = new List<string>();
        var perQuery = new List<object>();
        foreach (var row in test)
        {
            bool okA = examA.Correct[row.RowId];
            bool okB = examB.Correct[row.RowId];
            if (!okA && okB) gained.Add(row.RowId);
            if (okA && !okB) lost.Add(row.RowId);
            perQuery.Add(new Dictionary<string, object?>
            {
                ["row_id"] = row.RowId,
                ["query"] = row.Text,
                ["gold"] = PredicateName[row.GoldEpisode],
                ["arm_A_answer"] = examA.Answer[row.RowId],
                ["arm_A_correct"] = okA,
                ["arm_A_top_score"] = examA.TopScore[row.RowId],
                ["arm_B_answer"] = examB.Answer[row.RowId],
                ["arm_B_correct"] = okB,
                ["arm_B_top_score"] = examB.TopScore[row.RowId],
                ["same_answer"] = examA.Answer[row.RowId] == examB.Answer[row.RowId]
            });
        }

        WriteJson("comparison.json", new Dictionary<string, object?>
        {
            ["factor"] = "коэффициент смеси: рука A — постоянный 0,5; рука B — подобранный по "
                       + "настроечным запросам",
            ["arm_A_alpha"] = alphaA,
            ["arm_B_alpha"] = alphaB,
            ["exam_rows"] = test.Count,
            ["arm_A_exam_correct"] = examA.CorrectCount,
            ["arm_B_exam_correct"] = examB.CorrectCount,
            ["exam_delta"] = examB.CorrectCount - examA.CorrectCount,
            ["exam_constant_answer_ceiling"] = testConstantCeiling,
            ["arm_A_distinct_answers"] = examA.DistinctAnswers,
            ["arm_B_distinct_answers"] = examB.DistinctAnswers,
            ["train_control_rows"] = trainControl.Count,
            ["arm_A_train_control_correct"] = trainA.CorrectCount,
            ["arm_B_train_control_correct"] = trainB.CorrectCount,
            ["train_control_constant_answer_ceiling"] = trainConstantCeiling,
            ["train_control_is_exact_source_recall"] = true,
            ["train_control_note"] = "тексты обучающих строк совпадают с текстами корпуса побуквенно: "
                                   + "это точный возврат выученного, а не обобщение",
            ["gained_rows"] = gained,
            ["lost_rows"] = lost,
            ["per_query"] = perQuery
        });

        // ── 14. The counters, the budget and the expenses ───────────────────────────────────
        int plannedDev = 18;
        int plannedTest = 8;
        int plannedTotal = 26;
        int actualDev = Readouts.GetValueOrDefault("dev_alpha_fit_native", 0)
                      + Readouts.GetValueOrDefault("dev_nominal_grid_completion", 0);
        int actualTest = Readouts.GetValueOrDefault("test_exam", 0);
        int inBudget = actualDev + actualTest;
        int overBudget = Readouts.GetValueOrDefault("cold_before", 0)
                       + Readouts.GetValueOrDefault("train_control", 0)
                       + Readouts.GetValueOrDefault("refusal_probe", 0)
                       + Readouts.GetValueOrDefault("equivalence_check", 0);
        int fusionOnly = Readouts.GetValueOrDefault("equal_components", 0)
                       + Readouts.GetValueOrDefault("zero_knn_component", 0)
                       + Readouts.GetValueOrDefault("zero_bm25_component", 0);

        var proc = Process.GetCurrentProcess();
        WriteJson("metrics.json", new Dictionary<string, object?>
        {
            ["experiment"] = "P30-PRIMARY-01 / P30.1",
            ["budget_named_by_passport"] = new Dictionary<string, object?>
            {
                ["dev_scorings"] = plannedDev,
                ["test_scorings"] = plannedTest,
                ["total_readouts"] = plannedTotal,
                ["corpus_fits"] = 1
            },
            ["budget_actual"] = new Dictionary<string, object?>
            {
                ["dev_scorings"] = actualDev,
                ["dev_scorings_by_native_loop"] = Readouts.GetValueOrDefault("dev_alpha_fit_native", 0),
                ["dev_scorings_added_to_complete_nominal_grid"] =
                    Readouts.GetValueOrDefault("dev_nominal_grid_completion", 0),
                ["test_scorings"] = actualTest,
                ["total_in_budget"] = inBudget,
                ["corpus_fits"] = 1,
                ["alpha_fits"] = 1,
                ["repeat_runs"] = 0
            },
            ["over_budget_operations"] = new List<object>
            {
                new Dictionary<string, object?>
                {
                    ["kind"] = "холодные считывания до подгонки корпуса",
                    ["count"] = Readouts.GetValueOrDefault("cold_before", 0),
                    ["reason"] = "без них нельзя отличить приобретённый навык от исхода 0 -> 0: "
                               + "это обязательное требование договора о действительности обучения"
                },
                new Dictionary<string, object?>
                {
                    ["kind"] = "контроль на обучающих строках после подгонки",
                    ["count"] = Readouts.GetValueOrDefault("train_control", 0),
                    ["reason"] = "набор ПОСЛЕДОВАТЕЛЬНОСТЬ-КОДА называет панель «4 экзаменационных "
                               + "запроса + 12 контролей на обучающих строках», а паспорт требует "
                               + "записать правильные контроли на обучающих строках отдельно; "
                               + "12 строк на каждую из двух рук"
                },
                new Dictionary<string, object?>
                {
                    ["kind"] = "проба отказа",
                    ["count"] = Readouts.GetValueOrDefault("refusal_probe", 0),
                    ["reason"] = "паспорт требует записать отказы отдельно; без пробы неизвестно, "
                               + "как механизм ведёт себя на невиданном проекте и предикате"
                },
                new Dictionary<string, object?>
                {
                    ["kind"] = "сверка разрезанной формы расчёта с построчной",
                    ["count"] = Readouts.GetValueOrDefault("equivalence_check", 0),
                    ["reason"] = "паспорт требует один общий заранее вычисленный набор признаков; "
                               + "равенство такой формы исходной доказывается измерением, а не "
                               + "рассуждением"
                },
                new Dictionary<string, object?>
                {
                    ["kind"] = "вычисления смешивания без обращения к корпусу (контроли "
                             + "независимости от коэффициента)",
                    ["count"] = fusionOnly,
                    ["reason"] = "паспорт требует показать числом, что при равных составляющих "
                               + "результат от коэффициента не зависит, и проверить нулевую "
                               + "составляющую; это арифметика по уже прочитанным признакам, "
                               + "новых обращений к корпусу нет"
                }
            },
            ["over_budget_total_corpus_readouts"] = overBudget,
            ["fusion_only_evaluations"] = fusionOnly,
            ["readouts_by_kind"] = Readouts,
            ["resources"] = new Dictionary<string, object?>
            {
                ["corpus_fit_ms"] = fitMs,
                ["corpus_fit_allocated_bytes"] = fitBytes,
                ["arm_A_alpha_fit_ms"] = null,
                ["arm_A_alpha_fit_allocated_bytes"] = null,
                ["arm_A_alpha_fit_note"] = "не выполнялась: рука A намеренно заморожена на 0,5",
                ["arm_B_alpha_fit_ms"] = tuneMs,
                ["arm_B_alpha_fit_allocated_bytes"] = tuneBytes,
                ["arm_A_exam_ms"] = examA.PanelMs,
                ["arm_A_exam_allocated_bytes"] = examA.PanelBytes,
                ["arm_B_exam_ms"] = examB.PanelMs,
                ["arm_B_exam_allocated_bytes"] = examB.PanelBytes,
                ["arm_A_train_control_ms"] = trainA.PanelMs,
                ["arm_B_train_control_ms"] = trainB.PanelMs,
                ["process_cpu_ms"] = proc.TotalProcessorTime.TotalMilliseconds,
                ["process_peak_working_set_bytes"] = proc.PeakWorkingSet64,
                ["fixed_order_note"] = "порядок всегда A, затем B: разница во времени панелей "
                                     + "включает разовую подготовку среды исполнения и причиной "
                                     + "фактора не объявляется"
            },
            ["model_shape"] = new Dictionary<string, object?>
            {
                ["neural_layers_total"] = null,
                ["neural_layers_trainable"] = null,
                ["note"] = "нейронных слоёв у этого обучаемого нет: обучается словесный указатель "
                         + "(частоты слов, длины текстов эпизодов, средняя длина) и одно число — "
                         + "коэффициент смеси",
                ["neural_optimizer_updates"] = 0,
                ["unit_flow_levels_executed"] = "ни один уровень ILogicalUnit/ILogicalFlow/"
                                              + "ILogicalOrchestrator/ILearningMachine не задействован: "
                                              + "исследуемый механизм E34HybridMatcher живёт в "
                                              + "35.ExperimentsV2 вне иерархии обучаемых единиц"
            }
        });

        WriteJson("interpretation.json", new Dictionary<string, object?>
        {
            ["execution_status"] = "COMPLETED",
            ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
            ["learning_validity_unit"] = "словесный указатель эпизодов (узкая копия продуктового "
                                       + "BM25EpisodeMatcher) плюс коэффициент смеси в переносимом "
                                       + "FusedRank/TuneAlpha из 35.ExperimentsV2/Experiments/"
                                       + "E34HybridMatcher.cs",
            ["acquired_behaviour"] = new Dictionary<string, object?>
            {
                ["cold_correct"] = coldCorrect,
                ["cold_readouts"] = coldRows.Count,
                ["after_fit_exam_correct_arm_A"] = examA.CorrectCount,
                ["after_fit_exam_correct_arm_B"] = examB.CorrectCount
            },
            ["hypothesis_status"] = examB.CorrectCount > examA.CorrectCount
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            ["narrow_boundary"] = "настроечные и экзаменационные строки повторяют структурные ключи "
                                + "обучающих: меняются только обозначения файлов. Это калибровка на "
                                + "новых обозначениях файлов, а НЕ доказательство переноса на новые "
                                + "образцы последовательностей",
            ["what_is_not_measured"] = new List<string>
            {
                "перенос на не встречавшиеся сочетания проекта и текущего предиката",
                "поведение при числе эпизодов, отличном от шести",
                "любая зависимость от порядка подачи файлов, кроме записанной ничьей",
                "качество словесной части на естественном языке: словарь опыта искусственный"
            }
        });

        WriteJson("status.json", new Dictionary<string, object?>
        {
            ["execution_status"] = "COMPLETED",
            ["exit_code"] = 0,
            ["arm_A_alpha"] = alphaA,
            ["arm_B_alpha"] = alphaB,
            ["arm_A_exam"] = $"{examA.CorrectCount}/{test.Count}",
            ["arm_B_exam"] = $"{examB.CorrectCount}/{test.Count}",
            ["readouts_in_budget"] = inBudget,
            ["readouts_over_budget"] = overBudget,
            ["fusion_only_evaluations"] = fusionOnly
        });

        Say($"экзамен: рука A {examA.CorrectCount} из {test.Count}, рука B {examB.CorrectCount} из {test.Count}");
        Say($"контроль на обучающих строках: рука A {trainA.CorrectCount} из {trainControl.Count}, " +
            $"рука B {trainB.CorrectCount} из {trainControl.Count}");
        Say($"считываний в бюджете {inBudget} из {plannedTotal}; сверх бюджета {overBudget}; " +
            $"вычислений смешивания без обращения к корпусу {fusionOnly}");
    }

    private static PanelRow Row(string id, string kind, string project, string file, int current, int gold)
        => new(id, kind, project, file, PredicateWord[current],
               $"{project} {file} {PredicateWord[current]}", gold);

    private sealed class PanelResult
    {
        public required Dictionary<string, bool> Correct { get; init; }
        public required Dictionary<string, string> Answer { get; init; }
        public required Dictionary<string, double?> TopScore { get; init; }
        public required int CorrectCount { get; init; }
        public required int DistinctAnswers { get; init; }
        public required double PanelMs { get; init; }
        public required long PanelBytes { get; init; }
        public required object Payload { get; init; }
    }

    private static PanelResult RunPanel(
        string armName,
        double alpha,
        List<PanelRow> rows,
        Dictionary<string, QueryComponents> components,
        string readoutKind)
    {
        var correct = new Dictionary<string, bool>();
        var answer = new Dictionary<string, string>();
        var topScore = new Dictionary<string, double?>();
        var detail = new List<object>();

        var watch = Stopwatch.StartNew();
        long before = GC.GetAllocatedBytesForCurrentThread();
        foreach (var row in rows)
        {
            var top = HybridFusionCopy.Fuse(components[row.RowId], alpha, topK: 3);
            Count(readoutKind);
            string ans = top.Count > 0 ? PredicateName[top[0].EpisodeId] : "NO_CANDIDATES";
            bool ok = top.Count > 0 && top[0].EpisodeId == row.GoldEpisode;
            correct[row.RowId] = ok;
            answer[row.RowId] = ans;
            topScore[row.RowId] = top.Count > 0 ? top[0].Score : null;
            // A tie for the first place is recorded explicitly: the order of the candidates resolves
            // it silently, and this property of the mechanism must be seen.
            bool tieAtTop = top.Count > 1 && top[0].Score == top[1].Score;
            detail.Add(new Dictionary<string, object?>
            {
                ["row_id"] = row.RowId,
                ["kind"] = row.Kind,
                ["query"] = row.Text,
                ["gold"] = row.GoldEpisode >= 0 ? PredicateName[row.GoldEpisode] : "нет эталона",
                ["answer"] = ans,
                ["correct"] = ok,
                ["top_score"] = top.Count > 0 ? top[0].Score : (double?)null,
                ["tie_at_top"] = tieAtTop,
                ["top3"] = top.Select(t => (object)new Dictionary<string, object?>
                {
                    ["episode"] = PredicateName[t.EpisodeId],
                    ["score"] = t.Score
                }).ToList()
            });
        }
        long after = GC.GetAllocatedBytesForCurrentThread();
        watch.Stop();

        return new PanelResult
        {
            Correct = correct,
            Answer = answer,
            TopScore = topScore,
            CorrectCount = correct.Values.Count(v => v),
            DistinctAnswers = answer.Values.Distinct().Count(),
            PanelMs = watch.Elapsed.TotalMilliseconds,
            PanelBytes = after - before,
            Payload = new Dictionary<string, object?>
            {
                ["arm"] = armName,
                ["alpha"] = alpha,
                ["rows"] = rows.Count,
                ["correct"] = correct.Values.Count(v => v),
                ["distinct_answers"] = answer.Values.Distinct().Count(),
                ["panel_ms"] = watch.Elapsed.TotalMilliseconds,
                ["panel_allocated_bytes"] = after - before,
                ["detail"] = detail
            }
        };
    }

    private sealed class SweepResult
    {
        public required double MaxScoreDeviation { get; init; }
        public required List<string> DistinctWinners { get; init; }
        public required object Payload { get; init; }
    }

    // The run of one set of features over all nine coefficients of the row.
    // There are no calls of the corpus here: the features are already read.
    private static SweepResult AlphaSweep(
        QueryComponents comp, List<double> grid, string readoutKind)
    {
        var rows = new List<object>();
        var winners = new List<string>();
        var perEpisodeScores = new Dictionary<int, List<double>>();
        foreach (double a in grid)
        {
            var top = HybridFusionCopy.Fuse(comp, a, topK: 6);
            Count(readoutKind);
            winners.Add(top.Count > 0 ? PredicateName[top[0].EpisodeId] : "NO_CANDIDATES");
            foreach (var t in top)
            {
                if (!perEpisodeScores.TryGetValue(t.EpisodeId, out var list))
                    perEpisodeScores[t.EpisodeId] = list = new List<double>();
                list.Add(t.Score);
            }
            rows.Add(new Dictionary<string, object?>
            {
                ["alpha"] = a,
                ["winner"] = top.Count > 0 ? PredicateName[top[0].EpisodeId] : "NO_CANDIDATES",
                ["ranking"] = top.Select(t => PredicateName[t.EpisodeId]).ToList(),
                ["scores"] = top.Select(t => t.Score).ToList()
            });
        }
        double maxDeviation = perEpisodeScores.Count == 0
            ? 0.0
            : perEpisodeScores.Values.Max(v => v.Max() - v.Min());
        var distinctWinners = winners.Distinct().ToList();
        var distinctRankings = rows
            .Select(r => string.Join(">", (List<string>)((Dictionary<string, object?>)r)["ranking"]!))
            .Distinct().ToList();

        return new SweepResult
        {
            MaxScoreDeviation = maxDeviation,
            DistinctWinners = distinctWinners,
            Payload = new Dictionary<string, object?>
            {
                ["query"] = comp.QueryText,
                ["alphas_tried"] = grid,
                ["max_score_deviation_across_alphas"] = maxDeviation,
                ["distinct_winners"] = distinctWinners,
                ["distinct_rankings"] = distinctRankings,
                ["result_independent_of_alpha"] = distinctRankings.Count == 1,
                ["rows"] = rows
            }
        };
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static void WriteJson(string name, object payload)
        => WriteText(name, JsonSerializer.Serialize(payload, JsonOptions));

    // Writing in UTF-8 without a byte order mark, only LF line feeds.
    private static void WriteText(string name, string text)
    {
        string path = Path.Combine(ResultRoot, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string normalised = text.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n') + "\n";
        File.WriteAllText(path, normalised, new UTF8Encoding(false));
    }
}
