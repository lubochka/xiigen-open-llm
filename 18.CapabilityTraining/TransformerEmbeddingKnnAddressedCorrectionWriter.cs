// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Globalization;
using AgentInfrastructure;
using Tokenizer;
using TransformerModel;

// The narrow writer of the ordinary transformer-based owner.
//
// The general nearest-neighbour block does not continue it: the family guard of that writer remains.
// This writer accepts only TransformerEmbeddingKnnLogicalUnit and retrains the whole
// admitted corpus with the same native Train. This is a retrieval memory, not a DPO or LoRA optimizer step.
public sealed class TransformerEmbeddingKnnAddressedCorrectionWriter : IAddressedCorrectionWriter<string>
{
    // The model or the vocabulary of the admitted owner is missing or is no longer the same object.
    public const string RuntimeRequiredErrorCode = "TRANSFORMER_KNN_CORRECTION_RUNTIME_REQUIRED";

    // An old incomplete artifact: the owner's corpus was not admitted.
    public const string IncompleteArtifactErrorCode = "TRANSFORMER_KNN_CORRECTION_INCOMPLETE_ARTIFACT";

    // The answer policy is not the immutable string one, or the catalog belongs to another domain.
    public const string UnsupportedPolicyErrorCode = "TRANSFORMER_KNN_CORRECTION_UNSUPPORTED_POLICY";

    // Without the right to seal the manifest, publishing to the registry does not count as a saved package.
    public const string BundleSealRequiredErrorCode = "TRANSFORMER_KNN_CORRECTION_BUNDLE_SEAL_REQUIRED";

    // The live admission provider was not passed, so the publication of this correction does not start.
    public const string PublicationSupplierRequiredErrorCode =
        "TRANSFORMER_KNN_CORRECTION_PUBLICATION_SUPPLIER_REQUIRED";

    // This writer does not continue the general nearest-neighbour block and other families.
    public const string OwnerFamilyNotContinuableErrorCode = "TRANSFORMER_KNN_CORRECTION_OWNER_FAMILY_NOT_CONTINUABLE";

    // The registry in which the single registration of the ordinary owner lives.
    private readonly InMemoryLogicalUnitRegistry _registry;

    // The flow registry of the same owner. The direct path without a session does not pass it.
    private readonly InMemoryLogicalFlowRegistry? _flows;

    // The admitted owners by unit identity. A repeated admission replaces the former record.
    private readonly Dictionary<string, AdmittedOwner> _admitted = new(StringComparer.Ordinal);

    // The trained corpus waits for publication under its own candidate.
    private readonly Dictionary<AddressedCorrectionCandidate<string>, PendingCorrection> _pending =
        new(ReferenceEqualityComparer.Instance);

    // The lock for admission and the pending publication.
    private readonly object _gate = new();

    // The right to seal the corrected manifest. Without it nothing is published to the registry.
    private LogicalCapabilityTrainingAdmissionCapabilities? _bundleSeal;

    // The live admission provider of this session. This is not the capability of already completed training.
    private readonly ILogicalCapabilityTrainingAdmissionAuthority? _admissionAuthority;

    // The session requires a separate publication right for each correction.
    private readonly bool _requiresPublicationLease;

    // The writer holds the session registry and creates nothing else.
    public TransformerEmbeddingKnnAddressedCorrectionWriter(InMemoryLogicalUnitRegistry registry)
        : this(registry, admissionAuthority: null, publicationLeaseRequired: false, flows: null)
    {
    }

    // The session passes a live provider. A null provider later gives a named refusal before Train.
    public TransformerEmbeddingKnnAddressedCorrectionWriter(
        InMemoryLogicalUnitRegistry registry,
        ILogicalCapabilityTrainingAdmissionAuthority? admissionAuthority)
        : this(registry, admissionAuthority, publicationLeaseRequired: true, flows: null)
    {
    }

    // An ordinary session also passes the owner's flow, so that the saved pair stays consistent.
    public TransformerEmbeddingKnnAddressedCorrectionWriter(
        InMemoryLogicalUnitRegistry registry,
        InMemoryLogicalFlowRegistry flows,
        ILogicalCapabilityTrainingAdmissionAuthority? admissionAuthority)
        : this(
            registry,
            admissionAuthority,
            publicationLeaseRequired: true,
            flows ?? throw new ArgumentNullException(nameof(flows)))
    {
    }

    // Common assembly of the fields. A direct call without a provider remains the former sealing path.
    private TransformerEmbeddingKnnAddressedCorrectionWriter(
        InMemoryLogicalUnitRegistry registry,
        ILogicalCapabilityTrainingAdmissionAuthority? admissionAuthority,
        bool publicationLeaseRequired,
        InMemoryLogicalFlowRegistry? flows)
    {
        // Without a registry there is nowhere to put the corrected version in place of the former one.
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        // The live provider is stored as is. A null value is not replaced by the old right.
        _admissionAuthority = admissionAuthority;
        // The session always requires a new publication right, even if the provider is null.
        _requiresPublicationLease = publicationLeaseRequired;
        // The flow is needed only by a session that later saves the same version.
        _flows = flows;
    }

    // Remember the sealing right that ordinary creation has already used.
    public void RememberBundleSeal(LogicalCapabilityTrainingAdmissionCapabilities capabilities)
    {
        // A null right is not replaced by an invented one.
        if (capabilities is null)
            throw new ArgumentNullException(nameof(capabilities));

        // From here on publication uses this same right, not a new one.
        _bundleSeal = capabilities;
    }

    // Admit the owner with its policy and its catalog, if it has a catalog.
    public OperationResult<int> AdmitOwner(
        TransformerEmbeddingKnnLogicalUnit<string> unit,
        GeneratedCapabilityCheckpointManifest manifest,
        string manifestPath,
        LlmModel? model,
        BpeTokenizer? tokenizer)
    {
        // The policy is read from the owner itself, not chosen anew.
        var answerPolicy = unit is null ? null : unit.AnswerOwnershipPolicy;

        // The catalog is passed only when the owner actually keeps it.
        var candidatePrinciples = unit?.AdmittedCandidatePrinciples;

        // From here on, one and the same admission record.
        return AdmitOwner(unit, manifest, manifestPath, model, tokenizer, answerPolicy, candidatePrinciples);
    }

    // Admit the owner with an explicitly named policy. A refusal is remembered and does not reach Train.
    public OperationResult<int> AdmitOwner(
        TransformerEmbeddingKnnLogicalUnit<string> unit,
        GeneratedCapabilityCheckpointManifest manifest,
        string manifestPath,
        LlmModel? model,
        BpeTokenizer? tokenizer,
        IKnnAnswerSnapshot<string>? answerPolicy,
        KnnCandidatePrincipleCatalog? candidatePrinciples)
    {
        // Without a live unit the admission has nothing to continue.
        if (unit is null)
            return OperationResult<int>.Fail(
                "Обычный владелец на преобразователе обязателен.",
                OwnerFamilyNotContinuableErrorCode);

        // The manifest is mandatory: the corpus and the former replay signature are taken from it.
        if (manifest is null || string.IsNullOrWhiteSpace(manifest.UnitId))
            return OperationResult<int>.Fail(
                "Манифест обычного владельца обязателен.",
                IncompleteArtifactErrorCode);

        // The manifest path is mandatory: publication replaces this file, not a neighbouring one.
        if (string.IsNullOrWhiteSpace(manifestPath))
            return OperationResult<int>.Fail(
                "Путь манифеста обычного владельца обязателен.",
                IncompleteArtifactErrorCode);

        // The admission record is assembled before the lock so that a refusal is named before Train.
        var admitted = new AdmittedOwner
        {
            // The same unit that was created or restored.
            Unit = unit,
            // The manifest from which the examples are taken.
            Manifest = manifest,
            // The file that publication will replace.
            ManifestPath = manifestPath,
            // The original model and vocabulary. Null ones stay null and give a refusal.
            Model = model,
            Tokenizer = tokenizer,
            // The policy that the owner already carries.
            AnswerPolicy = answerPolicy,
            // The catalog only if the caller passed the one that the owner has.
            CandidatePrinciples = candidatePrinciples,
            // The corpus representation belongs to the admitted unit, including an empty catalog.
            FeatureSchema = unit.FeatureSchema,
            // The corpus is copied below if it is complete.
            Examples = []
        };

        // No model or no vocabulary: a refusal before any Train.
        if (model is null || tokenizer is null)
        {
            // The code is named at once and kept for the next correction.
            admitted.RefusalCode = RuntimeRequiredErrorCode;
            admitted.RefusalMessage = "Исходные модель и словарь обычного владельца обязательны.";
        }
        // An empty corpus is an incomplete old artifact, not a reason to train on the single correction.
        else if (manifest.KnnExamples is null || manifest.KnnExamples.Count == 0)
        {
            // The refusal is kept and does not reach Train.
            admitted.RefusalCode = IncompleteArtifactErrorCode;
            admitted.RefusalMessage = "Допущенный корпус обычного владельца пуст.";
        }
        // A string output is continued only with its own immutable policy.
        else if (answerPolicy is not KnownImmutableKnnAnswerSnapshot<string>)
        {
            // A common or custom policy is not replaced by the immutable one here.
            admitted.RefusalCode = UnsupportedPolicyErrorCode;
            admitted.RefusalMessage = "Политика ответа обычного владельца не поддерживается.";
        }
        // The signed representation and the live memory must match before the continuation.
        else if (!string.Equals(unit.FeatureSchema,
                     manifest.StoredKnnState?.FeatureSchema ?? TransformerKnnStoredStateCodec.FeatureSchema,
                     StringComparison.Ordinal))
        {
            admitted.RefusalCode = UnsupportedPolicyErrorCode;
            admitted.RefusalMessage = "Представление входа владельца отличается от опубликованного.";
        }
        // The catalog of a foreign profile is not passed into Train.
        else if (candidatePrinciples is not null &&
                 !string.Equals(candidatePrinciples.Profile, manifest.DomainTag, StringComparison.Ordinal))
        {
            // A refusal before Train, not inside it.
            admitted.RefusalCode = UnsupportedPolicyErrorCode;
            admitted.RefusalMessage = "Каталог правил владельца принадлежит другому домену.";
        }
        else
        {
            // The full admitted corpus is copied row by row.
            var examples = new List<GeneratedCapabilityKnnExample>(manifest.KnnExamples.Count);

            // Each row gets its own arrays of features and tags.
            foreach (var example in manifest.KnnExamples)
            {
                // A null corpus row is an incomplete artifact.
                if (example is null)
                {
                    // The refusal is remembered, and training does not start.
                    admitted.RefusalCode = IncompleteArtifactErrorCode;
                    admitted.RefusalMessage = "В допущенном корпусе есть пустая строка.";
                    examples.Clear();
                    break;
                }

                // Our own copy of the row, so that the caller does not change the admitted corpus.
                examples.Add(new GeneratedCapabilityKnnExample(
                    example.ExampleId,
                    example.TrainingText,
                    example.OutputText,
                    example.PredicateIds.ToArray(),
                    example.DomainTags.ToArray()));
            }

            // The full corpus stays with the admission record.
            admitted.Examples = examples;
        }

        // The record replaces the former admission of the same unit.
        lock (_gate)
            _admitted[manifest.UnitId] = admitted;

        // The named refusal is returned at once, and Train was not called.
        if (admitted.RefusalCode is not null)
            return OperationResult<int>.Fail(admitted.RefusalMessage!, admitted.RefusalCode);

        // Success names the number of admitted rows, not the single correction.
        return OperationResult<int>.Ok(admitted.Examples.Count);
    }

    // Retrain the whole admitted corpus with one corrected row.
    public OperationResult<AddressedCorrectionCandidate<string>> TrainCorrectedOwner(
        ILogicalUnit<string, string> selectedUnit,
        AddressedCorrectionOwnerIdentity owner,
        AddressedCorrectionAnsweredMaterial<string> answeredMaterial,
        string correctedExampleId,
        string correctedAnswer,
        CancellationToken cancellationToken)
    {
        // Cancellation is returned before training.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Отменено.",
                RegistryAddressedCorrectionWriter<string>.CancelledErrorCode);

        // The session needs a live provider. A null provider refuses before the corpus is read and before Train.
        if (_requiresPublicationLease && _admissionAuthority is null)
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Живой поставщик допуска обязателен до обучения адресного исправления.",
                PublicationSupplierRequiredErrorCode);

        // The lesson question is taken only from the output material.
        if (answeredMaterial is null || string.IsNullOrWhiteSpace(answeredMaterial.OriginalQuery))
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Материал выдачи обязан называть исходный вопрос.",
                RegistryAddressedCorrectionWriter<string>.AnsweredMaterialRequiredErrorCode);

        // Without a row identity and a corrected answer there is nothing to teach.
        if (string.IsNullOrWhiteSpace(correctedExampleId) || string.IsNullOrWhiteSpace(correctedAnswer))
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Опознание исправляемой строки и исправленный ответ обязательны.",
                RegistryAddressedCorrectionWriter<string>.CorrectedMaterialRequiredErrorCode);

        // The owner's identity is mandatory before the corpus is read.
        if (owner is null ||
            string.IsNullOrWhiteSpace(owner.UnitId) ||
            string.IsNullOrWhiteSpace(owner.UnitRole) ||
            string.IsNullOrWhiteSpace(owner.DomainTag) ||
            string.IsNullOrWhiteSpace(owner.Version))
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Опознание владельца обязано называть модель, роль, домен и версию.",
                RegistryAddressedCorrectionWriter<string>.OwnerIdentityRequiredErrorCode);

        // A foreign family is not continued by this writer and does not read the corpus.
        if (selectedUnit is not TransformerEmbeddingKnnLogicalUnit<string> retrievalOwner)
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Этот писатель продолжает только обычного владельца на преобразователе.",
                OwnerFamilyNotContinuableErrorCode);

        // The admission is looked up by the owner's identity.
        AdmittedOwner? admitted;
        lock (_gate)
            _admitted.TryGetValue(owner.UnitId, out admitted);

        // An owner that was not admitted is an incomplete artifact. Train is not called.
        if (admitted is null)
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Обычный владелец не был допущен при создании или восстановлении.",
                IncompleteArtifactErrorCode);

        // An already named refusal of the model, the corpus or the policy is returned before Train.
        if (admitted.RefusalCode is not null)
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                admitted.RefusalMessage!,
                admitted.RefusalCode);

        // The live policy must remain the same immutable one that was admitted.
        if (retrievalOwner.AnswerOwnershipPolicy is not KnownImmutableKnnAnswerSnapshot<string> ||
            !ReferenceEquals(retrievalOwner.AnswerOwnershipPolicy, admitted.AnswerPolicy))
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Политика ответа обычного владельца не поддерживается.",
                UnsupportedPolicyErrorCode);

        // The catalog is passed into Train only if the owner's catalog is the same one.
        if (!ReferenceEquals(retrievalOwner.AdmittedCandidatePrinciples, admitted.CandidatePrinciples) ||
            !string.Equals(retrievalOwner.FeatureSchema, admitted.FeatureSchema, StringComparison.Ordinal))
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Каталог правил или представление входа владельца изменились после допуска.",
                UnsupportedPolicyErrorCode);

        // The live model and vocabulary are compared with the admitted objects before Train.
        var servingRuntime = retrievalOwner.GetServingRuntime();

        // Another model or another vocabulary is a refusal, not a new random source.
        if (admitted.Model is null ||
            admitted.Tokenizer is null ||
            !ReferenceEquals(servingRuntime.Model, admitted.Model) ||
            !ReferenceEquals(servingRuntime.Tokenizer, admitted.Tokenizer))
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Исходные модель и словарь обычного владельца обязательны.",
                RuntimeRequiredErrorCode);

        // An unknown output context is not declared empty.
        var deliveredContext = answeredMaterial.InputPredicateIds;
        if (deliveredContext is null)
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Фактический входной контекст выдачи не передан.",
                RegistryAddressedCorrectionWriter<string>.AnsweredContextUnknownErrorCode);

        // An empty context element is a hole, not a feature.
        for (var predicateIndex = 0; predicateIndex < deliveredContext.Length; predicateIndex++)
        {
            // A refusal before Train.
            if (deliveredContext[predicateIndex] is null)
                return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                    "Фактический входной контекст выдачи содержит пустой признак.",
                    RegistryAddressedCorrectionWriter<string>.AnsweredContextElementRequiredErrorCode);
        }

        // Our own copy of the output context.
        var correctedPredicateIds = new string[deliveredContext.Length];

        // The features are carried over in the same order.
        Array.Copy(deliveredContext, correctedPredicateIds, correctedPredicateIds.Length);

        // The full corpus is assembled anew: the neighbours are not thrown out.
        var correctedExamples = new List<TransformerKnnTrainingExample<string>>(admitted.Examples.Count + 1);

        // The row with the same identity, if there already is one.
        GeneratedCapabilityKnnExample? replaced = null;

        // Each admitted row either stays or is replaced below.
        foreach (var example in admitted.Examples)
        {
            // This is the identity of the row being corrected.
            if (string.Equals(example.ExampleId, correctedExampleId, StringComparison.Ordinal))
            {
                // We remember it and do not put the old answer into the new corpus.
                replaced = example;
                continue;
            }

            // A neighbouring row stays in full.
            correctedExamples.Add(CopyRuntimeExample(example));
        }

        // A foreign question under the same identity is not silently deleted.
        if (replaced is not null &&
            !string.Equals(replaced.TrainingText, answeredMaterial.OriginalQuery, StringComparison.Ordinal))
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Опознание исправляемой строки принадлежит другому уроку владельца.",
                RegistryAddressedCorrectionWriter<string>.CorrectedExampleBelongsToAnotherLessonErrorCode);

        // The domain tags of the corrected row.
        string[] correctedDomainTags;

        // A replacement keeps the old row's tags if the context matched.
        if (replaced is not null)
        {
            // Another saved context is a refusal before Train.
            if (!SamePredicates(replaced.PredicateIds, correctedPredicateIds))
                return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                    "Опознание исправляемой строки несёт другой фактический входной контекст.",
                    RegistryAddressedCorrectionWriter<string>.CorrectedExampleContextMismatchErrorCode);

            // Our own copy of the tags of the row being replaced.
            correctedDomainTags = replaced.DomainTags.ToArray();
        }
        else
        {
            // A new lesson gets the owner's domain.
            correctedDomainTags = [owner.DomainTag];
        }

        // The corrected row is added to the full corpus, not put in its place.
        correctedExamples.Add(new TransformerKnnTrainingExample<string>(
            correctedExampleId,
            answeredMaterial.OriginalQuery,
            correctedAnswer,
            correctedPredicateIds,
            correctedDomainTags));

        // The catalog goes into Train only when the owner has it.
        var candidatePolicy = admitted.CandidatePrinciples;

        // The right of this publication. Null on the old direct path, which remembers the former seal.
        IAddressedCorrectionPublicationLease? publicationLease = null;
        // The request with which this right is bound.
        AddressedCorrectionPublicationAdmission? publicationAdmission = null;
        // The session takes a new right before native training and does not use the seal of completed training.
        if (_requiresPublicationLease)
        {
            // The future corpus is assembled from the same rows that will go into Train.
            var futureExamples = new List<GeneratedCapabilityKnnExample>(correctedExamples.Count);
            foreach (var example in correctedExamples)
            {
                // Each row of the future corpus gets its own arrays.
                futureExamples.Add(new GeneratedCapabilityKnnExample(
                    example.ExampleId,
                    example.Text,
                    example.Output,
                    example.PredicateIds.ToArray(),
                    example.DomainTags.ToArray()));
            }

            // The fingerprint of the future corpus is computed before Train.
            var futureCorpus = GeneratedCapabilityKnnCorpusProjector.Project(futureExamples);
            // An unusable corpus does not receive a right and does not reach Train.
            if (!futureCorpus.IsSuccess || futureCorpus.Value is null)
                return futureCorpus.MapError<AddressedCorrectionCandidate<string>>();

            // The original signatures of the manifest. Their absence is an inadmissible source, not a new signature.
            var originalAttestation = admitted.Manifest.ExecutableManifestAttestation;
            // The request binds the owner, the original manifest, the output, the correction and the future fingerprint.
            publicationAdmission = new AddressedCorrectionPublicationAdmission(
                owner.UnitId,
                owner.Version,
                originalAttestation?.ExecutableManifestSha256,
                admitted.Manifest.ReplayAttestation,
                originalAttestation,
                answeredMaterial.DeliveryId,
                answeredMaterial.OriginalQuery,
                answeredMaterial.UnitAnswer,
                correctedExampleId,
                correctedAnswer,
                futureCorpus.Value.Sha256);

            // The live provider issues the right only for this publication.
            var leased = _admissionAuthority!.AcquireAddressedCorrectionPublicationLease(
                publicationAdmission);
            // An admission refusal is returned before Train. The old right is not substituted for it.
            if (!leased.IsSuccess || leased.Value is null)
                return leased.MapError<AddressedCorrectionCandidate<string>>();

            // The right is held only for the duration of this operation.
            publicationLease = leased.Value;
        }

        // The right has already been issued. If Train or writing the candidate refuses, the right is released.
        var leaseStoredWithCandidate = false;
        try
        {
            // Native training of the retrieval memory on the same source. This is not a DPO or LoRA update.
            var trained = TransformerEmbeddingKnnLogicalUnit<string>.TrainWithFeatureSchema(
                owner.UnitId,
                owner.UnitRole,
                owner.DomainTag,
                admitted.Model,
                admitted.Tokenizer,
                correctedExamples,
                admitted.AnswerPolicy!,
                candidatePolicy,
                admitted.FeatureSchema);

            // A training refusal does not leave a pending corpus.
            if (!trained.IsSuccess || trained.Value is null)
                return trained.MapError<AddressedCorrectionCandidate<string>>();

            // The next version is computed by the same rule as in the general writer.
            var nextVersion = NextVersion(owner.Version);

            // The candidate carries a new unit and is not yet published.
            var candidate = new AddressedCorrectionCandidate<string>(owner, trained.Value, nextVersion);

            // The pending publication keeps the full corrected corpus and the right of this correction.
            var pending = new PendingCorrection(
                correctedExamples,
                admitted,
                publicationLease,
                publicationAdmission);

            // The set waits for its candidate, and the registry does not change yet.
            lock (_gate)
                _pending[candidate] = pending;

            // From here on the right is released by publication, not by this refusal.
            leaseStoredWithCandidate = true;

            // The candidate is returned to the linkage.
            return OperationResult<AddressedCorrectionCandidate<string>>.Ok(candidate);
        }
        finally
        {
            // A refusal before the candidate releases the right at once. A successful candidate holds it until publication.
            if (!leaseStoredWithCandidate)
                publicationLease?.Dispose();
        }
    }

    // Withdraw only the own prepared candidate and release its single publication right.
    // The manifest is not written, the registry is not changed, and training is not called.
    public OperationResult<bool> ReleaseOwnPreparedCandidate(
        AddressedCorrectionCandidate<string> candidate)
    {
        // This writer did not prepare a null candidate, so someone else's right is not withdrawn.
        if (candidate is null)
            return OperationResult<bool>.Ok(false);

        // The right of the own row. Null until this row is found.
        IAddressedCorrectionPublicationLease? ownLease = null;
        // Pending candidates are read under the same lock as publication.
        lock (_gate)
        {
            // A foreign candidate is not in this set.
            if (!_pending.TryGetValue(candidate, out var pending))
                // Success without a release: the writer does not have this right.
                return OperationResult<bool>.Ok(false);

            // The own row is withdrawn before the release so that publication no longer sees it.
            _pending.Remove(candidate);
            // From here on only the right that was kept with this row is released.
            ownLease = pending.PublicationLease;
        }

        // Release of the own right. On the old direct path there is no right and nothing to withdraw.
        ownLease?.Dispose();
        // The own candidate is withdrawn. The manifest, the registry and training are not touched.
        return OperationResult<bool>.Ok(true);
    }

    // Seal the corrected package and replace one registration. The registry alone without a file is not saving.
    public OperationResult<AddressedCorrectionOwnerIdentity> PublishCorrectedOwner(
        AddressedCorrectionCandidate<string> candidate,
        CancellationToken cancellationToken)
    {
        // Without a candidate there is nothing to publish.
        if (candidate is null || candidate.Owner is null || candidate.CorrectedUnit is null)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                "Обученный кандидат адресного исправления обязателен.",
                RegistryAddressedCorrectionWriter<string>.CandidateRequiredErrorCode);

        // Only the ordinary transformer-based owner is published.
        if (candidate.CorrectedUnit is not TransformerEmbeddingKnnLogicalUnit<string> correctedOwner)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                "Этот писатель публикует только обычного владельца на преобразователе.",
                OwnerFamilyNotContinuableErrorCode);

        // The withdrawal under the lock hands the candidate to one publisher: a repeat and a release no longer own its right.
        PendingCorrection? pending;
        lock (_gate)
            _pending.Remove(candidate, out pending);

        // A foreign candidate is not published. It has no right of its own, so there is nothing to release.
        if (pending is null)
        {
            // A cancellation without a prepared candidate is named by the former refusal and writes nothing.
            if (cancellationToken.IsCancellationRequested)
                return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                    "Отменено.",
                    RegistryAddressedCorrectionWriter<string>.CancelledErrorCode);

            // The writer did not prepare this candidate's corpus.
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                "Обученный корпус этого кандидата не найден.",
                RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode);
        }

        // The right of this correction. On the session path it is mandatory and replaces the old seal.
        var publicationLease = pending.PublicationLease;
        try
        {
        // The cancellation of the own prepared candidate stands inside the section that always releases the right.
        if (cancellationToken.IsCancellationRequested)
        {
            // A named refusal before the manifest and before the registry. No repeated training is started.
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                "Отменено.",
                RegistryAddressedCorrectionWriter<string>.CancelledErrorCode);
        }

        // The session does not replace a missing right with the seal of completed training.
        if (_requiresPublicationLease &&
            (publicationLease is null || pending.PublicationAdmission is null))
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                "Живой поставщик допуска обязателен до публикации адресного исправления.",
                PublicationSupplierRequiredErrorCode);

        // The old direct path still requires a seal remembered in advance.
        if (!_requiresPublicationLease && publicationLease is null && _bundleSeal is null)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                "Исправленный пакет нельзя запечатать, поэтому реестр не публикуется.",
                BundleSealRequiredErrorCode);

        // The owner's live registration is read before the file is written.
        var current = _registry.ResolveLatestById<string, string>(candidate.Owner.UnitId);

        // No live registration: there is no one to publish.
        if (!current.IsSuccess || current.Value is null)
            return current.MapError<AddressedCorrectionOwnerIdentity>();

        // Publication must replace the same registration that the lesson named.
        if (current.Value.Descriptor.RegistrationOrder != candidate.Owner.RegistrationOrder)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                "Живая регистрация владельца уже не та, которую исправляют.",
                RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode);

        // The next order number is one greater than the largest one already taken.
        var descriptors = _registry.ListDescriptors();
        var maxOrder = 0L;
        foreach (var descriptor in descriptors)
        {
            // The larger order number is remembered.
            if (descriptor.RegistrationOrder > maxOrder)
                maxOrder = descriptor.RegistrationOrder;
        }

        // This order number will be sealed into the manifest before the registry is written.
        var expectedOrder = maxOrder + 1;

        // The corrected rows become the examples of the manifest.
        var manifestExamples = new List<GeneratedCapabilityKnnExample>(pending.Examples.Count);
        foreach (var example in pending.Examples)
        {
            // Each row of the full corpus is carried into the manifest.
            manifestExamples.Add(new GeneratedCapabilityKnnExample(
                example.ExampleId,
                example.Text,
                example.Output,
                example.PredicateIds.ToArray(),
                example.DomainTags.ToArray()));
        }

        // The corpus fingerprint is computed over the full corrected set.
        var projected = GeneratedCapabilityKnnCorpusProjector.Project(manifestExamples);

        // An unusable corpus does not reach the registry.
        if (!projected.IsSuccess || projected.Value is null)
            return projected.MapError<AddressedCorrectionOwnerIdentity>();

        // The former replay fields stay; the corpus, the version and the order number change.
        var updated = pending.Admission.Manifest with
        {
            Version = candidate.NextVersion,
            UnitRegistrationOrder = expectedOrder,
            KnnExamples = projected.Value.Examples,
            KnnCorpusSha256 = projected.Value.Sha256,
            ExecutableManifestAttestation = null
        };

        // Bind the corrected owner's new native graph and preserved catalogue before hashing and sealing.
        var stateBound = TransformerKnnStoredStateCodec.BindForPublication(updated, correctedOwner);
        if (!stateBound.IsSuccess || stateBound.Value is null)
            return stateBound.MapError<AddressedCorrectionOwnerIdentity>();
        updated = stateBound.Value;

        // The fingerprint of the executable manifest is computed over the corrected package.
        var digest = GeneratedCapabilityExecutableManifestProjector.ProjectSha256(
            updated,
            updated.TokenizerSha256,
            updated.PolicyCheckpointSha256);

        // An unusable fingerprint does not publish to the registry.
        if (!digest.IsSuccess || digest.Value is null)
            return digest.MapError<AddressedCorrectionOwnerIdentity>();

        // The former replay signature stays, the new fingerprint is sealed.
        var replay = updated.ReplayAttestation;
        if (replay is null)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                "Подпись воспроизведения обычного владельца отсутствует.",
                IncompleteArtifactErrorCode);

        // The package is sealed before any registry write.
        OperationResult<LogicalCapabilityExecutableManifestAttestation> sealedAttestation;
        // The session seals only with the right of this correction. The old training capability is not substituted here.
        if (publicationLease is not null)
        {
            // The request with which the right was issued.
            var bound = pending.PublicationAdmission!;
            // The seal must name the same owner, the same output, the same correction and the same corpus.
            sealedAttestation = publicationLease.SealThisPublication(
                digest.Value,
                updated.KnnCorpusSha256 ?? string.Empty,
                candidate.Owner.UnitId,
                candidate.Owner.Version,
                bound.ConfirmedDeliveryId ?? string.Empty,
                bound.CorrectedExampleId ?? string.Empty,
                bound.CorrectedAnswer ?? string.Empty,
                replay);
        }
        else
        {
            // The old direct path seals with the right remembered in advance.
            sealedAttestation = _bundleSeal!.SealExecutableManifest(digest.Value, replay);
        }

        // A sealing refusal does not change the registry and does not count as saving.
        if (!sealedAttestation.IsSuccess || sealedAttestation.Value is null)
            return sealedAttestation.MapError<AddressedCorrectionOwnerIdentity>();

        // The sealed manifest carries a new seal.
        var sealedManifest = updated with
        {
            ExecutableManifestAttestation = sealedAttestation.Value
        };

        // As long as a flow registry is passed, the live registration is read before the file is replaced.
        if (_flows is not null)
        {
            // The same refusals as in the version continuation. This check does not write the flow version.
            var flowReady = ReadLiveFlowBeforePublication(_flows, sealedManifest);
            // The candidate already belongs to this publication; a refusal releases the right in finally.
            if (!flowReady.IsSuccess)
            {
                // The manifest file and the unit registration have not changed yet.
                return flowReady.MapError<AddressedCorrectionOwnerIdentity>();
            }
        }

        // The package file is replaced before the registry: the registry alone without a file does not count as saving.
        var replacedFile = TeachingRegistryPersistence.ReplaceGeneratedCapabilityManifest(
            sealedManifest,
            pending.Admission.ManifestPath);

        // A file write refusal does not publish a new registration.
        if (!replacedFile.IsSuccess)
            return replacedFile.MapError<AddressedCorrectionOwnerIdentity>();

        // One registration is replaced by its successor. The former one does not stay next to it.
        var published = _registry.PublishReplacingRegistration<string, string>(
            candidate.Owner.UnitId,
            candidate.Owner.RegistrationOrder,
            expectedOrder,
            candidate.Owner.UnitRole,
            candidate.Owner.DomainTag,
            candidate.NextVersion,
            current.Value.Descriptor.TrustState,
            isLearned: false,
            correctedOwner);

        // A registry refusal is not declared a saved package.
        if (!published.IsSuccess || published.Value is null)
            return published.MapError<AddressedCorrectionOwnerIdentity>();

        // The session moves the version of the same flow without taking a new registration order number.
        if (_flows is not null)
        {
            // A flow without a name or without the former order number must not be passed off as a new registration.
            if (string.IsNullOrWhiteSpace(sealedManifest.FlowId) ||
                sealedManifest.FlowRegistrationOrder is not > 0)
                return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                    "Поток владельца не назван в запечатанном манифесте.",
                    IncompleteArtifactErrorCode);

            // The same factory and the same order number. Only the version of the corrected package changes.
            var continuedFlow = _flows.ContinuePublishedVersion(
                sealedManifest.FlowId,
                sealedManifest.FlowRegistrationOrder.Value,
                sealedManifest.Version);
            if (!continuedFlow.IsSuccess || continuedFlow.Value is null)
                return continuedFlow.MapError<AddressedCorrectionOwnerIdentity>();
        }

        // The admission now remembers the corrected corpus and the new manifest.
        var refreshed = pending.Admission with
        {
            Manifest = sealedManifest,
            Examples = projected.Value.Examples.ToArray(),
            RefusalCode = null,
            RefusalMessage = null
        };

        // The admission points to the corrected package; the candidate was withdrawn before publication started.
        lock (_gate)
        {
            // The next correction reads the already corrected corpus.
            _admitted[candidate.Owner.UnitId] = refreshed;
        }

        // The identity of the published place is assembled from the registry description.
        var identity = new AddressedCorrectionOwnerIdentity(
            published.Value.DomainTag,
            published.Value.DomainTag,
            published.Value.UnitId,
            published.Value.UnitRole,
            published.Value.Version,
            published.Value.RegistrationOrder,
            published.Value.UnitId + ":" + published.Value.Version + ":" + published.Value.RegistrationOrder.ToString(CultureInfo.InvariantCulture));

        // Success means both the file and one live registration.
        return OperationResult<AddressedCorrectionOwnerIdentity>.Ok(identity);
        }
        finally
        {
            // The right of this operation is released both after publication and after a refusal.
            publicationLease?.Dispose();
        }
    }

    // Read the live flow before the file is written. The version of this registration does not change.
    private static OperationResult<bool> ReadLiveFlowBeforePublication(
        InMemoryLogicalFlowRegistry flows,
        GeneratedCapabilityCheckpointManifest sealedManifest)
    {
        // A flow without a name cannot be continued with the same registration.
        if (string.IsNullOrWhiteSpace(sealedManifest.FlowId))
            return OperationResult<bool>.Fail(
                "Flow id cannot be empty.",
                "LOGICAL_FLOW_CONTINUATION_FLOW_ID_INVALID");

        // A zero, null or negative order number is not a published registration.
        if (sealedManifest.FlowRegistrationOrder is not > 0)
            return OperationResult<bool>.Fail(
                "Flow registration order is invalid.",
                "LOGICAL_FLOW_CONTINUATION_ORDER_INVALID");

        // An empty next version is not called a corrected package.
        if (string.IsNullOrWhiteSpace(sealedManifest.Version))
            return OperationResult<bool>.Fail(
                "Version cannot be empty.",
                "LOGICAL_FLOW_CONTINUATION_VERSION_INVALID");

        // The flow table is only read. The version continuation is called later, after the file and the unit.
        var liveFlows = flows.ListDescriptors();
        // A match of name and order number is looked up without writing a new version.
        var found = false;
        foreach (var descriptor in liveFlows)
        {
            // The same registration: the same flow name and the same saved order number.
            if (string.Equals(descriptor.FlowId, sealedManifest.FlowId, StringComparison.Ordinal) &&
                descriptor.RegistrationOrder == sealedManifest.FlowRegistrationOrder.Value)
            {
                // The registration is in place. Its version stays as it was until the later continuation.
                found = true;
                // There is no need to look for the same pair any further: the version is no longer rewritten.
                break;
            }
        }

        // There is no live name-order pair: the file and the unit registration must not be changed.
        if (!found)
            return OperationResult<bool>.Fail(
                "Published flow registration was not found.",
                "LOGICAL_FLOW_CONTINUATION_NOT_FOUND");

        // The check is passed. Writing will start only at the caller, after this return.
        return OperationResult<bool>.Ok(true);
    }

    // A manifest row becomes a native training row.
    private static TransformerKnnTrainingExample<string> CopyRuntimeExample(GeneratedCapabilityKnnExample example)
        // Our own arrays, so that the corpus does not share memory with the manifest.
        => new(
            example.ExampleId,
            example.TrainingText,
            example.OutputText,
            example.PredicateIds.ToArray(),
            example.DomainTags.ToArray());

    // The same context: the same length and the same features.
    private static bool SamePredicates(IReadOnlyList<string> stored, string[] delivered)
    {
        // A different length is already another context.
        if (stored.Count != delivered.Length)
            return false;

        // Each feature is compared without changing the case.
        for (var index = 0; index < delivered.Length; index++)
        {
            // The first mismatch is another input.
            if (!string.Equals(stored[index], delivered[index], StringComparison.Ordinal))
                return false;
        }

        // The context matched.
        return true;
    }

    // The next version: with three components the last one grows.
    private static string NextVersion(string version)
    {
        // The version is split at the dots.
        var parts = version.Split('.');

        // Three numeric components is the ordinary case.
        if (parts.Length == 3 &&
            int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var patch))
            return string.Create(CultureInfo.InvariantCulture, $"{parts[0]}.{parts[1]}.{patch + 1}");

        // Another form gets an explicit mark, not invented components.
        return version + "-corrected";
    }

    // One admitted bundle of the owner, the corpus and the original source.
    private sealed record AdmittedOwner
    {
        // The live unit of the admission.
        public required TransformerEmbeddingKnnLogicalUnit<string> Unit { get; init; }

        // The manifest that publication replaces.
        public required GeneratedCapabilityCheckpointManifest Manifest { get; init; }

        // The path of this manifest.
        public required string ManifestPath { get; init; }

        // The original model. A null one gives a refusal before Train.
        public LlmModel? Model { get; init; }

        // The original vocabulary. A null one gives a refusal before Train.
        public BpeTokenizer? Tokenizer { get; init; }

        // The full admitted corpus.
        public required IReadOnlyList<GeneratedCapabilityKnnExample> Examples { get; set; }

        // The policy with which the owner was admitted.
        public IKnnAnswerSnapshot<string>? AnswerPolicy { get; init; }

        // The owner's catalog, if it had one.
        public KnnCandidatePrincipleCatalog? CandidatePrinciples { get; init; }

        // The immutable input representation is carried together with the same corpus.
        public required string FeatureSchema { get; init; }

        // The named refusal that Train must return without starting training.
        public string? RefusalCode { get; set; }

        // The text of this refusal.
        public string? RefusalMessage { get; set; }
    }

    // The full corrected corpus of one candidate and the right to publish it.
    private sealed record PendingCorrection(
        IReadOnlyList<TransformerKnnTrainingExample<string>> Examples,
        AdmittedOwner Admission,
        IAddressedCorrectionPublicationLease? PublicationLease = null,
        AddressedCorrectionPublicationAdmission? PublicationAdmission = null);
}

// Two already existing paths: the general nearest-neighbour block and the ordinary transformer-based owner.
// This is not a directory of all families.
internal sealed class AddressedCorrectionOwnerWriter : IAddressedCorrectionWriter<string>
{
    // The general writer remains for the real nearest-neighbour block.
    private readonly RegistryAddressedCorrectionWriter<string> _genericWriter;

    // The narrow writer of the ordinary transformer-based owner.
    private readonly TransformerEmbeddingKnnAddressedCorrectionWriter _transformerWriter;

    // The assembly holds both writers and does not choose anyone else.
    internal AddressedCorrectionOwnerWriter(
        RegistryAddressedCorrectionWriter<string> genericWriter,
        TransformerEmbeddingKnnAddressedCorrectionWriter transformerWriter)
    {
        // The general writer is mandatory for its own family.
        _genericWriter = genericWriter ?? throw new ArgumentNullException(nameof(genericWriter));

        // The narrow writer is mandatory for the ordinary owner.
        _transformerWriter = transformerWriter ?? throw new ArgumentNullException(nameof(transformerWriter));
    }

    // The ordinary owner goes to the narrow writer. Everything else stays with the general one, together with its guard.
    public OperationResult<AddressedCorrectionCandidate<string>> TrainCorrectedOwner(
        ILogicalUnit<string, string> selectedUnit,
        AddressedCorrectionOwnerIdentity owner,
        AddressedCorrectionAnsweredMaterial<string> answeredMaterial,
        string correctedExampleId,
        string correctedAnswer,
        CancellationToken cancellationToken)
    {
        // The transformer is continued by its own writer.
        if (selectedUnit is TransformerEmbeddingKnnLogicalUnit<string>)
            return _transformerWriter.TrainCorrectedOwner(
                selectedUnit,
                owner,
                answeredMaterial,
                correctedExampleId,
                correctedAnswer,
                cancellationToken);

        // The real nearest-neighbour block and foreign families stay with the former writer.
        return _genericWriter.TrainCorrectedOwner(
            selectedUnit,
            owner,
            answeredMaterial,
            correctedExampleId,
            correctedAnswer,
            cancellationToken);
    }

    // Publication goes the same path by which the candidate was trained.
    public OperationResult<AddressedCorrectionOwnerIdentity> PublishCorrectedOwner(
        AddressedCorrectionCandidate<string> candidate,
        CancellationToken cancellationToken)
    {
        // The corrected transformer is published by the narrow writer.
        if (candidate?.CorrectedUnit is TransformerEmbeddingKnnLogicalUnit<string>)
            return _transformerWriter.PublishCorrectedOwner(candidate, cancellationToken);

        // The other candidates are published by the general writer.
        return _genericWriter.PublishCorrectedOwner(candidate!, cancellationToken);
    }

    // The prepared right is released by the writer that prepared the candidate.
    // Without this handover the inaction of the fork would leave the right occupied.
    public OperationResult<bool> ReleaseOwnPreparedCandidate(
        AddressedCorrectionCandidate<string> candidate)
    {
        // The ordinary transformer-based owner releases the right through the narrow writer.
        if (candidate?.CorrectedUnit is TransformerEmbeddingKnnLogicalUnit<string>)
            return _transformerWriter.ReleaseOwnPreparedCandidate(candidate);

        // Any other candidate was prepared by the general writer, so it is that writer that must withdraw its own row.
        // The former inaction of the fork left the general writer's pending row alive forever, and
        // after a terminal refusal of the linkage its candidate stayed fit for publication.
        // The general writer also handles a null candidate itself and answers "nothing to withdraw".
        return _genericWriter.ReleaseOwnPreparedCandidate(candidate!);
    }
}
