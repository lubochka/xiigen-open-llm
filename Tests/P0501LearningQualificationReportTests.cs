// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Tests of the separated training qualification of experiment P05-PRIMARY-01.
//
// The defect being closed: the former receipt derived the fitness of the training comparison
// ONLY from the fact that the weights of both arms had moved, and therefore declared the comparison
// fit with zero right answers before and zero right answers after.
//
// All the numbers are taken from the already saved reading of the attempt: not a single call
// to the model, not a single update of the weights. The tests call the ACTIVE
// builder, which is compiled both into the host of the experiment and here;
// no expected receipt composed by hand is compared with anything here.

namespace LlmFromScratch.Tests;

using System.Text.Json;
using P0501Experiment;

public sealed class P0501LearningQualificationReportTests
{
    /// <summary>The name of the retention row whose former right answer is the "plus" character.</summary>
    private const string DonorPlusRow = "R-T1";

    /// <summary>The name of the retention row whose former right answer is the "minus" character.</summary>
    private const string DonorMinusRow = "R-T2";

    /// <summary>
    /// The first required test: there were updates, the content fingerprints differ,
    /// but all the answers are zero, so the training comparison is NOT fit. This is a direct
    /// counterexample to the former rule "the weights have moved, so the comparison is fit".
    /// </summary>
    [Fact]
    public void UpdatesAndDifferentDigestsWithAllZeroAnswersDoNotQualifyTheComparison()
    {
        var recorded = LoadRecordedAttempt();

        var receipt = P0501LearningQualificationReport.Build(
            "P05-PRIMARY-01", recorded.ExecutionStatus, recorded.Arms);

        // There really were updates: this is a separate field and not the fitness.
        Assert.True(receipt.RealTrainingPerformed);
        Assert.Equal(8, receipt.CompletedUpdates);

        // The content fingerprints of the weights after the training differ from the start and from each other.
        foreach (var arm in receipt.Arms) Assert.True(arm.StateChangeEvidence.WeightsDigestChanged);
        Assert.NotEqual(
            receipt.Arms[0].StateChangeEvidence.WeightsSha256After,
            receipt.Arms[1].StateChangeEvidence.WeightsSha256After);

        // The weights of both arms really moved: the former rule would have declared the comparison fit.
        foreach (var arm in receipt.Arms) Assert.True(arm.StateChangeEvidence.NamedWeightShiftMaxAbsolute > 0d);

        // At the same time not one group of consumers gave even one right answer.
        foreach (var arm in receipt.Arms)
            foreach (var group in arm.Groups)
            {
                Assert.Equal(0, group.CorrectBefore);
                Assert.Equal(0, group.CorrectAfter);
            }

        // The fitness is derived only from the qualification of the groups, so the comparison is unfit.
        Assert.NotEqual(P0501LearningQualificationReport.ValidForNamedUnit, receipt.LearningValidity);
        Assert.Equal("INVALID_UNQUALIFIED_BEFORE / INVALID_ZERO_TO_ZERO", receipt.LearningValidity);

        // The groups are qualified separately: the retention has its own reason, the others have their own.
        foreach (var arm in receipt.Arms)
        {
            var retention = arm.Groups.Single(group => group.Group == P0501LearningQualificationReport.RetentionKind);
            Assert.Equal(P0501LearningQualificationReport.InvalidUnqualifiedBefore, retention.Qualification);
            foreach (var other in arm.Groups.Where(group => group.Group != P0501LearningQualificationReport.RetentionKind))
                Assert.Equal(P0501LearningQualificationReport.InvalidZeroToZero, other.Qualification);
        }
    }

    /// <summary>
    /// The second required test: the donor "plus" character with the raw answer "+x…" is
    /// an error for the full eight-character reader, but the separate FORMER
    /// single-character reader sees "+" in all three states.
    /// </summary>
    [Fact]
    public void DonorPlusIsSeenByRestoredSingleCharacterReaderThoughFullReaderFails()
    {
        var recorded = LoadRecordedAttempt();

        foreach (var state in recorded.DonorStates)
        {
            var plusRow = state.Rows.Single(row => row.RowId == DonorPlusRow);

            // The full eight-character reader recognised the answer as wrong.
            Assert.False(plusRow.FullReaderCorrect);
            // The raw answer really begins with the "plus" character, and garbage follows.
            Assert.StartsWith("+", plusRow.ProducedRaw, StringComparison.Ordinal);
            Assert.True(plusRow.ProducedRaw.Length > 1);

            var restored = P0501LearningQualificationReport.RestoreSingleCharacterReading(
                plusRow.RowId, state.State, plusRow.Gold, plusRow.ProducedRaw);

            // The former single-character reader is restored unambiguously and sees "+".
            Assert.True(restored.Resolved);
            Assert.Equal("+", restored.FirstCharacter);
            Assert.Equal("U+002B", restored.FirstCharacterCodePoint);
            Assert.Equal("+", restored.GoldSingleCharacter);
            // By the former contract of the donor this answer is right, although the full reader said "wrong".
            Assert.True(restored.SingleCharacterReaderCorrect);
            Assert.NotEqual(plusRow.FullReaderCorrect, restored.SingleCharacterReaderCorrect);
        }
    }

    /// <summary>
    /// The same second test from the other side: the second retention row also
    /// begins with the "plus" character, while its former right answer is "minus". The former
    /// single-character reader must call it wrong, that is, the restoration
    /// does not report a retention where there was none.
    /// </summary>
    [Fact]
    public void DonorMinusRowStaysWrongUnderTheRestoredSingleCharacterReader()
    {
        var recorded = LoadRecordedAttempt();

        foreach (var state in recorded.DonorStates)
        {
            var minusRow = state.Rows.Single(row => row.RowId == DonorMinusRow);

            var restored = P0501LearningQualificationReport.RestoreSingleCharacterReading(
                minusRow.RowId, state.State, minusRow.Gold, minusRow.ProducedRaw);

            // The character is restored unambiguously, but it is not the one that the former reference requires.
            Assert.True(restored.Resolved);
            Assert.Equal("+", restored.FirstCharacter);
            Assert.Equal("-", restored.GoldSingleCharacter);
            Assert.False(restored.SingleCharacterReaderCorrect);
        }
    }

    /// <summary>
    /// The third required test: the replacement character of the encoding does not reveal the original
    /// number of the character, so the restoration must write UNKNOWN and not
    /// guess the number of the byte. A real saved row is taken whose raw
    /// answer begins precisely with the replacement character.
    /// </summary>
    [Fact]
    public void ReplacementCharacterDoesNotRevealTheOriginalTokenAndIsRecordedAsUnknown()
    {
        var recorded = LoadRecordedAttempt();

        // A real saved row whose first character is the replacement character of the encoding.
        var row = recorded.DonorStates[0].AllRows.First(candidate =>
            candidate.ProducedRaw.Length > 0 && candidate.ProducedRaw[0] == '�');

        var restored = P0501LearningQualificationReport.RestoreSingleCharacterReading(
            row.RowId, "S0-СТАРТ", row.Gold, row.ProducedRaw);

        // The first character is not restored unambiguously: the number of the character is not guessed.
        Assert.False(restored.Resolved);
        Assert.Null(restored.FirstCharacter);
        Assert.Equal("UNKNOWN", restored.FirstCharacterCodePoint);
        // There is no verdict of the former reader: an undisclosed character becomes neither right nor wrong.
        Assert.Null(restored.SingleCharacterReaderCorrect);
        Assert.Equal(P0501LearningQualificationReport.ReplacementNote, restored.Note);
    }

    /// <summary>
    /// The fourth required test: a terminal receipt does not close the training
    /// goal. The execution reached the end, the training was real, and the goal still
    /// stays open until the declared consumer has given qualified
    /// readings.
    /// </summary>
    [Fact]
    public void TerminalReceiptWithRealTrainingDoesNotCloseTheLearningGoal()
    {
        var recorded = LoadRecordedAttempt();

        var receipt = P0501LearningQualificationReport.Build(
            "P05-PRIMARY-01", recorded.ExecutionStatus, recorded.Arms);

        // The execution is terminally successful and the training is real.
        Assert.Equal("TERMINAL_OK", receipt.ExecutionStatus);
        Assert.True(receipt.RealTrainingPerformed);
        // And the training goal still stays open.
        Assert.Equal(P0501LearningQualificationReport.LearningGoalOpen, receipt.LearningGoal);
    }

    /// <summary>
    /// A direct negative control of the forbidden renaming: however large
    /// a shift of the weights is, it does not turn zero-to-zero into a success.
    /// </summary>
    [Fact]
    public void HugeWeightShiftStillCannotRenameZeroToZeroAsSuccess()
    {
        var recorded = LoadRecordedAttempt();

        // The same saved zero panels but with a knowingly huge shift of the weights.
        var exaggerated = recorded.Arms.ToDictionary(
            pair => pair.Key,
            pair => pair.Value with { NamedWeightShiftMaxAbsolute = 1_000d },
            StringComparer.Ordinal);

        var receipt = P0501LearningQualificationReport.Build("P05-PRIMARY-01", "TERMINAL_OK", exaggerated);

        // The fitness has not changed: it does not depend on the shift of the weights at all.
        Assert.Equal("INVALID_UNQUALIFIED_BEFORE / INVALID_ZERO_TO_ZERO", receipt.LearningValidity);
        Assert.Equal(P0501LearningQualificationReport.LearningGoalOpen, receipt.LearningGoal);
    }

    /// <summary>
    /// A positive control: the rule does not always answer "unfit". If on the same
    /// saved panels at least one answer after the training becomes right,
    /// the comparison is qualified as an acquisition of a skill from a zero start.
    /// </summary>
    [Fact]
    public void OneCorrectAnswerAfterZeroStartQualifiesTheComparison()
    {
        var recorded = LoadRecordedAttempt();

        // On the same records one training answer is declared right after the training.
        var improved = recorded.Arms.ToDictionary(
            pair => pair.Key,
            pair => pair.Value with
            {
                After = pair.Value.After
                    .Select(row => row.RowId == "T1" ? row with { FullReaderCorrect = true } : row)
                    .ToArray()
            },
            StringComparer.Ordinal);

        var receipt = P0501LearningQualificationReport.Build("P05-PRIMARY-01", "TERMINAL_OK", improved);

        // The comparison became fit, and the training group received the verdict of an acquisition of a skill.
        Assert.Equal(P0501LearningQualificationReport.ValidForNamedUnit, receipt.LearningValidity);
        foreach (var arm in receipt.Arms)
            Assert.Equal(
                P0501LearningQualificationReport.QualifiedAcquiredFromZero,
                arm.Groups.Single(group => group.RowIds.Contains("T1")).Qualification);
    }

    /// <summary>One state of the panel: the name of the state, the retention rows and all the rows.</summary>
    private sealed record DonorState(string State, IReadOnlyList<P0501PanelReading> Rows, IReadOnlyList<P0501PanelReading> AllRows);

    /// <summary>The already saved attempt of the experiment as a whole, in the form that the builder accepts.</summary>
    private sealed record RecordedAttempt(
        string ExecutionStatus,
        IReadOnlyDictionary<string, P0501ArmReadings> Arms,
        IReadOnlyList<DonorState> DonorStates);

    /// <summary>
    /// It reads the already saved reading of the attempt. This is a reading of a completed training
    /// experiment: there is not a single call to the model and not a single update of the weights here.
    /// </summary>
    private static RecordedAttempt LoadRecordedAttempt()
    {
        var resultRoot = Path.Combine(
            FindRepositoryRoot(),
            "experiments-v2", "RP01-MICRO", "P0501", "results", "attempt-0001");
        Assert.True(Directory.Exists(resultRoot), "сохранённое показание опыта не найдено: " + resultRoot);

        using var before = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "before.json")));
        using var after = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "after.json")));
        using var arms = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "arms.json")));
        using var status = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(resultRoot, "status.json")));

        var startDigest = before.RootElement.GetProperty("weights_sha256").GetString()!;

        var readings = new Dictionary<string, P0501ArmReadings>(StringComparer.Ordinal)
        {
            ["A"] = ReadArm(before.RootElement, after.RootElement, arms.RootElement, "arm_a", startDigest),
            ["B"] = ReadArm(before.RootElement, after.RootElement, arms.RootElement, "arm_b", startDigest)
        };

        // Three states of the saved panels: the start and the end of the training of each arm.
        var states = new List<DonorState>
        {
            BuildState("S0-СТАРТ", ReadPanel(before.RootElement.GetProperty("arm_a"))),
            BuildState("A4", ReadPanel(after.RootElement.GetProperty("arm_a").GetProperty("rows"))),
            BuildState("B4", ReadPanel(after.RootElement.GetProperty("arm_b").GetProperty("rows")))
        };

        return new RecordedAttempt(
            status.RootElement.GetProperty("execution_status").GetString()!,
            readings,
            states);
    }

    /// <summary>One state: the retention rows are selected by the same kind that the experiment writes.</summary>
    private static DonorState BuildState(string state, IReadOnlyList<P0501PanelReading> rows)
        => new(
            state,
            rows.Where(row => row.Kind == P0501LearningQualificationReport.RetentionKind).ToArray(),
            rows);

    /// <summary>Assemble the readings of one arm from the saved files of the attempt.</summary>
    private static P0501ArmReadings ReadArm(
        JsonElement before, JsonElement after, JsonElement arms, string armProperty, string startDigest)
    {
        var arm = arms.GetProperty(armProperty);
        return new P0501ArmReadings
        {
            Before = ReadPanel(before.GetProperty(armProperty)),
            After = ReadPanel(after.GetProperty(armProperty).GetProperty("rows")),
            CompletedUpdates = arm.GetProperty("step_records").GetArrayLength(),
            WeightsSha256Before = startDigest,
            WeightsSha256After = arm.GetProperty("weights_sha256_after").GetString()!,
            NamedWeightShiftMaxAbsolute = arm.GetProperty("max_absolute_weight_delta").GetDouble()
        };
    }

    /// <summary>Read one capture of the panel from the saved array of rows.</summary>
    private static IReadOnlyList<P0501PanelReading> ReadPanel(JsonElement rows)
        => rows.EnumerateArray().Select(row => new P0501PanelReading
        {
            RowId = row.GetProperty("Id").GetString()!,
            Kind = row.GetProperty("Kind").GetString()!,
            Gold = row.GetProperty("Gold").EnumerateArray().Select(value => value.GetString()!).ToArray(),
            ProducedRaw = row.GetProperty("ProducedRaw").GetString() ?? string.Empty,
            FullReaderCorrect = row.GetProperty("Correct").GetBoolean()
        }).ToArray();

    /// <summary>The root of the repository is found by the solution file upwards from the build directory.</summary>
    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LlmFromScratch.sln")))
                return directory.FullName;

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Корень хранилища не найден.");
    }
}
