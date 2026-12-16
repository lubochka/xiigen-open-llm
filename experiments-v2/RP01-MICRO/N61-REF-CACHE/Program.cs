// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// N61 / LC-REF-CACHE runner. This file only parses the two assigned command shapes, checks that the
// compiled variant matches the requested arm, calls the bridge and returns its exit code.
// No issuer, no model, no admission and no training logic lives here.

using ContinuousLearning;

internal static class Program
{
    private const string CommonRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N61-REF-CACHE/results/common";
    private const string ResultRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N61-REF-CACHE/results";

    public static async Task<int> Main(string[] args)
    {
        // Shape 1: the shared preparation of the learned start, run once from the A binary.
        if (args.Length == 2 && args[0] == "--prepare-learned")
        {
            var root = Path.GetFullPath(args[1]).Replace('\\', '/').TrimEnd('/');
            if (!string.Equals(root, CommonRoot, StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine($"N61_COMMON_ROOT_NOT_ASSIGNED: expected {CommonRoot}, got {root}");
                return 64;
            }

            return await N61RefCacheBridge.PrepareLearnedStartAsync(root, CancellationToken.None);
        }

        // Shape 1b: complete the preparation receipt from the already saved weights, without new training.
        if (args.Length == 2 && args[0] == "--complete-preparation-receipt")
        {
            var root = Path.GetFullPath(args[1]).Replace('\\', '/').TrimEnd('/');
            if (!string.Equals(root, CommonRoot, StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine($"N61_COMMON_ROOT_NOT_ASSIGNED: expected {CommonRoot}, got {root}");
                return 64;
            }

            return await N61RefCacheBridge.CompletePreparationReceiptAsync(root, CancellationToken.None);
        }

        // Shape 2: one measured arm. The requested side must match the side this binary was compiled with.
        if (args.Length == 3 && args[0] == "--arm" && args[1] is "A" or "B")
        {
            var arm = args[1];
            if (!string.Equals(arm, N61RefCacheBridge.CompiledVariant, StringComparison.Ordinal))
            {
                Console.Error.WriteLine(
                    $"N61_VARIANT_MISMATCH: binary was compiled as {N61RefCacheBridge.CompiledVariant}, arm {arm} requested");
                return 65;
            }

            var output = Path.GetFullPath(args[2]).Replace('\\', '/').TrimEnd('/');
            if (!string.Equals(output, $"{ResultRoot}/{arm}", StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine($"N61_ARM_OUTPUT_NOT_ASSIGNED: expected {ResultRoot}/{arm}, got {output}");
                return 64;
            }

            return await N61RefCacheBridge.RunAsync(arm, output, CancellationToken.None);
        }

        Console.Error.WriteLine("Usage: --prepare-learned <assigned-common-root> | --arm A|B <assigned-arm-directory>");
        return 64;
    }
}
