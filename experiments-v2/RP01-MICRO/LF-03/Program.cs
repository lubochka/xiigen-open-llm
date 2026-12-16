// The thin shell of experiment LF-03. The input lies in the Host-root, as the card requires:
// these are the unchanged bytes of the assigned set of one pair.
using ContinuousLearning;

internal static class Program
{
#if N62_ARM_A
    private const string CompiledArm = "A";
#elif N62_ARM_B
    private const string CompiledArm = "B";
#else
#error LF-03: arm constant is missing. Build with -p:Variant=A or -p:Variant=B.
#endif

    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LF-03";
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";
    // LF-03 has exactly one lesson and exactly one update per arm.
    private const int LessonCount = 1;

    public static int Main(string[] args)
    {
        string? output = null;
        try
        {
            if (args.Length != 3 || args[0] != "--arm" || (args[1] != "A" && args[1] != "B"))
                throw new ArgumentException("Usage: --arm A|B <new-absolute-arm-output-directory>");
            if (args[1] != CompiledArm)
                throw new ArgumentException($"Requested arm {args[1]} does not match compiled arm {CompiledArm}.");
            output = args[2];
            if (!Path.IsPathFullyQualified(output))
                throw new ArgumentException("The arm output directory must be an absolute path.");

            var studyRoot = Path.GetFullPath(Path.Combine(output, ".."));
            var request = new N62RunRequest(
                ExperimentId: "LF-03-01",
                Arm: CompiledArm,
                RepositoryRoot: RepositoryRoot,
                StudyRoot: studyRoot,
                ArmOutputDirectory: Path.GetFullPath(output),
                InputPath: Path.Combine(HostRoot, "train.jsonl"),
                InputSha256: File.ReadAllText(Path.Combine(HostRoot, "train.sha256")).Trim(),
                ExpectedPairCount: LessonCount,
                ConfigSha256: ConfigSha256,
                B0WeightsSha256: B0WeightsSha256,
                B0ManifestSha256: B0ManifestSha256,
                AuthoritySaltPath: Path.Combine(studyRoot, "authority-salt.bin"));

            N62ExperimentBridge.Run(request, CancellationToken.None);
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.ToString());
            try
            {
                if (output is not null && Directory.Exists(output))
                    File.WriteAllText(Path.Combine(output, "runner-failure.txt"), exception.ToString());
            }
            catch (Exception secondary) { Console.Error.WriteLine(secondary.Message); }
            return 2;
        }
    }
}
