// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only

namespace AgentInfrastructure.Logical;

// Trusted composition chooses this contract; request metadata cannot select it.
// Null configuration inherits an existing signed parent, or uses Canonical for a new lineage.
public enum LogicalCapabilityRetrievalInputRepresentation
{
    Canonical = 0,
    OriginalText = 1
}
