// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// MS01 runner. This stage implements only the one-time producer entry of contract 33:
// --prepare-shared <absolute shared family root> --owner-nonce <nonce>.
// Program only checks the fixed identifiers, the assigned literal path and the compiled variant,
// then calls the bridge. No issuer, no model and no training logic lives here.

using ContinuousLearning;

internal static class Program
{
    private const string SharedRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-joint/v1";

    public static async Task<int> Main(string[] args)
    {
        // The producer runs the original A semantics only; a B binary must not produce the shared start.
        if (args.Length == 4 && args[0] == "--prepare-shared" && args[2] == "--owner-nonce")
        {
            var root = Path.GetFullPath(args[1]).Replace('\\', '/').TrimEnd('/');
            if (!string.Equals(root, SharedRoot, StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine($"MS01_SHARED_ROOT_NOT_ASSIGNED: expected {SharedRoot}, got {root}");
                return 64;
            }

            if (MS01ExperimentBridge.CompiledVariant != "A")
            {
                Console.Error.WriteLine(
                    $"MS01_PRODUCER_REQUIRES_VARIANT_A: this binary was compiled as {MS01ExperimentBridge.CompiledVariant}");
                return 65;
            }

            var nonce = args[3];
            if (string.IsNullOrWhiteSpace(nonce) || nonce.Length < 8)
            {
                Console.Error.WriteLine("MS01_OWNER_NONCE_REQUIRED");
                return 64;
            }

            return await MS01ExperimentBridge.PrepareLearnedStartAsync(root, nonce, CancellationToken.None);
        }

        // Consumer: freeze the study inputs. Compiled A only, no model forward, update or generation.
        if (args.Length == 2 && args[0] == "--prepare")
            return await MS01ExperimentBridge.PrepareStudyAsync(args[1], CancellationToken.None);

        // Consumer: one measured arm. The requested side must match the compiled variant.
        if (args.Length == 3 && args[0] == "--arm" && args[1] is "A" or "B")
            return await MS01ExperimentBridge.RunArmAsync(args[1], args[2], CancellationToken.None);

        // Consumer: read the two existing receipts only; no model call.
        if (args.Length == 2 && args[0] == "--summarize")
            return await MS01ExperimentBridge.SummarizeAsync(args[1], CancellationToken.None);

        Console.Error.WriteLine(
            "Usage: --prepare-shared <shared-family-root> --owner-nonce <nonce> | --prepare <study-root> | --arm A|B <arm-root> | --summarize <study-root>");
        return 64;
    }
}
