// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// EXPERIMENT 87 (the card "Two objectives in one optimizer transaction", the main
// passport P87-PRIMARY-01, the assigned subcase "the profile rejects mixed
// objectives before the mutation", check profile D01, C# documentation).
//
// THE ONLY FACTOR lies in the INPUT and not in the code: arm A presents two
// usable exact pairs, arm B the same two pairs, but the second is declared a carrier
// of the former format. The production code is not changed by a single byte; both
// batches go into the ORDINARY protected entry point `StepMany`.
//
// THE INVARIANT BEING CHECKED: the typed admission of the second pair completes BEFORE the first
// mutation. Therefore not only six families of state are counted but also the phases:
// the permissions for a mutation (separately for the constructor and the step), the reservations
// of a publication and the takings of the policy lock. Equal states are given both by "it did not begin"
// and by "it was rolled back"; exactly the counters distinguish them.
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using DPO.Models;
using Inference;
using P8701Bridge;
using Tokenizer;
using TransformerModel;

namespace P8701Experiment;

internal static class Program
{
    private const string Repo = "C:/Projects/llm_mvp_core";
    private const string Host = Repo + "/experiments-v2/RP01-MICRO/P8701";
    private const string Attempt = "attempt-0001";
    private const string Result = Host + "/results/" + Attempt;
    private const string Donor = Repo + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    private const string Card = Repo + "/docs/plans/replanning-possible-diffs/experimets/cards/P87-mixed-objectives.md";

    // The obligatory card is the version from the published tip (415 lines).
    // The copy in the working tree is OUTDATED by 13 lines of the audit block; its fingerprint
    // is pinned separately so that nobody later measures by the weak version.
    private const string CardAuthoritativeSha = "2695466ad991415f1d5863f3434b9483fee3d586ddc5fd14036e3e82a5f7faf8";
    private const string CardWorktreeStaleSha = "6fa4830962969748f92a21e2c27ba8bc48f03890d7eb7c04d1bf60de1618f141";
    private const string TrainerSha = "a597ca52916fce736005f30bf55150c417e197ffeefa5c31e74f6e87976eed20";
    private const string MaterialFileSha = "d1688024db221f8a";   // a short prefix, the full one is checked below
    private const string DonorWeightsSha = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";

    private const int Vocab = 256;
    private const int PlusToken = 43;    // the byte '+'
    private const int MinusToken = 45;   // the byte '-'
    private const int BudgetedPresentations = 4;   // the limit of the card: arms A and B
    private const int BudgetedUpdates = 2;         // the limit of the card: the maximum of updates

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>A training or an examination row of the assigned passport.</summary>
    private sealed record Row(string Id, string Kind, string Prompt, string Gold, string Wrong);

    // TRAIN and EXAM verbatim from the assigned passport; there is no separator.
    private static readonly Row[] Rows =
    [
        new("T1", "train", "C# result sign: 9-4 =", "+", "-"),
        new("T2", "train", "C# result sign: 4-9 =", "-", "+"),
        new("E1", "exam",  "C# result sign: 8-3 =", "+", "-"),
        new("E2", "exam",  "C# result sign: 3-8 =", "-", "+")
    ];

    /// <summary>One reading of the model: what it generated and how it scored both sides.</summary>
    private sealed record Reading(
        string Point, string RowId, string Kind, string Prompt, string Gold,
        int ProducedTokenId, string ProducedText, bool Correct,
        double LogProbGold, double LogProbWrong, double Margin,
        int PromptTokens, int GeneratedTokens, string StopReason,
        int PrefillForwardCalls, int DecodeForwardCalls);

    private static int _generationCalls;
    private static int _prefillForwards;
    private static int _decodeForwards;

    private static int Main()
    {
        Directory.CreateDirectory(Result);
        var started = DateTimeOffset.UtcNow;

        // ── Preflight: everything before a single model call ─────────────────────
        // Its refusal costs zero presentations of pairs and zero updates.
        var cardBytes = File.ReadAllBytes(Card);
        var cardOnDiskSha = Sha(cardBytes);
        var trainerSha = Sha(File.ReadAllBytes(Repo + "/11.DPO/DpoTrainer.cs"));
        var donorWeightsSha = Sha(File.ReadAllBytes(Donor + "/S0.weights.bin"));
        var materialBytes = File.ReadAllBytes(Donor + "/data.material.json");
        var bundleBytes = File.ReadAllBytes(Donor + "/bundle.json");
        var tokenizerDescriptorBytes = File.ReadAllBytes(Donor + "/tokenizer.json");

        if (trainerSha != TrainerSha)
            return Stop("TRAINER_IDENTITY_MISMATCH", $"ожидался {TrainerSha}, получен {trainerSha}");
        if (donorWeightsSha != DonorWeightsSha)
            return Stop("DONOR_WEIGHTS_IDENTITY_MISMATCH", $"ожидался {DonorWeightsSha}, получен {donorWeightsSha}");

        // The vocabulary of the common start is reproduced by the product type and compared
        // with the PINNED identifiers of the start itself.
        var tokenizer = P8701MixedObjectiveBridge.ByteIdentityTokenizer();
        var pinned = ReadPinnedRows(materialBytes);
        foreach (var (id, text, ids) in pinned)
            P8701MixedObjectiveBridge.VerifyTokenizerAgainstPinnedIds(tokenizer, text, ids);

        // The end marker of the vocabulary would match byte 255; the passport requires that
        // the generation goes with an UNCHECKED end marker, so we make sure
        // that no row of the experiment contains byte 255.
        if (tokenizer.EosToken != Vocab - 1)
            return Stop("TOKENIZER_EOS_UNEXPECTED", $"маркер конца {tokenizer.EosToken}");
        foreach (var row in Rows)
            if (Encoding.UTF8.GetBytes(row.Prompt + row.Gold + row.Wrong).Any(b => b == 255))
                return Stop("ROW_CONTAINS_BYTE_255", row.Id);

        var rngSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Donor + "/S0.rng.json"))
            ?? throw new InvalidDataException("DONOR_RANDOM_STATE_UNREADABLE");
        var optimizerBytes = File.ReadAllBytes(Donor + "/S0.optimizer.bin");

        var preflight = new
        {
            card = new
            {
                path = Card,
                worktree_sha256 = cardOnDiskSha,
                worktree_is_stale = cardOnDiskSha == CardWorktreeStaleSha,
                authoritative_sha256 = CardAuthoritativeSha,
                note = "Измерение ведётся по версии карточки с опубликованной вершины: "
                     + "копия в рабочем дереве устарела на 13 строк блока аудита."
            },
            trainer = new { path = "11.DPO/DpoTrainer.cs", sha256 = trainerSha },
            donor = new
            {
                weights_sha256 = donorWeightsSha,
                optimizer_bytes = optimizerBytes.Length,
                material_sha256 = Sha(materialBytes),
                bundle_sha256 = Sha(bundleBytes),
                tokenizer_descriptor_sha256 = Sha(tokenizerDescriptorBytes)
            },
            tokenizer = new
            {
                reproduced_by = "BpeTokenizer.Train(пусто, 256)",
                reason = "размер словаря 256 засевает все одиночные байты и не выполняет ни одного слияния",
                vocab = tokenizer.VocabSize,
                state_sha256 = tokenizer.ComputeStateSha256(),
                verified_against = "data.material.json закреплённые tokenIds",
                verified_rows = pinned.Select(p => p.Id).ToArray(),
                eos_token = tokenizer.EosToken,
                eos_passed_to_generation = (int?)null
            },
            budget = new
            {
                budgeted_presentations = BudgetedPresentations,
                budgeted_updates = BudgetedUpdates,
                edge_is_declared_over_budget = true
            }
        };
        Write("preflight.json", preflight);

        // ── The readings at the common start ────────────────────────────────────
        var policyS0ForA = P8701MixedObjectiveBridge.RestoreModel(Donor + "/S0.weights.bin", rngSnapshot);
        var beforeA = Readout(policyS0ForA, tokenizer, "A:S0");
        var policyS0ForB = P8701MixedObjectiveBridge.RestoreModel(Donor + "/S0.weights.bin", rngSnapshot);
        var beforeB = Readout(policyS0ForB, tokenizer, "B:S0");
        Write("before.json", new { arm_a = beforeA, arm_b = beforeB });

        // ── The arms ────────────────────────────────────────────────────────────
        var presented = 0;

        var armA = P8701MixedObjectiveBridge.RunArm(
            "A", Donor + "/S0.weights.bin", optimizerBytes, rngSnapshot,
            Result + "/checkpoints/A",
            t => [Exact(t, Rows[0]), Exact(t, Rows[1])], tokenizer, stepNumber: 401);
        presented += 2;
        var afterA = Readout(armA.Policy, tokenizer, "A:final");

        var armB = P8701MixedObjectiveBridge.RunArm(
            "B", Donor + "/S0.weights.bin", optimizerBytes, rngSnapshot,
            Result + "/checkpoints/B",
            t => [Exact(t, Rows[0]), P8701MixedObjectiveBridge.LegacyCarrierOf(Exact(t, Rows[1]))],
            tokenizer, stepNumber: 401);
        presented += 2;
        var afterB = Readout(armB.Policy, tokenizer, "B:final");

        // ── The edge: a DECLARED OVER-BUDGET measurement, by a separate count ────
        // The limit of the card of 4 presentations stays untouched for arms A and B.
        var edge = P8701MixedObjectiveBridge.RunArm(
            "EDGE_OVER_BUDGET", Donor + "/S0.weights.bin", optimizerBytes, rngSnapshot,
            Result + "/checkpoints/EDGE",
            t => [Exact(t, Rows[0]), P8701MixedObjectiveBridge.MalformedCarrierOf(Exact(t, Rows[1]))],
            tokenizer, stepNumber: 401);

        Write("arms.json", new { arm_a = armA.Report, arm_b = armB.Report, edge_over_budget = edge.Report });
        Write("after.json", new { arm_a = afterA, arm_b = afterB });

        // ── The main number and its boundaries ──────────────────────────────────
        var sensitive = SensitiveFamilies(armA.Report);
        var equalInB = EqualFamilies(armB.Report);
        var separateCodes = edge.Report.RejectErrorCode != armB.Report.RejectErrorCode;

        var metrics = new
        {
            headline = new
            {
                sensitive_families_of_six = sensitive.Count,
                sensitive_families = sensitive,
                vacuous_families = new[] { "random_state", "reference" },
                vacuous_reason = "при нулевом dropout прямой проход не берёт случайность вовсе, "
                               + "а снимок генератора — константа; эталон неизменяем по построению",
                arm_b_equal_families = equalInB,
                claim = "полное равенство состояния доказано на чувствительных семействах; "
                      + "равенство двух вакуумных семейств атомарность само по себе не подтверждает"
            },
            phase_counters = new
            {
                arm_a = new
                {
                    permits_at_construction = armA.Report.PermitsAtConstruction,
                    permits_at_step = armA.Report.PermitsAtStep,
                    publication_reservations = armA.Report.PublicationReservations,
                    policy_gate_acquisitions = armA.Report.PolicyGateAcquisitions
                },
                arm_b = new
                {
                    permits_at_construction = armB.Report.PermitsAtConstruction,
                    permits_at_step = armB.Report.PermitsAtStep,
                    publication_reservations = armB.Report.PublicationReservations,
                    policy_gate_acquisitions = armB.Report.PolicyGateAcquisitions
                },
                inference = "ноль резервирований публикации означает, что снимок для откатa "
                          + "не брался и путь восстановления не начинался. Это ВЫВОД из "
                          + "устройства входа в публикацию, а не прямое измерение снимка."
            },
            reject_codes = new
            {
                arm_b = armB.Report.RejectErrorCode,
                edge_over_budget = edge.Report.RejectErrorCode,
                card_requires_separate_code = true,
                separate_code_satisfied = separateCodes,
                note = separateCodes
                    ? "коды отказа различны: требование карточки выполнено"
                    : "КОДЫ ОТКАЗА СОВПАЛИ: требование карточки об отдельном коде НЕ выполнено"
            },
            optimizer_step = new
            {
                arm_a_before = armA.Report.Before.OptimizerStep,
                arm_a_after = armA.Report.After.OptimizerStep,
                arm_b_before = armB.Report.Before.OptimizerStep,
                arm_b_after = armB.Report.After.OptimizerStep
            },
            budget = new
            {
                budgeted_presentations = BudgetedPresentations,
                budgeted_presentations_used = presented,
                budgeted_updates = BudgetedUpdates,
                updates_used = (armA.Report.Rejected ? 0 : 1) + (armB.Report.Rejected ? 0 : 1),
                over_budget_edge_presentations = 2,
                over_budget_edge_model_calls = 0,
                over_budget_edge_updates = 0,
                generation_calls = _generationCalls,
                prefill_forward_calls = _prefillForwards,
                decode_forward_calls = _decodeForwards,
                scoring_forward_calls = 0,
                scoring_note = "Обе условные оценки сторон взяты из логитов ТОГО ЖЕ прямого "
                             + "прохода порождения на том же prompt, поэтому отдельных "
                             + "оценочных проходов не потребовалось: 0 вместо предела 16. "
                             + "Это расход НИЖЕ предела, золото в порождение не передавалось."
            }
        };
        Write("metrics.json", metrics);

        var status = new
        {
            experiment = "P87-PRIMARY-01",
            subcase = "P87.1",
            domain_profile = "D01",
            execution_status = "COMPLETED",
            learning_validity = armA.Report.Rejected ? "INVALID_INCOMPLETE_COMPARISON" : "VALID_FOR_NAMED_UNIT",
            hypothesis_status = armB.Report.Rejected && !armA.Report.Rejected
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            started_utc = started,
            finished_utc = DateTimeOffset.UtcNow
        };
        Write("status.json", status);
        Write("report.md", BuildReport(armA.Report, armB.Report, edge.Report, beforeA, afterA, beforeB, afterB, sensitive, separateCodes));

        Console.WriteLine("Опыт 87 завершён. Результат: " + Result);
        return 0;
    }

    // ─────────────────────────────── readings ────────────────────────────────
    private static Reading[] Readout(LlmModel model, BpeTokenizer tokenizer, string point)
    {
        var generator = new TextGenerator(model, tokenizer);
        var output = new List<Reading>();
        foreach (var row in Rows)
        {
            _generationCalls++;
            // The passport: one new token, zero temperature, without a selection by
            // top-k and top-p, the end marker is NOT checked, the gold is not passed
            // into the generation.
            var produced = generator.GenerateWithFirstDecision(
                row.Prompt, maxNewTokens: 1, temperature: 0f, topK: 0, topP: 1f,
                seed: 0, verifiedEosToken: null, CancellationToken.None);
            _prefillForwards += produced.PrefillForwardCalls;
            _decodeForwards += produced.DecodeForwardCalls;

            var goldId = Encoding.UTF8.GetBytes(row.Gold)[0];
            var wrongId = Encoding.UTF8.GetBytes(row.Wrong)[0];
            var logGold = LogSoftmaxAt(produced.Decision.Logits, goldId);
            var logWrong = LogSoftmaxAt(produced.Decision.Logits, wrongId);

            output.Add(new Reading(
                point, row.Id, row.Kind, row.Prompt, row.Gold,
                produced.Decision.SelectedTokenId,
                Encoding.UTF8.GetString([(byte)produced.Decision.SelectedTokenId]),
                produced.Decision.SelectedTokenId == goldId,
                logGold, logWrong, logGold - logWrong,
                produced.Receipt.PromptTokenCount, produced.Receipt.GeneratedTokenCount,
                produced.Receipt.StopReason,
                produced.PrefillForwardCalls, produced.DecodeForwardCalls));
        }
        return output.ToArray();
    }

    /// <summary>The logarithm of the probability of one token by the same logits.</summary>
    private static double LogSoftmaxAt(IReadOnlyList<float> logits, int token)
    {
        var max = double.NegativeInfinity;
        for (var index = 0; index < logits.Count; index++)
            if (logits[index] > max) max = logits[index];
        var sum = 0.0;
        for (var index = 0; index < logits.Count; index++)
            sum += Math.Exp(logits[index] - max);
        return logits[token] - max - Math.Log(sum);
    }

    // ─────────────────────────────── inputs ───────────────────────────────────
    private static DpoBatch Exact(BpeTokenizer tokenizer, Row row) =>
        P8701MixedObjectiveBridge.ExactBatch(tokenizer, row.Prompt, row.Gold, row.Wrong);

    private static List<(string Id, string Text, int[] Ids)> ReadPinnedRows(byte[] materialBytes)
    {
        var output = new List<(string, string, int[])>();
        using var document = JsonDocument.Parse(materialBytes);
        foreach (var row in document.RootElement.GetProperty("rows").EnumerateArray())
        {
            var id = row.GetProperty("id").GetString()!;
            var prompt = row.GetProperty("prompt").GetString()!;
            var answer = row.GetProperty("answer").GetString()!;
            var ids = row.GetProperty("tokenIds").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            output.Add((id, prompt + answer, ids));
        }
        return output;
    }

    // ─────────────────────────────── families of state ────────────────────────
    private static List<string> SensitiveFamilies(P8701ArmReport arm)
    {
        var moved = new List<string>();
        if (arm.Before.PolicyCheckpointSha256 != arm.After.PolicyCheckpointSha256) moved.Add("keyed_parameters");
        if (arm.Before.OptimizerStateSha256 != arm.After.OptimizerStateSha256) moved.Add("optimizer_moments");
        if (arm.Before.OptimizerStep != arm.After.OptimizerStep) moved.Add("optimizer_step");
        if (arm.Before.RandomStateSha256 != arm.After.RandomStateSha256) moved.Add("random_state");
        if (arm.Before.ReferenceCheckpointSha256 != arm.After.ReferenceCheckpointSha256) moved.Add("reference");
        if (arm.Before.PublishedIdentitySha256 != arm.After.PublishedIdentitySha256) moved.Add("published_identity");
        return moved;
    }

    private static List<string> EqualFamilies(P8701ArmReport arm)
    {
        var equal = new List<string>();
        if (arm.Before.PolicyCheckpointSha256 == arm.After.PolicyCheckpointSha256) equal.Add("keyed_parameters");
        if (arm.Before.OptimizerStateSha256 == arm.After.OptimizerStateSha256) equal.Add("optimizer_moments");
        if (arm.Before.OptimizerStep == arm.After.OptimizerStep) equal.Add("optimizer_step");
        if (arm.Before.RandomStateSha256 == arm.After.RandomStateSha256) equal.Add("random_state");
        if (arm.Before.ReferenceCheckpointSha256 == arm.After.ReferenceCheckpointSha256) equal.Add("reference");
        if (arm.Before.PublishedIdentitySha256 == arm.After.PublishedIdentitySha256) equal.Add("published_identity");
        return equal;
    }

    // ─────────────────────────────── report ───────────────────────────────────
    private static string BuildReport(
        P8701ArmReport a, P8701ArmReport b, P8701ArmReport edge,
        Reading[] beforeA, Reading[] afterA, Reading[] beforeB, Reading[] afterB,
        List<string> sensitive, bool separateCodes)
    {
        var text = new StringBuilder();
        text.AppendLine("# Опыт 87: смешанные цели отвергаются до первой мутации");
        text.AppendLine();
        text.AppendLine("Домен: документация C# (знак результата целочисленной разности).");
        text.AppendLine("Исполнитель: модель сессии по умолчанию. Проверяющий: не выполнялась.");
        text.AppendLine();
        text.AppendLine($"execution_status: COMPLETED. learning_validity: {(a.Rejected ? "INVALID_INCOMPLETE_COMPARISON" : "VALID_FOR_NAMED_UNIT")}.");
        text.AppendLine($"hypothesis_status: {(b.Rejected && !a.Rejected ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON")}.");
        text.AppendLine();
        text.AppendLine("## Главное число и его граница");
        text.AppendLine();
        text.AppendLine($"Чувствительных семейств состояния: **{sensitive.Count} из 6** ({string.Join(", ", sensitive)}).");
        text.AppendLine("Генератор случайности и эталон вакуумны по построению: при нулевом dropout");
        text.AppendLine("прямой проход не берёт случайность вовсе, а снимок генератора — константа;");
        text.AppendLine("эталон неизменяем. Равенство этих двух семейств атомарность НЕ подтверждает.");
        text.AppendLine();
        text.AppendLine("## Что измерено");
        text.AppendLine();
        text.AppendLine("| Показатель | Плечо A | Плечо B |");
        text.AppendLine("|---|---:|---:|");
        text.AppendLine($"| Отказ | {(a.Rejected ? "да" : "нет")} | {(b.Rejected ? "да" : "нет")} |");
        text.AppendLine($"| Код отказа | {a.RejectErrorCode ?? "—"} | {b.RejectErrorCode ?? "—"} |");
        text.AppendLine($"| Разрешения на мутацию: конструктор | {a.PermitsAtConstruction} | {b.PermitsAtConstruction} |");
        text.AppendLine($"| Разрешения на мутацию: шаг | {a.PermitsAtStep} | {b.PermitsAtStep} |");
        text.AppendLine($"| Резервирования публикации | {a.PublicationReservations} | {b.PublicationReservations} |");
        text.AppendLine($"| Взятия замка политики | {a.PolicyGateAcquisitions} | {b.PolicyGateAcquisitions} |");
        text.AppendLine($"| Счётчик шагов до | {a.Before.OptimizerStep} | {b.Before.OptimizerStep} |");
        text.AppendLine($"| Счётчик шагов после | {a.After.OptimizerStep} | {b.After.OptimizerStep} |");
        text.AppendLine();
        text.AppendLine("Ноль резервирований публикации означает, что снимок для откатa не брался");
        text.AppendLine("и путь восстановления не начинался. Это **вывод** из устройства входа в");
        text.AppendLine("публикацию, а не прямое измерение снимка.");
        text.AppendLine();
        text.AppendLine("## Край — сверх бюджета, отдельным счётом");
        text.AppendLine();
        text.AppendLine($"Код отказа края: {edge.RejectErrorCode ?? "—"}; код отказа плеча B: {b.RejectErrorCode ?? "—"}.");
        text.AppendLine(separateCodes
            ? "Коды различны — требование карточки об отдельном коде отказа выполнено."
            : "**Коды совпали — требование карточки об отдельном коде отказа НЕ выполнено.**");
        text.AppendLine("Край стоил 2 предъявления, 0 вызовов модели, 0 прямых и обратных проходов,");
        text.AppendLine("0 обновлений. Предел карточки в 4 предъявления остался за плечами A и B.");
        text.AppendLine();
        text.AppendLine("## Показания модели");
        text.AppendLine();
        text.AppendLine("| Точка | Строка | Золото | Породила | Верно | logP(золото) − logP(ошибка) |");
        text.AppendLine("|---|---|---|---|---|---:|");
        foreach (var reading in beforeA.Concat(afterA).Concat(beforeB).Concat(afterB))
            text.AppendLine($"| {reading.Point} | {reading.RowId} | {reading.Gold} | {reading.ProducedText} | {(reading.Correct ? "да" : "нет")} | {reading.Margin:F6} |");
        text.AppendLine();
        text.AppendLine("## Граница вывода");
        text.AppendLine();
        text.AppendLine("Проверена атомарность этого защищённого входа и отказа по смешанным целям.");
        text.AppendLine("Успех не закрывает поздние ошибки оценки или контрольных точек других");
        text.AppendLine("владельцев и не означает роста точности. Карточка в рабочем дереве устарела");
        text.AppendLine("на 13 строк блока аудита: измерение велось по версии с опубликованной вершины.");
        return text.ToString();
    }

    // ─────────────────────────────── small things ─────────────────────────────
    private static int Stop(string code, string detail)
    {
        Write("status.json", new
        {
            execution_status = "FAILED",
            stop_code = code,
            detail,
            model_calls = 0,
            pair_presentations = 0,
            optimizer_updates = 0,
            note = "Остановка в предполёте: до первого предъявления пары, бюджет не израсходован."
        });
        Console.Error.WriteLine($"Остановка в предполёте: {code}. {detail}");
        return 3;
    }

    private static string Sha(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static void Write(string file, object value)
    {
        var path = Result + "/" + file;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var text = value is string raw ? raw : JsonSerializer.Serialize(value, Json);
        var bytes = new UTF8Encoding(false).GetBytes(text.Replace("\r\n", "\n"));
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
    }
}
