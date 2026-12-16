// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace Qva01;

// The entry point of the experiment "the apostrophe in the parsing". It accepts exactly one assigned arm and its directory.
// It chooses nothing itself: a foreign directory, a foreign arm name and extra arguments are rejected.
internal static class Program
{
    // The only permitted directory of the attempt result; the directories of the arms are derived from it.
    private const string ResultRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/QVA01/results/a01";

    // Main parses the arguments, compares the arm with the assigned directory and launches this arm.
    private static int Main(string[] args)
    {
        // Exactly one form of the call is permitted: four arguments in the given order.
        if (args.Length != 4 || args[0] != "--arm" || args[2] != "--output")
        {
            Console.Error.WriteLine("USAGE --arm A|B --output <absolute arm path>");
            return 2;
        }

        var arm = args[1];
        var output = args[3];

        // The arm name is admitted only as the letters A or B; there is no other compiled arm here.
        if (arm != AArm.ArmName && arm != BArm.ArmName)
        {
            Console.Error.WriteLine($"UNKNOWN_ARM {arm}");
            return 2;
        }

        // The directory of the arm must be exactly the one assigned by the card and not any passed path.
        var expected = Path.GetFullPath($"{ResultRoot}/{arm}");
        var actual = Path.GetFullPath(output);
        if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine($"UNEXPECTED_OUTPUT expected={expected} actual={actual}");
            return 2;
        }

        // The requested arm is launched by the file into which it is compiled.
        var exitCode = arm == AArm.ArmName ? AArm.Run(actual) : BArm.Run(actual);
        Console.Out.WriteLine($"ARM_{arm}_EXIT {exitCode}");
        return exitCode;
    }
}
