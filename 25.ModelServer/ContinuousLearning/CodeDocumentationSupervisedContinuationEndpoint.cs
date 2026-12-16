// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ModelServer;

using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// A request to continue supervised-only training. It has exactly one field:
/// an opaque selection from the directory owned by the server.
/// </summary>
/// <remarks>
/// The contents of this type are the request contract itself: there is no domain, paths, model, mode,
/// raw lessons or optimizer flags here, and there cannot be. A superfluous field
/// in the request body is not silently ignored but rejected: parsing goes with a strict
/// setting that forbids unknown members.
/// </remarks>
internal sealed record CodeDocumentationSupervisedContinuationRequestV1(
    string? Selector);

/// <summary>
/// The response of the server endpoint for supervised training continuation. It carries
/// the coordinator's receipt into network form and adds nothing to it.
/// </summary>
/// <remarks>
/// The flag of unimplemented publication and the number of published checkpoints
/// are carried over as is: the endpoint does not pretend to publish and does not pass off
/// a training step as a published checkpoint.
/// </remarks>
internal sealed record CodeDocumentationSupervisedContinuationResponseV1(
    bool IsSuccess,
    string ErrorCode,
    string ErrorMessage,
    string? Selector,
    string? Outcome,
    string? TransactionId,
    int? ParentCheckpointStep,
    int? ChildCheckpointStep,
    int? Cursor,
    int PerformedSupervisedUpdateCount,
    int PublishedCheckpointCount,
    int OpenedPreferenceTransactionCount,
    bool PublicationNotImplemented,
    string? PublicationNotImplementedCode,
    IReadOnlyList<string>? CompletedSteps,
    ContinuousLearning.RepositoryOwnedSupervisedAdmissionReport? Admission = null,
    ContinuousLearning.SupervisedTrainingExecutionReport? Execution = null) // The producer's data, including an unfinished series.
{
    public int? PresentedLessonCount => Admission?.PresentedCount; // What was not measured on replay stays null.
    public int? AdmittedLessonCount => Admission?.AdmittedCount; // Admitted rows do not stand in for completed updates.
    public int? DeferredLessonCount => Admission?.DeferredCount; // Deferred rows are visible to an ordinary HTTP consumer.
    /// <summary>
    /// Assembles a refusal response from a named code and a human message.
    /// </summary>
    /// <remarks>
    /// There is deliberately no result wrapper here: this is exactly the form of the refusal
    /// response of the neighbouring single-lesson server endpoint, where such a builder
    /// cannot refuse and therefore does not return a wrapper.
    /// </remarks>
    internal static CodeDocumentationSupervisedContinuationResponseV1 Failure(
        string errorCode,
        string errorMessage)
        // A refusal carries not a single receipt field: it has no receipt.
        => new(
            // A refusal is not a success.
            IsSuccess: false,
            // The named refusal code is carried over as is.
            ErrorCode: errorCode,
            // The human refusal message is carried over as is.
            ErrorMessage: errorMessage,
            // There is no selection in a refusal: it might not have been resolved.
            Selector: null,
            // A refusal has no outcome.
            Outcome: null,
            // A refusal has no training transaction.
            TransactionId: null,
            // A refusal has no parent step.
            ParentCheckpointStep: null,
            // A refusal has no child checkpoint step.
            ChildCheckpointStep: null,
            // A refusal has no cursor.
            Cursor: null,
            // A refusal made no training updates.
            PerformedSupervisedUpdateCount: 0,
            // A refusal published no checkpoints.
            PublishedCheckpointCount: 0,
            // A refusal opened no preference training transactions.
            OpenedPreferenceTransactionCount: 0,
            // A refusal by itself does not mean that publication is not implemented.
            PublicationNotImplemented: false,
            PublicationNotImplementedCode: string.Empty,
            // No coordinator steps are listed for a refusal.
            CompletedSteps: null);

    /// <summary>
    /// Assembles a successful response from the coordinator's receipt. The numbers and flags
    /// are taken from the receipt, not computed anew here.
    /// </summary>
    internal static CodeDocumentationSupervisedContinuationResponseV1 Success(
        CodeDocumentationSupervisedContinuationReceipt receipt)
        // The receipt is carried into network form field by field.
        => new(
            // The call succeeded.
            IsSuccess: receipt.Outcome != CodeDocumentationSupervisedContinuationOutcome.Failed,
            // A success has no refusal code, so the field is empty.
            ErrorCode: receipt.ErrorCode,
            // A success has no refusal message, so the field is empty.
            ErrorMessage: receipt.ErrorMessage,
            // The opaque selection of this call.
            Selector: receipt.Selector,
            // The call outcome by the name of its typed value.
            Outcome: receipt.Outcome == CodeDocumentationSupervisedContinuationOutcome.DeferredOnly
                ? ContinuousLearning.RepositoryOwnedSupervisedTrainingAdmission.DeferredOnlyCode
                : receipt.Outcome.ToString(), // The public all-deferred outcome keeps the contractual name DEFERRED_ONLY.
            // Identity of the supervised training transaction.
            TransactionId: receipt.TransactionId,
            // The parent step in the scale of the checkpoint store.
            ParentCheckpointStep: receipt.ParentCheckpointStep,
            // The child checkpoint step on the same scale.
            ChildCheckpointStep: receipt.ChildCheckpointStep,
            // The cursor of the sealed set on this call.
            Cursor: receipt.Cursor,
            // How many training updates were actually performed.
            PerformedSupervisedUpdateCount:
                receipt.PerformedSupervisedUpdateCount,
            // How many checkpoints were published on this call.
            PublishedCheckpointCount: receipt.PublishedCheckpointCount,
            // How many preference training transactions were opened: there are zero.
            OpenedPreferenceTransactionCount:
                receipt.OpenedPreferenceTransactionCount,
            // The typed flag of unimplemented publication.
            PublicationNotImplemented: receipt.PublicationNotImplemented,
            // The named code of unimplemented publication.
            PublicationNotImplementedCode:
                receipt.PublicationNotImplementedCode,
            // The completed coordinator steps in their actual order.
            CompletedSteps: receipt.CompletedSteps
                .Select(step => step.ToString())
                .ToArray(),
            Admission: receipt.AdmissionReport, Execution: receipt.ExecutionReport); // The result of the real producer is passed.
}

/// <summary>
/// The server endpoint for supervised-only training continuation. It
/// registers one request path and calls the accepted coordinator.
/// </summary>
/// <remarks>
/// This is a thin adapter and nothing more: it parses the request body, takes
/// the coordinator from the service composition and carries its receipt or its named refusal
/// into network form. It makes no decisions about admission, the parent, the lesson set or the
/// training step: all of them belong to the coordinator.
///
/// The request carries ONLY an opaque selection from the directory owned by the server.
/// From outside this endpoint accepts neither a domain, nor paths, nor a model, nor a mode, nor raw
/// lessons, nor optimizer flags, and a superfluous field in the body is not
/// silently ignored but rejected by strict parsing.
///
/// The node's existing access checks are preserved because the path is registered
/// in the same registration region of the server's main file as the neighbouring continuous
/// learning endpoints: it gets the same single loopback
/// address and the same boundary headers of the local executable node.
///
/// This endpoint is not a trainable router: it chooses
/// nothing and learns nothing. It does not add a topic to the catalog of end-to-end
/// experiments and does not permit training from an ordinary prompt: training is possible
/// only by an already verified grant of the configuration owner.
/// </remarks>
internal static class CodeDocumentationSupervisedContinuationEndpoint
{
    /// <summary>The request path of supervised training continuation.</summary>
    internal const string EndpointPath =
        "/api/code-documentation/supervised/continue";

    /// <summary>
    /// The request body is unusable: it is not an object, it has a superfluous or unknown
    /// field, or it does not parse at all.
    /// </summary>
    internal const string RequestInvalidCode =
        "SFT_CONTINUATION_REQUEST_INVALID";

    /// <summary>
    /// There is no supervised training continuation coordinator in the service composition, that
    /// is, the path is not configured. The code is taken from the accepted server configuration, not
    /// invented anew.
    /// </summary>
    internal const string NotConfiguredCode =
        CodeDocumentationSupervisedContinuationConfiguration.NotConfiguredCode;

    // Strict parsing of the request body: unknown members are rejected, so
    // a superfluous field cannot be silently dropped.
    private static readonly JsonSerializerOptions StrictRequestJson =
        new(JsonSerializerDefaults.Web)
        {
            // An unknown member of the request body is a refusal, not something quietly ignored.
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };

    /// <summary>
    /// Registers the request path of supervised training continuation next to
    /// the existing continuous learning endpoints.
    /// </summary>
    /// <remarks>
    /// There is deliberately no result wrapper here: registering the path returns the endpoint
    /// convention builder, and this is exactly the form of the neighbouring server endpoints
    /// of continuous learning.
    /// </remarks>
    internal static IEndpointConventionBuilder
        MapCodeDocumentationSupervisedContinuation(
            this IEndpointRouteBuilder endpoints)
    {
        // A missing route builder is an error of the calling code, not a refusal of
        // a product rule; the same guard stands at the neighbouring endpoints.
        ArgumentNullException.ThrowIfNull(endpoints);

        // The path accepts only the posting of a body and leads to one handler. The service
        // composition and the cancellation come to the handler as separate values, exactly the
        // same form as in the neighbouring server endpoint of preference training.
        return endpoints.MapPost(
            EndpointPath,
            (
                    HttpRequest httpRequest,
                    IServiceProvider services,
                    CancellationToken cancellationToken) =>
                ExecuteAsync(httpRequest, services, cancellationToken));
    }

    /// <summary>
    /// Handles one request for supervised training continuation.
    /// </summary>
    /// <remarks>
    /// There is deliberately no result wrapper here: the path handler returns a network
    /// result, and this is exactly the form of the neighbouring server endpoints
    /// of continuous learning.
    /// </remarks>
    internal static async Task<IResult> ExecuteAsync(
        HttpRequest httpRequest,
        IServiceProvider services,
        CancellationToken cancellationToken)
    {
        // A missing request is an error of the calling code.
        ArgumentNullException.ThrowIfNull(httpRequest);
        // A missing service composition is also an error of the calling code.
        ArgumentNullException.ThrowIfNull(services);

        // The request body is parsed strictly: an unknown field will become a refusal.
        CodeDocumentationSupervisedContinuationRequestV1? request;
        try
        {
            // Parsing goes directly from the request body, with cancellation when the request is aborted.
            request = await JsonSerializer
                .DeserializeAsync<
                    CodeDocumentationSupervisedContinuationRequestV1>(
                        httpRequest.Body,
                        StrictRequestJson,
                        cancellationToken)
                .ConfigureAwait(false);
        }
        catch (JsonException)
        {
            // An unusable body does not become a request: the refusal is named and early,
            // before the coordinator is called and without a single training update.
            return Error(
                StatusCodes.Status400BadRequest,
                RequestInvalidCode,
                "Тело запроса продолжения обучения с учителем непригодно: допускается только непрозрачный выбор.");
        }

        // An empty body does not become a request either.
        if (request is null)
        {
            return Error(
                StatusCodes.Status400BadRequest,
                RequestInvalidCode,
                "Запрос продолжения обучения с учителем пуст.");
        }

        // The coordinator comes from the service composition: an external dependency is taken
        // through the composition and is not created inside this endpoint.
        var coordinator = services
            .GetService<CodeDocumentationSupervisedContinuationCoordinator>();

        // There is no coordinator in the composition: the path is not configured, and this is an honest
        // refusal with a named code, without a model, without a lesson set and without training.
        if (coordinator is null)
        {
            return Error(
                StatusCodes.Status503ServiceUnavailable,
                NotConfiguredCode,
                "Продолжение обучения с учителем на этом сервере не настроено.");
        }

        // Exactly one opaque selection is passed to the coordinator and nothing more.
        var executed = await coordinator
            .ExecuteAsync(request.Selector, cancellationToken)
            .ConfigureAwait(false);

        // The coordinator's named refusal is carried over as is, together with its
        // human message and the response status chosen by the code.
        if (!executed.IsSuccess || executed.Value is null)
        {
            return Error(
                ResolveFailureStatusCode(executed.ErrorCode),
                executed.ErrorCode,
                executed.ErrorMessage);
        }

        // The coordinator's receipt is carried into network form without additions.
        return Results.Json(
            CodeDocumentationSupervisedContinuationResponseV1.Success(
                executed.Value),
            statusCode: executed.Value.Outcome == CodeDocumentationSupervisedContinuationOutcome.Failed
                ? ResolveFailureStatusCode(executed.Value.ErrorCode) : StatusCodes.Status200OK);
    }

    // Chooses the response status by the coordinator's named refusal code.
    internal static int ResolveFailureStatusCode(string? errorCode)
        // An unconfigured path is unavailable, an unknown selection is not found, an empty
        // selection is an unusable request, and everything else is a state conflict.
        => errorCode switch
        {
            // There is no path configuration at all.
            NotConfiguredCode => StatusCodes.Status503ServiceUnavailable,
            ContinuousLearning.SupervisedAcceptedPublicationRecovery.NotConfiguredCode => StatusCodes.Status503ServiceUnavailable,
            // There is no opaque selection in the request.
            CodeDocumentationSupervisedContinuationConfiguration
                .SelectorRequiredCode => StatusCodes.Status400BadRequest,
            // There is no such selection in the grants directory.
            CodeDocumentationSupervisedContinuationConfiguration
                .SelectorUnknownCode => StatusCodes.Status404NotFound,
            // Other named refusals are a path state conflict.
            _ => StatusCodes.Status409Conflict,
        };

    // Assembles a refusal network result from the status, the code and the message.
    private static IResult Error(
        int statusCode,
        string? errorCode,
        string? errorMessage)
        // The same kind of refusal response as in the neighbouring endpoints: the named
        // code and the human message in the body, the status in the response header.
        => Results.Json(
            CodeDocumentationSupervisedContinuationResponseV1.Failure(
                errorCode ?? RequestInvalidCode,
                errorMessage ?? string.Empty),
            statusCode: statusCode);
}
