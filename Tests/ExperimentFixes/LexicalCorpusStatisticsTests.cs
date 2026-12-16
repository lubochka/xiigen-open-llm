// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure.Logical;
using SemanticCompilerAdapter;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;

// The transfer of the measured result of experiment one hundred and fifteen: the lexical statistics of a trained
// corpus are computed once per corpus version, not anew for each candidate.
//
// What was wrong. The lexical part of candidate scoring was called inside a loop over
// the candidates, and inside it the whole corpus was stemmed TWICE: for the average document
// length and for the document frequency of each word of the query. The proof by the code:
// 18.CapabilityTraining/LlmIngredientLogicalUnits.cs, the call of the lexical scoring stood in the loop
// over the candidates, while the former lines 368 and 377 walked the whole memory of examples,
// stemming each text.
//
// What the experiment measured on four documents and four queries: 156 text stemming
// calls against 4, 1988 characters against 88, 159 344 bytes against 28 336, 14.2
// against 1.0 milliseconds of time, with the scores and the order of the candidates matching bit for bit
// (the largest divergence is exactly zero on 16 comparisons).
//
// What the checks below prove and what they do NOT prove. They prove: the match of the
// statistics themselves with the former expressions, the rebuilding of the snapshot with a new lesson, a refusal by the content
// fingerprint with an EQUAL number of documents, a legitimate change of the ordinary reader's answer and
// the work on a corpus of one document. They do NOT re-measure the gain in stemming calls, characters,
// bytes and time: that is a measurement of the experiment on its own copy of the logic, not an assertion of these checks.
//
// There was no run: direct build and test run commands are forbidden by the project's permission
// policy, and I did not bypass the ban with an intermediary shell.
public sealed class LexicalCorpusStatisticsTests
{
    // Four facts of the Cedar project: the same DOC-FACT set on which the experiment computed.
    private const string OwnerId = "DOC-01";
    private const string OwnerText = "Cedar owner";
    private const string StatusId = "DOC-02";
    private const string StatusText = "Cedar status";
    private const string ReleaseId = "DOC-03";
    private const string ReleaseText = "Cedar release";
    private const string LanguageId = "DOC-04";
    private const string LanguageText = "Cedar language";

    // The lesson output about the state of the project before and after the correction.
    private const string StatusBeforeCorrection = "approved";
    private const string StatusAfterCorrection = "cancelled";

    // One trained vocabulary for the whole class: training the unit's memory does not change it.
    private static readonly Lazy<BpeTokenizer> SharedTokenizer = new(() =>
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("Cedar owner status release language approved cancelled Dana Friday project fact question", 320);
        return tokenizer;
    });

    // One tiny model for the whole class: training the unit does not change it, it is only
    // used to compute vectors.
    private static readonly Lazy<LlmModel> SharedModel = new(() => new LlmModel(new ModelConfig
    {
        VocabSize = 512,
        ContextLen = 64,
        HiddenDim = 16,
        NumLayers = 1,
        NumHeads = 4,
        NumKvHeads = 2,
        FfnHiddenDim = 32
    }));

    // Check 1, a positive control: the statistics of the snapshot match what the former
    // expressions gave on the same set. Green both before the transfer and after: the former code
    // computed exactly these same values, only anew for each candidate.
    [Fact]
    public void SnapshotStatistics_MatchThePreviousExpressions_OnTheSameCorpus()
    {
        // The same corpus of four documents.
        var documents = CedarCorpus(StatusBeforeCorrection);
        var built = LexicalCorpusStatistics.Build(documents);
        Assert.True(built.IsSuccess, built.ErrorMessage);
        var statistics = built.Value!;

        // The former expression of the average document length, copied into the check word for word:
        // the sum of the word frequencies of each document without a lower bound, then the average, then
        // a lower bound of one.
        var previousAverageLength = Math.Max(
            1.0,
            documents.Select(document => PreviousTokenize(document.Text).Values.Sum()).DefaultIfEmpty(1).Average());
        // The average matches exactly, not approximately.
        Assert.Equal(previousAverageLength, statistics.AverageLength);
        // The number of documents is the same.
        Assert.Equal(documents.Length, statistics.DocumentCount);

        foreach (var document in documents)
        {
            // A document lies in the snapshot under its own identity.
            Assert.True(statistics.TryGetDocument(document.ExampleId, out var stored));
            // The former words of the document and their frequencies.
            var previousTokens = PreviousTokenize(document.Text);
            // The document length matches the former one, including the lower bound of one.
            Assert.Equal(Math.Max(1, previousTokens.Values.Sum()), stored.Length);
            // The words and the frequencies match by name, not only by count.
            Assert.Equal(previousTokens.Count, stored.Tokens.Count);
            foreach (var pair in previousTokens)
            {
                Assert.True(stored.Tokens.TryGetValue(pair.Key, out var frequency));
                Assert.Equal(pair.Value, frequency);
            }
        }

        // The document frequency matches the former recount over the whole corpus for every
        // word that is in the corpus.
        foreach (var token in documents.SelectMany(document => PreviousTokenize(document.Text).Keys).Distinct())
        {
            var previousDocumentFrequency = documents.Count(document => PreviousTokenize(document.Text).ContainsKey(token));
            Assert.Equal(previousDocumentFrequency, statistics.GetDocumentFrequency(token));
        }

        // A word that is not in the corpus gives zero documents, exactly as the former recount did.
        Assert.Equal(0, statistics.GetDocumentFrequency("sequoia"));
    }

    // Check 2: a new lesson rebuilds the snapshot. The correction changed only the output, so
    // the average length and the document frequency honestly stayed the same, and the only field
    // that distinguished the versions is the content fingerprint. The number of documents is EQUAL meanwhile.
    [Fact]
    public void NewLesson_RebuildsTheSnapshot_AndOnlyTheContentFingerprintSeparatesTheVersions()
    {
        // The corpus version before the correction and after it: the texts are the same, the lesson output is different.
        var before = BuiltStatistics(CedarCorpus(StatusBeforeCorrection));
        var after = BuiltStatistics(CedarCorpus(StatusAfterCorrection));

        // The number of documents did not change: that is exactly why the document counter is an unfit judge.
        Assert.Equal(before.DocumentCount, after.DocumentCount);
        // The average length did not change: the correction did not touch the texts. This is an honest result
        // of the experiment, not an invented contrast.
        Assert.Equal(before.AverageLength, after.AverageLength);
        // The document frequency did not change for a single word of the corpus either.
        foreach (var token in CedarCorpus(StatusBeforeCorrection).SelectMany(document => PreviousTokenize(document.Text).Keys).Distinct())
        {
            Assert.Equal(before.GetDocumentFrequency(token), after.GetDocumentFrequency(token));
        }

        // The text stemming rule did not change, so its probe matched.
        Assert.Equal(before.NormalizationRuleProbeDigest, after.NormalizationRuleProbeDigest);
        // But the content fingerprint differs: the new lesson is visible exactly here.
        Assert.NotEqual(before.CorpusContentHash, after.CorpusContentHash);
        // So the full identity of the corpus version is different too.
        Assert.NotEqual(before.CorpusVersionKey, after.CorpusVersionKey);
    }

    // Check 3: after training with a new lesson the ordinary reader answers in the new way.
    // A corpus of one document is chosen so that the winner is determined unambiguously:
    // the check is about a legitimate change of the answer, not about the order of the candidates.
    [Fact]
    public async Task AfterTrainingTheCorrectedLesson_TheOrdinaryReaderAnswersTheNewOutput()
    {
        // A unit trained on the lesson before the correction.
        var beforeUnit = TrainedUnit("lexical-statistics-before", (StatusId, StatusText, StatusBeforeCorrection));
        // The ordinary reader answers with the former lesson output.
        Assert.Equal(StatusBeforeCorrection, await AnswerAsync(beforeUnit, StatusText));

        // A unit trained on the same text with the corrected output.
        var afterUnit = TrainedUnit("lexical-statistics-after", (StatusId, StatusText, StatusAfterCorrection));
        // The answer changed legitimately: this is a new lesson, not a reused former snapshot.
        Assert.Equal(StatusAfterCorrection, await AnswerAsync(afterUnit, StatusText));
    }

    // Check 4: a snapshot with the former statistics presented as a new corpus version
    // is rejected by the content fingerprint, with an EQUAL number of documents and without a single
    // access to the model. The absence of an access to the model here is not a promise but a property
    // of the signature: the provenance check is given only the documents themselves as input.
    [Fact]
    public void StaleSnapshotDeclaredAsTheNewCorpusVersion_IsRefusedByTheContentFingerprint()
    {
        // The statistics of the old corpus version and the documents of the new version.
        var staleStatistics = BuiltStatistics(CedarCorpus(StatusBeforeCorrection));
        var newDocuments = CedarCorpus(StatusAfterCorrection);

        // The number of documents in the versions is equal, so it is impossible to refuse by the counter.
        Assert.Equal(staleStatistics.DocumentCount, newDocuments.Length);

        // The former snapshot, declared to belong to the new corpus, is rejected.
        var refused = staleStatistics.RequireBelongsTo(newDocuments);
        Assert.False(refused.IsSuccess);
        // The refusal came precisely by the content fingerprint.
        Assert.Equal(LexicalCorpusStatistics.ContentMismatchErrorCode, refused.ErrorCode);
        // No unfit snapshot is given out.
        Assert.Null(refused.Value);

        // An honest pair is accepted: the same snapshot with its own corpus.
        var accepted = staleStatistics.RequireBelongsTo(CedarCorpus(StatusBeforeCorrection));
        Assert.True(accepted.IsSuccess, accepted.ErrorMessage);
        Assert.Same(staleStatistics, accepted.Value);

        // The product path of reusing a snapshot goes through the same check: connecting
        // a ranking rule catalogue reuses both the memory and its snapshot.
        var unit = TrainedUnit("lexical-statistics-lineage", (StatusId, StatusText, StatusBeforeCorrection));
        var catalog = KnnCandidatePrincipleCatalog.CreateEmpty("documentation");
        Assert.True(catalog.IsSuccess, catalog.ErrorMessage);
        var reused = unit.WithCandidatePrinciples(catalog.Value!);
        Assert.True(reused.IsSuccess, reused.ErrorMessage);
    }

    // Check 5, an edge case: a corpus of one document and one candidate works,
    // and this transfer does not promise a gain on it. The one-time cost of the preparation equals one
    // stemming of a document, that is, exactly the work that a warm query
    // saves on one candidate.
    [Fact]
    public async Task SingleDocumentCorpus_Answers_AndPromisesNoSaving()
    {
        // A snapshot of a corpus of one document.
        var statistics = BuiltStatistics([Document(StatusId, StatusText, StatusAfterCorrection)]);

        // One document, one stemming of a document for the whole life of the corpus version.
        Assert.Equal(1, statistics.DocumentCount);
        Assert.Equal(1, statistics.DocumentNormalizationCallsOnBuild);
        // The probe of the text stemming rule is three constant strings, named as a separate cost.
        Assert.Equal(3, statistics.ProbeNormalizationCallsOnBuild);

        // The ordinary reader on such a corpus answers with the only lesson, without a refusal.
        var unit = TrainedUnit("lexical-statistics-single", (StatusId, StatusText, StatusAfterCorrection));
        Assert.Equal(StatusAfterCorrection, await AnswerAsync(unit, StatusText));
    }

    // One corpus document for these checks. The description of the lesson output is taken from the same
    // single describer from which the product takes it: the test has no need to know the structure
    // of the description, it needs exactly the same material. Formerly the third field of a document
    // record was a bare string, and because of this an absent output was indistinguishable from an explicitly
    // set empty one; the change does not alter the meaning of these checks.
    private static LexicalCorpusDocument Document(string id, string text, string? output)
        => new(id, text, LexicalCorpusStatistics.DescribeOutput(output));

    // Four facts of the Cedar project as a corpus of lexical statistics. The lesson output about the state
    // is set by the caller in order to obtain two versions of one corpus.
    private static LexicalCorpusDocument[] CedarCorpus(string statusOutput)
        =>
        [
            Document(OwnerId, OwnerText, "Dana"),
            Document(StatusId, StatusText, statusOutput),
            Document(ReleaseId, ReleaseText, "Friday"),
            Document(LanguageId, LanguageText, "C#")
        ];

    // The assembled snapshot or a failure with a human-readable refusal message.
    private static LexicalCorpusStatistics BuiltStatistics(LexicalCorpusDocument[] documents)
    {
        var built = LexicalCorpusStatistics.Build(documents);
        Assert.True(built.IsSuccess, built.ErrorMessage);
        return built.Value!;
    }

    // The former text stemming rule, copied into the check word for word:
    // stemming and a selection by a length greater than one. The copy is needed in order
    // to compare the new snapshot with the FORMER expression, not with itself.
    private static Dictionary<string, int> PreviousTokenize(string text)
    {
        var tokens = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var token in TrainingVectorBuilder.NormalizeRoots(text).Where(token => token.Length > 1))
        {
            tokens[token] = tokens.TryGetValue(token, out var count) ? count + 1 : 1;
        }

        return tokens;
    }

    // ── The fourth section of the repair: unambiguous encoding of fields before hashing ──
    //
    // What was wrong. The content fingerprint of a corpus was assembled into one string through
    // constant separators, the control characters U+001F between fields and U+001E between
    // documents, and the separator was NOT escaped. So the same character inside the text
    // of a document shifted the field boundaries, and two DIFFERENT corpora gave one byte stream and one
    // fingerprint. The second half of the defect: an absent value was brought to an empty string,
    // that is, "there is no field" and "the field is empty" became one and the same material.
    //
    // The former rule is reproduced below by a separate function FROM THE INPUT
    // (PriorSeparatorContentDigest): it takes the same corpus and computes the former answer. Each
    // red check requires two things at once: the former rule on the same input gives a WRONG
    // answer (different material, one fingerprint), while the current rule gives the right one.
    //
    // What these checks do NOT prove, and I do not claim it. The choice of the length in BYTES and not in
    // characters is not distinguished by any of them: for counting the fingerprint both counts are unambiguous, because
    // the bytes of the value themselves lie in the stream anyway. The byte length is chosen for the sake of a future
    // READER of the stream, which must be able to parse it, and this property is checked by reading
    // the encoder itself, not by these checks. There was no run: direct build and test
    // run commands are forbidden by the project's permission policy, and the checks are not called green.

    [Fact]
    public void FieldSeparatorInsideText_FooledThePriorDigest_AndIsSeparatedNow()
    {
        // Two DIFFERENT corpora: in the first the field separator character lies inside the text of a document,
        // in the second exactly the same pieces are laid out over other fields.
        var textCarriesTheSeparator = new[]
        {
            Document(OwnerId, "Cedar" + FieldSeparator + "owner", "approved")
        };
        var outputCarriesTheSeparator = new[]
        {
            Document(OwnerId, "Cedar", "owner" + FieldSeparator + "approved")
        };

        // The former rule on the same input answers WRONGLY: the material is different, while the fingerprint is one.
        Assert.Equal(
            PriorSeparatorContentDigest(textCarriesTheSeparator),
            PriorSeparatorContentDigest(outputCarriesTheSeparator));

        // The current rule answers correctly: the fingerprints are different, because the length of each field
        // is declared before its bytes and a separator inside a value does not become a boundary.
        var first = BuiltStatistics(textCarriesTheSeparator);
        var second = BuiltStatistics(outputCarriesTheSeparator);
        Assert.NotEqual(first.CorpusContentHash, second.CorpusContentHash);
        Assert.NotEqual(first.CorpusVersionKey, second.CorpusVersionKey);

        // And the former rule really depends on the input and does not answer one and the same thing: on
        // an input without the separator character its answer is different.
        Assert.NotEqual(
            PriorSeparatorContentDigest(textCarriesTheSeparator),
            PriorSeparatorContentDigest([Document(OwnerId, "Cedar owner", "approved")]));
    }

    [Fact]
    public void DocumentSeparatorInsideOutput_MergedTwoDocumentsForThePriorDigest_AndIsSeparatedNow()
    {
        // A corpus of TWO documents.
        var twoDocuments = new[]
        {
            Document(OwnerId, "owner", string.Empty),
            Document(StatusId, "status", string.Empty)
        };

        // A corpus of ONE document whose output holds the document separator character and
        // pieces of the second document. For the former rule this is the same byte stream.
        var oneDocumentPretendingToBeTwo = new[]
        {
            Document(
                OwnerId,
                "owner",
                DocumentSeparator + StatusId + FieldSeparator + "status" + FieldSeparator)
        };

        // The former rule on the same input answers WRONGLY: one document and two documents
        // give one fingerprint, because the number of documents was not part of the stream at all.
        Assert.Equal(
            PriorSeparatorContentDigest(twoDocuments),
            PriorSeparatorContentDigest(oneDocumentPretendingToBeTwo));

        // The current rule answers correctly: the number of documents is written into the stream, and the fingerprints
        // are different.
        var fromTwo = BuiltStatistics(twoDocuments);
        var fromOne = BuiltStatistics(oneDocumentPretendingToBeTwo);
        Assert.NotEqual(fromTwo.CorpusContentHash, fromOne.CorpusContentHash);
        // The number of documents of the snapshot is named honestly too, not derived from the stream.
        Assert.Equal(2, fromTwo.DocumentCount);
        Assert.Equal(1, fromOne.DocumentCount);
    }

    [Fact]
    public void AbsentFieldAndEmptyField_WereOneMaterialForThePriorDigest_AndAreSeparatedNow()
    {
        // A corpus that has NO text at all.
        var absentText = new[] { Document(OwnerId, null!, "approved") };
        // A corpus that DOES have a text, and it is empty.
        var emptyText = new[] { Document(OwnerId, string.Empty, "approved") };

        // The former rule on the same input answers WRONGLY: an absence was brought to an empty
        // string, so both corpora gave one fingerprint.
        Assert.Equal(
            PriorSeparatorContentDigest(absentText),
            PriorSeparatorContentDigest(emptyText));

        // The current rule answers correctly: an absent value has a mark of its own.
        Assert.NotEqual(
            BuiltStatistics(absentText).CorpusContentHash,
            BuiltStatistics(emptyText).CorpusContentHash);
    }

    [Fact]
    public void UnicodeTextChange_ChangesTheFingerprint_AndTheSameBytesKeepIt()
    {
        // A text outside the basic Latin script: such characters have more than one byte.
        var cyrillic = new[] { Document(OwnerId, "владелец кедра", "одобрено") };
        // The same text with one changed letter.
        var cyrillicChanged = new[] { Document(OwnerId, "владелец кедры", "одобрено") };

        // A change of the text changes the fingerprint.
        Assert.NotEqual(
            BuiltStatistics(cyrillic).CorpusContentHash,
            BuiltStatistics(cyrillicChanged).CorpusContentHash);

        // A positive control, green both before the change and after: a copy with the same bytes
        // keeps the identity, and the snapshot recognises it as its own.
        var snapshot = BuiltStatistics(cyrillic);
        var sameBytesCopy = new[] { Document(OwnerId, "владелец кедра", "одобрено") };
        Assert.Equal(snapshot.CorpusContentHash, BuiltStatistics(sameBytesCopy).CorpusContentHash);
        var belongs = snapshot.RequireBelongsTo(sameBytesCopy);
        Assert.True(belongs.IsSuccess, belongs.ErrorMessage);
    }

    [Fact]
    public void SameIdWithAnotherOutput_IsDetected_AndInputOrderDoesNotChangeTheFingerprint()
    {
        // A positive control: a different output with the same identity and the same text is noticed.
        // Green both before the change and after: the output was part of the stream before too.
        Assert.NotEqual(
            BuiltStatistics([Document(OwnerId, OwnerText, "approved")]).CorpusContentHash,
            BuiltStatistics([Document(OwnerId, OwnerText, "cancelled")]).CorpusContentHash);

        // The order of the input does not change the fingerprint: this is an EXPLICITLY chosen contract, the stream is assembled
        // in the order of comparing the identities, not in the order of walking the memory.
        var straight = new[]
        {
            Document(OwnerId, OwnerText, "approved"),
            Document(StatusId, StatusText, "approved")
        };
        var reversed = new[]
        {
            Document(StatusId, StatusText, "approved"),
            Document(OwnerId, OwnerText, "approved")
        };
        Assert.Equal(
            BuiltStatistics(straight).CorpusContentHash,
            BuiltStatistics(reversed).CorpusContentHash);

        // But two documents with ONE identity are rejected with their own named code: an ambiguous
        // corpus receives no fingerprint at all. This too is an explicitly chosen contract, not an accident
        // of walking a dictionary.
        var duplicate = LexicalCorpusStatistics.Build(
        [
            Document(OwnerId, OwnerText, "approved"),
            Document(OwnerId, StatusText, "cancelled")
        ]);
        Assert.False(duplicate.IsSuccess);
        Assert.Equal(LexicalCorpusStatistics.DuplicateDocumentErrorCode, duplicate.ErrorCode);
    }

    // ── The former rule, reproduced to prove the red state ──────────────────────

    // The character that formerly served as the separator of fields inside a document.
    private const string FieldSeparator = "\u001f";

    // The character that formerly served as the separator of documents.
    private const string DocumentSeparator = "\u001e";

    /// <summary>
    /// The FORMER rule of the corpus content fingerprint: the fields were joined through constant
    /// separators without escaping, and an absent value was brought to an empty string.
    /// This is a real function of the input: its answer is computed from the presented corpus.
    /// Reproduced here only for comparison.
    /// </summary>
    private static string PriorSeparatorContentDigest(IReadOnlyList<LexicalCorpusDocument> documents)
    {
        // The material is assembled into one string in the same constant order of identities.
        var builder = new System.Text.StringBuilder();
        foreach (var document in documents.OrderBy(document => document?.ExampleId ?? string.Empty, StringComparer.Ordinal))
        {
            // Exactly the former three fields and the former separators, including bringing an absence to emptiness.
            builder.Append(document?.ExampleId ?? string.Empty).Append(FieldSeparator)
                   .Append(document?.Text ?? string.Empty).Append(FieldSeparator)
                   .Append(document?.OutputDescription.TextForm ?? string.Empty).Append(DocumentSeparator);
        }

        // The fingerprint was computed over the bytes of the assembled string with the same primitive.
        return Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(builder.ToString()))).ToLowerInvariant();
    }

    // ── The second half of the fourth section: a separate account of the cost of parsing ──
    //
    // What this repairs. The lexical and the structural parts of scoring the candidates cost differently and
    // grow differently. The lexical one reads an unchanging snapshot of the corpus and so does not depend
    // on the number of candidates; the structural one parses the sample of EACH candidate and so
    // does depend on it. While both costs were added into one number, this difference was not visible, and
    // an improvement of one half could hide a deterioration of the other.
    //
    // What is proven here. The ordinary product path of scoring is called through the ordinary
    // request envelope (ExecuteAsync), on a corpus of FOUR lessons, that is, on all the
    // candidates, not through an auxiliary assembly of a snapshot. After the call the separate
    // cost is read: zero stemmings of corpus documents inside the scoring, exactly one lexical
    // stemming per request, and as many structural parses as the request plus each candidate.
    //
    // What is NOT claimed here. The structural cost is NOT reduced by this slice: it is only
    // named as a separate number. Time is not measured at all: the numbers are counts and are reproducible.
    // There was no run: direct build and test run commands are forbidden by the project's
    // permission policy, and the checks are not called green.

    /// <summary>
    /// The FORMER rule of the lexical part: the corpus statistics were recomputed INSIDE the scoring
    /// of each candidate, so there were as many stemmings of corpus documents as there are
    /// documents multiplied by the number of candidates. A real function of the input: its answer
    /// changes both with the number of documents and with the number of candidates.
    /// Reproduced here only for comparison.
    /// </summary>
    private static int PriorLexicalCorpusNormalizationCalls(int corpusDocuments, int candidates)
        => corpusDocuments * candidates; // The corpus was stemmed anew for each candidate.

    [Fact]
    public async Task OrdinaryScoringOnAllCandidates_CountsLexicalAndStructuralCostSeparately()
    {
        // A corpus of four lessons: the request will have several candidates, not one.
        var unit = TrainedUnitWithCedarCorpus("lexical-cost-separation");

        // The ordinary product path: the same request envelope that the product uses.
        var answer = await AnswerAsync(unit, StatusText);
        Assert.False(string.IsNullOrEmpty(answer));

        // The separate cost of the last ordinary scoring call.
        var cost = unit.LastCandidateScoringCost;

        // All the candidates were scored, not one: otherwise this check would show nothing.
        Assert.True(cost.CandidatesScored > 1);

        // The lexical part: exactly one stemming for the whole call, the request itself.
        Assert.Equal(1, cost.LexicalNormalizationCalls);
        Assert.Equal(StatusText.Length, cost.LexicalCharactersNormalized);

        // The main number: zero stemmings of CORPUS documents inside the scoring. The former rule on
        // the same input answers differently, and its answer grows with the number of candidates.
        Assert.Equal(0, cost.LexicalCorpusNormalizationCalls);
        Assert.NotEqual(
            PriorLexicalCorpusNormalizationCalls(4, cost.CandidatesScored),
            cost.LexicalCorpusNormalizationCalls);

        // The former rule really depends on the input and does not answer one and the same thing.
        Assert.NotEqual(
            PriorLexicalCorpusNormalizationCalls(4, cost.CandidatesScored),
            PriorLexicalCorpusNormalizationCalls(4, cost.CandidatesScored + 1));
        Assert.NotEqual(
            PriorLexicalCorpusNormalizationCalls(4, cost.CandidatesScored),
            PriorLexicalCorpusNormalizationCalls(5, cost.CandidatesScored));

        // The structural part is counted as a SEPARATE number and honestly equals "the request plus each
        // candidate". The slice measures it and does not reduce it.
        Assert.Equal(cost.CandidatesScored + 1, cost.StructuralClassificationCalls);
        Assert.True(cost.StructuralCharactersClassified >= StatusText.Length);

        // The two costs are not added into one: the lexical number does not equal the structural one on this input.
        Assert.NotEqual(cost.LexicalNormalizationCalls, cost.StructuralClassificationCalls);
    }

    [Fact]
    public async Task LexicalCostStaysFlatWhileStructuralCostGrowsWithCandidates()
    {
        // Two corpora of different size: one lesson and four lessons.
        var oneLesson = TrainedUnit("lexical-cost-one", (StatusId, StatusText, StatusAfterCorrection));
        var fourLessons = TrainedUnitWithCedarCorpus("lexical-cost-four");

        // One and the same ordinary request to both.
        Assert.False(string.IsNullOrEmpty(await AnswerAsync(oneLesson, StatusText)));
        Assert.False(string.IsNullOrEmpty(await AnswerAsync(fourLessons, StatusText)));

        var small = oneLesson.LastCandidateScoringCost;
        var large = fourLessons.LastCandidateScoringCost;

        // The lexical cost is FLAT: it depends neither on the number of candidates nor on the size of the corpus.
        Assert.Equal(small.LexicalNormalizationCalls, large.LexicalNormalizationCalls);
        Assert.Equal(0, small.LexicalCorpusNormalizationCalls);
        Assert.Equal(0, large.LexicalCorpusNormalizationCalls);

        // The structural cost GROWS together with the number of scored candidates, and this is visible as a number.
        Assert.True(large.CandidatesScored > small.CandidatesScored);
        Assert.True(large.StructuralClassificationCalls > small.StructuralClassificationCalls);

        // The former rule on the same input would have given a growth of the lexical cost too.
        Assert.True(
            PriorLexicalCorpusNormalizationCalls(4, large.CandidatesScored) >
            PriorLexicalCorpusNormalizationCalls(1, small.CandidatesScored));
    }

    // A unit trained on FOUR lessons: an ordinary request will have several candidates,
    // so the separate cost can be measured on all the candidates, not on one.
    private static TransformerEmbeddingKnnLogicalUnit<string> TrainedUnitWithCedarCorpus(string unitId)
    {
        var trained = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            unitId,
            "generated-capability",
            "documentation",
            SharedModel.Value,
            SharedTokenizer.Value,
            [
                new TransformerKnnTrainingExample<string>(OwnerId, OwnerText, "Dana", ["PRED-DOC-FACT"], ["documentation"]),
                new TransformerKnnTrainingExample<string>(StatusId, StatusText, StatusAfterCorrection, ["PRED-DOC-FACT"], ["documentation"]),
                new TransformerKnnTrainingExample<string>(ReleaseId, ReleaseText, "Friday", ["PRED-DOC-FACT"], ["documentation"]),
                new TransformerKnnTrainingExample<string>(LanguageId, LanguageText, "C#", ["PRED-DOC-FACT"], ["documentation"])
            ]);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        return trained.Value!;
    }

    // A unit trained on one lesson: ordinary training, without retraining and restoration.
    private static TransformerEmbeddingKnnLogicalUnit<string> TrainedUnit(
        string unitId,
        (string Id, string Text, string Output) lesson)
    {
        var trained = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            unitId,
            "generated-capability",
            "documentation",
            SharedModel.Value,
            SharedTokenizer.Value,
            [new TransformerKnnTrainingExample<string>(
                lesson.Id,
                lesson.Text,
                lesson.Output,
                ["PRED-DOC-FACT"],
                ["documentation"])]);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        return trained.Value!;
    }

    // One ordinary question to the unit through the ordinary request envelope.
    private static async Task<string> AnswerAsync(TransformerEmbeddingKnnLogicalUnit<string> unit, string question)
    {
        var answer = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "run-lexical-corpus-statistics",
            "lexical-corpus-statistics",
            "generated-capability",
            "documentation",
            question,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));
        Assert.True(answer.IsSuccess, answer.ErrorMessage);
        return answer.Value!.Output;
    }
}
