// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The separation of four different claims that the former receipt of experiment
// P05-PRIMARY-01 merged into one flag.
//
// 1. The execution reached the end (the terminal state of the run).
// 2. The training was really performed: there were real weight updates.
// 3. EACH consumer group (the training rows, the exam, the retention of the donor's
//    former skill) is qualified SEPARATELY by the answers that are actually right.
// 4. The fitness of the training comparison itself by the declared consumer.
//
// The former computation derived the fitness ONLY from the fact that the weights of both arms
// shifted: `Delta.MaxAbsolute > 0` in both arms meant
// VALID_FOR_NAMED_UNIT. The weight shift, the difference of the content fingerprints
// (SHA-256, Secure Hash Algorithm 256, a content fingerprint) and the optimizer step
// counter prove that the STATE changed. They do NOT prove
// a learned behaviour. The owner's rule: zero right answers before and zero
// right answers after do not qualify the training comparison.
//
// The restoration of THE FORMER SINGLE-CHARACTER reader lives here separately. The donor
// checked its skill by one character, while the new reader generates eight characters
// without an end-of-answer sign and compares the answer as a whole. The restoration reads
// the raw answer already saved and looks only at its first character. This is NOT a new
// score of the eight-character answer and NOT a proof that the model has learned
// the words "positive" and "negative".
//
// This file is a pure summary of data already written: not one call to the
// model, not one update of the weights. It is compiled both into the host of the experiment and into
// the project of checks, so the check calls the active builder and not
// its own copy of the rule.
//
// The file belongs to the host of the experiment and goes under the relaxation for experiments: there is no
// product OperationResult here, a refusal is expressed by an exception, as in the whole host.

using System.Text.Json.Serialization; // Needed for the exact field names in the machine receipt.

namespace P0501Experiment;

/// <summary>One captured reading of a panel row as the declared consumer read it.</summary>
internal sealed record P0501PanelReading
{
    /// <summary>The identifying name of the panel row, for example T1, E2 or R-T1.</summary>
    public required string RowId { get; init; }

    /// <summary>The kind of the row: training, exam or retention of the former skill.</summary>
    public required string Kind { get; init; }

    /// <summary>All the permissible right answers of this row by the independent reference.</summary>
    public required IReadOnlyList<string> Gold { get; init; }

    /// <summary>The raw answer appended by the model without any trimming.</summary>
    public required string ProducedRaw { get; init; }

    /// <summary>The verdict of the declared eight-character reader: whether the answer matched as a whole.</summary>
    public required bool FullReaderCorrect { get; init; }
}

/// <summary>The qualification of one consumer group by the answers that are actually right.</summary>
internal sealed record P0501GroupQualification
{
    /// <summary>The human name of the group: the training rows, the exam or the retention of the former skill.</summary>
    [JsonPropertyName("group")] public required string Group { get; init; }

    /// <summary>The names of the rows that got into this group.</summary>
    [JsonPropertyName("row_ids")] public required IReadOnlyList<string> RowIds { get; init; }

    /// <summary>How many rows of the group the consumer answered correctly BEFORE the training.</summary>
    [JsonPropertyName("correct_before")] public required int CorrectBefore { get; init; }

    /// <summary>How many rows of the group the consumer answered correctly AFTER the training.</summary>
    [JsonPropertyName("correct_after")] public required int CorrectAfter { get; init; }

    /// <summary>The rows in the group in all: the denominator of both shares.</summary>
    [JsonPropertyName("total")] public required int Total { get; init; }

    /// <summary>The qualification verdict of exactly this group, without a transfer to other groups.</summary>
    [JsonPropertyName("qualification")] public required string Qualification { get; init; }

    /// <summary>The human-readable reason for the verdict of this group.</summary>
    [JsonPropertyName("reason")] public required string Reason { get; init; }
}

/// <summary>The evidence that the state has changed: this is not a qualification of behaviour.</summary>
internal sealed record P0501StateChangeEvidence
{
    /// <summary>How many weight updates this arm actually performed.</summary>
    [JsonPropertyName("completed_updates")] public required int CompletedUpdates { get; init; }

    /// <summary>The content fingerprint of the weights before the training.</summary>
    [JsonPropertyName("weights_sha256_before")] public required string WeightsSha256Before { get; init; }

    /// <summary>The content fingerprint of the weights after the training.</summary>
    [JsonPropertyName("weights_sha256_after")] public required string WeightsSha256After { get; init; }

    /// <summary>The largest shift of this arm's named weights in absolute value.</summary>
    [JsonPropertyName("named_weight_shift_max_absolute")] public required double NamedWeightShiftMaxAbsolute { get; init; }

    /// <summary>Whether the content fingerprint of the weights after the training differs from the fingerprint before it.</summary>
    [JsonPropertyName("weights_digest_changed")] public required bool WeightsDigestChanged { get; init; }

    /// <summary>What these numbers really prove.</summary>
    [JsonPropertyName("what_this_proves")] public required string WhatThisProves { get; init; }

    /// <summary>What these numbers do not prove: a direct protection against the former substitution.</summary>
    [JsonPropertyName("what_this_does_not_prove")] public required string WhatThisDoesNotProve { get; init; }
}

/// <summary>The restored reading of the donor's FORMER single-character reader.</summary>
internal sealed record P0501SingleCharacterReading
{
    /// <summary>The name of the row whose saved raw answer is read anew.</summary>
    [JsonPropertyName("row_id")] public required string RowId { get; init; }

    /// <summary>The name of the state: the start, after four updates of arm A or of arm B.</summary>
    [JsonPropertyName("state")] public required string State { get; init; }

    /// <summary>The single-character right answer of the donor's former contract, if there is one.</summary>
    [JsonPropertyName("gold_single_character")] public required string? GoldSingleCharacter { get; init; }

    /// <summary>Whether the first character was restored unambiguously from the saved data.</summary>
    [JsonPropertyName("resolved")] public required bool Resolved { get; init; }

    /// <summary>The restored first character itself, or empty when it cannot be restored.</summary>
    [JsonPropertyName("first_character")] public required string? FirstCharacter { get; init; }

    /// <summary>The number of the character in the character table, or the word UNKNOWN when it is not revealed.</summary>
    [JsonPropertyName("first_character_code_point")] public required string FirstCharacterCodePoint { get; init; }

    /// <summary>The verdict of the former single-character reader, or empty when there is no verdict.</summary>
    [JsonPropertyName("single_character_reader_correct")] public required bool? SingleCharacterReaderCorrect { get; init; }

    /// <summary>The human-readable reason why the verdict is exactly this.</summary>
    [JsonPropertyName("note")] public required string Note { get; init; }
}

/// <summary>The separated qualification of one arm of the experiment.</summary>
internal sealed record P0501ArmQualification
{
    /// <summary>The name of the arm: A or B.</summary>
    [JsonPropertyName("arm")] public required string Arm { get; init; }

    /// <summary>The qualification of each consumer group separately.</summary>
    [JsonPropertyName("groups")] public required IReadOnlyList<P0501GroupQualification> Groups { get; init; }

    /// <summary>The evidence of the change of this arm's state.</summary>
    [JsonPropertyName("state_change_evidence")] public required P0501StateChangeEvidence StateChangeEvidence { get; init; }

    /// <summary>The fitness of this arm's training comparison by the declared consumer.</summary>
    [JsonPropertyName("learning_validity")] public required string LearningValidity { get; init; }
}

/// <summary>The corrected receipt: the execution, the real training, the qualification of the groups and the fitness are four different fields.</summary>
internal sealed record P0501LearningQualificationReceipt
{
    [JsonPropertyName("hypothesis_status")] public string HypothesisStatus { get; init; } = "OPEN";
    [JsonPropertyName("transfer_status")] public string TransferStatus { get; init; } = "NOT_AUTHORIZED";
    [JsonPropertyName("required_training_completed")] public bool RequiredTrainingCompleted { get; init; }
    [JsonPropertyName("execution_complete")] public bool ExecutionComplete { get; init; }
    [JsonPropertyName("panel_integrity")] public bool PanelIntegrity { get; init; }
    [JsonPropertyName("learning_qualification")] public string LearningQualification { get; init; } = "NOT_EVALUATED";
    /// <summary>The name of the experiment.</summary>
    [JsonPropertyName("experiment")] public required string Experiment { get; init; }

    /// <summary>The outcome of the run's execution: whether it reached the end.</summary>
    [JsonPropertyName("execution_status")] public required string ExecutionStatus { get; init; }

    /// <summary>Whether real training was performed: this is a separate field, not the fitness.</summary>
    [JsonPropertyName("real_training_performed")] public required bool RealTrainingPerformed { get; init; }

    /// <summary>How many weight updates were performed in all over both arms.</summary>
    [JsonPropertyName("completed_updates")] public required int CompletedUpdates { get; init; }

    /// <summary>The separated qualification of each arm.</summary>
    [JsonPropertyName("arms")] public required IReadOnlyList<P0501ArmQualification> Arms { get; init; }

    /// <summary>The fitness of the training comparison by the declared consumer for the experiment as a whole.</summary>
    [JsonPropertyName("learning_validity")] public required string LearningValidity { get; init; }

    /// <summary>The state of the training goal: a terminal receipt by itself does not close it.</summary>
    [JsonPropertyName("learning_goal")] public required string LearningGoal { get; init; }

    /// <summary>The human explanation why the training goal is in this state.</summary>
    [JsonPropertyName("learning_goal_reason")] public required string LearningGoalReason { get; init; }

    /// <summary>
    /// The summary of the former panel BY GROUP: one record for each group of each
    /// arm, with the number of right answers before and after. This is NOT a per-row panel.
    /// The per-row readings stayed untouched in the former files of the attempt:
    /// the capture before the training in before.json, the capture after the training in after.json,
    /// and the former total "0 out of 8" in the former report.md. The correction of the report rewrites
    /// not one of these files.
    /// </summary>
    [JsonPropertyName("preserved_full_panel")] public required IReadOnlyList<P0501GroupQualification> PreservedFullPanel { get; init; }

    /// <summary>The direct boundaries of the claim that this receipt must not overstep.</summary>
    [JsonPropertyName("boundaries")] public required IReadOnlyList<string> Boundaries { get; init; }
}

/// <summary>The active builder of the separated qualification: pure arithmetic of data already written.</summary>
internal static class P0501LearningQualificationReport
{
    /// <summary>The verdict: zero right before and zero right after, the training comparison is unfit.</summary>
    internal const string InvalidZeroToZero = "INVALID_ZERO_TO_ZERO";

    /// <summary>The verdict: the original state itself is not qualified, there is nothing to compare with.</summary>
    internal const string InvalidUnqualifiedBefore = "INVALID_UNQUALIFIED_BEFORE";

    /// <summary>The verdict: the skill is acquired from a zero start, the comparison is fit.</summary>
    internal const string QualifiedAcquiredFromZero = "QUALIFIED_ACQUIRED_FROM_ZERO";

    /// <summary>The verdict: a nonzero original ability was kept or changed, the comparison is fit.</summary>
    internal const string QualifiedNonZeroBaseline = "QUALIFIED_NONZERO_BASELINE";

    /// <summary>A fit training comparison by the declared consumer.</summary>
    internal const string ValidForNamedUnit = "VALID_FOR_NAMED_UNIT";

    /// <summary>The training goal stays open.</summary>
    internal const string LearningGoalOpen = "OPEN";

    /// <summary>The training goal is closed by the declared consumer.</summary>
    internal const string LearningGoalClosed = "CLOSED_FOR_NAMED_CONSUMER";

    /// <summary>The name of the kind of the rows for the retention of the donor's former skill, as the experiment itself writes it.</summary>
    internal const string RetentionKind = "удержание";

    /// <summary>The replacement character of the encoding: it does not reveal the original number of the answer's byte.</summary>
    private const char ReplacementCharacter = '�';

    /// <summary>What the weight shift, the fingerprints and the step counter really prove.</summary>
    internal const string StateChangeProves =
        "состояние модели изменилось: веса сдвинулись, отпечаток содержимого стал другим, счётчик шага оптимизатора вырос";

    /// <summary>What they do not prove: a direct protection against the former substitution of notions.</summary>
    internal const string StateChangeDoesNotProve =
        "они НЕ доказывают освоенного поведения и не являются достаточным условием годности учебного сравнения: ноль верных ответов до и ноль верных ответов после не квалифицирует обучение, как бы сильно ни сдвинулись веса";

    /// <summary>The direct boundary of the restored single-character reader.</summary>
    internal const string SingleCharacterReaderBoundary =
        "это восстановление ПРЕЖНЕГО однознакового читателя донора по уже сохранённому сырому ответу: не новая оценка восьмизначного ответа и не доказательство освоения слов positive и negative";

    /// <summary>The reason why the replacement character of the encoding leaves the first character unrevealed.</summary>
    internal const string ReplacementNote =
        "на первой позиции стоит знак замены кодировки: исходный номер байта по сохранённым данным однозначно не восстанавливается, поэтому записано UNKNOWN и номер не угадывается";

    /// <summary>Assemble the corrected receipt from the readings of both arms already written.</summary>
    internal static P0501LearningQualificationReceipt Build(
        string experiment,
        string executionStatus,
        IReadOnlyDictionary<string, P0501ArmReadings> armReadings,
        int requiredUpdatesPerArm = 1)
    {
        if (requiredUpdatesPerArm < 1) throw new ArgumentOutOfRangeException(nameof(requiredUpdatesPerArm));
        // Without a single arm there is nothing to summarise: this is an error of the calling side and not a zero result.
        if (armReadings.Count == 0) throw new InvalidOperationException("P0501_QUALIFICATION_NO_ARMS");

        // The summary for each arm is assembled in the order in which the arms are passed.
        var arms = new List<P0501ArmQualification>(armReadings.Count);
        // All the updates of both arms add up to one overall number of performed updates.
        var totalUpdates = 0;
        foreach (var pair in armReadings)
        {
            if (pair.Value.CompletedUpdates < 0 || !double.IsFinite(pair.Value.NamedWeightShiftMaxAbsolute))
                throw new InvalidOperationException("P0501_QUALIFICATION_INVALID_EVIDENCE:" + pair.Key);
            RequireSamePanel(pair.Key, pair.Value.Before, pair.Value.After);
            // The captures before and after must describe one and the same panel, otherwise the comparison is meaningless.
            if (pair.Value.Before.Count != pair.Value.After.Count)
                throw new InvalidOperationException("P0501_QUALIFICATION_PANEL_SIZE_DIFFERS:" + pair.Key);

            // The groups are assembled by the kind of the row: training, exam, retention.
            var groups = BuildGroups(pair.Key, pair.Value.Before, pair.Value.After);
            // The fitness of this arm is derived ONLY from the qualification of the groups, not from the weight shift.
            var armValidity = CombineValidity(groups);
            // The evidence of the state change is kept next to it but does not affect the fitness.
            var evidence = new P0501StateChangeEvidence
            {
                CompletedUpdates = pair.Value.CompletedUpdates, // The actual updates of this arm.
                WeightsSha256Before = pair.Value.WeightsSha256Before, // The content fingerprint of the weights before.
                WeightsSha256After = pair.Value.WeightsSha256After, // The content fingerprint of the weights after.
                NamedWeightShiftMaxAbsolute = pair.Value.NamedWeightShiftMaxAbsolute, // The largest weight shift.
                WeightsDigestChanged = !string.Equals( // Whether the content fingerprints diverged.
                    pair.Value.WeightsSha256Before, pair.Value.WeightsSha256After, StringComparison.Ordinal),
                WhatThisProves = StateChangeProves, // What these numbers prove.
                WhatThisDoesNotProve = StateChangeDoesNotProve // What they do not prove.
            };
            // The overall number of updates grows by the updates of this arm.
            totalUpdates = checked(totalUpdates + pair.Value.CompletedUpdates);
            arms.Add(new P0501ArmQualification
            {
                Arm = pair.Key, // The name of the arm.
                Groups = groups, // The qualification of each group separately.
                StateChangeEvidence = evidence, // The evidence of the state change.
                LearningValidity = armValidity // The fitness of this arm's comparison.
            });
        }

        // The real training is a separate field: it is true when there really were updates.
        var realTraining = totalUpdates > 0;
        // The fitness of the experiment as a whole: it is unfit if at least one arm is unfit.
        var validity = arms.All(arm => arm.LearningValidity == ValidForNamedUnit)
            ? ValidForNamedUnit // All the arms gave a fit comparison.
            : JoinInvalidLabels(arms.SelectMany(arm => SplitValidity(arm.LearningValidity))); // Otherwise the reasons for the unfitness are listed.

        // Execution, actual training and answer qualification remain separate evidence.
        var answerQualification = validity;
        var executionComplete = executionStatus is "TERMINAL_OK" or "COMPLETED";
        var requiredTrainingComplete = armReadings.Values.All(arm => arm.CompletedUpdates >= requiredUpdatesPerArm);
        if (!requiredTrainingComplete) validity = "INVALID_NO_TRAINING_OR_INCOMPLETE_TRAINING";
        if (!executionComplete) validity = "INVALID_INCOMPLETE_COMPARISON";

        // The training goal is closed only with a fit comparison AND at least one right answer after the training in each arm.
        // A 1 -> 0 regression remains valid evidence, but does not meet the learning goal.
        var goalCriterionMet = arms.All(arm => arm.Groups.Any(group => group.CorrectAfter > 0));
        var goalClosed = validity == ValidForNamedUnit && executionComplete && requiredTrainingComplete && goalCriterionMet;
        // The human-readable reason for the state of the training goal is written next to the state itself.
        var goalReason = goalClosed
            ? "назначенное обучение и сравнение завершены; в каждом плече есть верный ответ после обучения"
            : !executionComplete ? "исполнение не завершено; правильные ответы не закрывают частичную попытку"
            : !requiredTrainingComplete ? "назначенный учебный участок выполнен не во всех плечах; ответы без него не закрывают опыт"
            : validity == ValidForNamedUnit ? "сравнение валидно, но условие учебной цели не выполнено: измеренная потеря умения не является его освоением"
            : "полный потребитель не дал пригодного учебного сигнала; цель остаётся открытой";

        return new P0501LearningQualificationReceipt
        {
            Experiment = experiment, // The name of the experiment is carried over as it is.
            ExecutionStatus = executionStatus, // The outcome of the execution is a separate field.
            ExecutionComplete = executionComplete,
            PanelIntegrity = true,
            LearningQualification = answerQualification,
            RequiredTrainingCompleted = requiredTrainingComplete,
            HypothesisStatus = goalClosed ? "NOT_EVALUATED_BY_QUALIFICATION_BUILDER" : "OPEN",
            TransferStatus = "NOT_AUTHORIZED",
            RealTrainingPerformed = realTraining, // The real training is a separate field.
            CompletedUpdates = totalUpdates, // The actual updates are a separate field.
            Arms = arms, // The separated qualification of the arms.
            LearningValidity = validity, // The fitness of the training comparison is a separate field.
            LearningGoal = goalClosed ? LearningGoalClosed : LearningGoalOpen, // The state of the training goal.
            LearningGoalReason = goalReason, // Why the goal is in this state.
            PreservedFullPanel = arms.SelectMany(arm => arm.Groups).ToArray(), // The summary of the former panel by group; the per-row readings are in the former before.json and after.json.
            Boundaries = // The boundaries that the receipt must not overstep.
            [
                StateChangeDoesNotProve,
                SingleCharacterReaderBoundary,
                "исправление квитанции не повторяет обучение и не меняет ни одного измеренного числа прежнего прогона",
                "исправление квитанции не закрывает учебную цель: она остаётся открытой до настоящего квалифицированного показания"
            ]
        };
    }

    private static void RequireSamePanel(string arm, IReadOnlyList<P0501PanelReading> before,
        IReadOnlyList<P0501PanelReading> after)
    {
        if (before.Count == 0 || after.Count == 0)
            throw new InvalidOperationException("P0501_QUALIFICATION_EMPTY_PANEL:" + arm);
        foreach (var (name, rows) in new[] { ("before", before), ("after", after) })
        {
            if (rows.Any(row => string.IsNullOrWhiteSpace(row.RowId) || string.IsNullOrWhiteSpace(row.Kind)
                || row.Gold.Count == 0 || row.Gold.Any(string.IsNullOrEmpty)))
                throw new InvalidOperationException("P0501_QUALIFICATION_EMPTY_FIELD:" + arm + ":" + name);
            if (rows.Select(row => row.RowId).Distinct(StringComparer.Ordinal).Count() != rows.Count)
                throw new InvalidOperationException("P0501_QUALIFICATION_DUPLICATE_ROW:" + arm + ":" + name);
        }
        var earlier = before.ToDictionary(row => row.RowId, StringComparer.Ordinal);
        if (!earlier.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(after.Select(row => row.RowId)))
            throw new InvalidOperationException("P0501_QUALIFICATION_ROW_SET_DIFFERS:" + arm);
        foreach (var row in after)
        {
            if (!string.Equals(earlier[row.RowId].Kind, row.Kind, StringComparison.Ordinal))
                throw new InvalidOperationException("P0501_QUALIFICATION_KIND_DIFFERS:" + arm + ":" + row.RowId);
            if (!earlier[row.RowId].Gold.SequenceEqual(row.Gold, StringComparer.Ordinal))
                throw new InvalidOperationException("P0501_QUALIFICATION_GOLD_DIFFERS:" + arm + ":" + row.RowId);
        }
    }

    /// <summary>Restore the reading of THE FORMER single-character reader from the raw answer already saved.</summary>
    internal static P0501SingleCharacterReading RestoreSingleCharacterReading(
        string rowId,
        string state,
        IReadOnlyList<string> gold,
        string producedRaw)
    {
        // The donor's former contract checked the answer by one character, so only single-character references are taken.
        var singleCharacterGold = gold.Where(value => value.Length == 1).ToArray();
        // Without a single-character reference the former reader is inapplicable to this row.
        if (singleCharacterGold.Length == 0)
            return Unresolved(rowId, state, null, "NOT_APPLICABLE", null,
                "у строки нет однознакового верного ответа, поэтому прежний однознаковый читатель к ней неприменим");

        // The first of the single-character references is exactly the character that the former contract checked.
        var goldCharacter = singleCharacterGold[0];
        // An empty saved answer does not contain a first character: there is nothing to restore.
        if (producedRaw.Length == 0)
            return Unresolved(rowId, state, goldCharacter, "UNKNOWN", null,
                "сохранённый ответ пуст: первого знака в данных нет, номер знака не угадывается");

        // Exactly the first character of the saved raw answer is taken, without any trimming.
        var first = producedRaw[0];
        // The replacement character of the encoding does not reveal the original number of the byte: the honest answer is UNKNOWN.
        if (first == ReplacementCharacter)
            return Unresolved(rowId, state, goldCharacter, "UNKNOWN", null, ReplacementNote);
        // A half of a surrogate pair is not an unambiguous single-byte character either.
        if (char.IsSurrogate(first))
            return Unresolved(rowId, state, goldCharacter, "UNKNOWN", null,
                "первый знак — часть суррогатной пары: однобайтовый знак прежнего договора по нему не восстанавливается");

        // The character is restored unambiguously: it is written both as a symbol and as a number in the character table.
        var restored = first.ToString();
        return new P0501SingleCharacterReading
        {
            RowId = rowId, // The name of the row.
            State = state, // The name of the state.
            GoldSingleCharacter = goldCharacter, // The right single-character answer of the former contract.
            Resolved = true, // The first character is restored unambiguously.
            FirstCharacter = restored, // The restored character itself.
            FirstCharacterCodePoint = "U+" + ((int)first).ToString("X4"), // The number of the character in the character table.
            SingleCharacterReaderCorrect = singleCharacterGold.Contains(restored, StringComparer.Ordinal), // The verdict of the former reader.
            Note = SingleCharacterReaderBoundary // The direct boundary of this verdict.
        };
    }

    /// <summary>An unrevealed reading of the former reader: there is no verdict, the number of the character is not guessed.</summary>
    private static P0501SingleCharacterReading Unresolved(
        string rowId, string state, string? goldCharacter, string codePoint, string? character, string note)
        => new()
        {
            RowId = rowId, // The name of the row.
            State = state, // The name of the state.
            GoldSingleCharacter = goldCharacter, // The right single-character answer, if there is one at all.
            Resolved = false, // The first character is not restored unambiguously.
            FirstCharacter = character, // There is no character.
            FirstCharacterCodePoint = codePoint, // UNKNOWN or NOT_APPLICABLE instead of a number.
            SingleCharacterReaderCorrect = null, // There is no verdict of the former reader.
            Note = note // The human-readable reason.
        };

    /// <summary>Assemble the qualification of all the consumer groups of one arm.</summary>
    private static IReadOnlyList<P0501GroupQualification> BuildGroups(
        string arm, IReadOnlyList<P0501PanelReading> before, IReadOnlyList<P0501PanelReading> after)
    {
        // The capture "before" is put into a dictionary by the row name, so as to match by name and not by order.
        var beforeByRowId = before.ToDictionary(row => row.RowId, StringComparer.Ordinal);
        // The groups are listed in the order in which the kinds of rows occur in the panel.
        var order = after.Select(row => row.Kind).Distinct(StringComparer.Ordinal).ToArray();
        // One qualification for each kind of rows is put here.
        var groups = new List<P0501GroupQualification>(order.Length);
        foreach (var kind in order)
        {
            // The rows of this kind are taken from the capture "after", the order of the panel is kept.
            var rows = after.Where(row => string.Equals(row.Kind, kind, StringComparison.Ordinal)).ToArray();
            // The right answers before the training are counted by the same row names in the capture "before".
            var correctBefore = 0;
            // The right answers after the training are counted by the capture "after".
            var correctAfter = 0;
            foreach (var row in rows)
            {
                // The row of the capture "before" must exist: otherwise there is nothing to compare with.
                if (!beforeByRowId.TryGetValue(row.RowId, out var earlier))
                    throw new InvalidOperationException("P0501_QUALIFICATION_ROW_MISSING_BEFORE:" + arm + ":" + row.RowId);
                // The right answer of both captures must match: a different reference would mean a different panel.
                if (!earlier.Gold.SequenceEqual(row.Gold, StringComparer.Ordinal))
                    throw new InvalidOperationException("P0501_QUALIFICATION_GOLD_DIFFERS:" + arm + ":" + row.RowId);
                // A right answer before the training increases the numerator "before".
                if (earlier.FullReaderCorrect) correctBefore++;
                // A right answer after the training increases the numerator "after".
                if (row.FullReaderCorrect) correctAfter++;
            }

            // The retention rows are qualified more strictly: without a nonzero original ability there is nothing to retain.
            var retention = string.Equals(kind, RetentionKind, StringComparison.Ordinal);
            // The verdict and its human-readable reason are derived only from the answers that are actually right.
            var (qualification, reason) = Qualify(retention, correctBefore, correctAfter);
            groups.Add(new P0501GroupQualification
            {
                Group = kind, // The human name of the group.
                RowIds = rows.Select(row => row.RowId).ToArray(), // The names of the group's rows.
                CorrectBefore = correctBefore, // Right answers before the training.
                CorrectAfter = correctAfter, // Right answers after the training.
                Total = rows.Length, // The denominator of both shares.
                Qualification = qualification, // The verdict of the group.
                Reason = reason // The reason for the verdict.
            });
        }

        return groups;
    }

    /// <summary>The verdict of one group: only by the number of answers actually right before and after.</summary>
    private static (string Qualification, string Reason) Qualify(bool retention, int correctBefore, int correctAfter)
    {
        // A retention without a nonzero original ability is not qualified: there was nothing to retain.
        if (retention && correctBefore == 0)
            return (InvalidUnqualifiedBefore,
                "исходное состояние само не квалифицировано: заявленный потребитель не ответил верно ни на одну строку удержания ДО обучения, поэтому утрата или сохранение прежнего навыка этим сравнением не доказываются");
        // Zero right before and zero right after: by the owner's direct rule the comparison is unfit.
        if (correctBefore == 0 && correctAfter == 0)
            return (InvalidZeroToZero,
                "ноль верных ответов до обучения и ноль верных ответов после обучения: такое сравнение не квалифицирует обучение, сколь угодно большой сдвиг весов этого не меняет");
        // Zero right before and at least one right after is a real acquisition of a skill.
        if (correctBefore == 0)
            return (QualifiedAcquiredFromZero,
                "от нулевого старта появились верные ответы: это квалифицированное приобретение навыка заявленным потребителем");
        // A nonzero original ability makes the comparison fit regardless of the direction of the change.
        return (QualifiedNonZeroBaseline,
            "исходное умение было ненулевым, поэтому сравнение «до и после» квалифицировано; направление изменения читается по самим числам");
    }

    /// <summary>The fitness of an arm: it is fit when at least one group is qualified; otherwise the reasons are listed.</summary>
    private static string CombineValidity(IReadOnlyList<P0501GroupQualification> groups)
        => groups.Any(group => group.Qualification is QualifiedAcquiredFromZero or QualifiedNonZeroBaseline)
            ? ValidForNamedUnit // There is at least one qualified reading.
            : JoinInvalidLabels(groups.Select(group => group.Qualification)); // There are no qualified readings.

    /// <summary>Assemble the list of the reasons for unfitness in a constant order and without repeats.</summary>
    private static string JoinInvalidLabels(IEnumerable<string> labels)
    {
        // All the labels met are collected once, repeats are not needed.
        var distinct = labels.Distinct(StringComparer.Ordinal).ToArray();
        // The order of the listing is pinned, so that the verdict string does not depend on the order of the arms.
        var ordered = new[] { InvalidUnqualifiedBefore, InvalidZeroToZero }
            .Where(label => distinct.Contains(label, StringComparer.Ordinal))
            .Concat(distinct.Where(label =>
                label != InvalidUnqualifiedBefore
                && label != InvalidZeroToZero
                && label != ValidForNamedUnit))
            .ToArray();
        // An empty list would mean an error of the call: an unfitness without a single reason is impossible.
        if (ordered.Length == 0) throw new InvalidOperationException("P0501_QUALIFICATION_NO_INVALID_REASON");
        // The ready verdict string lists the reasons separated by a slash, as the analysis names them.
        return string.Join(" / ", ordered);
    }

    /// <summary>Parse the verdict string back into separate labels.</summary>
    private static IEnumerable<string> SplitValidity(string validity)
        => validity.Split(" / ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

/// <summary>The readings of one arm already written: two panel captures and the evidence of the state change.</summary>
internal sealed record P0501ArmReadings
{
    /// <summary>The panel capture before the training of this arm.</summary>
    public required IReadOnlyList<P0501PanelReading> Before { get; init; }

    /// <summary>The panel capture after the training of this arm.</summary>
    public required IReadOnlyList<P0501PanelReading> After { get; init; }

    /// <summary>How many weight updates this arm actually performed.</summary>
    public required int CompletedUpdates { get; init; }

    /// <summary>The content fingerprint of the weights before the training.</summary>
    public required string WeightsSha256Before { get; init; }

    /// <summary>The content fingerprint of the weights after the training.</summary>
    public required string WeightsSha256After { get; init; }

    /// <summary>The largest shift of this arm's named weights in absolute value.</summary>
    public required double NamedWeightShiftMaxAbsolute { get; init; }
}
