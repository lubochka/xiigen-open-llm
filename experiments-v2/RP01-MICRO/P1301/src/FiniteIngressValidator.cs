// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// THE ONLY DIFFERENCE OF ARM B of experiment P13-PRIMARY-01, subcase P13.1.
//
// The setup in human terms. A training vector is a set of numbers by which a pair
// "good answer / bad answer" strengthens or weakens its contribution to one
// training step. If this set contains "not a number" or an infinity,
// the question is simple: will such an input be stopped BEFORE it changes the trained
// state, and at which boundary exactly will this happen.
//
// Arm A gives the input as it is. Arm B adds exactly one check here:
// right before the very call of the product step over vectors every
// element of every training vector is gone over, and if at least one value is not
// a finite number, the step is not called at all.
//
// What this file does NOT do:
//   - it does not switch off and does not bypass any existing product check;
//   - it does not change the data, the dose, the order or the algorithm of the step itself;
//   - it does not touch the weights, the moments, the step counter and the state of the generator;
//   - it does not replace a product refusal that can fire further upstream.
//
// The product code and the product tests are not changed by this file.

using DPO; // The real batch of a training vector of the product (DpoVectorBatch) is taken from here.

namespace P1301Experiment;

/// <summary>The outcome of the boundary check: admit the input to a change of the state or refuse before it.</summary>
/// <param name="Admitted">True when all elements of all vectors are finite numbers.</param>
/// <param name="ErrorCode">The machine code of the refusal; an empty string at an admission.</param>
/// <param name="Reason">A human explanation of the refusal; an empty string at an admission.</param>
/// <param name="BatchIndex">The number of the batch in which the first inadmissible value is found; otherwise -1.</param>
/// <param name="ElementIndex">The number of the element of the vector with the first inadmissible value; otherwise -1.</param>
/// <param name="OffendingValue">The first inadmissible value itself as text; otherwise an empty string.</param>
/// <param name="InspectedElements">How many elements of the vector were actually looked through.</param>
internal sealed record FiniteIngressVerdict(
    bool Admitted,
    string ErrorCode,
    string Reason,
    int BatchIndex,
    int ElementIndex,
    string OffendingValue,
    int InspectedElements);

/// <summary>The checker of the finiteness of a training vector at the input boundary of the step over vectors.</summary>
internal static class FiniteIngressValidator
{
    /// <summary>The machine code of the refusal of this checker; it belongs to the experiment and not to the product.</summary>
    public const string NonFiniteErrorCode = "P1301_B_TEACHING_VECTOR_NOT_FINITE";

    /// <summary>
    /// Goes over every element of every training vector right before the state
    /// is changed and refuses at the very first value that is not a finite
    /// number. Nothing except the reading of numbers happens here.
    /// </summary>
    public static FiniteIngressVerdict Validate(IReadOnlyList<DpoVectorBatch> batches)
    {
        ArgumentNullException.ThrowIfNull(batches); // An empty reference is an error of the caller and not an input of the experiment.
        var inspected = 0; // The counter of the elements actually looked through, for the report.
        for (var batchIndex = 0; batchIndex < batches.Count; batchIndex++)
        {
            var vector = batches[batchIndex].TeachingVector; // The training vector of exactly this pair.
            if (vector is null)
            {
                return new FiniteIngressVerdict(false, NonFiniteErrorCode,
                    "обучающий вектор партии отсутствует", batchIndex, -1, "<отсутствует>", inspected);
            }

            for (var elementIndex = 0; elementIndex < vector.Length; elementIndex++)
            {
                var value = vector[elementIndex]; // One number of the training vector.
                inspected++; // This element is looked through.
                if (float.IsFinite(value)) continue; // A finite number is admitted further without changes.

                // The very first non-finite value stops the input BEFORE the state is changed.
                var human = float.IsNaN(value) ? "не число"
                    : float.IsPositiveInfinity(value) ? "плюс бесконечность"
                    : "минус бесконечность"; // The human name of the inadmissible value.
                return new FiniteIngressVerdict(false, NonFiniteErrorCode,
                    $"элемент {elementIndex} обучающего вектора партии {batchIndex} — {human}",
                    batchIndex, elementIndex, human, inspected);
            }
        }

        return new FiniteIngressVerdict(true, string.Empty, string.Empty, -1, -1, string.Empty, inspected);
    }
}
