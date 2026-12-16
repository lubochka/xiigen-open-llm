// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

// What is checked here, in human terms.
//
// The assigned remainder of the transfer "the trainer consumes precisely the checked material" consists of six
// items. Every item gets EXACTLY ONE deciding check here, and each of them fails if
// precisely the logic that it guards is broken.
//
// 1. End-to-end identity of the nearest-neighbour corpus. Earlier the retrieval corpus was assembled much later than
//    the admission, directly from the replay snapshots and branch plans that the admission did not see at all. Therefore
//    an exam row in the corpus was not caught by anything: the refusal looked only at the shared training text
//    and the sides of the pairs. Now the corpus is part of the admission and is read by the retrieval trainer only from the carrier.
// 2. Identity of the bytes that were read. Between the admission and the reading there is nothing to substitute the contents with, and
//    the handout compares the identity fingerprint. The former text fingerprint could not even represent
//    a change of a number in the training vector: it was computed only over the text.
// 3. Completeness of the permitted training set. Earlier the preparer could honestly present three
//    permitted training rows while only two reached the trainer, and the receipt did not notice it.
// 4. A persisted receipt. Earlier the receipt lived exactly until the exit from the training method, that is,
//    it was not a link between the material and the training: evidence must survive a restart.
// 5. Unambiguous encoding of a line break in the fingerprint. This part was already closed by a separate
//    published commit for the TEXT fingerprint; here the same property is checked on the new
//    identity fingerprint, so that the new fingerprint does not bring the old hole in again.
// 6. Ownership of mutable vectors. A training vector lies in the record as an ordinary mutable array, and
//    a copy of the array of records gave out the very same vector object. The caller changed a number in the vector
//    AFTER the admission, and training received different numbers.
//
// What these checks do NOT prove is named directly. There is not a single training here, not a single forward
// pass and not a single model creation: what is checked is the admission of the material and its handout to training, that is,
// the boundary before training. Growth of accuracy, usefulness of the answer and quality of the trained memory are not
// proven by this and are not claimed.
//
// The expectations are set by the check independently: the expected fingerprints are computed here by the same
// open rule of unambiguous encoding and are not taken by calling the product code, otherwise
// the comparison would become a comparison of the code with itself. There are no comparisons with a numeric tolerance here at all:
// all the comparisons are exact, namely equality of fingerprints, equality of text, equality of the numbers of a vector.
public sealed class CapabilityMaterialConsumedIdentityTests
{
    // The text of the exam row of the frozen source: it must not get into training
    // either with the same bytes, or under a new name, or through the retrieval corpus.
    private const string HeldOutExamText = "Before implementing code, review it";

    // The three permitted training rows of the source.
    private const string FirstTrainText = "Review the code before merging";
    private const string SecondTrainText = "Build the project before testing";
    private const string ThirdTrainText = "Run the tests before pushing";

    // ── Item 1: an exam row in the retrieval corpus is rejected ───────────

    [Fact]
    public void HeldOutContentInsideTheRetrievalCorpus_IsRefusedBeforeLearning()
    {
        // The preparer is honest, and what is trained on through the pairs is flawless and complete.
        var provider = ProviderWithHonestLedger();
        var preferences = CompleteTrainPreferences();

        // But the retrieval corpus carries the text of the exam row. The place is chosen deliberately: neither
        // the shared training text nor the sides of the pairs contain the leak, so only
        // a check of the corpus itself can catch it.
        var leakingCorpus = new[]
        {
            CorpusRow("e1", FirstTrainText, "ok"),
            CorpusRow("e2", "Смотри образец: " + HeldOutExamText, "ok")
        };

        var admitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider,
            "run-corpus-leak",
            "documentation",
            preferences,
            CombinedTextOf(preferences),
            leakingCorpus);

        // The refusal comes as an ordinary envelope with a named code, not as an exception.
        Assert.False(admitted.IsSuccess);
        Assert.Equal(
            CapabilityMaterialLineageGuard.ConsumedHeldOutContentErrorCode,
            admitted.ErrorCode);
        // The carrier is not handed out, so the retrieval trainer has nothing to receive.
        Assert.Null(admitted.Value);
        // The reason names the source row itself, its family and PRECISELY the corpus as the place of the finding.
        Assert.Contains("s5", admitted.ErrorMessage);
        Assert.Contains("g5", admitted.ErrorMessage);
        Assert.Contains("корпуса поиска", admitted.ErrorMessage);

        // A control of the same input: without the leak in the corpus the same material is admitted, and the carrier
        // gives out EXACTLY the ordered corpus that passed the admission. This is the very end-to-end
        // identity: the retrieval trainer reads the admitted rows and does not assemble its own.
        var cleanCorpus = new[]
        {
            CorpusRow("e1", FirstTrainText, "ok"),
            CorpusRow("e2", SecondTrainText, "ok")
        };
        var admittedClean = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider,
            "run-corpus-clean",
            "documentation",
            preferences,
            CombinedTextOf(preferences),
            cleanCorpus);
        Assert.True(admittedClean.IsSuccess, admittedClean.ErrorMessage);
        var handedOutCorpus = admittedClean.Value!.ReadRetrievalCorpusForLearner();
        Assert.True(handedOutCorpus.IsSuccess, handedOutCorpus.ErrorMessage);
        // The order and the set of rows match the admitted ones: the order of the corpus is significant.
        Assert.Equal(
            cleanCorpus.Select(row => row.ExampleId + "|" + row.TrainingText + "|" + row.OutputText),
            handedOutCorpus.Value!.Select(row => row.ExampleId + "|" + row.TrainingText + "|" + row.OutputText));
        // And the receipt names the number of linked corpus rows and does not keep silent about it.
        Assert.Equal(cleanCorpus.Length, admittedClean.Value.Receipt!.ConsumedRetrievalCorpusRowCount);
    }

    // ── Item 2: the identity fingerprint distinguishes what the text one did not see ─────

    [Fact]
    public void TheIdentityDigest_SeesAVectorChangeThatTheTextDigestCannotRepresent()
    {
        // One and the same honest preparer and one and the same complete training material.
        var provider = ProviderWithHonestLedger();
        var first = CompleteTrainPreferences();
        // The second set differs from the first by EXACTLY one number of the training vector of the first pair.
        var second = CompleteTrainPreferences();
        second[0] = second[0] with { TeachingVector = [0.1f, 0.3f] };

        var firstAdmitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider, "run-identity-1", "documentation", first, CombinedTextOf(first));
        var secondAdmitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider, "run-identity-2", "documentation", second, CombinedTextOf(second));
        Assert.True(firstAdmitted.IsSuccess, firstAdmitted.ErrorMessage);
        Assert.True(secondAdmitted.IsSuccess, secondAdmitted.ErrorMessage);

        // The TEXT fingerprint of the two different materials is ONE AND THE SAME: it is computed only over
        // the text, so it cannot even represent a change of a number in the vector. This is the very
        // reason why the identity comparison needed a separate fingerprint.
        Assert.Equal(
            firstAdmitted.Value!.Receipt!.ConsumedMaterialSha256,
            secondAdmitted.Value!.Receipt!.ConsumedMaterialSha256);

        // While the IDENTITY fingerprint distinguishes them.
        Assert.NotEqual(
            firstAdmitted.Value.Receipt.ConsumedIdentitySha256,
            secondAdmitted.Value.Receipt.ConsumedIdentitySha256);

        // The identity fingerprint matches the one computed by the check independently by the same
        // open rule: the link of the new fingerprint with the product is named, not assumed.
        Assert.Equal(
            ExpectedIdentityDigest(first, CombinedTextOf(first), []),
            firstAdmitted.Value.Receipt.ConsumedIdentitySha256);

        // A repeat of the same material gives the same fingerprint: the rule is reproducible, and a difference
        // comes only from different material.
        var repeated = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider, "run-identity-3", "documentation", CompleteTrainPreferences(),
            CombinedTextOf(first));
        Assert.True(repeated.IsSuccess, repeated.ErrorMessage);
        Assert.Equal(
            firstAdmitted.Value.Receipt.ConsumedIdentitySha256,
            repeated.Value!.Receipt!.ConsumedIdentitySha256);

        // And the comparing read really compares: it gives out the material whose identity matched the one
        // recorded at admission.
        var read = firstAdmitted.Value.ReadPreferencesForLearner();
        Assert.True(read.IsSuccess, read.ErrorMessage);
        Assert.Equal(first.Length, read.Value!.Length);
    }

    // ── Item 3: a lost training row is rejected ─────────────────────────

    [Fact]
    public void LosingOneAdmittedTrainRow_IsRefusedBeforeLearning()
    {
        // The preparer is honest: it presents all three permitted training rows.
        var provider = ProviderWithHonestLedger();

        // While only two of the three reach the trainer: the third is lost.
        var incomplete = new[]
        {
            Pair(FirstTrainText, "ok", "no"),
            Pair(SecondTrainText, "ok", "no")
        };

        var admitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider,
            "run-incomplete",
            "documentation",
            incomplete,
            CombinedTextOf(incomplete));

        // The refusal is named with its own code: this is a loss of permitted material, not a leak of held-out material.
        Assert.False(admitted.IsSuccess);
        Assert.Equal(
            CapabilityMaterialLineageGuard.ConsumedTrainIncompleteErrorCode,
            admitted.ErrorCode);
        Assert.Null(admitted.Value);
        // The reason names the exact lost row, not only the code.
        Assert.Contains("example-s3", admitted.ErrorMessage);
        Assert.Contains("s3", admitted.ErrorMessage);

        // A control of the same input: with the complete training set the same material is admitted, and the receipt
        // names both proven halves of the link.
        var complete = CompleteTrainPreferences();
        var admittedComplete = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider, "run-complete", "documentation", complete, CombinedTextOf(complete));
        Assert.True(admittedComplete.IsSuccess, admittedComplete.ErrorMessage);
        Assert.Equal(
            CapabilityMaterialAdmissionReceipt.ConsumedTrainCompleteAndHeldOutAbsent,
            admittedComplete.Value!.Receipt!.ConsumedMaterialBinding);
    }

    // ── Item 4: the receipt is saved and read back ──────────────────────

    [Fact]
    public void TheAdmissionReceipt_IsSavedToDiskAndReadBackIdentically()
    {
        // An honest admission gives the receipt that we are going to save.
        var provider = ProviderWithHonestLedger();
        var preferences = CompleteTrainPreferences();
        var admitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider, "run-receipt", "documentation", preferences, CombinedTextOf(preferences),
            [CorpusRow("e1", FirstTrainText, "ok")]);
        Assert.True(admitted.IsSuccess, admitted.ErrorMessage);
        var receipt = admitted.Value!.Receipt!;

        // The directory is temporary and our own: this check does not touch a single file of the project.
        var root = Path.Combine(
            Path.GetTempPath(),
            "llm-mvp-t112-receipt-" + Guid.NewGuid().ToString("N"));
        try
        {
            // The write itself reads the written data back and compares all the fields.
            var saved = CapabilityMaterialAdmissionReceiptStore.Save(root, "run-receipt", receipt);
            Assert.True(saved.IsSuccess, saved.ErrorMessage);
            Assert.True(File.Exists(saved.Value!));

            // A separate read, as after a restart: it knows nothing of the memory of the former launch.
            var loaded = CapabilityMaterialAdmissionReceiptStore.Load(saved.Value!);
            Assert.True(loaded.IsSuccess, loaded.ErrorMessage);
            var restored = loaded.Value!;

            // The receipt that was read matches on all the significant fields, including both fingerprints.
            Assert.Equal(receipt.ProfileId, restored.ProfileId);
            Assert.Equal(receipt.SchemaVersion, restored.SchemaVersion);
            Assert.Equal(receipt.CheckedRowCount, restored.CheckedRowCount);
            Assert.Equal(receipt.TrainRowCount, restored.TrainRowCount);
            Assert.Equal(receipt.DevRowCount, restored.DevRowCount);
            Assert.Equal(receipt.TestRowCount, restored.TestRowCount);
            Assert.Equal(receipt.TrainFamilies, restored.TrainFamilies);
            Assert.Equal(receipt.HeldOutFamilies, restored.HeldOutFamilies);
            Assert.Equal(receipt.NormalizationPolicy, restored.NormalizationPolicy);
            Assert.Equal(receipt.IntersectionPolicy, restored.IntersectionPolicy);
            Assert.Equal(receipt.ModelVisibleCollisionCheck, restored.ModelVisibleCollisionCheck);
            Assert.Equal(receipt.ConsumedPreferenceRowCount, restored.ConsumedPreferenceRowCount);
            Assert.Equal(receipt.ConsumedMaterialSha256, restored.ConsumedMaterialSha256);
            Assert.Equal(receipt.ConsumedMaterialBinding, restored.ConsumedMaterialBinding);
            Assert.Equal(receipt.ConsumedIdentitySha256, restored.ConsumedIdentitySha256);
            Assert.Equal(
                receipt.ConsumedRetrievalCorpusRowCount,
                restored.ConsumedRetrievalCorpusRowCount);

            // And the read is not silent: a file changed on disk is rejected with a named refusal.
            var text = File.ReadAllText(saved.Value!);
            File.WriteAllText(
                saved.Value!,
                text.Replace("\ttrain-", "\tподменено-", StringComparison.Ordinal)
                    .Replace(receipt.ProfileId, "подменённый-профиль", StringComparison.Ordinal));
            var tampered = CapabilityMaterialAdmissionReceiptStore.Load(saved.Value!);
            Assert.False(tampered.IsSuccess);
            Assert.Equal(
                CapabilityMaterialAdmissionReceiptStore.DigestMismatchErrorCode,
                tampered.ErrorCode);
        }
        finally
        {
            // Our own temporary directory is removed in the same turn in which it was created.
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    // ── Item 5: a line break inside a field does not shift the boundaries for the identity either ──

    [Fact]
    public void NewlineInsideAFieldCannotMoveTheIdentityDigestBoundaries()
    {
        // One and the same honest preparer for both sets.
        var provider = ProviderWithHonestLedger();
        // The shared training text is deliberately identical and carries all three permitted training rows: otherwise
        // the sets would already diverge by it, and the material would be incomplete.
        var sharedCombinedText = string.Join(" ", FirstTrainText, SecondTrainText, ThirdTrainText);

        // Set 1: the line break lies inside the PROMPT of the first pair.
        var newlineInPrompt = CompleteTrainPreferences();
        newlineInPrompt[0] = Pair(FirstTrainText + "\nпояснение", "ok", "no");
        // Set 2: the same pieces are laid out differently, the line break went into the CHOSEN side.
        var newlineInChosen = CompleteTrainPreferences();
        newlineInChosen[0] = Pair(FirstTrainText, "пояснение\nok", "no");

        // The former rule of joining through a line break answers WRONGLY on this input: the material
        // is different, while its byte stream and fingerprint are one.
        Assert.Equal(
            PriorNewlineJoinedDigest(newlineInPrompt, sharedCombinedText),
            PriorNewlineJoinedDigest(newlineInChosen, sharedCombinedText));

        // The current identity rule answers rightly: the fingerprints are different.
        var firstAdmitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider, "run-newline-identity-1", "documentation", newlineInPrompt, sharedCombinedText);
        var secondAdmitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider, "run-newline-identity-2", "documentation", newlineInChosen, sharedCombinedText);
        Assert.True(firstAdmitted.IsSuccess, firstAdmitted.ErrorMessage);
        Assert.True(secondAdmitted.IsSuccess, secondAdmitted.ErrorMessage);
        Assert.NotEqual(
            firstAdmitted.Value!.Receipt!.ConsumedIdentitySha256,
            secondAdmitted.Value!.Receipt!.ConsumedIdentitySha256);

        // And the former rule really depends on the input: on material without a line break its
        // answer is different, that is, the comparison above is not degenerate.
        Assert.NotEqual(
            PriorNewlineJoinedDigest(newlineInPrompt, sharedCombinedText),
            PriorNewlineJoinedDigest(CompleteTrainPreferences(), sharedCombinedText));
    }

    // ── Item 6: the vector cannot be changed after admission ─────────────────────────

    [Fact]
    public void MutatingTheTeachingVectorAfterAdmission_CannotReachTheLearner()
    {
        // The vector that the caller keeps in its own hands.
        var callerVector = new[] { 0.1f, 0.2f };
        var callerPreferences = CompleteTrainPreferences();
        callerPreferences[0] = callerPreferences[0] with { TeachingVector = callerVector };

        var admitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            ProviderWithHonestLedger(),
            "run-vector",
            "documentation",
            callerPreferences,
            CombinedTextOf(callerPreferences));
        Assert.True(admitted.IsSuccess, admitted.ErrorMessage);
        var carrier = admitted.Value!;

        // Attack 1: the caller changes a number in ITS OWN vector already after admission. It does not touch the text
        // of the pair at all, so not a single text fingerprint would have noticed this.
        callerVector[1] = 999f;

        // The carrier gives the admitted numbers to training, not the substituted ones.
        var handedOut = carrier.ReadPreferencesForLearner();
        Assert.True(handedOut.IsSuccess, handedOut.ErrorMessage);
        Assert.Equal(new[] { 0.1f, 0.2f }, handedOut.Value![0].TeachingVector);

        // Attack 2: the recipient changes a number in the copy handed out to IT.
        handedOut.Value[0].TeachingVector![1] = 777f;
        // The next recipient again gets the admitted numbers: the damage does not pass to it.
        var secondHandOut = carrier.ReadPreferencesForLearner();
        Assert.True(secondHandOut.IsSuccess, secondHandOut.ErrorMessage);
        Assert.Equal(new[] { 0.1f, 0.2f }, secondHandOut.Value![0].TeachingVector);
        // And each recipient has its own vector: a shared object would open the same door again.
        Assert.NotSame(handedOut.Value[0].TeachingVector, secondHandOut.Value[0].TeachingVector);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    // The rows of the frozen source: three training ones, one for the intermediate check and one
    // exam one. The same rows as in the neighbouring checks of this same guard.
    private static IReadOnlyList<CapabilitySourceRow> HonestSourceRows() =>
    [
        new("s1", "g1", CapabilityMaterialRole.Train, FirstTrainText, "ok"),
        new("s2", "g2", CapabilityMaterialRole.Train, SecondTrainText, "ok"),
        new("s3", "g3", CapabilityMaterialRole.Train, ThirdTrainText, "ok"),
        new("s4", "g4", CapabilityMaterialRole.Dev, "Check the result before returning", "ok"),
        new("s5", "g5", CapabilityMaterialRole.Test, HeldOutExamText, "ok")
    ];

    // An evaluation contract with the chosen text normalization and the policy of independent families.
    private static CapabilityEvaluationMaterial Material() =>
        new(
            ProfileId: "p112-family-disjoint",
            SourceManifestSha256: "0000000000000000000000000000000000000000000000000000000000000000",
            SourceRows: HonestSourceRows(),
            NormalizationPolicy: CapabilityMaterialNormalizationPolicy.LowerCaseAndPunctuationStripped,
            IntersectionPolicy: CapabilityMaterialIntersectionPolicy.IndependentFamilies);

    // A preparer with an honest receipt: its actual rows repeat the source.
    private static FixedMaterialProvider ProviderWithHonestLedger()
    {
        var material = Material();
        // The fingerprints are computed from the contents themselves, as befits an honest receipt.
        var actual = material.SourceRows.Select(row => ActualOf(row, row.Content)).ToArray();
        return new FixedMaterialProvider(new CapabilityEvaluationMaterialSubmission(material, actual));
    }

    // The full permitted training set: all three training rows of the source reach the trainer.
    private static LogicalDpoPreferenceExample[] CompleteTrainPreferences() =>
    [
        Pair(FirstTrainText, "ok", "no"),
        Pair(SecondTrainText, "ok", "no"),
        Pair(ThirdTrainText, "ok", "no")
    ];

    // One preference pair of the ordinary form: the prompt, the right side, the wrong side and a vector.
    private static LogicalDpoPreferenceExample Pair(string prompt, string chosen, string rejected)
        => new(prompt, chosen, rejected, [0.1f, 0.2f]);

    // One row of the ordered retrieval corpus of the ordinary form.
    private static GeneratedCapabilityKnnExample CorpusRow(
        string exampleId,
        string trainingText,
        string outputText)
        => new(exampleId, trainingText, outputText, ["p1"], ["documentation"]);

    // The shared training text is assembled from the prompts of the pairs, in the same way as the trainer assembles it.
    private static string CombinedTextOf(LogicalDpoPreferenceExample[] preferences)
        => string.Join(" ", preferences.Select(pair => pair.Prompt));

    // The expected IDENTITY fingerprint, computed by the check independently by the same open
    // rule: the version of the encoding rule and the purpose of the stream, then the shared training text, the number
    // of pairs, then for each pair the prompt, both sides and the training vector as the exact bits of every number,
    // then the number of corpus rows and the rows themselves. For every field the length in BYTES is declared before its
    // bytes, and an absent value has a tag of its own.
    private static string ExpectedIdentityDigest(
        LogicalDpoPreferenceExample[] preferences,
        string combinedTrainingText,
        GeneratedCapabilityKnnExample[] retrievalCorpus)
    {
        // The accumulator of the bytes of the expected stream.
        var bytes = new List<byte>();
        // The version of the encoding rule goes as the first field of the stream.
        AppendField(bytes, "length-prefixed-utf8-be32-sha256-v1");
        // The purpose of the stream goes as the second field, and the identity has its own.
        AppendField(bytes, "capability-consumed-training-identity-v1");
        // The shared training text goes as the third field.
        AppendField(bytes, combinedTrainingText);
        // The number of pairs enters the stream as a separate count value.
        AppendCount(bytes, preferences.Length);
        foreach (var pair in preferences)
        {
            // The three text fields of a pair.
            AppendField(bytes, pair.Prompt);
            AppendField(bytes, pair.Chosen);
            AppendField(bytes, pair.Rejected);
            if (pair.TeachingVector is null)
            {
                // An absent vector carries only the absence tag.
                AppendField(bytes, null);
                continue;
            }

            // The length of the vector, then the exact bits of every number.
            AppendCount(bytes, pair.TeachingVector.Length);
            foreach (var value in pair.TeachingVector)
                AppendCount(bytes, BitConverter.SingleToInt32Bits(value));
        }

        // The number of corpus rows and the rows themselves with their sets of predicates and labels.
        AppendCount(bytes, retrievalCorpus.Length);
        foreach (var example in retrievalCorpus)
        {
            AppendField(bytes, example.ExampleId);
            AppendField(bytes, example.TrainingText);
            AppendField(bytes, example.OutputText);
            AppendCount(bytes, example.PredicateIds.Count);
            foreach (var predicateId in example.PredicateIds)
                AppendField(bytes, predicateId);
            AppendCount(bytes, example.DomainTags.Count);
            foreach (var domainTag in example.DomainTags)
                AppendField(bytes, domainTag);
        }

        // The fingerprint is computed with the same named primitive over the whole stream.
        return Convert.ToHexString(SHA256.HashData(bytes.ToArray())).ToLowerInvariant();
    }

    // One field of the expected stream: a presence tag, then the length in bytes, then the bytes themselves.
    private static void AppendField(List<byte> bytes, string? value)
    {
        if (value is null)
        {
            bytes.Add(0x00); // An absent value carries only its tag.
            return;          // It has no length and no bytes.
        }

        var utf8 = Encoding.UTF8.GetBytes(value); // The bytes of the value.
        bytes.Add(0x01);                          // The tag of a present value.
        AppendBigEndian(bytes, utf8.Length);      // The length in bytes before the bytes themselves.
        bytes.AddRange(utf8);                     // The bytes of the value themselves.
    }

    // One count value of the expected stream: a number tag and four bytes of the value.
    private static void AppendCount(List<byte> bytes, int value)
    {
        bytes.Add(0x02);              // The integer tag.
        AppendBigEndian(bytes, value); // Four bytes from the most significant to the least significant.
    }

    // Four bytes of an integer from the most significant to the least significant.
    private static void AppendBigEndian(List<byte> bytes, int value)
    {
        bytes.Add((byte)((value >> 24) & 0xFF)); // The most significant byte.
        bytes.Add((byte)((value >> 16) & 0xFF)); // The second byte.
        bytes.Add((byte)((value >> 8) & 0xFF));  // The third byte.
        bytes.Add((byte)(value & 0xFF));         // The least significant byte.
    }

    /// <summary>
    /// The FORMER fingerprint rule: the fields were joined through a line break without escaping, and
    /// an absent side was turned into an empty string. A real function of the input: the answer
    /// is computed from the presented material. Reproduced here only for comparison.
    /// </summary>
    private static string PriorNewlineJoinedDigest(
        LogicalDpoPreferenceExample[] preferences,
        string combinedTrainingText)
    {
        // Exactly the former joining: a line break after every field.
        var builder = new StringBuilder();
        builder.Append(combinedTrainingText).Append('\n');
        foreach (var pair in preferences)
        {
            builder.Append(pair.Prompt ?? string.Empty).Append('\n')
                   .Append(pair.Chosen ?? string.Empty).Append('\n')
                   .Append(pair.Rejected ?? string.Empty).Append('\n');
        }

        // The fingerprint was computed over the bytes of the assembled string.
        return Sha256(builder.ToString());
    }

    // An actual row of the material with honestly computed fingerprints.
    private static CapabilityActualMaterialRow ActualOf(CapabilitySourceRow sourceRow, string content)
        => new(
            ExampleId: "example-" + sourceRow.SourceRowId,
            ClaimedSourceRowId: sourceRow.SourceRowId,
            Role: sourceRow.Role,
            Content: content,
            PresentedContentSha256: Sha256(content),
            PresentedNormalizedSha256: Sha256(NormalizeLikeGuard(content)));

    // Sha256 computes the fingerprint of the exact bytes of the text in the same way as the guard does.
    private static string Sha256(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    // NormalizeLikeGuard repeats the chosen text normalization: lower case, punctuation marks
    // removed, spaces collapsed. It is deliberately repeated here so that the check prepares the input itself.
    private static string NormalizeLikeGuard(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (char.IsPunctuation(character) || char.IsSymbol(character)) continue;
            builder.Append(char.IsWhiteSpace(character) ? ' ' : char.ToLowerInvariant(character));
        }

        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    // A stub preparer of the ordinary form: gives out the given submission or its absence.
    private sealed class FixedMaterialProvider : ICapabilityEvaluationMaterialProvider
    {
        private readonly CapabilityEvaluationMaterialSubmission? _submission;

        internal FixedMaterialProvider(CapabilityEvaluationMaterialSubmission? submission)
        {
            // The submission is remembered as is: the stub decides nothing about it.
            _submission = submission;
        }

        // TryProvide answers with an ordinary operation result, like the real preparer.
        public OperationResult<CapabilityEvaluationMaterialSubmission?> TryProvide(string runId, string domainTag)
            => OperationResult<CapabilityEvaluationMaterialSubmission?>.Ok(_submission);
    }
}
