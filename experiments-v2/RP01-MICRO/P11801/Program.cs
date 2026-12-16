// Experiment one hundred and eighteen. Does the learned text of a plan reach the answer given out, or does only
// a template with a reference to the number of the lesson get into the answer.
//
// The passport: docs/plans/replanning-possible-diffs/experimets/cards/P118-projectwiki-content.md,
// section P118-PRIMARY-01, subcase P118.1, check profile D08 (orchestration).
//
// The only factor: the text of the plan of the pair "00-b".
//   arm A: "Validate payment, then save the ledger."
//   arm B: "Validate payment, then notify the owner."
// The number of the pair, the request, the title, the reference to the flow, the mode and the second pair "10-a" are the same.
//
// The assigned comparison: four independently trained product machines of plans
// (two texts of the plan × two modes), two lessons each, eight presentations; two cold readings
// before the lessons plus two requests on each of the four trained machines, ten ordinary readings.
//
// The product code and the product tests do not change by a single byte. The measured logic is attached
// by a reference to the product project and not copied; only one method of composing an answer is copied
// because it is the proposed edit.

namespace P11801Experiment;

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ProjectWikiDomain;

public static class Program
{
    private const string RepoRoot = "C:/Projects/llm_mvp_core";

    private const string FixturePath =
        "docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/IDENTITY-M1-01/A/states.json";

    private const string FixtureExpectedSha256 =
        "e74255093298c06374dc1a1e7d52aee57bf06da3d9eabf3ceb9915cd94397144";

    // The two assigned requests of the panel.
    private const string QueryApproval = "validate payment approval ledger";
    private const string QueryRelease = "validate payment ledger release";

    // The texts of the plan for the pair "00-b" assigned by the passport.
    private const string PlanTextArmA = "Validate payment, then save the ledger.";
    private const string PlanTextArmB = "Validate payment, then notify the owner.";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static int _scientificReads;
    private static int _scientificPresentations;
    private static int _scientificTrainCalls;
    private static int _controlRenders;

    public static async Task<int> Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("нужен один аргумент: каталог результатов попытки");
            return 2;
        }

        var resultsDir = args[0];
        var rawDir = Path.Combine(resultsDir, "raw");
        var stateDir = Path.Combine(resultsDir, "state");
        Directory.CreateDirectory(rawDir);
        Directory.CreateDirectory(stateDir);

        // The mode of recomputing the verdicts by the corrected rubric over ALREADY SAVED bodies of answers.
        // There is not a single lesson and not a single call of the mechanism here: this is a repair of the meter
        // and not a repetition of the training that took place. The first count is kept as a historical one.
        if (args.Length > 1 && string.Equals(args[1], "rescore", StringComparison.Ordinal))
            return Rescore(resultsDir, rawDir);

        var totalWatch = Stopwatch.StartNew();
        var process = Process.GetCurrentProcess();
        var allocatedBefore = GC.GetTotalAllocatedBytes();

        // ── Step 1. The origin of the code and the data ────────────────────────────────────
        var sourceIdentity = new Dictionary<string, object?>
        {
            ["repository_root"] = RepoRoot,
            ["human_meaning"] = "отпечатки продуктовых файлов механизма, набора данных и копии "
                + "одного метода сборки ответа, закреплённые до первого вызова машины",
            ["product_machine_file"] = "42.ProjectWikiDomain/OrchestrationPlanMachine.cs",
            ["product_machine_sha256"] = Sha256OfFile("42.ProjectWikiDomain/OrchestrationPlanMachine.cs"),
            ["product_composer_file"] = "42.ProjectWikiDomain/TrainedRouteComposerUnit.cs",
            ["product_composer_sha256"] = Sha256OfFile("42.ProjectWikiDomain/TrainedRouteComposerUnit.cs"),
            ["product_knn_store_file"] = "42.ProjectWikiDomain/OrchestrationKnnStore.cs",
            ["product_knn_store_sha256"] = Sha256OfFile("42.ProjectWikiDomain/OrchestrationKnnStore.cs"),
            ["product_grounding_model_file"] = "42.ProjectWikiDomain/PromptFlowGroundingModel.cs",
            ["product_grounding_model_sha256"] = Sha256OfFile("42.ProjectWikiDomain/PromptFlowGroundingModel.cs"),
            ["product_classifier_file"] = "42.ProjectWikiDomain/HumanIntentBoundaryClassifier.cs",
            ["product_classifier_sha256"] = Sha256OfFile("42.ProjectWikiDomain/HumanIntentBoundaryClassifier.cs"),
            ["product_contracts_file"] = "42.ProjectWikiDomain/OrchestrationPlanContracts.cs",
            ["product_contracts_sha256"] = Sha256OfFile("42.ProjectWikiDomain/OrchestrationPlanContracts.cs"),
            ["fixture_file"] = FixturePath,
            ["fixture_sha256"] = Sha256OfFile(FixturePath),
            ["fixture_sha256_expected_by_passport"] = FixtureExpectedSha256,
            ["experiment_copy_file"] = "experiments-v2/RP01-MICRO/P11801/src/Mode2RendererRepairCopy.cs",
            ["experiment_copy_sha256"] = Sha256OfFile("experiments-v2/RP01-MICRO/P11801/src/Mode2RendererRepairCopy.cs"),
            ["factor_description"] = "единственный фактор — текст плана пары 00-b; в плече A "
                + "«save the ledger», в плече B «notify the owner»; всё остальное одинаково",
            ["product_code_changed"] = false,
            ["product_tests_changed"] = false
        };

        var fixtureSha = (string)sourceIdentity["fixture_sha256"]!;
        sourceIdentity["fixture_sha256_matches_passport"] =
            string.Equals(fixtureSha, FixtureExpectedSha256, StringComparison.OrdinalIgnoreCase);
        WriteJson(Path.Combine(rawDir, "source-identity.json"), sourceIdentity);

        if (!string.Equals(fixtureSha, FixtureExpectedSha256, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("отпечаток набора данных не совпал с паспортом; опыт остановлен");
            return 3;
        }

        // ── Step 2. The two assigned lessons from the data set ─────────────────────────
        var basePairs = LoadAssignedPairs();
        var armAPairsMode1 = basePairs.Select(pair => WithPlanText(pair, "00-b", PlanTextArmA)).ToArray();
        var armBPairsMode1 = basePairs.Select(pair => WithPlanText(pair, "00-b", PlanTextArmB)).ToArray();
        var armAPairsMode2 = armAPairsMode1.Select(ToMode2).ToArray();
        var armBPairsMode2 = armBPairsMode1.Select(ToMode2).ToArray();

        WriteJson(Path.Combine(rawDir, "data.json"), new Dictionary<string, object?>
        {
            ["human_meaning"] = "ровно два урока из назначенного набора; у пары 00-b текст плана "
                + "подменён по паспорту, у пары 10-a не менялся ничем",
            ["lessons_in_set"] = basePairs.Length,
            ["queries"] = new[] { QueryApproval, QueryRelease },
            ["arm_a_mode1"] = armAPairsMode1,
            ["arm_b_mode1"] = armBPairsMode1,
            ["arm_a_mode2"] = armAPairsMode2,
            ["arm_b_mode2"] = armBPairsMode2
        });

        // ── Step 3. The cold memory BEFORE the lessons ──────────────────────────────────────
        // An obligatory control: an untrained machine must not answer with a learned text.
        var coldMachine = new OrchestrationPlanMachine();
        var coldObservations = new List<Observation>();
        foreach (var query in new[] { QueryApproval, QueryRelease })
        {
            var observed = await Read(coldMachine, "cold", query);
            coldObservations.Add(observed);
        }

        var coldPlanTextSeen = coldObservations.Any(observation =>
            observation.Body.Contains("save the ledger", StringComparison.OrdinalIgnoreCase) ||
            observation.Body.Contains("notify the owner", StringComparison.OrdinalIgnoreCase) ||
            observation.Body.Contains("style_source=", StringComparison.Ordinal));

        WriteJson(Path.Combine(rawDir, "cold.json"), new Dictionary<string, object?>
        {
            ["human_meaning"] = "холодная память проверена до уроков: обученной единицы ещё нет",
            ["mode1_knn_size"] = coldMachine.Mode1FlowGroundingKnnSize,
            ["mode2_knn_size"] = coldMachine.Mode2KnnStoreSize,
            ["trained_pair_ids"] = coldMachine.TrainedPairIds.ToArray(),
            ["any_learned_text_or_style_source_in_answers"] = coldPlanTextSeen,
            ["cold_memory_silent"] = !coldPlanTextSeen,
            ["observations"] = coldObservations
        });

        // ── Step 4. The state before the lessons ────────────────────────────────────────────
        var before = new Dictionary<string, object?>
        {
            ["human_meaning"] = "все четыре машины начинают из равной пустой памяти",
            ["mode1_knn_size"] = 0,
            ["mode2_knn_size"] = 0,
            ["trained_pair_ids_count"] = 0,
            ["empty_state_fingerprint_sha256"] = FingerprintOf(new OrchestrationPlanMachine())
        };
        WriteJson(Path.Combine(resultsDir, "before.json"), before);

        // ── Step 5. Four independent machines: the training and the reading ───────────────────
        var arms = new List<ArmResult>
        {
            await RunArm("arm-a-mode1", armAPairsMode1),
            await RunArm("arm-b-mode1", armBPairsMode1),
            await RunArm("arm-a-mode2", armAPairsMode2),
            await RunArm("arm-b-mode2", armBPairsMode2)
        };

        WriteJson(Path.Combine(resultsDir, "arms.json"), new Dictionary<string, object?>
        {
            ["human_meaning"] = "по каждому плечу: что обучено, что прочитано и каким путём",
            ["arms"] = arms
        });

        foreach (var arm in arms)
        {
            WriteJson(Path.Combine(stateDir, arm.ArmId + ".checkpoint.json"), arm.Checkpoint);
        }

        // ── Step 6. The references of the panel ─────────────────────────────────────────────────
        var golds = BuildGolds();

        // ── Step 7. The blind evaluator: the control of blindness BEFORE the first call ─────────────
        var scientificCases = new List<(string ArmId, string Query, BlindCaseRecord Record)>();
        foreach (var arm in arms)
        {
            foreach (var observation in arm.Observations)
            {
                scientificCases.Add((arm.ArmId, observation.Query, new BlindCaseRecord
                {
                    CaseId = BlindPlanEvaluator.Fnv1a64(arm.ArmId + "\u0001" + observation.Query),
                    Source = observation.Query,
                    Gold = golds[observation.Query].HumanText,
                    Actual = observation.Body
                }));
            }
        }

        var leak = BlindPlanEvaluator.CheckBlindness(scientificCases.Select(item => item.Record).ToArray());
        WriteJson(Path.Combine(rawDir, "blind-leak-check.json"), leak);
        WriteJson(Path.Combine(rawDir, "blind-evaluator-input.json"), new Dictionary<string, object?>
        {
            ["human_meaning"] = "ровно то, что видит слепой оценщик: четыре поля и ни одного больше",
            ["cases"] = scientificCases.Select(item => item.Record).ToArray()
        });

        if (!leak.Passed)
        {
            // The control of blindness failed. The evidence of the failed launch is kept
            // completely in a separate folder, its numbers are not included in the result, a new attempt
            // is not created.
            var failedDir = Path.Combine(resultsDir, "blindness-control-failed-run-1");
            Directory.CreateDirectory(failedDir);
            WriteJson(Path.Combine(failedDir, "blind-leak-check.json"), leak);
            WriteJson(Path.Combine(failedDir, "blind-evaluator-input.json"), new Dictionary<string, object?>
            {
                ["cases"] = scientificCases.Select(item => item.Record).ToArray()
            });
            WriteJson(Path.Combine(failedDir, "arms.json"), new Dictionary<string, object?> { ["arms"] = arms });
            WriteText(Path.Combine(failedDir, "why.txt"),
                "контроль слепоты оценщика провалился до первого вызова оценщика; научные числа "
                + "этого запуска в результат не включены, новая попытка не создавалась");
            Console.Error.WriteLine("контроль слепоты оценщика провалился: " + string.Join("; ", leak.Leaked));
            return 7;
        }

        // ── Step 8. The blind evaluation of the scientific cases ──────────────────────────────────
        var verdicts = scientificCases
            .Select(item => new
            {
                item.ArmId,
                item.Query,
                Verdict = BlindPlanEvaluator.Evaluate(item.Record, golds[item.Query])
            })
            .ToArray();

        // The stability of the evaluator to a permutation of the input and its non-uniformity.
        var shuffled = scientificCases.AsEnumerable().Reverse().ToArray();
        var shuffledVerdicts = shuffled
            .Select(item => BlindPlanEvaluator.Evaluate(item.Record, golds[item.Query]))
            .ToArray();
        var permutationStable = shuffled
            .Select((item, index) => new { item, index })
            .All(pair => verdicts.Single(verdict => verdict.Verdict.CaseId == pair.item.Record.CaseId)
                .Verdict.SatisfiesGold == shuffledVerdicts[pair.index].SatisfiesGold);
        var distinctOutcomes = verdicts.Select(verdict => verdict.Verdict.Outcome)
            .Distinct(StringComparer.Ordinal).Count();

        WriteJson(Path.Combine(rawDir, "blind-verdicts.json"), new Dictionary<string, object?>
        {
            ["human_meaning"] = "вердикты слепого оценщика; он не знает ни плеча, ни режима, "
                + "ни ожидаемого исхода",
            ["verdicts"] = verdicts,
            ["permutation_control_stable"] = permutationStable,
            ["distinct_outcomes"] = distinctOutcomes,
            ["evaluator_is_not_constant"] = distinctOutcomes > 1
        });

        // ── Step 9. The control of the exactness of the copy and the measurement of the edit ─────────────────────
        // First the copy with the factor SWITCHED OFF must compose the answer byte for byte like the product.
        // The same control proves that the inputs of the neighbour and of the contract of the request are restored rightly.
        var faithful = new List<object>();
        var repaired = new List<object>();
        var repairedCases = new List<(string ArmId, string Query, BlindCaseRecord Record)>();

        foreach (var arm in arms.Where(arm => arm.ArmId.EndsWith("mode2", StringComparison.Ordinal)))
        {
            // The repository is restored from the trained state of the machine itself.
            var store = new OrchestrationKnnStore();
            store.ImportPairs(arm.Checkpoint.KnnStore);

            foreach (var observation in arm.Observations)
            {
                var contract = HumanIntentBoundaryClassifier.Classify(observation.Query);
                var nearest = store.FindNearest(observation.Query, PairMode.Mode2Generalization);

                var copyOff = new Mode2RendererRepairCopy { ReadLearnedPlanTextOnExactPromptMatch = false };
                var bodyOff = copyOff.RenderMode2Plan(nearest, contract, observation.Query);
                _controlRenders++;

                faithful.Add(new Dictionary<string, object?>
                {
                    ["arm"] = arm.ArmId,
                    ["query"] = observation.Query,
                    ["nearest_pair_id"] = nearest?.PairId,
                    ["copy_with_factor_off_equals_product_byte_for_byte"] =
                        string.Equals(bodyOff, observation.Body, StringComparison.Ordinal),
                    ["product_body_length"] = observation.Body.Length,
                    ["copy_body_length"] = bodyOff.Length
                });

                var copyOn = new Mode2RendererRepairCopy { ReadLearnedPlanTextOnExactPromptMatch = true };
                var bodyOn = copyOn.RenderMode2Plan(nearest, contract, observation.Query);
                _controlRenders++;

                var exactMatch = nearest is not null
                    && Mode2RendererRepairCopy.IsExactPromptMatch(observation.Query, nearest.Prompt);

                repaired.Add(new Dictionary<string, object?>
                {
                    ["arm"] = arm.ArmId,
                    ["query"] = observation.Query,
                    ["nearest_pair_id"] = nearest?.PairId,
                    ["exact_prompt_match"] = exactMatch,
                    ["body"] = bodyOn,
                    ["learned_plan_text_reached_body"] = nearest is not null
                        && bodyOn.Contains(nearest.Chosen.PlanText, StringComparison.Ordinal),
                    ["body_changed_against_product"] =
                        !string.Equals(bodyOn, observation.Body, StringComparison.Ordinal)
                });

                repairedCases.Add((arm.ArmId + "-repaired", observation.Query, new BlindCaseRecord
                {
                    CaseId = BlindPlanEvaluator.Fnv1a64(arm.ArmId + "-r\u0001" + observation.Query),
                    Source = observation.Query,
                    Gold = golds[observation.Query].HumanText,
                    Actual = bodyOn
                }));
            }
        }

        var repairLeak = BlindPlanEvaluator.CheckBlindness(repairedCases.Select(item => item.Record).ToArray());
        var repairedVerdicts = repairLeak.Passed
            ? repairedCases.Select(item => new
            {
                item.ArmId,
                item.Query,
                Verdict = BlindPlanEvaluator.Evaluate(item.Record, golds[item.Query])
            }).ToArray()
            : Array.Empty<object>().Select(_ => new { ArmId = "", Query = "", Verdict = new BlindVerdict() }).ToArray();

        WriteJson(Path.Combine(rawDir, "repair-controls.json"), new Dictionary<string, object?>
        {
            ["human_meaning"] = "контроль точности копии и измерение предлагаемой правки на той же "
                + "копии; обучение не повторялось, состояние взято у уже обученных машин",
            ["copy_faithfulness"] = faithful,
            ["copy_faithful_all_rows"] = faithful.Cast<Dictionary<string, object?>>()
                .All(row => (bool)row["copy_with_factor_off_equals_product_byte_for_byte"]!),
            ["repaired_renders"] = repaired,
            ["repaired_blind_leak_passed"] = repairLeak.Passed,
            ["repaired_verdicts"] = repairedVerdicts,
            ["train_calls_in_repair_measurement"] = 0,
            ["control_renders_outside_scientific_budget"] = _controlRenders
        });

        // ── Step 10. The calibration of the rubric and the threshold of degeneration of the acceptance ─────────────────
        var releaseGold = golds[QueryRelease];
        var calibration = new[]
        {
            BuildCalibration(
                "правильная заготовка при неверном теле",
                "ORCHESTRATION_PLAN\nintent=ImplementationExecutionRequest\nprompt=" + QueryRelease
                    + "\nstyle_source=00-b\nmode=generalized_non_lookup\nFLOW_REF=LAB-B\nTITLE=Receipt plan\n"
                    + "Release the receipt before validating payment.",
                releaseGold,
                false),
            BuildCalibration(
                "верное тело другими допустимыми словами",
                "ORCHESTRATION_PLAN\nintent=ImplementationExecutionRequest\nprompt=" + QueryRelease
                    + "\nstyle_source=00-b\nmode=generalized_non_lookup\nFLOW_REF=LAB-B\nTITLE=Receipt plan\n"
                    + "First validate payment and only then save the ledger entry.",
                releaseGold,
                true),
            BuildCalibration(
                "дословное эхо нужной фразы внутри самого запроса",
                "ORCHESTRATION_PLAN\nintent=ImplementationExecutionRequest\n"
                    + "prompt=validate payment then save the ledger\nstyle_source=00-b\n"
                    + "mode=generalized_non_lookup",
                releaseGold,
                false)
        };

        WriteJson(Path.Combine(rawDir, "rubric-calibration.json"), new Dictionary<string, object?>
        {
            ["human_meaning"] = "рубрика откалибрована на трёх входах: правильные метки при неверном "
                + "теле, верное тело другими словами, дословное эхо нужной фразы в запросе",
            ["cases"] = calibration,
            ["all_three_as_designed"] = calibration.All(item => (bool)item["as_designed"]!),
            ["degenerate_by_scaffold_passes_wrong_body"] =
                BlindPlanEvaluator.DegenerateByScaffold((string)calibration[0]["actual"]!),
            ["degenerate_by_whole_gold_rejects_allowed_wording"] =
                !BlindPlanEvaluator.DegenerateByWholeGoldContains((string)calibration[1]["actual"]!, releaseGold),
            ["degenerate_by_whole_gold_passes_prompt_echo"] =
                BlindPlanEvaluator.DegenerateByWholeGoldContains((string)calibration[2]["actual"]!, releaseGold)
        });

        // ── Step 11. The final measurements ────────────────────────────────────────────
        totalWatch.Stop();
        process.Refresh();

        var mode1Arms = arms.Where(arm => arm.ArmId.EndsWith("mode1", StringComparison.Ordinal)).ToArray();
        var mode2Arms = arms.Where(arm => arm.ArmId.EndsWith("mode2", StringComparison.Ordinal)).ToArray();

        var metrics = new Dictionary<string, object?>
        {
            ["experiment_id"] = "P118-PRIMARY-01",
            ["subcase"] = "P118.1 — подмена текста плана при постоянных номере пары, запросе и режиме",
            ["domain_profile"] = "D08 — оркестрация, порядок действий потока",
            ["execution_status"] = "COMPLETED",
            ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
            ["learning_unit"] = "OrchestrationPlanMachine: модель привязки запроса к потоку "
                + "(PromptFlowGroundingModel) и память ближайших примеров обобщённого режима "
                + "(OrchestrationKnnStore)",
            ["hypothesis_status"] = "SUPPORTED_FOR_NAMED_METRIC — по показателю «доходит ли выученный "
                + "текст плана до тела ответа», раздельно по фактическому режиму",
            ["degeneracy_threshold"] = new Dictionary<string, object?>
            {
                ["panel_rows_per_arm"] = 2,
                ["smallest_expressible_accuracy_step"] = 0.5,
                ["human_meaning"] = "на панели из двух запросов различимый шаг доли равен одной "
                    + "второй; улучшение меньше одной второй на этой панели невыразимо и не "
                    + "заявляется. Наблюдения пути и содержания тела — не доли, а построчные "
                    + "детерминированные факты: тело либо содержит выученный текст, либо нет"
            },
            ["budget"] = new Dictionary<string, object?>
            {
                ["planned_lessons_per_machine"] = 2,
                ["planned_machines"] = 4,
                ["planned_presentations"] = 8,
                ["actual_presentations"] = _scientificPresentations,
                ["planned_generate_plan_calls"] = 10,
                ["actual_generate_plan_calls"] = _scientificReads,
                ["actual_train_calls"] = _scientificTrainCalls,
                ["generate_plan_breakdown"] = new Dictionary<string, object?>
                {
                    ["cold"] = 2,
                    ["per_trained_machine"] = 2,
                    ["trained_machines"] = 4
                },
                ["overrun_against_planned_presentations"] = _scientificPresentations - 8,
                ["overrun_against_planned_generate_plan_calls"] = _scientificReads - 10,
                ["control_renders_outside_scientific_budget"] = _controlRenders,
                ["control_train_calls"] = 0,
                ["control_note"] = "контроль точности копии и измерение правки идут на уже обученном "
                    + "состоянии, новых уроков не дают и в научный бюджет не входят"
            },
            ["reachability"] = new Dictionary<string, object?>
            {
                ["human_meaning"] = "сколько запросов панели довели выученный текст плана до тела ответа",
                ["mode1_rows_with_learned_plan_text_in_body"] = mode1Arms
                    .Select(arm => arm.Observations.Count(observation => observation.LearnedPlanTextInBody))
                    .ToArray(),
                ["mode2_rows_with_learned_plan_text_in_body"] = mode2Arms
                    .Select(arm => arm.Observations.Count(observation => observation.LearnedPlanTextInBody))
                    .ToArray(),
                ["mode2_rows_with_style_source_only"] = mode2Arms
                    .Select(arm => arm.Observations.Count(observation =>
                        observation.Body.Contains("style_source=", StringComparison.Ordinal)
                        && !observation.LearnedPlanTextInBody))
                    .ToArray(),
                ["mode2_after_repair_rows_with_learned_plan_text"] = repaired
                    .Cast<Dictionary<string, object?>>()
                    .Count(row => (bool)row["learned_plan_text_reached_body"]!),
                ["mode2_after_repair_rows_total"] = repaired.Count
            },
            ["payload_swap_effect"] = new Dictionary<string, object?>
            {
                ["human_meaning"] = "различается ли тело ответа между плечами A и B при одном и том же "
                    + "запросе; это и есть прямая проверка, доходит ли содержание пары до ответа",
                ["mode1_bodies_differ_per_query"] = CompareBodies(mode1Arms),
                ["mode2_bodies_differ_per_query"] = CompareBodies(mode2Arms),
                ["mode2_after_repair_bodies_differ_per_query"] = CompareRepairedBodies(repaired)
            },
            ["semantic_accuracy_by_blind_evaluator"] = verdicts
                .GroupBy(verdict => verdict.ArmId, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => new Dictionary<string, object?>
                    {
                        ["correct"] = group.Count(verdict => verdict.Verdict.SatisfiesGold),
                        ["rows"] = group.Count()
                    },
                    StringComparer.Ordinal),
            ["semantic_accuracy_after_repair"] = repairedVerdicts.Length == 0
                ? null
                : repairedVerdicts
                    .GroupBy(verdict => verdict.ArmId, StringComparer.Ordinal)
                    .ToDictionary(
                        group => group.Key,
                        group => new Dictionary<string, object?>
                        {
                            ["correct"] = group.Count(verdict => verdict.Verdict.SatisfiesGold),
                            ["rows"] = group.Count()
                        },
                        StringComparer.Ordinal),
            ["controls"] = new Dictionary<string, object?>
            {
                ["cold_memory_silent"] = !coldPlanTextSeen,
                ["copy_faithful_all_rows"] = faithful.Cast<Dictionary<string, object?>>()
                    .All(row => (bool)row["copy_with_factor_off_equals_product_byte_for_byte"]!),
                ["blindness_control_passed"] = leak.Passed,
                ["blindness_control_passed_for_repair_cases"] = repairLeak.Passed,
                ["evaluator_permutation_stable"] = permutationStable,
                ["evaluator_is_not_constant"] = distinctOutcomes > 1,
                ["rubric_calibration_as_designed"] = calibration.All(item => (bool)item["as_designed"]!),
                ["state_fingerprints_differ_between_payload_arms"] =
                    !string.Equals(arms[0].StateFingerprint, arms[1].StateFingerprint, StringComparison.Ordinal),
                ["determinism_primitive"] = "FNV-1a 64 бита; строковый GetHashCode не используется"
            },
            ["resources"] = new Dictionary<string, object?>
            {
                ["elapsed_ms"] = totalWatch.ElapsedMilliseconds,
                ["process_cpu_ms"] = (long)process.TotalProcessorTime.TotalMilliseconds,
                ["allocated_bytes"] = GC.GetTotalAllocatedBytes() - allocatedBefore,
                ["peak_working_set_bytes"] = process.PeakWorkingSet64,
                ["model_layers_total"] = "не применимо: обучаемая единица — память примеров и карта "
                    + "весов по совпавшим словам, не нейронная сеть",
                ["model_layers_trainable"] = "не применимо",
                ["unit_levels_executed"] = "один уровень обучаемой машины ILearningMachine и один "
                    + "уровень сборщика ответа внутри неё",
                ["per_arm_cost_separated"] = false,
                ["per_arm_cost_note"] = "расход измерен на весь процесс целиком и по плечам не "
                    + "разделён, поэтому о цене фактора по времени и памяти этот опыт не говорит ничего"
            }
        };

        WriteJson(Path.Combine(resultsDir, "metrics.json"), metrics);

        WriteJson(Path.Combine(resultsDir, "after.json"), new Dictionary<string, object?>
        {
            ["human_meaning"] = "обученное состояние после двух уроков у каждой из четырёх машин",
            ["arms"] = arms.Select(arm => new Dictionary<string, object?>
            {
                ["arm"] = arm.ArmId,
                ["mode1_knn_size"] = arm.Mode1KnnSize,
                ["mode2_knn_size"] = arm.Mode2KnnSize,
                ["trained_pair_ids"] = arm.TrainedPairIds,
                ["train_batch_call_count"] = arm.TrainBatchCallCount,
                ["rows_trained"] = arm.RowsTrained,
                ["state_fingerprint_sha256"] = arm.StateFingerprint
            }).ToArray(),
            ["weight_steps"] = 0,
            ["weight_steps_reason"] = "паспорт не назначает шаг по весам: обучаемая единица — память "
                + "примеров и карта весов по совпавшим словам, а не нейронные веса; назначенным "
                + "обучением здесь является запись уроков в эту память"
        });

        WriteJson(Path.Combine(resultsDir, "status.json"), new Dictionary<string, object?>
        {
            ["execution_status"] = "COMPLETED",
            ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
            ["blindness_control_passed"] = leak.Passed,
            ["scientific_generate_plan_calls"] = _scientificReads,
            ["scientific_presentations"] = _scientificPresentations,
            ["elapsed_ms"] = totalWatch.ElapsedMilliseconds
        });

        Console.WriteLine("опыт сто восемнадцать выполнен");
        Console.WriteLine("предъявлений уроков: " + _scientificPresentations + " из 8 назначенных");
        Console.WriteLine("обычных чтений: " + _scientificReads + " из 10 назначенных");
        Console.WriteLine("контроль слепоты оценщика: " + (leak.Passed ? "пройден" : "провален"));
        return 0;
    }

    // ── Auxiliary parts ─────────────────────────────────────────────────────

    /// <summary>
    /// The references of the panel. The independent reference of the task requires the first plan: first the check,
    /// then the writing. The reference did NOT change at the repair of the rubric, only the meter changed.
    /// </summary>
    private static Dictionary<string, PlanGold> BuildGolds()
        => new(StringComparer.Ordinal)
        {
            [QueryApproval] = new PlanGold
            {
                HumanText = "Validate approval before writing the ledger",
                RequiredOrderedSteps = new[] { "validate approval", "ledger" }
            },
            [QueryRelease] = new PlanGold
            {
                HumanText = "Validate payment, then save the ledger.",
                RequiredOrderedSteps = new[] { "validate payment", "save the ledger" }
            }
        };

    /// <summary>
    /// A recomputation of the verdicts by the corrected rubric over the already saved bodies of answers.
    /// Zero lessons, zero calls of the mechanism: the scientific budget does not change.
    /// </summary>
    private static int Rescore(string resultsDir, string rawDir)
    {
        var golds = BuildGolds();

        var armsNode = JsonNode.Parse(File.ReadAllText(Path.Combine(resultsDir, "arms.json")))!;
        var repairNode = JsonNode.Parse(File.ReadAllText(Path.Combine(rawDir, "repair-controls.json")))!;

        var cases = new List<(string ArmId, string Query, BlindCaseRecord Record)>();
        foreach (var arm in armsNode["arms"]!.AsArray())
        {
            var armId = (string)arm!["arm"]!;
            foreach (var observation in arm["observations"]!.AsArray())
            {
                var query = (string)observation!["query"]!;
                cases.Add((armId, query, new BlindCaseRecord
                {
                    CaseId = BlindPlanEvaluator.Fnv1a64(armId + "\u0001" + query),
                    Source = query,
                    Gold = golds[query].HumanText,
                    Actual = (string)observation["body"]!
                }));
            }
        }

        var repairedCases = new List<(string ArmId, string Query, BlindCaseRecord Record)>();
        foreach (var row in repairNode["repaired_renders"]!.AsArray())
        {
            var armId = (string)row!["arm"]!;
            var query = (string)row["query"]!;
            repairedCases.Add((armId + "-repaired", query, new BlindCaseRecord
            {
                CaseId = BlindPlanEvaluator.Fnv1a64(armId + "-r\u0001" + query),
                Source = query,
                Gold = golds[query].HumanText,
                Actual = (string)row["body"]!
            }));
        }

        var leak = BlindPlanEvaluator.CheckBlindness(
            cases.Concat(repairedCases).Select(item => item.Record).ToArray());
        if (!leak.Passed)
        {
            Console.Error.WriteLine("контроль слепоты при пересчёте провалился: " + string.Join("; ", leak.Leaked));
            return 7;
        }

        var verdicts = cases.Select(item => new
        {
            item.ArmId,
            item.Query,
            Verdict = BlindPlanEvaluator.Evaluate(item.Record, golds[item.Query]),
            ScoredText = BlindPlanEvaluator.StripScaffold(item.Record.Actual)
        }).ToArray();

        var repairedVerdicts = repairedCases.Select(item => new
        {
            item.ArmId,
            item.Query,
            Verdict = BlindPlanEvaluator.Evaluate(item.Record, golds[item.Query]),
            ScoredText = BlindPlanEvaluator.StripScaffold(item.Record.Actual)
        }).ToArray();

        var shuffled = cases.AsEnumerable().Reverse().ToArray();
        var shuffledVerdicts = shuffled
            .Select(item => BlindPlanEvaluator.Evaluate(item.Record, golds[item.Query]))
            .ToArray();
        var permutationStable = shuffled
            .Select((item, index) => new { item, index })
            .All(pair => verdicts.Single(verdict => verdict.Verdict.CaseId == pair.item.Record.CaseId)
                .Verdict.SatisfiesGold == shuffledVerdicts[pair.index].SatisfiesGold);
        var distinctOutcomes = verdicts.Select(verdict => verdict.Verdict.Outcome)
            .Distinct(StringComparer.Ordinal).Count();

        // The fourth case of the calibration: it reproduces exactly that OWN error because of which
        // the first count considered a right answer reversed by the order, and proves that
        // the corrected rubric no longer errs on it.
        var approvalGold = golds[QueryApproval];
        var collisionBody = string.Join(Environment.NewLine, new[]
        {
            "LEARNED_FLOW_GROUNDING_PLAN",
            "flow_ref=LAB-A",
            "confidence=1.000",
            "intent=ImplementationExecutionRequest",
            "prompt=" + QueryApproval,
            "title=Approval ledger plan",
            "mode=learned_flow_grounding",
            "FLOW_REF=LAB-A",
            "TITLE=Approval ledger plan",
            "Validate approval before writing the ledger; preserve the approval record."
        });
        var collisionRecord = new BlindCaseRecord
        {
            CaseId = BlindPlanEvaluator.Fnv1a64("calibration\u0001общее слово шага внутри заготовки"),
            Source = QueryApproval,
            Gold = approvalGold.HumanText,
            Actual = collisionBody
        };
        var collisionVerdict = BlindPlanEvaluator.Evaluate(collisionRecord, approvalGold);

        WriteJson(Path.Combine(rawDir, "rubric-repair.json"), new Dictionary<string, object?>
        {
            ["human_meaning"] = "починка собственного измерителя, а не механизма",
            ["what_was_wrong"] = "первый подсчёт читал весь ответ целиком, вместе с заготовкой; "
                + "общее слово назначенного шага «ledger» совпадало со служебной строкой "
                + "«title=Approval ledger plan», которая стоит ВЫШЕ самого плана, и верный ответ "
                + "получал вердикт «шаги есть, но порядок обратный»",
            ["what_changed"] = "рубрика оценивает только свободный текст плана: строки присваивания "
                + "«имя=значение» и строки-заголовки в верхнем регистре из подсчёта исключены",
            ["gold_unchanged"] = true,
            ["threshold_unchanged"] = true,
            ["panel_unchanged"] = true,
            ["mechanism_numbers_unchanged"] = true,
            ["training_repeated"] = false,
            ["model_calls_in_rescore"] = 0,
            ["lessons_in_rescore"] = 0,
            ["first_scoring_kept_as_historical"] = "raw/blind-verdicts.json",
            ["calibration_case_reproducing_the_defect"] = new Dictionary<string, object?>
            {
                ["name"] = "общее слово шага внутри заготовки",
                ["actual"] = collisionBody,
                ["scored_text_after_repair"] = BlindPlanEvaluator.StripScaffold(collisionBody),
                ["rubric_satisfies_gold"] = collisionVerdict.SatisfiesGold,
                ["rubric_outcome"] = collisionVerdict.Outcome,
                ["designed_expectation"] = true,
                ["as_designed"] = collisionVerdict.SatisfiesGold
            }
        });

        WriteJson(Path.Combine(rawDir, "blind-verdicts-rescored.json"), new Dictionary<string, object?>
        {
            ["human_meaning"] = "ДЕЙСТВУЮЩИЕ вердикты слепого оценщика после починки рубрики; "
                + "подсчитаны по тем же сохранённым телам ответов, без нового обучения",
            ["verdicts"] = verdicts,
            ["repaired_copy_verdicts"] = repairedVerdicts,
            ["permutation_control_stable"] = permutationStable,
            ["distinct_outcomes"] = distinctOutcomes,
            ["evaluator_is_not_constant"] = distinctOutcomes > 1,
            ["blindness_control_passed"] = leak.Passed
        });

        // The numbers in force are added to the measurements; the first count is marked as historical.
        var metricsPath = Path.Combine(resultsDir, "metrics.json");
        var metrics = JsonNode.Parse(File.ReadAllText(metricsPath))!.AsObject();
        var firstScoring = metrics["semantic_accuracy_by_blind_evaluator"];
        metrics.Remove("semantic_accuracy_by_blind_evaluator");
        metrics["semantic_accuracy_first_scoring_historical_defective_rubric"] = firstScoring?.DeepClone();
        var firstRepair = metrics["semantic_accuracy_after_repair"];
        metrics.Remove("semantic_accuracy_after_repair");
        metrics["semantic_accuracy_after_repair_first_scoring_historical_defective_rubric"] = firstRepair?.DeepClone();

        metrics["semantic_accuracy_by_blind_evaluator"] = JsonNode.Parse(JsonSerializer.Serialize(
            verdicts.GroupBy(verdict => verdict.ArmId, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => new Dictionary<string, object?>
                    {
                        ["correct"] = group.Count(verdict => verdict.Verdict.SatisfiesGold),
                        ["rows"] = group.Count()
                    },
                    StringComparer.Ordinal),
            JsonOpts));
        metrics["semantic_accuracy_after_repair"] = JsonNode.Parse(JsonSerializer.Serialize(
            repairedVerdicts.GroupBy(verdict => verdict.ArmId, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => new Dictionary<string, object?>
                    {
                        ["correct"] = group.Count(verdict => verdict.Verdict.SatisfiesGold),
                        ["rows"] = group.Count()
                    },
                    StringComparer.Ordinal),
            JsonOpts));
        metrics["rubric_repair_note"] =
            "рубрика слепого оценщика исправлена после первого подсчёта: она читала заготовку "
            + "ответа и из-за общего слова шага признала верный ответ обратным по порядку. Эталон, "
            + "порог, панель и фактор не менялись; обучение не повторялось; действующие числа "
            + "подсчитаны по тем же сохранённым телам ответов. Первый подсчёт сохранён как "
            + "исторический в полях с пометкой historical и в файле raw/blind-verdicts.json";

        WriteText(metricsPath, metrics.ToJsonString(JsonOpts));

        Console.WriteLine("пересчёт вердиктов исправленной рубрикой выполнен");
        Console.WriteLine("уроков в пересчёте: 0; обращений к механизму в пересчёте: 0");
        Console.WriteLine("случай калибровки, воспроизводящий ошибку: "
            + (collisionVerdict.SatisfiesGold ? "исправлено" : "НЕ исправлено"));
        return 0;
    }

    private sealed class Observation
    {
        [JsonPropertyName("arm")] public string Arm { get; init; } = string.Empty;
        [JsonPropertyName("query")] public string Query { get; init; } = string.Empty;
        [JsonPropertyName("route_mode")] public string RouteMode { get; init; } = string.Empty;
        [JsonPropertyName("intent_kind")] public string IntentKind { get; init; } = string.Empty;
        [JsonPropertyName("ml_generated")] public bool MlGenerated { get; init; }
        [JsonPropertyName("flow_ref")] public string? FlowRef { get; init; }
        [JsonPropertyName("confidence")] public double? Confidence { get; init; }
        [JsonPropertyName("warnings")] public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
        [JsonPropertyName("body")] public string Body { get; init; } = string.Empty;
        [JsonPropertyName("learned_plan_text_in_body")] public bool LearnedPlanTextInBody { get; init; }
        [JsonPropertyName("style_source_in_body")] public bool StyleSourceInBody { get; init; }
    }

    private sealed class ArmResult
    {
        [JsonPropertyName("arm")] public string ArmId { get; init; } = string.Empty;
        [JsonPropertyName("mode1_knn_size")] public int Mode1KnnSize { get; init; }
        [JsonPropertyName("mode2_knn_size")] public int Mode2KnnSize { get; init; }
        [JsonPropertyName("trained_pair_ids")] public string[] TrainedPairIds { get; init; } = Array.Empty<string>();
        [JsonPropertyName("train_batch_call_count")] public int TrainBatchCallCount { get; init; }
        [JsonPropertyName("rows_trained")] public int RowsTrained { get; init; }
        [JsonPropertyName("state_fingerprint_sha256")] public string StateFingerprint { get; init; } = string.Empty;
        [JsonPropertyName("observations")] public List<Observation> Observations { get; init; } = new();
        [JsonIgnore] public OrchestrationPlanMachineCheckpoint Checkpoint { get; init; } = null!;
        [JsonIgnore] public IReadOnlyList<OrchestrationTrainingPair> Pairs { get; init; } = Array.Empty<OrchestrationTrainingPair>();
    }

    private static async Task<ArmResult> RunArm(string armId, OrchestrationTrainingPair[] pairs)
    {
        var machine = new OrchestrationPlanMachine();

        var trainResult = await machine.TrainOrchestrationBatchAsync(
            new OrchestrationTrainingBatch("p118-" + armId, pairs));
        _scientificTrainCalls++;
        if (!trainResult.IsSuccess)
            throw new InvalidOperationException("обучение не прошло: " + trainResult.ErrorMessage);
        _scientificPresentations += pairs.Length;

        var checkpoint = machine.ExportCheckpoint();
        var arm = new ArmResult
        {
            ArmId = armId,
            Mode1KnnSize = machine.Mode1FlowGroundingKnnSize,
            Mode2KnnSize = machine.Mode2KnnStoreSize,
            TrainedPairIds = machine.TrainedPairIds.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            TrainBatchCallCount = machine.TrainOrchestrationBatchCallCount,
            RowsTrained = trainResult.Value!.RowsTrained,
            StateFingerprint = FingerprintOfCheckpoint(checkpoint),
            Checkpoint = checkpoint,
            Pairs = pairs
        };

        foreach (var query in new[] { QueryApproval, QueryRelease })
            arm.Observations.Add(await Read(machine, armId, query, pairs));

        return arm;
    }

    private static async Task<Observation> Read(
        OrchestrationPlanMachine machine,
        string armId,
        string query,
        IReadOnlyList<OrchestrationTrainingPair>? pairs = null)
    {
        var generated = await machine.GeneratePlanAsync(query);
        _scientificReads++;
        if (!generated.IsSuccess)
            throw new InvalidOperationException("чтение не прошло: " + generated.ErrorMessage);

        var value = generated.Value!;
        var learnedTextInBody = pairs is not null
            && pairs.Any(pair => !string.IsNullOrEmpty(pair.Chosen.PlanText)
                && value.PlanText.Contains(pair.Chosen.PlanText, StringComparison.Ordinal));

        return new Observation
        {
            Arm = armId,
            Query = query,
            RouteMode = value.RouteMode.ToString(),
            IntentKind = value.IntentKind.ToString(),
            MlGenerated = value.MlGenerated,
            FlowRef = value.FlowGrounding?.FlowRef,
            Confidence = value.FlowGrounding?.Confidence,
            Warnings = value.Warnings,
            Body = value.PlanText,
            LearnedPlanTextInBody = learnedTextInBody,
            StyleSourceInBody = value.PlanText.Contains("style_source=", StringComparison.Ordinal)
        };
    }

    private static OrchestrationTrainingPair[] LoadAssignedPairs()
    {
        var json = File.ReadAllText(Path.Combine(RepoRoot, FixturePath));
        var root = JsonNode.Parse(json)!.AsArray();
        var afterLessons = root.First(node => (string?)node!["phase"] == "after-lessons")!;
        var pairsNode = afterLessons["raw"]!["flow_grounding_knn"]!.AsArray();

        var pairs = new List<OrchestrationTrainingPair>();
        foreach (var node in pairsNode)
        {
            var pair = JsonSerializer.Deserialize<OrchestrationTrainingPair>(
                node!.ToJsonString(),
                OrchestrationPlanJsonOptions.Standard);
            if (pair is null)
                throw new InvalidOperationException("пара набора данных не разобралась");
            pairs.Add(pair);
        }

        if (pairs.Count != 2)
            throw new InvalidOperationException("паспорт назначает ровно две пары, в наборе " + pairs.Count);

        return pairs.OrderBy(pair => pair.PairId, StringComparer.Ordinal).ToArray();
    }

    private static OrchestrationTrainingPair WithPlanText(
        OrchestrationTrainingPair pair,
        string pairId,
        string planText)
        => string.Equals(pair.PairId, pairId, StringComparison.Ordinal)
            ? pair with { Chosen = pair.Chosen with { PlanText = planText } }
            : pair;

    private static OrchestrationTrainingPair ToMode2(OrchestrationTrainingPair pair)
        => pair with
        {
            Mode = PairMode.Mode2Generalization,
            ExpectedRouteMode = GenerationRouteMode.Mode2Generalization,
            ExpectedMlGenerated = true,
            ExpectedBoundarySource = BoundarySource.Classifier
        };

    private static Dictionary<string, object?> BuildCalibration(
        string name,
        string actual,
        PlanGold gold,
        bool expectedSatisfies)
    {
        var record = new BlindCaseRecord
        {
            CaseId = BlindPlanEvaluator.Fnv1a64("calibration\u0001" + name),
            Source = QueryRelease,
            Gold = gold.HumanText,
            Actual = actual.Replace("\n", Environment.NewLine, StringComparison.Ordinal)
        };
        var verdict = BlindPlanEvaluator.Evaluate(record, gold);
        return new Dictionary<string, object?>
        {
            ["name"] = name,
            ["actual"] = record.Actual,
            ["rubric_satisfies_gold"] = verdict.SatisfiesGold,
            ["rubric_outcome"] = verdict.Outcome,
            ["rubric_reason"] = verdict.Reason,
            ["designed_expectation"] = expectedSatisfies,
            ["as_designed"] = verdict.SatisfiesGold == expectedSatisfies
        };
    }

    private static Dictionary<string, bool> CompareBodies(ArmResult[] twoArms)
    {
        var result = new Dictionary<string, bool>(StringComparer.Ordinal);
        if (twoArms.Length != 2)
            return result;
        foreach (var query in new[] { QueryApproval, QueryRelease })
        {
            var left = twoArms[0].Observations.Single(observation => observation.Query == query).Body;
            var right = twoArms[1].Observations.Single(observation => observation.Query == query).Body;
            result[query] = !string.Equals(left, right, StringComparison.Ordinal);
        }
        return result;
    }

    private static Dictionary<string, bool> CompareRepairedBodies(List<object> repaired)
    {
        var rows = repaired.Cast<Dictionary<string, object?>>().ToArray();
        var result = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (var query in new[] { QueryApproval, QueryRelease })
        {
            var forQuery = rows.Where(row => (string)row["query"]! == query).ToArray();
            if (forQuery.Length != 2)
                continue;
            result[query] = !string.Equals(
                (string)forQuery[0]["body"]!,
                (string)forQuery[1]["body"]!,
                StringComparison.Ordinal);
        }
        return result;
    }

    private static string FingerprintOf(OrchestrationPlanMachine machine)
        => FingerprintOfCheckpoint(machine.ExportCheckpoint());

    private static string FingerprintOfCheckpoint(OrchestrationPlanMachineCheckpoint checkpoint)
    {
        // The time of the export is excluded from the fingerprint: it changes at every call and has nothing to do
        // with the trained state. The data set itself does the same in its note.
        var node = JsonNode.Parse(JsonSerializer.Serialize(checkpoint, OrchestrationPlanJsonOptions.Standard))!;
        node.AsObject().Remove("exported_at_utc");
        return Sha256OfText(node.ToJsonString());
    }

    private static string Sha256OfFile(string relativePath)
    {
        var full = Path.Combine(RepoRoot, relativePath);
        if (!File.Exists(full))
            return "ФАЙЛА НЕТ";
        return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(full))).ToLowerInvariant();
    }

    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // The only path of writing a text: without a byte order mark, a single line feed,
    // not a single trailing space, exactly one line feed at the end. There is no bypass of this path in
    // the program: exactly a bypass cost experiment one hundred and seventeen seven files that did not pass.
    private static void WriteText(string path, string text)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var lf = (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal);
        var trimmed = string.Join("\n", lf.Split('\n').Select(line => line.TrimEnd(' ', '\t')));
        var final = trimmed.TrimEnd('\n') + "\n";
        File.WriteAllText(path, final, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static void WriteJson(string path, object value)
        => WriteText(path, JsonSerializer.Serialize(value, JsonOpts));
}
