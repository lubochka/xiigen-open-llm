// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// ===================== THE THIRD ATTEMPT, 9 November 2026 =========================
// The experiment about the warm start of the probe network (the queue row P49-PRIMARY-01, subcase
// P49.1, check profile D02, the recognition of the structure of a C# method).
//
// WHY THIS THIRD ATTEMPT. The audit of the ninth of November added to the card of the experiment
// exactly thirteen lines and named in them a concrete remainder of the meter: in
// the program of the second attempt the finiteness of the numbers is computed but does not
// govern the verdict. I checked this myself by the bytes: twelve checks stand in lines
// 520–538 of the file experiments-v2/RP01-MICRO/P4901/attempt-0002/Program.cs and none
// of them is about finiteness; the verdict of the training fitness in lines 660–664
// depends only on these checks, on the fitness of the start and on the presence of an acquisition
// in at least one arm; the count of the finiteness of the weights stands separately at line
// 1062 and does not enter this chain. So a not-a-number in one arm does not prevent
// the machine from declaring the comparison usable if the second arm learned something.
//
// WHAT IS NEW HERE. The contract of the verdict is written anew and independently: it does not call
// the former summary check and does not repeat its formula, but checks the finiteness
// of the final state and of all assigned readings of EVERY arm before
// it looks at the acquisition. Next to it the former contract without
// finiteness is reproduced by the same code, so that the difference of the two contracts can be measured on one and the
// same record of observations and not discussed in words.
//
// WHAT IS NOT HERE. I do not change the product code, do not change the published attempts,
// do not change the data, the factor and the budget of the experiment. The training goes by a line-by-line copy
// of the product probe network from the second attempt
// (experiments-v2/RP01-MICRO/P4901/attempt-0002/src/ProbeNeuralNetworkCopy.cs),
// taken as it is, in the mode of the right order of derivatives, the same one that
// is now in the live product class 35.ExperimentsV2/Core/ProbeNeuralNetwork.cs.
// I do not make an own copy of the network: a third diverging copy would only add
// doubts about what the arms compute.
// =============================================================================

namespace P4901Experiment;

// One training pair of the frozen set: where it is taken from and what is given in it.
// The field of the file and the project is only the origin of the row; the input of the model does not see it.
public sealed record FrozenPair(string File, string Project, int Position, int Current, int Next);

// One row of the check panel: what we give and which answer is considered right.
// The kind is a training control or an exam; the group is the preparation, the new one or the exam;
// the intersection is whether an input occurs only in the old, only in the new or in both
// with different right answers (this is the conflict).
public sealed record PanelRow(
    string RowId, string Kind, string Group, string Overlap,
    string ProjectId, string SourceId, int Input, int Gold);

// One taken reading: what the network answered, whether it is right, what the loss is and whether
// the numbers were sound. The mark of soundness is needed separately from the correctness because
// with non-numeric logits the network returns a spare zero, and this zero can
// accidentally match the right answer.
public sealed record Reading(
    string RowId, int Answer, bool Correct, double Loss, double GoldProbability, bool LogitsFinite);

// The numerical health of one arm: how many non-numeric coordinates are in the final
// weights, how many rows of the panel gave non-numeric logits and how many gave a non-numeric
// loss. An arm is considered numerically usable only if all three are zeros.
public sealed record ArmNumericHealth(
    string Arm, int WeightCount, int NonFiniteWeights,
    int ReadoutRows, int NonFiniteReadoutRows, int NonFiniteLossRows)
{
    // The only summary mark that the contract of the verdict uses further on.
    public bool Finite => NonFiniteWeights == 0 && NonFiniteReadoutRows == 0 && NonFiniteLossRows == 0;
}

// The ceilings of distinguishability for one area of the panel: the best possible result
// of a constant answer and the best possible result of any function of the input.
public sealed record CeilingVerdict(string Scope, int Rows, int ConstantBestCorrect, int InputFunctionBestCorrect);

// The intersection of the exam with the training read by the actual input of the model.
public sealed record OverlapVerdict(
    string TrainSetName, int ExamRows, int InputOnlyOverlap, int InputAndTargetOverlap, string Verdict);

// The ready verdict of one contract: three fields separately plus an expression with
// the measured numbers substituted so that the verdict cannot be read as
// a constant value.
public sealed record VerdictRecord(
    string Contract, string ExecutionStatus, string LearningValidity, string HypothesisStatus,
    string LearningValidityExpression, string HypothesisExpression);

// The whole arithmetic of the experiment in one place: the frozen set, the panel, the ceilings,
// the intersection, the numerical health and two contracts of the verdict.
public static class FinitenessGovernedVerdict
{
    // The size of the vocabulary of the network. Only the first six codes are used; the other
    // coordinates stay zero and do not occur in the set.
    public const int VocabSize = 22;

    // The size of the hidden layer, the learning rate and the seed are exactly from the card.
    public const int HiddenSize = 32;
    public const float LearningRate = 0.05f;
    public const int Seed = 42;

    // The doses of training from the card: one hundred passes of the preparation and ten new ones.
    public const int WarmEpochs = 100;
    public const int NewEpochs = 10;

    // The human names of the six steps of a method by which the vocabulary is marked.
    public static string TokenName(int token) => token switch
    {
        0 => "проверка на пусто",
        1 => "вернуть",
        2 => "загрузить",
        3 => "сохранить",
        4 => "вызвать",
        5 => "ожидать",
        _ => "не используется",
    };

    // Six pairs of the preparation: two files of the first project, three neighbouring pairs each.
    // Taken verbatim from the raw data of the second attempt so that the recomputation is
    // comparable with the published one and not merely similar to it.
    public static FrozenPair[] WarmPairs() => new[]
    {
        new FrozenPair("f1", "A", 0, 0, 1),
        new FrozenPair("f1", "A", 1, 1, 0),
        new FrozenPair("f1", "A", 2, 0, 1),
        new FrozenPair("f2", "A", 0, 2, 3),
        new FrozenPair("f2", "A", 1, 3, 2),
        new FrozenPair("f2", "A", 2, 2, 3),
    };

    // Six new pairs: two files of the second project. The first new file deliberately
    // argues with the preparation: after "a check for empty" it requires "save",
    // and the preparation required "return". The second new file introduces two steps
    // that were not in the preparation at all.
    public static FrozenPair[] NewPairs() => new[]
    {
        new FrozenPair("f3", "B", 0, 0, 3),
        new FrozenPair("f3", "B", 1, 3, 0),
        new FrozenPair("f3", "B", 2, 0, 3),
        new FrozenPair("f4", "B", 0, 4, 5),
        new FrozenPair("f4", "B", 1, 5, 4),
        new FrozenPair("f4", "B", 2, 4, 5),
    };

    // A panel of sixteen rows: twelve training controls and four
    // exams. Taken verbatim from the raw data of the second attempt.
    public static PanelRow[] Panel() => new[]
    {
        new PanelRow("c-f1-p1", "TRAIN_CONTROL", "WARM_SET", "CONFLICT",  "A", "f1", 0, 1),
        new PanelRow("c-f1-p2", "TRAIN_CONTROL", "WARM_SET", "OLD_ONLY",  "A", "f1", 1, 0),
        new PanelRow("c-f1-p3", "TRAIN_CONTROL", "WARM_SET", "CONFLICT",  "A", "f1", 0, 1),
        new PanelRow("c-f2-p1", "TRAIN_CONTROL", "WARM_SET", "OLD_ONLY",  "A", "f2", 2, 3),
        new PanelRow("c-f2-p2", "TRAIN_CONTROL", "WARM_SET", "CONFLICT",  "A", "f2", 3, 2),
        new PanelRow("c-f2-p3", "TRAIN_CONTROL", "WARM_SET", "OLD_ONLY",  "A", "f2", 2, 3),
        new PanelRow("c-f3-p1", "TRAIN_CONTROL", "NEW_SET",  "CONFLICT",  "B", "f3", 0, 3),
        new PanelRow("c-f3-p2", "TRAIN_CONTROL", "NEW_SET",  "CONFLICT",  "B", "f3", 3, 0),
        new PanelRow("c-f3-p3", "TRAIN_CONTROL", "NEW_SET",  "CONFLICT",  "B", "f3", 0, 3),
        new PanelRow("c-f4-p1", "TRAIN_CONTROL", "NEW_SET",  "NEW_ONLY",  "B", "f4", 4, 5),
        new PanelRow("c-f4-p2", "TRAIN_CONTROL", "NEW_SET",  "NEW_ONLY",  "B", "f4", 5, 4),
        new PanelRow("c-f4-p3", "TRAIN_CONTROL", "NEW_SET",  "NEW_ONLY",  "B", "f4", 4, 5),
        new PanelRow("e-t1",    "EXAM",          "EXAM",     "CONFLICT",  "A", "t1", 0, 1),
        new PanelRow("e-t2",    "EXAM",          "EXAM",     "OLD_ONLY",  "A", "t2", 2, 3),
        new PanelRow("e-t3",    "EXAM",          "EXAM",     "CONFLICT",  "B", "t3", 0, 3),
        new PanelRow("e-t4",    "EXAM",          "EXAM",     "NEW_ONLY",  "B", "t4", 4, 5),
    };

    // Create a network of exactly the shape, the seed and the rate that are assigned by the card,
    // in the mode of the right order of derivatives.
    public static ProbeNeuralNetworkCopy NewNet() =>
        new(VocabSize, HiddenSize, LearningRate, Seed, preStepDerivatives: true);

    // Take all rows of the panel from one network. The order of the rows does not change, so
    // the composition of the panel at every measurement point is the same by construction.
    public static Reading[] ReadPanel(ProbeNeuralNetworkCopy net, IReadOnlyList<PanelRow> panel)
    {
        var rows = new Reading[panel.Count];
        for (int i = 0; i < panel.Count; i++)
        {
            var r = panel[i];
            // The reading is taken from the network: the answer, the loss, the probability of the right
            // answer and the mark of the soundness of the logits.
            var readout = net.Readout(r.Input, r.Gold);
            rows[i] = new Reading(r.RowId, readout.Answer, readout.Answer == r.Gold,
                                  readout.Loss, readout.GoldProbability, readout.LogitsFinite);
        }
        return rows;
    }

    // The ceiling of a constant answer: the best possible result if one always
    // answers with one and the same step. This is the lower boundary of the meaningfulness of the panel.
    public static int ConstantBestCorrect(IReadOnlyList<PanelRow> rows)
    {
        int best = 0;
        // All codes of the vocabulary are tried, including the unused ones: so it is visible that
        // not a single foreign code wins the panel.
        for (int candidate = 0; candidate < VocabSize; candidate++)
        {
            int correct = rows.Count(r => r.Gold == candidate);
            if (correct > best) best = correct;
        }
        return best;
    }

    // The ceiling of any function of the input: the rows are grouped by the ACTUAL input
    // of the model, and in every group the most frequent right answer is taken. No
    // deterministic model that has only the current step at
    // its input will rise above this number. Grouping by the names of files or by the numbers
    // of examination rows must not be done here: the model does not see them.
    public static int InputFunctionBestCorrect(IReadOnlyList<PanelRow> rows)
    {
        int total = 0;
        foreach (var group in rows.GroupBy(r => r.Input))
        {
            int bestInGroup = 0;
            foreach (var byGold in group.GroupBy(r => r.Gold))
                if (byGold.Count() > bestInGroup) bestInGroup = byGold.Count();
            total += bestInGroup;
        }
        return total;
    }

    // The ceilings at once for all areas of the panel that are needed in the report.
    public static CeilingVerdict[] ComputeCeilings(IReadOnlyList<PanelRow> panel)
    {
        // The areas are defined the same way as in the past attempt so that the numbers
        // are compared with the published ones directly.
        var scopes = new (string Name, Func<PanelRow, bool> Filter)[]
        {
            ("panel_all_16",         _ => true),
            ("train_controls_12",    r => r.Kind == "TRAIN_CONTROL"),
            ("exam_4",               r => r.Kind == "EXAM"),
            ("old_skill_warm_set_6", r => r.Group == "WARM_SET"),
            ("new_skill_new_set_6",  r => r.Group == "NEW_SET"),
            ("old_only_inputs",      r => r.Overlap == "OLD_ONLY"),
            ("new_only_inputs",      r => r.Overlap == "NEW_ONLY"),
            ("conflicting_inputs",   r => r.Overlap == "CONFLICT"),
        };
        var result = new List<CeilingVerdict>(scopes.Length);
        foreach (var s in scopes)
        {
            var rows = panel.Where(s.Filter).ToList();
            result.Add(new CeilingVerdict(s.Name, rows.Count,
                ConstantBestCorrect(rows), InputFunctionBestCorrect(rows)));
        }
        return result.ToArray();
    }

    // The intersection of the exam with the training by the actual input of the model. It is counted
    // with two different degrees of strictness: whether only the input matched, and whether the pair
    // "input plus right answer" matched. The second degree is an exact
    // recall: the model could have seen this very question with this very answer.
    public static OverlapVerdict ComputeOverlap(
        IReadOnlyList<PanelRow> panel, IReadOnlyList<FrozenPair> trainPairs, string trainSetName)
    {
        var examRows = panel.Where(r => r.Kind == "EXAM").ToList();
        // The set of the inputs that the training really gave to the network.
        var trainInputs = trainPairs.Select(p => p.Current).ToHashSet();
        // The set of the pairs "input and right answer" that the training gave.
        var trainPairKeys = trainPairs.Select(p => (p.Current, p.Next)).ToHashSet();

        int inputOnly = examRows.Count(r => trainInputs.Contains(r.Input));
        int inputAndTarget = examRows.Count(r => trainPairKeys.Contains((r.Input, r.Gold)));

        // The verbal verdict is written by the stricter measure because exactly
        // it separates a recall from a generalization.
        string verdict = inputAndTarget == examRows.Count
            ? "точное припоминание: каждая экзаменационная строка дословно повторяет обучающую пару по входу и по правильному ответу"
            : inputAndTarget == 0
                ? "незнакомые входы: ни одна экзаменационная строка не повторяет обучающую пару"
                : $"смешанный экзамен: {inputAndTarget} из {examRows.Count} строк — точное припоминание, остальные обучению не предъявлялись";

        return new OverlapVerdict(trainSetName, examRows.Count, inputOnly, inputAndTarget, verdict);
    }

    // How many coordinates of the state turned out to be non-numeric.
    public static int CountNonFiniteWeights(IReadOnlyList<float> weights)
    {
        int bad = 0;
        foreach (var w in weights) if (!float.IsFinite(w)) bad++;
        return bad;
    }

    // The numerical health of one arm: the state and all its readings together.
    public static ArmNumericHealth Health(string arm, IReadOnlyList<float> weights, IReadOnlyList<Reading> readings)
        => new(arm, weights.Count, CountNonFiniteWeights(weights),
               readings.Count,
               readings.Count(r => !r.LogitsFinite),
               readings.Count(r => !double.IsFinite(r.Loss)));

    // The mark of the acquisition of a skill: the answers ceased to be one constant
    // value AND new right rows appeared. The growth of the counter
    // of updates alone or a fall of the loss is not enough.
    public static bool Acquired(IReadOnlyList<Reading> before, IReadOnlyList<Reading> after)
    {
        bool severalAnswers = after.Select(r => r.Answer).Distinct().Count() > 1;
        int gained = 0;
        for (int i = 0; i < after.Count; i++)
            if (after[i].Correct && !before[i].Correct) gained++;
        return severalAnswers && gained > 0;
    }

    // How many rows became right and how many ceased to be right.
    public static (int Gained, int Lost) GainedLost(IReadOnlyList<Reading> before, IReadOnlyList<Reading> after)
    {
        int gained = 0, lost = 0;
        for (int i = 0; i < after.Count; i++)
        {
            if (after[i].Correct && !before[i].Correct) gained++;
            if (!after[i].Correct && before[i].Correct) lost++;
        }
        return (gained, lost);
    }

    // ── THE CONTRACT OF THE VERDICT, THE NEW ONE: the finiteness governs the usability ───────────
    // The order of the checks is deliberately this: first the completeness of the comparison, then
    // the finiteness of the numbers of BOTH arms, and only then the qualification of the start and
    // the acquisition. A not-a-number in at least one arm makes the comparison unusable
    // even when the second arm clearly learned something: a meaningful arm
    // must not be compared with a spoiled one, and the spare zero of a spoiled
    // arm can accidentally match the right answer.
    public static VerdictRecord DecideFinitenessGoverned(
        ArmNumericHealth a, ArmNumericHealth b,
        bool dosesExact, bool panelIdentical, bool startQualified,
        bool acquiredA, bool acquiredB,
        int newCorrectA, int newCorrectB, int newRows,
        string executionStatus)
    {
        string validity;
        if (!dosesExact || !panelIdentical)      validity = "INVALID_INCOMPLETE_COMPARISON";
        else if (!a.Finite || !b.Finite)         validity = "INVALID_NON_FINITE_STATE_OR_READOUT";
        else if (!startQualified)                validity = "INVALID_UNQUALIFIED_BEFORE";
        else if (!acquiredA && !acquiredB)       validity = "INVALID_ZERO_TO_ZERO";
        else                                     validity = "VALID_FOR_NAMED_UNIT";

        string hypothesis = validity != "VALID_FOR_NAMED_UNIT"
            ? "OPEN"
            : newCorrectB > newCorrectA ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON";

        // Next to the verdict an expression with the numbers
        // of this very run substituted is written so that the verdict cannot be taken for a constant.
        string validityExpression =
            $"полнота сравнения: дозы точны={dosesExact}, панель одинакова={panelIdentical} (иначе INVALID_INCOMPLETE_COMPARISON); " +
            $"конечность плеча A={a.Finite} (нечисловых весов {a.NonFiniteWeights}, строк с нечисловыми логитами {a.NonFiniteReadoutRows}, строк с нечисловой потерей {a.NonFiniteLossRows}), " +
            $"конечность плеча B={b.Finite} (нечисловых весов {b.NonFiniteWeights}, строк с нечисловыми логитами {b.NonFiniteReadoutRows}, строк с нечисловой потерей {b.NonFiniteLossRows}) " +
            $"(любое false -> INVALID_NON_FINITE_STATE_OR_READOUT, независимо от приобретения второго плеча); " +
            $"старт пригоден={startQualified} (иначе INVALID_UNQUALIFIED_BEFORE); " +
            $"приобретение A={acquiredA} B={acquiredB} (оба false -> INVALID_ZERO_TO_ZERO); " +
            $"иначе VALID_FOR_NAMED_UNIT -> {validity}";

        string hypothesisExpression =
            $"учебная пригодность={validity}; на новом материале правильных: B={newCorrectB} против A={newCorrectA} из {newRows}; " +
            $"сравнение B>A={newCorrectB > newCorrectA} -> {hypothesis}";

        return new VerdictRecord("finiteness_governed", executionStatus, validity, hypothesis,
                                 validityExpression, hypothesisExpression);
    }

    // ── THE CONTRACT OF THE VERDICT, THE FORMER ONE: the finiteness is only recorded ────────────
    // It is reproduced here anew by the behaviour read from the second attempt and not by
    // a call of its summary check: otherwise the comparison of the two contracts would check
    // itself. The only meaningful difference from the new contract is that here
    // there is no step of finiteness. The numbers of finiteness are accepted at the input but do not
    // affect the verdict: exactly this is the measured defect.
    public static VerdictRecord DecideFinitenessRecordedOnly(
        ArmNumericHealth a, ArmNumericHealth b,
        bool dosesExact, bool panelIdentical, bool startQualified,
        bool acquiredA, bool acquiredB,
        int newCorrectA, int newCorrectB, int newRows,
        string executionStatus)
    {
        string validity;
        if (!dosesExact || !panelIdentical)      validity = "INVALID_INCOMPLETE_COMPARISON";
        else if (!startQualified)                validity = "INVALID_UNQUALIFIED_BEFORE";
        else if (!acquiredA && !acquiredB)       validity = "INVALID_ZERO_TO_ZERO";
        else                                     validity = "VALID_FOR_NAMED_UNIT";

        string hypothesis = validity != "VALID_FOR_NAMED_UNIT"
            ? "OPEN"
            : newCorrectB > newCorrectA ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON";

        string validityExpression =
            $"полнота сравнения: дозы точны={dosesExact}, панель одинакова={panelIdentical}; " +
            $"старт пригоден={startQualified}; приобретение A={acquiredA} B={acquiredB}; " +
            $"конечность плеча A={a.Finite} и плеча B={b.Finite} ЗАПИСАНА, но в вердикт не входит -> {validity}";

        string hypothesisExpression =
            $"учебная пригодность={validity}; на новом материале правильных: B={newCorrectB} против A={newCorrectA} из {newRows}; " +
            $"сравнение B>A={newCorrectB > newCorrectA} -> {hypothesis}";

        return new VerdictRecord("finiteness_recorded_only", executionStatus, validity, hypothesis,
                                 validityExpression, hypothesisExpression);
    }

    // Spoil the finiteness of exactly one coordinate of the state in a COPY of the snapshot.
    // The original array does not change, so the real arm stays whole.
    // This is a negative control of the meter: it shows that a not-a-number in one
    // arm must make the comparison unusable, and says nothing about
    // the saved successful result of the experiment.
    public static float[] WithOneNonFiniteCoordinate(IReadOnlyList<float> weights, int index, float badValue)
    {
        var copy = weights.ToArray();
        copy[index] = badValue;
        return copy;
    }
}
