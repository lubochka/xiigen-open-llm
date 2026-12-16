using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ScopedExpressionExperiment;

// Frozen card literals. These syntax expectations are an independent, finite rubric;
// the checker never calls either extractor or CanonicalType to produce its expected result.
internal sealed record MethodSpec(string Fragment, string Name, string BodyKind, string Payload,
    string[] Ordinary, string[] ScopeA, string[] ScopeB);
internal sealed record Fixture(string Id, string Owner, string Source, MethodSpec[] Methods);
internal static class Contract
{
    internal const string Id = "METHOD-KNN-SCOPED-EXPRESSION-TARGET-01";
    internal const string Attempt = "attempt-0001";
    internal const string Pin = "468b2c4c30b7d5036bb9535a23e568c405142ebf";
    internal static string[] Bag(string value) => value.Length == 0 ? [] : value.Split(',');
    private static MethodSpec M(string fragment, string name, string kind, string payload,
        string ordinary, string a, string b) => new(fragment, name, kind, payload, Bag(ordinary), Bag(a), Bag(b));
    internal static readonly Fixture[] Fixtures =
    [
        new("T1", "A", "class A{void M(){for(int i=0;i<2;i++){}}async Task<int> N()=>await R();}",
        [M("void M(){for(int i=0;i<2;i++){}}", "M", "block", "{for(int i=0;i<2;i++){}}", "For,NumericLiteral,LessThan,PostIncrement,Block", "For,NumericLiteral,LessThan,PostIncrement,Block", "For,NumericLiteral,LessThan,PostIncrement,Block"),
         M("async Task<int> N()=>await R();", "N", "expression", "await R()", "Await,Call", "", "Await,Call")]),
        new("T2", "B", "class B{void M(int n){if(n<0)return;}async Task<int> N(){return await R();}}",
        [M("void M(int n){if(n<0)return;}", "M", "block", "{if(n<0)return;}", "If,LessThan,NumericLiteral,Ret", "If,LessThan,NumericLiteral,Ret", "If,LessThan,NumericLiteral,Ret"),
         M("async Task<int> N(){return await R();}", "N", "block", "{return await R();}", "Ret,Await,Call", "Ret,Await,Call", "Ret,Await,Call")]),
        new("T3", "C", "class C{void M(){try{}catch{}}int N()=>Calc();}",
        [M("void M(){try{}catch{}}", "M", "block", "{try{}catch{}}", "Try,Block,Catch", "Try,Block,Catch", "Try,Block,Catch"),
         M("int N()=>Calc();", "N", "expression", "Calc()", "Call", "", "Call")]),
        new("T4", "D", "class D{void M(){while(false){}}void N(){}}",
        [M("void M(){while(false){}}", "M", "block", "{while(false){}}", "While,FalseLiteral,Block", "While,FalseLiteral,Block", "While,FalseLiteral,Block"),
         M("void N(){}", "N", "block", "{}", "", "", "")]),
        new("S1", "S", "class S{System.Func<Task> N()=>async()=>await R();}",
        [M("System.Func<Task> N()=>async()=>await R();", "N", "expression", "async()=>await R()", "ParenthesizedLambda,Await,Call", "", "")]),
        new("S2", "S", "class S{int N(){int Local(){try{return 1;}catch{return 0;}}return 8;}}",
        [M("int N(){int Local(){try{return 1;}catch{return 0;}}return 8;}", "N", "block", "{int Local(){try{return 1;}catch{return 0;}}return 8;}", "LocalFunction,Block,Try,Ret,NumericLiteral,Catch", "Ret,NumericLiteral", "Ret,NumericLiteral")])
    ];
    internal static readonly string[] Exams =
    [
        "class QA{void Query(){for(int i=0;i<2;i++){}}}",
        "class QB{void Query(int n){if(n<0)return;}}",
        "class QC{void Query(){try{}catch{}}}",
        "class QD{void Query(){while(false){}}}"
    ];
    // Evaluation only. No producer, extractor or predictor receives these labels.
    internal static readonly string[] Gold = ["Async", "Async", "Mixed", "Simple"];
    internal static readonly string[] Arms = ["A-k1", "B-k1", "A-k5", "B-k5"];
    internal static readonly string[] RequiredChecks =
    ["SOURCE_BINDING", "COPY_A_NATIVE_FIDELITY", "SCOPE_TARGET", "SCOPE_CONTROL",
     "CURRENT_QUERY_UNCHANGED", "ACTUAL_NATIVE_PAIRS", "ANSWER_COMPLETENESS",
     "LEARNED_BLOCK_CONTROLS", "DOSE", "MEASUREMENTS"];
    internal static string CheckType(string id) => id == "LEARNED_BLOCK_CONTROLS" ? "learning_control" : "procedure_integrity";
    internal static Fixture Get(string id) => Fixtures.Single(x => x.Id == id);
    internal static bool SetEqual(string[] left, string[] right) => left.Length == left.Distinct(StringComparer.Ordinal).Count()
        && right.Length == right.Distinct(StringComparer.Ordinal).Count()
        && new HashSet<string>(left, StringComparer.Ordinal).SetEquals(right);
    internal static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    internal static string Hash(string value) => Hash(Encoding.UTF8.GetBytes(value));
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = false, RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true };
    internal static void WriteNew<T>(string path, T value)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(stream, value, Json);
    }
    internal static T Read<T>(string path) => JsonSerializer.Deserialize<T>(File.ReadAllBytes(path), Json)
        ?? throw new InvalidDataException($"Null JSON root: {path}");
}

// These records contain observations, never a serializable replacement for native trained state.
internal sealed record PackedEvidence(string PackedString, string[] KindBag, short FileId, int IndexInFile);
internal sealed record MethodEvidence(PackedEvidence Packed, string[] TargetBag, string Symbol,
    string Owner, int SpanStart, int SpanLength, string BodyKind, int PayloadStart, int PayloadLength,
    string Payload, string RootKind, string[] ExcludedCallableFragments);
internal sealed record MaterialEvidence(string FixtureId, string Variant, short FileId,
    string SourcePath, string SourceSha256, string SourceText, string ProjectionVersion, MethodEvidence[] Methods,
    string[] TargetKeys);
internal sealed record FidelityEvidence(MaterialEvidence Native, MaterialEvidence CopiedA, MaterialEvidence CopiedB);
internal sealed record PairEvidence(PackedEvidence Current, PackedEvidence Next);
internal sealed record CompileInput(string Path, string Sha256);
internal sealed record ExamEvidence(string Id, string SourcePath, string SourceSha256, string SourceText, PackedEvidence Query);
internal sealed record Answer(string Id, string Phase, string Value, PackedEvidence Query, double? WallMs);
internal sealed record ResourceSample(string Operation, string Identity, double? WallMs, double? CpuMs,
    long AllocatedBytes, long ManagedBytesBefore, long ManagedBytesAfter, long? PeakWorkingSetBytes);
internal sealed class ArmEvidence
{
    [JsonRequired] public string Id { get; set; } = "";
    [JsonRequired] public string Variant { get; set; } = "";
    [JsonRequired] public int K { get; set; }
    [JsonRequired] public string InstanceId { get; set; } = "";
    [JsonRequired] public List<MaterialEvidence> Materials { get; set; } = [];
    [JsonRequired] public PairEvidence[] BeforePairs { get; set; } = [];
    [JsonRequired] public PairEvidence[] AfterPairs { get; set; } = [];
    [JsonRequired] public int? NativeBeforeTrainingPairs { get; set; }
    [JsonRequired] public int? NativeAfterTrainingPairs { get; set; }
    [JsonRequired] public List<Answer> Answers { get; set; } = [];
    [JsonRequired] public int TrainCalls { get; set; }
    [JsonRequired] public int PairPresentations { get; set; }
    [JsonRequired] public int PredictCalls { get; set; }
    [JsonRequired] public int? TrainReturnedPairs { get; set; }
    [JsonRequired] public bool? TrainSucceeded { get; set; }
    [JsonRequired] public string? TrainError { get; set; }
    [JsonRequired] public long? ManagedRetainedEstimateBytes { get; set; }
    [JsonRequired] public string RetainedEstimateScope { get; set; } = "Process managed heap delta after forced GC; includes the Train measurement record and excludes the later reflection snapshot. It is not a native object-size proof; nonpositive delta is UNKNOWN.";
}
internal sealed class RunEvidence
{
    [JsonRequired] public string ExperimentId { get; set; } = Contract.Id;
    [JsonRequired] public string AttemptId { get; set; } = Contract.Attempt;
    [JsonRequired] public string SourcePin { get; set; } = Contract.Pin;
    [JsonRequired] public string Stage { get; set; } = "PRE_MODEL";
    [JsonRequired] public string SourceFileSha256 { get; set; } = "";
    [JsonRequired] public string CardSha256 { get; set; } = "";
    [JsonRequired] public string ExecutedAssemblySha256 { get; set; } = "";
    [JsonRequired] public string NativeAssemblySha256 { get; set; } = "";
    [JsonRequired] public string NeighbourTrace { get; set; } = "NOT_EXPOSED";
    [JsonRequired] public string Checkpoint { get; set; } = "N/A: no native save/load API; snapshots below are read-only observations, not checkpoints.";
    [JsonRequired] public DateTimeOffset StartedUtc { get; set; } = DateTimeOffset.UtcNow;
    [JsonRequired] public DateTimeOffset? FinishedUtc { get; set; }
    [JsonRequired] public List<FidelityEvidence> Fidelity { get; set; } = [];
    [JsonRequired] public List<ArmEvidence> Arms { get; set; } = [];
    [JsonRequired] public List<ResourceSample> Resources { get; set; } = [];
    [JsonRequired] public List<CompileInput> CompileInputs { get; set; } = [];
    [JsonRequired] public List<ExamEvidence> Exams { get; set; } = [];
    [JsonRequired] public List<string> Errors { get; set; } = [];
    [JsonRequired] public ScopeCalibration? ScopeCalibration { get; set; }
}
internal sealed record Finding(string Stage, string Reason, string Field, string Expected, string Observed);
internal sealed record ScopeCalibration(MaterialEvidence Honest, MaterialEvidence Corrupt,
    Finding[] HonestFindings, Finding[] CorruptFindings, string ExpectedStage, string ExpectedReason,
    string ChangedField);
internal sealed record Check(string Id, string Type, bool? Passed, string Consumer, string Predicate,
    string Expected, string Observed, Finding[] Findings);
internal sealed record Verdict(string Procedure, string LearningControls, int ExitCode, string[] Reasons, Check[] Checks);
internal sealed record FinalizerControl(string Id, string Mutation, int ExpectedExit, int ObservedExit, string ObservedLearningControls);
internal sealed record CounterfactualControl(string Id, string EvidenceType, int ExpectedExit, int ObservedExit,
    string ExpectedLearningControls, string ObservedLearningControls, Check[] Checks);
internal sealed record SchemaControl(string Field, string ExpectedStage, string ObservedStage,
    bool ExpectedAccepted, bool ObservedAccepted, string Detail);
