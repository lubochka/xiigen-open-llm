// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// The extracted training kernel of the experiment with the factorization of the directed co-occurrence matrix.
// The source is pinned: 34.Experiments/Experiments/E10SvdPmiEmbedding.cs,
// the Git fingerprint bc1d6b1733a615ce8c3b455867e2622fd0eabc29, the commit of the kernel 26332500f7.
// Carried over literally: lines 60–84 (the co-occurrence and the PPMI formula),
// 126–186 (the truncated factorization by the power method with the found part subtracted),
// 189–201 (the choice of the best candidate by the dot product).
//
// The differences of the laboratory copy from the source are exactly three, all in the signatures and not in the arithmetic:
//   1. the training row comes as a parameter and not from an external split of the corpus;
//   2. in the loop of components, with the flag on, the already computed right side is additionally saved:
//      target[j*rank+k] = v[j]*sqrtSigma, the only factor of the experiment;
//   3. the choice of the candidate accepts a separate array of the candidate's side.
// The constants of the vocabulary, the rank, the number of iterations, the seed Random(42), the order of candidates
// 0…499 and the original rule of the strict comparison dot > bestScore do not change.

namespace Experiments;

// The result of one training: both sides of the factorization, the intermediate matrix for diagnostics
// and honest counters of what was really trained.
public sealed class FactorFit
{
    // The left side U√Σ, rows of the vocabulary by rank. The original code reads it too.
    public required double[] Source { get; init; }

    // The right side V√Σ. It is filled only in the arm "change": the arm "control"
    // does not receive a free second array, otherwise the difference in memory would not be real.
    public double[]? Target { get; init; }

    // The directed PPMI matrix; it is needed only for diagnostics after training.
    public required double[] Ppmi { get; init; }

    // The singular values by components in the order they were found.
    public required double[] Sigma { get; init; }

    // How many pairs of neighbouring events entered the training.
    public required double TotalPairs { get; init; }

    // The sums over the rows and the columns: the proof that the transitions were really counted.
    public required double[] RowSums { get; init; }
    public required double[] ColSums { get; init; }
}

public static class E10FactorProbe
{
    // The constants of the source file, lines 22–24; the card forbids changing them.
    public const int VocabSize = 500;
    public const int SvdRank = 30;
    public const int PowerIters = 10;

    // Training on an already assigned row of events. keepTarget switches on the only factor.
    public static FactorFit FitForProbe(IReadOnlyList<int> train, bool keepTarget)
    {
        // ── the source, lines 60–73: the counters of the co-occurrence of neighbouring events ──
        var cooccur = new double[VocabSize * VocabSize];
        var rowSums = new double[VocabSize];
        var colSums = new double[VocabSize];
        double total = 0;

        for (int i = 0; i < train.Count - 1; i++)
        {
            int a = train[i], b = train[i + 1];
            cooccur[a * VocabSize + b]++;
            rowSums[a]++;
            colSums[b]++;
            total++;
        }

        // ── the source, lines 75–84: the positive mutual information ──
        var ppmi = new double[VocabSize * VocabSize];
        for (int a = 0; a < VocabSize; a++)
        for (int b = 0; b < VocabSize; b++)
        {
            double cnt = cooccur[a * VocabSize + b];
            if (cnt <= 0 || rowSums[a] <= 0 || colSums[b] <= 0) continue;
            double pmi = Math.Log2((cnt / total) / ((rowSums[a] / total) * (colSums[b] / total)));
            ppmi[a * VocabSize + b] = Math.Max(0, pmi);
        }

        var (source, target, sigma) = TruncatedSvd(ppmi, VocabSize, VocabSize, SvdRank, keepTarget);

        return new FactorFit
        {
            Source = source,
            Target = target,
            Ppmi = ppmi,
            Sigma = sigma,
            TotalPairs = total,
            RowSums = rowSums,
            ColSums = colSums,
        };
    }

    // ── the source, lines 126–186: the truncated factorization by the power method ──
    // The only addition is filling the right side when it is requested.
    private static (double[] Source, double[]? Target, double[] Sigma) TruncatedSvd(
        double[] A, int rows, int cols, int rank, bool keepTarget)
    {
        var rng = new Random(42);
        var U = new double[rows * rank];                     // the left side: rows × rank
        var V = keepTarget ? new double[cols * rank] : null; // the right side only on request
        var sigmas = new double[rank];
        var work = (double[])A.Clone();                      // the working copy for subtracting the found part

        for (int k = 0; k < rank; k++)
        {
            // A random unit vector in the space of the columns.
            var v = new double[cols];
            double norm = 0;
            for (int j = 0; j < cols; j++) { v[j] = rng.NextDouble() - 0.5; norm += v[j] * v[j]; }
            norm = Math.Sqrt(Math.Max(norm, 1e-12));
            for (int j = 0; j < cols; j++) v[j] /= norm;

            // The power method: u = A×v, then v = Aᵀ×u, with a normalization at every step.
            var u = new double[rows];
            for (int iter = 0; iter < PowerIters; iter++)
            {
                for (int i = 0; i < rows; i++)
                {
                    double s = 0;
                    for (int j = 0; j < cols; j++) s += work[i * cols + j] * v[j];
                    u[i] = s;
                }
                double uNorm = 0; foreach (double x in u) uNorm += x * x;
                uNorm = Math.Sqrt(Math.Max(uNorm, 1e-12));
                for (int i = 0; i < rows; i++) u[i] /= uNorm;

                var vNew = new double[cols];
                for (int j = 0; j < cols; j++)
                {
                    double s = 0;
                    for (int i = 0; i < rows; i++) s += work[i * cols + j] * u[i];
                    vNew[j] = s;
                }
                double vNorm = 0; foreach (double x in vNew) vNorm += x * x;
                vNorm = Math.Sqrt(Math.Max(vNorm, 1e-12));
                for (int j = 0; j < cols; j++) v[j] = vNew[j] / vNorm;
            }

            // sigma = uᵀ × A × v
            double sigma = 0;
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                    sigma += u[i] * work[i * cols + j] * v[j];
            sigma = Math.Abs(sigma);
            double sqrtSigma = Math.Sqrt(Math.Max(sigma, 0));
            sigmas[k] = sigma;

            // Saving the left side as in the source.
            for (int i = 0; i < rows; i++)
                U[i * rank + k] = u[i] * sqrtSigma;

            // The only factor of the experiment: save the already computed right side.
            if (V is not null)
                for (int j = 0; j < cols; j++)
                    V[j * rank + k] = v[j] * sqrtSigma;

            // Subtracting the found part.
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                    work[i * cols + j] -= sigma * u[i] * v[j];
        }

        return (U, V, sigmas);
    }

    // ── the source, lines 189–201: the best candidate by the dot product ──
    // A separate array of the candidate's side is added; the comparison rule is the former one.
    public static int ArgmaxDot(double[] query, double[] candidate, int cur, int vocab, int rank)
    {
        int best = 0;
        double bestScore = double.MinValue;
        for (int b = 0; b < vocab; b++)
        {
            double dot = 0;
            for (int k = 0; k < rank; k++)
                dot += query[cur * rank + k] * candidate[b * rank + k];
            if (dot > bestScore) { bestScore = dot; best = b; }
        }
        return best;
    }

    // The diagnostic dot product of one pair; outside the measured time.
    public static double Dot(double[] query, double[] candidate, int cur, int b, int rank)
    {
        double dot = 0;
        for (int k = 0; k < rank; k++)
            dot += query[cur * rank + k] * candidate[b * rank + k];
        return dot;
    }
}
