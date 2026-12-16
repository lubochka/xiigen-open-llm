// The thin entry point of the host AGC1 (the card GRAD-ACCUM-COPY-01, number 37).
// Here there is only the parsing of the assigned commands and the handover of control to the bridge in the copied
// assembly of continuous learning. There is no logic of the experiment in this file.

using ContinuousLearning;

var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; cancellation.Cancel(); };

if (args.Length == 0)
{
    Console.Error.WriteLine("AGC_USAGE: run-arm --arm A|B --output <arm-dir> | " +
                            "--prepare-shared <shared-root> --owner-nonce <nonce>");
    return 2;
}

switch (args[0])
{
    // The producer of the common trained start: only arm A and only a separate entry.
    case "--prepare-shared" when args.Length == 4 && args[2] == "--owner-nonce":
        return await AgcExperimentBridge.PrepareSharedAsync(args[1], args[3], cancellation.Token);

    // The consumer: one real preference update of the assigned arm.
    case "run-arm" when args.Length == 5 && args[1] == "--arm" && args[3] == "--output" && (args[2] == "A" || args[2] == "B"):
        return await AgcExperimentBridge.RunArmAsync(args[2], args[4], cancellation.Token);

    default:
        Console.Error.WriteLine("AGC_ARGUMENTS_INVALID: " + string.Join(' ', args));
        return 2;
}
