// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The pure evaluator of the verdict of experiment P30-PRIMARY-01 (P30.1).
// There is not a single input-output operation here: the input receives already read
// observations, the output is a conclusion. So it can be checked on forged
// sets (controls) by exactly the same code by which it computes the real data.

namespace P3001Verdict;

/// <summary>
/// Two components of the score of one candidate recorded by the run: the word one
/// (the normalized BM25 score) and the label one (the match of semantic labels, Jaccard).
/// </summary>
public sealed record ComponentPair(double Bm25Normalised, double KnnJaccard);

/// <summary>
/// One examination row: the request, the right answer and the components of all
/// candidates saved by the run.
/// </summary>
public sealed record AlphaRowObservation(
    string RowId,
    string Query,
    string Gold,
    IReadOnlyDictionary<string, ComponentPair> Candidates);

/// <summary>The conclusion of the evaluator for one examination row.</summary>
public sealed record AlphaRowVerdict(
    string RowId,
    string Gold,
    string WinnerAtAlpha0,
    double MarginAtAlpha0,
    string WinnerAtAlpha1,
    double MarginAtAlpha1,
    bool SameWinnerAtBothEnds,
    bool PositiveMarginsAtBothEnds,
    bool CrossoverFreeByLinearity,
    bool RealCrossoverByWinnerChange,
    bool AnyPositiveMarginAtEitherEnd);

/// <summary>The conclusion of the evaluator for the whole examination panel.</summary>
public sealed record AlphaPanelVerdict(
    int ExamRows,
    int RowsCrossoverFree,
    int RowsWithRealCrossover,
    int RowsNotProvenEitherWay,
    string ComparisonValidity,
    string HypothesisStatus,
    string NamedMetric,
    double ArmAAlpha,
    double ArmBAlpha,
    int ArmAExamCorrect,
    int ArmBExamCorrect,
    int MeasuredDifferenceOnNamedMetric,
    bool ParameterChanged,
    bool ParameterChangeIsQualitySuccess,
    string ReasonRu,
    IReadOnlyList<AlphaRowVerdict> Rows);

/// <summary>
/// A separate conclusion, deliberately not mixed with the mixing share, about
/// whether the mechanism acquired the corpus skill.
/// </summary>
public sealed record CorpusLearningVerdict(
    int ColdReadouts,
    int ColdCorrect,
    int EpisodesLearnedAfterFit,
    int AfterFitReadouts,
    int AfterFitCorrect,
    bool OperationCountersMatchExpected,
    string LearningStatus,
    string ReasonRu);

/// <summary>
/// The evaluator itself. The two acceptance functions are separated deliberately: the corpus
/// training and the comparison of the mixing shares are different assertions, and one cannot
/// serve as a proof of the other.
/// </summary>
public static class AlphaPanelEvaluator
{
    /// <summary>The winner and the advantage over the second place by one component.</summary>
    private static (string Winner, double Margin) TopAndMargin(
        IReadOnlyDictionary<string, ComponentPair> candidates,
        Func<ComponentPair, double> component)
    {
        // The candidates are ordered by the chosen component from top to bottom;
        // at equal points the order is set by the name so that the answer does not depend on
        // the order of enumeration in the file of observations.
        var ordered = candidates
            .OrderByDescending(pair => component(pair.Value))
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .ToList();

        // An empty set of candidates means a refusal: there is no winner, there is no advantage.
        if (ordered.Count == 0)
        {
            return ("NO_CANDIDATES", 0.0);
        }

        // A single candidate: its own score is considered the advantage.
        if (ordered.Count == 1)
        {
            return (ordered[0].Key, component(ordered[0].Value));
        }

        // The ordinary case: the advantage is the difference between the first and the second place.
        var margin = component(ordered[0].Value) - component(ordered[1].Value);
        return (ordered[0].Key, margin);
    }

    /// <summary>
    /// The conclusion for one row. The share 0 is the purely label score, the share 1
    /// the purely word one: such is the order of the summands in the mixture itself
    /// (alpha * word + (1 - alpha) * label).
    /// </summary>
    public static AlphaRowVerdict EvaluateRow(AlphaRowObservation row)
    {
        // The extreme left point of the segment of shares: only the label component decides.
        var atZero = TopAndMargin(row.Candidates, component => component.KnnJaccard);

        // The extreme right point of the segment of shares: only the word component decides.
        var atOne = TopAndMargin(row.Candidates, component => component.Bm25Normalised);

        // The match of the winners at both ends is the first of two conditions.
        var sameWinner = string.Equals(atZero.Winner, atOne.Winner, StringComparison.Ordinal);

        // Strictly positive advantages at both ends are the second condition.
        var positiveMargins = atZero.Margin > 0.0 && atOne.Margin > 0.0;

        // The difference of the points of the winner and of any other candidate is a straight line
        // over the share. A line positive at both ends is positive everywhere
        // between them, so there cannot be a crossing inside the segment.
        var crossoverFree = sameWinner && positiveMargins;

        // A real crossing: the winners at the ends are DIFFERENT and both advantages
        // are strictly positive. Only such a row proves that the mixing
        // share is able to change the choice; otherwise there is nothing to change.
        var realCrossover = !sameWinner && positiveMargins;

        // The mark of a tie: there is no positive advantage at either end. Such
        // a row proves neither the absence of a crossing nor its presence.
        var anyPositiveMargin = atZero.Margin > 0.0 || atOne.Margin > 0.0;

        return new AlphaRowVerdict(
            row.RowId,
            row.Gold,
            atZero.Winner,
            atZero.Margin,
            atOne.Winner,
            atOne.Margin,
            sameWinner,
            positiveMargins,
            crossoverFree,
            realCrossover,
            anyPositiveMargin);
    }

    /// <summary>
    /// The conclusion for the whole panel: whether it is able to distinguish the mixing
    /// shares at all and what follows from what was measured.
    /// </summary>
    public static AlphaPanelVerdict EvaluatePanel(
        IReadOnlyList<AlphaRowObservation> rows,
        double armAAlpha,
        double armBAlpha,
        int armAExamCorrect,
        int armBExamCorrect,
        string namedMetric)
    {
        // The row conclusions are computed by one and the same function.
        var rowVerdicts = rows.Select(EvaluateRow).ToList();

        // How many rows provably have no crossing at any share.
        var crossoverFree = rowVerdicts.Count(verdict => verdict.CrossoverFreeByLinearity);

        // The rows with a PROVEN real crossing: the winners at the ends
        // are different with positive advantages. It is counted by a direct count.
        // The former subtraction "total minus without a crossing" was a defect: it
        // threw "the absence of a crossing is not proven" into "the panel distinguishes",
        // and a panel of nothing but ties received the label of a distinguishing one.
        var withCrossover = rowVerdicts.Count(verdict => verdict.RealCrossoverByWinnerChange);

        // The rows where there is at least one positive advantage at at least one
        // end. Zero such rows means a panel of nothing but ties.
        var rowsWithAnyPositiveMargin =
            rowVerdicts.Count(verdict => verdict.AnyPositiveMarginAtEitherEnd);

        // The rows where neither the absence of a crossing nor its presence is proven:
        // the advantage is not positive at at least one end. A separate counter
        // is needed so that such rows do not hide inside a foreign number.
        var notProvenEitherWay = rowVerdicts.Count - crossoverFree - withCrossover;

        // The measured difference by the metric named IN ADVANCE, the number of exact
        // hits on the examination panel.
        var measuredDifference = armBExamCorrect - armAExamCorrect;

        // The very fact that the share of the arms is different is not a quality.
        var parameterChanged = Math.Abs(armAAlpha - armBAlpha) > 1e-12;

        string validity;
        string hypothesis;
        string reason;

        // The invariant in words, which is also the essence of the repair. A panel is in one of
        // THREE states and not in two:
        //   (a) provably unable to distinguish the mixing share: there is no real crossing
        //       on any row, and the advantages are positive somewhere;
        //   (b) distinguishing: ONLY when there is at least one row with a real
        //       crossing, that is, the winners at the ends are different with
        //       positive advantages;
        //   (c) uninformative because of a tie: on no row is there
        //       a positive advantage at either end; there the tie rule
        //       makes the choice and not the data.
        // "The absence of a crossing is not proven" is NOT a distinguishing: a panel
        // of identical candidates never receives the label "distinguishing".
        if (rowVerdicts.Count == 0)
        {
            // An empty panel measures nothing and confirms nothing.
            validity = "NOT_INFORMATIVE_FACTOR_PANEL";
            hypothesis = "OPEN";
            reason = "экзаменационных строк нет: панель ничего не измеряет";
        }
        else if (withCrossover > 0)
        {
            // State (b): there is a proven crossing, the difference can be checked.
            validity = "INFORMATIVE_FACTOR_PANEL";
            hypothesis = measuredDifference > 0
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_FOR_NAMED_METRIC";
            reason =
                "строк с настоящим пересечением: " + withCrossover + " из " + rowVerdicts.Count +
                "; измеренная разница по заранее названной метрике «" + namedMetric + "» равна " +
                measuredDifference;
        }
        else if (rowsWithAnyPositiveMargin == 0)
        {
            // State (c): nothing but ties. The tie rule makes the choice, and the influence
            // of the mixing share is not checked by such a panel at all.
            validity = "NOT_INFORMATIVE_NO_CONTRAST_TIE";
            hypothesis = "OPEN";
            reason =
                "ни на одной из " + rowVerdicts.Count + " экзаменационных строк нет положительного " +
                "перевеса ни при доле 0, ни при доле 1: все оценки совпадают, победителя выбирает " +
                "правило ничьей, а не данные. Контраста нет, и влияние доли смешивания такая панель " +
                "показать не может; различающей она не считается";
        }
        else if (crossoverFree == rowVerdicts.Count)
        {
            // State (a) in its pure form: every row is provably without a crossing.
            validity = "NOT_INFORMATIVE_FACTOR_PANEL";
            hypothesis = "OPEN";
            reason =
                "на всех " + rowVerdicts.Count + " экзаменационных строках победитель при доле 0 " +
                "и при доле 1 один и тот же, перевесы на обоих концах положительны, а смесь " +
                "линейна по доле: значит победитель не меняется ни при какой доле и панель " +
                "долю смешивания проверить не способна";
        }
        else
        {
            // State (a) with a mixed panel: there is no real crossing
            // on any row, but part of the rows are ties, and they prove nothing.
            validity = "NOT_INFORMATIVE_FACTOR_PANEL";
            hypothesis = "OPEN";
            reason =
                "строк с настоящим пересечением нет ни одной из " + rowVerdicts.Count +
                "; доказанно без пересечения " + crossoverFree + ", а на остальных " +
                notProvenEitherWay + " перевес не положителен хотя бы на одном конце, то есть " +
                "там решает правило ничьей, а не данные. Различать долю смешивания панель не способна";
        }

        // ONLY a confirmed difference by the named metric on a panel that is able to show it
        // is considered a success of useful quality.
        var qualitySuccess = hypothesis == "SUPPORTED_FOR_NAMED_METRIC";

        return new AlphaPanelVerdict(
            rowVerdicts.Count,
            crossoverFree,
            withCrossover,
            notProvenEitherWay,
            validity,
            hypothesis,
            namedMetric,
            armAAlpha,
            armBAlpha,
            armAExamCorrect,
            armBExamCorrect,
            measuredDifference,
            parameterChanged,
            qualitySuccess,
            reason,
            rowVerdicts);
    }

    /// <summary>
    /// A separate conclusion about the corpus training. Right counters
    /// of operations by themselves do not give validity: both learned episodes and
    /// an improvement of the answers after the fit are needed.
    /// </summary>
    public static CorpusLearningVerdict EvaluateCorpusLearning(
        int coldReadouts,
        int coldCorrect,
        int episodesLearnedAfterFit,
        int afterFitReadouts,
        int afterFitCorrect,
        bool operationCountersMatchExpected)
    {
        // The share of right answers before the corpus is fitted.
        var coldAccuracy = coldReadouts > 0 ? (double)coldCorrect / coldReadouts : 0.0;

        // The share of right answers after the corpus is fitted.
        var afterAccuracy = afterFitReadouts > 0 ? (double)afterFitCorrect / afterFitReadouts : 0.0;

        // The memory must appear: without learned episodes there is nothing to read.
        var memoryPresent = episodesLearnedAfterFit > 0;

        // The answers must become better: otherwise the fit gave nothing.
        var answersImproved = afterAccuracy > coldAccuracy;

        // The validity requires both conditions at the same time.
        var status = memoryPresent && answersImproved ? "ACQUIRED_FOR_NAMED_UNIT" : "NOT_ACQUIRED";

        // The reason is written so that it can be read without the code.
        var reason = status == "ACQUIRED_FOR_NAMED_UNIT"
            ? "после подгонки корпуса выучено эпизодов: " + episodesLearnedAfterFit +
              "; верных ответов было " + coldCorrect + " из " + coldReadouts +
              ", стало " + afterFitCorrect + " из " + afterFitReadouts
            : "годность не выдана: выучено эпизодов " + episodesLearnedAfterFit +
              ", верных ответов было " + coldCorrect + " из " + coldReadouts +
              ", стало " + afterFitCorrect + " из " + afterFitReadouts +
              "; правильные счётчики операций (" + (operationCountersMatchExpected ? "да" : "нет") +
              ") годности не заменяют";

        return new CorpusLearningVerdict(
            coldReadouts,
            coldCorrect,
            episodesLearnedAfterFit,
            afterFitReadouts,
            afterFitCorrect,
            operationCountersMatchExpected,
            status,
            reason);
    }
}
