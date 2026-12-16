// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProductHost.LearnedDomainServing;

using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using OrchestratorModel.Logical;
using ProductHost.CapabilityServing;

// This mapper is a thin ADDITIONAL server endpoint. It parses exactly two string fields
// of the request, gives them to the composition and returns the answer of the real recipient together with ALL
// the trace metrics of the same call, among which is the recipient's verdict.
//
// What it DELIBERATELY does not do. It accepts from the caller neither a scenario, nor a topic, nor
// a binding, nor a checkpoint, nor a ready admission decision: all this is decided by the trained memory and
// the catalog on the server side. It neither renames nor extends the existing endpoint of the generated
// capability: its contract and its checks stay as they are.
public static class LearnedDomainAspNetEndpointMapper
{
    // The call path of the learned endpoint. It is separate: the existing contract must not be replaced.
    public const string ExecutionPath = "/api/v1/learned-domains/execute";

    // The readiness path of the learned endpoint.
    public const string ReadinessPath = "/api/v1/learned-domains/readiness";

    // The request body limit. It is taken from the existing endpoint as one constant, so that two limits
    // cannot diverge in a future edit.
    public const long MaximumRequestBodyBytes =
        CapabilityServingAspNetEndpointMapper.MaximumRequestBodyBytes;

    // The parsing rules of the response and the request: unfamiliar fields are forbidden, the case of names is exact.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        // Field names are compared case-sensitively: "UserPrompt" is not accepted by the endpoint.
        PropertyNameCaseInsensitive = false,

        // An unfamiliar field is a parsing refusal, not silent ignoring.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    // Mapping the two routes of the learned endpoint to the already assembled composition.
    public static WebApplication ConfigureLearnedDomainServing(
        this WebApplication app,
        LearnedDomainServingCompositionRoot compositionRoot)
    {
        // Without an application there is nowhere to map the routes: this is the caller's error.
        ArgumentNullException.ThrowIfNull(app);

        // Without an assembled composition there is nothing to map: there would be nothing to serve.
        ArgumentNullException.ThrowIfNull(compositionRoot);

        // The readiness of the learned endpoint: the numbers of the composition and honest boundary flags.
        app.MapGet(ReadinessPath, () => Results.Json(
            new LearnedDomainServingReadinessResponse(
                // The endpoint is assembled and ready to serve the already accepted state.
                LearnedDomainServingReady: true,

                // This endpoint does not claim product readiness.
                ProductReady: false,

                // This endpoint performs no training in any branch.
                PerformsTraining: false,

                // This endpoint does not claim preference training readiness.
                DpoReady: false,

                // This endpoint does not claim teacher readiness.
                TeacherReady: false,

                // Agent sessions are not persisted at this endpoint, and a person sees this in the numbers.
                SessionPersistenceAvailable: false,

                // The container scenario of the connection, read from the product.
                compositionRoot.ScenarioId,

                // How many real recipients are admitted to the composition: three, and this is a fact of the assembly.
                compositionRoot.RecipientCount,

                // How many rows there are in the binding catalog on the server side.
                compositionRoot.CatalogRowCount,

                // The bindings of the admitted recipients: they show between whom the memory chooses.
                compositionRoot.AdmittedBindingIds,

                // The identity of the source state of the topic choice memory.
                compositionRoot.SelectorSourceCheckpointId,

                // How many calls went through the typed entry of the assistant.
                compositionRoot.AssistantInvocationCount,

                // The process number: it shows that the server is really up.
                Environment.ProcessId,

                // The boundary of this endpoint in one line.
                LearnedDomainServingCompositionRoot.ServingBoundary),
            JsonOptions));

        // The call of the learned endpoint: exactly two string fields in the body.
        app.MapPost(ExecutionPath, async (HttpContext context) =>
        {
            // The responses of this endpoint are not cached: the state of the composition may be replaced.
            context.Response.Headers.CacheControl = "no-store";

            // A declared length greater than the limit is a refusal before the body is read.
            if (context.Request.ContentLength is > MaximumRequestBodyBytes)
                return Error("LEARNED_DOMAIN_SERVING_BODY_TOO_LARGE", StatusCodes.Status413PayloadTooLarge);

            // A wrong content type is a refusal before parsing.
            if (!IsJsonContentType(context.Request.ContentType))
                return Error("LEARNED_DOMAIN_SERVING_CONTENT_TYPE_REQUIRED", StatusCodes.Status415UnsupportedMediaType);

            // The parsed request is declared before the guard so that the guard covers the reading of the body itself.
            LearnedDomainServingHttpRequest request;

            // Reading and parsing the body can refuse for several different reasons; each one is named.
            try
            {
                // The body is read with a hard limit: an extra byte means that the limit is exceeded.
                var body = await ReadBoundedBodyAsync(context.Request.Body, context.RequestAborted);

                // A null reference means that the limit is exceeded by the actual length.
                if (body is null)
                    return Error("LEARNED_DOMAIN_SERVING_BODY_TOO_LARGE", StatusCodes.Status413PayloadTooLarge);

                // Strict parsing: exactly the two expected fields, not a single extra one.
                if (!TryParseExactRequest(body, out request))
                    return Error("LEARNED_DOMAIN_SERVING_JSON_INVALID", StatusCodes.Status400BadRequest);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // A cancellation by the caller is the same named cancellation code as in the other paths.
                return Error(LearnedDomainServingCompositionRoot.CancelledErrorCode, StatusCodes.Status408RequestTimeout);
            }
            catch (JsonException)
            {
                // A failed parse of the body is a named parsing refusal, not a server breakdown.
                return Error("LEARNED_DOMAIN_SERVING_JSON_INVALID", StatusCodes.Status400BadRequest);
            }
            catch (BadHttpRequestException exception)
                when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
            {
                // A body limit noticed by the server itself is returned as the same named refusal.
                return Error("LEARNED_DOMAIN_SERVING_BODY_TOO_LARGE", StatusCodes.Status413PayloadTooLarge);
            }

            // The only call of the composition in this request: the topic will be chosen by the loaded memory.
            OperationResult<LogicalAssistantRunResult> result = await compositionRoot.ExecuteAsync(
                new LearnedDomainServingRequest(request.UserPrompt, request.TaskInput),
                context.RequestAborted);

            // A refusal of the composition is carried over as is: the named reason is kept for the caller.
            if (!result.IsSuccess || result.Value is null)
                return Error(result.ErrorCode ?? "LEARNED_DOMAIN_SERVING_EXECUTION_FAILED", MapStatus(result.ErrorCode));

            // A successful answer is read once and after that is only carried over.
            var value = result.Value;

            // The response of the endpoint: the human answer, exactly what the real recipient answered, and
            // ALL the trace metrics of the same call, among which is the recipient's verdict.
            return Results.Json(new LearnedDomainServingHttpResponse(
                // The container scenario chosen by the request preparation on the server side.
                value.ScenarioId,

                // The flow that executed the call.
                value.SelectedFlowId,

                // The verdict of the pass.
                value.OverallVerdict,

                // The actual human answer of the recipient.
                value.FinalHumanResult,

                // All the trace metrics of the same call, including the verdict of the recipient itself.
                value.Metrics,

                // The evidence that the recipient itself brought.
                value.EvidenceIds,

                // The endpoint is assembled and has served the already accepted state.
                LearnedDomainServingReady: true,

                // This response does not claim product readiness.
                ProductReady: false,

                // There was no training in this pass.
                PerformsTraining: false,

                // This response does not claim preference training readiness.
                DpoReady: false,

                // This response does not claim teacher readiness.
                TeacherReady: false,

                // No agent session was persisted by this call.
                SessionPersistenceAvailable: false,

                // The boundary of the endpoint in one line.
                LearnedDomainServingCompositionRoot.ServingBoundary), JsonOptions);
        });

        // The application is returned to the caller in the same way as in the existing endpoint.
        return app;
    }

    // A refusal of one form: the named reason code plus the status by the HTTP contract.
    private static IResult Error(string code, int statusCode)
        // The refusal body carries only the reason code: the human text stays in the server log.
        => Results.Json(new LearnedDomainServingErrorResponse(code), JsonOptions, statusCode: statusCode);

    // Mapping the named reasons to HTTP statuses, by the same pattern as in the existing endpoint.
    private static int MapStatus(string? code)
        => code switch
        {
            // Cancellation by the caller.
            LearnedDomainServingCompositionRoot.CancelledErrorCode => StatusCodes.Status408RequestTimeout,

            // An unusable input from the caller: its own error, not a refusal of the composition.
            LearnedDomainServingCompositionRoot.RequestRequiredErrorCode or
            LearnedDomainServingCompositionRoot.UserPromptInvalidErrorCode or
            LearnedDomainServingCompositionRoot.TaskInputInvalidErrorCode =>
                StatusCodes.Status400BadRequest,

            // An attempt to set a server trace key is also the caller's error.
            LearnedPromptDomainDispatchFlow.ServerOwnedMetadataFromCallerErrorCode =>
                StatusCodes.Status400BadRequest,

            // The composition is not assembled or the request preparation did not choose the container scenario.
            LearnedDomainServingCompositionRoot.CompositionFailedErrorCode or
            LogicalOrchestratorAssistant.LearnedDomainCompositionRequiredCode =>
                StatusCodes.Status500InternalServerError,

            // The rest is a refusal of the trained decision or of the composition's comparisons: the input was processed, there is no answer.
            _ => StatusCodes.Status422UnprocessableEntity
        };

    // The content type check: by the same rule as in the existing endpoint.
    private static bool IsJsonContentType(string? value)
        // Exactly a JSON declaration is accepted, with non-empty parameters if there are any.
        => MediaTypeHeaderValue.TryParse(value, out var parsed) &&
           string.Equals(parsed.MediaType, "application/json", StringComparison.OrdinalIgnoreCase) &&
           parsed.Parameters.All(parameter =>
               !string.IsNullOrWhiteSpace(parameter.Name) &&
               !string.IsNullOrWhiteSpace(parameter.Value));

    // Reading the body with a hard limit: an extra byte means an excess, not a truncation.
    private static async Task<byte[]?> ReadBoundedBodyAsync(Stream body, CancellationToken cancellationToken)
    {
        // The buffer is one byte larger than the limit: this way an excess is visible without a second read.
        var buffer = new byte[checked((int)MaximumRequestBodyBytes + 1)];

        // How many bytes have already been read.
        var total = 0;

        // Reading goes on to the end of the body or until the buffer is full.
        while (total < buffer.Length)
        {
            // The next portion is read into the free tail of the buffer.
            var read = await body.ReadAsync(buffer.AsMemory(total), cancellationToken);

            // Zero means the end of the body: exactly the part that was read is returned.
            if (read == 0)
                return buffer[..total];

            // The counter of what has been read moves forward.
            total += read;
        }

        // The buffer is completely full, that is, the body is longer than the limit: this is an excess.
        return null;
    }

    // Strict parsing of the body: exactly the two expected string fields, not a single extra one.
    private static bool TryParseExactRequest(ReadOnlyMemory<byte> body, out LearnedDomainServingHttpRequest request)
    {
        // Until the parsing has succeeded, an unfilled value goes out.
        request = default!;

        // Parsing goes with trailing commas and comments forbidden and with a depth limit.
        using var document = JsonDocument.Parse(
            body,
            new JsonDocumentOptions
            {
                // A trailing comma is an unusable body, not a permissible liberty.
                AllowTrailingCommas = false,

                // Comments in the request body are not allowed.
                CommentHandling = JsonCommentHandling.Disallow,

                // The depth is limited: this endpoint does not need nesting at all.
                MaxDepth = 16
            });

        // The root must be an object: a list or a string does not fit the contract.
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            return false;

        // The user's wording, as long as it has not been found.
        string? userPrompt = null;

        // The task content, as long as it has not been found.
        string? taskInput = null;

        // The flags that a field has already been met: a repeat is an unusable body.
        var sawUserPrompt = false;

        // The same flag for the task content.
        var sawTaskInput = false;

        // How many fields were met in total: by it the absence of extra ones is checked.
        var propertyCount = 0;

        // The fields are enumerated in their actual order; the order does not matter.
        foreach (var property in document.RootElement.EnumerateObject())
        {
            // The field counter grows on every field met.
            propertyCount++;

            // The first expected field: the user's wording.
            if (string.Equals(property.Name, "userPrompt", StringComparison.Ordinal))
            {
                // A repeat or a non-string is an unusable body.
                if (sawUserPrompt || property.Value.ValueKind != JsonValueKind.String)
                    return false;

                // The field has been met; it must not occur a second time.
                sawUserPrompt = true;

                // The value is taken as is, without conversion and without trimming.
                userPrompt = property.Value.GetString();
                continue;
            }

            // The second expected field: the task content.
            if (string.Equals(property.Name, "taskInput", StringComparison.Ordinal))
            {
                // A repeat or a non-string is an unusable body.
                if (sawTaskInput || property.Value.ValueKind != JsonValueKind.String)
                    return false;

                // The field has been met; it must not occur a second time.
                sawTaskInput = true;

                // The value is taken verbatim: it is exactly what will travel to the recipient.
                taskInput = property.Value.GetString();
                continue;
            }

            // Any other field is an unusable body: the endpoint takes neither a scenario, nor a topic, nor a binding.
            return false;
        }

        // There must be exactly two fields, both expected and both non-null by reference.
        if (propertyCount != 2 || !sawUserPrompt || !sawTaskInput || userPrompt is null || taskInput is null)
            return false;

        // The parsing succeeded: a typed request of the endpoint goes out.
        request = new LearnedDomainServingHttpRequest(userPrompt, taskInput);
        return true;
    }
}

// The request body of the learned endpoint: exactly two strings and nothing more.
public sealed record LearnedDomainServingHttpRequest(
    // The user's wording: by it the loaded memory chooses the topic.
    string UserPrompt,
    // The task content: it is delivered to the chosen real recipient.
    string TaskInput);

// The response of the learned endpoint: the recipient's answer, the trace metrics of the same call and honest boundaries.
public sealed record LearnedDomainServingHttpResponse(
    // The container scenario of the connection, chosen by the request preparation on the server side.
    string ScenarioId,
    // The flow that executed this call.
    string SelectedFlowId,
    // The verdict of the connection container's pass: it says that the recipient answered.
    string OverallVerdict,
    // The actual human answer of the real recipient, without rewriting.
    string FinalHumanResult,
    // All the trace metrics of the same call, including the recipient's OWN verdict.
    IReadOnlyDictionary<string, string> Metrics,
    // The evidence that the recipient itself brought; an empty list means that it has none.
    string[] EvidenceIds,
    // The endpoint is assembled and has served the already accepted trained state.
    bool LearnedDomainServingReady,
    // This response does not claim product readiness.
    bool ProductReady,
    // There was no training in this pass in any branch.
    bool PerformsTraining,
    // This response does not claim preference training readiness.
    bool DpoReady,
    // This response does not claim teacher readiness.
    bool TeacherReady,
    // No agent session was persisted by this call: there are no sessions at this endpoint.
    bool SessionPersistenceAvailable,
    // The boundary of the endpoint in one line: what it does and what it does not do.
    string Boundary);

// The readiness of the learned endpoint: the numbers of the composition and the same honest boundaries.
public sealed record LearnedDomainServingReadinessResponse(
    // The endpoint is assembled and ready to serve the already accepted state.
    bool LearnedDomainServingReady,
    // The readiness of the endpoint does not claim product readiness.
    bool ProductReady,
    // This endpoint performs no training in any branch.
    bool PerformsTraining,
    // This endpoint does not claim preference training readiness.
    bool DpoReady,
    // This endpoint does not claim teacher readiness.
    bool TeacherReady,
    // Agent sessions are not persisted at this endpoint, and a person sees this in the numbers.
    bool SessionPersistenceAvailable,
    // The container scenario of the connection, read from the product.
    string ScenarioId,
    // How many real recipients are admitted to the composition: three, and this is a fact of the assembly.
    int AdmittedRecipientCount,
    // How many rows there are in the binding catalog on the server side.
    int CatalogRowCount,
    // The bindings of the admitted recipients: they show between whom the loaded memory chooses.
    IReadOnlyList<string> AdmittedBindingIds,
    // The identity of the source state of the topic choice memory: it shows which state decides.
    string SelectorSourceCheckpointId,
    // How many calls went through the typed entry of the assistant during the life of the composition.
    long AssistantInvocationCount,
    // The process number: it shows that the server is really up.
    int ProcessId,
    // The boundary of the endpoint in one line: what it does and what it does not do.
    string Boundary);

// The refusal body of the learned endpoint: only the named reason code.
public sealed record LearnedDomainServingErrorResponse(string ErrorCode);
