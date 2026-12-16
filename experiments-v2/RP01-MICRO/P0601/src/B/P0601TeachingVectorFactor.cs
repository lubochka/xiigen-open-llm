// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// Experiment P06-PRIMARY-01: THE ONLY place where arms A and B diverge.
//
// What lies here. Only the materialised VALUES of the pair's training vector.
// Neither the optimizer, nor the way of reading the vector (VectorSignal), nor the reduction of the answer's
// score, nor the data, nor the budget differ between the arms.
//
//   Arm A: the training vector [-1, +1].
//   Arm B: the training vector [+1, -1].
//
// The density is the same: both cells are filled in both arms (2 out of 2). The signs
// are mirrored. If the present training path reads only the density, both arms
// must give one and the same multiplier of the pair's contribution, and so one and the same
// gradient, the same weights and the same readout. This is the observation that the experiment
// measures.
//
// These values get into the product materialiser of exact pairs as
// LogicalDpoPreferenceExample.TeachingVector and then live in the product's
// DpoVectorBatch.TeachingVector. The experiment replaces neither the materialiser nor
// the contract of the batch.
//
// The product code and the product tests are not changed by a single byte.

namespace ContinuousLearning;

/// <summary>The arm of the experiment: which exact training vector is materialised in the pair.</summary>
public enum P0601Arm
{
    /// <summary>Arm A: the training vector [-1, +1].</summary>
    SignsMinusPlus = 0,

    /// <summary>Arm B: the training vector [+1, -1], the same cells, mirrored signs.</summary>
    SignsPlusMinus = 1
}

/// <summary>
/// The only factor of experiment P06-PRIMARY-01: the materialised values
/// of the training vector. This file defines nothing else.
/// </summary>
public static class P0601TeachingVectorFactor
{
    /// <summary>The training vector of arm A: [-1, +1].</summary>
    public static float[] ArmA() => [-1f, 1f];

    /// <summary>The training vector of arm B: [+1, -1]; the density is the same, the signs are mirrored.</summary>
    public static float[] ArmB() => [1f, -1f];

    /// <summary>The training vector of the chosen arm; each call gives out its own copy.</summary>
    public static float[] For(P0601Arm arm) => arm == P0601Arm.SignsMinusPlus ? ArmA() : ArmB();

    /// <summary>
    /// The control vector [+1, +1] from the passport: the same density, uniform signs.
    /// It is recomputed analytically and does NOT produce a third weight update.
    /// </summary>
    public static float[] ControlUniform() => [1f, 1f];

    /// <summary>The human description of the arm for the report.</summary>
    public static string Describe(P0601Arm arm) => arm == P0601Arm.SignsMinusPlus
        ? "обучающий вектор [-1, +1]: первая ячейка отрицательна, вторая положительна"
        : "обучающий вектор [+1, -1]: те же две заполненные ячейки, знаки зеркальны";

    /// <summary>The machine form of the vector for the file of readings: "[-1, 1]".</summary>
    public static string Render(IReadOnlyList<float> vector)
        => "[" + string.Join(", ", vector.Select(value => value.ToString("0.####",
            System.Globalization.CultureInfo.InvariantCulture))) + "]";
}
