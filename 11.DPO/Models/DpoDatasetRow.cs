// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace DPO.Models;

// A dataset row stores a minimal pair alongside nullable admission: the old loader
// remains compatible, and the new descriptor does not by itself declare a pair trainable.
public sealed record DpoDatasetRow
{
    internal DpoDatasetRow(
        DpoPair pair,
        DpoTrainerPairAdmission? admission)
    {
        ArgumentNullException.ThrowIfNull(pair);

        Pair = pair;
        Admission = admission;
    }

    // Pair retains the same three-string contract for indexer/Shuffle/trainer
    // compatibility; provenance remains separate and is not embedded in DpoPair.
    public DpoPair Pair { get; }

    // Null means legacy JSONL or evaluation-only material without pair admission.
    public DpoTrainerPairAdmission? Admission { get; }
}
