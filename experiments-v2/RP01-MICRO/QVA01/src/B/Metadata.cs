// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace Qva01.B;

// Two service names that the pinned sources require: the label of the domain and the identifier of the flow.
// These are only names and values compared with the product files; there is no behaviour here.
// The presence of the machine name does not mean that the full translation flow works in the experiment.
public sealed class TranslationMachine
{
    // The label of the domain gets into the built training batch.
    public const string DomainTag = "TranslationDomain";
}

// The identifier of the flow gets into every built training row.
public static class TranslationRoutingFlow
{
    // The value is compared with the product file of the translation routing flow.
    public const string FlowId = "translation-routing-flow";
}
