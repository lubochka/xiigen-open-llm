// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Tokenizer;

// FIX-BPE transfer, plan 12-bpe-no-match-copy.md, from BPE-NO-MATCH-COPY-01.
//
// While a vocabulary is learned, the pair chosen for a round occurs in only a
// small share of the text chunks. Every chunk was still given a fresh list and
// copied through it, including the great majority where nothing merged. The
// chunk is now returned untouched when its pair does not occur.
//
// What has to stay true: the vocabulary learned, the merges learned, and the
// tokens produced must be exactly what they were. Those are the assertions
// below; the saving itself is a by-product of not copying.
public sealed class BpeNoMatchCopyTests
{
    // Where the measurement is printed. The test output goes into the results file
    // of the run, so the measured numbers are kept as evidence and do not live
    // only on the screen.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    public BpeNoMatchCopyTests(Xunit.Abstractions.ITestOutputHelper output)
        => _output = output;

    private const string Corpus =
        "the quick brown fox jumps over the lazy dog the quick brown fox " +
        "a tokenizer learns merges from repeated pieces of ordinary text " +
        "the tokenizer learns the pieces the tokenizer repeats the pieces";

    // Repair R4 of the 27.10 transfer audit, BPE row (finding F5). Comparing two
    // runs of the NEW code cannot prove the old table survived: both could have
    // drifted together. The three values below were taken from the tokenizer as
    // it stood BEFORE this transfer — the file at commit 046e0ded876, the last
    // one before FIX-BPE — compiled and run on this very corpus outside the
    // project. They are a historical record, not an output of today's code.
    private static readonly (int Vocab, int TokenCount, string StateSha256)[] BeforeTheTransfer =
    [
        (260, 164, "a5e6c4f48f0b4f6b2dec33d2b07af4d574a96010f5aef3ff8dbd31a28bd53cd2"),
        (288, 88, "41448a7971f75b41df5e3e79b03d70864bb53a125f45116f520bf11e7b28601b"),
        (320, 46, "3278531fbd374e077f8c84aa4ee006d9dbf6303f7b79e2a79490d76302479296"),
    ];

    [Fact]
    public void TheTableIsExactlyTheOneTheOldTokenizerLearned()
    {
        // The whole point of the transfer was that a chunk without the pair is
        // left alone instead of being copied. If that had changed which merges
        // are learned, or in which order, these recorded fingerprints would not
        // come back.
        foreach (var (vocab, tokenCount, stateSha256) in BeforeTheTransfer)
        {
            var tokenizer = new BpeTokenizer();
            tokenizer.Train(Corpus, vocab);

            Assert.Equal(vocab, tokenizer.VocabSize);
            Assert.Equal(stateSha256, tokenizer.ComputeStateSha256());
            Assert.Equal(tokenCount, tokenizer.Encode(Corpus).Count);
        }
    }

    [Theory]
    [InlineData(260)]
    [InlineData(288)]
    [InlineData(320)]
    public void TheLearnedVocabularyAndMergesAreUnchanged(int vocabSize)
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(Corpus, vocabSize);

        // Training must still reach the requested size and still be able to
        // reproduce the text it learned from.
        Assert.Equal(vocabSize, tokenizer.VocabSize);
        Assert.Equal(Corpus, tokenizer.Decode(tokenizer.Encode(Corpus)));

        // And the learned merges must still be applied. Round-tripping alone
        // would survive a tokenizer that learned merges but stopped using
        // them, because plain bytes decode back perfectly well. Compared with
        // a vocabulary of exactly 256 — which learns nothing — a larger one
        // has to encode this corpus in strictly fewer tokens.
        var untrained = new BpeTokenizer();
        untrained.Train(Corpus, 256);
        var baseline = untrained.Encode(Corpus).Count;
        var tokens = tokenizer.Encode(Corpus).Count;
        Assert.True(tokens < baseline,
            $"ожидалось меньше токенов, чем без слияний: {tokens} против {baseline}");
    }

    [Fact]
    public void TwoTokenizersTrainedOnTheSameTextAgreeExactly()
    {
        // Training is deterministic, so the state must be identical down to
        // the saved bytes — that is what "the learned state is unchanged"
        // means in a way that cannot be argued with.
        var first = new BpeTokenizer();
        var second = new BpeTokenizer();
        first.Train(Corpus, 300);
        second.Train(Corpus, 300);

        Assert.Equal(first.ComputeStateSha256(), second.ComputeStateSha256());
        Assert.Equal(Encode(first, Corpus), Encode(second, Corpus));
    }

    [Fact]
    public void ASavedAndReloadedTokenizerStillProducesTheSameTokens()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(Corpus, 300);
        var before = Encode(tokenizer, Corpus);
        var hash = tokenizer.ComputeStateSha256();

        var path = Path.Combine(Path.GetTempPath(), "bpe-no-match-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            tokenizer.Save(path);
            var reloaded = BpeTokenizer.Load(path);
            Assert.Equal(hash, reloaded.ComputeStateSha256());
            Assert.Equal(before, Encode(reloaded, Corpus));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void TextWithNoRepeatedPairsIsEncodedByteForByte()
    {
        // The extreme case of the change: nothing ever merges, so every chunk
        // takes the no-copy path on every round. The answer must still be the
        // plain bytes.
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("abcdefg", 260);

        const string Plain = "xyz";
        var encoded = tokenizer.Encode(Plain);
        Assert.Equal(new List<int> { (int)'x', (int)'y', (int)'z' }, encoded);
        Assert.Equal(Plain, tokenizer.Decode(encoded));
    }

    [Fact]
    public void EncodingIsStableWhenTheSameTextIsEncodedTwice()
    {
        // If a chunk were returned and then written into by someone else, the
        // second pass over the same text would differ. It must not.
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(Corpus, 300);

        var once = Encode(tokenizer, Corpus);
        var twice = Encode(tokenizer, Corpus);
        Assert.Equal(once, twice);

        // And a longer text that contains the corpus still decodes back.
        var mixed = Corpus + " and some unseen trailing words";
        Assert.Equal(mixed, tokenizer.Decode(tokenizer.Encode(mixed)));
    }

    [Fact]
    public void MergesStillApplyWhereThePairDoesOccur()
    {
        // The other half: where the pair is present it must still be merged,
        // otherwise "no copy" would have turned into "no merge". A repeated
        // two-letter piece has to end up as one token, not two.
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(string.Concat(Enumerable.Repeat("ab ", 40)), 258);

        var encoded = tokenizer.Encode("ab");
        Assert.Single(encoded);
        Assert.True(encoded[0] >= 256, $"ожидался выученный токен, получено {encoded[0]}");
        Assert.Equal("ab", tokenizer.Decode(encoded));
    }

    // ── Measuring memory use over one training ────────────────────────────────
    //
    // Why this test exists. The checks above prove that the learned table did not change
    // because of the edit "a chunk without a pair is not copied". They do not answer
    // the resource question: how much memory this edit saves OVER ONE TRAINING now,
    // when identical chunks of text are merged by one representative and not by
    // every repetition. This test does not assert the saving: it measures
    // the use and prints it.
    //
    // How the answer is obtained. One and the same test is run twice: on the ordinary
    // product code and on code where returning the same list when there is no
    // pair is temporarily replaced with a copy of the same elements. The answer is the difference of the two
    // printed numbers. The assertions at the end guard not the saving but
    // the equality of the work of both arms: with different merges, vocabulary or reading
    // the use must not be compared.
    //
    // The data source. The code documentation profile from the saved input
    // of the word splitting experiment. The corpus is compared by its fingerprint before training, so
    // a substitution of the data will not pass unnoticed.
    //
    // The declared call budget: one substantive training, four readings
    // of the exam strings and one repeat of the first reading as a probe of the cost
    // of the first just-in-time compilation of the code.

    // Five training strings of the saved input, the code documentation profile.
    private static readonly string[] SavedCodeProfileTrainStrings =
    [
        "int Add(int a, int b) => a + b; // return the sum",
        "int Subtract(int a, int b) => a - b; // return the difference",
        "int Multiply(int a, int b) => a * b; // return the product",
        "string Echo(string value) => value; // return the same text",
        "// identifiers: alpha beta gamma delta aaaa aaaaa aaaaaa",
    ];

    // Four exam strings: they are only read and do not go into training.
    // The non-ASCII characters of the last string are written as codes, so that the result does not
    // depend on the encoding of this file: U+03A9 is the Greek omega, U+0451 is "ё" (the Cyrillic letter yo).
    private static readonly string[] SavedCodeProfileExamStrings =
    [
        "int Add(int left, int right) => left + right; // return the sum",
        "int Subtract(int left, int right) => left - right; // return the difference",
        "aaaa aaaaa aaaaaa",
        "// value: Ω + ё",
    ];

    // How many times the set of training strings is repeated when the corpus is assembled.
    private const int SavedCodeProfileCorpusRepeatCount = 8;

    // The vocabulary size that the training requests.
    private const int SavedCodeProfileTargetVocabulary = 320;

    // How many merges the training must learn on this corpus.
    private const int SavedCodeProfileLearnedMergeCount = 64;

    // The corpus length in bytes of the UTF-8 encoding, by the saved input.
    private const int SavedCodeProfileTrainUtf8Bytes = 2303;

    // The corpus fingerprint by the saved input: a self-check of the data contents.
    private const string SavedCodeProfileTrainSha256 =
        "4525d08f34536fa86c97f0123ad1140585838496afba4f4a483bede8a863bccb";

    [Fact]
    public void TrainingTheSavedCodeProfileReportsHowManyBytesItAllocates()
    {
        // The corpus is assembled outside the measurement window: its assembly is not part of
        // the training and must not get into the memory use of the training.
        var corpus = string.Join(
            "\n",
            Enumerable
                .Repeat(SavedCodeProfileTrainStrings, SavedCodeProfileCorpusRepeatCount)
                .SelectMany(trainStrings => trainStrings));

        // The corpus bytes in the UTF-8 encoding: what the fingerprint is computed from.
        var corpusBytes = Encoding.UTF8.GetBytes(corpus);

        // The length must match the recorded one: otherwise another text was assembled.
        Assert.Equal(SavedCodeProfileTrainUtf8Bytes, corpusBytes.Length);

        // The fingerprint must match the recorded one: this is exactly the proof
        // that the training goes on the corpus of the saved experiment and not on a similar one.
        var corpusSha256 = Convert.ToHexString(SHA256.HashData(corpusBytes)).ToLowerInvariant();
        Assert.Equal(SavedCodeProfileTrainSha256, corpusSha256);

        // A new vocabulary: nothing has been learned yet.
        var tokenizer = new BpeTokenizer();

        // The vocabulary size before training is recorded for the report as an observation.
        var vocabularyBeforeTraining = tokenizer.VocabSize;

        // The instruments are created in advance so that their own memory allocations do not
        // get inside the measured memory use of the training.
        var stopwatch = new Stopwatch();

        // The process is needed for the processor time readings.
        var hostProcess = Process.GetCurrentProcess();

        // The processor time before training is taken outside the allocation window.
        var processorTimeBefore = hostProcess.TotalProcessorTime;

        // ── the measurement window is open: only the training is inside ──────────────────
        stopwatch.Start();
        var allocatedBeforeTraining = GC.GetAllocatedBytesForCurrentThread();
        var outcome = tokenizer.Train(corpus, SavedCodeProfileTargetVocabulary);
        var allocatedAfterTraining = GC.GetAllocatedBytesForCurrentThread();
        stopwatch.Stop();
        // ── the measurement window is closed ──────────────────────────────────────────

        // The processor time after training.
        var processorTimeAfter = hostProcess.TotalProcessorTime;

        // The main measured number: how many bytes were allocated over the training.
        var allocatedDuringTraining = allocatedAfterTraining - allocatedBeforeTraining;

        // A probe of the cost of the first just-in-time compilation, part one: this is the first
        // reading of an exam string on this thread, so here the encoding and decoding
        // paths are compiled for the first time.
        var probeBeforeFirstReadout = GC.GetAllocatedBytesForCurrentThread();
        var firstExamTokens = tokenizer.Encode(SavedCodeProfileExamStrings[0]);
        var firstExamReadout = tokenizer.Decode(firstExamTokens);
        var probeAfterFirstReadout = GC.GetAllocatedBytesForCurrentThread();

        // Part two: the same light path on the same string, but the paths are already
        // compiled. If the counter sees the costs of the first compilation, the first
        // number will be noticeably greater than the second; if it does not, the numbers will match.
        var probeBeforeRepeatReadout = GC.GetAllocatedBytesForCurrentThread();
        var repeatExamTokens = tokenizer.Encode(SavedCodeProfileExamStrings[0]);
        var repeatExamReadout = tokenizer.Decode(repeatExamTokens);
        var probeAfterRepeatReadout = GC.GetAllocatedBytesForCurrentThread();

        // The allocations of the first and the repeated reading of one and the same text.
        var firstReadoutAllocatedBytes = probeAfterFirstReadout - probeBeforeFirstReadout;
        var repeatReadoutAllocatedBytes = probeAfterRepeatReadout - probeBeforeRepeatReadout;

        // The tokens and the text read back for all four strings. The first string
        // has already been read by the probe above and is not encoded again.
        var examTokens = new List<int>[SavedCodeProfileExamStrings.Length];
        var examReadouts = new string[SavedCodeProfileExamStrings.Length];
        examTokens[0] = firstExamTokens;
        examReadouts[0] = firstExamReadout;

        // The other three strings are read once each.
        for (int index = 1; index < SavedCodeProfileExamStrings.Length; index++)
        {
            examTokens[index] = tokenizer.Encode(SavedCodeProfileExamStrings[index]);
            examReadouts[index] = tokenizer.Decode(examTokens[index]);
        }

        // How many strings came back exactly as they were.
        var exactlyRestoredExamStrings = 0;
        for (int index = 0; index < SavedCodeProfileExamStrings.Length; index++)
        {
            if (examReadouts[index] == SavedCodeProfileExamStrings[index])
                exactlyRestoredExamStrings++;
        }

        // The fingerprint of the trained state: by it the equality of the arms is compared as a whole
        // and not only by the number of merges and the vocabulary size.
        var trainedStateSha256 = tokenizer.ComputeStateSha256();

        // ── printing the measurement: these lines are exactly the saved result ────────
        _output.WriteLine("Профиль данных: документация по коду из сохранённого входа опыта разбивки слов.");
        _output.WriteLine($"Корпус: {corpusBytes.Length} байт в кодировке UTF-8, отпечаток {corpusSha256}.");
        _output.WriteLine($"Повторов учебного набора: {SavedCodeProfileCorpusRepeatCount}; запрошенный словарь: {SavedCodeProfileTargetVocabulary}.");
        _output.WriteLine($"Граница измерения, счётчик выделений до обучения: {allocatedBeforeTraining}");
        _output.WriteLine($"Граница измерения, счётчик выделений после обучения: {allocatedAfterTraining}");
        _output.WriteLine($"ВЫДЕЛЕНО БАЙТ ЗА ОБУЧЕНИЕ: {allocatedDuringTraining}");
        _output.WriteLine($"Время обучения по часам: {stopwatch.Elapsed.TotalMilliseconds:F4} мс.");
        _output.WriteLine($"Процессорное время процесса за обучение: {(processorTimeAfter - processorTimeBefore).TotalMilliseconds:F4} мс.");
        _output.WriteLine($"Словарь нового токенизатора до обучения: {vocabularyBeforeTraining}; после обучения: {tokenizer.VocabSize}.");
        _output.WriteLine($"Запрошено {outcome.RequestedVocabSize}, достигнуто {outcome.AchievedVocabSize}, выучено слияний {outcome.LearnedMergeCount}, причина выхода {outcome.ExitReason}.");
        _output.WriteLine($"Точно прочитано экзаменационных строк: {exactlyRestoredExamStrings} из {SavedCodeProfileExamStrings.Length}.");
        _output.WriteLine($"Отпечаток обученного состояния: {trainedStateSha256}");
        _output.WriteLine($"Проба первой компиляции на ходу: первое чтение {firstReadoutAllocatedBytes} байт, повтор того же чтения {repeatReadoutAllocatedBytes} байт.");
        _output.WriteLine($"Токены экзаменационных строк: {JsonSerializer.Serialize(examTokens)}");

        // The guard of a zero counter: zero means that the measurement
        // is invalid and not that the saving is infinite.
        Assert.True(
            allocatedDuringTraining > 0,
            $"счётчик выделений показал {allocatedDuringTraining} байт за обучение: измерение недействительно");

        // Next comes the guard of the equality of the work of both arms. The use may be compared
        // only if both arms learned one and the same thing.
        Assert.Equal(SavedCodeProfileTargetVocabulary, outcome.RequestedVocabSize);
        Assert.Equal(SavedCodeProfileTargetVocabulary, outcome.AchievedVocabSize);
        Assert.Equal(SavedCodeProfileTargetVocabulary, tokenizer.VocabSize);
        Assert.Equal(SavedCodeProfileLearnedMergeCount, outcome.LearnedMergeCount);
        Assert.Equal(SavedCodeProfileExamStrings.Length, exactlyRestoredExamStrings);

        // A repeated reading of the same string must give the same text: otherwise
        // the probe of the first compilation would compare different pieces of work.
        Assert.Equal(firstExamReadout, repeatExamReadout);
    }

    private static string Encode(BpeTokenizer tokenizer, string text)
        => JsonSerializer.Serialize(tokenizer.Encode(text));
}
