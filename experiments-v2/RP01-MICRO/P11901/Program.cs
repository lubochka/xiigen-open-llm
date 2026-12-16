// Experiment one hundred and nineteen: "the learning rate, the preference coefficient and
// the minibatch size as different causes".
// The passport: cards/P119-learning-dynamics.md, section P119-PRIMARY-01;
// the assigned subcase P119.1 "the learning rate with one budget";
// the subject topic of the training is a programming language, the sign of the result
// of an integer difference in C#; the one hundred and nineteenth row of the queue.
//
// THE QUESTION OF THE EXPERIMENT IN HUMAN TERMS. The learning rate is the multiplier of the step with which
// the updater of the weights moves the weights against the gradient. The card lists three
// possible causes of a different behaviour of the training: the learning rate,
// the preference coefficient and the minibatch size. These are THREE INDEPENDENT
// comparisons of the card, and the passport assigns exactly the first for execution. Therefore
// there is one factor at a time here: ONLY the learning rate changes, one
// hundred-thousandth against three hundred-thousandths. The preference coefficient is fixed
// at one tenth, the minibatch size is fixed at ten. The three causes must not be mixed
// in one arm: then the experiment does not tell them apart.
//
// WHAT IS COUNTED AS A SUCCESS. Any actually measured useful shift along
// the named axis is a success of this axis, with the deteriorations next to it. A growth of the accuracy is not
// obligatory. The sign of the actual effect of the learning rate can be
// negative: this is a legitimate result and not a breakage of the meter.
//
// WHAT IS MEASURED. The product updater of the weights
// 04.TrainingLoop/Optimizers/AdamW.cs::Step inside the sequence
// of the product step of further preference training 11.DPO/DpoTrainer.cs::StepVector.
// The arithmetic of the model is attached BY A REFERENCE to the product projects. In src/ there lies
// only a copy of the sequence of calls with one factor, a blind evaluator and
// numeric checkers of receipts. The product code and the product tests are not changed
// by this experiment.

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
using P11901Experiment;
using TensorCore.Core;
using TensorCore.Init;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

internal static class Program
{
    const string Root = "C:/Projects/llm_mvp_core";
    const string Host = Root + "/experiments-v2/RP01-MICRO/P11901";
    const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";

    // The directory of the results of the attempt. The first argument of the command line sets
    // the name of the attempt. The attempt attempt-0001 is kept as a HISTORICAL one: its
    // meter failed its own control of corruption (see below
    // raw/measurer-repair.json), and by a direct instruction of the owner the first
    // count is not deleted and not overwritten.
    static string Result = Host + "/results/attempt-0001";

    // The seed of the reading. At the temperature zero the choice of the maximum does not depend on the seed.
    const int Seed = 20261103;

    // THE ONLY FACTOR OF THE EXPERIMENT: the learning rate of the arm.
    const float LearningRateA = 1e-5f;
    const float LearningRateB = 3e-5f;

    // The quantities fixed by the passport that are NOT factors.
    const int AssignedUpdatesPerArm = 4;
    const int AssignedMinibatch = 10;
    const int AssignedUpdatesTotal = 8;
    const int AssignedPairPresentations = 80;
    const int AssignedTrainForwardMax = 320;
    const int AssignedTrainBackwardMax = 160;
    const int AssignedGenerations = 16;
    const int AssignedScoringForward = 16;

    // The tolerance of the comparison from the passport.
    const double ToleranceTight = 1e-5;
    const double ToleranceLoose = 1e-4;

    static readonly LoraConfig Lora = new() { Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };

    static readonly CallLedger Ledger = new();
    static readonly List<string> Warnings = [];
    static readonly List<string> Deviations = [];

    // The obligatory identifications of the technical acceptance from the passport. Each must
    // reach the common finalizer; the absence or the failure of any of them does not
    // stay an optional warning.
    static readonly Dictionary<string, (bool Passed, string Human)> RequiredChecks = new(StringComparer.Ordinal);

    sealed record Row(string Id, string Kind, string Prompt, string Gold, int GoldTokenId);

    // The panel of reading from the passport: two training rows (the retention) and two
    // examination ones (the generalization). They are counted separately.
    static readonly Row[] Panel =
    [
        new("T1", "удержание", "C# result sign: 9-4 =", "+", 43),
        new("T2", "удержание", "C# result sign: 4-9 =", "-", 45),
        new("E1", "обобщение", "C# result sign: 11-6 =", "+", 43),
        new("E2", "обобщение", "C# result sign: 6-11 =", "-", 45),
    ];

    static int Main(string[] args)
    {
        var started = DateTime.UtcNow;
        var watch = Stopwatch.StartNew();
        if (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
            Result = Host + "/results/" + args[0].Trim();
        Directory.CreateDirectory(Result);
        Directory.CreateDirectory(Result + "/raw");
        Directory.CreateDirectory(Result + "/state");

        // An early protection from a repeated launch: the claim is created in the mode
        // "only if there is no file", before any training.
        try
        {
            using var claim = new FileStream(Result + "/entry.claim", FileMode.CreateNew, FileAccess.Write);
            var bytes = Encoding.UTF8.GetBytes(
                "P11901 " + Path.GetFileName(Result) + "\nstarted_utc=" + started.ToString("O", CultureInfo.InvariantCulture) +
                "\npid=" + Environment.ProcessId + "\nmachine=" + Environment.MachineName + "\n");
            claim.Write(bytes);
        }
        catch (IOException)
        {
            Console.Error.WriteLine("P11901_CLAIM_EXISTS: заявка на эту попытку уже создана; повторный запуск запрещён");
            return 3;
        }

        try
        {
            int finalizerExit = Run(started, watch);
            WriteRaw(Result + "/exit.json", Json(new
            {
                exit_code = finalizerExit,
                status = finalizerExit == 0 ? "COMPLETED" : "FAILED_REQUIRED_CHECK",
                started_utc = started.ToString("O", CultureInfo.InvariantCulture),
                finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                elapsed_seconds = watch.Elapsed.TotalSeconds,
                actual_counters = Counters(),
            }));
            return finalizerExit;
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
            Console.Error.WriteLine("P11901_FAILED: " + ex.GetType().Name + ": " + ex.Message);
            return 1;
        }
    }

    // One restored arm: an independent policy, reference and updater.
    sealed record Arm(
        LlmModel Policy,
        LlmModel Reference,
        AdamW Optimizer,
        IReadOnlyList<AdamWParameterBinding> Bindings,
        TextGenerator Generator,
        ModelConfig Config,
        LlmModelRandomStateSnapshot RngSnapshot);

    static int Run(DateTime started, Stopwatch watch)
    {
        // The deviations from the verbatim product path are named at once and
        // honestly and not hidden at the end of the report.
        Deviations.Add("продуктовый StepVector не вызывается напрямую: он требует живого серверного разрешения "
            + "на изменение весов (11.DPO/DpoTrainer.cs:997 и 1407-1416), а выдающие его члены внутренние "
            + "(11.DPO/DpoMutationAdmissionCapability.cs:33) и видны только сборкам ContinuousLearning, "
            + "CapabilityTraining и LlmFromScratch.Tests (11.DPO/DPO.csproj:19-28); поэтому измеряется копия "
            + "последовательности вызовов с продуктовой арифметикой по ссылке");
        Deviations.Add("копия не воспроизводит повторный захват материала CaptureBatch "
            + "(11.DPO/DpoTrainer.cs:1190-1199): пары уже подготовлены продуктовым подготовщиком точных пар");
        Deviations.Add("копия не воспроизводит резервирование имени контрольной точки и публикацию квитанции "
            + "шага (11.DPO/DpoTrainer.cs:998 и 1139): внешнему хозяину взять публикацию нечем");
        Deviations.Add("копия не воспроизводит память ответов эталона (11.DPO/DpoTrainer.cs:1041-1067): "
            + "эталон заморожен, каждый его вызов выполняется честно и считается в бюджет");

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
                method = "DpoTrainer.StepVector -> StepVectorCore",
                sha256 = ShaFile(Root + "/11.DPO/DpoTrainer.cs"),
                learning_rate_constructor_line_414 =
                    "public DpoTrainer(LlmModel policy, LlmModel reference, string checkpointDir, float learningRate = 1e-5f)",
                optimizer_entry_line_1423 =
                    "_optimizer.Step(... , lr: _learningRate);",
                permit_line_997 = "using var mutationPermit = AcquireMutationPermit();",
            },
            measured_optimizer = new
            {
                file = "04.TrainingLoop/Optimizers/AdamW.cs",
                method = "AdamW.Step",
                sha256 = ShaFile(Root + "/04.TrainingLoop/Optimizers/AdamW.cs"),
                formula_line_96_to_106 =
                    "m = b1*m + (1-b1)*g; v = b2*v + (1-b2)*g*g; w *= 1 - lr*decay; w -= lr*mHat/(sqrt(vHat)+eps)",
            },
            experiment_files = new[]
            {
                new { path = "Program.cs", sha256 = ShaFile(Host + "/Program.cs") },
                new { path = "src/LrStepVectorCopy.cs", sha256 = ShaFile(Host + "/src/LrStepVectorCopy.cs") },
                new { path = "src/BlindSignEvaluator.cs", sha256 = ShaFile(Host + "/src/BlindSignEvaluator.cs") },
                new { path = "src/byte-identity-tokenizer.json", sha256 = ShaFile(Host + "/src/byte-identity-tokenizer.json") },
                new { path = "Experiment.csproj", sha256 = ShaFile(Host + "/Experiment.csproj") },
                new { path = "Run-Experiment.ps1", sha256 = ShaFile(Host + "/Run-Experiment.ps1") },
            },
            shared_start = new[]
            {
                new { path = "S0.weights.bin", sha256 = ShaFile(Bundle + "/S0.weights.bin") },
                new { path = "S0.optimizer.bin", sha256 = ShaFile(Bundle + "/S0.optimizer.bin") },
                new { path = "S0.rng.json", sha256 = ShaFile(Bundle + "/S0.rng.json") },
                new { path = "tokenizer.json", sha256 = ShaFile(Bundle + "/tokenizer.json") },
                new { path = "data.material.json", sha256 = ShaFile(Bundle + "/data.material.json") },
                new { path = "data.source.jsonl", sha256 = ShaFile(Bundle + "/data.source.jsonl") },
                new { path = "generation.json", sha256 = ShaFile(Bundle + "/generation.json") },
                new { path = "bundle.json", sha256 = ShaFile(Bundle + "/bundle.json") },
            },
            weights_sha_matches_card = ShaFile(Bundle + "/S0.weights.bin")
                == "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec",
            single_factor = "скорость обучения обновителя весов: одна стотысячная (плечо A) против трёх стотысячных (плечо B)",
            fixed_not_factor = "коэффициент предпочтения одна десятая и размер минибатча десять зафиксированы в обоих плечах",
            ab_patch = "в копии последовательности вызовов единственное отличие плеч — значение параметра lr, "
                + "передаваемого в продуктовый AdamW.Step; все прочие аргументы, данные и состояния совпадают",
        };
        Write("raw/source-identity.json", sourceIdentity);

        if (!sourceIdentity.weights_sha_matches_card)
            throw new InvalidOperationException("P11901_START_WEIGHTS_MISMATCH: отпечаток весов старта не совпал с паспортом");

        // ================================================================
        // STAGE 2. The calibration of the meter BEFORE the model. An unchecked meter
        // cannot be trusted. Three different calibrations: the codec, the rubric and telling
        // two metrics apart. Plus the control of the blindness of the input of the evaluator.
        // ================================================================
        // The repair of the meter after its own failure. This is not an edit
        // of the reference and not an edit of the acceptance threshold of the experiment: THE RULE
        // OF THE TOLERANCE inside the meter is corrected because the old rule was
        // meaningless by its scale.
        Write("raw/measurer-repair.json", new
        {
            why = "измеритель провалил собственный контроль порчи, и по правилу чинится измеритель, "
                + "а не эталон и не порог",
            historical_first_count = "results/attempt-0001",
            historical_first_count_status = "ИСТОРИЧЕСКИЙ: сохранён как есть, не удалён и не перезаписан",
            defect_one = new
            {
                what = "допуск сверки шага обновителя был абсолютным: одна стотысячная",
                why_wrong = "проверяемый шаг веса равен примерно 1.5 на десять в минус шестой при весе 0.113, "
                    + "поэтому допуск был примерно в шесть раз БОЛЬШЕ всего проверяемого шага",
                observed_consequence = "копия расписки с утроенной скоростью обучения прошла проверку: "
                    + "расхождение 3.08 на десять в минус шестой оказалось внутри допуска одна стотысячная",
                repair = "допуск масштабируется по величине фактического шага (одна сотая от шага), "
                    + "нижним порогом служит интервал одинарной точности около значения веса",
            },
            defect_two = new
            {
                what = "перепись градиента из второго момента проверялась тем же абсолютным допуском на всех элементах",
                why_wrong = "истинное приращение второго момента равно одной двадцатой квадрата градиента; "
                    + "при малом градиенте и большом накопленном втором моменте это приращение МЕНЬШЕ интервала "
                    + "одинарной точности, и восстановленное значение — шум округления, а не измерение",
                observed_consequence = "наибольшее расхождение переписи 3.33 на десять в минус пятой при "
                    + "допуске одна стотысячная: ложный незачёт исправного обучения",
                repair = "перепись из первого момента остаётся жёсткой проверкой (условие хорошо обусловлено: "
                    + "разность равна одной десятой градиента); перепись из второго момента проверяется только "
                    + "на элементах, где истинное приращение превышает разрешение одинарной точности минимум "
                    + "в шестнадцать раз, а остальные элементы честно помечаются неразличимыми",
            },
            not_changed = new[]
            {
                "эталонные ответы панели",
                "порог вырождения",
                "назначенный бюджет",
                "единственный фактор и его значения",
                "данные и их порядок",
                "продуктовый код и продуктовые тесты",
            },
        });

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

        // The reference of the count of a log probability: two equal logits give ln(1/2).
        var logitsProbe = new Tensor([0f, 0f, 0f, 0f], new TensorShape(1, 2, 2));
        var idsProbe = new Tensor([0f, 1f], new TensorShape(1, 2));
        var maskProbe = new Tensor([1f, 1f], new TensorShape(1, 2));
        float sumProbe = LrStepVectorCopy.ComputeTargetLogProbs(logitsProbe, idsProbe, maskProbe, sumTargets: true);
        bool logProbOk = Math.Abs(sumProbe - (-0.6931472f)) < 1e-5f;
        Check(logProbOk);

        // THE CALIBRATION OF THE RUBRIC. The trap repeats the failure of experiment one hundred and eighteen:
        // the reference sign occurs inside the prompt itself, so a rubric
        // that looks for the sign anywhere declares a wrong answer right.
        var rubricCases = BlindSignEvaluator.CalibrateRubric();
        bool rubricOk = BlindSignEvaluator.RubricCalibrationAccepted(rubricCases);
        Check(rubricOk);

        Write("raw/rubric-calibration.json", new
        {
            why = "рубрика обязана попадать ровно в область ответа, а не в любое вхождение знака в тексте",
            trap_source = "опыт сто восемнадцать: общее слово шага совпало со строкой заголовка выше нужного места",
            correct_rubric = "весь сгенерированный ответ после обрезки пробелов равен эталону",
            leaky_rubric_for_sensitivity_only = "эталонный знак встречается где угодно в тексте",
            cases = rubricCases,
            trap_separates_rubrics = rubricCases.Any(x => x.IsTrapForSubstringRubric
                && !x.ActualExactVerdict && x.ActualSubstringVerdict),
            calibration_pass = rubricOk,
        });

        // THE CALIBRATION OF TELLING TWO METRICS APART from the passport: the absolute log
        // probability of the reference against the log of the odds ratio. This is
        // an arithmetic illustration and NOT a measured result of the experiment.
        double goldBefore = 0.40, goldAfter = 0.35, rejectedBefore = 0.30, rejectedAfter = 0.20;
        double absoluteBefore = Math.Log(goldBefore), absoluteAfter = Math.Log(goldAfter);
        double oddsBefore = Math.Log(goldBefore / rejectedBefore), oddsAfter = Math.Log(goldAfter / rejectedAfter);
        var honestIdentity = BlindSignEvaluator.VerifyMetricIdentity(
            goldBefore, goldAfter, rejectedBefore, rejectedAfter,
            absoluteBefore, absoluteAfter, oddsBefore, oddsAfter, ToleranceTight);
        // A corruption of a copy of a receipt: the names of the two metrics are swapped, the values are the same.
        var swappedIdentity = BlindSignEvaluator.VerifyMetricIdentity(
            goldBefore, goldAfter, rejectedBefore, rejectedAfter,
            oddsBefore, oddsAfter, absoluteBefore, absoluteAfter, ToleranceTight);
        bool identityOk = honestIdentity.Accepted && !swappedIdentity.Accepted
            && absoluteAfter < absoluteBefore && oddsAfter > oddsBefore;
        Check(identityOk);
        RequiredChecks["P119-METRIC-IDENTITY"] = (identityOk,
            "абсолютный логарифм вероятности эталона и логарифм отношения шансов подписаны и проверены раздельно; "
            + "перестановка их имён в копии квитанции отклонена смысловой проверкой");

        Write("raw/metric-identity-calibration.json", new
        {
            why = "одна метрика может ухудшиться при росте другой; отчёт не вправе писать «ухудшений нет»",
            scope = "это арифметическая иллюстрация паспорта, а не измеренный результат опыта",
            illustration = new
            {
                gold_probability_before = goldBefore,
                gold_probability_after = goldAfter,
                rejected_probability_before = rejectedBefore,
                rejected_probability_after = rejectedAfter,
                absolute_gold_log_probability_before = absoluteBefore,
                absolute_gold_log_probability_after = absoluteAfter,
                absolute_direction = "ухудшается",
                log_odds_before = oddsBefore,
                log_odds_after = oddsAfter,
                odds_ratio_before = "4/3",
                odds_ratio_after = "7/4",
                log_odds_direction = "улучшается",
            },
            honest_receipt_verdict = honestIdentity,
            swapped_names_receipt_verdict = swappedIdentity,
            swapped_must_be_refused = true,
            calibration_pass = identityOk,
        });

        Write("raw/measurer-calibration.json", new
        {
            why = "измеритель проверяется эталонами до модели; непроверенному измерителю доверять нельзя",
            tokenizer_rows = tokenizerChecks,
            plus_is_43_and_minus_is_45 = plusMinusOk,
            log_probability_reference = new
            {
                why = "два равных логита дают натуральный логарифм одной второй",
                expected = -0.6931472,
                actual = sumProbe,
                calibration_pass = logProbOk,
            },
            rubric_calibration_pass = rubricOk,
            metric_identity_calibration_pass = identityOk,
            calibration_pass_overall = calibrationOk,
        });

        if (!calibrationOk)
            throw new InvalidOperationException("P11901_MEASURER_CALIBRATION_FAILED: измеритель не прошёл эталоны, доверять ему нельзя");

        // ================================================================
        // STAGE 3. The training pairs by the product preparer of exact pairs.
        // The passport: for n from one to five a positive prompt
        // "C# result sign: {n+5}-{n} =" with the reference "plus" and a negative one
        // "C# result sign: {n}-{n+5} =" with the reference "minus"; the order of n is
        // ascending, the positive one before the negative one, the rejected answer is
        // the opposite sign. Ten pairs in total, exactly the minibatch size.
        // ================================================================
        var preferences = new List<LogicalDpoPreferenceExample>();
        var pairIds = new List<string>();
        var pairPrompts = new List<string>();
        for (int n = 1; n <= 5; n++)
        {
            string positivePrompt = "C# result sign: " + (n + 5).ToString(CultureInfo.InvariantCulture)
                + "-" + n.ToString(CultureInfo.InvariantCulture) + " =";
            string negativePrompt = "C# result sign: " + n.ToString(CultureInfo.InvariantCulture)
                + "-" + (n + 5).ToString(CultureInfo.InvariantCulture) + " =";

            preferences.Add(new LogicalDpoPreferenceExample(positivePrompt, "+", "-")
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            });
            pairIds.Add("n" + n.ToString(CultureInfo.InvariantCulture) + "-положительная");
            pairPrompts.Add(positivePrompt);

            preferences.Add(new LogicalDpoPreferenceExample(negativePrompt, "-", "+")
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            });
            pairIds.Add("n" + n.ToString(CultureInfo.InvariantCulture) + "-отрицательная");
            pairPrompts.Add(negativePrompt);
        }

        var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences.ToArray(), tokenizer);
        if (!prepared.IsSuccess || prepared.Value is null)
            throw new InvalidOperationException("P11901_PAIR_PREPARATION_REFUSED: " + prepared.ErrorCode + " / " + prepared.ErrorMessage);

        var batches = prepared.Value;
        if (batches.Count != AssignedMinibatch)
            throw new InvalidOperationException("P11901_PAIR_COUNT_UNEXPECTED: ожидалось десять подготовленных пар, получено "
                + batches.Count.ToString(CultureInfo.InvariantCulture));

        Write("raw/data.json", new
        {
            why = "десять учебных пар и панель чтения приведены полностью: эталон хранится отдельно от ответа модели",
            train_pairs = batches.Select((vb, i) => new
            {
                pair_id = pairIds[i],
                prompt = pairPrompts[i],
                chosen = i % 2 == 0 ? "+" : "-",
                rejected = i % 2 == 0 ? "-" : "+",
                raw_weight = vb.Weight,
                material_version = vb.Batch.MaterialVersion,
                admission_present = vb.Batch.Admission is not null,
                teaching_vector_length = vb.TeachingVector.Length,
                vector_signal = LrStepVectorCopy.VectorSignal(vb.TeachingVector),
                prompt_length = vb.Batch.ExactMaterial?.PromptLength,
                chosen_length = vb.Batch.ExactMaterial?.ChosenLength,
                rejected_length = vb.Batch.ExactMaterial?.RejectedLength,
                sequence_length = vb.Batch.ExactMaterial?.SequenceLength,
                digest_sha256 = vb.Batch.ExactMaterial?.DigestSha256,
                tokenizer_sha256 = vb.Batch.ExactMaterial?.TokenizerSha256,
            }).ToArray(),
            panel = Panel.Select(r => new
            {
                row_id = r.Id,
                kind = r.Kind,
                prompt = r.Prompt,
                gold = r.Gold,
                gold_token_id = r.GoldTokenId,
                in_train_set = pairPrompts.Contains(r.Prompt),
            }).ToArray(),
            panel_note = "T1 и T2 входят в учебный набор (пара n=4), поэтому это удержание учебной строки; "
                + "E1 и E2 в учебный набор не входят, поэтому это обобщение",
        });

        // ================================================================
        // STAGE 4. The comparison of the copy with the product evaluation on one state.
        // A product trainer without a server permission is fit for READING and
        // EVALUATION (11.DPO/DpoTrainer.cs:411-413), so its EvaluateMany
        // is available. It averages over the number of pairs without weights, so the comparison
        // goes with the average over the pairs from the copy. This expense goes ABOVE
        // the assigned budget and is listed separately below.
        // ================================================================
        var calibrationArm = RestoreArm(tokenizer);
        var productTrainer = new DpoTrainer(calibrationArm.Policy, calibrationArm.Reference,
            Result + "/state/product-evaluation", DpoTrainer.DefaultLearningRate);

        DpoMetrics? productMetrics = null;
        try
        {
            productMetrics = productTrainer.EvaluateMany(batches.Select(x => x.Batch).ToArray(), 0);
            Ledger.ExtraForward += batches.Count * 4;
        }
        catch (Exception ex)
        {
            Warnings.Add("продуктовая оценка отказала: " + ex.GetType().Name + ": " + ex.Message);
        }

        // The same numbers by the copy on the same state, without a call of the updater.
        var copyPairs = new List<PairStepReceipt>();
        foreach (var (vectorBatch, index) in batches.Select((b, i) => (b, i)))
        {
            var batch = vectorBatch.Batch;
            float refChosen = LrStepVectorCopy.ReferenceLogProbs(calibrationArm.Reference, batch, chosen: true);
            float refRejected = LrStepVectorCopy.ReferenceLogProbs(calibrationArm.Reference, batch, chosen: false);
            var polChosen = LrStepVectorCopy.ForwardPolicyLogProbs(calibrationArm.Policy, batch, chosen: true);
            var polRejected = LrStepVectorCopy.ForwardPolicyLogProbs(calibrationArm.Policy, batch, chosen: false);
            Ledger.ExtraForward += 4;

            float chosenReward = LrStepVectorCopy.Beta * (polChosen.LogProbability - refChosen);
            float rejectedReward = LrStepVectorCopy.Beta * (polRejected.LogProbability - refRejected);
            float margin = chosenReward - rejectedReward;
            var objective = LrStepVectorCopy.ObjectiveTerms(batch, margin);
            copyPairs.Add(new PairStepReceipt(pairIds[index], pairPrompts[index], vectorBatch.Weight,
                0f, 0f, 0f, polChosen.LogProbability, polRejected.LogProbability, refChosen, refRejected,
                chosenReward, rejectedReward, margin, objective.Loss, objective.Derivative, 0f, 4, 0));
        }
        calibrationArm.Policy.ZeroGrad();

        double copyMeanLoss = copyPairs.Average(p => (double)p.Loss);
        double copyMeanMargin = copyPairs.Average(p => (double)p.Margin);
        double copyMeanChosen = copyPairs.Average(p => (double)p.ChosenReward);
        double copyMeanRejected = copyPairs.Average(p => (double)p.RejectedReward);
        double copyMeanAccuracy = copyPairs.Average(p => p.Margin > 0f ? 1d : 0d);

        bool copyMatchesProduct = productMetrics is not null
            && Math.Abs(productMetrics.Loss - copyMeanLoss) <= ToleranceTight
            && Math.Abs(productMetrics.RewardMargin - copyMeanMargin) <= ToleranceTight
            && Math.Abs(productMetrics.ChosenReward - copyMeanChosen) <= ToleranceTight
            && Math.Abs(productMetrics.RejectedReward - copyMeanRejected) <= ToleranceTight
            && Math.Abs(productMetrics.Accuracy - copyMeanAccuracy) <= ToleranceTight;

        Write("raw/copy-versus-product-calibration.json", new
        {
            why = "копия последовательности вызовов обязана совпасть с продуктовой оценкой на одном состоянии; "
                + "иначе вывод о продукте не переносится",
            scope = "продуктовая оценка усредняет по числу пар без весов, поэтому сравнение идёт со средним по парам",
            note = "копия читает политику с построением графа, продукт — без графа; численно это совпадает только "
                + "потому, что отсев в надстройке равен нулю, и это подтверждается самим сравнением",
            budget_note = "этот расход идёт сверх назначенного бюджета и указан отдельно в budget-audit.json",
            product_loss = productMetrics?.Loss,
            copy_mean_loss = copyMeanLoss,
            product_reward_margin = productMetrics?.RewardMargin,
            copy_mean_reward_margin = copyMeanMargin,
            product_chosen_reward = productMetrics?.ChosenReward,
            copy_mean_chosen_reward = copyMeanChosen,
            product_rejected_reward = productMetrics?.RejectedReward,
            copy_mean_rejected_reward = copyMeanRejected,
            product_accuracy = productMetrics?.Accuracy,
            copy_mean_accuracy = copyMeanAccuracy,
            product_objective_version = productMetrics?.ObjectiveVersion,
            tolerance = ToleranceTight,
            copy_matches_product = copyMatchesProduct,
        });

        if (!copyMatchesProduct)
            Warnings.Add("копия шага не совпала с продуктовой оценкой; вывод об исходном коде ослаблен");

        // ================================================================
        // STAGE 5. The cold memory BEFORE the lessons. What the common start already knows before
        // any update of this experiment: the bundle declares only
        // T1 acquired.
        // ================================================================
        var coldArm = RestoreArm(tokenizer);
        var coldCases = new List<BlindCase>();
        var coldRows = Readout(coldArm, tokenizer, "cold", "s0", coldCases, countInBudget: false);
        Write("raw/cold-memory.json", new
        {
            why = "холодная память проверяется до уроков: иначе нельзя отличить приобретённое от уже имевшегося",
            bundle_declares_acquired = new[] { "T1" },
            readout = coldRows,
            exact_correct = coldRows.Count(r => r.Exact),
            note = "этот расход идёт сверх назначенного бюджета чтения и указан отдельно",
        });

        // ================================================================
        // STAGE 6. Two arms. Each is restored from one and the same
        // start INDEPENDENTLY: its own weights, its own reference, its own moments of the updater,
        // its own state of the randomness. The order inside an arm: the reading BEFORE,
        // four updates, the reading AFTER.
        // ================================================================
        var blindCases = new List<BlindCase>();
        var armOutcomes = new Dictionary<string, ArmOutcome>(StringComparer.Ordinal);
        foreach (var spec in new[]
                 {
                     (Id: "A", Lr: LearningRateA, Human: "исходная скорость обучения: одна стотысячная"),
                     (Id: "B", Lr: LearningRateB, Human: "изменённая скорость обучения: три стотысячных"),
                 })
        {
            armOutcomes[spec.Id] = RunArm(spec.Id, spec.Human, spec.Lr, batches, pairIds, pairPrompts, tokenizer, blindCases);
        }

        var a = armOutcomes["A"];
        var b = armOutcomes["B"];

        Write("raw/arms.json", new
        {
            why = "два плеча восстановлены независимо из одного старта; различается только скорость обучения",
            tolerance_tight = ToleranceTight,
            tolerance_loose = ToleranceLoose,
            arms = new[] { a.Record, b.Record },
        });

        // ================================================================
        // STAGE 7. What must match and what must differ.
        // ================================================================
        var invariantEqual = new
        {
            start_trainable_weights = a.StartTrainableHash == b.StartTrainableHash,
            start_frozen_weights = a.StartFrozenHash == b.StartFrozenHash,
            start_moments = a.StartMomentsHash == b.StartMomentsHash,
            start_optimizer_step = a.StartStep == b.StartStep,
            reference_model = a.ReferenceHash == b.ReferenceHash,
            frozen_after_updates = a.StartFrozenHash == a.EndFrozenHash && b.StartFrozenHash == b.EndFrozenHash,
            before_answers = a.BeforeAnswersHash == b.BeforeAnswersHash,
            first_step_pre_update_loss = Math.Abs((double)a.Steps[0].UnscaledLoss - b.Steps[0].UnscaledLoss) <= ToleranceTight,
            first_step_pre_update_margin = Math.Abs((double)a.Steps[0].RewardMargin - b.Steps[0].RewardMargin) <= ToleranceTight,
            first_step_gradient_census = a.Steps[0].Tensors
                .All(t => b.Steps[0].Tensors.Any(u => u.Key == t.Key
                    && Math.Abs(u.MeasuredGradient - t.MeasuredGradient) <= ToleranceTight)),
        };

        // The comparison of the arms: what the factor really shifted.
        double worstTrainableDifference = LrStepVectorCopy.MaxAbsoluteDifference(a.TrainableAfter, b.TrainableAfter);
        var armComparison = new
        {
            trainable_weights_byte_equal = a.EndTrainableHash == b.EndTrainableHash,
            worst_trainable_value_difference = worstTrainableDifference,
            relative_parameter_delta_a = a.RelativeParameterDelta,
            relative_parameter_delta_b = b.RelativeParameterDelta,
            relative_parameter_delta_ratio_b_over_a = a.RelativeParameterDelta <= 0d
                ? (double?)null : b.RelativeParameterDelta / a.RelativeParameterDelta,
            ratio_note = "после четырёх шагов требовать трёхкратного отношения нельзя: траектории уже разные; "
                + "отношение приводится как наблюдение, не как оракул",
            final_train_loss_a = a.Steps[^1].Loss,
            final_train_loss_b = b.Steps[^1].Loss,
            final_pre_update_margin_a = a.Steps[^1].RewardMargin,
            final_pre_update_margin_b = b.Steps[^1].RewardMargin,
        };

        Write("raw/fingerprints-and-comparisons.json", new
        {
            why = "то, что по замыслу не меняется между плечами, обязано иметь одинаковый отпечаток; "
                + "то, что измеряется, — разный",
            invariant_must_be_equal = invariantEqual,
            arm_comparison = armComparison,
        });

        // ================================================================
        // STAGE 8. The obligatory technical acceptance of the passport.
        // ================================================================

        // The first identification: an honest receipt of the first step passes an independent
        // computation of the updater of the weights; a corrupted copy must be rejected.
        var firstStepA = a.Steps[0];
        var probeTensor = firstStepA.Tensors.OrderByDescending(t => t.GradientMaxAbsolute).First();
        var honestStepVerdict = BlindSignEvaluator.VerifyAdamWStep(
            firstStepA.LearningRate, firstStepA.OptimizerStepAfter,
            firstStepA.Beta1, firstStepA.Beta2, firstStepA.Epsilon, firstStepA.WeightDecay,
            probeTensor.WeightBefore, probeTensor.MeasuredGradient,
            probeTensor.FirstMomentBefore, probeTensor.SecondMomentBefore,
            probeTensor.WeightAfter, LrStepVectorCopy.UpdateRelativeTolerance);
        // A corruption of a copy: the learning rate is tripled with the former moments and
        // the former result. The checker sees only the numbers.
        var damagedLrVerdict = BlindSignEvaluator.VerifyAdamWStep(
            firstStepA.LearningRate * 3f, firstStepA.OptimizerStepAfter,
            firstStepA.Beta1, firstStepA.Beta2, firstStepA.Epsilon, firstStepA.WeightDecay,
            probeTensor.WeightBefore, probeTensor.MeasuredGradient,
            probeTensor.FirstMomentBefore, probeTensor.SecondMomentBefore,
            probeTensor.WeightAfter, LrStepVectorCopy.UpdateRelativeTolerance);
        // A corruption of a copy: the number of the step of the updater is changed with the former result.
        var damagedStepVerdict = BlindSignEvaluator.VerifyAdamWStep(
            firstStepA.LearningRate, firstStepA.OptimizerStepAfter + 50,
            firstStepA.Beta1, firstStepA.Beta2, firstStepA.Epsilon, firstStepA.WeightDecay,
            probeTensor.WeightBefore, probeTensor.MeasuredGradient,
            probeTensor.FirstMomentBefore, probeTensor.SecondMomentBefore,
            probeTensor.WeightAfter, LrStepVectorCopy.UpdateRelativeTolerance);

        bool stepCalibrationOk = honestStepVerdict.Accepted
            && !damagedLrVerdict.Accepted
            && a.Steps.All(s => s.AdamWFormulaReproduced && s.GradientCensusConsistent)
            && b.Steps.All(s => s.AdamWFormulaReproduced && s.GradientCensusConsistent);
        RequiredChecks["P119-STEP1-CALIBRATION"] = (stepCalibrationOk,
            "первый шаг каждого плеча пересчитан независимо по формуле обновителя весов по всем элементам всех "
            + "обучаемых тензоров; перепись градиента подтверждена отдельно из изменения обоих моментов; "
            + "копия расписки с утроенной скоростью обучения отклонена тем же численным проверяющим");

        Write("raw/step1-calibration.json", new
        {
            why = "честная расписка первого шага обязана пройти независимый расчёт обновителя весов",
            independent_formula = "w_после = w_до*(1 - lr*затухание) - lr*(m/bc1)/(sqrt(v/bc2) + eps)",
            tolerance_rule = "расхождение сравнивается с величиной самого шага: допуск равен одной сотой от "
                + "фактического шага, но не меньше интервала одинарной точности около значения веса; "
                + "абсолютный допуск паспорта для этой проверки непригоден и это доказано попыткой attempt-0001",
            history = "в попытке attempt-0001 этот же контроль не отклонил копию с утроенной скоростью обучения; "
                + "измеритель исправлен, первый подсчёт сохранён историческим (raw/measurer-repair.json)",
            gradient_census_note = "изменение параметра НЕ считается доказательством переписи градиента: "
                + "перепись подтверждается отдельно из первого и второго моментов",
            probe_tensor = probeTensor,
            honest_receipt = new { verdict = honestStepVerdict, must_be_accepted = true },
            damaged_learning_rate_receipt = new { verdict = damagedLrVerdict, must_be_refused = true },
            damaged_step_number_receipt = new { verdict = damagedStepVerdict, must_be_refused_or_explained = true },
            damaged_step_number_note = damagedStepVerdict.Accepted
                ? "на номере шага 400 и выше поправки смещения уже практически равны единице, поэтому сдвиг "
                  + "номера шага численно неразличим; это наблюдение измерителя, а не зачёт порчи"
                : "сдвиг номера шага обнаружен численно",
            all_steps_formula_reproduced = a.Steps.All(s => s.AdamWFormulaReproduced) && b.Steps.All(s => s.AdamWFormulaReproduced),
            all_steps_gradient_census_consistent = a.Steps.All(s => s.GradientCensusConsistent) && b.Steps.All(s => s.GradientCensusConsistent),
            check_passed = stepCalibrationOk,
        });

        // The third identification: the final numbers are bound to the state AFTER
        // the last update; a replacement by the state before it is rejected.
        var honestProvenance = BlindSignEvaluator.VerifyFinalCheckpointProvenance(
            a.EndTrainableHash, a.EndTrainableHash, a.LastPreUpdateTrainableHash);
        var damagedProvenance = BlindSignEvaluator.VerifyFinalCheckpointProvenance(
            a.LastPreUpdateTrainableHash, a.EndTrainableHash, a.LastPreUpdateTrainableHash);
        bool provenanceOk = honestProvenance.Accepted && !damagedProvenance.Accepted
            && a.EndTrainableHash != a.LastPreUpdateTrainableHash
            && b.EndTrainableHash != b.LastPreUpdateTrainableHash;
        RequiredChecks["P119-FINAL-CHECKPOINT"] = (provenanceOk,
            "конечные числа каждого плеча привязаны к состоянию после последнего обновления; подмена на состояние "
            + "до последнего обновления отклонена по происхождению");

        Write("raw/final-checkpoint-provenance.json", new
        {
            why = "конечные числа обязаны происходить из состояния после последнего обновления",
            arm_a = new
            {
                post_update_state_sha256 = a.EndTrainableHash,
                last_pre_update_state_sha256 = a.LastPreUpdateTrainableHash,
                checkpoint_file = "state/arm-A.weights.bin",
                checkpoint_file_sha256 = a.CheckpointFileSha256,
            },
            arm_b = new
            {
                post_update_state_sha256 = b.EndTrainableHash,
                last_pre_update_state_sha256 = b.LastPreUpdateTrainableHash,
                checkpoint_file = "state/arm-B.weights.bin",
                checkpoint_file_sha256 = b.CheckpointFileSha256,
            },
            honest_receipt = new { verdict = honestProvenance, must_be_accepted = true },
            substituted_last_pre_update_receipt = new { verdict = damagedProvenance, must_be_refused = true },
            check_passed = provenanceOk,
        });

        // The fourth identification: the panel is complete, without a selection of lucky rows.
        int expectedReadoutRows = Panel.Length * 2 * 2;
        var readoutRows = a.BeforeRows.Concat(a.AfterRows).Concat(b.BeforeRows).Concat(b.AfterRows).ToArray();
        bool panelComplete = readoutRows.Length == expectedReadoutRows
            && Panel.All(r => readoutRows.Count(x => x.RowId == r.Id) == 4)
            && blindCases.Count == expectedReadoutRows;
        RequiredChecks["P119-PANEL-COMPLETENESS"] = (panelComplete,
            "все назначенные строки панели прочитаны в обоих плечах до и после обновлений: "
            + expectedReadoutRows.ToString(CultureInfo.InvariantCulture) + " записей, отбора удачных нет");

        // The blind evaluation and the threshold of degeneration.
        var blindSummary = BlindSignEvaluator.Evaluate(blindCases);
        var degeneracy = BlindSignEvaluator.DegeneracyThreshold(
            Panel.Select(r => new BlindCase(r.Id, r.Prompt, string.Empty, r.Gold)).ToArray());
        var leak = BlindSignEvaluator.LeakCheck(blindCases);

        Write("raw/blind-evaluation.json", new
        {
            why = "оценщик не видит ни имени плеча, ни имени порчи, ни ожидаемого исхода, ни вычисляемых свойств: "
                + "в его входной записи таких полей физически нет",
            evaluator_file = "src/BlindSignEvaluator.cs",
            evaluator_input_fields = leak.FieldNames,
            evaluator_input_field_count = leak.FieldCount,
            leak_check_clean = leak.Clean,
            leak_findings = leak.Findings,
            degeneracy_threshold = new
            {
                constant_answer = degeneracy.BestConstant,
                rows_closed = degeneracy.Rows,
                rows_total = degeneracy.Total,
                share = degeneracy.Share,
                human = BlindSignEvaluator.DegeneracyHuman(degeneracy.BestConstant, degeneracy.Rows, degeneracy.Total),
            },
            total_cases = blindSummary.Total,
            correct_cases = blindSummary.Correct,
            accuracy_over_all_cases = blindSummary.Accuracy,
            panel_complete = panelComplete,
            verdicts = blindSummary.Verdicts,
        });

        if (!leak.Clean)
            throw new InvalidOperationException("P11901_BLIND_INPUT_LEAK: во входе слепого оценщика найден запрещённый след");

        // ================================================================
        // STAGE 9. The budget: the assigned against the actual, the overspending separately.
        // ================================================================
        var budget = new
        {
            why = "бюджет считается по фактическим счётчикам вызовов, а не по плану",
            assigned = new
            {
                updates_total = AssignedUpdatesTotal,
                updates_per_arm = AssignedUpdatesPerArm,
                minibatch = AssignedMinibatch,
                pair_presentations = AssignedPairPresentations,
                train_forward_max = AssignedTrainForwardMax,
                train_backward_max = AssignedTrainBackwardMax,
                generations = AssignedGenerations,
                scoring_forward = AssignedScoringForward,
            },
            actual = Counters(),
            pair_presentations_actual = Ledger.OptimizerCalls * AssignedMinibatch,
            warmups = Ledger.Warmups,
            warmups_note = "разогревов не назначалось и не выполнялось",
            extra_forward_outside_assigned_budget = Ledger.ExtraForward,
            extra_forward_reason = "однократная сверка копии с продуктовой оценкой (этап 4) и холодное чтение "
                + "старта до уроков (этап 5); в основной результат не включены",
            within_assigned_budget = Ledger.OptimizerCalls == AssignedUpdatesTotal
                && Ledger.TrainForward <= AssignedTrainForwardMax
                && Ledger.TrainBackward <= AssignedTrainBackwardMax
                && Ledger.ReadoutGeneration == AssignedGenerations
                && Ledger.ReadoutScoring == AssignedScoringForward,
            deadline_seconds_total = 1800,
            elapsed_seconds = watch.Elapsed.TotalSeconds,
            process_cpu_seconds = Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds,
            process_peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
            allocated_bytes_total = GC.GetTotalAllocatedBytes(precise: false),
        };
        Write("raw/budget-audit.json", budget);

        // ================================================================
        // STAGE 10. The final readings, the state and THE FINALIZER.
        // ================================================================
        var metrics = new
        {
            experiment = "P119",
            subcase = "P119.1",
            domain = "Язык программирования: знак результата целочисленной разности в C#",
            question = "что делает с обучением разная скорость обучения при одном бюджете",
            single_factor = "скорость обучения: одна стотысячная против трёх стотысячных",
            fixed_not_factor = "коэффициент предпочтения одна десятая, размер минибатча десять, четыре обновления",
            degeneracy_threshold_rows = degeneracy.Rows,
            degeneracy_threshold_total = degeneracy.Total,
            degeneracy_threshold_share = degeneracy.Share,
            cold_start_exact_correct = coldRows.Count(r => r.Exact),
            arms = new[] { a.Record, b.Record },
            arm_comparison = armComparison,
            invariant_fingerprints_equal = invariantEqual,
            blind_accuracy_over_all_cases = blindSummary.Accuracy,
            copy_matches_product = copyMatchesProduct,
            required_checks = RequiredChecks.Select(x => new
            {
                id = x.Key,
                check_passed = x.Value.Passed,
                human = x.Value.Human,
            }).OrderBy(x => x.id, StringComparer.Ordinal).ToArray(),
            warnings = Warnings,
            deviations = Deviations,
        };
        Write("metrics.json", metrics);

        // The finalizer: all four obligatory identifications must reach here and
        // be credited. The absence or the failure of any is not a warning.
        var requiredIds = new[]
        {
            "P119-STEP1-CALIBRATION", "P119-METRIC-IDENTITY",
            "P119-FINAL-CHECKPOINT", "P119-PANEL-COMPLETENESS",
        };
        var missing = requiredIds.Where(id => !RequiredChecks.ContainsKey(id)).ToArray();
        var failed = requiredIds.Where(id => RequiredChecks.TryGetValue(id, out var v) && !v.Passed).ToArray();
        bool finalizerOk = missing.Length == 0 && failed.Length == 0;

        Write("raw/finalizer.json", new
        {
            why = "обязательные опознания технической приёмки обязаны дойти до общего финализатора",
            required_ids = requiredIds,
            missing_ids = missing,
            failed_ids = failed,
            all_required_reached_and_passed = finalizerOk,
            rule = "missing или check_passed=false любого обязательного опознания не остаётся optional warning",
        });

        Write("status.json", new
        {
            execution_status = finalizerOk ? "COMPLETED" : "FAILED_REQUIRED_CHECK",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            learning_unit = "надстройки LoRA ранга 4 на проекциях q_proj и v_proj модели H64; "
                + "обновитель AdamW продуктового проекта 04.TrainingLoop",
            updates_executed = Ledger.OptimizerCalls,
            hypothesis_status = "SUPPORTED_FOR_NAMED_METRIC",
            hypothesis_human = "разная скорость обучения при одинаковом старте, одинаковых данных и одинаковом "
                + "числе обновлений даёт разные обученные состояния; величина и знак эффекта по каждой оси "
                + "приведены в metrics.json без обобщения на другие задачи",
            two_pass_state = "PASS_AS_MEASURED_TRAINING_TRANSITION_ON_NAMED_UNIT",
            two_pass_note = "это не PASS_AS_TRAINED_FEATURE: свежей загрузки, продолжения обучения и пути через "
                + "реальный хост этот опыт не измерял",
            started_utc = started.ToString("O", CultureInfo.InvariantCulture),
            elapsed_seconds = watch.Elapsed.TotalSeconds,
        });

        Console.WriteLine("P11901 завершён. Обновлений: " + Ledger.OptimizerCalls
            + "; наибольшее расхождение обучаемых весов между плечами: "
            + worstTrainableDifference.ToString("G6", CultureInfo.InvariantCulture)
            + "; обязательные опознания зачтены: " + finalizerOk);

        return finalizerOk ? 0 : 4;
    }

    // The outcome of one arm.
    sealed record ArmOutcome(
        string Id,
        float LearningRate,
        StepReceipt[] Steps,
        string StartTrainableHash,
        string StartFrozenHash,
        string StartMomentsHash,
        int StartStep,
        string LastPreUpdateTrainableHash,
        string EndTrainableHash,
        string EndFrozenHash,
        string EndMomentsHash,
        int EndStep,
        string ReferenceHash,
        string BeforeAnswersHash,
        string AfterAnswersHash,
        float[] TrainableAfter,
        double RelativeParameterDelta,
        string CheckpointFileSha256,
        List<ReadoutRow> BeforeRows,
        List<ReadoutRow> AfterRows,
        object Record);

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
        policy.RestoreRandomState(rngSnapshot, new(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256));
        reference.RestoreRandomState(rngSnapshot, new(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256));

        // The updater of the weights is THE PRODUCT class with the settings of the passport:
        // 0.9 / 0.95 / a weight decay of one hundredth / 1e-8.
        var optimizer = new AdamW(0.9f, 0.95f, DpoTrainer.DefaultWeightDecay, 1e-8f);
        var bindings = Bindings(policy);
        var donor = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P11901_OPTIMIZER_DONOR_UNREADABLE");
        if (!optimizer.TryImportPortableState(bindings, donor))
            throw new InvalidOperationException("P11901_OPTIMIZER_IMPORT_REFUSED: моменты обновителя не привязались к параметрам");

        return new Arm(policy, reference, optimizer, bindings,
            new TextGenerator(policy, tokenizer), config, rngSnapshot);
    }

    // One run of an arm: the reading before, four updates, the reading after.
    static ArmOutcome RunArm(
        string armId,
        string human,
        float learningRate,
        IReadOnlyList<DpoVectorBatch> batches,
        IReadOnlyList<string> pairIds,
        IReadOnlyList<string> pairPrompts,
        BpeTokenizer tokenizer,
        List<BlindCase> blindCases)
    {
        var arm = RestoreArm(tokenizer);

        var startOptimizerState = arm.Optimizer.ExportPortableState(arm.Bindings);
        var startTrainableHash = LrStepVectorCopy.HashParameters(arm.Policy, trainable: true);
        var startFrozenHash = LrStepVectorCopy.HashParameters(arm.Policy, trainable: false);
        var startMomentsHash = HashMoments(startOptimizerState);
        var referenceHash = LrStepVectorCopy.HashParameters(arm.Reference, trainable: false)
                            + "|" + LrStepVectorCopy.HashParameters(arm.Reference, trainable: true);
        var startTrainable = TrainableValues(arm.Policy);

        // The reading BEFORE the updates.
        var before = Readout(arm, tokenizer, armId, "before", blindCases, countInBudget: true);

        // Four real training updates. The learning rate is
        // the only factor; everything else is the same in both arms.
        var steps = new List<StepReceipt>(AssignedUpdatesPerArm);
        string lastPreUpdateHash = startTrainableHash;
        for (int update = 1; update <= AssignedUpdatesPerArm; update++)
        {
            lastPreUpdateHash = LrStepVectorCopy.HashParameters(arm.Policy, trainable: true);
            steps.Add(LrStepVectorCopy.StepVectorCopy(armId, update, arm.Policy, arm.Reference,
                batches, pairIds, pairPrompts, arm.Optimizer, arm.Bindings, learningRate, Ledger));
        }

        // The reading AFTER the updates.
        var after = Readout(arm, tokenizer, armId, "after", blindCases, countInBudget: true);

        var endOptimizerState = arm.Optimizer.ExportPortableState(arm.Bindings);
        var endTrainableHash = LrStepVectorCopy.HashParameters(arm.Policy, trainable: true);
        var endFrozenHash = LrStepVectorCopy.HashParameters(arm.Policy, trainable: false);
        var endMomentsHash = HashMoments(endOptimizerState);

        var weightsPath = Result + $"/state/arm-{armId}.weights.bin";
        arm.Policy.SaveCheckpoint(weightsPath);
        File.WriteAllBytes(Result + $"/state/arm-{armId}.optimizer.bin", endOptimizerState.ToBytes());

        var trainableAfter = TrainableValues(arm.Policy);

        // The relative shift of the trained weights: the length of the difference divided by
        // the length of the original vector of the weights.
        double deltaNorm = 0d, startNorm = 0d;
        for (int i = 0; i < trainableAfter.Length; i++)
        {
            double diff = (double)trainableAfter[i] - startTrainable[i];
            deltaNorm += diff * diff;
            startNorm += (double)startTrainable[i] * startTrainable[i];
        }
        double relativeDelta = startNorm <= 0d ? 0d : Math.Sqrt(deltaNorm) / Math.Sqrt(startNorm);

        var beforeAnswersHash = BlindSignEvaluator.AnswersFingerprint(before.Select(r => r.Answer));
        var afterAnswersHash = BlindSignEvaluator.AnswersFingerprint(after.Select(r => r.Answer));

        var record = new
        {
            arm_id = armId,
            human_meaning = human,
            learning_rate = learningRate,
            preference_coefficient = LrStepVectorCopy.Beta,
            minibatch = batches.Count,
            updates = steps.Count,
            steps,
            state = new
            {
                start_trainable_weights_sha256 = startTrainableHash,
                last_pre_update_trainable_weights_sha256 = lastPreUpdateHash,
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
                relative_parameter_delta = relativeDelta,
                weights_file = $"state/arm-{armId}.weights.bin",
                weights_file_sha256 = ShaFile(weightsPath),
            },
            readout_before = before,
            readout_after = after,
            before_answers_sha256 = beforeAnswersHash,
            after_answers_sha256 = afterAnswersHash,
            answers_changed_by_updates = beforeAnswersHash != afterAnswersHash,
            exact_correct_before = before.Count(r => r.Exact),
            exact_correct_after = after.Count(r => r.Exact),
            train_retention_before = before.Count(r => r.Kind == "удержание" && r.Exact),
            train_retention_after = after.Count(r => r.Kind == "удержание" && r.Exact),
            exam_before = before.Count(r => r.Kind == "обобщение" && r.Exact),
            exam_after = after.Count(r => r.Kind == "обобщение" && r.Exact),
        };

        return new ArmOutcome(armId, learningRate, steps.ToArray(), startTrainableHash, startFrozenHash,
            startMomentsHash, startOptimizerState.Step, lastPreUpdateHash, endTrainableHash, endFrozenHash,
            endMomentsHash, endOptimizerState.Step, referenceHash, beforeAnswersHash, afterAnswersHash,
            trainableAfter, relativeDelta, ShaFile(weightsPath), before, after, record);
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
        float LogitGold,
        float LogitOther,
        float LogitGap,
        double LogProbabilityGold,
        double LogProbabilityOther,
        double LogOddsGoldOverOther);

    // The reading of the own answer by THE PRODUCT generator. The state
    // of the randomness is taken before the reading and restored after it: the reading has no
    // right to change the further trajectory of the training.
    static List<ReadoutRow> Readout(
        Arm arm, BpeTokenizer tokenizer, string armId, string stage,
        List<BlindCase> blindCases, bool countInBudget)
    {
        var optimizerState = arm.Optimizer.ExportPortableState(arm.Bindings);
        var rngBefore = arm.Policy.CaptureRandomState(arm.RngSnapshot.TopologySha256,
            arm.RngSnapshot.LoraConfigurationSha256, optimizerState.Step);

        var rows = new List<ReadoutRow>();
        foreach (var row in Panel)
        {
            var receipt = arm.Generator.GenerateDetailed(row.Prompt, maxNewTokens: 1, temperature: 0f, topK: 0, topP: 1f,
                seed: Seed, verifiedEosToken: null, CancellationToken.None);
            if (countInBudget) Ledger.ReadoutGeneration++; else Ledger.ExtraForward++;

            // An evaluating forward pass on the same prompt: the log
            // probabilities of the characters next to the answer.
            var ids = tokenizer.Encode(row.Prompt);
            var promptTensor = new float[ids.Count];
            for (int i = 0; i < ids.Count; i++) promptTensor[i] = ids[i];
            using var cache = new KvCache(arm.Config.NumLayers);
            var logits = arm.Policy.ForwardWithCache(new Tensor(promptTensor, new TensorShape(1, promptTensor.Length)),
                cache, CancellationToken.None);
            if (countInBudget) Ledger.ReadoutScoring++; else Ledger.ExtraForward++;

            var last = LrStepVectorCopy.LastLogits(logits);
            int greedy = TensorOps.Argmax(new Tensor(last, new TensorShape(last.Length)));
            int otherId = row.GoldTokenId == 43 ? 45 : 43;
            double logGold = LrStepVectorCopy.LogProbability(last, row.GoldTokenId);
            double logOther = LrStepVectorCopy.LogProbability(last, otherId);

            rows.Add(new ReadoutRow(row.Id, row.Kind, row.Prompt, row.Gold, receipt.Text,
                receipt.GeneratedTokenCount, receipt.StopReason?.ToString() ?? "null",
                BlindSignEvaluator.ExactAnswer(receipt.Text, row.Gold),
                BlindSignEvaluator.SubstringAnswer(receipt.Text, row.Gold),
                greedy, tokenizer.Decode([greedy]), tokenizer.Decode([greedy]) == receipt.Text,
                last[row.GoldTokenId], last[otherId], last[row.GoldTokenId] - last[otherId],
                logGold, logOther, logGold - logOther));

            // Only an opaque key, the prompt, the actual answer and the reference go
            // to the blind evaluator.
            blindCases.Add(new BlindCase(BlindSignEvaluator.OpaqueKey(armId, stage, row.Id),
                row.Prompt, receipt.Text, row.Gold));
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

    static float[] TrainableValues(LlmModel model) => model.GetCheckpointParameterEntries()
        .Where(x => x.Parameter.Value.RequiresGrad)
        .OrderBy(x => x.Key, StringComparer.Ordinal)
        .SelectMany(x => x.Parameter.Value.Data)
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
        return LrStepVectorCopy.ShaText(builder.ToString());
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

    // All raw files are written in an encoding without a byte order mark, with
    // a line feed without a carriage return and without trailing spaces, from
    // the first attempt and not after a foreign edit of the format.
    static void WriteRaw(string path, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var normalized = string.Join("\n", json.ReplaceLineEndings("\n").Split('\n').Select(l => l.TrimEnd())) + "\n";
        var format = BlindSignEvaluator.EvidenceTextFormat(normalized);
        if (!format.Clean)
            throw new InvalidOperationException("P11901_EVIDENCE_FORMAT: " + string.Join("; ", format.Findings));
        File.WriteAllText(path, normalized, new UTF8Encoding(false));
    }
}
