// Experiment one hundred and fifteen. The blind evaluator of answers and the independent checker
// of the origin of the statistics.
//
// BLINDNESS HERE IS A PROPERTY OF THE TYPE AND NOT A PROMISE.
// The record `BlindCase` PHYSICALLY does not contain the fields: the name of the arm, the name
// of the damage, the expected outcome, the version of the corpus, the policy of the cache. Therefore
// the evaluator cannot know which branch "must lose" even if it wanted to.
// The fingerprint of this file is recorded in the raw data of the experiment.
//
// The checker of the origin does not receive the name of the damage either: it is given
// an opaque identification of the receipt and the real corpus, and it itself recomputes
// everything that the receipt asserts.

using System.Security.Cryptography;
using System.Text;

namespace P11501Experiment;

// One case for the blind evaluation: an opaque key, the question, the actual answer
// of the mechanism and the reference. Nothing more is given to the evaluator.
public sealed record BlindCase(string OpaqueId, string Prompt, string Answer, string Gold);

// The verdict over one case.
public sealed record BlindVerdict(string OpaqueId, string Answer, string Gold, bool Exact, int AnswerLength);

// The summary of the blind evaluation.
public sealed record BlindSummary(int Total, int Correct, double Accuracy, BlindVerdict[] Verdicts);

public static class BlindEvaluator
{
    // The evaluation is strictly by a match of the whole answer with the reference. A search for a piece of text
    // inside the answer is forbidden: it accepts "approved" inside "not approved".
    public static BlindSummary Evaluate(IReadOnlyList<BlindCase> cases)
    {
        var verdicts = new BlindVerdict[cases.Count];
        int correct = 0;
        for (int i = 0; i < cases.Count; i++)
        {
            var item = cases[i];
            bool exact = string.Equals(item.Answer, item.Gold, StringComparison.Ordinal);
            if (exact) correct++;
            verdicts[i] = new BlindVerdict(item.OpaqueId, item.Answer, item.Gold, exact, item.Answer.Length);
        }

        return new BlindSummary(cases.Count, correct,
            cases.Count == 0 ? 0d : (double)correct / cases.Count, verdicts);
    }

    // The threshold of degeneration: how many rows of the panel A CONSTANT answerer closes
    // that always gives one and the same string. Any claim about the accuracy
    // is compared with this threshold and not with zero.
    public static (string BestConstant, int Rows, int Total, double Share) DegeneracyThreshold(
        IReadOnlyList<BlindCase> cases)
    {
        var candidates = cases.Select(c => c.Gold).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal);
        string best = "";
        int bestRows = -1;
        foreach (var candidate in candidates)
        {
            int rows = cases.Count(c => string.Equals(c.Gold, candidate, StringComparison.Ordinal));
            if (rows > bestRows)
            {
                bestRows = rows;
                best = candidate;
            }
        }

        return (best, Math.Max(0, bestRows), cases.Count,
            cases.Count == 0 ? 0d : (double)Math.Max(0, bestRows) / cases.Count);
    }

    public static string FileFingerprint(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    public static string TextFingerprint(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}

// The receipt of the cache: exactly what the store of the cache would keep about a version of the corpus.
// The fields are filled from a snapshot or are forged in the control copy.
public sealed record StatisticsReceipt(
    string ReceiptId,
    string DeclaredCorpusVersion,
    string DeclaredCorpusContentHash,
    string DeclaredTokenizerPayloadIdentity,
    string DeclaredPreprocessingVersion,
    int DeclaredSnapshotRevision,
    int DeclaredDocumentCount,
    double DeclaredAverageLength,
    Dictionary<string, int> DeclaredDocumentFrequency,
    Dictionary<string, int> DeclaredDocumentLengths);

// The verdict of the checker of the origin.
public sealed record LineageVerdict(
    string ReceiptId,
    bool Accepted,
    string[] Refusals,
    string RecomputedCorpusContentHash,
    int RecomputedDocumentCount,
    double RecomputedAverageLength,
    bool DocumentCountMatched,
    bool ContentHashMatched,
    bool DocumentFrequencyMatched);

public static class SnapshotLineageVerifier
{
    // An independent recomputation of the origin of the statistics.
    //
    // The checker does NOT trust the fields of the receipt: it brings to stems anew
    // the real corpus of the version that the receipt declared its own and compares
    // the fingerprint of the content, the number of documents, the average length and the document
    // frequency of every word.
    //
    // Why the number of documents is not enough: a lesson can be replaced by another text
    // without changing their number. Exactly this is caught by the fingerprint of the content and
    // the document frequency.
    public static LineageVerdict Verify(
        StatisticsReceipt receipt,
        IReadOnlyList<CorpusDocument> actualCorpus,
        string actualCorpusVersion,
        string actualTokenizerPayloadIdentity,
        double tolerance)
    {
        var refusals = new List<string>();
        var counter = new TokenizeCounter();

        // The recomputation is performed from the real corpus and not from the receipt being checked.
        var recomputed = CorpusStatisticsSnapshot.Build(
            actualCorpus,
            actualCorpusVersion,
            actualTokenizerPayloadIdentity,
            Bm25StatisticsCopy.PreprocessingVersion,
            snapshotRevision: receipt.DeclaredSnapshotRevision,
            counter);

        if (!string.Equals(receipt.DeclaredCorpusVersion, actualCorpusVersion, StringComparison.Ordinal))
            refusals.Add($"объявленная версия корпуса «{receipt.DeclaredCorpusVersion}» не совпадает с действующей «{actualCorpusVersion}»");

        bool contentHashMatched = string.Equals(receipt.DeclaredCorpusContentHash, recomputed.CorpusContentHash, StringComparison.Ordinal);
        if (!contentHashMatched)
            refusals.Add($"отпечаток содержимого корпуса в расписке ({Short(receipt.DeclaredCorpusContentHash)}) не совпадает с пересчитанным по настоящему корпусу ({Short(recomputed.CorpusContentHash)})");

        if (!string.Equals(receipt.DeclaredTokenizerPayloadIdentity, actualTokenizerPayloadIdentity, StringComparison.Ordinal))
            refusals.Add("опознание полезной нагрузки словаря кусочков слов в расписке не совпадает с действующим");

        if (!string.Equals(receipt.DeclaredPreprocessingVersion, Bm25StatisticsCopy.PreprocessingVersion, StringComparison.Ordinal))
            refusals.Add("версия правил приведения текста к корням в расписке не совпадает с действующей");

        bool documentCountMatched = receipt.DeclaredDocumentCount == recomputed.DocumentCount;
        if (!documentCountMatched)
            refusals.Add($"число документов в расписке ({receipt.DeclaredDocumentCount}) не совпадает с пересчитанным ({recomputed.DocumentCount})");

        if (Math.Abs(receipt.DeclaredAverageLength - recomputed.AverageLength) > tolerance)
            refusals.Add($"средняя длина документа в расписке ({receipt.DeclaredAverageLength}) не подтверждается пересчётом ({recomputed.AverageLength})");

        // The document frequency is compared in both directions: an extra word, a
        // missing word and a changed number of documents of a word.
        bool documentFrequencyMatched = true;
        foreach (var pair in recomputed.DocumentFrequency.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (!receipt.DeclaredDocumentFrequency.TryGetValue(pair.Key, out var declared))
            {
                documentFrequencyMatched = false;
                refusals.Add($"в расписке нет частоты документов для слова «{pair.Key}», а в настоящем корпусе она равна {pair.Value}");
                continue;
            }

            if (declared != pair.Value)
            {
                documentFrequencyMatched = false;
                refusals.Add($"частота документов слова «{pair.Key}» в расписке ({declared}) не подтверждается пересчётом ({pair.Value})");
            }
        }

        foreach (var pair in receipt.DeclaredDocumentFrequency.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (!recomputed.DocumentFrequency.ContainsKey(pair.Key))
            {
                documentFrequencyMatched = false;
                refusals.Add($"расписка объявляет частоту документов для слова «{pair.Key}», которого в настоящем корпусе нет");
            }
        }

        // The lengths of the documents are compared by the identification of the document.
        foreach (var pair in recomputed.DocumentLengths.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (!receipt.DeclaredDocumentLengths.TryGetValue(pair.Key, out var declared))
            {
                refusals.Add($"в расписке нет длины документа «{pair.Key}»");
                continue;
            }

            if (declared != pair.Value)
                refusals.Add($"длина документа «{pair.Key}» в расписке ({declared}) не подтверждается пересчётом ({pair.Value})");
        }

        return new LineageVerdict(
            receipt.ReceiptId,
            refusals.Count == 0,
            refusals.ToArray(),
            recomputed.CorpusContentHash,
            recomputed.DocumentCount,
            recomputed.AverageLength,
            documentCountMatched,
            contentHashMatched,
            documentFrequencyMatched);
    }

    // A receipt built from an honest snapshot.
    public static StatisticsReceipt FromSnapshot(string receiptId, CorpusStatisticsSnapshot snapshot)
        => new(
            receiptId,
            snapshot.CorpusVersion,
            snapshot.CorpusContentHash,
            snapshot.TokenizerPayloadIdentity,
            snapshot.PreprocessingVersion,
            snapshot.SnapshotRevision,
            snapshot.DocumentCount,
            snapshot.AverageLength,
            new Dictionary<string, int>(snapshot.DocumentFrequency, StringComparer.Ordinal),
            new Dictionary<string, int>(snapshot.DocumentLengths, StringComparer.Ordinal));

    // The control copy of the receipt: the declared version of the corpus is NEW, and
    // the statistics and the fingerprint of the content are taken from THE FORMER snapshot.
    // The name of this copy is not passed to the checker: it receives only
    // an opaque identification of the receipt.
    public static StatisticsReceipt WithStatisticsOfAnotherVersion(
        string receiptId,
        CorpusStatisticsSnapshot newerSnapshot,
        CorpusStatisticsSnapshot olderSnapshot)
        => new(
            receiptId,
            newerSnapshot.CorpusVersion,
            olderSnapshot.CorpusContentHash,
            newerSnapshot.TokenizerPayloadIdentity,
            newerSnapshot.PreprocessingVersion,
            newerSnapshot.SnapshotRevision,
            olderSnapshot.DocumentCount,
            olderSnapshot.AverageLength,
            new Dictionary<string, int>(olderSnapshot.DocumentFrequency, StringComparer.Ordinal),
            new Dictionary<string, int>(olderSnapshot.DocumentLengths, StringComparer.Ordinal));

    private static string Short(string hash)
        => hash.Length <= 12 ? hash : hash[..12];
}
