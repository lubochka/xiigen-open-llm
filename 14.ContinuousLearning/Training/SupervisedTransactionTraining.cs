// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using AgentInfrastructure;

/// <summary>
/// The input of one training step of supervised-only training: the already verified
/// typed admission, the own handle of the supervised training transaction and
/// an independent incremental training session created by the continuation descriptor.
/// </summary>
/// <remarks>
/// This type grants nothing and writes nothing to disk. It only ties
/// three already accepted owners together, so that the new sibling method of
/// the incremental trainer has one typed argument instead of three.
///
/// The session arrives from outside deliberately. The session factory creates a supervised
/// continuation in its own separate way, which receives the continuation descriptor and
/// not the domain; this descriptor is read by the server configuration and its coordinator, so
/// it is they that create the session, and the trainer receives it already created. The trainer
/// does not take its freshness on trust: before attaching the adapter
/// it checks itself that there are no adapter names on the model yet and that the live
/// optimizer has not accumulated anything yet.
/// </remarks>
public sealed class SupervisedTransactionTrainingRequest
{
    // The input is assembled once and does not change afterwards.
    public SupervisedTransactionTrainingRequest(
        RepositoryOwnedSupervisedAdmissionPlan? admission,
        SupervisedTrainingTransactionLeaf? transaction,
        IncrementalTrainingSession? session)
    {
        // The already verified typed supervised training admission.
        Admission = admission;
        // The own handle of the supervised training transaction: its leaf and reservation.
        Transaction = transaction;
        // The independent incremental training session of this continuation.
        Session = session;
        Progress = new SupervisedTrainingExecutionProgress(admission?.AdmittedLessons.Select(row => row.RowId).ToArray() ?? []);
    }

    /// <summary>The already verified supervised-only training admission.</summary>
    public RepositoryOwnedSupervisedAdmissionPlan? Admission { get; }

    /// <summary>Handle of the supervised training transaction.</summary>
    public SupervisedTrainingTransactionLeaf? Transaction { get; }

    /// <summary>The incremental training session of this continuation.</summary>
    public IncrementalTrainingSession? Session { get; }
    public SupervisedTrainingExecutionProgress Progress { get; }
}

/// <summary>One producer records successful native step returns; admission never increments it.</summary>
public sealed class SupervisedTrainingExecutionProgress
{
    private readonly string[] _rowIds;
    private int _completed;
    internal SupervisedTrainingExecutionProgress(IReadOnlyList<string> rowIds) => _rowIds = rowIds.ToArray();
    internal void StepCompleted(int index, float loss)
    {
        if (index != _completed || index >= _rowIds.Length || !float.IsFinite(loss))
            throw new InvalidOperationException("SFT_STEP_COMPLETION_ORDER_INVALID");
        _completed++;
    }
    public SupervisedTrainingExecutionReport Snapshot() => new(_completed,
        Array.AsReadOnly(_rowIds.Take(_completed).ToArray()),
        Array.AsReadOnly(_rowIds.Skip(_completed).ToArray()));
}

/// <summary>Completed rows and not-reached rows are distinct from admitted and deferred.</summary>
public sealed record SupervisedTrainingExecutionReport(int CompletedUpdateCount,
    IReadOnlyList<string> CompletedRowIds, IReadOnlyList<string> NotReachedRowIds);

/// <summary>
/// Receipt of one training step of supervised-only training: exactly what was
/// done, on which material, and what the three different step scales turned out to be.
/// </summary>
/// <remarks>
/// The receipt exists so that what is observable from outside is not promises but
/// numbers: presented, admitted, deferred, training updates performed. These are
/// four different fields, and none of them replaces another. The parent step, the child
/// checkpoint step and the optimizer step also lie in separate fields:
/// the checkpoint repository scale and the optimizer scale are not merged, per item 5 of section
/// 3.3 of the card.
///
/// There is no publication in the receipt: this slice takes the path up to a real training
/// step and stops there. Writing the transaction parts, accepting the candidate and
/// publishing the checkpoint belong to their own owners.
/// </remarks>
public sealed class SupervisedTransactionTrainingReceipt
{
    /// <summary>
    /// There is no grant of the configuration owner for exactly this material. The code is taken from
    /// the accepted admission, not invented anew: the refusal reason is the very same.
    /// </summary>
    public const string AdmissionRequiredCode =
        RepositoryOwnedSupervisedTrainingAdmission.AdmissionRequiredCode;

    /// <summary>The handle of the supervised training transaction was not presented.</summary>
    public const string TransactionRequiredCode =
        "SFT_TRAINING_TRANSACTION_REQUIRED";

    /// <summary>The incremental training session was not presented.</summary>
    public const string SessionRequiredCode = "SFT_TRAINING_SESSION_REQUIRED";

    /// <summary>
    /// The adapter is already attached to the session model: the final
    /// attachment by this trainer would turn out to be the second one, not the final one.
    /// </summary>
    public const string SessionAlreadyAttachedCode =
        "SFT_TRAINING_SESSION_ALREADY_ATTACHED";

    /// <summary>
    /// The live optimizer of the session has already accumulated something before the attachment: such
    /// a session is not independent and cannot be a continuation of someone else's state.
    /// </summary>
    public const string SessionOptimizerNotFreshCode =
        "SFT_TRAINING_SESSION_OPTIMIZER_NOT_FRESH";

    /// <summary>The admission and the continuation record name different material.</summary>
    public const string ContinuationMismatchCode =
        "SFT_TRAINING_CONTINUATION_MISMATCH";

    /// <summary>The transaction handle names another domain or another parent.</summary>
    public const string TransactionMismatchCode =
        "SFT_TRAINING_TRANSACTION_MISMATCH";

    /// <summary>The trainer's adapter is not the one under which the state was written.</summary>
    public const string AdapterIdentityMismatchCode =
        "SFT_TRAINING_ADAPTER_IDENTITY_MISMATCH";

    /// <summary>The adapter did not attach or the parent snapshot is unusable.</summary>
    public const string AttachmentFailedCode = "SFT_TRAINING_ATTACHMENT_FAILED";

    /// <summary>The attachment did not yield a single adapter parameter.</summary>
    public const string NoAdapterParameterCode =
        "SFT_TRAINING_NO_ADAPTER_PARAMETER";

    /// <summary>The training step was not performed.</summary>
    public const string StepFailedCode = "SFT_TRAINING_STEP_FAILED";

    /// <summary>The frozen base changed during the training step.</summary>
    public const string BaseMutationCode =
        "SFT_TRAINING_BASE_PARAMETER_MUTATION_DETECTED";

    /// <summary>The training step produced a non-finite value in an adapter parameter.</summary>
    public const string NonFiniteCode = "SFT_TRAINING_NON_FINITE_PARAMETER";

    /// <summary>The adapter parameters did not change after the step.</summary>
    public const string NoAdapterUpdateCode = "SFT_TRAINING_NO_ADAPTER_UPDATE";

    /// <summary>
    /// After training the optimizer step did not grow by exactly the number of admitted
    /// lessons: there were fewer or more updates than lessons.
    /// </summary>
    public const string OptimizerStepNotAdvancedCode =
        "SFT_TRAINING_OPTIMIZER_STEP_NOT_ADVANCED";

    // The receipt is assembled only by the trainer itself and only after all checks.
    internal SupervisedTransactionTrainingReceipt(
        SupervisedContinuationResumeReceipt resumeReceipt,
        string transactionId,
        string admittedBatchSha256,
        int presentedLessonCount,
        int admittedLessonCount,
        int deferredLessonCount,
        int performedSupervisedUpdateCount,
        int parentCheckpointStep,
        int childCheckpointStep,
        int cursor,
        int optimizerStepBeforeTraining,
        int optimizerStepAfterTraining,
        int adapterParameterCount,
        IReadOnlyList<float> supervisedLosses)
    {
        // Observable receipt of the resumption: the order of the five steps before training.
        ResumeReceipt = resumeReceipt;
        // Identity of the training transaction to which this training step is bound.
        TransactionId = transactionId;
        // The hash of the executable set: only the admitted lessons and their framing.
        AdmittedBatchSha256 = admittedBatchSha256;
        // How many lesson rows were presented to the admission, including the deferred ones.
        PresentedLessonCount = presentedLessonCount;
        // How many lesson rows the admission admitted to training.
        AdmittedLessonCount = admittedLessonCount;
        // How many lesson rows the admission deferred because of length.
        DeferredLessonCount = deferredLessonCount;
        // How many training updates of the model were actually performed.
        PerformedSupervisedUpdateCount = performedSupervisedUpdateCount;
        // The parent step in the scale of the checkpoint store.
        ParentCheckpointStep = parentCheckpointStep;
        // The step of the child checkpoint: the parent step plus one.
        ChildCheckpointStep = childCheckpointStep;
        // The cursor of the sealed set from which this call went.
        Cursor = cursor;
        // The optimizer step before the training step: the transferred value.
        OptimizerStepBeforeTraining = optimizerStepBeforeTraining;
        // The optimizer step after the training step: its own, third scale.
        OptimizerStepAfterTraining = optimizerStepAfterTraining;
        // How many adapter parameters took part in training.
        AdapterParameterCount = adapterParameterCount;
        // Losses, one per lesson, in the original order of the lessons.
        SupervisedLosses = supervisedLosses;
    }

    /// <summary>Receipt of the resumption obtained before the training step.</summary>
    public SupervisedContinuationResumeReceipt ResumeReceipt { get; }

    /// <summary>Identity of the supervised training transaction.</summary>
    public string TransactionId { get; }

    /// <summary>Fingerprint of the set of admitted lessons being executed.</summary>
    public string AdmittedBatchSha256 { get; }

    /// <summary>Number of lesson rows presented to the admission.</summary>
    public int PresentedLessonCount { get; }

    /// <summary>Number of admitted lesson rows.</summary>
    public int AdmittedLessonCount { get; }

    /// <summary>Number of deferred lesson rows.</summary>
    public int DeferredLessonCount { get; }

    /// <summary>Number of training updates of the model performed.</summary>
    public int PerformedSupervisedUpdateCount { get; }

    /// <summary>The parent step in the scale of the checkpoint store.</summary>
    public int ParentCheckpointStep { get; }

    /// <summary>Step of the child checkpoint on the same scale.</summary>
    public int ChildCheckpointStep { get; }

    /// <summary>The cursor of the sealed set on this call.</summary>
    public int Cursor { get; }

    /// <summary>Optimizer step before the training step.</summary>
    public int OptimizerStepBeforeTraining { get; }

    /// <summary>Optimizer step after the training step.</summary>
    public int OptimizerStepAfterTraining { get; }

    /// <summary>Number of adapter parameters that took part in training.</summary>
    public int AdapterParameterCount { get; }

    /// <summary>Losses, one per lesson, in the original order.</summary>
    public IReadOnlyList<float> SupervisedLosses { get; }

    /// <summary>
    /// How many preference training transactions this path opened. There are zero: the preference
    /// training path is not engaged here by a single line, neither an empty nor
    /// a zero preference transaction is created, and its guards remain its own.
    /// </summary>
    public int OpenedPreferenceTransactionCount => 0;

    /// <summary>
    /// How many preference training updates this path performed. There are zero:
    /// it goes its own way and does not call the former training core.
    /// </summary>
    public int PerformedPreferenceUpdateCount => 0;

    /// <summary>
    /// How many checkpoints this path published. There are zero: the slice takes
    /// the path up to a real training step, while writing the transaction parts, accepting
    /// the candidate and publication belong to their own owners.
    /// </summary>
    public int PublishedCheckpointCount => 0;
}
