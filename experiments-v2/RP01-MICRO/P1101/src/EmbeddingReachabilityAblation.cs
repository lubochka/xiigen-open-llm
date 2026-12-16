// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The assigned experimental ablation of arm A: exactly one link.
//
// What the product embedding layer does now (00.TensorCore/Layers/Embedding.cs:38-82):
//   it looks at its table; if the table is trainable, the output is created
//   linked to the table and receives a backward function that adds
//   the contributions of repeating tokens into one row of the table; if the table is
//   non-trainable, the output is created WITHOUT any link to the table.
//
// The ablation uses precisely this already existing fork of the product and
// changes nothing in the product: the embedding layer is slipped a non-trainable VIEW
// of the very same table (the same number storage, the same array). Therefore its
// output comes out with exactly the same shape and with the same numbers, but without a link to
// the parent table: this is exactly the historical detached behaviour.
//
// The table ITSELF, registered in the model, stays trainable: the training
// step still considers it the recipient of the lesson and passes it to
// the optimizer. Exactly one thing is broken, the gradient's road from the output of the layer
// to the table. This is an assigned ablation and not a claim that the product is broken.

using TensorCore.Core; // The tensor and the shape are taken from here.
using TensorCore.Layers; // The embedding layer and the trainable array are taken from here.
using TransformerModel; // The composite model is taken from here.

namespace P1101Experiment;

/// <summary>The description of the performed ablation for the machine file of readings.</summary>
internal sealed record AblationRecord(
    string Arm, // The name of the arm.
    bool OutputLinkedToTable, // Whether the output of the embedding layer is linked to the parent table.
    bool TableIsOptimizerRecipient, // Whether the table remains a recipient of the optimizer.
    bool LayerViewSharesStorage, // Whether the layer's view shares the same number storage as the table.
    string Mechanism); // The human description of the mechanism.

/// <summary>The setting and the description of the only difference between the arms.</summary>
internal static class EmbeddingReachabilityAblation
{
    /// <summary>Arm B: we touch nothing, the current product path works.</summary>
    public static AblationRecord KeepNativeLink()
        => new(
            "B",
            OutputLinkedToTable: true,
            TableIsOptimizerRecipient: true,
            LayerViewSharesStorage: true,
            Mechanism: "нынешний продуктовый обратный проход слоя вложений: выход связан с таблицей, "
                + "вклады повторяющихся знаков складываются в одну строку таблицы");

    /// <summary>Arm A: we break the link "output of the embedding layer → parent table".</summary>
    public static AblationRecord BreakOutputToTableLink(LlmModel model, Parameter registeredTable)
    {
        var embedding = NativeAccess.TokenEmbedding(model); // The real product embedding layer of the model.
        if (!ReferenceEquals(embedding.Weight, registeredTable))
            throw new InvalidOperationException("P1101_EMBEDDING_TABLE_IDENTITY_MISMATCH"); // The layer's view must be the same table.

        var shape = new TensorShape(embedding.VocabSize, embedding.HiddenDim); // The same shape as the table's.
        var view = new Tensor(shape); // The blank of the view: its own zeros are not used for now.
        NativeAccess.ShareStorage(view, registeredTable.Value); // The view begins to share THE SAME number storage.
        var viewParameter = new Parameter(view); // The wrapper of the view; its constructor marks the tensor as trainable.
        view.RequiresGrad = false; // The only difference between the arms: to the layer the table looks non-trainable.

        NativeAccess.ReplaceEmbeddingWeightView(embedding, viewParameter); // The layer is switched to this view.

        if (!ReferenceEquals(embedding.Weight.Value.Data, registeredTable.Value.Data))
            throw new InvalidOperationException("P1101_ABLATION_STORAGE_NOT_SHARED"); // The numbers must stay shared.
        if (embedding.Weight.Value.RequiresGrad)
            throw new InvalidOperationException("P1101_ABLATION_VIEW_STILL_TRAINABLE"); // The view must be non-trainable.
        if (!registeredTable.Value.RequiresGrad)
            throw new InvalidOperationException("P1101_ABLATION_BROKE_RECIPIENT"); // The table must remain the recipient of the lesson.

        return new AblationRecord(
            "A",
            OutputLinkedToTable: false,
            TableIsOptimizerRecipient: true,
            LayerViewSharesStorage: true,
            Mechanism: "слою вложений подсунут необучаемый вид той же таблицы (то же хранилище чисел), "
                + "поэтому продуктовый Embedding.Forward создаёт выход без связи с родительской таблицей; "
                + "зарегистрированная таблица остаётся обучаемым получателем оптимизатора");
    }

    /// <summary>The check of the fact of the break on a real product call, without training.</summary>
    public static bool OutputIsLinkedToTable(LlmModel model, int[] tokenIds)
    {
        var embedding = NativeAccess.TokenEmbedding(model); // The real product embedding layer.
        var ids = new Tensor(
            tokenIds.Select(id => (float)id).ToArray(),
            new TensorShape(1, tokenIds.Length)); // The token numbers as a tensor [1, length].
        var output = embedding.Forward(ids); // The real product forward pass of the embedding layer.
        return output.RequiresGrad; // A linked output requires a gradient, a detached one does not.
    }
}
