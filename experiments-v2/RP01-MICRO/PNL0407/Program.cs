// A thin shell of the diagnostic panel over experiments 04, 05, 06 and 07.
// All the work is in the panel inside the experimental copy of ContinuousLearning.
// There is no training here: the panel only reads saved states.
using ContinuousLearning;

internal static class Program
{
    public static int Main(string[] args)
    {
        string? output = null;
        try
        {
            if (args.Length != 1)
                throw new ArgumentException("Usage: PanelRunner <new-absolute-result-directory>");
            output = Path.GetFullPath(args[0]);
            if (!Path.IsPathFullyQualified(output))
                throw new ArgumentException("The result directory must be an absolute path.");

            SavedStatePanel.Run(output, CancellationToken.None);
            return 0;
        }
        catch (Exception exception)
        {
            // A refusal is kept with the original text and a non-zero exit code, it is not masked.
            Console.Error.WriteLine(exception.ToString());
            try
            {
                if (output is not null && Directory.Exists(output))
                    File.WriteAllText(Path.Combine(output, "panel-failure.txt"), exception.ToString());
            }
            catch (Exception secondary) { Console.Error.WriteLine(secondary.Message); }
            return 2;
        }
    }
}
