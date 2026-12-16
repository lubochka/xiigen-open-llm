// The shell of the host of experiment one hundred and two. There is deliberately no substantive logic here:
// the training step and both reading modes are executed in a narrow assembly named
// ContinuousLearning, because only inside it is the issue of the permit
// to change the weights lawfully accessible. This shell only passes the output path and
// returns the exit code, so that the launching script can tell success from a refusal.

using ContinuousLearning;

var resultsRoot = args.Length > 0
    ? args[0]
    : "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201/results/attempt-0001";

try
{
    // The time limit from the passport: the run is no longer than 1200 seconds.
    using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(1200));
    return await P102Experiment.RunAsync(resultsRoot, cancellation.Token);
}
catch (Exception error)
{
    // We save an error as a text and a stage, we do not turn it into zero accuracy.
    Console.Error.WriteLine($"P102_FAILED {error.GetType().Name}: {error.Message}");
    Console.Error.WriteLine(error.StackTrace);
    return 5;
}
