// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The data of experiment P28-PRIMARY-01, subcase P28.1, assigned by the passport.
// Not a single line here is chosen by the performer: everything is rewritten verbatim from
// the card docs/plans/replanning-possible-diffs/experimets/cards/
// P28-morphology-family.md, the block "The active experiment P28-PRIMARY-01".

namespace P2801Experiment;

// One row of the panel: what we ask and which answer is considered right.
public sealed record PanelRow(string RowId, string Kind, string Form, string? Gold);

// All assigned sets of the experiment in one place.
public static class MorphologySets
{
    // Eight surface forms listed by the card explicitly. The order sets
    // the number of the coordinate in the record of a surface form: walk = 0 ... sailed = 7.
    // This is the common vocabulary of both arms, it is not a factor of the comparison.
    public static readonly string[] SurfaceVocabulary =
    [
        "walk", "walks", "walking", "walked",
        "sail", "sails", "sailing", "sailed"
    ];

    // The table of families. A PROVIDED LANGUAGE RULE, not a learned extractor
    // of the stem of a word: the unit was not trained on it, it is given to both arms in advance and
    // identically. Both families are deliberately of one size: exactly therefore the number
    // of the family size is unable to reveal the belonging to a family.
    public static readonly (string Form, string Family)[] FamilyTable =
    [
        ("walk", "WALK"), ("walks", "WALK"), ("walking", "WALK"), ("walked", "WALK"),
        ("sail", "SAIL"), ("sails", "SAIL"), ("sailing", "SAIL"), ("sailed", "SAIL")
    ];

    // Two families in a fixed order: WALK takes the ninth coordinate,
    // SAIL the tenth.
    public static readonly string[] Families = ["WALK", "SAIL"];

    // Four lessons. Only they get into the memory of the unit.
    public static readonly PanelRow[] Train =
    [
        new("P2801-train-01", "TRAIN", "walk",  "WALK"),
        new("P2801-train-02", "TRAIN", "walks", "WALK"),
        new("P2801-train-03", "TRAIN", "sail",  "SAIL"),
        new("P2801-train-04", "TRAIN", "sails", "SAIL")
    ];

    // The independent exam: none of these four forms is passed into
    // the training. Therefore a generalization is checkable in this experiment.
    public static readonly PanelRow[] Exam =
    [
        new("P2801-exam-01", "EXAM", "walking", "WALK"),
        new("P2801-exam-02", "EXAM", "walked",  "WALK"),
        new("P2801-exam-03", "EXAM", "sailing", "SAIL"),
        new("P2801-exam-04", "EXAM", "sailed",  "SAIL")
    ];

    // The controls of the training: two forms that the unit saw in the lessons.
    public static readonly PanelRow[] TrainControls =
    [
        new("P2801-control-01", "TRAIN_CONTROL", "walk", "WALK"),
        new("P2801-control-02", "TRAIN_CONTROL", "sail", "SAIL")
    ];

    // The unknown forms. They have no reference: the card directly forbids giving
    // them a family by the reference of the exam. An explicit refusal by the table is expected.
    public static readonly PanelRow[] Unknown =
    [
        new("P2801-unknown-01", "UNKNOWN", "bank", null),
        new("P2801-unknown-02", "UNKNOWN", "run",  null)
    ];

    // The assigned panel of one reader: four exams and two controls
    // of the training, exactly six requests. The unknown forms are counted separately.
    public static PanelRow[] Panel() => [.. Exam, .. TrainControls];

    // The greatest share that one constant answer can score
    // on the exam: the references of the exam are WALK, WALK, SAIL, SAIL, so the ceiling is 2 of 4.
    public static int ConstantLabelCeilingOnExam()
    {
        var best = 0;
        foreach (var family in Families)
        {
            var hits = Exam.Count(row => row.Gold == family);
            if (hits > best) best = hits;
        }

        return best;
    }
}
