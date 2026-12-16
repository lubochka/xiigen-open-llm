// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The new bounded training unit of the ninety-third experiment: a monotonic
// calibration of the confidence score by a check set (isotonic calibration
// by the method of joining neighbouring violators, Pool Adjacent Violators, PAV).
//
// What it does NOT do, by the direct requirement of passport P93-PRIMARY-01:
//   * it does not change the word-piece vocabulary and the neighbour index of the product unit;
//   * it does not change the chosen neighbour, its answer and the order of the neighbours;
//   * it does not see the right answers of the check set TEST: it learns only on
//     the eight rows of the DEV set.
// It stands AFTER the ordinary call of ExecuteAsync and translates one number,
// the native confidence, into an estimate of the probability of the right answer.
//
// This is a real trainable memory: the input rows "score + correctness"
// turn into a typed learned state (a list of blocks), and only
// this state is read when a calibrated probability is given out.

namespace P9301Experiment;

// One training row of the calibrator: the native confidence score and the fact
// of the correctness of the answer on this input. The weight is one, as set by the passport
// (eight rows of the DEV set, each presented once).
public sealed record CalibrationRow(string Id, double Score, int Correct);

// One block of the learned state: a segment of scores and the common probability
// of the right answer inside it. This is the learned memory of the calibrator.
public sealed record PavBlock(
    double ScoreMin,
    double ScoreMax,
    double Value,
    double Weight,
    int CorrectCount,
    string[] RowIds);

// The result of one translation of a score into a probability: the value itself, the number of the block
// it is taken from, and the mark of going outside the trained range.
public sealed record CalibratedScore(
    string Id,
    double RawScore,
    double CalibratedProbability,
    int BlockIndex,
    bool Extrapolated,
    string ExtrapolationSide);

// The learned state of the calibrator plus an honest refusal when there is nothing to learn from.
public sealed class PavIsotonicCalibrator
{
    // The learned blocks in the ascending order of the score. While there was no training,
    // the list is empty: this is the state "before training" and not a zero accuracy.
    private PavBlock[] _blocks = [];

    // The mark that the training took place. It is needed so that giving out a probability could not
    // silently return a number from an empty state.
    public bool IsFitted { get; private set; }

    // The reason of the refusal to train if the DEV set turned out to have one class.
    public string RefusalCode { get; private set; } = string.Empty;

    // The human explanation of the refusal for the report.
    public string RefusalReason { get; private set; } = string.Empty;

    // The share of right answers in the DEV set. It is needed separately, because exactly
    // to it the calibration collapses when it degenerates into one block.
    public double DevBaseRate { get; private set; }

    // The learned blocks are given out as a copy: a reader must not have
    // the possibility to rewrite the learned memory.
    public PavBlock[] Blocks => [.. _blocks];

    // Training the calibrator on the rows of the DEV set.
    //
    // The order is exactly the one set by the passport:
    //   1. equal scores are joined into one block ("Tie scores are joined");
    //   2. neighbouring blocks that violate monotonicity are joined until
    //      the sequence of values becomes non-decreasing;
    //   3. a one-class DEV set does NOT perform the training and returns a refusal.
    public bool Fit(IReadOnlyList<CalibrationRow> rows)
    {
        // There is nothing to train an empty set with: this is an error of the setup and not statistics.
        if (rows is null || rows.Count == 0)
        {
            RefusalCode = "CALIBRATION_ROWS_REQUIRED";
            RefusalReason = "Набор для обучения калибратора пуст.";
            return false;
        }

        // The share of right answers is computed before any decision about the training:
        // it also serves as the value of a degenerate calibration of one block.
        var correctTotal = rows.Sum(row => row.Correct);
        DevBaseRate = (double)correctTotal / rows.Count;

        // The terminal statistical outcome named in advance by the passport:
        // if the DEV set has only right or only wrong answers,
        // the empirical probability is not defined on any segment of scores,
        // and the fitting is NOT performed. We do not return an invented probability.
        if (correctTotal == 0 || correctTotal == rows.Count)
        {
            RefusalCode = "CALIBRATION_UNMEASURED_SINGLE_CLASS_DEV";
            RefusalReason = correctTotal == 0
                ? "В наборе DEV все восемь ответов неправильные, поэтому вероятность правильного ответа не определена ни на одном отрезке оценок; подгонка не выполнялась."
                : "В наборе DEV все восемь ответов правильные, поэтому вероятность правильного ответа не определена ни на одном отрезке оценок; подгонка не выполнялась.";
            return false;
        }

        // Step 1. Sorting by the score and joining equal scores.
        // The order inside equal scores is set by the identifier of the row,
        // so that the result does not depend on the order of presentation.
        var ordered = rows
            .OrderBy(row => row.Score)
            .ThenBy(row => row.Id, StringComparer.Ordinal)
            .ToArray();

        var pooled = new List<PavBlock>();
        var cursor = 0;
        while (cursor < ordered.Length)
        {
            // The boundaries of a group of equal scores.
            var groupEnd = cursor;
            while (groupEnd + 1 < ordered.Length
                   && ordered[groupEnd + 1].Score.Equals(ordered[cursor].Score))
                groupEnd++;

            // One group of equal scores is one initial block.
            var group = ordered[cursor..(groupEnd + 1)];
            pooled.Add(new PavBlock(
                group[0].Score,
                group[^1].Score,
                group.Average(row => (double)row.Correct),
                group.Length,
                group.Sum(row => row.Correct),
                [.. group.Select(row => row.Id)]));
            cursor = groupEnd + 1;
        }

        // Step 2. Joining neighbouring violators of monotonicity. While there is
        // a pair where the left value is greater than the right one, these two blocks merge into
        // one with the common mean by weight. This is the PAV method.
        var merged = true;
        while (merged)
        {
            merged = false;
            for (var i = 0; i + 1 < pooled.Count; i++)
            {
                // Monotonicity is not violated, we go on.
                if (pooled[i].Value <= pooled[i + 1].Value + 1e-12)
                    continue;

                // A violation: we merge the two blocks into one weighted one.
                var left = pooled[i];
                var right = pooled[i + 1];
                var weight = left.Weight + right.Weight;
                var correct = left.CorrectCount + right.CorrectCount;
                pooled[i] = new PavBlock(
                    left.ScoreMin,
                    right.ScoreMax,
                    correct / weight,
                    weight,
                    correct,
                    [.. left.RowIds, .. right.RowIds]);
                pooled.RemoveAt(i + 1);
                merged = true;
                break;
            }
        }

        // The learned state is recorded. Only now is giving out a probability permitted.
        _blocks = [.. pooled];
        IsFitted = true;
        RefusalCode = string.Empty;
        RefusalReason = string.Empty;
        return true;
    }

    // The mark of the degeneration of the learned calibration: one block means that
    // the calibrated probability is the same for any score, that is, the calibrator
    // has become a constant answer. This is obligatorily shown next to the numbers.
    public bool CollapsedToConstant => IsFitted && _blocks.Length == 1;

    // The translation of one native score into the probability of the right answer.
    //
    // Inside the trained range this is a step function: the last
    // block whose lower boundary does not exceed the score is taken. Outside the range the value
    // is pressed to the nearest boundary of the trained range, and this is marked
    // as going outside, as the passport directly requires.
    public CalibratedScore Transform(string id, double score)
    {
        // Without training a probability is not given out: an empty state cannot
        // pretend to be a calibration.
        if (!IsFitted)
            return new CalibratedScore(id, score, double.NaN, -1, false, "не обучен");

        // Below the trained range: press to the value of the first block.
        if (score < _blocks[0].ScoreMin)
            return new CalibratedScore(id, score, _blocks[0].Value, 0, true, "ниже диапазона DEV");

        // Above the trained range: press to the value of the last block.
        if (score > _blocks[^1].ScoreMax)
            return new CalibratedScore(id, score, _blocks[^1].Value, _blocks.Length - 1, true, "выше диапазона DEV");

        // Inside the range: the last block whose lower boundary is not above the score.
        var chosen = 0;
        for (var i = 0; i < _blocks.Length; i++)
        {
            if (_blocks[i].ScoreMin <= score)
                chosen = i;
        }

        return new CalibratedScore(id, score, _blocks[chosen].Value, chosen, false, "в пределах диапазона DEV");
    }
}
