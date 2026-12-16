// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The common experimental adapter of a vector for experiment P28-PRIMARY-01,
// subcase P28.1. HERE AND ONLY HERE lives the only factor of the comparison.

namespace P2801Experiment;

// The outcome of encoding one form. If the form is not in the table, there is no vector and
// the request to the memory will not take place.
public sealed record EncodedForm(bool Known, float[]? Vector, string? RefusalCode, string? RefusalMessage);

// The adapter turns the surface form of a word into a vector of ten numbers.
// The first eight coordinates are the record of the surface form common to both arms
// (a single one at the coordinate under which the form stands in the vocabulary).
// The ninth and the tenth coordinates are THE ONLY difference of the arms.
public sealed class MorphologyVectorAdapter
{
    // The common size of the vector. In both arms it is the same and equals ten.
    public const int VectorDimensions = 10;

    // How many coordinates the record of a surface form takes.
    public const int SurfaceWidth = 8;

    // Which family the unit saw for every form (the provided rule).
    private readonly Dictionary<string, string> _familyOfForm;

    // How many forms are in every family. Both families are deliberately of one size.
    private readonly Dictionary<string, int> _familySize;

    // Under which coordinate every form stands in the common record.
    private readonly Dictionary<string, int> _surfaceSlot;

    // Under which of the last two coordinates every family stands in arm B.
    private readonly Dictionary<string, int> _familySlot;

    // The name of the arm: A or B.
    public string Arm { get; }

    // A human description of what this arm appends to the common record.
    public string ExtraChannelDescription { get; }

    public MorphologyVectorAdapter(string arm)
    {
        // The arm is checked explicitly: there must be no silent third variant.
        if (arm is not ("A" or "B"))
            throw new ArgumentException($"Плечо может быть только A или B, получено: {arm}", nameof(arm));

        Arm = arm;
        ExtraChannelDescription = arm == "A"
            ? "девятая координата = размер семьи слова, делённый на 4; десятая координата всегда ноль"
            : "девятая координата = 1 для семьи WALK, десятая координата = 1 для семьи SAIL";

        // The table of families and the sizes of the families are computed from one assigned
        // source, identically for both arms.
        _familyOfForm = MorphologySets.FamilyTable.ToDictionary(row => row.Form, row => row.Family, StringComparer.Ordinal);
        _familySize = MorphologySets.FamilyTable
            .GroupBy(row => row.Family, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        // The number of the coordinate of a surface form is its place in the declared vocabulary.
        _surfaceSlot = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < MorphologySets.SurfaceVocabulary.Length; i++)
            _surfaceSlot[MorphologySets.SurfaceVocabulary[i]] = i;

        // The number of the coordinate of a family is its place in the declared list of families.
        _familySlot = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < MorphologySets.Families.Length; i++)
            _familySlot[MorphologySets.Families[i]] = SurfaceWidth + i;
    }

    // Turn a form into a vector or refuse by the table.
    public EncodedForm Encode(string form)
    {
        // A refusal by the table. It is THE SAME in both arms because the table
        // is common: this is a control and not a factor. The reference of the exam does not look in here,
        // so an unknown form does not receive a family "after the fact".
        if (!_surfaceSlot.TryGetValue(form, out var slot) || !_familyOfForm.TryGetValue(form, out var family))
        {
            return new EncodedForm(
                false,
                null,
                "UNKNOWN_SURFACE_FORM",
                $"Формы '{form}' нет в объявленном словаре из восьми форм и в таблице семей.");
        }

        var vector = new float[VectorDimensions];

        // The common part: a single one under the coordinate of this surface form.
        vector[slot] = 1.0f;

        if (Arm == "A")
        {
            // ARM A: one number, the size of the family divided by 4.
            // Both families contain four forms each, so this number equals 1.0
            // for ALL eight known forms and reports nothing about the
            // belonging. The tenth coordinate stays zero so that the common
            // size of the vector matches arm B.
            vector[SurfaceWidth] = _familySize[family] / 4.0f;
        }
        else
        {
            // ARM B: a feature of belonging to a family, a one at the coordinate
            // of the own family, a zero at the coordinate of the foreign one.
            vector[_familySlot[family]] = 1.0f;
        }

        return new EncodedForm(true, vector, null, null);
    }

    // How many different values the added channel takes on all eight
    // known forms. This is a direct measurement of whether the channel distinguishes the families.
    public int DistinctExtraChannelValues()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var form in MorphologySets.SurfaceVocabulary)
        {
            var encoded = Encode(form);
            if (encoded.Vector is null) continue;
            var tail = encoded.Vector.Skip(SurfaceWidth).Select(value => value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture));
            seen.Add(string.Join(";", tail));
        }

        return seen.Count;
    }
}
