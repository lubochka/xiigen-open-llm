// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// A narrow experimental shim to the assigned members of the product.
// The mention of a member in the passport does not make it public, so the access to
// the private fields is taken by reflection. The accessibility of the product does NOT change,
// the product sources are not edited.

using System.Reflection; // Needed for the access to the private fields of the product.
using TensorCore.Core; // The tensor and its storage are taken from here.
using TensorCore.Layers; // The embedding layer and the trainable array are taken from here.
using TransformerModel; // The composite model is taken from here.

namespace P1101Experiment;

/// <summary>The missing capability of the product is named exactly and is not hidden.</summary>
internal sealed class MissingNativeCapabilityException : Exception
{
    public MissingNativeCapabilityException(string type, string member, string detail)
        : base($"НЕДОСТУПЕН ЧЛЕН ПРОДУКТА: {type}.{member} — {detail}")
    {
        TypeName = type; // The type of the missing capability.
        MemberName = member; // The member of the missing capability.
        Detail = detail; // The explanation for the report.
    }

    public string TypeName { get; } // The type of the missing capability.
    public string MemberName { get; } // The member of the missing capability.
    public string Detail { get; } // The explanation for the report.
}

/// <summary>The shim to the three private places of the product needed by this experiment.</summary>
internal static class NativeAccess
{
    private static readonly List<string> Reached = []; // The list of the members actually touched.

    /// <summary>Which private members of the product the experiment really opened.</summary>
    public static IReadOnlyList<string> ReachedMembers => Reached;

    /// <summary>The embedding layer inside the composite model: the assigned product member.</summary>
    public static Embedding TokenEmbedding(LlmModel model)
    {
        var field = typeof(LlmModel).GetField("_tokenEmbedding", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingNativeCapabilityException(
                "TransformerModel.LlmModel", "_tokenEmbedding", "закрытое поле слоя вложений не найдено");
        Remember("TransformerModel.LlmModel._tokenEmbedding"); // The touched member is recorded in the inventory.
        return (Embedding)field.GetValue(model)!; // The real product embedding layer.
    }

    /// <summary>Replaces the view of the table that the embedding layer itself uses (only arm A).</summary>
    public static void ReplaceEmbeddingWeightView(Embedding embedding, Parameter view)
    {
        var field = typeof(Embedding).GetField("<Weight>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingNativeCapabilityException(
                "TensorCore.Layers.Embedding", "<Weight>k__BackingField", "поле свойства таблицы не найдено");
        field.SetValue(embedding, view); // The layer begins to see the passed view of the table.
        if (!ReferenceEquals(embedding.Weight, view))
            throw new MissingNativeCapabilityException(
                "TensorCore.Layers.Embedding", "<Weight>k__BackingField", "подмена вида таблицы не закрепилась");
        Remember("TensorCore.Layers.Embedding.<Weight>k__BackingField"); // The touched member is recorded in the inventory.
    }

    /// <summary>Makes two tensors share ONE number storage, without a copy of the values.</summary>
    public static void ShareStorage(Tensor target, Tensor source)
    {
        var field = typeof(Tensor).GetField("<Storage>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingNativeCapabilityException(
                "TensorCore.Core.Tensor", "<Storage>k__BackingField", "поле свойства хранилища не найдено");
        field.SetValue(target, source.Storage); // Both tensors point to one and the same array of numbers.
        if (!ReferenceEquals(target.Data, source.Data))
            throw new MissingNativeCapabilityException(
                "TensorCore.Core.Tensor", "<Storage>k__BackingField", "общее хранилище не закрепилось");
        Remember("TensorCore.Core.Tensor.<Storage>k__BackingField"); // The touched member is recorded in the inventory.
    }

    /// <summary>Remembers a touched member once, so that the inventory does not swell with repeats.</summary>
    private static void Remember(string member)
    {
        if (!Reached.Contains(member))
            Reached.Add(member); // Each member is named in the inventory exactly once.
    }
}
