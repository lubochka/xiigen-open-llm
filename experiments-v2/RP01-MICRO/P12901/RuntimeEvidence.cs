// An observation of the standard path; the trainer is not copied and not replaced.
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using TranslationDomain;
namespace P12901Experiment;

internal static class Evidence
{
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() } };
    internal static string Root = "";
    internal static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    internal static byte[] Bytes<T>(T value) => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, Json) + "\n");
    internal static void Write<T>(string name, T value)
    {
        var path = Path.Combine(Root, name);
        File.WriteAllBytes(path + ".tmp", Bytes(value));
        File.Move(path + ".tmp", path, overwrite: true);
    }
    internal static void Event(string kind, object value) => File.AppendAllText(Path.Combine(Root, "events.ndjson"),
        JsonSerializer.Serialize(new { utc = DateTimeOffset.UtcNow, pid = Environment.ProcessId, kind, value },
            new JsonSerializerOptions(Json) { WriteIndented = false }) + "\n", new UTF8Encoding(false));
    internal static JsonNode Read(string name) => JsonNode.Parse(File.ReadAllBytes(Path.Combine(Root, name)))!;
    internal static object FileFact(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return new { path = Path.GetFullPath(path), bytes = bytes.Length, sha256 = Hash(bytes),
            utf8_bom = bytes.AsSpan().StartsWith(new byte[] { 239, 187, 191 }) };
    }
    internal static string StateHash(TranslationMachineCheckpoint c)
        => Hash(Bytes(c with { ExportedAtUtc = DateTimeOffset.UnixEpoch }));
    internal static TranslationMachineCheckpoint ReadCheckpoint(string name)
        => JsonSerializer.Deserialize<TranslationMachineCheckpoint>(File.ReadAllBytes(Path.Combine(Root, name)), TranslationCheckpointJsonOptions.Standard)!;
    internal static void Require(bool value, string code) { if (!value) throw new InvalidOperationException(code); }
}
internal sealed record Cost(double ElapsedMs, double ProcessCpuMs, long AllocatedBytes, long PeakWorkingSetBytes);
internal sealed class Meter
{
    readonly Stopwatch elapsed = Stopwatch.StartNew();
    readonly double cpu = Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
    readonly long allocated = GC.GetTotalAllocatedBytes(precise: true);
    internal Cost Stop()
    {
        elapsed.Stop(); using var p = Process.GetCurrentProcess();
        return new(elapsed.Elapsed.TotalMilliseconds, p.TotalProcessorTime.TotalMilliseconds - cpu,
            GC.GetTotalAllocatedBytes(precise: true) - allocated, p.PeakWorkingSet64);
    }
}
internal sealed record Caller(string Type, string Method, int IlOffset, string? File, int Line);
internal sealed record IterationEvent(string Call, int Enumeration, string Event, string? RowId,
    bool? HeldOut, bool NativeTrainingCallsite, IReadOnlyList<Caller> Callers);

// Count, the indexer, the values and the order are unchanged. The resumption
// of the iteration AFTER yield is counted and not a direct hook of TrainOnExample. The raw stacks are kept
// for a repeated analysis without Train. The price of gathering the stacks enters the measurement.
internal sealed class ObservedRows(string call, IReadOnlyList<TranslationLearningExample> rows) : IReadOnlyList<TranslationLearningExample>
{
    internal readonly List<IterationEvent> Events = [];
    int enumeration;
    public int Count => rows.Count;
    public TranslationLearningExample this[int index] => rows[index];
    public IEnumerator<TranslationLearningExample> GetEnumerator() => Walk().GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    [MethodImpl(MethodImplOptions.NoInlining)]
    static Caller[] Stack() => new StackTrace(true).GetFrames().Select(f => new Caller(
        f.GetMethod()?.DeclaringType?.FullName ?? "?", f.GetMethod()?.Name ?? "?",
        f.GetILOffset(), f.GetFileName(), f.GetFileLineNumber())).ToArray();
    void Observe(int id, string kind, TranslationLearningExample? row)
    {
        var stack = Stack();
        var native = stack.FirstOrDefault(c => c.Type == typeof(TranslationMachine).FullName);
        // The PDB binds the concrete foreach to source:487. Other Where/Count/
        // ToArray of this method are not accepted; the absence of a PDB is not replaced by +1.
        var callsite = native is { Method: "TrainStructuredBatchAsync", Line: 487 };
        Events.Add(new(call, id, kind, row?.ExampleId, row?.HeldOut, callsite, stack));
    }
    IEnumerable<TranslationLearningExample> Walk()
    {
        var id = ++enumeration; Observe(id, "start", null);
        foreach (var row in rows) { Observe(id, "yield", row); yield return row; Observe(id, "resumed", row); }
        Observe(id, "end", null);
    }
    internal int Completed => Events.Count(e => e.Event == "resumed" && e.HeldOut == false && e.NativeTrainingCallsite);
}
internal static class LiveIdentity
{
    static readonly FieldInfo Published = typeof(TranslationMachine).GetField("_publishedVersion", BindingFlags.Instance | BindingFlags.NonPublic)!;
    static object Property(object owner, string name) => owner.GetType().GetProperty(name)!.GetValue(owner)!;
    internal static object Holder(TranslationMachine m) => Published.GetValue(m)!;
    internal static object Capture(TranslationMachine m)
    {
        var holder = Holder(m); var runtime = Property(holder, "Runtime");
        var trainers = (IReadOnlyDictionary<string, ITranslationUnitTrainer>)Property(holder, "UnitTrainers");
        return new { publication = m.CurrentStateVersion, holder = RuntimeHelpers.GetHashCode(holder),
            runtime = RuntimeHelpers.GetHashCode(runtime), flow = RuntimeHelpers.GetHashCode(Property(holder, "Flow")),
            knn = RuntimeHelpers.GetHashCode(Property(runtime, "KnnStore")), trainer_keys = trainers.Keys.Order().ToArray(),
            en_ru_trainer = RuntimeHelpers.GetHashCode(trainers[TranslationUnitIds.ExecutorEnRu]),
            trainer_type = trainers[TranslationUnitIds.ExecutorEnRu].GetType().AssemblyQualifiedName };
    }
}
