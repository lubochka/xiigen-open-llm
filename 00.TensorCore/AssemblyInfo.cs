// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only

using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("LlmFromScratch.Tests")]
// FIX-LFT transfer, plan 55-frozen-linear-transpose-cache.md: the transformer owns
// the frozen-base scope lifetime, so it needs the internal scope and the internal
// module walk. Nothing wider is opened.
[assembly: InternalsVisibleTo("TransformerModel")]
