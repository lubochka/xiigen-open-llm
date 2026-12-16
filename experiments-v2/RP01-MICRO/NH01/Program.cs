// The thin entry point of the host of experiment N-HEAD-01. It only parses the command assigned by the
// card, compares the compiled arm and hands control over to the bridge in the copied
// assembly of continuous learning. There is no logic of the experiment here.

using ContinuousLearning;

var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; cancellation.Cancel(); };

if (args.Length != 3 || args[0] != "--arm" || (args[1] != "A" && args[1] != "B"))
{
    Console.Error.WriteLine("NH_USAGE: --arm A|B <absolute-arm-output>");
    return 2;
}

return await NHeadExperimentBridge.RunArmAsync(args[1], args[2], cancellation.Token);
