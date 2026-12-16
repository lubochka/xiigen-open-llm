// The thin shell of experiment 73. It accepts exactly one path of a new result directory.
using ContinuousLearning;

internal static class Program
{
    public static int Main(string[] args)
    {
        string? output = null;
        try
        {
            if (args.Length != 1)
                throw new ArgumentException("Usage: CDG24Probe <new-absolute-result-directory>");
            output = Path.GetFullPath(args[0]);
            CollisionRepairShortSlowGapProbe.Run(output);
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.ToString());
            try
            {
                if (output is not null && Directory.Exists(output))
                    File.WriteAllText(Path.Combine(output, "probe-failure.txt"), exception.ToString());
            }
            catch (Exception secondary)
            {
                Console.Error.WriteLine(secondary.Message);
            }

            return 2;
        }
    }
}
