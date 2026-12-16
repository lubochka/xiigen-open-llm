// The thin shell of experiment 60. All the work is in the bridge inside the copy of ContinuousLearning.
using ContinuousLearning;

internal static class Program
{
#if N62_ARM_A
    private const string CompiledArm = "A";
#elif N62_ARM_B
    private const string CompiledArm = "B";
#else
#error FBQ01: arm constant is missing. Build with -p:Variant=A or -p:Variant=B.
#endif

    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string Host = RepositoryRoot + "/experiments-v2/RP01-MICRO/FBQ01";

    // The package of the common trained state assigned by the analysis.
    private const string QualifiedStart =
        RepositoryRoot + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-segmented/v1/S0.weights.bin";
    private const string QualifiedStartSha256 =
        "a3cad45680c0953ffd03ca52a32d80f0afa5547015e493907af6811cf85cd9c5";

    // The same two lessons as in experiment 04.
    private const string LessonsSha256 =
        "abb353b31fd5c973fe2e84efbb91e465bf9027a90e870903f36ca66718c78a41";

    public static int Main(string[] args)
    {
        string? output = null;
        try
        {
            if (args.Length != 3 || args[0] != "--arm" || (args[1] != "A" && args[1] != "B"))
                throw new ArgumentException("Usage: --arm A|B <new-absolute-arm-output-directory>");
            if (args[1] != CompiledArm)
                throw new ArgumentException($"Requested arm {args[1]} does not match compiled arm {CompiledArm}.");
            output = Path.GetFullPath(args[2]);

            Fbq01Bridge.Run(new Fbq01Request(
                Arm: CompiledArm,
                RepositoryRoot: RepositoryRoot,
                Host: Host,
                ArmOutputDirectory: output,
                LessonsPath: Host + "/train.jsonl",
                LessonsSha256: LessonsSha256,
                QualifiedStartPath: QualifiedStart,
                QualifiedStartSha256: QualifiedStartSha256,
                SaltPath: Host + "/authority-salt.bin"), CancellationToken.None);
            return 0;
        }
        catch (Exception exception)
        {
            // A refusal is kept with the original text and a non-zero exit code, it is not masked.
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
