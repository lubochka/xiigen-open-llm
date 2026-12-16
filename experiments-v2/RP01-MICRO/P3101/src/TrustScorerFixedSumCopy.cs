// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// AN EXPERIMENTAL COPY OF ARM A, the product constant weighted sum.
//
// The source:                  16.AutonomousLearning/TrustScorer/TrustScorer.cs
// The date of copying:         29.10.2026
// SHA256 of the source:        15fa2defab524db692b07a5ac2526f6f9dc9be105d88076b82465a4e4eec57e8
// The fingerprint of the Git content: 8183ee88edc38bf37b5f5659da4cb6d2a31eaf00
// The design snapshot of the passport 6e58d068db: it matches byte for byte.
//
// COPIED LINE BY LINE WITHOUT A CHANGE OF THE COMPUTATION: seven weights (lines 29-35
// of the original), two thresholds (lines 36-37) and the whole body of the private static
// method ScoreCore (lines 78-101).
//
// NOT CARRIED OVER AND WHY: the wrapper BaseService(ISessionStorage), two public
// overloads Score(...) and the envelope OperationResult<T>. None of them takes
// part in the computation of the score and the level: ScoreCore is a private STATIC
// method, it reads neither the fields of the service nor the session storage. Carrying them over
// would require references to the product assemblies 00.Core and 21.AgentInfrastructure
// plus a substitute session storage, which has no relation to the compared
// mechanism.
//
// The list of the levels of trust of the product is 00.Core/LogicalContracts.cs line 702,
// `enum TrustLevel { Low, Medium, High }`. It is repeated here with the same names and
// the same numbers 0/1/2 so that the numbers match LOW/MEDIUM/HIGH of arm B.
//
// AN IMPORTANT DIVERGENCE FROM THE SHORT RECORD OF THE PASSPORT. In the compressed line of the passport
// arm A is described as "sum/7 with the thresholds .30/.70". The original does NOT compute so:
// it has seven DIFFERENT weights, a bonus for popularity and a penalty for age.
// By a direct instruction of the assignment the actual computation of the original is copied.
// The value "sum of the places/7" is given in the experiment as a separate reference
// column and is NEVER passed off as the answer of arm A.

namespace P3101Experiment;

// The level of trust: the same names and numbers as in the product list.
public enum CopiedTrustLevel
{
    Low = 0,
    Medium = 1,
    High = 2
}

// A line-by-line copy of the computing part of the product TrustScorer.
public sealed class TrustScorerFixedSumCopy
{
    private const double W_IsInternal = 0.30;
    private const double W_HasCIPassing = 0.20;
    private const double W_HasTests = 0.15;
    private const double W_IsOfficialDocs = 0.35;
    private const double W_DomainMatch = 0.10;
    private const double W_PopularityUnit = 0.05;
    private const double W_UpdateDayUnit = 0.001;
    private const double HighThreshold = 0.70;
    private const double MediumThreshold = 0.30;

    // Seven weights and two thresholds outside, only to record them in the raw data of the experiment.
    public static IReadOnlyDictionary<string, double> Weights => new Dictionary<string, double>
    {
        ["W_IsInternal"] = W_IsInternal,
        ["W_HasCIPassing"] = W_HasCIPassing,
        ["W_HasTests"] = W_HasTests,
        ["W_IsOfficialDocs"] = W_IsOfficialDocs,
        ["W_DomainMatch"] = W_DomainMatch,
        ["W_PopularityUnit"] = W_PopularityUnit,
        ["W_UpdateDayUnit"] = W_UpdateDayUnit,
        ["HighThreshold"] = HighThreshold,
        ["MediumThreshold"] = MediumThreshold
    };

    // The body of the method is copied from the original line by line.
    public static (double Score, CopiedTrustLevel Level) ScoreCore(
        bool isInternal,
        bool hasCIPassing,
        bool hasTests,
        int updateDaysAgo,
        int popularityScore,
        bool isOfficialDocs,
        bool domainMatch)
    {
        var score = 0.0;
        if (isInternal) score += W_IsInternal;
        if (hasCIPassing) score += W_HasCIPassing;
        if (hasTests) score += W_HasTests;
        if (isOfficialDocs) score += W_IsOfficialDocs;
        if (domainMatch) score += W_DomainMatch;
        score += popularityScore * W_PopularityUnit;
        score -= updateDaysAgo * W_UpdateDayUnit;
        score = Math.Clamp(score, 0.0, 1.0);

        var level = score >= HighThreshold ? CopiedTrustLevel.High :
                    score >= MediumThreshold ? CopiedTrustLevel.Medium :
                    CopiedTrustLevel.Low;
        return (score, level);
    }
}
