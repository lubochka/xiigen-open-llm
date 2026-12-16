// The thin shell of the diagnostic tool for experiment N63-CORRECTION-COLLISION.
// It accepts exactly one positional result path.
using ContinuousLearning;

internal static class Program
{
    public static int Main(string[] args)
    {
        string? output = null;
        try
        {
            if (args.Length != 1)
                throw new ArgumentException("Usage: N63CProbe <new-absolute-result-directory>");
            output = Path.GetFullPath(args[0]);
            N63CollisionProbe.Run(output);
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
