// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// AN EXPERIMENTAL COPY OF ARM B, the learned memory of labelled examples
// (five nearest neighbours, the Euclidean distance over seven features).
//
// The source:                  35.ExperimentsV2/Experiments/E40TrustScorerV2.cs
// The date of copying:         29.10.2026
// SHA256 of the source:        792be64a4d5cdb0522317e591f17b94f878c121f36fd5d5a71c7378939016f81
// The fingerprint of the Git content: 15f44e63b1d0e443ac077a9c5c23e8888d2d0fb2
// The design snapshot of the passport 6e58d068db: it matches byte for byte.
//
// COPIED LINE BY LINE WITHOUT A CHANGE OF THE COMPUTATION:
//   the numbers of the classes LOW/MEDIUM/HIGH and their names (lines 16-20 of the original);
//   the record of the features of a source SourceFeatures (lines 22-29);
//   the conversion of the features into a seven-dimensional vector ToVector (lines 102-111);
//   the Euclidean distance EuclideanDist (lines 113-114);
//   the expression of the vote of the five nearest (lines 57-63), copied
//   character by character together with the order of the calls OrderBy -> Take(5) ->
//   GroupBy -> OrderByDescending -> First().Key.
//
// THE ONLY DIFFERENCE FROM THE ORIGINAL AND THE REASON. In the original the list of labelled
// vectors trainVecs is built INSIDE the method Run anew at every run from
// the training share of a randomly generated set (line 54). Here the same
// list is moved into the field _memory, which is filled with lessons through Train and
// then is read by the ordinary consumer Predict. So the observable state
// "before the lessons / after the lessons" appears, which the contract of the experiment requires:
// writer -> changed state -> ordinary consumer. The arithmetic
// of the distance, the selection of the five nearest, the count of the votes and the tie rule
// are not changed at that by a single character.
//
// NOT CARRIED OVER AND WHY: the method Run as a whole, the generation of one hundred examples from
// fourteen templates by a random number generator with the seed 42
// (GenerateExamples, lines 118-142), the stratified split StratifiedSplit,
// the reference rule "internal or official -> HIGH" (line 46) and
// the packing of ExperimentV2Result. The lessons and the exam of this experiment are assigned
// by the passport by name, so the generator of the set and the split are not needed; the rule
// of line 46 is the reference of ANOTHER historical run and not arm A
// assigned here.
//
// AN EMPTY MEMORY. The original does not provide for a call with an empty trainVecs:
// First() on an empty sequence throws an exception. The behaviour
// is kept as it is: exactly it is the honest "there is no trained unit yet".

namespace P3101Experiment;

// A line-by-line copy of the mechanism of evaluating trust by a memory of examples.
public sealed class E40TrustScorerV2Copy
{
    public const int LOW = 0;
    public const int MEDIUM = 1;
    public const int HIGH = 2;

    public static readonly string[] TrustNames = ["LOW", "MEDIUM", "HIGH"];

    public sealed record SourceFeatures(
        bool IsInternal,
        bool HasCIPassing,
        bool HasTests,
        int UpdateDaysAgo,
        int PopularityScore,
        bool IsOfficialDocs,
        bool DomainMatch);

    // The learned memory of examples: a pair "vector of features -> label of trust".
    private readonly List<(float[] Vec, int Trust)> _memory = [];

    public int MemoryCount => _memory.Count;

    public IReadOnlyList<(float[] Vec, int Trust)> Memory => _memory;

    // THE WRITER: one lesson adds one labelled profile to the memory.
    public void Train(SourceFeatures features, int trustLevel)
        => _memory.Add((ToVector(features), trustLevel));

    // THE ORDINARY CONSUMER: the vote of the five nearest, the expression of the original.
    public int Predict(SourceFeatures features)
    {
        float[] q = ToVector(features);
        int predicted = _memory
            .OrderBy(t => EuclideanDist(q, t.Vec))
            .Take(5)
            .GroupBy(t => t.Trust)
            .OrderByDescending(g => g.Count())
            .First().Key;
        return predicted;
    }

    // The diagnostics of the neighbours: the order and the distances are the same as in Predict, but
    // the result does not affect the answer and is not a consumer.
    public List<(int Index, double Distance, int Trust)> NeighboursForDiagnostics(SourceFeatures features)
    {
        float[] q = ToVector(features);
        return _memory
            .Select((t, i) => (Index: i, Distance: EuclideanDist(q, t.Vec), Trust: t.Trust))
            .OrderBy(t => t.Distance)
            .ToList();
    }

    public static float[] ToVector(SourceFeatures f) =>
    [
        f.IsInternal      ? 1f : 0f,
        f.HasCIPassing    ? 1f : 0f,
        f.HasTests        ? 1f : 0f,
        Math.Max(0, 1f - f.UpdateDaysAgo / 365f),
        f.PopularityScore / 3f,
        f.IsOfficialDocs  ? 1f : 0f,
        f.DomainMatch     ? 1f : 0f,
    ];

    public static double EuclideanDist(float[] a, float[] b)
        => Math.Sqrt(a.Zip(b).Sum(p => Math.Pow(p.First - p.Second, 2)));
}
