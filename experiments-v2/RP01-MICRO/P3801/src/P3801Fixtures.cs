// The assigned data of experiment P38-PRIMARY-01, subcase P38.1.
//
// All values are taken from the assigned documents and not from the memory of the performer:
//   * six lessons are the section R-NATIVE of the file
//     docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md,
//     lines 24-33;
//   * the text, the boundaries of the pieces, the reference of every piece and the sets of features of the pieces are
//     the active block of the passport
//     docs/plans/replanning-possible-diffs/experimets/cards/P38-learned-segmentation.md,
//     lines 9 and 14.
//
// The reference is stored here separately from the input and is NEVER passed to any
// mechanism: it is needed only to count the right answers after the run.

namespace P3801Experiment;

using SemanticCompiler29;

// One lesson: a set of numeric features and its topic.
internal sealed record Lesson(int[] Features, Domain Label);

// One row of the panel: a piece of text, its boundaries, the assigned features and the reference.
internal sealed record PanelRow(
    string RowId,
    int FirstLine,
    int LastLine,
    string Text,
    int[] AssignedFeatures,
    int[] SwappedFeatures,
    Domain Gold);

internal static class Fixtures
{
    // The full text of the experiment. Exactly four lines, as assigned by the passport.
    public const string FullText =
        "// explain method\nreturn value;\n// fix null error\nif(x==null) throw new Exception();";

    // Six lessons of the set R-NATIVE in the exact order of the table of the set.
    public static Lesson[] Lessons() =>
    [
        new([10, 11], Domain.CODE_Q),
        new([10, 12], Domain.CODE_Q),
        new([20, 21], Domain.PLAN),
        new([20, 22], Domain.PLAN),
        new([30, 31], Domain.BUG),
        new([30, 32], Domain.BUG)
    ];

    // The panel of the experiment: two assigned pieces of the full text.
    // The features are assigned by the passport and are THE SAME before and after training.
    // The permutation features are needed by an obligatory control: the topic must
    // follow the features and not the number of the piece.
    public static PanelRow[] Panel()
    {
        var lines = FullText.Split('\n');
        return
        [
            new PanelRow(
                RowId: "S1",
                FirstLine: 1,
                LastLine: 2,
                Text: string.Join("\n", lines[0], lines[1]),
                AssignedFeatures: [10, 11],
                SwappedFeatures: [30, 31],
                Gold: Domain.CODE_Q),
            new PanelRow(
                RowId: "S2",
                FirstLine: 3,
                LastLine: 4,
                Text: string.Join("\n", lines[2], lines[3]),
                AssignedFeatures: [30, 31],
                SwappedFeatures: [10, 11],
                Gold: Domain.BUG)
        ];
    }

    // The control rows on the training sets of features: this is an exact return
    // of what was learned and not a generalization. It is noted here so that the report could not
    // pass over this in silence.
    public static (string RowId, int[] Features, Domain Gold)[] TrainControls()
    {
        var lessons = Lessons();
        var rows = new (string, int[], Domain)[lessons.Length];
        for (int i = 0; i < lessons.Length; i++)
            rows[i] = ($"T{i + 1}", lessons[i].Features, lessons[i].Label);
        return rows;
    }
}
