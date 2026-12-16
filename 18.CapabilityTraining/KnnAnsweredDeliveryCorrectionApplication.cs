// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Globalization;
using AgentInfrastructure;

// Application point of addressed correction: one live output ledger for the shown answer and for its
// subsequent confirmation, plus the product lesson writer.
//
// Why this is needed, in human terms. The output ledger and the addressed correction linkage already exist
// in the product, but the product had not a single lesson writer: all three implementations of the training
// boundary lived inside tests. So in the live product there was no one to train a confirmed correction
// and no one to publish it, and nobody obliged the two operations (showing the answer and confirming it)
// to use ONE AND THE SAME ledger. A second ledger would lose the output address, and the lesson would go into
// a foreign memory: this is exactly the case observed in the experiment (1 correct address out of 2).
//
// What this IS in terms of architecture level. This is a DETERMINISTIC LINKAGE (deterministic plumbing)
// inside the already permitted path of units: it assembles existing links into one object and
// passes the material on. Training is done by the native training of the nearest-neighbour block
// (KnnLogicalUnit.Train), publication by the regular version registration in the unit registry.
//
// What this is NOT, stated directly:
//   * this is NOT a trainable link: this linkage learns not a single weight and not a single preference
//     counter; it does not choose the recipient but takes the already chosen one from the output record;
//   * this is NOT a checkpoint of the trainable block and NOT its native saving and loading: the nearest-neighbour
//     block has no native saving, and the lesson store below does NOT pass itself off as one;
//   * this is NOT a sealed carrier of a trained capability: not a single manifest and not a single signature
//     is created or resealed here;
//   * this is NOT a measurement of the benefit of training: no accuracy, speed or share of correct answers
//     is computed or claimed here;
//   * this application point NOW HAS a product caller, and it is named exactly which one.
//     The teaching session assembly creates EXACTLY ONE such point per session when capability training
//     is enabled, and gives its single output ledger to both recipients: the restoration of the unit
//     and flow registries and the capability trainer; the same point goes to the session itself, so
//     the confirmation goes through the same ledger object. On the read-only serving paths there is no application
//     point at all, and the product's behaviour there is as before. The durable output marks lie in
//     a permanent subfolder of the session's checkpoint root.
//     What this does NOT prove, stated directly: this linkage has NOT presented a single live run in which an
//     ordinary output was actually remembered and the confirmation actually found it through the session.
//     The output is remembered by the trained capability flow, and on the live path that flow
//     must come from a restored snapshot or from the trainer; so far it is proven only that the path
//     works when the ledger is passed from the application point.
//   * the right to publish a candidate is withdrawn ATOMICALLY, before the version is registered and before the set
//     is fixed: two concurrent calls with one candidate object do not both get it, and
//     the loser receives the named refusal "the set was not found". What remains after which refusal
//     is stated directly. On a REGISTRATION REFUSAL the withdrawn row is RETURNED: the owner's live version has not
//     moved, the former lessons remain active, and the candidate is fit for a repeated
//     publication, otherwise a repeated attempt would take away the already paid-for native training. On a FIXING
//     REFUSAL the version registration is CANCELLED by the cancelling mark of this same registration, and on
//     a successful cancellation the row is RETURNED: the owner's live version has not moved, the former lessons
//     remained active. If the cancellation did NOT succeed, the version is actually published, and the row
//     is NOT returned for the former reason: a second fixing would land on top of a newer set.
//     On a CANCELLATION BEFORE PUBLICATION, and in the case when the linkage refused
//     between training and publication and the writer was not called at all, the record REMAINS for the same
//     reason: the candidate lives in the caller's hands for the sake of a repeated publication. Release
//     NOW EXISTS and is named: ReleaseOwnPreparedCandidate removes ONLY its own row, and the linkage
//     calls it on the terminal refusal path. The price of the decision is stated directly: there are not "no
//     more records than owners" but one per EACH unreleased and unpublished candidate,
//     and each one holds a lesson set and, through the candidate field, the trained memory of the nearest-neighbour
//     block. A LIMIT ON THEIR NUMBER NOW EXISTS and is named: the number of simultaneously pending rows of one
//     writer is limited by MaxSimultaneousPendingCandidates (64 by default, another number is named by
//     the writer's assembly). When the limit is reached, preparing a new candidate gets the NAMED
//     refusal PendingCandidateLimitReachedErrorCode and does not create a new row, while the behaviour of calls
//     below the limit is as before. What the limit does NOT close is stated directly: a row has no retention period and
//     there is no eviction: the former sets are not thrown away and not overwritten, so the calling side
//     must publish or release its candidates. What remains OPEN is a process crash and
//     the common atomicity of files and registries: the pending rows live only in the writer's memory.

// Continuation state of one owner of a nearest-neighbour block.
//
// Why it is a separate record. Native training rebuilds the neighbour index over the whole corpus,
// and such a rebuild is allowed. It must not lose the family, the three effective settings, the applicable
// answer ownership policy and the applicable scale policy of the two vector channels.
// The caller that holds the original owner names these values itself. The store does not
// fill a gap with the numbers 64, 3 and 0.70 and does not return the owner to the former channel geometry.
public sealed record KnnOwnerContinuation<TOutput>(
    // The family of the original owner. This store continues only its own family "knn".
    string Family,
    // The effective vector width of the original owner.
    int VectorDimensions,
    // The effective number of neighbours of the original owner.
    int K,
    // The effective confidence threshold of the original owner.
    double LessonRequestConfidenceThreshold,
    // The applicable answer ownership policy. For a mutable answer it must be explicit.
    IKnnAnswerSnapshot<TOutput>? AnswerSnapshot,
    // The applicable scale policy of the original owner's two vector channels.
    //
    // The absence of a value means the HISTORICAL common norm and NOT matched halves. This is
    // a direct consequence of the former norm remaining the default of all existing callers.
    // Therefore an owner trained with matched halves must name this policy here:
    // otherwise a rebuild after one correction would silently return it to the former geometry, where
    // a long question text leaves the feature channel about one thousandth of the energy, and the nearest
    // neighbour becomes a lesson with similar text rather than with the needed feature.
    //
    // The default is mandatory: it keeps both existing places where this record is created without edits.
    KnnVectorizationPolicy? VectorizationPolicy = null);

// Store of the owner's lessons. Rule 2 of the project: a boundary arrives as an interface, not as a type.
//
// Why it is a separate link. The native training of the nearest-neighbour block accepts the WHOLE lesson
// set at once and builds a new memory from it: there is no way to append one lesson to an already trained block.
// So the owner's active lesson set must lie somewhere between trainings. This place is
// named directly here instead of hiding inside the writer.
//
// What this store is NOT, stated directly: it is NOT a checkpoint of the trainable block, and it does NOT
// replace that block's native saving and loading. The absence of native saving in the nearest-neighbour
// block remains an open gap and is NOT covered up by this store.
//
// The limit of generality, stated directly. The continuation passes into the single native training
// the owner's family, the full corpus, the chosen text selector, the effective vector width,
// the number of neighbours and the confidence threshold, the applicable answer ownership policy and the
// applicable scale of the two vector channels. These values
// are taken from the owner's record. If the caller did not name them, retraining does not substitute
// 64, 3 and 0.70: it refuses with a named reason before training. Another family is continued only
// by its own adapter and its own state; the general nearest-neighbour block is not passed off as
// a continuation of a transformer. For a mutable answer no default policy is substituted.
// The lesson row copy helper still does not clone the answer and does not invent a clone through JSON.
public interface IAddressedCorrectionLessonStore<TOutput>
{
    // Register an owner together with its active lesson set and text selector.
    //
    // The text selector is mandatory as a separate input: native training requires it in order to bring
    // the lesson input to the same training text both in training and in answering.
    OperationResult<int> RegisterOwner(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>> lessons,
        Func<string, string> textSelector,
        // The continuation state is named by the caller, who knows the original owner.
        // The absence of this input is not a reason to substitute width 64, three neighbours and threshold 0.70.
        KnnOwnerContinuation<TOutput>? continuation = null);

    // Read the owner's active lesson set in the order in which it is stored.
    OperationResult<IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>>> ReadOwnerLessons(string unitId);

    // Retrain the owner on the GIVEN lesson set with the native training of the nearest-neighbour block.
    OperationResult<KnnLogicalUnit<string, TOutput>> RetrainOwner(
        AddressedCorrectionOwnerIdentity owner,
        IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>> lessons,
        CancellationToken cancellationToken);

    // Fix the lesson set as the active one. Calling this is allowed ONLY after a successful version
    // publication: before it the trained set stays pending with the caller.
    OperationResult<int> CommitOwnerLessons(
        string unitId,
        IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>> lessons);
}

// Lesson store for the nearest-neighbour block.
public sealed class KnnAddressedCorrectionLessonStore<TOutput> : IAddressedCorrectionLessonStore<TOutput>
{
    // Refusal codes of the store. Each one names exactly one reason.
    public const string OwnerIdentityRequiredErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_OWNER_IDENTITY_REQUIRED";
    public const string UnknownOwnerErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_UNKNOWN_OWNER";
    public const string DuplicateOwnerErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_DUPLICATE_OWNER";
    public const string LessonsRequiredErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_LESSONS_REQUIRED";
    public const string TextSelectorRequiredErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_TEXT_SELECTOR_REQUIRED";
    public const string OwnerSlotMismatchErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_OWNER_SLOT_MISMATCH";
    public const string CancelledErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_CANCELLED";
    // The caller did not name the family, the settings and the answer policy. Substituting 64, 3 and 0.70 is forbidden.
    public const string OwnerContinuationStateRequiredErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_OWNER_CONTINUATION_STATE_REQUIRED";
    // The named family is not the nearest-neighbour block, and there is no real adapter of that family here.
    public const string OwnerFamilyNotContinuableErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_OWNER_FAMILY_NOT_CONTINUABLE";
    // The answer ownership policy is not named, so training does not choose it by itself.
    public const string AnswerSnapshotRequiredErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_ANSWER_SNAPSHOT_REQUIRED";
    // A mutable answer arrived with a policy of the immutable kind. An explicit policy of the owner is mandatory.
    public const string MutableAnswerPolicyRequiredErrorCode = "ADDRESSED_CORRECTION_LESSON_STORE_MUTABLE_ANSWER_POLICY_REQUIRED";

    // The family that this store can continue: the nearest-neighbour block.
    // The transformer and any other family are not covered by this name.
    public const string KnnOwnerFamily = "knn";

    // One store record: the owner's place, its lessons, the text selector and the continuation state.
    // The continuation state may be absent: then retraining refuses and does not guess the settings.
    private sealed record OwnerLessons(
        string UnitRole,
        string DomainTag,
        List<LogicalKnnTrainingExample<string, TOutput>> Lessons,
        Func<string, string> TextSelector,
        KnnOwnerContinuation<TOutput>? Continuation);

    // Records by owner identity. Identities are compared byte by byte: similar names do not merge.
    private readonly Dictionary<string, OwnerLessons> _owners = new(StringComparer.Ordinal);

    // The lock for writing and reading: registration, reading and fixing come as separate moves.
    private readonly object _gate = new();

    // Register an owner together with its active lesson set.
    public OperationResult<int> RegisterOwner(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>> lessons,
        Func<string, string> textSelector,
        // The same optional input as at the boundary: its absence is not filled with default settings.
        KnnOwnerContinuation<TOutput>? continuation = null)
    {
        // The identity, the role and the domain are mandatory: this is the owner's place, not a hint.
        if (string.IsNullOrWhiteSpace(unitId) ||
            string.IsNullOrWhiteSpace(unitRole) ||
            string.IsNullOrWhiteSpace(domainTag))
            return OperationResult<int>.Fail(
                "Опознание владельца обязано называть модель, роль и домен.",
                OwnerIdentityRequiredErrorCode);

        // An empty lesson set has nothing to teach: native training would reject it later anyway.
        if (lessons is null || lessons.Count == 0)
            return OperationResult<int>.Fail(
                $"Набор уроков владельца '{unitId}' обязателен и не может быть пустым.",
                LessonsRequiredErrorCode);

        // Without a text selector native training will not bring the lesson input to the training text.
        if (textSelector is null)
            return OperationResult<int>.Fail(
                $"Выборщик текста владельца '{unitId}' обязателен.",
                TextSelectorRequiredErrorCode);

        // The lesson set is taken as OUR OWN copy of every row: a later edit of the list or its arrays
        // by the calling side must not silently change what the owner will be retrained on.
        var owned = lessons.Select(CopyOwnedTrainingExample).ToList();

        // The record is put under the lock: registration and reading come as separate moves.
        lock (_gate)
        {
            // A taken identity is a NAMED refusal, not a silent replacement of the former set.
            // A silent replacement would lose the owner's active lessons without any sign.
            if (_owners.ContainsKey(unitId))
                return OperationResult<int>.Fail(
                    $"Владелец '{unitId}' уже зарегистрирован в хранилище уроков, поэтому вторая " +
                    "регистрация стёрла бы его действующий набор уроков.",
                    DuplicateOwnerErrorCode);

            // A free identity is taken by this record together with the named continuation state.
            // An empty state is kept empty here: the numbers 64, 3 and 0.70 are not written into the record.
            _owners.Add(unitId, new OwnerLessons(unitRole, domainTag, owned, textSelector, continuation));
        }

        // What goes out is the number of accepted lessons: the calling side sees the size of the set.
        return OperationResult<int>.Ok(owned.Count);
    }

    // Read the owner's active lesson set.
    public OperationResult<IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>>> ReadOwnerLessons(string unitId)
    {
        // Without an identity there is nothing to read: this is a missing input, not a missing owner.
        if (string.IsNullOrWhiteSpace(unitId))
            return OperationResult<IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>>>.Fail(
                "Опознание владельца обязательно.",
                OwnerIdentityRequiredErrorCode);

        // Reading goes under the same lock as writing.
        lock (_gate)
        {
            // An unregistered owner is named directly: guessing someone else's set is forbidden.
            if (!_owners.TryGetValue(unitId, out var record))
                return OperationResult<IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>>>.Fail(
                    $"Уроки владельца '{unitId}' в хранилище не зарегистрированы, поэтому " +
                    "переобучать нечего.",
                    UnknownOwnerErrorCode);

            // What goes out is a SEPARATE copy of every row: the calling side adds the corrected lesson to the set
            // and may edit the returned arrays without changing the active set before publication.
            return OperationResult<IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>>>.Ok(
                record.Lessons.Select(CopyOwnedTrainingExample).ToList());
        }
    }

    // Retrain the owner on the given lesson set with the native training of the nearest-neighbour block.
    public OperationResult<KnnLogicalUnit<string, TOutput>> RetrainOwner(
        AddressedCorrectionOwnerIdentity owner,
        IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>> lessons,
        CancellationToken cancellationToken)
    {
        // Cancellation is returned in the common envelope before any work: training is expensive.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<KnnLogicalUnit<string, TOutput>>.Fail("Отменено.", CancelledErrorCode);

        // Without an owner identity it is unknown whom to retrain.
        if (owner is null || string.IsNullOrWhiteSpace(owner.UnitId))
            return OperationResult<KnnLogicalUnit<string, TOutput>>.Fail(
                "Опознание владельца обязательно.",
                OwnerIdentityRequiredErrorCode);

        // With an empty lesson set there is nothing to teach.
        if (lessons is null || lessons.Count == 0)
            return OperationResult<KnnLogicalUnit<string, TOutput>>.Fail(
                $"Набор уроков владельца '{owner.UnitId}' обязателен и не может быть пустым.",
                LessonsRequiredErrorCode);

        // The text selector and the owner's place are read from its record under the lock.
        OwnerLessons record;
        lock (_gate)
        {
            // An unregistered owner is a refusal BEFORE training: the former memory is not touched.
            if (!_owners.TryGetValue(owner.UnitId, out var found))
                return OperationResult<KnnLogicalUnit<string, TOutput>>.Fail(
                    $"Уроки владельца '{owner.UnitId}' в хранилище не зарегистрированы, поэтому " +
                    "переобучать нечего.",
                    UnknownOwnerErrorCode);

            // The record is remembered for the duration of training: the lock is not held any further.
            record = found;
        }

        // The owner's place in the store must match the one to which the lesson is addressed. Otherwise
        // the lesson set was prepared for ANOTHER place, and training would build a foreign memory.
        if (!string.Equals(record.UnitRole, owner.UnitRole, StringComparison.Ordinal) ||
            !string.Equals(record.DomainTag, owner.DomainTag, StringComparison.Ordinal))
            return OperationResult<KnnLogicalUnit<string, TOutput>>.Fail(
                $"Уроки владельца '{owner.UnitId}' зарегистрированы для роли '{record.UnitRole}' и " +
                $"домена '{record.DomainTag}', а урок адресован роли '{owner.UnitRole}' и домену " +
                $"'{owner.DomainTag}'.",
                OwnerSlotMismatchErrorCode);

        // The continuation state is read from the owner's record, not from omitted call parameters.
        var continuation = record.Continuation;

        // Without a named state training does not start: otherwise the width, the number of neighbours and the
        // threshold would silently become 64, 3 and 0.70, and the original owner would be continued with a foreign setting.
        if (continuation is null || string.IsNullOrWhiteSpace(continuation.Family))
            return OperationResult<KnnLogicalUnit<string, TOutput>>.Fail(
                $"У владельца '{owner.UnitId}' не названы семейство, эффективные настройки и политика " +
                "владения ответом. Подставить ширину 64, трёх соседей и порог 0.70 нельзя.",
                OwnerContinuationStateRequiredErrorCode);

        // Another family is not overwritten here by the general nearest-neighbour block.
        // The store has no real adapter of that family, so the refusal comes before training.
        if (!string.Equals(continuation.Family, KnnOwnerFamily, StringComparison.Ordinal))
            return OperationResult<KnnLogicalUnit<string, TOutput>>.Fail(
                $"Владелец '{owner.UnitId}' относится к семейству '{continuation.Family}'. Продолжение " +
                "другого семейства идёт только через его настоящий адаптер и его состояние. Общий блок " +
                "ближайших соседей продолжением преобразователя не строится.",
                OwnerFamilyNotContinuableErrorCode);

        // The ownership policy must be named before training. Its absence does not choose a policy by itself.
        if (continuation.AnswerSnapshot is null)
            return OperationResult<KnnLogicalUnit<string, TOutput>>.Fail(
                $"У владельца '{owner.UnitId}' не названа политика владения ответом. Обучение без неё " +
                "не начинается.",
                AnswerSnapshotRequiredErrorCode);

        // A mutable answer does not accept a policy of a knowingly immutable kind: that is not an explicit policy
        // of the owner. The refusal is named here, before the single native training, and no clone through JSON
        // is invented in place of this policy.
        if (!KnnAnswerSnapshot.IsKnownImmutable(typeof(TOutput)) &&
            continuation.AnswerSnapshot is KnownImmutableKnnAnswerSnapshot<TOutput>)
            return OperationResult<KnnLogicalUnit<string, TOutput>>.Fail(
                $"Ответ владельца '{owner.UnitId}' изменяемый, а названная политика годится только для " +
                "неизменяемого вида. Нужна явная политика владельца; политика по умолчанию не подставляется.",
                MutableAnswerPolicyRequiredErrorCode);

        // The NATIVE training of the nearest-neighbour block: there are no external machine learning libraries.
        // No other training exists in this store: no averaging, no counters, no second
        // index builder. The result goes out in the same envelope.
        return KnnLogicalUnit<string, TOutput>.TrainWithVectorizationPolicy(
            owner.UnitId,
            owner.UnitRole,
            owner.DomainTag,
            // The full corpus of this continuation, not further training of the former object in place.
            lessons,
            // The text selector with which the owner was registered.
            record.TextSelector,
            // The same ownership policy that the owner named.
            continuation.AnswerSnapshot,
            // The same scale of the two channels that the owner named, not the historical common norm
            // because of an omitted parameter. The fallback value is PRECISELY the public historical
            // value: an unstated scale always meant the former norm, and this preserves
            // the behaviour of all owners that did not name a policy of their own. The internal
            // policy resolver is not available here: the internals of the infrastructure project are not exposed
            // to this project, so the fallback value is named directly.
            continuation.VectorizationPolicy ?? KnnVectorizationPolicy.JointL2V1,
            // The owner's effective vector width, not 64 because of an omitted parameter.
            continuation.VectorDimensions,
            // The owner's effective number of neighbours, not 3 because of an omitted parameter.
            continuation.K,
            // The owner's effective confidence threshold, not 0.70 because of an omitted parameter.
            continuation.LessonRequestConfidenceThreshold);
    }

    // Fix the lesson set as the active one after a successful version publication.
    public OperationResult<int> CommitOwnerLessons(
        string unitId,
        IReadOnlyList<LogicalKnnTrainingExample<string, TOutput>> lessons)
    {
        // Without an identity there is nothing to fix.
        if (string.IsNullOrWhiteSpace(unitId))
            return OperationResult<int>.Fail(
                "Опознание владельца обязательно.",
                OwnerIdentityRequiredErrorCode);

        // An empty active set would make the owner untrainable at the next correction.
        if (lessons is null || lessons.Count == 0)
            return OperationResult<int>.Fail(
                $"Набор уроков владельца '{unitId}' обязателен и не может быть пустым.",
                LessonsRequiredErrorCode);

        // The set being fixed is taken as our own copy of every row, for the same reason as at registration.
        var owned = lessons.Select(CopyOwnedTrainingExample).ToList();

        // Fixing goes under the same lock as reading.
        lock (_gate)
        {
            // An unregistered owner is not fixed: that would create a record without a place.
            if (!_owners.TryGetValue(unitId, out var record))
                return OperationResult<int>.Fail(
                    $"Уроки владельца '{unitId}' в хранилище не зарегистрированы, поэтому " +
                    "закреплять их нечем.",
                    UnknownOwnerErrorCode);

            // The fixed set becomes the owner's active set.
            _owners[unitId] = record with { Lessons = owned };
        }

        // What goes out is the number of fixed lessons.
        return OperationResult<int>.Ok(owned.Count);
    }

    // A separate copy of one lesson row at the store boundary.
    //
    // The row's identity, input, answer and the contents of the three arrays stay the same. Only the arrays
    // themselves become new: each stored row and each returned row has its own carrier
    // of features, domain tags and evidence. The strings inside the arrays are not copied character by character:
    // they are immutable, and the same references are enough for the new array.
    //
    // LIMITATION MUTABLE_OUTPUT_NOT_OWNED_UNTIL_OWNER_POLICY: the answer (TOutput) is not copied
    // by this helper. For a string this is safe, because a string is immutable. For a mutable
    // answer this helper still makes no copy and does not invent a clone through JSON.
    // Retraining passes the applicable ownership policy into the single native training, if
    // the caller named it. Here, on the copy of the lesson row, this policy is not applied.
    // A shared reference to the three arrays does not replace it, so the arrays are copied even without it.
    private static LogicalKnnTrainingExample<string, TOutput> CopyOwnedTrainingExample(
        LogicalKnnTrainingExample<string, TOutput> lesson)
    {
        // The feature carrier of the source row. A null carrier stays a null value below.
        var predicateIds = lesson.PredicateIds;

        // Our own feature array: an edit of the calling side's array does not get into the corpus.
        if (predicateIds is not null)
        {
            // A new array of the same length. Zero features give their own empty array, not a shared one.
            var copiedPredicates = new string[predicateIds.Length];

            // The same references to immutable strings are carried into the new array, without a character-by-character copy.
            Array.Copy(predicateIds, copiedPredicates, copiedPredicates.Length);

            // From here on the lesson row will have this new carrier and not the calling side's array.
            predicateIds = copiedPredicates;
        }

        // The domain tag carrier of the source row. The set of tags is not changed by this step.
        var domainTags = lesson.DomainTags;

        // Our own domain tag array: a later write into the calling side's array does not change the corpus.
        if (domainTags is not null)
        {
            // A new tag array of the same length, including a separate empty array.
            var copiedDomains = new string[domainTags.Length];

            // The tags are carried over as the same strings: a domain string is immutable.
            Array.Copy(domainTags, copiedDomains, copiedDomains.Length);

            // From here on the lesson row will have this new tag carrier.
            domainTags = copiedDomains;
        }

        // The evidence carrier of the source row. A missing carrier is not turned into an empty set.
        var evidenceIds = lesson.EvidenceIds;

        // Our own evidence array: a shared reference to the calling side's array is not put into the corpus.
        if (evidenceIds is not null)
        {
            // A new evidence array of the same length, including a separate empty array.
            var copiedEvidence = new string[evidenceIds.Length];

            // The evidence identities are carried over as the same immutable strings.
            Array.Copy(evidenceIds, copiedEvidence, copiedEvidence.Length);

            // From here on the lesson row will have this new evidence carrier.
            evidenceIds = copiedEvidence;
        }

        // The lesson row is assembled with the former identity, input and answer and with its own arrays.
        // The answer stays the same reference: see the limitation MUTABLE_OUTPUT_NOT_OWNED_UNTIL_OWNER_POLICY.
        // The "!" sign does not replace a missing carrier with an empty array: absence stays
        // absence, otherwise the writer's named refusal on an unknown context would disappear.
        return lesson with
        {
            // Our own feature carrier assembled above, or the former absence of a carrier.
            PredicateIds = predicateIds!,

            // Our own domain tag carrier assembled above, or the former absence of a carrier.
            DomainTags = domainTags!,

            // Our own evidence carrier assembled above, or the former absence of a carrier.
            EvidenceIds = evidenceIds!
        };
    }
}

// The product writer of addressed correction: native training plus regular version publication.
//
// What it is NOT, stated directly: it has NO request text of its own and cannot have one. The original
// question of the lesson is taken ONLY from the material of the completed output, because the question belongs
// to the output, not to the trainer. The writer does not have a single field of fallback text.
public sealed class RegistryAddressedCorrectionWriter<TOutput> : IAddressedCorrectionWriter<TOutput>
{
    // Refusal codes of the writer. Each one names exactly one reason.
    public const string CancelledErrorCode = "ADDRESSED_CORRECTION_WRITER_CANCELLED";
    public const string AnsweredMaterialRequiredErrorCode = "ADDRESSED_CORRECTION_WRITER_ANSWERED_MATERIAL_REQUIRED";
    public const string CorrectedMaterialRequiredErrorCode = "ADDRESSED_CORRECTION_WRITER_CORRECTED_MATERIAL_REQUIRED";
    public const string CandidateRequiredErrorCode = "ADDRESSED_CORRECTION_WRITER_CANDIDATE_REQUIRED";
    public const string PendingLessonsMissingErrorCode = "ADDRESSED_CORRECTION_WRITER_PENDING_LESSONS_MISSING";
    public const string OwnerIdentityRequiredErrorCode = "ADDRESSED_CORRECTION_WRITER_OWNER_IDENTITY_REQUIRED";
    // The live owner belongs to another family. The general nearest-neighbour block does not continue it.
    public const string OwnerFamilyNotContinuableErrorCode = "ADDRESSED_CORRECTION_WRITER_OWNER_FAMILY_NOT_CONTINUABLE";
    // The incoming identity of the row being corrected belongs to ANOTHER lesson of the same owner.
    public const string CorrectedExampleBelongsToAnotherLessonErrorCode = "ADDRESSED_CORRECTION_WRITER_CORRECTED_EXAMPLE_BELONGS_TO_ANOTHER_LESSON";
    // The lesson with this identity carries a different actual input context than the corrected row.
    public const string CorrectedExampleContextMismatchErrorCode = "ADDRESSED_CORRECTION_WRITER_CORRECTED_EXAMPLE_CONTEXT_MISMATCH";
    // The output producer did not pass the actual input context. This is not an empty set.
    public const string AnsweredContextUnknownErrorCode = "ADDRESSED_CORRECTION_WRITER_ANSWERED_CONTEXT_UNKNOWN";
    // The passed context contains an empty element.
    public const string AnsweredContextElementRequiredErrorCode = "ADDRESSED_CORRECTION_WRITER_ANSWERED_CONTEXT_ELEMENT_REQUIRED";
    // The lesson being replaced has no stored applicable domain tags.
    public const string ReplacedLessonDomainUnknownErrorCode = "ADDRESSED_CORRECTION_WRITER_REPLACED_LESSON_DOMAIN_UNKNOWN";
    // The lesson being replaced has no stored provenance.
    public const string ReplacedLessonProvenanceUnknownErrorCode = "ADDRESSED_CORRECTION_WRITER_REPLACED_LESSON_PROVENANCE_UNKNOWN";
    // This writer has no more slots for pending sets: the limit is reached, and a new preparation
    // refuses INSTEAD of creating one more row. The existing rows are not touched in the process.
    public const string PendingCandidateLimitReachedErrorCode = "ADDRESSED_CORRECTION_WRITER_PENDING_CANDIDATE_LIMIT_REACHED";

    // The default limit on the number of simultaneously pending sets of one writer.
    //
    // Why a number here and not infinity. Each pending row holds a lesson set and, through
    // the candidate field, the trained memory of the nearest-neighbour block; without a limit the number of
    // such rows grew together with the number of unpublished and unreleased candidates, and there was nothing
    // to stop this growth with. The limit turns silent growth into a NAMED refusal of the preparation.
    //
    // What this number is NOT, stated directly: it is not a row retention period and not an eviction. Old
    // rows are not thrown away and not overwritten when the limit is reached: it is precisely the NEW
    // preparation that refuses, because someone else's paid-for lesson set must not be thrown away.
    public const int MaxSimultaneousPendingCandidates = 64;

    // The product unit registry: a new version of the owner is published into it and only into it.
    private readonly InMemoryLogicalUnitRegistry _registry;

    // The owner's lesson store: it reads the active set and fixes the new one.
    private readonly IAddressedCorrectionLessonStore<TOutput> _lessonStore;

    // Lesson sets that are trained but NOT yet fixed, keyed by THE CANDIDATE OBJECT ITSELF.
    //
    // Why they are here. Training has already taken place, but publication has not yet: until the version is
    // published, the owner's active set must not change. Therefore the trained set waits
    // here and is fixed in the store only after a successful version registration.
    //
    // Why the key is the candidate object and NOT the owner's identity. Two confirmations of one owner
    // may be in flight at the same time: both pass the live version comparison and both are trained. With a key
    // by owner identity the second training would overwrite the first one's pending set, and then the first
    // publication would register the memory trained on the FIRST set while fixing as active
    // the SECOND: the published memory and the active lesson set would silently diverge, and the lessons
    // of the refused correction would keep living. A key by candidate object closes this: each
    // publication fixes exactly the set on which ITS candidate was trained.
    //
    // What a key by candidate object does NOT do, stated directly: it does NOT order the publications themselves.
    // Two DIFFERENT candidates of one owner each withdraw THEIR OWN row, so previously both reached
    // the registry and the store, and the order "registration of the first, registration of the second, fixing
    // of the second, fixing of the first" left the second one's memory in the registry while the active set was
    // the first one's: the pair silently crossed over. The consistent pair "last registered
    // memory + last fixed set" is given NOT by this key but by the OWNER'S publication right in
    // the set below: only one call at a time may publish one owner.
    private readonly Dictionary<AddressedCorrectionCandidate<TOutput>, List<LogicalKnnTrainingExample<string, TOutput>>> _pending =
        // Keys are compared BY REFERENCE, and this is mandatory: the candidate record is compared by
        // value, so two DIFFERENT candidates with coinciding fields would merge into one key, and
        // the overwriting of the pending set would come back the same way, only less noticeably.
        new((IEqualityComparer<AddressedCorrectionCandidate<TOutput>>)ReferenceEqualityComparer.Instance);

    // The identities of the owners whose publication IS IN PROGRESS NOW: a right over the owner, not over the candidate.
    //
    // Why this set is needed. Publication consists of TWO external actions (registering the new
    // version in the unit registry and fixing the new set in the lesson store), and both must
    // describe ONE correction. The pending set row protects only the set itself from being overwritten;
    // it does not set the order of two publications of one owner. The right over the owner does: a call
    // takes it under the same lock immediately after withdrawing its own row and before the first external call,
    // so a second concurrent call of this owner reaches neither the registry, nor
    // the store, nor training, but gets a named refusal and RETURNS its row.
    //
    // What this set is NOT, stated directly: it is NOT atomicity of the pair "version registration and
    // set fixing" and NOT a blocking wait. The external calls still go OUTSIDE the lock
    // so as not to introduce a deadlock risk, and the losing call does not wait but refuses.
    // Identities are compared byte by byte: the owner's identity here is part of a key, not text for display.
    private readonly HashSet<string> _publishingOwners = new(StringComparer.Ordinal);

    // The lock for the pending sets and for the owner's publication right: training and publication come
    // as separate calls, so both decisions are made under one and the same lock.
    private readonly object _gate = new();

    // The effective limit on the number of simultaneously pending sets of this writer. It is assigned at
    // assembly and does not change any more: the limit is a property of the assembled writer, not a state of the call.
    private readonly int _maxPendingCandidates;

    // The writer is assembled from the registry and the lesson store: it has no trained state of its own.
    public RegistryAddressedCorrectionWriter(
        InMemoryLogicalUnitRegistry registry,
        IAddressedCorrectionLessonStore<TOutput> lessonStore,
        // The pending set limit is optional: all former assembly calls get the default and, below
        // the limit, the behaviour of the former writer byte for byte.
        int maxSimultaneousPendingCandidates = MaxSimultaneousPendingCandidates)
    {
        // The registry is mandatory: without it there is nowhere to publish a new version.
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        // The lesson store is mandatory: without it there is nothing to retrain.
        _lessonStore = lessonStore ?? throw new ArgumentNullException(nameof(lessonStore));
        // An unusable limit is an assembly argument error, not a product refusal of the preparation: a writer
        // with zero or a negative number of slots must not be assembled, because it could not accept
        // a single candidate. The neighbouring checks of this constructor answer in the same way.
        if (maxSimultaneousPendingCandidates <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(maxSimultaneousPendingCandidates),
                maxSimultaneousPendingCandidates,
                "Предел одновременно ожидающих наборов обязан быть положительным.");
        // The assigned limit is remembered for the writer's whole lifetime.
        _maxPendingCandidates = maxSimultaneousPendingCandidates;
    }

    // Train the corrected candidate EXACTLY on the unit that answered.
    //
    // What is read from the chosen unit. Its kind: another family is not continued by the general
    // nearest-neighbour block. The weights, the vocabulary and the index of this object are not trained further in place.
    // The native training of the nearest-neighbour block rebuilds the index from the whole corpus and from
    // the settings that the store remembers for the owner. The addressing is still proven by the ledger
    // and by the comparison of the live owner: the object is needed here so as not to pass off a foreign family as its own.
    public OperationResult<AddressedCorrectionCandidate<TOutput>> TrainCorrectedOwner(
        ILogicalUnit<string, TOutput> selectedUnit,
        AddressedCorrectionOwnerIdentity owner,
        AddressedCorrectionAnsweredMaterial<TOutput> answeredMaterial,
        string correctedExampleId,
        TOutput correctedAnswer,
        CancellationToken cancellationToken)
    {
        // Cancellation is returned in the common envelope before any work: training is expensive.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail("Отменено.", CancelledErrorCode);

        // THE EARLY LIMIT GUARD, standing here for the sake of ECONOMY. The native training of the nearest-neighbour
        // block rebuilds the index over the owner's whole corpus and is expensive, while with all slots taken there
        // would be nowhere to put its result anyway. Therefore the number of taken slots is read
        // BEFORE the corpus is read and BEFORE retraining, under the same lock as the insertion below.
        lock (_gate)
        {
            // The slots have run out: the refusal names the reason and what the calling side should do.
            if (_pending.Count >= _maxPendingCandidates)
                return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                    $"У писателя адресного исправления уже ждут публикации {_pending.Count} " +
                    $"обученных наборов при пределе {_maxPendingCandidates}. Новый кандидат не " +
                    "готовится, а прежние наборы не выбрасываются: опубликуйте или освободите уже " +
                    "подготовленных кандидатов и повторите подготовку.",
                    PendingCandidateLimitReachedErrorCode);
        }

        // The material of the completed output is mandatory: the lesson question is taken from it and only from it.
        if (answeredMaterial is null || string.IsNullOrWhiteSpace(answeredMaterial.OriginalQuery))
            return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                "Материал выдачи обязан называть исходный вопрос: другого источника вопроса у " +
                "писателя урока нет.",
                AnsweredMaterialRequiredErrorCode);

        // Without the identity of the row being corrected and without a corrected answer there is nothing to teach.
        if (string.IsNullOrWhiteSpace(correctedExampleId) || correctedAnswer is null)
            return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                "Опознание исправляемой строки урока и исправленный ответ обязательны.",
                CorrectedMaterialRequiredErrorCode);

        // The owner's identity is checked BEFORE the first dereference: a null identity would otherwise give
        // an exception from a public member instead of a refusal envelope, and the neighbouring members do check it.
        if (owner is null ||
            string.IsNullOrWhiteSpace(owner.UnitId) ||
            string.IsNullOrWhiteSpace(owner.UnitRole) ||
            string.IsNullOrWhiteSpace(owner.DomainTag) ||
            string.IsNullOrWhiteSpace(owner.Version))
            return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                "Опознание владельца обязано называть модель, роль, домен и версию.",
                OwnerIdentityRequiredErrorCode);

        // A live object of another family is not continued by this writer.
        // The refusal comes before the corpus is read and before the single native training: the general nearest-neighbour
        // block is not built in place of a transformer or in place of any other family.
        if (selectedUnit is not null and not KnnLogicalUnit<string, TOutput>)
            return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                $"Владелец '{owner.UnitId}' — это '{selectedUnit.GetType().Name}', а не блок ближайших " +
                "соседей. Продолжение другого семейства идёт только через его настоящий адаптер и его " +
                "состояние. Общий блок ближайших соседей продолжением преобразователя не строится.",
                OwnerFamilyNotContinuableErrorCode);

        // The owner's active lesson set is read from the store.
        var current = _lessonStore.ReadOwnerLessons(owner.UnitId);

        // The store's refusal is returned as is: there was neither training nor publication.
        if (!current.IsSuccess)
            return current.MapError<AddressedCorrectionCandidate<TOutput>>();

        // The row that the correction will replace is looked up in the owner's corpus by the INCOMING identity.
        //
        // Why this comparison is needed. The identity of the row being corrected is set by the calling side, and below
        // the row with this identity is REMOVED from the corpus. Without the comparison a wrong identity would silently
        // delete ANOTHER lesson of the same owner and retrain it already without that lesson:
        // the receipt would look successful, while one of the owner's lessons would disappear without any sign.
        // The invariance of a neighbouring OWNER'S answer does not catch such a loss, because it happens
        // inside the corpus of one and the same owner.
        var replacedLesson = current.Value!
            .FirstOrDefault(lesson => string.Equals(lesson.ExampleId, correctedExampleId, StringComparison.Ordinal));

        // The found row must carry EXACTLY the question that is being replaced. Another question
        // means that the identity belongs to another lesson, and such a lesson gets a NAMED
        // refusal BEFORE retraining instead of a silent deletion. The refusal names the incoming identity,
        // the question that this identity actually carries, and the question that is being replaced.
        if (replacedLesson is not null &&
            !string.Equals(replacedLesson.Input, answeredMaterial.OriginalQuery, StringComparison.Ordinal))
            return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                $"Опознание исправляемой строки '{correctedExampleId}' принадлежит другому уроку " +
                $"владельца '{owner.UnitId}': этот урок отвечает на вопрос '{replacedLesson.Input}', " +
                $"а заменяется вопрос '{answeredMaterial.OriginalQuery}'. Молча удалить другой урок " +
                "владельца нельзя.",
                CorrectedExampleBelongsToAnotherLessonErrorCode);

        // The actual input of the output that the user saw. null means an unknown context.
        var deliveredContext = answeredMaterial.InputPredicateIds;

        // The producer did not pass the context: a refusal BEFORE retraining. An old row with the same
        // question text, the corrected answer and the expected reference do not replace the context.
        if (deliveredContext is null)
            return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                $"Фактический входной контекст выдачи '{answeredMaterial.DeliveryId}' не передан. " +
                "Неизвестный контекст не объявляется пустым и не берётся из исправленного ответа, " +
                "ожидаемого эталона или старой строки только потому, что текст вопроса совпал.",
                AnsweredContextUnknownErrorCode);

        // An empty element is a hole in the passed context, not a feature.
        for (var predicateIndex = 0; predicateIndex < deliveredContext.Length; predicateIndex++)
        {
            // The refusal names the place of the hole and does not reach retraining.
            if (deliveredContext[predicateIndex] is null)
                return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                    $"Фактический входной контекст выдачи '{answeredMaterial.DeliveryId}' содержит " +
                    $"пустой признак на месте {predicateIndex}.",
                    AnsweredContextElementRequiredErrorCode);
        }

        // Our own copy of the output context: the corrected row does not share an array with the calling side.
        var correctedPredicateIds = new string[deliveredContext.Length];

        // The same feature strings are carried into the copy, in the same order.
        Array.Copy(deliveredContext, correctedPredicateIds, correctedPredicateIds.Length);

        // Domain tags and provenance of the corrected row. A new lesson and a replacement fill them in below.
        string[] correctedDomainTags;
        string[] correctedEvidenceIds;

        // Replacing an existing lesson keeps its applicable tags and provenance.
        if (replacedLesson is not null)
        {
            // An unsaved context of the old row is an unknown, not an empty set. The output's
            // context does not replace it: otherwise a coinciding question text would erase the unknown input.
            if (replacedLesson.PredicateIds is null)
                return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                    $"Опознание исправляемой строки '{correctedExampleId}' владельца '{owner.UnitId}' " +
                    "указывает на урок, у которого фактический входной контекст не сохранён: перенести " +
                    "его в исправленную строку нечем, а объявить неизвестный контекст пустым нельзя.",
                    CorrectedExampleContextMismatchErrorCode);

            // Another saved context is another input. The old features are not inherited blindly.
            if (!SamePredicateContext(replacedLesson.PredicateIds, correctedPredicateIds))
                return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                    $"Опознание исправляемой строки '{correctedExampleId}' владельца '{owner.UnitId}' " +
                    "несёт другой фактический входной контекст, чем выдача, которую исправляют. " +
                    "Старые признаки этого урока не подставляются вместо контекста выдачи.",
                    CorrectedExampleContextMismatchErrorCode);

            // The applicable domain tags of the old row must have been saved. Their absence is an unknown.
            if (replacedLesson.DomainTags is null)
                return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                    $"Опознание исправляемой строки '{correctedExampleId}' владельца '{owner.UnitId}' " +
                    "указывает на урок без сохранённых меток домена. Подставить одну метку владельца " +
                    "вместо неизвестных меток нельзя.",
                    ReplacedLessonDomainUnknownErrorCode);

            // Our own copy of the domain tags of the lesson being replaced. The set of tags is not invented here.
            correctedDomainTags = new string[replacedLesson.DomainTags.Length];

            // The tags are carried as the same strings into a new array.
            Array.Copy(replacedLesson.DomainTags, correctedDomainTags, correctedDomainTags.Length);

            // The provenance of the old row must have been saved. A missing carrier is an unknown.
            if (replacedLesson.EvidenceIds is null)
                return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                    $"Опознание исправляемой строки '{correctedExampleId}' владельца '{owner.UnitId}' " +
                    "указывает на урок без сохранённого происхождения. Объявить улики прежнего " +
                    "неверного ответа уликами исправленного ответа нельзя.",
                    ReplacedLessonProvenanceUnknownErrorCode);

            // The applicable provenance stays; the evidence of the former wrong answer does not.
            correctedEvidenceIds = ComposeCorrectedEvidence(
                replacedLesson.EvidenceIds,
                replacedLesson.Output,
                answeredMaterial.UnitAnswer,
                correctedExampleId);
        }
        else
        {
            // A new lesson gets the output context already copied above, and the owner's domain.
            correctedDomainTags = [owner.DomainTag];

            // A new lesson has no former answer, so its only provenance is this correction.
            correctedEvidenceIds = [$"correction:{correctedExampleId}"];
        }

        // The lesson with THE SAME example identity is removed: the correction replaces it and is not added
        // next to it. Native training would reject two lessons under one identity anyway. By this
        // place the comparison above has already proven that exactly the row being replaced is removed.
        var lessons = current.Value!
            .Where(lesson => !string.Equals(lesson.ExampleId, correctedExampleId, StringComparison.Ordinal))
            .ToList();

        // The corrected lesson is assembled FROM THE OUTPUT MATERIAL: the question is the original question of that
        // output, the answer is the user's corrected answer, the topic tag is the owner's domain.
        lessons.Add(new LogicalKnnTrainingExample<string, TOutput>(
            correctedExampleId,
            answeredMaterial.OriginalQuery,
            correctedAnswer,
            // The input context of the output that the user saw, not the features of the old row.
            correctedPredicateIds,
            // The applicable domain tags: for a replacement, the lesson's own tags; for a new lesson, the owner's domain.
            correctedDomainTags,
            // Provenance without the evidence of the former wrong answer.
            correctedEvidenceIds));

        // Retraining goes through the store, that is, by the native training of the nearest-neighbour block.
        var trained = _lessonStore.RetrainOwner(owner, lessons, cancellationToken);

        // A training refusal is returned as is: no pending set appears in that case.
        if (!trained.IsSuccess)
            return trained.MapError<AddressedCorrectionCandidate<TOutput>>();

        // The candidate is assembled FIRST: it itself serves as the key of the pending set, so there is nowhere
        // to put a set without its candidate.
        var candidate = new AddressedCorrectionCandidate<TOutput>(
            owner,
            trained.Value!,
            NextVersion(owner.Version));

        // The trained set waits for publication UNDER ITS OWN candidate and does NOT become active yet.
        lock (_gate)
        {
            // THE GUARD OF TRUTH: the limit is held EXACTLY HERE, inside the same lock where the row is put.
            // The early guard above is not atomic with respect to the insertion: two concurrent calls could
            // both read a free slot and both reach this point. Therefore the slot is checked
            // again BEFORE the insertion, and the losing call gets the same named refusal.
            // The price of a refusal here is stated directly: the already paid-for native training of this call is lost,
            // and this is better than exceeding the limit or overwriting someone else's pending set.
            if (_pending.Count >= _maxPendingCandidates)
                return OperationResult<AddressedCorrectionCandidate<TOutput>>.Fail(
                    $"У писателя адресного исправления уже ждут публикации {_pending.Count} " +
                    $"обученных наборов при пределе {_maxPendingCandidates}. Обученный набор этого " +
                    "вызова не ставится в очередь, а прежние наборы не выбрасываются: опубликуйте " +
                    "или освободите уже подготовленных кандидатов и повторите подготовку.",
                    PendingCandidateLimitReachedErrorCode);

            // There is a slot: the set takes its place under its candidate.
            _pending[candidate] = lessons;
        }

        // The candidate stays in the hands of the linkage together with its future version.
        return OperationResult<AddressedCorrectionCandidate<TOutput>>.Ok(candidate);
    }

    // Withdraw ONLY the own prepared candidate and nothing else.
    //
    // Why this member is needed exactly here. The linkage calls the release on the terminal refusal
    // path, where publication never started. The contract's default withdraws nothing, and
    // previously the general writer used exactly the default: the pending set row stayed
    // alive forever, and after a terminal refusal the candidate stayed fit for publication.
    //
    // What this is NOT, stated directly: no manifest is written here, no version is registered in the
    // registry, no lesson set is fixed, native training is not called. Nor does this member withdraw
    // someone else's row: the keys are compared BY REFERENCE to the candidate object.
    public OperationResult<bool> ReleaseOwnPreparedCandidate(
        AddressedCorrectionCandidate<TOutput> candidate)
    {
        // This writer did not prepare a null candidate, so there is nothing to withdraw.
        if (candidate is null)
            return OperationResult<bool>.Ok(false);

        // The withdrawal goes under the same lock as publication: otherwise the release could take
        // the row away from an already working publisher.
        lock (_gate)
        {
            // A foreign or already withdrawn candidate is not in the set: success without a release.
            // A release that came AFTER publication started answers the same way: the right of the working
            // publisher is not revoked by this call, because it withdrew the row before registering the version.
            if (!_pending.Remove(candidate))
                return OperationResult<bool>.Ok(false);
        }

        // The own row is withdrawn. The registry, the lesson store and training are not touched by this call.
        return OperationResult<bool>.Ok(true);
    }

    // Publish ONLY the chosen owner as a new version.
    public OperationResult<AddressedCorrectionOwnerIdentity> PublishCorrectedOwner(
        AddressedCorrectionCandidate<TOutput> candidate,
        CancellationToken cancellationToken)
    {
        // Cancellation is returned in the common envelope before any write to the registry.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail("Отменено.", CancelledErrorCode);

        // Without a candidate there is nothing to publish: this is a missing input, not a publication refusal.
        if (candidate is null || candidate.Owner is null || candidate.CorrectedUnit is null)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                "Обученный кандидат адресного исправления обязателен.",
                CandidateRequiredErrorCode);

        // The pending set is WITHDRAWN by the INCOMING candidate OBJECT and not merely read: the right
        // to publish this candidate passes to one call while still under the lock, before the version is registered
        // and before the set is fixed.
        //
        // Why exactly a withdrawal and not a read. With a read, two concurrent calls with ONE AND THE SAME candidate
        // object would both find the set, both register a version and both fix
        // the one set: one lesson would produce two versions of the owner, and the set would be fixed
        // twice. A withdrawal under the lock leaves exactly one publisher, and the losing call gets
        // the NAMED refusal below.
        List<LogicalKnnTrainingExample<string, TOutput>>? pending;

        // The flag "the right to publish THIS OWNER went to exactly this call". By it, below,
        // the losing concurrent call is told from the winner and the right itself is released.
        var ownerPublishRightTaken = false;

        lock (_gate)
        {
            // The own pending set row is withdrawn first: without it there is nothing to publish anyway.
            _pending.Remove(candidate, out pending);

            // The right over the owner is taken ONLY when the own row has been withdrawn: a call without its own set
            // has nothing to publish and no reason to occupy the owner's right.
            if (pending is not null)
            {
                // The right goes to the call that was the first to add the owner's identity to the set.
                ownerPublishRightTaken = _publishingOwners.Add(candidate.Owner.UnitId);

                // The loser RETURNS its withdrawn row under the same lock: its native training
                // is already paid for, the owner's live version was not moved by this call, and there is no reason
                // to lose the set. Without the return a repeated attempt of this candidate would die with the refusal
                // "the set was not found", and the training would have to be paid for again.
                if (!ownerPublishRightTaken)
                    _pending[candidate] = pending;
            }
        }

        // The absence of a pending set is named directly and not published silently. This refusal honestly
        // means "this candidate is no longer here": this writer did not train it, a concurrent
        // publisher has already withdrawn it, a release has withdrawn it, or it is already published, and its lessons
        // must not be fixed a second time.
        if (pending is null)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                $"Обученный набор уроков для этого кандидата владельца '{candidate.Owner.UnitId}' " +
                "не найден: публиковать версию без закрепления его уроков нельзя.",
                PendingLessonsMissingErrorCode);

        // The publication of this owner is already in progress in another call. The refusal names the reason directly
        // and uses the same NAMED code: no new refusal code appears here.
        //
        // The unit registry, the lesson store and training are not touched by a single action of this call.
        if (!ownerPublishRightTaken)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                $"Публикация владельца '{candidate.Owner.UnitId}' уже идёт в другом вызове: " +
                "одновременно публиковать одного владельца нельзя, иначе зарегистрированная память " +
                "и закреплённый действующий набор уроков описывали бы разные исправления. " +
                "Обученный набор этого кандидата сохранён, и его публикацию можно повторить.",
                PendingLessonsMissingErrorCode);

        // External calls come next, and the owner's right must live until they end and then
        // be released on ANY outcome: on success, on any refusal and on an exception. Otherwise
        // the owner would stay occupied forever, and it would be impossible to publish its next
        // correction. The external calls themselves are still outside the lock: no deadlock is introduced here.
        try
        {
            // The owner's LIVE registration is read here, right before publication, and it is read OUTSIDE
            // the lock, in the same order as the other external calls of this section: this read does not
            // introduce a deadlock.
            var liveOwner = _registry.ResolveLatestById<string, TOutput>(candidate.Owner.UnitId);

            // The number of the version being published is computed FROM THE LIVE registration, not taken from the
            // candidate's precomputed field.
            //
            // Why exactly so, in human terms. Two candidates of one owner are trained against ONE
            // live version, so both carry ONE AND THE SAME future version value. The first
            // publication moves the live version, while the second candidate's field stays as it was:
            // without recomputing, the second publication would register the same version string a SECOND time,
            // and the winner's published memory would be silently shadowed by a duplicate number:
            // it would become impossible to tell the owner's two versions apart by number.
            //
            // What this edit is NOT, stated directly: not a single new refusal appears here
            // and not a single publication is forbidden here. The losing concurrent
            // call must still publish AFTER the winner: this is the accepted behaviour of
            // the product, and it is preserved byte for byte. Only the NUMBER under which it
            // is published changes. This is also NOT a comparison of the live registration with the one being corrected:
            // that boundary remains open. The consistency of the pair "version publication and set fixing"
            // is also not achieved by this recomputation of the number: it is held by the registration cancellation below.
            var versionToPublish = liveOwner.IsSuccess && liveOwner.Value is not null
                // The live registration is read: the next number is computed by THE SAME single
                // next-version helper by which it was computed when the candidate was prepared.
                ? NextVersion(liveOwner.Value.Descriptor.Version)
                // There is no live registration at all: there is nothing to count from, and exactly the candidate field
                // that was published before this edit is published. The former behaviour is preserved
                // byte for byte, including an unusable version form, which the registry rejects itself.
                : candidate.NextVersion;

            // REGULAR version publication: an ordinary unit registration in the product registry. Exactly
            // the chosen owner, its role and its domain are published: there is not a single foreign identity here.
            //
            // The registration goes through the COMPENSATABLE form of the same product registry member: the ordinary Register
            // calls exactly it inside itself and differs only in that it does not hand out the cancelling
            // mark. The input list here is byte for byte the same, so not a single new input check and
            // not a single new refusal code appears with this edit.
            var registered = _registry.RegisterCompensatable<string, TOutput>(
                candidate.Owner.UnitId,
                candidate.Owner.UnitRole,
                candidate.Owner.DomainTag,
                // The recomputed number is published: from the live version when there is one, and the candidate's
                // field when there is no live registration.
                versionToPublish,
                LogicalUnitTrustState.Trusted,
                isLearned: true,
                candidate.CorrectedUnit);

            // A registration refusal is returned in the same envelope, and the pending set is NOT fixed:
            // the owner's former lessons stay active.
            if (!registered.IsSuccess)
            {
                // The withdrawn row is RETURNED: the owner's live version has not moved, the former
                // lessons stay active, and the candidate is still fit for a repeated publication.
                // Without the return a repeated attempt of the same candidate would die with the refusal "the set was not found"
                // and would take away the already paid-for native training.
                lock (_gate)
                    _pending[candidate] = pending;

                // What goes out is precisely the registration refusal, not the refusal of a missing set.
                return registered.MapError<AddressedCorrectionOwnerIdentity>();
            }

            // The description of the published version comes from the registry itself, not from the candidate's fields.
            var descriptor = registered.Value!.Descriptor;

            // The cancelling mark of EXACTLY THIS registration: by it, below, exactly this registry
            // entry is removed. This mark does not touch a foreign version of the owner, the owner's former entry or
            // a neighbouring owner's entry, because it identifies its own pair "description and memory object".
            var registrationToken = registered.Value!.Token;

            // ONLY NOW, after a successful registration, does the trained set become active.
            var committed = _lessonStore.CommitOwnerLessons(descriptor.UnitId, pending);

            // A failure of the fixing is not hushed up, and now it leaves no divergence of the pair.
            //
            // WHAT THE CODE DOES HERE NOW, stated directly. Publishing a correction consists of TWO
            // external actions: the owner's new memory is registered in the unit registry, and the new
            // lesson set is fixed in the store as active. If the second action refused,
            // the first is CANCELLED by the cancelling mark of this same registration. Therefore the product no longer
            // stays in the state "the version is published, but ANOTHER set remained active", in which
            // it would serve a memory trained on one set while considering another one active.
            //
            // On a SUCCESSFUL cancellation the owner's live version has not moved after all, the former lessons
            // remained active, and the withdrawn pending set row is RETURNED, in exactly the same order
            // as on a registration refusal above. The candidate is fit for a repeated publication, and the already
            // paid-for native training is not lost.
            //
            // WHAT AN UNSUCCESSFUL CANCELLATION MEANS, stated from what the registry itself does and not from a guess.
            // The cancellation answers "no" in exactly two places of its own: there is no mark at all or it was issued
            // by ANOTHER registry, and the pair "description and memory object" is NOT FOUND in the registry table.
            // The case "the entry is in place but could not be removed" does not exist in the registry at all: inside the
            // lock a found pair is always withdrawn. The first place is unreachable on THIS call, and both of its
            // halves are closed separately. The mark cannot be FOREIGN: it is cancelled by the very same
            // registry object that issued it, which is one and the same registry field of this writer.
            // Nor can the mark be NULL: the contract record of a compensatable registration
            // `LogicalUnitCompensatableRegistration` declares its mark member non-nullable,
            // there is one maker of the mark in the whole product, the registry's own compensatable registration,
            // and here the mark is taken from the result of the registration whose success has already been checked above.
            // So here "no" means exactly one thing: THIS ENTRY IS NO LONGER IN THE REGISTRY, and the state of another
            // publisher has become the owner's live version. It must not be said in this case that "the version
            // is actually published": the entry is precisely what is missing. Our entry can be removed
            // only by a replacement of the registration by a successor, and its only caller in the product is the narrow
            // transformer-based correction writer, which removes exactly the registration order number
            // that it itself corrects. Loading saved entries cannot remove our
            // entry: in the live product it APPENDS everywhere, and it replaces the table only on
            // one-off test registries created on the spot.
            //
            // WHAT REMAINED OPEN, stated directly. On an unsuccessful cancellation the lesson set remained
            // NOT fixed, no durable application mark appears, the next attempt of the same
            // lesson will die on the comparison of a stale version, and the withdrawn row is NOT returned: this call
            // can no longer prove that the owner's live registration is the very one on which
            // its candidate was trained, and a repeated publication of THIS SAME candidate would fix its
            // set ON TOP OF a state that another publisher has already established. The paid-for native
            // training of this candidate is lost here, and this is still an OPEN boundary. The former
            // explanation named "a second version for one lesson" as the reason; after the recomputation of the number from
            // the live registration above this is no longer true: the number of a repeated publication would be new, and
            // only one real harm remains: fixing the set on top of a newer state.
            // Nor does this edit give common atomicity of files and registries or resistance
            // to a process crash.
            if (!committed.IsSuccess)
            {
                // Cancellation of EXACTLY this registration. Success means that the published memory of this
                // candidate is no longer in the registry and the former version has again become the owner's live version.
                var registrationRolledBack = _registry.Rollback(registrationToken);

                // Returning the row is allowed ONLY on a successful cancellation: otherwise our entry is no longer
                // in the registry, the owner's live registration has moved ahead, and a repeated publication of this
                // candidate would lay its set on top of a newer, foreign state.
                if (registrationRolledBack)
                {
                    // The withdrawn row is RETURNED under the same lock as on a registration refusal.
                    lock (_gate)
                        _pending[candidate] = pending;
                }

                // What goes out is precisely the fixing refusal: the caller learns the reason as before.
                return committed.MapError<AddressedCorrectionOwnerIdentity>();
            }

            // There is no longer any pending row to withdraw here: the right to this candidate was withdrawn back before
            // the version was registered, and a second publisher did not get it.

            // The identity of the published owner is assembled from its description in the registry.
            return OperationResult<AddressedCorrectionOwnerIdentity>.Ok(
                new AddressedCorrectionOwnerIdentity(
                    descriptor.DomainTag,
                    // The ranking rule catalog profile equals the owner's domain: this is the same
                    // product invariant that the addressed correction linkage requires.
                    descriptor.DomainTag,
                    descriptor.UnitId,
                    descriptor.UnitRole,
                    descriptor.Version,
                    descriptor.RegistrationOrder,
                    ComposePublishedOwnerIdentity(descriptor)));
        }
        finally
        {
            // The right over the owner is released here and only here: the next correction
            // of this owner must be publishable, however the current call ends.
            lock (_gate)
                _publishingOwners.Remove(candidate.Owner.UnitId);
        }
    }

    // The same actual input: the same length and the same features in the same order.
    private static bool SamePredicateContext(string[] stored, string[] delivered)
    {
        // A different length is already another context; there is nothing further to compare.
        if (stored.Length != delivered.Length)
            return false;

        // Each feature is compared byte by byte, without case normalisation: the case is part of the input here.
        for (var index = 0; index < stored.Length; index++)
        {
            // The first mismatch means that this is not the same output input.
            if (!string.Equals(stored[index], delivered[index], StringComparison.Ordinal))
                return false;
        }

        // All features matched: the lesson context and the output context are one and the same.
        return true;
    }

    // Provenance of the corrected row: the applicable evidence of the source stays, the evidence of the wrong
    // answer is thrown out, the provenance of the current correction is added explicitly.
    private static string[] ComposeCorrectedEvidence<TOutput>(
        string[] storedEvidence,
        TOutput previousOutput,
        TOutput deliveredAnswer,
        string correctedExampleId)
    {
        // The provenance of exactly this correction, not of the former answer.
        var correctionProvenance = "correction:" + correctedExampleId;

        // Our own list: only evidence that does not prove the former wrong answer will go into it.
        var kept = new List<string>(storedEvidence.Length + 1);

        // Each stored piece of evidence either stays as provenance or is discarded.
        foreach (var evidenceId in storedEvidence)
        {
            // An empty evidence element does not become provenance of the corrected answer.
            if (evidenceId is null)
                continue;

            // Evidence that names the former wrong answer does not relate to the new answer.
            if (EvidenceProvesWrongAnswer(evidenceId, previousOutput, deliveredAnswer))
                continue;

            // A repeat of the same evidence is not put in a second time.
            if (!kept.Contains(evidenceId))
                kept.Add(evidenceId);
        }

        // The correction is named by its own provenance if that was not yet among the applicable evidence.
        if (!kept.Contains(correctionProvenance))
            kept.Add(correctionProvenance);

        // What goes out is our own array, neither the list nor the array of the old row.
        return kept.ToArray();
    }

    // Evidence proves the former wrong answer if it names its text.
    private static bool EvidenceProvesWrongAnswer<TOutput>(
        string evidenceId,
        TOutput previousOutput,
        TOutput deliveredAnswer)
    {
        // The former lesson answer is a string: we compare the evidence with this text.
        if (previousOutput is string previousAnswer && EvidenceCitesAnswer(evidenceId, previousAnswer))
            return true;

        // The answer that the user saw may also be named by evidence. For a string this is the same prohibition.
        if (deliveredAnswer is string shownAnswer && EvidenceCitesAnswer(evidenceId, shownAnswer))
            return true;

        // Another kind of answer gives no evidence text of its own, and it must not be invented here.
        return false;
    }

    // Evidence names an answer if it equals its text or carries it after an answer label.
    private static bool EvidenceCitesAnswer(string evidenceId, string answer)
        // Three forms of one and the same reference to the answer text. Other evidence is not included here.
        => string.Equals(evidenceId, answer, StringComparison.Ordinal) ||
           string.Equals(evidenceId, "answer:" + answer, StringComparison.Ordinal) ||
           string.Equals(evidenceId, "evidence:" + answer, StringComparison.Ordinal);

    // The owner's next version. The rule is simple and predictable: the third component grows by one.
    //
    // Why exactly so. The owner's version is the state identity by which the linkage tells
    // a live version from a stale one. An unusable version form is not guessed: it gets an explicit
    // suffix mark by which a person sees that the original version had no components.
    private static string NextVersion(string version)
    {
        // The version is split at the dots in the invariant form: the number separators of the machine's locale
        // must not get in here.
        var parts = version.Split('.');

        // Three components is the ordinary case, and only the last one grows.
        if (parts.Length == 3 &&
            int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var patch))
            return string.Create(
                CultureInfo.InvariantCulture,
                $"{parts[0]}.{parts[1]}.{patch + 1}");

        // Any other version form gets a correction mark appended and is not rewritten.
        return version + "-corrected";
    }

    // The identity of the published owner to return to the linkage.
    //
    // What this is NOT: it is NOT a fingerprint of the trained state and NOT proof that the state is
    // preserved byte for byte. It is the identity of the owner's published PLACE, assembled from its
    // description in the registry by an unambiguous encoding of the fields.
    private static string ComposePublishedOwnerIdentity(LogicalUnitDescriptor descriptor)
    {
        // The stream's purpose label names exactly the published owner of addressed correction.
        var writer = new UnambiguousFieldEncoding.Writer("knn-addressed-correction-published-owner");

        // The identity includes the model, the role, the domain, the version and the registration order number.
        writer.WriteField(descriptor.UnitId)
              .WriteField(descriptor.UnitRole)
              .WriteField(descriptor.DomainTag)
              .WriteField(descriptor.Version)
              .WriteField(descriptor.RegistrationOrder.ToString(CultureInfo.InvariantCulture));

        // The fingerprint of the fields is itself the opaque place identity string.
        return writer.Digest();
    }
}

// Application point: one live output ledger serves both the shown answer and its confirmation.
//
// THIS IS THE MAIN THING ASSEMBLED HERE. One and the same ledger object is given to the output operation (through
// the property below) and is used by the confirmation operation (through the method below). Two different ledgers
// would lose the output address: the output record would land in the first ledger, while the confirmation would
// look for it in the second, would not find it and would answer with the refusal "the output is not remembered",
// or, worse, the lesson would go into a foreign memory. Therefore there is one ledger here, it is created
// in the constructor and is no longer rebuilt.
public sealed class AnsweredDeliveryCorrectionApplication<TOutput>
{
    // The owner directory, the lesson writer and the addressed correction linkage are NOT held as fields:
    // after the ledger is assembled nobody reads them, and superfluous state would only give a reason
    // to rebuild the ledger a second time. They live as local values inside the constructor below, and
    // exactly one ledger is open to the outside.

    // Attaching the profile selection path a second time is forbidden.
    public const string ProfileRoutedContinuationAlreadyAttachedErrorCode =
        "ANSWERED_DELIVERY_PROFILE_ROUTED_CONTINUATION_ALREADY_ATTACHED";

    // EXACTLY ONE output ledger for both operations. The field is read-only: there is nothing to rebuild it with.
    private readonly KnnAnsweredDeliveryLedger<TOutput> _ledger;

    // The owner's lesson store: it is exposed for registering owners.
    private readonly IAddressedCorrectionLessonStore<TOutput> _lessonStore;

    // The narrow writer of an ordinary owner, if the session passed one.
    private readonly TransformerEmbeddingKnnAddressedCorrectionWriter? _transformerOwnerWriter;

    // The writer that the linkage received: the general one or the fork of two paths.
    private readonly IAddressedCorrectionWriter<TOutput> _routedWriter;

    // The narrow path from the trained profile choice to the output address, attached once after
    // the registries are restored. The only entry is AttachProfileRoutedContinuation below.
    //
    // Why it lives HERE, next to the single ledger. The output address and the confirmation must
    // use ONE ledger; if the trained profile choice came from another object,
    // the caller could join the router's decision with a second ledger, and the output address
    // would be lost again. Therefore the source of the address and the single ledger stand side by side.
    //
    // What this is NOT: neither training, nor scenario permission, nor a second profile selector.
    private KnnProfileRoutedOwnerContinuation? _profileRoutedContinuation;

    // The application point is assembled from the unit registry, the lesson store and the directory of marks.
    public AnsweredDeliveryCorrectionApplication(
        InMemoryLogicalUnitRegistry registry,
        IAddressedCorrectionLessonStore<TOutput> lessonStore,
        string journalRoot,
        // The narrow writer of an ordinary owner. Its absence leaves the former general path.
        TransformerEmbeddingKnnAddressedCorrectionWriter? transformerOwnerWriter = null)
    {
        // The registry is mandatory: owners are read from it and new versions are published into it.
        if (registry is null)
            throw new ArgumentNullException(nameof(registry));

        // The lesson store is mandatory: without it the writer has nothing to retrain.
        _lessonStore = lessonStore ?? throw new ArgumentNullException(nameof(lessonStore));

        // The narrow writer is suitable only for the string output of an ordinary owner.
        if (transformerOwnerWriter is not null && typeof(TOutput) != typeof(string))
            throw new ArgumentException(
                "Обычный владелец на преобразователе продолжается только для строкового ответа.",
                nameof(transformerOwnerWriter));

        // The same narrow writer that creation and restoration admit.
        _transformerOwnerWriter = transformerOwnerWriter;


        // The owner directory is created here, at the single point of assembly.
        var directory = new LogicalUnitRegistryAddressedCorrectionDirectory<TOutput>(registry);

        // The general writer is created right here and receives the same registry and the same store.
        var genericWriter = new RegistryAddressedCorrectionWriter<TOutput>(registry, _lessonStore);

        // Without a narrow writer the linkage works as before, only by the general path.
        if (transformerOwnerWriter is null)
        {
            // The general writer remains the only one.
            _routedWriter = genericWriter;
        }
        else
        {
            // Two paths: the general nearest-neighbour block and the ordinary transformer-based owner.
            var routed = new AddressedCorrectionOwnerWriter(
                (RegistryAddressedCorrectionWriter<string>)(object)genericWriter,
                transformerOwnerWriter);

            // The string output linkage receives this fork.
            _routedWriter = (IAddressedCorrectionWriter<TOutput>)(object)routed;
        }

        // The addressed correction linkage receives the directory of owners, the writer and the directory of marks.
        var coordinator = new KnnAddressedCorrectionCoordinator<TOutput>(directory, _routedWriter, journalRoot);

        // And exactly one output ledger for both operations: output and confirmation.
        _ledger = new KnnAnsweredDeliveryLedger<TOutput>(directory, coordinator);
    }

    // The narrow writer of an ordinary owner, if the session assembled one.
    public TransformerEmbeddingKnnAddressedCorrectionWriter? TransformerOwnerWriter => _transformerOwnerWriter;

    // The writer through which the linkage brings the lesson home. Needed by the acceptance of the fork.
    internal IAddressedCorrectionWriter<TOutput> RoutedCorrectionWriter => _routedWriter;

    // The output ledger that is given to the OUTPUT OPERATION: to the capability trainer and the flow factory.
    //
    // This is the very same field through which the confirmation below goes. The property only reads the field and
    // does NOT create a new ledger: a new ledger on every read would mean that output and
    // confirmation use different objects, and the output address would be lost.
    public IAnsweredDeliveryLedger<TOutput> Ledger => _ledger;

    // The owner's lesson store: owners and their active lessons are registered through it.
    public IAddressedCorrectionLessonStore<TOutput> LessonStore => _lessonStore;

    // Attach the narrow path of the trained profile choice ONCE, after the registries are restored.
    //
    // Why this is a separate move and not a constructor parameter. The profile bindings are created on top of
    // the owners that this session restored, and restoration goes AFTER the application point
    // is assembled: the restored flow factory must receive the same single output
    // ledger. Therefore the selection path is attached after loading, and it is attached exactly once.
    //
    // The output ledger is NOT rebuilt in the process: only the source of the address is attached. No second
    // ledger and no second router appear here.
    public OperationResult<bool> AttachProfileRoutedContinuation(
        KnnProfileRoutedOwnerContinuation continuation)
    {
        // A null path is not replaced by an invented one.
        if (continuation is null)
            return OperationResult<bool>.Fail(
                "Узкий путь обученного выбора профиля обязателен.",
                KnnProfileRoutedOwnerContinuation.PreconditionRequiredErrorCode);

        // A repeated attachment is forbidden: otherwise the output address could change on the fly.
        if (_profileRoutedContinuation is not null)
            return OperationResult<bool>.Fail(
                "Узкий путь обученного выбора профиля уже подключён к этой точке приложения.",
                ProfileRoutedContinuationAlreadyAttachedErrorCode);

        // From here on it is this very path that names the output address.
        _profileRoutedContinuation = continuation;
        return OperationResult<bool>.Ok(true);
    }

    // Name the address of an ordinary output for the owner chosen by the trained profile router.
    //
    // This is a READ of the trained decision and of the already verified binding, not training: neither Train nor
    // a manifest write is called here. The caller passes the obtained address into THE SAME output ledger
    // below, so the subsequent confirmation finds this output and trains exactly the chosen unit.
    public OperationResult<KnnProfileRoutedOwner> SelectProfileRoutedOwner(string? request)
        // Without a passed selection path the refusal is named before any work and does not guess the recipient.
        => _profileRoutedContinuation is null
            ? OperationResult<KnnProfileRoutedOwner>.Fail(
                "Узкий путь обученного выбора профиля этой точке приложения не передан.",
                KnnProfileRoutedOwnerContinuation.PreconditionRequiredErrorCode)
            : _profileRoutedContinuation.SelectOwnerForContinuation(request);

    // Confirm the answer shown to the user and bring the correcting lesson to its owner.
    //
    // The confirmation goes through THE SAME ledger object that is given to the output operations: it is there
    // that the output record with the identity of the chosen recipient lies.
    public Task<OperationResult<AddressedCorrectionReceipt>> ConfirmShownAnswerAsync(
        string runId,
        string deliveryId,
        string feedbackId,
        string correctedExampleId,
        TOutput correctedAnswer,
        CancellationToken cancellationToken = default)
        // From here on the existing path works: the ledger finds the output and passes it to the linkage.
        => _ledger.ApplyConfirmedCorrectionAsync(
            runId,
            deliveryId,
            feedbackId,
            correctedExampleId,
            correctedAnswer,
            cancellationToken);
}
