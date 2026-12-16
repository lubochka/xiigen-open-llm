// The entry point of one arm of the corrected setup of experiment 43 (node SC02).
//
// The difference from the original node is only in the setup and not in the factor: the set is always
// the control one, of length 64, both arms work on it; before the comparison goes a common
// acquisition section that teaches the last token of the answer.
using System.Text.Json;
using ContinuousLearning;

const string Host = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC02";
const string SourcePin = "dd150aa5216e42b8a8bba14955337398ec5f8397";
const string DonorPath =
    "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/results/trained-weights.bin";
const string DonorSha256 = "ba8ec8c20250bc431da4bf9993ff22c508422cd7224b5c57cec33ce7b98c6e0e";
const string ControlSha256 = "649df762a811b645b3fb67f35d705031f848ff205d6dec8f5e0f471714dfe048";

// The arm is compiled into the build itself: the argument must match what it was built with.
#if SC02_ARM_A
const string AssemblyVariant = "A";
#elif SC02_ARM_B
const string AssemblyVariant = "B";
#else
#error SC02: Variant A or B must be defined at build time.
#endif

var arguments = ParseArguments(args);
var arm = arguments["arm"];
var root = arguments["root"].Replace('\\', '/').TrimEnd('/');

if (arm is not ("A" or "B")) return Fail("SC02_ARM_INVALID", $"arm={arm}");
if (!string.Equals(arm, AssemblyVariant, StringComparison.Ordinal))
    return Fail("SC02_ARM_ASSEMBLY_MISMATCH", $"assembly={AssemblyVariant} argument={arm}");
if (!Path.IsPathFullyQualified(root)) return Fail("SC02_ROOT_NOT_ABSOLUTE", $"root={root}");

// Phase one: both arms train on the control set after the common acquisition.
const string Phase = "compare";

var request = new Sc02Request(
    Phase, arm, root, Host, SourcePin,
    Host + "/fixture-control.jsonl", ControlSha256,
    DonorPath, DonorSha256,
    Host + "/authority-salt.bin");

var receiptPath = Path.Combine(root, Phase, arm, "entry-receipt.json");
var started = DateTimeOffset.UtcNow;
try
{
    Sc02ExperimentBridge.Run(request, CancellationToken.None);
}
catch (Exception exception)
{
    WriteReceipt(receiptPath, started, arm, Phase, AssemblyVariant, "FAILED",
        exception.GetType().Name + ":" + exception.Message);
    Console.Error.WriteLine("SC02_FAILED " + exception.GetType().Name + ": " + exception.Message);
    return 1;
}

WriteReceipt(receiptPath, started, arm, Phase, AssemblyVariant, "COMPLETED", null);
Console.Out.WriteLine($"SC02 {Phase}/{arm} completed");
return 0;

static Dictionary<string, string> ParseArguments(string[] args)
{
    var parsed = new Dictionary<string, string>(StringComparer.Ordinal);
    for (var index = 0; index + 1 < args.Length; index += 2)
    {
        if (!args[index].StartsWith("--", StringComparison.Ordinal))
            throw new ArgumentException("SC02_ARGUMENT_INVALID:" + args[index]);
        parsed[args[index][2..]] = args[index + 1];
    }
    foreach (var required in new[] { "arm", "root" })
        if (!parsed.ContainsKey(required))
            throw new ArgumentException("SC02_ARGUMENT_MISSING:" + required);
    if (parsed.Count != 2) throw new ArgumentException("SC02_ARGUMENT_UNEXPECTED");
    return parsed;
}

static int Fail(string code, string detail)
{
    Console.Error.WriteLine(code + " " + detail);
    return 2;
}

static void WriteReceipt(string path, DateTimeOffset started, string arm, string phase,
    string assemblyVariant, string status, string? error)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    // The receipt is written with the Unix line ending fit for the repository.
    var text = JsonSerializer.Serialize(new
    {
        experiment = "SC02",
        phase,
        arm,
        assemblyVariant,
        started,
        finished = DateTimeOffset.UtcNow,
        status,
        error,
        processId = Environment.ProcessId
    }, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }).Replace("\r\n", "\n");
    var bytes = System.Text.Encoding.UTF8.GetBytes(text);
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    stream.Write(bytes, 0, bytes.Length);
}
