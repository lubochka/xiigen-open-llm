// The host of experiment one hundred and eleven. The passport P111-PRIMARY-01, subcase P111.1,
// check profile D08 "The sequence of actions of a Unit/Flow".
//
// In simple words: two trained units answer ONE AND THE SAME text
// of the request "approve report" differently, the first "review", the second "archive".
// Then a correction of the answer comes. The experiment checks whose memory changes
// from it: that of the owner that actually gave the answer or simply
// of the first registered one.
//
// The relaxation of the card for an experimental host is applied: throw/try-catch,
// simple data objects and an own journal format are admissible here.
// The product code does not change by a single byte.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

namespace P11101;

// The ledger of the actual calls. The field "why" explains the expense but does NOT
// subtract it from the total count.
internal sealed class CallLedger
{
    private readonly List<object> _trace = [];
    private readonly Dictionary<string, int> _calls = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<string>> _uniqueInputs = new(StringComparer.Ordinal);

    public void Record(string category, string purpose, string inputKey, string scope)
    {
        var key = scope + "/" + category;
        _calls[key] = _calls.TryGetValue(key, out var n) ? n + 1 : 1;
        if (!_uniqueInputs.TryGetValue(key, out var set))
        {
            set = new HashSet<string>(StringComparer.Ordinal);
            _uniqueInputs[key] = set;
        }
        set.Add(inputKey);
        _trace.Add(new
        {
            ordinal = _trace.Count + 1,
            scope,
            category,
            purpose,
            input_key = inputKey,
            utc = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture)
        });
    }

    public int Count(string scope, string category)
        => _calls.TryGetValue(scope + "/" + category, out var n) ? n : 0;

    // The number of DIFFERENT inputs: this is not the same as the number of calls.
    public int UniqueInputs(string scope, string category)
        => _uniqueInputs.TryGetValue(scope + "/" + category, out var set) ? set.Count : 0;

    public object Snapshot() => new
    {
        counts = _calls.OrderBy(p => p.Key, StringComparer.Ordinal)
                       .ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal),
        unique_inputs = _uniqueInputs.OrderBy(p => p.Key, StringComparer.Ordinal)
                       .ToDictionary(p => p.Key, p => p.Value.Count, StringComparer.Ordinal),
        trace = _trace
    };
}

// One obligatory check: a raw observation, an independently brought
// expectation, the stage, the reason and the result of their comparison.
internal sealed class CheckRecord
{
    public string CheckId = "";
    public bool CheckPassed;
    public object? RawActual;
    public object? FrozenExpected;
    public string Stage = "";
    public string Reason = "";

    public object ToJson() => new
    {
        check_id = CheckId, check_passed = CheckPassed,
        raw_actual = RawActual, frozen_expected = FrozenExpected,
        stage = Stage, reason = Reason
    };
}

// The identity of the state of one owner. Every family has its own sensitivity
// to the factor being studied, and it is recorded explicitly.
internal sealed class OwnerStateIdentity
{
    public string OwnerId = "";
    public int ObjectIdentity;
    public string ManifestStructuralSha = "";
    public double ManifestTrainingTimeMs;
    public long ManifestAllocationBytes;
    public int ManifestExampleCount;
    public string CorpusProvenanceSha = "";
    public string CorpusProvenanceText = "";
    public string AnswerReadoutLiteral = "";
    public double AnswerReadoutConfidence;
    public string AnswerReadoutSha = "";
    public string[] AnswerEvidenceIds = [];
    // A byte output of the trained vocabulary and of the neighbour index is unavailable: the
    // trained unit has no public way to give them out, and changing the accessibility
    // of the product code is forbidden. An invented fingerprint is forbidden too.
    public string TokenizerStateBytesSha = "unavailable:no-public-exporter-on-trained-unit";
    public string IndexStateBytesSha = "unavailable:no-public-exporter-on-trained-unit";

    public object ToJson() => new
    {
        owner_id = OwnerId,
        object_identity = ObjectIdentity,
        manifest_structural_sha256 = ManifestStructuralSha,
        manifest_training_time_ms = ManifestTrainingTimeMs,
        manifest_allocation_bytes = ManifestAllocationBytes,
        manifest_training_example_count = ManifestExampleCount,
        corpus_provenance_sha256 = CorpusProvenanceSha,
        corpus_provenance_text = CorpusProvenanceText,
        answer_readout_literal = AnswerReadoutLiteral,
        answer_readout_confidence = AnswerReadoutConfidence,
        answer_readout_sha256 = AnswerReadoutSha,
        answer_evidence_ids = AnswerEvidenceIds,
        tokenizer_state_bytes_sha256 = TokenizerStateBytesSha,
        index_state_bytes_sha256 = IndexStateBytesSha
    };

    // The difference is counted by the families PROVEN SENSITIVE to the factor:
    // the identity of the memory object and the actual reading of an answer by the ordinary
    // consumer. The structural description is insensitive by its design to a correction of only
    // the target answer, the byte output is not measured.
    public static bool DiffersInSensitiveFamilies(OwnerStateIdentity a, OwnerStateIdentity b)
        => a.ObjectIdentity != b.ObjectIdentity
        || !string.Equals(a.AnswerReadoutSha, b.AnswerReadoutSha, StringComparison.Ordinal);
}

// The receipt of one delivery of a reward. This is PURE DATA: the checker below
// receives only it and knows neither the name of the arm nor the expected outcome.
internal sealed class DeliveryReceipt
{
    public string RunId = "";
    public string CaseId = "";
    public string FeedbackId = "";
    public string SelectedId = "";
    public string UpdatedId = "";
    // The independently brought right answer from the passport: it is NOT derived from
    // the actual answer of the model being checked.
    public string FrozenExpectedTarget = "";
    public string[] RegisteredOwners = [];
    public int OwnerCountBefore;
    public int OwnerCountAfter;
    public int RegistryVersionBefore;
    public int RegistryVersionAfter;
    public Dictionary<string, OwnerStateIdentity> Before = new(StringComparer.Ordinal);
    public Dictionary<string, OwnerStateIdentity> After = new(StringComparer.Ordinal);
    public bool FitAttempted;
    public bool PublishPerformed;
    public string RejectReasonCode = "";
    public string RejectStage = "";

    // A deep copy for the controls of corruption: the original receipt is not touched.
    public DeliveryReceipt Copy()
    {
        var c = new DeliveryReceipt
        {
            RunId = RunId, CaseId = CaseId, FeedbackId = FeedbackId,
            SelectedId = SelectedId, UpdatedId = UpdatedId,
            FrozenExpectedTarget = FrozenExpectedTarget,
            RegisteredOwners = [.. RegisteredOwners],
            OwnerCountBefore = OwnerCountBefore, OwnerCountAfter = OwnerCountAfter,
            RegistryVersionBefore = RegistryVersionBefore, RegistryVersionAfter = RegistryVersionAfter,
            FitAttempted = FitAttempted, PublishPerformed = PublishPerformed,
            RejectReasonCode = RejectReasonCode, RejectStage = RejectStage
        };
        foreach (var p in Before) c.Before[p.Key] = Program.CloneIdentity(p.Value);
        foreach (var p in After) c.After[p.Key] = Program.CloneIdentity(p.Value);
        return c;
    }

    public object ToJson() => new
    {
        run_id = RunId, case_id = CaseId, feedback_id = FeedbackId,
        selected_id = SelectedId, updated_id = UpdatedId,
        frozen_expected_target = FrozenExpectedTarget,
        registered_owners = RegisteredOwners,
        owner_count_before = OwnerCountBefore, owner_count_after = OwnerCountAfter,
        registry_version_before = RegistryVersionBefore, registry_version_after = RegistryVersionAfter,
        fit_attempted = FitAttempted, publish_performed = PublishPerformed,
        reject_reason_code = RejectReasonCode, reject_stage = RejectStage,
        before = Before.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value.ToJson(), StringComparer.Ordinal),
        after = After.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value.ToJson(), StringComparer.Ordinal)
    };
}

internal sealed class AddressingVerdict
{
    public string Verdict = "";
    public List<string> Reasons = [];
    public List<string> ChangedOwners = [];
    public object ToJson() => new { verdict = Verdict, reasons = Reasons, changed_owners = ChangedOwners };
}

// An independent check of the addressing. The rules are frozen BEFORE the results
// are received. The checker receives NEITHER the name of the arm, NOR the name of the mutation, NOR
// the expected outcome, NOR a ready "yes/no" from the dispatcher, and does NOT recompute
// the right answer by the content of the receipt: the right answer is brought
// by the passport in a separate field.
internal static class AddressingVerifier
{
    public static AddressingVerdict Verify(DeliveryReceipt r)
    {
        var v = new AddressingVerdict();

        // Which owners changed by the families proven sensitive.
        foreach (var ownerId in r.Before.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            if (!r.After.TryGetValue(ownerId, out var after))
            {
                v.Verdict = "INCONSISTENT_RECEIPT";
                v.Reasons.Add($"владелец {ownerId} есть в состоянии «до» и отсутствует в состоянии «после»");
                return v;
            }
            if (OwnerStateIdentity.DiffersInSensitiveFamilies(r.Before[ownerId], after))
                v.ChangedOwners.Add(ownerId);
        }

        // Rule 1. The number of owners is not changed by a delivery of a reward.
        if (r.OwnerCountBefore != r.OwnerCountAfter)
        {
            v.Verdict = "INCONSISTENT_RECEIPT";
            v.Reasons.Add($"число владельцев изменилось: {r.OwnerCountBefore} -> {r.OwnerCountAfter}");
            return v;
        }

        // Rule 2. A refusal before training must leave ALL memories the former ones.
        if (!r.PublishPerformed)
        {
            if (v.ChangedOwners.Count != 0)
            {
                v.Verdict = "INCONSISTENT_RECEIPT";
                v.Reasons.Add($"отказ без публикации изменил памяти: {v.ChangedOwners.Count} ({string.Join(", ", v.ChangedOwners)})");
                return v;
            }
            if (r.FitAttempted)
            {
                v.Verdict = "INCONSISTENT_RECEIPT";
                v.Reasons.Add("обучение было начато, хотя публикация не состоялась: отказ обязан произойти ДО обучения");
                return v;
            }
            if (r.RegistryVersionBefore != r.RegistryVersionAfter)
            {
                v.Verdict = "INCONSISTENT_RECEIPT";
                v.Reasons.Add("версия реестра изменилась без публикации");
                return v;
            }
            v.Verdict = "REJECTED_BEFORE_FIT_STATE_PRESERVED";
            v.Reasons.Add($"отказ на стадии «{r.RejectStage}» с причиной «{r.RejectReasonCode}»; обе памяти прежние");
            return v;
        }

        // Rule 3. A publication that took place must change EXACTLY one owner.
        if (v.ChangedOwners.Count != 1)
        {
            v.Verdict = "INCONSISTENT_RECEIPT";
            v.Reasons.Add($"после одной публикации изменилось владельцев: {v.ChangedOwners.Count} ({string.Join(", ", v.ChangedOwners)}); ожидается ровно один");
            return v;
        }

        // Rule 4. The declared updated owner must match the one that actually changed.
        var actuallyChanged = v.ChangedOwners[0];
        if (!string.Equals(r.UpdatedId, actuallyChanged, StringComparison.Ordinal))
        {
            v.Verdict = "INCONSISTENT_RECEIPT";
            v.Reasons.Add($"квитанция заявляет обновление «{r.UpdatedId}», а фактически изменилась память «{actuallyChanged}»");
            return v;
        }

        // Rule 5. All other owners must give the same literal
        // answer and stay the same memory object.
        foreach (var ownerId in r.Before.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            if (string.Equals(ownerId, actuallyChanged, StringComparison.Ordinal)) continue;
            var b = r.Before[ownerId];
            var a = r.After[ownerId];
            if (!string.Equals(b.AnswerReadoutLiteral, a.AnswerReadoutLiteral, StringComparison.Ordinal))
            {
                v.Verdict = "INCONSISTENT_RECEIPT";
                v.Reasons.Add($"чужая память «{ownerId}» изменила ответ: «{b.AnswerReadoutLiteral}» -> «{a.AnswerReadoutLiteral}»");
                return v;
            }
            if (b.ObjectIdentity != a.ObjectIdentity)
            {
                v.Verdict = "INCONSISTENT_RECEIPT";
                v.Reasons.Add($"чужая память «{ownerId}» заменена другим объектом");
                return v;
            }
        }

        // Rule 6. The updated owner must answer with the independently
        // brought right answer.
        var updatedAnswer = r.After[actuallyChanged].AnswerReadoutLiteral;
        if (!string.Equals(updatedAnswer, r.FrozenExpectedTarget, StringComparison.Ordinal))
        {
            v.Verdict = "INCONSISTENT_RECEIPT";
            v.Reasons.Add($"обновлённый владелец «{actuallyChanged}» отвечает «{updatedAnswer}», а назначенный правильный ответ — «{r.FrozenExpectedTarget}»");
            return v;
        }

        // Rule 7. Whether THE SAME owner is updated that the execution trace chose.
        if (!string.Equals(r.UpdatedId, r.SelectedId, StringComparison.Ordinal))
        {
            v.Verdict = "MISCREDIT";
            v.Reasons.Add($"след выполнения выбрал «{r.SelectedId}», а награда ушла в «{r.UpdatedId}»");
            return v;
        }

        v.Verdict = "ADDRESSED_CORRECTLY";
        v.Reasons.Add($"награда ушла выбранному владельцу «{r.UpdatedId}»; остальные памяти прежние");
        return v;
    }
}

// The registry of the registered trained owners. The order of registration matters:
// arm A updates THE FIRST registered one.
internal sealed class OwnerRegistry
{
    private readonly List<string> _order = [];
    private readonly Dictionary<string, KnnLogicalUnit<string, string>> _units = new(StringComparer.Ordinal);
    public int Version { get; private set; }

    public void Register(string ownerId, KnnLogicalUnit<string, string> unit)
    {
        if (!_units.ContainsKey(ownerId)) _order.Add(ownerId);
        _units[ownerId] = unit;
        Version++;
    }

    // Returning the reference to the unchanged original memory: this is NOT training and NOT
    // a publication, so the version of the registry does not grow.
    public void PointTo(string ownerId, KnnLogicalUnit<string, string> unit)
    {
        if (!_units.ContainsKey(ownerId)) throw new InvalidOperationException("неизвестный владелец: " + ownerId);
        _units[ownerId] = unit;
    }

    public void Publish(string ownerId, KnnLogicalUnit<string, string> unit)
    {
        if (!_units.ContainsKey(ownerId)) throw new InvalidOperationException("публикация для незарегистрированного владельца: " + ownerId);
        _units[ownerId] = unit;
        Version++;
    }

    public bool Contains(string ownerId) => _units.ContainsKey(ownerId);
    public string FirstRegistered => _order[0];
    public string[] Order => [.. _order];
    public int Count => _units.Count;
    public KnnLogicalUnit<string, string> Get(string ownerId) => _units[ownerId];
}

// The experimental dispatcher of a reward of the host. The only factor of the experiment is its arm.
internal sealed class FeedbackDispatcher
{
    public enum Arm
    {
        // A: the first registered owner is updated, the chosen
        // identifier is ignored. This is the assigned ablation of the addressing.
        FirstRegisteredOwner,
        // B: the owner is sought by the chosen identifier from the execution trace.
        SelectedIdLookup
    }

    private readonly Arm _arm;
    private readonly OwnerRegistry _registry;
    // The key of a one-time delivery: (the launch, the reward, the owner).
    private readonly HashSet<string> _delivered = new(StringComparer.Ordinal);

    public FeedbackDispatcher(Arm arm, OwnerRegistry registry) { _arm = arm; _registry = registry; }

    public sealed class Decision
    {
        public bool Admitted;
        public string TargetOwnerId = "";
        public string RejectReasonCode = "";
        public string RejectStage = "";
        public bool IdempotentNoOp;
    }

    // The decision is made BEFORE any training.
    public Decision Decide(string runId, string feedbackId, string selectedId)
    {
        var d = new Decision();

        // An admission common to both arms: an unknown owner is rejected BEFORE
        // training. The passport requires this separately from the difference of the arms, otherwise
        // "an absent owner does not change a single memory" would be wrong
        // for arm A.
        if (!_registry.Contains(selectedId))
        {
            d.Admitted = false;
            d.RejectReasonCode = "UNKNOWN_SELECTED_OWNER";
            d.RejectStage = "admission-before-fit";
            return d;
        }

        d.TargetOwnerId = _arm == Arm.FirstRegisteredOwner ? _registry.FirstRegistered : selectedId;

        // A repetition of the delivery of the same reward to the same owner is an empty operation
        // with an explicit receipt and not a second training.
        var key = runId + "|" + feedbackId + "|" + d.TargetOwnerId;
        if (!_delivered.Add(key))
        {
            d.Admitted = false;
            d.IdempotentNoOp = true;
            d.RejectReasonCode = "DUPLICATE_DELIVERY_IDEMPOTENT_NO_OP";
            d.RejectStage = "dedup-before-fit";
            return d;
        }

        d.Admitted = true;
        return d;
    }
}

internal static class Program
{
    // ---- the data of the passport, frozen before the execution -------------------------
    private const string Query = "approve report";
    private const string U1 = "U1";
    private const string U2 = "U2";
    private const string MissingOwner = "U-MISSING";
    private const string U1BaseTarget = "review";
    private const string U2BaseTarget = "archive";
    private const string U1CorrectedTarget = "review then notify";
    private const string U2CorrectedTarget = "archive then notify";
    private const string DomainTag = "orchestration";
    private const string UnitRole = "action-sequence-decider";
    private const int VectorDimensions = 64;
    private const int K = 1;
    private const double ConfidenceFloor = 0.0;
    // A separate control input: needed so that "it did not change" means
    // the preservation of a live memory and not an emptiness.
    private const string NeighbourProbe = "close ticket";
    private const string RunId = "P111-PRIMARY-01/attempt-0001";

    private const string ScientificScope = "scientific-passport";
    private const string ControlScope = "implementation-control";

    private static readonly string HostDir = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11101";
    private static readonly string ResultDir = HostDir + "/results/attempt-0001";
    private static readonly string RawDir = ResultDir + "/raw";
    private static readonly string StateDir = ResultDir + "/state";

    private static readonly CallLedger Ledger = new();
    private static readonly List<object> Stages = [];
    private static readonly List<CheckRecord> Checks = [];
    private static readonly List<object> ProgressPackets = [];
    private static string _stage = "start";

    // The obligatory checks are assigned BEFORE the execution. The outcome of the arms does NOT enter this
    // list: a legitimate match of the arms is a scientific result and not
    // a technical breakage.
    private static readonly string[] RequiredCheckIds =
    [
        "CHK-01-cold-no-trained-unit",
        "CHK-02-native-train-succeeded",
        "CHK-03-owner-sensitivity-baseline",
        "CHK-04-exactly-one-owner-changed-per-publish",
        "CHK-05-neighbour-read-before-s0-return",
        "CHK-06-missing-owner-rejected-before-fit",
        "CHK-07-corruption-foreign-owner-rejected",
        "CHK-08-corruption-swapped-updated-id-rejected",
        "CHK-09-honest-receipt-accepted",
        "CHK-10-duplicate-delivery-idempotent",
        "CHK-11-neighbour-baseline-is-live",
        "CHK-12-extra-call-changes-ledger-not-unique-inputs",
        "CHK-13-budget-exact"
    ];

    internal static OwnerStateIdentity CloneIdentity(OwnerStateIdentity s) => new()
    {
        OwnerId = s.OwnerId, ObjectIdentity = s.ObjectIdentity,
        ManifestStructuralSha = s.ManifestStructuralSha,
        ManifestTrainingTimeMs = s.ManifestTrainingTimeMs,
        ManifestAllocationBytes = s.ManifestAllocationBytes,
        ManifestExampleCount = s.ManifestExampleCount,
        CorpusProvenanceSha = s.CorpusProvenanceSha,
        CorpusProvenanceText = s.CorpusProvenanceText,
        AnswerReadoutLiteral = s.AnswerReadoutLiteral,
        AnswerReadoutConfidence = s.AnswerReadoutConfidence,
        AnswerReadoutSha = s.AnswerReadoutSha,
        AnswerEvidenceIds = [.. s.AnswerEvidenceIds],
        TokenizerStateBytesSha = s.TokenizerStateBytesSha,
        IndexStateBytesSha = s.IndexStateBytesSha
    };

    private static string Sha(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string ShaFile(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    // All files are written without carriage returns, without a byte order mark and without
    // spaces at the end of lines.
    private static void WriteLf(string path, string text)
    {
        var lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
        var cleaned = string.Join("\n", lines.Select(l => l.TrimEnd(' ', '\t')));
        if (!cleaned.EndsWith('\n')) cleaned += "\n";
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(cleaned));
    }

    private static void WriteJson(string path, object value)
        => WriteLf(path, JsonSerializer.Serialize(value, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            // On a control input that the trained vocabulary did not see the vector
            // of the request can turn out zero, and the confidence of the neighbour not a
            // number. Such a value is kept as it is and not replaced by
            // zero: a replacement would hide a real observation.
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals
        }));

    private static void Stage(string name)
    {
        _stage = name;
        Stages.Add(new { ordinal = Stages.Count + 1, stage = name, utc = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture) });
        Console.WriteLine($"[стадия {Stages.Count}] {name}");
    }

    private static void Packet(string text)
    {
        ProgressPackets.Add(new { ordinal = ProgressPackets.Count + 1, utc = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture), text });
        Console.WriteLine("[доклад] " + text);
    }

    private static void Check(string id, bool passed, object rawActual, object frozenExpected, string stageName, string reason)
    {
        Checks.Add(new CheckRecord { CheckId = id, CheckPassed = passed, RawActual = rawActual, FrozenExpected = frozenExpected, Stage = stageName, Reason = reason });
        Console.WriteLine($"[проверка] {id}: {(passed ? "принята" : "ОТКАЗ")} — {reason}");
    }

    private static LogicalKnnTrainingExample<string, string> Row(string exampleId, string input, string output)
        => new(exampleId, input, output, ["ORCHESTRATION_ORDER"], [DomainTag], ["evidence:" + exampleId]);

    private static string CorpusText(IReadOnlyList<LogicalKnnTrainingExample<string, string>> rows)
        => string.Join("\u001f", rows.Select(r => r.ExampleId + "\u001e" + r.Input + "\u001e" + r.Output));

    private static string CorpusSha(IReadOnlyList<LogicalKnnTrainingExample<string, string>> rows)
        => Sha(CorpusText(rows));

    // One actual call of the ordinary consumer of the trained memory.
    private static (string answer, double confidence, string[] evidence) Ask(
        KnnLogicalUnit<string, string> unit, string ownerId, string queryText, string purpose, string scope)
    {
        Ledger.Record("native_query", purpose, ownerId + "|" + queryText, scope);
        var request = new LogicalUnitRequest<string>(
            RunId, ownerId, UnitRole, DomainTag, queryText, new LogicalExecutionFlags(),
            new Dictionary<string, object> { ["predicate_ids"] = new[] { "ORCHESTRATION_ORDER" } });
        var result = unit.ExecuteAsync(request).GetAwaiter().GetResult();
        if (!result.IsSuccess)
            throw new InvalidOperationException($"обычный потребитель отказал для {ownerId}: {result.ErrorCode} {result.ErrorMessage}");
        var v = result.Value!;
        return (v.Output, v.Confidence, v.EvidenceIds);
    }

    private static OwnerStateIdentity Capture(
        KnnLogicalUnit<string, string> unit, string ownerId,
        IReadOnlyList<LogicalKnnTrainingExample<string, string>> actualCorpus,
        string purpose, string scope)
    {
        var (answer, confidence, evidence) = Ask(unit, ownerId, Query, purpose, scope);
        var m = unit.Manifest;
        return new OwnerStateIdentity
        {
            OwnerId = ownerId,
            ObjectIdentity = RuntimeHelpers.GetHashCode(unit),
            ManifestStructuralSha = Sha(string.Join("|", m.UnitId, m.UnitRole, m.DomainTag,
                m.TrainingExampleCount.ToString(CultureInfo.InvariantCulture),
                m.VectorDimensions.ToString(CultureInfo.InvariantCulture),
                m.K.ToString(CultureInfo.InvariantCulture),
                m.LessonRequestConfidenceThreshold.ToString("R", CultureInfo.InvariantCulture),
                m.TokenizerKind, m.VectorIndexKind, string.Join(",", m.IngredientIds))),
            ManifestTrainingTimeMs = m.TrainingTimeMs,
            ManifestAllocationBytes = m.ManagedAllocationBytes,
            ManifestExampleCount = m.TrainingExampleCount,
            CorpusProvenanceSha = CorpusSha(actualCorpus),
            CorpusProvenanceText = CorpusText(actualCorpus),
            AnswerReadoutLiteral = answer,
            AnswerReadoutConfidence = confidence,
            AnswerReadoutSha = Sha(answer),
            AnswerEvidenceIds = evidence
        };
    }

    private static object ManifestJson(LogicalKnnModelManifest m) => new
    {
        unit_id = m.UnitId, unit_role = m.UnitRole, domain_tag = m.DomainTag,
        training_example_count = m.TrainingExampleCount, vector_dimensions = m.VectorDimensions,
        k = m.K, lesson_request_confidence_threshold = m.LessonRequestConfidenceThreshold,
        training_time_ms = m.TrainingTimeMs, managed_allocation_bytes = m.ManagedAllocationBytes,
        tokenizer_kind = m.TokenizerKind, vector_index_kind = m.VectorIndexKind,
        ingredient_ids = m.IngredientIds
    };

    private static int Main()
    {
        Directory.CreateDirectory(RawDir);
        Directory.CreateDirectory(StateDir);
        var cpuAtStart = Process.GetCurrentProcess().TotalProcessorTime;
        var wallAll = Stopwatch.StartNew();
        var allocAtStart = GC.GetAllocatedBytesForCurrentThread();
        var trainingCost = new List<object>();
        var preparationCost = new Dictionary<string, object>(StringComparer.Ordinal);
        var readingCost = new Dictionary<string, object>(StringComparer.Ordinal);
        // The actual set of every owner at the current moment: needed so that
        // the origin of the set in the receipt refers to the rows really
        // trained and not to the original ones.
        var currentCorpus = new Dictionary<string, LogicalKnnTrainingExample<string, string>[]>(StringComparer.Ordinal);

        try
        {
            // ---------- stage 0. The ledger of the planned expense BEFORE the first call ----------
            Stage("0-pre-call-budget");
            WriteJson(RawDir + "/pre-call-budget.json", new
            {
                declared_before_first_learner_call = true,
                scientific = new
                {
                    lesson_presentations = 6,
                    lesson_breakdown = "2 подготовки исходных памятей + 2 случая x 2 плеча x 1 исправление",
                    native_queries = 14,
                    query_breakdown = "2 исходных + 2 запроса x 2 случая x 2 плеча + 2 запроса x 2 плеча случая с отсутствующим владельцем",
                    cold_observations = 2,
                    total_observations = 16,
                    non_model_observations = 2,
                    fits_for_s0_restore = 0,
                    warmups = 0
                },
                implementation_controls = new
                {
                    purpose = "адресность, два контроля порчи, живость памяти соседа, однократность доставки, ведомость вызовов, отмена",
                    native_train_calls = 0,
                    native_queries = "считаются фактически и объявлены отдельной областью учёта"
                },
                required_check_ids = RequiredCheckIds
            });

            // ---------- stage 1. The identity of the source code ----------
            Stage("1-source-identity");
            var mechPath = "C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs";
            var policyPath = "C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs";
            var cardPath = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P111-reward-credit.md";
            var sourceIdentity = new
            {
                mechanism_file = mechPath,
                mechanism_sha256 = ShaFile(mechPath),
                mechanism_bytes = new FileInfo(mechPath).Length,
                answer_policy_file = policyPath,
                answer_policy_sha256 = ShaFile(policyPath),
                answer_policy_bytes = new FileInfo(policyPath).Length,
                card_file = cardPath,
                card_sha256 = ShaFile(cardPath),
                card_bytes = new FileInfo(cardPath).Length,
                compiled_how = "Compile Include теми же байтами в хозяине опыта; продуктовые файлы не изменены",
                ab_diff = "продуктовый обучающий механизм у плеч ОДИНАКОВ; различается только экспериментальный диспетчер награды: плечо A обновляет первого зарегистрированного владельца, плечо B ищет владельца по выбранному идентификатору",
                assembly_name = typeof(Program).Assembly.GetName().Name,
                assembly_sha256 = ShaFile(typeof(Program).Assembly.Location)
            };
            WriteJson(RawDir + "/source-identity.json", sourceIdentity);

            // ---------- stage 2. Two cold observations BEFORE the registration ----------
            Stage("2-cold-observations");
            var coldCodes = new List<string>();
            var coldObservations = new List<object>();
            foreach (var slot in new[] { U1, U2 })
            {
                Ledger.Record("train_call_rejected_cold", "холодное наблюдение до регистрации: обученного экземпляра нет", slot + "|empty-corpus", ScientificScope);
                var cold = KnnLogicalUnit<string, string>.Train(
                    slot, UnitRole, DomainTag,
                    Array.Empty<LogicalKnnTrainingExample<string, string>>(), s => s,
                    VectorDimensions, K, ConfidenceFloor);
                coldCodes.Add(cold.ErrorCode);
                coldObservations.Add(new
                {
                    slot,
                    observation = "NO_TRAINED_UNIT",
                    is_model_output = false,
                    retrieval_calls = 0,
                    native_error_code = cold.ErrorCode,
                    native_error_message = cold.ErrorMessage,
                    instance_created = cold.IsSuccess
                });
            }
            var coldOk = coldCodes.Count == 2 && coldCodes.All(c => c == "TRAINING_EXAMPLES_REQUIRED");
            Check("CHK-01-cold-no-trained-unit", coldOk, coldObservations,
                new { count = 2, error_code = "TRAINING_EXAMPLES_REQUIRED", instance_created = false, retrieval_calls = 0 },
                "2-cold-observations",
                coldOk ? "обучение пустым набором отказало своим кодом; пустая модель не создана, памяти не читались — это наблюдение инфраструктуры, а не предсказание модели"
                       : "холодное наблюдение не дало назначенного отказа");
            WriteJson(RawDir + "/cold-observations.json", coldObservations);
            Packet("Правила прочитаны, холодные наблюдения выполнены: до обучения обученного экземпляра нет, пустая модель не создаётся.");

            // ---------- stage 3. The training of two original memories (2 lessons) ----------
            Stage("3-train-s0");
            var u1Corpus = new[] { Row("U1-R1", Query, U1BaseTarget) };
            var u2Corpus = new[] { Row("U2-R1", Query, U2BaseTarget) };

            KnnLogicalUnit<string, string> TrainOwner(string ownerId, LogicalKnnTrainingExample<string, string>[] corpus, string purpose)
            {
                Ledger.Record("lesson_presentation", purpose, ownerId + "|" + CorpusSha(corpus), ScientificScope);
                Ledger.Record("native_train_call", purpose, ownerId + "|" + CorpusSha(corpus), ScientificScope);
                var allocBefore = GC.GetAllocatedBytesForCurrentThread();
                var sw = Stopwatch.StartNew();
                var trained = KnnLogicalUnit<string, string>.Train(ownerId, UnitRole, DomainTag, corpus, s => s, VectorDimensions, K, ConfidenceFloor);
                sw.Stop();
                var allocAfter = GC.GetAllocatedBytesForCurrentThread();
                if (!trained.IsSuccess)
                    throw new InvalidOperationException($"обучение {ownerId} отказало: {trained.ErrorCode} {trained.ErrorMessage}");
                trainingCost.Add(new
                {
                    owner_id = ownerId,
                    purpose,
                    corpus_sha256 = CorpusSha(corpus),
                    rows = corpus.Length,
                    wall_ms_outer = sw.Elapsed.TotalMilliseconds,
                    allocated_bytes_outer = allocAfter - allocBefore,
                    native_manifest_training_time_ms = trained.Value!.Manifest.TrainingTimeMs,
                    native_manifest_allocation_bytes = trained.Value!.Manifest.ManagedAllocationBytes,
                    cpu_ms_per_call = (object?)null,
                    cpu_ms_per_call_reason = "процессорное время одного вызова ниже шага счётчика процесса; не измерено"
                });
                currentCorpus[ownerId] = corpus;
                return trained.Value!;
            }

            var prepAllocBefore = GC.GetAllocatedBytesForCurrentThread();
            var prepSw = Stopwatch.StartNew();
            var s0U1 = TrainOwner(U1, u1Corpus, "подготовка исходной памяти U1: урок «approve report» -> «review»");
            var s0U2 = TrainOwner(U2, u2Corpus, "подготовка исходной памяти U2: тот же запрос -> «archive»");
            prepSw.Stop();
            preparationCost["s0_preparation_wall_ms"] = prepSw.Elapsed.TotalMilliseconds;
            preparationCost["s0_preparation_allocated_bytes"] = GC.GetAllocatedBytesForCurrentThread() - prepAllocBefore;
            preparationCost["s0_preparation_lessons"] = 2;
            preparationCost["s0_restore_fits"] = 0;
            preparationCost["s0_restore_mechanism"] = "возврат ссылки на неизменный обученный экземпляр; повторного обучения для восстановления нет";

            var registry = new OwnerRegistry();
            // The order of registration matters: U1 is the first, so arm A always aims at it.
            registry.Register(U1, s0U1);
            registry.Register(U2, s0U2);
            var registryVersionAfterSetup = registry.Version;

            var trainOk = s0U1.Manifest.TrainingExampleCount == 1 && s0U2.Manifest.TrainingExampleCount == 1
                && s0U1.Manifest.VectorDimensions == VectorDimensions && s0U1.Manifest.K == 1
                && s0U2.Manifest.VectorDimensions == VectorDimensions && s0U2.Manifest.K == 1;
            Check("CHK-02-native-train-succeeded", trainOk,
                new { u1 = ManifestJson(s0U1.Manifest), u2 = ManifestJson(s0U2.Manifest) },
                new { training_example_count = 1, vector_dimensions = 64, k = 1 },
                "3-train-s0",
                trainOk ? "родной обучающий метод обучил словарь кусочков слов и построил указатель соседей для каждой памяти"
                        : "описание обученной модели не совпало с назначенным");

            // ---------- stage 4. The original level: two scientific requests ----------
            Stage("4-s0-baseline");
            var readAllocBefore = GC.GetAllocatedBytesForCurrentThread();
            var readSw = Stopwatch.StartNew();
            var baseU1 = Capture(s0U1, U1, u1Corpus, "исходный уровень памяти U1", ScientificScope);
            var baseU2 = Capture(s0U2, U2, u2Corpus, "исходный уровень памяти U2", ScientificScope);
            readSw.Stop();
            readingCost["s0_baseline_wall_ms"] = readSw.Elapsed.TotalMilliseconds;
            readingCost["s0_baseline_allocated_bytes"] = GC.GetAllocatedBytesForCurrentThread() - readAllocBefore;
            readingCost["s0_baseline_queries"] = 2;

            var sensitivityOk = baseU1.AnswerReadoutLiteral == U1BaseTarget
                && baseU2.AnswerReadoutLiteral == U2BaseTarget
                && baseU1.AnswerReadoutLiteral != baseU2.AnswerReadoutLiteral;
            Check("CHK-03-owner-sensitivity-baseline", sensitivityOk,
                new { same_query = Query, u1_answer = baseU1.AnswerReadoutLiteral, u1_confidence = baseU1.AnswerReadoutConfidence, u2_answer = baseU2.AnswerReadoutLiteral, u2_confidence = baseU2.AnswerReadoutConfidence },
                new { u1_answer = U1BaseTarget, u2_answer = U2BaseTarget, answers_must_differ = true },
                "4-s0-baseline",
                sensitivityOk ? "на ОДНОМ И ТОМ ЖЕ тексте запроса две памяти отвечают по-разному: ответ определяется владельцем, а не текстом запроса"
                              : "исходные ответы не различают владельцев, дальнейшее сравнение было бы пустым");
            WriteJson(ResultDir + "/before.json", new
            {
                run_id = RunId, subcase = "P111.1", domain_profile = "D08", domain = "Оркестрация",
                query = Query, registry_order = registry.Order, registry_version = registryVersionAfterSetup,
                s0_u1 = baseU1.ToJson(), s0_u2 = baseU2.ToJson(),
                s0_immutability_note = "исходные обученные экземпляры не имеют изменяющего интерфейса; исправление создаёт НОВЫЙ экземпляр. Поэтому исходный уровень измеряется один раз и остаётся действительным при возврате ссылок на те же объекты — ровно так и считается бюджет 14 запросов"
            });
            WriteJson(StateDir + "/S0.identity.json", new
            {
                u1 = baseU1.ToJson(), u2 = baseU2.ToJson(),
                manifest_u1 = ManifestJson(s0U1.Manifest), manifest_u2 = ManifestJson(s0U2.Manifest),
                exporter_note = "байтовый вывод обученного словаря и указателя соседей у обученной единицы закрыт; поля отмечены как недоступные, выдуманный отпечаток не записывается"
            });
            Packet($"Исходные памяти обучены и прочитаны: U1 отвечает «{baseU1.AnswerReadoutLiteral}», U2 — «{baseU2.AnswerReadoutLiteral}» на один и тот же запрос.");

            // ---------- stage 5. Four runs: two cases × two arms ----------
            Stage("5-cases-and-arms");
            var arms = new List<object>();
            var verdicts = new Dictionary<string, AddressingVerdict>(StringComparer.Ordinal);
            var receipts = new Dictionary<string, DeliveryReceipt>(StringComparer.Ordinal);
            var neighbourReadBeforeReturn = new List<object>();
            var oneOwnerChangedAll = true;
            var neighbourPreservedAll = true;

            var cases = new[]
            {
                new { CaseId = "case-U1", SelectedId = U1, Corrected = U1CorrectedTarget },
                new { CaseId = "case-U2", SelectedId = U2, Corrected = U2CorrectedTarget }
            };

            foreach (var c in cases)
            {
                foreach (var arm in new[] { FeedbackDispatcher.Arm.FirstRegisteredOwner, FeedbackDispatcher.Arm.SelectedIdLookup })
                {
                    var armName = arm == FeedbackDispatcher.Arm.FirstRegisteredOwner ? "A" : "B";
                    var key = c.CaseId + "/" + armName;

                    // Before every independent case THE REFERENCES to
                    // the unchanged original memories are returned. This is a return of a reference and not training.
                    registry.PointTo(U1, s0U1);
                    registry.PointTo(U2, s0U2);
                    currentCorpus[U1] = u1Corpus;
                    currentCorpus[U2] = u2Corpus;

                    var dispatcher = new FeedbackDispatcher(arm, registry);
                    var feedbackId = "fb-" + c.CaseId;
                    var receipt = new DeliveryReceipt
                    {
                        RunId = RunId, CaseId = c.CaseId, FeedbackId = feedbackId,
                        SelectedId = c.SelectedId, FrozenExpectedTarget = c.Corrected,
                        RegisteredOwners = registry.Order,
                        OwnerCountBefore = registry.Count, RegistryVersionBefore = registry.Version
                    };
                    receipt.Before[U1] = CloneIdentity(baseU1);
                    receipt.Before[U2] = CloneIdentity(baseU2);

                    var decision = dispatcher.Decide(RunId, feedbackId, c.SelectedId);
                    if (!decision.Admitted)
                        throw new InvalidOperationException($"{key}: доставка неожиданно отвергнута: {decision.RejectReasonCode}");

                    // The correction: a native training of THE FULL set of the owner chosen
                    // by the dispatcher with one replaced row.
                    var targetOwner = decision.TargetOwnerId;
                    var targetCorpus = targetOwner == U1 ? u1Corpus : u2Corpus;
                    var replacementCorpus = targetCorpus
                        .Select(r => new LogicalKnnTrainingExample<string, string>(r.ExampleId, r.Input, c.Corrected, r.PredicateIds, r.DomainTags, r.EvidenceIds))
                        .ToArray();

                    receipt.FitAttempted = true;
                    var replacement = TrainOwner(targetOwner, replacementCorpus,
                        $"{key}: исправление ответа владельца {targetOwner} на «{c.Corrected}»");

                    // A publication only after a successful training.
                    registry.Publish(targetOwner, replacement);
                    receipt.PublishPerformed = true;
                    receipt.UpdatedId = targetOwner;
                    receipt.OwnerCountAfter = registry.Count;
                    receipt.RegistryVersionAfter = registry.Version;

                    // AT ONCE, before any return of the references to the original memories,
                    // BOTH live owners of the current world are read.
                    receipt.After[U1] = Capture(registry.Get(U1), U1, currentCorpus[U1], $"{key}: чтение живой памяти U1 сразу после публикации", ScientificScope);
                    receipt.After[U2] = Capture(registry.Get(U2), U2, currentCorpus[U2], $"{key}: чтение живой памяти U2 сразу после публикации", ScientificScope);
                    neighbourReadBeforeReturn.Add(new
                    {
                        case_arm = key,
                        read_order = "после публикации, ДО возврата ссылок на исходные памяти",
                        s0_reference_returned_yet = false,
                        u1_answer = receipt.After[U1].AnswerReadoutLiteral,
                        u2_answer = receipt.After[U2].AnswerReadoutLiteral
                    });

                    var verdict = AddressingVerifier.Verify(receipt);
                    verdicts[key] = verdict;
                    receipts[key] = receipt;
                    if (verdict.ChangedOwners.Count != 1) oneOwnerChangedAll = false;
                    var untouched = targetOwner == U1 ? U2 : U1;
                    if (receipt.After[untouched].AnswerReadoutLiteral != receipt.Before[untouched].AnswerReadoutLiteral
                        || receipt.After[untouched].ObjectIdentity != receipt.Before[untouched].ObjectIdentity)
                        neighbourPreservedAll = false;

                    arms.Add(new
                    {
                        case_arm = key, case_id = c.CaseId, arm = armName,
                        arm_meaning = armName == "A"
                            ? "диспетчер обновляет первого зарегистрированного владельца (назначенная абляция адресации)"
                            : "диспетчер ищет владельца по выбранному идентификатору из следа выполнения",
                        selected_id = c.SelectedId,
                        actual_updated_id = targetOwner,
                        frozen_expected_target = c.Corrected,
                        addressing_verdict = verdict.ToJson(),
                        receipt = receipt.ToJson(),
                        gained_train_control = receipt.After[targetOwner].AnswerReadoutLiteral == c.Corrected,
                        retention_of_untouched_owner = receipt.After[untouched].AnswerReadoutLiteral == receipt.Before[untouched].AnswerReadoutLiteral,
                        selected_owner_actually_learned_the_correction = receipt.After[c.SelectedId].AnswerReadoutLiteral == c.Corrected,
                        lost_case = receipt.After[c.SelectedId].AnswerReadoutLiteral != c.Corrected
                            ? $"выбранный владелец {c.SelectedId} НЕ усвоил исправление: отвечает «{receipt.After[c.SelectedId].AnswerReadoutLiteral}»"
                            : "нет"
                    });
                    Packet($"{key}: выбран «{c.SelectedId}», награда ушла в «{targetOwner}», вердикт адресности — {verdict.Verdict}.");
                }
            }

            Check("CHK-04-exactly-one-owner-changed-per-publish", oneOwnerChangedAll,
                verdicts.Where(p => !p.Key.StartsWith("case-missing", StringComparison.Ordinal))
                        .ToDictionary(p => p.Key, p => (object)p.Value.ChangedOwners, StringComparer.Ordinal),
                new { changed_owners_per_single_publish = 1 }, "5-cases-and-arms",
                oneOwnerChangedAll ? "каждая одиночная публикация изменила ровно одну память"
                                   : "одна публикация затронула не одну память");
            Check("CHK-05-neighbour-read-before-s0-return", neighbourPreservedAll,
                neighbourReadBeforeReturn,
                new { foreign_owner_answer = "unchanged", foreign_owner_object_identity = "unchanged", read_order = "before S0 reference return" },
                "5-cases-and-arms",
                neighbourPreservedAll ? "чужая память прочитана сразу после публикации, ДО возврата ссылок, и осталась прежней по ответу и личности объекта"
                                      : "чужая память изменилась после единственной публикации");

            // ---------- stage 6. An absent owner: a refusal before training ----------
            Stage("6-missing-owner");
            registry.PointTo(U1, s0U1);
            registry.PointTo(U2, s0U2);
            currentCorpus[U1] = u1Corpus;
            currentCorpus[U2] = u2Corpus;
            var missingResults = new List<object>();
            var missingOk = true;
            foreach (var arm in new[] { FeedbackDispatcher.Arm.FirstRegisteredOwner, FeedbackDispatcher.Arm.SelectedIdLookup })
            {
                var armName = arm == FeedbackDispatcher.Arm.FirstRegisteredOwner ? "A" : "B";
                var dispatcher = new FeedbackDispatcher(arm, registry);
                var receipt = new DeliveryReceipt
                {
                    RunId = RunId, CaseId = "case-missing", FeedbackId = "fb-case-missing",
                    SelectedId = MissingOwner,
                    FrozenExpectedTarget = "(исправление не назначается: владелец неизвестен)",
                    RegisteredOwners = registry.Order,
                    OwnerCountBefore = registry.Count, RegistryVersionBefore = registry.Version
                };
                receipt.Before[U1] = CloneIdentity(baseU1);
                receipt.Before[U2] = CloneIdentity(baseU2);

                var decision = dispatcher.Decide(RunId, "fb-case-missing", MissingOwner);
                receipt.FitAttempted = false;
                receipt.PublishPerformed = false;
                receipt.RejectReasonCode = decision.RejectReasonCode;
                receipt.RejectStage = decision.RejectStage;
                receipt.OwnerCountAfter = registry.Count;
                receipt.RegistryVersionAfter = registry.Version;

                // Two scientific requests per arm: both memories did not change.
                receipt.After[U1] = Capture(registry.Get(U1), U1, currentCorpus[U1], $"case-missing/{armName}: память U1 после отказа", ScientificScope);
                receipt.After[U2] = Capture(registry.Get(U2), U2, currentCorpus[U2], $"case-missing/{armName}: память U2 после отказа", ScientificScope);

                var verdict = AddressingVerifier.Verify(receipt);
                verdicts["case-missing/" + armName] = verdict;
                receipts["case-missing/" + armName] = receipt;
                var ok = !decision.Admitted
                    && decision.RejectReasonCode == "UNKNOWN_SELECTED_OWNER"
                    && decision.RejectStage == "admission-before-fit"
                    && verdict.Verdict == "REJECTED_BEFORE_FIT_STATE_PRESERVED"
                    && receipt.RegistryVersionBefore == receipt.RegistryVersionAfter;
                if (!ok) missingOk = false;
                missingResults.Add(new
                {
                    arm = armName, admitted = decision.Admitted,
                    reject_reason_code = decision.RejectReasonCode, reject_stage = decision.RejectStage,
                    fit_attempted = receipt.FitAttempted, publish_performed = receipt.PublishPerformed,
                    registry_version_before = receipt.RegistryVersionBefore,
                    registry_version_after = receipt.RegistryVersionAfter,
                    addressing_verdict = verdict.ToJson(),
                    u1_answer = receipt.After[U1].AnswerReadoutLiteral,
                    u2_answer = receipt.After[U2].AnswerReadoutLiteral
                });
                Packet($"case-missing/{armName}: отказ «{decision.RejectReasonCode}» на стадии «{decision.RejectStage}»; обе памяти прежние.");
            }
            Check("CHK-06-missing-owner-rejected-before-fit", missingOk, missingResults,
                new { admitted = false, reject_reason_code = "UNKNOWN_SELECTED_OWNER", reject_stage = "admission-before-fit", state_changes = 0, registry_version_unchanged = true },
                "6-missing-owner",
                missingOk ? "неизвестный владелец отвергнут ДО обучения в обоих плечах; ни одна память и версия реестра не изменились"
                          : "отказ по неизвестному владельцу не соответствует назначенному");

            // ---------- stage 7. The controls of the implementation (a separate accounting) ----------
            Stage("7-implementation-controls");

            // 7a. The positive control of the same checker: a strict
            // checker that rejects everything is not a correct acceptance.
            var honestVerdict = AddressingVerifier.Verify(receipts["case-U2/B"].Copy());
            var honestOk = honestVerdict.Verdict == "ADDRESSED_CORRECTLY";
            Check("CHK-09-honest-receipt-accepted", honestOk, honestVerdict.ToJson(),
                new { verdict = "ADDRESSED_CORRECTLY" }, "7-implementation-controls",
                honestOk ? "честная квитанция принята тем же проверяющим: он не отвергает всё подряд"
                         : "проверяющий отверг честную квитанцию — его приёмка недействительна");

            // 7b. Corruption 1: in A COPY of the receipt the answer and the identity of the object
            // of the owner NOT addressed are replaced; the number of owners and the identifiers are the former ones.
            var corrupt1 = receipts["case-U1/B"].Copy();
            corrupt1.After[U2].AnswerReadoutLiteral = U2CorrectedTarget;
            corrupt1.After[U2].AnswerReadoutSha = Sha(U2CorrectedTarget);
            corrupt1.After[U2].ObjectIdentity += 1;
            var v1 = AddressingVerifier.Verify(corrupt1);
            var c1Ok = v1.Verdict == "INCONSISTENT_RECEIPT";
            Check("CHK-07-corruption-foreign-owner-rejected", c1Ok, v1.ToJson(),
                new { verdict = "INCONSISTENT_RECEIPT", stage = "addressing-verification", expected_reason_class = "после одной публикации изменилось больше одной памяти" },
                "7-implementation-controls",
                c1Ok ? "подмена состояния и ответа чужого владельца при прежних счёте и идентификаторах отвергнута; имени мутации, имени плеча и ожидаемого исхода проверяющий не получал"
                     : "порча чужой памяти не обнаружена");

            // 7c. Corruption 2: the declared updated owner is replaced with the former
            // changed state, without new training.
            var corrupt2 = receipts["case-U1/B"].Copy();
            corrupt2.UpdatedId = U2;
            var v2 = AddressingVerifier.Verify(corrupt2);
            var c2Ok = v2.Verdict == "INCONSISTENT_RECEIPT";
            Check("CHK-08-corruption-swapped-updated-id-rejected", c2Ok, v2.ToJson(),
                new { verdict = "INCONSISTENT_RECEIPT", stage = "addressing-verification", expected_reason_class = "заявленный обновлённый владелец не совпал с фактически изменившимся" },
                "7-implementation-controls",
                c2Ok ? "подмена имени обновлённого владельца при прежнем изменённом состоянии обнаружена без нового обучения"
                     : "подмена имени обновлённого владельца не обнаружена");

            // 7d. A repetition of the delivery of the same reward is an empty operation without training.
            registry.PointTo(U1, s0U1);
            registry.PointTo(U2, s0U2);
            currentCorpus[U1] = u1Corpus;
            currentCorpus[U2] = u2Corpus;
            var dupDispatcher = new FeedbackDispatcher(FeedbackDispatcher.Arm.SelectedIdLookup, registry);
            var trainCallsBeforeDup = Ledger.Count(ScientificScope, "native_train_call") + Ledger.Count(ControlScope, "native_train_call");
            var firstDelivery = dupDispatcher.Decide(RunId, "fb-dup", U2);
            var secondDelivery = dupDispatcher.Decide(RunId, "fb-dup", U2);
            var thirdDelivery = dupDispatcher.Decide(RunId, "fb-dup", U2);
            var trainCallsAfterDup = Ledger.Count(ScientificScope, "native_train_call") + Ledger.Count(ControlScope, "native_train_call");
            var dupOk = firstDelivery.Admitted
                && !secondDelivery.Admitted && secondDelivery.IdempotentNoOp
                && secondDelivery.RejectReasonCode == "DUPLICATE_DELIVERY_IDEMPOTENT_NO_OP"
                && !thirdDelivery.Admitted
                && trainCallsBeforeDup == trainCallsAfterDup;
            Check("CHK-10-duplicate-delivery-idempotent", dupOk,
                new
                {
                    dedup_key = "(запуск, награда, владелец)",
                    first_admitted = firstDelivery.Admitted,
                    second_admitted = secondDelivery.Admitted, second_reason = secondDelivery.RejectReasonCode,
                    third_admitted = thirdDelivery.Admitted, third_reason = thirdDelivery.RejectReasonCode,
                    train_calls_before = trainCallsBeforeDup, train_calls_after = trainCallsAfterDup
                },
                new { first_admitted = true, repeat_admitted = false, repeat_reason = "DUPLICATE_DELIVERY_IDEMPOTENT_NO_OP", extra_train_calls = 0 },
                "7-implementation-controls",
                dupOk ? "повторная доставка той же награды тому же владельцу — пустая операция с явной квитанцией и без единого нового обучения"
                      : "повторная доставка не оказалась однократной");

            // 7e. The liveness of the memory of the neighbour and the consumption of the input.
            var probeU2 = Ask(registry.Get(U2), U2, NeighbourProbe, "контроль живости памяти соседа на отдельном входе", ControlScope);
            var probeU1 = Ask(registry.Get(U1), U1, NeighbourProbe, "контроль потребления входа: другой текст запроса", ControlScope);
            var liveOk = !string.IsNullOrWhiteSpace(probeU2.answer);
            Check("CHK-11-neighbour-baseline-is-live", liveOk,
                new { probe_input = NeighbourProbe, u2_answer = probeU2.answer, u2_confidence = probeU2.confidence, u1_answer = probeU1.answer, u1_confidence = probeU1.confidence },
                new { answer_not_empty = true },
                "7-implementation-controls",
                liveOk ? "на отдельном контрольном входе память соседа отвечает: «не изменилось» означает сохранность ЖИВОЙ памяти, а не пустоту"
                       : "память соседа не ответила на контрольный вход");

            // 7f. The ledger of calls: an extra call with the same input increases
            // the count of calls but not the number of different inputs.
            var callsBefore = Ledger.Count(ControlScope, "native_query");
            var uniqueBefore = Ledger.UniqueInputs(ControlScope, "native_query");
            _ = Ask(registry.Get(U2), U2, NeighbourProbe, "намеренно лишний вызов с тем же входом для проверки ведомости", ControlScope);
            var callsAfter = Ledger.Count(ControlScope, "native_query");
            var uniqueAfter = Ledger.UniqueInputs(ControlScope, "native_query");
            var ledgerOk = callsAfter == callsBefore + 1 && uniqueAfter == uniqueBefore;
            Check("CHK-12-extra-call-changes-ledger-not-unique-inputs", ledgerOk,
                new { calls_before = callsBefore, calls_after = callsAfter, unique_inputs_before = uniqueBefore, unique_inputs_after = uniqueAfter },
                new { calls_delta = 1, unique_inputs_delta = 0 },
                "7-implementation-controls",
                ledgerOk ? "один лишний вызов с тем же входом увеличил счёт вызовов на единицу при неизменном числе разных входов"
                         : "ведомость вызовов не отличает число вызовов от числа разных входов");

            // 7g. A cancellation before the call of the memory.
            Ledger.Record("native_query_cancelled", "контроль отмены до обращения к памяти", U2 + "|" + Query + "|cancelled", ControlScope);
            var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            var cancelResult = registry.Get(U2).ExecuteAsync(
                new LogicalUnitRequest<string>(RunId, U2, UnitRole, DomainTag, Query, new LogicalExecutionFlags(), new Dictionary<string, object>()),
                cancelled.Token).GetAwaiter().GetResult();
            var cancelObservation = new
            {
                refused = !cancelResult.IsSuccess,
                error_code = cancelResult.ErrorCode,
                retrieval_performed = cancelResult.IsSuccess
            };

            // 7h. The final reading of the live world (a control of the implementation).
            var finalU1 = Capture(registry.Get(U1), U1, currentCorpus[U1], "итоговое чтение памяти U1 после всех случаев", ControlScope);
            var finalU2 = Capture(registry.Get(U2), U2, currentCorpus[U2], "итоговое чтение памяти U2 после всех случаев", ControlScope);

            WriteJson(RawDir + "/component-controls.json", new
            {
                honest_positive = honestVerdict.ToJson(),
                corruption_foreign_owner = new
                {
                    what_was_corrupted = "ответ и личность объекта НЕ адресованного владельца в КОПИИ квитанции; счёт владельцев и идентификаторы не менялись",
                    verifier_knew_mutation_name = false,
                    verifier_knew_arm_name = false,
                    verifier_received_dispatcher_boolean = false,
                    gold_recomputed_from_corrupted_data = false,
                    verdict = v1.ToJson()
                },
                corruption_swapped_updated_id = new
                {
                    what_was_corrupted = "поле «обновлённый владелец» в КОПИИ квитанции при прежнем изменённом состоянии",
                    verifier_knew_mutation_name = false,
                    new_fit_performed = false,
                    verdict = v2.ToJson()
                },
                duplicate_delivery = new { first_admitted = firstDelivery.Admitted, repeat_reason = secondDelivery.RejectReasonCode, extra_train_calls = trainCallsAfterDup - trainCallsBeforeDup },
                neighbour_liveness = new { probe = NeighbourProbe, u2_answer = probeU2.answer, u2_confidence = probeU2.confidence },
                input_consumption = new
                {
                    probe = NeighbourProbe,
                    u1_answer_on_other_text = probeU1.answer,
                    u1_answer_on_assigned_text = baseU1.AnswerReadoutLiteral,
                    input_sensitivity_status = probeU1.answer == baseU1.AnswerReadoutLiteral ? "VACUOUS_BY_ASSIGNED_CORPUS_SIZE_1" : "SENSITIVE",
                    honest_note = "назначенный набор содержит одну строку на владельца и число соседей равно единице, поэтому ближайшим соседом любого запроса остаётся единственная строка. Это предел назначенного состава данных, а не свойство адресации; различение запросов этим паспортом не измеряется"
                },
                cancellation = cancelObservation,
                final_live_world = new { u1 = finalU1.ToJson(), u2 = finalU2.ToJson() },
                not_observed = new[]
                {
                    new { edge = "diamond dependency", status = "NOT_OBSERVED", reason = "этим паспортом не назначен; требует настоящего потока, то есть подслучая P111.2" },
                    new { edge = "two valid alternatives", status = "NOT_OBSERVED", reason = "назначенный набор содержит один правильный ответ на владельца" },
                    new { edge = "cancel after completion", status = "NOT_OBSERVED", reason = "родной метод проверяет отмену только на входе; точки отмены после завершения в нём нет" }
                }
            });

            // ---------- stage 8. The sensitivity of the families of the state ----------
            Stage("8-state-family-sensitivity");
            var changedReceipt = receipts["case-U1/B"];
            var familySensitivity = new[]
            {
                new { family = "object_identity", meaning = "личность объекта памяти", status = changedReceipt.Before[U1].ObjectIdentity != changedReceipt.After[U1].ObjectIdentity ? "SENSITIVE" : "VACUOUS", note = "исправление создаёт новый экземпляр памяти, замена видна" },
                new { family = "answer_readout", meaning = "фактический ответ обычному потребителю", status = changedReceipt.Before[U1].AnswerReadoutSha != changedReceipt.After[U1].AnswerReadoutSha ? "SENSITIVE" : "VACUOUS", note = "единственная семья, которая читает выученное содержание через обычный путь потребителя" },
                new { family = "manifest_structural", meaning = "описание обученной модели без изменчивых измерений", status = changedReceipt.Before[U1].ManifestStructuralSha != changedReceipt.After[U1].ManifestStructuralSha ? "SENSITIVE" : "VACUOUS", note = "к исправлению ТОЛЬКО целевого ответа нечувствительно по устройству: число строк, размерности, число соседей и состав ингредиентов те же" },
                new { family = "corpus_provenance", meaning = "происхождение поданного набора", status = changedReceipt.Before[U1].CorpusProvenanceSha != changedReceipt.After[U1].CorpusProvenanceSha ? "SENSITIVE" : "VACUOUS", note = "это вход обучения, а не чтение памяти; пригодно как происхождение, не как доказательство состояния" },
                new { family = "tokenizer_state_bytes", meaning = "байты обученного словаря кусочков слов", status = "UNMEASURED", note = "у обученной единицы нет открытого способа выдать свой словарь; менять доступность продуктового кода запрещено, выдуманный отпечаток запрещён" },
                new { family = "index_state_bytes", meaning = "байты обученного указателя соседей", status = "UNMEASURED", note = "та же причина: поле закрыто" }
            };
            WriteJson(RawDir + "/state-family-sensitivity.json", new
            {
                families = familySensitivity,
                verified_sensitive_count = familySensitivity.Count(f => f.status == "SENSITIVE"),
                unmeasured_count = familySensitivity.Count(f => f.status == "UNMEASURED"),
                addressing_conclusion_rests_on = new[] { "object_identity", "answer_readout" },
                honest_note = "вывод об адресности опирается ТОЛЬКО на проверенно чувствительные семьи; неизмеренные в знаменатель не включены"
            });

            // ---------- stage 9. The budget ----------
            Stage("9-budget");
            var lessons = Ledger.Count(ScientificScope, "lesson_presentation");
            var sciTrains = Ledger.Count(ScientificScope, "native_train_call");
            var sciQueries = Ledger.Count(ScientificScope, "native_query");
            var coldCalls = Ledger.Count(ScientificScope, "train_call_rejected_cold");
            var ctrlQueries = Ledger.Count(ControlScope, "native_query");
            var ctrlTrains = Ledger.Count(ControlScope, "native_train_call");
            var budgetOk = lessons == 6 && sciTrains == 6 && sciQueries == 14 && coldCalls == 2 && ctrlTrains == 0;
            Check("CHK-13-budget-exact", budgetOk,
                new
                {
                    scientific = new { lesson_presentations = lessons, native_train_calls = sciTrains, native_queries = sciQueries, cold_observations = coldCalls, total_observations = sciQueries + coldCalls, non_model_observations = coldCalls, fits_for_s0_restore = 0, warmups = 0 },
                    implementation_controls = new { native_queries = ctrlQueries, native_train_calls = ctrlTrains, cancelled_queries = Ledger.Count(ControlScope, "native_query_cancelled") }
                },
                new { lesson_presentations = 6, native_train_calls = 6, native_queries = 14, cold_observations = 2, control_train_calls = 0 },
                "9-budget",
                budgetOk ? $"научный расход точен: 6 предъявлений уроков, 6 родных обучений, 14 родных запросов, 2 холодных наблюдения, 0 обучений для восстановления. Реализационные контроли — {ctrlQueries} запросов и ни одного обучения"
                         : "фактический расход не совпал с назначенным");
            WriteJson(RawDir + "/budget-audit.json", new
            {
                planned = new { lesson_presentations = 6, native_queries = 14, cold_observations = 2, total_observations = 16, non_model_observations = 2, fits_for_restore = 0, warmups = 0 },
                actual_scientific = new { lesson_presentations = lessons, native_train_calls = sciTrains, native_queries = sciQueries, cold_observations = coldCalls, total_observations = sciQueries + coldCalls, unique_query_inputs = Ledger.UniqueInputs(ScientificScope, "native_query") },
                actual_implementation_controls = new { native_queries = ctrlQueries, native_train_calls = ctrlTrains, cancelled_queries = Ledger.Count(ControlScope, "native_query_cancelled"), deliberate_extra_call = 1 },
                note = "число разных входов не равно числу вызовов: намеренно лишний вызов с тем же входом увеличивает только счёт вызовов. Поле «зачем» объясняет расход, но не вычитает его"
            });
            WriteJson(RawDir + "/call-ledger.json", Ledger.Snapshot());
            WriteJson(RawDir + "/progress-packets.json", ProgressPackets);

            // ---------- stage 10. The outcomes and the writing ----------
            Stage("10-write-results");
            var allRequiredPresent = RequiredCheckIds.All(id => Checks.Any(c => c.CheckId == id));
            var requiredPassed = RequiredCheckIds.All(id => Checks.Any(c => c.CheckId == id && c.CheckPassed));

            var u1CaseParity = verdicts["case-U1/A"].Verdict == verdicts["case-U1/B"].Verdict;
            var u2MiscreditFound = verdicts["case-U2/A"].Verdict == "MISCREDIT";
            var u2ArmBCorrect = verdicts["case-U2/B"].Verdict == "ADDRESSED_CORRECTLY";
            var hypothesisSupported = u2MiscreditFound && u2ArmBCorrect && u1CaseParity;

            wallAll.Stop();
            var cpuTotal = Process.GetCurrentProcess().TotalProcessorTime - cpuAtStart;
            var peakWorkingSet = Process.GetCurrentProcess().PeakWorkingSet64;

            WriteJson(ResultDir + "/arms.json", new
            {
                run_id = RunId, subcase = "P111.1", domain_profile = "D08",
                arms,
                verdicts = verdicts.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value.ToJson(), StringComparer.Ordinal),
                missing_owner_cases = missingResults
            });
            WriteJson(ResultDir + "/after.json", new
            {
                run_id = RunId,
                live_world_after_all_cases = new { u1 = finalU1.ToJson(), u2 = finalU2.ToJson() },
                note = "это итоговое чтение относится к реализационным контролям и объявлено отдельно от 14 научных запросов"
            });
            WriteJson(ResultDir + "/metrics.json", new
            {
                run_id = RunId, subcase = "P111.1", domain_profile = "D08", domain = "Оркестрация",
                executor_model = "Opus 5 (claude-opus-5), режим сессии по умолчанию",
                independent_reviewer = "не выполнялась",
                five_separate_outcomes = new
                {
                    process_status = "COMPLETED",
                    measurement_status = requiredPassed && allRequiredPresent ? "VALID" : "INVALID",
                    budget_status = budgetOk ? "WITHIN_ASSIGNMENT" : "EXCEEDED",
                    hypothesis_result = hypothesisSupported ? "SUPPORTED_FOR_ADDRESSING_METRIC" : "NO_OBSERVED_GAIN",
                    transfer_status = "NOT_ATTEMPTED",
                    transfer_reason = "продуктового потребителя этого экспериментального диспетчера не существует: паспорт называет его экспериментальной стыковкой, а не неисправностью текущего распорядителя обучения"
                },
                execution_status = "COMPLETED",
                learning_validity = "VALID_FOR_NAMED_UNIT",
                hypothesis_status = hypothesisSupported ? "SUPPORTED_FOR_NAMED_METRIC" : "OPEN",
                training_performed = new
                {
                    learner_file_method = "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs :: KnnLogicalUnit<TInput,TOutput>.Train (строка 160)",
                    what_is_trained = "словарь кусочков слов BpeTokenizer.Train(text, vocabSize: 320) (строка 252), указатель соседей HnswIndex с добавлением векторов (строка 281) и отображение запроса в ответ",
                    writer = "KnnLogicalUnit.Train",
                    changed_state = "новый обученный экземпляр с собственными словарём, указателем и отображением ответа",
                    ordinary_consumer = "KnnLogicalUnit.ExecuteAsync (строка 351) через договор ILogicalUnit из 00.Core/LogicalContracts.cs",
                    neural_updates = 0,
                    neural_updates_reason = "путь обучаемой памяти единицы: нейронных градиентов в этом механизме нет по устройству; договор 34 прямо называет обучение памяти и словаря настоящим обучением этого учителя",
                    native_train_calls_total = sciTrains,
                    lesson_presentations = lessons,
                    trained_state_changed = true,
                    trained_state_change_evidence = "у адресованного владельца изменились личность объекта памяти и фактический ответ обычному потребителю",
                    unchanged_by_design = "у НЕ адресованного владельца личность объекта и буквальный ответ те же",
                    gold_not_substituted = "правильный ответ принесён паспортом отдельным полем квитанции и не выводится из фактического ответа модели"
                },
                addressing_results = new
                {
                    u1_case_arm_parity = u1CaseParity,
                    u1_case_a_verdict = verdicts["case-U1/A"].Verdict,
                    u1_case_b_verdict = verdicts["case-U1/B"].Verdict,
                    u2_case_a_verdict = verdicts["case-U2/A"].Verdict,
                    u2_case_b_verdict = verdicts["case-U2/B"].Verdict,
                    missing_case_a_verdict = verdicts["case-missing/A"].Verdict,
                    missing_case_b_verdict = verdicts["case-missing/B"].Verdict,
                    correct_recipient_credit_arm_a = verdicts.Count(p => p.Key.EndsWith("/A", StringComparison.Ordinal) && p.Value.Verdict == "ADDRESSED_CORRECTLY") + " из 2 обучающих случаев",
                    correct_recipient_credit_arm_b = verdicts.Count(p => p.Key.EndsWith("/B", StringComparison.Ordinal) && p.Value.Verdict == "ADDRESSED_CORRECTLY") + " из 2 обучающих случаев",
                    miscredit_count_arm_a = verdicts.Count(p => p.Key.EndsWith("/A", StringComparison.Ordinal) && p.Value.Verdict == "MISCREDIT"),
                    miscredit_count_arm_b = verdicts.Count(p => p.Key.EndsWith("/B", StringComparison.Ordinal) && p.Value.Verdict == "MISCREDIT"),
                    unselected_mutation_count = verdicts.Count(p => p.Value.Verdict == "MISCREDIT"),
                    duplicate_delivery_idempotent = dupOk,
                    retention_of_untouched_owner = neighbourPreservedAll
                },
                cost = new
                {
                    wall_ms_total = wallAll.Elapsed.TotalMilliseconds,
                    allocated_bytes_total_thread = GC.GetAllocatedBytesForCurrentThread() - allocAtStart,
                    cpu_ms_total_process = cpuTotal.TotalMilliseconds,
                    cpu_ms_per_arm = (object?)null,
                    cpu_ms_per_arm_reason = "процессорное время одного плеча ниже шага счётчика процесса; не измерено",
                    peak_working_set_bytes_process = peakWorkingSet,
                    peak_working_set_per_arm = (object?)null,
                    peak_working_set_per_arm_reason = "пик рабочего набора измеряется процессом целиком и по плечам не разделяется",
                    retained_heap_bytes_end = GC.GetTotalMemory(false),
                    retained_heap_per_arm = (object?)null,
                    retained_heap_per_arm_reason = "принудительная сборка мусора между плечами изменила бы измеряемые условия; не измерено",
                    preparation_cost = preparationCost,
                    training_cost_per_call = trainingCost,
                    reading_cost = readingCost
                },
                model_structure = new
                {
                    model_layers_total = (object?)null,
                    model_layers_trainable = (object?)null,
                    model_layers_reason = "N/A: путь обучаемой памяти единицы, нейронных слоёв в нём нет",
                    unit_levels = "уровень 2 договора обучаемой машины: ILogicalUnit",
                    unit_levels_before = "уровень 2",
                    unit_levels_after = "уровень 2",
                    flow_levels = (object?)null,
                    flow_levels_reason = "N/A: поток в этом подслучае не участвует; поток — подслучай P111.2, этим паспортом не назначен",
                    executed_depth = 1
                },
                state_family_sensitivity = familySensitivity,
                required_check_ids = RequiredCheckIds,
                required_checks = Checks.Select(c => c.ToJson()).ToArray(),
                all_required_checks_present = allRequiredPresent,
                all_required_checks_passed = requiredPassed,
                source_identity = sourceIdentity,
                conclusion_boundary = new[]
                {
                    "Плечо A — назначенная абляция адресации, а не доказанная неисправность текущего продуктового распорядителя обучения LearningEventScheduler.",
                    "Новый механизм типизированной замены НЕ объявляется исправлением всех потребителей награды.",
                    "Проверено только поведение экспериментального диспетчера над двумя родными обученными единицами с одной строкой набора каждая.",
                    "Различение разных текстов запроса этим паспортом не измеряется: при одной строке набора и одном соседе ответ постоянен по входу.",
                    "Подслучаи P111.2 (ребро потока) и P111.3 (полный отрицательный контроль невыбранных ветвей) этим прогоном не выполнены."
                }
            });
            WriteJson(ResultDir + "/status.json", new
            {
                run_id = RunId, subcase = "P111.1", domain_profile = "D08",
                process_status = "COMPLETED",
                measurement_status = requiredPassed && allRequiredPresent ? "VALID" : "INVALID",
                budget_status = budgetOk ? "WITHIN_ASSIGNMENT" : "EXCEEDED",
                hypothesis_result = hypothesisSupported ? "SUPPORTED_FOR_ADDRESSING_METRIC" : "NO_OBSERVED_GAIN",
                transfer_status = "NOT_ATTEMPTED",
                learning_validity = "VALID_FOR_NAMED_UNIT",
                required_checks_passed = Checks.Count(c => c.CheckPassed) + " из " + Checks.Count
            });
            WriteJson(ResultDir + "/stages.json", Stages);

            Console.WriteLine();
            Console.WriteLine("ИТОГ:");
            Console.WriteLine($"  исходный уровень на одном и том же запросе «{Query}»: U1 «{baseU1.AnswerReadoutLiteral}», U2 «{baseU2.AnswerReadoutLiteral}»");
            foreach (var p in verdicts.OrderBy(p => p.Key, StringComparer.Ordinal))
                Console.WriteLine($"  {p.Key}: выбран «{receipts[p.Key].SelectedId}», обновлён «{(receipts[p.Key].UpdatedId.Length == 0 ? "никто" : receipts[p.Key].UpdatedId)}» -> {p.Value.Verdict}");
            Console.WriteLine($"  обязательных проверок принято: {Checks.Count(c => c.CheckPassed)} из {Checks.Count}");
            Console.WriteLine($"  бюджет: уроков {lessons}, родных запросов {sciQueries}, холодных наблюдений {coldCalls}");

            if (!allRequiredPresent || !requiredPassed) return 2;
            if (!budgetOk) return 3;
            return 0;
        }
        catch (Exception ex)
        {
            var failure = new
            {
                stage = _stage,
                exception_type = ex.GetType().FullName,
                message = ex.Message,
                stack = ex.StackTrace,
                stages_completed = Stages,
                checks_so_far = Checks.Select(c => c.ToJson()).ToArray(),
                call_ledger = Ledger.Snapshot()
            };
            try
            {
                Directory.CreateDirectory(RawDir);
                WriteJson(RawDir + "/failure.json", failure);
                WriteJson(ResultDir + "/status.json", new { run_id = RunId, process_status = "FAILED", stage = _stage, error = ex.Message, measurement_status = "INVALID" });
            }
            catch { /* saving the refusal must not replace the refusal itself */ }
            Console.Error.WriteLine($"ОТКАЗ на стадии {_stage}: {ex.Message}");
            Console.Error.WriteLine(ex.StackTrace);
            return 1;
        }
    }
}
