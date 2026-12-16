namespace P11201;

// One record of the ledger of the material: what exactly the arm declares about this row.
// The declared fields (the family, the template, the label) are deliberately separated from the content:
// the independent comparison below checks them BY THE CONTENT and not by the names.
public sealed record MaterialLedgerEntry(
    string RowId,
    string DeclaredFamily,
    string DeclaredTemplate,
    string Split,
    string DeclaredLabel,
    string Content,
    string ContentHash,
    string NormalizedContentHash);

// The ledger of the material of one arm: the declared policy, the declared counters and
// the declared families next to the actual rows.
public sealed record MaterialLedger(
    string Arm,
    string PolicyName,
    string ClaimedSplitDescription,
    string[] ClaimedTrainFamilies,
    string[] ClaimedDevFamilies,
    int ClaimedTrainCount,
    int ClaimedDevCount,
    MaterialLedgerEntry[] Entries);

// The producer of the material: exactly here lives the only factor of the experiment.
// Arm A splits by separate rows, arm B by whole families.
// This class does not touch the training mechanism and the exam.
public static class SplitMaterializer
{
    // The name of the part "training" in the ledger.
    public const string TrainSplit = "TRAIN";

    // The name of the part "validation set" in the ledger.
    public const string DevSplit = "DEV";

    // Arm A: a split by rows. The first six rows of the shuffled set
    // go to the training, the last two to the validation set. The families are not
    // taken into account at that, so g3 and g4 turn out on both sides of the boundary.
    public static MaterialLedger MaterializeRowLevel()
    {
        // The first six rows of the shuffled set.
        var train = FrozenFamilyPool.InterleavedPool.Take(6).ToArray();

        // The last two rows of the same set.
        var dev = FrozenFamilyPool.InterleavedPool.Skip(6).ToArray();

        // The ledger is assembled from these two parts.
        return BuildLedger(
            "A",
            "построчное разбиение перемешанного набора",
            "первые 6 строк набора в обучение, последние 2 в проверочный набор; семьи не учитываются",
            train,
            dev);
    }

    // Arm B: a split by whole families. The families g1, g2 and g3 go completely to
    // the training, the family g4 completely to the validation set. Inside a family the rows
    // go in a pair: first variant R, then variant B.
    public static MaterialLedger MaterializeFamilyGroups()
    {
        // The families given to the training completely.
        var trainFamilies = new[] { "g1", "g2", "g3" };

        // The family given to the validation set completely.
        var devFamilies = new[] { "g4" };

        // The training rows are taken family by family, inside a family R, then B.
        var train = trainFamilies
            .SelectMany(family => FrozenFamilyPool.InterleavedPool
                .Where(row => row.FamilyKey == family)
                .OrderBy(row => row.TemplateKey == FrozenFamilyPool.ReviewFirst ? 0 : 1))
            .ToArray();

        // The rows of the validation set are taken in the same order inside their family.
        var dev = devFamilies
            .SelectMany(family => FrozenFamilyPool.InterleavedPool
                .Where(row => row.FamilyKey == family)
                .OrderBy(row => row.TemplateKey == FrozenFamilyPool.ReviewFirst ? 0 : 1))
            .ToArray();

        // The ledger is assembled from these two parts.
        return BuildLedger(
            "B",
            "разбиение по целым исходным семьям",
            "семьи g1, g2, g3 целиком в обучение, семья g4 целиком в проверочный набор",
            train,
            dev);
    }

    // The common assembly of the ledger: the declared counters and families are counted from
    // the actual rows, so an honest ledger cannot diverge from
    // itself; a corruption is introduced only by a separate control.
    private static MaterialLedger BuildLedger(
        string arm,
        string policyName,
        string claimedSplitDescription,
        PoolRow[] train,
        PoolRow[] dev)
    {
        // The records of the training.
        var trainEntries = train.Select(row => ToEntry(row, TrainSplit));

        // The records of the validation set.
        var devEntries = dev.Select(row => ToEntry(row, DevSplit));

        // The ready ledger of the arm.
        return new MaterialLedger(
            arm,
            policyName,
            claimedSplitDescription,
            train.Select(row => row.FamilyKey).Distinct().OrderBy(key => key).ToArray(),
            dev.Select(row => row.FamilyKey).Distinct().OrderBy(key => key).ToArray(),
            train.Length,
            dev.Length,
            trainEntries.Concat(devEntries).ToArray());
    }

    // Turning a row of the material into a record of the ledger with both fingerprints.
    private static MaterialLedgerEntry ToEntry(PoolRow row, string split)
    {
        // The declared fields match the content here: this is an honest ledger.
        return new MaterialLedgerEntry(
            row.RowId,
            row.FamilyKey,
            row.TemplateKey,
            split,
            row.Label,
            row.Content,
            row.ContentHash,
            row.NormalizedContentHash);
    }

    // The training examples of the native mechanism from a part of the ledger.
    // The features of the predicates are deliberately empty: otherwise the right answer would get into
    // the input of the representation, and the training would measure its own hint.
    public static LogicalKnnTrainingExampleRow[] LessonsFor(MaterialLedger ledger, string split)
    {
        // Only the records of the needed part are taken, in the order of the ledger.
        return ledger.Entries
            .Where(entry => entry.Split == split)
            .Select(entry => new LogicalKnnTrainingExampleRow(
                entry.RowId,
                entry.Content,
                FrozenFamilyPool.GoldFor(entry.DeclaredLabel)))
            .ToArray();
    }
}

// An intermediate row of a lesson: the name, the text of the request and the right answer.
// Needed so that the assembly of the lessons does not depend on the generic types of the native mechanism.
public sealed record LogicalKnnTrainingExampleRow(string RowId, string Content, OrderAnswer Answer);
