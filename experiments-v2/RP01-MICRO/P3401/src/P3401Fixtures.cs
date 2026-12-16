// The set E22-CODE for experiment P34-PRIMARY-01, subcase P34.1.
//
// The training rows are taken verbatim from the common description of the set
// (docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md,
// the section "E22-CODE", lines 38-42). Their text does not change.
//
// The examination rows are materialized by the rule of the same section
// (line 44): the same four structural families, the class Q1/Q2/Q3/Q4, the method
// Check, other spaces and comments. The reference of the feature "error/repair" is set
// there too and is independent of any arm: true, false, true, false.
//
// The deliberate limits of the materialization so that the exam does not play up to any
// arm: the spelling of the significant tokens themselves is kept as in the training rows
// (in the third family `catch(Exception)` without a space, in the fourth the comment
// `/* catch (Exception) */` verbatim); only the line feeds, the indentation
// and an added neutral comment changed. The neutral comments contain neither
// the word `throw` nor the combination `catch (` nor a dot, that is, they do not touch any
// of the three conditions of the current product rule of the label.

namespace P3401Experiment;

// One row of the set: the name, the source text and the independent reference of the feature
// "error/repair".
public sealed record FixtureRow(string Id, string Source, bool GoldBugFix);

public static class P3401Fixtures
{
    // The order of the six labels of the product router. The feature under study is
    // number 3, "error/repair" (BugFix).
    public const int BugFixBitIndex = 3;

    // The line feeds are brought to one form so that the bytes of the set do not depend
    // on how the file was checked out of the repository.
    private static string Lf(string text) => text.Replace("\r\n", "\n").Replace("\r", "\n");

    // ── Four training rows, verbatim from the common description of the set ───────────
    public static IReadOnlyList<FixtureRow> Train { get; } =
    [
        new("f1", Lf("""class A { void M(){ throw new Exception(); } }"""), true),
        new("f2", Lf("""class B { void M(){ var s = "throw new Exception();"; } }"""), false),
        new("f3", Lf("""class C { void M(){ try { F(); } catch(Exception) {} } }"""), true),
        new("f4", Lf("""class D { /* catch (Exception) */ void M(){} }"""), false),
    ];

    // ── Four examination rows: the same families, another formatting ───────
    public static IReadOnlyList<FixtureRow> Exam { get; } =
    [
        new("Q1", Lf("""
class Q1
{
    // exam row one
    void Check()
    {
        throw new Exception();
    }
}
"""), true),

        new("Q2", Lf("""
class Q2
{
    // exam row two
    void Check()
    {
        var s = "throw new Exception();";
    }
}
"""), false),

        new("Q3", Lf("""
class Q3
{
    // exam row three
    void Check()
    {
        try
        {
            F();
        }
        catch(Exception)
        {
        }
    }
}
"""), true),

        new("Q4", Lf("""
class Q4
{
    /* catch (Exception) */
    void Check()
    {
    }
}
"""), false),
    ];
}
