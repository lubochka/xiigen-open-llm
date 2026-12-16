// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace SemanticCompiler.Prediction;

// Owner of polarity sequences: one named holder of three things: the shared vocabulary,
// the legitimate within-file transitions and the trained direct count memory of pairs of adjacent words
// (a bigram is a pair of adjacent words).
//
// WHAT THIS SOLVES IN HUMAN TERMS. Before training, the product compresses C# method names into words and
// throws out stop words. In the shared stop-word set, together with "a", "the" and "is", there are two
// negations, "not" and "no". Because of this the name IsNotEmpty turns into the single word "empty", that is,
// it becomes indistinguishable from the name IsEmpty. A separate training entry sensitive to polarity
// (AstTokenizer.TokenizeForPolaritySensitiveTraining) already preserves the negation, but nobody
// called it: the product had no trained responder that would read these words. This owner is exactly
// such a responder, and its public entry is two new methods of the compiler facade.
//
// WHY A DIRECT COUNT MODEL HERE AND NOT THE GENERAL PREDICTOR. The neighbouring NgramPredictor.Train
// also trains a memory of pairs of adjacent words, but it leaves the context length choice at one word while
// the average number of observations per transition is less than three; then its PredictNext reads single-word
// statistics, and the transition "not → empty" takes no part in the answer. On the assigned set of four
// files there are 11 word identifiers and 10 distinct adjacent pairs, so the average is (11 − 1) / 10 = 1.
// This is a conclusion from the code and the saved array of the experiment, not a new run. Therefore the owner calls
// the direct model BigramModelV2, while the common threshold of three is not lowered and the file set is not enlarged.
//
// WHAT IS NOT CLAIMED HERE. This is the wiring of an optional compiler entry, not an integration
// of the whole application. The former entries (PredictNextKinds, GrammarMaskFilter, NormalizeSource, Compile)
// solve a different task on kind identifiers of the source parse tree (AST, abstract syntax
// tree) and stay byte-for-byte the same. Not a single word of the shared stop-word set is touched.
//
// WHERE THE PREPARATION AND DECODING COME FROM. From the already executed experiment one hundred twenty, methods
// RunArm and Ask (experiments-v2/RP01-MICRO/P12001/Program.cs, lines 489–616), without a new algorithm: the vocabulary
// is built by the product encoder from all words plus a service boundary word between files;
// legitimate transitions are counted only within a file; training is one common pass over the concatenated
// sequence.
//
// HOW ACCEPTING AN ANSWER DIFFERS FROM THE EXPERIMENT. In the experiment "grounded" meant only that the cue
// had at least one observed within-file transition; it said nothing about the emitted word
// itself. Under the actual-answer contract of 17 November, only that answer is considered learned whose
// ACTUAL pair "cue → emitted word" was observed within a file; the service file boundary
// is never supported and is named as a separate reason. The single stored
// expected word is chosen by the same ORDER by which the count memory itself chooses: the highest
// frequency, and on a tie, the smaller identifier of the same vocabulary.
//
// ONE ORDER BUT DIFFERENT FREQUENCY SETS, SO THE RESULTS MAY DIVERGE. The ordering rule of
// the memory and of the expected word is the same, but they count over different sets: the memory is trained on
// the CONCATENATION of all files, and its counters include transitions into the service file boundary, while the
// expected word is counted over the WITHIN-FILE table, where there are no transitions across the boundary by construction.
// So these two choices are not obliged to coincide, and their coincidence must not be expected. It is on this very divergence
// that the second acceptance table rests: the memory emits the service boundary as the most frequent transition of the cue
// "not" over its own set, while the expected word over the within-file set remains "empty".

// Receipt of one training pass: it shows that there was exactly one pass and on what data.
public sealed record PolaritySequenceTrainingReport(
    int FileCount,                        // How many source files were given to this training pass.
    int WordBearingFileCount,             // How many of them yielded at least one word after preparation.
    int VocabularySize,                   // Size of the shared vocabulary including the service file boundary.
    int TrainingSequenceLength,           // Length of the concatenated sequence of word identifiers.
    int CountUpdates,                     // How many pairs of adjacent identifiers the count memory saw.
    int LawfulFileLocalTransitionCount,   // How many legitimate transitions were observed WITHIN files.
    int UniqueBigramCount,                // How many distinct pairs of adjacent words went into the count table.
    int TrainingPassCount);               // How many training passes this owner has performed in total.

// One answer of the ordinary reader. The emitted word, the expected transition and the groundedness are recorded
// SEPARATELY: under the acceptance clarification of 17 November, "grounded = yes" alone does not prove the transfer.
public sealed record PolarityContinuationAnswer(
    string PreviousWord,                            // The cue word exactly as the caller supplied it.
    string NormalizedPreviousWord,                  // The same word after query preparation, in the form of a training word.
    string RawModelAnswer,                          // The word that the count memory actually emitted.
    string ExpectedFileLocalContinuation,           // The most frequent within-file transition of the cue; a tie is broken by the smaller vocabulary identifier.
    bool MatchesExpectedFileLocalContinuation,      // Whether the emitted word matched exactly this frequency-based expected word.
    bool IsLearnedAnswer,                           // Whether the ACTUAL pair "cue → emitted word" is supported by a legitimate within-file transition; the service boundary never is.
    bool RawAnswerIsFileBoundaryMarker,             // Whether the service file boundary was emitted instead of a word.
    string AnswerKind,                              // A learned answer or a default fallback.
    string Human);                                  // A human-readable explanation of this row for the report.

public sealed class PolaritySequenceOwner
{
    // The service boundary word between files. Such a word cannot occur in C# source: it
    // starts with a control character. The value is taken from the experiment unchanged.
    public const string FileBoundaryWord = "\u0002FILE_BOUNDARY";

    // Name of a learned answer: the ACTUAL pair "cue → emitted word" was observed.
    public const string LearnedAnswerKind = "LEARNED_ANSWER";

    // Name of a default fallback: the emitted pair was not observed within a file (the service
    // file boundary belongs here too), and this does not count as an answer.
    public const string DefaultSubstitutionKind = "DEFAULT_SUBSTITUTION";

    // Refusal code when there has been no training pass at all yet.
    public const string NotTrainedErrorCode = "POLARITY_MEMORY_NOT_TRAINED";

    // Refusal code when the word is not in this owner's shared vocabulary.
    public const string UnknownWordErrorCode = "POLARITY_WORD_NOT_IN_VOCABULARY";

    // Refusal code when query preparation itself discarded the supplied word.
    public const string QueryWordDroppedErrorCode = "POLARITY_QUERY_WORD_DROPPED";

    // Refusal code when there is nothing to train on: no sources were given or no words came out of them.
    public const string EmptyTrainingMaterialErrorCode = "POLARITY_TRAINING_MATERIAL_EMPTY";

    // Direct count memory of pairs of adjacent words. One instance per owner: the reader must
    // read exactly the memory that the training entry trained.
    private readonly BigramModelV2 _transitions = new();

    // Shared vocabulary "word → identifier". Built by the product encoder during training.
    private Dictionary<string, int>? _vocabulary;

    // Reverse table "identifier → word" for decoding the memory's answer.
    private string[]? _wordByIdentifier;

    // Legitimate transitions: only pairs of adjacent words WITHIN one file. The key is an ordered
    // pair of values, not a concatenation through a separator: concatenation has already produced the defect of
    // a false match between different composite keys (the lesson of the pair provenance record E43).
    private Dictionary<(string Previous, string Next), int>? _lawfulFileLocalTransitions;

    // How many training passes this owner has performed. Needed so that the budget "exactly one
    // counting pass" is visible to the caller and not only in the executor's report.
    private int _trainingPassCount;

    // Train the owner on separate C# sources. There is ONE common pass: the prepared words of all
    // files are concatenated with a service boundary between them, and the count memory sees this concatenation
    // once. Repeated training on each file would reset the earlier counters, because training
    // the count table creates it anew, and only the last file would remain learned.
    public OperationResult<PolaritySequenceTrainingReport> TrainFromSources(
        IReadOnlyList<string> csharpSources)
    {
        // An empty assignment is not training: it is an explicit refusal, not a silent zero.
        if (csharpSources is null || csharpSources.Count == 0)
            return OperationResult<PolaritySequenceTrainingReport>.Fail(
                "Исходников для обучения последовательностей полярности не подано.",
                EmptyTrainingMaterialErrorCode);

        // The words of each file are prepared by the already written training entry sensitive to polarity:
        // it does not treat the negations "not" and "no" as stop words, and it must not be reworked.
        var perFileWords = new List<IReadOnlyList<string>>(csharpSources.Count);
        foreach (var source in csharpSources)
            perFileWords.Add(AstTokenizer.TokenizeForPolaritySensitiveTraining(source));

        // Files that yielded no words do not enter the concatenation and create no extra boundaries.
        var wordBearingFiles = perFileWords.Where(words => words.Count > 0).ToList();

        // Nothing to train on: a refusal for a named reason, not an empty count table.
        if (wordBearingFiles.Count == 0)
            return OperationResult<PolaritySequenceTrainingReport>.Fail(
                "После подготовки слов ни один исходник не дал ни одного слова.",
                EmptyTrainingMaterialErrorCode);

        // Concatenation for the vocabulary and training: the words of a file, then the service boundary, then the next
        // file. Because of the boundary, pairs "last word of a file → first word of the next one" do not arise.
        var flatWords = new List<string>();
        for (var fileIndex = 0; fileIndex < wordBearingFiles.Count; fileIndex++)
        {
            // The words of this file go into the concatenation in their own order.
            flatWords.AddRange(wordBearingFiles[fileIndex]);

            // The boundary is placed only BETWEEN files: there is none after the last file.
            if (fileIndex + 1 < wordBearingFiles.Count)
                flatWords.Add(FileBoundaryWord);
        }

        // The vocabulary is built by the product encoder from all words of the concatenation. The owner does not invent
        // its own numbering: the identifiers are the same as in the earlier saved state of the experiment.
        var (trainingSequence, vocabulary) = SemanticTokenizerPipeline.Encode(flatWords);

        // Legitimate transitions are recomputed directly from the per-file word streams, not from the memory's
        // counters: a declared transition must not be trusted, it must be derived from the words.
        var lawfulTransitions = RecomputeFileLocalTransitions(wordBearingFiles);

        // ONE training pass over the whole concatenation. The vocabulary size hint is needed so that
        // the service boundary and rare words get their place in the table.
        var trained = _transitions.Train(trainingSequence, vocabSizeHint: vocabulary.Count);

        // A training refusal is not hidden: the owner stays untrained and says so directly.
        if (!trained.IsSuccess)
            return OperationResult<PolaritySequenceTrainingReport>.Fail(
                trained.ErrorMessage, trained.ErrorCode);

        // The pass took place, so we count it. This is exactly the evidence of the "exactly one" budget.
        _trainingPassCount++;

        // The vocabulary and the transitions are kept by the owner: the reader must get exactly these.
        _vocabulary = vocabulary;
        _lawfulFileLocalTransitions = lawfulTransitions;

        // Reverse table for decoding: a slot for each vocabulary identifier.
        _wordByIdentifier = new string[vocabulary.Count];

        // Each vocabulary word lands in its own slot, so decoding the answer is unambiguous.
        foreach (var (word, identifier) in vocabulary)
            _wordByIdentifier[identifier] = word;

        // Receipt of the pass: it shows both the material and the physical cost of training.
        return OperationResult<PolaritySequenceTrainingReport>.Ok(new PolaritySequenceTrainingReport(
            FileCount: csharpSources.Count,
            WordBearingFileCount: wordBearingFiles.Count,
            VocabularySize: vocabulary.Count,
            TrainingSequenceLength: trainingSequence.Count,
            // There is one fewer pair of adjacent identifiers than there are identifiers: that is exactly how many
            // counter updates the memory saw.
            CountUpdates: Math.Max(trainingSequence.Count - 1, 0),
            LawfulFileLocalTransitionCount: lawfulTransitions.Values.Sum(),
            UniqueBigramCount: _transitions.UniqueBigramCount,
            TrainingPassCount: _trainingPassCount));
    }

    // Read the continuation of a word from THE SAME memory and THE SAME vocabulary. Three states are told apart and
    // are not passed off as one another: a refusal due to untrained memory, a refusal due to an unknown word and
    // a default fallback for a word without observed transitions.
    public OperationResult<PolarityContinuationAnswer> PredictContinuation(string previousWord)
    {
        // There was no training pass at all: this is an explicit refusal, not an "I do not know" answer.
        if (_vocabulary is null || _wordByIdentifier is null || _lawfulFileLocalTransitions is null)
            return OperationResult<PolarityContinuationAnswer>.Fail(
                "Память переходов полярности не обучена: обучающего прохода не было.",
                NotTrainedErrorCode);

        // The query is prepared by the same rule as the training words, and the negation in it is preserved.
        var normalized = NormalizeQueryWord(previousWord);

        // The preparation itself discarded the word: we say so directly and do not substitute an answer.
        if (!normalized.IsSuccess)
            return OperationResult<PolarityContinuationAnswer>.Fail(
                normalized.ErrorMessage, normalized.ErrorCode);

        // The training word by which the identifier is looked up in the owner's shared vocabulary.
        var queryWord = normalized.Value!;

        // The word is not in the vocabulary: a refusal due to an unknown word, and it does not count as an answer.
        if (!_vocabulary.TryGetValue(queryWord, out var previousIdentifier))
            return OperationResult<PolarityContinuationAnswer>.Fail(
                $"Слова «{queryWord}» нет в словаре обученных последовательностей полярности.",
                UnknownWordErrorCode);

        // We query exactly the direct count memory that the training entry trained.
        var predicted = _transitions.Predict(previousIdentifier);

        // A refusal of the memory itself is passed on as is: the owner does not invent an answer of its own.
        if (!predicted.IsSuccess)
            return OperationResult<PolarityContinuationAnswer>.Fail(
                predicted.ErrorMessage, NotTrainedErrorCode);

        // Decoding the answer by the reverse vocabulary table; going outside the vocabulary is impossible, but
        // it is checked so that the answer never turns out to be a null reference.
        var answerIdentifier = predicted.Value;
        var answerWord = answerIdentifier >= 0 && answerIdentifier < _wordByIdentifier.Length
            ? _wordByIdentifier[answerIdentifier]
            : string.Empty;

        // The construction of the answer itself is given to the pure projection below. It is passed ONLY the things already
        // obtained here: the caller's word, the training word, the word actually emitted by the memory, the shared
        // vocabulary and the frequencies of legitimate within-file transitions. There is no further repeated access to
        // the memory, the preparation or the training on this path.
        var answer = BuildContinuationAnswer(
            previousWord, queryWord, answerWord, _vocabulary, _lawfulFileLocalTransitions);

        // The emitted word, the expectation and the groundedness are returned separately: the caller can no longer
        // substitute one for another.
        return OperationResult<PolarityContinuationAnswer>.Ok(answer);
    }

    // Pure projection of one answer: there is no training, no access to the count memory and no query
    // preparation here at all. Everything needed is supplied ready, so the answer rules can be acceptance-tested
    // on ready states: zero trainings, zero predictions, zero evaluations.
    //
    // previousWord: the word exactly as the caller supplied it;
    // queryWord: the same word after preparation, in the form of a training word;
    // rawModelAnswer: the word that the count memory ACTUALLY emitted, without any substitution;
    // vocabulary: the owner's shared vocabulary; its identifiers break frequency ties;
    // fileLocalTransitionCounts: the frequencies of legitimate transitions WITHIN files.
    internal static PolarityContinuationAnswer BuildContinuationAnswer(
        string previousWord,
        string queryWord,
        string rawModelAnswer,
        IReadOnlyDictionary<string, int> vocabulary,
        IReadOnlyDictionary<(string Previous, string Next), int> fileLocalTransitionCounts)
    {
        // The single stored expected word is chosen by THE SAME order by which the trained memory
        // chooses: a strictly higher frequency wins, and on a tie the word with
        // the smaller vocabulary identifier remains. An alphabetical choice would give "did not match" to a legitimate
        // most frequent answer, and that was the defect.
        var expected = fileLocalTransitionCounts
            // From the whole table, exactly this cue's transitions are taken, together with their frequencies.
            .Where(transition => string.Equals(transition.Key.Previous, queryWord, StringComparison.Ordinal)
                // And only the ACTUALLY observed ones: an entry with a zero counter is not a
                // transition. Without this condition a transition that was never observed would be called the most
                // frequent, and the emitted word could "match" an unsupported expected word.
                && transition.Value > 0)
            // The highest observed within-file frequency goes first; the alphabet has nothing to do with it.
            .OrderByDescending(transition => transition.Value)
            // Equal frequencies are separated by the smaller vocabulary identifier, the same order as in the memory.
            .ThenBy(transition => VocabularyIdentifierOrLast(vocabulary, transition.Key.Next))
            // The continuation word itself is needed, not the table entry together with its counter.
            .Select(transition => transition.Key.Next)
            // The cue may have no transitions at all: then there is no expected word.
            .FirstOrDefault() ?? string.Empty;

        // Whether the cue has at least one legitimate transition. This is needed ONLY for an honest
        // explanation: such presence is not support for the specific emitted answer.
        // The predicate is computed DIRECTLY from the table, not derived from the expected word being non-empty:
        // an observed continuation may itself be an empty string, and then deriving from non-emptiness
        // would declare that there are no transitions where there is a transition.
        var prefixHasAnyTransition = fileLocalTransitionCounts.Any(transition =>
            // The same selection as for the expected word: a transition of this cue with a positive counter.
            string.Equals(transition.Key.Previous, queryWord, StringComparison.Ordinal)
            && transition.Value > 0);

        // The service file boundary in place of a word is a separate reason of its own, which must not be confused with
        // the cue having no transitions.
        var answerIsBoundary = string.Equals(rawModelAnswer, FileBoundaryWord, StringComparison.Ordinal);

        // How many times the ACTUAL pair "cue → emitted word" was observed. The absence of the pair
        // from the table gives zero, so no separate key-presence flag is needed.
        fileLocalTransitionCounts.TryGetValue((queryWord, rawModelAnswer), out var actualPairObservations);

        // Support of the actual pair: whether exactly this transition was observed within a file. Other
        // transitions of the same cue do not support this answer.
        var actualPairSupported = actualPairObservations > 0;

        // The answer is learned only when the actual pair is supported, and the service boundary is NEVER
        // supported: a transition across the boundary is never a legitimate within-file transition.
        var isLearnedAnswer = actualPairSupported && !answerIsBoundary;

        // The human-readable explanation names the REAL reason and nowhere lies about the cue having
        // no transitions when it does have them.
        var human = answerIsBoundary
            // The boundary has its own reason: a service separator word was emitted instead of a file word.
            ? $"подстановка по умолчанию: счётная память выдала служебную границу файлов вместо слова, а переход через служебную границу файлов законным внутрифайловым переходом не бывает; об отсутствии переходов у подсказки «{queryWord}» это не говорит"
            : isLearnedAnswer
                // The reason of a learned answer: exactly this pair was observed, not some other one.
                ? $"усвоенный ответ: обычный читатель выдал «{rawModelAnswer}», и именно пара «{queryWord} → {rawModelAnswer}» наблюдалась внутри файла {actualPairObservations} раз"
                : prefixHasAnyTransition
                    // The cue has transitions, but the emitted word was not observed among them.
                    ? $"подстановка по умолчанию: пара «{queryWord} → {rawModelAnswer}» внутри файла не наблюдалась; у подсказки «{queryWord}» переходы есть, самый частый ведёт в «{expected}», поэтому «{rawModelAnswer}» ответом не считается"
                    // The cue has no transitions at all, and only here may this be said.
                    : $"подстановка по умолчанию: пара «{queryWord} → {rawModelAnswer}» внутри файла не наблюдалась, и у подсказки «{queryWord}» не наблюдалось ни одного внутрифайлового перехода";

        // The finished answer row: the emitted word, the frequency-based expected word and the support are recorded
        // in separate fields, so one can no longer be passed off as another.
        return new PolarityContinuationAnswer(
            // The caller's word is returned untouched: by it the caller recognises its own query.
            PreviousWord: previousWord,
            // The word after preparation: it shows what the query turned into before the lookup.
            NormalizedPreviousWord: queryWord,
            // The raw answer of the memory is passed on as is: no substitution by the expected word happens here.
            RawModelAnswer: rawModelAnswer,
            // The frequency-based expected word is given as a separate field, not in place of the raw answer.
            ExpectedFileLocalContinuation: expected,
            // The match compares the emitted word exactly with the frequency-based expected word, while the pair support
            // stays a separate property and is not part of this comparison.
            MatchesExpectedFileLocalContinuation:
                // An empty expected word is never enough for a match: there is nothing to compare with.
                expected.Length > 0 && string.Equals(rawModelAnswer, expected, StringComparison.Ordinal),
            // Groundedness: whether the actual pair is supported, with the service boundary forbidden.
            IsLearnedAnswer: isLearnedAnswer,
            // The service boundary is visible to the caller as a separate flag and is not hidden in the explanation.
            RawAnswerIsFileBoundaryMarker: answerIsBoundary,
            // The answer kind follows the groundedness and has no other source.
            AnswerKind: isLearnedAnswer ? LearnedAnswerKind : DefaultSubstitutionKind,
            // The human-readable explanation of the reason is the last field, as already finished text.
            Human: human);
    }

    // The word's identifier in the owner's shared vocabulary: it is also the ordinal number of the word's first appearance in
    // the training concatenation. Words outside the vocabulary lose the tie-break: they are given the largest
    // possible number.
    //
    // WHAT THIS METHOD DOES NOT PROMISE. It does not give uniqueness "for any data": two DIFFERENT words outside
    // the vocabulary get the same largest number, and with equal frequencies the choice between them
    // falls to the enumeration order of the supplied table. On the product path there is no such case: the vocabulary
    // is built from the same words from which the transitions are counted, so there are no out-of-vocabulary words among
    // the continuations. But the promise of uniqueness applies to the product path, not to any
    // table that a future caller of the pure projection may supply.
    private static int VocabularyIdentifierOrLast(IReadOnlyDictionary<string, int> vocabulary, string word)
        // A found identifier is returned as is, one that is not found goes to the end of the order.
        => vocabulary.TryGetValue(word, out var identifier) ? identifier : int.MaxValue;

    // Preparation of one query word. The rule is the same as for the training words: lower case, the shared
    // stop-word set with the negation words EXCLUDED from it, stripping of endings, a length limit of two.
    // The polarity set must always be passed: without it the preparation would again remove "not" and "no", and
    // the whole transfer would be nullified already on the read path.
    private static OperationResult<string> NormalizeQueryWord(string previousWord)
    {
        // An empty cue is not a word: an explicit refusal before any access to the memory.
        if (string.IsNullOrWhiteSpace(previousWord))
            return OperationResult<string>.Fail(
                "Слово-подсказка пустое.", QueryWordDroppedErrorCode);

        // Lower case: the training words also come out of identifier splitting in lower case.
        var lowered = previousWord.Trim().ToLowerInvariant();

        // A stop word in the query is discarded exactly as in training, but the two negation
        // words are named as an exception and stay.
        if (SemanticTokenizerPipeline.IsStopword(lowered, SemanticTokenizerPipeline.PolarityKeepWords))
            return OperationResult<string>.Fail(
                $"Слово «{lowered}» служебное: подготовка запроса его отбрасывает, как и при обучении.",
                QueryWordDroppedErrorCode);

        // Stripping of endings is the same product rule as for the training words.
        var stemmed = SemanticTokenizerPipeline.Stem(lowered);

        // The length limit is the same: a word shorter than two letters did not get into the training words.
        if (stemmed.Length < 2)
            return OperationResult<string>.Fail(
                $"Слово «{stemmed}» короче двух букв: в слова обучения такое не попадает.",
                QueryWordDroppedErrorCode);

        // The word is ready for lookup in the owner's vocabulary.
        return OperationResult<string>.Ok(stemmed);
    }

    // Recompute the legitimate transitions directly from the per-file word streams: only adjacent pairs WITHIN
    // one file. A transition across a file boundary is not legitimate, and this is exactly what per-file training
    // requires. The algorithm was transferred from the transition lineage verifier of experiment one hundred twenty
    // (experiments-v2/RP01-MICRO/P12001/src/PairLineageVerifier.cs, lines 40–51) without changing
    // the values; only the key form was changed: an ordered pair of values instead of a concatenation through a separator.
    private static Dictionary<(string Previous, string Next), int> RecomputeFileLocalTransitions(
        IReadOnlyList<IReadOnlyList<string>> perFileWords)
    {
        // Transition table with exact word comparison: the case has already been normalised by the preparation.
        var transitions = new Dictionary<(string Previous, string Next), int>();

        // Each file is counted separately, so a pair across a file boundary does not appear at all.
        foreach (var words in perFileWords)
        {
            // Pairs are taken only within this word stream; the last word has no pair.
            for (var index = 0; index + 1 < words.Count; index++)
            {
                // The transition key is the two-value pair "previous word, next word".
                var key = (Previous: words[index], Next: words[index + 1]);

                // A repeated observation of the same pair increases its counter.
                transitions[key] = transitions.GetValueOrDefault(key, 0) + 1;
            }
        }

        // The finished table of legitimate within-file transitions.
        return transitions;
    }
}
