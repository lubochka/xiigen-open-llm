// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
// With a length limit of ONE piece, the outcome of the whole-character admission is decided by the ACTUAL vocabulary: on
// a byte-level one a Russian letter is structurally unreachable and not "did not come up"; with merges it is reachable.
// What is proven is the formula of the flag and not a live run of the student: its weights are pinned by a 47 MB snapshot.
// Abbreviations: UTF-8 (Unicode Transformation Format, 8-bit) is the byte notation of Unicode characters; BPE (Byte Pair Encoding) is the merging of frequent byte pairs.

namespace LlmFromScratch.Tests.ExperimentFixes;

using ContinuousLearning;
using Tokenizer;

public sealed class SimulationFirstDecisionCarriesMultiByteReachabilityTests
{
    [Fact]
    public void ByteCodecVocabularyMakesWholeMultiByteCharacterUnreachable()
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
        // The main thing: on a byte-level vocabulary the flag is false, a Russian letter is impossible in principle.
        Assert.False(SimulationDpoReadOnlyStudent.WholeMultiByteCharacterFitsInOneToken(byteCodec));
        // The reverse side: where there is a merge, the flag is true, that is, the formula is not a constant.
        Assert.True(SimulationDpoReadOnlyStudent.WholeMultiByteCharacterFitsInOneToken(withCyrillicMerges));
    }
}
