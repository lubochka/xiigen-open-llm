// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
// The ordinary translation adapter takes the length limit from the host of the call, and it can be more than one piece.
// The former measure, "a whole character in one piece", would lie "unreachable" on such a budget and would give a false
// alarm: on a byte-level vocabulary a Russian letter is assembled from two pieces, a leading byte and a continuation byte.
// What is proven is the formula over the actual vocabulary and not a live run of the student: its weights are pinned by a 47 MB snapshot.
// Abbreviations: UTF-8 (Unicode Transformation Format, 8-bit) is the byte notation of Unicode characters; BPE (Byte Pair Encoding) is the merging of frequent byte pairs.

namespace LlmFromScratch.Tests.ExperimentFixes;

using ContinuousLearning;
using Tokenizer;

public sealed class SimulationMinimumPiecesForMultiByteCharacterTests
{
    [Fact]
    public void MinimumPiecesIsTwoOnByteCodecAndOneWithCyrillicMerges()
    {
        var byteCodec = new BpeTokenizer();
        byteCodec.Train("abc", 256); // A byte-level vocabulary: the number of a piece equals the number of a byte.
        var withCyrillicMerges = new BpeTokenizer(); // Below it will receive merges of Russian byte pairs.
        withCyrillicMerges.Train(
            "плюс минус плюс минус знак разности результата плюс минус " +
            "sign of difference result plus minus plus minus " +
            "плюс минус плюс минус знак знак знак разность разность",
            400);
        Assert.Equal(256, byteCodec.VocabSize); // The instrument is identified: the vocabulary is precisely a byte-level one and not a truncated one.
        // The main thing: on a byte-level vocabulary exactly TWO pieces are needed, so with a budget of one piece a Russian
        // letter is unreachable, while with a budget of two it is already reachable: the former measure would lie on a budget of two.
        Assert.Equal(2, SimulationDpoReadOnlyStudent.MinimumPiecesForWholeMultiByteCharacter(byteCodec));
        // The reverse side: with merges ONE piece is enough, that is, the computation is not a constant.
        Assert.Equal(1, SimulationDpoReadOnlyStudent.MinimumPiecesForWholeMultiByteCharacter(withCyrillicMerges));
    }
}
