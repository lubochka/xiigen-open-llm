// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace OrchestratorModel.Logical;

using AgentInfrastructure;

// This catalog is an immutable binding from an ALREADY LEARNED route reference to an existing
// subject handler. It belongs to the server side.
//
// In plain terms, memory has selected a route and supplied its reference; the catalog
// identifies the handler admitted for that reference. It does not select the subject.
//
// Deliberate exclusions and their reasons: it reads neither the user's wording nor
// task contents; it does not match request words, fragments of a unit name, or
// an expected check label. Doing so would let the catalog choose the subject instead of memory,
// making the check pass for an invalid transfer.
public sealed record LearnedDomainTarget(
    // The handler's subject: the subject area of the admitted recipient.
    string DomainTag,
    // The handler binding: the address the composition uses to find the admitted recipient.
    string BindingId);

public sealed class LearnedDomainTargetCatalog
{
    // The first connection's learned route reference. It is solely a catalog key.
    public const string OrchestrationFlowRef = "TOPIC-ORCHESTRATION";

    // The first connection's handler subject.
    public const string OrchestrationDomainTag = "orchestration";

    // The first connection's handler binding.
    public const string OrchestrationBindingId = "fbe-orchestration-ret-v1";

    // The second connection's learned route reference, for the translation recipient.
    public const string TranslationFlowRef = "TOPIC-TRANSLATION";

    // The translation handler's subject.
    public const string TranslationDomainTag = "translation";

    // The translation handler's binding.
    public const string TranslationBindingId = "fbe-translation-v1";

    // The third connection's learned route reference, for the Wiki recipient. The value is copied verbatim
    // from the table in section 3 of the transfer card, not invented here.
    public const string WikiFlowRef = "TOPIC-WIKI";

    // The Wiki handler's subject: the same verbatim value from the same transfer-card table.
    public const string WikiDomainTag = "project-wiki";

    // The Wiki handler's binding: the same verbatim value from the same transfer-card table.
    public const string WikiBindingId = "fbe-wiki-wt-v1";

    // Failure code: the catalog has no binding for the specified route reference. It is public
    // so callers can distinguish this specific failure reason from others.
    public const string FlowRefNotBoundErrorCode = "LEARNED_DOMAIN_FLOW_REF_NOT_IN_CATALOG";

    // Failure code: the route reference is empty, leaving nothing to look up.
    public const string FlowRefRequiredErrorCode = "LEARNED_DOMAIN_FLOW_REF_REQUIRED";

    // Catalog bindings. The dictionary is private and initialized once at construction.
    private readonly IReadOnlyDictionary<string, LearnedDomainTarget> _targets;

    // Construction is restricted to the named factory below, preventing an accidentally empty catalog.
    private LearnedDomainTargetCatalog(IReadOnlyDictionary<string, LearnedDomainTarget> targets)
    {
        // Store the completed binding; it cannot change after construction.
        _targets = targets;
    }

    // The first connection's catalog needs only one row: the transfer card
    // names that exact row; other subjects belong to subsequent parts of the same work.
    public static LearnedDomainTargetCatalog CreateFirstConnection()
    {
        // Create the sole binding: learned route reference -> subject and binding.
        var targets = new Dictionary<string, LearnedDomainTarget>(StringComparer.Ordinal)
        {
            // The first connection's row, using the constants defined above.
            [OrchestrationFlowRef] = new LearnedDomainTarget(OrchestrationDomainTag, OrchestrationBindingId)
        };

        // Return the completed immutable catalog.
        return new LearnedDomainTargetCatalog(targets);
    }

    // The first and second connections' catalog: orchestration and translation. Two rows ensure
    // that learned memory chooses between the two admitted handlers, rather than
    // a sole catalog row deciding. The first-connection factory above remains unchanged.
    public static LearnedDomainTargetCatalog CreateOrchestrationAndTranslationConnection()
    {
        // Create two bindings: each learned route reference -> its subject and binding.
        var targets = new Dictionary<string, LearnedDomainTarget>(StringComparer.Ordinal)
        {
            // The first connection's row, with the same values as the factory above.
            [OrchestrationFlowRef] = new LearnedDomainTarget(OrchestrationDomainTag, OrchestrationBindingId),

            // The second connection's row, for the translation recipient.
            [TranslationFlowRef] = new LearnedDomainTarget(TranslationDomainTag, TranslationBindingId)
        };

        // Return the completed immutable two-row catalog.
        return new LearnedDomainTargetCatalog(targets);
    }

    // The catalog for all three connections: orchestration, translation, and Wiki. The third row ensures
    // that learned memory, not the catalog, chooses between THREE admitted handlers.
    // The one-row and two-row factories above remain unchanged, preserving existing compositions.
    public static LearnedDomainTargetCatalog CreateOrchestrationTranslationAndWikiConnection()
    {
        // Create three bindings: each learned route reference -> its subject and binding.
        var targets = new Dictionary<string, LearnedDomainTarget>(StringComparer.Ordinal)
        {
            // The first connection's row, with the same values as the factories above.
            [OrchestrationFlowRef] = new LearnedDomainTarget(OrchestrationDomainTag, OrchestrationBindingId),

            // The second connection's row, for the translation recipient.
            [TranslationFlowRef] = new LearnedDomainTarget(TranslationDomainTag, TranslationBindingId),

            // The third connection's row, for the Wiki recipient.
            [WikiFlowRef] = new LearnedDomainTarget(WikiDomainTag, WikiBindingId)
        };

        // Return the completed immutable three-row catalog.
        return new LearnedDomainTargetCatalog(targets);
    }

    // The catalog's binding count, used only for human-readable reporting and tracing.
    public int Count => _targets.Count;

    // The catalog's response to an already learned route reference.
    public OperationResult<LearnedDomainTarget> Resolve(string flowRef)
    {
        // An empty route reference is an invalid key, not a missing binding; the causes differ.
        if (string.IsNullOrWhiteSpace(flowRef))
            return OperationResult<LearnedDomainTarget>.Fail("Ссылка маршрута обязательна.", FlowRefRequiredErrorCode);

        // Look up strictly by route reference, requiring a complete string match.
        if (!_targets.TryGetValue(flowRef, out var target))
        {
            // Named failure reason: the catalog does not bind this route reference to anything.
            return OperationResult<LearnedDomainTarget>.Fail(
                $"Каталог не связывает ссылку маршрута '{flowRef}' ни с одним обработчиком.",
                FlowRefNotBoundErrorCode);
        }

        // The binding was found; memory, not the catalog, selected the subject.
        return OperationResult<LearnedDomainTarget>.Ok(target);
    }
}
