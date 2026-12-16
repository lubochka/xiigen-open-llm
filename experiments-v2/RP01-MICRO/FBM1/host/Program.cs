// The thin entry point of the host FBM1 (the card FROZEN-BROADCAST-MAP-01, number 38).
// Here there is only the parsing of the assigned command and the handover of control to the bridge in the copied
// assembly of continuous learning. There is no logic of the experiment in this file; this host does not perform
// the preparation of the common trained start at all.

using ContinuousLearning;

var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; cancellation.Cancel(); };

if (args.Length == 0)
{
    Console.Error.WriteLine("FBM_USAGE: run-arm --arm A|B --output <arm-dir>");
    return 2;
}

switch (args[0])
{
    // The consumer: one real preference update of the assigned arm.
    case "run-arm" when args.Length == 5 && args[1] == "--arm" && args[3] == "--output" && (args[2] == "A" || args[2] == "B"):
        return await N62ExperimentBridge.RunArmAsync(args[2], args[4], cancellation.Token);

    default:
        Console.Error.WriteLine("FBM_ARGUMENTS_INVALID: " + string.Join(' ', args));
        return 2;
}
