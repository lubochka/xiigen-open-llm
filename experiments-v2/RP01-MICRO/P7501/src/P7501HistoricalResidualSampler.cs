// Arm A of the experiment "the choice of the sign of the result" (the card about the remainder of the protective
// return of the sampler, number 75, subcase 75.1, passport P75-PRIMARY-01):
// AN EXPLICIT HISTORICAL ABLATION.
//
// IMPORTANT FOR THE READER. The present product does NOT suffer from this defect: it is corrected
// by three commits, 9a199e5bd60 and 563e9b7f96d (28.10.2026) and e9e491d009b
// (29.10.2026, "The token sampler no longer gives a dropped candidate in the upper
// tail"). The file below reproduces ONLY IN THIS EXPERIMENTAL COPY
// the behaviour that was in the product BEFORE commit e9e491d009b. The product code does not
// change and is not replaced by the old one: the historical behaviour lives only here.
//
// Where the body of the historical sampling is taken from: verbatim from
//   git show e9e491d009b^:09.Inference/Sampler.cs
// the method MultinomialSample. It is checked that between e9e491d009b^ and the present HEAD
// the file Sampler.cs differs by EXACTLY ONE section, and this section is entirely
// inside MultinomialSample. Therefore the cut-offs by the temperature, by the number
// of candidates and by the sum of probabilities are literally the same in the two arms.
//
// The only factor of the experiment is the remainder of the protective return and the stretching of the random value
// to the actual total mass inseparably linked with it:
//   arm A (historically): r = random.NextDouble();                 the return of n-1
//   arm B (the present product): r = random.NextDouble() * mass;      the return of the last positive one
// Without the stretching the remainder is unreachable, so these two lines make one
// factor and not two.
//
// The condition "r < acc" inside the loop is THE SAME in the two arms and does not change: the edge
// case of a zero random value belongs to another setup and is closed
// by a separate commit 9a199e5bd60 even before the historical starting point.

using TensorCore.Core; // The tensors and the core of operations: the same as in the product.

namespace P7501Experiment.Historical;

/// <summary>
/// The historical arm A and the preparation of the distribution common to the two arms.
/// The preparation of the distribution is not a factor: it is the same in both arms and is moved
/// here only because the product cut-offs are declared private and
/// are unreachable even for the bridge. The lines below are a verbatim extract of the product
/// file 09.Inference/Sampler.cs.
/// </summary>
public static class P7501HistoricalResidualSampler
{
    /// <summary>
    /// The ready distribution of the probabilities of the candidates, exactly the one that
    /// the product Sample passes into the multinomial sampling. An extract
    /// of the product lines 28..46 of the file 09.Inference/Sampler.cs.
    /// </summary>
    public static Tensor Distribution(Tensor logits, float temperature, int topK, float topP)
    {
        if (temperature <= 0f)
            throw new InvalidOperationException("P7501_DISTRIBUTION_REQUIRES_POSITIVE_TEMPERATURE");

        // Apply temperature: divide the logits by the temperature
        var scaled = TensorOps.Scale(logits, 1f / temperature);

        Tensor probs; // Candidate probability distribution from which the random choice is made.
        if (topK > 0 && topP < 1.0f)
        {
            // Both constraints are set. First retain only the k best candidates,
            // keeping them as logits rather than ready-made probabilities: the second rule
            // must compute cumulative probability over this shortened list.
            var keptByCandidateCount = TopKMask(scaled, topK);
            // Probability-sum filtering now operates on masked logits and
            // performs renormalization itself. Previously, this rule was silently lost when k was set.
            probs = TopPFilter(keptByCandidateCount, topP);
        }
        else if (topK > 0)
            probs = TopKFilter(scaled, topK); // Only the candidate count is set: behavior is unchanged.
        else if (topP < 1.0f)
            probs = TopPFilter(scaled, topP); // Only cumulative probability is set: behavior is unchanged.
        else
            probs = TensorOps.Softmax(scaled, dim: -1); // No constraints: behavior is unchanged.

        return probs;
    }

    /// <summary>
    /// The full historical path of giving out a token: the common preparation of the distribution plus
    /// the historical remainder of the protective return. By this function arm A
    /// is substituted into the real product text generator.
    /// </summary>
    public static int HistoricalSample(
        Tensor logits, Random random, float temperature, int topK, float topP)
        => HistoricalMultinomialSample(Distribution(logits, temperature, topK, topP), random);

    /// <summary>
    /// THE HISTORICAL multinomial sampling: the verbatim body of the method
    /// MultinomialSample from the state of the product at e9e491d009b^. The random
    /// value is NOT stretched by the actual total mass, and the protective return
    /// gives the last NUMBER OF THE VOCABULARY and not the last candidate with a positive
    /// probability. The historical code did not reject an empty support.
    /// </summary>
    public static int HistoricalMultinomialSample(Tensor probs, Random random)
    {
        ArgumentNullException.ThrowIfNull(probs);
        ArgumentNullException.ThrowIfNull(random);

        double r   = random.NextDouble();
        double acc = 0;
        for (int i = 0; i < probs.Shape.TotalElements; i++)
        {
            acc += probs.Data[i];
            // This token's interval extends from the previous cumulative sum to the new one,
            // excluding the right endpoint: only a strict comparison prevents
            // a zero random value from selecting a zero-probability token whose
            // cumulative sum has not advanced yet.
            if (r < acc) return i;
        }
        return probs.Shape.TotalElements - 1;
    }

    // ── A verbatim extract of the private product cut-offs ──────────────────────
    // Below three methods are copied from 09.Inference/Sampler.cs without a single
    // change of meaning. They are the same in both arms and are NOT a factor.
    // They had to be extracted only because of the modifier private: the bridge to the internal
    // entry points does not reach them. The byte faithfulness of this extract is checked by the experiment
    // itself: arm B at the consumer is executed by the FULL product Sample, and its
    // output number is compared with the direct arm B, which goes through this extract.

    // Top-K filter: keep only the k most probable tokens.
    // This is the same candidate-count mask followed by softmax. The mask is separate
    // so it can be passed to probability-sum filtering without intermediate
    // renormalization; behavior for "k only" and "p only" is unchanged.
    private static Tensor TopKFilter(Tensor logits, int k)
        => TensorOps.Softmax(TopKMask(logits, k), dim: -1);

    // Candidate-count mask: set values outside the best k to negative infinity and return logits.
    private static Tensor TopKMask(Tensor logits, int k)
    {
        int n = logits.Shape.TotalElements; // Total number of candidates in the vocabulary.
        k = Math.Min(k, n); // Cannot retain more candidates than the vocabulary contains.

        // Find the k-th largest element via a partial sort
        var sorted    = logits.Data.OrderByDescending(v => v).Take(k).ToArray(); // The k largest values in descending order.
        float threshold = sorted[^1]; // smallest of the top-k

        var filtered = new float[n]; // Logits after candidate-count filtering.
        for (int i = 0; i < n; i++)
            // The comparison is non-strict: ties at the boundary retain more than k candidates,
            // and this previous selection behavior is preserved unchanged.
            filtered[i] = logits.Data[i] >= threshold ? logits.Data[i] : float.NegativeInfinity;

        return new Tensor(filtered, logits.Shape); // Returns logits specifically, not probabilities.
    }

    // Top-P (nucleus) filter: take tokens while the cumulative probability < p
    private static Tensor TopPFilter(Tensor logits, float p)
    {
        int n = logits.Shape.TotalElements;

        // Sort in descending order
        var (sortedVals, sortedIdx) = TensorOps.SortDescending(logits);

        // Softmax of the sorted values → cumulative sum
        var sortedProbs = TensorOps.Softmax(sortedVals, dim: -1);
        var cumProbs    = TensorOps.CumSum(sortedProbs, dim: 0);

        // Mask the tokens outside the nucleus
        // Shift the mask right to include the first token that exceeded p
        var filtered = new float[n];
        for (int i = 0; i < n; i++)
        {
            float cumPrev = i == 0 ? 0f : cumProbs.Data[i - 1];
            int   origIdx = (int)sortedIdx.Data[i];
            filtered[origIdx] = cumPrev < p ? logits.Data[origIdx] : float.NegativeInfinity;
        }

        // At least one token must remain (the first is the most probable)
        int topIdx = (int)sortedIdx.Data[0];
        if (float.IsNegativeInfinity(filtered[topIdx]))
            filtered[topIdx] = logits.Data[topIdx];

        return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1);
    }
}
