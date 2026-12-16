using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace P131;

// Host-only experimental contracts. No method here translates or trains a machine.
public static class Contract
{
    public const string Head = "ca2deeedea88fe909935694ff50dec49ab3de04b";
    public const string Experiment = "P131-NEGATION-LEARNING-01";
    public const string Owner = "executor-en_ru";
    public const string Topic = "technical";
    public static readonly string[] PanelIds = Enumerable.Range(1, 8).Select(i => $"P{i}")
        .Concat(new[] { "N", "H", "X" }.SelectMany(g => Enumerable.Range(1, 4).Select(i => $"{g}{i}"))).ToArray();
    public static readonly string[] RequiredChecks =
    [
        "GoldIndependentOfActual", "RequiredIdsExact", "RefusalIsNotCorrectTranslation",
        "NegationPolarityWholeToken", "ConfidenceMustBeFinite", "StateAndAssemblyIdentityRequired",
        "MissingReaderReceiptFailsTerminal", "SuccessfulBuildDoesNotMeanSuccessfulRun",
        "FullCheckpointHonestFixtureAccepted", "TopicOnlyMutationRejected",
        "KnnPayloadWithRehashedIdentityRejected", "ProvenanceMultiplicityMutationRejected",
        "MissingExpectedCheckpointRejected", "ControlFailureReachesTerminal"
    ];
    // Trusted IDs come from code, never from a receipt's self-declared list.
    public static readonly string[] RequiredGates =
    ["SOURCE_BINDING", "DATA_BINDING", "DOSE", "S0_QUALIFIED", "INITIAL_IDENTITIES",
     "TRAINING", "STATE_EXPECTATION", "RESTORE", "RAW_ROWS", "CONTROLS"];
    public static readonly Dictionary<string, string> DataPins = new(StringComparer.Ordinal)
    {
        ["positive.json"] = "f031e51c964adb723cf8f841b75547a7b2daef2bfd7adf2624c0d99569d996b3",
        ["negative-B.json"] = "b1ff1c91ac561264055d7153ccbd6b24a1918e123e563d6ce8d2068097956a25",
        ["negative-C.json"] = "60341fe7cc0005a0d19b7bd3aaa730e6f2a28f2af2dab1de437284c8cff688b9",
        ["panel.json"] = "8475b29c81cf3f2ceb31242112d13dc4c348aa08cb49ef3860f60a4d72ceaf5b",
        ["gold.json"] = "35685a93e123577a68bb419d23df287cdff36d77af116666bcc980ffa7803ad3"
    };
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true
    };
    public static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    public static string FileHash(string path) => Hash(File.ReadAllBytes(path));
    public static JsonNode ReadNode(string path) => JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8))
        ?? throw new InvalidDataException($"Null JSON: {path}");
    public static T Read<T>(string path) => JsonSerializer.Deserialize<T>(File.ReadAllText(path, Encoding.UTF8), Json)
        ?? throw new InvalidDataException($"Null JSON: {path}");
    public static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
    public static void Write(string path, object value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(stream, value, Json);
    }
    public static void WriteText(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(text);
    }
    public static string String(JsonNode? node, string key) => node?[key]?.GetValue<string>()
        ?? throw new InvalidDataException($"Missing string {key}");
    public static bool ExactIds(IEnumerable<string> actual, IEnumerable<string> expected)
    {
        var a = actual.ToArray();
        var e = expected.ToArray();
        return a.Length == e.Length && a.Distinct(StringComparer.Ordinal).Count() == a.Length
            && a.Order(StringComparer.Ordinal).SequenceEqual(e.Order(StringComparer.Ordinal));
    }
    public static void Separate(string input, string output)
    {
        var a = Path.GetFullPath(input).TrimEnd('/', '\\') + Path.DirectorySeparatorChar;
        var b = Path.GetFullPath(output).TrimEnd('/', '\\') + Path.DirectorySeparatorChar;
        Require(!a.StartsWith(b, StringComparison.OrdinalIgnoreCase) && !b.StartsWith(a, StringComparison.OrdinalIgnoreCase), "INPUT_OUTPUT_OVERLAP");
    }
    public static Dictionary<string, string> Inventory(string root) => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
        .Order(StringComparer.Ordinal).ToDictionary(x => Path.GetRelativePath(root, x).Replace('\\', '/'), FileHash, StringComparer.Ordinal);
    public static bool SameInventory(Dictionary<string, string> a, Dictionary<string, string> b)
        => a.Count == b.Count && a.All(x => b.TryGetValue(x.Key, out var hash) && hash == x.Value);
    public static bool BoundIdentity(string? state, string? assembly, string expectedState, string expectedAssembly)
        => !string.IsNullOrWhiteSpace(state) && !string.IsNullOrWhiteSpace(assembly)
            && state == expectedState && assembly == expectedAssembly;

    public static int FinalExit(JsonArray checks, IReadOnlyList<string> required, bool readerComplete, bool buildSuccess)
    {
        if (!readerComplete || !buildSuccess) return 9;
        try
        {
            if (!ExactIds(checks.Select(x => String(x!, "id")), required)) return 9;
            return checks.All(x => x!["passed"] is JsonValue value && value.TryGetValue<bool>(out var b) && b) ? 0 : 9;
        }
        catch (Exception e) when (e is InvalidOperationException or InvalidDataException or FormatException) { return 9; }
    }
}

public sealed record Mapping(string SourcePhrase, string TargetPhrase);
public sealed record Lesson(string Id, string Source, string Chosen, Mapping[] PhraseMappings);
public sealed record PanelCase(string Id, string Group, string Source);
public sealed record GoldCase(string Id, string Expected);
public sealed record RawRow(string Arm, string Id, string Group, string Source, string Actual, bool Refusal,
    double Confidence, string Verdict, string Flow, string Adapter, string StateIdentity,
    long NativeStateVersion, bool ExactMemoryAvailable, string SelectedPath,
    Dictionary<string, string> NativeMetrics, string[] Warnings, double WallMs);
public sealed record StateEnvelope(string Identity, JsonNode Payload);

public sealed class DataSet
{
    public Lesson[] Positive { get; }
    public Lesson[] B { get; }
    public Lesson[] C { get; }
    public PanelCase[] Panel { get; }
    public GoldCase[] Gold { get; }
    public DataSet(string root)
    {
        foreach (var pin in Contract.DataPins)
            Contract.Require(Contract.FileHash(Path.Combine(root, pin.Key)) == pin.Value, "DATA_PIN: " + pin.Key);
        Positive = Lessons(Contract.ReadNode(Path.Combine(root, "positive.json")));
        B = Lessons(Contract.ReadNode(Path.Combine(root, "negative-B.json")));
        C = Lessons(Contract.ReadNode(Path.Combine(root, "negative-C.json")));
        Panel = Contract.ReadNode(Path.Combine(root, "panel.json"))["cases"]!.Deserialize<PanelCase[]>(Contract.Json)!;
        Gold = Contract.ReadNode(Path.Combine(root, "gold.json"))["cases"]!.Deserialize<GoldCase[]>(Contract.Json)!;
        Contract.Require(Contract.ExactIds(Panel.Select(x => x.Id), Contract.PanelIds)
            && Panel.Select(x => x.Id).SequenceEqual(Contract.PanelIds)
            && Contract.ExactIds(Gold.Select(x => x.Id), Contract.PanelIds), "PANEL_IDS");
        Contract.Require(Positive.Length == 8 && B.Length == 4 && C.Length == 4, "LESSON_COUNTS");
        for (int i = 0; i < 4; i++)
        {
            Contract.Require(B[i].Id == $"N{i + 1}" && C[i].Id == B[i].Id && C[i].Source == B[i].Source
                && C[i].Chosen == B[(i + 1) % 4].Chosen, "TARGET_ONLY_CYCLE");
            foreach (var l in new[] { B[i], C[i] })
                Contract.Require(l.PhraseMappings.Length == 1 && l.PhraseMappings[0] == new Mapping(l.Source, l.Chosen), "WHOLE_PHRASE_ONLY");
        }
    }
    private static Lesson[] Lessons(JsonNode doc)
    {
        Contract.Require(Contract.String(doc, "sourceId") == "simulation", "SOURCE_ID");
        return doc["lessons"]!.AsArray().Select(x =>
        {
            Contract.Require(x!["heldOut"]!.GetValue<bool>() == false, "HELD_OUT_TRAINING");
            return new Lesson(Contract.String(x, "id"), Contract.String(x, "source"), Contract.String(x, "chosen"),
                x["phraseMappings"]!.Deserialize<Mapping[]>(Contract.Json)!);
        }).ToArray();
    }
}
