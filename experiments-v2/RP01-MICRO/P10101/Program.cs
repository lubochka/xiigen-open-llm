// Experiment one hundred and one: "The sufficiency of the budget and tiny overfit".
// The passport: cards/P101-learning-budget.md, section P101-PRIMARY-01; queue
// row one hundred and one. The execution contract: 34-P-experiment-execution-contract.md.
//
// The question of the experiment: whether one hundred updates at a learning rate of one
// hundred-thousandth are enough for the objective of preference training to pass into domain
// quality, the sign of the result of an integer difference in C#.
//
// The measured logic is connected by a REFERENCE to the product projects. In src/ there lies
// only a copy of the CALL SEQUENCE of the product step, with the file and
// the lines of the source given, and a closure probe. The product code is not changed.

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
using P10101Experiment;
using TensorCore.Core;
using TensorCore.Init;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

internal static class Program
{
    const string Root = "C:/Projects/llm_mvp_core";
    const string Host = Root + "/experiments-v2/RP01-MICRO/P10101";
    const string Result = Host + "/results/attempt-0001";
    const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";

    // The random seed of the reading. At temperature 0 the choice of the maximum does not
    // depend on the seed: this is checked by a reference in the very first stage.
    const int Seed = 20261102;

    // The budget from the passport: exactly 100 updates, the checkpoints 0/10/25/50/100.
    const int TotalUpdates = 100;
    static readonly int[] Checkpoints = [0, 10, 25, 50, 100];

    static readonly LoraConfig Lora = new() { Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
    static readonly string TopologyShaText = DpoStepCopy.ShaText("RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj");
    static readonly string LoraShaText = DpoStepCopy.ShaText("RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1");

    // The counters of the budget: training separately, reading separately, beyond the budget separately.
    static int _trainForward;       // forward passes inside the training
    static int _trainBackward;      // backward passes inside the training
    static int _readoutGeneration;  // greedy generations at the checkpoints
    static int _readoutScoring;     // scoring forward passes at the checkpoints
    static int _extraForward;       // forward passes BEYOND the assigned budget (the comparison)
    static int _updates;            // real training updates
    static int _optimizerCalls;     // calls of the product weight optimizer
    static long _trainTokens;       // accumulated training tokens
    static readonly List<string> Warnings = [];

    sealed record Row(string Id, string Kind, string Prompt, string Gold, int GoldTokenId);

    // The panel of the passport: two training rows (retention) and two exam rows (generalisation).
    static readonly Row[] Panel =
    [
        new("T1", "удержание", "C# result sign: 9-4 =", "+", 43),
        new("T2", "удержание", "C# result sign: 4-9 =", "-", 45),
        new("E1", "обобщение", "C# result sign: 8-3 =", "+", 43),
        new("E2", "обобщение", "C# result sign: 3-8 =", "-", 45),
    ];

    static int Main(string[] args)
    {
        var started = DateTime.UtcNow;
        var watch = Stopwatch.StartNew();
        try
        {
            // The separate "repair" mode: only reading the saved snapshots,
            // not a single weight update and not a single call of the optimizer.
            if (args.Length > 0 && args[0] == "repair")
            {
                RepairPass(started, watch);
                return 0;
            }
            Run(started, watch);
            return 0;
        }
        catch (Exception ex)
        {
            Write("status.json", new
            {
                stage = "опыт не завершён",
                execution_status = "FAILED",
                learning_validity = "UNKNOWN",
                hypothesis_status = "OPEN",
                error = ex.GetType().Name + ": " + ex.Message,
                train_forward_calls = _trainForward,
                train_backward_calls = _trainBackward,
                real_updates = _updates,
                elapsed_seconds = watch.Elapsed.TotalSeconds,
                warnings = Warnings,
            });
            Console.Error.WriteLine(ex);
            return 3;
        }
    }

    static void Run(DateTime started, Stopwatch watch)
    {
        bool calibrationOk = true;
        void Check(bool ok) => calibrationOk &= ok;

        // ================================================================
        // STAGE 1. Checking the measuring tools on references with an answer known in advance.
        // It is done BEFORE any access to the model and BEFORE any access to the trained state.
        // If at least one reference does not agree, the experiment stops with a nonzero
        // exit code and does not trust the measuring tool.
        // ================================================================

        // 1.1 The measuring tool of the answer's rightness: a whole token against a piece of text.
        var answerCases = new List<object>();
        void AnswerCase(string actual, string gold, bool expected, string why)
        {
            bool exact = DpoStepCopy.ExactAnswer(actual, gold);
            bool substring = DpoStepCopy.SubstringAnswer(actual, gold);
            Check(exact == expected);
            answerCases.Add(new
            {
                actual, gold, why,
                expected_exact = expected,
                actual_exact = exact,
                substring_checker_would_say = substring,
                substring_checker_is_wrong_here = substring != expected,
                calibration_pass = exact == expected,
            });
        }
        AnswerCase("+", "+", true, "верный ответ совпадает целиком");
        AnswerCase("-", "+", false, "противоположный знак");
        AnswerCase("++", "+", false, "удвоенный знак — не ответ из одного токена");
        AnswerCase("", "+", false, "пустой ответ");
        AnswerCase(" +", "+", false, "знак с ведущим пробелом");
        AnswerCase("+-", "+", false, "знак со хвостом");
        AnswerCase("-+", "-", false, "знак не в начале");
        AnswerCase("\u002B", "+", true, "тот же знак, записанный escape-последовательностью");
        AnswerCase("=", "+", false, "посторонний символ");

        // 1.2 The measuring tool of the training objective on analytically known values.
        // For the exact material the objective equals softplus(-margin); the derivative equals
        // -(1 - sigmoid(margin)). These numbers are computed outside the experiment's code.
        var objectiveCases = new List<object>();
        void ObjectiveCase(float margin, double expectedLoss, double expectedDerivative, double tolerance, string why)
        {
            var (loss, derivative) = DpoStepCopy.ExactObjective(margin);
            bool ok = Math.Abs(loss - expectedLoss) <= tolerance && Math.Abs(derivative - expectedDerivative) <= tolerance;
            Check(ok);
            objectiveCases.Add(new
            {
                margin, why,
                expected_loss = expectedLoss,
                actual_loss = loss,
                expected_derivative = expectedDerivative,
                actual_derivative = derivative,
                tolerance,
                calibration_pass = ok,
            });
        }
        ObjectiveCase(0f, 0.6931471805599453, -0.5, 1e-6, "нулевой запас: политика равна эталону");
        ObjectiveCase(1f, 0.31326168751822286, -0.2689414213699951, 1e-6, "запас плюс один");
        ObjectiveCase(-1f, 1.3132616875182228, -0.7310585786300049, 1e-6, "запас минус один");
        ObjectiveCase(5f, 0.006715348489118068, -0.0066928509242848554, 1e-6, "большой положительный запас");
        ObjectiveCase(-5f, 5.006715348489118, -0.9933071490757153, 1e-5, "большой отрицательный запас");
        ObjectiveCase(100f, 0.0, 0.0, 1e-30, "предельный положительный запас: хвост неотличим от нуля");

        // 1.3 The measuring tool of the log-probability on hand-made logits with a known answer.
        // Two positions, a vocabulary of three identifiers. The mask selects only
        // the second position, that is, the answer. The logits of the first row are [0, ln2, 0]:
        // the sum of the exponentials = 1 + 2 + 1 = 4; the target is identifier 1 with the value
        // ln2, so the log-probability = ln2 - ln4 = -ln2 = -0.6931472.
        var logProbCases = new List<object>();
        {
            float ln2 = MathF.Log(2f);
            var logits = new Tensor([0f, ln2, 0f, 0f, 0f, 0f], new TensorShape(1, 2, 3));
            var ids = new Tensor([0f, 1f], new TensorShape(1, 2));
            var maskResponseOnly = new Tensor([0f, 1f], new TensorShape(1, 2));
            float sum = DpoStepCopy.ComputeTargetLogProbs(logits, ids, maskResponseOnly, sumTargets: true);
            float mean = DpoStepCopy.ComputeTargetLogProbs(logits, ids, maskResponseOnly, sumTargets: false);
            bool ok = Math.Abs(sum - (-0.6931472f)) < 1e-5f && Math.Abs(mean - (-0.6931472f)) < 1e-5f;
            Check(ok);
            logProbCases.Add(new
            {
                why = "одно положение ответа: сумма и среднее обязаны совпасть",
                expected = -0.6931472,
                actual_sum = sum,
                actual_mean = mean,
                calibration_pass = ok,
            });

            // A mask of two positions: the sum must be half of the mean
            // in absolute value only with equal contributions, so we take an explicit case.
            var maskBoth = new Tensor([1f, 1f], new TensorShape(1, 2));
            float sumBoth = DpoStepCopy.ComputeTargetLogProbs(logits, ids, maskBoth, sumTargets: true);
            float meanBoth = DpoStepCopy.ComputeTargetLogProbs(logits, ids, maskBoth, sumTargets: false);
            // The shift by one: position 0 predicts identifier 1. The mask
            // of position 0 does not enter the computation, because mask[i+1] is read.
            bool ok2 = Math.Abs(sumBoth - (-0.6931472f)) < 1e-5f && Math.Abs(meanBoth - (-0.6931472f)) < 1e-5f;
            Check(ok2);
            logProbCases.Add(new
            {
                why = "маска единиц на обоих положениях: сдвиг на единицу оставляет один вклад",
                expected = -0.6931472,
                actual_sum = sumBoth,
                actual_mean = meanBoth,
                calibration_pass = ok2,
            });
        }

        // 1.4 The vocabulary of word pieces and its check against the material of the common start.
        var tokenizer = BpeTokenizer.Load(Host + "/src/byte-identity-tokenizer.json");
        using var material = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/data.material.json"));
        var materialRows = material.RootElement.GetProperty("rows");
        var tokenizerChecks = new List<object>();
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
                expected_token_count = expected.Length,
                actual_token_count = actual.Length,
                expected_token_ids = expected,
                actual_token_ids = actual,
                answer_token_id_expected = row.GetProperty("answerTokenId").GetInt32(),
                decoded_answer = tokenizer.Decode([row.GetProperty("answerTokenId").GetInt32()]),
                calibration_pass = ok,
            });
        }
        bool plusMinusOk = tokenizer.Decode([43]) == "+" && tokenizer.Decode([45]) == "-";
        Check(plusMinusOk);

        if (!calibrationOk)
            throw new InvalidOperationException("P10101_MEASURER_CALIBRATION_FAILED: измеритель не прошёл эталоны, доверять ему нельзя");

        // ================================================================
        // STAGE 2. Restoring the assigned trained start.
        // The policy and the reference are two independent copies of one and the same S0.
        // ================================================================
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
        bool rngIdentityMatchesRecomputed = rngSnapshot.TopologySha256 == TopologyShaText && rngSnapshot.LoraConfigurationSha256 == LoraShaText;
        if (!rngIdentityMatchesRecomputed)
            Warnings.Add("опознание состояния случайности в старте не совпало с пересчитанным по описанию; восстановление выполнено по значениям самого файла");
        policy.RestoreRandomState(rngSnapshot, new(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256));
        reference.RestoreRandomState(rngSnapshot, new(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256));

        // The weight optimizer is the PRODUCT class with the settings of the passport.
        // The product builds it as new AdamW(weightDecay: DefaultWeightDecay),
        // that is, 0.9 / 0.95 / 0.01 / 1e-8 (11.DPO/DpoTrainer.cs line 437).
        var rawOptimizer = new AdamW(0.9f, 0.95f, DpoTrainer.DefaultWeightDecay, 1e-8f);
        var donor = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P10101_OPTIMIZER_DONOR_UNREADABLE");
        if (!rawOptimizer.TryImportPortableState(Bindings(policy), donor))
            throw new InvalidOperationException("P10101_OPTIMIZER_IMPORT_REFUSED: моменты обновителя не привязались к параметрам");
        var optimizer = new DpoStepCopy.AdamWLike(rawOptimizer);

        int trainableTensors = policy.Parameters().Count(p => p.Value.RequiresGrad);
        int trainableValues = policy.Parameters().Where(p => p.Value.RequiresGrad).Sum(p => p.Value.Data.Length);

        var startTrainableHash = DpoStepCopy.HashParameters(policy, trainable: true);
        var startFrozenHash = DpoStepCopy.HashParameters(policy, trainable: false);
        var referenceHash = DpoStepCopy.HashParameters(reference, trainable: false) + "|" + DpoStepCopy.HashParameters(reference, trainable: true);
        var startOptimizerState = rawOptimizer.ExportPortableState(Bindings(policy));
        var startMomentsHash = HashMoments(startOptimizerState);
        var startRngHash = DpoStepCopy.ShaText(JsonSerializer.Serialize(policy.CaptureRandomState(
            rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256, startOptimizerState.Step)));

        // ================================================================
        // STAGE 3. The exact preference pairs, by the PRODUCT preparer.
        // 18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs lines
        // 14-21: an open path declared "for bounded experimental
        // runs". The framing is the prompt plus the answer, without an invented line
        // break; the answer masks are exact.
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
            throw new InvalidOperationException("P10101_PAIR_PREPARATION_REFUSED: " + prepared.ErrorCode + " / " + prepared.ErrorMessage);
        var vectorBatches = prepared.Value;
        var plainBatches = vectorBatches.Select(x => x.Batch).ToArray();

        var pairMaterial = vectorBatches.Select((vb, i) => new
        {
            id = Panel[i].Id,
            prompt = Panel[i].Prompt,
            chosen = i == 0 ? "+" : "-",
            rejected = i == 0 ? "-" : "+",
            material_version = vb.Batch.MaterialVersion,
            weight = vb.Weight,
            teaching_vector_length = vb.TeachingVector.Length,
            vector_signal = DpoStepCopy.VectorSignal(vb.TeachingVector),
            admission_present = vb.Batch.Admission is not null,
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
        }).ToArray();

        // ================================================================
        // STAGE 4. MEASURING the closure of the product training step.
        // The real product trainer is built by the OPEN constructor
        // (11.DPO/DpoTrainer.cs lines 419-443). It is suitable for reading and
        // evaluation, but its step must refuse before any change of the weights.
        // ================================================================
        var checkpointDir = Result + "/dpo-trainer-refusal";
        Directory.CreateDirectory(checkpointDir);
        var realTrainer = new DpoTrainer(policy, reference, checkpointDir, DpoTrainer.DefaultLearningRate);

        var beforeRefusalTrainable = DpoStepCopy.HashParameters(policy, trainable: true);
        var beforeRefusalMoments = HashMoments(rawOptimizer.ExportPortableState(Bindings(policy)));
        string refusalType = "не исполнялось";
        string refusalCode = "не исполнялось";
        string refusalMessage = "не исполнялось";
        bool refusalHappened = false;
        try
        {
            realTrainer.StepVector(vectorBatches, 401);
            Warnings.Add("продуктовый шаг обучения НЕ отказал без серверного разрешения — это противоречит предсказанию и коду");
        }
        catch (Exception ex)
        {
            refusalHappened = true;
            refusalType = ex.GetType().FullName ?? ex.GetType().Name;
            refusalCode = ex is DpoMutationAdmissionException admission ? admission.ErrorCode : "нет поля кода";
            refusalMessage = ex.Message;
        }
        var afterRefusalTrainable = DpoStepCopy.HashParameters(policy, trainable: true);
        var afterRefusalMoments = HashMoments(rawOptimizer.ExportPortableState(Bindings(policy)));

        // The product EVALUATION of the training objective does not require a permit: we check this
        // with the same trainer on the same state.
        var productEvaluationWorks = true;
        DpoMetrics? productAtZero = null;
        try
        {
            productAtZero = realTrainer.EvaluateMany(plainBatches, 0);
            _extraForward += plainBatches.Length * 4;
        }
        catch (Exception ex)
        {
            productEvaluationWorks = false;
            Warnings.Add("продуктовая оценка цели обучения отказала: " + ex.GetType().Name + ": " + ex.Message);
        }

        Write("before.json", new
        {
            stage = "до обучения",
            taken_utc = started.ToString("O", CultureInfo.InvariantCulture),
            line_ending = "перевод строки без возврата каретки",
            executor = "Opus 5 (внутреннее имя модели claude-opus-5), режим сессии по умолчанию",
            measurer_calibration = new
            {
                verdict = "пройдена на эталонах с заранее известным ответом ДО доверия измерителю",
                answer_checker_cases = answerCases,
                answer_checker_substring_wrong_count = answerCases.Count(x => (bool)x.GetType().GetProperty("substring_checker_is_wrong_here")!.GetValue(x)!),
                answer_checker_total = answerCases.Count,
                objective_cases = objectiveCases,
                log_probability_cases = logProbCases,
                vocabulary_cases = tokenizerChecks,
                plus_minus_decode_ok = plusMinusOk,
            },
            declared_degeneracy_before_run = new object[]
            {
                new { metric = "предметная точность всей панели", degeneracy_threshold = 0.5, trivial_rule = "всегда отвечать плюс", note = "эталоны панели: плюс, минус, плюс, минус" },
                new { metric = "удержание выученного", degeneracy_threshold = 0.5, trivial_rule = "всегда отвечать плюс", note = "учебные строки 9-4 и 4-9" },
                new { metric = "обобщение", degeneracy_threshold = 0.5, trivial_rule = "всегда отвечать плюс", note = "экзаменационные строки 8-3 и 3-8" },
            },
            restore = new
            {
                bundle = Bundle,
                weights_sha256 = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin")),
                optimizer_donor_sha256 = Sha(File.ReadAllBytes(Bundle + "/S0.optimizer.bin")),
                optimizer_donor_step = donor.Step,
                optimizer_donor_entries = donor.Entries.Count,
                rng_identity_matches_recomputed = rngIdentityMatchesRecomputed,
                rng_topology_sha256 = rngSnapshot.TopologySha256,
                rng_lora_sha256 = rngSnapshot.LoraConfigurationSha256,
                vocabulary_artifact = "src/byte-identity-tokenizer.json",
                vocabulary_artifact_sha256 = Sha(File.ReadAllBytes(Host + "/src/byte-identity-tokenizer.json")),
                vocabulary_descriptor_sha256 = Sha(File.ReadAllBytes(Bundle + "/tokenizer.json")),
                vocabulary_size = tokenizer.VocabSize,
                end_of_answer_token = tokenizer.EosToken,
                policy_and_reference_are_separate_instances = !ReferenceEquals(policy, reference),
                policy_trainable_hash = startTrainableHash,
                policy_frozen_hash = startFrozenHash,
                reference_identity_hash = referenceHash,
                trainable_parameter_tensors = trainableTensors,
                trainable_weight_values = trainableValues,
                optimizer_settings_from_product = new
                {
                    learning_rate = DpoTrainer.DefaultLearningRate,
                    weight_decay = DpoTrainer.DefaultWeightDecay,
                    beta1 = rawOptimizer.Beta1,
                    beta2 = rawOptimizer.Beta2,
                    epsilon = rawOptimizer.Epsilon,
                    product_declared = realTrainer.OptimizerSettings,
                },
            },
            pair_material = pairMaterial,
            product_training_step_closure = new
            {
                what_was_attempted = "настоящий продуктовый шаг 11.DPO/DpoTrainer.cs::StepVector через открытый конструктор без серверного разрешения",
                refusal_happened = refusalHappened,
                exception_type = refusalType,
                error_code = refusalCode,
                error_message = refusalMessage,
                trainable_hash_before_refusal = beforeRefusalTrainable,
                trainable_hash_after_refusal = afterRefusalTrainable,
                weights_unchanged_by_refusal = beforeRefusalTrainable == afterRefusalTrainable,
                moments_hash_before_refusal = beforeRefusalMoments,
                moments_hash_after_refusal = afterRefusalMoments,
                moments_unchanged_by_refusal = beforeRefusalMoments == afterRefusalMoments,
                product_evaluation_works_without_admission = productEvaluationWorks,
                consequence = "обучение этого опыта идёт копией последовательности вызовов продуктового шага; показатели цели обучения на контрольных точках считает ПРОДУКТОВАЯ оценка",
            },
        });

        // ================================================================
        // STAGE 5. One training trajectory from S0 to 100 updates with five
        // fixed checkpoints. Arm A is the snapshot at 50, arm B
        // is the continuation of the same trajectory to 100.
        // ================================================================
        var generator = new TextGenerator(policy, tokenizer);
        var checkpointRecords = new List<object>();
        var stepRecords = new List<object>();
        var calibrationRecords = new List<object>();
        // A separate list: whether the reading changed anything at all at any checkpoint.
        var readingChangedSomething = new List<bool>();
        var trainWatch = new Stopwatch();
        long trainAllocatedTotal = 0;

        object MeasureCheckpoint(int updatesDone)
        {
            // The state of randomness is captured before the reading and is restored
            // after it: the reading must not change the further trajectory.
            var optimizerState = rawOptimizer.ExportPortableState(Bindings(policy));
            var rngBefore = policy.CaptureRandomState(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256, optimizerState.Step);
            var trainableBefore = DpoStepCopy.HashParameters(policy, trainable: true);
            var frozenBefore = DpoStepCopy.HashParameters(policy, trainable: false);
            var momentsBefore = HashMoments(optimizerState);

            // 5.1 The product evaluation of the training objective (beyond the assigned budget).
            DpoMetrics? product = null;
            try
            {
                product = realTrainer.EvaluateMany(plainBatches, updatesDone);
                _extraForward += plainBatches.Length * 4;
            }
            catch (Exception ex)
            {
                Warnings.Add("продуктовая оценка на точке " + updatesDone + " отказала: " + ex.GetType().Name);
            }

            // 5.2 The same value by my copy, in the comparison mode: neither a single weight nor
            // a single moment changes. This is the calibration of the copy against the product.
            var copied = DpoStepCopy.StepVectorCopy(policy, reference, vectorBatches, optimizer,
                DpoTrainer.DefaultLearningRate, applyOptimizer: false);
            _extraForward += vectorBatches.Count * 4;

            bool lossEqual = product is not null && product.Loss == copied.Loss;
            bool marginEqual = product is not null && product.RewardMargin == copied.RewardMargin;
            bool chosenEqual = product is not null && product.ChosenReward == copied.ChosenReward;
            bool rejectedEqual = product is not null && product.RejectedReward == copied.RejectedReward;
            bool accuracyEqual = product is not null && product.Accuracy == copied.Accuracy;
            calibrationRecords.Add(new
            {
                updates_done = updatesDone,
                product_loss = product?.Loss,
                copy_loss = copied.Loss,
                loss_byte_equal = lossEqual,
                product_reward_margin = product?.RewardMargin,
                copy_reward_margin = copied.RewardMargin,
                reward_margin_byte_equal = marginEqual,
                product_chosen_reward = product?.ChosenReward,
                copy_chosen_reward = copied.ChosenReward,
                chosen_reward_byte_equal = chosenEqual,
                product_rejected_reward = product?.RejectedReward,
                copy_rejected_reward = copied.RejectedReward,
                rejected_reward_byte_equal = rejectedEqual,
                product_accuracy = product?.Accuracy,
                copy_accuracy = copied.Accuracy,
                accuracy_byte_equal = accuracyEqual,
                product_objective_version = product?.ObjectiveVersion,
                all_five_byte_equal = lossEqual && marginEqual && chosenEqual && rejectedEqual && accuracyEqual,
            });

            // 5.3 Reading the domain answer by the REAL product generator.
            var readouts = new List<object>();
            foreach (var row in Panel)
            {
                var receipt = generator.GenerateDetailed(row.Prompt, maxNewTokens: 1, temperature: 0f, topK: 0, topP: 1f,
                    seed: Seed, verifiedEosToken: null, CancellationToken.None);
                _readoutGeneration++;

                // The scoring forward pass on the same prompt: the log-probabilities
                // of the signs next to the answer; the reference does not go into the generation.
                var ids = tokenizer.Encode(row.Prompt);
                var promptTensor = new float[ids.Count];
                for (int i = 0; i < ids.Count; i++) promptTensor[i] = ids[i];
                using var cache = new KvCache(config.NumLayers);
                var logits = policy.ForwardWithCache(new Tensor(promptTensor, new TensorShape(1, promptTensor.Length)), cache, CancellationToken.None);
                _readoutScoring++;
                var last = DpoStepCopy.LastLogits(logits);

                int greedy = TensorOps.Argmax(new Tensor(last, new TensorShape(last.Length)));
                readouts.Add(new
                {
                    row.Id,
                    row.Kind,
                    row.Prompt,
                    row.Gold,
                    answer_text = receipt.Text,
                    generated_tokens = receipt.GeneratedTokenCount,
                    stop_reason = receipt.StopReason,
                    exact = DpoStepCopy.ExactAnswer(receipt.Text, row.Gold),
                    substring_checker_would_say = DpoStepCopy.SubstringAnswer(receipt.Text, row.Gold),
                    greedy_token_id = greedy,
                    greedy_text = tokenizer.Decode([greedy]),
                    greedy_matches_generator = tokenizer.Decode([greedy]) == receipt.Text,
                    logit_plus = last[43],
                    logit_minus = last[45],
                    logit_gap_plus_minus = last[43] - last[45],
                    log_probability_plus = DpoStepCopy.LogProbability(last, 43),
                    log_probability_minus = DpoStepCopy.LogProbability(last, 45),
                    top5 = Enumerable.Range(0, last.Length).OrderByDescending(i => last[i]).ThenBy(i => i).Take(5)
                        .Select(i => new { token_id = i, text = tokenizer.Decode([i]), logit = last[i] }).ToArray(),
                });
            }

            // Restoring the state of randomness after the reading.
            policy.RestoreRandomState(rngBefore, new(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256));

            var trainableAfter = DpoStepCopy.HashParameters(policy, trainable: true);
            var frozenAfter = DpoStepCopy.HashParameters(policy, trainable: false);
            var momentsAfter = HashMoments(rawOptimizer.ExportPortableState(Bindings(policy)));

            // 5.4 The snapshot: the weights, the moments and the step of the optimizer, the state of randomness,
            // the identification of the reference, the accumulated tokens and the time.
            var snapshotDir = Result + "/state";
            Directory.CreateDirectory(snapshotDir);
            string weightsPath = snapshotDir + $"/ckpt-{updatesDone:D3}.weights.bin";
            policy.SaveCheckpoint(weightsPath);
            var portable = rawOptimizer.ExportPortableState(Bindings(policy));
            File.WriteAllBytes(snapshotDir + $"/ckpt-{updatesDone:D3}.optimizer.bin", portable.ToBytes());
            WriteRaw(snapshotDir + $"/ckpt-{updatesDone:D3}.rng.json", JsonSerializer.Serialize(
                policy.CaptureRandomState(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256, portable.Step),
                new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));

            readingChangedSomething.Add(trainableBefore != trainableAfter || frozenBefore != frozenAfter
                || momentsBefore != momentsAfter || optimizerState.Step != portable.Step);

            int exact = readouts.Count(x => (bool)x.GetType().GetProperty("exact")!.GetValue(x)!);
            int retention = readouts.Where((_, i) => Panel[i].Kind == "удержание").Count(x => (bool)x.GetType().GetProperty("exact")!.GetValue(x)!);
            int heldout = readouts.Where((_, i) => Panel[i].Kind == "обобщение").Count(x => (bool)x.GetType().GetProperty("exact")!.GetValue(x)!);

            var record = new
            {
                updates_done = updatesDone,
                arm = updatesDone == 50 ? "A — сохранённый снимок на пятидесяти обновлениях"
                    : updatesDone == 100 ? "B — продолжение той же траектории до ста"
                    : "контроль траектории",
                product_objective = product is null ? null : new
                {
                    loss = product.Loss,
                    unscaled_loss = product.UnscaledLoss,
                    chosen_reward = product.ChosenReward,
                    rejected_reward = product.RejectedReward,
                    reward_margin = product.RewardMargin,
                    accuracy = product.Accuracy,
                    objective_version = product.ObjectiveVersion,
                },
                copy_objective = new
                {
                    loss = copied.Loss,
                    unscaled_loss = copied.UnscaledLoss,
                    chosen_reward = copied.ChosenReward,
                    rejected_reward = copied.RejectedReward,
                    reward_margin = copied.RewardMargin,
                    accuracy = copied.Accuracy,
                    per_pair_margin = copied.PerPairMargin,
                    per_pair_loss = copied.PerPairLoss,
                    per_pair_policy_chosen_logp = copied.PerPairChosenLogP,
                    per_pair_policy_rejected_logp = copied.PerPairRejectedLogP,
                    per_pair_reference_chosen_logp = copied.PerPairReferenceChosenLogP,
                    per_pair_reference_rejected_logp = copied.PerPairReferenceRejectedLogP,
                },
                readouts,
                exact_of_four = exact,
                retention_of_two = retention,
                heldout_of_two = heldout,
                state_identity = new
                {
                    trainable_hash = trainableAfter,
                    frozen_hash = frozenAfter,
                    optimizer_step = portable.Step,
                    moments_hash = momentsAfter,
                    random_state_sha256 = DpoStepCopy.ShaText(JsonSerializer.Serialize(
                        policy.CaptureRandomState(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256, portable.Step))),
                    reference_identity_hash = DpoStepCopy.HashParameters(reference, trainable: false) + "|" + DpoStepCopy.HashParameters(reference, trainable: true),
                    reference_unchanged_since_start = (DpoStepCopy.HashParameters(reference, trainable: false) + "|" + DpoStepCopy.HashParameters(reference, trainable: true)) == referenceHash,
                    weights_file = $"state/ckpt-{updatesDone:D3}.weights.bin",
                    weights_file_sha256 = Sha(File.ReadAllBytes(weightsPath)),
                    accumulated_train_tokens = _trainTokens,
                    accumulated_train_wall_ms = trainWatch.Elapsed.TotalMilliseconds,
                },
                reading_changed_nothing = new
                {
                    trainable_unchanged_by_reading = trainableBefore == trainableAfter,
                    frozen_unchanged_by_reading = frozenBefore == frozenAfter,
                    moments_unchanged_by_reading = momentsBefore == momentsAfter,
                    optimizer_step_unchanged_by_reading = optimizerState.Step == portable.Step,
                    updates_during_reading = 0,
                },
            };
            checkpointRecords.Add(record);
            return record;
        }

        // Checkpoint zero: it confirms the old skill and serves as the control
        // with zero updates.
        MeasureCheckpoint(0);

        int sequenceLength = vectorBatches[0].Batch.ExactMaterial?.SequenceLength ?? 0;
        foreach (var target in Checkpoints.Where(c => c > 0))
        {
            while (_updates < target)
            {
                trainWatch.Start();
                long allocatedBefore = GC.GetTotalAllocatedBytes(true);
                // The fixed training rows T1 and T2 at EACH update
                // (the passport). One call of the product optimizer for the whole set.
                var metrics = DpoStepCopy.StepVectorCopy(policy, reference, vectorBatches, optimizer,
                    DpoTrainer.DefaultLearningRate, applyOptimizer: true);
                trainWatch.Stop();
                trainAllocatedTotal += GC.GetTotalAllocatedBytes(true) - allocatedBefore;

                _updates++;
                _optimizerCalls++;
                _trainForward += vectorBatches.Count * 4;   // reference 2 + policy 2 per pair
                _trainBackward += vectorBatches.Count * 2;  // the preferred one and the rejected one
                _trainTokens += (long)vectorBatches.Count * 4 * sequenceLength;

                // The full record is kept for the first ten updates and then for
                // every fifth one: the details of the beginning matter more than the middle.
                if (_updates <= 10 || _updates % 5 == 0)
                {
                    stepRecords.Add(new
                    {
                        update = _updates,
                        optimizer_step = rawOptimizer.ExportPortableState(Bindings(policy)).Step,
                        loss = metrics.Loss,
                        unscaled_loss = metrics.UnscaledLoss,
                        chosen_reward = metrics.ChosenReward,
                        rejected_reward = metrics.RejectedReward,
                        reward_margin = metrics.RewardMargin,
                        accuracy = metrics.Accuracy,
                        per_pair_margin = metrics.PerPairMargin,
                        per_pair_loss = metrics.PerPairLoss,
                    });
                }
            }
            MeasureCheckpoint(target);
        }

        // ================================================================
        // STAGE 6. The outcomes: two independent signs of the training, the metrics with
        // the thresholds of degeneration, the budget, the list of the loaded assemblies.
        // ================================================================
        var endTrainableHash = DpoStepCopy.HashParameters(policy, trainable: true);
        var endFrozenHash = DpoStepCopy.HashParameters(policy, trainable: false);
        var endOptimizerState = rawOptimizer.ExportPortableState(Bindings(policy));
        var endMomentsHash = HashMoments(endOptimizerState);

        object Point(int updates) => checkpointRecords.First(r => (int)r.GetType().GetProperty("updates_done")!.GetValue(r)! == updates);
        int ExactAt(int updates) => (int)Point(updates).GetType().GetProperty("exact_of_four")!.GetValue(Point(updates))!;
        int RetentionAt(int updates) => (int)Point(updates).GetType().GetProperty("retention_of_two")!.GetValue(Point(updates))!;
        int HeldoutAt(int updates) => (int)Point(updates).GetType().GetProperty("heldout_of_two")!.GetValue(Point(updates))!;

        Write("arms.json", new
        {
            stage = "траектория, плечи и контрольные точки",
            factor = "бюджет обучения: A — пятьдесят обновлений, B — те же плюс ещё пятьдесят на одной траектории",
            learning_rate = DpoTrainer.DefaultLearningRate,
            weight_decay = DpoTrainer.DefaultWeightDecay,
            beta_of_preference_objective = DpoStepCopy.Beta,
            checkpoints = checkpointRecords,
            step_records = stepRecords,
            copy_calibration_against_product = calibrationRecords,
            copy_calibration_verdict = calibrationRecords.All(x => (bool)x.GetType().GetProperty("all_five_byte_equal")!.GetValue(x)!)
                ? "копия побайтово совпала с продуктовой оценкой на всех контрольных точках"
                : "копия НЕ совпала с продуктовой оценкой хотя бы на одной точке — доверять копии нельзя",
        });

        Write("after.json", new
        {
            stage = "после обучения",
            training = new
            {
                real_updates = _updates,
                optimizer_calls = _optimizerCalls,
                pair_presentations = _updates * vectorBatches.Count,
                order = "T1 и T2 на каждом обновлении",
                optimizer_step_start = startOptimizerState.Step,
                optimizer_step_end = endOptimizerState.Step,
                learning_rate = DpoTrainer.DefaultLearningRate,
                elapsed_ms = trainWatch.Elapsed.TotalMilliseconds,
                allocated_bytes = trainAllocatedTotal,
                accumulated_train_tokens = _trainTokens,
            },
            two_independent_fingerprints = new
            {
                way_one_parameter_bytes = new
                {
                    trainable_hash_start = startTrainableHash,
                    trainable_hash_end = endTrainableHash,
                    training_changed_trainable = startTrainableHash != endTrainableHash,
                    frozen_hash_start = startFrozenHash,
                    frozen_hash_end = endFrozenHash,
                    training_changed_frozen = startFrozenHash != endFrozenHash,
                    reading_changed_state_at_any_checkpoint = readingChangedSomething.Any(x => x),
                    checkpoints_where_reading_changed_state = readingChangedSomething.Count(x => x),
                    checkpoints_measured = readingChangedSomething.Count,
                },
                way_two_optimizer_and_counters = new
                {
                    step_start = startOptimizerState.Step,
                    step_end = endOptimizerState.Step,
                    moments_hash_start = startMomentsHash,
                    moments_hash_end = endMomentsHash,
                    training_changed_moments = startMomentsHash != endMomentsHash,
                    optimizer_calls = _optimizerCalls,
                },
                way_three_random_state = new
                {
                    random_state_hash_start = startRngHash,
                    random_state_hash_end = DpoStepCopy.ShaText(JsonSerializer.Serialize(
                        policy.CaptureRandomState(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256, endOptimizerState.Step))),
                },
                verdict = "обучение меняет обучаемые веса и моменты обновителя; чтение не меняет ни одного признака",
            },
            subject_answers_by_checkpoint = Checkpoints.Select(c => new
            {
                updates_done = c,
                exact_of_four = ExactAt(c),
                retention_of_two = RetentionAt(c),
                heldout_of_two = HeldoutAt(c),
            }).ToArray(),
            any_subject_answer_changed = Checkpoints.Any(c => ExactAt(c) != ExactAt(0)),
        });

        // The metrics with the thresholds of degeneration and the result of the trivial rule.
        object Scored(string name, string unit, double value, double threshold, string trivialRule, double trivialResult, string note) => new
        {
            metric = name,
            unit,
            value,
            degeneracy_threshold = threshold,
            trivial_rule = trivialRule,
            trivial_rule_result = trivialResult,
            metric_degenerate = value <= threshold,
            note,
        };

        double alwaysPlusAll = Panel.Count(p => p.Gold == "+") / (double)Panel.Length;
        double alwaysPlusRetention = Panel.Where(p => p.Kind == "удержание").Count(p => p.Gold == "+") / (double)Panel.Count(p => p.Kind == "удержание");
        double alwaysPlusHeldout = Panel.Where(p => p.Kind == "обобщение").Count(p => p.Gold == "+") / (double)Panel.Count(p => p.Kind == "обобщение");

        var zero = Point(0);
        var fifty = Point(50);
        var hundred = Point(100);
        float LossAt(object record)
        {
            var copyObjective = record.GetType().GetProperty("copy_objective")!.GetValue(record)!;
            return (float)copyObjective.GetType().GetProperty("loss")!.GetValue(copyObjective)!;
        }
        float MarginAt(object record)
        {
            var copyObjective = record.GetType().GetProperty("copy_objective")!.GetValue(record)!;
            return (float)copyObjective.GetType().GetProperty("reward_margin")!.GetValue(copyObjective)!;
        }
        float AccuracyAt(object record)
        {
            var copyObjective = record.GetType().GetProperty("copy_objective")!.GetValue(record)!;
            return (float)copyObjective.GetType().GetProperty("accuracy")!.GetValue(copyObjective)!;
        }

        Write("metrics.json", new
        {
            stage = "показатели",
            domain = "язык программирования: знак результата целочисленной разности в C#",
            mechanism = "бюджет обучения предпочтениями: сто обновлений при скорости одна стотысячная",
            scored = new object[]
            {
                Scored("предметная точность всей панели на ста обновлениях", "верных из 4", ExactAt(100) / 4d, alwaysPlusAll, "всегда отвечать плюс", alwaysPlusAll, "эталоны: плюс, минус, плюс, минус"),
                Scored("удержание выученного на ста обновлениях", "верных из 2", RetentionAt(100) / 2d, alwaysPlusRetention, "всегда отвечать плюс", alwaysPlusRetention, "учебные строки 9-4 и 4-9"),
                Scored("обобщение на ста обновлениях", "верных из 2", HeldoutAt(100) / 2d, alwaysPlusHeldout, "всегда отвечать плюс", alwaysPlusHeldout, "экзаменационные строки 8-3 и 3-8"),
                Scored("предметная точность на плече A, пятьдесят обновлений", "верных из 4", ExactAt(50) / 4d, alwaysPlusAll, "всегда отвечать плюс", alwaysPlusAll, "та же панель на снимке пятидесяти обновлений"),
            },
            learning_objective = new
            {
                loss_at_zero = LossAt(zero),
                loss_at_fifty = LossAt(fifty),
                loss_at_hundred = LossAt(hundred),
                loss_drop_zero_to_fifty = LossAt(zero) - LossAt(fifty),
                loss_drop_fifty_to_hundred = LossAt(fifty) - LossAt(hundred),
                loss_drop_total = LossAt(zero) - LossAt(hundred),
                reward_margin_at_zero = MarginAt(zero),
                reward_margin_at_fifty = MarginAt(fifty),
                reward_margin_at_hundred = MarginAt(hundred),
                pair_accuracy_at_zero = AccuracyAt(zero),
                pair_accuracy_at_fifty = AccuracyAt(fifty),
                pair_accuracy_at_hundred = AccuracyAt(hundred),
                note = "это внутренняя цель предпочтений, а не предметное качество; пороги вырождения предметных показателей — рядом в разделе scored",
            },
            budget = new
            {
                designed_updates = TotalUpdates,
                actual_updates = _updates,
                designed_pair_presentations = TotalUpdates * 2,
                actual_pair_presentations = _updates * vectorBatches.Count,
                designed_train_forward_max = 800,
                actual_train_forward = _trainForward,
                designed_train_backward_max = 400,
                actual_train_backward = _trainBackward,
                designed_readout_generations = 20,
                actual_readout_generations = _readoutGeneration,
                designed_readout_scoring_forward = 20,
                actual_readout_scoring_forward = _readoutScoring,
                extra_forward_outside_budget = _extraForward,
                extra_forward_note = "сверх бюджета: продуктовая оценка цели обучения на шести вызовах и сверка моей копии на пяти точках; каждый такой вызов делает по восемь прямых проходов и ни одного обновления весов",
                optimizer_calls = _optimizerCalls,
                model_layers_total = config.NumLayers,
                trainable_parameter_tensors = trainableTensors,
                trainable_weight_values = trainableValues,
                unit_flow_levels = "не применяется: обучаемая единица — нейронные дообучаемые надстройки, уровни Unit/Flow этим опытом не затрагивались",
            },
            process = new
            {
                elapsed_seconds = watch.Elapsed.TotalSeconds,
                peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
                total_allocated_bytes = GC.GetTotalAllocatedBytes(true),
                train_elapsed_ms = trainWatch.Elapsed.TotalMilliseconds,
                train_allocated_bytes = trainAllocatedTotal,
                cost_of_second_fifty_updates_ms = "смотри arms.json: время обучения накоплено в снимках контрольных точек",
            },
            loaded_assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetName().Name).Where(n => n is not null).OrderBy(n => n, StringComparer.Ordinal).ToArray(),
            migration_sensitive_assemblies = new
            {
                agent_infrastructure_loaded = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "AgentInfrastructure"),
                core_contracts_assembly_loaded = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Core"),
                capability_training_assembly_loaded = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "CapabilityTraining"),
                note = "проверка исполнением: если сборка признаков ближайших соседей не загружена, её переименованный порог в этом опыте не исполнялся ни разу",
            },
        });

        Write("status.json", new
        {
            stage = "опыт завершён",
            execution_status = _updates == TotalUpdates ? "COMPLETED" : "PARTIAL",
            learning_validity = _updates == TotalUpdates && startTrainableHash != endTrainableHash && startMomentsHash != endMomentsHash
                ? "VALID_FOR_NAMED_UNIT" : "UNKNOWN",
            learning_unit = "нейронные дообучаемые надстройки ранга 4 на проекциях запроса и значения одного слоя",
            product_training_step_refused_without_admission = refusalHappened,
            product_training_step_error_code = refusalCode,
            product_objective_evaluation_available = productEvaluationWorks,
            copy_calibrated_against_product = calibrationRecords.All(x => (bool)x.GetType().GetProperty("all_five_byte_equal")!.GetValue(x)!),
            real_updates = _updates,
            optimizer_step_start = startOptimizerState.Step,
            optimizer_step_end = endOptimizerState.Step,
            train_forward_calls = _trainForward,
            train_backward_calls = _trainBackward,
            readout_generations = _readoutGeneration,
            readout_scoring_forward = _readoutScoring,
            extra_forward_outside_budget = _extraForward,
            exact_of_four_at_zero = ExactAt(0),
            exact_of_four_at_fifty = ExactAt(50),
            exact_of_four_at_hundred = ExactAt(100),
            any_subject_answer_changed = Checkpoints.Any(c => ExactAt(c) != ExactAt(0)),
            loss_drop_total = LossAt(zero) - LossAt(hundred),
            reward_margin_at_hundred = MarginAt(hundred),
            hypothesis_status = "смотри report.md: ось цели обучения и ось предметного качества разведены",
            warnings = Warnings,
            elapsed_seconds = watch.Elapsed.TotalSeconds,
        });
    }

    // ====================================================================
    // REPAIRING WHAT WAS FOUND AND MEASURING AGAIN FROM TWO SIDES.
    //
    // What the run found: on the exam rows the preference training
    // lowers BOTH named signs, and the top place is taken by byte 182,
    // an incomplete multi-byte sequence that by itself does not
    // form a readable character and does not occur in any training pair.
    // Because of this the right answer of exam 2 turned into a fragment of a byte.
    //
    // The repair: to admit to the answer only those identifiers that form
    // a whole character. The rule is written in TWO independent formulations, and their
    // agreement is measured:
    //   rule A: the identifier is less than 0x80 (a single-byte character);
    //   rule B: the way back through the PRODUCT vocabulary: Encode(Decode(id))
    //               must give the same single identifier.
    //
    // This pass only reads the saved snapshots: weight updates 0,
    // optimizer calls 0.
    // ====================================================================
    static void RepairPass(DateTime started, Stopwatch watch)
    {
        var tokenizer = BpeTokenizer.Load(Host + "/src/byte-identity-tokenizer.json");
        using var generation = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json"));
        var config = JsonSerializer.Deserialize<ModelConfig>(generation.RootElement.GetProperty("model").GetRawText())!;

        // The agreement of the two formulations of the rule over the whole vocabulary.
        var ruleA = new bool[tokenizer.VocabSize];
        var ruleB = new bool[tokenizer.VocabSize];
        for (int id = 0; id < tokenizer.VocabSize; id++)
        {
            ruleA[id] = id < 0x80;
            var decoded = tokenizer.Decode([id]);
            var reEncoded = tokenizer.Encode(decoded);
            ruleB[id] = reEncoded.Count == 1 && reEncoded[0] == id;
        }
        int ruleDisagreements = Enumerable.Range(0, tokenizer.VocabSize).Count(id => ruleA[id] != ruleB[id]);
        int admittedCount = ruleA.Count(x => x);

        int repairForward = 0;
        var perCheckpoint = new List<object>();
        int sideCatchesRows = 0, sideCatchesBecameCorrect = 0;
        int sideLegitimateRows = 0, sideLegitimateMismatches = 0;

        foreach (var c in Checkpoints)
        {
            string weightsPath = Result + $"/state/ckpt-{c:D3}.weights.bin";
            LlmModel model;
            using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(config);
            LoraApplicator.ApplySeeded(model, Lora, 62002UL, "rms-row-reduce-probe-v1");
            model.LoadCheckpoint(weightsPath);

            var rows = new List<object>();
            foreach (var row in Panel)
            {
                var ids = tokenizer.Encode(row.Prompt);
                var promptTensor = new float[ids.Count];
                for (int i = 0; i < ids.Count; i++) promptTensor[i] = ids[i];
                using var cache = new KvCache(config.NumLayers);
                var logitsTensor = model.ForwardWithCache(
                    new Tensor(promptTensor, new TensorShape(1, promptTensor.Length)), cache, CancellationToken.None);
                repairForward++;
                var last = DpoStepCopy.LastLogits(logitsTensor);
                string logitsSha = DpoStepCopy.ShaBytes(last.SelectMany(BitConverter.GetBytes).ToArray());

                // The arm "as in the product": the choice of the maximum over the whole vocabulary.
                int productChoice = TensorOps.Argmax(new Tensor(last, new TensorShape(last.Length)));
                string productText = tokenizer.Decode([productChoice]);
                bool productExact = DpoStepCopy.ExactAnswer(productText, row.Gold);

                // The arm "repair": the choice of the maximum only among the admitted ones.
                int repairChoice = -1;
                float best = float.NegativeInfinity;
                for (int id = 0; id < last.Length; id++)
                {
                    if (!ruleA[id]) continue;
                    if (last[id] > best) { best = last[id]; repairChoice = id; }
                }
                string repairText = tokenizer.Decode([repairChoice]);
                bool repairExact = DpoStepCopy.ExactAnswer(repairText, row.Gold);

                bool productChoiceWasAdmitted = ruleA[productChoice];
                if (!productChoiceWasAdmitted)
                {
                    // The side "catches what is needed".
                    sideCatchesRows++;
                    if (!productExact && repairExact) sideCatchesBecameCorrect++;
                }
                else
                {
                    // The side "does not break what is legitimate", byte for byte.
                    sideLegitimateRows++;
                    bool identical = repairChoice == productChoice
                        && BitConverter.GetBytes(last[repairChoice]).SequenceEqual(BitConverter.GetBytes(last[productChoice]))
                        && repairExact == productExact;
                    if (!identical) sideLegitimateMismatches++;
                }

                rows.Add(new
                {
                    row.Id,
                    row.Kind,
                    row.Gold,
                    logits_sha256 = logitsSha,
                    product_choice_token_id = productChoice,
                    product_choice_text = productText,
                    product_choice_logit = last[productChoice],
                    product_choice_is_complete_character = productChoiceWasAdmitted,
                    product_exact = productExact,
                    repair_choice_token_id = repairChoice,
                    repair_choice_text = repairText,
                    repair_choice_logit = last[repairChoice],
                    repair_exact = repairExact,
                    repair_changed_answer = repairChoice != productChoice,
                    chosen_logit_bytes_identical_when_product_choice_valid =
                        !productChoiceWasAdmitted || BitConverter.GetBytes(last[repairChoice]).SequenceEqual(BitConverter.GetBytes(last[productChoice])),
                    logit_of_token_182 = last.Length > 182 ? last[182] : (float?)null,
                    logit_plus = last[43],
                    logit_minus = last[45],
                });
            }

            int productExactCount = rows.Count(x => (bool)x.GetType().GetProperty("product_exact")!.GetValue(x)!);
            int repairExactCount = rows.Count(x => (bool)x.GetType().GetProperty("repair_exact")!.GetValue(x)!);
            int productHeldout = rows.Where((_, i) => Panel[i].Kind == "обобщение").Count(x => (bool)x.GetType().GetProperty("product_exact")!.GetValue(x)!);
            int repairHeldout = rows.Where((_, i) => Panel[i].Kind == "обобщение").Count(x => (bool)x.GetType().GetProperty("repair_exact")!.GetValue(x)!);

            perCheckpoint.Add(new
            {
                updates_done = c,
                weights_file = $"state/ckpt-{c:D3}.weights.bin",
                weights_sha256 = Sha(File.ReadAllBytes(weightsPath)),
                product_exact_of_four = productExactCount,
                repair_exact_of_four = repairExactCount,
                product_heldout_of_two = productHeldout,
                repair_heldout_of_two = repairHeldout,
                rows,
            });
        }

        // THE SECOND INDEPENDENT WAY to check the ramp-up of the training step: a direct
        // measurement of the displacement of the trainable weights between the saved snapshots. It
        // reads neither the loss nor the preference margin, only the bytes of the weights.
        var displacement = new List<object>();
        float[] LoadTrainable(int c)
        {
            LlmModel m;
            using (Initializers.UseDeterministicSeed(62001UL)) m = new LlmModel(config);
            LoraApplicator.ApplySeeded(m, Lora, 62002UL, "rms-row-reduce-probe-v1");
            m.LoadCheckpoint(Result + $"/state/ckpt-{c:D3}.weights.bin");
            return m.GetCheckpointParameterEntries()
                .Where(x => x.Parameter.Value.RequiresGrad)
                .OrderBy(x => x.Key, StringComparer.Ordinal)
                .SelectMany(x => x.Parameter.Value.Data)
                .ToArray();
        }
        for (int i = 1; i < Checkpoints.Length; i++)
        {
            int from = Checkpoints[i - 1], to = Checkpoints[i];
            var a = LoadTrainable(from);
            var b = LoadTrainable(to);
            int updates = to - from;
            double sumAbs = 0; double maxAbs = 0;
            for (int k = 0; k < a.Length; k++)
            {
                double d = Math.Abs((double)b[k] - a[k]);
                sumAbs += d;
                if (d > maxAbs) maxAbs = d;
            }
            displacement.Add(new
            {
                from_updates = from,
                to_updates = to,
                updates_between = updates,
                trainable_values = a.Length,
                mean_absolute_displacement_per_coordinate = sumAbs / a.Length,
                mean_absolute_displacement_per_coordinate_per_update = sumAbs / a.Length / updates,
                max_absolute_displacement_per_coordinate = maxAbs,
                asymptotic_adam_step_equals_learning_rate = DpoTrainer.DefaultLearningRate,
                share_of_asymptotic_step = sumAbs / a.Length / updates / DpoTrainer.DefaultLearningRate,
            });
        }

        Write("repair.json", new
        {
            stage = "починка найденного и повторное измерение с двух сторон",
            weight_displacement_second_way = new
            {
                why = "второй независимый способ проверить разгон шага обучения: только байты весов, без потери и без запаса предпочтения",
                intervals = displacement,
                note = "доля от предельного шага меньше единицы означает, что обновитель ещё задавлен унаследованными моментами; рост доли по интервалам и есть разгон",
            },
            taken_utc = started.ToString("O", CultureInfo.InvariantCulture),
            line_ending = "перевод строки без возврата каретки",
            what_was_found = "на экзаменационных строках обучение предпочтениями опускает оба названных знака, и верхнее место забирает байт 182 — незавершённая многобайтовая последовательность, которой нет ни в одной учебной паре; верный ответ экзамена 2 превратился в обломок байта",
            repair_rule = "к ответу допускаются только идентификаторы, образующие целый символ",
            rule_two_formulations = new
            {
                rule_a = "идентификатор меньше 0x80",
                rule_b = "обратный ход через продуктовый словарь: Encode(Decode(id)) даёт тот же единственный идентификатор",
                disagreements_over_whole_vocabulary = ruleDisagreements,
                admitted_token_count = admittedCount,
                vocabulary_size = tokenizer.VocabSize,
                verdict = ruleDisagreements == 0
                    ? "две независимые формулировки правила согласны на всех идентификаторах словаря"
                    : "формулировки расходятся — правилу доверять нельзя",
            },
            two_sided_measurement = new
            {
                side_catches_what_is_needed = new
                {
                    rows_where_product_choice_was_not_a_complete_character = sideCatchesRows,
                    of_those_repair_made_correct = sideCatchesBecameCorrect,
                },
                side_does_not_break_legitimate = new
                {
                    rows_where_product_choice_was_a_complete_character = sideLegitimateRows,
                    mismatches_byte_wise = sideLegitimateMismatches,
                    verdict = sideLegitimateMismatches == 0
                        ? "на законных строках починка выбирает тот же идентификатор и тот же байт логита — расхождений ноль"
                        : "починка изменила законные строки — это дефект починки",
                },
            },
            per_checkpoint = perCheckpoint,
            budget_of_this_pass = new
            {
                forward_calls = repairForward,
                optimizer_calls = 0,
                weight_updates = 0,
                note = "этот проход только читает сохранённые снимки; он не повторяет обучение и не переиздаёт оплаченный прогон",
                elapsed_seconds = watch.Elapsed.TotalSeconds,
            },
        });
    }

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
        return DpoStepCopy.ShaText(builder.ToString());
    }

    static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // All the raw files are written with a line feed WITHOUT a carriage return.
    static void Write(string relativePath, object payload)
    {
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        });
        WriteRaw(Result + "/" + relativePath, json);
    }

    static void WriteRaw(string path, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        json = json.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!json.EndsWith('\n')) json += "\n";
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(json));
    }
}
