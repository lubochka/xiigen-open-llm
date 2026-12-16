// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// MC01 runner. This host is a consumer only: the learned start of family h512-dt-joint is read from
// its published bundle, and the producer entry of contract 33 is deliberately absent, because that
// contract names MS01 as the single producer of this family. Program only checks the fixed argument
// shapes and hands over to the bridge; no issuer, model or training logic lives here.

using ContinuousLearning;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        // Freeze the study inputs. Compiled A only, no model update and no generation.
        if (args.Length == 2 && args[0] == "--prepare")
            return await MC01ExperimentBridge.PrepareStudyAsync(args[1], CancellationToken.None);

        // One measured arm. The requested side must match the compiled variant.
        if (args.Length == 3 && args[0] == "--arm" && args[1] is "A" or "B")
            return await MC01ExperimentBridge.RunArmAsync(args[1], args[2], CancellationToken.None);

        // Read the two existing receipts only; no model call.
        if (args.Length == 2 && args[0] == "--summarize")
            return await MC01ExperimentBridge.SummarizeAsync(args[1], CancellationToken.None);

        Console.Error.WriteLine("Usage: --prepare <study-root> | --arm A|B <arm-root> | --summarize <study-root>");
        return 64;
    }
}
