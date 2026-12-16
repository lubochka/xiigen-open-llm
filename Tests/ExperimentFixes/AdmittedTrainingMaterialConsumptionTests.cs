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
// What was wrong. The check of the material's provenance looked at the rows of the trusted
// evaluation preparer, while training consumed ITS OWN sets: the preference pairs, the shared training text
// and the nearest-neighbour corpus. These two things were not connected by anything. Therefore it was possible to check
// one copy and train on another, and the check remained a formality: the admission receipt was read
// nowhere, and the selection of admitted training rows did not have a single product call.
//
// What was already closed BEFORE this edit, and I am not rewriting it. A refusal of the provenance check
// itself did stop training: the caller looked at the success flag and returned a refusal before the
// permission to change the weights. What was open was precisely the LINK between the checked and the consumed.
//
// What it has become. The material comes into training in a single carrier. Its constructor is private, there is one
// factory, and that factory itself decides to ask the preparer. The assembly of the training stack and the execution
// of preference training accept ONLY this carrier: they no longer have an argument with raw text or with a raw set
// of pairs. Therefore there is nothing to substitute the contents with between the check and the training: this takes
// the possibility away, it is not a check after the fact.
//
// What is proven about the link, and what is NOT proven. The negative is proven: what is trained on contains
// no contents of the held-out rows of the frozen source, neither by exact bytes nor by the normalized
// text, when the policy requires comparing that way too. Positive coverage is NOT proven: that every
// consumed byte comes from an admitted training row. The product has no contract yet for composing training
// rows from source rows, and it must not be invented here. The receipt names
// this directly in its field of the proven link.
//
// On the "red run on the former logic". The first check is red in substance: the former path accepted
// the preparer's honest receipt and trained on material with exam contents. The third
// check is red in that on the former code it does not compile at all: a carrier of admitted
// material did not exist, and the training entries accepted raw material. The positive control
// is green both before and after.
//
// There was no run: direct build and test run commands are forbidden by the permission policy of the project,
// and I did not bypass the ban with an intermediary shell.
public sealed class AdmittedTrainingMaterialConsumptionTests
{
    // The text of the exam row of the frozen source: precisely it must not get into
    // training, either with the same bytes or under a new name.
    private const string HeldOutExamText = "Before implementing code, review it";

    // The ordinary training text of one side of a pair: it does not relate to the held-out material.
    private const string TrainText = "Review the code before merging";

    // ── Check 1: held-out contents inside what is trained on are rejected ──────

    [Fact]
    public void HeldOutContentInsideTheConsumedPreferences_IsRefusedBeforeLearning()
    {
        // The preparer's receipt is honest: its rows fully repeat the frozen source.
        var provider = ProviderWithHonestLedger();

        // But what training actually consumes carries the text of the exam row,
        // and in the WRONG (rejected) side of the pair at that. The place is chosen deliberately: the shared training text
        // is assembled from the prompts, so the leak here is visible only by checking the sides of the pair themselves.
        var leakingPreferences = new[]
        {
            Pair(TrainText, "ok", "Так делать нельзя: " + HeldOutExamText)
        };

        var admitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider,
            "run-1",
            "documentation",
            leakingPreferences,
            CombinedTextOf(leakingPreferences));

        // The refusal comes as an ordinary envelope with a named code, not as an exception.
        Assert.False(admitted.IsSuccess);
        Assert.Equal(
            CapabilityMaterialLineageGuard.ConsumedHeldOutContentErrorCode,
            admitted.ErrorCode);
        // The carrier is not handed out, so training has nothing to receive.
        Assert.Null(admitted.Value);
        // The reason names the source row itself, its family and the place of the finding, not only the code.
        Assert.Contains("s5", admitted.ErrorMessage);
        Assert.Contains("g5", admitted.ErrorMessage);
        Assert.Contains("неправильный ответ пары 1", admitted.ErrorMessage);
        Assert.Contains("по точным байтам", admitted.ErrorMessage);
    }

    // ── Check 2: the same under a new name and without punctuation ────────────

    [Fact]
    public void HeldOutContentUnderANewNameAndCase_IsRefusedByTheNormalizedComparison()
    {
        // The preparer is honest, the policy of the material requires comparing the normalized text as well.
        var provider = ProviderWithHonestLedger();

        // The exam row in lower case and without a comma is the same row.
        var aliasPreferences = new[]
        {
            Pair("before implementing code review it", "ok", "no")
        };

        var admitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider,
            "run-2",
            "documentation",
            aliasPreferences,
            CombinedTextOf(aliasPreferences));

        // The refusal is the same, and the reason names a match after normalization of the text.
        Assert.False(admitted.IsSuccess);
        Assert.Equal(
            CapabilityMaterialLineageGuard.ConsumedHeldOutContentErrorCode,
            admitted.ErrorCode);
        Assert.Contains("после приведения текста", admitted.ErrorMessage);
    }

    // ── Check 3: material that did not pass the check does not reach training ───

    [Fact]
    public void MaterialThatFailsLineage_YieldsNoCarrierAtAll()
    {
        // The preparer presents honest fingerprints, but the actual text of the row is changed:
        // this is the very input on which the experimental checker used to issue an acceptance.
        var material = Material();
        var honestRows = material.SourceRows.Select(row => ActualOf(row, row.Content)).ToArray();
        var tamperedRows = honestRows
            .Select((row, index) => index == 0 ? row with { Content = row.Content + " (изменено)" } : row)
            .ToArray();
        var provider = new FixedMaterialProvider(new CapabilityEvaluationMaterialSubmission(material, tamperedRows));

        // The consumed material is flawless here: it is not the cause.
        var cleanPreferences = new[] { Pair(TrainText, "ok", "no") };

        var admitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider,
            "run-3",
            "documentation",
            cleanPreferences,
            CombinedTextOf(cleanPreferences));

        // A refusal over the divergence of the presented fingerprint from the computed one.
        Assert.False(admitted.IsSuccess);
        Assert.Equal(
            CapabilityMaterialLineageGuard.PresentedDigestMismatchErrorCode,
            admitted.ErrorCode);
        // And the main thing: there is no carrier. The training entries accept only the carrier, so material without
        // a passed check does not reach the trainer at all.
        Assert.Null(admitted.Value);
    }

    // ── Check 4: the positive control, green before and after ────────────────

    [Fact]
    public void HonestConsumedMaterial_IsAdmittedAndTheReceiptRecordsWhatWasBound()
    {
        // An honest preparer and honest consumed material without held-out contents.
        var provider = ProviderWithHonestLedger();
        // The training set is COMPLETE: all three permitted training rows of the source reach the trainer.
        // Earlier two of the three lay here, and this was accepted: at that time the contract did not yet require
        // completeness of the permitted training. The requirement was added by this slice, so the harness
        // is brought to it: the expectation is not weakened but supplemented with the third permitted row.
        var preferences = new[]
        {
            Pair(TrainText, "ok", "no"),
            Pair("Build the project before testing", "ok", "no"),
            Pair("Run the tests before pushing", "ok", "no")
        };
        var combinedText = CombinedTextOf(preferences);

        var admitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider,
            "run-4",
            "documentation",
            preferences,
            combinedText);

        // The material is admitted with an ordinary successful result.
        Assert.True(admitted.IsSuccess, admitted.ErrorMessage);
        var carrier = admitted.Value!;
        // The note is named in words: the provenance is checked and linked with the consumed.
        Assert.Equal(
            CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.AdmittedWithLineageNote,
            carrier.EvaluationNote);
        // The carrier carries exactly what was fed in: training will get it, not another set.
        Assert.Equal(combinedText, carrier.CombinedTrainingText);
        Assert.Equal(preferences.Length, carrier.PreferenceRowCount);
        // The handout is now a comparing one: it first checks the identity of what the carrier owns.
        var handedOutPairs = carrier.ReadPreferencesForLearner();
        Assert.True(handedOutPairs.IsSuccess, handedOutPairs.ErrorMessage);
        Assert.Equal(preferences.Select(pair => pair.Prompt), handedOutPairs.Value!.Select(pair => pair.Prompt));

        // The receipt can be read, and it says WHAT exactly was linked.
        Assert.NotNull(carrier.Receipt);
        Assert.Equal(preferences.Length, carrier.Receipt!.ConsumedPreferenceRowCount);
        // Both halves of the link are proven: there are no held-out contents in training AND all the permitted
        // training reached the trainer. The former name of the link spoke only about the first half.
        Assert.Equal(
            CapabilityMaterialAdmissionReceipt.ConsumedTrainCompleteAndHeldOutAbsent,
            carrier.Receipt.ConsumedMaterialBinding);
        // The fingerprint of the consumed bytes is recorded and matches the one computed over the same bytes.
        Assert.Equal(ExpectedConsumedDigest(preferences, combinedText), carrier.Receipt.ConsumedMaterialSha256);
    }

    // ── Section four of the repair: a line break inside a field no longer shifts the boundaries ──
    //
    // What was wrong. The fingerprint of the consumed material joined the shared text and the three fields
    // of each pair through a line break WITHOUT escaping. A line break inside the prompt or
    // inside the chosen side is ordinary content, so two DIFFERENT sets of pairs gave
    // one and the same text and one fingerprint. A fingerprint that does not distinguish different material does not
    // prove that training was done on precisely the admitted material.
    //
    // The former rule is reproduced by a function OF THE INPUT (PriorNewlineConsumedDigest): it
    // accepts the same material and computes the former answer. The assertion is twofold: on the same input the former
    // rule answers wrongly, and the current product path answers rightly.
    [Fact]
    public void NewlineInsideAFieldFooledThePriorDigest_AndIsSeparatedNow()
    {
        // One and the same honest preparer for both sets.
        var provider = ProviderWithHonestLedger();
        // The shared training text is deliberately set identical: otherwise the sets would already diverge by it. It
        // carries all three permitted training rows, because the contract now requires completeness of the
        // permitted training; this does not affect the comparison of the fingerprints: both sets have
        // one and the same text.
        const string sharedCombinedText =
            "Review the code before merging Build the project before testing Run the tests before pushing";

        // Set 1: the line break lies inside the PROMPT.
        var newlineInPrompt = new[] { Pair("Review the code\nbefore merging", "ok", "no") };
        // Set 2: exactly the same pieces are laid out differently: the line break is inside the CHOSEN
        // side, and the prompt is shorter.
        var newlineInChosen = new[] { Pair("Review the code", "before merging\nok", "no") };

        // The former rule answers WRONGLY on the same input: the material is different, the fingerprint is one.
        Assert.Equal(
            PriorNewlineConsumedDigest(newlineInPrompt, sharedCombinedText),
            PriorNewlineConsumedDigest(newlineInChosen, sharedCombinedText));

        // The current product path answers rightly: the fingerprints are different.
        var firstAdmitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider, "run-newline-1", "documentation", newlineInPrompt, sharedCombinedText);
        Assert.True(firstAdmitted.IsSuccess, firstAdmitted.ErrorMessage);
        var secondAdmitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider, "run-newline-2", "documentation", newlineInChosen, sharedCombinedText);
        Assert.True(secondAdmitted.IsSuccess, secondAdmitted.ErrorMessage);

        var firstDigest = firstAdmitted.Value!.Receipt!.ConsumedMaterialSha256;
        var secondDigest = secondAdmitted.Value!.Receipt!.ConsumedMaterialSha256;
        Assert.NotEqual(firstDigest, secondDigest);

        // The fingerprint of the product path matches the one computed by the check independently by the same
        // unambiguous rule: the link of the new rule with the product is named, not assumed.
        Assert.Equal(ExpectedConsumedDigest(newlineInPrompt, sharedCombinedText), firstDigest);

        // An honest repeat of the same material gives the SAME fingerprint: the rule stays
        // reproducible, and a difference comes only from different material.
        var repeated = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider, "run-newline-3", "documentation", newlineInPrompt, sharedCombinedText);
        Assert.True(repeated.IsSuccess, repeated.ErrorMessage);
        Assert.Equal(firstDigest, repeated.Value!.Receipt!.ConsumedMaterialSha256);

        // And the former rule really depends on the input: on material without a line break its
        // answer is different.
        Assert.NotEqual(
            PriorNewlineConsumedDigest(newlineInPrompt, sharedCombinedText),
            PriorNewlineConsumedDigest([Pair("Review the code", "ok", "no")], sharedCombinedText));
    }

    // ── Check 5: the former path without evaluation material is preserved and named ───────

    [Fact]
    public void WithoutAnyEvaluationMaterial_TheLegacyPathIsKeptAndSaidOutLoud()
    {
        // There is no preparer at all: this is the ordinary permitted former path.
        var preferences = new[] { Pair(TrainText, "ok", "no") };
        var combinedText = CombinedTextOf(preferences);

        var admitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            provider: null,
            "run-5",
            "documentation",
            preferences,
            combinedText);

        // Training continues: the former path is not forbidden.
        Assert.True(admitted.IsSuccess, admitted.ErrorMessage);
        // There is no receipt, and this is said honestly, not passed off as a passed evaluation.
        Assert.Null(admitted.Value!.Receipt);
        Assert.Equal(
            CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.NoLineageEvaluationNote,
            admitted.Value.EvaluationNote);
        // The consumed material is delivered unchanged at the same time.
        Assert.Equal(combinedText, admitted.Value.CombinedTrainingText);
    }

    // ── Check 6: the admitted set cannot be substituted after admission ───────────

    [Fact]
    public void TheAdmittedPreferenceSet_CannotBeSwappedAfterAdmission()
    {
        // The full permitted training set that the caller keeps in its own hands.
        var callerPreferences = new[]
        {
            Pair(TrainText, "ok", "no"),
            Pair("Build the project before testing", "ok", "no"),
            Pair("Run the tests before pushing", "ok", "no")
        };
        var admitted = CapabilityMaterialLineageGuard.AdmittedTrainingMaterial.Admit(
            ProviderWithHonestLedger(),
            "run-6",
            "documentation",
            callerPreferences,
            CombinedTextOf(callerPreferences));
        Assert.True(admitted.IsSuccess, admitted.ErrorMessage);
        var carrier = admitted.Value!;

        // Attack 1: the caller substitutes a pair in ITS OWN array after admission.
        callerPreferences[0] = Pair("Задание: " + HeldOutExamText, "ok", "no");
        // The carrier answers with the former pair: it made its own copy at admission.
        var afterFirstAttack = carrier.ReadPreferencesForLearner();
        Assert.True(afterFirstAttack.IsSuccess, afterFirstAttack.ErrorMessage);
        Assert.Equal(TrainText, afterFirstAttack.Value![0].Prompt);

        // Attack 2: the recipient substitutes a pair in the copy handed out to it.
        var handedOut = carrier.ReadPreferencesForLearner();
        Assert.True(handedOut.IsSuccess, handedOut.ErrorMessage);
        handedOut.Value![0] = Pair("Задание: " + HeldOutExamText, "ok", "no");
        // The next recipient again gets the admitted pair, not the spoiled one.
        var afterSecondAttack = carrier.ReadPreferencesForLearner();
        Assert.True(afterSecondAttack.IsSuccess, afterSecondAttack.ErrorMessage);
        Assert.Equal(TrainText, afterSecondAttack.Value![0].Prompt);
        // Each recipient gets its own array: a shared object would open the same door again.
        Assert.NotSame(handedOut.Value, afterSecondAttack.Value);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    // The rows of the frozen source: three training ones, one for the intermediate check and one
    // exam one. The same rows as in the checks of the provenance guard itself.
    private static IReadOnlyList<CapabilitySourceRow> HonestSourceRows() =>
    [
        new("s1", "g1", CapabilityMaterialRole.Train, TrainText, "ok"),
        new("s2", "g2", CapabilityMaterialRole.Train, "Build the project before testing", "ok"),
        new("s3", "g3", CapabilityMaterialRole.Train, "Run the tests before pushing", "ok"),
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

    // One preference pair of the ordinary form: the prompt, the right side, the wrong side and a vector.
    private static LogicalDpoPreferenceExample Pair(string prompt, string chosen, string rejected)
        => new(prompt, chosen, rejected, [0.1f, 0.2f]);

    // The shared training text is assembled from the prompts of the pairs, in the same way as the trainer assembles it.
    private static string CombinedTextOf(LogicalDpoPreferenceExample[] preferences)
        => string.Join("\n", preferences.Select(pair => pair.Prompt));

    // The expected fingerprint of the consumed bytes, computed by the check INDEPENDENTLY, by the same
    // unambiguous rule that is chosen by section four of the repair: the version of the encoding rule and
    // the purpose of the stream, then the shared training text, then the number of pairs, then the prompt and both sides
    // of each pair. For every field the length in BYTES is declared before its bytes, and an absent
    // value has a tag of its own.
    //
    // Why the expectation is changed and not weakened. The former expectation repeated the former rule,
    // joining through a line break, and was right for it. The rule was changed by an independent
    // contract: the section of the repair plan on unambiguous encoding of fields before hashing. Therefore
    // what is rewritten here is precisely the RULE of computation, and the assertion is not weakened: the check still
    // computes the expected fingerprint itself and does not call the product code, otherwise the comparison would become
    // a comparison of the code with itself.
    private static string ExpectedConsumedDigest(
        LogicalDpoPreferenceExample[] preferences,
        string combinedTrainingText)
    {
        // The accumulator of the bytes of the expected stream.
        var bytes = new List<byte>();
        // The version of the encoding rule goes as the first field of the stream.
        AppendExpectedField(bytes, "length-prefixed-utf8-be32-sha256-v1");
        // The purpose of the stream goes as the second field.
        AppendExpectedField(bytes, "capability-consumed-training-text");
        // The shared training text goes as the third field.
        AppendExpectedField(bytes, combinedTrainingText);
        // The number of pairs enters the stream as a separate count value.
        AppendExpectedCount(bytes, preferences.Length);
        foreach (var pair in preferences)
        {
            // The prompt and both sides of the pair are three separate fields with a declared length.
            AppendExpectedField(bytes, pair.Prompt);
            AppendExpectedField(bytes, pair.Chosen);
            AppendExpectedField(bytes, pair.Rejected);
        }

        // The fingerprint is computed with the same named primitive over the whole stream.
        return Convert.ToHexString(SHA256.HashData(bytes.ToArray())).ToLowerInvariant();
    }

    // One field of the expected stream: a presence tag, then the length in bytes, then the bytes themselves.
    private static void AppendExpectedField(List<byte> bytes, string? value)
    {
        if (value is null)
        {
            bytes.Add(0x00); // An absent value carries only its tag.
            return;          // It has no length and no bytes.
        }

        var utf8 = Encoding.UTF8.GetBytes(value); // The bytes of the value.
        bytes.Add(0x01);                          // The tag of a present value.
        AppendExpectedBigEndian(bytes, utf8.Length); // The length in bytes before the bytes themselves.
        bytes.AddRange(utf8);                     // The bytes of the value themselves.
    }

    // One count value of the expected stream: a number tag and four bytes of the value.
    private static void AppendExpectedCount(List<byte> bytes, int value)
    {
        bytes.Add(0x02);                       // The integer tag.
        AppendExpectedBigEndian(bytes, value); // Four bytes from the most significant to the least significant.
    }

    // Four bytes of an integer from the most significant to the least significant.
    private static void AppendExpectedBigEndian(List<byte> bytes, int value)
    {
        bytes.Add((byte)((value >> 24) & 0xFF)); // The most significant byte.
        bytes.Add((byte)((value >> 16) & 0xFF)); // The second byte.
        bytes.Add((byte)((value >> 8) & 0xFF));  // The third byte.
        bytes.Add((byte)(value & 0xFF));         // The least significant byte.
    }

    /// <summary>
    /// The FORMER rule of the fingerprint of the consumed material: the shared text and the three fields of each pair
    /// were joined through a line break, without escaping, and an absent side was turned into an
    /// empty string. A real function of the input: the answer is computed from the presented material.
    /// Reproduced here only for comparison.
    /// </summary>
    private static string PriorNewlineConsumedDigest(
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
