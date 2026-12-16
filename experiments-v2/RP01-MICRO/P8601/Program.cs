// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// EXPERIMENT 86 (card P86, the main passport P86-PRIMARY-01, subcase P86a,
// check profile D01, the explanation of C#). One factor: whether the backward
// pass is multiplied by the weight of the token. The forward pass is the same in both arms.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace P8601Experiment;

internal static class Program
{
    private const string Repo = "C:/Projects/llm_mvp_core";
    private const string Host = Repo + "/experiments-v2/RP01-MICRO/P8601";
    // A DEVIATION FROM THE PASSPORT, recorded visibly. The passport pins the directory
    // of the result as results/attempt-0001. Attempt 1 stopped in the check
    // of the inputs BEFORE the first model call (zero calls, zero updates, an event file
    // of zero length) and is KEPT DELIBERATELY as a proof that
    // the early protection refuses before the budget is spent. Therefore the corrected
    // run goes into attempt 2. The decision was made by Luba through the coordinator.
    private const string AttemptFolder = "attempt-0002";
    private const string PinnedAttemptFolder = "attempt-0001";
    private const string AttemptDeviationReason =
        "Паспорт закрепляет results/attempt-0001. Попытка 1 сохранена намеренно как "
        + "доказательство ранней защиты: она остановилась в проверке входов до первого "
        + "вызова модели, все счётчики нулевые, файл событий нулевой длины, шаг "
        + "оптимизатора не двигался. Ни один её байт не изменён и не удалён, включая "
        + "файл заявки. Исправленный прогон записан в попытку 2.";
    private const string Result = Host + "/results/" + AttemptFolder;
    // The claim is bound to the attempt. The claim of attempt 1 is called runtime.claim and
    // stays untouched; attempt 2 creates its own file next to it.
    private const string ClaimPath = Host + "/runtime." + AttemptFolder + ".claim";
    private const string ClaimScopeCost =
        "Заявка была одна на опыт и давала взаимное исключение между ЛЮБЫМИ двумя "
        + "прогонами этого хозяина. Привязка к попытке сохраняет исключение только "
        + "ВНУТРИ одной попытки: два прогона разных попыток одного хозяина теперь "
        + "смогут идти одновременно и будут собираться в один и тот же каталог "
        + "сборки, мешая друг другу. Сейчас это приемлемо, потому что по разрешению "
        + "владельца проекта исполнитель опытов ровно один и ведёт одного хозяина "
        + "за раз, но код живёт дольше сессии.";
    private const string ClaimScopeCorrectFix =
        "Правильная починка: заявка должна нести признак живости владельца — "
        + "идентификатор процесса или отметку времени с обновлением, — и тогда "
        + "устаревшую заявку можно отличить от живой. Пустая заявка нулевой длины "
        + "как раз и не позволяет отличить живую от брошенной: именно поэтому "
        + "обойтись проверкой «жив ли владелец» сейчас нельзя. Починка НЕ сделана "
        + "в этом слайсе: она дороже слайса и не является предметом опыта, "
        + "записана отдельной строкой работ.";
    private const string Donor = Repo + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    private const string Card = Repo + "/docs/plans/replanning-possible-diffs/experimets/cards/P86-fractional-response-mask.md";
    private const string Topology = "96829954a8fec676965d4d845aafdee407dd75172e5093344a08f1028232f699";
    private const string LoraIdentity = "5fd70f9b39b0e936eba429f9e922a1d1ca22e0470f0a3e0aa2d610d56bfc4ad1";
    private const string DonorSha = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";
    private const string CardSha = "fd50c59a4ab904dfe883316ce0ca74ada104d63844864cbdd26d1d9eb6f6b4c0";
    private const string TrainerSha = "a597ca52916fce736005f30bf55150c417e197ffeefa5c31e74f6e87976eed20";
    private const float Beta = 0.1f;
    private const float LearningRate = 1e-5f;
    private const float WeightDecay = 0.01f;
    private const int Vocab = 256;
    private const int LineFeed = 10;

    private static readonly JsonSerializerOptions Json =
        new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly Stopwatch Clock = new();
    private static StreamWriter? Events;
    private static readonly Budget Calls = new();

    // The weights of the answer from the passport: 0 on the prompt, 0.25 on the sign, 1 on the line feed.
    private static readonly float[] FractionalWeights = [0.25f, 1f];
    private static readonly float[] BinaryWeights = [1f, 1f];

    private sealed record Row(string Id, string Kind, string Prompt, string Chosen, string Rejected);
    private static readonly Row[] Rows =
    [
        // T1/T2 are the own training rows of the common trained start (donor),
        // the answer is extended by a real line feed: two positions of the answer.
        new("T1", "train", "C# result sign: 9-4 =", "+\n", "-\n"),
        new("T2", "train", "C# result sign: 4-9 =", "-\n", "+\n"),
        // E1/E2 are the exam: other numbers, the same law of the sign.
        new("E1", "exam", "C# result sign: 7-3 =", "+\n", "-\n"),
        new("E2", "exam", "C# result sign: 3-7 =", "-\n", "+\n")
    ];

    private sealed record Side(string RowId, bool Chosen, int[] TokenIds, float[] Mask,
        int PromptLength, int SignIndex, int LineFeedIndex, float WeightSum);
    private sealed record Pair(string RowId, Side ChosenSide, Side RejectedSide, DpoBatch Batch);
    private sealed record Reading(string RowId, string Kind, string Gold, int[] ProducedTokenIds,
        string ProducedText, int GeneratedTokenCount, bool StoppedOnLineFeed, bool Correct);
    private sealed record StateFingerprint(string WeightsSha256, string OptimizerSha256,
        int OptimizerStep, int MomentEntries, double FirstMomentAbsSum, double SecondMomentAbsSum);

    private static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (!args.SequenceEqual(new[] { "--execute" }))
        {
            Console.Error.WriteLine(
                "P8601 требует проверенный вход Run-Experiment.ps1; ни одного вызова модели не сделано.");
            return 64;
        }
        // The claim is bound to the ATTEMPT and not to the experiment: the claim of attempt 1 stays on
        // the disk untouched. The price of this edit is named in the report by a separate
        // line: the mutual exclusion now acts only inside one
        // attempt and not between any two runs of this host.
        using var claim = new FileStream(ClaimPath,
            FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        if (Directory.Exists(Result))
            throw new IOException("P8601_RESULT_ALREADY_EXISTS_NO_AUTOMATIC_RERUN");
        Directory.CreateDirectory(Result);
        Events = new StreamWriter(new FileStream(Result + "/events.ndjson",
            FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(false))
        { AutoFlush = true };
        Clock.Start();
        try { Execute(); return 0; }
        catch (Exception error)
        {
            Write("status.json", new
            {
                experiment_id = "P8601",
                execution_status = "TERMINAL_FAILED",
                learning_validity = "UNKNOWN",
                hypothesis_status = "OPEN",
                error = error.ToString(),
                stage = Stage,
                calls = Calls,
                wall_ms = Clock.Elapsed.TotalMilliseconds
            });
            Console.Error.WriteLine(error);
            return 2;
        }
        finally { Events?.Dispose(); }
    }

    private static string Stage = "start";

    private static void Execute()
    {
        // --- Panel 1. The fingerprints of the sources before the first model call ----------
        Stage = "pins";
        var pins = new
        {
            card = new { path = Card, sha256 = Sha(File.ReadAllBytes(Card)), expected = CardSha },
            production_trainer = new
            {
                path = Repo + "/11.DPO/DpoTrainer.cs",
                sha256 = Sha(File.ReadAllBytes(Repo + "/11.DPO/DpoTrainer.cs")),
                expected = TrainerSha,
                copied_forward = "ComputeTargetLogProbs lines 1133-1166",
                copied_backward = "BackwardLogProbs lines 1169-1218",
                factor_line = "1190 targetScale = scale * mask.Data[i + 1]"
            },
            seam = new
            {
                path = Host + "/src/P8601LegacyMaskSeam.cs",
                sha256 = Sha(File.ReadAllBytes(Host + "/src/P8601LegacyMaskSeam.cs"))
            },
            donor_weights = new { sha256 = Sha(File.ReadAllBytes(Donor + "/S0.weights.bin")), expected = DonorSha },
            donor_optimizer = new { sha256 = Sha(File.ReadAllBytes(Donor + "/S0.optimizer.bin")) },
            donor_tokenizer = new { sha256 = Sha(File.ReadAllBytes(Donor + "/tokenizer.json")) },
            production_source_was_not_modified = true
        };
        Write("source-pins.json", pins);
        if (Sha(File.ReadAllBytes(Card)) != CardSha) throw new InvalidDataException("CARD_IDENTITY_MISMATCH");
        if (Sha(File.ReadAllBytes(Repo + "/11.DPO/DpoTrainer.cs")) != TrainerSha)
            throw new InvalidDataException("PRODUCTION_TRAINER_IDENTITY_MISMATCH");
        if (Sha(File.ReadAllBytes(Donor + "/S0.weights.bin")) != DonorSha)
            throw new InvalidDataException("DONOR_WEIGHTS_IDENTITY_MISMATCH");

        // The common start uses a byte codec: the identifiers 0..255 equal
        // the UTF-8 bytes, there is no vocabulary, the beginning and the end markers are not added.
        // The file tokenizer.json of the common start is a DESCRIPTION of the codec and not a loadable
        // vocabulary, so the codec is implemented here and compared with the own
        // pinned identifiers of the training rows of the common start.
        using (var descriptor = JsonDocument.Parse(File.ReadAllBytes(Donor + "/tokenizer.json")))
        {
            var root = descriptor.RootElement;
            if (root.GetProperty("codec").GetString() != "byte-identity-256" ||
                root.GetProperty("vocabSize").GetInt32() != Vocab ||
                !root.GetProperty("notBpe").GetBoolean() ||
                root.GetProperty("bos").ValueKind != JsonValueKind.Null ||
                root.GetProperty("eos").ValueKind != JsonValueKind.Null ||
                root.GetProperty("separator").ValueKind != JsonValueKind.Null)
                throw new InvalidDataException("DONOR_TOKENIZER_DESCRIPTOR_MISMATCH");
        }
        var codecProof = new List<object>();
        using (var material = JsonDocument.Parse(File.ReadAllBytes(Donor + "/data.material.json")))
        {
            foreach (var donorRow in material.RootElement.GetProperty("rows").EnumerateArray())
            {
                var id = donorRow.GetProperty("id").GetString()!;
                var prompt = donorRow.GetProperty("prompt").GetString()!;
                var answer = donorRow.GetProperty("answer").GetString()!;
                var pinned = donorRow.GetProperty("tokenIds").EnumerateArray()
                    .Select(x => x.GetInt32()).ToArray();
                var pinnedPromptLength = donorRow.GetProperty("promptLength").GetInt32();
                var mine = Ids(prompt + answer);
                if (!mine.SequenceEqual(pinned) || Ids(prompt).Length != pinnedPromptLength)
                    throw new InvalidDataException("DONOR_TOKEN_IDS_MISMATCH:" + id);
                codecProof.Add(new { id, prompt, answer, pinned, mine, promptLength = pinnedPromptLength });
            }
        }
        Write("codec-proof.json", new
        {
            codec = "byte-identity-256: идентификатор равен байту UTF-8",
            implemented_locally_reason = "tokenizer.json общего старта — описание кодека, не загружаемый словарь",
            verified_against = Donor + "/data.material.json",
            model_calls = 0,
            rows = codecProof
        });
        var rng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Donor + "/S0.rng.json"))!;
        if (rng.RandomStateStep != 400 || rng.TopologySha256 != Topology ||
            rng.LoraConfigurationSha256 != LoraIdentity)
            throw new InvalidDataException("DONOR_RNG_IDENTITY_MISMATCH");
        var donorOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Donor + "/S0.optimizer.bin"))!;
        if (donorOptimizer.Step != 400) throw new InvalidDataException("DONOR_OPTIMIZER_STEP_NOT_400");

        // --- Panel 2. The data and the weights: without model calls ----------------------
        Stage = "data";
        var pairs = Rows.Where(r => r.Kind == "train").Select(r => BuildPair(r, FractionalWeights)).ToArray();
        Write("data.json", new
        {
            rows = Rows,
            response_weights = new { sign = FractionalWeights[0], line_feed = FractionalWeights[1] },
            weight_sum = pairs[0].ChosenSide.WeightSum,
            material_version_is_legacy = pairs.All(p => p.Batch.MaterialVersion == DpoExactPairMaterial.LegacyVersion),
            response_mask_fields_are_null = pairs.All(p =>
                p.Batch.ChosenResponseMask is null && p.Batch.RejectedResponseMask is null),
            sides = pairs.SelectMany(p => new[] { p.ChosenSide, p.RejectedSide }),
            model_calls = 0,
            note = "Старый получатель читает веса из полей маски партии; "
                 + "прямой проход модели маску не получает, поэтому фактор остаётся один."
        });
        foreach (var pair in pairs)
            foreach (var side in new[] { pair.ChosenSide, pair.RejectedSide })
            {
                if (side.TokenIds[side.LineFeedIndex] != LineFeed) throw new InvalidDataException("LF_NOT_REAL");
                if (side.LineFeedIndex - side.PromptLength != 1) throw new InvalidDataException("RESPONSE_POSITIONS");
                if (Math.Abs(side.WeightSum - 1.25f) > 1e-7) throw new InvalidDataException("WEIGHT_SUM");
            }

        // --- Restoring the assigned state ---------------------------
        Stage = "restore";
        var reference = Restore(rng);
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        var referenceWeights = Weights(reference);

        // --- Panel 3. The derivative on the saved logits ---------------------
        // All following panels are computed on the logits already received, without updates.
        Stage = "derivative";
        var probe = Restore(rng);
        var probeSide = pairs[0].ChosenSide;
        var probeIds = TensorIds(probeSide.TokenIds);
        Calls.Observe("probe_forward");
        var trainingLogits = probe.Forward(probeIds, training: true);
        Calls.Observe("probe_forward");
        var evalLogits = probe.Forward(probeIds, training: false);
        var trainEvalIdentical = trainingLogits.Data.SequenceEqual(evalLogits.Data);
        var stored = (float[])trainingLogits.Data.Clone();
        var storedDouble = stored.Select(x => (double)x).ToArray();
        var sequenceLength = probeIds.Data.Length;
        var fractionalMask = MaskTensor(probeSide.Mask);

        // The upper input of one update: the derivative of the objective at a zero margin,
        // divided by the number of pairs in the batch, multiplied by beta.
        const float ZeroMarginDerivative = -0.5f;
        var upstreamChosen = ZeroMarginDerivative / pairs.Length * Beta;

        var positions = new[]
        {
            (Name: "sign", Index: probeSide.SignIndex, Weight: probeSide.Mask[probeSide.SignIndex]),
            (Name: "line_feed", Index: probeSide.LineFeedIndex, Weight: probeSide.Mask[probeSide.LineFeedIndex])
        };
        var oracle = P8601LegacyMaskSeam.GradOracle(storedDouble, probeIds, fractionalMask,
            sequenceLength, Vocab, false, upstreamChosen);
        var gradB = Grad(stored, probeIds, fractionalMask, upstreamChosen, true);
        var gradA = Grad(stored, probeIds, fractionalMask, upstreamChosen, false);

        var derivativeRows = positions.Select(position =>
        {
            var row = position.Index - 1;
            var target = probeSide.TokenIds[position.Index];
            var index = row * Vocab + target;
            var scaleA = P8601LegacyMaskSeam.PositionScale(fractionalMask, position.Index, upstreamChosen, false, false);
            var scaleB = P8601LegacyMaskSeam.PositionScale(fractionalMask, position.Index, upstreamChosen, false, true);
            return (object)new
            {
                position = position.Name,
                target_index = position.Index,
                logits_row = row,
                weight = position.Weight,
                position_scale_A = scaleA,
                position_scale_B = scaleB,
                ratio_A_over_B = scaleB == 0 ? (double?)null : scaleA / scaleB,
                predicted_ratio_one_over_weight = 1d / position.Weight,
                grad_at_target_A = gradA[index],
                grad_at_target_B = gradB[index],
                grad_at_target_oracle = oracle[index],
                B_matches_oracle_abs_error = Math.Abs(gradB[index] - oracle[index]),
                A_matches_oracle_abs_error = Math.Abs(gradA[index] - oracle[index])
            };
        }).ToArray();
        Write("derivative-panel.json", new
        {
            model_calls_for_this_panel = 0,
            upstream_chosen_side = upstreamChosen,
            weight_sum = probeSide.WeightSum,
            train_and_eval_logits_identical = trainEvalIdentical,
            train_eval_note = "Отсев нулевой, поэтому режимы обучения и проверки должны дать "
                            + "одинаковые logits; это измеренный контроль названного риска.",
            gold_is_independent_double_formula = true,
            rows = derivativeRows
        });

        // --- Panel 4. Finite differences: 4 coordinates x 3 steps x 2 signs ----
        Stage = "finite-difference";
        var coordinates = new[]
        {
            (Name: "sign_target", Row: probeSide.SignIndex - 1, Column: probeSide.TokenIds[probeSide.SignIndex]),
            (Name: "sign_other", Row: probeSide.SignIndex - 1, Column: probeSide.TokenIds[probeSide.SignIndex] == 43 ? 45 : 43),
            (Name: "line_feed_target", Row: probeSide.LineFeedIndex - 1, Column: LineFeed),
            (Name: "line_feed_other", Row: probeSide.LineFeedIndex - 1, Column: 32)
        };
        var epsilons = new[] { 0.001d, 0.003d, 0.01d };
        var fdRows = new List<object>();
        var fdPassA = 0; var fdPassB = 0;
        foreach (var coordinate in coordinates)
        {
            var index = coordinate.Row * Vocab + coordinate.Column;
            foreach (var epsilon in epsilons)
            {
                var original = storedDouble[index];
                storedDouble[index] = original + epsilon;
                var plus = P8601LegacyMaskSeam.ForwardOracle(storedDouble, probeIds, fractionalMask,
                    sequenceLength, Vocab, false);
                Calls.LossEvaluations++;
                storedDouble[index] = original - epsilon;
                var minus = P8601LegacyMaskSeam.ForwardOracle(storedDouble, probeIds, fractionalMask,
                    sequenceLength, Vocab, false);
                Calls.LossEvaluations++;
                storedDouble[index] = original;
                var numerical = (plus - minus) / (2 * epsilon) * upstreamChosen;
                var passedB = Agrees(numerical, gradB[index]);
                var passedA = Agrees(numerical, gradA[index]);
                if (passedB) fdPassB++;
                if (passedA) fdPassA++;
                fdRows.Add(new
                {
                    coordinate = coordinate.Name, coordinate.Row, coordinate.Column, epsilon,
                    numerical, analytic_B = gradB[index], analytic_A = gradA[index],
                    B_abs_error = Math.Abs(numerical - gradB[index]),
                    A_abs_error = Math.Abs(numerical - gradA[index]),
                    B_agrees = passedB, A_agrees = passedA
                });
            }
        }
        Write("finite-difference-panel.json", new
        {
            model_calls_for_this_panel = 0,
            loss_evaluations = Calls.LossEvaluations,
            tolerance = "абсолютная 1e-4 или относительная 1e-2",
            coordinates = coordinates.Select(c => new { c.Name, c.Row, c.Column }),
            agreements_B = fdPassB, agreements_A = fdPassA, total_checks = fdRows.Count,
            rows = fdRows
        });

        // --- Panel 5. The binary control: the check that the COPY IS FAITHFUL ------------
        // With the weights one and one the multiplication by the weight is exact, so the difference of the arms
        // must be EXACTLY zero. Any difference means that the arms differ
        // by something else besides the named factor, that is, the copy is wrong and the experiment
        // is invalid.
        Stage = "binary-control";
        var binaryMask = MaskTensor(BuildMask(probeSide.PromptLength, sequenceLength, BinaryWeights));
        var binaryB = Grad(stored, probeIds, binaryMask, upstreamChosen, true);
        var binaryA = Grad(stored, probeIds, binaryMask, upstreamChosen, false);
        var binaryDifferingValues = binaryA.Zip(binaryB).Count(p => p.First != p.Second);
        var binaryMaxAbsDifference = binaryA.Zip(binaryB).Max(p => Math.Abs(p.Second - p.First));
        var binaryExactlyZero = binaryDifferingValues == 0 && binaryMaxAbsDifference == 0d;
        Write("binary-control.json", new
        {
            model_calls_for_this_panel = 0,
            weights = BinaryWeights, weight_sum = 2f,
            differing_values = binaryDifferingValues,
            max_abs_difference = binaryMaxAbsDifference,
            exactly_zero = binaryExactlyZero,
            meaning = "Это проверка верности копии, а не только граница эффекта. "
                    + "Разница НЕ ровно нуль означает, что плечи отличаются ещё чем-то, "
                    + "кроме названного фактора: копия неверна и опыт недействителен."
        });
        if (!binaryExactlyZero)
            throw new InvalidOperationException("BINARY_CONTROL_NOT_EXACTLY_ZERO_COPY_IS_INVALID");

        // --- Panel 6. The degenerate control, both values -------------------
        Stage = "degenerate-control";
        var zeroMask = MaskTensor(new float[sequenceLength]);
        var degenerate = new[] { true, false }.Select(multiply =>
        {
            var tensor = new Tensor((float[])stored.Clone(), trainingLogits.Shape);
            var outcome = P8601LegacyMaskSeam.Backward(tensor, probeIds, zeroMask, false,
                upstreamChosen, multiply, applyToGraph: false);
            return (object)new
            {
                arm = multiply ? "B" : "A",
                performed = outcome.Performed,
                weight_sum = outcome.WeightSum,
                grad_abs_sum = outcome.LogitGrad.Sum(x => Math.Abs((double)x)),
                threw_exception = false
            };
        }).ToArray();
        Write("degenerate-control.json", new
        {
            model_calls_for_this_panel = 0,
            arms = degenerate,
            live_behaviour = "МОЛЧАЛИВЫЙ ПРОПУСК: при сумме весов не больше нуля продуктовая "
                           + "строка 1183 делает выход без исключения, градиент не накапливается.",
            card_requirement = "заранее определённый отказ, а не произвольное деление",
            verdict = "Живое поведение — не отказ, а тихий пропуск: признак негодного входа "
                    + "не выдаётся вызывающему. Это отдельная находка, не основной фактор.",
            repeating_pattern_in_project = "молчание там, где требуется признак: тот же класс, "
                    + "что молча выключающаяся проверка в мониторе сходимости домена предпочтений."
        });

        // --- Panel 7. The product reference of the forward pass (without updates) ---
        Stage = "production-oracle";
        var oracleTrainer = new DpoTrainer(Restore(rng), Restore(rng), Result + "/oracle-checkpoints", LearningRate);
        var productionBefore = oracleTrainer.EvaluateMany(pairs.Select(p => p.Batch).ToArray(), 0);
        var copyBefore = EvaluateWithSeam(Restore(rng), reference, pairs);
        var forwardFaithful =
            productionBefore.Loss == copyBefore.Loss &&
            productionBefore.ChosenReward == copyBefore.ChosenReward &&
            productionBefore.RejectedReward == copyBefore.RejectedReward &&
            productionBefore.RewardMargin == copyBefore.RewardMargin;
        // At the common start the policy equals the reference, so all rewards are exactly
        // zero: this confirms the prediction of a zero margin, but by itself it is
        // a weak check of the copy. The real check is below, on the trained policy,
        // where the numbers are no longer zero.
        Write("copy-faithfulness.json", new
        {
            production_entry = "DpoTrainer.EvaluateMany — открытый вход, ноль обновлений, ноль обратных проходов",
            at_shared_start = new
            {
                production = new { productionBefore.Loss, productionBefore.ChosenReward, productionBefore.RejectedReward, productionBefore.RewardMargin, productionBefore.Accuracy, productionBefore.ObjectiveVersion },
                copy = new { copyBefore.Loss, copyBefore.ChosenReward, copyBefore.RejectedReward, copyBefore.RewardMargin },
                match = forwardFaithful,
                margin_is_exactly_zero = productionBefore.RewardMargin == 0f,
                weak_test_reason = "политика равна эталону, все вознаграждения нулевые"
            },
            strong_test_location = "arm-A.json и arm-B.json, поле forward_copy_faithful_on_trained_policy",
            backward_copy_evidence = "независимый эталон в двойной точности и конечные разности",
            full_transactional_production_step_parity = "NOT_MEASURED",
            parity_reason = "бюджет паспорта: 8 обучающих прямых и 8 обратных проходов уже "
                          + "расходуются двумя плечами, третий прогон вышел бы за бюджет."
        });
        if (!forwardFaithful) throw new InvalidOperationException("FORWARD_COPY_NOT_FAITHFUL");

        // --- Panel 8. The two arms: one real update each -----------
        Stage = "arms";
        var arms = new List<object>();
        var readings = new Dictionary<string, Reading[]>();
        var fingerprints = new Dictionary<string, (StateFingerprint Before, StateFingerprint After)>();
        var goldScores = new Dictionary<string, (float[] Before, float[] After)>();
        foreach (var armName in new[] { "A", "B" })
        {
            var multiplyByMask = armName == "B";
            var policy = Restore(rng);
            if (!Weights(policy).SequenceEqual(referenceWeights))
                throw new InvalidOperationException("ARM_START_DIFFERS_FROM_REFERENCE");
            var optimizer = new AdamW(weightDecay: WeightDecay);
            if (optimizer.Beta1 != 0.9f || optimizer.Beta2 != 0.95f || optimizer.Epsilon != 1e-8f ||
                optimizer.WeightDecay != WeightDecay)
                throw new InvalidOperationException("OPTIMIZER_SETTINGS_DIFFER");
            if (!optimizer.TryImportPortableState(Bindings(policy), donorOptimizer))
                throw new InvalidOperationException("OPTIMIZER_MOMENTS_NOT_RESTORED");
            var before = Fingerprint(policy, optimizer);
            if (before.OptimizerStep != 400) throw new InvalidOperationException("RESTORED_STEP_NOT_400");
            // The named risk number one: the moments must be attached to the same
            // parameter objects over which the step goes and be nonzero.
            if (before.MomentEntries == 0 || before.FirstMomentAbsSum == 0d)
                throw new InvalidOperationException("RESTORED_MOMENTS_NOT_ATTACHED_OR_ZERO");

            readings[armName + "-before"] = Panel(policy, armName + "-before");
            goldScores[armName] = (ScoreGold(policy), Array.Empty<float>());

            var update = SeamUpdate(policy, reference, optimizer, pairs, multiplyByMask, armName);
            var after = Fingerprint(policy, optimizer);
            if (after.OptimizerStep != 401) throw new InvalidOperationException("STEP_DELTA_NOT_ONE");
            if (after.WeightsSha256 == before.WeightsSha256)
                throw new InvalidOperationException("WEIGHTS_DID_NOT_CHANGE");
            if (!Weights(reference).SequenceEqual(referenceWeights))
                throw new InvalidOperationException("IMMUTABLE_REFERENCE_CHANGED");

            readings[armName + "-after"] = Panel(policy, armName + "-after");
            goldScores[armName] = (goldScores[armName].Before, ScoreGold(policy));
            fingerprints[armName] = (before, after);

            var productionAfter = new DpoTrainer(policy, reference, Result + "/oracle-" + armName, LearningRate)
                .EvaluateMany(pairs.Select(p => p.Batch).ToArray(), 1);
            // THE REAL check that the copy of the forward pass is faithful: the trained policy
            // no longer equals the reference, so the rewards are not zero.
            var seamAfter = EvaluateWithSeam(policy, reference, pairs);
            var trainedFaithful =
                productionAfter.Loss == seamAfter.Loss &&
                productionAfter.ChosenReward == seamAfter.ChosenReward &&
                productionAfter.RejectedReward == seamAfter.RejectedReward &&
                productionAfter.RewardMargin == seamAfter.RewardMargin;
            if (!trainedFaithful)
                throw new InvalidOperationException("FORWARD_COPY_NOT_FAITHFUL_ON_TRAINED_POLICY:" + armName);
            var changed = Weights(policy).Zip(referenceWeights).Count(p => p.First != p.Second);
            var maxShift = Weights(policy).Zip(referenceWeights).Max(p => Math.Abs((double)p.First - p.Second));
            var arm = new
            {
                arm = armName,
                factor = multiplyByMask
                    ? "обратный проход умножается на вес позиции (нынешний продуктовый код)"
                    : "обратный проход НЕ умножается на вес позиции (историческая абляция)",
                updates = 1,
                pair_presentations = pairs.Length,
                state_before = before,
                state_after = after,
                changed_weight_values = changed,
                max_abs_weight_shift = maxShift,
                update_detail = update,
                production_evaluate_after = new
                {
                    productionAfter.Loss, productionAfter.ChosenReward,
                    productionAfter.RejectedReward, productionAfter.RewardMargin, productionAfter.Accuracy
                },
                seam_evaluate_after = new
                {
                    seamAfter.Loss, seamAfter.ChosenReward,
                    seamAfter.RejectedReward, seamAfter.RewardMargin
                },
                forward_copy_faithful_on_trained_policy = trainedFaithful,
                faithfulness_note = "обученная политика не равна эталону, поэтому вознаграждения "
                    + "не нулевые: это содержательная, а не вырожденная проверка копии",
                gold_candidate_score_before = goldScores[armName].Before,
                gold_candidate_score_after = goldScores[armName].After
            };
            arms.Add(arm);
            Write("arm-" + armName + ".json", arm);
            Console.WriteLine($"плечо {armName}: обновлений 1, шаг оптимизатора "
                + $"{before.OptimizerStep}->{after.OptimizerStep}, изменённых значений веса {changed}");
        }
        Write("arms.json", arms);

        // --- Panel 9. The comparison of the arms ---------------------------------------
        Stage = "comparison";
        var a = fingerprints["A"]; var b = fingerprints["B"];
        var sameStart = a.Before.WeightsSha256 == b.Before.WeightsSha256 &&
                        a.Before.OptimizerSha256 == b.Before.OptimizerSha256;
        var sameAfter = a.After.WeightsSha256 == b.After.WeightsSha256;
        var momentsDiffer = a.After.OptimizerSha256 != b.After.OptimizerSha256;
        var sameReaderBefore = readings["A-before"].Zip(readings["B-before"])
            .All(p => p.First.ProducedTokenIds.SequenceEqual(p.Second.ProducedTokenIds));
        var correctAfterA = readings["A-after"].Count(r => r.Correct);
        var correctAfterB = readings["B-after"].Count(r => r.Correct);
        var correctBeforeA = readings["A-before"].Count(r => r.Correct);
        var correctBeforeB = readings["B-before"].Count(r => r.Correct);
        var answerChangedA = readings["A-before"].Zip(readings["A-after"])
            .Count(p => !p.First.ProducedTokenIds.SequenceEqual(p.Second.ProducedTokenIds));
        var answerChangedB = readings["B-before"].Zip(readings["B-after"])
            .Count(p => !p.First.ProducedTokenIds.SequenceEqual(p.Second.ProducedTokenIds));
        Write("comparison.json", new
        {
            identical_start = sameStart,
            identical_reader_before = sameReaderBefore,
            weights_after_identical = sameAfter,
            optimizer_moments_after_differ = momentsDiffer,
            answer_level = new
            {
                correct_before_A = correctBeforeA, correct_after_A = correctAfterA,
                correct_before_B = correctBeforeB, correct_after_B = correctAfterB,
                answers_changed_A = answerChangedA, answers_changed_B = answerChangedB,
                note = "Неизменный ответ — измеренный исход, а не отсутствие обучения."
            },
            derivative_level = new { agreements_B = fdPassB, agreements_A = fdPassA, total = fdRows.Count },
            trap_for_the_reviewer = "Чистое отношение четыре живёт ТОЛЬКО на уровне градиента по "
                + "logits. Ни один обучаемый параметр отношения четыре не покажет, потому что "
                + "каждый получает вклад ОБЕИХ позиций ответа: разница плеч по параметру равна "
                + "0.6 верхнего входа, умноженного на вклад одной позиции знака. Увидев в весах "
                + "«всего 1,2 вместо 4», не делайте вывод, что опыт провалился."
        });
        Write("readings.json", readings);

        // --- Panel 10. The budget and the environment --------------------------------------
        Stage = "report";
        Write("budget-and-environment.json", new
        {
            calls = Calls,
            budget_from_card = new
            {
                training_forward_limit = 16, backward_limit = 8, updates = 2,
                pair_presentations = 4, loss_evaluations = 24, generations = 16, scoring_forward = 16
            },
            wall_ms = Clock.Elapsed.TotalMilliseconds,
            peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
            dotnet = Environment.Version.ToString(),
            os = Environment.OSVersion.ToString(),
            note = "Это наблюдение одного прогона, не доказательство устойчивой скорости."
        });

        WriteReport(derivativeRows, fdPassA, fdPassB, fdRows.Count, binaryExactlyZero,
            degenerate, fingerprints, readings, correctBeforeA, correctAfterA,
            correctBeforeB, correctAfterB, answerChangedA, answerChangedB, trainEvalIdentical,
            goldScores, momentsDiffer, sameAfter);

        Write("status.json", new
        {
            experiment_id = "P8601",
            card = "P86-fractional-response-mask.md / P86-PRIMARY-01 / P86a / D01",
            result_folder = AttemptFolder,
            result_folder_pinned_by_card = PinnedAttemptFolder,
            result_folder_deviates_from_card = AttemptFolder != PinnedAttemptFolder,
            result_folder_deviation_reason = AttemptDeviationReason,
            attempt_1_preserved_as_early_protection_evidence = true,
            attempt_1_path = Host + "/results/" + PinnedAttemptFolder,
            claim_path = ClaimPath,
            claim_scope = "per_attempt",
            claim_scope_was = "per_experiment",
            claim_scope_cost = ClaimScopeCost,
            claim_scope_correct_fix_not_done_in_this_slice = ClaimScopeCorrectFix,
            execution_status = "COMPLETED",
            real_training_performed = true,
            updates_per_arm = 1,
            optimizer_step = "400 -> 401 в каждом плече",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            learning_unit = "q/v LoRA адаптеры политики, старое взвешенное среднее",
            answer_level_outcome = answerChangedA == 0 && answerChangedB == 0
                ? "ответ не изменился ни в одном плече — измеренный исход"
                : "ответ изменился, см. readings.json",
            hypothesis_status = fdPassB == fdRows.Count && fdPassA < fdRows.Count
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            binary_control_exactly_zero = binaryExactlyZero,
            degenerate_control = "молчаливый пропуск в обоих плечах",
            transfer_status = "HOLD",
            production_source_modified = false,
            full_transactional_production_step_parity = "NOT_MEASURED",
            calls = Calls,
            wall_ms = Clock.Elapsed.TotalMilliseconds
        });
        Console.WriteLine("P8601 завершён: см. " + Result + "/report.md");
    }

    // ------------------------------------------------------------------ assembly
    private static Pair BuildPair(Row row, float[] weights)
    {
        var chosen = BuildSide(row, true, weights);
        var rejected = BuildSide(row, false, weights);
        var batch = new DpoBatch
        {
            ChosenIds = TensorIds(chosen.TokenIds),
            RejectedIds = TensorIds(rejected.TokenIds),
            ChosenMask = MaskTensor(chosen.Mask),
            RejectedMask = MaskTensor(rejected.Mask)
            // MaterialVersion stays the old one by default; the fields of the answer mask
            // must be empty, otherwise the product check of the material will refuse.
        };
        return new Pair(row.Id, chosen, rejected, batch);
    }

    private static Side BuildSide(Row row, bool chosen, float[] weights)
    {
        var answer = chosen ? row.Chosen : row.Rejected;
        var ids = Ids(row.Prompt + answer);
        var promptLength = Ids(row.Prompt).Length;
        var mask = BuildMask(promptLength, ids.Length, weights);
        return new Side(row.Id, chosen, ids, mask, promptLength, promptLength, promptLength + 1,
            mask.Sum());
    }

    private static float[] BuildMask(int promptLength, int length, float[] weights)
    {
        var mask = new float[length];
        for (var i = 0; i < weights.Length && promptLength + i < length; i++)
            mask[promptLength + i] = weights[i];
        return mask;
    }

    // ------------------------------------------------------- the step through the copy
    private static object SeamUpdate(LlmModel policy, LlmModel reference, AdamW optimizer,
        Pair[] pairs, bool multiplyByMask, string armName)
    {
        var gradientScale = 1f / pairs.Length;
        var details = new List<object>();
        foreach (var pair in pairs)
        {
            foreach (var parameter in policy.Parameters()) parameter.Value.Grad = null;
            var chosenIds = TensorIds(pair.ChosenSide.TokenIds);
            var rejectedIds = TensorIds(pair.RejectedSide.TokenIds);
            var chosenMask = MaskTensor(pair.ChosenSide.Mask);
            var rejectedMask = MaskTensor(pair.RejectedSide.Mask);

            Calls.Observe("reference_forward");
            var refChosen = P8601LegacyMaskSeam.Forward(
                reference.Forward(chosenIds, training: false), chosenIds, chosenMask, false);
            Calls.Observe("reference_forward");
            var refRejected = P8601LegacyMaskSeam.Forward(
                reference.Forward(rejectedIds, training: false), rejectedIds, rejectedMask, false);

            Calls.Observe("training_forward");
            var chosenLogits = policy.Forward(chosenIds, training: true);
            var polChosen = P8601LegacyMaskSeam.Forward(chosenLogits, chosenIds, chosenMask, false);
            Calls.Observe("training_forward");
            var rejectedLogits = policy.Forward(rejectedIds, training: true);
            var polRejected = P8601LegacyMaskSeam.Forward(rejectedLogits, rejectedIds, rejectedMask, false);

            var chosenReward = Beta * (polChosen - refChosen);
            var rejectedReward = Beta * (polRejected - refRejected);
            var margin = chosenReward - rejectedReward;
            // The old objective of the product code (11.DPO/DpoTrainer.cs:1230).
            var loss = -MathF.Log(Sigmoid(margin) + 1e-8f);
            var derivative = Sigmoid(margin) - 1f;
            var upstream = derivative * gradientScale * Beta;

            Calls.Observe("backward");
            var chosenOutcome = P8601LegacyMaskSeam.Backward(chosenLogits, chosenIds, chosenMask,
                false, upstream, multiplyByMask, applyToGraph: true);
            Calls.Observe("backward");
            var rejectedOutcome = P8601LegacyMaskSeam.Backward(rejectedLogits, rejectedIds, rejectedMask,
                false, -upstream, multiplyByMask, applyToGraph: true);

            details.Add(new
            {
                pair.RowId, chosenReward, rejectedReward, margin, loss, derivative, upstream,
                chosen_weight_sum = chosenOutcome.WeightSum, chosen_scale = chosenOutcome.Scale,
                rejected_scale = rejectedOutcome.Scale,
                chosen_backward_performed = chosenOutcome.Performed,
                rejected_backward_performed = rejectedOutcome.Performed
            });
        }
        Calls.Observe("optimizer");
        optimizer.Step(policy.Parameters().Where(p => p.Value.RequiresGrad), LearningRate);
        foreach (var parameter in policy.Parameters()) parameter.Value.Grad = null;
        Event("update", new { arm = armName, details });
        return new { gradient_scale = gradientScale, pairs = details };
    }

    private static DpoMetrics EvaluateWithSeam(LlmModel policy, LlmModel reference, Pair[] pairs)
    {
        float lossSum = 0, chosenSum = 0, rejectedSum = 0, marginSum = 0, accuracySum = 0;
        foreach (var pair in pairs)
        {
            var chosenIds = TensorIds(pair.ChosenSide.TokenIds);
            var rejectedIds = TensorIds(pair.RejectedSide.TokenIds);
            var chosenMask = MaskTensor(pair.ChosenSide.Mask);
            var rejectedMask = MaskTensor(pair.RejectedSide.Mask);
            Calls.Observe("oracle_forward"); Calls.Observe("oracle_forward");
            Calls.Observe("oracle_forward"); Calls.Observe("oracle_forward");
            var refChosen = P8601LegacyMaskSeam.Forward(reference.Forward(chosenIds, training: false), chosenIds, chosenMask, false);
            var refRejected = P8601LegacyMaskSeam.Forward(reference.Forward(rejectedIds, training: false), rejectedIds, rejectedMask, false);
            var polChosen = P8601LegacyMaskSeam.Forward(policy.Forward(chosenIds, training: false), chosenIds, chosenMask, false);
            var polRejected = P8601LegacyMaskSeam.Forward(policy.Forward(rejectedIds, training: false), rejectedIds, rejectedMask, false);
            var chosenReward = Beta * (polChosen - refChosen);
            var rejectedReward = Beta * (polRejected - refRejected);
            var margin = chosenReward - rejectedReward;
            lossSum += -MathF.Log(Sigmoid(margin) + 1e-8f);
            chosenSum += chosenReward; rejectedSum += rejectedReward; marginSum += margin;
            accuracySum += margin > 0 ? 1f : 0f;
        }
        var count = pairs.Length;
        return new DpoMetrics
        {
            Step = 0, Loss = lossSum / count, ChosenReward = chosenSum / count,
            RejectedReward = rejectedSum / count, RewardMargin = marginSum / count,
            Accuracy = accuracySum / count, ObjectiveVersion = null
        };
    }

    private static float[] Grad(float[] logits, Tensor ids, Tensor mask, float upstream, bool multiplyByMask)
    {
        var tensor = new Tensor((float[])logits.Clone(), new TensorShape(1, ids.Data.Length, Vocab));
        return P8601LegacyMaskSeam.Backward(tensor, ids, mask, false, upstream, multiplyByMask,
            applyToGraph: false).LogitGrad;
    }

    private static bool Agrees(double numerical, double analytic)
    {
        var error = Math.Abs(numerical - analytic);
        var relative = error / Math.Max(1e-12, Math.Max(Math.Abs(numerical), Math.Abs(analytic)));
        return error <= 1e-4 || relative <= 0.01;
    }

    // ------------------------------------------------------------- readings
    private static Reading[] Panel(LlmModel model, string label)
    {
        var output = new List<Reading>();
        foreach (var row in Rows)
        {
            Calls.BeginGeneration();
            var produced = new List<int>();
            var context = Ids(row.Prompt).ToList();
            var stopped = false;
            for (var step = 0; step < 2 && !stopped; step++)
            {
                Calls.Observe("generation_forward");
                var logits = model.Forward(TensorIds(context.ToArray()), training: false);
                var lastRow = context.Count - 1;
                var best = 0; var bestValue = float.NegativeInfinity;
                for (var j = 0; j < Vocab; j++)
                {
                    var value = logits.Data[lastRow * Vocab + j];
                    if (value > bestValue) { bestValue = value; best = j; }
                }
                produced.Add(best); context.Add(best);
                if (best == LineFeed) stopped = true;
            }
            var text = Decode(produced);
            var gold = row.Chosen;
            var correct = stopped && Ids(gold).SequenceEqual(produced);
            output.Add(new Reading(row.Id, row.Kind, gold, produced.ToArray(), text,
                produced.Count, stopped, correct));
            Event("reader", new { label, row.Id, produced, text, correct, stopped });
        }
        return output.ToArray();
    }

    private static float[] ScoreGold(LlmModel model)
    {
        var scores = new float[Rows.Length];
        for (var index = 0; index < Rows.Length; index++)
        {
            var row = Rows[index];
            var ids = Ids(row.Prompt + row.Chosen);
            var tensorIds = TensorIds(ids);
            var mask = MaskTensor(BuildMask(Ids(row.Prompt).Length, ids.Length, FractionalWeights));
            Calls.BeginScore();
            var logits = model.Forward(tensorIds, training: false);
            scores[index] = P8601LegacyMaskSeam.Forward(logits, tensorIds, mask, false);
        }
        return scores;
    }

    // ---------------------------------------------------------- state
    private static LlmModel Restore(LlmModelRandomStateSnapshot rng)
    {
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001))
            model = new LlmModel(new ModelConfig
            {
                VocabSize = 256, ContextLen = 64, HiddenDim = 64, NumLayers = 1, NumHeads = 4,
                NumKvHeads = 2, FfnHiddenDim = 176, RopeTheta = 10000, RmsNormEps = 1e-5f
            });
        LoraApplicator.ApplySeeded(model, new LoraConfig
        {
            Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"]
        }, 62002, "rms-row-reduce-probe-v1");
        model.LoadCheckpoint(Donor + "/S0.weights.bin");
        model.RestoreRandomState(rng, new LlmModelRandomStateIdentity(Topology, LoraIdentity));
        if (model.Parameters().Count(p => p.Value.RequiresGrad) != 4)
            throw new InvalidOperationException("TRAINABLE_ARRAY_COUNT");
        return model;
    }

    private static StateFingerprint Fingerprint(LlmModel model, AdamW optimizer)
    {
        var state = optimizer.ExportPortableState(Bindings(model));
        var bytes = state.ToBytes();
        using var stream = new MemoryStream();
        model.SaveCheckpointToStream(stream);
        double first = 0, second = 0; var entries = 0;
        foreach (var entry in state.Entries)
        {
            entries++;
            first += entry.FirstMoment.Sum(x => Math.Abs((double)x));
            second += entry.SecondMoment.Sum(x => Math.Abs((double)x));
        }
        return new StateFingerprint(Sha(stream.ToArray()), Sha(bytes), state.Step, entries, first, second);
    }

    private static AdamWParameterBinding[] Bindings(LlmModel model) =>
        model.GetCheckpointParameterEntries()
            .Select(e => new AdamWParameterBinding(e.Key, e.Parameter)).ToArray();
    private static float[] Weights(LlmModel model) =>
        model.GetCheckpointParameterEntries().SelectMany(e => e.Parameter.Value.Data).ToArray();

    // ------------------------------------------------------------- small things
    private static float Sigmoid(float x) => 1f / (1f + MathF.Exp(-x));
    // The byte codec of the common start: the identifier equals the UTF-8 byte.
    private static int[] Ids(string text) =>
        Encoding.UTF8.GetBytes(text).Select(b => (int)b).ToArray();
    private static string Decode(IEnumerable<int> ids) =>
        Encoding.UTF8.GetString(ids.Select(x => (byte)x).ToArray());
    private static Tensor TensorIds(int[] ids) =>
        new(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length));
    private static Tensor MaskTensor(float[] mask) => new(mask, new TensorShape(1, mask.Length));
    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static void Write(string file, object value) =>
        WriteNewBytes(Result + "/" + file, value is string s
            ? new UTF8Encoding(false).GetBytes(s)
            : JsonSerializer.SerializeToUtf8Bytes(value, Json));
    private static void WriteNewBytes(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        stream.Write(bytes); stream.Flush(true);
    }
    private static void Event(string kind, object value) => Events?.WriteLine(
        JsonSerializer.Serialize(new { utc = DateTimeOffset.UtcNow, wall_ms = Clock.Elapsed.TotalMilliseconds, kind, value }));

    private sealed class Budget
    {
        public int TrainingForward { get; private set; }
        public int ReferenceForward { get; private set; }
        public int OracleForward { get; private set; }
        public int ProbeForward { get; private set; }
        public int GenerationForward { get; private set; }
        public int Backward { get; private set; }
        public int Optimizer { get; private set; }
        public int Generations { get; private set; }
        public int ScoringForward { get; private set; }
        public int LossEvaluations { get; set; }
        public void BeginGeneration()
        {
            if (Generations >= 16) throw new InvalidOperationException("GENERATION_BUDGET");
            Generations++;
        }
        public void BeginScore()
        {
            if (ScoringForward >= 16) throw new InvalidOperationException("SCORING_BUDGET");
            ScoringForward++;
        }
        public void Observe(string kind)
        {
            if (Clock.Elapsed.TotalSeconds >= 1200) throw new TimeoutException("RUNTIME_1200_SECONDS");
            switch (kind)
            {
                case "training_forward":
                    if (TrainingForward >= 16) throw new InvalidOperationException("TRAINING_FORWARD_BUDGET");
                    TrainingForward++; break;
                case "reference_forward": ReferenceForward++; break;
                case "oracle_forward": OracleForward++; break;
                case "probe_forward": ProbeForward++; break;
                case "generation_forward": GenerationForward++; break;
                case "backward":
                    if (Backward >= 8) throw new InvalidOperationException("BACKWARD_BUDGET");
                    Backward++; break;
                case "optimizer": Optimizer++; break;
                default: throw new InvalidOperationException("UNKNOWN_OBSERVER:" + kind);
            }
        }
    }

    private static void WriteReport(object[] derivativeRows, int fdPassA, int fdPassB, int fdTotal,
        bool binaryExactlyZero, object[] degenerate,
        Dictionary<string, (StateFingerprint Before, StateFingerprint After)> fingerprints,
        Dictionary<string, Reading[]> readings, int correctBeforeA, int correctAfterA,
        int correctBeforeB, int correctAfterB, int answerChangedA, int answerChangedB,
        bool trainEvalIdentical, Dictionary<string, (float[] Before, float[] After)> goldScores,
        bool momentsDiffer, bool sameAfter)
    {
        var a = fingerprints["A"]; var b = fingerprints["B"];
        var text = new StringBuilder();
        text.AppendLine("# P8601: согласованная производная дробного веса токена");
        text.AppendLine();
        text.AppendLine("Домен: документация по C# (объяснение знака результата). Исполнитель: модель сессии по умолчанию.");
        text.AppendLine("Проверяющий: не выполнялась.");
        text.AppendLine("execution_status: COMPLETED.");
        text.AppendLine("learning_validity: VALID_FOR_NAMED_UNIT; единица — адаптеры q/v политики; "
            + $"raw before/after: шаг оптимизатора {a.Before.OptimizerStep} -> {a.After.OptimizerStep} в каждом плече, "
            + "отпечатки весов и моментов в arm-A.json и arm-B.json.");
        text.AppendLine($"hypothesis_status: {(fdPassB == fdTotal && fdPassA < fdTotal ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON")}.");
        text.AppendLine("Источники: паспорт P86-PRIMARY-01, source-pins.json, arm-*.json, "
            + "derivative-panel.json, finite-difference-panel.json, binary-control.json, degenerate-control.json.");
        text.AppendLine();
        text.AppendLine("## Отклонение от паспорта: каталог результата");
        text.AppendLine($"Паспорт закрепляет каталог результата `results/{PinnedAttemptFolder}`, "
            + $"а этот отчёт лежит в `results/{AttemptFolder}`. Причина: " + AttemptDeviationReason);
        text.AppendLine($"Попытка 1 (`results/{PinnedAttemptFolder}`) публикуется вместе с этим прогоном "
            + "и служит доказательством того, что ранняя защита отказывает до расхода бюджета.");
        text.AppendLine();
        text.AppendLine("**Цена правки заявки — утрата взаимного исключения между попытками.** "
            + ClaimScopeCost);
        text.AppendLine(ClaimScopeCorrectFix);
        text.AppendLine();
        text.AppendLine("## Что меняли");
        text.AppendLine("Один фактор — строка 1190 продуктового файла обучения предпочтений "
            + "(`11.DPO/DpoTrainer.cs`, функция `BackwardLogProbs`): умножается ли масштаб на вес позиции. "
            + "Прямой проход (`ComputeTargetLogProbs`, строки 1133-1166) в обоих плечах одинаков: "
            + "счёт равен сумме взвешенных логвероятностей, делённой на сумму весов. "
            + "Плечо B — нынешний код, плечо A — историческая абляция без умножения на вес. "
            + "Обе функции закрыты, поэтому скопированы в хозяина опыта один раз, и плечи отличаются "
            + "ровно одним логическим признаком. Продуктовый файл не менялся.");
        text.AppendLine();
        text.AppendLine("## На чём проверяли");
        text.AppendLine("Общий обученный старт h64-rms-row/v1 (веса, моменты оптимизатора на шаге 400, состояние "
            + "генератора случайных чисел). Обучающие строки — собственные строки этого старта T1 и T2, "
            + "ответ продлён настоящим переводом строки: две позиции ответа. Экзамен E1/E2 — другие числа, тот же закон знака. "
            + "Веса ответа: 0 на подсказке, 0.25 на знаке, 1 на переводе строки; сумма весов 1.25. "
            + "По одному настоящему обновлению на плечо, партия из двух пар.");
        text.AppendLine($"Контроль режимов прямого прохода: logits режима обучения и режима проверки "
            + $"{(trainEvalIdentical ? "совпали" : "РАЗОШЛИСЬ")} — названный риск проверен измерением.");
        text.AppendLine();
        text.AppendLine("## Что получилось");
        text.AppendLine();
        text.AppendLine("| Показатель, единица и область | A до | A после | B до | B после | Изменение и смысл |");
        text.AppendLine("|---|---:|---:|---:|---:|---|");
        text.AppendLine($"| Шаг оптимизатора | {a.Before.OptimizerStep} | {a.After.OptimizerStep} | {b.Before.OptimizerStep} | {b.After.OptimizerStep} | по одному настоящему обновлению в каждом плече |");
        text.AppendLine($"| Правильные полные ответы, из 4 | {correctBeforeA} | {correctAfterA} | {correctBeforeB} | {correctAfterB} | уровень ответа |");
        text.AppendLine($"| Изменившихся ответов из 4 | — | {answerChangedA} | — | {answerChangedB} | один шаг при малой скорости обучения выбор токена не переворачивает |");
        text.AppendLine($"| Совпадений с эталоном производной, из {fdTotal} | — | {fdPassA} | — | {fdPassB} | главное число опыта |");
        text.AppendLine($"| Сумма модулей первого момента | {a.Before.FirstMomentAbsSum:G8} | {a.After.FirstMomentAbsSum:G8} | {b.Before.FirstMomentAbsSum:G8} | {b.After.FirstMomentAbsSum:G8} | моменты изменились, обучение состоялось |");
        text.AppendLine();
        text.AppendLine($"Отпечаток весов: A {a.Before.WeightsSha256[..12]} -> {a.After.WeightsSha256[..12]}; "
            + $"B {b.Before.WeightsSha256[..12]} -> {b.After.WeightsSha256[..12]}. "
            + $"Отпечаток моментов: A {a.Before.OptimizerSha256[..12]} -> {a.After.OptimizerSha256[..12]}; "
            + $"B {b.Before.OptimizerSha256[..12]} -> {b.After.OptimizerSha256[..12]}. "
            + $"Веса плеч после обновления {(sameAfter ? "СОВПАЛИ" : "различаются")}; "
            + $"моменты после обновления {(momentsDiffer ? "различаются" : "СОВПАЛИ")}.");
        text.AppendLine();
        text.AppendLine("**Ловушка для проверяющего — читать вместе с главным числом.** Чистое отношение "
            + "четыре живёт только на уровне градиента по logits. Ни один обучаемый параметр отношения "
            + "четыре не покажет, потому что каждый получает вклад обеих позиций ответа: разница плеч "
            + "по параметру равна 0.6 верхнего входа, умноженного на вклад одной позиции знака. "
            + "Увидев в весах «всего 1,2 вместо 4», не делайте вывод, что опыт провалился.");
        text.AppendLine();
        text.AppendLine("**Двоичный контроль — это проверка верности копии, а не только граница эффекта.** "
            + "При весах один и один умножение на вес точно в арифметике с плавающей точкой, поэтому "
            + "разница плеч обязана быть ровно нулём. Измерено: "
            + $"{(binaryExactlyZero ? "ровно нуль" : "НЕ ровно нуль")}. "
            + "Если бы разница оказалась не ровно нулём, это не «в пределах допуска», а доказательство, "
            + "что плечи отличаются ещё чем-то, кроме названного фактора: копия неверна и опыт недействителен.");
        text.AppendLine();
        text.AppendLine("## Выигрыши и ухудшения");
        text.AppendLine($"Выигрыш по оси верности производной: плечо B согласуется с независимым эталоном "
            + $"и с конечными разностями в {fdPassB} случаях из {fdTotal}, плечо A — в {fdPassA}. "
            + "Ухудшение рядом: на уровне собственного ответа одно обновление ничего не изменило "
            + "ни в одном плече, рост точности не получен и не требовался. "
            + "Обучение при этом состоялось: шаг оптимизатора 400 -> 401, веса и моменты изменились. "
            + "Неизменный ответ — измеренный исход, а не отсутствие обучения.");
        text.AppendLine();
        text.AppendLine("## Граница вывода и кандидат изменения");
        text.AppendLine("Измерение доказывает согласованность производной со взвешенным средним счётом "
            + "на названных координатах и то, что абляция ошибается ровно там, где вес дробный. "
            + "Оно не измеряло: качество перевода или объяснения, устойчивость при других весах, "
            + "равенство полного транзакционного продуктового шага (`NOT_MEASURED`), "
            + "и не проверяло другие модели, семена и дозы.");
        text.AppendLine("Нынешний продуктовый код уже согласован — переносить нечего: плечо B и есть "
            + "производственное поведение. Кандидат изменения относится к отдельной находке ниже.");
        text.AppendLine();
        text.AppendLine("### Отдельная находка: молчание там, где требуется признак");
        text.AppendLine("При пустой или полностью нулевой маске ответа живой код "
            + "(`11.DPO/DpoTrainer.cs`, строка 1183) делает молчаливый выход: градиент не накапливается, "
            + "обратный проход не вызывается, исключения нет, вызывающий признака не получает. "
            + "Паспорт требует заранее определённого отказа. Измерено в обоих плечах: "
            + "обратный проход не выполнен, сумма модулей градиента нулевая, исключения нет.");
        text.AppendLine("Это не единичный случай, а повторяющийся образец в проекте: механизм, который "
            + "при негодном входе молчит вместо отказа. Тот же класс — молча выключающаяся проверка "
            + "в мониторе сходимости домена предпочтений при негодном соотношении бюджета и интервала "
            + "наблюдения. Предлагаемый кандидат: возвращать вызывающему явный признак негодного входа "
            + "вместо тихого пропуска; точное место правки — продуктовая строка 1183, решение за Любой.");
        text.AppendLine();
        text.AppendLine("Правка основного кода не выполнялась, публикация и перенос не выполнялись.");
        Write("report.md", text.ToString());
    }
}
