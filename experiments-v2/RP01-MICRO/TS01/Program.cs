// The thin entry point of the TS01 host. It only parses the commands assigned by the card,
// checks the compiled arm and passes control to the bridge in the copied assembly
// of continuous learning. There is no logic of the experiment here.

using ContinuousLearning;

var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; cancellation.Cancel(); };

if (args.Length == 0)
{
    Console.Error.WriteLine("TS01_USAGE: run-pair --peer <peer-dll> --fixture <train.jsonl> --attempt 0001 | " +
                            "run-arm --arm A|B --output <arm-dir> | " +
                            "--prepare-shared <shared-root> --owner-nonce <nonce>");
    return 2;
}

switch (args[0])
{
    case "--prepare-shared" when args.Length == 4 && args[2] == "--owner-nonce":
        return await TokenizerSnapshotExperimentBridge.PrepareSharedAsync(args[1], args[3], cancellation.Token);

    case "run-pair" when args.Length == 7 && args[1] == "--peer" && args[3] == "--fixture" && args[5] == "--attempt":
        return await TokenizerSnapshotExperimentBridge.RunPairAsync(args[2], args[4], args[6], cancellation.Token);

    case "run-arm" when args.Length == 5 && args[1] == "--arm" && args[3] == "--output" && (args[2] == "A" || args[2] == "B"):
        return await TokenizerSnapshotExperimentBridge.RunArmAsync(args[2], args[4], cancellation.Token);

    default:
        Console.Error.WriteLine("TS01_ARGUMENTS_INVALID: " + string.Join(' ', args));
        return 2;
}
