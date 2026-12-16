// A thin shell of the training repetition of the panel of a saved state.
// All the work is in the bridge inside the copy of the continuous learning library.
// The arm and the factor are sewn into the assembly: the requested value cannot be replaced.
using ContinuousLearning;

internal static class Program
{
#if N62_ARM_A
    private const string CompiledArm = "A";
#elif N62_ARM_B
    private const string CompiledArm = "B";
#else
#error P12601: arm constant is missing. Build with -p:Variant=A or -p:Variant=B.
#endif

#if P126_FACTOR_R1
    private const string CompiledFactor = "R1";
#elif P126_FACTOR_R2
    private const string CompiledFactor = "R2";
#elif P126_FACTOR_OPT
    private const string CompiledFactor = "OPT";
#elif P126_FACTOR_LF
    private const string CompiledFactor = "LF";
#else
#error P12601: factor constant is missing. Each host csproj must define P126_FACTOR_<R1|R2|OPT|LF>.
#endif

    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string Node = RepositoryRoot + "/experiments-v2/RP01-MICRO/P12601";
    private const string Starts = RepositoryRoot + "/experiments-v2/RP01-MICRO/_shared-learned-starts";

    // The pinned trained start of the mirror lessons of subtraction: three factors of four.
    private const string DtStart = Starts + "/h512-dt-segmented/v1/S0.weights.bin";
    private const string DtStartSha256 = "a3cad45680c0953ffd03ca52a32d80f0afa5547015e493907af6811cf85cd9c5";
    private const string DtLessons = Node + "/data/train-dt.jsonl";
    private const string DtLessonsSha256 = "abb353b31fd5c973fe2e84efbb91e465bf9027a90e870903f36ca66718c78a41";

    // The pinned trained start of the lesson of the postfix increment: the fourth factor.
    private const string LfStart = Starts + "/h512-postfix-one/v1/S0.weights.bin";
    private const string LfStartSha256 = "9da6b8ae5562481815f342b440e5adbee3942fd36a1c71aa68c37a2d9ff49496";
    private const string LfLessons = Node + "/data/train-lf.jsonl";
    private const string LfLessonsSha256 = "5b265faaa2046a49449de0f5a44423a28df65bcf79b2c5fabc55e7d6796ba1f6";

    // Held-out rows of the same law that are not in the training of this experiment.
    private const string HeldOut = Node + "/data/heldout-f06.jsonl";
    private const string HeldOutSha256 = "df72b46052344c2c9faacf1ab0b31aaa94f409c833d987ca0ff7fa0b3b85f74e";

    public static int Main(string[] args)
    {
        string? output = null;
        try
        {
            // The mode of the untrained base point: zero training steps, a separate item of accounting.
            if (args.Length == 2 && args[0] == "--untrained-baseline")
            {
                Pnl0407L2Bridge.UntrainedBaseline(RepositoryRoot, LfLessons, LfLessonsSha256, 1,
                    HeldOut, HeldOutSha256, System.IO.Path.GetFullPath(args[1]), CancellationToken.None);
                return 0;
            }

            // The mode of a fresh loading in a separate process: zero trainings in the reader.
            if (args.Length == 4 && args[0] == "--verify-restore")
            {
                var dt = args[2] == "dt";
                Pnl0407L2Bridge.VerifyRestore(RepositoryRoot, System.IO.Path.GetFullPath(args[1]),
                    dt ? DtLessons : LfLessons, dt ? DtLessonsSha256 : LfLessonsSha256, dt ? 2 : 1,
                    System.IO.Path.GetFullPath(args[3]), CancellationToken.None);
                return 0;
            }

            // The main mode: one arm of one factor.
            if (args.Length != 5 || args[0] != "--factor" || args[2] != "--arm" ||
                (args[3] != "A" && args[3] != "B"))
                throw new ArgumentException(
                    "Usage: --factor R1|R2|OPT|LF --arm A|B <new-absolute-arm-output-directory>");
            if (args[1] != CompiledFactor)
                throw new ArgumentException($"Requested factor {args[1]} does not match compiled factor {CompiledFactor}.");
            if (args[3] != CompiledArm)
                throw new ArgumentException($"Requested arm {args[3]} does not match compiled arm {CompiledArm}.");
            output = System.IO.Path.GetFullPath(args[4]);

            // The fourth factor learns on its own lesson and has its own pinned start.
            var isLf = CompiledFactor == "LF";

            // The human meaning of the factor and the arm is recorded in the evidence together with the numbers.
            var factorMeaning = CompiledFactor switch
            {
                "R1" => "сравнение битов замороженной базы внутри проверки допустимости обучателя",
                "R2" => "вычисление обратного прохода мягкого максимума с нуля",
                "OPT" => "чтение номера шага оптимизатора без копирования накопленных оценок",
                _ => "владение копией начального градиента в хранилище тензора"
            };
            var armMeaning = args[3] == "A"
                ? "исходная ветвь фактора, как было до оптимизации"
                : "оптимизированная ветвь того же фактора";

            Pnl0407L2Bridge.Run(new Pnl0407L2Request(
                Factor: CompiledFactor,
                FactorMeaning: factorMeaning,
                Arm: CompiledArm,
                ArmMeaning: armMeaning,
                RepositoryRoot: RepositoryRoot,
                Host: Node,
                ArmOutputDirectory: output,
                LessonsPath: isLf ? LfLessons : DtLessons,
                LessonsSha256: isLf ? LfLessonsSha256 : DtLessonsSha256,
                ExpectedLessonRows: isLf ? 1 : 2,
                QualifiedStartPath: isLf ? LfStart : DtStart,
                QualifiedStartSha256: isLf ? LfStartSha256 : DtStartSha256,
                AssignedUpdates: isLf ? 1 : 2,
                SaltPath: Node + "/authority-salt.bin",
                HeldOutPath: isLf ? HeldOut : null,
                HeldOutSha256: isLf ? HeldOutSha256 : null), CancellationToken.None);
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
