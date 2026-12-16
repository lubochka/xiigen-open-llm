// Experiment one hundred and fourteen: "A zero weight of a pair really excludes its contribution".
// The passport: cards/P114-zero-weight-pair.md, section P114-PRIMARY-01;
// subcase P114.2 "a lower threshold of one hundredth against a real zero";
// check profile D01; queue row one hundred and fourteen.
//
// THE QUESTION OF THE EXPERIMENT IN HUMAN TERMS. A training pair with the weight zero must not affect
// anything. We check whether this is really so or the pair still shifts
// the trained state by a side path: through the denominator of the averaging, through
// the lower threshold of the weight, through the accumulator of corrections or through the order of the traversal.
//
// A SUCCESS: the trained state after training on a set where an extra pair stands with
// the weight zero matches byte for byte the state after training on a set where
// this pair is absent altogether; and with the weight one it differs.
// A REFUSAL: the states "a pair with the weight zero" and "there is no pair" differ. This is a leak
// of the contribution, and this is a legitimate result of the experiment: it is recorded as it is.
//
// The measured logic is attached BY A REFERENCE to the product projects. In src/ there lies
// only a copy of THE SEQUENCE OF CALLS of the product step with an indication of the file
// and the lines of the source, a blind evaluator and a checker of receipts. The product code and
// the product tests are not changed by this experiment.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using Inference;
using LoRA;
using P11401Experiment;
using TensorCore.Core;
using TensorCore.Init;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

internal static class Program
{
    const string Root = "C:/Projects/llm_mvp_core";
    const string Host = Root + "/experiments-v2/RP01-MICRO/P11401";
    const string Result = Host + "/results/attempt-0001";
    const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";

    // The seed of the randomness of the reading. At the temperature zero the choice of the maximum does not depend
    // on the seed; this is checked by the reference of the meter at the first stage.
    const int Seed = 20261102;

    // The tolerances of the comparison of the arms from the passport: 1e-5 for the loss and the gradient,
    // 1e-4 for the parameters and the moments.
    const double ToleranceTight = 1e-5;
    const double ToleranceLoose = 1e-4;

    // The assigned budget from the passport.
    const int AssignedUpdates = 3;
    const int AssignedProcessedPairPresentations = 4;
    const int AssignedRawMaterial = 5;
    const int AssignedTrainForwardMax = 16;
    const int AssignedTrainBackwardMax = 8;
    const int AssignedGenerations = 24;
    const int AssignedScoringForward = 24;

    static readonly LoraConfig Lora = new() { Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
    static readonly string TopologyShaText = ZeroWeightStepCopy.ShaText("RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj");
    static readonly string LoraShaText = ZeroWeightStepCopy.ShaText("RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1");

    static readonly CallLedger Ledger = new();
    static readonly List<string> Warnings = [];
    static readonly List<string> Deviations = [];

    sealed record Row(string Id, string Kind, string Prompt, string Gold, int GoldTokenId);

    // The panel of the passport: two training rows (the retention) and two examination ones
    // (the generalization). The exam and the training rows are counted separately.
    static readonly Row[] Panel =
    [
        new("T1", "удержание", "C# result sign: 9-4 =", "+", 43),
        new("T2", "удержание", "C# result sign: 4-9 =", "-", 45),
        new("E1", "обобщение", "C# result sign: 8-3 =", "+", 43),
        new("E2", "обобщение", "C# result sign: 3-8 =", "-", 45),
    ];

    // The opaque keys for the blind evaluator: it sees neither the name of the arm, nor
    // the kind of the row, nor the expected outcome.
    static string OpaqueKey(string armId, string stage, string rowId)
        => ZeroWeightStepCopy.ShaText("P11401|" + armId + "|" + stage + "|" + rowId)[..16];

    static int Main(string[] args)
    {
        var started = DateTime.UtcNow;
        var watch = Stopwatch.StartNew();
        Directory.CreateDirectory(Result);
        Directory.CreateDirectory(Result + "/raw");
        Directory.CreateDirectory(Result + "/state");

        // An early protection from a repeated launch: the claim is created in the mode
        // "only if there is no file", before the assembly and before any training.
        try
        {
            using var claim = new FileStream(Result + "/entry.claim", FileMode.CreateNew, FileAccess.Write);
            var bytes = Encoding.UTF8.GetBytes(
                "P11401 attempt-0001\nstarted_utc=" + started.ToString("O", CultureInfo.InvariantCulture) +
                "\npid=" + Environment.ProcessId + "\nmachine=" + Environment.MachineName + "\n");
            claim.Write(bytes);
        }
        catch (IOException)
        {
            Console.Error.WriteLine("P11401_CLAIM_EXISTS: заявка на эту попытку уже создана; повторный запуск запрещён");
            return 3;
        }

        try
        {
            Run(started, watch);
            WriteRaw(Result + "/exit.json", Json(new
            {
                exit_code = 0,
                status = "COMPLETED",
                started_utc = started.ToString("O", CultureInfo.InvariantCulture),
                finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                elapsed_seconds = watch.Elapsed.TotalSeconds,
            }));
            return 0;
        }
        catch (Exception ex)
        {
            // A failure is kept as a failure: the text, the stage, the actual counters and
            // a nonzero exit code. A crash is not turned into a zero accuracy.
            WriteRaw(Result + "/exit.json", Json(new
            {
                exit_code = 1,
                status = "FAILED",
                error_type = ex.GetType().FullName,
                error_message = ex.Message,
                stack = ex.StackTrace,
                actual_counters = Counters(),
                started_utc = started.ToString("O", CultureInfo.InvariantCulture),
                finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                elapsed_seconds = watch.Elapsed.TotalSeconds,
            }));
            Console.Error.WriteLine("P11401_FAILED: " + ex.GetType().Name + ": " + ex.Message);
            return 1;
        }
    }

    // One restored arm: an independent policy, reference and updater.
    sealed record Arm(
        LlmModel Policy,
        LlmModel Reference,
        AdamW RawOptimizer,
        ZeroWeightStepCopy.AdamWLike Optimizer,
        TextGenerator Generator,
        ModelConfig Config,
        LlmModelRandomStateSnapshot RngSnapshot);

    static void Run(DateTime started, Stopwatch watch)
    {
        // ================================================================
        // STAGE 1. The inventory of the sources. The fingerprints are taken BEFORE the first call of
        // the model: the passport requires fixing the actual hashes of the source and
        // the edit of the arm before the first call of the model.
        // ================================================================
        var sourceIdentity = new
        {
            repository_head = ReadHead(),
            design_snapshot_in_card = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c",
            measured_original = new
            {
                file = "11.DPO/DpoTrainer.cs",
                method = "DpoTrainer.StepVectorCore",
                sha256 = ShaFile(Root + "/11.DPO/DpoTrainer.cs"),
                clamp_line_958 = "var totalWeight = Math.Max(1e-6f, batches.Sum(batch => Math.Max(0.01f, batch.Weight)));",
                clamp_line_963 = "var vectorWeight = Math.Max(0.01f, vectorBatch.Weight) / totalWeight;",
                optimizer_line_1047 = "ApplyOptimizer();",
            },
            experiment_files = new[]
            {
                new { path = "Program.cs", sha256 = ShaFile(Host + "/Program.cs") },
                new { path = "src/ZeroWeightStepCopy.cs", sha256 = ShaFile(Host + "/src/ZeroWeightStepCopy.cs") },
                new { path = "src/BlindEvaluator.cs", sha256 = ShaFile(Host + "/src/BlindEvaluator.cs") },
                new { path = "src/byte-identity-tokenizer.json", sha256 = ShaFile(Host + "/src/byte-identity-tokenizer.json") },
                new { path = "Experiment.csproj", sha256 = ShaFile(Host + "/Experiment.csproj") },
            },
            shared_start = new[]
            {
                new { path = "S0.weights.bin", sha256 = ShaFile(Bundle + "/S0.weights.bin") },
                new { path = "S0.optimizer.bin", sha256 = ShaFile(Bundle + "/S0.optimizer.bin") },
                new { path = "S0.rng.json", sha256 = ShaFile(Bundle + "/S0.rng.json") },
                new { path = "tokenizer.json", sha256 = ShaFile(Bundle + "/tokenizer.json") },
                new { path = "data.material.json", sha256 = ShaFile(Bundle + "/data.material.json") },
                new { path = "data.source.jsonl", sha256 = ShaFile(Bundle + "/data.source.jsonl") },
                new { path = "bundle.json", sha256 = ShaFile(Bundle + "/bundle.json") },
            },
            weights_sha_matches_card = ShaFile(Bundle + "/S0.weights.bin")
                == "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec",
            blind_evaluator_fingerprint = BlindEvaluator.FileFingerprint(Host + "/src/BlindEvaluator.cs"),
            single_factor = "политика веса пары перед усреднением: исходный нижний порог одной сотой против исключения ровно нулевого веса",
            ab_patch = "в копии шага добавлен отбор активных пар и знаменатель по активным: src/ZeroWeightStepCopy.cs::IsActive и ::Denominator; всё остальное дословно как в источнике",
        };
        Write("raw/source-identity.json", sourceIdentity);

        if (!sourceIdentity.weights_sha_matches_card)
            throw new InvalidOperationException("P11401_START_WEIGHTS_MISMATCH: отпечаток весов старта не совпал с паспортом");

        // ================================================================
        // STAGE 2. The calibration of the meter before the model. An unchecked meter
        // cannot be trusted: first it must pass the references.
        // ================================================================
        var tokenizer = BpeTokenizer.Load(Host + "/src/byte-identity-tokenizer.json");
        bool calibrationOk = true;
        void Check(bool ok) { if (!ok) calibrationOk = false; }

        var tokenizerChecks = new List<object>();
        using (var material = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/data.material.json")))
        {
            var materialRows = material.RootElement.GetProperty("rows");
            for (int i = 0; i < materialRows.GetArrayLength(); i++)
            {
                var row = materialRows[i];
                var expected = row.GetProperty("tokenIds").EnumerateArray().Select(x => x.GetInt32()).ToArray();
                var actual = tokenizer.Encode(row.GetProperty("prompt").GetString() + row.GetProperty("answer").GetString()).ToArray();
                bool ok = expected.SequenceEqual(actual);
                Check(ok);
                tokenizerChecks.Add(new
                {
                    id = row.GetProperty("id").GetString(),
                    expected_token_ids = expected,
                    actual_token_ids = actual,
                    answer_token_id_expected = row.GetProperty("answerTokenId").GetInt32(),
                    decoded_answer = tokenizer.Decode([row.GetProperty("answerTokenId").GetInt32()]),
                    calibration_pass = ok,
                });
            }
        }

        bool plusMinusOk = tokenizer.Decode([43]) == "+" && tokenizer.Decode([45]) == "-";
        Check(plusMinusOk);

        // The reference of the arithmetic of the weight policy: the numbers are known in advance and are computed
        // by hand and not taken from the code being checked.
        // The original policy on the weights [1, 0]: the denominator 1 + 0.01 = 1.01.
        var denomA = ZeroWeightStepCopy.Denominator([1f, 0f], WeightPolicy.OriginalClampFloor);
        // The exclusion of zero on the same weights: the denominator is exactly 1.
        var denomB = ZeroWeightStepCopy.Denominator([1f, 0f], WeightPolicy.ZeroExclusion);
        // Only P: the denominator is exactly 1.
        var denomC = ZeroWeightStepCopy.Denominator([1f], WeightPolicy.OriginalClampFloor);
        bool denomOk = Math.Abs(denomA - 1.01f) < 1e-7f && denomB == 1f && denomC == 1f;
        Check(denomOk);

        // The reference of the count of a log probability: two equal logits give ln(1/2).
        var logitsProbe = new Tensor([0f, 0f, 0f, 0f], new TensorShape(1, 2, 2));
        var idsProbe = new Tensor([0f, 1f], new TensorShape(1, 2));
        var maskProbe = new Tensor([1f, 1f], new TensorShape(1, 2));
        float sumProbe = ZeroWeightStepCopy.ComputeTargetLogProbs(logitsProbe, idsProbe, maskProbe, sumTargets: true);
        bool logProbOk = Math.Abs(sumProbe - (-0.6931472f)) < 1e-5f;
        Check(logProbOk);

        Write("raw/measurer-calibration.json", new
        {
            why = "измеритель проверяется эталонами до модели; непроверенному измерителю доверять нельзя",
            tokenizer_rows = tokenizerChecks,
            plus_is_43_and_minus_is_45 = plusMinusOk,
            denominator_reference = new
            {
                weights_one_and_zero_original_floor = denomA,
                expected_original_floor = 1.01f,
                weights_one_and_zero_zero_exclusion = denomB,
                expected_zero_exclusion = 1.0f,
                p_only_original_floor = denomC,
                calibration_pass = denomOk,
            },
            log_probability_reference = new
            {
                why = "два равных логита дают натуральный логарифм одной второй; сдвиг на единицу оставляет один вклад",
                expected = -0.6931472,
                actual = sumProbe,
                calibration_pass = logProbOk,
            },
            calibration_pass_overall = calibrationOk,
        });

        if (!calibrationOk)
            throw new InvalidOperationException("P11401_MEASURER_CALIBRATION_FAILED: измеритель не прошёл эталоны, доверять ему нельзя");

        // ================================================================
        // STAGE 3. The exact preference pairs by THE PRODUCT preparer.
        // 18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs is
        // an open path declared "for bounded experimental
        // runs". The framing is the prompt plus the answer, the masks of the answer are exact.
        //
        // P = T1 (the weight one). Q = T2 (the weight zero). Q is AN ADMITTED fit pair:
        // the weight does not replace the admission, and this is checked by the presence of the admission in the pair.
        // ================================================================
        var preferences = new[]
        {
            new LogicalDpoPreferenceExample(Panel[0].Prompt, "+", "-")
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            },
            new LogicalDpoPreferenceExample(Panel[1].Prompt, "-", "+")
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            },
        };

        var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer);
        if (!prepared.IsSuccess || prepared.Value is null)
            throw new InvalidOperationException("P11401_PAIR_PREPARATION_REFUSED: " + prepared.ErrorCode + " / " + prepared.ErrorMessage);

        var preparedPairs = prepared.Value;
        if (preparedPairs.Count != 2)
            throw new InvalidOperationException("P11401_PAIR_COUNT_UNEXPECTED: ожидались две подготовленные пары");

        // The assigned raw weights of the admitted material. This is the only
        // source of truth about the weights for the independent checker of receipts.
        float[] admittedRawWeights = [1f, 0f];
        string[] pairIds = ["P=T1", "Q=T2"];

        // The weights are reassigned on already prepared pairs: the pair itself, its
        // masks and its admission do not change by a single byte.
        var batchesPQ = new[]
        {
            new DpoVectorBatch(preparedPairs[0].Batch, preparedPairs[0].TeachingVector, admittedRawWeights[0]),
            new DpoVectorBatch(preparedPairs[1].Batch, preparedPairs[1].TeachingVector, admittedRawWeights[1]),
        };
        var batchesPOnly = new[] { batchesPQ[0] };
        var batchesEqualWeight = new[]
        {
            new DpoVectorBatch(preparedPairs[0].Batch, preparedPairs[0].TeachingVector, 1f),
            new DpoVectorBatch(preparedPairs[1].Batch, preparedPairs[1].TeachingVector, 1f),
        };

        Write("raw/material-and-admission.json", new
        {
            why = "допуск пары и её вес — разные вещи; пара с весом ноль остаётся допущенной годной парой",
            donor_file = "data.source.jsonl",
            donor_sha256 = ShaFile(Bundle + "/data.source.jsonl"),
            pairs = batchesPQ.Select((vb, i) => new
            {
                pair_id = pairIds[i],
                row_id = Panel[i].Id,
                prompt = Panel[i].Prompt,
                chosen = i == 0 ? "+" : "-",
                rejected = i == 0 ? "-" : "+",
                raw_weight = vb.Weight,
                material_version = vb.Batch.MaterialVersion,
                admission_present = vb.Batch.Admission is not null,
                teaching_vector_length = vb.TeachingVector.Length,
                vector_signal = ZeroWeightStepCopy.VectorSignal(vb.TeachingVector),
                prompt_length = vb.Batch.ExactMaterial?.PromptLength,
                chosen_length = vb.Batch.ExactMaterial?.ChosenLength,
                rejected_length = vb.Batch.ExactMaterial?.RejectedLength,
                sequence_length = vb.Batch.ExactMaterial?.SequenceLength,
                digest_sha256 = vb.Batch.ExactMaterial?.DigestSha256,
                tokenizer_sha256 = vb.Batch.ExactMaterial?.TokenizerSha256,
                chosen_ids = vb.Batch.ChosenIds.Data.Select(v => (int)v).ToArray(),
                rejected_ids = vb.Batch.RejectedIds.Data.Select(v => (int)v).ToArray(),
                chosen_response_mask = vb.Batch.ChosenResponseMask?.Data.ToArray(),
                rejected_response_mask = vb.Batch.RejectedResponseMask?.Data.ToArray(),
            }).ToArray(),
            raw_material_count = batchesPQ.Length + batchesPQ.Length + batchesPOnly.Length,
        });

        // ================================================================
        // STAGE 4. The comparison of the copy with the product evaluation. It is made on EQUAL
        // weights because the product evaluation `EvaluateMany` averages over
        // the number of pairs and not over the weights: only with equal weights the two meters
        // are comparable. This expense goes ABOVE the assigned budget and is listed
        // separately below.
        // ================================================================
        var calibrationArm = RestoreArm(tokenizer);
        var productTrainer = new DpoTrainer(calibrationArm.Policy, calibrationArm.Reference,
            Result + "/state/product-evaluation", DpoTrainer.DefaultLearningRate);

        DpoMetrics? productMetrics = null;
        try
        {
            productMetrics = productTrainer.EvaluateMany(batchesEqualWeight.Select(x => x.Batch).ToArray(), 0);
            Ledger.ExtraForward += batchesEqualWeight.Length * 4;
        }
        catch (Exception ex)
        {
            Warnings.Add("продуктовая оценка на равных весах отказала: " + ex.GetType().Name + ": " + ex.Message);
        }

        var copyEqualWeight = ZeroWeightStepCopy.StepVectorCopy("calibration", calibrationArm.Policy,
            calibrationArm.Reference, batchesEqualWeight, pairIds, calibrationArm.Optimizer,
            DpoTrainer.DefaultLearningRate, WeightPolicy.OriginalClampFloor, applyOptimizer: false, Ledger);
        Ledger.ExtraForward += batchesEqualWeight.Length * 4;
        Ledger.TrainForward -= batchesEqualWeight.Length * 4; // the comparison is not training

        bool copyMatchesProduct = productMetrics is not null
            && Math.Abs(productMetrics.Loss - copyEqualWeight.Loss) <= ToleranceTight
            && Math.Abs(productMetrics.RewardMargin - copyEqualWeight.RewardMargin) <= ToleranceTight
            && Math.Abs(productMetrics.ChosenReward - copyEqualWeight.ChosenReward) <= ToleranceTight
            && Math.Abs(productMetrics.RejectedReward - copyEqualWeight.RejectedReward) <= ToleranceTight;

        Write("raw/copy-versus-product-calibration.json", new
        {
            why = "копия последовательности вызовов обязана совпасть с продуктовой оценкой на одном состоянии; иначе вывод о продукте не переносится",
            scope = "равные веса единица/единица — единственный случай, где продуктовое усреднение по числу пар и весовое усреднение копии совпадают",
            budget_note = "этот расход идёт сверх назначенного бюджета и указан отдельно в budget-audit.json",
            product_loss = productMetrics?.Loss,
            copy_loss = copyEqualWeight.Loss,
            product_reward_margin = productMetrics?.RewardMargin,
            copy_reward_margin = copyEqualWeight.RewardMargin,
            product_chosen_reward = productMetrics?.ChosenReward,
            copy_chosen_reward = copyEqualWeight.ChosenReward,
            product_rejected_reward = productMetrics?.RejectedReward,
            copy_rejected_reward = copyEqualWeight.RejectedReward,
            product_accuracy = productMetrics?.Accuracy,
            copy_accuracy = copyEqualWeight.Accuracy,
            product_objective_version = productMetrics?.ObjectiveVersion,
            tolerance = ToleranceTight,
            copy_matches_product = copyMatchesProduct,
        });

        if (!copyMatchesProduct)
            Warnings.Add("копия шага не совпала с продуктовой оценкой на равных весах; вывод об исходном коде ослаблен");

        // ================================================================
        // STAGE 5. Three arms. Each is restored from one and the same S0
        // INDEPENDENTLY: its own weights, its own reference, its own moments of the updater, its own
        // state of the randomness.
        //
        //   A is the original code: both pairs, a lower threshold of one hundredth.
        //   B is the proposed repair: both pairs, a weight of exactly zero is excluded before
        //       the loss, the gradient and the averaging.
        //   C is the assigned control: only pair P, the original code without an edit.
        //
        // The order inside an arm: the measurement BEFORE, one update, the measurement AFTER.
        // ================================================================
        var armResults = new List<object>();
        var armStates = new Dictionary<string, ArmOutcome>(StringComparer.Ordinal);
        var blindCases = new List<BlindCase>();

        foreach (var spec in new[]
                 {
                     (Id: "A", Human: "исходный код: нижний порог одной сотой, обе пары",
                         Batches: batchesPQ, Policy: WeightPolicy.OriginalClampFloor, Ids: pairIds, Raw: admittedRawWeights),
                     (Id: "B", Human: "починка: вес ровно ноль исключается до расчёта, обе пары на входе",
                         Batches: batchesPQ, Policy: WeightPolicy.ZeroExclusion, Ids: pairIds, Raw: admittedRawWeights),
                     (Id: "C", Human: "контроль: настоящее обновление только парой P, исходный код",
                         Batches: batchesPOnly, Policy: WeightPolicy.OriginalClampFloor, Ids: new[] { pairIds[0] }, Raw: new[] { admittedRawWeights[0] }),
                 })
        {
            var outcome = RunArm(spec.Id, spec.Human, spec.Batches, spec.Ids, spec.Policy, tokenizer, blindCases);
            armStates[spec.Id] = outcome;
            armResults.Add(outcome.Record);
        }

        Write("raw/arms.json", new
        {
            why = "три плеча восстановлены независимо из одного старта; различается только политика веса и состав входа",
            tolerance_tight = ToleranceTight,
            tolerance_loose = ToleranceLoose,
            arms = armResults,
        });

        // ================================================================
        // STAGE 6. The fingerprints: what must match and what must differ.
        // ================================================================
        var a = armStates["A"];
        var b = armStates["B"];
        var c = armStates["C"];

        // What by the design must not change between the arms.
        var invariantEqual = new
        {
            start_trainable_weights = a.StartTrainableHash == b.StartTrainableHash && b.StartTrainableHash == c.StartTrainableHash,
            start_frozen_weights = a.StartFrozenHash == b.StartFrozenHash && b.StartFrozenHash == c.StartFrozenHash,
            start_moments = a.StartMomentsHash == b.StartMomentsHash && b.StartMomentsHash == c.StartMomentsHash,
            start_optimizer_step = a.StartStep == b.StartStep && b.StartStep == c.StartStep,
            reference_model = a.ReferenceHash == b.ReferenceHash && b.ReferenceHash == c.ReferenceHash,
            frozen_after_update = a.StartFrozenHash == a.EndFrozenHash && b.StartFrozenHash == b.EndFrozenHash && c.StartFrozenHash == c.EndFrozenHash,
            before_answers = a.BeforeAnswersHash == b.BeforeAnswersHash && b.BeforeAnswersHash == c.BeforeAnswersHash,
        };

        // The comparison of the repair with the control: exactly this is the oracle of the passport.
        var bVsC = Compare(b, c, "B", "C");
        // The comparison of the original code with the control: here it is visible whether there is a leak.
        var aVsC = Compare(a, c, "A", "C");

        // The weights predicted by hand so that there is something to compare the actual numbers with.
        var predicted = new
        {
            arm_a_pair_p = 1f / 1.01f,
            arm_a_pair_q = 0.01f / 1.01f,
            arm_b_pair_p = 1f,
            arm_c_pair_p = 1f,
            human = "в исходном коде пара с весом ноль получает примерно одну сотую относительного веса, " +
                    "а пара P теряет часть веса из-за разбавленного знаменателя: вместо единицы у неё примерно 0.990",
        };

        Write("raw/fingerprints-and-comparisons.json", new
        {
            why = "то, что по замыслу не меняется между плечами, обязано иметь одинаковый отпечаток; то, что измеряется, — разный",
            invariant_must_be_equal = invariantEqual,
            predicted_weights = predicted,
            fix_versus_control_b_vs_c = bVsC,
            original_versus_control_a_vs_c = aVsC,
            zero_weight_excludes_contribution_in_original_code = !aVsC.AnyDifference,
            zero_exclusion_matches_p_only = !bVsC.AnyDifference,
        });

        // ================================================================
        // STAGE 7. The blind evaluation and the threshold of degeneration.
        // ================================================================
        var blindSummary = BlindEvaluator.Evaluate(blindCases);
        var degeneracy = BlindEvaluator.DegeneracyThreshold(
            Panel.Select(r => new BlindCase(r.Id, r.Prompt, "", r.Gold)).ToArray());

        Write("raw/blind-evaluation.json", new
        {
            why = "оценщик не видит ни имени плеча, ни имени повреждения, ни ожидаемого исхода: в его входной записи таких полей физически нет",
            evaluator_file = "src/BlindEvaluator.cs",
            evaluator_fingerprint = BlindEvaluator.FileFingerprint(Host + "/src/BlindEvaluator.cs"),
            evaluator_input_fields = new[] { "OpaqueId", "Prompt", "Answer", "Gold" },
            degeneracy_threshold = new
            {
                constant_answer = degeneracy.BestConstant,
                rows_closed = degeneracy.Rows,
                rows_total = degeneracy.Total,
                share = degeneracy.Share,
                human = "постоянный ответчик, который всегда отвечает одним знаком, закрывает " +
                        degeneracy.Rows + " строк из " + degeneracy.Total +
                        "; любое заявление о точности сравнивается с этим порогом, а не с нулём",
            },
            total_cases = blindSummary.Total,
            correct_cases = blindSummary.Correct,
            accuracy_over_all_cases = blindSummary.Accuracy,
            verdicts = blindSummary.Verdicts,
        });

        // ================================================================
        // STAGE 8. The check of the receipts. An honest receipt of arm B must
        // pass; its CORRUPTED copy where pair Q is returned into the active
        // set with a weight of one hundredth with the mark of the exclusion of zero kept
        // must be REJECTED by the unchanged checker.
        // ================================================================
        var honestVerdict = ReceiptVerifier.Verify(b.Receipt, admittedRawWeights, (float)ToleranceTight);

        var damagedPairs = b.Receipt.Pairs.ToArray();
        damagedPairs[1] = damagedPairs[1] with
        {
            RawWeight = 0.01f,
            Active = true,
            ClampedWeight = 0.01f,
            NormalizedWeight = 0.01f / 1.01f,
        };
        var damagedReceipt = b.Receipt with
        {
            Pairs = damagedPairs,
            ActivePairCount = 2,
            Denominator = 1.01f,
            ArmId = "B-damaged-receipt-copy",
        };
        var damagedVerdict = ReceiptVerifier.Verify(damagedReceipt, admittedRawWeights, (float)ToleranceTight);

        var verifierOk = honestVerdict.Accepted && !damagedVerdict.Accepted;

        Write("raw/receipt-controls.json", new
        {
            why = "наличие строки в расписке не доказывает её вклад; проверяющий пересчитывает членство и знаменатель заново из весов допущенного материала",
            verifier_scope = "это контроль расписки, а не четвёртое обновление: ни одного вызова модели здесь нет",
            honest_receipt = new { verdict = honestVerdict, must_be_accepted = true },
            damaged_receipt = new
            {
                damage = "пара Q возвращена в активный набор с весом одна сотая, отметка исключения нуля сохранена",
                verdict = damagedVerdict,
                must_be_refused = true,
            },
            verifier_behaves_correctly = verifierOk,
        });

        // ================================================================
        // STAGE 9. The analytic checks of the weight policy. Not a single call
        // of the model: this is the arithmetic of the policy itself and not a fourth training.
        // ================================================================
        var policyControls = new[]
        {
            PolicyControls.Describe("малый положительный вес, исходный порог", [1f, 1e-6f], WeightPolicy.OriginalClampFloor,
                "одна миллионная поднимается нижним порогом до одной сотой, то есть становится неотличима от нуля: " +
                "в исходном коде любой вес ниже одной сотой весит одинаково"),
            PolicyControls.Describe("малый положительный вес, исключение нуля", [1f, 1e-6f], WeightPolicy.ZeroExclusion,
                "одна миллионная не равна нулю и остаётся активной, но нижний порог всё равно поднимает её до одной сотой: " +
                "исключение нуля не отменяет нижний порог для положительных весов"),
            PolicyControls.Describe("все веса ноль, исходный порог", [0f, 0f], WeightPolicy.OriginalClampFloor,
                "обе нулевые пары поднимаются до одной сотой и делят знаменатель ноль-две сотых: каждая получает половину веса, " +
                "то есть набор из одних нулей обучает так же сильно, как набор из равных единиц"),
            PolicyControls.Describe("все веса ноль, исключение нуля", [0f, 0f], WeightPolicy.ZeroExclusion,
                "активных пар не остаётся: по выбранному контракту это случай без обновления; отдельного прогона этого случая в паспорте нет"),
        };

        Write("raw/policy-controls.json", new
        {
            why = "крайние случаи политики веса разбираются аналитически; паспорт прямо запрещает делать из них четвёртое обновление",
            model_calls = 0,
            optimizer_calls = 0,
            controls = policyControls,
        });

        // ================================================================
        // STAGE 10. A negative expectation against the actual contract.
        // The passport directly forbids the expectation "the weight zero means the step zero and
        // unchanged weights". Here this expectation is checked by facts.
        // ================================================================
        var negativeExpectation = new
        {
            wrong_expectation = "вес пары ноль обязательно означает ноль вызовов обновителя, неизменные веса и бесплатную обработку",
            actual_contract = new
            {
                optimizer_called_in_arm_b = b.Receipt.OptimizerCalls,
                optimizer_step_after_arm_b = b.EndStep,
                optimizer_step_after_arm_c = c.EndStep,
                trainable_weights_changed_in_arm_b = b.StartTrainableHash != b.EndTrainableHash,
                frozen_weights_changed_in_arm_b = b.StartFrozenHash != b.EndFrozenHash,
                forward_calls_spent_on_excluded_pair = b.Receipt.Pairs[1].ForwardCalls,
                backward_calls_spent_on_excluded_pair = b.Receipt.Pairs[1].BackwardCalls,
            },
            human = "исключение нуля не означает «ничего не произошло»: обновитель всё равно вызывается один раз для пары P, " +
                    "шаг обновителя растёт, обучаемые веса меняются, а затухание веса в обновителе способно двигать параметры " +
                    "даже там, где градиента от данных нет. Исключается именно вклад пары Q, а не весь шаг.",
            excluded_pair_costs_nothing = b.Receipt.Pairs[1].ForwardCalls == 0 && b.Receipt.Pairs[1].BackwardCalls == 0,
        };
        Write("raw/negative-expectation.json", negativeExpectation);

        // ================================================================
        // STAGE 11. The budget: the assigned against the actual, the warm-ups separately.
        // ================================================================
        var budget = new
        {
            why = "бюджет считается по фактическим счётчикам вызовов, а не по плану",
            assigned = new
            {
                updates = AssignedUpdates,
                processed_pair_presentations = AssignedProcessedPairPresentations,
                raw_material_count = AssignedRawMaterial,
                train_forward_max = AssignedTrainForwardMax,
                train_backward_max = AssignedTrainBackwardMax,
                generations = AssignedGenerations,
                scoring_forward = AssignedScoringForward,
            },
            actual = Counters(),
            warmups = Ledger.Warmups,
            warmups_note = "разогревов не назначалось и не выполнялось",
            extra_forward_outside_assigned_budget = Ledger.ExtraForward,
            extra_forward_reason = "однократная сверка копии шага с продуктовой оценкой на равных весах (этап 4); в основной результат не включена",
            within_assigned_budget = Ledger.OptimizerCalls == AssignedUpdates
                && Ledger.TrainForward <= AssignedTrainForwardMax
                && Ledger.TrainBackward <= AssignedTrainBackwardMax
                && Ledger.ReadoutGeneration == AssignedGenerations
                && Ledger.ReadoutScoring == AssignedScoringForward,
            deadline_seconds_total = 1800,
            elapsed_seconds = watch.Elapsed.TotalSeconds,
            process_peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
            allocated_bytes_total = GC.GetTotalAllocatedBytes(precise: false),
        };
        Write("raw/budget-audit.json", budget);

        // ================================================================
        // STAGE 12. The final readings and the state.
        // ================================================================
        bool hypothesisZeroExclusionWorks = !bVsC.AnyDifference;
        bool leakInOriginalCode = aVsC.AnyDifference;

        var metrics = new
        {
            experiment = "P114",
            subcase = "P114.2",
            domain_profile = "D01",
            domain = "Язык программирования: знак результата целочисленной разности в C#",
            question = "действительно ли нулевой вес пары исключает её вклад",
            degeneracy_threshold_rows = degeneracy.Rows,
            degeneracy_threshold_total = degeneracy.Total,
            arms = armResults,
            fix_versus_control = bVsC,
            original_versus_control = aVsC,
            zero_exclusion_matches_p_only = hypothesisZeroExclusionWorks,
            original_code_leaks_zero_weight_contribution = leakInOriginalCode,
            blind_accuracy_over_all_cases = blindSummary.Accuracy,
            verifier_behaves_correctly = verifierOk,
            copy_matches_product = copyMatchesProduct,
            invariant_fingerprints_equal = invariantEqual,
            warnings = Warnings,
            deviations = Deviations,
        };
        Write("metrics.json", metrics);

        Write("status.json", new
        {
            execution_status = "COMPLETED",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            learning_unit = "LoRA-надстройки ранга 4 на проекциях q_proj и v_proj модели H64; обновитель AdamW продуктового проекта 04.TrainingLoop",
            updates_executed = Ledger.OptimizerCalls,
            hypothesis_status = leakInOriginalCode ? "NOT_SUPPORTED_IN_VALID_COMPARISON" : "SUPPORTED_FOR_NAMED_METRIC",
            hypothesis_human = leakInOriginalCode
                ? "в исходном коде нулевой вес НЕ исключает вклад пары: состояние после обучения с нулевой парой отличается от состояния без этой пары"
                : "в исходном коде нулевой вес исключает вклад пары",
            fix_validated = hypothesisZeroExclusionWorks,
            started_utc = started.ToString("O", CultureInfo.InvariantCulture),
            elapsed_seconds = watch.Elapsed.TotalSeconds,
        });

        Console.WriteLine("P11401 завершён. Утечка вклада нулевой пары в исходном коде: " + leakInOriginalCode
            + "; починка совпала с контролем: " + hypothesisZeroExclusionWorks
            + "; обновлений: " + Ledger.OptimizerCalls);
    }

    // The outcome of one arm.
    sealed record ArmOutcome(
        string Id,
        StepReceipt Receipt,
        string StartTrainableHash,
        string StartFrozenHash,
        string StartMomentsHash,
        int StartStep,
        string EndTrainableHash,
        string EndFrozenHash,
        string EndMomentsHash,
        int EndStep,
        string ReferenceHash,
        string BeforeAnswersHash,
        string AfterAnswersHash,
        float[] TrainableAfter,
        object Record);

    // The result of the comparison of two arms.
    sealed record ComparisonResult(
        string Left,
        string Right,
        double LossDifference,
        double RewardMarginDifference,
        double GradientMarginDifferenceOnPairP,
        double NormalizedWeightDifferenceOnPairP,
        bool TrainableWeightsByteEqual,
        bool MomentsByteEqual,
        bool OptimizerStepEqual,
        double WorstTrainableValueDifference,
        bool AnyDifference,
        string Human);

    static ComparisonResult Compare(ArmOutcome left, ArmOutcome right, string leftId, string rightId)
    {
        double lossDiff = Math.Abs((double)left.Receipt.Loss - right.Receipt.Loss);
        double marginDiff = Math.Abs((double)left.Receipt.RewardMargin - right.Receipt.RewardMargin);
        double gradDiff = Math.Abs((double)(left.Receipt.Pairs[0].GradientMargin ?? 0f) - (right.Receipt.Pairs[0].GradientMargin ?? 0f));
        double weightDiff = Math.Abs((double)left.Receipt.Pairs[0].NormalizedWeight - right.Receipt.Pairs[0].NormalizedWeight);
        bool weightsEqual = left.EndTrainableHash == right.EndTrainableHash;
        bool momentsEqual = left.EndMomentsHash == right.EndMomentsHash;
        bool stepEqual = left.EndStep == right.EndStep;
        double worstValue = ZeroWeightStepCopy.MaxAbsoluteDifference(left.TrainableAfter, right.TrainableAfter);

        bool anyDifference = !weightsEqual || !momentsEqual || !stepEqual
            || lossDiff > ToleranceTight || marginDiff > ToleranceTight
            || gradDiff > ToleranceTight || weightDiff > ToleranceTight
            || worstValue > ToleranceLoose;

        string human = anyDifference
            ? $"плечо {leftId} и плечо {rightId} различаются: обученное состояние не совпадает побайтово, " +
              $"наибольшее расхождение значения обучаемого веса {worstValue:G6}, расхождение потери {lossDiff:G6}"
            : $"плечо {leftId} и плечо {rightId} совпадают: обученное состояние побайтово одинаково, " +
              $"потеря, градиент, моменты и шаг обновителя совпадают в допуске";

        return new ComparisonResult(leftId, rightId, lossDiff, marginDiff, gradDiff, weightDiff,
            weightsEqual, momentsEqual, stepEqual, worstValue, anyDifference, human);
    }

    // The restoration of one independent arm from the common trained start.
    static Arm RestoreArm(BpeTokenizer tokenizer)
    {
        using var generation = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json"));
        var config = JsonSerializer.Deserialize<ModelConfig>(generation.RootElement.GetProperty("model").GetRawText())!;

        LlmModel policy, reference;
        using (Initializers.UseDeterministicSeed(62001UL)) policy = new LlmModel(config);
        LoraApplicator.ApplySeeded(policy, Lora, 62002UL, "rms-row-reduce-probe-v1");
        policy.LoadCheckpoint(Bundle + "/S0.weights.bin");

        using (Initializers.UseDeterministicSeed(62001UL)) reference = new LlmModel(config);
        LoraApplicator.ApplySeeded(reference, Lora, 62002UL, "rms-row-reduce-probe-v1");
        reference.LoadCheckpoint(Bundle + "/S0.weights.bin");
        // The reference is frozen for the whole run: it is not trained and does not change.
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;

        var rngSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))!;
        if (rngSnapshot.TopologySha256 != TopologyShaText || rngSnapshot.LoraConfigurationSha256 != LoraShaText)
        {
            var note = "опознание состояния случайности в старте не совпало с пересчитанным по описанию; восстановление выполнено по значениям самого файла";
            if (!Warnings.Contains(note)) Warnings.Add(note);
        }

        policy.RestoreRandomState(rngSnapshot, new(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256));
        reference.RestoreRandomState(rngSnapshot, new(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256));

        // The updater of the weights is THE PRODUCT class with the settings of the passport:
        // 0.9 / 0.95 / a weight decay of one hundredth / 1e-8
        // (11.DPO/DpoTrainer.cs, line 437, builds it the same way).
        var rawOptimizer = new AdamW(0.9f, 0.95f, DpoTrainer.DefaultWeightDecay, 1e-8f);
        var donor = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P11401_OPTIMIZER_DONOR_UNREADABLE");
        if (!rawOptimizer.TryImportPortableState(Bindings(policy), donor))
            throw new InvalidOperationException("P11401_OPTIMIZER_IMPORT_REFUSED: моменты обновителя не привязались к параметрам");

        return new Arm(policy, reference, rawOptimizer, new ZeroWeightStepCopy.AdamWLike(rawOptimizer),
            new TextGenerator(policy, tokenizer), config, rngSnapshot);
    }

    // One run of an arm: the measurement before, one update, the measurement after.
    static ArmOutcome RunArm(
        string armId,
        string human,
        IReadOnlyList<DpoVectorBatch> batches,
        IReadOnlyList<string> pairIds,
        WeightPolicy policy,
        BpeTokenizer tokenizer,
        List<BlindCase> blindCases)
    {
        var arm = RestoreArm(tokenizer);

        var startOptimizerState = arm.RawOptimizer.ExportPortableState(Bindings(arm.Policy));
        var startTrainableHash = ZeroWeightStepCopy.HashParameters(arm.Policy, trainable: true);
        var startFrozenHash = ZeroWeightStepCopy.HashParameters(arm.Policy, trainable: false);
        var startMomentsHash = HashMoments(startOptimizerState);
        var referenceHash = ZeroWeightStepCopy.HashParameters(arm.Reference, trainable: false)
                            + "|" + ZeroWeightStepCopy.HashParameters(arm.Reference, trainable: true);

        // The measurement BEFORE the update.
        var before = Readout(arm, tokenizer, armId, "before", blindCases);

        // One real training update. The weight policy is the only
        // factor; everything else is the same in all arms.
        var receipt = ZeroWeightStepCopy.StepVectorCopy(armId, arm.Policy, arm.Reference, batches, pairIds,
            arm.Optimizer, DpoTrainer.DefaultLearningRate, policy, applyOptimizer: true, Ledger);

        // The measurement AFTER the update.
        var after = Readout(arm, tokenizer, armId, "after", blindCases);

        var endOptimizerState = arm.RawOptimizer.ExportPortableState(Bindings(arm.Policy));
        var endTrainableHash = ZeroWeightStepCopy.HashParameters(arm.Policy, trainable: true);
        var endFrozenHash = ZeroWeightStepCopy.HashParameters(arm.Policy, trainable: false);
        var endMomentsHash = HashMoments(endOptimizerState);

        // A snapshot of the trained state of an arm for a byte-for-byte comparison.
        var weightsPath = Result + $"/state/arm-{armId}.weights.bin";
        arm.Policy.SaveCheckpoint(weightsPath);
        File.WriteAllBytes(Result + $"/state/arm-{armId}.optimizer.bin", endOptimizerState.ToBytes());

        var trainableAfter = arm.Policy.GetCheckpointParameterEntries()
            .Where(x => x.Parameter.Value.RequiresGrad)
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .SelectMany(x => x.Parameter.Value.Data)
            .ToArray();

        var beforeAnswersHash = ZeroWeightStepCopy.ShaText(string.Join("|", before.Select(r => r.Answer)));
        var afterAnswersHash = ZeroWeightStepCopy.ShaText(string.Join("|", after.Select(r => r.Answer)));

        var record = new
        {
            arm_id = armId,
            human_meaning = human,
            weight_policy = policy == WeightPolicy.ZeroExclusion ? "исключение ровно нулевого веса" : "исходный нижний порог одной сотой",
            input_pairs = pairIds,
            raw_weights = batches.Select(x => x.Weight).ToArray(),
            receipt,
            state = new
            {
                start_trainable_weights_sha256 = startTrainableHash,
                end_trainable_weights_sha256 = endTrainableHash,
                trainable_weights_changed = startTrainableHash != endTrainableHash,
                start_frozen_weights_sha256 = startFrozenHash,
                end_frozen_weights_sha256 = endFrozenHash,
                frozen_weights_changed = startFrozenHash != endFrozenHash,
                start_moments_sha256 = startMomentsHash,
                end_moments_sha256 = endMomentsHash,
                moments_changed = startMomentsHash != endMomentsHash,
                start_optimizer_step = startOptimizerState.Step,
                end_optimizer_step = endOptimizerState.Step,
                reference_model_sha256 = referenceHash,
                weights_file = $"state/arm-{armId}.weights.bin",
                weights_file_sha256 = ShaFile(weightsPath),
            },
            readout_before = before,
            readout_after = after,
            before_answers_sha256 = beforeAnswersHash,
            after_answers_sha256 = afterAnswersHash,
            answers_changed_by_update = beforeAnswersHash != afterAnswersHash,
            exact_correct_before = before.Count(r => r.Exact),
            exact_correct_after = after.Count(r => r.Exact),
        };

        return new ArmOutcome(armId, receipt, startTrainableHash, startFrozenHash, startMomentsHash,
            startOptimizerState.Step, endTrainableHash, endFrozenHash, endMomentsHash, endOptimizerState.Step,
            referenceHash, beforeAnswersHash, afterAnswersHash, trainableAfter, record);
    }

    // One record of reading an answer.
    sealed record ReadoutRow(
        string RowId,
        string Kind,
        string Prompt,
        string Gold,
        string Answer,
        int GeneratedTokens,
        string StopReason,
        bool Exact,
        bool SubstringCheckerWouldSay,
        int GreedyTokenId,
        string GreedyText,
        bool GreedyMatchesGenerator,
        float LogitPlus,
        float LogitMinus,
        float LogitGap,
        double LogProbabilityPlus,
        double LogProbabilityMinus);

    // The reading of the own answer by THE PRODUCT generator. The state
    // of the randomness is taken before the reading and restored after it: the reading has no
    // right to change the further trajectory of the training.
    static List<ReadoutRow> Readout(Arm arm, BpeTokenizer tokenizer, string armId, string stage, List<BlindCase> blindCases)
    {
        var optimizerState = arm.RawOptimizer.ExportPortableState(Bindings(arm.Policy));
        var rngBefore = arm.Policy.CaptureRandomState(arm.RngSnapshot.TopologySha256,
            arm.RngSnapshot.LoraConfigurationSha256, optimizerState.Step);

        var rows = new List<ReadoutRow>();
        foreach (var row in Panel)
        {
            var receipt = arm.Generator.GenerateDetailed(row.Prompt, maxNewTokens: 1, temperature: 0f, topK: 0, topP: 1f,
                seed: Seed, verifiedEosToken: null, CancellationToken.None);
            Ledger.ReadoutGeneration++;

            // An evaluating forward pass on the same prompt: the log
            // probabilities of the characters next to the answer; the reference does not go into the generation.
            var ids = tokenizer.Encode(row.Prompt);
            var promptTensor = new float[ids.Count];
            for (int i = 0; i < ids.Count; i++) promptTensor[i] = ids[i];
            using var cache = new KvCache(arm.Config.NumLayers);
            var logits = arm.Policy.ForwardWithCache(new Tensor(promptTensor, new TensorShape(1, promptTensor.Length)),
                cache, CancellationToken.None);
            Ledger.ReadoutScoring++;
            var last = ZeroWeightStepCopy.LastLogits(logits);
            int greedy = TensorOps.Argmax(new Tensor(last, new TensorShape(last.Length)));

            rows.Add(new ReadoutRow(row.Id, row.Kind, row.Prompt, row.Gold, receipt.Text,
                receipt.GeneratedTokenCount, receipt.StopReason?.ToString() ?? "null",
                ZeroWeightStepCopy.ExactAnswer(receipt.Text, row.Gold),
                ZeroWeightStepCopy.SubstringAnswer(receipt.Text, row.Gold),
                greedy, tokenizer.Decode([greedy]), tokenizer.Decode([greedy]) == receipt.Text,
                last[43], last[45], last[43] - last[45],
                ZeroWeightStepCopy.LogProbability(last, 43), ZeroWeightStepCopy.LogProbability(last, 45)));

            // Only an opaque key, the prompt, the actual answer and the reference go
            // to the blind evaluator. It does not see the name of the arm and of the stage.
            blindCases.Add(new BlindCase(OpaqueKey(armId, stage, row.Id), row.Prompt, receipt.Text, row.Gold));
        }

        arm.Policy.RestoreRandomState(rngBefore, new(arm.RngSnapshot.TopologySha256, arm.RngSnapshot.LoraConfigurationSha256));
        return rows;
    }

    static object Counters() => new
    {
        updates = Ledger.OptimizerCalls,
        optimizer_calls = Ledger.OptimizerCalls,
        train_forward = Ledger.TrainForward,
        train_backward = Ledger.TrainBackward,
        readout_generation = Ledger.ReadoutGeneration,
        readout_scoring_forward = Ledger.ReadoutScoring,
        extra_forward_outside_budget = Ledger.ExtraForward,
        warmups = Ledger.Warmups,
    };

    static IReadOnlyList<AdamWParameterBinding> Bindings(LlmModel model) => model.GetCheckpointParameterEntries()
        .Where(x => x.Parameter.Value.RequiresGrad)
        .Select(x => new AdamWParameterBinding(x.Key, x.Parameter))
        .ToArray();

    static string HashMoments(AdamWPortableState state)
    {
        var builder = new StringBuilder();
        builder.Append(state.Step).Append('|');
        foreach (var entry in state.Entries.OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            builder.Append(entry.Key).Append(':');
            foreach (var value in entry.FirstMoment) builder.Append(value.ToString("R", CultureInfo.InvariantCulture)).Append(',');
            builder.Append('/');
            foreach (var value in entry.SecondMoment) builder.Append(value.ToString("R", CultureInfo.InvariantCulture)).Append(',');
            builder.Append('|');
        }
        return ZeroWeightStepCopy.ShaText(builder.ToString());
    }

    static string ShaFile(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    static string ReadHead()
    {
        try
        {
            var head = File.ReadAllText(Root + "/.git/HEAD").Trim();
            if (head.StartsWith("ref:", StringComparison.Ordinal))
                return File.ReadAllText(Root + "/.git/" + head[5..].Trim()).Trim();
            return head;
        }
        catch (Exception ex)
        {
            return "не прочитано: " + ex.GetType().Name;
        }
    }

    static string Json(object payload) => JsonSerializer.Serialize(payload, new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });

    static void Write(string relativePath, object payload) => WriteRaw(Result + "/" + relativePath, Json(payload));

    // All raw files are written in an encoding without a byte order mark and with
    // a line feed without a carriage return.
    static void WriteRaw(string path, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json.ReplaceLineEndings("\n") + "\n", new UTF8Encoding(false));
    }
}
