// A narrow adapter to the product protection of the exam from copying.
//
// Why it is needed. The product decision about admitting a check row to the exam
// is made by two private methods of the launcher of batch 029 of the translation domain
// (the file 27.TranslationDomain/TranslationBatch029Runner.cs):
//
//   lines 351-379  BuildTrainHeldOutOverlapError: an exact duplicate of a lesson;
//   lines 387-418  FindSimilarityContamination: a near-duplicate by words,
//                   the deciding comparison at line 413: closest.Similarity > threshold;
//   lines 429-435  TokenizeForSimilarity: the split into words;
//   lines 437-445  Jaccard: the share of common words;
//   lines 381-385  NormalizeForOverlap: the key of an exact match.
//
// Both methods of the decision are declared private static, so they cannot be called
// from outside. Therefore the adapter does exactly two things and not one more:
//
//   1) it takes THE NUMBER of the similarity ITSELF from the product. The product public method
//      TranslationStructuredBatchBuilder.ComputeTokenOverlap (lines 194-195)
//      equals JaccardTokenSimilarity(TokenSetForSimilarity(a), TokenSetForSimilarity(b)),
//      and this pair (lines 241-256) matches character by character the private pair
//      TokenizeForSimilarity/Jaccard of the launcher. There is no retelling of the measure here.
//   2) it retells THE DECISION ITSELF by one line: the greatest similarity
//      with all training rows is taken and compared as strictly "greater than the threshold".
//      This is an honest retelling of a private predicate and not a call of it, and it is
//      named exactly so in the report.
//
// Separately an INDEPENDENT own measure of similarity lies here (IndependentJaccard).
// It does not call the product method and is needed only as an oracle: its values
// are compared with the product ones so that the number 0.75 is not taken from the code on trust.
//
// The product code is not changed by this file: it is only read and called.

using TranslationDomain;

namespace P6601Experiment;

// The outcome of admitting one check row to the exam.
public sealed record ExamAdmission(
    string RowId,
    string Source,
    // The greatest similarity with the training rows computed by the product measure.
    double MaxOverlapProduct,
    // The same value computed by the independent measure of this experiment (the oracle).
    double MaxOverlapIndependent,
    // The training row with which the similarity turned out to be the greatest.
    string NearestTrainId,
    // An exact duplicate of a lesson: the keys of an exact match are equal.
    bool ExactDuplicateOfTrain,
    string? ExactDuplicateTrainId,
    // The mark of a near-duplicate: the greatest similarity is strictly greater than the threshold.
    bool SimilarityContaminated,
    // What would be with the threshold "not less" and not "strictly greater".
    bool WouldBeContaminatedAtGreaterOrEqual,
    double Threshold,
    string Explanation);

public static class ExamAdmissionSeam
{
    // The threshold is the product one: TranslationBatch029Runner.cs line 120 passes 0.70
    // into FindSimilarityContamination.
    public const double ExamThreshold = 0.70;

    // The training threshold differs by the comparison: TranslationStructuredBatchBuilder
    // .FilterByTrainingHistoryUniqueness line 233 drops a row at
    // "not less than 0.70", and the exam excludes it at "strictly greater than 0.70".
    public const double TrainThreshold = 0.70;

    // The evaluation of one check row against all training rows.
    public static ExamAdmission Evaluate(
        string rowId,
        string source,
        IReadOnlyList<(string Id, string Source)> trainRows)
    {
        // An exact duplicate: the key of an exact match matched a training one.
        // A retelling of NormalizeForOverlap, lines 381-385 of the launcher.
        var sourceKey = NormalizeForOverlap(source);
        var exactTrain = trainRows
            .FirstOrDefault(train => string.Equals(
                NormalizeForOverlap(train.Source), sourceKey, StringComparison.Ordinal));
        var isExact = exactTrain.Id is not null;

        // The similarity with all training rows: the number is taken from the product.
        var scored = trainRows
            .Select(train => (
                train.Id,
                Product: TranslationStructuredBatchBuilder.ComputeTokenOverlap(source, train.Source),
                Independent: IndependentJaccard(source, train.Source)))
            .OrderByDescending(row => row.Product)
            .ToArray();

        var nearest = scored[0];

        // The deciding comparison: a retelling of line 413 of the launcher, strictly greater.
        var contaminated = nearest.Product > ExamThreshold;
        var contaminatedAtGe = nearest.Product >= ExamThreshold;

        var explanation = isExact
            ? $"точный дубликат урока {exactTrain.Id}: ключи точного совпадения равны"
            : contaminated
                ? $"почти-дубликат: наибольшая похожесть {nearest.Product:F4} с уроком {nearest.Id} строго больше порога {ExamThreshold:F2}"
                : $"допущен: наибольшая похожесть {nearest.Product:F4} с уроком {nearest.Id} не превышает порог {ExamThreshold:F2}";

        return new ExamAdmission(
            RowId: rowId,
            Source: source,
            MaxOverlapProduct: nearest.Product,
            MaxOverlapIndependent: scored.Max(row => row.Independent),
            NearestTrainId: nearest.Id,
            ExactDuplicateOfTrain: isExact,
            ExactDuplicateTrainId: exactTrain.Id,
            SimilarityContaminated: contaminated,
            WouldBeContaminatedAtGreaterOrEqual: contaminatedAtGe,
            Threshold: ExamThreshold,
            Explanation: explanation);
    }

    // The key of an exact match: trimming the edges, lower case, squeezing the spaces.
    // Punctuation marks are NOT dropped here, the same as in the product.
    public static string NormalizeForOverlap(string value)
        => string.Join(" ", (value ?? string.Empty)
            .Trim()
            .ToLowerInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    // ── The independent oracle ───────────────────────────────────────────────────
    //
    // An own measure of the share of common words. The product method is NOT called from here: this is
    // the meaning of an oracle, to receive the number by another path and compare it with the product one.
    // The implementation is deliberately simple and direct: lists of words, then sets.
    public static double IndependentJaccard(string left, string right)
    {
        var a = IndependentTokens(left);
        var b = IndependentTokens(right);

        if (a.Count == 0 && b.Count == 0) return 1.0;

        var shared = 0;
        foreach (var token in a)
            if (b.Contains(token)) shared++;

        var union = a.Count + b.Count - shared;
        return union == 0 ? 0.0 : (double)shared / union;
    }

    // The words for the independent measure: lower case, the split by spaces,
    // only letters and digits are left of every word, empty ones are dropped,
    // repetitions are removed.
    public static SortedSet<string> IndependentTokens(string value)
    {
        var result = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var raw in (value ?? string.Empty).ToLowerInvariant()
                     .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var cleaned = new string(raw.Where(char.IsLetterOrDigit).ToArray());
            if (!string.IsNullOrWhiteSpace(cleaned)) result.Add(cleaned);
        }
        return result;
    }
}
