// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
namespace ContinuousLearning;

/// <summary>A new epoch starts from saved weights; optimizer and RNG states are not imported.</summary>
public sealed record SupervisedNewEpochStart(
    RepositoryOwnedSupervisedTrainingGrant Grant,
    int ParentCheckpointStep,
    RepositoryOwnedSupervisedOptimizerSettings OptimizerSettings);
