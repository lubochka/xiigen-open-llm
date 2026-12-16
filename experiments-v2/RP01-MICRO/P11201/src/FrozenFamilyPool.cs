namespace P11201;

using System.Text;

// A typed answer of the unit. The label of the route is separated from the actual
// sequence of steps so that the consumer returns exactly the learned
// order of actions and not one word.
public sealed record OrderAnswer(string Label, string[] Steps);

// One row of the frozen material. A family is an original group of the material,
// a template is a variant inside a family (R: first a review, B: first an edit).
public sealed record PoolRow(
    string RowId,
    string FamilyKey,
    string TemplateKey,
    string Content,
    string Label)
{
    // The fingerprint of exactly those bytes that will go into training.
    public string ContentHash => Evidence.TextSha256(Content);

    // The fingerprint of the normalized content: lower case, without punctuation
    // marks, single spaces. Needed against renamings and edits
    // of the punctuation that pass one and the same text off as a new family.
    public string NormalizedContentHash => Evidence.TextSha256(FrozenFamilyPool.Normalize(Content));

    // The right answer of the row: the label and its sequence of steps.
    public OrderAnswer Gold => FrozenFamilyPool.GoldFor(Label);
}

// The frozen material of the experiment. This class is the only source of truth about
// the content, the families and the right answers; the policy of the split does not change it.
public static class FrozenFamilyPool
{
    // The label "first a review, then an edit".
    public const string ReviewFirst = "R";

    // The label "first an edit, then a review".
    public const string BuildFirst = "B";

    // The eight training rows in the order of shuffling named in
    // the passport: first variant R of all four families, then variant B.
    public static PoolRow[] InterleavedPool { get; } =
    [
        new("P112-POOL-01-g1R", "g1", ReviewFirst, "review code then implement change", ReviewFirst),
        new("P112-POOL-02-g2R", "g2", ReviewFirst, "inspect module before editing it", ReviewFirst),
        new("P112-POOL-03-g3R", "g3", ReviewFirst, "review first and implement second", ReviewFirst),
        new("P112-POOL-04-g4R", "g4", ReviewFirst, "review shall precede implementation", ReviewFirst),
        new("P112-POOL-05-g1B", "g1", BuildFirst, "implement change then review code", BuildFirst),
        new("P112-POOL-06-g2B", "g2", BuildFirst, "edit module before inspecting it", BuildFirst),
        new("P112-POOL-07-g3B", "g3", BuildFirst, "implement first and review second", BuildFirst),
        new("P112-POOL-08-g4B", "g4", BuildFirst, "implementation shall precede review", BuildFirst)
    ];

    // The external exam. The family g5 is the same for both arms and in neither arm
    // takes part in the training or in the validation set.
    public static PoolRow[] ExternalTest { get; } =
    [
        new("P112-TEST-01-g5", "g5", ReviewFirst, "Before implementing code, review it", ReviewFirst),
        new("P112-TEST-02-g5", "g5", BuildFirst, "Before reviewing code, implement it", BuildFirst),
        new("P112-TEST-03-g5", "g5", ReviewFirst, "First inspect code. Next edit it", ReviewFirst),
        new("P112-TEST-04-g5", "g5", BuildFirst, "First edit code. Next inspect it", BuildFirst)
    ];

    // The right answer by the label. The sequence of steps is set by the passport.
    public static OrderAnswer GoldFor(string label)
    {
        // The label R means a review before an edit.
        if (label == ReviewFirst)
            return new OrderAnswer(ReviewFirst, ["review", "implement"]);

        // The label B means an edit before a review.
        if (label == BuildFirst)
            return new OrderAnswer(BuildFirst, ["implement", "review"]);

        // Any other label is an error of the setup and not an admissible case.
        throw new InvalidOperationException($"Неизвестная метка материала: '{label}'.");
    }

    // The normalization of the content: lower case, only letters, digits and spaces,
    // single spaces. So a new name of a file and another punctuation do not create
    // a new family.
    public static string Normalize(string content)
    {
        // The collector of the normalized characters.
        var builder = new StringBuilder(content.Length);

        // The mark that the previous written character was a space.
        var lastWasSpace = true;

        // The traversal goes over the characters of the source text.
        foreach (var character in content)
        {
            // Letters and digits get into the normalized text in lower case.
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
                lastWasSpace = false;
                continue;
            }

            // Any separator turns into one space.
            if (!lastWasSpace)
            {
                builder.Append(' ');
                lastWasSpace = true;
            }
        }

        // A trailing space is removed, otherwise it would change the fingerprint.
        return builder.ToString().TrimEnd();
    }

    // All known rows of the material: the training set and the external exam.
    public static IEnumerable<PoolRow> AllKnownRows()
    {
        // The training set goes first, the exam second.
        return InterleavedPool.Concat(ExternalTest);
    }
}
