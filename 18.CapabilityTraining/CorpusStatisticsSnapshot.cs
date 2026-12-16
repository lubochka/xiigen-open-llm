// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Globalization;
using SemanticCompilerAdapter;

// Lesson output description for the content fingerprint: WHETHER the lesson has an output at all and how
// that output looks as text. Two values rather than one, precisely because one was
// not enough. When the description was a bare string, three different cases collapsed into the same
// empty string: no output at all; an output that is an explicitly specified empty string;
// and an output whose textual form returned nothing. The fingerprint stream declares the length
// of each field before its bytes, so a separator inside a value does not shift field
// boundaries, but length cannot distinguish zero length from zero length. The distinction
// must therefore exist BEFORE the stream, here.
internal readonly record struct LessonOutputDescription(
    bool OutputIsPresent, // Whether the lesson has an output at all.
    string? TextForm)     // How the output looks as text; null if it has no textual form.
{
    // Description of a lesson with no output at all: no presence and no textual form.
    internal static LessonOutputDescription AbsentOutput { get; } = new(false, null);
}

// One document from trained memory as seen by lexical statistics:
// the memory row identity, its text, and its output description.
// The output is included for the fingerprint, not for counting: a lesson whose
// output alone changed must yield a different fingerprint, otherwise the old snapshot silently survives
// the lesson correction.
internal sealed record LexicalCorpusDocument(string ExampleId, string Text, LessonOutputDescription OutputDescription);

// Ready-to-read statistics for one document: its stemmed words and its length.
// The pair is returned as one value because scoring always needs both quantities at once.
internal readonly record struct LexicalDocumentStatistics(
    IReadOnlyDictionary<string, int> Tokens,
    int Length);

// An immutable snapshot of lexical statistics for ONE version of a trained corpus.
//
// Why it is needed. The lexical part of candidate scoring computes the average document length and
// document frequency for each query word. Before this migration, both quantities
// were recomputed while scoring EVERY candidate: the entire corpus was stemmed
// again as many times as the query had candidates, and again for each query
// word. Experiment one hundred fifteen measured the cost on four documents and four queries:
// 156 text stemming calls versus 4, 1988 characters versus 88, 159 344 bytes versus
// 28 336, and 14.2 versus 1.0 milliseconds, with scores and candidate order matching
// bit for bit (the maximum difference was exactly zero across 16 comparisons).
//
// Why the snapshot cannot simply be cached. Old statistics can outlive their
// owner: a corrected corpus can retain the same document count, in which case
// the document counter does not notice the substitution. The snapshot is therefore identified by a fingerprint
// of the actual corpus CONTENT, the name of the text stemming rule, and a
// probe of the rule itself, not by document count or creation time.
internal sealed class LexicalCorpusStatistics
{
    // Name of the text stemming rule used to compute this snapshot.
    // The rule lives in the Tokenize method below: stemming plus discarding words
    // shorter than two characters. The name is part of the snapshot identity.
    internal const string PreprocessingVersion = "normalize-roots-min-length-2-v1";

    // Minimum length of a word participating in lexical scoring.
    // The value reproduces the previous length-greater-than-one filter exactly.
    internal const int MinimumTokenLength = 2;

    // Purpose of the corpus content fingerprint stream. It is included in the stream itself, so the corpus
    // fingerprint cannot match that of a stream with a different meaning over the same strings.
    private const string ContentDigestPurpose = "lexical-corpus-content";

    // Purpose of the fingerprint stream for the text stemming rule probe.
    private const string ProbeDigestPurpose = "lexical-corpus-normalization-probe";

    // Output-presence field value for a lesson that HAS an output.
    // This is a separate stream field, not a marker prepended to the output text: a prepended
    // marker would create a second encoding owner unknown to the next stream reader,
    // and lesson text beginning with the same marker would break it.
    private const string PresentOutputMarker = "output-present";

    // Value of the same field for a lesson that has NO output.
    private const string AbsentOutputMarker = "output-absent";

    // The old field and document separators (control characters U+001F and U+001E) no longer
    // live here; this is a bug fix, not cleanup. They were inserted into the stream WITHOUT
    // escaping, so the same character inside document text shifted field boundaries: two
    // different corpora produced one byte stream and one fingerprint. Each field's length is now
    // declared before its bytes, eliminating the need for a separator.

    // Refusal: the corpus is empty, so there is nothing to compute statistics from.
    internal const string EmptyCorpusErrorCode = "CORPUS_STATISTICS_EMPTY_CORPUS";

    // Refusal: two corpus documents have the same identity, which would make statistics ambiguous.
    internal const string DuplicateDocumentErrorCode = "CORPUS_STATISTICS_DUPLICATE_DOCUMENT";

    // Refusal: the snapshot was computed from different corpus content than that presented.
    internal const string ContentMismatchErrorCode = "CORPUS_STATISTICS_CONTENT_MISMATCH";

    // Probes of the text stemming rule.
    // They are short and constant, and chosen to exercise the length filter itself:
    // a single letter must be filtered out entirely, ordinary words must remain, and input with
    // punctuation must be parsed under the same rules.
    private static readonly string[] NormalizationRuleProbes =
    [
        "a",
        "Cedar status approved",
        "s?.Length ?? 0"
    ];

    // Stemmed documents and their lengths, keyed by memory row identity.
    private readonly Dictionary<string, LexicalDocumentStatistics> _documents;

    // Document frequency by word: how many corpus documents contain the word.
    private readonly Dictionary<string, int> _documentFrequency;

    private LexicalCorpusStatistics(
        string corpusVersionKey,
        string corpusContentHash,
        string normalizationRuleProbeDigest,
        int documentCount,
        double averageLength,
        int documentNormalizationCallsOnBuild,
        int probeNormalizationCallsOnBuild,
        Dictionary<string, LexicalDocumentStatistics> documents,
        Dictionary<string, int> documentFrequency)
    {
        // Snapshot fields are populated once and do not change afterward.
        CorpusVersionKey = corpusVersionKey;
        CorpusContentHash = corpusContentHash;
        NormalizationRuleProbeDigest = normalizationRuleProbeDigest;
        DocumentCount = documentCount;
        AverageLength = averageLength;
        DocumentNormalizationCallsOnBuild = documentNormalizationCallsOnBuild;
        ProbeNormalizationCallsOnBuild = probeNormalizationCallsOnBuild;
        _documents = documents;
        _documentFrequency = documentFrequency;
    }

    // Complete corpus version identity: the rule name, rule probe, and content
    // fingerprint in one string. The identity is content-based, not sequential: a snapshot
    // computed from different material gets a different key automatically, without a revision counter.
    // Why there is no revision counter here. In the product, statistics are built in exactly one
    // place, during training, alongside writing examples to memory, and are not published
    // separately. A counter in this setup would always equal one: a
    // constant number pretending to be a counter. The copy of the logic in experiment one hundred fifteen
    // maintained a counter because it simulated repeated rebuilds of the same
    // material; the product does not perform them.
    internal string CorpusVersionKey { get; }

    // Fingerprint of actual corpus content: the identity, text, output presence, and
    // textual output form of every document, in a fixed order determined by identity comparison.
    // An equal NUMBER of documents cannot fool this fingerprint.
    internal string CorpusContentHash { get; }

    // Fingerprint of the text normalization rule's behavior on constant probes.
    // The boundary of this probe is stated explicitly: it proves rule agreement only on the
    // probes themselves. A rule that changed only for words absent from the probes is not
    // caught by this probe; only rechecking the entire corpus could catch that, which is exactly
    // the work the snapshot eliminates.
    internal string NormalizationRuleProbeDigest { get; }

    // Number of documents in this corpus version.
    internal int DocumentCount { get; }

    // Average document length in words. The expression repeats the old code exactly to
    // produce the same number: sum word frequencies for each document without a lower bound,
    // then average, then apply a lower bound of one.
    internal double AverageLength { get; }

    // One-time preparation cost, stated as a separate quantity: how many documents were
    // stemmed while building the snapshot. Exactly once per document over the lifetime of this
    // corpus version. A warm query performs no corpus stemming at all.
    internal int DocumentNormalizationCallsOnBuild { get; }

    // Second part of the same one-time cost: how many rule probes were stemmed.
    internal int ProbeNormalizationCallsOnBuild { get; }

    // The text stemming rule, with a single owner for both consumers:
    // snapshot construction and parsing the query itself. A single owner ensures
    // that statistics and queries are parsed under the same rules.
    internal static Dictionary<string, int> Tokenize(string text)
    {
        // Words are accumulated with repetitions: scoring needs frequency, not just presence.
        var tokens = new Dictionary<string, int>(StringComparer.Ordinal);
        // Stemming uses the same parser from project 23 as the training vectors.
        foreach (var token in TrainingVectorBuilder.NormalizeRoots(text).Where(token => token.Length >= MinimumTokenLength))
        {
            // A repeated word increments its frequency; the first occurrence creates an entry.
            tokens[token] = tokens.TryGetValue(token, out var count) ? count + 1 : 1;
        }

        // The completed word frequencies for one text.
        return tokens;
    }

    // Lesson output description for the content fingerprint: the sole owner of this
    // decision for both product paths, building the snapshot during training and describing
    // current memory to verify the snapshot's provenance.
    //
    // The three cases receive three DIFFERENT descriptions, which is the fix itself:
    //   no output at all                           -> no presence, no form;
    //   an explicitly specified empty-string output -> present, empty form;
    //   output whose textual form returned nothing -> present, no form.
    // The first and third cases differ in the output-presence field; the second and third differ in
    // the textual-form field. Previously, all three yielded one empty string, and two different
    // trained corpora received one fingerprint.
    //
    // An explicit boundary for future readers: when an output's conversion to a
    // string returns its type name, the fingerprint sees that name, and replacing the output
    // with another object of the same type goes unnoticed. Today, both product paths
    // of this unit return a string, whose textual form is the string itself.
    internal static LessonOutputDescription DescribeOutput<TOutput>(TOutput output)
        => output is null
            // No output at all: refusal is not needed here, but a distinguishable description is.
            ? LessonOutputDescription.AbsentOutput
            // The output exists; its textual form may itself be absent, and this
            // is the third case, distinguished by the output-presence field.
            : new LessonOutputDescription(true, Convert.ToString(output, CultureInfo.InvariantCulture));

    // Build the snapshot ONCE per corpus version: each document is stemmed exactly once.
    internal static OperationResult<LexicalCorpusStatistics> Build(IReadOnlyList<LexicalCorpusDocument> documents)
    {
        // An empty corpus is rejected through the shared envelope: it has no average length.
        if (documents is null || documents.Count == 0)
            return OperationResult<LexicalCorpusStatistics>.Fail("Corpus statistics require at least one document.", EmptyCorpusErrorCode);

        // Normalized documents keyed by memory row identity.
        var byId = new Dictionary<string, LexicalDocumentStatistics>(StringComparer.Ordinal);
        // Document frequency by word.
        var documentFrequency = new Dictionary<string, int>(StringComparer.Ordinal);
        // Document lengths without a lower bound: the old code computed the average from these.
        var rawLengths = new List<int>(documents.Count);
        // Counter of actual document stemming calls. The one-time cost is
        // measured rather than restated as the input size; otherwise the field could one day claim
        // work that did not happen.
        var documentNormalizationCalls = 0;

        foreach (var document in documents)
        {
            // Reject an ambiguous corpus: two documents with the same identity would make
            // statistics depend on iteration order.
            if (document is null || string.IsNullOrEmpty(document.ExampleId) || byId.ContainsKey(document.ExampleId))
                return OperationResult<LexicalCorpusStatistics>.Fail("Corpus documents require unique identifiers.", DuplicateDocumentErrorCode);

            // One stemming call per document over the lifetime of this corpus version.
            var tokens = Tokenize(document.Text ?? string.Empty);
            // Stemming occurred, and the one-time cost counter recorded it.
            documentNormalizationCalls++;
            // Sum of the document's word frequencies: the same quantity previously used in the average.
            var rawLength = tokens.Values.Sum();
            // Document length for scoring itself reproduces the previous lower bound of one.
            byId[document.ExampleId] = new LexicalDocumentStatistics(tokens, Math.Max(1, rawLength));
            // The average uses the quantity without a lower bound, exactly as in the old expression.
            rawLengths.Add(rawLength);

            foreach (var token in tokens.Keys)
            {
                // A word is counted once per document, however many times the document contains it.
                documentFrequency[token] = documentFrequency.TryGetValue(token, out var seen) ? seen + 1 : 1;
            }
        }

        // The average over integers is computed exactly: an integer sum followed by one division,
        // so the value does not depend on document iteration order.
        var averageLength = Math.Max(1.0, rawLengths.DefaultIfEmpty(1).Average());
        // The text normalization rule probe is computed once per snapshot and reports
        // how many normalization calls it needed.
        var probe = ComputeNormalizationRuleProbe();
        // The content fingerprint is computed from the material itself, not a declared count.
        var contentHash = ComputeContentHash(documents);

        // The completed snapshot of one corpus version.
        return OperationResult<LexicalCorpusStatistics>.Ok(new LexicalCorpusStatistics(
            ComposeVersionKey(probe.Digest, contentHash),
            contentHash,
            probe.Digest,
            documents.Count,
            averageLength,
            documentNormalizationCalls,
            probe.NormalizationCalls,
            byId,
            documentFrequency));
    }

    // Provenance check: does this snapshot belong to the presented corpus?
    //
    // The fingerprint is recomputed from the actual material BEFORE using the snapshot;
    // a declared fingerprint is insufficient. The check accesses neither the model nor
    // the nearest-vector index: its only input is the documents themselves, so a foreign
    // or stale snapshot is rejected without a single model access.
    internal OperationResult<LexicalCorpusStatistics> RequireBelongsTo(IReadOnlyList<LexicalCorpusDocument> documents)
    {
        // An empty corpus cannot own statistics.
        if (documents is null || documents.Count == 0)
            return OperationResult<LexicalCorpusStatistics>.Fail("Corpus statistics require at least one document.", EmptyCorpusErrorCode);

        // Why the rule name and its probe are NOT checked here, although they are part of the snapshot
        // identity. The text normalization rule is a pure static function without mutable
        // state, and the snapshot is neither persisted nor retained beyond the process. Within one
        // process, both the name and probe are constant, so such a check would
        // compare a value with itself: a check that cannot fail is not a genuine
        // check. The rule identity remains in the corpus version key so that a
        // future persisted snapshot could be rejected on that basis; the effective check here
        // is the content fingerprint.
        // The main check: the content fingerprint of the presented corpus, computed anew.
        if (!string.Equals(CorpusContentHash, ComputeContentHash(documents), StringComparison.Ordinal))
            return OperationResult<LexicalCorpusStatistics>.Fail("Corpus statistics belong to another corpus version.", ContentMismatchErrorCode);

        // The snapshot belongs to this corpus and can be reused.
        return OperationResult<LexicalCorpusStatistics>.Ok(this);
    }

    // Statistics for one document by its identity.
    // A missing document is reported by a flag, not an exception: the old scoring returned
    // zero for an unknown document, and the caller preserves that behavior.
    internal bool TryGetDocument(string exampleId, out LexicalDocumentStatistics document)
        => _documents.TryGetValue(exampleId ?? string.Empty, out document);

    // Document frequency by word. Words absent from the corpus yield zero documents,
    // exactly as the previous recomputation over the entire corpus did.
    internal int GetDocumentFrequency(string token)
        => _documentFrequency.TryGetValue(token ?? string.Empty, out var known) ? known : 0;

    // Assemble the complete corpus version identity from the text normalization rule name, field
    // ENCODING rule version, rule probe, and content fingerprint.
    //
    // The encoding version is a separate part of the identity: changing the encoding rule
    // changes the fingerprint without changing any document, and without this value, that change
    // would look like a change in corpus content.
    //
    // An explicit boundary of this concatenation for future readers. Identity components
    // are joined with a colon WITHOUT escaping, the same approach deemed defective in the content
    // fingerprint. It is safe here for exactly one reason: none of the
    // four components can contain a colon. The text normalization rule name and encoding
    // rule version are constants in this file and the adjacent one; both fingerprints are lowercase
    // hexadecimal strings. Once any component can contain a colon, for example
    // a compound rule name or a component supplied externally, the concatenation will become
    // ambiguous and must be converted to the same unambiguous encoding. This is
    // a warning, not a fix: there is no collision here today.
    private static string ComposeVersionKey(string probeDigest, string contentHash)
        => string.Concat(
            PreprocessingVersion,                        // Name of the text stemming rule.
            ":",                                         // Separator between identity components.
            UnambiguousFieldEncoding.EncodingVersion,     // Field encoding rule version.
            ":",                                         // Separator between identity components.
            probeDigest,                                 // Fingerprint of the rule's behavior on probes.
            ":",                                         // Separator between identity components.
            contentHash);                                // Fingerprint of actual content.

    // Corpus content fingerprint: the document count, followed for each document by its
    // identity, text, output PRESENCE, and textual output form as four separate
    // unambiguously encoded fields, each with its byte length declared before
    // its bytes. There are no fixed separators in this stream: they were precisely
    // the defect fixed by the previous repair section, because a separator inside
    // a value shifted field boundaries.
    //
    // The field order for one document is fixed here and only here:
    //   1) memory row identity;
    //   2) document text;
    //   3) output presence;
    //   4) textual output form.
    // Presence comes BEFORE textual form because it answers a different question: "does an
    // output exist at all," not "what does it look like." It has its own field rather than a marker prepended to text:
    // a prepended marker would create a second encoding owner, and lesson text starting with
    // the same marker would break it.
    //
    // Iteration order is determined by identity comparison, not memory order. The reason: no
    // quantity in this snapshot depends on order; average length is computed over integers
    // and is therefore exact in any order, while document frequencies and lengths are tied to
    // identities. A fixed order therefore keeps the fingerprint equally strict about content
    // substitution while removing dependence on the internal iteration order of the memory
    // dictionary. This is an explicit difference from the copy of the logic in experiment one hundred fifteen, where material
    // was collected in memory order.
    private static string ComputeContentHash(IReadOnlyList<LexicalCorpusDocument> documents)
    {
        // Fingerprint stream: the encoding rule version and stream purpose are written immediately.
        var writer = new UnambiguousFieldEncoding.Writer(ContentDigestPurpose);
        // The document count is part of the stream: a three-document corpus cannot produce the same
        // stream as a two-document corpus, even if the remaining bytes happen to match.
        writer.WriteCount(documents.Count);
        foreach (var document in documents.OrderBy(document => document?.ExampleId ?? string.Empty, StringComparer.Ordinal))
        {
            // The output description is obtained once: a missing document has none at all,
            // which is the third, outermost case of absence.
            var output = document?.OutputDescription;
            // A missing document and a missing field are written with their own marker, not an
            // empty string: "field absent" and "field empty" are different content, and merging them
            // means silently treating two different corpora as one.
            writer.WriteField(document?.ExampleId)          // Memory row identity.
                  .WriteField(document?.Text)               // Document text.
                  .WriteField(DescribeOutputPresence(output)) // Output presence has its own field.
                  .WriteField(output?.TextForm);            // Textual form of the lesson output.
        }

        // The fingerprint is computed once over the entire accumulated stream.
        return writer.Digest();
    }

    // Lesson output presence as the value of a separate stream field. Three degrees
    // of absence receive three different values of this field and therefore do not merge:
    //   no document at all: the field is absent, and the encoding rule itself supplies its marker;
    //   a document with no output: the "output absent" value;
    //   a document with an output: the "output present" value, while its form is described
    //   by the next stream field.
    private static string? DescribeOutputPresence(LessonOutputDescription? output)
        => output is null
            // No document: it has no output description either, and the entire field is absent.
            ? null
            // Output present or absent: each has its own constant value, with its length declared.
            : output.Value.OutputIsPresent ? PresentOutputMarker : AbsentOutputMarker;

    // Fingerprint of the text normalization rule's behavior on constant probes and the actual
    // number of normalization calls it took. The count is returned alongside the fingerprint so that
    // the second part of the one-time cost is also measured rather than assumed.
    private static (string Digest, int NormalizationCalls) ComputeNormalizationRuleProbe()
    {
        // The probe fingerprint stream is built using the same single encoding rule as the
        // content stream: one rule for both streams, so a defect cannot be fixed in
        // one place and left in the other.
        var writer = new UnambiguousFieldEncoding.Writer(ProbeDigestPurpose);
        // The probe count is part of the stream.
        writer.WriteCount(NormalizationRuleProbes.Length);
        // Counter of actual probe stemming calls.
        var normalizationCalls = 0;
        foreach (var probe in NormalizationRuleProbes)
        {
            // The probe is stemmed using the same single rule as the documents.
            var tokens = Tokenize(probe);
            // Probe stemming occurred.
            normalizationCalls++;
            // The number of words found in the probe is declared before the words themselves.
            writer.WriteCount(tokens.Count);
            // Word order within a probe is determined by string comparison, not dictionary iteration:
            // otherwise the fingerprint would depend on the dictionary's internal order.
            foreach (var token in tokens.Keys.OrderBy(token => token, StringComparer.Ordinal))
            {
                writer.WriteField(token)                  // The probe word itself.
                      .WriteCount(tokens[token]);          // Its frequency in this probe.
            }
        }

        // Fingerprint of the rule's behavior on these probes and the cost of obtaining it.
        return (writer.Digest(), normalizationCalls);
    }
}
