// The thin entry point of the host OR01. It only parses the commands assigned by the card,
// compares the compiled variant and hands control over to the bridge in the copied
// assembly of continuous learning. There is no logic of the experiment here.

using ContinuousLearning;

var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; cancellation.Cancel(); };

if (args.Length == 0)
{
    Console.Error.WriteLine("OR01_USAGE: --prepare <study-root> | --arm A|B <arm-root> | --summarize <study-root> | " +
                            "--prepare-shared <shared-root> --owner-nonce <nonce>");
    return 2;
}

switch (args[0])
{
    case "--prepare-shared" when args.Length == 4 && args[2] == "--owner-nonce":
        return await OR01ExperimentBridge.PrepareSharedAsync(args[1], args[3], cancellation.Token);

    case "--prepare" when args.Length == 2:
        return await OR01ExperimentBridge.PrepareStudyAsync(args[1], cancellation.Token);

    case "--arm" when args.Length == 3 && (args[1] == "A" || args[1] == "B"):
        return await OR01ExperimentBridge.RunArmAsync(args[1], args[2], cancellation.Token);

    case "--summarize" when args.Length == 2:
        return await OR01ExperimentBridge.SummarizeAsync(args[1], cancellation.Token);

    default:
        Console.Error.WriteLine("OR01_ARGUMENTS_INVALID: " + string.Join(' ', args));
        return 2;
}
