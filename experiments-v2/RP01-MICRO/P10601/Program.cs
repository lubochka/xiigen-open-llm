// The host of experiment one hundred and six, the subcase "the corrected semantic target reaches
// the trainable unit" (P106.1), the check profile "Russian → English" (D05).
//
// What is checked by one factor:
//   A: the chosen semantic answer of the training record equals the native parse before the training
//       (the record producer itself puts it there);
//   B: in the same two records ONLY the chosen answer is replaced, with the two assigned
//       corrections; the input, the meaning key, the rejected answer, the identities and the source
//       stay the producer's byte for byte.
//
// The lineage that the experiment must present:
//   the record producer (TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch)
//   → the actual bytes and identities of the training input
//   → the admission of the batch (TranslationMachine.TrainStructuredBatchAsync)
//   → the assigned recipient (SemanticTokenizerUnit.TrainOnExample)
//   → the ordinary reading (SemanticTokenizerUnit.Tokenize) after the training.
//
// The experimental host is allowed throw/try-catch/void, simple data records and its own
// log format (a direct relaxation of the owner). The product code is not changed.

using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;

namespace P10601;

// One answer read by the ordinary reading of the trainable unit.
internal sealed record TokenRow(
    string Word, string WordUtf8Hex, string Lemma, string Pos, string Role, string Concept);

internal sealed record ReadRow(
    int UnitReadSeq, string Stage, string Text, string TextUtf8Hex, string Lang,
    string Pattern, string Signature, string PrefixSignature, string StructureSignature,
    string[] RuleTags, TokenRow[] Tokens);

// The verdict of the only evaluator. The same callable path is used both in
// the calibration and in the acceptance, otherwise the calibration would check another rule.
internal sealed record Verdict(
    string Case,
    string ExpectedPattern, string ActualPattern, bool PatternMatches,
    string ExpectedSignature, string ActualSignature, bool SignatureExactMatches,
    string[] UnknownSignatureComponents,
    bool ActionPresent, bool ObjectPresent, bool NegationPresent);

internal static class Program
{
    private static readonly JsonSerializerOptions Pretty = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The same settings as in the record producer: the enumerations are by names.
    private static readonly JsonSerializerOptions EnumNames = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static int _unitReads;          // ordinary readings of the trainable unit
    private static int _lessons;            // actual lessons of the unit
    private static int _producerTokenize;   // internal parses of the producer (not readings of the unit)
    private static readonly List<string> ExtraBeyondBudget = new();

    private const string T1 = "проверь файл";
    private const string T2 = "файл проверен";
    private const string E1 = "проверь файл.";
    private const string E2 = "файл проверен.";
    private const string Lang = "ru";

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length < 1)
        {
            Console.Error.WriteLine("ОШИБКА: не передан каталог результатов.");
            return 2;
        }

        var r = args[0];
        Directory.CreateDirectory(r);
        Directory.CreateDirectory(Path.Combine(r, "states"));

        try
        {
            Run(r);
            Console.WriteLine("ЭТАПЫ ЗАВЕРШЕНЫ");
            Console.WriteLine($"уроков единицы: {_lessons}; обычных чтений единицы: {_unitReads}; " +
                              $"внутренних разборов производителя: {_producerTokenize}");
            return 0;
        }
        catch (Exception ex)
        {
            var failure = new
            {
                stage_not_completed = true,
                exception_type = ex.GetType().FullName,
                message = ex.Message,
                stack = ex.StackTrace,
                unit_reads_at_failure = _unitReads,
                lessons_at_failure = _lessons
            };
            WriteJson(Path.Combine(r, "99-failure.json"), failure);
            Console.Error.WriteLine($"ЭТАП НЕ ЗАВЕРШЁН: {ex.GetType().Name}: {ex.Message}");
            return 3;
        }
    }

    private static void Run(string r)
    {
        // ── Stage 0. The input of the experiment: the actual bytes of the card's data ──
        var pairs = BuildPairs();
        WriteJson(Path.Combine(r, "00-inputs.json"), new
        {
            experiment = "P106-PRIMARY-01 / P106.1 / D05 (RU_EN)",
            direction = "RU_EN",
            topic = "general",
            signature_mode = TranslationSignatureMode.ExactPair.ToString(),
            signature_mode_note =
                "Карточка и наряд режим подписи не назначают; взято открытое умолчание производителя " +
                "(ExactPair), то есть «батч производителя как есть».",
            train_rows = pairs.Select(p => new
            {
                pair_id = p.Id,
                a_side = p.ASide,
                a_side_utf8_hex = Hex(Encoding.UTF8.GetBytes(p.ASide)),
                source = p.Source,
                direction = p.Direction,
                validation_outcome = p.ValidationOutcome,
                verified_rule_tags = p.VerifiedRuleTags,
                english_side_is_host_scaffolding = true,
                chosen_english = p.Chosen,
                rejected_annotation = p.Rejected
            }),
            exam_rows = new[]
            {
                new { text = E1, utf8_hex = Hex(Encoding.UTF8.GetBytes(E1)), note = "вариант с завершающей точкой" },
                new { text = E2, utf8_hex = Hex(Encoding.UTF8.GetBytes(E2)), note = "вариант с завершающей точкой" }
            },
            assigned_corrections = new[]
            {
                new { pair_id = "P106-t01", pattern = "IMPERATIVE_V", signature = "IMPERATIVE_V|VALIDATE_CHECK|FILE_REF" },
                new { pair_id = "P106-t02", pattern = "SVO", signature = "SVO|FILE_REF|VALIDATE_CHECK" }
            },
            exam_gold_is_not_given_to_learner = true,
            runtime = new
            {
                dotnet = Environment.Version.ToString(),
                os = Environment.OSVersion.ToString(),
                machine_utc = DateTimeOffset.UtcNow
            }
        });

        // ── Stage 1. The calibration of the only evaluator (it does not spend readings of the unit) ──
        CalibrateScorer(r);

        // ── Stage 2. Arm A ───────────────────────────────────────────────────
        var armA = RunArm(r, "A", pairs, applyCorrections: false);

        // ── Stage 3. Arm B ───────────────────────────────────────────────────
        var armB = RunArm(r, "B", pairs, applyCorrections: true);

        // ── Stage 4. The reload of arm B and two exact readings ──────────────
        var reload = RunReload(r, armB.CheckpointJson);

        // ── Stage 5. The negative controls of the admission ──────────────────
        var controls = RunAdmissionControls(r, armB.TrainedRows);

        // ── Stage 6. The panel, the budget, the cost ─────────────────────────
        WritePanelAndBudget(r, armA, armB, reload, controls);
    }

    // ── The card's data fed to the record producer ────────────────────────────
    private static List<TranslationTrainReadyPair> BuildPairs() => new()
    {
        new TranslationTrainReadyPair(
            Id: "P106-t01",
            Source: "p106-simulation-v1",
            Direction: "RU_EN",
            PairFamily: "general",
            Prompt: "translate ru->en",
            ASide: T1,
            // The producer needs the English side for the records of the executor and
            // of the verifier. The semantic record does not depend on it: its chosen
            // answer is built from the parsed sequence and the signature.
            Chosen: "check the file",
            Rejected: "[WRONG: synthetic_missing_translation - missing translation]",
            ValidationOutcome: "train_ready",
            ValidationErrors: null,
            VerifiedRuleTags: null),
        new TranslationTrainReadyPair(
            Id: "P106-t02",
            Source: "p106-simulation-v1",
            Direction: "RU_EN",
            PairFamily: "general",
            Prompt: "translate ru->en",
            ASide: T2,
            Chosen: "the file is checked",
            Rejected: "[WRONG: synthetic_missing_translation - missing translation]",
            ValidationOutcome: "train_ready",
            ValidationErrors: null,
            VerifiedRuleTags: null)
    };

    // ── One arm ───────────────────────────────────────────────────────────────
    private sealed record ArmResult(
        string Arm,
        string StateBeforeHash,
        string StateAfterHash,
        string SemanticBeforeHash,
        string SemanticAfterHash,
        string ExecutorsBeforeHash,
        string ExecutorsAfterHash,
        string VerifierBeforeHash,
        string VerifierAfterHash,
        int RowsTrained,
        ReadRow[] ColdReads,
        ReadRow[] AfterReads,
        Verdict[] Verdicts,
        string CheckpointJson,
        TranslationLearningExample[] TrainedRows,
        long TrainElapsedMs,
        long TrainAllocatedBytes);

    private static ArmResult RunArm(
        string r, string arm, List<TranslationTrainReadyPair> pairs, bool applyCorrections)
    {
        // An empty native memory inside the experiment's host: we neither read nor write
        // the domain's checkpoints in force.
        var machine = new TranslationMachine();
        var unit = TrainedUnitOf(machine);

        var stateBefore = ExportJson(machine);
        var coldReads = Array.Empty<ReadRow>();

        // The cold readings are performed once, on the empty state of arm A.
        // Arm B starts from an independent empty state, whose equality
        // is proven by the hash of the state and not by repeated readings.
        if (arm == "A")
        {
            coldReads = new[]
            {
                Read(unit, "cold", T1), Read(unit, "cold", T2),
                Read(unit, "cold", E1), Read(unit, "cold", E2)
            };
            WriteJson(Path.Combine(r, "10-cold-reads.json"), new
            {
                note = "обычное чтение обучаемой единицы до любого урока, память пуста",
                reads = coldReads
            });
        }

        // The batch is assembled by the real record producer.
        var batchId = $"p106-{arm.ToLowerInvariant()}-20261102";
        var produced = TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(batchId, pairs);
        _producerTokenize += pairs.Count;

        // We take only the semantic records: by the card the executor and the verifier
        // are not trained and do not change.
        var semantic = produced.Examples
            .Where(e => string.Equals(e.UnitId, TranslationUnitIds.SemanticTokenizer, StringComparison.Ordinal))
            .ToArray();

        if (semantic.Length != 2)
            throw new InvalidOperationException(
                $"Ожидались ровно 2 смысловые записи, получено {semantic.Length}.");

        var rows = applyCorrections
            ? semantic.Select(WithAssignedCorrection).ToArray()
            : semantic;

        var batch = new TranslationLearningBatch(
            BatchId: batchId,
            DomainTag: produced.DomainTag,
            Examples: rows,
            SourceIds: produced.SourceIds);

        WriteJson(Path.Combine(r, $"2{(arm == "A" ? 0 : 5)}-arm-{arm}-trained-rows.json"), new
        {
            arm,
            batch_id = batchId,
            produced_examples_total = produced.Examples.Count,
            produced_example_ids = produced.Examples.Select(e => new { e.ExampleId, e.UnitId }),
            trained_rows_filtered_to_semantic_only = true,
            only_chosen_answer_replaced = applyCorrections,
            rows = rows.Select((e, i) => new
            {
                e.ExampleId,
                e.UnitId,
                e.FlowId,
                e.SourceId,
                e.RejectedType,
                e.HeldOut,
                e.SemanticSignature,
                semantic_signature_is_native_query_key = true,
                input_json = e.InputJson,
                input_json_utf8_hex = Hex(Encoding.UTF8.GetBytes(e.InputJson)),
                chosen_output_json = e.ChosenOutputJson,
                chosen_output_json_utf8_hex = Hex(Encoding.UTF8.GetBytes(e.ChosenOutputJson)),
                producer_chosen_output_json = semantic[i].ChosenOutputJson,
                rejected_output_json = e.RejectedOutputJson
            })
        });

        // The training through the real admission of the batch.
        var allocBefore = GC.GetTotalAllocatedBytes(precise: false);
        var sw = Stopwatch.StartNew();
        var trainResult = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
        sw.Stop();
        var allocAfter = GC.GetTotalAllocatedBytes(precise: false);

        if (!trainResult.IsSuccess)
            throw new InvalidOperationException(
                $"Допуск партии плеча {arm} отказал: {trainResult.ErrorCode} / {trainResult.ErrorMessage}");

        _lessons += trainResult.Value!.RowsTrained;

        var stateAfter = ExportJson(machine);

        // The ordinary reading after the training: the same method that the working
        // adapter of the direction calls, on the same trained instance of the unit.
        var afterReads = new[]
        {
            Read(unit, $"arm-{arm}-after", T1), Read(unit, $"arm-{arm}-after", T2),
            Read(unit, $"arm-{arm}-after", E1), Read(unit, $"arm-{arm}-after", E2)
        };

        // The acceptance by the same evaluator as the calibration.
        var verdicts = new[]
        {
            Judge($"arm-{arm}/exact-train/P106-t01", afterReads[0], "IMPERATIVE_V", "IMPERATIVE_V|VALIDATE_CHECK|FILE_REF"),
            Judge($"arm-{arm}/exact-train/P106-t02", afterReads[1], "SVO", "SVO|FILE_REF|VALIDATE_CHECK"),
            Judge($"arm-{arm}/new-composition/point-variant-1", afterReads[2], "IMPERATIVE_V", "IMPERATIVE_V|VALIDATE_CHECK|FILE_REF"),
            Judge($"arm-{arm}/new-composition/point-variant-2", afterReads[3], "SVO", "SVO|FILE_REF|VALIDATE_CHECK")
        };

        WriteJson(Path.Combine(r, $"2{(arm == "A" ? 1 : 6)}-arm-{arm}-reads-and-verdicts.json"), new
        {
            arm,
            rows_trained = trainResult.Value!.RowsTrained,
            promoted_unit_ids = trainResult.Value!.PromotedUnitIds,
            accuracy_before = trainResult.Value!.AccuracyBefore,
            accuracy_after = trainResult.Value!.AccuracyAfter,
            accuracy_after_note =
                "Это собственный показатель партии продукта (покрытие единиц, отложенных строк в партии нет). " +
                "Точностью обучения он не является.",
            reads = afterReads,
            verdicts
        });

        File.WriteAllText(Path.Combine(r, "states", $"arm-{arm}-before.json"), stateBefore, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(r, "states", $"arm-{arm}-after.json"), stateAfter, new UTF8Encoding(false));

        return new ArmResult(
            arm,
            Sha(stateBefore), Sha(stateAfter),
            Sha(Section(stateBefore, "semantic_tokenizer")), Sha(Section(stateAfter, "semantic_tokenizer")),
            Sha(Section(stateBefore, "executors")), Sha(Section(stateAfter, "executors")),
            Sha(Section(stateBefore, "quality_verifier")), Sha(Section(stateAfter, "quality_verifier")),
            trainResult.Value!.RowsTrained,
            coldReads, afterReads, verdicts,
            stateAfter, rows,
            sw.ElapsedMilliseconds, allocAfter - allocBefore);
    }

    // We replace ONLY the chosen answer. Everything else is from the producer.
    private static TranslationLearningExample WithAssignedCorrection(TranslationLearningExample e)
    {
        var corrected = e.ExampleId.StartsWith("P106-t01", StringComparison.Ordinal)
            ? new TokenizerOutput(SentencePattern.IMPERATIVE_V, "IMPERATIVE_V|VALIDATE_CHECK|FILE_REF")
            : new TokenizerOutput(SentencePattern.SVO, "SVO|FILE_REF|VALIDATE_CHECK");

        return e with { ChosenOutputJson = JsonSerializer.Serialize(corrected, EnumNames) };
    }

    // ── The reload of arm B's state and two exact readings ────────────────────
    private sealed record ReloadResult(
        string FileSha, bool ImportSucceeded, string ImportCode, ReadRow[] Reads, Verdict[] Verdicts,
        string ReloadedSemanticHash);

    private static ReloadResult RunReload(string r, string checkpointJson)
    {
        var path = Path.Combine(r, "states", "arm-B-after-reloaded-from.json");
        File.WriteAllText(path, checkpointJson, new UTF8Encoding(false));

        var checkpoint = JsonSerializer.Deserialize<TranslationMachineCheckpoint>(
            File.ReadAllText(path), TranslationCheckpointJsonOptions.Standard)
            ?? throw new InvalidOperationException("Контрольная точка плеча B не читается обратно.");

        var fresh = new TranslationMachine();
        var import = fresh.ImportCheckpoint(checkpoint);
        if (!import.IsSuccess)
            throw new InvalidOperationException(
                $"Восстановление состояния плеча B отказало: {import.ErrorCode} / {import.ErrorMessage}");

        var unit = TrainedUnitOf(fresh);
        var reads = new[]
        {
            Read(unit, "arm-B-reload-exact", T1),
            Read(unit, "arm-B-reload-exact", T2)
        };

        var verdicts = new[]
        {
            Judge("arm-B-reload/exact-train/P106-t01", reads[0], "IMPERATIVE_V", "IMPERATIVE_V|VALIDATE_CHECK|FILE_REF"),
            Judge("arm-B-reload/exact-train/P106-t02", reads[1], "SVO", "SVO|FILE_REF|VALIDATE_CHECK")
        };

        var reloadedState = ExportJson(fresh);
        WriteJson(Path.Combine(r, "30-arm-B-reload.json"), new
        {
            note = "новая машина, восстановление открытым ImportCheckpoint, новых уроков 0",
            source_file = path,
            source_file_sha256 = Sha(File.ReadAllText(path)),
            import_succeeded = import.IsSuccess,
            reads,
            verdicts,
            reloaded_semantic_section_sha256 = Sha(Section(reloadedState, "semantic_tokenizer"))
        });

        return new ReloadResult(Sha(File.ReadAllText(path)), import.IsSuccess, import.ErrorCode, reads, verdicts,
            Sha(Section(reloadedState, "semantic_tokenizer")));
    }

    // ── The negative controls of the admission ────────────────────────────────
    private sealed record ControlResult(string Name, bool Rejected, string Code, string Detail, bool StateUnchanged);

    private static ControlResult[] RunAdmissionControls(string r, TranslationLearningExample[] bRows)
    {
        var results = new List<ControlResult>();

        // Control 1: an unreadable text of the corrected answer.
        results.Add(OneControl(
            "chosen_json_syntax_broken",
            bRows[0] with { ChosenOutputJson = "{\"Pattern\":\"IMPERATIVE_V\"," }));

        // Control 2: the text is readable, but the value of the pattern is outside the enumeration.
        results.Add(OneControl(
            "chosen_json_enum_invalid",
            bRows[0] with { ChosenOutputJson = "{\"Pattern\":\"NOT_A_PATTERN\",\"Signature\":\"X|Y\"}" }));

        WriteJson(Path.Combine(r, "40-negative-controls.json"), new
        {
            note = "каждый контроль — отдельная одноразовая машина с пустой памятью; уроков не тратит",
            controls = results
        });

        return results.ToArray();
    }

    private static ControlResult OneControl(string name, TranslationLearningExample row)
    {
        var machine = new TranslationMachine();
        var before = Sha(Section(ExportJson(machine), "semantic_tokenizer"));

        var batch = new TranslationLearningBatch(
            BatchId: $"p106-control-{name}",
            DomainTag: TranslationMachine.DomainTag,
            Examples: new[] { row },
            SourceIds: new[] { row.SourceId });

        bool rejected;
        string code;
        string detail;
        try
        {
            var res = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
            rejected = !res.IsSuccess;
            code = res.IsSuccess ? "ACCEPTED" : res.ErrorCode;
            detail = res.IsSuccess
                ? $"партия принята, обучено строк: {res.Value!.RowsTrained}"
                : res.ErrorMessage;
            if (res.IsSuccess)
            {
                _lessons += res.Value!.RowsTrained;
                if (res.Value!.RowsTrained > 0)
                    ExtraBeyondBudget.Add($"контроль {name}: принят урок сверх бюджета ({res.Value!.RowsTrained})");
            }
        }
        catch (Exception ex)
        {
            rejected = true;
            code = ex.GetType().Name;
            detail = ex.Message;
        }

        var after = Sha(Section(ExportJson(machine), "semantic_tokenizer"));
        return new ControlResult(name, rejected, code, detail, string.Equals(before, after, StringComparison.Ordinal));
    }

    // ── The calibration of the only evaluator ─────────────────────────────────
    private static void CalibrateScorer(string r)
    {
        ReadRow Synthetic(string pattern, string signature) => new(
            0, "scorer-calibration", "(калибровочный случай)", "-", "-",
            pattern, signature, signature, signature,
            Array.Empty<string>(),
            new[] { new TokenRow("проверь", "-", "проверь", "VERB", "IMPERATIVE", "VALIDATE_CHECK") });

        const string expP = "IMPERATIVE_V";
        const string expS = "IMPERATIVE_V|VALIDATE_CHECK|FILE_REF";

        var cases = new[]
        {
            Judge("calibration/canonical-correct", Synthetic(expP, expS), expP, expS),
            Judge("calibration/right-pattern-wrong-signature", Synthetic(expP, "IMPERATIVE_V|VALIDATE_CHECK"), expP, expS),
            Judge("calibration/corrupted-pattern", Synthetic("SVO", expS), expP, expS),
            Judge("calibration/corrupted-signature-one-char", Synthetic(expP, "IMPERATIVE_V|VALIDATE_CHECK|FILE_REG"), expP, expS)
        };

        var passed =
            cases[0].PatternMatches && cases[0].SignatureExactMatches &&
            cases[0].UnknownSignatureComponents.Contains("FILE_REF") &&
            cases[1].PatternMatches && !cases[1].SignatureExactMatches &&
            !cases[2].PatternMatches &&
            !cases[3].SignatureExactMatches;

        WriteJson(Path.Combine(r, "05-scorer-calibration.json"), new
        {
            note = "калибровка и приёмка идут через один и тот же вызываемый путь Judge(...)",
            mutation_must_change_verdict = true,
            calibration_passed = passed,
            cases
        });

        if (!passed)
            throw new InvalidOperationException("Оценщик не прошёл калибровку: порча входа не изменила вердикт.");
    }

    // The only evaluator. It is used both in the calibration and in the acceptance.
    private static Verdict Judge(string caseName, ReadRow read, string expectedPattern, string expectedSignature)
    {
        var unknown = read.Signature
            .Split('|', StringSplitOptions.RemoveEmptyEntries)
            .Where(c => !IsKnownSignatureComponent(c))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return new Verdict(
            Case: caseName,
            ExpectedPattern: expectedPattern,
            ActualPattern: read.Pattern,
            PatternMatches: string.Equals(read.Pattern, expectedPattern, StringComparison.Ordinal),
            ExpectedSignature: expectedSignature,
            ActualSignature: read.Signature,
            SignatureExactMatches: string.Equals(read.Signature, expectedSignature, StringComparison.Ordinal),
            UnknownSignatureComponents: unknown,
            ActionPresent: read.Tokens.Any(t => t.Pos == "VERB"),
            ObjectPresent: read.Tokens.Any(t =>
                t.Pos is "NOUN" or "NOUN_GEN" or "CODE_IDENTIFIER" or "TECH_TERM"),
            NegationPresent: read.Tokens.Any(t =>
                string.Equals(t.Word, "не", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.Lemma, "не", StringComparison.OrdinalIgnoreCase)));
    }

    // A component of the signature counts as known only if it is the name of a sentence
    // pattern, the name of a product concept or a tag of a rule/pair.
    private static bool IsKnownSignatureComponent(string component)
    {
        if (Enum.TryParse<SentencePattern>(component, ignoreCase: false, out _)) return true;
        if (Enum.TryParse<SemanticConcept>(component, ignoreCase: false, out _)) return true;
        if (component.StartsWith("RU:", StringComparison.Ordinal)) return true;
        if (component.StartsWith("RULE:", StringComparison.Ordinal)) return true;
        if (component.StartsWith("PAIR:", StringComparison.Ordinal)) return true;
        return false;
    }

    // ── The panel, the budget, the cost ───────────────────────────────────────
    private static void WritePanelAndBudget(
        string r, ArmResult a, ArmResult b, ReloadResult reload, ControlResult[] controls)
    {
        var proc = Process.GetCurrentProcess();

        WriteJson(Path.Combine(r, "50-panel-and-budget.json"), new
        {
            budget = new
            {
                planned_unit_lessons = 4,
                actual_unit_lessons = _lessons,
                planned_unit_reads = 14,
                actual_unit_reads = _unitReads,
                planned_reads_breakdown = "4 холодных + 4 плечо A + 4 плечо B + 2 после перезагрузки",
                producer_internal_native_tokenizations = _producerTokenize,
                producer_internal_note =
                    "это разборы внутри производителя записей на его собственном экземпляре разборщика, " +
                    "не чтения обучаемой единицы",
                extra_beyond_budget = ExtraBeyondBudget
            },
            equal_empty_start = new
            {
                arm_a_state_before_sha256 = a.StateBeforeHash,
                arm_b_state_before_sha256 = b.StateBeforeHash,
                semantic_section_equal = string.Equals(a.SemanticBeforeHash, b.SemanticBeforeHash, StringComparison.Ordinal),
                note = "равенство смыслового раздела до обучения доказывает одинаковый пустой старт без лишних чтений"
            },
            executor_and_verifier_unchanged = new
            {
                arm_a_executors_unchanged = string.Equals(a.ExecutorsBeforeHash, a.ExecutorsAfterHash, StringComparison.Ordinal),
                arm_a_verifier_unchanged = string.Equals(a.VerifierBeforeHash, a.VerifierAfterHash, StringComparison.Ordinal),
                arm_b_executors_unchanged = string.Equals(b.ExecutorsBeforeHash, b.ExecutorsAfterHash, StringComparison.Ordinal),
                arm_b_verifier_unchanged = string.Equals(b.VerifierBeforeHash, b.VerifierAfterHash, StringComparison.Ordinal),
                hashes = new
                {
                    a_executors_before = a.ExecutorsBeforeHash, a_executors_after = a.ExecutorsAfterHash,
                    a_verifier_before = a.VerifierBeforeHash, a_verifier_after = a.VerifierAfterHash,
                    b_executors_before = b.ExecutorsBeforeHash, b_executors_after = b.ExecutorsAfterHash,
                    b_verifier_before = b.VerifierBeforeHash, b_verifier_after = b.VerifierAfterHash
                }
            },
            panel = new
            {
                exact_train_controls = new
                {
                    rows = 2,
                    arm_a_pattern_matches_correction = a.Verdicts.Take(2).Count(v => v.PatternMatches),
                    arm_b_pattern_matches_correction = b.Verdicts.Take(2).Count(v => v.PatternMatches),
                    arm_a_signature_exact = a.Verdicts.Take(2).Count(v => v.SignatureExactMatches),
                    arm_b_signature_exact = b.Verdicts.Take(2).Count(v => v.SignatureExactMatches),
                    degeneracy_floor = "постоянный ответ даёт не более 1 из 2 по образцу"
                },
                new_compositions = new
                {
                    rows = 2,
                    arm_a_pattern_matches_correction = a.Verdicts.Skip(2).Count(v => v.PatternMatches),
                    arm_b_pattern_matches_correction = b.Verdicts.Skip(2).Count(v => v.PatternMatches),
                    arm_b_signature_exact = b.Verdicts.Skip(2).Count(v => v.SignatureExactMatches),
                    degeneracy_floor = "постоянный ответ даёт не более 1 из 2 по образцу"
                },
                lawfulness_observation = new
                {
                    note = "наблюдение состава разбора, не доказательство смысла",
                    cold = a.ColdReads.Select(x => new { x.Text, action = x.Tokens.Any(t => t.Pos == "VERB"), obj = x.Tokens.Any(t => t.Pos is "NOUN" or "NOUN_GEN"), negation = false }),
                    arm_b_after = b.Verdicts.Select(v => new { v.Case, v.ActionPresent, v.ObjectPresent, v.NegationPresent })
                },
                refusals = new
                {
                    admission_controls_total = controls.Length,
                    rejected = controls.Count(c => c.Rejected),
                    state_unchanged_after_rejection = controls.Count(c => c.StateUnchanged)
                },
                unknown_signature_components_seen = b.Verdicts
                    .SelectMany(v => v.UnknownSignatureComponents)
                    .Distinct(StringComparer.Ordinal)
                    .ToArray()
            },
            retention_checked_immediately_after_intervention = new
            {
                arm_b_reload_pattern_matches = reload.Verdicts.Count(v => v.PatternMatches),
                arm_b_reload_signature_exact = reload.Verdicts.Count(v => v.SignatureExactMatches),
                reloaded_semantic_section_equals_arm_b = string.Equals(
                    reload.ReloadedSemanticHash, b.SemanticAfterHash, StringComparison.Ordinal)
            },
            cost_observations = new
            {
                note = "наблюдения без установленной причинности; один запуск, короткое измерение",
                arm_a_train_elapsed_ms = a.TrainElapsedMs,
                arm_b_train_elapsed_ms = b.TrainElapsedMs,
                arm_a_train_allocated_bytes = a.TrainAllocatedBytes,
                arm_b_train_allocated_bytes = b.TrainAllocatedBytes,
                process_peak_working_set_bytes = proc.PeakWorkingSet64,
                model_layers_total = "N/A — обучаемая память единицы, нейронных слоёв нет",
                model_layers_trainable = "N/A — та же причина",
                unit_flow_levels = "уровень единицы (ILogicalUnit-класс обучаемой единицы); уровень потока не исполнялся",
                optimizer_updates = "N/A — оптимизатора в этом механизме нет"
            }
        });
    }

    // ── Auxiliary ─────────────────────────────────────────────────────────────

    // The ordinary reading of the trainable unit with the budget counter.
    private static ReadRow Read(SemanticTokenizerUnit unit, string stage, string text)
    {
        _unitReads++;
        var seq = unit.Tokenize(text, Lang);
        return new ReadRow(
            _unitReads, stage, text, Hex(Encoding.UTF8.GetBytes(text)), Lang,
            seq.Pattern.ToString(), seq.Signature, seq.PrefixSignature, seq.StructureSignature,
            seq.RuleTags.ToArray(),
            seq.Tokens.Select(t => new TokenRow(
                t.Word, Hex(Encoding.UTF8.GetBytes(t.Word)), t.Lemma,
                t.Pos.ToString(), t.Role, t.Concept.ToString())).ToArray());
    }

    // The narrow native shim inside the experiment's host: it takes a reference to the very
    // trained instance of the unit that the working adapter of the direction
    // receives. The training goes through the open admission of the batch, what is read is the open
    // method Tokenize. The state is not written by this path.
    private static SemanticTokenizerUnit TrainedUnitOf(TranslationMachine machine)
    {
        var field = typeof(TranslationMachine).GetField(
            "_runtime", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Поле _runtime не найдено.");
        var runtime = field.GetValue(machine)
            ?? throw new InvalidOperationException("Поле _runtime пусто.");
        var property = runtime.GetType().GetProperty(
            "SemanticTokenizer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Свойство SemanticTokenizer не найдено.");
        return (SemanticTokenizerUnit)(property.GetValue(runtime)
            ?? throw new InvalidOperationException("Обучаемая единица пуста."));
    }

    private static string ExportJson(TranslationMachine machine)
    {
        var export = machine.ExportCheckpoint();
        if (!export.IsSuccess)
            throw new InvalidOperationException(
                $"Выгрузка состояния отказала: {export.ErrorCode} / {export.ErrorMessage}");
        return JsonSerializer.Serialize(export.Value!, TranslationCheckpointJsonOptions.Standard);
    }

    // Returns the text of one section of the state; the sections without a time stamp
    // are used for the comparisons "changed / did not change".
    private static string Section(string checkpointJson, string sectionName)
    {
        using var doc = JsonDocument.Parse(checkpointJson);
        return doc.RootElement.TryGetProperty(sectionName, out var section)
            ? section.GetRawText()
            : $"(раздел {sectionName} отсутствует)";
    }

    private static void WriteJson(string path, object value)
        => File.WriteAllText(path, JsonSerializer.Serialize(value, Pretty), new UTF8Encoding(false));

    private static string Sha(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
}
