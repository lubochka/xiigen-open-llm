// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace DPO.Models;

// The common counter of closed copies of the tokenizer. It is the same in both arms of the experiment and
// is marked exactly in the branch where the copy is really created, so by
// itself it is not a factor and does not make either arm more expensive.
public static class TokenizerCaptureTelemetry
{
    private static long _captures;

    // The reset before the measured preparation.
    public static void Reset() => Interlocked.Exchange(ref _captures, 0);

    // One created closed copy of the tokenizer.
    public static void RecordCapture() => Interlocked.Increment(ref _captures);

    // How many copies were created since the last reset.
    public static long Captures => Interlocked.Read(ref _captures);
}
