// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// AN EXPERIMENTAL COPY OF TWO PARTS OF THE MECHANISM: the assembly of the address of the cache memory and
// the reading of the fallback path by the pairs of neighbours.
//
// SOURCE 1:          35.ExperimentsV2/Infrastructure/PredicateCache.cs
// The date of copying: 30.10.2026
// SHA256 of the source: f369dda4bd0540dfea3af1016bd0df1a19337eb83753e3935ee78165c00b178b
// The fingerprint of the Git content: 5323f235b634878f2125148216f1009d837d997f
//
// SOURCE 2:          35.ExperimentsV2/Experiments/E30PredicateCache.cs
// The date of copying: 30.10.2026
// SHA256 of the source: 291784f0af4fce68ba67a53f44fc92533f4273d82f8dcf6f06a8ad8be568f00f
//
// ──────────────────────────────────────────────────────────────────────────
// WHAT IS COPIED LINE BY LINE
//
// 1. The assembly of the address, the body of `PredicateCache.BuildVector`, lines 33-42
//    of source 1. Carried over verbatim: the size of the array is exactly 22 places
//    (line 35), the dropping of a predicate outside the boundaries `p >= 0 && p < 22` (line 38),
//    the adding of one for every occurrence (line 38), the sum of the places
//    (line 39) and the division of every place by the sum when the sum is greater than zero
//    (line 40). The return of a zero vector on an empty input (line 37) is also
//    carried over.
//
// 2. The reading of the fallback path, two lines of the body of `E30PredicateCache.Run`,
//    lines 60-61 of source 2:
//        prediction = bigram.TryGetValue(p.Current, out var d) && d.Count > 0
//            ? d.MaxBy(kv => kv.Value).Key : -1;
//    Carried over verbatim, including the return of -1 as a mark of a refusal and the choice
//    of the largest counter `MaxBy` (at an equality of counters `MaxBy` in .NET
//    returns the FIRST key of the dictionary met, that is, the one recorded earlier).
//
// ──────────────────────────────────────────────────────────────────────────
// WHAT IS NOT CARRIED OVER AND WHY
//
// a) The code parser `LogicExtractor.Extract` (line 36 of source 1) and the envelope
//    `OperationResult<T>` around it (line 37). The card of the experiment directly
//    assigns the typed vocabulary of the set SEQ-CODE (0=NULL_CHECK,
//    1=RETURN, 2=LOAD, 3=SAVE, 4=CALL, 5=AWAIT) and sets the sequences
//    of predicates directly, without the texts of files. Therefore the input of the assembly of the address
//    receives an already ready sequence of the numbers of predicates and not a text.
//    The whole ARITHMETIC of the vector is not changed at that in a single character.
//
// b) The memory of the cache itself: the list field `_store`, the constructor with the threshold 0.85,
//    the writer `Add`, the consumer `Lookup`, the measure of proximity `CosineSim` and
//    the counter `StoreCount` are NOT copied at all. They are public, accept
//    an array of floating-point numbers of any length and are called by the experiment directly on
//    the real product object by a reference to the project. Copying them
//    would mean measuring a copy instead of the product.
//
// c) The writer of the fallback path `E30PredicateCache.BuildBigram` (lines 107-117
//    of source 2) is NOT copied: it is called through reflection on the real
//    product class. Only its reading side is copied, because
//    it is not moved into a separate method and cannot be called separately.
//
// d) The whole rest of `E30PredicateCache.Run`: the split of the set in the proportion
//    70/30, the count of the share of hits, the filling of `ExperimentV2Result`, the measurements
//    of time. It has no relation to the compared factor: the experiment sets its own
//    training and check files, its own panels and its own budget of calls.
//
// ──────────────────────────────────────────────────────────────────────────
// WHAT IS ADDED BY THE EXPERIMENT AND IS NOT IN THE PRODUCT
//
// The tail of the address of the length of 6 places. In the product the address equals exactly the 22 places
// of the vector of the file. The experiment extends the address to 28 places in BOTH arms so that
// the length of the compared addresses matches, and fills the tail differently:
//   arm A is six zeros (a zero tail does not affect the cosine proximity
//             at all: it contributes neither to the scalar product nor to
//             the length of the vector, so arm A numerically equals the product
//             behaviour "address = vector of the file");
//   arm B is a one at the position of the current predicate and zeros at the other five.
// The next predicate, that is, the predicted value, does not enter the address in
// either arm.

// The alias of the code parser to which the product `BuildVector` refers.
// It repeats line 7 of the file 35.ExperimentsV2/GlobalUsings.cs verbatim. It is needed
// because the product sources are attached here directly by their product
// paths (the reason is in the header of Experiment.csproj), and the common aliases of the product
// assembly are not carried over together with them. The experiment does not call the parser itself a single time.
global using LogicExtractor = SemanticCompiler.LogicExtractor;

namespace P4701Experiment;

// A line-by-line copy of the assembly of the address of the cache memory plus the tail added by the experiment.
public static class PredicateCacheAddressCopy
{
    // The length of the vector of a file. A product constant: `new float[22]`, line 35.
    public const int FileDimensions = 22;

    // The length of the tail. Added by the experiment; it is the same in both arms.
    public const int TailDimensions = 6;

    // The full length of the address in both arms.
    public const int AddressDimensions = FileDimensions + TailDimensions;

    // A copy of `PredicateCache.BuildVector`, lines 33-42 of source 1.
    // There is exactly one difference: the input receives a ready sequence of the numbers
    // of predicates instead of the text of a file, because the parser is replaced by the vocabulary
    // of the set by a direct instruction of the card. The arithmetic is not changed.
    public static float[] BuildFileVector(IReadOnlyList<int> predicates)
    {
        // Product line 35: an array of exactly 22 places filled with zeros.
        var vec = new float[FileDimensions];

        // Product line 37: on an empty input a zero vector is returned.
        if (predicates.Count == 0) return vec;

        // Product line 38: a one for every occurrence of a predicate,
        // the predicates outside the boundaries of the array are dropped.
        foreach (var p in predicates) if (p >= 0 && p < FileDimensions) vec[p]++;

        // Product line 39: the sum of all places.
        float total = vec.Sum();

        // Product line 40: the division of every place by the sum if the sum
        // is greater than zero. This is what turns the counters into shares.
        if (total > 0) for (int i = 0; i < FileDimensions; i++) vec[i] /= total;

        return vec;
    }

    // The address of arm A: the vector of the file and a tail of six zeros.
    // Added by the experiment. A zero tail changes neither the scalar product
    // nor the length of the vector, so the cosine proximity in arm A matches
    // the proximity of the product 22-place addresses to the last digit.
    public static float[] BuildAddressArmA(float[] fileVector)
    {
        var address = new float[AddressDimensions];
        Array.Copy(fileVector, address, FileDimensions);
        // The tail stays zero: the current predicate does not enter the address.
        return address;
    }

    // The address of arm B: the vector of the file and a one-hot record of the current predicate.
    // Added by the experiment. The only difference from arm A.
    public static float[] BuildAddressArmB(float[] fileVector, int currentPredicate)
    {
        var address = new float[AddressDimensions];
        Array.Copy(fileVector, address, FileDimensions);
        // A one at the position of the current predicate inside a tail of six places.
        if (currentPredicate >= 0 && currentPredicate < TailDimensions)
            address[FileDimensions + currentPredicate] = 1f;
        return address;
    }

    // A copy of the reading side of the fallback path, lines 60-61 of source 2.
    // The return of -1 means a refusal: there is no record for the current predicate.
    public static int ReadBigramFallback(
        Dictionary<int, Dictionary<int, int>> bigram,
        int current)
    {
        return bigram.TryGetValue(current, out var d) && d.Count > 0
            ? d.MaxBy(kv => kv.Value).Key : -1;
    }
}
