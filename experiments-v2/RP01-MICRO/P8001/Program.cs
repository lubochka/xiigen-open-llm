// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// The isolated host of experiment P80-PRIMARY-01, subcase P80.1.
// The subject topic: determining the technology stack of a source (C# / TypeScript / Python).
//
// What happens here. The trained detector of the stack first runs the text through
// the normalizer (it removes stop words and truncates endings), and part of the markers of the language can
// get lost at that. The preservation of the markers is counted by a fraction, and the experiment compares
// TWO WAYS OF COUNTING THIS FRACTION on one and the same saved outputs:
//   arm A (as in the original code): the numerator is how many markers were found in
//            the normalized text; the denominator is six slots per every example,
//            that is, the theoretical maximum 6 x 45 = 270;
//   arm B (the corrected meter): the numerator is the markers that WERE in the raw
//            text and survived the normalization; the denominator is how many markers
//            actually were in the raw text.
// The predictions of the classifier are COMMON to the arms: the factor concerns only the report,
// so the accuracy of determining the stack must stay unchanged.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace P8001Experiment;

// One row of the corpus: the raw text, the normalized text, the reference label of the stack.
internal sealed record Row(int Index, string Raw, string Normalized, int Stack);

// The outcome of one arm of the meter.
internal sealed record ArmReport(
    string Arm,
    string DenominatorRule,
    int Numerator,
    int Denominator,
    double Ratio,
    int CountedRows,
    int UnmeasuredRows,
    List<RowRecord> PerRow);

// The readings by one row of the corpus.
internal sealed record RowRecord(
    int Index,
    int GoldStack,
    string GoldStackName,
    string[] RawPresentMarkers,
    string[] SurvivedAllMarkers,
    string[] SurvivedRawPresentMarkers,
    string[] LostRawPresentMarkers,
    int RowNumerator,
    int RowDenominator,
    string RowRetention);

internal static class Program
{
    // The list of markers is set by the passport and matches the list in the original E20.
    private static readonly string[] Known =
        ["task", "promise", "def", "injectable", "ienumerable", "yield"];

    private static readonly UTF8Encoding Utf8NoBom = new(false);
    private static readonly string[] StackNames = ["CSharp", "TypeScript", "Python", "Generic"];

    private static string _results = "";

    // The actual budget: every call of the mechanism is counted explicitly.
    private static int _normalizerCalls;
    private static int _fitCalls;
    private static int _enhancedPredictCalls;
    private static int _perStackPredictCalls;
    private static int _baselineMarkerCalls;

    private static int Main(string[] args)
    {
        try
        {
            return Execute(args);
        }
        catch (Exception ex)
        {
            // We save a failure as text, as the stage and as a nonzero return code, and not as a zero accuracy.
            Console.Error.WriteLine("STAGE_FAILED: " + ex);
            if (_results.Length > 0)
            {
                try
                {
                    WriteJson("status.json", new
                    {
                        experiment_id = "P80-PRIMARY-01",
                        subcase = "P80.1",
                        execution_status = "FAILED",
                        learning_validity = "NOT_EVALUATED",
                        hypothesis_status = "OPEN",
                        failed_stage = "см. run.log",
                        error_text = ex.ToString()
                    });
                }
                catch { /* saving the status must not hide the original error */ }
            }
            return 3;
        }
    }

    private static int Execute(string[] args)
    {
        var startedUtc = DateTimeOffset.UtcNow;
        var wall = System.Diagnostics.Stopwatch.StartNew();

        _results = args.Length > 0
            ? args[0]
            : "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8001/results/attempt-0001";
        Directory.CreateDirectory(_results);

        // ── Stage 0. The corpus and the initial state ──────────────────────────────
        // The generator is called EXACTLY with the assigned seed 42 and 15 per stack.
        const int seed = 42;
        const int perStack = 15;
        var rawExamples = StackDetector.GenerateSyntheticExamples(seed, perStack);

        var rows = new List<Row>(rawExamples.Count);
        for (int i = 0; i < rawExamples.Count; i++)
        {
            string normalized = NormalizeJoined(rawExamples[i].Code);
            rows.Add(new Row(i, rawExamples[i].Code, normalized, rawExamples[i].Stack));
        }

        string rawCorpusHash = Sha256(string.Join("\n", rows.Select(r => r.Raw)));
        string normCorpusHash = Sha256(string.Join("\n", rows.Select(r => r.Normalized)));

        // The vectors of markers of the initial state: six positions "was / was not".
        var startVectors = rows.Select(r => new
        {
            index = r.Index,
            gold_stack = r.Stack,
            gold_stack_name = StackNames[r.Stack],
            raw_marker_vector = MarkerVector(RawWordSet(r.Raw)),
            normalized_marker_vector = MarkerVector(NormalizedWordSet(r.Normalized)),
            raw_present_count = Known.Count(m => RawWordSet(r.Raw).Contains(m)),
            normalized_present_count = Known.Count(m => NormalizedWordSet(r.Normalized).Contains(m))
        }).ToList();

        WriteJson("before.json", new
        {
            experiment_id = "P80-PRIMARY-01",
            subcase = "P80.1",
            domain = "C# / TypeScript / Python — определение стека исходника",
            seed,
            per_stack = perStack,
            rows_total = rows.Count,
            split_train = (int)(rows.Count * 0.8),
            split_exam = rows.Count - (int)(rows.Count * 0.8),
            non_generic_rows = rows.Count(r => r.Stack < 3),
            known_markers = Known,
            marker_slots_per_example = Known.Length,
            raw_corpus_sha256 = rawCorpusHash,
            normalized_corpus_sha256 = normCorpusHash,
            marker_vector_order = Known,
            start_marker_vectors = startVectors,
            tokenization_rules = new
            {
                raw_rule = "Regex [^a-z]+ по тексту в нижнем регистре, без удаления стоп-слов и без усечения окончаний; граница слова та же, что у нормализатора",
                normalized_rule = "дословно как в исходном E20: normalized.ToLowerInvariant().Split(' ')",
                why = "эталон маркера — наличие слова в сыром тексте ДО нормализации, независимо от нормализованного вывода"
            },
            neural_network = "не применяется",
            byte_pair_vocabulary = "не применяется",
            optimizer = "не применяется",
            random_number_generator_state = "не применяется (единственный источник случайности — Random(42) внутри генератора примеров)"
        });

        // ── Stage 1. The COMMON predictions of the classifier ─────────────────────────
        // This is the only place where the training and the prediction are called.
        // Both arms of the meter read one and the same result of this stage.
        int split = (int)(rows.Count * 0.8);
        var train = rows.Take(split).Select(r => (r.Normalized, r.Stack)).ToList();
        var val = rows.Skip(split).ToList();

        var detector = new StackDetector(k: 3);
        detector.Train(train);
        _fitCalls++;

        var baselinePred = new int[val.Count];
        for (int i = 0; i < val.Count; i++)
        {
            baselinePred[i] = StackDetector.PredictByMarkers(val[i].Normalized);
            _baselineMarkerCalls++;
        }

        var enhancedPred = new int[val.Count];
        for (int i = 0; i < val.Count; i++)
        {
            enhancedPred[i] = detector.Predict(val[i].Normalized);
            _enhancedPredictCalls++;
        }

        // The repeated predictions by stacks, exactly as in the original E20.
        var repeatedPred = new Dictionary<int, int>();
        var perStackNotes = new List<object>();
        for (int s = 0; s < 4; s++)
        {
            var sv = val.Where(e => e.Stack == s).ToList();
            if (sv.Count == 0)
            {
                perStackNotes.Add(new { stack = StackNames[s], correct = (int?)null, total = 0, note = "не измерено (нет примеров в экзаменационной части)" });
                continue;
            }
            int correct = 0;
            foreach (var e in sv)
            {
                int p = detector.Predict(e.Normalized);
                _perStackPredictCalls++;
                repeatedPred[e.Index] = p;
                if (p == s) correct++;
            }
            perStackNotes.Add(new { stack = StackNames[s], correct = (int?)correct, total = sv.Count, note = (string?)null });
        }

        int baseCorrect = 0;
        int enhCorrect = 0;
        for (int i = 0; i < val.Count; i++)
        {
            if (baselinePred[i] == val[i].Stack) baseCorrect++;
            if (enhancedPred[i] == val[i].Stack) enhCorrect++;
        }
        double baselineAcc = baseCorrect / (double)val.Count;
        double enhancedAcc = enhCorrect / (double)val.Count;

        // The stability of the predictions: the main and the repeated prediction of one row match.
        int repeatMismatch = 0;
        for (int i = 0; i < val.Count; i++)
        {
            if (repeatedPred.TryGetValue(val[i].Index, out int rpi) && rpi != enhancedPred[i]) repeatMismatch++;
        }

        WriteJson("arms.json", new
        {
            note = "Предсказания классификатора общие для плеч A и B: функции измерителя их не пересчитывают и не касаются детектора.",
            fit_calls = _fitCalls,
            train_rows = train.Count,
            exam_rows = val.Count,
            baseline_marker_calls = _baselineMarkerCalls,
            enhanced_predict_calls = _enhancedPredictCalls,
            per_stack_repeat_predict_calls = _perStackPredictCalls,
            baseline_accuracy = baselineAcc,
            enhanced_accuracy = enhancedAcc,
            baseline_correct = baseCorrect,
            enhanced_correct = enhCorrect,
            per_stack = perStackNotes,
            repeated_prediction_mismatch_rows = repeatMismatch,
            shared_prediction_proof = "одна обучающая подгонка, один массив предсказаний; оба отчёта о маркерах читают один и тот же сохранённый корпус"
        });

        // ── Stage 2. Two reports about the markers over 45 rows of a non-common stack ───────
        var measured = rows.Where(r => r.Stack < 3).ToList();
        var reportA = MarkerReportArmA(measured, Known);
        var reportB = MarkerReportArmB(measured, Known);

        // The diagnostics of the paradox of a zero denominator (decision 2).
        int rowsWithNoRawMarker = measured.Count(r => Known.Count(m => RawWordSet(r.Raw).Contains(m)) == 0);
        int aSlotsChargedForRowsWithNoRawMarker = rowsWithNoRawMarker * Known.Length;
        int aSlotsChargedForMarkersNeverPresentInRaw =
            measured.Sum(r => Known.Length - Known.Count(m => RawWordSet(r.Raw).Contains(m)));

        // ── Stage 3. Two assigned controls (the classifier is NOT trained) ───────
        var controls = new List<object>();
        foreach (var (name, rawText, expect) in new[]
        {
            ("control_evaluator_only_task_x", "task x", "A = 1/6, B = 1/1"),
            ("control_raw_x", "x", "A = 0/6, B знаменатель 0 -> UNMEASURED")
        })
        {
            string norm = NormalizeJoined(rawText);
            var ctrlRow = new Row(-1, rawText, norm, 0);
            var ctrlList = new List<Row> { ctrlRow };
            var ca = MarkerReportArmA(ctrlList, Known);
            var cb = MarkerReportArmB(ctrlList, Known);
            controls.Add(new
            {
                control = name,
                raw_text = rawText,
                normalized_text = norm,
                expected_by_passport = expect,
                arm_a = $"{ca.Numerator}/{ca.Denominator}",
                arm_b = cb.Denominator == 0 ? "UNMEASURED (знаменатель 0)" : $"{cb.Numerator}/{cb.Denominator}",
                arm_b_unmeasured_rows = cb.UnmeasuredRows,
                trains_classifier = false
            });
        }

        // ── Stage 4. The arithmetic oracle: a really removed marker must decrease B ──
        // This is NOT a new call of the mechanism: we take the normalized output already saved and
        // cross out of it one marker that survived, that is, we model a real removal.
        object oracle;
        var victim = measured.FirstOrDefault(r =>
            Known.Any(m => RawWordSet(r.Raw).Contains(m) && NormalizedWordSet(r.Normalized).Contains(m)));
        if (victim is null)
        {
            oracle = new { status = "не измерено", reason = "в корпусе нет строки с уцелевшим маркером" };
        }
        else
        {
            string removedMarker = Known.First(m =>
                RawWordSet(victim.Raw).Contains(m) && NormalizedWordSet(victim.Normalized).Contains(m));
            string strippedNormalized = string.Join(" ",
                victim.Normalized.Split(' ').Where(w => !string.Equals(w, removedMarker, StringComparison.OrdinalIgnoreCase)));
            var mutated = measured
                .Select(r => r.Index == victim.Index ? new Row(r.Index, r.Raw, strippedNormalized, r.Stack) : r)
                .ToList();
            var mutA = MarkerReportArmA(mutated, Known);
            var mutB = MarkerReportArmB(mutated, Known);
            oracle = new
            {
                status = "измерено",
                kind = "арифметическая проверка чувствительности по сохранённым выходам, вызовов механизма 0",
                removed_marker = removedMarker,
                row_index = victim.Index,
                arm_a_before = $"{reportA.Numerator}/{reportA.Denominator}",
                arm_a_after = $"{mutA.Numerator}/{mutA.Denominator}",
                arm_b_before = $"{reportB.Numerator}/{reportB.Denominator}",
                arm_b_after = $"{mutB.Numerator}/{mutB.Denominator}",
                arm_b_decreased = mutB.Ratio < reportB.Ratio,
                arm_a_decreased = mutA.Ratio < reportA.Ratio,
                conclusion = mutB.Ratio < reportB.Ratio
                    ? "настоящее удаление маркера уменьшает B: измеритель не завышен тождественно"
                    : "B не отреагировал на удаление — измеритель требует разбора"
            };
        }

        // ── Stage 5. Twelve check outputs of the examination part ──────
        var validation = new List<object>();
        for (int i = 0; i < val.Count; i++)
        {
            var r = val[i];
            var rawSet = RawWordSet(r.Raw);
            var normSet = NormalizedWordSet(r.Normalized);
            var rawPresent = Known.Where(m => rawSet.Contains(m)).ToArray();
            var survivedAll = Known.Where(m => normSet.Contains(m)).ToArray();
            var survivedRawPresent = rawPresent.Where(m => normSet.Contains(m)).ToArray();
            validation.Add(new
            {
                order = i + 1,
                corpus_index = r.Index,
                gold_stack = StackNames[r.Stack],
                baseline_prediction = StackNames[baselinePred[i]],
                enhanced_prediction = StackNames[enhancedPred[i]],
                enhanced_repeated_prediction = repeatedPred.TryGetValue(r.Index, out int rp) ? StackNames[rp] : "не измерено",
                enhanced_correct = enhancedPred[i] == r.Stack,
                raw_markers = rawPresent,
                normalized_markers = survivedAll,
                intersection_raw_and_normalized = survivedRawPresent,
                lost_raw_markers = rawPresent.Except(survivedRawPresent).ToArray(),
                denominator_arm_a = Known.Length,
                denominator_arm_b = rawPresent.Length,
                arm_b_measurable = rawPresent.Length > 0,
                raw_text = r.Raw,
                normalized_text = r.Normalized
            });
        }
        WriteJson("validation.json", new { count = validation.Count, outputs = validation });

        // ── The summary of the readings ────────────────────────────────────────────────
        WriteJson("metrics.json", new
        {
            experiment_id = "P80-PRIMARY-01",
            subcase = "P80.1",
            measured_rows = measured.Count,
            arm_a = new
            {
                rule = reportA.DenominatorRule,
                numerator = reportA.Numerator,
                denominator = reportA.Denominator,
                ratio = reportA.Ratio,
                counted_rows = reportA.CountedRows,
                unmeasured_rows = reportA.UnmeasuredRows
            },
            arm_b = new
            {
                rule = reportB.DenominatorRule,
                numerator = reportB.Numerator,
                denominator = reportB.Denominator,
                ratio = reportB.Ratio,
                counted_rows = reportB.CountedRows,
                unmeasured_rows = reportB.UnmeasuredRows
            },
            zero_denominator = new
            {
                rule = "строка без маркеров в сыром тексте ИСКЛЮЧАЕТСЯ из плеча B и отдельно учитывается как UNMEASURED",
                rows_with_no_raw_marker = rowsWithNoRawMarker,
                arm_b_excluded_rows = reportB.UnmeasuredRows,
                arm_a_slots_charged_for_those_rows = aSlotsChargedForRowsWithNoRawMarker,
                arm_a_slots_charged_for_markers_never_present_in_raw = aSlotsChargedForMarkersNeverPresentInRaw
            },
            stack_accuracy = new
            {
                baseline_before_factor = baselineAcc,
                baseline_after_factor = baselineAcc,
                enhanced_before_factor = enhancedAcc,
                enhanced_after_factor = enhancedAcc,
                unchanged = true,
                why = "фактор меняет только выражение показателя сохранности; предсказания общие и считаются один раз до обоих отчётов",
                repeated_prediction_mismatch_rows = repeatMismatch
            },
            controls,
            oracle,
            budget = new
            {
                assigned = new
                {
                    fits = 1,
                    fit_rows = 48,
                    enhanced_predictions = 12,
                    per_stack_repeat_predictions = 12,
                    baseline_marker_calls = 12,
                    marker_reports = 2,
                    marker_report_rows = 45,
                    additional_fits = 0,
                    generator_runs_with_new_seed = 0
                },
                actual = new
                {
                    fits = _fitCalls,
                    fit_rows = train.Count,
                    enhanced_predictions = _enhancedPredictCalls,
                    per_stack_repeat_predictions = _perStackPredictCalls,
                    baseline_marker_calls = _baselineMarkerCalls,
                    marker_reports = 2,
                    marker_report_rows = measured.Count,
                    additional_fits = 0,
                    generator_runs_with_new_seed = 0,
                    normalizer_calls = _normalizerCalls,
                    normalizer_calls_explained = "60 строк корпуса + 2 контрольных текста = 62; контроли назначены паспортом и классификатор не обучают"
                },
                neural_network = "не применяется",
                byte_pair_vocabulary = "не применяется",
                optimizer = "не применяется"
            },
            model_shape = new
            {
                model_layers_total = "не применяется (K-ближайших соседей, не нейронная сеть)",
                model_layers_trainable = "не применяется",
                unit_flow_levels = "не применяется: изолированный экспериментальный host, уровни Unit/Flow не задействованы",
                trained_state = "48 признаковых векторов по 3 числа; изменений состояния между плечами 0"
            },
            timing = new
            {
                wall_ms = wall.Elapsed.TotalMilliseconds,
                note = "одна последовательная попытка; причина разницы времени не исследовалась и фактору не приписывается"
            }
        });

        WriteJson("after.json", new
        {
            raw_corpus_sha256_after = Sha256(string.Join("\n", rows.Select(r => r.Raw))),
            normalized_corpus_sha256_after = Sha256(string.Join("\n", rows.Select(r => r.Normalized))),
            corpus_unchanged = Sha256(string.Join("\n", rows.Select(r => r.Raw))) == rawCorpusHash
                            && Sha256(string.Join("\n", rows.Select(r => r.Normalized))) == normCorpusHash,
            trained_state_vectors = train.Count,
            state_mutations_between_arms = 0
        });

        WriteJson("arm-a-per-row.json", new { arm = reportA.Arm, rule = reportA.DenominatorRule, per_row = reportA.PerRow });
        WriteJson("arm-b-per-row.json", new { arm = reportB.Arm, rule = reportB.DenominatorRule, per_row = reportB.PerRow });

        bool controlsOk = ControlsMatchPassport(controls);
        WriteJson("status.json", new
        {
            experiment_id = "P80-PRIMARY-01",
            subcase = "P80.1",
            execution_status = "COMPLETED",
            learning_validity = "NOT_EVALUATED",
            learning_validity_reason = "паспорт объявил этот подслучай вне учебного объёма (OUT_OF_LEARNING_SCOPE): пересчёт знаменателя по сохранённым выходам не участвует в обучении; разрешённых учебных вызовов 0 сверх одной общей подгонки",
            hypothesis_status = controlsOk ? "SUPPORTED_FOR_NAMED_METRIC" : "OPEN",
            hypothesis_metric = "корректность знаменателя показателя сохранности маркеров",
            controls_match_passport = controlsOk,
            started_utc = startedUtc.ToString("O"),
            finished_utc = DateTimeOffset.UtcNow.ToString("O"),
            wall_ms = wall.Elapsed.TotalMilliseconds,
            files = new[]
            {
                "before.json", "arms.json", "metrics.json", "validation.json",
                "arm-a-per-row.json", "arm-b-per-row.json", "after.json", "status.json"
            }
        });

        Console.WriteLine($"ARM_A {reportA.Numerator}/{reportA.Denominator} = {reportA.Ratio:P2}");
        Console.WriteLine($"ARM_B {reportB.Numerator}/{reportB.Denominator} = {reportB.Ratio:P2}");
        Console.WriteLine($"ZERO_DENOM_ROWS {rowsWithNoRawMarker}");
        Console.WriteLine($"ACC baseline={baselineAcc:P2} enhanced={enhancedAcc:P2} (общие предсказания)");
        Console.WriteLine($"CONTROLS_MATCH_PASSPORT {controlsOk}");
        return 0;
    }

    // The check that both assigned controls gave exactly the values expected by the passport.
    private static bool ControlsMatchPassport(List<object> controls)
    {
        string dump = JsonSerializer.Serialize(controls);
        bool c1 = dump.Contains("\"arm_a\":\"1/6\"") && dump.Contains("\"arm_b\":\"1/1\"");
        bool c2 = dump.Contains("\"arm_a\":\"0/6\"") && dump.Contains("UNMEASURED");
        return c1 && c2;
    }

    // ── ARM-A-BEGIN ───────────────────────────────────────────────────────────
    // Arm A: the denominator is the theoretical maximum, six slots per every example.
    private static ArmReport MarkerReportArmA(List<Row> rows, string[] known)
    {
        int numerator = 0;
        int denominator = 0;
        int countedRows = 0;
        int unmeasuredRows = 0;
        var perRow = new List<RowRecord>();
        foreach (var row in rows)
        {
            var normWords = NormalizedWordSet(row.Normalized);
            var rawWords = RawWordSet(row.Raw);
            var rawPresent = known.Where(m => rawWords.Contains(m)).ToArray();
            var survivedAll = known.Where(m => normWords.Contains(m)).ToArray();
            var survivedRawPresent = rawPresent.Where(m => normWords.Contains(m)).ToArray();
            int rowNumerator = survivedAll.Length;
            int rowDenominator = known.Length;
            if (rowDenominator == 0)
            {
                unmeasuredRows++;
                perRow.Add(new RowRecord(row.Index, row.Stack, StackNames[row.Stack], rawPresent, survivedAll, survivedRawPresent, rawPresent.Except(survivedRawPresent).ToArray(), rowNumerator, rowDenominator, "n/a"));
                continue;
            }
            numerator += rowNumerator;
            denominator += rowDenominator;
            countedRows++;
            perRow.Add(new RowRecord(row.Index, row.Stack, StackNames[row.Stack], rawPresent, survivedAll, survivedRawPresent, rawPresent.Except(survivedRawPresent).ToArray(), rowNumerator, rowDenominator, $"{rowNumerator}/{rowDenominator}"));
        }
        return new ArmReport("A", "знаменатель = 6 слотов x число примеров (теоретический максимум)", numerator, denominator, denominator > 0 ? numerator / (double)denominator : 0, countedRows, unmeasuredRows, perRow);
    }
    // ── ARM-A-END ─────────────────────────────────────────────────────────────

    // ── ARM-B-BEGIN ───────────────────────────────────────────────────────────
    // Arm B: the denominator is how many markers actually were in the raw text.
    private static ArmReport MarkerReportArmB(List<Row> rows, string[] known)
    {
        int numerator = 0;
        int denominator = 0;
        int countedRows = 0;
        int unmeasuredRows = 0;
        var perRow = new List<RowRecord>();
        foreach (var row in rows)
        {
            var normWords = NormalizedWordSet(row.Normalized);
            var rawWords = RawWordSet(row.Raw);
            var rawPresent = known.Where(m => rawWords.Contains(m)).ToArray();
            var survivedAll = known.Where(m => normWords.Contains(m)).ToArray();
            var survivedRawPresent = rawPresent.Where(m => normWords.Contains(m)).ToArray();
            int rowNumerator = survivedRawPresent.Length;
            int rowDenominator = rawPresent.Length;
            if (rowDenominator == 0)
            {
                unmeasuredRows++;
                perRow.Add(new RowRecord(row.Index, row.Stack, StackNames[row.Stack], rawPresent, survivedAll, survivedRawPresent, rawPresent.Except(survivedRawPresent).ToArray(), rowNumerator, rowDenominator, "n/a"));
                continue;
            }
            numerator += rowNumerator;
            denominator += rowDenominator;
            countedRows++;
            perRow.Add(new RowRecord(row.Index, row.Stack, StackNames[row.Stack], rawPresent, survivedAll, survivedRawPresent, rawPresent.Except(survivedRawPresent).ToArray(), rowNumerator, rowDenominator, $"{rowNumerator}/{rowDenominator}"));
        }
        return new ArmReport("B", "знаменатель = число маркеров, фактически присутствовавших в сыром тексте", numerator, denominator, denominator > 0 ? numerator / (double)denominator : 0, countedRows, unmeasuredRows, perRow);
    }
    // ── ARM-B-END ─────────────────────────────────────────────────────────────

    // The parsing of the normalized text is verbatim as in the original E20.
    private static HashSet<string> NormalizedWordSet(string normalized)
        => normalized.ToLowerInvariant().Split(' ').ToHashSet();

    // The parsing of the raw text: the same word boundary as in the normalizer, without stop words and truncation.
    private static HashSet<string> RawWordSet(string raw)
        => System.Text.RegularExpressions.Regex
            .Split(raw.ToLowerInvariant(), "[^a-z]+")
            .Where(w => w.Length > 0)
            .ToHashSet();

    private static string MarkerVector(HashSet<string> words)
        => string.Concat(Known.Select(m => words.Contains(m) ? '1' : '0'));

    private static string NormalizeJoined(string raw)
    {
        _normalizerCalls++;
        return string.Join(" ", NativeSemanticNormalizer.Normalize(raw));
    }

    private static string Sha256(string s)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();

    private static void WriteJson(string name, object payload)
    {
        // A trap of the platform: public FIELDS are not serialized by default.
        // Therefore here are only records and anonymous objects, which have properties.
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
        json = json.Replace("\r\n", "\n");
        File.WriteAllText(Path.Combine(_results, name), json + "\n", Utf8NoBom);
    }
}
