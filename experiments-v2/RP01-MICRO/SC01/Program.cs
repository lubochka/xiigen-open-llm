// The entry point of one arm of one phase of experiment SC01.
//
// The program decides nothing itself: it checks three arguments, compares the arm compiled into the
// build with the argument, substitutes the paths pinned by the card and calls
// the bridge. A second trained object is not created here, the paths are not changed by arguments.
using System.Text.Json;
using ContinuousLearning;

const string Host = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01";
const string ExpectedRoot = Host + "/results/attempt-0001";
const string SourcePin = "dd150aa5216e42b8a8bba14955337398ec5f8397";
const string DonorPath =
    "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/results/trained-weights.bin";
const string DonorSha256 = "ba8ec8c20250bc431da4bf9993ff22c508422cd7224b5c57cec33ce7b98c6e0e";
const string BoundarySha256 = "692be1ce627f76b459910738a9bdd98d6ffc55ecf0e9ac0f5046350cd26e60cb";
const string ControlSha256 = "649df762a811b645b3fb67f35d705031f848ff205d6dec8f5e0f471714dfe048";

// The arm is compiled into the build itself: the argument must match what it was built with.
#if SC01_ARM_A
const string AssemblyVariant = "A";
#elif SC01_ARM_B
const string AssemblyVariant = "B";
#else
#error SC01: Variant A or B must be defined at build time.
#endif

var arguments = ParseArguments(args);
var phase = arguments["phase"];
var arm = arguments["arm"];
var root = arguments["root"].Replace('\\', '/').TrimEnd('/');

if (phase is not ("prepare" or "calibrate" or "compare"))
    return Fail("SC01_PHASE_INVALID", $"phase={phase}");
if (arm is not ("A" or "B"))
    return Fail("SC01_ARM_INVALID", $"arm={arm}");
if (!string.Equals(arm, AssemblyVariant, StringComparison.Ordinal))
    return Fail("SC01_ARM_ASSEMBLY_MISMATCH", $"assembly={AssemblyVariant} argument={arm}");
if (!string.Equals(root, ExpectedRoot, StringComparison.Ordinal))
    return Fail("SC01_ROOT_NOT_FIXED", $"root={root}");

// The set is chosen by the phase and not by an argument: length 64 for the preparation and the calibration,
// length 65 for the comparison.
var fixtureName = phase == "compare" ? "fixture-boundary.jsonl" : "fixture-control.jsonl";
var fixturePath = Host + "/" + fixtureName;
var fixtureSha256 = phase == "compare" ? BoundarySha256 : ControlSha256;

var request = new Sc01Request(
    phase, arm, root, Host, SourcePin,
    fixturePath, fixtureSha256,
    DonorPath, DonorSha256,
    Host + "/authority-salt.bin");

var receiptPath = Path.Combine(root, phase, arm, "entry-receipt.json");
var started = DateTimeOffset.UtcNow;
try
{
    Sc01ExperimentBridge.Run(request, CancellationToken.None);
}
catch (Exception exception)
{
    WriteReceipt(receiptPath, started, arm, phase, AssemblyVariant, "FAILED",
        exception.GetType().Name + ":" + exception.Message);
    Console.Error.WriteLine("SC01_FAILED " + exception.GetType().Name + ": " + exception.Message);
    return 1;
}

WriteReceipt(receiptPath, started, arm, phase, AssemblyVariant, "COMPLETED", null);
Console.Out.WriteLine($"SC01 {phase}/{arm} completed");
return 0;

static Dictionary<string, string> ParseArguments(string[] args)
{
    var parsed = new Dictionary<string, string>(StringComparer.Ordinal);
    for (var index = 0; index + 1 < args.Length; index += 2)
    {
        if (!args[index].StartsWith("--", StringComparison.Ordinal))
            throw new ArgumentException("SC01_ARGUMENT_INVALID:" + args[index]);
        parsed[args[index][2..]] = args[index + 1];
    }
    foreach (var required in new[] { "phase", "arm", "root" })
        if (!parsed.ContainsKey(required))
            throw new ArgumentException("SC01_ARGUMENT_MISSING:" + required);
    if (parsed.Count != 3) throw new ArgumentException("SC01_ARGUMENT_UNEXPECTED");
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
    var text = System.Text.Json.JsonSerializer.Serialize(new
    {
        experiment = "SC01",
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
