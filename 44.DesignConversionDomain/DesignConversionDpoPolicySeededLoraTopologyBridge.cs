// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only

namespace DesignConversionDomain;

using DPO;

public static class DesignConversionDpoPolicySeededLoraTopologyBridge
{
    public static DpoTrainingSeededLoraTopology
        CreateCanonicalSeededLoraTopology()
    {
        // Only DesignConversion knows the live canonical LoRA shape of its
        // policy-base model. Translation gets a neutral DPO descriptor
        // and not a copy of the rank/alpha/dropout/targets numbers.
        return DpoTrainingSeededLoraTopology.FromLoraConfig(
            DesignConversionDpoPolicyBaseMetadata.CreateCanonicalLoraConfig());
    }
}
