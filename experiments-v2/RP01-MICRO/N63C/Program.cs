// The thin shell of experiment N63-CORRECTION-COLLISION. It accepts exactly one
// positional result path and contains neither training code nor code of the former
// tool: all the work is in the bridge inside the experimental ContinuousLearning.
using ContinuousLearning;

internal static class Program
{
    public static int Main(string[] args)
    {
        string? output = null;
        try
        {
            if (args.Length != 1)
                throw new ArgumentException("Usage: N63CRunner <new-absolute-result-directory>");
            output = Path.GetFullPath(args[0]);
            if (!Path.IsPathFullyQualified(output))
                throw new ArgumentException("The result directory must be an absolute path.");

            N63CollisionBridge.Run(output);
            return 0;
        }
        catch (Exception exception)
        {
            // A refusal is kept with the original text and a non-zero exit code, it is not masked.
            Console.Error.WriteLine(exception.ToString());
            try
            {
                if (output is not null && Directory.Exists(output))
                {
                    File.WriteAllText(
                        Path.Combine(output, "runner-failure.txt"), exception.ToString());
                }
            }
            catch (Exception secondary)
            {
                Console.Error.WriteLine(secondary.Message);
            }

            return 2;
        }
    }
}
