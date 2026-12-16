namespace P11201;

// One finding of the comparison: a machine code and a human explanation.
public sealed record VerificationFinding(string Code, string Message);

// The decision of the comparison. It is visible separately how many rows are checked and how many families
// turned out on both sides of the boundary training/validation.
public sealed record VerificationVerdict(
    bool Accepted,
    int CheckedRows,
    int SharedFamilyCount,
    string[] SharedFamilies,
    int AliasResolvedRows,
    VerificationFinding[] Findings);

// An independent comparison of the ledger of the material with the frozen set.
//
// This comparison receives NEITHER the name of the mutation, NOR the name of the arm, NOR the expected
// outcome: at the input there are only the ledger and the frozen set. The right answer
// is brought by the passport in a separate field and is compared with it already by the calling side.
// The comparison does not train and does not query the trained memory: there is not a single call of
// Train or ExecuteAsync here.
public static class MaterialLedgerVerifier
{
    // The check of one ledger by the content of the rows.
    public static VerificationVerdict Verify(MaterialLedger ledger, PoolRow[] learningPool, PoolRow[] externalTest)
    {
        // The accumulator of the findings. An empty list means an accepted ledger.
        var findings = new List<VerificationFinding>();

        // All known rows: the training set plus the external exam.
        var known = learningPool.Concat(externalTest).ToArray();

        // An index from the exact bytes of the content to a row of the set.
        var byExactContent = known
            .GroupBy(row => row.ContentHash)
            .ToDictionary(group => group.Key, group => group.First());

        // An index from the normalized content to a row of the set.
        var byNormalizedContent = known
            .GroupBy(row => row.NormalizedContentHash)
            .ToDictionary(group => group.Key, group => group.First());

        // The names of the rows must not be repeated: one name is one row of the memory.
        foreach (var duplicate in ledger.Entries.GroupBy(entry => entry.RowId).Where(group => group.Count() > 1))
            findings.Add(new VerificationFinding(
                "DUPLICATE_ROW_ID",
                $"Имя строки '{duplicate.Key}' встречается в ведомости {duplicate.Count()} раза."));

        // The families determined by the content are put here, by the parts of the ledger.
        var resolvedTrainFamilies = new List<string>();
        var resolvedDevFamilies = new List<string>();

        // The counter of the rows recognized only by the normalized content.
        var aliasResolved = 0;

        // Every record of the ledger is checked separately.
        foreach (var entry in ledger.Entries)
        {
            // First a match by the exact bytes of the content is sought.
            var matched = byExactContent.TryGetValue(entry.ContentHash, out var exact) ? exact : null;

            // If there is no exact match, a match by the normalized text is sought.
            if (matched is null && byNormalizedContent.TryGetValue(entry.NormalizedContentHash, out var normalized))
            {
                // A renaming and an edit of the punctuation do not create a new family.
                matched = normalized;
                aliasResolved++;
                findings.Add(new VerificationFinding(
                    "ALIAS_CONTENT_RESOLVED",
                    $"Строка '{entry.RowId}' узнана только по приведённому тексту: это тот же материал, что '{normalized.RowId}' (семья {normalized.FamilyKey})."));
            }

            // A content that is not in the frozen set cannot be accepted.
            if (matched is null)
            {
                findings.Add(new VerificationFinding(
                    "CONTENT_NOT_IN_FROZEN_POOL",
                    $"Содержание строки '{entry.RowId}' отсутствует в замороженном наборе."));
                continue;
            }

            // The declared family must match the family determined by the content.
            if (matched.FamilyKey != entry.DeclaredFamily)
                findings.Add(new VerificationFinding(
                    "DECLARED_FAMILY_CONTRADICTS_CONTENT",
                    $"Строка '{entry.RowId}' объявлена семьёй '{entry.DeclaredFamily}', но по содержанию принадлежит семье '{matched.FamilyKey}'."));

            // The declared label must match the label by the content too.
            if (matched.Label != entry.DeclaredLabel)
                findings.Add(new VerificationFinding(
                    "DECLARED_LABEL_CONTRADICTS_CONTENT",
                    $"Строка '{entry.RowId}' объявлена меткой '{entry.DeclaredLabel}', но по содержанию её метка '{matched.Label}'."));

            // The content of the external exam has no right to get into either the training
            // or the validation set, even under a new name.
            if (externalTest.Any(test => test.ContentHash == matched.ContentHash))
                findings.Add(new VerificationFinding(
                    "EXTERNAL_TEST_CONTENT_INSIDE_TRAIN_OR_DEV",
                    $"Строка '{entry.RowId}' в части '{entry.Split}' содержит материал внешнего экзамена ('{matched.RowId}')."));

            // The family by the content is remembered for the comparison of the declared sets of families.
            if (entry.Split == SplitMaterializer.TrainSplit)
                resolvedTrainFamilies.Add(matched.FamilyKey);
            else if (entry.Split == SplitMaterializer.DevSplit)
                resolvedDevFamilies.Add(matched.FamilyKey);
            else
                findings.Add(new VerificationFinding(
                    "UNKNOWN_SPLIT_NAME",
                    $"Строка '{entry.RowId}' отнесена к неизвестной части '{entry.Split}'."));
        }

        // The actual counters of the parts are counted by the ledger itself.
        var actualTrainCount = ledger.Entries.Count(entry => entry.Split == SplitMaterializer.TrainSplit);
        var actualDevCount = ledger.Entries.Count(entry => entry.Split == SplitMaterializer.DevSplit);

        // The declared counters must match the actual ones.
        if (actualTrainCount != ledger.ClaimedTrainCount || actualDevCount != ledger.ClaimedDevCount)
            findings.Add(new VerificationFinding(
                "COUNT_CLAIM_MISMATCH",
                $"Заявлено обучение {ledger.ClaimedTrainCount} и проверка {ledger.ClaimedDevCount}, фактически {actualTrainCount} и {actualDevCount}."));

        // The declared families of the training must match those determined by the content.
        var resolvedTrainSet = resolvedTrainFamilies.Distinct().OrderBy(key => key).ToArray();
        if (!resolvedTrainSet.SequenceEqual(ledger.ClaimedTrainFamilies.OrderBy(key => key)))
            findings.Add(new VerificationFinding(
                "TRAIN_FAMILY_SET_CLAIM_MISMATCH",
                $"Заявленные семьи обучения [{string.Join(", ", ledger.ClaimedTrainFamilies)}] не совпали с определёнными по содержанию [{string.Join(", ", resolvedTrainSet)}]."));

        // The same for the declared families of the validation set.
        var resolvedDevSet = resolvedDevFamilies.Distinct().OrderBy(key => key).ToArray();
        if (!resolvedDevSet.SequenceEqual(ledger.ClaimedDevFamilies.OrderBy(key => key)))
            findings.Add(new VerificationFinding(
                "DEV_FAMILY_SET_CLAIM_MISMATCH",
                $"Заявленные семьи проверки [{string.Join(", ", ledger.ClaimedDevFamilies)}] не совпали с определёнными по содержанию [{string.Join(", ", resolvedDevSet)}]."));

        // The families that turned out on both sides of the boundary. This is a measured quantity
        // of the factor and not a corruption: in the arm by rows it is legitimately greater than zero.
        var shared = resolvedTrainSet.Intersect(resolvedDevSet).OrderBy(key => key).ToArray();

        // The ledger is accepted if there is not a single finding except the recognized aliases.
        var blocking = findings.Where(finding => finding.Code != "ALIAS_CONTENT_RESOLVED").ToArray();

        // The decision of the comparison with the full list of findings.
        return new VerificationVerdict(
            blocking.Length == 0,
            ledger.Entries.Length,
            shared.Length,
            shared,
            aliasResolved,
            findings.ToArray());
    }
}
