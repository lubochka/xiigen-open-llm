// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using AgentInfrastructure;

// The trusted evaluation contract for capability training material.
//
// Why this matters, in plain language. To honestly say "the model can generalize", exam
// rows must not appear in training, either as the same bytes or under a new name. Only
// someone who can see the ACTUAL material and a separate frozen source list can
// check this. This file defines that list and the row roles; the guard in the neighboring
// file performs the check.
//
// What is intentionally absent. There is no dataset splitter, quality scorer, model, or
// text-based semantic-family detector here. The family comes from the frozen source, not
// from content inference. The expected answer belongs to the evaluator and does not enter training.
//
// Where this contract came from. Experiment 112 split material by family and reduced overlap
// between training and evaluation sets from two families to zero. This improves EVALUATION credibility,
// not quality: on the external exam, both arms gave two correct answers out of four, exactly
// as many as a constant answer, while one row class fell from two out of two to zero out of two.
// What is transferred is honest material validation, not the corpus or an accuracy claim.

// CapabilityMaterialRole names a material row's role.
public enum CapabilityMaterialRole
{
    // Train: the row goes into training. Only these rows reach the trainable unit.
    Train,
    // Dev: the row goes into intermediate evaluation. It does not enter training.
    Dev,
    // Test: the row goes into the external exam. It does not enter training under any name.
    Test
}

// CapabilitySourceRow is one row of the FROZEN trusted source.
public sealed record CapabilitySourceRow(
    // SourceRowId: the row name in the source. It is immutable and independent of the training example name.
    string SourceRowId,
    // SourceFamilyId: the row family according to the source. The family comes only from here; inferring
    // it from text is forbidden because that would be a guess about meaning, not a provenance fact.
    string SourceFamilyId,
    // Role: the row role, training, intermediate evaluation, or external exam.
    CapabilityMaterialRole Role,
    // Content: the exact source-row text. The guard computes its fingerprint itself.
    string Content,
    // ExpectedOutput: the correct answer. It belongs to the evaluator and is not passed to the trainable unit.
    string? ExpectedOutput);

// CapabilityActualMaterialRow is one ACTUAL material row prepared for
// training. The guard rechecks its content, not a description of it.
public sealed record CapabilityActualMaterialRow(
    // ExampleId: the training example name. Uniqueness of this name does NOT prove family
    // independence: two rows from the same family can easily receive different names.
    string ExampleId,
    // ClaimedSourceRowId: the source row referenced by this example.
    string ClaimedSourceRowId,
    // Role: the declared role of this example.
    CapabilityMaterialRole Role,
    // Content: the actual text that will proceed downstream. The sole source of truth about the bytes.
    string Content,
    // PresentedContentSha256: the PRESENTED fingerprint of the exact bytes. It cannot be trusted: the guard
    // recomputes the fingerprint from Content and compares it. The experiment's checker looked for a match
    // using the presented field without recomputing it, so a consistently forged receipt
    // would have passed as honest.
    string PresentedContentSha256,
    // PresentedNormalizedSha256: the presented normalized-text fingerprint; checked the same way.
    string PresentedNormalizedSha256);

// CapabilityMaterialNormalizationPolicy names how text is normalized before comparison.
public enum CapabilityMaterialNormalizationPolicy
{
    // ExactBytesOnly: no normalization; compare only exact bytes. This is the safe default
    // for any material for which the contrary has not been demonstrated.
    ExactBytesOnly,
    // LowerCaseAndPunctuationStripped: lowercase and remove punctuation.
    //
    // THE LIMIT OF THIS NORMALIZATION, stated explicitly. This is the normalization used by experiment
    // 112's test corpus, whose rows are short English sentences. It is NOT proof
    // of semantic equivalence and is unsuitable for C# code, SQL queries, or translation: there,
    // case and punctuation change meaning, not formatting. This normalization may be selected only
    // where the material owner has justified it for the corpus.
    LowerCaseAndPunctuationStripped
}

// CapabilityMaterialIntersectionPolicy is an EXPLICIT policy of forbidden overlaps.
//
// The policy is specified in words and values, not inferred from an example. Experiment 112 treated
// training/evaluation overlap as a MEASURED quantity: in the row-based arm it
// legitimately equaled two, which was not corruption. For product independence evaluation, that is
// forbidden; the prohibition is stated here rather than left for the reader to infer.
public sealed record CapabilityMaterialIntersectionPolicy(
    // ForbidTrainTestContentOverlap: exam text must not appear in training.
    bool ForbidTrainTestContentOverlap,
    // ForbidTrainDevContentOverlap: the same for intermediate evaluation.
    bool ForbidTrainDevContentOverlap,
    // ForbidTrainTestFamilyOverlap: an exam family must not appear in training, even
    // if the rows themselves differ. This is "family independence".
    bool ForbidTrainTestFamilyOverlap,
    // ForbidTrainDevFamilyOverlap: the same for intermediate evaluation.
    bool ForbidTrainDevFamilyOverlap,
    // CompareByNormalizedContent: whether to also compare content using normalized text. This makes
    // sense only with normalization justified for the corpus.
    bool CompareByNormalizedContent)
{
    // IndependentFamilies: the independent-evaluation policy forbids all listed overlaps and compares
    // both exact bytes and normalized text.
    public static CapabilityMaterialIntersectionPolicy IndependentFamilies { get; } =
        new(true, true, true, true, true);

    // ExactContentOnly: a policy without normalization; only exact-byte matches and
    // family overlaps are forbidden. Suitable where text normalization is not justified.
    public static CapabilityMaterialIntersectionPolicy ExactContentOnly { get; } =
        new(true, true, true, true, false);
}

// CapabilityEvaluationMaterial is the complete frozen trusted evaluation contract.
public sealed record CapabilityEvaluationMaterial(
    // ProfileId: the evaluation profile name, identifying the material and policy used.
    string ProfileId,
    // SourceManifestSha256: the source manifest fingerprint. Retained as a link to the immutable manifest.
    string SourceManifestSha256,
    // SourceRows: the frozen source rows themselves, together with their families and roles.
    IReadOnlyList<CapabilitySourceRow> SourceRows,
    // NormalizationPolicy: the selected text normalization, with the boundary stated above.
    CapabilityMaterialNormalizationPolicy NormalizationPolicy,
    // IntersectionPolicy: explicitly specified forbidden overlaps.
    CapabilityMaterialIntersectionPolicy IntersectionPolicy)
{
    // SchemaVersion: this contract's version name. Prevents a reader from mistaking a future contract
    // for the current one, or vice versa.
    public const string SchemaVersion = "capability-eval-material-v1";
}

// CapabilityMaterialAdmissionReceipt is a receipt admitting material to training.
//
// A receipt alone proves nothing: it describes what the guard RECOMPUTED from
// actual rows. A receipt cannot be accepted without its underlying actual rows; this was
// the second half of the experiment checker's defect.
public sealed record CapabilityMaterialAdmissionReceipt(
    // ProfileId: the evaluation profile used for validation.
    string ProfileId,
    // SchemaVersion: the material contract version.
    string SchemaVersion,
    // CheckedRowCount: the number of actual rows checked.
    int CheckedRowCount,
    // TrainRowCount, DevRowCount, TestRowCount: the number of rows in each role.
    int TrainRowCount,
    int DevRowCount,
    int TestRowCount,
    // TrainFamilies: training families determined from RECOMPUTED fingerprints, not a declaration.
    IReadOnlyList<string> TrainFamilies,
    // HeldOutFamilies: intermediate-evaluation and exam families determined the same way.
    IReadOnlyList<string> HeldOutFamilies,
    // NormalizationPolicy and IntersectionPolicy: the exact rules applied.
    CapabilityMaterialNormalizationPolicy NormalizationPolicy,
    CapabilityMaterialIntersectionPolicy IntersectionPolicy,
    // ModelVisibleCollisionCheck: whether collisions were checked after text was converted into numbers
    // for the model. Always "not measured" here: such a check requires its own path and
    // work order. Source-disjoint does NOT mean disjoint after encoding.
    string ModelVisibleCollisionCheck,
    // ConsumedPreferenceRowCount: the number of preference pairs actually consumed by training that were
    // bound to this material. Zero means there was no binding at all: lineage validation itself
    // examines only the preparer's rows and knows nothing about what is consumed.
    int ConsumedPreferenceRowCount,
    // ConsumedMaterialSha256: the fingerprint of the bytes ACTUALLY consumed by training. An absent
    // value means no binding, not empty material: these are different facts.
    string? ConsumedMaterialSha256,
    // ConsumedMaterialBinding: exactly what is proven about the binding between checked and consumed material.
    // This field prevents the receipt from appearing stronger than it is: lineage validation alone
    // does not prove that binding, and the receipt states this explicitly.
    string ConsumedMaterialBinding)
{
    // ConsumedIdentitySha256: the IDENTITY fingerprint of everything owned by the admitted carrier: shared
    // training text, prompt, both sides and the training VECTOR of each pair, and the ordered
    // retrieval corpus. Intentionally separate from ConsumedMaterialSha256, which remained
    // text-only and unchanged because it is a published member of this receipt whose bytes
    // existing readers compare. An absent value means no identity comparison, not empty
    // material. The property has a default value, so existing constructor
    // callers continue to work without changes.
    public string? ConsumedIdentitySha256 { get; init; }

    // ConsumedRetrievalCorpusRowCount: the number of ordered retrieval-corpus rows bound
    // to this material. Zero means no corpus was supplied to the carrier.
    public int ConsumedRetrievalCorpusRowCount { get; init; }

    // NotMeasured: the only currently permitted value for post-encoding collision checking.
    public const string NotMeasured = "NOT_MEASURED";

    // ConsumedMaterialNotBound: only lineage of the preparer's rows was checked. This receipt does not
    // prove exactly what the trainer will receive.
    public const string ConsumedMaterialNotBound = "CONSUMED_MATERIAL_NOT_BOUND";

    // ConsumedHeldOutContentAbsent: lineage was checked AND the material actually
    // consumed by training was proven to contain no held-out row content, whether by exact bytes or
    // normalized text when the policy requires that comparison.
    //
    // THE LIMIT OF THIS PROOF, stated explicitly. This is a NEGATIVE binding: the absence
    // of held-out content in what is trained is proven. Positive coverage, where every
    // consumed byte comes from an admitted training row, is NOT proven here because
    // the product does not yet have a contract for composing training rows from source rows.
    public const string ConsumedHeldOutContentAbsent = "HELD_OUT_CONTENT_ABSENT_FROM_CONSUMED_MATERIAL";

    // ConsumedTrainCompleteAndHeldOutAbsent: BOTH halves of the binding are proven: what is trained
    // contains no held-out row content and includes the content of EVERY admitted training row.
    // The second half closes a loss gap: previously, the preparer could honestly
    // present six permitted training rows while only three reached the trainer, and the receipt
    // would not notice.
    //
    // THE LIMIT, stated explicitly. This still does not prove that every consumed
    // byte comes from an admitted training row: consumed material legitimately contains
    // its own formatting and repetitions specified by an explicit projection. What is proven is the presence
    // of everything permitted and the absence of everything held out, nothing more.
    public const string ConsumedTrainCompleteAndHeldOutAbsent =
        "TRAIN_COMPLETE_AND_HELD_OUT_ABSENT_IN_CONSUMED_MATERIAL";
}

// CapabilityEvaluationMaterialSubmission is what the trusted evaluation preparer submits to the guard:
// the frozen contract AND the actual rows prepared for training. Neither the contract alone nor
// a receipt alone is sufficient: the rows themselves must be checked.
public sealed record CapabilityEvaluationMaterialSubmission(
    // Material: the frozen trusted evaluation contract.
    CapabilityEvaluationMaterial Material,
    // ActualOwnedRows: the actual material rows whose bytes will be rechecked.
    IReadOnlyList<CapabilityActualMaterialRow> ActualOwnedRows);

// ICapabilityEvaluationMaterialProvider supplies trusted evaluation material.
//
// Why this is a separate participant rather than a training-request field. Evaluation material must come from
// a trusted preparer within the trainer, NOT from user-supplied request fields or
// domain tags; otherwise the independence check could pass merely by declaring the desired
// values. Hiding a source family in domain tags is separately forbidden.
public interface ICapabilityEvaluationMaterialProvider
{
    // TryProvide returns material for this run and domain tag, or no
    // material. Absence is a normal, permitted case: existing training without independence
    // evaluation continues to work, but no independent evaluation is issued for it.
    OperationResult<CapabilityEvaluationMaterialSubmission?> TryProvide(string runId, string domainTag);
}
